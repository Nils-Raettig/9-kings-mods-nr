using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Core.Kingdoms;
using Core.Popups;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Prozentanzeige: Schaltet die Schadenszahl auf den Feldern und die Werte im Maus-Over-Fenster
/// (Gesundheit, Schaden, Angriffe/Sek., Bewegungstempo, Betäubung, Zweitangriff) auf Prozent um.
/// 100 % = das Feld mit dem höchsten Wert in dieser Disziplin. Leben und Schaden zählen dabei nur bis zur Grenze
/// des Spiels (1 Mrd): Was darüber liegt, wirkt im Kampf nicht, alle Felder an der Grenze stehen also bei 100 %.
/// Die Texte des Spiels werden nur überschrieben; ausgeschaltet stehen sofort wieder die Originalwerte da.
/// </summary>
internal static class PercentMode
{
    private static FieldSettings S => Plugin.Settings;

    public static bool On;
    private static bool _broken;
    private static int _errors;

    // Text -> (Originaltext des Spiels, von uns geschriebener Text)
    private class Entry { public TMP_Text Text; public string Orig; public string Mine; }
    private static readonly Dictionary<IntPtr, Entry> _entries = new();

    // ---------- Höchstwerte ----------
    private const int Health = 0, Attack = 1, AttackSpeed = 2, Stun = 3, Secondary = 4, Move = 5, StatCount = 6;
    private static readonly string[] StatNames = { "Gesundheit", "Schaden", "Angriffe/Sek.", "Betäubung", "Zweitangriff/Sek.", "Bew.-Tempo" };
    private static readonly double[] _statMax = new double[StatCount];
    private static float _statMaxAt = -10f;
    private static readonly Dictionary<IntPtr, (double Health, double Attack, bool Mauerbauer)> _feldwerte = new(); // NaN = das Feld hat diesen Wert nicht
    private static double _damageMax;
    private static int _damageMaxFrame = -1;
    private static float _nextFieldRefresh;

    private static IntPtr _tryGetPopupData;
    private static bool _popupDataBroken;

