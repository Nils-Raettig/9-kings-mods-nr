using System;
using System.Collections.Generic;
using Core.Kingdoms;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// "Vergleich Gesundheit und Schaden": Auf jedem Feld mit solchen Werten steht, wie viel Prozent vom stärksten Feld
/// es dabei erreicht. Die Zeilen sehen aus wie die Schadenszahl des Spiels und stehen direkt unter ihr. Reicht der
/// Platz bis zu den Anzeigen der Mod dort nicht, werden sie kleiner oder rücken über die Zahl.
/// </summary>
internal static class Feldvergleich
{
    private const float Grundschrift = 15f;   // Pixel bei 1080p
    private const float KleinsteSchrift = 10f;
    private const float Zeilenhoehe = 1.12f;  // Vielfaches der Schriftgröße
    private static readonly float[] Groessen = { 1f, 0.92f, 0.84f, 0.76f, 0.68f, 0.6f };

    private static GUIStyle _schrift, _umriss;
    private static bool _fehlerGemeldet;

    /// <summary>Eine schon vergebene Fläche. In der isometrischen Ansicht steigt sie an: y verschiebt sich um Neigung * (x - Achse).</summary>
    private readonly struct Flaeche
    {
        private readonly Rect _r;
        private readonly float _neigung, _achse;

        public Flaeche(Rect r, float neigung, float achse) { _r = r; _neigung = neigung; _achse = achse; }

        public bool Schneidet(Rect r)
        {
            float links = Mathf.Max(r.xMin, _r.xMin), rechts = Mathf.Min(r.xMax, _r.xMax);
            if (links >= rechts) return false;
            float a = _neigung * (links - _achse), b = _neigung * (rechts - _achse);
            return Mathf.Max(a, b) > r.yMin - _r.yMax && Mathf.Min(a, b) < r.yMax - _r.yMin;
        }
    }

    private static readonly List<Flaeche> _belegt = new();

    public static void NeuesBild() => _belegt.Clear();

    public static void Belegen(Rect r, float neigung = 0f, float achse = 0f) => _belegt.Add(new Flaeche(r, neigung, achse));

    /// <summary>Die sichtbare Schadenszahl des Spiels auf diesem Feld freihalten.</summary>
    public static void SchadenszahlFreihalten(Camera cam, Rect feld, KingdomArea area)
    {
        if (Schadenszahl(cam, feld, area, out var r)) Belegen(r);
    }

    /// <summary>
    /// Fläche der Schadenszahl des Spiels in GUI-Koordinaten. false = sie ist gerade nicht zu sehen, die Fläche ist dann
    /// die, an der sie stehen würde. So springt der Vergleich nicht, wenn die Zahl erscheint oder verschwindet.
    /// </summary>
    private static bool Schadenszahl(Camera cam, Rect feld, KingdomArea area, out Rect r)
    {
        float hoehe = feld.height * 0.2f;
        r = new Rect(feld.center.x - feld.width * 0.2f, feld.center.y - hoehe / 2f, feld.width * 0.4f, hoehe);
        try
        {
            var txt = area == null ? null : area.m_DamageTxt;
            if (txt == null) return false;
            var canvas = txt.canvas;
            var kamera = canvas == null ? cam : canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera != null ? canvas.worldCamera : cam;
            var lage = txt.transform;

            var mitte = Punkt(txt.rectTransform.rect.center);
            if (feld.Contains(mitte)) r.center = mitte;
            if (!txt.gameObject.activeInHierarchy || !txt.enabled || txt.alpha <= 0.01f || string.IsNullOrEmpty(txt.text)) return false;

            var grenzen = txt.textBounds;
            Vector2 a = Punkt(grenzen.min), b = Punkt(grenzen.max);
            var genau = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            // Gleich nach dem Erscheinen sind die Maße des Textes noch nicht berechnet.
            if (genau.height >= 4f && genau.height <= feld.height && genau.Overlaps(feld)) r = genau;
            return true;

            Vector2 Punkt(Vector3 lokal)
            {
                var welt = lage.TransformPoint(lokal);
                var p = kamera == null ? welt : kamera.WorldToScreenPoint(welt);
                return new Vector2(p.x, Screen.height - p.y);
            }
        }
        catch (Exception e)
        {
            if (!_fehlerGemeldet)
            {
                _fehlerGemeldet = true;
                Plugin.Logger.LogWarning("Lage der Schadenszahl nicht lesbar, der Vergleich steht unter der Feldmitte: " + e.Message);
            }
            return false;
        }
    }

