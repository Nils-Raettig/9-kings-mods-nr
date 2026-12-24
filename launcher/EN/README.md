# 9 Kings Mod Launcher – English version

Unzip the folder anywhere and start `9-Kings-Mod-Launcher.exe`.

- The launcher finds the GOG version, the Steam version and the Steam demo of 9 Kings on its own. If there is more than one, it asks which one to load. You can switch any time with the **Version** button at the top.
- If BepInEx and the mods are missing in the chosen version, **Start game** offers to install them from the `Mod-Package` folder next to the launcher (folder name `Mod-Paket`). All mods are enabled afterwards.
- **Mods** tab: tick = the mod is loaded the next time the game starts. **Detailed explanations** tab: what each mod does. **Saves** tab: restore backups of the Save Backup mod (backups with zeroed troop stats are marked as broken), choose a shared or separate save per version. If the backup belongs to a different run and the Parallel Runs mod is on, the current run is parked first, and you will find it in the game under "All runs".
- The buttons above **Start game** create/reset a separate save for the chosen version or take over the save of another version. The previous save is always backed up first to `AppData\LocalLow\SadSocket\Launcher-Sicherungen`.
- Mod check: on start the launcher reads all mods from `BepInEx\plugins` and `plugins_aus` and shows the version stored in the mod itself (the one BepInEx writes to its log, otherwise the file version). While it is open it checks again whenever a file there changes or the window comes back to the front: new versions are filled in, mods that are gone disappear from the list, new ones show up. Ticks you haven't applied yet are kept.
- **Reinstall mods …** (Mods tab) puts BepInEx, the Doorstop loader, `BepInEx.cfg` and all mods back from the launcher's mod package, overwriting newer or changed mod files too. Which mods are on or off stays as it is, so do your mod settings, `interop`/`cache` and all saves.
- Installation progress window: while the mods are being installed or reinstalled, a window with a progress bar shows the current step (Doorstop loader, .NET runtime, BepInEx, mods), the percentage and the number of copied files. This also works when "Program Files" requires administrator rights.
- Faster first start: the launcher sets `PreloadIL2CPPInteropAssemblies = false` in the game's `BepInEx\config\BepInEx.cfg`. Otherwise BepInEx loads all ~150 freshly generated interop files (about 85 MB) before the mods, and the virus scanner checks each of them, which took almost five minutes on one PC.
- First-start progress window: if you start the game while BepInEx has not generated its interop files yet (after installing, or with an empty `BepInEx\interop`), the launcher opens a window with a progress bar. It follows `BepInEx\LogOutput.log` and shows the current step (reading game files, Cpp2IL, generating interop files, loading mods), the percentage and the elapsed time. When everything is loaded it closes itself after three seconds. You can close it at any time, the game keeps loading.
- Buttons, tabs and check boxes grow with the font size (**Text -/+**). When space runs short, button rows wrap, the header buttons move below the title and long notes wrap instead of being cut off or overlapping.
- In the Steam demo the Perk Shelf mod is not installed and shown greyed out, because the demo has no perks.
- The window opens wide enough for the active-mods note and the buttons at the bottom to sit side by side. In a narrower window the buttons move up and the note goes below them, so nothing is covered (e.g. 4K with 150 % Windows scaling).
- Your saves are in `C:\Users\<Name>\AppData\LocalLow\SadSocket\9Kings`. Copy that folder too if you move to a new PC.

Made with the help of AI (Claude).
