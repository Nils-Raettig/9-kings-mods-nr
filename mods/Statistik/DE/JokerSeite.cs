using System;
using Core;
using PerkSystem;
using UnityEngine;

namespace NineKingsStatistik;

/// <summary>Dritte Seite der Statistik: der Joker, darunter die Rangliste der Könige samt Joker.</summary>
internal partial class StatLogic
{
    private const float JokerKarteH = 236f, JokerFeldH = 84f, JokerAbstand = 18f;

    /// <summary>
    /// Anzahl der Fähigkeiten, die der Joker nutzen darf. Das Spiel prüft bei ihm keine Freischaltung: erlaubt sind die
    /// Fähigkeiten der neun Könige, die universellen und die des Regenbogens, nur der Verbanner nicht.
    /// </summary>
    private static int JokerFaehigkeiten()
    {
        int n = 0;
        try
        {
            var alle = Game.Perks?.GroupArray;
            if (alle == null) return 0;
            for (int i = 0; i < alle.Length; i++)
            {
                var p = alle[i];
                if (p == null || p.TryCast<Banisher>() != null) continue;
                if (IsUniversal(p) || Kings.IsKing((CardOwnership)(int)p.Owner) || p.Owner == MultipleCardOwnership.JackOfRainbow) n++;
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Fähigkeiten des Jokers: " + e.Message); }
        return n;
    }

    /// <summary>Breit: Felder neben der Karte. Schmal: Felder in zwei Reihen darunter.</summary>
    private static float JokerHoehe(bool schmal) => schmal ? JokerKarteH + 2f * (JokerFeldH + JokerAbstand) : JokerKarteH;

    private void DrawJoker(Rect r, bool schmal)
    {
        var k = _joker;
        // Balken wie auf der Übersicht im Vergleich zum besten König, hier zählt der Joker mit
        int maxRuns = Math.Max(1, k.Runs), maxSeconds = Math.Max(1, k.Seconds), maxBestYears = Math.Max(1, k.BestYears);
        foreach (var z in _rows)
        {
            maxRuns = Math.Max(maxRuns, z.Runs);
            maxSeconds = Math.Max(maxSeconds, z.Seconds);
            maxBestYears = Math.Max(maxBestYears, z.BestYears);
        }

        var karte = new Rect(r.x, r.y, schmal ? r.width : (r.width - 2f * JokerAbstand) / 3f, JokerKarteH);
        DrawCard(karte, k, maxRuns, maxSeconds, 1f, maxBestYears);

        var felder = schmal
            ? new Rect(r.x, karte.yMax + JokerAbstand, r.width, r.yMax - karte.yMax - JokerAbstand)
            : new Rect(karte.xMax + JokerAbstand, r.y, r.xMax - karte.xMax - JokerAbstand, r.height);
        string[] titel = { (Spielsprache.Deutsch ? "GETÖTETE GEGNER *" : "ENEMIES KILLED *"), (Spielsprache.Deutsch ? "AUSGETEILTER SCHADEN *" : "DAMAGE DEALT *"), (Spielsprache.Deutsch ? "VERDIENTES GOLD *" : "GOLD EARNED *"), (Spielsprache.Deutsch ? "MEISTGESPIELTE KARTE *" : "MOST PLAYED CARD *") };
        string[] werte = { ZahlText(k.Gegner), ZahlText(k.Schaden), ZahlText(k.Gold), KarteText(k) };
        float w = (felder.width - JokerAbstand) / 2f, h = (felder.height - JokerAbstand) / 2f;
        for (int i = 0; i < titel.Length; i++)
        {
            var c = new Rect(felder.x + i % 2 * (w + JokerAbstand), felder.y + i / 2 * (h + JokerAbstand), w, h);
            DrawBox(c, 12f, new Color(1f, 1f, 1f, 0.06f));
            DrawRing(c, 12f, new Color(Mint.r, Mint.g, Mint.b, 0.25f), 1.5f);
            float oben = c.y + (h - 76f) / 2f;
            ShadowLabel(new Rect(c.x + 8, oben, w - 16, 46), werte[i], _big, werte[i] == "–" ? TextDim : Color.white);
            ShadowLabel(new Rect(c.x + 8, oben + 48, w - 16, 26), titel[i], _caption, TextDim);
            if (i == 3) TippFuer(c, KartenTipp(k));
        }
    }
}
