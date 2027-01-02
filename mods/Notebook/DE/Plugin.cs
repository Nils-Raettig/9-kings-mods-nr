using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NineKingsNotebook;

/// <summary>
/// Low-PC-Modus: weniger Grafiklast für schwache Notebooks. Standardmäßig fasst die Mod nichts an;
/// der Schalter LowPCModus (oder F3) aktiviert eine Voreinstellung, Einzeloptionen gelten zusätzlich.
/// - Auflösungsskala (das Spielbild wird kleiner berechnet und hochskaliert, die Bedienoberfläche bleibt scharf)
/// - Kantenglättung aus, optional HDR und Nachbearbeitung (Bloom usw.) aus
/// - weniger Partikel
/// - Bildrate drosseln, solange das Spiel im Hintergrund ist
/// - optionale FPS-Anzeige zum Vergleichen
/// F3 schaltet den Low-PC-Modus live an/aus (zum Vergleichen), Shift+F3 die FPS-Anzeige.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.notebook";
    public const string Name = "9 Kings Low-PC-Modus";
    public const string Version = "1.8.0";

    internal static ManualLogSource Logger;
    internal static NotebookSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new NotebookSettings(Config);
        AddComponent<NotebookController>();
        try { PauseEscGuard.Install(new HarmonyLib.Harmony(Guid), m => Log.LogWarning(m)); }
        catch (Exception e) { Log.LogWarning("Esc-Schutz für das Pause-Menü nicht möglich: " + e.Message); }
        Log.LogInfo($"{Name} {Version} geladen. Low-PC-Modus: {(Settings.LowPc ? "an" : "aus")}, " +
                    $"Auflösungsskala {Settings.Scale:0.00}, Partikel {Settings.ParticleFactor * 100f:0} %, " +
                    $"Umschalten mit {Settings.ToggleKey.Value}, FPS-Anzeige mit Shift+{Settings.ToggleKey.Value}");
    }
}

/// <summary>Einstellungen aus BepInEx\config\nils.ninekings.notebook.cfg</summary>
internal class NotebookSettings
{
    // Voreinstellung des Low-PC-Modus
    public const float PresetScale = 0.7f;
    public const float PresetParticles = 50f;
    public const int PresetBgFps = 15;
    public const int PresetCap = 60;

    /// <summary>Zustand des Low-PC-Schalters zur Laufzeit (Start aus der Datei, umschaltbar mit F3).</summary>
    public bool LowPc;

    public ConfigEntry<bool> LowPcMode;
    public ConfigEntry<KeyCode> ToggleKey;
    public ConfigEntry<bool> ShowFps;
    public ConfigEntry<bool> MenuButton;
    public ConfigEntry<string> ButtonText;
    /// <summary>Knopf-Beschriftung passend zur aktuellen Spielsprache.</summary>
    public string Knopftext => Spielsprache.Beschriftung(ButtonText.Value, "Leistung", "Performance");
    public ConfigEntry<bool> PauseButton;

    public ConfigEntry<float> RenderScale;
    public ConfigEntry<UpscalingFilterSelection> Upscaler;
    public ConfigEntry<bool> NoAntiAliasing;
    public ConfigEntry<bool> NoHdr;
    public ConfigEntry<bool> NoPostProcessing;
    public ConfigEntry<int> TextureReduction;
    public ConfigEntry<float> Sharpness;
    public ConfigEntry<bool> NoBlurEffects;
    public ConfigEntry<int> TextureSharpness;

    public ConfigEntry<float> ParticlePercent;
    public ConfigEntry<float> ScanSeconds;

    public ConfigEntry<int> BackgroundFps;
    public ConfigEntry<int> MaxFps;

