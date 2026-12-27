# 9 Kings Spielstand-Schutz (`NineKingsSchutz.dll`, 1.2.0)

Verhindert, dass ein Spielstand mit genullten Truppen deinen letzten Spielstand ohne Fehler überschreibt.

Das Spiel kann speichern, während die Truppen noch keine Werte haben, zum Beispiel kurz nach „Fortsetzen“, solange es die Truppen noch aufstellt. Karten, Stufen und Zauber bleiben dann erhalten, aber Gesundheit und Schaden aller Truppen stehen auf 0. Auch die Backup-Datei des Spiels wird dabei überschrieben.

- Immer wenn das Spiel den Durchgang schreibt, prüft die Mod vorher die Gesundheit aller Truppen. Alle Speicherwege laufen über dieselbe Methode (`GameplayStatistics.SaveSnapshot`), auch „Speichern und beenden“.
- Nicht geschrieben wird, wenn alle Truppen auf 0 stehen oder ein Feld auf 0 steht, das im gespeicherten Stand noch Werte hatte (gleicher Durchgang, gleiche Karte). `GameSnapshot.json` und `GameSnapshot.backup.json` bleiben, wie sie sind.
- Danach prüft die Mod im laufenden Spiel weiter. Bekommen die Truppen ihre Werte, wie beim normalen Laden, erscheint kein Hinweis. Fehlt durch das verhinderte Speichern ein Jahr, wird es außerhalb des Kampfes nachgeholt.
- Bleiben die Werte etwa 10 Sekunden lang auf 0, erscheint ein Hinweis (Deutsch oder Englisch, je nach Spielsprache). Er nennt die betroffenen Karten und umrandet ihre Felder rot. Ein Klick schließt ihn.
- So lädst du den letzten Spielstand ohne Fehler: mit Esc das Pausemenü öffnen, „Speichern und beenden“ anklicken und im Hauptmenü „Fortsetzen“ wählen. Der Spielstand wird dabei nicht überschrieben.
- Quests: Speichert die Mod Parallele Runs deine Quests, werden auch sie geprüft und mit dem letzten Stand derselben Quest verglichen. Zum Laden wählst du nach „Speichern und beenden“ auf der Questkarte **Laufende Quests** und dort **Fortsetzen**.
- Der verhinderte Stand landet im Unterordner `Blockiert` des Spielstand-Ordners.
- Enthält schon der gespeicherte Stand Nullwerte, speichert das Spiel normal und der Hinweis verweist auf die Sicherungen im Launcher. Von Quests gibt es keine Sicherungen, sie lassen sich im Pausemenü neu starten.
- Klappt die Prüfung selbst nicht, speichert das Spiel wie ohne die Mod. Mehrspieler-Durchgänge werden nicht geprüft.

An Werten, Karten und Kämpfen ändert die Mod nichts.

## Installation

`NineKingsSchutz.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log steht dann `9 Kings Spielstand-Schutz 1.2.0 geladen.`

## Einstellungen

Datei `BepInEx\config\nils.ninekings.schutz.cfg`, Abschnitt `[Allgemein]`:

- `Aktiv`: Schutz an/aus, Standard `true`
- `HinweisAnzeigen`: Hinweis im Spiel zeigen, Standard `true`
- `BlockierteBehalten`: wie viele verhinderte Stände aufgehoben werden, Standard `5`, `0` = keine
