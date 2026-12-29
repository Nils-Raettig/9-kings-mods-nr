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
    /// <summary>Zusätzliche Treffer pro Sekunde durch Flächenangriffe und Verstärkung je Sekunde (siehe Flaeche).</summary>
    public double Weitere, Nachschub;
    /// <summary>Schaden aller Explosionen, die es nur einmal im Kampf gibt (siehe Explosion), am Ziel und bei allen, die daneben stehen.</summary>
    public double Einmal, EinmalWeitere;
    /// <summary>Nachschub mal den Stapeln Adrenalin derer, die ihn rufen: Auch sie werden im Kampf laufend schneller.</summary>
    public double NachschubAdrenalin;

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
    private readonly double[] _weitere = new double[Schritte], _nachschub = new double[Schritte];
    private readonly double[] _einmal = new double[Schritte], _einmalWeitere = new double[Schritte]; // Schaden, der in diesem Schritt einmalig entsteht
    private double _gesamt, _mitAdrenalin, _hoechstens, _sekunden, _nachschubAdrenalin;

    /// <summary>Sekunden, bis ein Angriff im Durchschnitt einsetzt.</summary>
    public double Beginn => _gesamt > 0 ? _sekunden / _gesamt : 0;
    public bool Leer => !(_gesamt > 0);
    /// <summary>Getroffene Einheiten je Angriff im Durchschnitt, solange noch alle leben.</summary>
    public double JeAngriff => _gesamt > 0 ? 1 + System.Linq.Enumerable.Sum(_weitere) / _gesamt : 0;
    /// <summary>Verstärkung in Prozent der eigenen Seite je Sekunde.</summary>
    public double Verstaerkung(double haltbar) => _gesamt > 0 && haltbar > 0 ? System.Linq.Enumerable.Sum(_nachschub) / Math.Sqrt(haltbar * _gesamt) * 100 : 0;

    /// <summary>Durchschnittlicher Schaden eines Treffers dieser Seite. Damit wird einmaliger und zurückgeworfener Schaden in Treffer umgerechnet, 0 = beides zählt nicht.</summary>
    public double JeTreffer;
    /// <summary>
    /// Eigene Verteidiger: Sie greifen nicht an (Defender.Attack), sondern werfen jeden erlittenen Schaden auf den Angreifer zurück
    /// (Defender.Damage). Treffer, die sie zusammen aushalten, und ihr Leben. Solange sie vorne stehen, greifen die anderen ungestört an.
    /// </summary>
    public double Schild, Rueckwurf;

    /// <summary>
    /// Mauer = Treffer, die sie aushält. Solange sie steht, schießen die Türme und die Burg weiter, auch wenn alle Truppen gefallen sind.
    /// Turmanteil = ihr Anteil am eigenen Schaden. MauerRueckwurf = Schaden, den die Mauer mit „Barricade“ insgesamt zurückwirft (Walls.Damage).
    /// </summary>
    public double Mauer, Turmanteil, MauerRueckwurf;

    /// <summary>Sekunden, die jeder Gegner auf dem Weg zur Mauer in Fallen festhängt (siehe Fallen).</summary>
    public double Betaeubung;

    // Mit den Aufnahmen der Kämpfe abgeglichen: So viele greifen die Mauer trotz der Fallen sofort an. Die übrigen kommen nach und nach an, alle nach dem Doppelten ihrer Betäubung.
    private const double SofortAnDerMauer = 0.08, BisAlleDaSind = 2;

    /// <summary>Teil der Gegner, der nach so vielen Sekunden an der Mauer steht.</summary>
    private static double AnDerMauer(double sekunden, double betaeubung)
    {
        if (!(betaeubung > 0)) return 1;
        double weg = sekunden / (BisAlleDaSind * betaeubung);
        return Math.Min(1, SofortAnDerMauer + weg * weg);
    }

    /// <param name="treffer">Treffer, die die Mauer aushält, 0 = keine Mauer.</param>
    /// <param name="leben">Leben der Mauer.</param>
    public void MitMauer(double treffer, double leben, double truppenSchaden, double turmSchaden)
    {
        if (!(treffer > 0)) return;
        Mauer = treffer;
        double schaden = truppenSchaden + turmSchaden;
        Turmanteil = schaden > 0 ? Math.Clamp(turmSchaden / schaden, 0, 1) : 0;
        MauerRueckwurf = leben * Erlasse.Mauerrueckwurf;
    }

    /// <summary>Alle Angriffe mit demselben Faktor, z.B. wenn ein Teil der Gegner den Kampf geschwächt beginnt.</summary>
    public Kampfverlauf Mal(double faktor)
    {
        for (int i = 0; i < Schritte; i++)
        {
            _ab[i] *= faktor;
            _weitere[i] *= faktor;
            _nachschub[i] *= faktor;
            _einmal[i] *= faktor;
            _einmalWeitere[i] *= faktor;
        }
        _gesamt *= faktor;
        _mitAdrenalin *= faktor;
        _hoechstens *= faktor;
        _sekunden *= faktor;
        _nachschubAdrenalin *= faktor;
        return this;
    }

    public void Dazu(double angriffe, double sekunden, double mitAdrenalin, double hoechstens, double weitere = 0, double nachschub = 0, double einmal = 0, double einmalWeitere = 0, double nachschubAdrenalin = 0)
    {
        if (!(angriffe > 0) && !(nachschub > 0) && !(einmal > 0)) return;
        sekunden = sekunden > 0 ? Math.Min(sekunden, Schritt * (Schritte - 1)) : 0;
        int schritt = (int)(sekunden / Schritt);
        _ab[schritt] += angriffe;
        _weitere[schritt] += weitere;
        _nachschub[schritt] += nachschub;
        _einmal[schritt] += einmal;
        _einmalWeitere[schritt] += einmalWeitere;
        _gesamt += angriffe;
        _mitAdrenalin += mitAdrenalin;
        _hoechstens += Math.Max(angriffe, hoechstens);
        _sekunden += angriffe * sekunden;
        _nachschubAdrenalin += nachschubAdrenalin;
    }

    public Kampfverlauf Dazu(Kampfverlauf weiterer)
    {
        for (int i = 0; i < Schritte; i++)
        {
            _ab[i] += weiterer._ab[i];
            _weitere[i] += weiterer._weitere[i];
            _nachschub[i] += weiterer._nachschub[i];
            _einmal[i] += weiterer._einmal[i];
            _einmalWeitere[i] += weiterer._einmalWeitere[i];
        }
        JeTreffer = Math.Max(JeTreffer, weiterer.JeTreffer);
        Schild += weiterer.Schild;
        Rueckwurf += weiterer.Rueckwurf;
        _gesamt += weiterer._gesamt;
        _mitAdrenalin += weiterer._mitAdrenalin;
        _hoechstens += weiterer._hoechstens;
        _sekunden += weiterer._sekunden;
        _nachschubAdrenalin += weiterer._nachschubAdrenalin;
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
            if (alle == 0) { verlauf.Dazu(a.Angriffe, 0, a.MitAdrenalin, a.Hoechstens, a.Weitere, a.Nachschub, a.Einmal, a.EinmalWeitere, a.NachschubAdrenalin); continue; }
            foreach (var g in gegner)
            {
                if (g.Ziele == 0) continue;
                double teil = (double)g.Ziele / alle, dx = a.X - g.X, dy = a.Y - g.Y;
                verlauf.Dazu(a.Angriffe * teil, Kontakt(Math.Sqrt(dx * dx + dy * dy), a.Reichweite, a.Tempo, g.Reichweite, g.Tempo), a.MitAdrenalin * teil, a.Hoechstens * teil,
                    a.Weitere * teil, a.Nachschub * teil, a.Einmal * teil, a.EinmalWeitere * teil, a.NachschubAdrenalin * teil);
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

    /// <summary>Angriffe pro Sekunde in jedem Schritt und die zusätzlichen Treffer durch Flächenangriffe.</summary>
    /// <param name="jeStapel">Zuwachs des Angriffstempos je Stapel Adrenalin.</param>
    /// <param name="abstand">Sekunden zwischen zwei Erhöhungen.</param>
    private (double[] Angriffe, double[] Weitere) Angriffe(double jeStapel, double abstand)
    {
        double[] liste = new double[Schritte], flaeche = new double[Schritte];
        double wachstum = 1 + (_gesamt > 0 ? _mitAdrenalin / _gesamt * jeStapel : 0), grenze = _gesamt > 0 ? _hoechstens / _gesamt : 1;
        double summe = 0, weitere = 0, faktor = 1;
        int erhoeht = 0;
        for (int i = 0; i < Schritte; i++)
        {
            summe += _ab[i];
            weitere += _weitere[i];
            for (; wachstum > 1 && abstand > 0 && faktor < grenze && (erhoeht + 1) * abstand <= i * Schritt; erhoeht++) faktor = Math.Min(grenze, faktor * wachstum);
            liste[i] = summe * faktor;
            flaeche[i] = weitere * faktor;
        }
        return (liste, flaeche);
    }

    private const double HoechstesRufen = 10; // so viel Mal schneller kann Adrenalin das Rufen höchstens machen

    /// <summary>Verstärkung in jedem Schritt als Anteil der ganzen Seite.</summary>
    private double[] Nachschub(double haltbar, double jeStapel, double abstand)
    {
        var liste = new double[Schritte];
        double summe = 0, seite = Math.Sqrt(haltbar * _gesamt), alle = System.Linq.Enumerable.Sum(_nachschub);
        double wachstum = alle > 0 && abstand > 0 ? Math.Pow(1 + _nachschubAdrenalin / alle * jeStapel, Schritt / abstand) : 1, faktor = 1;
        for (int i = 0; i < Schritte; i++, faktor = Math.Min(HoechstesRufen, faktor * wachstum)) liste[i] = (summe += _nachschub[i]) * faktor / seite * Schritt;
        return liste;
    }

    /// <summary>
    /// Stärke der eigenen Seite im Verhältnis zur anderen: So viel Mal größer dürfte das gegnerische Heer sein, bis der Kampf
    /// offen wäre. Beide Seiten verlieren laufend Einheiten und greifen entsprechend seltener an. Greifen alle von Beginn an an,
    /// kommt genau die Wurzel aus Kampfstaerke heraus.
    /// </summary>
    /// <param name="einfach">true = ohne Flächenangriffe und Verstärkung.</param>
    /// <param name="ziele">Eigene Einheiten bzw. Gruppen und gegnerische, für vergeudete Angriffe. 0 = jeder Angriff trifft ein lebendes Ziel.</param>
    public static double Verhaeltnis(Kampfverlauf eigene, double haltbar, Kampfverlauf gegner, double gegnerHaltbar, double jeStapel, double abstand, bool einfach = false,
        double ziele = 0, double gegnerZiele = 0)
    {
        if (eigene.Leer || gegner.Leer || !(haltbar > 0) || !(gegnerHaltbar > 0)) return 0;
        bool vergeudet = !einfach && ziele > 0 && gegnerZiele > 0;
        var wir = new Seite(eigene, haltbar, jeStapel, abstand, einfach, vergeudet ? Wirkungsgrad(eigene, ziele, gegnerHaltbar / gegnerZiele, Zielwechsel) : 1, vergeudet);
        var sie = new Seite(gegner, gegnerHaltbar, jeStapel, abstand, einfach, vergeudet ? Wirkungsgrad(gegner, gegnerZiele, haltbar / ziele, ZielwechselGegner) : 1, vergeudet);
        double mitte = Math.Log(Math.Sqrt(eigene._gesamt * haltbar / (gegner._gesamt * gegnerHaltbar)));
        double unten = mitte - 14, oben = mitte + 14;
        for (int i = 0; i < 16; i++)
        {
            double probe = (unten + oben) / 2, groesse = Math.Exp(probe);
            if (Gewinnt(wir, sie, groesse)) unten = probe;
            else oben = probe;
        }
        return Math.Exp((unten + oben) / 2);
    }

    // Aus 28 protokollierten Kämpfen (Jahr 41 bis 66) angepasst: Sekunden, die eine Einheit je besiegtem Ziel nichts ausrichtet,
    // mal der Zahl der Einheiten, die dasselbe Ziel angreifen. Gegner stürzen sich alle auf die wenigen vordersten eigenen Einheiten.
    private const double Zielwechsel = 9, ZielwechselGegner = 55;
    // Wer Verstärkung ruft, steht hinten und lebt laut Aufzeichnung fast bis zum Schluss, der Nachschub bleibt also gleich.
    // Gerufene Einheiten halten neben ihrer eigenen Haltbarkeit auch Angriffe auf, die sonst die Truppen dahinter träfen. Ebenfalls angepasst.
    private const double AblenkungNachschub = 3;

    /// <summary>
    /// Anteil der Angriffe, der im Kampf etwas ausrichtet. Viele Einheiten greifen zugleich dasselbe, nächste Ziel an. Fällt es,
    /// verfallen die übrigen Angriffe, und jede braucht einen Augenblick für ein neues Ziel. Wer mit wenigen Treffern tötet und
    /// schnell angreift, vergeudet deshalb das meiste.
    /// </summary>
    /// <param name="treffer">So viele Treffer hält ein Ziel im Durchschnitt aus.</param>
    private static double Wirkungsgrad(Kampfverlauf angreifer, double einheiten, double treffer, double zielwechsel)
        => 1 / (1 + angreifer._gesamt / einheiten * Math.Sqrt(Math.Max(1, angreifer.JeAngriff)) * zielwechsel / treffer);

    private readonly struct Seite
    {
        public readonly double Haltbar;
        /// <summary>true = die Rufer der Verstärkung fallen erst zum Schluss, sonst im selben Maß wie die ganze Seite.</summary>
        public readonly bool RuferBleiben;
        public readonly double[] Angriffe, Weitere, Nachschub;
        /// <summary>Einmaliger Schaden in Treffern je Schritt und zurückgeworfener für die ganze Seite.</summary>
        public readonly double[] Einmal, EinmalWeitere;
        public readonly double Rueckwurf;
        /// <summary>Anteil der Seite, der angreift. Der Rest steht als Schild davor.</summary>
        public readonly double Angreifer;
        /// <summary>Anteil der Mauer an allem, was die Seite aushält, der Türme an ihrem Schaden und zurückgeworfener Schaden der Mauer in Treffern.</summary>
        public readonly double Mauer, Turmanteil, MauerRueckwurf, Betaeubung;

        public Seite(Kampfverlauf verlauf, double haltbar, double jeStapel, double abstand, bool einfach, double wirkungsgrad, bool ablenkung)
        {
            Haltbar = haltbar;
            RuferBleiben = ablenkung;
            (Angriffe, Weitere) = verlauf.Angriffe(jeStapel, abstand);
            Nachschub = einfach ? new double[Schritte] : verlauf.Nachschub(haltbar, jeStapel, abstand);
            if (einfach) Weitere = new double[Schritte];
            bool mitEinmal = !einfach && verlauf.JeTreffer > 0;
            Einmal = new double[Schritte];
            EinmalWeitere = new double[Schritte];
            Rueckwurf = mitEinmal ? verlauf.Rueckwurf / verlauf.JeTreffer : 0;
            Mauer = einfach || !(verlauf.Mauer > 0) ? 0 : Math.Min(1, verlauf.Mauer / haltbar);
            Turmanteil = verlauf.Turmanteil;
            Betaeubung = verlauf.Betaeubung;
            MauerRueckwurf = mitEinmal ? verlauf.MauerRueckwurf / verlauf.JeTreffer : 0;
            Angreifer = einfach ? 1 : 1 - Math.Clamp(verlauf.Schild / haltbar, 0, 0.95);
            for (int i = 0; mitEinmal && i < Schritte; i++)
            {
                Einmal[i] = verlauf._einmal[i] / verlauf.JeTreffer;
                EinmalWeitere[i] = verlauf._einmalWeitere[i] / verlauf.JeTreffer;
            }
            for (int i = 0; i < Schritte; i++)
            {
                Angriffe[i] *= wirkungsgrad;
                Weitere[i] *= wirkungsgrad;
                if (ablenkung) Nachschub[i] *= AblenkungNachschub;
            }
        }
    }

    /// <summary>
    /// Anteil des Schadens, den die Seite noch austeilt. Die Truppen stehen vor der Mauer und fallen zuerst, die Türme schießen bis zum Schluss.
    /// </summary>
    private static double HinterMauer(in Seite wir, double x)
    {
        double truppen = wir.Mauer < 1 ? Math.Clamp((x - wir.Mauer) / ((1 - wir.Mauer) * wir.Angreifer), 0, 1) : 0;
        return wir.Turmanteil + (1 - wir.Turmanteil) * truppen;
    }

    /// <summary>true = die eigene Seite gewinnt gegen ein Heer, das so viel Mal größer ist.</summary>
    private static bool Gewinnt(in Seite wir, in Seite sie, double groesse)
    {
        // x, y = Anteil beider Seiten, der noch lebt. x' = -a y, y' = -b x
        // Flächenangriffe treffen umso weniger, je weniger vom Gegner noch steht. Verstärkung kommt nur, solange die leben, die sie rufen (rx, ry).
        double x = 1, y = 1, rx = 1, ry = 1, a = 0, b = 0;
        for (int i = 0; i < Schritte; i++)
        {
            a = (sie.Angriffe[i] + sie.Weitere[i] * Math.Min(1, x)) * groesse / wir.Haltbar;
            b = (wir.Angriffe[i] + wir.Weitere[i] * Math.Min(1, y)) / (sie.Haltbar * groesse);
            // Solange der Schild steht, greifen alle dahinter weiter an.
            a *= Math.Min(1 / Math.Max(1e-6, y), 1 / sie.Angreifer);
            // Steht nur noch die Mauer, trifft auch ein Flächenangriff nur sie. Die Gegner müssen erst durch die Fallen.
            bool davor = wir.Mauer > 0 && x > wir.Mauer * 1.0001;
            if (wir.Mauer > 0 && !davor) a = sie.Angriffe[i] * groesse / wir.Haltbar * Math.Min(1 / Math.Max(1e-6, y), 1 / sie.Angreifer) * AnDerMauer((i + 1) * Schritt, wir.Betaeubung);
            b *= wir.Mauer > 0 ? HinterMauer(wir, x) / Math.Max(1e-6, x) : Math.Min(1 / Math.Max(1e-6, x), 1 / wir.Angreifer);
            double w = Math.Sqrt(a * b);
            if (w * Schritt > 20 && !davor) break; // sofort entschieden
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
            if (davor && x1 < wir.Mauer) x1 = wir.Mauer; // erst die Truppen, dann die Mauer
            if (x1 <= 0 || y1 <= 0) break;
            double x2 = x1 - (sie.Einmal[i] + sie.EinmalWeitere[i] * Math.Min(1, x) + sie.Rueckwurf * (y - y1)) * groesse / wir.Haltbar;
            double y2 = y1 - (wir.Einmal[i] + wir.EinmalWeitere[i] * Math.Min(1, y) + wir.Rueckwurf * (x - x1) + (wir.Mauer > 0 ? wir.MauerRueckwurf * (Math.Min(1, x / wir.Mauer) - Math.Min(1, x1 / wir.Mauer)) : 0)) / (sie.Haltbar * groesse);
            if (davor && x2 < wir.Mauer) x2 = wir.Mauer;
            if (x2 <= 0 || y2 <= 0) return y2 <= 0 && (x2 > 0 || x2 * (y - y2) > y2 * (x - x2)); // wer zuerst fällt, verliert
            x1 = x2;
            y1 = y2;
            if (!wir.RuferBleiben) rx *= x1 / x;
            if (!sie.RuferBleiben) ry *= y1 / y;
            x = x1 + wir.Nachschub[i] * rx;
            y = y1 + sie.Nachschub[i] * ry;
        }
        return b * x * x > a * y * y;
    }
}
