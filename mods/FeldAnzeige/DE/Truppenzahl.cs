using System;
using GameplayInterface;
using HarmonyLib;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Genaue Truppenzahl im gegnerischen Balken der Kampfanzeige ("lebend | gesamt"). Das Spiel schreibt dort "+999",
/// sobald die Zahl genau der Obergrenze WaveOptionsSo.MaxUnits entspricht. Mehr Gegner stellt es nicht auf, die
/// Zähler Wave.EnemiesAlive und Wave.TotalEnemies stimmen also auch dann. Geschrieben werden sie wie der Schaden
/// (1.234 bzw. 40,1 Mio). Am Kampf selbst ändert die Mod nichts.
/// </summary>
internal static class Truppenzahl
{
    private static bool _fehlerGemeldet;

    public static void Patchen(string harmonyId)
    {
        try
        {
            var m = AccessTools.Method(typeof(GameplayUI_BattleBar), "UpdateBars_Internal") ?? throw new MissingMethodException("GameplayUI_BattleBar.UpdateBars_Internal");
            new Harmony(harmonyId + ".truppenzahl").Patch(m, postfix: new HarmonyMethod(typeof(Truppenzahl), nameof(NachBalken)));
            Plugin.Logger.LogInfo("Truppenzahl: gegnerische Truppen werden mit genauer Zahl angezeigt.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Truppenzahl: Anzeige der gegnerischen Truppen nicht anpassbar (andere Spielversion?): " + e.Message);
        }
    }

    // Läuft nur, wenn das Spiel die Balken neu beschriftet (Einheit gefallen oder dazugekommen).
    private static void NachBalken(GameplayUI_BattleBar __instance)
    {
        try
        {
            string text = PercentMode.FormatNumber(Core.Wave.EnemiesAlive) + " | " + PercentMode.FormatNumber(Core.Wave.TotalEnemies);
            var hinten = __instance.m_EnemySliderBGTxt;
            if (hinten != null) hinten.text = text;
            var vorne = __instance.m_EnemySliderFGTxt;
            if (vorne != null) vorne.text = text;
            Truppenwerte.Balken(__instance);
        }
        catch (Exception e)
        {
            if (_fehlerGemeldet) return;
            _fehlerGemeldet = true;
            Plugin.Logger.LogWarning("Truppenzahl: " + e.Message);
        }
    }
}
