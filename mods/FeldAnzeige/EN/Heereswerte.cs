using System;
using System.Collections.Generic;
using Core.Entities;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zählt das gegnerische Heer vor dem Kampf aus Core.Wave.Enemies (im Kampf siehe Kampfzaehler): Anzahl, höchster Einzelwert und Summe von Leben und Schaden.
/// Leben = Troop.GetMaxHP(), aber höchstens der Wert, den das Spiel im Kampf zulässt (1 Mrd im Einzelspieler). Schaden = Troop.GetAttackStrength(), ebenso auf den Wert begrenzt, den
/// das Spiel bei einem Treffer anrechnet (pro Treffer, ohne kritische Treffer).
/// Ein Durchgang verteilt sich auf mehrere Bilder, damit 999 Gegner kein Ruckeln verursachen.
/// </summary>
internal sealed class Heereswerte
{
    private const int ProBild = 60;

    private readonly List<Troop> _gegner = new(); // Heer zu Beginn des Durchgangs, damit keiner doppelt zählt
    private int _naechster = -1;
    private double _grenzeLeben, _grenzeSchaden;

    public int Anzahl { get; private set; }
    public double Leben { get; private set; }
    public double Schaden { get; private set; }
    public double LebenSumme { get; private set; }
    public double SchadenSumme { get; private set; }
    /// <summary>Angriffe pro Sekunde aller Gegner und dieselben jeweils mal ihrem Schaden (siehe Kampfstaerke).</summary>
    public double Angriffe { get; private set; }
    public double AngriffeSchaden { get; private set; }
    /// <summary>Stapel aller Verzauberungen zusammen (siehe Kampfzaehler.Stapel).</summary>
    public double Verzauberungen { get; private set; }
    /// <summary>Leben (geteilt durch den Faktor auf erlittenen Schaden) und Stahlmantel jedes Gegners. Jeder Durchgang legt eine neue Liste an.</summary>
    public List<(double Leben, long Stahlmantel, bool Bomber)> Einheiten { get; private set; }
    /// <summary>Was die Bomber zu AngriffeSchaden und Angriffe beitrügen, wenn sie laufend angriffen. Nur für den durchschnittlichen Schaden.</summary>
    public double AngriffeBomber { get; private set; }
    public double BomberSchaden { get; private set; }
    /// <summary>Gegner nach Reichweite und Lauftempo, mit ihrer Aufstellung. Jeder Durchgang legt eine neue Liste an.</summary>
    public List<Trupp> Trupps { get; private set; }
    /// <summary>Plätze der Gegner in ihrer Aufstellung und ihre Anzahl nach Art. Jeder Durchgang legt neue an.</summary>
    public Dichte Orte { get; private set; }
    public SortedDictionary<string, long> Arten { get; private set; }

    /// <summary>true = ein Durchgang ist begonnen und noch nicht fertig.</summary>
    public bool Laeuft => _naechster >= 0;

    public void Abbrechen()
    {
        _naechster = -1;
        _gegner.Clear();
    }

    /// <summary>Neuen Durchgang beginnen. false = es steht kein Heer bereit.</summary>
    public bool Beginnen()
    {
        Abbrechen();
        var heer = Core.Wave.Enemies;
        if (heer == null || heer.Count == 0) return false;
        for (int i = 0; i < heer.Count; i++) _gegner.Add(heer[i]);
        _naechster = _gegner.Count - 1;
        var regeln = Core.Wave.Options;
        _grenzeLeben = regeln != null && regeln.EnemyHPCap > 0 ? regeln.EnemyHPCap : double.MaxValue;
        // Entity.Damage kürzt jeden Treffer auf StrengthCap, auch die der Gegner. EnemyStrengthCap nutzt das Spiel dort nicht.
        _grenzeSchaden = regeln != null && regeln.StrengthCap > 0 ? regeln.StrengthCap : double.MaxValue;
        Anzahl = 0;
        Leben = Schaden = LebenSumme = SchadenSumme = Angriffe = AngriffeSchaden = Verzauberungen = AngriffeBomber = BomberSchaden = 0;
        Einheiten = new(_gegner.Count);
        Trupps = new();
        Orte = new();
        Arten = new(StringComparer.Ordinal);
        return true;
    }

