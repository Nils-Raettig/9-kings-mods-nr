using System;
using System.Runtime.CompilerServices;
using Core.Controllers;
using Core.Kingdoms;
using HarmonyLib;
using UnityEngine;
using Ablauf = Core.Controllers.WaveEffectProcessor.__c__DisplayClass7_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObBoEn1KiKiObObUnique;

namespace NineKingsSpeedMod;

/// <summary>
/// Erkennt, ob das Spiel gerade vor dem Kampfstart Effekte auf die Felder anwendet. Nur dann gilt die Felder-Stufe.
///
/// Das Spiel startet dafür WaveEffectProcessor.ProcessStartEffects(). Dessen Ablauf (eine Coroutine) geht alle
/// belegten Felder durch und merkt sich in __1__state, worauf er gerade wartet. Die Mod liest diesen Zustand nach
/// jedem Schritt mit. Danach laufen die Truppen auf, und der Kampf beginnt: Dort gilt wieder das normale Tempo.
/// </summary>
internal static class EffektPhase
{
    // Felder ohne Effekt sind nach wenigen Bildern abgehakt. Erst wenn das Spiel länger an einem Schritt wartet,
    // läuft dort wirklich ein Effekt.
    private const int MindestBilder = 4;

    // So lange (echte Sekunden) bleibt die Stufe zwischen zwei Effekten aktiv, damit das Tempo nicht flackert.
    private const float Nachlauf = 0.3f;

    private static bool _abgefangen;
    private static bool _laeuft;
    private static int _zustand;
    private static int _seitBild;
    private static IntPtr _durchlauf;
    private static float _aktivBis;

    /// <summary>true = es werden gerade Effekte vor dem Kampf angewendet. Wird von Tick() gesetzt.</summary>
    public static bool Aktiv { get; private set; }

    public static void Patchen(string harmonyId)
    {
        try
        {
            AblaufPatchen(new Harmony(harmonyId + ".effekte"));
            _abgefangen = true;
            Plugin.Logger.LogInfo("Effekt-Phase vor dem Kampf wird erkannt.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Effekt-Phase nicht erkennbar (andere Spielversion?). Die Felder-Stufe gilt wie früher in der ganzen Zeit außerhalb des Kampfes. " + e.Message);
        }
    }

    // Eigene Methode: Fehlt die Klasse in einer anderen Spielversion, fängt Patchen() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AblaufPatchen(Harmony h)
    {
        var schritt = AccessTools.Method(typeof(Ablauf), "MoveNext") ?? throw new MissingMethodException("ProcessStartEffects.MoveNext");
        var stopp = AccessTools.Method(typeof(WaveEffectProcessor), "StopEffects") ?? throw new MissingMethodException("WaveEffectProcessor.StopEffects");
        h.Patch(stopp, postfix: new HarmonyMethod(typeof(EffektPhase), nameof(Beenden)));
        h.Patch(schritt, postfix: new HarmonyMethod(typeof(EffektPhase), nameof(NachSchritt)));
    }

    private static void NachSchritt(Ablauf __instance, bool __result)
    {
        try
        {
            if (!__result) { Beenden(); return; }
            var data = Core.Wave.Data;
            if (data == null) { Beenden(); return; }
            _zustand = __instance.__1__state;
            _seitBild = Time.frameCount;
            _durchlauf = data.Pointer;
            _laeuft = true;
        }
        catch { Beenden(); }
    }

    private static void Beenden()
    {
        _laeuft = false;
        _aktivBis = 0f;
        Aktiv = false;
    }

    /// <summary>Jedes Bild aufrufen, bevor das Tempo gesetzt wird.</summary>
    public static void Tick(bool imKampf)
    {
        if (!_abgefangen) { Aktiv = !imKampf; return; }
        if (!_laeuft) { Aktiv = false; return; }
        try
        {
            var data = Core.Wave.Data;
            // Kampf läuft, oder der Durchlauf wurde mitten in den Effekten verlassen.
            if (imKampf || data == null || data.Pointer != _durchlauf) { Beenden(); return; }

            float jetzt = Time.realtimeSinceStartup;
            if (WendetAn(data)) _aktivBis = jetzt + Nachlauf;
            Aktiv = jetzt < _aktivBis;
        }
        catch { Beenden(); }
    }

    private static bool WendetAn(Core.GameplayData data)
    {
        switch (_zustand)
        {
            case 3: // Dekret "Yield": Gold vor den Feldern
            case 4:
                return true;
            case 6:  // Dekrete auf dem aktuellen Feld
            case 8:  // Effekte der Karte auf dem Feld
            case 10: // Effekte des Felds und seiner Einheiten
                return Time.frameCount - _seitBild >= MindestBilder;
            case 1:  // noch offene Stufenaufstiege und neue Einheiten vor den Effekten ...
            case 14: // ... und danach
                return data.AreasSpawningAllies > 0 || KingdomAreaManager.LevelingUpTerrains;
            default: // Warten auf den geschlossenen Laden, kurze Pause am Ende
                return false;
        }
    }
}
