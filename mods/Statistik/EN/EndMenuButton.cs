using System;
using AfterGameInterface;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NineKingsStatistik;

/// <summary>
/// Zusätzlicher Knopf in der Auswahl am Ende eines Durchgangs (Neustart, Fähigkeiten, Königsauswahl, Hauptmenü).
/// Kopie des Hauptmenü-Knopfes, direkt darüber eingereiht. Beim Verlassen der Statistik geht es ins Hauptmenü,
/// genau wie mit dem Hauptmenü-Knopf des Spiels.
/// </summary>
internal static class EndMenuButton
{
    private const string GoName = "NineKingsStatistikEndeBtn";

    private static NextUpButtonsUI_Main _ui;
    private static Action _click;

    public static GameObject Button { get; private set; }

    public static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(NextUpButtonsUI_Main), nameof(NextUpButtonsUI_Main.OnEnableUI)),
            postfix: new HarmonyMethod(typeof(EndMenuButton), nameof(NachOnEnableUI)));
    }

    public static void Verbinden(Action click) => _click = click;

    /// <summary>Ist die Auswahl gerade auf dem Bildschirm und noch nichts davon angeklickt?</summary>
    public static bool IsOpen
    {
        get
        {
            try { return _ui != null && !_ui.WasCollected && _ui.isActiveAndEnabled && !_ui.m_ButtonClicked; }
            catch { return false; }
        }
    }

    /// <summary>Beschriftung an die Spielsprache anpassen (läuft auch regelmäßig, solange die Auswahl offen ist).</summary>
    public static void Beschriften()
    {
        try
        {
            if (Button == null || Button.WasCollected) return;
            string text = Plugin.Settings.Knopftext;
            foreach (var t in Button.GetComponentsInChildren<TMP_Text>(true))
                if (t != null && t.text != text) t.text = text;
        }
        catch { Button = null; }
    }

    public static void NachOnEnableUI(NextUpButtonsUI_Main __instance)
    {
        try
        {
            _ui = __instance;
            Button = null;
            if (!Plugin.Settings.EndButton.Value) return;
            var src = __instance._menuBtn;
            if (src == null) return;
            var parent = src.transform.parent;
            var da = parent.Find(GoName);
            if (da != null) { Button = da.gameObject; Beschriften(); return; }

            var go = UnityEngine.Object.Instantiate(src.gameObject, parent);
            go.name = GoName;
            go.transform.SetSiblingIndex(src.transform.GetSiblingIndex()); // über "Hauptmenü"
            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener((UnityAction)new Action(() => _click?.Invoke()));
            try { var nav = btn.navigation; nav.mode = Navigation.Mode.Automatic; btn.navigation = nav; } catch { }
            Button = go;
            Beschriften();
            Plugin.Logger.LogInfo("Statistics button added to the menu at the end of the run.");
        }
        catch (Exception e) { Plugin.Logger.LogError("Statistics button at the end of a run: " + e); }
    }

    /// <summary>Knöpfe der Auswahl sperren, solange die Statistik darüber liegt (auch für Tastatur und Gamepad).</summary>
    public static void BlockClicks(bool block)
    {
        try
        {
            var cg = _ui != null ? _ui.GetComponent<CanvasGroup>() : null;
            if (cg == null) return;
            cg.blocksRaycasts = !block;
            cg.interactable = !block;
        }
        catch { }
    }

    /// <summary>Dasselbe wie ein Klick auf den Hauptmenü-Knopf des Spiels.</summary>
    public static void ZumHauptmenue()
    {
        if (!IsOpen) return;
        try
        {
            _ui.MenuBtn_Click();
            Plugin.Logger.LogInfo("Statistics closed at the end of a run, going to the main menu.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError("Going to the main menu: " + e);
            BlockClicks(false); // Auswahl wieder bedienbar machen
        }
    }
}
