# 9 Kings Parallele Runs (`NineKingsRuns.dll`, 1.1.1)

Bis zu fünf Runs gleichzeitig. Startest du einen neuen Run, bleibt der laufende erhalten.

## Bedienung

Im Hauptmenü auf **Einzelspieler**. Unter „Neuer Durchlauf“ steht der Knopf **Alle Runs (2/5)**. Hinter „Neuer Durchlauf“ steht dieselbe Zahl der belegten Plätze. „Alle Runs“ öffnet eine Liste mit König, Jahr, Schwierigkeit, Leben, Spielzeit, Gegnern und Speicherzeit.

- **Fortsetzen** lädt den gewählten Run. Der bisher aktive wird geparkt.
- **Neuer Run** führt wie gewohnt zur Königswahl. Geparkt wird der laufende Run erst, wenn der neue wirklich beginnt. Brichst du die Königswahl ab, ändert sich nichts.
- **Löschen** fragt einmal nach. Gelöschte Runs liegen danach noch im Ordner `Runs\Papierkorb`, die fünf neuesten bleiben erhalten.
- Sind alle Plätze belegt, startet kein weiterer Run, bis du einen beendest oder löschst.
- „Aufgeben“, „Neustart“ und eine Niederlage beenden wie im Original nur den aktiven Run.
- Das Spiel verwirft normalerweise einen Run, den es nicht laden kann, sobald du die Warnung bestätigst. Mit der Mod bleibt er in der Liste.
- **A−** und **A+** ändern die Schriftgröße, Esc schließt die Liste.

## Quests

Ohne Mod speichert das Spiel Quests nicht: Wer aufhört, verliert sie. Mit der Mod wird eine Quest wie ein normaler Run nach jedem Jahr gespeichert, und bis zu fünf Quests laufen nebeneinander, zusätzlich zu den fünf Runs.

- Auf der Questkarte öffnet der Knopf **Laufende Quests (2/5)** die Liste zum Fortsetzen und Löschen. Auch tägliche Quests stehen dort.
- Im Pausemenü einer Quest gibt es ab Jahr 2 **Speichern und beenden**.
- Gewonnene, verlorene, aufgegebene und neu gestartete Quests verschwinden aus der Liste. Spielst du nach dem Sieg weiter, erscheint die Quest beim nächsten Speichern wieder.

## Mehrspieler

Ein Match benutzt dieselbe Datei wie der Einzelspieler. Ohne Mod löscht der Start eines Matches den laufenden Run. Mit der Mod wird er geparkt und ist wieder der aktive Run, sobald du ins Hauptmenü zurückkehrst.

Mehrere Matches nebeneinander gibt es nicht: Das Spiel kann ein unterbrochenes Match nicht fortsetzen. Es beendet es beim nächsten Öffnen des Mehrspielers, ein Ranglisten-Match zählt dann als abgebrochen. Daran ändert die Mod nichts.

## Wo die Runs liegen

Im Spielstand-Ordner `C:\Users\<Name>\AppData\LocalLow\SadSocket\9Kings`:

| Datei | Inhalt |
|---|---|
| `GameSnapshot.json` | der aktive Run, wie im Spiel ohne Mod |
| `Runs\*.json` | die geparkten Runs, jeder ein vollständiger Spielstand |
| `Runs\Quests` | die laufenden Quests |
| `Runs\Mehrspieler` | ein unterbrochenes Match, bis das Spiel es abrechnet |
| `9KingsSettings.json` | Fortschritt, Freischaltungen und Einstellungen, für alle Runs gemeinsam |

Den aktiven Run lädt das Spiel auch ohne die Mod. Nimmst du sie heraus, bleiben die geparkten Runs im Ordner liegen. Hat eine Version im Launcher einen eigenen Spielstand, gilt deren Ordner, zum Beispiel `9Kings Demo`.

## GOG, Steam und Steam-Demo

