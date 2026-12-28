using System;
using System.Collections.Generic;
using Core.Kingdoms;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// "Vergleich Gesundheit und Schaden": Auf jedem Feld mit solchen Werten steht, wie viel Prozent vom stärksten Feld
/// es dabei erreicht. Die Zeilen stehen direkt unter der Schadenszahl des Spiels, weiß und umrandet wie sie,
/// Werte von 100 % pink, damit die stärksten Felder auffallen. Hat ein Feld die Obergrenze des Spiels erreicht, steht
/// die ganze Angabe knallrot da, hinter der Zahl „(MAX)“. Schreibweise
/// und Schriftgröße sind auf allen Feldern gleich: Es gilt die größte, die überall zwischen die übrigen Anzeigen passt,
/// aber nie mehr als der Anteil am Feld, der auch in einem voll bebauten Königreich frei bleibt. Sonst würde der
/// Vergleich mit wenigen bebauten Feldern viel zu groß und rutschte über die Schadenszahl.
/// </summary>
internal static class Feldvergleich
{
    private const float Grundschrift = 18f;   // Pixel bei 1080p
    private const int KleinsteSchrift = 12, KleinsteAusgeschrieben = 13;
    private const float Zeilenhoehe = 1.04f;  // Vielfaches der Schriftgröße, genug für Großbuchstaben
    private const float RandX = 4f, RandY = 1f;
    private const string Abstand = "  ";
    private const string Spitze = "#FF66D9";  // Schrift bei 100 %
    private const string Rot = "#FF2020";     // Angabe an der Obergrenze des Spiels
    private const string Max = "(MAX)";
    private const float Ziffernhoehe = 0.64f; // sichtbare Höhe der Schadenszahl als Vielfaches ihrer Schriftgröße

    private const float MaxBreite = 0.52f, MaxHoehe = 0.27f; // Anteil am Feld
    private const float ZahlMin = 0.08f, ZahlMax = 0.2f;     // Abstand der Zahlenkanten von der Feldmitte als Anteil der Feldhöhe

    private static readonly Dictionary<(string, int), float> _breiten = new();

    private static GUIStyle _schrift, _umriss;
    private static bool _fehlerGemeldet;

    /// <summary>
    /// Eine schon vergebene Fläche. In der isometrischen Ansicht steigt sie an: y verschiebt sich um Neigung * (x - Achse).
    /// Nur einfache Zahlen, weil sie in jedem Bild sehr oft geprüft wird und jeder Zugriff auf ein Rect ins Spiel führt.
    /// </summary>
    private readonly struct Flaeche
    {
        private readonly float _links, _oben, _rechts, _unten, _neigung, _achse;

        public Flaeche(Rect r, float neigung, float achse)
        {
            _links = r.xMin; _oben = r.yMin; _rechts = r.xMax; _unten = r.yMax;
            _neigung = neigung; _achse = achse;
        }

        public bool Schneidet(float links, float oben, float rechts, float unten)
        {
            links = Math.Max(links, _links);
            rechts = Math.Min(rechts, _rechts);
            if (links >= rechts) return false;
            float a = _neigung * (links - _achse), b = _neigung * (rechts - _achse);
            return Math.Max(a, b) > oben - _unten && Math.Min(a, b) < unten - _oben;
        }
    }

    /// <summary>Ein Feld mit Werten und die Lage der Schadenszahl darauf.</summary>
    private struct Eintrag
    {
        public KingdomArea Feld;
        public double Gesundheit, Schaden; // Anteil am stärksten Feld, NaN = nicht vorhanden
        public double Mauer;               // Leben eines Mauerbauers als Zahl, sonst NaN
        public bool GesundheitMax, SchadenMax; // Obergrenze des Spiels erreicht
        public float Mitte, MitteY, Breite, Hoehe; // Feld
        public float Oben, Unten;                  // Schadenszahl
        public bool Zahl;                          // Schadenszahl sichtbar
    }

