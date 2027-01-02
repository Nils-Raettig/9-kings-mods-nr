# 9 Kings Perk Shelf (`NineKingsAblage.dll`, 1.15.0)

Adds two shelves, **Not** and **Maybe**, to the **perk selection before a run**. Perks you put there disappear from the long row at the bottom. The row stays easy to scan, and you can see separately what you never take and what might be worth it.

- **Separate shelves per view**: king-specific, universal and rainbow perks each have their own shelves. When you switch the category with the arrows, the shelves switch too.
- **Saved per king**: every king has his own shelf, just like the perks themselves. The shelves survive a restart of the game.
- Shelving changes nothing about your perks or levels. It only affects the display.
- The Steam demo has no perks, so the mod does nothing there (the 9 Kings Mod Launcher doesn't install it in the demo).

## Controls

| What | How |
|---|---|
| Shelve a perk | drag a perk from the row at the bottom onto **Not** or **Maybe** (like placing it in the grid) |
| … or by key | hover over the perk and press **N** (Not) or **M** (Maybe) |
| Move between shelves | drag the icon from one shelf to the other, or hover and press **N** / **M** |
| Straight into the grid | drag the icon from the shelf onto a free slot in the grid |
| Shelve from the grid | drag a placed perk from the grid directly onto **Not** or **Maybe** |
| Scroll | mouse wheel over a shelf if not all perks fit (smooth, one notch = half a row); the next row is already partly visible |
| Back into the row | **click** the icon on the shelf, drag it out of the shelf, or hover and press **Backspace** |
| Move a shelf | grab and drag the coloured header (the position is saved) |
| Name and effect of a perk | hover over the icon on the shelf |
| **A– / A+** in the header | make all shelf texts smaller or larger in 10 % steps (60 % to 250 %) |
| **Save as default** (top right) | remember where every perk is: grid, Not, Maybe or row |
| **Load default** (top right) | replace the shown king's setup with the default (click twice) |
| **F5** | shelves on/off (off = all perks are back in the row, nothing is lost; saved) |
| **Shift + F5** | write the structure of the perk screen to the log (for troubleshooting) |

The game's large explanation text at the bottom centre is shrunk to 85 % and wraps as soon as it would otherwise reach under a shelf, so it is never wider than the space between Not and Maybe. With F5 off, it gets its original size back.

The mod works together with the Speed Mod (F6 to F9) and Tile Info (F10, F11). All of them can be in the plugins folder at the same time.

## Installation

1. Install BepInEx 6 for IL2CPP (see the [main README](../../README.md#installation)) and start the game once, or use the 9 Kings Mod Launcher.
2. Copy `NineKingsAblage.dll` to `...\9 Kings\BepInEx\plugins\`.
3. Start the game. `BepInEx\LogOutput.log` should contain `9 Kings Perk Shelf 1.15.0 loaded.`
4. Choose a king and open the perk selection. By default the two shelves appear at the right edge of the screen, and the log says `Perk Shelf active.`

## Settings

After the first start you will find `BepInEx\config\nils.ninekings.ablage.cfg` (sections `[1 - Keys]`, `[2 - Display]`, `[3 - Position]`, `[4 - Sound]` in the English version):

- `Groesse`: size factor of the shelves, default `1.0`, e.g. `1.2` or `1.5`
- `SymbolGroesse`: size of the icons
- `FeldBreite`, `FeldHoehe`: size of the shelves (pixels at 1080p)
- `NamenSchrift`: text size of the names below the icons
- `Schriftgroesse`: text size of the shelves (1 = default, 1.2 = 20 % larger), also set with A– / A+
- `SpielErklaerungGroesse`: size of the game's explanation text (1 = original)
- `SpielSchrift = false` if the game's font causes problems on the shelves
- `NamenAnzeigen = false` to show only the icons
- `NotX`, `NotY`, `MaybeX`, `MaybeY`: position of the shelves (set automatically when you move them with the mouse)
- the keys (names like `F5`, `N`, `Keypad1`)

Changes to this file apply after restarting the game. The file `nils.ninekings.ablage.cfg.example-de` shows the content in advance (German version).

The shelves themselves are stored in `BepInEx\config\nils.ninekings.ablage.txt`, one line per shelved perk. To reset everything, delete this file while the game is closed.

## Default setup

- General perks (universal and rainbow) are saved once for all kings. King perks are saved separately for each king.
- Loading affects only the king on screen, and only the selected slot (1 to 3). If no king perks have been saved for this king, they stay as they are.
- General perks keep their place in the grid. A king perk whose place is taken moves to the nearest free one. If there is none, it goes to the row.
- The default is stored in `BepInEx\config\nils.ninekings.ablage.standard.txt`, the previous version next to it as `.bak`.

## If something doesn't work

1. Open the perk selection, show the affected category and press **Shift + F5**.
2. Quit the game and attach `BepInEx\LogOutput.log` and `BepInEx\ablage_dump.txt` to an issue.

## Uninstall

Delete `NineKingsAblage.dll` from `BepInEx\plugins`. All perks are back in the row. You can also delete `nils.ninekings.ablage.cfg` and `nils.ninekings.ablage.txt` in `BepInEx\config`.

## How it works

- Perk screen: `PerksUserInterface.PerksUI`. King: `PerksUI.selectedKing`. View: the current category `PerksUI.m_Categories[m_CategoryIndex]` (e.g. `KingOfNature`, `No_King`, `JackOfRainbow`).
- The row at the bottom is `PerksUI.handPerks` (`PerksUIHandPerks`, list `_handPerks` of `HandPerk`). A perk is identified by the name of its `Perk` object.
- The mod removes shelved perks from the row with `PerksUIHandPerks.RemovePerk`, the same way the game does when you place a perk in the grid. They come back via `PerksUI.RefreshHand`. Placed perks (`slotsManager.slots`) don't appear on the shelves.
- The default is loaded by writing the king's `PerksUsed` list and calling `PerksUI.RefreshUI`, the same way the game loads a saved slot. The game works out levels and unlocked slots itself.
- The shelves are drawn with Unity's IMGUI. An invisible UI surface below them keeps clicks on the shelves from reaching the game.
- No Harmony patch. If reading fails permanently after a game update, the mod turns itself off and writes a message to the BepInEx log.
- Text size: same rule for all mods — base size at 1080p times screen height/1080; below 1080p the text shrinks only with the square root (720p = 82 %), and no text is smaller than 14 px at 1080p.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
