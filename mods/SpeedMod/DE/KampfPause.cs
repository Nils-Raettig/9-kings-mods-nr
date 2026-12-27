using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Core;
using GameplayInterface;
using UnityEngine;

namespace NineKingsSpeedMod;

/// <summary>
/// Hält den Kampf an, auf Knopfdruck oder von selbst nach einer und/oder zwei Sekunden Kampfzeit. Anders als im Pausemenü bleibt
/// alles sichtbar, damit man z. B. die Stärke der gegnerischen Armee in Ruhe ablesen kann.
///
/// Gezählt wird die Spielzeit ab dem Moment, in dem die Truppen losschlagen. Bei jeder Tempostufe und auch beim
/// Überspringen des Kampfs hält er deshalb an derselben Stelle an.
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

    private static SpeedSettings S => Plugin.Settings;

    // Zwei unabhängige Haltepunkte: 0 = der frühe (nach 1 s), 1 = der späte (nach 2 s).
    private static bool An(int i) => (i == 0 ? S.EarlyPause : S.AutoPause).Value;
    private static float Dauer(int i) => Mathf.Clamp((i == 0 ? S.EarlyPauseSeconds : S.AutoPauseSeconds).Value, 0.1f, 600f);

    /// <summary>true = der Kampf ist angehalten.</summary>
    public static bool Pausiert => _pausiert;

    /// <summary>true = gerade läuft ein Kampf, den man anhalten kann.</summary>
    public static bool Moeglich { get; private set; }

    public static void Umschalten()
    {
        if (_pausiert) Weiter();
        else if (Moeglich) Anhalten("Kampf angehalten.");
    }

    /// <summary>Einmal pro Bild, bevor das Tempo gesetzt wird.</summary>
    public static void Tick()
    {
        try
        {
            GrenzeLoesen();
            Pruefen();
        }
        catch (Exception e)
        {
            Moeglich = _imKampf = false;
            if (_pausiert) Weiter();
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Kampf lässt sich nicht anhalten: " + e.Message);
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
            if (An(i) && !_pausiert) Anhalten("Kampf nach " + Sekunden(i) + " s angehalten.");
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
        Plugin.Logger.LogInfo("Kampf läuft weiter.");
    }

    /// <summary>Hält die Zeit an. Jedes Bild nötig, weil das Spiel sein Tempo ebenfalls jedes Bild setzt.</summary>
    public static void ZeitAnhalten()
    {
        Time.timeScale = 0f;
        // Im Pausemenü läge der Hinweis über dem Menü.
        var menue = GameplayUI.PauseMenu;
        bool zeigen = menue == null || !menue.IsActive();
        if (zeigen == _hinweisSteht) return;
        _hinweisSteht = zeigen;
        if (zeigen) KampfHinweis.Zeigen(Hinweis(), 0f);
        else KampfHinweis.Ausblenden();
    }

    private static string Hinweis()
    {
        bool de = Spielsprache.Deutsch;
        string text = de ? "Kampf pausiert" : "Battle paused";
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
