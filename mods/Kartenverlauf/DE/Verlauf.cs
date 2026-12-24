using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NineKingsKartenverlauf;

/// <summary>Ein belegtes Feld zu einem Zeitpunkt.</summary>
internal sealed class FeldStand
{
    public string Id;                                        // interner Kartenname
    public string Name;                                      // Kartenname in der Spielsprache
    public bool Unvollstaendig;                              // Werte gerade nicht lesbar (keine lebende Einheit auf dem Feld)
    public readonly Dictionary<string, double> Werte = new(); // nur Werte ungleich 0
}

/// <summary>Was sich auf einem Feld geändert hat. null = Feld davor bzw. danach leer.</summary>
internal sealed class FeldAenderung
{
    [JsonPropertyName("feld")] public string Feld { get; set; }
    [JsonPropertyName("vorId")] public string VorId { get; set; }
    [JsonPropertyName("vorName")] public string VorName { get; set; }
    [JsonPropertyName("id")] public string Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("werte")] public Dictionary<string, double?[]> Werte { get; set; } = new(); // Wert -> [davor, danach]
}

/// <summary>Eine Zeile der Rohdaten.</summary>
internal sealed class Zeile
{
    public const string Start = "start", Karte = "karte", Erlass = "erlass", Dazwischen = "dazwischen", Gespeichert = "gespeichert", Geladen = "geladen";

    [JsonPropertyName("t")] public string Typ { get; set; }
    [JsonPropertyName("zeit")] public double Zeit { get; set; }          // Spielzeit des Durchgangs in Sekunden, wie UnscaledTimeInGame im Spielstand
    [JsonPropertyName("jahr")] public int Jahr { get; set; }
    [JsonPropertyName("seed")] public int? Seed { get; set; }            // nur start
    [JsonPropertyName("koenig")] public string Koenig { get; set; }      // nur start
    [JsonPropertyName("ab")] public int? Ab { get; set; }                // nur geladen: letzte gültige Zeile (ab 0 gezählt)
    [JsonPropertyName("jahrVon")] public int? JahrVon { get; set; }      // nur dazwischen
    [JsonPropertyName("id")] public string Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("ziel")] public string Ziel { get; set; }
    [JsonPropertyName("ueberlappt")] public bool? Ueberlappt { get; set; } // die Aktion davor wirkte noch nach
    [JsonPropertyName("gold")] public long[] Gold { get; set; }
    [JsonPropertyName("felder")] public List<FeldAenderung> Felder { get; set; }
    [JsonPropertyName("global")] public Dictionary<string, string[]> Global { get; set; } // Spielvariable -> [davor, danach]

    [JsonIgnore] public bool IstEintrag => Typ is Karte or Erlass or Dazwischen;
}

/// <summary>
/// Rohdaten eines Durchgangs: eine JSON-Zeile je Ereignis, es wird nur angehängt.
///
/// Das Spiel speichert nicht nach jeder Karte. Wird ein Spielstand geladen, sind alle später gespielten Karten
/// verworfen. Dafür steht beim Speichern und beim Laden die Spielzeit in den Rohdaten: Die Zeile "geladen" nennt die
/// letzte Zeile, die zum geladenen Stand gehört. Verworfenes bleibt in den Rohdaten, zählt aber nicht mehr zum Verlauf.
/// So stimmt der Verlauf auch, wenn eine ältere Sicherung wiederhergestellt wird, und am Spielstand ändert sich nichts.
/// </summary>
internal static class Rohdaten
{
    private const double Gleich = 0.05; // Sekunden

    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Anhaengen(string datei, Zeile z)
        => File.AppendAllText(datei, JsonSerializer.Serialize(z, Json) + "\n", new UTF8Encoding(false));

    /// <summary>Alle Zeilen. Unlesbare (z.B. nach einem Absturz beim Schreiben) sind null, damit die Zählung stimmt.</summary>
    public static List<Zeile> Lesen(string datei)
    {
        var alle = new List<Zeile>();
        using var strom = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var leser = new StreamReader(strom, Encoding.UTF8);
        while (leser.ReadLine() is { } text)
        {
            try { alle.Add(JsonSerializer.Deserialize<Zeile>(text, Json)); }
            catch (JsonException) { alle.Add(null); }
        }
        return alle;
    }

    /// <summary>Nummern der gültigen Zeilen in zeitlicher Folge.</summary>
    public static List<int> Pfad(IReadOnlyList<Zeile> alle, int bis = -1)
    {
        var pfad = new List<int>();
        int i = bis < 0 ? alle.Count - 1 : bis;
        while (i >= 0)
        {
            var z = alle[i];
            if (z?.Typ == Zeile.Geladen && z.Ab is { } ab && ab < i) { i = ab; continue; }
            if (z != null) pfad.Add(i);
            i--;
        }
        pfad.Reverse();
        return pfad;
    }

