# 9 Kings Mods and Mod Launcher

🇩🇪 [Deutsche Version](README.de.md)

Ten mods for the strategy game **9 Kings** (Sad Socket) and a launcher that starts the game and turns the mods on and off with check boxes. Every mod and the launcher come in an English and a German version.

> [!IMPORTANT]
> **Made for single player.** Please turn the mods off before you play multiplayer. The Speed Mod in particular has no place there.

> [!NOTE]
> **Sad Socket, the developer of 9 Kings, knows about this mod project and is fine with it.** This is still an unofficial fan project, not made or supported by Sad Socket – please report problems with the mods here, not to the developers.

> Made with the help of AI (Claude).

<img width="1920" alt="9 Kings Mod Launcher with ten quality-of-life mods" src="docs/images/title.png" />
<img width="1922" height="1112" alt="Screenshot 2026-12-23 193342" src="https://github.com/user-attachments/assets/13aab056-80c1-4111-b4a6-2e1007b6c050" />
<img width="1040" alt="Launcher: list of all mods with their versions" src="docs/images/launcher-mods-en.png" />
<img width="1040" alt="Launcher: saves listed by run, with the backups of each run" src="docs/images/launcher-saves-en.png" />
<img width="1920" height="1080" alt="3" src="https://github.com/user-attachments/assets/e016048a-4c2d-4d4d-9702-060963414f2e" />
<img width="1920" height="1080" alt="4" src="https://github.com/user-attachments/assets/1a9d8aea-b354-4f40-8eec-b9b0e74ad7a7" />
<img width="1920" height="1080" alt="5" src="https://github.com/user-attachments/assets/5ea8d9f1-d06f-481d-bb76-e736093ef28b" />
<img width="1920" height="1080" alt="6" src="https://github.com/user-attachments/assets/fc169909-92e0-4daa-8429-7be3d99c4e80" />
<img width="1920" height="1080" alt="7" src="https://github.com/user-attachments/assets/14305904-da90-4fdb-bc56-c16c55ed5d3d" />

## The mods

> [!WARNING]
> **The battle prediction is work in progress.** With "Total strength vs. enemy", Tile Info estimates how a battle will turn out. It cannot give you a fully reliable prediction: the estimate can be wrong, sometimes by a lot. It will be improved further.

| Mod | File | Version | What it does |
|---|---|---|---|
| [Tile Info](mods/FeldAnzeige) | `NineKingsFeldAnzeige.dll` | 3.91.0 | Shows name, type and upgrade level as stars (e.g. ★★★☆☆ 3/5) on every occupied tile, plus the unit count for troops. Readable damage numbers, percentage view compared to the best tile (F2), current and past effects of support buildings on hover, coloured tile highlights while dragging a card, turquoise highlight for everything a pending blessing affects. Before and during battles, panels with troops, health and damage of both armies including a battle prediction (work in progress, not reliable). |
| [Statistics](mods/Statistik) | `NineKingsStatistik.dll` | 1.27.1 | "Statistics" button in the main menu, the pause menu and the menu at the end of a run (or F4): level, highest win, runs, most years, unlocked perks and play time for each of the nine kings. Further pages show a ranking of the kings with enemies, damage, gold and most played card, and the Joker. |
| [Perk Shelf](mods/Ablage) | `NineKingsAblage.dll` | 1.14.0 | Two shelves "Not" and "Maybe" in the perk selection before a run, so the long row stays easy to scan. Save a setup as the default and load it for any king. |
| [Low-PC Mode](mods/Notebook) | `NineKingsNotebook.dll` | 1.7.1 | Less graphics load for weak PCs and laptops: resolution scale, particles, frame rate limit and more on the "Performance" page. F3 toggles it live. |
| [Speed Mod](mods/SpeedMod) | `NineKingsSpeedMod.dll` | 1.20.2 | Three extra speed rows, each 1x to 50x: Effect speed (effects before a battle until the troops are in position), Battle speed (the battle itself) and Everything else (outside effects and battle). A fourth row slows the battle down by the same steps. Plus the switch Skip battle (calculated as usual, but over as fast as possible). Battles can be paused by button or automatically before they start or after 1 or 2 s. |
| [StutterFix](mods/RuckelFix) | `NineKingsRuckelFix.dll` | 1.0.0 | Fixes stutters in big late-game battles, where the game tries thousands of times to unlock an achievement and writes expensive log lines. |
| [Parallel Runs](mods/Runs) | `NineKingsRuns.dll` | 1.1.1 | Up to five runs at the same time: "All runs" button in the singleplayer menu. A new run parks the current one instead of overwriting it. Also saves up to five quests and protects your run from multiplayer matches. |
| [Save Guard](mods/Schutz) | `NineKingsSchutz.dll` | 1.2.0 | Prevents a save in which the troops' stats have dropped to 0 from overwriting the last save without errors, also for quests saved by Parallel Runs. If the stats stay at 0, a notice in the game shows the affected tiles. |
| [Save Backup](mods/Sicherung) | `NineKingsSicherung.dll` | 1.4.2 | Backs up your save automatically every time the game starts and saves, the five newest years per run in progress. Saves with zeroed stats are marked as broken and never push out a healthy backup. The launcher can restore the backups. |
| [Card History](mods/Kartenverlauf) | `NineKingsKartenverlauf.dll` | 1.0.0 | Records the year, the target tile and the values of all affected tiles before and after for every card played and every decree picked, in one table for Excel per run. |

