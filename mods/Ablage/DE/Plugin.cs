using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Core;
using Il2CppInterop.Runtime;
using PerksUserInterface;
using PerkSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.UIElements;
using TMPro;

namespace NineKingsAblage;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.ablage";
    public const string Name = "9 Kings Faehigkeiten-Ablage";
    public const string Version = "1.15.0";

    internal static ManualLogSource Logger;
    internal static AblageSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new AblageSettings(Config);
        AddComponent<PerkAblage>();
        AudioHook.Install();
        Log.LogInfo($"{Name} {Version} geladen. Ein/Aus: {Settings.ToggleKey.Value}");
    }
}

/// <summary>Einstellungen aus BepInEx\config\nils.ninekings.ablage.cfg</summary>
internal class AblageSettings
{
    private readonly ConfigFile _config;

    public ConfigEntry<KeyCode> ToggleKey;
    public ConfigEntry<bool> Enabled;
    public ConfigEntry<KeyCode> NotKey;
    public ConfigEntry<KeyCode> MaybeKey;
    public ConfigEntry<KeyCode> BackKey;
    public ConfigEntry<float> Scale;
    public ConfigEntry<float> DescScale;
    public ConfigEntry<int> IconSize;
    public ConfigEntry<int> FieldWidth, FieldHeight;
    public ConfigEntry<int> NameSize;
    public ConfigEntry<bool> ShowNames;
    public ConfigEntry<bool> GameFont;
    public ConfigEntry<string> RemoveSound;
    public ConfigEntry<float> NotX, NotY, MaybeX, MaybeY;

    public AblageSettings(ConfigFile config)
    {
        _config = config;
        config.SaveOnConfigSet = false; // Position wird erst beim Loslassen gespeichert

        ToggleKey = config.Bind("1 - Tasten", "Taste", KeyCode.F5,
            "Schaltet die Ablagefelder ein oder aus. Ausgeschaltet stehen alle Fähigkeiten wieder in der normalen Reihe. Shift+Taste schreibt den Aufbau des Fähigkeiten-Bildschirms ins Log (für die Fehlersuche).");
        Enabled = config.Bind("2 - Anzeige", "FelderAn", true,
            "Stand des Schalters für die Ablagefelder (Taste F5). Wird beim Umschalten im Spiel automatisch gespeichert.");
        NotKey = config.Bind("1 - Tasten", "NotTaste", KeyCode.N,
            "Maus über eine Fähigkeit halten und diese Taste drücken: Fähigkeit kommt ins Feld 'Not'.");
        MaybeKey = config.Bind("1 - Tasten", "MaybeTaste", KeyCode.M,
            "Maus über eine Fähigkeit halten und diese Taste drücken: Fähigkeit kommt ins Feld 'Maybe'.");
        BackKey = config.Bind("1 - Tasten", "ZurueckTaste", KeyCode.Backspace,
            "Maus über eine Fähigkeit in einem Feld halten und diese Taste drücken: Fähigkeit kommt zurück in die normale Reihe.");

        Scale = config.Bind("2 - Anzeige", "Groesse", 1f,
            "Größenfaktor für die Felder (z.B. 0.8 oder 1.3).");
        IconSize = config.Bind("2 - Anzeige", "SymbolGroesse", 104,
            "Größe eines Fähigkeiten-Symbols in den Feldern (Pixel bei 1080p).");
        FieldWidth = config.Bind("2 - Anzeige", "FeldBreite", 280,
            "Breite eines Feldes (Pixel bei 1080p). Es passen so viele Fähigkeiten nebeneinander, wie Platz ist.");
        FieldHeight = config.Bind("2 - Anzeige", "FeldHoehe", 760,
            "Höhe eines Feldes (Pixel bei 1080p). Passen nicht alle Fähigkeiten hinein, lässt sich das Feld mit dem Mausrad blättern.");
        NameSize = config.Bind("2 - Anzeige", "NamenSchrift", 14,
            "Schriftgröße der Namen unter den Symbolen (bei 1080p).");
        ShowNames = config.Bind("2 - Anzeige", "NamenAnzeigen", true,
            "true = unter jedem Symbol steht der Name der Fähigkeit.");

        GameFont = config.Bind("2 - Anzeige", "SpielSchrift", true,
            "true = die Felder nutzen die Schriftarten des Spiels. false = einfache Standardschrift.");
        Schrift.Binden(config, "2 - Anzeige");
        DescScale = config.Bind("2 - Anzeige", "SpielErklaerungGroesse", 0.85f,
            "Größe des Erklärtextes des Spiels unten in der Mitte (zur gewählten Fähigkeit), als Anteil der Originalgröße. " +
            "Der Text bekommt außerdem Zeilenumbrüche, damit er nicht unter den Ablagefeldern verschwindet. 1 = Originalgröße.");

        RemoveSound = config.Bind("4 - Ton", "TonZurueck", "",
            "Name des Tons, der beim Zurücklegen einer Fähigkeit in die Reihe gespielt wird. Wird automatisch gelernt, sobald du einmal eine Fähigkeit aus dem Raster nimmst. Leer lassen = neu lernen.");

        NotX = config.Bind("3 - Position", "NotX", 0.68f, "Linke Kante des Feldes 'Not' (0 = linker Bildschirmrand, 1 = rechter). Wird beim Verschieben mit der Maus gespeichert.");
        NotY = config.Bind("3 - Position", "NotY", 0.14f, "Obere Kante des Feldes 'Not' (0 = oben, 1 = unten).");
        MaybeX = config.Bind("3 - Position", "MaybeX", 0.008f, "Linke Kante des Feldes 'Maybe'.");
        MaybeY = config.Bind("3 - Position", "MaybeY", 0.14f, "Obere Kante des Feldes 'Maybe'.");
        config.Save();
    }

    public void Save() => _config.Save();
}

/// <summary>In welchem Feld eine Fähigkeit liegt.</summary>
internal enum Bin
{
    None = 0,
    Not = 1,
    Maybe = 2
}

/// <summary>
/// Speichert, welche Fähigkeit bei welchem König in welcher Ansicht in welchem Feld liegt.
/// Datei: BepInEx\config\nils.ninekings.ablage.txt, eine Zeile pro Fähigkeit:
/// Feld [Tab] König [Tab] Ansicht [Tab] Fähigkeit
/// </summary>
internal class AblageStore
{
    private readonly string _path;
    private readonly Dictionary<string, Bin> _map = new();

    public AblageStore(string path)
    {
        _path = path;
        Load();
    }

    private static string Key(string king, string view, string perk) => king + "\t" + view + "\t" + perk;

    public Bin Get(string king, string view, string perk)
        => _map.TryGetValue(Key(king, view, perk), out var b) ? b : Bin.None;

    public void Set(string king, string view, string perk, Bin bin)
    {
        var key = Key(king, view, perk);
        if (bin == Bin.None) _map.Remove(key);
        else _map[key] = bin;
        Save();
    }

    /// <summary>In welcher Ansicht liegt diese Fähigkeit bei diesem König (null = nirgends)?</summary>
    public string FindView(string king, string perk)
    {
        var pre = king + "\t";
        var suf = "\t" + perk;
        foreach (var kv in _map)
            if (kv.Key.StartsWith(pre, StringComparison.Ordinal) && kv.Key.EndsWith(suf, StringComparison.Ordinal))
                return kv.Key.Substring(pre.Length, kv.Key.Length - pre.Length - suf.Length);
        return null;
    }

    /// <summary>Alle abgelegten Fähigkeiten eines Königs in einer Ansicht.</summary>
    public List<KeyValuePair<string, Bin>> Entries(string king, string view)
    {
        var prefix = king + "\t" + view + "\t";
        var list = new List<KeyValuePair<string, Bin>>();
        foreach (var kv in _map)
            if (kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                list.Add(new KeyValuePair<string, Bin>(kv.Key.Substring(prefix.Length), kv.Value));
        return list;
    }

    /// <summary>Alle abgelegten Fähigkeiten eines Königs, alle Ansichten.</summary>
    public List<AblagePlatz> AllEntries(string king)
    {
        var prefix = king + "\t";
        var list = new List<AblagePlatz>();
        foreach (var kv in _map)
        {
            if (!kv.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var p = kv.Key.Split('\t');
            if (p.Length == 3) list.Add(new AblagePlatz(kv.Value, p[1], p[2]));
        }
        return list;
    }

    /// <summary>Ersetzt die ganze Ablage eines Königs.</summary>
    public void ReplaceKing(string king, IEnumerable<AblagePlatz> entries)
    {
        var neu = entries.ToList();
        foreach (var a in AllEntries(king)) _map.Remove(Key(king, a.Ansicht, a.Id));
        foreach (var a in neu) _map[Key(king, a.Ansicht, a.Id)] = a.Bin;
        Save();
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadAllLines(_path, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                var p = line.Split('\t');
                if (p.Length < 4) continue;
                if (!Enum.TryParse(p[0], true, out Bin bin) || bin == Bin.None) continue;
                _map[Key(p[1], p[2], p[3])] = bin;
            }
            Plugin.Logger.LogInfo($"Ablage geladen: {_map.Count} Einträge.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Ablage-Datei konnte nicht gelesen werden: " + e.Message);
        }
    }

    private void Save()
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("# 9 Kings Faehigkeiten-Ablage: Feld <Tab> Koenig <Tab> Ansicht <Tab> Faehigkeit");
            foreach (var kv in _map.OrderBy(k => k.Key, StringComparer.Ordinal))
                sb.AppendLine(kv.Value + "\t" + kv.Key);
            File.WriteAllText(_path, sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Ablage-Datei konnte nicht gespeichert werden: " + e.Message);
        }
    }
}

public class PerkAblage : MonoBehaviour
{
    // Bewusst schlank: Il2CppInterop meldet diese Klasse beim Spiel an und verträgt dabei
    // keine Methoden mit generischen Il2Cpp-Typen. Die Logik steckt in AblageLogic.
    public PerkAblage(IntPtr ptr) : base(ptr) { }

    private AblageLogic _logic;
    private bool _updateErrorLogged;
    private bool _guiErrorLogged;

