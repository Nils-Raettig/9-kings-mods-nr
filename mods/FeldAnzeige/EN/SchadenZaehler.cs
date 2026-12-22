using System;
using System.Collections.Generic;
using Core.Kingdoms;
using HarmonyLib;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zählt den Feldschaden weiter, wenn der Zähler des Spiels am Anschlag steht. KingdomArea.AddDamage() begrenzt
/// TotalDamage fest auf 2.147.483.646. Der übergebene Schaden selbst ist nicht so begrenzt und wird hier addiert.
///
/// Unterhalb der Grenze gilt immer der Wert des Spiels. Setzt das Spiel ihn zurück (neuer Kampf, Karte entfernt),
/// beginnt der eigene Zähler deshalb beim nächsten Erreichen der Grenze von selbst neu.
/// Am Wert des Spiels ändert die Mod nichts.
/// </summary>
internal static class SchadenZaehler
{
    public const double Grenze = 2147483646.0;

    // Feld -> Gesamtschaden, nur für Felder am Anschlag
    private static readonly Dictionary<IntPtr, double> _summe = new();
    private static IntPtr _durchlauf;
    private static bool _fehlerGemeldet;

    public static bool An => Plugin.Settings.CountBeyondLimit.Value;

    public static void Patchen(string harmonyId)
    {
        try
        {
            var m = AccessTools.Method(typeof(KingdomArea), "AddDamage", new[] { typeof(double) }) ?? throw new MissingMethodException("KingdomArea.AddDamage");
            new Harmony(harmonyId + ".schadenzaehler").Patch(m, prefix: new HarmonyMethod(typeof(SchadenZaehler), nameof(VorSchaden)));
            Plugin.Logger.LogInfo("Schadenszähler: Feldschaden über 2,15 Mrd wird mitgezählt.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Schadenszähler: Feldschaden über 2,15 Mrd nicht zählbar (andere Spielversion?): " + e.Message);
        }
    }

    // Läuft bei jedem Treffer: unterhalb der Grenze nur ein Vergleich. Gezählt wird auch bei ausgeschalteter
    // Anzeige, damit der Wert beim Einschalten mitten im Kampf stimmt.
    private static void VorSchaden(KingdomArea __instance, double damage)
    {
        try
        {
            double bisher = __instance.TotalDamage;
            if (!(bisher + damage > Grenze) || double.IsInfinity(damage)) return;
            IntPtr feld = __instance.Pointer;
            if (bisher >= Grenze && _summe.TryGetValue(feld, out double eigener)) bisher = eigener;
            _summe[feld] = bisher + damage;
        }
        catch (Exception e)
        {
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Schadenszähler: " + e.Message);
        }
    }

    /// <summary>Feldschaden für die Anzeige: der eigene Wert, wenn das Spiel am Anschlag steht, sonst der des Spiels.</summary>
    public static double Schaden(KingdomArea area)
    {
        double v = area.TotalDamage;
        return An && v >= Grenze && _summe.TryGetValue(area.Pointer, out double eigener) && eigener > v ? eigener : v;
    }

    /// <summary>Einmal pro Bild: In einem anderen Durchlauf gelten die alten Summen nicht mehr.</summary>
    public static void Tick()
    {
        try
        {
            var data = Core.Wave.Data;
            IntPtr durchlauf = data == null ? IntPtr.Zero : data.Pointer;
            if (durchlauf == _durchlauf) return;
            _durchlauf = durchlauf;
            _summe.Clear();
        }
        catch { } // Spiel noch nicht bereit
    }

    public static void Umschalten()
    {
        Plugin.Settings.CountBeyondLimit.Value = !An; // wird gespeichert
        PercentMode.NeuSchreiben();
        Plugin.Logger.LogInfo("Schaden über 2,15 Mrd anzeigen: " + (An ? "an" : "aus"));
    }
}
