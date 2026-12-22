using System;
using Gameplay;
using Il2CppInterop.Runtime;
using UnityEngine;
using UserInterface;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Schaltet die rote Färbung des Endlosmodus um. Das ist dieselbe Einstellung wie "Endlos-Rot deaktivieren" in den
/// Optionen des Spiels (GameplaySettings.DisableEndlessRed). Das Spiel wendet sie sofort an und speichert sie selbst.
/// </summary>
internal static class Roteffekt
{
    private static bool _fehlerGemeldet;

    /// <summary>true = das Spiel darf das Bild rot färben, false = abgeschaltet, null = nicht lesbar.</summary>
    public static bool? An
    {
        get
        {
            try
            {
                var s = GameplayManager.settings;
                return s == null ? null : !s.DisableEndlessRed;
            }
            catch (Exception e) { Melden(e); return null; }
        }
    }

    public static void Umschalten()
    {
        if (An is not bool an) return;
        bool aus = an; // bisher an -> jetzt abschalten
        try
        {
            GameplayManager.DisableEndlessRed(aus);
            Plugin.Logger.LogInfo("Roteffekt: " + (aus ? "aus" : "an"));
        }
        catch (Exception e) { Melden(e); return; }

        // Das Optionsmenü liest die Einstellung nur einmal beim Laden. Den Haken dort deshalb mitziehen.
        try
        {
            foreach (var o in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<OptionsUI>(), FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var haken = o?.TryCast<OptionsUI>()?.DisableEndlessRedToggle;
                if (haken != null && haken.isOn != aus) haken.isOn = aus;
            }
        }
        catch (Exception e) { Melden(e); }
    }

    private static void Melden(Exception e)
    {
        if (_fehlerGemeldet) return;
        _fehlerGemeldet = true;
        Plugin.Logger.LogWarning("Roteffekt nicht vollständig umschaltbar (andere Spielversion?): " + e.Message);
    }
}
