using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Core;
using Core.Entities;
using Core.Kingdoms;
using HarmonyLib;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Zählt mit, was Unterstützungsgebäude bewirkt haben: Gold, Verstärkungen, Truppen usw. Das Spiel führt dazu nichts.
///
/// Gemessen wird am Ergebnis: Vor einer Auslösung (WaveBeginOnceEffect_OneShot) merkt sich die Mod Verstärkung und
/// Einheitenzahl aller eigenen Felder sowie das Gold, danach zählt der Unterschied für das auslösende Gebäude. So sind
/// auch Erlasse und andere Zuschläge enthalten. Der Verstärker (Amplifier) greift mitten in fremde Verstärkungen ein:
/// Er meldet jede Weitergabe über CheckAchievement_Taylorism, der Unterschied seit PreProcessBoost gehört dann ihm.
///
/// Verstärkungen multiplizieren sich im Spiel. Deshalb wird je Zielfeld ein Gesamtfaktor geführt, keine Prozentsumme.
///
/// Der Stand liegt als eigener Eintrag in KingdomArea.customProperties. Das Spiel speichert ihn dadurch im Spielstand mit
/// und verwirft ihn, wenn das Gebäude verschwindet. Am Spielgeschehen ändert die Mod nichts.
/// </summary>
internal static class Wirkungszaehler
{
    private const string Schluessel = "NineKingsFeldAnzeige.Wirkung";
    private const string Fassung = "1";

    private enum Art { Verstaerkung, Truppen, Gold, Effekte, Ausbau, Karten, Verstaerker }

    // Klassennamen des Spiels. MasonsGuild ist die Karte "Fanal", Workshop der Schrein.
    private static readonly Dictionary<string, Art> Gebaeude = new()
    {
        { nameof(Blacksmith), Art.Verstaerkung },
        { nameof(ScoutTower), Art.Verstaerkung },
        { nameof(Forest), Art.Verstaerkung },
        { nameof(MasonsGuild), Art.Verstaerkung },
        { nameof(Temple), Art.Verstaerkung },
        { nameof(Camp), Art.Verstaerkung },
        { nameof(Mangler), Art.Verstaerkung },
        { nameof(Quarry), Art.Verstaerkung },
        { nameof(Recycler), Art.Verstaerkung },
        { nameof(WallMaker), Art.Verstaerkung },
        { nameof(Farm), Art.Truppen },
        { nameof(Cemetery), Art.Truppen },
        { nameof(Vault), Art.Gold },
        { nameof(Library), Art.Effekte },
        { nameof(Workshop), Art.Ausbau },
        { nameof(Trashmaker), Art.Karten },
        { nameof(Amplifier), Art.Verstaerker },
    };

    // ---------- Werte einer Verstärkung, in der Reihenfolge der Felder von Core.Boost (je 8 Byte) ----------

    private enum Rechnung
    {
        Mal,        // Faktor, Grundwert 1
        MalPlusEins, // Zuschlag, Grundwert 0, wird als (1 + x) multipliziert
        Tempo,      // Verzögerung: kleiner ist schneller
        Anteil,     // wird addiert, Anzeige in Prozent
        Anzahl      // wird addiert, Anzeige als Zahl
    }

    private readonly struct Wert
    {
        public readonly string De, En;
        public readonly Rechnung Rechnung;
        public readonly bool Ganzzahl;
        public Wert(string de, string en, Rechnung r, bool ganz = false) { De = de; En = en; Rechnung = r; Ganzzahl = ganz; }
        public bool Addiert => Rechnung is Rechnung.Anteil or Rechnung.Anzahl;
    }

