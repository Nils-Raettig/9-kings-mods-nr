using System;
using GameplayInterface;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Findet die Tempo-Schalter oben rechts, damit ein Knopf dieser Mod darunter stehen kann: die Reihen der Speed-Mod,
/// ohne diese Mod die Tempo-Knöpfe des Spiels.
/// </summary>
internal static class TempoSchalter
{
    private const string SpeedMod = "NineKingsSpeedMod_Buttons"; // Objektnamen aus der Speed-Mod
    private const string SpeedModErklaerung = "Erklaerung";
    private const float Pause = 0.25f; // Sekunden zwischen zwei Messungen

    private static readonly Il2CppStructArray<Vector3> _ecken = new(4);
    private static float _naechste;
    private static Vector2 _unten;
    private static Vector2 _bildschirm;

    /// <summary>true = die Speed-Mod zeigt unter ihren Reihen gerade eine Erklärung an.</summary>
    public static bool ErklaerungOffen { get; private set; }

    /// <summary>Rechte untere Ecke der Tempo-Schalter (GUI-Koordinaten). Sind sie ausgeblendet, gilt die letzte Lage.</summary>
    public static Vector2 UntenRechts()
    {
        var bildschirm = new Vector2(Screen.width, Screen.height);
        if (bildschirm != _bildschirm)
        {
            _bildschirm = bildschirm;
            _unten = new Vector2(bildschirm.x * 0.988f, bildschirm.y * 0.1f);
            _naechste = 0f;
        }
        // Auch die Speed-Mod blendet ihre Reihen aus, wenn sie einen Maus-Over-Text überdecken. So lange gilt die letzte Lage.
        if (Time.realtimeSinceStartup < _naechste || Spieltexte.Offen) return _unten;
        _naechste = Time.realtimeSinceStartup + Pause;
        try { Messen(); }
        catch (Exception e)
        {
            ErklaerungOffen = false;
            _naechste = Time.realtimeSinceStartup + 10f;
            Plugin.Logger.LogWarning("Lage der Tempo-Schalter nicht messbar: " + e.Message);
        }
        return _unten;
    }

    private static void Messen()
    {
        ErklaerungOffen = false;
        var ansicht = GameplayUI.ChangeSpeedView;
        if (ansicht == null) return;
        var canvas = ansicht.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        float rechts = float.MinValue, unten = float.MinValue;
        var reihen = ansicht.transform.Find(SpeedMod);
        if (reihen != null && reihen.gameObject.activeInHierarchy)
        {
            Umfassen(reihen, cam, ref rechts, ref unten);
            var erklaerung = reihen.Find(SpeedModErklaerung);
            ErklaerungOffen = erklaerung != null && erklaerung.gameObject.activeSelf;
        }
        else
        {
            foreach (var knopf in new Component[] { ansicht.m_AutoShootControl, ansicht.m_PauseGameControl, ansicht.m_NormalControl, ansicht.m_FastControl, ansicht.m_SuperFastControl })
                if (knopf != null && knopf.gameObject.activeInHierarchy) Umfassen(knopf.transform, cam, ref rechts, ref unten);
        }
        // Beim Laden stehen die Schalter kurz außerhalb des Bildschirms.
        if (rechts > Screen.width * 0.5f && rechts <= Screen.width * 1.05f && unten > 0f && unten < Screen.height * 0.85f)
            _unten = new Vector2(Mathf.Min(rechts, Screen.width), unten);
    }

    private static void Umfassen(Transform t, Camera cam, ref float rechts, ref float unten)
    {
        var r = t.TryCast<RectTransform>();
        if (r == null) return;
        r.GetWorldCorners(_ecken);
        for (int i = 0; i < 4; i++)
        {
            var p = RectTransformUtility.WorldToScreenPoint(cam, _ecken[i]);
            rechts = Mathf.Max(rechts, p.x);
            unten = Mathf.Max(unten, Screen.height - p.y);
        }
    }
}
