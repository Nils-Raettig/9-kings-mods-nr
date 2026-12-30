using System;
using System.Reflection;
using Core;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Merkt sich, dass der Spieler den Durchgang gerade verlässt. Das Spiel blendet dann den Bildschirm aus, die Anzeigen
/// der Mod liegen aber über dieser Blende und müssen selbst verschwinden. Erfasst werden das Laden einer anderen
/// Szene (Speichern und beenden, Hauptmenü, Königsauswahl), „Durchgang beenden“ und der schnelle Neustart.
/// </summary>
internal static class Verlassen
{
    private const float NeuerDurchgang = 5f; // Sekunden, die ein neuer Durchgang höchstens eingeblendet wird
    private const float Abgebrochen = 15f;   // Sekunden ohne Blende im selben Durchgang: Er läuft doch weiter

    private static int _durchgang;           // Oberfläche des Durchgangs, der verlassen wird (0 = keiner)
    private static bool _neu;                // der nächste Durchgang ist schon geladen
    private static float _frist;

    /// <summary>true = alle Anzeigen ausblenden.</summary>
    public static bool Laeuft { get; private set; }

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".verlassen");
        Anmelden(h, "Szene laden", () => AccessTools.Method(typeof(Scene), nameof(Scene.Load)));
        Anmelden(h, "Durchgang beenden", () => AccessTools.Method(typeof(GameplayUI_PauseMenu), nameof(GameplayUI_PauseMenu.OnReallyQuitBtn)));
        Anmelden(h, "Schneller Neustart", () => AccessTools.Method(typeof(GameplayUI_PauseMenu_QuickRestart_AreYouSure), nameof(GameplayUI_PauseMenu_QuickRestart_AreYouSure.YesBtn_Click)));
    }

    // Einzeln anmelden: Fehlt eine Stelle in einer anderen Spielversion, wirken die übrigen weiter.
    private static void Anmelden(Harmony h, string was, Func<MethodInfo> suchen)
    {
        try
        {
            h.Patch(suchen() ?? throw new MissingMethodException(was), prefix: new HarmonyMethod(typeof(Verlassen), nameof(Beginn)));
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Verlassen nicht erkennbar ({was}): " + e.Message);
        }
    }

    private static void Beginn()
    {
        try
        {
            _durchgang = Durchgang();
            _neu = false;
            _frist = Time.realtimeSinceStartup + Abgebrochen;
            Laeuft = true;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Verlassen: " + e.Message);
        }
    }

    /// <summary>Einmal pro Bild: Sobald ein neuer Durchgang eingeblendet ist, dürfen die Anzeigen wieder erscheinen.</summary>
    public static void Tick()
    {
        if (!Laeuft) return;
        int jetzt = Durchgang();
        if (jetzt == 0) { _durchgang = 0; return; } // Menü oder Ladebildschirm
        if (jetzt != _durchgang)
        {
            _durchgang = jetzt;
            _frist = Time.realtimeSinceStartup + NeuerDurchgang;
            _neu = true;
        }
        bool blende = Transition.IsChannelOccupied;
        if (_neu ? blende && Time.realtimeSinceStartup < _frist : blende || Time.realtimeSinceStartup < _frist) return;
        Laeuft = _neu = false;
    }

    private static int Durchgang()
    {
        var ui = GameplayUI.Instance;
        return ui == null ? 0 : ui.GetInstanceID();
    }
}
