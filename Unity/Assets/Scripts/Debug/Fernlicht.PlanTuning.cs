using System.Collections.Generic;

// Regler zu KI-PLAN.md. Jede Zeile ist ein Feld in Tuning und ein Eintrag im Debug-Menü.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float wreckSoundGain = .55f;
        public float wreckSoundRange = 30f;
        public float wreckGap = .35f;
        public float quakePower = .42f;
        public float quakeTime = 2.6f;
        public float quakeFly = 0f;
        public float flightStable = 1f;
        public float flightSight = 300f;
        public float flightDetail = 320f; // aus der Luft volle Detailstufe bis hier, ab der Sichtweite gibt es kein Umschalten mehr
        public float flightGrass = 95f;
        public float flightDecor = 170f;
        public float flightAnimals = 130f;
        public float flightSeam = .22f;
        public float flyCamFree = 1f;
        public float flyCamClear = 1.1f;
        public float flyCamBlend = .8f;
        public float flyAccel = 5f;
        public float flyNose = 13f;
        public float flyFlare = 12f;
        public float flyBank = 24f;
        public float flyTurn = 2.4f;
        public float flySettle = 2.2f;
        public float flySway = 3f;
        public float realmFists = 1f;
        public float reactorSkill = 1f;
        public float sprayCool = 14f;
        public float blockVolume = 1f;
        public float blockSparks = 16f;
        public float blockPush = .35f;
        public float blockBee = 100f;
        public float blockFox = 100f;
        public float blockSquirrel = 100f;
        public float blockBeetle = 100f;
        public float blockWolf = 95f;
        public float blockCrab = 100f;
        public float blockFish = 100f;
        public float blockGorilla = 75f;
        public float blockLizard = 95f;
        public float blockMonkey = 100f;
        public float blockKangaroo = 100f;
        public float blockHusky = 95f;
        public float blockRescueDog = 95f;
        public float blockBear = 80f;
        public float blockShark = 70f;
        public float blockScorpion = 95f;
        public float blockSnake = 100f;
        public float blockFireDino = 85f;
        public float blockWasp = 80f;
        public float blockRubberOwl = 95f;
        public float blockTireSnail = 95f;
        public float blockYeti = 70f;
        public float blockKingSquid = 85f;
        public float blockBrownBear = 80f;
        public float blockEel = 60f;
        public float blockKoala = 90f;
        public float blockCaptain = 75f;
        public float blockTroll = 100f;
        public float blockKnightLizard = 85f;
        public float blockKnightBuffalo = 70f;
        public float blockKnightFox = 95f;
        public float spaceHitGain = .9f;
        public float hyperGain = .6f;
        public float scrapMotorGain = .5f;
        public float scrapMotorRange = 45f;
        public float carHornGain = .4f;
        public float carHornPause = 5f;
        public float apeMurmurGain = .5f;
        public float flutterGain = .35f;
        public float cageTime = 6.5f;
        public float reloadTime = 2.6f;
        public float warMusic = 1.35f;
        public float warMusicFade = .15f;
        public float trumpetMusic = 1.45f;
        public float trumpetMusicFade = .2f;
        public float cellBoomGain = 1f;
        public float cellFireGain = 1.1f;
        public float cellFireFade = .5f;
        public float seatHip = .87f;
        public float seatFront = .14f;
        public float seatLean = -.05f;
        public float seatSway = 4f;
        public float netAhead = .38f;
        public float netTurtle = .76f;
        public float netRoll = 84f;
        public float netPivot = .44f;
        public float netSize = 1.08f;
        public float netShift = .63f;
        public float poleView = -9f;
        public float poleSide = 1.9f;
        public float guardFront = 4.6f;
        public float guardLane = 1.9f;
        public float kingHurry = 2.4f;
        public float keyReach = 2.2f;
        public float seatSize = .92f;
        public float seatApart = .86f;
        public float seatTilt = 7f;
        public float seatAboard = 0f;
        public float hurlTilt = 14f;
        public float fallSpin = 8f;
        public float fallGravity = 1f;
        public float fallGrip = .55f;
        public float fallTumble = 31f;
        public float crashWobble = 9f;
        public float flyCount = 6f;
        public float flySize = 1f;
        public float flyBeat = 7f;
        public float flyPulse = .4f;
        public float flyGlow = 1f;
        public float bugMark = 1f;
        public float bugSwap = 1.8f;
        public float bugSwapNear = 9f;
        public float airBob = .05f;
        public float airDrop = 3.2f;
        public float gemSize = .34f;
        public float gemHigh = 0f;
        public float gemBob = .04f;
        public float gemTurn = 95f;
        public float gemShine = 1f;
        public float gemSparkle = .8f;
        public float hitCount = 11f;
        public float hitWidth = 15f;
        public float obstacleSize = 1f;
        public float flightLong = 1500f;
        public float flightRush = 1.9f;
        public float spinStart = 1f;
        public float spinGrow = 1.25f;
        public float spinMax = 1300f;
        public float hyperPart = .72f;
        public float fireTrail = 1f;
        public float hitSparks = 26f;
        public float zoomRate = .42f;
        public float zoomNear = 1.85f;
        public float zoomFar = 15f;
        public float zoomBank = 11f;
        public float riderTumble = 46f;
        public float mouthRest = .5f;
        public float mouthScream = 1.15f;
        public float craterSize = 1.75f;
        public float craterSmoke = 1f;
        public float heapCount = 6f;
        public float heapSize = 1f;
        public float diggerPace = 1f;
        public float cranePace = .7f;
        public float carEyes = 1.15f;
        public float carBreath = .7f;
        public float beggarCount = 6f;
        public float begHop = 1f;
        public float cupSize = 1.7f;
        public float hornEvery = 6f;
        public float borderAt = 14f;
        public float borderTry = 13f;
        public float glassTowers = 8f;
        public float richCount = 7f;
        public float richPace = 13f;
        public float finalTour = 32f;
        public float botView = 9.2f;
        public float botFocus = 1.66f;
        public float portraitDash = 1.6f; // Tempo der Fahrt zur Nahaufnahme im Figureneditor
        public float craneMood = -1f; // Stimmung des Kranautos: -1 müde und traurig, 1 stolz
        public float botPaintTime = 1.4f; // Dauer der Farbdose nach einer Farbwahl (s)
        public float botRunPace = 13f; // Schrittrhythmus des Roboters beim Laufen zur Nahaufnahme (rad/s)
        public float botRunLeg = 30f; // Beinschwung beim Laufen (Grad)
        public float botRunLift = .14f; // so hoch hebt sich das vorschwingende Bein (m)
        public float botRunArm = .45f; // Armschwung beim Laufen (m)
        public float botRunHead = .13f; // Kopfnicken und -drehen beim Laufen (rad)
        public float botRunSway = 3f; // Wiegen des Rumpfs beim Laufen (Grad)
        public float botRunStraighten = 6f; // so schnell richtet er sich beim Loslaufen gerade
        public float botRunBob = .05f; // Auf und Ab des Rumpfs beim Laufen (m)
        public float botSprayWiggle = .3f; // Handgelenk beim Sprühen (rad)
        public float botSprayAngle = 22f; // die Dose steht so weit links vor dem Ziel (Grad)
        public float botSprayNear = .16f; // Abstand der Düse zum Ziel (m)
        public float botSprayTurn = 9f; // Tempo der Plattform beim Zudrehen zur Dose
        public float sprayWaySide = 1.25f; // Umweg des Arms vor der Hülle: zur Seite (m)
        public float sprayWayFront = 2f; // Umweg des Arms vor der Hülle: nach vorne (m)
        public float sprayElbowOut = .55f; // Ellbogen beim Greifen nach außen
        public float sprayLook = .25f; // Kopf schaut beim Sprühen hin (rad)
        public float sprayLiftHair = .9f; // Zielpunkt auf dem Haar, höher oder tiefer
        public float sprayLiftSkin = -.2f;
        public float sprayLiftPack = .1f;
        public float sprayMist = 22f; // Farbtropfen im Strahl
        public float sprayMistWide = .1f; // Streuung am Ziel (m)
        public float sprayMistSize = .07f;
        public float sprayFingerLift = 6f; // Zeigefinger hebt sich ohne Druck (Grad)
        public float barberTime = 1.2f; // Dauer der Friseurbewegung (s)
        public float barberSwap = .5f; // Anteil, nach dem die neue Frisur erscheint
        public float barberSnip = 6f; // Schnitte je Sekunde
        public float barberScissorOpen = 20f; // Öffnung der Schere (Grad)
        public float barberStroke = .07f; // Weg von Kamm und Klinge (m)
        public float barberWide = .2f; // Abstand des Kamms zur Kopfmitte (m)
        public float barberChinDrop = .1f; // Rasur: Werkzeuge tiefer als das Kinn (m)
        public float barberTopLift = 2f; // Arbeitshöhe am Kopf
        public float barberFoamGap = .16f; // Abstand des Schaumspenders zum Kinn (m)
        public float barberFoamCount = 14f;
        public float barberFoamSize = .8f;
        public float barberGain = .8f;
        public float spraySound = .8f; // Klänge der Werkzeuge im Figureneditor
        public float snipSound = .8f;
        public float combSound = .6f;
        public float trimmerSound = .7f;
        public float razorSound = .8f;
        public float sprayLiftShoes = .5f;
        public float pictureTurn = -24; // Drehung der Abbilder auf den Knöpfen (Grad)
        public float pictureLight = 1.1f;
        public float pictureBack = .6f; // Helligkeit hinter den Abbildern
        public float editorMusic = 1f; // Lautstärke der Actionmusik im Figureneditor
        public float randomBeard = 50f; // Zufallsknopf: Bart mit dieser Wahrscheinlichkeit (%)
        public float cancelConfirm = 3f; // Sekunden für den zweiten Druck auf Cancel, 0 = sofort
        public float cancelRed = 1f; // Helligkeit der roten Taste im Abbruchknopf
        public float cancelTilt = 14f; // so weit ist der Knopf nach hinten gekippt, damit man seine Tiefe sieht (Grad)
        public float cancelTravel = .06f; // Hub beim Drücken (Modellmaß)
        public float cancelText = 15f; // Schriftgröße auf der Taste
        public float botArmClear = 1f; // Arme weichen dem Rumpf aus
        public float botArmGap = 0f; // zusätzlicher Abstand zur Hülle (m)
        public float botArmStretch = 2f; // so weit dürfen die Armteile dafür ausfahren
        public float botGrip = .75f; // Griff um die Farbdose: 0 offen, 1 Faust
        public float botBelly = 2.21f;
        public float botHover = .035f;
        public float botGape = 42f;
        public float botLight = 1.1f;
        public float botGlow = 1f;
        public float botPace = 1f;
        public float botScreen = 1f;
        public float botVolume = .8f;
        public float botScrapThrow = 1f;
        public float botScrapTime = 1.7f;
        public float botArmTime = 1.25f;
        public float botArmHigh = 3.6f;
        public float botHeadTime = 1.6f;
        public float botHeadHigh = 4.2f;
        public float freshOutfit = 1f;
        public float packHigh = -.01f;
        public float packHighSnow = -.05f;
        public float hoodHigh = 0f;
        public float shoulderMan = .292f;
        public float shoulderWoman = .262f;
        public float botGazeOn = 1f;
        public float botGazeSide = 38f;
        public float botGazeUp = 20f;
        public float botGazeGain = 1f;
        public float botGazeSpeed = 7f;
        public float botGazeEyes = .09f;
        public float botTextOn = 1f;
        public float botTextX = 0f;
        public float botTextY = -.5f;
        public float botTextSize = 1f;
        public float botTextWide = 1.72f;
        public float botTextRed = .43f;
        public float botTextGreen = 1f;
        public float botTextBlue = .5f;
        public float botTextLight = 1.1f;
        public float botTextPace = 2.2f;
        public float botDialRatio = 1f;
        public float botDialReach = .34f;
        public float botDialHold = .45f;
        public float botDialShake = .012f;
        public float botDialLift = .25f;
        public float botCreakGain = .8f;
        public float botCreakEvery = 12.86f; // 360 Grad auf 28 Zähne
        public float botCreakGap = .04f;
        public float botMorphGain = .45f;
        public float botPunchTime = .5f;
        public float botPunchHit = .04f;
        public float botPunchStay = .1f;
        public float botPunchSwing = 1f;
        public float botPunchPress = 1f;
        public float botPunchGain = 1f;
        public float botPunchFront = 1f;
        public float botStaticTime = .4f;
        public float botStaticRate = 24f;
        public float boostSpinSteady = 1f;
        public float parkGap = .4f;
        public float carDetail = 20f;
        public float rescueWait = 1.4f;
        public float craneReach = 2.8f;
        public float craneLift = 1.9f;
        public float craneCarry = 2.6f;
        public float craneHigh = 4.6f;
        public float cellFlip = 2.6f;
        public float flipTip = 45f;
        public float cellTip = 1.1f;
        public float rescueX = -9.6f;
        public float rescueZ = -.8f;
        public float craneX = -6.2f;
        public float craneZ = 7.6f;
        public float rescueZoom = 1f;
        public float craneGain = .8f;
        public float towFar = 7f;
        public float hookAim = 1.7f;
        public float hookFly = .36f;
        public float doorPull = .95f;
        public float doorFly = .75f;
        public float towRecoil = .35f;
        public float hookGain = 1f;
        public float ripGain = 1f;
        public float fallGap = .65f;
        public float fallPush = 2f;
        public float headStand = 1.9f;
        public float headWobble = 11f;
        public float toppleTime = .75f;
        public float lieHigh = .3f;
        public float legKick = 1f;
        public float rescueFear = .3f;
        public float dizzyStars = 1f;
        public float landingHold = 1.2f;
        public float bonkGain = 1f;
        public float stepLift = .1f;
        public float stepLiftLow = .12f;
        public float stepPush = .58f;
        public float stepPushLow = .3f;
        public float stepTouchLow = .05f;
        public float stepEarly = .68f;
        public float stepRoll = 1f;
        public float botJolt = 5f;
        public float botJoltPush = .11f;
        public float botJoltRate = 3.1f;
        public float botJoltTime = .42f;
        public float botSaluteTime = 1.75f;
        public float botSaluteGain = .9f;
        public float botLieHigh = 0f;
        public float botLieFront = 0f;
        public float botLieTilt = 0f;
        public float botLieHead = 48f;
        public float botLieThrust = 1f;
        public float botFlips = 1f;
        public float botFlipTime = 1.25f;
        public float botFlipHigh = 2.2f;
        public float botFlipTuck = 1f;
    }

    /// <summary>Anteil des Schadens in Prozent, den der Schild je Tierart abfängt.</summary>
    float BlockShare(string kind) => kind switch
    {
        "bee" => cfg.blockBee,
        "fox" => cfg.blockFox,
        "squirrel" => cfg.blockSquirrel,
        "beetle" => cfg.blockBeetle,
        "wolf" => cfg.blockWolf,
        "crab" => cfg.blockCrab,
        "fish" => cfg.blockFish,
        "gorilla" => cfg.blockGorilla,
        "lizard" => cfg.blockLizard,
        "monkey" => cfg.blockMonkey,
        "kangaroo" => cfg.blockKangaroo,
        "husky" => cfg.blockHusky,
        "rescueDog" => cfg.blockRescueDog,
        "bear" => cfg.blockBear,
        "shark" => cfg.blockShark,
        "scorpion" => cfg.blockScorpion,
        "snake" => cfg.blockSnake,
        "fireDino" => cfg.blockFireDino,
        "wasp" => cfg.blockWasp,
        "rubberOwl" => cfg.blockRubberOwl,
        "tireSnail" => cfg.blockTireSnail,
        "yeti" => cfg.blockYeti,
        "kingSquid" => cfg.blockKingSquid,
        "brownBear" => cfg.blockBrownBear,
        "eel" => cfg.blockEel,
        "koala" => cfg.blockKoala,
        "captain" => cfg.blockCaptain,
        "troll" => cfg.blockTroll,
        "knightLizard" => cfg.blockKnightLizard,
        "knightBuffalo" => cfg.blockKnightBuffalo,
        "knightFox" => cfg.blockKnightFox,
        _ => 0
    };

    IEnumerable<Tool> PlanTools()
    {
        yield return Cfg("Wreck and Flight", nameof(Tuning.wreckSoundGain), "Fire sound at the wreck", "x", 0f, 2f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.wreckSoundRange), "Fire heard up to", "m", 5f, 80f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.wreckGap), "Animals keep clear of the wreck by", "m", -1f, 3f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.quakePower), "Quake when the dragon appears", "x", 0f, 1f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.quakeTime), "Quake fades after", "s", .1f, 6f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.quakeFly), "Quake for the robot dragonfly too", "", 0f, 1f, whole: true);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightStable), "Stable view from the air", "", 0f, 1f, whole: true);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightSight), "Plants and rocks seen from the air", "m", 80f, 440f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightDetail), "Full detail seen from the air", "m", 70f, 440f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightGrass), "Grass seen from the air", "m", 0f, 200f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightDecor), "Small scenery seen from the air", "m", 40f, 300f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightAnimals), "Animals seen from the air", "m", 40f, 250f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flightSeam), "Soft edge of the view", "x", .02f, .6f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyCamFree), "Camera ignores trees and walls in flight", "", 0f, 1f, whole: true);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyCamClear), "Camera above the ground in flight", "m", .3f, 5f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyCamBlend), "Camera blend after the flight", "s", .05f, 3f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyAccel), "Dragonfly acceleration", "m/s²", 1f, 20f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyNose), "Dragonfly nose down at full speed", "°", 0f, 40f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyFlare), "Dragonfly nose moves with acceleration", "°", 0f, 40f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyBank), "Dragonfly bank in turns", "°", 0f, 50f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flyTurn), "Dragonfly turning", "x", .5f, 8f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flySettle), "Dragonfly tilt speed", "x", .5f, 8f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.flySway), "Dragonfly sway while hovering", "°", 0f, 10f);
        yield return Cfg("Wreck and Flight", nameof(Tuning.realmFists), "Fists on arrival in the knight universe", "", 0f, 1f, whole: true);
        yield return Cfg("Wreck and Flight", nameof(Tuning.reactorSkill), "Castle canister grants level points", "", 0f, 1f, whole: true);
        yield return Cfg("Turtle Spray", nameof(Tuning.sprayCool), "Heat falls under the water", "1/s", 0f, 60f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockVolume), "Block sound", "x", 0f, 2f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockSparks), "Sparks on a block", "", 0f, 60f, whole: true);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockPush), "Pushback left after a block", "x", 0f, 1f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockBee), "Blocked: bee", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockFox), "Blocked: fox", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockSquirrel), "Blocked: squirrel", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockBeetle), "Blocked: beetle", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockWolf), "Blocked: wolf", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockCrab), "Blocked: crab", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockFish), "Blocked: fish", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockGorilla), "Blocked: gorilla", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockLizard), "Blocked: lizard", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockMonkey), "Blocked: monkey", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKangaroo), "Blocked: kangaroo kick", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockHusky), "Blocked: husky", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockRescueDog), "Blocked: rescue dog", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockBear), "Blocked: polar bear", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockShark), "Blocked: shark", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockScorpion), "Blocked: scorpion", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockSnake), "Blocked: snake", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockFireDino), "Blocked: fire dino", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockWasp), "Blocked: wasp rocket", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockRubberOwl), "Blocked: rubber owl", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockTireSnail), "Blocked: tire snail", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockYeti), "Blocked: yeti", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKingSquid), "Blocked: king squid", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockBrownBear), "Blocked: brown bear", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockEel), "Blocked: eel", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKoala), "Blocked: koala pirate", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockCaptain), "Blocked: koala captain cannon", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockTroll), "Blocked: troll", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKnightLizard), "Blocked: lizard knight", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKnightBuffalo), "Blocked: buffalo knight", "%", 0f, 100f);
        yield return Cfg("Turtle Shield", nameof(Tuning.blockKnightFox), "Blocked: fox noble", "%", 0f, 100f);
        yield return Cfg("Cell Tumble", nameof(Tuning.spaceHitGain), "Impact sound in space", "x", 0f, 2f);
        yield return Cfg("Cell Tumble", nameof(Tuning.hyperGain), "Hypersonic roar", "x", 0f, 2f);
        yield return Cfg("Scrapyard", nameof(Tuning.scrapMotorGain), "Engine sound", "x", 0f, 2f);
        yield return Cfg("Scrapyard", nameof(Tuning.scrapMotorRange), "Engines heard up to", "m", 5f, 120f);
        yield return Cfg("Living Cars", nameof(Tuning.carHornGain), "Horn sound", "x", 0f, 2f);
        yield return Cfg("Living Cars", nameof(Tuning.carHornPause), "Pause between horns", "s", .5f, 30f);
        yield return Cfg("Net and Cross", nameof(Tuning.apeMurmurGain), "Murmur of the gorillas", "x", 0f, 2f);
        yield return Cfg("Workshop Air", nameof(Tuning.flutterGain), "Firefly wings: volume", "x", 0f, 2f);
        yield return Cfg("Net and Cross", nameof(Tuning.cageTime), "Time in the net before the temple", "s", 1.5f, 15f);
        yield return Cfg("Net and Cross", nameof(Tuning.reloadTime), "Harpoon reload", "s", .6f, 6f);
        yield return Cfg("Net and Cross", nameof(Tuning.netRoll), "Embryo pose lies on its side", "°", -120f, 120f);
        yield return Cfg("Net and Cross", nameof(Tuning.netPivot), "Embryo pose height", "m", 0f, 1.5f);
        yield return Cfg("Net and Cross", nameof(Tuning.netSize), "Net size", "x", .5f, 2.5f);
        yield return Cfg("Net and Cross", nameof(Tuning.netShift), "Net around the lying body: sideways", "m", -1.5f, 1.5f);
        yield return Cfg("Net and Cross", nameof(Tuning.netTurtle), "Turtle shield height in the net", "m", 0f, 1.5f);
        yield return Cfg("Net and Cross", nameof(Tuning.netAhead), "Net around the lying body: forward", "m", -1f, 1f);
        yield return Cfg("Net and Cross", nameof(Tuning.poleView), "Camera turned from the temple gate", "°", -60f, 60f);
        yield return Cfg("Net and Cross", nameof(Tuning.poleSide), "Camera beside the cross", "m", -5f, 5f);
        yield return Cfg("Net and Cross", nameof(Tuning.guardFront), "Guards in front of the gate", "m", 2f, 9f);
        yield return Cfg("Net and Cross", nameof(Tuning.guardLane), "Gap for the king", "m", 1f, 4f);
        yield return Cfg("Net and Cross", nameof(Tuning.kingHurry), "King hurries through the gate", "x", 1f, 4f);
        yield return Cfg("Royal Portrait", nameof(Tuning.keyReach), "Take the UFO key within", "m", .6f, 5f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatSize), "Hanging pilot seat", "x", .3f, 1.4f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatApart), "Seat halves move apart", "m", 0f, 2f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatTilt), "Seat halves tilt", "°", -90f, 90f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatAboard), "Seat gap while riding", "x", 0f, 1f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatHip), "Rider hangs below the roof", "x", .5f, 1.4f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatFront), "Rider sits further forward", "m", -.4f, .4f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatLean), "Rider leans forward", "rad", -.4f, .6f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.seatSway), "Seat swings in flight", "°", 0f, 15f);
        yield return Cfg("Cell Sound", nameof(Tuning.warMusic), "War music during the king's spell", "x", 0f, 3f);
        yield return Cfg("Cell Sound", nameof(Tuning.warMusicFade), "War music fades in within", "s", .05f, 3f);
        yield return Cfg("Cell Sound", nameof(Tuning.trumpetMusic), "Trumpets in space", "x", 0f, 3f);
        yield return Cfg("Cell Sound", nameof(Tuning.trumpetMusicFade), "Trumpets fade in within", "s", .05f, 3f);
        yield return Cfg("Cell Sound", nameof(Tuning.cellBoomGain), "Explosion on every impact", "x", 0f, 2f);
        yield return Cfg("Cell Sound", nameof(Tuning.cellFireGain), "Burning cell", "x", 0f, 2f);
        yield return Cfg("Cell Sound", nameof(Tuning.cellFireFade), "Burning fades within", "s", .05f, 3f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.hurlTilt), "UFO sways in the king's magic", "°", 0f, 45f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.fallSpin), "UFO spin", "rad/s", 0f, 20f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.fallGravity), "Gravity along the crash path", "x", 0f, 3f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.fallGrip), "Spin left after the first bounce", "x", 0f, 1f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.fallTumble), "Tumble after the first bounce", "°", 0f, 60f);
        yield return Cfg("UFO and Igloo", nameof(Tuning.crashWobble), "Wobble inside the igloo", "°", 0f, 30f);
        yield return Cfg("Workshop Air", nameof(Tuning.flyCount), "Fireflies carrying the terminal", "", 2f, 12f, whole: true);
        yield return Cfg("Workshop Air", nameof(Tuning.flySize), "Firefly size", "x", .3f, 2.5f);
        yield return Cfg("Workshop Air", nameof(Tuning.flyBeat), "Wing beat", "Hz", 1f, 16f);
        yield return Cfg("Workshop Air", nameof(Tuning.flyPulse), "Lantern pulses", "Hz", 0f, 3f);
        yield return Cfg("Workshop Air", nameof(Tuning.flyGlow), "Lantern glow", "x", 0f, 3f);
        yield return Cfg("Workshop Air", nameof(Tuning.bugMark), "Red and green fireflies: size", "x", .3f, 2.5f);
        yield return Cfg("Workshop Air", nameof(Tuning.bugSwap), "Red and green change places in", "s", .2f, 6f);
        yield return Cfg("Workshop Air", nameof(Tuning.bugSwapNear), "Change places when you are within", "m", 2f, 60f);
        yield return Cfg("Workshop Air", nameof(Tuning.airBob), "Terminal bobbing", "m", 0f, .3f);
        yield return Cfg("Workshop Air", nameof(Tuning.airDrop), "Terminal arrives from above", "m", 0f, 8f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemSize), "Diamond above the backpack", "x", 0f, 1.2f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemHigh), "Diamond height", "m", -0.4f, 1f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemBob), "Bobbing", "m", 0f, .3f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemTurn), "Rotation", "°/s", -360f, 360f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemShine), "Shine", "x", 0f, 3f);
        yield return Cfg("Jewel on Pack", nameof(Tuning.gemSparkle), "Flashes", "/s", 0f, 4f);
        yield return Cfg("Cell Tumble", nameof(Tuning.hitCount), "Collisions in space", "", 1f, 24f, whole: true);
        yield return Cfg("Cell Tumble", nameof(Tuning.hitWidth), "Sideways throw", "m", 2f, 40f);
        yield return Cfg("Cell Tumble", nameof(Tuning.obstacleSize), "Obstacle size", "x", .3f, 3f);
        yield return Cfg("Cell Tumble", nameof(Tuning.flightLong), "Flight distance", "m", 300f, 4000f);
        yield return Cfg("Cell Tumble", nameof(Tuning.flightRush), "Acceleration", "x", 1f, 4f);
        yield return Cfg("Cell Tumble", nameof(Tuning.spinStart), "First spin", "x", 0f, 4f);
        yield return Cfg("Cell Tumble", nameof(Tuning.spinGrow), "Spin gain per hit", "x", 1f, 2f);
        yield return Cfg("Cell Tumble", nameof(Tuning.spinMax), "Fastest spin", "°/s", 0f, 2400f);
        yield return Cfg("Cell Tumble", nameof(Tuning.hyperPart), "Hypersonic from", "part", .3f, 1f);
        yield return Cfg("Cell Tumble", nameof(Tuning.fireTrail), "Fire trail", "x", 0f, 3f);
        yield return Cfg("Cell Tumble", nameof(Tuning.hitSparks), "Sparks per hit", "", 0f, 80f, whole: true);
        yield return Cfg("Cell Tumble", nameof(Tuning.zoomRate), "Camera zoom", "/s", 0f, 1.5f);
        yield return Cfg("Cell Tumble", nameof(Tuning.zoomNear), "Near distance", "x", 1.2f, 5f);
        yield return Cfg("Cell Tumble", nameof(Tuning.zoomFar), "Far distance", "m", 5f, 40f);
        yield return Cfg("Cell Tumble", nameof(Tuning.zoomBank), "Camera roll", "°", 0f, 40f);
        yield return Cfg("Panic Faces", nameof(Tuning.riderTumble), "Riders tumble", "°", 0f, 180f);
        yield return Cfg("Panic Faces", nameof(Tuning.mouthRest), "Mouth between cries", "x", .1f, 2f);
        yield return Cfg("Panic Faces", nameof(Tuning.mouthScream), "Mouth while crying", "x", .2f, 2.5f);
        yield return Cfg("Scrapyard", nameof(Tuning.craterSize), "Crater", "x", .5f, 4f);
        yield return Cfg("Scrapyard", nameof(Tuning.craterSmoke), "Crater smoke", "x", 0f, 3f);
        yield return Cfg("Scrapyard", nameof(Tuning.heapCount), "Scrap heaps", "", 0f, 10f, whole: true);
        yield return Cfg("Scrapyard", nameof(Tuning.heapSize), "Heap size", "x", .4f, 2f);
        yield return Cfg("Scrapyard", nameof(Tuning.diggerPace), "Excavator pace", "x", 0f, 4f);
        yield return Cfg("Scrapyard", nameof(Tuning.cranePace), "Crane pace", "x", 0f, 4f);
        yield return Cfg("Living Cars", nameof(Tuning.carEyes), "Eye size", "x", .4f, 2.5f);
        yield return Cfg("Living Cars", nameof(Tuning.carBreath), "Engine trembling", "x", 0f, 3f);
        yield return Cfg("Living Cars", nameof(Tuning.beggarCount), "Begging vehicles", "", 0f, 8f, whole: true);
        yield return Cfg("Living Cars", nameof(Tuning.begHop), "Pleading hops", "x", 0f, 3f);
        yield return Cfg("Living Cars", nameof(Tuning.cupSize), "Coin cup", "x", .5f, 4f);
        yield return Cfg("Living Cars", nameof(Tuning.hornEvery), "Horns every", "s", 1f, 30f);
        yield return Cfg("Rich and Poor", nameof(Tuning.borderAt), "Border position", "m", 10f, 30f);
        yield return Cfg("Rich and Poor", nameof(Tuning.borderTry), "Junker tries the border every", "s", 4f, 40f);
        yield return Cfg("Rich and Poor", nameof(Tuning.glassTowers), "Rich towers", "", 0f, 16f, whole: true);
        yield return Cfg("Rich and Poor", nameof(Tuning.richCount), "Sports cars on the road", "", 0f, 14f, whole: true);
        yield return Cfg("Rich and Poor", nameof(Tuning.richPace), "Sports car pace", "m/s", 0f, 40f);
        yield return Cfg("Rich and Poor", nameof(Tuning.finalTour), "Camera tour", "s", 0f, 90f);
        yield return Cfg("Traveler Outfit", nameof(Tuning.freshOutfit), "Brand-new outfit on the character screen", "", 0f, 1f, whole: true);
        yield return Cfg("Traveler Outfit", nameof(Tuning.packHigh), "Backpack height", "m", -.2f, .2f);
        yield return Cfg("Traveler Outfit", nameof(Tuning.packHighSnow), "Backpack height in the snow suit", "m", -.2f, .2f);
        yield return Cfg("Traveler Outfit", nameof(Tuning.hoodHigh), "Hood height", "m", -.1f, .1f);
        yield return Cfg("Traveler Outfit", nameof(Tuning.shoulderMan), "Shoulder width: male", "m", .24f, .34f);
        yield return Cfg("Traveler Outfit", nameof(Tuning.shoulderWoman), "Shoulder width: female", "m", .22f, .32f);
        yield return Cfg("Robot Stage", nameof(Tuning.botView), "Character screen: camera distance", "m", 4f, 12f);
        yield return Cfg("Robot Stage", nameof(Tuning.botFocus), "Character screen: camera height", "m", 0f, 2.5f);
        yield return Cfg("Robot Stage", nameof(Tuning.portraitDash), "Character screen: portrait dash speed", "x", .5f, 20f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneMood), "Crane mood (-1 tired and sad, 1 proud)", "", -1f, 1f);
        yield return Cfg("Robot Stage", nameof(Tuning.botPaintTime), "Paint can after a colour change", "s", .6f, 3f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunPace), "Run pace to the portrait", "rad/s", 4f, 25f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunLeg), "Run leg swing", "deg", 0f, 60f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunLift), "Run leg lift", "m", 0f, .4f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunArm), "Run arm swing", "m", 0f, 1f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunHead), "Run head swing", "rad", 0f, .5f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunSway), "Run body sway", "deg", 0f, 12f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunStraighten), "Straightens up when it runs", "x", .5f, 30f);
        yield return Cfg("Robot Spray", nameof(Tuning.botSprayAngle), "Can stands to the left by", "deg", 0f, 70f);
        yield return Cfg("Robot Spray", nameof(Tuning.botSprayNear), "Nozzle distance to the target", "m", .03f, .8f);
        yield return Cfg("Robot Spray", nameof(Tuning.botSprayTurn), "Platform turns to the can", "x", 1f, 30f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayWaySide), "Arm path: sideways", "m", 0f, 2.5f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayWayFront), "Arm path: to the front", "m", 0f, 3f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayElbowOut), "Elbow points out", "", 0f, 3f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayLook), "Head looks at the spot", "rad", 0f, .8f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayLiftHair), "Aim on hair: higher", "", -1f, 2f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayLiftSkin), "Aim on skin: higher", "", -1f, 2f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayLiftPack), "Aim on backpack: higher", "", -1f, 2f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayLiftShoes), "Aim on shoes: higher", "", -1f, 2f);
        yield return Cfg("Robot Spray", nameof(Tuning.spraySound), "Spray can sound", "x", 0f, 2f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayMist), "Paint drops", "", 0f, 60f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayMistWide), "Paint cone at the target", "m", 0f, .4f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayMistSize), "Paint drop size", "m", .01f, .2f);
        yield return Cfg("Robot Spray", nameof(Tuning.sprayFingerLift), "Trigger finger lifts", "deg", 0f, 45f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberTime), "Barber: duration", "s", .4f, 4f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberSwap), "Barber: new style appears at", "x", 0f, 1f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberSnip), "Barber: snips per second", "1/s", 1f, 15f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberScissorOpen), "Scissors open", "deg", 0f, 24f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberStroke), "Comb and blade stroke", "m", 0f, .25f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberWide), "Comb beside the head", "m", 0f, .6f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberTopLift), "Tools work higher on the head", "", 0f, 4f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberChinDrop), "Blade below the chin", "m", -.1f, .3f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberFoamGap), "Foam dispenser to chin", "m", .05f, .6f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberFoamCount), "Foam blobs", "", 0f, 40f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberFoamSize), "Foam blob size", "x", .2f, 3f);
        yield return Cfg("Robot Barber", nameof(Tuning.barberGain), "Barber sounds", "x", 0f, 2f);
        yield return Cfg("Robot Barber", nameof(Tuning.snipSound), "Scissors sound", "x", 0f, 2f);
        yield return Cfg("Robot Barber", nameof(Tuning.combSound), "Comb sound", "x", 0f, 2f);
        yield return Cfg("Robot Barber", nameof(Tuning.trimmerSound), "Trimmer sound", "x", 0f, 2f);
        yield return Cfg("Robot Barber", nameof(Tuning.razorSound), "Razor sound", "x", 0f, 2f);
        yield return Cfg("Robot Barber", nameof(Tuning.randomBeard), "Random look: beard chance", "%", 0f, 100f);
        yield return Cfg("Robot Stage", nameof(Tuning.editorMusic), "Character screen: action music", "x", 0f, 2f);
        yield return Cfg("Robot Stage", nameof(Tuning.pictureTurn), "Button pictures: turn", "°", -90f, 90f);
        yield return Cfg("Robot Stage", nameof(Tuning.pictureLight), "Button pictures: brightness", "x", .3f, 2f);
        yield return Cfg("Robot Stage", nameof(Tuning.pictureBack), "Button pictures: background brightness", "", 0f, 1f);
        yield return Cfg("Robot Stage", nameof(Tuning.cancelConfirm), "Cancel expedition: confirm within", "s", 0f, 10f);
        yield return Cfg("Robot Stage", nameof(Tuning.cancelRed), "Cancel button brightness", "", .3f, 1.8f);
        yield return Cfg("Robot Stage", nameof(Tuning.cancelTilt), "Cancel button tilt", "°", 0f, 35f);
        yield return Cfg("Robot Stage", nameof(Tuning.cancelTravel), "Cancel button travel", "", 0f, .25f);
        yield return Cfg("Robot Stage", nameof(Tuning.cancelText), "Cancel button text size", "", 9f, 22f);
        yield return Cfg("Robot Stage", nameof(Tuning.botArmClear), "Arms stay out of the body", "", 0f, 1f, whole: true);
        yield return Cfg("Robot Stage", nameof(Tuning.botArmGap), "Arm clearance to the body", "m", 0f, .2f);
        yield return Cfg("Robot Stage", nameof(Tuning.botArmStretch), "Arms may extend up to", "x", 1f, 2.2f);
        yield return Cfg("Robot Stage", nameof(Tuning.botRunBob), "Run bob", "m", 0f, .2f);
        yield return Cfg("Robot Stage", nameof(Tuning.botSprayWiggle), "Spray wrist swing", "rad", 0f, 1f);
        yield return Cfg("Robot Stage", nameof(Tuning.botGrip), "Grip around the paint can", "", 0f, 1f);
        yield return Cfg("Robot Stage", nameof(Tuning.botBelly), "Belly height", "m", 1.97f, 2.5f);
        yield return Cfg("Robot Stage", nameof(Tuning.botHover), "Hovers up and down by", "m", 0f, .2f);
        yield return Cfg("Robot Stage", nameof(Tuning.botGape), "Open belly doors slide by", "°", 20f, 60f);
        yield return Cfg("Robot Stage", nameof(Tuning.botLight), "Light in the belly", "x", 0f, 3f);
        yield return Cfg("Robot Stage", nameof(Tuning.botGlow), "Eye glow", "x", 0f, 3f);
        yield return Cfg("Robot Stage", nameof(Tuning.botVolume), "Volume", "x", 0f, 2f);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeOn), "Head follows the mouse", "", 0f, 1f, whole: true);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeSide), "Turns sideways up to", "°", 0f, 70f);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeUp), "Nods up to", "°", 0f, 40f);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeGain), "Reaction to the distance", "x", .1f, 3f);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeSpeed), "Follow speed", "1/s", .5f, 30f);
        yield return Cfg("Robot Gaze", nameof(Tuning.botGazeEyes), "Eyes wander by", "m", 0f, .25f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextOn), "Show the text", "", 0f, 1f, whole: true);
        yield return Cfg("Robot Text", nameof(Tuning.botTextX), "Position: sideways", "m", -.8f, .8f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextY), "Position: height", "m", -.58f, .5f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextSize), "Size", "x", .2f, 3f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextWide), "Widest line", "m", .4f, 2f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextRed), "Color: red", "", 0f, 1f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextGreen), "Color: green", "", 0f, 1f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextBlue), "Color: blue", "", 0f, 1f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextLight), "Brightness", "x", 0f, 3f);
        yield return Cfg("Robot Text", nameof(Tuning.botTextPace), "Dots run with", "1/s", 0f, 10f);
        yield return Cfg("Robot Dial", nameof(Tuning.botDialRatio), "Gear turns per turn of the figure", "x", .1f, 4f);
        yield return Cfg("Robot Dial", nameof(Tuning.botDialReach), "Hand becomes a tool within", "s", .05f, 1.5f);
        yield return Cfg("Robot Dial", nameof(Tuning.botDialHold), "Tool stays after turning", "s", 0f, 3f);
        yield return Cfg("Robot Dial", nameof(Tuning.botDialShake), "Hand trembles under load", "m", 0f, .06f);
        yield return Cfg("Robot Dial", nameof(Tuning.botDialLift), "Hand lifts over the gear by", "m", .1f, .4f);
        yield return Cfg("Robot Dial", nameof(Tuning.botCreakGain), "Gear clicks", "x", 0f, 2f);
        yield return Cfg("Robot Dial", nameof(Tuning.botCreakEvery), "Gear clicks every", "°", 4f, 90f);
        yield return Cfg("Robot Dial", nameof(Tuning.botCreakGap), "Shortest pause between clicks", "s", 0f, .5f);
        yield return Cfg("Robot Dial", nameof(Tuning.botMorphGain), "Tool sound", "x", 0f, 2f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchTime), "Punch lasts", "s", .2f, 2f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchHit), "Hits the button after", "s", 0f, .5f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchStay), "Hand stays on the button", "s", 0f, 1f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchSwing), "Arm swings outward by", "x", 0f, 1.6f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchPress), "Button depth", "x", 0f, 1.4f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchGain), "Impact sound", "x", 0f, 2f);
        yield return Cfg("Robot Punch", nameof(Tuning.botPunchFront), "Elbow swings forward by", "x", 0f, 1f);
        yield return Cfg("Robot Punch", nameof(Tuning.botStaticTime), "Screen static lasts, 0 = off", "s", 0f, 2f);
        yield return Cfg("Robot Punch", nameof(Tuning.botStaticRate), "Static changes", "Hz", 1f, 60f);
        yield return Cfg("Footwork", nameof(Tuning.stepLift), "Walking: foot lifts by", "m", .02f, .25f);
        yield return Cfg("Footwork", nameof(Tuning.stepLiftLow), "Crouching: foot lifts by", "m", .02f, .25f);
        yield return Cfg("Footwork", nameof(Tuning.stepEarly), "Walking: foot leaves the ground, small = early", "x", .4f, 1.2f);
        yield return Cfg("Footwork", nameof(Tuning.stepPush), "Walking: heel rises at push-off", "rad", 0f, 1.2f);
        yield return Cfg("Footwork", nameof(Tuning.stepPushLow), "Crouching: heel rises at push-off", "rad", 0f, 1.2f);
        yield return Cfg("Footwork", nameof(Tuning.stepTouchLow), "Crouching: toes down when landing", "rad", -.3f, .4f);
        yield return Cfg("Footwork", nameof(Tuning.stepRoll), "Shoe rolls over its tip, 0 = over the ball", "x", 0f, 1f);
        yield return Cfg("Footwork", nameof(Tuning.boostSpinSteady), "Jump Boost: spin ignores steering", "on", 0f, 1f);
        yield return Cfg("Living Cars", nameof(Tuning.parkGap), "Space between vehicles", "m", 0f, 3f);
        yield return Cfg("Living Cars", nameof(Tuning.carDetail), "Detailed cars up to", "m", 5f, 80f);
        yield return Cfg("Crane Rescue", nameof(Tuning.rescueWait), "Crane starts after the crash landing", "s", .2f, 10f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneReach), "Boom swings over the crater for", "s", .5f, 10f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneLift), "Lifts the cell out within", "s", .4f, 10f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneCarry), "Swings the cell aside within", "s", .5f, 10f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneHigh), "Cell hangs at height", "m", 3.2f, 8f);
        yield return Cfg("Crane Rescue", nameof(Tuning.cellFlip), "Turns the cell upside down within", "s", .4f, 10f);
        yield return Cfg("Crane Rescue", nameof(Tuning.flipTip), "Tips further until the door points down", "°", 25f, 80f);
        yield return Cfg("Crane Rescue", nameof(Tuning.cellTip), "Tipping further takes", "s", .2f, 5f);
        yield return Cfg("Crane Rescue", nameof(Tuning.rescueX), "Cell hangs sideways at", "m", -20f, -8.5f);
        yield return Cfg("Crane Rescue", nameof(Tuning.rescueZ), "Cell hangs in depth at", "m", -6f, 3f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneX), "Crane sideways", "m", -14f, 2f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneZ), "Crane in depth", "m", 6.5f, 16f);
        yield return Cfg("Crane Rescue", nameof(Tuning.rescueZoom), "Rescue camera zoom", "x", .5f, 2f);
        yield return Cfg("Crane Rescue", nameof(Tuning.craneGain), "Crane sound", "x", 0f, 2f);
        yield return Cfg("Tow Hook", nameof(Tuning.towFar), "Tow car stops this far from the cell", "m", 5.5f, 14f);
        yield return Cfg("Tow Hook", nameof(Tuning.hookAim), "Drives up and aims for", "s", .3f, 6f);
        yield return Cfg("Tow Hook", nameof(Tuning.hookFly), "Hook flies for", "s", .1f, 2f);
        yield return Cfg("Tow Hook", nameof(Tuning.doorPull), "Pulls at the door for", "s", .2f, 4f);
        yield return Cfg("Tow Hook", nameof(Tuning.doorFly), "Torn door flies for", "s", .2f, 3f);
        yield return Cfg("Tow Hook", nameof(Tuning.towRecoil), "Recoil of the shot", "m", 0f, 1.5f);
        yield return Cfg("Tow Hook", nameof(Tuning.hookGain), "Hook shot sound", "x", 0f, 2f);
        yield return Cfg("Tow Hook", nameof(Tuning.ripGain), "Tearing door sound", "x", 0f, 2f);
        yield return Cfg("Head Landing", nameof(Tuning.fallGap), "Inuit falls after the player by", "s", .2f, 3f);
        yield return Cfg("Head Landing", nameof(Tuning.fallPush), "Slides out at", "m/s", .5f, 5f);
        yield return Cfg("Head Landing", nameof(Tuning.headStand), "Stands on the head for", "s", 0f, 8f);
        yield return Cfg("Head Landing", nameof(Tuning.headWobble), "Headstand wobbles by", "°", 0f, 30f);
        yield return Cfg("Head Landing", nameof(Tuning.toppleTime), "Falls onto the back within", "s", .2f, 3f);
        yield return Cfg("Head Landing", nameof(Tuning.lieHigh), "Lies above the ground by", "m", 0f, .8f);
        yield return Cfg("Head Landing", nameof(Tuning.legKick), "Kicking legs", "x", 0f, 1.5f);
        yield return Cfg("Head Landing", nameof(Tuning.rescueFear), "Panic inside the hanging cell", "x", 0f, 1f);
        yield return Cfg("Head Landing", nameof(Tuning.dizzyStars), "Dizzy stars, 0 = off", "x", 0f, 3f);
        yield return Cfg("Head Landing", nameof(Tuning.landingHold), "Pause before the camera tour", "s", 0f, 10f);
        yield return Cfg("Head Landing", nameof(Tuning.bonkGain), "Head landing sound", "x", 0f, 2f);
        yield return Cfg("Robot Punch", nameof(Tuning.botJolt), "Robot and figure tilt", "°", 0f, 15f);
        yield return Cfg("Robot Punch", nameof(Tuning.botJoltPush), "Robot and figure slide", "m", 0f, .4f);
        yield return Cfg("Robot Punch", nameof(Tuning.botJoltRate), "Wobble rate", "Hz", .5f, 10f);
        yield return Cfg("Robot Punch", nameof(Tuning.botJoltTime), "Wobble fades within", "s", .05f, 2f);
        yield return Cfg("Robot Launch", nameof(Tuning.botPace), "Launch: speed", "x", .4f, 3f);
        yield return Cfg("Robot Launch", nameof(Tuning.botScreen), "Launch: forearm screen", "x", .4f, 2f);
        yield return Cfg("Robot Launch", nameof(Tuning.botSaluteTime), "Salute lasts, 0 skips it", "s", 0f, 4f);
        yield return Cfg("Robot Launch", nameof(Tuning.botSaluteGain), "Salute sound", "x", 0f, 2f);
        yield return Cfg("Robot Launch", nameof(Tuning.botLieHigh), "Lies above the roof", "m", -1f, 1.5f);
        yield return Cfg("Robot Launch", nameof(Tuning.botLieFront), "Lies further forward", "m", -3f, 3f);
        yield return Cfg("Robot Launch", nameof(Tuning.botLieTilt), "Raises the chest", "°", -20f, 40f);
        yield return Cfg("Robot Launch", nameof(Tuning.botLieHead), "Raises the head", "°", 0f, 80f);
        yield return Cfg("Robot Launch", nameof(Tuning.botLieThrust), "Robot thrusters", "x", 0f, 3f);
        yield return Cfg("Robot Launch", nameof(Tuning.botFlips), "Backflips, 0 = plain jump", "", 0f, 3f);
        yield return Cfg("Robot Launch", nameof(Tuning.botFlipTime), "Backflip lasts", "s", .8f, 2f);
        yield return Cfg("Robot Launch", nameof(Tuning.botFlipHigh), "Backflip height", "m", 0f, 4f);
        yield return Cfg("Robot Launch", nameof(Tuning.botFlipTuck), "Backflip tuck", "x", 0f, 1f);
        yield return Cfg("Robot Crash", nameof(Tuning.botScrapThrow), "Crash: parts fly", "x", 0f, 2.5f);
        yield return Cfg("Robot Crash", nameof(Tuning.botScrapTime), "Crash: parts burn up after", "s", .3f, 2.3f);
        yield return Cfg("Robot Crash", nameof(Tuning.botArmTime), "Crash: arm lands after", "s", .4f, 2.1f);
        yield return Cfg("Robot Crash", nameof(Tuning.botArmHigh), "Crash: arm flies up", "m", 0f, 9f);
        yield return Cfg("Robot Crash", nameof(Tuning.botHeadTime), "Crash: head becomes terminal after", "s", .4f, 2.1f);
        yield return Cfg("Robot Crash", nameof(Tuning.botHeadHigh), "Crash: head flies up", "m", 0f, 9f);
    }
}
