using System;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Tafeln vor dem Kampf. Gegner: gegen welchen König es geht, wie viele Truppen er hat sowie Leben und Schaden der
/// stärksten Einheit und aller Truppen zusammen. Das Spiel stellt das Heer schon auf, wenn die Kartenauswahl
/// schließt (Wave.SpawnWave), also bevor man seine Karten legt. Die Tafel steht von da an rechts unten neben dem
/// Spielfeld, weicht dem Bild des Königs aus und verschwindet, sobald der Kampf beginnt (GameplayData.Running).
/// Darüber steht zur selben Zeit dieselbe Tafel für die eigene Armee (siehe EigeneArmee). Beide sind einzeln schaltbar.
/// </summary>
internal static class Gegnervorschau
{
    private const float Pause = 0.5f; // Sekunden zwischen zwei Durchgängen

    private static readonly Heereswerte _zaehler = new();
    private static Il2CppSystem.Collections.Generic.List<Core.Entities.Troop> _heer;      // Heer, zu dem die Werte gehören
    private static Il2CppSystem.Collections.Generic.List<Core.Entities.Troop> _gekaempft; // Heer des letzten Kampfs, bleibt danach noch in der Liste
    private static float _wiederAb;
    private static bool _bereit;
    private static bool _fehlerGemeldet;

    /// <summary>Fertige Texte einer Tafel.</summary>
    internal sealed class Inhalt
    {
        public string Titel = "", Anzahl = "", Leben = "", Schaden = "", LebenSumme = "", SchadenSumme = "";
        public string InSchlacht = ""; // eigene Zeile unter der Truppenzahl, leer = keine
        public string Verzauberungen = ""; // ganze Zeile
        public Zahlen Werte;
        public Vergleich Vergleich; // null = ohne Vergleich
        public int Tuerme; // Türme und Burg, die selbst angreifen
        public string TurmTreffer = "", TurmSchaden = "";
    }

    internal struct Zahlen
    {
        public double Anzahl, Leben, Schaden, LebenSumme, SchadenSumme, Angriffe, SchadenJeTreffer;
        public double Verzauberungen; // je Einheit
        public readonly double LebenJeZiel => Anzahl > 0 ? LebenSumme / Anzahl : 0;
        public System.Collections.Generic.List<(double Leben, long Stahlmantel)> Einheiten;

        /// <summary>Treffer, die alle Gegner zusammen aushalten, wenn jeder so viel Schaden macht.</summary>
        public readonly double Haltbar(double schadenJeTreffer)
        {
            double summe = 0;
            foreach (var e in Einheiten) summe += Kampfstaerke.Haltbar(e.Leben, e.Stahlmantel, schadenJeTreffer);
            return summe;
        }
    }

    private static readonly Inhalt _gegner = new();

    /// <summary>Werte des anstehenden Gegners für den Vergleich, null solange sie noch nicht feststehen.</summary>
    public static Zahlen? Gegner => _bereit ? _gegner.Werte : null;

    private static GUIStyle _titel, _text, _wert, _schatten, _feld;

    private static FieldSettings S => Plugin.Settings;

    /// <summary>true = mindestens eine der beiden Tafeln ist jetzt zu zeichnen.</summary>
    public static bool Sichtbar => _zeigeGegner || _zeigeEigene;

    private static bool _zeigeGegner, _zeigeEigene;

    /// <summary>Oberkante der obersten Tafel (GUI-Koordinaten), ohne Tafel der untere Bildschirmrand.</summary>
    public static float Oben => Sichtbar ? _oben : Screen.height;

    private static float _oben;

    public static void Umschalten()
    {
        S.EnemyPreview.Value = !S.EnemyPreview.Value;
        Plugin.Logger.LogInfo("Gegner vor dem Kampf: " + (S.EnemyPreview.Value ? "an" : "aus"));
    }

    /// <summary>Schrift und Farben neu anlegen (Konfiguration neu geladen).</summary>
    public static void StileVerwerfen() => _titel = _schatten = null;

