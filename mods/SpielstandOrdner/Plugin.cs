// 9 Kings – Eigener Spielstand-Ordner
// Alle Versionen von 9 Kings (GOG, Steam, Steam-Demo) speichern standardmäßig im selben Ordner
// %USERPROFILE%\AppData\LocalLow\SadSocket\9Kings. Wünscht der Spieler für eine Version eigene
// Spielstände, legt der GameStar-Mod-Launcher in BepInEx\config die Datei
// nils.ninekings.spielstandordner.txt mit dem Ordnernamen an (z. B. "9Kings Demo").
// Diese Mod biegt dann Application.persistentDataPath auf SadSocket\<Ordnername> um.
// Fehlt die Datei oder ist sie leer, ändert die Mod nichts.
using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace NineKingsSpielstandOrdner
{
    [BepInPlugin("nils.ninekings.spielstandordner", "9 Kings Spielstand-Ordner", "1.0.0")]
    public class Plugin : BasePlugin
    {
        internal new static ManualLogSource Log;
        internal static string Ziel;

        public override void Load()
        {
            Log = base.Log;
            try
            {
                string datei = Path.Combine(Paths.ConfigPath, "nils.ninekings.spielstandordner.txt");
                if (!File.Exists(datei)) { Log.LogInfo("Gemeinsamer Spielstand-Ordner (Standard)."); return; }
                string name = File.ReadAllText(datei).Trim();
                if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    Log.LogInfo("Gemeinsamer Spielstand-Ordner (Standard).");
                    return;
                }
                string lokal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "SadSocket");
                Ziel = Path.Combine(lokal, name).Replace('\\', '/');
                Directory.CreateDirectory(Ziel);
                new Harmony("nils.ninekings.spielstandordner").PatchAll(typeof(Plugin));
                Log.LogInfo("Eigener Spielstand-Ordner: " + Ziel + " (geprüft: " + UnityEngine.Application.persistentDataPath + ")");
            }
            catch (Exception e) { Log.LogError("Spielstand-Ordner: " + e); }
        }

        [HarmonyPatch(typeof(UnityEngine.Application), nameof(UnityEngine.Application.persistentDataPath), MethodType.Getter)]
        [HarmonyPrefix]
        private static bool PfadUmleiten(ref string __result)
        {
            if (string.IsNullOrEmpty(Ziel)) return true;
            __result = Ziel;
            return false;
        }
    }
}
