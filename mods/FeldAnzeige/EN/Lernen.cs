using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using Core;
using KingManagement;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wertet jeden Kampf selbst aus und passt die geschätzte Gesamtstärke damit an, getrennt nach eigenem König und Gegner
/// (Rechnung siehe Lernregel). Die Kämpfe stehen in BepInEx\Kampfwissen.csv, die Übersicht daraus in BepInEx\Kampfauswertung.csv.
/// Gelernt wird nur mit der vollständigen Schätzung, sonst passen die Fehler nicht zusammen.
/// </summary>
internal static class Lernen
{
    /// <summary>Erhöhen, wenn sich die Schätzung selbst ändert. Kämpfe mit anderer Nummer zählen dann nicht mehr.</summary>
    private const string Rechnung = "1";
    private const string Kopf = "Zeit;Version;Jahr;Eigener König;Gegner;Rechnung;Grundwert;Angezeigt;Ergebnis;Rest des Siegers;Gewicht";
    private const string KopfAuswertung = "Eigener König;Gegner;Kämpfe;Gewonnen;Mit Vorhersage;Sieger richtig vorhergesagt;Abweichung ohne Lernen %;Abweichung der Vorhersage %;Anpassung jetzt %";
    private static readonly CultureInfo Zahlen = CultureInfo.GetCultureInfo("de-DE");

    private static readonly List<Kampfergebnis> _kaempfe = new();
    private static readonly List<string> _offen = new(); // noch nicht gespeichert, z.B. weil die Datei in Excel offen ist
    private static Lernregel.Gelerntes _gelernt; // null = seit dem letzten Kampf noch nicht ausgewertet
    private static bool _geladen;
    private static (string Eigener, int Kaempfe, bool Deutsch) _berichtFuer;
    private static string _bericht = "";

    private static string Datei => Path.Combine(Paths.BepInExRootPath, "Kampfwissen.csv");
    private static string Uebersicht => Path.Combine(Paths.BepInExRootPath, "Kampfauswertung.csv");

    public static bool An => Plugin.Settings.Learn.Value && Kampfstaerke.Vollstaendig;

    /// <summary>Die beiden Könige des anstehenden Kampfs, wie das Spiel sie intern nennt.</summary>
    public static (string Eigener, string Gegner) Paarung => (Wave.PlayerKing?.Owner.ToString() ?? "", Wave.WaveKing?.Owner.ToString() ?? "");

    /// <summary>Damit ist die gerechnete Gesamtstärke malzunehmen, 1 = nichts gelernt. Kämpfe mit Mauer verlaufen anders als alle anderen, dort gilt das Gelernte nicht.</summary>
    public static double Faktor(bool mitMauer)
    {
        if (!An || mitMauer || Truppenwerte.Mehrspieler) return 1;
        Laden();
        var paar = Paarung;
        if (paar.Eigener.Length == 0 || paar.Gegner.Length == 0) return 1;
        return Gelernt.Faktor(paar.Eigener, paar.Gegner);
    }

    private static Lernregel.Gelerntes Gelernt => _gelernt ??= Lernregel.Auswerten(_kaempfe.Where(k => k.Gewicht > 0).ToList());

    /// <summary>Hinweis unter der Gesamtstärke, null = noch nichts gelernt.</summary>
    public static string Hinweis()
    {
        if (!An || Truppenwerte.Mehrspieler) return null;
        Laden();
        int n = _kaempfe.Count(k => k.Gewicht > 0);
        if (n == 0) return null;
        string text = n == 1 ? T("gelernt aus 1 Kampf", "learned from 1 battle") : T("gelernt aus ", "learned from ") + PercentMode.FormatNumber(n) + T(" Kämpfen", " battles");
        var (eigener, gegner) = Paarung;
        int paar = _kaempfe.Count(k => k.Gewicht > 0 && k.Eigener == eigener && k.Gegner == gegner);
        return text + T($", davon {paar} in dieser Paarung", $", {paar} of them in this matchup");
    }

