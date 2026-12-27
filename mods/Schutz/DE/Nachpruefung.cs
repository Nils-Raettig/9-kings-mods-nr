using System;

namespace NineKingsSchutz
{
    /// <summary>
    /// Beobachtet nach einem verhinderten Speichern, ob die Truppen ihre Werte noch bekommen.
    /// Beim Fortsetzen eines Durchgangs speichert das Spiel schon, während die Truppen noch aufgestellt werden. Bis dahin
    /// stehen ihre Werte auf 0, kurz danach stimmen sie. Ein Hinweis ist nur nötig, wenn die Werte auf 0 bleiben.
    /// </summary>
    internal sealed class Nachpruefung
    {
        internal enum Ergebnis { Warten, Erholt, BleibtNull, Beendet }

        private const float Frist = 10f, Abstand = 1f, AbstandGemeldet = 5f;

        public readonly Stand Gesperrt;
        /// <summary>Der gespeicherte Stand desselben Durchgangs, null = es gibt noch keinen.</summary>
        public readonly Stand Gespeichert;
        /// <summary>true = Der Stand gehört zu einer Quest, die die Mod Parallele Runs speichert.</summary>
        public readonly bool Quest;
        public bool Gemeldet { get; private set; }

        private float _vergangen, _bisPruefung = Abstand;
        private int _unlesbar;

        public Nachpruefung(Stand gesperrt, Stand gespeichert, bool quest) { Gesperrt = gesperrt; Gespeichert = gespeichert; Quest = quest; }

        /// <summary>true = Durch das verhinderte Speichern fehlt ein ganzes Jahr oder der ganze Durchgang auf der Platte.</summary>
        public bool StandFehlt { get { return Gespeichert == null || Gespeichert.Jahr != Gesperrt.Jahr; } }

        /// <param name="dauer">Sekunden seit dem letzten Bild.</param>
        /// <param name="lesen">Liest die Werte, die gerade im Spiel gelten. null = kein laufender Durchgang.</param>
        public Ergebnis Weiter(float dauer, Func<Stand> lesen)
        {
            // Ladehänger zählen kaum mit, denn in dieser Zeit stellt das Spiel keine Truppen auf.
            dauer = Math.Min(dauer, 0.1f);
            _vergangen += dauer;
            _bisPruefung -= dauer;
            if (_bisPruefung > 0f) return Ergebnis.Warten;
            _bisPruefung = Gemeldet ? AbstandGemeldet : Abstand;

            Stand jetzt = lesen();
            if (jetzt == null || jetzt.Durchgang != Gesperrt.Durchgang || jetzt.Truppen.Count == 0)
            {
                _bisPruefung = Abstand;
                return ++_unlesbar >= 3 ? Ergebnis.Beendet : Ergebnis.Warten;
            }
            _unlesbar = 0;
            if (!jetzt.Defekt(Gespeichert)) return Ergebnis.Erholt;
            if (Gemeldet || _vergangen < Frist) return Ergebnis.Warten;
            Gemeldet = true;
            return Ergebnis.BleibtNull;
        }
    }
}
