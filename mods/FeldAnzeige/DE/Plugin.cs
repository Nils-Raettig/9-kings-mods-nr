using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Core.Kingdoms;
using Core.UI;
using GameplayInterface;
using UnityEngine;

namespace NineKingsFeldAnzeige;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "nils.ninekings.feldanzeige";
    public const string Name = "9 Kings Feldanzeige";
    public const string Version = "3.81.0";

    internal static ManualLogSource Logger;
    internal static FieldSettings Settings;

    public override void Load()
    {
        Logger = Log;
        Settings = new FieldSettings(Config);
        PercentMode.Init(Guid);
        SchadenZaehler.Patchen(Guid);
        Truppenzahl.Patchen(Guid);
        Wirkungszaehler.Patchen(Guid);
        Turmheilung.Patchen(Guid);
        KampfPhase.Patchen(Guid);
        Feldueberblick.Patchen(Guid);
        Verlassen.Patchen(Guid);
        AddComponent<FieldLevelBadges>();
        Log.LogInfo($"{Name} {Version} geladen. Ein/Aus: {Settings.ToggleKey.Value}, Prozent: {Settings.PercentKey.Value}");
    }
}

public enum TypeColorMode
{
    Aus,
    Variante1,
    Variante2,
    Variante3
}

public enum MarkingMode
{
    WieBisher,
    Immer,
    Aus
}

public enum HoverMode
{
    Ueberdeckt,
    Nachbarn,
    Feld,
    Alle,
    Aus
}

public enum Position
{
    Oben,
    Mitte,
    Unten
}

/// <summary>Alle Einstellungen aus BepInEx\config\nils.ninekings.feldanzeige.cfg</summary>
internal class FieldSettings
{
    private readonly ConfigFile _config;

    public ConfigEntry<KeyCode> ToggleKey;
    public ConfigEntry<KeyCode> ReloadKey;
    public ConfigEntry<KeyCode> PercentKey;
    public ConfigEntry<bool> PercentOnStart;
    public ConfigEntry<bool> FormatNumbers;
    public ConfigEntry<bool> ShowBuildingValues;
    public ConfigEntry<bool> VisibleOnStart;
    public ConfigEntry<bool> ShowInCombat;
    public ConfigEntry<bool> EnemyPreview, OwnPreview, VictoryInfo, BattleInfo, ButtonHints, Comparison, CountReach, CountArea, CountWaste, Learn, BattleRecord;
    public ConfigEntry<float> EnemyPreviewX, EnemyPreviewY;
    public const float EnemyPreviewYDefault = 0.83f;
    public ConfigEntry<bool> ShowInTerrainView;
    public ConfigEntry<bool> MarkBlocked;
    public ConfigEntry<bool> MarkDrag;
    public ConfigEntry<string> ColorDragOk, ColorDragRaise;
    public ConfigEntry<string> ColorBlocked;
    public ConfigEntry<bool> MarkExpansion;
    public ConfigEntry<string> ColorExpansion;
    public ConfigEntry<bool> OverviewButton; // Augensymbol im Erweiterungsmodus
    public ConfigEntry<string> ColorUsed;
    public ConfigEntry<bool> MarkFree, MarkInTerrainView, MarkSame;
    public ConfigEntry<TypeColorMode> TypeColorModeCfg;
    /// <summary>Farben nach Kartenart: je Variante Truppe, Turm, Gebäude, Basis, Zauber. Innerhalb einer Variante so verschieden wie möglich.</summary>
    private static readonly string[][] TypePalettes =
    {
        new[] { "#FF8000", "#0080FF", "#FFFF00", "#00FFFF", "#FF0080" },
        new[] { "#FF3333", "#00AAFF", "#00FF00", "#FFBB33", "#DD33FF" },
        new[] { "#00FF00", "#FF33FF", "#FF8000", "#FFFFFF", "#3399FF" },
    };
    private static readonly string[] TypeKeys = { "Truppe", "Turm", "Gebaeude", "Basis", "Zauber" };
    public readonly ConfigEntry<string>[][] TypePalette = new ConfigEntry<string>[TypePalettes.Length][];
    public ConfigEntry<string> ColorSame;
    private const string SameGreen = "#00FF2A";
    public ConfigEntry<bool> MarkBlessing;
    public ConfigEntry<string> ColorBlessing;
    public ConfigEntry<MarkingMode> Marking;
    public ConfigEntry<string> ColorFree;
    public ConfigEntry<bool> ShowText;
    public ConfigEntry<bool> ShowName;
    public ConfigEntry<bool> ShowButton;
    public ConfigEntry<bool> AutoScale;
    public ConfigEntry<float> MaxWidth;
    public ConfigEntry<float> OffsetX, OffsetY, IsoOffsetX, IsoOffsetY;

    // Jede Ansicht hat ihre eigene Lage: Was flach passt, verschiebt die isometrischen Felder von der Kante weg.
    public ConfigEntry<float> ActiveOffsetX => Isometric.Value ? IsoOffsetX : OffsetX;
    public ConfigEntry<float> ActiveOffsetY => Isometric.Value ? IsoOffsetY : OffsetY;

    public ConfigEntry<float> TextScale;
    public ConfigEntry<float> ButtonX;
    public ConfigEntry<float> ButtonY;
    public ConfigEntry<string> FontName;
    public ConfigEntry<bool> ShowType;
    public ConfigEntry<bool> ShowTroops;
    public ConfigEntry<bool> ProgressBonus;
    public ConfigEntry<bool> HideInMenus;
    public ConfigEntry<HoverMode> HideOnHover;
    public ConfigEntry<string> IgnoredMenus;
    public ConfigEntry<Position> Place;
    public ConfigEntry<float> Scale;
    public ConfigEntry<int> MaxPips, HighLimitFrom;
    public ConfigEntry<string> ColorLow, ColorMid, ColorTop, ColorOver, ColorHigh; // Sternenfeld je nach erreichter Stufe
    public ConfigEntry<bool> ShowLabels, ShowStars, Isometric;

    public FieldSettings(ConfigFile config)
    {
        _config = config;

        ToggleKey = config.Bind("1 - Tasten", "Taste", KeyCode.F10,
            "Blendet die Stufenanzeigen an den Feldern ein oder aus.");
        ReloadKey = config.Bind("1 - Tasten", "KonfigNeuLadenTaste", KeyCode.F11,
            "Liest diese Datei neu ein, ohne das Spiel neu zu starten.");
        PercentKey = config.Bind("1 - Tasten", "ProzentTaste", KeyCode.F2,
            "Schaltet die Schadenszahl auf den Feldern und die Werte im Maus-Over-Fenster auf Prozent um (100 % = bestes Feld in dieser Disziplin) und zurück. Shift+Taste schreibt die Höchstwerte aller Felder ins Log.");
        PercentOnStart = config.Bind("5 - Prozent", "ProzentAn", false,
            "true = Werte werden in Prozent vom besten Feld angezeigt. Wird beim Umschalten im Spiel automatisch gespeichert.");
        FormatNumbers = config.Bind("5 - Prozent", "ZahlenLesbar", true,
            "true = die Schadenszahl auf den Feldern und die Werte im Maus-Over-Fenster (ab 1.000) werden lesbar geschrieben: 1.450.000 statt 1450000, 89.187,1 statt 89187,1, 40,1 Mio statt 4,01E+7, 2,15 Mrd statt 2,15E+9 (gilt, solange die Prozentanzeige aus ist).");

        VisibleOnStart = config.Bind("2 - Anzeige", "BeimStartSichtbar", true,
            "true = die Anzeigen sind nach dem Spielstart sofort sichtbar.");
        ShowInCombat = config.Bind("2 - Anzeige", "ImKampfSichtbar", false,
            "true = die Anzeigen bleiben rund um den Kampf sichtbar. false = sie sind vom Anwenden der Effekte vor dem Kampf bis zur Kartenauswahl (oder zum Sieges- bzw. Niederlagenbildschirm) ausgeblendet und danach wieder da.");
        EnemyPreview = config.Bind("2 - Anzeige", "GegnerVorKampfAnzeigen", true,
            "true = vor dem Kampf zeigt eine Tafel rechts den gegnerischen König, die Zahl seiner Truppen sowie Leben und Schaden der stärksten Einheit und aller Truppen zusammen. Im Spiel umschaltbar mit dem Knopf \"Gegner-Info\".");
        EnemyPreviewX = config.Bind("2 - Anzeige", "GegnerVorKampfX", 0.988f,
            "Rechter Rand der Tafel mit den Gegnern vor dem Kampf (0 = links, 1 = rechts).");
        EnemyPreviewY = config.Bind("2 - Anzeige", "GegnerVorKampfY", EnemyPreviewYDefault,
            "Unterer Rand der Tafeln vor dem Kampf (0 = oben, 1 = unten). Mit dem Standardwert 0.83 stehen sie ganz unten rechts und weichen nur dem Bild des Königs und den Handkarten auf diese Höhe aus. Jeder andere Wert gilt fest.");
        if (Mathf.Abs(EnemyPreviewY.Value - 0.765f) < 0.0005f) EnemyPreviewY.Value = EnemyPreviewYDefault; // Standard bis 3.49.0 lag höher
        OwnPreview = config.Bind("2 - Anzeige", "EigeneArmeeVorKampfAnzeigen", true,
            "true = vor dem Kampf zeigt eine zweite Tafel dieselben Angaben für die eigene Armee: König, Zahl der Truppen sowie Leben und Schaden der stärksten Einheit und aller Truppen zusammen. Im Spiel umschaltbar mit dem Knopf \"Armee-Info\".");
        VictoryInfo = config.Bind("2 - Anzeige", "SiegInfoAnzeigen", true,
            "true = zwischen den Kämpfen steht oben rechts ein Hinweis, sobald gegnerische Truppen bei Truppengröße, maximalem Schaden und maximaler Gesundheit nicht mehr stärker werden (nur Einzelspieler). Im Spiel umschaltbar mit dem Knopf \"Sieg-Info\".");
        CountReach = config.Bind("2 - Anzeige", "ReichweiteEinrechnen", true,
            "true = die geschätzte Gesamtstärke berücksichtigt, wie weit Einheiten treffen, wie lange sie zum Gegner laufen und dass Adrenalin sie im Kampf schneller macht. false = sie tut so, als griffen alle von Beginn an an (wie bis 3.68.0).");
        CountArea = config.Bind("2 - Anzeige", "FlaecheUndVerstaerkungEinrechnen", true,
            "true = die geschätzte Gesamtstärke berücksichtigt auch, wie viele Einheiten ein Flächenangriff trifft (Boss, Balliste, Bomber usw., geschätzt aus der Aufstellung) und dass Warper im Kampf laufend neue Einheiten rufen. Braucht ReichweiteEinrechnen. false = Schätzung wie in 3.69.0.");
        CountWaste = config.Bind("2 - Anzeige", "VergeudeteAngriffeEinrechnen", true,
            "true = die geschätzte Gesamtstärke berücksichtigt auch, dass viele Einheiten zugleich dasselbe Ziel angreifen und ein Teil der Angriffe deshalb verfällt (angepasst an protokollierte Kämpfe). Braucht FlaecheUndVerstaerkungEinrechnen. false = Schätzung wie in 3.73.0.");
        Learn = config.Bind("2 - Anzeige", "AusKaempfenLernen", true,
            "true = die Mod wertet jeden Kampf aus und passt die geschätzte Gesamtstärke damit immer genauer an, getrennt nach eigenem König und Gegner. Die Kämpfe stehen in BepInEx\\Kampfwissen.csv, die Übersicht in BepInEx\\Kampfauswertung.csv. Braucht VergeudeteAngriffeEinrechnen. false = Schätzung ohne Gelerntes.");
        BattleRecord = config.Bind("2 - Anzeige", "KampfProtokoll", true,
            "true = nach jedem Kampf kommt eine Zeile in BepInEx\\Kampfprotokoll.csv: geschätzte Stärke, Werte beider Armeen, Ausgang, Dauer und Überlebende. Dazu kommt in BepInEx\\Kampfverlauf.csv für jede Sekunde des Kampfs eine Zeile, was beide Armeen gerade tun.");
        BattleInfo = config.Bind("2 - Anzeige", "KampfInfoAnzeigen", true,
            "true = im Kampf stehen unter den beiden Balken laufend das verbleibende Leben und der Schaden beider Armeen, bei der eigenen mit geschätzter Gesamtstärke (Truppen, Türme und Basis) und Vergleich zum Gegner. false = die Mod zählt im Kampf nicht mit und braucht dafür keine Rechenzeit. Im Spiel umschaltbar mit dem Knopf \"Live Kampf-Info\", auch im Kampf.");
        Comparison = config.Bind("2 - Anzeige", "VergleichAnzeigen", false,
            "true = auf jedem Feld mit Gesundheit oder Schaden steht unter der Schadenszahl des Spiels, wie viel Prozent vom stärksten Feld es dabei erreicht (100 % = stärkstes Feld, Werte zählen bis zur Grenze des Spiels von 1 Mrd). Im Spiel umschaltbar mit dem Knopf \"Vergleich Gesundheit und Schaden\".");
        ButtonHints = config.Bind("2 - Anzeige", "KnopfBeschreibungenAnzeigen", true,
            "true = steht die Maus auf einem Knopf dieser Mod, erklärt ein kurzer Text seine Wirkung. Im Spiel umschaltbar mit dem Knopf \"Maus-Over-Beschreibung\".");
        ShowInTerrainView = config.Bind("2 - Anzeige", "BeiAugenansichtSichtbar", true,
            "true = die Anzeigen sind bei der Kartenauswahl zu sehen, wenn man über das Augensymbol auf die eigenen Felder schaut.");
        MarkBlocked = config.Bind("2 - Anzeige", "NichtBelegbarMarkieren", true,
            "true = solange eine Karte mit gedrückter linker Maustaste gezogen wird, sind die noch nicht freigeschalteten Felder rot unterlegt.");
        MarkExpansion = config.Bind("2 - Anzeige", "ErweiterungMarkieren", true,
            "true = im Erweiterungsmodus (neue Felder freischalten) sind die noch nicht freigeschalteten Felder blau unterlegt.");
        HideOnHover = config.Bind("2 - Anzeige", "BeiMausAusblenden", HoverMode.Ueberdeckt,
            "Was ausgeblendet wird, solange die Maus über einem Feld steht und das Spiel dort seine eigene Info zeigt: Ueberdeckt = genau die Anzeigen, die das Info-Fenster des Spiels überlagern würden (lässt sich das Fenster nicht finden, alle), Nachbarn = dieses Feld und alle angrenzenden Felder (auch schräg), Feld = nur dieses Feld, Alle = alle Anzeigen, Aus = nichts ausblenden.");
        HideInMenus = config.Bind("2 - Anzeige", "InMenuesAusblenden", true,
            "true = die Anzeigen verschwinden, solange ein Spielmenü offen ist (Belohnungsauswahl, Händler, Erlasse, Diplomat, Prophet, Jahresübersicht, Pausemenü, Kompendium, Spielende usw.).");
        IgnoredMenus = config.Bind("2 - Anzeige", "MenuesIgnorieren", "",
            "Namen von Menüs (durch Komma getrennt), bei denen die Anzeigen trotzdem sichtbar bleiben sollen. Welches Menü die Anzeigen gerade ausblendet, steht in BepInEx\\LogOutput.log, z.B. 'Feldanzeige ausgeblendet: Shop'. Shift+Taste schreibt den Zustand aller Menüs ins Log. Mögliche Namen: ShowingUI, ShowingSingleUI, Shop, Merchant, Policy, Diplomat, Prophet, YearShowcase, Cataclysm, EndUI, Stats, PauseMenu.");
        ShowButton = config.Bind("4 - Schaltfläche", "SchaltflaecheAnzeigen", true,
            "true = im Spiel gibt es eine Schaltfläche, mit der sich die Anzeige ein- und ausschalten lässt (wie F10).");
        ButtonX = config.Bind("4 - Schaltfläche", "PositionX", 0.012f,
            "Abstand der Schaltfläche vom linken Rand, als Anteil der Bildschirmbreite (0 = ganz links, 1 = ganz rechts). Stehen dort Erlasse des Spiels, rücken die Knöpfe rechts daneben.");
        ButtonY = config.Bind("4 - Schaltfläche", "PositionY", 0.36f,
            "Abstand der Schaltfläche vom oberen Rand, als Anteil der Bildschirmhöhe (0 = ganz oben, 1 = ganz unten). Standard: unter den runden Knöpfen links.");
        FontName = config.Bind("2 - Anzeige", "Schriftart", "",
            "Leer = automatisch die Schrift des Spiels verwenden. Sonst ein Teil des Schriftnamens (die verfügbaren Namen stehen nach dem Start im Log).");
        ShowLabels = config.Bind("2 - Anzeige", "NamensfeldAnzeigen", true,
            "true = das Feld mit Name und Art der Karte ist zu sehen. Im Spiel umschaltbar mit dem Knopf \"Name/Typ\". Welche der beiden Angaben darin stehen, legen NameAnzeigen und ArtAnzeigen fest.");
        ShowStars = config.Bind("2 - Anzeige", "SternenfeldAnzeigen", true,
            "true = das Sternenfeld mit der Stufe der Karte (und der Einheitenzahl) ist zu sehen. Im Spiel umschaltbar mit dem Knopf \"Stufen\".");
        Isometric = config.Bind("2 - Anzeige", "IsometrischeAnsicht", false,
            "true = isometrische Ansicht: Name und Art stehen schräg an der linken, die Sterne an der rechten Kante des Feldes, passend zur Perspektive des Spiels. false = flache Ansicht. Größe und Position gelten für beide Ansichten, die Lage merkt sich jede Ansicht für sich. Im Spiel umschaltbar mit dem Knopf \"Iso-Ansicht\".");
        ShowName = config.Bind("2 - Anzeige", "NameAnzeigen", true,
            "true = über den Sternen steht der Name der Karte (in der Spielsprache).");
        ShowType = config.Bind("2 - Anzeige", "ArtAnzeigen", true,
            "true = über den Sternen steht die Art der Karte (Gebäude, Truppe usw.).");
        ShowText = config.Bind("2 - Anzeige", "ZahlAnzeigen", true,
            "true = neben den Sternen steht zusätzlich die Zahl, z.B. 3/5.");
        ProgressBonus = config.Bind("2 - Anzeige", "ZusatzstufenBeachten", true,
            "true = hat man im Spiel den Erlass, durch den die Karten des eigenen Königs eine Stufe höher aufsteigen können, zeigt die Anzeige für diese Karten entsprechend mehr Sterne (z.B. 4 statt 3).");
        ShowTroops = config.Bind("2 - Anzeige", "EinheitenAnzeigen", true,
            "true = bei Truppenfeldern steht hinter der Stufe die Anzahl der Einheiten, z.B. '3/5  ×12'. Gebäude und Burg haben keine Einheitenzahl.");
        Place = config.Bind("2 - Anzeige", "Position", Position.Unten,
            "Wo auf dem Feld die Anzeige sitzt: Oben, Mitte oder Unten.");
        Scale = config.Bind("2 - Anzeige", "Groesse", 1f,
            "Größenfaktor für Sterne, Balken und die Zahl daneben (z.B. 0.8 oder 1.5). Im Spiel einstellbar mit - und + in der Zeile \"Sterne\". Wie breit die Anzeige höchstens werden darf, legt MaxBreite fest.");
        AutoScale = config.Bind("2 - Anzeige", "AnAufloesungAnpassen", true,
            "true = die Anzeige wächst mit der Bildschirmauflösung mit (Bezug: 1080 Pixel Höhe), z.B. auf 1440p um ein Drittel größer. Groesse wirkt zusätzlich.");
        TextScale = config.Bind("2 - Anzeige", "SchriftGroesse", 1f,
            "Größenfaktor für die Schrift über den Sternen (Name, Art), unabhängig von den Sternen. Im Spiel einstellbar mit - und + in der Zeile \"Schrift\".");
        OffsetX = config.Bind("2 - Anzeige", "VerschiebungX", 0f,
            "Verschiebt die Anzeigen auf den Feldern nach rechts (positiv) oder links (negativ), als Anteil der Feldbreite (z.B. 0.04). Im Spiel einstellbar mit den Pfeilknöpfen in der Zeile \"Lage\".");
        OffsetY = config.Bind("2 - Anzeige", "VerschiebungY", 0f,
            "Verschiebt die Anzeigen auf den Feldern nach unten (positiv) oder oben (negativ), als Anteil der Feldhöhe (z.B. 0.04). Im Spiel einstellbar mit den Pfeilknöpfen in der Zeile \"Lage\".");
        IsoOffsetX = config.Bind("2 - Anzeige", "VerschiebungIsoX", 0f,
            "Wie VerschiebungX, aber für die isometrische Ansicht. Jede Ansicht merkt sich ihre eigene Lage.");
        IsoOffsetY = config.Bind("2 - Anzeige", "VerschiebungIsoY", 0f,
            "Wie VerschiebungY, aber für die isometrische Ansicht.");
        MaxWidth = config.Bind("2 - Anzeige", "MaxBreite", 2f,
            "Wie breit die Anzeige höchstens sein darf, als Vielfaches der Feldbreite (1 = nie breiter als das Feld). Größere Werte lassen größere Anzeigen zu, die dann über Nachbarfelder ragen können.");
        MaxPips = config.Bind("2 - Anzeige", "MaxSterne", 10,
            "Bis zu dieser Maximalstufe wird die Stufe als Reihe von Sternen gezeigt. Darüber (und bei Karten ohne Stufengrenze) wird ein Balken gezeigt.");

        ColorLow = config.Bind("3 - Farben", "StufeNiedrig", "#FF2A2A",
            "Farbe des Sternenfelds, solange weniger als die Hälfte der Höchststufe erreicht ist (HTML-Farbcode).");
        ColorMid = config.Bind("3 - Farben", "StufeMittel", "#FFE600",
            "Farbe des Sternenfelds ab der Hälfte der Höchststufe.");
        ColorTop = config.Bind("3 - Farben", "StufeMaximal", "#1EFF3C",
            "Farbe des Sternenfelds, wenn die Höchststufe erreicht ist.");
        ColorOver = config.Bind("3 - Farben", "StufeUeberMaximum", "#3F8CFF",
            "Farbe des Sternenfelds, wenn die Stufe über der Höchststufe liegt, z.B. durch eine Chaos-Wildcard. Hat Vorrang vor StufeHoheGrenze.");
        ColorHigh = config.Bind("3 - Farben", "StufeHoheGrenze", "#19E3DC",
            "Farbe des Sternenfelds bei Karten, die besonders hoch aufsteigen können (siehe HoheGrenzeAb) oder keine Stufengrenze haben.");
        HighLimitFrom = config.Bind("2 - Anzeige", "HoheGrenzeAb", 11,
            "Ab dieser Höchststufe gilt eine Karte als besonders hoch aufstiegsfähig (z.B. 99) und ihr Sternenfeld bekommt die Farbe StufeHoheGrenze. Karten ohne Stufengrenze zählen immer dazu.");
        ColorBlocked = config.Bind("3 - Farben", "NichtBelegbar", "#E03131",
            "Farbe der roten Unterlegung für noch nicht freigeschaltete Felder beim Ziehen einer Karte.");
        OverviewButton = config.Bind("2 - Anzeige", "AugensymbolBeimErweitern", true,
            "true = im Erweiterungsmodus (neue Felder freischalten) gibt es unten in der Mitte ein Augensymbol. Ein Klick darauf zeigt die normale Feldansicht und markiert belegte, freie und gesperrte Felder, ein weiterer Klick führt zurück zum Freischalten.");
        ColorUsed = config.Bind("3 - Farben", "Belegt", "#F2B705",
            "Farbe der Unterlegung für belegte Felder, wenn man im Erweiterungsmodus auf das Augensymbol klickt.");
        ColorExpansion = config.Bind("3 - Farben", "Erweiterung", "#2F7DE1",
            "Farbe der blauen Unterlegung für noch nicht freigeschaltete Felder im Erweiterungsmodus.");
        Marking = config.Bind("2 - Anzeige", "Feldmarkierungen", MarkingMode.Immer,
            "Rote (gesperrte) und blaue (freie) Feldmarkierungen: WieBisher = beim Ziehen einer Karte, in der Augenansicht und im Erweiterungsmodus; Immer = dauerhaft; Aus = nie. Im Spiel umschaltbar mit dem Knopf \"Felder\".");
        MarkInTerrainView = config.Bind("2 - Anzeige", "BeiAugenansichtMarkieren", true,
            "true = schaut man bei der Kartenauswahl über das Augensymbol auf die eigenen Felder, sind wie beim Ziehen einer Karte die noch nicht freigeschalteten Felder rot und die freien Felder blau unterlegt.");
        MarkSame = config.Bind("2 - Anzeige", "GleicheKarteMarkieren", true,
            "true = solange eine Karte gezogen wird oder die Maus über einem Feld oder einer Handkarte steht, sind die (anderen) Felder grün unterlegt, auf denen eine identische Karte liegt.");
        // Bis 3.80.0 gab es die Markierung nur für Wildcards: den alten Eintrag entfernen
        config.Remove(config.Bind("2 - Anzeige", "WildcardMarkieren", true, "").Definition);
        MarkDrag = config.Bind("2 - Anzeige", "BeimZiehenMarkieren", true,
            "true = solange eine Karte mit der linken Maustaste gezogen wird, ist jedes Feld markiert: rot = die Karte lässt sich dort nicht anwenden, grün = sie lässt sich dort anwenden, hellblau = das Feld steigt dadurch eine Stufe auf. Gilt unabhängig vom Knopf \"Felder\". false = beim Ziehen gelten nur Feldmarkierungen und GleicheKarteMarkieren.");
        ColorDragOk = config.Bind("3 - Farben", "ZiehenAnwendbar", SameGreen,
            "Farbe beim Ziehen für Felder, auf die sich die Karte anwenden lässt. Für die übrigen Felder gilt NichtBelegbar.");
        ColorDragRaise = config.Bind("3 - Farben", "ZiehenAufstieg", "#5CC8FF",
            "Farbe beim Ziehen für Felder, die durch die Karte in der Stufe steigen.");
        ColorSame = config.Bind("3 - Farben", "GleicheKarte", SameGreen,
            "Farbe der grünen Unterlegung für Felder mit identischer Karte beim Ziehen und beim Mausover.");
        // Bis 3.36.0 war das Grün blasser. Wer die Farbe nicht selbst geändert hat, bekommt das neue.
        if (string.Equals(ColorSame.Value?.Trim(), "#3FD467", StringComparison.OrdinalIgnoreCase)) ColorSame.Value = SameGreen;
        ShowBuildingValues = config.Bind("2 - Anzeige", "GebaeudewerteAnzeigen", true,
            "true = steht die Maus über einem Feld, zu dem das Spiel einen Wert mitführt, erscheint er am Info-Fenster: gefallene Verbündete (Dämonenaltar), dauerhaft verlorene Einheiten (Zikkurat), Champion (Große Halle). Bei Unterstützungsgebäuden steht dort immer, welchen Effekt sie zurzeit anwenden, wie oft und auf wie vielen Feldern, und was sie bisher bewirkt haben (von der Mod mitgezählt, auch solange die Anzeige aus ist). Im Spiel umschaltbar mit dem Knopf \"Maus-Info\".");
        MarkBlessing = config.Bind("2 - Anzeige", "SegenMarkieren", true,
            "true = nach der Wahl eines Segens ist alles, was er betrifft, türkis hervorgehoben, bis er eintrifft: Felder, die Goldanzeige, der Brunnen oder die Handkarten. Unabhängig vom Knopf \"Felder\".");
        ColorBlessing = config.Bind("3 - Farben", "Segen", "#19E6D2",
            "Farbe der Hervorhebung für alles, was ein ausstehender Segen betrifft.");
        MarkFree = config.Bind("2 - Anzeige", "FreieFelderMarkieren", true,
            "true = solange eine Karte gezogen wird, sind die freigeschalteten, noch leeren Felder blau unterlegt.");
        // Bis 3.79.0 hieß die Einstellung FarbenNachTyp (Aus, An, Alternativ): die bisherige Wahl übernehmen, den alten Eintrag entfernen
        var oldMode = config.Bind("2 - Anzeige", "FarbenNachTyp", "An", "");
        var startMode = oldMode.Value switch { "Aus" => TypeColorMode.Aus, "Alternativ" => TypeColorMode.Variante2, _ => TypeColorMode.Variante1 };
        config.Remove(oldMode.Definition);
        TypeColorModeCfg = config.Bind("2 - Anzeige", "Typfarben", startMode,
            "Farben nach Kartenart im Feld mit Name und Art: Aus = Standardfarben; Variante1 = Truppe orange, Turm blau, Gebäude gelb, Basis türkis, Zauber pink; Variante2 = Truppe rot, Turm hellblau, Gebäude grün, Basis goldgelb, Zauber violett; Variante3 = Truppe grün, Turm magenta, Gebäude orange, Basis weiß, Zauber blau. Im Spiel umschaltbar mit dem Knopf \"Farben nach Typ\".");
        for (int v = 0; v < TypePalettes.Length; v++)
        {
            TypePalette[v] = new ConfigEntry<string>[TypeKeys.Length];
            for (int k = 0; k < TypeKeys.Length; k++)
                TypePalette[v][k] = config.Bind("3 - Farben", $"Variante{v + 1}{TypeKeys[k]}", TypePalettes[v][k],
                    $"Farbe in Variante #{v + 1} (Truppe, Turm, Gebäude, Basis, Zauber je nach Name der Einstellung).");
        }
        ColorFree = config.Bind("3 - Farben", "FreiesFeld", "#2F7DE1",
            "Farbe der blauen Unterlegung für freie Felder beim Ziehen einer Karte.");
    }

