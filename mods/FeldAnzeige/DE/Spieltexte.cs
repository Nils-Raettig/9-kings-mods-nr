using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core;
using GameplayInterface;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Maus-Over-Texte des Spiels: Zeitleiste (CalendarPopup, auch Segen), Erklärungen (GameplayUI_DescriptionPopup) und das
/// Info-Fenster der Felder (TerrainPopup). Die Anzeigen der Mod liegen immer über dem Bild des Spiels, deshalb machen sie
/// Platz, solange sie einen solchen Text überdecken würden.
/// Die Fenster bleiben im Spiel dauerhaft aktiv und werden nur durchsichtig, wenn sie zu sind.
/// </summary>
internal static class Spieltexte
{
    private const float Luft = 4f; // Pixel Abstand zu den Texten
    private const float AbSichtbar = 0.01f;

    private static readonly List<(Component Fenster, CanvasGroup Gruppe)> _fenster = new();
    private static readonly List<Rect> _hinweise = new(), _alle = new();
    private static readonly Il2CppStructArray<Vector3> _ecken = new(4);
    private static bool _aus;

    /// <summary>Flächen der offenen Texte in diesem Bild ohne das Info-Fenster der Felder (GUI-Koordinaten).</summary>
    public static IReadOnlyList<Rect> Hinweise => _hinweise;
    public static bool Offen => _alle.Count > 0;

    public static void Patchen(string harmonyId)
    {
        try { FensterMerken(new Harmony(harmonyId + ".spieltexte")); }
        catch (Exception e) { Plugin.Logger.LogWarning("Maus-Over-Texte der Zeitleiste nicht erkennbar (andere Spielversion?), Anzeigen können sie überdecken: " + e.Message); }
    }

    // Eigene Methode: Fehlt eine Klasse in einer anderen Spielversion, fängt Patchen() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FensterMerken(Harmony h)
    {
        var zeitleiste = AccessTools.Method(typeof(CalendarPopup), "Initialize") ?? throw new MissingMethodException("CalendarPopup.Initialize");
        var erklaerung = AccessTools.Method(typeof(GameplayUI_DescriptionPopup), "Awake") ?? throw new MissingMethodException("GameplayUI_DescriptionPopup.Awake");
        h.Patch(zeitleiste, postfix: new HarmonyMethod(typeof(Spieltexte), nameof(NachZeitleiste)));
        h.Patch(erklaerung, postfix: new HarmonyMethod(typeof(Spieltexte), nameof(NachErklaerung)));
    }

    private static void NachZeitleiste(CalendarPopup __instance)
    {
        try { Merken(__instance, __instance.m_CanvasGroup); }
        catch { } // dann wird dieses Fenster nicht berücksichtigt
    }

    private static void NachErklaerung(GameplayUI_DescriptionPopup __instance)
    {
        try { Merken(__instance, __instance.m_CanvasGroup); }
        catch { }
    }

    private static void Merken(Component fenster, CanvasGroup gruppe)
    {
        if (gruppe == null) return;
        for (int i = _fenster.Count - 1; i >= 0; i--)
        {
            if (_fenster[i].Fenster == null || _fenster[i].Gruppe == null) _fenster.RemoveAt(i);
            else if (_fenster[i].Fenster.Pointer == fenster.Pointer) return;
        }
        _fenster.Add((fenster, gruppe));
    }

    /// <summary>Einmal pro gezeichnetem Bild, vor allen Anzeigen. Gemessen wird nur, was gerade offen ist.</summary>
    public static void Erfassen(Camera cam)
    {
        _hinweise.Clear();
        _alle.Clear();
        if (_aus) return;
        try
        {
            for (int i = _fenster.Count - 1; i >= 0; i--)
            {
                var (fenster, gruppe) = _fenster[i];
                if (fenster == null || gruppe == null) { _fenster.RemoveAt(i); continue; }
                if (gruppe.alpha > AbSichtbar && fenster.gameObject.activeInHierarchy && Messen(fenster, cam, out var r)) _hinweise.Add(r);
            }
            _alle.AddRange(_hinweise);
            var feld = Core.Popups.TerrainPopup.Instance;
            if (feld != null && feld.isActiveAndEnabled && (feld.m_CanvasGroup == null || feld.m_CanvasGroup.alpha > AbSichtbar) && Messen(feld, cam, out var info)) _alle.Add(info);
        }
        catch (Exception e)
        {
            _aus = true;
            _hinweise.Clear();
            _alle.Clear();
            Plugin.Logger.LogWarning("Lage der Maus-Over-Texte nicht lesbar, Anzeigen können sie überdecken: " + e.Message);
        }
    }

    /// <summary>true = an dieser Stelle steht gerade ein Maus-Over-Text des Spiels.</summary>
    public static bool Verdeckt(Rect r) => Trifft(_alle, r);

    /// <summary>Wie Verdeckt, ohne das Info-Fenster der Felder. Für die Anzeigen auf den Feldern gilt dort eine eigene Einstellung.</summary>
    public static bool VerdecktHinweis(Rect r) => Trifft(_hinweise, r);

    private static bool Trifft(List<Rect> texte, Rect r)
    {
        foreach (var t in texte)
            if (r.width > 0f && r.xMin < t.xMax + Luft && r.xMax > t.xMin - Luft && r.yMin < t.yMax + Luft && r.yMax > t.yMin - Luft) return true;
        return false;
    }

    /// <summary>Fläche aller sichtbaren Bilder und Texte des Fensters.</summary>
    private static bool Messen(Component fenster, Camera cam, out Rect flaeche)
    {
        flaeche = default;
        var canvas = fenster.GetComponentInParent<Canvas>();
        if (canvas == null) return false;
        canvas = canvas.rootCanvas;
        var c = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera != null ? canvas.worldCamera : cam;
        float links = float.MaxValue, rechts = float.MinValue, oben = float.MaxValue, unten = float.MinValue;
        var teile = fenster.GetComponentsInChildren<Graphic>(false);
        for (int i = 0; teile != null && i < teile.Length; i++)
        {
            var teil = teile[i];
            if (teil == null || !teil.enabled || teil.color.a <= AbSichtbar || teil.canvasRenderer.GetInheritedAlpha() <= AbSichtbar) continue;
            teil.rectTransform.GetWorldCorners(_ecken);
            for (int k = 0; k < 4; k++)
            {
                var p = RectTransformUtility.WorldToScreenPoint(c, _ecken[k]);
                links = Mathf.Min(links, p.x);
                rechts = Mathf.Max(rechts, p.x);
                oben = Mathf.Min(oben, Screen.height - p.y);
                unten = Mathf.Max(unten, Screen.height - p.y);
            }
        }
        if (rechts <= links || unten <= oben) return false;
        flaeche = Rect.MinMaxRect(links, oben, rechts, unten);
        return true;
    }
}
