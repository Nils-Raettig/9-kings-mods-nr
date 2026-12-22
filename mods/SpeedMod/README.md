# 9 Kings Speed Mod (`NineKingsSpeedMod.dll`, 1.6.0)

Two independent speed rows, right in the game below the speed buttons at the top right:

```
 TILES  1x 2x 3x 5x 10x 15x 20x 30x 50x
BATTLE  1x 2x 3x 5x 10x 15x 20x 30x 50x
```

Click a number to set the step. The active step glows white, the others are dimmed, just like the game's speed arrows. The label of the row that currently applies glows too (TILES while effects are applied to the tiles before the battle starts, BATTLE in battle). The rest of the time the game runs at its normal speed and neither label glows. The text uses the game's pixel font, and the buttons show and hide together with the game's speed display.

The mod multiplies the speed you set in the game. If the game is on "fast" and the mod on 5x, it runs 5 times as fast as "fast". Pause stays pause.

**Blessing highlight:** while the TILES step applies, the highlight on tiles affected by a blessing stays visible as long as at normal speed (at most 4 real seconds).

The keyboard works too:

| Key | Effect |
|---|---|
| **F6** | tiles speed (effects applied before the battle starts) one step up |
| **F7** | battle speed one step up |
| **Shift + F6 / F7** | one step down |
| **F8** | both back to the first step |
| **F9** | reload the config file without restarting |

## Installation

1. Install BepInEx 6 for IL2CPP (see the [main README](../../README.md#installation)) and start the game once, or use the 9 Kings Mod Launcher.
2. Copy `NineKingsSpeedMod.dll` to `...\9 Kings\BepInEx\plugins\`.
3. Start the game. The log should contain `9 Kings Speed Mod 1.6.0 loaded.`

## Changing the steps

After the first start with the mod you will find
`...\9 Kings\BepInEx\config\nils.ninekings.speedmod.cfg`.
Open it with a text editor and change e.g.:

```
[2 - Battle]
Stufen = 1, 4, 8, 20
```

Save and press **F9** in the game. The button rows are rebuilt with the new steps.

Under `[4 - Display]` you can adjust the look:
- `Groesse`: 1 = matching the game's speed buttons, e.g. 1.3 for larger
- `VerschiebungX` / `VerschiebungY`: fine-tune the position (in game pixels, positive Y = up)
- `KnoepfeAnzeigen = false` hides the buttons (keys still work)
- `SchriftSchalterAnzeigen = true` adds a TEXT row with A- and A+ below the speed rows to change the text size of the buttons (saved as `Schriftgroesse`)
- `SegenMarkierungVerlaengern` turns the longer blessing highlight on or off, `SegenMarkierungMaxSekunden` limits how long it stays (default 4)
- `Beschriftung` in sections `[1 - Tiles (effects and upgrades)]` and `[2 - Battle]` changes the texts TILES and BATTLE (the default texts follow the game language, a text of your own is always used)

The keys can be changed there too (names like `F6`, `K`, `Alpha1`, `Keypad5`). The German version's example file `nils.ninekings.speedmod.cfg.example-de` shows the content in advance.

Note: so that 30x and 50x really apply, the mod allows Unity up to 1 second of game time per frame at high steps (normally 1/3 s). Very high steps can therefore look choppier, and at a low frame rate they don't quite reach their speed. Overall the speed is limited to 100x (Unity limit), i.e. game speed × step.

## Uninstall

Delete `NineKingsSpeedMod.dll` from `BepInEx\plugins`.

## How it works

- Every frame the mod reads the speed the game wants (`Core.Game.GetGameSpeed()`) and sets `Time.timeScale` = game speed × active step.
- Battle is detected via `Core.Wave.Data.CombatOn`. If true, the battle step applies.
- The effects before battle are detected by reading along with the game's own sequence (`WaveEffectProcessor.ProcessStartEffects()`, via Harmony). The tiles step applies only while an effect is really running there; tiles without an effect, the open shop and the troops lining up run at normal speed. If a different game version lacks this sequence, the tiles step applies to all the time outside battle, and the log says so.
- If `Time.timeScale` is 0 (pause), the mod doesn't interfere. If both rows are at 1x, the mod doesn't query the game at all. The battle state is queried at most every 0.2 seconds.
- The buttons are normal uGUI objects (TextMeshPro text + button), attached as children of `Core.GameplayUI_ChangeSpeedView` and placed below its buttons. Font and font material are taken from an existing HUD text.
- Blessing highlight: Harmony intercepts `Cataclysm.ShowTerrains()` and `HideTerrains()` (also for Cornucopia and Reclamation). If the highlight was only visible briefly (under 2 s, i.e. played automatically), hiding is delayed by the missing time: visible time × tiles step. Longer displays (e.g. preview with the mouse) stay unchanged. Nothing applies in battle or at 1x.
- No change to game files.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
