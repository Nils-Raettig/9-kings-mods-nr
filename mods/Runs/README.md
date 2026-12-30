# 9 Kings Parallel Runs (`NineKingsRuns.dll`, 1.1.1)

Up to five runs at the same time. When you start a new run, the current one is kept. German guide: [ANLEITUNG.de.md](ANLEITUNG.de.md)

## How to use it

Click **Singleplayer** in the main menu. Below "New Run" there is a button **All runs (2/5)**. "New Run" shows the same count of taken slots. "All runs" opens a list with king, year, difficulty, lives, time played, enemies and time of saving.

- **Continue** loads the chosen run and parks the one that was active.
- **New run** leads to the king selection as usual. The current run is parked only when the new one really begins, so cancelling changes nothing.
- **Delete** asks once. Deleted runs go to `Runs\Papierkorb`, which keeps the newest five.
- If all slots are taken, no further run starts until you finish or delete one.
- Giving up, restarting and losing end only the active run, as in the original game.
- The game normally discards a run it cannot load once you confirm the warning. With the mod it stays in the list.
- **A−** and **A+** change the text size, Esc closes the list.

## Quests

Without the mod the game doesn't save quests, so quitting loses them. With the mod a quest is saved after every year like a normal run, and up to five quests can be in progress at the same time, in addition to the five runs.

- On the quest map, the button **Quests in progress (2/5)** opens the list where you continue or delete them. Daily quests are listed too.
- The pause menu of a quest offers **Save and quit** from year 2.
- Quests you win, lose, give up or restart leave the list. If you play on after winning, the quest reappears with the next save.

## Multiplayer

A match uses the same file as singleplayer. Without the mod, starting a match deletes the run in progress. With the mod it is parked, and it becomes the active run again as soon as you return to the main menu.

Several matches side by side are not possible: the game cannot continue an interrupted match. It ends it the next time you open multiplayer, and a ranked match then counts as abandoned. The mod doesn't change that.

## Where the runs are

In the save folder `C:\Users\<name>\AppData\LocalLow\SadSocket\9Kings`:

| File | Content |
|---|---|
| `GameSnapshot.json` | the active run, as in the game without mods |
| `Runs\*.json` | the parked runs, each one a complete save |
| `Runs\Quests` | the quests in progress |
| `Runs\Mehrspieler` | an interrupted match until the game settles it |
| `9KingsSettings.json` | progress, unlocks and settings, shared by all runs |

The game loads the active run without the mod too. If you remove the mod, the parked runs stay in their folder. If a game version has its own save in the launcher, that folder is used, for example `9Kings Demo`.

## GOG, Steam and Steam demo

- **GOG:** Galaxy syncs the whole save folder including subfolders, so `Runs` is included. The mod has to be installed on every PC for the parked runs to show up. Quit the game and let Galaxy finish syncing before you play on another PC. If Galaxy reports a conflict, choose the save of the PC you played on last.
- **Separate save in the launcher:** that folder is not part of the GOG cloud. Transfer the runs by hand.
- **Steam and Steam demo:** they use the same folder and format as the GOG version. The game loads a run if the first two parts of the version match (1.0.3 and 1.0.5 do) and it knows all cards of the run. A run that doesn't fit stays parked unchanged, and the list shows the reason. To use another PC, transfer the runs by hand.

## Moving runs to another PC

1. Quit 9 Kings on both PCs.
2. On the old PC press `Win + R`, enter `%USERPROFILE%\AppData\LocalLow\SadSocket\9Kings` and press Enter.
3. Copy `GameSnapshot.json` and the folder `Runs` to a USB stick or a cloud folder.
4. Open the same folder on the new PC. If it has no subfolder `Runs` yet, create it.
5. Copy the contents of the `Runs` folder you brought, including the subfolder `Quests`, into `Runs`.
6. Copy the `GameSnapshot.json` you brought **into the folder `Runs`** as well, preferably renamed, for example to `From old PC.json`. That way it doesn't overwrite a run in progress there.
7. Start the game, **Singleplayer**, **All runs**. All transferred runs are in the list.

The file name doesn't matter as long as it ends in `.json`. Single runs are moved the same way.

To take your progress (levels, unlocks, statistics) along, also copy `9KingsSettings.json` into the save folder. It **replaces** the progress on the new PC, so back up the file there first.

Between two versions on the same PC, the launcher can take over a whole save including the parked runs and quests. If you like, the target version's own runs stay as additional parked runs.

## Together with the other mods

- **Save Backup** from 1.4.0 keeps five backups per run in progress. Older versions keep five for all runs together. From 1.4.1 it skips multiplayer matches. From 1.4.2 it keeps the backups of the five newest years per run.
- **Launcher:** the **Saves** tab lists every run with its backups. Restoring a backup of a different run parks the current one. It can also delete runs. They go to the same `Runs\Papierkorb` folder as runs deleted in the game.
- **Save Guard** and **Card History** tell the runs apart on their own.

## Installation

Copy `NineKingsRuns.dll` to `...\9 Kings\BepInEx\plugins\` and start the game. The log shows `9 Kings Parallel Runs 1.1.1 loaded.`

## Settings

File `BepInEx\config\nils.ninekings.runs.cfg`:

- `HoechstzahlRuns`: how many runs, and how many quests, can be in progress, default `5`, at most `20`
- `GeloeschteBehalten`: how many deleted runs are kept, default `5`, `0` = none
- `Schriftgroesse`: text size of the list, default `1`

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English). `Lauf.cs` and `Ablage.cs` work without the game.
