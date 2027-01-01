using System.Collections.Generic;
using UnityEngine;

// Gemeinsamer Spielzustand.
public sealed partial class Fernlicht
{
    List<Thing> lands = new List<Thing>(); // Bodenplatten
    List<Thing> props = new List<Thing>(); // alle platzierten Objekte
    List<Thing> rocks = new List<Thing>(); // Bäume, die Sicht und Kamera verdecken
    List<Thing> peaks = new List<Thing>(); // die fünf Greifhaken-Plattformen der Wüste
    List<Thing> fixtures = new List<Thing>(); // alle Lichtquellen
    List<Thing> localLights = new List<Thing>(); // die acht aktuell wirksamen Lichtquellen
    List<Thing> fires = new List<Thing>(); // Heilstationen (gefilterte Luft)
    List<Animal> creatures = new List<Animal>(); // alle Tiere; 0-3 Herbst, 4-6 Käfer, 7-9 Wölfe, 10-12 Krabben, 13 Gorilla, 14-20 Fische, 21-28 weitere Krabben, ab 29 die Arten aus PlaceNewSpecies

    // Schaden und Lebenspunkte je Tierart
    AnimalTuning[] animalTunings =
    {
        new AnimalTuning("bee", "Bee", 4f, 1f),
        new AnimalTuning("fox", "Fox", 9f, 2f),
        new AnimalTuning("squirrel", "Squirrel", 9f, 2f),
        new AnimalTuning("beetle", "Beetle", 14f, 3f),
        new AnimalTuning("wolf", "Wolf", 23f, 3.33f),
        new AnimalTuning("crab", "Crab", 39f, 3.5f),
        new AnimalTuning("fish", "Fish", 2f, 1f),
        new AnimalTuning("gorilla", "Gorilla", 33f, 9f),
        new AnimalTuning("lizard", "Lizard", 6f, 2f),
        new AnimalTuning("monkey", "Monkey", 8f, 2f),
        new AnimalTuning("husky", "Husky", 14f, 3f),
        new AnimalTuning("rescueDog", "Avalanche dog", 14f, 4f),
        new AnimalTuning("bear", "Polar bear", 34f, 9f),
        new AnimalTuning("shark", "Shark", 30f, 6f),
        new AnimalTuning("scorpion", "Scorpion", 15f, 3f),
        new AnimalTuning("snake", "Snake", 12f, 2f),
        new AnimalTuning("fireDino", "Fire dino", 30f, 9f),
        new AnimalTuning("bird", "Bird", 2f, 1f),
        new AnimalTuning("brownBear", "Brown bear", 26f, 8f),
        new AnimalTuning("wasp", "Jet wasp", 12f, 2f),
        new AnimalTuning("rubberOwl", "Rubber owl (night)", 7f, 3f),
        new AnimalTuning("tireSnail", "Tire snail (night)", 12f, 7f),
        new AnimalTuning("yeti", "Yeti (night)", 18f, 9f),
        new AnimalTuning("kingSquid", "King squid (night)", 4f, 8f),
        new AnimalTuning("kangaroo", "Kangaroo", 7f, 2f),
    };
    List<Particle> motes = new List<Particle>(); // Partikelvorrat, wird reihum wiederverwendet
    int state = StateEditor; // Spielzustand, siehe State-Konstanten
    int stage = StageStart; // Questschritt, siehe Stage-Konstanten
    int biome = BiomeJungle; // Biom der Spielfigur, siehe Biome-Konstanten
    int ropes = 0; // 0 = kein Seil, 1 = Seil dabei, 3 = Greifhaken gebaut, siehe SettleGrapple
    int peak = 0; // aktuelle Greifhaken-Station
    int markIndex = 0; // Zielstation des Greifhakens
    int slot = 0; // nächster freier Partikelplatz
    int fishIndex = -1; // zuletzt gefangener Fisch
    int action = ActionNone; // angebotene Aktion, siehe Action-Konstanten
    int nearestFire = 0; // Heilstation in Reichweite oder -1
    int stored = 0; // Speichercode des letzten Spielstands, siehe SaveSession und ResetWorld
    int dialog = 0; // laufendes Gespräch mit dem Inuit, 0 = keins
    float x = 0; // Position der Spielfigur
    float y = 0;
    float z = 0;
    float u = 0; // Geschwindigkeit in X
    float v = 0; // Geschwindigkeit in Y
    float w = 0; // Geschwindigkeit in Z
    float dir = 0; // Blickrichtung der Figur
    float yaw = 0; // waagerechte Blickrichtung der Kamera
    float pitch = .272f; // senkrechte Blickrichtung der Kamera
    float clock = 0; // Spielzeit in Sekunden
    float life = 100; // Lebenspunkte
    float water = 100; // Wasservorrat 0 bis 100
    float heat = 0; // Körperhitze 0 bis 100
    float camY = 0; // geglättete Höhe für die Kamera
    float tilt = 0; // Kameraneigung beim Drehen
    float zoom = 0; // Zielzoom 0 bis 1
    float hit = 0; // Restzeit der Treffermarkierung
    float kick = 0; // Restzeit des Wurf- oder Schlagimpulses
    float attack = 0; // Restzeit bis zum nächsten Angriff
    float shake = 0; // Stärke des Kamerawackelns
    float ouch = 0; // Restzeit der Schmerzreaktion
    float invul = 0; // Restzeit der Unverwundbarkeit
    float gait = 0; // Schrittphase der Laufanimation
    float soundTime = 0; // Zeit bis zum nächsten Umgebungsgeräusch
    float dayPhase = 0; // Tageszeit: 0 = Mittag, 0.5 = Mitternacht
    float daylight = 1; // Helligkeit: 1 = Tag, 0 = Nacht
    float dayCycleSeconds = 1200; // Dauer eines Tages in Sekunden
    float fireViewDistance = 2000f; // Sichtweite von Heilstationen und Wrack
    float compassScale = 1f; // Größe des Kompasses
    float tabScale = 1f; // Größe des Hologramms
    float debugScale = 1f; // Größe des Debug-Menüs
    float escapeScale = 1f; // Größe des Optionsmenüs
    float dialogueScale = 1f; // Größe der Sprechblasen
    float feedbackScale = 1f; // Größe der Hinweise
    float characterScale = 1f; // Größe des Figureneditors
    float resultScale = 1f; // Größe der Endbildschirme
    float textScale = 1f; // Schriftgröße
    int escapePage = 0; // geöffnete Seite im Optionsmenü
    float walkSpeed = 2f; // Gehgeschwindigkeit
    float sprintSpeed = 4f; // Sprintgeschwindigkeit
    float attackSpeed = 1f; // Faktor für das Angriffstempo
    bool skillStatsOpen = false; // Hologramm ist eingeschaltet
    KeyCode statsKey = KeyCode.V; // Taste für das Hologramm
    bool waitingForStatsKey = false; // ein Menü wartet auf eine neue Taste
    int characterGender = 0; // Körperform
    int characterHairStyle = 0; // Frisur
    int characterHeadwear = 0; // Kopfbedeckung
    int characterSkinTone = 0; // Hautfarbe
    int characterHairTone = 0; // Haarfarbe
    float skillLevelUpToast = 0; // Restzeit der Stufenanzeige
    float orbLevelUpType = 0; // Art der Stufenanzeige: 1 = Sprint, 2 = HP, 3 = Dämpfungssprung
    float maxLife = 100f; // höchste Lebenspunkte
    float hpSkillProgress = 0; // Fortschritt zur nächsten HP-Stufe
    float hpSkillBaseSeconds = 50f; // zu heilende Lebenspunkte für die erste Stufe
    float hpSkillRequirementMultiplier = 3f; // Steigerung des Bedarfs je Stufe
    float hpPerLevel = 10f; // zusätzliche Lebenspunkte je Stufe
    int hpSkillLevel = 1; // HP-Stufe
    int hpSkillMaxLevel = 10; // höchste HP-Stufe
    float hpYellowThreshold = .5f; // unter diesem Anteil wird die HP-Kugel gelb
    float hpRedThreshold = .2f; // unter diesem Anteil wird die HP-Kugel rot
    Font hudFont; // Schrift der Anzeigen
    int sprintSkillLevel = 1; // Sprint-Stufe
    int sprintSkillMaxLevel = 10; // höchste Sprint-Stufe
    float sprintSkillProgress = 0; // Fortschritt zur nächsten Sprint-Stufe
    float sprintSkillBaseSeconds = 20f; // Sprintsekunden für die erste Stufe
    float sprintSkillRequirementMultiplier = 3f; // Steigerung des Bedarfs je Stufe
    float sprintSkillSpeedMultiplier = 1.1f; // Tempofaktor je Stufe
    float[] runCycleData; // Bewegungsdaten aus RunCycle.csv
    int runCycleCount = 0; // Anzahl der Bilder in den Bewegungsdaten
    bool creatureRendering = false; // gerade werden Tiere gezeichnet
    bool renderingPlayer = false; // gerade wird die Spielfigur gezeichnet
    bool renderingCanister = false; // gerade wird eine Heilstation gezeichnet
    bool characterEditorOpen = false; // Figureneditor ist offen
    int characterPalette = 0; // Anzugfarbe
    int characterPack = 0; // Farbe des Rückenteils
    int characterBeard = -1; // Bart: -1 = Vorgabe (Mann mit Bart, Frau ohne), 0 = aus, 1 = an
    int characterBeardStyle; // Barttyp, siehe BeardModel: 0 = Vollbart wie in älteren Ständen
    int characterBeardTone = -1; // Bartfarbe, -1 = wie die Haare
    int dayMode = 0; // 0 = automatisch, 1 = Tag, 2 = Nacht
    float grapple = 0; // Restweg des Greifhakenflugs von 1 bis 0
    float latch = 0; // Sperrzeit nach einem Greifhakenflug
    float gx = 0; // Ziel des Greifhakens
    float gy = 0;
    float gz = 0;
    float startX = 0; // Startpunkt des Greifhakenflugs
    float startY = 0;
    float startZ = 0;
    float beeX = 9; // Position der Biene
    float beeY = 0;
    float beeZ = 158;
    float beeAngle = 0; // Blickrichtung der Biene
    float flee = 0; // Restzeit der Flucht der Biene
    float buzz = 0; // Zeit bis zum nächsten Summen
    float fx = 0; // Position des gefangenen Fischs
    float fy = 0;
    float fz = 0;
    float beeRespawn = 0; // Zeit bis zur Wiederkehr der Biene
    float beeAttackCooldown = 0; // Zeit bis zum nächsten Stich
    float beeHealth = 1; // Lebenspunkte der Biene
    bool beePresent = true; // Biene ist da
    float ceremony = 0; // Ablaufzeit des Gesprächs
    float deathTimer = 0; // Ablaufzeit der Todessequenz
    float accum = 0; // noch nicht simulierte Zeit
    float fade = 0; // Einblendung nach dem Erscheinen
    float sceneTime = 0; // Ablaufzeit der Absturzsequenz
    float foot = 0; // Zeit bis zum nächsten Schrittgeräusch
    float moveX = 0; // gewünschte Laufrichtung X
    float moveZ = 0; // gewünschte Laufrichtung Z
    float breath = 0; // Zeit bis zum nächsten Atemgeräusch
    float breathNext = 0; // Zeit bis zum nächsten Beatmungsklang am Atmungskanister
    float reactionTime = 0; // Zeit bis zur nächsten Reaktion auf Hitze oder Kälte
    float playerBreathTimer = 0; // Zeit bis zur nächsten Atemwolke der Spielfigur
    float npcBreathTimer = 1.3f; // Zeit bis zur nächsten Atemwolke des Inuit
    string feedbackText = ""; // Text der Sprechblase
    float feedbackTimer = 0; // Restzeit des Hinweises
    bool showFeedbackText = false; // Hinweis als Text anzeigen

