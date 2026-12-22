using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using Core;
using Core.Itens;
using Core.Kingdoms;
using Gameplay;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;

namespace NineKingsStatistik;

/// <summary>Liest die Werte des laufenden Durchgangs aus dem Spiel und gibt sie an Koenigswerte weiter.</summary>
internal static class KoenigswerteSammler
{
    public static Koenigswerte Werte { get; private set; }

    private const float Takt = 0.25f, SpeicherTakt = 3f, Beruhigung = 2f, LadenHoechstens = 20f;

    private static float _naechsterTakt, _naechstesSpeichern, _ruhigAb, _laedtSeit = -1f;
    private static IntPtr _daten;
    private static int _startwert;
    private static CardOwnership _koenig = (CardOwnership)(-1);
    private static bool _ausHand, _fehlerGemeldet;

    public static void Starten()
    {
        Werte = new Koenigswerte(Path.Combine(Paths.ConfigPath, "nils.ninekings.statistik.koenige.txt"), m => Plugin.Logger.LogWarning(m));
        try
        {
            // PlaceCardFromHand legt die Karte aufs Feld und nimmt sie danach mit Remove aus der Hand. Remove läuft nur
            // bei Erfolg; außerhalb davon (Grube, Laden) wird eine Karte zwar auch entfernt, aber nicht gespielt.
            var h = new Harmony(Plugin.Guid + ".karten");
            var legen = AccessTools.Method(typeof(KingdomArea), nameof(KingdomArea.PlaceCardFromHand));
            var entfernen = AccessTools.Method(typeof(GameplayUI_HandCards), nameof(GameplayUI_HandCards.Remove), new[] { typeof(CardSo) });
            h.Patch(entfernen, prefix: new HarmonyMethod(typeof(KoenigswerteSammler), nameof(VorEntfernen)));
            h.Patch(legen, prefix: new HarmonyMethod(typeof(KoenigswerteSammler), nameof(VorLegen)),
                postfix: new HarmonyMethod(typeof(KoenigswerteSammler), nameof(NachLegen)));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Gespielte Karten werden nicht mitgezählt: " + e.Message); }
    }

    public static void VorLegen() => _ausHand = true;
    public static void NachLegen() => _ausHand = false;

    public static void VorEntfernen(CardSo card)
    {
        if (!_ausHand) return;
        _ausHand = false; // je gelegter Karte genau einmal
        try
        {
            var koenig = GameplayManager.gameplay?.PlayerKing ?? (CardOwnership)0;
            if (card == null || !Kings.Zaehlt(koenig)) return;
            Werte.KarteGespielt(koenig.ToString(), card.name.Replace("(Clone)", ""));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Gespielte Karte: " + e.Message); }
    }

    /// <summary>Jeden Frame aus Update aufgerufen.</summary>
    public static void Update(bool imHauptmenue)
    {
        float jetzt = Time.realtimeSinceStartup;
        if (jetzt < _naechsterTakt) return;
        _naechsterTakt = jetzt + Takt;
        try
        {
            if (imHauptmenue) Unterbrechen(jetzt);
            else Lesen(jetzt);
        }
        catch (Exception e)
        {
            if (!_fehlerGemeldet) { _fehlerGemeldet = true; Plugin.Logger.LogWarning("Königswerte: " + e); }
        }
        if (Werte.Geaendert && (imHauptmenue || jetzt >= _naechstesSpeichern))
        {
            _naechstesSpeichern = jetzt + SpeicherTakt;
            Werte.Speichern();
        }
    }

    private static void Unterbrechen(float jetzt)
    {
        Werte.Unterbrechen();
        _ruhigAb = jetzt + Beruhigung;
    }

    private static void Lesen(float jetzt)
    {
        var d = Wave.Data;
        var gs = GameplayManager.gameplay;
        if (d == null || gs == null || !Kings.Zaehlt(gs.PlayerKing)) { Unterbrechen(jetzt); return; }

        // Beim Laden stehen kurz Anfangswerte da. Erst zählen, wenn der Durchgang fertig geladen und kurz ruhig ist.
        if (GameplayManager.LoadingGame)
        {
            if (_laedtSeit < 0f) _laedtSeit = jetzt;
            if (jetzt - _laedtSeit < LadenHoechstens) { Unterbrechen(jetzt); return; }
        }
        else _laedtSeit = -1f;

        if (d.Pointer != _daten || d.Seed != _startwert || gs.PlayerKing != _koenig)
        {
            _daten = d.Pointer; _startwert = d.Seed; _koenig = gs.PlayerKing;
            Unterbrechen(jetzt);
            return;
        }
        if (jetzt < _ruhigAb) return;

        var felder = new Dictionary<string, double>();
        var areas = KingdomAreaManager.areas;
        if (areas != null)
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                if (a == null || a.MultiplayerEnemyArea) continue;
                double s = a.TotalDamage;
                if (s > 0 && !double.IsInfinity(s)) felder[i.ToString()] = s;
            }
        Werte.Beobachten(_koenig.ToString(), _startwert, d.UnitsKilled, d.GoldCollected, felder);
    }
}