    /// <summary>Nach einem Kampf. grundwert und angezeigt = Schätzung davor ohne und mit Gelerntem, rest = überlebender Anteil des Siegers.</summary>
    public static void Merken(string zeit, int jahr, (string Eigener, string Gegner) paar, double grundwert, double angezeigt, bool gewonnen, double rest, bool mitMauer)
    {
        if (!An || !(grundwert > 0) || double.IsInfinity(grundwert) || paar.Eigener.Length == 0 || paar.Gegner.Length == 0) return;
        Laden();
        var k = new Kampfergebnis
        {
            Eigener = paar.Eigener, Gegner = paar.Gegner, Jahr = jahr, Grundwert = grundwert, Angezeigt = angezeigt, Gewonnen = gewonnen, Rest = Math.Clamp(rest, 0, 1), Gewicht = mitMauer ? 0 : 1,
        };
        double vorher = Gelernt.Faktor(k.Eigener, k.Gegner);
        _kaempfe.Add(k);
        _gelernt = null;
        double jetzt = Gelernt.Faktor(k.Eigener, k.Gegner);
        _offen.Add(string.Join(";", zeit, Plugin.Version, jahr.ToString(Zahlen), k.Eigener, k.Gegner, Rechnung, Zahl(k.Grundwert), Zahl(k.Angezeigt),
            gewonnen ? "gewonnen" : "verloren", Zahl(k.Rest), Zahl(k.Gewicht)));
        Plugin.Logger.LogInfo($"Kampf ausgewertet ({k.Eigener} gegen {k.Gegner}): vorhergesagt {Prozent(angezeigt)}, laut Ausgang etwa {Prozent(Lernregel.Tatsaechlich(gewonnen, k.Rest))}, "
            + $"Sieger {(k.Richtig ? "richtig" : "falsch")}. Anpassung für diese Paarung: {Prozent(vorher)} -> {Prozent(jetzt)}, {_kaempfe.Count} Kämpfe.");
        Speichern();
    }

    // ---------- Dateien ----------

