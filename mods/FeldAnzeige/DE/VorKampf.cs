using System;
using System.Reflection;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Pause vor dem Kampf (Schalter "vor Beginn" im Speed-Mod): Alle Effekte sind angewendet, der Kampf wartet auf "weiter".
/// Den Zustand meldet der Speed-Mod über KampfPause.VorKampf. Ohne Speed-Mod oder mit einer älteren Fassung gibt es die Pause nicht.
/// </summary>
internal static class VorKampf
{
    private static Func<bool> _abfrage;
    private static bool _gesucht;

    public static bool Pause
    {
        get
        {
            if (!_gesucht) Suchen();
            return _abfrage != null && _abfrage();
        }
    }

    // Erst bei der ersten Abfrage im Spiel: Dann sind alle Mods geladen.
    private static void Suchen()
    {
        _gesucht = true;
        try
        {
            foreach (var mod in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (mod.GetName().Name != "NineKingsSpeedMod") continue;
                var eigenschaft = mod.GetType("NineKingsSpeedMod.KampfPause", false)?.GetProperty("VorKampf", BindingFlags.Public | BindingFlags.Static);
                if (eigenschaft == null) continue;
                _abfrage = (Func<bool>)eigenschaft.GetGetMethod().CreateDelegate(typeof(Func<bool>));
                Plugin.Logger.LogInfo("In der Pause vor dem Kampf bleiben die Anzeigen sichtbar.");
                return;
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Pause vor dem Kampf nicht erkennbar: " + e.Message); }
    }
}