    [
        SerializeField,
        Tooltip(
            "Ambient loops by biome: 0 jungle, 1 autumn, 2 desert, 3 winter, 4 water. Empty slots use built-in defaults."
        )
    ]
    AudioClip[] biomeAmbience = new AudioClip[5];
    float cx = 0; // Position der Kamera
    float cy = 0;
    float cz = 0;
    float ang = 0; // Blickrichtung der gezeichneten Kamera
    float pan = 0; // Neigung der gezeichneten Kamera
    float roll = 0; // Rollen der Kamera
    float fov = 57; // Sichtfeld in Grad
    float dust = 0; // Anteil der Wüstenstimmung
    float snow = 0; // Anteil der Schneestimmung
    float tide = 0; // Anteil der Wasserstimmung
    float leaf = 0; // Anteil der Herbststimmung
    bool oldSave = false; // Spielstand stammt aus einer früheren Version
    bool stinger = false; // Bienenstachel gefunden
    bool mild = false; // reduzierte Kamerabewegung
    bool invertDrive; // Option "Invert Drive Camera"
    bool grounded = true; // Figur steht auf dem Boden
    bool fast = false; // Eingabe: sprinten
    bool sneak = false; // Eingabe: schleichen
    bool aim = false; // Eingabe: zielen
    bool shoot = false; // Eingabe: Angriff gehalten
    bool jump = false; // Eingabe: springen
    bool use = false; // Eingabe: interagieren
    bool tap = false; // Eingabe: Angriff frisch gedrückt
    bool debugOpen = false; // Debug-Menü ist offen
    int debugResumeState = StatePlaying; // Zustand vor dem Debug-Menü
    bool wasAtFire = false; // war im letzten Schritt an einer Heilstation
    bool fireComforted = false; // vollständige Heilung wurde schon kommentiert
    float healBubbleTimer = 0; // Zeit bis zur nächsten Luftblase
    int mobileMoveFinger = -1; // Finger auf dem Steuerkreuz
    int mobileLookFinger = -1; // Finger für die Kamera
    Vector2 mobileMoveStart = Vector2.zero;
    Vector2 mobileMove = Vector2.zero;
    Vector2 mobileLookLast = Vector2.zero;
    Vector2 mobileLookDelta = Vector2.zero;
    bool mobileFire = false;
    bool mobileFireTap = false;
    bool mobileAim = false;
    bool mobileRun = false;
    bool mobileSneak = false;
    bool mobileJump = false;
    bool mobileUse = false;
    int resumeState = StatePlaying; // Zustand vor der Pause
    float safeX = 0; // letzter sicherer Punkt
    float safeZ = 0; // letzter sicherer Punkt
    float safeYaw = 0; // Blickrichtung am letzten sicheren Punkt
    float injury = 0; // sichtbare Verletzung 0 bis 1
    float crouch = 0; // Hocke 0 bis 1
    float hand = 0; // Restzeit der Greifbewegung
    float pant = 0; // Zeit bis zum nächsten Keuchen
    float master = 1; // Gesamtlautstärke
    float music = 1; // Musiklautstärke
    float effects = 1; // Effektlautstärke
    float nature = 1; // Umgebungslautstärke
    float bodySounds = 1; // Lautstärke der Figuren
    float chatter = 0; // Zeit bis zur nächsten Silbe
    float animalCall = 2; // Zeit bis zum nächsten Dschungelruf
    float dropX = -32; // Fundort der Angel
    float dropZ = 24; // Fundort der Angel
    float beeFall = 0; // Restzeit, in der die Biene flieht und sich eingräbt
    float beeBorn = -99; // Zeitpunkt ihrer letzten Wiederkehr (Spieluhr)
    float catchTime = 0; // Restzeit der Angelbewegung
    bool coat = false; // besitzt den Schneeanzug
    bool rod = false; // besitzt die Angel
    bool laser = false; // besitzt den Schneeball-Handschuh (früher Laser)
    float delay = 0; // Zeit bis der Faustschlag trifft
    float walkRate = 0; // geglättete Laufgeschwindigkeit
    float sprintBlend = 0; // Anteil der Sprintanimation
    float airBlend = 0; // Anteil der Sprunganimation
    float landDip = 0; // Einfedern bei der Landung
    float landingStage = 1; // Ablauf der Landung von 0 bis 1

    // Barrierearmut, gespeichert unter fernlicht.screenEffects, fernlicht.flashes
    float screenEffects = 1; // Stärke der Bildschirmeffekte je Biom, 0 = aus
    bool flashes = true; // Blitze im Wasserbiom und andere schnelle Helligkeitswechsel
}
