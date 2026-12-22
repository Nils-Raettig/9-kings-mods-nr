using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace NineKingsSpeedMod;

/// <summary>
/// Hält die Markierung der Felder, die ein Segen betrifft, länger sichtbar, wenn die Felder-Stufe beschleunigt ist.
///
/// Das Spiel zeigt die betroffenen Felder mit Cataclysm.ShowTerrains() und blendet sie nach einer kurzen
/// Wartezeit in Spielzeit mit HideTerrains() wieder aus. Bei 20x ist diese Wartezeit auch 20x kürzer.
/// Die Mod misst, wie lange die Markierung in echter Zeit zu sehen war, und verschiebt das Ausblenden so,
/// dass sie ungefähr so lange sichtbar bleibt wie bei 1x (höchstens MaxSekunden).
/// </summary>
internal static class SegenMarkierung
{
    public static ConfigEntry<bool> Aktiv;
    public static ConfigEntry<float> MaxSekunden;

    // Nur kurze, vom Spiel automatisch abgespielte Markierungen verlängern. Was länger sichtbar war
    // (z. B. Vorschau beim Darüberfahren mit der Maus), bleibt unverändert.
    private const float NurBisSekunden = 2f;

    private static readonly Dictionary<IntPtr, float> _gezeigtSeit = new();
    private static readonly Dictionary<IntPtr, Ausstehend> _ausstehend = new();
    private static readonly List<IntPtr> _faellig = new();
    private static bool _eigenerAufruf;

    private struct Ausstehend
    {
        public Cataclysms.Cataclysm Segen;
        public float Zeitpunkt;
    }

    public static void Binden(ConfigFile cfg)
    {
        Aktiv = cfg.Bind("4 - Darstellung", "SegenMarkierungVerlaengern", true,
            "true = nach der Wahl eines Segens bleibt die Markierung der betroffenen Felder bei beschleunigter Felder-Stufe so lange sichtbar wie bei normalem Tempo.");
        MaxSekunden = cfg.Bind("4 - Darstellung", "SegenMarkierungMaxSekunden", 4f,
            "Höchstens so viele echte Sekunden bleibt die Segen-Markierung sichtbar.");
    }

    public static void Patchen(string harmonyId)
    {
        var h = new Harmony(harmonyId + ".segen");
        int anzahl = 0;
        foreach (var typ in new[] { typeof(Cataclysms.Cataclysm), typeof(Cataclysms.Cornucopia), typeof(Cataclysms.Reclamation) })
        {
            try
            {
                var zeigen = AccessTools.Method(typ, "ShowTerrains");
                var ausblenden = AccessTools.Method(typ, "HideTerrains");
                if (zeigen != null && zeigen.DeclaringType == typ)
                {
                    h.Patch(zeigen, postfix: new HarmonyMethod(typeof(SegenMarkierung), nameof(NachZeigen)));
                    anzahl++;
                }
                if (ausblenden != null && ausblenden.DeclaringType == typ)
                {
                    h.Patch(ausblenden, prefix: new HarmonyMethod(typeof(SegenMarkierung), nameof(VorAusblenden)));
                    anzahl++;
                }
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Segen-Markierung: " + typ.Name + " nicht abgefangen: " + e.Message);
            }
        }
        Plugin.Logger.LogInfo("Segen-Markierung: " + anzahl + " Stellen abgefangen.");
    }

    private static void NachZeigen(Cataclysms.Cataclysm __instance)
    {
        try
        {
            var p = __instance.Pointer;
            _gezeigtSeit[p] = Time.realtimeSinceStartup;
            _ausstehend.Remove(p); // neu gezeigt: das alte, verschobene Ausblenden entfällt
        }
        catch { }
    }

    private static bool VorAusblenden(Cataclysms.Cataclysm __instance)
    {
        if (_eigenerAufruf) return true;
        try
        {
            if (Aktiv == null || !Aktiv.Value) return true;
            var ctrl = SpeedController.Instance;
            if (ctrl == null || ctrl.InCombat) return true;
            float faktor = ctrl.ActiveEffectFactor;
            if (faktor <= 1.01f) return true;

            var p = __instance.Pointer;
            if (!_gezeigtSeit.TryGetValue(p, out float seit)) return true;
            float jetzt = Time.realtimeSinceStartup;
            float gezeigt = jetzt - seit;
            if (gezeigt > NurBisSekunden) return true;

            float ziel = Mathf.Min(gezeigt * faktor, Mathf.Max(0.5f, MaxSekunden.Value));
            float noch = ziel - gezeigt;
            if (noch < 0.05f) return true;

            _ausstehend[p] = new Ausstehend { Segen = __instance, Zeitpunkt = jetzt + noch };
            return false; // jetzt noch nicht ausblenden
        }
        catch
        {
            return true;
        }
    }

    /// <summary>Jedes Bild aufrufen: blendet verschobene Markierungen aus, wenn ihre Zeit um ist.</summary>
    public static void Tick(bool imKampf)
    {
        if (_ausstehend.Count == 0) return;
        float jetzt = Time.realtimeSinceStartup;
        _faellig.Clear();
        foreach (var kv in _ausstehend)
            if (imKampf || jetzt >= kv.Value.Zeitpunkt) _faellig.Add(kv.Key);

        foreach (var p in _faellig)
        {
            var a = _ausstehend[p];
            _ausstehend.Remove(p);
            _gezeigtSeit.Remove(p);
            try
            {
                _eigenerAufruf = true;
                if (a.Segen != null && !a.Segen.WasCollected) a.Segen.HideTerrains();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Segen-Markierung konnte nicht ausgeblendet werden: " + e.Message);
            }
            finally
            {
                _eigenerAufruf = false;
            }
        }
    }
}
