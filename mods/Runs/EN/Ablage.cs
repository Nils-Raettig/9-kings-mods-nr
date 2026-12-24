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
    /// Grundregel: Eine Datei wird erst gelöscht, wenn ihr Inhalt nachweislich an anderer Stelle liegt. Bricht ein Wechsel
    /// ab, gibt es einen Run höchstens doppelt. Solche Doppel räumt Geparkte() weg.
    /// </summary>
    internal sealed class Ablage
    {
        public const string AktivName = "GameSnapshot.json", BackupName = "GameSnapshot.backup.json";
        private const string Neu = ".neu"; // unfertige Kopie, wird nie als Run gelesen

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
                    _log("Removed a duplicate run, it is already the active one: " + Path.GetFileName(d));
                    try { File.Delete(d); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    continue;
                }
                l.Add(Lesen(d, false));
            }
            l.Sort(delegate(Lauf a, Lauf b)
            {
                int n = b.Gespeichert.CompareTo(a.Gespeichert);
                return n != 0 ? n : string.CompareOrdinal(a.Datei, b.Datei);
            });
            return l;
        }

        /// <summary>Der aktive Run zuerst, dann die geparkten.</summary>
        public List<Lauf> Alle()
        {
            List<Lauf> l = Geparkte();
            Lauf a = Aktiver();
            if (a != null) l.Insert(0, a);
            return l;
        }

        /// <summary>Verschiebt den aktiven Run in den Ordner "Runs". Danach gibt es keinen aktiven Run. null = es gab keinen.</summary>
        public string Parken()
        {
            if (!File.Exists(AktivDatei)) return null;
            string ziel = Kopieren();
            File.Delete(AktivDatei);
            BackupWeg();
            _gelesen.Clear();
            _log("Run parked: " + Path.GetFileName(ziel));
            return ziel;
        }

        /// <summary>Macht einen geparkten Run zum aktiven und parkt den bisherigen.</summary>
        public void Wechseln(string geparkt)
        {
            Lauf ziel = Lauf.Lesen(geparkt, false);
            if (!ziel.Lesbar) throw new IOException("Run cannot be read: " + Path.GetFileName(geparkt));

            string alt = File.Exists(AktivDatei) ? Kopieren() : null;
            string neu = AktivDatei + Neu;
            Uebertragen(geparkt, neu);
            File.Move(neu, AktivDatei, true); // ersetzt in einem Schritt
            try { File.Copy(AktivDatei, BackupDatei, true); }
            catch (IOException) { }               // Die Backup-Datei nutzt das Spiel nur für Fehlerberichte.
            catch (UnauthorizedAccessException) { }
            _gelesen.Clear();
            File.Delete(geparkt);
            _log("Run switched: " + Path.GetFileName(geparkt) + " is now active" +
                 (alt != null ? ", the previous one is in " + Path.GetFileName(alt) : "") + ".");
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
            if (lauf.Aktiv) BackupWeg();
            _log("Run deleted: " + Path.GetFileName(lauf.Datei) + (_papierkorbBehalten > 0 ? " (still in the Papierkorb folder)" : ""));
            if (!Directory.Exists(Papierkorb)) return;
            var alle = new List<string>(Directory.GetFiles(Papierkorb, "Run_*.json"));
            alle.Sort(StringComparer.Ordinal);
            for (int i = 0; i < alle.Count - _papierkorbBehalten; i++) File.Delete(alle[i]);
        }

        /// <summary>Entfernt halbe Kopien, die ein Absturz hinterlassen hat. Das Original ist dann noch da.</summary>
        public void HalbeKopienEntfernen()
        {
            File.Delete(AktivDatei + Neu);
            foreach (string o in new[] { RunsOrdner, Papierkorb })
                if (Directory.Exists(o))
                    foreach (string d in Directory.GetFiles(o, "*" + Neu)) File.Delete(d);
        }

        private string Kopieren()
        {
            Directory.CreateDirectory(RunsOrdner);
            string ziel = FreierName(RunsOrdner, Lesen(AktivDatei, true));
            Uebertragen(AktivDatei, ziel);
            return ziel;
        }

        private static string FreierName(string ordner, Lauf l)
        {
            string basis = "Run_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + (l.Lesbar ? l.Koenig + "_Jahr" + l.Jahr : "unlesbar");
            foreach (char c in Path.GetInvalidFileNameChars()) basis = basis.Replace(c, '-');
            string p = Path.Combine(ordner, basis + ".json");
            for (int i = 2; File.Exists(p); i++) p = Path.Combine(ordner, basis + "_" + i + ".json");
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
                throw new IOException("The copy does not match the original: " + Path.GetFileName(von));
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
