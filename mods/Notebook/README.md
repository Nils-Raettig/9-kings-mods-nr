# 9 Kings Low-PC Mode (`NineKingsNotebook.dll`, 1.7.1)

Less graphics load, so 9 Kings runs more smoothly on weak laptops (integrated graphics, little cooling).

The game itself only offers resolution, full screen, VSync and frame rate. The mod adds the settings Unity has internally but that are missing from the menu.

## What does the mod do?

**By default, nothing.** After installing, the game is unchanged.

All settings are in the **main menu** under the **Performance** button (above "Quit") and, during a run, in the **pause menu** (Esc), also under **Performance**. The page *Performance & Graphics* has switches, sliders and selection fields. Changes take effect immediately and are saved. Close the page with **BACK**, with **Esc** or by clicking next to it. In the pause menu, Esc only closes the page; the pause menu stays open.

The page fills the game window as far as possible, and all 14 settings fit on one page in two columns.

When Low-PC Mode is on, the sliders "Resolution scale" and "Particle effects" show the value that really applies (at most 70 % and 50 %). Your own value stays saved and applies again as soon as you turn the mode off.

At the bottom of the page, a green line shows what is **really** set right now (read from Unity), e.g. `Active now: Resolution 70 % (game 100 %) · MSAA 1x · HDR off · Particles 50 % · max. 60 FPS`. When you toggle Low-PC Mode in the menu, the mod also writes an `Applied: ...` line to the log.

**Note on Low-PC Mode:** the game already uses no MSAA and no HDR on its own, so these two parts of the mode change nothing (the page says so too). The visible effect comes mainly from the resolution scale and the particles, and the particles only matter in battle. The frame rate limit only applies when VSync is off in the game; with VSync the monitor already limits it.

There are two ways to save performance:

1. **The big switch `LowPCModus`** (or **F3** in the game) turns on a proven preset.
2. **Individual options**, which you can also use without the big switch. If both are on, the more economical value applies.

| Setting | Low-PC Mode | Individually (default) | Effect |
|---|---|---|---|
| Resolution scale | 0.7 | 1.0 (off) | The playing field is rendered at 70 % resolution and upscaled with FSR. That saves about half of the pixels, which is most of what slows down integrated graphics. |
| Anti-aliasing off | on | off | MSAA and camera anti-aliasing off. |
| HDR off | on | off | Saves memory bandwidth. Glow effects may look a bit flatter. |
| Particle effects | 50 % | 100 % | Only about every second particle effect (blood, explosions, sparks) is drawn. The flame of the Flame Tower always stays visible. Helps mostly in big battles. |
| Background frame rate | 15 | 0 (off) | Saves battery and heat when the window is not in front. |
| Frame rate limit | 60 | 0 (off) | A laptop that doesn't run at its limit gets less hot and throttles less often. |
| Supersampling | – | off | Individually only: resolution scale above 100 % (up to 200 %). The image is rendered larger and scaled down, so edges and details get much cleaner. Costs a lot of performance, only for strong PCs. |
| Blur effects off | – | off | Individually only: turns off depth of field, motion blur, chromatic aberration, film grain and lens distortion, if the game uses them. Bloom and colours stay. Which effects exist is written to the log (`Effekt-Profil ...`). |
| Texture sharpness | – | off | Individually only: light/strong. Unity picks sharper texture levels (mip bias -0.5 or -1) and filters anisotropically. Costs hardly any performance. Only affects textures with mipmaps; flat 2D graphics often have none. |
| Image sharpening | – | off | Individually only: sharpens the image with AMD FSR (RCAS), 0–100 %. Unity only enables FSR below 95 % resolution, so while sharpening the mod renders at no more than 94 %, which also saves a little performance. |
| Post-processing off | – | off | Individually only: turns off bloom and colour grading. Saves a lot, but changes the look. |
| Textures | – | full | Individually only: half texture resolution, for little graphics memory. |

Everything is changed in memory only. When you turn something off, the original values are restored; without the mod the game is exactly as before.

## Keys

