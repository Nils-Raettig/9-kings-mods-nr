using System;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Blick auf die belegten und freien Felder, während der Erweiterungsmodus offen ist. In bestimmten Jahren öffnet
/// das Spiel diesen Modus von selbst und lässt ihn erst nach dem Freischalten wieder los. Der Überblick stellt für
/// diese Zeit die normale Feldansicht her und verhindert, dass ein Klick dabei versehentlich ein Feld freischaltet.
/// </summary>
internal static class Feldueberblick
{
    private static Rect _knopf;
    private static float _gezeichnet = -10f;

    /// <summary>true = der Überblick ist eingeschaltet.</summary>
    public static bool An { get; private set; }

    // Nur solange der Knopf zu sehen ist, dürfen Klicks abgefangen werden: Sonst käme man aus dem Überblick nicht heraus.
    private static bool Sichtbar => Time.realtimeSinceStartup - _gezeichnet < 0.5f;

    public static bool MausAufKnopf
    {
        get
        {
            var m = Input.mousePosition;
            return Sichtbar && _knopf.Contains(new Vector2(m.x, Screen.height - m.y));
        }
    }

    public static void Patchen(string harmonyId)
    {
        try
        {
            var klick = AccessTools.Method(typeof(KingdomArea), "MouseDown") ?? throw new MissingMethodException("KingdomArea.MouseDown");
            new Harmony(harmonyId + ".ueberblick").Patch(klick, prefix: new HarmonyMethod(typeof(Feldueberblick), nameof(VorKlick)));
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Klicks auf Felder lassen sich im Feldüberblick nicht abfangen: " + e.Message);
        }
    }

    private static bool VorKlick() => !(Sichtbar && (An || MausAufKnopf));

    /// <summary>Lage des Knopfs in diesem Bild merken (GUI-Koordinaten).</summary>
    public static void Gezeichnet(Rect knopf)
    {
        _knopf = knopf;
        _gezeichnet = Time.realtimeSinceStartup;
    }

    /// <summary>Überblick ein- oder ausschalten.</summary>
    /// <param name="erweitern">true = der Erweiterungsmodus läuft noch, seine Ansicht muss beim Ausschalten zurückkommen.</param>
    public static void Setzen(bool an, bool erweitern)
    {
        if (An == an) return;
        An = an;
        if (erweitern) FelderUmstellen(!an);
        Plugin.Logger.LogInfo("Feldüberblick beim Freischalten: " + (an ? "an" : "aus"));
    }

    /// <summary>
    /// Dieselbe Umstellung, die das Spiel beim Öffnen und Schließen des Modus an jedem Feld vornimmt (Deckkraft und
    /// Kaufsymbole). Der Modus selbst bleibt dabei unverändert offen.
    /// </summary>
    private static void FelderUmstellen(bool erweitern)
    {
        try
        {
            var felder = KingdomAreaManager.areas;
            if (felder == null) return;
            for (int i = 0; i < felder.Length; i++)
            {
                var feld = felder[i];
                if (feld != null && feld.gameObject.activeInHierarchy) feld.OnSwitchConstructionMode(erweitern);
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Feldansicht konnte nicht umgestellt werden: " + e.Message);
        }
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

    /// <summary>Auge als weiße Textur zum Einfärben: mandelförmiger Umriss mit Iris und Lichtpunkt.</summary>
    public static Texture2D AugeErzeugen(int w, int h)
    {
        var pixel = new Color32[w * h];
        const int ss = 4;
        // Der Umriss ist die Schnittfläche zweier Kreise, deren Mittelpunkte unter und über dem Auge liegen.
        float a = w * 0.48f, b = h * 0.44f;
        float radius = (a * a + b * b) / (2f * b), versatz = radius - b;
        float rand = h * 0.11f, iris = h * 0.25f, licht = h * 0.085f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int treffer = 0;
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
            {
                float px = x + (sx + 0.5f) / ss - w / 2f, py = y + (sy + 0.5f) / ss - h / 2f;
                float aussen = Mathf.Max(Laenge(px, py + versatz), Laenge(px, py - versatz));
                if (aussen > radius) continue;
                bool umriss = aussen > radius - rand;
                bool pupille = Laenge(px, py) <= iris && Laenge(px - iris * 0.4f, py - iris * 0.4f) > licht;
                if (umriss || pupille) treffer++;
            }
            pixel[y * w + x] = new Color32(255, 255, 255, (byte)(255 * treffer / (ss * ss)));
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(pixel);
        tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }

    private static float Laenge(float x, float y) => Mathf.Sqrt(x * x + y * y);
}
