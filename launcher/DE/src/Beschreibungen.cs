using System.Collections.Generic;

namespace NineKingsLauncher
{
    // Erklärungen zu den bekannten Mods. Schlüssel = Dateiname ohne ".dll".
    // Kurz = Text fürs Maus-Over, Lang = Text für den Tab "Ausführliche Erklärungen".
    internal sealed class ModBeschreibung
    {
        public string Name;
        public string Kurz;
        public string Lang;

        public ModBeschreibung(string name, string kurz, string lang)
        {
            Name = name;
            Kurz = kurz;
            Lang = lang;
        }
    }

    internal static class Beschreibungen
    {
        public static readonly Dictionary<string, ModBeschreibung> Bekannt =
            new Dictionary<string, ModBeschreibung>(System.StringComparer.OrdinalIgnoreCase)
        {
            {
                "NineKingsAblage", new ModBeschreibung(
                    "Fähigkeiten-Ablage",
                    "Zwei Ablagefelder \"Not\" und \"Maybe\" in der Fähigkeitenauswahl vor dem Durchgang. " +
                    "Abgelegte Fähigkeiten verschwinden aus der langen Reihe unten, damit sie übersichtlich bleibt.\n\n" +
                    "Bedienung: Fähigkeit auf ein Feld ziehen oder Maus darüber und N / M drücken. " +
                    "Klick auf ein Symbol im Feld holt es zurück. F5 schaltet die Ablage ein und aus.",
                    "Fügt der Fähigkeitenauswahl vor dem Start eines Durchgangs zwei Ablagefelder hinzu: Not und Maybe. " +
                    "Fähigkeiten, die du dort ablegst, verschwinden aus der langen Reihe unten. So siehst du getrennt, " +
                    "was du nie nimmst und was vielleicht in Frage kommt.\n\n" +
                    "• Jede Ansicht (königsspezifisch, universell, Regenbogen) hat ihre eigenen Felder, und jeder König hat seine eigene Ablage. " +
                    "Sie bleibt auch nach einem Neustart erhalten.\n" +
                    "• Das Ablegen ändert nichts an deinen Fähigkeiten oder Stufen, es geht nur um die Anzeige.\n" +
                    "• Ablegen: Fähigkeit mit der Maus auf Not oder Maybe ziehen (auch direkt aus dem Raster), oder Maus darüber und N bzw. M drücken.\n" +
                    "• Zurückholen: Symbol im Feld anklicken, herausziehen oder Maus darüber und Rücktaste. Direkt aus dem Feld ins Raster ziehen geht auch.\n" +
                    "• Mausrad über einem Feld blättert, die farbige Kopfzeile verschiebt das Feld.\n" +
                    "• Als Standard speichern / Standard laden (oben rechts): merkt sich eine Einstellung und lädt sie bei jedem König.\n" +
                    "• F5: Ablage ein/aus (nichts geht verloren). Shift+F5: Aufbau des Bildschirms ins Log schreiben.\n" +
                    "• Schrift: Die Größe richtet sich nach der Bildschirmauflösung. A– und A+ in der Kopfzeile eines Feldes machen sie kleiner oder größer.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.ablage.cfg (Größe, Schrift, Positionen, Tasten). " +
                    "Die Ablage selbst steht in nils.ninekings.ablage.txt.")
            },
            {
                "NineKingsFeldAnzeige", new ModBeschreibung(
                    "Feldanzeige",
                    "Zeigt auf jedem belegten Feld Name, Art und Ausbaustufe als Sterne (z.B. ★★★☆☆ 3/5), bei Truppen auch die Einheitenzahl. " +
                    "Grün = Höchststufe erreicht.\n\n" +
                    "Außerdem lesbare Schadenszahlen (1.450.000 bzw. 40,1 Mio), eine Prozentanzeige im Vergleich zum besten Feld (F2) " +
                    "und farbige Feldmarkierungen beim Ziehen einer Karte. F10 schaltet die Anzeigen ein und aus.",
                    "Zeigt an jedem belegten Feld (auch an der Burg) direkt im Spiel die aktuelle Ausbaustufe und die Höchststufe.\n\n" +
                    "• Sterne: ein Stern pro Stufe bis zur Höchststufe, gefüllt = erreicht, Umriss = offen. Das Feld ist rot (unter der Hälfte), gelb (ab der Hälfte), grün (Höchststufe), blau (über der Höchststufe) oder türkis (steigt besonders hoch auf). " +
                    "Bei sehr hohen Höchststufen gibt es einen Balken, bei Karten ohne Grenze z.B. \"St. 12\".\n" +
                    "• Darüber Name und Art der Karte in der Sprache des Spiels, auf Wunsch nach Kartenart eingefärbt. Bei Truppen steht die Einheitenzahl dahinter (×12).\n" +
                    "• Lesbare Zahlen: Schadenszahlen mit Tausenderpunkten, große Werte als Mio, Mrd, Bio statt 4,01E+7. Das gilt auch im Maus-Over-Fenster.\n" +
                    "• Prozentanzeige (F2 oder Schaltfläche \"Werte: Zahl / %\"): Schaden und Einheitenwerte in Prozent vom stärksten Feld. Gut fürs Lategame.\n" +
                    "• Schaden über 2,15 Mrd: Der Zähler des Spiels bleibt dort stehen, die Mod zählt weiter.\n" +
                    "• Gegnerische Truppen: Der Balken im Kampf zeigt die genaue Zahl statt +999, darunter Leben und Schaden (Höchstwert und Summe).\n" +
                    "• Gegner vor dem Kampf: Eine Tafel rechts zeigt König, Truppenzahl sowie Leben und Schaden der stärksten Einheit und aller Truppen. Ein- und ausschalten mit \"Gegner-Info\" oben rechts unter den Tempo-Schaltern.\n" +
                    "• Eigene Armee vor dem Kampf: Dieselbe Tafel gibt es für deine Truppen, Türme und Basis, mit Vergleich zum Gegner in Prozent. Ein- und ausschalten mit \"Armee-Info\".\n" +
                    "• Kampfvorhersage (IN ARBEIT): \"Gesamtstärke zum Gegner\" schätzt, wie ein Kampf ausgeht, und lernt aus jedem Kampf dazu. Sie ist noch nicht fertig, sagt den Ausgang nicht zuverlässig voraus und wird weiter verbessert. Verlass dich bei wichtigen Entscheidungen nicht allein darauf.\n" +
                    "• Live Kampf-Info: Truppen, Leben, Schaden und geschätzte Gesamtstärke beider Seiten während des Kampfs. Ein- und ausschalten mit \"Live Kampf-Info\".\n" +
                    "• Vergleich Gesundheit und Schaden: zeigt auf jedem Feld, wie viel Prozent es vom stärksten Feld hat. Standardmäßig aus.\n" +
                    "• Sieg-Info: Ein Hinweis zeigt, ab wann gegnerische Truppen in diesem Durchgang nicht mehr stärker werden. Ein- und ausschalten mit \"Sieg-Info\".\n" +
                    "• Roteffekt: Die rote Färbung im Endlosmodus lässt sich mit \"Roteffekt\" direkt im Spiel ein- und ausschalten.\n" +
                    "• Zusätzliche Infos beim Mausover: Bei Unterstützungsgebäuden steht unter dem Info-Fenster immer, welchen Effekt sie zurzeit anwenden, wie oft und auf wie vielen Feldern, " +
                    "z.B. \"Schaden +20 %, 3-mal pro Jahr auf 4 Feldern\". Darunter steht, was sie bisher bewirkt haben, bei Spitztürmen auch die Heilung im letzten Kampf.\n" +
                    "• Farben beim Ziehen: Rot = die Karte lässt sich dort nicht anwenden, grün = sie lässt sich anwenden, gelb = das Feld steigt eine Stufe auf.\n" +
                    "• Feldmarkierungen: Ohne Ziehen sind gesperrte Felder rot und freie blau. Fährst du mit der Maus über ein Feld oder eine Handkarte, sind Felder mit derselben Karte grün. " +
                    "Im Erweiterungsmodus sind freischaltbare Felder blau.\n" +
                    "• Segen: Was ein gewählter Segen betrifft (Felder, Gold, Brunnen oder Handkarten), bleibt türkis hervorgehoben, bis er eintrifft.\n" +
                    "• Felder freischalten: Die Schaltfläche „Karten ansehen“ unten in der Mitte blendet deine Handkarten ein. Ein Klick auf ein Feld blendet sie erst wieder aus und schaltet noch nichts frei.\n" +
                    "• Vergrößerte oder gezogene Handkarten bleiben vor den Anzeigen, und die farbigen Markierungen verdecken das Info-Fenster nicht.\n" +
                    "• Die Anzeigen sind vom Anwenden der Effekte vor dem Kampf bis nach der Kartenauswahl und über Spielmenüs ausgeblendet und wandern mit Kamera und Zoom mit.\n" +
                    "• Schaltflächen links: Name/Typ an/aus, Stufen an/aus, Iso-Ansicht an/aus, Maus-Info an/aus, Sterne und Schrift größer/kleiner, Lage verschieben, Farben nach Typ (drei Varianten), Felder normal/immer/aus, Vergleich, Maus-Over-Beschreibungen.\n" +
                    "• Schrift und Schaltflächen richten sich nach der Bildschirmauflösung, auch auf kleinen Bildschirmen gut lesbar.\n" +
                    "• Tasten: F10 Anzeigen ein/aus, F2 Prozent ein/aus, F11 Konfig neu einlesen, Shift+F10 bzw. Shift+F2 Daten ins Log.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.feldanzeige.cfg. Die Mod liest nur aus und ändert nichts am Spielverlauf.")
            },
            {
                "NineKingsKartenverlauf", new ModBeschreibung(
                    "Kartenverlauf",
                    "Schreibt zu jeder gespielten Karte und jedem Erlass Jahr, Zielfeld und die Werte davor und danach mit. " +
                    "Je Durchgang entsteht eine Tabelle für Excel.\n\n" +
                    "Die Tabellen liegen in AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf. Am Spielstand ändert die Mod nichts.",
                    "Schreibt mit, was jede Karte und jeder Erlass gebracht hat. So siehst du später, womit deine Werte am stärksten gestiegen sind.\n\n" +
                    "• Jeder Durchgang bekommt eine eigene Tabelle, die sich mit Excel öffnen lässt.\n" +
                    "• Je geändertem Wert eine Zeile: Jahr, Karte oder Erlass, Zielfeld, betroffenes Feld, Wert davor, Wert danach und Faktor.\n" +
                    "• Verbessert eine Karte oder ein Erlass mehrere Felder, stehen alle betroffenen Felder unter derselben Nummer.\n" +
                    "• Was sich ohne Karte ändert, z.B. durch Gebäude vor dem Kampf, steht getrennt unter \"Dazwischen\".\n" +
                    "• Nach dem Laden geht der Verlauf weiter. Lädst du einen älteren Stand, verschwinden die danach gespielten Karten aus der Tabelle.\n" +
                    "• Ort: der Ordner Kartenverlauf im genutzten Spielstand-Ordner, normalerweise C:\\Users\\<Name>\\AppData\\LocalLow\\SadSocket\\9Kings\\Kartenverlauf.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.kartenverlauf.cfg. Die Mod liest nur mit und ändert nichts am Spielstand oder am Spielverlauf.")
            },
            {
                "NineKingsNotebook", new ModBeschreibung(
                    "Low-PC-Modus (Leistung)",
                    "Weniger Grafiklast für schwache Rechner und Notebooks. Standardmäßig ändert die Mod nichts.\n\n" +
                    "Im Hauptmenü und im Pause-Menü gibt es den Knopf \"Leistung\" mit Auflösungsskala, Partikeln, Bildraten-Grenze, " +
                    "Schärfe und mehr. F3 schaltet den Low-PC-Modus live um, Shift+F3 zeigt die FPS.",
                    "Weniger Grafiklast, damit 9 Kings auf schwachen Notebooks (Onboard-Grafik, wenig Kühlung) flüssiger läuft. " +
                    "Das Spiel selbst bietet nur Auflösung, Vollbild, VSync und Bildrate an. Die Mod stellt zusätzlich ein, was Unity intern hat.\n\n" +
                    "• Nach der Installation ist das Spiel unverändert. Alles stellst du im Hauptmenü oder im Pause-Menü (Esc) unter \"Leistung\" ein. " +
                    "Änderungen wirken sofort und werden gespeichert.\n" +
                    "• Der große Schalter Low-PC-Modus setzt eine bewährte Voreinstellung: 70 % Auflösung (per FSR hochgerechnet), " +
                    "halb so viele Partikeleffekte (die Flamme des Flammenturms bleibt sichtbar), höchstens 60 FPS, 15 FPS im Hintergrund.\n" +
                    "• Einzeloptionen: Auflösungsskala, Supersampling für starke Rechner (bis 200 %), Unschärfe-Effekte aus, " +
                    "Texturschärfe, Bildschärfe (FSR), Nachbearbeitung aus, halbe Texturauflösung.\n" +
                    "• Unten auf der Seite steht in Grün, was gerade wirklich gilt.\n" +
                    "• Schrift: passend zur Bildschirmauflösung und gestochen scharf. Oben rechts auf der Seite machen A– und A+ sie kleiner oder größer (gilt auch für die FPS-Anzeige).\n" +
                    "• Tasten: F3 Low-PC-Modus an/aus zum Vergleichen (bleibt gespeichert), Shift+F3 FPS-Anzeige, Shift+F10 Systemdaten ins Log.\n\n" +
                    "Alles wird nur im Arbeitsspeicher geändert. Ohne die Mod ist das Spiel genau wie vorher. Passt gut zum RuckelFix.")
            },
            {
                "NineKingsRuckelFix", new ModBeschreibung(
                    "RuckelFix",
                    "Behebt Ruckler in großen Lategame-Kämpfen. Das Spiel versucht dort tausendfach, einen Erfolg freizuschalten, " +
                    "und schreibt bei jedem Fehlschlag teure Log-Zeilen.\n\n" +
                    "Die Mod lässt pro Erfolg nur einen Versuch pro Minute durch und misst Ruckler über 150 ms (Shift+F10 schreibt eine Zusammenfassung ins Log).",
                    "Gegen das Ruckeln in großen Lategame-Kämpfen.\n\n" +
                    "Ursache: Das Spiel versucht im Kampf ständig, den Erfolg \"BeefedUp\" freizuschalten. Ist GOG Galaxy nicht angemeldet, scheitert jeder Versuch " +
                    "und schreibt zwei Log-Zeilen mit teurem Stacktrace, in einem einzigen Kampf rund 30.000 Zeilen. Das Bild stand dadurch beim Kampfbeginn fast eine Sekunde still.\n\n" +
                    "• Erfolgs-Bremse: pro Erfolg höchstens ein Freischalt-Versuch pro Minute, der Rest wird sofort verworfen. " +
                    "Bist du bei GOG angemeldet, wird der Erfolg beim ersten Versuch trotzdem freigeschaltet.\n" +
                    "• Keine Stacktraces mehr bei normalen Log- und Warnmeldungen. Fehler behalten ihren Stacktrace.\n" +
                    "• Ruckler-Messung: Jedes Bild über 150 ms landet im Log. Shift+F10 schreibt eine Zusammenfassung.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.ruckelfix.cfg.")
            },
            {
                "NineKingsRuns", new ModBeschreibung(
                    "Parallele Runs",
                    "Bis zu fünf Runs gleichzeitig. Startest du einen neuen Run, bleibt der laufende erhalten.\n\n" +
                    "Im Einzelspielermenü öffnet der Knopf \"Alle Runs\" eine Liste zum Fortsetzen und Löschen.",
                    "Du kannst mehrere Runs nebeneinander spielen und jederzeit zwischen ihnen wechseln.\n\n" +
                    "• Im Einzelspielermenü steht unter \"Neuer Durchlauf\" der Knopf \"Alle Runs\". Die Liste zeigt König, Jahr, Schwierigkeit, Leben, Spielzeit und Gegner.\n" +
                    "• Startest du einen neuen Run, wird der laufende geparkt statt überschrieben.\n" +
                    "• Fortsetzen lädt den gewählten Run und parkt den bisherigen. Gelöschte Runs liegen noch im Papierkorb, die fünf neuesten bleiben erhalten.\n" +
                    "• Es laufen höchstens fünf Runs gleichzeitig, die Zahl lässt sich ändern.\n" +
                    "• Quests werden ebenfalls gespeichert, bis zu fünf nebeneinander. Die Liste öffnet der Knopf \"Laufende Quests\" auf der Questkarte.\n" +
                    "• Ein Mehrspieler-Match löscht den laufenden Run nicht mehr. Er ist danach wieder der aktive.\n" +
                    "• Der aktive Run bleibt der normale Spielstand des Spiels. Auch ohne die Mod geht es mit ihm weiter.\n" +
                    "• Die geparkten Runs liegen im Unterordner Runs des Spielstand-Ordners. GOG gleicht sie über die Cloud mit ab.\n" +
                    "• Vollversion und Steam-Demo nutzen dasselbe Format.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.runs.cfg.")
            },
            {
                "NineKingsSchutz", new ModBeschreibung(
                    "Spielstand-Schutz",
                    "Verhindert, dass ein Spielstand mit genullten Truppen deinen letzten Spielstand ohne Fehler überschreibt.\n\n" +
                    "Stehen beim Speichern die Werte deiner Truppen auf 0, wird nicht gespeichert. Bleiben sie auf 0, nennt ein Hinweis im Spiel die betroffenen Felder. " +
                    "Mit \"Speichern und beenden\" und danach \"Fortsetzen\" lädst du deinen letzten Spielstand ohne Fehler.",
                    "Schützt deinen Durchgang davor, dass alle Truppenwerte auf 0 fallen und so gespeichert werden.\n\n" +
                    "• Vor jedem Speichern prüft die Mod die Gesundheit aller Truppen, auch bei \"Speichern und beenden\".\n" +
                    "• Stehen alle Truppen auf 0 oder ein Feld, das vorher noch Werte hatte, wird nicht gespeichert. Der letzte Spielstand ohne Fehler bleibt unverändert.\n" +
                    "• Beim Laden stehen die Werte kurz auf 0, dann erscheint kein Hinweis. Bleiben sie auf 0, nennt ein Hinweis die Karten und umrandet ihre Felder rot.\n" +
                    "• Zum Laden des letzten Spielstands ohne Fehler: im Pausemenü (Esc) \"Speichern und beenden\", im Hauptmenü \"Fortsetzen\". Der Spielstand wird dabei nicht überschrieben.\n" +
                    "• Quests, die die Mod Parallele Runs speichert, sind genauso geschützt. Eine Quest lädst du auf der Questkarte unter \"Laufende Quests\".\n" +
                    "• Der verhinderte Stand liegt zur Sicherheit im Unterordner Blockiert neben dem Spielstand, die fünf neuesten bleiben erhalten.\n" +
                    "• An Werten, Karten und Kämpfen ändert die Mod nichts.\n" +
                    "• Ergänzt die Spielstand-Sicherung, die ältere Stände aufbewahrt.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.schutz.cfg.")
            },
            {
                "NineKingsSicherung", new ModBeschreibung(
                    "Spielstand-Sicherung",
                    "Sichert deinen Spielstand automatisch bei jedem Spielstart und jeder Speicherung, " +
                    "damit ein verlorener oder kaputter Lauf nicht alles kostet.\n\n" +
                    "Von jedem laufenden Run bleiben die Sicherungen der fünf neuesten Jahre erhalten, auch von geparkten Runs. " +
                    "Im Tab \"Spielstände\" kannst du sie wiederherstellen.",
                    "Sichert deinen Spielstand automatisch, damit ein verlorener oder zurückgesetzter Lauf nicht alles kostet.\n\n" +
                    "• Bei jedem Spielstart und jeder Speicherung kopiert die Mod den Spielstand in einen eigenen Ordner mit Datum, Uhrzeit und Welle.\n" +
                    "• Ort: der Ordner Sicherungen im genutzten Spielstand-Ordner, normalerweise C:\\Users\\<Name>\\AppData\\LocalLow\\SadSocket\\9Kings\\Sicherungen.\n" +
                    "• Von jedem laufenden Run bleiben die Sicherungen der fünf neuesten Jahre erhalten, je Jahr höchstens drei. Ältere werden automatisch entfernt.\n" +
                    "• Speicherungen, die sich nur in der Spielzeit unterscheiden (z.B. reines Neuladen), verdrängen keine ältere Sicherung.\n" +
                    "• Stände, in denen die Truppenwerte auf 0 stehen, werden als defekt markiert. Sie zählen nicht mit und verdrängen keine gesunde Sicherung.\n" +
                    "• Quests und Mehrspieler-Matches werden nicht gesichert.\n" +
                    "• Wiederherstellen: im Launcher im Tab \"Spielstände\".\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.sicherung.cfg (z.B. aus wie vielen Jahren Sicherungen behalten werden).")
            },
            {
                "NineKingsSpeedMod", new ModBeschreibung(
                    "Speed-Mod",
                    "Drei eigene Tempo-Reihen unter den Tempo-Knöpfen oben rechts, je 1x bis 50x: Effekttempo (Effekte vor dem Kampf, bis die Truppen aufgestellt sind), Kampftempo (der Kampf selbst) und Sonstiges Spiel (alles außerhalb von Effekten und Kampf).\n\n" +
                    "Das Tempo multipliziert die Einstellung des Spiels. Tasten: F6 Effekte, F7 Kampf, F1 sonstiges Spiel, Shift = langsamer, F8 zurück auf 1x, F9 Konfig neu einlesen.",
                    "Drei Tempo-Reihen direkt im Spiel unter den Tempo-Knöpfen oben rechts:\n" +
                    "Effekttempo 1x 2x 3x 5x 10x 15x 20x 30x 50x\n" +
                    "Kampftempo 1x 2x 3x 5x 10x 15x 20x 30x 50x\n" +
                    "Sonstiges Spiel 1x 2x 3x 5x 10x 15x 20x 30x 50x\n\n" +
                    "• Effekttempo wirkt ab dem Moment, in dem vor dem Kampf Effekte angewendet werden, bis die Truppen ihre Position eingenommen haben.\n" +
                    "• Kampftempo wirkt nur, während der Kampf stattfindet.\n" +
                    "• Sonstiges Spiel wirkt nur, wenn gerade keine Effekte angewendet werden und kein Kampf stattfindet.\n" +
                    "• Der Titel der Reihe, die gerade wirkt, leuchtet. Fährst du mit der Maus darauf, erscheint eine kurze Erklärung.\n" +
                    "• Die Mod multipliziert das Tempo des Spiels: Steht das Spiel auf \"Schnell\" und die Mod auf 5x, läuft es 5x so schnell wie \"Schnell\". Pause bleibt Pause.\n" +
                    "• Kampf langsamer bremst den Kampf in denselben Stufen: –2x ist halbes Tempo.\n" +
                    "• Tasten: F6 Effekttempo, F7 Kampftempo, F1 Sonstiges Spiel eine Stufe hoch, mit Shift jeweils runter, F8 alle auf die erste Stufe, F9 Konfig neu einlesen.\n" +
                    "• Sehr hohe Stufen können ruckeliger aussehen. Insgesamt ist das Tempo auf 100x begrenzt.\n" +
                    "• Schalter Kampf überspringen: berechnet den Kampf ganz normal, aber so schnell wie möglich. Danach steht oben kurz, wie er ausging.\n" +
                    "• Kampf pausieren: hält den Kampf per Knopf (oder Taste Pause) an oder auf Wunsch jeden Kampf vor Beginn oder nach 1 oder 2 Sekunden Kampfzeit, z.B. um die Truppenstärken zu vergleichen.\n" +
                    "• Darunter die Zeile SCHRIFT mit A- und A+: macht die Schrift der Tempo-Knöpfe kleiner oder größer.\n\n" +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.speedmod.cfg (eigene Stufen, Beschriftung, Größe, Position, Tasten).")
            },
            {
                "NineKingsStatistik", new ModBeschreibung(
                    "Statistik",
                    "Knopf \"Statistik\" im Hauptmenü, im Pause-Menü und am Ende eines Durchgangs (oder F4). Zeigt für jeden der neun Könige Stufe, höchsten Sieg, " +
                    "Durchgänge, meiste Jahre, freigeschaltete Fähigkeiten und Spielzeit. Dazu eine Rangliste der Könige und eine Seite für den Joker (Tab).\n\n" +
                    "Totenkopf (T) markiert die drei schwächsten Könige, Sanduhr (Z) die drei mit der wenigsten Spielzeit. F wechselt die Sieg-Farben.",
                    "Fügt dem Hauptmenü (über \"Beenden\"), während eines Durchgangs dem Pause-Menü und der Auswahl am Ende eines Durchgangs einen Knopf Statistik hinzu. " +
                    "Er öffnet eine Seite mit einer Karte für jeden der neun Könige:\n\n" +
                    "• Stufe des Königs mit Balken im Vergleich zum stärksten König und den XP bis zur nächsten Stufe.\n" +
                    "• Höchster Sieg mit Schwierigkeitsgrad und den meisten Jahren auf genau diesem Grad, dazu 25 nummerierte Vierecke für alle Grade.\n" +
                    "• Durchgänge, meiste Jahre in einem beendeten Durchgang mit Schwierigkeitsgrad, eigene freigeschaltete Fähigkeiten und Spielzeit.\n" +
                    "• Oben eine Gesamtzeile mit Durchgängen, Spielzeit, Königen mit Sieg, universellen Fähigkeiten und Regenbogenfähigkeiten.\n" +
                    "• Rangliste (Taste Tab): Könige nach höchstem gewonnenem Schwierigkeitsgrad, höchstem Jahr (erst nach dessen Grad, dann nach der Zahl), Spielzeit und Stufe, dazu Gegner, Schaden, Gold und meistgespielte Karte.\n" +
                    "• Joker (noch einmal Tab): eigene Karte und die Rangliste mit ihm als zehntem Teilnehmer.\n" +
                    "• Markierungen: Totenkopf (Taste T) für die drei schwächsten Könige, Sanduhr (Taste Z) für die drei mit der wenigsten Spielzeit. " +
                    "Größe und Farbe zeigen den Platz (rot, gelb, grün).\n" +
                    "• Sieg-Farben (Taste F): Gruppen, Einfarbig oder Verlauf.\n" +
                    "• Öffnen und Schließen mit F4, Schließen auch mit Esc, Zurück oder Klick daneben.\n" +
                    "• Schrift: passend zur Bildschirmauflösung und gestochen scharf. Rechts unten machen A– und A+ sie kleiner oder größer.\n\n" +
                    "Jahre, Gegner, Schaden, Gold und Karten zählt die Mod erst ab ihrer Installation selbst mit, Jahre erst am Ende eines Durchgangs. Alle anderen Werte kommen aus deinem Spielstand. " +
                    "Einstellungen: BepInEx\\config\\nils.ninekings.statistik.cfg.")
            },
        };
    }
}
