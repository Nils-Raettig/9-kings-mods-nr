# 9 Kings Feldanzeige

Zeigt an **jedem belegten Feld** direkt im Spiel die aktuelle Ausbaustufe und die Höchststufe. Das gilt auch für die Burg.

So sieht eine Anzeige aus (am unteren Rand des Feldes, auf dunklem Hintergrund):

```
★ ★ ★ ☆ ☆  3/5
```

- **Sterne**: Ein Stern pro Stufe bis zur Höchststufe. Gefüllte Sterne = erreicht, Umrisse = noch offen. Das Sternenfeld selbst ist knallig gefärbt und hebt sich so vom dunklen Feld mit Name und Art ab: **rot** = weniger als die Hälfte der Höchststufe, **gelb** = ab der Hälfte, **grün** = Höchststufe erreicht. Karten ohne Stufengrenze sind gelb.
- **Aussehen**: Die Beschriftungen und die Schaltfläche nutzen die Schrift des Spiels und dunkle Petrol-Felder mit hellem Rand wie die Spieloberfläche. Eine andere Schrift lässt sich mit `Schriftart` wählen (die verfügbaren Namen stehen nach dem Start im Log).
- **Name und Art**: Über den Sternen steht in einer eigenen Zeile der Name der Karte und ihre Art, z.B. `Bauernhof · Gebäude`, in der Sprache des Spiels. Abschalten mit `NameAnzeigen = false` bzw. `ArtAnzeigen = false`.
- **Einheiten**: Auf Truppenfeldern steht dahinter die Zahl der Einheiten, z.B. `★★★☆☆ 3/5  ×12`. Gebäude und Burg haben keine Einheitenzahl, dort steht nur die Stufe.
- **Isometrische Ansicht**: Mit dem Knopf **„Iso-Ansicht“** folgen die Felder der Perspektive des Spiels: Name und Art verlaufen an der linken Kante des Feldes, die Sterne an der rechten. Größe, Position und alle anderen Einstellungen wirken in beiden Ansichten. Die mit den Pfeilen eingestellte Lage merkt sich jede Ansicht für sich.
- **Balken statt Sterne**: Bei Karten mit sehr hoher Höchststufe (über 10) gibt es einen anteilig gefüllten Balken. Bei Karten ohne Stufengrenze steht ein einzelner Stern mit z.B. `St. 12`.
- **Karten im Vordergrund**: Hebt das Spiel eine Handkarte groß hervor oder ziehst du sie, verschwinden die Infofelder, die sie oder ihr Werte-Fenster überdecken würden. Farbige Feldmarkierungen enden an den Handkarten und am Info-Fenster der Karte unter der Maus, damit alle Angaben lesbar bleiben.
- Die Anzeige wandert mit, wenn die Kamera sich bewegt oder zoomt. Sie wird höchstens doppelt so breit wie das Feld (einstellbar mit `MaxBreite`).
- **Lesbare Schadenszahlen**: Die Schadenszahl, die das Spiel auf den Feldern zeigt, steht mit Tausenderpunkten (`1.450.000` statt `1450000`), ab 10 Millionen als `40,1 Mio`, `2,15 Mrd`, `1,23 Bio` usw. statt `4,01E+7`. Zahlen über 999 Trd stehen als `5,2 x 10^45` da. `10^300 (MAX)` bedeutet, dass die Rechengrenze des Spiels erreicht ist. Dasselbe gilt für die Werte im Maus-Over-Fenster ab 1.000, z.B. `Gesundheit: 407.359`, `Schaden: 89.187,1`. Kleinere Werte wie Angriffe/Sek. bleiben, wie das Spiel sie zeigt. Abschalten mit `ZahlenLesbar = false`.
- **Grenze bei Leben und Schaden**: Das Spiel wendet höchstens 1 Mrd Leben und 1 Mrd Schaden pro Treffer an, speichert und zeigt aber auch höhere Werte. Ab dieser Grenze steht in seinem Info-Fenster, in der Vorschau auf den nächsten Wert und im Fenster einer gezogenen Karte `1 Mrd (MAX)`. Das ändert nur die Anzeige, die gespeicherten Werte bleiben. Die Schadenszahl auf den Feldern ist der gesamte im Kampf verursachte Schaden und hat keine solche Grenze.
- **Zusätzliche Infos beim Mausover**: Steht die Maus über bestimmten Feldern, zeigt ein kleines Feld unter dem Info-Fenster des Spiels mehr. Aus dem Spielstand kommen die gefallenen Verbündeten des Dämonenaltars, die dauerhaft verlorenen Einheiten der Zikkurat und den Champion der Großen Halle. Umschalten mit dem Knopf **„Maus-Info“** oder `GebaeudewerteAnzeigen`.
- **Wirkung der Unterstützungsgebäude**: Steht die Maus über einem Unterstützungsgebäude, nennt dasselbe Feld immer zweierlei. **Aktuell** ist der Effekt, den es zurzeit anwendet, wie oft pro Jahr und auf wie vielen Feldern, z.B. `Aktuell: Schaden +20 %, 3-mal pro Jahr auf 4 Feldern`. **Bisher** ist das, was die Mod mitgezählt hat, z.B. `Bisher: 24-mal auf 5 Feldern` und `Schaden je Feld: +60 % bis +410 %`, oder `noch nicht angewendet`. Gebäude mit Dauereffekt (Kessel, Lagerhaus) zeigen ihren Effekt und die Zahl der Felder. Verstärkungen multiplizieren sich im Spiel, deshalb steht der Zuwachs je Feld da und keine Summe der Prozente. Gezählt wird ab Version 3.36.0, auch solange die Anzeige aus ist. Der Stand liegt im Spielstand und endet, wenn das Gebäude entfernt wird.
- **Vergleich Gesundheit und Schaden**: Mit der Schaltfläche **„Vergleich Gesundheit und Schaden“** steht auf jedem Feld, wie viel Prozent Gesundheit und Schaden es im Vergleich zum jeweils stärksten Feld hat, z.B. `GESUNDHEIT 100 %` und `SCHADEN 45 %`. Werte von 100 % sind pink, damit die stärksten Felder sofort auffallen. Hat ein Feld nur einen der beiden Werte, steht nur dieser da. Werte zählen bis zur Grenze des Spiels von 1 Mrd. Der **Mauerbauer** zählt bei der Gesundheit nicht als stärkstes Feld, weil er viel schneller hohe Werte sammelt als Truppen: Bei ihm steht die Gesundheit als Zahl und in Klammern der Vergleich mit dem stärksten anderen Feld, z.B. `132 Mio (240 %)`. Schreibweise und Schriftgröße sind auf allen Feldern gleich, bei wenig Platz überall abgekürzt (`GES. 100 %`). Die Zeilen stehen direkt unter der Schadenszahl, die das Spiel nach einem Kampf anzeigt. Standardmäßig aus.
- **Prozentanzeige (Lategame)**: Die Schaltfläche **„Werte: Zahl / Werte: %“** unter „Stufen“ (oder **F2**) stellt die Schadenszahl auf den Feldern und die Werte im Maus-Over-Fenster der Einheiten (Gesundheit, Schaden, Angriffe/Sek., Bewegungstempo, Betäubung, Zweitangriff) auf Prozent um. **100 % = das Feld mit dem höchsten Wert in dieser Disziplin**, z.B. `Schaden: 42 %` heißt: 42 % des Schadens deines stärksten Feldes. Leben und Schaden zählen dabei nur bis zur Grenze des Spiels von 1 Mrd, alle Felder an dieser Grenze stehen also bei 100 %. Kritische Trefferchance, Projektile und Effektstapel bleiben, wie sie sind. Ausschalten stellt sofort die normalen Zahlen wieder her. Der Zustand wird gespeichert (`ProzentAn`).
- **Schaden über 2,15 Milliarden**: Das Spiel zählt den Schaden pro Feld nur bis 2.147.483.646. Die Mod zählt darüber hinaus selbst weiter, z.B. `13,4 Mrd` oder `1,23 Bio`, auch für die Prozentanzeige. Nach dem Laden eines Spielstands steht für den letzten Kampf wieder höchstens der Wert des Spiels da.
- **Wirkliche Truppenzahl im Kampf**: Beide Balken unten zeigen, wie viele Einheiten gerade leben und wie viele es insgesamt waren, einschließlich der im Kampf herbeigerufenen, z.B. `999 | 999` statt `+999 | +999`. Hinter deiner Zahl steht in Prozent, wie viel höher oder niedriger sie ist als beim Gegner. Von jedem deiner Felder kämpfen höchstens 4.999 Einheiten. Das Spiel rechnet die übrigen in seinen Balken hinein und schätzt, wie viele davon noch leben, die Mod zeigt nur Einheiten, die es wirklich gibt. Ab 1.000 stehen sie wie der Schaden da (`1.234`, `40,1 Mio`). Im Einzelspieler beginnt ein Heer mit höchstens 999 Truppen, bei Bosskämpfen kommt ein Boss dazu. Im Kampf herbeigerufene Gegner (durch Warper oder als Kobolde mancher Bosse) kommen obendrauf, die Zahl kann also über 999 steigen.
- **Leben und Schaden im Kampf**: Unter beiden Balken stehen das verbleibende Leben (abzüglich erlittener Treffer) und der Schaden aller noch lebenden Einheiten, bis zu viermal pro Sekunde aktualisiert, auch in der Pause. Beim Gegner steht zusätzlich der höchste Wert einer einzelnen Einheit, z.B. `Leben: max. 407.359 | gesamt 40,1 Mio`, bei deiner Armee die geschätzte Gesamtstärke aus Truppen, Türmen und Basis im Vergleich zum Gegner, z.B. `Gesamtstärke zum Gegner: ca. + 40 %` (Farben wie auf den Tafeln vor dem Kampf), berechnet aus den Einheiten, die gerade noch leben, dazu die Treffer pro Sekunde und der Schaden der Türme und der Vergleich der Summen, z.B. `Leben: 50,1 Mio (+ 25 %)`. Auf beiden Seiten steht außerdem die Zahl der `Verzauberungen je Einheit`, gemittelt über alle noch lebenden Einheiten. Mehr als 1 Mrd Leben hat im Einzelspieler keine Einheit im Kampf, und mehr als 1 Mrd Schaden rechnet das Spiel pro Treffer nicht an. An dieser Grenze steht `1 Mrd (MAX)`. Der Schaden gilt pro Treffer ohne kritische Treffer. Umschalten mit der Schaltfläche **„Live Kampf-Info: an/aus“** oben rechts, auch während des Kampfs, oder `KampfInfoAnzeigen`. Ausgeschaltet zählt die Mod im Kampf nicht mit, die beiden Zeilen und der Vergleich entfallen und die Balken zeigen nur die Truppenzahl.
- **Gegner vor dem Kampf**: Sobald die Kartenauswahl schließt, zeigt eine Tafel ganz unten rechts, gegen welchen König es geht, wie viele Truppen er hat sowie Leben und Schaden der stärksten Einheit (jeweils der höchste Wert) und aller Truppen zusammen. Solange das Spiel dort das Bild des Königs zeigt (Maus unten rechts) oder die Handkarten bis dorthin reichen, stehen die Tafeln weiter oben. Sie bleiben bis zum Beginn des Kampfs stehen und werden unter der Maus durchsichtig. Umschalten mit der Schaltfläche **„Gegner-Info: an/aus“** oben rechts unter den Tempo-Schaltern oder `GegnerVorKampfAnzeigen`, verschieben mit `GegnerVorKampfX` / `GegnerVorKampfY`. F10 wirkt nicht auf die Tafel.
- **Eigene Armee vor dem Kampf**: Über der Tafel mit den Gegnern steht zur selben Zeit dieselbe Tafel für deine Armee: dein König, die Zahl aller Truppen auf deinen Feldern, darunter als `In Schlacht berechenbare Truppen` die, die in den Kampf ziehen (höchstens 4.999 je Feld, nur sie zählen im Vergleich), sowie Leben und Schaden der stärksten Einheit und aller Truppen zusammen, mit denselben Grenzen wie bei den Gegnern. Hinter jedem Wert steht in Klammern, wie viel höher (`(+ 25 %)`) oder niedriger (`(- 40 %)`) er ist als beim Gegner: grün ab + 5 %, rot ab - 5 %, gelb dazwischen und blau, wenn es keinen Unterschied gibt, auch wenn die Gegner-Tafel ausgeschaltet ist. Die Abstände bei den Summen sagen wenig über den Ausgang. Dafür gibt es die Zeile `Gesamtstärke zum Gegner (ca.)`: Sie schätzt aus Angriffen pro Sekunde, Schaden je Treffer mit kritischen Treffern, Leben und Stahlmantel, wie viel größer oder kleiner deine Armee wirkt. Doppelt so viele gleiche Einheiten ergeben `+ 100 %`. Große Felder kämpfen in Gruppen von bis zu 9 Einheiten, die zusammen höchstens 1 Mrd Leben und Schaden haben, und Schaden über das Leben des Ziels hinaus verfällt. Türme, eine Basis, die selbst angreift (z.B. Burg oder Zitadelle), und die Mauer des Mauerbauers sind eingerechnet, `davon nur Truppen` zeigt den Wert ohne sie. Unter den Truppen stehen je eine Zeile `Basis` und `Türme` mit Treffern pro Sekunde und Schaden je Treffer, bei den Türmen auch mit ihrer Anzahl. Eingerechnet sind auch Erlasse, die das Spiel erst im Kampf anwendet: mehr Ziele je Angriff für Bogenschützen (Twinshot) und Scharfrichter (Rambo), stärkere kritische Treffer (IronFist), mehr Schaden der Balliste am ersten Ziel (Perforation), mehr Schaden an vergifteten oder gefrorenen Gegnern (Weakspot), Gegner, die zu Fröschen (Abrakadabra) oder zu Kindern mit halben Werten (Devolve) werden. Twinshot, Rambo und IronFist gelten im Spiel auch für gegnerische Einheiten und zählen deshalb dort mit. Erlasse, die Leben, Schaden, Tempo, Stahlmantel oder kritische Chance erhöhen, stecken schon in den Werten der Einheiten. Flächenschaden zählt als ein Treffer, nur die Sanduhr trifft alle Gegner. Bei der Festung zählen die Türme, die sie höchstens gleichzeitig aufstellt, beim Treant die Wiesen. Die Banner des Kriegsherrn stärken Truppen erst im Kampf und zählen ab dann mit. Heilung, Zauber wie Blitz, Gift oder Frost und Truppen, die erst im Kampf entstehen (z.B. aus der Pagode), sind vor dem Kampf nicht eingerechnet. Daran erinnert der Hinweis `ohne Gift, Blitz, Frost usw.` vor dem Kampf und in der Live Kampf-Info. Eingerechnet ist seit 3.69.0, wer wann angreifen kann: Bogenschützen und die meisten Türme treffen, während Nahkämpfer noch auf sie zulaufen. Die Mod schätzt das aus Reichweite, Lauftempo und Abstand der Aufstellung und rechnet auch das steigende Angriffstempo durch Adrenalin ein. `ReichweiteEinrechnen = false` schaltet zurück auf die Rechnung bis 3.68.0, in der alle von Beginn an angreifen. Die Zeile `Verzauberungen` nennt bei dir zuerst alle Verzauberungen auf deinen Feldern, so wie das Spiel sie dort anzeigt. Dahinter und beim Gegner steht der Durchschnitt je Einheit. Er zählt die wirksamen Stapel: Aufladung, Gift, Frost, Stahlmantel, Explosion, Verbrennung, Midas-Effekt, Adrenalin und Strafe. Eine Einheit mit 3 Stapeln Gift und 2 Stapeln Frost zählt also 5. Das Spiel begrenzt viele Stapel, z.B. Stahlmantel auf 99 und Verbrennung auf 49, und zwar je Gruppe, deshalb kann der Durchschnitt niedriger sein als auf dem Feld angezeigt. Vampirismus und Verstärken sind Prozentwerte ohne Stapel und fehlen im Durchschnitt. Die Zahl geht nicht in die Gesamtstärke ein. Alle Größen richten sich nach der Auflösung des Spiels, die Windows-Skalierung ändert daran nichts. Bleibt neben dem Spielfeld wenig Platz (z.B. auf Bildschirmen im Format 4:3), werden beide Tafeln, der Hinweis der Sieg-Info und die Schalter links so weit verkleinert, dass sie möglichst kein Feld verdecken, aber nie unter eine Schriftgröße von 12 Pixeln. Umschalten mit der Schaltfläche **„Armee-Info: an/aus“** oder `EigeneArmeeVorKampfAnzeigen`, unabhängig von der Gegner-Info. Seit 3.70.0 zählen auch Flächenangriffe (z.B. Boss, Balliste, Bomber): Wie viele Einheiten einer davon trifft, schätzt die Mod daraus, wie dicht die Einheiten stehen. Warper greifen nicht selbst an, sondern zählen als laufende Verstärkung. Mit `FlaecheUndVerstaerkungEinrechnen = false` gilt wieder die Schätzung aus 3.69.0.
- **Kampfprotokoll**: Nach jedem Kampf kommt eine Zeile in `BepInEx\Kampfprotokoll.csv` (mit Excel lesbar): geschätzte Stärke in Prozent (angezeigt, nur Truppen, ohne Reichweite und bei Kampfbeginn), Ausgang, Dauer in Sekunden Spielzeit, Einheiten zu Beginn und am Ende sowie die Werte beider Armeen vor dem Kampf. So lässt sich die Schätzung mit echten Kämpfen vergleichen. Der Wert bei Kampfbeginn steht nur bei eingeschalteter Live Kampf-Info dabei. Abschalten mit `KampfProtokoll = false`. Seit 3.70.0 stehen auch die Zahl der Einheiten je Art, das höchste Leben, die Treffer je Angriff und die Verstärkung beider Armeen darin. Eine Datei mit den alten Spalten bleibt als `Kampfprotokoll_bis_<Datum>.csv` erhalten. Seit 3.72.0 kommt in `BepInEx\Kampfverlauf.csv` für jede Sekunde des Kampfs eine Zeile dazu: wie viele Einheiten beider Armeen leben, in Reichweite stehen, angreifen, vereist oder festgefroren sind. Daran lässt sich ablesen, weshalb ein Kampf anders ausgeht als geschätzt.
- **Sieg-Info**: Zwischen den Kämpfen steht am rechten Rand unter den Schaltflächen „Gegnerische Truppen werden nicht mehr stärker in Bezug auf Truppengröße, maximalen Schaden und maximale Gesundheit“, sobald das für den laufenden Durchgang gilt. Das Jahr berechnet die Mod aus den Formeln und Werten des Spiels: Auch die schwächste gegnerische Truppe muss die Grenzen für Leben und Schaden (je 1 Mrd) erreichen, und die Punkte müssen für 999 Truppen jeder Art reichen. Je nach Schwierigkeitsgrad ist das ungefähr ab Jahr 96 bis 105 so. Deine eigenen Felder spielen dafür keine Rolle. In Jahren, in denen eine Niederlage den Durchgang sofort beendet (alle 33 Jahre), steht das dabei. Weichen die Tafeln gerade nach oben aus und fehlt der Platz, ist der Hinweis so lange ausgeblendet. Nur im Einzelspieler. Umschalten mit der Schaltfläche **„Sieg-Info: an/aus“** oder `SiegInfoAnzeigen`.
- **Nur auf der normalen Karte**: Sobald vor dem Kampf die Effekte angewendet werden, blenden sich die Anzeigen von selbst aus. In der Pause vor dem Kampf (Schalter „vor Beginn“ im Speed-Mod ab 1.16.0) sind sie zu sehen, bis der Kampf beginnt. Nach dem Kampf und der Kartenauswahl sind sie wieder da. Hast du sie von Hand ausgeschaltet, bleiben sie aus.
- **Menüs**: Solange ein Spielmenü über der Karte liegt (Belohnungsauswahl nach dem Kampf, Händler, Erlasse, Diplomat, Prophet, Jahresübersicht, Katastrophen, Pausemenü, Spielende), sind die Anzeigen ausgeblendet. Beim Platzieren einer gerade gewählten Karte sind sie wieder da. Verlässt du den Durchgang (Speichern und beenden, Durchgang beenden, schneller Neustart), verschwinden sie sofort und nicht erst, wenn der Bildschirm ausgeblendet ist.
- **Augenansicht**: Schaust du über das Augensymbol auf deine Felder (Kartenauswahl, Händler, Erlass, Diplomat), sind die Anzeigen zu sehen. Abschalten mit `BeiAugenansichtSichtbar = false`.
- **Rote Felder beim Ziehen**: Solange du eine Karte mit gedrückter linker Maustaste aus der Hand ziehst, sind alle noch nicht freigeschalteten Felder rot unterlegt, passend zur Rautenform der Felder. Abschalten mit `NichtBelegbarMarkieren = false`, Farbe über `NichtBelegbar`.
- **Gleiche Karte grün**: Fährst du mit der Maus über ein belegtes Feld oder eine Karte in deiner Hand, leuchten alle anderen Felder mit derselben Karte knallgrün mit kräftigem Rand. Beim Ziehen einer Karte gilt das ebenso. Die Stufe spielt keine Rolle. Abschalten mit `GleicheKarteMarkieren = false`, Farbe über `GleicheKarte`.
- **Wildcard: grün und rot**: Ziehst du eine Wildcard (Karte, die die Stufe erhöht), sind alle Felder, deren Stufe sich gerade erhöhen lässt, grün mit kräftigem Rand unterlegt. Belegte Felder, die nicht weiter aufsteigen können, sind ebenso kräftig rot, freie und gesperrte Felder etwas blasser rot. Blau und das Grün für gleiche Karten entfallen so lange. Die Chaos-Wildcard erhöht auch über die Höchststufe hinaus, bei ihr sind alle belegten Felder grün. Abschalten mit `WildcardMarkieren = false`.
- **Türkise Segen-Markierung**: Hast du einen Segen gewählt, ist alles, was er betrifft, durchgehend türkis hervorgehoben, bis er eintrifft. Meist sind das Felder. Verändert der Segen dein Gold, ist die Münze der Goldanzeige türkis, geht es um geopferte Karten, der Brunnen (beide in ihrer eigenen Form), und verdoppelt er Handkarten, die betroffenen Karten in deiner Hand (als Rahmen außen um die Karte). Der zusätzliche Segen durch den Erlass „Gnade“ wird genauso markiert. Abschalten mit `SegenMarkieren = false`, Farbe über `Segen`.
- **Blaue Felder beim Erweitern**: Im Erweiterungsmodus (neue Felder freischalten) sind alle noch nicht freigeschalteten Felder blau unterlegt. Abschalten mit `ErweiterungMarkieren = false`, Farbe über `Erweiterung`.
- **Augensymbol beim Freischalten**: Im Erweiterungsmodus, auch wenn ihn das Spiel in bestimmten Jahren von selbst öffnet, gibt es unten in der Mitte ein Augensymbol. Ein Klick zeigt die normale Feldansicht: belegte Felder gelb, freie blau, gesperrte rot, über dem Auge steht jeweils die Anzahl. Solange der Überblick an ist, schaltet ein Klick auf ein Feld nichts frei. Ein weiterer Klick auf das Auge führt zurück zum Freischalten. Abschalten mit `AugensymbolBeimErweitern = false`, Farbe der belegten Felder über `Belegt`.

