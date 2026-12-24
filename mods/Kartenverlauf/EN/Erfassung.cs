using System;
using System.Collections.Generic;
using Core;
using Core.Itens;
using Core.Kingdoms;
using Gameplay;
using GameplayInterface;
using HarmonyLib;
using Policies;
using UnityEngine;

namespace NineKingsKartenverlauf;

/// <summary>
/// Hört im Spiel mit und gibt alles an den Mitschreiber weiter. Ändert nichts am Spielgeschehen.
///
/// Karte:     KingdomArea.PlaceCardFromHand, true = gelegt
/// Erlass:    GameplayData.AddPolicy mit apply = true (beim Laden eines Spielstands ist es false)
/// Speichern: GameplayStatistics.SaveSnapshot, beim Beginn des Kampfes und über "Speichern und beenden"
/// Laden:     GameplayManager.LoadGame
/// </summary>
internal static class Erfassung
{
    private const float Takt = 0.25f, NachLaden = 2f;

    private sealed class Vorher
    {
        public Dictionary<string, FeldStand> Felder;
        public Dictionary<string, string> Variablen;
        public string Id, Name, Ziel;
        public long Gold;
        public bool Unruhig;
    }

    private static Mitschreiber _schreiber;
    private static (int Seed, double Zeit)? _geladen;       // geladener Spielstand, noch keinem Verlauf zugeordnet
    private static IntPtr _daten;                           // GameplayData des Durchgangs, zu dem der offene Eintrag gehört
    private static float _naechsterTakt, _ruhigAb;
    private static readonly HashSet<string> _gemeldet = new();

    public static void Starten(Mitschreiber schreiber)
    {
        _schreiber = schreiber;
        var h = new Harmony(Plugin.Guid);
        Patch(h, typeof(KingdomArea), nameof(KingdomArea.PlaceCardFromHand), nameof(VorKarte), nameof(NachKarte));
        Patch(h, typeof(GameplayData), nameof(GameplayData.AddPolicy), nameof(VorErlass), nameof(NachErlass));
        Patch(h, typeof(GameplayStatistics), nameof(GameplayStatistics.SaveSnapshot), nameof(VorSpeichern), null, typeof(GameSnapshot), typeof(string));
        Patch(h, typeof(GameplayManager), nameof(GameplayManager.LoadGame), nameof(VorLaden), null);
    }

    private static void Patch(Harmony h, Type t, string methode, string vor, string nach, params Type[] parameter)
    {
        try
        {
            var m = AccessTools.DeclaredMethod(t, methode, parameter.Length > 0 ? parameter : null) ?? throw new MissingMethodException(methode);
            h.Patch(m, prefix: new HarmonyMethod(typeof(Erfassung), vor), postfix: nach == null ? null : new HarmonyMethod(typeof(Erfassung), nach));
        }
        catch (Exception e) { Plugin.Logger.LogWarning($"{t.Name}.{methode} cannot be tracked (different game version?): {e.Message}"); }
    }

    private static void Melden(string wo, Exception e)
    {
        if (_gemeldet.Add(wo)) Plugin.Logger.LogWarning($"{wo}: {e}");
    }

    // ---------- Karten ----------

    private static void VorKarte(KingdomArea __instance, out Vorher __state)
    {
        __state = null;
        try
        {
            if (!Erfassbar() || __instance.MultiplayerEnemyArea) return;
            var karte = GameplayUI.HoverCardView?.SelectedCard;
            if (karte == null) return;
            string id = Kartennamen.Id(karte);
            __state = Merken(id, Kartennamen.Karte(karte, id));
            __state.Ziel = Spielfeld.Ort(__instance);
        }
        catch (Exception e) { __state = null; Melden("Card", e); }
    }

    private static void NachKarte(bool __result, Vorher __state)
    {
        if (!__result || __state == null) return;
        try { Eintragen(Zeile.Karte, __state); }
        catch (Exception e) { Melden("Card", e); }
    }

    // ---------- Erlasse ----------

    private static void VorErlass(Policy policy, bool apply, out Vorher __state)
    {
        __state = null;
        try
        {
            if (!apply || policy == null || !Erfassbar()) return;
            __state = Merken(policy.ItemNameString, Kartennamen.Erlass(policy));
            __state.Variablen = Spielfeld.Variablen();
        }
        catch (Exception e) { __state = null; Melden("Decree", e); }
    }

    private static void NachErlass(Vorher __state)
    {
        if (__state == null) return;
        try { Eintragen(Zeile.Erlass, __state); }
        catch (Exception e) { Melden("Decree", e); }
    }

