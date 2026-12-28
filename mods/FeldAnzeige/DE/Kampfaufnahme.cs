using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using Core;
using Core.Entities;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>Was eine Seite in einem Augenblick des Kampfs tut.</summary>
internal sealed class Lage
{
    public int Lebend, OhneZiel, InReichweite, Angreifend, Vereist, Festgefroren, Vergiftet;
    public double Leben, Stahlmantel, Abstand;
    public readonly Dictionary<IntPtr, int> Arten = new();

    /// <summary>Durchschnittlicher Abstand zum Ziel.</summary>
    public double AbstandJeEinheit => Lebend > OhneZiel ? Abstand / (Lebend - OhneZiel) : 0;
}

internal static unsafe partial class Kampfzaehler
{
    private const double Festgefroren = 0.1; // Lauftempo, mit dem eine Einheit nicht mehr vorankommt (das Spiel lässt 0,001 übrig)

    private static bool _lageBereit;
    private static int _frost, _gift, _letzterAngriff;

    /// <summary>Zählt eine Truppenliste für die Aufnahme. seit = Spielzeit der vorigen Zählung, danach gilt ein Angriff als neu.</summary>
    public static Lage Aufnehmen(Il2CppSystem.Collections.Generic.List<Troop> liste, float seit, bool istGegner, IntPtr ohne = default)
    {
        var lage = new Lage();
        if (liste == null) return lage;
        Vorbereiten();
        if (!_lageBereit)
        {
            IntPtr daten = Il2CppClassPointerStore<EntityData>.NativeClassPtr;
            _frost = Abstand(daten, "<receivedFreeze>k__BackingField");
            _gift = Abstand(daten, "<receivedVenom>k__BackingField");
            _letzterAngriff = Abstand(Il2CppClassPointerStore<Troop>.NativeClassPtr, "m_LastAttackTime");
            _lageBereit = true;
        }
        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || (IntPtr)e == ohne || Entfernt(e)) continue;
            double leben = *(double*)(e + _leben);
            byte* werte = *(byte**)(e + _werte);
            if (!(leben > 0) || werte == null) continue;
            lage.Lebend++;
            lage.Leben += leben;
            lage.Stahlmantel += *(long*)(werte + _stahlmantel);
            if (*(float*)(e + _letzterAngriff) > seit) lage.Angreifend++;
            if (*(long*)(werte + _gift) > 0) lage.Vergiftet++;
            if (*(long*)(werte + _frost) > 0)
            {
                lage.Vereist++;
                if (*(double*)(werte + _tempo) < Festgefroren) lage.Festgefroren++;
            }
            IntPtr art = *(IntPtr*)(e + _vorlage);
            lage.Arten[art] = lage.Arten.GetValueOrDefault(art) + 1;
            byte* ziel = *(byte**)(e + _ziel);
            if (ziel == null || Entfernt(ziel)) { lage.OhneZiel++; continue; }
            float dx = *(float*)(e + _ort) - *(float*)(ziel + _ort), dy = *(float*)(e + _ort + 4) - *(float*)(ziel + _ort + 4);
            double abstand = Math.Sqrt(dx * dx + dy * dy);
            lage.Abstand += abstand;
            if (abstand <= Reichweite(e, istGegner)) lage.InReichweite++;
        }
        return lage;
    }
}

/// <summary>
/// Hält für jede Sekunde Spielzeit eines Kampfs fest, was beide Armeen tun, und schreibt es nach dem Kampf in
/// BepInEx\Kampfverlauf.csv. Daran lässt sich ablesen, weshalb ein Kampf anders ausgeht als geschätzt.
/// Gehört zum Kampfprotokoll und wird mit ihm abgeschaltet.
/// </summary>
internal static class Kampfaufnahme
{
    private const float Takt = 1f;           // Sekunden Spielzeit zwischen zwei Zeilen
    private const float Pause = 0.1f;        // mindestens so viel echte Zeit, falls das Spiel sehr schnell läuft
    private const int Hoechstens = 600;      // Zeilen je Kampf
    private const long Dateigrenze = 4 << 20; // danach beginnt eine neue Datei, die vorige bleibt erhalten

