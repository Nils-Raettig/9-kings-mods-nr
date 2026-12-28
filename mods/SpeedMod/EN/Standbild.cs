using System;
using System.Runtime.CompilerServices;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using Wellenende = Core.Wave.__c__DisplayClass210_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObObObUnique;
using Wellenstart = Core.Wave.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObGaObObUnique;

namespace NineKingsSpeedMod;

/// <summary>
/// Hält beim Überspringen das Bild an, damit der Kampf nicht in Bruchstücken zu sehen ist. Das Spiel rechnet
/// weiter, zeichnet aber nicht: Das letzte Bild bleibt stehen, und die gesparte Zeit kommt dem Rechnen zugute.
/// Außerdem lässt die Klasse die festen Pausen des Spiels vor und nach dem Kampf weg.
///
/// Sobald der Spieler etwas sehen oder entscheiden muss (Pause, Fenster, Kartenauswahl), läuft das Bild wieder.
/// </summary>
internal static class Standbild
{
    private const int Steht = 100000;          // Abstand gezeichneter Bilder, solange das Bild steht
    private const float Auffrischen = 2f;      // so oft (echte Sekunden) zeigt ein neues Bild den Stand des Kampfs

    private static bool _aktiv;
    private static float _naechstesBild;
    private static int _zeichnenBis;
    private static bool _fehlerGemeldet;

    private static SpeedSettings S => Plugin.Settings;

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".standbild");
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
        h.Patch(AccessTools.Method(typeof(Wellenstart), "MoveNext"), postfix: new HarmonyMethod(typeof(Standbild), nameof(NachWellenstart)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WellenendePatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Wellenende), "MoveNext"), postfix: new HarmonyMethod(typeof(Standbild), nameof(NachWellenende)));

    private static bool IstPause(Il2CppSystem.Object worauf) =>
        worauf != null && (worauf.TryCast<WaitForSeconds>() != null || worauf.TryCast<WaitForSecondsRealtime>() != null);

    // Nur die Wartezeiten entfallen. Alles, was das Spiel in diesen Abläufen tut, bleibt in derselben Reihenfolge.
    // Zustand 1 ist die kurze Pause zwischen den Effekten und dem Aufmarsch. Die späteren gehören zum Aufmarsch selbst und bleiben.
    private static void NachWellenstart(Wellenstart __instance, bool __result)
    {
        if (__result && __instance.__1__state == 1 && S.CombatSkip.Value && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    // Nach dem Kampf wartet das Spiel zwei echte Sekunden, bei jedem Tempo.
    private static void NachWellenende(Wellenende __instance, bool __result)
    {
        if (__result && S.CombatSkip.Value && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    /// <summary>true = das Bild steht.</summary>
    public static bool Aktiv => _aktiv;

    /// <summary>Einmal pro Bild, nachdem das Tempo gesetzt ist.</summary>
    public static void Tick()
    {
        try
        {
            bool soll = S.CombatSkip.Value && KampfSprung.Aktiv && !FensterOffen();
            if (soll != _aktiv)
            {
                _aktiv = soll;
                _naechstesBild = Time.realtimeSinceStartup + Auffrischen;
                if (!soll) Beenden();
            }
            if (!_aktiv) return;

            if (KampfSprung.HinweisNeu) Zeichnen();
            if (Time.realtimeSinceStartup >= _naechstesBild)
            {
                _naechstesBild = Time.realtimeSinceStartup + Auffrischen;
                Zeichnen();
            }
            OnDemandRendering.renderFrameInterval = Time.frameCount <= _zeichnenBis ? 1 : Steht;
        }
        catch (Exception e)
        {
            _aktiv = false;
            Beenden();
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("The picture cannot be frozen while skipping: " + e.Message);
        }
    }

    // Zwei Bilder: Ein gerade gebauter Hinweis hat erst im zweiten seine richtige Größe.
    private static void Zeichnen() => _zeichnenBis = Time.frameCount + 1;

    public static void Beenden() => OnDemandRendering.renderFrameInterval = 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool FensterOffen()
    {
        if (GameplayUI.ShowingUI || GameplayUI.ShowingEndUIEvents || GameplayUI.ShowingSingleUI || GameplayUI_ShopView.OnScreen) return true;
        var laden = GameplayUI.ShopView;
        return laden != null && (laden.GachaStacks > 0 || laden.TreasureStacks > 0);
    }
}
