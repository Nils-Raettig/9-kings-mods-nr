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
    public const string Name = "9 Kings Kartenverlauf";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger;

    public override void Load()
    {
        Logger = Log;
        var eigener = Config.Bind("1 - Verlauf", "Ordner", "",
            "Ordner für den Verlauf. Leer = Unterordner 'Kartenverlauf' im genutzten Spielstand-Ordner (Standard: AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf).");
        var dazwischen = Config.Bind("1 - Verlauf", "AenderungenDazwischen", true,
            "true = die Tabelle enthält auch, was sich zwischen den Karten geändert hat, z.B. durch Gebäude vor dem Kampf. In den Rohdaten steht es immer.");
        try
        {
            string ordner = string.IsNullOrWhiteSpace(eigener.Value) ? Path.Combine(SpielstandOrdner(), "Kartenverlauf") : eigener.Value.Trim();
            var tabelle = new Tabelle(ordner, dazwischen.Value, () => Spielsprache.Deutsch,
                m => Log.LogWarning("Tabelle nicht beschreibbar, wird beim nächsten Eintrag nachgeholt: " + m));
            Erfassung.Starten(new Mitschreiber(Path.Combine(ordner, "Rohdaten"), tabelle.Schreiben));
            AddComponent<Taktgeber>();
            Log.LogInfo($"{Name} {Version} geladen. Ordner: {ordner}");
        }
        catch (Exception e) { Log.LogError("Der Kartenverlauf konnte nicht starten: " + e); }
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
