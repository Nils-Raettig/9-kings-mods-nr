using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // Lädt die Schrift des Spiels (TauSans) direkt aus den Spieldateien.
    // Beim ersten Start wird sie gesucht und neben dem Launcher als TauSans.ttf abgelegt.
    internal static class Spielschrift
    {
        public const string Name = "TauSans";
        private static readonly PrivateFontCollection Sammlung = new PrivateFontCollection();
        private static FontFamily _familie;
        private static bool _versucht;

        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, ref uint pcFonts);

        public static FontFamily Familie(string spielordner)
        {
            if (_versucht) return _familie;
            _versucht = true;
            try
            {
                string cache = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Name + ".ttf");
                byte[] daten = null;
                if (File.Exists(cache)) daten = File.ReadAllBytes(cache);
                if (daten == null && !string.IsNullOrEmpty(spielordner))
                {
                    daten = AusSpielLesen(Path.Combine(spielordner, "9Kings_Data"));
                    if (daten != null) { try { File.WriteAllBytes(cache, daten); } catch { } }
                }
                if (daten == null) return null;

                IntPtr p = Marshal.AllocCoTaskMem(daten.Length);
                Marshal.Copy(daten, 0, p, daten.Length);
                uint anzahl = 0;
                AddFontMemResourceEx(p, (uint)daten.Length, IntPtr.Zero, ref anzahl); // für GDI (Listen, Textfelder)
                Sammlung.AddMemoryFont(p, daten.Length);                                // für GDI+
                if (Sammlung.Families.Length > 0) _familie = Sammlung.Families[0];
            }
            catch { _familie = null; }
            return _familie;
        }

        private static byte[] AusSpielLesen(string datenOrdner)
        {
            if (!Directory.Exists(datenOrdner)) return null;
            var dateien = new List<string>(Directory.GetFiles(datenOrdner, "sharedassets*.assets"));
            dateien.Sort(StringComparer.OrdinalIgnoreCase);
            dateien.Add(Path.Combine(datenOrdner, "resources.assets"));
            foreach (string d in dateien)
            {
                if (!File.Exists(d)) continue;
                byte[] alles;
                try { alles = File.ReadAllBytes(d); } catch { continue; }
                byte[] f = SchriftSuchen(alles);
                if (f != null) return f;
            }
            return null;
        }

        private static ushort U16(byte[] b, int i) { return (ushort)((b[i] << 8) | b[i + 1]); }
        private static uint U32(byte[] b, int i) { return (uint)((b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3]); }

        // Sucht eingebettete TrueType-Dateien und gibt die mit dem Namen TauSans zurück.
        private static byte[] SchriftSuchen(byte[] b)
        {
            for (int i = 0; i + 12 < b.Length; i++)
            {
                if (b[i] != 0 || b[i + 1] != 1 || b[i + 2] != 0 || b[i + 3] != 0) continue;
                int n = U16(b, i + 4);
                if (n < 4 || n > 40 || i + 12 + 16 * n > b.Length) continue;
                bool ok = true;
                long ende = 0;
                int nameOff = -1, nameLen = 0;
                for (int t = 0; t < n && ok; t++)
                {
                    int e = i + 12 + 16 * t;
                    for (int k = 0; k < 4; k++) if (b[e + k] < 32 || b[e + k] > 126) ok = false;
                    uint off = U32(b, e + 8), len = U32(b, e + 12);
                    if (off > 50000000 || len > 50000000) ok = false;
                    if (b[e] == 'n' && b[e + 1] == 'a' && b[e + 2] == 'm' && b[e + 3] == 'e') { nameOff = (int)off; nameLen = (int)len; }
                    ende = Math.Max(ende, (long)off + len);
                }
                if (!ok || nameOff < 0 || i + ende > b.Length) continue;
                string name = Encoding.ASCII.GetString(b, i + nameOff, Math.Min(nameLen, 4000)).Replace("\0", "");
                if (name.IndexOf(Name, StringComparison.Ordinal) < 0) { i += (int)Math.Max(1, ende - 1); continue; }
                var f = new byte[ende];
                Array.Copy(b, i, f, 0, (int)ende);
                return f;
            }
            return null;
        }
    }

    // Farben und Schriften der beiden Optiken.
    internal sealed class Optik
    {
        public bool Spiel;
        public Color Hintergrund, Flaeche, FlaecheHell, Rand, Text, TextGedimmt, Akzent, AkzentText, Titel, Auswahl;
        public float Faktor = 1f;
        public Font Basis, Klein, Ueberschrift, Gross, Knopf, StartKnopf, Fliesstext, FliesstextKlein, FliesstextTitel;

        public static Optik Erzeugen(bool spiel, FontFamily schrift, float k)
        {
            var o = new Optik();
            o.Spiel = spiel;
            o.Faktor = k;
            if (o.Spiel)
            {
                // Farben wie in den Menüs der Mods: dunkles Petrol, Minzrand, Gold als Akzent
                o.Hintergrund = Color.FromArgb(14, 19, 22);
                o.Flaeche = Color.FromArgb(21, 34, 38);
                o.FlaecheHell = Color.FromArgb(30, 52, 56);
                o.Rand = Color.FromArgb(120, 204, 163);
                o.Text = Color.FromArgb(237, 242, 235);
                o.TextGedimmt = Color.FromArgb(150, 168, 163);
                o.Akzent = Color.FromArgb(255, 204, 82);
                o.AkzentText = Color.FromArgb(46, 31, 5);
                o.Titel = Color.FromArgb(255, 204, 82);
                o.Auswahl = Color.FromArgb(38, 72, 70);
                FontFamily f = schrift ?? new FontFamily("Segoe UI");
                o.Basis = new Font(f, 11f * k);
                o.Klein = new Font(f, 10f * k);
                o.Ueberschrift = new Font(f, 13f * k);
                o.Gross = new Font(f, 20f * k);
                o.Knopf = new Font(f, 11f * k);
                o.StartKnopf = new Font(f, 15f * k);
                o.Fliesstext = new Font(f, 11f * k);
                o.FliesstextKlein = new Font(f, 10f * k);
                o.FliesstextTitel = new Font(f, 15f * k);
            }
            else
            {
                o.Hintergrund = SystemColors.Control;
                o.Flaeche = SystemColors.Window;
                o.FlaecheHell = SystemColors.Window;
                o.Rand = SystemColors.ControlDark;
                o.Text = SystemColors.WindowText;
                o.TextGedimmt = SystemColors.GrayText;
                o.Akzent = SystemColors.Highlight;
                o.AkzentText = SystemColors.HighlightText;
                o.Titel = Color.FromArgb(20, 90, 110);
                o.Auswahl = SystemColors.Highlight;
                o.Basis = new Font("Segoe UI", 9.75f * k);
                o.Klein = new Font("Segoe UI", 9f * k);
                o.Ueberschrift = new Font("Segoe UI Semibold", 13f * k);
                o.Gross = new Font("Segoe UI Semibold", 15f * k);
                o.Knopf = new Font("Segoe UI", 9.75f * k);
                o.StartKnopf = new Font("Segoe UI Semibold", 12f * k);
                o.Fliesstext = new Font("Segoe UI", 10f * k);
                o.FliesstextKlein = new Font("Segoe UI", 9f * k, FontStyle.Italic);
                o.FliesstextTitel = new Font("Segoe UI Semibold", 15f * k);
            }
            return o;
        }
    }

    // Häkchen, dessen Kästchen mit der Schrift mitwächst (das Windows-Kästchen bleibt sonst immer gleich klein).
    internal sealed class HakenKasten : CheckBox
    {
        public Color KastenFarbe = SystemColors.Window, KastenRand = SystemColors.ControlDarkDark,
            HakenFarbe = SystemColors.ControlText, KastenAnFarbe = SystemColors.Window;

        public HakenKasten()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        private int Kasten { get { return Math.Max(13, (int)Math.Round(Font.GetHeight() * 0.8f)); } }
        private int Abstand { get { return Math.Max(4, Kasten / 2); } }

        public override Size GetPreferredSize(Size proposed)
        {
            int k = Kasten + Abstand;
            Size t;
            if (proposed.Width > k + 10 && proposed.Width < 100000)
                t = TextRenderer.MeasureText(Text, Font, new Size(proposed.Width - k, int.MaxValue), TextFormatFlags.WordBreak);
            else
                t = TextRenderer.MeasureText(Text, Font);
            return new Size(k + t.Width + 2, Math.Max(Kasten, t.Height) + 4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color hg = BackColor;
            if (hg.A < 255 && Parent != null) hg = Parent.BackColor;
            using (var b = new SolidBrush(hg)) g.FillRectangle(b, ClientRectangle);
            int k = Kasten;
            var box = new Rectangle(1, (Height - k) / 2, k - 1, k - 1);
            using (var b = new SolidBrush(Checked ? KastenAnFarbe : KastenFarbe)) g.FillRectangle(b, box);
            using (var p = new Pen(KastenRand, Math.Max(1f, k / 14f))) g.DrawRectangle(p, box);
            if (Checked)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = new Pen(HakenFarbe, Math.Max(1.6f, k / 7f)))
                    g.DrawLines(p, new[]
                    {
                        new PointF(box.X + k * 0.22f, box.Y + k * 0.53f),
                        new PointF(box.X + k * 0.42f, box.Y + k * 0.74f),
                        new PointF(box.X + k * 0.80f, box.Y + k * 0.28f)
                    });
                g.SmoothingMode = SmoothingMode.Default;
            }
            var tr = new Rectangle(k + Abstand, 0, Math.Max(1, Width - k - Abstand), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(tr.X - 2, 1, Math.Min(tr.Width, TextRenderer.MeasureText(Text, Font).Width + 4), Height - 2));
        }
    }

    // Einfacher Ersatz für TabControl, damit sich der Rahmen in der Spiel-Optik einfärben lässt.
    internal sealed class Seiten : Panel
    {
        public readonly List<Panel> TabPages = new List<Panel>();
        private int _index = -1;
        public event EventHandler SelectedIndexChanged;
        public int TabCount { get { return TabPages.Count; } }

        public void Hinzufuegen(Panel p)
        {
            p.Dock = DockStyle.Fill;
            p.Visible = TabPages.Count == 0;
            TabPages.Add(p);
            Controls.Add(p);
            if (_index < 0) _index = 0;
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (value < 0 || value >= TabPages.Count || value == _index) return;
                _index = value;
                for (int i = 0; i < TabPages.Count; i++) TabPages[i].Visible = i == value;
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
    }

    // ListView mit Doppelpufferung, damit selbst gezeichnete Zeilen beim Überfahren nicht flackern.
    internal sealed class GlattListe : ListView
    {
        public GlattListe()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
        }
    }

    internal sealed partial class Hauptfenster
    {
        internal static int BreiteVorgabe; // nur für Testläufe: Fensterbreite in Pixeln
        private Optik _o;
        private bool _groesseGesetzt;
        private readonly ImageList _zeilenHoehe = new ImageList();

        // Grundgröße nach Bildschirmauflösung (Bezug 1080 Zeilen), etwas größer als bisher, dazu die Stufe von Schrift - / +.
        private float SchriftFaktor()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            try { b = Screen.FromPoint(Cursor.Position).Bounds; } catch { }
            float auto = Math.Max(1f, Math.Min(2.2f, b.Height / 1080f)) * 1.3f;
            return auto * (1f + 0.1f * _einst.SchriftStufe);
        }

        private void SchriftAendern(int schritt)
        {
            int neu = Math.Max(-5, Math.Min(12, _einst.SchriftStufe + schritt));
            if (neu == _einst.SchriftStufe) return;
            int alt = _einst.SchriftStufe;
            Rectangle vorher = Bounds;
            _einst.SchriftStufe = neu;
            OptikAnwenden();
            // Größer nur, solange alles auf den Bildschirm passt (sonst würden Listen und Knöpfe verdeckt)
            if (neu > alt && !InhaltPasst())
            {
                _einst.SchriftStufe = alt;
                OptikAnwenden();
                if (Bounds != vorher) { Bounds = vorher; Anordnen(); }
                System.Media.SystemSounds.Beep.Play();
                return;
            }
            _einst.Speichern();
        }

        private int S(float wert) { return (int)Math.Round(wert * (_o != null ? _o.Faktor : 1f)); }

        // Knopfgröße aus der Schrift: Text messen, Innenabstand wächst mit der Schriftgröße mit
        private Size KnopfMass(Button b)
        {
            Size t = TextRenderer.MeasureText(string.IsNullOrEmpty(b.Text) ? " " : b.Text, b.Font);
            return new Size(t.Width + S(26) + 4, Math.Max(S(30), t.Height + S(14)));
        }

        private void KnopfAnpassen(Button b)
        {
            if (b.AutoSize) b.AutoSize = false;
            Size s = KnopfMass(b);
            if (b.Size != s) b.Size = s;
        }

        // Höhe eines umbrechenden Textes bei gegebener Breite
        private static int TextHoehe(string text, Font f, int breite)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return TextRenderer.MeasureText(text, f, new Size(Math.Max(10, breite), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
        }

        // Höhe einer Knopfleiste (FlowLayoutPanel), die bei wenig Platz in mehrere Reihen umbricht
        private int LeistenHoehe(FlowLayoutPanel leiste, int minimum)
        {
            int w = leiste.ClientSize.Width;
            if (w <= 0) return minimum;
            int h = leiste.GetPreferredSize(new Size(w, 0)).Height;
            return Math.Max(minimum, h - S(4));
        }

        // Kopfknöpfe von rechts nach links
        private Button[] KopfKnoepfe { get { return new[] { _ordnerKnopf, _versionKnopf, _optikKnopf, _schriftPlus, _schriftMinus }; } }

        private int KopfReiheBreite()
        {
            int b = 0;
            foreach (Button k in KopfKnoepfe) b += KnopfMass(k).Width + (k == _schriftPlus ? S(4) : S(10));
            return b - S(10);
        }

        private int TitelLinks { get { return _o.Spiel && _logo.Image != null ? S(14) + S(52) + S(12) : S(14); } }

        // Minimiert ist das Fenster 0 Pixel breit. Würde es dabei neu angeordnet, bekäme der Fuß eine viel zu große Höhe.
        // Außerdem verwirft WinForms Höhenänderungen, die Anordnen() mitten im Layout des Fensters vornimmt: Der Fuß läge
        // dann an der alten Stelle hinter der Liste und alle Schaltflächen darin wären verdeckt. Deshalb hier nachlegen.
        protected override void OnLayout(LayoutEventArgs e)
        {
            if (WindowState == FormWindowState.Minimized || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            base.OnLayout(e);
            for (int runde = 0; runde < 3 && !BereicheLueckenlos(); runde++) base.OnLayout(e);
        }

        // Kopf, Reiter, Inhalt und Fuß müssen genau aneinander anschließen
        private bool BereicheLueckenlos()
        {
            return _kopf.Top == 0 && _tabLeiste.Top == _kopf.Bottom && _tabs.Top == _tabLeiste.Bottom
                && _fuss.Top == _tabs.Bottom && _fuss.Bottom == ClientSize.Height;
        }

        private bool _ordnet, _nochmalOrdnen;
        private int _reiterMinBreite;

        // Positionen und Größen passend zur Schriftgröße
        private void Anordnen()
        {
            if (_o == null) return;
            if (_ordnet) { _nochmalOrdnen = true; return; }
            _ordnet = true;
            try
            {
                for (int runde = 0; runde < 3; runde++)
                {
                    _nochmalOrdnen = false;
                    AnordnenEinmal();
                    if (!_nochmalOrdnen) break;
                }
            }
            finally { _ordnet = false; }
        }

        private void AnordnenEinmal()
        {
            int pad = S(14);
            foreach (Button b in _alleKnoepfe) KnopfAnpassen(b);

            // Kopf
            _logo.Size = new Size(S(52), S(52));
            int titelH = _titel.PreferredHeight, ordnerH = _ordnerLabel.PreferredHeight;
            int knopfH = 0;
            foreach (Button b in KopfKnoepfe) knopfH = Math.Max(knopfH, b.Height);
            int kopfW = _kopf.ClientSize.Width;
            int titelX = TitelLinks;
            int titelB = _titel.PreferredWidth;
            // Passen die Knöpfe rechts neben Titel und Ordnerzeile? Sonst kommen sie in eigene Reihen darunter.
            bool eineReihe = titelX + titelB + S(16) + KopfReiheBreite() <= kopfW - pad;
            int textH = titelH + ordnerH + S(2);
            int obenH, kopfH;
            var reihen = new List<List<Button>>();
            if (eineReihe)
            {
                kopfH = Math.Max(Math.Max(S(72), textH + S(16)), knopfH + S(20));
                obenH = kopfH;
                reihen.Add(new List<Button>(KopfKnoepfe));
            }
            else
            {
                obenH = Math.Max(S(64), textH + S(14));
                int frei = Math.Max(S(60), kopfW - 2 * pad);
                var reihe = new List<Button>();
                int belegt = 0;
                var linksNachRechts = new List<Button>(KopfKnoepfe);
                linksNachRechts.Reverse();
                foreach (Button b in linksNachRechts)
                {
                    int bedarf = b.Width + (reihe.Count == 0 ? 0 : S(10));
                    if (reihe.Count > 0 && belegt + bedarf > frei) { reihen.Add(reihe); reihe = new List<Button>(); belegt = 0; bedarf = b.Width; }
                    reihe.Add(b);
                    belegt += bedarf;
                }
                if (reihe.Count > 0) reihen.Add(reihe);
                kopfH = obenH + reihen.Count * (knopfH + S(8)) + S(4);
            }
            if (_kopf.Height != kopfH) _kopf.Height = kopfH;
            _logo.Location = new Point(pad, (obenH - _logo.Height) / 2);
            _titel.Location = new Point(titelX, (obenH - textH) / 2);
            _ordnerLabel.Location = new Point(_titel.Left + S(3), _titel.Top + titelH + S(2));
            int textRechts;
            if (eineReihe)
            {
                // Knöpfe rechts, mittig neben Titel und Ordnerzeile
                int knopfY = (kopfH - knopfH) / 2;
                int x = kopfW - pad;
                foreach (Button b in KopfKnoepfe)
                {
                    x -= b.Width;
                    b.Location = new Point(x, knopfY + (knopfH - b.Height) / 2);
                    x -= b == _schriftPlus ? S(4) : S(10);
                }
                textRechts = x;
            }
            else
            {
                textRechts = kopfW - pad;
                int y = obenH;
                foreach (var reihe in reihen)
                {
                    // Reihe von links nach rechts, rechtsbündig
                    int breite = 0;
                    for (int i = 0; i < reihe.Count; i++) breite += reihe[i].Width + (i == 0 ? 0 : (reihe[i - 1] == _schriftMinus ? S(4) : S(10)));
                    int x = kopfW - pad - breite;
                    for (int i = 0; i < reihe.Count; i++)
                    {
                        if (i > 0) x += reihe[i - 1] == _schriftMinus ? S(4) : S(10);
                        reihe[i].Location = new Point(x, y + (knopfH - reihe[i].Height) / 2);
                        x += reihe[i].Width;
                    }
                    y += knopfH + S(8);
                }
            }
            // Langer Ordnerpfad darf nicht unter die Knöpfe laufen: kürzen mit "…"
            int platz = textRechts - _ordnerLabel.Left - S(6);
            _ordnerLabel.AutoSize = false;
            _ordnerLabel.AutoEllipsis = true;
            _ordnerLabel.Size = new Size(Math.Max(S(40), Math.Min(TextRenderer.MeasureText(_ordnerLabel.Text, _ordnerLabel.Font).Width + S(8), platz)), ordnerH);

            // Reiter: Höhe und Breite nach Schrift, bei wenig Platz schmaler
            int reiterH = S(40);
            var reiterB = new int[_reiterKnoepfe.Length];
            var reiterMin = new int[_reiterKnoepfe.Length];
            int[] grund = { 150, 200, 170 };
            int summe = 0, summeMin = 0;
            for (int i = 0; i < _reiterKnoepfe.Length; i++)
            {
                Size t = TextRenderer.MeasureText(_reiterKnoepfe[i].Text, _reiterKnoepfe[i].Font);
                // Schlicht: der aktive Reiter ist halbfett, die Breite reicht für beide Schriftschnitte
                if (!_o.Spiel) using (var f = new Font("Segoe UI Semibold", 10.5f * _o.Faktor)) t = new Size(Math.Max(t.Width, TextRenderer.MeasureText(_reiterKnoepfe[i].Text, f).Width), t.Height);
                reiterH = Math.Max(reiterH, t.Height + S(14));
                reiterB[i] = Math.Max(S(grund[Math.Min(i, 2)]), t.Width + S(48));
                reiterMin[i] = t.Width + S(20);
                summe += reiterB[i] + S(6);
                summeMin += reiterMin[i] + S(6);
            }
            _reiterMinBreite = summeMin + 2 * pad;
            int reiterPlatz = _tabLeiste.ClientSize.Width - 2 * pad;
            if (summe > reiterPlatz)
                for (int i = 0; i < reiterB.Length; i++) reiterB[i] = reiterMin[i];
            int rx = pad;
            for (int i = 0; i < _reiterKnoepfe.Length; i++)
            {
                _reiterKnoepfe[i].Bounds = new Rectangle(rx, S(8), reiterB[i], reiterH);
                rx += reiterB[i] + S(6);
            }
            int leisteH = S(8) + reiterH;
            if (_tabLeiste.Height != leisteH) _tabLeiste.Height = leisteH;
            _tabs.TabPages[0].Padding = new Padding(pad, S(6), pad, S(6));
            _tabs.TabPages[1].Padding = new Padding(pad, S(10), pad, S(6));
            var r2 = _reiterKnoepfe[_reiterKnoepfe.Length - 1];
            // Info-Feld rechts neben den Reitern
            if (_kiInfo.Parent == null) _tabLeiste.Controls.Add(_kiInfo);
            _kiInfo.Font = _o.Klein;
            _kiInfo.ForeColor = _o.TextGedimmt;
            _kiInfo.BackColor = _tabLeiste.BackColor;
            _kiInfo.Location = new Point(_tabLeiste.ClientSize.Width - pad - _kiInfo.PreferredWidth, S(8) + (reiterH - _kiInfo.PreferredHeight) / 2);
            _kiInfo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _kiInfo.Visible = _kiInfo.Left > r2.Right + S(10);

            // Hinweis über der Liste: Text und Schalter nebeneinander, bei wenig Platz untereinander
            HinweisAnordnen();
            _spaltenKopf.Height = S(32);
            foreach (Control c in _knoepfeLeiste.Controls) c.Margin = new Padding(0, 0, S(8), S(6));
            _knoepfeLeiste.Padding = new Padding(0, S(8), 0, 0);
            int kl = LeistenHoehe(_knoepfeLeiste, S(52));
            if (_knoepfeLeiste.Height != kl) _knoepfeLeiste.Height = kl;
            SpielstaendeAnordnen();

            // Fuß
            Size st = TextRenderer.MeasureText(_start.Text, _start.Font);
            _start.Size = new Size(Math.Max(S(210), st.Width + S(40)), Math.Max(S(48), st.Height + S(18)));
            int scH, gaH;
            // Zwei Spielstand-Knöpfe über "Spiel starten"
            int reiheH = Math.Max(_neuStandKnopf.Height, _holeStandKnopf.Height);
            int rechts = _fuss.ClientSize.Width - pad;
            int freiF = Math.Max(S(100), _fuss.ClientSize.Width - 2 * pad);
            // Platzbedarf: links Hinweis zu den Mods und die beiden Häkchen, rechts die Knöpfe.
            // Passt beides nicht nebeneinander (z. B. 4K mit 150 % Skalierung), kommen die Knöpfe nach oben
            // und der Hinweis mit den Häkchen darunter, damit nichts überdeckt wird.
            int linksB = FussLinksBreite();
            int reihe1B = _neuStandKnopf.Width + S(8) + _holeStandKnopf.Width;
            int reihe2B = _uebernehmen.Width + S(14) + _start.Width;
            bool nebeneinander = linksB + S(24) + Math.Max(reihe1B, reihe2B) <= freiF;
            bool knoepfeUntereinander = !nebeneinander && reihe1B > freiF;
            bool startUntereinander = !nebeneinander && reihe2B > freiF;
            Size maxStatus = nebeneinander ? Size.Empty : new Size(freiF, 0);
            if (_status.MaximumSize != maxStatus) _status.MaximumSize = maxStatus;
            foreach (CheckBox cb in new[] { _galaxy, _schliessen })
            {
                Size m = HakenMass(cb, nebeneinander ? int.MaxValue : freiF);
                if (cb.AutoSize) cb.AutoSize = false;
                if (cb.Size != m) cb.Size = m;
            }
            int stH = _status.PreferredSize.Height;
            scH = _schliessen.Height; gaH = _galaxy.Height;
            int knoepfeH = S(10)
                + (knoepfeUntereinander ? _neuStandKnopf.Height + S(6) + _holeStandKnopf.Height : reiheH) + S(8)
                + (startUntereinander ? _uebernehmen.Height + S(8) : 0) + _start.Height;
            int linksH = stH + gaH + scH + S(10);
            int fussH = nebeneinander
                ? Math.Max(knoepfeH + S(12), linksH + S(16))
                : knoepfeH + S(12) + linksH + S(10);
            if (_fuss.Height != fussH) _fuss.Height = fussH;
            int y2;
            if (knoepfeUntereinander)
            {
                _neuStandKnopf.Location = new Point(rechts - _neuStandKnopf.Width, S(10));
                _holeStandKnopf.Location = new Point(rechts - _holeStandKnopf.Width, _neuStandKnopf.Bottom + S(6));
                y2 = _holeStandKnopf.Bottom + S(8);
            }
            else
            {
                _holeStandKnopf.Location = new Point(rechts - _holeStandKnopf.Width, S(10));
                _neuStandKnopf.Location = new Point(_holeStandKnopf.Left - S(8) - _neuStandKnopf.Width, S(10));
                y2 = S(10) + reiheH + S(8);
            }
            if (startUntereinander)
            {
                _uebernehmen.Location = new Point(rechts - _uebernehmen.Width, y2);
                _start.Location = new Point(rechts - _start.Width, _uebernehmen.Bottom + S(8));
            }
            else
            {
                _start.Location = new Point(rechts - _start.Width, y2);
                _uebernehmen.Location = new Point(_start.Left - S(14) - _uebernehmen.Width, _start.Top + (_start.Height - _uebernehmen.Height) / 2);
            }
            int linksY = nebeneinander ? (fussH - linksH) / 2 : _start.Bottom + S(12);
            _status.Location = new Point(pad, linksY);
            _galaxy.Location = new Point(pad, _status.Top + stH + S(6));
            _schliessen.Location = new Point(pad, _galaxy.Bottom + S(4));
        }

        // Größe eines Häkchens mit Text; reicht die Breite nicht, bricht der Text um
        private Size HakenMass(CheckBox cb, int maxB)
        {
            Size natur = cb.GetPreferredSize(Size.Empty);
            if (natur.Width <= maxB) return natur;
            return new Size(maxB, cb.GetPreferredSize(new Size(maxB, 0)).Height);
        }

        private void HinweisAnordnen()
        {
            if (_hinweisText.Dock != DockStyle.None) { _hinweisText.Dock = DockStyle.None; _hinweisText.AutoSize = false; }
            if (_mausTip.Dock != DockStyle.None) { _mausTip.Dock = DockStyle.None; _mausTip.AutoSize = false; _mausTip.TextAlign = ContentAlignment.MiddleLeft; }
            int w = _hinweis.ClientSize.Width;
            if (w <= 0) return;
            Size mt = _mausTip.GetPreferredSize(Size.Empty);
            int textB = TextRenderer.MeasureText(_hinweisText.Text, _hinweisText.Font).Width + S(6);
            int h;
            if (textB + S(16) + mt.Width <= w)
            {
                h = Math.Max(S(34), Math.Max(mt.Height, _hinweisText.PreferredHeight) + S(8));
                _hinweisText.Bounds = new Rectangle(0, 0, w - mt.Width - S(16), h);
                _mausTip.Bounds = new Rectangle(w - mt.Width, (h - mt.Height) / 2, mt.Width, mt.Height);
            }
            else
            {
                int th = TextHoehe(_hinweisText.Text, _hinweisText.Font, w) + S(4);
                _hinweisText.Bounds = new Rectangle(0, S(4), w, th);
                int mh = _mausTip.GetPreferredSize(new Size(w, 0)).Height;
                _mausTip.Bounds = new Rectangle(0, _hinweisText.Bottom + S(2), w, mh);
                h = _mausTip.Bottom + S(6);
            }
            if (_hinweis.Height != h) _hinweis.Height = h;
        }

        // Breite der linken Spalte im Fuß (Hinweis zu den Mods, Häkchen); der Hinweis einzeilig gemessen
        private int FussLinksBreite()
        {
            int statusB = string.IsNullOrEmpty(_status.Text) ? 0 : TextRenderer.MeasureText(_status.Text, _status.Font).Width + S(4);
            return Math.Max(statusB, Math.Max(HakenMass(_galaxy, int.MaxValue).Width, HakenMass(_schliessen, int.MaxValue).Width));
        }

        // Fensterbreite, bei der Fuß-Hinweis und Knöpfe nebeneinander passen
        private int FussWunschBreite()
        {
            int reihe1B = KnopfMass(_neuStandKnopf).Width + S(8) + KnopfMass(_holeStandKnopf).Width;
            int startB = Math.Max(S(210), TextRenderer.MeasureText(_start.Text, _start.Font).Width + S(40));
            int reihe2B = KnopfMass(_uebernehmen).Width + S(14) + startB;
            int links = Math.Max(_galaxy.GetPreferredSize(Size.Empty).Width, _schliessen.GetPreferredSize(Size.Empty).Width);
            return 2 * S(14) + links + S(24) + Math.Max(reihe1B, reihe2B) + S(4);
        }

        // Mindesthöhe des Fensterinhalts: Kopf, Reiter, Fuß und die Listen mit wenigstens einigen Zeilen
        private int InhaltMindestHoehe()
        {
            int zeile = Math.Min(255, (int)(_o.Basis.GetHeight() * 1.75f));
            int kopfzeile = _o.Spiel ? _spaltenKopf.Height : zeile;
            int tab0 = _tabs.TabPages[0].Padding.Vertical + _hinweis.Height + _knoepfeLeiste.Height + kopfzeile + 3 * zeile + 6;
            int tab2 = _standTab.Padding.Vertical + _standAktuell.Height + _standHinweis.Height + _standKnoepfe.Height + kopfzeile + 2 * zeile + 6;
            int tab1 = _tabs.TabPages[1].Padding.Vertical + 4 * zeile;
            return _kopf.Height + _tabLeiste.Height + Math.Max(tab0, Math.Max(tab1, tab2)) + _fuss.Height;
        }

        // Mindestbreite: Reiter, Titel und der breiteste Knopf müssen passen
        private int InhaltMindestBreite()
        {
            int b = Math.Max(_reiterMinBreite, TitelLinks + _titel.PreferredWidth + S(14));
            foreach (Button k in _alleKnoepfe) b = Math.Max(b, k.Width + 2 * S(14));
            b = Math.Max(b, _start.Width + 2 * S(14));
            return b;
        }

        // Passt alles auf den Bildschirm? Sonst ist die Schrift zu groß für diesen Bildschirm.
        private bool InhaltPasst()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int randH = Height - ClientSize.Height, randB = Width - ClientSize.Width;
            int maxH = area.Height * 92 / 100 - randH, maxB = area.Width * 92 / 100 - randB;
            return InhaltMindestHoehe() <= maxH && InhaltMindestBreite() <= maxB;
        }

        // Fenster mindestens so groß machen, dass der Inhalt Platz hat (soweit der Bildschirm reicht)
        private void FensterAnInhalt()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int randH = Height - ClientSize.Height, randB = Width - ClientSize.Width;
            int maxH = area.Height * 92 / 100 - randH, maxB = area.Width * 92 / 100 - randB;
            int needH = Math.Min(InhaltMindestHoehe(), maxH), needB = Math.Min(InhaltMindestBreite(), maxB);
            var min = new Size(Math.Max(Math.Min(S(640), maxB), needB) + randB, needH + randH);
            if (Hauptfenster.BreiteVorgabe > 0) min.Width = Math.Min(min.Width, Hauptfenster.BreiteVorgabe + randB);
            if (MinimumSize != min) MinimumSize = min;
            if (ClientSize.Height < needH || (ClientSize.Width < needB && Hauptfenster.BreiteVorgabe <= 0))
                ClientSize = new Size(Math.Max(ClientSize.Width, Hauptfenster.BreiteVorgabe > 0 ? 0 : needB), Math.Max(ClientSize.Height, needH));
            var fb = Bounds;
            if (fb.Right > area.Right) fb.X = Math.Max(area.X, area.Right - fb.Width);
            if (fb.Bottom > area.Bottom) fb.Y = Math.Max(area.Y, area.Bottom - fb.Height);
            if (fb != Bounds && IsHandleCreated) Bounds = fb;
        }

        // Fensterbreite, bei der Titel und Kopfknöpfe in eine Reihe passen
        private int KopfWunschBreite()
        {
            return TitelLinks + _titel.PreferredWidth + S(16) + KopfReiheBreite() + S(14) + S(4);
        }

        private void UebernehmenFaerben(int offen)
        {
            if (_o == null) return;
            if (!_o.Spiel) { _uebernehmen.Enabled = offen > 0; return; }
            // In der Spiel-Optik nie grau "deaktiviert" (schlecht lesbar), sondern gedimmt oder golden hervorgehoben
            _uebernehmen.Enabled = true;
            _uebernehmen.Cursor = offen > 0 ? Cursors.Hand : Cursors.Default;
            _uebernehmen.ForeColor = offen > 0 ? _o.Akzent : _o.TextGedimmt;
            _uebernehmen.BackColor = offen > 0 ? _o.FlaecheHell : _o.Flaeche;
            _uebernehmen.FlatAppearance.BorderColor = offen > 0 ? _o.Akzent : Color.FromArgb(70, 100, 95);
            _uebernehmen.FlatAppearance.BorderSize = offen > 0 ? 2 : 1;
            _uebernehmen.FlatAppearance.MouseOverBackColor = offen > 0 ? _o.Auswahl : _o.Flaeche;
        }

        private void OptikAnwenden()
        {
            _o = Optik.Erzeugen(_einst.SpielOptik, _einst.SpielOptik ? Spielschrift.Familie(_spiel) : null, SchriftFaktor());
            bool spiel = _o.Spiel;
            SuspendLayout();

            BackColor = _o.Hintergrund;
            ForeColor = _o.Text;
            Font = _o.Basis;

            foreach (Control c in new Control[] { _kopf, _fuss, _tabLeiste, _hinweis, _knoepfeLeiste })
            {
                c.BackColor = _o.Hintergrund;
                c.ForeColor = _o.Text;
            }
            _titel.Font = _o.Gross;
            _titel.ForeColor = spiel ? _o.Titel : _o.Text;
            _ordnerLabel.Font = _o.Klein;
            _ordnerLabel.ForeColor = _o.TextGedimmt;
            _hinweisText.ForeColor = _o.TextGedimmt;
            _hinweisText.Font = _o.Basis;
            _status.ForeColor = _o.Text;
            _status.Font = _o.Basis;

            foreach (Panel p in _tabs.TabPages) { p.BackColor = _o.Hintergrund; p.ForeColor = _o.Text; }
            _tabs.BackColor = _o.Hintergrund;
            _logo.Visible = spiel && _logo.Image != null;
            _titel.Left = spiel && _logo.Image != null ? 76 : 12;
            _ordnerLabel.Left = _titel.Left + 3;
            ReiterKnoepfeFaerben();

            foreach (Button b in _alleKnoepfe) KnopfStil(b, false);
            KnopfStil(_start, true);
            _start.Font = _o.StartKnopf;
            _start.Text = spiel ? "Spiel starten" : "▶  Spiel starten";
            PlattformTexte();
            _optikKnopf.Text = spiel ? "Optik: Spiel" : "Optik: Schlicht";

            foreach (HakenKasten cb in new[] { _mausTip, _schliessen, _galaxy })
            {
                cb.Font = _o.Basis;
                cb.ForeColor = spiel ? _o.Text : SystemColors.ControlText;
                cb.BackColor = _o.Hintergrund;
                cb.KastenFarbe = spiel ? _o.Hintergrund : SystemColors.Window;
                cb.KastenAnFarbe = spiel ? _o.Akzent : SystemColors.Window;
                cb.KastenRand = spiel ? _o.Rand : SystemColors.ControlDarkDark;
                cb.HakenFarbe = spiel ? _o.AkzentText : SystemColors.ControlText;
                cb.Invalidate();
            }

            // Auch in der schlichten Optik eigene Kästchen zeichnen, damit sie mit der Schrift wachsen
            _fuellt = true;
            _liste.CheckBoxes = false;
            _fuellt = false;
            _liste.OwnerDraw = true;
            _zeilenHoehe.ImageSize = new Size(1, Math.Min(255, (int)(_o.Basis.GetHeight() * 1.75f)));
            _liste.SmallImageList = _zeilenHoehe;
            if (_liste.Columns.Count >= 3)
            {
                _liste.Columns[0].Width = S(260);
                _liste.Columns[1].Width = S(95);
                _liste.Columns[2].Width = S(160);
            }
            _liste.HeaderStyle = spiel ? ColumnHeaderStyle.None : ColumnHeaderStyle.Nonclickable;
            _spaltenKopf.Visible = spiel;
            _spaltenKopf.BackColor = _o.Hintergrund;
            _liste.BackColor = _o.Flaeche;
            _liste.ForeColor = _o.Text;
            _liste.Font = _o.Basis;
            _liste.BorderStyle = spiel ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
            _listeRahmen.BackColor = spiel ? _o.Rand : _o.Hintergrund;
            _listeRahmen.Padding = new Padding(spiel ? 1 : 0);
            _liste.BorderStyle = spiel ? BorderStyle.None : BorderStyle.Fixed3D;

            _alle.BackColor = _o.Flaeche;
            _alleRahmen.BackColor = spiel ? _o.Rand : _o.Hintergrund;
            _alleRahmen.Padding = new Padding(spiel ? 1 : 0);
            _alle.Padding = new Padding(0);

            SpielstaendeOptik();
            LeistenOptik();
            _tip.OwnerDraw = spiel;
            _tip.BackColor = spiel ? _o.Flaeche : SystemColors.Info;
            _tip.ForeColor = spiel ? _o.Text : SystemColors.InfoText;

            // Fenstergröße beim Start bzw. beim Vergrößern der Schrift mitwachsen lassen
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int wunschB = Math.Max(S(880), Math.Max(FussWunschBreite(), KopfWunschBreite()));
            if (Hauptfenster.BreiteVorgabe > 0) wunschB = Hauptfenster.BreiteVorgabe;
            var wunsch = new Size(Math.Min(wunschB, area.Width * 92 / 100), Math.Min(S(620), area.Height * 92 / 100));
            MinimumSize = new Size(Math.Min(S(640), wunsch.Width), Math.Min(S(460), wunsch.Height));
            if (Hauptfenster.BreiteVorgabe > 0) MinimumSize = new Size(Math.Min(MinimumSize.Width, wunsch.Width), MinimumSize.Height);
            if (!_groesseGesetzt) { ClientSize = wunsch; _groesseGesetzt = true; }
            else if (ClientSize.Width < wunsch.Width || ClientSize.Height < wunsch.Height)
                ClientSize = new Size(Math.Max(ClientSize.Width, wunsch.Width), Math.Max(ClientSize.Height, wunsch.Height));
            // Fenster vollständig auf dem Bildschirm halten
            var fb = Bounds;
            fb.Width = Math.Min(fb.Width, area.Width);
            fb.Height = Math.Min(fb.Height, area.Height);
            if (fb.Right > area.Right) fb.X = area.Right - fb.Width;
            if (fb.Bottom > area.Bottom) fb.Y = area.Bottom - fb.Height;
            if (fb.X < area.X) fb.X = area.X;
            if (fb.Y < area.Y) fb.Y = area.Y;
            if (fb != Bounds && IsHandleCreated) Bounds = fb;

            ResumeLayout(true);
            Anordnen();
            FensterAnInhalt();
            Anordnen();
            LetzteSpalteFuellen();

            // Inhalte mit den neuen Farben neu aufbauen
            if (_mods != null)
            {
                foreach (ListViewItem it in _liste.Items) ZeileAktualisieren(it);
                ErklaerungenFuellen();
            }
            if (_mods != null) StatusAktualisieren();
            _spaltenKopf.Invalidate();
            _liste.Invalidate();
            Invalidate(true);
        }

        private void KnopfStil(Button b, bool haupt)
        {
            if (!_o.Spiel)
            {
                b.FlatStyle = FlatStyle.Standard;
                b.UseVisualStyleBackColor = true;
                b.BackColor = SystemColors.Control;
                b.ForeColor = SystemColors.ControlText;
                b.Font = _o.Knopf;
                b.Cursor = Cursors.Default;
                return;
            }
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.Font = _o.Knopf;
            b.Cursor = Cursors.Hand;
            if (haupt)
            {
                b.BackColor = _o.Akzent;
                b.ForeColor = _o.AkzentText;
                b.FlatAppearance.BorderColor = Color.FromArgb(255, 232, 160);
                b.FlatAppearance.BorderSize = 2;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 218, 120);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(222, 172, 60);
            }
            else
            {
                b.BackColor = _o.Flaeche;
                b.ForeColor = _o.Text;
                b.FlatAppearance.BorderColor = Color.FromArgb(90, 150, 125);
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.MouseOverBackColor = _o.FlaecheHell;
                b.FlatAppearance.MouseDownBackColor = _o.Auswahl;
            }
        }

        private void ReiterKnoepfeFaerben()
        {
            if (_o == null) return;
            for (int i = 0; i < _reiterKnoepfe.Length; i++)
            {
                var b = _reiterKnoepfe[i];
                bool aktiv = _tabs.SelectedIndex == i;
                if (!_o.Spiel)
                {
                    b.FlatStyle = FlatStyle.Standard;
                    b.UseVisualStyleBackColor = true;
                    b.Cursor = Cursors.Default;
                    b.Font = aktiv ? new Font("Segoe UI Semibold", 10.5f * _o.Faktor) : new Font("Segoe UI", 10.5f * _o.Faktor);
                    b.ForeColor = SystemColors.ControlText;
                    continue;
                }
                b.FlatStyle = FlatStyle.Flat;
                b.UseVisualStyleBackColor = false;
                b.Font = _o.Ueberschrift;
                b.Cursor = Cursors.Hand;
                b.BackColor = aktiv ? _o.FlaecheHell : _o.Hintergrund;
                b.ForeColor = aktiv ? _o.Akzent : _o.TextGedimmt;
                b.FlatAppearance.BorderColor = aktiv ? _o.Rand : Color.FromArgb(50, 70, 72);
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.MouseOverBackColor = _o.FlaecheHell;
                b.FlatAppearance.MouseDownBackColor = _o.Auswahl;
            }
        }

        // ---------- Liste in der Spiel-Optik selbst zeichnen ----------

        private void ListeKopfZeichnen(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            if (!_o.Spiel) { e.DrawDefault = true; return; }
            using (var hg = new SolidBrush(_o.Hintergrund)) e.Graphics.FillRectangle(hg, e.Bounds);
            using (var linie = new Pen(_o.Rand)) e.Graphics.DrawLine(linie, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            var r = new Rectangle(e.Bounds.X + (e.ColumnIndex == 0 ? 30 : 6), e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, _o.Klein, r, _o.Akzent,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        private void SpaltenKopfZeichnen(object sender, PaintEventArgs e)
        {
            if (_o == null) return;
            int x = 0;
            var h = _spaltenKopf.Height;
            using (var linie = new Pen(_o.Rand)) e.Graphics.DrawLine(linie, 0, h - 1, _spaltenKopf.Width, h - 1);
            for (int i = 0; i < _liste.Columns.Count; i++)
            {
                var c = _liste.Columns[i];
                int ein = i == 0 ? S(34) : S(6);
                TextRenderer.DrawText(e.Graphics, c.Text, _o.Klein, new Rectangle(x + ein, 0, c.Width - ein, h), _o.Akzent,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                x += c.Width;
            }
        }

        private void ListeEintragZeichnen(object sender, DrawListViewItemEventArgs e)
        {
            // Zeichnen passiert in ListeSpalteZeichnen
        }

        private void ListeSpalteZeichnen(object sender, DrawListViewSubItemEventArgs e)
        {
            var m = (ModEintrag)e.Item.Tag;
            bool gewaehlt = e.Item.Selected;
            bool maus = e.Item == _tipItem;
            bool spiel = _o.Spiel;
            Color hg = gewaehlt ? _o.Auswahl : (maus && spiel ? _o.FlaecheHell : _o.Flaeche);
            using (var b = new SolidBrush(hg)) e.Graphics.FillRectangle(b, e.Bounds);

            Color farbe = !spiel && gewaehlt ? SystemColors.HighlightText : (m.Gewuenscht ? _o.Text : _o.TextGedimmt);
            var r = e.Bounds;
            if (e.ColumnIndex == 0)
            {
                // Eigenes Kästchen an der Stelle des Windows-Hakens
                int bs = S(16); var box = new Rectangle(r.X + S(8), r.Y + (r.Height - bs) / 2, bs, bs);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color kastenHg = spiel ? (m.Gewuenscht ? _o.Akzent : _o.Hintergrund) : (m.NichtInDemo ? SystemColors.Control : SystemColors.Window);
                Color kastenRand = spiel ? (m.Gewuenscht ? Color.FromArgb(255, 232, 160) : _o.Rand) : SystemColors.ControlDarkDark;
                using (var fb = new SolidBrush(kastenHg)) e.Graphics.FillRectangle(fb, box);
                using (var p = new Pen(kastenRand, 1.5f)) e.Graphics.DrawRectangle(p, box);
                if (m.Gewuenscht)
                {
                    using (var p = new Pen(spiel ? _o.AkzentText : SystemColors.ControlText, 2.2f * _o.Faktor))
                    {
                        e.Graphics.DrawLines(p, new[]
                        {
                            new PointF(box.X + bs * 0.22f, box.Y + bs * 0.53f),
                            new PointF(box.X + bs * 0.42f, box.Y + bs * 0.74f),
                            new PointF(box.X + bs * 0.80f, box.Y + bs * 0.28f)
                        });
                    }
                }
                e.Graphics.SmoothingMode = SmoothingMode.Default;
                r = new Rectangle(r.X + S(34), r.Y, r.Width - S(34), r.Height);
            }
            else
            {
                r = new Rectangle(r.X + S(6), r.Y, r.Width - S(6), r.Height);
                if (spiel && e.ColumnIndex == 2 && m.Gewuenscht != m.Aktiv) farbe = _o.Akzent;
                else if (spiel && e.ColumnIndex == 2 && m.Aktiv) farbe = _o.Rand;
            }
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, spiel ? _o.Basis : (e.Item.Font ?? _o.Basis), r, farbe,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        // ---------- Hinweisfenster in der Spiel-Optik ----------

        private string _tipTitel = "";

        private void TipGroesse(object sender, PopupEventArgs e)
        {
            if (!_o.Spiel) return;
            string text = _tipText ?? "";
            Size t = TextRenderer.MeasureText(_tipTitel, _o.Ueberschrift);
            Size s = TextRenderer.MeasureText(text, _o.Klein);
            e.ToolTipSize = new Size(Math.Max(t.Width, s.Width) + 28, t.Height + s.Height + 28);
        }

        private void TipZeichnen(object sender, DrawToolTipEventArgs e)
        {
            var g = e.Graphics;
            var r = e.Bounds;
            using (var b = new SolidBrush(_o.Hintergrund)) g.FillRectangle(b, r);
            using (var p = new Pen(_o.Akzent, 2f)) g.DrawRectangle(p, new Rectangle(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3));
            Size t = TextRenderer.MeasureText(_tipTitel, _o.Ueberschrift);
            TextRenderer.DrawText(g, _tipTitel, _o.Ueberschrift, new Point(r.X + 13, r.Y + 10), _o.Akzent);
            TextRenderer.DrawText(g, e.ToolTipText, _o.Klein, new Rectangle(r.X + 13, r.Y + 14 + t.Height, r.Width - 20, r.Height - t.Height - 18),
                _o.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
        }
    }
}
