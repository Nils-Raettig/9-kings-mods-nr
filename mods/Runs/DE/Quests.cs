using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Challenges;
using Core;
using Core.Entities;
using Gameplay;
using HarmonyLib;
using SaveSystemV2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsRuns
{
    /// <summary>
    /// Laufende Quests speichern und fortsetzen. Das Spiel übergeht das Speichern bei Quests, erstellt den vollständigen
    /// Spielstand aber trotzdem. Hier wird er abgefangen und in eine eigene Datei geschrieben. Zum Fortsetzen lädt ihn das
    /// Spiel auf demselben Weg, auf dem es auch den Anfang einer Quest lädt.
    /// </summary>
    internal static class Quests
    {
        private static GameplayData _daten; // das laufende Spiel, zu dem _datei gehört
        private static string _datei;

        internal static void Einrichten()
        {
            var h = new Harmony(Plugin.Guid + ".quests");
            try
            {
                // Zuletzt, damit der Spielstand-Schutz einen Stand mit Nullwerten vorher ablehnen kann.
                h.Patch(Plugin.Speichern(), Vor(nameof(VorSpeichern), Priority.Last));
                h.Patch(Methode(typeof(GameplayStatistics), "DeleteSnapshot"), Vor(nameof(VorLoeschen)));
                // Nach einem Sieg löscht das Spiel den Stand einer Quest nicht selbst, weil es ihn nie gespeichert hat.
                h.Patch(AccessTools.Method(typeof(Wave), "OnCompleteGame") ?? throw new MissingMethodException("Wave.OnCompleteGame"), Vor(nameof(VorSieg)));
                h.Patch(Methode(typeof(GameplayUI_PauseMenu_Quit), "RetryChallengBtn_Click"), Vor(nameof(VorNeustart)));
                h.Patch(Methode(typeof(GameplayUI_PauseMenu_Quit), "OnEnable"), postfix: Vor(nameof(NachPauseMenue)));
                h.Patch(Methode(typeof(ChallengeUI_ChallengeShowcase), "PlayBtn_Click"), Vor(nameof(VorSpielen)));
                h.Patch(Methode(typeof(ChallengeUI_DailyShowcase), "PlayButton_Click"), Vor(nameof(VorSpielen)));
                h.Patch(Methode(typeof(ChallengeUI_NavigationUI), "OnEnable"), postfix: Vor(nameof(NachKarteOffen)));
            }
            catch (Exception e)
            {
                h.UnpatchSelf();
                Plugin.Logger.LogError("Quests lassen sich nicht speichern (andere Spielversion?). Die übrigen Funktionen laufen weiter. " + e.Message);
            }
        }

        private static System.Reflection.MethodInfo Methode(Type typ, string name)
        {
            return AccessTools.Method(typ, name, Type.EmptyTypes) ?? throw new MissingMethodException(typ.Name + "." + name);
        }

        private static HarmonyMethod Vor(string name, int rang = Priority.Normal)
        {
            return new HarmonyMethod(typeof(Quests), name) { priority = rang };
        }

        private static bool Laufend(GameplayData daten)
        {
            return _datei != null && _daten != null && daten != null && _daten.Pointer == daten.Pointer;
        }

        // ------------------------------------------------------------------ Speichern

        private static void VorSpeichern(GameplayStatistics __instance, GameSnapshot snapshot, string customPath, bool __runOriginal)
        {
            string zwischen = null;
            try
            {
                if (!__runOriginal || !__instance.IsQuestRun || snapshot == null || !string.IsNullOrWhiteSpace(customPath)) return;
                GameplayData daten = Wave.Data;
                if (daten == null || !GameSnapshotFiles.IsQuestSnapshot(snapshot)) return;

                string ziel = Laufend(daten) ? _datei : Plugin.Ablage.NeueQuestDatei(snapshot.Kings.PlayerKing);
                zwischen = ziel + Ablage.Neu;
                SaveSystem.SaveCustom<GameSnapshot>(zwischen, snapshot);
                if (!Laufend(daten))
                {
                    string anfang = daten.InitialDailySnapshotJson;
                    if (!string.IsNullOrEmpty(anfang)) File.WriteAllText(Ablage.AnfangDatei(ziel), anfang, new UTF8Encoding(false));
                }
                Plugin.Ablage.QuestUebernehmen(zwischen, ziel);
                _daten = daten;
                _datei = ziel;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Quest nicht gespeichert: " + e);
                try { if (zwischen != null) File.Delete(zwischen); } catch (Exception) { }
            }
        }

        // ------------------------------------------------------------------ Ende: gewonnen, verloren, aufgegeben oder neu gestartet

        private static void VorLoeschen(GameplayStatistics __instance)
        {
            if (__instance.IsQuestRun) Beenden();
        }

        private static void VorNeustart() { Beenden(); }

        /// <summary>Geht es nach dem Sieg noch weiter, legt das nächste Speichern wieder einen Eintrag an.</summary>
        private static void VorSieg() { Beenden(); }

        private static void Beenden()
        {
            try
            {
                // Beim Beginn einer neuen Quest räumt das Spiel ebenfalls auf. Der Stand einer anderen Quest bleibt davon unberührt.
                if (!Laufend(Wave.Data)) return;
                Plugin.Ablage.QuestBeendet(_datei);
                _datei = null;
                _daten = null;
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Stand der beendeten Quest nicht entfernt: " + e.Message); }
        }

        // ------------------------------------------------------------------ Pausemenü: "Speichern und beenden" auch in Quests

        private static void NachPauseMenue(GameplayUI_PauseMenu_Quit __instance)
        {
            try
            {
                GameplayStatistics stat = GameplayManager.gameplay;
                GameplayData daten = Wave.Data;
                if (stat == null || daten == null || !stat.IsQuestRun || daten.IsMultiplayer) return;

                Button speichern = __instance.saveAndQuitBtn, neustart = __instance.retryChallengeBtn, zurueck = __instance.backToPauseBtn;
                // Dieselben Bedingungen wie im normalen Durchlauf: ab Jahr 2 und nicht mitten im Kampf.
                bool frei = daten.Wave > 1 && !daten.Running && !daten.WaitingToBegin && !Portal.PlayingAnimation;
                speichern.gameObject.SetActive(true);
                CanvasGroup g = speichern.GetComponent<CanvasGroup>();
                if (g != null)
                {
                    if (frei) g.alpha = 1f;
                    g.interactable = frei;
                    g.blocksRaycasts = frei;
                }
                // Ohne den Anfangsstand kann das Spiel eine tägliche Quest nicht neu beginnen.
                if (daten.IsDailyChallenge && string.IsNullOrEmpty(daten.InitialDailySnapshotJson)) neustart.gameObject.SetActive(false);
                else if (frei)
                {
                    // Reihenfolge für das Gamepad: Neustart, Speichern und beenden, Zurück.
                    Verbinden(neustart, speichern);
                    Verbinden(speichern, zurueck);
                }
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Pausemenü nicht erweitert: " + e.Message); }
        }

        private static void Verbinden(Button oben, Button unten)
        {
            Navigation n = oben.navigation;
            n.mode = Navigation.Mode.Explicit;
            n.selectOnDown = unten;
            oben.navigation = n;
            n = unten.navigation;
            n.mode = Navigation.Mode.Explicit;
            n.selectOnUp = oben;
            unten.navigation = n;
        }

        // ------------------------------------------------------------------ Questkarte

        private static bool VorSpielen()
        {
            try
            {
                if (Plugin.Ablage.Quests().Count < Plugin.Hoechstzahl.Value) return true;
                Fenster.Oeffnen(voll: true, quests: true);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Anzahl der Quests nicht ermittelbar: " + e.Message);
                return true;
            }
        }

        private static void NachKarteOffen(ChallengeUI_NavigationUI __instance) { Fenster.KarteOffen(__instance); }

        /// <summary>Lädt eine gespeicherte Quest. null = hat geklappt, sonst der Grund.</summary>
        internal static string Fortsetzen(Lauf lauf)
        {
            var stand = SaveSystem.LoadCustom<GameSnapshot>(lauf.Datei);
            string grund = "";
            if (stand == null || !GameSnapshotFiles.TryValidateSnapshotData(stand, out grund)) return grund ?? "";
            if (Hauptversion(lauf.Version) != Hauptversion(Application.version)) return lauf.Version + " / " + Application.version;

            ChallengeSO quest = null;
            if (!lauf.TaeglicheQuest && !Game.Challenges.TryGetChallengeByNameTerm(lauf.Quest, out quest)) return lauf.Quest;

            if (!Wave.LoadGame(stand, false, "Gameplay", false)) return "Wave.LoadGame";
            GameplayData daten = Wave.Data;
            _daten = daten;
            _datei = lauf.Datei;
            string anfang = Ablage.AnfangDatei(lauf.Datei);
            if (lauf.TaeglicheQuest && File.Exists(anfang)) daten.InitialDailySnapshotJson = File.ReadAllText(anfang, Encoding.UTF8);

            // Diese Angaben setzt das Spiel beim normalen Start einer Quest. Die Karte zeigt danach die richtige Quest als zuletzt gespielt.
            try
            {
                ChallengeManager.globalSettings.LastPlayedChallengeWasDaily = lauf.TaeglicheQuest;
                if (quest != null)
                {
                    foreach (var paar in ChallengeManager.challengeSettings) paar.Value.lastPlayed = false;
                    quest.settings.lastPlayed = true;
                    ChallengeManager.SetSelectedDifficulty((ChallengeDifficulty)lauf.QuestStufe); // speichert mit
                }
                else ChallengeManager.Save();
                ChallengeManager.Instance.audioController.StopAudio(false);
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Questkarte nicht aktualisiert: " + e.Message); }
            Plugin.Logger.LogInfo("Quest fortgesetzt: " + Path.GetFileName(lauf.Datei));
            return null;
        }

        /// <summary>Wie das Spiel bei normalen Runs: Nur die ersten beiden Stellen der Version müssen übereinstimmen.</summary>
        private static string Hauptversion(string version)
        {
            Match m = Regex.Match(version ?? "", "(\\d+\\.\\d+)(\\.\\d+)*\\s*$");
            return m.Success ? m.Groups[1].Value : version;
        }

        internal static string Name(Lauf lauf)
        {
            if (lauf.TaeglicheQuest) return Spielsprache.Deutsch ? "Tägliche Quest" : "Daily quest";
            try
            {
                ChallengeSO quest;
                if (Game.Challenges.TryGetChallengeByNameTerm(lauf.Quest, out quest) && !string.IsNullOrWhiteSpace(quest.LocalizedName)) return quest.LocalizedName;
            }
            catch (Exception) { }
            return lauf.Quest;
        }
    }
}
