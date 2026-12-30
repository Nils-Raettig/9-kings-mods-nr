using System;
using System.Collections.Generic;

namespace NineKingsFeldAnzeige;

/// <summary>Ein ausgewerteter Kampf.</summary>
internal sealed class Kampfergebnis
{
    /// <summary>Königinnen und Könige so, wie das Spiel sie intern nennt, z.B. KingOfTime.</summary>
    public string Eigener = "", Gegner = "";
    public int Jahr;
    /// <summary>Verhältnis laut Rechnung ohne Gelerntes und wie es angezeigt wurde. 1 = gleich stark, Angezeigt 0 = unbekannt.</summary>
    public double Grundwert, Angezeigt;
    public bool Gewonnen;
    /// <summary>Anteil der Einheiten, der auf der Seite des Siegers noch lebte.</summary>
    public double Rest;
    /// <summary>1 = mit dieser Rechnung geschätzt, weniger = nachträglich mit unvollständigen Werten nachgerechnet.</summary>
    public double Gewicht = 1;

    public bool Richtig => Angezeigt > 0 && Angezeigt > 1 == Gewonnen;
}

/// <summary>
/// Lernt aus dem Ausgang der Kämpfe, wie weit die geschätzte Gesamtstärke danebenliegt. Der Fehler setzt sich zusammen aus einem
/// Anteil für alle Kämpfe, für den eigenen König, für den Gegner und für genau dieses Paar. Jeder Anteil beginnt bei 0 und
/// bewegt sich umso weiter davon weg, je mehr Kämpfe dafür sprechen. So verstellt ein einzelner Ausreißer wenig, und für einen
/// neuen König gilt zunächst, was für alle gilt. Neuere Kämpfe zählen mehr.
/// Gerechnet wird mit Logarithmen: doppelt so stark und halb so stark sind gleich weit weg von gleich stark.
/// </summary>
internal static class Lernregel
{
    private const double Streuung = 0.5;                                              // so weit schwankt der Ausgang auch bei gleichen Armeen
    private const double FuerAlle = 0.4, JeKoenig = 0.5, JeGegner = 0.5, JePaar = 0.4; // so große Fehler sind zu erwarten
    private const double Halbwert = 40;                                               // nach so vielen Kämpfen zählt einer nur noch halb
    private const double GroessterFehler = 1.2, GroessteAnpassung = 1.4;               // höchstens Faktor 3,3 je Kampf und 4 insgesamt
    private const double KlarerRest = 0.9;                                            // ab diesem Rest steht nur fest, dass es mindestens so klar war

    /// <summary>
    /// So viel Mal größer hätte das gegnerische Heer sein dürfen, bis der Kampf offen gewesen wäre. Bei zwei Heeren, die sich
    /// gegenseitig aufreiben, bleibt dem Sieger die Wurzel aus 1 - (Schwächerer / Stärkerer)² übrig, das wird hier umgekehrt.
    /// </summary>
    public static double Tatsaechlich(bool gewonnen, double rest)
    {
        rest = Math.Clamp(rest, 0, KlarerRest);
        double kleiner = Math.Sqrt(1 - rest * rest);
        return gewonnen ? 1 / kleiner : kleiner;
    }

    /// <summary>Um so viel (als Logarithmus) lag die Rechnung daneben. Größer 0 = die eigene Armee war stärker als gerechnet.</summary>
    public static double Fehler(Kampfergebnis k)
    {
        double fehler = Math.Log(Tatsaechlich(k.Gewonnen, k.Rest) / k.Grundwert);
        if (k.Rest >= KlarerRest) fehler = k.Gewonnen ? Math.Max(0, fehler) : Math.Min(0, fehler);
        return Math.Clamp(fehler, -GroessterFehler, GroessterFehler);
    }

