# 9 Kings Speed Mod (`NineKingsSpeedMod.dll`, 1.18.0)

Three rows to speed the game up and one to slow the battle down, right in the game below the speed buttons at the top right:

```
 Effect speed  1x 2x 3x 5x 10x 15x 20x 30x 50x
 Battle speed  1x 2x 3x 5x 10x 15x 20x 30x 50x
  Slow battle  –2x –3x –5x –10x –15x –20x –30x –50x
Everything else  1x 2x 3x 5x 10x 15x 20x 30x 50x
Instant effects  off on    Skip battle  off on
Pause battle  now  before start  after 1 s  after 2 s
```

Click a number to set the step. The rows sit on a dark panel so they stand out from the battlefield. The selected step is yellow on its own green field, the others are light gray. The title of the row that currently applies is yellow too. The text uses the game's pixel font, and the buttons show and hide together with the game's speed display.

The mod multiplies the speed you set in the game. If the game is on "fast" and the mod on 5x, it runs 5 times as fast as "fast". Pause stays pause.

| Row | When it applies |
|---|---|
| **Effect speed** | from the moment effects are applied before a battle until the troops have taken their positions |
| **Battle speed** | only while the battle takes place, until all enemies are defeated |
| **Everything else** | only while no effects are being applied and no battle is taking place, e.g. while placing cards or when the units cheer after a victory |

**Slow battle:** this row slows the battle down by the same degree as `Battle speed` speeds it up. –2x is half speed, –10x a tenth. Its steps are light blue. Only one step applies, faster or slower. Click the selected slow step again, or 1x, for normal speed. A skipped battle is not slowed down. The automatic pause counts battle time: at –10x `after 1 s` comes after ten real seconds, but at the same point of the battle.

At 1x a row leaves the game at its normal speed. Point at a row's title to see a short explanation.

Two switches below the rows save even more time. They work independently of each other and are remembered:

| Switch | What it does |
|---|---|
| **Instant effects** | Effects before and after a battle and blessings are applied at once instead of being shown one after another. The order and the result stay the same. |
| **Skip battle** | The battle is calculated by the game as usual but not played out. Victory, defeat, losses, rewards and statistics come from the real battle. A note at the top shows that a battle took place and how it ended. |

While a battle is skipped, the picture stands still and the note at the top shows every two seconds how many enemies are left. The picture also stands still briefly while instant effects are applied. The game's fixed delays before and after the battle are left out, and a boss's death scene runs fast-forward. During a pause, in windows and in the card selection you see the game as usual.

**Pause battle:** `now` pauses the current battle and then reads `resume`, the **Pause** key does the same. Unlike in the pause menu everything stays visible, e.g. to read the strength of the enemy army. With `after 1 s` and `after 2 s` every battle pauses by itself after one or two seconds of battle time. If both are on, it pauses twice. This counts game time at normal speed, so the battle stops at the same point at any speed step and also with Skip battle on. After `resume` skipping continues. Not available in multiplayer.

**Pause before the battle:** with `before start` on, the game waits after your last card as soon as all effects have been applied. The battle only begins when you click `resume` or press the **Pause** key. If the tile info mod is installed, its panels for your army and the enemy show the state after the last card. Years without a battle are not paused. The switch is saved and can be combined with the other pauses and with Skip battle.

**Blessing highlight:** while the game is sped up, the highlight on tiles affected by a blessing stays visible as long as at normal speed (at most 4 real seconds).

The keyboard works too:

| Key | Effect |
|---|---|
| **F6** | effect speed one step up |
| **F7** | battle speed one step up |
| **Pause** | pause or resume the battle |
| **F1** | everything else one step up |
| **Shift + F6 / F7 / F1** | one step down, for battle speed (F7) also slower than 1x |
| **F8** | all three back to the first step |
| **F9** | reload the config file without restarting |

## Installation

