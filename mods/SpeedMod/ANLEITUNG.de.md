# 9 Kings Speed Mod

Drei Tempo-Reihen zum Beschleunigen und eine zum Verlangsamen des Kampfs, direkt im Spiel unter den Tempo-Knöpfen oben rechts:

```
    Effekttempo  1x 2x 3x 5x 10x 15x 20x 30x 50x
     Kampftempo  1x 2x 3x 5x 10x 15x 20x 30x 50x
Kampf langsamer  –2x –3x –5x –10x –15x –20x –30x –50x
Sonstiges Spiel  1x 2x 3x 5x 10x 15x 20x 30x 50x
Effekte ohne Ablauf  aus an    Kampf überspringen  aus an
Kampf pausieren  jetzt  vor Beginn  nach 1 s  nach 2 s
```

Ein Klick auf eine Zahl stellt die Stufe ein. Die Reihen liegen auf einer dunklen Fläche, damit sie sich vom Spielfeld abheben. Die gewählte Stufe ist gelb auf einem eigenen grünen Feld, die anderen sind hellgrau. Der Titel der Reihe, die gerade wirkt, ist ebenfalls gelb. Die Schrift ist die Pixelschrift des Spiels (passend zur eingestellten Sprache), die Knöpfe blenden sich mit der Tempo-Anzeige des Spiels ein und aus.

| Reihe | Wann sie wirkt |
|---|---|
| **Effekttempo** | ab dem Moment, in dem vor dem Kampf Effekte angewendet werden, bis die Truppen ihre Position eingenommen haben |
| **Kampftempo** | nur während des Kampfs, bis alle Gegner besiegt sind |
| **Sonstiges Spiel** | nur, wenn gerade keine Effekte angewendet werden und kein Kampf stattfindet, z.B. beim Ausspielen der Karten oder beim Jubel nach dem Sieg |

**Kampf langsamer:** Diese Reihe bremst den Kampf im gleichen Maß, wie „Kampftempo“ ihn beschleunigt. –2x ist halbes Tempo, –10x ein Zehntel. Ihre Stufen sind hellblau. Es gilt immer nur eine Stufe, schneller oder langsamer. Ein Klick auf die gewählte langsame Stufe oder auf 1x stellt wieder das normale Tempo ein. Ein übersprungener Kampf wird nicht verlangsamt. Die automatische Pause zählt in Kampfzeit: Bei –10x kommt „nach 1 s“ also erst nach zehn echten Sekunden, aber an derselben Stelle des Kampfs.

Bei 1x lässt eine Reihe das normale Tempo des Spiels unverändert. Fährst du mit der Maus auf den Titel einer Reihe, erscheint eine kurze Erklärung.

Zwei Schalter unter den Reihen sparen noch mehr Zeit. Sie wirken unabhängig voneinander und bleiben gespeichert:

| Schalter | Was er macht |
|---|---|
| **Effekte ohne Ablauf** | Effekte vor und nach dem Kampf und Segen werden sofort angewendet, statt nacheinander gezeigt zu werden. Reihenfolge und Wirkung bleiben gleich. |
| **Kampf überspringen** | Das Spiel berechnet den Kampf ganz normal, zeigt ihn aber nicht. Sieg, Niederlage, Verluste, Belohnungen und Statistik kommen aus dem echten Kampf. Ein Hinweis oben zeigt, dass gekämpft wurde und wie es ausging. |

Solange der Kampf übersprungen wird, verdeckt eine dunkle Fläche das Spielfeld, und der Hinweis oben zählt die verbliebenen Gegner herunter. Sind beide Schalter an, gilt das schon ab den Effekten vor dem Kampf. Die festen Wartezeiten des Spiels vor und nach dem Kampf entfallen, auch die Sterbeszene eines Bosses läuft im Zeitraffer hinter der Fläche. Bei einer Pause, einem Fenster und in der Kartenauswahl ist das Spiel wie gewohnt zu sehen.

**Kampf pausieren:** „jetzt“ hält den laufenden Kampf an und heißt dann „weiter“, die Taste **Pause** macht dasselbe. Anders als im Pausemenü bleibt alles sichtbar, z.B. um die Stärke der gegnerischen Armee abzulesen. Mit „nach 1 s“ und „nach 2 s“ hält jeder Kampf nach einer bzw. zwei Sekunden Kampfzeit von selbst an. Sind beide eingeschaltet, hält er zweimal an. Gezählt wird die Spielzeit bei normalem Tempo. Der Kampf hält also bei jeder Tempostufe an derselben Stelle an, auch wenn „Kampf überspringen“ an ist. Nach „weiter“ wird er dann weiter übersprungen. Im Mehrspielermodus gibt es die Pause nicht.

