using System;
using System.Collections.Generic;
using Core;
using GameplayInterface;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NineKingsStatistik;

/// <summary>
/// Zusätzlicher Knopf im Pause-Menü (Esc während eines Durchgangs). Kopie eines Knopfes aus
/// GameplayUI_PauseMenu.m_MainPanel, eingereiht in dieselbe Knopfliste. Gleicher Code in Statistik- und Leistungs-Mod.
/// </summary>
internal class PauseMenuButton
{
    private readonly string _goName;
    private readonly Func<string> _text;
    private readonly Action _click;
    private readonly ManualLog _log;

    private GameplayUI_PauseMenu _pm;
    private GameObject _btn, _src;
    private float _nextTry, _nextLabel;
    private bool _failedLogged, _dumped;
    private bool _hadRaycasts = true, _raycastsTaken;

    public delegate void ManualLog(string msg, bool error);

    public PauseMenuButton(string goName, Func<string> text, Action click, ManualLog log)
    {
        _goName = goName; _text = text; _click = click; _log = log;
    }

    public GameObject Button => _btn;

    /// <summary>Das Pause-Menü des laufenden Durchgangs, oder null (Hauptmenü, Ladebildschirm).</summary>
    public GameplayUI_PauseMenu Menu
    {
        get
        {
            try
            {
                var pm = GameplayUI.PauseMenu;
                if (pm == null || pm.WasCollected) return null;
                return pm;
            }
            catch { return null; }
        }
    }

    /// <summary>Ist das Pause-Menü gerade auf dem Bildschirm (egal welche Unterseite)?</summary>
    public bool IsOpen
    {
        get
        {
            var pm = Menu;
            if (pm == null) return false;
            try { return GameplayUI_PauseMenu.PauseMenuOnScreen && pm.isActiveAndEnabled; } catch { return false; }
        }
    }

    public void Update(bool wanted)
    {
        var pm = Menu;
        if (pm == null || _pm == null || pm.Pointer != _pm.Pointer) { _pm = pm; _btn = null; _src = null; _raycastsTaken = false; }
        if (_pm == null) return;

        try { if (_btn != null && (_btn.WasCollected || _btn == null)) { _btn = null; _src = null; } } catch { _btn = null; _src = null; }

        float now = Time.realtimeSinceStartup;
        if (wanted && _btn == null && now >= _nextTry)
        {
            _nextTry = now + 1f;
            TryCreate();
        }
        if (_btn == null) return;

        bool active = wanted;
        try { if (_src != null) active &= _src.activeSelf; } catch { }
        if (_btn.activeSelf != active) _btn.SetActive(active);
        if (now >= _nextLabel) { _nextLabel = now + 1f; SetLabel(_btn, _text()); }
    }

    /// <summary>Klicks auf das Pause-Menü sperren, solange unsere Seite offen ist (die Seite liegt darüber).</summary>
    public void BlockClicks(bool block)
    {
        try
        {
            var cg = _pm?.m_HolderGroup;
            if (cg == null) return;
            if (block && !_raycastsTaken) { _hadRaycasts = cg.blocksRaycasts; cg.blocksRaycasts = false; _raycastsTaken = true; }
            else if (!block && _raycastsTaken) { cg.blocksRaycasts = _hadRaycasts; _raycastsTaken = false; }
        }
        catch { _raycastsTaken = false; }
    }

    private static string TextOf(GameObject go)
    {
        try { var t = go.GetComponentInChildren<TMP_Text>(true); return t != null ? t.text : ""; } catch { return ""; }
    }

