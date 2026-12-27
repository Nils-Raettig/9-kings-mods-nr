using System;
using GameplayInterface;
using HarmonyLib;
using TMPro;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Wirkliche Truppenzahl in beiden Balken der Kampfanzeige ("lebend | gesamt"), geschrieben wie der Schaden
/// (1.234 bzw. 40,1 Mio). Am Kampf selbst ändert die Mod nichts.
/// Gegner: Das Spiel schreibt "+999", sobald die Zahl genau der Obergrenze WaveOptionsSo.MaxUnits entspricht. Die
/// Zähler Wave.EnemiesAlive und Wave.TotalEnemies stimmen auch dann.
/// Eigene: Von jedem Feld ziehen höchstens WaveOptionsSo.KingdomAreaPhysicalTroopCap (4.999) Einheiten in den Kampf. Das
/// Spiel rechnet die übrigen (m_ExtraAlliedTroops) in den Balken hinein und schätzt, wie viele davon noch leben. Hier
/// stehen nur die Einheiten, die es im Kampf wirklich gibt, einschließlich der dort herbeigerufenen.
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
            Plugin.Logger.LogInfo("Truppenzahl: beide Kampfbalken zeigen die genaue Zahl.");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Truppenzahl: Anzeige der Truppen im Kampf nicht anpassbar (andere Spielversion?): " + e.Message);
        }
    }

    /// <summary>
    /// Beide Balken beschriften. Auch regelmäßig aufgerufen (siehe Truppenwerte), weil das Spiel seine Balken nicht bei
    /// jeder herbeigerufenen Einheit auffrischt und manche davon nur bei den lebenden mitzählt, nicht bei der Gesamtzahl.
    /// </summary>
    public static void Schreiben(GameplayUI_BattleBar balken)
    {
        long gegner = Core.Wave.EnemiesAlive;
        string text = PercentMode.FormatNumber(gegner) + " | " + PercentMode.FormatNumber(Math.Max(gegner, Core.Wave.TotalEnemies));
        Beschriften(balken.m_EnemySliderBGTxt, balken.m_EnemySliderFGTxt, text);

        // Manche herbeigerufenen Einheiten führt das Spiel in einem eigenen Zähler (DisplayOnly).
        long eigene = Core.Wave.AlliesAlive + balken.m_DisplayOnlyAlliedTroopsAlive;
        text = PercentMode.FormatNumber(eigene) + " | " + PercentMode.FormatNumber(Math.Max(eigene, Core.Wave.TotalAllies + balken.m_TotalDisplayOnlyAlliedTroops));
        string vergleich = Plugin.Settings.BattleInfo.Value ? Anteil.Von(eigene, gegner).Text : "";
        if (vergleich.Length > 0) text += " (" + vergleich + ")";
        Beschriften(balken.m_AllySliderBGTxt, balken.m_AllySliderFGTxt, text);
    }

    private static void Beschriften(TMP_Text hinten, TMP_Text vorne, string text)
    {
        if (hinten != null && hinten.text != text) hinten.text = text;
        if (vorne != null && vorne.text != text) vorne.text = text;
    }

    // Läuft, wenn das Spiel die Balken neu beschriftet (Einheit gefallen oder dazugekommen).
    private static void NachBalken(GameplayUI_BattleBar __instance)
    {
        try
        {
            Schreiben(__instance);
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
