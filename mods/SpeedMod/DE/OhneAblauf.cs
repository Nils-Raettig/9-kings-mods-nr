using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Core.Controllers;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using Ablauf = Il2CppSystem.Collections.IEnumerator;
using Segen = Core.Controllers.WaveEffectProcessor.__c__DisplayClass6_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObCaCaObObUnique;
using VorKampf = Core.Controllers.WaveEffectProcessor.__c__DisplayClass7_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObBoEn1KiKiObObUnique;
using NachKampf = Core.Controllers.WaveEffectProcessor.__c__DisplayClass8_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObEn1KiKiObObUnique;

using Effektfolge = Core.Controllers.WaveEffectProcessor._ProcessEffectSequence_d__4;

namespace NineKingsSpeedMod;

/// <summary>
/// Schalter "Effekte ohne Ablauf": wendet alle Effekte an, ohne sie nacheinander vorzuführen.
///
/// Das Spiel arbeitet die Effekte in drei Coroutinen ab (vor dem Kampf, nach dem Kampf, Segen). Jede ruft
/// verschachtelte Abläufe auf, die nach jedem Effekt mit WaitForSeconds eine Pause für das Auge machen.
/// Ist der Schalter an, führt die Mod diese verschachtelten Abläufe selbst aus: dieselben Schritte in derselben
/// Reihenfolge, nur ohne die Pausen. Auf alles, worauf das Spiel wirklich wartet (Laden oder Truhe geschlossen,
/// Stufenaufstiege, neue Einheiten), wartet auch die Mod.
/// </summary>
internal static class OhneAblauf
{
    // So lange darf ein Bild höchstens mit Effekten beschäftigt sein, danach geht es im nächsten Bild weiter.
    private const long BudgetMs = 25;

    private static readonly Dictionary<IntPtr, Stack<Ablauf>> _offen = new();
    private static IntPtr _innen;
    private static int _letztesBild = -10;
    private static float _vorKampfZuletzt = -100f;
    private static float _letzterSchritt; // echte Zeit, zu der zuletzt ein Ablauf begann oder fertig wurde

    // Wartet ein Effekt länger (echte Sekunden), dann auf den Spieler und nicht auf etwas, das schneller gehen kann.
    private const float HoechstensEilig = 2f;

    private static bool An => Plugin.Settings.EffectsInstant.Value;

    /// <summary>true = die Mod wendet gerade Effekte ohne Ablauf an oder wartet dabei auf das Spiel.</summary>
    public static bool Laeuft => _offen.Count > 0 && Time.frameCount - _letztesBild <= 2;

    /// <summary>
    /// true = zwischen den Effekten warten nur noch Stufenaufstiege, neue Einheiten und Ähnliches, die Zeit darf rasen.
    /// Die Abläufe warten auch, bis Kartenauswahl oder Truhe geschlossen sind. Dann gilt das gewählte Tempo.
    /// </summary>
    public static bool Eilig
    {
        get
        {
            if (!An || !Laeuft || Time.realtimeSinceStartup - _letzterSchritt > HoechstensEilig) return false;
            try { return !FensterOffen(); }
            catch { return false; }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static bool FensterOffen()
    {
        if (GameplayUI.ShowingSingleUI || GameplayUI_ShopView.OnScreen) return true;
        var laden = GameplayUI.ShopView;
        if (laden != null && (laden.GachaStacks > 0 || laden.TreasureStacks > 0)) return true;
        // Diese Kennung kann schon kurz vor dem ersten Bildschirm gesetzt sein, während noch Einheiten entstehen.
        if (!GameplayUI.ShowingUI) return false;
        var data = Core.Wave.Data;
        return data == null || (data.AreasSpawningAllies <= 0 && !KingdomAreaManager.LevelingUpTerrains);
    }

    /// <summary>
    /// true = die Effekte vor dem Kampf werden angewendet oder sind gerade fertig geworden. Kommt danach kein Kampf
    /// oder wartet ein Effekt auf den Spieler, endet das nach kurzer Zeit.
    /// </summary>
    public static bool VorKampf
    {
        get
        {
            float jetzt = Time.realtimeSinceStartup;
            return jetzt - _vorKampfZuletzt < 1f && jetzt - _letzterSchritt < HoechstensEilig;
        }
    }

    /// <summary>true = der Aufruf kommt aus einem Effekt, der gerade ohne Ablauf angewendet wird.</summary>
    internal static bool WendetAn { get; private set; }

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".ohneablauf");
        Versuche("Effekte vor dem Kampf", () => VorKampfPatchen(h));
        Versuche("Effekte nach dem Kampf", () => NachKampfPatchen(h));
        Versuche("Segen", () => SegenPatchen(h));
        Versuche("Texte über den Feldern", () => AnzeigePatchen(h));
        Versuche("Stufentexte", () => StufentextPatchen(h));
        Versuche("Effektfolgen", () => FolgePatchen(h));
    }

