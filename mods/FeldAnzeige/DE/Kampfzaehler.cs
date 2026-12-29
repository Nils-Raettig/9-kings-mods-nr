using System;
using Core;
using Core.Entities;
using Il2CppInterop.Runtime;

namespace NineKingsFeldAnzeige;

/// <summary>Stand einer Seite im laufenden Kampf, nur aus den gerade lebenden Einheiten.</summary>
internal struct Heeresstand
{
    /// <summary>Lebende Einheiten. Eine Gruppe (siehe Kampfzaehler) zählt so viele, wie sie vertritt.</summary>
    public long Lebend;
    /// <summary>Verbleibendes Leben, also abzüglich erlittener Treffer.</summary>
    public double Leben, LebenSumme;
    /// <summary>Schaden pro Treffer mit allen Verstärkungen im Kampf, begrenzt auf das, was das Spiel anrechnet.</summary>
    public double Schaden, SchadenSumme;
    /// <summary>Angriffe pro Sekunde aller Einheiten bzw. Gruppen, und dieselben jeweils mal ihrem Schaden.</summary>
    public double Angriffe, AngriffeSchaden;
    /// <summary>Treffer der anderen Seite, die alle Einheiten bzw. Gruppen zusammen aushalten (siehe Kampfstaerke).</summary>
    public double Haltbar;
    /// <summary>Dasselbe, wenn auf der anderen Seite nur die Truppen angreifen.</summary>
    public double HaltbarOhneTuerme;
    /// <summary>Einheiten bzw. Gruppen, also Ziele mit eigenem Leben.</summary>
    public long Ziele;
    /// <summary>Stapel aller Verzauberungen zusammen (siehe Kampfzaehler.Stapel).</summary>
    public double Verzauberungen;
    /// <summary>Teil der Angriffe, der vergiftet oder einfriert (nur vor dem Kampf gezählt).</summary>
    public double AngriffeSchwaechend;
    /// <summary>Wann die Angriffe einsetzen (nur im Kampf gezählt). Leer, solange noch keine Einheit ein Ziel hat.</summary>
    public Kampfverlauf Verlauf;
    /// <summary>Zusätzliche Treffer pro Sekunde und Verstärkung je Sekunde (nur vor dem Kampf gezählt, siehe Flaeche).</summary>
    public double Weitere, Nachschub;
    /// <summary>Einmaliger Schaden der Bomber (siehe Flaeche.Explosion, nur vor dem Kampf gezählt) und Treffer, die sie aushielten.</summary>
    public double Einmal, EinmalWeitere, BomberHaltbar, BomberHaltbarOhneTuerme;
    /// <summary>Was gegnerische Bomber zu AngriffeSchaden und Angriffe beitrügen, wenn sie laufend angriffen. Nur für den durchschnittlichen Schaden.</summary>
    public double BomberAngriffe, BomberSchaden;
    /// <summary>Eigene Verteidiger: Treffer, die sie zusammen aushalten, und ihr Leben (siehe Kampfverlauf.Schild).</summary>
    public double Schild, Rueckwurf;
    /// <summary>Alle Einheiten nach ihrer Art und die, die gerade kein Ziel haben (nur im Kampf gezählt).</summary>
    public System.Collections.Generic.Dictionary<IntPtr, Trupp> Trupps, OhneZiel;

    public readonly double VerzauberungenJeEinheit => Lebend > 0 ? Verzauberungen / Lebend : 0;
    /// <summary>Durchschnittlicher Schaden eines Treffers.</summary>
    public readonly double SchadenJeTreffer => Angriffe + BomberAngriffe > 0 ? (AngriffeSchaden + BomberSchaden) / (Angriffe + BomberAngriffe) : 0;
    /// <summary>Durchschnittliches Leben eines Ziels.</summary>
    public readonly double LebenJeZiel => Ziele > 0 ? LebenSumme / Ziele : 0;
}

