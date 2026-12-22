using System;
using Il2CppInterop.Runtime;
using MainMenuUI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace NineKingsNotebook;

/// <summary>
/// Knopf „Leistung“ im Hauptmenü (über „Beenden“, wie der Statistik-Knopf) und eine Seite mit allen
/// Low-PC-Einstellungen und der Bildschärfe. Änderungen wirken sofort und werden in der .cfg gespeichert.
/// Aussehen wie die Statistik-Mod: Spielschrift TauSans, abgerundete Kästen über GUI.DrawTexture mit Eckenradius.
/// </summary>
internal class LeistungMenu
{
    private static NotebookSettings S => Plugin.Settings;

    private MainMenuUI_Main _menu;
    private GameObject _button;
    private Button _sourceButton;
    private float _nextFind, _nextLabel;
    private bool _open, _wantOpen, _hadRaycasts = true, _buttonFailedLogged;
    private bool _wantOpenPause, _inPause;
    private int _escClosedFrame = -1;
    private readonly PauseMenuButton _pause;

    public LeistungMenu()
    {
        _pause = new PauseMenuButton("NineKingsLeistungPauseBtn", () => S.Knopftext, () => _wantOpenPause = true,
            (m, err) => { if (err) Plugin.Logger.LogError(m); else Plugin.Logger.LogInfo(m); });
        PauseEscGuard.Swallow = () => _open || _escClosedFrame == Time.frameCount;
        PauseEscGuard.CloseOverlay = () => { if (_open) { Close(); _escClosedFrame = Time.frameCount; } };
    }

    private Font _titleFont, _bodyFont;
    private bool _fontsTried;
    private Texture2D _white;
    private GUIStyle _title, _btn, _name, _desc, _value, _small;

    private const float W = 1920f, H = 1080f;
    private static readonly Color PanelBg = new Color(0.055f, 0.075f, 0.085f, 0.97f);
    private static readonly Color RowBg = new Color(1f, 1f, 1f, 0.04f);
    private static readonly Color Mint = new Color(0.47f, 0.80f, 0.64f);
    private static readonly Color TextMain = new Color(0.93f, 0.95f, 0.92f);
    private static readonly Color TextDim = new Color(0.66f, 0.72f, 0.70f);
    private static readonly Color Off = new Color(0.25f, 0.29f, 0.30f);


    // ------------------------------------------------------------------ Update

    public void Update()
    {
        float now = Time.realtimeSinceStartup;
        if (now >= _nextFind)
        {
            _nextFind = now + 0.5f;
            FindMenu();
            if (_menu != null && S.MenuButton.Value) EnsureButton();
        }

        if (_button != null && _sourceButton != null)
        {
            bool active = _sourceButton.gameObject.activeSelf;
            if (_button.activeSelf != active) _button.SetActive(active);
            if (now >= _nextLabel) { _nextLabel = now + 1f; SetLabel(_button, S.Knopftext); }
        }

        _pause.Update(S.PauseButton.Value);

        if (_wantOpen) { _wantOpen = false; Open(false); }
        if (_wantOpenPause) { _wantOpenPause = false; if (_pause.IsOpen) Open(true); }
        if (_open && Input.GetKeyDown(KeyCode.Escape)) { Close(); _escClosedFrame = Time.frameCount; }
        if (_open && !(_inPause ? _pause.IsOpen : InMainMenu())) Close();
        HandleMouse();
    }

