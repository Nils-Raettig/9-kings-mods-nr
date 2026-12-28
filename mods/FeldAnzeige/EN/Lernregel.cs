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
    private const double Halbwert = 80;                                               // nach so vielen Kämpfen zählt einer nur noch halb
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

    /// <summary>Faktor für die Gesamtstärke in einem Kampf dieser beiden Könige, 1 = nichts gelernt.</summary>
    /// <param name="kaempfe">Alle ausgewerteten Kämpfe, der älteste zuerst.</param>
    public static double Faktor(IReadOnlyList<Kampfergebnis> kaempfe, string eigener, string gegner)
    {
        int n = kaempfe.Count;
        if (n == 0) return 1;
        var fehler = new double[n];
        var gewicht = new double[n];
        for (int i = 0; i < n; i++)
        {
            fehler[i] = Fehler(kaempfe[i]);
            gewicht[i] = kaempfe[i].Gewicht * Math.Pow(0.5, (n - 1 - i) / Halbwert);
        }
        double alle = 0;
        Dictionary<string, double> koenige = new(), feinde = new(), paare = new();
        // Die vier Anteile reihum anpassen, bis sie zueinander passen
        for (int runde = 0; runde < 60; runde++)
        {
            double summe = 0, menge = 0;
            for (int i = 0; i < n; i++)
            {
                var k = kaempfe[i];
                summe += gewicht[i] * (fehler[i] - Wert(koenige, k.Eigener) - Wert(feinde, k.Gegner) - Wert(paare, Paar(k)));
                menge += gewicht[i];
            }
            alle = summe / (menge + Vorsicht(FuerAlle));
            Anpassen(koenige, JeKoenig, k => k.Eigener, k => Wert(feinde, k.Gegner) + Wert(paare, Paar(k)));
            Anpassen(feinde, JeGegner, k => k.Gegner, k => Wert(koenige, k.Eigener) + Wert(paare, Paar(k)));
            Anpassen(paare, JePaar, Paar, k => Wert(koenige, k.Eigener) + Wert(feinde, k.Gegner));
        }
        double gesamt = alle + Wert(koenige, eigener) + Wert(feinde, gegner) + Wert(paare, eigener + "|" + gegner);
        return Math.Exp(Math.Clamp(gesamt, -GroessteAnpassung, GroessteAnpassung));

        void Anpassen(Dictionary<string, double> anteile, double erwartet, Func<Kampfergebnis, string> gruppe, Func<Kampfergebnis, double> uebrige)
        {
            var summen = new Dictionary<string, (double Summe, double Menge)>();
            for (int i = 0; i < n; i++)
            {
                var k = kaempfe[i];
                string g = gruppe(k);
                summen.TryGetValue(g, out var s);
                summen[g] = (s.Summe + gewicht[i] * (fehler[i] - alle - uebrige(k)), s.Menge + gewicht[i]);
            }
            foreach (var (g, s) in summen) anteile[g] = s.Summe / (s.Menge + Vorsicht(erwartet));
        }
    }

    private static double Vorsicht(double erwartet) => Streuung * Streuung / (erwartet * erwartet);
    private static double Wert(Dictionary<string, double> anteile, string name) => anteile.TryGetValue(name, out double w) ? w : 0;
    private static string Paar(Kampfergebnis k) => k.Eigener + "|" + k.Gegner;
}
