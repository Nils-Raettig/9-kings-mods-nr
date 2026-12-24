using System;
using System.Collections.Generic;
using System.Text;
using Core.Itens;
using I2.Loc;
using Policies;

namespace NineKingsKartenverlauf;

/// <summary>
/// Namen von Karten und Erlassen in der Spielsprache. GetTranslatedName() liefert bei gelegten Karten nur den englischen
/// Namen, deshalb zuerst über die Begriffe des Spiels ("Building_Farm" -> "Bauernhof").
/// </summary>
internal static class Kartennamen
{
    private static readonly Dictionary<string, string> _namen = new();
    private static Dictionary<string, string> _begriffe;     // englischer Name -> Begriff
    private static string _sprache;

    public static string Id(CardSo karte) => (karte.name ?? "").Replace("(Clone)", "").Trim();

    public static string Karte(CardSo karte, string id)
    {
        if (Spielsprache.Gewechselt(ref _sprache)) _namen.Clear();
        if (_namen.TryGetValue(id, out var name)) return name;
        try { name = Suchen(karte, id); }
        catch (Exception e) { Plugin.Logger.LogWarning($"Kein Name für Karte '{id}': {e.Message}"); }
        return _namen[id] = string.IsNullOrWhiteSpace(name) ? id : name;
    }

    public static string Erlass(Policy erlass)
    {
        string id = erlass.ItemNameString;
        try { return Uebersetzung(id) ?? OhneTags(erlass.GetTranslatedName()) ?? id; }
        catch { return id; }
    }

    private static string Suchen(CardSo karte, string id)
    {
        string art = karte.IsTroop ? "Troop_" : karte.IsSpell ? "Spell_" : "Building_", kern = Kern(id);
        foreach (var anfang in new[] { art, "Building_", "Troop_", "Spell_" })
            if (Uebersetzung(anfang + kern) is { } t) return t;
        string englisch = OhneTags(karte.GetTranslatedName());
        foreach (var name in new[] { id, englisch })
            if (name != null && Begriffe().TryGetValue(Kern(name).ToLowerInvariant(), out var begriff) && Uebersetzung(begriff) is { } t) return t;
        return englisch;
    }

    private static Dictionary<string, string> Begriffe()
    {
        if (_begriffe != null) return _begriffe;
        _begriffe = new Dictionary<string, string>();
        var alle = LocalizationManager.GetTermsList(null);
        for (int i = 0; alle != null && i < alle.Count; i++)
        {
            string begriff = alle[i];
            if (begriff == null || begriff.Contains("desc", StringComparison.OrdinalIgnoreCase)) continue;
            if (!begriff.StartsWith("Building_") && !begriff.StartsWith("Troop_") && !begriff.StartsWith("Spell_")) continue;
            string englisch = Uebersetzung(begriff, "English");
            if (englisch != null) _begriffe.TryAdd(Kern(englisch).ToLowerInvariant(), begriff);
        }
        return _begriffe;
    }

    private static string Uebersetzung(string begriff, string sprache = null)
    {
        string t;
        try { t = OhneTags(LocalizationManager.GetTranslation(begriff, true, 0, true, false, null, sprache ?? LocalizationManager.mCurrentLanguage, true)); }
        catch { return null; }
        return string.IsNullOrWhiteSpace(t) || t == begriff ? null : t.Trim();
    }

    private static string Kern(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (char c in s) if (char.IsLetterOrDigit(c)) b.Append(c);
        return b.ToString();
    }

    private static string OhneTags(string s)
        => string.IsNullOrEmpty(s) ? null : System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "");
}
