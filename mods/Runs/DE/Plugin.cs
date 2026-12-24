using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Core;
using Core.Animations;
using Gameplay;
using HarmonyLib;
using MainMenuUI;

namespace NineKingsRuns
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BasePlugin
    {
        public const string Guid = "nils.ninekings.runs";
        public const string Name = "9 Kings Parallele Runs";
        public const string Version = "1.0.1";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<int> Hoechstzahl, PapierkorbBehalten;

        private static Ablage _ablage;

        /// <summary>
        /// Erst beim ersten Zugriff angelegt: Die Mod Spielstand-Ordner kann den Ordner beim Start noch umstellen,
        /// und der Pfad des Spiels berücksichtigt das.
        /// </summary>
        internal static Ablage Ablage
        {
            get
            {
                string ordner = Path.GetDirectoryName(GameSnapshotFiles.DefaultSnapshotPath);
                if (_ablage == null || Path.GetDirectoryName(_ablage.AktivDatei) != ordner)
                {
                    _ablage = new Ablage(ordner, PapierkorbBehalten.Value, t => Logger.LogInfo(t));
                    Logger.LogInfo("Geparkte Runs liegen in " + _ablage.RunsOrdner);
                    try { _ablage.HalbeKopienEntfernen(); } catch (Exception e) { Logger.LogWarning(e.Message); }
                }
                return _ablage;
            }
        }

        public override void Load()
        {
            Logger = Log;
            Hoechstzahl = Config.Bind("Allgemein", "HoechstzahlRuns", 5, new ConfigDescription(
                "Wie viele Runs gleichzeitig laufen dürfen, der aktive mitgezählt.", new AcceptableValueRange<int>(1, 20)));
            PapierkorbBehalten = Config.Bind("Allgemein", "GeloeschteBehalten", 5, new ConfigDescription(
                "Wie viele gelöschte Runs im Unterordner 'Runs\\Papierkorb' des Spielstand-Ordners aufgehoben werden. 0 = keine.",
                new AcceptableValueRange<int>(0, 50)));
            Schrift.Binden(Config, "Anzeige");

            var h = new Harmony(Guid);
            try
            {
                // Ohne diese beiden Stellen ginge der laufende Run beim Start eines neuen verloren. Dann lieber gar kein Menü.
                Patch(h, typeof(Introduction), "Awake", vor: nameof(Eingriffe.VorNeuemRun), nach: nameof(Eingriffe.NachNeuemRun));
                Patch(h, typeof(GameplayStatistics), "DeleteSnapshot", vor: nameof(Eingriffe.VorLoeschen));
                Patch(h, typeof(GameplayStatistics), "ClearSnapshot", vor: nameof(Eingriffe.VorVerwerfen));
                Patch(h, typeof(MainMenuUI_Main), "InvalidSnapshotWarningConfirmBtn_Click",
                    vor: nameof(Eingriffe.VorWarnungBestaetigt), nach: nameof(Eingriffe.NachWarnungBestaetigt));
                Patch(h, typeof(MainMenuUI_Main), "HasSnapshotToContinue", nach: nameof(Eingriffe.NachHatSpielstand));
                Patch(h, typeof(MainMenuUI_Main.StartGamePanel), "SingleplayerBtn_Click",
                    vor: nameof(Eingriffe.VorEinzelspieler), nach: nameof(Eingriffe.NachEinzelspieler));
                Patch(h, typeof(MainMenuUI_Main.SingleplayerPanel), "NewRunButton_Click", vor: nameof(Eingriffe.VorNeuerRunKnopf));
                // Nicht SingleplayerPanel.OnEnable: Diese Methode hat der Compiler in MainMenuUI_Main.OnEnable eingebaut, sie wird nie aufgerufen.
                Patch(h, typeof(MainMenuUI_Main), "OnEnable", nach: nameof(Eingriffe.NachMenueOffen));
            }
            catch (Exception e)
            {
                h.UnpatchSelf();
                Log.LogError("Menü nicht erweiterbar (andere Spielversion?). Die Mod ist aus. " + e.Message);
                return;
            }
            AddComponent<Takt>();
            Log.LogInfo(Name + " " + Version + " geladen. Bis zu " + Hoechstzahl.Value + " Runs gleichzeitig.");
        }

        private static void Patch(Harmony h, Type typ, string methode, string vor = null, string nach = null)
        {
            MethodInfo ziel = AccessTools.Method(typ, methode, Type.EmptyTypes) ?? throw new MissingMethodException(typ.Name + "." + methode);
            h.Patch(ziel, Aus(vor), Aus(nach));
        }

        private static HarmonyMethod Aus(string name)
        {
            return name == null ? null : new HarmonyMethod(typeof(Eingriffe), name);
        }
    }

    /// <summary>Die Stellen, an denen die Mod in den Ablauf des Spiels eingreift.</summary>
    internal static class Eingriffe
    {
        private static bool _neuerRunBeginnt, _warnungBestaetigt, _panelTrotzdem;

        // ---- Ein neuer Run beginnt: Das Spiel löscht hier den alten Spielstand. Stattdessen wird er geparkt.

        internal static void VorNeuemRun()
        {
            try
            {
                Lauf aktiv = Plugin.Ablage.Aktiver();
                if (aktiv == null) return;
                // Herausforderungen und Quests lassen den Spielstand unberührt.
                GameplayStatistics stat = GameplayManager.gameplay;
                if (stat != null && stat.IsQuestRun) return;
                // Derselbe Run wird gerade geladen, dann gibt es nichts zu parken.
                if (GameplayManager.LoadingGame && Wave.Data != null && Wave.Data.Seed == aktiv.Seed) return;
                _neuerRunBeginnt = true;
                Plugin.Ablage.Parken();
            }
            catch (Exception e) { Plugin.Logger.LogError("Der bisherige Run konnte nicht geparkt werden: " + e); }
        }

        internal static void NachNeuemRun() { _neuerRunBeginnt = false; }

        /// <summary>false = Das Spiel löscht nicht. Nur falls das Parken eben nicht geklappt hat.</summary>
        internal static bool VorLoeschen()
        {
            return !_neuerRunBeginnt || NochmalParken();
        }

        // ---- "Spielstand passt nicht": Das Spiel verwirft den Run nach der Bestätigung. Er bleibt stattdessen in der Liste.

        internal static void VorWarnungBestaetigt() { _warnungBestaetigt = true; }
        internal static void NachWarnungBestaetigt() { _warnungBestaetigt = false; Fenster.KnopfAuffrischen(); }

        internal static bool VorVerwerfen()
        {
            return !_warnungBestaetigt || NochmalParken();
        }

        private static bool NochmalParken()
        {
            try { Plugin.Ablage.Parken(); return true; }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Der Run bleibt als aktiver Run liegen, Parken nicht möglich: " + e.Message);
                return false;
            }
        }

        // ---- Einzelspieler: Ohne aktiven Run springt das Spiel sofort zur Königswahl. Mit geparkten Runs kommt erst das Menü.

        internal static void VorEinzelspieler()
        {
            try { _panelTrotzdem = Plugin.Ablage.Geparkte().Count > 0; }
            catch (Exception e) { Plugin.Logger.LogWarning("Geparkte Runs nicht lesbar: " + e.Message); }
        }

        internal static void NachEinzelspieler(MainMenuUI_Main.StartGamePanel __instance)
        {
            _panelTrotzdem = false;
            Fenster.PanelOffen(__instance.controller);
        }

        internal static void NachHatSpielstand(ref bool __result)
        {
            // Nur die erste Abfrage entscheidet, ob das Menü erscheint. Die nächste gilt dem Knopf "Fortsetzen",
            // und der darf ohne aktiven Run nicht erscheinen.
            if (!_panelTrotzdem) return;
            _panelTrotzdem = false;
            __result = true;
        }

        internal static void NachMenueOffen(MainMenuUI_Main __instance) { Fenster.PanelOffen(__instance); }

        internal static bool VorNeuerRunKnopf()
        {
            try
            {
                if (Plugin.Ablage.Alle().Count < Plugin.Hoechstzahl.Value) return true;
                Fenster.Oeffnen(voll: true);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Anzahl der Runs nicht ermittelbar: " + e.Message);
                return true;
            }
        }
    }
}
