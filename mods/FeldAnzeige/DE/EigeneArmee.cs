using System;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Werte der eigenen Armee für die Tafel vor dem Kampf, zusammengezählt aus allen Truppenfeldern. Die Einheiten eines
/// Felds haben dieselben Werte, deshalb genügt es, die einer einzigen zu lesen (wie im Info-Fenster des Spiels).
/// Von jedem Feld ziehen höchstens KingdomAreaPhysicalTroopCap (4.999) Einheiten in den Kampf, nur diese zählen.
/// </summary>
internal static class EigeneArmee
{
    private const float Pause = 0.5f; // Sekunden zwischen zwei Durchgängen

    private static float _wiederAb;
    private static bool _bereit;

    private static FieldSettings S => Plugin.Settings;

    public static Gegnervorschau.Inhalt Werte { get; } = new();

    public static void Umschalten()
    {
        S.OwnPreview.Value = !S.OwnPreview.Value;
        _wiederAb = 0f;
        Plugin.Logger.LogInfo("Eigene Armee vor dem Kampf: " + (S.OwnPreview.Value ? "an" : "aus"));
    }

    /// <summary>Beim nächsten Aufruf neu zählen (die Werte des Gegners haben sich geändert).</summary>
    public static void Auffrischen() => _wiederAb = 0f;

    /// <summary>Werte bei Bedarf auffrischen. true = es gibt eigene Truppen.</summary>
    public static bool Bereit()
    {
        if (Time.unscaledTime < _wiederAb) return _bereit;
        _wiederAb = Time.unscaledTime + Pause;
        _bereit = Zaehlen();
        return _bereit;
    }

    private static bool Zaehlen()
    {
        var felder = KingdomAreaManager.areas;
        var regeln = Core.Wave.Options;
        if (felder == null || regeln == null) return false;

        // Dieselben Grenzen gelten im Kampf für jede eigene Einheit (siehe Heereswerte).
        double grenzeLeben = regeln.HPCap, grenzeSchaden = regeln.StrengthCap;
        double leben = 0, schaden = 0, lebenSumme = 0, schadenSumme = 0;
        long anzahl = 0;
        for (int i = 0; i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked || !feld.HasPlaced || feld.IsCastle || !feld.IsTroop) continue;
            var einheit = feld.GetFirstAlive();
            if (einheit == null) continue;
            var stand = Kampfzaehler.Feld(feld.InPlot, einheit.GetMaxHP(), einheit.GetAttackStrength(), grenzeLeben, grenzeSchaden);
            if (stand.Lebend == 0) continue;
            anzahl += stand.Lebend;
            leben = Math.Max(leben, stand.Leben);
            schaden = Math.Max(schaden, stand.Schaden);
            lebenSumme += stand.LebenSumme;
            schadenSumme += stand.SchadenSumme;
        }
        if (anzahl == 0) return false;

        bool de = Spielsprache.Deutsch;
        var koenig = Core.Wave.PlayerKing?.Scriptable;
        Werte.Titel = koenig == null ? (de ? "Deine Armee" : "Your army") : (de ? "Deine Armee: " : "Your army: ") + koenig.name;
        Werte.Anzahl = PercentMode.FormatNumber(anzahl);
        Werte.Leben = Heereswerte.Hoechster(leben, grenzeLeben);
        Werte.Schaden = Heereswerte.Hoechster(schaden, grenzeSchaden);
        Werte.LebenSumme = Heereswerte.Zahl(lebenSumme);
        Werte.SchadenSumme = Heereswerte.Zahl(schadenSumme);
        Werte.Vergleich = Gegnervorschau.Gegner is { } g
            ? new Vergleich
            {
                Anzahl = Anteil.Von(anzahl, g.Anzahl),
                Leben = Anteil.Von(leben, g.Leben),
                Schaden = Anteil.Von(schaden, g.Schaden),
                LebenSumme = Anteil.Von(lebenSumme, g.LebenSumme),
                SchadenSumme = Anteil.Von(schadenSumme, g.SchadenSumme),
            }
            : null;
        return true;
    }
}
