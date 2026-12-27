using System;
using System.Collections.Generic;
using Core.Entities;
using GameplayInterface;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zwei Zeilen unter dem gegnerischen Balken der Kampfanzeige: Leben und Schaden der noch lebenden Gegner,
/// jeweils der höchste Wert eines einzelnen Gegners und die Summe aller. Ab 999 Gegnern stellt das Spiel nicht mehr Truppen auf, sondern stärkere.
/// Leben = Troop.GetMaxHP(), Schaden = Troop.GetAttackStrength() (pro Treffer, ohne kritische Treffer).
/// </summary>
internal static class Truppenwerte
{
    private const string ZeilenName = "NineKingsTruppenwerte";
    private const int ProBild = 100;     // Gegner pro Bild, damit 999 Gegner kein Ruckeln verursachen
    private const float Pause = 0.5f;    // Sekunden zwischen zwei Durchgängen

    private static GameplayUI_BattleBar _balken;
    private static TMP_Text _zeile;
    private static readonly List<Troop> _gegner = new(); // Heer zu Beginn des Durchgangs, damit keiner doppelt zählt
    private static int _naechster = -1;  // Index im laufenden Durchgang, -1 = keiner
    private static float _wiederAb;
    private static double _leben, _schaden, _lebenSumme, _schadenSumme;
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
        _naechster = -1;
        _wiederAb = 0f;
    }

    /// <summary>Einmal pro Bild.</summary>
    public static void Tick()
    {
        try
        {
            if (_balken == null || !_balken.gameObject.activeInHierarchy) { _naechster = -1; return; }
            if (_naechster < 0)
            {
                var heer = Core.Wave.Enemies;
                if (Time.unscaledTime < _wiederAb || heer == null || heer.Count == 0) return;
                _gegner.Clear();
                for (int i = 0; i < heer.Count; i++) _gegner.Add(heer[i]);
                _naechster = _gegner.Count - 1;
                _leben = _schaden = _lebenSumme = _schadenSumme = 0;
            }

            for (int n = 0; n < ProBild && _naechster >= 0; n++, _naechster--)
            {
                var t = _gegner[_naechster];
                if (t == null || !(t.CurrentHP > 0)) continue;
                double leben = t.GetMaxHP(), schaden = t.GetAttackStrength();
                _leben = Math.Max(_leben, leben);
                _schaden = Math.Max(_schaden, schaden);
                _lebenSumme += leben;
                _schadenSumme += schaden;
            }
            if (_naechster >= 0) return;

            _gegner.Clear();
            _wiederAb = Time.unscaledTime + Pause;
            if (_leben > 0) Schreiben(); // sonst lebt keiner mehr: letzte Werte stehen lassen
        }
        catch (Exception e)
        {
            _naechster = -1;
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
        string leben = Zahl(_leben), schaden = Zahl(_schaden), lebenSumme = Zahl(_lebenSumme), schadenSumme = Zahl(_schadenSumme);
        string text = Spielsprache.Deutsch
            ? $"Leben: max. {leben} | gesamt {lebenSumme}\nSchaden: max. {schaden} | gesamt {schadenSumme}"
            : $"Health: max. {leben} | total {lebenSumme}\nDamage: max. {schaden} | total {schadenSumme}";
        if (_zeile.text != text) _zeile.text = text;
    }

    private static string Zahl(double v) => PercentMode.FormatNumber(v, v < 100);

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
