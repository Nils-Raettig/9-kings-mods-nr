using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NineKingsSpeedMod;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.speedmod";
    public const string Name = "9 Kings Speed Mod";
    public const string Version = "1.17.0";

    internal static ManualLogSource Logger;
    internal static SpeedSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new SpeedSettings(Config);
        SpeedController.Instance = AddComponent<SpeedController>();
        SegenMarkierung.Binden(Config);
        SegenMarkierung.Patchen(Guid);
        KampfPhase.Patchen(Guid);
        OhneAblauf.Patchen(Guid);
        KampfSprung.Patchen(Guid);
        KampfPause.Patchen(Guid);
        Vorhang.Patchen(Guid);
        Log.LogInfo($"{Name} {Version} geladen. Effekttempo: {Settings.EffectKey.Value}, Kampftempo: {Settings.CombatKey.Value}, Sonstiges Spiel: {Settings.GameKey.Value}");
    }
}

/// <summary>Alle Einstellungen aus BepInEx\config\nils.ninekings.speedmod.cfg</summary>
internal class SpeedSettings
{
    private const string DefaultLevels = "1, 2, 3, 5, 10, 15, 20, 30, 50";

    private readonly ConfigFile _config;

    public ConfigEntry<KeyCode> EffectKey;
    public ConfigEntry<string> EffectLevelsRaw;
    public ConfigEntry<string> EffectLabel;
    public ConfigEntry<bool> EffectsInstant;
    public ConfigEntry<KeyCode> EffectsInstantKey;
    public ConfigEntry<KeyCode> CombatKey;
    public ConfigEntry<string> CombatLevelsRaw;
    public ConfigEntry<string> CombatLabel;
    public ConfigEntry<bool> CombatSkip;
    public ConfigEntry<KeyCode> CombatSkipKey;
    public ConfigEntry<KeyCode> PauseKey;
    public ConfigEntry<bool> PauseBefore;
    public ConfigEntry<bool> EarlyPause;
    public ConfigEntry<float> EarlyPauseSeconds;
    public ConfigEntry<bool> AutoPause;
    public ConfigEntry<float> AutoPauseSeconds;
    public ConfigEntry<KeyCode> GameKey;
    public ConfigEntry<string> GameLevelsRaw;
    public ConfigEntry<string> GameLabel;
    public ConfigEntry<KeyCode> ResetKey;
    public ConfigEntry<KeyCode> ReloadKey;
    public ConfigEntry<bool> ShowButtons;
    public ConfigEntry<float> ButtonScale;
    public ConfigEntry<float> OffsetX;
    public ConfigEntry<float> OffsetY;
    public ConfigEntry<bool> SlowRows;
    public ConfigEntry<bool> CoverField;
    public ConfigEntry<bool> FontButtons;
    public ConfigEntry<bool> Tooltips;

    public List<float> EffectLevels = new();
    public List<float> CombatLevels = new();
    public List<float> GameLevels = new();

    // Stufen zum Verlangsamen des Kampfs: dieselben Zahlen wie beim Beschleunigen, 2 heißt hier halbes Tempo.
    public List<float> CombatSlow = new();

