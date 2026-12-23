# 9 Kings Save Guard (`NineKingsSchutz.dll`, 1.0.0)

Prevents a save with zeroed troops from overwriting your good save. German guide: [ANLEITUNG.de.md](ANLEITUNG.de.md)

The game can save while the troops have no stats yet, for example while a run is still loading. Cards, levels and spells survive, but health and damage of all troops are 0, and the backup file is overwritten as well.

- Every time the game writes the run, the mod first checks the health of all troops. All ways of saving go through the same method (`GameplayStatistics.SaveSnapshot`), including "Save and quit".
- Nothing is written if all troops are at 0, or if a plot is at 0 that still had values in the save on disk (same run, same card). `GameSnapshot.json` and `GameSnapshot.backup.json` stay as they are.
- A notice appears in the game (German or English, following the game's language). Go to the main menu and continue the run to load the good save. Click the notice to close it.
- The blocked save goes to the subfolder `Blockiert` of the save folder.
- If the save on disk already has zeroed stats, the game saves normally and the notice points to the backups in the launcher.
- If the check itself fails, the game saves as it would without the mod. Multiplayer runs are not checked.

The mod changes nothing about stats, cards or battles.

## Installation

Copy `NineKingsSchutz.dll` to `...\9 Kings\BepInEx\plugins\` and start the game. The log shows `9 Kings Save Guard 1.0.0 loaded.`

## Settings

File `BepInEx\config\nils.ninekings.schutz.cfg`, section `[General]`:

- `Aktiv`: guard on/off, default `true`
- `HinweisAnzeigen`: show the notice in the game, default `true`
- `BlockierteBehalten`: how many blocked saves are kept, default `5`, `0` = none

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English). `Stand.cs` is the same file as in Save Backup.
