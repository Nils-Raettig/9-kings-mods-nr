using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Core;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using Wellenstart = Core.Wave.ObjectCompilerGeneratedNPrivateSealedIEnumerator1ObjectIEnumeratorIDisposableInObGaObObUnique;

namespace NineKingsSpeedMod;

/// <summary>
/// Hält den Kampf an, auf Knopfdruck oder von selbst nach einer und/oder zwei Sekunden Kampfzeit. Anders als im Pausemenü bleibt
/// alles sichtbar, damit man z. B. die Stärke der gegnerischen Armee in Ruhe ablesen kann.
///
/// Gezählt wird die Spielzeit ab dem Moment, in dem die Truppen losschlagen. Bei jeder Tempostufe und auch beim
/// Überspringen des Kampfs hält er deshalb an derselben Stelle an.
///
/// Der Schalter "vor Beginn" hält schon nach der letzten Karte an: Alle Effekte sind angewendet, der Kampf hat noch
/// nicht begonnen. Dabei läuft die Zeit weiter, nur der nächste Schritt des Spiels wartet.
/// </summary>
internal static class KampfPause
{
    private static bool _pausiert;
    private static bool _hinweisSteht;
    private static bool _imKampf;
    private static readonly bool[] _erledigt = new bool[2]; // dieser Haltepunkt ist im laufenden Kampf vorbei
    private static float _kampfbeginn;
    private static float _normaleGrenze = -1f;
    private static bool _fehlerGemeldet;

    private static int _wartetBild = -10;    // zuletzt in diesem Bild vor dem Kampf gewartet
    private static IntPtr _wartet;           // der Wellenstart, der gerade wartet
    private static IntPtr _freigegeben;      // der Spieler hat "weiter" gewählt
    private static bool _vorKampfHinweis;

    private static SpeedSettings S => Plugin.Settings;

    // Zwei unabhängige Haltepunkte: 0 = der frühe (nach 1 s), 1 = der späte (nach 2 s).
    private static bool An(int i) => (i == 0 ? S.EarlyPause : S.AutoPause).Value;
    private static float Dauer(int i) => Mathf.Clamp((i == 0 ? S.EarlyPauseSeconds : S.AutoPauseSeconds).Value, 0.1f, 600f);

    /// <summary>true = der Kampf ist angehalten.</summary>
    public static bool Pausiert => _pausiert;

    /// <summary>true = gerade läuft ein Kampf, den man anhalten kann.</summary>
    public static bool Moeglich { get; private set; }

    /// <summary>true = die letzte Karte ist gespielt und der Kampf wartet auf "weiter". Die Feldanzeige liest diese Eigenschaft per Reflection: Namen nicht ändern.</summary>
    public static bool VorKampf => _wartet != IntPtr.Zero;

    public static void Patchen(string harmonyId)
    {
        try { WellenstartPatchen(new Harmony(harmonyId + ".kampfpause")); }
        catch (Exception e) { Plugin.Logger.LogWarning("Pausing before the battle is not available (different game version?). " + e.Message); }
    }

    // Eigene Methode: Fehlt die Klasse in einer anderen Spielversion, fängt Patchen() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WellenstartPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Wellenstart), "MoveNext"), prefix: new HarmonyMethod(typeof(KampfPause), nameof(VorWellenstart)));

    /// <summary>
    /// Das Spiel beginnt den Kampf in dieser Coroutine, wenn alle Effekte angewendet sind. Zustand 1 und 2 sind ihre
    /// letzten Wartepunkte davor (kurze Pause, Laden noch offen). Dort wartet sie hier einfach ein Bild länger.
    /// </summary>
    /// <returns>true = das Spiel soll weitermachen.</returns>
    private static bool VorWellenstart(Wellenstart __instance, ref bool __result)
    {
        try
        {
            int zustand = __instance.__1__state;
            if (zustand == 0) _freigegeben = IntPtr.Zero; // neuer Kampf
            if ((zustand != 1 && zustand != 2) || !SollWarten(__instance.Pointer))
            {
                WartenBeenden();
                return true;
            }
            if (_wartet == IntPtr.Zero) Plugin.Logger.LogInfo("Paused before the battle.");
            _wartet = __instance.Pointer;
            _wartetBild = Time.frameCount;
            __instance.__2__current = null;
            __result = true;
            return false;
        }
        catch (Exception e)
        {
            WartenBeenden();
            Plugin.Logger.LogWarning("Cannot pause before the battle: " + e.Message);
            return true;
        }
    }

    private static bool SollWarten(IntPtr wellenstart)
    {
        if (!S.PauseBefore.Value || _freigegeben == wellenstart) return false;
        if (!S.ShowButtons.Value && S.PauseKey.Value == KeyCode.None) return false; // es gäbe kein "weiter"
        var data = Wave.Data;
        if (data == null || data.Running || data.IsMultiplayer) return false;
        if (GameplayUI.ShopView.GachaStacks > 0) return false; // hier wartet das Spiel selbst
        var gegner = Wave.Enemies;
        return gegner != null && gegner.Count > 0; // Jahre ohne Kampf laufen durch
    }

    private static void WartenBeenden()
    {
        _wartet = IntPtr.Zero;
        if (!_vorKampfHinweis) return;
        _vorKampfHinweis = false;
        KampfHinweis.Ausblenden();
    }

