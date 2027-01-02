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
    /// <summary>true = der Kampf begann mit einer eigenen Mauer.</summary>
    public bool Mauer;
    /// <summary>Vergleich beider Armeen vor dem Kampf (siehe Lernregel.Merkmale), null = bei Kämpfen früherer Versionen nicht bekannt.</summary>
    public double[] Merkmale;

    public bool Richtig => Angezeigt > 0 && Angezeigt > 1 == Gewonnen;
}

/// <summary>
/// Lernt aus dem Ausgang der Kämpfe, wann und wie weit die geschätzte Gesamtstärke danebenliegt. Der Fehler hängt davon ab, worin
/// sich beide Armeen unterscheiden: Anzahl, Leben, Schaden, Reichweite, Flächenangriffe, Verstärkung, Jahr. Zu jedem dieser Merkmale
/// gehört eine Zahl, die nach jedem Kampf neu bestimmt wird, und zwar in zwei Stufen: zuerst aus allen früheren Durchgängen, davon
/// ausgehend aus den Kämpfen des laufenden. So passt sich die Schätzung schnell an das eigene Königreich an, ohne Früheres zu vergessen.
/// Ohne gespeicherte Kämpfe gelten die mitgelieferten Startwerte.
/// Gerechnet wird mit Logarithmen: doppelt so stark und halb so stark sind gleich weit weg von gleich stark.
/// </summary>
internal static class Lernregel
{
    /// <summary>Zahl der Vergleichswerte beider Armeen.</summary>
    public const int Anzahl = 13;
    private const int Laenge = Anzahl + 3; // dazu: immer, Höhe der Schätzung, Mauer

    private const double JeMerkmal = 0.4, JeHoehe = 0.668;                    // so stark darf ein Merkmal wirken
    private const double Halbwert = 25, HalbwertFrueher = 400;                // nach so vielen Kämpfen zählt einer nur noch halb
    private const double VorsichtStart = 10;                                  // so fest gelten die mitgelieferten Startwerte
    private const double Ausgang = 0.5, Steilheit = 3;                        // Gewicht von Sieg oder Niederlage gegenüber dem genauen Abstand
    private const double GroessterFehler = 1.5, GroessteAnpassung = 2;
    private const double KlarerRest = 0.9;                                    // ab diesem Rest steht nur fest, dass es mindestens so klar war
    private const double SiegMitMauer = 0.05;                                 // dort sagen die Überlebenden nichts aus, nur dass es gereicht hat
    private const int Hoechstens = 3000;                                      // ältere Kämpfe zählen ohnehin fast nichts mehr

    /// <summary>Aus 880 Kämpfen mit neun Königen bestimmt. Reihenfolge wie in Zeile().</summary>
    private static readonly double[] Startwerte = { 0.143, -0.846, 0.341, -0.016, -0.755, -0.061, -0.113, -0.316, 0.298, -0.972, -0.646, 0.156, 0.969, -0.674, 0.451, -0.038 };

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

    /// <summary>Um so viel (als Logarithmus) lag ein Wert daneben. Größer 0 = die eigene Armee war stärker.</summary>
    public static double Fehler(Kampfergebnis k, double wert)
    {
        var (ziel, klar) = Ziel(k);
        double fehler = ziel - Math.Log(wert);
        if (klar) fehler = k.Gewonnen ? Math.Max(0, fehler) : Math.Min(0, fehler);
        return Math.Clamp(fehler, -GroessterFehler, GroessterFehler);
    }

    private static (double Ziel, bool Klar) Ziel(Kampfergebnis k)
        => k.Mauer && k.Gewonnen ? (SiegMitMauer, true) : (Math.Log(Tatsaechlich(k.Gewonnen, k.Rest)), k.Rest >= KlarerRest);

