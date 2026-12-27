using System;
using System.Diagnostics;
using GameplayInterface;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zwei Zeilen unter beiden Balken der Kampfanzeige mit dem augenblicklichen Stand (siehe Kampfzaehler): verbleibendes
/// Leben und Schaden der noch lebenden Einheiten. Beim Gegner steht zusätzlich der höchste Wert eines einzelnen, bei
/// der eigenen Armee die geschätzte Kampfstärke (siehe Kampfstaerke) und der Abstand zum Gegner in Prozent.
/// Zu Beginn stellt das Spiel höchstens 999 Gegner auf (WaveOptionsSo.MaxUnits, das ganze Heer zusammen), dazu kommen
/// Bosse. Im Kampf herbeigerufene Gegner (Warper, Kobolde der Bosse) zählen zusätzlich, es können also mehr werden.
/// </summary>
internal static class Truppenwerte
{
    private const string ZeilenName = "NineKingsTruppenwerte";
    private const float Pause = 0.25f;   // Sekunden zwischen zwei Zählungen
    private const float HoechsteLast = 0.01f; // höchster Anteil der Rechenzeit; dauert eine Zählung lange, folgt die nächste später

    private static GameplayUI_BattleBar _balken;
    private static TMP_Text _zeileGegner, _zeileEigene;
    private static readonly Stopwatch _uhr = new();
    private static float _wiederAb;
    private static double _trefferGegner, _trefferEigene; // Schaden je Treffer aus der vorigen Zählung, 0 = noch keine
    private static bool _fehlerGemeldet;

    /// <summary>Das Spiel hat den Balken neu beschriftet.</summary>
    public static void Balken(GameplayUI_BattleBar balken) => _balken = balken;

    public static void Umschalten()
    {
        var an = Plugin.Settings.BattleInfo;
        an.Value = !an.Value;
        _wiederAb = 0f;
        if (!an.Value)
        {
            Zeigen(_zeileGegner, false);
            Zeigen(_zeileEigene, false);
        }
        if (_balken != null) Truppenzahl.Schreiben(_balken);
        Plugin.Logger.LogInfo("Live Kampf-Info: " + (an.Value ? "an" : "aus"));
    }

    private static void Zeigen(TMP_Text zeile, bool an)
    {
        if (zeile != null && zeile.gameObject.activeSelf != an) zeile.gameObject.SetActive(an);
    }

