using System;
using System.Collections.Generic;
using Core.Entities;
using Core.Kingdoms;
using Il2CppInterop.Runtime;

namespace NineKingsFeldAnzeige;

/// <summary>Eigene Türme und Burg zusammen.</summary>
internal struct Turmstand
{
    public int Anzahl;
    /// <summary>Treffer pro Sekunde aller Türme und dieselben jeweils mal ihrem Schaden (mit kritischen Treffern).</summary>
    public double Treffer, TrefferSchaden;
    /// <summary>Höchster Schaden eines Treffers ohne kritische Treffer.</summary>
    public double Schaden;
    /// <summary>Leben der Mauer, die der Mauerbauer im Kampf aufstellt.</summary>
    public double Mauer;
}

/// <summary>
/// Zählt die eigenen Gebäude, die selbst Schaden austeilen. Sie nehmen im Kampf keinen Schaden, erhöhen also nur die
/// Treffer pro Sekunde. Ein Geschoss zählt als ein Treffer. Wie viele Gegner ein Flächenangriff erfasst, hängt davon ab,
/// wie dicht sie gerade stehen, deshalb zählt auch er nur als einer. Nur die Sanduhr trifft immer alle Gegner.
/// Gebäude, die Truppen herbeirufen oder heilen, zählen hier nicht. Ihre Truppen zählen im Kampf, sobald es sie gibt.
/// </summary>
internal static class Tuerme
{
    private enum Art { Keine, EinTreffer, Geschosse, Schmied, AlleGegner, Mauerbauer }

    private static readonly Dictionary<IntPtr, Art> _arten = new(); // Klasse des Spiels -> Art

    /// <param name="imKampf">true = Werte, mit denen das Gebäude gerade kämpft, sonst die für den nächsten Kampf.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben eines Gegners, für kritische Treffer.</param>
    public static Turmstand Zaehlen(bool imKampf, double grenzeLeben, double grenzeSchaden, double gegnerLeben, double gegnerAnzahl)
    {
        var stand = new Turmstand();
        var felder = KingdomAreaManager.areas;
        if (felder == null) return stand;
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || feld.IsTroop) continue;
            var gebaeude = feld.InPlot;
            if (gebaeude == null) continue;
            bool greiftAn = false;
            for (int n = 0; n < gebaeude.Count; n++)
            {
                var g = gebaeude[n];
                if (g == null) continue;
                var art = ArtVon(g);
                if (art == Art.Keine || (art == Art.Schmied && !g.ShowAttack())) continue; // der Schmied schießt nur mit dem passenden Erlass
                if (art == Art.Mauerbauer)
                {
                    if (!imKampf) stand.Mauer += Math.Min(g.GetMaxHP(), grenzeLeben);
                    continue;
                }
                var daten = imKampf ? g.PlayData : g.GetPlayData(false);
                if (daten == null || !(daten.attackStrength > 0)) continue;
                double ziele = art switch
                {
                    Art.Geschosse or Art.Schmied => g.GetProjectiles(0),
                    Art.AlleGegner => gegnerAnzahl,
                    _ => 1,
                };
                double treffer = Kampfstaerke.Angriffe(daten.attackDelay) * ziele, schaden = Math.Min(daten.attackStrength, grenzeSchaden);
                if (!(treffer > 0)) continue;
                greiftAn = true;
                stand.Treffer += treffer;
                stand.TrefferSchaden += treffer * Kampfstaerke.MitKritisch(schaden, daten.criticalChance, daten.critMultiplier, grenzeSchaden, gegnerLeben);
                stand.Schaden = Math.Max(stand.Schaden, schaden);
            }
            if (greiftAn) stand.Anzahl++; // je Feld, auch wenn darauf mehrere stehen (Flammenturm)
        }
        if (imKampf)
        {
            var mauer = Walls.Instance;
            if (mauer != null) stand.Mauer = Math.Max(0, mauer.CurrentHP);
        }
        return stand;
    }

    private static Art ArtVon(Entity gebaeude)
    {
        IntPtr klasse = IL2CPP.il2cpp_object_get_class(gebaeude.Pointer);
        if (_arten.TryGetValue(klasse, out var art)) return art;
        art = System.Runtime.InteropServices.Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klasse)) switch
        {
            "ScoutTower" or "Trebuchet" or "Orchard" => Art.Geschosse,
            "Blacksmith" => Art.Schmied,
            "Hourglass" => Art.AlleGegner,
            "Dispenser" or "Reflector" or "FlameTower" or "Doomstower" or "StrongholdTower" => Art.EinTreffer,
            "Castle" or "Bastion" or "Citadel" or "Mothership" or "Wat" or "Ent" => Art.EinTreffer, // Burgen, die selbst angreifen
            "WallMaker" => Art.Mauerbauer,
            _ => Art.Keine,
        };
        return _arten[klasse] = art;
    }
}
