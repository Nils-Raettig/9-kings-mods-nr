using System;
using Core;
using Core.Entities;
using Policies;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Fallen der Fallensteller. Sie bleiben von Kampf zu Kampf liegen und sind in jedem Kampf wieder scharf. Jede hält alle Gegner in ihrem
/// Umkreis fest (TrappersTrap.Explode), die Zeiten addieren sich (Troop.AddImmobilization). Wer festhängt, läuft und schlägt nicht.
/// </summary>
internal static class Fallen
{
    /// <summary>Anteil des Heeres, den eine Falle im Gedränge auf einmal erwischt. Ein Gegner löst sie immer aus.</summary>
    private const double ImUmkreis = 1 / 30.0;

    /// <summary>Sekunden, die alle Fallen zusammen einen Gegner festhalten, der sie auslöst.</summary>
    /// <param name="neue">Stufen der Fallensteller, die in diesem Kampf noch je eine Falle legen.</param>
    public static double Sekunden(double neue)
    {
        if (Truppenwerte.Mehrspieler) return 0;
        var erlasse = PolicyVariables.GetInstance(false);
        if (erlasse == null) return 0;
        int ausloesungen = 1 + Math.Max(0, erlasse.TRAPPERS_TRAP_ADDITIONAL_TRIGGER_TIMES);
        double stufen = neue * ausloesungen;
        var fallen = TrapperTrapsManager.ActiveTraps;
        for (int i = 0; fallen != null && i < fallen.Count; i++)
        {
            var falle = fallen[i];
            if (falle == null) continue;
            if (_dauer <= 0 && falle.m_Settings is { } daten && daten != null) _dauer = daten.immobilizationDuration;
            stufen += falle.level * (double)Math.Max(0, ausloesungen - falle.m_TriggerCount);
        }
        return stufen * _dauer * Math.Max(0, erlasse.TRAPPERS_TRAP_STUN_DURATION_MULTIPLIER);
    }

    private static double _dauer; // Betäubung je Stufe

    /// <summary>Fallensteller auf dem Feld: Jeder legt im Kampf eine Falle seiner Stufe.</summary>
    public static double Stufen(Troop truppe, long anzahl)
    {
        var steller = truppe?.TryCast<Trapper>();
        if (steller == null) return 0;
        if (_dauer <= 0 && steller.Scriptable is { } daten && daten != null) _dauer = daten.immobilizationDuration;
        return anzahl * Math.Max(1.0, steller.CardLevel);
    }

    /// <summary>Wie lange ein Gegner im Durchschnitt festhängt.</summary>
    public static double JeGegner(double sekunden, double gegner) => gegner > 0 ? sekunden * (1 / gegner + ImUmkreis) : 0;
}
