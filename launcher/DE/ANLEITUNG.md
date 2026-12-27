# 9 Kings Mod-Launcher

Rechts neben den Reitern steht das Info-Feld „Erstellt mit Hilfe von KI (Claude)“.

Startet 9 Kings und schaltet die BepInEx-Mods per Haken ein und aus.

## Bedienung

- **Tab „Mods“**: Alle Mods aus `BepInEx\plugins` mit Haken. Haken weg = die Mod ist beim nächsten Spielstart aus.
  Fährst du mit der Maus über eine Mod, erscheint ein Hinweisfenster mit der Erklärung. Der Schalter „Kurze Erklärungen beim Überfahren mit der Maus zeigen“ oben rechts schaltet das ein und aus und wird gespeichert.
- **Tab „Ausführliche Erklärungen“**: Alle Mods mit ausführlicher Erklärung, Tasten und Einstellungsdatei untereinander.
- **Tab „Spielstände“**: Zeigt jeden Run als eigene, hervorgehobene Zeile: aktiver Run, geparkte Runs, laufende Quests und frühere Runs, von denen es nur noch Sicherungen gibt. Darunter stehen die Sicherungen dieses Runs aus der Mod „Spielstand-Sicherung“ (Ordner `Sicherungen` im genutzten Spielstand-Ordner). Jede Zeile nennt König, Jahr, Leben, Schwierigkeit und Gegner, der Streifen links ist beim aktiven Run gold, bei geparkten Runs und Quests mint und bei früheren Runs grau. Von Quests gibt es keine Sicherungen. **Run löschen …** (oder Entf) löscht nach einer Nachfrage den Run der gewählten Zeile, auf Wunsch samt seinen Sicherungen. Der letzte Stand liegt danach noch in `Runs\Papierkorb`, die fünf neuesten bleiben (Einstellung `GeloeschteBehalten` der Mod „Parallele Runs“). Zum Zurückholen verschiebst du die Datei von dort in den Ordner `Runs`, bei einer Quest nach `Runs\Quests`. Unter der Liste steht, in welcher Spielversion die Mod „Parallele Runs“ eingeschaltet ist. Sicherung auswählen und **Wiederherstellen** (oder Doppelklick) kopiert den Spielstand zurück. Vorher wird der aktuelle Stand in `Sicherungen_vor_Wiederherstellung` gesichert (die 10 neuesten bleiben). Zurückgeschrieben wird nur der Run dieser Sicherung (`GameSnapshot*.json`), nicht Einstellungen und Freischaltungen. Läuft das Spiel, verweigert der Launcher das Wiederherstellen. Sicherungen, in denen die Truppenwerte auf 0 stehen, sind als „defekt“ markiert. Gehört die Sicherung zu einem anderen Run und ist die Mod „Parallele Runs“ eingeschaltet, wird der aktive Run vorher geparkt und steht im Spiel unter „Alle Runs“. Ohne die Mod weist der Launcher darauf hin, dass der aktive Run ersetzt wird. Ist der Run der Sicherung gerade geparkt, ersetzt die Sicherung den geparkten Stand, der vorher ebenfalls gesichert wird.
- **Über GOG Galaxy starten** (Standard, Haken unten links): Der Launcher startet das Spiel über GOG Galaxy (`GalaxyClient.exe /command=runGame`), damit Erfolge und GOG-Cloud-Speicherstände funktionieren. Die Mods werden trotzdem geladen. Haken weg = das Spiel startet direkt ohne Galaxy. Findet der Launcher GOG Galaxy nicht, bietet er den direkten Start an. Die Wahl steht als `Start=Plattform|Direkt` in `launcher.ini`.
- **GOG oder Steam**: Der Launcher erkennt selbst, wo 9 Kings installiert ist (GOG über den Eintrag von GOG Galaxy, Steam über die Steam-Bibliotheken und `appmanifest_2784470.acf`, die Steam-Demo über `appmanifest_3122250.acf`). Ist das Spiel mehrfach installiert, fragt er beim Start, welche Version er laden soll. Mit „Auswahl merken“ fragt er nicht mehr. Oben steht immer der Knopf **Version: GOG …** (bzw. Steam/Steam-Demo): Er zeigt die geladene Version und öffnet die Auswahl, dort auch „Anderen Ordner wählen …“. Die Wahl steht als `Version=GOG|Steam|Steam-Demo|Fragen` in `launcher.ini`.
- Die Startoption unten links passt sich an: **Über GOG Galaxy starten** bzw. **Über Steam starten** (`steam://rungameid/2784470`), der Startknopf zeigt „Spiel starten (GOG)“ oder „(Steam)“.
- **Mods installieren**: Fehlt in der gewählten Spielversion BepInEx (z. B. in einer frisch installierten Steam-Demo), fragt der Launcher, ob er BepInEx und alle Mods dort installieren soll. Er installiert immer aus seinem eigenen `Mod-Paket` (siehe unten), nicht aus einer anderen Spielversion. `interop`, `cache` und Logs erzeugt BepInEx beim ersten Start passend zur Spielversion. Unter „Programme“ fragt Windows einmal nach Administratorrechten. Lehnt man ab, bietet „Spiel starten“ die Installation erneut an.
- **Gemeinsamer oder eigener Spielstand**: Alle Versionen (GOG, Steam, Steam-Demo) speichern standardmäßig im selben Ordner `AppData\LocalLow\SadSocket\9Kings`, wie vom Spiel vorgesehen. Startet man eine andere Version als zuletzt, fragt der Launcher einmal: gemeinsam lassen, eigener Spielstand mit Kopie des jetzigen Stands, oder eigener Spielstand mit völligem Neustart. Jederzeit änderbar im Reiter „Spielstände“ über **Gemeinsam oder eigener Spielstand …**. Ein eigener Spielstand liegt in `SadSocket\9Kings Demo` (bzw. `9Kings GOG`/`9Kings Steam`), die Wahl steht in `BepInEx\config\nils.ninekings.spielstandordner.txt` der jeweiligen Version, umgesetzt von der Mod `NineKingsSpielstandOrdner.dll` (taucht nicht in der Mod-Liste auf). Ein vorhandener eigener Stand wird nie überschrieben, sondern mit `_alt_<Datum>` beiseitegelegt. Eigene Spielstände werden nicht über die Cloud abgeglichen. Erfolge kommen von GOG bzw. Steam und sind je Plattform getrennt.
- **Knöpfe über „Spiel starten“**: **Eigenen Spielstand für diese Version erstellen** (bzw. **… zurücksetzen**, wenn schon einer da ist) legt nach einer Warnung einen leeren, versionseigenen Spielstand an. **Spielstand einer anderen Version übernehmen** fragt, von welcher Version (bzw. welchem Spielstand-Ordner) kopiert werden soll, und ersetzt damit den Stand der gewählten Version, samt geparkten Runs und Quests. Die Auswahl zeigt zu jedem Spielstand den aktiven Run und die geparkten Runs. Mit dem Haken „Die Runs … behalten und zusätzlich parken“ bleiben die bisherigen Runs dieser Version als geparkte Runs erhalten. Gibt es einen Run in beiden Spielständen, gilt der übernommene Stand. Nutzt die Version den gemeinsamen Spielstand, gilt die Übernahme für alle Versionen, die ihn nutzen. Was die Statistik-Mod selbst mitzählt (Jahre, Gegner, Schaden, Gold, Karten), liegt nicht im Spielstand, sondern bei den Einstellungen der Spielversion. Diese Zahlen bleiben beim Zurücksetzen und Übernehmen unverändert.
- **Steam-Demo**: Die Fähigkeiten-Ablage funktioniert in der Demo nicht (dort gibt es keine Fähigkeiten). Der Launcher installiert sie dort nicht, zeigt sie in der Liste grau mit „geht nicht in der Demo“ und lässt sie nicht einschalten. Die Statistik-Mod (ab 1.16.0) zeigt in der Demo die Könige, die es nur in der Vollversion gibt, ausgegraut mit „Fehlt in der Demo“.
- **Parallele Runs in jeder Version**: Die Fenster für eigenen und übernommenen Spielstand zeigen, in welcher Spielversion die Mod eingeschaltet, ausgeschaltet oder nicht installiert ist. Enthält der Spielstand geparkte Runs oder Quests und fehlt die Mod in der geladenen Version, bietet der Launcher an, sie einzuschalten oder zu installieren.
- **Sicherungen je Version**: Vor jedem Zurücksetzen oder Übernehmen sichert der Launcher den bisherigen Stand nach `SadSocket\Launcher-Sicherungen\<Ordnername>\<Zeit>_<Anlass>` (je Ordner die 20 neuesten). Die Mod „Spielstand-Sicherung“ sichert während des Spiels in den jeweiligen Spielstand-Ordner (`…\Sicherungen`), mit eigenem Spielstand also getrennt je Version. Beim Übernehmen werden diese Sicherungen nicht mitkopiert.
- **Mod-Paket**: Neben der exe liegt der Ordner `Mod-Paket` mit BepInEx, Doorstop-Lader (`version.dll`), `dotnet\`, `BepInEx.cfg` und allen Mods (alle eingeschaltet). Alle Installationen laufen daraus. Fehlt das Paket, legt der Launcher es einmal aus einer Installation mit Mods an. Lädt der Launcher eine Installation mit Mods, übernimmt er neuere Mod-Dateien ins Paket. Persönliche Mod-Einstellungen sind nicht im Paket.
- **Mod-Check**: Beim Start liest der Launcher alle Mods aus `BepInEx\plugins` und `plugins_aus` ein und zeigt die Version, die in der Mod selbst steht (die Angabe, die BepInEx auch ins Log schreibt, sonst die Dateiversion). Solange er offen ist, prüft er das erneut, sobald sich dort eine Datei ändert oder das Fenster wieder in den Vordergrund kommt: neue Versionen werden eingetragen, nicht mehr vorhandene Mods verschwinden aus der Liste, neu hinzugekommene erscheinen. Noch nicht übernommene Haken bleiben dabei erhalten.
- **Änderungen übernehmen**: schaltet die Mods um, ohne das Spiel zu starten.
- Weitere Knöpfe: Alle an, Alle aus, Neu einlesen, Plugins-Ordner, Konfig-Ordner und BepInEx-Log öffnen.
- **Mods neu installieren …** (Reiter „Mods“): spielt BepInEx, den Doorstop-Lader, `BepInEx.cfg` und alle Mods neu aus dem `Mod-Paket` des Launchers auf und überschreibt dabei auch neuere oder geänderte Mod-Dateien. Welche Mods ein- oder ausgeschaltet sind, bleibt erhalten (eine ausgeschaltete Mod wird in `plugins_aus` ersetzt), ebenso die persönlichen Mod-Einstellungen, `interop`/`cache` und alle Spielstände. Unter „Programme“ fragt Windows einmal nach Administratorrechten.
- **Fortschrittsfenster beim Installieren**: Beim Installieren und beim Neuinstallieren der Mods zeigt ein Fenster mit Fortschrittsbalken den aktuellen Schritt (Doorstop-Lader, .NET-Laufzeit, BepInEx, Mods), Prozent und die Zahl der kopierten Dateien. Das gilt auch, wenn unter „Programme“ mit Administratorrechten kopiert wird.
- **Schnellerer erster Start**: Der Launcher stellt in `BepInEx\config\BepInEx.cfg` der Spielversion `PreloadIL2CPPInteropAssemblies = false` ein (bei Installation, Neuinstallation, beim Umschalten von Mods und beim Start, soweit der Ordner beschreibbar ist). Sonst lädt BepInEx vor den Mods alle rund 150 Interop-Dateien (zusammen etwa 85 MB). Beim ersten Start sind die frisch erzeugt und werden dabei vom Virenscanner geprüft, das dauerte auf einem PC knapp fünf Minuten (Log: „Preloaded 154 interop assemblies in 282789ms“). Ohne Vorladen lädt .NET nur die Dateien, die die Mods brauchen.
- **Fortschrittsfenster beim ersten Start**: Startet man das Spiel, solange BepInEx die Interop-Dateien noch nicht erzeugt hat (nach Installation oder bei leerem `BepInEx\interop`), öffnet der Launcher ein Fenster mit Fortschrittsbalken. Es liest `BepInEx\LogOutput.log` mit und zeigt den aktuellen Schritt (Spieldateien auslesen, Cpp2IL, Interop-Dateien erzeugen, Mods laden), Prozent und die verstrichene Zeit. Ist alles geladen, schließt es sich nach drei Sekunden selbst. Man kann es jederzeit schließen, das Spiel lädt trotzdem weiter.
- „Launcher nach dem Start schließen“ wird gespeichert.

## Optik

Oben rechts schaltet **Optik: Spiel / Optik: Schlicht** zwischen zwei Darstellungen um, die Wahl wird gespeichert.

- **Spiel** (Standard): dunkles Petrol mit Minzrand und Gold wie in den Menüs der Mods, die Pixelschrift des Spiels (TauSans) und das Spiel-Symbol im Kopf.
- **Schlicht**: normale Windows-Darstellung.

Die Spielschrift wird nicht mitgeliefert. Der Launcher liest sie beim ersten Start aus den Spieldateien (`9Kings_Data`) und legt sie als `TauSans.ttf` neben sich ab. Der erste Start dauert dadurch ein paar Sekunden länger.

## Schriftgröße

Die Grundgröße richtet sich nach der Bildschirmauflösung (bei Full-HD etwa 30 % größer als die Windows-Standardschrift, bei höheren Auflösungen entsprechend mehr). **Schrift -** und **Schrift +** oben rechts verkleinern bzw. vergrößern sie in 10-%-Schritten, das Fenster wächst mit. Die Stufe steht als `SchriftStufe` in `launcher.ini`.

Alle Knöpfe, Reiter und Häkchen wachsen mit der Schrift mit (Größe aus dem gemessenen Text plus Innenabstand). Wird es eng, brechen die Knopfleisten in mehrere Reihen um, die Kopfknöpfe rücken unter den Titel, lange Hinweise brechen um, statt abgeschnitten zu werden oder sich zu überlappen.

Das Fenster ist beim Start so breit, dass der Hinweis zu den aktiven Mods und die Knöpfe unten nebeneinander passen (soweit der Bildschirm reicht). Ist das Fenster schmaler, rücken die Knöpfe nach oben und der Hinweis mit den Häkchen darunter, nichts wird überdeckt (z. B. 4K mit 150 % Windows-Skalierung).

In der Spiel-Optik schaltet ein Klick auf das goldene Kästchen (oder die Leertaste bzw. ein Doppelklick auf die Zeile) die Mod um.

## Wie das Ausschalten funktioniert

Eine ausgeschaltete Mod wird von `BepInEx\plugins` nach `BepInEx\plugins_aus` verschoben. BepInEx lädt diesen Ordner nicht. Beim Einschalten wandert die DLL zurück. Es wird nichts gelöscht. Neue Mods einfach wie bisher nach `BepInEx\plugins` kopieren, der Launcher zeigt sie nach „Neu einlesen“ an.

Liegt das Spiel unter `C:\Program Files`, braucht das Verschieben Administratorrechte. Der Launcher fragt dann einmal per Windows-Abfrage (UAC) nach. Das Spiel selbst startet ohne Administratorrechte.

Solange 9 Kings läuft, lassen sich die Mods nicht umschalten.

## Installation

Der Ordner kann irgendwo liegen. Der Launcher sucht das Spiel selbst (eigener Ordner, `C:\Program Files\GOG Galaxy\Games\9 Kings`, `C:\Program Files (x86)\...`). Findet er es nicht, oben rechts **Spielordner …** wählen. Die Wahl steht danach in `launcher.ini`.

## Selbst bauen

Braucht nur das .NET Framework 4, das in Windows steckt:

```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /codepage:65001 /target:winexe /optimize+ /out:"9-Kings-Mod-Launcher.exe" /win32icon:src\spiel.ico /win32manifest:src\app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\Launcher.cs src\Beschreibungen.cs src\Optik.cs src\Spielstaende.cs src\Plattform.cs src\Installieren.cs src\Spielstandwahl.cs src\Spielstandknoepfe.cs src\ErsterStart.cs src\Fortschritt.cs src\Runs.cs src\Bildlaufleiste.cs
```

Dasselbe erledigt `launcher\DE\build.cmd` im Repository. Das Symbol (`src\spiel.ico`) gehört zum Spiel und liegt nicht bei. Ohne die Datei lässt du `/win32icon` weg.

Die kleine Mod `NineKingsSpielstandOrdner.dll` (Quelle im Repository unter `mods\SpielstandOrdner`) liegt im Mod-Paket.

Die Erklärungen der Mods stehen in `src\Beschreibungen.cs`. Eine Mod ohne Eintrag dort erscheint trotzdem in der Liste, nur ohne Erklärung.
