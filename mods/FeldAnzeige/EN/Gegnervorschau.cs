using System;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Tafeln vor dem Kampf. Gegner: gegen welchen König es geht, wie viele Truppen er hat sowie Leben und Schaden der
/// stärksten Einheit und aller Truppen zusammen. Das Spiel stellt das Heer schon auf, wenn die Kartenauswahl
/// schließt (Wave.SpawnWave), also bevor man seine Karten legt. Die Tafel steht von da an rechts über dem
/// Bild des Königs und verschwindet, sobald der Kampf beginnt (GameplayData.Running).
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
    }

    private static readonly Inhalt _gegner = new();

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
            _zeigeGegner = frei && S.EnemyPreview.Value && Zaehlen();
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
        if (!_zaehler.Weiter(nurLebende: false)) return _bereit;

        _wiederAb = Time.unscaledTime + Pause;
        _bereit = _zaehler.Anzahl > 0;
        if (!_bereit) return false;
        _gegner.Titel = (Spielsprache.Deutsch ? "Gegner: " : "Enemy: ") + Koenig();
        _gegner.Anzahl = PercentMode.FormatNumber(_zaehler.Anzahl);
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
    public static void Zeichnen(Font schrift)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (_titel == null) StileAnlegen(schrift);

        // PositionY = unterer Rand der unteren Tafel. Die eigene Armee steht über den Gegnern oder an deren Stelle.
        float unten = Mathf.Clamp01(S.EnemyPreviewY.Value) * Screen.height;
        _oben = unten;
        if (_zeigeGegner) _oben = Tafel(_gegner, unten);
        if (_zeigeEigene) _oben = Tafel(EigeneArmee.Werte, _zeigeGegner ? _oben - Mathf.Round(8f * Schrift.Aufloesung) : unten);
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

        float rand = Mathf.Round(10f * ui), luecke = Mathf.Round(16f * ui);
        float zeile = Mathf.Round(22f * ui), kopf = Mathf.Round(28f * ui);
        float s1 = Mathf.Max(Breite(_text, stark), Breite(_text, alle));
        float s2 = Mathf.Max(Breite(_wert, kopfLeben), Mathf.Max(Breite(_wert, t.Leben), Breite(_wert, t.LebenSumme)));
        float s3 = Mathf.Max(Breite(_wert, kopfSchaden), Mathf.Max(Breite(_wert, t.Schaden), Breite(_wert, t.SchadenSumme)));
        float innen = Mathf.Max(s1 + s2 + s3 + 2f * luecke, Mathf.Max(Breite(_titel, t.Titel), Breite(_text, truppen)));
        float w = innen + 2f * rand, h = kopf + 4f * zeile + 2f * rand;

        // PositionX = rechter Rand: Die Tafel wächst nach links oben und lässt das Bild des Königs frei.
        float x = Mathf.Clamp(Mathf.Round(Mathf.Clamp01(S.EnemyPreviewX.Value) * Screen.width - w), 0f, Mathf.Max(0f, Screen.width - w));
        float y = Mathf.Clamp(Mathf.Round(unten - h), 0f, Mathf.Max(0f, Screen.height - h));
        var tafel = new Rect(x, y, w, h);

        // Unter der Maus fast durchsichtig, damit man die Einheiten dahinter sieht.
        var maus = Input.mousePosition;
        var farbe = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, tafel.Contains(new Vector2(maus.x, Screen.height - maus.y)) ? 0.2f : 1f);
        GUI.Box(tafel, "", Feld);

        x += rand;
        y += rand;
        Schreiben(new Rect(x, y, innen, kopf), t.Titel, _titel);
        y += kopf;
        Schreiben(new Rect(x, y, innen, zeile), truppen, _text);
        float x3 = x + innen - s3, x2 = x3 - luecke - s2;
        Zeile("", kopfLeben, kopfSchaden);
        Zeile(stark, t.Leben, t.Schaden);
        Zeile(alle, t.LebenSumme, t.SchadenSumme);
        GUI.color = farbe;
        return tafel.y;

        void Zeile(string name, string leben, string schaden)
        {
            y += zeile;
            if (name.Length > 0) Schreiben(new Rect(x, y, s1, zeile), name, _text);
            Schreiben(new Rect(x2, y, s2, zeile), leben, _wert);
            Schreiben(new Rect(x3, y, s3, zeile), schaden, _wert);
        }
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
