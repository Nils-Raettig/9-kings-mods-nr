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
    public const string Version = "1.6.0";

    internal static ManualLogSource Logger;
    internal static SpeedSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new SpeedSettings(Config);
        SpeedController.Instance = AddComponent<SpeedController>();
        SegenMarkierung.Binden(Config);
        SegenMarkierung.Patchen(Guid);
        EffektPhase.Patchen(Guid);
        Log.LogInfo($"{Name} {Version} geladen. Felder: {Settings.EffectKey.Value}, Kampf: {Settings.CombatKey.Value}");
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
    public ConfigEntry<KeyCode> CombatKey;
    public ConfigEntry<string> CombatLevelsRaw;
    public ConfigEntry<string> CombatLabel;
    public ConfigEntry<KeyCode> ResetKey;
    public ConfigEntry<KeyCode> ReloadKey;
    public ConfigEntry<bool> ShowButtons;
    public ConfigEntry<float> ButtonScale;
    public ConfigEntry<float> OffsetX;
    public ConfigEntry<float> OffsetY;
    public ConfigEntry<bool> FontButtons;

    public List<float> EffectLevels = new();
    public List<float> CombatLevels = new();

    public SpeedSettings(ConfigFile config)
    {
        _config = config;

        EffectKey = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Taste", KeyCode.F6,
            "Schaltet das Felder-Tempo eine Stufe hoch. Es wirkt nur, während vor dem Kampfstart Effekte auf die Felder angewendet werden. Mit gedrückter Umschalttaste (Shift) eine Stufe runter.");
        EffectLevelsRaw = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Stufen", DefaultLevels,
            "Beschleunigungsstufen, durch Komma getrennt. Die erste Stufe ist der Startwert (1 = normales Tempo). Dezimalzahlen mit Punkt, z.B. 1.5. Erlaubt: 0.1 bis 100.");
        EffectLabel = config.Bind("1 - Felder (Effekte und Verbesserungen)", "Beschriftung", "FELDER",
            "Text vor der Knopfreihe im Spiel. Der Standardtext folgt automatisch der Spielsprache, ein eigener Text gilt immer.");

        CombatKey = config.Bind("2 - Kampf", "Taste", KeyCode.F7,
            "Schaltet das Kampftempo eine Stufe hoch. Mit gedrückter Umschalttaste (Shift) eine Stufe runter.");
        CombatLevelsRaw = config.Bind("2 - Kampf", "Stufen", DefaultLevels,
            "Beschleunigungsstufen für den Kampf, durch Komma getrennt. Die erste Stufe ist der Startwert.");
        CombatLabel = config.Bind("2 - Kampf", "Beschriftung", "KAMPF",
            "Text vor der Knopfreihe im Spiel. Der Standardtext folgt automatisch der Spielsprache, ein eigener Text gilt immer.");

        ResetKey = config.Bind("3 - Allgemein", "ZuruecksetzenTaste", KeyCode.F8,
            "Setzt beide Reihen auf ihre erste Stufe zurück.");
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

        FontButtons = config.Bind("4 - Darstellung", "SchriftSchalterAnzeigen", true,
            "true = unter den Knopfreihen steht eine Zeile SCHRIFT mit A- und A+, mit der sich die Schriftgröße der Knöpfe im Spiel ändern lässt.");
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
        EffectLevels = Parse(EffectLevelsRaw.Value, "FELDER");
        CombatLevels = Parse(CombatLevelsRaw.Value, "KAMPF");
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
/// und multipliziert es mit der aktiven Stufe: im Kampf mit der Kampfstufe, beim Anwenden der Effekte
/// vor dem Kampf mit der Felder-Stufe. In der übrigen Zeit gilt das normale Spieltempo.
/// Baut außerdem die Knopfreihen unter die Tempo-Anzeige des Spiels.
/// </summary>
public class SpeedController : MonoBehaviour
{
    public SpeedController(IntPtr ptr) : base(ptr) { }

    internal static SpeedController Instance;

    private int _effectIndex;
    private int _combatIndex;
    private bool _weChangedTimeScale;
    private float _originalMaxDeltaTime = -1f;
    private bool _gameSpeedBroken;
    private bool _combatCheckBroken;
    private bool _inCombat;

    private readonly SpeedPanel _panel = new();
    private float _nextPanelCheck;

    private static SpeedSettings S => Plugin.Settings;

