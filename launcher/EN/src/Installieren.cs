// Mods selbst installieren: Fehlt in einer Spielversion BepInEx (z. B. in der frisch
// installierten Steam-Demo), kopiert der Launcher BepInEx und alle Mods aus einer
// anderen Installation, in der sie schon laufen. Spielabhängige Dateien (interop, cache,
// Logs) werden nicht kopiert, die erzeugt BepInEx beim ersten Start passend neu.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace NineKingsLauncher
{
    internal static class ModInstallation
    {
        // Dateien im Spielordner (Doorstop-Lader, Konfiguration, Schrift der Mods)
        private static readonly string[] Dateien = { "version.dll", "winhttp.dll", "doorstop_config.ini", ".doorstop_version", "TauSans.ttf" };
        // Ordner, die ganz kopiert werden
        private static readonly string[] Ordner = { "dotnet", @"BepInEx\core", @"BepInEx\unity-libs", @"BepInEx\patchers", @"BepInEx\plugins", @"BepInEx\plugins_aus", @"BepInEx\config" };

        // Mods, die in der Steam-Demo nicht funktionieren (die Demo hat keine Fähigkeiten)
        public static readonly string[] NichtInDemo = { "NineKingsAblage.dll" };

        public static void DemoBereinigen(string spiel)
        {
            foreach (string dll in NichtInDemo)
                foreach (string o in new[] { @"BepInEx\plugins", @"BepInEx\plugins_aus" })
                {
                    string f = Path.Combine(Path.Combine(spiel, o), dll);
                    if (File.Exists(f)) File.Delete(f);
                }
        }

        public static bool Installiert(string spiel)
        {
            if (string.IsNullOrEmpty(spiel)) return false;
            return File.Exists(Path.Combine(spiel, @"BepInEx\core\BepInEx.Unity.IL2CPP.dll"))
                && (File.Exists(Path.Combine(spiel, "version.dll")) || File.Exists(Path.Combine(spiel, "winhttp.dll")));
        }

        public static void Kopieren(string quelle, string ziel)
        {
            foreach (string d in Dateien)
            {
                string q = Path.Combine(quelle, d);
                if (File.Exists(q)) File.Copy(q, Path.Combine(ziel, d), true);
            }
            foreach (string o in Ordner)
            {
                string q = Path.Combine(quelle, o);
                if (Directory.Exists(q)) OrdnerKopieren(q, Path.Combine(ziel, o), o != @"BepInEx\config");
            }
            if (Installation.QuelleVon(ziel) == "Steam Demo") DemoBereinigen(ziel);
            SchnellstartEinstellen(ziel);
        }

        // Neuinstallation aus dem Mod-Paket: BepInEx, Doorstop und alle Mods werden mit den
        // Fassungen aus dem Paket überschrieben. Ein- und Ausschalten bleibt erhalten (eine
        // ausgeschaltete Mod wird in plugins_aus ersetzt), persönliche Mod-Einstellungen bleiben.
        // interop und cache bleiben ebenfalls, damit der nächste Start nicht wieder lange dauert.
        public static void NeuInstallieren(string quelle, string ziel)
        {
            foreach (string d in Dateien)
            {
                string q = Path.Combine(quelle, d);
                if (File.Exists(q)) File.Copy(q, Path.Combine(ziel, d), true);
            }
            foreach (string o in new[] { "dotnet", @"BepInEx\core", @"BepInEx\unity-libs", @"BepInEx\patchers" })
            {
                string q = Path.Combine(quelle, o);
                if (Directory.Exists(q)) OrdnerKopieren(q, Path.Combine(ziel, o), true);
            }
            string cfgQ = Path.Combine(quelle, @"BepInEx\config\BepInEx.cfg");
            if (File.Exists(cfgQ))
            {
                Directory.CreateDirectory(Path.Combine(ziel, @"BepInEx\config"));
                File.Copy(cfgQ, Path.Combine(ziel, @"BepInEx\config\BepInEx.cfg"), true);
            }
            string an = Path.Combine(ziel, @"BepInEx\plugins"), aus = Path.Combine(ziel, @"BepInEx\plugins_aus");
            Directory.CreateDirectory(an);
            foreach (string f in Directory.GetFiles(Path.Combine(quelle, @"BepInEx\plugins"), "*.dll"))
            {
                string name = Path.GetFileName(f);
                string zAus = Path.Combine(aus, name);
                if (File.Exists(zAus) && !File.Exists(Path.Combine(an, name))) File.Copy(f, zAus, true);
                else File.Copy(f, Path.Combine(an, name), true);
            }
            if (Installation.QuelleVon(ziel) == "Steam Demo") DemoBereinigen(ziel);
            SchnellstartEinstellen(ziel);
        }

        // Schnellerer Start: BepInEx lädt sonst vor den Mods alle rund 150 Interop-Dateien
        // (BepInEx\interop, zusammen etwa 85 MB). Beim ersten Start sind die frisch erzeugt und
        // werden dabei einzeln vom Virenscanner geprüft, das dauerte bis zu fünf Minuten.
        // Ohne Vorladen holt .NET nur die Dateien, die die Mods wirklich brauchen.
        public static void SchnellstartEinstellen(string spiel)
        {
            string cfg = Path.Combine(spiel, @"BepInEx\config\BepInEx.cfg");
            if (!File.Exists(cfg)) return;
            var zeilen = new List<string>(File.ReadAllLines(cfg));
            bool gefunden = false, geaendert = false;
            for (int i = 0; i < zeilen.Count; i++)
            {
                string t = zeilen[i].Trim();
                if (!t.StartsWith("PreloadIL2CPPInteropAssemblies", StringComparison.OrdinalIgnoreCase)) continue;
                gefunden = true;
                if (t.Replace(" ", "").ToLowerInvariant() != "preloadil2cppinteropassemblies=false")
                { zeilen[i] = "PreloadIL2CPPInteropAssemblies = false"; geaendert = true; }
            }
            if (!gefunden)
            {
                int idx = zeilen.FindIndex(z => z.Trim().Equals("[IL2CPP]", StringComparison.OrdinalIgnoreCase));
                if (idx < 0) { zeilen.Add(""); zeilen.Add("[IL2CPP]"); idx = zeilen.Count - 1; }
                zeilen.Insert(idx + 1, "PreloadIL2CPPInteropAssemblies = false");
                zeilen.Insert(idx + 2, "");
                geaendert = true;
            }
            if (geaendert) File.WriteAllLines(cfg, zeilen.ToArray(), new System.Text.UTF8Encoding(true));
        }

        public static bool SchnellstartAktiv(string spiel)
        {
            try
            {
                string cfg = Path.Combine(spiel, @"BepInEx\config\BepInEx.cfg");
                if (!File.Exists(cfg)) return true;
                foreach (string z in File.ReadAllLines(cfg))
                {
                    string t = z.Replace(" ", "").Trim().ToLowerInvariant();
                    if (t.StartsWith("preloadil2cppinteropassemblies=")) return t == "preloadil2cppinteropassemblies=false";
                }
                return false;
            }
            catch { return true; }
        }

        private static void OrdnerKopieren(string q, string z, bool ueberschreiben)
        {
            Directory.CreateDirectory(z);
            foreach (string f in Directory.GetFiles(q))
            {
                string zf = Path.Combine(z, Path.GetFileName(f));
                if (ueberschreiben || !File.Exists(zf)) File.Copy(f, zf, true);
            }
            foreach (string u in Directory.GetDirectories(q))
                OrdnerKopieren(u, Path.Combine(z, Path.GetFileName(u)), ueberschreiben);
        }

        // ---------- Mod-Paket neben dem Launcher ----------
        // Enthält BepInEx und alle Mods, damit sich die Mods auch ohne andere Installation
        // einrichten lassen. Wird aus jeder geladenen Installation mit Mods aktuell gehalten.
        public static string PaketOrdner
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Mod-Paket"); }
        }

        public static void PaketAktualisieren(string quelle)
        {
            return; // English version: the mod package contains the English mods and must not be refreshed from installed (German) mods
#pragma warning disable 162
            if (!Installiert(quelle)) return;
            string paket = PaketOrdner;
            if (string.Equals(Path.GetFullPath(quelle).TrimEnd('\\'), Path.GetFullPath(paket).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
            bool neu = !Installiert(paket);
            string tmp = neu ? paket + ".neu" : paket;
            if (neu)
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                foreach (string d in Dateien)
                {
                    string q = Path.Combine(quelle, d);
                    if (File.Exists(q)) { Directory.CreateDirectory(tmp); File.Copy(q, Path.Combine(tmp, d), true); }
                }
                foreach (string o in new[] { "dotnet", @"BepInEx\core", @"BepInEx\unity-libs", @"BepInEx\patchers" })
                {
                    string q = Path.Combine(quelle, o);
                    if (Directory.Exists(q)) OrdnerKopieren(q, Path.Combine(tmp, o), true);
                }
                string cfg = Path.Combine(quelle, @"BepInEx\config\BepInEx.cfg");
                if (File.Exists(cfg))
                {
                    Directory.CreateDirectory(Path.Combine(tmp, @"BepInEx\config"));
                    File.Copy(cfg, Path.Combine(tmp, @"BepInEx\config\BepInEx.cfg"), true);
                }
            }
            // Mods: im Paket immer eingeschaltet, jeweils die neueste Datei
            string ziel = Path.Combine(tmp, @"BepInEx\plugins");
            Directory.CreateDirectory(ziel);
            foreach (string unter in new[] { @"BepInEx\plugins", @"BepInEx\plugins_aus" })
            {
                string q = Path.Combine(quelle, unter);
                if (!Directory.Exists(q)) continue;
                foreach (string f in Directory.GetFiles(q, "*.dll"))
                {
                    string z = Path.Combine(ziel, Path.GetFileName(f));
                    if (!File.Exists(z) || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(z)) File.Copy(f, z, true);
                }
            }
            if (neu)
            {
                if (Directory.Exists(paket)) Directory.Delete(paket, true);
                Directory.Move(tmp, paket);
            }
        }

        // Hilfsmodus mit Administratorrechten: --installieren "<Source>" "<Target>"
        public static int AlsAdmin(string quelle, string ziel, bool neu = false)
        {
            try { if (neu) NeuInstallieren(quelle, ziel); else Kopieren(quelle, ziel); return 0; }
            catch (Exception ex)
            {
                MessageBox.Show("The mods could not be installed:\n\n" + ex.Message, "GameStar-Mod-Launcher",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }
    }

    internal partial class Hauptfenster
    {
        internal static bool KeinInstallAngebot;
        private readonly Button _neuInstallKnopf = new Button();
        private readonly HashSet<string> _angeboten = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Installation, aus der die Mods kopiert werden können
        private Installation ModQuelle()
        {
            // Installiert wird immer aus dem eigenen Mod-Paket des Launchers. Fehlt es,
            // wird es einmal aus einer Installation mit Mods angelegt.
            if (!ModInstallation.Installiert(ModInstallation.PaketOrdner) && _installationen != null)
            {
                var andere = _installationen.FirstOrDefault(i => !string.Equals(i.Ordner, _spiel, StringComparison.OrdinalIgnoreCase)
                    && ModInstallation.Installiert(i.Ordner));
                if (andere != null) { try { ModInstallation.PaketAktualisieren(andere.Ordner); } catch { } }
            }
            if (ModInstallation.Installiert(ModInstallation.PaketOrdner))
                return new Installation { Quelle = "Paket", Ordner = ModInstallation.PaketOrdner };
            return null;
        }

        private string VersionsName()
        {
            var akt = _installationen == null ? null : _installationen.FirstOrDefault(i => string.Equals(i.Ordner, _spiel, StringComparison.OrdinalIgnoreCase));
            if (akt == null || akt.Quelle == "") return "this game version";
            return akt.Quelle == "Steam Demo" ? "the Steam demo" : "the " + akt.Name;
        }

        // Läuft 9 Kings aus genau diesem Ordner? (Die GOG-Version darf nebenher laufen.)
        private static bool LaeuftIn(string ordner)
        {
            foreach (var p in Process.GetProcessesByName("9Kings"))
            {
                try
                {
                    string pfad = Path.GetDirectoryName(p.MainModule.FileName);
                    if (string.Equals(pfad.TrimEnd('\\'), ordner.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch { return true; }
            }
            return false;
        }

        // Steht der erste Start mit Mods an? (BepInEx hat seine Interop-Dateien noch nicht erzeugt)
        private bool ErsterStartSteht()
        {
            if (!ModInstallation.Installiert(_spiel)) return false;
            string interop = Path.Combine(_spiel, @"BepInEx\interop");
            return !Directory.Exists(interop) || !File.Exists(Path.Combine(interop, "Assembly-CSharp.dll"));
        }

        // Knopf „Mods neu installieren“: BepInEx und alle Mods aus dem Mod-Paket neu aufspielen
        private void NeuInstallierenFragen()
        {
            if (string.IsNullOrEmpty(_spiel)) return;
            if (!ModInstallation.Installiert(_spiel))
            {
                if (ModQuelle() != null) { InstallationAnbieten(true); return; }
                MessageBox.Show(this, "The mods are not installed in this game version yet. \"Start game\" offers to install them.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var quelle = ModQuelle();
            if (quelle == null)
            {
                MessageBox.Show(this, "The \"Mod-Paket\" folder next to the launcher is missing. Without it the mods cannot be reinstalled.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (LaeuftIn(_spiel))
            {
                MessageBox.Show(this, "9 Kings is running from this folder. Close the game first, then the mods can be reinstalled.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string frage = "Reinstall BepInEx and all mods in " + VersionsName() + "?\r\n\r\n"
                + "BepInEx, the Doorstop loader and all mods are overwritten with the versions from the launcher's mod package"
                + " (including newer or self-modified mod files). Which mods are on or off stays as it is, "
                + "as do your mod settings and saves. The basic BepInEx settings (BepInEx.cfg) come from the package.";
            if (MessageBox.Show(this, frage, "Reinstall mods", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (OffeneAenderungen() > 0) Uebernehmen();

            string fehler = null;
            try { ModInstallation.NeuInstallieren(quelle.Ordner, _spiel); }
            catch (UnauthorizedAccessException)
            {
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath,
                        "--neuinstallieren \"" + quelle.Ordner + "\" \"" + _spiel + "\"");
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi)) { p.WaitForExit(); if (p.ExitCode != 0) fehler = ""; }
                }
                catch (Win32Exception ex)
                {
                    fehler = ex.NativeErrorCode == 1223 ? "The administrator prompt was cancelled. Without it the mods in the \"Program Files\" folder cannot be reinstalled." : ex.Message;
                }
            }
            catch (Exception ex) { fehler = ex.Message; }

            Neuladen();
            if (!string.IsNullOrEmpty(fehler))
                MessageBox.Show(this, fehler, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (fehler == null)
                MessageBox.Show(this, "The mods have been reinstalled in " + VersionsName() + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Nach dem Laden einmal je Ordner anbieten
        private void InstallationAnbietenSpaeter()
        {
            if (!KeinInstallAngebot && !Einstellungen.NurLesen && ModInstallation.Installiert(_spiel))
            {
                string q = _spiel;
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { ModInstallation.PaketAktualisieren(q); } catch { } });
            }
            if (KeinInstallAngebot || string.IsNullOrEmpty(_spiel) || ModInstallation.Installiert(_spiel)) return;
            if (_angeboten.Contains(_spiel) || ModQuelle() == null) return;
            if (IsHandleCreated && Visible) BeginInvoke(new Action(() => InstallationAnbieten(false)));
            else
            {
                EventHandler h = null;
                h = delegate { Shown -= h; BeginInvoke(new Action(() => InstallationAnbieten(false))); };
                Shown += h;
            }
        }

        // true = Mods sind (jetzt) installiert
        private bool InstallationAnbieten(bool beimStart)
        {
            if (string.IsNullOrEmpty(_spiel) || ModInstallation.Installiert(_spiel)) return true;
            var quelle = ModQuelle();
            if (quelle == null) return false;
            if (!beimStart && _angeboten.Contains(_spiel)) return false;
            _angeboten.Add(_spiel);

            string frage = "In " + VersionsName() + " the mods are not installed yet.\r\n\r\n"
                + "Should the launcher install BepInEx and all mods there now?\r\n\r\n"
                + "Afterwards all mods are enabled and can be turned off here as usual. "
                + "The first game start takes a little longer because BepInEx adjusts itself to this game version once.";
            if (beimStart) frage += "\r\n\r\n“No” starts the game without mods.";
            if (MessageBox.Show(this, frage, "Install mods", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;
            if (LaeuftIn(_spiel))
            {
                MessageBox.Show(this, "9 Kings is currently running from this folder. Close the game first, then the mods can be installed.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            string fehler = null;
            try { ModInstallation.Kopieren(quelle.Ordner, _spiel); }
            catch (UnauthorizedAccessException)
            {
                // Ordner unter "Programme": einmal Administratorrechte anfragen (UAC)
                try
                {
                    var psi = new ProcessStartInfo(Application.ExecutablePath,
                        "--installieren \"" + quelle.Ordner + "\" \"" + _spiel + "\"");
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    using (var p = Process.Start(psi)) { p.WaitForExit(); }
                }
                catch (Win32Exception ex)
                {
                    fehler = ex.NativeErrorCode == 1223
                        ? "The administrator prompt was cancelled. Without it the mods cannot be installed in the \"Program Files\" folder."
                        : ex.Message;
                }
            }
            catch (Exception ex) { fehler = ex.Message; }

            Neuladen();
            if (fehler != null)
                MessageBox.Show(this, fehler, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (ModInstallation.Installiert(_spiel))
                MessageBox.Show(this, "The mods are now installed in " + VersionsName() + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return ModInstallation.Installiert(_spiel);
        }
    }
}