    public NotebookSettings(ConfigFile c)
    {
        LowPcMode = c.Bind("1 - Allgemein", "LowPCModus", false,
            "Der große Schalter: true = alle Sparmaßnahmen mit bewährten Werten an (Auflösungsskala 0.7 mit FSR, Kantenglättung aus, HDR aus, " +
            "50 % Partikel, 15 FPS im Hintergrund, höchstens 60 FPS). Die Einzeloptionen unten gelten zusätzlich: Wo eine Einzeloption " +
            "stärker spart, gewinnt sie. Im Spiel jederzeit mit der Taste umschaltbar.");
        ToggleKey = c.Bind("1 - Allgemein", "Taste", KeyCode.F3,
            "Schaltet den Low-PC-Modus live an und aus (zum Vergleichen). Mit gedrückter Umschalttaste (Shift) wird die FPS-Anzeige ein- und ausgeblendet.");
        MenuButton = c.Bind("1 - Allgemein", "KnopfImHauptmenue", true,
            "true = im Hauptmenü erscheint über 'Beenden' ein Knopf, der die Seite mit allen Einstellungen dieser Mod öffnet.");
        ButtonText = c.Bind("1 - Allgemein", "KnopfText", "Leistung",
            "Beschriftung des Knopfes in den Menüs. 'Leistung' und 'Performance' folgen automatisch der Spielsprache (Deutsch oder Englisch), jeder andere Text gilt immer.");
        PauseButton = c.Bind("1 - Allgemein", "KnopfImPausemenue", true,
            "true = der Knopf erscheint auch im Pause-Menü, das während eines Durchgangs mit Esc geöffnet wird.");
        Schrift.Binden(c, "1 - Allgemein");
        ShowFps = c.Bind("1 - Allgemein", "FPSAnzeige", false,
            "Zeigt oben rechts die Bildrate (Durchschnitt und die langsamsten 1 % der Bilder) an.");

        RenderScale = c.Bind("2 - Grafik", "Aufloesungsskala", 1.0f,
            "Das Spielbild wird mit diesem Anteil der Bildschirmauflösung berechnet. Unter 1.0 spart Leistung (0.75 etwa 44 % der Pixel), " +
            "über 1.0 ist Supersampling: schärfere Kanten und Details, kostet aber viel Leistung (1.5 = 2,25-fache Pixelzahl). Erlaubt: 0.3 bis 2.0 (1.0 = aus).");
        Upscaler = c.Bind("2 - Grafik", "Hochskalierung", UpscalingFilterSelection.FSR,
            "Wie das kleinere Bild hochgerechnet wird. FSR = AMD FidelityFX (schärfer, kostet etwas), Linear = weich und am billigsten, " +
            "Point = pixelig, Auto = Unity entscheidet.");
        NoAntiAliasing = c.Bind("2 - Grafik", "KantenglaettungAus", false,
            "Schaltet MSAA und die Kantenglättung der Kameras ab. Spart vor allem bei Onboard-Grafik viel Leistung.");
        NoHdr = c.Bind("2 - Grafik", "HDRAus", false,
            "Rechnet ohne HDR-Farbpuffer (halber Speicherdurchsatz). Leuchteffekte können etwas flacher wirken.");
        NoPostProcessing = c.Bind("2 - Grafik", "NachbearbeitungAus", false,
            "Schaltet Nachbearbeitung wie Bloom/Leuchten und Farbkorrektur ab. Spart viel, verändert aber den Look des Spiels. " +
            "Ist auch im Low-PC-Modus nicht enthalten.");
        TextureReduction = c.Bind("2 - Grafik", "TexturStufe", 0,
            "0 = volle Texturauflösung, 1 = halbe, 2 = viertel. Hilft bei wenig Grafikspeicher. Auch im Low-PC-Modus nicht enthalten.");

        Sharpness = c.Bind("2 - Grafik", "Schaerfe", 0f,
            "Schärft das Bild nach (AMD FSR/RCAS). 0 = aus, 0.5 = mittel, 1 = maximal. Nutzt die FSR-Hochskalierung: " +
            "Steht die Auflösungsskala auf 1.0, rechnet die Mod dafür mit 94 % (kleiner Abstand, den Unity für FSR braucht). Erlaubt: 0 bis 1.");

        NoBlurEffects = c.Bind("2 - Grafik", "UnschaerfeEffekteAus", false,
            "Schaltet weichzeichnende Effekte ab: Tiefenunschärfe, Bewegungsunschärfe, Farbsäume (chromatische Aberration), Filmkorn und Linsenverzerrung. " +
            "Bloom und Farben bleiben.");
        TextureSharpness = c.Bind("2 - Grafik", "TexturSchaerfe", 0,
            "0 = aus, 1 = leicht, 2 = stark. Lässt Unity schärfere Texturstufen wählen (Mip-Bias -0.5 bzw. -1) und erzwingt anisotrope Filterung. Kostet kaum Leistung.");

        ParticlePercent = c.Bind("3 - Partikel", "Anteil", 100f,
            "Wie viel Prozent der Partikeleffekte (Blut, Explosionen, Funken usw.) noch gezeichnet werden. 100 = alle, 50 = etwa jeder zweite Effekt. Erlaubt: 10 bis 100.");
        ScanSeconds = c.Bind("3 - Partikel", "SuchenAlleSekunden", 3f,
            "Wie oft nach neu erzeugten Partikeleffekten gesucht wird. Erlaubt: 1 bis 30.");

        BackgroundFps = c.Bind("4 - Bildrate", "ImHintergrund", 0,
            "Bildrate, solange das Spielfenster nicht im Vordergrund ist (spart Akku und Hitze). 0 = nicht drosseln. Erlaubt: 0 oder 5 bis 60.");
        MaxFps = c.Bind("4 - Bildrate", "Obergrenze", 0,
            "Feste Obergrenze der Bildrate, z.B. 60 oder 45. Ein Notebook, das nicht voll ausgelastet läuft, " +
            "wird weniger heiß, drosselt seltener seinen Takt und ruckelt dadurch weniger. 0 = Einstellung des Spiels verwenden.");

        // Konfig aus Version 1.0.0 hatte Sparwerte als Standard. Sind sie unverändert, auf die neuen Standards (aus) zurücksetzen.
        var ver = c.Bind("9 - Intern", "KonfigVersion", 1, "Nicht ändern. Wird für die Umstellung alter Konfig-Dateien gebraucht.");
        if (ver.Value < 2)
        {
            if (Mathf.Approximately(RenderScale.Value, 0.75f)) RenderScale.Value = 1f;
            if (Mathf.Approximately(ParticlePercent.Value, 50f)) ParticlePercent.Value = 100f;
            if (BackgroundFps.Value == 15) BackgroundFps.Value = 0;
            NoAntiAliasing.Value = false;
            ver.Value = 2;
        }

        LowPc = LowPcMode.Value;
    }

