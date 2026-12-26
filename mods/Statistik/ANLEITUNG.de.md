# 9 Kings Statistik

Fügt dem **Hauptmenü** einen Knopf **Statistik** hinzu (über „Beenden“), und während eines Durchgangs auch dem **Pause-Menü** (Esc) und der **Auswahl am Ende des Durchgangs**. Er öffnet eine Seite mit einer Karte für jeden der neun Könige:

- **Stufe** des Königs. Der große Balken zeigt die Stufe im Vergleich zum König mit der höchsten Stufe. Darunter ein schmaler goldener Balken mit „noch … XP bis Stufe …“ für den Fortschritt zur nächsten Stufe
- **Höchster Sieg**: der höchste Schwierigkeitsgrad, auf dem du mit dem König gewonnen hast, mit seiner Nummer in Klammern und den meisten Jahren, die du auf genau diesem Grad geschafft hast \*, z.B. „Graf (6) (42 Jahre\*)“. Jahre aus Runs auf anderen Schwierigkeitsgraden zählen dort nicht mit. Darunter ein nummeriertes Viereck für jeden der 25 Schwierigkeitsgrade (gefüllt bis zu deinem höchsten Sieg). Die Vierecke sind in drei Gruppen: Bauer bis König, König II bis IX, König IX II bis IX IX
- **Durchgänge**: wie oft du den König gespielt hast
- **Meiste Jahre** \*: die meisten Jahre, die du mit dem König in einem beendeten Durchgang geschafft hast, dahinter in Klammern der Schwierigkeitsgrad dieses Durchgangs, "(?)" = Grad nicht bekannt
- **Eigene Fähigkeiten**: freigeschaltete königsspezifische Fähigkeiten von allen
- **Spielzeit** mit dem König

**Sieg-Farben:** Der Knopf oben links neben „Zurück“ (oder Taste **F**) wechselt die Farben der Vierecke beim höchsten Sieg:
- **Gruppen** (Standard): Bauer bis König rot, König II bis IX gelb, König IX II bis IX IX grün, jeweils zum Ende der Gruppe immer knalliger
- **Einfarbig**: alle gold
- **Verlauf**: violett, je höher die Stufe, desto heller und knalliger

Die Wahl wird gespeichert.

**Markierungen:** Oben rechts gibt es zwei Schalter, die unabhängig voneinander an und aus gehen (auch beide gleichzeitig). Beide werden gespeichert.
- **Totenkopf** („3 mit niedrigstem Sieg“, Taste **T**): die drei schwächsten Könige. Reihenfolge: zuerst der niedrigste höchste Sieg (kein Sieg zählt als am niedrigsten). Bei gleichem Sieg zählen die Jahre, die der König auf genau diesem Schwierigkeitsgrad höchstens geschafft hat (weniger Jahre = schwächer). Hat ein König dort noch keinen Jahreswert, gilt er als schwächer als die Könige mit Jahreswert. Unter den Königen ohne Jahreswert entscheidet die Spielzeit (weniger = schwächer). Hinter dem Totenkopf steht in Klammern die Nummer des höchsten Siegs (0 = noch keiner).
- **Sanduhr** („3 mit wenigster Spielzeit“, Taste **Z**): die drei Könige mit der wenigsten Spielzeit.
- Fährst du mit der Maus über Totenkopf, Sanduhr oder einen der Schalter, erklärt ein Hinweisfenster die Zuteilung und die Farben.
- Die Größe zeigt den Platz: beim schlechtesten König ist das Symbol am größten, beim drittschlechtesten am kleinsten. Die Farbe ebenso: Platz 1 rot, Platz 2 gelb, Platz 3 grün.

Oben steht eine Gesamtzeile: Durchgänge gesamt, meiste Jahre in einem Durchgang, Spielzeit gesamt, Könige mit Sieg, freigeschaltete **universelle Fähigkeiten** und freigeschaltete **Regenbogenfähigkeiten**. Die Balken bei Durchgängen und Spielzeit zeigen, wie der König im Vergleich zum meistgespielten König liegt.

\* Das Spiel speichert den Bestwert Jahre nur für alle Könige zusammen (oben in der Gesamtzeile). Je König zählt ihn die Mod deshalb selbst mit, erst nach ihrer ersten Installation, am Anfang steht dort „–“. Es zählen nur **beendete Durchgänge**: verloren, aufgegeben oder nach dem Sieg nicht fortgesetzt. Pausierte und geparkte Durchgänge kommen erst dazu, wenn sie zu Ende sind, ein Schnellneustart zählt nicht. Bis Version 1.25.0 zählten auch laufende Durchgänge. Version 1.26.0 entfernt solche Werte einmalig, der vorherige Stand liegt daneben als `nils.ninekings.statistik.vor-1.26.txt`. Gespeichert in `BepInEx\config\nils.ninekings.statistik.txt`. Alle anderen Werte kommen direkt aus deinem Spielstand.