    /// <summary>Die nächsten Gegner auswerten. true = der Durchgang ist fertig.</summary>
    public bool Weiter()
    {
        for (int n = 0; n < ProBild && _naechster >= 0; n++, _naechster--)
        {
            var t = _gegner[_naechster];
            if (t == null) continue;
            double leben = Math.Min(t.GetMaxHP(), _grenzeLeben), schaden = Math.Min(t.GetAttackStrength(), _grenzeSchaden);
            Anzahl++;
            Leben = Math.Max(Leben, leben);
            Schaden = Math.Max(Schaden, schaden);
            LebenSumme += leben;
            SchadenSumme += schaden;
            var daten = t.GetPlayData(false);
            if (daten == null) continue;
            Verzauberungen += Kampfzaehler.Stapel(daten);
            bool bomber = Flaeche.Einrechnen && t.TryCast<Exploder>() != null;
            Einheiten.Add((Kampfstaerke.Wirksam(leben, daten.receivedDamageMultiplier), daten.steelCoatPower, bomber));
            string art = t._config?.name ?? "?";
            Arten[art] = Arten.GetValueOrDefault(art) + 1;
            var trupp = TruppVon(t, daten);
            if (!(schaden > 0)) continue;
            if (Flaeche.Einrechnen && t.TryCast<Warper>() != null)
            {
                double nachschub = Flaeche.Nachschub(Kampfstaerke.Wirksam(leben, daten.receivedDamageMultiplier), schaden, Kampfstaerke.Angriffe(daten.attackDelay),
                    EigeneArmee.SchadenJeTreffer, EigeneArmee.LebenJeZiel, true);
                trupp.Nachschub += nachschub;
                trupp.NachschubAdrenalin += nachschub * daten.adrenalinePower;
                continue;
            }
            double angriffe = Kampfstaerke.Angriffe(daten.attackDelay)
                * Kampfstaerke.Ziele(Erlasse.WeitereZiele(t, 1 + t.clusterSize), EigeneArmee.Ziele);
            double jeTreffer = Kampfstaerke.MitKritisch(schaden, daten.criticalChance, daten.critMultiplier * Erlasse.Kritisch(t.IsMultiplayerEnemy), _grenzeSchaden, EigeneArmee.LebenJeZiel);
            if (bomber)
            {
                var (einmal, daneben) = Flaeche.Explosion(jeTreffer, EigeneArmee.Orte?.Weitere(Flaeche.Radius(t)) ?? 0, EigeneArmee.Ziele, EigeneArmee.LebenJeZiel, true);
                trupp.Einmal += einmal;
                trupp.EinmalWeitere += daneben;
                AngriffeBomber += angriffe;
                BomberSchaden += angriffe * jeTreffer;
                angriffe = Flaeche.AngriffeBomber;
            }
            Angriffe += angriffe;
            trupp.Angriffe += angriffe;
            if (!bomber && Flaeche.Einrechnen && EigeneArmee.Orte != null) trupp.Weitere += angriffe * EigeneArmee.Orte.Weitere(Flaeche.Radius(t));
            trupp.MitAdrenalin += angriffe * daten.adrenalinePower;
            trupp.Hoechstens += angriffe * Kampfzaehler.TempoReserve(daten);
            AngriffeSchaden += angriffe * jeTreffer;
        }
        if (_naechster >= 0) return false;
        _gegner.Clear();
        return true;
    }

    private Trupp TruppVon(Troop t, Core.EntityData daten)
    {
        double reichweite = Math.Round(t.GetStopWalkDistance(), 1), tempo = Math.Round(daten.walkSpeed, 1);
        Trupp trupp = null;
        foreach (var x in Trupps)
            if (x.Reichweite == reichweite && x.Tempo == tempo) { trupp = x; break; }
        if (trupp == null) Trupps.Add(trupp = new Trupp { Reichweite = reichweite, Tempo = tempo });
        // Platz in der Aufstellung, von dem aus der Kampf beginnt. Bis dahin können sie noch dorthin unterwegs sein.
        var ort = t.TargetBattlePoint;
        if (ort.x == 0f && ort.y == 0f) ort = t.transform.position;
        trupp.Ziele++;
        Orte.Dazu(ort.x, ort.y);
        trupp.SummeX += ort.x;
        trupp.SummeY += ort.y;
        return trupp;
    }

    /// <summary>Höchster Wert einer einzelnen Einheit. An der Grenze des Spiels: „1 Mrd (MAX)“.</summary>
    public string LebenText => Hoechster(Leben, _grenzeLeben);
    public string SchadenText => Hoechster(Schaden, _grenzeSchaden);

    internal static string Hoechster(double v, double grenze)
        => v >= grenze ? Maximal(grenze) : Zahl(v);

    /// <summary>„1 Mrd (MAX)“, auf Englisch „1B (MAX)“.</summary>
    internal static string Maximal(double grenze) => Zahl(grenze).Replace(Spielsprache.Deutsch ? ",00" : ".00", "") + " (MAX)";

    /// <summary>Schreibweise wie beim Schaden (1.234 bzw. 40,1 Mio), kleine Werte mit einer Nachkommastelle.</summary>
    public static string Zahl(double v) => PercentMode.FormatNumber(v, v < 100);
}