    public SpeedSettings(ConfigFile config)
    {
        _config = config;

        EffectKey = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Taste", KeyCode.F6,
            "Schaltet das Effekttempo eine Stufe hoch. Es wirkt ab dem Moment, in dem vor dem Kampf Effekte angewendet werden, bis die Truppen ihre Position eingenommen haben. Mit gedrückter Umschalttaste (Shift) eine Stufe runter.");
        EffectLevelsRaw = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Stufen", DefaultLevels,
            "Beschleunigungsstufen, durch Komma getrennt. Die erste Stufe ist der Startwert (1 = normales Tempo). Dezimalzahlen mit Punkt, z.B. 1.5. Erlaubt: 0.1 bis 100.");
        EffectLabel = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Beschriftung", "Effekttempo",
            "Text vor der Knopfreihe im Spiel. Der Standardtext folgt automatisch der Spielsprache, ein eigener Text gilt immer.");
        EffectsInstant = config.Bind("1 - Felder (Effekte und Verbesserungen)", "OhneAblauf", false,
            "true = Effekte (Karten, Gebäude, Segen usw.) werden sofort angewendet, ohne sie nacheinander vorzuführen. Lässt sich im Spiel umschalten.");
        EffectsInstantKey = config.Bind("1 - Felder (Effekte und Verbesserungen)", "OhneAblaufTaste", KeyCode.None,
            "Taste zum Umschalten von Effekte ohne Ablauf. None = keine Taste.");

        CombatKey = config.Bind("2 - Kampf", "Taste", KeyCode.F7,
            "Schaltet das Kampftempo eine Stufe hoch. Es wirkt nur, während der Kampf stattfindet. Mit gedrückter Umschalttaste (Shift) eine Stufe runter, unter 1x wird verlangsamt.");
        CombatLevelsRaw = config.Bind("2 - Kampf", "Stufen", DefaultLevels,
            "Beschleunigungsstufen für den Kampf, durch Komma getrennt. Die erste Stufe ist der Startwert.");
        CombatLabel = config.Bind("2 - Kampf", "Beschriftung", "Kampftempo",
            "Text vor der Knopfreihe im Spiel. Der Standardtext folgt automatisch der Spielsprache, ein eigener Text gilt immer.");
        CombatSkip = config.Bind("2 - Kampf", "Ueberspringen", false,
            "true = der Kampf wird normal berechnet, aber nicht vorgeführt: Er läuft so schnell, wie der Rechner ihn berechnen kann. Sieg, Niederlage, Verluste und Belohnungen bleiben wie bei einem angesehenen Kampf. Lässt sich im Spiel umschalten.");
        CombatSkipKey = config.Bind("2 - Kampf", "UeberspringenTaste", KeyCode.None,
            "Taste zum Umschalten von Kampf überspringen. None = keine Taste.");
        PauseKey = config.Bind("2 - Kampf", "PauseTaste", KeyCode.Pause,
            "Hält den Kampf an oder lässt ihn weiterlaufen, wie der Knopf im Spiel. None = keine Taste.");
        PauseBefore = config.Bind("2 - Kampf", "PauseVorKampf", false,
            "true = nach der letzten Karte wartet das Spiel vor dem Kampf, bis du auf weiter klickst oder die PauseTaste drückst, z. B. um die Truppenstärken zu vergleichen. Lässt sich im Spiel umschalten.");
        EarlyPause = config.Bind("2 - Kampf", "FruehePause", false,
            "true = jeder Kampf hält schon nach einer Sekunde von selbst an. Unabhängig von PauseVonSelbst: Sind beide an, hält der Kampf zweimal an. Lässt sich im Spiel umschalten.");
        EarlyPauseSeconds = config.Bind("2 - Kampf", "FruehePauseNachSekunden", 1f,
            "Kampfzeit in Sekunden bis zur frühen Pause, gerechnet wie bei PauseNachSekunden. Erlaubt: 0.1 bis 600.");
        AutoPause = config.Bind("2 - Kampf", "PauseVonSelbst", false,
            "true = jeder Kampf hält nach kurzer Zeit von selbst an, z. B. um die Stärke der gegnerischen Armee abzulesen. Lässt sich im Spiel umschalten.");
        AutoPauseSeconds = config.Bind("2 - Kampf", "PauseNachSekunden", 2f,
            "Kampfzeit in Sekunden bis zu dieser Pause, gerechnet bei normalem Tempo ab Beginn des Kampfs. Erlaubt: 0.1 bis 600.");

        GameKey = config.Bind("5 - Spieltempo", "Taste", KeyCode.F1,
            "Schaltet die Reihe Sonstiges Spiel eine Stufe hoch. Sie wirkt nur, wenn gerade keine Effekte angewendet werden und kein Kampf stattfindet. Mit gedrückter Umschalttaste (Shift) eine Stufe runter.");
        GameLevelsRaw = config.Bind("5 - Spieltempo", "Stufen", DefaultLevels,
            "Beschleunigungsstufen für das übrige Spiel, durch Komma getrennt. Die erste Stufe ist der Startwert (1 = normales Tempo).");
        GameLabel = config.Bind("5 - Spieltempo", "Beschriftung", "Sonstiges Spiel",
            "Text vor der Knopfreihe im Spiel. Der Standardtext folgt automatisch der Spielsprache, ein eigener Text gilt immer.");

        ResetKey = config.Bind("3 - Allgemein", "ZuruecksetzenTaste", KeyCode.F8,
            "Setzt alle drei Reihen auf ihre erste Stufe zurück.");
        ReloadKey = config.Bind("3 - Allgemein", "KonfigNeuLadenTaste", KeyCode.F9,
            "Liest diese Datei neu ein, ohne das Spiel neu zu starten (z.B. nach dem Ändern der Stufen).");

        ShowButtons = config.Bind("4 - Darstellung", "KnoepfeAnzeigen", true,
            "Zeigt die Knopfreihen unter der Tempo-Anzeige des Spiels oben rechts.");
        ButtonScale = config.Bind("4 - Darstellung", "Groesse", 1f,
            "Größe der Knöpfe. 1 = passend zu den Tempo-Knöpfen des Spiels, 1.5 = anderthalbmal so groß.");
        OffsetX = config.Bind("4 - Darstellung", "VerschiebungX", 0f,
            "Verschiebt die Knöpfe nach rechts (positiv) oder links (negativ), in Spiel-Pixeln.");
        OffsetY = config.Bind("4 - Darstellung", "VerschiebungY", 0f,
            "Verschiebt die Knöpfe nach oben (positiv) oder unten (negativ), in Spiel-Pixeln.");

        SlowRows = config.Bind("4 - Darstellung", "VerlangsamenAnzeigen", true,
            "true = unter der Reihe Kampftempo steht eine zweite Reihe zum Verlangsamen mit denselben Stufen und einem Minuszeichen davor. -2x = halbes Tempo. false = der Kampf lässt sich nicht verlangsamen.");
        CoverField = config.Bind("4 - Darstellung", "FeldVerdecken", true,
            "true = solange ein Kampf übersprungen wird, liegt eine dunkle Fläche über dem Spielfeld. Mit Effekte ohne Ablauf auch schon über den Effekten vor diesem Kampf. false = das Spielfeld bleibt sichtbar.");
        FontButtons = config.Bind("4 - Darstellung", "SchriftSchalterAnzeigen", true,
            "true = unter den Knopfreihen steht eine Zeile SCHRIFT mit A- und A+, mit der sich die Schriftgröße der Knöpfe im Spiel ändern lässt.");
        Tooltips = config.Bind("4 - Darstellung", "ErklaerungenAnzeigen", true,
            "true = steht der Mauszeiger auf dem Titel einer Reihe (z.B. Effekttempo), erscheint darunter eine kurze Erklärung.");
        Schrift.Binden(config, "4 - Darstellung");

        ParseLevels();
    }

    public void Reload()
    {
        _config.Reload();
        ParseLevels();
    }

    private void ParseLevels()
    {
        EffectLevels = Parse(EffectLevelsRaw.Value, "Effekttempo");
        CombatLevels = Parse(CombatLevelsRaw.Value, "Kampftempo");
        GameLevels = Parse(GameLevelsRaw.Value, "Sonstiges Spiel");
        CombatSlow = SlowRows.Value ? CombatLevels.FindAll(v => v > 1.001f) : new List<float>(); // ohne Reihe auch nicht per Taste
    }

    private static List<float> Parse(string raw, string what)
    {
        var result = new List<float>();
        foreach (var part in (raw ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var text = part.Trim().TrimEnd('x', 'X');
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0f)
                result.Add(Mathf.Clamp(v, 0.1f, 100f));
            else
                Plugin.Logger?.LogWarning($"[{what}] Ungültige Stufe ignoriert: '{part}'");
        }
        if (result.Count == 0)
        {
            Plugin.Logger?.LogWarning($"[{what}] Keine gültigen Stufen gefunden, nutze Standard: {DefaultLevels}");
            return Parse(DefaultLevels, what);
        }
        return result;
    }
}

/// <summary>
/// Läuft jedes Frame. Liest das vom Spiel gewünschte Tempo (Normal/Schnell/Superschnell)
/// und multipliziert es mit der Stufe der Reihe, die gerade gilt:
///   Effekttempo  vom Anwenden der Effekte vor dem Kampf, bis die Truppen aufgestellt sind,
///   Kampftempo   während des Kampfs,
///   Sonstiges    in der übrigen Zeit, also immer dann, wenn keine der beiden anderen Reihen gilt.
/// Im Hauptmenü gilt das normale Tempo des Spiels.
/// Der Kampf lässt sich in einer zweiten Reihe auch verlangsamen. Es gilt immer nur eine Stufe, schneller oder langsamer.
/// Baut außerdem die Knopfreihen unter die Tempo-Anzeige des Spiels.
/// </summary>
public class SpeedController : MonoBehaviour
{
    public SpeedController(IntPtr ptr) : base(ptr) { }

    internal static SpeedController Instance;

    private int _effectIndex;
    private int _combatIndex; // kleiner 0: Stufe der Reihe zum Verlangsamen, -1 ist deren erste
    private int _gameIndex;
    private bool _weChangedTimeScale;
    private float _originalMaxDeltaTime = -1f;
    private bool _gameSpeedBroken;
    private bool _combatCheckBroken;
    private bool _inCombat;

    private readonly SpeedPanel _panel = new();
    private float _nextPanelCheck;

    private static SpeedSettings S => Plugin.Settings;

    internal float EffectFactor => S.EffectLevels[Mathf.Clamp(_effectIndex, 0, S.EffectLevels.Count - 1)];
    internal float CombatFactor => Factor(_combatIndex, S.CombatLevels, S.CombatSlow);
    internal float GameFactor => S.GameLevels[Mathf.Clamp(_gameIndex, 0, S.GameLevels.Count - 1)];

    internal static float Factor(int index, List<float> levels, List<float> slow)
    {
        index = Limit(index, levels, slow);
        return index < 0 ? 1f / slow[-index - 1] : levels[index];
    }

    private static int Limit(int index, List<float> levels, List<float> slow) => Mathf.Clamp(index, -slow.Count, levels.Count - 1);

    internal int EffectIndex => _effectIndex;
    internal int CombatIndex => _combatIndex;
    internal int GameIndex => _gameIndex;
    internal bool InCombat => _inCombat;

    /// <summary>Die Reihe, die gerade gilt. None = normales Tempo des Spiels.</summary>
    internal SpeedRow ActiveRow
    {
        get
        {
            if (KampfPhase.ImKampf) return SpeedRow.Combat;
            if (KampfPhase.Aktiv) return SpeedRow.Effect;
            return KampfPhase.ImDurchlauf ? SpeedRow.Game : SpeedRow.None;
        }
    }

    /// <summary>Stufe der Reihe, die gerade gilt, sonst 1.</summary>
    internal float ActiveFactor => ActiveRow switch
    {
        SpeedRow.Game => GameFactor,
        SpeedRow.Combat => CombatFactor,
        SpeedRow.Effect => EffectFactor,
        _ => 1f,
    };

