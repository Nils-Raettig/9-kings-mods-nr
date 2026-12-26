using System;
using System.Collections.Generic;
using System.Globalization;
using Core;
using UnityEngine;

namespace NineKingsStatistik;

/// <summary>Zweite Seite der Statistik: Rangliste der Könige. Dieselbe Liste samt Joker steht auf der dritten Seite.</summary>
internal partial class StatLogic
{
    private enum Seite { Uebersicht, Rangliste, Joker }

    private static readonly string[] SeitenNamenDe = { "Übersicht", "Rangliste", "Joker" };
    private static readonly string[] SeitenNamenEn = { "Overview", "Ranking", "Joker" };
    private static string[] SeitenNamen => Spielsprache.Deutsch ? SeitenNamenDe : SeitenNamenEn;

    private Seite _seite;
    private readonly List<(KingRow k, int rang)> _rangliste = new(), _ranglisteMitJoker = new();
    private readonly Rect[] _rTabs = new Rect[SeitenNamenDe.Length];

    // Spalten der breiten Ansicht: Überschrift und Breitenanteil
    private static readonly (string titel, float anteil)[] SpaltenDe =
    {
        ("KÖNIG", 310f), ("1. HÖCHSTER SIEG", 175f), ("2. HÖCHSTES JAHR *", 195f), ("3. SPIELZEIT", 135f), ("4. STUFE", 90f),
        ("FÄHIGKEITEN", 120f), ("GEGNER *", 125f), ("SCHADEN *", 140f), ("GOLD *", 110f), ("MEISTGESPIELTE KARTE *", 215f),
    };
    private static readonly (string titel, float anteil)[] SpaltenEn =
    {
        ("KING", 310f), ("1. HIGHEST WIN", 175f), ("2. HIGHEST YEAR *", 195f), ("3. PLAY TIME", 135f), ("4. LEVEL", 90f),
        ("PERKS", 120f), ("ENEMIES *", 125f), ("DAMAGE *", 140f), ("GOLD *", 110f), ("MOST PLAYED CARD *", 215f),
    };
    private static (string titel, float anteil)[] Spalten => Spielsprache.Deutsch ? SpaltenDe : SpaltenEn;

    private static readonly Color Silber = new Color(0.80f, 0.84f, 0.88f);
    private static readonly Color Bronze = new Color(0.85f, 0.55f, 0.30f);

    private void SeiteWechseln(Seite seite)
    {
        if (_seite == seite) return;
        _seite = seite;
        _scroll = 0f;
        _rectsValid = false; // erst nach dem nächsten Zeichnen wieder Klicks annehmen
    }

    // ------------------------------------------------------------------ Daten

    /// <summary>1. höchster gewonnener Schwierigkeitsgrad, 2. höchstes Jahr (erst dessen Schwierigkeitsgrad, dann die Jahreszahl), 3. Spielzeit, 4. Stufe (jeweils höher = besser).</summary>
    private static int RangVergleich(KingRow a, KingRow b)
    {
        int c = a.FehltInDemo.CompareTo(b.FehltInDemo);
        if (c == 0) c = b.BestDifficultyIndex.CompareTo(a.BestDifficultyIndex);
        if (c == 0) c = b.RangJahreGradIndex.CompareTo(a.RangJahreGradIndex);
        if (c == 0) c = b.RangJahre.CompareTo(a.RangJahre);
        if (c == 0) c = b.Seconds.CompareTo(a.Seconds);
        if (c == 0) c = b.Level.CompareTo(a.Level);
        return c;
    }

    private void RanglisteBerechnen()
    {
        foreach (var k in _rows) SpielwerteLesen(k);
        Einordnen(_rows, _rangliste);
        var alle = new List<KingRow>(_rows);
        if (_joker != null) { SpielwerteLesen(_joker); alle.Add(_joker); }
        Einordnen(alle, _ranglisteMitJoker);
        foreach (var (k, rang) in _ranglisteMitJoker)
            Plugin.Logger.LogInfo("Rangliste mit Joker " + rang + ": " + k.Owner + ", Jahr " + k.RangJahre + " (" + k.RangJahreGrad + "), Gegner " + k.Gegner +
                                  ", Schaden " + k.Schaden.ToString("G4", CultureInfo.InvariantCulture) + ", Gold " + k.Gold +
                                  (k.Karten.Count > 0 ? ", Karte " + k.Karten[0].name + " x" + k.Karten[0].anzahl : ""));
    }

