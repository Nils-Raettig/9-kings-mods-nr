# 9 Kings Mods and Mod Launcher

**Made for single player.** Please turn the mods off before you play multiplayer. The Speed Mod in particular has no place there.

🇩🇪 [Deutsche Version](README.de.md)

Seven mods for the strategy game **9 Kings** (Sad Socket) and a launcher that starts the game and turns the mods on and off with check boxes. Every mod and the launcher come in an English and a German version.

> [!IMPORTANT]
> **Made for single player.** Please turn the mods off before you play multiplayer. The Speed Mod in particular has no place there.

> [!NOTE]
> **Sad Socket, the developer of 9 Kings, knows about this mod project and is fine with it.** This is still an unofficial fan project, not made or supported by Sad Socket – please report problems with the mods here, not to the developers.

> Made with the help of AI (Claude).

<img width="1267" height="924" alt="launcher" src="https://github.com/user-attachments/assets/f6671e4d-7d01-478e-872c-13668e03405a" />
<img width="1922" height="1112" alt="9 Kings Mod - 2 Infos im Spiel" src="https://github.com/user-attachments/assets/2ec02814-d3b6-41f4-abe7-12f48e8cc553" />
<img width="1922" height="1112" alt="9 Kings Mod - 2 Statistik" src="https://github.com/user-attachments/assets/e914d651-2e93-4694-8190-5c92266b4112" />
<img width="1922" height="1112" alt="9 Kings Mod - 3 Neue Grafikoptionen" src="https://github.com/user-attachments/assets/4d9adf03-7c1a-4e0d-9c01-effa39012bd5" />
<img width="1922" height="1112" alt="9 Kings Mod - 4 Ablagestapel" src="https://github.com/user-attachments/assets/598a8312-22d5-4bcc-89fc-ac08ea46bc35" />



## The mods

| Mod | File | Version | What it does |
|---|---|---|---|
| [Tile Info](mods/FeldAnzeige) | `NineKingsFeldAnzeige.dll` | 3.27.0 | Shows name, type and upgrade level as stars (e.g. ★★★☆☆ 3/5) on every occupied tile, plus the unit count for troops. Readable damage numbers, percentage view compared to the best tile (F2), coloured tile highlights while dragging a card, turquoise highlight for everything a pending blessing affects. |
| [Statistics](mods/Statistik) | `NineKingsStatistik.dll` | 1.22.0 | "Statistics" button in the main menu, the pause menu and the menu at the end of a run (or F4): level, highest win, runs, most years, unlocked perks and play time for each of the nine kings. Further pages show a ranking of the kings with enemies, damage, gold and most played card, and the Joker. |
| [Perk Shelf](mods/Ablage) | `NineKingsAblage.dll` | 1.13.0 | Two shelves "Not" and "Maybe" in the perk selection before a run, so the long row stays easy to scan. |
| [Low-PC Mode](mods/Notebook) | `NineKingsNotebook.dll` | 1.7.0 | Less graphics load for weak PCs and laptops: resolution scale, particles, frame rate limit and more on the "Performance" page. F3 toggles it live. |
| [Speed Mod](mods/SpeedMod) | `NineKingsSpeedMod.dll` | 1.5.1 | Two extra speed rows: TILES (everything outside battle) and BATTLE, each 1x to 50x. |
| [StutterFix](mods/RuckelFix) | `NineKingsRuckelFix.dll` | 1.0.0 | Fixes stutters in big late-game battles, where the game tries thousands of times to unlock an achievement and writes expensive log lines. |
| [Save Backup](mods/Sicherung) | `NineKingsSicherung.dll` | 1.2.0 | Backs up your save automatically every time the game starts and saves. The launcher can restore the backups. |

There is also [`NineKingsSpielstandOrdner.dll`](mods/SpielstandOrdner) (1.0.0), a small helper mod of the launcher for separate saves per game version. It does not appear in the mod list.

Each mod folder has a guide (`README.md`) and an example config.

## 9 Kings Mod Launcher

A Windows program that starts 9 Kings and manages the mods:

- finds the GOG version, the Steam version and the Steam demo on its own,
- turns mods on and off with check boxes and explains every mod,
- installs BepInEx and all mods into a game version that lacks them,
- restores backups of the Save Backup mod and manages separate or shared saves,
- shows a progress window during the very first start with BepInEx.

Details: [`launcher/EN/README.md`](launcher/EN/README.md).

## Installation

### With the launcher

The ready-made packages are under [**Releases**](../../releases/latest): `9-Kings-Mod-Launcher_1.22.3_EN.zip` (English) or `9-Kings-Mod-Launcher_1.22.3_DE.zip` (German). Unzip the folder anywhere and start `9-Kings-Mod-Launcher.exe`. If BepInEx and the mods are missing in the chosen game version, the launcher offers to install them.

**Language in the game:** the mods' texts follow the language set in the game's menu, also when it is changed while the game is running. They are German when the game is in German and English in every other language. It doesn't matter whether the English or the German version is installed. The version only decides the language of the launcher, the config files and the log.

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
