# 9 Kings Statistics (`NineKingsStatistik.dll`, 1.18.0)

Adds a **Statistics** button to the **main menu** (above "Quit") and, during a run, to the **pause menu** (Esc). It opens a page with a card for each of the nine kings:

- **Level** of the king. The large bar shows the level compared to the king with the highest level. Below it, a thin golden bar shows the progress to the next level (XP still needed).
- **Highest win**: the highest difficulty you have won with this king, with its number in brackets and the most years you reached on exactly this difficulty \*. Years from runs on other difficulties don't count there. Below it, a numbered square for each of the 25 difficulties (filled up to your highest win), in three groups: difficulties 1–9, 10–17 and 18–25.
- **Runs**: how often you have played the king
- **Most years** \*: the most years you reached with the king in one run
- **Own perks**: unlocked king-specific perks out of all
- **Play time** with the king

A total row at the top shows: total runs, most years in one run, total play time, kings with a win and unlocked **universal perks**. The bars for runs and play time show how the king compares to the most played king.

In the Steam demo, kings that only exist in the full version are greyed out with "Missing in the demo".

**Win colours:** the button at the top left next to "Back" (or key **F**) changes the colours of the squares:
- **Groups** (default): difficulties 1–9 red, 10–17 yellow, 18–25 green, each getting brighter towards the end of the group
- **Single colour**: all gold
- **Gradient**: violet, brighter and more vivid the higher the difficulty

The choice is saved.

**Markers:** two switches at the top right can be turned on and off independently (both are on by default and saved).
- **Skull** ("3 with lowest win", key **T**): the three weakest kings. Order: first the lowest highest win (no win counts as lowest). With the same win, the years the king reached on exactly this difficulty count (fewer years = weaker). A king without a years value there counts as weaker than kings with one; among those, play time decides (less = weaker). The skull is followed by the number of the highest win in brackets (0 = none yet).
- **Hourglass** ("3 with least play time", key **Z**): the three kings with the least play time. With equal play time, the one with the lower highest win comes first.
- Size and colour show the rank: red and large = rank 1 (weakest), yellow and medium = rank 2, green and small = rank 3, grey and medium = tie (two or more kings did exactly the same). If a tie group reaches beyond rank 3, all kings of the group are marked. A legend above the footer explains the colours.
- Hovering over the skull, the hourglass or a switch shows a tooltip explaining the ranking.
- As long as no king has any value yet, both switches start off.

\* The game stores the best years value only for all kings together (shown in the total row). The mod therefore counts it per king itself, starting from its first installation; until then the card shows "–". Saved in `BepInEx\config\nils.ninekings.statistik.txt`. All other values come directly from your save.

## Controls

| What | How |
|---|---|
| Open statistics | **Statistics** button in the main menu or pause menu (Esc), or **F4** (also with the pause menu open) |
| Close | **Back** at the top left, **F4**, **Esc**, or click anywhere outside the page. In the pause menu, Esc only closes the statistics; the pause menu stays open |
| Text size | **Text [A–] 100 % [A+]** at the bottom right of the page (60 % to 250 %) |
| Scroll | mouse wheel |

The page fills the game window as far as possible; all nine kings stay visible without scrolling.

Works together with Speed Mod (F6–F9), Tile Info (F10, F11) and Perk Shelf (F5).

## Installation

1. Copy `NineKingsStatistik.dll` to `...\9 Kings\BepInEx\plugins\` (or use the GameStar Mod Launcher).
2. Start the game. `BepInEx\LogOutput.log` should contain the start line of the mod (`9 Kings Statistics 1.18.0 geladen.`) and shortly after it the note that the button was added to the main menu.

## Settings

After the first start you will find `BepInEx\config\nils.ninekings.statistik.cfg` (example of the German version: `nils.ninekings.statistik.cfg.example-de`). Sections in the English version: `[1 - Controls]`, `[2 - Display]`, `[3 - Years]`.

- `Taste`: key to open (default `F4`)
- `KnopfImHauptmenue = false` if you don't want an extra button (then only by key)
- `KnopfImPausemenue = false` if the button should not appear in the pause menu
- `KnopfText`: label of the button
- `AuchImDurchgang = true`: the key also works during a run
- `Groesse`: size factor of the page
- `Schriftgroesse`: text size of the page (1 = default, 1.2 = 20 % larger), also set with A– / A+
- `JahrVersatz`: only change if the years per king are always off by one
- `HerausforderungenMitzaehlen`: whether challenge runs count for the best value per king
- `SiegFarbe`: `Gruppen` (groups), `Einfarbig` (single colour) or `Verlauf` (gradient); `FarbenTaste`: key to switch (default `F`)
- `TotenkopfMarkierungAn`, `SanduhrMarkierungAn`: the skull and hourglass switches on or off (also on the page)
- `TotenkopfTaste`, `SanduhrTaste`: keys for the two switches on the open page (default `T` and `Z`)
- `SpielSchrift = false`: Unity's default font instead of the game font (TauSans)

## If something doesn't work

Quit the game and attach `BepInEx\LogOutput.log` to an issue. When the statistics page opens, the mod writes all values per king to the log.

## Uninstall

Delete `NineKingsStatistik.dll` from `BepInEx\plugins`. You can also delete `nils.ninekings.statistik.cfg` and `nils.ninekings.statistik.txt` in `BepInEx\config`.

## How it works

- Main menu button: copy of `MainMenuUI_Main._mainMenuPanel.optionsBtn`, inserted before `quitBtn`, with its own click event.
- Pause menu: copy of a button from `GameplayUI.PauseMenu.m_MainPanel`, placed before the menu/quit button. Esc while the page is open is intercepted with a Harmony prefix on `GameplayUI_PauseMenu.SwitchVisibility`/`Hide`.
- Per king (`KingManager.kingSettings[CardOwnership]`): `GetLevel()` and `TotalXP` (bar via `ExperienceSO.GetXpForLevel`), `TimesPlayed`, `SecondsInGame`, `WonInDifficulty()` over all `DifficultySO.Instance.Levels` (`IsAvailableInCurrentBuild`).
- Perks: `KingManager.GetKingPerks(KingSo)` and `KingSettings.GetUnlockedPerks()`, split by `Perk.IsUniversal`.
- Years per king: year counter `Core.Wave.Data.Wave` / `MaxReachedWave`, king from `GameplayManager.gameplay.PlayerKing`.
- Most years: `HighScores.YearsSurvived` from the save `9KingsSettings.json`.
- Look like the Perk Shelf mod: game font (taken from the main menu button), rounded boxes via `GUI.DrawTexture` with corner radius, layered shadows.
- Text size: same rule for all mods — base size at 1080p times screen height/1080; below 1080p the text shrinks only with the square root (720p = 82 %), and no text is smaller than 14 px at 1080p.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