/// <summary>
/// Zählt eine Truppenliste des Spiels in einem Zug. Es können viele tausend Einheiten sein, deshalb werden die Felder
/// direkt aus dem Speicher des Spiels gelesen, ohne für jede Einheit ein Objekt anzulegen oder eine Methode aufzurufen.
/// Es wird nur gelesen. Alles läuft innerhalb eines Bilds, die Liste kann sich dabei nicht ändern.
/// Das Spiel fasst auf großen Feldern mehrere Einheiten zu einer Gruppe zusammen (clusterSize = Einheiten außer der
/// ersten). Leben und Schaden der Gruppe stehen schon zusammengerechnet in ihren Werten.
/// </summary>
internal static unsafe partial class Kampfzaehler
{
    // Aufbau von Il2CppSystem.Collections.Generic.List und Arrays (64 Bit)
    private const int ListeInhalt = 0x10, ListeAnzahl = 0x18, FeldAnzahl = 0x18, FeldErstes = 0x20;

    private static bool _bereit;
    private static int _leben, _gruppe, _werte, _schaden, _pause, _stahlmantel, _kritChance, _kritFaktor, _merkmale, _weitereZiele, _schadenFaktor;
    private static int _ort, _ziel, _vorlage, _tempo, _adrenalin, _kuerzestePause;
    private static readonly System.Collections.Generic.Dictionary<(IntPtr, bool), double> _reichweiten = new(); // Vorlage der Einheit, Gegner -> Reichweite
    private static readonly System.Collections.Generic.Dictionary<(IntPtr, bool), double> _radien = new(); // ebenso -> Umkreis eines Flächenangriffs
    private static IntPtr _balliste, _warper, _bomber, _verteidiger; // Klasse des Spiels

    /// <summary>Verzauberungen, die das Spiel in Stapeln zählt. Vampirismus und Verstärken sind dort Prozentwerte und fehlen deshalb.</summary>
    private static readonly string[] StapelFelder =
    {
        "m_SmitePower", "m_VenomPower", "m_FreezePower", "m_ThunderPower", "m_SteelCoatPower", "m_ExplosionPower", "m_CombustionPower",
        "m_MidasTouchPower", "m_AdrenalinePower",
    };
    private static readonly int[] _stapel = new int[StapelFelder.Length];

    private static void Vorbereiten()
    {
        if (_bereit) return;
        IntPtr einheit = Il2CppClassPointerStore<Entity>.NativeClassPtr;
        _leben = Abstand(einheit, "CurrentHP");
        _gruppe = Abstand(einheit, "clusterSize");
        _werte = Abstand(einheit, "PlayData");
        _weitereZiele = Abstand(Il2CppClassPointerStore<Troop>.NativeClassPtr, "_additionalRangedEnemies");
        IntPtr daten = Il2CppClassPointerStore<EntityData>.NativeClassPtr;
        _schaden = Abstand(daten, "m_AttackStrength");
        _pause = Abstand(daten, "m_AttackDelay");
        _stahlmantel = Abstand(daten, "m_SteelCoatPower");
        _kritChance = Abstand(daten, "m_CriticalChance");
        _kritFaktor = Abstand(daten, "m_CritMultiplier");
        _schadenFaktor = Abstand(daten, "m_ReceivedDamageMultiplier");
        _ort = Abstand(einheit, "Position");
        _ziel = Abstand(einheit, "m_AttackEntity");
        _vorlage = Abstand(einheit, "_config");
        _tempo = Abstand(daten, "m_WalkSpeed");
        _adrenalin = Abstand(daten, "m_AdrenalinePower");
        _kuerzestePause = Abstand(daten, "m_AttackDelayCap");
        _balliste = Il2CppClassPointerStore<Balista>.NativeClassPtr;
        _warper = Il2CppClassPointerStore<Warper>.NativeClassPtr;
        _bomber = Il2CppClassPointerStore<Exploder>.NativeClassPtr;
        _verteidiger = Il2CppClassPointerStore<Defender>.NativeClassPtr;
        for (int i = 0; i < StapelFelder.Length; i++) _stapel[i] = Abstand(daten, StapelFelder[i]);
        // Bei Strukturen zählt IL2CPP den Objektkopf (16 Byte) mit.
        _merkmale = Abstand(einheit, "_data") + Abstand(Il2CppClassPointerStore<EntityJobData>.NativeClassPtr, "flags") - 0x10;
        _bereit = true;
    }

