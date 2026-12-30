using System;
using System.Collections.Generic;
using System.Globalization;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Werte, die das Spiel pro Feld im Spielstand mitführt, in seinem eigenen Info-Fenster aber nicht nennt.
/// Sie stehen in KingdomArea.customProperties. Mehr als diese Einträge gibt es für Gebäude nicht. Was Unterstützungsgebäude
/// bewirkt haben (Gold der Schatzkammer, Truppen des Bauernhofs usw.), zählt deshalb der Wirkungszaehler der Mod.
/// </summary>
internal class Gebaeudewerte
{
    private const float PruefSekunden = 0.1f;

    /// <summary>Feld unter der Maus mit mindestens einem Wert, sonst null.</summary>
    public KingdomArea Feld { get; private set; }

    /// <summary>Anzuzeigende Zeilen zu diesem Feld.</summary>
    public readonly List<string> Zeilen = new();

    private readonly Func<Core.Itens.CardSo, string> _kartenname;
    private float _naechste;
    private bool _defekt;

    public Gebaeudewerte(Func<Core.Itens.CardSo, string> kartenname) => _kartenname = kartenname;

    /// <summary>Höchstens zehnmal pro Sekunde neu lesen.</summary>
    public void Tick()
    {
        if (_defekt || Time.realtimeSinceStartup < _naechste) return;
        _naechste = Time.realtimeSinceStartup + PruefSekunden;
        Feld = null;
        Zeilen.Clear();
        try
        {
            var areas = KingdomAreaManager.areas;
            if (areas == null) return;
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                if (a == null || !a.m_IsMouseOver || !a.Unlocked || !a.HasPlaced) continue;
                Lesen(a);
                Wirkungszaehler.Zeilen(a, Zeilen);
                Turmheilung.Zeilen(a, Zeilen);
                if (Zeilen.Count > 0) Feld = a;
                return;
            }
        }
        catch (Exception e)
        {
            _defekt = true;
            Feld = null;
            Zeilen.Clear();
            Plugin.Logger.LogWarning("Gespeicherte Gebäudewerte nicht lesbar, sie werden nicht angezeigt: " + e.Message);
        }
    }

    private void Lesen(KingdomArea a)
    {
        var werte = a.customProperties;
        if (werte == null || werte.Count == 0) return;

        // Dämonenaltar (DemonsAltar): gefallene Verbündete, jeder stärkt den Dämon dauerhaft. Stand nach dem letzten Kampf.
        if (Anzahl(werte, "DemonsAltarDiedEntityCount", out long gefallen))
            Zeilen.Add((Spielsprache.Deutsch ? "Gefallene Verbündete: " : "Fallen allies: ") + PercentMode.FormatNumber(gefallen));

        // Zikkurat (Pagoda): dauerhaft verlorene Einheiten, die in ihre Truppenzahl eingehen.
        if (Anzahl(werte, "ZigguratPermanentTroopLosses", out long verloren))
            Zeilen.Add((Spielsprache.Deutsch ? "Dauerhaft verlorene Einheiten: " : "Permanently lost units: ") + PercentMode.FormatNumber(verloren));

        // Große Halle (GreatHall): welcher Champion ihr zugeteilt ist.
        if (werte.ContainsKey("GreatHallChampionCard"))
        {
            string champion = Champion(werte["GreatHallChampionCard"]);
            if (!string.IsNullOrEmpty(champion)) Zeilen.Add("Champion: " + champion);
        }
    }

    private string Champion(string intern)
    {
        if (string.IsNullOrEmpty(intern)) return null;
        try
        {
            var karte = Core.Game.Entities[intern];
            string name = karte == null ? null : _kartenname(karte);
            if (!string.IsNullOrEmpty(name)) return name;
        }
        catch { } // Karte unbekannt: interner Name
        return intern;
    }

    private static bool Anzahl(Il2CppSystem.Collections.Generic.Dictionary<string, string> werte, string schluessel, out long zahl)
    {
        zahl = 0;
        return werte.ContainsKey(schluessel)
            && long.TryParse(werte[schluessel], NumberStyles.Integer, CultureInfo.InvariantCulture, out zahl);
    }
}
