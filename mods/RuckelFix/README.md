# 9 Kings StutterFix (`NineKingsRuckelFix.dll`, 1.0.0)

Fixes the stutters in big late-game battles.

## What was going on?

Around **one** battle, the log (`BepInEx\LogOutput.log`) contained about **30,000 lines** like these:

```
[GOGStoreServices] Trying to unlock achievement ACHIEV_9
[GOGStoreServices] User not signed in, cannot unlock achievement ACHIEV_9
```

During battle the game keeps trying to unlock achievement no. 9 ("BeefedUp"), probably once per unit or hit. When GOG Galaxy is not signed in, every attempt fails and writes two log lines, each with an expensive stack trace. The whole log had more than 170,000 such lines, and the picture froze for about 0.8 seconds at the start of a battle.

## What does the mod do?

1. **Achievement brake:** per achievement, at most one unlock attempt per minute gets through; all others are dropped immediately. If you are signed in to GOG, the achievement is still unlocked on the first attempt.
2. **No stack traces** for normal Unity log and warning messages. Errors keep their stack trace.
3. **Stutter measurement:** every frame that takes longer than 150 ms is written to the log, e.g.
   `Stutter: 640 ms (achievement calls in this frame: 0 passed, 2400 dropped)`.
   **Shift+F10** writes a summary (number of stutters, worst stutter, dropped calls per achievement).

## Installation

Copy `NineKingsRuckelFix.dll` to `...\9 Kings\BepInEx\plugins\` and start the game (or use the GameStar Mod Launcher). The log then shows `9 Kings StutterFix 1.0.0 loaded. Achievement brake: on, ...`.

## Checking the effect

Play a big battle, then press Shift+F10 and look at `LogOutput.log`:
- No more stutters and many "dropped" entries: cause found and fixed.
- Still stuttering although there are hardly any achievement calls in the stutter frames: the cause is something else (e.g. very many units at once), and the stutter lines help to find it.

## Settings

File `BepInEx\config\nils.ninekings.ruckelfix.cfg` (created on first start; example of the German version: `nils.ninekings.ruckelfix.cfg.example-de`). Sections in the English version: `[1 - Achievements]` (`Bremse`, `SekundenZwischenVersuchen`), `[2 - Log]` (`KeineStacktraces`), `[3 - Measurement]` (`RucklerProtokollieren`, `GrenzwertMs`, `Taste`). Changes apply after restarting the game.

## Uninstall

Delete `NineKingsRuckelFix.dll` from `BepInEx\plugins`.

## How it works

Harmony prefix on all three variants of `Core.GOGStoreServices.UnlockAchievement` (enum, int, string). For each key (`ACHIEV_<no>`) the time of the last call that was let through is remembered; within the same frame, calls are always let through in case one variant calls another internally. Stack traces: `Application.SetStackTraceLogType(LogType.Log/Warning, StackTraceLogType.None)`.

## Building

See [Building](../../README.md#building) in the main README. Source: `DE/` (German) and `EN/` (English).
