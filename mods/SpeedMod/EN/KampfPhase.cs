using System;
using System.Runtime.CompilerServices;
using Core.Controllers;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using Ablauf = Core.Controllers.WaveEffectProcessor.__c__DisplayClass7_0.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObBoEn1KiKiObObUnique;

namespace NineKingsSpeedMod;

/// <summary>
/// Erkennt den Zeitraum rund um einen Kampf. Er beginnt, sobald das Spiel die ersten Effekte auf die Felder
/// anwendet (ohne Effekte: mit dem Kampf selbst). Es gibt zwei Enden:
///   Aktiv      bis der Kampf entschieden ist, also vor dem Jubel der Einheiten,
///   BisAuswahl bis danach die Kartenauswahl oder der Sieges- bzw. Niederlagenbildschirm kommt.
///
/// Den Beginn liest die Mod am Ablauf WaveEffectProcessor.ProcessStartEffects() mit. Diese Coroutine geht alle
/// belegten Felder durch und merkt sich in __1__state, worauf sie gerade wartet. Den Kampf meldet
/// GameplayData.Running, das Ende des Aufmarschs CombatOn, den Sieg schon Wave.m_EndBatleTime.
/// Gleiche Datei in Speed-Mod und Feldanzeige: Änderungen bitte in beiden übernehmen.
/// </summary>
internal static class KampfPhase
{
    // Felder ohne Effekt sind nach wenigen Bildern abgehakt. Erst wenn das Spiel länger an einem Schritt wartet,
    // läuft dort wirklich ein Effekt.
    private const int MindestBilder = 4;

    // Kommt so lange (echte Sekunden, ohne Pause; bei verlangsamtem Spiel entsprechend länger) weder Kampf noch Bildschirm, wurde der Ablauf abgebrochen.
    private const float Abbruch = 5f;

    private static bool _effekteLaufen;
    private static int _zustand;
    private static int _seitBild;
    private static IntPtr _effektDurchlauf;

    private static IntPtr _durchlauf;
    private static bool _liefVorher;
    private static bool _gekaempft;
    private static bool _kampfAn;
    private static float _leerlauf;
    private static bool _fehlerGemeldet;

    /// <summary>Vom Anwenden der Effekte bis zum Ende des Kampfs.</summary>
    public static bool Aktiv { get; private set; }

    /// <summary>true = die Truppen stehen bereit und kämpfen. Davor (Effekte, Aufmarsch) ist nur Aktiv gesetzt.</summary>
    public static bool ImKampf => Aktiv && _kampfAn;

    /// <summary>true = ein Durchlauf ist geladen (nicht im Hauptmenü).</summary>
    public static bool ImDurchlauf => _durchlauf != IntPtr.Zero;

    /// <summary>Vom Anwenden der Effekte bis zur Kartenauswahl bzw. zum Sieges- oder Niederlagenbildschirm.</summary>
    public static bool BisAuswahl { get; private set; }

    public static void Patchen(string harmonyId)
    {
        try
        {
            AblaufPatchen(new Harmony(harmonyId + ".kampfphase"));
            Plugin.Logger.LogInfo("Period from applying the effects to the end of battle is detected.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Applying of effects cannot be detected (different game version?). The period only starts with the battle. " + e.Message);
        }
    }

    // Eigene Methode: Fehlt die Klasse in einer anderen Spielversion, fängt Patchen() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AblaufPatchen(Harmony h)
    {
        var schritt = AccessTools.Method(typeof(Ablauf), "MoveNext") ?? throw new MissingMethodException("ProcessStartEffects.MoveNext");
        var stopp = AccessTools.Method(typeof(WaveEffectProcessor), "StopEffects") ?? throw new MissingMethodException("WaveEffectProcessor.StopEffects");
        h.Patch(stopp, postfix: new HarmonyMethod(typeof(KampfPhase), nameof(EffekteZuEnde)));
        h.Patch(schritt, postfix: new HarmonyMethod(typeof(KampfPhase), nameof(NachSchritt)));
    }

    private static void NachSchritt(Ablauf __instance, bool __result)
    {
        try
        {
            var data = __result ? Core.Wave.Data : null;
            if (data == null) { EffekteZuEnde(); return; }
            _zustand = __instance.__1__state;
            _seitBild = Time.frameCount;
            _effektDurchlauf = data.Pointer;
            _effekteLaufen = true;
        }
        catch { EffekteZuEnde(); }
    }

    private static void EffekteZuEnde() => _effekteLaufen = false;

    private static void Beenden()
    {
        Aktiv = false;
        BisAuswahl = false;
        _gekaempft = false;
        _kampfAn = false;
        _leerlauf = 0f;
    }

    /// <summary>Einmal pro Bild aufrufen.</summary>
    public static void Tick()
    {
        try { Pruefen(); }
        catch (Exception e)
        {
            Beenden();
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Battle period cannot be read: " + e.Message);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Pruefen()
    {
        var data = Core.Wave.Data;
        var durchlauf = data == null ? IntPtr.Zero : data.Pointer;
        if (durchlauf != _durchlauf)
        {
            // Anderer Durchlauf geladen oder zurück im Hauptmenü.
            _durchlauf = durchlauf;
            _liefVorher = false;
            if (_effektDurchlauf != durchlauf) EffekteZuEnde();
            Beenden();
        }
        if (data == null) return;

        bool laeuft = data.Running;
        bool kampfBeginnt = laeuft && !_liefVorher;
        _liefVorher = laeuft;

        if (kampfBeginnt || (!laeuft && _effekteLaufen && WendetAn(data)))
        {
            BisAuswahl = true;
            _gekaempft = laeuft;
            _leerlauf = 0f;
        }
        if (!BisAuswahl) { Aktiv = false; return; }

        // Zwischendurch kann das Spiel ein einzelnes Fenster öffnen, z. B. für den Inhalt einer Truhe.
        bool fenster = GameplayUI.ShowingSingleUI;

        _kampfAn = laeuft && data.CombatOn;
        if (laeuft)
        {
            _leerlauf = 0f;
            Aktiv = !fenster && !Entschieden(data);
            return;
        }

        if (_gekaempft)
        {
            Aktiv = false;
            if (GameplayUI.ShowingUI) { Beenden(); return; }
        }
        else Aktiv = !fenster;

        bool wartet = (!_gekaempft && _effekteLaufen) || data.WaitingToOpenUI || fenster || Time.timeScale <= 0.0001f;
        _leerlauf = wartet ? 0f : _leerlauf + Time.unscaledDeltaTime * Mathf.Min(1f, Time.timeScale);
        if (_leerlauf > Abbruch) Beenden();
    }

    /// <summary>
    /// Alle Gegner sind besiegt: Das Spiel lässt die Einheiten noch kurz jubeln (m_EndBatleTime) oder zeigt
    /// den Tod des Bosses, bevor es den Kampf beendet.
    /// </summary>
    private static bool Entschieden(Core.GameplayData data)
    {
        if (data.SpawningEnemies || Core.Wave.EnemiesAlive > 0) return false;
        if (data.isBossDeathAnimationPlaying) return true;
        var welle = Core.Wave.Instance;
        return welle != null && welle.m_EndBatleTime > 0f;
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
