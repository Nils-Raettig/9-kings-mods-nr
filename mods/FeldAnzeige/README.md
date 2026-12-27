# 9 Kings Tile Info (`NineKingsFeldAnzeige.dll`, 3.70.0)

Shows the current upgrade level and the maximum level **on every occupied plot**, right in the game. This includes the castle.

A display looks like this (at the bottom of the plot, on a dark background):

```
★ ★ ★ ☆ ☆  3/5
```

- **Stars**: one star per level up to the maximum level. Filled stars = reached, outlined stars = still open. The star field itself is brightly coloured, so it stands out from the dark field with name and type: **red** = less than half of the maximum level, **yellow** = half or more, **green** = maximum level reached. Cards without a level limit are yellow.
- **Look**: labels and buttons use the game's font and dark teal panels with a light border, like the game's interface. Another font can be chosen with `Schriftart` (the available names are written to the log after start).
- **Name and type**: above the stars, a separate line shows the card's name and type, e.g. `Farm · Building`, in the game's language. Turn off with `NameAnzeigen = false` or `ArtAnzeigen = false`.
- **Units**: on troop plots the unit count follows, e.g. `★★★☆☆ 3/5  ×12`. Buildings and the castle have no unit count, they only show the level.
- **Isometric view**: with the button **"Iso view"** the fields follow the perspective of the game: name and type run along the left edge of the plot, the stars along the right edge. Size, position and all other settings work in both views; each view remembers its own offset from the arrow buttons.
- **Bar instead of stars**: cards with a very high maximum level (above 10) get a proportionally filled bar. Cards without a level limit show a single star with e.g. `Lv. 12`.
- **Cards in front**: when the game enlarges a hand card or you drag it, the displays that would cover it or its stats window are hidden. Coloured plot highlights stop at the hand cards and at the info window of the card under the mouse, so all their details stay readable.
- The displays follow the camera when it moves or zooms. A display is at most twice as wide as the plot (`MaxBreite`).
- **Readable damage numbers**: the damage number the game shows on the plots is written with thousands separators (`1,450,000` instead of `1450000`), and from 10 million on as `40.1M`, `2.15B`, `1.23T` and so on instead of `4.01E+7`. The same applies to values from 1,000 in the hover window, e.g. `Health: 407,359`, `Damage: 89,187.1`. Smaller values such as attacks per second stay as the game shows them. Turn off with `ZahlenLesbar = false`.
- **Limit for health and damage**: the game applies at most 1 billion health and 1 billion damage per hit, but stores and shows higher values. From that limit on, its hover window, the preview of the next value and the window of a dragged card show `1B (MAX)`. Only the display changes, the stored values stay as they are. The damage number on the plots is the total dealt in battle and has no such limit.
- **Extra info on hover**: with the mouse over certain plots, a small field below the game's info window shows more. From the game's own records: the fallen allies of the demon's altar, the permanently lost units of the ziggurat and the champion of the great hall. Switch it with the button **"Hover info"** or `GebaeudewerteAnzeigen`.
- **Effects of support buildings**: with the mouse over any support building, the same field always shows two things. **Now** is the effect it applies at the moment, how often per year and on how many plots, e.g. `Now: Damage +20%, 3 times per year on 4 plots`. **So far** is what the mod has counted, e.g. `So far: 24 times on 5 plots` and `Damage per plot: +60% to +410%`, or `not applied yet`. Buildings that work permanently (cauldron, warehouse) show their effect and the number of plots. Boosts multiply in the game, therefore the gain is given per plot and not as a sum of percentages. Counting starts with version 3.36.0, continues while the display is off, and is stored in the save. It ends when the building is removed.
- **Health and damage comparison**: with the button **"Compare health and damage"**, every plot shows how much health and damage it has as a percentage of the strongest plot in each, e.g. `HEALTH 100%` and `DAMAGE 45%`. Plots with only one of the two values show just that one. Values count up to the game's limit of 1 billion. The **Wall Maker** does not count as the strongest plot for health, because it gains health much faster than troops: it shows its health as a number, with the comparison to the strongest other plot in brackets, e.g. `132M (240%)`. Wording and text size are the same on all plots, abbreviated everywhere if space is tight (`HP 100%`). The lines sit directly below the damage number the game shows after a battle. Off by default.
- **Percentage view (late game)**: the button **"Values: number / Values: %"** below "Levels" (or **F2**) switches the damage number on the plots and the values in the units' hover window (health, damage, attacks per second, movement speed, stun, second attack) to percent. **100% = the plot with the highest value in that category**, so `Damage: 42%` means 42% of the damage of your strongest plot. Health and damage count only up to the game's limit of 1B, so every plot at that limit shows 100%. Critical hit chance, projectiles and effect stacks stay as they are. Turning it off restores the normal numbers immediately. The state is saved (`ProzentAn`).
- **Damage above 2.15 billion**: the game counts damage per plot only up to 2,147,483,646. The mod keeps counting beyond that, e.g. `13.4B` or `1.23T`, also for the percentage view. After loading a save, the last battle shows at most the game's own value again.
- **Real troop counts in battle**: both bars at the bottom show how many units are alive right now and how many there have been, including units summoned during the battle, e.g. `999 | 999` instead of `+999 | +999`. Behind your own number you see in percent how much higher or lower it is than the enemy's. At most 4,999 units of each of your plots take part in a battle. The game adds the rest to its bar and estimates how many of them are left, the mod shows only units that really exist. From 1,000 on they are written like the damage (`1,234`, `40.1M`). In single player an army starts with at most 999 troops, plus one boss in boss battles. Enemies summoned during the battle (by Warpers, or imps summoned by some bosses) come on top, so the number can go above 999.
- **Health and damage in battle**: below both bars you see the remaining health (minus the hits taken) and the damage of all units still alive, updated up to four times per second, also while the game is paused. For the enemies there is also the highest value of a single unit, e.g. `Health: max. 407,359 | total 40.1M`, for your own army the estimated total strength of troops, towers and base compared with the enemies, e.g. `Total strength vs. enemy: approx. + 40%` (colours as on the panels before the battle), calculated from the units still alive, plus the hits per second and damage of the towers and the comparison of the totals, e.g. `Health: 50.1M (+ 25%)`. Both sides also show the number of `Enchantments per unit`, averaged over all units still alive. In single player no unit has more than 1B health in battle, and the game counts at most 1B damage per hit. At this limit you see `1B (MAX)`. Numbers above 999Sx are written as `5.2 x 10^45`, and `10^300 (MAX)` means the calculation limit of the game is reached. Damage is the value per hit without critical hits. The button **"Live battle info: on/off"** at the top right, also available during a battle, or `KampfInfoAnzeigen` switches it. While it is off, the mod does not count during the battle, both lines and the comparison are gone and the bars only show the troop counts.
- **Enemies before the battle**: once the card selection closes, a panel at the very bottom right shows which king you are about to fight, how many troops they have, and health and damage of the strongest unit (highest value each) and of all troops together. While the game shows the king's picture there (mouse at the bottom right) or your hand cards reach that far, the panels sit higher. The panel stays until the battle begins and turns see-through while the mouse is over it. The button **"Enemy info: on/off"** at the top right below the speed controls or `GegnerVorKampfAnzeigen` switches it, `GegnerVorKampfX` / `GegnerVorKampfY` move it. It is independent of F10.
- **Your army before the battle**: above the enemy panel, the same panel appears for your own army: your king, the number of all troops on your plots, below it as `Troops able to fight in battle` those that take part in the battle (at most 4,999 per plot, only they count in the comparison), and health and damage of the strongest unit and of all troops together, with the same limits as for the enemies. Behind each value, brackets show how much higher (`(+ 25%)`) or lower (`(- 40%)`) it is than the enemy's: green from + 5%, red from - 5%, yellow in between and blue if there is no difference, even while the enemy panel is off. The differences of the totals say little about the outcome. The line `Total strength vs. enemy (approx.)` is there for that: from attacks per second, damage per hit including critical hits, health and steel coat it estimates how much bigger or smaller your army acts. Twice as many identical units give `+ 100%`. Large plots fight in groups of up to 9 units that together have at most 1B health and damage, and damage beyond the health of the target is lost. Towers, a base that attacks by itself (e.g. Castle or Citadel) and the wall of the wall maker are included, `troops only` shows the value without them. Below the troops, one line each for `Base` and `Towers` lists hits per second and damage per hit, for the towers also their number. Decrees that the game only applies during the battle are included as well: more targets per attack for archers (Twinshot) and executioners (Rambo), stronger critical hits (IronFist), more damage of the ballista to its first target (Perforation), more damage to poisoned or frozen enemies (Weakspot), enemies that turn into frogs (Abrakadabra) or into kids with half their stats (Devolve). In the game, Twinshot, Rambo and IronFist also apply to enemy units, so they count there too. Decrees that raise health, damage, speed, steel coat or critical chance are already part of the unit values. Area damage counts as one hit, only the hourglass hits all enemies. For the Stronghold, the towers it can keep up at the same time count, for the Treant its fields. The Warlord's banners strengthen troops during the battle and count from then on. Healing, spells such as lightning, venom or freeze and troops that only appear during the battle (e.g. from the Pagoda) are not included before the battle. The note `without venom, lightning, freeze etc.` reminds you of this before the battle and in the live battle info. Since 3.69.0 the estimate includes who can attack when: archers and most towers hit while melee units are still walking towards them. The mod estimates this from range, walking speed and the distance between the armies, and also includes the rising attack speed from adrenaline. `ReichweiteEinrechnen = false` switches back to the calculation up to 3.68.0, in which everyone attacks from the start. On your side, the line `Enchantments` first gives all enchantments on your plots, as the game shows them there. After that, and for the enemy, comes the average per unit. It counts the effective stacks: static, poison, frost, steel coat, explosion, combustion, Midas touch, adrenaline and smite. A unit with 3 stacks of poison and 2 stacks of frost counts as 5. The game limits many stacks, e.g. steel coat to 99 and combustion to 49, and does so per group, so the average can be lower than what the plot shows. Vampirism and Reinforce are percentages without stacks and are left out of the average. The number is not part of the total strength. All sizes follow the resolution of the game, Windows scaling does not change them. If there is little room beside the playing field (e.g. on 4:3 screens), both panels, the victory note and the buttons on the left shrink so that they cover no plot if possible, but never below a font size of 12 pixels. The button **"Army info: on/off"** or `EigeneArmeeVorKampfAnzeigen` switches it independently of the enemy info. Since 3.70.0, area attacks (e.g. boss, ballista, bomber) count too: the mod estimates from how densely the units stand how many of them one attack hits. Warpers do not attack themselves but count as constant reinforcements. `FlaecheUndVerstaerkungEinrechnen = false` brings back the estimate of 3.69.0.
- **Battle record**: after every battle, one line is added to `BepInEx\Kampfprotokoll.csv` (opens in Excel, German column names): estimated strength in percent (as shown, troops only, without range and at the start of the battle), result, duration in seconds of game time, units at the start and at the end, and the values of both armies before the battle. This lets you compare the estimate with real battles. The value at the start of the battle is only there while the live battle info is on. Turn it off with `KampfProtokoll = false`. Since 3.70.0, it also contains the number of units per type, the highest health, the hits per attack and the reinforcements of both armies. A file with the old columns is kept as `Kampfprotokoll_bis_<date>.csv`.
- **Victory info**: between battles, the right edge below the buttons shows "Enemy troops no longer get stronger in terms of army size, maximum damage and maximum health" once this is true for the current run. The mod calculates the year from the formulas and values of the game: even the weakest enemy troop must reach the limits for health and damage (1B each), and the points must be enough for 999 troops of any kind. Depending on the difficulty, this is roughly from year 96 to 105 on. Your own plots do not matter for it. In years in which a defeat ends the run at once (every 33 years), the note says so. If the panels have just moved up and there is no room, the note is hidden for that time. Single player only. The button **"Victory info: on/off"** or `SiegInfoAnzeigen` switches it.
- **Only on the normal map**: as soon as effects are applied before a battle, the displays hide by themselves. During the pause before a battle ("before start" switch in the Speed Mod, 1.16.0 or later) they are visible until the battle begins. They come back after the battle and the card selection. If you switched them off by hand, they stay off.
- **Menus**: while a game menu covers the map (reward selection after a battle, merchant, decrees, diplomat, prophet, year summary, cataclysms, pause menu, end of game), the displays are hidden. They come back when you place a card you just picked. When you leave a run (save and quit, end run, quick restart), they disappear at once, before the screen fades out.
- **Eye view**: when you look at your plots via the eye icon (card selection, merchant, decree, diplomat), the displays are visible. Turn off with `BeiAugenansichtSichtbar = false`.
- **Tile highlights while dragging**: while you drag a card from your hand, locked plots are highlighted red, free plots blue and plots holding the same card bright green with a solid outline, matching the diamond shape of the plots. In expansion mode (unlocking new plots) the plots you can unlock are blue. Hovering is enough for the green highlight: with the mouse over a plot or a card in your hand, all other plots holding the same card turn green.
- **Wildcard: green and red**: while you drag a wildcard (card that raises the level), every plot whose level can currently be raised is green with a solid outline. Occupied plots that cannot go any higher are just as strongly red, free and locked plots a paler red. The blue highlight and the green one for identical cards are off meanwhile. The Chaos wildcard raises levels beyond the maximum too, so all occupied plots are green for it. Turn off with `WildcardMarkieren = false`.
- **Eye icon while unlocking plots**: in expansion mode, including when the game opens it by itself in certain years, there is an eye icon at the bottom centre. Clicking it shows the normal plot view with occupied plots yellow, free plots blue and locked plots red, plus the number of each. While the overview is on, clicking a plot does not unlock anything. Click the eye again to return to unlocking. Turn off with `AugensymbolBeimErweitern = false`, colour of occupied plots `Belegt`.
- **Turquoise blessing highlight**: after you choose a blessing, everything it affects stays highlighted in turquoise until it takes effect. Usually these are plots. If the blessing changes your gold, the coin in the gold display turns turquoise; if it is about sacrificed cards, the well (both in their own shape); and if it duplicates hand cards, the affected cards in your hand (as a frame around the outside of the card). The extra blessing from the Grace decree is highlighted the same way. Turn off with `SegenMarkieren = false`, colour `Segen`.

