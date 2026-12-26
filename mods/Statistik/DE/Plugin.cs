using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Core;
using Core.Entities;
using Difficulty;
using Experience;
using Gameplay;
using Il2CppInterop.Runtime;
using KingManagement;
using MainMenuUI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NineKingsStatistik;

[BepInPlugin(Guid, Name, Version)]
public partial class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.statistik";
    public const string Name = "9 Kings Statistik";
    public const string Version = "1.27.0";

    internal static ManualLogSource Logger;
    internal static StatSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new StatSettings(Config);
        KoenigswerteSammler.Starten();
        AddComponent<StatistikMenu>();
        try
        {
            var h = new HarmonyLib.Harmony(Guid);
            var target = HarmonyLib.AccessTools.Method(typeof(KingSelectionUI.KingSelection_KingPreview.ExperienceBar), "SetExperience");
            h.Patch(target, postfix: new HarmonyLib.HarmonyMethod(typeof(Plugin), nameof(SetExperiencePostfix)));
        }
        catch (Exception e) { Log.LogWarning("Stufen-Abgleich nicht möglich: " + e.Message); }
        try { PauseEscGuard.Install(new HarmonyLib.Harmony(Guid + ".pause"), m => Log.LogWarning(m)); }
        catch (Exception e) { Log.LogWarning("Esc-Schutz für das Pause-Menü nicht möglich: " + e.Message); }
        try { EndMenuButton.Install(new HarmonyLib.Harmony(Guid + ".ende")); }
        catch (Exception e) { Log.LogWarning("Statistik-Knopf am Rundenende nicht möglich: " + e.Message); }
        try { BestYears.Install(new HarmonyLib.Harmony(Guid + ".jahre")); }
        catch (Exception e) { Log.LogWarning("Jahre werden nicht gezählt: " + e.Message); }
        Log.LogInfo($"{Name} {Version} geladen. Taste: {Settings.ToggleKey.Value}");
    }
}

public partial class Plugin
{
    private static string _lastXpLog;

    /// <summary>Schreibt ins Log, welche Stufe das Spiel selbst in der Königsauswahl anzeigt (zum Abgleich).</summary>
    public static void SetExperiencePostfix(float progress01, int level)
    {
        try
        {
            string msg = $"Spiel zeigt in der Königsauswahl: Stufe {level}, Balken {progress01:0.00}";
            if (msg != _lastXpLog) { _lastXpLog = msg; Logger?.LogInfo(msg); }
        }
        catch { }
    }
}

/// <summary>Farbgebung der Vierecke beim höchsten Sieg.</summary>
public enum PipFarben
{
    Gruppen,
    Einfarbig,
    Verlauf,
}

/// <summary>Einstellungen aus BepInEx\config\nils.ninekings.statistik.cfg</summary>
internal class StatSettings
{
    public ConfigEntry<KeyCode> ToggleKey;
    public ConfigEntry<bool> MenuButton;
    public ConfigEntry<string> ButtonText;
    /// <summary>Knopf-Beschriftung passend zur aktuellen Spielsprache.</summary>
    public string Knopftext => Spielsprache.Beschriftung(ButtonText.Value, "Statistik", "Statistics");
    public ConfigEntry<bool> AlsoInGame;
    public ConfigEntry<bool> PauseButton;
    public ConfigEntry<bool> EndButton;
    public ConfigEntry<float> Scale;
    public ConfigEntry<bool> GameFont;
    public ConfigEntry<int> YearOffset;
    public ConfigEntry<bool> MarkWorst;
    public ConfigEntry<KeyCode> SkullKey;
    public ConfigEntry<KeyCode> TimeKey;
    public ConfigEntry<bool> MarkTime;
    public ConfigEntry<PipFarben> PipColors;
    public ConfigEntry<KeyCode> PipKey;
    public ConfigEntry<bool> CountChallenges;
    public ConfigEntry<KeyCode> PageKey;

    public StatSettings(ConfigFile config)
    {
        ToggleKey = config.Bind("1 - Bedienung", "Taste", KeyCode.F4,
            "Öffnet oder schließt die Statistik-Seite (im Hauptmenü).");
        MenuButton = config.Bind("1 - Bedienung", "KnopfImHauptmenue", true,
            "true = im Hauptmenü erscheint ein zusätzlicher Knopf 'Statistik' über 'Beenden'.");
        ButtonText = config.Bind("1 - Bedienung", "KnopfText", "Statistik",
            "Beschriftung des Knopfes in den Menüs. 'Statistik' und 'Statistics' folgen automatisch der Spielsprache (Deutsch oder Englisch), jeder andere Text gilt immer.");
        PauseButton = config.Bind("1 - Bedienung", "KnopfImPausemenue", true,
            "true = der Knopf 'Statistik' erscheint auch im Pause-Menü, das während eines Durchgangs mit Esc geöffnet wird.");
        EndButton = config.Bind("1 - Bedienung", "KnopfAmRundenende", true,
            "true = der Knopf 'Statistik' erscheint auch in der Auswahl am Ende eines Durchgangs. Nach dem Schließen der Statistik bist du wieder in dieser Auswahl.");
        AlsoInGame = config.Bind("1 - Bedienung", "AuchImDurchgang", false,
            "true = die Taste öffnet die Statistik auch während eines laufenden Durchgangs.");
        Scale = config.Bind("2 - Anzeige", "Groesse", 1.0f,
            "Größenfaktor für die Statistik-Seite, z.B. 0.9 oder 1.1.");
        GameFont = config.Bind("2 - Anzeige", "SpielSchrift", true,
            "true = die Statistik nutzt die Schrift des Spiels. false = Unitys Standardschrift.");
        Schrift.Binden(config, "2 - Anzeige");
        SkullKey = config.Bind("1 - Bedienung", "TotenkopfTaste", KeyCode.T,
            "Schaltet auf der offenen Statistik-Seite die Totenkopf-Markierung um.");
        PipKey = config.Bind("1 - Bedienung", "FarbenTaste", KeyCode.F,
            "Wechselt auf der offenen Statistik-Seite die Farbgebung der Schwierigkeits-Vierecke.");
        PageKey = config.Bind("1 - Bedienung", "SeitenTaste", KeyCode.Tab,
            "Wechselt auf der offenen Statistik-Seite zwischen Übersicht, Rangliste und Joker.");
        // Neuer Schlüssel "SiegFarbe" (statt "SiegFarben"), damit der neue Standard "Gruppen" auch bei bestehender cfg greift
        PipColors = config.Bind("2 - Anzeige", "SiegFarbe", PipFarben.Gruppen,
            "Farben der Vierecke beim höchsten Sieg: Gruppen (Bauer bis König rot, König II bis IX gelb, König IX II bis IX IX grün, jeweils immer knalliger), Einfarbig (gold), Verlauf (violett, je höher desto heller und knalliger).");
        TimeKey = config.Bind("1 - Bedienung", "SanduhrTaste", KeyCode.Z,
            "Schaltet auf der offenen Statistik-Seite die Sanduhr-Markierung um.");
        MarkTime = config.Bind("2 - Anzeige", "SanduhrMarkierungAn", true,
            "true (Standard) = die drei Könige mit der wenigsten Spielzeit bekommen eine Sanduhr neben dem Namen. Solange noch kein König irgendeinen Wert hat, startet der Schalter aus.");
        MarkWorst = config.Bind("2 - Anzeige", "TotenkopfMarkierungAn", true,
            "true = die drei Könige mit dem niedrigsten höchsten Sieg bekommen einen Totenkopf, dahinter in Klammern die Nummer dieses Siegs. Gleichstand: weniger Spielzeit zuerst. Lässt sich auch auf der Statistik-Seite oben rechts umschalten. Standard: an. Solange noch kein König irgendeinen Wert hat, startet der Schalter aus.");
        YearOffset = config.Bind("3 - Jahre", "JahrVersatz", 0,
            "Wird zum internen Jahreszähler des Spiels addiert. Nur ändern, wenn die Jahre je König immer um eins danebenliegen.");
        CountChallenges = config.Bind("3 - Jahre", "HerausforderungenMitzaehlen", true,
            "true = Durchgänge im Challenge-Modus zählen beim Bestwert Jahre je König mit.");
    }
}

/// <summary>Schlanke Unity-Komponente; die Logik steckt in normalen C#-Klassen.</summary>
public class StatistikMenu : MonoBehaviour
{
    public StatistikMenu(IntPtr ptr) : base(ptr) { }

    private StatLogic _logic;
    private bool _updateErrorLogged, _guiErrorLogged;