    public static void Init(string harmonyId)
    {
        On = S.PercentOnStart.Value;
        try
        {
            var f = typeof(KingdomArea).GetField(
                "NativeMethodInfoPtr_TryGetPopupData_Public_Boolean_byref_CreationArgs_byref_PopupVisibility_byref_Boolean_0",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (f != null) _tryGetPopupData = (IntPtr)f.GetValue(null);
            if (_tryGetPopupData == IntPtr.Zero) Plugin.Logger.LogWarning("Prozentanzeige: TryGetPopupData nicht gefunden, Einheitenwerte bleiben Zahlen.");
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Prozentanzeige: TryGetPopupData nicht lesbar: " + e.Message); }

        try
        {
            var h = new Harmony(harmonyId);
            var m = AccessTools.Method(typeof(KingdomArea), "UpdateTotalDamageText");
            if (m != null)
            {
                h.Patch(m, postfix: new HarmonyMethod(typeof(PercentMode), nameof(DamageTextPostfix)));
                Plugin.Logger.LogInfo("Prozentanzeige: Schadenszahl der Felder wird abgefangen.");
            }
            else Plugin.Logger.LogWarning("Prozentanzeige: KingdomArea.UpdateTotalDamageText nicht gefunden, Schadenszahl wird nur regelmäßig umgerechnet.");
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Prozentanzeige: Patch fehlgeschlagen, Schadenszahl wird nur regelmäßig umgerechnet: " + e.Message); }

        try
        {
            var h = new Harmony(harmonyId);
            h.Patch(AccessTools.Method(typeof(TerrainPopup), nameof(TerrainPopup.SetNextHealthText)), prefix: new HarmonyMethod(typeof(PercentMode), nameof(NextHealthPrefix)));
            h.Patch(AccessTools.Method(typeof(TerrainPopup), nameof(TerrainPopup.SetNextAttackText)), prefix: new HarmonyMethod(typeof(PercentMode), nameof(NextAttackPrefix)));
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Vorschau auf Leben und Schaden wird nicht begrenzt: " + e.Message); }
    }

    public static void Toggle(string source)
    {
        On = !On;
        S.PercentOnStart.Value = On; // merken
        _statMaxAt = -10f;
        _damageMaxFrame = -1;
        _nextFieldRefresh = 0f;
        RestoreAll(); // danach schreibt LateUpdate sofort im neuen Format
        Plugin.Logger.LogInfo((On ? "Prozentanzeige eingeschaltet" : "Prozentanzeige ausgeschaltet") + source);
    }

    // ---------- Harmony ----------

    public static void DamageTextPostfix(KingdomArea __instance)
    {
        if (_broken) return;
        try { ApplyDamage(__instance); }
        catch (Exception e) { Fail("Schadenszahl", e); }
    }

    // ---------- jedes Bild (aus LateUpdate) ----------

    public static void LateUpdate()
    {
        if (_broken) return;
        try
        {
            if (Time.realtimeSinceStartup >= _nextFieldRefresh)
            {
                _nextFieldRefresh = Time.realtimeSinceStartup + 0.25f;
                var areas = KingdomAreaManager.areas;
                if (areas != null)
                    for (int i = 0; i < areas.Length; i++)
                    {
                        var a = areas[i];
                        if (a == null) continue;
                        ApplyDamage(a);
                    }
                Prune();
            }
            ApplyPopup();
            ApplyKarten();
        }
        catch (Exception e) { Fail("Aktualisierung", e); }
    }

    private static void Fail(string what, Exception e)
    {
        _errors++;
        if (_errors <= 3) Plugin.Logger.LogWarning($"Prozentanzeige ({what}): {e}");
        if (_errors >= 50)
        {
            _broken = true;
            Plugin.Logger.LogError("Prozentanzeige abgeschaltet (zu viele Fehler). Die normalen Zahlen bleiben stehen.");
            try { RestoreAll(); } catch { }
        }
    }

    // ---------- Schadenszahl auf den Feldern ----------

    private static void ApplyDamage(KingdomArea area)
    {
        var txt = area.m_DamageTxt;
        if (txt == null || !txt.gameObject.activeInHierarchy) return;
        double v = SchadenZaehler.Schaden(area);
        if (double.IsNaN(v)) return;
        if (!On)
        {
            // Ohne lesbare Zahlen nur eingreifen, wo der Zähler des Spiels am Anschlag steht
            if (!S.FormatNumbers.Value && v <= SchadenZaehler.Grenze) return;
            Rewrite(txt, FormatNumber(v));
            return;
        }
        double max = DamageMax();
        if (max <= 0) return;
        Rewrite(txt, FormatPercent(v / max));
    }

    private static double DamageMax()
    {
        if (_damageMaxFrame == Time.frameCount) return _damageMax;
        _damageMaxFrame = Time.frameCount;
        double max = 0;
        var areas = KingdomAreaManager.areas;
        if (areas != null)
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                if (a == null || !a.Unlocked || !a.HasPlaced) continue;
                double d = SchadenZaehler.Schaden(a);
                if (d > max && !double.IsInfinity(d)) max = d;
            }
        _damageMax = max;
        return max;
    }

    // ---------- Maus-Over-Fenster ----------

    private static void ApplyPopup()
    {
        TerrainPopup p;
        try { p = TerrainPopup.Instance; } catch { return; }
        if (p == null || !p.gameObject.activeInHierarchy) return;
        if (On && (_tryGetPopupData == IntPtr.Zero || _popupDataBroken)) return;

        if (On && Time.realtimeSinceStartup - _statMaxAt > 0.5f) RefreshStatMax();

        Stat(p.m_Health, p.m_HealthVal, Health);
        Stat(p.m_Attack, p.m_AttackVal, Attack);
        Stat(p.m_AttackSpeed, ShownAttackSpeed(p.m_AttackSpeedVal), AttackSpeed);
        Stat(p.m_Stun, p.m_StunVal, Stun);
        Stat(p.m_SecondaryAttackSpeed, ShownAttackSpeed(p.m_SecondaryAttackSpeedVal), Secondary);
        Stat(p.m_MoveSpeed, p.m_MoveSpeedVal, Move);
    }

    private static void Stat(TMP_Text txt, double value, int stat)
    {
        if (txt == null || !txt.gameObject.activeInHierarchy) return;
        if (double.IsNaN(value)) return;
        if (!On)
        {
            if (stat is Health or Attack && value >= Grenze(stat))
            {
                Rewrite(txt, Heereswerte.Maximal(Grenze(stat)));
                return;
            }
            // kleine Werte (z.B. 99,999 Angriffe/Sek.) lässt das Spiel selbst richtig aussehen
            if (S.FormatNumbers.Value && Math.Abs(value) >= 1000) Rewrite(txt, FormatNumber(value, true));
            return;
        }
        double max = _statMax[stat];
        if (max <= 0) return;
        Rewrite(txt, FormatPercent(Anrechenbar(stat, value) / max));
    }

    /// <summary>Leben und Schaden höchstens bis zur Grenze des Spiels, alles andere unverändert.</summary>
    private static double Anrechenbar(int stat, double value) => stat is Health or Attack ? Math.Min(value, Grenze(stat)) : value;

    /// <summary>
    /// So viel Leben und Schaden wendet das Spiel höchstens an (1 Mrd). Seine Fenster nennen auch höhere gespeicherte Werte.
    /// </summary>
    private static double Grenze(int stat)
    {
        try
        {
            var regeln = Core.Wave.Options;
            double g = regeln == null ? 0 : stat == Health ? regeln.HPCap : regeln.StrengthCap;
            if (g > 0) return g;
        }
        catch { } // noch keine Partie geladen
        return 1e9;
    }

    /// <summary>Werte-Fenster der gezogenen Karte: Dort stehen die Werte des Feldes unter der Karte.</summary>
    private static void ApplyKarten()
    {
        var ansicht = GameplayInterface.GameplayUI.Instance == null ? null : GameplayInterface.GameplayUI.HoverCardView;
        if (ansicht == null || !ansicht.IsDragging) return;
        var fenster = ansicht.m_HandCard?.Popup;
        if (fenster == null || !fenster.Showing) return;
        Begrenzen(fenster.m_HealthStatText, fenster.m_HealthStatValue, Health);
        Begrenzen(fenster.m_StrengthStatText, fenster.m_StrengthStatValue, Attack);
    }

    private static void Begrenzen(TMP_Text txt, double value, int stat)
    {
        if (txt == null || !txt.gameObject.activeInHierarchy) return;
        double grenze = Grenze(stat);
        if (value >= grenze) Rewrite(txt, Heereswerte.Maximal(grenze));
    }

    // Vorschau auf den nächsten Wert im Maus-Over-Fenster, solange eine Karte über das Feld gehalten wird
    public static void NextHealthPrefix(ref string text, double nextHealth) => Vorschau(ref text, nextHealth, Health);
    public static void NextAttackPrefix(ref string text, double nextAttack) => Vorschau(ref text, nextAttack, Attack);

    private static void Vorschau(ref string text, double wert, int stat)
    {
        try
        {
            double grenze = Grenze(stat);
            if (wert >= grenze) text = Heereswerte.Maximal(grenze);
            else if (S.FormatNumbers.Value && wert >= 1000) text = FormatNumber(wert, true);
        }
        catch (Exception e) { Fail("Vorschau", e); }
    }

    private static double ShownAttackSpeed(double raw)
    {
        try { return TerrainPopup.GetDisplayedAttackSpeed(raw); } catch { return raw; }
    }

    /// <summary>Gesundheit und Schaden eines Felds als Anteil am stärksten Feld (1 = das stärkste), NaN = das Feld hat diesen Wert nicht. mauer = Gesundheit eines Mauerbauers als Zahl, sonst NaN. …Max = Obergrenze des Spiels erreicht.</summary>
    public static void Feldanteile(KingdomArea area, out double gesundheit, out double schaden, out double mauer, out bool gesundheitMax, out bool schadenMax)
    {
        gesundheit = schaden = mauer = double.NaN;
        gesundheitMax = schadenMax = false;
        if (area == null || _tryGetPopupData == IntPtr.Zero || _popupDataBroken) return;
        if (Time.realtimeSinceStartup - _statMaxAt > 0.5f) RefreshStatMax();
        if (!_feldwerte.TryGetValue(area.Pointer, out var w)) return;
        gesundheitMax = w.Health >= Grenze(Health); // NaN ergibt false
        schadenMax = w.Attack >= Grenze(Attack);
        if (w.Mauerbauer) mauer = Anrechenbar(Health, w.Health);
        if (_statMax[Health] > 0) gesundheit = Anrechenbar(Health, w.Health) / _statMax[Health];
        if (_statMax[Attack] > 0) schaden = Anrechenbar(Attack, w.Attack) / _statMax[Attack];
    }

    private static void RefreshStatMax()
    {
        _statMaxAt = Time.realtimeSinceStartup;
        for (int i = 0; i < StatCount; i++) _statMax[i] = 0;
        _feldwerte.Clear();
        var areas = KingdomAreaManager.areas;
        if (areas == null) return;
        for (int i = 0; i < areas.Length; i++)
        {
            var a = areas[i];
            if (a == null || !a.Unlocked || !a.HasPlaced) continue;
            if (!ReadStats(a, out var args, out var vis)) continue;
            // Der Mauerbauer sammelt viel schneller Gesundheit als Truppen: Er setzt nicht das Maximum und kann über 100 % liegen.
            bool mauerbauer = vis.ShowHealth && Tuerme.IstMauerbauer(a);
            _feldwerte[a.Pointer] = (vis.ShowHealth ? args.health : double.NaN, vis.ShowAttack ? args.attackStrength : double.NaN, mauerbauer);
            if (vis.ShowHealth && !mauerbauer) Max(Health, args.health);
            if (vis.ShowAttack) Max(Attack, args.attackStrength);
            if (vis.ShowAttackSpeed) Max(AttackSpeed, ShownAttackSpeed(args.attackSpeed));
            if (vis.ShowStun) Max(Stun, args.stunDuration);
            if (vis.ShowSecondaryAttackSpeed) Max(Secondary, ShownAttackSpeed(args.secondaryAttackSpeed));
            if (vis.ShowMoveSpeed) Max(Move, args.moveSpeed);
        }
    }

    private static void Max(int stat, double v)
    {
        v = Anrechenbar(stat, v);
        if (!double.IsNaN(v) && !double.IsInfinity(v) && v > _statMax[stat]) _statMax[stat] = v;
    }

    /// <summary>
    /// Ruft KingdomArea.TryGetPopupData selbst auf. Il2CppInterop übergibt den Ausgabe-Parameter
    /// CreationArgs (eine Struktur mit Verweisen) falsch, deshalb legen wir die Struktur selbst an
    /// und reichen dem Spiel einen Zeiger auf ihren Inhalt.
    /// </summary>
    private static unsafe bool ReadStats(KingdomArea area, out TerrainPopup.CreationArgs args, out PopupVisibility vis)
    {
        args = null;
        vis = default;
        try
        {
            var boxed = new TerrainPopup.CreationArgs(); // hält das Objekt fest, solange wir es brauchen
            IntPtr data = IL2CPP.il2cpp_object_unbox(boxed.Pointer);
            PopupVisibility v = default;
            bool special = false;
            IntPtr* p = stackalloc IntPtr[3];
            p[0] = data;
            p[1] = (IntPtr)(&v);
            p[2] = (IntPtr)(&special);
            IntPtr exc = IntPtr.Zero;
            IntPtr res = IL2CPP.il2cpp_runtime_invoke(_tryGetPopupData, IL2CPP.Il2CppObjectBaseToPtrNotNull(area), (void**)p, ref exc);
            Il2CppInterop.Runtime.Il2CppException.RaiseExceptionIfNecessary(exc);
            if (res == IntPtr.Zero || !*(bool*)IL2CPP.il2cpp_object_unbox(res)) return false;
            args = boxed;
            vis = v;
            return true;
        }
        catch (Exception e)
        {
            _popupDataBroken = true;
            Plugin.Logger.LogWarning("Prozentanzeige: Einheitenwerte der Felder nicht lesbar, Fenster zeigt weiter Zahlen: " + e.Message);
            return false;
        }
    }

    // ---------- Texte umschreiben ----------

    private static void Rewrite(TMP_Text txt, string replacement)
    {
        IntPtr key = txt.Pointer;
        string cur = txt.text ?? "";
        _entries.TryGetValue(key, out var e);
        string orig = e != null && cur == e.Mine ? e.Orig : cur;
        string mine = ReplaceNumber(orig, replacement);
        if (mine == null) return; // keine Zahl gefunden: nicht anfassen
        if (e == null) { e = new Entry { Text = txt }; _entries[key] = e; }
        e.Orig = orig;
        e.Mine = mine;
        if (cur != mine) txt.text = mine;
    }

    private static void RestoreAll()
    {
        foreach (var e in _entries.Values)
        {
            try
            {
                if (e.Text == null) continue;
                if (e.Text.text == e.Mine) e.Text.text = e.Orig;
            }
            catch { }
        }
        _entries.Clear();
    }

    private static readonly List<IntPtr> _dead = new();
    private static void Prune()
    {
        _dead.Clear();
        foreach (var kv in _entries)
        {
            bool dead;
            try { dead = kv.Value.Text == null; } catch { dead = true; }
            if (dead) _dead.Add(kv.Key);
        }
        foreach (var k in _dead) _entries.Remove(k);
    }

    private static readonly string[] UnitsDe = { "Mio", "Mrd", "Bio", "Brd", "Trio", "Trd" };
    private static readonly string[] UnitsEn = { "M", "B", "T", "Qa", "Qi", "Sx" };

    /// <summary>Weiter rechnet das Spiel nicht, höhere Werte setzt es auf diese Zahl (SafeMath.MAX_SAFE_DOUBLE).</summary>
    private const double Obergrenze = 1e300;

    /// <summary>true = genau an der Rechengrenze. Summen mehrerer Werte können darüber liegen und bleiben Zahlen.</summary>
    private static bool AnObergrenze(double v) => Math.Abs(v / Obergrenze - 1) < 1e-9;

    private static string[] Units => Spielsprache.Deutsch ? UnitsDe : UnitsEn;

    /// <summary>
    /// 1.450.000 (unter 10 Millionen mit Tausenderpunkten), darüber 40,1 Mio / 2,15 Mrd / 383 Bio ...
    /// immer drei gültige Stellen. Größere Zahlen als Trd stehen als 5,2 x 10^45 da, die Rechengrenze des Spiels als „10^300 (MAX)“.
    /// </summary>
    public static string FormatNumber(double v, bool oneDecimal = false)
    {
        double a = Math.Abs(v);
        if (AnObergrenze(a)) return "10^300 (MAX)";
        if (a < 1e7)
        {
            // 89187,1 -> 89.187,1 (Tausenderpunkt, Komma für die Nachkommastelle)
            string t = oneDecimal ? v.ToString("#,##0.#", CultureInfo.InvariantCulture) : Math.Round(v).ToString("#,##0", CultureInfo.InvariantCulture);
            return Spielsprache.Deutsch ? t.Replace(',', '\u0001').Replace('.', ',').Replace('\u0001', '.') : t;
        }
        int idx = 0;
        double scaled = a / 1e6;
        while (scaled >= 999.5 && idx < Units.Length - 1) { scaled /= 1000; idx++; }
        if (scaled >= 999.5) return Komma(v.ToString("0.#E+0", CultureInfo.InvariantCulture)).Replace("E+", " x 10^");
        string fmt = scaled >= 99.95 ? "0" : scaled >= 9.995 ? "0.0" : "0.00";
        return (v < 0 ? "-" : "") + Komma(scaled.ToString(fmt, CultureInfo.InvariantCulture)) + Einheit(Units[idx]);
    }

    /// <summary>Kürzel oder Prozentzeichen hinter einer Zahl: auf Deutsch mit Leerzeichen (40,1 Mio, 25 %), sonst ohne (40.1M, 25%).</summary>
    public static string Einheit(string zeichen) => Spielsprache.Deutsch ? " " + zeichen : zeichen;

    /// <summary>Dezimalkomma auf Deutsch, sonst Dezimalpunkt.</summary>
    private static string Komma(string s) => Spielsprache.Deutsch ? s.Replace('.', ',') : s;

    /// <summary>100 % / 45 % / 4,5 % / 0,45 % / 0,045 % ... (englisch 4.5%)</summary>
    public static string FormatPercent(double fraction)
    {
        double p = fraction * 100.0;
        string s;
        if (p <= 0) s = "0";
        else if (p >= 10000) return FormatNumber(Math.Round(p)) + Einheit("%"); // nur beim Mauerbauer möglich
        else if (p >= 99.5) s = Math.Round(p).ToString("0", CultureInfo.InvariantCulture);
        else if (p >= 10) s = p.ToString("0", CultureInfo.InvariantCulture);
        else if (p >= 1) s = p.ToString("0.0", CultureInfo.InvariantCulture);
        else
        {
            // zwei gültige Stellen, damit auch sehr kleine Anteile lesbar bleiben
            int digits = Math.Min(12, (int)Math.Ceiling(-Math.Log10(p)) + 1);
            s = p.ToString("0." + new string('#', digits), CultureInfo.InvariantCulture);
            if (s == "0") s = "<0.000000000001";
        }
        return Komma(s) + Einheit("%");
    }

    /// <summary>
    /// Ersetzt die erste Zahl (z.B. 407359, 89187,1, 2,15E+9) hinter dem letzten Doppelpunkt
    /// durch den Prozentwert. Rich-Text-Tags wie &lt;color=#FF0000&gt; bleiben unberührt.
    /// Gibt null zurück, wenn keine Zahl gefunden wurde.
    /// </summary>
    public static string ReplaceNumber(string text, string replacement)
    {
        if (string.IsNullOrEmpty(text)) return null;
        // Startpunkt: hinter dem letzten Doppelpunkt außerhalb von Tags
        int start = 0;
        bool inTag = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '<') inTag = true;
            else if (c == '>') inTag = false;
            else if (!inTag && c == ':') start = i + 1;
        }
        inTag = false;
        for (int i = start; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '<') { inTag = true; continue; }
            if (c == '>') { inTag = false; continue; }
            if (inTag || !char.IsDigit(c)) continue;
            int j = i;
            while (j < text.Length && (char.IsDigit(text[j]) || ((text[j] == ',' || text[j] == '.') && j + 1 < text.Length && char.IsDigit(text[j + 1])))) j++;
            if (j + 1 < text.Length && (text[j] == 'E' || text[j] == 'e'))
            {
                int k = j + 1;
                if (k < text.Length && (text[k] == '+' || text[k] == '-')) k++;
                if (k < text.Length && char.IsDigit(text[k]))
                {
                    while (k < text.Length && char.IsDigit(text[k])) k++;
                    j = k;
                }
            }
            // ein Minuszeichen direkt davor gehört dazu
            int from = i > start && text[i - 1] == '-' ? i - 1 : i;
            // ein schon vorhandenes Prozentzeichen dahinter nicht verdoppeln
            int to = j;
            int t = j;
            while (t < text.Length && text[t] == ' ') t++;
            if (t < text.Length && text[t] == '%') to = t + 1;
            var sb = new StringBuilder(text.Length + replacement.Length);
            sb.Append(text, 0, from).Append(replacement).Append(text, to, text.Length - to);
            return sb.ToString();
        }
        return null;
    }

