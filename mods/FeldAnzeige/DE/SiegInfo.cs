using System;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Hinweis zwischen den Kämpfen, dass die Gegner nicht mehr stärker werden: Truppengröße, Schaden und Gesundheit liegen ab dem
/// berechneten Jahr dauerhaft an den Grenzen des Spiels.
/// </summary>
internal static class SiegInfo
{
    // Schwächste und teuerste Truppe, die als Gegner antreten kann. Erst wenn auch sie an der Grenze liegt, wächst nichts mehr.
    private const double KleinstesLeben = 6, KleinsterSchaden = 1;
    private const int HoechsteKosten = 11;
    private const int LetztesJahr = 1000; // so weit wird gesucht
    private const float Pause = 1f;   // Sekunden zwischen zwei Prüfungen

    private static float _naechste;
    private static bool _amLimit;
    private static IntPtr _schwierigkeit; // zu der das berechnete Jahr gehört
    private static int _abJahr;
    private static bool _endgueltig;  // Niederlage in diesem Jahr beendet den Durchgang
    private static bool _fehlerGemeldet;
    private static GUIStyle _titel, _text;

    private static FieldSettings S => Plugin.Settings;

    /// <summary>true = der Hinweis ist jetzt zu zeichnen.</summary>
    public static bool Sichtbar { get; private set; }

    public static void Umschalten()
    {
        S.VictoryInfo.Value = !S.VictoryInfo.Value;
        _naechste = 0f;
        Plugin.Logger.LogInfo("Sieg-Info: " + (S.VictoryInfo.Value ? "an" : "aus"));
    }

    public static void StileVerwerfen() => _titel = null;

    /// <summary>Einmal pro Bild.</summary>
    public static void Tick()
    {
        try
        {
            var data = Core.Wave.Data;
            if (!S.VictoryInfo.Value || data == null || data.Running || data.IsMultiplayer || GameplayUI.Instance == null)
            {
                Sichtbar = false;
                _naechste = 0f;
                return;
            }
            if (Time.unscaledTime >= _naechste)
            {
                _naechste = Time.unscaledTime + Pause;
                bool amLimit = Pruefen(data);
                if (amLimit != _amLimit) Plugin.Logger.LogInfo($"Sieg-Info: Gegner werden nicht mehr stärker (ab Jahr {_abJahr}): " + (amLimit ? "ja" : "nein"));
                _amLimit = amLimit;
            }
            Sichtbar = _amLimit;
        }
        catch (Exception e)
        {
            Sichtbar = false;
            _amLimit = false;
            _naechste = Time.unscaledTime + 5f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Sieg-Info: " + e.Message);
        }
    }

    private static bool Pruefen(Core.GameplayData data)
    {
        var regeln = Core.Wave.Options;
        var schwierigkeit = data.Difficulty;
        if (regeln == null || schwierigkeit == null) return false;
        if (schwierigkeit.Pointer != _schwierigkeit)
        {
            _abJahr = Grenzjahr(regeln, schwierigkeit);
            _schwierigkeit = schwierigkeit.Pointer;
        }
        if (_abJahr == 0 || data.Wave + 1 < _abJahr) return false; // Wave zählt ab 0
        // Alle 33 Jahre setzt das Spiel die Leben bei einer Niederlage auf 0.
        var kampf = Core.Wave.GetCurrentWaveType();
        _endgueltig = kampf != null && kampf.Type == Core.WaveType.EndlessVictory && (data.Wave + 1) / 11 % 3 == 0;
        return true;
    }

    /// <summary>
    /// Erstes Jahr, in dem die Punkte für 999 Truppen jeder Art reichen (GameplayData.CalculateTroopPoints) und die Verstärkung
    /// (Wave.GenerateBoosts) auch die schwächste Truppe bei Leben und Schaden an die Grenze bringt. Danach wächst beides nur weiter.
    /// </summary>
    /// <returns>0 = nie.</returns>
    private static int Grenzjahr(Core.Levels.WaveOptionsSo regeln, Difficulty.DifficultyLevelSO schwierigkeit)
    {
        var stufe = schwierigkeit.WaveBoost; // Zuwachs je Jahr
        var endlos = regeln.EndlessGain;     // Zuwachs nach dem Sieg, mal einer Fibonacci-artigen Folge
        double vorher = 1, folge = 1.5, faktor = regeln.FibonacciMultiplier;
        for (int jahr = 1; jahr <= LetztesJahr; jahr++)
        {
            int welle = jahr - 1, n = welle - regeln.VictoryWave - 1; // letztes Glied der Folge in diesem Jahr
            if (n >= 2)
            {
                if (regeln.EndlessCycle > 0 && n % regeln.EndlessCycle == 0) faktor *= 1.5;
                (vorher, folge) = (folge, vorher * faktor + folge);
            }
            double dazu = n >= 2 ? folge : 0;
            double leben = (1 + (stufe.HPBoost - 1) * jahr) * (1 + (endlos.HPBoost - 1) * dazu);
            double schaden = (1 + (stufe.AttackStrengthBoost - 1) * jahr) * (1 + (endlos.AttackStrengthBoost - 1) * dazu);
            double punkte = regeln.StartPoints + Math.Pow(jahr, regeln.PointPow) + welle * schwierigkeit.EnemyTroopMultiplier;
            if (leben * KleinstesLeben >= regeln.EnemyHPCap && schaden * KleinsterSchaden >= regeln.StrengthCap
                && punkte >= (double)regeln.MaxUnits * HoechsteKosten) return jahr;
        }
        return 0;
    }

