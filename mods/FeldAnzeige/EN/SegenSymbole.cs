using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Färbt Goldmünze und Brunnen in ihrer eigenen Form ein, solange ein Segen für sie aussteht.
///
/// Dafür liegen Kopien der Spielgrafik direkt über dem Original, gezeichnet mit einem Shader, der nur die
/// Deckkraft des Bildes übernimmt und es einfarbig füllt. Sie hängen als Kinder am Original und folgen ihm
/// dadurch von selbst (Bewegung, Größe, Auflösung). Am Original wird nichts verändert.
/// </summary>
internal class SymbolMarks
{
    private const float FillAlpha = 0.5f;
    private const float LineAlpha = 1f;
    private const float CoinLine = 0.06f; // Dicke der Kontur im Verhältnis zur Münze

    private Material _fill, _line;
    private bool _materialsReady;
    private Color _color;

    // Münze: Kontur aus versetzten Kopien, darüber das Original noch einmal, darüber die Füllung
    private GameObject _coinRoot;
    private IntPtr _coinParent;
    private readonly List<Image> _coinParts = new();

    // Brunnen: Füllung in Brunnenform und die Kontur, die das Spiel selbst für den Brunnen mitbringt
    private GameObject _pitRoot, _pitLineRoot;
    private IntPtr _pitParent;
    private SpriteRenderer _pitFill;

    private bool _errorLogged;

    public void Update(bool gold, bool pit, Color color)
    {
        try
        {
            if (gold || pit) EnsureMaterials(color);
            UpdateCoin(gold);
            UpdatePit(pit);
        }
        catch (Exception e)
        {
            if (_errorLogged) return;
            _errorLogged = true;
            Plugin.Logger.LogWarning($"Symbol des Segens nicht markierbar: {e}");
        }
    }

    // ---------- Münze ----------

    private void UpdateCoin(bool show)
    {
        Image coin = null;
        if (show)
        {
            var text = GameplayInterface.GameplayUI.PlacingView?.m_CoinText;
            // Der Text hängt unter dem Münzbild.
            var parent = text == null ? null : text.transform.parent;
            if (parent != null) coin = parent.GetComponent(Il2CppType.Of<Image>())?.TryCast<Image>();
        }
        if (coin == null || coin.sprite == null) { SetActive(_coinRoot, false); return; }

        if (_coinRoot == null || _coinParent != coin.Pointer) BuildCoin(coin);
        foreach (var part in _coinParts)
            if (part.sprite != coin.sprite) part.sprite = coin.sprite;
        SetActive(_coinRoot, true);
    }

    private void BuildCoin(Image coin)
    {
        if (_coinRoot != null) UnityEngine.Object.Destroy(_coinRoot);
        _coinParts.Clear();
        _coinParent = coin.Pointer;
        _coinRoot = new GameObject("Segen_Muenze");
        var root = _coinRoot.AddComponent(Il2CppType.Of<RectTransform>()).Cast<RectTransform>();
        root.SetParent(coin.transform, false);
        Stretch(root, Vector2.zero);

        var size = coin.rectTransform.rect;
        float d = Mathf.Max(1f, CoinLine * Mathf.Min(size.width, size.height));
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
            if (x != 0 || y != 0) AddCoinPart(root, coin, new Vector2(x * d, y * d), _line);
        AddCoinPart(root, coin, Vector2.zero, null); // das Original selbst, sonst läge die Kontur darüber
        AddCoinPart(root, coin, Vector2.zero, _fill);
    }

    private void AddCoinPart(RectTransform root, Image coin, Vector2 offset, Material material)
    {
        var go = new GameObject("Teil");
        var img = go.AddComponent(Il2CppType.Of<Image>()).Cast<Image>();
        img.rectTransform.SetParent(root, false);
        Stretch(img.rectTransform, offset);
        img.sprite = coin.sprite;
        img.type = coin.type;
        img.preserveAspect = coin.preserveAspect;
        img.raycastTarget = false; // Mausklicks gehen weiter ans Spiel
        if (material != null) img.material = material;
        else img.color = coin.color;
        _coinParts.Add(img);
    }

