using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsSpeedMod;

/// <summary>Kurzer Hinweis oben in der Mitte, damit klar ist, dass ein Kampf stattfand und wie er ausging.</summary>
internal static class KampfHinweis
{
    private static GameObject _wurzel;
    private static TMP_Text _text;
    private static CanvasGroup _sichtbarkeit;
    private static float _bis;
    private static Vector2 _bildschirm;

    /// <param name="sekunden">Anzeigedauer in echten Sekunden, 0 = bis zum nächsten Hinweis.</param>
    public static void Zeigen(string text, float sekunden)
    {
        try
        {
            var bildschirm = new Vector2(Screen.width, Screen.height);
            if (_wurzel != null && bildschirm != _bildschirm) Entfernen();
            _bildschirm = bildschirm;
            if (_wurzel == null || _wurzel.WasCollected) Bauen();
            _text.text = text;
            _bis = sekunden > 0f ? Time.realtimeSinceStartup + sekunden : float.MaxValue;
            _wurzel.SetActive(true);
        }
        catch (Exception e)
        {
            _wurzel = null;
            Plugin.Logger.LogWarning("Hinweis zum Kampf konnte nicht angezeigt werden: " + e.Message);
        }
    }

    /// <summary>Gibt den Blick auf die Maus-Over-Texte des Spiels frei.</summary>
    public static void Platzmachen()
    {
        if (_wurzel != null && !_wurzel.WasCollected) Spieltexte.Platzmachen(_sichtbarkeit, bedienbar: false);
    }

    public static void Ausblenden() => _bis = 0f;

    public static void Tick()
    {
        if (_wurzel == null) return;
        if (Time.realtimeSinceStartup < _bis)
        {
            // Auflösung geändert, während der Hinweis steht: in passender Größe neu bauen.
            if (_text != null && (Screen.width != (int)_bildschirm.x || Screen.height != (int)_bildschirm.y))
                Zeigen(_text.text, _bis == float.MaxValue ? 0f : _bis - Time.realtimeSinceStartup);
            return;
        }
        // Neu bauen, wenn der nächste Hinweis kommt: Schrift und Sprache können sich bis dahin ändern.
        Entfernen();
    }

    private static void Entfernen()
    {
        try { if (!_wurzel.WasCollected) UnityEngine.Object.Destroy(_wurzel); } catch { }
        _wurzel = null;
        _text = null;
        _sichtbarkeit = null;
    }

    private static void Bauen()
    {
        var wurzel = new GameObject("NineKingsSpeedMod_Hinweis");
        UnityEngine.Object.DontDestroyOnLoad(wurzel);
        var canvas = wurzel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

        float groesse = Schrift.Px(20f);
        int rand = Mathf.RoundToInt(groesse * 0.4f);
        var feld = SpeedPanel.CreateBox(wurzel, "Feld", SpeedPanel.PlateColor, rand);
        _sichtbarkeit = feld.AddComponent<CanvasGroup>();
        var rt = feld.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        // Direkt unter der Jahresanzeige des Spiels: Hier verdeckt der Hinweis höchstens die obere Spitze des Spielfelds.
        rt.anchoredPosition = new Vector2(0f, -Screen.height * 0.113f);
        var fitter = feld.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _text = SpeedPanel.CreateText(feld, "Text", "", SpeedPanel.Reference, groesse, raycast: false);
        SpeedPanel.SchriftSetzen(_text);
        _text.color = SpeedPanel.ActiveColor;
        _wurzel = wurzel;
    }
}
