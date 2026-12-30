# 9 Kings Mods und Mod-Launcher

🇬🇧 [English version](README.md)

Zehn Mods für das Strategiespiel **9 Kings** (Sad Socket) und ein Launcher, der das Spiel startet und die Mods per Haken ein- und ausschaltet. Alles gibt es auf Deutsch und auf Englisch.

> [!IMPORTANT]
> **Für den Einzelspielermodus gemacht.** Bitte schalte die Mods aus, bevor du im Mehrspielermodus spielst. Vor allem die Speed-Mod hat dort nichts zu suchen.

> Erstellt mit Hilfe von KI (Claude).

<img width="1161" alt="Launcher: Liste aller Mods mit ihren Versionen" src="docs/images/launcher-mods-de.png" />
<img width="1161" alt="Launcher: Spielstände nach Runs getrennt, darunter die Sicherungen" src="docs/images/launcher-saves-de.png" />

## Die Mods

> [!WARNING]
> **Die Kampfvorhersage ist noch in Arbeit (Work in Progress).** Die Feldanzeige schätzt mit der Angabe „Gesamtstärke zum Gegner“, wie ein Kampf ausgeht. Eine völlig zuverlässige Vorhersage ist damit nicht möglich: Die Schätzung kann falsch liegen, auch deutlich. Sie wird noch weiter verbessert.

| Mod | Datei | Version | Was sie macht |
|---|---|---|---|
| Feldanzeige | `NineKingsFeldAnzeige.dll` | 3.91.0 | Zeigt auf jedem belegten Feld Name, Art und Ausbaustufe als Sterne (z. B. ★★★☆☆ 3/5), bei Truppen die Einheitenzahl. Lesbare Schadenszahlen, Prozentanzeige im Vergleich zum besten Feld (F2), beim Mausover die aktuelle und bisherige Wirkung der Unterstützungsgebäude, farbige Feldmarkierungen beim Ziehen einer Karte, türkise Hervorhebung für alles, was ein ausstehender Segen betrifft. Vor und im Kampf Tafeln mit Truppen, Leben und Schaden beider Armeen samt Kampfvorhersage (in Arbeit, nicht zuverlässig). |
| Statistik | `NineKingsStatistik.dll` | 1.27.1 | Knopf „Statistik“ im Hauptmenü, im Pause-Menü und in der Auswahl am Ende eines Durchgangs (oder F4): Stufe, höchster Sieg, Durchgänge, meiste Jahre, freigeschaltete Fähigkeiten und Spielzeit für jeden der neun Könige. Weitere Seiten zeigen eine Rangliste der Könige mit Gegnern, Schaden, Gold und meistgespielter Karte sowie den Joker. |
| Fähigkeiten-Ablage | `NineKingsAblage.dll` | 1.14.0 | Zwei Ablagefelder „Not“ und „Maybe“ in der Fähigkeitenauswahl vor dem Durchgang, damit die lange Reihe übersichtlich bleibt. Eine Einstellung lässt sich als Standard speichern und bei jedem König laden. |
| Low-PC-Modus | `NineKingsNotebook.dll` | 1.7.1 | Weniger Grafiklast für schwache Rechner und Notebooks: Auflösungsskala, Partikel, Bildraten-Grenze und mehr im Menü „Leistung“. F3 schaltet live um. |
| Speed-Mod | `NineKingsSpeedMod.dll` | 1.20.2 | Drei eigene Tempo-Reihen, je 1x bis 50x: Effekttempo (Effekte vor dem Kampf, bis die Truppen aufgestellt sind), Kampftempo (der Kampf selbst) und Sonstiges Spiel (alles außerhalb von Effekten und Kampf). Eine vierte Reihe verlangsamt den Kampf in denselben Stufen. Dazu der Schalter Kampf überspringen (normal berechnet, aber so schnell wie möglich vorbei). Kämpfe lassen sich per Knopf oder automatisch vor Beginn oder nach 1 oder 2 s pausieren. |
| RuckelFix | `NineKingsRuckelFix.dll` | 1.0.0 | Behebt Ruckler in großen Lategame-Kämpfen, in denen das Spiel tausendfach einen Erfolg freizuschalten versucht und teure Log-Zeilen schreibt. |
| Parallele Runs | `NineKingsRuns.dll` | 1.1.1 | Bis zu fünf Runs gleichzeitig: Knopf „Alle Runs“ im Einzelspielermenü. Ein neuer Run parkt den laufenden, statt ihn zu überschreiben. Speichert außerdem bis zu fünf Quests und schützt den Run vor Mehrspieler-Matches. |
| Spielstand-Schutz | `NineKingsSchutz.dll` | 1.2.0 | Verhindert, dass ein Spielstand, in dem die Truppenwerte auf 0 gefallen sind, den letzten Spielstand ohne Fehler überschreibt, auch bei Quests aus Parallele Runs. Bleiben die Werte auf 0, zeigt ein Hinweis im Spiel die betroffenen Felder. |
| Spielstand-Sicherung | `NineKingsSicherung.dll` | 1.4.2 | Sichert den Spielstand automatisch bei jedem Spielstart und jeder Speicherung, die fünf neuesten Jahre je laufendem Run. Stände mit Nullwerten werden als defekt markiert und verdrängen keine gesunde Sicherung. Der Launcher kann die Sicherungen wiederherstellen. |
| Kartenverlauf | `NineKingsKartenverlauf.dll` | 1.0.0 | Schreibt zu jeder gespielten Karte und jedem Erlass Jahr, Zielfeld und die Werte aller betroffenen Felder davor und danach mit, je Durchgang in einer Tabelle für Excel. |

