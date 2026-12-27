using System;
using System.Collections.Generic;
using Core.Kingdoms;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wo die eigenen Felder gerade auf dem Bildschirm liegen. Das Spiel richtet seine Größe nach der Bildschirmhöhe, neben
/// dem Spielfeld bleibt also je nach Seitenverhältnis verschieden viel Platz. Anzeigen am Rand werden kleiner
/// gezeichnet, wenn sie sonst Felder verdecken würden, aber nie kleiner als lesbar.
/// </summary>
internal static class Spielfeld
{
    private const float Pause = 0.5f;       // Sekunden zwischen zwei Messungen
    private const float KleinsteSchrift = 12f; // Pixel
    private const float Spitze = 0.9f;      // die äußerste Spitze eines Felds darf verdeckt sein

    /// <summary>Größen, die der Reihe nach versucht werden.</summary>
    public static readonly float[] Groessen = { 1f, 0.92f, 0.84f, 0.76f };

    private static List<Rect> _felder = new();    // je Feld das Rechteck um seine Raute (GUI-Koordinaten)
    private static List<Rect> _gemessen = new();  // letzte Messung, gilt erst, wenn sich die Kamera nicht mehr bewegt
    private static float _naechste;
    private static Vector2 _bildschirm;
    private static bool _fehlerGemeldet;

    /// <summary>true = bei dieser Größe bleibt eine Schrift, die sonst so viele Pixel hat, lesbar.</summary>
    public static bool Lesbar(float groesse, float schrift) => groesse >= 1f || schrift * groesse >= KleinsteSchrift;

    /// <summary>true = die Fläche verdeckt kein eigenes Feld.</summary>
    public static bool Frei(Rect r)
    {
        Messen();
        foreach (var f in _felder)
        {
            var m = f.center;
            float dx = Mathf.Max(0f, Mathf.Max(r.xMin - m.x, m.x - r.xMax)), dy = Mathf.Max(0f, Mathf.Max(r.yMin - m.y, m.y - r.yMax));
            if (dx / (f.width / 2f) + dy / (f.height / 2f) < Spitze) return false;
        }
        return true;
    }

    private static bool Gleich(List<Rect> a, List<Rect> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if ((a[i].center - b[i].center).sqrMagnitude > 4f || Mathf.Abs(a[i].width - b[i].width) > 2f) return false;
        return true;
    }

    private static void Messen()
    {
        var bildschirm = new Vector2(Screen.width, Screen.height);
        if (Time.realtimeSinceStartup < _naechste && bildschirm == _bildschirm) return;
        _naechste = Time.realtimeSinceStartup + Pause;
        if (bildschirm != _bildschirm) _felder = new();
        _bildschirm = bildschirm;
        var neu = new List<Rect>();
        try
        {
            var cam = Camera.main;
            var felder = KingdomAreaManager.areas;
            if (cam == null || felder == null) return;
            for (int i = 0; i < felder.Length; i++)
            {
                var feld = felder[i];
                if (feld == null || feld.MultiplayerEnemyArea || !feld.Unlocked) continue;
                var lage = new FieldBadge();
                BadgeLogic.FillWorldBounds(feld, lage);
                if (lage.HasBounds && BadgeLogic.ProjectBounds(cam, lage.WorldBounds, out var r) && r.width >= 12f && r.height >= 8f && r.width <= Screen.width) neu.Add(r);
            }
            if (_felder.Count == 0 || Gleich(neu, _gemessen)) _felder = neu;
            _gemessen = neu;
        }
        catch (Exception e)
        {
            _felder = new();
            _naechste = Time.realtimeSinceStartup + 10f;
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Lage der Felder nicht messbar, Anzeigen am Rand behalten ihre Größe: " + e.Message);
        }
    }
}