    private static void Laden()
    {
        if (_geladen) return;
        _geladen = true;
        try
        {
            if (!File.Exists(Datei)) return;
            using var strom = new FileStream(Datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); // auch, wenn sie in Excel offen ist
            using var leser = new StreamReader(strom, Encoding.UTF8);
            leser.ReadLine();
            int unlesbar = 0;
            while (leser.ReadLine() is { } zeile)
            {
                if (zeile.Length == 0) continue;
                var f = zeile.Split(';');
                if (f.Length < 11 || !Lies(f[6], out double grund) || !(grund > 0) || !Lies(f[9], out double rest) || !Lies(f[10], out double gewicht) || !(gewicht >= 0)
                    || f[8] is not ("gewonnen" or "verloren")) { unlesbar++; continue; }
                if (f[5] != Rechnung) continue;
                Lies(f[7], out double angezeigt);
                int.TryParse(f[2], NumberStyles.Integer, Zahlen, out int jahr);
                _kaempfe.Add(new Kampfergebnis
                {
                    Eigener = f[3], Gegner = f[4], Jahr = jahr, Grundwert = grund, Angezeigt = angezeigt, Gewonnen = f[8] == "gewonnen", Rest = Math.Clamp(rest, 0, 1), Gewicht = Math.Min(1, gewicht),
                });
            }
            Plugin.Logger.LogInfo($"Kampfwissen: {_kaempfe.Count} Kämpfe geladen" + (unlesbar > 0 ? $", {unlesbar} Zeilen nicht lesbar." : "."));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Kampfwissen nicht lesbar: " + e.Message); }
    }

    private static void Speichern()
    {
        try
        {
            bool neu = !File.Exists(Datei);
            using (var datei = new StreamWriter(Datei, true, new UTF8Encoding(neu)))
            {
                if (neu) datei.WriteLine(Kopf);
                foreach (string zeile in _offen) datei.WriteLine(zeile);
            }
            _offen.Clear();
        }
        catch (IOException e) { Plugin.Logger.LogWarning("Kampfwissen wird nach dem nächsten Kampf gespeichert: " + e.Message); }
        try { File.WriteAllLines(Uebersicht, Auswertung(), new UTF8Encoding(true)); }
        catch (IOException e) { Plugin.Logger.LogWarning("Kampfauswertung nicht geschrieben: " + e.Message); }
    }

    /// <summary>Tabelle: jeder eigene König gegen alle und gegen jeden Gegner, dazu jeder Gegner über alle eigenen Könige.</summary>
    private static IEnumerable<string> Auswertung()
    {
        yield return KopfAuswertung;
        yield return Reihe(T("alle", "all"), T("alle", "all"), _kaempfe, double.NaN);
        foreach (var eigene in _kaempfe.GroupBy(k => k.Eigener).OrderByDescending(g => g.Count()))
        {
            yield return Reihe(Name(eigene.Key), T("alle", "all"), eigene.ToList(), double.NaN);
            foreach (var paar in eigene.GroupBy(k => k.Gegner).OrderByDescending(g => g.Count()))
                yield return Reihe(Name(eigene.Key), Name(paar.Key), paar.ToList(), Gelernt.Faktor(eigene.Key, paar.Key));
        }
        foreach (var gegner in _kaempfe.GroupBy(k => k.Gegner).OrderByDescending(g => g.Count()))
            yield return Reihe(T("alle", "all"), Name(gegner.Key), gegner.ToList(), double.NaN);

        static string Reihe(string eigener, string gegner, List<Kampfergebnis> liste, double faktor)
        {
            var mit = liste.Where(k => k.Angezeigt > 0).ToList();
            return string.Join(";", eigener, gegner, liste.Count, liste.Count(k => k.Gewonnen), mit.Count, mit.Count(k => k.Richtig),
                Abweichung(liste, k => k.Grundwert), Abweichung(mit, k => k.Angezeigt), double.IsNaN(faktor) ? "" : ((faktor - 1) * 100).ToString("0", Zahlen));
        }

        static string Abweichung(List<Kampfergebnis> liste, Func<Kampfergebnis, double> wert)
            => liste.Count == 0 ? "" : ((Math.Exp(liste.Average(k => Math.Abs(Lernregel.Fehler(new Kampfergebnis { Grundwert = wert(k), Gewonnen = k.Gewonnen, Rest = k.Rest })))) - 1) * 100).ToString("0", Zahlen);
    }

    // ---------- Anzeige ----------

    /// <summary>Auswertung für den König, der gerade gespielt wird, eine Zeile je Gegner. Leer = noch nichts gelernt.</summary>
    public static string Bericht()
    {
        if (!An) return "";
        Laden();
        string eigener = Paarung.Eigener;
        bool mauer = EigeneArmee.Letzte?.Mauer > 0;
        var fuer = (eigener, mauer ? -_kaempfe.Count : _kaempfe.Count, Spielsprache.Deutsch);
        if (_berichtFuer == fuer) return _bericht;
        _bericht = Bericht(eigener);
        if (mauer && _bericht.Length > 0) _bericht += "\n" + T("Mit einer Mauer gilt diese Anpassung nicht.", "This adjustment does not apply with a wall.");
        _berichtFuer = fuer;
        return _bericht;
    }

    private static string Bericht(string eigener)
    {
        var liste = _kaempfe.Where(k => k.Eigener == eigener).ToList();
        if (liste.Count == 0) return eigener.Length == 0 ? "" : "\n\n" + T("Mit deinem König ist noch kein Kampf ausgewertet.", "No battle with your king has been evaluated yet.");
        var text = new StringBuilder("\n\n" + T("Ausgewertete Kämpfe mit ", "Evaluated battles as ") + Name(eigener) + ": " + liste.Count);
        var mit = liste.Where(k => k.Angezeigt > 0).ToList();
        if (mit.Count > 0) text.Append('\n').Append(T("Sieger richtig vorhergesagt: ", "Winner predicted correctly: ")).Append(mit.Count(k => k.Richtig)).Append(T(" von ", " of ")).Append(mit.Count);
        text.Append('\n').Append(T("Gelernte Anpassung der Gesamtstärke:", "Learned adjustment of the total strength:"));
        foreach (var g in liste.GroupBy(k => k.Gegner).OrderByDescending(g => g.Count()))
        {
            int siege = g.Count(k => k.Gewonnen);
            text.Append('\n').Append(Name(g.Key)).Append(": ").Append(Prozent(Gelernt.Faktor(eigener, g.Key)))
                .Append(T($" ({siege} von {g.Count()} gewonnen)", $" (won {siege} of {g.Count()})"));
        }
        return text.ToString();
    }

    private static string Name(string intern)
    {
        try
        {
            if (Enum.TryParse(intern, out CardOwnership wer))
            {
                string name = KingManager.kings?.GetEntry(wer)?.King?.name;
                if (!string.IsNullOrWhiteSpace(name)) return name.Replace(';', ',');
            }
        }
        catch { } // Spiel noch nicht bereit: interner Name
        return intern;
    }

    private static string Prozent(double verhaeltnis)
    {
        double p = Math.Round((verhaeltnis - 1) * 100);
        return verhaeltnis > 0 ? (p > 0 ? "+" : p < 0 ? "-" : "") + (p != 0 && Spielsprache.Deutsch ? " " : "") + PercentMode.FormatNumber(Math.Abs(p)) + PercentMode.Einheit("%") : T("unbekannt", "unknown");
    }

    private static string Zahl(double x) => x.ToString("0.####", Zahlen);
    private static bool Lies(string text, out double x) => double.TryParse(text, NumberStyles.Float, Zahlen, out x);
    private static string T(string de, string en) => Spielsprache.Deutsch ? de : en;
}