**Pause vor dem Kampf:** Ist „vor Beginn“ an, wartet das Spiel nach der letzten Karte, sobald alle Effekte angewendet sind. Der Kampf beginnt erst, wenn du auf „weiter“ klickst oder die Taste **Pause** drückst. So lange kannst du dich in Ruhe umsehen. Ist die Feldanzeige installiert, stehen dabei „Deine Armee“ und „Gegner“ mit dem Stand nach der letzten Karte im Bild. Jahre ohne Kampf laufen ohne Pause durch. Der Schalter bleibt gespeichert und lässt sich mit den anderen Pausen und mit „Kampf überspringen“ kombinieren.

Tastatur geht weiterhin:

| Taste | Wirkung |
|---|---|
| **F6** | Effekttempo eine Stufe hoch |
| **F7** | Kampftempo eine Stufe hoch |
| **Pause** | Kampf anhalten oder weiterlaufen lassen |
| **F1** | Sonstiges Spiel eine Stufe hoch |
| **Shift + F6 / F7 / F1** | eine Stufe runter, beim Kampftempo (F7) unter 1x auch langsamer |
| **F8** | alle drei zurück auf die erste Stufe |
| **F9** | Konfigdatei neu einlesen, ohne Neustart |

Die Mod multipliziert das Tempo, das du im Spiel eingestellt hast. Steht das Spiel auf „Schnell“ und die Mod auf 5x, läuft es 5x so schnell wie „Schnell“. Pause bleibt Pause.

## Installation

