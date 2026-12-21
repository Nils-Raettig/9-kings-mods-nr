# 9 Kings Save Folder (`NineKingsSpielstandOrdner.dll`, 1.0.0)

A small helper mod of the GameStar Mod Launcher. It does not appear in the launcher's mod list and is the same for the German and English version.

All versions of 9 Kings (GOG, Steam, Steam demo) save to the same folder by default: `%USERPROFILE%\AppData\LocalLow\SadSocket\9Kings`. If you choose a separate save for one version in the launcher, the launcher writes the folder name (e.g. `9Kings Demo`) to `BepInEx\config\nils.ninekings.spielstandordner.txt` of that version. This mod then redirects `Application.persistentDataPath` to `SadSocket\<folder name>` with a Harmony prefix.

If the file is missing or empty, the mod changes nothing.