    // Wirksame Werte: Einzeloption, und im Low-PC-Modus mindestens die Voreinstellung.
    public float Scale { get { float v = Mathf.Clamp(RenderScale.Value, 0.3f, 2f); return LowPc ? Mathf.Min(v, PresetScale) : v; } }
    public UpscalingFilterSelection Upscale => Upscaler.Value;
    public bool NoAA => NoAntiAliasing.Value || LowPc;
    public bool NoHDR => NoHdr.Value || LowPc;
    public bool NoPost => NoPostProcessing.Value;
    public float Sharpen => Mathf.Clamp01(Sharpness.Value);
    /// <summary>Unity schaltet die Hochskalierung erst unter 95 % ein; fürs Schärfen wird deshalb mindestens so weit verkleinert.</summary>
    public const float SharpenScale = 0.94f;
    // Beim Supersampling (Skala über 1) wird nicht verkleinert; FSR-Schärfe greift dann nicht.
    public float EffectiveScale => Sharpen > 0.001f && Scale <= 1.001f ? Mathf.Min(Scale, SharpenScale) : Scale;
    public bool NoBlur => NoBlurEffects.Value;
    public int TexSharp => Mathf.Clamp(TextureSharpness.Value, 0, 2);
    public int TexLimit => Mathf.Clamp(TextureReduction.Value, 0, 2);
    public float ParticleFactor { get { float v = Mathf.Clamp(ParticlePercent.Value, 10f, 100f); if (LowPc) v = Mathf.Min(v, PresetParticles); return v / 100f; } }
    public float Scan => Mathf.Clamp(ScanSeconds.Value, 1f, 30f);
    public int BgFps
    {
        get
        {
            int v = BackgroundFps.Value <= 0 ? 0 : Mathf.Clamp(BackgroundFps.Value, 5, 60);
            if (LowPc) v = v == 0 ? PresetBgFps : Math.Min(v, PresetBgFps);
            return v;
        }
    }
    public int FpsCap
    {
        get
        {
            int v = MaxFps.Value <= 0 ? 0 : Mathf.Clamp(MaxFps.Value, 20, 1000);
            if (LowPc) v = v == 0 ? PresetCap : Math.Min(v, PresetCap);
            return v;
        }
    }

    /// <summary>Gibt es überhaupt etwas zu tun? Ohne Low-PC-Modus und mit Standardwerten fasst die Mod nichts an.</summary>
    public bool AnyActive => Mathf.Abs(Scale - 1f) > 0.001f || Sharpen > 0.001f || NoBlur || TexSharp > 0 || NoAA || NoHDR || NoPost || TexLimit > 0 || ParticleFactor < 0.999f || BgFps > 0 || FpsCap > 0;
}

public class NotebookController : MonoBehaviour
{
    public NotebookController(IntPtr ptr) : base(ptr) { }

    internal static NotebookController Instance;
    private LeistungMenu _menu;
    private float _reapplyAt = -1f;
    private bool _menuErrorLogged;

    /// <summary>Nach einer Änderung im Menü: kurz warten (Regler werden gezogen), dann alles neu anwenden.</summary>
    internal void RequestReapply() => _reapplyAt = Time.unscaledTime + 0.35f;
    internal bool FpsVisible { get => _showFps; set => _showFps = value; }

        private bool _showFps;

    // Pipeline-Originalwerte
    private UniversalRenderPipelineAsset _urp;
    private float _origScale;
    private UpscalingFilterSelection _origUpscaler;
    private int _origMsaa;
    private bool _origHdr;
    private int _origTexLimit;
    private bool _origFsrOverride, _pipelineLogged;
    private float _origFsrSharp;

    // Kameras: Original Nachbearbeitung / Kantenglättung
    private class CamState { public Camera Cam; public bool Post; public AntialiasingMode Aa; public bool Msaa; }
    private readonly Dictionary<int, CamState> _cams = new();

    // Partikel: Originalwerte
    private class PsState { public ParticleSystemRenderer Renderer; public bool WasEnabled; public bool Hidden; }
    private readonly Dictionary<int, PsState> _particles = new();

    // Bildrate
    private bool _throttled, _capped;
    private int _savedFps, _savedVsync;

    private bool _particlesLogged;
    private float _nextScan;
    private string _banner;
    private float _bannerUntil;

    // FPS-Messung
    private readonly float[] _frames = new float[240];
    private int _frameIdx, _frameCount;
    private float _fpsAvg, _fpsLow, _nextFpsCalc;
    private GUIStyle _style;

