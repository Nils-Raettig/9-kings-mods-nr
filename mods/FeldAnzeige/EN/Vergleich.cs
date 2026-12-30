using System;
using System.Globalization;

namespace NineKingsFeldAnzeige;

/// <summary>Abstand der eigenen Armee zum Gegner für jeden Wert der Tafel.</summary>
internal sealed class Vergleich
{
    public Anteil Anzahl, Leben, Schaden, LebenSumme, SchadenSumme, Staerke, StaerkeTruppen, Verzauberungen;
}

/// <summary>Einstufung eines Abstands, sie bestimmt die Farbe. Text = kein Abstand, sondern Beschriftung.</summary>
internal enum Stufe { Text, Gleich, Nah, Besser, Schlechter }

/// <summary>Ein Abstand in Prozent.</summary>
internal readonly struct Anteil
{
    public readonly string Text;
    public readonly Stufe Stufe;

    /// <summary>Ab so viel Prozent Abstand gilt ein Wert als besser oder schlechter.</summary>
    private const double Deutlich = 5;

    public Anteil(string text, Stufe stufe = Stufe.Text)
    {
        Text = text;
        Stufe = stufe;
    }

    /// <summary>„(+ 25 %)“, ohne Abstand leer.</summary>
    public Anteil InKlammern => new(string.IsNullOrEmpty(Text) ? "" : "(" + Text + ")", Stufe);

    /// <summary>Farbe für Text im Spiel und auf den Tafeln.</summary>
    public string Farbe => Stufe switch
    {
        Stufe.Gleich => "#6FB7FF",
        Stufe.Nah => "#FFD94A",
        Stufe.Besser => "#80E66B",
        Stufe.Schlechter => "#FF7866",
        _ => "#B8C7C7",
    };

    public static Anteil Von(double eigener, double gegner)
    {
        if (!(gegner > 0)) return new Anteil(""); // kein Vergleich möglich
        double p = (eigener / gegner - 1) * 100;
        double betrag = Math.Abs(p);
        if (betrag < 0.05) return new Anteil("± 0" + PercentMode.Einheit("%"), Stufe.Gleich);
        string zahl;
        if (p < 0 && betrag > 99.5)
        {
            // -99,97 % nicht zu -100 % aufrunden: So viel fehlt nur, wenn gar nichts da ist.
            zahl = eigener > 0 ? Math.Min(betrag, 99.99).ToString("0.##", CultureInfo.InvariantCulture) : "100";
            if (Spielsprache.Deutsch) zahl = zahl.Replace('.', ',');
        }
        else zahl = PercentMode.FormatNumber(betrag, betrag < 10);
        return new Anteil((p > 0 ? "+ " : "- ") + zahl + PercentMode.Einheit("%"), Math.Round(betrag, 1) < Deutlich ? Stufe.Nah : p > 0 ? Stufe.Besser : Stufe.Schlechter); // gerundet wie angezeigt
    }
}