| Taste | Wirkung |
|---|---|
| **F10** | Alle Anzeigen und Feldmarkierungen ein/aus |
| **F2** / **Schaltfläche „Werte: Zahl/%“** | Feldschaden und Einheitenwerte in Prozent vom besten Feld ein/aus |
| **Shift + F2** | Höchstwerte und Werte aller Felder ins Log schreiben (Fehlersuche Prozentanzeige) |
| **Schaltfläche „Name/Typ: an/aus“** | Feld mit Name und Art ein/aus (links, rechts neben den erhaltenen Erlassen; steht die Maus auf einem Erlass, machen die Knöpfe seiner Erklärung Platz) |
| **Schaltfläche „Stufen: an/aus“** | Sternenfeld mit Stufe und Einheitenzahl ein/aus |
| **Schaltfläche „Iso-Ansicht: an/aus“** | Zwischen flacher und isometrischer Ansicht wechseln |
| **Schaltfläche „Maus-Info: an/aus“** | Zusätzliche Infos beim Mausover (Gebäudewerte und Wirkung der Unterstützungsgebäude) ein/aus |
| **Schaltfläche „Vergleich Gesundheit und Schaden: an/aus“** | Gesundheit und Schaden jedes Felds in Prozent vom stärksten Feld ein/aus (`VergleichAnzeigen`, Standard: aus) |
| **Schaltfläche „Maus-Over-Beschreibung: an/aus“** | Kurze Beschreibung zu jeder Schaltfläche der Feldanzeige, solange die Maus darauf steht, ein/aus (`KnopfBeschreibungenAnzeigen`) |
| **Sterne − / +** und **Schrift − / +** neben der Schaltfläche | Sterne bzw. Schrift getrennt in Stufen verkleinern/vergrößern (25 % bis 300 %), wirkt sofort und wird in der Konfig gespeichert |
| **Pfeile „Lage“** | Anzeigen auf den Feldern verschieben; **Standard** setzt zurück |
| **Schaltfläche „Farben nach Typ“** | aus / an / alt. (siehe `FarbenNachTyp`) |
| **Schaltfläche „Felder“** | Feldmarkierungen normal / immer / aus (siehe `Feldmarkierungen`) |
| **Schaltfläche „Roteffekt: an/aus“** | Rote Färbung im Endlosmodus ein/aus (dieselbe Einstellung wie „Endlos-Rot deaktivieren“ in den Optionen des Spiels) |
| **Schaltfläche „Gegner-Info: an/aus“** (oben rechts unter den Tempo-Schaltern) | Tafel mit gegnerischem König und Truppen vor dem Kampf ein/aus |
| **Schaltfläche „Armee-Info: an/aus“** (daneben) | Tafel mit der eigenen Armee vor dem Kampf ein/aus |
| **Schaltfläche „Sieg-Info: an/aus“** (darunter) | Hinweis, dass gegnerische Truppen nicht mehr stärker werden, ein/aus |
| **Schaltfläche „Live Kampf-Info: an/aus“** (daneben, auch im Kampf) | laufende Werte unter den Kampfbalken und das Zählen dafür ein/aus |
| **Shift + F10** | Zustand aller Spielmenüs und die Stufenwerte aller Felder ins Log schreiben (für die Fehlersuche) |
| **F11** | Konfigdatei neu einlesen, ohne Neustart |

