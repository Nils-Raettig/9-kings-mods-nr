using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>Zahlen hinter der Schätzung vor dem Kampf (siehe Kampfstaerke).</summary>
internal sealed class Vorschauwerte
{
    internal struct Seite
    {
        /// <summary>JeTreffer = durchschnittlicher Schaden, Haltbar = Treffer, die alle zusammen aushalten, Beginn = Sekunden bis zum Angriff.</summary>
        public double Anzahl, Leben, Schaden, Angriffe, JeTreffer, Haltbar, Beginn, Verzauberungen;
        /// <summary>Stärkste Einheit, getroffene Einheiten je Angriff und Verstärkung in Prozent je Sekunde (siehe Flaeche).</summary>
        public double HoechstesLeben, JeAngriff, Verstaerkung;
        /// <summary>Anzahl je Art.</summary>
        public string Arten;
    }

    /// <summary>Verhältnis zum Gegner, 1 = gleich stark, 0 = unbekannt.</summary>
    public double Staerke, StaerkeTruppen, OhneReichweite, OhneFlaeche;
    /// <summary>Gesamtstärke ohne das, was aus früheren Kämpfen gelernt ist.</summary>
    public double Grundwert;
    public Seite Eigene, Gegner;
    /// <summary>Treffer, die die eigene Mauer aushält, 0 = keine Mauer.</summary>
    public double Mauer;
}

/// <summary>
/// Schreibt nach jedem Kampf eine Zeile in BepInEx\Kampfprotokoll.csv: die geschätzte Stärke und die Werte beider Armeen vor
/// dem Kampf, dazu Ausgang, Dauer und Überlebende. Damit lässt sich die Schätzung an echten Kämpfen prüfen.
/// </summary>
internal static class Kampfprotokoll
{
    private const string Kopf = "Zeit;Version;Jahr;Gegner;Stärke angezeigt %;Nur Truppen %;Ohne Reichweite %;Ohne Fläche und Verstärkung %;Bei Kampfbeginn %;Ergebnis;Dauer s;"
        + "Eigene zu Beginn;Eigene übrig;Gegner zu Beginn;Gegner übrig;"
        + "Eigene Truppen;Eigenes Leben;Eigener Schaden;Eigene Angriffe/s;Eigener Schaden je Treffer;Eigene Haltbarkeit;Eigener Angriffsbeginn s;Eigene Verzauberungen je Einheit;"
        + "Eigenes höchstes Leben;Eigene Treffer je Angriff;Eigene Verstärkung %/s;Eigene Arten;"
        + "Gegnerische Truppen;Gegnerisches Leben;Gegnerischer Schaden;Gegnerische Angriffe/s;Gegnerischer Schaden je Treffer;Gegnerische Haltbarkeit;Gegnerischer Angriffsbeginn s;Gegnerische Verzauberungen je Einheit;"
        + "Gegnerisches höchstes Leben;Gegnerische Treffer je Angriff;Gegnerische Verstärkung %/s;Gegnerische Arten";

    private static IntPtr _durchlauf;
    private static int _eigeneUebrig, _gegnerUebrig; // zuletzt im laufenden Kampf gesehen
    private static float _ende;
    private static bool _lief, _gekaempft, _geschrieben, _fehlerGemeldet;
    private static Vorschauwerte _vorher;
    private static double _beimBeginn;
    private static float _beginn;
    private static int _jahr;
    private static string _gegner = "";
    private static (string Eigener, string Gegner) _paarung;
    private static bool _mehrspieler;
    private static Core.WaveProperties _welle; // darin vermerkt das Spiel den Ausgang dieses Jahres
    private static bool _welleOffen;
    private static int _eigeneZuBeginn, _gegnerZuBeginn;

    /// <summary>Hält die Mauer, sagt die Zahl der Überlebenden nichts darüber, wie knapp der Sieg war: Die Truppen davor fallen immer zuerst.</summary>
    private static bool _mauerSteht;

    /// <summary>Anpassung durch das Gelernte, mit der dieser Kampf begann.</summary>
    public static double Anpassung => _vorher is { Grundwert: > 0, Staerke: > 0 } v ? v.Staerke / v.Grundwert : 1;

