using System;
using UnityEngine;

namespace NineKingsKartenverlauf;

/// <summary>
/// Sprache der angezeigten Texte (gleiche Datei in jeder Mod mit sichtbaren Texten, DE und EN).
/// Die Mods folgen der Spielsprache, egal welche Fassung installiert ist: Deutsch bekommt den deutschen Text,
/// jede andere Sprache den englischen. Konfigurationsdatei und Log bleiben in der Sprache der Fassung.
/// </summary>
internal static class Spielsprache
{
    /// <summary>Sprache dieser Fassung. Gilt nur, solange das Spiel noch keine Sprache gewählt hat.</summary>
    private const bool FassungDeutsch = true;

    private static bool _deutsch = FassungDeutsch;
    private static string _sprache;
    private static float _naechste = -1f;

    /// <summary>true = deutsche Texte anzeigen. Wird höchstens zweimal pro Sekunde neu ermittelt.</summary>
    public static bool Deutsch { get { Pruefen(); return _deutsch; } }

    /// <summary>true, wenn sich die Spielsprache seit dem letzten Aufruf mit demselben Merker geändert hat.</summary>
    public static bool Gewechselt(ref string merker)
    {
        Pruefen();
        if (merker == _sprache) return false;
        merker = _sprache;
        return true;
    }

    private static void Pruefen()
    {
        float now = Time.realtimeSinceStartup;
        if (now < _naechste) return;
        _naechste = now + 0.5f;
        // mCurrentLanguage ist die Sprache, in der das Spiel gerade seine Texte zeigt; das Optionsmenü setzt sie beim Umstellen sofort.
        // Das Feld wird direkt gelesen, weil CurrentLanguage die Spracheinrichtung des Spiels vorzeitig auslösen könnte.
        // LocalizationManager.settings wird nur beim Laden des Spielstands belegt und dient deshalb nur als Ersatz.
        string s = null;
        try { s = I2.Loc.LocalizationManager.mCurrentLanguage; } catch { }
        if (string.IsNullOrEmpty(s)) { try { s = I2.Loc.LocalizationManager.settings?.Language; } catch { } }
        if (string.IsNullOrEmpty(s)) return;
        _sprache = s;
        _deutsch = s.StartsWith("German", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Deutsch", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Text aus der Konfiguration, falls dort etwas Eigenes steht, sonst der Text zur Spielsprache.</summary>
    public static string Beschriftung(string eigener, string deutsch, string englisch)
    {
        string t = eigener?.Trim();
        if (!string.IsNullOrEmpty(t) && t != deutsch && t != englisch) return eigener;
        return Deutsch ? deutsch : englisch;
    }
}