    /// <summary>Worin sich beide Armeen vor dem Kampf unterscheiden.</summary>
    public static double[] Merkmale(in Vorschauwerte.Seite e, in Vorschauwerte.Seite g, int jahr)
    {
        double eigene = Math.Max(1, e.Anzahl), gegner = Math.Max(1, g.Anzahl);
        var m = new[]
        {
            Log(e.Haltbar / g.Haltbar), Log(e.Angriffe * e.JeTreffer / (g.Angriffe * g.JeTreffer)), Log(eigene / gegner), Log(e.Angriffe / g.Angriffe),
            (e.Beginn - g.Beginn) / 5, Log(Math.Max(1, e.JeAngriff)), Log(Math.Max(1, g.JeAngriff)), e.Verstaerkung / 5, g.Verstaerkung / 5,
            // wie ungleich das Leben verteilt ist: eine starke Einheit vor vielen schwachen hält anders als lauter gleiche
            e.Anzahl > 0 ? Log(e.HoechstesLeben * e.Anzahl / Math.Max(1, e.Leben)) : 0, Log(g.HoechstesLeben * gegner / Math.Max(1, g.Leben)),
            Log(gegner) / 2 - 2, jahr / 20.0 - 0.7,
        };
        for (int i = 0; i < m.Length; i++) m[i] = double.IsNaN(m[i]) ? 0 : Math.Clamp(m[i], -3, 3);
        return m;
    }

    private static double Log(double x) => double.IsNaN(x) ? 0 : Math.Log(Math.Max(x, 1e-3));

    private static double[] Zeile(double grundwert, bool mauer, double[] merkmale)
    {
        var z = new double[Laenge];
        z[0] = 1;
        z[1] = JeHoehe * Math.Clamp(Math.Log(grundwert), -2, 2);
        for (int i = 0; merkmale != null && i < Anzahl && i < merkmale.Length; i++) z[2 + i] = JeMerkmal * merkmale[i];
        z[Laenge - 1] = mauer ? 1 : 0;
        return z;
    }

    /// <summary>true = mit diesem Jahr und König beginnt ein neuer Durchgang. Ein geladener früherer Stand gehört noch zum selben.</summary>
    private static bool Neu(Kampfergebnis letzter, string eigener, int jahr) => letzter.Eigener != eigener || (jahr < letzter.Jahr && jahr <= 3);

    /// <summary>Kämpfe des Durchgangs, zu dem der nächste Kampf gehört: alle ab dieser Stelle.</summary>
    public static int Durchgang(IReadOnlyList<Kampfergebnis> kaempfe, string eigener, int jahr)
    {
        int i = kaempfe.Count;
        if (i == 0 || Neu(kaempfe[i - 1], eigener, jahr)) return i;
        for (i--; i > 0 && !Neu(kaempfe[i - 1], kaempfe[i].Eigener, kaempfe[i].Jahr); i--) { }
        return i;
    }

    /// <summary>Was aus allen Kämpfen zusammen gelernt ist.</summary>
    internal sealed class Gelerntes
    {
        internal double[] Zahlen;
        /// <summary>Kämpfe im laufenden Durchgang.</summary>
        internal int ImDurchgang;

        /// <summary>Damit ist die gerechnete Gesamtstärke malzunehmen, 1 = keine Anpassung.</summary>
        public double Faktor(double grundwert, bool mauer, double[] merkmale)
        {
            if (!(grundwert > 0) || double.IsInfinity(grundwert)) return 1;
            return Math.Exp(Math.Clamp(Mal(Zeile(grundwert, mauer, merkmale), Zahlen), -GroessteAnpassung, GroessteAnpassung));
        }
    }

    /// <summary>Früheres je Durchgang nur einmal auswerten, solange keiner dazukommt.</summary>
    private static (int Bis, double[] Zahlen) _frueher = (-1, null);

