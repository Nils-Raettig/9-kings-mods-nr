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
    private static int _leben, _gruppe, _werte, _schaden, _merkmale;

    private static void Vorbereiten()
    {
        if (_bereit) return;
        IntPtr einheit = Il2CppClassPointerStore<Entity>.NativeClassPtr;
        _leben = Abstand(einheit, "CurrentHP");
        _gruppe = Abstand(einheit, "clusterSize");
        _werte = Abstand(einheit, "PlayData");
        _schaden = Abstand(Il2CppClassPointerStore<EntityData>.NativeClassPtr, "m_AttackStrength");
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

    public static Heeresstand Zaehlen(Il2CppSystem.Collections.Generic.List<Troop> liste, double grenzeSchaden)
    {
        var stand = new Heeresstand();
        if (liste == null) return stand;
        Vorbereiten();

        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || Entfernt(e)) continue;
            double leben = *(double*)(e + _leben);
            if (!(leben > 0)) continue;
            stand.Lebend += Groesse(e);
            stand.Leben = Math.Max(stand.Leben, leben);
            stand.LebenSumme += leben;
            byte* werte = *(byte**)(e + _werte);
            if (werte == null) continue;
            double schaden = *(double*)(werte + _schaden);
            if (!(schaden > 0)) continue;
            schaden = Math.Min(schaden, grenzeSchaden);
            stand.Schaden = Math.Max(stand.Schaden, schaden);
            stand.SchadenSumme += schaden;
        }
        return stand;
    }

    /// <summary>
    /// Dasselbe vor dem Kampf für ein eigenes Feld, dessen Einheiten alle dieselben Werte haben. Die Grenzen des Spiels
    /// gelten für eine Gruppe als Ganzes.
    /// </summary>
    public static Heeresstand Feld(Il2CppSystem.Collections.Generic.List<Entity> liste, double leben, double schaden, double grenzeLeben, double grenzeSchaden)
    {
        var stand = new Heeresstand { Leben = Math.Min(leben, grenzeLeben), Schaden = Math.Min(schaden, grenzeSchaden) };
        if (liste == null) return stand;
        Vorbereiten();

        byte** einheiten = Einheiten(liste.Pointer, out long anzahl);
        for (long i = 0; i < anzahl; i++)
        {
            byte* e = einheiten[i];
            if (e == null || Entfernt(e)) continue;
            int groesse = Groesse(e);
            stand.Lebend += groesse;
            stand.LebenSumme += Math.Min(leben * groesse, grenzeLeben);
            stand.SchadenSumme += Math.Min(schaden * groesse, grenzeSchaden);
        }
        return stand;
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
