// Fortschrittsfenster beim Installieren und Neuinstallieren der Mods. Das Kopieren läuft in
// einem eigenen Thread, damit das Fenster dabei bedienbar bleibt. Braucht der Spielordner
// Administratorrechte, kopiert ein zweiter Launcher-Prozess und meldet seinen Stand über
// einen gemeinsamen Speicherbereich an dieses Fenster.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal enum InstallSchritt { Vorbereiten, Administrator, Lader, Dotnet, BepInEx, Mods, Abschluss }

    // Stand einer laufenden Installation. Geschrieben vom Kopier-Thread, gelesen vom Fenster.
    internal sealed class InstallFortschritt
    {
        private readonly object _sperre = new object();
        private InstallSchritt _schritt;
        private int _nummer, _anzahl;
        private float _prozent;
        public Action Geaendert; // Hilfsprozess: Stand weiterreichen

        public void Melden(InstallSchritt schritt, int nummer, int anzahl, float prozent)
        {
            lock (_sperre) { _schritt = schritt; _nummer = nummer; _anzahl = anzahl; _prozent = prozent; }
            if (Geaendert != null) Geaendert();
        }

        public void Lesen(out InstallSchritt schritt, out int nummer, out int anzahl, out float prozent)
        {
            lock (_sperre) { schritt = _schritt; nummer = _nummer; anzahl = _anzahl; prozent = _prozent; }
        }
    }

    // Sammelt zuerst alle Dateien, damit Anzahl und Größe feststehen, und kopiert sie dann der Reihe nach.
    internal sealed class KopierListe
    {
        // Zuschlag je Datei: Auch kleine Dateien kosten Zeit (Anlegen, Virenscanner)
        private const long JeDatei = 64 * 1024;

        private sealed class Auftrag
        {
            public InstallSchritt Schritt;
            public string Von, Nach;
            public long Gewicht;
        }

        private readonly List<Auftrag> _auftraege = new List<Auftrag>();

        public void Datei(InstallSchritt schritt, string von, string nach)
        {
            _auftraege.Add(new Auftrag { Schritt = schritt, Von = von, Nach = nach, Gewicht = JeDatei + new FileInfo(von).Length });
        }

        public void Ordner(InstallSchritt schritt, string von, string nach, bool ueberschreiben)
        {
            Directory.CreateDirectory(nach);
            foreach (string f in Directory.GetFiles(von))
            {
                string z = Path.Combine(nach, Path.GetFileName(f));
                if (ueberschreiben || !File.Exists(z)) Datei(schritt, f, z);
            }
            foreach (string u in Directory.GetDirectories(von))
                Ordner(schritt, u, Path.Combine(nach, Path.GetFileName(u)), ueberschreiben);
        }

        public void Ausfuehren(InstallFortschritt stand)
        {
            long gesamt = 0, fertig = 0;
            foreach (var a in _auftraege) gesamt += a.Gewicht;
            for (int i = 0; i < _auftraege.Count; i++)
            {
                var a = _auftraege[i];
                if (stand != null) stand.Melden(a.Schritt, i + 1, _auftraege.Count, 100f * fertig / gesamt);
                File.Copy(a.Von, a.Nach, true);
                fertig += a.Gewicht;
            }
            if (stand != null) stand.Melden(InstallSchritt.Abschluss, _auftraege.Count, _auftraege.Count, 100f);
        }
    }

    // Gemeinsamer Speicherbereich zwischen Launcher und Hilfsprozess mit Administratorrechten
    internal sealed class FortschrittKanal : IDisposable
    {
        private const int Groesse = 16;
        private readonly MemoryMappedFile _datei;
        private readonly MemoryMappedViewAccessor _sicht;
        public readonly string Name;

        private FortschrittKanal(string name, MemoryMappedFile datei)
        {
            Name = name;
            _datei = datei;
            _sicht = datei.CreateViewAccessor(0, Groesse);
        }

        // Beide liefern null, wenn es nicht geht. Dann läuft die Installation ohne Zwischenstände.
        public static FortschrittKanal Anlegen()
        {
            try
            {
                string name = "Local\\NineKingsLauncher_" + Guid.NewGuid().ToString("N");
                // Bestätigt ein anderes Konto die Administrator-Abfrage, muss auch das schreiben dürfen
                var rechte = new MemoryMappedFileSecurity();
                rechte.AddAccessRule(new AccessRule<MemoryMappedFileRights>(
                    new SecurityIdentifier(WellKnownSidType.WorldSid, null), MemoryMappedFileRights.ReadWrite, AccessControlType.Allow));
                return new FortschrittKanal(name, MemoryMappedFile.CreateNew(name, Groesse, MemoryMappedFileAccess.ReadWrite,
                    MemoryMappedFileOptions.None, rechte, HandleInheritability.None));
            }
            catch { return null; }
        }

        public static FortschrittKanal Oeffnen(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            try { return new FortschrittKanal(name, MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.ReadWrite)); }
            catch { return null; }
        }

        public void Senden(InstallFortschritt stand)
        {
            InstallSchritt schritt;
            int nummer, anzahl;
            float prozent;
            stand.Lesen(out schritt, out nummer, out anzahl, out prozent);
            _sicht.Write(4, nummer);
            _sicht.Write(8, anzahl);
            _sicht.Write(12, prozent);
            _sicht.Write(0, (int)schritt);
        }

        public void Empfangen(InstallFortschritt stand)
        {
            int schritt = _sicht.ReadInt32(0);
            if (schritt == 0) return; // Hilfsprozess hat noch nichts gemeldet
            stand.Melden((InstallSchritt)schritt, _sicht.ReadInt32(4), _sicht.ReadInt32(8), _sicht.ReadSingle(12));
        }

        public void Dispose()
        {
            _sicht.Dispose();
            _datei.Dispose();
        }
    }

    internal sealed class InstallFenster : Form
    {
        private readonly Optik _o;
        private readonly Action<InstallFortschritt> _arbeit;
        private readonly InstallFortschritt _stand = new InstallFortschritt();
        private readonly Label _schritt = new Label();
        private readonly Label _datei = new Label();
        private readonly Panel _balken = new Panel();
        private readonly System.Windows.Forms.Timer _uhr = new System.Windows.Forms.Timer();
        private volatile bool _fertig;
        private float _anzeige;

        public Exception Fehler { get; private set; }

        public InstallFenster(Optik o, Icon icon, string titel, string info, Action<InstallFortschritt> arbeit)
        {
            _o = o;
            _arbeit = arbeit;
            Text = titel;
            if (icon != null) Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false; // während des Kopierens nicht schließen
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = o.Hintergrund;
            ForeColor = o.Text;
            Font = o.Basis;

            int pad = S(20), breite = S(520);
            var infoText = new Label { Text = info, Font = o.Basis, ForeColor = o.TextGedimmt };
            infoText.Bounds = new Rectangle(pad, pad, breite, ErsterStartFenster.Hoehe(info, o.Basis, breite));
            _schritt.Text = SchrittText(InstallSchritt.Vorbereiten);
            _schritt.Font = o.Ueberschrift;
            _schritt.ForeColor = o.Spiel ? o.Akzent : o.Text;
            _schritt.AutoEllipsis = true;
            _schritt.Bounds = new Rectangle(pad, infoText.Bottom + S(14), breite, ErsterStartFenster.Hoehe("Ag", o.Ueberschrift, breite) + S(4));
            _balken.Bounds = new Rectangle(pad, _schritt.Bottom + S(8), breite, Math.Max(S(22), 14));
            _balken.Paint += delegate(object s, PaintEventArgs e) { ErsterStartFenster.BalkenZeichnen(e.Graphics, _balken.ClientRectangle, _o, _anzeige); };
            ErsterStartFenster.SetzeDoppelpuffer(_balken);
            _datei.Font = o.Klein;
            _datei.ForeColor = o.TextGedimmt;
            _datei.Bounds = new Rectangle(pad, _balken.Bottom + S(8), breite, ErsterStartFenster.Hoehe("Ag", o.Klein, breite) + S(2));
            Controls.AddRange(new Control[] { infoText, _schritt, _balken, _datei });
            ClientSize = new Size(breite + 2 * pad, _datei.Bottom + pad);

            _uhr.Interval = 40;
            _uhr.Tick += delegate { Zeigen(); };
            Shown += delegate
            {
                var t = new Thread(Arbeiten);
                t.SetApartmentState(ApartmentState.STA);
                t.Start();
                _uhr.Start();
            };
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (!_fertig && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
            FormClosed += delegate { _uhr.Stop(); _uhr.Dispose(); };
        }

        private int S(float w) { return (int)Math.Round(w * _o.Faktor); }

        private void Arbeiten()
        {
            try { _arbeit(_stand); }
            catch (Exception ex) { Fehler = ex; }
            _fertig = true;
        }

        private void Zeigen()
        {
            bool fertig = _fertig; // vor dem Stand lesen, damit der letzte Stand noch gezeigt wird
            InstallSchritt schritt;
            int nummer, anzahl;
            float prozent;
            _stand.Lesen(out schritt, out nummer, out anzahl, out prozent);
            string text = SchrittText(schritt);
            if (_schritt.Text != text) _schritt.Text = text;
            text = anzahl > 0 ? "Datei " + nummer + " von " + anzahl : "";
            if (_datei.Text != text) _datei.Text = text;

            if (prozent < _anzeige) _anzeige = prozent; // Neubeginn mit Administratorrechten
            else _anzeige = Math.Min(prozent, _anzeige + Math.Max(1f, (prozent - _anzeige) * 0.3f));
            _balken.Invalidate();
            // Erst schließen, wenn der Balken voll zu sehen war. Nach einem Fehler oder Abbruch sofort.
            if (fertig && (schritt != InstallSchritt.Abschluss || _anzeige >= 100f)) Close();
        }

        private static string SchrittText(InstallSchritt schritt)
        {
            switch (schritt)
            {
                case InstallSchritt.Administrator: return "Warte auf die Administrator-Abfrage …";
                case InstallSchritt.Lader: return "Doorstop-Lader wird kopiert …";
                case InstallSchritt.Dotnet: return ".NET-Laufzeit wird kopiert …";
                case InstallSchritt.BepInEx: return "BepInEx wird kopiert …";
                case InstallSchritt.Mods: return "Mods werden kopiert …";
                case InstallSchritt.Abschluss: return "Installation wird abgeschlossen …";
                default: return "Installation wird vorbereitet …";
            }
        }
    }

    internal partial class Hauptfenster
    {
        private bool _installiertGerade; // solange die Mod-Liste nicht abgleichen, das würde Dateien sperren

        // Kopiert die Mods mit Fortschrittsfenster. Rückgabe: null = geklappt, "" = der Hilfsprozess hat den
        // Fehler schon gemeldet, sonst der Fehlertext.
        private string MitFortschritt(string quelle, bool neu, string titel, string info, string abgebrochen)
        {
            string ziel = _spiel, fehler = null;
            _installiertGerade = true;
            try
            {
                using (var f = new InstallFenster(_o, Icon, titel, info, delegate(InstallFortschritt stand)
                {
                    try { ModInstallation.Aufspielen(quelle, ziel, neu, stand); }
                    catch (UnauthorizedAccessException)
                    {
                        // Ordner unter "Programme": einmal Administratorrechte anfragen (UAC)
                        fehler = MitAdminrechten(quelle, ziel, neu, stand, abgebrochen);
                    }
                }))
                {
                    f.ShowDialog(this);
                    if (f.Fehler != null) fehler = f.Fehler.Message;
                }
            }
            finally { _installiertGerade = false; }
            return fehler;
        }

        private static string MitAdminrechten(string quelle, string ziel, bool neu, InstallFortschritt stand, string abgebrochen)
        {
            stand.Melden(InstallSchritt.Administrator, 0, 0, 0f);
            using (var kanal = FortschrittKanal.Anlegen())
            {
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath,
                        (neu ? "--neuinstallieren" : "--installieren") + " \"" + quelle + "\" \"" + ziel + "\"" + (kanal == null ? "" : " " + kanal.Name));
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi))
                    {
                        stand.Melden(InstallSchritt.Vorbereiten, 0, 0, 0f);
                        while (!p.WaitForExit(50))
                            if (kanal != null) kanal.Empfangen(stand);
                        if (p.ExitCode != 0) return "";
                        stand.Melden(InstallSchritt.Abschluss, 0, 0, 100f);
                        return null;
                    }
                }
                catch (Win32Exception ex)
                {
                    return ex.NativeErrorCode == 1223 ? abgebrochen : ex.Message;
                }
            }
        }
    }
}
