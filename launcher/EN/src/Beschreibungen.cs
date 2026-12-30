using System.Collections.Generic;

namespace NineKingsLauncher
{
    // Erklärungen zu den bekannten Mods. Schlüssel = Dateiname ohne ".dll".
    // Kurz = Text fürs Maus-Over, Lang = Text für den Tab "Detailed explanations".
    internal sealed class ModBeschreibung
    {
        public string Name;
        public string Kurz;
        public string Lang;

        public ModBeschreibung(string name, string kurz, string lang)
        {
            Name = name;
            Kurz = kurz;
            Lang = lang;
        }
    }

    internal static class Beschreibungen
    {
        public static readonly Dictionary<string, ModBeschreibung> Bekannt =
            new Dictionary<string, ModBeschreibung>(System.StringComparer.OrdinalIgnoreCase)
        {
            {
                "NineKingsAblage", new ModBeschreibung(
                    "Perk Shelf",
                    "Two shelves \"Not\" and \"Maybe\" in the perk selection before a run. " +
                    "Shelved perks disappear from the long row at the bottom, so it stays easy to scan.\n\n" +
                    "How to use: drag a perk onto a shelf, or hover over it and press N / M. " +
                    "Click an icon on a shelf to bring it back. F5 turns the shelves on and off.",
                    "Adds two shelves to the perk selection before a run starts: Not and Maybe. " +
                    "Perks you put there disappear from the long row at the bottom. That way you see separately " +
                    "what you never take and what might be worth it.\n\n" +
                    "• Every view (king-specific, universal, rainbow) has its own shelves, and every king has his own. " +
                    "They are kept after a restart.\n" +
                    "• Shelving changes nothing about your perks or levels, it only affects the display.\n" +
                    "• Shelve: drag a perk onto Not or Maybe (also straight from the grid), or hover over it and press N or M.\n" +
                    "• Bring back: click the icon on the shelf, drag it out, or hover over it and press Backspace. Dragging from the shelf straight into the grid works too.\n" +
                    "• The mouse wheel over a shelf scrolls it, the coloured header moves it.\n" +
                    "• Save as default / Load default (top right): remembers a setup and loads it for any king.\n" +
                    "• F5: shelves on/off (nothing is lost). Shift+F5: write the screen layout to the log.\n" +
                    "• Text: the size follows the screen resolution. A– and A+ in a shelf's header make it smaller or larger.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.ablage.cfg (size, text, positions, keys). " +
                    "The shelves themselves are stored in nils.ninekings.ablage.txt.")
            },
            {
                "NineKingsFeldAnzeige", new ModBeschreibung(
                    "Tile Info",
                    "Shows name, type and upgrade level as stars (e.g. ★★★☆☆ 3/5) on every occupied tile, plus the unit count for troops. " +
                    "Green = maximum level reached.\n\n" +
                    "Also readable damage numbers (1,450,000 or 40.1 M), a percentage view compared to the best tile (F2) " +
                    "and coloured tile highlights while dragging a card. F10 turns the displays on and off.",
                    "Shows the current upgrade level and the maximum level right in the game on every occupied tile (including the castle).\n\n" +
                    "• Stars: one star per level up to the maximum, filled = reached, outline = open. The field is red (below half), yellow (half or more), green (maximum level), blue (above the maximum) or turquoise (can level up especially high). " +
                    "For very high maximum levels there is a bar, for cards without a limit e.g. \"Lv. 12\".\n" +
                    "• Above that the card's name and type in the game's language, optionally coloured by card type. Troops show the unit count after it (×12).\n" +
                    "• Readable numbers: damage numbers with thousands separators, large values as M, B, T instead of 4.01E+7. This also applies in the hover window.\n" +
                    "• Percentage view (F2 or the \"Values: number / %\" button): damage and unit values as a percentage of the strongest tile. Handy in the late game.\n" +
                    "• Damage above 2.15 B: the game's counter stops there, the mod keeps counting.\n" +
                    "• Enemy troops: the bar in battle shows the exact number instead of +999, with health and damage below (highest value and total).\n" +
                    "• Enemies before the battle: a panel on the right shows king, troop count, and health and damage of the strongest unit and of all troops. Switch it with \"Enemy info\" at the top right below the speed controls.\n" +
                    "• Your army before the battle: the same panel for your own troops, towers and base, compared with the enemy in percent. Switch it with \"Army info\".\n" +
                    "• Battle prediction (WORK IN PROGRESS): \"Total strength vs. enemy\" estimates how a battle will turn out and learns from every battle. It is not finished, cannot predict the outcome reliably and will be improved further. Don't rely on it alone for important decisions.\n" +
                    "• Live battle info: troops, health, damage and estimated total strength of both sides during the battle. Switch it with \"Live battle info\".\n" +
                    "• Compare health and damage: shows on every tile how many percent of the strongest tile it has. Off by default.\n" +
                    "• Victory info: a note tells you from when on enemy troops no longer get stronger in this run. Switch it with \"Victory info\".\n" +
                    "• Red effect: switch the red tint of the endless mode on and off directly in the game with \"Red effect\".\n" +
                    "• Extra info on hover: for support buildings, the area below the info window always shows which effect they currently apply, how often and on how many tiles, " +
                    "e.g. \"Damage +20 %, 3 times per year on 4 tiles\". Below that is what they have done so far, for spires also the healing in the last battle.\n" +
                    "• Colours while dragging: red = the card can't be used there, green = it can be used, yellow = the tile goes up a level.\n" +
                    "• Tile highlights: without dragging, locked tiles are red and free ones blue. When you hover over a tile or a hand card, tiles with the same card are green. " +
                    "In expansion mode, unlockable tiles are blue.\n" +
                    "• Blessings: whatever a chosen blessing affects (tiles, gold, well or hand cards) stays highlighted in turquoise until it takes effect.\n" +
                    "• Unlocking tiles: the 'View cards' button at the bottom centre shows your hand cards. A click on a tile first hides them again and unlocks nothing yet.\n" +
                    "• Enlarged or dragged hand cards stay in front of the displays, and the coloured highlights don't cover the info window.\n" +
                    "• The displays are hidden from the effects before a battle until after the card selection and behind game menus, and follow the camera and zoom.\n" +
                    "• Buttons on the left: name/type on/off, levels on/off, isometric view on/off, hover info on/off, stars and text larger/smaller, move position, colours by type (three variants), tiles normal/always/off, comparison, hover descriptions.\n" +
                    "• Text and buttons follow the screen resolution and stay readable on small screens too.\n" +
                    "• Keys: F10 displays on/off, F2 percent on/off, F11 reload config, Shift+F10 or Shift+F2 write data to the log.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.feldanzeige.cfg. The mod only reads and changes nothing about how the game plays.")
            },
            {
                "NineKingsKartenverlauf", new ModBeschreibung(
                    "Card History",
                    "Records the year, the target tile and the values before and after for every card you play and every decree you pick. " +
                    "Each run gets a table for Excel.\n\n" +
                    "The tables are in AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf. The mod changes nothing in your save.",
                    "Records what every card and every decree gave you, so you can see later what raised your values the most.\n\n" +
                    "• Every run gets its own table that opens in Excel.\n" +
                    "• One row per changed value: year, card or decree, target tile, affected tile, value before, value after and factor.\n" +
                    "• If a card or decree improves several tiles, all affected tiles are listed under the same number.\n" +
                    "• Whatever changes without a card, e.g. through buildings before the battle, is listed separately as \"In between\".\n" +
                    "• After loading, the history continues. If you load an older state, the cards played after it disappear from the table.\n" +
                    "• Location: the Kartenverlauf folder in the save folder in use, normally C:\\Users\\<name>\\AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.kartenverlauf.cfg. The mod only reads and changes nothing about your save or how the game plays.")
            },
            {
                "NineKingsNotebook", new ModBeschreibung(
                    "Low-PC Mode (Performance)",
                    "Less graphics load for weak PCs and laptops. By default the mod changes nothing.\n\n" +
                    "The main menu and the pause menu get a \"Performance\" button with resolution scale, particles, frame rate limit, " +
                    "sharpness and more. F3 toggles Low-PC Mode live, Shift+F3 shows the FPS.",
                    "Less graphics load, so 9 Kings runs more smoothly on weak laptops (integrated graphics, little cooling). " +
                    "The game itself only offers resolution, fullscreen, VSync and frame rate. The mod also sets what Unity has internally.\n\n" +
                    "• After installing, the game is unchanged. You set everything in the main menu or the pause menu (Esc) under \"Performance\". " +
                    "Changes take effect immediately and are saved.\n" +
                    "• The big Low-PC Mode switch applies a proven preset: 70 % resolution (upscaled with FSR), " +
                    "half the particle effects (the flame of the Flame Tower stays visible), at most 60 FPS, 15 FPS in the background.\n" +
                    "• Individual options: resolution scale, supersampling for strong PCs (up to 200 %), blur effects off, " +
                    "texture sharpness, image sharpening (FSR), post-processing off, half texture resolution.\n" +
                    "• At the bottom of the page, green text shows what is actually in effect.\n" +
                    "• Text: matched to the screen resolution and crisp. A– and A+ at the top right of the page make it smaller or larger (also for the FPS display).\n" +
                    "• Keys: F3 Low-PC Mode on/off for comparison (not saved), Shift+F3 FPS display, Shift+F10 system data to the log.\n\n" +
                    "Everything is changed in memory only. Without the mod the game is exactly as before. Goes well with StutterFix.")
            },
            {
                "NineKingsRuckelFix", new ModBeschreibung(
                    "StutterFix",
                    "Fixes stutters in big late-game battles. There the game tries thousands of times to unlock an achievement " +
                    "and writes expensive log lines on every failure.\n\n" +
                    "The mod lets only one attempt per achievement per minute through and measures stutters over 150 ms (Shift+F10 writes a summary to the log).",
                    "Against stuttering in big late-game battles.\n\n" +
                    "Cause: during battle the game keeps trying to unlock the achievement \"BeefedUp\". If GOG Galaxy is not signed in, every attempt fails " +
                    "and writes two log lines with an expensive stack trace, around 30,000 lines in a single battle. This froze the picture for almost a second when a battle started.\n\n" +
                    "• Achievement brake: at most one unlock attempt per achievement per minute, the rest is dropped immediately. " +
                    "If you are signed in to GOG, the achievement is still unlocked on the first attempt.\n" +
                    "• No more stack traces for normal log and warning messages. Errors keep their stack trace.\n" +
                    "• Stutter measurement: every frame over 150 ms goes to the log. Shift+F10 writes a summary.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.ruckelfix.cfg.")
            },
            {
                "NineKingsRuns", new ModBeschreibung(
                    "Parallel Runs",
                    "Up to five runs at the same time. When you start a new run, the current one is kept.\n\n" +
                    "In the singleplayer menu, the button \"All runs\" opens a list where you continue or delete them.",
                    "Play several runs side by side and switch between them at any time.\n\n" +
                    "• The singleplayer menu has a button \"All runs\" below \"New Run\". The list shows king, year, difficulty, lives, time played and enemies.\n" +
                    "• When you start a new run, the current one is parked instead of overwritten.\n" +
                    "• Continue loads the chosen run and parks the previous one. Deleted runs go to a recycle folder, which keeps the newest five.\n" +
                    "• Up to five runs at the same time, the number can be changed.\n" +
                    "• Quests are saved too, up to five side by side. The button \"Quests in progress\" on the quest map opens the list.\n" +
                    "• A multiplayer match no longer deletes the run in progress. It is the active one again afterwards.\n" +
                    "• The active run stays the game's normal save. You can go on with it even without the mod.\n" +
                    "• Parked runs are in the subfolder Runs of the save folder. GOG syncs them through the cloud.\n" +
                    "• The full version and the Steam demo use the same format.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.runs.cfg.")
            },
            {
                "NineKingsSchutz", new ModBeschreibung(
                    "Save Guard",
                    "Prevents a save with zeroed troops from overwriting your last save without errors.\n\n" +
                    "If your troops' stats are 0 when the game saves, nothing is written. If they stay at 0, a notice in the game names the affected tiles. " +
                    "Use \"Save and quit\" and then \"Continue\" to load your last save without errors.",
                    "Protects your run from having all troop stats drop to 0 and being saved that way.\n\n" +
                    "• Before every save the mod checks the health of all troops, including \"Save and quit\".\n" +
                    "• If all troops are at 0, or a plot that had values before is, nothing is saved. The last save without errors stays unchanged.\n" +
                    "• While loading, the stats are briefly 0 and no notice appears. If they stay at 0, a notice names the cards and outlines their tiles in red.\n" +
                    "• To load the last save without errors: \"Save and quit\" in the pause menu (Esc), then \"Continue\" in the main menu. This does not overwrite the save.\n" +
                    "• Quests saved by the Parallel Runs mod are protected the same way. To load a quest, use \"Quests in progress\" on the quest map.\n" +
                    "• The blocked save is kept in the subfolder Blockiert next to your save, the five newest remain.\n" +
                    "• The mod changes nothing about stats, cards or battles.\n" +
                    "• Complements Save Backup, which keeps older saves.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.schutz.cfg.")
            },
            {
                "NineKingsSicherung", new ModBeschreibung(
                    "Save Backup",
                    "Backs up your save automatically every time the game starts and every time it saves, " +
                    "so a lost or broken run doesn't cost you everything.\n\n" +
                    "The backups of the five newest years of every run in progress are kept, including parked runs. " +
                    "You can restore them in the \"Saves\" tab.",
                    "Backs up your save automatically, so a lost or reset run doesn't cost you everything.\n\n" +
                    "• Every time the game starts and every time it saves, the mod copies the save into its own folder with date, time and wave.\n" +
                    "• Location: the folder Sicherungen in the save folder in use, normally C:\\Users\\<Name>\\AppData\\LocalLow\\SadSocket\\9Kings\\Sicherungen.\n" +
                    "• The backups of the five newest years of every run in progress are kept, at most three per year. Older ones are removed automatically.\n" +
                    "• Saves that differ only in play time (e.g. just reloading) don't push out an older backup.\n" +
                    "• Saves in which the troops' stats are 0 are marked as broken. They don't count and never push out a healthy backup.\n" +
                    "• Quests and multiplayer matches are not backed up.\n" +
                    "• Restore them in the launcher in the \"Saves\" tab.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.sicherung.cfg (e.g. how many years keep their backups).")
            },
            {
                "NineKingsSpeedMod", new ModBeschreibung(
                    "Speed Mod",
                    "Three extra speed rows below the speed buttons at the top right, each 1x to 50x: Effect speed (effects before a battle until the troops are in position), Battle speed (the battle itself) and Everything else (outside effects and battle).\n\n" +
                    "The speed multiplies the game's setting. Keys: F6 effects, F7 battle, F1 everything else, Shift = slower, F8 back to 1x, F9 reload config.",
                    "Three speed rows right in the game, below the speed buttons at the top right:\n" +
                    "Effect speed 1x 2x 3x 5x 10x 15x 20x 30x 50x\n" +
                    "Battle speed 1x 2x 3x 5x 10x 15x 20x 30x 50x\n" +
                    "Everything else 1x 2x 3x 5x 10x 15x 20x 30x 50x\n\n" +
                    "• Effect speed applies from the moment effects are applied before a battle until the troops have taken their positions.\n" +
                    "• Battle speed only applies while the battle takes place.\n" +
                    "• Everything else only applies while no effects are being applied and no battle is taking place.\n" +
                    "• The title of the row currently in effect lights up. Point at it to see a short explanation.\n" +
                    "• The mod multiplies the game's speed: if the game is set to \"Fast\" and the mod to 5x, it runs 5x as fast as \"Fast\". Pause stays pause.\n" +
                    "• Slow battle slows the battle down in the same steps: –2x is half speed.\n" +
                    "• Keys: F6 effect speed, F7 battle speed, F1 everything else one step up, with Shift one step down, F8 all to the first step, F9 reload config.\n" +
                    "• Very high steps can look choppier. The total speed is capped at 100x.\n" +
                    "• Skip battle switch: calculates the battle as usual but as fast as possible. Afterwards a short note at the top says how it ended.\n" +
                    "• Pause battle: pauses the battle by button (or Pause key), or if you like every battle before it starts or after 1 or 2 seconds of battle time, e.g. to compare both armies.\n" +
                    "• Below that the TEXT SIZE row with A- and A+: makes the text of the speed buttons smaller or larger.\n\n" +
                    "Settings: BepInEx\\config\\nils.ninekings.speedmod.cfg (own steps, labels, size, position, keys).")
            },
            {
                "NineKingsStatistik", new ModBeschreibung(
                    "Statistics",
                    "\"Statistics\" button in the main menu, the pause menu and at the end of a run (or F4). Shows level, highest win, " +
                    "runs, most years, unlocked perks and play time for each of the nine kings. Plus a ranking of the kings and a page for the Joker (Tab).\n\n" +
                    "A skull (T) marks the three weakest kings, an hourglass (Z) the three with the least play time. F switches the win colours.",
                    "Adds a Statistics button to the main menu (above \"Quit\"), to the pause menu during a run and to the menu at the end of a run. " +
                    "It opens a page with a card for each of the nine kings:\n\n" +
                    "• The king's level with a bar compared to the strongest king, and the XP to the next level.\n" +
                    "• Highest win with difficulty and the most years on exactly that difficulty, plus 25 numbered squares for all difficulties.\n" +
                    "• Runs, most years in one finished run with the difficulty, own unlocked perks and play time.\n" +
                    "• At the top a summary row with runs, play time, kings with a win, universal perks and rainbow perks.\n" +
                    "• Ranking (key Tab): kings by highest difficulty won, highest year (first by its difficulty, then by the number), play time and level, plus enemies, damage, gold and most played card.\n" +
                    "• Joker (Tab again): his own card and the ranking with him as the tenth entry.\n" +
                    "• Markers: skull (key T) for the three weakest kings, hourglass (key Z) for the three with the least play time. " +
                    "Size and colour show the rank (red, yellow, green).\n" +
                    "• Win colours (key F): groups, single colour or gradient.\n" +
                    "• Open and close with F4, close also with Esc, Back or a click outside.\n" +
                    "• Text: matched to the screen resolution and crisp. A– and A+ at the bottom right make it smaller or larger.\n\n" +
                    "The mod counts years, enemies, damage, gold and cards only from its installation on, years only once a run has ended. All other values come from your save. " +
                    "Settings: BepInEx\\config\\nils.ninekings.statistik.cfg.")
            },
        };
    }
}