    // ---------- Fehlersuche (Shift + Taste) ----------

    public static void Dump()
    {
        try
        {
            RefreshStatMax();
            var sb = new StringBuilder();
            sb.Append("Prozentanzeige ").Append(On ? "an" : "aus").Append(". Höchstwerte im Maus-Over-Fenster: ");
            for (int i = 0; i < StatCount; i++) sb.Append(StatNames[i]).Append(' ').Append(_statMax[i].ToString("G4", CultureInfo.InvariantCulture)).Append(i + 1 < StatCount ? ", " : "");
            _damageMaxFrame = -1;
            sb.Append(". Höchster Feldschaden: ").Append(DamageMax().ToString("G4", CultureInfo.InvariantCulture));
            Plugin.Logger.LogInfo(sb.ToString());

            var areas = KingdomAreaManager.areas;
            if (areas == null) return;
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                if (a == null || !a.Unlocked || !a.HasPlaced) continue;
                string name = "?";
                try { name = a.Placed?.name ?? "?"; } catch { }
                string dmgText = "-";
                try { var t = a.m_DamageTxt; if (t != null) dmgText = (t.gameObject.activeInHierarchy ? "" : "(verborgen) ") + t.text; } catch { }
                string stats = "keine Werte";
                if (ReadStats(a, out var args, out var vis))
                    stats = $"Gesundheit {(vis.ShowHealth ? args.health.ToString("G4", CultureInfo.InvariantCulture) : "-")}, Schaden {(vis.ShowAttack ? args.attackStrength.ToString("G4", CultureInfo.InvariantCulture) : "-")}, " +
                            $"Angriffe/Sek. {(vis.ShowAttackSpeed ? ShownAttackSpeed(args.attackSpeed).ToString("G4", CultureInfo.InvariantCulture) : "-")}, Tempo {(vis.ShowMoveSpeed ? args.moveSpeed.ToString("G4", CultureInfo.InvariantCulture) : "-")}";
                Plugin.Logger.LogInfo($"  Feld {name}: Schaden gesamt {a.TotalDamage.ToString("G4", CultureInfo.InvariantCulture)} (mitgezählt {SchadenZaehler.Schaden(a).ToString("G4", CultureInfo.InvariantCulture)}), Feldtext '{dmgText}', {stats}");
            }
            var p = TerrainPopup.Instance;
            if (p != null)
                Plugin.Logger.LogInfo($"  Fenster: '{p.m_Health?.text}' | '{p.m_Attack?.text}' | '{p.m_AttackSpeed?.text}' | '{p.m_MoveSpeed?.text}'");
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Prozentanzeige, Protokoll: " + e); }
    }
}
