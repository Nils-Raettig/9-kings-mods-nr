using System;
using GameplayInterface;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Misst die Spalte mit den erhaltenen Erlassen am linken Bildschirmrand, damit die Knöpfe der Mod rechts daneben
/// stehen. Das Spiel ordnet alle Erlasse in einer Spalte an und rückt sie bei vielen enger zusammen.
/// </summary>
internal static class Erlassspalte
{
    private const float Pause = 0.5f; // Sekunden zwischen zwei Messungen

    private static readonly Il2CppStructArray<Vector3> _ecken = new(4);
    private static float _naechste;
    private static Rect _spalte; // GUI-Koordinaten, Breite 0 = keine Erlasse
    private static Vector2 _bildschirm;

    /// <summary>Rechter Rand der Spalte in GUI-Koordinaten, 0 = es gibt noch keine Erlasse.</summary>
    public static float Rechts
    {
        get
        {
            var bildschirm = new Vector2(Screen.width, Screen.height);
            if (bildschirm != _bildschirm)
            {
                _bildschirm = bildschirm;
                _spalte = default;
                _naechste = 0f;
            }
            if (Time.realtimeSinceStartup >= _naechste)
            {
                _naechste = Time.realtimeSinceStartup + Pause;
                try { Messen(); }
                catch (Exception e)
                {
                    _naechste = Time.realtimeSinceStartup + 30f;
                    Plugin.Logger.LogWarning("Lage der Erlasse nicht messbar: " + e.Message);
                }
            }
            return _spalte.width > 0f ? _spalte.xMax : 0f;
        }
    }

    /// <summary>true = die Maus steht auf den Erlassen. Das Spiel öffnet dann rechts daneben die Erklärung.</summary>
    public static bool MausDarauf
    {
        get
        {
            var m = Input.mousePosition;
            return _spalte.width > 0f && _spalte.Contains(new Vector2(m.x, Screen.height - m.y));
        }
    }

    private static void Messen()
    {
        var anzeige = GameplayUI.PolicyShowcase;
        var erlasse = anzeige == null ? null : anzeige.m_Policies;
        if (erlasse == null || erlasse.Count == 0) { _spalte = default; return; }
        // Ausgeblendet oder unter der Maus (vergrößert): letzte Lage behalten, damit die Knöpfe nicht springen.
        if (!anzeige.m_IsVisible || MausDarauf) return;
        var canvas = anzeige.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        float links = float.MaxValue, rechts = float.MinValue, oben = float.MaxValue, unten = float.MinValue;
        for (int i = 0; i < erlasse.Count; i++)
        {
            var erlass = erlasse[i];
            var r = erlass == null || !erlass.gameObject.activeInHierarchy ? null : erlass.transform.TryCast<RectTransform>();
            if (r == null) continue;
            r.GetWorldCorners(_ecken);
            for (int k = 0; k < 4; k++)
            {
                var p = RectTransformUtility.WorldToScreenPoint(cam, _ecken[k]);
                links = Mathf.Min(links, p.x);
                rechts = Mathf.Max(rechts, p.x);
                oben = Mathf.Min(oben, Screen.height - p.y);
                unten = Mathf.Max(unten, Screen.height - p.y);
            }
        }
        if (rechts > 0f && rechts < Screen.width * 0.25f) _spalte = Rect.MinMaxRect(Mathf.Min(links, 0f), oben, rechts, unten);
    }
}
