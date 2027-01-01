using System.Collections.Generic;

// Regler der Etappe Car Planet: neues Motorrad, Wäsche, Schranke, Polizei, neue Orte und Aufzug.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        // 01 Motorrad
        public float eyeRed = .66f;
        public float eyeGreen = .28f;
        public float eyeBlue = .95f;
        public float eyeGlow = .45f;
        public float eyeBlink = 4f; // s
        public float washColour=.5f;
        public float prestigeStep=.20f;
        public float ringStrength = 1f;
        public float dirtStrength = 1f;

        // 02 Schieben
        public float pushPull = 3.5f; // Anschub (m/s²)
        public float pushDelay = .25f; // s
        public float pushLock = 30f; // Grad
        public float pushStride = .7f; // m

        // 03 Sitzen und Lenken
        public float rideBarAngle = 26f;
        public float rideTurn = 1f;
        public float rideLag = 9f;
        public float rideSeatUp = .075f;
        public float friendSeatUp = .155f;
        public float rideHipUp = .1f; // Gesäß über dem Sitzpunkt (m)

        // 06 Motorklang
        public float humBase = .75f;
        public float humSpan = .9f;
        public float humIn = .15f; // s
        public float humOut = .35f;

        // 07 Wäsche und Sprung
        public float washTime = 3.5f;
        public float mirrorTime = 4f;
        public float mirrorView = 4.5f; // Abstand der Kamera
        public float joyHigh = .45f; // Aufsprung beim Streicheln, Regler auf der Seite "Rich Girl"
        public float joyHops = 2;
        public float joyVolume = .7f;
        public float bikeJumpPad = 0; // Controllertaste: 0 = A, 1 = RB
        public float bikeJumpHigh = 1.8f; // m
        public float jumpReach = 1f; // Faktor auf das Tempo in der Luft
        public float jumpGravity = 1f; // Faktor auf die Schwerkraft im Sprung
        public float jumpGrace = .15f; // später Absprung (s)
        public float jumpNose = 45f; // Bug hebt beim Absprung (°/s)
        public float jumpStance = .14f; // Figur steht im Sprung auf (m)
        public float jumpVolume = .35f;
        public float jumpLandVolume = 1f;
        public float hurdleHigh = .9f; // m
        public float hurdleRecoil = .55f; // Anteil des Tempos, der zurückwirft
        public float jumpWait = .5f;
        public float jumpSteer = 70f; // Grad/s

        // 08 und 14 Schranke
        public float gateSpeed = 14f; // m/s
        public float shardFly = 1f;
        public float alarmTime = 8f;
        public float alarmVolume = .6f;
        public float gateRecoil = 4f;
        public float gateWobble = .9f;
        public float gateThud = .8f;

        // 09 Polizei
        public float policeArrive = 2.5f;
        public float policeCount = 6;
        public float sirenVolume = .4f;
        public float sirenTime = 12f;
        public float blueLight = .8f;
        public float policeTalk = 7f; // s zwischen den Ratlos-Sätzen

        // 10 Schilder
        public float signCount = 8;
        public float signSize = 1f;
        public float signGlow = .25f;

        // 04 Flugverkehr
        public float airDensity = 1f;
        public float airBeat = 24f; // s je Start und Landung
        public float airVolume = .35f;

        // 05 Attraktionen
        public float cafeOn = 1f;
        public float cafeSpeed = 1f;
        public float cafeVolume = .25f;
        public float salonOn = 1f;
        public float salonSpeed = 1f;
        public float salonVolume = .25f;
        public float cinemaOn = 1f;
        public float cinemaSpeed = 1f;
        public float cinemaVolume = .25f;

        // 12 Aufsteigen
        public float mountTime = .65f;
        public float mountArc = .9f;
        public float mountFriendSide = .6f;

        // 13 Highway-Sicht
        public float highwayBack = 220f;

        // 15 Kamera
        public float bikeLookSpeed = 1f;
        public float bikeLookYaw = 150f;
        public float bikeLookUp = 35f;
        public float bikeLookWait = 1.2f;
        public float bikeLookReturn = 3f;

        // 16 Aufzug und Türsteher
        public float bouncerTime = 4f;
        public float bouncerSlide = 1.6f; // s: Räder quer drehen und zur Seite rollen
        public float bouncerAside = 4.4f; // so weit rollt er (Stadtmaß)
        public float liftTime = 6f;
        public float liftMusic = .35f;
    }

    IEnumerable<Tool> PlanetTools()
    {
        const string Bikes = "Yard Bike",
            Road = "Highway";
        Tool T(string page, string field, string label, string unit, float low, float high, bool whole = false) =>
            Cfg(page, field, label, unit, low, high, whole: whole);

        yield return T(Bikes, nameof(Tuning.eyeRed), "Bike eye: red", "", 0, 1);
        yield return T(Bikes, nameof(Tuning.eyeGreen), "Bike eye: green", "", 0, 1);
        yield return T(Bikes, nameof(Tuning.eyeBlue), "Bike eye: blue", "", 0, 1);
        yield return T(Bikes, nameof(Tuning.eyeGlow), "Bike eye: glow", "x", 0, 1.5f);
        yield return T(Bikes, nameof(Tuning.eyeBlink), "Bike eye blinks every", "s", 1, 15);
        yield return T(Bikes, nameof(Tuning.washColour), "Bike colour after wash", "", 0, 1);
        yield return T(Bikes, nameof(Tuning.prestigeStep), "Extra colour per story milestone", "", 0, .5f);
        yield return T(Bikes, nameof(Tuning.ringStrength), "White ring scratch", "x", 0, 1);
        yield return T(Bikes, nameof(Tuning.dirtStrength), "Dirt on the bike", "x", 0, 1);
        yield return T(Bikes, nameof(Tuning.pushPull), "Push: getting going", "m/s²", .5f, 12);
        yield return T(Bikes, nameof(Tuning.pushDelay), "Push: starts after standing", "s", 0, 2);
        yield return T(Bikes, nameof(Tuning.pushLock), "Push: steering angle", "°", 5, 45);
        yield return T(Bikes, nameof(Tuning.pushStride), "Push: step length", "m", .3f, 1.6f);
        yield return T(Bikes, nameof(Tuning.rideBarAngle), "Handlebar turns", "°", 0, 45);
        yield return T(Bikes, nameof(Tuning.rideTurn), "Riders steer along", "x", 0, 2);
        yield return T(Bikes, nameof(Tuning.rideLag), "Riders follow the lean", "1/s", 2, 30);
        yield return T(Bikes, nameof(Tuning.rideHipUp), "Rider hip above the seat", "m", -.2f, .35f);
        yield return T(Bikes, nameof(Tuning.rideSeatUp), "Rider seat offset", "m", -.2f, .3f);
        yield return T(Bikes, nameof(Tuning.friendSeatUp), "Passenger seat offset", "m", -.2f, .3f);
        yield return T(Bikes, nameof(Tuning.humBase), "Engine: base pitch", "x", .3f, 1.5f);
        yield return T(Bikes, nameof(Tuning.humSpan), "Engine: pitch range", "x", 0, 2);
        yield return T(Bikes, nameof(Tuning.humIn), "Engine: fade in", "s", .02f, 2);
        yield return T(Bikes, nameof(Tuning.humOut), "Engine: fade out", "s", .02f, 2);
        yield return T(Bikes, nameof(Tuning.mountTime), "Jumping on takes", "s", .2f, 2);
        yield return T(Bikes, nameof(Tuning.mountArc), "Jumping on: arc height", "m", 0, 2);
        yield return T(Bikes, nameof(Tuning.mountFriendSide), "Jumping on: passenger sideways", "m", -1.5f, 1.5f);
        yield return T("Bike Camera", nameof(Tuning.bikeLookSpeed), "Look around: speed", "x", 0, 3);
        yield return T("Bike Camera", nameof(Tuning.bikeLookYaw), "Look around: sideways limit", "°", 0, 180);
        yield return T("Bike Camera", nameof(Tuning.bikeLookUp), "Look around: up and down limit", "°", 0, 60);
        yield return T("Bike Camera", nameof(Tuning.bikeLookWait), "Look around: returns after", "s", 0, 6);
        yield return T("Bike Camera", nameof(Tuning.bikeLookReturn), "Look around: return speed", "1/s", .5f, 12);

        yield return T(Road, nameof(Tuning.washTime), "Washing takes", "s", .5f, 12);
        yield return T(Road, nameof(Tuning.mirrorTime), "Delay before cheering", "s", 1, 12);
        yield return T(Road, nameof(Tuning.mirrorView), "Comparison camera distance from bike", "m", 2, 10);
        yield return T(Road, nameof(Tuning.joyHigh), "Joy hop height", "m", 0, 1.5f);
        yield return T(Road, nameof(Tuning.joyHops), "Joy hops", "", 0, 10, true);
        yield return T(Road, nameof(Tuning.joyVolume), "Cheer volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.bikeJumpHigh), "Bike jump height", "m", .5f, 5);
        yield return T(Road, nameof(Tuning.jumpReach), "Bike jump length", "x", .5f, 2);
        yield return T(Road, nameof(Tuning.jumpGravity), "Jump gravity", "x", .3f, 2.5f);
        yield return T(Road, nameof(Tuning.jumpGrace), "Late jump window", "s", 0, .6f);
        yield return T(Road, nameof(Tuning.jumpNose), "Nose lift at take-off", "°/s", 0, 150);
        yield return T(Road, nameof(Tuning.jumpStance), "Rider stands up in the air", "m", 0, .3f);
        yield return T(Road, nameof(Tuning.jumpVolume), "Take-off volume", "x", 0, 1);
        yield return T(Road, nameof(Tuning.jumpLandVolume), "Landing volume", "x", 0, 2);
        yield return T(Road, nameof(Tuning.hurdleHigh), "Arena barrier height", "m", .3f, 1.6f);
        yield return T(Road, nameof(Tuning.hurdleRecoil), "Barrier recoil", "x", 0, 1.2f);
        yield return T(Road, nameof(Tuning.jumpWait), "Jump cooldown", "s", 0, 3);
        yield return T(Road, nameof(Tuning.bikeJumpPad), "Jump button: 0 = A, 1 = RB", "", 0, 1, true);
        yield return T(Road, nameof(Tuning.jumpSteer), "Steering in the air", "°/s", 0, 180);
        yield return T(Road, nameof(Tuning.gateSpeed), "Barrier breaks from", "m/s", 3, 25);
        yield return T(Road, nameof(Tuning.shardFly), "Barrier debris flies", "x", 0, 3);
        yield return T(Road, nameof(Tuning.alarmTime), "Alarm lasts", "s", 0, 30);
        yield return T(Road, nameof(Tuning.alarmVolume), "Alarm volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.gateRecoil), "Too slow: bounce back", "m/s", 0, 10);
        yield return T(Road, nameof(Tuning.gateWobble), "Too slow: barrier wobbles", "s", 0, 3);
        yield return T(Road, nameof(Tuning.gateThud), "Too slow: thud volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.policeArrive), "Police arrive after", "s", 0, 15);
        yield return T(Road, nameof(Tuning.policeCount), "Police vehicles", "", 2, 6, true);
        yield return T(Road, nameof(Tuning.sirenVolume), "Siren volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.sirenTime), "Siren lasts", "s", 0, 60);
        yield return T(Road, nameof(Tuning.blueLight), "Police blue light", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.policeTalk), "Police give orders every", "s", 2, 30);
        yield return T(Road, nameof(Tuning.signCount), "Prohibition signs", "", 0, 8, true);
        yield return T(Road, nameof(Tuning.signSize), "Sign size", "x", .5f, 2);
        yield return T(Road, nameof(Tuning.signGlow), "Sign glow", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.airDensity), "Aircraft and garages", "x", 0, 1);
        yield return T(Road, nameof(Tuning.airBeat), "Take off and landing every", "s", 8, 90);
        yield return T(Road, nameof(Tuning.airVolume), "Flight noise volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.cafeOn), "Charging café", "", 0, 1, true);
        yield return T(Road, nameof(Tuning.cafeSpeed), "Charging café speed", "x", 0, 3);
        yield return T(Road, nameof(Tuning.cafeVolume), "Charging café volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.salonOn), "Tyre hairdresser", "", 0, 1, true);
        yield return T(Road, nameof(Tuning.salonSpeed), "Tyre hairdresser speed", "x", 0, 3);
        yield return T(Road, nameof(Tuning.salonVolume), "Tyre hairdresser volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.cinemaOn), "Drive-in cinema", "", 0, 1, true);
        yield return T(Road, nameof(Tuning.cinemaSpeed), "Drive-in cinema speed", "x", 0, 3);
        yield return T(Road, nameof(Tuning.cinemaVolume), "Drive-in cinema volume", "x", 0, 1.5f);
        yield return T(Road, nameof(Tuning.highwayBack), "Highway drawn behind", "m", 20, 500);
        yield return T(Road, nameof(Tuning.bouncerTime), "Bouncer inspects for", "s", 1, 15);
        yield return T(Road, nameof(Tuning.bouncerSlide), "Bouncer moves aside in", "s", .3f, 6);
        yield return T(Road, nameof(Tuning.bouncerAside), "Bouncer moves aside by", "m", 3.5f, 6);
        yield return T(Road, nameof(Tuning.liftTime), "Elevator ride takes", "s", 1, 20);
        yield return T(Road, nameof(Tuning.liftMusic), "Elevator music volume", "x", 0, 1.5f);
    }
}
