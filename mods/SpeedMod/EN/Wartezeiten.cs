using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using Wellenende = Core.Wave.__c__DisplayClass210_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObObObUnique;
using Wellenstart = Core.Wave.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObGaObObUnique;

namespace NineKingsSpeedMod;

/// <summary>Lässt beim Überspringen des Kampfs die festen Pausen des Spiels vor und nach dem Kampf weg.</summary>
internal static class Wartezeiten
{
    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".wartezeiten");
        Versuche("delay before the troops line up", () => WellenstartPatchen(h));
        Versuche("delay after the battle", () => WellenendePatchen(h));
    }

    private static void Versuche(string was, Action patchen)
    {
        try { patchen(); }
        catch (Exception e) { Plugin.Logger.LogWarning($"Skipping: {was} stays (different game version?). {e.Message}"); }
    }

    // Eigene Methoden: Fehlt eine Klasse in einer anderen Spielversion, fängt Versuche() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WellenstartPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Wellenstart), "MoveNext"), postfix: new HarmonyMethod(typeof(Wartezeiten), nameof(NachWellenstart)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WellenendePatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Wellenende), "MoveNext"), postfix: new HarmonyMethod(typeof(Wartezeiten), nameof(NachWellenende)));

    private static bool IstPause(Il2CppSystem.Object worauf) =>
        worauf != null && (worauf.TryCast<WaitForSeconds>() != null || worauf.TryCast<WaitForSecondsRealtime>() != null);

    // Nur die Wartezeiten entfallen. Alles, was das Spiel in diesen Abläufen tut, bleibt in derselben Reihenfolge.
    // Zustand 1 ist die kurze Pause zwischen den Effekten und dem Aufmarsch. Die späteren gehören zum Aufmarsch selbst und bleiben.
    private static void NachWellenstart(Wellenstart __instance, bool __result)
    {
        if (__result && __instance.__1__state == 1 && Plugin.Settings.CombatSkip.Value && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    // Nach dem Kampf wartet das Spiel zwei echte Sekunden, bei jedem Tempo.
    private static void NachWellenende(Wellenende __instance, bool __result)
    {
        if (__result && Plugin.Settings.CombatSkip.Value && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }
}