- **Performance button in the main menu or pause menu (Esc)**: page with all settings.
- **F3**: Low-PC Mode on/off live, for direct comparison. The top right briefly shows what applies. This is not saved; switch the mode permanently in the menu.
- **Shift+F3**: FPS display at the top right on/off. It shows the average and "1 % low", i.e. how fast the slowest frames are. The second value shows stutters.
- **Shift+F10**: writes the state to the log (graphics card, CPU, RAM, pipeline values, cameras).
- **Text [A–] 100 % [A+]** at the top right of the page: makes the text of the page and the FPS display smaller or larger in 10 % steps (60 % to 250 %). Saved as `Schriftgroesse` in section `[1 - General]` (1 = default, 1.2 = 20 % larger).

## Installation

Copy `NineKingsNotebook.dll` to `...\9 Kings\BepInEx\plugins\` and start the game (or use the 9 Kings Mod Launcher). `BepInEx\LogOutput.log` then contains `9 Kings Low-PC Mode 1.7.0 geladen. Low-PC-Modus: aus ...` (the start line is German in both versions). In the main menu the line `Button 'Performance' added to the main menu.` follows.

Works best together with **StutterFix**, which removes the stutters caused by achievement calls.

## Tips for laptops

1. Plug in the power supply and choose the Windows power mode "Best performance". On battery, many laptops throttle the graphics a lot.
2. In the game menu, set a fixed frame rate (e.g. 60) or VSync instead of "unlimited".
3. Set `LowPCModus = true` or press F3 in the game.
4. Still too slow: additionally `Aufloesungsskala = 0.55`, then `NachbearbeitungAus = true`.
5. If the text looks blurry, the game's interface is being scaled too. Then don't lower `Aufloesungsskala` any further in Low-PC Mode and use the other options instead.

## Settings

File `BepInEx\config\nils.ninekings.notebook.cfg` (created on first start; example of the German version: `nils.ninekings.notebook.cfg.example-de`). Sections in the English version: `[1 - General]`, `[2 - Graphics]`, `[3 - Particles]`, `[4 - Frame rate]`. Changes take effect after restarting the game; settings changed on the Performance page take effect immediately.

## Uninstall

Delete `NineKingsNotebook.dll` from `BepInEx\plugins`.

## How it works

- Resolution scale, upscaling, MSAA, HDR: directly on the active `UniversalRenderPipelineAsset` (URP, Unity 6000.3). If the asset changes, it is picked up again.
- Cameras: `UniversalAdditionalCameraData.renderPostProcessing` / `antialiasing`, `Camera.allowMSAA`.
- Particles: the setters for `maxParticles` and the emission rate were stripped from the game build (IL2CPP stripping). So the mod hides the `ParticleSystemRenderer` of whole effects instead. A fixed hash of the object ID of the top particle system decides which effect stays visible; effects below a `FlameTower` are never hidden. It searches every 3 seconds with `FindObjectsByType`, including inactive pool objects.
- Blur effects: in `Volume.sharedProfile.components`, the types DepthOfField, MotionBlur, ChromaticAberration, FilmGrain and LensDistortion are set to `active = false` and restored when turned off.
- Texture sharpness: `Texture.mipMapBias` of all loaded `Texture2D` with mipmaps (new ones searched about every 12 s), `QualitySettings.anisotropicFiltering = ForceEnable`, `Texture.SetGlobalAnisotropicFilteringLimits`.
- Supersampling: `renderScale` up to 2.0; FSR sharpening does not apply then.
- Sharpening: `fsrOverrideSharpness`/`fsrSharpness` on the URP asset; upscaling is set to FSR and the scale to at most 0.94 (URP treats values above 0.95 as 1.0).
- Menu: copy of `MainMenuUI_Main._mainMenuPanel.optionsBtn`, inserted before `quitBtn` like in the Statistics mod. The page is drawn with IMGUI (TauSans, rounded boxes via `GUI.DrawTexture` with corner radius).
- Pause menu: copy of a button from `GameplayUI.PauseMenu.m_MainPanel` (preferably the options button), placed before the menu/quit button. Esc while the page is open: Harmony prefix on `GameplayUI_PauseMenu.SwitchVisibility`/`Hide`, so only the page closes.
- Frame rate: `Application.targetFrameRate` / `QualitySettings.vSyncCount`; the game's values are remembered and restored.
- Text size: same rule for all mods — base size at 1080p times screen height/1080; below 1080p the text shrinks only with the square root (720p = 82 %), and no text is smaller than 14 px at 1080p.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
