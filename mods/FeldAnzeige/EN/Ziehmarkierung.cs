using Core.Itens;
using Core.Kingdoms;
using Spells;

namespace NineKingsFeldAnzeige;

/// <summary>Was die gezogene Karte auf einem Feld bewirken kann. Bestimmt die Farbe der Feldmarkierung beim Ziehen.</summary>
internal enum Ziehwirkung { Unmoeglich, Moeglich, Aufstieg }

/// <summary>
/// Beurteilt jedes Feld für die gerade gezogene Karte. Gefragt wird dieselbe Funktion, mit der das Spiel das Ablegen
/// erlaubt (KingdomArea.CanPlace): Sie lehnt gesperrte Felder, anderweitig belegte Felder, gleiche Karten auf
/// Höchststufe und bei Zaubern alle Felder ab, auf die der Zauber nicht passt. Sie gilt nur, solange das Spiel selbst
/// das Ziehen meldet, sonst lehnt sie alles ab.
/// </summary>
internal static class Ziehmarkierung
{
    public static Ziehwirkung Pruefen(CardSo karte, KingdomArea feld, bool erhoehtStufe)
    {
        if (!feld.CanPlace(karte)) return Ziehwirkung.Unmoeglich;
        if (!erhoehtStufe || !feld.HasPlaced) return Ziehwirkung.Moeglich;
        // Der Kodex nimmt manche Zauber auch dann an, wenn sie auf ihn selbst nicht wirken: kein Aufstieg.
        var zauber = karte.TryCast<SpellSo>();
        return zauber == null || zauber.CanPlace(feld) ? Ziehwirkung.Aufstieg : Ziehwirkung.Moeglich;
    }

    /// <summary>
    /// Erhöht die Karte auf einem belegten Feld dessen Stufe? Truppen, Türme und Gebäude lässt das Spiel nur auf
    /// Felder mit der gleichen Karte, dort steigt sie immer auf. Bei Zaubern gilt es nur für die, die das Zielfeld
    /// selbst aufsteigen lassen.
    /// </summary>
    public static bool ErhoehtStufe(CardSo karte)
        => karte.TryCast<SpellSo>() == null
           || karte.TryCast<Wildcard>() != null || karte.TryCast<ChaosWildcard>() != null
           || karte.TryCast<Patronage>() != null || karte.TryCast<XRay>() != null;
}