    private static readonly Wert[] Werte =
    {
        new("Leben", "Health", Rechnung.Mal),
        new("Schaden", "Damage", Rechnung.Mal),
        new("Schaden des ersten Treffers", "First hit damage", Rechnung.Mal),
        new("Angriffstempo", "Attack speed", Rechnung.Tempo),
        new("Zweites Angriffstempo", "Secondary attack speed", Rechnung.MalPlusEins),
        new("Betäubungsdauer", "Stun duration", Rechnung.MalPlusEins),
        new("Lauftempo", "Walk speed", Rechnung.Mal),
        new("Lebensraub", "Life steal", Rechnung.Anteil),
        new("Kritischer Schaden", "Critical damage", Rechnung.Mal),
        new("Kritische Trefferchance", "Critical chance", Rechnung.Anteil),
        new("Frost", "Freeze", Rechnung.Anzahl, true),
        new("Blitz", "Thunder", Rechnung.Anzahl, true),
        new("Smite", "Smite", Rechnung.Anzahl, true),
        new("Verbrennung", "Combustion", Rechnung.Anzahl, true),
        new("Explosion", "Explosion", Rechnung.Anzahl, true),
        new("Stahlmantel", "Steel coat", Rechnung.Anzahl, true),
        new("Gift", "Venom", Rechnung.Anzahl, true),
        new("Midas", "Midas touch", Rechnung.Anzahl, true),
        new("Adrenalin", "Adrenaline", Rechnung.Anzahl, true),
        new("Reinforce", "Reinforce", Rechnung.Anteil),
        new("Frostradius", "Freeze range", Rechnung.Mal),
        new("Verbrennungsradius", "Combustion range", Rechnung.Mal),
    };

    // ---------- Stand je Gebäude ----------

    private sealed class Ziel
    {
        public int Treffer;                                  // wie oft verstärkt
        public long Truppen;                                 // hinzugefügt (Zerfleischer: gefressen, negativ)
        public readonly Dictionary<int, double> Summe = new(); // Wert -> Faktor bzw. Summe
    }

    private sealed class Stand
    {
        public string Klasse;
        public IntPtr Eintraege;                             // customProperties, zu denen dieser Stand gehört
        public KingdomArea Feld;
        public int Ausloesungen, Erfolge;
        public long Gold;
        public bool Geaendert;
        public readonly SortedDictionary<int, Ziel> Ziele = new(); // Feldnummer -> Wirkung
    }

    private sealed class Lauf
    {
        public Stand Stand;
        public Art Art;
    }

    private static readonly Dictionary<IntPtr, Stand> _staende = new(); // Feld -> Stand
    private static readonly Dictionary<IntPtr, string> _klassen = new();
    private static readonly Stack<Lauf> _laeufe = new();                 // laufende Auslösungen (das Lager löst andere aus)
    private static int _laufBild, _vergleichBild = -1;

    private static IntPtr _durchlauf, _felderArray;
    private static KingdomArea[] _felder = Array.Empty<KingdomArea>();
    private static Boost[] _verstaerkung = Array.Empty<Boost>();
    private static int[] _einheiten = Array.Empty<int>();
    private static long _gold;
    private static bool _fehlerGemeldet;