    private void Awake()
    {
        _logic = new StatLogic();
        Plugin.Logger.LogInfo("Statistik aktiv.");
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

// =====================================================================================
// Daten
// =====================================================================================

internal class KingRow
{
    public CardOwnership Owner;
    public string Name;
    public Color Color = new Color(0.8f, 0.7f, 0.4f);
    public bool Unlocked;
    public int Level;
    public float LevelProgress;
    public int BestDifficultyIndex = -1; // -1 = noch kein Sieg
    public string BestDifficultyName = "";
    public int BestDifficultyYears; // Jahre im besten Run auf dem höchsten gewonnenen Grad (von der Mod gezählt)
    public int DifficultyCount;
    public int Runs;
    public int TotalXP;
    public int BestYears;
    public int WorstRank;     // 1 = niedrigster Sieg ... 4, 0 = keine Markierung
    public int LeastTimeRank; // 1 = wenigste Spielzeit ... 4
    public int WorstTie;      // >1 = so viele Könige liegen bei der Totenkopf-Wertung gleichauf
    public int LeastTimeTie;  // >1 = so viele Könige liegen bei der Sanduhr-Wertung gleichauf
    public bool Worst => WorstRank > 0;
    public bool LeastTime => LeastTimeRank > 0;
    public int XpToNext = -1;
    public int PerksUnlocked;
    public int PerksTotal;
    public int Seconds;
    public Texture2D Face;
    public string BestYearsDifficulty = ""; // Schwierigkeitsgrad des Durchgangs mit den meisten Jahren, leer = unbekannt
    // Für die Rangliste: Jahre auf dem höchsten gewonnenen Grad, sonst auf dem nächstniedrigeren mit Jahreswert
    public int RangJahre;
    public string RangJahreGrad = "";
    public int RangJahreGradIndex = -2; // -2 = kein Jahreswert, -1 = Grad unbekannt oder dort noch nicht gewonnen
    public long Gegner;
    public double Schaden;
    public long Gold;
    public readonly List<(string name, int anzahl)> Karten = new();
    public bool FehltInDemo; // König gibt es in der Demo nicht
    public bool IstJoker => Owner == CardOwnership.Joker; // ohne Stufe, nutzt die Fähigkeiten aller Könige
}

internal static class Kings
{
    public static readonly CardOwnership[] All =
    {
        CardOwnership.KingOfNothing, CardOwnership.KingOfSpells, CardOwnership.KingOfBlood,
        CardOwnership.KingOfGreed, CardOwnership.KingOfProgress, CardOwnership.KingOfStone,
        CardOwnership.KingOfNomads, CardOwnership.KingOfNature, CardOwnership.KingOfTime,
    };

    /// <summary>Die neun Könige und der Joker, der eine eigene Seite hat.</summary>
    public static readonly CardOwnership[] MitJoker = new List<CardOwnership>(All) { CardOwnership.Joker }.ToArray();

    public static bool IsKing(CardOwnership o) => Array.IndexOf(All, o) >= 0;

    /// <summary>Wird mitgezählt: Könige und Joker.</summary>
    public static bool Zaehlt(CardOwnership o) => Array.IndexOf(MitJoker, o) >= 0;

    public static string FallbackName(CardOwnership o) => o switch
    {
        CardOwnership.KingOfNothing => (Spielsprache.Deutsch ? "König des Nichts" : "King of Nothing"),
        CardOwnership.KingOfSpells => (Spielsprache.Deutsch ? "König der Zauber" : "King of Spells"),
        CardOwnership.KingOfBlood => (Spielsprache.Deutsch ? "König des Blutes" : "King of Blood"),
        CardOwnership.KingOfGreed => (Spielsprache.Deutsch ? "König der Gier" : "King of Greed"),
        CardOwnership.KingOfProgress => (Spielsprache.Deutsch ? "König des Fortschritts" : "King of Progress"),
        CardOwnership.KingOfStone => (Spielsprache.Deutsch ? "König des Steins" : "King of Stone"),
        CardOwnership.KingOfNomads => (Spielsprache.Deutsch ? "König der Nomaden" : "King of Nomads"),
        CardOwnership.KingOfNature => (Spielsprache.Deutsch ? "König der Natur" : "King of Nature"),
        CardOwnership.KingOfTime => (Spielsprache.Deutsch ? "König der Zeit" : "King of Time"),
        CardOwnership.Joker => "Joker",
        _ => o.ToString(),
    };
}

/// <summary>
/// Merkt sich je König die meisten Jahre in einem beendeten Durchgang. Das Spiel speichert diesen Bestwert nur
/// für alle Könige zusammen, deshalb zählt die Mod ab ihrer Installation selbst mit. Wie beim Bestwert des Spiels
/// zählt ein Durchgang erst, wenn er zu Ende ist (Niederlage, aufgegeben oder nach dem Sieg nicht fortgesetzt).
/// Pausierte und geparkte Durchgänge sowie ein Schnellneustart zählen nicht.
/// Gespeichert in BepInEx\config\nils.ninekings.statistik.txt
/// </summary>
internal class BestYears
{
    private readonly string _path = Path.Combine(Paths.ConfigPath, "nils.ninekings.statistik.txt");
    private readonly Dictionary<CardOwnership, int> _best = new();
    // Meiste Jahre je König UND Schwierigkeitsgrad (interner Name, z.B. Difficulty_Count)
    private readonly Dictionary<string, int> _bestDiff = new();
    private bool _nurBeendete; // Datei enthält nur noch Werte beendeter Durchgänge (ab Version 1.26)

    private const string NurBeendeteZeile = "V;2";

    public BestYears() { _aktiv = this; Load(); }

    public int Get(CardOwnership k) => _best.TryGetValue(k, out var v) ? v : 0;
    public int Get(CardOwnership k, string diff) =>
        !string.IsNullOrEmpty(diff) && _bestDiff.TryGetValue(k + "|" + diff, out var v) ? v : 0;

    /// <summary>true, wenn der Bestwert des Königs auf diesem Schwierigkeitsgrad erreicht wurde.</summary>
    public bool IsBestOn(CardOwnership k, string diff) => Get(k) > 0 && Get(k, diff) == Get(k);

    private static BestYears _aktiv;

    /// <summary>Hängt sich an alle Stellen, an denen ein Durchgang endgültig endet.</summary>
    public static void Install(HarmonyLib.Harmony h)
    {
        // Nicht an GameplayStatistics.DeleteSnapshot: Das läuft auch auf der Ergebnisseite nach einem Sieg, wenn der Durchgang noch weitergehen kann.
        var vor = new HarmonyLib.HarmonyMethod(typeof(BestYears), nameof(VorEnde));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Core.Wave), nameof(Core.Wave.GameOver)), prefix: vor);
        h.Patch(HarmonyLib.AccessTools.Method(typeof(GameplayInterface.GameplayUI_EndUI), "NewRunBtn_Click"), prefix: vor);
        h.Patch(HarmonyLib.AccessTools.Method(typeof(GameplayInterface.GameplayUI_EndUI_Stats), "NewGameBtn_Click"), prefix: vor);
    }

    public static void VorEnde()
    {
        try { _aktiv?.DurchgangBeendet(); }
        catch (Exception e) { Plugin.Logger.LogWarning("Jahre am Rundenende: " + e.Message); }
    }

    private void DurchgangBeendet()
    {
        // Live-Werte stehen im statischen Feld GameplayManager.gameplay, der Jahreszähler in Core.Wave.Data.
        // GameplayStatistics.Wave bleibt im Run bei 0.
        var gs = GameplayManager.gameplay;
        var d = Core.Wave.Data;
        if (gs == null || d == null) return;
        if (gs.IsQuestRun && !Plugin.Settings.CountChallenges.Value) return;
        var king = gs.PlayerKing;
        int wave = Math.Max(d.Wave, d.MaxReachedWave);
        if (!Kings.Zaehlt(king) || wave <= 0) return;
        string diff = gs.Difficulty;
        if (string.IsNullOrEmpty(diff)) diff = DifficultySO.Instance?.GetSelectedDifficulty()?.Name;

        Bereinigen();
        int year = wave + Plugin.Settings.YearOffset.Value;
        Plugin.Logger.LogInfo($"Jahre am Ende des Durchgangs: {king}, {year}, '{diff}'");
        bool changed = false;
        if (year > Get(king)) { _best[king] = year; changed = true; }
        if (!string.IsNullOrEmpty(diff) && year > Get(king, diff)) { _bestDiff[king + "|" + diff] = year; changed = true; }
        if (!changed) return;
        Plugin.Logger.LogInfo($"Neuer Bestwert Jahre für {king}: {year}");
        Save();
    }

    /// <summary>
    /// Bis Version 1.25 zählten auch laufende Durchgänge. Einmalig alle Werte entfernen, die nur von einem noch
    /// offenen Durchgang stammen können: über dem Bestwert des Spiels oder gleich dem Stand eines offenen Durchgangs.
    /// </summary>
    public void Bereinigen()
    {
        if (_nurBeendete) return;
        try
        {
            int gesamt = StatLogic.ReadBestYears();
            if (gesamt == 0 && _best.Count > 0) return; // Spielstand gerade nicht lesbar, später noch einmal
            var weg = JahreBereinigung.Entfernen(_best, _bestDiff, gesamt, Plugin.Settings.YearOffset.Value, OffeneDurchgaenge());
            if (File.Exists(_path)) File.Copy(_path, Path.ChangeExtension(_path, ".vor-1.26.txt"), true);
            _nurBeendete = true;
            Save();
            if (weg.Count > 0) Plugin.Logger.LogInfo("Bestwerte Jahre bereinigt, nur beendete Durchgänge zählen. Entfernt: " + string.Join(", ", weg));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Bestwerte Jahre bereinigen: " + e.Message); }
    }

    /// <summary>Der pausierte Durchgang und die von der Mod "Parallele Runs" geparkten.</summary>
    private static List<string> OffeneDurchgaenge()
    {
        var texte = new List<string>();
        var dateien = new List<string> { "GameSnapshot.json" };
        string runs = Path.Combine(Application.persistentDataPath, "Runs");
        if (Directory.Exists(runs)) dateien.AddRange(Directory.GetFiles(runs, "*.json"));
        foreach (var d in dateien)
        {
            string t = StatLogic.ReadSaveText(d);
            if (t != null) texte.Add(t);
        }
        return texte;
    }

    /// <summary>Datei neu einlesen (z.B. nach Hand-Änderung), höhere Werte gewinnen.</summary>
    public void Reload()
    {
        Load();
        var sb = new System.Text.StringBuilder("Jahre je Schwierigkeitsgrad aus Datei: ");
        foreach (var kv in _bestDiff) sb.Append($"{kv.Key}={kv.Value} ");
        Plugin.Logger.LogInfo(sb.ToString());
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            foreach (var raw in File.ReadAllLines(_path))
            {
                var p = raw.Trim().Split(';');
                if (raw.Trim() == NurBeendeteZeile) { _nurBeendete = true; continue; }
                if (p.Length >= 4 && p[0].Trim() == "S" && Enum.TryParse(p[1].Trim(), out CardOwnership dk) && int.TryParse(p[3].Trim(), out var dy))
                {
                    string key = dk + "|" + p[2].Trim();
                    if (!_bestDiff.TryGetValue(key, out var old) || dy > old) _bestDiff[key] = dy;
                }
                else if (p.Length >= 2 && Enum.TryParse(p[0].Trim(), out CardOwnership k) && int.TryParse(p[1].Trim(), out var y))
                {
                    if (!_best.TryGetValue(k, out var old) || y > old) _best[k] = y;
                }
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Bestwerte nicht lesbar: " + e.Message); }
    }

    private void Save()
    {
        try
        {
            var lines = new List<string> { "# 9 Kings Statistik: meiste Jahre in einem Durchgang je König (von der Mod mitgezählt)", "# König;Jahre" };
            if (_nurBeendete) lines.Add(NurBeendeteZeile);
            foreach (var k in Kings.MitJoker) if (_best.ContainsKey(k)) lines.Add($"{k};{_best[k]}");
            lines.Add("# Je Schwierigkeitsgrad: S;König;Schwierigkeit;Jahre");
            foreach (var kv in _bestDiff)
            {
                var parts = kv.Key.Split('|');
                lines.Add($"S;{parts[0]};{parts[1]};{kv.Value}");
            }
            File.WriteAllLines(_path, lines);
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Bestwerte nicht speicherbar: " + e.Message); }
    }
}

// =====================================================================================
// Logik: Hauptmenü-Knopf, Daten sammeln, Zeichnen
// =====================================================================================

internal partial class StatLogic
{
    private StatSettings S => Plugin.Settings;

    private readonly List<KingRow> _rows = new();
    private KingRow _joker;
    private readonly Dictionary<CardOwnership, Texture2D> _faces = new();
    private readonly BestYears _bestPerKing = new();

    private MainMenuUI_Main _menu;
    private GameObject _button;
    private Button _sourceButton;
    private float _nextFind, _nextLabel;
    private bool _open;
    private bool _wantOpen;
    private bool _hadRaycasts = true;
    private bool _buttonFailedLogged;
    private bool _wantOpenPause, _inPause;
    private bool _wantOpenEnd, _atEnd;
    private int _escClosedFrame = -1;
    private float _nextEndLabel;
    private readonly PauseMenuButton _pause;

    public StatLogic()
    {
        _pause = new PauseMenuButton("NineKingsStatistikPauseBtn", () => S.Knopftext, () => _wantOpenPause = true,
            (m, err) => { if (err) Plugin.Logger.LogError(m); else Plugin.Logger.LogInfo(m); });
        EndMenuButton.Verbinden(() => _wantOpenEnd = true);
        PauseEscGuard.Swallow = () => _open || _escClosedFrame == Time.frameCount;
        PauseEscGuard.CloseOverlay = () => { if (_open) { Close(); _escClosedFrame = Time.frameCount; } };
    }

    // Zeichnen
    private Texture2D _white;
    private GUIStyle _title, _h, _label, _labelRight, _small, _big, _btn;
    private float _stylesScale = -1f;

    public void Update()
    {
        float now = Time.realtimeSinceStartup;

        KoenigswerteSammler.Update(InMainMenu());

        if (now >= _nextFind)
        {
            _nextFind = now + 0.5f;
            FindMenu();
            if (_menu != null && S.MenuButton.Value) EnsureButton();
        }

        if (_button != null && _sourceButton != null)
        {
            // Unser Knopf folgt dem Optionen-Knopf (ein- und ausblenden)
            bool active = _sourceButton.gameObject.activeSelf;
            if (_button.activeSelf != active) _button.SetActive(active);
            if (now >= _nextLabel) { _nextLabel = now + 1f; SetLabel(_button, S.Knopftext); }
        }

        _pause.Update(S.PauseButton.Value);
        EndMenuButton.Update();
        if (now >= _nextEndLabel) { _nextEndLabel = now + 1f; if (EndMenuButton.IsOpen) EndMenuButton.Beschriften(); }

        if (UnityEngine.Input.GetKeyDown(S.ToggleKey.Value))
        {
            if (_open) Close();
            else if (_pause.IsOpen) _wantOpenPause = true;
            else if (S.EndButton.Value && EndMenuButton.IsOpen) _wantOpenEnd = true;
            else if (InMainMenu() || S.AlsoInGame.Value) _wantOpen = true;
        }

        if (_open && _maxScroll > 0f)
        {
            float wheel = UnityEngine.Input.mouseScrollDelta.y;
            if (wheel != 0f) _scroll = Mathf.Clamp(_scroll - wheel * 80f, 0f, _maxScroll);
        }
        if (_open && _rectsValid && UnityEngine.Input.GetMouseButtonDown(0)) HandleClick();
        if (_open && UnityEngine.Input.GetKeyDown(S.PageKey.Value)) SeiteWechseln((Seite)(((int)_seite + 1) % SeitenNamen.Length));
        if (_open && _seite != Seite.Rangliste && UnityEngine.Input.GetKeyDown(S.PipKey.Value)) CyclePipColors();
        if (_open && _seite == Seite.Uebersicht)
        {
            if (UnityEngine.Input.GetKeyDown(S.SkullKey.Value)) ToggleSkull();
            if (UnityEngine.Input.GetKeyDown(S.TimeKey.Value)) ToggleTime();
        }

        if (_wantOpen) { _wantOpen = false; Open(false); }
        if (_wantOpenPause) { _wantOpenPause = false; if (_pause.IsOpen) Open(true); }
        if (_wantOpenEnd) { _wantOpenEnd = false; if (EndMenuButton.IsOpen) Open(false, true); }
        if (_open && UnityEngine.Input.GetKeyDown(KeyCode.Escape)) { Close(); _escClosedFrame = Time.frameCount; }

        if (_open && _inPause && !_pause.IsOpen) Close();
        if (_open && _atEnd && !EndMenuButton.IsOpen) Close();
        if (_open && !_inPause && !_atEnd && _menu == null && !S.AlsoInGame.Value) Close();
    }

    // ------------------------------------------------------------------ Hauptmenü

    private void FindMenu()
    {
        if (_menu != null && _menu.WasCollected) _menu = null;
        if (_menu != null)
        {
            try { if (_menu.gameObject == null) _menu = null; } catch { _menu = null; }
        }
        if (_menu != null) return;
        _button = null;
        _sourceButton = null;

        var arr = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<MainMenuUI_Main>(), FindObjectsSortMode.None);
        if (arr == null || arr.Length == 0) return;
        _menu = arr[0].TryCast<MainMenuUI_Main>();
        if (_menu != null) Plugin.Logger.LogInfo("Hauptmenü erkannt.");
    }

    private bool InMainMenu()
    {
        if (_menu == null) return false;
        try { return _menu.isActiveAndEnabled; } catch { return false; }
    }

    private void EnsureButton()
    {
        if (_button != null) return;
        try
        {
            var panel = _menu._mainMenuPanel;
            if (panel == null) return;
            var src = panel.optionsBtn ?? panel.extrasBtn;
            if (src == null) return;

            var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent);
            go.name = "NineKingsStatistikBtn";

            // Übersetzungs-Komponenten entfernen, sonst überschreiben sie unseren Text
            var comps = go.GetComponentsInChildren<Component>(true);
            foreach (var c in comps)
            {
                if (c == null) continue;
                string tn = "";
                try { tn = c.GetIl2CppType().Name; } catch { }
                if (tn.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tn.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Plugin.Logger.LogInfo("Entferne vom Statistik-Knopf: " + tn);
                    UnityEngine.Object.Destroy(c);
                }
            }

            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener((UnityAction)new Action(() => _wantOpen = true));

            if (panel.quitBtn != null && panel.quitBtn.transform.parent == src.transform.parent)
                go.transform.SetSiblingIndex(panel.quitBtn.transform.GetSiblingIndex());
            else
                go.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1);

            SetLabel(go, S.Knopftext);
            _button = go;
            _sourceButton = src;
            Plugin.Logger.LogInfo("Knopf 'Statistik' im Hauptmenü eingefügt (Kopie von " + src.gameObject.name + ").");
        }
        catch (Exception e)
        {
            if (!_buttonFailedLogged)
            {
                _buttonFailedLogged = true;
                Plugin.Logger.LogError("Knopf im Hauptmenü konnte nicht eingefügt werden: " + e);
            }
        }
    }

    private static void SetLabel(GameObject go, string text)
    {
        var texts = go.GetComponentsInChildren<TMP_Text>(true);
        foreach (var t in texts)
            if (t != null && t.text != text) t.text = text;
    }

    // ------------------------------------------------------------------ Öffnen/Schließen

    private void Open(bool inPause, bool atEnd = false)
    {
        if (_open) return;
        TryLoadFonts();
        if (_skull == null) { try { _skull = MakeSkull(); } catch (Exception e) { Plugin.Logger.LogWarning("Totenkopf: " + e.Message); } }
        if (_hourglass == null) { try { _hourglass = MakeHourglass(); } catch (Exception e) { Plugin.Logger.LogWarning("Sanduhr: " + e.Message); } }
        Refresh();
        _open = true;
        _inPause = inPause;
        _atEnd = atEnd;
        if (inPause) _pause.BlockClicks(true);
        else if (atEnd) EndMenuButton.Sperren();
        else if (_menu != null)
        {
            try
            {
                var cg = _menu._canvasGroup;
                if (cg != null) { _hadRaycasts = cg.blocksRaycasts; cg.blocksRaycasts = false; }
            }
            catch { }
        }
        Plugin.Logger.LogInfo("Statistik geöffnet.");
    }

    private void Close()
    {
        if (!_open) return;
        _open = false;
        _rectsValid = false;
        if (_inPause) _pause.BlockClicks(false);
        else if (_atEnd) EndMenuButton.ZurueckZurAuswahl();
        else if (_menu != null)
        {
            try { var cg = _menu._canvasGroup; if (cg != null) cg.blocksRaycasts = _hadRaycasts; } catch { }
        }
        _inPause = false;
        _atEnd = false;
    }

    // ------------------------------------------------------------------ Daten

    private int _bestYears;
    private int _universalUnlocked, _universalTotal, _regenbogenFrei, _regenbogenAlle;

    private static KingSettings GetSettings(CardOwnership king)
    {
        var dict = KingManager.kingSettings;
        if (dict != null && dict.ContainsKey(king)) return dict[king];
        return null;
    }

    private void Refresh()
    {
        _rows.Clear();

        // Schwierigkeitsgrade: nur die, die es in dieser Spielversion wirklich gibt
        var diffs = new List<(int index, DifficultyLevelSO level)>();
        try
        {
            var dso = DifficultySO.Instance;
            var levels = dso?.Levels;
            if (levels != null)
            {
                for (int i = 0; i < levels.Length; i++)
                {
                    var lv = levels[i];
                    if (lv == null) continue;
                    bool avail = true;
                    try { avail = dso.IsAvailableInCurrentBuild(i); } catch { }
                    if (_firstRefresh) Plugin.Logger.LogInfo($"Schwierigkeit #{i} '{lv.Name}' verfügbar={avail}");
                    if (avail) diffs.Add((i, lv));
                }
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Schwierigkeiten: " + e.Message); }

        if (_firstRefresh) LogXpTable();

        _bestPerKing.Reload();
        _bestPerKing.Bereinigen();
        _bestYears = ReadBestYears();

        var universalAll = new HashSet<string>();
        var universalUnlocked = new HashSet<string>();
        var regenbogenAlle = RegenbogenFaehigkeiten();
        var regenbogenFrei = new HashSet<string>();

        foreach (var owner in Kings.MitJoker)
        {
            var row = new KingRow { Owner = owner, Name = Kings.FallbackName(owner), DifficultyCount = diffs.Count };
            KingSo so = null;
            try { so = KingManager.kings?.GetEntry(owner)?.King; } catch { }
            KingSettings ks = null;
            try { ks = GetSettings(owner); } catch { }
            if (ks == null && so != null) { try { ks = so.Settings; } catch { } }

            if (so != null)
            {
                try { var n = so.selectionName; if (!string.IsNullOrWhiteSpace(n)) row.Name = StripTags(n); } catch { }
                try { var c = so.KingColor; c.a = 1f; row.Color = c; } catch { }
                row.Face = GetFace(owner, so);
            }

            // Alle Fähigkeiten des Königs: königsspezifisch oder universell
            var specificAll = new HashSet<string>();
            if (so != null && !row.IstJoker)
            {
                try
                {
                    var list = KingManager.GetKingPerks(so);
                    if (list != null)
                        for (int i = 0; i < list.Count; i++)
                        {
                            var p = list[i];
                            if (p == null) continue;
                            if (IsUniversal(p)) universalAll.Add(p.name);
                            else specificAll.Add(p.name);
                        }
                }
                catch (Exception e) { Plugin.Logger.LogWarning($"Fähigkeiten {owner}: {e.Message}"); }
            }
            row.PerksTotal = row.IstJoker ? JokerFaehigkeiten() : specificAll.Count;

            int unlockedAll = 0;
            if (ks != null)
            {
                try { row.Unlocked = ks.IsEnabled; } catch { }
                try { row.FehltInDemo = Global.isDemo && !ks.IsDemoEnabled; } catch { }
                try { row.Runs = ks.TimesPlayed; } catch { }
                try { row.Seconds = ks.SecondsInGame; } catch { }
                row.BestYears = _bestPerKing.Get(owner);
                foreach (var d in diffs) // aufsteigend: bei gleicher Jahreszahl gilt der höchste Grad
                {
                    string internalName = d.level.Name;
                    if (!_bestPerKing.IsBestOn(owner, internalName)) continue;
                    row.BestYearsDifficulty = GradName(d.level);
                }
                if (!row.IstJoker)
                {
                    try { row.TotalXP = ks.TotalXP; } catch { }
                    ComputeLevel(row, ks);
                }

                if (!row.IstJoker) try
                {
                    var un = ks.GetUnlockedPerks();
                    if (un != null)
                    {
                        unlockedAll = un.Count;
                        var seen = new HashSet<string>();
                        for (int i = 0; i < un.Count; i++)
                        {
                            var p = un[i];
                            if (p == null || !seen.Add(p.name)) continue;
                            if (IsUniversal(p)) universalUnlocked.Add(p.name);
                            else if (IstRegenbogen(p)) regenbogenFrei.Add(p.name);
                            else if (specificAll.Count == 0 || specificAll.Contains(p.name)) row.PerksUnlocked++;
                        }
                    }
                }
                catch (Exception e) { Plugin.Logger.LogWarning($"Freigeschaltete Fähigkeiten {owner}: {e.Message}"); }

                for (int d = diffs.Count - 1; d >= 0; d--)
                {
                    var lv = diffs[d].level;
                    bool won = false;
                    try { won = ks.WonInDifficulty(lv); } catch { }
                    if (!won) continue;
                    row.BestDifficultyIndex = d;
                    try { row.BestDifficultyName = StripTags(lv.GetLocalizedName()); } catch { }
                    if (string.IsNullOrWhiteSpace(row.BestDifficultyName)) row.BestDifficultyName = lv.Name;
                    // Nur Jahre aus Runs genau auf diesem Schwierigkeitsgrad
                    row.BestDifficultyYears = _bestPerKing.Get(owner, lv.Name);
                    Plugin.Logger.LogInfo($"Jahre {owner} auf '{lv.Name}': {row.BestDifficultyYears}");
                    break;
                }

                // Ein höheres Jahr auf einem leichteren Grad zählt in der Rangliste weniger als jedes Jahr auf einem schwereren
                for (int d = row.BestDifficultyIndex; d >= 0 && row.RangJahre == 0; d--)
                {
                    row.RangJahre = _bestPerKing.Get(owner, diffs[d].level.Name);
                    if (row.RangJahre > 0) { row.RangJahreGradIndex = d; row.RangJahreGrad = GradName(diffs[d].level); }
                }
                if (row.RangJahre == 0 && row.BestYears > 0)
                {
                    row.RangJahre = row.BestYears;
                    row.RangJahreGrad = row.BestYearsDifficulty;
                    row.RangJahreGradIndex = -1;
                }
            }

            if (row.IstJoker) _joker = row; else _rows.Add(row);
            Plugin.Logger.LogInfo($"Statistik {owner}: XP {row.TotalXP}, Stufe {row.Level} ({row.LevelProgress:0.00}), bester Sieg {row.BestDifficultyIndex + 1}/{row.DifficultyCount} '{row.BestDifficultyName}', " +
                                  $"Durchgänge {row.Runs}, eigene Fähigkeiten {row.PerksUnlocked}/{row.PerksTotal} (alle freigeschaltet: {unlockedAll}), {row.Seconds} s");
        }

        MarkWorstKings();
        RanglisteBerechnen();
        bool noData = true;
        foreach (var r in _rows) if (HasAnyValue(r)) { noData = false; break; }
        if (noData && !_noData) { _skullNoData = false; _timeNoData = false; }
        _noData = noData;
        _universalUnlocked = universalUnlocked.Count;
        _universalTotal = universalAll.Count;
        _regenbogenFrei = regenbogenFrei.Count;
        _regenbogenAlle = regenbogenAlle;
        Plugin.Logger.LogInfo($"Statistik gesamt: Bestwert Jahre {_bestYears}, universelle Fähigkeiten {_universalUnlocked}/{_universalTotal}, Regenbogenfähigkeiten {_regenbogenFrei}/{_regenbogenAlle}");
        _firstRefresh = false;
    }

    private static string GradName(DifficultyLevelSO grad)
    {
        string n = null;
        try { n = StripTags(grad.GetLocalizedName()); } catch { }
        return string.IsNullOrWhiteSpace(n) ? grad.Name : n;
    }

    private bool _firstRefresh = true;

    // Noch gar nicht gespielt (kein König hat irgendeinen Wert): Schalter starten aus,
    // ohne die Einstellung zu ändern. Umschalten wirkt dann nur bis zum ersten Wert.
    private bool _noData, _skullNoData, _timeNoData;
    private bool SkullOn => _noData ? _skullNoData : S.MarkWorst.Value;
    private bool TimeOn => _noData ? _timeNoData : S.MarkTime.Value;

    private static bool HasAnyValue(KingRow r) =>
        r.TotalXP > 0 || r.Runs > 0 || r.Seconds > 0 || r.BestDifficultyIndex >= 0 ||
        r.BestDifficultyYears > 0 || r.BestYears > 0 || r.Level > 1 || r.LevelProgress > 0f;

    /// <summary>
    /// Totenkopf: die drei Könige mit dem niedrigsten höchsten Sieg (kein Sieg = am niedrigsten),
    /// bei Gleichstand die mit weniger Spielzeit. Sanduhr: die drei mit der wenigsten Spielzeit,
    /// bei Gleichstand der niedrigere Sieg. Nie gespielte Könige zählen mit.
    /// </summary>
    private void MarkWorstKings()
    {
        foreach (var r in _rows) { r.WorstRank = 0; r.LeastTimeRank = 0; r.WorstTie = 0; r.LeastTimeTie = 0; }

        var byDiff = new List<KingRow>(_rows);
        // 1. niedrigster höchster Sieg, 2. weniger Jahre auf diesem Grad, 3. ohne Jahreswert: weniger Spielzeit.
        // Könige ohne Jahreswert gelten bei gleichem Sieg als schwächer als die mit Jahreswert.
        Comparison<KingRow> diffCmp = (a, b) =>
        {
            int c = a.BestDifficultyIndex.CompareTo(b.BestDifficultyIndex);
            if (c != 0) return c;
            int ya = Math.Max(0, a.BestDifficultyYears); // ohne Jahreswert = 0 = am schwächsten
            int yb = Math.Max(0, b.BestDifficultyYears);
            c = ya.CompareTo(yb);
            return c != 0 ? c : a.Seconds.CompareTo(b.Seconds);
        };
        byDiff.Sort(diffCmp);
        AssignRanks(byDiff, diffCmp, (r, rank, tie) => { r.WorstRank = rank; r.WorstTie = tie; });

        var byTime = new List<KingRow>(_rows);
        Comparison<KingRow> timeCmp = (a, b) =>
        {
            int c = a.Seconds.CompareTo(b.Seconds);
            return c != 0 ? c : a.BestDifficultyIndex.CompareTo(b.BestDifficultyIndex);
        };
        byTime.Sort(timeCmp);
        AssignRanks(byTime, timeCmp, (r, rank, tie) => { r.LeastTimeRank = rank; r.LeastTimeTie = tie; });

        foreach (var r in _rows)
            if (r.Worst || r.LeastTime)
                Plugin.Logger.LogInfo($"Markierung {r.Owner}: Totenkopf={r.WorstRank}, Sanduhr={r.LeastTimeRank}, gleichauf {r.WorstTie}/{r.LeastTimeTie} ({r.Seconds} s, höchster Sieg {r.BestDifficultyIndex + 1}, Jahre dort {r.BestDifficultyYears})");
    }

    /// <summary>
    /// Vergibt die Plätze 1 bis 3. Schneiden zwei oder mehr Könige identisch ab, bekommen alle
    /// denselben Platz und gelten als Gleichstand (auch wenn die Gruppe über Platz 3 hinausreicht).
    /// </summary>
    private static void AssignRanks(List<KingRow> sorted, Comparison<KingRow> cmp, Action<KingRow, int, int> set)
    {
        int i = 0;
        while (i < sorted.Count && i < 3)
        {
            int j = i + 1;
            while (j < sorted.Count && cmp(sorted[i], sorted[j]) == 0) j++;
            int tie = j - i > 1 ? j - i : 0;
            for (int m = i; m < j; m++) set(sorted[m], i + 1, tie);
            i = j;
        }
    }

    private Texture2D _hourglass;

    private static Texture2D MakeHourglass() => MakeIcon(new[]
    {
        "XXXXXXXXXXXX",
        ".X........X.",
        ".X.XXXXXX.X.",
        "..X.XXXX.X..",
        "...X.XX.X...",
        "....X..X....",
        "....X..X....",
        "...X..X.X...",
        "..X..XXX.X..",
        ".X.XXXXXX.X.",
        ".X........X.",
        "XXXXXXXXXXXX",
    });

    private Texture2D _skull;

    /// <summary>Kleiner Pixel-Totenkopf (weiß, wird über GUI.color eingefärbt).</summary>
    private static Texture2D MakeSkull() => MakeIcon(new[]
    {
            "...XXXXXX...",
            "..XXXXXXXX..",
            ".XXXXXXXXXX.",
            ".XXXXXXXXXX.",
            ".XX..XX..XX.",
            ".X...XX...X.",
            ".XX..XX..XX.",
            ".XXXXX.XXXX.",
            "..XXX...XX..",
            "...XXXXXX...",
            "...X.X.X.X..",
            "...XXXXXXX..",
    });

    private static Texture2D MakeIcon(string[] px)
    {
        int n = px.Length;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, n - 1 - y, px[y][x] == 'X' ? Color.white : new Color(1f, 1f, 1f, 0f));
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    /// <summary>
    /// Bestwert Jahre aus dem Spielstand (9KingsSettings.json, Eintrag GameStatistics → HighScores.YearsSurvived).
    /// GameStatistics.Default liefert im Hauptmenü nur ein leeres Objekt.
    /// </summary>
    internal static string ReadSaveText(string file = "9KingsSettings.json")
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath, file);
            if (!File.Exists(path)) return null;
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs);
            return sr.ReadToEnd();
        }
        catch { return null; }
    }

    internal static int ReadBestYears()
    {
        try
        {
            string text = ReadSaveText();
            if (text == null) { Plugin.Logger.LogWarning("Spielstand nicht gefunden."); return 0; }
            // Der Wert steht als eingebetteter JSON-Text, daher mit \" maskiert. Muster für beide Formen:
            var m = System.Text.RegularExpressions.Regex.Match(text, "HighScores\\\\?\"\\s*:\\s*\\{[^}]*?YearsSurvived\\\\?\"\\s*:\\s*(-?\\d+)");
            if (m.Success && int.TryParse(m.Groups[1].Value, out var y)) return Math.Max(0, y);
            Plugin.Logger.LogWarning("Bestwert Jahre nicht im Spielstand gefunden.");
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Bestwert Jahre: " + e.Message); }
        return 0;
    }

    /// <summary>Regenbogenfähigkeiten gehören keinem König: Besitzer ist allein der Regenbogen, freigeschaltet gelten sie für alle.</summary>
    private static bool IstRegenbogen(PerkSystem.Perk p)
    {
        try { return p.Owner == MultipleCardOwnership.JackOfRainbow; } catch { return false; }
    }

    /// <summary>Anzahl aller Regenbogenfähigkeiten im Spiel.</summary>
    private static int RegenbogenFaehigkeiten()
    {
        int n = 0;
        try
        {
            var alle = Game.Perks?.GroupArray;
            if (alle == null) return 0;
            for (int i = 0; i < alle.Length; i++)
                if (alle[i] != null && IstRegenbogen(alle[i])) n++;
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Regenbogenfähigkeiten: " + e.Message); }
        return n;
    }

    private static bool IsUniversal(PerkSystem.Perk p)
    {
        try { return p.IsUniversal; } catch { return false; }
    }

    /// <summary>
    /// Stufe und Balken aus den XP: Balken = Anteil der XP zwischen aktueller und nächster Stufe.
    /// </summary>
    private static void ComputeLevel(KingRow row, KingSettings ks)
    {
        try
        {
            var l = ks.GetLevel();
            row.Level = l.Level;
            row.LevelProgress = Mathf.Clamp01(l.LevelProgress);
        }
        catch { }
        try
        {
            int cur = ExperienceSO.GetXpForLevel(row.Level);
            int next = ExperienceSO.GetXpForLevel(row.Level + 1);
            if (next > cur)
            {
                row.LevelProgress = Mathf.Clamp01((float)(row.TotalXP - cur) / (next - cur));
                row.XpToNext = Math.Max(0, next - row.TotalXP);
            }
        }
        catch { }
    }

    private static void LogXpTable()
    {
        try
        {
            var sb = new System.Text.StringBuilder("XP je Stufe (GetXpForLevel): ");
            for (int i = 0; i <= 15; i++) sb.Append($"{i}={ExperienceSO.GetXpForLevel(i)} ");
            Plugin.Logger.LogInfo(sb.ToString());
            var arr = ExperienceSO.Instance?.XPLevels;
            if (arr != null)
            {
                sb.Clear().Append("XPLevels (XPToComplete): ");
                for (int i = 0; i < arr.Length; i++) sb.Append(arr[i]?.XPToComplete).Append(' ');
                Plugin.Logger.LogInfo(sb.ToString());
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("XP-Tabelle: " + e.Message); }
    }

    private static string StripTags(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var sb = new System.Text.StringBuilder();
        bool tag = false;
        foreach (var ch in s)
        {
            if (ch == '<') { tag = true; continue; }
            if (ch == '>') { tag = false; continue; }
            if (!tag) sb.Append(ch);
        }
        return sb.ToString().Trim();
    }

    /// <summary>
    /// Kopiert das Königsgesicht in eine eigene Textur. Spiel-Texturen direkt zu zeichnen
    /// hat bei der Ablage-Mod das Spiel abstürzen lassen.
    /// </summary>
    private Texture2D GetFace(CardOwnership owner, KingSo so)
    {
        if (_faces.TryGetValue(owner, out var t) && t != null) return t;
        try
        {
            var sp = so.Face;
            if (sp == null || sp.texture == null) return null;
            var tex = sp.texture;
            var tr = sp.textureRect;
            int w = Mathf.Clamp(Mathf.RoundToInt(tr.width), 1, 1024);
            int h = Mathf.Clamp(Mathf.RoundToInt(tr.height), 1, 1024);
            float max = 160f;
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
                own.filterMode = FilterMode.Point; // Pixel-Look wie im Spiel
                _faces[owner] = own;
                return own;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Gesicht für {owner} nicht kopierbar: {e.Message}");
            _faces[owner] = null;
            return null;
        }
    }

    // ------------------------------------------------------------------ Zeichnen
    // Gleicher Stil wie die Ablage-Mod: Spielschrift, abgerundete Kästen (Unitys eingebaute
    // GUI.DrawTexture-Variante mit Eckenradius), weiche Schatten aus Schichten, Textschatten.
    // GUI.DrawTextureWithTexCoords NICHT benutzen, das lässt das Spiel abstürzen.

    private const float W = 1920f, H = 1080f;
    private const float GrundZoom = 1.6f;
    private float _scroll, _maxScroll;

    private Font _titleFont, _bodyFont;
    private bool _fontsTried;

    private static readonly Color PanelBg = new Color(0.055f, 0.075f, 0.085f, 0.97f);
    private static readonly Color Mint = new Color(0.47f, 0.80f, 0.64f);
    private static readonly Color TextMain = new Color(0.93f, 0.95f, 0.92f);
    private static readonly Color TextDim = new Color(0.66f, 0.72f, 0.70f);
    private static readonly Color Gold = new Color(1f, 0.80f, 0.32f);

    /// <summary>Holt die Schriften des Spiels (TauSans) aus dem Hauptmenü. Läuft in Update, nicht in OnGUI.</summary>
    private void TryLoadFonts()
    {
        if (_fontsTried || !S.GameFont.Value) return;
        _fontsTried = true;
        try
        {
            var fontBtn = _button ?? _pause.Button ?? EndMenuButton.Button;
            if (fontBtn != null)
            {
                var t = fontBtn.GetComponentInChildren<TMP_Text>(true);
                try { _titleFont = t?.font?.sourceFontFile; } catch { }
            }
            if (_menu != null)
            {
                try { _bodyFont = _menu.m_CustomPhrase?.font?.sourceFontFile; } catch { }
                if (_bodyFont == null) { try { _bodyFont = _menu._gameVersionTxt?.font?.sourceFontFile; } catch { } }
            }
            if (_titleFont == null || _bodyFont == null)
            {
                // Notfall: nach Namen unter allen geladenen Schriften suchen
                var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<Font>());
                foreach (var o in all)
                {
                    var f = o.TryCast<Font>();
                    if (f == null) continue;
                    if (f.name.IndexOf("TauSans", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (_titleFont == null) _titleFont = f;
                        if (_bodyFont == null) _bodyFont = f;
                    }
                }
            }
            if (_bodyFont == null) _bodyFont = _titleFont;
            if (_titleFont == null) _titleFont = _bodyFont;
            Plugin.Logger.LogInfo("Schrift der Statistik: " + (_titleFont != null ? _titleFont.name : "Standard") + " / " + (_bodyFont != null ? _bodyFont.name : "Standard"));
            _title = null; // Stile neu anlegen
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Spielschrift nicht gefunden: " + e.Message); }
    }

    private GUIStyle Make(int size, TextAnchor anchor, bool title, bool bold = false)
    {
        var st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, clipping = TextClipping.Clip, richText = true, wordWrap = false };
        var f = title ? _titleFont : _bodyFont;
        if (f != null) st.font = f;
        else if (bold) st.fontStyle = FontStyle.Bold;
        st.normal.textColor = Color.white; // Farbe kommt über GUI.color (für Textschatten)
        return st;
    }

    private GUIStyle _caption, _value, _zelle, _name, _pipNum;

    private void Styles(float scale)
    {
        if (_white == null) _white = Texture2D.whiteTexture;
        if (_stylesScale == scale && _title != null) return;
        _stylesScale = scale;
        _title = Make(48, TextAnchor.MiddleCenter, true, true);
        _h = Make(24, TextAnchor.MiddleLeft, true, true);
        _name = Make(27, TextAnchor.MiddleLeft, true, true);
        _label = Make(20, TextAnchor.MiddleLeft, false);
        _labelRight = Make(21, TextAnchor.MiddleRight, true, true);
        _small = Make(17, TextAnchor.MiddleLeft, false);
        _big = Make(38, TextAnchor.MiddleCenter, true, true);
        _caption = Make(17, TextAnchor.MiddleCenter, false);
        _value = Make(20, TextAnchor.MiddleCenter, true, true);
        _zelle = Make(21, TextAnchor.MiddleCenter, true, true); // Werte der Rangliste, so groß wie die auf den Karten
        _btn = Make(26, TextAnchor.MiddleLeft, true, true);
        _fontBtn = Make(18, TextAnchor.MiddleCenter, true, true);
        _pipNum = Make(12, TextAnchor.MiddleCenter, true, true);
        _pipNum.clipping = TextClipping.Overflow;
    }

    public void OnGUI()
    {
        if (!_open) return;

        // Die Seite füllt das Spielfenster so weit wie möglich, alle 9 Könige bleiben ohne Scrollen sichtbar.
        // A– / A+ ändern nur die Schrift; zu breiter Text wird in seinem Feld passend verkleinert.
        float s = Mathf.Min(Screen.width / 1800f, Screen.height / 1050f) * Mathf.Clamp(S.Scale.Value, 0.5f, 2f);
        s = Mathf.Min(s, Screen.width / 760f); // Seite nie schmaler als 760 Einheiten, sonst passt der Kopf nicht mehr
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        Styles(s);

        // Abdunkeln (ganzer Bildschirm)
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.03f, 0.04f, 0.78f));

        float vw = Screen.width / s, vh = Screen.height / s;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

        float pw = Mathf.Min(1760f, vw - 40f);
        bool narrow = pw < 1500f;
        int cols = pw >= 1700f ? 3 : pw >= 1100f ? 2 : 1;
        bool stackSwitches = narrow && pw < 804f;
        int sumPerRow = pw < 1100f ? 2 : narrow ? 3 : 6;
        int sumRows = (6 + sumPerRow - 1) / sumPerRow;
        float tabsH = narrow ? 38f : 0f; // schmale Seite: Umschalter in eigener Zeile unter dem Titel
        float headH = !narrow ? 96f : _seite != Seite.Uebersicht ? 190f : (stackSwitches ? 284f : 236f) + tabsH;
        float sumH = sumRows * 84f + (sumRows - 1) * 14f;
        float footH = (narrow ? 70f : 42f) + LegendH;
        float gap = 18f;
        int cardRows = Mathf.Max(1, (_rows.Count + cols - 1) / cols);
        float cardsY = headH + sumH + 16f;
        // Kartenhöhe: mindestens wie bisher, bei höherem Fenster (z. B. 16:10) wachsen die Karten mit
        float ch = Mathf.Clamp((vh - 40f - cardsY - footH - (cardRows - 1) * gap) / cardRows, (1010f - 196f - 42f - LegendH - 2 * gap) / 3f, 330f);
        float rankFootH = narrow ? 76f : 50f;
        bool jokerSeite = _seite == Seite.Joker;
        var liste = jokerSeite ? _ranglisteMitJoker : _rangliste;
        float jokerH = jokerSeite ? JokerHoehe(narrow) + JokerAbstand : 0f; // Karte des Jokers über der Rangliste
        float rankRowH = RangZeilenHoehe(narrow, vh - 40f - headH - jokerH - rankFootH, Mathf.Max(1, liste.Count), jokerSeite ? 48f : 78f);
        float rankH = jokerH + RanglisteHoehe(narrow, rankRowH, liste.Count);
        float ph = _seite != Seite.Uebersicht ? headH + rankH + rankFootH : cardsY + cardRows * (ch + gap) - gap + footH;
        float py;
        if (ph <= vh - 40f) { _maxScroll = 0f; _scroll = 0f; py = (vh - ph) / 2f; }
        else
        {
            _maxScroll = ph - (vh - 40f);
            _scroll = Mathf.Clamp(_scroll, 0f, _maxScroll);
            py = 20f - _scroll;
        }
        var panel = new Rect((vw - pw) / 2f, py, pw, ph);
        var view = new Rect(0, 0, vw, vh);
        DrawShadow(panel, 18f, 0.6f);
        DrawBox(panel, 18f, PanelBg);
        DrawRing(panel, 18f, new Color(Mint.r, Mint.g, Mint.b, 0.35f), 2f);

        // Kopf: Zurück links (wie im Spiel), Titel mittig
        var back = new Rect(panel.x + 34, panel.y + 26, 220, 48);
        bool hoverBack = back.Contains(Event.current.mousePosition);
        DrawTriangleLeft(new Rect(back.x, back.y + 14, 14, 20), hoverBack ? Color.white : TextDim);
        ShadowLabel(new Rect(back.x + 26, back.y, back.width - 26, back.height), (Spielsprache.Deutsch ? "ZURÜCK" : "BACK"), _btn, hoverBack ? Color.white : TextDim);
        _rBack = back;

        // Schmale Seite: Titel in eigener Zeile, Farben-Knopf und Schalter darunter
        ShadowLabel(narrow ? new Rect(panel.x, panel.y + 80, pw, 60) : new Rect(panel.x, panel.y + 4, pw, 56),
            (Spielsprache.Deutsch ? "Statistik der Könige" : "Statistics of the Kings"), _title, Color.white);

        _tip = null;
        DrawTabs(new Rect(panel.x + (narrow ? pw / 2f - 210f : Mathf.Max(610f, pw / 2f - 210f)), panel.y + (narrow ? 142f : 60f), 420f, 30f));

        if (_seite != Seite.Uebersicht)
        {
            _rPipBtn = _rSwitch = _rSwitch2 = default;
            if (jokerSeite && !narrow) DrawPipBtn();
            var inhalt = new Rect(panel.x + 36, panel.y + headH, pw - 72, rankH);
            if (jokerSeite && _joker != null) DrawJoker(new Rect(inhalt.x, inhalt.y, inhalt.width, jokerH - JokerAbstand), narrow);
            DrawRangliste(new Rect(inhalt.x, inhalt.y + jokerH, inhalt.width, rankH - jokerH), liste, narrow, rankRowH);
        }
        else DrawUebersicht();

        void DrawPipBtn()
        {
            // Farbgebung der Vierecke (Klick oder Taste wechselt)
            var pipBtn = narrow ? new Rect(panel.x + 34, panel.y + 150 + tabsH, 330, 36) : new Rect(panel.x + 270, panel.y + 32, 330, 36);
            bool hoverPip = pipBtn.Contains(Event.current.mousePosition);
            DrawBox(pipBtn, 18f, new Color(1f, 1f, 1f, hoverPip ? 0.14f : 0.08f));
            DrawRing(pipBtn, 18f, new Color(Gold.r, Gold.g, Gold.b, 0.5f), 1.5f);
            for (int i = 0; i < 5; i++)
            {
                int idx = S.PipColors.Value == PipFarben.Gruppen ? new[] { 2, 8, 12, 16, 24 }[i] : i * 6;
                DrawBox(new Rect(pipBtn.x + 14 + i * 15, pipBtn.y + 11, 12, 14), 2.5f, PipColor(idx, 25));
            }
            var pipStyle = new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft };
            ShadowLabel(new Rect(pipBtn.x + 100, pipBtn.y, pipBtn.width - 110, pipBtn.height),
                (Spielsprache.Deutsch ? $"Sieg-Farben: {PipName(S.PipColors.Value)} ({S.PipKey.Value})" : $"Win colours: {PipName(S.PipColors.Value)} ({S.PipKey.Value})"), pipStyle, hoverPip ? Color.white : TextMain);
            _rPipBtn = pipBtn;
            if (hoverPip) _tip = (Spielsprache.Deutsch ? "<b>Sieg-Farben</b>\nKlick oder Taste wechselt die Farben der Vierecke beim höchsten Sieg:\n" : "<b>Win colours</b>\nClick or key switches the colours of the squares for the highest win:\n") +
                (Spielsprache.Deutsch ? "<b>Gruppen</b> (Standard): Bauer bis König rot, König II bis IX gelb, König IX II bis IX IX grün, jeweils zum Ende der Gruppe immer knalliger\n" : "<b>Groups</b> (default): difficulty 1-9 red, 10-17 yellow, 18-25 green, each getting more vivid towards the end of the group\n") +
                (Spielsprache.Deutsch ? "<b>Einfarbig</b>: alle gold\n<b>Verlauf</b>: violett, je höher die Stufe, desto heller und knalliger" : "<b>Single colour</b>: all gold\n<b>Gradient</b>: violet, the higher the level, the brighter and more vivid");
        }

        void DrawUebersicht()
        {
            DrawPipBtn();

            float swX = stackSwitches ? panel.x + 34 : panel.xMax - 420, swY = !narrow ? panel.y + 16 : stackSwitches ? panel.y + 198 + tabsH : panel.y + 146 + tabsH;
            _rSwitch = DrawSwitch(new Rect(swX, swY, 384, 34), SkullOn, _skull,
                (Spielsprache.Deutsch ? $"3 mit niedrigstem Sieg ({S.SkullKey.Value})" : $"3 with lowest win ({S.SkullKey.Value})"));
            _rSwitch2 = DrawSwitch(new Rect(swX, swY + 38, 384, 34), TimeOn, _hourglass,
                (Spielsprache.Deutsch ? $"3 mit wenigster Spielzeit ({S.TimeKey.Value})" : $"3 with least play time ({S.TimeKey.Value})"));

            // Gesamtzeile
            DrawSummary(new Rect(panel.x + 36, panel.y + headH, pw - 72, sumH), sumPerRow);

            // Karten (3, 2 oder 1 Spalte, je nach Platz)
            float gx = panel.x + 36, gy = panel.y + cardsY;
            float cw = (pw - 72 - (cols - 1) * gap) / cols;

            int maxRuns = 1, maxSeconds = 1;
            float maxLevel = 1f;
            int maxBestYears = 1;
            foreach (var r in _rows)
            {
                maxRuns = Math.Max(maxRuns, r.Runs);
                maxSeconds = Math.Max(maxSeconds, r.Seconds);
                maxLevel = Mathf.Max(maxLevel, r.Level + r.LevelProgress);
                maxBestYears = Math.Max(maxBestYears, r.BestYears);
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                int col = i % cols, row = i / cols;
                var rect = new Rect(gx + col * (cw + gap), gy + row * (ch + gap), cw, ch);
                DrawCard(rect, _rows[i], maxRuns, maxSeconds, maxLevel, maxBestYears);
            }
            DrawLegend(new Rect(panel.x + 40, panel.yMax - footH + 4, pw - 80, LegendH - 4));
        }

        // Schriftgröße: Schrift [A−] 100 % [A+] rechts unten
        {
            // breit: rechts unten in der Fußzeile; schmal: oben rechts neben ZURÜCK
            float bh = 30f, bw = 46f, fy = narrow ? panel.y + 35f : panel.yMax - 39f;
            _rFontPlus = new Rect(panel.xMax - 40 - bw, fy, bw, bh);
            var pctR = new Rect(_rFontPlus.x - 74, fy, 74, bh);
            _rFontMinus = new Rect(pctR.x - bw, fy, bw, bh);
            var capR = new Rect(_rFontMinus.x - 110, fy, 104, bh);
            var mpos = Event.current.mousePosition;
            foreach (var (fr, t) in new[] { (_rFontMinus, "A–"), (_rFontPlus, "A+") })
            {
                bool hov = fr.Contains(mpos);
                DrawBox(fr, 8f, new Color(1f, 1f, 1f, hov ? 0.16f : 0.08f));
                DrawRing(fr, 8f, new Color(Mint.r, Mint.g, Mint.b, hov ? 0.9f : 0.45f), 1.5f);
                ShadowLabel(fr, t, _fontBtn, hov ? Color.white : TextMain);
            }
            ShadowLabel(pctR, Schrift.Prozent, _fontBtn, TextMain);
            ShadowLabel(capR, (Spielsprache.Deutsch ? "Schrift" : "Text"), _labelRight, TextDim);
            if (_rFontMinus.Contains(mpos) || _rFontPlus.Contains(mpos))
                _tip = (Spielsprache.Deutsch ? "<b>Schriftgröße</b>\nA– und A+ vergrößern oder verkleinern diese Seite samt Schrift in 10-%-Schritten. Grundlage ist immer die Größe des Spielfensters. Passt die Seite nicht mehr, rücken die Karten in weniger Spalten und die Seite lässt sich mit dem Mausrad scrollen. Wird gespeichert." : "<b>Text size</b>\nA– and A+ enlarge or shrink this page including its text in 10 % steps. It is always based on the size of the game window. If the page no longer fits, the cards move into fewer columns and the page can be scrolled with the mouse wheel. Saved.");
        }

        if (_seite != Seite.Uebersicht)
        {
            string zu = (Spielsprache.Deutsch ? "Schließen: " : "Close: ") + S.ToggleKey.Value + (Spielsprache.Deutsch ? ", Zurück oder Klick daneben" : ", Back or click outside");
            string stern = jokerSeite
                ? (Spielsprache.Deutsch ? "* Zählt die Mod selbst, beim Joker ab Version 1.20, Jahre nur aus beendeten Durchgängen     Balken: im Vergleich zum besten König" : "* Counted by the mod itself, for the Joker since version 1.20, years from finished runs only     Bars: compared to the best king")
                : (Spielsprache.Deutsch ? "* Zählt die Mod selbst: das Jahr ab ihrer ersten Installation aus beendeten Durchgängen, die übrigen Werte ab Version 1.19" : "* Counted by the mod itself: the year since its first installation from finished runs, the other values since version 1.19");
            if (narrow)
            {
                ShadowLabel(new Rect(panel.x + 40, panel.yMax - 68, pw - 80, 30), stern, _small, TextDim);
                ShadowLabel(new Rect(panel.x + 40, panel.yMax - 38, pw - 80, 30), zu + (_maxScroll > 0f ? (Spielsprache.Deutsch ? "     Mausrad: scrollen" : "     Mouse wheel: scroll") : ""), _small, TextDim);
            }
            else ShadowLabel(new Rect(panel.x + 40, panel.yMax - 40, pw - 80 - 300, 32), stern + "     " + zu, _small, TextDim);
        }
        else if (narrow)
        {
            ShadowLabel(new Rect(panel.x + 40, panel.yMax - 66, pw - 80, 30),
                (Spielsprache.Deutsch ? "* Nur beendete Durchgänge, je König ab der ersten Installation der Mod gezählt     Balken: im Vergleich zum besten König" : "* Finished runs only, counted per king since the first installation of the mod     Bars: compared to the best king"), _small, TextDim);
            ShadowLabel(new Rect(panel.x + 40, panel.yMax - 36, pw - 80, 30),
                (Spielsprache.Deutsch ? $"Schließen: {S.ToggleKey.Value}, Zurück oder Klick daneben" : $"Close: {S.ToggleKey.Value}, Back or click outside") + (_maxScroll > 0f ? (Spielsprache.Deutsch ? "     Mausrad: scrollen" : "     Mouse wheel: scroll") : ""), _small, TextDim);
        }
        else
            ShadowLabel(new Rect(panel.x + 40, panel.yMax - 40, pw - 80 - 300, 32),
                (Spielsprache.Deutsch ? $"* Nur beendete Durchgänge, je König ab der ersten Installation der Mod gezählt     Balken: im Vergleich zum besten König     Schließen: {S.ToggleKey.Value}, Zurück oder Klick daneben" : $"* Finished runs only, counted per king since the first installation of the mod     Bars: compared to the best king     Close: {S.ToggleKey.Value}, Back or click outside"),
                _small, TextDim);

        // Klick außerhalb schließt
        if (_rSwitch.Contains(Event.current.mousePosition)) _tip = SkullTip(0, 0);
        else if (_rSwitch2.Contains(Event.current.mousePosition)) _tip = TimeTip(0, 0);
        if (_tip != null)
        {
            var vis = Rect.MinMaxRect(Mathf.Max(panel.xMin, 0f), Mathf.Max(panel.yMin, 0f), Mathf.Min(panel.xMax, vw), Mathf.Min(panel.yMax, vh));
            DrawTooltip(_tip, Event.current.mousePosition, vis);
        }

        _rPanel = panel;
        _guiScale = s;
        _rectsValid = true;
        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown) ev.Use(); // Klicks nicht an das Menü dahinter weitergeben

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    private Rect _rBack, _rSwitch, _rSwitch2, _rPanel, _rFontMinus, _rFontPlus;
    private GUIStyle _fontBtn;

    private Rect DrawSwitch(Rect sw, bool on, Texture2D icon, string text)
    {
        bool hover = sw.Contains(Event.current.mousePosition);
        var track = new Rect(sw.xMax - 62, sw.y + 4, 62, 26);
        DrawBox(track, 13f, on ? Gold : new Color(1f, 1f, 1f, 0.15f));
        DrawRing(track, 13f, new Color(0f, 0f, 0f, 0.5f), 1.5f);
        var knob = new Rect(on ? track.xMax - 24 : track.x + 2, track.y + 2, 22, 22);
        DrawBox(knob, 11f, on ? new Color(0.18f, 0.12f, 0.02f) : TextDim);
        if (icon != null)
        {
            var oc = GUI.color; GUI.color = on ? Color.white : TextDim;
            GUI.DrawTexture(new Rect(track.x - 34, sw.y + 5, 24, 24), icon, ScaleMode.ScaleToFit, true);
            GUI.color = oc;
        }
        var st = new GUIStyle(_label) { alignment = TextAnchor.MiddleRight };
        ShadowLabel(new Rect(sw.x, sw.y, sw.width - 62 - 44, sw.height), text, st, hover ? Color.white : TextMain);
        return sw;
    }
    private float _guiScale = 1f;
    private bool _rectsValid;

    /// <summary>
    /// Mausklicks über Unitys Input auswerten (in Update), unabhängig von den OnGUI-Ereignissen.
    /// Die Rechtecke stammen aus dem letzten OnGUI, in den Koordinaten der skalierten Seite.
    /// </summary>
    private void HandleClick()
    {
        var mp = UnityEngine.Input.mousePosition;
        var p = new Vector2(mp.x / _guiScale, (Screen.height - mp.y) / _guiScale);
        if (_rFontMinus.Contains(p) || _rFontPlus.Contains(p))
        {
            if (Schrift.Aendern(_rFontPlus.Contains(p) ? 1 : -1)) Plugin.Logger.LogInfo("Schriftgröße Statistik: " + Schrift.Prozent);
            return;
        }
        for (int i = 0; i < _rTabs.Length; i++)
            if (_rTabs[i].Contains(p)) { SeiteWechseln((Seite)i); return; }
        if (_rSwitch.Contains(p)) { ToggleSkull(); return; }
        if (_rSwitch2.Contains(p)) { ToggleTime(); return; }
        if (_rPipBtn.Contains(p)) { CyclePipColors(); return; }
        if (_rBack.Contains(p)) { Plugin.Logger.LogInfo("Statistik: Zurück geklickt."); Close(); return; }
        if (!_rPanel.Contains(p)) { Plugin.Logger.LogInfo("Statistik: Klick neben die Seite, schließe."); Close(); }
    }

    private Rect _rPipBtn;

    private void CyclePipColors()
    {
        S.PipColors.Value = (PipFarben)(((int)S.PipColors.Value + 1) % 3);
        Plugin.Logger.LogInfo("Sieg-Farben: " + S.PipColors.Value);
    }

    private static string PipName(PipFarben f) => f switch
    {
        PipFarben.Verlauf => (Spielsprache.Deutsch ? "Verlauf" : "Gradient"),
        PipFarben.Gruppen => (Spielsprache.Deutsch ? "Gruppen" : "Groups"),
        _ => (Spielsprache.Deutsch ? "Einfarbig" : "Single colour"),
    };

    /// <summary>Farbe eines gewonnenen Vierecks (i = 0..24) je nach gewählter Farbgebung.</summary>
    private Color PipColor(int i, int count)
    {
        switch (S.PipColors.Value)
        {
            case PipFarben.Verlauf:
            {
                float t = count > 1 ? (float)i / (count - 1) : 1f;
                return Color.Lerp(new Color(0.30f, 0.14f, 0.42f), new Color(1f, 0.32f, 1f), t);
            }
            case PipFarben.Gruppen:
            {
                int start, len; Color dark, bright;
                if (i < 9) { start = 0; len = 9; dark = new Color(0.40f, 0.07f, 0.06f); bright = new Color(1f, 0.15f, 0.10f); }
                else if (i < 17) { start = 9; len = 8; dark = new Color(0.42f, 0.33f, 0.05f); bright = new Color(1f, 0.92f, 0.10f); }
                else { start = 17; len = 8; dark = new Color(0.08f, 0.32f, 0.08f); bright = new Color(0.25f, 1f, 0.20f); }
                float t = len > 1 ? (float)(i - start) / (len - 1) : 1f;
                return Color.Lerp(dark, bright, t);
            }
            default:
                return Gold;
        }
    }

    private static Color NumberColorOn(Color bg)
    {
        float lum = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
        return lum > 0.55f ? new Color(0.12f, 0.08f, 0.02f, 1f) : new Color(1f, 1f, 1f, 0.95f);
    }

    private void ToggleTime()
    {
        if (_noData) _timeNoData = !_timeNoData; else S.MarkTime.Value = !S.MarkTime.Value;
        Plugin.Logger.LogInfo("Sanduhr-Markierung: " + (TimeOn ? "an" : "aus"));
    }

    private void ToggleSkull()
    {
        if (_noData) _skullNoData = !_skullNoData; else S.MarkWorst.Value = !S.MarkWorst.Value;
        Plugin.Logger.LogInfo("Totenkopf-Markierung: " + (SkullOn ? "an" : "aus"));
    }

    /// <summary>
    /// Klick selbst auswerten (wie in der Ablage-Mod). GUI.Button reagiert im Spiel nicht zuverlässig.
    /// </summary>
    private static bool Clicked(Rect r)
    {
        var e = Event.current;
        if (e == null || e.type != EventType.MouseDown || e.button != 0) return false;
        if (!r.Contains(e.mousePosition)) return false;
        e.Use();
        return true;
    }

    private static string JahreHinweis => Spielsprache.Deutsch
        ? "<b>Meiste Jahre</b>\nEs zählen nur beendete Durchgänge. Ein pausierter oder geparkter Durchgang kommt erst dazu, wenn er zu Ende ist."
        : "<b>Most years</b>\nOnly finished runs count. A paused or parked run is added once it has ended.";

    private void DrawSummary(Rect r, int perRow)
    {
        int runs = 0, secs = 0, wonKings = 0;
        foreach (var k in _rows)
        {
            runs += k.Runs; secs += k.Seconds;
            if (k.BestDifficultyIndex >= 0) wonKings++;
        }
        string[] vals =
        {
            runs.ToString("N0", Zahlen),
            _bestYears > 0 ? _bestYears.ToString("N0", Zahlen) : "–",
            FormatTime(secs),
            $"{wonKings} / {_rows.Count}",
            _universalTotal > 0 ? $"{_universalUnlocked} / {_universalTotal}" : _universalUnlocked.ToString(),
            _regenbogenAlle > 0 ? $"{_regenbogenFrei} / {_regenbogenAlle}" : _regenbogenFrei.ToString(),
        };
        string[] caps = { (Spielsprache.Deutsch ? "DURCHGÄNGE GESAMT" : "TOTAL RUNS"), (Spielsprache.Deutsch ? "MEISTE JAHRE IN EINEM DURCHGANG *" : "MOST YEARS IN ONE RUN *"), (Spielsprache.Deutsch ? "SPIELZEIT GESAMT" : "TOTAL PLAY TIME"), (Spielsprache.Deutsch ? "KÖNIGE MIT SIEG" : "KINGS WITH A WIN"), (Spielsprache.Deutsch ? "UNIVERSELLE FÄHIGKEITEN" : "UNIVERSAL PERKS"), (Spielsprache.Deutsch ? "REGENBOGENFÄHIGKEITEN" : "RAINBOW PERKS") };
        float gap = 14f;
        perRow = Mathf.Clamp(perRow, 1, vals.Length);
        float w = (r.width - gap * (perRow - 1)) / perRow;
        for (int i = 0; i < vals.Length; i++)
        {
            int row = i / perRow, col = i % perRow;
            int inRow = Mathf.Min(perRow, vals.Length - row * perRow);
            float x0 = r.x + (r.width - (inRow * w + (inRow - 1) * gap)) / 2f; // letzte Zeile mittig
            var c = new Rect(x0 + col * (w + gap), r.y + row * (84f + gap), w, 84f);
            DrawBox(c, 12f, new Color(1f, 1f, 1f, 0.06f));
            DrawRing(c, 12f, new Color(Mint.r, Mint.g, Mint.b, 0.25f), 1.5f);
            ShadowLabel(new Rect(c.x, c.y + 4, c.width, 46), vals[i], _big, Color.white);
            ShadowLabel(new Rect(c.x + 8, c.y + 50, c.width - 16, 26), caps[i], _caption, TextDim);
            if (i == 1) TippFuer(c, JahreHinweis);
        }
    }

    private void DrawCard(Rect r, KingRow k, int maxRuns, int maxSeconds, float maxLevel, int maxBestYears)
    {
        var accent = k.Color;
        var dark = new Color(accent.r * 0.16f + 0.03f, accent.g * 0.16f + 0.04f, accent.b * 0.16f + 0.05f, 0.97f);
        DrawShadow(r, 14f, 0.45f);
        DrawBox(r, 14f, dark);
        DrawRing(r, 14f, new Color(accent.r, accent.g, accent.b, 0.55f), 2f);

        // Gesicht
        float face = 96f;
        var fr = new Rect(r.x + 16, r.y + 16, face, face);
        DrawBox(fr, 10f, new Color(0f, 0f, 0f, 0.35f));
        if (k.Face != null)
        {
            var old = GUI.color;
            GUI.color = k.Unlocked && !k.FehltInDemo ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
            GUI.DrawTexture(fr, k.Face, ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }
        DrawRing(fr, 10f, accent, 2.5f);

        // Name als farbiges Schild (wie die Kopfzeilen der Ablage)
        float tx = fr.xMax + 16, tw = r.xMax - tx - 16;
        var pill = new Rect(tx, r.y + 16, tw, 36);
        DrawBox(pill, 18f, accent);
        string upper = k.Name.ToUpperInvariant();
        bool showSkull = k.Worst && SkullOn && _skull != null;
        bool showTime = k.LeastTime && TimeOn && _hourglass != null;
        if (!showSkull && !showTime)
            ShadowLabel(new Rect(pill.x + 14, pill.y, pill.width - 28, pill.height), upper, _name, Color.white);
        if (showSkull || showTime)
        {
            // Größe nach Rang: Platz 1 am größten, Platz 4 am kleinsten
            float skS = showSkull ? IconSize(k.WorstRank, k.WorstTie) : 0f;
            float hgS = showTime ? IconSize(k.LeastTimeRank, k.LeastTimeTie) : 0f;
            string num = showSkull ? $"({k.BestDifficultyIndex + 1})" : "";
            float numW = showSkull ? TextW(_name, num) + 4 : 0f;
            float iconsW = (showSkull ? skS + 4 + numW : 0) + (showTime ? hgS + 4 : 0);
            float nameW = Mathf.Min(TextW(_name, upper), pill.width - 28 - 10 - iconsW);
            ShadowLabel(new Rect(pill.x + 14, pill.y, nameW + 2, pill.height), upper, _name, Color.white);
            float x = pill.x + 14 + nameW + 10;
            float cy = pill.center.y;
            if (showSkull)
            {
                var skR = new Rect(x, cy - skS / 2f, skS, skS);
                DrawIcon(skR, _skull, RankColor(k.WorstRank, k.WorstTie));
                if (skR.Contains(Event.current.mousePosition)) _tip = SkullTip(k.WorstRank, k.WorstTie);
                ShadowLabel(new Rect(x + skS + 4, pill.y, numW, pill.height), num, _name, Color.white);
                x += skS + 4 + numW;
            }
            if (showTime)
            {
                var hgR = new Rect(x, cy - hgS / 2f, hgS, hgS);
                DrawIcon(hgR, _hourglass, RankColor(k.LeastTimeRank, k.LeastTimeTie));
                if (hgR.Contains(Event.current.mousePosition)) _tip = TimeTip(k.LeastTimeRank, k.LeastTimeTie);
            }
        }

        // Stufe: Balken mit Text in der Mitte, wie in der Königsauswahl
        // Großer Balken: Stufe im Vergleich zum König mit der höchsten Stufe.
        // Schmaler Streifen darunter: Fortschritt bis zur nächsten Stufe (wie in der Königsauswahl).
        var lb = new Rect(tx, r.y + 58, tw, 24);
        float rel = Mathf.Clamp01((k.Level + k.LevelProgress) / maxLevel);
        DrawBox(lb, 8f, new Color(0f, 0f, 0f, 0.45f));
        if (rel > 0f)
            DrawBox(new Rect(lb.x, lb.y, Mathf.Max(lb.height, lb.width * rel), lb.height), 8f, Lighten(accent));
        DrawRing(lb, 8f, new Color(0f, 0f, 0f, 0.5f), 1.5f);
        if (k.Unlocked && k.XpToNext >= 0)
        {
            float nbW = tw * 0.38f;
            var nb = new Rect(tx, lb.yMax + 7, nbW, 8);
            DrawBox(nb, 3f, new Color(1f, 1f, 1f, 0.12f));
            if (k.LevelProgress > 0f) DrawBox(new Rect(nb.x, nb.y, Mathf.Max(nb.height, nb.width * k.LevelProgress), nb.height), 3f, Gold);
            ShadowLabel(new Rect(nb.xMax + 10, lb.yMax + 1, tw - nbW - 10, 20),
                (Spielsprache.Deutsch ? $"noch <color=#FFCC52>{k.XpToNext.ToString("N0", Zahlen)} XP</color> bis Stufe {k.Level + 1}" : $"<color=#FFCC52>{k.XpToNext.ToString("N0", Zahlen)} XP</color> to level {k.Level + 1}"), _small, TextDim);
        }
        var lvlStyle = new GUIStyle(_value) { alignment = TextAnchor.MiddleCenter };
        ShadowLabel(lb, k.FehltInDemo ? (Spielsprache.Deutsch ? "Nicht in der Demo" : "Not in the demo") : !k.Unlocked ? (Spielsprache.Deutsch ? "Nicht freigeschaltet" : "Not unlocked") : k.IstJoker ? (Spielsprache.Deutsch ? "Ohne Stufe" : "No level") : (Spielsprache.Deutsch ? $"Stufe {k.Level}" : $"Level {k.Level}"), lvlStyle, Color.white);

        // Höchster Sieg und Vierecke
        float dy = r.y + 102;
        ShadowLabel(new Rect(tx, dy, tw, 24),
            k.BestDifficultyIndex >= 0
                ? (Spielsprache.Deutsch ? $"Höchster Sieg: <color=#FFCC52>{k.BestDifficultyName} ({k.BestDifficultyIndex + 1})</color>" : $"Highest win: <color=#FFCC52>{k.BestDifficultyName} ({k.BestDifficultyIndex + 1})</color>") +
                  (k.BestDifficultyYears > 0 ? (Spielsprache.Deutsch ? $" ({k.BestDifficultyYears} Jahre*)" : $" ({k.BestDifficultyYears} years*)") : (Spielsprache.Deutsch ? " (– Jahre*)" : " (– years*)"))
                : (Spielsprache.Deutsch ? "Höchster Sieg: noch keiner" : "Highest win: none yet"),
            _label, TextMain);
        if (k.DifficultyCount > 0)
        {
            // Über die ganze Kartenbreite, damit die Nummern hineinpassen.
            // Gruppen: Bauer bis König (1-9), König II bis IX (10-17), König IX II bis IX IX (18-25)
            float px = r.x + 16, pw2 = r.width - 32;
            float pg = 2f, groupGap = 8f;
            int groups = (k.DifficultyCount > 9 ? 1 : 0) + (k.DifficultyCount > 17 ? 1 : 0);
            float pip = Mathf.Clamp((pw2 - pg * (k.DifficultyCount - 1) - groupGap * groups) / k.DifficultyCount, 6f, 30f);
            for (int i = 0; i < k.DifficultyCount; i++)
            {
                float extra = (i >= 9 ? groupGap : 0f) + (i >= 17 ? groupGap : 0f);
                var pr = new Rect(px + i * (pip + pg) + extra, r.y + 128, pip, 18f);
                bool won = i <= k.BestDifficultyIndex;
                var bg = won ? PipColor(i, k.DifficultyCount) : new Color(1f, 1f, 1f, 0.12f);
                DrawBox(pr, 3f, bg);
                var c = won ? NumberColorOn(bg) : new Color(1f, 1f, 1f, 0.55f);
                var old = GUI.color; GUI.color = c;
                GUI.Label(pr, (i + 1).ToString(), _pipNum);
                GUI.color = old;
            }
        }

        // Werte mit Balken
        float y = r.y + 150;
        float lineH = Mathf.Max(18f, (r.height - 150 - 4) / 4f);
        float lx = r.x + 18, lw = r.width - 36;
        Stat(new Rect(lx, y, lw, lineH), (Spielsprache.Deutsch ? "Durchgänge" : "Runs"), k.Runs.ToString("N0", Zahlen), (float)k.Runs / maxRuns, accent); y += lineH;
        Stat(new Rect(lx, y, lw, lineH), (Spielsprache.Deutsch ? "Meiste Jahre *" : "Most years *"), JahreMitGrad(k.BestYears, k.BestYearsDifficulty), (float)k.BestYears / maxBestYears, accent);
        TippFuer(new Rect(lx, y, lw, lineH), JahreHinweis); y += lineH;
        string perks = FaehigkeitenText(k);
        if (k.IstJoker)
        {
            TippFuer(lb, StufenTipp(k));
            TippFuer(new Rect(lx, y, lw, lineH), FaehigkeitenTipp(k));
        }
        Stat(new Rect(lx, y, lw, lineH), k.IstJoker ? (Spielsprache.Deutsch ? "Fähigkeiten" : "Perks") : (Spielsprache.Deutsch ? "Eigene Fähigkeiten" : "Own perks"), perks, k.PerksTotal > 0 && !k.IstJoker ? (float)k.PerksUnlocked / k.PerksTotal : -1f, accent); y += lineH;
        Stat(new Rect(lx, y, lw, lineH), (Spielsprache.Deutsch ? "Spielzeit" : "Play time"), FormatTime(k.Seconds), (float)k.Seconds / maxSeconds, accent);

        // In der Demo fehlende Könige: ganze Karte ausgrauen und Hinweis zeigen
        if (k.FehltInDemo)
        {
            DrawBox(r, 14f, new Color(0.08f, 0.08f, 0.09f, 0.78f));
            float hy = r.y + r.height * 0.5f - 34f;
            var big = new GUIStyle(_value) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var sm = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var box = new Rect(r.x + 24, hy - 6, r.width - 48, 80);
            DrawBox(box, 10f, new Color(0f, 0f, 0f, 0.55f));
            DrawRing(box, 10f, new Color(1f, 1f, 1f, 0.25f), 1.5f);
            ShadowLabel(new Rect(box.x + 8, box.y + 6, box.width - 16, 32), (Spielsprache.Deutsch ? "FEHLT IN DER DEMO" : "MISSING IN THE DEMO"), big, Color.white);
            ShadowLabel(new Rect(box.x + 8, box.y + 38, box.width - 16, 34), (Spielsprache.Deutsch ? "Diesen König gibt es nur in der Vollversion." : "This king is only available in the full version."), sm, TextDim);
        }
    }

    private void Stat(Rect r, string name, string value, float fill, Color accent)
    {
        float nameW = r.width * 0.38f, valW = r.width * 0.34f;
        // Höhere Zeilen (größeres Fenster) bekommen größere Schrift
        int ls = Mathf.Clamp(Mathf.RoundToInt(r.height * 0.8f), _label.fontSize, 28);
        int vs = Mathf.Clamp(Mathf.RoundToInt(r.height * 0.84f), _labelRight.fontSize, 29);
        int oldL = _label.fontSize, oldV = _labelRight.fontSize;
        _label.fontSize = ls; _labelRight.fontSize = vs;
        try
        {
            ShadowLabel(new Rect(r.x, r.y, nameW, r.height), name, _label, TextDim);
            if (fill >= 0f) Bar(new Rect(r.x + nameW, r.y + r.height / 2f - 6, r.width - nameW - valW - 10, 12), fill, accent);
            ShadowLabel(new Rect(r.xMax - valW, r.y, valW, r.height), value, _labelRight, Color.white);
        }
        finally { _label.fontSize = oldL; _labelRight.fontSize = oldV; }
    }

    private void Bar(Rect r, float v, Color c)
    {
        DrawBox(r, 6f, new Color(0f, 0f, 0f, 0.4f));
        v = Mathf.Clamp01(v);
        if (v > 0f) DrawBox(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * v), r.height), 6f, c);
    }

    private void Fill(Rect r, Color c)
    {
        GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, c, 0f, 0f);
    }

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
    private void DrawShadow(Rect r, float radius, float strength)
    {
        const int layers = 6;
        const float step = 2f;
        var off = new Vector2(2f, 5f);
        for (int i = layers; i >= 1; i--)
        {
            float g = i * step;
            var sr = new Rect(r.x - g + off.x, r.y - g + off.y, r.width + 2 * g, r.height + 2 * g);
            DrawBox(sr, radius + g, new Color(0f, 0f, 0f, strength / layers * 0.9f));
        }
    }

    /// <summary>Kleines Dreieck nach links aus schmalen Streifen (wie der Zurück-Pfeil im Spiel).</summary>
    private void DrawTriangleLeft(Rect r, Color c)
    {
        int steps = 10;
        float sw = r.width / steps;
        for (int i = 0; i < steps; i++)
        {
            float h = r.height * (i + 1) / steps;
            Fill(new Rect(r.x + i * sw, r.center.y - h / 2f, sw + 0.5f, h), c);
        }
    }

    private string _tip;

    private const string ColorInfo =
        "Größe und Farbe zeigen den Platz: <color=#F2382E>rot und groß</color> = Platz 1 (am schwächsten), " +
        "<color=#FFD138>gelb und mittel</color> = Platz 2, <color=#59D959>grün und klein</color> = Platz 3, <color=#A8A8AD>grau und mittel</color> = Gleichstand: zwei oder mehr Könige schneiden identisch ab.";

    private static string SkullTip(int rank, int tie) =>
        (tie > 1 ? (Spielsprache.Deutsch ? $"<b>Totenkopf, Gleichstand auf Platz {rank}</b> ({tie} Könige schneiden identisch ab)\n" : $"<b>Skull, tie for rank {rank}</b> ({tie} kings did exactly the same)\n") : rank > 0 ? (Spielsprache.Deutsch ? $"<b>Totenkopf, Platz {rank} von 3</b>\n" : $"<b>Skull, rank {rank} of 3</b>\n") : (Spielsprache.Deutsch ? "<b>Totenkopf</b>\n" : "<b>Skull</b>\n")) +
        (Spielsprache.Deutsch ? "Markiert die drei schwächsten Könige. Reihenfolge:\n" : "Marks the three weakest kings. Order:\n") +
        (Spielsprache.Deutsch ? "1. niedrigster höchster Sieg (kein Sieg = am niedrigsten)\n" : "1. lowest highest win (no win = lowest)\n") +
        (Spielsprache.Deutsch ? "2. bei gleichem Sieg: weniger Jahre auf genau diesem Schwierigkeitsgrad*\n" : "2. with the same win: fewer years on exactly this difficulty*\n") +
        (Spielsprache.Deutsch ? "3. ohne Jahreswert: schwächer als Könige mit Jahreswert, untereinander zählt dann weniger Spielzeit\n" : "3. without a years value: weaker than kings with a years value, among them less play time counts\n") +
        (Spielsprache.Deutsch ? "Die Zahl in Klammern ist die Nummer des höchsten Siegs (0 = noch keiner).\n" : "The number in brackets is the number of the highest win (0 = none yet).\n") + ColorInfo;

    private static string TimeTip(int rank, int tie) =>
        (tie > 1 ? (Spielsprache.Deutsch ? $"<b>Sanduhr, Gleichstand auf Platz {rank}</b> ({tie} Könige schneiden identisch ab)\n" : $"<b>Hourglass, tie for rank {rank}</b> ({tie} kings did exactly the same)\n") : rank > 0 ? (Spielsprache.Deutsch ? $"<b>Sanduhr, Platz {rank} von 3</b>\n" : $"<b>Hourglass, rank {rank} of 3</b>\n") : (Spielsprache.Deutsch ? "<b>Sanduhr</b>\n" : "<b>Hourglass</b>\n")) +
        (Spielsprache.Deutsch ? "Markiert die drei Könige mit der wenigsten Spielzeit. Bei gleicher Spielzeit kommt zuerst der mit dem niedrigeren höchsten Sieg.\n" : "Marks the three kings with the least play time. With equal play time, the one with the lower highest win comes first.\n") +
        ColorInfo;

    private void DrawTooltip(string text, Vector2 mouse, Rect panel)
    {
        var st = new GUIStyle(_small) { wordWrap = true, alignment = TextAnchor.UpperLeft, richText = true };
        float w = Mathf.Min(520f * Schrift.Nutzer, panel.width - 16f);
        // Höhe bei der eingestellten Schriftgröße messen (gezeichnet wird in ShadowLabel genauso groß)
        var mess = new GUIStyle(st) { fontSize = Mathf.RoundToInt(Mathf.Max(st.fontSize, Schrift.MinGrund) * Schrift.Nutzer) };
        float h = mess.CalcHeight(new GUIContent(text), w - 28) + 24;
        var r = new Rect(mouse.x + 18, mouse.y + 18, w, h);
        if (r.xMax > panel.xMax - 8) r.x = mouse.x - w - 12;
        if (r.yMax > panel.yMax - 8) r.y = mouse.y - h - 12;
        DrawShadow(r, 10f, 0.6f);
        DrawBox(r, 10f, new Color(0.04f, 0.05f, 0.06f, 0.98f));
        DrawRing(r, 10f, new Color(Gold.r, Gold.g, Gold.b, 0.6f), 1.5f);
        ShadowLabel(new Rect(r.x + 14, r.y + 12, w - 28, h - 24), text, st, TextMain);
    }

    private const float LegendH = 30f;

    /// <summary>Stets sichtbare Legende: was Farbe und Größe von Totenkopf und Sanduhr bedeuten.</summary>
    private void DrawLegend(Rect r)
    {
        var st = new GUIStyle(_small) { alignment = TextAnchor.MiddleLeft };
        float x = r.x, cy = r.center.y;
        string head = (Spielsprache.Deutsch ? "Totenkopf / Sanduhr:" : "Skull / hourglass:");
        float hw = TextW(st, head);
        ShadowLabel(new Rect(x, r.y, hw + 4, r.height), head, st, TextDim);
        x += hw + 14;
        var items = new (float size, Color col, string txt)[]
        {
            (IconSize(1), RankColor(1), (Spielsprache.Deutsch ? "Platz 1" : "Rank 1")),
            (IconSize(2), RankColor(2), (Spielsprache.Deutsch ? "Platz 2" : "Rank 2")),
            (IconSize(3), RankColor(3), (Spielsprache.Deutsch ? "Platz 3" : "Rank 3")),
            (IconSize(0, 2), TieGrey, (Spielsprache.Deutsch ? "Gleichstand (identisch abgeschnitten)" : "Tie (exactly the same result)")),
        };
        foreach (var it in items)
        {
            float sz = Mathf.Min(it.size * 0.62f, r.height);
            if (x + 2 * sz + 8 + TextW(st, it.txt) > r.xMax) break; // sehr große Schrift: lieber kürzen als überlappen
            if (_skull != null) { DrawIcon(new Rect(x, cy - sz / 2f, sz, sz), _skull, it.col); x += sz + 2; }
            if (_hourglass != null) { DrawIcon(new Rect(x, cy - sz / 2f, sz, sz), _hourglass, it.col); x += sz; }
            x += 6;
            float tw = TextW(st, it.txt);
            ShadowLabel(new Rect(x, r.y, tw + 4, r.height), it.txt, st, TextMain);
            x += tw + 24;
        }
    }

    private static float IconSize(int rank) => rank switch { 1 => 40f, 2 => 31f, _ => 23f };
    /// <summary>Gleichstand: immer mittelgroß.</summary>
    private static float IconSize(int rank, int tie) => tie > 1 ? IconSize(2) : IconSize(rank);

    private static readonly Color TieGrey = new Color(0.66f, 0.66f, 0.68f);
    /// <summary>Gleichstand: grau, sonst nach Platz.</summary>
    private static Color RankColor(int rank, int tie) => tie > 1 ? TieGrey : RankColor(rank);

    /// <summary>Platz 1 rot, Platz 2 gelb, Platz 3 grün.</summary>
    private static Color RankColor(int rank) => rank switch
    {
        1 => new Color(0.95f, 0.22f, 0.18f),
        2 => new Color(1f, 0.82f, 0.22f),
        _ => new Color(0.35f, 0.85f, 0.35f),
    };

    private static void DrawIcon(Rect r, Texture2D tex) => DrawIcon(r, tex, Color.white);

    private static void DrawIcon(Rect r, Texture2D tex, Color tint)
    {
        var oc = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width, r.height), tex, ScaleMode.ScaleToFit, true);
        GUI.color = tint;
        GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true);
        GUI.color = oc;
    }

    /// <summary>
    /// Text mit Schatten. Die Seite wird über GUI.matrix skaliert; Text wird trotzdem in echter Bildschirmauflösung
    /// gezeichnet (scharf statt hochgezogen) und in der eingestellten Schriftgröße (Schalter A− / A+).
    /// Einzeiliger Text, der dann nicht mehr in sein Feld passt, wird so weit verkleinert, dass er passt,
    /// aber nie kleiner als ohne Schriftstufe.
    /// </summary>
    private static void ShadowLabel(Rect r, string text, GUIStyle style, Color col)
    {
        if (string.IsNullOrEmpty(text)) return;
        var m = GUI.matrix;
        float s = m.m00;
        var sr = new Rect(r.x * s + m.m03, r.y * s + m.m13, r.width * s, r.height * s);
        int baseSize = style.fontSize;
        int px = Schrift.PxIn(baseSize, s);
        int minPx = Mathf.Max(1, Mathf.RoundToInt(baseSize * s * 0.75f));
        style.fontSize = px;
        if (!style.wordWrap && px > minPx)
        {
            var size = style.CalcSize(new GUIContent(text));
            float f = Mathf.Min(1f, (sr.width + 1f) / Mathf.Max(1f, size.x), (sr.height * 1.2f) / Mathf.Max(1f, size.y));
            if (f < 1f) style.fontSize = Mathf.Max(minPx, Mathf.FloorToInt(px * f));
        }
        float o = Mathf.Max(1f, 2f * s);
        var old = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        try
        {
            GUI.color = new Color(0f, 0f, 0f, 0.7f * col.a);
            GUI.Label(new Rect(sr.x + o, sr.y + o, sr.width, sr.height), StripColor(text), style);
            GUI.color = col;
            GUI.Label(sr, text, style);
        }
        finally
        {
            GUI.matrix = m;
            GUI.color = old;
            style.fontSize = baseSize;
        }
    }

    /// <summary>Breite eines Textes in Seiten-Koordinaten bei der eingestellten Schriftgröße.</summary>
    private static float TextW(GUIStyle style, string text)
    {
        int baseSize = style.fontSize;
        style.fontSize = Mathf.RoundToInt(Mathf.Max(baseSize, Schrift.MinGrund) * Schrift.Nutzer);
        float w = style.CalcSize(new GUIContent(text)).x;
        style.fontSize = baseSize;
        return w;
    }

    private static string StripColor(string s)
    {
        if (s.IndexOf("<color", StringComparison.Ordinal) < 0) return s;
        return System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
    }

    private static Color Lighten(Color c) => Color.Lerp(c, Color.white, 0.35f);

    private static readonly NumberFormatInfo DeDe = new NumberFormatInfo
    {
        NumberDecimalSeparator = ",", NumberGroupSeparator = ".", NumberDecimalDigits = 0,
    };
    private static readonly NumberFormatInfo DeEn = new NumberFormatInfo
    {
        NumberDecimalSeparator = ".", NumberGroupSeparator = ",", NumberDecimalDigits = 0,
    };
    private static NumberFormatInfo Zahlen => Spielsprache.Deutsch ? DeDe : DeEn;

    private static string FormatTime(int seconds)
    {
        if (seconds <= 0) return "–";
        var t = TimeSpan.FromSeconds(seconds);
        int h = (int)t.TotalHours;
        return h > 0 ? $"{h} h {t.Minutes:00} min" : $"{t.Minutes} min";
    }
}