Die Mod verträgt sich mit der Speed-Mod (F6 bis F9). Beide können gleichzeitig im Plugins-Ordner liegen.

## Installation

Wenn BepInEx schon für die Speed-Mod installiert ist, reicht Schritt 3.

1. **BepInEx 6 (IL2CPP) installieren**:
   - Seite: https://thunderstore.io/c/9-kings/p/BepInEx/BepInExPack_IL2CPP/ (Version 6.0.788 oder neuer)
   - „Manual Download“, ZIP entpacken und den **Inhalt** des Ordners `BepInExPack` in den Spielordner kopieren, dorthin, wo `9Kings.exe` liegt:
     `C:\Program Files (x86)\GOG Galaxy\Games\9 Kings\`
2. **Spiel einmal starten**, bis das Hauptmenü erscheint (beim ersten Mal dauert das ein bis zwei Minuten), dann beenden.
3. **`NineKingsFeldAnzeige.dll`** nach `...\9 Kings\BepInEx\plugins\` kopieren (eine ältere Version einfach überschreiben).
4. Spiel starten. In der Konsole sollte stehen: `9 Kings Feldanzeige 3.72.0 geladen.`

## Einstellungen

Die Schaltfläche lässt sich mit `SchaltflaecheAnzeigen = false` ausblenden und über `PositionX`/`PositionY` (Anteil der Bildschirmbreite/-höhe) verschieben.

Nach dem ersten Start gibt es `...\9 Kings\BepInEx\config\nils.ninekings.feldanzeige.cfg`. Dort lässt sich ändern:

- `Position` = `Oben`, `Mitte` oder `Unten` (wo auf dem Feld die Anzeige sitzt)
- `Groesse`: Größe der Sterne samt Stufenzahl daneben, z.B. `1.25` (im Spiel: Zeile „Sterne“)
- `SchriftGroesse`: Größe von Name und Art über den Sternen, z.B. `1.5` (im Spiel: Zeile „Schrift“)
- `ZusatzstufenBeachten`: `true` = hat man den Erlass, durch den die Karten des eigenen Königs eine Stufe höher aufsteigen können, zeigen diese Karten samt Basiskarte entsprechend mehr Sterne (z.B. 4 statt 3). Im Log steht dazu die Zeile „Zusatzstufen für die Karten des Königs (Erlass): …“.
- `VerschiebungX` / `VerschiebungY`: verschiebt die Anzeigen auf den Feldern, als Anteil der Feldgröße, z.B. `VerschiebungY = 0.04` = etwas nach unten (im Spiel: Zeile „Lage“ mit den Pfeilknöpfen, angeordnet wie auf der Tastatur; „Standard“ darunter setzt zurück). Sterne und Schrift lassen sich jetzt bis 25 % verkleinern.
- `AnAufloesungAnpassen = true` (Standard): Die Anzeige wächst mit der Auflösung mit, Bezug 1080 Pixel Höhe
- `EinheitenAnzeigen = false`, wenn die Einheitenzahl nicht angezeigt werden soll
- `ZahlAnzeigen = false`, wenn nur die Sterne zu sehen sein sollen
- `InMenuesAusblenden = false`, wenn die Anzeigen auch über Menüs sichtbar bleiben sollen
- `Feldmarkierungen`: rote (gesperrte) und blaue (freie) Feldmarkierungen `Immer` (Standard), `WieBisher` (beim Ziehen, in der Augenansicht, im Erweiterungsmodus) oder `Aus`. Im Spiel umschaltbar mit dem Knopf „Felder“ links unter „Werte“, darüber liegt „Farben an/aus“.
- `BeiAugenansichtMarkieren`: `true` = beim Blick über das Augensymbol (Kartenauswahl, Händler usw.) sind wie beim Ziehen einer Karte die gesperrten Felder rot und die freien Felder blau unterlegt.
- `GleicheKarteMarkieren`: `true` = beim Ziehen einer Karte und beim Mausover über ein Feld oder eine Handkarte sind die (anderen) Felder mit einer identischen Karte grün unterlegt (Farbe `GleicheKarte`). Unabhängig vom Schalter `Feldmarkierungen`.
- `WildcardMarkieren`: `true` = beim Ziehen einer Wildcard sind Felder, die aufsteigen können, grün (Farbe `GleicheKarte`) und alle anderen rot (Farbe `NichtBelegbar`). Steht `Feldmarkierungen` auf `Aus`, bleiben nur die gesperrten Felder unmarkiert.
- `SegenMarkieren`: `true` = Ziele eines gewählten Segens sind türkis hervorgehoben, bis er eintrifft (Farbe `Segen`). Unabhängig vom Schalter `Feldmarkierungen`.
- `FreieFelderMarkieren`: `true` = beim Ziehen einer Karte sind die freien Felder blau unterlegt (Farbe `FreiesFeld`).
- `FarbenNachTyp`: `Aus` = Standardfarben. `An` = das Feld mit Name und Art in der Farbe der Kartenart: Rahmen, Hintergrund und Schrift (Truppe hellrot, Turm hellblau, Gebäude hellgrün, Basis hellgelb, Zauber hellviolett; Farben im Abschnitt [3 - Farben]). `Alternativ` = Farben, die sich klar von den roten, blauen und grünen Feldmarkierungen abheben: Truppe orange, Turm türkis, Gebäude gelb, Basis silberweiß, Zauber violett (Farben `AltTruppe` usw.). Im Spiel umschaltbar mit dem Knopf „Farben nach Typ“ (aus, an, alt.).
- `BeiMausAusblenden`: Steht die Maus über einem Feld und das Spiel zeigt dort seine eigene Info, werden genau die Anzeigen ausgeblendet, die das Info-Fenster des Spiels überlagern würden (`Ueberdeckt`, Standard; findet die Mod das Fenster nicht, alle). `Nachbarn` blendet das Feld und die acht angrenzenden aus, `Feld` blendet nur dieses Feld aus, `Alle` blendet solange alle Anzeigen aus, `Aus` schaltet das ab.
- `MenuesIgnorieren`: einzelne Menüs, bei denen die Anzeigen trotzdem sichtbar bleiben (siehe unten)
- `ImKampfSichtbar = true`, wenn die Anzeigen auch rund um den Kampf zu sehen sein sollen (Standard: nur auf der normalen Karte)
- `MaxSterne`: bis zu welcher Höchststufe Sterne statt Balken gezeigt werden
- Farben des Sternenfelds `StufeNiedrig`, `StufeMittel`, `StufeMaximal` als HTML-Farbcode (z.B. `#FFE600`)
- `NamensfeldAnzeigen`, `SternenfeldAnzeigen`, `IsometrischeAnsicht`: Zustand der Knöpfe „Name/Typ“, „Stufen“ und „Iso-Ansicht“
- `VerschiebungIsoX` / `VerschiebungIsoY`: wie `VerschiebungX` / `VerschiebungY`, für die isometrische Ansicht
- die Tasten (Namen wie `F10`, `L`, `Keypad5`)

