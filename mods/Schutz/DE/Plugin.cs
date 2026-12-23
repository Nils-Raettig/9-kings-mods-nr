using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Gameplay;
using HarmonyLib;
using SaveSystemV2;
using UnityEngine;

namespace NineKingsSchutz
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BasePlugin
    {
        public const string Guid = "nils.ninekings.schutz";
        public const string Name = "9 Kings Spielstand-Schutz";
        public const string Version = "1.0.0";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> Aktiv, Hinweis;
        internal static ConfigEntry<int> Behalten;

        public override void Load()
        {
            Logger = Log;
            Aktiv = Config.Bind("Allgemein", "Aktiv", true,
                "true = Ein Spielstand, in dem die Werte der Truppen auf 0 stehen, überschreibt den guten Spielstand nicht.");
            Hinweis = Config.Bind("Allgemein", "HinweisAnzeigen", true,
                "true = Im Spiel erscheint ein Hinweis, wenn ein Speichern verhindert wurde. Im Log steht es immer.");
            Behalten = Config.Bind("Allgemein", "BlockierteBehalten", 5,
                "Wie viele verhinderte Spielstände im Unterordner 'Blockiert' des Spielstand-Ordners aufgehoben werden. 0 = keine.");
            try
            {
                // Alle Speicherwege des Spiels enden in dieser einen Methode, auch "Speichern und beenden".
                var ziel = AccessTools.Method(typeof(GameplayStatistics), "SaveSnapshot", new[] { typeof(GameSnapshot), typeof(string) })
                           ?? throw new MissingMethodException("GameplayStatistics.SaveSnapshot");
                new Harmony(Guid).Patch(ziel, prefix: new HarmonyMethod(typeof(Waechter), nameof(Waechter.VorSpeichern)));
            }
            catch (Exception e)
            {
                Log.LogError("Speichern nicht abfangbar (andere Spielversion?). Der Schutz ist aus. " + e.Message);
                return;
            }
            AddComponent<HinweisFenster>();
            Log.LogInfo(Name + " " + Version + " geladen. Spielstände mit Nullwerten werden abgefangen.");
        }
    }

    /// <summary>Prüft jeden Spielstand, bevor das Spiel ihn schreibt.</summary>
    internal static class Waechter
    {
        // false = Das Spiel schreibt nicht. Dann bleiben GameSnapshot.json, die Backup-Datei und der Stand im Speicher unverändert.
        internal static bool VorSpeichern(GameSnapshot snapshot, string customPath)
        {
            try
            {
                if (!Plugin.Aktiv.Value || snapshot == null || !string.IsNullOrEmpty(customPath)) return true;
                var welle = snapshot.WaveData;
                if (welle == null || welle.IsMultiplayer) return true;

                Stand neu = Lesen(snapshot, welle);
                if (neu.AnzahlNull == 0) { HinweisFenster.Schliessen(); return true; }

                string datei = GameSnapshotFiles.DefaultSnapshotPath;
                Stand alt = File.Exists(datei) ? Stand.Lesen(File.ReadAllText(datei, Encoding.UTF8)) : null;
                bool gleicherDurchgang = alt != null && alt.Durchgang == neu.Durchgang;

                if (!neu.Defekt(alt))
                {
                    Plugin.Logger.LogWarning("Einzelne Truppen haben den Wert 0, der Rest ist in Ordnung. Es wird normal gespeichert. " + Felder(neu));
                    return true;
                }
                if (gleicherDurchgang && alt.Defekt(null))
                {
                    // Hier gibt es nichts mehr zu schützen. Der Spieler soll trotzdem weiterspielen können.
                    Plugin.Logger.LogWarning("Der gespeicherte Stand enthält schon Nullwerte, es wird normal gespeichert. " + Felder(neu));
                    HinweisFenster.Zeigen(HinweisFenster.Art.SchonKaputt, neu.AnzahlNull, alt.Jahr);
                    return true;
                }

                Plugin.Logger.LogError("Speichern verhindert: Die Truppenwerte stehen auf 0. Jahr " + neu.Jahr + ", " + Felder(neu) +
                                       (gleicherDurchgang ? ". Der gute Stand aus Jahr " + alt.Jahr + " bleibt erhalten." : ". Von diesem Durchgang gibt es noch keinen guten Stand."));
                Aufheben(snapshot, neu, Path.Combine(Path.GetDirectoryName(datei), "Blockiert"));
                HinweisFenster.Zeigen(gleicherDurchgang ? HinweisFenster.Art.Verhindert : HinweisFenster.Art.OhneGutenStand,
                    neu.AnzahlNull, gleicherDurchgang ? alt.Jahr : -1);
                return false;
            }
            catch (Exception e)
            {
                // Im Zweifel darf das Spiel speichern wie ohne die Mod.
                Plugin.Logger.LogError("Spielstand nicht prüfbar, es wird normal gespeichert: " + e);
                return true;
            }
        }

        private static Stand Lesen(GameSnapshot snapshot, GameSnapshot.WaveDataSnapshot welle)
        {
            var s = new Stand { Durchgang = welle.Seed, Jahr = welle.WaveNumber };
            var felder = snapshot.Areas;
            for (int i = 0; felder != null && i < felder.Count; i++)
            {
                var f = felder[i];
                if (f == null || f.PlacedEntityType != "Troop") continue;
                var werte = f.Stats;
                s.Hinzu(f.XCoordinate, f.YCoordinate, f.PlacedCardName ?? "", f.TroopQuantity, werte == null ? 0 : werte.MaxHP);
            }
            return s;
        }

        private static string Felder(Stand s)
        {
            var l = new List<string>();
            foreach (var p in s.Truppen) if (p.Value.Null) l.Add(p.Value.Karte + " (" + p.Key + ")");
            return "betroffen: " + string.Join(", ", l);
        }

        /// <summary>Hebt den verhinderten Stand getrennt auf, damit auch er nicht verloren ist.</summary>
        private static void Aufheben(GameSnapshot snapshot, Stand s, string ordner)
        {
            int behalten = Plugin.Behalten.Value;
            if (behalten <= 0) return;
            try
            {
                Directory.CreateDirectory(ordner);
                string datei = Path.Combine(ordner, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + "_Welle" + s.Jahr + ".json");
                SaveSystem.SaveCustom<GameSnapshot>(datei, snapshot);
                var alle = new List<string>(Directory.GetFiles(ordner, "????-??-??_??-??-??_Welle*.json"));
                alle.Sort(StringComparer.Ordinal);
                for (int i = 0; i < alle.Count - behalten; i++) File.Delete(alle[i]);
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Verhinderter Stand nicht aufgehoben: " + e.Message); }
        }
    }

    /// <summary>Hinweis oben in der Mitte. Bleibt stehen, bis er angeklickt oder wieder normal gespeichert wird.</summary>
    public class HinweisFenster : MonoBehaviour
    {
        public HinweisFenster(IntPtr ptr) : base(ptr) { }

        internal enum Art { Verhindert, OhneGutenStand, SchonKaputt }

        private static bool _offen;
        private static Art _art;
        private static int _felder, _jahr;
        private static bool _schonKaputtGezeigt;

        private GUIStyle _titel, _text;
        private Rect _rahmen;
        private bool _fehler;

        internal static void Zeigen(Art art, int felder, int jahr)
        {
            if (!Plugin.Hinweis.Value) return;
            // Dieser Hinweis käme sonst bei jedem Speichern wieder.
            if (art == Art.SchonKaputt && _schonKaputtGezeigt) return;
            _schonKaputtGezeigt = art == Art.SchonKaputt;
            _art = art; _felder = felder; _jahr = jahr;
            _offen = true;
        }

        internal static void Schliessen() { _offen = false; _schonKaputtGezeigt = false; }

        private void Update()
        {
            if (!_offen || !Input.GetMouseButtonDown(0)) return;
            var m = Input.mousePosition;
            if (_rahmen.Contains(new Vector2(m.x, Screen.height - m.y))) _offen = false;
        }

        private void OnGUI()
        {
            if (!_offen || _fehler) return;
            try { Zeichnen(); }
            catch (Exception e) { _fehler = true; Plugin.Logger.LogError("Hinweis nicht anzeigbar: " + e); }
        }

        private void Zeichnen()
        {
            bool de = Spielsprache.Deutsch;
            float f = Mathf.Clamp(Screen.height / 1080f, 0.75f, 3f);
            if (_titel == null)
            {
                _titel = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
                _text = new GUIStyle(GUI.skin.label) { wordWrap = true };
            }
            _titel.fontSize = Mathf.RoundToInt(24f * f);
            _text.fontSize = Mathf.RoundToInt(18f * f);

            string titel, text;
            switch (_art)
            {
                case Art.Verhindert:
                    titel = de ? "Speichern verhindert" : "Save blocked";
                    text = de
                        ? "Die Werte deiner Truppen stehen auf 0 (betroffene Felder: " + _felder + "). Dein guter Spielstand aus Jahr " + _jahr + " ist erhalten.\n" +
                          "Geh ins Hauptmenü und setze den Durchgang fort, dann wird dieser Stand geladen. Alles danach ist nicht gespeichert."
                        : "Your troops' stats have dropped to 0 (affected plots: " + _felder + "). Your good save from year " + _jahr + " is intact.\n" +
                          "Go to the main menu and continue the run to load that save. Anything after it has not been saved.";
                    break;
                case Art.OhneGutenStand:
                    titel = de ? "Speichern verhindert" : "Save blocked";
                    text = de
                        ? "Die Werte deiner Truppen stehen auf 0 (betroffene Felder: " + _felder + "). Von diesem Durchgang gibt es noch keinen guten Spielstand.\n" +
                          "Eine ältere Sicherung findest du im Mod-Launcher unter „Spielstände“."
                        : "Your troops' stats have dropped to 0 (affected plots: " + _felder + "). There is no good save of this run yet.\n" +
                          "Older backups are in the mod launcher under \"Saves\".";
                    break;
                default:
                    titel = de ? "Spielstand enthält Nullwerte" : "Save contains zeroed stats";
                    text = de
                        ? "Die Werte deiner Truppen standen schon im geladenen Spielstand auf 0 (betroffene Felder: " + _felder + ").\n" +
                          "Beende das Spiel und stelle im Mod-Launcher unter „Spielstände“ eine ältere Sicherung wieder her."
                        : "Your troops' stats were already 0 in the loaded save (affected plots: " + _felder + ").\n" +
                          "Quit the game and restore an older backup in the mod launcher under \"Saves\".";
                    break;
            }
            text += de ? "\n(Anklicken zum Schließen)" : "\n(Click to close)";

            float rand = 18f * f, breite = Mathf.Min(820f * f, Screen.width - 40f), innen = breite - 2f * rand;
            float hTitel = _titel.CalcHeight(new GUIContent(titel), innen), hText = _text.CalcHeight(new GUIContent(text), innen);
            _rahmen = new Rect((Screen.width - breite) / 2f, 70f * f, breite, hTitel + hText + 2f * rand);

            GUI.depth = -1000;
            var alt = GUI.color;
            GUI.color = new Color(0.07f, 0.08f, 0.1f, 0.95f);
            GUI.DrawTexture(_rahmen, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.3f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(_rahmen.x, _rahmen.y, 6f * f, _rahmen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(_rahmen.x + rand, _rahmen.y + rand, innen, hTitel), titel, _titel);
            GUI.Label(new Rect(_rahmen.x + rand, _rahmen.y + rand + hTitel, innen, hText), text, _text);
            GUI.color = alt;
        }
    }
}
