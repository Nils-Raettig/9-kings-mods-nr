using System;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Werte der eigenen Armee für die Tafel vor dem Kampf, zusammengezählt aus allen Truppenfeldern. Die Einheiten eines
/// Felds haben dieselben Werte, deshalb genügt es, die einer einzigen zu lesen (wie im Info-Fenster des Spiels).
/// Von jedem Feld ziehen höchstens KingdomAreaPhysicalTroopCap (4.999) Einheiten in den Kampf, nur diese zählen.
/// </summary>
internal static class EigeneArmee
{
    private const float Pause = 0.5f; // Sekunden zwischen zwei Durchgängen

    private static float _wiederAb;
    private static bool _bereit;

    private static FieldSettings S => Plugin.Settings;

    public static Gegnervorschau.Inhalt Werte { get; } = new();

    /// <summary>Durchschnittliches Leben einer eigenen Einheit bzw. Gruppe, 0 = noch nicht gezählt.</summary>
    public static double LebenJeZiel { get; private set; }

    /// <summary>Einheiten bzw. Gruppen der eigenen Armee. Mehr Ziele auf einmal können Gegner nicht treffen.</summary>
    public static long Ziele { get; private set; }

    public static void Umschalten()
    {
        S.OwnPreview.Value = !S.OwnPreview.Value;
        _wiederAb = 0f;
        Plugin.Logger.LogInfo("Eigene Armee vor dem Kampf: " + (S.OwnPreview.Value ? "an" : "aus"));
    }

    /// <summary>Beim nächsten Aufruf neu zählen (die Werte des Gegners haben sich geändert).</summary>
    public static void Auffrischen() => _wiederAb = 0f;

    /// <summary>Werte bei Bedarf auffrischen. true = es gibt eigene Truppen.</summary>
    public static bool Bereit()
    {
        if (Time.unscaledTime < _wiederAb) return _bereit;
        _wiederAb = Time.unscaledTime + Pause;
        _bereit = Zaehlen();
        return _bereit;
    }