    private static void Einordnen(List<KingRow> zeilen, List<(KingRow k, int rang)> ziel)
    {
        var sortiert = new List<KingRow>(zeilen);
        // List.Sort ist nicht stabil: Bei völligem Gleichstand entscheidet die übliche Reihenfolge der Könige
        sortiert.Sort((a, b) =>
        {
            int c = RangVergleich(a, b);
            return c != 0 ? c : zeilen.IndexOf(a).CompareTo(zeilen.IndexOf(b));
        });
        ziel.Clear();
        for (int i = 0; i < sortiert.Count; i++)
            ziel.Add((sortiert[i], i > 0 && RangVergleich(sortiert[i - 1], sortiert[i]) == 0 ? ziel[i - 1].rang : i + 1));
    }

    /// <summary>Gegner, Schaden, Gold und Karten, die die Mod selbst zählt.</summary>
    private static void SpielwerteLesen(KingRow k)
    {
        var s = KoenigswerteSammler.Werte?.Summe(k.Owner.ToString());
        k.Gegner = s?.Gegner ?? 0;
        k.Gold = s?.Gold ?? 0;
        k.Schaden = s?.Schaden ?? 0;
        k.Karten.Clear();
        if (s != null)
            foreach (var e in KoenigswerteSammler.Werte.KartenNachHaeufigkeit(k.Owner.ToString()))
            {
                if (k.Karten.Count == 5) break;
                k.Karten.Add((KartenName(e.Key), e.Value));
            }
    }

    /// <summary>
    /// Name der Karte in der Sprache des Spiels, sonst der englische, sonst der interne Name.
    /// CardSo.GetTranslatedName() übersetzt fest ins Englische, deshalb direkt über den Begriff der Karte ("Building_Farm" -> "Bauernhof").
    /// </summary>
    private static string KartenName(string intern)
    {
        try
        {
            var karte = Game.Entities?.GetCard(intern);
            if (karte != null)
            {
                string n = Uebersetzung(karte.ItemNameString) ?? StripTags(karte.GetTranslatedName());
                if (!string.IsNullOrWhiteSpace(n)) return n.Trim();
            }
        }
        catch { }
        return intern;
    }

    private static string Uebersetzung(string begriff)
    {
        if (string.IsNullOrEmpty(begriff)) return null;
        string t = StripTags(I2.Loc.LocalizationManager.GetTranslation(begriff, true, 0, true, false, null, I2.Loc.LocalizationManager.mCurrentLanguage, true));
        return string.IsNullOrWhiteSpace(t) || t == begriff ? null : t;
    }

    // ------------------------------------------------------------------ Texte

    private static string SiegText(KingRow k) => k.BestDifficultyIndex >= 0 ? k.BestDifficultyName + " (" + (k.BestDifficultyIndex + 1) + ")" : "–";
    private static string StufeText(KingRow k) => k.Unlocked && !k.IstJoker ? k.Level.ToString() : "–";
    private static string JahrText(KingRow k) => JahreMitGrad(k.RangJahre, k.RangJahreGrad);
    private static string JahreMitGrad(int jahre, string grad) => jahre <= 0 ? "–" :
        jahre.ToString("N0", Zahlen) + " (" + (grad.Length > 0 ? grad : "?") + ")";
    private static string FaehigkeitenText(KingRow k) => k.IstJoker ? (Spielsprache.Deutsch ? "alle (" : "all (") + k.PerksTotal + ")" : k.PerksTotal > 0 ? k.PerksUnlocked + " / " + k.PerksTotal : k.PerksUnlocked.ToString();
    private static string ZahlText(double v) => v > 0 ? GrosseZahl(v) : "–";
    private static string KarteText(KingRow k) => k.Karten.Count > 0 ? k.Karten[0].name + " (" + k.Karten[0].anzahl.ToString("N0", Zahlen) + "×)" : "–";