**Rangliste:** Über die Umschalter unter dem Titel (oder die Taste **Tab**) wechselst du zur zweiten Seite. Sie sortiert die Könige nach 1. höchstem gewonnenem Schwierigkeitsgrad, 2. höchstem erreichtem Jahr, 3. Spielzeit und 4. Stufe. Ein König ohne gezähltes Jahr („–“) steht bei gleichem Schwierigkeitsgrad hinter Königen mit Jahreswert. Bei völligem Gleichstand teilen sich Könige den Platz. Zu jedem König zeigt sie außerdem:
- **Höchstes Jahr** \* auf dem höchsten gewonnenen Schwierigkeitsgrad, der in Klammern steht. Fehlt dort ein Wert, gilt der nächstniedrigere Grad. Sortiert wird erst nach diesem Grad, dann nach der Jahreszahl: 10 Jahre auf König II stehen vor 51 Jahren auf König. Die Übersicht zeigt dagegen immer die meisten Jahre, egal auf welchem Grad
- **Fähigkeiten**: freigeschaltete eigene Fähigkeiten von allen
- **Gegner, Schaden, Gold** \*: Summen über alle Durchgänge
- **Meistgespielte Karte** \* mit ihrem Namen in der Spielsprache: jede aus der Hand auf ein Feld gelegte Karte zählt, in die Grube geworfene nicht. Beim Drüberfahren erscheinen die fünf häufigsten

Gegner, Schaden, Gold und Karten speichert das Spiel nicht je König. Die Mod zählt sie ab Version 1.19.0 selbst, gespeichert in `BepInEx\config\nils.ninekings.statistik.koenige.txt`. Ein beim Update laufender Durchgang zählt mit seinen bisherigen Gegnern und seinem Gold mit. Wer einen älteren Spielstand lädt, bekommt wiederholte Kämpfe erneut angerechnet.

**Joker:** Die dritte Seite zeigt oben die Karte des Jokers wie auf der Übersicht, daneben Gegner, Schaden, Gold und meistgespielte Karte. Darunter steht die Rangliste noch einmal mit dem Joker als zehntem Teilnehmer.
- Der Joker hat im Spiel keine Stufe und zählt in der Rangliste als Stufe 0. Das spielt nur eine Rolle, wenn Schwierigkeitsgrad, Jahr und Spielzeit gleich sind
- Er schaltet keine Fähigkeiten frei, sondern kann die aller Könige sofort nutzen. Die Seite zeigt "alle" und dahinter die Anzahl
- Durchgänge, Spielzeit und höchster Sieg kommen aus dem Spielstand. Jahre, Gegner, Schaden, Gold und Karten zählt die Mod beim Joker ab Version 1.20.0

## Bedienung

| Was | Wie |
|---|---|
| Statistik öffnen | Knopf **Statistik** im Hauptmenü, im Pause-Menü (Esc) oder in der Auswahl am Ende eines Durchgangs, oder **F4** (auch bei offenem Pause-Menü) |
| Schließen | **Zurück** oben links, **F4**, **Esc**, oder irgendwo neben die Seite klicken. Im Pause-Menü schließt Esc nur die Statistik, das Pause-Menü bleibt offen. Am Ende eines Durchgangs landest du nach dem Schließen wieder in der Auswahl mit Neustart, Fähigkeiten und Königsauswahl |

Verträgt sich mit Speed-Mod (F6–F9), Feldanzeige (F10, F11) und Ablage (F5).

## Installation

