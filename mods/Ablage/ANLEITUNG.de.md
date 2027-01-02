# 9 Kings Fähigkeiten-Ablage

Fügt der **Fähigkeitenauswahl vor dem Start eines Durchgangs** zwei Ablagefelder hinzu: **Not** und **Maybe**. Fähigkeiten, die du dort ablegst, verschwinden aus der langen Reihe unten. So bleibt die Reihe übersichtlich, und du siehst getrennt, was du nie nimmst und was vielleicht in Frage kommt.

- **Je Ansicht eigene Felder**: Die königsspezifischen, die universellen und die Regenbogen-Fähigkeiten haben jeweils ihre eigenen Felder. Wenn du mit den Pfeilen die Kategorie wechselst, wechseln die Felder mit.
- **Je König gespeichert**: Jeder König hat seine eigene Ablage, genau wie die Fähigkeiten selbst. Die Ablage bleibt auch nach einem Neustart des Spiels erhalten.
- Das Ablegen ändert nichts an deinen Fähigkeiten oder Stufen. Es geht nur um die Anzeige.

## Bedienung

| Was | Wie |
|---|---|
| Fähigkeit ablegen | Fähigkeit aus der Reihe unten mit der Maus auf das Feld **Not** oder **Maybe** ziehen (wie beim Einsetzen ins Raster) |
| … oder per Taste | Maus über die Fähigkeit halten und **N** (Not) oder **M** (Maybe) drücken |
| Zwischen den Feldern verschieben | Symbol von einem Feld ins andere ziehen, oder Maus darüber und **N** / **M** |
| Direkt ins Raster | Symbol aus dem Feld auf einen freien Platz im Raster ziehen |
| Aus dem Raster ablegen | Eingesetzte Fähigkeit aus dem Raster direkt auf **Not** oder **Maybe** ziehen |
| Blättern | Mausrad über einem Feld, wenn nicht alle Fähigkeiten hineinpassen (stufenlos, eine Raste = halbe Reihe) |
| Zurück in die Reihe | Symbol im Feld **anklicken**, aus dem Feld herausziehen, oder Maus darüber und **Rücktaste** |
| Feld verschieben | An der farbigen Kopfzeile packen und ziehen (die Position wird gespeichert) |
| Name und Effekt einer Fähigkeit | Maus über das Symbol im Feld halten |
| **Als Standard speichern** (oben rechts) | Merkt sich, wo jede Fähigkeit liegt: Raster, Not, Maybe oder Reihe |
| **Standard laden** (oben rechts) | Ersetzt die Einstellung des angezeigten Königs durch den Standard (zweimal klicken) |
| **F5** | Ablage ein/aus (aus = alle Fähigkeiten stehen wieder in der Reihe, nichts geht verloren; bleibt gespeichert) |
| **Shift + F5** | Aufbau des Fähigkeiten-Bildschirms ins Log schreiben (für die Fehlersuche) |

Die Mod verträgt sich mit der Speed-Mod (F6 bis F9) und der Feldanzeige (F10, F11). Alle können gleichzeitig im Plugins-Ordner liegen.

## Installation

BepInEx ist bei dir schon installiert (Speed-Mod, Feldanzeige). Dann reicht:

