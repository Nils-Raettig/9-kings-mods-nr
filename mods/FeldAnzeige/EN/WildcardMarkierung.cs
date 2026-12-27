using System;
using Core.Itens;
using Core.Kingdoms;
using Spells;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Beim Ziehen einer Wildcard (Karte, die die Stufe eines Feldes erhöht) sind Felder, die aufsteigen können, grün
/// und alle anderen rot unterlegt. Gefragt wird dieselbe Funktion, mit der das Spiel prüft, ob die Karte auf das
/// Feld passt: Bei der Wildcard muss die Karte dort noch aufsteigen können (CardSo.CanEvolve), die Chaos-Wildcard
/// erhöht auch über die Höchststufe hinaus und braucht nur ein belegtes Feld.
/// </summary>
internal static class WildcardMarkierung
{
    /// <summary>Die Karte als Wildcard, sonst null.</summary>
    public static SpellSo Aus(CardSo karte)
    {
        if (karte == null) return null;
        SpellSo w = karte.TryCast<Wildcard>();
        return w ?? karte.TryCast<ChaosWildcard>();
    }

    public static bool KannAufsteigen(SpellSo wildcard, KingdomArea feld)
        => feld.Unlocked && feld.HasPlaced && wildcard.CanPlace(feld);
}
