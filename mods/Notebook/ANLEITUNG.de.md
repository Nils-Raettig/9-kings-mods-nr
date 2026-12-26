# 9 Kings Low-PC-Modus

Weniger Grafiklast, damit 9 Kings auf schwachen Notebooks (Onboard-Grafik, wenig Kühlung) flüssiger läuft.

Das Spiel selbst bietet nur Auflösung, Vollbild, VSync und Bildrate an. Die Mod stellt zusätzlich die Dinge ein, die Unity intern hat, aber im Menü fehlen.

#### Was macht die Mod?

**Standardmäßig nichts.** Nach der Installation ist das Spiel unverändert.

Alle Einstellungen findest du im **Hauptmenü** unter dem Knopf **Leistung** (über „Beenden“) und während eines Durchgangs im **Pause-Menü** (Esc), ebenfalls unter **Leistung**. Dort gibt es Schalter, Regler und Auswahlfelder. Änderungen wirken sofort und werden gespeichert. Schließen kannst du die Seite mit **Zurück**, mit **Esc** oder per Klick daneben. Im Pause-Menü schließt Esc nur die Seite, das Pause-Menü bleibt offen.

Ist der Low-PC-Modus an, zeigen die Regler „Auflösungsskala“ und „Partikeleffekte“ den Wert, der wirklich gilt (höchstens 70 % bzw. 50 %). Dein eigener Wert bleibt gespeichert und gilt wieder, sobald du den Modus ausschaltest.

Unten auf der Seite steht in Grün, was gerade **wirklich** eingestellt ist (aus Unity gelesen), z.B. `Jetzt aktiv: Auflösung 70 % (Spiel 100 %) · MSAA 1x · HDR aus · Partikel 50 % · max. 60 FPS`. Beim Umschalten des Low-PC-Modus im Menü schreibt die Mod außerdem eine Zeile `Angewendet: ...` ins Log.

**Hinweis zum Low-PC-Modus:** Das Spiel nutzt von sich aus schon kein MSAA und kein HDR. Diese beiden Teile des Modus ändern deshalb nichts (die Seite sagt das auch). Sichtbar wirken vor allem die Auflösungsskala und die Partikel, und die Partikel nur im Kampf. Die Bildraten-Obergrenze greift nur, wenn VSync im Spiel aus ist. Mit VSync begrenzt schon der Bildschirm.

Es gibt zwei Wege, Leistung zu sparen:

1. **Der große Schalter `LowPCModus`** (oder im Spiel **F3**) schaltet eine bewährte Voreinstellung ein.
2. **Einzeloptionen**, die du auch ohne den großen Schalter nutzen kannst. Ist beides an, gilt jeweils der sparsamere Wert.

| Einstellung | Low-PC-Modus | Einzeln (Standard) | Wirkung |
|---|---|---|---|
| Auflösungsskala | 0.7 | 1.0 (aus) | Das Spielfeld wird mit 70 % der Auflösung berechnet und per FSR hochgerechnet. Das spart rund die Hälfte der Pixel, also das meiste, was eine Onboard-Grafik bremst. |
| Kantenglättung aus | an | aus | MSAA und Kamera-Kantenglättung aus. |
| HDR aus | an | aus | Spart Speicherbandbreite. Leuchteffekte wirken evtl. etwas flacher. |
| Partikel | 50 % | 100 % | Nur noch etwa jeder zweite Partikeleffekt (Blut, Explosionen, Funken) wird gezeichnet. Die Flamme des Flammenturms bleibt immer sichtbar. Hilft vor allem in großen Kämpfen. |
| Bildrate im Hintergrund | 15 | 0 (aus) | Spart Akku und Hitze, wenn das Fenster nicht vorne ist. |
| Bildraten-Obergrenze | 60 | 0 (aus) | Ein Notebook, das nicht am Anschlag läuft, wird weniger heiß und drosselt seltener seinen Takt. |
| Supersampling | – | aus | Nur einzeln: Auflösungsskala über 100 % (bis 200 %). Das Bild wird größer berechnet und verkleinert, Kanten und Details werden deutlich sauberer. Kostet viel Leistung, nur für starke Rechner. |
| Unschärfe-Effekte aus | – | aus | Nur einzeln: schaltet Tiefen- und Bewegungsunschärfe, Farbsäume (chromatische Aberration), Filmkorn und Linsenverzerrung ab, falls das Spiel sie nutzt. Bloom und Farben bleiben. Welche Effekte es gibt, steht im Log (`Effekt-Profil ...`). |
| Texturschärfe | – | aus | Nur einzeln: leicht/stark. Unity wählt schärfere Texturstufen (Mip-Bias -0,5 bzw. -1) und filtert anisotrop. Kostet kaum Leistung. Wirkt nur auf Texturen mit Mipmaps; flache 2D-Grafiken haben oft keine. |
| Bildschärfe | – | aus | Nur einzeln: schärft das Bild mit AMD FSR (RCAS) nach, 0–100 %. Unity schaltet FSR erst unter 95 % Auflösung ein. Deshalb rechnet die Mod beim Schärfen mit höchstens 94 %, was nebenbei auch etwas Leistung spart. |
| Nachbearbeitung aus | – | aus | Nur einzeln: schaltet Bloom und Farbkorrektur ab. Spart viel, verändert aber den Look. |
| Texturstufe | – | 0 | Nur einzeln: 1 = halbe Texturauflösung, bei wenig Grafikspeicher. |