    /// <summary>Einmal pro Bild.</summary>
    public static void Tick()
    {
        try
        {
            bool frei = VorKampf() && !Verdeckt();
            bool gegner = frei && (S.EnemyPreview.Value || S.OwnPreview.Value) && Zaehlen(); // die eigene Tafel vergleicht damit
            _zeigeGegner = gegner && S.EnemyPreview.Value;
            _zeigeEigene = frei && S.OwnPreview.Value && EigeneArmee.Bereit();
        }
        catch (Exception e)
        {
            _zeigeGegner = _zeigeEigene = false;
            _bereit = false;
            _zaehler.Abbrechen();
            _wiederAb = Time.unscaledTime + 5f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Tafeln vor dem Kampf: " + e.Message);
        }
    }

    /// <summary>Ein neues Heer steht bereit und der Kampf hat noch nicht begonnen.</summary>
    private static bool VorKampf()
    {
        var data = Core.Wave.Data;
        var heer = data == null || GameplayUI.Instance == null ? null : Core.Wave.Enemies;
        if (heer == null)
        {
            _heer = null;
            _bereit = false;
            return false;
        }
        if (data.Running)
        {
            // Das Spiel legt für jedes Heer eine neue Liste an. Diese hier ist mit dem Kampf verbraucht.
            if (!Gleich(_gekaempft, heer)) _gekaempft = heer;
            return false;
        }
        if (Gleich(_gekaempft, heer)) return false;
        if (!Gleich(_heer, heer))
        {
            _heer = heer;
            _bereit = false;
            _zaehler.Abbrechen();
            _wiederAb = 0f;
        }
        return true;
    }

    private static bool Gleich(Il2CppSystem.Collections.Generic.List<Core.Entities.Troop> a, Il2CppSystem.Collections.Generic.List<Core.Entities.Troop> b)
        => a != null && b != null && a.Pointer == b.Pointer;

    /// <summary>Werte laufend auffrischen: Das Heer wird über mehrere Bilder aufgestellt, Karten können es noch verändern.</summary>
    private static bool Zaehlen()
    {
        if (!_zaehler.Laeuft && (Time.unscaledTime < _wiederAb || !_zaehler.Beginnen())) return _bereit;
        if (!_zaehler.Weiter()) return _bereit;

        _wiederAb = Time.unscaledTime + Pause;
        _bereit = _zaehler.Anzahl > 0;
        if (!_bereit) return false;
        _gegner.Werte = new Zahlen
        {
            Anzahl = _zaehler.Anzahl, Leben = _zaehler.Leben, Schaden = _zaehler.Schaden,
            LebenSumme = _zaehler.LebenSumme, SchadenSumme = _zaehler.SchadenSumme,
            Angriffe = _zaehler.Angriffe, SchadenJeTreffer = _zaehler.Angriffe > 0 ? _zaehler.AngriffeSchaden / _zaehler.Angriffe : 0,
            Einheiten = _zaehler.Einheiten, Verzauberungen = _zaehler.Verzauberungen / _zaehler.Anzahl,
        };
        EigeneArmee.Auffrischen();
        _gegner.Titel = (Spielsprache.Deutsch ? "Gegner: " : "Enemy: ") + Koenig();
        _gegner.Anzahl = PercentMode.FormatNumber(_zaehler.Anzahl);
        _gegner.Verzauberungen = (Spielsprache.Deutsch ? "Verzauberungen je Einheit: " : "Enchantments per unit: ") + Heereswerte.Zahl(_gegner.Werte.Verzauberungen);
        _gegner.Leben = _zaehler.LebenText;
        _gegner.Schaden = _zaehler.SchadenText;
        _gegner.LebenSumme = Heereswerte.Zahl(_zaehler.LebenSumme);
        _gegner.SchadenSumme = Heereswerte.Zahl(_zaehler.SchadenSumme);
        return true;
    }

    /// <summary>Name wie in der Kampfanzeige. Beim eigenen König heißt der Gegner dort anders (Rebellion).</summary>
    private static string Koenig()
    {
        var gegner = Core.Wave.WaveKing?.Scriptable;
        if (gegner == null) return Spielsprache.Deutsch ? "Unbekannter König" : "Unknown king";
        var eigener = Core.Wave.PlayerKing?.Scriptable;
        return eigener != null && eigener.Pointer == gegner.Pointer ? gegner.rebellionName : gegner.name;
    }

    /// <summary>Ein Fenster des Spiels liegt über der Karte.</summary>
    private static bool Verdeckt()
    {
        if (GameplayUI.ShowingUI || GameplayUI.ShowingSingleUI) return true;
        var pause = GameplayUI.PauseMenu;
        return pause != null && pause.IsActive();
    }

