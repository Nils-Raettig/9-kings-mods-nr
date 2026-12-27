using System;
using System.Globalization;

namespace NineKingsFeldAnzeige;

/// <summary>Abstand der eigenen Armee zum Gegner für jeden Wert der Tafel.</summary>
internal sealed class Vergleich
{
    public Anteil Anzahl, Leben, Schaden, LebenSumme, SchadenSumme, Staerke, StaerkeTruppen, Verzauberungen;
}

/// <summary>Ein Abstand in Prozent. Richtung: 1 = höher als beim Gegner, -1 = niedriger, 0 = gleich.</summary>
internal readonly struct Anteil
{
    public readonly string Text;
    public readonly int Richtung;

    public Anteil(string text, int richtung)
    {
        Text = text;
        Richtung = richtung;
    }

    public Anteil Farblos => new(Text, 0);

    public static Anteil Von(double eigener, double gegner)
    {
        if (!(gegner > 0)) return new Anteil("", 0); // kein Vergleich möglich
        double p = (eigener / gegner - 1) * 100;
        double betrag = Math.Abs(p);
        if (betrag < 0.05) return new Anteil("± 0 %", 0);
        string zahl;
        if (p < 0 && betrag > 99.5)
        {
            // -99,97 % nicht zu -100 % aufrunden: So viel fehlt nur, wenn gar nichts da ist.
            zahl = eigener > 0 ? Math.Min(betrag, 99.99).ToString("0.##", CultureInfo.InvariantCulture) : "100";
            if (Spielsprache.Deutsch) zahl = zahl.Replace('.', ',');
        }
        else zahl = PercentMode.FormatNumber(betrag, betrag < 10);
        return new Anteil((p > 0 ? "+ " : "- ") + zahl + " %", p > 0 ? 1 : -1);
    }
}