    private static string Datei => Path.Combine(Paths.BepInExRootPath, "Kampfprotokoll.csv");

    /// <summary>Erster Vergleich im Kampf. Darin stecken schon die Effekte, die nach der Vorschau noch auf die Felder wirkten.</summary>
    public static void Kampfstand(double verhaeltnis)
    {
        if (_gekaempft && _beimBeginn == 0) _beimBeginn = verhaeltnis;
    }

    /// <summary>Einmal pro Bild, vor den Tafeln.</summary>
    public static void Tick()
    {
        if (!Plugin.Settings.BattleRecord.Value && !Lernen.An) { _lief = _gekaempft = false; return; }
        try { Pruefen(); }
        catch (Exception e)
        {
            _gekaempft = false;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Kampfprotokoll: " + e.Message);
        }
    }

    private static void Pruefen()
    {
        var data = Core.Wave.Data;
        if (data == null) { _lief = _gekaempft = false; return; }
        if (data.Pointer != _durchlauf)
        {
            _durchlauf = data.Pointer;
            _lief = _gekaempft = false; // anderer Durchlauf geladen
        }
        bool laeuft = data.Running;
        if (laeuft && !_lief)
        {
            _vorher = EigeneArmee.Letzte;
            EigeneArmee.Vergessen();
            _gekaempft = _geschrieben = false;
            _beimBeginn = 0;
            _mauerSteht = false;
            _jahr = data.Wave + 1;
            _gegner = Gegnervorschau.Koenig();
            _welle = Core.Wave.GetCurrentWaveType();
            _welleOffen = _welle != null && _welle.Status == WaveStatus.Not_Started;
        }
        _lief = laeuft;

        if (!_gekaempft)
        {
            if (_geschrieben || !laeuft || !data.CombatOn || Core.Wave.EnemiesAlive <= 0) return;
            _gekaempft = true;
            _beginn = _ende = Time.time;
            _eigeneZuBeginn = _eigeneUebrig = Core.Wave.AlliesAlive;
            _gegnerZuBeginn = _gegnerUebrig = Core.Wave.EnemiesAlive;
            _paarung = Lernen.Paarung;
            _mehrspieler = Truppenwerte.Mehrspieler;
            if (Plugin.Settings.BattleRecord.Value) Kampfaufnahme.Beginnen();
            return;
        }
        if (laeuft)
        {
            _eigeneUebrig = Core.Wave.AlliesAlive;
            _gegnerUebrig = Core.Wave.EnemiesAlive;
            _ende = Time.time;
            _mauerSteht = _vorher?.Mauer > 0 && Core.Entities.Walls.Instance is var mauer && mauer != null && mauer.CurrentHP > 0;
            if (Plugin.Settings.BattleRecord.Value) Kampfaufnahme.Tick();
        }
        else
        {
            // Der Kampf endete zwischen zwei Bildern. Danach setzt das Spiel seine Zähler zurück, dann gelten die letzten Werte.
            _eigeneUebrig = Math.Min(_eigeneUebrig, Core.Wave.AlliesAlive);
            if (_eigeneUebrig > 0) _gegnerUebrig = Math.Min(_gegnerUebrig, Core.Wave.EnemiesAlive);
        }
        if (KampfPhase.ImKampf || (laeuft && GameplayUI.ShowingSingleUI)) return;
        _gekaempft = false;
        _geschrieben = true;
        Schreiben();
    }

    /// <summary>
    /// Ausgang, wie ihn das Spiel wertet, null = unbekannt. Die gezählten Überlebenden reichen dafür nicht: Burg, Türme und
    /// herbeigerufene Truppen zählt das Spiel mit, deshalb stehen nach einer Niederlage oft noch einige eigene.
    /// </summary>
    private static bool? Sieg()
    {
        if (_welleOffen && _welle.Status == WaveStatus.Won) return true;
        if (_welleOffen && _welle.Status == WaveStatus.Lost) return _eigeneUebrig <= Math.Max(HoechstensNachNiederlage, _eigeneZuBeginn * AnteilNachNiederlage) ? false : null; // sonst aufgegeben
        return _gegnerUebrig <= 0 ? true : _eigeneUebrig <= 0 ? false : null;
    }

