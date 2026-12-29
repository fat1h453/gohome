using System.Collections.Generic;

// Regler zum KI-Plan mit Schrottplatz, Metallschild, Wolfsbelagerung, Schießstand und Autoaugen.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        // Daumen hoch nach dem Speichern
        public float thumbAngle = 2; // Winkel zur Hand, um 0 steht er senkrecht über der Faust (Grad)
        public float thumbLong = 1.25f; // Größe des gestreckten Daumens
        public float thumbPopDelay = .25f; // Pause der geschlossenen Faust, bevor der Daumen hochgeht (s)
        public float thumbPopTime = .3f; // so lange braucht er nach oben (s)
        public float thumbBounce = 14; // Nachfedern (Grad)
        public float thumbFace = 1; // Faust dreht sich zum Betrachter, 0 = nicht
        public float thumbFill = .5f; // Eigenlicht der Hand, hoch = flacher

        // Wölfe greifen den wachen Inuit an
        public float siegeCount = 3; // so viele Wölfe, 0 = aus
        public float siegeRing = 5.2f; // Abstand, in dem sie ihn umkreisen (m)
        public float siegeFrom = 15; // so weit entfernt tauchen sie wieder auf (m)
        public float siegeShots = 8; // so viele Schüsse hält ein Wolf dort aus
        public float siegeBack = 5; // Zeit bis zur Wiederkehr (s)
        public float siegePace = 4.6f; // Lauftempo (m/s)
        public float siegeEvery = 4.5f; // so oft stößt ein Wolf vor (s)
        public float siegeTurn = 4.5f; // kommt die Figur näher, wird sie zur Beute (m)

        // Panzer aus Metall
        public float shieldMetal = .85f; // 0 = matt wie früher
        public float shieldShine = 1.15f;
        public float shieldMetalHue = 110; // Farbton (Grad)
        public float shieldMetalColor = 0; // so stark färbt er das Metall, 0 = Farben des Modells

        // Grüner Blockeffekt
        public float blockHue = 104; // Farbton (Grad)
        public float blockSaturation = .72f;
        public float blockGlow = 1.1f;
        public float blockFade = .5f; // Dauer der Welle (s)
        public float blockSparkSize = 1.4f;

        // Büffel am Schießstand
        public float rangeWalk = 1.7f; // Tempo auf dem Rückweg (m/s)
        public float rangeTurn = 5; // so schnell drehen sie sich zur Scheibe

        // Autoaugen
        public float lidSad = 26; // Lidkante über der Augenmitte (Grad)
        public float lidProud = 14;

        // Schrottplatz: Zaun
        public float yardWide = 61; // vom Zaun links bis zur Grenzmauer (m)
        public float yardFront = 18.5f; // Zaun vorne, Abstand zum Krater (m)
        public float yardBack = 56.5f;
        public float fenceHigh = 1.15f;

        // Schrottplatz: Autoleichen und Schrott
        public float wreckCount = 34;
        public float wreckGapWide = .45f; // Platz zum Durchgehen neben jeder Leiche (m)
        public float scrapPiles = 34;
        public float scrapDrums = 22;
        public float carTowers = 9; // gestapelte Autoleichen
        public float wreckNoses = 8; // Wracks, die mit der Front im Schrott stecken
        public float girderPiles = 12; // Haufen aus Trägern und Rohren
        public float tyreStacks = 10;
        public float steamPipes = 9;

        // Schrottplatz: Dampf
        public float yardSteam = .95f; // Deckkraft, 0 = aus
        public float steamVents = 70; // Stellen, aus denen es dampft
        public float steamHigh = 4.2f;
        public float steamSize = 1.6f;
        public float steamPace = 1.15f; // m/s nach oben
        public float steamWind = 1.4f;
        public float steamFar = 48; // Sichtweite (m)

        // Aufstehen und Kopfreiben
        public float wakeRest = .9f; // so lange liegen beide noch (s)
        public float wakeRise = 2.6f;
        public float wakeRub = 4.6f;
        public float wakeTurn = 40; // Drehung zur Kamera (Grad)
        public float wakeView = 1; // Abstand der Kamera
        public float rubPace = 1.15f; // Kreise je Sekunde
        public float rubCircle = .06f; // Radius (m)
        public float rubX = 0;
        public float rubY = 0;
        public float rubZ = 0;
        public float rubHood = .41f; // Abstand der Hand von der Mitte der Kapuze (m)

        // Freies Spiel auf dem Schrottplatz
        public float yardOpen = 1; // 0 = Schlussbild mit Kamerafahrt wie früher
        public float yardBlend = 1.8f; // Übergang zur Spielkamera (s)
        public float yardNotice = 5; // so lange steht „To be continued“ (s)
        public float yardFog = 0;
        public float yardGold = .3f; // warmes, staubiges Licht
        public float friendFollow = 1;
        public float friendNear = 2.3f; // Abstand des Inuit (m)
        public float friendRun = 7; // Höchsttempo (m/s)
        public float westernMusic = .9f;
        public float westernFade = 2.5f; // Einblenden (s)
    }

    IEnumerable<Tool> YardTools()
    {
        yield return Cfg(PageTerminal, nameof(Tuning.thumbAngle), "Robot arm: thumb angle", "°", -60, 60);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbLong), "Robot arm: raised thumb size", "x", .6f, 2);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbPopDelay), "Robot arm: thumb waits", "s", 0, 2);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbPopTime), "Robot arm: thumb goes up in", "s", .05f, 1.5f);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbBounce), "Robot arm: thumb bounce", "°", 0, 40);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbFace), "Robot arm: fist turns to you", "x", 0, 1);
        yield return Cfg(PageTerminal, nameof(Tuning.thumbFill), "Robot arm: hand self-light", "x", 0, 1.5f);

        yield return Cfg(PageGuard, nameof(Tuning.siegeCount), "Wolves attacking the camp", "", 0, 3, whole: true);
        yield return Cfg(PageGuard, nameof(Tuning.siegeRing), "Wolves circle at", "m", 2, 14);
        yield return Cfg(PageGuard, nameof(Tuning.siegeEvery), "Wolf lunges every", "s", 1.5f, 20);
        yield return Cfg(PageGuard, nameof(Tuning.siegePace), "Wolf speed at the camp", "m/s", 1, 9);
        yield return Cfg(PageGuard, nameof(Tuning.siegeShots), "Shots a wolf survives", "", 1, 30, whole: true);
        yield return Cfg(PageGuard, nameof(Tuning.siegeBack), "Beaten wolves return after", "s", 1, 120);
        yield return Cfg(PageGuard, nameof(Tuning.siegeFrom), "Wolves return at a distance of", "m", 8, 30);
        yield return Cfg(PageGuard, nameof(Tuning.siegeTurn), "Wolves turn on you within", "m", 0, 15);

        yield return Cfg("Turtle Shield", nameof(Tuning.shieldMetal), "Shell metal", "", 0, 1);
        yield return Cfg("Turtle Shield", nameof(Tuning.shieldShine), "Shell shine", "x", .3f, 2.5f);
        yield return Cfg("Turtle Shield", nameof(Tuning.shieldMetalHue), "Shell tint hue", "°", 0, 360);
        yield return Cfg("Turtle Shield", nameof(Tuning.shieldMetalColor), "Shell tint strength", "", 0, 1);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockHue), "Block effect hue", "°", 0, 360);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockSaturation), "Block effect saturation", "", 0, 1);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockGlow), "Block effect brightness", "x", 0, 3);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockFade), "Block effect duration", "s", .1f, 2);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockSparkSize), "Block spark size", "x", .3f, 4);

        yield return Cfg(PageKnights, nameof(Tuning.rangeWalk), "Buffalo walk back to the range", "m/s", .5f, 5);
        yield return Cfg(PageKnights, nameof(Tuning.rangeTurn), "Buffalo turn to the target", "x", 1, 15);

        yield return Cfg("Living Cars", nameof(Tuning.lidSad), "Eyelid opening, sad", "°", -20, 70);
        yield return Cfg("Living Cars", nameof(Tuning.lidProud), "Eyelid opening, proud", "°", -20, 70);

        yield return Cfg("Yard Fence", nameof(Tuning.yardWide), "Width up to the border", "m", 50, 70);
        yield return Cfg("Yard Fence", nameof(Tuning.yardFront), "Front fence distance", "m", 16, 30);
        yield return Cfg("Yard Fence", nameof(Tuning.yardBack), "Rear fence distance", "m", 50, 62);
        yield return Cfg("Yard Fence", nameof(Tuning.fenceHigh), "Fence height", "x", .5f, 2);

        yield return Cfg("Yard Scrap", nameof(Tuning.wreckCount), "Car wrecks", "", 0, 45, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.wreckGapWide), "Path beside each wreck", "m", 0, 2);
        yield return Cfg("Yard Scrap", nameof(Tuning.scrapPiles), "Small scrap piles", "", 0, 50, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.scrapDrums), "Oil drums", "", 0, 40, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.steamPipes), "Steam pipes", "", 0, 25, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.carTowers), "Stacked wrecks", "", 0, 30, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.wreckNoses), "Wrecks nose down", "", 0, 30, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.girderPiles), "Girder piles", "", 0, 30, whole: true);
        yield return Cfg("Yard Scrap", nameof(Tuning.tyreStacks), "Tyre stacks", "", 0, 30, whole: true);

        yield return Cfg("Yard Steam", nameof(Tuning.yardSteam), "Steam density", "", 0, 1);
        yield return Cfg("Yard Steam", nameof(Tuning.steamVents), "Steaming spots", "", 0, 90, whole: true);
        yield return Cfg("Yard Steam", nameof(Tuning.steamHigh), "Steam height", "m", 1, 12);
        yield return Cfg("Yard Steam", nameof(Tuning.steamSize), "Steam cloud size", "x", .3f, 3);
        yield return Cfg("Yard Steam", nameof(Tuning.steamPace), "Steam speed", "m/s", .2f, 5);
        yield return Cfg("Yard Steam", nameof(Tuning.steamWind), "Steam drift", "m", -6, 6);
        yield return Cfg("Yard Steam", nameof(Tuning.steamFar), "Steam visible up to", "m", 10, 90);

        yield return Cfg("Yard Wake", nameof(Tuning.wakeRest), "Lying after the fall", "s", 0, 6);
        yield return Cfg("Yard Wake", nameof(Tuning.wakeRise), "Standing up", "s", .8f, 8);
        yield return Cfg("Yard Wake", nameof(Tuning.wakeRub), "Rubbing the head", "s", 1, 15);
        yield return Cfg("Yard Wake", nameof(Tuning.wakeTurn), "Turn toward the camera", "°", -90, 120);
        yield return Cfg("Yard Wake", nameof(Tuning.wakeView), "Camera distance", "x", .5f, 2);
        yield return Cfg("Yard Wake", nameof(Tuning.rubPace), "Hand circles per second", "", .2f, 4);
        yield return Cfg("Yard Wake", nameof(Tuning.rubCircle), "Hand circle size", "m", 0, .15f);
        yield return Cfg("Yard Wake", nameof(Tuning.rubX), "Hand on head: side", "m", -.2f, .2f);
        yield return Cfg("Yard Wake", nameof(Tuning.rubY), "Hand on head: height", "m", -.2f, .2f);
        yield return Cfg("Yard Wake", nameof(Tuning.rubZ), "Hand on head: front", "m", -.2f, .2f);
        yield return Cfg("Yard Wake", nameof(Tuning.rubHood), "Hand distance on the hood", "m", .2f, .5f);

        yield return Cfg("Yard Play", nameof(Tuning.yardOpen), "Playable after standing up", "", 0, 1, whole: true);
        yield return Cfg("Yard Play", nameof(Tuning.yardBlend), "Blend to the game camera", "s", 0, 6);
        yield return Cfg("Yard Play", nameof(Tuning.yardNotice), "Show \"To be continued\" for", "s", 0, 20);
        yield return Cfg("Yard Play", nameof(Tuning.yardFog), "Fog", "x", 0, 2);
        yield return Cfg("Yard Play", nameof(Tuning.yardGold), "Warm light", "", 0, 1);
        yield return Cfg("Yard Play", nameof(Tuning.friendFollow), "Inuit follows", "", 0, 1, whole: true);
        yield return Cfg("Yard Play", nameof(Tuning.friendNear), "Inuit keeps a distance of", "m", 1, 10);
        yield return Cfg("Yard Play", nameof(Tuning.friendRun), "Inuit top speed", "m/s", 2, 14);
        yield return Cfg("Yard Play", nameof(Tuning.westernMusic), "Western guitar volume", "x", 0, 2);
        yield return Cfg("Yard Play", nameof(Tuning.westernFade), "Western guitar fade in", "s", .1f, 10);
    }
}
