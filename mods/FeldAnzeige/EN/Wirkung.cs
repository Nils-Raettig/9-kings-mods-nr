using Core.Entities;
using Core.Kingdoms;
using Policies;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Was ein Unterstützungsgebäude zurzeit bewirkt, z.B. "Schaden +20 %, 3-mal pro Jahr auf 4 Feldern".
///
/// Alles kommt vom Spiel selbst: die Stärke aus PreProcessDescription (dieselbe Zahl wie im Kartentext, samt Erlassen),
/// die Häufigkeit aus GetEffectStacks (so oft löst das Spiel den Effekt aus, samt Stufe und Lagerhaus) und die Felder
/// aus GetPlacementEffectOutlineTargets (die Felder, die das Spiel beim Legen der Karte hervorhebt).
/// </summary>
internal static class Wirkung
{
    /// <summary>null = kein Unterstützungsgebäude oder zurzeit ohne Wirkung (z.B. Turm ohne passenden Erlass).</summary>
    public static string Aktuell(KingdomArea feld, Entity gebaeude, string klasse)
    {
        string jahr = T(" pro Jahr", " per year"), anlass = T(" je Auslösung", " per trigger");
        switch (klasse)
        {
            case nameof(Blacksmith): return Alle(T("Schaden ", "Damage ") + Staerke(feld, gebaeude), gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Forest): return Alle(T("Leben ", "Health ") + Staerke(feld, gebaeude), gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(MasonsGuild): return Alle(T("Angriffstempo ", "Attack speed ") + Staerke(feld, gebaeude), gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Camp): return Alle(T("Alle Werte ", "All stats ") + Staerke(feld, gebaeude), gebaeude, anlass, Ziele(feld, gebaeude));
            case nameof(Recycler): return Alle(T("Leben und Schaden ", "Health and damage ") + Staerke(feld, gebaeude), gebaeude, anlass, Ziele(feld, gebaeude));
            case nameof(ScoutTower): return Turm(feld, gebaeude, jahr);
            case nameof(Cemetery):
                if (gebaeude.GetEffectStacks(0) <= 0) return null; // nur mit dem Erlass Nekromantie
                return Alle(T("Einheiten +", "Units +") + PolicyVariables.GetInstance(false).NECROMANCY_UNITS_PER_EFFECT, gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Quarry): return Steinbruch(feld, gebaeude, jahr);
            case nameof(WallMaker): // einmal pro Jahr auf dem eigenen Feld, unabhängig von der Stufe
                return T("Leben ", "Health ") + Staerke(feld, gebaeude) + ", " + Wirkungszaehler.Mal(1) + jahr + Wirkungszaehler.AufFeldern(1);

            case nameof(Farm): return Eines(T("Einheiten ", "Units ") + Staerke(feld, gebaeude), gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Library): return Eines(T("Zufälliger Effekt, Chance ", "Random effect, chance ") + Chance(gebaeude.Cast<Library>()), gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Mangler):
                return Eines(T("Leben und Schaden ", "Health and damage ") + Staerke(feld, gebaeude) + T(" je gefressener Einheit", " per unit eaten"),
                    gebaeude, jahr, Ziele(feld, gebaeude));
            case nameof(Temple):
                return T("Zufälliger Wert ", "Random stat ") + Staerke(feld, gebaeude) + ", " + Oft(gebaeude) + jahr
                       + T(" auf einem zufälligen Feld", " on a random plot");
            case nameof(Workshop):
                return T("Stufe +1, ", "Level +1, ") + Oft(gebaeude) + jahr + T(" bei einem zufälligen Gebäude, Kosten ", " for a random building, cost ")
                       + PercentMode.FormatNumber(Kosten(gebaeude.Cast<Workshop>())) + T(" Gold", " gold");

            case nameof(Vault): return "Gold " + Staerke(feld, gebaeude) + ", " + Oft(gebaeude) + jahr;
            case nameof(Trashmaker): return T("Karten +", "Cards +") + PercentMode.FormatNumber(gebaeude.GetEffectStacks(0)) + jahr;
            case nameof(Amplifier):
            {
                // Je Verstärkung oder Stufe so viele zufällige Nachbarn wie Effektstapel, jeder höchstens einmal
                int alle = Ziele(feld, gebaeude);
                long je = System.Math.Min(gebaeude.GetEffectStacks(0), alle);
                return T("gibt jede Verstärkung und Stufe weiter", "passes on every boost and level")
                       + (alle == 0 ? Keins() : T($" an {je} von {alle} Feldern", $" to {je} of {alle} plots"));
            }

            // Dauereffekte: gelten in jedem Kampf, solange das Gebäude steht
            case nameof(Cauldron): return Dauerhaft(T("Gift +", "Venom +") + PercentMode.FormatNumber(gebaeude.GetEffectStacks(0)), Ziele(feld, gebaeude));
            case nameof(Warehouse):
                return Dauerhaft(T("Auslösungen +", "Triggers +") + PercentMode.FormatNumber(gebaeude.GetEffectStacks(0)), Ziele(feld, gebaeude));
            default: return null;
        }
    }

    // Der Spähturm verstärkt nur mit dem Erlass Schmiedeturm. Für ihn hebt das Spiel keine Felder hervor.
    private static string Turm(KingdomArea feld, Entity gebaeude, string jahr)
    {
        if (gebaeude.GetEffectStacks(0) <= 0) return null;
        float faktor = gebaeude.Cast<ScoutTower>().Scriptable.smithTowerStrengthPercentage;
        int n = 0;
        var nachbarn = feld.Adjacents;
        for (int i = 0; i < nachbarn.Length; i++)
            if (nachbarn[i] != null && Blacksmith.CanReceiveAdjacentDamageBoost(nachbarn[i])) n++;
        return Alle(T("Schaden +", "Damage +") + PercentMode.FormatPercent(faktor - 1), gebaeude, jahr, n);
    }

    // Mit dem Erlass Monopol trifft der Steinbruch nur einen Turm, dafür mit +9 % je Stapel des Erlasses statt des normalen Werts.
    private static string Steinbruch(KingdomArea feld, Entity gebaeude, string jahr)
    {
        var tuerme = gebaeude.Cast<Quarry>().GetAllTowers();
        int n = tuerme == null ? 0 : tuerme.Length;
        int monopol = PolicyVariables.GetInstance(false).MONOPOLY_STACKS;
        return monopol > 0
            ? Eines(T("Schaden +", "Damage +") + PercentMode.FormatPercent(MonopolJeStapel * monopol), gebaeude, jahr, n)
            : Alle(T("Schaden ", "Damage ") + Staerke(feld, gebaeude), gebaeude, jahr, n);
    }

    private const double MonopolJeStapel = 0.09;

    // Der Kartentext nennt nur die Grundchance, die Erlasse kommen erst beim Auslösen dazu.
    private static string Chance(Library bibliothek)
        => PercentMode.FormatPercent(System.Math.Clamp(
            bibliothek.Scriptable.baseEffectChancePercentage + PolicyVariables.GetInstance(false).LIBRARY_EFFECT_CHANCE_BOOST, 0f, 100f) / 100.0);

    private static int Kosten(Workshop schrein)
    {
        var so = schrein.Scriptable;
        return System.Math.Max(0, so.initialCost - (schrein.CardLevel - 1) * so.costDecrementPerLevel);
    }

    // Jede Auslösung trifft alle passenden Felder
    private static string Alle(string wirkung, Entity gebaeude, string takt, int felder)
        => wirkung + ", " + Oft(gebaeude) + takt + (felder == 0 ? Keins() : Wirkungszaehler.AufFeldern(felder));

    // Jede Auslösung trifft ein zufälliges der passenden Felder
    private static string Eines(string wirkung, Entity gebaeude, string takt, int felder)
        => wirkung + ", " + Oft(gebaeude) + takt
           + (felder == 0 ? Keins() : felder == 1 ? Wirkungszaehler.AufFeldern(1) : T($" auf je 1 von {felder} Feldern", $" on 1 of {felder} plots each"));

    private static string Dauerhaft(string wirkung, int felder)
        => wirkung + T(", dauerhaft", ", permanent") + (felder == 0 ? Keins() : Wirkungszaehler.AufFeldern(felder));

    private static string Keins() => T(", zurzeit kein passendes Feld", ", no matching plot right now");

    private static string Oft(Entity gebaeude) => Wirkungszaehler.Mal(gebaeude.GetEffectStacks(0));

    private static int Ziele(KingdomArea feld, Entity gebaeude)
        => gebaeude.GetPlacementEffectOutlineTargets(feld.Placed, feld)?.Count ?? 0;

    private static string Staerke(KingdomArea feld, Entity gebaeude)
    {
        string t = gebaeude.PreProcessDescription(feld.Placed, "{VAR1}") ?? "";
        return t.Replace("\u00A0", " ").Replace(" %", "%").Replace("%", PercentMode.Einheit("%")); // einheitlich wie die übrigen Prozentwerte
    }

    private static string T(string de, string en) => Spielsprache.Deutsch ? de : en;
}
