using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace NineKingsSicherung
{
    /// <summary>
    /// Verwaltet die Sicherungsordner. Stände mit Nullwerten tragen den Zusatz _DEFEKT (in beiden Sprachfassungen gleich,
    /// weil auch der Launcher ihn liest). Sie zählen nicht zu den behaltenen Sicherungen und verdrängen keine gesunde.
    /// </summary>
    internal static class Bestand
    {
        public const string Zusatz = "_DEFEKT";
        private const int DefekteBehalten = 2;
        private const int JeJahrBehalten = 3;

        public static bool IstDefekt(string ordner)
        {
            return ordner.EndsWith(Zusatz, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Alle Sicherungen, die älteste zuerst.</summary>
        public static List<string> Alle(string ziel)
        {
            List<string> l = new List<string>();
            foreach (string d in Directory.GetDirectories(ziel))
            {
                string n = Path.GetFileName(d);
                if (n.Length >= 19 && char.IsDigit(n[0]) && n[4] == '-') l.Add(d);
            }
            l.Sort(StringComparer.Ordinal);
            return l;
        }

        /// <summary>
        /// Kennung des Durchgangs (WaveData.Seed), null = nicht lesbar. Sie steht ganz am Anfang der Datei,
        /// deshalb muss dafür nicht der ganze Spielstand gelesen werden.
        /// </summary>
        public static string Durchgang(string datei)
        {
            try
            {
                using (FileStream fs = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                {
                    char[] anfang = new char[16384];
                    Match m = Regex.Match(new string(anfang, 0, sr.ReadBlock(anfang, 0, anfang.Length)), "\"Seed\"\\s*:\\s*(-?\\d+)");
                    return m.Success ? m.Groups[1].Value : null;
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// <summary>Durchgänge, die noch laufen: der aktive und die von der Mod Parallele Runs geparkten.</summary>
        public static HashSet<string> Laufende(string spielstandOrdner)
        {
            HashSet<string> l = new HashSet<string>();
            List<string> dateien = new List<string> { Path.Combine(spielstandOrdner, "GameSnapshot.json") };
            string runs = Path.Combine(spielstandOrdner, "Runs");
            if (Directory.Exists(runs)) dateien.AddRange(Directory.GetFiles(runs, "*.json"));
            foreach (string d in dateien)
            {
                string k = File.Exists(d) ? Durchgang(d) : null;
                if (k != null) l.Add(k);
            }
            return l;
        }

        /// <summary>Ordner der neuesten Sicherung dieses Durchgangs, null = keine.</summary>
        public static string Neueste(string ziel, string durchgang)
        {
            List<string> l = Alle(ziel);
            for (int i = l.Count - 1; i >= 0; i--)
                if (Durchgang(Path.Combine(l[i], "GameSnapshot.json")) == durchgang) return l[i];
            return null;
        }

        /// <summary>Neueste gesunde Sicherung dieses Durchgangs, null = keine.</summary>
        public static Stand NeuesteGesunde(string ziel, string durchgang)
        {
            List<string> l = Alle(ziel);
            for (int i = l.Count - 1; i >= 0; i--)
            {
                if (IstDefekt(l[i]) || Durchgang(Path.Combine(l[i], "GameSnapshot.json")) != durchgang) continue;
                Stand s = Stand.Lesen(Datei(l[i]));
                if (s != null) return s;
            }
            return null;
        }

        /// <summary>Kennzeichnet Sicherungen aus früheren Versionen, die Nullwerte enthalten. Gibt ihre Namen zurück.</summary>
        public static List<string> Markieren(string ziel)
        {
            List<string> neu = new List<string>();
            Dictionary<int, Stand> gute = new Dictionary<int, Stand>();
            foreach (string d in Alle(ziel))
            {
                if (IstDefekt(d)) continue;
                Stand s = Stand.Lesen(Datei(d));
                if (s == null) continue;
                Stand gut;
                gute.TryGetValue(s.Durchgang, out gut);
                if (!s.Defekt(gut)) { gute[s.Durchgang] = s; continue; }
                try { Directory.Move(d, d + Zusatz); neu.Add(Path.GetFileName(d)); }
                catch (IOException) { } // gerade geöffnet: beim nächsten Start erneut
                catch (UnauthorizedAccessException) { }
            }
            return neu;
        }

        /// <summary>
        /// Behält je laufendem Durchgang die gesunden Sicherungen der neuesten Jahre und getrennt davon die zwei neuesten defekten.
        /// Gezählt werden Jahre, nicht Sicherungen: Wer einen älteren Stand wiederherstellt und dasselbe Jahr mehrmals speichert,
        /// verdrängt damit keine Jahre davor. Je Jahr bleiben die erste und die zwei neuesten Sicherungen.
        /// Durchgänge, die es nicht mehr gibt, teilen sich zusammen noch einmal dieselbe Anzahl.
        /// </summary>
        public static void Aufraeumen(string ziel, int behalten, HashSet<string> laufende)
        {
            Dictionary<string, HashSet<string>> jahre = new Dictionary<string, HashSet<string>>();
            Dictionary<string, List<string>> jeJahr = new Dictionary<string, List<string>>();
            Dictionary<string, int> defekte = new Dictionary<string, int>();
            List<string> weg = new List<string>();
            List<string> l = Alle(ziel);
            for (int i = l.Count - 1; i >= 0; i--)
            {
                string durchgang = Durchgang(Path.Combine(l[i], "GameSnapshot.json"));
                string gruppe = durchgang == null || !laufende.Contains(durchgang) ? "beendet" : durchgang;
                if (IstDefekt(l[i]))
                {
                    int n;
                    defekte.TryGetValue(gruppe, out n);
                    defekte[gruppe] = ++n;
                    if (n > DefekteBehalten) weg.Add(l[i]);
                    continue;
                }
                HashSet<string> bekannt;
                if (!jahre.TryGetValue(gruppe, out bekannt)) jahre[gruppe] = bekannt = new HashSet<string>();
                string jahr = durchgang + "/" + Jahr(l[i]);
                if (!bekannt.Contains(jahr))
                {
                    if (bekannt.Count >= Math.Max(1, behalten)) { weg.Add(l[i]); continue; }
                    bekannt.Add(jahr);
                    jeJahr[gruppe + "|" + jahr] = new List<string>();
                }
                jeJahr[gruppe + "|" + jahr].Add(l[i]);
            }
            // Die neueste steht vorn, die erste des Jahres hinten.
            foreach (List<string> j in jeJahr.Values)
                for (int i = JeJahrBehalten - 1; i < j.Count - 1; i++) weg.Add(j[i]);
            foreach (string d in weg) Directory.Delete(d, true);
        }

        /// <summary>Jahr aus dem Ordnernamen. Ohne Angabe zählt der Ordner als eigenes Jahr.</summary>
        private static string Jahr(string ordner)
        {
            string n = Path.GetFileName(ordner);
            Match m = Regex.Match(n, "_Welle(-?\\d+)");
            return m.Success ? m.Groups[1].Value : n;
        }

        private static string Datei(string ordner)
        {
            string p = Path.Combine(ordner, "GameSnapshot.json");
            return File.Exists(p) ? LesenMitWiederholung(p) : null;
        }

        public static string LesenMitWiederholung(string pfad)
        {
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    using (FileStream fs = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                        return sr.ReadToEnd();
                }
                catch (IOException)
                {
                    Thread.Sleep(200);
                }
            }
            return null;
        }
    }
}