    private static readonly string[] EinheitenDe = { "Mio.", "Mrd.", "Bio.", "Brd." };
    private static readonly string[] EinheitenEn = { "M", "B", "T", "Q" };
    private static string[] Einheiten => Spielsprache.Deutsch ? EinheitenDe : EinheitenEn;

    /// <summary>Bis 999.999 ausgeschrieben, darüber gekürzt (19,3 Mio.).</summary>
    private static string GrosseZahl(double v)
    {
        if (v < 999999.5) return Math.Round(v).ToString("N0", Zahlen);
        v /= 1e6;
        int i = 0;
        while (v >= 999.95 && i < Einheiten.Length - 1) { v /= 1000; i++; }
        if (v >= 999999.5) return (v * Math.Pow(1000, i + 2)).ToString("0.0E+0", Zahlen);
        return v.ToString("N1", Zahlen) + " " + Einheiten[i];
    }

    private static string JahrTipp(KingRow k)
    {
        if (k.RangJahre > 0 && k.RangJahreGrad.Length == 0)
            return (Spielsprache.Deutsch ? "<b>Höchstes Jahr</b>\nDer Schwierigkeitsgrad dieses Durchgangs ist nicht bekannt." : "<b>Highest year</b>\nThe difficulty of this run is not known.");
        return Spielsprache.Deutsch
            ? "<b>Höchstes Jahr</b>\nDas höchste Jahr auf dem höchsten gewonnenen Schwierigkeitsgrad. Fehlt es dort, gilt der nächstniedrigere. Jahre auf einem höheren Grad stehen immer vor Jahren auf einem niedrigeren.\nEs zählen nur beendete Durchgänge."
            : "<b>Highest year</b>\nThe highest year on the highest difficulty won. If there is none, the next lower difficulty is used. Years on a higher difficulty always rank above years on a lower one.\nOnly finished runs count.";
    }

    private static string StufenTipp(KingRow k) => !k.IstJoker ? null :
        (Spielsprache.Deutsch ? "<b>Stufe</b>\nDer Joker hat im Spiel keine Stufe. In der Rangliste zählt er deshalb als Stufe 0." : "<b>Level</b>\nThe Joker has no level in the game. The ranking therefore counts him as level 0.");

    private static string FaehigkeitenTipp(KingRow k) => !k.IstJoker ? null :
        (Spielsprache.Deutsch ? "<b>Fähigkeiten</b>\nDer Joker schaltet nichts frei. Er kann von Anfang an die Fähigkeiten aller Könige nutzen, dazu die universellen und die Regenbogen-Fähigkeiten." : "<b>Perks</b>\nThe Joker unlocks nothing. He can use the perks of all kings from the start, plus the universal and rainbow perks.");

    private static string KartenTipp(KingRow k)
    {
        if (k.Karten.Count == 0) return null;
        string t = (Spielsprache.Deutsch ? "<b>Meistgespielte Karten</b>" : "<b>Most played cards</b>");
        for (int i = 0; i < k.Karten.Count; i++)
            t += "\n" + (i + 1) + ". " + k.Karten[i].name + ": " + k.Karten[i].anzahl.ToString("N0", Zahlen) + "×";
        return t;
    }

    // ------------------------------------------------------------------ Zeichnen

    /// <summary>Umschalter zwischen den Seiten, mittig unter dem Titel.</summary>
    private void DrawTabs(Rect r)
    {
        float w = (r.width - 8f * (_rTabs.Length - 1)) / _rTabs.Length;
        for (int i = 0; i < _rTabs.Length; i++)
        {
            bool aktiv = i == (int)_seite;
            _rTabs[i] = new Rect(r.x + i * (w + 8f), r.y, w, r.height);
            DrawTab(_rTabs[i], SeitenNamen[i], aktiv);
            if (!aktiv && _rTabs[i].Contains(Event.current.mousePosition))
                _tip = (Spielsprache.Deutsch ? "<b>Seite wechseln</b>\nKlick oder Taste " : "<b>Switch page</b>\nClick or key ") + S.PageKey.Value;
        }
    }

