// Gemeinsamer oder eigener Spielstand je Spielversion.
// Standard (so vom Spiel vorgesehen): GOG, Steam und Steam-Demo speichern alle in
// %USERPROFILE%\AppData\LocalLow\SadSocket\9Kings. Auf Wunsch bekommt eine Version einen eigenen
// Ordner (z. B. "9Kings Demo"). Dafür schreibt der Launcher den Ordnernamen nach
// <Spiel>\BepInEx\config\nils.ninekings.spielstandordner.txt, und die kleine Mod
// NineKingsSpielstandOrdner.dll (aus dem Mod-Paket) leitet Application.persistentDataPath dorthin um.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal static class SpielstandAblage
    {
        public const string Datei = "nils.ninekings.spielstandordner.txt";
        public const string ModDll = "NineKingsSpielstandOrdner.dll";
        public const string Gemeinsam = "9Kings";

        public static string Basis
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "Low", "SadSocket"); }
        }

        // Name des eigenen Ordners oder null (= gemeinsamer Spielstand)
        public static string EigenerName(string spiel)
        {
            try
            {
                if (string.IsNullOrEmpty(spiel)) return null;
                string f = Path.Combine(spiel, @"BepInEx\config\" + Datei);
                if (!File.Exists(f)) return null;
                if (!File.Exists(Path.Combine(spiel, @"BepInEx\plugins\" + ModDll))) return null; // ohne Mod wirkt die Datei nicht
                string n = File.ReadAllText(f).Trim();
                return n.Length == 0 || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ? null : n;
            }
            catch { return null; }
        }

        public static string OrdnerFuer(string spiel)
        {
            return Path.Combine(Basis, EigenerName(spiel) ?? Gemeinsam);
        }

        public static string Vorschlag(string quelle)
        {
            if (quelle == "Steam-Demo") return "9Kings Demo";
            if (quelle == "Steam") return "9Kings Steam";
            if (quelle == "GOG") return "9Kings GOG";
            return "9Kings Eigener";
        }

        public static bool HatDaten(string ordner)
        {
            // Auch ein Ordner, in dem nur geparkte Runs liegen, darf nicht ungesichert geleert werden.
            return Directory.Exists(ordner) && (Directory.GetFiles(ordner, "*.json").Length > 0 || RunAblage.HatGeparktes(ordner));
        }

        // Schreibt die Einstellung in den Spielordner (name null = gemeinsam). Wirft UnauthorizedAccessException ohne Rechte.
        public static void Setzen(string spiel, string name)
        {
            string cfg = Path.Combine(spiel, @"BepInEx\config");
            string f = Path.Combine(cfg, Datei);
            if (name == null)
            {
                if (File.Exists(f)) File.Delete(f);
                return;
            }
            string plugins = Path.Combine(spiel, @"BepInEx\plugins");
            string dll = Path.Combine(plugins, ModDll);
            string quelle = Path.Combine(ModInstallation.PaketOrdner, @"BepInEx\plugins\" + ModDll);
            if (!File.Exists(dll))
            {
                if (!File.Exists(quelle)) throw new FileNotFoundException("Die Mod " + ModDll + " fehlt im Mod-Paket des Launchers.");
                Directory.CreateDirectory(plugins);
                File.Copy(quelle, dll, true);
            }
            // Falls sie im Launcher ausgeschaltet wurde: wieder einschalten
            string aus = Path.Combine(spiel, @"BepInEx\plugins_aus\" + ModDll);
            if (File.Exists(aus)) File.Delete(aus);
            Directory.CreateDirectory(cfg);
            File.WriteAllText(f, name, new UTF8Encoding(false));
        }

        // Hilfsmodus mit Administratorrechten: --spielstand "<Spiel>" "<Name>|-"
        public static int AlsAdmin(string spiel, string name)
        {
            try { Setzen(spiel, name == "-" ? null : name); return 0; }
            catch (Exception ex)
            {
                MessageBox.Show("Die Einstellung ließ sich nicht speichern:\n\n" + ex.Message, "9 Kings Mod-Launcher",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }

        public static void OrdnerKopieren(string q, string z)
        {
            Directory.CreateDirectory(z);
            foreach (string f in Directory.GetFiles(q)) File.Copy(f, Path.Combine(z, Path.GetFileName(f)), true);
            foreach (string u in Directory.GetDirectories(q)) OrdnerKopieren(u, Path.Combine(z, Path.GetFileName(u)));
        }
    }

    internal sealed partial class Hauptfenster
    {
        // Automatische Rückfrage beim Wechsel der Spielversion (einmal je Version)
        private bool SpielstandPruefen()
        {
            if (string.IsNullOrEmpty(_spiel) || !ModInstallation.Installiert(_spiel)) return true;
            string q = Quelle;
            if (q == "" || SpielstandAblage.EigenerName(_spiel) != null) return true;
            string vorher = _einst.GespieltMit;
            if (string.IsNullOrEmpty(vorher) || vorher == q) return true;
            if (_einst.SpielstandGefragt.Split(',').Contains(q)) return true;
            if (!SpielstandAblage.HatDaten(Path.Combine(SpielstandAblage.Basis, SpielstandAblage.Gemeinsam))) return true;
            bool ok = SpielstandWahl(vorher);
            _einst.SpielstandGefragt = string.Join(",", _einst.SpielstandGefragt.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Concat(new[] { q }).Distinct().ToArray());
            _einst.Speichern();
            return ok;
        }

        private static string Nominativ(string quelle)
        {
            return quelle == "Steam-Demo" ? "die Steam-Demo" : quelle == "" ? "diese Version" : "die " + quelle + "-Version";
        }

        private static string Anzeige(string quelle)
        {
            return quelle == "Steam-Demo" ? "der Steam-Demo" : quelle == "" ? "dieser Version" : "der " + quelle + "-Version";
        }

        private static string Enthaelt(string runs) { return runs == "" ? "" : " (" + runs + ")"; }

        // Dialog: gemeinsam / eigener Spielstand mit Kopie / eigener Spielstand neu. false = abgebrochen.
        private bool SpielstandWahl(string vorherGespielt)
        {
            if (string.IsNullOrEmpty(_spiel)) return true;
            string q = Quelle;
            string eigen = SpielstandAblage.EigenerName(_spiel);
            string gemeinsam = Path.Combine(SpielstandAblage.Basis, SpielstandAblage.Gemeinsam);
            string vorschlag = eigen ?? SpielstandAblage.Vorschlag(q);
            var o = _o;
            Func<int, int> s = v => (int)Math.Round(v * o.Faktor);
            int wahl = -1;

            using (var f = new Form())
            {
                f.Text = "Spielstände " + Anzeige(q);
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowInTaskbar = false;
                f.BackColor = o.Hintergrund;
                f.ForeColor = o.Text;
                f.Font = o.Basis;
                try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
                int breite = s(640);

                string kopf = vorherGespielt != null
                    ? "Du hast zuletzt mit " + Anzeige(vorherGespielt) + " gespielt und startest jetzt " + Anzeige(q) + "."
                    : "Spielstände " + Anzeige(q);
                var titel = new Label { Text = kopf, Font = o.Ueberschrift, ForeColor = o.Spiel ? o.Akzent : o.Text,
                    Location = new Point(s(18), s(16)), MaximumSize = new Size(breite, 0), AutoSize = true };
                f.Controls.Add(titel);

                string info = "Alle Versionen von 9 Kings (GOG, Steam und Steam-Demo) nutzen standardmäßig denselben Spielstand, "
                    + "so haben es die Entwickler vorgesehen. Fortschritt, Statistik, Stufen der Könige und ein laufender Durchgang "
                    + "werden also zwischen den Versionen übernommen. Die Erfolge (Extras) kommen von GOG bzw. Steam und sind je Plattform getrennt.\n\n"
                    + (eigen == null ? "Zurzeit nutzt " + Nominativ(q) + " den gemeinsamen Spielstand."
                                     : "Zurzeit hat " + Nominativ(q) + " einen eigenen Spielstand (Ordner „" + eigen + "“).")
                    + "\n\n" + RunsModZeile() + ".";
                string runsGemeinsam = RunAblage.RunsText(gemeinsam);
                string runsEigen = eigen == null ? "" : RunAblage.RunsText(Path.Combine(SpielstandAblage.Basis, eigen));
                var text = new Label { Text = info, Location = new Point(s(18), titel.Bottom + s(12)), MaximumSize = new Size(breite, 0), AutoSize = true,
                    ForeColor = o.Text };
                f.Controls.Add(text);
                int y = text.Bottom + s(16);

                var optionen = new List<KeyValuePair<int, string>>();
                if (eigen == null)
                {
                    optionen.Add(new KeyValuePair<int, string>(0, "Gemeinsamen Spielstand nutzen (Standard)\nFortschritt und Statistik werden übernommen" + Enthaelt(runsGemeinsam) + "."));
                    optionen.Add(new KeyValuePair<int, string>(1, "Eigener Spielstand, mit dem jetzigen Stand als Start\nKopie des gemeinsamen Spielstands" + Enthaelt(runsGemeinsam) + ", danach getrennt."));
                    optionen.Add(new KeyValuePair<int, string>(2, "Eigener Spielstand, völliger Neustart\nFortschritt und Statistik beginnen bei null."));
                }
                else
                {
                    optionen.Add(new KeyValuePair<int, string>(3, "Eigenen Spielstand behalten\nOrdner „" + eigen + "“" + Enthaelt(runsEigen) + "."));
                    optionen.Add(new KeyValuePair<int, string>(0, "Zurück zum gemeinsamen Spielstand\nDer eigene Ordner bleibt erhalten" + Enthaelt(runsEigen) + "."));
                }
                foreach (var op in optionen)
                {
                    var kv = op;
                    var b = new Button { Text = kv.Value, TextAlign = ContentAlignment.MiddleLeft, Location = new Point(s(18), y),
                        Size = new Size(breite, s(64)), Padding = new Padding(s(10), 0, 0, 0), Font = o.Knopf };
                    if (o.Spiel)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.BackColor = o.Flaeche;
                        b.ForeColor = o.Text;
                        b.FlatAppearance.BorderColor = kv.Key == 0 || kv.Key == 3 ? o.Akzent : o.Rand;
                        b.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
                        b.Cursor = Cursors.Hand;
                    }
                    b.Click += delegate { wahl = kv.Key; f.DialogResult = DialogResult.OK; };
                    f.Controls.Add(b);
                    y = b.Bottom + s(10);
                }
                var hinweis = new Label { Text = "Eigene Spielstände werden nicht über die Cloud von GOG oder Steam abgeglichen. "
                    + "Ändern lässt sich das jederzeit im Reiter „Spielstände“.", Location = new Point(s(18), y + s(2)),
                    MaximumSize = new Size(breite, 0), AutoSize = true, Font = o.Klein, ForeColor = o.TextGedimmt };
                f.Controls.Add(hinweis);
                f.ClientSize = new Size(breite + s(36), hinweis.Bottom + s(18));
                if (f.ShowDialog(this) != DialogResult.OK) return false;
            }

            if (wahl == 3 || (wahl == 0 && eigen == null))
            {
                RunsModAnbieten(SpielstandAblage.OrdnerFuer(_spiel));
                return true;
            }
            if (SpielLaeuft())
            {
                MessageBox.Show(this, "9 Kings läuft gerade. Beende das Spiel zuerst, dann lässt sich der Spielstand umstellen.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            string name = wahl == 0 ? null : vorschlag;
            string ziel = name == null ? null : Path.Combine(SpielstandAblage.Basis, name);
            try
            {
                if (ziel != null && SpielstandAblage.HatDaten(ziel))
                {
                    // Nichts überschreiben: alten eigenen Stand beiseitelegen
                    Directory.Move(ziel, ziel + "_alt_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                }
                if (wahl == 1 && Directory.Exists(gemeinsam)) SpielstandAblage.OrdnerKopieren(gemeinsam, ziel);
                if (ziel != null) Directory.CreateDirectory(ziel);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Der Spielstand-Ordner ließ sich nicht vorbereiten:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            string fehler = null;
            try { SpielstandAblage.Setzen(_spiel, name); }
            catch (UnauthorizedAccessException)
            {
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath, "--spielstand \"" + _spiel + "\" \"" + (name ?? "-") + "\"");
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi)) { p.WaitForExit(); }
                }
                catch (Win32Exception ex)
                {
                    fehler = ex.NativeErrorCode == 1223 ? "Die Administrator-Abfrage wurde abgebrochen, der Spielstand bleibt wie er war." : ex.Message;
                }
            }
            catch (Exception ex) { fehler = ex.Message; }

            if (fehler != null) MessageBox.Show(this, fehler, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Neuladen();
            SpielstaendeLaden();
            if (fehler == null) RunsModAnbieten(SpielstandAblage.OrdnerFuer(_spiel));
            return fehler == null;
        }
    }
}
