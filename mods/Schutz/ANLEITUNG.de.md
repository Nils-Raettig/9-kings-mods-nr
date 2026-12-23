# 9 Kings Spielstand-Schutz (`NineKingsSchutz.dll`, 1.0.0)

Verhindert, dass ein Spielstand mit genullten Truppen deinen guten Spielstand überschreibt.

Das Spiel kann speichern, während die Truppen noch keine Werte haben, zum Beispiel solange ein Durchgang noch lädt. Karten, Stufen und Zauber bleiben dann erhalten, aber Gesundheit und Schaden aller Truppen stehen auf 0. Auch die Backup-Datei des Spiels wird dabei überschrieben.

- Immer wenn das Spiel den Durchgang schreibt, prüft die Mod vorher die Gesundheit aller Truppen. Alle Speicherwege laufen über dieselbe Methode (`GameplayStatistics.SaveSnapshot`), auch „Speichern und beenden“.
- Nicht geschrieben wird, wenn alle Truppen auf 0 stehen oder ein Feld auf 0 steht, das im gespeicherten Stand noch Werte hatte (gleicher Durchgang, gleiche Karte). `GameSnapshot.json` und `GameSnapshot.backup.json` bleiben, wie sie sind.
- Im Spiel erscheint ein Hinweis (Deutsch oder Englisch, je nach Spielsprache). Geh ins Hauptmenü und setze den Durchgang fort, dann lädt das Spiel den guten Stand. Ein Klick schließt den Hinweis.
- Der verhinderte Stand landet im Unterordner `Blockiert` des Spielstand-Ordners.
- Enthält schon der gespeicherte Stand Nullwerte, speichert das Spiel normal und der Hinweis verweist auf die Sicherungen im Launcher.
- Klappt die Prüfung selbst nicht, speichert das Spiel wie ohne die Mod. Mehrspieler-Durchgänge werden nicht geprüft.

An Werten, Karten und Kämpfen ändert die Mod nichts.

## Installation

`NineKingsSchutz.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log steht dann `9 Kings Spielstand-Schutz 1.0.0 geladen.`

## Einstellungen

Datei `BepInEx\config\nils.ninekings.schutz.cfg`, Abschnitt `[Allgemein]`:

- `Aktiv`: Schutz an/aus, Standard `true`
- `HinweisAnzeigen`: Hinweis im Spiel zeigen, Standard `true`
- `BlockierteBehalten`: wie viele verhinderte Stände aufgehoben werden, Standard `5`, `0` = keine