    private const int HoechstensNachNiederlage = 20;
    private const double AnteilNachNiederlage = 0.1;

    private static void Schreiben()
    {
        int eigene = _eigeneUebrig, gegner = _gegnerUebrig;
        bool? sieg = Sieg();
        string ergebnis = sieg switch { true => "gewonnen", false => "verloren", _ => "abgebrochen" };
        var v = _vorher ?? new Vorschauwerte();
        string zeit = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        if (sieg is { } gewonnen && !_mehrspieler)
            Lernen.Merken(zeit, _jahr, _paarung, v, gewonnen, gewonnen ? _mauerSteht ? 1 : (double)eigene / Math.Max(1, _eigeneZuBeginn) : (double)gegner / Math.Max(1, _gegnerZuBeginn));
        if (!Plugin.Settings.BattleRecord.Value) return;
        double dauer = _ende - _beginn; // Spielzeit, unabhängig vom eingestellten Tempo
        var zeile = new StringBuilder();
        void Feld(string text) => zeile.Append(zeile.Length > 0 ? ";" : "").Append(text.Replace(';', ','));
        void Zahl(double wert) => Feld(wert.ToString(Math.Abs(wert) >= 1e15 ? "0.###E+0" : "0.##", CultureInfo.GetCultureInfo("de-DE")));
        void Prozent(double verhaeltnis) { if (verhaeltnis > 0) Zahl(Math.Round((verhaeltnis - 1) * 100)); else Feld(""); }
        void Seite(Vorschauwerte.Seite s)
        {
            Zahl(s.Anzahl); Zahl(s.Leben); Zahl(s.Schaden); Zahl(s.Angriffe); Zahl(s.JeTreffer); Zahl(s.Haltbar); Zahl(s.Beginn); Zahl(s.Verzauberungen);
            Zahl(s.HoechstesLeben); Zahl(s.JeAngriff); Zahl(s.Verstaerkung); Feld(s.Arten ?? "");
        }
        Feld(zeit);
        Feld(Plugin.Version);
        Zahl(_jahr);
        Feld(_gegner);
        Prozent(v.Staerke); Prozent(v.StaerkeTruppen); Prozent(v.OhneReichweite); Prozent(v.OhneFlaeche); Prozent(_beimBeginn);
        Feld(ergebnis);
        Zahl(dauer);
        Zahl(_eigeneZuBeginn); Zahl(eigene); Zahl(_gegnerZuBeginn); Zahl(gegner);
        Seite(v.Eigene);
        Seite(v.Gegner);

        if (File.Exists(Datei) && !File.ReadLines(Datei).FirstOrDefault("").Equals(Kopf, StringComparison.Ordinal))
        {
            // Datei einer früheren Version mit anderen Spalten: unter ihrem Datum aufheben und neu beginnen
            File.Move(Datei, Path.Combine(Paths.BepInExRootPath, $"Kampfprotokoll_bis_{File.GetLastWriteTime(Datei):yyyy-MM-dd_HH-mm-ss}.csv"), true);
        }
        bool neu = !File.Exists(Datei);
        using (var datei = new StreamWriter(Datei, true, new UTF8Encoding(neu))) // mit Kennung am Anfang, damit Excel die Umlaute erkennt
        {
            if (neu) datei.WriteLine(Kopf);
            datei.WriteLine(zeile.ToString());
        }
        Kampfaufnahme.Schreiben(zeit, _jahr);
        string Kurz(double x) => x > 0 ? Math.Round((x - 1) * 100).ToString("+0;-0;0", CultureInfo.InvariantCulture) + " %" : "unbekannt";
        Plugin.Logger.LogInfo($"Kampf im Jahr {_jahr} {ergebnis} nach {dauer:0.0} s. Geschätzte Stärke {Kurz(v.Staerke)} (ohne Reichweite {Kurz(v.OhneReichweite)}, bei Kampfbeginn {Kurz(_beimBeginn)}), "
            + $"eigene {_eigeneZuBeginn} -> {eigene}, Gegner {_gegnerZuBeginn} -> {gegner}.");
    }
}
