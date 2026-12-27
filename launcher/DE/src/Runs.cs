// Runs erkennen und auseinanderhalten.
// Die Mod "Parallele Runs" (NineKingsRuns.dll) hält im Spielstand-Ordner mehrere Runs nebeneinander:
//   GameSnapshot.json       der aktive Run (oder ein unterbrochenes Mehrspieler-Match)
//   Runs\*.json             die geparkten Runs
//   Runs\Quests\*.json      die laufenden Quests
// Zu welchem Run eine Sicherung gehört, sagt die Kennung (WaveData.Seed). Sie bleibt im ganzen Run gleich.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal enum ModZustand { Aktiv, Aus, Fehlt }

    internal enum RunArt { Aktiv, Geparkt, Quest, Match, Frueher }

    // Ein Run in der Übersicht: sein jetziger Stand und die Sicherungen dazu
    internal sealed class RunGruppe
    {
        public RunArt Art;
        public Spielstand Stand;    // bei früheren Runs die neueste Sicherung
        public readonly List<Spielstand> Sicherungen = new List<Spielstand>();

        public string ArtText
        {
            get
            {
                switch (Art)
                {
                    case RunArt.Aktiv: return "Aktiver Run";
                    case RunArt.Geparkt: return "Geparkter Run";
                    case RunArt.Quest: return Stand.TaeglicheQuest ? "Tägliche Quest" : "Laufende Quest";
                    case RunArt.Match: return "Mehrspieler-Match";
                    default: return Stand.Kennung == null ? "Ohne Zuordnung" : "Früherer Run";
                }
            }
        }
    }

    internal static class RunAblage
    {
        public const string ModDll = "NineKingsRuns.dll";
        private const string Rueckkehr = "_vorMehrspieler"; // Namenszusatz der Mod: nach dem Match wieder aktiv

        public static string Ordner(string stand) { return Path.Combine(stand, "Runs"); }
        public static string QuestOrdner(string stand) { return Path.Combine(Ordner(stand), "Quests"); }

        // ---------- Mod in einer Spielversion ----------

        public static ModZustand Zustand(string spiel)
        {
            string rel;
            return Zustand(spiel, out rel);
        }

        private static ModZustand Zustand(string spiel, out string rel)
        {
            rel = null;
            if (!ModInstallation.Installiert(spiel)) return ModZustand.Fehlt;
            if ((rel = Suchen(Dateien.PluginsOrdner(spiel))) != null) return ModZustand.Aktiv;
            if ((rel = Suchen(Dateien.AusOrdner(spiel))) != null) return ModZustand.Aus;
            return ModZustand.Fehlt;
        }

        private static string Suchen(string ordner)
        {
            try
            {
                if (!Directory.Exists(ordner)) return null;
                string f = Directory.GetFiles(ordner, ModDll, SearchOption.AllDirectories).FirstOrDefault();
                return f == null ? null : f.Substring(ordner.Length).TrimStart('\\');
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public static string ZustandText(ModZustand z)
        {
            return z == ModZustand.Aktiv ? "eingeschaltet" : z == ModZustand.Aus ? "ausgeschaltet" : "nicht installiert";
        }

        // Schaltet die Mod ein oder installiert sie aus dem Mod-Paket. Wirft UnauthorizedAccessException ohne Rechte.
        public static void ModEinschalten(string spiel)
        {
            string rel;
            ModZustand z = Zustand(spiel, out rel);
            if (z == ModZustand.Aktiv) return;
            if (z == ModZustand.Aus) { Dateien.Umschalten(spiel, rel, true); return; }
            string quelle = Path.Combine(Dateien.PluginsOrdner(ModInstallation.PaketOrdner), ModDll);
            if (!File.Exists(quelle)) throw new FileNotFoundException("Die Mod " + ModDll + " fehlt im Mod-Paket des Launchers.");
            Directory.CreateDirectory(Dateien.PluginsOrdner(spiel));
            File.Copy(quelle, Path.Combine(Dateien.PluginsOrdner(spiel), ModDll), true);
        }

        // Hilfsmodus mit Administratorrechten: --runsmod "<Spiel>"
        public static int AlsAdmin(string spiel)
        {
            try { ModEinschalten(spiel); return 0; }
            catch (Exception ex)
            {
                MessageBox.Show("Die Mod „Parallele Runs“ ließ sich nicht einschalten:\n\n" + ex.Message, "9 Kings Mod-Launcher",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        // Wie viele Runs die Mod in dieser Spielversion zulässt (Einstellung HoechstzahlRuns, Standard 5)
        public static int Hoechstzahl(string spiel)
        {
            try
            {
                string cfg = Path.Combine(spiel, @"BepInEx\config\nils.ninekings.runs.cfg");
                if (!File.Exists(cfg)) return 5;
                Match m = Regex.Match(File.ReadAllText(cfg), @"^\s*HoechstzahlRuns\s*=\s*(\d+)", RegexOptions.Multiline);
                return m.Success ? Math.Max(1, Math.Min(20, int.Parse(m.Groups[1].Value))) : 5;
            }
            catch (IOException) { return 5; }
            catch (UnauthorizedAccessException) { return 5; }
        }

        // ---------- Runs in einem Spielstand-Ordner ----------

        // Der Inhalt von GameSnapshot.json oder null
        public static Spielstand Aktiver(string stand)
        {
            string datei = Spielstand.SpielstandDatei(stand);
            if (datei == null) return null;
            var s = Spielstand.Lesen(stand, datei);
            return s.Lesbar ? s : null;
        }

        public static List<Spielstand> Geparkte(string stand)
        {
            return Einlesen(Ordner(stand)).Where(s => !s.Mehrspieler).ToList();
        }

        public static List<Spielstand> Quests(string stand) { return Einlesen(QuestOrdner(stand)); }

        private static List<Spielstand> Einlesen(string ordner)
        {
            var l = new List<Spielstand>();
            if (!Directory.Exists(ordner)) return l;
            foreach (string f in JsonDateien(ordner)) l.Add(Spielstand.Lesen(ordner, f));
            return l.OrderByDescending(s => s.Zeit).ToList();
        }

        private static IEnumerable<string> JsonDateien(string ordner)
        {
            // "*.json" findet unter Windows auch ".json_alt", deshalb genau prüfen.
            return Directory.GetFiles(ordner, "*.json").Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                && !f.EndsWith(".backup.json", StringComparison.OrdinalIgnoreCase));
        }

        public static bool HatGeparktes(string stand)
        {
            return (Directory.Exists(Ordner(stand)) && JsonDateien(Ordner(stand)).Any())
                || (Directory.Exists(QuestOrdner(stand)) && JsonDateien(QuestOrdner(stand)).Any());
        }

        // "2 geparkte Runs und 1 Quest" oder ""
        public static string GeparktText(string stand)
        {
            int g = Geparkte(stand).Count, q = Quests(stand).Count;
            var teile = new List<string>();
            if (g > 0) teile.Add(g == 1 ? "1 geparkter Run" : g + " geparkte Runs");
            if (q > 0) teile.Add(q == 1 ? "1 Quest" : q + " Quests");
            return string.Join(" und ", teile.ToArray());
        }

        // Wie GeparktText, dazu der aktive Run. "" = der Ordner enthält keinen Run.
        public static string RunsText(string stand)
        {
            var a = Aktiver(stand);
            string g = GeparktText(stand);
            string l = a != null && !a.Mehrspieler ? "1 aktiver Run" : "";
            return l == "" ? g : g == "" ? l : l + ", " + g;
        }

        // ---------- Verschieben und Mitnehmen ----------

        private static string FreierName(string ordner, string name)
        {
            string p = Path.Combine(ordner, name + ".json");
            for (int i = 2; File.Exists(p); i++) p = Path.Combine(ordner, name + "_" + i + ".json");
            return p;
        }

        // Legt eine Kopie des aktiven Runs zu den geparkten.
        public static void AktivenParken(string stand)
        {
            Directory.CreateDirectory(Ordner(stand));
            File.Copy(Path.Combine(stand, "GameSnapshot.json"),
                FreierName(Ordner(stand), "Run_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_Launcher"), false);
        }

        // Verschiebt die geparkten Stände eines Runs nach <ziel>\Runs. Sonst stünde er nach dem Wiederherstellen doppelt in der Liste.
        public static void GeparktenBeiseite(string stand, string kennung, string ziel)
        {
            if (kennung == null) return;
            foreach (var s in Geparkte(stand).Where(x => x.Kennung == kennung))
            {
                Directory.CreateDirectory(Ordner(ziel));
                File.Move(s.Datei, FreierName(Ordner(ziel), Path.GetFileNameWithoutExtension(s.Datei)));
            }
        }

        // Nimmt die Runs und Quests aus <von> als geparkte in <nach> auf. Runs, die es in <nach> schon gibt, bleiben
        // auf dem Stand von <nach>. Gibt die Zahl der aufgenommenen zurück, doppelt = Zahl der ausgelassenen.
        public static int Mitnehmen(string von, string nach, out int doppelt)
        {
            int n = 0;
            doppelt = 0;
            var bekannt = new HashSet<string>(Geparkte(nach).Select(s => s.Kennung).Where(k => k != null));
            var a = Aktiver(nach);
            if (a != null && !a.Mehrspieler && a.Kennung != null) bekannt.Add(a.Kennung);

            var runs = Geparkte(von);
            var alt = Aktiver(von);
            if (alt != null && !alt.Mehrspieler) runs.Insert(0, alt);
            foreach (var s in runs)
            {
                if (s.Kennung != null && !bekannt.Add(s.Kennung)) { doppelt++; continue; }
                Directory.CreateDirectory(Ordner(nach));
                string name = s == alt ? "Run_" + s.Zeit.ToString("yyyyMMdd-HHmmss") + "_Launcher"
                    : Path.GetFileNameWithoutExtension(s.Datei).Replace(Rueckkehr, "");
                File.Copy(s.Datei, FreierName(Ordner(nach), name), false);
                n++;
            }
            // Eine Quest behält von Anfang bis Ende denselben Dateinamen.
            foreach (var s in Quests(von))
            {
                string z = Path.Combine(QuestOrdner(nach), Path.GetFileName(s.Datei));
                if (File.Exists(z)) { doppelt++; continue; }
                Directory.CreateDirectory(QuestOrdner(nach));
                File.Copy(s.Datei, z, false);
                string anfang = Path.ChangeExtension(s.Datei, ".anfang"); // Anfangsstand täglicher Quests
                if (File.Exists(anfang)) File.Copy(anfang, Path.ChangeExtension(z, ".anfang"), true);
                n++;
            }
            return n;
        }

        // ---------- Übersicht ----------

        // Aktiver Run, geparkte Runs, Quests und danach frühere Runs, von denen es nur noch Sicherungen gibt
        public static List<RunGruppe> Gruppieren(string stand, IEnumerable<Spielstand> sicherungen)
        {
            var l = new List<RunGruppe>();
            var a = Aktiver(stand);
            if (a != null) l.Add(new RunGruppe { Art = a.Mehrspieler ? RunArt.Match : RunArt.Aktiv, Stand = a });
            foreach (var s in Geparkte(stand)) l.Add(new RunGruppe { Art = RunArt.Geparkt, Stand = s });
            int laufende = l.Count;
            foreach (var s in Quests(stand)) l.Add(new RunGruppe { Art = RunArt.Quest, Stand = s });

            foreach (var s in sicherungen.OrderByDescending(x => x.Zeit))
            {
                // Von Quests und Matches gibt es keine Sicherungen.
                var g = l.Take(laufende).FirstOrDefault(x => x.Art != RunArt.Match && x.Stand.Kennung == s.Kennung && s.Kennung != null)
                    ?? l.FirstOrDefault(x => x.Art == RunArt.Frueher && x.Stand.Kennung == s.Kennung);
                if (g == null) l.Add(g = new RunGruppe { Art = RunArt.Frueher, Stand = s });
                g.Sicherungen.Add(s);
            }
            return l;
        }
    }

    internal sealed partial class Hauptfenster
    {
        // "Mod „Parallele Runs“: GOG-Version eingeschaltet, Steam-Demo nicht installiert"
        private string RunsModZeile()
        {
            var alle = Installation.Finden();
            Installation eigener = null; // von Hand gewählter Ordner, nicht mit der gefundenen Version verwechseln
            if (!string.IsNullOrEmpty(_spiel) && !alle.Any(i => string.Equals(i.Ordner, _spiel, StringComparison.OrdinalIgnoreCase)))
                alle.Insert(0, eigener = new Installation { Quelle = Quelle, Ordner = _spiel });
            return "Mod „Parallele Runs“: " + string.Join(", ",
                alle.Select(i => (i == eigener ? "gewählter Ordner" : i.Name) + " " + RunAblage.ZustandText(RunAblage.Zustand(i.Ordner))).ToArray());
        }

        // Liegen in diesem Spielstand geparkte Runs oder Quests und fehlt die Mod in der geladenen Version, bietet der Launcher sie an.
        private void RunsModAnbieten(string stand)
        {
            if (string.IsNullOrEmpty(_spiel) || !ModInstallation.Installiert(_spiel) || SpielLaeuft()) return;
            ModZustand z = RunAblage.Zustand(_spiel);
            string was = RunAblage.GeparktText(stand);
            if (z == ModZustand.Aktiv || was == "") return;
            if (MessageBox.Show(this, "Dieser Spielstand enthält " + was + ". Die Mod „Parallele Runs“ ist in " + VersionsName() + " aber "
                + RunAblage.ZustandText(z) + ". Ohne sie bleiben die Dateien erhalten, im Spiel siehst du aber nur den aktiven Run, "
                + "und ein neuer Run überschreibt ihn.\n\nMod jetzt " + (z == ModZustand.Aus ? "einschalten" : "installieren") + "?",
                "Parallele Runs", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            string fehler = null;
            try { RunAblage.ModEinschalten(_spiel); }
            catch (UnauthorizedAccessException)
            {
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath, "--runsmod \"" + _spiel + "\"");
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi)) { p.WaitForExit(); }
                }
                catch (Win32Exception ex)
                {
                    fehler = ex.NativeErrorCode == 1223 ? "Die Administrator-Abfrage wurde abgebrochen, die Mod bleibt " + RunAblage.ZustandText(z) + "." : ex.Message;
                }
            }
            catch (Exception ex) { fehler = ex.Message; }
            Neuladen();
            SpielstaendeLaden();
            if (fehler != null) MessageBox.Show(this, fehler, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
