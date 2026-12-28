using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core;
using Core.Popups;
using GameplayInterface;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsSpeedMod;

/// <summary>
/// Hält die Maus-Over-Texte des Spiels frei: Solange einer davon (Zeitleiste, Segen, Währungen, Erlasse, Info-Fenster eines Felds)
/// unter der Leiste oder dem Hinweis der Mod läge, sind diese unsichtbar.
/// </summary>
internal static class Spieltexte
{
    private static readonly List<CalendarPopup> _zeitleiste = new();
    private static readonly List<GameplayUI_DescriptionPopup> _erklaerungen = new();
    private static readonly List<Rect> _flaechen = new(); // Bildschirmpixel, y nach oben
    private static readonly Il2CppStructArray<Vector3> _ecken = new(4);
    private static bool _fehlerGemeldet;

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".spieltexte");
        Versuche(() => ZeitleistePatchen(h));
        Versuche(() => ErklaerungenPatchen(h));
    }

    private static void Versuche(Action patchen)
    {
        try { patchen(); }
        catch (Exception e) { Plugin.Logger.LogWarning("Maus-Over-Texte des Spiels werden teilweise nicht erkannt (andere Spielversion?). " + e.Message); }
    }

    // Eigene Methoden: Fehlt eine Klasse in einer anderen Spielversion, fängt Versuche() den Fehler ab.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ZeitleistePatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(CalendarPopup), nameof(CalendarPopup.Initialize)), postfix: new HarmonyMethod(typeof(Spieltexte), nameof(Merken)));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ErklaerungenPatchen(Harmony h) =>
        h.Patch(AccessTools.Method(typeof(GameplayUI_DescriptionPopup), "Awake"), postfix: new HarmonyMethod(typeof(Spieltexte), nameof(ErklaerungMerken)));

    private static void Merken(CalendarPopup __instance) => _zeitleiste.Add(__instance);

    private static void ErklaerungMerken(GameplayUI_DescriptionPopup __instance) => _erklaerungen.Add(__instance);

    /// <summary>Einmal pro Bild, bevor die Leiste und der Hinweis ihre Sichtbarkeit setzen.</summary>
    public static void Tick()
    {
        _flaechen.Clear();
        try { Suchen(); }
        catch (Exception e)
        {
            _flaechen.Clear();
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Maus-Over-Texte des Spiels nicht lesbar, die Leiste kann sie verdecken: " + e.Message);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Suchen()
    {
        for (int i = _zeitleiste.Count - 1; i >= 0; i--)
        {
            var text = _zeitleiste[i];
            if (text.WasCollected || text == null) { _zeitleiste.RemoveAt(i); continue; } // neuer Durchlauf, neue Texte
            if (text.isActiveAndEnabled) Aufnehmen(text, text.m_CanvasGroup);
        }
        for (int i = _erklaerungen.Count - 1; i >= 0; i--)
        {
            var text = _erklaerungen[i];
            if (text.WasCollected || text == null) { _erklaerungen.RemoveAt(i); continue; }
            if (text.isActiveAndEnabled) Aufnehmen(text, text.m_CanvasGroup);
        }
        var info = TerrainPopup.Instance;
        if (info != null && info.isActiveAndEnabled) Aufnehmen(info, info.m_CanvasGroup);
    }

    private static void Aufnehmen(Component text, CanvasGroup gruppe)
    {
        // Ausgeblendete Texte bleiben im Spiel aktiv und sind nur durchsichtig.
        if (gruppe != null && gruppe.alpha <= 0.01f) return;
        bool gefunden = false;
        var flaeche = new Rect();
        foreach (var teil in text.GetComponentsInChildren<Graphic>(false))
        {
            if (teil == null || !teil.enabled || teil.color.a <= 0.01f) continue;
            var r = Flaeche(teil.rectTransform, teil.canvas);
            flaeche = gefunden
                ? Rect.MinMaxRect(Mathf.Min(flaeche.xMin, r.xMin), Mathf.Min(flaeche.yMin, r.yMin), Mathf.Max(flaeche.xMax, r.xMax), Mathf.Max(flaeche.yMax, r.yMax))
                : r;
            gefunden = true;
        }
        if (gefunden) _flaechen.Add(flaeche);
    }

    /// <summary>Lage auf dem Bildschirm in Pixeln.</summary>
    private static Rect Flaeche(RectTransform rt, Canvas canvas)
    {
        Camera kamera = null;
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) kamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        }
        rt.GetWorldCorners(_ecken);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(kamera, _ecken[0]), max = min;
        for (int i = 1; i < 4; i++)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(kamera, _ecken[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>Blendet eine Anzeige der Mod aus, solange sie einen Text des Spiels verdecken würde.</summary>
    /// <param name="bedienbar">true = sie bleibt sichtbar, wenn die Maus auf ihr steht: Dann möchte der Spieler sie benutzen.</param>
    public static void Platzmachen(CanvasGroup anzeige, bool bedienbar)
    {
        if (anzeige == null) return;
        bool weg = false;
        if (_flaechen.Count > 0)
        {
            var eigene = Flaeche(anzeige.GetComponent<RectTransform>(), anzeige.GetComponentInParent<Canvas>());
            foreach (var f in _flaechen) weg |= f.Overlaps(eigene);
            if (weg && bedienbar)
            {
                var maus = UnityEngine.Input.mousePosition;
                weg = !eigene.Contains(new Vector2(maus.x, maus.y));
            }
        }
        float sichtbar = weg ? 0f : 1f;
        if (anzeige.alpha == sichtbar) return;
        anzeige.alpha = sichtbar;
        anzeige.blocksRaycasts = !weg;
    }
}