    private bool _touched; // wurde schon etwas verändert?
    private bool _logApplied;

    /// <summary>Originalwerte des Spiels (nach dem ersten Erfassen), für die Hinweise im Menü.</summary>
    internal bool GameHasMsaa => _urp == null || _origMsaa > 1;
    internal bool GameHasHdr => _urp == null || _origHdr;

    /// <summary>Nach dem Umschalten im Menü: Hinweis oben rechts wie bei der Taste, und Werte ins Log.</summary>
    internal void AnnounceLowPc()
    {
        var s = Plugin.Settings;
        string rest = s.AnyActive ? (Spielsprache.Deutsch ? $" (Skala {s.EffectiveScale * 100f:0} %, Partikel {s.ParticleFactor * 100f:0} %{(s.FpsCap > 0 ? $", max. {s.FpsCap} FPS" : "")})" : $" (scale {s.EffectiveScale * 100f:0} %, particles {s.ParticleFactor * 100f:0} %{(s.FpsCap > 0 ? $", max. {s.FpsCap} FPS" : "")})") : (Spielsprache.Deutsch ? " (alles original)" : " (all original)");
        ShowBanner((s.LowPc ? (Spielsprache.Deutsch ? "Low-PC-Modus AN" : "Low-PC Mode ON") : (Spielsprache.Deutsch ? "Low-PC-Modus AUS" : "Low-PC Mode OFF")) + rest);
        Plugin.Logger.LogInfo((s.LowPc ? "Low-PC-Modus im Menü eingeschaltet" : "Low-PC-Modus im Menü ausgeschaltet") + rest);
    }

    /// <summary>Was gerade wirklich eingestellt ist (aus Unity gelesen, nicht aus der Konfig).</summary>
    internal string LiveStatus()
    {
        var s = Plugin.Settings;
        var parts = new List<string>();
        try
        {
            var a = (GraphicsSettings.currentRenderPipeline ?? QualitySettings.renderPipeline)?.TryCast<UniversalRenderPipelineAsset>();
            if (a != null)
            {
                parts.Add((Spielsprache.Deutsch ? $"Auflösung {a.renderScale * 100f:0} %" : $"Resolution {a.renderScale * 100f:0} %") + (_urp != null && Mathf.Abs(_origScale - a.renderScale) > 0.001f ? (Spielsprache.Deutsch ? $" (Spiel {_origScale * 100f:0} %)" : $" (game {_origScale * 100f:0} %)") : ""));
                if (a.renderScale < 0.999f) parts.Add((Spielsprache.Deutsch ? "Hochskalierung " : "Upscaling ") + a.upscalingFilter);
                parts.Add($"MSAA {a.msaaSampleCount}x");
                parts.Add("HDR " + (a.supportsHDR ? (Spielsprache.Deutsch ? "an" : "on") : (Spielsprache.Deutsch ? "aus" : "off")));
            }
        }
        catch { }
        int hidden = 0;
        foreach (var p in _particles.Values) if (p.Hidden) hidden++;
        parts.Add(s.ParticleFactor < 0.999f ? (Spielsprache.Deutsch ? $"Partikel {s.ParticleFactor * 100f:0} % ({hidden} ausgeblendet)" : $"Particles {s.ParticleFactor * 100f:0} % ({hidden} hidden)") : (Spielsprache.Deutsch ? "Partikel alle" : "Particles all"));
        int tf = Application.targetFrameRate, vs = QualitySettings.vSyncCount;
        parts.Add(vs > 0 ? (Spielsprache.Deutsch ? $"VSync an{(s.FpsCap > 0 ? " (Obergrenze greift nicht)" : "")}" : $"VSync on{(s.FpsCap > 0 ? " (limit has no effect)" : "")}") : (tf > 0 ? $"max. {tf} FPS" : (Spielsprache.Deutsch ? "Bildrate frei" : "Frame rate unlimited")));
        if (s.BgFps > 0) parts.Add((Spielsprache.Deutsch ? $"Hintergrund {s.BgFps} FPS" : $"Background {s.BgFps} FPS"));
        return string.Join(" · ", parts);
    }

    private void Start()
    {
        Instance = this;
        _showFps = Plugin.Settings.ShowFps.Value;
        _menu = new LeistungMenu();
    }

    private void Update()
    {
        var s = Plugin.Settings;
        try
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(s.ToggleKey.Value))
            {
                if (shift) s.ShowFps.Value = _showFps = !_showFps;
                else
                {
                    s.LowPcMode.Value = s.LowPc = !s.LowPc;
                    RestoreAll();      // sauber neu anfangen, danach gelten die neuen Werte
                    _nextScan = 0f;
                    _logApplied = true;
                    string rest = s.AnyActive ? (Spielsprache.Deutsch ? $" (Skala {s.Scale * 100f:0} %, Partikel {s.ParticleFactor * 100f:0} %)" : $" (scale {s.Scale * 100f:0} %, particles {s.ParticleFactor * 100f:0} %)") : (Spielsprache.Deutsch ? " (alles original)" : " (all original)");
                    ShowBanner((s.LowPc ? (Spielsprache.Deutsch ? "Low-PC-Modus AN" : "Low-PC Mode ON") : (Spielsprache.Deutsch ? "Low-PC-Modus AUS" : "Low-PC Mode OFF")) + rest);
                    Plugin.Logger.LogInfo((s.LowPc ? "Low-PC-Modus eingeschaltet" : "Low-PC-Modus ausgeschaltet") + rest);
                }
            }
            if (shift && Input.GetKeyDown(KeyCode.F10)) Dump();

