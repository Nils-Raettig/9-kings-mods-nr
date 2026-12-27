using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NineKingsStatistik;

/// <summary>Summen eines Königs über alle Durchgänge seit der Installation dieser Mod-Version.</summary>
internal class Koenigssumme
{
    public long Gegner;
    public long Gold;
    public double Schaden;
    public readonly Dictionary<string, int> Karten = new(StringComparer.Ordinal);
}

/// <summary>
/// Zählt je König Gegner, Gold, Schaden und gespielte Karten. Das Spiel führt diese Werte nur für den
/// laufenden Durchgang (Gegner, Gold), nur für den laufenden Kampf (Schaden je Feld) oder gar nicht (Karten).
/// Hier werden deshalb die Zuwächse aufaddiert. Zu jedem Durchgang (König + Startwert) merkt sich die Datei den
/// letzten Stand, damit ein fortgesetzter Durchgang nicht doppelt zählt.
/// Diese Klasse kennt weder Unity noch das Spiel; die Werte liefert der KoenigswerteSammler.
/// </summary>
internal class Koenigswerte
{
    private class Lauf
    {
        public string Koenig;
        public int Startwert;
        public int Gegner;
        public long Gold;
    }

    private const int MaxLaeufe = 2000; // großzügig, denn ein geparkter Run zählt doppelt, sobald er hier herausfällt

    private readonly string _pfad;
    private readonly Action<string> _warnung;
    private readonly Dictionary<string, Koenigssumme> _summen = new(StringComparer.Ordinal);
    private readonly List<Lauf> _laeufe = new(); // ältester zuerst

    // Stand der letzten Beobachtung in dieser Sitzung
    private Lauf _lauf;
    private int _gegner;
    private long _gold;
    private Dictionary<string, double> _felder = new(StringComparer.Ordinal);

    public bool Geaendert { get; private set; }

    public Koenigswerte(string pfad, Action<string> warnung)
    {
        _pfad = pfad;
        _warnung = warnung;
        Laden();
    }

    public Koenigssumme Summe(string koenig) => _summen.TryGetValue(koenig, out var s) ? s : null;

    private Koenigssumme SummeAnlegen(string koenig)
    {
        if (!_summen.TryGetValue(koenig, out var s)) _summen[koenig] = s = new Koenigssumme();
        return s;
    }

    /// <summary>Nach Hauptmenü, Laden oder Königswechsel: Die nächste Beobachtung wird mit dem gespeicherten Stand abgeglichen.</summary>
    public void Unterbrechen() => _lauf = null;

    /// <summary>
    /// Aktueller Stand des laufenden Durchgangs. felder = Schaden je Feld im aktuellen Kampf
    /// (das Spiel setzt ihn zu Beginn jedes Kampfs auf 0 zurück).
    /// </summary>
    public void Beobachten(string koenig, int startwert, int gegner, long gold, Dictionary<string, double> felder)
    {
        gegner = Math.Max(0, gegner);
        gold = Math.Max(0, gold);

        bool neuAbgleichen = _lauf == null || _lauf.Koenig != koenig || _lauf.Startwert != startwert ||
                             // Stand springt von 0 auf den gespeicherten Wert: Der Durchgang wurde gerade erst geladen
                             (_gegner == 0 && _lauf.Gegner > 0 && gegner >= _lauf.Gegner);
        if (neuAbgleichen) Abgleichen(koenig, startwert, gegner, gold, felder);
        else
        {
            int mehrGegner = Math.Max(0, gegner - _gegner);
            long mehrGold = Math.Max(0, gold - _gold);
            double mehrSchaden = 0;
            foreach (var f in felder)
            {
                _felder.TryGetValue(f.Key, out double alt);
                // kleiner als vorher = neuer Kampf oder geräumtes Feld, der Zähler lief also wieder ab 0
                mehrSchaden += f.Value >= alt ? f.Value - alt : f.Value;
            }
            Addieren(mehrGegner, mehrGold, mehrSchaden, gegner, gold);
        }

        _gegner = gegner;
        _gold = gold;
        _felder = new Dictionary<string, double>(felder, StringComparer.Ordinal);
    }

    private void Abgleichen(string koenig, int startwert, int gegner, long gold, Dictionary<string, double> felder)
    {
        _lauf = _laeufe.Find(l => l.Koenig == koenig && l.Startwert == startwert);
        if (_lauf == null)
        {
            // Unbekannter Durchgang: alles bisher Erreichte zählt mit (neu begonnen oder vor der Installation gestartet)
            _lauf = new Lauf { Koenig = koenig, Startwert = startwert };
            _laeufe.Add(_lauf);
            if (_laeufe.Count > MaxLaeufe) _laeufe.RemoveAt(0);
            double schaden = 0;
            foreach (var f in felder) schaden += f.Value;
            Geaendert = true;
            Addieren(gegner, gold, schaden, gegner, gold);
            return;
        }
        _laeufe.Remove(_lauf);
        _laeufe.Add(_lauf);
        // Liegt der geladene Stand unter dem gespeicherten (älterer Spielstand), wird ab dort weitergezählt
        Addieren(Math.Max(0, gegner - _lauf.Gegner), Math.Max(0, gold - _lauf.Gold), 0, gegner, gold);
    }

