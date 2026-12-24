using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NineKingsKartenverlauf;

/// <summary>
/// Der Verlauf als CSV-Tabelle für Excel: eine Zeile je geändertem Wert. Geschrieben wird im Hintergrund, immer der Reihe nach.
/// Die Tabelle entsteht vollständig aus den Rohdaten und wird nach jedem Laden neu geschrieben.
/// </summary>
internal sealed class Tabelle
{
    private static readonly Dictionary<string, (string De, string En)> Namen = new()
    {
        { "stufe", ("Stufe", "Level") },
        { "einheiten", ("Einheiten", "Units") },
        { "leben", ("Gesundheit", "Health") },
        { "schaden", ("Schaden", "Damage") },
        { "angriffstempo", ("Angriffe/Sek.", "Attacks/sec") },
        { "zweitangriff", ("Zweitangriff/Sek.", "Secondary attacks/sec") },
        { "zweitangriffBonus", ("Bonus Zweitangriff", "Secondary attack bonus") },
        { "lauftempo", ("Bewegungstempo", "Move speed") },
        { "betaeubung", ("Betäubung (Sek.)", "Stun (sec)") },
        { "betaeubungBonus", ("Bonus Betäubung", "Stun bonus") },
        { "kritSchaden", ("Kritischer Schaden (Faktor)", "Critical damage (factor)") },
        { "kritChance", ("Krit-Chance (1 = 100 %)", "Critical chance (1 = 100%)") },
        { "projektile", ("Projektile", "Projectiles") },
        { "wirkungen", ("Effektauslösungen", "Effect triggers") },
        { "lebensraub", ("Lebensraub", "Life steal") },
        { "frost", ("Frost", "Freeze") },
        { "blitz", ("Aufladung", "Static") },
        { "smite", ("Smite", "Smite") },
        { "verbrennung", ("Verbrennung", "Combustion") },
        { "explosion", ("Explosion", "Explosion") },
        { "stahlmantel", ("Stahlmantel", "Steel Coat") },
        { "gift", ("Gift", "Venom") },
        { "midas", ("Midas", "Midas Touch") },
        { "adrenalin", ("Adrenalin", "Adrenaline") },
        { "reinforce", ("Verstärken", "Reinforce") },
    };

    private readonly string _ordner;
    private readonly bool _dazwischen;
    private readonly Func<bool> _deutsch;
    private readonly Action<string> _warnung;
    private readonly object _sperre = new();
    private readonly HashSet<string> _veraltet = new();     // ließ sich nicht schreiben (z.B. in Excel geöffnet)
    private readonly Dictionary<string, int> _nummer = new();
    private Task _kette = Task.CompletedTask;

    public Tabelle(string ordner, bool dazwischen, Func<bool> deutsch, Action<string> warnung)
    {
        _ordner = ordner;
        _dazwischen = dazwischen;
        _deutsch = deutsch;
        _warnung = warnung;
    }

    /// <summary>Eintrag anhängen, ohne Eintrag die Tabelle ganz neu schreiben.</summary>
    public void Schreiben(string rohdaten, Zeile neu)
    {
        bool deutsch = _deutsch(); // nur im Hauptthread lesbar
        Action<Task> weiter = delegate { Ausfuehren(rohdaten, neu, deutsch); };
        lock (_sperre) _kette = _kette.ContinueWith(weiter, TaskScheduler.Default);
    }

    public void Warten() { Task t; lock (_sperre) t = _kette; t.Wait(); }

    private void Ausfuehren(string rohdaten, Zeile neu, bool deutsch)
    {
        string ziel = Path.Combine(_ordner, Path.GetFileNameWithoutExtension(rohdaten) + ".csv");
        try
        {
            if (neu != null && !_veraltet.Contains(ziel) && _nummer.TryGetValue(ziel, out int nr) && File.Exists(ziel))
            {
                if (!Zeigen(neu)) return;
                var b = new StringBuilder();
                Eintrag(b, neu, nr + 1, deutsch);
                File.AppendAllText(ziel, b.ToString(), new UTF8Encoding(false));
                _nummer[ziel] = nr + 1;
                return;
            }
            Directory.CreateDirectory(_ordner);
            var alle = Rohdaten.Lesen(rohdaten);
            var text = new StringBuilder();
            Kopf(text, deutsch);
            int n = 0;
            foreach (int i in Rohdaten.Pfad(alle))
                if (Zeigen(alle[i])) Eintrag(text, alle[i], ++n, deutsch);
            File.WriteAllText(ziel, text.ToString(), new UTF8Encoding(true)); // mit BOM, sonst zeigt Excel Umlaute falsch
            _nummer[ziel] = n;
            _veraltet.Remove(ziel);
        }
        catch (Exception e)
        {
            // Beim nächsten Eintrag wird die ganze Tabelle nachgeholt, die Rohdaten sind vollständig.
            if (_veraltet.Add(ziel)) _warnung(e.Message);
        }
    }

    private bool Zeigen(Zeile z) => z.IstEintrag && (_dazwischen || z.Typ != Zeile.Dazwischen);

