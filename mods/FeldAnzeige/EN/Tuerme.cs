using System;
using System.Collections.Generic;
using Core.Entities;
using Core.Kingdoms;
using Il2CppInterop.Runtime;

namespace NineKingsFeldAnzeige;

/// <summary>Eigene Basis (Burg, Zitadelle usw.) und Türme.</summary>
internal struct Turmstand
{
    /// <summary>Felder mit Türmen, ohne die Basis.</summary>
    public int Anzahl;
    /// <summary>Treffer pro Sekunde von Basis und Türmen zusammen und dieselben jeweils mal ihrem Schaden (mit kritischen Treffern).</summary>
    public double Treffer, TrefferSchaden;
    /// <summary>Treffer pro Sekunde getrennt. 0 = greift nicht an.</summary>
    public double BasisTreffer, TurmTreffer;
    /// <summary>Höchster Schaden eines Treffers ohne kritische Treffer.</summary>
    public double BasisSchaden, TurmSchaden;
    /// <summary>Leben der Mauer, die der Mauerbauer im Kampf aufstellt.</summary>
    public double Mauer;
    /// <summary>Türme und Basis mit ihrer Reichweite, für den Kampfverlauf.</summary>
    public List<Trupp> Trupps;
    /// <summary>Gebäude, die im Kampf laufend Truppen herbeirufen.</summary>
    public List<Rufer> Rufer;

    /// <summary>
    /// Verstärkung durch die Rufer, für den Kampfverlauf. Als Maß dient wie bei der Kampfstärke die Wurzel aus Angriffen mal
    /// Haltbarkeit, Angriffe im Vergleich zum durchschnittlichen eigenen Treffer.
    /// </summary>
    /// <param name="gegnerTreffer">Durchschnittlicher Schaden eines Treffers der anderen Seite.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben eines Gegners, 0 = unbekannt.</param>
    /// <param name="eigenerTreffer">Durchschnittlicher Schaden eines eigenen Treffers, Türme eingeschlossen.</param>
    public readonly List<Trupp> Verstaerkung(double gegnerTreffer, double gegnerLeben, double eigenerTreffer)
    {
        // Aus 95 Kämpfen des Königs des Blutes angepasst: Anteil, den ein herbeigerufener Troll im Kampf wirklich ausrichtet.
        const double Wirkung = 0.015;
        var liste = new List<Trupp>();
        if (!(gegnerTreffer > 0) || !(eigenerTreffer > 0)) return liste;
        foreach (var r in Rufer)
        {
            double angriffe = r.Angriffe * Math.Min(r.Schaden, gegnerLeben > 0 ? gegnerLeben : double.MaxValue) / eigenerTreffer;
            double nachschub = Wirkung * r.JeSekunde * Math.Sqrt(Kampfstaerke.Haltbar(r.Leben, 0, gegnerTreffer) * angriffe);
            if (nachschub > 0 && !double.IsInfinity(nachschub)) liste.Add(new Trupp { Reichweite = r.Tempo > 0 ? 0 : 1000, Tempo = r.Tempo, SummeX = r.X, SummeY = r.Y, Nachschub = nachschub });
        }
        return liste;
    }

    /// <summary>„Basis: 5,2 Treffer/s, Schaden 1 Mrd (MAX)“</summary>
    public readonly string BasisText(double grenze)
    {
        bool de = Spielsprache.Deutsch;
        return (de ? "Basis: " : "Base: ") + (BasisTreffer > 0 ? Werte(BasisTreffer, BasisSchaden, grenze) : de ? "greift nicht selbst an" : "does not attack by itself");
    }

    /// <summary>„Türme (3): 31 Treffer/s, Schaden 1 Mrd (MAX)“</summary>
    public readonly string TurmText(double grenze)
    {
        bool de = Spielsprache.Deutsch;
        return Anzahl == 0 ? (de ? "Türme: keine" : "Towers: none")
            : (de ? "Türme (" : "Towers (") + PercentMode.FormatNumber(Anzahl) + "): " + Werte(TurmTreffer, TurmSchaden, grenze);
    }

    private static string Werte(double treffer, double schaden, double grenze)
        => Heereswerte.Zahl(treffer) + (Spielsprache.Deutsch ? " Treffer/s, Schaden " : " hits/s, damage ") + Heereswerte.Hoechster(schaden, grenze);
}