    /// <summary>Schreibweise und Größe für alle Felder. Form: 0 = ausgeschrieben, 1 = abgekürzt, 2 = alles in einer Zeile, 3 = abgekürzt mit „(MAX)“ statt „100 % (MAX)“.</summary>
    private struct Plan
    {
        public int Form, Schrift;
        public bool Darueber;              // alle Felder: über statt unter der Schadenszahl
        public float Breite, Zeile;
        public float Hoehe => (Form == 2 ? 1 : 2) * Zeile + 2f * RandY;
    }

    private static readonly List<Eintrag> _eintraege = new();
    private static Plan? _plan;
    private static float _planBreite, _planHoehe; // Feldmaße, für die der Plan gilt
    private static bool _planMax, _max;           // Platz für „(MAX)“ eingeplant / jetzt nötig
    private static readonly List<Flaeche> _belegt = new();

    public static void NeuesBild()
    {
        _belegt.Clear();
        _eintraege.Clear();
    }

    public static void Belegen(Rect r, float neigung = 0f, float achse = 0f) => _belegt.Add(new Flaeche(r, neigung, achse));

    /// <summary>Werte des Felds merken und die sichtbare Schadenszahl des Spiels darauf freihalten.</summary>
    public static void Erfassen(Camera cam, Rect feld, KingdomArea area)
    {
        bool sichtbar = Schadenszahl(cam, feld, area, out var zahl);
        if (sichtbar) Belegen(zahl);
        PercentMode.Feldanteile(area, out double gesundheit, out double schaden, out double mauer, out bool gesundheitMax, out bool schadenMax);
        if (double.IsNaN(gesundheit) && double.IsNaN(schaden) && double.IsNaN(mauer)) return;
        _eintraege.Add(new Eintrag { Feld = area, Gesundheit = gesundheit, Schaden = schaden, Mauer = mauer, GesundheitMax = gesundheitMax, SchadenMax = schadenMax, Mitte = feld.center.x, MitteY = feld.center.y, Breite = feld.width, Hoehe = feld.height, Zahl = sichtbar, Oben = zahl.yMin, Unten = zahl.yMax });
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

    /// <summary>Den Vergleich auf alle erfassten Felder zeichnen.</summary>
    /// <param name="neuPlanen">false = Anzeigen fehlen gerade, weil die Maus auf einem Feld steht: Größe beibehalten.</param>
    /// <param name="ausgeblendet">true = auf diesem Feld gerade nichts zeigen.</param>
    /// <param name="verdeckt">true = dort liegt gerade eine Karte oder ein Info-Fenster des Spiels.</param>
    public static void Zeichnen(Font ersatz, float faktor, bool neuPlanen, Func<KingdomArea, bool> ausgeblendet, Func<Rect, bool> verdeckt)
    {
        if (_eintraege.Count == 0) return;
        if (_schrift == null || _schrift.font == null)
        {
            var schriftart = Suchen() ?? ersatz;
            _schrift = Gegnervorschau.Stil(schriftart, Color.white, TextAnchor.MiddleCenter);
            _umriss = Gegnervorschau.Stil(schriftart, new Color(0f, 0f, 0f, 0.95f), TextAnchor.MiddleCenter);
            _schrift.richText = true; // nur für die Farbe, gemessen wird ohne
            _schrift.clipping = _umriss.clipping = TextClipping.Overflow;
            _breiten.Clear();
            _plan = null;
        }
        Angleichen(out float feldBreite, out float feldHoehe);
        // Nach einem Zoom oder in einem neuen Spiel passt der alte Plan nicht mehr, auch wenn die Maus auf einem Feld steht.
        bool andereMasse = Math.Abs(feldBreite - _planBreite) > feldBreite * 0.02f || Math.Abs(feldHoehe - _planHoehe) > feldHoehe * 0.02f;
        if (neuPlanen || _plan == null || andereMasse || _max != _planMax)
        {
            _plan = Planen(Math.Max((int)Math.Round(Grundschrift * faktor), KleinsteSchrift), feldBreite, feldHoehe);
            _planBreite = feldBreite;
            _planHoehe = feldHoehe;
            _planMax = _max;
        }
        var plan = _plan.Value;

        foreach (var e in _eintraege)
        {
            if (ausgeblendet(e.Feld)) continue;
            Zeilen(plan.Form, e, out string oben, out string unten);
            // Nur die Zahl eines Mauerbauers kann breiter sein als vorgesehen: dort zur Not etwas kleiner schreiben.
            var eigen = plan;
            while (true)
            {
                SchriftSetzen(eigen.Schrift);
                eigen.Breite = Math.Max(plan.Breite, Math.Max(Breite(oben), unten == null ? 0f : Breite(unten)) + 2f * RandX);
                if (Passt(eigen, e) || eigen.Breite <= plan.Breite || eigen.Schrift <= KleinsteSchrift) break;
                eigen.Schrift--;
            }
            int zeilen = unten == null ? 1 : 2;
            float hoehe = zeilen * eigen.Zeile + 2f * RandY;
            float y = Oberkante(plan.Darueber, e, hoehe); // auch eine einzelne Zeile direkt an die Zahl heran
            var r = new Rect(Mathf.Round(e.Mitte - eigen.Breite / 2f), Mathf.Round(y), eigen.Breite, hoehe);
            if (!verdeckt(r)) Tafel(r, oben, unten, plan.Form, e);
        }
    }

    /// <summary>
    /// Übliche Feldmaße bestimmen und die Schadenszahl auf allen Feldern gleich weit von der Feldmitte annehmen. So steht der
    /// Vergleich überall an derselben Stelle, auch auf einem abweichend großen Feld oder wenn eine Zahl gerade fehlt oder sich bewegt.
    /// </summary>
    private static void Angleichen(out float breite, out float hoehe)
    {
        breite = Mittlerer(e => e.Breite, _ => true);
        hoehe = Mittlerer(e => e.Hoehe, _ => true);
        bool zahl = false;
        _max = false;
        foreach (var e in _eintraege)
        {
            zahl |= e.Zahl;
            _max |= e.SchadenMax || (e.GesundheitMax && double.IsNaN(e.Mauer));
        }
        float oben = Mittlerer(e => (e.MitteY - e.Oben) / e.Hoehe, e => e.Zahl || !zahl);
        float unten = Mittlerer(e => (e.Unten - e.MitteY) / e.Hoehe, e => e.Zahl || !zahl);
        oben = Math.Clamp(oben, ZahlMin, ZahlMax) * hoehe;
        unten = Math.Clamp(unten, ZahlMin, ZahlMax) * hoehe;
        for (int i = 0; i < _eintraege.Count; i++)
        {
            var e = _eintraege[i];
            e.Oben = e.MitteY - oben;
            e.Unten = e.MitteY + unten;
            _eintraege[i] = e;
        }
    }

    private static readonly List<float> _werte = new();

    /// <summary>Mittlerer Wert (Median, bei gerader Anzahl der kleinere) der ausgewählten Einträge.</summary>
    private static float Mittlerer(Func<Eintrag, float> wert, Func<Eintrag, bool> auswahl)
    {
        _werte.Clear();
        foreach (var e in _eintraege) if (auswahl(e)) _werte.Add(wert(e));
        _werte.Sort();
        return _werte[(_werte.Count - 1) / 2];
    }

    /// <summary>
    /// Größte Schrift und vollständigste Schreibweise, die auf allen Feldern passt, sonst auf möglichst vielen. Über der
    /// Schadenszahl nur, wenn darunter auf den meisten Feldern selbst die kleinste Schrift keinen Platz hat.
    /// </summary>
    private static Plan Planen(int wunsch, float feldBreite, float feldHoehe)
    {
        var unten = Planen(wunsch, feldBreite, feldHoehe, false, out int passtUnten);
        if (passtUnten * 2 >= _eintraege.Count) return unten;
        var oben = Planen(wunsch, feldBreite, feldHoehe, true, out int passtOben);
        return passtOben > passtUnten ? oben : unten;
    }

    private static Plan Planen(int wunsch, float feldBreite, float feldHoehe, bool darueber, out int meiste)
    {
        // Passt nirgends etwas, gilt die kleinste Schrift.
        var bester = Entwurf(_max ? 3 : 1, KleinsteSchrift, darueber);
        meiste = Passende(bester);
        // Lieber abgekürzt als ausgeschrieben in sehr kleiner Schrift, auch auf hoch aufgelösten Bildschirmen.
        int kleinsteAusgeschrieben = Math.Max(KleinsteAusgeschrieben, (int)Math.Round(feldHoehe * 0.095f));
        foreach (int form in _max ? FormenMax : Formen)
            for (int px = wunsch; px >= (form == 0 ? kleinsteAusgeschrieben : KleinsteSchrift); px--)
            {
                var plan = Entwurf(form, px, darueber);
                if (plan.Breite > feldBreite * MaxBreite || plan.Hoehe > feldHoehe * MaxHoehe) continue;
                int passend = Passende(plan);
                if (passend == _eintraege.Count) { meiste = passend; return plan; }
                if (passend <= meiste) continue;
                meiste = passend;
                bester = plan;
            }
        return bester;
    }

    private static readonly int[] Formen = { 0, 1, 2 }, FormenMax = { 0, 1, 3, 2 };

    private static Plan Entwurf(int form, int px, bool darueber)
    {
        SchriftSetzen(px);
        return new Plan { Form = form, Schrift = px, Darueber = darueber, Breite = Musterbreite(form) + 2f * RandX, Zeile = (float)Math.Ceiling(px * Zeilenhoehe) };
    }

    private static int Passende(Plan plan)
    {
        int n = 0;
        foreach (var e in _eintraege) if (Passt(plan, e)) n++;
        return n;
    }

    /// <summary>Oberkante des Vergleichs direkt unter oder über der Schadenszahl.</summary>
    private static float Oberkante(bool darueber, Eintrag e, float hoehe) => darueber ? e.Oben - 1f - hoehe : e.Unten + 1f;

    /// <summary>Ist der Platz für den Vergleich auf diesem Feld frei?</summary>
    private static bool Passt(Plan plan, Eintrag e)
    {
        float hoehe = plan.Hoehe, oben = Oberkante(plan.Darueber, e, hoehe), links = e.Mitte - plan.Breite / 2f, rechts = e.Mitte + plan.Breite / 2f;
        foreach (var f in _belegt) if (f.Schneidet(links, oben, rechts, oben + hoehe)) return false;
        return true;
    }

    private static void Namen(int form, out string gesundheit, out string schaden)
    {
        bool de = Spielsprache.Deutsch;
        gesundheit = form switch { 0 => de ? "GESUNDHEIT" : "HEALTH", 1 or 3 => de ? "GES." : "HP", _ => de ? "G" : "H" };
        schaden = form switch { 0 => de ? "SCHADEN" : "DAMAGE", 1 or 3 => de ? "SCH." : "DMG", _ => de ? "S" : "D" };
    }

    /// <summary>Breite einer vollen Zeile bei der gesetzten Schriftgröße.</summary>
    private static float Musterbreite(int form)
    {
        Namen(form, out string g, out string s);
        g += " " + Anteil(1, _max, form);
        s += " " + Anteil(1, _max, form);
        return form == 2 ? Breite(g + Abstand + s) : Math.Max(Breite(g), Breite(s));
    }

    private static void Zeilen(int form, Eintrag e, out string oben, out string unten)
    {
        Namen(form, out string g, out string s);
        string schaden = double.IsNaN(e.Schaden) ? null : s + " " + Anteil(e.Schaden, e.SchadenMax, form);
        if (!double.IsNaN(e.Mauer))
        {
            // Mauerbauer: Leben als Zahl, dahinter der Vergleich mit dem stärksten anderen Feld (auch über 100 %)
            // An der Obergrenze entfällt der Vergleich, dort zählt nur noch das Maximum.
            string zahl = Mauerzahl(e), anteil = e.GesundheitMax || double.IsNaN(e.Gesundheit) ? null : "(" + Prozent(e.Gesundheit) + ")";
            if (form == 2 || schaden != null || anteil == null)
            {
                oben = g + " " + zahl + (anteil == null ? "" : " " + anteil);
                unten = schaden;
            }
            else if (form == 0) { oben = g; unten = zahl + " " + anteil; }
            else { oben = g + " " + zahl; unten = anteil; }
        }
        else
        {
            oben = double.IsNaN(e.Gesundheit) ? schaden : g + " " + Anteil(e.Gesundheit, e.GesundheitMax, form);
            unten = double.IsNaN(e.Gesundheit) ? null : schaden;
        }
        if (form != 2 || unten == null) return;
        oben += Abstand + unten;
        unten = null;
    }

    private static void SchriftSetzen(int px) => _schrift.fontSize = _umriss.fontSize = px;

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

    /// <summary>Anteil, an der Obergrenze des Spiels mit „(MAX)“ dahinter.</summary>
    private static string Anteil(double anteil, bool max, int form)
        => !max ? Prozent(anteil) : form == 3 ? Max : Prozent(anteil) + " " + Max;

    /// <summary>Leben eines Mauerbauers als Zahl, an der Obergrenze „1 Mrd (MAX)“.</summary>
    private static string Mauerzahl(Eintrag e) => e.GesundheitMax ? Heereswerte.Maximal(e.Mauer) : PercentMode.FormatNumber(e.Mauer);

    /// <summary>
    /// Text mit knallroter Angabe an der Obergrenze des Spiels und sonst mit pinken Werten, wo ein Feld 100 % erreicht.
    /// Der Mauerbauer nimmt am Vergleich nicht teil und bleibt unterhalb der Obergrenze weiß.
    /// </summary>
    private static string Gefaerbt(string text, int form, Eintrag e)
    {
        Namen(form, out string g, out string s);
        string voll = Prozent(1);
        if (e.GesundheitMax) text = Rote(text, g, double.IsNaN(e.Mauer) ? Anteil(e.Gesundheit, true, form) : Mauerzahl(e));
        else if (double.IsNaN(e.Mauer) && e.Gesundheit > 0 && Prozent(e.Gesundheit) == voll) text = Pink(text, g + " " + voll);
        if (e.SchadenMax) text = Rote(text, s, Anteil(e.Schaden, true, form));
        else if (e.Schaden > 0 && Prozent(e.Schaden) == voll) text = Pink(text, s + " " + voll);
        return text;

        static string Pink(string text, string teil) => text.Replace(teil, "<color=" + Spitze + ">" + teil + "</color>");
        static string Rote(string text, string name, string zahl) => text.Replace(name + " " + zahl, "<color=" + Rot + ">" + name + " " + zahl + "</color>");
    }

    /// <summary>Eine oder zwei Zeilen auf dunklem, leicht durchsichtigem Grund.</summary>
    private static void Tafel(Rect r, string oben, string unten, int form, Eintrag e)
    {
        GUI.color = new Color(0.03f, 0.05f, 0.06f, 0.75f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        float h = (r.height - 2f * RandY) / (unten == null ? 1 : 2);
        Schreiben(new Rect(r.x, r.y + RandY, r.width, h), oben, Gefaerbt(oben, form, e));
        if (unten != null) Schreiben(new Rect(r.x, r.y + RandY + h, r.width, h), unten, Gefaerbt(unten, form, e));
    }

    /// <summary>Weiß (oder in den Farben von gefaerbt) mit dunklem Umriss wie die Schadenszahl des Spiels.</summary>
    private static void Schreiben(Rect r, string text, string gefaerbt)
    {
        // Großbuchstaben brauchen weniger Höhe als die Schrift insgesamt: oben und unten Luft geben, damit nichts abgeschnitten wird.
        float luft = Mathf.Ceil(_schrift.fontSize * 0.4f);
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y) - luft, Mathf.Round(r.width), Mathf.Round(r.height) + 2f * luft);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), text, _umriss);
        GUI.Label(r, gefaerbt, _schrift);
    }
}
