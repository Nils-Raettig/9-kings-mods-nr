using System;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Schätzt, wie stark die eigene Armee gegenüber der gegnerischen ist. Die Summen von Leben und Schaden taugen dafür
/// nicht: Schaden über das Leben des Ziels hinaus verfällt, und nahe der Grenze von 1 Mrd fällt fast jede Einheit nach
/// einem Treffer. Dann entscheidet, wer mehr Angriffe ausführt und mehr Treffer aushält.
///
/// Eine Seite braucht so lange, wie die andere Treffer aushält, geteilt durch die eigenen Angriffe pro Sekunde. Das
/// Verhältnis beider Zeiten wächst mit dem Quadrat der Größe (doppelt so viele Einheiten schlagen doppelt so oft zu und
/// halten doppelt so viel aus), deshalb die Wurzel: Doppelt so viele gleiche Einheiten ergeben + 100 %.
/// Türme und Basis (siehe Tuerme) kommen zu den eigenen Angriffen hinzu, die Mauer zu dem, was die eigene Seite aushält.
/// Erlasse, die erst im Kampf wirken, kommen aus Erlasse dazu. Schießt eine Einheit auf mehrere Ziele zugleich (Bogenschützen mit dem Erlass Twinshot), zählt jeder Pfeil als Angriff.
/// Reichweite, Laufweg und Adrenalin rechnet Kampfverlauf ein: Wer weiter trifft, greift schon an, während der andere noch läuft.
/// Flächenangriffe und herbeigerufene Truppen kommen aus Flaeche dazu. Angriffe, die auf ein schon besiegtes Ziel gehen, zieht Kampfverlauf ab.
/// Nicht enthalten: Zauber wie Blitz, Gift oder Frost (siehe Hinweis).
/// </summary>
internal static class Kampfstaerke
{
    /// <summary>Angriffe pro Sekunde aus der Pause zwischen zwei Angriffen. Das Spiel begrenzt die Pause schon selbst nach unten.</summary>
    public static double Angriffe(double pause) => pause > 0 ? 1 / pause : 0;

    /// <summary>Kurzer Hinweis für die Anzeigen, was die Schätzung nicht berücksichtigt.</summary>
    public static string Hinweis => Lernen.An && EigeneArmee.Letzte?.Mauer > 0
        ? Spielsprache.Deutsch ? "mit Mauer, ohne Gelerntes" : "with a wall, without learned values"
        : Lernen.Hinweis() ?? Offen;

    /// <summary>Eigene Zeile unter der Schätzung vor dem Kampf.</summary>
    public static string NurSchaetzung => Spielsprache.Deutsch ? "Nur eine Schätzung, der Kampf kann anders ausgehen." : "Only an estimate, the battle may turn out differently.";

    /// <summary>Hinweis für die Zeile unter dem Balken im Kampf.</summary>
    public static string HinweisKurz => Spielsprache.Deutsch ? "Schätzung, kann falsch liegen" : "estimate, may be wrong";

    private static string Offen => Plugin.Settings.CountReach.Value
        ? Spielsprache.Deutsch ? "ohne Gift, Blitz, Frost usw." : "without venom, lightning, freeze etc."
        : Spielsprache.Deutsch ? "ohne Reichweite, Gift, Blitz usw." : "without range, venom, lightning etc.";

    /// <summary>Ziele je Angriff. Mehr als es auf der anderen Seite gibt, kann eine Einheit nicht treffen.</summary>
    /// <param name="weitere">Zusätzliche Ziele neben dem ersten.</param>
    /// <param name="vorhanden">Ziele auf der anderen Seite, 0 = noch nicht bekannt.</param>
    public static double Ziele(long weitere, long vorhanden)
    {
        weitere = Math.Max(0, weitere);
        return 1 + (vorhanden > 0 ? Math.Min(weitere, vorhanden - 1) : weitere);
    }

    /// <summary>Treffer, die eine Einheit aushält: Jeder Stapel Stahlmantel hält einen ganz ab, danach zählt das Leben.</summary>
    public static double Haltbar(double leben, long stahlmantel, double schadenJeTreffer)
        => Math.Max(0, stahlmantel) + (schadenJeTreffer > 0 ? Math.Max(1, leben / schadenJeTreffer) : 1);

    /// <summary>Leben einer Einheit, die mehr oder weniger als den vollen Schaden nimmt.</summary>
    public static double Wirksam(double leben, double schadenFaktor) => schadenFaktor > 0 ? leben / schadenFaktor : leben;

    /// <summary>
    /// Durchschnittlicher Schaden eines Treffers mit kritischen Treffern. Ein kritischer Treffer zählt höchstens so viel
    /// wie das Leben des Ziels, der Rest verfällt.
    /// </summary>
    public static double MitKritisch(double schaden, double chance, double faktor, double grenze, double gegnerLeben)
    {
        if (!(chance > 0) || !(faktor > 1)) return schaden;
        chance = Math.Min(1, chance);
        return (1 - chance) * schaden + chance * Math.Min(Math.Min(schaden * faktor, grenze), Math.Max(schaden, gegnerLeben));
    }

    /// <summary>true = alle Teile der Rechnung sind eingeschaltet, vergeudete Angriffe eingeschlossen.</summary>
    public static bool Vollstaendig => Flaeche.Einrechnen && Plugin.Settings.CountWaste.Value;

    /// <param name="angriffe">Eigene Treffer pro Sekunde.</param>
    /// <param name="haltbar">Treffer, die die eigene Seite aushält.</param>
    /// <param name="verlauf">Wann die eigenen Angriffe einsetzen, null = alle von Beginn an.</param>
    /// <param name="ziele">Eigene Einheiten bzw. Gruppen und gegnerische (siehe Kampfverlauf.Wirkungsgrad), 0 = unbekannt.</param>
    /// <returns>1 = gleich stark, 0 = kein Vergleich möglich.</returns>
    public static double Verhaeltnis(double angriffe, double haltbar, double gegnerAngriffe, double gegnerHaltbar, Kampfverlauf verlauf = null, Kampfverlauf gegnerVerlauf = null, bool einfach = false,
        double ziele = 0, double gegnerZiele = 0)
    {
        double wir = angriffe * haltbar, sie = gegnerAngriffe * gegnerHaltbar;
        if (!(wir > 0) || !(sie > 0)) return 0;
        if (verlauf == null || gegnerVerlauf == null || verlauf.Leer || gegnerVerlauf.Leer || !Plugin.Settings.CountReach.Value) return Math.Sqrt(wir / sie);
        var (jeStapel, abstand) = Adrenalin;
        return Kampfverlauf.Verhaeltnis(verlauf, haltbar, gegnerVerlauf, gegnerHaltbar, jeStapel, abstand, einfach, Vollstaendig ? ziele : 0, gegnerZiele);
    }

    /// <summary>Verhältnis als Abstand zum Gegner, auf ganze Prozent. Mehr gibt die Schätzung nicht her.</summary>
    public static Anteil Abstand(double verhaeltnis) => verhaeltnis > 0 ? Anteil.Von(Math.Round(verhaeltnis, 2), 1) : new Anteil("");

    /// <summary>Zuwachs des Angriffstempos je Stapel und Sekunden zwischen zwei Erhöhungen. Das Spiel legt die Karte erst im Kampf bereit.</summary>
    private static (double JeStapel, double Abstand) Adrenalin
    {
        get
        {
            var karte = Core.Entities.Entity.m_Adrenaline;
            return karte != null && karte.effectTickDelaySeconds > 0 ? (karte.attackSpeedBoostPerStack, karte.effectTickDelaySeconds) : (0.008, 1.1);
        }
    }
}
