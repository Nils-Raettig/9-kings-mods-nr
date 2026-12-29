using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // Ein gesicherter (oder der aktuelle) Spielstand mit den wichtigsten Angaben aus GameSnapshot.json
    internal sealed class Spielstand
    {
        public string Ordner;
        public string Datei;
        public string Kennung;      // WaveData.Seed, in allen Ständen eines Runs gleich. null = nicht lesbar
        public bool Mehrspieler;    // Match, kein Run
        public bool TaeglicheQuest;
        public bool Defekt;         // von der Mod Spielstand-Sicherung markiert: Truppenwerte stehen auf 0
        public DateTime Zeit;
        public string Koenig = "?";
        public int Jahr = -1;
        public int Leben = -1;
        public string Schwierigkeit = "";
        public string Gegner = "";
        public bool Lesbar;

        private static readonly Dictionary<string, string> Koenige = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nothing", "King of Nothing" }, { "Time", "King of Time" }, { "Progress", "King of Progress" },
            { "Spells", "King of Spells" }, { "Nomads", "King of Nomads" }, { "Greed", "King of Greed" },
            { "Blood", "King of Blood" }, { "Stone", "King of Stone" }, { "Nature", "King of Nature" },
            { "Style", "King of Style" }, { "Recycling", "King of Recycling" }
        };

        public static string KoenigName(string intern)
        {
            string n;
            if (string.IsNullOrEmpty(intern)) return "?";
            return Koenige.TryGetValue(intern, out n) ? n : "King " + intern;
        }

        public static string SpielstandDatei(string ordner)
        {
            foreach (var n in new[] { "GameSnapshot.json", "GameSnapshot.backup.json" })
            {
                var p = Path.Combine(ordner, n);
                if (File.Exists(p) && new FileInfo(p).Length > 0) return p;
            }
            return null;
        }

        public static Spielstand Lesen(string ordner, string datei)
        {
            var s = new Spielstand { Ordner = ordner, Datei = datei, Defekt = ordner.EndsWith("_DEFEKT", StringComparison.OrdinalIgnoreCase) };
            if (datei == null) return s;
            s.Zeit = File.GetLastWriteTime(datei);
            try
            {
                string t = KopfLesen(datei);
                var m = Regex.Match(t, "\"Seed\"\\s*:\\s*(-?\\d+)");
                if (m.Success) s.Kennung = m.Groups[1].Value;
                s.Mehrspieler = Regex.IsMatch(t, "\"IsMultiplayer\"\\s*:\\s*true");
                s.TaeglicheQuest = Regex.IsMatch(t, "\"IsDailyChallenge\"\\s*:\\s*true");
                m = Regex.Match(t, "\"PlayerKing\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) s.Koenig = KoenigName(m.Groups[1].Value);
                m = Regex.Match(t, "\"WaveNumber\"\\s*:\\s*(-?\\d+)");
                if (m.Success) s.Jahr = int.Parse(m.Groups[1].Value);
                m = Regex.Match(t, "\"PlayerLifes\"\\s*:\\s*(-?\\d+)");
                if (m.Success) s.Leben = int.Parse(m.Groups[1].Value);
                m = Regex.Match(t, "\"Difficulty\"\\s*:\\s*\"Difficulty_([^\"]*)\"");
                if (m.Success) s.Schwierigkeit = Regex.Replace(m.Groups[1].Value.Replace("King", "King "), "\\s+", " ").Trim();
                m = Regex.Match(t, "\"EnemyKings\"\\s*:\\s*\\[([^\\]]*)\\]");
                if (m.Success)
                {
                    var namen = Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"").Cast<Match>()
                        .Select(x => KoenigName(x.Groups[1].Value).Replace("King of ", "").Replace("King ", "")).ToArray();
                    s.Gegner = string.Join(", ", namen);
                }
                s.Lesbar = m.Success || s.Jahr >= 0;
            }
            catch { }
            return s;
        }

        // Alle Angaben stehen vor den Feldern ("Areas"). Der große Rest der Datei wird nicht gebraucht.
        private static string KopfLesen(string datei)
        {
            using (var fs = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sr = new StreamReader(fs))
            {
                var sb = new StringBuilder();
                var puffer = new char[32768];
                int n;
                while ((n = sr.Read(puffer, 0, puffer.Length)) > 0)
                {
                    int ab = Math.Max(0, sb.Length - 8);
                    sb.Append(puffer, 0, n);
                    if (sb.ToString(ab, sb.Length - ab).IndexOf("\"Areas\"", StringComparison.Ordinal) >= 0) break;
                }
                return sb.ToString();
            }
        }

        public string Kurz()
        {
            if (!Lesbar) return "unreadable";
            var teile = new List<string> { Koenig };
            if (Defekt) teile.Add("broken, troops at 0");
            if (Jahr >= 0) teile.Add("Year " + Jahr);
            if (Leben >= 0) teile.Add(Leben == 1 ? "1 life" : Leben + " lives");
            if (Schwierigkeit != "") teile.Add(Schwierigkeit);
            return string.Join(", ", teile.ToArray());
        }
    }

    internal sealed partial class Hauptfenster
    {
        private readonly Panel _standTab = new Panel();
        private readonly Label _standAktuell = new Label();
        private readonly Label _standHinweis = new Label();
        private readonly Panel _standRahmen = new Panel();
        private readonly Panel _standKopf = new Panel();
        private readonly ListView _standListe = new GlattListe();
        private readonly FlowLayoutPanel _standKnoepfe = new FlowLayoutPanel();
        private readonly Button _standWiederherstellen = new Button();
        private readonly Button _standLoeschen = new Button();
        private readonly ImageList _standZeilen = new ImageList();
        private readonly Dictionary<ListViewItem, RunGruppe> _standGruppen = new Dictionary<ListViewItem, RunGruppe>();
        private Font _standFett;    // Kopfzeilen der Runs in der schlichten Optik

        internal static string SpielstandVorgabe;
        internal static string AktuellerSpielordner;

        private static string SpielstandOrdner()
        {
            if (!string.IsNullOrEmpty(SpielstandVorgabe)) return SpielstandVorgabe;
            return SpielstandAblage.OrdnerFuer(AktuellerSpielordner);
        }

        private static string SicherungsOrdner() { return Path.Combine(SpielstandOrdner(), "Sicherungen"); }
        private static string VorherOrdner() { return Path.Combine(SpielstandOrdner(), "Sicherungen_vor_Wiederherstellung"); }

        private Panel SpielstaendeAufbauen()
        {
            _standTab.Padding = new Padding(14, 8, 14, 6);

            _standAktuell.Dock = DockStyle.Top;
            _standAktuell.AutoSize = false;
            _standAktuell.TextAlign = ContentAlignment.MiddleLeft;
            _standHinweis.Dock = DockStyle.Top;
            _standHinweis.AutoSize = false;
            _standHinweis.TextAlign = ContentAlignment.MiddleLeft;
            _standHinweis.Text = "Saves backed up by the “Save Backup” mod. Select one and press “Restore” (or double-click it).";

            _standListe.Dock = DockStyle.Fill;
            _standListe.View = View.Details;
            _standListe.FullRowSelect = true;
            _standListe.MultiSelect = false;
            _standListe.HideSelection = false;
            _standListe.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _standListe.Columns.Add("Run / backed up on", 200);
            _standListe.Columns.Add("King", 230);
            _standListe.Columns.Add("Year", 70);
            _standListe.Columns.Add("Lives", 75);
            _standListe.Columns.Add("Difficulty", 130);
            _standListe.Columns.Add("Enemies", 300);
            _standListe.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e) { e.DrawDefault = true; };
            _standListe.DrawItem += delegate { };
            _standListe.DrawSubItem += StandSpalteZeichnen;
            _standListe.SelectedIndexChanged += delegate
            {
                // Die Leerzeilen zwischen den Runs lassen sich nicht auswählen.
                if (_standListe.SelectedItems.Count > 0 && _standListe.SelectedItems[0].Tag == null) { _standListe.SelectedItems[0].Selected = false; return; }
                StandKnopfFaerben();
                _standListe.Invalidate();
            };
            _standListe.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Delete) { e.Handled = true; RunLoeschen(); } };
            _standListe.DoubleClick += delegate { Wiederherstellen(); };
            _standListe.ColumnWidthChanged += delegate { _standKopf.Invalidate(); };
            _standListe.Resize += delegate { StandLetzteSpalte(); };

            _standKopf.Dock = DockStyle.Top;
            _standKopf.Paint += delegate(object s, PaintEventArgs e) { KopfMalen(e.Graphics, _standKopf, _standListe, S(8)); };
            _standRahmen.Dock = DockStyle.Fill;
            _standRahmen.Controls.Add(_standListe);
            _standRahmen.Controls.Add(_standKopf);

            _standKnoepfe.Dock = DockStyle.Bottom;
            _standWiederherstellen.Text = "Restore";
            _standWiederherstellen.AutoSize = true;
            _standWiederherstellen.Click += delegate { Wiederherstellen(); };
            _standLoeschen.Text = "Delete run …";
            _standLoeschen.AutoSize = true;
            _standLoeschen.Click += delegate { RunLoeschen(); };
            var neu = new Button { Text = "Reload", AutoSize = true };
            neu.Click += delegate { SpielstaendeLaden(); };
            var ordner = new Button { Text = "Open backup folder", AutoSize = true };
            ordner.Click += delegate
            {
                string o = Directory.Exists(SicherungsOrdner()) ? SicherungsOrdner() : SpielstandOrdner();
                OrdnerOeffnen(o);
            };
            var vorher = new Button { Text = "“Before restore” folder", AutoSize = true };
            vorher.Click += delegate
            {
                if (Directory.Exists(VorherOrdner())) OrdnerOeffnen(VorherOrdner());
                else MessageBox.Show(this, "No save has been restored yet.", Text);
            };
            var wahl = new Button { Text = "Shared or separate save …", AutoSize = true };
            wahl.Click += delegate { SpielstandWahl(null); };
            _standKnoepfe.Controls.AddRange(new Control[] { _standWiederherstellen, _standLoeschen, neu, ordner, vorher, wahl });
            _alleKnoepfe.AddRange(new[] { _standWiederherstellen, _standLoeschen, neu, ordner, vorher, wahl });

            _standTab.Resize += delegate { if (_o != null) SpielstaendeAnordnen(); };
            _standAktuell.TextChanged += delegate { if (_o != null) SpielstaendeAnordnen(); };
            _standTab.Controls.Add(_standRahmen);
            _standTab.Controls.Add(_standHinweis);
            _standTab.Controls.Add(_standAktuell);
            _standTab.Controls.Add(_standKnoepfe);
            return _standTab;
        }

        private void SpielstaendeAnordnen()
        {
            _standTab.Padding = new Padding(S(14), S(8), S(14), S(6));
            // Texte brechen bei schmalem Fenster oder großer Schrift um, statt abgeschnitten zu werden
            int w = Math.Max(S(100), _standTab.ClientSize.Width - _standTab.Padding.Horizontal);
            _standAktuell.Height = Math.Max(_standAktuell.PreferredHeight, TextHoehe(_standAktuell.Text, _standAktuell.Font, w)) + S(6);
            _standHinweis.Height = Math.Max(_standHinweis.PreferredHeight, TextHoehe(_standHinweis.Text, _standHinweis.Font, w)) + S(10);
            _standKopf.Height = S(32);
            foreach (Control c in _standKnoepfe.Controls) { var b = c as Button; if (b != null) KnopfAnpassen(b); c.Margin = new Padding(0, 0, S(8), S(6)); }
            _standKnoepfe.Padding = new Padding(0, S(8), 0, 0);
            int h = LeistenHoehe(_standKnoepfe, S(52));
            if (_standKnoepfe.Height != h) _standKnoepfe.Height = h;
        }

        private void SpielstaendeOptik()
        {
            bool spiel = _o.Spiel;
            _standTab.BackColor = _o.Hintergrund;
            _standKnoepfe.BackColor = _o.Hintergrund;
            _standAktuell.Font = _o.Ueberschrift;
            _standAktuell.ForeColor = spiel ? _o.Akzent : _o.Text;
            _standHinweis.Font = _o.Basis;
            _standHinweis.ForeColor = _o.TextGedimmt;
            _standListe.OwnerDraw = spiel;
            _standListe.HeaderStyle = spiel ? ColumnHeaderStyle.None : ColumnHeaderStyle.Nonclickable;
            _standKopf.Visible = spiel;
            _standKopf.BackColor = _o.Hintergrund;
            _standListe.BackColor = _o.Flaeche;
            _standListe.ForeColor = _o.Text;
            _standListe.Font = _o.Basis;
            _standFett = new Font(_o.Basis, FontStyle.Bold);
            foreach (ListViewItem it in _standListe.Items) if (it.Tag is RunGruppe) it.Font = _standFett;
            _standListe.BorderStyle = spiel ? BorderStyle.None : BorderStyle.Fixed3D;
            _standRahmen.BackColor = spiel ? _o.Rand : _o.Hintergrund;
            _standRahmen.Padding = new Padding(spiel ? 1 : 0);
            _standZeilen.ImageSize = new Size(1, Math.Min(255, (int)(_o.Basis.GetHeight() * 1.75f)));
            _standListe.SmallImageList = _standZeilen;
            int[] breiten = { 200, 210, 65, 75, 140 };
            for (int i = 0; i < breiten.Length && i < _standListe.Columns.Count; i++) _standListe.Columns[i].Width = S(breiten[i]);
            SpielstaendeAnordnen();
            StandLetzteSpalte();
            StandKnopfFaerben();
            _standKopf.Invalidate();
            _standListe.Invalidate();
        }

        private void StandLetzteSpalte()
        {
            int n = _standListe.Columns.Count;
            if (n == 0) return;
            int rest = _standListe.ClientSize.Width;
            for (int i = 0; i < n - 1; i++) rest -= _standListe.Columns[i].Width;
            _standListe.Columns[n - 1].Width = Math.Max(S(120), rest - 2);
        }

        private void StandKnopfFaerben()
        {
            if (_o == null) return;
            StandKnopfFaerben(_standWiederherstellen, GewaehlteSicherung() != null);
            StandKnopfFaerben(_standLoeschen, _standListe.SelectedItems.Count > 0 && _standListe.SelectedItems[0].Tag != null);
        }

        private void StandKnopfFaerben(Button b, bool nutzbar)
        {
            if (!_o.Spiel) { b.Enabled = nutzbar; return; }
            b.Enabled = true;
            b.ForeColor = nutzbar ? _o.Akzent : _o.TextGedimmt;
            b.BackColor = nutzbar ? _o.FlaecheHell : _o.Flaeche;
            b.FlatAppearance.BorderColor = nutzbar ? _o.Akzent : Color.FromArgb(70, 100, 95);
            b.FlatAppearance.BorderSize = nutzbar ? 2 : 1;
        }

        private string _standSpur;  // Zustand der Dateien beim letzten Einlesen

        private static string StandSpur()
        {
            string stand = SpielstandOrdner();
            var sb = new StringBuilder(stand);
            try
            {
                foreach (var o in new[] { stand, Path.Combine(stand, "Runs"), Path.Combine(stand, "Runs", "Quests") })
                    if (Directory.Exists(o))
                        foreach (var f in new DirectoryInfo(o).GetFiles("*.json").OrderBy(x => x.Name, StringComparer.Ordinal))
                            sb.Append('|').Append(f.Name).Append(f.LastWriteTimeUtc.Ticks).Append(',').Append(f.Length);
                if (Directory.Exists(SicherungsOrdner()))
                    foreach (var d in Directory.GetDirectories(SicherungsOrdner()).OrderBy(x => x, StringComparer.Ordinal)) sb.Append('|').Append(Path.GetFileName(d));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return sb.ToString();
        }

        // Während der Launcher offen ist, legt das Spiel neue Sicherungen an und löscht alte. Kommt das Fenster wieder nach vorn,
        // wird die Liste deshalb neu eingelesen, aber nur, wenn sich etwas geändert hat.
        private void SpielstaendeAbgleichen()
        {
            if (_o == null || _tabs.SelectedIndex != 2 || _standSpur == null || _standSpur == StandSpur()) return;
            var gewaehlt = GewaehlteSicherung();
            SpielstaendeLaden();
            if (gewaehlt == null) return;
            foreach (ListViewItem it in _standListe.Items)
            {
                var s = it.Tag as Spielstand;
                if (s == null || s.Ordner != gewaehlt.Ordner) continue;
                it.Selected = true;
                it.EnsureVisible();
                break;
            }
        }

        private void SpielstaendeLaden()
        {
            _standSpur = StandSpur();
            string stand = SpielstandOrdner();
            var aktuell = RunAblage.Aktiver(stand);
            string geparkt = RunAblage.GeparktText(stand);
            _standAktuell.Text = (aktuell == null ? "There is no active run right now"
                    : aktuell.Mehrspieler ? "There is an interrupted multiplayer match here right now"
                    : "Active run: " + aktuell.Kurz())
                + (geparkt != "" ? "  |  plus " + geparkt : "");

            _standListe.BeginUpdate();
            _standListe.Items.Clear();
            _standGruppen.Clear();
            var liste = new List<Spielstand>();
            if (Directory.Exists(SicherungsOrdner()))
            {
                foreach (var d in Directory.GetDirectories(SicherungsOrdner()))
                {
                    var datei = Spielstand.SpielstandDatei(d);
                    if (datei == null) continue;
                    var s = Spielstand.Lesen(d, datei);
                    DateTime z;
                    var name = Path.GetFileName(d);
                    if (name.Length >= 19 && DateTime.TryParseExact(name.Substring(0, 19), "yyyy-MM-dd_HH-mm-ss",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out z)) s.Zeit = z;
                    liste.Add(s);
                }
            }
            foreach (var g in RunAblage.Gruppieren(stand, liste))
            {
                if (_standListe.Items.Count > 0) _standListe.Items.Add(new ListViewItem(new string[_standListe.Columns.Count].Select(x => "").ToArray())); // Leerzeile zwischen den Runs
                // Kopfzeile: der Run mit seinem jetzigen Stand, darunter eingerückt seine Sicherungen
                var kopf = StandZeile(g.ArtText, g.Stand);
                kopf.Tag = g;
                kopf.Font = _standFett;
                kopf.BackColor = SystemColors.ControlLight;
                _standGruppen[kopf] = g;
                _standListe.Items.Add(kopf);
                foreach (var s in g.Sicherungen)
                {
                    var it = StandZeile("    " + s.Zeit.ToString("yyyy-MM-dd  HH:mm:ss"), s);
                    it.Tag = s;
                    _standGruppen[it] = g;
                    _standListe.Items.Add(it);
                }
            }
            _standListe.EndUpdate();

            string hinweis = liste.Count > 0
                ? "Every run has its own row, with its backups below it. Select a backup and press “Restore” (or double-click it)."
                : "No backups found yet. The “Save Backup” mod creates them while you play, in " + SicherungsOrdner() + ".";
            if (!string.IsNullOrEmpty(AktuellerSpielordner))
            {
                hinweis += "\n" + RunsModZeile() + ".";
                if (geparkt != "" && RunAblage.Zustand(AktuellerSpielordner) != ModZustand.Aktiv)
                    hinweis += " Parked runs and quests only show up in the game once the mod is turned on in " + VersionsName() + ".";
            }
            _standHinweis.Text = hinweis;
            SpielstaendeAnordnen();
            StandLetzteSpalte();
            StandKnopfFaerben();
        }

        private static ListViewItem StandZeile(string erste, Spielstand s)
        {
            var it = new ListViewItem(erste);
            it.SubItems.Add(s.Lesbar ? s.Koenig + (s.Defekt ? " (broken)" : "") : "unreadable");
            it.SubItems.Add(s.Jahr >= 0 ? s.Jahr.ToString() : "");
            it.SubItems.Add(s.Leben >= 0 ? s.Leben.ToString() : "");
            it.SubItems.Add(s.Schwierigkeit);
            it.SubItems.Add(s.Gegner);
            return it;
        }

        private Spielstand GewaehlteSicherung()
        {
            return _standListe.SelectedItems.Count == 0 ? null : _standListe.SelectedItems[0].Tag as Spielstand;
        }

        // Gibt es die gewählte Sicherung noch? Wenn nicht, wird nichts angefasst und die Liste neu eingelesen.
        private bool SicherungFehlt(Spielstand s)
        {
            if (Spielstand.SpielstandDatei(s.Ordner) != null) return false;
            SpielstaendeLaden();
            MessageBox.Show(this, "This backup no longer exists. The Save Backup mod deletes older backups while you play to make room for new ones.\n\nThe list has been reloaded, your save is unchanged.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private void Wiederherstellen()
        {
            var s = GewaehlteSicherung();
            if (s == null)
            {
                MessageBox.Show(this, "Please select a backup in the list first. The highlighted rows show the runs themselves, their backups are listed below them.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (Process.GetProcessesByName("9Kings").Length > 0)
            {
                MessageBox.Show(this, "9 Kings is currently running. Please close the game first, otherwise it overwrites the restored save again.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (SicherungFehlt(s)) return;
            string ziel = SpielstandOrdner();
            var aktuell = RunAblage.Aktiver(ziel);
            bool andererRun = aktuell != null && !aktuell.Mehrspieler && (aktuell.Kennung == null || aktuell.Kennung != s.Kennung);
            bool parken = andererRun && RunAblage.Zustand(AktuellerSpielordner) == ModZustand.Aktiv && File.Exists(Path.Combine(ziel, "GameSnapshot.json"));
            var alterStand = s.Kennung == null ? null : RunAblage.Geparkte(ziel).FirstOrDefault(x => x.Kennung == s.Kennung);

            string frage = "Restore this save?\n\n" + s.Zeit.ToString("yyyy-MM-dd HH:mm:ss") + ": " + s.Kurz()
                + "\n\nThe current save" + (aktuell != null ? " (" + aktuell.Kurz() + ")" : "")
                + " is backed up first in the folder “Sicherungen_vor_Wiederherstellung”.";
            if (parken) frage += "\n\nIt belongs to a different run and will be parked. You will find it in the singleplayer menu under “All runs” afterwards.";
            else if (andererRun) frage += "\n\nWarning: it belongs to a different run and will be replaced, because the “Parallel Runs” mod is "
                + RunAblage.ZustandText(RunAblage.Zustand(AktuellerSpielordner)) + " in " + VersionsName() + ". With the mod it would be parked.";
            if (alterStand != null) frage += "\n\nThis run is currently parked (" + alterStand.Kurz()
                + "). Its parked state is replaced by the backup and is backed up in the same folder first.";
            if (MessageBox.Show(this, frage, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (SicherungFehlt(s)) return;

            try
            {
                string[] namen = { "GameSnapshot.json", "GameSnapshot.backup.json" };

                // 1. Aktuellen Stand sichern
                string vorher = Path.Combine(VorherOrdner(), DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                Directory.CreateDirectory(vorher);
                foreach (var n in namen.Concat(new[] { "9KingsSettings.json" }))
                {
                    var q = Path.Combine(ziel, n);
                    if (File.Exists(q)) File.Copy(q, Path.Combine(vorher, n), true);
                }
                // nur die 10 neuesten Vorher-Sicherungen behalten
                foreach (var alt in Directory.GetDirectories(VorherOrdner()).OrderByDescending(x => x).Skip(10))
                    try { Directory.Delete(alt, true); } catch { }

                // Einen anderen laufenden Run parken, den geparkten Stand desselben Runs beiseitelegen
                if (parken) RunAblage.AktivenParken(ziel);
                RunAblage.GeparktenBeiseite(ziel, s.Kennung, vorher);

                // 2. Gesicherten Stand zurückkopieren (nur der Spielstand, nicht Einstellungen/Freischaltungen)
                string quelleHaupt = Spielstand.SpielstandDatei(s.Ordner);
                foreach (var n in namen)
                {
                    var q = Path.Combine(s.Ordner, n);
                    if (!File.Exists(q)) q = quelleHaupt;
                    File.Copy(q, Path.Combine(ziel, n), true);
                }
                SpielstaendeLaden();
                MessageBox.Show(this, "Save restored: " + s.Kurz() + "\n\nNext time you start the game you can continue it with “Continue”."
                    + (parken ? "\n\nYour previous run is not lost: you will find it in the singleplayer menu under “All runs”." : ""),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Restoring failed:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StandSpalteZeichnen(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.Item.Tag == null)
            {
                using (var b = new SolidBrush(_o.Hintergrund)) e.Graphics.FillRectangle(b, e.Bounds);
                return;
            }
            bool gewaehlt = e.Item.Selected;
            RunGruppe g;
            _standGruppen.TryGetValue(e.Item, out g);
            bool kopf = e.Item.Tag is RunGruppe;
            Color hg = gewaehlt ? _o.Auswahl : kopf ? _o.FlaecheHell : (e.ItemIndex % 2 == 1 ? Color.FromArgb(25, 40, 44) : _o.Flaeche);
            using (var b = new SolidBrush(hg)) e.Graphics.FillRectangle(b, e.Bounds);
            // Trennlinie über jedem Run
            if (kopf && e.ItemIndex > 0)
                using (var p = new Pen(_o.Rand)) e.Graphics.DrawLine(p, e.Bounds.X, e.Bounds.Y, e.Bounds.Right, e.Bounds.Y);
            // Farbstreifen links: gold = aktiver Run, mint = geparkt oder Quest, grau = nur noch Sicherungen
            if (e.ColumnIndex == 0 && g != null)
            {
                Color streifen = g.Art == RunArt.Aktiv ? _o.Akzent : g.Art == RunArt.Geparkt || g.Art == RunArt.Quest ? _o.Rand : Color.FromArgb(90, 105, 102);
                using (var b = new SolidBrush(streifen)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y, S(gewaehlt ? 7 : 4), e.Bounds.Height);
            }
            Color farbe = kopf ? (e.ColumnIndex == 0 ? _o.Akzent : _o.Text)
                : e.ColumnIndex == 1 && gewaehlt ? _o.Akzent : _o.TextGedimmt;
            if (!kopf && (e.ColumnIndex == 0 || e.ColumnIndex == 2 || e.ColumnIndex == 3)) farbe = _o.Text;
            var r = new Rectangle(e.Bounds.X + S(e.ColumnIndex == 0 ? 12 : 6), e.Bounds.Y, e.Bounds.Width - S(e.ColumnIndex == 0 ? 14 : 8), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, _o.Basis, r, farbe,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void KopfMalen(Graphics g, Control kopf, ListView lv, int ersteEinrueckung)
        {
            if (_o == null) return;
            int x = 0, h = kopf.Height;
            using (var linie = new Pen(_o.Rand)) g.DrawLine(linie, 0, h - 1, kopf.Width, h - 1);
            for (int i = 0; i < lv.Columns.Count; i++)
            {
                var c = lv.Columns[i];
                int ein = i == 0 ? ersteEinrueckung : S(6);
                TextRenderer.DrawText(g, c.Text, _o.Klein, new Rectangle(x + ein, 0, c.Width - ein, h), _o.Akzent,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                x += c.Width;
            }
        }
    }
}