1. **BepInEx 6 (IL2CPP) installieren**, das ist der Mod-Loader, den die 9-Kings-Community benutzt:
   - Seite: https://thunderstore.io/c/9-kings/p/BepInEx/BepInExPack_IL2CPP/ (Version 6.0.788 oder neuer)
   - „Manual Download“, ZIP entpacken (nicht direkt in den Spielordner).
   - Den **Inhalt** des Ordners `BepInExPack` in den Spielordner kopieren, also dorthin, wo `9Kings.exe` liegt:
     `C:\Program Files (x86)\GOG Galaxy\Games\9 Kings\`
     Danach liegen dort u.a. `winhttp.dll`, `doorstop_config.ini` und der Ordner `BepInEx`.
2. **Spiel einmal starten** und warten, bis das Hauptmenü da ist. Beim ersten Start öffnet sich ein Konsolenfenster und BepInEx braucht ein bis zwei Minuten, um seine Dateien zu erzeugen. Spiel wieder beenden.
3. **`NineKingsSpeedMod.dll`** nach `...\9 Kings\BepInEx\plugins\` kopieren.
4. Spiel starten. In der Konsole sollte stehen: `9 Kings Speed Mod 1.17.0 geladen.`

Alternativ geht Schritt 1 und 2 auch mit dem Mod-Manager r2modman / Thunderstore App. Dann die DLL in den `BepInEx\plugins`-Ordner des Profils legen.

## Stufen anpassen

Nach dem ersten Start mit der Mod gibt es die Datei
`...\9 Kings\BepInEx\config\nils.ninekings.speedmod.cfg`.
Mit einem Texteditor öffnen und z.B. ändern:

```
[2 - Kampf]
Stufen = 1, 4, 8, 20
```

Speichern, im Spiel **F9** drücken, fertig. Die Knopfreihen werden dabei mit den neuen Stufen neu gebaut. Die Reihe zum Verlangsamen übernimmt alle Stufen über 1 aus dem Abschnitt Kampf.

`OhneAblauf` in Abschnitt 1 und `Ueberspringen` in Abschnitt 2 enthalten den Stand der beiden Schalter. Mit `OhneAblaufTaste` und `UeberspringenTaste` lassen sich Tasten dafür festlegen (Standard: keine).

Zur Pause gehören in Abschnitt 2 `PauseTaste`, `PauseVonSelbst` (Stand des Schalters) und `PauseNachSekunden` (Standard 2), für die frühe Pause `FruehePause` und `FruehePauseNachSekunden` (Standard 1), für die Pause vor dem Kampf `PauseVorKampf`.

Unter `[4 - Darstellung]` lässt sich die Optik anpassen:
- `Groesse`: 1 = passend zu den Tempo-Knöpfen des Spiels, z.B. 1.3 für größer
- `VerschiebungX` / `VerschiebungY`: Position feinjustieren (in Spiel-Pixeln, Y positiv = nach oben)
- `KnoepfeAnzeigen = false` blendet die Knöpfe aus (Tasten gehen weiter)
- `VerlangsamenAnzeigen = false` blendet die Reihe „Kampf langsamer“ aus
- `FeldVerdecken = false` lässt das Spielfeld beim Überspringen sichtbar
- `ErklaerungenAnzeigen = false` schaltet die Erklärungen beim Darüberfahren aus
- `Beschriftung` in Abschnitt 1, 2 und 5 ändert die Titel der Reihen (die Standardtitel folgen der Spielsprache, ein eigener Text gilt immer)

Die Leiste wächst mit der Bildschirmauflösung mit, genau wie die Oberfläche des Spiels. Auf schmalen Bildschirmen (3:2, 4:3, 5:4) wird sie von selbst etwas kleiner, damit sie das Spielfeld frei lässt. Ist dir die Schrift zu klein, stell sie mit **A+** größer.

Auch die Tasten lassen sich dort ändern (Namen wie `F6`, `K`, `Alpha1`, `Keypad5`). Die Datei `nils.ninekings.speedmod.cfg.beispiel` zeigt den Inhalt vorab.

Hinweis: Damit 30x und 50x wirklich greifen, erlaubt die Mod Unity bei hohen Stufen bis zu 1 Sekunde Spielzeit pro Bild (normal 1/3 s). Sehr hohe Stufen können deshalb ruckeliger aussehen, und bei niedriger Bildrate erreichen sie ihr Tempo nicht ganz. Insgesamt ist das Tempo auf 100x begrenzt (Unity-Grenze), also Spieltempo × Stufe.

## Deinstallieren

`NineKingsSpeedMod.dll` aus `BepInEx\plugins` löschen. BepInEx ganz entfernen: `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` und den Ordner `BepInEx` im Spielordner löschen.

## Wie es funktioniert (technisch)

- Jedes Bild liest die Mod das vom Spiel gewünschte Tempo (`Core.Game.GetGameSpeed()`) und setzt `Time.timeScale` = Spieltempo × aktive Stufe.
- Das Kampftempo gilt, solange `Core.Wave.Data.CombatOn` gesetzt ist. Es endet schon, wenn alle Gegner besiegt sind (`Wave.m_EndBatleTime`), also vor dem Jubel der Einheiten.
- Die Effekte vor dem Kampf erkennt die Mod am Ablauf des Spiels (`WaveEffectProcessor.ProcessStartEffects()`, per Harmony mitgelesen). Fehlt dieser Ablauf in einer anderen Spielversion, beginnt das Effekttempo erst mit dem Aufmarsch, und das Log weist darauf hin.
- Effekte ohne Ablauf: Die Mod geht die Effekt-Coroutinen des Spiels (`ProcessStartEffects`, `ProcessEndEffects`, `ProcessCataclismEffects`) selbst durch und lässt deren `WaitForSeconds`-Pausen weg. Auf alles, worauf das Spiel wirklich wartet (Laden oder Truhe offen, Stufenaufstiege, neue Einheiten), wartet sie weiterhin.
- Kampf überspringen: Die normale Kampfberechnung des Spiels läuft so schnell, wie der Rechner sie schafft, ohne Bildratenbegrenzung und mit nur etwa zehn gezeichneten Bildern pro Sekunde. Ein Rechenschritt umfasst 0,05 s Spielzeit, bei sehr großen Heeren bis zu 0,25 s.
- Ist `Time.timeScale` 0 (Pause), greift die Mod nicht ein.
- Die Knöpfe sind normale uGUI-Objekte (TextMeshPro-Text + Button), als Kind an `Core.GameplayUI_ChangeSpeedView` gehängt und unter dessen Knöpfen (`m_AutoShootControl` bis `m_SuperFastControl`) positioniert. Schrift und Schrift-Material werden von einem vorhandenen Text im HUD übernommen (bevorzugt die umrandete Variante).
- Keine Änderung an Spieldateien.

## Selbst bauen

Quellcode in `src/`. Voraussetzung: .NET SDK 6 oder neuer, BepInEx installiert und das Spiel einmal damit gestartet.

```
cd src
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

Die DLL liegt dann in `src\bin\Release\net6.0\`.