    private void Awake()
    {
        _logic = new AblageLogic();
        Plugin.Logger.LogInfo("Faehigkeiten-Ablage aktiv.");
    }

    private void Update()
    {
        try { _logic?.Update(); }
        catch (Exception e)
        {
            if (!_updateErrorLogged) { _updateErrorLogged = true; Plugin.Logger.LogError("Fehler in Update: " + e); }
        }
    }

    private void OnGUI()
    {
        try { _logic?.OnGUI(); }
        catch (Exception e)
        {
            if (!_guiErrorLogged) { _guiErrorLogged = true; Plugin.Logger.LogError("Fehler in OnGUI: " + e); }
        }
    }
}

/// <summary>
/// Beobachtet, welche Töne das Spiel abspielt. Damit lernt die Mod den Ton, den das Spiel beim
/// Herausnehmen einer Fähigkeit aus dem Raster spielt, und kann ihn selbst verwenden.
/// </summary>
internal static class AudioHook
{
    internal static bool Learning;      // gerade wird eine Fähigkeit aus dem Raster genommen
    internal static float LearnUntil;
    internal static AudioClip Ignore1, Ignore2;
    internal static AudioClip Learned;
    internal static bool Playing;       // eigener Ton, nicht mitlernen
    private static int _lastFrame = -1;
    private static IntPtr _lastClip;

    public static void Install()
    {
        try
        {
            var h = new Harmony(Plugin.Guid);
            var m1 = AccessTools.Method(typeof(Audio), nameof(Audio.Play), new[] { typeof(AudioPlayOperation) });
            if (m1 != null) h.Patch(m1, prefix: new HarmonyMethod(typeof(AudioHook), nameof(PrefixStatic)));
            var m2 = AccessTools.Method(typeof(AudioPlayOperation), nameof(AudioPlayOperation.Play));
            if (m2 != null) h.Patch(m2, prefix: new HarmonyMethod(typeof(AudioHook), nameof(PrefixInstance)));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Ton-Beobachtung nicht moeglich: " + e.Message); }
    }

    public static void PrefixStatic(AudioPlayOperation pop) => Seen(pop);
    public static void PrefixInstance(AudioPlayOperation __instance) => Seen(__instance);

    private static void Seen(AudioPlayOperation pop)
    {
        try
        {
            if (Playing || !Learning || pop == null) return;
            if (Time.realtimeSinceStartup > LearnUntil) { Learning = false; return; }
            var clip = pop.Clip;
            if (clip == null) return;
            if (Time.frameCount == _lastFrame && clip.Pointer == _lastClip) return;
            _lastFrame = Time.frameCount; _lastClip = clip.Pointer;
            string n = clip.name;
            Plugin.Logger.LogInfo("Ton beim Herausnehmen aus dem Raster: " + n);
            if ((Ignore1 != null && clip.Pointer == Ignore1.Pointer) || (Ignore2 != null && clip.Pointer == Ignore2.Pointer)) return;
            if (Learned != null) return;
            Learned = clip;
            Plugin.Settings.RemoveSound.Value = n;
            Plugin.Settings.Save();
            Plugin.Logger.LogInfo("Ton fuer 'zurueck in die Reihe' gelernt: " + n);
        }
        catch { }
    }

    public static void Play(AudioClip clip)
    {
        if (clip == null) return;
        Playing = true;
        try { Audio.UI(clip).Play(); }
        catch (Exception e) { Plugin.Logger.LogWarning("Ton nicht abspielbar: " + e.Message); }
        finally { Playing = false; }
    }

    /// <summary>Gelernten Ton nach einem Neustart über seinen Namen wiederfinden.</summary>
    public static AudioClip FindByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        try
        {
            var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<AudioClip>());
            foreach (var o in all)
                if (o != null && o.name == name) return o.Cast<AudioClip>();
        }
        catch { }
        return null;
    }
}

/// <summary>Was in einem Feld gezeichnet wird.</summary>
internal class FieldItem
{
    public string PerkId;
    public Perk Perk;
    public Bin Bin;
    public string Label;
    public string Desc;
    public string Title;
    public Color TitleColor = Color.white;
    public Color DescColor = Color.white;
    public bool Hidden;
    public IconInfo Icon;
    public Rect Rect; // in GUI-Koordinaten, wird beim Layout gesetzt
}

/// <summary>
/// Fertig ausgelesenes Symbol einer Fähigkeit. Textur und Ausschnitt werden einmal gelesen und
/// dauerhaft festgehalten, damit beim Zeichnen keine neuen Spiel-Objekte angefasst werden
/// (das hat in 1.1.0 zum Absturz geführt).
/// </summary>
internal class IconInfo
{
    public Texture2D Tex;
    public Rect Uv;
    public float Aspect = 1f;
}

/// <summary>
/// Die eigentliche Logik (normale C#-Klasse, wird nicht beim Spiel angemeldet).
///
/// Aufbau des Fähigkeiten-Bildschirms im Spiel (PerksUserInterface):
///   PerksUI                 Bildschirm, selectedKing, m_Categories / m_CategoryIndex (Ansicht)
///   PerksUI.handPerks       die Reihe unten (PerksUIHandPerks, Liste _handPerks von HandPerk)
///   PerksUI.slotsManager    das Raster mit den eingesetzten Fähigkeiten
/// Abgelegte Fähigkeiten werden mit PerksUIHandPerks.RemovePerk aus der Reihe genommen,
/// genau so, als wären sie eingesetzt worden. Zurück kommen sie mit PerksUI.RefreshHand.
/// </summary>
internal partial class AblageLogic
{
    private const float FindSeconds = 0.5f;
    private const float TickSeconds = 0.05f;
    private const float DragThreshold = 6f;

    private static AblageSettings S => Plugin.Settings;

    private readonly AblageStore _store;
    private bool _broken;
    private int _errorCount;
    private float _nextFind, _nextTick;

    private PerksUI _ui;
    private string _king = "";
    private string _view = "";
    private bool _screenOpen;

    private readonly Dictionary<string, Perk> _perkCache = new();
    private readonly Dictionary<string, IconInfo> _iconCache = new();
    private readonly Dictionary<string, DescInfo> _descCache = new();
    private string _spracheStand;
    private class DescInfo { public string Desc, Title; public Color TitleColor = Color.white, DescColor = Color.white; }
    // Bildlauf in Pixeln (stufenlos): Ziel (per Mausrad) und aktuelle, weich nachgeführte Position
    private readonly Dictionary<Bin, float> _scrollTarget = new() { [Bin.Not] = 0f, [Bin.Maybe] = 0f };
    private readonly Dictionary<Bin, float> _scrollPos = new() { [Bin.Not] = 0f, [Bin.Maybe] = 0f };
    private readonly Dictionary<Bin, float> _scrollMax = new() { [Bin.Not] = 0f, [Bin.Maybe] = 0f };
    private readonly Dictionary<Bin, float> _contentH = new() { [Bin.Not] = 0f, [Bin.Maybe] = 0f };
    // sichtbarer Inhaltsbereich eines Feldes (unter der Kopfzeile, innerhalb des Rahmens); hier wird abgeschnitten
    private readonly Dictionary<Bin, Rect> _viewRect = new() { [Bin.Not] = default, [Bin.Maybe] = default };
    private readonly List<HandPerk> _rowButtons = new();
    private readonly List<FieldItem> _notItems = new();
    private readonly List<FieldItem> _maybeItems = new();

    // Maus
    private FieldItem _pressItem;     // gedrückt in einem Feld
    private HandPerk _pressBtn;       // gedrückt auf eine Fähigkeit in der Reihe
    private Perk _pressSlotPerk;      // gedrückt auf eine eingesetzte Fähigkeit im Raster
    private string _pressSlotId;
    private readonly List<PerkSlot> _slots = new();
    private readonly Dictionary<IntPtr, Perk> _slotPerks = new(); // Stand beim letzten Tick
    private AudioClip _placeClip, _blinkClip;
    private bool _removeLookedUp;
    private Vector2 _pressPos;
    private bool _dragging;
    private Bin _movingPanel = Bin.None;
    private Vector2 _moveOffset;

    private Rect _notRect, _maybeRect;

    // Klick-Sperre, damit Klicks auf die Felder nicht beim Spiel darunter ankommen
    private GameObject _blockerRoot;
    private RectTransform _notBlocker, _maybeBlocker;

    private Texture2D _white;
    private Font _titleFont, _bodyFont;
    private bool _fontsTried;
    private GUIStyle _titleStyle, _nameStyle, _hintStyle, _tipStyle, _descStyle, _btnStyle;

    public AblageLogic()
    {
        _store = new AblageStore(Path.Combine(Paths.ConfigPath, "nils.ninekings.ablage.txt"));
    }

    // ------------------------------------------------------------------ Update

    public void Update()
    {
        if (_broken) return;
        float now = Time.realtimeSinceStartup;
        if (now < _nextTick) return;
        _nextTick = now + TickSeconds;
        if (Spielsprache.Gewechselt(ref _spracheStand)) _descCache.Clear(); // Beschreibungen in der neuen Sprache lesen

        try
        {
            if (now >= _nextFind || (_ui == null && _screenOpen))
            {
                _nextFind = now + FindSeconds;
                _ui = FindUi();
            }

            bool open = S.Enabled.Value && _ui != null && _ui.gameObject.activeInHierarchy;
            if (open && _stdAktion != StdAktion.Keine) StdAusfuehren();
            if (open) Tick();
            else { _notItems.Clear(); _maybeItems.Clear(); _rowButtons.Clear(); }
            try { if (open) { FitDescription(); RefillDescription(); } else RestoreDescription(); }
            catch (Exception de)
            {
                if (!_descErrorLogged) { _descErrorLogged = true; Plugin.Logger.LogWarning("Erklärtext des Spiels nicht anpassbar: " + de.Message); }
            }

            if (open != _screenOpen)
            {
                _screenOpen = open;
                if (open) Plugin.Logger.LogInfo($"Faehigkeiten-Auswahl erkannt (Koenig: {_king}, Ansicht: {_view}).");
                else ResetMouse();
            }
            SetBlockers(open);
            _errorCount = 0;
        }
        catch (Exception e)
        {
            _errorCount++;
            if (_errorCount == 1)
                Plugin.Logger.LogWarning("Fähigkeiten konnten nicht gelesen werden: " + e);
            if (_errorCount >= 40)
            {
                _broken = true;
                SetBlockers(false);
                Plugin.Logger.LogError("Fähigkeiten lassen sich dauerhaft nicht lesen, die Ablage wird abgeschaltet. Vermutlich hat ein Spielupdate den Code geändert. Bitte Shift+" + S.ToggleKey.Value + " drücken und das Log schicken.");
            }
        }
    }

