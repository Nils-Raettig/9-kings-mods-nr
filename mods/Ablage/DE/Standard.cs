using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using KingManagement;
using PerkSystem;
using UnityEngine;

namespace NineKingsAblage;

/// <summary>
/// Schaltflächen "Als Standard speichern" und "Standard laden" oben rechts im Fähigkeiten-Bildschirm.
/// Gespeichert wird, wo jede Fähigkeit liegt: im Raster, auf Not, auf Maybe oder in der Reihe.
/// Geladen wird über den Spielstand des Königs und PerksUI.RefreshUI, also auf demselben Weg, auf dem das Spiel
/// selbst einen gespeicherten Platz lädt. Stufen und freigeschaltete Felder rechnet dabei das Spiel aus.
/// </summary>
internal partial class AblageLogic
{
    private enum StdAktion { Keine, Speichern, Laden }

    private StandardDatei _standard;
    private StdAktion _stdAktion;
    private float _stdFrageBis;         // bis dahin lädt ein zweiter Klick wirklich
    private string _stdFrageKoenig = "";
    private string _stdMeldung = "";
    private float _stdMeldungBis;
    private Rect _stdSpeichern, _stdLaden;
    private RectTransform _stdBlocker;
    private GUIStyle _stdStyle;

    private bool StdFrage => _stdFrageKoenig == _king && Time.realtimeSinceStartup < _stdFrageBis;

    private void StdMelden(string deutsch, string englisch)
    {
        _stdMeldung = Spielsprache.Deutsch ? deutsch : englisch;
        _stdMeldungBis = Time.realtimeSinceStartup + 5f;
    }

    // ------------------------------------------------------------------ Schaltflächen