    /// <summary>
    /// Wertet alle Kämpfe in einem Durchgang aus. Das Ergebnis gilt für jede Paarung, deshalb genügt einmal je neuem Kampf.
    /// Könige und Paarungen sind dabei durchnummeriert, denn mit Texten als Schlüssel stockte das Spiel nach jedem Kampf.
    /// </summary>
    /// <param name="kaempfe">Alle ausgewerteten Kämpfe, der älteste zuerst.</param>
    public static Gelerntes Auswerten(IReadOnlyList<Kampfergebnis> kaempfe)
    {
        int n = kaempfe.Count;
        var ergebnis = new Gelerntes();
        if (n == 0) return ergebnis;
        double[] fehler = new double[n], gewicht = new double[n];
        int[] eigener = new int[n], gegner = new int[n], paar = new int[n];
        for (int i = 0; i < n; i++)
        {
            var k = kaempfe[i];
            fehler[i] = Fehler(k);
            gewicht[i] = k.Gewicht * Math.Pow(0.5, (n - 1 - i) / Halbwert);
            eigener[i] = Nummer(ergebnis.Koenige, k.Eigener);
            gegner[i] = Nummer(ergebnis.Feinde, k.Gegner);
            paar[i] = Nummer(ergebnis.Paare, (k.Eigener, k.Gegner));
        }
        double alle = 0;
        double[] koenige = new double[ergebnis.Koenige.Count], feinde = new double[ergebnis.Feinde.Count], paare = new double[ergebnis.Paare.Count];
        // Die vier Anteile reihum anpassen, bis sie zueinander passen
        for (int runde = 0; runde < 60; runde++)
        {
            double summe = 0, menge = 0;
            for (int i = 0; i < n; i++)
            {
                summe += gewicht[i] * (fehler[i] - koenige[eigener[i]] - feinde[gegner[i]] - paare[paar[i]]);
                menge += gewicht[i];
            }
            alle = summe / (menge + Vorsicht(FuerAlle));
            Anpassen(koenige, eigener, JeKoenig, feinde, gegner, paare, paar);
            Anpassen(feinde, gegner, JeGegner, koenige, eigener, paare, paar);
            Anpassen(paare, paar, JePaar, koenige, eigener, feinde, gegner);
        }
        ergebnis.Alle = alle;
        ergebnis.JeKoenig = koenige;
        ergebnis.JeFeind = feinde;
        ergebnis.JePaar = paare;
        return ergebnis;

        void Anpassen(double[] anteile, int[] gruppe, double erwartet, double[] a, int[] gruppeA, double[] b, int[] gruppeB)
        {
            double[] summen = new double[anteile.Length], mengen = new double[anteile.Length];
            for (int i = 0; i < n; i++)
            {
                summen[gruppe[i]] += gewicht[i] * (fehler[i] - alle - a[gruppeA[i]] - b[gruppeB[i]]);
                mengen[gruppe[i]] += gewicht[i];
            }
            for (int g = 0; g < anteile.Length; g++) anteile[g] = summen[g] / (mengen[g] + Vorsicht(erwartet));
        }
    }

    /// <summary>Was aus allen Kämpfen zusammen gelernt ist, als Logarithmen.</summary>
    internal sealed class Gelerntes
    {
        internal readonly Dictionary<string, int> Koenige = new(), Feinde = new();
        internal readonly Dictionary<(string, string), int> Paare = new();
        internal double Alle;
        internal double[] JeKoenig = Array.Empty<double>(), JeFeind = Array.Empty<double>(), JePaar = Array.Empty<double>();

        /// <summary>Faktor für die Gesamtstärke in einem Kampf dieser beiden Könige, 1 = nichts gelernt.</summary>
        public double Faktor(string eigener, string gegner)
        {
            double gesamt = Alle + (Koenige.TryGetValue(eigener, out int k) ? JeKoenig[k] : 0) + (Feinde.TryGetValue(gegner, out int f) ? JeFeind[f] : 0)
                + (Paare.TryGetValue((eigener, gegner), out int p) ? JePaar[p] : 0);
            return Math.Exp(Math.Clamp(gesamt, -GroessteAnpassung, GroessteAnpassung));
        }
    }

    private static int Nummer<T>(Dictionary<T, int> nummern, T schluessel)
    {
        if (!nummern.TryGetValue(schluessel, out int nummer)) nummern[schluessel] = nummer = nummern.Count;
        return nummer;
    }

    private static double Vorsicht(double erwartet) => Streuung * Streuung / (erwartet * erwartet);
}