Speichern, im Spiel **F11** drücken. Die Datei `nils.ninekings.feldanzeige.cfg.beispiel` zeigt den Inhalt vorab.

Wenn sich eine ältere Konfig aus Version 1 noch im Ordner befindet, kannst du sie löschen. Sie wird beim nächsten Start neu angelegt.

## Wenn gar nichts erscheint

In `BepInEx\LogOutput.log` muss nach dem Start `9 Kings Feldanzeige 3.72.0 geladen.` und `Feldanzeige aktiv.` stehen. Fehlt eine der Zeilen oder steht dort ein Fehler mit „Feldanzeige“, schick mir das Log.

## Wenn die Anzeigen fehlen, obwohl kein Menü offen ist

Die Mod schreibt in `BepInEx\LogOutput.log` jedes Mal, welches Menü die Anzeigen ausblendet, z.B. `Feldanzeige ausgeblendet: Tutorial`. Steht dort ein Menü, das gar nicht zu sehen ist, trag seinen Namen in der Konfig ein, z.B. `MenuesIgnorieren = Tutorial`, und drück **F11**. Mit **Shift + F10** schreibt die Mod außerdem den Zustand aller Menüs ins Log. Das hilft mir, die Erkennung anzupassen.

## Deinstallieren

`NineKingsFeldAnzeige.dll` aus `BepInEx\plugins` löschen.

