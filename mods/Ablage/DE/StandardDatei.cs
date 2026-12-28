using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NineKingsAblage;

/// <summary>Eine Fähigkeit im Raster: Feld und Begriff des Spiels (z.B. "Perk_Expander").</summary>
internal struct RasterPlatz
{
    public int X, Y;
    public string Begriff;
    public RasterPlatz(int x, int y, string begriff) { X = x; Y = y; Begriff = begriff; }
}

/// <summary>Eine Fähigkeit auf einem Ablagefeld.</summary>
internal struct AblagePlatz
{
    public Bin Bin;
    public string Ansicht, Id;
    public AblagePlatz(Bin bin, string ansicht, string id) { Bin = bin; Ansicht = ansicht; Id = id; }
}

/// <summary>
/// Die Standardeinstellung. Allgemeine Fähigkeiten (universell, Regenbogen) gelten für alle Könige,
/// Königsfähigkeiten stehen je König darin. Was weder im Raster noch auf einem Ablagefeld steht, gehört in die Reihe.
/// Datei: BepInEx\config\nils.ninekings.ablage.standard.txt, Spalten mit Tab getrennt:
///   Raster  König|*  x,y      Begriff
///   Not     König|*  Ansicht  Fähigkeit   (ebenso Maybe)
///   Koenig  König    -        -           (für diesen König sind Königsfähigkeiten gespeichert)
/// </summary>
internal class StandardDatei
{
    internal const string Alle = "*";

    internal class Teil
    {
        public readonly List<RasterPlatz> Raster = new();
        public readonly List<AblagePlatz> Ablage = new();
    }

    private readonly string _path;
    private readonly Dictionary<string, Teil> _teile = new();

    public StandardDatei(string path) { _path = path; }

    /// <summary>Allgemeiner Teil oder null, wenn noch nichts gespeichert ist.</summary>
    public Teil Allgemein => _teile.TryGetValue(Alle, out var t) ? t : null;

    /// <summary>Königsfähigkeiten dieses Königs oder null, wenn für ihn noch nichts gespeichert ist.</summary>
    public Teil Koenig(string king) => _teile.TryGetValue(king, out var t) ? t : null;

    public void Setzen(string king, Teil allgemein, Teil koenig)
    {
        _teile[Alle] = allgemein;
        _teile[king] = koenig;
    }

    public void Laden()
    {
        _teile.Clear();
        if (!File.Exists(_path)) return;
        foreach (var line in File.ReadAllLines(_path, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
            var p = line.Split('\t');
            if (p.Length < 4) continue;
            if (!_teile.TryGetValue(p[1], out var teil)) _teile[p[1]] = teil = new Teil();
            if (p[0] == "Raster")
            {
                var xy = p[2].Split(',');
                if (xy.Length == 2 && int.TryParse(xy[0], out int x) && int.TryParse(xy[1], out int y))
                    teil.Raster.Add(new RasterPlatz(x, y, p[3]));
            }
            else if (Enum.TryParse(p[0], true, out Bin bin) && bin != Bin.None)
                teil.Ablage.Add(new AblagePlatz(bin, p[2], p[3]));
        }
    }

    /// <summary>Schreibt die Datei. Die vorige Fassung bleibt als .bak daneben liegen.</summary>
    public void Speichern()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# 9 Kings Faehigkeiten-Ablage, Standardeinstellung: Platz <Tab> Koenig (* = alle) <Tab> Ansicht oder Feld <Tab> Faehigkeit");
        foreach (var kv in _teile.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            if (kv.Key != Alle) sb.AppendLine($"Koenig\t{kv.Key}\t-\t-");
            foreach (var r in kv.Value.Raster) sb.AppendLine($"Raster\t{kv.Key}\t{r.X},{r.Y}\t{r.Begriff}");
            foreach (var a in kv.Value.Ablage) sb.AppendLine($"{a.Bin}\t{kv.Key}\t{a.Ansicht}\t{a.Id}");
        }
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
        if (File.Exists(_path)) File.Copy(_path, _path + ".bak", true);
        File.Move(tmp, _path, true);
    }

    /// <summary>
    /// Raster aus allgemeinen und Königsfähigkeiten. Allgemeine haben Vorrang; Königsfähigkeiten, deren Feld
    /// schon vergeben ist, kommen nach <paramref name="ohnePlatz"/> und werden danach auf freie Felder verteilt.
    /// </summary>
    internal static List<RasterPlatz> Zusammenlegen(IEnumerable<RasterPlatz> allgemein, IEnumerable<RasterPlatz> koenig, List<RasterPlatz> ohnePlatz)
    {
        var raster = new List<RasterPlatz>();
        var belegt = new HashSet<(int, int)>();
        var drin = new HashSet<string>();
        foreach (var r in allgemein)
            if (!drin.Contains(r.Begriff) && belegt.Add((r.X, r.Y))) { drin.Add(r.Begriff); raster.Add(r); }
        foreach (var r in koenig)
        {
            if (!drin.Add(r.Begriff)) continue;
            if (belegt.Add((r.X, r.Y))) raster.Add(r);
            else ohnePlatz.Add(r);
        }
        return raster;
    }

    /// <summary>Verteilt Fähigkeiten ohne Platz auf die nächstgelegenen freien Felder. Gibt zurück, wie viele untergekommen sind.</summary>
    internal static int Verteilen(List<RasterPlatz> raster, List<RasterPlatz> ohnePlatz, List<(int x, int y)> frei)
    {
        int n = 0;
        foreach (var r in ohnePlatz)
        {
            if (frei.Count == 0) break;
            var ziel = frei.OrderBy(f => Math.Abs(f.x - r.X) + Math.Abs(f.y - r.Y)).ThenByDescending(f => f.y).ThenBy(f => f.x).First();
            frei.Remove(ziel);
            raster.Add(new RasterPlatz(ziel.x, ziel.y, r.Begriff));
            n++;
        }
        return n;
    }
}
