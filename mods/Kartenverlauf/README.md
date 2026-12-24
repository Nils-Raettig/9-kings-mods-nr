# 9 Kings Card History (`NineKingsKartenverlauf.dll`, 1.0.0)

Records the year, the target tile and the values before and after for every card you play and every decree you pick, so you can look up later which card and which decree gave you the most.

- Every run gets its own table that opens in Excel.
- If a card or decree improves several tiles, all affected tiles are listed under the same number.
- The mod only reads. It changes nothing about your save or how the game plays.

## Where is the history?

In the `Kartenverlauf` subfolder of the save folder in use, normally `AppData\LocalLow\SadSocket\9Kings\Kartenverlauf`. If a game version has a separate save in the 9 Kings Mod Launcher, the history is in that version's folder.

- `<date>_<time>_<king>_<seed>.csv`: the table to look at
- `Rohdaten\<same name>.jsonl`: the complete raw data the table is made from. Please don't delete it while the run is still going.

## What is in the table?

One row per changed value:

| Column | Meaning |
|---|---|
| No. | Number of the card or decree. All rows with the same number belong together. |
| Year | Year in the run |
| Type | Card, Decree or In between |
| Card/decree | Name in the game's language |
| Target tile | Tile the card was placed on |
| Tile, Card on tile | Tile whose value changed, and what stands on it |
| Value | e.g. level, units, health, damage, attacks/sec, critical chance, venom |
| Before, After | the value before and after the card |
| Factor | After divided by before |
| Note | "The previous action was still taking effect" means that two cards played in quick succession cannot be separated cleanly. |

**In between** collects what changed without a card being played, e.g. through buildings before the battle, so it isn't credited to any card.

For decrees, the table also lists the game rules that changed (tile "All tiles"), with the game's internal name.

While the table is open in Excel, the mod cannot write to it. It catches up once the file is free again and the next card is played.

The table is in German if the game is set to German, otherwise in English.

## Saving and loading

After loading, the history continues in the same file. If you load an older state of the same run, the cards played after it disappear from the table. They stay in the raw data.

For a run that started before the mod was installed, the history begins with the first card after the installation. Multiplayer runs are not recorded.

## Installation

Copy `NineKingsKartenverlauf.dll` to `...\9 Kings\BepInEx\plugins\` and start the game. The log shows `9 Kings Card History 1.0.0 loaded. Folder: ...`.

## Settings

File `BepInEx\config\nils.ninekings.kartenverlauf.cfg` (created on first start). Changes take effect after restarting the game.

- `Ordner`: your own folder for the history, empty = next to the save
- `AenderungenDazwischen`: `false` hides the "In between" entries in the table

## Uninstall

Delete `NineKingsKartenverlauf.dll` from `BepInEx\plugins`. The `Kartenverlauf` folder stays until you delete it.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