Dazu kommt `NineKingsSpielstandOrdner.dll` (1.0.0), eine kleine Hilfs-Mod des Launchers für getrennte Spielstände je Spielversion. Sie taucht nicht in der Mod-Liste auf.

Ausführliche Anleitungen (`ANLEITUNG.de.md`) und Beispiel-Einstellungen liegen in den Ordnern unter [`mods/`](mods).

## 9 Kings Mod-Launcher

Ein Windows-Programm, das 9 Kings startet und die Mods verwaltet:

- findet die GOG-Version, die Steam-Version und die Steam-Demo selbst,
- schaltet Mods per Haken ein und aus und erklärt jede Mod,
- installiert BepInEx und alle Mods in eine Spielversion, in der sie fehlen,
- zeigt deine Spielstände nach Runs getrennt (aktiv, geparkt, Quests, frühere), stellt Sicherungen der Spielstand-Sicherung wieder her und löscht Runs, die du nicht mehr brauchst,
- verwaltet getrennte oder gemeinsame Spielstände je Spielversion, auch mit geparkten Runs und Quests,
- zeigt beim Installieren und Neuinstallieren der Mods sowie beim allerersten Start mit BepInEx ein Fortschrittsfenster.

Details: [`launcher/DE/ANLEITUNG.md`](launcher/DE/ANLEITUNG.md) (englisch: [`launcher/EN/README.md`](launcher/EN/README.md)).

## Installation

### Mit dem Launcher

Die fertigen Pakete stehen unter [**Releases**](../../releases/latest): `9-Kings-Mod-Launcher_1.30.0_DE.zip` (deutsch) bzw. `9-Kings-Mod-Launcher_1.30.0_EN.zip` (englisch). Ordner entpacken und `9-Kings-Mod-Launcher.exe` starten. Fehlen BepInEx und die Mods in der gewählten Spielversion, bietet der Launcher die Installation an.

**Sprache im Spiel:** Die Texte der Mods folgen der Sprache, die im Menü des Spiels eingestellt ist, auch beim Umstellen im laufenden Spiel. Auf Deutsch sind sie deutsch, in jeder anderen Sprache englisch. Ob die deutsche oder die englische Fassung installiert ist, spielt dafür keine Rolle. Die Fassung bestimmt nur die Sprache des Launchers, der Konfigurationsdateien und des Logs.

### Fehlalarm von Windows Defender

Beim Herunterladen, Starten oder Installieren von Launcher und Mods kann Windows warnen oder eine Datei in Quarantäne verschieben. Wir halten das für einen Fehlalarm. Es gibt drei verschiedene Meldungen:

- **„Der Computer wurde durch Windows geschützt“ (SmartScreen):** Der Launcher hat kein kostenpflichtiges Signaturzertifikat, Windows kennt den Herausgeber deshalb nicht. Bei unsignierten Programmen [fängt jede neue Version wieder ohne Reputation an](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation), auch wenn die vorige unauffällig war. Die Meldung besagt, dass die Datei unbekannt ist, nicht dass ein Virus gefunden wurde. Mit **Weitere Informationen** → **Trotzdem ausführen** startet der Launcher.
- **Cloud-Sicherheitsprüfung:** Windows Defender kann melden, dass er erst eine Cloud-Sicherheitsüberprüfung durchführen muss, manchmal so formuliert, als verlange das deine Organisation. [Das macht er bei unbekannten Programmen aus dem Internet](https://support.microsoft.com/de-de/security/what-is-a-cloud-security-scan): Die Datei wird angehalten, während Microsofts Clouddienst sie prüft. Ein Virenfund ist das nicht. Normalerweise dauert die Prüfung nicht lange. Warte sie ab und starte den Launcher danach noch einmal, falls er sich nicht von selbst öffnet.
- **„Bedrohung gefunden“ (Virenscanner):** Die Mods brauchen den Mod-Lader BepInEx. Der Launcher kopiert dessen Dateien in den Spielordner, darunter eine `version.dll`, die das Spiel beim Start lädt. So bringt BepInEx seinen Code und die Mods in das laufende Spiel. Dieselbe Technik nutzt auch manche Schadsoftware, deshalb können Virenscanner allein wegen dieses Verhaltens anschlagen.

Wenn eine Datei blockiert wurde:

1. Nur Downloads aus den [Releases](../../releases) dieses Repositorys verwenden. GitHub zeigt dort neben jeder Datei eine SHA-256-Prüfsumme. Mit der eigenen ZIP vergleichen lässt sie sich in PowerShell: `Get-FileHash <Datei>.zip`
2. **Windows-Sicherheit** → **Schutzverlauf** öffnen und nachsehen, welche Datei betroffen ist. Gehört sie zum Launcher oder zu den Mods und vertraust du ihr, kannst du sie [wiederherstellen und **Auf dem Gerät zulassen** wählen](https://support.microsoft.com/de-de/windows/protection-history-f1e5fd95-09b4-46d1-b8c7-1059a1e09708).
3. Danach die ZIP noch einmal entpacken und im Launcher **Mods neu installieren …** wählen, damit weder beim Launcher noch im Spielordner eine Datei fehlt.

Bitte Windows Defender nicht abschalten. Im Zweifel die Datei blockiert lassen und mit dem Namen der Meldung und der Datei ein [Issue](../../issues) anlegen. Der Quellcode von Launcher und Mods liegt in diesem Repository, du kannst ihn prüfen oder [selbst bauen](#selbst-bauen).

### Von Hand

1. **BepInEx 6** für Unity IL2CPP (Windows x64) herunterladen. Das Mod-Paket des Launchers nutzt Build `6.0.0-be.788`: <https://builds.bepinex.dev/projects/bepinex_be>
2. Den Inhalt in den Spielordner von 9 Kings entpacken (dorthin, wo `9Kings.exe` liegt) und das Spiel einmal starten. BepInEx legt dabei seine Ordner an. Der erste Start dauert einige Minuten.
3. Die gewünschten Mod-DLLs nach `<Spielordner>\BepInEx\plugins\` kopieren.
4. Die Einstellungen jeder Mod stehen nach dem ersten Start in `<Spielordner>\BepInEx\config\nils.ninekings.*.cfg`.

BepInEx selbst ist nicht in diesem Repository enthalten. Es steht unter der LGPL-2.1 und wird vom BepInEx-Team bereitgestellt: <https://github.com/BepInEx/BepInEx>

## Selbst bauen

### Mods

Voraussetzungen: .NET SDK 6 oder neuer und eine Spielinstallation, in der BepInEx 6 einmal gelaufen ist (damit `BepInEx\interop\` existiert). Die Mods werden gegen die Dateien dieser Installation gebaut, die Spieldateien selbst liegen nicht im Repository.

```
cd mods\FeldAnzeige\DE
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

`GameDir` ist der Spielordner. Für die englische Fassung im Ordner `EN` bauen.

### Launcher

Der Launcher braucht nur den C#-Compiler, der bei Windows mit .NET Framework 4.x dabei ist:

```
launcher\DE\build.cmd
```

Das Programmsymbol (`src\spiel.ico`) ist das Symbol des Spiels und deshalb nicht im Repository. Ohne die Datei baut `build.cmd` den Launcher ohne eigenes Symbol. Die Pixelschrift des Spiels (TauSans) wird ebenfalls nicht mitgeliefert, der Launcher liest sie beim ersten Start aus den Spieldateien.

## Aufbau

```
launcher/
  DE/  EN/            Quellcode des Launchers (C#, WinForms) und build.cmd
mods/
  <Mod>/
    DE/  EN/          Quellcode der deutschen und englischen Fassung mit .csproj
    EN/translation/   Übersetzungstabellen (strings.tsv, en.tsv, manuell.tsv)
    ANLEITUNG.de.md   ausführliche Anleitung (README.md: englisch)
    *.cfg.example-de  Beispiel-Einstellungen
  SpielstandOrdner/   Hilfs-Mod des Launchers
docs/images/          Bilder für die READMEs
tools/translation/    PowerShell-Skripte für die englische Fassung
```

## Englische Fassung

Texte, die im Spiel zu sehen sind, stehen in beiden Fassungen in beiden Sprachen direkt im Code: `Spielsprache.Deutsch ? "…" : "…"`. Neue Texte bitte genauso anlegen und in `DE` und `EN` gleich eintragen.

Für Konfigurationsdatei und Log ist die deutsche Fassung das Original. Die englischen Texte dafür entstehen so:

1. `tools\translation\extrahieren.ps1 -Von mods\<Mod>\DE -Aus strings.tsv` sammelt alle Texte.
2. In `en.tsv` steht zu jeder Nummer die Übersetzung, in `manuell.tsv` stehen Stellen, die von Hand angepasst werden (z. B. Zahlenformat).
3. `tools\translation\anwenden.ps1 -Liste strings.tsv -Uebers en.tsv -Von mods\<Mod>\DE -Nach mods\<Mod>\EN` schreibt die übersetzten Quellen.

## Hinweise

- **Sad Socket, der Entwickler von 9 Kings, weiß von diesem Mod-Projekt und ist damit einverstanden.** Es bleibt trotzdem ein inoffizielles Fan-Projekt: Sad Socket hat die Mods weder gemacht noch betreut oder unterstützt sie. Probleme mit den Mods bitte hier melden, nicht bei den Entwicklern. Spieldateien sind nicht enthalten.
- Die Mods ändern keine Spieldateien. Zum Entfernen die DLLs aus `BepInEx\plugins` löschen oder im Launcher den Haken entfernen.
- Erstellt mit Hilfe von KI (Claude).

## Lizenz

Siehe [LICENSE](LICENSE).
