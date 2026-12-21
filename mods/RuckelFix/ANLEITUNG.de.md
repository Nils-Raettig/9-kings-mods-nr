# 9 Kings RuckelFix

Gegen das Ruckeln in großen Lategame-Kämpfen.

## Was war los?

Im Log (`BepInEx\LogOutput.log`) standen zwischen den beiden Shift+F10-Dumps rund um **einen** Kampf etwa **30.000 Zeilen** dieser Art:

```
[GOGStoreServices] Trying to unlock achievement ACHIEV_9
[GOGStoreServices] User not signed in, cannot unlock achievement ACHIEV_9
```

Das Spiel versucht im Kampf ständig, den Erfolg Nr. 9 („BeefedUp“) freizuschalten, vermutlich einmal pro Einheit oder Treffer. Weil GOG Galaxy nicht angemeldet ist, scheitert jeder Versuch und schreibt zwei Log-Zeilen, jede mit einem teuren Stacktrace. Im ganzen Log sind es über 170.000 solcher Zeilen. Im Video steht das Bild beim Kampfbeginn rund 0,8 Sekunden lang still.

## Was macht die Mod?

1. **Erfolgs-Bremse:** Pro Erfolg wird höchstens ein Freischalt-Versuch pro Minute durchgelassen, alle weiteren werden sofort verworfen. Bist du bei GOG angemeldet, wird der Erfolg beim ersten Versuch trotzdem freigeschaltet.
2. **Keine Stacktraces** bei normalen Unity-Log- und Warnmeldungen. Fehler behalten ihren Stacktrace.
3. **Ruckler-Messung:** Jedes Bild, das länger als 150 ms dauert, landet im Log, z.B.
   `Ruckler: 640 ms (Erfolgs-Aufrufe im Bild: 0 durchgelassen, 2400 verworfen)`.
   **Shift+F10** schreibt eine Zusammenfassung (Zahl der Ruckler, schlimmster Ruckler, verworfene Aufrufe pro Erfolg). Das passt zu deinen anderen Shift+F10-Dumps.

## Installation

`NineKingsRuckelFix.dll` nach `...\9 Kings\BepInEx\plugins\` kopieren und das Spiel starten. Im Log steht dann:
`9 Kings RuckelFix 1.0.0 geladen.` und `Erfolgs-Bremse aktiv (3 von 3 Varianten ...)`.

## Testen

Einen großen Kampf spielen, danach Shift+F10 drücken und `LogOutput.log` anschauen:
- Ruckelt es nicht mehr und es gibt viele „verworfen“-Zeilen: Ursache gefunden und behoben.
- Ruckelt es weiter, obwohl kaum Erfolgs-Aufrufe im Ruckler-Bild stehen: Dann liegt es an etwas anderem (z.B. sehr viele Einheiten auf einmal), und die Ruckler-Zeilen helfen bei der weiteren Suche.

## Einstellungen

Datei `BepInEx\config\nils.ninekings.ruckelfix.cfg` (entsteht beim ersten Start, Vorlage: `nils.ninekings.ruckelfix.cfg.beispiel`). Änderungen wirken nach einem Neustart des Spiels.

## Deinstallieren

`NineKingsRuckelFix.dll` aus `BepInEx\plugins` löschen.

## Technisch

Harmony-Prefix auf alle drei Varianten von `Core.GOGStoreServices.UnlockAchievement` (Enum, int, string). Pro Schlüssel (`ACHIEV_<Nr>`) wird der Zeitpunkt des letzten durchgelassenen Aufrufs gemerkt; innerhalb desselben Bildes wird immer durchgelassen, falls eine Variante intern die andere aufruft. Stacktraces: `Application.SetStackTraceLogType(LogType.Log/Warning, StackTraceLogType.None)`.
