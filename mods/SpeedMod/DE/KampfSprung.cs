using System;
using System.Runtime.CompilerServices;
using Core;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace NineKingsSpeedMod;

/// <summary>
/// Schalter "Kampf überspringen": Der Kampf wird vom Spiel ganz normal berechnet, nur nicht vorgeführt.
///
/// Dafür läuft der Kampf so schnell, wie der Rechner ihn berechnen kann: ohne Bildratenbegrenzung und mit weniger
/// Bildausgabe (nur jeder zweite bis vierte Rechenschritt wird gezeichnet). Jeder Rechenschritt umfasst nur kurze Spielzeit, damit Einheiten,
/// Geschosse und Angriffe genauso aufeinandertreffen wie in einem Kampf, den man ansieht. Sieg, Niederlage,
/// Verluste, Belohnungen und Statistik kommen unverändert vom Spiel.
/// </summary>
internal static class KampfSprung
{
    // Spielzeit pro Rechenschritt. Je länger der Rechner für einen Schritt braucht, desto mehr Spielzeit umfasst er, bis
    // zum großen Wert: So viel lässt auch das Spiel selbst pro Bild höchstens zu. Verpasste Angriffe holt es innerhalb
    // eines Schritts nach. Darüber geht es nur, wenn das gewählte Kampftempo ohnehin größere Schritte macht, damit
    // Überspringen nie länger dauert als Zusehen.
    private const float KleinerSchritt = 0.05f;
    private const float GrosserSchritt = 1f / 3f;
    private const float GroessterSchritt = 1f;
    private const float Mindesttempo = 100f;
    private const float BildAbstand = 0.1f;
    // Zeichnet Unity seltener, bleiben Zwischenspeicher zu lange belegt. Das füllt das Protokoll mit Warnungen, und der
    // Kampf ruckelt sichtbar.
    private const int HoechsterBildAbstand = 4;

    private static bool _aktiv;
    private static bool _lief;       // die Welle hat begonnen (Aufmarsch, Kampf, danach Jubel)
    private static bool _gekaempft;  // es kam wirklich zum Kampf; manche Jahre enden ohne
    private static bool _hinweisSteht;
    private static int _gegner;
    private static float _schrittDauer = 1f / 60f;
    private static float _naechsteAnpassung;

    private static int _vSync, _bildrate;
    private static float _maxDelta;
    private static bool _bildausgabeGebremst;
    private static bool _fehlerGemeldet;

    /// <summary>true = gerade läuft ein Kampf, der übersprungen wird.</summary>
    public static bool Aktiv => _aktiv;

    public static void Patchen(string harmonyId)
    {
        try { TonPatchen(new Harmony(harmonyId + ".kampfsprung")); }
        catch (Exception e) { Plugin.Logger.LogWarning("Kampf überspringen: Kampfgeräusche bleiben an. " + e.Message); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void TonPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(Audio), nameof(Audio.Play), new[] { typeof(AudioPlayOperation) }),
            prefix: new HarmonyMethod(typeof(KampfSprung), nameof(Ton)));

    /// <summary>Ein Kampf in wenigen Sekunden wäre sonst ein einziger Lärm. Musik und Oberfläche bleiben hörbar.</summary>
    private static bool Ton(AudioPlayOperation pop)
    {
        if (!_aktiv) return true;
        try
        {
            return pop == null || pop.Type != Core.AudioType.Sfx;
        }
        catch { return true; }
    }

    /// <summary>Einmal pro Bild. Gibt true zurück, wenn der Kampf gerade übersprungen wird und das Tempo gesetzt ist.</summary>
    public static bool Tick(float grundtempo, float gewaehlteStufe)
    {
        try
        {
            bool springen = grundtempo > 0.0001f && Ansteht();
            if (springen != _aktiv)
            {
                if (springen) Beginnen(); else Beenden();
            }
            if (!_aktiv) return false;
            Rechnen(grundtempo * gewaehlteStufe);
            if (!_hinweisSteht && _gekaempft && Wave.Data.Running)
            {
                _hinweisSteht = true;
                KampfHinweis.Zeigen(Spielsprache.Deutsch ? "Kampf wird übersprungen ..." : "Skipping battle ...", 0f);
            }
            return true;
        }
        catch (Exception e)
        {
            Beenden();
            if (!_fehlerGemeldet)
            {
                _fehlerGemeldet = true;
                Plugin.Logger.LogWarning("Kampf überspringen nicht möglich: " + e.Message);
            }
            return false;
        }
    }