    public void Reload() => _config.Reload();

    public static Color ParseColor(string html, Color fallback)
        => ColorUtility.TryParseHtmlString(html?.Trim(), out var c) ? c : fallback;
}

/// <summary>Was über ein belegtes Feld angezeigt wird.</summary>
internal class FieldBadge
{
    public KingdomArea Area;
    public int Level;
    public int MaxLevel; // 0 = keine Stufengrenze
    public Bounds WorldBounds;   // Felder bewegen sich nicht: einmal pro Auffrischung ermitteln
    public bool HasBounds;
    public Vector3 Center;
    public int Troops = -1;      // -1 = kein Truppenfeld oder unbekannt
    public string Label;         // "Name · Art" oder null
    public int Kind;             // 0 unbekannt, 1 Truppe, 2 Turm, 3 Gebäude, 4 Basis, 5 Zauber
}

/// <summary>
/// Liest viermal pro Sekunde alle belegten Felder (KingdomAreaManager.areas) aus
/// und zeichnet jedes Bild an jedes Feld eine kleine Stufenanzeige:
/// eine Reihe Sterne (gelb = erreicht, dunkel = noch offen) plus "3/5".
/// </summary>
public class FieldLevelBadges : MonoBehaviour
{
    // Bewusst schlank: Il2CppInterop meldet diese Klasse beim Spiel an und verträgt dabei
    // nicht jeden Methoden-Typ. Die ganze Logik steckt deshalb in der normalen C#-Klasse BadgeLogic.
    public FieldLevelBadges(IntPtr ptr) : base(ptr) { }

    private BadgeLogic _logic;
    private bool _updateErrorLogged;
    private bool _guiErrorLogged;

    private void Awake()
    {
        _logic = new BadgeLogic();
        Plugin.Logger.LogInfo("Feldanzeige aktiv.");
    }

    private void Update()
    {
        try { _logic?.Update(); }
        catch (Exception e)
        {
            if (!_updateErrorLogged) { _updateErrorLogged = true; Plugin.Logger.LogError("Fehler in Update: " + e); }
        }
    }

    private bool _lateErrorLogged;
    private void LateUpdate()
    {
        try
        {
            PercentMode.LateUpdate();
            _logic?.UpdateSymbols();
        }
        catch (Exception e)
        {
            if (!_lateErrorLogged) { _lateErrorLogged = true; Plugin.Logger.LogError("Fehler in LateUpdate: " + e); }
        }
    }

    private void OnGUI()
    {
        try { _logic?.OnGUI(); }
        catch (Exception e)
        {
            if (!_guiErrorLogged) { _guiErrorLogged = true; Plugin.Logger.LogError("Fehler in OnGUI: " + e); }
        }
    }
}

/// <summary>Die eigentliche Logik (normale C#-Klasse, wird nicht beim Spiel angemeldet).</summary>
internal class BadgeLogic
{

    private const float RefreshSeconds = 0.5f;
    private const float MenuSeconds = 0.15f;
    private bool _placingErrorLogged;

    private bool _visible;
    private float _nextRefresh;
    private bool _broken;
    private int _errorCount;
    private bool _combatCheckBroken;
    private bool _drawErrorLogged;

    private readonly List<FieldBadge> _badges = new();
    private readonly List<FieldBadge> _same = new();    // Felder mit identischer Karte beim Ziehen und beim Mausover (grün)
    private string _lastDragName;
    private string _dragName;                            // interner Name der gezogenen Karte, sonst null
    private readonly Gebaeudewerte _values;               // Werte des Gebäudes unter der Maus, die das Spiel mitführt
    private readonly GleicheKarte _hover = new();        // Karte unter der Maus (Feld oder Hand)
    private string SameName => _dragName ?? _hover.Name; // Felder mit dieser Karte werden grün unterlegt
    private readonly List<FieldBadge> _free = new();    // freie Felder beim Ziehen einer Karte (blau)
    private readonly List<FieldBadge> _blocked = new(); // Felder, auf die die gerade gespielte Karte nicht passt
    private readonly BlessingMarks _blessing = new();   // Ziele eines gewählten, noch nicht eingetroffenen Segens (türkis)
    private Core.Itens.CardSo _drag;                     // gezogene Karte, solange BeimZiehenMarkieren an ist, sonst null
    private bool _dragRaises;                            // sie lässt belegte Felder, auf die sie passt, aufsteigen
    private IntPtr _lastDrag;
    private readonly List<FieldBadge> _dragNo = new(), _dragOk = new(), _dragRaise = new(); // passt nicht (rot), passt (grün), Aufstieg (hellblau)
    private bool MarksActive => _markMode != 0 || SameName != null || _drag != null;
    private readonly List<FieldBadge> _used = new();    // belegte Felder im Feldüberblick (gelb)
    private bool _expansion;                             // Erweiterungsmodus ist offen
    private int _markMode;                               // 0 = keine Markierung, 1 = Karte wird gezogen (rot), 2 = Erweiterungsmodus (blau), 3 = Feldüberblick
    private float _nextPlacingCheck;
    private string _placingSource = "-";

    // Menü-Erkennung
    private bool _menuOpen;
    private float _nextMenuCheck;
    private bool _inCombat; // rund um den Kampf ausgeblendet (nur wenn ImKampfSichtbar aus ist)
    private string _lastMenu;
    private bool _menuCheckBroken;
    private string _ignoredRaw;
    private HashSet<string> _ignored = new(StringComparer.OrdinalIgnoreCase);

    private Texture2D _white;
    private Texture2D _star;        // gefüllter Stern (weiß, wird eingefärbt)
    private Texture2D _starOutline; // nur der Rand eines Sterns
    private GUIStyle _textStyle;
    private static readonly Color ButtonOn = new(0.95f, 0.76f, 0.19f), ButtonOff = new(0.45f, 0.45f, 0.45f);
    private Color _cLow, _cMid, _cTop, _cOver, _cHigh, _cBlocked, _cExpansion, _cUsed;
    private Color _markColor;

    private static FieldSettings S => Plugin.Settings;

    public BadgeLogic()
    {
        _values = new Gebaeudewerte(CardName);
        _visible = S.VisibleOnStart.Value;
        LoadColors();
        LogSizes();
    }

    private void LoadColors()
    {
        _kindPanels?.Clear();
        _levelPanels?.Clear();
        _cLow = FieldSettings.ParseColor(S.ColorLow.Value, new Color(1f, 0.16f, 0.16f));
        _cMid = FieldSettings.ParseColor(S.ColorMid.Value, new Color(1f, 0.9f, 0f));
        _cTop = FieldSettings.ParseColor(S.ColorTop.Value, new Color(0.12f, 1f, 0.24f));
        _cOver = FieldSettings.ParseColor(S.ColorOver.Value, new Color(0.25f, 0.55f, 1f));
        _cHigh = FieldSettings.ParseColor(S.ColorHigh.Value, new Color(0.10f, 0.89f, 0.86f));
        _cBlocked = FieldSettings.ParseColor(S.ColorBlocked.Value, new Color(0.88f, 0.19f, 0.19f));
        _cExpansion = FieldSettings.ParseColor(S.ColorExpansion.Value, new Color(0.18f, 0.49f, 0.88f));
        _cUsed = FieldSettings.ParseColor(S.ColorUsed.Value, new Color(0.95f, 0.72f, 0.02f));
        _cBlessing = FieldSettings.ParseColor(S.ColorBlessing.Value, new Color(0.1f, 0.9f, 0.82f));
        _cSame = FieldSettings.ParseColor(S.ColorSame.Value, new Color(0f, 1f, 0.16f));
        _cDragOk = FieldSettings.ParseColor(S.ColorDragOk.Value, new Color(0f, 1f, 0.16f));
        _cDragRaise = FieldSettings.ParseColor(S.ColorDragRaise.Value, new Color(0.36f, 0.78f, 1f));
        _cFree = FieldSettings.ParseColor(S.ColorFree.Value, new Color(0.18f, 0.49f, 0.88f));
        for (int v = 0; v < _typeColors.Length; v++)
        {
            var entries = S.TypePalette[v];
            _typeColors[v] = new Color[entries.Length];
            for (int k = 0; k < entries.Length; k++)
                _typeColors[v][k] = FieldSettings.ParseColor(entries[k].Value, FieldSettings.ParseColor((string)entries[k].DefaultValue, Color.white));
        }
    }
    private readonly Color[][] _typeColors = new Color[3][]; // je Variante: Truppe, Turm, Gebäude, Basis, Zauber
    private Color _cBlessing, _cSame, _cFree, _cDragOk, _cDragRaise;

    public void Update()
    {
        KampfPhase.Tick();
        Verlassen.Tick();
        SchadenZaehler.Tick();
        Kampfprotokoll.Tick();
        Truppenwerte.Tick();
        Gegnervorschau.Tick();
        SiegInfo.Tick();
        Wirkungszaehler.Tick();
        Turmheilung.Tick();
        if (Input.GetKeyDown(S.ToggleKey.Value))
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (shift)
            {
                DumpMenuStates(); DumpLevels();
            }
            else
            {
                ToggleAll();
                _nextRefresh = 0f;
                _lastMenu = "-"; // Menü-Zustand nach dem Umschalten erneut ins Log schreiben
                Plugin.Logger.LogInfo(_visible ? "Feldanzeige eingeschaltet" : "Feldanzeige ausgeschaltet");
            }
        }