1. **`NineKingsAblage.dll`** nach `C:\Program Files (x86)\GOG Galaxy\Games\9 Kings\BepInEx\plugins\` kopieren.
2. Spiel starten. In `BepInEx\LogOutput.log` sollte stehen: `9 Kings Faehigkeiten-Ablage 1.15.0 geladen.`
3. Einen König wählen und die Fähigkeitenauswahl öffnen. Die beiden Felder erscheinen standardmäßig rechts am Bildschirmrand. Im Log steht dann `Faehigkeiten-Auswahl erkannt (Koenig: …)`.

## Einstellungen

Nach dem ersten Start gibt es `BepInEx\config\nils.ninekings.ablage.cfg`:

- `Groesse`: Größenfaktor für die Felder, Standard `1.0`, z.B. `1.2` oder `1.5`
- `SymbolGroesse`: wie groß die Symbole sind
- `FeldBreite`, `FeldHoehe`: Größe der Felder (Pixel bei 1080p)
- `NamenSchrift`: Schriftgröße der Namen unter den Symbolen
- `SpielSchrift = false`, falls die Schrift des Spiels in den Feldern Probleme macht
- `NamenAnzeigen = false`, wenn nur die Symbole zu sehen sein sollen
- `NotX`, `NotY`, `MaybeX`, `MaybeY`: Position der Felder (wird beim Verschieben mit der Maus automatisch gesetzt)
- die Tasten (Namen wie `F5`, `N`, `Keypad1`)

Änderungen an dieser Datei gelten nach einem Neustart des Spiels. Die Datei `nils.ninekings.ablage.cfg.beispiel` zeigt den Inhalt vorab.

Die Ablage selbst steht in `BepInEx\config\nils.ninekings.ablage.txt`, eine Zeile pro abgelegter Fähigkeit. Wer alles zurücksetzen will, löscht diese Datei bei geschlossenem Spiel.

## Standardeinstellung (neu in 1.14.0)

- Allgemeine Fähigkeiten (universell und Regenbogen) werden einmal für alle Könige gespeichert, Königsfähigkeiten für jeden König getrennt.
- Laden wirkt nur auf den angezeigten König und nur auf den gewählten Platz (1 bis 3). Sind für diesen König noch keine Königsfähigkeiten gespeichert, bleiben sie, wie sie sind.
- Allgemeine Fähigkeiten behalten ihr Feld im Raster. Eine Königsfähigkeit, deren Feld belegt ist, rückt auf das nächste freie. Gibt es keines, kommt sie in die Reihe.
- Der Standard steht in `BepInEx\config\nils.ninekings.ablage.standard.txt`, die vorige Fassung daneben als `.bak`.

## Wenn etwas nicht klappt

1. Fähigkeitenauswahl öffnen, die betroffene Kategorie anzeigen und **Shift + F5** drücken.
2. Spiel beenden und mir `BepInEx\LogOutput.log` und `BepInEx\ablage_dump.txt` schicken.

## Deinstallieren

`NineKingsAblage.dll` aus `BepInEx\plugins` löschen. Alle Fähigkeiten stehen dann wieder in der Reihe. Die Dateien `nils.ninekings.ablage.cfg` und `nils.ninekings.ablage.txt` in `BepInEx\config` kannst du löschen.

## Wie es funktioniert (technisch)

- Fähigkeiten-Bildschirm: `PerksUserInterface.PerksUI`. König: `PerksUI.selectedKing`. Ansicht: die aktuelle Kategorie `PerksUI.m_Categories[m_CategoryIndex]` (z.B. `KingOfNature`, `No_King`, `JackOfRainbow`).
- Die Reihe unten ist `PerksUI.handPerks` (`PerksUIHandPerks`, Liste `_handPerks` von `HandPerk`). Kennung einer Fähigkeit ist der Name ihres `Perk`-Objekts.
- Abgelegte Fähigkeiten nimmt die Mod mit `PerksUIHandPerks.RemovePerk` aus der Reihe, so wie das Spiel es beim Einsetzen ins Raster selbst tut. Zurück kommen sie über `PerksUI.RefreshHand`. Eingesetzte Fähigkeiten (`slotsManager.slots`) erscheinen nicht in den Feldern.
- Die Felder werden mit Unitys IMGUI gezeichnet. Darunter liegt eine unsichtbare UI-Fläche, damit Klicks auf die Felder nicht beim Spiel ankommen.
- Kein Harmony-Patch. Klappt das Auslesen nach einem Spielupdate dauerhaft nicht, schaltet sich die Mod ab und schreibt eine Meldung ins BepInEx-Log.

## Selbst bauen

Quellcode in `src/`. Voraussetzung: .NET SDK 6 oder neuer, BepInEx installiert und das Spiel einmal damit gestartet.

```
cd src
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

