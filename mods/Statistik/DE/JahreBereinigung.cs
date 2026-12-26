using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Core;

namespace NineKingsStatistik;

/// <summary>Einmalige Bereinigung der Bestwerte aus Versionen vor 1.26, die auch laufende Durchgänge gezählt haben.</summary>
internal static class JahreBereinigung
{
    /// <summary>
    /// Entfernt Werte über dem Bestwert des Spiels (0 = unbekannt) und Werte, die dem Stand eines offenen Durchgangs entsprechen.
    /// Der gezählte Wert kann dem gespeicherten Stand um ein Jahr voraus sein.
    /// </summary>
    public static List<string> Entfernen(Dictionary<CardOwnership, int> best, Dictionary<string, int> bestDiff, int bestwertSpiel, int versatz, List<string> offeneStaende)
    {
        var offen = new List<(string koenig, string grad, int jahr)>();
        foreach (var t in offeneStaende)
        {
            // Die Eckdaten stehen vor der großen Liste der Felder
            int ende = t.IndexOf("\"Areas\"", StringComparison.Ordinal);
            string kopf = ende < 0 ? t : t.Substring(0, ende);
            string koenig = Text(kopf, "PlayerKing");
            int jahr = Math.Max(Zahl(kopf, "WaveNumber"), Zahl(kopf, "MaxReachedWaveNumber"));
            if (koenig.Length > 0 && jahr > 0) offen.Add((koenig == "Joker" ? koenig : "KingOf" + koenig, Text(kopf, "Difficulty"), jahr + versatz));
        }
        bool Unfertig(string koenig, string grad, int wert)
        {
            if (bestwertSpiel > 0 && wert > bestwertSpiel + versatz) return true;
            foreach (var o in offen)
                if (o.koenig == koenig && (grad == null || o.grad == grad) && wert >= o.jahr && wert <= o.jahr + 1) return true;
            return false;
        }

        var weg = new List<string>();
        foreach (var e in new List<KeyValuePair<string, int>>(bestDiff))
        {
            var p = e.Key.Split('|');
            if (Unfertig(p[0], p[1], e.Value)) { bestDiff.Remove(e.Key); weg.Add(e.Key + "=" + e.Value); }
        }
        foreach (var e in new List<KeyValuePair<CardOwnership, int>>(best))
        {
            if (!Unfertig(e.Key.ToString(), null, e.Value)) continue;
            // Es gilt der beste Wert, der auf einem Schwierigkeitsgrad übrig ist
            int rest = 0;
            foreach (var d in bestDiff) if (d.Key.StartsWith(e.Key + "|", StringComparison.Ordinal)) rest = Math.Max(rest, d.Value);
            if (rest == e.Value) continue;
            if (rest > 0) best[e.Key] = rest; else best.Remove(e.Key);
            weg.Add(e.Key + "=" + e.Value);
        }
        return weg;
    }

    private static string Text(string t, string name)
    {
        var m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*\"([^\"]*)\"");
        return m.Success ? m.Groups[1].Value : "";
    }

    private static int Zahl(string t, string name)
    {
        var m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*(-?\\d+)");
        return m.Success && int.TryParse(m.Groups[1].Value, out var v) ? v : 0;
    }
}
