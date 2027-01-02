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

    /// <summary>Durchschnittlicher Schaden eines eigenen Treffers, 0 = noch nicht gezählt.</summary>
    public static double SchadenJeTreffer { get; private set; }

    /// <summary>Wo die eigenen Einheiten vor dem Kampf stehen, null = noch nicht gezählt.</summary>
    public static Dichte Orte { get; private set; }

    /// <summary>Zahlen hinter dem letzten Vergleich, für das Kampfprotokoll. null = noch kein Gegner gezählt.</summary>
    public static Vorschauwerte Letzte { get; private set; }

    /// <summary>Der Kampf hat begonnen, die Zahlen gelten für den nächsten nicht mehr.</summary>
    public static void Vergessen() => Letzte = null;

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

    /// <summary>Plätze der Einheiten eines Felds. Es können Tausende sein, deshalb steht jede der ausgewählten für mehrere.</summary>
    private static void OrteDazu(Dichte orte, Il2CppSystem.Collections.Generic.List<Core.Entities.Entity> einheiten)
    {
        const int Hoechstens = 40;
        int jede = einheiten == null ? 1 : (einheiten.Count + Hoechstens - 1) / Hoechstens;
        for (int i = 0; einheiten != null && i < einheiten.Count; i += jede)
        {
            if (einheiten[i] == null) continue;
            var ort = einheiten[i].transform.position;
            orte.Dazu(ort.x, ort.y, Math.Min(jede, einheiten.Count - i));
        }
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
        double fallensteller = 0;
        var kampf = new Heeresstand(); // nur die Werte für die Kampfstärke
        var gegner = Gegnervorschau.Gegner;
        var gegnerOrte = Flaeche.Einrechnen ? gegner?.Orte ?? new Dichte() : null;
        var orte = Flaeche.Einrechnen ? new Dichte() : null;
        var arten = new System.Collections.Generic.SortedDictionary<string, long>(StringComparer.Ordinal);
        var trupps = new System.Collections.Generic.List<Trupp>();
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || !feld.IsTroop) continue;
            var einheit = feld.GetFirstAlive();
            if (einheit == null) continue;
            var daten = einheit.GetPlayData(false);
            var stand = Kampfzaehler.Feld(feld.InPlot, einheit.GetMaxHP(), einheit.GetAttackStrength(), grenzeLeben, grenzeSchaden,
                daten, gegner?.SchadenJeTreffer ?? 0, gegner?.LebenJeZiel ?? 0, einheit.TryCast<Core.Entities.Troop>(), (long)(gegner?.Anzahl ?? 0), gegnerOrte);
            if (stand.Lebend == 0) continue;
            anzahl += stand.Lebend;
            if (orte != null) OrteDazu(orte, feld.InPlot);
            string art = einheit._config?.name ?? "?";
            arten[art] = System.Collections.Generic.CollectionExtensions.GetValueOrDefault(arten, art) + stand.Lebend;
            fallensteller += Fallen.Stufen(einheit.TryCast<Core.Entities.Troop>(), stand.Lebend);
            alle += Math.Max(stand.Lebend, (long)feld.GetTroopCount()); // auch die, die nicht mehr aufs Schlachtfeld passen
            leben = Math.Max(leben, stand.Leben);
            schaden = Math.Max(schaden, stand.Schaden);
            lebenSumme += stand.LebenSumme;
            schadenSumme += stand.SchadenSumme;
            kampf.Angriffe += stand.Angriffe;
            kampf.AngriffeSchaden += stand.AngriffeSchaden;
            kampf.AngriffeSchwaechend += stand.AngriffeSchwaechend;
            kampf.Haltbar += stand.Haltbar;
            kampf.BomberHaltbar += stand.BomberHaltbar;
            kampf.Schild += stand.Schild;
            kampf.Rueckwurf += stand.Rueckwurf;
            kampf.Ziele += stand.Ziele;
            kampf.Verzauberungen += stand.Verzauberungen;
            if (daten == null) continue;
            var ort = feld.transform.position; // die eigenen Truppen beginnen den Kampf auf ihrem Feld
            trupps.Add(new Trupp
            {
                Reichweite = einheit.GetStopWalkDistance(), Tempo = daten.walkSpeed, Ziele = stand.Ziele, SummeX = (double)ort.x * stand.Ziele, SummeY = (double)ort.y * stand.Ziele,
                Angriffe = stand.Angriffe, MitAdrenalin = stand.Angriffe * daten.adrenalinePower, Hoechstens = stand.Angriffe * Kampfzaehler.TempoReserve(daten),
                Weitere = stand.Weitere, Nachschub = stand.Nachschub, Einmal = stand.Einmal, EinmalWeitere = stand.EinmalWeitere,
                NachschubAdrenalin = stand.Nachschub * daten.adrenalinePower,
            });
        }
        var tuerme = Tuerme.Zaehlen(false, grenzeLeben, grenzeSchaden, gegner?.LebenJeZiel ?? 0, gegner?.Anzahl ?? 0, gegnerOrte);
        if (anzahl == 0 && !(tuerme.Mauer > 0)) return false; // hinter einer Mauer kämpfen auch Türme und Burg allein
        kampf.LebenSumme = lebenSumme;
        kampf.Haltbar = Flaeche.OhneBomber(kampf.Haltbar, kampf.BomberHaltbar);
        LebenJeZiel = kampf.LebenJeZiel;
        Ziele = kampf.Ziele;
        Orte = orte;

        double angriffe = kampf.Angriffe + tuerme.Treffer;
        double schadenJeTreffer = angriffe > 0 ? (kampf.AngriffeSchaden + tuerme.TrefferSchaden) / angriffe : 0;
        SchadenJeTreffer = schadenJeTreffer;
        // Der Erlass wirkt nur auf Gegner, die schon vergiftet oder gefroren sind. Das schaffen so viele, wie es Angriffe dafür gibt.
        double schwach = Erlasse.Schwachstelle - 1;
        double schwachMitTuermen = 1 + (angriffe > 0 ? schwach * kampf.AngriffeSchwaechend / angriffe : 0);
        double schwachTruppen = 1 + (kampf.Angriffe > 0 ? schwach * kampf.AngriffeSchwaechend / kampf.Angriffe : 0);
        double mauer = tuerme.Mauer > 0 ? Kampfstaerke.Haltbar(tuerme.Mauer, 0, gegner?.SchadenJeTreffer ?? 0) : 0;
        double haltbar = kampf.Haltbar + mauer;
        double jeEinheit = kampf.Verzauberungen / Math.Max(1, anzahl);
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
        Letzte = null;
        double gesamtstaerke = 0, truppenstaerke = 0;
        if (gegner is { } x)
        {
            var alleAngreifer = new System.Collections.Generic.List<Trupp>(trupps);
            alleAngreifer.AddRange(tuerme.Trupps);
            alleAngreifer.AddRange(tuerme.Verstaerkung(x.SchadenJeTreffer, x.LebenJeZiel, schadenJeTreffer));
            Kampfverlauf eigene = Kampfverlauf.Planen(alleAngreifer, x.Trupps), sie = Kampfverlauf.Planen(x.Trupps, trupps).Mal(x.AngriffeAnteil);
            Kampfverlauf nurTruppen = Kampfverlauf.Planen(trupps, x.Trupps);
            eigene.Schild = nurTruppen.Schild = kampf.Schild;
            eigene.Rueckwurf = nurTruppen.Rueckwurf = kampf.Rueckwurf;
            eigene.JeTreffer = schadenJeTreffer;
            eigene.MitMauer(mauer, tuerme.Mauer, kampf.AngriffeSchaden, tuerme.TrefferSchaden);
            if (mauer > 0) eigene.Betaeubung = Fallen.JeGegner(Fallen.Sekunden(fallensteller), x.Anzahl);
            nurTruppen.JeTreffer = kampf.SchadenJeTreffer;
            sie.JeTreffer = x.SchadenJeTreffer;
            double gegnerHaltbar = x.Haltbar(schadenJeTreffer * schwachMitTuermen);
            gesamtstaerke = Kampfstaerke.Verhaeltnis(angriffe, haltbar, x.Angriffe, gegnerHaltbar, eigene, sie, false, kampf.Ziele, x.Anzahl);
            truppenstaerke = Kampfstaerke.Verhaeltnis(kampf.Angriffe, kampf.Haltbar, x.Angriffe, x.Haltbar(kampf.SchadenJeTreffer * schwachTruppen), nurTruppen, sie, false, kampf.Ziele, x.Anzahl);
            double grundwert = gesamtstaerke;
            var werte = new Vorschauwerte
            {
                Grundwert = grundwert, Mauer = mauer,
                OhneReichweite = Kampfstaerke.Verhaeltnis(angriffe, haltbar, x.Angriffe, gegnerHaltbar),
                OhneFlaeche = Kampfstaerke.Verhaeltnis(angriffe, haltbar, x.Angriffe, gegnerHaltbar, eigene, sie, true),
                Eigene = new Vorschauwerte.Seite { Anzahl = anzahl, Leben = lebenSumme, Schaden = schadenSumme, Angriffe = angriffe, JeTreffer = schadenJeTreffer, Haltbar = haltbar, Beginn = eigene.Beginn, Verzauberungen = jeEinheit,
                    HoechstesLeben = leben, JeAngriff = eigene.JeAngriff, Verstaerkung = eigene.Verstaerkung(haltbar), Arten = string.Join(", ", System.Linq.Enumerable.Select(arten, a => a.Key + " " + a.Value)) },
                Gegner = new Vorschauwerte.Seite { Anzahl = x.Anzahl, Leben = x.LebenSumme, Schaden = x.SchadenSumme, Angriffe = x.Angriffe, JeTreffer = x.SchadenJeTreffer, Haltbar = gegnerHaltbar, Beginn = sie.Beginn, Verzauberungen = x.Verzauberungen,
                    HoechstesLeben = x.Leben, JeAngriff = sie.JeAngriff, Verstaerkung = sie.Verstaerkung(gegnerHaltbar), Arten = x.Arten },
            };
            double gelernt = Lernen.Faktor(grundwert, mauer > 0, Lernregel.Merkmale(werte.Eigene, werte.Gegner, (Core.Wave.Data?.Wave ?? 0) + 1));
            werte.Staerke = gesamtstaerke *= gelernt;
            werte.StaerkeTruppen = truppenstaerke *= gelernt;
            Letzte = werte;
        }
        Werte.Vergleich = gegner is { } g
            ? new Vergleich
            {
                Anzahl = Anteil.Von(anzahl, g.Anzahl),
                Verzauberungen = Anteil.Von(jeEinheit, g.Verzauberungen),
                Leben = Anteil.Von(leben, g.Leben),
                Schaden = Anteil.Von(schaden, g.Schaden),
                LebenSumme = Anteil.Von(lebenSumme, g.LebenSumme),
                SchadenSumme = Anteil.Von(schadenSumme, g.SchadenSumme),
                Staerke = Kampfstaerke.Abstand(gesamtstaerke),
                StaerkeTruppen = Kampfstaerke.Abstand(truppenstaerke),
            }
            : null;
        return true;
    }
}