    internal float EffectFactor => S.EffectLevels[Mathf.Clamp(_effectIndex, 0, S.EffectLevels.Count - 1)];
    internal float CombatFactor => S.CombatLevels[Mathf.Clamp(_combatIndex, 0, S.CombatLevels.Count - 1)];
    internal int EffectIndex => _effectIndex;
    internal int CombatIndex => _combatIndex;
    internal bool InCombat => _inCombat;
    /// <summary>Felder-Stufe, falls sie gerade wirkt, sonst 1.</summary>
    internal float ActiveEffectFactor => EffektPhase.Aktiv ? EffectFactor : 1f;

    internal void SetEffectIndex(int i) { _effectIndex = Mathf.Clamp(i, 0, S.EffectLevels.Count - 1); Announce(); }
    internal void SetCombatIndex(int i) { _combatIndex = Mathf.Clamp(i, 0, S.CombatLevels.Count - 1); Announce(); }

    private void Update()
    {
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (Input.GetKeyDown(S.EffectKey.Value))
        {
            _effectIndex = Step(_effectIndex, S.EffectLevels.Count, shift);
            Announce();
        }
        if (Input.GetKeyDown(S.CombatKey.Value))
        {
            _combatIndex = Step(_combatIndex, S.CombatLevels.Count, shift);
            Announce();
        }
        if (Input.GetKeyDown(S.ResetKey.Value))
        {
            _effectIndex = 0;
            _combatIndex = 0;
            Announce();
        }
        if (Input.GetKeyDown(S.ReloadKey.Value))
        {
            S.Reload();
            _effectIndex = Mathf.Clamp(_effectIndex, 0, S.EffectLevels.Count - 1);
            _combatIndex = Mathf.Clamp(_combatIndex, 0, S.CombatLevels.Count - 1);
            Plugin.Logger.LogInfo($"Konfiguration neu geladen. Felder: {S.EffectLevelsRaw.Value} | Kampf: {S.CombatLevelsRaw.Value}");
            _panel.Destroy(); // wird mit neuen Stufen/Beschriftungen neu gebaut
            _nextPanelCheck = 0f;
            Announce();
        }

        UpdatePanel();
        SegenMarkierung.Tick(_inCombat);
    }

    // LateUpdate läuft nach dem Update() des Spiels, damit unser Wert für das nächste Frame gilt.
    private void LateUpdate()
    {
        _inCombat = IsInCombat();
        EffektPhase.Tick(_inCombat);
        // Nach den Farbübergängen der Knöpfe und nach dem Spiel: die Markierung hat immer das letzte Wort.
        _panel.Mark(this);
        float factor = _inCombat ? CombatFactor : ActiveEffectFactor;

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
            Plugin.Logger.LogWarning("Kampferkennung (Core.Wave.Data.CombatOn) nicht verfügbar. Es wird nur die Felder-Stufe benutzt. " + e.Message);
            return false;
        }
    }

    private static int Step(int index, int count, bool down)
    {
        if (count <= 0) return 0;
        index += down ? -1 : 1;
        if (index >= count) index = 0;          // nach der höchsten Stufe wieder zu Stufe 1
        if (index < 0) index = count - 1;
        return index;
    }

    private void Announce()
    {
        Plugin.Logger.LogInfo($"Tempo  Felder: {Fmt(EffectFactor)}  |  Kampf: {Fmt(CombatFactor)}");
    }

    internal static string Fmt(float f) => f.ToString("0.##", CultureInfo.InvariantCulture) + "x";
}

/// <summary>
/// Zwei Knopfreihen (Felder / Kampf) direkt unter den Tempo-Knöpfen des Spiels.
/// Hängt als Kind am GameplayUI_ChangeSpeedView des Spiels, wird also mit dessen Anzeige
/// ein- und ausgeblendet und skaliert mit. Schrift und Schrift-Material werden von einem
/// Text des Spiels übernommen (die umrandete Pixelschrift, passend zur Sprache).
/// </summary>
internal class SpeedPanel
{
    // Farben wie die Tempo-Pfeile des Spiels: aktiv weiß, inaktiv gedimmt.
    private static readonly Color ActiveColor = new(1f, 1f, 1f, 1f);
    private static readonly Color InactiveColor = new(0.62f, 0.66f, 0.66f, 0.55f);
    private static readonly Color LabelActiveColor = new(1f, 1f, 1f, 0.95f);
    private static readonly Color LabelInactiveColor = new(0.62f, 0.66f, 0.66f, 0.55f);

    private sealed class SpeedButton
    {
        public TMP_Text Text;
        public Button Button;
        public CanvasRenderer Renderer;
        public bool Active;
    }