There is also [`NineKingsSpielstandOrdner.dll`](mods/SpielstandOrdner) (1.0.0), a small helper mod of the launcher for separate saves per game version. It does not appear in the mod list.

Each mod folder has a guide (`README.md`) and an example config.

## 9 Kings Mod Launcher

A Windows program that starts 9 Kings and manages the mods:

- finds the GOG version, the Steam version and the Steam demo on its own,
- turns mods on and off with check boxes and explains every mod,
- installs BepInEx and all mods into a game version that lacks them,
- lists your saves by run (active, parked, quests, earlier), restores backups of the Save Backup mod and deletes runs you no longer need,
- manages separate or shared saves per game version, including parked runs and quests,
- shows a progress window while installing or reinstalling the mods and during the very first start with BepInEx.

Details: [`launcher/EN/README.md`](launcher/EN/README.md).

## Installation

### With the launcher

The ready-made packages are under [**Releases**](../../releases/latest): `9-Kings-Mod-Launcher_1.30.0_EN.zip` (English) or `9-Kings-Mod-Launcher_1.30.0_DE.zip` (German). Unzip the folder anywhere and start `9-Kings-Mod-Launcher.exe`. If BepInEx and the mods are missing in the chosen game version, the launcher offers to install them.

**Language in the game:** the mods' texts follow the language set in the game's menu, also when it is changed while the game is running. They are German when the game is in German and English in every other language. It doesn't matter whether the English or the German version is installed. The version only decides the language of the launcher, the config files and the log.

### False alarm from Windows Defender

Windows may warn you when you download, start or install the launcher and the mods, or move a file to quarantine. We consider this a false alarm. There are three different messages:

- **"Windows protected your PC" (SmartScreen):** the launcher has no paid code-signing certificate, so Windows doesn't know its publisher. For unsigned programs, [every new version starts without any reputation](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation), even if the previous one was fine. The message says that the file is unknown, not that a virus was found. **More info** → **Run anyway** starts the launcher.
- **Cloud security scan:** Windows Defender may say that it has to run a cloud security scan first, sometimes worded as if your organization required it. [It does this with unfamiliar programs from the internet](https://support.microsoft.com/en-us/security/what-is-a-cloud-security-scan): the file is held while Microsoft's cloud service checks it. This doesn't mean that a virus was found. The check usually doesn't take long. Wait for it to finish, then start the launcher again if it doesn't open by itself.
- **"Threat found" (virus scanner):** the mods need the mod loader BepInEx. The launcher copies its files into the game folder, including a `version.dll` that the game loads when it starts. This is how BepInEx gets its code and the mods into the running game. Some malware uses the same technique, so virus scanners can flag it based on behaviour alone.

If a file was blocked:

1. Only use downloads from the [Releases](../../releases) of this repository. GitHub shows a SHA-256 checksum next to each file there. You can compare it with your ZIP in PowerShell: `Get-FileHash <file>.zip`
2. Open **Windows Security** → **Protection history** and check which file is affected. If it belongs to the launcher or the mods and you trust it, [restore it and choose **Allow on device**](https://support.microsoft.com/windows/protection-history-f1e5fd95-09b4-46d1-b8c7-1059a1e09708).
3. Then unzip the download again and choose **Reinstall mods …** in the launcher, so that no file is missing from the launcher or the game folder.

Please don't turn Windows Defender off. If you are unsure, leave the file blocked and [open an issue](../../issues) with the name of the detection and the file. The source code of the launcher and the mods is in this repository, so you can check it or [build it yourself](#building).

### By hand

1. Download **BepInEx 6** for Unity IL2CPP (Windows x64). The launcher's mod package uses build `6.0.0-be.788`: <https://builds.bepinex.dev/projects/bepinex_be>
2. Unzip it into the 9 Kings game folder (where `9Kings.exe` is) and start the game once. BepInEx creates its folders. The first start takes a few minutes.
3. Copy the mod DLLs you want to `<game folder>\BepInEx\plugins\`.
4. After the first start, each mod's settings are in `<game folder>\BepInEx\config\nils.ninekings.*.cfg`.

BepInEx itself is not part of this repository. It is licensed under the LGPL-2.1 and provided by the BepInEx team: <https://github.com/BepInEx/BepInEx>

## Building

### Mods

Requirements: .NET SDK 6 or newer and a game installation in which BepInEx 6 has run once (so that `BepInEx\interop\` exists). The mods are built against the files of that installation; the game files themselves are not in the repository.

```
cd mods\FeldAnzeige\EN
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

`GameDir` is the game folder. Build in the `DE` folder for the German version.

### Launcher

The launcher only needs the C# compiler that comes with Windows (.NET Framework 4.x):

```
launcher\EN\build.cmd
```

The program icon (`src\spiel.ico`) is the game's icon and therefore not in the repository. Without it, `build.cmd` builds the launcher without its own icon. The game's pixel font (TauSans) is not included either; the launcher reads it from the game files on first start.

## Layout

```
launcher/
  DE/  EN/            launcher source (C#, WinForms) and build.cmd
mods/
  <Mod>/
    README.md         guide
    DE/  EN/          source of the German and English version with .csproj
    EN/translation/   translation tables (strings.tsv, en.tsv, manuell.tsv)
    ANLEITUNG.de.md   German guide
    *.cfg.example-de  example settings (German version)
  SpielstandOrdner/   launcher helper mod
docs/images/          pictures for the READMEs
tools/translation/    PowerShell scripts for the English version
```

## How the English version is made

Texts shown in the game are in the code in both languages in both versions: `Spielsprache.Deutsch ? "…" : "…"`. Please add new texts the same way, identically in `DE` and `EN`.

For the config file and the log, the German source is the original. The English texts are generated from it:

1. `tools\translation\extrahieren.ps1 -Von mods\<Mod>\DE -Aus strings.tsv` collects all texts.
2. `en.tsv` holds the translation for each number, `manuell.tsv` lists places adjusted by hand (e.g. number format).
3. `tools\translation\anwenden.ps1 -Liste strings.tsv -Uebers en.tsv -Von mods\<Mod>\DE -Nach mods\<Mod>\EN` writes the translated sources.

Config setting names (e.g. `Groesse`) are the same in both versions; section names and descriptions are translated.

## Notes

- **Sad Socket, the developer of 9 Kings, knows about this mod project and is fine with it.** It is still an unofficial fan project: it is not made, maintained or supported by Sad Socket. Please report problems with the mods here, not to the developers. No game files are included.
- The mods don't change any game files. To remove them, delete the DLLs from `BepInEx\plugins` or untick them in the launcher.
- Made with the help of AI (Claude).

## License

MIT, see [LICENSE](LICENSE).
