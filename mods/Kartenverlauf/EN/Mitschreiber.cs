using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace NineKingsKartenverlauf;

/// <summary>
/// Ordnet Änderungen auf dem Spielfeld der Karte oder dem Erlass zu, die sie ausgelöst haben.
///
/// Viele Karten wirken nicht sofort (Truppen erscheinen nacheinander, Verstärker geben Stufen weiter). Ein Eintrag bleibt
/// deshalb offen, bis sich die Werte beruhigt haben, die nächste Aktion kommt, das Jahr beginnt oder gespeichert wird.
/// Was sich zwischen zwei Einträgen ändert (Gebäude vor dem Kampf, Verluste, Segen), steht als eigener Eintrag "dazwischen".
/// </summary>
internal sealed class Mitschreiber
{
    private const double Ruhezeit = 1.5;

    private readonly string _ordner;
    private readonly Action<string, Zeile> _tabelle;        // neuer Eintrag; null = Tabelle ganz neu schreiben

    private string _datei;
    private int _seed;
    private string _koenig;
    private double _letzteZeit;

    private Dictionary<string, FeldStand> _letzter;         // Zustand am Ende des letzten Eintrags
    private int _letztesJahr;

    private Zeile _offen;
    private Dictionary<string, FeldStand> _offenVor, _probe;
    private double _ruhigSeit;

    public Mitschreiber(string ordner, Action<string, Zeile> tabelle) { _ordner = ordner; _tabelle = tabelle; }

    public bool Offen => _offen != null;
    public bool OhneAusgangsstand => _letzter == null;
    public string Datei => _datei;

    // ---------- Durchgang ----------

    /// <summary>Alles Gemerkte verwerfen, z.B. weil gerade ein Spielstand geladen wird.</summary>
    public void Vergessen()
    {
        _datei = null;
        Abbrechen();
    }

    /// <summary>Offenen Eintrag und letzten Zustand verwerfen, der Durchgang läuft weiter.</summary>
    public void Abbrechen()
    {
        _letzter = null;
        _offen = null;
        _offenVor = _probe = null;
    }

    /// <summary>Spielstand geladen: dort weiterschreiben, wo dieser Stand gespeichert wurde.</summary>
    public void Laden(int seed, string koenig, double zeit, int jahr)
    {
        _datei = Rohdaten.Fortsetzen(_ordner, seed, koenig, zeit, jahr);
        if (_datei == null) { Neu(seed, koenig, zeit, jahr); return; }
        _seed = seed;
        _koenig = koenig;
        _letzteZeit = zeit;
        _tabelle(_datei, null);
    }

    /// <summary>Vor jedem Eintrag: Ist es noch derselbe Durchgang? Sonst eine neue Datei beginnen.</summary>
    public void Pruefen(int seed, string koenig, double zeit, int jahr)
    {
        if (_datei == null || seed != _seed || koenig != _koenig || zeit < _letzteZeit - 1)
        {
            if (_datei != null) Vergessen();
            Neu(seed, koenig, zeit, jahr);
        }
        _letzteZeit = zeit;
    }

    private void Neu(int seed, string koenig, double zeit, int jahr)
    {
        Directory.CreateDirectory(_ordner);
        string beginn = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        string ende = "_" + koenig + "_" + seed.ToString(CultureInfo.InvariantCulture) + ".jsonl"; // danach sucht Fortsetzen
        _datei = Path.Combine(_ordner, beginn + ende);
        for (int i = 2; File.Exists(_datei); i++) _datei = Path.Combine(_ordner, beginn + "-" + i.ToString(CultureInfo.InvariantCulture) + ende);
        _seed = seed;
        _koenig = koenig;
        _letzteZeit = zeit;
        Rohdaten.Anhaengen(_datei, new Zeile { Typ = Zeile.Start, Zeit = zeit, Jahr = jahr, Seed = seed, Koenig = koenig });
        _tabelle(_datei, null);
    }

    // ---------- Ereignisse ----------

    /// <summary>Eine Karte wurde gelegt oder ein Erlass gewählt. "vor" ist der Zustand unmittelbar davor.</summary>
    public void Aktion(Zeile z, Dictionary<string, FeldStand> vor, Dictionary<string, FeldStand> nach, bool nochUnruhig, double echtzeit)
    {
        if (_offen != null) z.Ueberlappt = nochUnruhig ? true : null;
        Vergleich.Auffuellen(vor, _probe ?? _letzter);
        Vergleich.Auffuellen(nach, vor);
        if (_offen != null) Schliessen(vor);
        else Dazwischen(vor, z.Jahr, z.Zeit);
        _offen = z;
        _offenVor = vor;
        _probe = nach;
        _ruhigSeit = echtzeit;
    }

    /// <summary>Regelmäßig, solange ein Eintrag offen ist. stand = null: Das Jahr hat begonnen, die letzte Messung zählt.</summary>
    public void Takt(Dictionary<string, FeldStand> stand, bool ruhig, double echtzeit)
    {
        if (_offen == null) return;
        if (stand == null) { Schliessen(_probe); return; }
        Vergleich.Auffuellen(stand, _probe);
        if (!ruhig || Vergleich.Unterschiede(_probe, stand).Count > 0) _ruhigSeit = echtzeit;
        _probe = stand;
        if (echtzeit - _ruhigSeit >= Ruhezeit) Schliessen(stand);
    }

    /// <summary>Ausgangsstand nach dem Laden, damit auch die Zeit bis zur ersten Karte erfasst wird.</summary>
    public void Ausgangsstand(Dictionary<string, FeldStand> stand, int jahr)
    {
        if (_letzter != null || _offen != null) return;
        _letzter = stand;
        _letztesJahr = jahr;
    }

    /// <summary>Das Spiel speichert. stand = null: mitten im Kampf, dann gelten die Werte auf dem Feld nicht.</summary>
    public void Gespeichert(Dictionary<string, FeldStand> stand, bool jahrLaeuft, int jahr, double zeit)
    {
        if (stand != null) Vergleich.Auffuellen(stand, _probe ?? _letzter);
        if (_offen != null) Schliessen(jahrLaeuft || stand == null ? _probe : stand);
        if (stand != null) Dazwischen(stand, jahr, zeit);
        Rohdaten.Anhaengen(_datei, new Zeile { Typ = Zeile.Gespeichert, Zeit = zeit, Jahr = jahr });
    }

    private void Schliessen(Dictionary<string, FeldStand> nach)
    {
        var z = _offen;
        z.Felder = Vergleich.Unterschiede(_offenVor, nach);
        _offen = null;
        _offenVor = _probe = null;
        _letzter = nach;
        _letztesJahr = z.Jahr;
        Schreiben(z);
    }

    private void Dazwischen(Dictionary<string, FeldStand> stand, int jahr, double zeit)
    {
        if (_letzter != null)
        {
            var d = Vergleich.Unterschiede(_letzter, stand);
            if (d.Count > 0) Schreiben(new Zeile { Typ = Zeile.Dazwischen, Zeit = zeit, Jahr = jahr, JahrVon = _letztesJahr, Felder = d });
        }
        _letzter = stand;
        _letztesJahr = jahr;
    }

    private void Schreiben(Zeile z)
    {
        Rohdaten.Anhaengen(_datei, z);
        _tabelle(_datei, z);
    }
}
