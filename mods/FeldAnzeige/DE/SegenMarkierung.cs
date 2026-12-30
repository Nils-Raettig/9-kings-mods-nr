using System;
using System.Collections.Generic;
using Cataclysms;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Merkt sich, worauf sich ein gewählter, aber noch nicht eingetroffener Segen bezieht.
///
/// Das Spiel legt den gewählten Segen in GameplayData.Cataclysm ab (den zusätzlichen Segen durch den Erlass
/// "Gnade" in GameplayData.GraceBlessing) und lässt beide auch nach dem Eintreffen dort stehen. Deshalb wird hier
/// zusätzlich das Jahr geprüft und mitgeschrieben, wann das Spiel den Segen auslöst (Cataclysm.TriggerEffect).
///
/// Ziele: normalerweise Felder (Cataclysm._areas, vom Spiel schon bei der Wahl ausgelost). Ohne Felder sind
/// Inflation und Prosperity (Gold), Reclamation (Brunnen) und Cornucopia (Handkarten). Die Segen-Klassen des
/// Spiels liegen in zwei Namensräumen: Cataclysms und Core.
/// </summary>
internal class BlessingMarks
{
    private class Slot
    {
        public IntPtr Seen;   // dieser Segen wurde vor seinem Jahr als ausstehend gesehen
        public bool Done;     // in seinem Jahr bereits ausgelöst oder vom Spiel übersprungen
        public bool Pending;
        public string Logged;
    }

    public readonly List<FieldBadge> Fields = new();
    private readonly HashSet<IntPtr> _fieldPtrs = new();
    public bool Gold { get; private set; }
    public bool Pit { get; private set; }
    public bool Hand { get; private set; }
    public bool Any => Fields.Count > 0 || Gold || Pit || Hand;

    private readonly Slot _normal = new(), _grace = new();
    private readonly List<Rect> _rects = new();
    private Il2CppStructArray<Vector3> _corners;
    private int _errors;
    private static BlessingMarks _instance;

    public BlessingMarks()
    {
        _instance = this;
        try
        {
            var trigger = AccessTools.Method(typeof(Cataclysm), nameof(Cataclysm.TriggerEffect));
            new Harmony(Plugin.Guid + ".segen").Patch(trigger, prefix: new HarmonyMethod(typeof(BlessingMarks), nameof(OnTrigger)));
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Eintreffen des Segens nicht abfangbar, die Markierung endet nach den Bildschirmen zum Jahreswechsel: {e.Message}");
        }
    }

    public bool Contains(KingdomArea area) => area != null && _fieldPtrs.Contains(area.Pointer);

    /// <summary>Das Spiel löst den Segen gerade aus: Markierung sofort entfernen.</summary>
    private static void OnTrigger(Cataclysm __instance)
    {
        try
        {
            var m = _instance;
            if (m == null || __instance == null) return;
            var p = __instance.Pointer;
            if (m._normal.Seen == p) m._normal.Done = true;
            if (m._grace.Seen == p) m._grace.Done = true;
            m.Refresh();
        }
        catch (Exception e)
        {
            if (_triggerErrorLogged) return;
            _triggerErrorLogged = true;
            Plugin.Logger.LogWarning($"Eintreffen des Segens nicht auswertbar, die Markierung endet nach den Bildschirmen zum Jahreswechsel: {e.Message}");
        }
    }

    private static bool _triggerErrorLogged;

    /// <summary>
    /// true = der Jahreswechsel ist vorbei. Das Spiel löst den Segen als letzten Schritt dieser Bildschirmfolge aus und
    /// nimmt ShowingUI und ShowingEndUIEvents erst danach zurück. Zwischen Kampfende und Folge gilt noch KampfPhase.
    /// </summary>
    private static bool YearStarted => !GameplayUI.ShowingUI && !GameplayUI.ShowingEndUIEvents && !KampfPhase.BisAuswahl;