    // ---------- Patches ----------

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".wirkung");
        int n = 0;
        foreach (var t in new[]
                 {
                     typeof(Blacksmith), typeof(ScoutTower), typeof(Forest), typeof(MasonsGuild), typeof(Temple), typeof(Camp),
                     typeof(Mangler), typeof(Quarry), typeof(Recycler), typeof(WallMaker), typeof(Farm), typeof(Cemetery),
                     typeof(Vault), typeof(Library), typeof(Workshop), typeof(Trashmaker)
                 })
            if (Patch(h, t, "WaveBeginOnceEffect_OneShot", nameof(VorAusloesung), nameof(NachAusloesung))) n++;
        bool weitergabe = Patch(h, typeof(KingdomArea), "PreProcessBoost", nameof(VorVerstaerkung), null)
                          & Patch(h, typeof(Building), "CheckAchievement_Taylorism", nameof(BeiWirkung), null);
        Plugin.Logger.LogInfo($"Wirkung der Unterstützungsgebäude wird mitgezählt ({n} Gebäudearten, Verstärker: {(weitergabe ? "ja" : "nein")}).");
    }

    private static bool Patch(Harmony h, Type t, string methode, string vor, string nach)
    {
        try
        {
            var m = AccessTools.DeclaredMethod(t, methode) ?? throw new MissingMethodException(methode);
            h.Patch(m, prefix: new HarmonyMethod(typeof(Wirkungszaehler), vor),
                postfix: nach == null ? null : new HarmonyMethod(typeof(Wirkungszaehler), nach));
            return true;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"{t.Name}.{methode} nicht mitlesbar (andere Spielversion?): {e.Message}");
            return false;
        }
    }

    private static void VorAusloesung(Entity __instance)
    {
        try
        {
            if (_laeufe.Count > 0 && _laufBild != Time.frameCount) _laeufe.Clear(); // abgebrochene Auslösung
            _laufBild = Time.frameCount;
            if (_laeufe.Count > 0) Verbuchen(_laeufe.Peek());
            else Merken();
            // auch ohne Stand ablegen (gegnerische Felder), damit NachAusloesung den richtigen Eintrag wegnimmt
            _laeufe.Push(NeuerLauf(__instance));
        }
        catch (Exception e) { Melden(e); }
    }

    private static void NachAusloesung(bool __result)
    {
        try
        {
            if (_laeufe.Count == 0) return;
            var lauf = _laeufe.Peek();
            Verbuchen(lauf);
            _laeufe.Pop();
            if (lauf.Stand == null) return;
            lauf.Stand.Ausloesungen++;
            if (__result) lauf.Stand.Erfolge++;
            lauf.Stand.Geaendert = true;
        }
        catch (Exception e) { Melden(e); }
    }

    // Direkt vor jeder dauerhaften Verstärkung eines Felds, noch bevor ein Verstärker sie weitergibt
    private static void VorVerstaerkung()
    {
        try
        {
            if (Laeuft) Verbuchen(_laeufe.Peek());
            else Merken();
            _vergleichBild = Time.frameCount;
        }
        catch (Exception e) { Melden(e); }
    }

    // Das Spiel ruft dies nach jeder erfolgreichen Wirkung auf dem Gebäude auf, von dem sie stammt.
    private static void BeiWirkung(Building __instance)
    {
        try
        {
            if (Klasse(__instance) != nameof(Amplifier)) return;
            var lauf = NeuerLauf(__instance);
            if (lauf.Stand == null) return;
            // Ohne vorherige Verstärkung hat der Verstärker eine Stufe weitergegeben.
            bool verstaerkt = _vergleichBild == Time.frameCount && Verbuchen(lauf);
            if (!verstaerkt) lauf.Stand.Erfolge++;
            lauf.Stand.Geaendert = true;
        }
        catch (Exception e) { Melden(e); }
    }

    private static bool Laeuft => _laeufe.Count > 0 && _laufBild == Time.frameCount;

    private static void Melden(Exception e)
    {
        if (_fehlerGemeldet) return;
        _fehlerGemeldet = true;
        Plugin.Logger.LogWarning("Wirkung der Unterstützungsgebäude: " + e);
    }

    // ---------- Messen ----------

    private static string Klasse(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase o)
    {
        IntPtr k = Il2CppInterop.Runtime.IL2CPP.il2cpp_object_get_class(o.Pointer);
        if (!_klassen.TryGetValue(k, out string name))
            _klassen[k] = name = System.Runtime.InteropServices.Marshal.PtrToStringAnsi(Il2CppInterop.Runtime.IL2CPP.il2cpp_class_get_name(k));
        return name;
    }

    private static Lauf NeuerLauf(Entity quelle)
    {
        var lauf = new Lauf();
        string klasse = Klasse(quelle);
        if (!Gebaeude.TryGetValue(klasse, out lauf.Art) || quelle.IsMultiplayerEnemy) return lauf;
        var feld = quelle.Area;
        if (feld != null && !feld.MultiplayerEnemyArea) lauf.Stand = Holen(feld, klasse, true);
        return lauf;
    }

    /// <summary>Jetzigen Zustand aller Felder als Vergleich festhalten.</summary>
    private static void Merken()
    {
        var areas = KingdomAreaManager.areas;
        IntPtr p = areas == null ? IntPtr.Zero : areas.Pointer;
        if (p != _felderArray || (areas != null && areas.Length != _felder.Length))
        {
            _felderArray = p;
            _felder = areas == null ? Array.Empty<KingdomArea>() : areas.ToArray();
            _verstaerkung = new Boost[_felder.Length];
            _einheiten = new int[_felder.Length];
        }
        for (int i = 0; i < _felder.Length; i++)
        {
            var a = _felder[i];
            if (a == null) continue;
            _verstaerkung[i] = a._areaBoost;
            _einheiten[i] = a._inPlotCount;
        }
        _gold = Gold();
    }

    private static long Gold()
    {
        var data = Wave.Data;
        return data == null ? 0 : data.Currency;
    }

    /// <summary>Unterschied seit dem letzten Vergleich dem Gebäude gutschreiben. true = ein Feld wurde verstärkt.</summary>
    private static bool Verbuchen(Lauf lauf)
    {
        bool verstaerkt = false;
        for (int i = 0; i < _felder.Length; i++)
        {
            var a = _felder[i];
            if (a == null) continue;
            int einheiten = a._inPlotCount;
            if (einheiten != _einheiten[i])
            {
                long d = (long)einheiten - _einheiten[i];
                _einheiten[i] = einheiten;
                if (lauf.Stand != null && (lauf.Art == Art.Truppen ? d > 0 : lauf.Stand.Klasse == nameof(Mangler) && d < 0))
                {
                    ZielFeld(lauf.Stand, i).Truppen += d;
                    lauf.Stand.Geaendert = true;
                }
            }
            var neu = a._areaBoost;
            if (Verstaerkt(lauf, i, ref _verstaerkung[i], ref neu)) verstaerkt = true;
            _verstaerkung[i] = neu;
        }

        // Gold nur für die Auslösung selbst, nicht für einen dazwischen tätigen Verstärker
        if (lauf.Art != Art.Verstaerker)
        {
            long gold = Gold();
            if (lauf.Stand != null && (lauf.Art == Art.Gold ? gold > _gold : lauf.Art == Art.Ausbau && gold < _gold))
            {
                lauf.Stand.Gold += Math.Abs(gold - _gold);
                lauf.Stand.Geaendert = true;
            }
            _gold = gold;
        }
        return verstaerkt;
    }

    private static unsafe bool Verstaerkt(Lauf lauf, int feld, ref Boost alt, ref Boost neu)
    {
        if (sizeof(Boost) < Werte.Length * 8) return false;
        fixed (Boost* pa = &alt, pn = &neu)
        {
            long* a = (long*)pa, n = (long*)pn;
            Ziel ziel = null;
            for (int w = 0; w < Werte.Length; w++)
            {
                if (a[w] == n[w]) continue;
                double vorher = Werte[w].Ganzzahl ? a[w] : BitConverter.Int64BitsToDouble(a[w]);
                double nachher = Werte[w].Ganzzahl ? n[w] : BitConverter.Int64BitsToDouble(n[w]);
                double d = Werte[w].Rechnung switch
                {
                    Rechnung.Mal => nachher / vorher,
                    Rechnung.MalPlusEins => (1 + nachher) / (1 + vorher),
                    Rechnung.Tempo => vorher / nachher,
                    _ => nachher - vorher
                };
                bool addiert = Werte[w].Addiert;
                if (double.IsNaN(d) || double.IsInfinity(d) || d <= (addiert ? 1e-9 : 1 + 1e-9)) continue; // nur Zuwachs
                if (lauf.Stand == null || lauf.Art is not (Art.Verstaerkung or Art.Verstaerker)) return true;
                ziel ??= ZielFeld(lauf.Stand, feld);
                double bisher = ziel.Summe.TryGetValue(w, out double s) ? s : addiert ? 0 : 1;
                double summe = addiert ? bisher + d : bisher * d;
                ziel.Summe[w] = double.IsInfinity(summe) ? double.MaxValue : summe;
            }
            if (ziel == null) return false;
            ziel.Treffer++;
            lauf.Stand.Geaendert = true;
            return true;
        }
    }

    private static Ziel ZielFeld(Stand s, int feld)
    {
        if (!s.Ziele.TryGetValue(feld, out var z)) s.Ziele[feld] = z = new Ziel();
        return z;
    }

    // ---------- Speichern im Spielstand ----------

    /// <summary>Einmal pro Bild: geänderte Stände in die Felder schreiben.</summary>
    public static void Tick()
    {
        try
        {
            var data = Wave.Data;
            IntPtr durchlauf = data == null ? IntPtr.Zero : data.Pointer;
            if (durchlauf != _durchlauf)
            {
                _durchlauf = durchlauf;
                _staende.Clear();
                _laeufe.Clear();
                _felderArray = IntPtr.Zero;
                _felder = Array.Empty<KingdomArea>();
                return;
            }
            foreach (var s in _staende.Values)
            {
                if (!s.Geaendert) continue;
                s.Geaendert = false;
                if (s.Feld == null) continue;
                var werte = s.Feld.customProperties;
                // andere Liste oder Eintrag weg: Gebäude entfernt oder Spielstand geladen
                if (werte == null || werte.Pointer != s.Eintraege || !werte.ContainsKey(Schluessel)) continue;
                werte[Schluessel] = Schreiben(s);
            }
        }
        catch (Exception e) { Melden(e); }
    }

    private static Stand Holen(KingdomArea feld, string klasse, bool anlegen)
    {
        var werte = feld.customProperties;
        if (werte == null) return null;
        bool vorhanden = werte.ContainsKey(Schluessel);
        if (!vorhanden && !anlegen) return null;
        if (vorhanden && _staende.TryGetValue(feld.Pointer, out var s) && s.Eintraege == werte.Pointer
            && (klasse == null || s.Klasse == klasse)) return s;

        s = vorhanden ? Lesen(werte[Schluessel]) : null;
        if (s == null || (klasse != null && s.Klasse != klasse))
        {
            if (!anlegen) return null;
            s = new Stand { Klasse = klasse };
            werte[Schluessel] = Schreiben(s);
        }
        s.Feld = feld;
        s.Eintraege = werte.Pointer;
        _staende[feld.Pointer] = s;
        return s;
    }

    // 1|Klasse|Auslösungen|Erfolge|Gold|Feld:Treffer:Truppen:Wert=Summe,Wert=Summe|...
    private static string Schreiben(Stand s)
    {
        var c = CultureInfo.InvariantCulture;
        var b = new StringBuilder();
        b.Append(Fassung).Append('|').Append(s.Klasse).Append('|').Append(s.Ausloesungen.ToString(c)).Append('|')
            .Append(s.Erfolge.ToString(c)).Append('|').Append(s.Gold.ToString(c));
        foreach (var (feld, z) in s.Ziele)
            b.Append('|').Append(feld.ToString(c)).Append(':').Append(z.Treffer.ToString(c)).Append(':').Append(z.Truppen.ToString(c)).Append(':')
                .Append(string.Join(",", z.Summe.Select(p => p.Key.ToString(c) + "=" + p.Value.ToString("R", c))));
        return b.ToString();
    }

    private static Stand Lesen(string text)
    {
        try
        {
            var c = CultureInfo.InvariantCulture;
            var t = text.Split('|');
            if (t.Length < 5 || t[0] != Fassung) return null;
            var s = new Stand { Klasse = t[1], Ausloesungen = int.Parse(t[2], c), Erfolge = int.Parse(t[3], c), Gold = long.Parse(t[4], c) };
            for (int i = 5; i < t.Length; i++)
            {
                var f = t[i].Split(':');
                var z = new Ziel { Treffer = int.Parse(f[1], c), Truppen = long.Parse(f[2], c) };
                foreach (var p in f[3].Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = p.Split('=');
                    int w = int.Parse(kv[0], c);
                    if (w >= 0 && w < Werte.Length) z.Summe[w] = double.Parse(kv[1], c);
                }
                s.Ziele[int.Parse(f[0], c)] = z;
            }
            return s;
        }
        catch { return null; } // unlesbar: neu beginnen
    }

    // ---------- Anzeige ----------

    /// <summary>Hängt die Zeilen zum Gebäude auf diesem Feld an. Hat es noch nichts bewirkt, kommt nichts hinzu.</summary>
    public static void Zeilen(KingdomArea feld, List<string> zeilen)
    {
        var s = Holen(feld, null, false);
        if (s == null || !Gebaeude.TryGetValue(s.Klasse, out var art)) return;
        switch (art)
        {
            case Art.Gold:
                if (s.Gold > 0) zeilen.Add(T("Erwirtschaftetes Gold: ", "Gold earned: ") + Zahl(s.Gold));
                break;
            case Art.Truppen:
                var mit = s.Ziele.Values.Where(z => z.Truppen > 0).ToList();
                if (mit.Count > 0)
                    zeilen.Add(T("Einheiten hinzugefügt: ", "Units added: ") + Zahl(mit.Sum(z => (double)z.Truppen)) + AufFeldern(mit.Count));
                break;
            case Art.Effekte:
                if (s.Ausloesungen > 0)
                    zeilen.Add(T("Effekte verteilt: ", "Effects granted: ") + Zahl(s.Erfolge)
                               + T($" bei {Zahl(s.Ausloesungen)} {(s.Ausloesungen == 1 ? "Versuch" : "Versuchen")}", $" in {Zahl(s.Ausloesungen)} {(s.Ausloesungen == 1 ? "attempt" : "attempts")}"));
                break;
            case Art.Ausbau:
                if (s.Erfolge > 0) zeilen.Add(T("Gebäude ausgebaut: ", "Buildings upgraded: ") + Mal(s.Erfolge));
                if (s.Gold > 0) zeilen.Add(T("Dafür ausgegebenes Gold: ", "Gold spent: ") + Zahl(s.Gold));
                break;
            case Art.Karten:
                if (s.Erfolge > 0) zeilen.Add(T("Erzeugte Karten: ", "Cards created: ") + Zahl(s.Erfolge));
                break;
            case Art.Verstaerker:
                Verstaerkungen(s, T("Verstärkung weitergegeben: ", "Boosts passed on: "), zeilen);
                if (s.Erfolge > 0) zeilen.Add(T("Stufen weitergegeben: ", "Levels passed on: ") + Zahl(s.Erfolge));
                break;
            default:
                double gefressen = -s.Ziele.Values.Sum(z => (double)Math.Min(0, z.Truppen));
                if (gefressen > 0) zeilen.Add(T("Gefressene Einheiten: ", "Units eaten: ") + Zahl(gefressen));
                Verstaerkungen(s, T("Verstärkt: ", "Boosted: "), zeilen);
                break;
        }
    }

    // "Verstärkt: 24-mal auf 5 Feldern", dann je Wert "Schaden je Feld: +60 % bis +410 %"
    private static void Verstaerkungen(Stand s, string anfang, List<string> zeilen)
    {
        var ziele = s.Ziele.Values.Where(z => z.Treffer > 0).ToList();
        if (ziele.Count == 0) return;
        zeilen.Add(anfang + Mal(ziele.Sum(z => z.Treffer)) + AufFeldern(ziele.Count));
        for (int w = 0; w < Werte.Length; w++)
        {
            var summen = ziele.Where(z => z.Summe.ContainsKey(w)).Select(z => z.Summe[w]).ToList();
            if (summen.Count == 0) continue;
            string von = Zuwachs(w, summen.Min()), bis = Zuwachs(w, summen.Max());
            zeilen.Add(T(Werte[w].De, Werte[w].En) + (ziele.Count > 1 ? T(" je Feld: ", " per tile: ") : ": ")
                       + (von == bis ? von : von + T(" bis ", " to ") + bis));
        }
    }

    private static string Zuwachs(int w, double summe)
    {
        switch (Werte[w].Rechnung)
        {
            case Rechnung.Anzahl: return "+" + Zahl(summe);
            case Rechnung.Anteil: return "+" + PercentMode.FormatPercent(summe);
            default: // ab dem Hundertfachen ist der Faktor besser lesbar als die Prozentzahl
                return summe >= 100 ? "×" + Zahl(summe) : "+" + PercentMode.FormatPercent(summe - 1);
        }
    }

    private static string T(string de, string en) => Spielsprache.Deutsch ? de : en;
    private static string Zahl(double v) => PercentMode.FormatNumber(v);
    private static string Mal(int n) => Zahl(n) + T("-mal", n == 1 ? " time" : " times");
    private static string AufFeldern(int n) => T(n == 1 ? " auf 1 Feld" : $" auf {n} Feldern", n == 1 ? " on 1 tile" : $" on {n} tiles");
}