    internal void SetEffectIndex(int i) { _effectIndex = Mathf.Clamp(i, 0, S.EffectLevels.Count - 1); Announce(); }
    internal void SetCombatIndex(int i) { _combatIndex = Limit(i, S.CombatLevels, S.CombatSlow); Announce(); }
    internal void SetGameIndex(int i) { _gameIndex = Mathf.Clamp(i, 0, S.GameLevels.Count - 1); Announce(); }

    internal void SetEffectsInstant(bool an) { S.EffectsInstant.Value = an; AnnounceSwitches(); }
    internal void SetPauseBefore(bool an) { S.PauseBefore.Value = an; AnnounceSwitches(); }
    internal void SetEarlyPause(bool an) { S.EarlyPause.Value = an; AnnounceSwitches(); }
    internal void SetAutoPause(bool an) { S.AutoPause.Value = an; AnnounceSwitches(); }
    internal void SetCombatSkip(bool an) { S.CombatSkip.Value = an; AnnounceSwitches(); }

    private void Update()
    {
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (Input.GetKeyDown(S.EffectKey.Value))
        {
            _effectIndex = Step(_effectIndex, S.EffectLevels.Count, 0, shift);
            Announce();
        }
        if (Input.GetKeyDown(S.CombatKey.Value))
        {
            _combatIndex = Step(_combatIndex, S.CombatLevels.Count, S.CombatSlow.Count, shift);
            Announce();
        }
        if (Input.GetKeyDown(S.GameKey.Value))
        {
            _gameIndex = Step(_gameIndex, S.GameLevels.Count, 0, shift);
            Announce();
        }
        if (Pressed(S.EffectsInstantKey)) SetEffectsInstant(!S.EffectsInstant.Value);
        if (Pressed(S.CombatSkipKey)) SetCombatSkip(!S.CombatSkip.Value);
        if (Pressed(S.PauseKey)) KampfPause.Umschalten();
        if (Input.GetKeyDown(S.ResetKey.Value))
        {
            _effectIndex = 0;
            _combatIndex = 0;
            _gameIndex = 0;
            Announce();
        }
        if (Input.GetKeyDown(S.ReloadKey.Value))
        {
            S.Reload();
            _effectIndex = Mathf.Clamp(_effectIndex, 0, S.EffectLevels.Count - 1);
            _combatIndex = Limit(_combatIndex, S.CombatLevels, S.CombatSlow);
            _gameIndex = Mathf.Clamp(_gameIndex, 0, S.GameLevels.Count - 1);
            Plugin.Logger.LogInfo($"Konfiguration neu geladen. Effekte: {S.EffectLevelsRaw.Value} | Kampf: {S.CombatLevelsRaw.Value} | Sonstiges: {S.GameLevelsRaw.Value}");
            _panel.Destroy(); // wird mit neuen Stufen/Beschriftungen neu gebaut
            _nextPanelCheck = 0f;
            Announce();
        }

        UpdatePanel();
        SegenMarkierung.Tick(_inCombat);
        KampfHinweis.Tick();
    }

    private static bool Pressed(ConfigEntry<KeyCode> key) => key.Value != KeyCode.None && Input.GetKeyDown(key.Value);

    // LateUpdate läuft nach dem Update() des Spiels, damit unser Wert für das nächste Frame gilt.
    private void LateUpdate()
    {
        _inCombat = IsInCombat();
        KampfPhase.Tick();
        KampfPause.Tick();
        // Nach den Farbübergängen der Knöpfe und nach dem Spiel: die Markierung hat immer das letzte Wort.
        _panel.Mark(this);
        SetSpeed();
        Vorhang.Tick();
        if (KampfPause.Pausiert) KampfPause.ZeitAnhalten();
        else KampfPause.GrenzeSetzen();
    }

    private void SetSpeed()
    {
        // Angehalten: Grundtempo 0, damit das Überspringen so lange ruht und danach von selbst weitergeht.
        if (KampfSprung.Tick(KampfPause.Pausiert ? 0f : GetGameSpeed(), CombatFactor))
        {
            _weChangedTimeScale = true;
            return;
        }
        // Zwischen den Effekten wartet das Spiel noch auf Stufenaufstiege und neue Einheiten: so kurz wie möglich.
        float factor = OhneAblauf.Eilig ? 100f
            : KampfPause.VorKampf ? 1f // hier schaut sich der Spieler um
            : ActiveFactor;

        // Spiel ist pausiert (Pausemenü, Pause-Knopf): nie anfassen.
        if (Time.timeScale <= 0.0001f)
            return;

        float baseSpeed = GetGameSpeed();
        if (baseSpeed <= 0.0001f)
            return;

        if (Mathf.Approximately(factor, 1f))
        {
            // Mod steht auf 1x: einmal auf das Spieltempo zurücksetzen, danach nichts mehr verändern.
            if (_weChangedTimeScale)
            {
                Time.timeScale = baseSpeed;
                _weChangedTimeScale = false;
            }
            RestoreMaxDeltaTime();
            return;
        }

        float scale = Mathf.Min(baseSpeed * factor, 100f); // Unity erlaubt maximal 100
        Time.timeScale = scale;
        _weChangedTimeScale = true;

        // Unity verarbeitet pro Bild höchstens Time.maximumDeltaTime Spielzeit (Standard 1/3 s).
        // Bei 60 FPS wäre damit bei etwa 20x Schluss. Für höhere Stufen die Grenze passend anheben,
        // aber höchstens auf 1 s pro Bild, damit Einheiten nicht durch Wände "springen".
        if (_originalMaxDeltaTime < 0f) _originalMaxDeltaTime = Time.maximumDeltaTime;
        float needed = Time.unscaledDeltaTime * scale * 1.1f;
        float wanted = Mathf.Clamp(needed, _originalMaxDeltaTime, 1f);
        if (Mathf.Abs(Time.maximumDeltaTime - wanted) > 0.02f)
            Time.maximumDeltaTime = wanted;
    }

    private void OnDestroy() => KampfSprung.Beenden();

    private void RestoreMaxDeltaTime()
    {
        if (_originalMaxDeltaTime > 0f && !Mathf.Approximately(Time.maximumDeltaTime, _originalMaxDeltaTime))
            Time.maximumDeltaTime = _originalMaxDeltaTime;
    }

    private string _spracheStand;

    private void UpdatePanel()
    {
        if (!S.ShowButtons.Value)
        {
            if (_panel.IsBuilt) _panel.Destroy();
            return;
        }

        if (Spielsprache.Gewechselt(ref _spracheStand)) SpeedPanel.RebuildRequested = true; // Beschriftungen in der neuen Sprache
        if (SpeedPanel.RebuildRequested)
        {
            SpeedPanel.RebuildRequested = false;
            _panel.Destroy();
            _nextPanelCheck = 0f;
        }

        try
        {
            if (!_panel.IsAlive())
            {
                if (Time.realtimeSinceStartup < _nextPanelCheck) return;
                _nextPanelCheck = Time.realtimeSinceStartup + 1f;
                _panel.TryBuild(this);
                if (!_panel.IsBuilt) return;
            }
            _panel.Refresh(this);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Knöpfe konnten nicht angezeigt werden, neuer Versuch in 5 s: " + e.Message);
            _panel.Destroy();
            _nextPanelCheck = Time.realtimeSinceStartup + 5f;
        }
    }

    private float GetGameSpeed()
    {
        if (!_gameSpeedBroken)
        {
            try
            {
                return Core.Game.GetGameSpeed();
            }
            catch (Exception e)
            {
                _gameSpeedBroken = true;
                Plugin.Logger.LogWarning("Core.Game.GetGameSpeed() nicht verfügbar, nutze Tempo 1 als Basis. " + e.Message);
            }
        }
        return 1f;
    }

