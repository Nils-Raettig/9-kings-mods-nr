using System;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Blick auf die Handkarten, während der Erweiterungsmodus offen ist. In bestimmten Jahren öffnet das Spiel diesen
/// Modus von selbst, blendet die Hand aus und lässt ihn erst nach dem Freischalten wieder los. Solange die Karten zu
/// sehen sind, lassen sie sich nicht ausspielen, und ein Klick auf ein Feld blendet sie nur wieder aus.
/// </summary>
internal static class Handkartenblick
{
    // Das Spiel wertet denselben Klick je nach Bild kurz nach der Schaltfläche aus.
    private const float Nachlauf = 0.3f;

    private static Rect _knopf;
    private static float _gezeichnet = -10f, _umgeschaltet = -10f;
    private static bool _gesperrt; // die Klicks lassen sich abfangen, sonst gibt es die Schaltfläche nicht

    /// <summary>true = die Handkarten sind eingeblendet.</summary>
    public static bool An { get; private set; }

    private static bool GeradeUmgeschaltet => Time.realtimeSinceStartup - _umgeschaltet < Nachlauf;

    public static bool MausAufKnopf
    {
        get
        {
            var m = Input.mousePosition;
            return Time.realtimeSinceStartup - _gezeichnet < 0.5f && _knopf.Contains(new Vector2(m.x, Screen.height - m.y));
        }
    }

    /// <summary>Schaltfläche anbieten: nur, wenn Karten auf der Hand sind.</summary>
    public static bool Moeglich
    {
        get
        {
            if (!_gesperrt) return false;
            try
            {
                var karten = GameplayUI.HandCards?.m_Cards;
                return karten != null && karten.Count > 0;
            }
            catch { return false; }
        }
    }

    public static void Patchen(string harmonyId)
    {
        try
        {
            var harmony = new Harmony(harmonyId + ".handkarten");
            Abfangen(harmony, typeof(KingdomArea), "MouseDown", nameof(VorFeldklick));
            foreach (var name in new[] { "OnPointerDown", "OnPointerClick", "OnSubmit", "ControllerInteract" })
                Abfangen(harmony, typeof(Cards.HandCard), name, nameof(VorKartenklick));
            _gesperrt = true;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Kein Blick auf die Handkarten beim Freischalten, Klicks lassen sich nicht abfangen: " + e.Message);
        }
    }

    private static void Abfangen(Harmony harmony, Type typ, string name, string prefix)
    {
        var methode = AccessTools.DeclaredMethod(typ, name) ?? throw new MissingMethodException(typ.Name + "." + name);
        harmony.Patch(methode, prefix: new HarmonyMethod(typeof(Handkartenblick), prefix));
    }

    private static bool VorFeldklick()
    {
        if (MausAufKnopf || GeradeUmgeschaltet) return false;
        if (!An) return true;
        Setzen(false, true);
        return false;
    }

    private static bool VorKartenklick() => !(An || MausAufKnopf || GeradeUmgeschaltet);

    /// <summary>Lage der Schaltfläche in diesem Bild merken (GUI-Koordinaten).</summary>
    public static void Gezeichnet(Rect knopf)
    {
        _knopf = knopf;
        _gezeichnet = Time.realtimeSinceStartup;
    }

    public static void NichtGezeichnet() => _gezeichnet = -10f;

    /// <summary>Handkarten ein- oder ausblenden.</summary>
    /// <param name="erweitern">true = der Erweiterungsmodus läuft noch. Danach zeigt das Spiel die Hand selbst wieder.</param>
    public static void Setzen(bool an, bool erweitern)
    {
        if (An == an) return;
        if (erweitern)
        {
            try
            {
                var hand = GameplayUI.HandCards;
                if (hand == null) return;
                if (an) hand.Show();
                else hand.Hide();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Handkarten lassen sich nicht umschalten: " + e.Message);
                if (an) return;
            }
            _umgeschaltet = Time.realtimeSinceStartup;
        }
        An = an;
        Plugin.Logger.LogInfo("Handkarten beim Freischalten: " + (an ? "an" : "aus"));
    }

    private static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> _ecken;

    /// <summary>
    /// Oberkante des Titels am unteren Bildrand, den das Spiel im Erweiterungsmodus zeigt (GUI-Koordinaten).
    /// </summary>
    public static float TitelOben(Camera cam)
    {
        float ersatz = Screen.height * 0.905f; // Höhe des Titels im Spiel: 135 von 1440
        try
        {
            var titel = GameplayUI.ConstructionView?.m_ConstructionModeTitle;
            if (titel == null || titel.canvas == null) return ersatz;
            var canvas = titel.canvas.rootCanvas;
            _ecken ??= new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            titel.rectTransform.GetWorldCorners(_ecken);
            var c = canvas.worldCamera != null ? canvas.worldCamera : cam;
            Vector3 p = canvas.renderMode == RenderMode.ScreenSpaceOverlay || c == null ? _ecken[1] : c.WorldToScreenPoint(_ecken[1]);
            float y = Screen.height - p.y;
            return y > Screen.height * 0.7f && y < Screen.height ? y : ersatz;
        }
        catch { return ersatz; }
    }
}
