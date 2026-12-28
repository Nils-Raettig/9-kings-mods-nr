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
/// Hält beim Überspringen das Bild an, damit weder Effekte noch Kampf in Bruchstücken zu sehen sind. Das Spiel rechnet
/// weiter, zeichnet aber nicht: Das letzte Bild bleibt stehen, und die gesparte Zeit kommt dem Rechnen zugute.
/// Außerdem lässt die Klasse die festen Pausen des Spiels vor und nach dem Kampf weg.
///
/// Sobald der Spieler etwas sehen oder entscheiden muss (Pause, Fenster, Kartenauswahl), läuft das Bild wieder.
/// </summary>
internal static class Standbild
{
    private const int Steht = 100000;          // Abstand gezeichneter Bilder, solange das Bild steht
    private const float Auffrischen = 2f;      // so oft (echte Sekunden) zeigt ein neues Bild den Stand des Kampfs
    private const float HinweisNach = 0.5f;    // dauern die Effekte länger, steht oben, worauf man wartet

    private static bool _aktiv;
    private static float _seit;
    private static float _naechstesBild;
    private static int _zeichnenBis;
    private static bool _eigenerHinweis;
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

    // Nur die Wartezeiten entfallen. Alles, was das Spiel in diesen Abläufen tut, bleibt in derselben Reihenfolge.
    // Zustand 1 ist die kurze Pause zwischen den Effekten und dem Aufmarsch. Die späteren gehören zum Aufmarsch selbst und bleiben.
    private static void NachWellenstart(Wellenstart __instance, bool __result)
    {
        if (__result && __instance.__1__state == 1 && (S.CombatSkip.Value || S.EffectsInstant.Value) && OhneAblauf.IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    // Nach dem Kampf wartet das Spiel zwei echte Sekunden, bei jedem Tempo.
    private static void NachWellenende(Wellenende __instance, bool __result)
    {
        if (__result && S.CombatSkip.Value && OhneAblauf.IstPause(__instance.__2__current)) __instance.__2__current = null;
    }

    /// <summary>true = das Bild steht.</summary>
    public static bool Aktiv => _aktiv;

    /// <summary>Einmal pro Bild, nachdem das Tempo gesetzt ist.</summary>
    public static void Tick()
    {
        try
        {
            bool effekte = Effekte();
            bool soll = effekte || (S.FreezePicture.Value && KampfSprung.Aktiv && !FensterOffen());
            if (soll != _aktiv)
            {
                _aktiv = soll;
                _seit = Time.realtimeSinceStartup;
                _naechstesBild = _seit + Auffrischen;
                if (!soll) Beenden();
            }
            if (!_aktiv) return;

            if (KampfSprung.HinweisSteht)
            {
                if (_eigenerHinweis || KampfSprung.HinweisNeu) Zeichnen();
                _eigenerHinweis = false; // ab hier gehört der Hinweis dem Kampf
            }
            else if (effekte && !_eigenerHinweis && Time.realtimeSinceStartup - _seit > HinweisNach)
            {
                _eigenerHinweis = true;
                KampfHinweis.Zeigen(Spielsprache.Deutsch ? "Effekte werden angewendet ..." : "Applying effects ...", 0f);
                Zeichnen();
            }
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

    public static void Beenden()
    {
        OnDemandRendering.renderFrameInterval = 1;
        if (!_eigenerHinweis) return;
        _eigenerHinweis = false;
        KampfHinweis.Ausblenden();
    }

    /// <summary>Die Effekte vor dem Kampf und der Übergang bis zu dessen Beginn.</summary>
    private static bool Effekte() =>
        S.FreezePicture.Value && S.EffectsInstant.Value && OhneAblauf.VorKampf && !Core.Wave.Data.Running
        && !KampfPause.VorKampf && Time.timeScale > 0.0001f && !FensterOffen();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool FensterOffen() => GameplayUI.ShowingUI || GameplayUI.ShowingEndUIEvents || OhneAblauf.FensterOffen();
}
