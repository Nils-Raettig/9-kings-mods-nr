using System;
using System.Runtime.CompilerServices;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Wellenende = Core.Wave.__c__DisplayClass210_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObObObUnique;
using Wellenstart = Core.Wave.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObGaObObUnique;

namespace NineKingsSpeedMod;

/// <summary>
/// Verdeckt beim Überspringen das Spielfeld, damit weder Effekte noch Kampf in Bruchstücken zu sehen sind, und lässt
/// die festen Pausen des Spiels vor und nach dem Kampf weg.
///
/// Die Fläche liegt direkt unter der Oberfläche des Spiels: Tempo-Knöpfe und Zeitleiste bleiben sichtbar und bedienbar.
/// Sobald der Spieler etwas sehen oder entscheiden muss (Pause, Fenster, Kartenauswahl), verschwindet sie.
/// </summary>
internal static class Vorhang
{
    private static GameObject _wurzel;
    private static bool _sichtbar;
    private static bool _eigenerHinweis;
    private static bool _fehlerGemeldet;

    private static SpeedSettings S => Plugin.Settings;

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".vorhang");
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
        h.Patch(AccessTools.Method(typeof(Wellenstart), "MoveNext"), postfix: new HarmonyMethod(typeof(Vorhang), nameof(NachWellenstart)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WellenendePatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Wellenende), "MoveNext"), postfix: new HarmonyMethod(typeof(Vorhang), nameof(NachWellenende)));

    // Nur die Wartezeiten entfallen. Alles, was das Spiel in diesen Abläufen tut, bleibt in derselben Reihenfolge.
    // Zustand 1 ist die kurze Pause zwischen den Effekten und dem Aufmarsch. Die späteren gehören zum Aufmarsch selbst und bleiben.
    private static void NachWellenstart(Wellenstart __instance, bool __result)
    {
        if (__result && __instance.__1__state == 1 && (S.CombatSkip.Value || S.EffectsInstant.Value) && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    // Nach dem Kampf wartet das Spiel zwei echte Sekunden, bei jedem Tempo.
    private static void NachWellenende(Wellenende __instance, bool __result)
    {
        if (__result && S.CombatSkip.Value && IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    private static bool IstPause(Il2CppSystem.Object worauf) =>
        worauf != null && (worauf.TryCast<WaitForSeconds>() != null || worauf.TryCast<WaitForSecondsRealtime>() != null);

    /// <summary>Einmal pro Bild, nachdem das Tempo gesetzt ist.</summary>
    public static void Tick()
    {
        bool soll = false;
        try
        {
            bool effekte = Effekte();
            soll = effekte || (S.CoverField.Value && KampfSprung.Aktiv && !FensterOffen());
            if (KampfSprung.HinweisSteht) _eigenerHinweis = false; // ab hier gehört der Hinweis dem Kampf
            else if (effekte && !_eigenerHinweis)
            {
                _eigenerHinweis = true;
                KampfHinweis.Zeigen(Spielsprache.Deutsch ? "Effekte werden angewendet ..." : "Applying effects ...", 0f);
            }
            if (soll == _sichtbar && (!soll || Lebt())) return;
            if (soll && !Lebt()) Bauen();
        }
        catch (Exception e)
        {
            soll = false;
            if (!_fehlerGemeldet)
            {
                _fehlerGemeldet = true;
                Plugin.Logger.LogWarning("The battlefield cannot be covered while skipping: " + e.Message);
            }
        }
        Schalten(soll);
    }

    /// <summary>Die Effekte vor einem Kampf, der übersprungen wird, und der Übergang bis zu dessen Beginn.</summary>
    private static bool Effekte() =>
        S.CoverField.Value && S.CombatSkip.Value && S.EffectsInstant.Value && OhneAblauf.VorKampf
        && !KampfSprung.Aktiv && !KampfPause.VorKampf && !KampfPause.Pausiert && Time.timeScale > 0.0001f && !FensterOffen();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool FensterOffen() => GameplayUI.ShowingUI || GameplayUI.ShowingEndUIEvents || OhneAblauf.FensterOffen();

    private static bool Lebt() => _wurzel != null && !_wurzel.WasCollected && _wurzel.transform != null;

    private static void Schalten(bool an)
    {
        _sichtbar = an;
        try { if (Lebt()) _wurzel.SetActive(an); } catch { _wurzel = null; }
        if (an || !_eigenerHinweis) return;
        _eigenerHinweis = false;
        KampfHinweis.Ausblenden();
    }

    private static void Bauen()
    {
        _wurzel = null;
        var spiel = SpeedPanel.Leinwand;
        if (spiel == null || spiel.WasCollected || spiel.renderMode == RenderMode.WorldSpace) return; // dann lieber nichts verdecken

        var wurzel = new GameObject("NineKingsSpeedMod_Vorhang");
        wurzel.layer = spiel.gameObject.layer;
        var canvas = wurzel.AddComponent<Canvas>();
        canvas.renderMode = spiel.renderMode;
        if (spiel.renderMode == RenderMode.ScreenSpaceCamera)
        {
            canvas.worldCamera = spiel.worldCamera;
            canvas.planeDistance = spiel.planeDistance;
        }
        canvas.sortingLayerID = spiel.sortingLayerID;
        canvas.sortingOrder = spiel.sortingOrder - 1;

        var flaeche = new GameObject("Flaeche");
        flaeche.layer = wurzel.layer;
        var rt = flaeche.AddComponent<RectTransform>();
        rt.SetParent(wurzel.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var bild = flaeche.AddComponent<Image>();
        var farbe = SpeedPanel.PlateColor;
        farbe.a = 1f;
        bild.color = farbe;
        bild.raycastTarget = false;
        _wurzel = wurzel;
    }
}