    private static void Stretch(RectTransform t, Vector2 offset)
    {
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.offsetMin = offset;
        t.offsetMax = offset;
    }

    // ---------- Brunnen ----------

    private void UpdatePit(bool show)
    {
        var pit = show ? Core.ThePit.Instance : null;
        var r = pit == null ? null : pit.m_Renderer;
        if (r == null || !r.enabled || r.sprite == null)
        {
            SetActive(_pitRoot, false);
            SetActive(_pitLineRoot, false);
            return;
        }

        if (_pitRoot == null || _pitParent != pit.Pointer) BuildPit(pit, r);
        if (_pitFill.sprite != r.sprite) _pitFill.sprite = r.sprite;
        SetActive(_pitRoot, true);
        SetActive(_pitLineRoot, true);
    }

    private void BuildPit(Core.ThePit pit, SpriteRenderer r)
    {
        if (_pitRoot != null) UnityEngine.Object.Destroy(_pitRoot);
        if (_pitLineRoot != null) UnityEngine.Object.Destroy(_pitLineRoot);
        _pitLineRoot = null;
        _pitParent = pit.Pointer;
        _pitFill = AddPitPart("Segen_Brunnen", r, r, r.transform, _fill);
        _pitRoot = _pitFill.gameObject;

        var outline = pit.m_OutlineObject;
        var line = outline == null ? null : outline.GetComponent(Il2CppType.Of<SpriteRenderer>())?.TryCast<SpriteRenderer>();
        if (line == null || line.sprite == null) return;
        // Das Spiel blendet seine Kontur nur beim Überfahren ein, deshalb eine eigene Kopie an derselben Stelle.
        var copy = AddPitPart("Segen_Brunnen_Kontur", line, r, line.transform.parent, _line);
        copy.transform.localPosition = line.transform.localPosition;
        copy.transform.localRotation = line.transform.localRotation;
        copy.transform.localScale = line.transform.localScale;
        _pitLineRoot = copy.gameObject;
    }

    private static SpriteRenderer AddPitPart(string name, SpriteRenderer shape, SpriteRenderer pit, Transform parent, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent(Il2CppType.Of<SpriteRenderer>()).Cast<SpriteRenderer>();
        sr.sprite = shape.sprite;
        sr.flipX = shape.flipX;
        sr.flipY = shape.flipY;
        sr.sortingLayerID = pit.sortingLayerID;
        sr.sortingOrder = pit.sortingOrder + 1; // direkt über dem Brunnen, unter allem anderen
        sr.sharedMaterial = material;
        return sr;
    }

    // ---------- Material ----------

    private void EnsureMaterials(Color color)
    {
        color.a = 1f;
        if (_materialsReady && _fill != null && _line != null)
        {
            if (color != _color) SetColors(color);
            return;
        }
        var shader = FlatShader();
        _fill = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        _line = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        SetColors(color);
        _materialsReady = true;
    }

    private void SetColors(Color color)
    {
        _color = color;
        _fill.SetColor("_Color", new Color(color.r, color.g, color.b, FillAlpha));
        _line.SetColor("_Color", new Color(color.r, color.g, color.b, LineAlpha));
    }

    /// <summary>
    /// Der Schrift-Shader von Unity füllt eine Form einfarbig und nimmt vom Bild nur die Deckkraft. Jede
    /// normale Schrift bringt ihn mit, falls er unter seinem Namen nicht zu finden ist.
    /// </summary>
    private static Shader FlatShader()
    {
        const string name = "GUI/Text Shader";
        var shader = Shader.Find(name);
        if (shader != null) return shader;
        var fonts = Resources.FindObjectsOfTypeAll(Il2CppType.Of<Font>());
        for (int i = 0; fonts != null && i < fonts.Length; i++)
        {
            var m = fonts[i].TryCast<Font>()?.material;
            if (m != null && m.shader != null && m.shader.name == name) return m.shader;
        }
        Plugin.Logger.LogWarning("Shader für einfarbige Symbole nicht gefunden, Münze und Brunnen werden nur eingefärbt.");
        return Shader.Find("Sprites/Default");
    }

    private static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
