using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace NineKingsSicherung
{
    /// <summary>
    /// Erkennt Spielstände, in denen die Werte der Truppen auf 0 gefallen sind.
    /// So ein Stand entsteht, wenn das Spiel speichert, während die Truppen noch keine Werte haben (z. B. weil ein
    /// Durchgang noch nicht fertig geladen ist). Karten, Stufen und Zauber sind dann noch da, aber Gesundheit und
    /// Schaden aller Truppen stehen auf 0.
    /// Gleiche Datei in den Mods Schutz und Sicherung: Änderungen bitte in beiden übernehmen.
    /// </summary>
    internal sealed class Stand
    {
        internal struct Feld
        {
            public string Karte;
            public int Anzahl;
            public double Gesundheit;

            // Auch NaN gilt als kaputt. Felder ohne Einheiten zählen nicht mit.
            public bool Null { get { return Anzahl > 0 && !(Gesundheit > 0); } }
            public bool Gesund { get { return Anzahl > 0 && Gesundheit > 0; } }
        }

        public int Durchgang;   // WaveData.Seed, bleibt im ganzen Durchgang gleich
        public int Jahr = -1;

        /// <summary>Nur Felder mit Truppen, Schlüssel "x,y".</summary>
        public readonly Dictionary<string, Feld> Truppen = new Dictionary<string, Feld>();

        public int AnzahlNull
        {
            get
            {
                int n = 0;
                foreach (Feld f in Truppen.Values) if (f.Null) n++;
                return n;
            }
        }

        public void Hinzu(int x, int y, string karte, int anzahl, double gesundheit)
        {
            Truppen[x + "," + y] = new Feld { Karte = karte, Anzahl = anzahl, Gesundheit = gesundheit };
        }

        /// <summary>
        /// true = Stand nicht verwenden. Entweder haben alle Truppen den Wert 0, oder ein Feld, das im Vergleichsstand
        /// desselben Durchgangs noch gesund war, steht jetzt auf 0. Ein einzelnes neues Feld mit 0 reicht nicht.
        /// </summary>
        public bool Defekt(Stand vergleich)
        {
            bool eineNull = false, eineGesund = false;
            foreach (Feld f in Truppen.Values)
            {
                if (f.Null) eineNull = true;
                if (f.Gesund) eineGesund = true;
            }
            if (!eineNull) return false;
            if (!eineGesund) return true;
            if (vergleich == null || vergleich.Durchgang != Durchgang) return false;
            foreach (KeyValuePair<string, Feld> p in Truppen)
            {
                Feld alt;
                if (p.Value.Null && vergleich.Truppen.TryGetValue(p.Key, out alt) && alt.Gesund && alt.Karte == p.Value.Karte) return true;
            }
            return false;
        }

        /// <summary>Liest den Inhalt einer GameSnapshot.json. null = kein lesbarer Spielstand.</summary>
        public static Stand Lesen(string json)
        {
            if (string.IsNullOrEmpty(json) || !json.TrimEnd().EndsWith("}")) return null;
            int areas = json.IndexOf("\"Areas\"", StringComparison.Ordinal);
            if (areas < 0) return null;

            Stand s = new Stand();
            string kopf = json.Substring(0, areas);
            double zahl;
            if (!Zahl(kopf, "Seed", out zahl)) return null;
            s.Durchgang = (int)zahl;
            if (Zahl(kopf, "WaveNumber", out zahl)) s.Jahr = (int)zahl;

            // Jedes Feld beginnt mit IsUnlocked. Das letzte Stück reicht über das Ende der Felder hinaus,
            // das stört nicht: Es zählt immer nur der erste Treffer.
            string[] teile = json.Substring(areas).Split(new[] { "\"IsUnlocked\"" }, StringSplitOptions.None);
            for (int i = 1; i < teile.Length; i++)
            {
                string t = teile[i];
                if (Text(t, "PlacedEntityType") != "Troop") continue;
                double x, y, anzahl, hp;
                if (!Zahl(t, "XCoordinate", out x) || !Zahl(t, "YCoordinate", out y) ||
                    !Zahl(t, "TroopQuantity", out anzahl) || !Zahl(t, "MaxHP", out hp)) continue;
                s.Hinzu((int)x, (int)y, Text(t, "PlacedCardName"), (int)anzahl, hp);
            }
            return s;
        }

        private static string Text(string t, string name)
        {
            Match m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static bool Zahl(string t, string name, out double wert)
        {
            Match m = Regex.Match(t, "\"" + name + "\"\\s*:\\s*\"?([^\\s,\"}]+)");
            wert = 0;
            return m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out wert);
        }
    }
}