    private void Addieren(int gegner, long gold, double schaden, int standGegner, long standGold)
    {
        if (double.IsNaN(schaden) || double.IsInfinity(schaden) || schaden < 0) schaden = 0;
        if (gegner == 0 && gold == 0 && schaden == 0) return;
        var s = SummeAnlegen(_lauf.Koenig);
        s.Gegner += gegner;
        s.Gold += gold;
        double neu = s.Schaden + schaden;
        if (!double.IsInfinity(neu)) s.Schaden = neu;
        _lauf.Gegner = standGegner;
        _lauf.Gold = standGold;
        Geaendert = true;
    }

    public void KarteGespielt(string koenig, string karte)
    {
        karte = karte?.Replace(';', ' ').Trim();
        if (string.IsNullOrEmpty(karte)) return;
        var k = SummeAnlegen(koenig).Karten;
        k.TryGetValue(karte, out int n);
        k[karte] = n + 1;
        Geaendert = true;
    }

    /// <summary>Karten eines Königs, häufigste zuerst.</summary>
    public List<KeyValuePair<string, int>> KartenNachHaeufigkeit(string koenig)
    {
        var l = new List<KeyValuePair<string, int>>();
        var s = Summe(koenig);
        if (s != null) l.AddRange(s.Karten);
        l.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
        return l;
    }

    // Datei: K;König;Gegner;Gold;Schaden   C;König;Karte;Anzahl   R;König;Startwert;Gegner;Gold

    private void Laden()
    {
        // Fehlt die Hauptdatei (Abbruch genau beim Speichern), liegt der Stand noch in der .neu-Datei
        string pfad = File.Exists(_pfad) ? _pfad : _pfad + ".neu";
        if (!File.Exists(pfad)) return;
        var inv = CultureInfo.InvariantCulture;
        try
        {
            foreach (var zeile in File.ReadAllLines(pfad))
            {
                var p = zeile.Split(';');
                if (p[0] == "K" && p.Length >= 5 && long.TryParse(p[2], NumberStyles.Integer, inv, out var g) &&
                    long.TryParse(p[3], NumberStyles.Integer, inv, out var gold) && double.TryParse(p[4], NumberStyles.Float, inv, out var sch))
                {
                    var s = SummeAnlegen(p[1]);
                    s.Gegner = g; s.Gold = gold; s.Schaden = sch;
                }
                else if (p[0] == "C" && p.Length >= 4 && int.TryParse(p[3], NumberStyles.Integer, inv, out var n))
                    SummeAnlegen(p[1]).Karten[p[2]] = n;
                else if (p[0] == "R" && p.Length >= 5 && int.TryParse(p[2], NumberStyles.Integer, inv, out var seed) &&
                         int.TryParse(p[3], NumberStyles.Integer, inv, out var rg) && long.TryParse(p[4], NumberStyles.Integer, inv, out var rgold))
                    _laeufe.Add(new Lauf { Koenig = p[1], Startwert = seed, Gegner = rg, Gold = rgold });
            }
        }
        catch (Exception e) { _warnung("Königswerte nicht lesbar: " + e.Message); }
    }

    public void Speichern()
    {
        if (!Geaendert) return;
        Geaendert = false; // auch bei einem Fehler: nicht bei jedem Durchlauf erneut versuchen, die nächste Änderung reicht
        var inv = CultureInfo.InvariantCulture;
        try
        {
            var sb = new StringBuilder();
            sb.Append("# 9 Kings Statistik: Werte je König für die Rangliste (von der Mod mitgezählt)\n");
            sb.Append("# K;König;Gegner;Gold;Schaden\n");
            foreach (var s in _summen)
                sb.Append("K;").Append(s.Key).Append(';').Append(s.Value.Gegner.ToString(inv)).Append(';').Append(s.Value.Gold.ToString(inv))
                  .Append(';').Append(s.Value.Schaden.ToString("R", inv)).Append('\n');
            sb.Append("# C;König;Karte;Anzahl\n");
            foreach (var s in _summen)
                foreach (var k in s.Value.Karten)
                    sb.Append("C;").Append(s.Key).Append(';').Append(k.Key).Append(';').Append(k.Value.ToString(inv)).Append('\n');
            sb.Append("# R;König;Startwert;Gegner;Gold (letzter Stand der jüngsten Durchgänge)\n");
            foreach (var l in _laeufe)
                sb.Append("R;").Append(l.Koenig).Append(';').Append(l.Startwert.ToString(inv)).Append(';').Append(l.Gegner.ToString(inv))
                  .Append(';').Append(l.Gold.ToString(inv)).Append('\n');
            File.WriteAllText(_pfad + ".neu", sb.ToString(), new UTF8Encoding(false));
            File.Move(_pfad + ".neu", _pfad, true);
        }
        catch (Exception e) { _warnung("Königswerte nicht speicherbar: " + e.Message); }
    }
}
