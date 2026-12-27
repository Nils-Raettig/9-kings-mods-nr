using BepInEx.Configuration;
using UnityEngine;

namespace NineKingsSpeedMod;

/// <summary>
/// Gemeinsame Schriftgrößen-Regel der 9-Kings-Mods (gleiche Datei in jeder Mod).
/// Schriftgröße = Grundgröße bei 1080p × Auflösungsfaktor × eigene Stufe (Schalter A− / A+).
/// Der Auflösungsfaktor folgt der Bildschirmhöhe (1440p = 1,33, 2160p = 2). Unter 1080p schrumpft die
/// Schrift nur mit der Wurzel mit (720p = 0,82 statt 0,67), damit sie auf kleinen Bildschirmen lesbar bleibt.
/// Keine Schrift wird kleiner als 14 px bei 1080p gezeichnet.
/// </summary>
internal static class Schrift
{
    public const float Kleinste = 0.6f, Groesste = 2.5f, Schrittweite = 0.1f;
    public const float MinGrund = 14f;           // kleinste Grundgröße (px bei 1080p)
    public static ConfigEntry<float> Stufe;

    public static void Binden(ConfigFile cfg, string abschnitt)
    {
        Stufe = cfg.Bind(abschnitt, "Schriftgroesse", 1f, new ConfigDescription(
            "Eigene Schriftgröße dieser Mod (1 = Standard, 1.2 = 20 % größer). Grundlage ist immer die aktuelle Bildschirmauflösung. " +
            "Lässt sich im Spiel mit den Schaltern A− und A+ ändern.",
            new AcceptableValueRange<float>(Kleinste, Groesste)));
    }

    /// <summary>Faktor allein aus der Bildschirmauflösung (Bezug 1080p).</summary>
    public static float Aufloesung
    {
        get
        {
            float f = Mathf.Max(1, Screen.height) / 1080f;
            if (f < 1f) f = Mathf.Sqrt(f);
            return Mathf.Clamp(f, 0.7f, 3f);
        }
    }

    /// <summary>Eigene Stufe des Spielers (1 = Standard).</summary>
    public static float Nutzer => Stufe == null ? 1f : Mathf.Clamp(Stufe.Value, Kleinste, Groesste);

    /// <summary>Gesamtfaktor für Schrift: Auflösung × eigene Stufe.</summary>
    public static float Faktor => Aufloesung * Nutzer;

    /// <summary>Schriftgröße in Bildschirmpixeln für eine Grundgröße bei 1080p.</summary>
    public static int Px(float grund1080) => Mathf.Max(10, Mathf.RoundToInt(Mathf.Max(grund1080, MinGrund) * Faktor));

    /// <summary>Wie Px, aber für eine Oberfläche, die schon mit 'skala' gezeichnet wird (GUI.matrix).</summary>
    public static int PxIn(float grund1080, float skala) => Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(grund1080, MinGrund) * Nutzer * Mathf.Max(skala, 0.01f)));

    /// <summary>Eine Stufe kleiner (-1) oder größer (+1). Gibt true zurück, wenn sich etwas geändert hat.</summary>
    public static bool Aendern(int richtung)
    {
        if (Stufe == null) return false;
        float alt = Stufe.Value;
        float neu = Mathf.Clamp(Mathf.Round((alt + richtung * Schrittweite) * 10f) / 10f, Kleinste, Groesste);
        if (Mathf.Abs(neu - alt) < 0.001f) return false;
        Stufe.Value = neu;
        return true;
    }

    public static string Prozent => Mathf.RoundToInt(Nutzer * 100f) + (Spielsprache.Deutsch ? " %" : "%");
}
