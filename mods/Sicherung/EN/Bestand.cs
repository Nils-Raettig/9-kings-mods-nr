using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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

        /// <summary>Neueste gesunde Sicherung, null = keine.</summary>
        public static Stand NeuesteGesunde(string ziel)
        {
            List<string> l = Alle(ziel);
            for (int i = l.Count - 1; i >= 0; i--)
            {
                if (IstDefekt(l[i])) continue;
                Stand s = Stand.Lesen(Datei(l[i]));
                if (s != null) return s;
            }
            return null;
        }

        /// <summary>Kennzeichnet Sicherungen aus früheren Versionen, die Nullwerte enthalten. Gibt ihre Namen zurück.</summary>
        public static List<string> Markieren(string ziel)
        {
            List<string> neu = new List<string>();
            Stand gut = null;
            foreach (string d in Alle(ziel))
            {
                if (IstDefekt(d)) continue;
                Stand s = Stand.Lesen(Datei(d));
                if (s == null) continue;
                if (!s.Defekt(gut)) { gut = s; continue; }
                try { Directory.Move(d, d + Zusatz); neu.Add(Path.GetFileName(d)); }
                catch (IOException) { } // gerade geöffnet: beim nächsten Start erneut
                catch (UnauthorizedAccessException) { }
            }
            return neu;
        }

        /// <summary>Behält die neuesten gesunden Sicherungen und getrennt davon die zwei neuesten defekten.</summary>
        public static void Aufraeumen(string ziel, int behalten)
        {
            int gesund = 0, defekt = 0;
            List<string> l = Alle(ziel);
            for (int i = l.Count - 1; i >= 0; i--)
            {
                bool weg = IstDefekt(l[i]) ? ++defekt > DefekteBehalten : ++gesund > Math.Max(1, behalten);
                if (weg) Directory.Delete(l[i], true);
            }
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