Die DLL liegt dann in `src\bin\Release\net6.0\`.


## Schriftgröße (neu in 1.9.0)

Alle Mods wählen ihre Schriftgröße nach derselben Regel: Grundgröße bei 1080p mal Bildschirmhöhe/1080 (1440p = 133 %, 2160p = 200 %). Unter 1080p schrumpft die Schrift nur mit der Wurzel mit (720p = 82 %), und kein Text wird kleiner als 14 px bei 1080p.

In der farbigen Kopfzeile jedes Feldes (Not / Maybe) sitzen rechts zwei Schalter **A–** und **A+**. Sie machen alle Texte der Ablage (Titel, Namen unter den Symbolen, Hinweise, Tooltip) in 10-%-Schritten kleiner oder größer (60 % bis 250 %). Kopfzeile und Namenszeilen wachsen mit, damit nichts abgeschnitten wird.

Die Stufe wird gespeichert: Eintrag `Schriftgroesse` im Abschnitt `[2 - Anzeige]` der .cfg (1 = Standard, 1.2 = 20 % größer).

Bauen ohne .NET SDK: Roslyn-Compiler aus dem NuGet-Paket microsoft.net.compilers.toolset (tasks\net472\csc.exe) mit /nostdlib gegen die DLLs in `9 Kings\dotnet` sowie die Referenzen aus der .csproj (BepInEx\core, BepInEx\interop).


## Erklärtext des Spiels (neu in 1.10.0)

Der große Erklärtext des Spiels unten in der Mitte (zur Fähigkeit unter der Maus) wird auf 85 % verkleinert und bricht um, sobald er sonst unter ein Ablagefeld reichen würde. Er wird höchstens so breit wie der freie Platz zwischen Not und Maybe. Größe einstellbar mit `SpielErklaerungGroesse` in `[2 - Anzeige]` (1 = Original). Schaltet man die Ablage mit F5 aus, bekommt der Text seine Originalgröße zurück.

## Größere Standardschrift (neu in 1.11.0)

Alle Texte der Ablagefelder (Kopfzeile, Namen unter den Symbolen, Tooltips) sind standardmäßig 20 % größer. "100 %" an A– / A+ meint diese neue Größe.

## Stufenloses Blättern (neu in 1.12.0)

Passen nicht alle Fähigkeiten in ein Feld, ist die nächste Reihe schon angeschnitten zu sehen: Die Symbole werden genau am Rahmen des Feldes abgeschnitten, statt erst nach dem Blättern aufzutauchen. Das Mausrad blättert stufenlos und gleitet weich nach (eine Raste = eine halbe Reihe), sodass jedes Symbol Stück für Stück ganz ins Bild rutscht. Auch angeschnittene Symbole lassen sich anklicken, ziehen und zeigen beim Darüberfahren ihren Tooltip. Die Bildlaufleiste rechts läuft mit.

## Tooltip ohne Doppelung (neu in 1.12.1)

Die Beschreibung im Tooltip wird ohne Schatten gezeichnet. Farbig hervorgehobene Werte wie +10 % bringen ihre eigene Farbe mit, der Schatten erschien dort als farbige Verdoppelung und machte sie schwer lesbar.

## Beschreibung im Infokasten des Spiels (neu in 1.12.2)

Die Textfläche für die Beschreibung unten in der Mitte ist jetzt immer so breit wie der freie Platz zwischen den Feldern. Vorher schrumpfte sie zusammen, sobald keine Beschreibung zu sehen war. Bleibt die Beschreibung einer ausgewählten Fähigkeit trotzdem leer, trägt die Mod sie nach und schreibt das ins Log (`Leere Beschreibung nachgetragen: …`).

## Fähigkeitsnamen in der Spielsprache (neu in 1.13.1)

Die Namen unter den Symbolen und in den Tooltips stehen jetzt in der im Spiel eingestellten Sprache, zum Beispiel „Agil“ statt „Agile“. Vorher waren sie immer englisch.