    private GameObject _root;
    private Core.GameplayUI_ChangeSpeedView _view;
    private readonly List<SpeedButton> _effectButtons = new();
    private readonly List<SpeedButton> _combatButtons = new();
    private TMP_Text _effectLabel;
    private TMP_Text _combatLabel;

    private float _nextLayout;
    private float _builtButtonHeight;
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
        _effectLabel = _combatLabel = null;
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

        var fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _root = root;
        _view = view;
        _builtButtonHeight = buttonHeight;

        _effectLabel = BuildRow(root, Spielsprache.Beschriftung(Plugin.Settings.EffectLabel.Value, "FELDER", "TILES"), Plugin.Settings.EffectLevels, _effectButtons,
            i => ctrl.SetEffectIndex(i), reference, fontSize);
        _combatLabel = BuildRow(root, Spielsprache.Beschriftung(Plugin.Settings.CombatLabel.Value, "KAMPF", "BATTLE"), Plugin.Settings.CombatLevels, _combatButtons,
            i => ctrl.SetCombatIndex(i), reference, fontSize);
        if (Plugin.Settings.FontButtons.Value) BuildFontRow(root, reference, fontSize);

        _nextLayout = 0f;
        Position(bounds);

        Plugin.Logger.LogInfo($"Knöpfe eingebaut (Schrift: {(reference != null && reference.font != null ? reference.font.name : "Standard")}, Größe {fontSize:0.#}).");
    }

    /// <summary>
    /// Färbt die gewählten Stufen weiß und alle anderen gedimmt. Prüft jedes Bild den wirklichen Zustand
    /// statt nur Änderungen, damit die Markierung nicht verloren gehen kann.
    /// </summary>
    public void Mark(SpeedController ctrl)
    {
        if (!IsAlive()) return;
        try
        {
            MarkRow(_effectButtons, ctrl.EffectIndex);
            MarkRow(_combatButtons, ctrl.CombatIndex);
            SetColor(_effectLabel, EffektPhase.Aktiv ? LabelActiveColor : LabelInactiveColor);
            SetColor(_combatLabel, ctrl.InCombat ? LabelActiveColor : LabelInactiveColor);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Markierung konnte nicht gesetzt werden: " + e.Message);
            Destroy();
        }
    }

    private static void MarkRow(List<SpeedButton> buttons, int selected)
    {
        // Der gewählte Knopf nimmt nicht am Farbübergang teil. Sonst würde Unity ihn abdunkeln, solange
        // er gedrückt oder die Oberfläche des Spiels gesperrt ist (Farbe "Disabled": grau, halb durchsichtig).
        for (int i = 0; i < buttons.Count; i++)
        {
            var b = buttons[i];
            bool active = i == selected;
            if (b.Active != active)
            {
                b.Active = active;
                b.Button.transition = active ? Selectable.Transition.None : Selectable.Transition.ColorTint;
            }
            SetColor(b.Text, active ? ActiveColor : InactiveColor);
            if (active && b.Renderer.GetColor() != Color.white) b.Renderer.SetColor(Color.white);
        }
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
            bounds.xMax + Plugin.Settings.OffsetX.Value,
            bounds.yMin - gap + Plugin.Settings.OffsetY.Value,
            0f);
    }

    private static void Deselect()
    {
        // Den Knopf nicht als "ausgewählt" im EventSystem stehen lassen: Leertaste oder Enter würden ihn
        // sonst später erneut auslösen und die Stufe ungefragt zurückstellen.
        var es = EventSystem.current;
        if (es != null) es.SetSelectedGameObject(null);
    }

    private static TMP_Text BuildRow(GameObject parent, string label, List<float> levels, List<SpeedButton> buttons,
        Action<int> onClick, TMP_Text reference, float fontSize)
    {
        var row = new GameObject("Row_" + label);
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

        var labelText = CreateText(row, "Label", label, reference, fontSize * 0.8f, raycast: false);
        labelText.margin = new Vector4(0f, 0f, fontSize * 0.3f, 0f);

        for (int i = 0; i < levels.Count; i++)
        {
            int index = i;
            var text = CreateText(row, "Speed_" + i, SpeedController.Fmt(levels[i]), reference, fontSize, raycast: true);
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

            buttons.Add(new SpeedButton { Text = text, Button = btn, Renderer = text.canvasRenderer });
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

        var label = CreateText(row, "Label", (Spielsprache.Deutsch ? "SCHRIFT" : "TEXT"), reference, fontSize * 0.8f, raycast: false);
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

    private static TMP_Text CreateText(GameObject parent, string name, string content, TMP_Text reference, float fontSize, bool raycast)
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
            if (t == null || t.font == null) continue;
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
