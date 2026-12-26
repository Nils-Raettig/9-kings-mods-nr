using System;
using System.Collections.Generic;
using System.IO;

namespace NineKingsRuns
{
    /// <summary>
    /// Verwaltet die Dateien der parallelen Runs. Kommt ohne das Spiel aus.
    ///
    /// Der aktive Run ist immer die normale GameSnapshot.json des Spiels. Dadurch lädt ihn das Spiel auch ohne diese Mod,
    /// und andere Mods und der Launcher arbeiten weiter mit derselben Datei. Alle anderen Runs liegen unverändert als
    /// vollständige Spielstände im Unterordner "Runs". Der gehört zum Spielstand-Ordner und wird von der GOG-Cloud
    /// mit abgeglichen.
    ///
    /// Mehrspieler-Matches benutzen im Spiel dieselbe GameSnapshot.json. Ein unterbrochenes Match ist kein Run: Es liegt
    /// getrennt in "Runs\Mehrspieler", bis der Mehrspieler wieder geöffnet wird und das Spiel es dort abrechnet.
    /// Quests speichert das Spiel gar nicht. Ihre Stände legt die Mod in "Runs\Quests" ab.
    ///
    /// Grundregel: Eine Datei wird erst gelöscht, wenn ihr Inhalt nachweislich an anderer Stelle liegt. Bricht ein Wechsel
    /// ab, gibt es einen Run höchstens doppelt. Solche Doppel räumt Geparkte() weg.
    /// </summary>
    internal sealed class Ablage
    {
        public const string AktivName = "GameSnapshot.json", BackupName = "GameSnapshot.backup.json";
        public const string Neu = ".neu"; // unfertige Kopie, wird nie als Run gelesen
        private const string Rueckkehr = "_vorMehrspieler"; // Namenszusatz: wird nach dem Match wieder aktiv

        private readonly string _ordner;
        private readonly int _papierkorbBehalten;
        private readonly Action<string> _log;
        private readonly Dictionary<string, Lauf> _gelesen = new Dictionary<string, Lauf>(StringComparer.OrdinalIgnoreCase);

        public Ablage(string spielstandOrdner, int papierkorbBehalten, Action<string> log)
        {
            _ordner = spielstandOrdner;
            _papierkorbBehalten = papierkorbBehalten;
            _log = log ?? delegate { };
        }

        public string AktivDatei { get { return Path.Combine(_ordner, AktivName); } }
        public string RunsOrdner { get { return Path.Combine(_ordner, "Runs"); } }
        public string Papierkorb { get { return Path.Combine(RunsOrdner, "Papierkorb"); } }
        public string QuestOrdner { get { return Path.Combine(RunsOrdner, "Quests"); } }
        public string MatchDatei { get { return Path.Combine(RunsOrdner, "Mehrspieler", "Offenes-Match.json"); } }
        private string BackupDatei { get { return Path.Combine(_ordner, BackupName); } }

        /// <summary>Der aktive Run oder null.</summary>
        public Lauf Aktiver()
        {
            return File.Exists(AktivDatei) ? Lesen(AktivDatei, true) : null;
        }

