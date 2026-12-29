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
        public bool MitTuermen; // Basis oder Türme greifen selbst an
        public string Basis = "", Tuerme = ""; // ganze Zeilen, leer = keine
    }

    internal struct Zahlen
    {
        public double Anzahl, Leben, Schaden, LebenSumme, SchadenSumme, Angriffe, SchadenJeTreffer;
        public double Verzauberungen; // je Einheit
        public readonly double LebenJeZiel => Anzahl > 0 ? LebenSumme / Anzahl : 0;
        public double Froesche, Kinder; // Anteile, siehe Erlasse
        public System.Collections.Generic.List<(double Leben, long Stahlmantel, bool Bomber)> Einheiten;
        public System.Collections.Generic.List<Trupp> Trupps;
        public Dichte Orte;
        public string Arten; // „Soldier 120, Warper 8“
        public double AngriffeAnteil; // wegen Froesche und Kinder, 1 = alle greifen voll an

        /// <summary>Treffer, die alle Gegner zusammen aushalten, wenn jeder so viel Schaden macht.</summary>
        public readonly double Haltbar(double schadenJeTreffer)
        {
            double summe = 0, bomber = 0;
            foreach (var e in Einheiten)
            {
                double voll = Kampfstaerke.Haltbar(e.Leben, e.Stahlmantel, schadenJeTreffer);
                double haltbar = Kinder > 0 ? (1 - Kinder) * voll + Kinder * Kampfstaerke.Haltbar(e.Leben / 2, e.Stahlmantel, schadenJeTreffer) : voll;
                if (e.Bomber) bomber += haltbar;
                else summe += haltbar;
            }
            summe = Flaeche.OhneBomber(summe, bomber);
            // Ein Frosch hält einen Treffer aus.
            return (1 - Froesche) * summe + Froesche * Einheiten.Count;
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
            bool protokoll = S.BattleRecord.Value || Lernen.An;
            bool gegner = frei && (S.EnemyPreview.Value || S.OwnPreview.Value || protokoll) && Zaehlen(); // die eigene Tafel vergleicht damit
            _zeigeGegner = gegner && S.EnemyPreview.Value;
            _zeigeEigene = frei && (S.OwnPreview.Value || protokoll) && EigeneArmee.Bereit() && S.OwnPreview.Value;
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
        // Wer den Kampf mit halben Werten beginnt, greift halb so oft mit halbem Schaden an. Frösche zählen nicht als Angreifer.
        double froesche = Erlasse.Froesche, kinder = Erlasse.Kinder;
        double anteil = (1 - froesche) * (1 - kinder / 2), angriffe = _zaehler.Angriffe * anteil, minderung = (1 - froesche) * (1 - kinder * 3 / 4);
        // Die Bomber zählen beim durchschnittlichen Schaden mit, als griffen sie laufend an.
        double schnittAngriffe = angriffe + _zaehler.AngriffeBomber * anteil, schadenSumme = (_zaehler.AngriffeSchaden + _zaehler.BomberSchaden) * minderung;
        _gegner.Werte = new Zahlen
        {
            Anzahl = _zaehler.Anzahl, Leben = _zaehler.Leben, Schaden = _zaehler.Schaden,
            LebenSumme = _zaehler.LebenSumme, SchadenSumme = _zaehler.SchadenSumme,
            Angriffe = angriffe, SchadenJeTreffer = schnittAngriffe > 0 ? schadenSumme / schnittAngriffe : 0, Froesche = froesche, Kinder = kinder,
            Einheiten = _zaehler.Einheiten, Trupps = _zaehler.Trupps, Orte = _zaehler.Orte,
            Arten = string.Join(", ", System.Linq.Enumerable.Select(_zaehler.Arten, a => a.Key + " " + a.Value)), AngriffeAnteil = anteil, Verzauberungen = _zaehler.Verzauberungen / _zaehler.Anzahl,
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
    internal static string Koenig()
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
    /// <param name="obenFrei">Unterkante der Schalter oben rechts, darunter ist Platz für die Tafeln.</param>
    public static void Zeichnen(Font schrift, float kartenRechts, float obenFrei)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (_titel == null) StileAnlegen(schrift);
        var lage = (Screen.width, Screen.height, _zeigeGegner, _zeigeEigene, S.EnemyPreviewX.Value, S.EnemyPreviewY.Value);
        if (Time.unscaledTime >= _anordnenAb || lage != _lage)
        {
            _lage = lage;
            _anordnenAb = Time.unscaledTime + 0.1f;
            Anordnen(kartenRechts, obenFrei, out _unten, out _groesse);
        }
        float unten = _unten, groesse = _groesse;

        // Die eigene Armee steht über den Gegnern oder an deren Stelle.
        _oben = unten;
        if (_zeigeGegner) _oben = Tafel(_gegner, unten, groesse, true).y;
        if (_zeigeEigene) _oben = Tafel(EigeneArmee.Werte, _zeigeGegner ? _oben - Luecke(groesse) : unten, groesse, true).y;
    }

    private static (int, int, bool, bool, float, float) _lage;
    private static float _anordnenAb, _unten, _groesse = 1f;

    private static float Luecke(float groesse) => Mathf.Round(8f * Schrift.Aufloesung * groesse);

    private const float GanzUnten = 0.985f;

    /// <summary>
    /// Unterkante und Größe der Tafeln. Ganz unten verdecken sie am wenigsten vom Spielfeld, deshalb hat diese Lage Vorrang,
    /// notfalls etwas kleiner. Eine selbst eingestellte Höhe gilt immer.
    /// </summary>
    private static void Anordnen(float kartenRechts, float obenFrei, out float unten, out float groesse)
    {
        float hoehe = S.EnemyPreviewY.Value;
        bool standard = Mathf.Abs(hoehe - FieldSettings.EnemyPreviewYDefault) < 0.0005f, tausch = KoenigTauschSichtbar();
        float schriftgroesse = 16f * Schrift.Aufloesung;
        if (standard && !tausch && !KoenigSichtbar())
        {
            unten = Mathf.Round(GanzUnten * Screen.height);
            foreach (float g in Spielfeld.Groessen)
                if (Spielfeld.Lesbar(g, schriftgroesse) && Passt(unten, g, kartenRechts, obenFrei)) { groesse = g; return; }
        }
        unten = Mathf.Round(Mathf.Clamp01(tausch ? Mathf.Min(hoehe, UeberTausch) : hoehe) * Screen.height);
        groesse = 1f;
        foreach (float g in Spielfeld.Groessen)
        {
            if (!Spielfeld.Lesbar(g, schriftgroesse)) break;
            groesse = g; // passt keine, bleibt die kleinste lesbare
            if (Passt(unten, g, 0f, obenFrei)) break;
        }
    }

    /// <summary>true = die Tafeln verdecken so weder Felder noch Handkarten oder Schalter.</summary>
    private static bool Passt(float unten, float groesse, float kartenRechts, float obenFrei)
    {
        Rect eine = default, andere = default;
        if (_zeigeGegner) eine = Tafel(_gegner, unten, groesse, false);
        if (_zeigeEigene) andere = Tafel(EigeneArmee.Werte, _zeigeGegner ? eine.y - Luecke(groesse) : unten, groesse, false);
        return (!_zeigeGegner || Frei(eine)) && (!_zeigeEigene || Frei(andere));

        bool Frei(Rect r) => r.x >= kartenRechts && r.y >= obenFrei && Spielfeld.Frei(r);
    }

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

    /// <summary>Eine Tafel messen oder zeichnen. Rückgabe: ihre Fläche.</summary>
    private static Rect Tafel(Inhalt t, float unten, float groesse, bool zeichnen)
    {
        float ui = Schrift.Aufloesung * groesse;
        _titel.fontSize = Mathf.RoundToInt(20f * ui);
        _text.fontSize = _wert.fontSize = Mathf.RoundToInt(16f * ui);

        bool de = Spielsprache.Deutsch;
        string kopfLeben = de ? "Leben" : "Health", kopfSchaden = de ? "Schaden" : "Damage";
        string stark = de ? "Stärkste Einheit" : "Strongest unit", alle = de ? "Alle Truppen" : "All troops";
        string staerke = de ? "Gesamtstärke zum Gegner (ca.)" : "Total strength vs. enemy (approx.)", nurTruppen = de ? "davon nur Truppen" : "troops only";
        string truppen = (de ? "Truppen: " : "Troops: ") + t.Anzahl;
        string basis = t.Basis.Length > 0 ? t.Basis : de ? "Basis und Türme: keine" : "Base and towers: none";
        bool inSchlacht = t.InSchlacht.Length > 0, mitTuermen = t.MitTuermen;

        float rand = Mathf.Round(10f * ui), luecke = Mathf.Round(16f * ui), klein = Mathf.Round(6f * ui);
        float zeile = Mathf.Round(21f * ui), kopf = Mathf.Round(26f * ui), trenner = Mathf.Round(4f * ui);

        // Der Abstand zum Gegner steht in Klammern hinter jedem Wert.
        var v = t.Vergleich;
        Anteil anzahl = default, verzaubert = default, leben = default, schaden = default, lebenSumme = default, schadenSumme = default;
        if (v != null)
        {
            anzahl = v.Anzahl.InKlammern;
            verzaubert = v.Verzauberungen.InKlammern;
            leben = v.Leben.InKlammern;
            schaden = v.Schaden.InKlammern;
            lebenSumme = v.LebenSumme.InKlammern;
            schadenSumme = v.SchadenSumme.InKlammern;
        }

        // Spalten: Beschriftung, Leben, Abstand, Schaden, Abstand
        float s1 = Mathf.Max(Breite(_text, stark), Breite(_text, alle));
        float s2 = Mathf.Max(Breite(_wert, kopfLeben), Breite(_wert, t.Leben), Breite(_wert, t.LebenSumme));
        float s3 = Mathf.Max(Breite(_wert, kopfSchaden), Breite(_wert, t.Schaden), Breite(_wert, t.SchadenSumme));
        float a2 = Mathf.Max(Dahinter(leben), Dahinter(lebenSumme)), a3 = Mathf.Max(Dahinter(schaden), Dahinter(schadenSumme));
        float innen = Mathf.Max(s1 + luecke + s2 + a2 + luecke + s3 + a3, Breite(_titel, t.Titel), Breite(_text, basis), Breite(_text, t.Tuerme));
        innen = Mathf.Max(innen, Breite(_text, truppen) + (inSchlacht ? 0f : Dahinter(anzahl)), Breite(_text, t.InSchlacht) + Dahinter(anzahl), Breite(_text, t.Verzauberungen) + Dahinter(verzaubert));
        if (v != null) innen = Mathf.Max(innen, Breite(_text, staerke) + luecke + Breite(_wert, v.Staerke.Text), Breite(_text, Kampfstaerke.Hinweis), Breite(_text, Kampfstaerke.NurSchaetzung));

        int zeilen = 6 + (inSchlacht ? 1 : 0) + (v != null ? 3 : 0) + (v != null && mitTuermen ? 1 : 0) + (t.Tuerme.Length > 0 ? 1 : 0);
        float w = innen + 2f * rand, h = kopf + zeilen * zeile + trenner + 2f * rand;

        // PositionX = rechter Rand: Die Tafel wächst nach links oben und lässt das Bild des Königs frei.
        float x = Mathf.Clamp(Mathf.Round(Mathf.Clamp01(S.EnemyPreviewX.Value) * Screen.width - w), 0f, Mathf.Max(0f, Screen.width - w));
        float y = Mathf.Clamp(Mathf.Round(unten - h), 0f, Mathf.Max(0f, Screen.height - h));
        var tafel = new Rect(x, y, w, h);
        if (!zeichnen || Spieltexte.Verdeckt(tafel)) return tafel;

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
            Farbig(new Rect(x, y, innen, zeile), v.Staerke, _wert);
            Text(staerke, default);
            if (mitTuermen)
            {
                Farbig(new Rect(x, y, innen, zeile), v.StaerkeTruppen, _wert);
                Farbig(new Rect(x, y, innen, zeile), new Anteil(nurTruppen), _text);
                y += zeile;
            }
            Text(Kampfstaerke.Hinweis, default);
            Text(Kampfstaerke.NurSchaetzung, default);
        }
        Text(truppen, inSchlacht ? default : anzahl);
        if (inSchlacht) Text(t.InSchlacht, anzahl);
        Text(t.Verzauberungen, verzaubert);
        float x2 = x + s1 + luecke, x3 = x + innen - a3 - s3;
        Spalten("", kopfLeben, default, kopfSchaden, default);
        Spalten(stark, t.Leben, leben, t.Schaden, schaden);
        Spalten(alle, t.LebenSumme, lebenSumme, t.SchadenSumme, schadenSumme);
        y += trenner;
        Text(basis, default);
        if (t.Tuerme.Length > 0) Text(t.Tuerme, default);
        GUI.color = farbe;
        return tafel;

        float Dahinter(Anteil a) => string.IsNullOrEmpty(a.Text) ? 0f : klein + Breite(_text, a.Text);

        void Text(string text, Anteil abstand)
        {
            Schreiben(new Rect(x, y, innen, zeile), text, _text);
            float b = Breite(_text, text) + klein;
            Farbig(new Rect(x + b, y, innen - b, zeile), abstand, _text);
            y += zeile;
        }

        void Spalten(string name, string wert2, Anteil abstand2, string wert3, Anteil abstand3)
        {
            if (name.Length > 0) Schreiben(new Rect(x, y, s1, zeile), name, _text);
            Schreiben(new Rect(x2, y, s2, zeile), wert2, _wert);
            Farbig(new Rect(x2 + s2 + klein, y, a2, zeile), abstand2, _text);
            Schreiben(new Rect(x3, y, s3, zeile), wert3, _wert);
            Farbig(new Rect(x3 + s3 + klein, y, a3, zeile), abstand3, _text);
            y += zeile;
        }
    }

    private static void Farbig(Rect r, Anteil a, GUIStyle stil)
    {
        if (string.IsNullOrEmpty(a.Text)) return;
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
