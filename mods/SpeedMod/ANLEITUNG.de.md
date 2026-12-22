# 9 Kings Speed Mod

Zwei unabhängige Tempo-Reihen, direkt im Spiel unter den Tempo-Knöpfen oben rechts:

```
FELDER  1x 2x 3x 5x 10x 15x 20x 30x 50x
 KAMPF  1x 2x 3x 5x 10x 15x 20x 30x 50x
```

Ein Klick auf eine Zahl stellt die Stufe ein. Die aktive Stufe leuchtet weiß, die anderen sind gedimmt, genau wie die Tempo-Pfeile des Spiels. Die Beschriftung der Reihe, die gerade wirkt, leuchtet ebenfalls (FELDER, während vor dem Kampfstart Effekte auf die Felder angewendet werden, KAMPF im Kampf). In der übrigen Zeit läuft das Spiel in seinem normalen Tempo, und keine der beiden leuchtet. Die Schrift ist die Pixelschrift des Spiels (passend zur eingestellten Sprache), die Knöpfe blenden sich mit der Tempo-Anzeige des Spiels ein und aus.

Tastatur geht weiterhin:

| Taste | Wirkung |
|---|---|
| **F6** | Felder-Tempo (Effekte vor dem Kampfstart) eine Stufe hoch |
| **F7** | Kampftempo eine Stufe hoch |
| **Shift + F6 / F7** | eine Stufe runter |
| **F8** | beide zurück auf die erste Stufe |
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
4. Spiel starten. In der Konsole sollte stehen: `9 Kings Speed Mod 1.0.1 geladen.`

Alternativ geht Schritt 1 und 2 auch mit dem Mod-Manager r2modman / Thunderstore App. Dann die DLL in den `BepInEx\plugins`-Ordner des Profils legen.

## Stufen anpassen

Nach dem ersten Start mit der Mod gibt es die Datei
`...\9 Kings\BepInEx\config\nils.ninekings.speedmod.cfg`.
Mit einem Texteditor öffnen und z.B. ändern:

```
[2 - Kampf]
Stufen = 1, 4, 8, 20
```

Speichern, im Spiel **F9** drücken, fertig. Die Knopfreihen werden dabei mit den neuen Stufen neu gebaut.

Unter `[4 - Darstellung]` lässt sich die Optik anpassen:
- `Groesse`: 1 = passend zu den Tempo-Knöpfen des Spiels, z.B. 1.3 für größer
- `VerschiebungX` / `VerschiebungY`: Position feinjustieren (in Spiel-Pixeln, Y positiv = nach oben)
- `KnoepfeAnzeigen = false` blendet die Knöpfe aus (Tasten gehen weiter)
- `Beschriftung` in Abschnitt 1 und 2 ändert die Texte FELDER und KAMPF (die Standardtexte folgen der Spielsprache, ein eigener Text gilt immer)

Auch die Tasten lassen sich dort ändern (Namen wie `F6`, `K`, `Alpha1`, `Keypad5`). Die Datei `nils.ninekings.speedmod.cfg.beispiel` zeigt den Inhalt vorab.

Hinweis: Damit 30x und 50x wirklich greifen, erlaubt die Mod Unity bei hohen Stufen bis zu 1 Sekunde Spielzeit pro Bild (normal 1/3 s). Sehr hohe Stufen können deshalb ruckeliger aussehen, und bei niedriger Bildrate erreichen sie ihr Tempo nicht ganz. Insgesamt ist das Tempo auf 100x begrenzt (Unity-Grenze), also Spieltempo × Stufe.

## Deinstallieren

`NineKingsSpeedMod.dll` aus `BepInEx\plugins` löschen. BepInEx ganz entfernen: `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` und den Ordner `BepInEx` im Spielordner löschen.

## Wie es funktioniert (technisch)

- Jedes Bild liest die Mod das vom Spiel gewünschte Tempo (`Core.Game.GetGameSpeed()`) und setzt `Time.timeScale` = Spieltempo × aktive Stufe.
- Kampf wird über `Core.Wave.Data.CombatOn` erkannt. Ist das wahr, gilt die Kampfstufe.
- Die Effekte vor dem Kampf erkennt die Mod am Ablauf des Spiels (`WaveEffectProcessor.ProcessStartEffects()`, per Harmony mitgelesen). Die Felder-Stufe gilt nur, solange dort wirklich ein Effekt läuft. Fehlt dieser Ablauf in einer anderen Spielversion, gilt sie in der ganzen Zeit außerhalb des Kampfes, und das Log weist darauf hin.
- Ist `Time.timeScale` 0 (Pause), greift die Mod nicht ein. Stehen beide Schalter auf 1x, fragt die Mod nichts beim Spiel ab. Der Kampfzustand wird höchstens alle 0,2 Sekunden abgefragt.
- Die Knöpfe sind normale uGUI-Objekte (TextMeshPro-Text + Button), als Kind an `Core.GameplayUI_ChangeSpeedView` gehängt und unter dessen Knöpfen (`m_AutoShootControl` bis `m_SuperFastControl`) positioniert. Schrift und Schrift-Material werden von einem vorhandenen Text im HUD übernommen (bevorzugt die umrandete Variante).
- Keine Änderung an Spieldateien.

## Selbst bauen

Quellcode in `src/`. Voraussetzung: .NET SDK 6 oder neuer, BepInEx installiert und das Spiel einmal damit gestartet.

```
cd src
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

Die DLL liegt dann in `src\bin\Release\net6.0\`.