            if (_reapplyAt > 0f && Time.unscaledTime >= _reapplyAt)
            {
                _reapplyAt = -1f;
                RestoreAll();
                _nextScan = 0f;
                _logApplied = true;
            }

            if (!s.AnyActive)
            {
                if (_touched) { RestoreAll(); }
            }
            else
            {
                _touched = true;
                if (Time.unscaledTime >= _nextScan)
                {
                    _nextScan = Time.unscaledTime + s.Scan;
                    ApplyPipeline();
                    ApplyCameras();
                    ApplyParticles();
                    ApplyBlur();
                    if (_texScanCounter++ % 4 == 0) ApplyTextures();
                }
                ApplyFrameRate();
                if (_logApplied) { _logApplied = false; Plugin.Logger.LogInfo("Angewendet: " + LiveStatus()); }
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError("Fehler im Low-PC-Modus: " + e);
            _nextScan = Time.unscaledTime + 10f;
        }

        MeasureFps();

        try { _menu?.Update(); }
        catch (Exception e)
        {
            if (!_menuErrorLogged) { _menuErrorLogged = true; Plugin.Logger.LogError("Fehler im Menü: " + e); }
        }
    }

    // ---------- Grafik-Pipeline ----------

    private void ApplyPipeline()
    {
        var s = Plugin.Settings;
        var asset = (GraphicsSettings.currentRenderPipeline ?? QualitySettings.renderPipeline)?.TryCast<UniversalRenderPipelineAsset>();
        if (asset == null) return;

        if (_urp == null || _urp.Pointer != asset.Pointer)
        {
            if (_urp != null) RestorePipeline(); // anderes Asset (Qualitätsstufe gewechselt): altes zurücksetzen
            _urp = asset;
            _origScale = asset.renderScale;
            _origUpscaler = asset.upscalingFilter;
            _origMsaa = asset.msaaSampleCount;
            _origHdr = asset.supportsHDR;
            _origTexLimit = QualitySettings.globalTextureMipmapLimit;
            _origFsrOverride = asset.fsrOverrideSharpness;
            _origFsrSharp = asset.fsrSharpness;
            if (!_pipelineLogged) Plugin.Logger.LogInfo($"Grafik vorher: Skala {_origScale:0.00}, Hochskalierung {_origUpscaler}, MSAA {_origMsaa}x, HDR {_origHdr}, FSR-Schärfe {(_origFsrOverride ? _origFsrSharp.ToString("0.00") : "Standard")}, " +
                                  $"Texturstufe {_origTexLimit}, Bildschirm {Screen.width}x{Screen.height}, Grafikkarte {SystemInfo.graphicsDeviceName}");
            _pipelineLogged = true;
        }

        float scale = s.EffectiveScale;
        bool sharpen = s.Sharpen > 0.001f;
        if (scale > 1.001f)
        {
            if (Mathf.Abs(asset.renderScale - scale) > 0.001f) asset.renderScale = scale; // Supersampling
        }
        else if (scale < 0.999f)
        {
            var filter = sharpen ? UpscalingFilterSelection.FSR : s.Upscale; // Schärfen gibt es nur mit FSR
            if (Mathf.Abs(asset.renderScale - scale) > 0.001f) asset.renderScale = scale;
            if (asset.upscalingFilter != filter) asset.upscalingFilter = filter;
        }
        if (sharpen)
        {
            if (!asset.fsrOverrideSharpness) asset.fsrOverrideSharpness = true;
            if (Mathf.Abs(asset.fsrSharpness - s.Sharpen) > 0.001f) asset.fsrSharpness = s.Sharpen;
        }
        if (s.NoAA && asset.msaaSampleCount != 1) asset.msaaSampleCount = 1;
        if (s.NoHDR && asset.supportsHDR) asset.supportsHDR = false;
        int tex = Math.Max(s.TexLimit, _origTexLimit);
        if (QualitySettings.globalTextureMipmapLimit != tex) QualitySettings.globalTextureMipmapLimit = tex;
    }

    private void RestorePipeline()
    {
        if (_urp == null) return;
        try
        {
            _urp.renderScale = _origScale;
            _urp.upscalingFilter = _origUpscaler;
            _urp.msaaSampleCount = _origMsaa;
            _urp.supportsHDR = _origHdr;
            _urp.fsrOverrideSharpness = _origFsrOverride;
            _urp.fsrSharpness = _origFsrSharp;
            QualitySettings.globalTextureMipmapLimit = _origTexLimit;
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Grafik konnte nicht zurückgesetzt werden: " + e.Message); }
        _urp = null;
    }

    // ---------- Kameras ----------

    private void ApplyCameras()
    {
        var s = Plugin.Settings;
        if (!s.NoAA && !s.NoPost) return;
        foreach (var cam in Camera.allCameras)
        {
            if (cam == null) continue;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) continue;
            int id = cam.GetInstanceID();
            if (!_cams.ContainsKey(id))
                _cams[id] = new CamState { Cam = cam, Post = data.renderPostProcessing, Aa = data.antialiasing, Msaa = cam.allowMSAA };
            if (s.NoPost && data.renderPostProcessing) data.renderPostProcessing = false;
            if (s.NoAA && data.antialiasing != AntialiasingMode.None) data.antialiasing = AntialiasingMode.None;
            if (s.NoAA && cam.allowMSAA) cam.allowMSAA = false;
        }
    }

    private void RestoreCameras()
    {
        foreach (var st in _cams.Values)
        {
            try
            {
                if (st.Cam == null) continue;
                var data = st.Cam.GetUniversalAdditionalCameraData();
                if (data == null) continue;
                data.renderPostProcessing = st.Post;
                data.antialiasing = st.Aa;
                st.Cam.allowMSAA = st.Msaa;
            }
            catch { /* Kamera schon zerstört */ }
        }
        _cams.Clear();
    }

    // ---------- Partikel ----------
    // Die Setter für maxParticles/Emissionsrate sind im Spiel weggekürzt (Code-Stripping). Deshalb wird ein Teil
    // der Effekte gar nicht gezeichnet: Pro Effekt (oberstes Partikelsystem samt Unter-Systemen) entscheidet eine
    // feste Zahl aus der Objekt-ID, ob er sichtbar bleibt. Bei z.B. 50 % bleibt etwa jede zweite Blutspritzer-,
    // Explosions- oder Funken-Instanz sichtbar. Gespart wird vor allem Grafikarbeit (Überzeichnen), die auf
    // Onboard-Grafik am meisten kostet.

    private void ApplyParticles()
    {
        float f = Plugin.Settings.ParticleFactor;
        if (f >= 0.999f) return;

        var all = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<ParticleSystem>(), FindObjectsInactive.Include, FindObjectsSortMode.None);
        int added = 0, hidden = 0;
        foreach (var o in all)
        {
            var ps = o?.TryCast<ParticleSystem>();
            if (ps == null) continue;
            int id = ps.GetInstanceID();
            if (_particles.ContainsKey(id)) continue;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            var st = new PsState { Renderer = r, WasEnabled = r != null && r.enabled };
            _particles[id] = st;
            added++;
            if (r == null || !st.WasEnabled) continue;

            int rootId = EffectRoot(ps).GetInstanceID();
            if (Keep(rootId, f)) continue;
            if (IsFlameTower(ps)) continue; // die Flamme ist der Angriff des Turms und bleibt immer sichtbar
            r.enabled = false;
            st.Hidden = true;
            hidden++;
        }

        if (_particles.Count > 4000)
        {
            var dead = new List<int>();
            foreach (var kv in _particles) if (kv.Value.Renderer == null) dead.Add(kv.Key);
            foreach (var k in dead) _particles.Remove(k);
        }
        if (added > 0 && !_particlesLogged)
        {
            _particlesLogged = true;
            Plugin.Logger.LogInfo($"Partikel: {hidden} von {added} Partikelsystemen ausgeblendet (Ziel {f * 100f:0} % sichtbar). Später erzeugte Effekte werden laufend mit erfasst.");
        }
    }

    private static Transform EffectRoot(ParticleSystem ps)
    {
        var t = ps.transform;
        var p = t.parent;
        while (p != null && p.GetComponent<ParticleSystem>() != null) { t = p; p = p.parent; }
        return t;
    }

    private static bool IsFlameTower(ParticleSystem ps)
    {
        for (var t = ps.transform; t != null; t = t.parent)
            if (t.GetComponent<Core.Entities.FlameTower>() != null) return true;
        return false;
    }

    private static bool Keep(int id, float f)
    {
        uint h = (uint)id * 2654435761u; // Knuth-Hash, verteilt aufeinanderfolgende IDs gleichmäßig
        return (h >> 8) % 1000u < (uint)(f * 1000f);
    }

    private void RestoreParticles()
    {
        foreach (var st in _particles.Values)
        {
            try { if (st.Hidden && st.Renderer != null) st.Renderer.enabled = true; }
            catch { /* schon zerstört */ }
        }
        _particles.Clear();
    }

    // ---------- Weichzeichner-Effekte (Volumes) ----------

    private static readonly string[] BlurTypes = { "DepthOfField", "MotionBlur", "ChromaticAberration", "FilmGrain", "LensDistortion" };
    private readonly Dictionary<IntPtr, VolumeComponent> _disabledFx = new();
    private readonly HashSet<string> _loggedProfiles = new();

    private void ApplyBlur()
    {
        bool wantOff = Plugin.Settings.NoBlur;
        var vols = UnityEngine.Object.FindObjectsByType(Il2CppType.Of<Volume>(), FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var o in vols)
        {
            var v = o?.TryCast<Volume>();
            var prof = v?.sharedProfile;
            if (prof == null || prof.components == null) continue;

            // Einmal pro Profil ins Log schreiben, welche Effekte es gibt (zur Diagnose)
            if (_loggedProfiles.Add(prof.name))
            {
                var names = new List<string>();
                foreach (var comp in prof.components)
                    if (comp != null) names.Add(comp.GetIl2CppType().Name + (comp.active ? "" : (Spielsprache.Deutsch ? " (aus)" : " (off)")));
                Plugin.Logger.LogInfo($"Effekt-Profil '{prof.name}' (Volume '{v.name}'): {(names.Count > 0 ? string.Join(", ", names) : "leer")}");
            }
            if (!wantOff) continue;

            foreach (var comp in prof.components)
            {
                if (comp == null || !comp.active) continue;
                string tn = comp.GetIl2CppType().Name;
                if (Array.IndexOf(BlurTypes, tn) < 0) continue;
                comp.active = false;
                _disabledFx[comp.Pointer] = comp;
                Plugin.Logger.LogInfo($"Unschärfe-Effekt abgeschaltet: {tn} in '{prof.name}'");
            }
        }
    }

    private void RestoreBlur()
    {
        foreach (var comp in _disabledFx.Values)
        {
            try { if (comp != null) comp.active = true; } catch { }
        }
        _disabledFx.Clear();
    }

    // ---------- Texturschärfe ----------

    private int _texScanCounter;
    private readonly Dictionary<int, (Texture2D tex, float bias)> _texBias = new();
    private bool _anisoSet;
    private AnisotropicFiltering _origAniso;

    private void ApplyTextures()
    {
        int lvl = Plugin.Settings.TexSharp;
        if (lvl <= 0) return;
        float bias = lvl == 1 ? -0.5f : -1f;

        if (!_anisoSet)
        {
            _origAniso = QualitySettings.anisotropicFiltering;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(lvl == 1 ? 8 : 16, 16);
            _anisoSet = true;
        }

        int changed = 0;
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Texture2D>()))
        {
            var t = o?.TryCast<Texture2D>();
            if (t == null) continue;
            int id = t.GetInstanceID();
            if (_texBias.ContainsKey(id)) continue;
            if (t.mipmapCount <= 1) { _texBias[id] = (null, 0f); continue; } // ohne Mipmaps wirkt der Bias nicht
            _texBias[id] = (t, t.mipMapBias);
            t.mipMapBias = bias;
            changed++;
        }
        if (changed > 0) Plugin.Logger.LogInfo($"Texturschärfe: {changed} Texturen mit Mipmaps auf Bias {bias:0.0} gesetzt.");
    }

    private void RestoreTextures()
    {
        foreach (var kv in _texBias.Values)
        {
            try { if (kv.tex != null) kv.tex.mipMapBias = kv.bias; } catch { }
        }
        _texBias.Clear();
        if (_anisoSet)
        {
            try
            {
                QualitySettings.anisotropicFiltering = _origAniso;
                Texture.SetGlobalAnisotropicFilteringLimits(9, 16); // Unity-Standardwerte
            }
            catch { }
            _anisoSet = false;
        }
    }

    // ---------- Bildrate ----------

    private void ApplyFrameRate()
    {
        var s = Plugin.Settings;
        bool wantThrottle = s.BgFps > 0 && !Application.isFocused;
        int cap = s.FpsCap;

        if (wantThrottle && !_throttled)
        {
            SaveFps();
            _throttled = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = s.BgFps;
        }
        else if (!wantThrottle && _throttled)
        {
            _throttled = false;
            LoadFps();
        }

        if (!_throttled && cap > 0)
        {
            // Obergrenze nur anwenden, wenn das Spiel nicht schon niedriger begrenzt
            int cur = Application.targetFrameRate;
            if (!_capped) { SaveFps(); _capped = true; }
            if (QualitySettings.vSyncCount == 0 && (cur <= 0 || cur > cap)) Application.targetFrameRate = cap;
        }
    }

    private void SaveFps()
    {
        if (_capped) return; // Originalwerte sind schon gemerkt
        _savedFps = Application.targetFrameRate;
        _savedVsync = QualitySettings.vSyncCount;
    }

    private void LoadFps()
    {
        Application.targetFrameRate = _savedFps;
        QualitySettings.vSyncCount = _savedVsync;
    }

    private void RestoreFrameRate()
    {
        if (_throttled || _capped) LoadFps();
        _throttled = false;
        _capped = false;
    }

    private void RestoreAll()
    {
        RestoreBlur();
        RestoreTextures();
        _texScanCounter = 0;
        _touched = false;
        RestorePipeline();
        RestoreCameras();
        RestoreParticles();
        RestoreFrameRate();
    }

    // ---------- FPS-Anzeige und Zusammenfassung ----------

    private void MeasureFps()
    {
        float dt = Time.unscaledDeltaTime;
        _frames[_frameIdx] = dt;
        _frameIdx = (_frameIdx + 1) % _frames.Length;
        if (_frameCount < _frames.Length) _frameCount++;

        if (Time.unscaledTime < _nextFpsCalc || _frameCount < 10) return;
        _nextFpsCalc = Time.unscaledTime + 0.5f;

        float sum = 0f;
        var tmp = new float[_frameCount];
        for (int i = 0; i < _frameCount; i++) { tmp[i] = _frames[i]; sum += _frames[i]; }
        Array.Sort(tmp);
        int n = Math.Max(1, _frameCount / 100);
        float slow = 0f;
        for (int i = _frameCount - n; i < _frameCount; i++) slow += tmp[i];
        _fpsAvg = _frameCount / Mathf.Max(sum, 0.0001f);
        _fpsLow = n / Mathf.Max(slow, 0.0001f);
    }

    private void ShowBanner(string text)
    {
        _banner = text;
        _bannerUntil = Time.unscaledTime + 2.5f;
    }

    private void Dump()
    {
        var L = Plugin.Logger;
        L.LogInfo($"Low-PC-Modus: {(Plugin.Settings.LowPc ? "an" : "aus")}, FPS Ø {_fpsAvg:0}, 1 % tief {_fpsLow:0}, Bildschirm {Screen.width}x{Screen.height}, " +
                  $"Grafikkarte {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB), Prozessor {SystemInfo.processorType} ({SystemInfo.processorCount} Kerne), " +
                  $"RAM {SystemInfo.systemMemorySize} MB");
        if (_urp != null)
            L.LogInfo($"  Pipeline: Skala {_urp.renderScale:0.00} (vorher {_origScale:0.00}), Hochskalierung {_urp.upscalingFilter}, MSAA {_urp.msaaSampleCount}x, HDR {_urp.supportsHDR}, Texturstufe {QualitySettings.globalTextureMipmapLimit}");
        L.LogInfo($"  Bildrate: Ziel {Application.targetFrameRate}, VSync {QualitySettings.vSyncCount}, Kameras angepasst {_cams.Count}, Partikeleffekte reduziert {_particles.Count}");
        foreach (var cam in Camera.allCameras)
        {
            if (cam == null) continue;
            var d = cam.GetUniversalAdditionalCameraData();
            L.LogInfo($"  Kamera '{cam.name}': Nachbearbeitung {(d != null && d.renderPostProcessing)}, Kantenglättung {(d != null ? d.antialiasing.ToString() : "?")}, MSAA erlaubt {cam.allowMSAA}");
        }
    }

    private void OnGUI()
    {
        try { _menu?.OnGUI(); }
        catch (Exception e)
        {
            if (!_menuErrorLogged) { _menuErrorLogged = true; Plugin.Logger.LogError("Fehler im Menü: " + e); }
        }

        bool banner = _banner != null && Time.unscaledTime < _bannerUntil;
        if (!_showFps && !banner) return;
        try
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight, wordWrap = false, clipping = TextClipping.Overflow };
            }
            // Schrift richtet sich nach der Bildschirmauflösung und der Schriftstufe der Mod (Schalter A– / A+ auf der Leistungs-Seite)
            _style.fontSize = Schrift.Px(16f);
            float lh = Mathf.Ceil(_style.fontSize * 1.5f);
            float w = Mathf.Min(Screen.width - 20f, 34f * _style.fontSize);
            float y = Mathf.Round(8f * Schrift.Aufloesung);
            if (_showFps)
            {
                string t = (Spielsprache.Deutsch ? $"{_fpsAvg:0} FPS   1 % tief: {_fpsLow:0}" : $"{_fpsAvg:0} FPS   1 % low: {_fpsLow:0}") + (Plugin.Settings.LowPc ? (Spielsprache.Deutsch ? "   Low-PC an" : "   Low-PC on") : (Plugin.Settings.AnyActive ? (Spielsprache.Deutsch ? "   Einzeloptionen" : "   individual options") : "   original"));
                Shadowed(new Rect(Screen.width - w - 10f, y, w, lh), t, _fpsLow < 30f ? new Color(1f, 0.55f, 0.4f) : Color.white);
                y += lh;
            }
            if (banner) Shadowed(new Rect(Screen.width - w - 10f, y, w, lh), _banner, new Color(1f, 0.9f, 0.5f));
        }
        catch { /* Anzeige darf nie das Spiel stören */ }
    }

    private void Shadowed(Rect r, string text, Color c)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        float o = Mathf.Max(1f, Mathf.Round(_style.fontSize / 14f));
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, _style);
        GUI.color = c;
        GUI.Label(r, text, _style);
        GUI.color = Color.white;
    }

    private void OnDestroy() => RestoreAll();
}
