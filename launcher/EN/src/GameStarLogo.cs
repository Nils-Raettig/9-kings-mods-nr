using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    // GameStar-Logo (Pfad aus GS_logo_white.svg von gamestar.de), als Vektor gezeichnet, damit es bei jeder Schriftgröße scharf bleibt.
    internal sealed class GameStarLogo : Control
    {
        public const float SvgBreite = 409.31f, SvgHoehe = 80f;
        private const string Pfad = "M62.83,32.59l-14.15,10.23,5.43,16.6-14.11-10.3-14.11,10.3,5.43-16.6-14.15-10.23,17.47.04,5.36-16.62,5.36,16.62,17.47-.04ZM80,40c0,22.03-17.97,40-40,40S0,62.03,0,40,17.97,0,40,0s40,17.97,40,40ZM75.29,40c0-9.39-3.72-18.29-10.36-24.94-6.65-6.65-15.55-10.36-24.93-10.36-10.66,0-20.53,4.68-27.28,12.9-5.28,6.46-8.02,14.28-8.02,22.4,0,9.39,3.72,18.29,10.36,24.94,6.65,6.65,15.55,10.35,24.93,10.35s18.28-3.7,24.93-10.35c6.65-6.65,10.36-15.55,10.36-24.94ZM230.65,26.13c-5.78,0-10.09,2.93-12.29,6.6-1.58-3.94-5.14-6.6-10.86-6.6-5.15,0-9.48,2.28-12.15,5.98.2-1.78.25-3.64.25-4.8v-.37c-6.34-.26-12.7.05-19.01.74v8.49c2.3.16,4.62.4,6.9.76v30.34h12.91v-19.38c0-6.2,3.82-10.82,7.3-10.82,2.47,0,3.18,1.83,3.18,5.02v25.18h12.67v-19.38c0-6.42,3.97-10.82,7.38-10.82,2.4,0,3.18,1.68,3.18,5.02v25.18h12.83v-27.49c0-9.08-4.34-13.66-12.28-13.66ZM122.44,23.79c5.16,0,9.87.97,14.65,2.86l2.06-12.28c-5.16-1.53-10.59-2.42-15.98-2.42-19.43,0-31.4,12.03-31.4,29.38s10.12,26.83,27.87,26.83c6.54,0,13.31-1.16,19.38-3.63v-26.7h-13.28v17.71c-1.34.41-2.96.61-4.74.61-9.85,0-15-6.01-15-15.78,0-10.3,6.4-16.58,16.44-16.58ZM175.68,57.33c2.31.36,4.04.6,6.37.76v8.51c-6.26.69-11.99,1-18.28.74v-.37c0-1.43,0-2.91.11-4.38-2.34,3.43-6.72,5.56-11.67,5.56-7.82,0-12.01-4.62-12.01-11.22,0-10.29,9.94-15.11,22.44-15.2v-1.13c0-2.94-1.54-4.47-6.74-4.47-3.97,0-8.49,1.25-11.95,3.1l-1.04-10.92c4.66-1.46,9.94-2.43,14.84-2.43,13.87,0,17.93,5.24,17.93,14.56v16.88ZM162.64,50.24c-8.47.07-10.12,2.41-10.12,4.86,0,1.74,1.23,3.04,3.62,3.04,3.81,0,6.5-3.43,6.5-7.18v-.73ZM281.55,44.75c0,1.91-.2,3.82-.44,5.72h-23.66c.22,4.76,3.22,7.51,9.45,7.51,4.29,0,8.13-.89,12.02-2.66l1.22,9.98c-4.76,1.94-10.03,2.85-15.16,2.85-13.26,0-20.66-6.45-20.66-20.62,0-12.34,6.93-21.57,19.54-21.57s17.69,8.28,17.69,18.79ZM268.76,41.66c.03-4.05-2.06-6.08-5.23-6.08s-5.53,2.39-5.98,6.08h11.21ZM305.69,35.17c-1.35-.59-2.7-1.11-3.97-1.63-2.52-1.03-6.58-2.56-6.58-5.84,0-2.72,2.12-4.87,7.22-4.87,3.41,0,6.71.61,9.97,1.55l.78-11.57c-3.36-.64-6.84-1.03-10.27-1.03-13.67,0-21.86,6.79-21.86,17.19,0,9.24,5.57,12.66,11.02,14.9,1.35.56,2.7,1.04,3.96,1.53,2.73,1.06,6.57,2.47,6.57,6.03s-2.97,5.35-7.46,5.35c-3.9,0-8.08-.81-11.74-2.15l-.69,12.32c3.78.88,7.58,1.28,11.46,1.28,13.93,0,22.58-7.84,22.58-18.55,0-8.64-5.58-12.14-11.01-14.51ZM331.4,11.82l-12.95,3.47v11.62h-6.01v10.09h6.01v18.02c0,9.92,3.12,13.13,12.57,13.13,3.04,0,6.1-.49,9.04-1.2v-10.44c-1.58.39-3.24.75-4.87.75-2.74,0-3.7-1.07-3.7-5.03v-15.23h8.57v-10.09h-8.65v-15.09ZM376.24,57.33c2.3.36,4.63.6,6.97.76v8.51c-6.26.69-12.59,1-18.88.74v-.37c0-1.43,0-2.91.11-4.38-2.34,3.43-6.71,5.56-11.67,5.56-7.82,0-12-4.62-12-11.22,0-10.29,9.93-15.11,22.43-15.2v-1.13c0-2.94-1.54-4.47-6.74-4.47-3.97,0-8.49,1.25-11.95,3.1l-1.04-10.92c4.66-1.46,9.94-2.43,14.83-2.43,13.88,0,17.95,5.24,17.95,14.56v16.88ZM363.2,50.24c-8.47.07-10.12,2.41-10.12,4.86,0,1.74,1.23,3.04,3.62,3.04,3.81,0,6.5-3.43,6.5-7.18v-.73ZM397.36,32.5c.22-1.96.31-3.94.31-5.27v-.37c-6.39-.26-12.77.05-19.12.74v8.51c2.33.16,4.67.4,6.97.77v30.41h13.04v-16.72c0-6.96,1.4-13.68,10.07-11.71l.69-12.87c-5.46-.35-9.33,1.88-11.95,6.51Z";
        private static GraphicsPath _vorlage;

        public GameStarLogo()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Click += delegate { try { Process.Start("https://www.gamestar.de/"); } catch { } };
        }

        public static int BreiteZuHoehe(int h) { return (int)Math.Round(h * SvgBreite / SvgHoehe); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_vorlage == null) _vorlage = Erzeugen(Pfad);
            using (var p = (GraphicsPath)_vorlage.Clone())
            using (var m = new Matrix())
            {
                float k = Math.Min((Width - 1) / SvgBreite, (Height - 1) / SvgHoehe);
                m.Scale(k, k);
                p.Transform(m);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(ForeColor)) e.Graphics.FillPath(b, p);
            }
        }

        // Kleiner SVG-Pfad-Leser für die Befehle M L H V C S Z (groß = absolut, klein = relativ)
        private static GraphicsPath Erzeugen(string d)
        {
            var gp = new GraphicsPath(FillMode.Alternate);
            var teile = Regex.Matches(d, @"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?");
            var zahlen = new List<float>();
            char befehl = ' ';
            PointF cur = PointF.Empty, start = PointF.Empty, letzteKontrolle = PointF.Empty;
            char vorher = ' ';
            int i = 0;
            Func<float> N = () => float.Parse(teile[i++].Value, CultureInfo.InvariantCulture);
            Func<bool> IstZahl = () => i < teile.Count && !char.IsLetter(teile[i].Value[0]);
            while (i < teile.Count)
            {
                if (char.IsLetter(teile[i].Value[0])) befehl = teile[i++].Value[0];
                bool rel = char.IsLower(befehl);
                float ox = rel ? cur.X : 0, oy = rel ? cur.Y : 0;
                switch (char.ToUpper(befehl))
                {
                    case 'M':
                        cur = new PointF(ox + N(), oy + N());
                        gp.StartFigure();
                        start = cur;
                        befehl = rel ? 'l' : 'L';
                        break;
                    case 'L':
                        { var p = new PointF(ox + N(), oy + N()); gp.AddLine(cur, p); cur = p; }
                        break;
                    case 'H':
                        { var p = new PointF(ox + N(), cur.Y); gp.AddLine(cur, p); cur = p; }
                        break;
                    case 'V':
                        { var p = new PointF(cur.X, (rel ? cur.Y : 0) + N()); gp.AddLine(cur, p); cur = p; }
                        break;
                    case 'C':
                        {
                            var c1 = new PointF(ox + N(), oy + N()); var c2 = new PointF(ox + N(), oy + N()); var p = new PointF(ox + N(), oy + N());
                            gp.AddBezier(cur, c1, c2, p); letzteKontrolle = c2; cur = p;
                        }
                        break;
                    case 'S':
                        {
                            char v = char.ToUpper(vorher);
                            var c1 = (v == 'C' || v == 'S') ? new PointF(2 * cur.X - letzteKontrolle.X, 2 * cur.Y - letzteKontrolle.Y) : cur;
                            var c2 = new PointF(ox + N(), oy + N()); var p = new PointF(ox + N(), oy + N());
                            gp.AddBezier(cur, c1, c2, p); letzteKontrolle = c2; cur = p;
                        }
                        break;
                    case 'Z':
                        gp.CloseFigure();
                        cur = start;
                        break;
                    default:
                        i++;
                        break;
                }
                vorher = befehl;
                if (char.ToUpper(befehl) == 'Z' && IstZahl()) befehl = 'L';
            }
            return gp;
        }
    }
}