    private static bool NameHas(GameObject go, params string[] parts)
    {
        string n = go.name ?? "";
        foreach (var p in parts) if (n.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private void TryCreate()
    {
        try
        {
            var main = _pm.m_MainPanel;
            if (main == null) return;
            var all = main.GetComponentsInChildren<Button>(true);
            if (all == null || all.Length == 0) return;

            // Knöpfe nach Eltern-Objekt gruppieren; die größte Gruppe ist die Knopfliste des Pause-Menüs.
            var groups = new Dictionary<IntPtr, List<GameObject>>();
            var parents = new Dictionary<IntPtr, Transform>();
            foreach (var b in all)
            {
                if (b == null) continue;
                var go = b.gameObject;
                if (go.name.StartsWith("NineKings", StringComparison.Ordinal)) continue; // Knöpfe anderer Mods
                var p = go.transform.parent;
                if (p == null) continue;
                if (!groups.TryGetValue(p.Pointer, out var list)) { list = new List<GameObject>(); groups[p.Pointer] = list; parents[p.Pointer] = p; }
                list.Add(go);
            }

            if (!_dumped)
            {
                _dumped = true;
                var parts = new List<string>();
                foreach (var b in all)
                {
                    if (b == null) continue;
                    var go = b.gameObject;
                    parts.Add($"{go.transform.parent?.name}/{go.name} '{TextOf(go)}'{(go.activeSelf ? "" : " (aus)")}");
                }
                _log("Pause menu buttons: " + string.Join(", ", parts), false);
            }

            List<GameObject> best = null; Transform parent = null;
            foreach (var kv in groups)
                if (best == null || kv.Value.Count > best.Count) { best = kv.Value; parent = parents[kv.Key]; }
            if (best == null || best.Count < 2) return;

            // Vorlage: der Optionen-Knopf, sonst ein aktiver Knopf aus der Liste
            GameObject src = best.Find(g => NameHas(g, "Option"));
            if (src == null) src = best.Find(g => g.activeSelf);
            if (src == null) src = best[0];

            // Einreihen vor dem Knopf zum Hauptmenü/Beenden, sonst ans Ende
            GameObject before = best.Find(g => NameHas(g, "Menu", "Quit", "Exit", "Leave"));

            var clone = UnityEngine.Object.Instantiate(src, parent);
            clone.name = _goName;
            foreach (var c in clone.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string tn = "";
                try { tn = c.GetIl2CppType().Name; } catch { }
                if (tn.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tn.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0)
                    UnityEngine.Object.Destroy(c);
            }
            var btn = clone.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener((UnityAction)new Action(() => { try { _click(); } catch (Exception e) { _log("Click: " + e, true); } }));

            bool layout = parent.GetComponent<LayoutGroup>() != null;
            if (layout)
            {
                if (before != null) clone.transform.SetSiblingIndex(before.transform.GetSiblingIndex());
                else clone.transform.SetAsLastSibling();
            }
            else
            {
                // Ohne Layout-Gruppe: unter den untersten Knopf der Liste setzen (Abstand wie zwischen den Knöpfen)
                var rts = new List<RectTransform>();
                for (int i = 0; i < parent.childCount; i++)
                {
                    var ch = parent.GetChild(i);
                    if (ch == null || ch.Pointer == clone.transform.Pointer || !ch.gameObject.activeSelf) continue;
                    if (ch.GetComponent<Button>() == null) continue;
                    var rt = ch.GetComponent<RectTransform>();
                    if (rt != null) rts.Add(rt);
                }
                rts.Sort((a, b) => b.anchoredPosition.y.CompareTo(a.anchoredPosition.y));
                var crt = clone.GetComponent<RectTransform>();
                if (crt != null && rts.Count >= 2)
                {
                    float step = Mathf.Abs(rts[0].anchoredPosition.y - rts[1].anchoredPosition.y);
                    if (step < 1f) step = crt.rect.height + 10f;
                    var low = rts[rts.Count - 1];
                    crt.anchoredPosition = new Vector2(low.anchoredPosition.x, low.anchoredPosition.y - step);
                }
            }

            // Gamepad/Tastatur-Navigation automatisch, damit die festen Verknüpfungen der Vorlage nicht stören
            try { var nav = btn.navigation; nav.mode = Navigation.Mode.Automatic; btn.navigation = nav; } catch { }

            SetLabel(clone, _text());
            _btn = clone;
            _src = src;
            _log($"Knopf '{_text()}' im Pause-Menü eingefügt (Kopie von {src.name}, {(layout ? "Layout" : "frei positioniert")}{(before != null ? ", vor " + before.name : "")}).", false);
        }
        catch (Exception e)
        {
            if (!_failedLogged) { _failedLogged = true; _log("Button could not be added to the pause menu: " + e, true); }
        }
    }

    private static void SetLabel(GameObject go, string text)
    {
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            if (t != null && t.text != text) t.text = text;
    }
}

/// <summary>
/// Esc im Pause-Menü: Ist unsere Seite offen, schließt Esc nur die Seite, das Pause-Menü bleibt.
/// Harmony-Prefix auf GameplayUI_PauseMenu.SwitchVisibility und Hide.
/// </summary>
internal static class PauseEscGuard
{
    /// <summary>Liefert true, wenn eine Seite offen ist oder in diesem Bild per Esc geschlossen wurde.</summary>
    public static Func<bool> Swallow;
    /// <summary>Schließt die Seite.</summary>
    public static Action CloseOverlay;

    public static void Install(HarmonyLib.Harmony h, ManualLogSourceLike log)
    {
        foreach (var name in new[] { "SwitchVisibility", "Hide" })
        {
            try
            {
                var m = HarmonyLib.AccessTools.Method(typeof(GameplayUI_PauseMenu), name);
                if (m != null) h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(PauseEscGuard), name == "Hide" ? nameof(HidePrefix) : nameof(SwitchPrefix)));
            }
            catch (Exception e) { log("Esc protection for the pause menu (" + name + ") not possible: " + e.Message); }
        }
    }

    public delegate void ManualLogSourceLike(string msg);

    public static bool SwitchPrefix()
    {
        try
        {
            if (Swallow != null && Swallow()) { CloseOverlay?.Invoke(); return false; }
        }
        catch { }
        return true;
    }

    public static bool HidePrefix()
    {
        try
        {
            if (Swallow != null && Swallow())
            {
                CloseOverlay?.Invoke();
                // Nur Esc abfangen; andere Gründe zum Schließen (z.B. Spielende) laufen normal weiter.
                if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) return false;
            }
        }
        catch { }
        return true;
    }
}