    /// <summary>Einmal pro Bild. Hängt nicht an der Spielgeschwindigkeit, gilt also auch in der Pause.</summary>
    public static void Tick()
    {
        try
        {
            if (!Plugin.Settings.BattleInfo.Value)
            {
                // Ausgeschaltet wird nichts gezählt. Das Ausblenden greift auch, wenn die Konfiguration neu geladen wurde.
                if (Time.unscaledTime < _wiederAb) return;
                _wiederAb = Time.unscaledTime + 1f;
                Zeigen(_zeileGegner, false);
                Zeigen(_zeileEigene, false);
                return;
            }
            if (Time.unscaledTime < _wiederAb) return;
            _wiederAb = Time.unscaledTime + Pause;
            if (_balken == null || !_balken.gameObject.activeInHierarchy)
            {
                _trefferGegner = _trefferEigene = 0;
                return;
            }
            var regeln = Core.Wave.Options;
            if (regeln == null) return;

            // Entity.Damage kürzt jeden Treffer auf StrengthCap, auch die der Gegner. Das Leben kürzt das Spiel selbst.
            double grenzeLeben = regeln.EnemyHPCap > 0 ? regeln.EnemyHPCap : double.MaxValue;
            double grenzeSchaden = regeln.StrengthCap > 0 ? regeln.StrengthCap : double.MaxValue;
            _uhr.Restart();
            var gegner = Kampfzaehler.Zaehlen(Core.Wave.Enemies, grenzeSchaden, _trefferEigene);
            var eigene = Kampfzaehler.Zaehlen(Core.Wave.Allies, grenzeSchaden, _trefferGegner);
            _wiederAb = Time.unscaledTime + Mathf.Max(Pause, (float)_uhr.Elapsed.TotalSeconds / HoechsteLast);
            if (gegner.Lebend == 0 && eigene.Lebend == 0) return; // Kampf vorbei: letzte Werte stehen lassen

            // Die Haltbarkeit hängt vom Schaden der anderen Seite ab. Der steht erst nach der ersten Zählung fest.
            var staerke = _trefferGegner > 0 && _trefferEigene > 0 ? Kampfstaerke.Vergleich(eigene, gegner) : default;
            _trefferGegner = gegner.SchadenJeTreffer;
            _trefferEigene = eigene.SchadenJeTreffer;

            Truppenzahl.Schreiben(_balken);
            bool de = Spielsprache.Deutsch;
            string leben = de ? "Leben" : "Health", schaden = de ? "Schaden" : "Damage";
            Schreiben(ref _zeileGegner, _balken.m_EnemySliderKingName, _balken.m_EnemySlider,
                Gegner(leben, gegner.Leben, grenzeLeben, gegner.LebenSumme, de) + "\n"
                + Gegner(schaden, gegner.Schaden, grenzeSchaden, gegner.SchadenSumme, de));
            Schreiben(ref _zeileEigene, _balken.m_AllySliderKingName, _balken.m_PlayerSlider,
                (de ? "Kampfstärke zum Gegner: " : "Strength vs. enemy: ") + (string.IsNullOrEmpty(staerke.Text) ? "-" : (de ? "ca. " : "approx. ") + Farbig(staerke)) + "\n"
                + Eigene(leben, eigene.LebenSumme, gegner.LebenSumme) + " | " + Eigene(schaden, eigene.SchadenSumme, gegner.SchadenSumme));
        }
        catch (Exception e)
        {
            _wiederAb = Time.unscaledTime + 5f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Truppenwerte: " + e.Message);
        }
    }

    private static string Gegner(string titel, double hoechster, double grenze, double summe, bool de)
        => $"{titel}: {(hoechster >= grenze ? "" : "max. ")}{Heereswerte.Hoechster(hoechster, grenze)} | {(de ? "gesamt" : "total")} {Heereswerte.Zahl(summe)}";

    private static string Eigene(string titel, double summe, double gegner)
    {
        string text = $"{titel}: {Heereswerte.Zahl(summe)}";
        var a = Anteil.Von(summe, gegner).Farblos;
        return a.Text.Length == 0 ? text : text + "  " + Farbig(a);
    }

    private static string Farbig(Anteil a)
    {
        string farbe = a.Richtung > 0 ? "#80E66B" : a.Richtung < 0 ? "#FF7866" : "#B8C7C7"; // wie auf den Tafeln vor dem Kampf
        return $"<color={farbe}>{a.Text}</color>";
    }

    private static void Schreiben(ref TMP_Text zeile, TMP_Text vorlage, UnityEngine.UI.Slider balken, string text)
    {
        if (zeile == null) zeile = Anlegen(vorlage, balken);
        Zeigen(zeile, true);
        if (zeile != null && zeile.text != text) zeile.text = text;
    }

    /// <summary>Kopie des Königsnamens über dem Balken: gleiche Schrift und Kontur, passt sich der Spielsprache an.</summary>
    private static TMP_Text Anlegen(TMP_Text vorlage, UnityEngine.UI.Slider balken)
    {
        if (vorlage == null || balken == null) return null;

        var go = UnityEngine.Object.Instantiate(vorlage.gameObject, balken.transform);
        go.name = ZeilenName;
        var r = go.GetComponent<RectTransform>();
        // Der sichtbare Balken füllt nur die mittlere Hälfte der Höhe. Darunter bleiben gut 60 Einheiten bis zum Bildschirmrand.
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, 12f);
        r.sizeDelta = new Vector2(80f, 56f);
        r.localScale = Vector3.one;

        var t = go.GetComponent<TMP_Text>();
        t.color = Color.white;
        t.richText = true;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12f;
        t.fontSizeMax = 28f;
        t.raycastTarget = false;
        go.SetActive(true);
        return t;
    }
}