    private const string SeitenKopf = "{0} Einheiten;{0} Leben gesamt;{0} Stahlmantel;{0} ohne Ziel;{0} in Reichweite;{0} seit letzter Zeile angegriffen;{0} mit Frost;{0} festgefroren;{0} vergiftet;{0} Abstand zum Ziel;{0} Arten";
    private static readonly string Kopf = "Zeit;Version;Jahr;Sekunde;Tempo;Bilder;" + string.Format(SeitenKopf, "Eigene") + ";" + string.Format(SeitenKopf, "Gegner");
    private static readonly CultureInfo Zahlen = CultureInfo.GetCultureInfo("de-DE");

    private static readonly List<string> _zeilen = new();
    private static readonly Dictionary<IntPtr, string> _namen = new();
    private static float _beginn, _zuletzt, _echtZuletzt;
    private static int _bild;
    private static bool _aus; // nach einem Fehler bis zum nächsten Kampf

    private static string Datei => Path.Combine(Paths.BepInExRootPath, "Kampfverlauf.csv");

    public static void Beginnen()
    {
        _zeilen.Clear();
        _namen.Clear();
        _aus = false;
        _beginn = Time.time;
        _zuletzt = _beginn - Takt;
        _echtZuletzt = Time.unscaledTime - 1f;
        _bild = Time.frameCount;
        Tick();
    }

    /// <summary>Jedes Bild im laufenden Kampf.</summary>
    public static void Tick()
    {
        if (_aus || _zeilen.Count >= Hoechstens || Time.time < _zuletzt + Takt || Time.unscaledTime < _echtZuletzt + Pause) return;
        try
        {
            IntPtr mauer = Walls.Instance?.Pointer ?? IntPtr.Zero;
            var zeile = new StringBuilder();
            zeile.Append((Time.time - _beginn).ToString("0.#", Zahlen)).Append(';').Append(Time.timeScale.ToString("0.##", Zahlen)).Append(';').Append(Time.frameCount - _bild);
            Seite(zeile, Kampfzaehler.Aufnehmen(Wave.Allies, _zuletzt, false, mauer));
            Seite(zeile, Kampfzaehler.Aufnehmen(Wave.Enemies, _zuletzt, true));
            _zeilen.Add(zeile.ToString());
            _zuletzt = Time.time;
            _echtZuletzt = Time.unscaledTime;
            _bild = Time.frameCount;
        }
        catch (Exception e)
        {
            _aus = true;
            Plugin.Logger.LogWarning("Kampfverlauf: " + e.Message);
        }
    }

    private static void Seite(StringBuilder zeile, Lage l)
    {
        foreach (double wert in new[] { l.Lebend, l.Leben, l.Stahlmantel, l.OhneZiel, l.InReichweite, l.Angreifend, l.Vereist, l.Festgefroren, l.Vergiftet, l.AbstandJeEinheit })
            zeile.Append(';').Append(wert.ToString(Math.Abs(wert) >= 1e15 ? "0.###E+0" : "0.#", Zahlen));
        zeile.Append(';').Append(string.Join(", ", l.Arten.OrderByDescending(a => a.Value).Select(a => Name(a.Key) + " " + a.Value)).Replace(';', ','));
    }

    private static string Name(IntPtr art)
    {
        if (_namen.TryGetValue(art, out string name)) return name;
        name = art == IntPtr.Zero ? "?" : new EntitySo(art).name;
        return _namen[art] = name.Replace("(Clone)", "").Trim();
    }

    /// <summary>Nach dem Kampf. zeit und jahr wie in der Zeile des Kampfprotokolls.</summary>
    public static void Schreiben(string zeit, int jahr)
    {
        if (_zeilen.Count == 0) return;
        if (File.Exists(Datei) && (new FileInfo(Datei).Length > Dateigrenze || File.ReadLines(Datei).FirstOrDefault("") != Kopf))
            File.Move(Datei, Path.Combine(Paths.BepInExRootPath, "Kampfverlauf_bisher.csv"), true);
        bool neu = !File.Exists(Datei);
        using var datei = new StreamWriter(Datei, true, new UTF8Encoding(neu)); // mit Kennung am Anfang, damit Excel die Umlaute erkennt
        if (neu) datei.WriteLine(Kopf);
        foreach (string zeile in _zeilen) datei.WriteLine(zeit + ";" + Plugin.Version + ";" + jahr + ";" + zeile);
        _zeilen.Clear();
    }
}
