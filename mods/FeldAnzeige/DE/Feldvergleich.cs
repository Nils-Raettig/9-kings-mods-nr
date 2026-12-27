using System;
using System.Collections.Generic;
using Core.Kingdoms;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// "Vergleich Gesundheit und Schaden": Auf jedem Feld mit solchen Werten steht, wie viel Prozent vom stärksten Feld
/// es dabei erreicht. Die Zeilen stehen direkt unter der Schadenszahl des Spiels, weiß und umrandet wie sie. Reicht der
/// Platz bis zu den Anzeigen der Mod dort nicht, werden sie kleiner oder rücken über die Zahl.
/// </summary>
internal static class Feldvergleich
{
    private const float Grundschrift = 18f;   // Pixel bei 1080p
    private const float KleinsteSchrift = 12f;
    private const float Zeilenhoehe = 1.04f;  // Vielfaches der Schriftgröße, genug für Großbuchstaben
    private const float RandX = 4f, RandY = 1f;
    private const string Abstand = "  ";
    private const float Ziffernhoehe = 0.64f; // sichtbare Höhe der Schadenszahl als Vielfaches ihrer Schriftgröße

    private static readonly Dictionary<(string, int), float> _breiten = new();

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
    /// die, an der sie stehen würde. Die Höhe kommt immer aus der Schriftgröße: TMP rechnet in die Maße eines sichtbaren
    /// Textes viel Leerraum darüber und darunter ein, damit stünde der Vergleich auf Feldern mit Zahl anders als auf denen ohne.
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

            Vector2 lokaleMitte = txt.rectTransform.rect.center;
            float halb = txt.fontSize * (txt.TryCast<TextMeshPro>() != null ? 0.1f : 1f) * Ziffernhoehe / 2f; // im Spielfeld sind 10 Punkt eine Einheit
            Vector2 oben = Punkt(lokaleMitte + new Vector2(0f, halb)), unten = Punkt(lokaleMitte - new Vector2(0f, halb));
            var mitte = (oben + unten) / 2f;
            if (feld.Contains(mitte))
            {
                float h = unten.y - oben.y;
                if (h >= 4f && h <= feld.height * 0.5f) r.height = h;
                r.center = mitte;
            }
            if (!txt.gameObject.activeInHierarchy || !txt.enabled || txt.alpha <= 0.01f || string.IsNullOrEmpty(txt.text)) return false;

            var grenzen = txt.textBounds;
            Vector2 a = Punkt(grenzen.min), b = Punkt(grenzen.max);
            float links = Mathf.Min(a.x, b.x), rechts = Mathf.Max(a.x, b.x);
            // Gleich nach dem Erscheinen sind die Maße des Textes noch nicht berechnet.
            if (rechts - links >= 4f && links < feld.center.x && rechts > feld.center.x && rechts - links <= feld.width * 2f) r = Rect.MinMaxRect(links, r.yMin, rechts, r.yMax);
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
    public static void Zeichnen(Camera cam, Rect feld, KingdomArea area, Font ersatz, float faktor, Func<Rect, bool> verdeckt)
    {
        PercentMode.Feldanteile(area, out double gesundheit, out double schaden);
        bool mitGesundheit = !double.IsNaN(gesundheit), mitSchaden = !double.IsNaN(schaden);
        if (!mitGesundheit && !mitSchaden) return;

        if (_schrift == null || _schrift.font == null)
        {
            var schriftart = Suchen() ?? ersatz;
            _schrift = Gegnervorschau.Stil(schriftart, Color.white, TextAnchor.MiddleCenter);
            _umriss = Gegnervorschau.Stil(schriftart, new Color(0f, 0f, 0f, 0.95f), TextAnchor.MiddleCenter);
            _schrift.clipping = _umriss.clipping = TextClipping.Overflow;
            _breiten.Clear();
        }

        bool de = Spielsprache.Deutsch;
        Schadenszahl(cam, feld, area, out var zahl);
        float wunsch = Mathf.Max(Mathf.Round(Grundschrift * faktor), KleinsteSchrift);
        // Ausgeschrieben, sonst abgekürzt, sonst alles in einer Zeile. Gemessen wird immer mit vollen Zeilen, damit die
        // Schrift auf allen Feldern gleich groß ist.
        if (Versuch(de ? "GESUNDHEIT " : "HEALTH ", de ? "SCHADEN " : "DAMAGE ", 14f)) return;
        if (Versuch(de ? "GES. " : "HP ", de ? "SCH. " : "DMG ", KleinsteSchrift)) return;
        string g1 = de ? "G " : "H ", s1 = de ? "S " : "D ";
        string kurz = mitGesundheit && mitSchaden ? g1 + Prozent(gesundheit) + Abstand + s1 + Prozent(schaden) : mitGesundheit ? g1 + Prozent(gesundheit) : s1 + Prozent(schaden);
        Platz(g1 + Prozent(1) + Abstand + s1 + Prozent(1), 1, 1, KleinsteSchrift, out var zeile); // zur Not in kleinster Schrift direkt unter der Zahl
        if (!verdeckt(zeile)) Tafel(zeile, kurz, null);

        bool Versuch(string g, string s, float kleinste)
        {
            string voll = Breite(g + Prozent(1)) >= Breite(s + Prozent(1)) ? g + Prozent(1) : s + Prozent(1);
            if (!Platz(voll, 2, mitGesundheit && mitSchaden ? 2 : 1, kleinste, out var r)) return false;
            if (verdeckt(r)) return true;
            string oben = mitGesundheit ? g + Prozent(gesundheit) : null, unten = mitSchaden ? s + Prozent(schaden) : null;
            Tafel(r, oben ?? unten, oben == null ? null : unten);
            return true;
        }

        bool Platz(string muster, int hoechstens, int gebraucht, float kleinste, out Rect platz)
        {
            foreach (bool darunter in new[] { true, false })
                // Über der Zahl ist am Rand des Spielfelds viel Platz: Dort trotzdem nicht größer schreiben als auf den anderen Feldern.
                for (float px = darunter ? wunsch : Mathf.Min(wunsch, kleinste + 3f); px >= kleinste; px--)
                    if (Passt(px, darunter, out platz)) return true;
            Passt(KleinsteSchrift, true, out platz);
            return false;

            bool Passt(float px, bool darunter, out Rect ort)
            {
                _schrift.fontSize = _umriss.fontSize = (int)px;
                float breite = Breite(muster) + 2f * RandX, zeilenhoehe = Mathf.Ceil(px * Zeilenhoehe), hoehe = hoechstens * zeilenhoehe + 2f * RandY;
                float x = Mathf.Round(feld.center.x - breite / 2f);
                var ganz = new Rect(x, Mathf.Round(darunter ? zahl.yMax + 1f : zahl.yMin - 1f - hoehe), breite, hoehe);
                float genutzt = gebraucht * zeilenhoehe + 2f * RandY;
                ort = new Rect(x, darunter ? ganz.y : ganz.yMax - genutzt, breite, genutzt);
                foreach (var f in _belegt) if (f.Schneidet(ganz)) return false;
                return true;
            }
        }
    }

