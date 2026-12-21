using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // Eine gefundene Spielinstallation (GOG oder Steam)
    internal sealed class Installation
    {
        public const string GogId = "1875095393";
        public const string SteamId = "2784470";
        public const string DemoId = "3122250";

        public string Quelle;   // "GOG", "Steam" oder "" (unbekannt)
        public string Ordner;

        public string Name { get { return Quelle == "" ? "Unbekannte Version" : Quelle == "Steam-Demo" ? "Steam-Demo" : Quelle == "Paket" ? "Mod-Paket des Launchers" : Quelle + "-Version"; } }

        // Testläufe: --gog <Ordner> / --steam <Ordner> ersetzen die Suche
        internal static string TestGog, TestSteam, TestDemo;

        public static List<Installation> Finden()
        {
            var liste = new List<Installation>();
            if (TestGog != null || TestSteam != null || TestDemo != null)
            {
                if (Gueltig(TestGog)) liste.Add(new Installation { Quelle = "GOG", Ordner = Normal(TestGog) });
                if (Gueltig(TestSteam)) liste.Add(new Installation { Quelle = "Steam", Ordner = Normal(TestSteam) });
                if (Gueltig(TestDemo)) liste.Add(new Installation { Quelle = "Steam-Demo", Ordner = Normal(TestDemo) });
                return liste;
            }
            string gog = GogOrdner();
            if (gog != null) liste.Add(new Installation { Quelle = "GOG", Ordner = gog });
            string steam = SteamOrdner(SteamId, "9 Kings");
            if (steam != null && (gog == null || !string.Equals(gog, steam, StringComparison.OrdinalIgnoreCase)))
                liste.Add(new Installation { Quelle = "Steam", Ordner = steam });
            string demo = SteamOrdner(DemoId, "9 Kings Demo");
            if (demo != null && !liste.Any(i => string.Equals(i.Ordner, demo, StringComparison.OrdinalIgnoreCase)))
                liste.Add(new Installation { Quelle = "Steam-Demo", Ordner = demo });
            return liste;
        }

        private static bool Gueltig(string o)
        {
            try { return !string.IsNullOrEmpty(o) && File.Exists(Path.Combine(o, Dateien.SpielExe)); } catch { return false; }
        }

        private static string Normal(string o) { return Path.GetFullPath(o).TrimEnd('\\'); }

        // GOG: Eintrag von GOG Galaxy in der Registry, sonst die üblichen Ordner
        private static string GogOrdner()
        {
            var kandidaten = new List<string>();
            foreach (var s in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games\" + GogId, @"SOFTWARE\GOG.com\Games\" + GogId })
            {
                try
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(s))
                    {
                        var p = k == null ? null : k.GetValue("path") as string;
                        if (!string.IsNullOrEmpty(p)) kandidaten.Add(p);
                    }
                }
                catch { }
            }
            kandidaten.Add(@"C:\Program Files (x86)\GOG Galaxy\Games\9 Kings");
            kandidaten.Add(@"C:\Program Files\GOG Galaxy\Games\9 Kings");
            kandidaten.Add(@"C:\GOG Games\9 Kings");
            foreach (var k in kandidaten) if (Gueltig(k)) return Normal(k);
            return null;
        }

        // Steam: alle Bibliotheken aus libraryfolders.vdf, darin appmanifest_2784470.acf
        public static string SteamPfad()
        {
            foreach (var wurzel in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
            {
                foreach (var s in new[] { @"Software\Valve\Steam", @"SOFTWARE\WOW6432Node\Valve\Steam" })
                {
                    try
                    {
                        using (var k = wurzel.OpenSubKey(s))
                        {
                            if (k == null) continue;
                            var p = (k.GetValue("SteamPath") ?? k.GetValue("InstallPath")) as string;
                            if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return Path.GetFullPath(p.Replace('/', '\\'));
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private static string SteamOrdner(string appId, string standardOrdner)
        {
            string steam = SteamPfad();
            if (steam == null) return null;
            var bibliotheken = new List<string> { steam };
            try
            {
                string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\""))
                        bibliotheken.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
            }
            catch { }
            foreach (var b in bibliotheken.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    string apps = Path.Combine(b, "steamapps");
                    string acf = Path.Combine(apps, "appmanifest_" + appId + ".acf");
                    string dir = standardOrdner;
                    if (File.Exists(acf))
                    {
                        var m = Regex.Match(File.ReadAllText(acf), "\"installdir\"\\s*\"([^\"]+)\"");
                        if (m.Success) dir = m.Groups[1].Value;
                    }
                    string ordner = Path.Combine(Path.Combine(apps, "common"), dir);
                    if (Gueltig(ordner)) return Normal(ordner);
                }
                catch { }
            }
            return null;
        }

        // Herkunft eines beliebigen Spielordners erkennen
        public static string QuelleVon(string ordner)
        {
            if (string.IsNullOrEmpty(ordner)) return "";
            try
            {
                if (Directory.GetFiles(ordner, "goggame-*.info").Length > 0) return "GOG";
                bool steamOrdner = ordner.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase) >= 0;
                if ((steamOrdner || File.Exists(Path.Combine(ordner, "steam_appid.txt")))
                    && (Path.GetFileName(ordner).IndexOf("Demo", StringComparison.OrdinalIgnoreCase) >= 0
                        || (File.Exists(Path.Combine(ordner, "steam_appid.txt")) && File.ReadAllText(Path.Combine(ordner, "steam_appid.txt")).Trim() == DemoId)))
                    return "Steam-Demo";
                if (steamOrdner
                    || File.Exists(Path.Combine(ordner, "steam_appid.txt"))
                    || File.Exists(Path.Combine(ordner, @"9Kings_Data\Plugins\x86_64\steam_api64.dll")))
                    return "Steam";
            }
            catch { }
            return "";
        }
    }

    internal sealed partial class Hauptfenster
    {
        private List<Installation> _installationen = new List<Installation>();
        private readonly Button _versionKnopf = new Button();
        private readonly Label _kiInfo = new Label { Text = "Erstellt mit Hilfe von KI (Claude)", AutoSize = true };

        private string Quelle { get { return Installation.QuelleVon(_spiel); } }

        // Welche Installation laden? Bei GOG und Steam gleichzeitig wird gefragt (außer die Wahl wurde gemerkt).
        private string InstallationWaehlen()
        {
            _installationen = Installation.Finden();
            if (_installationen.Count == 0) return null;
            // Ein von Hand gewählter, eigener Ordner geht vor
            string eigen = Installation.TestGog != null || Installation.TestSteam != null || Installation.TestDemo != null ? null : _einst.Spielordner;
            if (!string.IsNullOrEmpty(eigen) && File.Exists(Path.Combine(eigen, Dateien.SpielExe))
                && !_installationen.Any(i => string.Equals(i.Ordner, eigen.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                return eigen.TrimEnd('\\');
            if (_installationen.Count == 1) return _installationen[0].Ordner;

            var gemerkt = _installationen.FirstOrDefault(i => string.Equals(i.Quelle, _einst.Version, StringComparison.OrdinalIgnoreCase));
            if (gemerkt != null) return gemerkt.Ordner;
            var wahl = VersionAbfragen(null);
            return (wahl ?? _installationen[0]).Ordner;
        }

        // Kleines Auswahlfenster im Stil des Launchers
        private Installation VersionAbfragen(IWin32Window besitzer)
        {
            var o = _o ?? Optik.Erzeugen(_einst.SpielOptik, _einst.SpielOptik ? Spielschrift.Familie(_installationen[0].Ordner) : null, SchriftFaktor());
            Func<float, int> s = w => (int)Math.Round(w * o.Faktor);
            Installation ergebnis = null;
            using (var f = new Form())
            {
                f.Text = "9 Kings – Version wählen";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.StartPosition = besitzer == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                f.BackColor = o.Hintergrund;
                f.ForeColor = o.Text;
                f.Font = o.Basis;
                f.ShowInTaskbar = besitzer == null;
                try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

                string frage = _installationen.Count >= 2 ? "9 Kings ist mehrfach installiert. Welche Version soll der Launcher laden?"
                    : _installationen.Count == 1 ? "Gefunden wurde diese Version von 9 Kings." : "Es wurde keine Installation von 9 Kings gefunden.";
                var titel = new Label { Text = frage, AutoSize = true, Font = o.Ueberschrift,
                    ForeColor = o.Spiel ? o.Akzent : o.Text, Location = new Point(s(18), s(16)) };
                f.Controls.Add(titel);
                int y = titel.Bottom + s(16);
                int breite = Math.Max(s(560), titel.PreferredWidth + s(4));
                foreach (var inst in _installationen)
                {
                    var i = inst;
                    bool geladen = besitzer != null && string.Equals(i.Ordner, _spiel, StringComparison.OrdinalIgnoreCase);
                    var b = new Button { Text = i.Name + (geladen ? "   (gerade geladen)" : "") + "\n" + i.Ordner, TextAlign = ContentAlignment.MiddleLeft, Location = new Point(s(18), y),
                        Size = new Size(breite, s(70)), Padding = new Padding(s(10), 0, 0, 0) };
                    if (o.Spiel)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.BackColor = o.Flaeche;
                        b.ForeColor = o.Text;
                        b.FlatAppearance.BorderColor = o.Rand;
                        b.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
                        b.Cursor = Cursors.Hand;
                    }
                    b.Font = o.Knopf;
                    b.Click += delegate { ergebnis = i; f.DialogResult = DialogResult.OK; };
                    f.Controls.Add(b);
                    y = b.Bottom + s(10);
                }
                var anderer = new Button { Text = "Anderen Ordner wählen …", AutoSize = true, Location = new Point(s(18), y), Font = o.Knopf };
                if (o.Spiel)
                {
                    anderer.FlatStyle = FlatStyle.Flat;
                    anderer.BackColor = o.Flaeche;
                    anderer.ForeColor = o.Text;
                    anderer.FlatAppearance.BorderColor = o.Rand;
                    anderer.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
                    anderer.Cursor = Cursors.Hand;
                }
                anderer.Click += delegate { _anderenOrdner = true; f.DialogResult = DialogResult.Cancel; };
                if (besitzer != null)
                {
                    f.Controls.Add(anderer);
                    y = anderer.Top + anderer.PreferredSize.Height + s(10);
                }
                var merken = new CheckBox { Text = "Auswahl merken (ändern geht jederzeit oben über „Version“)", AutoSize = true,
                    Visible = _installationen.Count >= 2,
                    Location = new Point(s(18), y + s(4)), ForeColor = o.Spiel ? o.Text : SystemColors.ControlText, Font = o.Basis };
                if (o.Spiel) { merken.FlatStyle = FlatStyle.Flat; merken.FlatAppearance.BorderColor = o.Rand; }
                f.Controls.Add(merken);
                f.ClientSize = new Size(breite + s(36), (_installationen.Count >= 2 ? merken.Top + merken.PreferredSize.Height : y) + s(18));

                if ((besitzer == null ? f.ShowDialog() : f.ShowDialog(besitzer)) == DialogResult.OK && ergebnis != null)
                {
                    _einst.Version = merken.Checked ? ergebnis.Quelle : "Fragen";
                    _einst.Speichern();
                }
            }
            return ergebnis;
        }

        private bool _anderenOrdner;

        private void VersionWechseln()
        {
            _installationen = Installation.Finden();
            _anderenOrdner = false;
            var wahl = VersionAbfragen(this);
            if (_anderenOrdner) { SpielordnerWaehlen(); return; }
            if (wahl == null || string.Equals(wahl.Ordner, _spiel, StringComparison.OrdinalIgnoreCase)) return;
            if (OffeneAenderungen() > 0 && MessageBox.Show(this, "Nicht übernommene Änderungen gehen beim Wechsel verloren. Trotzdem wechseln?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _spiel = wahl.Ordner;
            Neuladen();
            PlattformTexte();
            Anordnen();
        }

        // Beschriftungen passend zu GOG oder Steam
        private void PlattformTexte()
        {
            string q = Quelle;
            _versionKnopf.Text = "Version: " + (q == "" ? "wählen" : q) + " …";
            if (q == "Steam") _galaxy.Text = "Über Steam starten (Erfolge und Steam-Cloud-Speicherstände)";
            else if (q == "Steam-Demo") _galaxy.Text = "Über Steam starten";
            else _galaxy.Text = "Über GOG Galaxy starten (Erfolge und GOG-Cloud-Speicherstände)";
            _galaxy.Visible = q != "";
            if (_o != null)
            {
                string zusatz = q == "" ? "" : " (" + q + ")";
                _start.Text = (_o.Spiel ? "Spiel starten" : "▶  Spiel starten") + zusatz;
            }
            if (!string.IsNullOrEmpty(_spiel)) _ordnerLabel.Text = (q == "" ? "" : q == "Steam-Demo" ? "Steam-Demo: " : q + "-Version: ") + _spiel;
        }

        private string UeberSteamStarten()
        {
            try
            {
                var psi = new ProcessStartInfo("steam://rungameid/" + (Quelle == "Steam-Demo" ? Installation.DemoId : Installation.SteamId));
                psi.UseShellExecute = true;
                Process.Start(psi);
                return null;
            }
            catch (Exception ex)
            {
                return "Steam ließ sich nicht starten:\n" + ex.Message;
            }
        }
    }
}