1. **`NineKingsStatistik.dll`** nach `C:\Program Files\GOG Galaxy\Games\9 Kings\BepInEx\plugins\` kopieren.
2. Spiel starten. In `BepInEx\LogOutput.log` sollte stehen: `9 Kings Statistik 1.12.1 geladen.` und kurz danach `Knopf 'Statistik' im Hauptmenü eingefügt`.

## Einstellungen

Nach dem ersten Start gibt es `BepInEx\config\nils.ninekings.statistik.cfg` (Vorschau: `nils.ninekings.statistik.cfg.beispiel`):

- `Taste`: Taste zum Öffnen (Standard `F4`)
- `KnopfImHauptmenue = false`, wenn du keinen zusätzlichen Knopf willst (dann nur per Taste)
- `KnopfImPausemenue = false`, wenn der Knopf nicht im Pause-Menü erscheinen soll
- `KnopfAmRundenende = false`, wenn der Knopf nicht in der Auswahl am Ende eines Durchgangs erscheinen soll
- `KnopfText`: Beschriftung des Knopfes. `Statistik` und `Statistics` folgen automatisch der Spielsprache, ein eigener Text gilt immer
- `AuchImDurchgang = true`: Taste funktioniert auch während eines Durchgangs
- `Groesse`: Größenfaktor der Seite
- `JahrVersatz`: nur ändern, falls die Jahre je König immer um eins danebenliegen
- `HerausforderungenMitzaehlen`: ob Challenge-Durchgänge beim Bestwert je König mitzählen
- `SiegFarbe`: Gruppen, Einfarbig oder Verlauf; `FarbenTaste`: Taste zum Wechseln (Standard `F`)
- `TotenkopfTaste`: Taste für den Totenkopf-Schalter auf der offenen Seite (Standard `T`)
- `SeitenTaste`: Taste zum Wechseln zwischen Übersicht, Rangliste und Joker (Standard `Tab`)
- `TotenkopfMarkierung`, `SanduhrMarkierung`: die beiden Schalter an oder aus (geht auch auf der Seite)
- `SanduhrTaste`: Taste für den Sanduhr-Schalter (Standard `Z`)
- `SpielSchrift = false`: Unitys Standardschrift statt der Spielschrift (TauSans)

## Wenn etwas nicht klappt

Spiel beenden und mir `BepInEx\LogOutput.log` schicken. Beim Öffnen der Statistik schreibt die Mod alle Werte je König ins Log.

## Deinstallieren

`NineKingsStatistik.dll` aus `BepInEx\plugins` löschen. `nils.ninekings.statistik.cfg` in `BepInEx\config` kannst du löschen.

## Wie es funktioniert (technisch)

- Pause-Menü: Kopie eines Knopfes aus `GameplayUI.PauseMenu.m_MainPanel`, vor dem Menü/Beenden-Knopf eingereiht. Esc bei offener Seite wird per Harmony-Prefix auf `GameplayUI_PauseMenu.SwitchVisibility`/`Hide` abgefangen.
- Knopf: Kopie von `MainMenuUI_Main._mainMenuPanel.optionsBtn`, vor `quitBtn` eingefügt, mit eigenem Klick-Ereignis.
- Je König (`KingManager.kingSettings[CardOwnership]`): `GetLevel()` und `TotalXP` (Balken über `ExperienceSO.GetXpForLevel`), `TimesPlayed`, `SecondsInGame`, `WonInDifficulty()` über alle `DifficultySO.Instance.Levels` (`IsAvailableInCurrentBuild`).
- Fähigkeiten: `KingManager.GetKingPerks(KingSo)` und `KingSettings.GetUnlockedPerks()`, getrennt nach `Perk.IsUniversal`.
- Jahre je König: Jahreszähler `Core.Wave.Data.Wave` / `MaxReachedWave`, König aus `GameplayManager.gameplay.PlayerKing`. `GameplayStatistics.Wave` bleibt im Run bei 0, `GameplayStatistics.Default` ist leer.
- Meiste Jahre: `HighScores.YearsSurvived` aus dem Spielstand `9KingsSettings.json` (GameStatistics.Default ist im Hauptmenü leer).

- Aussehen wie bei der Ablage-Mod: Spielschrift (aus dem Hauptmenü-Knopf), abgerundete Kästen über `GUI.DrawTexture` mit Eckenradius, Schatten aus mehreren Schichten. `GUI.DrawTextureWithTexCoords` wird nicht benutzt (Absturzgefahr).


## Schriftgröße (neu in 1.13.0)

Alle Mods wählen ihre Schriftgröße nach derselben Regel: Grundgröße bei 1080p mal Bildschirmhöhe/1080 (1440p = 133 %, 2160p = 200 %). Unter 1080p schrumpft die Schrift nur mit der Wurzel mit (720p = 82 %), und kein Text wird kleiner als 14 px bei 1080p.

Rechts unten auf der Statistik-Seite steht **Schrift [A–] 100 % [A+]**. Die Schalter machen alle Texte der Seite in 10-%-Schritten kleiner oder größer (60 % bis 250 %). Text wird jetzt in echter Bildschirmauflösung gezeichnet und ist dadurch auch auf hochauflösenden Bildschirmen scharf. Passt ein Text bei großer Schrift nicht mehr in sein Feld, wird er passend verkleinert, aber nie kleiner als ohne Schriftstufe.

Die Stufe wird gespeichert: Eintrag `Schriftgroesse` im Abschnitt `[2 - Anzeige]` der .cfg (1 = Standard, 1.2 = 20 % größer).

Bauen ohne .NET SDK: Roslyn-Compiler aus dem NuGet-Paket microsoft.net.compilers.toolset (tasks\net472\csc.exe) mit /nostdlib gegen die DLLs in `9 Kings\dotnet` sowie die Referenzen aus der .csproj (BepInEx\core, BepInEx\interop).

## Seite passt sich dem Fenster an (neu in 1.15.0)

Die Statistik-Seite füllt das Spielfenster so weit wie möglich, alle 9 Könige bleiben ohne Scrollen sichtbar. Bei höheren Fenstern (z. B. 16:10) werden die Karten höher. Die Grundschriften sind größer als in 1.13.0 (etwa 15 bis 20 %), die Werte-Zeilen wachsen mit der Kartenhöhe. A– / A+ ändern nur die Schrift; Text, der dann nicht mehr passt, wird in seinem Feld verkleinert. (1.14.0 hatte die ganze Seite auf 160 % gezoomt; das war zu groß und ist wieder raus.)