    private static void Versuche(string was, Action patchen)
    {
        try { patchen(); }
        catch (Exception e) { Plugin.Logger.LogWarning($"Effekte ohne Ablauf: {was} nicht verfügbar (andere Spielversion?). {e.Message}"); }
    }

    private static HarmonyMethod Eigene(string name) => new(typeof(OhneAblauf), name);

    // Eigene Methoden: Fehlt eine Klasse in einer anderen Spielversion, fängt Versuche() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void VorKampfPatchen(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(WaveEffectProcessor), "StopEffects"), postfix: Eigene(nameof(Gestoppt)));
        h.Patch(AccessTools.Method(typeof(VorKampf), "MoveNext"), prefix: Eigene(nameof(SchrittVorKampf)));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void NachKampfPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(NachKampf), "MoveNext"), prefix: Eigene(nameof(SchrittNachKampf)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SegenPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Segen), "MoveNext"), prefix: Eigene(nameof(SchrittSegen)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AnzeigePatchen(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(KingdomArea), nameof(KingdomArea.RequestAreaPopup)), prefix: Eigene(nameof(NurMitAblauf)));
        h.Patch(AccessTools.Method(typeof(KingdomArea), nameof(KingdomArea.Blink)), prefix: Eigene(nameof(NurMitAblauf)));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StufentextPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(KingdomArea), nameof(KingdomArea.RequestLevelUpText)), prefix: Eigene(nameof(NurMitAblauf)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FolgePatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Effektfolge), "MoveNext"), postfix: Eigene(nameof(NachFolgeschritt)));

    /// <summary>
    /// Texte und Aufblinken der Felder gehören zum sichtbaren Ablauf und entfallen mit ihm, auch wenn das Spiel sie erst
    /// später anfordert (Stufenaufstiege, neue Einheiten, Zauber).
    /// </summary>
    private static bool NurMitAblauf() => !An && !WendetAn;

    // Manche Karten (z. B. Surge, Trashmaker) starten eine Folge von Effekten außerhalb der drei Coroutinen.
    private static bool _inFolge;

    private static void NachFolgeschritt(Effektfolge __instance, ref bool __result)
    {
        if (_inFolge || _innen != IntPtr.Zero || !An || !__result) return;
        _inFolge = true;
        try
        {
            var uhr = Stopwatch.StartNew();
            while (__result && IstPause(__instance.__2__current))
            {
                if (uhr.ElapsedMilliseconds >= BudgetMs) { __instance.__2__current = null; break; }
                __result = __instance.MoveNext();
            }
        }
        finally { _inFolge = false; }
    }

    internal static bool IstPause(Il2CppSystem.Object worauf) =>
        worauf != null && (worauf.TryCast<WaitForSeconds>() != null || worauf.TryCast<WaitForSecondsRealtime>() != null);

    private static void Gestoppt() => _offen.Clear();

    private static bool SchrittVorKampf(VorKampf __instance, ref bool __result)
    {
        _vorKampfZuletzt = Time.realtimeSinceStartup;
        return Schritt(__instance, __instance.__1__state == 0, () => __instance.MoveNext(), () => __instance.__2__current, o => __instance.__2__current = o, ref __result);
    }

    private static bool SchrittNachKampf(NachKampf __instance, ref bool __result) =>
        Schritt(__instance, __instance.__1__state == 0, () => __instance.MoveNext(), () => __instance.__2__current, o => __instance.__2__current = o, ref __result);

    private static bool SchrittSegen(Segen __instance, ref bool __result) =>
        Schritt(__instance, __instance.__1__state == 0, () => __instance.MoveNext(), () => __instance.__2__current, o => __instance.__2__current = o, ref __result);

    /// <returns>true = das Spiel soll den Schritt selbst machen (Schalter aus oder eigener Aufruf der Mod).</returns>
    private static bool Schritt(Il2CppObjectBase coroutine, bool neu, Func<bool> weiter, Func<Il2CppSystem.Object> worauf,
        Action<Il2CppSystem.Object> warteAuf, ref bool ergebnis)
    {
        var id = coroutine.Pointer;
        if (_innen == id) return true;

        // Ausgeschaltet mitten in einem Effekt: Den angefangenen Ablauf noch zu Ende führen, dann mit den üblichen Pausen.
        if (!_offen.TryGetValue(id, out var stapel) || (neu && stapel.Count > 0))
        {
            _offen.Remove(id);
            if (!An) return true;
            stapel = new Stack<Ablauf>();
            _offen[id] = stapel;
            _letztesBild = Time.frameCount;
            _letzterSchritt = Time.realtimeSinceStartup;
            if (neu)
            {
                // Erst im nächsten Bild anfangen: Das Spiel startet die Effekte mitten in anderen Vorbereitungen
                // und rechnet nicht damit, dass sie schon fertig sind, bevor es damit durch ist.
                warteAuf(null);
                ergebnis = true;
                return false;
            }
        }

        _letztesBild = Time.frameCount;
        var uhr = Stopwatch.StartNew();
        while (true)
        {
            bool lebt;
            Il2CppSystem.Object wunsch = null;
            var innerer = stapel.Count > 0 ? stapel.Peek() : null;
            WendetAn = An;
            var vorher = _innen;
            _innen = id;
            try
            {
                lebt = innerer != null ? innerer.MoveNext() : weiter();
                if (lebt) wunsch = innerer != null ? innerer.Current : worauf();
            }
            catch (Exception e)
            {
                if (innerer == null) { _offen.Remove(id); throw; }
                // Ein einzelner fehlerhafter Effekt soll nicht alle folgenden verhindern.
                Plugin.Logger.LogWarning("Effekte ohne Ablauf: Effekt abgebrochen. " + e.Message);
                lebt = false;
            }
            finally
            {
                _innen = vorher;
                WendetAn = false;
            }

            if (lebt && !_offen.ContainsKey(id))
            {
                // Das Spiel hat die Effekte mittendrin abgebrochen (StopEffects), z. B. beim Verlassen des Durchlaufs.
                warteAuf(null);
                ergebnis = true;
                return false;
            }

            if (!lebt)
            {
                _letzterSchritt = Time.realtimeSinceStartup;
                if (innerer != null) { stapel.Pop(); continue; }
                _offen.Remove(id);
                ergebnis = false;
                return false;
            }

            if (wunsch != null)
            {
                bool pause = IstPause(wunsch);
                if (!pause)
                {
                    var tiefer = wunsch.TryCast<Ablauf>();
                    if (tiefer != null)
                    {
                        _letzterSchritt = Time.realtimeSinceStartup;
                        stapel.Push(tiefer);
                        continue;
                    }
                }
                else if (An)
                {
                    if (uhr.ElapsedMilliseconds < BudgetMs) continue;
                    wunsch = null; // Zeit für dieses Bild ist um
                }
            }

            // Hier wartet das Spiel wirklich auf etwas (oder der Schalter wurde ausgeschaltet).
            warteAuf(wunsch);
            ergebnis = true;
            // Zurückgegeben an eine eigene Pause: Unity ruft die Coroutine erst danach wieder auf.
            if (!An && stapel.Count == 0) _offen.Remove(id);
            return false;
        }
    }
}
