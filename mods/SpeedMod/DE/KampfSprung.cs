using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using Core;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace NineKingsSpeedMod;

/// <summary>
/// Zwei Schalter, die sich ausschließen. In beiden Fällen berechnet das Spiel den Kampf ganz normal:
/// "Kampf überspringen" zeigt ihn nicht (siehe Standbild), "Kampf im Zeitraffer" zeigt ihn mit etwa zehn Bildern pro
/// Sekunde und lässt die festen Wartezeiten und die Sterbeszene eines Bosses, wie sie sind.
///
/// Dafür läuft der Kampf so schnell, wie der Rechner ihn berechnen kann: ohne Bildratenbegrenzung und fast ohne
/// Bildausgabe. Jeder Rechenschritt umfasst nur kurze Spielzeit, damit Einheiten,
/// Geschosse und Angriffe genauso aufeinandertreffen wie in einem Kampf, den man ansieht. Sieg, Niederlage,
/// Verluste, Belohnungen und Statistik kommen unverändert vom Spiel.
/// </summary>
internal static class KampfSprung
{
    // Spielzeit pro Rechenschritt. Normal ist der kleine Wert, das entspricht dem schnellen Spieltempo bei üblicher
    // Bildrate. Dauert ein Schritt bei sehr großen Heeren lange, wächst er bis zum großen Wert, den auch das
    // Spiel selbst auf langsamen Rechnern pro Bild zulässt. Verpasste Angriffe holt es innerhalb eines Schritts nach.
    private const float KleinerSchritt = 0.05f;
    // Größer nur, wenn das gewählte Kampftempo auf diesem Rechner ohnehin größere Schritte macht: Überspringen soll nie
    // länger dauern als Zusehen.
    private const float GrosserSchritt = 1f / 3f;
    private const float Mindesttempo = 50f;
    private const float GrosserSchrittZeitraffer = 0.25f;
    private const float MindesttempoZeitraffer = 30f;
    private const float BildAbstand = 0.1f;

    private static bool _aktiv;
    private static bool _lief;       // die Welle hat begonnen (Aufmarsch, Kampf, danach Jubel)
    private static bool _gekaempft;  // es kam wirklich zum Kampf; manche Jahre enden ohne
    private static bool _hinweisSteht;
    private static int _gegner;
    private static float _schrittDauer = 1f / 60f;
    private static float _naechsteAnpassung;
    private static float _naechsterHinweis;

    private static int _vSync, _bildrate;
    private static float _maxDelta;
    private static bool _bildausgabeGebremst;
    private static bool _fehlerGemeldet;

    /// <summary>Kampf im Zeitraffer. Stehen beide Schalter in der Konfiguration auf true, gilt Kampf überspringen.</summary>
    public static bool Zeitraffer => Plugin.Settings.CombatFast.Value && !Plugin.Settings.CombatSkip.Value;

    /// <summary>true = gerade läuft ein Kampf, der übersprungen wird oder im Zeitraffer läuft.</summary>
    public static bool Aktiv => _aktiv;

    /// <summary>true = der Hinweis ist in diesem Bild neu erschienen.</summary>
    public static bool HinweisNeu { get; private set; }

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
            HinweisNeu = false;
            if ((_gekaempft || _gegner > 0) && Wave.Data.Running && (!_hinweisSteht || Time.realtimeSinceStartup >= _naechsterHinweis))
            {
                HinweisNeu = !_hinweisSteht;
                _hinweisSteht = true;
                _naechsterHinweis = Time.realtimeSinceStartup + 0.25f;
                KampfHinweis.Zeigen(Stand(Wave.Data.SpawningEnemies ? 0 : Wave.EnemiesAlive), 0f);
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

    /// <summary>Steht das Bild, zeigt der Hinweis, wie weit der Kampf ist.</summary>
    private static string Stand(int gegner)
    {
        bool de = Spielsprache.Deutsch;
        if (Zeitraffer) return de ? "Kampf im Zeitraffer ..." : "Fast-forwarding battle ...";
        string text = de ? "Kampf wird übersprungen ..." : "Skipping battle ...";
        if (gegner <= 0) return text;
        string zahl = gegner.ToString("#,0", CultureInfo.InvariantCulture);
        return text + (de ? " noch " + zahl.Replace(',', '.') + " Gegner" : " " + zahl + (gegner == 1 ? " enemy left" : " enemies left"));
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
        if (!_lief || (!Plugin.Settings.CombatSkip.Value && !Zeitraffer)) return false;
        if (Zeitraffer && data.isBossDeathAnimationPlaying) return false; // eine eigene Szene
        // Pause und Fenster gehören dem Spieler.
        return Time.timeScale > 0.0001f && !GameplayUI.ShowingSingleUI;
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
        string was = Zeitraffer ? (de ? "Kampf im Zeitraffer: " : "Battle fast-forwarded: ") : (de ? "Kampf übersprungen: " : "Battle skipped: ");
        KampfHinweis.Zeigen(was + (de ? (sieg ? "Sieg" : "Niederlage") : (sieg ? "victory" : "defeat")), 3f);
        Plugin.Logger.LogInfo((Zeitraffer ? "Kampf im Zeitraffer: " : "Kampf übersprungen: ") + (sieg ? "Sieg" : "Niederlage"));
    }

    private static void Rechnen(float gewaehltesTempo)
    {
        // Gleitender Mittelwert, einzelne Hänger zählen nur begrenzt.
        float dauer = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.25f);
        _schrittDauer = Mathf.Lerp(_schrittDauer, dauer, 0.1f);

        float schritt = Schritt(_schrittDauer, gewaehltesTempo, Zeitraffer);
        Time.maximumDeltaTime = schritt;
        Time.timeScale = Mathf.Clamp(schritt / _schrittDauer, 1f, 100f);

        if (Standbild.Aktiv || Time.realtimeSinceStartup < _naechsteAnpassung) return;
        _naechsteAnpassung = Time.realtimeSinceStartup + 0.25f;
        OnDemandRendering.renderFrameInterval = Mathf.Clamp(Mathf.RoundToInt(BildAbstand / _schrittDauer), 1, 100);
    }

    /// <summary>Spielzeit für einen Rechenschritt, der so viele echte Sekunden dauert.</summary>
    internal static float Schritt(float dauer, float gewaehltesTempo, bool zeitraffer) => zeitraffer
        ? Mathf.Clamp(dauer * Mathf.Max(MindesttempoZeitraffer, gewaehltesTempo), KleinerSchritt, GrosserSchrittZeitraffer)
        : Mathf.Clamp(dauer * Mathf.Max(Mindesttempo, gewaehltesTempo), KleinerSchritt,
            Mathf.Clamp(dauer * gewaehltesTempo, GrosserSchritt, 1f));
}
