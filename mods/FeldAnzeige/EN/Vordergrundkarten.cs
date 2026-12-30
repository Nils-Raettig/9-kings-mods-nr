using System;
using System.Collections.Generic;
using Cards;
using GameplayInterface;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Bildschirmflächen der Handkarten. IMGUI zeichnet immer über die Oberfläche des Spiels. Damit eine groß
/// hervorgehobene Karte trotzdem vor den Feldern liegt, spart die Feldanzeige diese Flächen aus.
/// </summary>
internal class Vordergrundkarten
{
    /// <summary>Alle sichtbaren Handkarten und die gezogene Karte: Hier werden keine Feldmarkierungen gezeichnet.</summary>
    public readonly List<Rect> Karten = new();

    /// <summary>Hervorgehobene oder gezogene Karten samt ihrem Werte-Fenster: Hier werden keine Infofelder gezeichnet.</summary>
    public readonly List<Rect> Hervorgehoben = new();

    /// <summary>Gesamte Fläche je hervorgehobener Handkarte (Zeiger der Karte), samt allem, was über den Rahmen ragt.</summary>
    public readonly Dictionary<IntPtr, Rect> Umriss = new();

    private const float Rand = 3f;
    private Il2CppStructArray<Vector3> _ecken;
    private bool _handDefekt, _ziehenDefekt;

    /// <summary>Einmal pro gezeichnetem Bild aufrufen, denn die Karten bewegen sich beim Hervorheben.</summary>
    public void Erfassen(Camera cam, Vector2 maus)
    {
        Karten.Clear();
        Hervorgehoben.Clear();
        Umriss.Clear();
        if (!_handDefekt)
        {
            try { Hand(cam, maus); }
            catch (Exception e)
            {
                _handDefekt = true;
                Plugin.Logger.LogWarning("Lage der Handkarten nicht lesbar, Anzeigen können sie überdecken: " + e.Message);
            }
        }
        if (!_ziehenDefekt)
        {
            try { Gezogen(cam); }
            catch (Exception e)
            {
                _ziehenDefekt = true;
                Plugin.Logger.LogWarning("Lage der gezogenen Karte nicht lesbar, Anzeigen können sie überdecken: " + e.Message);
            }
        }
    }

    /// <summary>Rechter Rand der Handkarten (GUI-Koordinaten), 0 = keine Karten auf der Hand.</summary>
    public float RechterRand(Camera cam)
    {
        float rechts = 0f;
        if (_handDefekt || cam == null) return rechts;
        try
        {
            var karten = GameplayUI.HandCards?.m_Cards;
            int n = karten == null ? 0 : karten.Count;
            for (int i = 0; i < n; i++)
            {
                var karte = karten[i];
                if (karte != null && karte.gameObject.activeInHierarchy && Flaeche(karte, cam, out var r)) rechts = Mathf.Max(rechts, r.xMax);
            }
        }
        catch { rechts = 0f; } // Erfassen meldet den Fehler
        return rechts;
    }

    private void Hand(Camera cam, Vector2 maus)
    {
        var hand = GameplayUI.HandCards;
        var karten = hand == null ? null : hand.m_Cards;
        int n = karten == null ? 0 : karten.Count;
        for (int i = 0; i < n; i++)
        {
            var karte = karten[i];
            if (karte == null || !karte.gameObject.activeInHierarchy) continue;
            if (!Flaeche(karte, cam, out var r)) continue;
            var fenster = karte.Popup;
            bool offen = fenster != null && fenster.Showing;
            if (offen || karte.Selected || r.Contains(maus)) Hervorheben(karte, r, offen ? fenster : null, cam);
            else Karten.Add(r);
        }
    }

    private void Gezogen(Camera cam)
    {
        var ansicht = GameplayUI.HoverCardView;
        if (ansicht == null || !ansicht.IsDragging) return;
        var karte = ansicht.m_HandCard;
        if (karte == null || !karte.gameObject.activeInHierarchy || !Flaeche(karte, cam, out var r)) return;
        var fenster = karte.Popup;
        Hervorheben(karte, r, fenster != null && fenster.Showing ? fenster : null, cam);
    }