    private static void Kopf(StringBuilder b, bool de) => Reihe(b, de
        ? new[] { "Nr.", "Jahr", "Art", "Karte/Erlass", "Zielfeld", "Feld", "Karte auf dem Feld", "Wert", "Davor", "Danach", "Faktor", "Hinweis" }
        : new[] { "No.", "Year", "Type", "Card/decree", "Target tile", "Tile", "Card on tile", "Value", "Before", "After", "Factor", "Note" }, de);

    private static void Eintrag(StringBuilder b, Zeile z, int nr, bool de)
    {
        var c = CultureInfo.InvariantCulture;
        string jahr = z.JahrVon is { } von && von != z.Jahr ? von.ToString(c) + (de ? " bis " : " to ") + z.Jahr.ToString(c) : z.Jahr.ToString(c);
        string art = z.Typ switch
        {
            Zeile.Karte => de ? "Karte" : "Card",
            Zeile.Erlass => de ? "Erlass" : "Decree",
            _ => de ? "Dazwischen" : "In between"
        };
        string name = z.Typ == Zeile.Dazwischen ? (de ? "Gebäude, Kampf und Sonstiges" : "Buildings, battle and other") : z.Name ?? z.Id;
        string hinweis = z.Ueberlappt == true ? (de ? "Die Aktion davor wirkte noch nach" : "The previous action was still taking effect") : "";
        bool leer = true;

        void Wert(string feld, string karte, string wert, string davor, string danach, string faktor)
        {
            leer = false;
            Reihe(b, new[] { nr.ToString(c), jahr, art, name, FeldName(z.Ziel, de), feld, karte, wert, davor, danach, faktor, hinweis }, de);
        }

        foreach (var f in z.Felder ?? new List<FeldAenderung>())
        {
            string feld = FeldName(f.Feld, de), karte = f.Name ?? f.VorName;
            if (f.Id != f.VorId)
                Wert(feld, karte, de ? "Karte" : "Card", f.VorName ?? (de ? "leer" : "empty"), f.Name ?? (de ? "leer" : "empty"), "");
            foreach (var w in Namen.Keys.Where(f.Werte.ContainsKey).Concat(f.Werte.Keys.Where(k => !Namen.ContainsKey(k))))
            {
                double? vor = f.Werte[w][0], nach = f.Werte[w][1];
                string faktor = vor > 0 && nach > 0 ? Zahl(nach.Value / vor.Value, de) : "";
                Wert(feld, karte, Namen.TryGetValue(w, out var n) ? de ? n.De : n.En : w, Zahl(vor, de), Zahl(nach, de), faktor);
            }
        }
        if (z.Gold is { Length: 2 } g && g[0] != g[1])
            Wert("", "", "Gold", g[0].ToString(c), g[1].ToString(c), "");
        if (z.Global != null)
            foreach (var (k, v) in z.Global)
                Wert(de ? "Alle Felder" : "All tiles", "", k, Variable(v[0], de), Variable(v[1], de), "");
        if (leer) Wert("", "", de ? "keine Änderung" : "no change", "", "", "");
    }

    // "Feld" davor, weil Excel ein Vorzeichen am Anfang als Formel lesen kann
    private static string FeldName(string feld, bool de) => string.IsNullOrEmpty(feld) ? "" : (de ? "Feld " : "Tile ") + feld;

    private static string Variable(string v, bool de)
        => double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? Zahl(d, de) : v;

    private static string Zahl(double? v, bool de)
    {
        if (v is not { } d) return "";
        string t = Math.Abs(d) is >= 1e15 or < 1e-4 and > 0 ? d.ToString("0.######E+0", CultureInfo.InvariantCulture)
            : d.ToString("0.######", CultureInfo.InvariantCulture);
        return t.Replace(".", Trennzeichen(de).Komma);
    }

    private static void Reihe(StringBuilder b, string[] spalten, bool de)
    {
        string trenner = Trennzeichen(de).Liste;
        for (int i = 0; i < spalten.Length; i++)
        {
            if (i > 0) b.Append(trenner);
            string s = spalten[i] ?? "";
            if (s.Contains(trenner) || s.IndexOfAny(new[] { '"', '\n', '\r' }) >= 0) s = "\"" + s.Replace("\"", "\"\"") + "\"";
            b.Append(s);
        }
        b.Append("\r\n");
    }

    // Excel teilt Spalten nach den Ländereinstellungen von Windows auf, nicht nach der Spielsprache.
    private static (string Liste, string Komma)? _windows;
    private static bool _gelesen;

    private static (string Liste, string Komma) Trennzeichen(bool de)
    {
        if (!_gelesen)
        {
            _gelesen = true;
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    const string pfad = @"HKEY_CURRENT_USER\Control Panel\International";
                    string liste = Microsoft.Win32.Registry.GetValue(pfad, "sList", null) as string;
                    string komma = Microsoft.Win32.Registry.GetValue(pfad, "sDecimal", null) as string;
                    if (!string.IsNullOrEmpty(liste) && !string.IsNullOrEmpty(komma) && liste != komma) _windows = (liste, komma);
                }
            }
            catch { }
        }
        return _windows ?? (de ? (";", ",") : (",", "."));
    }
}