/// <summary>Ein Gebäude, das laufend Truppen herbeiruft, mit den Werten einer solchen Truppe.</summary>
internal readonly struct Rufer
{
    /// <summary>Schaden mit kritischen Treffern, Angriffe pro Sekunde einer Truppe, JeSekunde = herbeigerufene Truppen.</summary>
    public double Leben { get; init; }
    public double Schaden { get; init; }
    public double Angriffe { get; init; }
    public double Tempo { get; init; }
    public double JeSekunde { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
}

/// <summary>
/// Zählt die eigenen Gebäude, die selbst Schaden austeilen. Sie nehmen im Kampf keinen Schaden, erhöhen also nur die
/// Treffer pro Sekunde. Ein Geschoss zählt in der Anzeige als ein Treffer. Wie viele Gegner ein Flächenangriff erfasst, hängt
/// davon ab, wie dicht sie gerade stehen, das rechnet erst die Gesamtstärke ein. Nur die Sanduhr trifft immer alle Gegner.
/// Der Fleischwolf ruft laufend Fleischtrolle, die mit seinen Werten kämpfen. Sie zählen als Verstärkung in die Gesamtstärke.
/// Andere Gebäude, die Truppen herbeirufen oder heilen, zählen hier nicht. Ihre Truppen zählen im Kampf, sobald es sie gibt.
/// Die Wirkung einer Burg auf Truppen (Banner des Kriegsherrn, Heilung) steckt im Kampf in deren Werten. Vorher lässt sie
/// sich nicht angeben, weil sie davon abhängt, wer gerade im Umkreis steht.
/// </summary>
internal static class Tuerme
{
    private enum Art { Keine, EinTreffer, Geschosse, Schmied, AlleGegner, Mauerbauer, Wiesen, Turmbauer, Fleischwolf }

    private static readonly Dictionary<IntPtr, Art> _arten = new(); // Klasse des Spiels -> Art

    /// <param name="imKampf">true = Werte, mit denen das Gebäude gerade kämpft, sonst die für den nächsten Kampf.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben eines Gegners, für kritische Treffer.</param>
    /// <param name="gegnerOrte">Wo die Gegner stehen, null = ohne Flächenangriffe.</param>
    public static Turmstand Zaehlen(bool imKampf, double grenzeLeben, double grenzeSchaden, double gegnerLeben, double gegnerAnzahl, Dichte gegnerOrte)
    {
        var stand = new Turmstand { Trupps = new List<Trupp>(), Rufer = new List<Rufer>() };
        var felder = KingdomAreaManager.areas;
        if (felder == null) return stand;
        double kritisch = Erlasse.Kritisch();
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || feld.IsTroop) continue;
            var gebaeude = feld.InPlot;
            if (gebaeude == null) continue;
            bool greiftAn = false, basis = feld.IsCastle;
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
                if (daten == null) continue;
                double takt = Kampfstaerke.Angriffe(daten.attackDelay), staerke = daten.attackStrength;
                if (art == Art.Fleischwolf)
                {
                    if (gegnerOrte == null) continue; // Verstärkung ist abgeschaltet
                    var platz = feld.transform.position;
                    stand.Rufer.Add(new Rufer
                    {
                        Leben = Math.Min(g.GetMaxHP(), grenzeLeben), Angriffe = g.GetAttackSpeed(), Tempo = g.GetMoveSpeed(), JeSekunde = takt * Erlasse.Fleischtrolle, X = platz.x, Y = platz.y,
                        Schaden = Kampfstaerke.MitKritisch(Math.Min(g.GetAttackStrength(), grenzeSchaden), daten.criticalChance, daten.critMultiplier * kritisch, grenzeSchaden, gegnerLeben),
                    });
                    continue;
                }
                if (art == Art.Wiesen)
                {
                    // Jede Wiese schlägt in einem festen Takt zu, unabhängig vom Angriffstempo der Burg.
                    var ent = g.Cast<Ent>();
                    takt = Kampfstaerke.Angriffe(Core.Wave.Options?.EntGrassDelay ?? 0) * (imKampf ? ent.m_Grass?.Count ?? 0 : ent.Scriptable?.MaxSimultaneousAttacks ?? 0);
                }
                else if (art == Art.Turmbauer)
                {
                    // Die Burg selbst schießt nicht. Ihre Türme treffen je Angriff so viele Gegner, wie die Burg Stufen hat.
                    int hoechstens = g.Cast<Stronghold>().Scriptable?.maxSpawnedTowers ?? 0;
                    takt = g.GetAttackSpeed() * (imKampf ? Math.Min(hoechstens, Stehende(feld.Skeletons)) : hoechstens) * Math.Max(1, feld.Placed?.CardLevel ?? 1);
                    staerke = g.GetAttackStrength();
                }
                double ziele = art switch
                {
                    Art.Geschosse or Art.Schmied => g.GetProjectiles(0),
                    Art.AlleGegner => gegnerAnzahl,
                    _ => 1,
                };
                double treffer = takt * ziele, schaden = Math.Min(staerke, grenzeSchaden);
                if (!(treffer > 0) || !(schaden > 0)) continue;
                greiftAn = true;
                var ort = feld.transform.position;
                stand.Trupps.Add(new Trupp
                {
                    Reichweite = Reichweite(g, art), SummeX = ort.x, SummeY = ort.y, Angriffe = treffer,
                    MitAdrenalin = treffer * daten.adrenalinePower, Hoechstens = treffer * Kampfzaehler.TempoReserve(daten),
                    Weitere = gegnerOrte != null && art is Art.EinTreffer or Art.Geschosse ? treffer * gegnerOrte.Weitere(g._config?.ProjectileRange ?? 0) : 0,
                });
                stand.Treffer += treffer;
                stand.TrefferSchaden += treffer * Kampfstaerke.MitKritisch(schaden, daten.criticalChance, daten.critMultiplier * kritisch, grenzeSchaden, gegnerLeben);
                if (basis)
                {
                    stand.BasisTreffer += treffer;
                    stand.BasisSchaden = Math.Max(stand.BasisSchaden, schaden);
                }
                else
                {
                    stand.TurmTreffer += treffer;
                    stand.TurmSchaden = Math.Max(stand.TurmSchaden, schaden);
                }
            }
            if (greiftAn && !basis) stand.Anzahl++; // je Feld, auch wenn darauf mehrere stehen (Flammenturm)
        }
        if (imKampf)
        {
            var mauer = Walls.Instance;
            if (mauer != null) stand.Mauer = Math.Max(0, mauer.CurrentHP);
        }
        return stand;
    }

    /// <summary>Die meisten Türme treffen das ganze Schlachtfeld. Burgen greifen in einem Umkreis an, der mit ihrer Stufe wächst.</summary>
    private static double Reichweite(Entity g, Art art)
    {
        const double Ueberall = 1000;
        if (art != Art.EinTreffer) return Ueberall;
        double r = g.TryCast<Castle>() is { } burg ? burg.CalculateAttackCircleRange()
            : g.TryCast<Bastion>() is { } bastion ? bastion.CalculateAttackCircleRange()
            : g.TryCast<CastleBase>() != null ? Ueberall : g.GetStopWalkDistance();
        return r > 0 ? r : Ueberall;
    }

    /// <summary>Im Kampf aufgestellte Gebäude eines Felds, die gerade stehen.</summary>
    private static int Stehende(Il2CppSystem.Collections.Generic.List<Entity> liste)
    {
        int anzahl = 0;
        for (int i = 0; liste != null && i < liste.Count; i++)
            if (liste[i] != null) anzahl++;
        return anzahl;
    }

    /// <summary>true = auf dem Feld steht ein Mauerbauer. Seine Gesundheit ist die der Mauer, nicht die einer Truppe.</summary>
    public static bool IstMauerbauer(KingdomArea feld)
    {
        if (feld.IsTroop) return false;
        var gebaeude = feld.InPlot;
        for (int i = 0; gebaeude != null && i < gebaeude.Count; i++)
            if (gebaeude[i] != null) return ArtVon(gebaeude[i]) == Art.Mauerbauer;
        return false;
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
            "Dispenser" or "Reflector" or "FlameTower" or "Doomstower" => Art.EinTreffer,
            "Castle" or "Bastion" or "Citadel" or "Mothership" or "Wat" => Art.EinTreffer, // Burgen, die selbst angreifen
            "Ent" => Art.Wiesen,
            "Stronghold" => Art.Turmbauer,
            "WallMaker" => Art.Mauerbauer,
            "Mangler" => Art.Fleischwolf,
            _ => Art.Keine,
        };
        return _arten[klasse] = art;
    }
}