    /// <summary>Nach geänderten Einstellungen neu aufbauen.</summary>
    public static void StileVerwerfen() => _schrift = _umriss = null;

    /// <summary>
    /// Die glatte Schrift des Spiels. Die Pixelschrift besteht in dieser Größe nur aus ein Pixel dünnen Strichen und ist
    /// auf dem unruhigen Spielfeld kaum zu lesen.
    /// </summary>
    private static Font Suchen()
    {
        try
        {
            var alle = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Font>());
            for (int i = 0; i < alle.Length; i++)
            {
                var f = alle[i].TryCast<Font>();
                if (f != null && f.name == "NotoSans-Medium" && f.dynamic) return f;
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Schrift für den Vergleich nicht lesbar, er nutzt die der Feldanzeige: " + e.Message); }
        return null;
    }

    private static float Breite(string text)
    {
        if (!_breiten.TryGetValue((text, _schrift.fontSize), out float b))
            _breiten[(text, _schrift.fontSize)] = b = Mathf.Ceil(_schrift.CalcSize(new GUIContent(text)).x);
        return b;
    }

    /// <summary>Anteil als Prozentzahl. Winzige Anteile werden zusammengefasst, sonst würden die Zeilen zu lang.</summary>
    private static string Prozent(double anteil)
        => anteil > 0 && anteil < 0.001 ? "<" + PercentMode.FormatPercent(0.001) : PercentMode.FormatPercent(anteil);

    /// <summary>Eine oder zwei Zeilen auf dunklem, leicht durchsichtigem Grund.</summary>
    private static void Tafel(Rect r, string oben, string unten)
    {
        GUI.color = new Color(0.03f, 0.05f, 0.06f, 0.75f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        float h = (r.height - 2f * RandY) / (unten == null ? 1 : 2);
        Schreiben(new Rect(r.x, r.y + RandY, r.width, h), oben);
        if (unten != null) Schreiben(new Rect(r.x, r.y + RandY + h, r.width, h), unten);
    }

    /// <summary>Weiß mit dunklem Umriss wie die Schadenszahl des Spiels.</summary>
    private static void Schreiben(Rect r, string text)
    {
        // Großbuchstaben brauchen weniger Höhe als die Schrift insgesamt: oben und unten Luft geben, damit nichts abgeschnitten wird.
        float luft = Mathf.Ceil(_schrift.fontSize * 0.4f);
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y) - luft, Mathf.Round(r.width), Mathf.Round(r.height) + 2f * luft);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), text, _umriss);
        GUI.Label(r, text, _schrift);
    }
}