    private bool IsInCombat()
    {
        if (_combatCheckBroken)
            return false;
        try
        {
            var data = Core.Wave.Data;
            return data != null && data.CombatOn;
        }
        catch (Exception e)
        {
            _combatCheckBroken = true;
            Plugin.Logger.LogWarning("Kampferkennung (Core.Wave.Data.CombatOn) nicht verfügbar. " + e.Message);
            return false;
        }
    }

    internal static int Step(int index, int count, int slowCount, bool down)
    {
        if (count <= 0) return 0;
        index += down ? -1 : 1;
        if (index >= count) index = 0;          // nach der höchsten Stufe wieder zu Stufe 1
        if (index < -slowCount) index = slowCount > 0 ? -slowCount : count - 1; // langsamer geht es nicht
        return index;
    }

    private void Announce()
    {
        Plugin.Logger.LogInfo($"Tempo  Effekte: {Fmt(EffectFactor)}  |  Kampf: {Fmt(CombatFactor)}  |  Sonstiges: {Fmt(GameFactor)}");
    }

    private void AnnounceSwitches()
    {
        Plugin.Logger.LogInfo($"Effekte ohne Ablauf: {(S.EffectsInstant.Value ? "an" : "aus")}  |  Kampf überspringen: {(S.CombatSkip.Value ? "an" : "aus")}  |  Pause vor dem Kampf: {(S.PauseBefore.Value ? "an" : "aus")}  |  nach {KampfPause.Sekunden(0)} s: {(S.EarlyPause.Value ? "an" : "aus")}  |  nach {KampfPause.Sekunden(1)} s: {(S.AutoPause.Value ? "an" : "aus")}");
    }

    internal static string Fmt(float f) => f.ToString("0.##", CultureInfo.InvariantCulture) + "x";
}

/// <summary>Die drei Tempo-Reihen und die Schalter darunter.</summary>
internal enum SpeedRow { None, Effect, Combat, Game, CombatSlow, EffectsInstant, CombatSkip, Pause }

/// <summary>
/// Drei Knopfreihen (Effekttempo / Kampftempo / Sonstiges Spiel) direkt unter den Tempo-Knöpfen des Spiels.
/// Hängt als Kind am GameplayUI_ChangeSpeedView des Spiels, wird also mit dessen Anzeige
/// ein- und ausgeblendet und skaliert mit. Schrift und Schrift-Material werden von einem
/// Text des Spiels übernommen (die umrandete Pixelschrift, passend zur Sprache).
/// </summary>
internal class SpeedPanel
{
    // Helle, deckende Schrift auf einer dunklen Fläche, damit sie sich von jedem Spielfeld abhebt.
    // Die gewählte Stufe ist gelb und liegt auf einem eigenen Feld, der Titel der wirkenden Reihe ist gelb.
    internal static readonly Color PlateColor = new(0.055f, 0.075f, 0.086f, 0.78f);
    private static readonly Color MarkColor = new(0.13f, 0.42f, 0.36f, 1f);
    internal static readonly Color ActiveColor = new(1f, 0.84f, 0.32f, 1f);
    private static readonly Color InactiveColor = new(0.76f, 0.81f, 0.81f, 1f);
    private static readonly Color SlowColor = new(0.55f, 0.82f, 1f, 1f); // Stufen zum Verlangsamen, damit man sie nicht verwechselt
    private static readonly Color UnavailableColor = new(0.76f, 0.81f, 0.81f, 0.4f); // gerade ohne Wirkung
    private static readonly Color LabelActiveColor = ActiveColor;
    private static readonly Color LabelInactiveColor = InactiveColor;

    private sealed class SpeedButton
    {
        public TMP_Text Text;
        public Image Mark;
        public Button Button;
        public CanvasRenderer Renderer;
        public bool Active;
    }

    private GameObject _root;
    private Core.GameplayUI_ChangeSpeedView _view;
    private readonly List<SpeedButton> _effectButtons = new();
    private readonly List<SpeedButton> _combatButtons = new();
    private readonly List<SpeedButton> _gameButtons = new();
    private TMP_Text _effectLabel;
    private TMP_Text _combatLabel;
    private TMP_Text _gameLabel;
    // Reihe zum Verlangsamen. Der Titel fehlt, wenn sie ausgeschaltet ist oder es keine Stufe über 1 gibt.
    private readonly List<SpeedButton> _combatSlowButtons = new();
    private TMP_Text _combatSlowLabel;
    private readonly List<SpeedButton> _instantButtons = new();
    private readonly List<SpeedButton> _skipButtons = new();
    private TMP_Text _instantLabel;
    private TMP_Text _skipLabel;
    private readonly List<SpeedButton> _pauseButtons = new(); // jetzt/weiter, vor Beginn, nach 1 s, nach 2 s
    private TMP_Text _pauseLabel;

    /// <summary>Text des Spiels, dessen Schrift die Mod übernimmt.</summary>
    internal static TMP_Text Reference { get; private set; }

    /// <summary>Oberfläche des Spiels, in der die Knopfreihen liegen.</summary>
    internal static Canvas Leinwand { get; private set; }

    // Schrift selbst merken: Den Text, von dem sie stammt, kann das Spiel inzwischen gelöscht haben. Ohne Schrift
    // nimmt TextMeshPro die leere Standardschrift des Spiels ("EmptySans") und der Text bliebe unsichtbar.
    private static TMP_FontAsset _schriftart;
    private static Material _schriftmaterial;

    /// <summary>Setzt bei einem später gebauten Text die Schrift der Knopfreihen.</summary>
    internal static void SchriftSetzen(TMP_Text text)
    {
        if (_schriftart == null) return;
        text.font = _schriftart;
        if (_schriftmaterial != null) text.fontSharedMaterial = _schriftmaterial;
    }

    private GameObject _tip;
    private TMP_Text _tipText;
    private SpeedRow _tipRow;

    private float _nextLayout;
    private float _builtButtonHeight;
    private int _platePadding;
    private bool _loggedWaiting;

    // Plausible Höhe eines Tempo-Knopfs des Spiels (Einheiten der Oberfläche).
    private const float MinButtonHeight = 16f;
    private const float MaxButtonHeight = 160f;

    public bool IsBuilt => _root != null;

    public bool IsAlive()
    {
        if (_root == null) return false;
        try
        {
            // Unity-Objekte können vom Spiel zerstört werden (Szenenwechsel). Dann neu bauen.
            if (_root.WasCollected || _view == null || _view.WasCollected || _root.transform == null || _view.transform == null)
            {
                Forget();
                return false;
            }
            return true;
        }
        catch
        {
            Forget();
            return false;
        }
    }

    public void Destroy()
    {
        try { if (_root != null && !_root.WasCollected) UnityEngine.Object.Destroy(_root); } catch { }
        Forget();
    }

    private void Forget()
    {
        _root = null;
        _view = null;
        _effectButtons.Clear();
        _combatButtons.Clear();
        _gameButtons.Clear();
        _combatSlowButtons.Clear();
        _instantButtons.Clear();
        _skipButtons.Clear();
        _pauseButtons.Clear();
        _effectLabel = _combatLabel = _gameLabel = _combatSlowLabel = _instantLabel = _skipLabel = _pauseLabel = null;
        _tip = null;
        _tipText = null;
        _tipRow = SpeedRow.None;
    }

