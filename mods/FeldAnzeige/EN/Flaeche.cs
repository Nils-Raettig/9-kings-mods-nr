using System;
using System.Collections.Generic;
using Core.Entities;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wo die Einheiten einer Seite stehen, um zu schätzen, wie viele ein Flächenangriff auf einmal erfasst. Das Spiel sucht dafür
/// alle Gegner, deren Kollisionsfeld im Umkreis um das Ziel liegt (ExplosionChecker.OverlapCollider).
/// </summary>
internal sealed class Dichte
{
    private const int HoechstensOrte = 1500, Proben = 48;
    private const float HalbeEinheit = 0.12f; // Kollisionsfeld einer Truppe: 0,31 x 0,15

    private readonly List<(float X, float Y, float Menge)> _orte = new();
    private readonly Dictionary<double, double> _treffer = new(); // Radius -> Einheiten

    /// <param name="menge">So viele Einheiten vertritt dieser Ort, wenn nur ein Teil erfasst wird.</param>
    public void Dazu(float x, float y, float menge = 1) => _orte.Add((x, y, menge));

    /// <summary>Zusätzliche Einheiten, die ein Angriff mit diesem Radius neben seinem Ziel im Durchschnitt trifft.</summary>
    public double Weitere(double radius)
    {
        if (!(radius > 0) || _orte.Count < 2) return 0;
        if (_treffer.TryGetValue(radius, out double summe)) return summe;
        int jeder = (_orte.Count + HoechstensOrte - 1) / HoechstensOrte, probe = Math.Max(1, _orte.Count / Proben), proben = 0;
        double weit = (radius + HalbeEinheit) * (radius + HalbeEinheit);
        for (int i = 0; i < _orte.Count; i += probe, proben++)
        {
            var (x, y, _) = _orte[i];
            for (int n = 0; n < _orte.Count; n += jeder)
            {
                if (n == i) continue;
                var o = _orte[n];
                float dx = o.X - x, dy = o.Y - y;
                if (dx * dx + dy * dy <= weit) summe += o.Menge * jeder;
            }
        }
        return _treffer[radius] = summe / proben;
    }
}

/// <summary>
/// Flächenangriffe und herbeigerufene Truppen, wie sie im Programm des Spiels stehen. Abschaltbar, dann rechnet die Schätzung
/// wie bis 3.69.0.
/// </summary>
internal static class Flaeche
{
    // Einheit eines Warpers (WarperMinnion): Grundwerte, dazu kommt die Hälfte der Werte des Warpers (WarperSO.inheritedStatsRatio)
    private const double Erbe = 0.5, GrundLeben = 1, GrundSchaden = 1, GrundAngriffe = 0.2, GrundAngriffeMega = 1;

    public static bool Einrechnen => Plugin.Settings.CountArea.Value && Plugin.Settings.CountReach.Value;

    /// <summary>
    /// Umkreis, in dem ein Angriff alle Gegner trifft, 0 = nur das Ziel. Nahkämpfer mit Flächenschaden treffen rund um sich
    /// (Troop.Attack), Geschosse rund um den Einschlag (Troop.Damage). Der Pfeil der Balliste erfasst auf seinem Weg zum
    /// nächsten Gegner alle in derselben Breite.
    /// </summary>
    public static double Radius(Entity einheit)
    {
        var vorlage = einheit?._config;
        if (vorlage == null) return 0;
        if (einheit.TryCast<Exploder>() != null) return vorlage.AttackRange * (einheit.IsEnemy ? 1 : Erlasse.Flaeche * Erlasse.Explosion);
        if (vorlage.IsRanged)
            return vorlage.AttackRange * (einheit.IsEnemy ? 1 : Erlasse.Flaeche);
        return vorlage.ProjectileRange;
    }

    /// <summary>
    /// Bomber laufen zum Gegner und explodieren dort ein einziges Mal, dabei fallen sie selbst (Exploder.TriggerExplosion).
    /// Fallen sie vorher, explodieren sie an Ort und Stelle. Als Angreifer zählen sie deshalb nicht, nur mit diesem Schaden.
    /// Wie viel davon ankommt, ist an 142 Kämpfen mit eigenen Bombern oder solchen des Gegners angepasst: Die Gegner drängen sich um
    /// die eigenen Bomber, die des Gegners treffen meist nur wenige.
    /// </summary>
    /// <param name="schaden">Schaden der Explosion je Ziel.</param>
    /// <param name="weitere">Einheiten, die neben dem Ziel im Umkreis stehen.</param>
    /// <param name="vorhanden">Ziele auf der anderen Seite, 0 = unbekannt.</param>
    public static (double Einmal, double Weitere) Explosion(double schaden, double weitere, double vorhanden, double gegnerLeben, bool istGegner)
    {
        if (gegnerLeben > 0) schaden = Math.Min(schaden, gegnerLeben);
        if (vorhanden > 0) weitere = Math.Min(weitere, vorhanden - 1);
        return istGegner ? (schaden, 0.1 * schaden * weitere) : (2 * schaden, 2 * schaden * weitere);
    }

    /// <summary>So viele Angriffe pro Sekunde zählen für einen Bomber trotzdem, damit eine Armee nur aus Bombern noch vergleichbar ist.</summary>
    public const double AngriffeBomber = 0.01;

    /// <summary>Was Bomber aushalten, zählt nicht mit. Besteht fast die ganze Seite aus ihnen, bleibt ein kleiner Teil.</summary>
    public static double OhneBomber(double haltbar, double bomber) => Math.Max(haltbar, 0.05 * (haltbar + bomber));

    /// <summary>
    /// Verstärkung je Sekunde durch einen Warper: Er greift nicht selbst an, sondern ruft mit jedem Angriff eine Einheit herbei
    /// (Warper.SpawnEntity). Als Maß dient wie bei der Kampfstärke die Wurzel aus Angriffen mal Haltbarkeit.
    /// </summary>
    /// <param name="angriffe">Angriffe pro Sekunde des Warpers.</param>
    /// <param name="gegnerTreffer">Durchschnittlicher Schaden eines Treffers der anderen Seite.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben auf der anderen Seite, 0 = unbekannt.</param>
    public static double Nachschub(double leben, double schaden, double angriffe, double gegnerTreffer, double gegnerLeben, bool istGegner)
    {
        if (!(angriffe > 0)) return 0;
        // Die Erlasse gelten nur für die eigenen Warper.
        int mega = istGegner ? 0 : Erlasse.Megaminion;
        double staerker = Math.Pow(2, mega), lebenFaktor = istGegner ? 1 : staerker * Erlasse.GerufeneLeben, grundAngriffe = mega > 0 ? GrundAngriffeMega : GrundAngriffe;
        double haltbar = Kampfstaerke.Haltbar((GrundLeben + Erbe * leben) * lebenFaktor, 0, gegnerTreffer), jeTreffer = (GrundSchaden + Erbe * schaden) * staerker;
        // Schwächere Treffer zählen weniger, außer sie reichen trotzdem für einen Gegner.
        double grenze = gegnerLeben > 0 ? gegnerLeben : double.MaxValue, voll = Math.Min(schaden, grenze);
        double wert = voll > 0 ? Math.Min(jeTreffer, grenze) / voll : 1;
        return angriffe * Math.Sqrt(haltbar * (grundAngriffe + Erbe * angriffe) * wert);
    }
}
