using System;
using Core.Entities;
using Policies;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wirkung der Erlasse, die das Spiel erst im Kampf anwendet und die deshalb in keinem Wert einer Einheit stehen. Alle anderen
/// (z.B. mehr Leben, Schaden oder Stahlmantel) stecken schon in den Werten, die das Spiel für die Einheiten ausgibt.
/// </summary>
internal static class Erlasse
{
    private const float SchwachstelleJeStapel = 0.5f; // EntityData.NegativeEffects
    private const float FroescheJeStapel = 0.1f, KinderJeStapel = 0.2f; // Wave.StartCombat: ApplyAbrakadabra, ApplyDevolve

    private const double MauerJeStapel = 0.5; // Walls.Damage

    /// <summary>Teil des Schadens an der Mauer, den sie mit dem Erlass „Barricade“ auf den Angreifer zurückwirft.</summary>
    public static double Mauerrueckwurf => Von(false) is { } e ? MauerJeStapel * Math.Max(0, e.WALLS_REFLECT_DAMAGE_STACKS) : 0;

    private static PolicyVariables Von(bool mehrspielerGegner) => PolicyVariables.GetInstance(mehrspielerGegner);

    /// <summary>
    /// Zusätzliche Ziele je Angriff vor dem Kampf. Das Spiel setzt sie erst bei Kampfbeginn (Archer.Wave_Begin, Executioner.Wave_Begin),
    /// deshalb hier dieselbe Rechnung. Der Erlass gilt im Spiel auch für gegnerische Einheiten.
    /// </summary>
    public static long WeitereZiele(Troop truppe, int groesse)
    {
        if (truppe == null) return 0;
        bool schuetze = truppe.TryCast<Archer>() != null;
        if (!schuetze && truppe.TryCast<Executioner>() == null) return truppe._additionalRangedEnemies;
        var erlasse = Von(truppe.IsMultiplayerEnemy);
        if (erlasse == null) return 0;
        return schuetze ? (erlasse.ARCHER_TARGET_COUNT_MULTIPLIER - 1L) * groesse
            : (long)truppe._additionalRangedEnemies + erlasse.EXECUTIONERS_ADDITIONAL_ENEMIES;
    }

    /// <summary>
    /// Faktor auf den Multiplikator kritischer Treffer. Er kommt erst beim Treffer dazu (Entity.CalculateAttackDamage) und gilt im
    /// Einzelspieler für beide Seiten.
    /// </summary>
    public static double Kritisch(bool mehrspielerGegner = false)
        => Von(mehrspielerGegner) is { } e && e.CRITICAL_MULTIPLIER > 0 ? e.CRITICAL_MULTIPLIER : 1;

    /// <summary>Faktor auf den Schaden, den das Geschoss einer eigenen Balliste beim ersten Ziel macht (BalistaArrow.UpdateCollisions).</summary>
    public static double Balliste => Von(false) is { } e && e.BALISTA_ARROW_FIRST_HIT_DAMAGE_MULTIPLIER > 0 ? e.BALISTA_ARROW_FIRST_HIT_DAMAGE_MULTIPLIER : 1;

    /// <summary>Fleischtrolle, die ein eigener Fleischwolf je Angriff herbeiruft (Mangler.Attack).</summary>
    public static int Fleischtrolle => 1 + Math.Max(0, Von(false)?.MANGLER_ADDITIONAL_MEAT_TROLLS ?? 0);

    /// <summary>Faktor auf den Umkreis eigener Flächenangriffe.</summary>
    public static double Flaeche => Von(false) is { } e && e.AREA_DAMAGE_SIZE_BOOST > 0 ? e.AREA_DAMAGE_SIZE_BOOST : 1;

    /// <summary>Faktor auf den Umkreis, in dem eigene Bomber explodieren (Exploder.ExploderAttack).</summary>
    public static double Explosion => Von(false) is { } e && e.EXPLODER_EXPLODE_RANGE_MULTIPLIER > 0 ? e.EXPLODER_EXPLODE_RANGE_MULTIPLIER : 1;

    /// <summary>Faktor auf das Leben der Einheiten, die eigene Warper herbeirufen (Warper.SpawnEntity).</summary>
    public static double GerufeneLeben => Von(false) is { } e && e.WARPER_SUMMONS_HP_MULTIPLIER > 0 ? e.WARPER_SUMMONS_HP_MULTIPLIER : 1;
    /// <summary>Stapel von „Megaminion“: Warper rufen dann eine andere Einheit, und jeder Stapel verdoppelt ihr Leben und ihren Schaden.</summary>
    public static int Megaminion => Math.Max(0, Von(false)?.MEGAMINION_STACKS ?? 0);

    /// <summary>Faktor auf den Schaden, den vergiftete oder gefrorene Gegner nehmen. Im Kampf steht er schon in ihren Werten.</summary>
    public static double Schwachstelle => 1 + SchwachstelleJeStapel * Math.Max(0, Von(false)?.WEAKSPOT_STACKS ?? 0);

    /// <summary>Anteil der Gegner, die zu Kampfbeginn zu Fröschen werden.</summary>
    public static double Froesche => Math.Min(1, FroescheJeStapel * Math.Max(0, Von(false)?.ABRAKADABRA_STACKS ?? 0));

    /// <summary>Anteil der Gegner, die den Kampf mit halben Werten beginnen (Leben, Schaden, Angriffstempo).</summary>
    public static double Kinder => Math.Min(1, KinderJeStapel * Math.Max(0, Von(false)?.DEVOLVE_STACKS ?? 0));
}
