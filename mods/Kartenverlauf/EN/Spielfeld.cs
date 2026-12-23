using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Core;
using Core.Kingdoms;
using Gameplay;
using Policies;

namespace NineKingsKartenverlauf;

/// <summary>Liest das Spielfeld aus. Die Werte kommen aus derselben Funktion, mit der das Spiel sie in den Spielstand schreibt.</summary>
internal static class Spielfeld
{
    /// <summary>Alle belegten eigenen Felder, Schlüssel "x/y" wie XCoordinate und YCoordinate im Spielstand.</summary>
    public static Dictionary<string, FeldStand> Lesen()
    {
        var stand = new Dictionary<string, FeldStand>();
        var felder = KingdomAreaManager.areas;
        for (int i = 0; felder != null && i < felder.Length; i++)
        {
            var feld = felder[i];
            if (feld == null || feld.MultiplayerEnemyArea || !feld.HasPlaced) continue;
            stand[Ort(feld)] = Lesen(feld);
        }
        return stand;
    }

    public static string Ort(KingdomArea feld)
    {
        var p = feld.GetGridPosition();
        return p.x.ToString(CultureInfo.InvariantCulture) + "/" + p.y.ToString(CultureInfo.InvariantCulture);
    }

    private static FeldStand Lesen(KingdomArea feld)
    {
        var karte = feld.Placed;
        string id = Kartennamen.Id(karte);
        var s = new FeldStand { Id = id, Name = Kartennamen.Karte(karte, id) };

        void Wert(string name, double v) { if (v != 0) s.Werte[name] = v; }

        Wert("stufe", karte.TooltipLevel);
        if (feld.IsTroop) Wert("einheiten", feld.GetTroopCount());

        if (GameSnapshot.StatsSnapshot.TryCaptureSnapshot(feld, out var w) && w != null)
        {
            Wert("leben", w.MaxHP);
            Wert("schaden", w.Strength);
            Wert("angriffstempo", w.AttackSpeed);
            Wert("zweitangriff", w.SecondaryAttackSpeed);
            Wert("zweitangriffBonus", w.SecondaryAttackSpeedBoost);
            Wert("lauftempo", w.WalkSpeed);
            Wert("betaeubung", w.StunDuration);
            Wert("betaeubungBonus", w.StunDurationBoost);
            Wert("kritSchaden", w.CritMultiplier);
            Wert("kritChance", w.CritChance);
            Wert("projektile", w.Projectiles);
            Wert("wirkungen", w.EffectStacks);
        }
        else s.Unvollstaendig = true;

        var b = feld._areaBoost;
        Wert("lebensraub", b.LifeStealBoost);
        Wert("frost", b.FreezeBoost);
        Wert("blitz", b.ThunderBoost);
        Wert("smite", b.SmiteBoost);
        Wert("verbrennung", b.CombustionBoost);
        Wert("explosion", b.ExplosionBoost);
        Wert("stahlmantel", b.SteelCoatBoost);
        Wert("gift", b.VenomBoost);
        Wert("midas", b.MidasTouchBoost);
        Wert("adrenalin", b.AdrenalineBoost);
        Wert("reinforce", b.ReinforceBoost);
        return s;
    }

    // ---------- Spielvariablen ----------

    // Viele Erlasse ändern kein Feld, sondern eine Regel, z.B. TOWERS_STRENGTH_BOOST. Diese Werte heißen im Spiel alle GROSS_MIT_STRICH.
    private static readonly PropertyInfo[] _variablen = typeof(PolicyVariables)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.Name == p.Name.ToUpperInvariant()
                    && (p.PropertyType == typeof(int) || p.PropertyType == typeof(long) || p.PropertyType == typeof(float)
                        || p.PropertyType == typeof(double) || p.PropertyType == typeof(bool)))
        .ToArray();

    public static Dictionary<string, string> Variablen()
    {
        var werte = new Dictionary<string, string>();
        var v = PolicyVariables.Instance;
        if (v == null) return werte;
        foreach (var p in _variablen) werte[p.Name] = Convert.ToString(p.GetValue(v), CultureInfo.InvariantCulture);
        return werte;
    }

    public static Dictionary<string, string[]> Unterschiede(Dictionary<string, string> vor, Dictionary<string, string> nach)
    {
        var d = new Dictionary<string, string[]>();
        foreach (var (name, neu) in nach)
            if (vor.TryGetValue(name, out var alt) && alt != neu) d[name] = new[] { alt, neu };
        return d.Count > 0 ? d : null;
    }
}