    public void TryBuild(SpeedController ctrl)
    {
        var view = UnityEngine.Object.FindFirstObjectByType<Core.GameplayUI_ChangeSpeedView>(FindObjectsInactive.Include);
        if (view == null) return;

        // Erst bauen, wenn die Tempo-Knöpfe des Spiels wirklich sichtbar sind. Beim Laden eines
        // Durchlaufs sind sie kurz alle inaktiv; der Umriss des ganzen Bereichs wäre dann viel zu groß.
        if (!TryGetControlBounds(view, out var bounds, out float measuredHeight))
        {
            if (!_loggedWaiting)
            {
                _loggedWaiting = true;
                Plugin.Logger.LogInfo("Tempo-Knöpfe des Spiels noch nicht sichtbar, warte mit dem Einbau.");
            }
            return;
        }
        _loggedWaiting = false;

        var reference = FindReferenceText(view);
        Reference = reference;
        var leinwand = view.GetComponentInParent<Canvas>(true);
        Leinwand = leinwand == null ? null : leinwand.rootCanvas;
        if (reference != null && reference.font != null)
        {
            _schriftart = reference.font;
            _schriftmaterial = reference.fontSharedMaterial;
        }
        float buttonHeight = Mathf.Clamp(measuredHeight, MinButtonHeight, MaxButtonHeight);
        if (buttonHeight != measuredHeight)
            Plugin.Logger.LogWarning($"Ungewöhnliche Knopfhöhe {measuredHeight:0.#} gemessen, nutze {buttonHeight:0.#}.");
        // Die Oberfläche des Spiels skaliert schon mit der Auflösung; dazu kommt die eigene Schriftstufe (Zeile SCHRIFT, A- / A+).
        float fontSize = Mathf.Max(8f, buttonHeight * 0.62f) * Mathf.Clamp(Plugin.Settings.ButtonScale.Value, 0.3f, 4f) * Schrift.Nutzer;

        var root = new GameObject("NineKingsSpeedMod_Buttons");
        root.layer = view.gameObject.layer;
        var rt = root.AddComponent<RectTransform>();
        rt.SetParent(view.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(1f, 1f);
        rt.localScale = Vector3.one;
        rt.SetAsLastSibling();

        // Nicht vom Layout des Spiels verschieben lassen.
        root.AddComponent<LayoutElement>().ignoreLayout = true;

        var vlg = root.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperRight;
        vlg.spacing = fontSize * 0.15f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;
        _platePadding = Mathf.RoundToInt(fontSize * 0.25f);
        vlg.padding = new RectOffset(_platePadding * 2, _platePadding, _platePadding, _platePadding);

        // Dunkle Fläche hinter allen Reihen. Klicks auf das Spielfeld dahinter gehen weiter durch.
        var plate = root.AddComponent<Image>();
        plate.color = PlateColor;
        plate.raycastTarget = false;

        var fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _root = root;
        _view = view;
        _builtButtonHeight = buttonHeight;

        _effectLabel = BuildRow(root, Title(Plugin.Settings.EffectLabel.Value, "Effekttempo", "Effect speed", "FELDER", "TILES"), Steps(Plugin.Settings.EffectLevels), _effectButtons,
            i => ctrl.SetEffectIndex(i), reference, fontSize);
        _combatLabel = BuildRow(root, Title(Plugin.Settings.CombatLabel.Value, "Kampftempo", "Battle speed", "KAMPF", "BATTLE"), Steps(Plugin.Settings.CombatLevels), _combatButtons,
            i => ctrl.SetCombatIndex(i), reference, fontSize);
        _combatSlowLabel = BuildSlowRow(ctrl, root, reference, fontSize);
        _gameLabel = BuildRow(root, Title(Plugin.Settings.GameLabel.Value, "Sonstiges Spiel", "Everything else", "Spieltempo", "Game speed", "Rest of game"), Steps(Plugin.Settings.GameLevels), _gameButtons,
            i => ctrl.SetGameIndex(i), reference, fontSize);
        bool de = Spielsprache.Deutsch;
        string[] switchTexts = de ? new[] { "aus", "an" } : new[] { "off", "on" };
        // Beide Schalter teilen sich eine Zeile, damit die Leiste möglichst wenig vom Spielfeld verdeckt.
        var pair = NewRow(root, "Schalter", fontSize * 0.8f);
        _instantLabel = BuildRow(pair, de ? "Effekte ohne Ablauf" : "Instant effects", switchTexts, _instantButtons,
            i => ctrl.SetEffectsInstant(i == 1), reference, fontSize);
        _skipLabel = BuildRow(pair, de ? "Kampf überspringen" : "Skip battle", switchTexts, _skipButtons,
            i => ctrl.SetCombatSkip(i == 1), reference, fontSize);
        _pauseLabel = BuildRow(root, de ? "Kampf pausieren" : "Pause battle",
            new[] { PauseText(), de ? "vor Beginn" : "before start", PauseText(0), PauseText(1) }, _pauseButtons,
            i =>
            {
                if (i == 0) KampfPause.Umschalten();
                else if (i == 1) ctrl.SetPauseBefore(!Plugin.Settings.PauseBefore.Value);
                else if (i == 2) ctrl.SetEarlyPause(!Plugin.Settings.EarlyPause.Value);
                else ctrl.SetAutoPause(!Plugin.Settings.AutoPause.Value);
            }, reference, fontSize);
        if (Plugin.Settings.FontButtons.Value) BuildFontRow(root, reference, fontSize);

        if (Plugin.Settings.Tooltips.Value) BuildTip(root, reference, fontSize);

        _nextLayout = 0f;
        Position(bounds);

        Plugin.Logger.LogInfo($"Knöpfe eingebaut (Schrift: {(reference != null && reference.font != null ? reference.font.name : "Standard")}, Größe {fontSize:0.#}).");
    }

    /// <summary>
    /// Hebt die gewählten Stufen und den Titel der wirkenden Reihe hervor. Prüft jedes Bild den wirklichen Zustand
    /// statt nur Änderungen, damit die Markierung nicht verloren gehen kann.
    /// </summary>
    public void Mark(SpeedController ctrl)
    {
        if (!IsAlive()) return;
        try
        {
            MarkRow(_effectButtons, ctrl.EffectIndex);
            MarkRow(_combatButtons, ctrl.CombatIndex);
            MarkRow(_gameButtons, ctrl.GameIndex);
            MarkRow(_combatSlowButtons, -ctrl.CombatIndex - 1, SlowColor);
            MarkRow(_instantButtons, Plugin.Settings.EffectsInstant.Value ? 1 : 0);
            MarkRow(_skipButtons, Plugin.Settings.CombatSkip.Value ? 1 : 0);
            MarkPause();
            SetColor(_instantLabel, OhneAblauf.Laeuft ? LabelActiveColor : LabelInactiveColor);
            SetColor(_skipLabel, KampfSprung.Aktiv ? LabelActiveColor : LabelInactiveColor);
            var row = ctrl.ActiveRow;
            SetColor(_effectLabel, row == SpeedRow.Effect ? LabelActiveColor : LabelInactiveColor);
            MarkTitles(_combatLabel, _combatSlowLabel, row == SpeedRow.Combat, ctrl.CombatIndex < 0);
            SetColor(_gameLabel, row == SpeedRow.Game ? LabelActiveColor : LabelInactiveColor);
            UpdateTip();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Markierung konnte nicht gesetzt werden: " + e.Message);
            Destroy();
        }
    }

    /// <summary>Vier unabhängige Knöpfe: der erste hält an oder lässt weiterlaufen, die anderen schalten die selbsttätigen Pausen.</summary>
    private void MarkPause()
    {
        bool angehalten = KampfPause.Pausiert || KampfPause.VorKampf;
        MarkButton(_pauseButtons[0], angehalten, KampfPause.Moeglich ? InactiveColor : UnavailableColor);
        MarkButton(_pauseButtons[1], Plugin.Settings.PauseBefore.Value, InactiveColor);
        MarkButton(_pauseButtons[2], Plugin.Settings.EarlyPause.Value, InactiveColor);
        MarkButton(_pauseButtons[3], Plugin.Settings.AutoPause.Value, InactiveColor);
        string text = PauseText();
        if (_pauseButtons[0].Text.text != text) _pauseButtons[0].Text.text = text;
        SetColor(_pauseLabel, angehalten ? LabelActiveColor : LabelInactiveColor);
    }

    /// <summary>Reihe zum Verlangsamen des Kampfs, null wenn sie ausgeschaltet ist.</summary>
    private TMP_Text BuildSlowRow(SpeedController ctrl, GameObject root, TMP_Text reference, float fontSize)
    {
        var slow = Plugin.Settings.CombatSlow;
        if (slow.Count == 0) return null;
        // Ein eigener Titel aus der Konfiguration bleibt erhalten.
        string title = _combatLabel.text;
        string text = title == "Kampftempo" ? "Kampf langsamer" : title == "Battle speed" ? "Slow battle" : title + (Spielsprache.Deutsch ? " langsamer" : " (slow)");
        string minus = Minus();
        // Etwas kleinere Zahlen: Mit den Minuszeichen würde diese Reihe sonst die ganze Leiste verbreitern.
        // Ein Klick auf die gewählte Stufe stellt wieder das normale Tempo ein.
        return BuildRow(root, text, slow.ConvertAll(v => minus + SpeedController.Fmt(v)).ToArray(), _combatSlowButtons,
            i => ctrl.SetCombatIndex(ctrl.CombatIndex == -i - 1 ? 0 : -i - 1), reference, fontSize, 0.85f);
    }

    /// <summary>Der Halbgeviertstrich ist breiter und besser zu erkennen als der Bindestrich, fehlt aber evtl. in der Schrift.</summary>
    private static string Minus()
    {
        try { return _schriftart != null && _schriftart.HasCharacter('\u2013', false, true) ? "\u2013" : "-"; }
        catch { return "-"; }
    }

    private static string PauseText(int i) => (Spielsprache.Deutsch ? "nach " : "after ") + KampfPause.Sekunden(i) + " s";

    private static string PauseText()
    {
        bool de = Spielsprache.Deutsch;
        return KampfPause.Pausiert || KampfPause.VorKampf ? (de ? "weiter" : "resume") : (de ? "jetzt" : "now");
    }

    private static void MarkRow(List<SpeedButton> buttons, int selected) => MarkRow(buttons, selected, InactiveColor);

    private static void MarkRow(List<SpeedButton> buttons, int selected, Color inactive)
    {
        for (int i = 0; i < buttons.Count; i++) MarkButton(buttons[i], i == selected, inactive);
    }

    /// <summary>Von einer Reihe und ihrem Gegenstück zum Verlangsamen leuchtet der Titel, in dem die gewählte Stufe liegt.</summary>
    private static void MarkTitles(TMP_Text fast, TMP_Text slow, bool active, bool slowed)
    {
        SetColor(fast, active && (!slowed || slow == null) ? LabelActiveColor : LabelInactiveColor);
        if (slow != null) SetColor(slow, active && slowed ? LabelActiveColor : LabelInactiveColor);
    }

    private static void MarkButton(SpeedButton b, bool active, Color inactive)
    {
        // Der gewählte Knopf nimmt nicht am Farbübergang teil. Sonst würde Unity ihn abdunkeln, solange
        // er gedrückt oder die Oberfläche des Spiels gesperrt ist (Farbe "Disabled": grau, halb durchsichtig).
        if (b.Active != active)
        {
            b.Active = active;
            b.Button.transition = active ? Selectable.Transition.None : Selectable.Transition.ColorTint;
        }
        SetColor(b.Text, active ? ActiveColor : inactive);
        if (b.Mark.enabled != active) b.Mark.enabled = active;
        if (active && b.Renderer.GetColor() != Color.white) b.Renderer.SetColor(Color.white);
    }

    private static void SetColor(TMP_Text text, Color color)
    {
        if (text.color != color) text.color = color;
    }

    public void Refresh(SpeedController ctrl)
    {
        // Das Spiel animiert/verschiebt seine Knöpfe gelegentlich: Position ab und zu nachführen.
        if (Time.realtimeSinceStartup >= _nextLayout)
        {
            _nextLayout = Time.realtimeSinceStartup + 0.5f;
            if (!TryGetControlBounds(_view, out var bounds, out float h)) return; // Spielknöpfe gerade ausgeblendet: Position behalten
            float clamped = Mathf.Clamp(h, MinButtonHeight, MaxButtonHeight);
            if (Mathf.Abs(clamped - _builtButtonHeight) > _builtButtonHeight * 0.2f)
            {
                // Knopfgröße hat sich deutlich geändert (z. B. Auflösung): mit passender Schrift neu bauen.
                Plugin.Logger.LogInfo($"Knopfhöhe geändert ({_builtButtonHeight:0.#} -> {clamped:0.#}), baue die Tempo-Knöpfe neu.");
                Destroy();
                return;
            }
            Position(bounds);
        }
    }

    private void Position(Rect bounds)
    {
        var rt = _root.GetComponent<RectTransform>();
        float gap = bounds.height * 0.25f;
        rt.localPosition = new Vector3(
            bounds.xMax + _platePadding + Plugin.Settings.OffsetX.Value, // die Zahlen enden bündig mit den Knöpfen des Spiels
            bounds.yMin - gap + Plugin.Settings.OffsetY.Value,
            0f);
        FitScreen(rt);
    }

    /// <summary>
    /// Verkleinert die Leiste auf schmalen Bildschirmen (3:2, 4:3, 5:4), damit sie nicht über das Spielfeld ragt.
    /// Die Oberfläche des Spiels richtet sich nur nach der Bildhöhe, auf schmalen Bildschirmen rückt die Leiste
    /// deshalb näher an die Mitte.
    /// </summary>
    private void FitScreen(RectTransform rt)
    {
        var canvas = _root.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var area = canvas.rootCanvas.GetComponent<RectTransform>();
        float width = rt.rect.width, height = rt.rect.height, unit = rt.parent.lossyScale.x / area.lossyScale.x;
        if (width < 1f || height < 1f || !(unit > 0f)) return; // Layout noch nicht berechnet
        // Lage in Anteilen der Bildhöhe, gemessen von der Bildmitte bzw. vom oberen Rand.
        float h = area.rect.height;
        var corner = area.InverseTransformPoint(rt.position);
        float scale = PanelScale((corner.x - area.rect.center.x) / h, (area.rect.yMax - corner.y) / h,
            width * unit / h, height * unit / h, area.rect.width / h, Schrift.Nutzer * Mathf.Clamp(Plugin.Settings.ButtonScale.Value, 0.3f, 4f));
        if (Mathf.Abs(rt.localScale.x - scale) > 0.005f) rt.localScale = new Vector3(scale, scale, 1f);
    }

    /// <summary>Alle Längen in Bildhöhen. right: rechter Rand ab Bildmitte, top: oberer Rand ab Bildoberkante, own: eigene Schriftstufe.</summary>
    internal static float PanelScale(float right, float top, float width, float height, float screenWidth, float own)
    {
        // Rechte obere Kante des Spielfelds: von der oberen Spitze (0,12 unter dem Bildrand) schräg nach rechts unten.
        const float tip = 0.12f, slope = 0.528f;
        float scale = (tip + slope * right - top) / ((height + slope * width) / own);
        // Kleiner als 0,7 wäre nicht mehr lesbar. Eine selbst gewählte Schriftgröße bleibt im Verhältnis erhalten.
        scale = scale > 0.97f ? 1f : Mathf.Max(scale, 0.7f);
        // Auch mit sehr großer eigener Schrift nie mehr als die halbe Bildbreite.
        return Mathf.Min(scale, 0.5f * screenWidth / width);
    }

    private static void Deselect()
    {
        // Den Knopf nicht als "ausgewählt" im EventSystem stehen lassen: Leertaste oder Enter würden ihn
        // sonst später erneut auslösen und die Stufe ungefragt zurückstellen.
        var es = EventSystem.current;
        if (es != null) es.SetSelectedGameObject(null);
    }

    /// <summary>Titel einer Reihe. Titel früherer Fassungen stehen evtl. noch in der Konfiguration und zählen als Standard.</summary>
    private static string Title(string configured, string german, string english, params string[] oldDefaults)
    {
        if (Array.IndexOf(oldDefaults, configured?.Trim()) >= 0) configured = null;
        return Spielsprache.Beschriftung(configured, german, english);
    }

    // ---------- Erklärung beim Darüberfahren ----------

    private static string TipFor(SpeedRow row)
    {
        bool de = Spielsprache.Deutsch;
        return row switch
        {
            SpeedRow.Effect => de
                ? "Wie schnell Effekte angewendet werden. Wirkt vom ersten Effekt an, bis die Truppen aufgestellt sind."
                : "How fast effects are applied. Used from the first effect until the troops are in position.",
            SpeedRow.Combat => de
                ? "Wie schnell der Kampf abläuft. Wirkt nur während des Kampfes."
                : "How fast the battle runs. Only used during a battle.",
            SpeedRow.Game => de
                ? "Wie schnell das übrige Spiel läuft. Wirkt nur, wenn gerade keine Effekte angewendet werden und kein Kampf stattfindet."
                : "How fast everything else runs, e.g. placing cards. Only used while no effects are being applied and no battle is taking place.",
            SpeedRow.CombatSlow => de
                ? $"Verlangsamt den Kampf: {Minus()}2x heißt halb so schnell. Ein Klick auf die gewählte Stufe stellt wieder normales Tempo ein. Ein übersprungener Kampf wird nicht verlangsamt."
                : $"Slows the battle down: {Minus()}2x means half speed. Click the selected step again to return to normal speed. Skipped battles are not slowed down.",
            SpeedRow.EffectsInstant => de
                ? "An: Effekte werden sofort angewendet, ohne sie nacheinander zu zeigen. An ihrer Wirkung ändert sich nichts."
                : "On: all effects are applied at once instead of being shown one by one. The result is the same.",
            SpeedRow.CombatSkip => de
                ? "An: Der Kampf wird ganz normal berechnet, aber nicht gezeigt. Danach steht oben kurz, ob du gewonnen hast."
                : "On: the battle is fully calculated but not shown. A short message at the top then tells you whether you won.",
            SpeedRow.Pause => de
                ? $"\"jetzt\" hält den laufenden Kampf an, \"weiter\" setzt ihn fort. Mit \"vor Beginn\" wartet das Spiel nach der letzten Karte, bis du auf \"weiter\" klickst. Mit \"{PauseText(0)}\" und \"{PauseText(1)}\" hält jeder Kampf von selbst an, auch wenn er übersprungen wird. Alles lässt sich kombinieren."
                : $"\"now\" pauses the current battle, \"resume\" continues it. With \"before start\" the game waits after your last card until you click \"resume\". With \"{PauseText(0)}\" and \"{PauseText(1)}\" every battle pauses automatically, even if it is skipped. You can combine them.",
            _ => "",
        };
    }

    /// <summary>Kleines Textfeld unter den Reihen, zunächst ausgeblendet.</summary>
    private void BuildTip(GameObject root, TMP_Text reference, float fontSize)
    {
        int frame = Mathf.Max(1, Mathf.RoundToInt(fontSize * 0.06f));
        int pad = Mathf.RoundToInt(fontSize * 0.4f);

        var tip = CreateBox(root, "Erklaerung", new Color(0.44f, 0.76f, 0.65f, 1f), frame);
        var rt = tip.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(0f, -fontSize * 0.3f);
        tip.AddComponent<LayoutElement>().ignoreLayout = true;
        var fitter = tip.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var inner = CreateBox(tip, "Flaeche", new Color(0.055f, 0.075f, 0.086f, 1f), pad);
        var text = CreateText(inner, "Text", "", reference, fontSize * 0.7f, raycast: false);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = Color.white;
        text.gameObject.AddComponent<LayoutElement>().preferredWidth = fontSize * 13f;

        // Eigene Zeichenebene, damit nichts vom Spiel über der Erklärung liegt.
        var parentCanvas = root.GetComponentInParent<Canvas>();
        var canvas = tip.AddComponent<Canvas>();
        if (parentCanvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingLayerID = parentCanvas.sortingLayerID;
            canvas.sortingOrder = parentCanvas.sortingOrder + 1;
            canvas.additionalShaderChannels = parentCanvas.additionalShaderChannels | AdditionalCanvasShaderChannels.TexCoord1
                | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        }

        tip.SetActive(false);
        _tip = tip;
        _tipText = text;
        _tipRow = SpeedRow.None;
    }

    internal static GameObject CreateBox(GameObject parent, string name, Color color, int padding)
    {
        var go = new GameObject(name);
        go.layer = parent.layer;
        go.AddComponent<RectTransform>().SetParent(parent.transform, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var layout = go.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return go;
    }

    /// <summary>Zeigt die Erklärung, solange der Mauszeiger auf dem Titel einer Reihe steht.</summary>
    private void UpdateTip()
    {
        if (_tip == null) return;
        var row = !_root.activeInHierarchy ? SpeedRow.None
            : Hovered(_effectLabel) ? SpeedRow.Effect
            : Hovered(_combatLabel) ? SpeedRow.Combat
            : Hovered(_gameLabel) ? SpeedRow.Game
            : Hovered(_combatSlowLabel) ? SpeedRow.CombatSlow
            : Hovered(_instantLabel) ? SpeedRow.EffectsInstant
            : Hovered(_skipLabel) ? SpeedRow.CombatSkip
            : Hovered(_pauseLabel) ? SpeedRow.Pause
            : SpeedRow.None;
        if (row == _tipRow) return;
        _tipRow = row;
        if (row != SpeedRow.None) _tipText.text = TipFor(row);
        _tip.SetActive(row != SpeedRow.None);
    }

    private static bool Hovered(TMP_Text label)
    {
        if (label == null) return false;
        var canvas = label.canvas;
        if (canvas == null) return false;
        canvas = canvas.rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var mouse = Input.mousePosition;
        return RectTransformUtility.RectangleContainsScreenPoint(label.rectTransform, new Vector2(mouse.x, mouse.y), cam);
    }

    private static string[] Steps(List<float> levels) => levels.ConvertAll(SpeedController.Fmt).ToArray();

    private static GameObject NewRow(GameObject parent, string name, float spacing)
    {
        var row = new GameObject("Row_" + name);
        row.layer = parent.layer;
        row.AddComponent<RectTransform>().SetParent(parent.transform, false);
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.spacing = spacing;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        return row;
    }

    private static TMP_Text BuildRow(GameObject parent, string label, string[] steps, List<SpeedButton> buttons,
        Action<int> onClick, TMP_Text reference, float fontSize, float stepScale = 1f)
    {
        var row = NewRow(parent, label, fontSize * 0.25f * stepScale);
        var labelText = CreateText(row, "Label", label, reference, fontSize * 0.8f, raycast: false);
        labelText.margin = new Vector4(0f, 0f, fontSize * 0.3f, 0f);

        fontSize *= stepScale; // der Titel behält seine Größe
        for (int i = 0; i < steps.Length; i++)
        {
            int index = i;
            // Feld hinter der Zahl, nur bei der gewählten Stufe sichtbar. Der Name beginnt mit "Row_",
            // damit FindReferenceText die eigenen Texte weiterhin auslässt.
            var cell = CreateBox(row, "Row_Stufe_" + i, MarkColor, 0);
            var mark = cell.GetComponent<Image>();
            mark.enabled = false;
            var text = CreateText(cell, "Speed_" + i, steps[i], reference, fontSize, raycast: true);
            text.color = InactiveColor;
            // Etwas Luft um die Zahl, damit man gut trifft.
            text.margin = new Vector4(fontSize * 0.12f, 0f, fontSize * 0.12f, 0f);

            var btn = text.gameObject.AddComponent<Button>();
            btn.targetGraphic = text;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.m_NormalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.m_HighlightedColor = Color.white;
            colors.m_PressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.m_SelectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.colorMultiplier = 1.25f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None; // kein "hängenbleibender" Auswahlzustand
            btn.navigation = nav;
            btn.onClick.AddListener((UnityAction)new Action(() =>
            {
                onClick(index);
                Deselect();
            }));

            buttons.Add(new SpeedButton { Text = text, Mark = mark, Button = btn, Renderer = text.canvasRenderer });
        }

        return labelText;
    }

    /// <summary>Wird gesetzt, wenn die Schriftgröße geändert wurde: die Knöpfe werden dann neu gebaut.</summary>
    public static bool RebuildRequested;

    /// <summary>Zeile "SCHRIFT  A-  100 %  A+" zum Ändern der Schriftgröße.</summary>
    private static void BuildFontRow(GameObject parent, TMP_Text reference, float fontSize)
    {
        var row = new GameObject("Row_Schrift");
        row.layer = parent.layer;
        var rowRt = row.AddComponent<RectTransform>();
        rowRt.SetParent(parent.transform, false);
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.spacing = fontSize * 0.25f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var label = CreateText(row, "Label", (Spielsprache.Deutsch ? "SCHRIFT" : "TEXT SIZE"), reference, fontSize * 0.8f, raycast: false);
        label.color = LabelInactiveColor;
        label.margin = new Vector4(0f, 0f, fontSize * 0.3f, 0f);
        foreach (var (txt, dir) in new[] { ("A-", -1), (Schrift.Prozent, 0), ("A+", 1) })
        {
            var t = CreateText(row, "Schrift_" + dir, txt, reference, dir == 0 ? fontSize * 0.8f : fontSize, raycast: dir != 0);
            t.color = dir == 0 ? LabelInactiveColor : InactiveColor;
            t.margin = new Vector4(fontSize * 0.12f, 0f, fontSize * 0.12f, 0f);
            if (dir == 0) continue;
            var btn = t.gameObject.AddComponent<Button>();
            btn.targetGraphic = t;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.m_NormalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.m_HighlightedColor = Color.white;
            colors.m_PressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.m_SelectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.colorMultiplier = 1.6f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            int d = dir;
            btn.onClick.AddListener((UnityAction)new Action(() =>
            {
                if (Schrift.Aendern(d))
                {
                    Plugin.Logger.LogInfo("Schriftgröße Tempo-Knöpfe: " + Schrift.Prozent);
                    RebuildRequested = true;
                }
            }));
        }
    }

    internal static TMP_Text CreateText(GameObject parent, string name, string content, TMP_Text reference, float fontSize, bool raycast)
    {
        var go = new GameObject(name);
        go.layer = parent.layer;
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent.transform, false);

        var t = go.AddComponent<TextMeshProUGUI>();
        if (reference != null && reference.font != null)
        {
            t.font = reference.font;
            t.fontSharedMaterial = reference.fontSharedMaterial;
            if (!reference.font.name.Contains("Outline", StringComparison.OrdinalIgnoreCase))
            {
                // Keine umrandete Variante gefunden: dunkle Kontur ergänzen wie beim "JAHR"-Text.
                t.outlineWidth = 0.2f;
                t.outlineColor = new Color32(20, 30, 35, 255);
            }
        }
        t.fontSize = fontSize;
        t.enableAutoSizing = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = raycast;
        t.text = content;
        return t;
    }

    /// <summary>Sucht im HUD des Spiels einen Text, dessen Schrift wir übernehmen.</summary>
    private static TMP_Text FindReferenceText(Core.GameplayUI_ChangeSpeedView view)
    {
        TMP_Text best = null;
        int bestScore = int.MinValue;

        // Ganzes HUD durchsuchen (auch wenn es gerade ausgeblendet ist).
        Transform searchRoot = view.transform.root;

        foreach (var t in searchRoot.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t == null || t.font == null || (t.font.name ?? "").StartsWith("Empty", StringComparison.OrdinalIgnoreCase)) continue;
            if (t.transform.IsChildOf(view.transform) && t.transform.parent != null && t.transform.parent.name.StartsWith("Row_")) continue;
            int score = 0;
            string fontName = t.font.name ?? "";
            if (fontName.Contains("Outline", StringComparison.OrdinalIgnoreCase)) score += 4;
            if (t.gameObject.activeInHierarchy) score += 2;
            var c = t.color;
            if (c.r > 0.8f && c.g > 0.8f && c.b > 0.8f) score += 1; // weißer Text wie "JAHR 23"
            if (score > bestScore) { bestScore = score; best = t; }
        }

        if (best == null)
        {
            // Rückfall: irgendeinen Text des Spiels mit der Pixelschrift suchen.
            foreach (var t in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            {
                if (t == null || t.font == null) continue;
                int score = (t.font.name ?? "").Contains("Outline", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                if (score > bestScore) { bestScore = score; best = t; }
            }
        }
        if (best == null)
            Plugin.Logger.LogWarning("Keine Spielschrift gefunden, nutze die Standardschrift.");
        return best;
    }

    /// <summary>Umriss der Tempo-Knöpfe des Spiels (Auto, Pause, Normal, Schnell, Superschnell) im lokalen Raum des View.</summary>
    /// <returns>false, wenn keiner der Knöpfe gerade sichtbar ist.</returns>
    private static bool TryGetControlBounds(Core.GameplayUI_ChangeSpeedView view, out Rect bounds, out float buttonHeight)
    {
        var buttons = new Component[] { view.m_AutoShootControl, view.m_PauseGameControl, view.m_NormalControl, view.m_FastControl, view.m_SuperFastControl };
        float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
        buttonHeight = 0f;
        var corners = new Il2CppStructArray<Vector3>(4);
        var viewTf = view.transform;

        foreach (var b in buttons)
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            var brt = b.GetComponent<RectTransform>();
            if (brt == null) continue;
            brt.GetWorldCorners(corners);
            float bMin = float.MaxValue, bMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var p = viewTf.InverseTransformPoint(corners[i]);
                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                bMin = Mathf.Min(bMin, p.y); bMax = Mathf.Max(bMax, p.y);
            }
            buttonHeight = Mathf.Max(buttonHeight, bMax - bMin);
        }

        if (xMin == float.MaxValue || buttonHeight < 1f)
        {
            bounds = default;
            return false;
        }
        bounds = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        return true;
    }
}
