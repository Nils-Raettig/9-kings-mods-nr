using System;
using GameplayInterface;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zwei Zeilen unter dem gegnerischen Balken der Kampfanzeige: Leben und Schaden der noch lebenden Gegner,
/// jeweils der höchste Wert eines einzelnen Gegners und die Summe aller (siehe Heereswerte).
/// Zu Beginn stellt das Spiel höchstens 999 Gegner auf (WaveOptionsSo.MaxUnits, das ganze Heer zusammen), dazu kommen
/// Bosse. Im Kampf herbeigerufene Gegner (Warper, Kobolde der Bosse) zählen zusätzlich, es können also mehr werden.
/// </summary>
internal static class Truppenwerte
{
    private const string ZeilenName = "NineKingsTruppenwerte";
    private const float Pause = 0.5f;    // Sekunden zwischen zwei Durchgängen

    private static GameplayUI_BattleBar _balken;
    private static TMP_Text _zeile;
    private static readonly Heereswerte _zaehler = new();
    private static float _wiederAb;
    private static bool _warVoll;
    private static int _gesamt;
    private static bool _fehlerGemeldet;

    /// <summary>Das Spiel hat den Balken neu beschriftet. Bei vollzähligem Heer beginnt ein neuer Kampf: sofort zählen.</summary>
    public static void Balken(GameplayUI_BattleBar balken)
    {
        _balken = balken;
        int gesamt = Core.Wave.TotalEnemies;
        bool voll = Core.Wave.EnemiesAlive >= gesamt;
        bool neu = voll && (!_warVoll || gesamt != _gesamt); // nicht bei jeder Beschriftung, sonst endet kein Durchgang
        _warVoll = voll;
        _gesamt = gesamt;
        if (!neu) return;
        _zaehler.Abbrechen();
        _wiederAb = 0f;
    }

    /// <summary>Einmal pro Bild.</summary>
    public static void Tick()
    {
        try
        {
            if (_balken == null || !_balken.gameObject.activeInHierarchy) { _zaehler.Abbrechen(); return; }
            if (!_zaehler.Laeuft && (Time.unscaledTime < _wiederAb || !_zaehler.Beginnen())) return;
            if (!_zaehler.Weiter(nurLebende: true)) return;

            _wiederAb = Time.unscaledTime + Pause;
            if (_zaehler.Leben > 0) Schreiben(); // sonst lebt keiner mehr: letzte Werte stehen lassen
        }
        catch (Exception e)
        {
            _zaehler.Abbrechen();
            _wiederAb = Time.unscaledTime + 5f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Truppenwerte: " + e.Message);
        }
    }

    private static void Schreiben()
    {
        if (_zeile == null) _zeile = Anlegen();
        if (_zeile == null) return;
        bool de = Spielsprache.Deutsch;
        string text = Zeile(de ? "Leben" : "Health", _zaehler.LebenAmEnde, _zaehler.LebenText, _zaehler.LebenSumme, de) + "\n"
            + Zeile(de ? "Schaden" : "Damage", _zaehler.SchadenAmEnde, _zaehler.SchadenText, _zaehler.SchadenSumme, de);
        if (_zeile.text != text) _zeile.text = text;
    }

    private static string Zeile(string titel, bool amEnde, string hoechster, double summe, bool de)
        => $"{titel}: {(amEnde ? "" : "max. ")}{hoechster} | {(de ? "gesamt" : "total")} {Heereswerte.Zahl(summe)}";

    /// <summary>Kopie des Königsnamens über dem Balken: gleiche Schrift und Kontur, passt sich der Spielsprache an.</summary>
    private static TMP_Text Anlegen()
    {
        var vorlage = _balken.m_EnemySliderKingName;
        var balken = _balken.m_EnemySlider;
        if (vorlage == null || balken == null) return null;

        var go = UnityEngine.Object.Instantiate(vorlage.gameObject, balken.transform);
        go.name = ZeilenName;
        var r = go.GetComponent<RectTransform>();
        // Der sichtbare Balken füllt nur die mittlere Hälfte der Höhe. Darunter bleiben gut 60 Einheiten bis zum Bildschirmrand.
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, 12f);
        r.sizeDelta = new Vector2(80f, 56f);
        r.localScale = Vector3.one;

        var t = go.GetComponent<TMP_Text>();
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12f;
        t.fontSizeMax = 28f;
        t.raycastTarget = false;
        go.SetActive(true);
        return t;
    }
}
