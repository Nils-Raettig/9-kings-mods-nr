using System;
using System.Collections.Generic;
using System.Globalization;
using Core;
using Core.Entities;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wie viel Leben jeder Spitzturm (Spire) im letzten Kampf geheilt hat, auch im Verhältnis zum Leben der ganzen Armee.
///
/// Gemessen wird das Leben des Ziels vor und nach jeder Heilung (Spire.SpireRay.Heal). Was über das volle Leben hinausgeht,
/// zählt deshalb nicht mit. Die Armee zählt so, wie sie in den Kampf zieht, ohne Mauer und später gerufene Einheiten.
/// Der Stand liegt wie beim Wirkungszaehler in KingdomArea.customProperties, also im Spielstand.
/// </summary>
internal static class Turmheilung
{
    private const string Schluessel = "NineKingsFeldAnzeige.Heilung"; // "geheilt|Leben der Armee"

    private static readonly Dictionary<IntPtr, double> _geheilt = new(); // Feld -> Leben im laufenden Kampf
    private static IntPtr _durchlauf;
    private static double _armee;
    private static bool _zaehlt, _erledigt, _fehlerGemeldet;

    public static void Patchen(string harmonyId)
    {
        try
        {
            var m = AccessTools.DeclaredMethod(typeof(Spire.SpireRay), "Heal") ?? throw new MissingMethodException("SpireRay.Heal");
            new Harmony(harmonyId + ".turmheilung").Patch(m, prefix: new HarmonyMethod(typeof(Turmheilung), nameof(VorHeilung)),
                postfix: new HarmonyMethod(typeof(Turmheilung), nameof(NachHeilung)));
            Plugin.Logger.LogInfo("Heilung der Spitztürme wird mitgezählt.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Heilung der Spitztürme nicht zählbar (andere Spielversion?): " + e.Message);
        }
    }

    // Läuft je Strahl in jedem Bild eines Kampfs, meist ist die nächste Heilung noch nicht fällig.
    private static void VorHeilung(Spire.SpireRay __instance, out (Troop Ziel, double Leben) __state)
    {
        __state = default;
        if (!_zaehlt) return;
        try
        {
            var ziel = __instance.target;
            if (ziel is not null) __state = (ziel, ziel.CurrentHP);
        }
        catch (Exception e) { Melden(e); }
    }

    private static void NachHeilung(Spire.SpireRay __instance, (Troop Ziel, double Leben) __state)
    {
        if (__state.Ziel is null) return;
        try
        {
            double mehr = __state.Ziel.CurrentHP - __state.Leben;
            if (!(mehr > 0)) return;
            var feld = __instance.controller?.Area;
            if (feld is null) return;
            _geheilt[feld.Pointer] = _geheilt.GetValueOrDefault(feld.Pointer) + mehr;
        }
        catch (Exception e) { Melden(e); }
    }

    private static void Melden(Exception e)
    {
        _zaehlt = false;
        if (_fehlerGemeldet) return;
        _fehlerGemeldet = true;
        Plugin.Logger.LogWarning("Heilung der Spitztürme: " + e.Message);
    }

    /// <summary>Einmal pro Bild: Beginn und Ende des Kampfs erkennen.</summary>
    public static void Tick()
    {
        try
        {
            var data = Wave.Data;
            IntPtr durchlauf = data == null ? IntPtr.Zero : data.Pointer;
            if (durchlauf != _durchlauf)
            {
                _durchlauf = durchlauf;
                _zaehlt = _erledigt = false; // anderer Durchlauf geladen, der angefangene Kampf gilt nicht
            }
            if (data == null) return;
            bool laeuft = data.Running;
            if (_zaehlt)
            {
                if (KampfPhase.ImKampf || (laeuft && GameplayUI.ShowingSingleUI)) return;
                _zaehlt = false;
                Festhalten();
            }
            else if (!laeuft) _erledigt = false;
            else if (!_erledigt && data.CombatOn && Wave.EnemiesAlive > 0)
            {
                _geheilt.Clear();
                _armee = Kampfzaehler.Aufnehmen(Wave.Allies, 0f, false, Walls.Instance?.Pointer ?? IntPtr.Zero).Leben;
                _zaehlt = _erledigt = true;
            }
        }
        catch (Exception e) { Melden(e); }
    }

    /// <summary>Nach dem Kampf in jedem Spitzturm ablegen, auch wenn er nichts geheilt hat.</summary>
    private static void Festhalten()
    {
        foreach (var feld in Tuerme())
        {
            var werte = feld.customProperties;
            if (werte == null) continue;
            werte[Schluessel] = _geheilt.GetValueOrDefault(feld.Pointer).ToString("R", CultureInfo.InvariantCulture) + "|"
                                + _armee.ToString("R", CultureInfo.InvariantCulture);
        }
    }

    private static IEnumerable<KingdomArea> Tuerme()
    {
        var felder = KingdomAreaManager.areas;
        for (int i = 0; felder != null && i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld != null && !feld.MultiplayerEnemyArea && feld.Unlocked && feld.HasPlaced && IstSpitzturm(feld)) yield return feld;
        }
    }

    private static bool IstSpitzturm(KingdomArea feld) => feld.GetFirstAlive()?.TryCast<Spire>() != null;

    private static bool Lesen(KingdomArea feld, out double geheilt, out double armee)
    {
        geheilt = armee = 0;
        var werte = feld.customProperties;
        if (werte == null || !werte.ContainsKey(Schluessel)) return false;
        var teile = werte[Schluessel].Split('|');
        return teile.Length == 2 && double.TryParse(teile[0], NumberStyles.Float, CultureInfo.InvariantCulture, out geheilt)
               && double.TryParse(teile[1], NumberStyles.Float, CultureInfo.InvariantCulture, out armee);
    }

    /// <summary>
    /// Zeilen für das Feld unter der Maus: "Geheilt im letzten Kampf: 132 HP = 0,1 % der Armee-HP",
    /// bei mehreren Spitztürmen dazu alle zusammen.
    /// </summary>
    public static void Zeilen(KingdomArea feld, List<string> zeilen)
    {
        if (feld.MultiplayerEnemyArea || !IstSpitzturm(feld)) return;
        if (!Lesen(feld, out double geheilt, out double armee))
        {
            zeilen.Add(T("Geheilt im letzten Kampf: noch nicht gezählt", "Healed in the last battle: not counted yet"));
            return;
        }
        zeilen.Add(T("Geheilt im letzten Kampf: ", "Healed in the last battle: ") + Menge(geheilt, armee) + (armee > 0 ? T(" der Armee-HP", " of army HP") : ""));
        int anzahl = 0;
        double alle = 0;
        foreach (var turm in Tuerme())
        {
            // Nur Türme mit demselben Kampf: Ein neu gebauter hat noch keinen Wert.
            if (!Lesen(turm, out double g, out double a) || a != armee) continue;
            alle += g;
            anzahl++;
        }
        if (anzahl > 1) zeilen.Add(T($"Alle {anzahl} Spitztürme: ", $"All {anzahl} spires: ") + Menge(alle, armee));
    }

    // "132 HP = 0,1 %"
    private static string Menge(double geheilt, double armee)
        => PercentMode.FormatNumber(geheilt, geheilt < 10) + " HP" + (armee > 0 ? " = " + PercentMode.FormatPercent(geheilt / armee) : "");

    private static string T(string de, string en) => Spielsprache.Deutsch ? de : en;
}
