// Zwei Knöpfe über "Spiel starten":
//  - Eigenen Spielstand für diese Version erstellen/zurücksetzen (mit Warnung: Neustart bei null)
//  - Spielstand einer anderen Version übernehmen (Abfrage, von welcher Version)
// Vor jedem Ersetzen wird der bisherige Stand dieser Version gesichert:
//   %USERPROFILE%\AppData\LocalLow\SadSocket\Launcher-Sicherungen\<Ordnername>\<Zeit>_<Anlass>
// (je Spielstand-Ordner die 20 neuesten). Die laufenden Sicherungen während des Spiels macht
// weiterhin die Mod "Spielstand-Sicherung", und zwar im jeweiligen Spielstand-Ordner selbst.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal sealed partial class Hauptfenster
    {
        private readonly Button _neuStandKnopf = new Button();
        private readonly Button _holeStandKnopf = new Button();

        private void SpielstandKnoepfeAnlegen(Control fuss)
        {
            _neuStandKnopf.AutoSize = true;
            _holeStandKnopf.AutoSize = true;
            _holeStandKnopf.Text = "Spielstand einer anderen Version übernehmen";
            _neuStandKnopf.Click += delegate { EigenenSpielstandNeu(); };
            _holeStandKnopf.Click += delegate { SpielstandUebernehmen(); };
            fuss.Controls.Add(_neuStandKnopf);
            fuss.Controls.Add(_holeStandKnopf);
            _alleKnoepfe.Add(_neuStandKnopf);
            _alleKnoepfe.Add(_holeStandKnopf);
            SpielstandKnoepfeTexte();
        }

        private void SpielstandKnoepfeTexte()
        {
            bool eigen = !string.IsNullOrEmpty(_spiel) && SpielstandAblage.EigenerName(_spiel) != null;
            _neuStandKnopf.Text = eigen ? "Eigenen Spielstand dieser Version zurücksetzen" : "Eigenen Spielstand für diese Version erstellen";
            bool da = !string.IsNullOrEmpty(_spiel) && ModInstallation.Installiert(_spiel);
            _neuStandKnopf.Enabled = da;
            _holeStandKnopf.Enabled = da;
        }

        // ---------- Sicherung je Spielstand-Ordner ----------

        private static string SicherungFuer(string ordner)
        {
            return Path.Combine(Path.Combine(SpielstandAblage.Basis, "Launcher-Sicherungen"), Path.GetFileName(ordner.TrimEnd('\\')));
        }

        // Sichert den kompletten Spielstand-Ordner (ohne die Sicherungen der Mod). Gibt den Zielordner zurück oder null.
        private static string StandSichern(string ordner, string anlass)
        {
            if (!SpielstandAblage.HatDaten(ordner)) return null;
            string basis = SicherungFuer(ordner);
            string ziel = Path.Combine(basis, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + "_" + anlass);
            Directory.CreateDirectory(ziel);
            foreach (string f in Directory.GetFiles(ordner)) File.Copy(f, Path.Combine(ziel, Path.GetFileName(f)), true);
            foreach (string u in Directory.GetDirectories(ordner))
            {
                string n = Path.GetFileName(u);
                if (n.StartsWith("Sicherungen", StringComparison.OrdinalIgnoreCase)) continue;
                SpielstandAblage.OrdnerKopieren(u, Path.Combine(ziel, n));
            }
            try
            {
                foreach (var alt in new DirectoryInfo(basis).GetDirectories().OrderByDescending(x => x.Name).Skip(20))
                    alt.Delete(true);
            }
            catch { }
            return ziel;
        }

        // Spielstand-Dateien leeren (Ordner der Mod-Sicherungen bleibt)
        private static void StandLeeren(string ordner)
        {
            if (!Directory.Exists(ordner)) return;
            foreach (string f in Directory.GetFiles(ordner)) File.Delete(f);
            foreach (string u in Directory.GetDirectories(ordner))
                if (!Path.GetFileName(u).StartsWith("Sicherungen", StringComparison.OrdinalIgnoreCase)) Directory.Delete(u, true);
        }

        private bool EinstellungSchreiben(string name)
        {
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
            return fehler == null && SpielstandAblage.EigenerName(_spiel) == name;
        }

        private bool LaeuftWarnung()
        {
            if (!SpielLaeuft()) return false;
            MessageBox.Show(this, "9 Kings läuft gerade. Beende das Spiel zuerst.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        // ---------- Eigener Spielstand: erstellen / zurücksetzen ----------

        private void EigenenSpielstandNeu()
        {
            if (string.IsNullOrEmpty(_spiel) || LaeuftWarnung()) return;
            string q = Quelle;
            string eigen = SpielstandAblage.EigenerName(_spiel);
            string name = eigen ?? SpielstandAblage.Vorschlag(q);
            string ziel = Path.Combine(SpielstandAblage.Basis, name);

            string gemeinsameRuns = RunAblage.RunsText(Path.Combine(SpielstandAblage.Basis, SpielstandAblage.Gemeinsam));
            string bisherigeRuns = RunAblage.RunsText(ziel);
            string warnung = (eigen == null
                    ? "Damit bekommt " + Nominativ(q) + " einen eigenen Spielstand (Ordner „" + name + "“).\n\n"
                    : "Damit wird der eigene Spielstand " + Anzeige(q) + " (Ordner „" + name + "“) zurückgesetzt.\n\n")
                + "Achtung: Du fängst dann wieder bei null an. Fortschritt, Stufen der Könige, Statistik und alle Runs, auch geparkte, "
                + "sind in dieser Version danach leer.\n\n"
                + (eigen == null ? "Der gemeinsame Spielstand der anderen Versionen bleibt unverändert" + Enthaelt(gemeinsameRuns) + "."
                        + (SpielstandAblage.HatDaten(ziel) ? " In „" + name + "“ liegt noch ein früherer eigener Stand" + Enthaelt(bisherigeRuns) + ", er wird vorher gesichert." : "")
                    : "Der bisherige Stand" + Enthaelt(bisherigeRuns) + " wird vorher gesichert.")
                + "\n\nFortfahren?";
            if (MessageBox.Show(this, warnung, "Spielstand " + (eigen == null ? "erstellen" : "zurücksetzen"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            string gesichert = null;
            try
            {
                gesichert = StandSichern(ziel, "vor_Zuruecksetzen");
                StandLeeren(ziel);
                Directory.CreateDirectory(ziel);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Der Spielstand-Ordner ließ sich nicht vorbereiten:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (eigen == null && !EinstellungSchreiben(name)) return;
            Neuladen();
            SpielstaendeLaden();
            MessageBox.Show(this, Nominativ(q).Substring(0, 1).ToUpper() + Nominativ(q).Substring(1) + " hat jetzt einen eigenen, leeren Spielstand."
                + (gesichert != null ? "\n\nDer vorherige Stand ist gesichert unter:\n" + gesichert : ""), Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---------- Spielstand einer anderen Version übernehmen ----------

        private sealed class StandQuelle
        {
            public string Ordner;
            public string Titel;
        }

        private List<StandQuelle> StandQuellen(string ziel)
        {
            var liste = new List<StandQuelle>();
            var nutzer = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in Installation.Finden())
            {
                string o = SpielstandAblage.OrdnerFuer(i.Ordner);
                if (!nutzer.ContainsKey(o)) nutzer[o] = new List<string>();
                nutzer[o].Add(i.Name);
            }
            var ordner = new List<string>(nutzer.Keys);
            try
            {
                foreach (string d in Directory.GetDirectories(SpielstandAblage.Basis, "9Kings*"))
                {
                    string n = Path.GetFileName(d);
                    if (n.Contains("_alt_") || n.Contains("Sicherung")) continue;
                    if (!ordner.Any(x => string.Equals(x, d, StringComparison.OrdinalIgnoreCase))) ordner.Add(d);
                }
            }
            catch { }
            foreach (string o in ordner)
            {
                if (string.Equals(o.TrimEnd('\\'), ziel.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                if (!SpielstandAblage.HatDaten(o)) continue;
                string n = Path.GetFileName(o);
                string wer;
                List<string> l;
                if (nutzer.TryGetValue(o, out l)) wer = string.Join(", ", l.ToArray());
                else if (n == "9Kings Demo") wer = "Steam-Demo";
                else if (n == "9Kings GOG") wer = "GOG-Version";
                else if (n == "9Kings Steam") wer = "Steam-Version";
                else wer = n;
                string art = n == SpielstandAblage.Gemeinsam ? "gemeinsamer Spielstand" : "eigener Spielstand";
                var st = Spielstand.Lesen(o, Spielstand.SpielstandDatei(o));
                string stand = st.Mehrspieler ? "unterbrochenes Mehrspieler-Match" : st.Jahr >= 0 ? "aktiver Run: " + st.Kurz() : "kein aktiver Run";
                string geparkt = RunAblage.GeparktText(o);
                DateTime zeit = Directory.GetFiles(o, "*.json").Select(File.GetLastWriteTime).DefaultIfEmpty(DateTime.MinValue).Max();
                liste.Add(new StandQuelle
                {
                    Ordner = o,
                    Titel = wer + " (" + art + ")\nzuletzt gespeichert " + zeit.ToString("dd.MM.yyyy HH:mm") + "\n" + stand
                        + "\n" + (geparkt == "" ? "keine geparkten Runs" : "dazu " + geparkt)
                });
            }
            return liste;
        }

        private void SpielstandUebernehmen()
        {
            if (string.IsNullOrEmpty(_spiel) || LaeuftWarnung()) return;
            string q = Quelle;
            string ziel = SpielstandAblage.OrdnerFuer(_spiel);
            var quellen = StandQuellen(ziel);
            if (quellen.Count == 0)
            {
                MessageBox.Show(this, "Es gibt keinen Spielstand einer anderen Version, den " + Nominativ(q) + " übernehmen könnte.\n\n"
                    + "Alle gefundenen Versionen nutzen denselben Spielstand wie " + Nominativ(q) + ".", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var o = _o;
            Func<int, int> s = v => (int)Math.Round(v * o.Faktor);
            StandQuelle wahl = null;
            string eigeneRuns = RunAblage.RunsText(ziel);
            bool behalten = false;
            using (var f = new Form())
            {
                f.Text = "Spielstand übernehmen";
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
                var titel = new Label { Text = "Von welcher Version soll " + Nominativ(q) + " den Spielstand übernehmen?", Font = o.Ueberschrift,
                    ForeColor = o.Spiel ? o.Akzent : o.Text, Location = new Point(s(18), s(16)), MaximumSize = new Size(breite, 0), AutoSize = true };
                f.Controls.Add(titel);
                var info = new Label { Text = "Der gewählte Spielstand ersetzt den jetzigen Stand " + Anzeige(q) + " (Ordner „" + Path.GetFileName(ziel)
                    + "“). Der jetzige Stand wird vorher gesichert. Die Quelle bleibt unverändert."
                    + (SpielstandAblage.EigenerName(_spiel) == null ? " Achtung: Diese Version nutzt den gemeinsamen Spielstand, die Übernahme gilt also für alle Versionen, die ihn nutzen." : "")
                    + "\n\n" + RunsModZeile() + ".",
                    Location = new Point(s(18), titel.Bottom + s(10)), MaximumSize = new Size(breite, 0), AutoSize = true };
                f.Controls.Add(info);
                int y = info.Bottom + s(14);
                foreach (var qu in quellen)
                {
                    var k = qu;
                    var b = new Button { Text = k.Titel, TextAlign = ContentAlignment.MiddleLeft, Location = new Point(s(18), y),
                        Size = new Size(breite, s(104)), Padding = new Padding(s(10), 0, 0, 0), Font = o.Knopf };
                    if (o.Spiel)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.BackColor = o.Flaeche;
                        b.ForeColor = o.Text;
                        b.FlatAppearance.BorderColor = o.Rand;
                        b.FlatAppearance.MouseOverBackColor = o.FlaecheHell;
                        b.Cursor = Cursors.Hand;
                    }
                    b.Click += delegate { wahl = k; f.DialogResult = DialogResult.OK; };
                    f.Controls.Add(b);
                    y = b.Bottom + s(10);
                }
                HakenKasten haken = null;
                if (eigeneRuns != "")
                {
                    haken = new HakenKasten { Text = "Die Runs " + Anzeige(q) + " behalten und zusätzlich parken (" + eigeneRuns + ")",
                        Checked = RunAblage.Zustand(_spiel) == ModZustand.Aktiv, Font = o.Basis, ForeColor = o.Text, BackColor = o.Hintergrund,
                        KastenFarbe = o.Flaeche, KastenRand = o.Rand, KastenAnFarbe = o.Flaeche, HakenFarbe = o.Spiel ? o.Akzent : o.Text };
                    haken.Bounds = new Rectangle(new Point(s(18), y + s(2)), new Size(breite, haken.GetPreferredSize(new Size(breite, 0)).Height));
                    f.Controls.Add(haken);
                    y = haken.Bottom + s(10);
                }
                f.ClientSize = new Size(breite + s(36), y + s(8));
                if (f.ShowDialog(this) != DialogResult.OK || wahl == null) return;
                behalten = haken != null && haken.Checked;
            }

            if (MessageBox.Show(this, "Spielstand übernehmen?\n\nVon: " + wahl.Titel.Split('\n')[0] + "\nNach: " + Nominativ(q)
                + " (Ordner „" + Path.GetFileName(ziel) + "“)\n\nDer jetzige Stand wird vorher gesichert."
                + (eigeneRuns == "" ? "" : behalten ? " Seine Runs bleiben zusätzlich als geparkte erhalten."
                    : " Seine Runs (" + eigeneRuns + ") sind danach nur noch in dieser Sicherung."), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            string gesichert;
            int behaltene = 0, doppelt = 0;
            try
            {
                gesichert = StandSichern(ziel, "vor_Uebernahme");
                StandLeeren(ziel);
                Directory.CreateDirectory(ziel);
                foreach (string datei in Directory.GetFiles(wahl.Ordner)) File.Copy(datei, Path.Combine(ziel, Path.GetFileName(datei)), true);
                foreach (string u in Directory.GetDirectories(wahl.Ordner))
                {
                    string n = Path.GetFileName(u);
                    if (n.StartsWith("Sicherungen", StringComparison.OrdinalIgnoreCase)) continue; // jede Version behält ihre eigenen Sicherungen
                    SpielstandAblage.OrdnerKopieren(u, Path.Combine(ziel, n));
                }
                if (behalten && gesichert != null) behaltene = RunAblage.Mitnehmen(gesichert, ziel, out doppelt);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Der Spielstand ließ sich nicht übernehmen:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Neuladen();
            SpielstaendeLaden();
            string runs = "";
            if (behaltene > 0) runs += "\n\n" + (behaltene == 1 ? "Ein bisheriger Run ist" : behaltene + " bisherige Runs sind") + " zusätzlich geparkt.";
            if (doppelt > 0) runs += "\n\n" + (doppelt == 1 ? "Einen Run gab es in beiden Spielständen. Es gilt der übernommene Stand, der bisherige liegt in der Sicherung."
                : doppelt + " Runs gab es in beiden Spielständen. Es gelten die übernommenen Stände, die bisherigen liegen in der Sicherung.");
            var neuAktiv = RunAblage.Aktiver(ziel);
            int belegt = RunAblage.Geparkte(ziel).Count + (neuAktiv != null && !neuAktiv.Mehrspieler ? 1 : 0), plaetze = RunAblage.Hoechstzahl(_spiel);
            if (belegt > plaetze) runs += "\n\nDamit sind " + belegt + " von " + plaetze + " Plätzen belegt. Alle Runs lassen sich fortsetzen, ein neuer startet erst wieder, wenn ein Platz frei ist.";
            MessageBox.Show(this, "Spielstand übernommen." + runs + (gesichert != null ? "\n\nDer vorherige Stand ist gesichert unter:\n" + gesichert : ""), Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            RunsModAnbieten(ziel);
        }
    }
}