## Wie es funktioniert (technisch)

- Liest zweimal pro Sekunde `Core.Kingdoms.KingdomAreaManager.areas`, also alle Felder des Königreichs. Angezeigt wird jedes Feld mit `Unlocked` und `HasPlaced`, die Burg eingeschlossen.
- Stufe: `KingdomArea.Placed.TooltipLevel` (die Stufe, die das Spiel selbst anzeigt; berücksichtigt Zurücksetzen per Karte), ersatzweise `CardLevel`, Höchststufe: `Placed.MaxLevel` (bei `LimitlessLevels` ohne Grenze).
- Name: I2-Begriff `Building_<Karte>`, `Troop_<Karte>` bzw. `Spell_<Karte>` (interner Name ohne Leer-/Sonderzeichen, sonst Suche über den englischen Namen) über `I2.Loc.LocalizationManager.GetTranslation` (ersatzweise `CardSo.GetTranslatedName()`), Art: `CardSo.GetTypeLocalizationKey()` übersetzt über `I2.Loc.LocalizationManager.GetTranslation` (ersatzweise aus `IsTroop`/`IsBuilding`/`IsCastle`/`IsSpell`).
- Einheiten: `KingdomArea.GetTroopCount()`, nur wenn `IsTroop` gesetzt ist (nicht bei Burg und Gebäuden).
- Position: Umriss der Feld-Grafik (`KingdomArea._renderer.bounds`), ersatzweise `MinCoord`/`MaxCoord` bzw. `Center`, umgerechnet über `Camera.main` auf den Bildschirm. Gezeichnet wird jedes Bild mit Unitys IMGUI.
- Jede Abfrage an das Spiel steckt in einer eigenen kleinen Funktion. Fehlt etwas in der installierten Spielversion, fällt nur diese eine Abfrage aus (Hinweis im Log), nicht die ganze Erkennung.
- Menüs: Jedes Spielmenü ist ein `UISubController<GameplayUI>` und wird über `IsActive()` abgefragt (z.B. `GameplayUI.ShopView`, `MerchantView`, `PolicyView`, `EndUI`). Ausnahme: `GameplayUI.IsPlacingViewVisibleFromShop()`.
- Rote Felder: alle `KingdomArea` ohne `Unlocked`, solange `GameplayUI.HoverCardView.IsDragging` gilt und die linke Maustaste gedrückt ist (rot), bzw. im Erweiterungsmodus `GameplayUI.ConstructionView.IsActive()` (blau).
- Augenansicht: `m_IsTerrainViewActive` von `ShopView`, `MerchantView`, `PolicyView` und `DiplomatView`.
- Feldüberblick beim Freischalten: `KingdomArea.OnSwitchConstructionMode` stellt nur die Ansicht der Felder um, `ConstructionView` bleibt aktiv. Klicks auf Felder hält ein Harmony-Prefix auf `KingdomArea.MouseDown` ab.
- Prozent: Feldschaden aus `KingdomArea.TotalDamage` (Text `m_DamageTxt`, abgefangen per Harmony-Postfix auf `UpdateTotalDamageText` und viermal pro Sekunde nachgeführt), Einheitenwerte aus `TerrainPopup` (`m_HealthVal` usw.), Höchstwerte über `KingdomArea.TryGetPopupData` aller belegten Felder (nur Werte, die das Spiel für das Feld auch anzeigt). Es wird nur der angezeigte Text ersetzt, nicht der Wert.
- Schaden über 2,15 Mrd: `KingdomArea.AddDamage` begrenzt `TotalDamage` fest auf 2.147.483.646. Ein Harmony-Prefix darauf addiert den übergebenen Schaden ab der Grenze in einer eigenen Summe pro Feld. Der Wert des Spiels bleibt unverändert.
- Gegnerische Truppenzahl: `GameplayUI_BattleBar.UpdateBars_Internal` schreibt `+{0}`, wenn eine Zahl genau `WaveOptionsSo.MaxUnits` entspricht. Bei der eigenen Armee rechnet es `m_ExtraAlliedTroops` hinzu, also die Einheiten über `WaveOptionsSo.KingdomAreaPhysicalTroopCap`, die nie aufgestellt werden. Ein Harmony-Postfix schreibt beide Texte neu, aus `Wave.EnemiesAlive`, `Wave.TotalEnemies`, `Wave.AlliesAlive`, `Wave.TotalAllies` und den Zählern der DisplayOnly-Truppen.
- Leben und Schaden der Gegner: Maximum und Summe von `Troop.GetMaxHP()` und `Troop.GetAttackStrength()` über `Wave.Enemies` mit `CurrentHP > 0`, auf mehrere Bilder verteilt.
- Gegner vor dem Kampf: `Wave.SpawnWave` stellt das Heer auf, sobald die Kartenauswahl schließt, und legt dafür eine neue Liste `Wave.Enemies` an. Die Tafel liest diese Liste und `Wave.WaveKing`, bis `GameplayData.Running` gesetzt ist.
- Roteffekt: Die Schaltfläche ruft `GameplayManager.DisableEndlessRed` auf, dieselbe Funktion wie das Optionsmenü des Spiels. Das Spiel wendet die Einstellung an und speichert sie selbst, die Mod zieht nur den Haken im Optionsmenü nach (`OptionsUI.DisableEndlessRedToggle`). Die Färbung beginnt in Jahr 44 und wird bis Jahr 133 stufenweise stärker.
- Sonst reine Anzeige: außer für den Text und den Schadenszähler wird nur für den Kampfzeitraum mitgelesen, die Mod ändert nichts am Spiel. Klappt das Auslesen nach einem Spielupdate dauerhaft nicht, schaltet sich die Anzeige ab und schreibt eine Meldung ins BepInEx-Log.