    private static int Abstand(IntPtr klasse, string feld)
    {
        IntPtr f = klasse == IntPtr.Zero ? IntPtr.Zero : IL2CPP.il2cpp_class_get_field_from_name(klasse, feld);
        int abstand = f == IntPtr.Zero ? 0 : (int)IL2CPP.il2cpp_field_get_offset(f);
        return abstand >= 0x10 ? abstand : throw new MissingFieldException(feld);
    }

    /// <summary>Wo die lebenden Einheiten einer Liste gerade stehen.</summary>
    public static Dichte Orte(Il2CppSystem.Collections.Generic.List<Troop> liste, IntPtr ohne = default)
    {
        var orte = new Dichte();
        if (liste == null) return orte;
        Vorbereiten();
        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || (IntPtr)e == ohne || Entfernt(e) || !(*(double*)(e + _leben) > 0)) continue;
            orte.Dazu(*(float*)(e + _ort), *(float*)(e + _ort + 4));
        }
        return orte;
    }

    /// <param name="gegnerTreffer">Durchschnittlicher Schaden eines Treffers der anderen Seite, für die Haltbarkeit.</param>
    /// <param name="gegnerTrefferOhneTuerme">Dasselbe nur für die Truppen der anderen Seite.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben auf der anderen Seite, für kritische Treffer.</param>
    /// <param name="gegnerZiele">Ziele auf der anderen Seite, 0 = noch nicht bekannt.</param>
    /// <param name="kritisch">Faktor aus Erlasse.Kritisch.</param>
    /// <param name="balliste">Faktor aus Erlasse.Balliste, bei Gegnern 1.</param>
    /// <param name="istGegner">true = die Liste ist die gegnerische Armee.</param>
    /// <param name="gegnerOrte">Wo die andere Seite steht, null = ohne Flächenangriffe und Verstärkung rechnen.</param>
    /// <param name="ohne">Diese Einheit nicht mitzählen (die Mauer).</param>
    public static Heeresstand Zaehlen(Il2CppSystem.Collections.Generic.List<Troop> liste, double grenzeSchaden, double gegnerTreffer, double gegnerTrefferOhneTuerme, double gegnerLeben, long gegnerZiele, double kritisch, double balliste, bool istGegner, Dichte gegnerOrte, IntPtr ohne = default)
    {
        var stand = new Heeresstand { Verlauf = new Kampfverlauf() };
        if (liste == null) return stand;
        Vorbereiten();
        _reichweiten.Clear(); // Erlasse können sie zwischen zwei Kämpfen ändern
        _radien.Clear();
        if (gegnerOrte != null)
        {
            stand.Trupps = new();
            stand.OhneZiel = new();
        }
        bool mitWeg = Plugin.Settings.CountReach.Value;
        double ohneZiel = 0, ohneZielAdrenalin = 0, ohneZielHoechstens = 0;

        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || (IntPtr)e == ohne || Entfernt(e)) continue;
            double leben = *(double*)(e + _leben);
            if (!(leben > 0)) continue;
            stand.Lebend += Groesse(e);
            stand.Ziele++;
            stand.Leben = Math.Max(stand.Leben, leben);
            stand.LebenSumme += leben;
            byte* werte = *(byte**)(e + _werte);
            if (werte == null) continue;
            if (gegnerOrte != null) Einordnen(stand.Trupps, e, werte, istGegner);
            stand.Verzauberungen += Stapel(werte);
            long stahlmantel = *(long*)(werte + _stahlmantel);
            leben = Kampfstaerke.Wirksam(leben, *(float*)(werte + _schadenFaktor));
            double haltbar = Kampfstaerke.Haltbar(leben, stahlmantel, gegnerTreffer), haltbarOhneTuerme = Kampfstaerke.Haltbar(leben, stahlmantel, gegnerTrefferOhneTuerme);
            bool bomber = gegnerOrte != null && *(IntPtr*)e == _bomber;
            if (bomber)
            {
                stand.BomberHaltbar += haltbar;
                stand.BomberHaltbarOhneTuerme += haltbarOhneTuerme;
            }
            else
            {
                stand.Haltbar += haltbar;
                stand.HaltbarOhneTuerme += haltbarOhneTuerme;
            }
            if (gegnerOrte != null && !istGegner && *(IntPtr*)e == _verteidiger)
            {
                stand.Schild += haltbar;
                stand.Rueckwurf += *(double*)(e + _leben);
                continue; // greift nicht selbst an
            }
            double schaden = *(double*)(werte + _schaden);
            if (!(schaden > 0)) continue;
            schaden = Math.Min(schaden, grenzeSchaden);
            stand.Schaden = Math.Max(stand.Schaden, schaden);
            stand.SchadenSumme += schaden;
            double pause = *(double*)(werte + _pause), angriffe = Kampfstaerke.Angriffe(pause) * Kampfstaerke.Ziele(*(int*)(e + _weitereZiele), gegnerZiele);
            double nachschub = 0;
            if (gegnerOrte != null && *(IntPtr*)e == _warper)
            {
                nachschub = Flaeche.Nachschub(leben, schaden, Kampfstaerke.Angriffe(pause), gegnerTreffer, gegnerLeben, istGegner);
                angriffe = 0;
            }
            if (balliste != 1 && *(IntPtr*)e == _balliste) schaden = Math.Min(schaden * balliste, grenzeSchaden);
            double jeTreffer = Kampfstaerke.MitKritisch(schaden, *(double*)(werte + _kritChance), *(double*)(werte + _kritFaktor) * kritisch, grenzeSchaden, gegnerLeben), einmal = 0, daneben = 0;
            if (bomber)
            {
                (einmal, daneben) = Flaeche.Explosion(jeTreffer, gegnerOrte.Weitere(Radius(e, istGegner)), gegnerZiele, gegnerLeben, istGegner);
                if (istGegner)
                {
                    stand.BomberAngriffe += angriffe;
                    stand.BomberSchaden += angriffe * jeTreffer;
                }
                angriffe = Flaeche.AngriffeBomber;
            }
            stand.Angriffe += angriffe;
            if (mitWeg)
            {
                double mitAdrenalin = angriffe * *(long*)(werte + _adrenalin), hoechstens = angriffe * Reserve(pause, *(double*)(werte + _kuerzestePause));
                double weg = Laufzeit(e, werte, istGegner), weitere = gegnerOrte == null || bomber ? 0 : angriffe * gegnerOrte.Weitere(Radius(e, istGegner));
                if (weg >= 0) stand.Verlauf.Dazu(angriffe, weg, mitAdrenalin, hoechstens, weitere, nachschub, einmal, daneben, nachschub * *(long*)(werte + _adrenalin));
                else if (gegnerOrte != null)
                {
                    var trupp = Einordnen(stand.OhneZiel, e, werte, istGegner);
                    trupp.Angriffe += angriffe;
                    trupp.MitAdrenalin += mitAdrenalin;
                    trupp.Hoechstens += hoechstens;
                    trupp.Weitere += weitere;
                    trupp.Nachschub += nachschub;
                    trupp.NachschubAdrenalin += nachschub * *(long*)(werte + _adrenalin);
                    trupp.Einmal += einmal;
                    trupp.EinmalWeitere += daneben;
                }
                else
                {
                    ohneZiel += angriffe;
                    ohneZielAdrenalin += mitAdrenalin;
                    ohneZielHoechstens += hoechstens;
                }
            }
            stand.AngriffeSchaden += angriffe * jeTreffer;
        }
        stand.Haltbar = Flaeche.OhneBomber(stand.Haltbar, stand.BomberHaltbar);
        stand.HaltbarOhneTuerme = Flaeche.OhneBomber(stand.HaltbarOhneTuerme, stand.BomberHaltbarOhneTuerme);
        stand.Verlauf.Schild = stand.Schild;
        stand.Verlauf.Rueckwurf = stand.Rueckwurf;
        // Wer gerade ein neues Ziel sucht, braucht vermutlich so lange wie die anderen.
        if (!stand.Verlauf.Leer) stand.Verlauf.Dazu(ohneZiel, stand.Verlauf.Beginn, ohneZielAdrenalin, ohneZielHoechstens);
        return stand;
    }

    /// <summary>Sekunden, bis die Einheit ihr Ziel angreifen kann. -1 = sie hat gerade keines.</summary>
    private static double Laufzeit(byte* e, byte* werte, bool istGegner)
    {
        byte* ziel = *(byte**)(e + _ziel);
        if (ziel == null || Entfernt(ziel)) return -1;
        float dx = *(float*)(e + _ort) - *(float*)(ziel + _ort), dy = *(float*)(e + _ort + 4) - *(float*)(ziel + _ort + 4);
        double abstand = Math.Sqrt(dx * dx + dy * dy), reichweite = Reichweite(e, istGegner);
        if (abstand <= reichweite) return 0;
        byte* zielWerte = *(byte**)(ziel + _werte);
        return Kampfverlauf.Kontakt(abstand, reichweite, *(double*)(werte + _tempo), Reichweite(ziel, !istGegner), zielWerte == null ? 0 : *(double*)(zielWerte + _tempo));
    }

    private static Trupp Einordnen(System.Collections.Generic.Dictionary<IntPtr, Trupp> trupps, byte* e, byte* werte, bool istGegner)
    {
        IntPtr art = *(IntPtr*)(e + _vorlage);
        if (!trupps.TryGetValue(art, out var trupp)) trupps[art] = trupp = new Trupp { Reichweite = Reichweite(e, istGegner), Tempo = *(double*)(werte + _tempo) };
        trupp.Ziele++;
        trupp.SummeX += *(float*)(e + _ort);
        trupp.SummeY += *(float*)(e + _ort + 4);
        return trupp;
    }

    private static double Radius(byte* e, bool istGegner)
    {
        var art = (*(IntPtr*)(e + _vorlage), istGegner);
        if (!_radien.TryGetValue(art, out double r)) _radien[art] = r = Flaeche.Radius(new Entity((IntPtr)e));
        return r;
    }

    /// <summary>Hängt nur von der Art der Einheit und den Erlassen ab. Deshalb genügt eine Abfrage beim Spiel je Art.</summary>
    private static double Reichweite(byte* e, bool istGegner)
    {
        var art = (*(IntPtr*)(e + _vorlage), istGegner);
        if (!_reichweiten.TryGetValue(art, out double r)) _reichweiten[art] = r = new Entity((IntPtr)e).GetStopWalkDistance();
        return r;
    }

    /// <summary>So viel Mal schneller darf die Einheit im Kampf höchstens noch angreifen.</summary>
    public static double TempoReserve(EntityData daten)
    {
        Vorbereiten();
        byte* werte = (byte*)daten.Pointer;
        return Reserve(*(double*)(werte + _pause), *(double*)(werte + _kuerzestePause));
    }

    private static double Reserve(double pause, double kuerzeste) => kuerzeste > 0 && pause > kuerzeste ? pause / kuerzeste : kuerzeste > 0 ? 1 : 1000;

    /// <summary>
    /// Dasselbe vor dem Kampf für ein eigenes Feld, dessen Einheiten alle dieselben Werte haben. Die Grenzen des Spiels
    /// gelten für eine Gruppe als Ganzes.
    /// </summary>
    /// <param name="daten">Werte, mit denen die Einheiten in den Kampf ziehen. Eine Gruppe greift so oft an wie eine einzelne.</param>
    public static Heeresstand Feld(Il2CppSystem.Collections.Generic.List<Entity> liste, double leben, double schaden, double grenzeLeben, double grenzeSchaden,
        EntityData daten, double gegnerTreffer, double gegnerLeben, Troop truppe, long gegnerZiele, Dichte gegnerOrte)
    {
        var stand = new Heeresstand { Leben = Math.Min(leben, grenzeLeben), Schaden = Math.Min(schaden, grenzeSchaden) };
        if (liste == null) return stand;
        Vorbereiten();
        double angriffe = 0, kritChance = 0, kritFaktor = 0;
        long stahlmantel = 0;
        double ziele = 1, schadenFaktor = 1, balliste = truppe?.TryCast<Balista>() != null ? Erlasse.Balliste : 1;
        bool schwaecht = false, warper = gegnerOrte != null && truppe?.TryCast<Warper>() != null;
        bool bomber = gegnerOrte != null && truppe?.TryCast<Exploder>() != null, verteidiger = gegnerOrte != null && truppe?.TryCast<Defender>() != null;
        double weitere = gegnerOrte?.Weitere(Flaeche.Radius(truppe)) ?? 0;
        int zieleFuer = 0;
        double stapel = 0; // gilt wie der Stahlmantel schon für die ganze Gruppe
        if (daten != null)
        {
            stapel = Stapel(daten);
            angriffe = Kampfstaerke.Angriffe(daten.attackDelay);
            kritChance = daten.criticalChance;
            kritFaktor = daten.critMultiplier * Erlasse.Kritisch();
            stahlmantel = daten.steelCoatPower;
            schadenFaktor = daten.receivedDamageMultiplier;
            schwaecht = daten.venomPower > 0 || daten.freezePower > 0;
        }

        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || Entfernt(e)) continue;
            int groesse = Groesse(e);
            stand.Lebend += groesse;
            double lebenGruppe = Math.Min(leben * groesse, grenzeLeben), schadenGruppe = Math.Min(schaden * groesse, grenzeSchaden);
            stand.Ziele++;
            stand.Verzauberungen += stapel;
            stand.LebenSumme += lebenGruppe;
            stand.SchadenSumme += schadenGruppe;
            double haltbar = Kampfstaerke.Haltbar(Kampfstaerke.Wirksam(lebenGruppe, schadenFaktor), stahlmantel, gegnerTreffer);
            if (bomber) stand.BomberHaltbar += haltbar;
            else stand.Haltbar += haltbar;
            if (verteidiger)
            {
                stand.Schild += haltbar;
                stand.Rueckwurf += lebenGruppe;
                continue; // greift nicht selbst an
            }
            if (!(schadenGruppe > 0)) continue;
            if (warper)
            {
                stand.Nachschub += Flaeche.Nachschub(Kampfstaerke.Wirksam(lebenGruppe, schadenFaktor), schadenGruppe, angriffe, gegnerTreffer, gegnerLeben, false);
                continue;
            }
            if (groesse != zieleFuer)
            {
                // Hängt nur von der Gruppengröße ab, und die ist auf einem Feld fast immer gleich.
                zieleFuer = groesse;
                ziele = Kampfstaerke.Ziele(Erlasse.WeitereZiele(truppe, groesse), gegnerZiele);
            }
            if (bomber)
            {
                double explosion = Kampfstaerke.MitKritisch(schadenGruppe, kritChance, kritFaktor, grenzeSchaden, gegnerLeben);
                var (einmal, daneben) = Flaeche.Explosion(explosion, weitere, gegnerZiele, gegnerLeben, false);
                stand.Einmal += einmal;
                stand.EinmalWeitere += daneben;
                stand.Angriffe += Flaeche.AngriffeBomber;
                stand.AngriffeSchaden += Flaeche.AngriffeBomber * explosion;
                continue;
            }
            stand.Angriffe += angriffe * ziele;
            stand.Weitere += angriffe * ziele * weitere;
            if (schwaecht) stand.AngriffeSchwaechend += angriffe * ziele;
            stand.AngriffeSchaden += angriffe * ziele * Kampfstaerke.MitKritisch(Math.Min(schadenGruppe * balliste, grenzeSchaden), kritChance, kritFaktor, grenzeSchaden, gegnerLeben);
        }
        return stand;
    }

    /// <summary>Stapel aller Verzauberungen einer Einheit oder Gruppe zusammen.</summary>
    public static double Stapel(EntityData daten)
    {
        if (daten == null) return 0;
        Vorbereiten();
        return Stapel((byte*)daten.Pointer);
    }

    private static double Stapel(byte* werte)
    {
        double summe = 0;
        foreach (int feld in _stapel) summe += Math.Max(0, *(long*)(werte + feld));
        return summe;
    }

    private static byte** Einheiten(IntPtr liste, out long anzahl)
    {
        byte* kopf = (byte*)liste;
        byte* inhalt = *(byte**)(kopf + ListeInhalt);
        anzahl = inhalt == null ? 0 : Math.Min(*(int*)(kopf + ListeAnzahl), *(long*)(inhalt + FeldAnzahl));
        return (byte**)(inhalt + FeldErstes);
    }

    private static bool Entfernt(byte* einheit) => (*(uint*)(einheit + _merkmale) & (uint)TroopJobFlags.Disposed) != 0;

    private static int Groesse(byte* einheit) => 1 + Math.Max(0, *(int*)(einheit + _gruppe));
}
