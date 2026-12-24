# 9 Kings Kartenverlauf (`NineKingsKartenverlauf.dll`, 1.0.0)

Schreibt zu jeder gespielten Karte und jedem Erlass das Jahr, das Zielfeld und die Werte davor und danach mit. So lässt sich später nachsehen, welche Karte und welcher Erlass am meisten gebracht hat.

- Jeder Durchgang bekommt eine eigene Tabelle, die sich mit Excel öffnen lässt.
- Verbessert eine Karte oder ein Erlass mehrere Felder, stehen alle betroffenen Felder unter derselben Nummer.
- Die Mod liest nur mit. Am Spielstand und am Spielverlauf ändert sie nichts.

## Wo liegt der Verlauf?

Im Unterordner `Kartenverlauf` des genutzten Spielstand-Ordners, normalerweise `AppData\LocalLow\SadSocket\9Kings\Kartenverlauf`. Hat eine Spielversion im Mod-Launcher einen eigenen Spielstand, liegt der Verlauf in deren Ordner.

- `<Datum>_<Uhrzeit>_<König>_<Seed>.csv`: die Tabelle zum Ansehen
- `Rohdaten\<gleicher Name>.jsonl`: die vollständige Mitschrift, aus der die Tabelle entsteht. Bitte nicht löschen, solange der Durchgang läuft.

## Was steht in der Tabelle?

Eine Zeile je geändertem Wert:

| Spalte | Bedeutung |
|---|---|
| Nr. | Laufende Nummer der Karte oder des Erlasses. Alle Zeilen mit derselben Nummer gehören zusammen. |
| Jahr | Jahr im Durchgang |
| Art | Karte, Erlass oder Dazwischen |
| Karte/Erlass | Name in der Sprache des Spiels |
| Zielfeld | Feld, auf das die Karte gelegt wurde |
| Feld, Karte auf dem Feld | Feld, dessen Wert sich geändert hat, und was darauf steht |
| Wert | z. B. Stufe, Einheiten, Gesundheit, Schaden, Angriffe/Sek., Krit-Chance, Gift |
| Davor, Danach | der Wert vor und nach der Karte |
| Faktor | Danach geteilt durch Davor |
| Hinweis | Steht hier „Die Aktion davor wirkte noch nach“, lassen sich zwei schnell hintereinander gespielte Karten nicht sauber trennen. |

**Dazwischen** sammelt, was sich ohne gespielte Karte geändert hat, etwa durch Gebäude vor dem Kampf. So wird es keiner Karte zugerechnet.

Bei Erlassen stehen zusätzlich die geänderten Spielregeln in der Tabelle (Feld „Alle Felder“), mit dem internen Namen des Spiels.

Ist die Tabelle gerade in Excel geöffnet, kann die Mod sie nicht beschreiben. Sie holt alles nach, sobald die Datei wieder frei ist und die nächste Karte gespielt wird.

## Speichern und Laden

Nach dem Laden geht der Verlauf in derselben Datei weiter. Lädst du einen älteren Stand desselben Durchgangs, verschwinden die Karten, die danach gespielt wurden, aus der Tabelle. In den Rohdaten bleiben sie erhalten.

Bei einem Durchgang, der schon vor der Installation begonnen hat, beginnt der Verlauf mit der ersten Karte nach der Installation. Mehrspieler-Durchgänge werden nicht mitgeschrieben.

## Installation

`NineKingsKartenverlauf.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log steht dann `9 Kings Kartenverlauf 1.0.0 geladen. Ordner: ...`.

## Einstellungen

Datei `BepInEx\config\nils.ninekings.kartenverlauf.cfg` (entsteht beim ersten Start, Vorschau: `nils.ninekings.kartenverlauf.cfg.example-de`). Änderungen wirken nach einem Neustart des Spiels.

- `Ordner`: eigener Ordner für den Verlauf, leer = neben dem Spielstand
- `AenderungenDazwischen`: `false` blendet die Einträge „Dazwischen“ in der Tabelle aus

## Deinstallieren

`NineKingsKartenverlauf.dll` aus `BepInEx\plugins` löschen. Der Ordner `Kartenverlauf` bleibt, bis du ihn löschst.
