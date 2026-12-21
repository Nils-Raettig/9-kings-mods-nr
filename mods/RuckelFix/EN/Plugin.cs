using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace NineKingsRuckelFix;

/// <summary>
/// Gegen Ruckler im Lategame-Kampf.
/// Ursache laut Log: Das Spiel ruft im Kampf tausendfach GOGStoreServices.UnlockAchievement auf
/// (vor allem ACHIEV_9 "BeefedUp"). Ohne GOG-Anmeldung schreibt jeder Aufruf zwei Log-Zeilen
/// mit Stacktrace (ca. 30.000 Zeilen pro Kampf). Die Mod lässt jeden Erfolg nur noch selten durch
/// und schaltet die teuren Stacktraces für normale Log-Meldungen ab.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.ruckelfix";
    public const string Name = "9 Kings StutterFix";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;
    internal static FixSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new FixSettings(Config);

        if (Settings.NoStackTraces.Value)
        {
            try
            {
                Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
                Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
                Log.LogInfo("Stack traces for log and warning messages turned off (errors keep their stack trace).");
            }
            catch (Exception e) { Log.LogWarning("Stack traces could not be turned off: " + e.Message); }
        }

        if (Settings.ThrottleAchievements.Value)
            AchievementThrottle.Install(Guid);

        AddComponent<HitchWatcher>();
        Log.LogInfo($"{Name} {Version} loaded. Achievement brake: {(Settings.ThrottleAchievements.Value ? "on" : "off")}, " +
                    $"stutter log from {Settings.HitchMs.Value} ms: {(Settings.LogHitches.Value ? "on" : "off")}");
    }
}

/// <summary>Einstellungen aus BepInEx\config\nils.ninekings.ruckelfix.cfg</summary>
internal class FixSettings
{
    public ConfigEntry<bool> ThrottleAchievements;
    public ConfigEntry<float> RetrySeconds;
    public ConfigEntry<bool> NoStackTraces;
    public ConfigEntry<bool> LogHitches;
    public ConfigEntry<int> HitchMs;
    public ConfigEntry<KeyCode> DumpKey;

    public FixSettings(ConfigFile config)
    {
        ThrottleAchievements = config.Bind("1 - Achievements", "Bremse", true,
            "Lets only one unlock attempt per achievement through every few seconds instead of thousands per battle. " +
            "Achievements are still unlocked if you are signed in to GOG.");
        RetrySeconds = config.Bind("1 - Achievements", "SekundenZwischenVersuchen", 60f,
            "How long further attempts for the same achievement are dropped after an attempt. Allowed: 1 to 3600.");
        NoStackTraces = config.Bind("2 - Log", "KeineStacktraces", true,
            "Turns off the stack traces of normal Unity log and warning messages. That makes every log line much cheaper. " +
            "Error messages (errors/exceptions) keep their stack trace.");
        LogHitches = config.Bind("3 - Measurement", "RucklerProtokollieren", true,
            "Writes every stutter (a frame takes longer than the threshold) to the log, with the number of achievement calls in that frame.");
        HitchMs = config.Bind("3 - Measurement", "GrenzwertMs", 150,
            "From how many milliseconds per frame a stutter is logged. Allowed: 50 to 5000.");
        DumpKey = config.Bind("3 - Measurement", "Taste", KeyCode.F10,
            "With Shift held, this key writes a summary to the log (stutters and achievement calls since last time).");
    }

    public float Retry => Mathf.Clamp(RetrySeconds.Value, 1f, 3600f);
    public float HitchSeconds => Mathf.Clamp(HitchMs.Value, 50, 5000) / 1000f;
}

/// <summary>Harmony-Prefix auf alle drei UnlockAchievement-Varianten von GOGStoreServices.</summary>
internal static class AchievementThrottle
{
    // Schlüssel -> Zeitpunkt (unscaled) und Bild des letzten durchgelassenen Aufrufs
    private static readonly Dictionary<string, float> LastTime = new();
    private static readonly Dictionary<string, int> LastFrame = new();

    // Zähler für die Messung
    internal static int PassedThisFrame, BlockedThisFrame;
    internal static long PassedTotal, BlockedTotal;
    internal static readonly Dictionary<string, long> BlockedByKey = new();

