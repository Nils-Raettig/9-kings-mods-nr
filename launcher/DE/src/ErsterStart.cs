// Fortschrittsfenster für den ersten Spielstart mit Mods: BepInEx richtet sich dabei einmal
// auf die Spielversion ein (Cpp2IL, Interop-Dateien), ohne dass ein Spielfenster zu sehen ist.
// Das Fenster liest BepInEx\LogOutput.log mit und zeigt, wie weit die Einrichtung ist.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal sealed class ErsterStartFenster : Form
    {
        private readonly string _log;
        private readonly DateTime _startUtc = DateTime.UtcNow;
        private readonly Optik _o;
        private readonly Label _schritt = new Label();
        private readonly Label _info = new Label();
        private readonly Label _zeit = new Label();
        private readonly Panel _balken = new Panel();
        private readonly Button _zu = new Button();
        private readonly Timer _uhr = new Timer();
        private float _ziel = 2f, _naechstes = 5f, _anzeige = 0f;
        private bool _fertig, _spielLief;
        private DateTime? _fertigSeit;
        private long _gelesen;
        private int _interopSchritte;
        private readonly StringBuilder _rest = new StringBuilder();
        internal static int TestZeilen; // nur für Prüfbilder: so viele Zeilen des vorhandenen Logs auswerten
        private bool _testGelesen;

        public ErsterStartFenster(string spiel, Optik o, Icon icon)
        {
            _log = Path.Combine(spiel, @"BepInEx\LogOutput.log");
            _o = o;
            Text = "Erster Start mit Mods";
            if (icon != null) Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            ShowInTaskbar = true;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = o.Hintergrund;
            ForeColor = o.Text;
            Font = o.Basis;

            int pad = S(20), breite = S(560);
            _info.Text = "BepInEx stellt sich einmal auf diese Spielversion ein. Das Spielfenster erscheint erst danach. Bitte das Spiel in dieser Zeit nicht erneut starten.";
            _info.Font = o.Basis;
            _info.ForeColor = o.TextGedimmt;
            _info.Bounds = new Rectangle(pad, pad, breite, Hoehe(_info.Text, o.Basis, breite));
            _schritt.Text = "Warte auf den Spielstart …";
            _schritt.Font = o.Ueberschrift;
            _schritt.ForeColor = o.Spiel ? o.Akzent : o.Text;
            _schritt.AutoEllipsis = true;
            _schritt.Bounds = new Rectangle(pad, _info.Bottom + S(14), breite, Hoehe("Ag", o.Ueberschrift, breite) + S(4));
            _balken.Bounds = new Rectangle(pad, _schritt.Bottom + S(8), breite, Math.Max(S(22), 14));
            _balken.Paint += BalkenMalen;
            SetzeDoppelpuffer(_balken);
            _zeit.Font = o.Klein;
            _zeit.ForeColor = o.TextGedimmt;
            _zeit.Bounds = new Rectangle(pad, _balken.Bottom + S(8), breite, Hoehe("Ag", o.Klein, breite) + S(2));
            var hinweis = new Label { Text = "Das Fenster kann jederzeit geschlossen werden, das Spiel startet trotzdem weiter.", Font = o.Klein, ForeColor = o.TextGedimmt };
            hinweis.Bounds = new Rectangle(pad, _zeit.Bottom + S(6), breite, Hoehe(hinweis.Text, o.Klein, breite));
            _zu.Text = "Schließen";
            _zu.Font = o.Knopf;
            Size zt = TextRenderer.MeasureText(_zu.Text, o.Knopf);
            _zu.Size = new Size(zt.Width + S(40), Math.Max(S(30), zt.Height + S(14)));
            _zu.Location = new Point(pad + breite - _zu.Width, hinweis.Bottom + S(14));
            _zu.Click += delegate { Close(); };
            if (o.Spiel)
            {
                _zu.FlatStyle = FlatStyle.Flat;
                _zu.BackColor = o.Flaeche;
                _zu.ForeColor = o.Text;
                _zu.FlatAppearance.BorderColor = Color.FromArgb(90, 150, 125);
                _zu.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
            }
            Controls.AddRange(new Control[] { _info, _schritt, _balken, _zeit, hinweis, _zu });
            ClientSize = new Size(breite + 2 * pad, _zu.Bottom + pad);
            CancelButton = _zu;

            _uhr.Interval = 200;
            _uhr.Tick += delegate { Pruefen(); };
            Shown += delegate { _uhr.Start(); Pruefen(); };
            FormClosed += delegate { _uhr.Stop(); _uhr.Dispose(); };
        }

        private int S(float w) { return (int)Math.Round(w * _o.Faktor); }

        internal static int Hoehe(string text, Font f, int breite)
        {
            return TextRenderer.MeasureText(text, f, new Size(breite, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height + 2;
        }

        internal static void SetzeDoppelpuffer(Control c)
        {
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(c, true, null);
        }

        private void BalkenMalen(object sender, PaintEventArgs e)
        {
            BalkenZeichnen(e.Graphics, _balken.ClientRectangle, _o, _anzeige);
        }

        internal static void BalkenZeichnen(Graphics g, Rectangle r, Optik o, float anzeige)
        {
            Color hg = o.Spiel ? o.Flaeche : SystemColors.Window;
            Color fuell = o.Spiel ? o.Akzent : SystemColors.Highlight;
            Color rand = o.Spiel ? o.Rand : SystemColors.ControlDark;
            using (var b = new SolidBrush(hg)) g.FillRectangle(b, r);
            int w = (int)Math.Round((r.Width - 4) * Math.Max(0f, Math.Min(100f, anzeige)) / 100f);
            if (w > 0) using (var b = new SolidBrush(fuell)) g.FillRectangle(b, new Rectangle(2, 2, w, r.Height - 4));
            using (var p = new Pen(rand)) g.DrawRectangle(p, new Rectangle(0, 0, r.Width - 1, r.Height - 1));
            string pz = ((int)anzeige) + " %";
            // Die Zahl steht in der Mitte: auf dem gefüllten und dem leeren Teil jeweils in lesbarer Farbe zeichnen
            var voll = new Rectangle(r.X, r.Y, 2 + w, r.Height);
            var leer = Rectangle.FromLTRB(voll.Right, r.Top, r.Right, r.Bottom);
            var lage = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;
            var vorher = g.Clip;
            g.SetClip(voll, System.Drawing.Drawing2D.CombineMode.Intersect);
            TextRenderer.DrawText(g, pz, o.Klein, r, o.Spiel ? o.AkzentText : SystemColors.HighlightText, lage);
            g.Clip = vorher;
            g.SetClip(leer, System.Drawing.Drawing2D.CombineMode.Intersect);
            TextRenderer.DrawText(g, pz, o.Klein, r, o.Spiel ? o.Text : SystemColors.ControlText, lage);
            g.Clip = vorher;
        }

        private void Stufe(float ziel, float naechstes, string text)
        {
            if (ziel < _ziel) return;
            _ziel = ziel;
            _naechstes = Math.Max(naechstes, ziel);
            if (_schritt.Text != text) _schritt.Text = text;
        }

        private void Pruefen()
        {
            LogLesen();
            bool laeuft = false;
            try { laeuft = Process.GetProcessesByName("9Kings").Length > 0; } catch { }
            if (laeuft) _spielLief = true;
            if (TestZeilen > 0) laeuft = _spielLief = false;
            if (!_fertig && _spielLief && !laeuft && (DateTime.UtcNow - _startUtc).TotalSeconds > 5)
            {
                _schritt.Text = "Das Spiel wurde beendet, bevor BepInEx fertig war.";
                _uhr.Stop();
                return;
            }

            // Zwischen zwei Meldungen langsam weiterlaufen, damit man sieht, dass etwas passiert
            if (_anzeige < _ziel) _anzeige = Math.Min(_ziel, _anzeige + Math.Max(0.5f, (_ziel - _anzeige) * 0.25f));
            else if (_anzeige < _naechstes - 1f) _anzeige += (_naechstes - 1f - _anzeige) * 0.004f;
            _balken.Invalidate();

            var dauer = DateTime.UtcNow - _startUtc;
            _zeit.Text = "Bisher: " + (int)dauer.TotalMinutes + ":" + dauer.Seconds.ToString("00");

            if (_fertig)
            {
                if (_fertigSeit == null) _fertigSeit = DateTime.UtcNow;
                else if ((DateTime.UtcNow - _fertigSeit.Value).TotalSeconds > 3 && TestZeilen <= 0) Close();
            }
        }

        private void LogLesen()
        {
            try
            {
                if (TestZeilen > 0)
                {
                    if (_testGelesen || !File.Exists(_log)) return;
                    _testGelesen = true;
                    string[] alle;
                    using (var fs = new FileStream(_log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs, Encoding.UTF8)) alle = sr.ReadToEnd().Split('\n');
                    for (int i = 0; i < alle.Length && i < TestZeilen; i++) Zeile(alle[i]);
                    _anzeige = _ziel;
                    return;
                }
                if (!File.Exists(_log)) return;
                // Nur das Log dieses Starts zählt (BepInEx legt es beim Start neu an)
                if (File.GetLastWriteTimeUtc(_log) < _startUtc.AddSeconds(-2)) return;
                using (var fs = new FileStream(_log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length < _gelesen) { _gelesen = 0; _rest.Length = 0; }
                    if (fs.Length == _gelesen) return;
                    fs.Seek(_gelesen, SeekOrigin.Begin);
                    var puffer = new byte[fs.Length - _gelesen];
                    int n = fs.Read(puffer, 0, puffer.Length);
                    _gelesen += n;
                    _rest.Append(Encoding.UTF8.GetString(puffer, 0, n));
                }
                string alles = _rest.ToString();
                int ende = alles.LastIndexOf('\n');
                if (ende < 0) return;
                _rest.Remove(0, ende + 1);
                foreach (string zeile in alles.Substring(0, ende).Split('\n')) Zeile(zeile);
            }
            catch { }
        }

        private void Zeile(string z)
        {
            if (z.Contains("[Message: Preloader] BepInEx")) Stufe(5, 8, "BepInEx startet …");
            else if (z.Contains("Extracting unity base libraries")) Stufe(8, 12, "Unity-Bibliotheken werden entpackt …");
            else if (z.Contains("Running Cpp2IL")) Stufe(12, 35, "Spieldaten werden gelesen (Cpp2IL) …");
            else if (z.Contains("Cpp2IL finished")) Stufe(35, 40, "Interop-Dateien werden erzeugt …");
            else if (z.Contains(":Il2CppInteropGen]"))
            {
                if (z.Contains("] Done!")) Stufe(75, 90, "Spiel wird geladen, Windows prüft die neuen Dateien …");
                else if (z.Contains("] Done in"))
                {
                    _interopSchritte++;
                    float p = 35f + 40f * Math.Min(1f, _interopSchritte / 32f);
                    Stufe(p, Math.Min(75f, p + 3f), "Interop-Dateien werden erzeugt …");
                }
            }
            else if (z.Contains("Chainloader initialized")) Stufe(76, 90, "Spiel wird geladen, Windows prüft die neuen Dateien …");
            else if (z.Contains("plugins to load")) Stufe(90, 99, "Mods werden geladen …");
            else if (z.Contains("Chainloader startup complete"))
            {
                Stufe(100, 100, "Fertig. Das Spielfenster erscheint gleich.");
                _fertig = true;
            }
        }
    }
}
