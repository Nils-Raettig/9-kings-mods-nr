using System;
using System.Collections.Generic;

namespace NineKingsFeldAnzeige;

/// <summary>Einheiten einer Seite, die gleich weit treffen und gleich schnell laufen, mit ihrer mittleren Position.</summary>
internal sealed class Trupp
{
    /// <summary>Abstand, aus dem sie angreifen (GetStopWalkDistance), und Lauftempo je Sekunde.</summary>
    public double Reichweite, Tempo;
    public double SummeX, SummeY;
    /// <summary>Ziele für die andere Seite. Türme und Basis: 0, sie werden nicht angegriffen.</summary>
    public long Ziele;
    /// <summary>Angriffe pro Sekunde, dieselben mal ihren Stapeln Adrenalin und dieselben beim höchsten erlaubten Tempo.</summary>
    public double Angriffe, MitAdrenalin, Hoechstens;

    public double X => SummeX / Math.Max(1, Ziele);
    public double Y => SummeY / Math.Max(1, Ziele);
}

/// <summary>
/// Wann die Angriffe einer Seite im Kampf einsetzen. Eine Einheit greift erst an, wenn ihr Ziel in Reichweite ist
/// (Entity.AttackAvailable). Bis dahin läuft sie darauf zu und bleibt dann stehen.
/// Adrenalin erhöht das Angriffstempo im Kampf in festen Abständen, jedes Mal vom schon erhöhten Wert aus (Entity.UpdateEntity).
/// </summary>
internal sealed class Kampfverlauf
{
    public const double Schritt = 0.25; // Sekunden
    public const int Schritte = 240;    // danach greifen alle an

    private readonly double[] _ab = new double[Schritte]; // Angriffe pro Sekunde, die in diesem Schritt einsetzen
    private double _gesamt, _mitAdrenalin, _hoechstens, _sekunden;

    /// <summary>Sekunden, bis ein Angriff im Durchschnitt einsetzt.</summary>
    public double Beginn => _gesamt > 0 ? _sekunden / _gesamt : 0;
    public bool Leer => !(_gesamt > 0);

    /// <summary>Alle Angriffe mit demselben Faktor, z.B. wenn ein Teil der Gegner den Kampf geschwächt beginnt.</summary>
    public Kampfverlauf Mal(double faktor)
    {
        for (int i = 0; i < Schritte; i++) _ab[i] *= faktor;
        _gesamt *= faktor;
        _mitAdrenalin *= faktor;
        _hoechstens *= faktor;
        _sekunden *= faktor;
        return this;
    }

    public void Dazu(double angriffe, double sekunden, double mitAdrenalin, double hoechstens)
    {
        if (!(angriffe > 0)) return;
        sekunden = sekunden > 0 ? Math.Min(sekunden, Schritt * (Schritte - 1)) : 0;
        _ab[(int)(sekunden / Schritt)] += angriffe;
        _gesamt += angriffe;
        _mitAdrenalin += mitAdrenalin;
        _hoechstens += Math.Max(angriffe, hoechstens);
        _sekunden += angriffe * sekunden;
    }

    public Kampfverlauf Dazu(Kampfverlauf weiterer)
    {
        for (int i = 0; i < Schritte; i++) _ab[i] += weiterer._ab[i];
        _gesamt += weiterer._gesamt;
        _mitAdrenalin += weiterer._mitAdrenalin;
        _hoechstens += weiterer._hoechstens;
        _sekunden += weiterer._sekunden;
        return this;
    }

    /// <summary>
    /// Verlauf vor dem Kampf. Welches Ziel sich eine Einheit sucht, steht noch nicht fest. Deshalb verteilen sich die Angriffe
    /// eines Trupps auf alle gegnerischen Trupps nach deren Größe und setzen jeweils ein, wenn beide nah genug sind.
    /// </summary>
    public static Kampfverlauf Planen(List<Trupp> angreifer, List<Trupp> gegner)
    {
        var verlauf = new Kampfverlauf();
        long alle = 0;
        foreach (var g in gegner) alle += g.Ziele;
        foreach (var a in angreifer)
        {
            if (alle == 0) { verlauf.Dazu(a.Angriffe, 0, a.MitAdrenalin, a.Hoechstens); continue; }
            foreach (var g in gegner)
            {
                if (g.Ziele == 0) continue;
                double teil = (double)g.Ziele / alle, dx = a.X - g.X, dy = a.Y - g.Y;
                verlauf.Dazu(a.Angriffe * teil, Kontakt(Math.Sqrt(dx * dx + dy * dy), a.Reichweite, a.Tempo, g.Reichweite, g.Tempo), a.MitAdrenalin * teil, a.Hoechstens * teil);
            }
        }
        return verlauf;
    }

