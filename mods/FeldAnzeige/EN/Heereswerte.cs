using System;
using System.Collections.Generic;
using Core.Entities;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zählt das gegnerische Heer aus Core.Wave.Enemies: Anzahl, höchster Einzelwert und Summe von Leben und Schaden.
/// Leben = Troop.GetMaxHP(), aber höchstens der Wert, den das Spiel im Kampf zulässt (1 Mrd im Einzelspieler). Schaden = Troop.GetAttackStrength() (pro Treffer, ohne kritische Treffer).
/// Ein Durchgang verteilt sich auf mehrere Bilder, damit 999 Gegner kein Ruckeln verursachen.
/// </summary>
internal sealed class Heereswerte
{
    private const int ProBild = 100;

    private readonly List<Troop> _gegner = new(); // Heer zu Beginn des Durchgangs, damit keiner doppelt zählt
    private int _naechster = -1;
    private double _grenzeLeben;

    public int Anzahl { get; private set; }
    public double Leben { get; private set; }
    public double Schaden { get; private set; }
    public double LebenSumme { get; private set; }
    public double SchadenSumme { get; private set; }

    /// <summary>true = ein Durchgang ist begonnen und noch nicht fertig.</summary>
    public bool Laeuft => _naechster >= 0;

    public void Abbrechen()
    {
        _naechster = -1;
        _gegner.Clear();
    }

    /// <summary>Neuen Durchgang beginnen. false = es steht kein Heer bereit.</summary>
    public bool Beginnen()
    {
        Abbrechen();
        var heer = Core.Wave.Enemies;
        if (heer == null || heer.Count == 0) return false;
        for (int i = 0; i < heer.Count; i++) _gegner.Add(heer[i]);
        _naechster = _gegner.Count - 1;
        var regeln = Core.Wave.Options;
        _grenzeLeben = regeln != null && regeln.EnemyHPCap > 0 ? regeln.EnemyHPCap : double.MaxValue;
        Anzahl = 0;
        Leben = Schaden = LebenSumme = SchadenSumme = 0;
        return true;
    }

    /// <summary>Die nächsten Gegner auswerten. true = der Durchgang ist fertig.</summary>
    public bool Weiter(bool nurLebende)
    {
        for (int n = 0; n < ProBild && _naechster >= 0; n++, _naechster--)
        {
            var t = _gegner[_naechster];
            if (t == null || (nurLebende && !(t.CurrentHP > 0))) continue;
            double leben = Math.Min(t.GetMaxHP(), _grenzeLeben), schaden = t.GetAttackStrength();
            Anzahl++;
            Leben = Math.Max(Leben, leben);
            Schaden = Math.Max(Schaden, schaden);
            LebenSumme += leben;
            SchadenSumme += schaden;
        }
        if (_naechster >= 0) return false;
        _gegner.Clear();
        return true;
    }

    /// <summary>Schreibweise wie beim Schaden (1.234 bzw. 40,1 Mio), kleine Werte mit einer Nachkommastelle.</summary>
    public static string Zahl(double v) => PercentMode.FormatNumber(v, v < 100);
}
