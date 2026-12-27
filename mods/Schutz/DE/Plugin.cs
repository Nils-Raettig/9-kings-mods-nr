using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Core.Kingdoms;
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
        public const string Version = "1.2.0";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> Aktiv, Hinweis;
        internal static ConfigEntry<int> Behalten;

        public override void Load()
        {
            Logger = Log;
            Aktiv = Config.Bind("Allgemein", "Aktiv", true,
                "true = Ein Spielstand, in dem die Werte der Truppen auf 0 stehen, überschreibt den letzten Spielstand ohne Fehler nicht.");
            Hinweis = Config.Bind("Allgemein", "HinweisAnzeigen", true,
                "true = Im Spiel erscheint ein Hinweis, wenn ein Speichern verhindert wurde und die Werte auf 0 bleiben. Im Log steht es immer.");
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
        private const string RunsMod = "nils.ninekings.runs";

        private static Nachpruefung _pruefung;

        // false = Das Spiel schreibt nicht. Dann bleiben GameSnapshot.json, die Backup-Datei und der Stand im Speicher unverändert.
        internal static bool VorSpeichern(GameSnapshot snapshot, string customPath)
        {
            try
            {
                if (!Plugin.Aktiv.Value || snapshot == null || !string.IsNullOrEmpty(customPath)) return true;
                var welle = snapshot.WaveData;
                if (welle == null || welle.IsMultiplayer) return true;

                // Quests speichert nicht das Spiel, sondern nur die Mod Parallele Runs. Ohne sie gibt es nichts zu schützen.
                bool quest = GameSnapshotFiles.IsQuestSnapshot(snapshot);
                if (quest && !IL2CPPChainloader.Instance.Plugins.ContainsKey(RunsMod)) return true;

                Stand neu = Lesen(snapshot, welle);
                if (neu.AnzahlNull == 0) { Fertig(); return true; }

                string datei = GameSnapshotFiles.DefaultSnapshotPath;
                Stand alt = quest ? GespeicherteQuest(datei, neu) : File.Exists(datei) ? Stand.Lesen(File.ReadAllText(datei, Encoding.UTF8)) : null;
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
                    _pruefung = null;
                    HinweisFenster.Zeigen(HinweisFenster.Art.SchonKaputt, neu, alt.Jahr, quest);
                    return true;
                }

                Plugin.Logger.LogWarning("Speichern verhindert, solange Truppen den Wert 0 haben. Jahr " + neu.Jahr + ", " + Felder(neu) +
                                         (gleicherDurchgang ? ". Der letzte Spielstand ohne Fehler aus Jahr " + alt.Jahr + " bleibt erhalten." : ". Von diesem Durchgang gibt es noch keinen Spielstand ohne Fehler."));
                Aufheben(snapshot, neu, Path.Combine(Path.GetDirectoryName(datei), "Blockiert"));
                // Speichert das Spiel mehrmals hintereinander, läuft die begonnene Prüfung weiter.
                if (_pruefung == null || _pruefung.Gesperrt.Durchgang != neu.Durchgang || _pruefung.Gesperrt.Jahr != neu.Jahr)
                {
                    HinweisFenster.Schliessen();
                    _pruefung = new Nachpruefung(neu, gleicherDurchgang ? alt : null, quest);
                }
                return false;
            }
            catch (Exception e)
            {
                // Im Zweifel darf das Spiel speichern wie ohne die Mod.
                Plugin.Logger.LogError("Spielstand nicht prüfbar, es wird normal gespeichert: " + e);
                return true;
            }
        }

        /// <summary>
        /// Der zuletzt geschriebene Stand derselben Quest aus "Runs\Quests" der Mod Parallele Runs. null = noch keiner.
        /// Ein späteres Jahr gehört zu einem anderen Versuch derselben Quest und zählt nicht.
        /// </summary>
        private static Stand GespeicherteQuest(string aktiveDatei, Stand neu)
        {
            string ordner = Path.Combine(Path.GetDirectoryName(aktiveDatei), "Runs", "Quests");
            if (!Directory.Exists(ordner)) return null;
            var dateien = new List<FileInfo>(new DirectoryInfo(ordner).GetFiles("*.json"));
            dateien.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
            foreach (var d in dateien)
            {
                try
                {
                    Stand s = Stand.Lesen(File.ReadAllText(d.FullName, Encoding.UTF8));
                    if (s != null && s.Durchgang == neu.Durchgang && s.Jahr <= neu.Jahr) return s;
                }
                catch (IOException e) { Plugin.Logger.LogWarning("Gespeicherte Quest nicht lesbar: " + e.Message); }
            }
            return null;
        }

        /// <summary>Läuft in jedem Bild. Meldet sich nur, wenn die Truppen auch nach dem Laden ohne Werte bleiben.</summary>
        internal static void Weiter(float dauer)
        {
            var p = _pruefung;
            if (p == null) return;
            GameSnapshot frisch = null;
            switch (p.Weiter(dauer, () => Jetzt(out frisch)))
            {
                case Nachpruefung.Ergebnis.Erholt:
                    Plugin.Logger.LogInfo("Die Truppen haben ihre Werte wieder, der Durchgang ist in Ordnung.");
                    Fertig();
                    if (p.StandFehlt) Nachholen(frisch);
                    break;
                case Nachpruefung.Ergebnis.Beendet:
                    Fertig();
                    break;
                case Nachpruefung.Ergebnis.BleibtNull:
                    Plugin.Logger.LogError("Die Truppenwerte bleiben auf 0, " + Felder(p.Gesperrt));
                    HinweisFenster.Zeigen(p.Gespeichert != null ? HinweisFenster.Art.Verhindert : HinweisFenster.Art.OhneStand,
                        p.Gesperrt, p.Gespeichert != null ? p.Gespeichert.Jahr : -1, p.Quest);
                    break;
            }
        }

        private static void Fertig()
        {
            _pruefung = null;
            HinweisFenster.Schliessen();
        }

        private static Stand Jetzt(out GameSnapshot snapshot)
        {
            snapshot = null;
            try
            {
                var felder = KingdomAreaManager.areas;
                if (felder == null || felder.Length == 0 || felder[0] == null) return null;
                snapshot = GameSnapshot.CaptureSnapshot();
                return snapshot == null || snapshot.WaveData == null ? null : Lesen(snapshot, snapshot.WaveData);
            }
            catch { return null; } // zum Beispiel beim Wechsel ins Hauptmenü
        }

        /// <summary>Holt ein verhindertes Speichern nach. Im Kampf nicht, denn danach speichert das Spiel von selbst.</summary>
        private static void Nachholen(GameSnapshot frisch)
        {
            try
            {
                if (frisch == null || GameplayManager.gameplay == null || ImKampf()) return;
                GameplayManager.gameplay.SaveSnapshot(frisch, null);
                Plugin.Logger.LogInfo("Das verhinderte Speichern wurde nachgeholt.");
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Speichern nicht nachgeholt: " + e.Message); }
        }

        private static bool ImKampf()
        {
            var daten = Core.Wave.Data;
            return daten != null && daten.CombatOn;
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

    /// <summary>Hinweis oben in der Mitte. Bleibt stehen, bis er angeklickt wird oder die Truppen wieder Werte haben.</summary>
    public class HinweisFenster : MonoBehaviour
    {
        public HinweisFenster(IntPtr ptr) : base(ptr) { }

        internal enum Art { Verhindert, OhneStand, SchonKaputt }

        private static bool _offen;
        private static Art _art;
        private static int _jahr;
        private static bool _quest;
        private static readonly List<string> _namen = new List<string>();
        private static readonly List<KingdomArea> _betroffen = new List<KingdomArea>();
        private static bool _schonKaputtGezeigt;

        private GUIStyle _titel, _text;
        private Texture2D _raute;
        private Rect _rahmen;
        private bool _fehler, _keineUmrandung;

        internal static void Zeigen(Art art, Stand stand, int jahr, bool quest)
        {
            if (!Plugin.Hinweis.Value) return;
            // Dieser Hinweis käme sonst bei jedem Speichern wieder.
            if (art == Art.SchonKaputt && _schonKaputtGezeigt) return;
            _schonKaputtGezeigt = art == Art.SchonKaputt;
            _art = art; _jahr = jahr; _quest = quest;
            Betroffene(stand);
            _offen = true;
        }

        internal static void Schliessen() { _offen = false; _schonKaputtGezeigt = false; }

        /// <summary>Sucht zu den Feldern mit Nullwerten die Kartennamen in der Spielsprache und die Felder auf der Karte.</summary>
        private static void Betroffene(Stand stand)
        {
            _namen.Clear();
            _betroffen.Clear();
            var offen = new Dictionary<string, string>();
            foreach (var p in stand.Truppen) if (p.Value.Null) offen[p.Key] = p.Value.Karte;
            try
            {
                var felder = KingdomAreaManager.areas;
                for (int i = 0; felder != null && i < felder.Length; i++)
                {
                    var feld = felder[i];
                    if (feld == null || feld.MultiplayerEnemyArea) continue;
                    var ort = feld.GetGridPosition();
                    string schluessel = ort.x + "," + ort.y;
                    if (!offen.TryGetValue(schluessel, out string karte)) continue;
                    var gelegt = feld.Placed;
                    _namen.Add(gelegt == null ? karte : Kartennamen.Karte(gelegt, Kartennamen.Id(gelegt)));
                    _betroffen.Add(feld);
                    offen.Remove(schluessel);
                }
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Betroffene Felder nicht gefunden: " + e.Message); }
            _namen.AddRange(offen.Values);
        }

        /// <summary>Zum Beispiel "Raptor, 2 × Bogenschütze".</summary>
        private static string Aufzaehlung(bool de)
        {
            const int hoechstens = 8;
            var reihenfolge = new List<string>();
            var anzahl = new Dictionary<string, int>();
            foreach (string n in _namen)
            {
                if (!anzahl.ContainsKey(n)) { anzahl[n] = 0; reihenfolge.Add(n); }
                anzahl[n]++;
            }
            var teile = new List<string>();
            for (int i = 0; i < reihenfolge.Count && i < hoechstens; i++)
                teile.Add((anzahl[reihenfolge[i]] > 1 ? anzahl[reihenfolge[i]] + " × " : "") + reihenfolge[i]);
            string text = string.Join(", ", teile);
            int rest = reihenfolge.Count - teile.Count;
            return rest > 0 ? text + (de ? " und " + rest + " weitere" : " and " + rest + " more") : text;
        }

        private void Update()
        {
            try { Waechter.Weiter(Time.unscaledDeltaTime); }
            catch (Exception e) { Plugin.Logger.LogWarning("Nachprüfung fehlgeschlagen: " + e.Message); }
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

            string felder = Aufzaehlung(de), wo = _betroffen.Count == 0 || _keineUmrandung ? "" : de ? " (im Spiel rot umrandet)" : " (outlined in red)";
            string titel, text;
            switch (_art)
            {
                case Art.Verhindert:
                    titel = de ? "Speichern verhindert" : "Save blocked";
                    text = de
                        ? "Leben und Schaden stehen auf 0 bei: " + felder + wo + ".\n" +
                          "Dein letzter Spielstand ohne Fehler aus Jahr " + _jahr + " ist noch da. So lädst du ihn:\n" +
                          "1. Öffne mit Esc das Pausemenü und klicke auf „Speichern und beenden“. Du kommst ins Hauptmenü, der Spielstand wird dabei nicht überschrieben.\n" +
                          (_quest ? "2. Öffne die Questkarte, klicke auf „Laufende Quests“ und dort bei dieser Quest auf „Fortsetzen“.\n"
                                    : "2. Klicke im Hauptmenü auf „Fortsetzen“.\n") +
                          "Was du seit diesem Spielstand gespielt hast, geht dabei verloren."
                        : "Health and damage are 0 for: " + felder + wo + ".\n" +
                          "Your last save without errors, from year " + _jahr + ", is still there. To load it:\n" +
                          "1. Press Esc to open the pause menu and click \"Save and quit\". This takes you to the main menu and does not overwrite the save.\n" +
                          (_quest ? "2. Open the quest map, click \"Quests in progress\" and then \"Continue\" next to this quest.\n"
                                    : "2. Click \"Continue\" in the main menu.\n") +
                          "Anything you played since that save will be lost.";
                    break;
                case Art.OhneStand:
                    titel = de ? "Speichern verhindert" : "Save blocked";
                    text = de
                        ? "Leben und Schaden stehen auf 0 bei: " + felder + wo + ".\n" +
                          (_quest ? "Von dieser Quest gibt es noch keinen Spielstand ohne Fehler.\n" +
                                      "Im Pausemenü (Esc) kannst du sie neu starten."
                                    : "Von diesem Durchgang gibt es noch keinen Spielstand ohne Fehler.\n" +
                                      "Ältere Sicherungen findest du im Mod-Launcher unter „Spielstände“.")
                        : "Health and damage are 0 for: " + felder + wo + ".\n" +
                          (_quest ? "There is no save without errors of this quest yet.\n" +
                                      "You can restart it from the pause menu (Esc)."
                                    : "There is no save without errors of this run yet.\n" +
                                      "Older backups are in the mod launcher under \"Saves\".");
                    break;
                default:
                    titel = de ? "Spielstand enthält Nullwerte" : "Save contains zeroed stats";
                    text = de
                        ? "Schon im geladenen Spielstand standen Leben und Schaden auf 0 bei: " + felder + wo + ".\n" +
                          (_quest ? "Von Quests gibt es keine Sicherungen. Im Pausemenü (Esc) kannst du diese Quest neu starten."
                                    : "Beende das Spiel und stelle im Mod-Launcher unter „Spielstände“ eine ältere Sicherung wieder her.")
                        : "Health and damage were already 0 in the loaded save for: " + felder + wo + ".\n" +
                          (_quest ? "There are no backups of quests. You can restart this quest from the pause menu (Esc)."
                                    : "Quit the game and restore an older backup in the mod launcher under \"Saves\".");
                    break;
            }
            text += de ? "\n(Anklicken zum Schließen)" : "\n(Click to close)";

            float rand = 18f * f, breite = Mathf.Min(820f * f, Screen.width - 40f), innen = breite - 2f * rand;
            float hTitel = _titel.CalcHeight(new GUIContent(titel), innen), hText = _text.CalcHeight(new GUIContent(text), innen);
            _rahmen = new Rect((Screen.width - breite) / 2f, 70f * f, breite, hTitel + hText + 2f * rand);

            GUI.depth = -1000;
            var alt = GUI.color;
            Umranden();
            GUI.color = new Color(0.07f, 0.08f, 0.1f, 0.95f);
            GUI.DrawTexture(_rahmen, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.3f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(_rahmen.x, _rahmen.y, 6f * f, _rahmen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(_rahmen.x + rand, _rahmen.y + rand, innen, hTitel), titel, _titel);
            GUI.Label(new Rect(_rahmen.x + rand, _rahmen.y + rand + hTitel, innen, hText), text, _text);
            GUI.color = alt;
        }

        /// <summary>Zeichnet um jedes betroffene Feld eine rote Raute.</summary>
        private void Umranden()
        {
            if (_keineUmrandung || _betroffen.Count == 0) return;
            try
            {
                var kamera = Camera.main;
                if (kamera == null) return;
                if (_raute == null) _raute = Raute(256, 128, 0.9f);
                GUI.color = new Color(1f, 0.2f, 0.15f, 1f);
                foreach (var feld in _betroffen)
                {
                    if (feld == null || feld._renderer == null) continue;
                    var b = feld._renderer.bounds;
                    float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
                    for (int i = 0; i < 8; i++)
                    {
                        var p = kamera.WorldToScreenPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                        xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                        yMin = Mathf.Min(yMin, Screen.height - p.y); yMax = Mathf.Max(yMax, Screen.height - p.y);
                    }
                    GUI.DrawTexture(Rect.MinMaxRect(xMin, yMin, xMax, yMax), _raute);
                }
            }
            catch (Exception e) { _keineUmrandung = true; Plugin.Logger.LogWarning("Felder nicht umrandet: " + e.Message); }
        }

        private static Texture2D Raute(int breite, int hoehe, float innen)
        {
            var punkte = new Color32[breite * hoehe];
            for (int y = 0; y < hoehe; y++)
            for (int x = 0; x < breite; x++)
            {
                float d = Math.Abs(x + 0.5f - breite / 2f) / (breite / 2f) + Math.Abs(y + 0.5f - hoehe / 2f) / (hoehe / 2f);
                punkte[y * breite + x] = new Color32(255, 255, 255, (byte)(d <= 1f && d >= innen ? 255 : 0));
            }
            var t = new Texture2D(breite, hoehe, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(punkte);
            t.Apply();
            return t;
        }
    }
}