    /// <summary>Aus OnGUI aufrufen, wenn Sichtbar gesetzt ist. Nimmt keine Mausklicks an.</summary>
    /// <param name="obenRechts">rechte obere Ecke des Hinweises (GUI-Koordinaten)</param>
    public static void Zeichnen(Font schrift, Vector2 obenRechts)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (_titel == null)
        {
            _text = Gegnervorschau.Stil(schrift, Color.white, TextAnchor.UpperLeft);
            _text.wordWrap = true;
            _titel = Gegnervorschau.Stil(schrift, new Color(0.95f, 0.76f, 0.19f), TextAnchor.UpperLeft);
            _titel.wordWrap = true;
        }
        bool de = Spielsprache.Deutsch;
        string titel = de ? "Gegnerische Truppen werden nicht mehr stärker in Bezug auf Truppengröße, maximalen Schaden und maximale Gesundheit"
            : "Enemy troops no longer get stronger in terms of army size, maximum damage and maximum health";
        string text = !_endgueltig ? "" : de ? "Achtung: Eine Niederlage in diesem Jahr beendet den Durchgang sofort." : "Warning: a defeat this year ends the run immediately.";

        // Schmal genug, um rechts neben der Ecke des Spielfelds Platz zu haben, auf schmalen Bildschirmen auch kleiner
        float rand = 0f, innen = 0f, hTitel = 0f, hText = 0f, w = 0f, abstand = 0f;
        foreach (float g in Spielfeld.Groessen)
        {
            if (!Spielfeld.Lesbar(g, 14f * Schrift.Aufloesung)) break;
            float ui = Schrift.Aufloesung * g;
            _titel.fontSize = Mathf.RoundToInt(16f * ui);
            _text.fontSize = Mathf.RoundToInt(14f * ui);
            rand = Mathf.Round(8f * ui);
            innen = Mathf.Round(210f * ui);
            hTitel = Mathf.Ceil(_titel.CalcHeight(new GUIContent(titel), innen));
            hText = text.Length == 0 ? 0f : Mathf.Ceil(_text.CalcHeight(new GUIContent(text), innen));
            w = innen + 2f * rand;
            abstand = text.Length == 0 ? 0f : Mathf.Round(4f * ui);
            if (Spielfeld.Frei(new Rect(obenRechts.x - w, obenRechts.y, w, hTitel + abstand + hText + 2f * rand))) break;
        }
        if (obenRechts.y + hTitel + abstand + hText + 2f * rand > Gegnervorschau.Oben) return; // die Tafeln sind gerade nach oben ausgewichen
        var tafel = new Rect(Mathf.Max(0f, Mathf.Round(obenRechts.x - w)), Mathf.Round(obenRechts.y), w, hTitel + abstand + hText + 2f * rand);

        if (Spieltexte.Verdeckt(tafel)) return;

        // Unter der Maus fast durchsichtig, damit man das Spiel dahinter sieht.
        var maus = Input.mousePosition;
        var farbe = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, tafel.Contains(new Vector2(maus.x, Screen.height - maus.y)) ? 0.2f : 1f);
        GUI.Box(tafel, "", Gegnervorschau.Feld);
        Gegnervorschau.Schreiben(new Rect(tafel.x + rand, tafel.y + rand, innen, hTitel), titel, _titel);
        if (text.Length > 0) Gegnervorschau.Schreiben(new Rect(tafel.x + rand, tafel.y + rand + hTitel + abstand, innen, hText), text, _text);
        GUI.color = farbe;
    }
}