Alles wird nur im Arbeitsspeicher geändert. Beim Ausschalten werden die Originalwerte zurückgesetzt, ohne Mod ist das Spiel genau wie vorher.

 Tasten

- **Knopf „Leistung“ im Hauptmenü oder im Pause-Menü (Esc)**: Seite mit allen Einstellungen.
- **F3**: Low-PC-Modus live an/aus, zum direkten Vergleichen. Oben rechts erscheint kurz, was gerade gilt. Das wird nicht gespeichert. Dauerhaft schaltest du den Modus im Menü um.
- **Shift+F3**: FPS-Anzeige oben rechts ein/aus. Sie zeigt den Durchschnitt und „1 % tief“, also wie schnell die langsamsten Bilder sind. Der zweite Wert zeigt Ruckler.
- **Shift+F10**: schreibt den Zustand ins Log (Grafikkarte, Prozessor, RAM, Pipeline-Werte, Kameras), passend zu den anderen Shift+F10-Dumps.

## Installation

`NineKingsNotebook.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log (`BepInEx\LogOutput.log`) stehen dann
`9 Kings Low-PC-Modus 1.3.1 geladen. Low-PC-Modus: aus ...`. Im Hauptmenü folgt `Knopf 'Leistung' im Hauptmenü eingefügt.`, beim ersten Esc im Durchgang `Knopf 'Leistung' im Pause-Menü eingefügt (...)`. Sobald etwas aktiv ist, folgt eine Zeile `Grafik vorher: ...` mit den Originalwerten.

Am besten zusammen mit dem **RuckelFix** verwenden, der die Ruckler durch die Erfolgs-Aufrufe behebt.

## Empfehlungen fürs Notebook

1. Netzteil anschließen und in Windows den Energiemodus „Beste Leistung“ wählen. Im Akkubetrieb drosseln viele Notebooks die Grafik stark.
2. Im Spielmenü eine feste Bildrate (z.B. 60) oder VSync einstellen statt „unbegrenzt“.
3. `LowPCModus = true` setzen oder im Spiel F3 drücken.
4. Ist es immer noch zu langsam: zusätzlich `Aufloesungsskala = 0.55`, dann `NachbearbeitungAus = true`.
5. Wirkt die Schrift unscharf, ist die Bedienoberfläche des Spiels mitskaliert. Dann im Low-PC-Modus `Aufloesungsskala` nicht weiter senken und lieber die anderen Optionen nutzen.

## Einstellungen

Datei `BepInEx\config\nils.ninekings.notebook.cfg` (entsteht beim ersten Start, Vorlage: `nils.ninekings.notebook.cfg.beispiel`). Änderungen wirken nach einem Neustart des Spiels.

## Deinstallieren

`NineKingsNotebook.dll` aus `BepInEx\plugins` löschen.

## Technisch

- Auflösungsskala, Hochskalierung, MSAA, HDR: direkt am aktiven `UniversalRenderPipelineAsset` (URP, Unity 6000.3). Wechselt das Asset, wird es neu erfasst.
- Kameras: `UniversalAdditionalCameraData.renderPostProcessing` / `antialiasing`, `Camera.allowMSAA`.
- Partikel: Die Setter für `maxParticles` und die Emissionsrate hat das Spiel beim Bauen weggekürzt (IL2CPP-Stripping). Deshalb blendet die Mod stattdessen den `ParticleSystemRenderer` ganzer Effekte aus. Welcher Effekt sichtbar bleibt, entscheidet ein fester Hash der Objekt-ID des obersten Partikelsystems; Effekte unter einem `FlameTower` werden nie ausgeblendet. Gesucht wird alle 3 Sekunden mit `FindObjectsByType`, inaktive Pool-Objekte eingeschlossen.
- Unschärfe-Effekte: `Volume.sharedProfile.components`, Typen DepthOfField, MotionBlur, ChromaticAberration, FilmGrain, LensDistortion werden auf `active = false` gesetzt und beim Ausschalten zurückgesetzt.
- Texturschärfe: `Texture.mipMapBias` aller geladenen `Texture2D` mit Mipmaps (alle ~12 s nach neuen gesucht), `QualitySettings.anisotropicFiltering = ForceEnable`, `Texture.SetGlobalAnisotropicFilteringLimits`.
- Supersampling: `renderScale` bis 2.0; die FSR-Schärfe greift dabei nicht.
- Schärfe: `fsrOverrideSharpness`/`fsrSharpness` am URP-Asset, Hochskalierung wird dafür auf FSR gestellt und die Skala auf höchstens 0.94 (URP behandelt Werte über 0.95 als 1.0).
- Menü: Kopie von `MainMenuUI_Main._mainMenuPanel.optionsBtn`, eingefügt vor `quitBtn` wie bei der Statistik-Mod. Die Seite wird mit IMGUI gezeichnet (TauSans, abgerundete Kästen über `GUI.DrawTexture` mit Eckenradius, kein `DrawTextureWithTexCoords`).
- Pause-Menü: Kopie eines Knopfes aus `GameplayUI.PauseMenu.m_MainPanel` (bevorzugt der Optionen-Knopf), eingereiht vor dem Menü/Beenden-Knopf. Esc bei offener Seite: Harmony-Prefix auf `GameplayUI_PauseMenu.SwitchVisibility`/`Hide`, damit nur die Seite schließt. Einmal pro Durchgang stehen alle Pause-Menü-Knöpfe im Log (`Pause-Menü-Knöpfe: ...`).
- Bildrate: `Application.targetFrameRate` / `QualitySettings.vSyncCount`, die Werte des Spiels werden gemerkt und zurückgesetzt.


## Schriftgröße (neu in 1.4.0)

Alle Mods wählen ihre Schriftgröße nach derselben Regel: Grundgröße bei 1080p mal Bildschirmhöhe/1080 (1440p = 133 %, 2160p = 200 %). Unter 1080p schrumpft die Schrift nur mit der Wurzel mit (720p = 82 %), und kein Text wird kleiner als 14 px bei 1080p.

Oben rechts auf der Seite *Leistung & Bild* steht **Schrift [A–] 100 % [A+]**. Die Schalter machen die Schrift der Seite und der FPS-Anzeige in 10-%-Schritten kleiner oder größer (60 % bis 250 %). Text wird jetzt in echter Bildschirmauflösung gezeichnet und ist dadurch auch auf hochauflösenden Bildschirmen scharf. Passt ein Text bei großer Schrift nicht mehr in seine Zeile, wird er passend verkleinert, aber nie kleiner als ohne Schriftstufe. Die FPS-Anzeige oben rechts richtet sich jetzt ebenfalls nach der Auflösung (vorher fest 16 px).

Die Stufe wird gespeichert: Eintrag `Schriftgroesse` im Abschnitt `[1 - Allgemein]` der .cfg (1 = Standard, 1.2 = 20 % größer).

Bauen ohne .NET SDK: Roslyn-Compiler aus dem NuGet-Paket microsoft.net.compilers.toolset (tasks\net472\csc.exe) mit /nostdlib gegen die DLLs in `9 Kings\dotnet` sowie die Referenzen aus der .csproj (BepInEx\core, BepInEx\interop).


## Größere Schrift (neu in 1.5.0)

Die Seite *Leistung & Bild* hat jetzt standardmäßig deutlich größere Schrift (Namen 27 statt 21 px, Erklärungen 19 statt 15 px, Werte 23 statt 19 px bei 1080p) und dafür zwei Spalten mit je 7 Einstellungen. Die Erklärungen brechen um. A– / A+ oben rechts wirken zusätzlich.

## Größere Schrift auf der Leistungsseite (neu in 1.6.0)

Die Seite füllt das Spielfenster so weit wie möglich, alle 14 Einstellungen bleiben auf einer Seite. Die Grundschriften sind größer (Namen 32, Beschreibungen 23, Werte 27 statt 27/19/23), die Bedienelemente schmaler, damit die Beschreibungen mehr Platz haben. Bei höheren Fenstern (z. B. 16:10) werden die Zeilen höher.
