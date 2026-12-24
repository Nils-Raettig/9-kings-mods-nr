using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace NineKingsKartenverlauf;

/// <summary>
/// Schreibt zu jeder gespielten Karte und jedem Erlass Jahr, Zielfeld und die Werte aller betroffenen Felder davor und danach mit.
/// Der Verlauf liegt neben dem Spielstand, je Durchgang eine Tabelle für Excel. Der Spielstand selbst bleibt unberührt.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.kartenverlauf";
    public const string Name = "9 Kings Card History";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;

    public override void Load()
    {
        Logger = Log;
        var eigener = Config.Bind("1 - History", "Ordner", "",
            "Folder for the history. Empty = subfolder 'Kartenverlauf' in the save folder in use (default: AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf).");
        var dazwischen = Config.Bind("1 - History", "AenderungenDazwischen", true,
            "true = the table also contains what changed between the cards, e.g. through buildings before the battle. The raw data always contains it.");
        try
        {
            string ordner = string.IsNullOrWhiteSpace(eigener.Value) ? Path.Combine(SpielstandOrdner(), "Kartenverlauf") : eigener.Value.Trim();
            var tabelle = new Tabelle(ordner, dazwischen.Value, () => Spielsprache.Deutsch,
                m => Log.LogWarning("Table not writable, will be caught up with the next entry: " + m));
            Erfassung.Starten(new Mitschreiber(Path.Combine(ordner, "Rohdaten"), tabelle.Schreiben));
            AddComponent<Taktgeber>();
            Log.LogInfo($"{Name} {Version} loaded. Folder: {ordner}");
        }
        catch (Exception e) { Log.LogError("The card history could not start: " + e); }
    }

    // Die Mod "Spielstand-Ordner" leitet persistentDataPath vielleicht erst nach dieser Mod um, deshalb ihre Einstellung direkt lesen.
    private static string SpielstandOrdner()
    {
        string standard = Application.persistentDataPath;
        string datei = Path.Combine(Paths.ConfigPath, "nils.ninekings.spielstandordner.txt");
        string name = File.Exists(datei) ? File.ReadAllText(datei).Trim() : "";
        return name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            ? standard : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(standard)), name);
    }
}

/// <summary>Ruft die Erfassung in jedem Bild auf.</summary>
public class Taktgeber : MonoBehaviour
{
    public Taktgeber(IntPtr zeiger) : base(zeiger) { }

    private void Update() => Erfassung.Update();
}