1. Install BepInEx 6 for IL2CPP (see the [main README](../../README.md#installation)) and start the game once, or use the 9 Kings Mod Launcher.
2. Copy `NineKingsSpeedMod.dll` to `...\9 Kings\BepInEx\plugins\`.
3. Start the game. The log should contain `9 Kings Speed Mod 1.18.0 loaded.`

## Changing the steps

After the first start with the mod you will find
`...\9 Kings\BepInEx\config\nils.ninekings.speedmod.cfg`.
Open it with a text editor and change e.g.:

```
[2 - Battle]
Stufen = 1, 4, 8, 20
```

Save and press **F9** in the game. The button rows are rebuilt with the new steps. The row for slowing down uses all steps above 1 from the battle section.

`OhneAblauf` in section `[1 - Tiles (effects and upgrades)]` and `Ueberspringen` in section `[2 - Battle]` hold the state of the two switches. With `OhneAblaufTaste` and `UeberspringenTaste` you can assign keys to them (default: none).

`PauseTaste` (key), `PauseVonSelbst` (switch) and `PauseNachSekunden` (default 2), plus `FruehePause` and `FruehePauseNachSekunden` (default 1) for the early pause and `PauseVorKampf` for the pause before the battle, in section `[2 - Battle]` belong to pausing the battle.

The panel scales with the screen resolution, just like the game's own interface. On narrow screens (3:2, 4:3, 5:4) it shrinks a little by itself so that it does not cover the battlefield. If the text is too small for you, use **A+**.

Under `[4 - Display]` you can adjust the look:
- `Groesse`: 1 = matching the game's speed buttons, e.g. 1.3 for larger
- `VerschiebungX` / `VerschiebungY`: fine-tune the position (in game pixels, positive Y = up)
- `VerlangsamenAnzeigen = false` hides the row for slowing the battle down
- `Standbild = false` keeps the picture moving while skipping
- `KnoepfeAnzeigen = false` hides the buttons (keys still work)
- `SchriftSchalterAnzeigen = true` adds a TEXT row with A- and A+ below the speed rows to change the text size of the buttons (saved as `Schriftgroesse`)
- `SegenMarkierungVerlaengern` turns the longer blessing highlight on or off, `SegenMarkierungMaxSekunden` limits how long it stays (default 4)
- `ErklaerungenAnzeigen = false` turns off the explanations when pointing at the titles
- `Beschriftung` in sections `[1 - Tiles (effects and upgrades)]`, `[2 - Battle]` and `[5 - Game speed]` changes the titles of the rows (the default titles follow the game language, a text of your own is always used)

The keys can be changed there too (names like `F6`, `K`, `Alpha1`, `Keypad5`). The German version's example file `nils.ninekings.speedmod.cfg.example-de` shows the content in advance.

Note: so that 30x and 50x really apply, the mod allows Unity up to 1 second of game time per frame at high steps (normally 1/3 s). Very high steps can therefore look choppier, and at a low frame rate they don't quite reach their speed. Overall the speed is limited to 100x (Unity limit), i.e. game speed × step.

## Uninstall

Delete `NineKingsSpeedMod.dll` from `BepInEx\plugins`.

## How it works

- Every frame the mod reads the speed the game wants (`Core.Game.GetGameSpeed()`) and sets `Time.timeScale` = game speed × active step.
- Battle speed applies while `Core.Wave.Data.CombatOn` is set. It already ends when all enemies are defeated (`Wave.m_EndBatleTime`), before the units start cheering.
- The effects before battle are detected by reading along with the game's own sequence (`WaveEffectProcessor.ProcessStartEffects()`, via Harmony). If a different game version lacks this sequence, effect speed only starts when the troops line up, and the log says so.
- Instant effects: the mod steps through the game's own effect coroutines (`ProcessStartEffects`, `ProcessEndEffects`, `ProcessCataclismEffects`) itself and leaves out their `WaitForSeconds` pauses. It still waits for everything the game really waits for (shop or chest open, level-ups, new units).
- Skip battle: the game's normal battle simulation runs as fast as the computer can calculate it, without a frame rate limit and almost without rendering (one picture every two seconds). Each step covers 0.05 s of game time, up to 1/3 s with very large armies (more only if the selected battle speed takes larger steps anyway).
- If `Time.timeScale` is 0 (pause), the mod doesn't interfere.
- The buttons are normal uGUI objects (TextMeshPro text + button), attached as children of `Core.GameplayUI_ChangeSpeedView` and placed below its buttons. Font and font material are taken from an existing HUD text.
- Blessing highlight: Harmony intercepts `Cataclysm.ShowTerrains()` and `HideTerrains()` (also for Cornucopia and Reclamation). If the highlight was only visible briefly (under 2 s, i.e. played automatically), hiding is delayed by the missing time: visible time × current step. Longer displays (e.g. preview with the mouse) stay unchanged. Nothing applies in battle or at 1x.
- No change to game files.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
