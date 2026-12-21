// 9 Kings Spielstand-Sicherung
// Legt bei jeder Speicherung des Spiels automatisch eine Kopie des Spielstands an
// und behaelt die letzten N (Standard 5). Speicherungen, die sich nur in der
// Spielzeit unterscheiden (z. B. mehrmaliges Neuladen), ersetzen keine Sicherung.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;

namespace NineKingsSicherung
{
    [BepInPlugin("nils.ninekings.sicherung", "9 Kings Spielstand-Sicherung", "1.2.0")]
    public class SicherungPlugin : BasePlugin
    {
        private ConfigEntry<int> _anzahl;
        private ConfigEntry<string> _ziel;
        private string _quelle;
        private FileSystemWatcher _watcher;
        private Timer _timer;
        private readonly object _lock = new object();

        public override void Load()
        {
            _anzahl = Config.Bind("Allgemein", "AnzahlSicherungen", 5,
                "Wie viele Sicherungen behalten werden (die neuesten).");
            _ziel = Config.Bind("Allgemein", "Ordner", "",
                "Zielordner der Sicherungen. Leer = Unterordner 'Sicherungen' im genutzten Spielstand-Ordner (Standard: AppData\\LocalLow\\SadSocket\\9Kings\\Sicherungen, bei eigenem Spielstand der Ordner dieser Version)");

            _quelle = SpielstandOrdner();

            try
            {
                Directory.CreateDirectory(ZielOrdner());
                // Gleich beim Start sichern, bevor das Spiel den Stand neu schreibt.
                Sichern("Spielstart");

                _timer = new Timer(delegate { Sichern("Speicherung"); }, null, Timeout.Infinite, Timeout.Infinite);
                _watcher = new FileSystemWatcher(_quelle, "GameSnapshot.json");
                _watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName;
                _watcher.Changed += Geaendert;
                _watcher.Created += Geaendert;
                _watcher.Renamed += delegate(object s, RenamedEventArgs e) { Geaendert(s, e); };
                _watcher.EnableRaisingEvents = true;

                Log.LogInfo("9 Kings Spielstand-Sicherung 1.2.0 geladen. Behalte " + _anzahl.Value +
                            " Sicherungen in " + ZielOrdner());
            }
            catch (Exception ex)
            {
                Log.LogError("Sicherung konnte nicht starten: " + ex);
            }
        }

        // Spielstand-Ordner, den das Spiel gerade nutzt. Standard ist SadSocket\9Kings (gemeinsam für alle
        // Versionen). Hat der GameStar-Mod-Launcher für diese Version einen eigenen Spielstand eingerichtet,
        // steht dessen Ordnername in BepInEx\config\nils.ninekings.spielstandordner.txt (dieselbe Datei
        // liest die Mod NineKingsSpielstandOrdner).
        private static string SpielstandOrdner()
        {
            string profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string basis = Path.Combine(profil, "AppData", "LocalLow", "SadSocket");
            string name = "9Kings";
            try
            {
                string datei = Path.Combine(Paths.ConfigPath, "nils.ninekings.spielstandordner.txt");
                if (File.Exists(datei))
                {
                    string n = File.ReadAllText(datei).Trim();
                    if (n.Length > 0 && n.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) name = n;
                }
            }
            catch (Exception) { }
            return Path.Combine(basis, name);
        }

        private string ZielOrdner()
        {
            if (!string.IsNullOrEmpty(_ziel.Value)) return _ziel.Value;
            return Path.Combine(_quelle, "Sicherungen");
        }

        private void Geaendert(object sender, FileSystemEventArgs e)
        {
            // Das Spiel schreibt die Datei in mehreren Schritten: 3 Sekunden Ruhe abwarten.
            _timer.Change(3000, Timeout.Infinite);
        }

        private void Sichern(string anlass)
        {
            lock (_lock)
            {
                try
                {
                    string snap = Path.Combine(_quelle, "GameSnapshot.json");
                    if (!File.Exists(snap)) return;

                    string inhalt = LesenMitWiederholung(snap);
                    if (inhalt == null || inhalt.Length < 100 || !inhalt.TrimEnd().EndsWith("}"))
                    {
                        Log.LogWarning("Spielstand unvollständig gelesen, Sicherung übersprungen.");
                        return;
                    }

                    string ziel = ZielOrdner();
                    Directory.CreateDirectory(ziel);
                    List<string> ordner = Sicherungen(ziel);

                    string kern = OhneSpielzeit(inhalt);
                    if (ordner.Count > 0)
                    {
                        string letzte = Path.Combine(ordner[ordner.Count - 1], "GameSnapshot.json");
                        if (File.Exists(letzte) && OhneSpielzeit(File.ReadAllText(letzte)) == kern)
                            return; // nichts Neues ausser der Spielzeit
                    }

                    string welle = Wert(inhalt, "\"WaveNumber\":");
                    string name = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") +
                                  (welle != null ? "_Welle" + welle : "");
                    string neu = Path.Combine(ziel, name);
                    Directory.CreateDirectory(neu);
                    File.WriteAllText(Path.Combine(neu, "GameSnapshot.json"), inhalt, new UTF8Encoding(false));
                    foreach (string f in new[] { "GameSnapshot.backup.json", "9KingsSettings.json" })
                    {
                        string q = Path.Combine(_quelle, f);
                        if (File.Exists(q))
                        {
                            string t = LesenMitWiederholung(q);
                            if (t != null) File.WriteAllText(Path.Combine(neu, f), t, new UTF8Encoding(false));
                        }
                    }
                    Log.LogInfo("Spielstand gesichert (" + anlass + "): " + name);

                    ordner = Sicherungen(ziel);
                    int behalten = Math.Max(1, _anzahl.Value);
                    for (int i = 0; i < ordner.Count - behalten; i++)
                    {
                        Directory.Delete(ordner[i], true);
                    }
                }
                catch (Exception ex)
                {
                    Log.LogError("Sicherung fehlgeschlagen: " + ex.Message);
                }
            }
        }

        private static List<string> Sicherungen(string ziel)
        {
            List<string> l = new List<string>();
            foreach (string d in Directory.GetDirectories(ziel))
            {
                string n = Path.GetFileName(d);
                if (n.Length >= 19 && char.IsDigit(n[0]) && n[4] == '-') l.Add(d);
            }
            l.Sort(StringComparer.Ordinal);
            return l;
        }

        private static string LesenMitWiederholung(string pfad)
        {
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    using (FileStream fs = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                        return sr.ReadToEnd();
                }
                catch (IOException)
                {
                    Thread.Sleep(200);
                }
            }
            return null;
        }

        private static string OhneSpielzeit(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (string zeile in s.Split('\n'))
            {
                if (zeile.Contains("\"TimeInGame\"") || zeile.Contains("\"UnscaledTimeInGame\"")) continue;
                sb.Append(zeile).Append('\n');
            }
            return sb.ToString();
        }

        private static string Wert(string s, string schluessel)
        {
            int i = s.IndexOf(schluessel, StringComparison.Ordinal);
            if (i < 0) return null;
            i += schluessel.Length;
            int e = s.IndexOfAny(new[] { ',', '\r', '\n' }, i);
            if (e < 0) return null;
            return s.Substring(i, e - i).Trim();
        }
    }
}