    private void DrawTab(Rect r, string text, bool aktiv)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        DrawBox(r, 14f, aktiv ? new Color(Mint.r, Mint.g, Mint.b, 0.30f) : new Color(1f, 1f, 1f, hover ? 0.14f : 0.06f));
        DrawRing(r, 14f, new Color(Mint.r, Mint.g, Mint.b, aktiv ? 0.9f : 0.35f), 1.5f);
        ShadowLabel(r, text, _fontBtn, aktiv || hover ? Color.white : TextDim);
    }

    private const float RangKopfH = 40f, RangAbstand = 10f;

    private static float RangZeilenHoehe(bool schmal, float platz, int anzahl, float mindestens) =>
        schmal ? 178f : Mathf.Clamp((platz - RangKopfH - (anzahl - 1) * RangAbstand) / anzahl, mindestens, 104f);

    private static float RanglisteHoehe(bool schmal, float zeile, int anzahl) =>
        (schmal ? 0f : RangKopfH) + anzahl * zeile + (anzahl - 1) * RangAbstand;

    private void DrawRangliste(Rect r, List<(KingRow k, int rang)> liste, bool schmal, float zeile)
    {
        float y = r.y;
        const float vorn = 60f + 76f; // Platz und Gesicht
        float summe = 0f;
        foreach (var s in Spalten) summe += s.anteil;
        float einheit = (r.width - vorn - 12f) / summe;

        if (!schmal)
        {
            float x = r.x + vorn;
            for (int i = 0; i < Spalten.Length; i++)
            {
                float w = Spalten[i].anteil * einheit;
                var st = i == 0 ? _small : _caption;
                ShadowLabel(new Rect(x + 4, y, w - 8, RangKopfH - 6), Spalten[i].titel, st, i >= 1 && i <= 4 ? Mint : TextDim);
                x += w;
            }
            y += RangKopfH;
        }

        foreach (var (k, rang) in liste)
        {
            var z = new Rect(r.x, y, r.width, zeile);
            if (schmal) DrawRangKarte(z, k, rang); else DrawRangZeile(z, k, rang, vorn, einheit);
            y += zeile + RangAbstand;
        }
    }

    private void DrawRangRahmen(Rect z, KingRow k, int rang, float hoehe)
    {
        var a = k.Color;
        // Rahmen und Schatten wie bei den Karten der Übersicht
        DrawShadow(z, 14f, 0.45f);
        DrawBox(z, 14f, new Color(a.r * 0.16f + 0.03f, a.g * 0.16f + 0.04f, a.b * 0.16f + 0.05f, 0.97f));
        DrawRing(z, 14f, new Color(a.r, a.g, a.b, k.IstJoker ? 1f : 0.55f), 2f);

        var platzFarbe = k.FehltInDemo ? TextDim : rang switch { 1 => Gold, 2 => Silber, 3 => Bronze, _ => TextDim };
        ShadowLabel(new Rect(z.x + 4, z.y, 56, hoehe), k.FehltInDemo ? "–" : rang.ToString(), _big, platzFarbe);

        float g = Mathf.Min(hoehe - 14f, 68f);
        var fr = new Rect(z.x + 62 + (68f - g) / 2f, z.y + (hoehe - g) / 2f, g, g);
        DrawBox(fr, 10f, new Color(0f, 0f, 0f, 0.35f));
        if (k.Face != null)
        {
            var alt = GUI.color;
            GUI.color = k.Unlocked && !k.FehltInDemo ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
            GUI.DrawTexture(fr, k.Face, ScaleMode.ScaleToFit, true);
            GUI.color = alt;
        }
        DrawRing(fr, 10f, a, 2.5f);
    }

    private void DrawRangZeile(Rect z, KingRow k, int rang, float vorn, float einheit)
    {
        DrawRangRahmen(z, k, rang, z.height);
        string[] werte = Werte(k);
        float x = z.x + vorn;
        for (int i = 0; i < Spalten.Length; i++)
        {
            float w = Spalten[i].anteil * einheit;
            var feld = new Rect(x + 4, z.y, w - 8, z.height);
            if (i == 0) DrawRangName(new Rect(feld.x, feld.y + (z.height - 36f) / 2f, feld.width, 36f), k);
            else if (k.FehltInDemo)
            {
                ShadowLabel(new Rect(x + 4, z.y, z.xMax - x - 16, z.height), (Spielsprache.Deutsch ? "Fehlt in der Demo" : "Missing in the demo"), _value, TextDim);
                return;
            }
            else ShadowLabel(feld, werte[i], _zelle, i == 1 && k.BestDifficultyIndex >= 0 ? Gold : werte[i] == "–" ? TextDim : Color.white);
            if (i == 2) TippFuer(feld, JahrTipp(k));
            if (i == 4) TippFuer(feld, StufenTipp(k));
            if (i == 5) TippFuer(feld, FaehigkeitenTipp(k));
            if (i == 9) TippFuer(feld, KartenTipp(k));
            x += w;
        }
    }

    /// <summary>Schmales Fenster: jeder König als Karte, die Werte in drei Zeilen darunter.</summary>
    private void DrawRangKarte(Rect z, KingRow k, int rang)
    {
        const float kopf = 82f;
        DrawRangRahmen(z, k, rang, kopf);
        DrawRangName(new Rect(z.x + 142, z.y + 23, Mathf.Min(420f, z.width - 156), 36f), k);
        if (k.FehltInDemo)
        {
            ShadowLabel(new Rect(z.x + 16, z.y + kopf, z.width - 32, 60), (Spielsprache.Deutsch ? "Fehlt in der Demo" : "Missing in the demo"), _value, TextDim);
            return;
        }
        string[] werte = Werte(k);
        float w = (z.width - 32f) / 3f;
        for (int i = 1; i < Spalten.Length; i++)
        {
            int sp = (i - 1) % 3, ze = (i - 1) / 3;
            var feld = new Rect(z.x + 16 + sp * w, z.y + kopf + ze * 30f, w - 12, 28f);
            ShadowLabel(new Rect(feld.x, feld.y, feld.width * 0.46f, feld.height), Spalten[i].titel, _small, i <= 4 ? Mint : TextDim);
            ShadowLabel(new Rect(feld.x + feld.width * 0.48f, feld.y, feld.width * 0.52f, feld.height), werte[i], _labelRight,
                i == 1 && k.BestDifficultyIndex >= 0 ? Gold : Color.white);
            if (i == 2) TippFuer(feld, JahrTipp(k));
            if (i == 4) TippFuer(feld, StufenTipp(k));
            if (i == 5) TippFuer(feld, FaehigkeitenTipp(k));
            if (i == 9) TippFuer(feld, KartenTipp(k));
        }
    }

    private void DrawRangName(Rect r, KingRow k)
    {
        DrawBox(r, 18f, k.Color);
        ShadowLabel(new Rect(r.x + 14, r.y, r.width - 28, r.height), k.Name.ToUpperInvariant(), _name, Color.white);
    }

    private void TippFuer(Rect r, string text)
    {
        if (text != null && r.Contains(Event.current.mousePosition)) _tip = text;
    }

    /// <summary>Texte in der Reihenfolge der Spalten.</summary>
    private static string[] Werte(KingRow k) => new[]
    {
        k.Name, SiegText(k), JahrText(k), FormatTime(k.Seconds), StufeText(k), FaehigkeitenText(k),
        ZahlText(k.Gegner), ZahlText(k.Schaden), ZahlText(k.Gold), KarteText(k),
    };
}