    private static void VorKampfPruefen()
    {
        if (_wartet == IntPtr.Zero) return;
        // Durchgang verlassen: Das Spiel ruft den Wellenstart nicht mehr auf.
        if (Time.frameCount - _wartetBild > 2) { WartenBeenden(); return; }
        bool zeigen = !GameplayUI.ShowingUI && !MenueOffen();
        if (zeigen == _vorKampfHinweis) return;
        _vorKampfHinweis = zeigen;
        if (zeigen) KampfHinweis.Zeigen(Hinweis(Spielsprache.Deutsch ? "Pause vor dem Kampf" : "Paused before the battle"), 0f);
        else KampfHinweis.Ausblenden();
    }

    private static bool MenueOffen()
    {
        var menue = GameplayUI.PauseMenu;
        return menue != null && menue.IsActive();
    }

    public static void Umschalten()
    {
        if (VorKampf)
        {
            _freigegeben = _wartet;
            WartenBeenden();
            Plugin.Logger.LogInfo("The battle begins.");
            return;
        }
        if (_pausiert) Weiter();
        else if (Moeglich) Anhalten("Battle paused.");
    }

    /// <summary>Einmal pro Bild, bevor das Tempo gesetzt wird.</summary>
    public static void Tick()
    {
        try
        {
            GrenzeLoesen();
            VorKampfPruefen();
            Pruefen();
        }
        catch (Exception e)
        {
            Moeglich = _imKampf = false;
            WartenBeenden();
            if (_pausiert) Weiter();
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("The battle cannot be paused: " + e.Message);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Pruefen()
    {
        var data = Wave.Data;
        // Verlässt man den Durchgang oder endet der Kampf, darf die Zeit nicht stehen bleiben.
        Moeglich = data != null && data.Running && !data.IsMultiplayer && !GameplayUI.ShowingUI && !Transition.IsChannelOccupied;
        if (!Moeglich)
        {
            _imKampf = false;
            if (_pausiert) Weiter();
            return;
        }

        if (!data.CombatOn) { _imKampf = false; return; }
        if (!_imKampf)
        {
            _imKampf = true;
            _erledigt[0] = _erledigt[1] = false;
            _kampfbeginn = Time.time;
        }
        for (int i = 0; i < _erledigt.Length; i++)
        {
            if (_erledigt[i] || Rest(i) > 0.001f) continue;
            _erledigt[i] = true;
            if (An(i) && !_pausiert) Anhalten("Battle paused after " + Sekunden(i) + " s.");
        }
    }

    private static float Rest(int i) => _kampfbeginn + Dauer(i) - Time.time;

    /// <summary>Eingestellte Dauer als Text, z. B. "2".</summary>
    public static string Sekunden(int i) => Dauer(i).ToString("0.#", CultureInfo.InvariantCulture).Replace(".", Spielsprache.Deutsch ? "," : ".");

    private static void Anhalten(string meldung)
    {
        _pausiert = true;
        Plugin.Logger.LogInfo(meldung);
    }

    private static void Weiter()
    {
        _pausiert = false;
        _hinweisSteht = false;
        KampfHinweis.Ausblenden();
        // Das Pausemenü hält die Zeit selbst an, dann liefert das Spiel hier 0.
        try { Time.timeScale = Game.GetGameSpeed(); } catch { Time.timeScale = 1f; }
        Plugin.Logger.LogInfo("Battle continues.");
    }

    /// <summary>Hält die Zeit an. Jedes Bild nötig, weil das Spiel sein Tempo ebenfalls jedes Bild setzt.</summary>
    public static void ZeitAnhalten()
    {
        Time.timeScale = 0f;
        // Im Pausemenü läge der Hinweis über dem Menü.
        bool zeigen = !MenueOffen();
        if (zeigen == _hinweisSteht) return;
        _hinweisSteht = zeigen;
        if (zeigen) KampfHinweis.Zeigen(Hinweis(Spielsprache.Deutsch ? "Kampf pausiert" : "Battle paused"), 0f);
        else KampfHinweis.Ausblenden();
    }

    private static string Hinweis(string text)
    {
        bool de = Spielsprache.Deutsch;
        var taste = S.PauseKey.Value;
        if (taste == KeyCode.None) return text;
        return text + (de ? " (weiter mit Taste " + (taste == KeyCode.Pause ? "Pause" : taste.ToString()) + ")" : " (press the " + taste + " key to resume)");
    }

    /// <summary>
    /// Nach dem Setzen des Tempos: Das nächste Bild darf höchstens bis zur selbsttätigen Pause reichen. Bei hohem
    /// Tempo umfasst ein Bild sonst bis zu einer Sekunde Spielzeit und der Kampf hielte zu spät an.
    /// </summary>
    public static void GrenzeSetzen()
    {
        if (!_imKampf || _pausiert) return;
        float normal = Time.maximumDeltaTime;
        float grenze = normal;
        for (int i = 0; i < _erledigt.Length; i++)
            if (An(i) && !_erledigt[i]) grenze = Mathf.Min(grenze, Mathf.Max(Rest(i), Time.fixedDeltaTime));
        if (grenze >= normal) return;
        _normaleGrenze = normal;
        Time.maximumDeltaTime = grenze;
    }

    private static void GrenzeLoesen()
    {
        if (_normaleGrenze < 0f) return;
        Time.maximumDeltaTime = _normaleGrenze;
        _normaleGrenze = -1f;
    }
}
