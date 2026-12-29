using System;
using System.Diagnostics;
using GameplayInterface;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zeilen unter beiden Balken der Kampfanzeige mit dem augenblicklichen Stand (siehe Kampfzaehler): verbleibendes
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
    // Aus der vorigen Zählung, 0 = noch keine: Schaden je Treffer und Leben je Ziel beider Seiten
    private static double _trefferGegner, _trefferEigene, _trefferTruppen, _lebenGegner, _lebenEigene;
    private static long _zieleGegner, _zieleEigene;
    private static Anteil? _staerke, _nurTruppen; // letzter Vergleich in diesem Kampf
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

    /// <summary>true = gekämpft wird gegen die Armee eines anderen Spielers, dort gelten dessen Erlasse.</summary>
    public static bool Mehrspieler
    {
        get
        {
            var gegner = Core.Wave.Enemies;
            var erster = gegner != null && gegner.Count > 0 ? gegner[0] : null;
            return erster != null && erster.IsMultiplayerEnemy;
        }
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
                _trefferGegner = _trefferEigene = _trefferTruppen = _lebenGegner = _lebenEigene = 0;
                _zieleGegner = _zieleEigene = 0;
                _staerke = _nurTruppen = null;
                return;
            }
            var regeln = Core.Wave.Options;
            if (regeln == null) return;

            // Entity.Damage kürzt jeden Treffer auf StrengthCap, auch die der Gegner. Das Leben kürzt das Spiel selbst.
            double grenzeLeben = regeln.EnemyHPCap > 0 ? regeln.EnemyHPCap : double.MaxValue;
            double grenzeSchaden = regeln.StrengthCap > 0 ? regeln.StrengthCap : double.MaxValue;
            _uhr.Restart();
            IntPtr wall = Core.Entities.Walls.Instance?.Pointer ?? IntPtr.Zero;
            bool mitFlaeche = Flaeche.Einrechnen;
            Dichte orteGegner = mitFlaeche ? Kampfzaehler.Orte(Core.Wave.Enemies) : null, orteEigene = mitFlaeche ? Kampfzaehler.Orte(Core.Wave.Allies, wall) : null;
            var gegner = Kampfzaehler.Zaehlen(Core.Wave.Enemies, grenzeSchaden, _trefferEigene, _trefferTruppen, _lebenEigene, _zieleEigene,
                Erlasse.Kritisch(Mehrspieler), 1, true, orteEigene);
            var eigene = Kampfzaehler.Zaehlen(Core.Wave.Allies, grenzeSchaden, _trefferGegner, _trefferGegner, _lebenGegner, _zieleGegner,
                Erlasse.Kritisch(), Erlasse.Balliste, false, orteGegner, wall);
            var tuerme = Tuerme.Zaehlen(true, grenzeLeben, grenzeSchaden, gegner.LebenJeZiel, gegner.Ziele, orteGegner);
            if (mitFlaeche)
            {
                // Wer noch kein Ziel hat, bekommt den Weg zu den Gegnern wie vor dem Kampf.
                gegner.Verlauf.Dazu(Kampfverlauf.Planen(new(gegner.OhneZiel.Values), new(eigene.Trupps.Values)));
                eigene.Verlauf.Dazu(Kampfverlauf.Planen(new(eigene.OhneZiel.Values), new(gegner.Trupps.Values)));
            }
            _wiederAb = Time.unscaledTime + Mathf.Max(Pause, (float)_uhr.Elapsed.TotalSeconds / HoechsteLast);
            if (gegner.Lebend == 0 && eigene.Lebend == 0) return; // Kampf vorbei: letzte Werte stehen lassen

            eigene.Verlauf.JeTreffer = _trefferEigene;
            gegner.Verlauf.JeTreffer = _trefferGegner;
            // Die Haltbarkeit hängt vom Schaden der anderen Seite ab. Der steht erst nach der ersten Zählung fest.
            double angriffe = eigene.Angriffe + tuerme.Treffer;
            Anteil staerke = default, nurTruppen = default;
            bool mitWeg = Plugin.Settings.CountReach.Value;
            bool nurMauer = eigene.Lebend == 0 && tuerme.Mauer > 0 && tuerme.Treffer > 0; // Türme und Burg kämpfen allein weiter
            if (mitWeg && (Core.Wave.Data?.CombatOn != true || (eigene.Verlauf.Leer && !nurMauer) || gegner.Verlauf.Leer))
            {
                // Aufmarsch oder ein Augenblick ohne Ziele: Wie lange die Wege sind, steht noch nicht fest. So lange gilt der letzte Stand.
                staerke = _staerke ?? EigeneArmee.Werte.Vergleich?.Staerke ?? default;
                nurTruppen = tuerme.Treffer > 0 ? _nurTruppen ?? EigeneArmee.Werte.Vergleich?.StaerkeTruppen ?? default : default;
            }
            else if (_trefferGegner > 0 && _trefferEigene > 0)
            {
                double mauer = tuerme.Mauer > 0 ? Kampfstaerke.Haltbar(tuerme.Mauer, 0, _trefferGegner) : 0;
                var alle = eigene.Verlauf;
                var verstaerkung = tuerme.Verstaerkung(_trefferGegner, gegner.LebenJeZiel, _trefferEigene);
                if (mitWeg && (tuerme.Treffer > 0 || verstaerkung.Count > 0))
                {
                    alle = new Kampfverlauf().Dazu(eigene.Verlauf);
                    foreach (var t in tuerme.Trupps) alle.Dazu(t.Angriffe, 0, t.MitAdrenalin, t.Hoechstens, t.Weitere);
                    foreach (var t in verstaerkung) alle.Dazu(0, 0, 0, 0, 0, t.Nachschub, 0, 0, t.NachschubAdrenalin);
                }
                double gelernt = Lernen.Faktor(tuerme.Mauer > 0 || Kampfprotokoll.MitMauer);
                alle.MitMauer(mauer, tuerme.Mauer, eigene.AngriffeSchaden, tuerme.TrefferSchaden);
                if (mauer > 0) alle.Betaeubung = Fallen.JeGegner(Fallen.Sekunden(0), gegner.Lebend);
                double verhaeltnis = Kampfstaerke.Verhaeltnis(angriffe, eigene.Haltbar + mauer, gegner.Angriffe, gegner.Haltbar, alle, gegner.Verlauf, false, eigene.Ziele, gegner.Ziele) * gelernt;
                staerke = Kampfstaerke.Abstand(verhaeltnis);
                if (tuerme.Treffer > 0) nurTruppen = Kampfstaerke.Abstand(Kampfstaerke.Verhaeltnis(eigene.Angriffe, eigene.Haltbar, gegner.Angriffe, gegner.HaltbarOhneTuerme, eigene.Verlauf, gegner.Verlauf, false, eigene.Ziele, gegner.Ziele) * gelernt);
                _staerke = staerke;
                _nurTruppen = nurTruppen;
                Kampfprotokoll.Kampfstand(verhaeltnis);
            }
            _trefferGegner = gegner.SchadenJeTreffer;
            _trefferEigene = angriffe > 0 ? (eigene.AngriffeSchaden + tuerme.TrefferSchaden) / angriffe : 0;
            _trefferTruppen = eigene.SchadenJeTreffer;
            _lebenGegner = gegner.LebenJeZiel;
            _lebenEigene = eigene.LebenJeZiel;
            _zieleGegner = gegner.Ziele;
            _zieleEigene = eigene.Ziele;

            Truppenzahl.Schreiben(_balken);
            bool de = Spielsprache.Deutsch;
            string leben = de ? "Leben" : "Health", schaden = de ? "Schaden" : "Damage", verzauberungen = de ? "Verzauberungen je Einheit" : "Enchantments per unit";
            double eigeneVerzauberungen = eigene.VerzauberungenJeEinheit;
            var mehrVerzauberungen = Anteil.Von(eigeneVerzauberungen, gegner.VerzauberungenJeEinheit).InKlammern;
            bool mitTuermen = tuerme.Treffer > 0;
            Schreiben(ref _zeileGegner, _balken.m_EnemySliderKingName, _balken.m_EnemySlider,
                Gegner(leben, gegner.Leben, grenzeLeben, gegner.LebenSumme, de) + "\n"
                + Gegner(schaden, gegner.Schaden, grenzeSchaden, gegner.SchadenSumme, de) + "\n"
                + verzauberungen + ": " + Heereswerte.Zahl(gegner.VerzauberungenJeEinheit));
            Schreiben(ref _zeileEigene, _balken.m_AllySliderKingName, _balken.m_PlayerSlider,
                "<size=120%>" + (de ? "Gesamtstärke zum Gegner: " : "Total strength vs. enemy: ") + (string.IsNullOrEmpty(staerke.Text) ? "-" : (de ? "ca. " : "approx. ") + Farbig(staerke)) + "</size>"
                + (string.IsNullOrEmpty(nurTruppen.Text) ? "" : (de ? "  (nur Truppen " : "  (troops only ") + Farbig(nurTruppen) + ")") + "  " + Kampfstaerke.HinweisKurz + "\n"
                + (mitTuermen ? (de ? "Truppen: " : "Troops: ") : "") + Eigene(leben, eigene.LebenSumme, gegner.LebenSumme) + " | " + Eigene(schaden, eigene.SchadenSumme, gegner.SchadenSumme)
                + " | " + verzauberungen + ": " + Heereswerte.Zahl(eigeneVerzauberungen) + (mehrVerzauberungen.Text.Length == 0 ? "" : " " + Farbig(mehrVerzauberungen))
                + (mitTuermen ? "\n" + tuerme.BasisText(grenzeSchaden) + " | " + tuerme.TurmText(grenzeSchaden) : ""));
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
        var a = Anteil.Von(summe, gegner).InKlammern;
        return a.Text.Length == 0 ? text : text + " " + Farbig(a);
    }

    private static string Farbig(Anteil a)
        => $"<color={a.Farbe}>{a.Text}</color>";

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
        r.sizeDelta = new Vector2(80f, 60f);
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