    private void FindMenu()
    {
        if (_menu != null)
        {
            try { if (_menu.WasCollected || _menu.gameObject == null) _menu = null; } catch { _menu = null; }
        }
        if (_menu != null) return;
        _button = null;
        _sourceButton = null;
        var arr = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<MainMenuUI_Main>(), FindObjectsSortMode.None);
        if (arr == null || arr.Length == 0) return;
        _menu = arr[0].TryCast<MainMenuUI_Main>();
    }

    private bool InMainMenu()
    {
        if (_menu == null) return false;
        try { return _menu.isActiveAndEnabled; } catch { return false; }
    }

    private void EnsureButton()
    {
        if (_button != null) return;
        try
        {
            var panel = _menu._mainMenuPanel;
            if (panel == null) return;
            var src = panel.optionsBtn ?? panel.extrasBtn;
            if (src == null) return;

            var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent);
            go.name = "NineKingsLeistungBtn";

            // Übersetzungs-Komponenten entfernen, sonst überschreiben sie unseren Text
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string tn = "";
                try { tn = c.GetIl2CppType().Name; } catch { }
                if (tn.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tn.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0)
                    UnityEngine.Object.Destroy(c);
            }

            var btn = go.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener((UnityAction)new Action(() => _wantOpen = true));

            // Direkt über „Beenden“ einreihen; das Layout des Menüs schiebt die anderen Knöpfe (auch „Statistik“) zurecht.
            if (panel.quitBtn != null && panel.quitBtn.transform.parent == src.transform.parent)
                go.transform.SetSiblingIndex(panel.quitBtn.transform.GetSiblingIndex());
            else
                go.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1);

            SetLabel(go, S.Knopftext);
            _button = go;
            _sourceButton = src;
            Plugin.Logger.LogInfo("Knopf '" + S.Knopftext + "' im Hauptmenü eingefügt.");
        }
        catch (Exception e)
        {
            if (!_buttonFailedLogged) { _buttonFailedLogged = true; Plugin.Logger.LogError("Knopf im Hauptmenü konnte nicht eingefügt werden: " + e); }
        }
    }

    private static void SetLabel(GameObject go, string text)
    {
        foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
            if (t != null && t.text != text) t.text = text;
    }

    private void Open(bool inPause)
    {
        if (_open) return;
        TryLoadFonts();
        _open = true;
        _inPause = inPause;
        if (inPause) _pause.BlockClicks(true);
        else try { var cg = _menu?._canvasGroup; if (cg != null) { _hadRaycasts = cg.blocksRaycasts; cg.blocksRaycasts = false; } } catch { }
    }

    private void Close()
    {
        if (!_open) return;
        _open = false;
        _dragKey = null;
        if (_inPause) _pause.BlockClicks(false);
        else try { var cg = _menu?._canvasGroup; if (cg != null) cg.blocksRaycasts = _hadRaycasts; } catch { }
        _inPause = false;
    }

    /// <summary>Holt die Spielschrift (TauSans). Läuft in Update, nicht in OnGUI.</summary>
    private void TryLoadFonts()
    {
        if (_fontsTried) return;
        _fontsTried = true;
        try
        {
            var fontBtn = _button ?? _pause.Button;
            if (fontBtn != null) { try { _titleFont = fontBtn.GetComponentInChildren<TMP_Text>(true)?.font?.sourceFontFile; } catch { } }
            if (_menu != null) { try { _bodyFont = _menu.m_CustomPhrase?.font?.sourceFontFile; } catch { } }
            if (_titleFont == null || _bodyFont == null)
            {
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Font>()))
                {
                    var f = o.TryCast<Font>();
                    if (f == null || f.name.IndexOf("TauSans", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (_titleFont == null) _titleFont = f;
                    if (_bodyFont == null) _bodyFont = f;
                }
            }
            if (_bodyFont == null) _bodyFont = _titleFont;
            if (_titleFont == null) _titleFont = _bodyFont;
            _title = null;
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Spielschrift nicht gefunden: " + e.Message); }
    }

    // ------------------------------------------------------------------ Zeichnen

    private GUIStyle Make(int size, TextAnchor anchor, bool title)
    {
        var st = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, clipping = TextClipping.Clip, richText = false, wordWrap = false };
        var f = title ? _titleFont : _bodyFont;
        if (f != null) st.font = f; else st.fontStyle = title ? FontStyle.Bold : FontStyle.Normal;
        st.normal.textColor = Color.white;
        return st;
    }

    private void Styles()
    {
        if (_white == null) _white = Texture2D.whiteTexture;
        if (_title != null) return;
        // Grundgrößen ein gutes Stück größer als früher (44/24/21/15/19/15), dafür zweispaltiges Layout
        _title = Make(54, TextAnchor.MiddleCenter, true);
        _btn = Make(28, TextAnchor.MiddleLeft, true);
        _name = Make(32, TextAnchor.MiddleLeft, true);
        _desc = Make(23, TextAnchor.UpperLeft, false);
        _desc.wordWrap = true;
        _value = Make(27, TextAnchor.MiddleCenter, true);
        _small = Make(22, TextAnchor.MiddleCenter, false);
    }

    // Klickflächen der letzten gezeichneten Seite (in Bildschirm-Koordinaten, y von oben).
    // Die Maus wird in Update über Input abgefragt, nicht über IMGUI-Ereignisse: Diese kamen im Spiel nicht
    // zuverlässig an (Schalter reagierten nicht, Regler ließen sich nicht ziehen).
    private class Hit { public Rect R; public Action Click; }
    private class SliderHit { public string Key; public Rect Track; public float Min, Max, Step, Value; public Action<float> Set; }
    private readonly System.Collections.Generic.List<Hit> _hits = new();
    private readonly System.Collections.Generic.List<SliderHit> _sliders = new();
    private Rect _panelScreen;
    private float _sc = 1f;
    private string _dragKey;

    private Vector2 MouseGui()
    {
        var m = Input.mousePosition;
        return new Vector2(m.x / _sc, (Screen.height - m.y) / _sc);
    }

    private static void Changed() => NotebookController.Instance?.RequestReapply();

    /// <summary>Mausabfrage, läuft in Update.</summary>
    private void HandleMouse()
    {
        if (!_open) { _dragKey = null; return; }
        var mp = MouseGui();
        if (Input.GetMouseButtonDown(0))
        {
            _dragKey = null;
            foreach (var sl in _sliders)
            {
                var hit = new Rect(sl.Track.x - 14, sl.Track.y - 20, sl.Track.width + 28, sl.Track.height + 40);
                if (hit.Contains(mp)) { _dragKey = sl.Key; break; }
            }
            if (_dragKey == null)
            {
                bool handled = false;
                foreach (var h in _hits)
                    if (h.R.Contains(mp)) { h.Click(); handled = true; break; }
                if (!handled && !_panelScreen.Contains(mp)) Close();
            }
        }
        if (_dragKey != null && Input.GetMouseButton(0))
        {
            var sl = _sliders.Find(x => x.Key == _dragKey);
            if (sl != null)
            {
                float t = Mathf.Clamp01((mp.x - sl.Track.x) / sl.Track.width);
                float v = Mathf.Clamp(Mathf.Round(Mathf.Lerp(sl.Min, sl.Max, t) / sl.Step) * sl.Step, sl.Min, sl.Max);
                if (Mathf.Abs(v - sl.Value) > 0.0001f) { sl.Set(v); sl.Value = v; Changed(); }
            }
        }
        if (!Input.GetMouseButton(0)) _dragKey = null;
    }

    public void OnGUI()
    {
        if (!_open) return;
        var ev = Event.current;
        if (ev == null || ev.type != EventType.Repaint) return; // nur zeichnen, Eingaben laufen über Update
        Styles();

        float sc = Mathf.Min(Screen.width / 1880f, Screen.height / H); // Seite füllt das Fenster, alles bleibt auf einer Seite
        _sc = sc;
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        _hits.Clear();
        _sliders.Clear();
        var mp = MouseGui();

        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0.03f, 0.04f, 0.78f));
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sc, sc, 1f));
        float vw = Screen.width / sc, vh = Screen.height / sc;

        // Zwei Spalten mit je 7 Zeilen, damit die größere Schrift Platz hat
        const int rowsPerCol = 7;
        const float rowGap = 8f, colGap = 24f;
        // Zeilenhöhe: mindestens 112, bei höherem Fenster (z. B. 16:10) mehr Platz für die Beschreibungen
        float rowH = Mathf.Clamp((Screen.height / sc - 40f - 220f) / rowsPerCol - rowGap, 112f, 170f);
        float pw = Mathf.Min(1840f, vw - 40f), ph = 120f + rowsPerCol * (rowH + rowGap) + 100f;
        var panel = new Rect((vw - pw) / 2f, (vh - ph) / 2f, pw, ph);
        _panelScreen = panel;
        DrawShadow(panel, 18f, 0.6f);
        DrawBox(panel, 18f, PanelBg);
        DrawRing(panel, 18f, new Color(Mint.r, Mint.g, Mint.b, 0.35f), 2f);

        var back = new Rect(panel.x + 34, panel.y + 26, 220, 48);
        bool hoverBack = back.Contains(mp);
        DrawTriangle(new Rect(back.x, back.y + 14, 14, 20), hoverBack ? Color.white : TextDim, true);
        ShadowLabel(new Rect(back.x + 26, back.y, back.width - 26, back.height), (Spielsprache.Deutsch ? "ZURÜCK" : "BACK"), _btn, hoverBack ? Color.white : TextDim);
        _hits.Add(new Hit { R = back, Click = Close });

        ShadowLabel(new Rect(panel.x, panel.y + 20, pw, 60), (Spielsprache.Deutsch ? "Leistung & Bild" : "Performance & Graphics"), _title, Color.white);
        // Schriftgröße: Schrift [A–] 100 % [A+] oben rechts
        {
            float bh = 40f, bw = 56f, fy = panel.y + 30f;
            var plus = new Rect(panel.xMax - 36 - bw, fy, bw, bh);
            var pct = new Rect(plus.x - 84, fy, 84, bh);
            var minus = new Rect(pct.x - bw, fy, bw, bh);
            var capR = new Rect(minus.x - 104, fy, 96, bh);
            foreach (var (fr, label, dir) in new[] { (minus, "A–", -1), (plus, "A+", 1) })
            {
                bool hov = fr.Contains(mp);
                DrawBox(fr, 8f, new Color(1f, 1f, 1f, hov ? 0.16f : 0.07f));
                DrawRing(fr, 8f, new Color(Mint.r, Mint.g, Mint.b, hov ? 0.9f : 0.45f), 1.5f);
                ShadowLabel(fr, label, _value, hov ? Color.white : TextMain);
                int d = dir;
                _hits.Add(new Hit { R = fr, Click = () => { if (Schrift.Aendern(d)) Plugin.Logger.LogInfo("Schriftgröße Leistung: " + Schrift.Prozent); } });
            }
            ShadowLabel(pct, Schrift.Prozent, _value, TextMain);
            var capStyle = new GUIStyle(_desc) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            ShadowLabel(capR, (Spielsprache.Deutsch ? "Schrift" : "Text"), capStyle, TextDim);
        }

        float x0 = panel.x + 36, w = (pw - 72 - colGap) / 2f, y0 = panel.y + 108;
        int rowIndex = 0;
        Rect R()
        {
            int col = rowIndex / rowsPerCol, row = rowIndex % rowsPerCol;
            rowIndex++;
            return new Rect(x0 + col * (w + colGap), y0 + row * (rowH + rowGap), w, rowH);
        }

        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "Low-PC-Modus" : "Low-PC Mode"),
            (Spielsprache.Deutsch ? $"Alles auf einmal: Skala {NotebookSettings.PresetScale * 100f:0} %, Kantenglättung und HDR aus, {NotebookSettings.PresetParticles:0} % Partikel, max. {NotebookSettings.PresetCap} FPS" : $"Everything at once: scale {NotebookSettings.PresetScale * 100f:0} %, anti-aliasing and HDR off, {NotebookSettings.PresetParticles:0} % particles, max. {NotebookSettings.PresetCap} FPS"),
            S.LowPc, v => { S.LowPc = v; S.LowPcMode.Value = v; NotebookController.Instance?.AnnounceLowPc(); }, highlight: true);

        SliderRow(R(), mp, (Spielsprache.Deutsch ? "Auflösungsskala" : "Resolution scale"),
            S.LowPc ? (Spielsprache.Deutsch ? $"Im Low-PC-Modus höchstens {NotebookSettings.PresetScale * 100f:0} %. Beim Ausschalten gilt wieder dein Wert ({S.RenderScale.Value * 100f:0} %)." : $"At most {NotebookSettings.PresetScale * 100f:0} % in Low-PC Mode. When turned off, your value applies again ({S.RenderScale.Value * 100f:0} %).") : (Spielsprache.Deutsch ? "Unter 100 % spart Leistung, über 100 % = Supersampling (schärfer, teuer)." : "Below 100 % saves performance, above 100 % = supersampling (sharper, expensive)."),
            S.Scale, 0.3f, 2f, 0.05f, v => S.RenderScale.Value = v, v => Mathf.Abs(v - 1f) < 0.001f ? (Spielsprache.Deutsch ? "aus" : "off") : $"{v * 100f:0} %");
        SliderRow(R(), mp, (Spielsprache.Deutsch ? "Bildschärfe" : "Image sharpening"),
            S.Scale > 1.001f ? (Spielsprache.Deutsch ? "Wirkt nicht beim Supersampling (Skala über 100 %)." : "Has no effect with supersampling (scale above 100 %).") : (Spielsprache.Deutsch ? "Nachschärfen mit AMD FSR. Rechnet dafür mit höchstens 94 % Auflösung." : "Sharpening with AMD FSR. Renders at 94 % resolution at most for this."),
            S.Sharpness.Value, 0f, 1f, 0.05f, v => S.Sharpness.Value = v, v => v <= 0.001f ? (Spielsprache.Deutsch ? "aus" : "off") : $"{v * 100f:0} %");
        var filters = new[] { UpscalingFilterSelection.FSR, UpscalingFilterSelection.Linear, UpscalingFilterSelection.Point, UpscalingFilterSelection.Auto };
        CycleRow(R(), mp, (Spielsprache.Deutsch ? "Hochskalierung" : "Upscaling"),
            S.Sharpen > 0.001f ? (Spielsprache.Deutsch ? "Beim Schärfen wird immer FSR benutzt." : "Sharpening always uses FSR.") : (Spielsprache.Deutsch ? "FSR = schärfer, Linear = weich und am billigsten." : "FSR = sharper, Linear = soft and cheapest."),
            new[] { "FSR", "Linear", "Point", "Auto" }, Array.IndexOf(filters, S.Upscaler.Value), i => S.Upscaler.Value = filters[i]);
        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "Unschärfe-Effekte aus" : "Blur effects off"), (Spielsprache.Deutsch ? "Tiefen- und Bewegungsunschärfe, Farbsäume, Filmkorn, Linsenverzerrung." : "Depth of field and motion blur, colour fringes, film grain, lens distortion."),
            S.NoBlurEffects.Value, v => S.NoBlurEffects.Value = v);
        CycleRow(R(), mp, (Spielsprache.Deutsch ? "Texturschärfe" : "Texture sharpness"), (Spielsprache.Deutsch ? "Schärfere Texturstufen und anisotrope Filterung. Kostet kaum Leistung." : "Sharper texture levels and anisotropic filtering. Costs hardly any performance."),
            new[] { (Spielsprache.Deutsch ? "aus" : "off"), (Spielsprache.Deutsch ? "leicht" : "light"), (Spielsprache.Deutsch ? "stark" : "strong") }, S.TexSharp, i => S.TextureSharpness.Value = i);
        var ctl = NotebookController.Instance;
        bool gameMsaa = ctl == null || ctl.GameHasMsaa, gameHdr = ctl == null || ctl.GameHasHdr;
        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "Kantenglättung aus" : "Anti-aliasing off"), !gameMsaa ? (Spielsprache.Deutsch ? "Das Spiel nutzt hier kein MSAA, der Schalter ändert daher kaum etwas." : "The game uses no MSAA here, so this switch changes little.") : S.LowPc ? (Spielsprache.Deutsch ? "Im Low-PC-Modus immer aus." : "Always off in Low-PC Mode.") : (Spielsprache.Deutsch ? "MSAA und Kamera-Kantenglättung abschalten." : "Turn off MSAA and camera anti-aliasing."),
            S.NoAntiAliasing.Value || S.LowPc, v => S.NoAntiAliasing.Value = v, locked: S.LowPc);
        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "HDR aus" : "HDR off"), !gameHdr ? (Spielsprache.Deutsch ? "Das Spiel rechnet hier schon ohne HDR, der Schalter ändert nichts." : "The game already renders without HDR here, the switch changes nothing.") : S.LowPc ? (Spielsprache.Deutsch ? "Im Low-PC-Modus immer aus." : "Always off in Low-PC Mode.") : (Spielsprache.Deutsch ? "Spart Speicherbandbreite, Leuchten wirkt etwas flacher." : "Saves memory bandwidth, glow looks a bit flatter."),
            S.NoHdr.Value || S.LowPc, v => S.NoHdr.Value = v, locked: S.LowPc);
        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "Nachbearbeitung aus" : "Post-processing off"), (Spielsprache.Deutsch ? "Bloom und Farbkorrektur abschalten. Spart viel, ändert aber den Look." : "Turn off bloom and colour grading. Saves a lot, but changes the look."),
            S.NoPostProcessing.Value, v => S.NoPostProcessing.Value = v);
        CycleRow(R(), mp, (Spielsprache.Deutsch ? "Texturen" : "Textures"), (Spielsprache.Deutsch ? "Weniger Grafikspeicher für Onboard-Grafik." : "Less graphics memory for integrated graphics."),
            new[] { (Spielsprache.Deutsch ? "voll" : "full"), (Spielsprache.Deutsch ? "halb" : "half"), (Spielsprache.Deutsch ? "viertel" : "quarter") }, S.TexLimit, i => S.TextureReduction.Value = i);

        SliderRow(R(), mp, (Spielsprache.Deutsch ? "Partikeleffekte" : "Particle effects"),
            S.LowPc ? (Spielsprache.Deutsch ? $"Blut, Explosionen, Funken. Im Low-PC-Modus höchstens {NotebookSettings.PresetParticles:0} %." : $"Blood, explosions, sparks. At most {NotebookSettings.PresetParticles:0} % in Low-PC Mode.") : (Spielsprache.Deutsch ? "Blut, Explosionen, Funken. 100 % = alle." : "Blood, explosions, sparks. 100 % = all."),
            S.ParticleFactor * 100f, 10f, 100f, 10f, v => S.ParticlePercent.Value = v, v => $"{v:0} %");
        int[] bg = { 0, 10, 15, 20, 30 };
        CycleRow(R(), mp, (Spielsprache.Deutsch ? "Bildrate im Hintergrund" : "Background frame rate"),
            S.LowPc && S.BackgroundFps.Value == 0 ? (Spielsprache.Deutsch ? $"Im Low-PC-Modus {NotebookSettings.PresetBgFps} FPS." : $"{NotebookSettings.PresetBgFps} FPS in Low-PC Mode.") : (Spielsprache.Deutsch ? "Wenn das Spielfenster nicht vorne ist." : "When the game window is not in front."),
            Array.ConvertAll(bg, v => v == 0 ? (Spielsprache.Deutsch ? "aus" : "off") : $"{v} FPS"), Nearest(bg, S.BackgroundFps.Value), i => S.BackgroundFps.Value = bg[i]);
        int[] cap = { 0, 30, 45, 60, 90, 120 };
        CycleRow(R(), mp, (Spielsprache.Deutsch ? "Bildraten-Obergrenze" : "Frame rate limit"),
            S.LowPc && S.MaxFps.Value == 0 ? (Spielsprache.Deutsch ? $"Im Low-PC-Modus {NotebookSettings.PresetCap} FPS." : $"{NotebookSettings.PresetCap} FPS in Low-PC Mode.") : (Spielsprache.Deutsch ? "Weniger Hitze, weniger Takt-Drosselung." : "Less heat, less throttling."),
            Array.ConvertAll(cap, v => v == 0 ? (Spielsprache.Deutsch ? "aus" : "off") : $"{v} FPS"), Nearest(cap, S.MaxFps.Value), i => S.MaxFps.Value = cap[i]);
        ToggleRow(R(), mp, (Spielsprache.Deutsch ? "FPS-Anzeige" : "FPS display"), (Spielsprache.Deutsch ? "Oben rechts, mit „1 % tief“ für Ruckler (auch Shift+" : "Top right, with “1 % low” for stutters (also Shift+") + S.ToggleKey.Value + ").",
            NotebookController.Instance != null && NotebookController.Instance.FpsVisible,
            v => { if (NotebookController.Instance != null) NotebookController.Instance.FpsVisible = v; S.ShowFps.Value = v; }, reapply: false);

        if (Time.realtimeSinceStartup >= _nextStatus) { _nextStatus = Time.realtimeSinceStartup + 0.5f; _status = ctl != null ? (Spielsprache.Deutsch ? "Jetzt aktiv: " : "Active now: ") + ctl.LiveStatus() : ""; }
        ShadowLabel(new Rect(panel.x + 20, panel.yMax - 92, pw - 40, 34), _status, _small, Mint);
        ShadowLabel(new Rect(panel.x, panel.yMax - 54, pw, 38),
            (Spielsprache.Deutsch ? $"Änderungen wirken sofort und werden gespeichert.   {S.ToggleKey.Value}: Low-PC-Modus im Spiel umschalten   ·   Esc: schließen" : $"Changes take effect immediately and are saved.   {S.ToggleKey.Value}: toggle Low-PC Mode in the game   ·   Esc: close"),
            _small, TextDim);

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
    }

    private float _nextStatus;
    private string _status = "";

    private static int Nearest(int[] arr, int v)
    {
        int best = 0;
        for (int i = 1; i < arr.Length; i++) if (Math.Abs(arr[i] - v) < Math.Abs(arr[best] - v)) best = i;
        return best;
    }

    // ------------------------------------------------------------------ Zeilen

    private void RowFrame(Rect r, string name, string desc, bool highlight)
    {
        DrawBox(r, 10f, highlight ? new Color(Mint.r, Mint.g, Mint.b, 0.10f) : RowBg);
        if (highlight) DrawRing(r, 10f, new Color(Mint.r, Mint.g, Mint.b, 0.45f), 1.5f);
        ShadowLabel(new Rect(r.x + 20, r.y + 6, r.width - 380, 40), name, _name, TextMain);
        ShadowLabel(new Rect(r.x + 20, r.y + 48, r.width - 380, r.height - 52), desc, _desc, TextDim);
    }

    private static Rect Control(Rect r) => new Rect(r.xMax - 340, r.center.y - 26, 320, 52);

    private void ToggleRow(Rect r, Vector2 mp, string name, string desc, bool on, Action<bool> set, bool highlight = false, bool locked = false, bool reapply = true)
    {
        RowFrame(r, name, desc, highlight);
        var c = Control(r);
        var pill = new Rect(c.xMax - 140, c.y, 140, c.height);
        bool hover = !locked && pill.Contains(mp);
        DrawBox(pill, pill.height / 2f, on ? (hover ? Color.Lerp(Mint, Color.white, 0.2f) : Mint) : (hover ? Color.Lerp(Off, Color.white, 0.1f) : Off));
        var knob = new Rect(on ? pill.xMax - pill.height + 4 : pill.x + 4, pill.y + 4, pill.height - 8, pill.height - 8);
        DrawBox(knob, knob.height / 2f, locked ? new Color(1f, 1f, 1f, 0.5f) : Color.white);
        var txt = on ? new Rect(pill.x + 8, pill.y, pill.width - pill.height - 8, pill.height) : new Rect(pill.x + pill.height, pill.y, pill.width - pill.height - 8, pill.height);
        ShadowLabel(txt, on ? (Spielsprache.Deutsch ? "AN" : "ON") : (Spielsprache.Deutsch ? "AUS" : "OFF"), _value, on ? new Color(0.05f, 0.12f, 0.1f) : TextDim, shadow: false);
        if (!locked) _hits.Add(new Hit { R = pill, Click = () => { set(!on); if (reapply) Changed(); } });
    }

    private void CycleRow(Rect r, Vector2 mp, string name, string desc, string[] options, int index, Action<int> set)
    {
        RowFrame(r, name, desc, false);
        var c = Control(r);
        if (index < 0) index = 0;
        DrawBox(c, 8f, new Color(0f, 0f, 0f, 0.25f));
        var left = new Rect(c.x, c.y, 60, c.height);
        var right = new Rect(c.xMax - 60, c.y, 60, c.height);
        DrawTriangle(new Rect(left.center.x - 7, left.center.y - 10, 14, 20), left.Contains(mp) ? Color.white : TextDim, true);
        DrawTriangle(new Rect(right.center.x - 7, right.center.y - 10, 14, 20), right.Contains(mp) ? Color.white : TextDim, false);
        ShadowLabel(new Rect(c.x + 60, c.y, c.width - 120, c.height), options[index], _value, TextMain);
        int n = options.Length, i0 = index;
        _hits.Add(new Hit { R = left, Click = () => { set((i0 + n - 1) % n); Changed(); } });
        _hits.Add(new Hit { R = right, Click = () => { set((i0 + 1) % n); Changed(); } });
        // Klick auf den Wert selbst: eine Stufe weiter
        _hits.Add(new Hit { R = new Rect(c.x + 60, c.y, c.width - 120, c.height), Click = () => { set((i0 + 1) % n); Changed(); } });
    }

    private void SliderRow(Rect r, Vector2 mp, string name, string desc, float value, float min, float max, float step, Action<float> set, Func<float, string> fmt)
    {
        RowFrame(r, name, desc, false);
        var c = Control(r);
        var track = new Rect(c.x + 14, c.center.y - 4, c.width - 150, 8);
        float t = Mathf.InverseLerp(min, max, value);
        bool active = _dragKey == name;
        DrawBox(track, 4f, Off);
        DrawBox(new Rect(track.x, track.y, track.width * t, track.height), 4f, Mint);
        float k = active ? 13f : 11f;
        DrawBox(new Rect(track.x + track.width * t - k, track.center.y - k, 2 * k, 2 * k), k, Color.white);
        ShadowLabel(new Rect(c.xMax - 116, c.y, 116, c.height), fmt(value), _value, TextMain);
        _sliders.Add(new SliderHit { Key = name, Track = track, Min = min, Max = max, Step = step, Value = value, Set = set });
    }

    // ------------------------------------------------------------------ Grundformen (wie Statistik-Mod)

    private void Fill(Rect r, Color c) => GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, c, 0f, 0f);

    private void DrawBox(Rect r, float radius, Color fill)
    {
        if (r.width <= 0 || r.height <= 0) return;
        radius = Mathf.Min(radius, r.width / 2f, r.height / 2f);
        GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, fill, 0f, radius);
    }

    private void DrawRing(Rect r, float radius, Color col, float width)
    {
        if (r.width <= 0 || r.height <= 0) return;
        radius = Mathf.Min(radius, r.width / 2f, r.height / 2f);
        GUI.DrawTexture(r, _white, ScaleMode.StretchToFill, true, 0f, col, width, radius);
    }

    private void DrawShadow(Rect r, float radius, float strength)
    {
        const int layers = 6;
        const float step = 2f;
        var off = new Vector2(2f, 5f);
        for (int i = layers; i >= 1; i--)
        {
            float g = i * step;
            DrawBox(new Rect(r.x - g + off.x, r.y - g + off.y, r.width + 2 * g, r.height + 2 * g), radius + g, new Color(0f, 0f, 0f, strength / layers * 0.9f));
        }
    }

    /// <summary>Dreieck aus schmalen Streifen (wie der Zurück-Pfeil im Spiel).</summary>
    private void DrawTriangle(Rect r, Color c, bool pointLeft)
    {
        const int steps = 10;
        float sw = r.width / steps;
        for (int i = 0; i < steps; i++)
        {
            int k = pointLeft ? i : steps - 1 - i;
            float h = r.height * (k + 1) / steps;
            Fill(new Rect(r.x + i * sw, r.center.y - h / 2f, sw + 0.5f, h), c);
        }
    }

    /// <summary>
    /// Text mit Schatten. Die Seite wird über GUI.matrix skaliert; Text wird trotzdem in echter Bildschirmauflösung
    /// gezeichnet (scharf statt hochgezogen) und in der eingestellten Schriftgröße (Schalter A– / A+).
    /// Passt der Text dann nicht mehr in sein Feld, wird er so weit verkleinert, dass er passt,
    /// aber nie kleiner als ohne Schriftstufe.
    /// </summary>
    private static void ShadowLabel(Rect r, string text, GUIStyle style, Color col, bool shadow = true)
    {
        if (string.IsNullOrEmpty(text)) return;
        var m = GUI.matrix;
        float s = m.m00;
        var sr = new Rect(r.x * s + m.m03, r.y * s + m.m13, r.width * s, r.height * s);
        int baseSize = style.fontSize;
        int px = Schrift.PxIn(baseSize, s);
        int minPx = Mathf.Max(1, Mathf.RoundToInt(baseSize * s));
        style.fontSize = px;
        if (!style.wordWrap && px > minPx)
        {
            var size = style.CalcSize(new GUIContent(text));
            float f = Mathf.Min(1f, (sr.width + 1f) / Mathf.Max(1f, size.x), (sr.height * 1.2f) / Mathf.Max(1f, size.y));
            if (f < 1f) style.fontSize = Mathf.Max(minPx, Mathf.FloorToInt(px * f));
        }
        else if (style.wordWrap)
        {
            minPx = Mathf.Max(1, Mathf.RoundToInt(baseSize * s * 0.8f));
            // Umbrechender Text: so weit verkleinern, dass alle Zeilen in die Höhe passen
            for (int i = 0; i < 6 && style.fontSize > minPx; i++)
            {
                float h = style.CalcHeight(new GUIContent(text), sr.width);
                if (h <= sr.height + 1f) break;
                style.fontSize = Mathf.Max(minPx, Mathf.FloorToInt(style.fontSize * Mathf.Max(0.8f, Mathf.Sqrt(sr.height / h))));
            }
        }
        float o = Mathf.Max(1f, 2f * s);
        var old = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        try
        {
            if (shadow)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.7f * col.a);
                GUI.Label(new Rect(sr.x + o, sr.y + o, sr.width, sr.height), text, style);
            }
            GUI.color = col;
            GUI.Label(sr, text, style);
        }
        finally
        {
            GUI.matrix = m;
            GUI.color = old;
            style.fontSize = baseSize;
        }
    }
}