    private void StdLayout(float sc)
    {
        if (_stdStyle == null || _stdStyle.font != _btnStyle.font)
            _stdStyle = new GUIStyle(_btnStyle) { wordWrap = false, alignment = TextAnchor.MiddleCenter };
        // Mehr Platz ist über dem Feld nicht: ab Schriftstufe 120 % wachsen die Schaltflächen nicht weiter
        float f = GrundSchrift * Mathf.Min(Schrift.Nutzer, 1.2f);
        _stdStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(16f * sc * f));
        float w = 0f;
        foreach (var t in new[] { StdText(false, false), StdText(true, false), StdText(true, true) })
            w = Mathf.Max(w, _stdStyle.CalcSize(new GUIContent(t)).x);
        w += 24f * sc;
        float h = 30f * sc * f;
        float x = Screen.width - w - 20f * sc;
        _stdSpeichern = new Rect(x, 16f * sc, w, h);
        _stdLaden = new Rect(x, _stdSpeichern.yMax + 6f * sc, w, h);
    }

    private static string StdText(bool laden, bool frage)
    {
        bool de = Spielsprache.Deutsch;
        if (!laden) return de ? "Als Standard speichern" : "Save as default";
        if (frage) return de ? "Wirklich laden?" : "Really load?";
        return de ? "Standard laden" : "Load default";
    }

    /// <summary>Klick auf eine der beiden Schaltflächen? Ausgeführt wird die Aktion erst im nächsten Update.</summary>
    private bool StdKlick(Vector2 mp)
    {
        if (_stdSpeichern.Contains(mp)) { _stdFrageBis = 0f; _stdAktion = StdAktion.Speichern; return true; }
        if (!_stdLaden.Contains(mp)) return false;
        if (StdFrage) { _stdFrageBis = 0f; _stdAktion = StdAktion.Laden; }
        else { _stdFrageKoenig = _king; _stdFrageBis = Time.realtimeSinceStartup + 4f; }
        return true;
    }

    private void StdZeichnen(Vector2 mp, float sc)
    {
        StdKnopf(_stdSpeichern, StdText(false, false), mp, sc, false);
        StdKnopf(_stdLaden, StdText(true, StdFrage), mp, sc, StdFrage);

        string text = null;
        if (Time.realtimeSinceStartup < _stdMeldungBis) text = _stdMeldung;
        else if (!_dragging && _stdSpeichern.Contains(mp))
            text = Spielsprache.Deutsch
                ? "Merkt sich, wo jede Fähigkeit liegt: Raster, Not, Maybe oder Reihe.\nAllgemeine Fähigkeiten gelten für alle Könige, Königsfähigkeiten nur für diesen König."
                : "Remembers where every perk is: grid, Not, Maybe or row.\nGeneral perks apply to all kings, king perks only to this king.";
        else if (!_dragging && _stdLaden.Contains(mp))
            text = Spielsprache.Deutsch
                ? "Ersetzt die Einstellung dieses Königs durch den Standard.\nZum Laden zweimal klicken."
                : "Replaces this king's setup with the default.\nClick twice to load.";
        if (string.IsNullOrEmpty(text)) return;

        _descStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(17f * sc * GrundSchrift * Mathf.Min(Schrift.Nutzer, 1.2f)));
        float pad = 10f * sc;
        var inhalt = new GUIContent(text);
        float w = Mathf.Min(_descStyle.CalcSize(inhalt).x + 2f, 420f * sc);
        float h = _descStyle.CalcHeight(inhalt, w);
        var r = new Rect(_stdLaden.xMax - w - 2 * pad, _stdLaden.yMax + 8f * sc, w + 2 * pad, h + 2 * pad);
        DrawShadow(r, 8f * sc, sc);
        DrawBox(r, 8f * sc, new Color(0.07f, 0.06f, 0.08f, 0.97f));
        DrawRing(r, 8f * sc, new Color(1f, 1f, 1f, 0.45f), Mathf.Max(1f, 1.5f * sc));
        PlainLabel(new Rect(r.x + pad, r.y + pad, w, h), text, _descStyle, Color.white);
    }

    private void StdKnopf(Rect r, string text, Vector2 mp, float sc, bool warnen)
    {
        bool hov = r.Contains(mp) && !_dragging;
        DrawBox(r, 7f * sc, warnen ? new Color(0.62f, 0.42f, 0.08f, 0.96f) : hov ? new Color(0.24f, 0.22f, 0.24f, 0.96f) : new Color(0.09f, 0.08f, 0.10f, 0.92f));
        DrawRing(r, 7f * sc, new Color(1f, 1f, 1f, hov ? 0.9f : 0.45f), Mathf.Max(1f, 1.5f * sc));
        ShadowLabel(r, text, _stdStyle, Color.white, sc);
    }

    // ------------------------------------------------------------------ Speichern und Laden

    /// <summary>Führt die gewählte Aktion aus (aus Update, nicht aus OnGUI, weil das Laden den Bildschirm neu aufbaut).</summary>
    private void StdAusfuehren()
    {
        var a = _stdAktion;
        _stdAktion = StdAktion.Keine;
        if (a == StdAktion.Keine) return;
        try
        {
            _standard ??= new StandardDatei(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "nils.ninekings.ablage.standard.txt"));
            _standard.Laden();
            if (a == StdAktion.Speichern) StdSpeichern();
            else StdLaden();
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError("Standardeinstellung: " + e);
            StdMelden("Das hat nicht geklappt. Details stehen im BepInEx-Log.", "That didn't work. See the BepInEx log for details.");
        }
    }

    /// <summary>Gehört die Fähigkeit genau einem König? Alles andere (universell, Regenbogen) gilt als allgemein.</summary>
    private static bool IstKoenigsfaehigkeit(Perk p)
    {
        int o = (int)p.Owner;
        return o > 0 && o <= (int)CardOwnership.KingOfTime && (o & (o - 1)) == 0;
    }

    /// <summary>Dasselbe für einen Eintrag der Ablage: nach der Fähigkeit, sonst nach der Ansicht.</summary>
    private bool IstKoenigseintrag(string ansicht, string id)
    {
        if (_perkCache.TryGetValue(id, out var p) && p != null) return IstKoenigsfaehigkeit(p);
        return ansicht.StartsWith("KingOf", StringComparison.Ordinal);
    }

    /// <summary>Aktuell eingesetzte Fähigkeiten, getrennt nach allgemein und Königsfähigkeit.</summary>
    private void RasterLesen(List<RasterPlatz> allgemein, List<RasterPlatz> koenig, HashSet<string> ids)
    {
        Perk leer = null;
        try { leer = _ui.handPerks._emptyPerk; } catch { }
        foreach (var s in _ui.slotsManager.slots)
        {
            if (s == null || !s.IsCurrentlyUnlocked) continue;
            var p = s.perk;
            if (p == null || (leer != null && p.Pointer == leer.Pointer)) continue;
            var pos = s.gridPosition;
            (IstKoenigsfaehigkeit(p) ? koenig : allgemein).Add(new RasterPlatz(pos.x, pos.y, p.translationTerm));
            ids?.Add(PerkId(p));
        }
    }

    private void StdSpeichern()
    {
        var allgemein = new StandardDatei.Teil();
        var koenig = new StandardDatei.Teil();
        var imRaster = new HashSet<string>();
        RasterLesen(allgemein.Raster, koenig.Raster, imRaster);
        foreach (var a in _store.AllEntries(_king))
            if (!imRaster.Contains(a.Id))
                (IstKoenigseintrag(a.Ansicht, a.Id) ? koenig : allgemein).Ablage.Add(a);
        _standard.Setzen(_king, allgemein, koenig);
        _standard.Speichern();
        AudioHook.Play(_placeClip);
        Plugin.Logger.LogInfo($"Standard gespeichert (Koenig {_king}): {allgemein.Raster.Count + koenig.Raster.Count} im Raster, {allgemein.Ablage.Count + koenig.Ablage.Count} abgelegt.");
        StdMelden("Als Standard gespeichert.", "Saved as default.");
    }

    /// <summary>Der gerade gewählte Platz (1 bis 3) dieses Königs im Spielstand.</summary>
    private PerkLoadoutSettings AktiverPlatz()
    {
        var owner = _ui.selectedKing.Owner;
        if (owner == CardOwnership.Joker) return KingManager.jokerSettings.GetActivePerkLoadout();
        return KingManager.kingSettings[owner].GetActivePerkLoadout(false);
    }

    private void RasterSetzen(List<RasterPlatz> raster)
    {
        var liste = AktiverPlatz().PerksUsed;
        liste.Clear();
        foreach (var r in raster)
            liste.Add(new PerkSlotSettings { x = r.X, y = r.Y, perkTerm = r.Begriff, level = 1 });
        _ui.RefreshUI(); // prüft die Fähigkeiten, füllt das Raster, rechnet Stufen und Felder aus und speichert
    }

    private void StdLaden()
    {
        var allgemein = _standard.Allgemein;
        if (allgemein == null)
        {
            StdMelden("Es ist noch kein Standard gespeichert.", "No default has been saved yet.");
            return;
        }

        // Ohne gespeicherte Königsfähigkeiten bleiben die dieses Königs, wie sie sind
        var koenig = _standard.Koenig(_king);
        var jetztKoenig = new List<RasterPlatz>();
        RasterLesen(new List<RasterPlatz>(), jetztKoenig, null);
        var sollKoenig = koenig != null ? koenig.Raster : jetztKoenig;

        var ablage = new List<AblagePlatz>(allgemein.Ablage);
        ablage.AddRange(koenig != null ? koenig.Ablage : _store.AllEntries(_king).Where(a => IstKoenigseintrag(a.Ansicht, a.Id)));

        var ohnePlatz = new List<RasterPlatz>();
        var raster = StandardDatei.Zusammenlegen(allgemein.Raster, sollKoenig, ohnePlatz);
        int soll = raster.Count + ohnePlatz.Count;

        ResetMouse();
        RasterSetzen(raster);

        // Königsfähigkeiten ohne Feld (vergeben oder gesperrt) auf freie Felder verteilen. Welche Felder offen sind, weiß erst jetzt das Spiel.
        var drinA = new List<RasterPlatz>();
        var drinK = new List<RasterPlatz>();
        RasterLesen(drinA, drinK, null);
        ohnePlatz = sollKoenig.Where(r => drinK.All(d => d.Begriff != r.Begriff)).ToList();
        if (ohnePlatz.Count > 0)
        {
            var frei = new List<(int x, int y)>();
            foreach (var s in _ui.slotsManager.slots)
            {
                if (s == null || !s.IsCurrentlyUnlocked) continue;
                var pos = s.gridPosition;
                if (drinA.Concat(drinK).All(d => d.X != pos.x || d.Y != pos.y)) frei.Add((pos.x, pos.y));
            }
            var neu = drinA.Concat(drinK).ToList();
            if (StandardDatei.Verteilen(neu, ohnePlatz, frei) > 0) RasterSetzen(neu);
        }

        drinA.Clear(); drinK.Clear();
        var imRaster = new HashSet<string>();
        RasterLesen(drinA, drinK, imRaster);
        int fehlt = soll - drinA.Count - drinK.Count;

        _store.ReplaceKing(_king, ablage.Where(a => !imRaster.Contains(a.Id)));
        RebuildHand(); // Reihe vollständig neu, der nächste Durchlauf nimmt die abgelegten heraus
        _nextTick = 0f;
        AudioHook.Play(_placeClip);
        Plugin.Logger.LogInfo($"Standard geladen (Koenig {_king}): {drinA.Count + drinK.Count} von {soll} im Raster.");
        if (fehlt > 0)
            StdMelden($"Standard geladen. Ohne Platz im Raster: {fehlt}, sie liegen in der Reihe.", $"Default loaded. No room in the grid: {fehlt}, they are in the row.");
        else StdMelden("Standard geladen.", "Default loaded.");
    }
}