    public static void Install(string harmonyId)
    {
        int patched = 0;
        try
        {
            var h = new Harmony(harmonyId);
            var type = typeof(Core.GOGStoreServices);
            foreach (var m in AccessTools.GetDeclaredMethods(type))
            {
                if (m.Name != "UnlockAchievement") continue;
                var ps = m.GetParameters();
                if (ps.Length != 1) continue;
                string prefix = ps[0].ParameterType == typeof(string) ? nameof(PrefixString)
                              : ps[0].ParameterType == typeof(int) ? nameof(PrefixInt)
                              : ps[0].ParameterType.IsEnum ? nameof(PrefixEnum)
                              : null;
                if (prefix == null) continue;
                h.Patch(m, prefix: new HarmonyMethod(typeof(AchievementThrottle), prefix));
                patched++;
            }
            Plugin.Logger.LogInfo($"Achievement brake active ({patched} of 3 variants of UnlockAchievement intercepted).");
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Achievement brake could not be installed: " + e); }
    }

    public static bool PrefixString(string key) => Allow(key ?? "");
    public static bool PrefixInt(int id) => Allow("ACHIEV_" + id);
    public static bool PrefixEnum(Achievements.AchievementId achievementId) => Allow("ACHIEV_" + (int)achievementId);

    private static bool Allow(string key)
    {
        try
        {
            float now = Time.unscaledTime;
            int frame = Time.frameCount;
            if (LastTime.TryGetValue(key, out float last))
            {
                // Im selben Bild durchlassen: eine Variante ruft vielleicht intern die andere auf.
                bool sameFrame = LastFrame.TryGetValue(key, out int lf) && lf == frame;
                if (!sameFrame && now - last < Plugin.Settings.Retry)
                {
                    BlockedThisFrame++;
                    BlockedTotal++;
                    BlockedByKey.TryGetValue(key, out long n);
                    BlockedByKey[key] = n + 1;
                    return false;
                }
                if (sameFrame) return true;
            }
            LastTime[key] = now;
            LastFrame[key] = frame;
            PassedThisFrame++;
            PassedTotal++;
            return true;
        }
        catch
        {
            return true; // im Zweifel nie etwas kaputt machen
        }
    }
}

/// <summary>Misst Ruckler und schreibt sie ins Log. Shift+F10 schreibt eine Zusammenfassung.</summary>
public class HitchWatcher : MonoBehaviour
{
    private int _hitches;
    private float _worst;
    private readonly List<string> _recent = new();

    private void Update()
    {
        var s = Plugin.Settings;
        float dt = Time.unscaledDeltaTime;

        // Ruckler im vorherigen Bild? Die Zähler gehören zum Bild, das gerade zu Ende ging.
        if (dt >= s.HitchSeconds && Time.frameCount > 10)
        {
            _hitches++;
            if (dt > _worst) _worst = dt;
            string line = $"Stutter: {dt * 1000f:0} ms (achievement calls in this frame: {AchievementThrottle.PassedThisFrame} passed, {AchievementThrottle.BlockedThisFrame} dropped)";
            _recent.Add(line);
            if (_recent.Count > 20) _recent.RemoveAt(0);
            if (s.LogHitches.Value) Plugin.Logger.LogInfo(line);
        }
        AchievementThrottle.PassedThisFrame = 0;
        AchievementThrottle.BlockedThisFrame = 0;

        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (shift && Input.GetKeyDown(s.DumpKey.Value)) Dump();
    }

    private void Dump()
    {
        var L = Plugin.Logger;
        L.LogInfo($"StutterFix summary: {_hitches} stutters since last time, worst {_worst * 1000f:0} ms. " +
                  $"Achievement calls total: {AchievementThrottle.PassedTotal} passed, {AchievementThrottle.BlockedTotal} dropped.");
        foreach (var kv in AchievementThrottle.BlockedByKey)
            L.LogInfo($"  dropped {kv.Key}: {kv.Value}x");
        foreach (var r in _recent) L.LogInfo("  " + r);
        _hitches = 0;
        _worst = 0;
        _recent.Clear();
    }
}
