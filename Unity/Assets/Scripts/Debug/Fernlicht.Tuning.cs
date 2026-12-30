using UnityEngine;

// Einstellbare Werte: Vorgaben und Laden. Regler, Speichernamen und Presets stehen in Fernlicht.Tools.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        // Sichtweiten in Metern ab der Kamera, Debug-Seite Distance
        public float lodDetail = 70; // ab hier genügt das vereinfachte Fernmodell
        public float lodShadow = 25; // ab hier wirft das Fernmodell den Schatten
        public float seeShadow = 50; // Schatten, mehr als 50 m fasst das Schattenbild nicht
        public float seeProps = 110; // Bäume, Felsen, Pflanzen
        public float seeGrass = 85;
        public float seeLand = 220; // Geländestücke
        public float seeSky = 400; // Wolken und Berge
        public float seeDecor = 1.6f; // Faktor auf die Sichtweite jedes Dekorationsstücks
        public float decorLimit = 48; // höchstens so viele Dekorationsstücke im Bild
        public float seeEffects = 45; // Gischt am Kühlrohr
        public float seeAnimals = 95;
        public float seeEyes = 45; // Leuchtaugen bei Nacht
        public float wreckFire = 1; // Größe der Feuer am Raumschiff, 0 = aus
        public float wreckLight = 1; // Feuerschein auf der Umgebung, 0 = aus
        public float wreckSmoke = 1; // Dichte des Rauchs dort, 0 = aus
        public float seePeople = 120; // Inuit, Biene, Respawnkanister
        public float seeLamps = 35; // Lichtschein von Lampen, ab der Figur

        // Abstand zur Figur, ab dem etwas zu leuchten beginnt (m), Debug-Seite Glow, siehe Rendering/Fernlicht.Glow.cs
        public float glowStation = 120; // Licht, Ring, Leuchtfarben und Schein der Atmungskanister
        public float glowBloom = 35; // Lichtschein der Leuchtblüten
        public float glowRuin = 35; // Lichtschein der Ruinen
        public float glowApe = 26; // Früchte am Gorillaplatz
        public float glowLampGlass = GlowFar; // Lampenglas, der Lichtschein ist seeLamps
        public float glowBloomPetals = GlowFar;
        public float glowRuinStone = GlowFar; // Schriftzeichen
        public float glowIgloo = GlowFar;
        public float glowMast = 1000; // rotes Leuchtfeuer, weist den Weg über die ganze Karte
        public float mastRise = 9; // so viel höher als früher (12.9 m) ragt der Funkmast des Inuit (m)
        public float glowHive = GlowFar; // Waben und kreisende Funken
        public float glowWreck = GlowFar;
        public float glowDock = GlowFar; // Greifhaken-Stationen und das Seil des Hakens
        public float glowChest = GlowFar;
        public float glowCrate = GlowFar;
        public float glowItems = GlowFar; // Seile und Angel, wenn sie in der Welt liegen
        public float glowInuit = GlowFar; // Ausrüstung des Inuit
        public float glowRoom = GlowFar; // Lichterkette und Hängelampe im Iglu
        public float glowStar = GlowFar; // Respawnkanister
        public float glowSignal = GlowFar; // blinkende Masten im Schnee
        public float glowSolar = GlowFar;
        public float glowPipe = GlowFar;
        public float glowGlowFern = GlowFar;
        public float glowMushrooms = GlowFar;
        public float glowFerns = GlowFar;
        public float glowGrass = GlowFar; // Blüten im Gras
        public float glowPlantain = GlowFar; // Bananenstauden am Gorillaplatz
        public float glowVines = GlowFar; // Ranken und Astwerk
        public float glowLilies = GlowFar;
        public float glowTrees = GlowFar; // Bänder und Knospen an Bäumen
        public float glowCactus = GlowFar;
        public float glowCrystals = GlowFar; // Eis
        public float glowSpires = GlowFar; // Felsnadeln
        public float glowCastle = GlowFar; // Fenster der Holzburg
        public float glowTemple = GlowFar; // Tempel und Kristalle des Gorillaplaneten
        public float glowAnimals = GlowFar; // Leuchtmuster der Tiere, mal Faktor der Art
        public float glowFlames = GlowFar; // Flammen und Düsen der Tiere, mal Faktor der Art
        public float glowFireflies = 40; // Glühwürmchen, sie schweben nur bis rund 25 m
        public float glowSunDust = 40; // Sonnenstaub im Herbst
        public float glowSparks = 40; // Funken in der Wüste
        public float fog = 1; // Dichte des Nebels, er begrenzt die Sicht zusätzlich

        // Menüs, Debug-Seite Menus. Farbtöne in Grad: 48 = Gelb, 188 = Cyan der HP-Anzeige
        public float menuHue = 48; // Flächen, Schrift und Füllungen
        public float menuTrimHue = 188; // Rahmen, Reglergriffe, geänderte Werte
        public float menuVolume = 1; // Menügeräusche
        public float menuRide = 1; // Rückengerät abnehmen, 0 = Hologramm schwebt sofort vor der Kamera
        public float menuOpenTime = .9f; // Fahrt vor das Hologramm (s)
        public float menuCloseTime = .6f; // Rückweg (s)
        public float menuMildTime = .45f; // Anteil dieser Zeiten bei reduzierter Kamerabewegung
        public float menuHoldFront = .42f; // Abstand der Scheibe vor der Hüftachse (m)
        public float menuHoldHeight = .16f; // Höhe der Scheibe über der Hüfte (m)
        public float menuHoldTilt = 66; // Neigung, 90 = strahlt senkrecht nach oben (Grad)
        public float menuFov = 42; // Bildwinkel vor dem Hologramm
        public float noticeTime = 5.5f; // Dauer des Hinweises nach dem Intro (s), 0 = aus
        public float noticeSize = 34.0f; // Schriftgröße des Hinweises
        public float quitSleep = 1.0f; // beim Beenden legt sich die Figur schlafen (1 = ja)
        public float quitPace = 1f; // Tempo des ganzen Schlafengehens (2 = doppelt so schnell)
        public float quitLieTime = 3.0f; // so lange legt sie sich hin (s)
        public float quitSleepTime = 3.2f; // so lange schläft sie (s)
        public float quitFadeTime = 1.2f; // Abblenden danach (s)
        public float quitVolume = 0.7f; // Lautstärke des Schnarchens
        public float dangerGlow = 0; // Gefahrenhinweis auch ohne Rucksack-Upgrade zeigen
        public float nightLight = 1; // Helligkeit der Nacht

        // Hologramm V-tistics, Debug-Seite Hologram
        public float holoFont = 1; // eigene Digitalschrift, 0 = Schrift der Oberfläche
        public float holoTextSize = 1;
        public float holoWeight = 1; // Strichstärke
        public float holoTracking = .1f; // Abstand der Zeichen, Anteil der Schrifthöhe
        public float holoSubSize = 12; // Schrifthöhe des Untertitels
        public float holoSubSlant = 14; // Neigung des Untertitels (Grad)
        public float holoHue = 46; // Farbe
        public float holoBack = .72f; // Deckkraft des Hintergrunds
        public float holoScan = 1; // Zeilen der Projektion
        public float holoGlow = 1; // Schein um die Schrift
        public float holoFlicker = 1; // Stärke des Flackerns
        public float holoFlickerSpeed = 1;
        public float holoGlitch = 1; // Häufigkeit und Stärke verrutschter Zeilen
        public float holoOpenVolume = 1;
        public float holoCloseVolume = 1;

        public float sprintGate = 3.8f; // Tempo, ab dem die Sprintanimation einsetzt (m/s)
        public float sneakSpeed = 2.16f; // Tempo beim Schleichen
        public float jumpForce = 7.49f; // Absprungtempo
        public float gravity = 21.5f; // Schwerkraft
        public float accel = 14.0f; // Beschleunigung
        public float wetSpeed = 0.71f; // Tempofaktor im Wasser
        public float aimSpeed = 0.81f; // Tempofaktor beim Zielen
        public float grappleSpeed = 0.856f; // Tempo des Greifhakens
        public float grappleRange = 37.0f; // Reichweite des Greifhakens (m)
        public float cadence = 1.0f; // Schrittfrequenz

        // Figur: Gesicht, Kleidung und Ausrüstung
        public float faceHurt = .75f; // ab diesem Lebensanteil sieht die Figur angeschlagen aus
        public float faceWounded = .45f; // ab hier verletzt
        public float faceCritical = .2f; // ab hier kritisch
        public float facePreview = 0; // Ausdruck festhalten: 0 = nach HP, 1 = gesund bis 4 = kritisch
        public float faceScars = 3; // Narben nach der Bruchlandung, 0 = keine bis 3 = alle
        public float faceDirt = 3; // Schmutz im Gesicht, ebenso
        public float ledGlow = 1; // Helligkeit der LEDs am Gürtel
        public float ledFlicker = 1; // Tempo ihres Flackerns, 0 = gleichmäßig
        public float ledWorking = 5; // so viele der acht LEDs leuchten noch
        public float chestGauge = 1; // Größe der eckigen HP-Anzeige auf der Brust
        public float packGap = .05f; // Abstand des schwebenden Rückengeräts zum Rücken
        public float packHover = 1; // Stärke des Schwebens
        public float packHoverSpeed = 1;
        public float packColor = 0; // 0 = Farbe aus dem Figureneditor, sonst eine feste
        public float packShade = 1; // Helligkeit der Farbe
        public float orbYellow = 0; // HP-Kugel am Rücken immer gelb (0 = Farbe nach Gesundheit)
        public float chestYellow = 0; // dasselbe für die eckige Anzeige auf der Brust
        public float lookDrag = 1; // Drehen der Figur im Editor: Maus und Pfeiltasten
        public float antennaWobble = 1; // Wackeln der geknickten Antenne
        public float randomLook = 1; // Figureneditor beginnt mit einer zufälligen Figur (0 = aus)
        public float xp = 1.0f; // Faktor für das Sprint-Training
        public float notice = 3.5f; // Dauer der Stufenanzeige in Sekunden
        public float arrow = 1.0f; // Größe des Stufenpfeils
        public float projection = 1.0f; // Tempo des Hologramms
        public float damage = 1.0f; // Faktor für Schaden an der Spielfigur
        public float grace = 0.91f; // Unverwundbarkeit nach einem Treffer in Sekunden
        public float laserPower = 3.0f; // Schaden der früheren Strahlenwaffe
        public float snowballPower = 3.0f; // Schaden des Schneeballs
        public float snowballWinter = 0; // Anteil davon bei Tieren aus dem Winterbiom, 0 = kein Schaden
        public float snowballSpeed = 26.0f; // Fluggeschwindigkeit des Schneeballs (m/s)
        public float snowballFireRate = 3.0f; // Würfe pro Sekunde
        public float animalDamage = 1.0f; // Faktor für Schaden durch Tiere
        public float nightDamageMultiplier = 1.55f; // zusätzlicher Schadensfaktor bei Nacht
        public float beamRange = 49.0f; // Reichweite des Schneeballs
        public float aimRadius = 1.17f; // Zieltoleranz
        public float punchPower = 1.0f; // Schaden des Faustschlags
        public float punchReach = 2.88f; // Reichweite des Faustschlags
        public float armor = 0.65f; // zusätzliche Widerstandskraft der Tiere bei Nacht
        public float bite = 2.8f; // Trefferreichweite der Tiere
        public float guardEnabled = 1.0f; // Inuit verteidigt sich (1 = ja)
        public float guardRadius = 22.0f; // Wachradius des Inuit
        public float guardInterval = 0.48f; // Pause zwischen den Schüssen des Inuit
        public float guardDamage = 1.8f; // Schaden durch den Inuit
        public float guardTurn = 11.0f; // Drehtempo des Inuit
        public float animalCadence = 1.0f; // Schrittfrequenz der Tiere
        public float respawnTime = 30.0f; // Sekunden bis zur Wiederkehr der Tiere
        public float aggro = 1.0f; // Faktor für die Aufmerksamkeit der Tiere
        public float nightSense = 1.25f; // Faktor für die Aufmerksamkeit der Tiere bei Nacht
        public float turnRate = 1.0f; // Drehtempo der Tiere
        public float nightRush = 0.24f; // Tempozuschlag der Tiere bei Nacht
        public float patrol = 1.0f; // Tempofaktor beim Umherstreifen
        public float chase = 1.0f; // Tempofaktor bei der Verfolgung
        public float apeSpeed = 5.23f; // Tempo des Gorillas
        public float wolfSpeed = 6.24f; // Tempo der Wölfe
        public float swarmSpeed = 12.4f; // Tempo der Krabben ohne Handschuh
        public float crabSpeed = 4.8f; // Tempo der Krabben, wenn man den Handschuh hat
        public float crabPack = 3; // so viele Krabben greifen gleichzeitig an
        public float crabRing = 4.6f; // Abstand der wartenden Krabben (m)
        public float sneakSense = 3.7f; // größter Abstand, auf den Tiere eine schleichende Figur bemerken (m)
        public float nightWindup = 0.82f; // Dauer des Ausholens bei Nacht im Verhältnis zum Tag
        public float nightPause = 0.74f; // Pause zwischen Angriffen bei Nacht im Verhältnis zum Tag
        public float blowStrike = 0.15f; // so lange vor dem Treffer beginnt der sichtbare Schlag der Tiere (s)
        public float blowHold = 0.1f; // Nachhalten nach dem Treffer (s)
        public float blowReturn = 0.42f; // Rückkehr in die Ausgangslage (s)
        public float blowPower = 1.0f; // Weite der Schlagbewegung
        public float threat = 1.0f; // Drohhaltung im Angriff: Brauen, rote Augen, Größe, Zittern
        public float fleeTime = 1.25f; // so lange flieht ein besiegtes Tier, bevor es sich eingräbt (s)
        public float fleeSpeed = 6.5f; // Tempo der Flucht (m/s)
        public float riseTime = 1.7f; // Dauer des Ausgrabens (s)
        public float drillSize = 1.0f; // Größe des Bohrers
        public float drillVolume = 0.8f; // Lautstärke des Bohrens
        public float crabStagger = 0.35f; // Abstand, in dem die Krabben auftauchen (s)
        public float monkeyPlay = 1.0f; // wie oft Affen klettern, 0 = nie
        public float monkeySwing = 0.65f; // Anteil der Affen, die danach zum nächsten Baum schwingen
        public float monkeyClimb = 1.7f; // Klettertempo (m/s)
        public float monkeyHang = 6.0f; // so lange hängen sie kopfüber (s)
        public float parrotPerch = 0.6f; // Anteil der Zeit, den Papageien auf Ästen sitzen
        public float lootSpin = 1.4f; // Drehung schwebender Beute (rad/s)
        public float lootHeight = 0.65f; // Schwebehöhe der Beute (m)
        public float stingReach = 1.28f; // Reichweite des Bienenstichs (m)
        public float stingPause = 2.2f; // Pause zwischen zwei Stichen (s)
        public float smallNight = 0.5f; // ab diesem Grad der Nacht greifen Vögel und Fische an (0 = immer, 1 = tiefste Nacht)
        public float birdInterval = 14.0f; // Pause zwischen zwei Sturzflügen (s)
        public float birdWarning = 1.2f; // Dauer der Warnung vor dem Sturzflug (s)
        public float birdSpeed = 10.5f; // Tempo im Sturzflug (m/s)
        public float birdReturn = 1.8f; // Dauer des Rückflugs auf die Kreisbahn (s)
        public float fishReach = 1.5f; // Abstand, auf den Fische zubeißen (m)
        public float fishWarning = 0.7f; // Dauer der Warnung vor dem Biss (s)
        public float fishPause = 4.0f; // Pause zwischen zwei Bissen eines Fischs (s)
        public float vision = 15.0f; // Sichtweite der Biene
        public float cone = 0.26f; // Sichtfeld der Biene (1 = nur geradeaus)
        public float hearing = 1.0f; // Gehör der Biene
        public float escapeTime = 5.4f; // Fluchtdauer der Biene
        public float fishing = 5.4f; // Reichweite der Angel
        public float biteTime = 1.6f; // vom Auswerfen bis zum Anbiss (s)
        public float waspHeight = 1.9f; // Flughöhe der Wespen über dem Boden (m)
        public float waspDistance = 7.0f; // Abstand, den die Wespen zur Spielfigur halten (m)
        public float waspSalvo = 2; // Raketen je Angriff
        public float waspRocketSpeed = 9.0f; // Tempo der Raketen (m/s)
        public float waspRocketSteer = 0.35f; // so schnell lenken die Raketen nach (Bogenmaß/s)
        public float waspRocketRange = 24.0f; // nach dieser Strecke zerplatzen die Raketen (m)
        public float waspBlast = 0.9f; // Explosionsradius der Raketen (m)
        public float waspRocketSize = 1.0f; // Größe der Raketen
        public float waspJetSize = 1.0f; // Größe der Düsenflammen
        public float nightCreatures = 1; // Nachttiere erscheinen (0 = nie)
        public float nightCreaturesFrom = 0.6f; // ab diesem Grad der Nacht (0 = Dämmerung, 1 = tiefste Nacht)
        public float nightProwl = 0.75f; // so oft streifen sie um die Spielfigur statt durch ihr Biom (0 bis 1)
        public float owlKickLength = 5.2f; // so weit streckt die Eule ihr Gummibein (m)
        public float owlKickTime = 0.16f; // so schnell schießt das Bein heraus (s)
        public float owlPush = 6.0f; // Stoß durch den Tritt (m/s)
        public float owlFly = 1.5f; // Flughöhe der Eule über dem Boden (m)
        public float snailTurn = 1.1f; // so schnell dreht sich die Schnecke auf der Stelle (Bogenmaß/s)
        public float snailPivot = 0.8f; // ab dieser Abweichung dreht sie erst, bevor sie anfährt (Bogenmaß)
        public float snailCharge = 11.0f; // Tempo der Riesenschnecke beim Überrollen (m/s)
        public float snailChargeTime = 1.4f; // Dauer des Anlaufs (s)
        public float snailSteer = 0.5f; // so stark lenkt sie dabei nach (Bogenmaß/s)
        public float snailGrip = 1.0f; // Haftung der Ketten, kleiner = mehr Drift
        public float snailDrift = 5.0f; // Drehung beim Handbremsendrift (Bogenmaß/s)
        public float yetiCharge = 8.5f; // Tempo des Jetis mit den Sägehänden (m/s)
        public float yetiChargeTime = 1.3f; // Dauer dieser Fahrt (s)
        public float yetiSteer = 0.9f; // so stark lenkt er dabei nach (Bogenmaß/s)
        public float yetiSawSize = 1.0f; // Größe und Reichweite der Sägehände
        public float squidBubbles = 9; // Blubberblasen je Angriff
        public float squidBubbleSpeed = 3.2f; // Tempo der Blasen (m/s)
        public float squidBubbleSteer = 1.8f; // so stark verfolgen sie die Spielfigur (Bogenmaß/s)
        public float squidBubbleLife = 6.0f; // nach dieser Zeit zerplatzen sie (s)
        public float squidBubbleSize = 0.2f; // Radius der Blasen (m)
        public float squidDistance = 8.0f; // Abstand, den der Tintenfisch hält (m)
        public float inuitSleeps = 1; // der Inuit schläft nachts im Iglu (0 = bleibt draußen)
        public float inuitSleepFrom = 0.5f; // ab diesem Grad der Nacht geht er schlafen
        public float inuitSnore = 0.8f; // Lautstärke des Schnarchens
        public float inuitSnoreText = 16.0f; // so weit ist "zZzZzZz" zu sehen (m)
        public float bearFlameDamage = 8.0f; // Feuerschaden des Eisbären, zusätzlich zum Prankenhieb
        public float bearBurnTime = 2.0f; // Zeit, auf die sich der Feuerschaden verteilt (s)
        public float bearFlameSize = 1.0f; // Größe der Flammen an den Schlagringen
        public float bearKnuckleSize = 1.0f; // Größe der Schlagringe
        public float brownShoeSize = 1.0f; // Größe der Schuhe des Braunbären

        // Atmungskanister, Seite Breathing Canisters. 1 = Welt des Seeds, in der Wüste gibt es von sich aus keine
        public float canisterJungle = 1;
        public float canisterAutumn = 1;
        public float canisterDesert = 0;
        public float canisterSnow = 1;
        public float canisterWater = 1;
        public float canisterClear = .75f; // so stark durchdringt das Leuchten den Nebel
        public float canisterHalo = 1; // Größe des Scheins aus der Ferne
        public float treeSolid = 1; // Baumstämme sind Hindernisse

        // Aufheben, Seite Gear
        public float pickupReach = 1.15f; // so nah berührt die Figur ein Fundstück (m)
        public float stowTime = .75f; // Flug an den Platz am Rückengerät (s), 0 = sofort

        // Hinweis auf die Taste je Kategorie, Seite Texts, siehe UI/Fernlicht.PromptRules.cs
        public float hintPlayer = 1;
        public float hintInuit = 1;
        public float hintIgloo = 1;
        public float hintFinds = 1;
        public float hintStar = 1;
        public float hintTerminal = 1;
        public float hintStation = 1;
        public float hintGrapple = 1;

        public float vineLoose = .75f; // wie locker eine Liane schwingt, 0 = träge
        public float vineSlack = .035f; // Durchhang zwischen Ast und Händen
        public float vineStretch = .05f; // Dehnung unter dem Gewicht des Affen
        public float monkeyBed = 1; // Affen schlafen kopfüber im Baum
        public float sleepMotion = 1; // Atmen, Umdrehen und Träumen im Schlaf

        // Lichtfunken des Respawnkanisters, siehe Rendering/Fernlicht.StarSky.cs
        public float starSkyEvery = 3.2f;
        public float starSkyHeight = 34;
        public float starSkySpeed = 15;
        public float starSkySize = 13;
        public float starSkyLast = 13;
        public float starSkyCarried = 0;

        // Zweidimensionaler Bildrand je Biom, siehe Resources/BiomeLens.shader
        public float rimJungle = 1;
        public float rimAutumn = 1;
        public float rimDesert = 1;
        public float rimSnow = 1;
        public float rimWater = 1;
        public float rimSize = .1f; // Tiefe des Rands als Anteil der Bildhöhe
        public float rimMotion = 1;

        public float gazeFriends = 0; // Kopf dreht sich auch zu verbündeten Tieren
        public float inuitLocked = 1; // nachts öffnet nichts die Tür des Iglus
        public float boulderFrom = 7; // Uhrzeit, zu der der Felsen auf dem Gorilla liegt
        public float boulderTo = 18;
        public float apeLeapBare = 1.8f; // Sprunghöhe des Gorillas ohne Stiefel (m), 0 = springt nur mit
        public float exposure = 1.0f; // Faktor für alle Klimaschäden
        public float jungle = 0.18f; // Lebensverlust pro Sekunde im Dschungel
        public float autumn = 0.58f; // Lebensverlust pro Sekunde im Herbst
        public float sprayClimate = 0.18f; // Lebensverlust pro Sekunde unter dem Wasser der Schildkröte (wie Dschungel)
        public float desert = 2.65f; // Lebensverlust pro Sekunde in der Wüste
        public float frost = 6.4f; // Lebensverlust pro Sekunde im Schnee ohne Anzug
        public float insulated = 0.51f; // Lebensverlust pro Sekunde im Schnee mit Anzug
        public float heating = 5.0f; // Erhitzung pro Sekunde
        public float cooling = 11.0f; // Abkühlung pro Sekunde
        public float thirst = 1.0f; // Durstfaktor
        public float hydration = 8.0f; // Wasseraufnahme pro Sekunde
        public float healing = 13.0f; // Heilung pro Sekunde
        public float healArea = 3.38f; // Radius der Heilstationen
        public float timeScale = 1.0f; // Spieltempo
        public float threatHint = 1.0f; // Stärke des Gefahrenhinweises am Bildrand
        public float lightning = 1.0f; // Häufigkeit der Blitze im Wasserbiom
        public float lightningLight = 1.0f; // so hell beleuchtet ein Blitz Landschaft und Himmel
        public float lightningFlicker = 3; // Lichtstöße je Blitz
        public float lightningBolts = .75f; // Anteil der Blitze, die man als Linie am Himmel sieht
        public float thunderVolume = 1.0f; // Lautstärke des Donners
        public float rainAmount = 1.0f; // Menge der Regentropfen
        public float rainStrength = 1.0f; // Größe, Deckkraft und Tempo der Tropfen, Ringe am Boden
        public float rainVolume = 1.0f; // Lautstärke des Regens
        public float nightRespawn = 1.5f; // Tempo der Wiederkehr der Tiere bei Nacht
        public float weather = 2.0f; // Partikeldichte des Wetters
        public float wind = 1.0f; // Windfaktor für alle Biome
        public float snowWind = 15.6f; // Wind im Schnee
        public float sandWind = 7.2f; // Wind in der Wüste
        public float rainWind = 6.8f; // Wind im Wasserbiom
        public float leafWind = 3.26f; // Wind in Herbst und Dschungel
        public float sensitivity = 1.0f; // Kameraempfindlichkeit
        public float baseFov = 56.0f; // Sichtfeld in Grad
        public float scope = 13.0f; // Verengung des Sichtfelds beim Zielen
        public float distance = 4.43f; // Kameraabstand
        public float shoulderOffset = 0.69f; // seitlicher Kameraversatz
        public float shakeScale = 1.0f; // Kamerawackeln
        public float bob = 0.006f; // Kopfbewegung beim Laufen
        public float rollScale = 0.46f; // Kameraneigung beim Drehen
        public float kickScale = 0.105f; // Kamerabewegung beim Wurf
        public float commentBubbles = 0.0f; // kurze Kommentare der Figur auch als Sprechblase zeigen (1 = ja)
        public float starChance = 12.0f; // Wahrscheinlichkeit für einen Seestern je besiegtem Feind am Tag (%)
        public float starChanceNight = 12.0f; // dasselbe für Gegner bei Nacht und Nachttiere (%)
        public float starCarrySize = 0.3f; // Größe am Rucksack (m)
        public float starPlacedSize = 1.25f; // Größe im platzierten Zustand (m)
        public float starSense = 16.0f; // ab hier bemerkt er die Spielfigur und hält an (m)
        public float starFaceRadius = 60.0f; // ab hier dreht er sich zur Spielfigur, von hinten wäre das R spiegelverkehrt (m)
        public float starWaveRadius = 7.0f; // ab hier winkt er (m)
        public float starSpin = 0.7f; // Umdrehungen je Sekunde als Windrad
        public float starPropeller = 5.0f; // Umdrehungen je Sekunde der Propeller
        public float starHover = 0.18f; // Abstand vom Boden im platzierten Zustand (m)
        public float starSide = 0.5f; // Platz am Rucksack: nach rechts (m)
        public float starBack = 0.5f; // Platz am Rucksack: nach hinten (m)
        public float starHeight = 1.5f; // Platz am Rucksack: über dem Boden (m)
        public float starFlight = 38.0f; // Tempo beim Transport (m/s)
        public float starFaceCamera = 1.0f; // getragen zur Kamera schauen, damit das R lesbar ist (0 = Laufrichtung)
        public float starHelpSize = 0.85f; // Größe beim Helfen am Todesort (m)
        public float starHelpCome = 2.3f; // Anflug am Todesort, die Figur sinkt zusammen (s)
        public float starHelpRise = 2.8f; // Aufstehen am Todesort (s)
        public float starHelpWave = 2.0f; // Abschied am Todesort (s)
        public float starBreathTime = 4.5f; // Beatmung mit CO2 im Stehen (s)
        public float starBreathBubbles = 18.0f; // CO2-Blasen je Sekunde
        public float starBreathGap = 0.8f; // Abstand beim Beatmen (m)
        public float starLife = 100.0f; // CO2 nach der Beatmung (% des Höchstwerts der aktuellen Stufe)
        public float starTake = 2.2f; // so nah lässt sich der platzierte mit E aufheben (m)
        public float starHum = 0.55f; // Lautstärke der Propeller im Winkradius
        public float starLed = 1.1f; // LED an der Propellerstange: Blinken je Sekunde (0 = aus)
        public float starLedSize = 1.0f; // Größe der LED
        public float breathVolume = 0.75f; // Beatmungsklang am Atmungskanister und beim Respawn
        public float breathEvery = 2.1f; // Abstand der Atemzüge am Atmungskanister (s)
        public float chokeVolume = 0.95f; // Erstickungsgeräusch beim Tod
        public float deathLoads = 1.0f; // nach dem Tod den letzten Spielstand laden, wenn kein Respawn möglich ist (1 = ja)
        public float deathLoadTime = 1.8f; // Abblenden vor dem Laden (s)
        public float starShield = 6.0f; // Schutz nach dem Aufstehen (s)
        public float starScare = 9.0f; // so weit hält der Helfer Tiere fern (m)
        public float termSide = 3.4f; // Terminal: Abstand seitlich der Nase des Wracks (m)
        public float termAhead = 5.6f; // Terminal: Abstand zur Mitte des Wracks nach vorn (m)
        public float termHeight = 2.1f; // Terminal: Schwebehöhe der Bildschirmmitte (m)
        public float termSize = 1.0f; // Terminal: Größe
        public float termLean = 6.0f; // Terminal: Neigung nach hinten (Grad)
        public float termRoll = 4.0f; // Terminal: Schräglage (Grad)
        public float termSway = 0.055f; // Terminal: wie weit es auf und ab schwebt (m)
        public float termWobble = 2.6f; // Terminal: wie stark es kippelt (Grad)
        public float termSpeed = 1.0f; // Tempo des Schwankens, auch beim Knopf
        public float termProject = 0.26f; // Abstand der Projektion vor dem Rahmen (m)
        public float termBright = 1.0f; // Helligkeit der Projektion
        public float termGlow = 60.0f; // ab hier leuchten Projektion und Knopf (m)
        public float termSee = 140.0f; // Sichtweite des Terminals (m)
        public float termText = 1.0f; // Schriftgröße auf der Projektion
        public float termLongDate = 0.0f; // Datum ausgeschrieben statt in Zahlen (1 = ja)
        public float termFlicker = 1.0f; // Stärke der Bildstörungen
        public float termSparks = 26.0f; // Funkenschläge je Minute
        public float termSparkCount = 9.0f; // Funken je Funkenschlag
        public float termSparkSize = 1.0f; // Größe der Funken
        public float termSparkSee = 45.0f; // Sichtweite der Funken (m)
        public float termVolume = 1.0f; // Lautstärke von Funken und Speichern
        public float keyTop = 0.86f; // Speicherknopf: Höhe der Oberseite über dem Boden (m)
        public float keyWide = 0.74f; // Speicherknopf: Durchmesser (m)
        public float keyHover = 0.06f; // Speicherknopf: Luft zwischen Knopf und Roboterarm (m)
        public float keyGap = 1.35f; // Speicherknopf: Platz vor dem Rahmen (m)
        public float keySide = 0.0f; // Speicherknopf: Platz rechts der Bildschirmmitte (m)
        public float keySway = 0.02f; // Speicherknopf: wie stark er schwebt (m)
        public float keyBright = 1.0f; // Speicherknopf: Helligkeit
        public float keyThrow = 3.4f; // Rückstoß vom Knopf nach hinten (m/s)
        public float keyThrowUp = 4.4f; // Rückstoß vom Knopf nach oben (m/s)
        public float armSize = 0.74f; // Roboterarm: Größe
        public float thumbTime = 2.8f; // Roboterarm: so lange zeigt er den Daumen (s)
        public float thumbGlow = 1.0f; // Roboterarm: Leuchten der Hand dabei, 0 = aus
        public float thumbGlowSize = 1.0f; // Roboterarm: Größe des Scheins
        public float thumbGlowHue = 50.0f; // Roboterarm: Farbe des Leuchtens (Grad), 50 = gelb
        public float gloveSwapTime = 0.9f; // Dauer beim Wechsel zwischen Fäusten und Handschuh (s)
        public float starFall = 4.0f; // aus dieser Höhe fällt die Figur noch zu Boden, sonst wird sie getragen (m)

        // Greifhaken und Beute, Debug-Seite Gear
        public float ropeChance = 100.0f; // Wahrscheinlichkeit, dass das Känguru das Seil verliert (%)
        public float ropeCertain = 4; // spätestens beim so vielten KO fällt es, 0 = keine Garantie
        public float grappleGround = 1; // so viele Hügel sind vom Wüstenboden aus erreichbar, von unten gezählt
        public float fuseTime = 5.6f; // Kombinieren: Dauer bis zum fertigen Gegenstand (s), 0 = ohne Vorführung
        public float fuseSize = 0.3f; // Kombinieren: Größe der Gegenstände (Anteil der Bildhöhe)
        public float fuseDistance = 1.5f; // Kombinieren: Abstand zur Kamera (m)
        public float fuseSpins = 9.0f; // Kombinieren: Umdrehungen bis zum Atom
        public float fuseAtom = 0.36f; // Kombinieren: Radius des fertigen Atoms (Anteil der Bildhöhe)
        public float fuseVolume = 0.8f; // Kombinieren: Lautstärke
        public float hookTime = 0.32f; // so lange fliegt der Haken, bevor das Seil die Figur zieht (s)
        public float ropeWaveHeight = 0.42f; // Ausschlag der Welle im Seil (m)
        public float ropeWaveLength = 6.5f; // Abstand zweier Wellenberge (m)
        public float ropeWaveSpeed = 2.2f; // Wellen je Sekunde

        // Dämpfungssprung, Debug-Seite Gear. Stufe und Bedarf stehen auf der Seite Skills
        public float boostHeight = 3.4f; // Sprunghöhe auf Stufe 1 (m), ein Stamm ist 2,6 m höher als der vorige
        public float boostAttackLevel = 4; // ab dieser Stufe sind dabei Angriffe möglich
        public float boostAirLevel = 7; // ab dieser Stufe geht ein weiterer Abstoß in der Luft
        public float boostAirJumps = 1; // Zahl der Abstöße in der Luft
        public float boostWindow = 0.35f; // so lange nach dem Aufkommen zählt die Eingabe noch (s)
        public float boostSquash = 0.09f; // Dauer des Stauchens vor dem Abstoß (s)
        public float boostSpins = 2; // Umdrehungen der Figur

        // Sprung des Gorillas, Debug-Seite Animals
        public float apeLeap = 1.0f; // Gorilla springt mit seinen Stiefeln (1 = ja)
        public float apeLeapNear = 4.5f; // kleinster Abstand für einen Sprung (m)
        public float apeLeapFar = 17.0f; // größter Abstand (m)
        public float apeLeapWarning = 0.75f; // Dauer des Duckens vor dem Absprung (s)
        public float apeLeapHeight = 4.5f; // Höhe des Bogens (m)
        public float apeLeapSpeed = 11.0f; // Tempo über Grund (m/s)
        public float apeLeapRadius = 2.3f; // so nah trifft die Landung (m)
        public float apeLeapPause = 6.0f; // Pause zwischen zwei Sprüngen (s)

        // Iglu, Riesenfelsen und die Freunde im Dschungel, Debug-Seite Jungle
        public float visitTalk = 1.0f; // Dauer der Stimme je Zeile im Iglu
        public float visitAuto = 0.0f; // blättert nach so vielen Sekunden selbst weiter, 0 = nur mit E
        public float hostWait = 3.2f; // so lange bleibt der Inuit nach der Einladung stehen (s)
        public float hostSpeed = 1.5f; // Tempo des Inuit auf dem Weg ins Iglu (m/s)
        public float roomLight = 2.0f; // Helligkeit der Hängelampe im Iglu
        public float boulderSize = 1.5f; // Halbmesser des Riesenfelsens (m)
        public float flingReach = 6.5f; // von hier aus erreicht ihn die Angel (m)
        public float flingSpeed = 1.0f; // Tempo der ganzen Bewegung
        public float flingForce = 64.0f; // Tempo des Felsens beim Abheben (m/s)
        public float flingHeight = 320.0f; // ab dieser Höhe ist er nicht mehr zu sehen (m)
        public float rodBreaks = 1; // die Angel zerbricht nach dem Wurf
        public float rodSnapAt = 6.3f; // Zeitpunkt des Bruchs seit dem Auswerfen (s der Wurfuhr)
        public float rodSnapVolume = 1;
        public float rodBitsLie = 25; // so lange liegen die Stücke am Boden (s)
        public float thanksTime = 16.0f; // Dauer des Danks nach der Rettung (s)
        public float greetTime = 9.0f; // Dauer der Begrüßung (s)
        public float greetPause = 45.0f; // so lange muss die Figur fort gewesen sein (s)
        public float joyRing = 3.4f; // Abstand der Tiere zur Figur dabei (m)
        public float joyRun = 7.5f; // Tempo, mit dem sie herbeilaufen (m/s)
        public float joyBeat = 1.9f; // Dauer einer Geste (s)
        public float jungleVolume = 1.0f; // Lautstärke von Freude, Klagen, Schnarchen und Felsen
        public float snoreLetters = 1.0f; // schlafende Freunde zeigen Z (1 = ja)
        public float apeGap = 5.0f; // Begleiter: ab diesem Abstand zu seinem Platz läuft er nach (m)
        public float apeRun = 7.8f; // Begleiter: höchstes Tempo (m/s)
        public float apeLost = 27.0f; // Begleiter: ab hier taucht er hinter der Kamera wieder auf (m)
        public float apeTalk = 3.0f; // Begleiter: E wirkt bis zu diesem Abstand (m)
        public float apeGuard = 15.0f; // Begleiter: bekämpft Angreifer bis zu diesem Abstand zur Figur (m)
        public float apePower = 3.0f; // Begleiter: Schaden je Hieb
        public float apeEatNear = 3.4f; // so nah nimmt er die Eisbanane (m)
        public float bananaReach = 2.8f; // so nah übernimmt die Figur die Eisbanane vom knienden Tintenfisch (m)
        public float squidKneelTime = 1.3f; // so lange geht er auf die Knie (s)
        public float squidLeaveTime = 1.3f; // so lange bleibt er nach der Übergabe, bevor er sich eingräbt (s)
        public float apeIceSize = 1.16f; // Größe mit den Eisarmen
        public float apeShowSpeed = 1; // Kraftmoment nach der Eisbanane: Tempo
        public float apeShowLeap = 3.4f; // so hoch springt er dabei (m)
        public float apeFlexTime = 2.8f; // Dauer der Muskelpose (s)
        public float apeIceShards = 34; // Eisbrocken, die mit den Armen herausschießen
        public float apeIcePower = 2.5f; // Schaden mit den Eisarmen
        public float yetiBeatsApe = 3; // nach so vielen Schlägen des Jetis ist er ohne Eisarme besiegt

        // Freunde freuen sich im Vorbeilaufen, siehe Fernlicht.PassingJoy.cs
        public float passJoy = 1; // an (1) oder aus (0)
        public float passRadius = 7; // ab hier bemerken sie die Figur (m)
        public float passBirds = 9; // dasselbe für die Papageien, waagerecht gemessen (m)
        public float passTime = 3.6f; // Dauer der Freude (s)
        public float passBeat = 1.1f; // Dauer einer Geste (s)
        public float passPause = 1.5f; // kürzeste Pause bis zur nächsten Freude (s)
        public float passVolume = 1;
        public float passNight = 0; // 1 = auch nachts, dann wachen sie dafür auf

        // Ruckartige Eidechsen, siehe Fernlicht.LizardDarts.cs
        public float lizardJerk = 1; // 0 = gleichmäßig wie die anderen Tiere, 1 = ganz ruckartig
        public float lizardDash = 3.2f; // Tempo der Spurts beim Umherstreifen
        public float huntTime = 8; // Fuchs und Eidechsen: so lange holen sie nach einem Angriff auf (s)
        public float huntGain = 3.4f; // so viel schneller als die laufende Figur sind sie dabei (m/s)
        public float huntRange = 32; // weiter entfernt geben sie auf (m)
        public float lizardDashTime = .3f; // Dauer eines Spurts (s)
        public float lizardPause = .75f; // Starre zwischen zwei Spurts (s)
        public float lizardHuntPause = .16f; // dasselbe bei der Verfolgung (s)
        public float lizardZigzag = .95f; // größter Richtungswechsel je Spurt (rad)
        public float lizardTurn = 6; // Drehtempo im Spurt

        // Schneeball-Handschuh an der Hose, wenn ihn die Figur nicht trägt
        public float gloveHangSize = .82f; // Größe, 0 = unsichtbar
        public float gloveHangSide = .235f; // Abstand von der Körpermitte nach rechts (m)
        public float gloveHangHeight = .1f; // Höhe über der Hüfte (m)

        // Neue Antenne und Erddrache
        public float antennaBlink = .7f; // Blinktakt der LED (je Sekunde)
        public float antennaPingEvery = 7; // Zeit zwischen zwei Funktönen (s)
        public float antennaVolume = 1;
        public float antennaWave = .6f; // Größe der Funkwellen
        public float antennaSkyEvery = 9; // Zeit zwischen zwei Lichtsignalen am Himmel (s), 0 = keine
        public float antennaSkySize = 1.1f;
        public float dragonWaitMin = 2; // so viele Minuten nach dem Aufheben kommt er frühestens
        public float dragonWaitMax = 7; // und spätestens
        public float dragonAgain = 0; // 1 = kommt auch nach dem ersten Besuch wieder
        public float dragonComeTime = 5.5f; // Dauer des Anflugs (s)
        public float dragonSpeed = 30; // Reisetempo (m/s)
        public float dragonHeight = 54; // Flughöhe über den Biomen (m)
        public float dragonSize = 1;
        public float dragonCamera = 12.5f; // Kameraabstand beim Flug (m)
        public float dragonFog = .1f; // Nebel beim Flug (Anteil)
        public float dragonVolume = 1;
        public float hintDragon = 1; // Tastenhinweis am wartenden Drachen

        // Ritter-Universum
        public float swordColorSpeed = .28f; // Farbdurchläufe der Schwerter je Sekunde
        public float folkPace = 1; // Gehtempo der Burgbewohner
        public float frogSize = .9f; // Frosch-Barde
        public float bardEvery = 7; // Pause zwischen zwei Liedern (s)
        public float bardVolume = .7f;
        public float bardHop = .3f; // so hoch hüpft er im Takt (m)
        public float badgerSize = 1; // Dachs-Schmied
        public float smithPace = 1; // Tempo der Hammerschläge
        public float smithVolume = .6f;
        public float smithSparks = 9; // Funken je Schlag
        public float forgeGlow = 1; // Glut der Esse
        public float snailSize = 1; // Burgschnecke
        public float snailPace = .22f; // m/s
        public float snailShy = 1.9f; // näher heran zieht sie sich zurück, wenn die Figur rennt (m)
        public float snailHide = 3.5f; // so lange bleibt sie im Haus (s)
        public float snailTrail = 1; // Glanz der Schleimspur
        public float snailVolume = .7f;
        public float folkNotice = 4.5f; // ab hier beachten sie die Figur (m)
        public float kingRest = 40; // so lange sitzt das Königspaar zwischen zwei Rundgängen (s)
        public float realmVolume = 1;
        public float realmGold = .8f; // goldenes Licht, 0 = Farben wie im Dschungel
        public float realmRim = 0; // Bildrand mit Blättern, 0 = ohne

        // Regeln und Gegenangriffe in der Holzburg
        public float castleReach = 21.5f; // Regeln gelten bis zu diesem Abstand vom Hof (m)
        public float castleNoBoots = 1; // Sprungstiefel gesperrt
        public float castleNoGlove = 1; // Schneeball-Handschuh gesperrt
        public float counterLizard = 16; // Schaden des ganzen Gegenangriffs je Art
        public float counterBuffalo = 22;
        public float counterFox = 8;
        public float counterFrog = 5;
        public float counterBadger = 14;
        public float counterQueen = 4;
        public float counterKing = 6;
        public float counterPush = 8; // Rückstoß je Schuss der Büffel (m/s)
        public float counterRange = 20; // Reichweite der Revolver (m)
        public float counterPace = 3.4f; // so schnell kommen sie heran (m/s)
        public float counterChase = 3.5f; // so lange laufen sie nach (s)
        public float buffaloSize = 1.42f; // Größe der Büffel
        public float buffaloBulk = 1.24f; // ihre Breite
        public float royalCharge = 1.3f; // so lange lädt der König den Stab (s)
        public float royalHeight = 58; // Wurfhöhe (m)
        public float royalTossTime = 3; // Dauer des Wurfs (s)

        // Drachenflug zum Wasserplaneten
        public float duelSpeed = 46; // Tempo (m/s)
        public float duelBeat = 2.1f; // Zeit je Schlagwechsel (s)
        public float iceDragonSize = 1.04f;
        public float drakeEffects = 1; // Menge der Drachen-Effekte
        public float cloudSize = 1; // Größe der bunten Wolken

        // Wasserplanet
        public float swimSpeed = 3.2f; // Schwimmtempo ohne Federn (m/s)
        public float seaLight = .62f; // Helligkeit unter Wasser
        public float seaFog = .9f; // Trübung
        public float boatSpeed = 8.5f; // Tempo mit drehenden Federn (m/s)
        public float boatSprint = 1.5f; // mit Sprint
        public float boatAccel = 4.5f; // Gas (m/s²)
        public float boatDrag = 1.7f; // Ausgleiten ohne Gas (m/s²)
        public float boatRudder = 1.15f; // Ruder (1/s)
        public float boatGrip = 1.9f; // je kleiner, desto weiter treibt sie in Kurven
        public float boatCamera = 1.6f; // Kamera folgt dem Bug
        public float springSpin = 9; // Umdrehungen der Federn (1/s)
        public float reefSee = 46; // Sichtweite von Korallen und Tieren (m)
        public float reefGlow = 1; // Leuchten
        public float fishSize = 1;
        public float eelShock = 4; // Schaden eines Aals
        public float pufferReach = 22; // Kugelfisch öffnet das Maul (m)
        public float pufferRounds = 3; // so viele verschlucken die Figur
        public float gulpIn = 2.4f; // Sog und Kamerafahrt bis in den Schlund (s)
        public float gulpOut = 1.6f; // Fahrt durch den Schlund bis ins nächste Becken (s)

        // Piratenschiff und UFO
        public float shipSpeed = 42; // Sterne ziehen vorbei (m/s)
        public float shipLight = .3f; // Helligkeit an Deck
        public float shipFog = .12f;
        public float nebulaGlow = 1; // Farbnebel der Galaxis
        public float dazeTime = 9; // Benommenheit (s)
        public float koalaCount = 6;
        public float koalaHits = 3; // Treffer, bis einer über Bord geht
        public float koalaSize = 1;
        public float koalaPace = 2.4f; // Tempo (m/s)
        public float koalaRest = 1.6f; // Pause zwischen zwei Hieben (s)
        public float koalaDamage = 7;
        public float koalaPush = 7; // Rückstoß je Faustschlag (m/s)
        public float koalaSnowPush = 1.35f; // Schneeball im Vergleich dazu
        public float captainSize = 1;
        public float captainPause = 3.2f; // Zeit je Schuss (s)
        public float captainBall = 9; // Tempo der Kugel auf die Figur (m/s)
        public float captainDamage = 8;
        public float gorillaPause = 2.2f; // Zeit je Harpune (s)
        public float fireGrace = 14; // so lange verletzt der Brand nicht (s)
        public float fireDamage = 3; // danach je Treffer
        public float warpTime = 6; // Flug zum Gorillaplaneten (s)
        public float warpSpeed = 900; // Höchsttempo (m/s)

        // Gorillaplanet, siehe Story/Fernlicht.ApePlanet.cs
        public float apeLight = 1; // Helligkeit
        public float apeFog = .18f;
        public float apeJungle = 1; // Dichte von Farn, Gras und Blüten
        public float apeBeasts = 6; // grüne Affen und Echsen
        public float apeParrots = 7; // grüne Papageien
        public float apeGold = .45f; // warmes Licht
        public float poleSpin = .55f; // Drehung des X-Pfahls (rad/s)
        public float sacrificeTime = 9.5f; // bis der König eingreift (s)
        public float apeKingSize = 1.25f;
        public float apeWalk = 2.7f; // Tempo der Gorillas (m/s)
        public float ufoRide = 4.5f; // Flug mit dem UFO bis zum Lichtblitz (s)
        public float portraitLight = 1; // Helligkeit des Gemäldes
        public float portraitBrush = 2; // Pinselstärke der Figur darauf (Bildpunkte)

        // Eiszelle des Inuit in der Holzburg, siehe Story/Fernlicht.InuitCell.cs
        public float cellSize = 1; // Größe der Zelle
        public float cellHeight = 1.5f; // so hoch schwebt sie über dem Boden (m)
        public float cellSway = .09f; // Auf und Ab (m)
        public float cellSpin = .16f; // Drehung (rad/s)
        public float cellGlow = .32f; // Deckkraft des Hologramms
        public float cellFrost = 1; // Eiskristalle und Kältenebel
        public float cellAgony = 1; // wie sehr sich der Inuit windet
        public float torchFlame = 1; // Stärke des Feuerstrahls
        public float torchTree = 1; // Größe des Feuerbaums
        public float torchPause = 3; // Pause, bis der König wieder auf die Zelle zeigt (s)
        public float torchTime = 5; // so lange feuert der Büffel danach (s)
        public float bannerSize = 1; // Banner über dem Thron der Königin
        public float bannerSway = 1;

        // Elfen im Winterbiom
        public float elves = 1; // Begleitung an (1) oder aus (0)
        public float elfSize = .4f; // Größe der Elfen, .4 = klein wie Feen, 1.25 = wie früher
        public float elfHearth = .8f; // Größe der Kamine
        public float elfDistance = 1.7f; // seitlicher Abstand der Kamine zur Figur (m)
        public float elfBehind = 1.5f; // so weit fliegen sie hinter ihr (m)
        public float elfHeight = .95f; // Flughöhe der Elfen über dem Boden (m)
        public float elfSpeed = 7; // Tempo beim Aufholen (m/s)
        public float elfSway = .1f; // Auf und Ab beim Schweben (m)
        public float elfWingBeat = 7; // Flügelschläge je Sekunde
        public float elfWingSize = 1; // Größe der Feenflügel
        public float elfDust = 1; // Feenstaub hinter ihnen, 0 = keiner
        public float elfClimate = 0.18f; // Klimaschaden je Sekunde, solange die Elfen wärmen (wie Dschungel)
        public float elfHeal = 0; // Heilung durch die Wärme je Sekunde, 0 = keine
        public float elfVolume = 1;
        public float inventorSize = 1.12f; // Erfinder-Affe: Größe
        public float realmLight = 1; // Ritteruniversum: Helligkeit, dort ist immer Tag
        public float apeSlamRadius = 5; // Sprung auf ein Tier: so weit reicht der Flächenschaden (m)
        public float apeSlamPower = 2; // Flächenschaden für alle Tiere darin
        public float yetiEveryMin = 25; // Jeti: kürzeste Zeit zwischen zwei Erscheinungen (s)
        public float yetiEveryMax = 80; // längste Zeit
        public float emberTrunk = 2.2f; // Feuerelefanten: Länge der Rüssel
        public float emberJet = 1; // Stärke des Feuer- und Wärmestrahls auf die Figur
        public float emberReach = .62f; // so weit reicht der Strahl zur Figur (Anteil)
        public float apeRest = 0.9f; // Begleiter: Pause zwischen zwei Hieben (s)
        public float apeWade = -1.45f; // Begleiter: so tief watet er höchstens (Höhe, Wasser liegt bei -1)
    }

    readonly Tuning cfg = new Tuning(); // aktuelle Einstellwerte, im Debug-Menü änderbar

    /// <summary>Lädt alle Einstellwerte. Temporäre Änderungen aus dem Debug-Menü bleiben dabei erhalten.</summary>
    void LoadTuning()
    {
        AdoptOldVolume("master", ref master);
        AdoptOldVolume("music", ref music);
        AdoptOldVolume("nature", ref nature);
        AdoptOldVolume("bodySounds", ref bodySounds);
        AdoptOldVolume("effects", ref effects);
        if (PlayerPrefs.GetInt("fernlicht.particleDensity2Applied", 0) == 0)
        {
            PlayerPrefs.SetFloat("solstice.cfg.weather", 2f);
            PlayerPrefs.SetFloat("aurora.cfg.weather", 2f);
            PlayerPrefs.SetInt("fernlicht.particleDensity2Applied", 1);
            PlayerPrefs.Save();
        }
        AdoptLampRange();
        AdoptCanisterRate();
        // Frühere Vorgaben wurden mitgespeichert und gelten nicht als eigene Einstellung
        // Früher war die HP-Kugel immer gelb. Der gespeicherte Wert würde die neuen Farben überdecken
        if (PlayerPrefs.GetInt("fernlicht.orbYellowReset", 0) == 0)
        {
            foreach (string space in new[] { "solstice.cfg.", "aurora.cfg." })
                PlayerPrefs.DeleteKey(space + "orbYellow");
            PlayerPrefs.SetInt("fernlicht.orbYellowReset", 1);
        }
        ReplaceOldDefault("hpSkillBaseSeconds", 20f, 50f);
        ReplaceOldDefault("sprintSkillSpeedMultiplier", 1.15f, 1.1f);

        foreach (Tool tool in Tools())
        {
            if (tool.live && tool.touched)
                continue;
            float value = ReadTool(tool);
            bool keep = tool.loaded && tool.Changed;
            tool.saved = value;
            tool.loaded = true;
            if (!keep)
                tool.set(value);
        }
        hpSkillLevel = Mathf.Min(hpSkillLevel, hpSkillMaxLevel);
        sprintSkillLevel = Mathf.Min(sprintSkillLevel, sprintSkillMaxLevel);
        boostSkillLevel = Mathf.Min(boostSkillLevel, boostSkillMaxLevel);
        maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
        LoadInterface();
        if (beePresent)
            beeHealth =
                animalTunings[0].hp
                * Mathf.Lerp(1f, animalTunings[0].nightHp, Sat((.52f - daylight) / .32f));
        ApplyMix();
    }

    static void ReplaceOldDefault(string id, float old, float now)
    {
        string key = "fernlicht." + id;
        if (Mathf.Abs(PlayerPrefs.GetFloat(key, now) - old) < .0001f)
            PlayerPrefs.SetFloat(key, now);
    }

    /// <summary>
    /// Früher speicherte das Debug-Menü Lautstärken unter eigenen Schlüsseln, die das Optionsmenü überstimmten.
    /// Ein solcher Wert wird einmalig übernommen und danach gelöscht.
    /// </summary>
    static void AdoptOldVolume(string id, ref float value)
    {
        if (!PlayerPrefs.HasKey("solstice." + id))
            return;
        value = Mathf.Clamp01(PlayerPrefs.GetFloat("solstice." + id, value));
        PlayerPrefs.DeleteKey("solstice." + id);
        PlayerPrefs.SetFloat("fernlicht." + id, value);
    }
}