    public void Clear()
    {
        Fields.Clear();
        _fieldPtrs.Clear();
        Gold = Pit = Hand = false;
    }

    /// <summary>Ausstehende Segen und ihre Ziele neu einlesen.</summary>
    public void Refresh()
    {
        Clear();
        if (!Plugin.Settings.MarkBlessing.Value || _errors >= 20) return;
        try
        {
            if (GameplayUI.Instance == null) return; // kein laufender Durchgang
            var data = Core.Wave.Data;
            if (data == null) return;
            int wave = data.Wave;
            bool skip = data.DisableNextBlessingActivation;
            Check(_normal, data.Cataclysm, wave, skip, () => BlessingWave(data, wave));
            Check(_grace, data.GraceBlessing, wave, skip, () => data.GraceBlessingYear - 1);
            _errors = 0;
        }
        catch (Exception e)
        {
            Clear();
            if (++_errors == 1) Plugin.Logger.LogWarning($"Ausstehender Segen nicht lesbar: {e}");
        }
    }

    private void Check(Slot s, Cataclysm blessing, int wave, bool skip, Func<int> dueWave)
    {
        if (blessing == null) { s.Seen = IntPtr.Zero; s.Done = false; SetPending(s, false, null); return; }
        var p = blessing.Pointer;
        int due = dueWave();
        bool pending;
        if (wave < due)
        {
            s.Seen = p;
            s.Done = false; // auch nach einer Zeitreise zurück steht der Segen wieder aus
            pending = true;
        }
        else
        {
            // Im Jahr des Segens bleibt die Markierung, bis das Spiel ihn auslöst, spätestens bis zum Ende des
            // Jahreswechsels: OnTrigger kam nicht in jedem Durchgang an. Nach dem Laden eines Spielstands mitten in
            // diesem Jahr ist er bereits eingetroffen.
            if (skip || wave > due || YearStarted) s.Done = true;
            pending = s.Seen == p && !s.Done;
        }
        if (pending) AddTargets(blessing);
        SetPending(s, pending, pending ? $"{blessing.Name} (Jahr {due + 1}), {Targets()}" : null);
    }

    private static void SetPending(Slot s, bool pending, string text)
    {
        if (pending ? text != s.Logged : s.Pending)
            Plugin.Logger.LogInfo(pending ? $"Segen steht aus: {text}" : $"Segen eingetroffen oder entfallen, Markierung entfernt.");
        s.Pending = pending;
        s.Logged = text;
    }

    private string Targets() => !Any ? "kein Ziel gefunden" : $"markiert: {Fields.Count} Felder{(Gold ? ", Gold" : "")}{(Pit ? ", Brunnen" : "")}{(Hand ? ", Handkarten" : "")}";

    /// <summary>Wellennummer des Segens: der nächste Eintrag "Disaster" im Kalender, sonst der Standardwert des Spiels.</summary>
    private static int BlessingWave(Core.GameplayData data, int wave)
    {
        int next = int.MaxValue, last = int.MinValue;
        var waves = data.Waves;
        int n = waves == null ? 0 : waves.Count;
        for (int i = 0; i < n; i++)
        {
            var w = waves[i];
            if (w == null || w.Type != Core.WaveType.Disaster) continue;
            int nr = w.WaveNumber;
            if (nr >= wave) next = Math.Min(next, nr); else last = Math.Max(last, nr);
        }
        if (next != int.MaxValue) return next;
        if (last != int.MinValue) return last;
        return Core.Wave.Options.CataclysmWave;
    }