    // ------------------------------------------------------------------ Erklärtext des Spiels (unten in der Mitte)

    private TMP_Text _descText;
    private float _descOrigSize = -1f;
    private bool _descErrorLogged;

    /// <summary>
    /// Der Erklärtext des Spiels zur gewählten Fähigkeit wird etwas kleiner gesetzt und bekommt Zeilenumbrüche,
    /// damit er nicht unter den Ablagefeldern verschwindet. Die Textfläche ist immer so breit wie der freie Platz
    /// zwischen den Feldern. Sie hängt bewusst nicht vom gerade angezeigten Text ab: Bei leerem Text (freier Platz
    /// im Raster, Kategoriewechsel) würde sie sonst auf fast null schrumpfen, und das Spiel würde die nächste
    /// Beschreibung in diese schmale Spalte setzen. Gemessen wird am umgebenden Rahmen, der seine Größe behält.
    /// </summary>
    private void FitDescription()
    {
        var texts = _ui.GetComponent<PerksUITexts>();
        if (texts == null) return;
        TMP_Text t = texts.perkDescription;
        var frame = texts.perkInformationHolder;
        if (t == null || frame == null) return;
        if (_descText == null || _descText.Pointer != t.Pointer) { RestoreDescription(); _descText = t; _descOrigSize = t.fontSize; }

        float want = Mathf.Max(8f, _descOrigSize * Mathf.Clamp(S.DescScale.Value, 0.4f, 1.5f));
        if (Mathf.Abs(t.fontSize - want) > 0.05f) t.fontSize = want;
        if (t.enableAutoSizing) t.enableAutoSizing = false;
        if (t.textWrappingMode != TextWrappingModes.Normal) t.textWrappingMode = TextWrappingModes.Normal;

        // Rahmen auf dem Bildschirm messen (Pixel pro Canvas-Einheit, Mitte); der Text steht darin mittig
        var rect = frame.rect;
        if (rect.width <= 1f) return;
        Camera cam = null;
        var canvas = t.canvas != null ? t.canvas.rootCanvas : null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
        var p0 = RectTransformUtility.WorldToScreenPoint(cam, frame.TransformPoint(new Vector3(rect.xMin, rect.center.y, 0f)));
        var p1 = RectTransformUtility.WorldToScreenPoint(cam, frame.TransformPoint(new Vector3(rect.xMax, rect.center.y, 0f)));
        float pxPerUnit = Mathf.Abs(p1.x - p0.x) / rect.width;
        if (pxPerUnit <= 0.0001f) return;
        float cx = (p0.x + p1.x) / 2f; // Bildschirm-x, gleich wie GUI-x

        // Freier Platz zwischen den Feldern links und rechts der Textmitte
        float left = 0f, right = Screen.width;
        foreach (var r in new[] { _notRect, _maybeRect })
        {
            if (r.width <= 0f) continue;
            if (r.center.x < cx) left = Mathf.Max(left, r.xMax);
            else right = Mathf.Min(right, r.xMin);
        }
        float margin = 16f * UiScale;
        float half = Mathf.Min(cx - left, right - cx) - margin;
        float w = Mathf.Min(Mathf.Max(220f * UiScale, 2f * half) / pxPerUnit, rect.width);

        var fitter = t.GetComponent<ContentSizeFitter>();
        if (fitter != null && fitter.horizontalFit != ContentSizeFitter.FitMode.Unconstrained) fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        var rt = t.rectTransform;
        if (Mathf.Abs(rt.rect.width - w) > 0.5f) rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
    }

    private Vector2 _mouse = new(-1f, -1f); // letzte Mausposition (GUI-Koordinaten)
    private string _lastRefill;
    private float _nextRefill;

    /// <summary>
    /// Sicherheitsnetz: Das Spiel setzt die Beschreibung nur in dem Moment, in dem eine Fähigkeit neu ausgewählt wird.
    /// Ist eine Fähigkeit ausgewählt (oder, ohne Auswahl, unter der Maus) und die Beschreibung trotzdem leer,
    /// wird sie über die eigene Funktion des Spiels nachgetragen.
    /// </summary>
    private void RefillDescription()
    {
        float now = Time.realtimeSinceStartup;
        if (now < _nextRefill || _dragging) return;
        var texts = _ui.GetComponent<PerksUITexts>();
        if (texts == null || texts.perkDescription == null || !string.IsNullOrWhiteSpace(texts.perkDescription.text)) return;
        if (_ui.hoverPerk != null && _ui.hoverPerk.IsVisible) return; // Fähigkeit hängt gerade an der Maus

        Perk p = null;
        bool decided = false;
        var es = EventSystem.current;
        var sel = es != null ? es.currentSelectedGameObject : null;
        if (sel != null)
        {
            var hp = sel.GetComponent<HandPerk>();
            var slot = hp == null ? sel.GetComponent<PerkSlot>() : null;
            if (hp != null) { p = hp.perk; decided = true; }
            else if (slot != null) { p = slot.perk; decided = true; } // leerer Platz: Beschreibung ist zu Recht leer
        }
        if (!decided && PanelAt(_mouse) == Bin.None)
        {
            var hp = RowButtonAt(_mouse);
            if (hp != null) p = hp.perk;
            else { var slot = SlotAt(_mouse); if (slot != null) p = slot.perk; }
        }
        if (p == null || string.IsNullOrWhiteSpace(p.localizedDescription)) return;

        _nextRefill = now + 0.5f;
        texts.SetPerkInformation(p);
        var id = PerkId(p);
        if (_lastRefill != id) Plugin.Logger.LogInfo($"Leere Beschreibung nachgetragen: {id} (ausgewählt: {decided})");
        _lastRefill = id;
    }

    private void RestoreDescription()
    {
        if (_descText == null) return;
        try
        {
            if (_descOrigSize > 0f) _descText.fontSize = _descOrigSize;
            var fitter = _descText.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        catch { }
        _descText = null;
        _descOrigSize = -1f;
    }

    private static PerksUI FindUi()
    {
        var arr = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<PerksUI>(), FindObjectsSortMode.None);
        if (arr == null) return null;
        foreach (var o in arr)
        {
            if (o == null) continue;
            var ui = o.Cast<PerksUI>();
            if (ui.gameObject.activeInHierarchy) return ui;
        }
        return null;
    }

    private void TryLoadFonts()
    {
        if (_fontsTried) return;
        _fontsTried = true;
        try
        {
            var texts = _ui.GetComponent<PerksUITexts>();
            if (texts == null) return;
            try { _titleFont = texts.screenTitle?.font?.sourceFontFile; } catch { }
            try { _bodyFont = texts.perkDescription?.font?.sourceFontFile; } catch { }
            if (_bodyFont == null) _bodyFont = _titleFont;
            if (_titleFont == null) _titleFont = _bodyFont;
            Plugin.Logger.LogInfo("Schrift der Felder: " + (_titleFont != null ? _titleFont.name : "Standard") + " / " + (_bodyFont != null ? _bodyFont.name : "Standard"));
            _titleStyle = null; // Stile mit der neuen Schrift neu anlegen
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Spielschrift nicht gefunden: " + e.Message); }
    }

    private void Tick()
    {
        if (S.GameFont.Value) TryLoadFonts();
        _king = ReadKing();
        _view = ReadView();

        var hand = _ui.handPerks;
        if (hand == null) return;

        // 1. Abgelegte Fähigkeiten aus der Reihe nehmen
        Perk empty = null;
        try { empty = hand._emptyPerk; } catch { }
        var toRemove = new List<Perk>();
        var inHand = new HashSet<string>();
        _rowButtons.Clear();
        var list = hand._handPerks;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var hp = list[i];
                if (hp == null) continue;
                var p = hp.perk;
                if (p == null || (empty != null && p.Pointer == empty.Pointer)) continue;
                var id = PerkId(p);
                _perkCache[id] = p;
                if (_store.Get(_king, ViewFor(id, p), id) != Bin.None) toRemove.Add(p);
                else { _rowButtons.Add(hp); inHand.Add(id); }
            }
        }
        foreach (var p in toRemove)
        {
            // Läuft gerade ein Ziehen dieser Fähigkeit, erst nach dem Loslassen entfernen
            if (_pressBtn != null && _pressBtn.perk != null && _pressBtn.perk.Pointer == p.Pointer) continue;
            hand.RemovePerk(p);
        }

        // 2. Was steckt im Raster?
        var inSlots = new HashSet<string>();
        _slots.Clear();
        _slotPerks.Clear();
        try
        {
            var slots = _ui.slotsManager?.slots;
            if (slots != null)
                foreach (var s in slots)
                {
                    if (s == null) continue;
                    _slots.Add(s);
                    if (_placeClip == null) try { _placeClip = s._placeSFX; } catch { }
                    var p = s.perk;
                    if (p != null && (empty == null || p.Pointer != empty.Pointer))
                    {
                        var id = PerkId(p);
                        inSlots.Add(id);
                        _perkCache[id] = p;
                        _slotPerks[s.Pointer] = p;
                    }
                }
        }
        catch { }
        if (_blinkClip == null) try { _blinkClip = hand._perkBlinkSFX; } catch { }
        AudioHook.Ignore1 = _placeClip; AudioHook.Ignore2 = _blinkClip;
        if (!_removeLookedUp)
        {
            _removeLookedUp = true;
            if (AudioHook.Learned == null) AudioHook.Learned = AudioHook.FindByName(S.RemoveSound.Value);
        }

