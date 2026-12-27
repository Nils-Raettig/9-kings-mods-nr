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
/// Nicht enthalten: Reichweite, Flächenschaden, kritische Treffer, Türme und Burg.
/// </summary>
internal static class Kampfstaerke
{
    /// <summary>Angriffe pro Sekunde aus der Pause zwischen zwei Angriffen. Das Spiel begrenzt die Pause schon selbst nach unten.</summary>
    public static double Angriffe(double pause) => pause > 0 ? 1 / pause : 0;

    /// <summary>Treffer, die eine Einheit aushält: Jeder Stapel Stahlmantel hält einen ganz ab, danach zählt das Leben.</summary>
    public static double Haltbar(double leben, long stahlmantel, double schadenJeTreffer)
        => Math.Max(0, stahlmantel) + (schadenJeTreffer > 0 ? Math.Max(1, leben / schadenJeTreffer) : 1);

    public static Anteil Vergleich(in Heeresstand eigene, in Heeresstand gegner)
    {
        double wir = eigene.Angriffe * eigene.Haltbar, sie = gegner.Angriffe * gegner.Haltbar;
        if (!(wir > 0) || !(sie > 0)) return new Anteil("", 0);
        // Auf ganze Prozent, mehr gibt die Schätzung nicht her.
        return Anteil.Von(Math.Round(Math.Sqrt(wir / sie), 2), 1);
    }
}