    private void AddTargets(Cataclysm blessing)
    {
        if (blessing.TryCast<Inflation>() != null || blessing.TryCast<Core.Prosperity>() != null) { Gold = true; return; }
        if (blessing.TryCast<Reclamation>() != null) { Pit = true; return; }
        if (blessing.TryCast<Cornucopia>() != null) { Hand = true; return; }
        var areas = blessing._areas;
        if (areas == null) return;
        for (int i = 0; i < areas.Length; i++)
        {
            var area = areas[i];
            if (area == null || !area.gameObject.activeInHierarchy || !_fieldPtrs.Add(area.Pointer)) continue;
            var b = new FieldBadge { Area = area };
            BadgeLogic.FillWorldBounds(area, b);
            Fields.Add(b);
        }
    }

    // ---------- Ziele, die keine Felder sind ----------

    private readonly SymbolMarks _symbols = new();

    /// <summary>Münze und Brunnen in ihrer eigenen Form einfärben. Jedes Bild aufrufen, auch wenn nichts zu sehen sein soll.</summary>
    public void UpdateSymbols(bool visible, Color color) => _symbols.Update(visible && Gold, visible && Pit, color);

    // Handkarten: GUI-Koordinaten, y nach unten

    private bool _rectErrorLogged;

    /// <summary>Rechtecke der betroffenen Handkarten im aktuellen Bild.</summary>
    public List<Rect> HandRects(Camera cam, Dictionary<IntPtr, Rect> umriss)
    {
        _rects.Clear();
        if (Hand) Try(() => AddHand(cam, umriss));
        return _rects;
    }

    private void Try(Action a)
    {
        try { a(); }
        catch (Exception e)
        {
            if (_rectErrorLogged) return;
            _rectErrorLogged = true;
            Plugin.Logger.LogWarning($"Ziel des Segens nicht markierbar: {e}");
        }
    }

    private void AddHand(Camera cam, Dictionary<IntPtr, Rect> umriss)
    {
        var hand = GameplayUI.HandCards;
        var deck = Core.Wave.PlayerDeck;
        if (hand == null || deck == null) return;
        var cards = hand.m_Cards;
        int n = cards == null ? 0 : cards.Count;
        for (int i = 0; i < n; i++)
        {
            var c = cards[i];
            // Dieselbe Auswahl wie im Spiel: nur Karten aus dem eigenen Deck werden verdoppelt.
            if (c == null || c.Card == null || !c.gameObject.activeInHierarchy || !deck.ContainsCard(c.Card)) continue;
            // Hervorgehobene Karte: Rahmen um die ganze Karte herum, damit er nichts auf ihr verdeckt.
            if (umriss.TryGetValue(c.Pointer, out var ganz)) { Add(ganz, 0f); continue; }
            var frame = c.Frame != null && c.Frame.gameObject.activeInHierarchy ? c.Frame.rectTransform : c.transform.TryCast<RectTransform>();
            if (frame != null) Add(UiRect(frame, cam), 0.02f);
        }
    }

    private void Add(Rect r, float padding)
    {
        float pad = padding * Mathf.Min(r.width, r.height);
        r = Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad);
        if (r.width < 4f || r.height < 4f || r.width > Screen.width || r.height > Screen.height) return;
        if (r.xMax < 0f || r.yMax < 0f || r.x > Screen.width || r.y > Screen.height) return;
        _rects.Add(r);
    }

    private Rect UiRect(RectTransform t, Camera cam)
    {
        _corners ??= new Il2CppStructArray<Vector3>(4);
        t.GetWorldCorners(_corners);
        return ProjectCorners(t, cam);
    }

    /// <summary>Rechnet die Weltpunkte in _corners in ein Bildschirm-Rechteck um.</summary>
    private Rect ProjectCorners(RectTransform t, Camera cam)
    {
        var canvas = t.GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
        bool overlay = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
        var c = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : cam;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int k = 0; k < 4; k++)
        {
            Vector3 sp = overlay || c == null ? _corners[k] : c.WorldToScreenPoint(_corners[k]);
            float y = Screen.height - sp.y;
            minX = Mathf.Min(minX, sp.x); maxX = Mathf.Max(maxX, sp.x);
            minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
        }
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }
}