    private static Vorher Merken(string id, string name) => new()
    {
        Id = id,
        Name = name,
        Felder = Spielfeld.Lesen(),
        Gold = Wave.Data.Currency,
        Unruhig = !Ruhig(Wave.Data),
    };

    private static void Eintragen(string typ, Vorher v)
    {
        var d = Wave.Data;
        Durchgang(d);
        var z = new Zeile
        {
            Typ = typ, Id = v.Id, Name = v.Name, Ziel = v.Ziel, Jahr = d.Wave, Zeit = Spielzeit(d),
            Gold = v.Gold == d.Currency ? null : new[] { v.Gold, d.Currency },
            Global = v.Variablen == null ? null : Spielfeld.Unterschiede(v.Variablen, Spielfeld.Variablen()),
        };
        _daten = d.Pointer;
        _schreiber.Aktion(z, v.Felder, Spielfeld.Lesen(), v.Unruhig, Time.realtimeSinceStartupAsDouble);
    }

    // ---------- Speichern und Laden ----------

    private static void VorSpeichern(GameSnapshot snapshot, string customPath)
    {
        try
        {
            var w = snapshot?.WaveData;
            if (w == null || !string.IsNullOrWhiteSpace(customPath) || !Erfassbar()) return;
            var d = Wave.Data;
            Durchgang(d);
            _schreiber.Gespeichert(d.CombatOn ? null : Spielfeld.Lesen(), d.Running, d.Wave, w.UnscaledTimeInGame);
        }
        catch (Exception e) { Melden("Saving", e); }
    }

    private static void VorLaden(GameSnapshot snapshot)
    {
        try
        {
            _schreiber.Vergessen();
            var w = snapshot?.WaveData;
            _geladen = w == null ? null : (w.Seed, w.UnscaledTimeInGame);
            _ruhigAb = Time.realtimeSinceStartup + NachLaden;
        }
        catch (Exception e) { Melden("Loading", e); }
    }

    /// <summary>Datei zum laufenden Durchgang öffnen. Erst hier, weil der König beim Laden noch nicht feststeht.</summary>
    private static void Durchgang(GameplayData d)
    {
        string koenig = (GameplayManager.gameplay?.PlayerKing ?? CardOwnership.No_King).ToString();
        double zeit = Spielzeit(d);
        if (_geladen is { } g)
        {
            _geladen = null;
            if (g.Seed == d.Seed)
            {
                _schreiber.Laden(d.Seed, koenig, g.Zeit, d.Wave);
                Plugin.Logger.LogInfo("History: " + _schreiber.Datei);
            }
        }
        _schreiber.Pruefen(d.Seed, koenig, zeit, d.Wave);
    }

    // ---------- Laufend ----------

    /// <summary>Jeden Frame aus Update.</summary>
    public static void Update()
    {
        float jetzt = Time.realtimeSinceStartup;
        if (jetzt < _naechsterTakt) return;
        _naechsterTakt = jetzt + Takt;
        if (!_schreiber.Offen && !_schreiber.OhneAusgangsstand) return;
        try
        {
            if (!Erfassbar()) { _ruhigAb = jetzt + NachLaden; return; }
            var d = Wave.Data;
            if (_schreiber.Offen && d.Pointer != _daten) _schreiber.Abbrechen(); // ohne Speichern neu begonnen
            else if (_schreiber.Offen) _schreiber.Takt(d.Running ? null : Spielfeld.Lesen(), Ruhig(d), Time.realtimeSinceStartupAsDouble);
            else if (d.Running || !Ruhig(d)) _ruhigAb = jetzt + NachLaden;
            else if (jetzt >= _ruhigAb)
            {
                Durchgang(d);
                _schreiber.Ausgangsstand(Spielfeld.Lesen(), d.Wave);
            }
        }
        catch (Exception e) { Melden("Reading values", e); }
    }

    /// <summary>Läuft ein eigener Durchgang, der fertig geladen ist?</summary>
    private static bool Erfassbar()
    {
        var d = Wave.Data;
        return d != null && !GameplayManager.LoadingGame && !d.IsMultiplayer && GameplayUI.Instance != null && KingdomAreaManager.areas != null;
    }

    private static bool Ruhig(GameplayData d) => d.AreasSpawningAllies <= 0 && !KingdomAreaManager.LevelingUpTerrains;

    private static double Spielzeit(GameplayData d) => Time.unscaledTime - d.UnscaledStartTime;
}
