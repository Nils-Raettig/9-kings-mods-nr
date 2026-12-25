# 9 Kings Save Backup (`NineKingsSicherung.dll`, 1.4.1)

Backs up your save automatically every time the game starts and every time it saves, so a lost or broken run doesn't cost you everything.

- On game start, the current save is backed up before the game writes it again.
- While playing, the mod watches `GameSnapshot.json` in the save folder. After every save (once the file has been quiet for 3 seconds) it makes another backup.
- The newest 5 backups of every run in progress are kept, including runs parked by Parallel Runs. Finished runs share another 5.
- Saves in which the troops' stats have dropped to 0 get the suffix `_DEFEKT`. They don't count towards the 5 and never push out a healthy backup, only the newest 2 of them are kept. On start the mod also marks such backups made by earlier versions. The launcher shows them as broken.
- Backups go to the `Sicherungen` subfolder of the save folder the game is using: normally `AppData\LocalLow\SadSocket\9Kings\Sicherungen`. If you set up a separate save for a game version in the 9 Kings Mod Launcher, the mod reads the folder name from `BepInEx\config\nils.ninekings.spielstandordner.txt` and backs up that version's folder instead (e.g. `SadSocket\9Kings Demo\Sicherungen`). That is also where the launcher's **Saves** tab looks for them.

The **Saves** tab of the 9 Kings Mod Launcher lists the backups with time, king, year, lives, difficulty and enemies, and restores one with a click. Before restoring, the launcher backs up the current state too.

## Installation

Copy `NineKingsSicherung.dll` to `...\9 Kings\BepInEx\plugins\` and start the game (or use the 9 Kings Mod Launcher). The log shows `9 Kings Save Backup 1.4.1 loaded. Keeping 5 backups per run in ...`.

## Settings

File `BepInEx\config\nils.ninekings.sicherung.cfg`, section `[General]`:

- `AnzahlSicherungen`: how many backups are kept per run (the newest), default `5`
- `Ordner`: target folder of the backups; empty = subfolder `Sicherungen` in the save folder in use

## Restoring by hand

Quit the game, then copy the files of the backup you want from the `Sicherungen` folder back into the save folder (normally `AppData\LocalLow\SadSocket\9Kings`). Only the current run (`GameSnapshot*.json`) is affected, not settings and unlocks.

## Uninstall

Delete `NineKingsSicherung.dll` from `BepInEx\plugins`. The backups stay in the `Sicherungen` folder until you delete them.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).

## Changes

- **1.4.1**: multiplayer matches are skipped, because the game cannot continue them.
- **1.4.0**: backups are counted and compared per run.
- **1.3.0**: backups with zeroed troop stats are marked as `_DEFEKT` and no longer push out healthy backups.
- **1.2.0**: with a separate save per game version (9 Kings Mod Launcher), the mod now backs up the folder of that version instead of always the shared `9Kings` folder.
