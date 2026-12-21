# 9 Kings Save Backup (`NineKingsSicherung.dll`, 1.1.0)

Backs up your save automatically every time the game starts and every time it saves, so a lost or broken run doesn't cost you everything.

- On game start, the current save is backed up before the game writes it again.
- While playing, the mod watches `GameSnapshot.json` in the save folder. After every save (once the file has been quiet for 3 seconds) it makes another backup.
- The newest 5 backups are kept.
- Backups go to `AppData\LocalLow\SadSocket\9Kings\Sicherungen` (the shared save folder of the game).

The **Saves** tab of the GameStar Mod Launcher lists the backups with time, king, year, lives, difficulty and enemies, and restores one with a click. Before restoring, the launcher backs up the current state too.

## Installation

Copy `NineKingsSicherung.dll` to `...\9 Kings\BepInEx\plugins\` and start the game (or use the GameStar Mod Launcher). The log shows `9 Kings Save Backup 1.1.0 loaded. Keeping 5 backups in ...`.

## Settings

File `BepInEx\config\nils.ninekings.sicherung.cfg`, section `[General]`:

- `AnzahlSicherungen`: how many backups are kept (the newest), default `5`
- `Ordner`: target folder of the backups; empty = subfolder `Sicherungen` in the save folder

## Restoring by hand

Quit the game, then copy the files of the backup you want from the `Sicherungen` folder back into `AppData\LocalLow\SadSocket\9Kings`. Only the current run (`GameSnapshot*.json`) is affected, not settings and unlocks.

## Uninstall

Delete `NineKingsSicherung.dll` from `BepInEx\plugins`. The backups stay in the `Sicherungen` folder until you delete them.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