        if (Input.GetKeyDown(S.PercentKey.Value))
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (shift) PercentMode.Dump();
            else PercentMode.Toggle(" (Taste)");
        }

        if (Input.GetKeyDown(S.ReloadKey.Value))
        {
            S.Reload();
            LoadColors();
            _labelCache.Clear();
            _langCandidates = null; // Sprache neu ermitteln
            _fontSearched = false; _gameFont = null; _buttonStyle = null; _hoverStyles.Clear(); _smallButtonStyle = null; _shadowStyle = null; _panelStyle = null; _textStyle = null;
            _textStyle = null;
            Gegnervorschau.StileVerwerfen();
            SiegInfo.StileVerwerfen();
            Feldvergleich.StileVerwerfen();
            _nextRefresh = 0f;
            Plugin.Logger.LogInfo("Konfiguration neu geladen.");
            LogSizes();
        }

        if (_broken) return;
        if (Spielsprache.Gewechselt(ref _spracheStand))
        {
            // Kartennamen und Arten in der neuen Spielsprache neu ermitteln
            _labelCache.Clear();
            _langCandidates = null;
            _nextRefresh = 0f;
        }
        HandleButtonClicks();
        if (!_visible)
        {
            if (Feldueberblick.An) Feldueberblick.Setzen(false, IsExpansionMode());
            _expansion = false;
            // Ausgeschaltet: nur so viel prüfen, wie die Schaltfläche braucht (Menü/Kampf).
            if (S.ShowButton.Value && Time.realtimeSinceStartup >= _nextMenuCheck)
            {
                _nextMenuCheck = Time.realtimeSinceStartup + MenuSeconds;
                _inCombat = !S.ShowInCombat.Value && AroundCombat();
                UpdateMenuState(false);
            }
            return;
        }

        // Menüs etwa sechsmal pro Sekunde abfragen (schnell genug für das Augensymbol).
        if (Time.realtimeSinceStartup >= _nextMenuCheck)
        {
            _nextMenuCheck = Time.realtimeSinceStartup + MenuSeconds;
            bool terrainView = S.ShowInTerrainView.Value && IsTerrainViewFromShop();
            _inCombat = !terrainView && !S.ShowInCombat.Value && AroundCombat();
            UpdateMenuState(false);
        }

        // Maus über einem Feld oder einer Handkarte: sofort die Felder mit derselben Karte suchen.
        if (_hover.Tick(S.MarkSame.Value && _dragName == null && !_menuOpen && !_inCombat))
        {
            try { CollectLocked(MarksActive); } catch { _same.Clear(); }
        }

        // Markierung der gesperrten Felder: rot beim Ziehen einer Karte, blau im Erweiterungsmodus.
        // Bei einem Wechsel sofort neu berechnen.
        if (Time.realtimeSinceStartup >= _nextPlacingCheck)
        {
            _nextPlacingCheck = Time.realtimeSinceStartup + MenuSeconds;
            try
            {
                _expansion = IsExpansionMode();
                if (Feldueberblick.An && !(_expansion && S.OverviewButton.Value)) Feldueberblick.Setzen(false, _expansion);
                int mode = MarkMode();
                var dragged = _drag == null ? IntPtr.Zero : _drag.Pointer;
                if (mode != _markMode || _dragName != _lastDragName || dragged != _lastDrag)
                {
                    _lastDrag = dragged;
                    _lastDragName = _dragName;
                    _markMode = mode;
                    _markColor = mode == 2 ? _cExpansion : _cBlocked;
                    CollectLocked(MarksActive);
                }
            }
            catch (Exception e)
            {
                _blocked.Clear();
                if (!_placingErrorLogged) { _placingErrorLogged = true; Plugin.Logger.LogWarning("Markierung der gesperrten Felder nicht möglich: " + e.Message); }
            }
        }

        if (Time.realtimeSinceStartup < _nextRefresh) return;
        _nextRefresh = Time.realtimeSinceStartup + RefreshSeconds;

        try
        {
            Collect();
            _errorCount = 0;
        }
        catch (Exception e)
        {
            _badges.Clear();
            _errorCount++;
            if (_errorCount == 1)
                Plugin.Logger.LogWarning("Felder konnten nicht gelesen werden: " + e);
            if (_errorCount >= 20)
            {
                _broken = true;
                Plugin.Logger.LogError("Felder lassen sich dauerhaft nicht lesen, die Anzeige wird abgeschaltet. Vermutlich hat ein Spielupdate den Code geändert.");
            }
        }
    }

    private void Collect()
    {
        _badges.Clear();
        _blessing.Refresh();
        UpdateProgressBonus();

        var areas = KingdomAreaManager.areas;
        if (areas == null) return;

        for (int i = 0; i < areas.Length; i++)
        {
            var area = areas[i];
            if (area == null) continue; // zerstört, z.B. nach Rückkehr ins Hauptmenü
            if (!area.Unlocked || !area.HasPlaced) continue;
            var card = area.Placed;
            if (card == null) continue;

            var badge = new FieldBadge
            {
                Area = area,
                Level = ShownLevel(card),
                MaxLevel = card.LimitlessLevels ? 0 : card.MaxLevel + ExtraLevels(card),
            };
            FillWorldBounds(area, badge);
            if (S.ShowTroops.Value) badge.Troops = ReadTroops(area);
            if (S.ShowName.Value || S.ShowType.Value) badge.Label = CardLabel(card);
            badge.Kind = CardKind(card);
            _badges.Add(badge);
        }

        if (_cam == null) _cam = Camera.main;

        // Freigeschaltete Felder können sich ändern: mit auffrischen.
        if (MarksActive)
        {
            try { CollectLocked(true); }
            catch { _blocked.Clear(); }
        }
    }

    /// <summary>
    /// Die Karte, die gerade mit gedrückter linker Maustaste aus der Hand gezogen wird, sonst null.
    /// Beim Ziehen meldet das Spiel GameplayUI.HoverCardView.IsDragging (CardUI.IsDragging bleibt dabei aus).
    /// </summary>
    private Core.Itens.CardSo FindPlacingCard(out string source)
    {
        source = "-";
        if (!Input.GetMouseButton(0)) return null;
        if (GameplayUI.Instance == null) return null;
        try
        {
            var h = GameplayUI.HoverCardView;
            if (h == null || !h.IsDragging) return null;
            var c = h.SelectedCard;
            if (c != null) source = "gezogen";
            return c;
        }
        catch { return null; }
    }

    /// <summary>1 = Karte wird gezogen, 2 = Erweiterungsmodus, 3 = Feldüberblick im Erweiterungsmodus, sonst 0.</summary>
    private int MarkMode()
    {
        _dragName = null;
        _drag = null;
        var drag = FindPlacingCard(out _placingSource);
        if (drag != null && S.MarkDrag.Value)
        {
            _dragRaises = Ziehmarkierung.ErhoehtStufe(drag);
            _drag = drag;
        }
        if (drag != null && S.MarkSame.Value) _dragName = GleicheKarte.NameOf(drag);
        if (Feldueberblick.An) return 3;
        var m = S.Marking.Value;
        if (m == MarkingMode.Aus) return 0;
        if (m == MarkingMode.Immer)
        {
            try { if (GameplayUI.Instance == null) return 0; } catch { return 0; }
            return IsExpansionMode() ? 2 : 1;
        }
        if (S.MarkBlocked.Value && drag != null) return 1;
        if (S.MarkInTerrainView.Value && IsTerrainViewFromShop()) { _placingSource = "Augenansicht"; return 1; }
        if (S.MarkExpansion.Value && IsExpansionMode()) return 2;
        return 0;
    }

    /// <summary>Erweiterungsmodus (neue Felder freischalten): GameplayUI.ConstructionView ist aktiv.</summary>
    private static bool IsExpansionMode()
    {
        try { if (GameplayUI.Instance == null) return false; } catch { return false; }
        // Hinweis: ConstructionPit.ConstructionModeEnabled bleibt nach dem Verlassen des Modus gesetzt
        // und taugt deshalb nicht. Maßgeblich ist, ob das Erweiterungsfenster aktiv ist.
        try { var v = GameplayUI.ConstructionView; return v != null && v.IsActive(); } catch { return false; }
    }

    /// <summary>Alle noch nicht freigeschalteten Felder (rot bzw. blau unterlegt).</summary>
    private void CollectLocked(bool active)
    {
        _blocked.Clear();
        _free.Clear();
        _used.Clear();
        _same.Clear();
        _dragNo.Clear();
        _dragOk.Clear();
        _dragRaise.Clear();
        if (!active) return;
        var areas = KingdomAreaManager.areas;
        if (areas == null) return;
        for (int i = 0; i < areas.Length; i++)
        {
            var area = areas[i];
            if (area == null) continue;
            bool free = false;
            try
            {
                if (!area.gameObject.activeInHierarchy) continue;
                if (_drag != null && _markMode != 3)
                {
                    // Beim Ziehen nur diese drei Farben, sonst widersprächen sich die Bedeutungen.
                    var target = Ziehmarkierung.Pruefen(_drag, area, _dragRaises) switch
                    {
                        Ziehwirkung.Aufstieg => _dragRaise,
                        Ziehwirkung.Moeglich => _dragOk,
                        _ => _dragNo,
                    };
                    var wb = new FieldBadge { Area = area };
                    FillWorldBounds(area, wb);
                    target.Add(wb);
                    continue;
                }
                if (area.Unlocked)
                {
                    if (area.HasPlaced)
                    {
                        var same = SameName;
                        // das Feld unter der Maus selbst nicht
                        bool equal = same != null && (_dragName != null || area.Pointer != _hover.Area)
                                     && string.Equals(GleicheKarte.NameOf(area.Placed), same, StringComparison.Ordinal);
                        if (!equal && _markMode != 3) continue;
                        var sb = new FieldBadge { Area = area };
                        FillWorldBounds(area, sb);
                        (equal ? _same : _used).Add(sb);
                        continue;
                    }
                    if (_markMode != 3 && (_markMode != 1 || !S.MarkFree.Value)) continue;
                    free = true;
                }
                else if (_markMode == 0) continue;
            }
            catch { continue; }
            if (free)
            {
                var fb = new FieldBadge { Area = area };
                FillWorldBounds(area, fb);
                _free.Add(fb);
                continue;
            }
            var b = new FieldBadge { Area = area };
            FillWorldBounds(area, b);
            _blocked.Add(b);
        }
    }

    private Camera _cam;
    private bool _troopsBroken;

    // Name und Art ändern sich für eine Karte nicht: pro Karte einmal ermitteln.
    private readonly Dictionary<string, string> _labelCache = new();
    private bool _labelCacheName, _labelCacheType;
    private bool _nameBroken, _typeBroken;
    private string _spracheStand;
    private int _labelLogCount;

    private const string LabelSeparator = " · ";

    private string CardLabel(Core.Itens.CardSo card)
    {
        bool wantName = S.ShowName.Value, wantType = S.ShowType.Value;
        if (wantName != _labelCacheName || wantType != _labelCacheType)
        {
            _labelCache.Clear();
            _labelCacheName = wantName; _labelCacheType = wantType;
        }
        // Schlüssel aus Adresse und internem Namen: Das Spiel verwendet Kartenobjekte (bzw. deren Speicher)
        // wieder, z.B. nach dem Ersetzen oder Umwandeln einer Karte. Nur die Adresse führte dann zu alten
        // Beschriftungen (z.B. "Raptor" auf einem Paladin).
        string rawKey; try { rawKey = card.name; } catch { rawKey = ""; }
        var key = card.Pointer.ToString() + "|" + rawKey;
        if (_labelCache.TryGetValue(key, out var cached)) return cached;

        string name = wantName ? CardName(card) : null;
        string type = wantType ? CardType(card) : null;
        string label = string.IsNullOrEmpty(name) ? type
                     : string.IsNullOrEmpty(type) ? name
                     : name + LabelSeparator + type;
        if (string.IsNullOrEmpty(label)) label = null;
        if (_labelCache.Count > 500) _labelCache.Clear();
        _labelCache[key] = label;
        if (_labelLogCount < 40)
        {
            _labelLogCount++;
            string raw; try { raw = card.name; } catch { raw = "?"; }
            Plugin.Logger.LogInfo($"Beschriftung: intern='{raw}' -> '{label}'");
        }
        return label;
    }

    /// <summary>
    /// Kartenname in der Spielsprache. Das Spiel legt die Namen als I2-Begriffe ab,
    /// z.B. "Building_Farm" -> "Bauernhof", "Troop_Archer", "Spell_...".
    /// GetTranslatedName() liefert bei platzierten Karten nur den englischen Namen.
    /// </summary>
    private string CardName(Core.Itens.CardSo card)
    {
        string raw = null;
        try { raw = card.name; } catch { }
        if (raw != null) raw = raw.Replace("(Clone)", "").Trim();

        if (!_nameBroken && !string.IsNullOrEmpty(raw))
        {
            try
            {
                string first = null, second = null;
                try
                {
                    if (card.IsTroop) first = "Troop_";
                    else if (card.IsBuilding || card.IsCastle) first = "Building_";
                    else if (card.IsSpell) first = "Spell_";
                }
                catch { }
                // Begriffe heißen wie der interne Name ohne Leer- und Sonderzeichen:
                // "Demon's Altar" -> "Building_DemonsAltar".
                string key = Compact(raw);
                foreach (var prefix in new[] { first, "Building_", "Troop_", "Spell_", "Castle_", "Base_", "King_", second })
                {
                    if (prefix == null) continue;
                    var t = Translate(prefix + key);
                    if (t != null) return t;
                }
                // Sonst über den englischen Namen den passenden Begriff suchen (z.B. "Wall Maker" -> "Building_Wall").
                var term = TermForEnglishName(raw);
                if (term == null) { try { term = TermForEnglishName(StripTags(card.GetTranslatedName())); } catch { } }
                if (term != null)
                {
                    var t = Translate(term);
                    if (t != null) return t;
                }
            }
            catch (Exception e) { _nameBroken = true; Plugin.Logger.LogWarning("Kartenname nicht übersetzbar: " + e.Message); }
        }
        if (!string.IsNullOrEmpty(raw) && _unresolvedLogged.Add(raw)) LogTermCandidates(raw);
        try
        {
            var n = StripTags(card.GetTranslatedName());
            if (!string.IsNullOrWhiteSpace(n)) return n.Trim();
        }
        catch { }
        return raw;
    }

    private static readonly HashSet<string> _unresolvedLogged = new();

    /// <summary>Für Karten ohne gefundene Übersetzung: passende Begriffe ins Log, damit sich die Zuordnung ergänzen lässt.</summary>
    private static void LogTermCandidates(string raw)
    {
        try
        {
            var key = Compact(raw);
            var hits = new List<string>();
            var terms = I2.Loc.LocalizationManager.GetTermsList(null);
            int n = terms == null ? 0 : terms.Count;
            for (int i = 0; i < n && hits.Count < 8; i++)
            {
                var t = terms[i];
                if (t != null && t.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) hits.Add(t + "='" + (Translate(t) ?? "-") + "'");
            }
            Plugin.Logger.LogInfo($"Keine Übersetzung für Karte '{raw}' gefunden. Passende Begriffe: {(hits.Count > 0 ? string.Join(", ", hits) : "keine")}");
        }
        catch { }
    }

    private static string Compact(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }

    // Englischer Kartenname (kompakt, klein) -> I2-Begriff. Einmal aus allen Begriffen aufgebaut.
    private static Dictionary<string, string> _termByEnglish;

    private static string TermForEnglishName(string english)
    {
        if (string.IsNullOrWhiteSpace(english)) return null;
        if (_termByEnglish == null)
        {
            _termByEnglish = new Dictionary<string, string>();
            var others = new List<string>();
            try
            {
                var terms = I2.Loc.LocalizationManager.GetTermsList(null);
                int n = terms == null ? 0 : terms.Count;
                for (int i = 0; i < n; i++)
                {
                    string term = terms[i];
                    if (term == null) continue;
                    if (term.EndsWith("_desc", StringComparison.OrdinalIgnoreCase) || term.IndexOf("desc", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    bool card = term.StartsWith("Building_") || term.StartsWith("Troop_") || term.StartsWith("Spell_");
                    if (!card) { others.Add(term); continue; }
                    string en;
                    try { en = I2.Loc.LocalizationManager.GetTranslation(term, true, 0, true, false, null, "English", true); }
                    catch { continue; }
                    en = StripTags(en);
                    if (string.IsNullOrWhiteSpace(en)) continue;
                    var k = Compact(en).ToLowerInvariant();
                    if (k.Length > 0 && !_termByEnglish.ContainsKey(k)) _termByEnglish[k] = term;
                }
                int cardTerms = _termByEnglish.Count;
                // Danach alle übrigen Begriffe, damit auch Basiskarten wie "Warlord" einen deutschen Namen finden.
                // Kartenbegriffe haben dabei Vorrang.
                foreach (var term in others)
                {
                    string en;
                    try { en = I2.Loc.LocalizationManager.GetTranslation(term, true, 0, true, false, null, "English", true); }
                    catch { continue; }
                    en = StripTags(en);
                    if (string.IsNullOrWhiteSpace(en) || en.Length > 40) continue;
                    var k = Compact(en).ToLowerInvariant();
                    if (k.Length > 0 && !_termByEnglish.ContainsKey(k)) _termByEnglish[k] = term;
                }
                Plugin.Logger.LogInfo($"Kartenbegriffe gelesen: {cardTerms} (insgesamt {_termByEnglish.Count} Begriffe)");
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Kartenbegriffe nicht lesbar: " + e.Message); }
        }
        return _termByEnglish.TryGetValue(Compact(english).ToLowerInvariant(), out var t) ? t : null;
    }

    /// <summary>Übersetzung eines I2-Begriffs in die Spielsprache, sonst null.</summary>
    private static string Translate(string term)
    {
        EnsureLanguage();
        string t = null;
        foreach (var lang in _langCandidates)
        {
            try { t = StripTags(I2.Loc.LocalizationManager.GetTranslation(term, true, 0, true, false, null, lang, true)); }
            catch { t = null; }
            if (!string.IsNullOrWhiteSpace(t) && t != term) return t.Trim();
        }
        return null;
    }

    // Die Spielsprache steht in den Spieleinstellungen (Settings.LocalizationSettings.Language).
    // I2 meldet als aktuelle Sprache unter Umständen Englisch, deshalb die Sprache ausdrücklich mitgeben.
    private static List<string> _langCandidates;

    private static void EnsureLanguage()
    {
        if (_langCandidates != null) return;
        _langCandidates = new List<string>();
        string setting = null, current = null, code = null;
        try { var st = I2.Loc.LocalizationManager.settings; setting = st == null ? null : st.Language; } catch { }
        try { current = I2.Loc.LocalizationManager.CurrentLanguage; } catch { }
        try { code = I2.Loc.LocalizationManager.CurrentLanguageCode; } catch { }
        // Zuerst die laufende Sprache: Die Einstellung wird nur beim Laden des Spielstands gelesen und ist nach dem Umstellen veraltet.
        if (!string.IsNullOrEmpty(current)) _langCandidates.Add(current);
        if (!string.IsNullOrEmpty(setting) && string.IsNullOrEmpty(current))
        {
            _langCandidates.Add(setting);
            var name = LanguageName(setting);
            if (name != null && name != setting) _langCandidates.Add(name);
        }
        _langCandidates.Add(null); // aktuelle I2-Sprache
        string probe;
        try { probe = I2.Loc.LocalizationManager.GetTranslation("Building_Farm", true, 0, true, false, null, setting, true); } catch (Exception e) { probe = "Fehler: " + e.Message; }
        Plugin.Logger.LogInfo($"Sprache: Einstellung='{setting}', I2 aktuell='{current}' ({code}), Probe Building_Farm='{probe}'");
    }

    /// <summary>I2 erwartet Sprachnamen ("German"), die Einstellung enthält evtl. einen Code ("de").</summary>
    private static string LanguageName(string codeOrName)
    {
        switch (codeOrName.Trim().ToLowerInvariant())
        {
            case "de": case "de-de": case "deutsch": return "German";
            case "en": case "en-us": case "en-gb": return "English";
            case "fr": return "French";
            case "es": return "Spanish";
            case "it": return "Italian";
            case "pt": case "pt-br": return "Portuguese (Brazil)";
            case "ru": return "Russian";
            case "pl": return "Polish";
            case "nl": return "Dutch";
            case "tr": return "Turkish";
            default: return null;
        }
    }

    private readonly Dictionary<string, int> _kindCache = new();

    /// <summary>Kartenart für die Schriftfarbe: 1 Truppe, 2 Turm, 3 Gebäude, 4 Basis, 5 Zauber, sonst 0.</summary>
    private int CardKind(Core.Itens.CardSo card)
    {
        string raw; try { raw = card.name; } catch { raw = ""; }
        string ck = card.Pointer.ToString() + "|" + raw;
        if (_kindCache.TryGetValue(ck, out var k)) return k;
        k = 0;
        try
        {
            var key = (card.GetTypeLocalizationKey() ?? "").ToLowerInvariant();
            if (key.Contains("tower")) k = 2;
            else if (key.Contains("troop") || key.Contains("unit")) k = 1;
            else if (key.Contains("base") || key.Contains("castle")) k = 4;
            else if (key.Contains("spell")) k = 5;
            else if (key.Contains("building")) k = 3;
        }
        catch { }
        if (k == 0)
        {
            try
            {
                if (card.IsCastle) k = 4;
                else if (card.IsTroop) k = 1;
                else if (card.IsBuilding) k = 3;
                else if (card.IsSpell) k = 5;
            }
            catch { }
        }
        if (_kindCache.Count > 500) _kindCache.Clear();
        _kindCache[ck] = k;
        return k;
    }

    private Color KindColor(int kind)
    {
        int v = (int)S.TypeColorModeCfg.Value - 1;
        return v >= 0 && v < _typeColors.Length && kind >= 1 && kind <= _typeColors[v].Length ? _typeColors[v][kind - 1] : Color.white;
    }

    private string CardType(Core.Itens.CardSo card)
    {
        if (!_typeBroken)
        {
            try
            {
                var key = card.GetTypeLocalizationKey();
                if (!string.IsNullOrEmpty(key))
                {
                    var t = Translate(key);
                    if (t != null) return t;
                }
            }
            catch (Exception e) { _typeBroken = true; Plugin.Logger.LogWarning("Kartenart nicht übersetzbar, nutze eigene Bezeichnungen: " + e.Message); }
        }
        try
        {
            if (card.IsCastle) return (Spielsprache.Deutsch ? "Burg" : "Castle");
            if (card.IsTroop) return (Spielsprache.Deutsch ? "Truppe" : "Troop");
            if (card.IsBuilding) return (Spielsprache.Deutsch ? "Gebäude" : "Building");
            if (card.IsSpell) return (Spielsprache.Deutsch ? "Zauber" : "Spell");
        }
        catch { }
        return null;
    }

    private static string StripTags(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0) return s;
        var sb = new System.Text.StringBuilder(s.Length);
        bool inTag = false;
        foreach (char c in s)
        {
            if (c == '<') inTag = true;
            else if (c == '>') inTag = false;
            else if (!inTag) sb.Append(c);
        }
        return sb.ToString();
    }
    private bool _tooltipLevelBroken, _levelOffsetBroken;

    // ---------- Zusatzstufen (Erlass für die Karten des Königs des Fortschritts) ----------

    private int _progressLevels;                 // wie viele Stufen zusätzlich erlaubt sind (0 = nicht aktiv)
    private bool _progressBroken;
    private float _progressNextCheck;
    private int _progressLogged = -1;

    /// <summary>
    /// Liest alle zwei Sekunden PolicyVariables.PROGRESS_CARDS_ADDITIONAL_LEVELS. Den Wert erhöht das Spiel,
    /// wenn man den Erlass hat, durch den die Karten des eigenen Königs eine Stufe höher aufsteigen können.
    /// Welche Karten davon profitieren, sagt das Spiel selbst über CardSo.CanReceiveProgressAdditionalLevels.
    /// </summary>
    private void UpdateProgressBonus()
    {
        if (_progressBroken || !S.ProgressBonus.Value) { _progressLevels = 0; return; }
        if (Time.realtimeSinceStartup < _progressNextCheck) return;
        _progressNextCheck = Time.realtimeSinceStartup + 2f;
        try
        {
            var pv = Policies.PolicyVariables.Instance;
            int levels = pv != null ? Mathf.Max(0, pv.PROGRESS_CARDS_ADDITIONAL_LEVELS) : 0;
            _progressLevels = levels;
            if (levels != _progressLogged)
            {
                _progressLogged = levels;
                Plugin.Logger.LogInfo($"Zusatzstufen für die Karten des Königs (Erlass): {levels}" + (pv == null ? " (Spielwerte noch nicht geladen)" : ""));
            }
        }
        catch (Exception e)
        {
            _progressBroken = true;
            _progressLevels = 0;
            Plugin.Logger.LogWarning("Zusatzstufen nicht lesbar, es werden nur die normalen Sterne angezeigt: " + e.Message);
        }
    }

    /// <summary>Zusätzliche Maximalstufen dieser Karte durch den Erlass.</summary>
    private int ExtraLevels(Core.Itens.CardSo card)
    {
        if (_progressLevels <= 0) return 0;
        try { if (card.CanReceiveProgressAdditionalLevels) return _progressLevels; } catch { }
        // Die Basiskarte (Mutterschiff) steigt laut Spiel ebenfalls eine Stufe höher auf.
        try { if ((card.name ?? "").IndexOf("Mothership", StringComparison.OrdinalIgnoreCase) >= 0) return _progressLevels; } catch { }
        return 0;
    }

    /// <summary>
    /// Stufe so, wie das Spiel sie selbst anzeigt. Wird ein Feld per Karte in der Stufe
    /// zurückgesetzt, verschiebt das Spiel nur die angezeigte Stufe (ShownLevelOffset/TooltipLevel),
    /// CardLevel bleibt dabei unverändert. Deshalb zuerst TooltipLevel lesen.
    /// </summary>
    private int ShownLevel(Core.Itens.CardSo card)
    {
        int raw = card.CardLevel;
        if (!_tooltipLevelBroken)
        {
            try { return card.TooltipLevel; }
            catch (Exception e) { _tooltipLevelBroken = true; Plugin.Logger.LogWarning("TooltipLevel nicht verfügbar, nutze CardLevel/ShownLevelOffset: " + e.Message); }
        }
        if (!_levelOffsetBroken)
        {
            try { return raw + card.ShownLevelOffset; }
            catch { _levelOffsetBroken = true; }
        }
        return raw;
    }

    /// <summary>Shift+F10: Stufenwerte aller belegten Felder ins Log.</summary>
    private void DumpLevels()
    {
        try
        {
            var areas = KingdomAreaManager.areas;
            if (areas == null) return;
            var sb = new System.Text.StringBuilder("Feldstufen:");
            for (int i = 0; i < areas.Length; i++)
            {
                var area = areas[i];
                if (area == null || !area.Unlocked || !area.HasPlaced) continue;
                var c = area.Placed;
                if (c == null) continue;
                string name; try { name = c.name; } catch { name = "?"; }
                string tip; try { tip = c.TooltipLevel.ToString(); } catch { tip = "n/a"; }
                string off; try { off = c.ShownLevelOffset.ToString(); } catch { off = "n/a"; }
                string max; try { max = c.MaxLevel + (c.LimitlessLevels ? "(grenzenlos)" : ""); } catch { max = "n/a"; }
                sb.Append($"\n  #{i} {name}: CardLevel={c.CardLevel} TooltipLevel={tip} ShownLevelOffset={off} MaxLevel={max} Zusatz={ExtraLevels(c)} -> Anzeige={ShownLevel(c)} | {CardLabel(c) ?? "-"}");
            }
            Plugin.Logger.LogInfo(sb.ToString());
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Feldstufen konnten nicht gelesen werden: " + e.Message); }
    }

    /// <summary>Einheitenzahl, nur bei Truppenfeldern. Sonst -1.</summary>
    private int ReadTroops(KingdomArea area)
    {
        if (_troopsBroken) return -1;
        try
        {
            return TroopCountOf(area);
        }
        catch (Exception e)
        {
            _troopsBroken = true;
            Plugin.Logger.LogWarning("Einheitenzahl ist in dieser Spielversion nicht lesbar und wird nicht angezeigt: " + e.Message);
            return -1;
        }
    }

    // Eigene Methode, damit eine fehlende Spielfunktion nur diese Abfrage betrifft.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static int TroopCountOf(KingdomArea area)
    {
        if (area.IsCastle || !area.IsTroop) return -1;
        return area.GetTroopCount();
    }

    /// <summary>Weltposition des Feldes: Umriss der Feld-Grafik, ersatzweise Min/Max-Koordinaten bzw. Mitte.</summary>
    internal static void FillWorldBounds(KingdomArea area, FieldBadge b)
    {
        try
        {
            var r = area._renderer;
            if (r != null)
            {
                b.WorldBounds = r.bounds;
                b.HasBounds = b.WorldBounds.size.sqrMagnitude > 0.0001f;
            }
        }
        catch { }
        if (!b.HasBounds)
        {
            try
            {
                var min = area.MinCoord;
                var max = area.MaxCoord;
                var bounds = new Bounds((min + max) * 0.5f, Vector3.zero);
                bounds.Encapsulate(min);
                bounds.Encapsulate(max);
                b.WorldBounds = bounds;
                b.HasBounds = bounds.size.sqrMagnitude > 0.0001f;
            }
            catch { }
        }
        try { b.Center = area.Center; }
        catch { try { b.Center = area.transform.position; } catch { } }
    }

    /// <summary>
    /// Prüft, ob gerade ein Spielmenü über der Karte liegt (Belohnungsauswahl, Händler usw.).
    /// Jedes Menü ist im Spiel ein UISubController mit IsActive().
    /// </summary>
    private void UpdateMenuState(bool inCombat)
    {
        string menu = null;
        if (S.HideInMenus.Value && !_menuCheckBroken)
        {
            try
            {
                menu = FindOpenMenu(inCombat);
            }
            catch (Exception e)
            {
                _menuCheckBroken = true;
                Plugin.Logger.LogWarning("Menü-Erkennung nicht verfügbar, Anzeigen bleiben immer sichtbar. " + e.Message);
                menu = null;
            }
        }

        _menuOpen = menu != null;
        if (menu != _lastMenu)
        {
            Plugin.Logger.LogInfo(menu != null ? $"Feldanzeige ausgeblendet: {menu}" : "Feldanzeige wieder sichtbar");
            _lastMenu = menu;
        }
    }

    private string FindOpenMenu(bool inCombat)
    {
        if (GameplayUI.Instance == null) return null; // kein laufender Durchgang

        if (S.IgnoredMenus.Value != _ignoredRaw)
        {
            _ignoredRaw = S.IgnoredMenus.Value;
            _ignored = new HashSet<string>(
                (_ignoredRaw ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries),
                StringComparer.OrdinalIgnoreCase);
        }

        // Kartenauswahl mit Blick auf die eigenen Felder (Augensymbol): Anzeigen zeigen,
        // obwohl die Bildschirmfolge nach dem Kampf (ShowingUI) noch läuft.
        if (S.ShowInTerrainView.Value && IsTerrainViewFromShop()) { _nextRefresh = Mathf.Min(_nextRefresh, Time.realtimeSinceStartup); return null; }

        // Ende des Durchgangs (verloren oder gewonnen) wird immer geprüft, auch wenn das Spiel
        // noch "Kampf" meldet: Nach dem letzten Kampf bleibt dieser Zustand offenbar bestehen.
        string end = FindRunEnd();
        if (end != null) return end;

        // Hinweis: Den Kampfzustand nutzen wir hier bewusst nicht. Das Spiel meldet "Kampf"
        // auch noch während der Kartenauswahl nach dem Kampf.

        // Beim Platzieren einer gerade gekauften Karte ist die Karte zu sehen: Anzeigen zeigen.
        if (SafeBool(() => GameplayUI.IsPlacingViewVisibleFromShop(), ref _placingCheckBroken)) return null;


        string open;
        if ((open = Check("Shop", () => GameplayUI.ShopView)) != null) return open;
        if ((open = Check("Merchant", () => GameplayUI.MerchantView)) != null) return open;
        if ((open = Check("Policy", () => GameplayUI.PolicyView)) != null) return open;
        // PolicyShowcase wird bewusst nicht geprüft: das Spiel meldet es dauerhaft als aktiv.
        if ((open = Check("Diplomat", () => GameplayUI.DiplomatView)) != null) return open;
        if ((open = Check("Prophet", () => GameplayUI.ProphetView)) != null) return open;
        if ((open = Check("YearShowcase", () => GameplayUI.YearShowcasePanel)) != null) return open;
        if ((open = Check("Cataclysm", () => GameplayUI.CataclysmUI)) != null) return open;
        if ((open = Check("EndUI", () => GameplayUI.EndUI)) != null) return open;
        if ((open = Check("Stats", () => GameplayUI.Stats)) != null) return open;
        if ((open = Check("PauseMenu", () => GameplayUI.PauseMenu)) != null) return open;
        return null;
    }


    /// <summary>
    /// True, wenn bei der Kartenauswahl über das Augensymbol auf die Felder geschaut wird.
    /// Das Spiel kennt dafür GameplayUI.IsPlayerTerrainVisible() und ShopView.m_IsTerrainViewActive.
    /// </summary>
    private bool IsTerrainViewFromShop() => TerrainViewSource() != null;

    /// <summary>
    /// Name des Fensters, in dem gerade über das Augensymbol auf die Felder geschaut wird, sonst null.
    /// Kartenauswahl, Händler, Erlass und Diplomat haben jeweils ein eigenes m_IsTerrainViewActive.
    /// Fehler werden nur übersprungen, nie dauerhaft gemerkt (Fenster werden zwischendurch neu erzeugt).
    /// </summary>
    private string TerrainViewSource()
    {
        try { if (GameplayUI.Instance == null) return null; } catch { return null; }
        try { var v = GameplayUI.ShopView; if (v != null && v.m_IsTerrainViewActive && v.IsActive()) return "Kartenauswahl"; } catch { }
        try { var v = GameplayUI.MerchantView; if (v != null && v.m_IsTerrainViewActive && v.IsActive()) return "Händler"; } catch { }
        try { var v = GameplayUI.PolicyView; if (v != null && v.m_IsTerrainViewActive && v.IsActive()) return "Erlass"; } catch { }
        try { var v = GameplayUI.DiplomatView; if (v != null && v.m_IsTerrainViewActive && v.IsActive()) return "Diplomat"; } catch { }
        return null;
    }

    /// <summary>Erkennt das Ende eines Durchgangs: keine Leben mehr, Endbildschirm-Abfolge oder Endbildschirm offen.</summary>
    private string FindRunEnd()
    {
        if (SafeBool(() => { var l = Core.PlayerLife.Instance; return l != null && l.HealthPoints <= 0; }, ref _lifeCheckBroken))
            return "Spielende (keine Leben mehr)";
        // Im Erweiterungsmodus sind die Felder zu sehen, auch wenn das Spiel die Bildschirmfolge noch als laufend meldet.
        // Fenster, die wirklich darüber liegen (Endbildschirm, Laden, Pausemenü ...), werden einzeln erkannt.
        bool expansion = IsExpansionMode();
        if (!expansion && SafeBool(() => GameplayUI.ShowingEndUIEvents, ref _endEventsBroken))
            return "Spielende (Endbildschirme)";
        // Das Spiel zeigt nach einem Kampf eine Folge von Bildschirmen (Kartenauswahl, Segen,
        // Erlass, Endbildschirme ...). Solange diese Folge läuft, ist ShowingUI bzw. ShowingSingleUI gesetzt.
        if (!expansion && !_ignored.Contains("ShowingUI") && SafeBool(() => GameplayUI.ShowingUI, ref _showingUiBroken))
            return "ShowingUI";
        if (!expansion && !_ignored.Contains("ShowingSingleUI") && SafeBool(() => GameplayUI.ShowingSingleUI, ref _showingSingleBroken))
            return "ShowingSingleUI";
        string open;
        if ((open = Check("EndUI", () => GameplayUI.EndUI)) != null) return open;
        if ((open = Check("Stats", () => GameplayUI.Stats)) != null) return open;
        return null;
    }

    /// <summary>Shift+F10: schreibt den Zustand aller Menüs ins Log (Hilfe bei der Fehlersuche).</summary>
    private int _dumpCount;

    private void DumpMenuStates()
    {
        try
        {
            if (GameplayUI.Instance == null) { _dumpCount++; Plugin.Logger.LogInfo($"Menüzustand #{_dumpCount}: kein laufender Durchgang."); return; }
            _dumpCount++;
            var sb = new System.Text.StringBuilder($"Menüzustand #{_dumpCount}:");
            void Add(string n, Func<UISubController<GameplayUI>> get)
            {
                string st;
                try
                {
                    var v = get();
                    st = v == null ? "null" : (v.IsActive() ? "AKTIV" : "aus");
                    if (v != null) st += v.gameObject.activeInHierarchy ? "/sichtbar" : "/versteckt";
                }
                catch { st = "Fehler"; }
                sb.Append(' ').Append(n).Append('=').Append(st);
            }
            Add("Shop", () => GameplayUI.ShopView);
            Add("Merchant", () => GameplayUI.MerchantView);
            Add("Policy", () => GameplayUI.PolicyView);
            Add("PolicyShowcase", () => GameplayUI.PolicyShowcase);
            Add("Diplomat", () => GameplayUI.DiplomatView);
            Add("Prophet", () => GameplayUI.ProphetView);
            Add("YearShowcase", () => GameplayUI.YearShowcasePanel);
            Add("EnemyShowcase", () => GameplayUI.EnemyShowcase);
            Add("Cataclysm", () => GameplayUI.CataclysmUI);
            Add("FinalWave", () => GameplayUI.FinalWave);
            Add("Year99Warning", () => GameplayUI.Year99Warning);
            Add("EndUI", () => GameplayUI.EndUI);
            Add("Stats", () => GameplayUI.Stats);
            Add("Compendium", () => GameplayUI.Compendium);
            Add("PauseMenu", () => GameplayUI.PauseMenu);
            Add("Tutorial", () => GameplayUI.Tutorial);
            Add("Placing", () => GameplayUI.PlacingView);
            Add("Construction", () => GameplayUI.ConstructionView);
            Add("HandCards", () => GameplayUI.HandCards);
            void Val(string n, Func<object> get)
            {
                string v;
                try { v = Convert.ToString(get()); } catch { v = "n/a"; }
                sb.Append(" | ").Append(n).Append('=').Append(v);
            }
            Val("Leben", () => { var l = Core.PlayerLife.Instance; return l == null ? "?" : l.HealthPoints + "/" + l.MaxHealthPoints; });
            Val("ShowingUI", () => GameplayUI.ShowingUI);
            Val("ShowingSingleUI", () => GameplayUI.ShowingSingleUI);
            Val("ShowingEndUIEvents", () => GameplayUI.ShowingEndUIEvents);
            Val("AnyUIActive", () => GameplayUI.AnyUIActive());
            Val("IsInShop", () => GameplayUI.IsInShop());
            Val("IsInPlacingView", () => GameplayUI.IsInPlacingView());
            Val("PlacingFromShop", () => GameplayUI.IsPlacingViewVisibleFromShop());
            Val("Kampf", () => IsInCombat());
            Val("Augenansicht", () => { var v = GameplayUI.ShopView; return v == null ? "?" : v.m_IsTerrainViewActive.ToString(); });
            Val("TerrainVisible", () => GameplayUI.IsPlayerTerrainVisible());
            Val("Augenansicht erkannt", () => TerrainViewSource() ?? "nein");
            Val("CardUI.IsDragging", () => Core.CardUI.IsDragging);
            Val("HoverCard", () => { var h = GameplayUI.HoverCardView; var c = h == null ? null : h.SelectedCard; return c == null ? "-" : c.name + (h.IsDragging ? " (gezogen)" : ""); });
            Val("HandCard", () => { var hc = GameplayUI.HandCards; var c = hc == null ? null : hc.SelectedCard; return c == null ? "-" : (c.Card == null ? "?" : c.Card.name) + (c.Selected ? " (ausgewählt)" : ""); });
            Val("GespielteKarte", () => { var c = FindPlacingCard(out var src); return c == null ? "-" : c.name + " / " + src; });
            Val("Erweiterungsmodus", () => IsExpansionMode());
            Val("MarkierteFelder", () => _blocked.Count + (_markMode == 2 ? " (blau)" : _markMode is 1 or 3 ? " (rot)" : ""));
            Plugin.Logger.LogInfo(sb.ToString());
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Menüzustand konnte nicht gelesen werden: " + e.Message);
        }
    }

    // Jede Abfrage steckt in einer eigenen kleinen Funktion (Lambda). Fehlt ein Teil davon in
    // der installierten Spielversion, fällt nur diese eine Abfrage aus und nicht die ganze Erkennung.
    private bool _lifeCheckBroken, _endEventsBroken, _placingCheckBroken, _showingUiBroken, _showingSingleBroken;
    private readonly Dictionary<string, (UISubController<GameplayUI> view, float until)> _viewCache = new();

    private static bool SafeBool(Func<bool> f, ref bool broken)
    {
        if (broken) return false;
        try { return f(); }
        catch (Exception e)
        {
            broken = true;
            Plugin.Logger.LogWarning("Eine Abfrage ist in dieser Spielversion nicht verfügbar und wird übersprungen: " + e.Message);
            return false;
        }
    }

    private string Check(string name, Func<UISubController<GameplayUI>> getView)
    {
        if (_ignored.Contains(name)) return null;
        try
        {
            // Menü-Objekte zwischenspeichern, statt sie bei jeder Abfrage neu zu holen
            // (jedes Holen erzeugt ein neues Verweis-Objekt, das der Speicherbereiniger wieder abräumen muss).
            float now = Time.realtimeSinceStartup;
            if (!_viewCache.TryGetValue(name, out var cached) || now > cached.until || cached.view == null)
            {
                cached = (getView(), now + 10f);
                _viewCache[name] = cached;
            }
            var view = cached.view;
            if (view == null) return null;
            return view.IsActive() ? name : null;
        }
        catch
        {
            return null; // einzelnes Menü nicht prüfbar: ignorieren
        }
    }

    /// <summary>Vom Anwenden der Effekte bis zur Kartenauswahl, außer in der Pause vor dem Kampf: Dort will man sich ja umsehen.</summary>
    private bool AroundCombat() => !VorKampf.Pause && (KampfPhase.BisAuswahl || IsInCombat());

    private bool IsInCombat()
    {
        if (_combatCheckBroken) return false;
        try
        {
            var data = Core.Wave.Data;
            return data != null && data.CombatOn;
        }
        catch (Exception e)
        {
            _combatCheckBroken = true;
            Plugin.Logger.LogWarning("Kampferkennung nicht verfügbar, Anzeige bleibt auch im Kampf sichtbar. " + e.Message);
            return false;
        }
    }

    /// <summary>Münze und Brunnen bei ausstehendem Segen einfärben, unter denselben Bedingungen wie die übrigen Anzeigen.</summary>
    public void UpdateSymbols()
        => _blessing.UpdateSymbols(!_broken && !Verlassen.Laeuft && _visible && !_inCombat && !_menuOpen, _cBlessing);

    public void OnGUI()
    {
        if (_broken || Event.current == null || Verlassen.Laeuft) return;
        if (Gegnervorschau.Sichtbar) { EnsureResources(); Gegnervorschau.Zeichnen(_gameFont, Event.current.type == EventType.Repaint ? _cards.RechterRand(_cam) : 0f, S.ShowButton.Value && _btnBattle.height > 0f ? _btnBattle.yMax : TempoSchalter.UntenRechts().y); } // unabhängig von F10
        if (_inCombat && !_menuOpen && S.ShowButton.Value && _smallButtonStyle != null) DrawTopRightButtons(nurKampf: true);
        DrawMain();
        DrawButtonHint(); // zuletzt, damit nichts darüber liegt
    }

    private void DrawMain()
    {
        if (_inCombat || _menuOpen) return;

        if (S.ShowButton.Value) DrawToggleButton();
        DrawVictoryInfo();

        if (!_visible || (_badges.Count == 0 && _blocked.Count == 0 && _free.Count == 0 && _same.Count == 0 && _dragNo.Count == 0 && _dragOk.Count == 0 && _dragRaise.Count == 0 && _used.Count == 0 && !_expansion && !_blessing.Any)) return;
        if (Event.current.type != EventType.Repaint) return;

        var cam = _cam;
        if (cam == null) return; // wird bei der nächsten Auffrischung neu gesucht

        EnsureResources();

        try
        {
            _cards.Erfassen(cam, MouseGui());
            CollectObstacles(cam);
            foreach (var b in _blessing.Fields)
            {
                if (!TryGetScreenRect(cam, b, out var plot)) continue;
                DrawBlocked(plot, _cBlessing, 1f, 0.6f);
            }
            foreach (var r in _blessing.HandRects(cam, _cards.Umriss)) DrawFrame(r, _cBlessing);
            foreach (var b in _blocked)
            {
                if (!TryGetScreenRect(cam, b, out var plot)) continue;
                DrawBlocked(plot, _markColor, MarkSize(b));
            }
            foreach (var b in _free)
            {
                if (!TryGetScreenRect(cam, b, out var plot)) continue;
                DrawBlocked(plot, _cFree, MarkSize(b));
            }
            foreach (var b in _used)
            {
                if (!TryGetScreenRect(cam, b, out var plot)) continue;
                DrawBlocked(plot, _cUsed, MarkSize(b));
            }
            foreach (var b in _same)
            {
                if (!TryGetScreenRect(cam, b, out var plot)) continue;
                DrawStrong(plot, _cSame, MarkSize(b));
            }
            DrawDragMarks(cam, _dragNo, _cBlocked);
            DrawDragMarks(cam, _dragOk, _cDragOk);
            DrawDragMarks(cam, _dragRaise, _cDragRaise);
            var hovered = HoveredArea();
            if (!(hovered != null && S.HideOnHover.Value == HoverMode.Alle))
            {
                var hidden = HiddenAreas(hovered);
                _popupRectsActive = false;
                Feldvergleich.NeuesBild();
                if (hovered != null && S.HideOnHover.Value == HoverMode.Ueberdeckt)
                {
                    ScanPopups(cam);
                    if (_popupRects.Count == 0) goto badgesDone; // Info-Fenster nicht gefunden: alle ausblenden
                    _popupRectsActive = true;
                }
                foreach (var b in _badges)
                {
                    if (hidden != null && b.Area != null && hidden.Contains(b.Area.Pointer)) continue; // Spiel-Info nicht verdecken
                    if (!TryGetScreenRect(cam, b, out var plot)) continue;
                    DrawBadge(plot, b);
                }
                if (ComparisonOn) DrawComparison(cam, hidden);
                badgesDone:;
            }
            if (S.ShowBuildingValues.Value && _dragName == null) DrawBuildingValues(cam);
            if (_expansion && S.OverviewButton.Value) DrawOverviewButton(cam);
        }
        catch (Exception e)
        {
            if (!_drawErrorLogged)
            {
                _drawErrorLogged = true;
                Plugin.Logger.LogWarning("Fehler beim Zeichnen: " + e);
            }
        }
        finally
        {
            GUI.color = Color.white;
        }
    }

    /// <summary>
    /// Mitgeführte Werte des Gebäudes unter der Maus, direkt unter dem Info-Fenster des Spiels (ist dort kein Platz: darüber).
    /// Ohne Info-Fenster erscheint nichts.
    /// </summary>
    private void DrawBuildingValues(Camera cam)
    {
        _values.Tick();
        if (_values.Feld == null) return;
        ScanPopups(cam);
        if (_popupRects.Count == 0) return;
        var popup = _popupRects[0];

        int oldSize = _textStyle.fontSize;
        var oldAlign = _textStyle.alignment;
        int font = Mathf.RoundToInt(Mathf.Max(10f, 15f * TextScaleEff()));
        _textStyle.fontSize = font;
        _textStyle.alignment = TextAnchor.MiddleCenter;
        float pad = Mathf.Round(font * 0.6f), lineH = Mathf.Round(font * 1.5f), w = 0f;
        foreach (var z in _values.Zeilen) w = Mathf.Max(w, _textStyle.CalcSize(new GUIContent(z)).x);
        w += 2f * pad;
        float h = _values.Zeilen.Count * lineH + pad;
        float x = Mathf.Clamp(popup.center.x - w / 2f, 0f, Mathf.Max(0f, Screen.width - w));
        float y = popup.yMax + 4f;
        if (y + h > Screen.height) y = Mathf.Max(0f, popup.yMin - 4f - h);
        var r = new Rect(x, y, w, h);
        Panel(r);
        Panel(r); // zweimal: deckender, falls darunter eine Feldanzeige liegt
        for (int i = 0; i < _values.Zeilen.Count; i++)
        {
            var tr = new Rect(x, y + pad / 2f + i * lineH, w, lineH);
            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            SharpLabel(new Rect(tr.x + 1f, tr.y + 1f, tr.width, tr.height), _values.Zeilen[i], _textStyle);
            GUI.color = Color.white;
            SharpLabel(tr, _values.Zeilen[i], _textStyle);
        }
        _textStyle.fontSize = oldSize;
        _textStyle.alignment = oldAlign;
    }

    // ---------- Augensymbol im Erweiterungsmodus ----------

    private Texture2D _eye;
    private GUIStyle _eyeStyle, _eyeStyleHover;

    /// <summary>
    /// Augensymbol über dem Titel des Erweiterungsmodus, an derselben Stelle wie das Auge des Spiels bei der
    /// Kartenauswahl. Eingeschaltet steht darüber, welche Farbe was bedeutet, mit der Anzahl der Felder.
    /// </summary>
    private void DrawOverviewButton(Camera cam)
    {
        if (_eye == null) _eye = Feldueberblick.AugeErzeugen(128, 80);
        if (_eyeStyle == null || _eyeStyle.normal.background == null)
        {
            _eyeStyle = EyeStyle(PanelTexture.Create(new Color32(16, 42, 44, 235), new Color32(70, 140, 130, 255), new Color32(8, 22, 24, 255)));
            _eyeStyleHover = EyeStyle(PanelTexture.Create(new Color32(28, 66, 68, 245), new Color32(120, 210, 190, 255), new Color32(8, 22, 24, 255)));
        }

        bool on = Feldueberblick.An;
        float ui = Screen.height / 1080f;
        float w = Mathf.Round(84f * ui), h = Mathf.Round(60f * ui), gap = Mathf.Round(8f * ui);
        var r = new Rect(Mathf.Round((Screen.width - w) / 2f), Mathf.Round(Feldueberblick.TitelOben(cam) - h - gap), w, h);
        Feldueberblick.Gezeichnet(r);
        GUI.color = Color.white;
        GUI.Box(r, "", Hover(r) ? _eyeStyleHover : _eyeStyle);
        float ew = Mathf.Round(56f * ui), eh = Mathf.Round(35f * ui);
        GUI.color = on ? ButtonOn : Color.white;
        GUI.DrawTexture(Snap(new Rect(r.center.x - ew / 2f, r.center.y - eh / 2f, ew, eh)), _eye);
        GUI.color = Color.white;
        if (on) DrawOverviewLegend(r, ui, gap);
    }

    private static GUIStyle EyeStyle(Texture2D background)
    {
        var style = new GUIStyle();
        style.normal.background = background;
        style.border = new RectOffset(4, 4, 4, 4);
        return style;
    }

    private void DrawOverviewLegend(Rect button, float ui, float gap)
    {
        bool de = Spielsprache.Deutsch;
        int used = _used.Count + _same.Count; // Felder mit derselben Karte wie unter der Maus sind grün statt gelb
        var texts = new[] { $"{(de ? "Belegt" : "Occupied")}: {used}", $"{(de ? "Frei" : "Free")}: {_free.Count}", $"{(de ? "Gesperrt" : "Locked")}: {_blocked.Count}" };
        var colors = new[] { _cUsed, _cFree, _cBlocked };

        int oldSize = _textStyle.fontSize;
        var oldAlign = _textStyle.alignment;
        _textStyle.fontSize = Mathf.RoundToInt(16f * ui);
        _textStyle.alignment = TextAnchor.MiddleLeft;
        float h = Mathf.Round(34f * ui), iconW = Mathf.Round(28f * ui), pad = Mathf.Round(14f * ui), w = pad;
        var widths = new float[texts.Length];
        for (int i = 0; i < texts.Length; i++)
        {
            widths[i] = Mathf.Ceil(_textStyle.CalcSize(new GUIContent(texts[i])).x);
            w += iconW + gap + widths[i] + pad;
        }
        var box = new Rect(Mathf.Round(button.center.x - w / 2f), button.y - gap - h, w, h);
        GUI.Box(box, "", _eyeStyle);
        float x = box.x + pad;
        for (int i = 0; i < texts.Length; i++)
        {
            GUI.color = colors[i];
            if (_diamond != null) GUI.DrawTexture(new Rect(x, box.center.y - iconW / 4f, iconW, iconW / 2f), _diamond);
            GUI.color = Color.white;
            x += iconW + gap;
            SharpLabel(new Rect(x, box.y, widths[i] + 2f, h), texts[i], _textStyle);
            x += widths[i] + pad;
        }
        _textStyle.fontSize = oldSize;
        _textStyle.alignment = oldAlign;
    }

    // ---------- Schaltfläche ----------

    private GUIStyle _buttonStyle, _smallButtonStyle, _shadowStyle;
    private Rect _btnEnemy, _btnOwn, _btnVictory, _btnBattle, _btnPercent, _btnCompare, _btnRed, _btnLabels, _btnIso, _btnInfo;
    private Rect _btnToggle, _btnStarMinus, _btnStarPlus, _btnTextMinus, _btnTextPlus, _btnLeft, _btnUp, _btnDown, _btnRight, _btnCenter, _btnColors, _btnMarks, _btnHints; // GUI-Koordinaten (y nach unten)

    private void DrawStepper(float x, float y, float h, string caption, float value, ref Rect minus, ref Rect plus, float gap)
    {
        int old = _textStyle.fontSize;
        var oldAlign = _textStyle.alignment;
        _textStyle.fontSize = Mathf.Max(8, _buttonStyle.fontSize - 1);
        _textStyle.alignment = TextAnchor.MiddleLeft;
        float cw = Mathf.Round(_textStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Schrift" : "Text"))).x + gap);
        var cr = new Rect(x, y, cw, h);
        SharpLabel(new Rect(cr.x + 1f, cr.y + 1f, cr.width, cr.height), caption, ShadowStyle());
        SharpLabel(cr, caption, _textStyle);

        minus = new Rect(cr.xMax, y, h, h);
        GUI.Box(minus, "-", Hover(minus) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);

        _textStyle.alignment = TextAnchor.MiddleCenter;
        string pct = Mathf.RoundToInt(value * 100) + PercentMode.Einheit("%");
        float pw = Mathf.Round(_textStyle.CalcSize(new GUIContent("300 %")).x + 2f * gap);
        var pr = new Rect(minus.xMax, y, pw, h);
        SharpLabel(new Rect(pr.x + 1f, pr.y + 1f, pr.width, pr.height), pct, ShadowStyle());
        SharpLabel(pr, pct, _textStyle);

        plus = new Rect(pr.xMax, y, h, h);
        GUI.Box(plus, "+", Hover(plus) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);

        _textStyle.fontSize = old;
        _textStyle.alignment = oldAlign;
    }
    private float _buttonsSeenAt = -10f;             // wann die Schaltflächen zuletzt gezeichnet wurden
    private float _battleButtonSeenAt = -1f;
    private readonly Dictionary<GUIStyle, GUIStyle> _hoverStyles = new();

    private static Vector2 MouseGui()
    {
        var m = Input.mousePosition;
        return new Vector2(m.x, Screen.height - m.y);
    }

    private static bool Hover(Rect r) => r.Contains(MouseGui());

    private GUIStyle HoverStyle(GUIStyle baseStyle)
    {
        if (!_hoverStyles.TryGetValue(baseStyle, out var h) || h == null)
        {
            h = new GUIStyle(baseStyle);
            h.normal.background = _btnBgHover;
            _hoverStyles[baseStyle] = h;
        }
        h.fontSize = baseStyle.fontSize;
        h.padding = baseStyle.padding;
        return h;
    }

    // _visible ist der Hauptschalter (F10) für alles samt Feldmarkierungen, darunter lassen sich Namens- und Sternenfeld einzeln schalten.
    private bool LabelsOn => _visible && S.ShowLabels.Value;
    private bool StarsOn => _visible && S.ShowStars.Value;
    private bool ComparisonOn => _visible && S.Comparison.Value;

    /// <summary>F10: alles ausblenden bzw. wieder einblenden. Sind beide Felder einzeln abgeschaltet, kommen beide zurück.</summary>
    private void ToggleAll()
    {
        if (LabelsOn || StarsOn || ComparisonOn) { _visible = false; return; }
        _visible = true;
        if (S.ShowLabels.Value || S.ShowStars.Value || S.Comparison.Value) return;
        S.ShowLabels.Value = true;
        S.ShowStars.Value = true;
    }

    /// <summary>Knöpfe "Name/Typ" und "Stufen": genau dieses eine Feld umschalten.</summary>
    private void ToggleField(bool labels)
    {
        if (!_visible)
        {
            // Alles war per F10 aus: nur das angeklickte Feld einschalten.
            _visible = true;
            S.ShowLabels.Value = labels;
            S.ShowStars.Value = !labels;
            S.Comparison.Value = false;
        }
        else if (labels) S.ShowLabels.Value = !S.ShowLabels.Value;
        else S.ShowStars.Value = !S.ShowStars.Value;
        _nextRefresh = 0f;
        _lastMenu = "-";
        Plugin.Logger.LogInfo($"Name/Typ: {(LabelsOn ? "an" : "aus")}, Stufen: {(StarsOn ? "an" : "aus")} (Schaltfläche)");
    }

    /// <summary>Knopf "Vergleich Gesundheit und Schaden".</summary>
    private void ToggleComparison()
    {
        if (!_visible)
        {
            // Wie bei den anderen Knöpfen: War alles per F10 aus, erscheint nur das Angeklickte.
            _visible = true;
            S.ShowLabels.Value = S.ShowStars.Value = false;
            S.Comparison.Value = true;
        }
        else S.Comparison.Value = !S.Comparison.Value;
        _nextRefresh = 0f;
        _lastMenu = "-";
        Plugin.Logger.LogInfo("Vergleich Gesundheit und Schaden: " + (ComparisonOn ? "an" : "aus"));
    }

    /// <summary>Mausklick auf die Schaltflächen auswerten (aus Update aufgerufen).</summary>
    private void HandleButtonClicks()
    {
        if (!Input.GetMouseButtonDown(0) || Verlassen.Laeuft) return;
        if (Feldueberblick.MausAufKnopf)
        {
            _expansion = IsExpansionMode();
            Feldueberblick.Setzen(_expansion && !Feldueberblick.An, _expansion);
            _nextPlacingCheck = 0f; // Markierungen sofort umstellen
            return;
        }
        if (!S.ShowButton.Value) return;
        var p = MouseGui();
        if (Time.realtimeSinceStartup - _battleButtonSeenAt <= 0.5f && _btnBattle.Contains(p)) { Truppenwerte.Umschalten(); return; } // auch im Kampf
        if (Time.realtimeSinceStartup - _buttonsSeenAt > 0.5f) return; // gerade nicht sichtbar
        if (_btnPercent.Contains(p)) PercentMode.Toggle(" (Schaltfläche)");
        else if (_btnCompare.Contains(p)) ToggleComparison();
        else if (_btnRed.Contains(p)) Roteffekt.Umschalten();
        else if (_btnHints.Contains(p))
        {
            S.ButtonHints.Value = !S.ButtonHints.Value;
            Plugin.Logger.LogInfo("Maus-Over-Beschreibung: " + (S.ButtonHints.Value ? "an" : "aus"));
        }
        else if (_btnEnemy.Contains(p)) Gegnervorschau.Umschalten();
        else if (_btnOwn.Contains(p)) EigeneArmee.Umschalten();
        else if (_btnVictory.Contains(p)) SiegInfo.Umschalten();
        else if (_btnLabels.Contains(p)) ToggleField(labels: true);
        else if (_btnToggle.Contains(p)) ToggleField(labels: false);
        else if (_btnIso.Contains(p))
        {
            S.Isometric.Value = !S.Isometric.Value;
            Plugin.Logger.LogInfo("Isometrische Ansicht: " + (S.Isometric.Value ? "an" : "aus"));
        }
        else if (_btnInfo.Contains(p))
        {
            S.ShowBuildingValues.Value = !S.ShowBuildingValues.Value;
            Plugin.Logger.LogInfo("Zusätzliche Infos beim Mausover: " + (S.ShowBuildingValues.Value ? "an" : "aus"));
        }
        else if (_btnStarMinus.Contains(p)) StepScale(S.Scale, -1);
        else if (_btnStarPlus.Contains(p)) StepScale(S.Scale, +1);
        else if (_btnTextMinus.Contains(p)) StepScale(S.TextScale, -1);
        else if (_btnTextPlus.Contains(p)) StepScale(S.TextScale, +1);
        else if (_btnLeft.Contains(p)) StepOffset(-1, 0);
        else if (_btnRight.Contains(p)) StepOffset(+1, 0);
        else if (_btnUp.Contains(p)) StepOffset(0, -1);
        else if (_btnDown.Contains(p)) StepOffset(0, +1);
        else if (_btnCenter.Contains(p)) { S.ActiveOffsetX.Value = 0f; S.ActiveOffsetY.Value = 0f; LogOffset(); }
        else if (_btnMarks.Contains(p))
        {
            S.Marking.Value = S.Marking.Value switch { MarkingMode.WieBisher => MarkingMode.Immer, MarkingMode.Immer => MarkingMode.Aus, _ => MarkingMode.WieBisher };
            _nextPlacingCheck = 0f;
            Plugin.Logger.LogInfo("Feldmarkierungen: " + S.Marking.Value);
        }
        else if (_btnColors.Contains(p))
        {
            S.TypeColorModeCfg.Value = (TypeColorMode)(((int)S.TypeColorModeCfg.Value + 1) % 4);
            _kindPanels.Clear();
            Plugin.Logger.LogInfo("Farben nach Kartenart: " + S.TypeColorModeCfg.Value);
        }
    }

    private GUIStyle ShadowStyle()
    {
        if (_shadowStyle == null) _shadowStyle = new GUIStyle(_textStyle);
        _shadowStyle.font = _textStyle.font;
        _shadowStyle.fontSize = _textStyle.fontSize;
        _shadowStyle.alignment = _textStyle.alignment;
        _shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        return _shadowStyle;
    }
    private Texture2D _btnBg, _btnBgHover;

    /// <summary>Größenstufen, die über die Schaltflächen − und + gewählt werden.</summary>
    private static readonly float[] ScaleSteps = { 0.25f, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f };

    /// <summary>Gesamtfaktor: Größe aus der Konfig, auf Wunsch mal Auflösung (Bezug 1080p).</summary>
    private static float EffectiveScale()
    {
        float f = Mathf.Clamp(S.Scale.Value, 0.25f, 4f);
        if (S.AutoScale.Value) f *= Mathf.Clamp(Screen.height / 1080f, 0.6f, 3f);
        return f;
    }

    /// <summary>Schriftgröße: eigener Faktor (SchriftGroesse), auf Wunsch mal Auflösung.</summary>
    private static float TextScaleEff()
    {
        float f = Mathf.Clamp(S.TextScale.Value, 0.25f, 4f);
        if (S.AutoScale.Value) f *= Schrift.Aufloesung; // gemeinsame Regel aller Mods: unter 1080p schrumpft Schrift weniger
        return f;
    }

    private static void StepScale(ConfigEntry<float> entry, int dir)
    {
        float cur = entry.Value;
        int idx = 0;
        float best = float.MaxValue;
        for (int i = 0; i < ScaleSteps.Length; i++)
        {
            float d = Mathf.Abs(ScaleSteps[i] - cur);
            if (d < best) { best = d; idx = i; }
        }
        // Liegt der aktuelle Wert zwischen zwei Stufen, zur nächsten Stufe in Klickrichtung springen.
        if (dir > 0 && ScaleSteps[idx] <= cur + 0.001f) idx++;
        else if (dir < 0 && ScaleSteps[idx] >= cur - 0.001f) idx--;
        idx = Mathf.Clamp(idx, 0, ScaleSteps.Length - 1);
        entry.Value = ScaleSteps[idx]; // BepInEx speichert die Konfig dabei automatisch
        LogSizes();
    }

    private const float OffsetStep = 0.02f; // 2 % der Feldgröße pro Klick

    private static void StepOffset(int dx, int dy)
    {
        if (dx != 0) S.ActiveOffsetX.Value = Mathf.Clamp(Mathf.Round((S.ActiveOffsetX.Value + dx * OffsetStep) * 100f) / 100f, -0.5f, 0.5f);
        if (dy != 0) S.ActiveOffsetY.Value = Mathf.Clamp(Mathf.Round((S.ActiveOffsetY.Value + dy * OffsetStep) * 100f) / 100f, -0.5f, 0.5f);
        LogOffset();
    }

    private static void LogOffset()
        => Plugin.Logger.LogInfo($"Lage: rechts {Mathf.RoundToInt(S.ActiveOffsetX.Value * 100)} %, unten {Mathf.RoundToInt(S.ActiveOffsetY.Value * 100)} % der Feldgröße");

    /// <summary>Zeile "Lage" mit vier Pfeilknöpfen und einem Knopf zum Zurücksetzen.</summary>
    private void DrawMoveRow(float x, float y, float h, float gap)
    {
        int old = _textStyle.fontSize;
        var oldAlign = _textStyle.alignment;
        _textStyle.fontSize = Mathf.Max(8, _buttonStyle.fontSize - 1);
        _textStyle.alignment = TextAnchor.MiddleLeft;
        float cw = Mathf.Round(_textStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Schrift" : "Text"))).x + gap);
        var cr = new Rect(x, y, cw, h);
        SharpLabel(new Rect(cr.x + 1f, cr.y + 1f, cr.width, cr.height), (Spielsprache.Deutsch ? "Lage" : "Position"), ShadowStyle());
        SharpLabel(cr, (Spielsprache.Deutsch ? "Lage" : "Position"), _textStyle);
        _textStyle.fontSize = old;
        _textStyle.alignment = oldAlign;

        // Wie die Pfeiltasten einer Tastatur:      [^]
        //                                       [<][v][>]
        //                                       [Standard]
        float step = h + Mathf.Round(gap * 0.5f);
        Rect Btn(float bx, float by, float bw, string t)
        {
            var b = new Rect(bx, by, bw, h);
            GUI.Box(b, t, Hover(b) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
            return b;
        }
        float x0 = cr.xMax;
        _btnUp = Btn(x0 + step, y, h, "");
        _btnLeft = Btn(x0, y + step, h, "");
        _btnDown = Btn(x0 + step, y + step, h, "");
        _btnRight = Btn(x0 + 2f * step, y + step, h, "");
        if (Event.current.type == EventType.Repaint)
        {
            // Klassische Pfeile (gefüllte Dreiecke) statt ^ < v >
            DrawArrow(_btnUp, 0); DrawArrow(_btnLeft, 1); DrawArrow(_btnDown, 2); DrawArrow(_btnRight, 3);
        }
        _btnCenter = Btn(x0, y + 2f * step, 2f * step + h, (Spielsprache.Deutsch ? "Standard" : "Default"));

    }

    /// <summary>Gefülltes Dreieck in einem Knopf, aus schmalen Streifen. dir: 0 hoch, 1 links, 2 runter, 3 rechts.</summary>
    private void DrawArrow(Rect b, int dir)
    {
        float size = Mathf.Round(b.height * 0.42f);
        var c = Hover(b) ? new Color(0.95f, 0.76f, 0.19f) : Color.white;
        int steps = Mathf.Max(4, Mathf.RoundToInt(size));
        float cx = b.center.x, cy = b.center.y;
        var tex = Texture2D.whiteTexture;
        for (int pass = 0; pass < 2; pass++)
        {
            GUI.color = pass == 0 ? new Color(0f, 0f, 0f, 0.5f) : c;
            float o = pass == 0 ? 1f : 0f;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 1f) / steps;               // 0 an der Spitze, 1 an der Grundlinie
                float len = size * t;                      // Breite der Zeile
                float th = size / steps + 0.5f;
                float d = -size / 2f + size * i / steps;   // Abstand von der Mitte in Pfeilrichtung (Spitze vorn)
                Rect r = dir switch
                {
                    0 => new Rect(cx - len / 2f, cy + d, len, th),
                    2 => new Rect(cx - len / 2f, cy - d - th, len, th),
                    1 => new Rect(cx + d, cy - len / 2f, th, len),
                    _ => new Rect(cx - d - th, cy - len / 2f, th, len),
                };
                r.x += o; r.y += o;
                GUI.DrawTexture(Snap(r), tex);
            }
        }
        GUI.color = Color.white;
    }

    /// <summary>Dünner Trennbalken zwischen den Schaltergruppen links.</summary>
    private void DrawDivider(float x, float y, float w, float ui)
    {
        if (Event.current.type != EventType.Repaint) return;
        float th = Mathf.Max(1f, Mathf.Round(2f * ui));
        var r = Snap(new Rect(x, y - th / 2f, w, th));
        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), Texture2D.whiteTexture);
        GUI.color = new Color(0.47f, 0.82f, 0.75f, 0.8f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static void LogSizes()
        => Plugin.Logger.LogInfo($"Größe: Schrift {Mathf.RoundToInt(S.TextScale.Value * 100)} %, Sterne {Mathf.RoundToInt(S.Scale.Value * 100)} %"
            + (S.AutoScale.Value ? $" (mal {Screen.height / 1080f:0.00} wegen Auflösung {Screen.width}x{Screen.height})" : ""));

    /// <summary>Hinweis unter den Knöpfen oben rechts, ohne Knöpfe direkt unter den Tempo-Schaltern. Unabhängig von F10.</summary>
    private void DrawVictoryInfo()
    {
        if (!SiegInfo.Sichtbar) return;
        EnsureResources();
        var tempo = TempoSchalter.UntenRechts();
        if (TempoSchalter.ErklaerungOffen) return;
        float gap = 8f * Schrift.Aufloesung;
        bool knoepfe = S.ShowButton.Value && _btnBattle.height > 0f;
        SiegInfo.Zeichnen(_gameFont, new Vector2(tempo.x, (knoepfe ? _btnBattle.yMax : tempo.y) + gap));
    }

    private float _leftSize = 1f; // Größe der Schalter links, kleiner als 1 nur, wenn sie sonst Felder verdecken

    /// <summary>Größte lesbare Größe suchen, bei der die Schalter links kein Feld verdecken und nicht unten aus dem Bild ragen. Sie gilt ab dem nächsten Bild.</summary>
    private void FitLeftButtons()
    {
        if (Event.current.type != EventType.Repaint) return;
        float drawn = _leftSize, size = 1f;
        foreach (float g in Spielfeld.Groessen)
        {
            if (!Spielfeld.Lesbar(g, 16f * 0.85f * Schrift.Aufloesung)) break;
            size = g;
            if (Free(_btnLabels) && Free(_btnToggle) && Free(_btnIso) && Free(_btnInfo) && Free(_btnStarPlus) && Free(_btnTextPlus) && Free(_btnRight) && Free(_btnPercent) && Free(_btnCompare) && Free(_btnColors) && Free(_btnMarks) && Free(_btnRed) && Free(_btnHints)) break;

            // Die Spalte wächst und schrumpft von der linken oberen Ecke aus.
            bool Free(Rect r) => r.width <= 0f || _btnLabels.y + (r.yMax - _btnLabels.y) * g / drawn <= Screen.height && Spielfeld.Frei(new Rect(_btnLabels.x + (r.x - _btnLabels.x) * g / drawn, _btnLabels.y + (r.y - _btnLabels.y) * g / drawn, r.width * g / drawn, r.height * g / drawn));
        }
        _leftSize = size;
    }

    private void DrawToggleButton()
    {
        bool inRun;
        try { inRun = GameplayUI.Instance != null; } catch { inRun = false; }
        if (!inRun) return;

        EnsureResources();
        // Bedienfeld: gemeinsame Auflösungsregel aller Mods, etwas kleiner, weil es neben den Erlassen des Spiels steht
        float ui = Schrift.Aufloesung * 0.85f * _leftSize;
        if (_buttonStyle == null)
        {
            _btnBg = PanelTexture.Create(new Color32(18, 46, 48, 235), new Color32(70, 150, 140, 255), new Color32(8, 22, 24, 255));
            _btnBgHover = PanelTexture.Create(new Color32(28, 66, 68, 245), new Color32(120, 210, 190, 255), new Color32(8, 22, 24, 255));
            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.normal.background = _btnBg;
            _buttonStyle.hover.background = _btnBgHover;
            _buttonStyle.active.background = _btnBgHover;
            _buttonStyle.focused.background = _btnBg;
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = new Color(0.95f, 0.76f, 0.19f);
            _buttonStyle.border = new RectOffset(4, 4, 4, 4);
            _buttonStyle.alignment = TextAnchor.MiddleLeft;
            _buttonStyle.wordWrap = false;
            if (_gameFont != null) _buttonStyle.font = _gameFont;
        }
        _buttonStyle.fontSize = (int)Mathf.Round(16f * ui);
        float pad = Mathf.Round(8f * ui);
        float icon = Mathf.Round(18f * ui);
        _buttonStyle.padding = new RectOffset((int)(pad * 2f + icon), (int)pad, 0, 0);

        bool de = Spielsprache.Deutsch;
        string labelsText = LabelsOn ? (de ? "Name/Typ: an" : "Name/type: on") : (de ? "Name/Typ: aus" : "Name/type: off");
        string text = StarsOn ? (de ? "Stufen: an" : "Levels: on") : (de ? "Stufen: aus" : "Levels: off");
        string isoText = S.Isometric.Value ? (de ? "Iso-Ansicht: an" : "Iso view: on") : (de ? "Iso-Ansicht: aus" : "Iso view: off");
        string infoText = S.ShowBuildingValues.Value ? (de ? "Maus-Info: an" : "Hover info: on") : (de ? "Maus-Info: aus" : "Hover info: off");
        float w = 0f;
        foreach (var s in de ? new[] { "Name/Typ: aus", "Stufen: aus", "Iso-Ansicht: aus", "Maus-Info: aus" } : new[] { "Name/type: off", "Levels: off", "Iso view: off", "Hover info: off" })
            w = Mathf.Max(w, Mathf.Round(_buttonStyle.CalcSize(new GUIContent(s)).x + 2f));
        float h = Mathf.Round(34f * ui);
        float x = Mathf.Round(Mathf.Clamp01(S.ButtonX.Value) * Screen.width);
        float y = Mathf.Round(Mathf.Clamp01(S.ButtonY.Value) * Screen.height);
        float erlasse = Erlassspalte.Rechts;
        if (erlasse > 0f) x = Mathf.Max(x, Mathf.Round(erlasse + 45f * ui)); // auch die Stapelzahl am Erlass bleibt frei
        x = Mathf.Min(x, Screen.width - w); y = Mathf.Min(y, Screen.height - h);
        if (Erlassspalte.MausDarauf && _smallButtonStyle != null)
        {
            DrawTopRightButtons(); // links ist jetzt Platz für die Erklärung des Erlasses
            return;
        }
        var r = new Rect(x, y, w, h);

        // Klicks werten wir selbst in Update() aus (Input.GetMouseButtonDown), weil das Spiel
        // die Mausereignisse von IMGUI-Schaltflächen nicht zuverlässig durchreicht.
        float step = h + Mathf.Round(6f * ui);
        _btnLabels = r;
        _btnToggle = new Rect(x, y + step, w, h);
        _btnIso = new Rect(x, y + 2f * step, w, h);
        _btnInfo = new Rect(x, y + 3f * step, w, h);
        if (Event.current.type == EventType.Repaint) _buttonsSeenAt = Time.realtimeSinceStartup;
        GUI.Box(_btnLabels, labelsText, Hover(_btnLabels) ? HoverStyle(_buttonStyle) : _buttonStyle);
        GUI.Box(_btnToggle, text, Hover(_btnToggle) ? HoverStyle(_buttonStyle) : _buttonStyle);
        GUI.Box(_btnIso, isoText, Hover(_btnIso) ? HoverStyle(_buttonStyle) : _buttonStyle);
        GUI.Box(_btnInfo, infoText, Hover(_btnInfo) ? HoverStyle(_buttonStyle) : _buttonStyle);

        if (_smallButtonStyle == null)
        {
            _smallButtonStyle = new GUIStyle(_buttonStyle);
            _smallButtonStyle.alignment = TextAnchor.MiddleCenter;
            _smallButtonStyle.padding = new RectOffset(0, 0, 0, 0);
        }
        _smallButtonStyle.fontSize = _buttonStyle.fontSize + 2;

        // Darunter: Sterne [-] 100 % [+], Schrift [-] 100 % [+] und die Pfeile für die Lage
        float gap = Mathf.Round(4f * ui);
        float rowH = Mathf.Round(h * 0.8f);
        float sy = _btnInfo.yMax + Mathf.Round(8f * ui);
        DrawStepper(x, sy, rowH, (Spielsprache.Deutsch ? "Sterne" : "Stars"), S.Scale.Value, ref _btnStarMinus, ref _btnStarPlus, gap);
        sy += rowH + Mathf.Round(gap * 0.5f);
        DrawStepper(x, sy, rowH, (Spielsprache.Deutsch ? "Schrift" : "Text"), S.TextScale.Value, ref _btnTextMinus, ref _btnTextPlus, gap);
        sy += rowH + gap;
        DrawMoveRow(x, sy, rowH, gap);
        sy = _btnCenter.yMax;

        // Darunter: Werte als Zahl oder in Prozent vom besten Feld
        string ptext = PercentMode.On ? (Spielsprache.Deutsch ? "Werte: %" : "Values: %") : (Spielsprache.Deutsch ? "Werte: Zahl" : "Values: number");
        float pw = Mathf.Round(_buttonStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Werte: Zahl" : "Values: number"))).x + 2f);
        // Trennbalken zwischen den Gruppen: Statusanzeige | Werte | Felder
        float sp = Mathf.Round(9f * ui);
        float colW = Mathf.Max(w, Mathf.Max(_btnStarPlus.xMax, _btnTextPlus.xMax, _btnRight.xMax) - x);
        colW = Mathf.Max(colW, Mathf.Round(_smallButtonStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Felder: normal" : "Plots: normal"))).x + 2f * pad));
        DrawDivider(x, sy + sp, colW, ui);
        _btnPercent = new Rect(x, Mathf.Min(sy + 2f * sp, Screen.height - 3f * h - 4f * sp), Mathf.Max(w, Mathf.Min(pw, w * 1.05f)), h);
        GUI.Box(_btnPercent, ptext, Hover(_btnPercent) ? HoverStyle(_buttonStyle) : _buttonStyle);
        DrawButtonLetter(_btnPercent, "%", PercentMode.On, pad, icon);
        DrawButtonLetter(_btnLabels, "A", LabelsOn, pad, icon);
        DrawButtonLetter(_btnInfo, "i", S.ShowBuildingValues.Value, pad, icon);

        // Darunter: Farben nach Kartenart und Feldmarkierungen
        {
            float bw = Mathf.Max(_btnPercent.width, Mathf.Round(_smallButtonStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Felder: normal" : "Plots: normal"))).x + 2f * pad));
            bw = Mathf.Max(bw, Mathf.Round(_smallButtonStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Farben nach Typ:" : "Colors by type:"))).x + 2f * pad));
            bw = Mathf.Max(bw, Mathf.Round(_smallButtonStyle.CalcSize(new GUIContent((Spielsprache.Deutsch ? "Vergleich Gesundheit" : "Compare health"))).x + 2f * pad));
            // Zweizeilig, damit die Spalte nicht breiter wird
            _btnCompare = new Rect(x, _btnPercent.yMax + Mathf.Round(6f * ui), bw, Mathf.Round(h * 1.55f));
            GUI.Box(_btnCompare, (Spielsprache.Deutsch ? "Vergleich Gesundheit\nund Schaden: " : "Compare health\nand damage: ") + (ComparisonOn ? (Spielsprache.Deutsch ? "an" : "on") : (Spielsprache.Deutsch ? "aus" : "off")),
                Hover(_btnCompare) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
            DrawDivider(x, _btnCompare.yMax + sp, colW, ui);
            float by = _btnCompare.yMax + 2f * sp;
            // Zweizeilig, damit die Spalte nicht breiter wird
            _btnColors = new Rect(x, by, bw, Mathf.Round(h * 1.55f));
            int variant = (int)S.TypeColorModeCfg.Value;
            GUI.Box(_btnColors, (Spielsprache.Deutsch ? "Farben nach Typ:\n" : "Colors by type:\n") + (variant == 0 ? (Spielsprache.Deutsch ? "Aus" : "Off") : (Spielsprache.Deutsch ? "Variante #" : "Variant #") + variant),
                Hover(_btnColors) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
            by = _btnColors.yMax + Mathf.Round(6f * ui);
            _btnMarks = new Rect(x, by, bw, h);
            GUI.Box(_btnMarks, S.Marking.Value switch { MarkingMode.Immer => (Spielsprache.Deutsch ? "Felder: immer" : "Plots: always"), MarkingMode.Aus => (Spielsprache.Deutsch ? "Felder: aus" : "Plots: off"), _ => (Spielsprache.Deutsch ? "Felder: normal" : "Plots: normal") }, Hover(_btnMarks) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
            DrawDivider(x, _btnMarks.yMax + sp, colW, ui);
            // Eigene Gruppe: rote Färbung im Endlosmodus, dieselbe Einstellung wie in den Optionen des Spiels
            _btnRed = default;
            if (Roteffekt.An is bool red)
            {
                _btnRed = new Rect(x, _btnMarks.yMax + 2f * sp, bw, h);
                GUI.Box(_btnRed, red ? (Spielsprache.Deutsch ? "Roteffekt: an" : "Red effect: on") : (Spielsprache.Deutsch ? "Roteffekt: aus" : "Red effect: off"), Hover(_btnRed) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
                DrawDivider(x, _btnRed.yMax + sp, colW, ui);
            }
            // Zweizeilig, damit die Spalte nicht breiter wird. Bewusst ohne eigene Beschreibung.
            float hy = (_btnRed.height > 0f ? _btnRed : _btnMarks).yMax + 2f * sp;
            _btnHints = new Rect(x, hy, bw, Mathf.Round(h * 1.55f));
            GUI.Box(_btnHints, (Spielsprache.Deutsch ? "Maus-Over-\nBeschreibung: " : "Hover\ndescriptions: ") + (S.ButtonHints.Value ? (Spielsprache.Deutsch ? "an" : "on") : (Spielsprache.Deutsch ? "aus" : "off")),
                Hover(_btnHints) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
        }
        if (Event.current.type == EventType.Repaint)
        {
            DrawButtonIcon(_btnToggle, _star, StarsOn, pad, icon, icon);
            if (_diamond == null) _diamond = DiamondTexture.Create(128, 64);
            DrawButtonIcon(_btnIso, _diamond, S.Isometric.Value, pad, icon, icon * 0.6f);
            GUI.color = Color.white;
        }
        FitLeftButtons();
        DrawTopRightButtons();
    }

    /// <summary>
    /// Knöpfe für die Tafeln vor dem Kampf und den Hinweis auf sichere Siege, oben rechts unter den Tempo-Schaltern.
    /// </summary>
    private void DrawTopRightButtons(bool nurKampf = false)
    {
        bool de = Spielsprache.Deutsch;
        float ui = Schrift.Aufloesung;
        float h = Mathf.Round(34f * ui), pad = Mathf.Round(8f * ui);
        _smallButtonStyle.fontSize = (int)Mathf.Round(16f * ui) + 2;
        var tempo = TempoSchalter.UntenRechts();
        _btnEnemy = _btnOwn = _btnVictory = _btnBattle = default;
        if (!TempoSchalter.ErklaerungOffen)
        {
            float ew = 0f, ey = Mathf.Round(tempo.y + 8f * ui), abstand = Mathf.Round(6f * ui);
            bool links = true;
            foreach (var name in de ? new[] { "Gegner-Info", "Armee-Info", "Sieg-Info", "Live Kampf-Info" } : new[] { "Enemy info", "Army info", "Victory info", "Live battle info" })
                ew = Mathf.Max(ew, Mathf.Round(_smallButtonStyle.CalcSize(new GUIContent(name + (de ? ": aus" : ": off"))).x + 2f * pad));
            _btnEnemy = SwitchButton(de ? "Gegner-Info" : "Enemy info", S.EnemyPreview.Value);
            _btnOwn = SwitchButton(de ? "Armee-Info" : "Army info", S.OwnPreview.Value);
            _btnVictory = SwitchButton(de ? "Sieg-Info" : "Victory info", S.VictoryInfo.Value);
            _btnBattle = SwitchButton(de ? "Live Kampf-Info" : "Live battle info", S.BattleInfo.Value, imKampf: true);
            if (Event.current.type == EventType.Repaint) _battleButtonSeenAt = Time.realtimeSinceStartup;

            // Zwei Spalten zu je zwei Knöpfen. Im Kampf bleibt nur der Knopf dafür stehen, an derselben Stelle wie sonst.
            Rect SwitchButton(string name, bool on, bool imKampf = false)
            {
                var b = new Rect(Mathf.Round(tempo.x - ew) - (links ? ew + abstand : 0f), ey, ew, h);
                if (!nurKampf || imKampf) GUI.Box(b, name + (on ? (de ? ": an" : ": on") : (de ? ": aus" : ": off")), Hover(b) ? HoverStyle(_smallButtonStyle) : _smallButtonStyle);
                if (!links) ey = b.yMax + abstand;
                links = !links;
                return b;
            }
        }
    }

    private GUIStyle _hintStyle;

    /// <summary>Kurze Beschreibung zu dem Knopf unter der Maus: links rechts daneben, oben rechts darunter.</summary>
    private void DrawButtonHint()
    {
        if (Event.current.type != EventType.Repaint || !S.ShowButton.Value || !S.ButtonHints.Value) return;
        string text = null;
        Rect button = default;
        bool left = false;
        float now = Time.realtimeSinceStartup;
        if (now - _battleButtonSeenAt <= 0.1f && Hover(_btnBattle)) (button, text) = (_btnBattle, BattleHint()); // auch im Kampf
        else if (now - _buttonsSeenAt <= 0.1f) (button, text, left) = HintUnderMouse();
        if (text == null) return;

        EnsureResources();
        if (_hintStyle == null)
        {
            _hintStyle = Gegnervorschau.Stil(_gameFont, Color.white, TextAnchor.UpperLeft);
            _hintStyle.wordWrap = true;
        }
        float ui = Schrift.Aufloesung;
        _hintStyle.fontSize = Mathf.RoundToInt(15f * ui);
        float rand = Mathf.Round(10f * ui), innen = Mathf.Round(300f * ui), abstand = Mathf.Round(6f * ui);
        float h = Mathf.Ceil(_hintStyle.CalcHeight(new GUIContent(text), innen)), w = innen + 2f * rand;
        float x = left ? button.xMax + abstand : button.xMax - w, y = left ? button.y : button.yMax + abstand;
        h += 2f * rand;
        var tafel = new Rect(Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - w)), Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - h)), w, h);
        GUI.Box(tafel, "", Gegnervorschau.Feld);
        Gegnervorschau.Schreiben(new Rect(tafel.x + rand, tafel.y + rand, innen, h - 2f * rand), text, _hintStyle);
    }

    private static string BattleHint() => Spielsprache.Deutsch
        ? "Zeigt im Kampf laufend Leben, Schaden und Gesamtstärke unter den Balken.\nAuf langsamen PCs kann es für die Performance besser sein, die Live-Info auszuschalten."
        : "Keeps health, damage and total strength up to date below the bars during a battle.\nOn slow PCs, turning the live info off can improve performance.";

    /// <summary>Knopf unter der Maus mit seiner Beschreibung, null = keiner. Left = Knopf in der linken Spalte.</summary>
    private (Rect Button, string Text, bool Left) HintUnderMouse()
    {
        bool de = Spielsprache.Deutsch;
        if (Hover(_btnLabels)) return (_btnLabels, de
            ? "Zeigt auf jedem belegten Feld den Namen und die Art der Karte."
            : "Shows the name and type of the card on every occupied plot.", true);
        if (Hover(_btnToggle)) return (_btnToggle, de
            ? "Zeigt auf jedem belegten Feld die Stufe als Sterne, bei Truppen auch die Zahl der Einheiten."
            : "Shows the level as stars on every occupied plot, for troops also the number of units.", true);
        if (Hover(_btnIso)) return (_btnIso, de
            ? "An: Name und Sterne laufen schräg an den Kanten der Felder entlang.\nAus: Sie stehen waagerecht auf den Feldern."
            : "On: name and stars run along the slanted edges of the plots.\nOff: they sit horizontally on the plots.", true);
        if (Hover(_btnInfo)) return (_btnInfo, de
            ? "Zeigt Zusatzinfos, wenn die Maus auf bestimmten Gebäuden steht, z.B. was ein Gebäude bewirkt und bisher bewirkt hat."
            : "Shows extra info while the mouse is over certain buildings, e.g. what a building does and has done so far.", true);
        if (Hover(_btnStarMinus) || Hover(_btnStarPlus)) return (_btnStarPlus, de
            ? "Macht die Sterne auf den Feldern kleiner oder größer."
            : "Makes the stars on the plots smaller or larger.", true);
        if (Hover(_btnTextMinus) || Hover(_btnTextPlus)) return (_btnTextPlus, de
            ? "Macht Name und Art auf den Feldern kleiner oder größer."
            : "Makes name and type on the plots smaller or larger.", true);
        if (Hover(_btnUp) || Hover(_btnLeft) || Hover(_btnDown) || Hover(_btnRight)) return (_btnRight, de
            ? "Verschiebt die Anzeigen auf den Feldern."
            : "Moves the displays on the plots.", true);
        if (Hover(_btnCenter)) return (_btnCenter, de
            ? "Setzt die verschobenen Anzeigen auf ihre normale Lage zurück."
            : "Moves the displays back to their normal position.", true);
        if (Hover(_btnPercent)) return (_btnPercent, de
            ? "Zeigt den Schaden auf den Feldern und die Werte im Info-Fenster als Zahl oder in Prozent vom besten Feld."
            : "Shows the damage on the plots and the values in the info window as numbers or as a percentage of the best plot.", true);
        if (Hover(_btnCompare)) return (_btnCompare, de
            ? "Zeigt auf den Feldern, wie viel Prozent Gesundheit und Schaden sie im Vergleich zum jeweils stärksten Feld haben."
            : "Shows on the plots how much health and damage they have as a percentage of the strongest plot in each.", true);
        if (Hover(_btnColors)) return (_btnColors, de
            ? "Färbt die Anzeigen nach der Art der Karte, z.B. Truppe, Turm oder Gebäude.\nDrei Varianten mit kräftigen, klar verschiedenen Farben stehen zur Wahl."
            : "Colors the displays by card type, e.g. troop, tower or building.\nThere are three variants with vivid, clearly different colors.", true);
        if (Hover(_btnMarks)) return (_btnMarks, de
            ? "Markiert gesperrte Felder rot und freie Felder blau.\nNormal: nur, wenn es gerade hilft, z.B. beim Ziehen einer Karte."
            : "Highlights locked plots in red and free plots in blue.\nNormal: only when it helps, e.g. while dragging a card.", true);
        if (Hover(_btnRed)) return (_btnRed, de
            ? "Schaltet die rote Färbung des Bildes im Endlosmodus ein oder aus. Dieselbe Einstellung steht in den Optionen des Spiels."
            : "Turns the red tint of the picture in endless mode on or off. The same setting is in the game's options.", true);
        if (Hover(_btnEnemy)) return (_btnEnemy, de
            ? "Zeigt vor dem Kampf den gegnerischen König mit Zahl, Leben und Schaden seiner Truppen."
            : "Shows the enemy king before a battle, with the number, health and damage of their troops.", false);
        if (Hover(_btnOwn)) return (_btnOwn, de
            ? "Zeigt vor dem Kampf die Werte deiner Armee und den Vergleich mit dem Gegner." + Lernen.Bericht()
            : "Shows your army's values before a battle, compared with the enemy." + Lernen.Bericht(), false);
        if (Hover(_btnVictory)) return (_btnVictory, de
            ? "Zeigt einen Hinweis, sobald gegnerische Truppen nicht mehr stärker werden (Truppengröße, maximaler Schaden und maximale Gesundheit)."
            : "Shows a note once enemy troops no longer get stronger (army size, maximum damage and maximum health).", false);
        return default;
    }

    /// <summary>Zeichen links in einem Knopf (gelb = an, grau = aus).</summary>
    private void DrawButtonLetter(Rect button, string letter, bool on, float pad, float width)
    {
        int oldSize = _textStyle.fontSize; var oldAlign = _textStyle.alignment; var oldCol = _textStyle.normal.textColor;
        _textStyle.fontSize = _buttonStyle.fontSize + 1;
        _textStyle.alignment = TextAnchor.MiddleCenter;
        var ir = new Rect(button.x + pad, button.y, width, button.height);
        SharpLabel(new Rect(ir.x + 1f, ir.y + 1f, ir.width, ir.height), letter, ShadowStyle());
        _textStyle.normal.textColor = on ? ButtonOn : ButtonOff;
        SharpLabel(ir, letter, _textStyle);
        _textStyle.fontSize = oldSize; _textStyle.alignment = oldAlign; _textStyle.normal.textColor = oldCol;
    }

    /// <summary>Symbol links in einem Knopf (gelb = an, grau = aus).</summary>
    private static void DrawButtonIcon(Rect button, Texture2D tex, bool on, float pad, float width, float height)
    {
        if (tex == null) return;
        var ir = Snap(new Rect(button.x + pad, button.center.y - height / 2f, width, height));
        GUI.color = new Color(0f, 0f, 0f, 0.5f);
        GUI.DrawTexture(new Rect(ir.x + 1f, ir.y + 1f, ir.width, ir.height), tex);
        GUI.color = on ? ButtonOn : ButtonOff;
        GUI.DrawTexture(ir, tex);
    }

    // ---------- Schrift des Spiels ----------

    private Font _gameFont;
    private bool _fontSearched;

    /// <summary>
    /// Sucht die Schrift des Spiels. Das Spiel schreibt mit TextMeshPro; dessen Schriften haben meist
    /// eine zugrundeliegende normale Schrift (sourceFontFile), die IMGUI verwenden kann.
    /// </summary>
    private void FindGameFont()
    {
        if (_fontSearched) return;
        _fontSearched = true;
        var names = new List<string>();
        var candidates = new List<Font>();
        try
        {
            var tmps = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<TMPro.TMP_FontAsset>());
            for (int i = 0; i < tmps.Length; i++)
            {
                var fa = tmps[i].TryCast<TMPro.TMP_FontAsset>();
                if (fa == null) continue;
                Font src = null;
                try { src = fa.sourceFontFile; } catch { }
                names.Add($"{fa.name} (TMP{(src != null ? ", Quelle " + src.name : ", ohne Quelle")})");
                if (src != null && !candidates.Contains(src)) candidates.Add(src);
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("TMP-Schriften nicht lesbar: " + e.Message); }
        try
        {
            var fonts = Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Font>());
            for (int i = 0; i < fonts.Length; i++)
            {
                var f = fonts[i].TryCast<Font>();
                if (f == null) continue;
                if (!names.Contains(f.name)) names.Add(f.name);
                if (!candidates.Contains(f)) candidates.Add(f);
            }
        }
        catch (Exception e) { Plugin.Logger.LogWarning("Schriften nicht lesbar: " + e.Message); }

        Plugin.Logger.LogInfo("Verfügbare Schriften: " + string.Join(", ", names));

        string wanted = (S.FontName.Value ?? "").Trim();
        Font pick = null;
        foreach (var f in candidates)
        {
            string n = f.name ?? "";
            if (wanted.Length > 0)
            {
                if (n.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0) { pick = f; break; }
                continue;
            }
            // Automatisch: keine Unity-Standardschrift, keine Symbol-/Emoji-Schrift.
            string l = n.ToLowerInvariant();
            if (l.Contains("arial") || l.Contains("legacyruntime") || l.Contains("liberation") || l.Contains("emoji") || l.Contains("icon") || l.Contains("symbol")) continue;
            // Schriften ohne dynamische Zeichen (nur fest gebackene Zeichen) taugen nicht für beliebigen Text.
            try { if (!f.dynamic) continue; } catch { }
            pick = f;
            break;
        }
        _gameFont = pick;
        Plugin.Logger.LogInfo(pick != null ? $"Feldanzeige nutzt die Schrift '{pick.name}'." : "Keine passende Spielschrift gefunden, nutze die Standardschrift.");
    }

    private void EnsureResources()
    {
        FindGameFont();
        if (_white == null)
            _white = Texture2D.whiteTexture; // eingebaute weiße Textur, wird per GUI.color eingefärbt
        if (_star == null)
            _star = StarTexture.Create(64, 0f);
        if (_starOutline == null)
            _starOutline = StarTexture.Create(64, 0.22f);
        if (_textStyle == null)
        {
            _textStyle = new GUIStyle(GUI.skin.label);
            _textStyle.alignment = TextAnchor.MiddleLeft;
            _textStyle.fontStyle = FontStyle.Bold;
            _textStyle.wordWrap = false;
            _textStyle.normal.textColor = Color.white;
            _textStyle.padding = new RectOffset(0, 0, 0, 0);
            if (_gameFont != null) { _textStyle.font = _gameFont; _textStyle.fontStyle = FontStyle.Normal; }
        }
    }

    /// <summary>Bildschirm-Rechteck des Feldes (GUI-Koordinaten, y nach unten).</summary>
    private static bool TryGetScreenRect(Camera cam, FieldBadge b, out Rect rect)
    {
        rect = default;
        if (b.HasBounds && ProjectBounds(cam, b.WorldBounds, out rect))
        {
            // Plausibel? Nicht winzig und nicht größer als der Bildschirm.
            if (rect.width >= 12f && rect.height >= 8f && rect.width <= Screen.width && rect.height <= Screen.height)
                return true;
        }

        // Notlösung: Feldmitte mit fester Größe.
        var p = cam.WorldToScreenPoint(b.Center);
        if (p.z < 0f) return false;
        rect = new Rect(p.x - 60f, Screen.height - p.y - 40f, 120f, 80f);
        return true;
    }

    internal static bool ProjectBounds(Camera cam, Bounds b, out Rect rect)
    {
        rect = default;
        Vector3 mn = b.min, mx = b.max;
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? mn.x : mx.x, (i & 2) == 0 ? mn.y : mx.y, (i & 4) == 0 ? mn.z : mx.z);
            var p = cam.WorldToScreenPoint(corner);
            if (p.z < 0f) return false;
            float y = Screen.height - p.y;
            xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
            yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
        }
        rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        return true;
    }

    /// <summary>Rote Markierung: halbdurchsichtige Raute, die genau auf dem isometrischen Feld liegt.</summary>
    private void DrawBlocked(Rect plot, Color c, float size = 1f, float alpha = 0.45f)
    {
        if (_diamond == null) _diamond = DiamondTexture.Create(128, 64);
        if (_diamond == null) return;
        // Das Bildschirm-Rechteck des Feldes umschließt die Raute genau; leicht einrücken,
        // damit benachbarte Markierungen sich nicht berühren.
        float w = plot.width * 0.94f * size, h = plot.height * 0.94f * size;
        var r = new Rect(plot.center.x - w / 2f, plot.center.y - h / 2f, w, h);
        GUI.color = new Color(c.r, c.g, c.b, alpha);
        DrawBehindCards(r, _diamond);
        GUI.color = Color.white;
    }

    private readonly Vordergrundkarten _cards = new(); // Flächen der Handkarten in diesem Bild

    /// <summary>
    /// Zeichnet eine Feldmarkierung so, als läge sie hinter den Handkarten: Die Kartenflächen werden ausgespart.
    /// Der Zuschnitt läuft über GUI.BeginClip (GUI.DrawTextureWithTexCoords lässt das Spiel abstürzen).
    /// </summary>
    private void DrawBehindCards(Rect r, Texture2D tex) => DrawPart(r, r, tex, _obstacles, 0);

    // Handkarten und Info-Fenster des Spiels in diesem Bild: Hier endet jede Feldmarkierung.
    private readonly List<Rect> _obstacles = new();

    private void CollectObstacles(Camera cam)
    {
        _obstacles.Clear();
        _obstacles.AddRange(_cards.Karten);
        // Das Info-Fenster gehört zur Karte auf dem Feld unter der Maus und erscheint auch beim Ziehen einer Karte über
        // ein Feld. Nach dem Verlassen weiter prüfen, bis es zu ist.
        if (!PopupOpen() && !AnyFieldHovered() && _popupVisible.Count == 0) return;
        ScanPopups(cam);
        _obstacles.AddRange(_popupVisible);
    }

    private bool _anyHoverBroken, _popupOpenBroken;

    /// <summary>Zeigt das Spiel gerade sein Info-Fenster an?</summary>
    private bool PopupOpen()
    {
        if (_popupOpenBroken) return false;
        try
        {
            var p = Core.Popups.TerrainPopup.Instance;
            if (p == null || !p.isActiveAndEnabled) return false;
            var group = p.m_CanvasGroup;
            return group == null || group.alpha > 0.01f;
        }
        catch (Exception e)
        {
            _popupOpenBroken = true;
            Plugin.Logger.LogWarning("Zustand des Info-Fensters nicht lesbar, es wird nur beim Überfahren von Feldern gesucht: " + e.Message);
            return false;
        }
    }

    /// <summary>Steht die Maus über irgendeinem Feld? Unabhängig von den Einstellungen und auch bei leeren Feldern.</summary>
    private bool AnyFieldHovered()
    {
        if (_anyHoverBroken) return false;
        try
        {
            var areas = KingdomAreaManager.areas;
            for (int i = 0; areas != null && i < areas.Length; i++)
                if (areas[i] != null && areas[i].m_IsMouseOver) return true;
        }
        catch (Exception e)
        {
            _anyHoverBroken = true;
            Plugin.Logger.LogWarning("Mausposition über den Feldern nicht lesbar, Feldmarkierungen können das Info-Fenster überdecken: " + e.Message);
        }
        return false;
    }

    private void DrawPart(Rect part, Rect r, Texture2D tex, List<Rect> cards, int from)
    {
        if (part.width <= 0f || part.height <= 0f) return;
        for (int i = from; i < cards.Count; i++)
        {
            var c = cards[i];
            if (!c.Overlaps(part)) continue;
            // Rest um die Karte herum: oben, unten, links, rechts. Jeder Teil wird gegen die übrigen Karten geprüft.
            float top = Mathf.Max(part.yMin, c.yMin), bottom = Mathf.Min(part.yMax, c.yMax);
            DrawPart(Rect.MinMaxRect(part.xMin, part.yMin, part.xMax, top), r, tex, cards, i + 1);
            DrawPart(Rect.MinMaxRect(part.xMin, bottom, part.xMax, part.yMax), r, tex, cards, i + 1);
            DrawPart(Rect.MinMaxRect(part.xMin, top, c.xMin, bottom), r, tex, cards, i + 1);
            DrawPart(Rect.MinMaxRect(c.xMax, top, part.xMax, bottom), r, tex, cards, i + 1);
            return;
        }
        if (part == r) { GUI.DrawTexture(r, tex); return; }
        part = Snap(part);
        if (part.width < 1f || part.height < 1f) return;
        GUI.BeginClip(part);
        try { GUI.DrawTexture(new Rect(r.x - part.x, r.y - part.y, r.width, r.height), tex); }
        finally { GUI.EndClip(); }
    }

    private void DrawDragMarks(Camera cam, List<FieldBadge> fields, Color c)
    {
        foreach (var b in fields)
            if (TryGetScreenRect(cam, b, out var plot)) DrawStrong(plot, c, MarkSize(b));
    }

    /// <summary>Feld mit derselben Karte: kräftiger gefüllt als die übrigen Markierungen und mit deckendem Rand.</summary>
    private void DrawStrong(Rect plot, Color c, float size)
    {
        DrawBlocked(plot, c, size, 0.6f);
        if (_diamondEdge == null) _diamondEdge = DiamondTexture.Create(256, 128, 0.9f);
        if (_diamondEdge == null) return;
        float w = plot.width * 0.94f * size, h = plot.height * 0.94f * size;
        GUI.color = new Color(c.r, c.g, c.b, 1f);
        DrawBehindCards(new Rect(plot.center.x - w / 2f, plot.center.y - h / 2f, w, h), _diamondEdge);
        GUI.color = Color.white;
    }

    /// <summary>Auf Feldern mit ausstehendem Segen kleiner zeichnen, damit der türkise Rand sichtbar bleibt.</summary>
    private float MarkSize(FieldBadge b) => _blessing.Contains(b.Area) ? 0.55f : 1f;

    /// <summary>
    /// Rahmen um eine Handkarte, die ein Segen betrifft. Er liegt außen an der Karte und ist nicht gefüllt, damit alle
    /// Angaben auf ihr frei bleiben. Vor hervorgehobenen Karten und ihren Werte-Fenstern endet er.
    /// </summary>
    private void DrawFrame(Rect r, Color c)
    {
        r = Snap(r);
        float t = Mathf.Max(2f, Mathf.Round(Screen.height / 360f));
        var tex = Texture2D.whiteTexture;
        GUI.color = new Color(c.r, c.g, c.b, 0.95f);
        FramePart(new Rect(r.x - t, r.y - t, r.width + 2f * t, t), tex);
        FramePart(new Rect(r.x - t, r.yMax, r.width + 2f * t, t), tex);
        FramePart(new Rect(r.x - t, r.y, t, r.height), tex);
        FramePart(new Rect(r.xMax, r.y, t, r.height), tex);
        GUI.color = Color.white;
    }

    private void FramePart(Rect part, Texture2D tex) => DrawPart(part, part, tex, _cards.Hervorgehoben, 0);

    private Texture2D _diamond, _diamondEdge;

    private bool _hoverBroken;
    private bool _adjacentBroken;

    // ---------- Info-Fenster des Spiels (TerrainPopup) ----------

    private readonly List<Rect> _popupRects = new();   // GUI-Koordinaten (y nach unten)
    private readonly List<Rect> _popupVisible = new(); // davon die nicht vollständig durchsichtigen
    private readonly List<Core.Popups.TerrainPopup> _popups = new();
    private int _popupFrame = -1;
    private bool _popupRectsActive, _popupBroken, _popupLogged;
    private float _popupNextScan;

    /// <summary>
    /// Sucht die sichtbaren Info-Fenster des Spiels (Core.Popups.TerrainPopup) und bestimmt ihre Fläche
    /// auf dem Bildschirm aus den sichtbaren Bild- und Textelementen. Gesucht wird höchstens zehnmal pro Sekunde, gemessen in jedem Bild,
    /// weil die Fenster beim Aufgehen wachsen.
    /// </summary>
    private void ScanPopups(Camera cam)
    {
        if (_popupBroken) { _popupRects.Clear(); _popupVisible.Clear(); return; }
        if (_popupFrame == Time.frameCount) return;
        _popupFrame = Time.frameCount;
        _popupRects.Clear();
        _popupVisible.Clear();
        try
        {
            if (Time.realtimeSinceStartup >= _popupNextScan)
            {
                _popupNextScan = Time.realtimeSinceStartup + 0.1f;
                _popups.Clear();
                var objs = UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.Of<Core.Popups.TerrainPopup>());
                for (int i = 0; objs != null && i < objs.Length; i++)
                {
                    var found = objs[i]?.TryCast<Core.Popups.TerrainPopup>();
                    if (found != null) _popups.Add(found);
                }
            }
            if (_popups.Count == 0) return;
            var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            for (int i = 0; i < _popups.Count; i++)
            {
                var pop = _popups[i];
                if (pop == null || !pop.isActiveAndEnabled || !pop.gameObject.activeInHierarchy) continue;
                var canvas = pop.GetComponentInParent<Canvas>();
                bool overlay = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
                Camera c = canvas != null && canvas.worldCamera != null ? canvas.worldCamera : cam;
                var graphics = pop.GetComponentsInChildren<UnityEngine.UI.Graphic>(false);
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                int n = graphics == null ? 0 : graphics.Length;
                bool visible = false;
                for (int g = 0; g < n; g++)
                {
                    var gr = graphics[g];
                    if (gr == null || !gr.enabled || gr.color.a <= 0.01f) continue;
                    if (!visible && gr.canvasRenderer.GetInheritedAlpha() > 0.01f) visible = true;
                    gr.rectTransform.GetWorldCorners(corners);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 sp = overlay || c == null ? corners[k] : c.WorldToScreenPoint(corners[k]);
                        if (!overlay && sp.z < 0f) continue;
                        float gx = sp.x, gy = Screen.height - sp.y;
                        if (gx < minX) minX = gx; if (gx > maxX) maxX = gx;
                        if (gy < minY) minY = gy; if (gy > maxY) maxY = gy;
                    }
                }
                if (maxX <= minX || maxY <= minY) continue;
                var rect = Rect.MinMaxRect(minX, minY, maxX, maxY);
                _popupRects.Add(rect);
                if (visible) _popupVisible.Add(rect);
                if (!_popupLogged)
                {
                    _popupLogged = true;
                    Plugin.Logger.LogInfo($"Info-Fenster des Spiels gefunden: {Mathf.RoundToInt(rect.width)}x{Mathf.RoundToInt(rect.height)} Pixel bei ({Mathf.RoundToInt(rect.x)}, {Mathf.RoundToInt(rect.y)}), {(overlay ? "Bildschirm-Canvas" : "Welt-Canvas")}. Nur Anzeigen, die es überlagern, werden ausgeblendet.");
                }
            }
        }
        catch (Exception e)
        {
            _popupBroken = true;
            _popupRects.Clear();
            _popupVisible.Clear();
            Plugin.Logger.LogWarning("Info-Fenster des Spiels nicht lesbar, beim Überfahren werden alle Anzeigen ausgeblendet: " + e.Message);
        }
    }

    /// <summary>Würde das Infofeld eine hervorgehobene Karte oder das Info-Fenster des Spiels überdecken?</summary>
    private bool CoversForeground(Rect r)
    {
        foreach (var c in _cards.Hervorgehoben) if (c.Overlaps(r)) return true;
        // Auch ohne Feld unter der Maus kann das Info-Fenster offen sein, etwa beim Ziehen einer Karte.
        if (S.HideOnHover.Value == HoverMode.Ueberdeckt)
            foreach (var p in _popupVisible) if (p.Overlaps(r)) return true;
        if (!_popupRectsActive) return false;
        for (int i = 0; i < _popupRects.Count; i++) if (_popupRects[i].Overlaps(r)) return true;
        return false;
    }
    private IntPtr _hiddenFor;
    private readonly HashSet<IntPtr> _hidden = new();

    /// <summary>
    /// Felder, deren Anzeige gerade nicht gezeichnet wird: das Feld unter der Maus und bei "Nachbarn"
    /// die direkt angrenzenden Felder laut Spiel (KingdomArea.Adjacents und GetDiagonalAdjacentAreas, höchstens acht).
    /// </summary>
    private HashSet<IntPtr> HiddenAreas(KingdomArea hovered)
    {
        if (hovered == null) { _hiddenFor = IntPtr.Zero; return null; }
        if (S.HideOnHover.Value == HoverMode.Ueberdeckt) { _hidden.Clear(); _hiddenFor = IntPtr.Zero; return null; }
        if (_hiddenFor == hovered.Pointer) return _hidden;
        _hiddenFor = hovered.Pointer;
        _hidden.Clear();
        _hidden.Add(hovered.Pointer);
        if (S.HideOnHover.Value == HoverMode.Nachbarn && !_adjacentBroken)
        {
            try
            {
                var adj = hovered.Adjacents;
                if (adj != null) for (int i = 0; i < adj.Length; i++) if (adj[i] != null) _hidden.Add(adj[i].Pointer);
                var diag = hovered.GetDiagonalAdjacentAreas();
                if (diag != null) for (int i = 0; i < diag.Count; i++) if (diag[i] != null) _hidden.Add(diag[i].Pointer);
            }
            catch (Exception e)
            {
                _adjacentBroken = true;
                Plugin.Logger.LogWarning("Nachbarfelder nicht lesbar, es wird nur das Feld unter der Maus ausgeblendet: " + e.Message);
            }
        }
        return _hidden;
    }

    /// <summary>Feld, über dem gerade die Maus steht (das Spiel zeigt dort seine eigene Info), sonst null.</summary>
    private KingdomArea HoveredArea()
    {
        if (_hoverBroken || S.HideOnHover.Value == HoverMode.Aus) return null;
        try
        {
            foreach (var b in _badges)
            {
                var a = b.Area;
                if (a == null) continue;
                if (a.m_IsMouseOver) return a;
            }
        }
        catch (Exception e)
        {
            _hoverBroken = true;
            Plugin.Logger.LogWarning("Mausposition über den Feldern nicht lesbar, die Anzeige bleibt beim Überfahren sichtbar: " + e.Message);
        }
        return null;
    }

    private static readonly Color Ink = new(0.04f, 0.04f, 0.04f); // dunkle Schrift und Sterne auf dem knalligen Sternenfeld

    /// <summary>Maße des Sternenfelds, fertig auf die erlaubte Breite verkleinert.</summary>
    private struct StarField
    {
        public string Text;
        public int Font, Level, Max;
        public bool Pips, Single;
        public float Pip, Gap, Pad, Sep, Symbols, Width, Height;
        public int State; // siehe LevelState
    }

    /// <summary>Maße des Felds mit Name und Art (eine oder zwei Zeilen).</summary>
    private struct NameField
    {
        public string[] Lines;
        public int Font;
        public float Pad, LineHeight, Width, Height;
    }

    /// <summary>Gesundheit und Schaden im Vergleich zum stärksten Feld, erst nach allen Anzeigen, damit deren Flächen frei bleiben.</summary>
    private void DrawComparison(Camera cam, HashSet<IntPtr> hidden)
    {
        foreach (var b in _badges)
            if (TryGetScreenRect(cam, b, out var plot)) Feldvergleich.Erfassen(cam, plot, b.Area);
        Feldvergleich.Zeichnen(_gameFont, TextScaleEff(), hidden == null || hidden.Count == 0, a => hidden != null && hidden.Contains(a.Pointer), CoversForeground);
    }

    private void DrawBadge(Rect plot, FieldBadge b)
    {
        bool stars = StarsOn, label = LabelsOn && b.Label != null;
        if (!stars && !label) return;
        if (S.Isometric.Value) DrawBadgeIso(plot, b, stars, label);
        else DrawBadgeFlat(plot, b, stars, label);
    }

    /// <summary>Flache Ansicht: Name und Art waagerecht über den Sternen (bei Position Oben darunter).</summary>
    private void DrawBadgeFlat(Rect plot, FieldBadge b, bool stars, bool label)
    {
        float limit = plot.width * Mathf.Clamp(S.MaxWidth.Value, 0.5f, 5f);
        var sf = stars ? MeasureStars(b, limit) : default;
        var nf = label ? MeasureName(new[] { b.Label }, limit) : default;

        float height = sf.Height + nf.Height;
        float cx = plot.center.x + Mathf.Clamp(S.ActiveOffsetX.Value, -0.5f, 0.5f) * plot.width;
        // Bei "Mitte" sitzen die Sterne auf der Feldmitte; ohne Sterne tritt das Namensfeld an ihre Stelle.
        float top = S.Place.Value switch
        {
            Position.Oben => plot.yMin + plot.height * 0.08f,
            Position.Mitte => plot.center.y - (stars ? sf.Height / 2f + nf.Height : nf.Height / 2f),
            _ => plot.yMax - plot.height * 0.08f - height,
        };
        top += Mathf.Clamp(S.ActiveOffsetY.Value, -0.5f, 0.5f) * plot.height;

        // Würde die Anzeige das Info-Fenster des Spiels überlagern, nicht zeichnen.
        float width = Mathf.Max(sf.Width, nf.Width);
        Feldvergleich.Belegen(new Rect(cx - width / 2f, top, width, height)); // auch verdeckt, sonst würde der Vergleich kurz größer
        if (CoversForeground(new Rect(cx - width / 2f, top, width, height))) return;

        bool starsFirst = S.Place.Value == Position.Oben;
        if (stars) DrawStarField(sf, cx - sf.Width / 2f, starsFirst ? top : top + nf.Height);
        if (label) DrawNameField(nf, cx - nf.Width / 2f, starsFirst ? top + sf.Height : top, b.Kind);
    }

    /// <summary>
    /// Isometrische Ansicht: Name und Art verlaufen an der linken, die Sterne an der rechten Kante der Raute.
    /// Buchstaben und Sterne bleiben senkrecht, nur die Grundlinie folgt der Kante (Scherung über GUI.matrix).
    /// Unten = an den beiden vorderen Kanten, Oben = an den hinteren, Mitte = dazwischen.
    /// </summary>
    private void DrawBadgeIso(Rect plot, FieldBadge b, bool stars, bool label)
    {
        // Bei 100 % passt jedes Feld auf eine Kante der Raute, damit es nicht in das Nachbarfeld ragt.
        // Größere Einstellungen dürfen entsprechend darüber hinausgehen.
        float edge = plot.width * 0.48f;
        float max = plot.width * Mathf.Clamp(S.MaxWidth.Value, 0.5f, 5f);
        float starLimit = Mathf.Min(max, edge * Mathf.Clamp(S.Scale.Value, 0.25f, 4f));
        float nameLimit = Mathf.Min(max, edge * Mathf.Clamp(S.TextScale.Value, 0.25f, 4f));
        var sf = stars ? MeasureStars(b, starLimit) : default;
        var nf = label ? MeasureName(IsoLines(b.Label, nameLimit), nameLimit) : default;

        bool back = S.Place.Value == Position.Oben;
        float slope = Mathf.Clamp(plot.height / Mathf.Max(1f, plot.width), 0.3f, 0.7f);
        float inset = plot.height * 0.02f;
        float cx = plot.center.x + Mathf.Clamp(S.ActiveOffsetX.Value, -0.5f, 0.5f) * plot.width;
        float corner = S.Place.Value switch
        {
            Position.Oben => plot.yMin + inset,
            Position.Mitte => plot.yMax - plot.height * 0.25f - inset,
            _ => plot.yMax - inset,
        };
        corner += Mathf.Clamp(S.ActiveOffsetY.Value, -0.5f, 0.5f) * plot.height;

        // Mittig auf der Kante; zu breite Felder beginnen an der Ecke und wachsen nach außen.
        float gap = plot.width * 0.01f;
        var nameRect = new Rect(cx - Mathf.Max(gap, plot.width * 0.25f - nf.Width / 2f) - nf.Width, back ? corner : corner - nf.Height, nf.Width, nf.Height);
        var starRect = new Rect(cx + Mathf.Max(gap, plot.width * 0.25f - sf.Width / 2f), back ? corner : corner - sf.Height, sf.Width, sf.Height);
        float nameSlope = back ? -slope : slope;

        if (label) Feldvergleich.Belegen(nameRect, nameSlope, cx);
        if (stars) Feldvergleich.Belegen(starRect, -nameSlope, cx);
        if (label && CoversForeground(ShearedBounds(nameRect, nameSlope, cx))) return;
        if (stars && CoversForeground(ShearedBounds(starRect, -nameSlope, cx))) return;

        var old = GUI.matrix;
        try
        {
            if (label)
            {
                GUI.matrix = Shear(nameSlope, cx);
                DrawNameField(nf, nameRect.x, nameRect.y, b.Kind);
            }
            if (stars)
            {
                GUI.matrix = Shear(-nameSlope, cx);
                DrawStarField(sf, starRect.x, starRect.y);
            }
        }
        finally { GUI.matrix = old; }
    }

    /// <summary>Senkrechte Scherung um die Achse x = pivotX: y wird zu y + slope * (x - pivotX).</summary>
    private static Matrix4x4 Shear(float slope, float pivotX)
    {
        var m = Matrix4x4.identity;
        m.m10 = slope;
        m.m13 = -slope * pivotX;
        return m;
    }

    private static Rect ShearedBounds(Rect r, float slope, float pivotX)
    {
        float a = slope * (r.xMin - pivotX), b = slope * (r.xMax - pivotX);
        return Rect.MinMaxRect(r.xMin, r.yMin + Mathf.Min(a, b), r.xMax, r.yMax + Mathf.Max(a, b));
    }

    /// <summary>Name und Art in einer Zeile, wenn sie auf die Kante passen, sonst untereinander.</summary>
    private string[] IsoLines(string label, float limit)
    {
        int cut = label.LastIndexOf(LabelSeparator, StringComparison.Ordinal);
        if (cut < 0 || MeasureName(new[] { label }, float.MaxValue).Width <= limit) return new[] { label };
        return new[] { label.Substring(0, cut), label.Substring(cut + LabelSeparator.Length) };
    }

    private float TextWidth(string text, int font)
    {
        int old = _textStyle.fontSize;
        _textStyle.fontSize = font;
        float w = _textStyle.CalcSize(new GUIContent(text)).x;
        _textStyle.fontSize = old;
        return w;
    }

    private StarField MeasureStars(FieldBadge b, float limit)
    {
        var f = new StarField { Level = Mathf.Max(0, b.Level), Max = b.MaxLevel };
        f.Pips = f.Max > 0 && f.Max <= Mathf.Max(1, S.MaxPips.Value);
        f.Single = f.Max <= 0; // ohne Stufengrenze: ein Stern + Zahl
        f.State = LevelState(f.Level, f.Max, S.HighLimitFrom.Value);

        if (S.ShowText.Value) f.Text = f.Max > 0 ? $"{f.Level}/{f.Max}" : (Spielsprache.Deutsch ? $"St. {f.Level}" : $"Lv. {f.Level}");
        if (b.Troops >= 0) f.Text = (f.Text == null ? "" : f.Text + "  ") + "×" + b.Troops;

        float scale = EffectiveScale();
        Size(ref f, scale, 8f);
        // Nie breiter als erlaubt: notfalls alles gemeinsam verkleinern.
        if (f.Width > limit && f.Width > 0f) Size(ref f, scale * limit / f.Width, 7f);
        return f;
    }

    /// <summary>
    /// Farbe des Sternenfelds: 0 = unter der Hälfte, 1 = ab der Hälfte, 2 = Höchststufe, 3 = über der Höchststufe,
    /// 4 = Karte mit besonders hoher oder ohne Stufengrenze (max = 0).
    /// </summary>
    internal static int LevelState(int level, int max, int highFrom)
    {
        if (max <= 0) return 4;
        if (level > max) return 3;
        if (max >= highFrom) return 4;
        return level == max ? 2 : level * 2 >= max ? 1 : 0;
    }

    private void Size(ref StarField f, float scale, float minFont)
    {
        f.Pip = 13f * scale;
        f.Gap = 1.5f * scale;
        f.Pad = 4f * scale;
        f.Font = (int)Mathf.Max(minFont, Mathf.Round(13f * scale)); // wächst mit den Sternen, nicht mit SchriftGroesse
        f.Height = Mathf.Max(f.Pip, f.Font * 1.15f) + 2f * f.Pad;
        f.Symbols = f.Pips ? f.Max * f.Pip + (f.Max - 1) * f.Gap : f.Single ? f.Pip : 60f * scale;
        f.Sep = f.Text != null ? 4f * scale : 0f;
        f.Width = f.Pad + f.Symbols + f.Sep + (f.Text != null ? TextWidth(f.Text, f.Font) : 0f) + f.Pad;
    }

    private NameField MeasureName(string[] lines, float limit)
    {
        float scale = TextScaleEff(); // hängt nur an SchriftGroesse, nicht an der Sterngröße
        var f = new NameField { Lines = lines };
        float font = Mathf.Max(8f, Mathf.Round(13f * scale)); // Grundgröße 13 px bei 1080p
        f.Pad = 4f * scale;
        f.Font = (int)font;
        float w = 0f;
        foreach (var l in lines) w = Mathf.Max(w, TextWidth(l, f.Font));
        w += 2f * f.Pad;
        if (w > limit)
        {
            float k = limit / w;
            f.Font = (int)Mathf.Max(6f, font * k);
            f.Pad *= k;
            w = limit;
        }
        f.Width = w;
        f.LineHeight = f.Font * 1.1f;
        f.Height = f.Font + (lines.Length - 1) * f.LineHeight + 2f * f.Pad * 0.6f;
        return f;
    }

    /// <summary>
    /// Sternenfeld: Die Fläche selbst leuchtet rot, gelb, grün, blau oder türkis, Sterne und Zahl sind dunkel darauf.
    /// So hebt es sich immer vom dunklen Namensfeld ab, auch mit "Farben nach Typ".
    /// </summary>
    private void DrawStarField(StarField f, float x, float y)
    {
        LevelPanel(new Rect(x, y, f.Width, f.Height), f.State);
        float cx = x + f.Pad, cy = y + (f.Height - f.Pip) / 2f;

        if (f.Pips)
        {
            for (int i = 0; i < f.Max; i++)
                DrawStar(new Rect(cx + i * (f.Pip + f.Gap), cy, f.Pip, f.Pip), i < f.Level);
        }
        else if (f.Single)
        {
            DrawStar(new Rect(cx, cy, f.Pip, f.Pip), true);
        }
        else
        {
            // Balken: anteilig gefüllt
            Fill(new Rect(cx, cy, f.Symbols, f.Pip), new Color(0f, 0f, 0f, 0.3f));
            Fill(new Rect(cx, cy, f.Symbols * Mathf.Clamp01((float)f.Level / f.Max), f.Pip), Ink);
        }

        if (f.Text != null)
        {
            int old = _textStyle.fontSize;
            _textStyle.fontSize = f.Font;
            GUI.color = Ink;
            SharpLabel(new Rect(cx + f.Symbols + f.Sep, y, x + f.Width - (cx + f.Symbols + f.Sep), f.Height), f.Text, _textStyle);
            _textStyle.fontSize = old;
        }
        GUI.color = Color.white;
    }

    /// <summary>Namensfeld: dunkle Fläche, mit "Farben nach Typ" Rahmen und Schrift in der Farbe der Kartenart.</summary>
    private void DrawNameField(NameField f, float x, float y, int badgeKind)
    {
        int kind = S.TypeColorModeCfg.Value != TypeColorMode.Aus ? badgeKind : 0;
        Color color = kind > 0 ? KindColor(kind) : Color.white;
        Panel(new Rect(x, y, f.Width, f.Height), kind);

        int oldSize = _textStyle.fontSize;
        var oldAlign = _textStyle.alignment;
        var oldClip = _textStyle.clipping;
        _textStyle.fontSize = f.Font;
        _textStyle.alignment = TextAnchor.MiddleCenter;
        _textStyle.clipping = TextClipping.Clip;
        float lineH = f.Lines.Length == 1 ? f.Height : f.LineHeight;
        float top = f.Lines.Length == 1 ? y : y + (f.Height - f.Lines.Length * f.LineHeight) / 2f;
        // Clip schneidet am Rechteck ab: jede Zeile bekommt oben und unten etwas Luft.
        float air = f.Lines.Length == 1 ? 0f : f.Font * 0.25f;
        for (int i = 0; i < f.Lines.Length; i++)
        {
            var tr = new Rect(x + f.Pad, top + i * lineH - air, f.Width - 2f * f.Pad, lineH + 2f * air);
            // Farbige Schrift: kräftiger dunkler Schatten in zwei Richtungen, damit sie auf jedem Untergrund lesbar bleibt.
            GUI.color = new Color(0f, 0f, 0f, 0.9f);
            SharpLabel(new Rect(tr.x + 1f, tr.y + 1f, tr.width, tr.height), f.Lines[i], _textStyle);
            if (color != Color.white) SharpLabel(new Rect(tr.x - 1f, tr.y + 1f, tr.width, tr.height), f.Lines[i], _textStyle);
            GUI.color = color;
            SharpLabel(tr, f.Lines[i], _textStyle);
        }
        GUI.color = Color.white;
        _textStyle.alignment = oldAlign;
        _textStyle.clipping = oldClip;
        _textStyle.fontSize = oldSize;
    }

    /// <summary>Erreichte Stufe: dunkler Stern. Offene Stufe: nur der Umriss.</summary>
    private void DrawStar(Rect r, bool filled)
    {
        r = Snap(r);
        var tex = filled ? _star : _starOutline;
        if (tex == null) { Fill(r, filled ? Ink : new Color(0f, 0f, 0f, 0.3f)); return; }
        GUI.color = filled ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.75f);
        GUI.DrawTexture(r, tex);
    }

    private readonly Dictionary<int, GUIStyle> _levelPanels = new();

    /// <summary>Leuchtende Fläche des Sternenfelds: 0 = rot, 1 = gelb, 2 = grün, 3 = blau, 4 = türkis.</summary>
    private void LevelPanel(Rect r, int state)
    {
        if (!_levelPanels.TryGetValue(state, out var st) || st == null || st.normal.background == null)
        {
            Color32 fill = state switch { 4 => _cHigh, 3 => _cOver, 2 => _cTop, 1 => _cMid, _ => _cLow };
            fill.a = 245;
            st = new GUIStyle();
            st.normal.background = PanelTexture.Create(fill, fill, new Color32(10, 10, 10, 255));
            st.border = new RectOffset(3, 3, 3, 3);
            _levelPanels[state] = st;
        }
        if (Event.current.type == EventType.Repaint)
            st.Draw(Snap(r), false, false, false, false);
    }

    /// <summary>Auf ganze Bildschirmpixel runden: verhindert verschwommene Kanten und Schrift.</summary>
    private static Rect Snap(Rect r)
        => Rect.MinMaxRect(Mathf.Round(r.xMin), Mathf.Round(r.yMin), Mathf.Round(r.xMax), Mathf.Round(r.yMax));

    private static void SharpLabel(Rect r, string text, GUIStyle style) => GUI.Label(Snap(r), text, style);

    private GUIStyle _panelStyle;

    /// <summary>Hintergrund im Stil der Spiel-Oberfläche: dunkles Petrol mit hellem Rand (Pixel-Look).</summary>
    private readonly Dictionary<int, GUIStyle> _kindPanels = new();

    /// <summary>Hintergrund einer Anzeige; mit kind > 0 dunkel in der Farbe der Kartenart, Rahmen hell in dieser Farbe.</summary>
    private void Panel(Rect r, int kind)
    {
        if (kind <= 0) { Panel(r); return; }
        int pk = kind + 10 * (int)S.TypeColorModeCfg.Value;
        if (!_kindPanels.TryGetValue(pk, out var st) || st == null || st.normal.background == null)
        {
            var c = KindColor(kind);
            byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
            var fill = new Color32(B(c.r * 0.20f), B(c.g * 0.20f), B(c.b * 0.20f), 225);
            var border = new Color32(B(c.r * 0.85f), B(c.g * 0.85f), B(c.b * 0.85f), 240);
            var outer = new Color32(B(c.r * 0.08f), B(c.g * 0.08f), B(c.b * 0.08f), 235);
            st = new GUIStyle();
            st.normal.background = PanelTexture.Create(fill, border, outer);
            st.border = new RectOffset(3, 3, 3, 3);
            _kindPanels[pk] = st;
        }
        if (Event.current.type == EventType.Repaint)
            st.Draw(Snap(r), false, false, false, false);
    }

    private void Panel(Rect r)
    {
        if (_panelStyle == null)
        {
            _panelStyle = new GUIStyle();
            _panelStyle.normal.background = PanelTexture.Create(new Color32(14, 38, 40, 215), new Color32(62, 132, 124, 230), new Color32(6, 16, 18, 230));
            _panelStyle.border = new RectOffset(3, 3, 3, 3);
        }
        if (Event.current.type == EventType.Repaint)
            _panelStyle.Draw(Snap(r), false, false, false, false);
    }

    private void Fill(Rect r, Color c)
    {
        r = Snap(r);
        GUI.color = c;
        GUI.DrawTexture(r, _white);
    }
}

/// <summary>Erzeugt einmalig eine weiße Stern-Textur mit weichen Kanten.</summary>
internal static class StarTexture
{
    /// <param name="size">Kantenlänge in Pixeln.</param>
    /// <param name="ring">0 = gefüllter Stern, sonst Randstärke (Anteil vom Radius) für einen Umriss.</param>
    public static Texture2D Create(int size, float ring)
    {
        try
        {
            var outer = StarPolygon(size, 1f);
            var inner = ring > 0f ? StarPolygon(size, 1f - ring) : null;

            var pixels = new Color32[size * size];
            const int ss = 4; // 4x4 Unterabtastung für glatte Kanten
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float px = x + (sx + 0.5f) / ss;
                        float py = y + (sy + 0.5f) / ss;
                        bool inside = Inside(outer, px, py) && (inner == null || !Inside(inner, px, py));
                        if (inside) hits++;
                    }
                    byte a = (byte)(255 * hits / (ss * ss));
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            // Mit Mipmaps: die Sterne werden stark verkleinert gezeichnet und bleiben so sauber.
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.SetPixels32(pixels);
            tex.Apply(true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Stern-Grafik konnte nicht erzeugt werden, nutze Vierecke. " + e.Message);
            return null;
        }
    }

    // Fünfzackiger Stern, Spitze nach oben. Texturen haben y nach oben.
    private static Vector2[] StarPolygon(int size, float factor)
    {
        float cx = size / 2f, cy = size / 2f - size * 0.03f;
        float rOuter = size * 0.49f * factor;
        float rInner = rOuter * 0.48f;
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = (i % 2 == 0) ? rOuter : rInner;
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            pts[i] = new Vector2(cx + r * Mathf.Cos(ang), cy + r * Mathf.Sin(ang));
        }
        return pts;
    }

    private static bool Inside(Vector2[] poly, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > y) != (poly[j].y > y) &&
                x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }
}

/// <summary>Weiße, kantengeglättete Raute (für die isometrischen Felder), wird per GUI.color eingefärbt.</summary>
internal static class DiamondTexture
{
    /// <param name="inner">0 = gefüllte Raute, sonst nur der Rand ab diesem Anteil vom Mittelpunkt aus.</param>
    public static Texture2D Create(int w, int h, float inner = 0f)
    {
        try
        {
            var pixels = new Color32[w * h];
            const int ss = 4;
            float cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float px = x + (sx + 0.5f) / ss, py = y + (sy + 0.5f) / ss;
                    float d = Math.Abs(px - cx) / cx + Math.Abs(py - cy) / cy;
                    if (d <= 1f && d >= inner) hits++;
                }
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(255 * hits / (ss * ss)));
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning("Rauten-Textur konnte nicht erzeugt werden: " + e.Message);
            return null;
        }
    }
}

/// <summary>Kleine Kachel für Schaltflächen im Stil des Spiels: Fläche, heller Rand, dunkle Außenkante.</summary>
internal static class PanelTexture
{
    public static Texture2D Create(Color32 fill, Color32 border, Color32 outer)
    {
        const int n = 12;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            int d = Math.Min(Math.Min(x, y), Math.Min(n - 1 - x, n - 1 - y));
            bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
            px[y * n + x] = corner ? new Color32(0, 0, 0, 0) : d == 0 ? outer : d == 1 ? border : fill;
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; // Pixel-Look wie im Spiel
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(px);
        tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }
}
