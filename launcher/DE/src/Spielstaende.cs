using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // Ein gesicherter (oder der aktuelle) Spielstand mit den wichtigsten Angaben aus GameSnapshot.json
    internal sealed class Spielstand
    {
        public string Ordner;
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
            { "Nothing", "König des Nichts" }, { "Time", "König der Zeit" }, { "Progress", "König des Fortschritts" },
            { "Spells", "König der Zaubersprüche" }, { "Nomads", "König der Nomaden" }, { "Greed", "König der Gier" },
            { "Blood", "König des Blutes" }, { "Stone", "König des Steins" }, { "Nature", "König der Natur" },
            { "Style", "König des Stils" }, { "Recycling", "König des Recyclings" }
        };

        public static string KoenigName(string intern)
        {
            string n;
            if (string.IsNullOrEmpty(intern)) return "?";
            return Koenige.TryGetValue(intern, out n) ? n : "König " + intern;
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
            var s = new Spielstand { Ordner = ordner, Defekt = ordner.EndsWith("_DEFEKT", StringComparison.OrdinalIgnoreCase) };
            if (datei == null) return s;
            s.Zeit = File.GetLastWriteTime(datei);
            try
            {
                string t = File.ReadAllText(datei);
                var m = Regex.Match(t, "\"PlayerKing\"\\s*:\\s*\"([^\"]*)\"");
                if (m.Success) s.Koenig = KoenigName(m.Groups[1].Value);
                m = Regex.Match(t, "\"WaveNumber\"\\s*:\\s*(-?\\d+)");
                if (m.Success) s.Jahr = int.Parse(m.Groups[1].Value);
                m = Regex.Match(t, "\"PlayerLifes\"\\s*:\\s*(-?\\d+)");
                if (m.Success) s.Leben = int.Parse(m.Groups[1].Value);
                m = Regex.Match(t, "\"Difficulty\"\\s*:\\s*\"Difficulty_([^\"]*)\"");
                if (m.Success) s.Schwierigkeit = Regex.Replace(m.Groups[1].Value.Replace("King", "König "), "\\s+", " ").Trim();
                m = Regex.Match(t, "\"EnemyKings\"\\s*:\\s*\\[([^\\]]*)\\]");
                if (m.Success)
                {
                    var namen = Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"").Cast<Match>()
                        .Select(x => KoenigName(x.Groups[1].Value).Replace("König ", "")).ToArray();
                    s.Gegner = string.Join(", ", namen);
                }
                s.Lesbar = m.Success || s.Jahr >= 0;
            }
            catch { }
            return s;
        }

        public string Kurz()
        {
            if (!Lesbar) return "nicht lesbar";
            var teile = new List<string> { Koenig };
            if (Defekt) teile.Add("defekt, Truppen auf 0");
            if (Jahr >= 0) teile.Add("Jahr " + Jahr);
            if (Leben >= 0) teile.Add(Leben == 1 ? "1 Leben" : Leben + " Leben");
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
        private readonly ImageList _standZeilen = new ImageList();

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
            _standHinweis.Text = "Gesicherte Spielstände der Mod „Spielstand-Sicherung“. Auswählen und „Wiederherstellen“ drücken (oder doppelt anklicken).";

            _standListe.Dock = DockStyle.Fill;
            _standListe.View = View.Details;
            _standListe.FullRowSelect = true;
            _standListe.MultiSelect = false;
            _standListe.HideSelection = false;
            _standListe.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _standListe.Columns.Add("Gesichert am", 190);
            _standListe.Columns.Add("König", 230);
            _standListe.Columns.Add("Jahr", 70);
            _standListe.Columns.Add("Leben", 75);
            _standListe.Columns.Add("Schwierigkeit", 130);
            _standListe.Columns.Add("Gegner", 300);
            _standListe.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e) { e.DrawDefault = true; };
            _standListe.DrawItem += delegate { };
            _standListe.DrawSubItem += StandSpalteZeichnen;
            _standListe.SelectedIndexChanged += delegate { StandKnopfFaerben(); _standListe.Invalidate(); };
            _standListe.DoubleClick += delegate { Wiederherstellen(); };
            _standListe.ColumnWidthChanged += delegate { _standKopf.Invalidate(); };
            _standListe.Resize += delegate { StandLetzteSpalte(); };

            _standKopf.Dock = DockStyle.Top;
            _standKopf.Paint += delegate(object s, PaintEventArgs e) { KopfMalen(e.Graphics, _standKopf, _standListe, S(8)); };
            _standRahmen.Dock = DockStyle.Fill;
            _standRahmen.Controls.Add(_standListe);
            _standRahmen.Controls.Add(_standKopf);

            _standKnoepfe.Dock = DockStyle.Bottom;
            _standWiederherstellen.Text = "Wiederherstellen";
            _standWiederherstellen.AutoSize = true;
            _standWiederherstellen.Click += delegate { Wiederherstellen(); };
            var neu = new Button { Text = "Neu einlesen", AutoSize = true };
            neu.Click += delegate { SpielstaendeLaden(); };
            var ordner = new Button { Text = "Sicherungsordner öffnen", AutoSize = true };
            ordner.Click += delegate
            {
                string o = Directory.Exists(SicherungsOrdner()) ? SicherungsOrdner() : SpielstandOrdner();
                OrdnerOeffnen(o);
            };
            var vorher = new Button { Text = "Ordner „vor Wiederherstellung“", AutoSize = true };
            vorher.Click += delegate
            {
                if (Directory.Exists(VorherOrdner())) OrdnerOeffnen(VorherOrdner());
                else MessageBox.Show(this, "Bisher wurde noch kein Spielstand wiederhergestellt.", Text);
            };
            var wahl = new Button { Text = "Gemeinsam oder eigener Spielstand …", AutoSize = true };
            wahl.Click += delegate { SpielstandWahl(null); };
            _standKnoepfe.Controls.AddRange(new Control[] { _standWiederherstellen, neu, ordner, vorher, wahl });
            _alleKnoepfe.AddRange(new[] { _standWiederherstellen, neu, ordner, vorher, wahl });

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
            _standListe.BorderStyle = spiel ? BorderStyle.None : BorderStyle.Fixed3D;
            _standRahmen.BackColor = spiel ? _o.Rand : _o.Hintergrund;
            _standRahmen.Padding = new Padding(spiel ? 1 : 0);
            _standZeilen.ImageSize = new Size(1, Math.Min(255, (int)(_o.Basis.GetHeight() * 1.75f)));
            _standListe.SmallImageList = _standZeilen;
            int[] breiten = { 190, 210, 65, 75, 140 };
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
            bool gewaehlt = _standListe.SelectedItems.Count > 0;
            if (!_o.Spiel) { _standWiederherstellen.Enabled = gewaehlt; return; }
            _standWiederherstellen.Enabled = true;
            _standWiederherstellen.ForeColor = gewaehlt ? _o.Akzent : _o.TextGedimmt;
            _standWiederherstellen.BackColor = gewaehlt ? _o.FlaecheHell : _o.Flaeche;
            _standWiederherstellen.FlatAppearance.BorderColor = gewaehlt ? _o.Akzent : Color.FromArgb(70, 100, 95);
            _standWiederherstellen.FlatAppearance.BorderSize = gewaehlt ? 2 : 1;
        }

        private void SpielstaendeLaden()
        {
            var aktuell = Spielstand.Lesen(SpielstandOrdner(), Spielstand.SpielstandDatei(SpielstandOrdner()));
            _standAktuell.Text = aktuell.Lesbar
                ? "Aktueller Spielstand: " + aktuell.Kurz()
                : "Aktuell gibt es keinen laufenden Spielstand.";

            _standListe.BeginUpdate();
            _standListe.Items.Clear();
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
            foreach (var s in liste.OrderByDescending(x => x.Zeit))
            {
                var it = new ListViewItem(s.Zeit.ToString("dd.MM.yyyy  HH:mm:ss"));
                it.SubItems.Add(s.Lesbar ? s.Koenig + (s.Defekt ? " (defekt)" : "") : "nicht lesbar");
                it.SubItems.Add(s.Jahr >= 0 ? s.Jahr.ToString() : "");
                it.SubItems.Add(s.Leben >= 0 ? s.Leben.ToString() : "");
                it.SubItems.Add(s.Schwierigkeit);
                it.SubItems.Add(s.Gegner);
                it.Tag = s;
                _standListe.Items.Add(it);
            }
            _standListe.EndUpdate();
            _standHinweis.Text = liste.Count > 0
                ? "Gesicherte Spielstände der Mod „Spielstand-Sicherung“. Auswählen und „Wiederherstellen“ drücken (oder doppelt anklicken)."
                : "Noch keine Sicherungen gefunden. Die Mod „Spielstand-Sicherung“ legt sie beim Spielen in " + SicherungsOrdner() + " an.";
            StandLetzteSpalte();
            StandKnopfFaerben();
        }

        private void Wiederherstellen()
        {
            if (_standListe.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "Bitte zuerst einen Spielstand in der Liste auswählen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var s = (Spielstand)_standListe.SelectedItems[0].Tag;
            if (Process.GetProcessesByName("9Kings").Length > 0)
            {
                MessageBox.Show(this, "9 Kings läuft gerade. Bitte das Spiel zuerst beenden, sonst überschreibt es den wiederhergestellten Spielstand wieder.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var aktuell = Spielstand.Lesen(SpielstandOrdner(), Spielstand.SpielstandDatei(SpielstandOrdner()));
            string frage = "Diesen Spielstand wiederherstellen?\n\n" + s.Zeit.ToString("dd.MM.yyyy HH:mm:ss") + ": " + s.Kurz()
                + "\n\nDer aktuelle Spielstand" + (aktuell.Lesbar ? " (" + aktuell.Kurz() + ")" : "")
                + " wird vorher im Ordner „Sicherungen_vor_Wiederherstellung“ gesichert.";
            if (MessageBox.Show(this, frage, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                string ziel = SpielstandOrdner();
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

                string geparkt = ParkenFuerRuns(ziel, s.Ordner);

                // 2. Gesicherten Stand zurückkopieren (nur der Spielstand, nicht Einstellungen/Freischaltungen)
                string quelleHaupt = Spielstand.SpielstandDatei(s.Ordner);
                foreach (var n in namen)
                {
                    var q = Path.Combine(s.Ordner, n);
                    if (!File.Exists(q)) q = quelleHaupt;
                    File.Copy(q, Path.Combine(ziel, n), true);
                }
                SpielstaendeLaden();
                MessageBox.Show(this, "Spielstand wiederhergestellt: " + s.Kurz() + "\n\nBeim nächsten Spielstart kannst du ihn mit „Fortsetzen“ weiterspielen."
                    + (geparkt != null ? "\n\nDein bisheriger Run ist nicht verloren: Du findest ihn im Einzelspielermenü unter „Alle Runs“." : ""),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Wiederherstellen hat nicht geklappt:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Parkt den laufenden Durchgang bei den Runs der Mod „Parallele Runs“, wenn die Sicherung zu einem anderen Durchgang gehört.
        // Sonst wäre er nach dem Wiederherstellen nicht mehr spielbar. Gibt null zurück, wenn es nichts zu parken gibt.
        private static string ParkenFuerRuns(string ordner, string gesicherterOrdner)
        {
            if (string.IsNullOrEmpty(AktuellerSpielordner) ||
                !File.Exists(Path.Combine(AktuellerSpielordner, @"BepInEx\plugins\NineKingsRuns.dll"))) return null;
            string laufend = Path.Combine(ordner, "GameSnapshot.json");
            string a = DurchgangKennung(laufend), b = DurchgangKennung(Spielstand.SpielstandDatei(gesicherterOrdner));
            if (a == null || a == b) return null;
            string runs = Path.Combine(ordner, "Runs");
            Directory.CreateDirectory(runs);
            string ziel = Path.Combine(runs, "Run_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_Launcher.json");
            File.Copy(laufend, ziel, false);
            return ziel;
        }

        private static string DurchgangKennung(string datei)
        {
            if (datei == null || !File.Exists(datei)) return null;
            var m = Regex.Match(File.ReadAllText(datei), "\"Seed\"\\s*:\\s*(-?\\d+)");
            return m.Success ? m.Groups[1].Value : null;
        }

        private void StandSpalteZeichnen(object sender, DrawListViewSubItemEventArgs e)
        {
            bool gewaehlt = e.Item.Selected;
            Color hg = gewaehlt ? _o.Auswahl : (e.ItemIndex % 2 == 1 ? Color.FromArgb(25, 40, 44) : _o.Flaeche);
            using (var b = new SolidBrush(hg)) e.Graphics.FillRectangle(b, e.Bounds);
            if (gewaehlt && e.ColumnIndex == 0)
                using (var b = new SolidBrush(_o.Akzent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y, S(4), e.Bounds.Height);
            Color farbe = e.ColumnIndex == 1 ? (gewaehlt ? _o.Akzent : _o.Text) : (e.ColumnIndex >= 4 ? _o.TextGedimmt : _o.Text);
            var r = new Rectangle(e.Bounds.X + S(e.ColumnIndex == 0 ? 12 : 6), e.Bounds.Y, e.Bounds.Width - S(8), e.Bounds.Height);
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
