using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace NineKingsRuns
{
    /// <summary>Die Eckdaten eines gespeicherten Runs, gelesen aus dem Inhalt einer GameSnapshot.json.</summary>
    internal sealed class Lauf
    {
        public string Datei;
        public bool Aktiv;              // GameSnapshot.json selbst, also der Run, den "Fortsetzen" im Spiel lädt
        public bool Lesbar;
        public DateTime Gespeichert;
        public string Version = "";
        public string Koenig = "";      // interner Name, z. B. "Nothing"
        public string Schwierigkeit = ""; // interner Name, z. B. "Difficulty_KingII"
        public readonly List<string> Gegner = new List<string>();
        public int Seed, Jahr = -1, Leben = -1;
        public double Spielzeit = -1;   // Sekunden
        public bool Mehrspieler;        // Zwischenstand eines Mehrspieler-Matches, lässt sich nicht fortsetzen
        public string Quest = "";       // Textschlüssel der Quest, z. B. "Challenge_Landfill"
        public int QuestStufe;          // 0 = keine Quest von der Karte, sonst 1 bis 3
        public bool TaeglicheQuest;

        public bool IstQuest { get { return QuestStufe > 0 || TaeglicheQuest; } }

        public static Lauf Lesen(string datei, bool aktiv)
        {
            var l = new Lauf { Datei = datei, Aktiv = aktiv };
            try
            {
                l.Gespeichert = File.GetLastWriteTime(datei);
                l.Auswerten(File.ReadAllText(datei, Encoding.UTF8));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return l;
        }

        internal void Auswerten(string json)
        {
            // Ein abgeschnittener Stand endet nicht mit der schließenden Klammer.
            if (string.IsNullOrEmpty(json) || !json.TrimEnd().EndsWith("}", StringComparison.Ordinal)) return;
            // Alles Nötige steht vor den Feldern, danach kommen nur noch die großen Datenmengen.
            int ende = json.IndexOf("\"Areas\"", StringComparison.Ordinal);
            if (ende < 0) return;
            string kopf = json.Substring(0, ende);

            double zahl;
            if (!Zahl(kopf, "Seed", out zahl)) return;
            Seed = (int)zahl;
            if (!Zahl(kopf, "WaveNumber", out zahl)) return;
            Jahr = (int)zahl;
            if (Zahl(kopf, "PlayerLifes", out zahl)) Leben = (int)zahl;
            if (Zahl(kopf, "UnscaledTimeInGame", out zahl)) Spielzeit = zahl;
            Mehrspieler = Wahr(kopf, "IsMultiplayer");
            TaeglicheQuest = Wahr(kopf, "IsDailyChallenge");
            if (Zahl(kopf, "ChallengeDifficulty", out zahl)) QuestStufe = (int)zahl;
            Quest = Text(kopf, "ChallengeNameTerm");
            Version = Text(kopf, "Version");
            Koenig = Text(kopf, "PlayerKing");
            Schwierigkeit = Text(kopf, "Difficulty");
            Match m = Regex.Match(kopf, "\"EnemyKings\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (m.Success)
                foreach (Match g in Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"")) Gegner.Add(g.Groups[1].Value);
            Lesbar = Koenig.Length > 0;
        }

        private static string Text(string t, string name)
        {
            Match m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static bool Wahr(string t, string name)
        {
            return Regex.IsMatch(t, "\"" + name + "\"\\s*:\\s*true");
        }

        private static bool Zahl(string t, string name, out double wert)
        {
            Match m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*(-?[0-9][0-9.eE+-]*)");
            wert = 0;
            return m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out wert);
        }
    }
}