    /// <summary>Vom Aufmarsch bis zur Kartenauswahl bzw. zum Sieges- oder Niederlagenbildschirm.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Ansteht()
    {
        var data = Wave.Data;
        if (data == null || !KampfPhase.BisAuswahl) { _lief = false; return false; }

        if (data.Running)
        {
            if (!_lief) { _lief = true; _gekaempft = false; }
            _gekaempft |= data.CombatOn;
            _gegner = data.SpawningEnemies ? 1 : Wave.EnemiesAlive;
        }
        if (!_lief || !Plugin.Settings.CombatSkip.Value) return false;
        // Pause und Fenster gehören dem Spieler, der Tod eines Bosses ist eine eigene Szene.
        return Time.timeScale > 0.0001f && !GameplayUI.ShowingSingleUI && !data.isBossDeathAnimationPlaying;
    }

    private static void Beginnen()
    {
        _aktiv = true;
        _schrittDauer = 1f / 60f;
        _naechsteAnpassung = 0f;
        _maxDelta = Time.maximumDeltaTime;
        _vSync = QualitySettings.vSyncCount;
        _bildrate = Application.targetFrameRate;
        _bildausgabeGebremst = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        _hinweisSteht = false;
    }

    public static void Beenden()
    {
        if (_bildausgabeGebremst)
        {
            _bildausgabeGebremst = false;
            OnDemandRendering.renderFrameInterval = 1;
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _bildrate;
            Time.maximumDeltaTime = _maxDelta;
        }
        if (!_aktiv) return;
        _aktiv = false;

        var data = Wave.Data;
        if (data != null && !data.Running && _gekaempft)
        {
            _gekaempft = false;
            ErgebnisZeigen();
        }
        else if (_hinweisSteht) KampfHinweis.Ausblenden(); // Pause, Fenster oder ausgeschaltet: Der Kampf geht sichtbar weiter
    }

    private static void ErgebnisZeigen()
    {
        bool de = Spielsprache.Deutsch;
        bool sieg = _gegner <= 0;
        KampfHinweis.Zeigen(sieg
            ? (de ? "Kampf übersprungen: Sieg" : "Battle skipped: victory")
            : (de ? "Kampf übersprungen: Niederlage" : "Battle skipped: defeat"), 3f);
        Plugin.Logger.LogInfo("Kampf übersprungen: " + (sieg ? "Sieg" : "Niederlage"));
    }

    private static void Rechnen(float gewaehltesTempo)
    {
        // Jedes Bild: Der Low-PC-Modus der Notebook-Mod begrenzt die Bildrate sonst sofort wieder auf 60. Dann wäre ein
        // übersprungener Kampf nicht schneller als ein angesehener.
        if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
        if (Application.targetFrameRate != -1) Application.targetFrameRate = -1;

        // Gleitender Mittelwert, einzelne Hänger zählen nur begrenzt.
        float dauer = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.25f);
        _schrittDauer = Mathf.Lerp(_schrittDauer, dauer, 0.1f);

        float schritt = Schritt(_schrittDauer, gewaehltesTempo);
        Time.maximumDeltaTime = schritt;
        Time.timeScale = Mathf.Clamp(schritt / _schrittDauer, 1f, 100f);

        if (Time.realtimeSinceStartup < _naechsteAnpassung) return;
        _naechsteAnpassung = Time.realtimeSinceStartup + 0.25f;
        OnDemandRendering.renderFrameInterval = Mathf.Clamp(Mathf.RoundToInt(BildAbstand / _schrittDauer), 1, HoechsterBildAbstand);
    }

    /// <summary>Spielzeit für einen Rechenschritt, der so viele echte Sekunden dauert.</summary>
    internal static float Schritt(float dauer, float gewaehltesTempo) =>
        Mathf.Clamp(dauer * Mathf.Max(Mindesttempo, gewaehltesTempo), KleinerSchritt,
            Mathf.Clamp(dauer * gewaehltesTempo, GrosserSchritt, GroessterSchritt));
}