    /// <summary>Sekunden, bis das Ziel in Reichweite ist. Beide laufen aufeinander zu, bis sie den anderen selbst treffen können.</summary>
    public static double Kontakt(double abstand, double reichweite, double tempo, double reichweiteZiel, double tempoZiel)
    {
        if (abstand <= reichweite) return 0;
        tempo = Math.Max(0, tempo);
        tempoZiel = Math.Max(0, tempoZiel);
        if (reichweite >= reichweiteZiel) return Dauer(abstand - reichweite, tempo + tempoZiel);
        // Das Ziel bleibt vorher stehen, den Rest geht der Angreifer allein.
        return Dauer(abstand - Math.Max(reichweiteZiel, 0), tempo + tempoZiel) + Dauer(Math.Min(abstand, reichweiteZiel) - reichweite, tempo);
    }

    private static double Dauer(double weg, double tempo) => weg <= 0 ? 0 : tempo > 0 ? weg / tempo : double.MaxValue / 4;

    /// <summary>Angriffe pro Sekunde in jedem Schritt.</summary>
    /// <param name="jeStapel">Zuwachs des Angriffstempos je Stapel Adrenalin.</param>
    /// <param name="abstand">Sekunden zwischen zwei Erhöhungen.</param>
    private double[] Angriffe(double jeStapel, double abstand)
    {
        var liste = new double[Schritte];
        double wachstum = 1 + (_gesamt > 0 ? _mitAdrenalin / _gesamt * jeStapel : 0), grenze = _gesamt > 0 ? _hoechstens / _gesamt : 1;
        double summe = 0, faktor = 1;
        int erhoeht = 0;
        for (int i = 0; i < Schritte; i++)
        {
            summe += _ab[i];
            for (; wachstum > 1 && abstand > 0 && faktor < grenze && (erhoeht + 1) * abstand <= i * Schritt; erhoeht++) faktor = Math.Min(grenze, faktor * wachstum);
            liste[i] = summe * faktor;
        }
        return liste;
    }

    /// <summary>
    /// Stärke der eigenen Seite im Verhältnis zur anderen: So viel Mal größer dürfte das gegnerische Heer sein, bis der Kampf
    /// offen wäre. Beide Seiten verlieren laufend Einheiten und greifen entsprechend seltener an. Greifen alle von Beginn an an,
    /// kommt genau die Wurzel aus Kampfstaerke heraus.
    /// </summary>
    public static double Verhaeltnis(Kampfverlauf eigene, double haltbar, Kampfverlauf gegner, double gegnerHaltbar, double jeStapel, double abstand)
    {
        if (eigene.Leer || gegner.Leer || !(haltbar > 0) || !(gegnerHaltbar > 0)) return 0;
        double[] wir = eigene.Angriffe(jeStapel, abstand), sie = gegner.Angriffe(jeStapel, abstand);
        double mitte = Math.Log(Math.Sqrt(eigene._gesamt * haltbar / (gegner._gesamt * gegnerHaltbar)));
        double unten = mitte - 14, oben = mitte + 14;
        for (int i = 0; i < 16; i++)
        {
            double probe = (unten + oben) / 2, groesse = Math.Exp(probe);
            if (Gewinnt(wir, haltbar, sie, gegnerHaltbar, groesse)) unten = probe;
            else oben = probe;
        }
        return Math.Exp((unten + oben) / 2);
    }

    /// <summary>true = die eigene Seite gewinnt gegen ein Heer, das so viel Mal größer ist.</summary>
    private static bool Gewinnt(double[] wir, double haltbar, double[] sie, double gegnerHaltbar, double groesse)
    {
        // x, y = Anteil beider Seiten, der noch lebt. x' = -a y, y' = -b x
        double x = 1, y = 1, a = 0, b = 0;
        for (int i = 0; i < Schritte; i++)
        {
            a = sie[i] * groesse / haltbar;
            b = wir[i] / (gegnerHaltbar * groesse);
            double w = Math.Sqrt(a * b);
            if (w * Schritt > 20) break; // sofort entschieden
            double x1, y1;
            if (w > 0)
            {
                double c = Math.Cosh(w * Schritt), s = Math.Sinh(w * Schritt) / w;
                x1 = x * c - a * y * s;
                y1 = y * c - b * x * s;
            }
            else
            {
                x1 = x - a * y * Schritt;
                y1 = y - b * x * Schritt;
            }
            if (x1 <= 0 || y1 <= 0) break;
            x = x1;
            y = y1;
        }
        return b * x * x > a * y * y;
    }
}