    /// <summary>
    /// Verzauberungen auf allen eigenen Feldern, so wie sie das Spiel dort anzeigt. Bücher (Schilde, Schwerter) zählt das
    /// Spiel nicht dazu.
    /// </summary>
    private static long AufFeldern(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<KingdomArea> felder)
    {
        long summe = 0;
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced) continue;
            var karten = feld.CardEffects?.Cards;
            for (int n = 0; karten != null && n < karten.Length; n++)
            {
                var karte = karten[n] == null ? null : karten[n].TryCast<Core.Itens.SpellSo>();
                if (karte != null && !karte.ShowAsTome) summe += feld.CardEffects.UsedCount(karte);
            }
        }
        return summe;
    }

    private static bool Zaehlen()
    {
        var felder = KingdomAreaManager.areas;
        var regeln = Core.Wave.Options;
        if (felder == null || regeln == null) return false;

        // Dieselben Grenzen gelten im Kampf für jede eigene Einheit (siehe Heereswerte).
        double grenzeLeben = regeln.HPCap, grenzeSchaden = regeln.StrengthCap;
        double leben = 0, schaden = 0, lebenSumme = 0, schadenSumme = 0;
        long anzahl = 0, alle = 0;
        var kampf = new Heeresstand(); // nur die Werte für die Kampfstärke
        var gegner = Gegnervorschau.Gegner;
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || !feld.IsTroop) continue;
            var einheit = feld.GetFirstAlive();
            if (einheit == null) continue;
            var stand = Kampfzaehler.Feld(feld.InPlot, einheit.GetMaxHP(), einheit.GetAttackStrength(), grenzeLeben, grenzeSchaden,
                einheit.GetPlayData(false), gegner?.SchadenJeTreffer ?? 0, gegner?.LebenJeZiel ?? 0, einheit.TryCast<Core.Entities.Troop>(), (long)(gegner?.Anzahl ?? 0));
            if (stand.Lebend == 0) continue;
            anzahl += stand.Lebend;
            alle += Math.Max(stand.Lebend, (long)feld.GetTroopCount()); // auch die, die nicht mehr aufs Schlachtfeld passen
            leben = Math.Max(leben, stand.Leben);
            schaden = Math.Max(schaden, stand.Schaden);
            lebenSumme += stand.LebenSumme;
            schadenSumme += stand.SchadenSumme;
            kampf.Angriffe += stand.Angriffe;
            kampf.AngriffeSchaden += stand.AngriffeSchaden;
            kampf.AngriffeSchwaechend += stand.AngriffeSchwaechend;
            kampf.Haltbar += stand.Haltbar;
            kampf.Ziele += stand.Ziele;
            kampf.Verzauberungen += stand.Verzauberungen;
        }
        if (anzahl == 0) return false;
        kampf.LebenSumme = lebenSumme;
        LebenJeZiel = kampf.LebenJeZiel;
        Ziele = kampf.Ziele;

        var tuerme = Tuerme.Zaehlen(false, grenzeLeben, grenzeSchaden, gegner?.LebenJeZiel ?? 0, gegner?.Anzahl ?? 0);
        double angriffe = kampf.Angriffe + tuerme.Treffer;
        double schadenJeTreffer = angriffe > 0 ? (kampf.AngriffeSchaden + tuerme.TrefferSchaden) / angriffe : 0;
        // Der Erlass wirkt nur auf Gegner, die schon vergiftet oder gefroren sind. Das schaffen so viele, wie es Angriffe dafür gibt.
        double schwach = Erlasse.Schwachstelle - 1;
        double schwachMitTuermen = 1 + (angriffe > 0 ? schwach * kampf.AngriffeSchwaechend / angriffe : 0);
        double schwachTruppen = 1 + (kampf.Angriffe > 0 ? schwach * kampf.AngriffeSchwaechend / kampf.Angriffe : 0);
        double haltbar = kampf.Haltbar + (tuerme.Mauer > 0 ? Kampfstaerke.Haltbar(tuerme.Mauer, 0, gegner?.SchadenJeTreffer ?? 0) : 0);
        double jeEinheit = kampf.Verzauberungen / anzahl;
        Werte.Verzauberungen = (Spielsprache.Deutsch ? "Verzauberungen: " : "Enchantments: ") + PercentMode.FormatNumber(AufFeldern(felder))
            + (Spielsprache.Deutsch ? ", je Einheit " + Heereswerte.Zahl(jeEinheit) : " (" + Heereswerte.Zahl(jeEinheit) + " per unit)");
        Werte.MitTuermen = tuerme.Treffer > 0;
        Werte.Basis = tuerme.BasisText(grenzeSchaden);
        Werte.Tuerme = tuerme.TurmText(grenzeSchaden);

        bool de = Spielsprache.Deutsch;
        var koenig = Core.Wave.PlayerKing?.Scriptable;
        Werte.Titel = koenig == null ? (de ? "Deine Armee" : "Your army") : (de ? "Deine Armee: " : "Your army: ") + koenig.name;
        Werte.Anzahl = PercentMode.FormatNumber(alle);
        Werte.InSchlacht = (de ? "In Schlacht berechenbare Truppen: " : "Troops able to fight in battle: ") + PercentMode.FormatNumber(anzahl);
        Werte.Leben = Heereswerte.Hoechster(leben, grenzeLeben);
        Werte.Schaden = Heereswerte.Hoechster(schaden, grenzeSchaden);
        Werte.LebenSumme = Heereswerte.Zahl(lebenSumme);
        Werte.SchadenSumme = Heereswerte.Zahl(schadenSumme);
        Werte.Vergleich = gegner is { } g
            ? new Vergleich
            {
                Anzahl = Anteil.Von(anzahl, g.Anzahl),
                Verzauberungen = Anteil.Von(jeEinheit, g.Verzauberungen),
                Leben = Anteil.Von(leben, g.Leben),
                Schaden = Anteil.Von(schaden, g.Schaden),
                LebenSumme = Anteil.Von(lebenSumme, g.LebenSumme),
                SchadenSumme = Anteil.Von(schadenSumme, g.SchadenSumme),
                Staerke = Kampfstaerke.Vergleich(angriffe, haltbar, g.Angriffe, g.Haltbar(schadenJeTreffer * schwachMitTuermen)),
                StaerkeTruppen = Kampfstaerke.Vergleich(kampf.Angriffe, kampf.Haltbar, g.Angriffe, g.Haltbar(kampf.SchadenJeTreffer * schwachTruppen)),
            }
            : null;
        return true;
    }
}