    /// <summary>
    /// Datei des Durchgangs, aus dem dieser Spielstand stammt, mit "geladen"-Zeile, falls danach noch etwas mitgeschrieben war.
    /// null = zu diesem Durchgang gibt es noch keine Datei.
    /// </summary>
    public static string Fortsetzen(string ordner, int seed, string koenig, double zeit, int jahr)
    {
        if (zeit < 1 || !Directory.Exists(ordner)) return null; // frischer Durchgang, auch bei gleichem Startwert (Tagesherausforderung)
        var passend = new List<(string Datei, List<Zeile> Zeilen)>();
        foreach (var datei in Directory.GetFiles(ordner, "*_" + seed.ToString(CultureInfo.InvariantCulture) + ".jsonl")
                     .OrderByDescending(File.GetLastWriteTimeUtc))
        {
            var zeilen = Lesen(datei);
            if (zeilen.Count > 0 && zeilen[0] is { Typ: Zeile.Start } s && s.Seed == seed && s.Koenig == koenig) passend.Add((datei, zeilen));
        }

        // Genau dieser Spielstand wurde beim Mitschreiben gespeichert
        foreach (var (datei, zeilen) in passend)
            for (int i = zeilen.Count - 1; i >= 0; i--)
                if (zeilen[i]?.Typ == Zeile.Gespeichert && Math.Abs(zeilen[i].Zeit - zeit) < Gleich)
                    return Anschliessen(datei, zeilen, i, zeit, jahr);

        // Sonst (z.B. zwischendurch ohne Mod gespielt) alles bis zu dieser Spielzeit behalten
        foreach (var (datei, zeilen) in passend)
        {
            var pfad = Pfad(zeilen);
            for (int p = pfad.Count - 1; p >= 0; p--)
                if (zeilen[pfad[p]].Zeit <= zeit + Gleich)
                    return Anschliessen(datei, zeilen, pfad[p], zeit, jahr);
        }
        return null;
    }

    private static string Anschliessen(string datei, List<Zeile> zeilen, int ab, double zeit, int jahr)
    {
        ZeilenendeSichern(datei);
        if (ab < zeilen.Count - 1) Anhaengen(datei, new Zeile { Typ = Zeile.Geladen, Zeit = zeit, Jahr = jahr, Ab = ab });
        return datei;
    }

    private static void ZeilenendeSichern(string datei)
    {
        using var strom = new FileStream(datei, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
        if (strom.Length == 0) return;
        strom.Seek(-1, SeekOrigin.End);
        if (strom.ReadByte() != '\n') strom.WriteByte((byte)'\n');
    }
}

/// <summary>Vergleicht zwei Zustände des Spielfelds.</summary>
internal static class Vergleich
{
    public static List<FeldAenderung> Unterschiede(Dictionary<string, FeldStand> vor, Dictionary<string, FeldStand> nach)
    {
        var liste = new List<FeldAenderung>();
        foreach (var feld in vor.Keys.Union(nach.Keys).OrderBy(k => k, StringComparer.Ordinal))
        {
            vor.TryGetValue(feld, out var a);
            nach.TryGetValue(feld, out var b);
            var d = new FeldAenderung { Feld = feld, VorId = a?.Id, VorName = a?.Name, Id = b?.Id, Name = b?.Name };
            IEnumerable<string> werte = (a?.Werte.Keys ?? Enumerable.Empty<string>()).Union(b?.Werte.Keys ?? Enumerable.Empty<string>());
            foreach (var w in werte)
            {
                double? x = Wert(a, w), y = Wert(b, w);
                if (x is { } p && y is { } q && Gleich(p, q)) continue;
                d.Werte[w] = new[] { x, y };
            }
            if (d.Werte.Count > 0 || a?.Id != b?.Id) liste.Add(d);
        }
        return liste;
    }

    private static double? Wert(FeldStand s, string w) => s == null ? null : s.Werte.TryGetValue(w, out double v) ? v : 0;

    private static bool Gleich(double a, double b) => a.Equals(b) || Math.Abs(a - b) <= 1e-9 * Math.Max(Math.Abs(a), Math.Abs(b));

    /// <summary>Gerade nicht lesbare Werte aus dem letzten Zustand übernehmen, damit sie nicht als Verlust erscheinen.</summary>
    public static void Auffuellen(Dictionary<string, FeldStand> stand, Dictionary<string, FeldStand> letzter)
    {
        if (letzter == null) return;
        foreach (var (feld, s) in stand)
        {
            if (!s.Unvollstaendig || !letzter.TryGetValue(feld, out var alt) || alt.Id != s.Id) continue;
            foreach (var (w, v) in alt.Werte) s.Werte.TryAdd(w, v);
        }
    }
}
