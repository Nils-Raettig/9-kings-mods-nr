# 9 Kings Save Guard (`NineKingsSchutz.dll`, 1.2.0)

Prevents a save with zeroed troops from overwriting your last save without errors. German guide: [ANLEITUNG.de.md](ANLEITUNG.de.md)

The game can save while the troops have no stats yet, for example right after "Continue", while it is still placing the troops. Cards, levels and spells survive, but health and damage of all troops are 0, and the backup file is overwritten as well.

- Every time the game writes the run, the mod first checks the health of all troops. All ways of saving go through the same method (`GameplayStatistics.SaveSnapshot`), including "Save and quit".
- Nothing is written if all troops are at 0, or if a plot is at 0 that still had values in the save on disk (same run, same card). `GameSnapshot.json` and `GameSnapshot.backup.json` stay as they are.
- The mod then keeps checking the running game. If the troops get their stats, as in a normal load, no notice appears. If the blocked save leaves a year missing, it is made up for outside of battle.
- If the stats stay at 0 for about 10 seconds, a notice appears (German or English, following the game's language). It names the affected cards and outlines their tiles in red. Click it to close it.
- To load the last save without errors: press Esc to open the pause menu, click "Save and quit", then "Continue" in the main menu. This does not overwrite the save.
- Quests: if the Parallel Runs mod saves your quests, they are checked too and compared with the last save of the same quest. To load it, choose "Save and quit", then **Quests in progress** on the quest map and **Continue**.
- The blocked save goes to the subfolder `Blockiert` of the save folder.
- If the save on disk already has zeroed stats, the game saves normally and the notice points to the backups in the launcher. There are no backups of quests, but you can restart them from the pause menu.
- If the check itself fails, the game saves as it would without the mod. Multiplayer runs are not checked.

The mod changes nothing about stats, cards or battles.

## Installation

Copy `NineKingsSchutz.dll` to `...\9 Kings\BepInEx\plugins\` and start the game. The log shows `9 Kings Save Guard 1.2.0 loaded.`

## Settings

File `BepInEx\config\nils.ninekings.schutz.cfg`, section `[General]`:

- `Aktiv`: guard on/off, default `true`
- `HinweisAnzeigen`: show the notice in the game, default `true`
- `BlockierteBehalten`: how many blocked saves are kept, default `5`, `0` = none

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English). `Stand.cs` is the same file as in Save Backup.