    private void Hervorheben(HandCard karte, Rect rahmen, CardPopup fenster, Camera cam)
    {
        var ganz = GanzeKarte(karte, rahmen, cam);
        Karten.Add(ganz);
        Hervorgehoben.Add(ganz);
        Umriss[karte.Pointer] = ganz;
        var flaeche = fenster == null ? null : fenster.Popup;
        if (flaeche == null || !flaeche.gameObject.activeInHierarchy) return;
        var bilder = flaeche.GetComponentsInChildren<Graphic>(false);
        bool gefunden = false;
        Rect r = default;
        for (int i = 0; i < bilder.Length; i++) Dazu(bilder[i], cam, ref r, ref gefunden);
        if (!gefunden || !Brauchbar(r)) return;
        Karten.Add(r);
        Hervorgehoben.Add(r);
    }

    /// <summary>Fläche der Karte: Der Rahmen liegt doppelt vor, einmal in der Hand und einmal in der nach vorn geholten Ansicht.</summary>
    private bool Flaeche(HandCard karte, Camera cam, out Rect r)
    {
        r = default;
        bool gefunden = false;
        Dazu(karte.Frame, cam, ref r, ref gefunden);
        Dazu(karte.FrameFront, cam, ref r, ref gefunden);
        if (!gefunden) return false;
        r = Rect.MinMaxRect(r.xMin - Rand, r.yMin - Rand, r.xMax + Rand, r.yMax + Rand);
        return Brauchbar(r);
    }

    /// <summary>
    /// Rahmen der Karte, erweitert um alles, was über ihn hinausragt (Kosten, Stufe, Symbole). Elemente, die viel
    /// größer als die Karte sind, zählen nicht mit: Das sind Schatten, Leuchten oder Klickflächen.
    /// </summary>
    private Rect GanzeKarte(HandCard karte, Rect rahmen, Camera cam)
    {
        var ganz = rahmen;
        var fenster = karte.Popup == null ? null : karte.Popup.Popup; // wird getrennt erfasst
        var bilder = karte.GetComponentsInChildren<Graphic>(false);
        for (int i = 0; i < bilder.Length; i++)
        {
            var bild = bilder[i];
            if (bild == null || bild.canvasRenderer.GetInheritedAlpha() <= 0.01f) continue;
            if (fenster != null && bild.transform.IsChildOf(fenster.transform)) continue;
            bool gefunden = false;
            Rect r = default;
            Dazu(bild, cam, ref r, ref gefunden);
            if (!gefunden || !r.Overlaps(rahmen) || r.width > rahmen.width * 1.3f || r.height > rahmen.height * 1.3f) continue;
            ganz = Rect.MinMaxRect(Mathf.Min(ganz.xMin, r.xMin), Mathf.Min(ganz.yMin, r.yMin), Mathf.Max(ganz.xMax, r.xMax), Mathf.Max(ganz.yMax, r.yMax));
        }
        return Brauchbar(ganz) ? ganz : rahmen;
    }

    private static bool Brauchbar(Rect r)
        => r.width >= 4f && r.height >= 4f && r.width <= Screen.width && r.height <= Screen.height
           && r.xMax > 0f && r.yMax > 0f && r.xMin < Screen.width && r.yMin < Screen.height;

    /// <summary>Erweitert r um die sichtbare Fläche eines Bild- oder Textelements (GUI-Koordinaten, y nach unten).</summary>
    private void Dazu(Graphic bild, Camera cam, ref Rect r, ref bool gefunden)
    {
        if (bild == null || !bild.isActiveAndEnabled || bild.color.a <= 0.01f) return;
        var canvas = bild.canvas;
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        bool overlay = canvas.renderMode == RenderMode.ScreenSpaceOverlay;
        var c = canvas.worldCamera != null ? canvas.worldCamera : cam;
        _ecken ??= new Il2CppStructArray<Vector3>(4);
        bild.rectTransform.GetWorldCorners(_ecken);
        for (int k = 0; k < 4; k++)
        {
            Vector3 p = overlay || c == null ? _ecken[k] : c.WorldToScreenPoint(_ecken[k]);
            float y = Screen.height - p.y;
            r = gefunden
                ? Rect.MinMaxRect(Mathf.Min(r.xMin, p.x), Mathf.Min(r.yMin, y), Mathf.Max(r.xMax, p.x), Mathf.Max(r.yMax, y))
                : new Rect(p.x, y, 0f, 0f);
            gefunden = true;
        }
    }
}