    /// <summary>Den Vergleich für ein Feld zeichnen. verdeckt = dort liegt gerade eine Karte oder ein Info-Fenster des Spiels.</summary>
    public static void Zeichnen(Camera cam, Rect feld, KingdomArea area, Font schriftart, float faktor, Func<Rect, bool> verdeckt)
    {
        PercentMode.Feldanteile(area, out double gesundheit, out double schaden);
        bool mitGesundheit = !double.IsNaN(gesundheit), mitSchaden = !double.IsNaN(schaden);
        if (!mitGesundheit && !mitSchaden) return;

        if (_schrift == null)
        {
            _schrift = Gegnervorschau.Stil(schriftart, Color.white, TextAnchor.MiddleCenter);
            _umriss = Gegnervorschau.Stil(schriftart, new Color(0.03f, 0.03f, 0.05f, 0.95f), TextAnchor.MiddleCenter);
        }

        bool de = Spielsprache.Deutsch;
        Schadenszahl(cam, feld, area, out var zahl);
        string g = mitGesundheit ? (de ? "Gesundheit " : "Health ") + Prozent(gesundheit) : null;
        string s = mitSchaden ? (de ? "Schaden " : "Damage ") + Prozent(schaden) : null;
        // Gemessen wird immer mit zwei vollen Zeilen, damit die Schrift auf allen Feldern gleich groß ist.
        string laengste = (de ? "Gesundheit " : "Health ") + Prozent(1);
        string kurz = string.Join("  ", Kurz(de ? "G " : "H ", gesundheit), Kurz(de ? "S " : "D ", schaden)).Trim();
        string laengsteKurz = (de ? "G " : "H ") + Prozent(1) + "  " + (de ? "S " : "D ") + Prozent(1);
        int zeilen = mitGesundheit && mitSchaden ? 2 : 1;

        if (Platz(laengste, 2, zeilen, out var r))
        {
            if (verdeckt(r)) return;
            float h = r.height / zeilen;
            if (g != null) Schreiben(new Rect(r.x, r.y, r.width, h), g);
            if (s != null) Schreiben(new Rect(r.x, r.yMax - h, r.width, h), s);
            return;
        }
        // Zwei Zeilen passen nirgends: eine kurze Zeile, zur Not in kleinster Schrift direkt unter der Schadenszahl
        Platz(laengsteKurz, 1, 1, out r);
        if (!verdeckt(r)) Schreiben(r, kurz);

        static string Kurz(string name, double anteil) => double.IsNaN(anteil) ? "" : name + Prozent(anteil);

        bool Platz(string muster, int hoechstens, int gebraucht, out Rect platz)
        {
            platz = default;
            foreach (bool darunter in new[] { true, false })
                foreach (float groesse in Groessen)
                {
                    float px = Mathf.Round(Grundschrift * faktor * groesse);
                    if (px < KleinsteSchrift) break;
                    if (Passt(px, darunter, out platz)) return true;
                }
            Passt(KleinsteSchrift, true, out platz);
            return false;

            bool Passt(float px, bool darunter, out Rect ort)
            {
                _schrift.fontSize = _umriss.fontSize = (int)px;
                float breite = _schrift.CalcSize(new GUIContent(muster)).x + 2f, zeile = Mathf.Ceil(px * Zeilenhoehe), hoehe = hoechstens * zeile;
                float x = Mathf.Round(zahl.center.x - breite / 2f);
                var ganz = new Rect(x, Mathf.Round(darunter ? zahl.yMax + 1f : zahl.yMin - 1f - hoehe), breite, hoehe);
                float genutzt = gebraucht * zeile;
                ort = new Rect(x, darunter ? ganz.y : ganz.yMax - genutzt, breite, genutzt);
                foreach (var f in _belegt) if (f.Schneidet(ganz)) return false;
                return true;
            }
        }
    }

    /// <summary>Anteil als Prozentzahl. Winzige Anteile werden zusammengefasst, sonst würden die Zeilen zu lang.</summary>
    private static string Prozent(double anteil)
        => anteil > 0 && anteil < 0.0001 ? "<" + PercentMode.FormatPercent(0.0001) : PercentMode.FormatPercent(anteil);

    /// <summary>Weiß mit dunklem Umriss wie die Schadenszahl des Spiels, auf jedem Untergrund lesbar.</summary>
    private static void Schreiben(Rect r, string text)
    {
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
        GUI.color = Color.white;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), text, _umriss);
        GUI.Label(r, text, _schrift);
    }
}
