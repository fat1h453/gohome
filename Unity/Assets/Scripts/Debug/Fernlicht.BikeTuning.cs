using System.Collections.Generic;

// Regler zum Motorrad, zur Rampe, zum Highway und zur Stadt, siehe Story/Fernlicht.Motorbike.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float bikeSpotX = 1; // Platz relativ zum Krater (m)
        public float bikeSpotZ = 36;
        public float bikeSpotTurn = 200; // Grad
        public float bikeTry = 3; // Abstand der Startversuche (s)
        public float bikeHits = 6; // so viele Schläge braucht der Motor
        public float bikeFriendAt = 3; // ab diesem Schlag hilft der Inuit
        public float bikeSlapTime=.52f, slapArc=.42f, slapVolume=.7f;
        public float bikeFriendBeat = 1.1f; // Takt seiner Schläge (s)
        public float bikeTeamWindow = 1; // so kurz nach ihm zählt der Schlag der Figur (s)
        public float bikeReach = 2.3f; // Schlagweite (m)
        public float bikeVolume = .8f;
        public float bikeDriftTime = 2; // s
        public float bikeDriftWide = 3; // Bogen des Drifts (m)
        public float bikeSeatReach = 1.8f; // Sprungfenster um den Sitz (m)
        public float bikeSeatHigh = .955f;
        public float bikeSitDrop = .9f; // so tief sitzt die gezeichnete Figur unter dem Sitzpunkt (Hüfte auf dem Sitz, m)
        public float bikeSeatFront = -.14f;
        public float bikeSeatBack = -.94f;
        public float bikeFriendWait = .6f; // bis der Inuit nachspringt (s)
        public float bikeCamera = 7; // Abstand (m)
        public float bikeCameraHigh = 3;
        public float hoodTime = .8f; // je Motorhaube (s)
        public float supportTime = 1.5f; // Stützauto fährt unter die Rampe (s)
        public float rampLong = 9;
        public float rampHigh = 3;
        public float rampGap = 3.5f; // Rampenkante bis Zaun (m)
        public float bikeSpeed = 16; // m/s
        public float bikePull = 9; // Beschleunigung (m/s²)
        public float bikeLaunch = 30; // Abflugwinkel über der Waagerechten an der Rampenkante (Grad)
        public float bikeBrake = 10; // Bremse (m/s²)
        public float bikeRoll = .25f; // Rollwiderstand (m/s²)
        public float bikeReverse = 2.5f; // Höchstes Rückrollen (m/s)
        public float bikeLock = 24; // Lenkeinschlag auf dem Platz (Grad)
        public float bikeSteerRate = 7; // so schnell folgt der Einschlag dem Stick
        public float bikeThrottleRate = 6; // Gasannahme
        public float bikePowerFrom = 12; // ab diesem Tempo begrenzt die Leistung (m/s)
        public float bikeDrag = .003f; // Luftwiderstand je (m/s)²
        public float bikeWheelbase = 1.4f; // Radstand (m)
        public float bikeGrip = .95f; // Haftung in der Kurve (g)
        public float bikeSelfRight = 1; // Aufrichten ohne Lenken
        public float bikeRampAssist = 1f; // Ausrichtung auf die Rampe
        public float bikeLeanMax = 42; // Grad
        public float bikeLeanRate = 7;
        public float bikeSquat = .45f; // Nicken je m/s² (Grad)
        public float bikeWheelie = 9; // Grad
        public float bikeSpring = 90; // Federhärte
        public float bikeDamping = 9;
        public float bikeLandSag = .25f; // Einfedern bei der Landung
        public float bikeLandTime = .6f; // s, so lange beruhigt sich die Federung nach dem Aufsetzen
        public float bikeAirRate = 55; // so schnell folgt der Bug der Flugbahn (Grad/s)
        public float bikeAirControl = 30; // Gas und Bremse in der Luft (Grad/s)
        public float highwayCreep = 3; // Mindesttempo auf dem Highway, damit man die Stadt erreicht (m/s)
        public float bikeJumpFar = 12; // Landung hinter dem Zaun (m)
        public float highwayLong = 260; // m
        public float highwayPace = 28; // m/s
        public float highwayView = 600; // gezeichnete Strecke (m)
        public float citySize = 1;
        public float bikeRunUp = 8; // Anlauf vor der Rampe (m)
        public float bikeHintTime = 7; // Steuerung eingeblendet (s), 0 = aus
        public float bikeGravity = 9.8f; // m/s²
        public float bikeMassHigh = .5f; // Höhe des Schwerpunkts, bestimmt die Gewichtsverlagerung (m)
        public float bikeSteerCurve = 1.4f; // kleine Ausschläge des Sticks wirken feiner
        public float bikeTurnMost = 35; // größter Winkel zur Strecke (Grad)
        public float slideInput = .48f, slideDelay = .48f, bikeSlideMinimum = 7;
        public float bikeSlideBrake = 1.4f; // Hinterradbremse (m/s²)
        public float bikeSlideGrip = .8f; // Haftung beim Rutschen
        public float bikeSlideAngle = 26; // so weit bricht das Heck aus (Grad)
        public float bikeSlideTurn = 1.5f; // engere Kurve beim Rutschen
        public float bikeTravel = .22f; // Federweg (m)
        public float bikeSeam = .18f; // Stöße der Fugen im Belag
        public float bikeAirLean = 18; // Körperschwung in der Luft (Grad)
        public float bikeLandClean = 18; // bis zu dieser Schräge setzt es sauber auf (Grad)
        public float bikeLandLoss = .1f; // Tempoverlust bei harter Landung
        public float bikeBounce = .12f; // Nachhüpfen nach der Landung
        public float bikeWobbleTime = 1.2f; // Schlingern nach schräger Landung (s)
        public float bikeHum = .45f; // Motorklang
        public float bikeSkidVolume = .5f; // Reifenquietschen
        public float bikeCameraTurn = .55f; // Kamera schwenkt der Fahrtrichtung nach
        public float bikeCameraLean = .12f; // Kamera legt sich mit in die Kurve
        public float bikeCameraZoom = 12; // Sichtfeld bei Höchsttempo (Grad dazu)
        public float highwayWide = 5.2f; // halbe befahrbare Breite (m)
        public float highwayCentre = .35f; // Zug zur Mitte ohne Lenken
        public float kickCount = 2; // Schanzen auf dem Highway
        public float kickLong = 5; // m
        public float kickHigh = .8f; // m
        public float kickSide = 1.6f; // abwechselnd rechts und links der Mitte (m)
    }

    IEnumerable<Tool> BikeTools()
    {
        const string Bikes = "Yard Bike",
            Physics = "Bike Physics",
            Road = "Highway";
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotX), "Bike: sideways", "m", -30, 10);
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotZ), "Bike: front/back", "m", 10, 45);
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotTurn), "Bike: turn", "°", -180, 360);
        yield return Cfg(Bikes, nameof(Tuning.bikeTry), "Tries to start every", "s", 1.5f, 10);
        yield return Cfg(Bikes, nameof(Tuning.bikeHits), "Punches needed", "", 1, 20, whole: true);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendAt), "Inuit helps from punch", "", 0, 10, whole: true);
        yield return Cfg(Bikes, nameof(Tuning.bikeSlapTime), "Flipper slap duration", "s", .28f, .8f);
        yield return Cfg(Bikes, nameof(Tuning.slapArc), "Flipper backswing", "m", .2f, .52f);
        yield return Cfg(Bikes, nameof(Tuning.slapVolume), "Flipper slap volume", "x", 0, 1);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendBeat), "Inuit punches every", "s", .4f, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeTeamWindow), "Teamwork window", "s", .2f, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeReach), "Punch reach", "m", 1, 4);
        yield return Cfg(Bikes, nameof(Tuning.bikeVolume), "Bike volume", "x", 0, 1.5f);
        yield return Cfg(Bikes, nameof(Tuning.bikeDriftTime), "Drift lasts", "s", .3f, 5);
        yield return Cfg(Bikes, nameof(Tuning.bikeDriftWide), "Drift sweeps out", "m", 0, 8);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatReach), "Jump onto seat within", "m", .8f, 4);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatHigh), "Seat height", "m", .3f, 1.6f);
        yield return Cfg(Bikes, nameof(Tuning.bikeSitDrop), "Seated figure drops by", "m", 0, 1.5f);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatFront), "Seat: traveler", "m", -1, 1);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatBack), "Seat: Inuit", "m", -1.2f, .5f);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendWait), "Inuit jumps on after", "s", 0, 3);
        yield return Cfg("Bike Camera", nameof(Tuning.bikeCamera), "Chase camera distance", "m", 3, 15);
        yield return Cfg("Bike Camera", nameof(Tuning.bikeCameraHigh), "Chase camera height", "m", 1, 8);
        yield return Cfg(Bikes, nameof(Tuning.hoodTime), "One hood flies", "s", .2f, 3);
        yield return Cfg(Bikes, nameof(Tuning.supportTime), "Support car drives under the ramp", "s", .3f, 4);
        yield return Cfg(Bikes, nameof(Tuning.rampLong), "Ramp length", "m", 5, 12);
        yield return Cfg(Bikes, nameof(Tuning.rampHigh), "Ramp height", "m", 1, 4);
        yield return Cfg(Bikes, nameof(Tuning.rampGap), "Ramp ends before the fence", "m", 1, 6);
        yield return Cfg(Road, nameof(Tuning.bikeSpeed), "Run-up speed", "m/s", 6, 25);
        yield return Cfg(Road, nameof(Tuning.bikePull), "Acceleration", "m/s²", 2, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeLaunch), "Launch angle at the ramp lip", "°", 10, 60);
        yield return Cfg(Bikes, nameof(Tuning.bikeBrake), "Brake", "m/s²", 1, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeRoll), "Rolling resistance", "m/s²", 0, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeReverse), "Rolls back at most", "m/s", 0, 6);
        yield return Cfg(Bikes, nameof(Tuning.bikeLock), "Steering lock on the yard", "°", 0, 45);
        yield return Cfg(Bikes, nameof(Tuning.bikeSteerRate), "Handlebar follows the stick", "1/s", 1, 20);
        yield return Cfg(Bikes, nameof(Tuning.bikeThrottleRate), "Throttle response", "1/s", 1, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikePowerFrom), "Full torque up to", "m/s", 4, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeDrag), "Air drag", "", 0, .02f);
        yield return Cfg(Bikes, nameof(Tuning.bikeWheelbase), "Wheelbase", "m", .6f, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeGrip), "Tyre grip", "g", .2f, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeSelfRight), "Straightens on its own", "x", 0, 6);
        yield return Cfg(Bikes, nameof(Tuning.bikeRampAssist), "Lines up with the ramp", "x", 0, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeLeanMax), "Lean at most", "°", 0, 55);
        yield return Cfg(Bikes, nameof(Tuning.bikeLeanRate), "Lean speed", "1/s", 1, 20);
        yield return Cfg(Bikes, nameof(Tuning.bikeSquat), "Nose lifts and dives", "°/(m/s²)", 0, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeWheelie), "Wheelie at full throttle", "°", 0, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeSpring), "Suspension stiffness", "", 20, 300);
        yield return Cfg(Bikes, nameof(Tuning.bikeDamping), "Suspension damping", "", 1, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeLandSag), "Compression on landing", "x", 0, 1);
        yield return Cfg(Bikes, nameof(Tuning.bikeLandTime), "Landing settles within", "s", 0, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeAirRate), "Nose follows the arc", "°/s", 0, 200);
        yield return Cfg(Bikes, nameof(Tuning.bikeAirControl), "Throttle tilts in the air", "°/s", 0, 120);
        yield return Cfg(Road, nameof(Tuning.highwayCreep), "Lowest speed on the highway", "m/s", 0, 10);
        yield return Cfg(Road, nameof(Tuning.bikeJumpFar), "Lands behind the fence", "m", 6, 30);
        yield return Cfg(Road, nameof(Tuning.highwayLong), "Highway length", "m", 60, 600);
        yield return Cfg(Road, nameof(Tuning.highwayPace), "Highway speed", "m/s", 8, 45);
        yield return Cfg(Road, nameof(Tuning.highwayView), "Road drawn ahead", "m", 40, 900);
        yield return Cfg(Road, nameof(Tuning.citySize), "City size", "x", .4f, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeRunUp), "Run-up before the ramp", "m", 3, 8);
        yield return Cfg(Bikes, nameof(Tuning.bikeHintTime), "Controls shown for", "s", 0, 20);
        yield return Cfg(Physics, nameof(Tuning.bikeGravity), "Gravity", "m/s²", 3, 20);
        yield return Cfg(Physics, nameof(Tuning.bikeMassHigh), "Centre of mass height", "m", .1f, 1);
        yield return Cfg(Physics, nameof(Tuning.bikeSteerCurve), "Steering curve", "", .5f, 3);
        yield return Cfg(Physics, nameof(Tuning.bikeTurnMost), "Turns away from the road at most", "°", 10, 60);
        yield return Cfg(Physics, nameof(Tuning.slideInput), "Drift steering threshold", "", .1f, .95f);
        yield return Cfg(Physics, nameof(Tuning.slideDelay), "Full lock before drift", "s", 0, 2);
        yield return Cfg(Physics, nameof(Tuning.bikeSlideMinimum), "Minimum drift speed", "m/s", 3, 25);
        yield return Cfg(Physics, nameof(Tuning.bikeSlideBrake), "Drift drag", "m/s²", 0, 10);
        yield return Cfg(Physics, nameof(Tuning.bikeSlideGrip), "Grip while sliding", "x", .2f, 1);
        yield return Cfg(Physics, nameof(Tuning.bikeSlideAngle), "Tail slides out", "°", 0, 60);
        yield return Cfg(Physics, nameof(Tuning.bikeSlideTurn), "Slide tightens the turn", "x", .5f, 3);
        yield return Cfg(Physics, nameof(Tuning.bikeTravel), "Suspension travel", "m", .05f, .5f);
        yield return Cfg(Physics, nameof(Tuning.bikeSeam), "Road seams", "x", 0, 1);
        yield return Cfg(Physics, nameof(Tuning.bikeAirLean), "Lean in the air", "°", 0, 45);
        yield return Cfg(Physics, nameof(Tuning.bikeLandClean), "Clean landing within", "°", 0, 60);
        yield return Cfg(Physics, nameof(Tuning.bikeLandLoss), "Landing costs speed", "x", 0, .8f);
        yield return Cfg(Physics, nameof(Tuning.bikeBounce), "Landing bounce", "x", 0, .4f);
        yield return Cfg(Physics, nameof(Tuning.bikeWobbleTime), "Wobble lasts", "s", .1f, 5);
        yield return Cfg(Physics, nameof(Tuning.bikeHum), "Engine volume", "x", 0, 1.5f);
        yield return Cfg(Physics, nameof(Tuning.bikeSkidVolume), "Tyre squeal volume", "x", 0, 1.5f);
        yield return Cfg("Bike Camera", nameof(Tuning.bikeCameraTurn), "Camera follows the turn", "x", 0, 1);
        yield return Cfg("Bike Camera", nameof(Tuning.bikeCameraLean), "Camera leans along", "x", 0, .6f);
        yield return Cfg("Bike Camera", nameof(Tuning.bikeCameraZoom), "Camera widens with speed", "°", 0, 30);
        yield return Cfg(Road, nameof(Tuning.highwayWide), "Road half width", "m", 2, 6);
        yield return Cfg(Road, nameof(Tuning.highwayCentre), "Drifts back to the middle", "x", 0, 2);
        yield return Cfg(Road, nameof(Tuning.kickCount), "Kickers", "", 0, 6, whole: true);
        yield return Cfg(Road, nameof(Tuning.kickLong), "Kicker length", "m", 2, 10);
        yield return Cfg(Road, nameof(Tuning.kickHigh), "Kicker height", "m", .2f, 2.5f);
        yield return Cfg(Road, nameof(Tuning.kickSide), "Kickers off the middle", "m", 0, 4);
    }
}
