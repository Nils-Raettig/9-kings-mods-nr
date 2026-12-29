using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("9 Kings Mod-Launcher")]
[assembly: System.Reflection.AssemblyProduct("9 Kings Mod-Launcher")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.29.1.0")]

namespace NineKingsLauncher
{
    internal sealed class ModEintrag
    {
        public string RelPfad;      // z.B. "NineKingsAblage.dll" oder "Unterordner\X.dll"
        public bool Aktiv;          // liegt gerade in BepInEx\plugins
        public bool Gewuenscht;     // Haken im Launcher
        public bool NichtInDemo;    // geht in der Steam-Demo nicht (dort gesperrt und grau)
        public string Version;

        public string Schluessel { get { return Path.GetFileNameWithoutExtension(RelPfad); } }

        public ModBeschreibung Info
        {
            get
            {
                ModBeschreibung b;
                if (Beschreibungen.Bekannt.TryGetValue(Schluessel, out b)) return b;
                // Spielstand-Sicherung: Dateiname kann je nach Fassung abweichen
                if (Schluessel.IndexOf("Sicherung", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    Schluessel.IndexOf("Backup", StringComparison.OrdinalIgnoreCase) >= 0)
                    return Beschreibungen.Bekannt["NineKingsSicherung"];
                return null;
            }
        }

        public string Anzeigename
        {
            get
            {
                ModBeschreibung b = Info;
                return b != null ? b.Name : Schluessel;
            }
        }

        public string Kurztext
        {
            get
            {
                ModBeschreibung b = Info;
                if (b != null) return b.Kurz;
                return "Für diese Mod ist im Launcher keine Erklärung hinterlegt.";
            }
        }

        public string Langtext
        {
            get
            {
                ModBeschreibung b = Info;
                if (b != null) return b.Lang;
                return "Für diese Mod ist im Launcher keine Erklärung hinterlegt. Schau in die Anleitung, die zur Mod gehört.";
            }
        }
    }

    internal static class Dateien
    {
        public const string SpielExe = "9Kings.exe";
        public const string AusOrdnerName = "plugins_aus";

        public static string PluginsOrdner(string spiel) { return Path.Combine(spiel, "BepInEx", "plugins"); }
        public static string AusOrdner(string spiel) { return Path.Combine(spiel, "BepInEx", AusOrdnerName); }

        public static List<ModEintrag> Einlesen(string spiel)
        {
            var liste = new Dictionary<string, ModEintrag>(StringComparer.OrdinalIgnoreCase);
            Sammeln(PluginsOrdner(spiel), true, liste);
            Sammeln(AusOrdner(spiel), false, liste);
            if (Installation.QuelleVon(spiel) == "Steam-Demo")
            {
                // Mods, die in der Demo nicht funktionieren: immer zeigen, aber gesperrt und ausgeschaltet
                foreach (string dll in ModInstallation.NichtInDemo)
                {
                    ModEintrag e;
                    if (!liste.TryGetValue(dll, out e))
                    {
                        e = new ModEintrag { RelPfad = dll, Aktiv = false, Version = "" };
                        liste[dll] = e;
                    }
                    e.NichtInDemo = true;
                    e.Gewuenscht = false;
                }
            }
            return liste.Values.OrderBy(m => m.Anzeigename, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static void Sammeln(string ordner, bool aktiv, Dictionary<string, ModEintrag> liste)
        {
            if (!Directory.Exists(ordner)) return;
            foreach (string datei in Directory.GetFiles(ordner, "*.dll", SearchOption.AllDirectories))
            {
                // "*.dll" findet unter Windows auch ".dllxyz", deshalb genau prüfen.
                if (!string.Equals(Path.GetExtension(datei), ".dll", StringComparison.OrdinalIgnoreCase)) continue;
                string rel = datei.Substring(ordner.Length).TrimStart('\\', '/');
                if (string.Equals(Path.GetFileName(datei), SpielstandAblage.ModDll, StringComparison.OrdinalIgnoreCase)) continue; // Hilfs-Mod, steuert der Reiter Spielstände
                if (liste.ContainsKey(rel)) continue; // liegt schon aktiv vor, aktive Kopie gilt
                var e = new ModEintrag();
                e.RelPfad = rel;
                e.Aktiv = aktiv;
                e.Gewuenscht = aktiv;
                e.Version = VersionLesen(datei);
                liste[rel] = e;
            }
        }

        private static string VersionLesen(string datei)
        {
            string p = PluginVersion(datei);
            if (p.Length > 0) return p;
            try
            {
                var v = FileVersionInfo.GetVersionInfo(datei);
                string s = v.ProductVersion;
                if (string.IsNullOrEmpty(s)) s = v.FileVersion;
                if (string.IsNullOrEmpty(s)) return "";
                int plus = s.IndexOf('+');
                if (plus > 0) s = s.Substring(0, plus);
                return s.Trim() == "0.0.0.0" ? "" : s.Trim();
            }
            catch { return ""; }
        }

        // Version aus [BepInPlugin(guid, name, version)], also die, die BepInEx beim Laden ins Log schreibt.
        // Die Datei wird nur gelesen, nicht als Assembly geladen, damit sie nicht gesperrt bleibt.
        internal static string PluginVersion(string datei)
        {
            try
            {
                byte[] d = File.ReadAllBytes(datei);
                for (int i = 0; i + 8 < d.Length; i++)
                {
                    if (d[i] != 1 || d[i + 1] != 0) continue; // Kennung eines Attribut-Blobs
                    int p = i + 2;
                    string guid = SerString(d, ref p);
                    if (guid == null || guid.Length < 4 || guid.IndexOf('.') < 0 || guid.IndexOf(' ') >= 0) continue;
                    if (SerString(d, ref p) == null) continue;
                    string ver = SerString(d, ref p);
                    if (ver != null && IstVersion(ver)) return ver;
                }
            }
            catch { }
            return "";
        }

        private static readonly UTF8Encoding StrengUtf8 = new UTF8Encoding(false, true);

        private static string SerString(byte[] d, ref int p)
        {
            if (p >= d.Length) return null;
            int n = d[p];
            if (n == 0 || n >= 0x80 || p + 1 + n > d.Length) return null;
            string s;
            try { s = StrengUtf8.GetString(d, p + 1, n); }
            catch { return null; }
            foreach (char c in s) if (char.IsControl(c)) return null;
            p += 1 + n;
            return s;
        }

        private static bool IstVersion(string s)
        {
            string[] teile = s.Split('.');
            if (teile.Length < 2 || teile.Length > 4) return false;
            foreach (string t in teile)
            {
                if (t.Length == 0 || t.Length > 5) return false;
                foreach (char c in t) if (c < '0' || c > '9') return false;
            }
            return true;
        }

        // Einschalten: aus plugins_aus nach plugins. Ausschalten: umgekehrt.
        public static void Umschalten(string spiel, string rel, bool einschalten)
        {
            string von = Path.Combine(einschalten ? AusOrdner(spiel) : PluginsOrdner(spiel), rel);
            string nach = Path.Combine(einschalten ? PluginsOrdner(spiel) : AusOrdner(spiel), rel);
            if (!File.Exists(von)) return;
            string ziel = Path.GetDirectoryName(nach);
            if (!Directory.Exists(ziel)) Directory.CreateDirectory(ziel);
            if (File.Exists(nach))
            {
                if (einschalten)
                {
                    // Im plugins-Ordner liegt schon eine Fassung: die gilt, die abgelegte Kopie wird entfernt.
                    File.Delete(von);
                    return;
                }
                File.Delete(nach);
            }
            File.Move(von, nach);
        }
    }

    internal sealed class Einstellungen
    {
        public string Spielordner = "";
        public bool NachStartSchliessen = true;
        public bool MausErklaerung = true;
        public bool SpielOptik = true;
        public int SchriftStufe = 0;
        public bool UeberGalaxy = true;
        public string Version = "Fragen";
        public string GespieltMit = "";
        public string SpielstandGefragt = "";
        public static bool NurLesen;      // Testläufe schreiben nichts in launcher.ini
        public static bool? OptikVorgabe; // nur für Testläufe
        public static int? StufeVorgabe;  // nur für Testläufe

        private static string Datei
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher.ini"); }
        }

        public static Einstellungen Laden()
        {
            var e = new Einstellungen();
            try
            {
                if (!File.Exists(Datei)) return e;
                foreach (string zeile in File.ReadAllLines(Datei, Encoding.UTF8))
                {
                    int i = zeile.IndexOf('=');
                    if (i <= 0) continue;
                    string k = zeile.Substring(0, i).Trim();
                    string v = zeile.Substring(i + 1).Trim();
                    if (k == "Spielordner") e.Spielordner = v;
                    else if (k == "NachStartSchliessen") e.NachStartSchliessen = v.ToLowerInvariant() != "false";
                    else if (k == "MausErklaerung") e.MausErklaerung = v.ToLowerInvariant() != "false";
                    else if (k == "Optik") e.SpielOptik = v.ToLowerInvariant() != "schlicht";
                    else if (k == "SchriftStufe") int.TryParse(v, out e.SchriftStufe);
                    else if (k == "Start") e.UeberGalaxy = v.ToLowerInvariant() != "direkt";
                    else if (k == "Version") e.Version = v;
                    else if (k == "GespieltMit") e.GespieltMit = v;
                    else if (k == "SpielstandGefragt") e.SpielstandGefragt = v;
                }
            }
            catch { }
            return e;
        }

        public void Speichern()
        {
            if (NurLesen) return;
            try
            {
                File.WriteAllLines(Datei, new[]
                {
                    "Spielordner=" + Spielordner,
                    "NachStartSchliessen=" + (NachStartSchliessen ? "true" : "false"),
                    "MausErklaerung=" + (MausErklaerung ? "true" : "false"),
                    "Optik=" + (SpielOptik ? "Spiel" : "Schlicht"),
                    "SchriftStufe=" + SchriftStufe,
                    "Start=" + (UeberGalaxy ? "Plattform" : "Direkt"),
                    "Version=" + Version,
                    "GespieltMit=" + GespieltMit,
                    "SpielstandGefragt=" + SpielstandGefragt
                }, Encoding.UTF8);
            }
            catch { }
        }
    }

    internal static class Programm
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Hilfsmodus mit Administratorrechten: --anwenden "<Spielordner>" +rel -rel ...
            if (args.Length >= 2 && args[0] == "--anwenden")
                return Anwenden(args[1], args.Skip(2).ToArray());
            if (args.Length >= 3 && args[0] == "--spielstand")
                return SpielstandAblage.AlsAdmin(args[1], args[2]);
            if (args.Length >= 2 && args[0] == "--runsmod")
                return RunAblage.AlsAdmin(args[1]);
            if (args.Length >= 3 && args[0] == "--installieren")
                return ModInstallation.AlsAdmin(args[1], args[2], false, args.Length > 3 ? args[3] : null);
            if (args.Length >= 3 && args[0] == "--neuinstallieren")
                return ModInstallation.AlsAdmin(args[1], args[2], true, args.Length > 3 ? args[3] : null);

            string bild = null;
            int bildTab = 0;
            string ordner = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--bild" && i + 1 < args.Length) bild = args[++i];
                else if (args[i] == "--tab" && i + 1 < args.Length) int.TryParse(args[++i], out bildTab);
                else if (args[i] == "--spielstaende" && i + 1 < args.Length) Hauptfenster.SpielstandVorgabe = args[++i];
                else if (args[i] == "--gog" && i + 1 < args.Length) Installation.TestGog = args[++i];
                else if (args[i] == "--steam" && i + 1 < args.Length) Installation.TestSteam = args[++i];
                else if (args[i] == "--demo" && i + 1 < args.Length) Installation.TestDemo = args[++i];
                else if (args[i] == "--spielordner" && i + 1 < args.Length) ordner = args[++i];
                else if (args[i] == "--schlicht") Einstellungen.OptikVorgabe = false;
                else if (args[i] == "--spieloptik") Einstellungen.OptikVorgabe = true;
                else if (args[i] == "--schriftstufe" && i + 1 < args.Length) { int st; if (int.TryParse(args[++i], out st)) Einstellungen.StufeVorgabe = st; }
                else if (args[i] == "--erststart-test" && i + 1 < args.Length) { int z; if (int.TryParse(args[++i], out z)) ErsterStartFenster.TestZeilen = z; }
                else if (args[i] == "--bildfaktor" && i + 1 < args.Length) { float bf; if (float.TryParse(args[++i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out bf)) Hauptfenster.BildFaktor = bf; }
                else if (args[i] == "--breite" && i + 1 < args.Length) { int b; if (int.TryParse(args[++i], out b)) Hauptfenster.BreiteVorgabe = b; }
            }
            if (bild != null || ordner != null || Installation.TestGog != null || Installation.TestSteam != null || Installation.TestDemo != null) Einstellungen.NurLesen = true;

            if (bild != null) Hauptfenster.KeinInstallAngebot = true;
            var form = new Hauptfenster(ordner);
            if (ErsterStartFenster.TestZeilen > 0) form.Shown += delegate { form.ErsterStartTest(); };
            if (bild != null)
            {
                form.Shown += delegate
                {
                    form.BildSpeichern(bild, bildTab);
                    form.Close();
                };
            }
            Application.Run(form);
            return 0;
        }

        private static int Anwenden(string spiel, string[] auftraege)
        {
            var fehler = new StringBuilder();
            foreach (string a in auftraege)
            {
                if (a.Length < 2) continue;
                bool an = a[0] == '+';
                string rel = a.Substring(1);
                try { Dateien.Umschalten(spiel, rel, an); }
                catch (Exception ex) { fehler.AppendLine(rel + ": " + ex.Message); }
            }
            try { ModInstallation.SchnellstartEinstellen(spiel); } catch { }
            if (fehler.Length > 0)
            {
                MessageBox.Show("Nicht alle Mods ließen sich umschalten:\n\n" + fehler, "9 Kings Mod-Launcher",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
            return 0;
        }
    }

    internal sealed partial class Hauptfenster : Form
    {
        private readonly Panel _kopf = new Panel();
        private readonly Panel _fuss = new Panel();
        private readonly Panel _tabLeiste = new Panel();
        private readonly Panel _hinweis = new Panel();
        private readonly FlowLayoutPanel _knoepfeLeiste = new FlowLayoutPanel();
        private readonly Panel _listeRahmen = new Panel();
        private readonly Panel _alleRahmen = new Panel();
        private readonly Panel _spaltenKopf = new Panel();
        private readonly Label _titel = new Label();
        private readonly Label _hinweisText = new Label();
        private readonly PictureBox _logo = new PictureBox();
        private readonly Button _optikKnopf = new Button();
        private readonly Button _ordnerKnopf = new Button();
        private readonly HakenKasten _galaxy = new HakenKasten();
        private readonly Button _schriftMinus = new Button();
        private readonly Button _schriftPlus = new Button();
        private readonly List<Button> _alleKnoepfe = new List<Button>();
        private Button[] _reiterKnoepfe = new Button[0];
        private string _tipText;
        private readonly Einstellungen _einst;
        private string _spiel;
        private List<ModEintrag> _mods = new List<ModEintrag>();
        private bool _fuellt;

        private readonly Seiten _tabs = new Seiten();
        private readonly ListView _liste = new GlattListe();
        private readonly HakenKasten _mausTip = new HakenKasten();
        private readonly RichTextBox _alle = new RichTextBox();
        private readonly Label _status = new Label();
        private readonly Label _ordnerLabel = new Label();
        private readonly Button _start = new Button();
        private readonly Button _uebernehmen = new Button();
        private readonly HakenKasten _schliessen = new HakenKasten();
        private readonly ToolTip _tip = new ToolTip();
        private ListViewItem _tipItem;
        private FileSystemWatcher _modWache;
        private string _modWacheOrdner;
        private readonly System.Windows.Forms.Timer _abgleichUhr = new System.Windows.Forms.Timer { Interval = 700 };

        public Hauptfenster(string ordnerVorgabe)
        {
            _einst = Einstellungen.Laden();
            if (Einstellungen.OptikVorgabe.HasValue) _einst.SpielOptik = Einstellungen.OptikVorgabe.Value;
            if (Einstellungen.StufeVorgabe.HasValue) _einst.SchriftStufe = Einstellungen.StufeVorgabe.Value;

            Text = "9 Kings Mod-Launcher";
            ClientSize = new Size(860, 600);
            MinimumSize = new Size(640, 460);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.75f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _tip.AutoPopDelay = 30000;
            _tip.InitialDelay = 300;
            _tip.ReshowDelay = 100;
            _tip.ToolTipTitle = "";
            _tip.Popup += TipGroesse;
            _tip.Draw += TipZeichnen;

            AufbauOben();
            AufbauTabs();
            AufbauUnten();

            _spiel = SpielordnerFinden(ordnerVorgabe);
            OptikAnwenden();
            // Gespeicherte Schriftstufe zu groß für diesen Bildschirm: so weit verkleinern, bis alles passt
            while (!InhaltPasst() && _einst.SchriftStufe > -5) { _einst.SchriftStufe--; _groesseGesetzt = false; OptikAnwenden(); }
            Neuladen();

            // Mod-Check: Liste mit den Dateien abgleichen, wenn sich in plugins/plugins_aus etwas ändert
            // oder das Fenster wieder in den Vordergrund kommt (Versionen nachtragen, fehlende Mods entfernen).
            _abgleichUhr.Tick += delegate { _abgleichUhr.Stop(); ListeAbgleichen(); };
            Activated += delegate { ListeAbgleichen(); SpielstaendeAbgleichen(); };
            FormClosed += delegate
            {
                _abgleichUhr.Stop();
                if (_modWache != null) { _modWache.EnableRaisingEvents = false; _modWache.Dispose(); _modWache = null; }
            };
        }

        // ---------- Aufbau ----------

        private void AufbauOben()
        {
            var kopf = _kopf;
            kopf.Dock = DockStyle.Top;
            kopf.Height = 72;
            kopf.Width = ClientSize.Width;

            _logo.SizeMode = PictureBoxSizeMode.Zoom;
            _logo.Size = new Size(52, 52);
            _logo.Location = new Point(14, 10);
            try
            {
                using (var ico = new Icon(Icon.ExtractAssociatedIcon(Application.ExecutablePath), 256, 256))
                    _logo.Image = ico.ToBitmap();
            }
            catch { }

            _titel.Text = "9 Kings Mod-Launcher";
            _titel.AutoSize = true;
            _titel.Location = new Point(12, 6);
            _ordnerLabel.AutoSize = true;
            _ordnerLabel.Location = new Point(15, 44);

            var ordnerKnopf = _ordnerKnopf;
            ordnerKnopf.Text = "Spielordner …";
            ordnerKnopf.AutoSize = true;
            ordnerKnopf.Click += delegate { SpielordnerWaehlen(); };

            _schriftMinus.Text = "Schrift -";
            _schriftMinus.AutoSize = true;
            _schriftMinus.Click += delegate { SchriftAendern(-1); };
            _schriftPlus.Text = "Schrift +";
            _schriftPlus.AutoSize = true;
            _schriftPlus.Click += delegate { SchriftAendern(1); };
            _alleKnoepfe.Add(_schriftMinus);
            _alleKnoepfe.Add(_schriftPlus);

            _optikKnopf.AutoSize = true;
            _optikKnopf.Click += delegate
            {
                _einst.SpielOptik = !_einst.SpielOptik;
                _einst.Speichern();
                OptikAnwenden();
            };
            _alleKnoepfe.Add(ordnerKnopf);
            _alleKnoepfe.Add(_optikKnopf);

            kopf.Controls.Add(_logo);
            kopf.Controls.Add(_titel);
            kopf.Controls.Add(_ordnerLabel);
            kopf.Controls.Add(_optikKnopf);
            kopf.Controls.Add(ordnerKnopf);
            kopf.Controls.Add(_schriftMinus);
            _versionKnopf.Text = "Version …";
            _versionKnopf.AutoSize = true;
            _versionKnopf.Click += delegate { VersionWechseln(); };
            _alleKnoepfe.Add(_versionKnopf);
            kopf.Controls.Add(_versionKnopf);
            kopf.Controls.Add(_schriftPlus);
            kopf.Resize += delegate { Anordnen(); };
            Controls.Add(kopf);
        }

        private void AufbauTabs()
        {
            _tabs.Dock = DockStyle.Fill;

            // Tab 1: Mods mit Haken
            var tabMods = new Panel { Padding = new Padding(14, 6, 14, 6) };
            // Eigene Reiter-Knöpfe für die Spiel-Optik
            _tabLeiste.Dock = DockStyle.Top;
            _tabLeiste.Height = 46;
            _tabLeiste.Padding = new Padding(14, 8, 14, 0);
            var reiterMods = new Button { Text = "Mods", Size = new Size(150, 38), Location = new Point(14, 8) };
            var reiterErkl = new Button { Text = "Ausführliche Erklärungen", Size = new Size(190, 38), Location = new Point(170, 8) };
            reiterMods.Click += delegate { _tabs.SelectedIndex = 0; };
            reiterErkl.Click += delegate { _tabs.SelectedIndex = 1; };
            var reiterStand = new Button { Text = "Spielstände" };
            reiterStand.Click += delegate { _tabs.SelectedIndex = 2; };
            _reiterKnoepfe = new[] { reiterMods, reiterErkl, reiterStand };
            _tabLeiste.Controls.Add(reiterStand);
            _tabLeiste.Controls.Add(reiterMods);
            _tabLeiste.Controls.Add(reiterErkl);
            Controls.Add(_tabLeiste);
            _tabLeiste.BringToFront();
            _tabs.SelectedIndexChanged += delegate { ReiterKnoepfeFaerben(); if (_tabs.SelectedIndex == 2) SpielstaendeLaden(); };

            var hinweis = _hinweis;
            hinweis.Dock = DockStyle.Top;
            hinweis.Height = 34;
            var hinweisText = _hinweisText;
            hinweisText.Text = "Haken gesetzt = die Mod wird beim nächsten Spielstart geladen.";
            hinweisText.Dock = DockStyle.Fill;
            hinweisText.TextAlign = ContentAlignment.MiddleLeft;
            _mausTip.Text = "Kurze Erklärungen beim Überfahren mit der Maus zeigen";
            _mausTip.AutoSize = true;
            _mausTip.Dock = DockStyle.Right;
            _mausTip.Checked = _einst.MausErklaerung;
            _mausTip.CheckedChanged += delegate
            {
                _einst.MausErklaerung = _mausTip.Checked;
                _einst.Speichern();
                if (!_mausTip.Checked) TipWeg();
            };
            hinweis.Controls.Add(hinweisText);
            hinweis.Controls.Add(_mausTip);

            _liste.Dock = DockStyle.Fill;
            _liste.View = View.Details;
            _liste.CheckBoxes = true;
            _liste.FullRowSelect = true;
            _liste.MultiSelect = false;
            _liste.HideSelection = false;
            _liste.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _liste.Columns.Add("Mod", 250);
            _liste.Columns.Add("Version", 90);
            _liste.Columns.Add("Status", 150);
            _liste.Columns.Add("Datei", 260);
            _liste.ItemChecked += ListeHaken;
            _liste.MouseDown += ListeKlick;
            _liste.KeyDown += ListeTaste;
            _liste.MouseMove += ListeMaus;
            _liste.MouseLeave += delegate { TipWeg(); };
            _liste.DrawColumnHeader += ListeKopfZeichnen;
            _liste.Resize += delegate { LetzteSpalteFuellen(); };
            _liste.DrawItem += ListeEintragZeichnen;
            _liste.DrawSubItem += ListeSpalteZeichnen;
            _listeRahmen.Dock = DockStyle.Fill;
            _listeRahmen.Controls.Add(_liste);
            // Eigene Spaltenköpfe für die Spiel-Optik (der Windows-Kopf lässt sich nicht zuverlässig einfärben)
            _spaltenKopf.Dock = DockStyle.Top;
            _spaltenKopf.Height = 30;
            _spaltenKopf.Paint += SpaltenKopfZeichnen;
            _listeRahmen.Controls.Add(_spaltenKopf);
            _liste.ColumnWidthChanged += delegate { _spaltenKopf.Invalidate(); };

            var knoepfe = _knoepfeLeiste;
            knoepfe.Dock = DockStyle.Bottom;
            knoepfe.Height = 46;
            knoepfe.Padding = new Padding(0, 8, 0, 0);
            var alleAn = new Button { Text = "Alle an", AutoSize = true };
            alleAn.Click += delegate { AlleSetzen(true); };
            var alleAus = new Button { Text = "Alle aus", AutoSize = true };
            alleAus.Click += delegate { AlleSetzen(false); };
            var neu = new Button { Text = "Neu einlesen", AutoSize = true };
            neu.Click += delegate { Neuladen(); };
            var ordner = new Button { Text = "Plugins-Ordner öffnen", AutoSize = true };
            ordner.Click += delegate { OrdnerOeffnen(Dateien.PluginsOrdner(_spiel)); };
            var log = new Button { Text = "Log öffnen", AutoSize = true };
            log.Click += delegate { DateiOeffnen(Path.Combine(_spiel, "BepInEx", "LogOutput.log")); };
            var konfig = new Button { Text = "Konfig-Ordner öffnen", AutoSize = true };
            konfig.Click += delegate { OrdnerOeffnen(Path.Combine(_spiel, "BepInEx", "config")); };
            _neuInstallKnopf.Text = "Mods neu installieren …";
            _neuInstallKnopf.Click += delegate { NeuInstallierenFragen(); };
            knoepfe.Controls.AddRange(new Control[] { alleAn, alleAus, neu, ordner, konfig, log, _neuInstallKnopf });
            _alleKnoepfe.AddRange(new[] { alleAn, alleAus, neu, ordner, konfig, log, _neuInstallKnopf });

            tabMods.Resize += delegate { Anordnen(); };
            tabMods.Controls.Add(_listeRahmen);
            tabMods.Controls.Add(hinweis);
            tabMods.Controls.Add(knoepfe);

            // Tab 2: alle Erklärungen
            var tabErkl = new Panel { Padding = new Padding(14, 10, 14, 6) };
            _alle.Dock = DockStyle.Fill;
            _alle.ReadOnly = true;
            _alle.BorderStyle = BorderStyle.None;
            _alle.DetectUrls = false;
            _alleRahmen.Dock = DockStyle.Fill;
            _alleRahmen.Controls.Add(_alle);
            tabErkl.Controls.Add(_alleRahmen);

            _tabs.Hinzufuegen(tabMods);
            _tabs.Hinzufuegen(tabErkl);
            _tabs.Hinzufuegen(SpielstaendeAufbauen());
            Controls.Add(_tabs);
            _tabs.BringToFront();
        }

        private void AufbauUnten()
        {
            var fuss = _fuss;
            fuss.Dock = DockStyle.Bottom;
            fuss.Height = 66;
            fuss.Width = ClientSize.Width;

            _start.Size = new Size(210, 48);

            _start.Click += delegate { SpielStarten(); };

            _uebernehmen.Text = "Änderungen übernehmen";
            _uebernehmen.AutoSize = true;

            _uebernehmen.Click += delegate { Uebernehmen(); };
            _alleKnoepfe.Add(_uebernehmen);
            SpielstandKnoepfeAnlegen(fuss);

            _schliessen.Text = "Launcher nach dem Start schließen";
            _schliessen.AutoSize = true;
            _schliessen.Checked = _einst.NachStartSchliessen;
            _schliessen.Location = new Point(14, 36);
            _schliessen.CheckedChanged += delegate
            {
                _einst.NachStartSchliessen = _schliessen.Checked;
                _einst.Speichern();
            };

            _galaxy.Text = "Über GOG Galaxy starten (Erfolge und GOG-Cloud-Speicherstände)";
            _galaxy.AutoSize = true;
            _galaxy.Checked = _einst.UeberGalaxy;
            _galaxy.CheckedChanged += delegate
            {
                _einst.UeberGalaxy = _galaxy.Checked;
                _einst.Speichern();
            };
            fuss.Controls.Add(_galaxy);

            _status.AutoSize = true;
            _status.Location = new Point(14, 9);

            fuss.Controls.Add(_status);
            fuss.Controls.Add(_schliessen);
            fuss.Controls.Add(_uebernehmen);
            fuss.Controls.Add(_start);
            fuss.Resize += delegate { Anordnen(); };
            _status.TextChanged += delegate { Anordnen(); };
            Controls.Add(fuss);
        }

        // ---------- Spielordner ----------

        private string SpielordnerFinden(string vorgabe)
        {
            var kandidaten = new List<string>();
            if (!string.IsNullOrEmpty(vorgabe)) kandidaten.Add(vorgabe);
            kandidaten.Add(AppDomain.CurrentDomain.BaseDirectory);
            foreach (string k in kandidaten)
            {
                try
                {
                    if (File.Exists(Path.Combine(k, Dateien.SpielExe))) return Path.GetFullPath(k).TrimEnd('\\');
                }
                catch { }
            }
            // GOG- und Steam-Installation suchen, bei beiden nachfragen
            string gefunden = InstallationWaehlen();
            if (gefunden != null) return gefunden;
            kandidaten.Clear();
            if (!string.IsNullOrEmpty(_einst.Spielordner)) kandidaten.Add(_einst.Spielordner);
            foreach (string k in kandidaten)
            {
                try
                {
                    if (File.Exists(Path.Combine(k, Dateien.SpielExe))) return Path.GetFullPath(k).TrimEnd('\\');
                }
                catch { }
            }
            return "";
        }

        private void SpielordnerWaehlen()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Ordner wählen, in dem 9Kings.exe liegt";
                if (!string.IsNullOrEmpty(_spiel)) dlg.SelectedPath = _spiel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (!File.Exists(Path.Combine(dlg.SelectedPath, Dateien.SpielExe)))
                {
                    MessageBox.Show(this, "In diesem Ordner liegt keine 9Kings.exe.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _spiel = dlg.SelectedPath.TrimEnd('\\');
                _einst.Spielordner = _spiel;
                _einst.Speichern();
                Neuladen();
            }
        }

        // ---------- Liste ----------

        private void Neuladen()
        {
            if (string.IsNullOrEmpty(_spiel))
            {
                _ordnerLabel.Text = "Spielordner nicht gefunden. Bitte über \"Spielordner …\" auswählen.";
                _mods = new List<ModEintrag>();
            }
            else
            {
                _ordnerLabel.Text = _spiel;
                AktuellerSpielordner = _spiel;
                PlattformTexte();
                SpielstandKnoepfeTexte();
                Anordnen();
                _mods = Dateien.Einlesen(_spiel);
                if (_einst.Spielordner != _spiel)
                {
                    _einst.Spielordner = _spiel;
                    _einst.Speichern();
                }
            }

            ListeFuellen();
            ModWacheSetzen();

            ErklaerungenFuellen();
            StatusAktualisieren();
            InstallationAnbietenSpaeter();
        }

        private void ListeFuellen()
        {
            TipWeg();
            string gewaehlt = _liste.SelectedItems.Count > 0 ? ((ModEintrag)_liste.SelectedItems[0].Tag).RelPfad : null;
            int oben = _liste.Items.Count > 0 && _liste.TopItem != null ? _liste.TopItem.Index : 0;
            _fuellt = true;
            _liste.BeginUpdate();
            _liste.Items.Clear();
            foreach (var m in _mods)
            {
                var it = new ListViewItem(m.Anzeigename);
                it.SubItems.Add(m.Version);
                it.SubItems.Add("");
                it.SubItems.Add(m.RelPfad);
                it.Checked = m.Gewuenscht;
                it.Tag = m;
                _liste.Items.Add(it);
                ZeileAktualisieren(it);
                if (gewaehlt != null && string.Equals(gewaehlt, m.RelPfad, StringComparison.OrdinalIgnoreCase)) it.Selected = true;
            }
            _liste.EndUpdate();
            if (oben > 0 && _liste.Items.Count > 0)
                try { _liste.TopItem = _liste.Items[Math.Min(oben, _liste.Items.Count - 1)]; } catch { }
            LetzteSpalteFuellen();
            _fuellt = false;
        }

        // ---------- Mod-Check ----------

        // Beobachtet BepInEx\plugins und plugins_aus des geladenen Spielordners.
        private void ModWacheSetzen()
        {
            string ordner = string.IsNullOrEmpty(_spiel) ? null : Path.Combine(_spiel, "BepInEx");
            if (ordner != null && !Directory.Exists(ordner)) ordner = null;
            if (string.Equals(ordner, _modWacheOrdner, StringComparison.OrdinalIgnoreCase) && (_modWache != null || ordner == null)) return;
            if (_modWache != null) { _modWache.EnableRaisingEvents = false; _modWache.Dispose(); _modWache = null; }
            _modWacheOrdner = ordner;
            if (ordner == null) return;
            try
            {
                var w = new FileSystemWatcher(ordner);
                w.IncludeSubdirectories = true;
                w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size;
                w.SynchronizingObject = this;
                FileSystemEventHandler aenderung = delegate(object s, FileSystemEventArgs e) { ModDateiGeaendert(e.FullPath); };
                w.Changed += aenderung;
                w.Created += aenderung;
                w.Deleted += aenderung;
                w.Renamed += delegate(object s, RenamedEventArgs e) { ModDateiGeaendert(e.FullPath); ModDateiGeaendert(e.OldFullPath); };
                w.Error += delegate { _abgleichUhr.Stop(); _abgleichUhr.Start(); };
                w.EnableRaisingEvents = true;
                _modWache = w;
            }
            catch { _modWache = null; }
        }

        private void ModDateiGeaendert(string pfad)
        {
            if (string.IsNullOrEmpty(_spiel) || string.IsNullOrEmpty(pfad)) return;
            if (!ImOrdner(pfad, Dateien.PluginsOrdner(_spiel)) && !ImOrdner(pfad, Dateien.AusOrdner(_spiel))) return;
            _abgleichUhr.Stop();
            _abgleichUhr.Start(); // kurz warten, bis Kopieren oder Verschieben fertig ist
        }

        private static bool ImOrdner(string pfad, string ordner)
        {
            ordner = ordner.TrimEnd('\\') + "\\";
            return pfad.StartsWith(ordner, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(pfad.TrimEnd('\\') + "\\", ordner, StringComparison.OrdinalIgnoreCase);
        }

        // Liest die Mods neu ein und passt die Liste nur an, wenn sich etwas geändert hat:
        // neue Versionen eintragen, nicht mehr vorhandene Mods entfernen, neue aufnehmen.
        // Noch nicht übernommene Haken bleiben erhalten.
        private void ListeAbgleichen()
        {
            if (string.IsNullOrEmpty(_spiel) || _fuellt || _installiertGerade || !IsHandleCreated) return;
            List<ModEintrag> neu;
            try { neu = Dateien.Einlesen(_spiel); }
            catch { return; }

            bool gleich = neu.Count == _mods.Count;
            for (int i = 0; gleich && i < neu.Count; i++)
            {
                var a = _mods[i];
                var b = neu[i];
                gleich = string.Equals(a.RelPfad, b.RelPfad, StringComparison.OrdinalIgnoreCase) && a.Aktiv == b.Aktiv &&
                         a.NichtInDemo == b.NichtInDemo && a.Version == b.Version;
            }
            if (gleich) return;

            var alt = new Dictionary<string, ModEintrag>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in _mods) alt[m.RelPfad] = m;
            foreach (var m in neu)
            {
                ModEintrag a;
                if (!m.NichtInDemo && alt.TryGetValue(m.RelPfad, out a) && a.Aktiv == m.Aktiv) m.Gewuenscht = a.Gewuenscht;
            }
            _mods = neu;
            ListeFuellen();
            ErklaerungenFuellen();
            StatusAktualisieren();
        }

        private void ZeileAktualisieren(ListViewItem it)
        {
            var m = (ModEintrag)it.Tag;
            string s;
            if (m.NichtInDemo) s = "geht nicht in der Demo";
            else if (m.Gewuenscht == m.Aktiv) s = m.Aktiv ? "an" : "aus";
            else s = m.Gewuenscht ? "wird eingeschaltet" : "wird ausgeschaltet";
            it.SubItems[2].Text = s;
            it.ForeColor = m.Gewuenscht ? _o.Text : _o.TextGedimmt;
            it.Font = m.Gewuenscht != m.Aktiv && !_o.Spiel ? new Font(_liste.Font, FontStyle.Italic) : _liste.Font;
        }

        private void LetzteSpalteFuellen()
        {
            if (_liste.Columns.Count < 4) return;
            int rest = _liste.ClientSize.Width - _liste.Columns[0].Width - _liste.Columns[1].Width - _liste.Columns[2].Width;
            _liste.Columns[3].Width = Math.Max(120, rest);
        }

        private void ListeHaken(object sender, ItemCheckedEventArgs e)
        {
            if (_fuellt) return;
            var m = (ModEintrag)e.Item.Tag;
            if (m.NichtInDemo && e.Item.Checked)
            {
                _fuellt = true; e.Item.Checked = false; _fuellt = false;
                return;
            }
            m.Gewuenscht = e.Item.Checked;
            ZeileAktualisieren(e.Item);
            StatusAktualisieren();
        }

        private void AlleSetzen(bool an)
        {
            foreach (ListViewItem it in _liste.Items) HakenSetzen(it, an);
        }

        private void HakenSetzen(ListViewItem it, bool an)
        {
            var m = (ModEintrag)it.Tag;
            if (m.NichtInDemo) an = false;
            m.Gewuenscht = an;
            if (_liste.CheckBoxes && it.Checked != an)
            {
                _fuellt = true;
                it.Checked = an;
                _fuellt = false;
            }
            ZeileAktualisieren(it);
            _liste.Invalidate(it.Bounds);
            StatusAktualisieren();
        }

        // In der Spiel-Optik gibt es keine Windows-Haken: Klick auf das gezeichnete Kästchen schaltet um.
        private void ListeKlick(object sender, MouseEventArgs e)
        {
            if (_liste.CheckBoxes || e.Button != MouseButtons.Left) return;
            var it = _liste.GetItemAt(e.X, e.Y);
            if (it == null) return;
            if (e.X <= (int)(34 * _o.Faktor) || e.Clicks >= 2) HakenSetzen(it, !((ModEintrag)it.Tag).Gewuenscht);
        }

        private void ListeTaste(object sender, KeyEventArgs e)
        {
            if (_liste.CheckBoxes || e.KeyCode != Keys.Space || _liste.SelectedItems.Count == 0) return;
            var it = _liste.SelectedItems[0];
            HakenSetzen(it, !((ModEintrag)it.Tag).Gewuenscht);
            e.Handled = true;
        }

        private int OffeneAenderungen()
        {
            return _mods.Count(m => m.Gewuenscht != m.Aktiv);
        }

        private void StatusAktualisieren()
        {
            int an = _mods.Count(m => m.Gewuenscht);
            int gesperrt = _mods.Count(m => m.NichtInDemo);
            int offen = OffeneAenderungen();
            string s = _mods.Count == 0
                ? (string.IsNullOrEmpty(_spiel) ? "" : "Keine Mods in BepInEx\\plugins gefunden.")
                : an + " von " + (_mods.Count - gesperrt) + " Mods eingeschaltet." + (gesperrt > 0 ? " " + gesperrt + " geht in der Demo nicht." : "");
            if (offen > 0) s += "  " + offen + (offen == 1 ? " Änderung wird" : " Änderungen werden") + " beim Spielstart übernommen.";
            if (!string.IsNullOrEmpty(_spiel) && !Directory.Exists(Path.Combine(_spiel, "BepInEx")))
                s = ModQuelle() != null ? "Mods hier noch nicht installiert. „Spiel starten“ bietet an, sie zu installieren." : "BepInEx ist in diesem Spielordner nicht installiert.";
            _status.Text = s;
            UebernehmenFaerben(offen);
            _start.Enabled = !string.IsNullOrEmpty(_spiel);
        }

        // ---------- Maus-Over ----------

        private void ListeMaus(object sender, MouseEventArgs e)
        {
            var it = _liste.GetItemAt(e.X, e.Y);
            if (it == _tipItem) return;
            var alt = _tipItem;
            _tipItem = it;
            if (_o.Spiel)
            {
                if (alt != null && alt.Index >= 0) _liste.Invalidate(alt.Bounds);
                if (it != null) _liste.Invalidate(it.Bounds);
            }
            if (!_mausTip.Checked || it == null) { _tip.Hide(_liste); return; }
            var m = (ModEintrag)it.Tag;
            string titel = m.Anzeigename + (string.IsNullOrEmpty(m.Version) ? "" : "  " + m.Version);
            _tipTitel = titel;
            _tipText = Umbrechen(m.Kurztext, _o.Spiel ? 60 : 70);
            _tip.ToolTipTitle = _o.Spiel ? "" : titel;
            _tip.Show(_tipText, _liste, e.X + 18, e.Y + 20, 30000);
        }

        private void TipWeg()
        {
            var alt = _tipItem;
            _tipItem = null;
            if (alt != null && alt.Index >= 0 && _o != null && _o.Spiel) _liste.Invalidate(alt.Bounds);
            _tip.Hide(_liste);
        }


        private static string Umbrechen(string text, int breite)
        {
            var sb = new StringBuilder();
            foreach (string absatz in text.Split('\n'))
            {
                int zeile = 0;
                foreach (string wort in absatz.Split(' '))
                {
                    if (zeile > 0 && zeile + 1 + wort.Length > breite) { sb.Append('\n'); zeile = 0; }
                    else if (zeile > 0) { sb.Append(' '); zeile++; }
                    sb.Append(wort);
                    zeile += wort.Length;
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        // ---------- Erklärungen-Tab ----------

        private void ErklaerungenFuellen()
        {
            var r = _alle;
            r.Clear();
            r.BackColor = _o.Flaeche;
            var titel = _o.Ueberschrift;
            var unter = _o.FliesstextKlein;
            var text = _o.Fliesstext;

            if (_mods.Count == 0)
            {
                Schreiben(r, "Keine Mods gefunden.", text, _o.Text);
                return;
            }

            Schreiben(r, "\nAlle Mods auf einen Blick\n", _o.FliesstextTitel, _o.Spiel ? _o.Akzent : _o.Text);
            Schreiben(r, "Ein- und ausschalten kannst du sie im Tab \"Mods\".\n\n", unter, _o.TextGedimmt);

            foreach (var m in _mods)
            {
                Schreiben(r, m.Anzeigename + "\n", titel, _o.Spiel ? _o.Akzent : _o.Titel);
                string zustand = m.NichtInDemo ? "funktioniert in der Steam-Demo nicht (dort gibt es keine Fähigkeiten)" : m.Gewuenscht ? "eingeschaltet" : "ausgeschaltet";
                Schreiben(r, m.RelPfad + (string.IsNullOrEmpty(m.Version) ? "" : " · Version " + m.Version) + " · " + zustand + "\n",
                          unter, _o.Spiel ? (m.Gewuenscht ? _o.Rand : _o.TextGedimmt) : _o.TextGedimmt);
                string lang = m.Langtext;
                if (_o.Spiel) lang = lang.Replace("• ", "- "); // die Spielschrift hat keinen Aufzählungspunkt
                Schreiben(r, lang + "\n\n", text, _o.Text);
            }
            r.SelectionStart = 0;
            r.ScrollToCaret();
        }

        private static void Schreiben(RichTextBox r, string s, Font f, Color c)
        {
            r.SelectionStart = r.TextLength;
            r.SelectionLength = 0;
            r.SelectionFont = f;
            r.SelectionColor = c;
            r.SelectionIndent = 12;
            r.SelectionRightIndent = 12;
            r.AppendText(s);
        }

        // ---------- Übernehmen und Starten ----------

        private static bool SpielLaeuft()
        {
            try { return Process.GetProcessesByName("9Kings").Length > 0; }
            catch { return false; }
        }

        private bool Uebernehmen()
        {
            var offen = _mods.Where(m => m.Gewuenscht != m.Aktiv).ToList();
            if (offen.Count == 0) return true;

            if (SpielLaeuft())
            {
                MessageBox.Show(this, "9 Kings läuft gerade. Beende das Spiel zuerst, dann lassen sich die Mods umschalten.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            var ohneRechte = new List<ModEintrag>();
            var fehler = new StringBuilder();
            foreach (var m in offen)
            {
                try { Dateien.Umschalten(_spiel, m.RelPfad, m.Gewuenscht); }
                catch (UnauthorizedAccessException) { ohneRechte.Add(m); }
                catch (Exception ex) { fehler.AppendLine(m.Anzeigename + ": " + ex.Message); }
            }

            if (ohneRechte.Count > 0)
            {
                // Spielordner unter "Programme" braucht Administratorrechte: einmal nachfragen (UAC).
                var argumente = new StringBuilder();
                argumente.Append("--anwenden \"").Append(_spiel).Append('"');
                foreach (var m in ohneRechte)
                    argumente.Append(" \"").Append(m.Gewuenscht ? '+' : '-').Append(m.RelPfad).Append('"');
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath, argumente.ToString());
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi)) { p.WaitForExit(); }
                }
                catch (Win32Exception ex)
                {
                    if (ex.NativeErrorCode == 1223)
                        fehler.AppendLine("Die Administrator-Abfrage wurde abgebrochen. Ohne sie lassen sich die Mods im Ordner \"Programme\" nicht umschalten.");
                    else
                        fehler.AppendLine(ex.Message);
                }
            }

            Neuladen();
            if (fehler.Length > 0)
            {
                MessageBox.Show(this, fehler.ToString(), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return OffeneAenderungen() == 0;
        }

        private void SpielStarten()
        {
            if (string.IsNullOrEmpty(_spiel)) return;
            if (SpielLaeuft())
            {
                MessageBox.Show(this, "9 Kings läuft bereits.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ModInstallation.Installiert(_spiel) && ModQuelle() != null) InstallationAnbieten(true);
            if (ModInstallation.Installiert(_spiel) && !ModInstallation.SchnellstartAktiv(_spiel))
                try { ModInstallation.SchnellstartEinstellen(_spiel); } catch { }
            if (OffeneAenderungen() > 0 && !Uebernehmen())
            {
                var antwort = MessageBox.Show(this, "Nicht alle Änderungen wurden übernommen. Trotzdem starten?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (antwort != DialogResult.Yes) return;
            }
            if (!SpielstandPruefen()) return;
            bool ersterStart = ErsterStartSteht();
            string plattform = Quelle;
            if (plattform != "" && _einst.GespieltMit != plattform) { _einst.GespieltMit = plattform; _einst.Speichern(); }
            if (_galaxy.Checked && plattform != "")
            {
                string fehler = plattform.StartsWith("Steam") ? UeberSteamStarten() : UeberGalaxyStarten();
                if (fehler == null)
                {
                    NachDemStart(ersterStart);
                    return;
                }
                var antwort = MessageBox.Show(this, fehler + "\n\nDas Spiel stattdessen direkt (ohne " + (plattform.StartsWith("Steam") ? "Steam" : "GOG Galaxy") + ") starten?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (antwort != DialogResult.Yes) return;
            }
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(_spiel, Dateien.SpielExe));
                psi.WorkingDirectory = _spiel;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Das Spiel ließ sich nicht starten:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            NachDemStart(ersterStart);
        }

        // Nur für Prüfbilder: Fortschrittsfenster mit dem vorhandenen Log zeigen
        internal void ErsterStartTest()
        {
            using (var f = new ErsterStartFenster(_spiel, _o, Icon)) f.ShowDialog(this);
            Close();
        }

        // Beim ersten Start mit Mods den Fortschritt der BepInEx-Einrichtung zeigen, dann wie gewohnt weiter
        private void NachDemStart(bool ersterStart)
        {
            if (ersterStart)
            {
                try
                {
                    using (var f = new ErsterStartFenster(_spiel, _o, Icon)) f.ShowDialog(this);
                }
                catch { }
            }
            if (_schliessen.Checked) Close();
        }

        // GOG Galaxy suchen und das Spiel darüber starten (Erfolge, Cloud-Speicherstände). Gibt bei Erfolg null zurück, sonst den Grund.
        private string UeberGalaxyStarten()
        {
            string client = null;
            try
            {
                foreach (var schluessel in new[] { @"SOFTWARE\WOW6432Node\GOG.com\GalaxyClient\paths", @"SOFTWARE\GOG.com\GalaxyClient\paths" })
                {
                    using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(schluessel))
                    {
                        var ordner = k == null ? null : k.GetValue("client") as string;
                        if (!string.IsNullOrEmpty(ordner) && File.Exists(Path.Combine(ordner, "GalaxyClient.exe")))
                        {
                            client = Path.Combine(ordner, "GalaxyClient.exe");
                            break;
                        }
                    }
                }
            }
            catch { }
            if (client == null)
            {
                foreach (var p in new[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"GOG Galaxy\GalaxyClient.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"GOG Galaxy\GalaxyClient.exe") })
                    if (File.Exists(p)) { client = p; break; }
            }
            if (client == null) return "GOG Galaxy wurde auf diesem PC nicht gefunden.";

            // Spiel-ID aus goggame-<ID>.info im Spielordner
            string id = "1875095393";
            try
            {
                var info = Directory.GetFiles(_spiel, "goggame-*.info").FirstOrDefault();
                if (info != null) id = Path.GetFileNameWithoutExtension(info).Substring("goggame-".Length);
            }
            catch { }

            try
            {
                var psi = new ProcessStartInfo(client, "/command=runGame /gameId=" + id + " /path=\"" + _spiel.TrimEnd('\\') + "\"");
                psi.WorkingDirectory = Path.GetDirectoryName(client);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return null;
            }
            catch (Exception ex)
            {
                return "GOG Galaxy ließ sich nicht starten:\n" + ex.Message;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason != CloseReason.UserClosing || OffeneAenderungen() == 0 || _bildModus) return;
            var antwort = MessageBox.Show(this, "Es gibt noch nicht übernommene Änderungen. Jetzt übernehmen?", Text,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (antwort == DialogResult.Cancel) e.Cancel = true;
            else if (antwort == DialogResult.Yes && !Uebernehmen()) e.Cancel = true;
        }

        // ---------- Hilfen ----------

        private void OrdnerOeffnen(string pfad)
        {
            if (Directory.Exists(pfad)) Process.Start("explorer.exe", "\"" + pfad + "\"");
            else MessageBox.Show(this, "Ordner nicht gefunden:\n" + pfad, Text);
        }

        private void DateiOeffnen(string pfad)
        {
            if (File.Exists(pfad)) Process.Start(new ProcessStartInfo(pfad) { UseShellExecute = true });
            else MessageBox.Show(this, "Datei nicht gefunden:\n" + pfad, Text);
        }

        private bool _bildModus;
        internal static float BildFaktor; // nur für Prüfbilder: Windows-Skalierung (1 = 100 %, 1,5 = 150 %)

        // Nur für Prüfzwecke: Fenster als Bild speichern.
        public void BildSpeichern(string pfad, int tab)
        {
            _bildModus = true;
            _tabs.SelectedIndex = Math.Max(0, Math.Min(tab, _tabs.TabCount - 1));
            Refresh();
            Application.DoEvents();
            if (tab == 0 && _liste.Items.Count > 1)
            {
                var r = _liste.Items[1].Bounds;
                ListeMaus(_liste, new MouseEventArgs(MouseButtons.None, 0, r.X + 60, r.Y + 5, 0));
            }
            for (int i = 0; i < 15; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(50); }
            float f = BildFaktor > 0 ? BildFaktor : 1.5f;
            using (var bmp = new Bitmap((int)(Width * f), (int)(Height * f)))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen((int)(Left * f), (int)(Top * f), 0, 0, bmp.Size);
                bmp.Save(pfad, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
