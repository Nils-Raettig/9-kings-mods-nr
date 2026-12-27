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

    public readonly double VerzauberungenJeEinheit => Lebend > 0 ? Verzauberungen / Lebend : 0;
    /// <summary>Durchschnittlicher Schaden eines Treffers.</summary>
    public readonly double SchadenJeTreffer => Angriffe > 0 ? AngriffeSchaden / Angriffe : 0;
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
internal static unsafe class Kampfzaehler
{
    // Aufbau von Il2CppSystem.Collections.Generic.List und Arrays (64 Bit)
    private const int ListeInhalt = 0x10, ListeAnzahl = 0x18, FeldAnzahl = 0x18, FeldErstes = 0x20;

    private static bool _bereit;
    private static int _leben, _gruppe, _werte, _schaden, _pause, _stahlmantel, _kritChance, _kritFaktor, _merkmale;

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
        IntPtr daten = Il2CppClassPointerStore<EntityData>.NativeClassPtr;
        _schaden = Abstand(daten, "m_AttackStrength");
        _pause = Abstand(daten, "m_AttackDelay");
        _stahlmantel = Abstand(daten, "m_SteelCoatPower");
        _kritChance = Abstand(daten, "m_CriticalChance");
        _kritFaktor = Abstand(daten, "m_CritMultiplier");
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

    /// <param name="gegnerTreffer">Durchschnittlicher Schaden eines Treffers der anderen Seite, für die Haltbarkeit.</param>
    /// <param name="gegnerTrefferOhneTuerme">Dasselbe nur für die Truppen der anderen Seite.</param>
    /// <param name="gegnerLeben">Durchschnittliches Leben auf der anderen Seite, für kritische Treffer.</param>
    /// <param name="ohne">Diese Einheit nicht mitzählen (die Mauer).</param>
    public static Heeresstand Zaehlen(Il2CppSystem.Collections.Generic.List<Troop> liste, double grenzeSchaden, double gegnerTreffer, double gegnerTrefferOhneTuerme, double gegnerLeben, IntPtr ohne = default)
    {
        var stand = new Heeresstand();
        if (liste == null) return stand;
        Vorbereiten();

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
            stand.Verzauberungen += Stapel(werte);
            long stahlmantel = *(long*)(werte + _stahlmantel);
            stand.Haltbar += Kampfstaerke.Haltbar(leben, stahlmantel, gegnerTreffer);
            stand.HaltbarOhneTuerme += Kampfstaerke.Haltbar(leben, stahlmantel, gegnerTrefferOhneTuerme);
            double schaden = *(double*)(werte + _schaden);
            if (!(schaden > 0)) continue;
            schaden = Math.Min(schaden, grenzeSchaden);
            stand.Schaden = Math.Max(stand.Schaden, schaden);
            stand.SchadenSumme += schaden;
            double angriffe = Kampfstaerke.Angriffe(*(double*)(werte + _pause));
            stand.Angriffe += angriffe;
            stand.AngriffeSchaden += angriffe * Kampfstaerke.MitKritisch(schaden, *(double*)(werte + _kritChance), *(double*)(werte + _kritFaktor), grenzeSchaden, gegnerLeben);
        }
        return stand;
    }

    /// <summary>
    /// Dasselbe vor dem Kampf für ein eigenes Feld, dessen Einheiten alle dieselben Werte haben. Die Grenzen des Spiels
    /// gelten für eine Gruppe als Ganzes.
    /// </summary>
    /// <param name="daten">Werte, mit denen die Einheiten in den Kampf ziehen. Eine Gruppe greift so oft an wie eine einzelne.</param>
    public static Heeresstand Feld(Il2CppSystem.Collections.Generic.List<Entity> liste, double leben, double schaden, double grenzeLeben, double grenzeSchaden,
        EntityData daten, double gegnerTreffer, double gegnerLeben)
    {
        var stand = new Heeresstand { Leben = Math.Min(leben, grenzeLeben), Schaden = Math.Min(schaden, grenzeSchaden) };
        if (liste == null) return stand;
        Vorbereiten();
        double angriffe = 0, kritChance = 0, kritFaktor = 0;
        long stahlmantel = 0;
        double stapel = 0; // gilt wie der Stahlmantel schon für die ganze Gruppe
        if (daten != null)
        {
            stapel = Stapel(daten);
            angriffe = Kampfstaerke.Angriffe(daten.attackDelay);
            kritChance = daten.criticalChance;
            kritFaktor = daten.critMultiplier;
            stahlmantel = daten.steelCoatPower;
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
            stand.Haltbar += Kampfstaerke.Haltbar(lebenGruppe, stahlmantel, gegnerTreffer);
            if (!(schadenGruppe > 0)) continue;
            stand.Angriffe += angriffe;
            stand.AngriffeSchaden += angriffe * Kampfstaerke.MitKritisch(schadenGruppe, kritChance, kritFaktor, grenzeSchaden, gegnerLeben);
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