        /// <summary>Alle geparkten Runs, der zuletzt gespielte zuerst. Auch von Hand hineinkopierte Spielstände zählen.</summary>
        public List<Lauf> Geparkte()
        {
            var l = new List<Lauf>();
            if (!Directory.Exists(RunsOrdner)) return l;
            foreach (string d in Directory.GetFiles(RunsOrdner, "*.json"))
            {
                if (!d.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                    d.EndsWith(".backup.json", StringComparison.OrdinalIgnoreCase)) continue;
                if (File.Exists(AktivDatei) && Gleich(d, AktivDatei))
                {
                    _log("Doppelten Run entfernt, er ist schon der aktive: " + Path.GetFileName(d));
                    try { File.Delete(d); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    continue;
                }
                Lauf run = Lesen(d, false);
                if (!run.Mehrspieler) l.Add(run);
            }
            NeuesteZuerst(l);
            return l;
        }

        private static void NeuesteZuerst(List<Lauf> l)
        {
            l.Sort(delegate(Lauf a, Lauf b)
            {
                int n = b.Gespeichert.CompareTo(a.Gespeichert);
                return n != 0 ? n : string.CompareOrdinal(a.Datei, b.Datei);
            });
        }

        /// <summary>Der aktive Run zuerst, dann die geparkten.</summary>
        public List<Lauf> Alle()
        {
            List<Lauf> l = Geparkte();
            Lauf a = Aktiver();
            if (a != null && !a.Mehrspieler) l.Insert(0, a);
            return l;
        }

        // ------------------------------------------------------------------ Mehrspieler

        /// <summary>
        /// Räumt die GameSnapshot.json, bevor etwas Neues beginnt: Ein Run wird geparkt, ein unterbrochenes Match beiseitegelegt.
        /// Beginnt ein Match, wird der geparkte Run vorgemerkt und ist danach wieder der aktive.
        /// </summary>
        public void Raeumen(bool matchBeginnt)
        {
            Lauf a = Aktiver();
            if (a == null) return;
            if (!a.Mehrspieler) Parken(matchBeginnt);
            else if (!matchBeginnt) MatchBeiseite(); // sonst überschreibt es das Spiel wie ohne Mod
        }

        /// <summary>Im Hauptmenü: Ein unterbrochenes Match macht Platz, der Run von vor dem Match ist wieder der aktive.</summary>
        public void NachMehrspieler()
        {
            Lauf a = Aktiver();
            if (a != null && a.Mehrspieler) { MatchBeiseite(); a = null; }
            if (!Directory.Exists(RunsOrdner)) return;
            var l = new List<Lauf>();
            foreach (string d in Directory.GetFiles(RunsOrdner, "*" + Rueckkehr + ".json")) l.Add(Lesen(d, false));
            NeuesteZuerst(l);
            foreach (Lauf run in l)
            {
                if (a == null && run.Lesbar) { Wechseln(run.Datei); a = Aktiver(); continue; }
                // Inzwischen läuft ein anderer Run. Dieser bleibt ein gewöhnlicher geparkter.
                File.Move(run.Datei, FreierName(RunsOrdner, run));
                _gelesen.Remove(run.Datei);
            }
        }

        /// <summary>Beim Öffnen des Mehrspielers: Das Spiel sucht ein unterbrochenes Match in der GameSnapshot.json und rechnet es ab.</summary>
        public void MatchZurueck()
        {
            if (!File.Exists(MatchDatei)) return;
            Lauf a = Aktiver();
            if (a != null && a.Mehrspieler) return;
            if (a != null) Parken(true);
            Uebertragen(MatchDatei, AktivDatei);
            File.Delete(MatchDatei);
            _log("Unterbrochenes Match liegt wieder für den Mehrspieler bereit.");
        }

        private void MatchBeiseite()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MatchDatei));
            File.Delete(MatchDatei);
            Uebertragen(AktivDatei, MatchDatei);
            File.Delete(AktivDatei);
            BackupWeg();
            _gelesen.Clear();
            _log("Unterbrochenes Mehrspieler-Match beiseitegelegt.");
        }

        // ------------------------------------------------------------------ Quests

        /// <summary>Alle gespeicherten Quests, die zuletzt gespielte zuerst.</summary>
        public List<Lauf> Quests()
        {
            var l = new List<Lauf>();
            if (!Directory.Exists(QuestOrdner)) return l;
            foreach (string d in Directory.GetFiles(QuestOrdner, "*.json"))
                if (d.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) l.Add(Lesen(d, false));
            NeuesteZuerst(l);
            return l;
        }

        /// <summary>Name für den Stand einer neu begonnenen Quest. Er bleibt bis zu ihrem Ende gleich.</summary>
        public string NeueQuestDatei(string koenig)
        {
            Directory.CreateDirectory(QuestOrdner);
            return FreierName(QuestOrdner, "Quest_", koenig);
        }

        /// <summary>Setzt eine fertig geschriebene Zwischendatei in einem Schritt an die Stelle des alten Stands.</summary>
        public void QuestUebernehmen(string zwischen, string ziel)
        {
            if (!Lauf.Lesen(zwischen, false).Lesbar) throw new IOException("Quest-Stand unvollständig geschrieben.");
            File.Move(zwischen, ziel, true);
            _gelesen.Remove(ziel);
        }

        /// <summary>Anfangsstand einer täglichen Quest. Das Spiel braucht ihn, um sie von vorn zu beginnen.</summary>
        public static string AnfangDatei(string questDatei) { return Path.ChangeExtension(questDatei, ".anfang"); }

        /// <summary>Die Quest ist zu Ende.</summary>
        public void QuestBeendet(string datei)
        {
            File.Delete(datei);
            File.Delete(AnfangDatei(datei));
            _log("Quest beendet, Stand entfernt: " + Path.GetFileName(datei));
        }

        // ------------------------------------------------------------------ Runs

        /// <summary>Verschiebt den aktiven Run in den Ordner "Runs". Danach gibt es keinen aktiven Run. null = es gab keinen.</summary>
        public string Parken(bool vorMehrspieler = false)
        {
            if (!File.Exists(AktivDatei)) return null;
            string ziel = Kopieren(vorMehrspieler ? Rueckkehr : "");
            File.Delete(AktivDatei);
            BackupWeg();
            _gelesen.Clear();
            _log("Run geparkt: " + Path.GetFileName(ziel));
            return ziel;
        }

        /// <summary>Macht einen geparkten Run zum aktiven und parkt den bisherigen.</summary>
        public void Wechseln(string geparkt)
        {
            Lauf ziel = Lauf.Lesen(geparkt, false);
            if (!ziel.Lesbar) throw new IOException("Run nicht lesbar: " + Path.GetFileName(geparkt));

            Lauf bisher = Aktiver();
            if (bisher != null && bisher.Mehrspieler) { MatchBeiseite(); bisher = null; }
            string alt = bisher != null ? Kopieren("") : null;
            string neu = AktivDatei + Neu;
            Uebertragen(geparkt, neu);
            File.Move(neu, AktivDatei, true); // ersetzt in einem Schritt
            try { File.Copy(AktivDatei, BackupDatei, true); }
            catch (IOException) { }               // Die Backup-Datei nutzt das Spiel nur für Fehlerberichte.
            catch (UnauthorizedAccessException) { }
            _gelesen.Clear();
            File.Delete(geparkt);
            _log("Run gewechselt: " + Path.GetFileName(geparkt) + " ist jetzt aktiv" +
                 (alt != null ? ", der bisherige liegt in " + Path.GetFileName(alt) : "") + ".");
        }

        /// <summary>Nimmt einen Run aus der Liste. Er liegt danach noch im Papierkorb, bis neuere ihn verdrängen.</summary>
        public void Loeschen(Lauf lauf)
        {
            if (_papierkorbBehalten > 0)
            {
                Directory.CreateDirectory(Papierkorb);
                Uebertragen(lauf.Datei, FreierName(Papierkorb, lauf));
            }
            File.Delete(lauf.Datei);
            File.Delete(AnfangDatei(lauf.Datei));
            if (lauf.Aktiv) BackupWeg();
            _log("Run gelöscht: " + Path.GetFileName(lauf.Datei) + (_papierkorbBehalten > 0 ? " (liegt noch im Papierkorb)" : ""));
            if (!Directory.Exists(Papierkorb)) return;
            var alle = new List<string>(Directory.GetFiles(Papierkorb, "Run_*.json"));
            alle.Sort(StringComparer.Ordinal);
            for (int i = 0; i < alle.Count - _papierkorbBehalten; i++) File.Delete(alle[i]);
        }

        /// <summary>Entfernt halbe Kopien, die ein Absturz hinterlassen hat. Das Original ist dann noch da.</summary>
        public void HalbeKopienEntfernen()
        {
            File.Delete(AktivDatei + Neu);
            foreach (string o in new[] { RunsOrdner, Papierkorb, QuestOrdner, Path.GetDirectoryName(MatchDatei) })
                if (Directory.Exists(o))
                    foreach (string d in Directory.GetFiles(o, "*" + Neu)) File.Delete(d);
        }

        private string Kopieren(string zusatz)
        {
            Directory.CreateDirectory(RunsOrdner);
            string ziel = FreierName(RunsOrdner, Lesen(AktivDatei, true), zusatz);
            Uebertragen(AktivDatei, ziel);
            return ziel;
        }

        private static string FreierName(string ordner, Lauf l, string zusatz = "")
        {
            return FreierName(ordner, "Run_", l.Lesbar ? l.Koenig + "_Jahr" + l.Jahr : "unlesbar", zusatz);
        }

        private static string FreierName(string ordner, string art, string inhalt, string zusatz = "")
        {
            string basis = art + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + inhalt;
            foreach (char c in Path.GetInvalidFileNameChars()) basis = basis.Replace(c, '-');
            string p = Path.Combine(ordner, basis + zusatz + ".json");
            for (int i = 2; File.Exists(p); i++) p = Path.Combine(ordner, basis + "_" + i + zusatz + ".json");
            return p;
        }

        /// <summary>Kopiert über eine Zwischendatei und prüft den Inhalt, bevor die Kopie ihren endgültigen Namen bekommt.</summary>
        private static void Uebertragen(string von, string nach)
        {
            string zwischen = nach.EndsWith(Neu, StringComparison.Ordinal) ? nach : nach + Neu;
            File.Copy(von, zwischen, true);
            if (!Gleich(von, zwischen))
            {
                File.Delete(zwischen);
                throw new IOException("Kopie stimmt nicht mit dem Original überein: " + Path.GetFileName(von));
            }
            if (zwischen != nach) File.Move(zwischen, nach);
        }

        private void BackupWeg()
        {
            // Sonst zeigt der Launcher den alten Run noch als aktuellen Spielstand an.
            try { File.Delete(BackupDatei); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private Lauf Lesen(string datei, bool aktiv)
        {
            Lauf l;
            DateTime zeit = File.GetLastWriteTime(datei);
            if (_gelesen.TryGetValue(datei, out l) && l.Lesbar && l.Gespeichert == zeit) return l;
            l = Lauf.Lesen(datei, aktiv);
            _gelesen[datei] = l;
            return l;
        }

        private static bool Gleich(string a, string b)
        {
            try
            {
                if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
                return File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));
            }
            catch (IOException) { return false; }
        }
    }
}
