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
using System.Drawing;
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
            return Math.Max(1, Math.Min(20, Einstellung(spiel, "HoechstzahlRuns")));
        }

        // Wie viele gelöschte Runs im Papierkorb bleiben (Einstellung GeloeschteBehalten, Standard 5, 0 = keine)
        public static int PapierkorbPlaetze(string spiel)
        {
            return Math.Min(50, Einstellung(spiel, "GeloeschteBehalten"));
        }

        private static int Einstellung(string spiel, string name)
        {
            const int standard = 5;
            try
            {
                if (string.IsNullOrEmpty(spiel)) return standard;
                string cfg = Path.Combine(spiel, @"BepInEx\config\nils.ninekings.runs.cfg");
                if (!File.Exists(cfg)) return standard;
                Match m = Regex.Match(File.ReadAllText(cfg), @"^\s*" + name + @"\s*=\s*(\d+)", RegexOptions.Multiline);
                int wert;
                return m.Success && int.TryParse(m.Groups[1].Value, out wert) ? wert : standard;
            }
            catch (IOException) { return standard; }
            catch (UnauthorizedAccessException) { return standard; }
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

        // ---------- Löschen ----------

        public static string Papierkorb(string stand) { return Path.Combine(Ordner(stand), "Papierkorb"); }

        // Liegt an der Stelle noch derselbe Stand wie beim Einlesen der Liste? Inzwischen kann das Spiel gespeichert oder gewechselt haben.
        public static bool Unveraendert(RunGruppe g)
        {
            if (!File.Exists(g.Stand.Datei)) return false;
            var jetzt = Spielstand.Lesen(g.Stand.Ordner, g.Stand.Datei);
            return jetzt.Kennung == g.Stand.Kennung && jetzt.Jahr == g.Stand.Jahr && jetzt.Leben == g.Stand.Leben && jetzt.Mehrspieler == g.Stand.Mehrspieler;
        }

        // Löscht einen Run. Sein letzter Stand kommt wie bei der Mod in "Runs\Papierkorb", dort bleiben die <behalten> neuesten.
        // Bei früheren Runs sind die Sicherungen der Run selbst, sie werden immer mit gelöscht.
        public static void Loeschen(string stand, RunGruppe g, bool sicherungen, int behalten)
        {
            string letzter = g.Stand.Datei;
            if (g.Art == RunArt.Frueher)
            {
                // Lieber einen Stand ohne Nullwerte aufheben
                var gesund = g.Sicherungen.FirstOrDefault(s => !s.Defekt);
                if (gesund != null) letzter = gesund.Datei;
            }
            if (behalten > 0)
            {
                Directory.CreateDirectory(Papierkorb(stand));
                string name = "Run_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + (g.Stand.Jahr >= 0 ? "_Jahr" + g.Stand.Jahr : "_unlesbar");
                File.Move(letzter, FreierName(Papierkorb(stand), name));
            }
            else File.Delete(letzter);

            if (g.Art == RunArt.Aktiv)
            {
                // Sonst hält der Launcher die Zweitschrift des Spiels für den aktiven Run.
                File.Delete(Path.Combine(stand, "GameSnapshot.json"));
                File.Delete(Path.Combine(stand, "GameSnapshot.backup.json"));
            }
            if (g.Art == RunArt.Quest) File.Delete(Path.ChangeExtension(g.Stand.Datei, ".anfang"));
            if (sicherungen || g.Art == RunArt.Frueher)
                foreach (var s in g.Sicherungen) if (Directory.Exists(s.Ordner)) Directory.Delete(s.Ordner, true);

            if (!Directory.Exists(Papierkorb(stand))) return;
            foreach (string alt in Directory.GetFiles(Papierkorb(stand), "Run_*.json").OrderByDescending(x => x, StringComparer.Ordinal).Skip(behalten))
                File.Delete(alt);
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

        // Löscht den Run, zu dem die gewählte Zeile gehört, nach einer Nachfrage.
        private void RunLoeschen()
        {
            RunGruppe g = null;
            if (_standListe.SelectedItems.Count > 0) _standGruppen.TryGetValue(_standListe.SelectedItems[0], out g);
            if (g == null)
            {
                MessageBox.Show(this, "Bitte zuerst einen Run in der Liste auswählen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (g.Art == RunArt.Match)
            {
                MessageBox.Show(this, "Ein unterbrochenes Mehrspieler-Match lässt sich hier nicht löschen. Das Spiel rechnet es ab, sobald du dort den Mehrspieler öffnest.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (LaeuftWarnung()) return;
            string stand = SpielstandOrdner();
            int behalten = RunAblage.PapierkorbPlaetze(AktuellerSpielordner);
            bool sicherungen;
            if (!LoeschenFragen(g, behalten, out sicherungen) || LaeuftWarnung()) return;
            if (!RunAblage.Unveraendert(g))
            {
                SpielstaendeLaden();
                MessageBox.Show(this, "Dieser Run hat sich inzwischen geändert. Die Liste ist jetzt neu eingelesen, gelöscht wurde nichts.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string fehler = null;
            try { RunAblage.Loeschen(stand, g, sicherungen, behalten); }
            catch (Exception ex) { fehler = ex.Message; }
            SpielstaendeLaden();
            if (fehler != null) MessageBox.Show(this, "Der Run ließ sich nicht vollständig löschen:\n\n" + fehler, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private bool LoeschenFragen(RunGruppe g, int behalten, out bool sicherungen)
        {
            var o = _o;
            Func<int, int> s = v => (int)Math.Round(v * o.Faktor);
            int n = g.Sicherungen.Count;
            string anzahl = n == 1 ? "1 Sicherung" : n + " Sicherungen";
            string folge = g.Art == RunArt.Aktiv ? "Danach gibt es keinen aktiven Run mehr. Geparkte Runs bleiben erhalten."
                : g.Art == RunArt.Frueher ? "Von diesem Run gibt es nur noch " + anzahl + ". Danach steht er nicht mehr in der Liste."
                : "Alle anderen Runs bleiben erhalten.";
            folge += "\n\n" + (behalten > 0
                ? "Der letzte Stand liegt danach noch im Ordner „Runs\\Papierkorb“, bis neuere gelöschte Runs ihn verdrängen (Plätze: " + behalten + ")."
                : "Der Papierkorb für Runs ist abgeschaltet. Das Löschen lässt sich nicht rückgängig machen.");

            using (var f = new Form())
            {
                f.Text = "Run löschen";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowInTaskbar = false;
                f.BackColor = o.Hintergrund;
                f.ForeColor = o.Text;
                f.Font = o.Basis;
                try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
                int breite = s(560);
                var titel = new Label { Text = "Diesen Run wirklich löschen?", Font = o.Ueberschrift, ForeColor = o.Spiel ? o.Akzent : o.Text,
                    Location = new Point(s(18), s(16)), MaximumSize = new Size(breite, 0), AutoSize = true };
                f.Controls.Add(titel);
                var welcher = new Label { Text = g.ArtText + ": " + g.Stand.Kurz(), Location = new Point(s(18), titel.Bottom + s(12)),
                    MaximumSize = new Size(breite, 0), AutoSize = true };
                f.Controls.Add(welcher);
                var info = new Label { Text = folge, Location = new Point(s(18), welcher.Bottom + s(12)), Size = new Size(breite, TextHoehe(folge, o.Basis, breite) + s(6)),
                    ForeColor = o.TextGedimmt };
                f.Controls.Add(info);
                int y = info.Bottom + s(8);

                HakenKasten haken = null;
                if (n > 0 && g.Art != RunArt.Frueher)
                {
                    haken = new HakenKasten { Text = "Auch " + anzahl + " dieses Runs löschen (sonst bleibt er als „Früherer Run“ in der Liste)",
                        Checked = true, Font = o.Basis, ForeColor = o.Text, BackColor = o.Hintergrund,
                        KastenFarbe = o.Flaeche, KastenRand = o.Rand, KastenAnFarbe = o.Flaeche, HakenFarbe = o.Spiel ? o.Akzent : o.Text };
                    haken.Bounds = new Rectangle(new Point(s(18), y), new Size(breite, haken.GetPreferredSize(new Size(breite, 0)).Height));
                    f.Controls.Add(haken);
                    y = haken.Bottom + s(14);
                }
                var ja = new Button { Text = "Run löschen", Font = o.Knopf, DialogResult = DialogResult.OK };
                var nein = new Button { Text = "Abbrechen", Font = o.Knopf, DialogResult = DialogResult.Cancel };
                int x = s(18) + breite;
                foreach (var b in new[] { nein, ja })
                {
                    if (o.Spiel)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.BackColor = o.Flaeche;
                        b.ForeColor = o.Text;
                        b.FlatAppearance.BorderColor = o.Rand;
                        b.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
                        b.Cursor = Cursors.Hand;
                    }
                    b.Size = KnopfMass(b);
                    x -= b.Width;
                    b.Location = new Point(x, y);
                    x -= s(8);
                    f.Controls.Add(b);
                }
                f.CancelButton = nein;
                f.ActiveControl = nein; // Enter löscht nicht aus Versehen
                f.ClientSize = new Size(breite + s(36), nein.Bottom + s(16));
                bool ok = f.ShowDialog(this) == DialogResult.OK;
                sicherungen = haken != null && haken.Checked;
                return ok;
            }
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