    /// <summary>Aus OnGUI aufrufen, wenn Sichtbar gesetzt ist. Nimmt keine Mausklicks an.</summary>
    /// <param name="kartenRechts">Rechter Rand der Handkarten. Reichen sie bis unter die Tafeln, bleiben diese weiter oben.</param>
    public static void Zeichnen(Font schrift, float kartenRechts)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (_titel == null) StileAnlegen(schrift);

        // Die eigene Armee steht über den Gegnern oder an deren Stelle.
        float unten = Mathf.Clamp01(Unterkante(kartenRechts)) * Screen.height;
        _oben = unten;
        _links = Screen.width;
        if (_zeigeGegner) _oben = Tafel(_gegner, unten);
        if (_zeigeEigene) _oben = Tafel(EigeneArmee.Werte, _zeigeGegner ? _oben - Mathf.Round(8f * Schrift.Aufloesung) : unten);
    }

    private static float _links; // linker Rand der Tafeln, bleibt bis zum nächsten Bild stehen

    /// <summary>
    /// Unterer Rand der unteren Tafel (0 = oben, 1 = unten). Ganz unten verdecken die Tafeln am wenigsten vom Spielfeld.
    /// Eine selbst eingestellte Höhe gilt immer.
    /// </summary>
    private static float Unterkante(float kartenRechts)
    {
        float hoehe = S.EnemyPreviewY.Value;
        if (KoenigTauschSichtbar()) return Mathf.Min(hoehe, UeberTausch);
        bool standard = Mathf.Abs(hoehe - FieldSettings.EnemyPreviewYDefault) < 0.0005f;
        return !standard || KoenigSichtbar() || kartenRechts > _links ? hoehe : GanzUnten;
    }

    private const float GanzUnten = 0.985f;

    /// <summary>Das Spiel zeigt das Bild des Königs nur kurz zu Beginn und solange die Maus unten rechts steht.</summary>
    private static bool KoenigSichtbar()
    {
        try
        {
            var ansicht = GameplayUI.PlacingView;
            return ansicht != null && ansicht._showingKingFace;
        }
        catch { return true; }
    }

    private const float UeberTausch = 0.772f; // Oberkante des Tauschknopfs über dem Bild des Königs: 0,776

    /// <summary>Mit der Maus am Bild des Königs blendet das Spiel darüber den Knopf zum Austauschen ein. Dann weichen die Tafeln nach oben aus.</summary>
    private static bool KoenigTauschSichtbar()
    {
        try
        {
            var ansicht = GameplayUI.PlacingView;
            return ansicht != null && ansicht.IsKingRerollVisible;
        }
        catch { return false; }
    }

    /// <summary>Eine Tafel zeichnen. Rückgabe: ihre Oberkante.</summary>
    private static float Tafel(Inhalt t, float unten)
    {
        float ui = Schrift.Aufloesung;
        int groesse = Mathf.RoundToInt(16f * ui);
        _titel.fontSize = Mathf.RoundToInt(20f * ui);
        _text.fontSize = _wert.fontSize = groesse;

        bool de = Spielsprache.Deutsch;
        string kopfLeben = de ? "Leben" : "Health", kopfSchaden = de ? "Schaden" : "Damage";
        string stark = de ? "Stärkste Einheit" : "Strongest unit", alle = de ? "Alle Truppen" : "All troops";
        string truppen = (de ? "Truppen: " : "Troops: ") + t.Anzahl;
        string verzaubert = t.Verzauberungen;

        float rand = Mathf.Round(10f * ui), luecke = Mathf.Round(16f * ui);
        float zeile = Mathf.Round(21f * ui), kopf = Mathf.Round(26f * ui);
        float s1 = Mathf.Max(Breite(_text, stark), Breite(_text, alle));
        float s2 = Mathf.Max(Breite(_wert, kopfLeben), Mathf.Max(Breite(_wert, t.Leben), Breite(_wert, t.LebenSumme)));
        float s3 = Mathf.Max(Breite(_wert, kopfSchaden), Mathf.Max(Breite(_wert, t.Schaden), Breite(_wert, t.SchadenSumme)));
        var v = t.Vergleich;
        string gegenueber = de ? "zum Gegner" : "vs. enemy";
        string staerke = de ? "Gesamtstärke zum Gegner (ca.)" : "Total strength vs. enemy (approx.)", nurTruppen = de ? "davon nur Truppen" : "troops only";
        string tuerme = (de ? "Türme und Burg: " : "Towers and castle: ") + (t.Tuerme > 0 ? PercentMode.FormatNumber(t.Tuerme) : de ? "keine" : "none");
        string kopfTreffer = de ? "Treffer/s" : "Hits/s", zusammen = de ? "Alle Türme" : "All towers";
        bool mitTuermen = t.Tuerme > 0;
        bool inSchlacht = t.InSchlacht.Length > 0;
        float wTruppen = Breite(_text, inSchlacht ? t.InSchlacht : truppen), // daneben steht der Abstand zum Gegner
             wVerzaubert = Breite(_text, verzaubert), wStaerke = v != null ? Breite(_text, staerke) + luecke + Breite(_wert, v.Staerke.Text) : 0f;
        if (v != null)
        {
            s1 = Mathf.Max(s1, Breite(_text, gegenueber));
            s2 = Mathf.Max(s2, Breite(_wert, v.Leben.Text), Breite(_wert, v.LebenSumme.Text));
            s3 = Mathf.Max(s3, Breite(_wert, v.Schaden.Text), Breite(_wert, v.SchadenSumme.Text));
        }
        float innen = Mathf.Max(s1 + s2 + s3 + 2f * luecke, Breite(_titel, t.Titel), wTruppen + (v != null ? luecke + Breite(_text, v.Anzahl.Text) : 0f));
        if (mitTuermen)
        {
            s2 = Mathf.Max(s2, Breite(_wert, kopfTreffer), Breite(_wert, t.TurmTreffer));
            s3 = Mathf.Max(s3, Breite(_wert, t.TurmSchaden));
            innen = Mathf.Max(innen, Mathf.Max(s1, Breite(_text, tuerme)) + s2 + s3 + 2f * luecke);
        }
        innen = Mathf.Max(innen, wStaerke, Breite(_text, tuerme));
        innen = Mathf.Max(innen, wVerzaubert + (v != null ? luecke + Breite(_text, v.Verzauberungen.Text) : 0f));
        float trenner = Mathf.Round(4f * ui); // Abstand zwischen Truppen und Türmen
        float zeilen = (v != null ? 8f : 5f) + (inSchlacht ? 1f : 0f) + (v != null && mitTuermen ? 1f : 0f) + (mitTuermen ? 2f : 1f);
        float w = innen + 2f * rand, h = kopf + zeilen * zeile + trenner + 2f * rand;

        // PositionX = rechter Rand: Die Tafel wächst nach links oben und lässt das Bild des Königs frei.
        float x = Mathf.Clamp(Mathf.Round(Mathf.Clamp01(S.EnemyPreviewX.Value) * Screen.width - w), 0f, Mathf.Max(0f, Screen.width - w));
        float y = Mathf.Clamp(Mathf.Round(unten - h), 0f, Mathf.Max(0f, Screen.height - h));
        var tafel = new Rect(x, y, w, h);
        _links = Mathf.Min(_links, x);

        // Unter der Maus fast durchsichtig, damit man die Einheiten dahinter sieht.
        var maus = Input.mousePosition;
        var farbe = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, tafel.Contains(new Vector2(maus.x, Screen.height - maus.y)) ? 0.2f : 1f);
        GUI.Box(tafel, "", Feld);

        x += rand;
        y += rand;
        Schreiben(new Rect(x, y, innen, kopf), t.Titel, _titel);
        y += kopf;
        if (v != null)
        {
            Schreiben(new Rect(x, y, innen, zeile), staerke, _text);
            Farbig(new Rect(x, y, innen, zeile), v.Staerke, _wert);
            y += zeile;
            if (mitTuermen)
            {
                Farbig(new Rect(x, y, innen, zeile), new Anteil(nurTruppen), _text);
                Farbig(new Rect(x, y, innen, zeile), v.StaerkeTruppen, _wert);
                y += zeile;
            }
        }
        Schreiben(new Rect(x, y, innen, zeile), truppen, _text);
        if (inSchlacht)
        {
            y += zeile;
            Schreiben(new Rect(x, y, innen, zeile), t.InSchlacht, _text);
        }
        if (v != null) Farbig(new Rect(x + wTruppen + luecke, y, innen - wTruppen - luecke, zeile), v.Anzahl, _text);
        y += zeile;
        Schreiben(new Rect(x, y, innen, zeile), verzaubert, _text);
        if (v != null) Farbig(new Rect(x + wVerzaubert + luecke, y, innen - wVerzaubert - luecke, zeile), v.Verzauberungen, _text);
        float x3 = x + innen - s3, x2 = x3 - luecke - s2;
        Zeile("", kopfLeben, kopfSchaden);
        Zeile(stark, t.Leben, t.Schaden);
        if (v != null) Vergleichen(v.Leben, v.Schaden);
        Zeile(alle, t.LebenSumme, t.SchadenSumme);
        if (v != null) Vergleichen(v.LebenSumme, v.SchadenSumme);
        y += trenner;
        Zeile(tuerme, mitTuermen ? kopfTreffer : "", mitTuermen ? kopfSchaden : "");
        if (mitTuermen) Zeile(zusammen, t.TurmTreffer, t.TurmSchaden);
        GUI.color = farbe;
        return tafel.y;

        // Zweite Zeile unter den eigenen Werten: Abstand zum Gegner in Prozent
        void Vergleichen(Anteil leben, Anteil schaden)
        {
            y += zeile;
            Farbig(new Rect(x, y, s1, zeile), new Anteil(gegenueber), _text);
            Farbig(new Rect(x2, y, s2, zeile), leben, _wert);
            Farbig(new Rect(x3, y, s3, zeile), schaden, _wert);
        }

        void Zeile(string name, string leben, string schaden)
        {
            y += zeile;
            if (name.Length > 0) Schreiben(new Rect(x, y, innen, zeile), name, _text);
            Schreiben(new Rect(x2, y, s2, zeile), leben, _wert);
            Schreiben(new Rect(x3, y, s3, zeile), schaden, _wert);
        }
    }

    private static void Farbig(Rect r, Anteil a, GUIStyle stil)
    {
        if (a.Text.Length == 0) return;
        var vorher = stil.normal.textColor;
        if (ColorUtility.TryParseHtmlString(a.Farbe, out var farbe)) stil.normal.textColor = farbe;
        Schreiben(r, a.Text, stil);
        stil.normal.textColor = vorher;
    }

    private static float Breite(GUIStyle stil, string text) => Mathf.Ceil(stil.CalcSize(new GUIContent(text)).x) + 1f;

    public static void Schreiben(Rect r, string text, GUIStyle stil)
    {
        _schatten ??= Stil(stil.font, new Color(0f, 0f, 0f, 0.8f), stil.alignment);
        _schatten.fontSize = stil.fontSize;
        _schatten.alignment = stil.alignment;
        _schatten.wordWrap = stil.wordWrap;
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, _schatten);
        GUI.Label(r, text, stil);
    }

    /// <summary>Hintergrund der Tafeln.</summary>
    public static GUIStyle Feld
    {
        get
        {
            if (_feld == null)
            {
                _feld = new GUIStyle(GUI.skin.box) { border = new RectOffset(4, 4, 4, 4) };
                _feld.normal.background = PanelTexture.Create(new Color32(18, 46, 48, 235), new Color32(70, 150, 140, 255), new Color32(8, 22, 24, 255));
            }
            return _feld;
        }
    }

    private static void StileAnlegen(Font schrift)
    {
        _text = Stil(schrift, Color.white, TextAnchor.MiddleLeft);
        _wert = Stil(schrift, Color.white, TextAnchor.MiddleRight);
        _schatten = Stil(schrift, new Color(0f, 0f, 0f, 0.8f), TextAnchor.MiddleLeft);
        _titel = Stil(schrift, new Color(0.95f, 0.76f, 0.19f), TextAnchor.MiddleLeft);
    }

    public static GUIStyle Stil(Font schrift, Color farbe, TextAnchor lage)
    {
        var s = new GUIStyle(GUI.skin.label) { alignment = lage, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) };
        s.normal.textColor = farbe;
        if (schrift != null) s.font = schrift;
        else s.fontStyle = FontStyle.Bold;
        return s;
    }
}