- **GOG:** Galaxy gleicht den ganzen Spielstand-Ordner samt Unterordnern ab, also auch `Runs`. Auf jedem PC muss die Mod installiert sein, damit du die geparkten Runs siehst. Beende das Spiel und warte, bis Galaxy fertig abgeglichen hat, bevor du am anderen PC startest. Meldet Galaxy einen Konflikt, wähle den Stand des PCs, an dem du zuletzt gespielt hast.
- **Eigener Spielstand im Launcher:** Dieser Ordner gehört nicht zur GOG-Cloud. Dann hilft die Übertragung von Hand.
- **Steam und Steam-Demo:** Sie nutzen denselben Ordner und dasselbe Format wie die GOG-Version. Das Spiel lädt einen Run, wenn die ersten beiden Stellen der Version übereinstimmen (1.0.3 und 1.0.5 passen zusammen) und es alle Karten des Runs kennt. Passt ein Run nicht, bleibt er unverändert geparkt und die Liste nennt den Grund. Für einen anderen PC überträgst du die Runs von Hand.

## Runs auf einen anderen PC übertragen

1. 9 Kings auf beiden PCs beenden.
2. Auf dem alten PC `Win + R` drücken, `%USERPROFILE%\AppData\LocalLow\SadSocket\9Kings` eingeben und Enter drücken.
3. `GameSnapshot.json` und den Ordner `Runs` auf einen USB-Stick oder in einen Cloud-Ordner kopieren.
4. Auf dem neuen PC denselben Ordner öffnen. Gibt es den Unterordner `Runs` noch nicht, lege ihn an.
5. Den Inhalt des mitgebrachten Ordners `Runs` samt Unterordner `Quests` in den Ordner `Runs` kopieren.
6. Die mitgebrachte `GameSnapshot.json` ebenfalls **in den Ordner `Runs`** kopieren, am besten umbenannt, zum Beispiel in `Vom alten PC.json`. So überschreibt sie dort keinen laufenden Run.
7. Spiel starten, **Einzelspieler**, **Alle Runs**. Alle übertragenen Runs stehen in der Liste.

Der Dateiname ist egal, die Datei muss nur auf `.json` enden. Einzelne Runs überträgst du genauso.

Soll auch der Fortschritt (Stufen, Freischaltungen, Statistik) mit, kopiere zusätzlich `9KingsSettings.json` in den Spielstand-Ordner. Sie **ersetzt** den Fortschritt auf dem neuen PC, sichere die dortige Datei vorher.

Zwischen zwei Versionen auf demselben PC überträgt der Launcher alles mit „Spielstand einer anderen Version übernehmen“, auch die geparkten Runs und Quests. Auf Wunsch bleiben die eigenen Runs der Zielversion zusätzlich geparkt.

## Zusammen mit den anderen Mods

- **Spielstand-Sicherung** ab 1.4.0 behält fünf Sicherungen je laufendem Run. Ältere Versionen behalten fünf für alle zusammen. Ab 1.4.1 überspringt sie Mehrspieler-Matches. Ab 1.4.2 behält sie die Sicherungen der fünf neuesten Jahre je Run.
- **Launcher:** Der Reiter „Spielstände“ zeigt jeden Run mit seinen Sicherungen. Stellst du die Sicherung eines anderen Runs wieder her, wird der laufende geparkt. Er kann Runs auch löschen. Sie landen im selben Ordner `Runs\Papierkorb` wie im Spiel gelöschte.
- **Spielstand-Schutz** und **Kartenverlauf** unterscheiden die Runs selbst.

## Installation

`NineKingsRuns.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log steht dann `9 Kings Parallele Runs 1.1.1 geladen.`

## Einstellungen

Datei `BepInEx\config\nils.ninekings.runs.cfg`:

- `HoechstzahlRuns`: wie viele Runs und wie viele Quests jeweils gleichzeitig laufen dürfen, Standard `5`, höchstens `20`
- `GeloeschteBehalten`: wie viele gelöschte Runs im Papierkorb bleiben, Standard `5`, `0` = keine
- `Schriftgroesse`: Schriftgröße der Liste, Standard `1`
