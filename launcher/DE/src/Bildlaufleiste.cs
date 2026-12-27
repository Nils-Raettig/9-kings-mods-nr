using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // Bildlaufleiste in den Farben der Spiel-Optik. Sie liegt genau über der Windows-Leiste einer Liste oder eines Textfelds.
    // Die Windows-Leiste bleibt darunter bestehen und liefert Bereich und Position, so bleiben Mausrad und Tastatur unverändert.
    internal sealed class Bildlaufleiste : Control
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SCROLLINFO { public int cbSize, fMask, nMin, nMax, nPage, nPos, nTrackPos; }
        [StructLayout(LayoutKind.Sequential)]
        private struct PUNKT { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool GetScrollInfo(IntPtr h, int leiste, ref SCROLLINFO si);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr h, int nachricht, IntPtr w, IntPtr l);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr h, int nachricht, IntPtr w, ref PUNKT l);

        private const int WM_MOUSEWHEEL = 0x20A, WM_MOUSEHWHEEL = 0x20E;
        private const int LVM_SCROLL = 0x1014, EM_GETSCROLLPOS = 0x4DD, EM_SETSCROLLPOS = 0x4DE;

        private readonly Control _ziel;
        private readonly bool _senkrecht;
        private int _min, _max, _seite, _pos; // Bereich wie bei Windows: Position läuft von _min bis _max - _seite + 1
        private int _bahn;                    // Länge der Bahn ohne die Ecke zwischen beiden Leisten
        private bool _sichtbar, _maus, _zieht;
        private int _griffAbstand;
        public Color Bahn, Griff, GriffMaus, Rahmen, RahmenMaus, RahmenZiehen;

        public Bildlaufleiste(Control ziel, bool senkrecht)
        {
            _ziel = ziel;
            _senkrecht = senkrecht;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Visible = false;
        }

        // Lage und Position von der Windows-Leiste übernehmen
        public void Abgleichen(bool aktiv)
        {
            bool da = aktiv && _ziel.IsHandleCreated && (GetWindowLong(_ziel.Handle, -16) & (_senkrecht ? 0x200000 : 0x100000)) != 0;
            if (da)
            {
                Size innen = _ziel.ClientSize;
                int dicke = _senkrecht ? _ziel.Width - innen.Width : _ziel.Height - innen.Height;
                da = dicke > 0 && innen.Width > 0 && innen.Height > 0;
                if (da)
                {
                    // Die waagerechte Leiste deckt auch die Ecke unten rechts ab
                    var lage = _senkrecht
                        ? new Rectangle(_ziel.Left + innen.Width, _ziel.Top, dicke, innen.Height)
                        : new Rectangle(_ziel.Left, _ziel.Top + innen.Height, _ziel.Width, dicke);
                    if (Bounds != lage) Bounds = lage;
                    int bahn = _senkrecht ? innen.Height : innen.Width;
                    var si = new SCROLLINFO { cbSize = Marshal.SizeOf(typeof(SCROLLINFO)), fMask = 7 };
                    if (GetScrollInfo(_ziel.Handle, _senkrecht ? 1 : 0, ref si) &&
                        (si.nMin != _min || si.nMax != _max || si.nPage != _seite || si.nPos != _pos || bahn != _bahn))
                    {
                        _min = si.nMin; _max = si.nMax; _seite = si.nPage; _pos = si.nPos; _bahn = bahn;
                        Invalidate();
                    }
                }
            }
            if (da == _sichtbar) return;
            _sichtbar = da;
            Visible = da;
            if (da) BringToFront();
        }

        private int Weg { get { return Math.Max(0, _max - _seite + 1 - _min); } }

        private Rectangle GriffRechteck()
        {
            int dicke = _senkrecht ? Width : Height;
            int rand = Math.Max(2, dicke / 6);
            int bahn = Math.Max(1, _bahn - 2 * rand);
            int gesamt = Math.Max(1, _max - _min + 1);
            int laenge = Weg == 0 ? bahn : Math.Min(bahn, Math.Max(2 * dicke, (int)((long)bahn * _seite / gesamt)));
            int start = rand + (Weg == 0 ? 0 : (int)((long)(bahn - laenge) * Math.Max(0, Math.Min(Weg, _pos - _min)) / Weg));
            return _senkrecht ? new Rectangle(rand, start, dicke - 2 * rand, laenge) : new Rectangle(start, rand, laenge, dicke - 2 * rand);
        }

        private void Rollen(int neu)
        {
            neu = Math.Max(_min, Math.Min(_min + Weg, neu));
            int schritt = neu - _pos;
            if (schritt == 0) return;
            var liste = _ziel as ListView;
            if (liste != null)
            {
                // Listen zählen senkrecht in Zeilen, waagerecht in Pixeln
                if (_senkrecht) schritt *= liste.Items.Count > 0 ? liste.GetItemRect(0).Height : 1;
                SendMessage(liste.Handle, LVM_SCROLL, (IntPtr)(_senkrecht ? 0 : schritt), (IntPtr)(_senkrecht ? schritt : 0));
            }
            else
            {
                var p = new PUNKT();
                SendMessage(_ziel.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref p);
                if (_senkrecht) p.Y = neu; else p.X = neu;
                SendMessage(_ziel.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref p);
            }
            Abgleichen(true);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Rectangle g = GriffRechteck();
            int m = _senkrecht ? e.Y : e.X, start = _senkrecht ? g.Top : g.Left, ende = _senkrecht ? g.Bottom : g.Right;
            if (m >= start && m < ende) { _zieht = true; _griffAbstand = m - start; Invalidate(); }
            else Rollen(_pos + (m < start ? -1 : 1) * Math.Max(1, _seite - 1)); // Klick neben den Griff: eine Seite weiter
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_zieht) return;
            Rectangle g = GriffRechteck();
            int rand = _senkrecht ? g.Left : g.Top;
            int frei = _bahn - 2 * rand - (_senkrecht ? g.Height : g.Width);
            if (frei > 0) Rollen(_min + (int)Math.Round((double)((_senkrecht ? e.Y : e.X) - _griffAbstand - rand) * Weg / frei));
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _zieht = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { _zieht = false; Invalidate(); } }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _maus = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _maus = false; Invalidate(); }

        protected override void WndProc(ref Message m)
        {
            // Mausrad über der Leiste rollt die Liste darunter
            if ((m.Msg == WM_MOUSEWHEEL || m.Msg == WM_MOUSEHWHEEL) && _ziel.IsHandleCreated)
            {
                m.Result = SendMessage(_ziel.Handle, m.Msg, m.WParam, m.LParam);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var b = new SolidBrush(Bahn)) e.Graphics.FillRectangle(b, ClientRectangle);
            Rectangle g = GriffRechteck();
            using (var b = new SolidBrush(_maus || _zieht ? GriffMaus : Griff)) e.Graphics.FillRectangle(b, g);
            using (var p = new Pen(_zieht ? RahmenZiehen : _maus ? RahmenMaus : Rahmen)) e.Graphics.DrawRectangle(p, g.X, g.Y, g.Width - 1, g.Height - 1);
        }
    }

    // Beide Leisten eines Felds; hört dessen Fensternachrichten mit, damit sie immer zur Windows-Leiste passen.
    internal sealed class Bildlaufleisten : NativeWindow
    {
        private readonly Control _ziel;
        private readonly Bildlaufleiste _senkrecht, _waagerecht;
        private bool _aktiv, _gleicht;

        public Bildlaufleisten(Control ziel)
        {
            _ziel = ziel;
            _senkrecht = new Bildlaufleiste(ziel, true);
            _waagerecht = new Bildlaufleiste(ziel, false);
            ziel.Parent.Controls.Add(_senkrecht);
            ziel.Parent.Controls.Add(_waagerecht);
            ziel.HandleCreated += delegate { AssignHandle(_ziel.Handle); Abgleichen(); };
            ziel.HandleDestroyed += delegate { ReleaseHandle(); };
            if (ziel.IsHandleCreated) AssignHandle(ziel.Handle);
        }

        public void OptikSetzen(Optik o)
        {
            _aktiv = o.Spiel;
            foreach (Bildlaufleiste l in new[] { _senkrecht, _waagerecht })
            {
                l.Bahn = o.Hintergrund;
                l.Griff = o.FlaecheHell;
                l.GriffMaus = o.Auswahl;
                l.Rahmen = Color.FromArgb(90, 150, 125);
                l.RahmenMaus = o.Rand;
                l.RahmenZiehen = o.Akzent;
                l.Invalidate();
            }
            Abgleichen();
        }

        private void Abgleichen()
        {
            if (_gleicht) return;
            _gleicht = true;
            try { _senkrecht.Abgleichen(_aktiv); _waagerecht.Abgleichen(_aktiv); }
            finally { _gleicht = false; }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            switch (m.Msg)
            {
                case 0x005: // WM_SIZE
                case 0x00F: // WM_PAINT
                case 0x047: // WM_WINDOWPOSCHANGED
                case 0x07D: // WM_STYLECHANGED
                case 0x085: // WM_NCPAINT
                case 0x100: // WM_KEYDOWN
                case 0x114: // WM_HSCROLL
                case 0x115: // WM_VSCROLL
                case 0x20A: // WM_MOUSEWHEEL
                    if (Handle != IntPtr.Zero) Abgleichen();
                    break;
            }
        }
    }

    internal sealed partial class Hauptfenster
    {
        private Bildlaufleisten[] _leisten;

        private void LeistenOptik()
        {
            if (_leisten == null)
            {
                _leisten = new[] { new Bildlaufleisten(_liste), new Bildlaufleisten(_alle), new Bildlaufleisten(_standListe) };
                SpalteNachfuehren(_liste, LetzteSpalteFuellen);
                SpalteNachfuehren(_standListe, StandLetzteSpalte);
            }
            foreach (var l in _leisten) l.OptikSetzen(_o);
        }

        // Erscheint die senkrechte Leiste, wird die Liste innen schmaler. Ohne Anpassung der letzten Spalte
        // bliebe unten eine waagerechte Leiste stehen, obwohl alles in die Breite passt.
        private void SpalteNachfuehren(ListView liste, Action anpassen)
        {
            int breite = -1;
            liste.ClientSizeChanged += delegate
            {
                if (liste.ClientSize.Width == breite || !liste.IsHandleCreated) return;
                breite = liste.ClientSize.Width;
                liste.BeginInvoke(anpassen);
            };
        }
    }
}