    /// <param name="kaempfe">Alle ausgewerteten Kämpfe, der älteste zuerst.</param>
    public static Gelerntes Auswerten(IReadOnlyList<Kampfergebnis> kaempfe, string eigener, int jahr)
    {
        int ab = Durchgang(kaempfe, eigener, jahr);
        if (_frueher.Bis != ab) _frueher = (ab, Anpassen(kaempfe, Math.Max(0, ab - Hoechstens), ab, HalbwertFrueher, Startwerte, VorsichtStart));
        return new Gelerntes { Zahlen = Anpassen(kaempfe, ab, kaempfe.Count, Halbwert, _frueher.Zahlen, 1), ImDurchgang = kaempfe.Count - ab };
    }

    /// <summary>Sucht die Zahlen, mit denen Sieger und Abstand am besten passen, ohne sich weit von den bisherigen zu entfernen (Newton-Verfahren).</summary>
    internal static double[] Anpassen(IReadOnlyList<Kampfergebnis> kaempfe, int von, int bis, double halbwert, double[] bisher, double vorsicht)
    {
        var b = (double[])bisher.Clone();
        int n = bis - von;
        if (n <= 0) return b;
        var zeilen = new double[n][];
        for (int i = 0; i < n; i++) zeilen[i] = Zeile(kaempfe[von + i].Grundwert, kaempfe[von + i].Mauer, kaempfe[von + i].Merkmale);
        for (int runde = 0; runde < 6; runde++)
        {
            var a = new double[Laenge, Laenge + 1];
            for (int i = 0; i < Laenge; i++) { a[i, i] = vorsicht; a[i, Laenge] = vorsicht * (bisher[i] - b[i]); }
            for (int i = 0; i < n; i++)
            {
                var k = kaempfe[von + i];
                var z = zeilen[i];
                double gewicht = k.Gewicht * Math.Pow(0.5, (n - 1 - i) / halbwert), wert = Math.Log(k.Grundwert) + Mal(z, b);
                var (ziel, klar) = Ziel(k);
                double rest = klar && (k.Gewonnen ? wert >= ziel : wert <= ziel) ? 0 : Math.Clamp(ziel - wert, -GroessterFehler, GroessterFehler);
                double sieg = 1 / (1 + Math.Exp(-Math.Clamp(Steilheit * wert, -30, 30)));
                double zug = gewicht * (rest + Ausgang * Steilheit * ((k.Gewonnen ? 1 : 0) - sieg));
                double kruemmung = gewicht * ((rest == 0 ? 0.15 : 1) + Ausgang * Steilheit * Steilheit * Math.Max(sieg * (1 - sieg), 0.02));
                for (int r = 0; r < Laenge; r++)
                {
                    if (z[r] == 0) continue;
                    a[r, Laenge] += zug * z[r];
                    for (int s = 0; s < Laenge; s++) a[r, s] += kruemmung * z[r] * z[s];
                }
            }
            double groesster = 0;
            var schritt = Loesen(a);
            for (int i = 0; i < Laenge; i++) { b[i] += schritt[i]; groesster = Math.Max(groesster, Math.Abs(schritt[i])); }
            if (groesster < 1e-3) break;
        }
        foreach (double x in b) if (double.IsNaN(x) || double.IsInfinity(x)) return (double[])bisher.Clone();
        return b;
    }

    private static double Mal(double[] x, double[] y)
    {
        double summe = 0;
        for (int i = 0; i < x.Length; i++) summe += x[i] * y[i];
        return summe;
    }

    /// <summary>Gleichungssystem (rechte Seite in der letzten Spalte). Die Matrix ist immer positiv definit, deshalb ohne Zeilentausch.</summary>
    private static double[] Loesen(double[,] a)
    {
        for (int i = 0; i < Laenge; i++)
            for (int r = i + 1; r < Laenge; r++)
            {
                double q = a[r, i] / a[i, i];
                for (int s = i; s <= Laenge; s++) a[r, s] -= q * a[i, s];
            }
        var x = new double[Laenge];
        for (int i = Laenge - 1; i >= 0; i--)
        {
            double summe = a[i, Laenge];
            for (int s = i + 1; s < Laenge; s++) summe -= a[i, s] * x[s];
            x[i] = summe / a[i, i];
        }
        return x;
    }
}
