using System;
using Core.Kingdoms;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Hinweis zwischen den Kämpfen, dass sie mit den aktuellen Feldern praktisch nicht mehr zu verlieren sind. Beweisen
/// lässt sich das nicht, weil im späten Endlosmodus beide Seiten mit einem Treffer töten. Der Hinweis erscheint, wenn
/// - die Gegner nicht mehr stärker werden (alle ihre Werte liegen an den Grenzen des Spiels),
/// - mindestens ein Truppenfeld ebenfalls an diesen Grenzen liegt und
/// - die letzten Kämpfe alle gewonnen wurden, ohne die ganze Armee zu verlieren.
/// </summary>
internal static class SiegInfo
{
    private const int AbJahr = 105;   // ab hier wachsen die Gegner rechnerisch nicht mehr
    private const int VolleTruppe = 999;
    private const int Kaempfe = 20;   // so viele Siege in Folge
    private const float Pause = 1f;   // Sekunden zwischen zwei Prüfungen

    private static float _naechste;
    private static bool _sicher;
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
                bool sicher = Pruefen(data);
                if (sicher != _sicher) Plugin.Logger.LogInfo("Sieg-Info: Kämpfe praktisch nicht mehr verlierbar: " + (sicher ? "ja" : "nein"));
                _sicher = sicher;
            }
            Sichtbar = _sicher;
        }
        catch (Exception e)
        {
            Sichtbar = false;
            _sicher = false;
            _naechste = Time.unscaledTime + 5f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Sieg-Info: " + e.Message);
        }
    }

    private static bool Pruefen(Core.GameplayData data)
    {
        if (data.Wave + 1 < AbJahr || !NurSiege(data) || !StarkesFeld()) return false; // Wave zählt ab 0
        // Alle 33 Jahre setzt das Spiel die Leben bei einer Niederlage auf 0.
        var kampf = Core.Wave.GetCurrentWaveType();
        _endgueltig = kampf != null && kampf.Type == Core.WaveType.EndlessVictory && (data.Wave + 1) / 11 % 3 == 0;
        return true;
    }

    private static bool NurSiege(Core.GameplayData data)
    {
        var kaempfe = data.Waves;
        if (kaempfe == null) return false;
        int siege = 0;
        for (int i = kaempfe.Count - 1; i >= 0 && siege < Kaempfe; i--)
        {
            var k = kaempfe[i];
            if (k == null || k.WaveNumber > data.Wave || k.Status == WaveStatus.Not_Started) continue;
            if (k.Status != WaveStatus.Won || k.AlliedTroopLossState == Core.AlliedTroopLossState.AllAlliedTroopsLost) return false;
            siege++;
        }
        return siege == Kaempfe;
    }

    private static bool StarkesFeld()
    {
        var regeln = Core.Wave.Options;
        var felder = KingdomAreaManager.areas;
        if (regeln == null || felder == null) return false;
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || feld.IsCastle || !feld.IsTroop) continue;
            if (feld.GetTroopCount() < VolleTruppe) continue;
            var einheit = feld.GetFirstAlive();
            if (einheit != null && einheit.GetMaxHP() >= regeln.HPCap && einheit.GetAttackStrength() >= regeln.StrengthCap
                && einheit.GetAttackSpeed() >= regeln.HitsPerSecondCap) return true;
        }
        return false;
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
        string titel = de ? "Kämpfe praktisch nicht mehr verlierbar" : "You can hardly lose a battle anymore";
        string text = de ? "Gilt für deine aktuellen Felder, ist aber keine Garantie." : "Based on your current plots, but not a guarantee.";
        if (_endgueltig)
            text += de ? "\nAchtung: Eine Niederlage in diesem Jahr beendet den Durchgang sofort." : "\nWarning: a defeat this year ends the run immediately.";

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
            hText = Mathf.Ceil(_text.CalcHeight(new GUIContent(text), innen));
            w = innen + 2f * rand;
            abstand = Mathf.Round(4f * ui);
            if (Spielfeld.Frei(new Rect(obenRechts.x - w, obenRechts.y, w, hTitel + abstand + hText + 2f * rand))) break;
        }
        if (obenRechts.y + hTitel + abstand + hText + 2f * rand > Gegnervorschau.Oben) return; // die Tafeln sind gerade nach oben ausgewichen
        var tafel = new Rect(Mathf.Max(0f, Mathf.Round(obenRechts.x - w)), Mathf.Round(obenRechts.y), w, hTitel + abstand + hText + 2f * rand);

        // Unter der Maus fast durchsichtig, damit man das Spiel dahinter sieht.
        var maus = Input.mousePosition;
        var farbe = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, tafel.Contains(new Vector2(maus.x, Screen.height - maus.y)) ? 0.2f : 1f);
        GUI.Box(tafel, "", Gegnervorschau.Feld);
        Gegnervorschau.Schreiben(new Rect(tafel.x + rand, tafel.y + rand, innen, hTitel), titel, _titel);
        Gegnervorschau.Schreiben(new Rect(tafel.x + rand, tafel.y + rand + hTitel + abstand, innen, hText), text, _text);
        GUI.color = farbe;
    }
}