| Key / button | Effect |
|---|---|
| **F10** | all displays and plot highlights on/off |
| **F2** / button **"Values: number/%"** | plot damage and unit values as percent of the best plot, on/off |
| **Shift + F2** | write the maximum values and the values of all plots to the log (for troubleshooting the percentage view) |
| button **"Name/type: on/off"** | field with name and type on/off (on the left, next to your decrees; while the mouse is on a decree, the buttons make way for its description) |
| button **"Levels: on/off"** | star field with level and unit count on/off |
| button **"Iso view: on/off"** | switch between flat and isometric view |
| button **"Hover info: on/off"** | extra info on hover (building values and effects of support buildings) on/off |
| button **"Compare health and damage: on/off"** | health and damage of every plot as a percentage of the strongest plot, on/off (`VergleichAnzeigen`, default: off) |
| button **"Hover descriptions: on/off"** | short description of every button of this mod while the mouse is on it, on/off (`KnopfBeschreibungenAnzeigen`) |
| **Stars − / +** and **Text − / +** next to the button | make the stars or the text smaller or larger in steps (25% to 300%), applied immediately and saved in the config |
| **Position** arrows | move the displays on the plots; **Default** resets |
| button **"Colors by type"** | off / on / alt. (see `FarbenNachTyp`) |
| button **"Plots"** | plot highlights normal / always / off (see `Feldmarkierungen`) |
| button **"Red effect: on/off"** | red tint of the endless mode on/off (same setting as "Disable Endless Red" in the game's options) |
| button **"Enemy info: on/off"** (top right, below the speed controls) | panel with the enemy king and troops before a battle on/off |
| button **"Army info: on/off"** (next to it) | panel with your own army before a battle on/off |
| button **"Victory info: on/off"** (below it) | note that enemy troops no longer get stronger on/off |
| button **"Live battle info: on/off"** (next to it, also in battle) | live values below the battle bars and the counting for them on/off |
| **Shift + F10** | write the state of all game menus and the level values of all plots to the log (for troubleshooting) |
| **F11** | reload the config file without restarting |

The mod works together with the Speed Mod (F6 to F9). Both can be in the plugins folder at the same time.

## Installation

1. Install BepInEx 6 for IL2CPP (see the [main README](../../README.md#installation)) and start the game once.
2. Copy `NineKingsFeldAnzeige.dll` to `...\9 Kings\BepInEx\plugins\` (just overwrite an older version).
3. Start the game. `BepInEx\LogOutput.log` should contain the line `9 Kings Tile Info 3.70.0 geladen.` (the log lines of this mod are German in both versions).

With the 9 Kings Mod Launcher, this happens automatically.

## Settings

After the first start you will find `...\9 Kings\BepInEx\config\nils.ninekings.feldanzeige.cfg`. The section names are English in the English version; the setting names are the same in both versions. You can change:

- `Position` = `Oben`, `Mitte` or `Unten` (top, middle or bottom of the plot)
- `Groesse`: size of the stars and the level number, e.g. `1.25` (in game: row "Stars")
- `SchriftGroesse`: size of name and type above the stars, e.g. `1.5` (in game: row "Text")
- `ZusatzstufenBeachten`: `true` = if you have the decree that lets your own king's cards rise one level higher, those cards and the base card show more stars accordingly (e.g. 4 instead of 3)
- `VerschiebungX` / `VerschiebungY`: moves the displays on the plots, as a fraction of the plot size, e.g. `VerschiebungY = 0.04` = a bit lower (in game: row "Position")
- `AnAufloesungAnpassen = true` (default): the displays grow with the resolution, based on 1080 pixels height
- `EinheitenAnzeigen = false` hides the unit count
- `ZahlAnzeigen = false` shows only the stars
- `InMenuesAusblenden = false` keeps the displays visible over menus
- `Feldmarkierungen`: red (locked) and blue (free) plot highlights `Immer` (always, default), `WieBisher` (while dragging, in eye view and in expansion mode) or `Aus` (off)
- `BeiAugenansichtMarkieren`: `true` = in eye view, locked plots are red and free plots blue, as while dragging a card
- `GleicheKarteMarkieren`: `true` = while dragging a card or hovering over a plot or a hand card, the (other) plots with an identical card are green (colour `GleicheKarte`)
- `WildcardMarkieren`: `true` = while dragging a wildcard, plots whose level can be raised are green (colour `GleicheKarte`) and all others red (colour `NichtBelegbar`). With `Feldmarkierungen` set to `Aus`, only the locked plots stay unmarked
- `SegenMarkieren`: `true` = the targets of a chosen blessing are turquoise until it takes effect (colour `Segen`). Independent of `Feldmarkierungen`
- `FreieFelderMarkieren`: `true` = while dragging a card, free plots are blue (colour `FreiesFeld`)
- `NichtBelegbarMarkieren`, `ErweiterungMarkieren`: red highlights while dragging and blue highlights in expansion mode on/off (colours `NichtBelegbar`, `Erweiterung`)
- `FarbenNachTyp`: `Aus` = default colours. `An` = the field with name and type in the colour of its card type (troop light red, tower light blue, building light green, base light yellow, spell light violet; colours in section `[3 - Colours]`). `Alternativ` = colours that stand out from the red, blue and green plot highlights: troop orange, tower turquoise, building yellow, base silver white, spell violet (colours `AltTruppe` etc.)
- `BeiMausAusblenden`: when the mouse is over a plot and the game shows its own info, the displays that the game's info window would cover are hidden (`Ueberdeckt`, default). `Nachbarn` hides the plot and its eight neighbours, `Feld` only this plot, `Alle` all displays, `Aus` turns this off
- `MenuesIgnorieren`: single menus over which the displays stay visible anyway (see below)
- `ImKampfSichtbar = true` shows the displays during battles too
- `MaxSterne`: up to which maximum level stars are shown instead of a bar
- colours of the star field `StufeNiedrig`, `StufeMittel`, `StufeMaximal` as HTML colour codes (e.g. `#FFE600`)
- `NamensfeldAnzeigen`, `SternenfeldAnzeigen`, `IsometrischeAnsicht`: state of the buttons "Name/type", "Levels" and "Iso view"
- `VerschiebungIsoX` / `VerschiebungIsoY`: like `VerschiebungX` / `VerschiebungY`, for the isometric view
- the keys (names like `F10`, `L`, `Keypad5`)

Save and press **F11** in the game. The file `nils.ninekings.feldanzeige.cfg.example-de` shows the content in advance (German version).

### Text size

All mods choose their text size by the same rule: base size at 1080p times screen height/1080 (1440p = 133%, 2160p = 200%). Below 1080p the text shrinks only with the square root (720p = 82%), and no text gets smaller than 14 px at 1080p.

## If nothing appears

After start, `BepInEx\LogOutput.log` must contain the line `... 3.70.0 geladen.` and `Feldanzeige aktiv.` If a line is missing or there is an error mentioning "Feldanzeige", please open an issue with the log.

## If the displays are missing although no menu is open

The mod writes to the log which menu hides the displays, e.g. `Feldanzeige ausgeblendet: Tutorial`. If a menu is named there that isn't visible, add its name to the config, e.g. `MenuesIgnorieren = Tutorial`, and press **F11**. **Shift + F10** also writes the state of all menus to the log.

## Uninstall

Delete `NineKingsFeldAnzeige.dll` from `BepInEx\plugins`.

## How it works

- Reads `Core.Kingdoms.KingdomAreaManager.areas` twice per second, i.e. all plots of the kingdom. Every plot with `Unlocked` and `HasPlaced` is shown, including the castle.
- Level: `KingdomArea.Placed.TooltipLevel` (the level the game itself shows), otherwise `CardLevel`. Maximum level: `Placed.MaxLevel` (no limit with `LimitlessLevels`).
- Name: I2 term `Building_<card>`, `Troop_<card>` or `Spell_<card>` via `I2.Loc.LocalizationManager.GetTranslation` (fallback `CardSo.GetTranslatedName()`). Type: `CardSo.GetTypeLocalizationKey()` translated the same way (fallback `IsTroop`/`IsBuilding`/`IsCastle`/`IsSpell`).
- Units: `KingdomArea.GetTroopCount()`, only if `IsTroop` is set.
- Position: outline of the plot graphic (`KingdomArea._renderer.bounds`), otherwise `MinCoord`/`MaxCoord` or `Center`, converted to the screen via `Camera.main`. Drawn every frame with Unity's IMGUI.
- Every query to the game is in its own small function. If something is missing in the installed game version, only that query fails (with a note in the log), not the whole detection.
- Menus: every game menu is a `UISubController<GameplayUI>` and is checked via `IsActive()` (e.g. `GameplayUI.ShopView`, `MerchantView`, `PolicyView`, `EndUI`). Exception: `GameplayUI.IsPlacingViewVisibleFromShop()`.
- Tile highlights: all `KingdomArea` without `Unlocked` while `GameplayUI.HoverCardView.IsDragging` is true and the left mouse button is held (red), or in expansion mode `GameplayUI.ConstructionView.IsActive()` (blue).
- Eye view: `m_IsTerrainViewActive` of `ShopView`, `MerchantView`, `PolicyView` and `DiplomatView`.
- Overview while unlocking: `KingdomArea.OnSwitchConstructionMode` only switches how the plots look, `ConstructionView` stays active. A Harmony prefix on `KingdomArea.MouseDown` holds back clicks on plots.
- Percent: plot damage from `KingdomArea.TotalDamage` (text `m_DamageTxt`, intercepted with a Harmony postfix on `UpdateTotalDamageText` and refreshed four times per second), unit values from `TerrainPopup` (`m_HealthVal` etc.), maximum values via `KingdomArea.TryGetPopupData` of all occupied plots. Only the displayed text is replaced, not the value.
- Damage above 2.15B: `KingdomArea.AddDamage` clamps `TotalDamage` to 2,147,483,646. A Harmony prefix on it adds up the passed damage in a separate sum per plot once the limit is reached. The game's value stays unchanged.
- Enemy troop count: `GameplayUI_BattleBar.UpdateBars_Internal` writes `+{0}` when a count equals `WaveOptionsSo.MaxUnits`. For your own army it adds `m_ExtraAlliedTroops`, the units above `WaveOptionsSo.KingdomAreaPhysicalTroopCap`, which are never spawned. A Harmony postfix rewrites both texts from `Wave.EnemiesAlive`, `Wave.TotalEnemies`, `Wave.AlliesAlive`, `Wave.TotalAllies` and the counters for display-only troops.
- Enemy health and damage: maximum and sum of `Troop.GetMaxHP()` and `Troop.GetAttackStrength()` over `Wave.Enemies` with `CurrentHP > 0`, spread over several frames.
- Enemies before the battle: `Wave.SpawnWave` fields the army as soon as the card selection closes and creates a new list `Wave.Enemies` for it. The panel reads that list and `Wave.WaveKing` until `GameplayData.Running` is set.
- Red effect: the button calls `GameplayManager.DisableEndlessRed`, the same function as the game's options menu. The game applies and saves the setting itself; the mod only updates the tick in the options menu (`OptionsUI.DisableEndlessRedToggle`). The tint starts in year 44 and grows in steps up to year 133.
- Otherwise display only: the Harmony patches only rewrite the text, count damage and detect the battle phase; nothing about how the game plays changes. If reading fails permanently after a game update, the display turns itself off and writes a message to the BepInEx log.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