## Selbst bauen

Quellcode in `src/`. Voraussetzung: .NET SDK 6 oder neuer, BepInEx installiert und das Spiel einmal damit gestartet.

```
cd src
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\GOG Galaxy\Games\9 Kings"
```

Die DLL liegt dann in `src\bin\Release\net6.0\`.


## Schriftgröße (neu in 3.22.0)

Alle Mods wählen ihre Schriftgröße nach derselben Regel: Grundgröße bei 1080p mal Bildschirmhöhe/1080 (1440p = 133 %, 2160p = 200 %). Unter 1080p schrumpft die Schrift nur mit der Wurzel mit (720p = 82 %), und kein Text wird kleiner als 14 px bei 1080p.

Die Schrift über den Sternen (Name, Art) ist jetzt standardmäßig 13 px statt 11 px bei 1080p, die Stufenzahl 13 statt 12 px und die Schaltflächen links 16 statt 15 px. Unter 1080p schrumpft die Schrift nur noch mit der Wurzel der Auflösung mit (720p = 82 % statt 67 %), damit sie lesbar bleibt. Zum Anpassen gibt es wie bisher die Zeile **Schrift [-] 100 % [+]** neben der Schaltfläche *Stufen*.

Bauen ohne .NET SDK: Roslyn-Compiler aus dem NuGet-Paket microsoft.net.compilers.toolset (tasks\net472\csc.exe) mit /nostdlib gegen die DLLs in `9 Kings\dotnet` sowie die Referenzen aus der .csproj (BepInEx\core, BepInEx\interop).

## Neue Anordnung der Schalter (neu in 3.23.0)

Links steht alles untereinander: oben "Stufen", direkt darunter Sterne- und Schriftgröße und die Lage-Pfeile (jetzt als echte Pfeile gezeichnet). Darunter folgen ein Trennbalken, "Werte", ein Trennbalken, "Farben nach Typ", "Felder" und ein Trennbalken.