        // 3. Feldinhalte der aktuellen Ansicht
        _notItems.Clear();
        _maybeItems.Clear();
        foreach (var kv in _store.Entries(_king, _view))
        {
            if (inHand.Contains(kv.Key) || inSlots.Contains(kv.Key)) continue;
            if (!_perkCache.TryGetValue(kv.Key, out var perk) || perk == null) continue;
            if (ViewFor(kv.Key, perk) != _view) continue; // gehört auf den Stapel einer anderen Kategorie (wurde verschoben)
            var item = new FieldItem { PerkId = kv.Key, Perk = perk, Bin = kv.Value, Label = PerkLabel(perk), Icon = GetIcon(kv.Key, perk) };
            var di = GetDesc(kv.Key, perk);
            item.Desc = di.Desc; item.Title = di.Title; item.TitleColor = di.TitleColor; item.DescColor = di.DescColor;
            (kv.Value == Bin.Not ? _notItems : _maybeItems).Add(item);
        }
        _notItems.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase));
        _maybeItems.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.CurrentCultureIgnoreCase));
    }

    private readonly Dictionary<string, string> _catCache = new();

    /// <summary>
    /// Zu welcher Kategorie (welchem Fähigkeiten-Bildschirm) gehört eine Fähigkeit?
    /// Universelle Fähigkeiten gehören zu den universellen, Regenbogen-Fähigkeiten zum Regenbogen usw.,
    /// egal auf welchem Bildschirm sie gerade abgelegt werden.
    /// </summary>
    private string CategoryOf(string id, Perk p)
    {
        if (_catCache.TryGetValue(id, out var c)) return c;
        c = null;
        try
        {
            if (_ui.m_CategoryPaginationEnabled)
            {
                var cats = new List<Core.CardOwnership>();
                var lst = _ui.m_Categories;
                if (lst != null) for (int i = 0; i < lst.Count; i++) cats.Add(lst[i]);
                int owner = (int)p.Owner;
                bool univ = false;
                try { univ = p.IsUniversal; } catch { }
                if (univ)
                {
                    if (cats.Contains(Core.CardOwnership.All_Kings)) c = Core.CardOwnership.All_Kings.ToString();
                    else if (cats.Contains(Core.CardOwnership.No_King)) c = Core.CardOwnership.No_King.ToString();
                }
                if (c == null)
                    foreach (var sp in new[] { Core.CardOwnership.JackOfRainbow, Core.CardOwnership.JackOfChaos, Core.CardOwnership.Joker, Core.CardOwnership.Multiplayer })
                        if ((owner & (int)sp) != 0 && cats.Contains(sp)) { c = sp.ToString(); break; }
                if (c == null)
                    foreach (var k in cats)
                        if ((int)k <= 0x100 && (owner & (int)k) != 0) { c = k.ToString(); break; }
                if (c == null && owner == 0 && cats.Contains(Core.CardOwnership.All_Kings)) c = Core.CardOwnership.All_Kings.ToString();
                Plugin.Logger.LogInfo($"Kategorie von {id}: {c ?? "?"} (Besitzer {p.Owner}, universell {univ})");
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning($"Kategorie von {id} unbekannt: {e.Message}"); }
        if (c != null) _catCache[id] = c;
        return c;
    }

    /// <summary>
    /// Ansicht (Stapel), auf der diese Fähigkeit liegt bzw. liegen soll. Wurde sie früher auf dem
    /// falschen Bildschirm abgelegt, wird sie dabei auf den richtigen Stapel verschoben.
    /// </summary>
    private string ViewFor(string id, Perk p)
    {
        var cat = CategoryOf(id, p);
        var view = cat ?? _view;
        if (cat != null && _store.Get(_king, view, id) == Bin.None)
        {
            var other = _store.FindView(_king, id);
            if (other != null && other != view)
            {
                var b = _store.Get(_king, other, id);
                _store.Set(_king, other, id, Bin.None);
                _store.Set(_king, view, id, b);
                Plugin.Logger.LogInfo($"Ablage: {id} von Stapel {other} auf Stapel {view} verschoben (Koenig {_king}).");
            }
        }
        return view;
    }

    private string ReadKing()
    {
        try
        {
            var k = _ui.selectedKing;
            if (k != null) return ((UnityEngine.Object)k).name;
        }
        catch { }
        return "Unbekannt";
    }

    /// <summary>Ansicht = aktuelle Fähigkeiten-Kategorie (z.B. KingOfNature, No_King, JackOfRainbow).</summary>
    private string ReadView()
    {
        try
        {
            if (_ui.m_CategoryPaginationEnabled)
            {
                var cats = _ui.m_Categories;
                int i = _ui.m_CategoryIndex;
                if (cats != null && i >= 0 && i < cats.Count) return cats[i].ToString();
            }
        }
        catch { }
        return "Alle";
    }

    private static string PerkId(Perk p)
    {
        try
        {
            var n = ((UnityEngine.Object)p).name;
            if (!string.IsNullOrEmpty(n)) return n;
        }
        catch { }
        try { if (!string.IsNullOrEmpty(p.translationTerm)) return p.translationTerm; } catch { }
        return p.Name ?? "?";
    }

    /// <summary>
    /// Name der Fähigkeit in der Spielsprache, sonst der englische, sonst der interne Name.
    /// GetTranslatedName() liefert immer den englischen Namen, deshalb direkt über den Begriff ("Perk_Agile" -> "Agil").
    /// </summary>
    private static string PerkLabel(Perk p)
    {
        try
        {
            var begriff = p.translationTerm;
            if (!string.IsNullOrEmpty(begriff))
            {
                var t = I2.Loc.LocalizationManager.GetTranslation(begriff, true, 0, true, false, null, I2.Loc.LocalizationManager.mCurrentLanguage, true);
                if (!string.IsNullOrWhiteSpace(t) && t != begriff) return t.Trim();
            }
        }
        catch { }
        try
        {
            var n = p.GetTranslatedName();
            if (!string.IsNullOrEmpty(n)) return n;
        }
        catch { }
        try { if (!string.IsNullOrEmpty(p.Name)) return p.Name; } catch { }
        return ((UnityEngine.Object)p).name;
    }

    private DescInfo GetDesc(string id, Perk p)
    {
        if (_descCache.TryGetValue(id, out var info)) return info;
        info = new DescInfo();
        var d = GameDesc(p, info);
        if (string.IsNullOrEmpty(d)) try { d = p.GetTranslatedDescription(); } catch { }
        if (string.IsNullOrEmpty(d)) try { d = p.localizedDescription; } catch { }
        if (string.IsNullOrEmpty(d)) try { d = p.Description; } catch { }
        info.Desc = CleanRichText(d);
        if (string.IsNullOrEmpty(info.Title)) info.Title = PerkLabel(p);
        info.Title = CleanRichText(info.Title);
        _descCache[id] = info;
        return info;
    }

    /// <summary>
    /// Holt Titel, Beschreibung und Farben so, wie das Spiel sie im Infokasten zeigt (in der eingestellten Sprache,
    /// mit eingesetzten Werten). Gelesen wird direkt aus der Fähigkeit, der Infokasten selbst bleibt unberührt.
    /// </summary>
    private string GameDesc(Perk p, DescInfo info)
    {
        try
        {
            var name = PerkLabel(p);
            if (!string.IsNullOrEmpty(name)) info.Title = name.ToUpper();
            bool rainbow = ((int)p.Owner & (int)MultipleCardOwnership.JackOfRainbow) != 0;
            info.TitleColor = rainbow ? Color.white : p.Theme;
            var label = _ui?.GetComponent<PerksUITexts>()?.perkDescription;
            if (label != null) info.DescColor = label.color;
            return p.localizedDescription;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Beschreibung aus dem Spiel nicht lesbar: " + e.Message);
            return null;
        }
    }

    /// <summary>Behält nur Text-Auszeichnungen, die das Unity-GUI kennt (Farbe, fett, kursiv).</summary>
    private static string CleanRichText(string t)
    {
        if (string.IsNullOrEmpty(t)) return "";
        t = System.Text.RegularExpressions.Regex.Replace(t, @"<br\s*/?>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        t = System.Text.RegularExpressions.Regex.Replace(t, @"<(/?)([a-zA-Z]+)([^>]*)>", m =>
        {
            var tag = m.Groups[2].Value.ToLowerInvariant();
            if (tag == "b" || tag == "i") return "<" + m.Groups[1].Value + tag + ">";
            if (tag == "color")
            {
                if (m.Groups[1].Value == "/") return "</color>";
                var v = m.Groups[3].Value.Trim().TrimStart('=').Trim().Trim('"');
                if (System.Text.RegularExpressions.Regex.IsMatch(v, "^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")) return "<color=" + v + ">";
                return "<color=#ffffff>";
            }
            return "";
        });
        return t.Trim();
    }

    private IconInfo GetIcon(string id, Perk p)
    {
        if (_iconCache.TryGetValue(id, out var info))
        {
            bool alive = false;
            try { alive = info != null && info.Tex != null; } catch { }
            if (alive) return info;
        }
        info = null;
        try
        {
            var s = p.Sprite;
            if (s != null)
            {
                var tex = s.texture;
                if (tex != null && tex.width > 0 && tex.height > 0)
                {
                    var tr = s.textureRect;
                    var own = CopyIcon(tex, tr);
                    if (own != null)
                        info = new IconInfo
                        {
                            Tex = own,
                            Uv = new Rect(0f, 0f, 1f, 1f),
                            Aspect = tr.height > 0 ? tr.width / tr.height : 1f
                        };
                }
            }
        }
        catch (Exception e)
        {
            info = null;
            Plugin.Logger.LogWarning($"Symbol fuer {id} konnte nicht gelesen werden: {e.Message}");
        }
        _iconCache[id] = info;
        return info;
    }

    /// <summary>
    /// Kopiert den Bildausschnitt einer Fähigkeit in eine eigene Textur. Die Felder zeichnen nur
    /// noch diese eigene Kopie; Spiel-Texturen direkt zu zeichnen hat das Spiel abstürzen lassen.
    /// </summary>
    private static Texture2D CopyIcon(Texture tex, Rect tr)
    {
        int w = Mathf.Clamp(Mathf.RoundToInt(tr.width), 1, 1024);
        int h = Mathf.Clamp(Mathf.RoundToInt(tr.height), 1, 1024);
        float max = 512f;
        if (w > max || h > max)
        {
            float f = max / Mathf.Max(w, h);
            w = Mathf.Max(1, Mathf.RoundToInt(w * f));
            h = Mathf.Max(1, Mathf.RoundToInt(h * f));
        }
        var scale = new Vector2(tr.width / tex.width, tr.height / tex.height);
        var offset = new Vector2(tr.x / tex.width, tr.y / tex.height);

        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        try
        {
            Graphics.Blit(tex, rt, scale, offset);
            RenderTexture.active = rt;
            var own = new Texture2D(w, h, TextureFormat.RGBA32, false);
            own.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            own.Apply();
            own.hideFlags = HideFlags.HideAndDontSave;
            own.filterMode = tex.filterMode; // Pixelgrafik bleibt scharf wie im Spiel
            return own;
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    private void SetBin(string id, Bin bin)
    {
        if (string.IsNullOrEmpty(id)) return;
        string view = _perkCache.TryGetValue(id, out var bp) && bp != null ? ViewFor(id, bp) : _view;
        var old = _store.Get(_king, view, id);
        if (old == bin) return;
        _store.Set(_king, view, id, bin);
        if (bin == Bin.None) AudioHook.Play(AudioHook.Learned);
        else AudioHook.Play(_placeClip);
        Plugin.Logger.LogInfo($"Ablage: {id} -> {(bin == Bin.None ? "Reihe" : bin.ToString())} (Koenig {_king}, Stapel {view}, Bildschirm {_view})");

        if (bin == Bin.None) RebuildHand();
        // Kurz warten, damit das Spiel ein laufendes Ziehen erst sauber beenden kann
        _nextTick = Time.realtimeSinceStartup + 0.1f;
    }

    /// <summary>Lässt das Spiel die Reihe neu aufbauen (bringt zurückgelegte Fähigkeiten an ihren Platz).</summary>
    private void RebuildHand()
    {
        try { _ui?.RefreshHand(); }
        catch (Exception e) { Plugin.Logger.LogWarning("Reihe konnte nicht neu aufgebaut werden: " + e.Message); }
    }

    // ------------------------------------------------------------------ Klick-Sperre (uGUI)

    private void SetBlockers(bool on)
    {
        try
        {
            if (on && _blockerRoot == null) CreateBlockers();
            if (_blockerRoot == null) return;
            if (_blockerRoot.activeSelf != on) _blockerRoot.SetActive(on);
            if (on)
            {
                PlaceBlocker(_notBlocker, _notRect);
                PlaceBlocker(_maybeBlocker, _maybeRect);
                PlaceBlocker(_stdBlocker, Rect.MinMaxRect(_stdSpeichern.xMin, _stdSpeichern.yMin, _stdLaden.xMax, _stdLaden.yMax));
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Klick-Sperre nicht möglich: " + e.Message);
            _blockerRoot = null;
        }
    }

    private void CreateBlockers()
    {
        _blockerRoot = new GameObject("NK_Ablage_Klicksperre");
        UnityEngine.Object.DontDestroyOnLoad(_blockerRoot);
        var canvas = _blockerRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        _blockerRoot.AddComponent<GraphicRaycaster>();
        _notBlocker = CreateBlocker("Not");
        _maybeBlocker = CreateBlocker("Maybe");
        _stdBlocker = CreateBlocker("Standard");
    }

    private RectTransform CreateBlocker(string name)
    {
        var go = new GameObject("Sperre_" + name);
        go.transform.SetParent(_blockerRoot.transform, false);
        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(0f, 0f, 0f, 0f); // unsichtbar, fängt aber Klicks ab
        img.raycastTarget = true;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        return rt;
    }

    private static void PlaceBlocker(RectTransform rt, Rect guiRect)
    {
        if (rt == null) return;
        // GUI: y von oben, Canvas (ohne Skalierung): y von unten in Pixeln
        rt.anchoredPosition = new Vector2(guiRect.x, Screen.height - guiRect.yMax);
        rt.sizeDelta = new Vector2(guiRect.width, guiRect.height);
    }


    // ------------------------------------------------------------------ OnGUI

    private float UiScale => Mathf.Max(0.3f, S.Scale.Value) * Schrift.Aufloesung;

    /// <summary>Schriftgröße in Pixeln: Grundgröße bei 1080p × Feldgröße × Auflösung × eigene Schriftstufe (nie unter 14 px bei 1080p).</summary>
    /// <summary>Grundgröße der Schrift (Nils: standardmäßig größer) mal Schriftstufe A–/A+.</summary>
    private const float GrundSchrift = 1.2f;
    private static float TextFaktor => GrundSchrift * Schrift.Nutzer;

    private static int FontPx(float grund, float sc) => Mathf.Max(10, Mathf.RoundToInt(Mathf.Max(grund, Schrift.MinGrund) * sc * TextFaktor));

    /// <summary>Schalter A− (dir -1) und A+ (dir +1) rechts in der Kopfzeile eines Feldes.</summary>
    private Rect FontBtn(Rect panel, float sc, int dir)
    {
        var head = HeaderRect(panel, sc);
        float b = Mathf.Round(head.height * 0.62f);
        float gap = Mathf.Round(4f * sc);
        float y = head.y + 5f * sc + (head.height - 6f * sc - b) / 2f;
        float xPlus = head.xMax - 5f * sc - gap - b;
        return new Rect(dir > 0 ? xPlus : xPlus - gap - b, y, b, b);
    }

    private void EnsureStyles()
    {
        if (_white == null) _white = Texture2D.whiteTexture;
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        _nameStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, clipping = TextClipping.Clip };
        _hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
        _tipStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = true };
        _descStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true, richText = true };
        _btnStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        if (S.GameFont.Value)
        {
            if (_titleFont != null) { _titleStyle.font = _titleFont; _tipStyle.font = _titleFont; _btnStyle.font = _titleFont; }
            if (_bodyFont != null) { _nameStyle.font = _bodyFont; _hintStyle.font = _bodyFont; _descStyle.font = _bodyFont; }
        }
    }

    // ------------------------------------------------------------------ Zeichen-Hilfen (abgerundete Kästen, Schatten)

    // Abgerundete Kästen zeichnet Unity selbst (GUI.DrawTexture mit Eckenradius).
    // Wichtig: GUI.DrawTextureWithTexCoords NICHT benutzen, das lässt das Spiel abstürzen.

    private void DrawBox(Rect r, float radius, Color fill)
    {
        if (r.width <= 0 || r.height <= 0) return;
        radius = Mathf.Min(radius, r.width / 2f, r.height / 2f);
        GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, fill, 0f, radius);
    }

    private void DrawRing(Rect r, float radius, Color col, float width)
    {
        if (r.width <= 0 || r.height <= 0) return;
        radius = Mathf.Min(radius, r.width / 2f, r.height / 2f);
        GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, col, width, radius);
    }

    /// <summary>Weicher Schatten aus mehreren, nach außen schwächer werdenden Schichten.</summary>
    private void DrawShadow(Rect r, float radius, float sc, float strength = 0.5f)
    {
        const int layers = 6;
        float step = 2f * sc;
        var off = new Vector2(2f * sc, 5f * sc);
        for (int i = layers; i >= 1; i--)
        {
            float g = i * step;
            var sr = new Rect(r.x - g + off.x, r.y - g + off.y, r.width + 2 * g, r.height + 2 * g);
            DrawBox(sr, radius + g, new Color(0f, 0f, 0f, strength / layers * 0.9f));
        }
    }

    /// <summary>
    /// Text ohne Schatten. Für die Beschreibung im Tooltip: Farbig hervorgehobene Werte (z.B. +10 %)
    /// bringen ihre eigene Farbe mit und ignorieren GUI.color, der Schatten wäre dort eine farbige Doppelung.
    /// </summary>
    private static void PlainLabel(Rect r, string text, GUIStyle style, Color col)
    {
        var old = GUI.color;
        GUI.color = col;
        GUI.Label(r, text, style);
        GUI.color = old;
    }

    private static void ShadowLabel(Rect r, string text, GUIStyle style, Color col, float sc)
    {
        var old = GUI.color;
        float o = Mathf.Max(1f, 1.2f * sc);
        GUI.color = new Color(0f, 0f, 0f, 0.7f * col.a);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, style);
        GUI.color = col;
        GUI.Label(r, text, style);
        GUI.color = old;
    }

    public void OnGUI()
    {
        var e = Event.current;
        if (e == null) return;

        if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None && e.keyCode == S.ToggleKey.Value)
        {
            if (e.shift) Dump();
            else
            {
                S.Enabled.Value = !S.Enabled.Value;
                S.Save();
                Plugin.Logger.LogInfo(S.Enabled.Value ? "Ablage eingeschaltet" : "Ablage ausgeschaltet");
                if (!S.Enabled.Value) RebuildHand(); // alle Fähigkeiten zurück in die Reihe
                _nextTick = 0f;
            }
            e.Use();
            return;
        }

        if (!_screenOpen || _broken) return;
        _mouse = e.mousePosition;
        EnsureStyles();

        float sc = UiScale;
        _titleStyle.fontSize = FontPx(26, sc);
        _nameStyle.fontSize = FontPx(S.NameSize.Value, sc);
        _hintStyle.fontSize = FontPx(20, sc);
        _tipStyle.fontSize = FontPx(28, sc);
        _descStyle.fontSize = FontPx(22, sc);
        _btnStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(FontBtn(new Rect(0, 0, 100, 100), sc, 1).height * 0.5f));

        if (e.type == EventType.Repaint) AnimateScroll();
        _notRect = Layout(Bin.Not, _notItems, S.NotX.Value, S.NotY.Value, sc);
        _maybeRect = Layout(Bin.Maybe, _maybeItems, S.MaybeX.Value, S.MaybeY.Value, sc);

        StdLayout(sc);

        HandleMouse(e, sc);
        HandleKeys(e);

        if (e.type != EventType.Repaint) return;

        var oldColor = GUI.color;
        DrawPanel(Bin.Not, "Not", new Color(0.78f, 0.22f, 0.22f), _notRect, _notItems, sc);
        DrawPanel(Bin.Maybe, "Maybe", new Color(0.85f, 0.65f, 0.15f), _maybeRect, _maybeItems, sc);
        StdZeichnen(e.mousePosition, sc);
        _descStyle.fontSize = FontPx(22, sc);

        if (_dragging && _pressItem != null)
        {
            // Aus einem Feld gezogene Fähigkeit am Mauszeiger (beim Ziehen aus der Reihe zeigt das Spiel selbst eine an)
            float s = S.IconSize.Value * sc;
            var r = new Rect(e.mousePosition.x - s / 2f, e.mousePosition.y - s / 2f, s, s);
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            if (_pressItem.Icon != null) DrawSprite(r, _pressItem.Icon);
        }
        else if (_dragging && (_pressBtn != null || _pressSlotPerk != null) && PanelAt(e.mousePosition) != Bin.None)
        {
            // Das Spiel zeichnet die gezogene Fähigkeit unter den Feldern; hier eine Kopie obendrauf
            Perk dp = _pressSlotPerk;
            string did = _pressSlotId;
            if (dp == null) { try { dp = _pressBtn.perk; } catch { } did = SafePerkId(_pressBtn); }
            var info = dp != null && did != null ? GetIcon(did, dp) : null;
            if (info != null)
            {
                float s = 72f * Screen.height / 1080f;
                var r = new Rect(e.mousePosition.x - s / 2f, e.mousePosition.y - s / 2f, s, s);
                GUI.color = Color.white;
                DrawSprite(r, info);
            }
        }
        else if (!_dragging)
        {
            var hover = ItemAt(e.mousePosition);
            if (hover != null) DrawTip(e.mousePosition, hover, sc * TextFaktor); // Tooltip wächst ganz mit der Schrift
        }
        GUI.color = oldColor;
    }

    // Feldgröße (wie bisher): Spalten x PlatzGroesse
    // Platz einer Fähigkeit: richtet sich nach Symbol- und Schriftgröße
    private float NameH(float sc) => S.ShowNames.Value ? (Mathf.Max(S.NameSize.Value, Schrift.MinGrund) * 2.6f + 2f) * sc * TextFaktor : 0f;
    private float CellW(float sc) => (S.IconSize.Value + 24f) * sc;
    private float CellH(float sc) => (S.IconSize.Value + 4f) * sc + NameH(sc);
    private float HeaderH(float sc) => Mathf.Max(42f, 42f * TextFaktor) * sc;
    private float Pad(float sc) => 6f * sc;

    private Rect Layout(Bin bin, List<FieldItem> items, float fx, float fy, float sc)
    {
        float inner = Mathf.Max(CellW(sc), S.FieldWidth.Value * sc - 2 * Pad(sc));
        int cols = Math.Max(1, Mathf.FloorToInt(inner / CellW(sc)));
        int rows = items.Count == 0 ? 0 : (items.Count + cols - 1) / cols;
        float w = inner + 2 * Pad(sc);
        float h = Mathf.Max(S.FieldHeight.Value * sc, HeaderH(sc) + CellH(sc) + 2 * Pad(sc));
        float x = Mathf.Clamp(fx * Screen.width, 0f, Mathf.Max(0f, Screen.width - w));
        float y = Mathf.Clamp(fy * Screen.height, 0f, Mathf.Max(0f, Screen.height - h));

        // Sichtbarer Bereich: unter der Kopfzeile bis knapp an den Rahmen. Was darüber hinausragt, wird
        // beim Zeichnen genau an dieser Kante abgeschnitten, also auch halbe Symbole der nächsten Reihe.
        float border = Mathf.Max(1f, 2f * sc) + 1f;
        float top = y + HeaderH(sc);
        var view = new Rect(x + border, top, w - 2 * border, y + h - border - top);
        _viewRect[bin] = view;

        float content = rows * CellH(sc) + 2 * Pad(sc);
        float maxScroll = Mathf.Max(0f, content - view.height);
        _contentH[bin] = items.Count == 0 ? 0f : content;
        _scrollMax[bin] = maxScroll;
        _scrollTarget[bin] = Mathf.Clamp(_scrollTarget[bin], 0f, maxScroll);
        _scrollPos[bin] = Mathf.Clamp(_scrollPos[bin], 0f, maxScroll);
        float scroll = Mathf.Round(_scrollPos[bin]); // ganze Pixel, damit Symbole beim Gleiten nicht flimmern

        // Fähigkeiten mittig in der Feldbreite anordnen
        float xoff = (inner - cols * CellW(sc)) / 2f;
        for (int i = 0; i < items.Count; i++)
        {
            int c = i % cols, r = i / cols;
            var rect = new Rect(x + Pad(sc) + xoff + c * CellW(sc), top + Pad(sc) + r * CellH(sc) - scroll, CellW(sc), CellH(sc));
            // ganz außerhalb des sichtbaren Bereichs: nicht zeichnen, nicht anklickbar
            items[i].Hidden = rect.yMax <= view.y || rect.y >= view.yMax;
            items[i].Rect = items[i].Hidden ? new Rect(-10000f, -10000f, 0f, 0f) : rect;
        }
        return new Rect(x, y, w, h);
    }

    /// <summary>Führt die Bildlauf-Position weich an das Ziel heran (unabhängig vom Spieltempo).</summary>
    private void AnimateScroll()
    {
        float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
        float k = 1f - Mathf.Exp(-dt * 18f);
        foreach (var b in new[] { Bin.Not, Bin.Maybe })
        {
            float d = _scrollTarget[b] - _scrollPos[b];
            _scrollPos[b] = Mathf.Abs(d) < 0.5f ? _scrollTarget[b] : _scrollPos[b] + d * k;
        }
    }

    /// <summary>Liegt der Punkt auf einer Fähigkeit, die im sichtbaren Bereich ihres Feldes ist?</summary>
    private bool ItemHit(FieldItem it, Vector2 p) =>
        !it.Hidden && it.Rect.Contains(p) && _viewRect.TryGetValue(it.Bin, out var v) && v.Contains(p);

    private Rect HeaderRect(Rect panel, float sc) => new Rect(panel.x, panel.y, panel.width, HeaderH(sc));

    private void DrawPanel(Bin bin, string title, Color accent, Rect panel, List<FieldItem> items, float sc)
    {
        bool dropTarget = _dragging && panel.Contains(Event.current.mousePosition)
                          && !(_pressItem != null && _pressItem.Bin == bin);
        float rad = 10f * sc;

        DrawShadow(panel, rad, sc);
        DrawBox(panel, rad, dropTarget ? new Color(0.20f, 0.18f, 0.16f, 0.96f) : new Color(0.09f, 0.08f, 0.10f, 0.92f));
        // leichter heller Schimmer oben, wirkt weniger flach
        DrawBox(new Rect(panel.x, panel.y, panel.width, panel.height * 0.5f), rad, new Color(1f, 1f, 1f, 0.03f));
        DrawRing(panel, rad, dropTarget ? new Color(1f, 1f, 1f, 0.95f) : new Color(accent.r, accent.g, accent.b, 0.85f), Mathf.Max(1f, 2f * sc));

        var head = HeaderRect(panel, sc);
        var pill = new Rect(head.x + 5f * sc, head.y + 5f * sc, head.width - 10f * sc, head.height - 6f * sc);
        DrawBox(pill, 7f * sc, new Color(accent.r * 0.85f, accent.g * 0.85f, accent.b * 0.85f, 0.95f));
        DrawBox(new Rect(pill.x, pill.y, pill.width, pill.height * 0.5f), 7f * sc, new Color(1f, 1f, 1f, 0.12f));
        var fMinus = FontBtn(panel, sc, -1);
        ShadowLabel(new Rect(pill.x + 9f * sc, pill.y, fMinus.x - pill.x - 12f * sc, pill.height), $"{title}  ({items.Count})", _titleStyle, Color.white, sc);
        // Schalter für die Schriftgröße: A− / A+
        var mouseH = Event.current.mousePosition;
        for (int d = -1; d <= 1; d += 2)
        {
            var fb = FontBtn(panel, sc, d);
            bool hov = fb.Contains(mouseH) && !_dragging;
            DrawBox(fb, 5f * sc, new Color(0f, 0f, 0f, hov ? 0.55f : 0.32f));
            if (hov) DrawRing(fb, 5f * sc, new Color(1f, 1f, 1f, 0.8f), Mathf.Max(1f, 1.2f * sc));
            ShadowLabel(fb, d < 0 ? "A–" : "A+", _btnStyle, Color.white, sc);
        }

        if (items.Count == 0)
        {
            var body = new Rect(panel.x + 6f * sc, head.yMax, panel.width - 12f * sc, panel.height - head.height);
            ShadowLabel(body, (Spielsprache.Deutsch ? "Fähigkeit hierher ziehen\noder Maus darüber + " : "Drag a perk here\nor hover + ") + (bin == Bin.Not ? S.NotKey.Value : S.MaybeKey.Value), _hintStyle, new Color(1f, 1f, 1f, 0.55f), sc);
            return;
        }

        float icon = S.IconSize.Value * sc;
        var mouse = Event.current.mousePosition;
        var view = _viewRect[bin];
        float maxScroll = _scrollMax[bin];
        // Alles im Feld wird am Rahmen abgeschnitten: Symbole erscheinen beim Blättern stückweise
        // und gleiten ganz hinein, statt reihenweise aufzutauchen.
        GUI.BeginClip(view);
        var o = view.position;
        foreach (var it in items)
        {
            if (it.Hidden) continue;
            bool beingDragged = _dragging && ReferenceEquals(it, _pressItem);
            var cell = new Rect(it.Rect.x - o.x, it.Rect.y - o.y, it.Rect.width, it.Rect.height);
            var ir = new Rect(cell.x + (cell.width - icon) / 2f, cell.y + 3f * sc, icon, icon);
            if (ItemHit(it, mouse) && !_dragging)
                DrawBox(new Rect(cell.x + 1f * sc, cell.y, cell.width - 2f * sc, cell.height - 1f * sc), 6f * sc, new Color(1f, 1f, 1f, 0.10f));

            // dunkle Mulde hinter dem Symbol, wie die Plätze im Spiel
            var well = new Rect(ir.x - 3f * sc, ir.y - 3f * sc, ir.width + 6f * sc, ir.height + 6f * sc);
            DrawBox(well, 5f * sc, new Color(0f, 0f, 0f, beingDragged ? 0.15f : 0.38f));

            GUI.color = beingDragged ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
            if (it.Icon != null) DrawSprite(ir, it.Icon);
            else DrawBox(ir, 4f * sc, new Color(0.4f, 0.4f, 0.4f, 1f));

            if (S.ShowNames.Value)
            {
                float ny = well.yMax + 1f * sc;
                var col = beingDragged ? new Color(1f, 1f, 1f, 0.3f) : new Color(0.95f, 0.93f, 0.88f, 1f);
                ShadowLabel(new Rect(cell.x, ny, cell.width, cell.yMax - ny), it.Label, _nameStyle, col, sc);
            }
        }
        GUI.EndClip();
        GUI.color = Color.white;

        if (maxScroll > 0.5f)
        {
            // Bildlaufleiste rechts im Feld, läuft stufenlos mit
            var track = new Rect(panel.xMax - 7f * sc, view.y + 6f * sc, 3f * sc, view.height - 12f * sc);
            DrawBox(track, 2f * sc, new Color(1f, 1f, 1f, 0.10f));
            float total = Mathf.Max(1f, _contentH[bin]);
            float th = Mathf.Max(18f * sc, track.height * view.height / total);
            float ty = track.y + (track.height - th) * Mathf.Clamp01(_scrollPos[bin] / maxScroll);
            DrawBox(new Rect(track.x, ty, track.width, th), 2f * sc, new Color(accent.r, accent.g, accent.b, 0.9f));
        }
    }

    private void DrawTip(Vector2 mouse, FieldItem item, float sc)
    {
        string title = (item.Title ?? item.Label ?? "").ToUpperInvariant();
        string desc = item.Desc;
        float pad = 14f * sc;
        var tsize = _tipStyle.CalcSize(new GUIContent(title));
        float w = Mathf.Max(tsize.x, 220f * sc);
        float descH = 0f;
        if (!string.IsNullOrEmpty(desc))
        {
            w = 480f * sc;
            descH = _descStyle.CalcHeight(new GUIContent(desc), w);
        }
        w = Mathf.Max(w, tsize.x);
        float h = tsize.y + (descH > 0 ? descH + 5f * sc : 0f);
        var r = new Rect(mouse.x + 18f * sc, mouse.y + 14f * sc, w + 2 * pad, h + 2 * pad);
        if (r.xMax > Screen.width) r.x = mouse.x - r.width - 10f * sc;
        if (r.x < 0) r.x = 0;
        if (r.yMax > Screen.height) r.y = Screen.height - r.height;
        if (r.y < 0) r.y = 0;

        var accent = item.Bin == Bin.Not ? new Color(0.78f, 0.22f, 0.22f) : new Color(0.85f, 0.65f, 0.15f);
        DrawShadow(r, 9f * sc, sc, 0.6f);
        DrawBox(r, 9f * sc, new Color(0.07f, 0.06f, 0.08f, 0.97f));
        DrawBox(new Rect(r.x, r.y, r.width, Mathf.Min(r.height, tsize.y + pad * 1.5f)), 9f * sc, new Color(accent.r, accent.g, accent.b, 0.18f));
        DrawRing(r, 9f * sc, new Color(accent.r, accent.g, accent.b, 0.9f), Mathf.Max(1f, 1.5f * sc));
        var tc = item.TitleColor; tc.a = 1f;
        var dc = item.DescColor; dc.a = 1f;
        ShadowLabel(new Rect(r.x + pad, r.y + pad, w, tsize.y), title, _tipStyle, tc, sc);
        if (descH > 0)
            PlainLabel(new Rect(r.x + pad, r.y + pad + tsize.y + 5f * sc, w, descH), desc, _descStyle, dc);
    }

    private static void DrawSprite(Rect r, IconInfo s)
    {
        var tex = s.Tex;
        if (tex == null) return;
        float aspect = s.Aspect;
        if (aspect > 1f) { float h = r.width / aspect; r = new Rect(r.x, r.y + (r.height - h) / 2f, r.width, h); }
        else if (aspect < 1f) { float w = r.height * aspect; r = new Rect(r.x + (r.width - w) / 2f, r.y, w, r.height); }
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true);
    }

    // ------------------------------------------------------------------ Maus und Tasten

    private FieldItem ItemAt(Vector2 guiPos)
    {
        foreach (var it in _notItems) if (ItemHit(it, guiPos)) return it;
        foreach (var it in _maybeItems) if (ItemHit(it, guiPos)) return it;
        return null;
    }

    private Bin PanelAt(Vector2 guiPos)
    {
        if (_notRect.Contains(guiPos)) return Bin.Not;
        if (_maybeRect.Contains(guiPos)) return Bin.Maybe;
        return Bin.None;
    }

    private static bool HitTest(Component c, Vector2 guiPos)
    {
        if (c == null || !c.gameObject.activeInHierarchy) return false;
        var rt = c.transform.TryCast<RectTransform>();
        if (rt == null) return false;
        Camera cam = null;
        var canvas = c.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
        }
        return RectTransformUtility.RectangleContainsScreenPoint(rt, new Vector2(guiPos.x, Screen.height - guiPos.y), cam);
    }

    private PerkSlot SlotAt(Vector2 guiPos)
    {
        foreach (var s in _slots)
        {
            try { if (s != null && HitTest(s, guiPos)) return s; } catch { }
        }
        return null;
    }

    /// <summary>Fähigkeit aus einem Feld direkt in einen Platz im Raster setzen.</summary>
    private void DropIntoSlot(FieldItem item, PerkSlot slot)
    {
        var perk = item.Perk;
        if (perk == null) return;
        string how = "";
        bool ok = false;
        try
        {
            var res = _ui.slotsManager.OnPerkDrop(perk);
            var type = res != null ? res.type : TrySetPerkResultType.Failed_NotHovering;
            how = "OnPerkDrop=" + type;
            if (type == TrySetPerkResultType.Success) ok = true;
            else if (type == TrySetPerkResultType.Failed_NotHovering && slot.unlocked && slot.CanPlace(perk) == TrySetPerkResultType.Success)
            {
                slot.SetPerk(perk);
                try { _ui.slotsManager.CalculatePerks(); } catch { }
                AudioHook.Play(_placeClip);
                how += ", SetPerk";
                ok = true;
            }
        }
        catch (Exception e) { how += " Fehler: " + e.Message; }
        Plugin.Logger.LogInfo($"Ablage: {item.PerkId} -> Raster ({how})");
        if (!ok) return; // z.B. Platz schon belegt: bleibt im Feld
        _store.Set(_king, ViewFor(item.PerkId, item.Perk), item.PerkId, Bin.None);
        _nextTick = Time.realtimeSinceStartup + 0.1f;
    }

    private HandPerk RowButtonAt(Vector2 guiPos)
    {
        var sp = new Vector2(guiPos.x, Screen.height - guiPos.y);
        for (int i = _rowButtons.Count - 1; i >= 0; i--)
        {
            var b = _rowButtons[i];
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            var rt = b.transform.TryCast<RectTransform>();
            if (rt == null) continue;
            Camera cam = null;
            var canvas = b.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                canvas = canvas.rootCanvas;
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, sp, cam)) return b;
        }
        return null;
    }

    private void ResetMouse()
    {
        _pressItem = null;
        _pressBtn = null;
        _pressSlotPerk = null;
        _pressSlotId = null;
        _dragging = false;
        _movingPanel = Bin.None;
    }

    private static string SafePerkId(HandPerk b)
    {
        try { var p = b?.perk; return p != null ? PerkId(p) : null; } catch { return null; }
    }

    private void HandleMouse(Event e, float sc)
    {
        var mp = e.mousePosition;
        switch (e.type)
        {
            case EventType.ScrollWheel:
            {
                var pb = PanelAt(mp);
                if (pb != Bin.None)
                {
                    // stufenlos: eine Mausrad-Raste (Delta 3) blättert eine halbe Reihe weiter,
                    // feinere Deltas (Touchpad) entsprechend weniger
                    float step = Mathf.Clamp(e.delta.y, -9f, 9f) * CellH(sc) / 6f;
                    _scrollTarget[pb] = Mathf.Clamp(_scrollTarget[pb] + step, 0f, _scrollMax[pb]);
                    e.Use();
                }
                break;
            }
            case EventType.MouseDown when e.button == 0:
                ResetMouse();
                if (StdKlick(mp)) { e.Use(); return; }
                foreach (var pr in new[] { _notRect, _maybeRect })
                    for (int d = -1; d <= 1; d += 2)
                        if (FontBtn(pr, sc, d).Contains(mp))
                        {
                            if (Schrift.Aendern(d)) { S.Save(); Plugin.Logger.LogInfo("Schriftgröße Ablage: " + Schrift.Prozent); }
                            e.Use();
                            return;
                        }
                if (HeaderRect(_notRect, sc).Contains(mp)) { _movingPanel = Bin.Not; _moveOffset = mp - _notRect.position; e.Use(); return; }
                if (HeaderRect(_maybeRect, sc).Contains(mp)) { _movingPanel = Bin.Maybe; _moveOffset = mp - _maybeRect.position; e.Use(); return; }
                var item = ItemAt(mp);
                if (item != null) { _pressItem = item; _pressPos = mp; e.Use(); return; }
                if (PanelAt(mp) != Bin.None) { e.Use(); return; }
                var btn = RowButtonAt(mp);
                if (btn != null) { _pressBtn = btn; _pressPos = mp; break; } // das Spiel zieht die Fähigkeit selbst
                var slot = SlotAt(mp);
                if (slot != null && _slotPerks.TryGetValue(slot.Pointer, out var sp) && sp != null)
                {
                    // Eingesetzte Fähigkeit: das Spiel nimmt sie selbst heraus, wir merken sie uns
                    _pressSlotPerk = sp;
                    _pressSlotId = PerkId(sp);
                    _pressPos = mp;
                    AudioHook.Learning = AudioHook.Learned == null;
                    AudioHook.LearnUntil = Time.realtimeSinceStartup + 30f;
                }
                break;

            case EventType.MouseDrag:
                if (_movingPanel != Bin.None)
                {
                    var pos = mp - _moveOffset;
                    float fx = Mathf.Clamp01(pos.x / Screen.width), fy = Mathf.Clamp01(pos.y / Screen.height);
                    if (_movingPanel == Bin.Not) { S.NotX.Value = fx; S.NotY.Value = fy; }
                    else { S.MaybeX.Value = fx; S.MaybeY.Value = fy; }
                    e.Use();
                    return;
                }
                if ((_pressItem != null || _pressBtn != null || _pressSlotPerk != null) && !_dragging && (mp - _pressPos).magnitude > DragThreshold * sc)
                    _dragging = true;
                if (_dragging && _pressItem != null) e.Use();
                break;

            case EventType.MouseUp when e.button == 0:
                if (_movingPanel != Bin.None) { S.Save(); ResetMouse(); e.Use(); return; }
                var target = PanelAt(mp);
                var pressItem = _pressItem;
                var pressBtn = _pressBtn;
                var pressSlotId = _pressSlotId;
                bool dragged = _dragging;
                ResetMouse();
                if (AudioHook.Learning) AudioHook.LearnUntil = Time.realtimeSinceStartup + 0.5f;
                if (dragged)
                {
                    if (pressItem != null)
                    {
                        if (target == Bin.None && SlotAt(mp) != null) DropIntoSlot(pressItem, SlotAt(mp));
                        else if (target != pressItem.Bin) SetBin(pressItem.PerkId, target); // anderes Feld, oder raus = zurück in die Reihe
                        e.Use();
                    }
                    else if (pressBtn != null && target != Bin.None)
                    {
                        SetBin(SafePerkId(pressBtn), target);
                    }
                    else if (pressSlotId != null && target != Bin.None)
                    {
                        // aus dem Raster direkt aufs Feld; das Spiel legt sie in die Reihe, Tick nimmt sie dort heraus
                        SetBin(pressSlotId, target);
                    }
                }
                else if (pressItem != null && ItemAt(mp) == pressItem)
                {
                    // Einfacher Klick auf eine abgelegte Fähigkeit: zurück in die Reihe
                    SetBin(pressItem.PerkId, Bin.None);
                    e.Use();
                }
                break;
        }
    }

    private void HandleKeys(Event e)
    {
        if (e.type != EventType.KeyDown || e.keyCode == KeyCode.None || _dragging) return;
        Bin target;
        if (e.keyCode == S.NotKey.Value) target = Bin.Not;
        else if (e.keyCode == S.MaybeKey.Value) target = Bin.Maybe;
        else if (e.keyCode == S.BackKey.Value) target = Bin.None;
        else return;

        var mp = e.mousePosition;
        var item = ItemAt(mp);
        if (item != null)
        {
            SetBin(item.PerkId, target);
            e.Use();
            return;
        }
        if (target == Bin.None) return;
        var btn = RowButtonAt(mp);
        if (btn != null)
        {
            SetBin(SafePerkId(btn), target);
            e.Use();
        }
    }

    // ------------------------------------------------------------------ Fehlersuche

    private void Dump()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== Ablage-Dump: aktiv={S.Enabled.Value}, Bildschirm offen={_screenOpen}, Koenig={_king}, Ansicht={_view}");
        try
        {
            if (_ui != null)
            {
                sb.AppendLine($"Kategorien umschaltbar={_ui.m_CategoryPaginationEnabled}, Index={_ui.m_CategoryIndex}");
                var cats = _ui.m_Categories;
                if (cats != null) for (int i = 0; i < cats.Count; i++) sb.AppendLine($"  Kategorie {i}: {cats[i]}");
            }
        }
        catch (Exception ex) { sb.AppendLine("Kategorien nicht lesbar: " + ex.Message); }
        sb.AppendLine($"In der Reihe: {_rowButtons.Count}");
        foreach (var b in _rowButtons)
        {
            try { sb.AppendLine($"  {PerkId(b.perk)} | {PerkLabel(b.perk)}"); } catch { }
        }
        sb.AppendLine($"Feld Not: {string.Join(", ", _notItems.Select(i => i.PerkId))}");
        sb.AppendLine($"Feld Maybe: {string.Join(", ", _maybeItems.Select(i => i.PerkId))}");
        sb.AppendLine($"Bekannte Faehigkeiten: {_perkCache.Count}");
        Plugin.Logger.LogInfo(sb.ToString());
        DumpFile();
    }

    // ------------------------------------------------------------------ ausführliche Diagnose-Datei

    private int _lines;
    private const int MaxLines = 30000;

    private void DumpFile()
    {
        var path = Path.Combine(Paths.BepInExRootPath, "ablage_dump.txt");
        var sb = new StringBuilder();
        _lines = 0;
        sb.AppendLine($"9 Kings Faehigkeiten-Ablage {Plugin.Version} Diagnose {DateTime.Now}");
        sb.AppendLine($"Bildschirm {Screen.width}x{Screen.height}");

        // A: Skripte mit interessanten Namen
        sb.AppendLine();
        sb.AppendLine("=== A: aktive Skripte (Typname enthaelt Perk/Skill/Abilit/King/Select/Upgrade)");
        try
        {
            var all = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<MonoBehaviour>(), FindObjectsSortMode.None);
            var counts = new Dictionary<string, int>();
            var examples = new Dictionary<string, string>();
            foreach (var o in all)
            {
                if (o == null) continue;
                var mb = o.Cast<MonoBehaviour>();
                var tn = mb.GetIl2CppType().FullName;
                var low = tn.ToLowerInvariant();
                if (!(low.Contains("perk") || low.Contains("skill") || low.Contains("abilit") || low.Contains("king") || low.Contains("select") || low.Contains("upgrade"))) continue;
                counts[tn] = counts.TryGetValue(tn, out var c) ? c + 1 : 1;
                if (!examples.ContainsKey(tn)) examples[tn] = PathOf(mb.transform) + (mb.isActiveAndEnabled ? "" : " (inaktiv)");
            }
            foreach (var kv in counts.OrderBy(k => k.Key))
                sb.AppendLine($"  {kv.Key} x{kv.Value}  z.B. {examples[kv.Key]}");
        }
        catch (Exception ex) { sb.AppendLine("  Fehler: " + ex.Message); }

        // B: alle aktiven Haupt-Canvas
        sb.AppendLine();
        sb.AppendLine("=== B: UI-Aufbau (aktive Canvas)");
        try
        {
            var canvases = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Canvas>(), FindObjectsSortMode.None);
            foreach (var o in canvases)
            {
                var cv = o.Cast<Canvas>();
                if (!cv.isRootCanvas || cv.gameObject.name == "NK_Ablage_Klicksperre") continue;
                sb.AppendLine($"--- Canvas {PathOf(cv.transform)} mode={cv.renderMode} order={cv.sortingOrder}");
                DumpUiTree(cv.transform, 0, sb);
            }
        }
        catch (Exception ex) { sb.AppendLine("  Fehler: " + ex.Message); }

        // C: UI Toolkit
        sb.AppendLine();
        sb.AppendLine("=== C: UI Toolkit (UIDocument)");
        try
        {
            var docs = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<UIDocument>(), FindObjectsSortMode.None);
            sb.AppendLine($"  Anzahl: {docs?.Length ?? 0}");
            if (docs != null)
                foreach (var o in docs)
                {
                    var d = o.Cast<UIDocument>();
                    sb.AppendLine($"--- UIDocument {PathOf(d.transform)}");
                    var root = d.rootVisualElement;
                    if (root != null) DumpVisual(root, 0, sb);
                }
        }
        catch (Exception ex) { sb.AppendLine("  Fehler: " + ex.Message); }

        try
        {
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            Plugin.Logger.LogInfo("Diagnose geschrieben: " + path);
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("Diagnose-Datei nicht schreibbar: " + ex.Message); }
    }

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (var x = t; x != null && parts.Count < 12; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    private void DumpUiTree(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 14 || _lines > MaxLines) return;
        if (!t.gameObject.activeInHierarchy) return;
        var comps = new List<string>();
        string text = null;
        try
        {
            foreach (var c in t.GetComponents<Component>())
            {
                if (c == null) continue;
                var n = c.GetIl2CppType().Name;
                if (n == "Transform" || n == "RectTransform" || n == "CanvasRenderer") continue;
                comps.Add(n);
                if (text == null)
                {
                    var tmp = c.TryCast<TMP_Text>();
                    if (tmp != null) text = tmp.text;
                }
            }
        }
        catch { }
        if (text != null) { text = text.Replace("\n", " ").Replace("\r", " "); if (text.Length > 40) text = text.Substring(0, 40) + "..."; }
        sb.AppendLine($"{new string(' ', 2 + depth * 2)}{t.name} [{string.Join(", ", comps)}]{(text != null ? " \"" + text + "\"" : "")}");
        _lines++;
        int n2 = t.childCount;
        int shown = 0;
        for (int i = 0; i < n2; i++)
        {
            var ch = t.GetChild(i);
            if (!ch.gameObject.activeInHierarchy) continue;
            if (shown >= 80) { sb.AppendLine($"{new string(' ', 4 + depth * 2)}... ({n2 - i} weitere)"); break; }
            shown++;
            DumpUiTree(ch, depth + 1, sb);
        }
    }

    private void DumpVisual(VisualElement ve, int depth, StringBuilder sb)
    {
        if (depth > 16 || _lines > MaxLines) return;
        string tn = "?";
        try { tn = ve.GetIl2CppType().Name; } catch { }
        sb.AppendLine($"{new string(' ', 2 + depth * 2)}{ve.name} <{tn}>{(ve.visible ? "" : " (unsichtbar)")}");
        _lines++;
        int n = ve.childCount;
        for (int i = 0; i < n && i < 80; i++) DumpVisual(ve.ElementAt(i), depth + 1, sb);
    }
}
