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
        public float bikeFriendBeat = 1.1f; // Takt seiner Schläge (s)
        public float bikeTeamWindow = 1; // so kurz nach ihm zählt der Schlag der Figur (s)
        public float bikeReach = 2.3f; // Schlagweite (m)
        public float bikeVolume = .8f;
        public float bikeDriftTime = 2; // s
        public float bikeDriftWide = 3; // Bogen des Drifts (m)
        public float bikeSeatReach = 1.8f; // Sprungfenster um den Sitz (m)
        public float bikeSeatHigh = .955f;
        public float bikeSeatFront = -.22f;
        public float bikeSeatBack = -.7f;
        public float bikeFriendWait = .6f; // bis der Inuit nachspringt (s)
        public float bikeCamera = 7; // Abstand (m)
        public float bikeCameraHigh = 3;
        public float hoodTime = .8f; // je Motorhaube (s)
        public float supportTime = 1.5f; // Stützauto fährt unter die Rampe (s)
        public float rampLong = 9;
        public float rampHigh = 3;
        public float rampGap = 3.5f; // Rampenkante bis Zaun (m)
        public float bikeSpeed = 13; // m/s
        public float bikePull = 8; // Beschleunigung (m/s²)
        public float bikeJumpUp = 3.2f; // Scheitel über der geraden Flugbahn (m)
        public float bikeLaunch = 30; // Abflugwinkel über der Waagerechten an der Rampenkante (Grad)
        public float bikeBrake = 10; // Bremse (m/s²)
        public float bikeRoll = .25f; // Rollwiderstand (m/s²)
        public float bikeReverse = 2.5f; // Höchstes Rückrollen (m/s)
        public float bikeSteer = 3; // Lenkung auf dem Platz (m/s)
        public float highwayCreep = 3; // Mindesttempo auf dem Highway, damit man die Stadt erreicht (m/s)
        public float bikeJumpFar = 12; // Landung hinter dem Zaun (m)
        public float highwayLong = 220; // m
        public float highwayPace = 22; // m/s
        public float highwaySteer = 5; // m/s
        public float highwayView = 140; // gezeichnete Strecke (m)
        public float cityView = 190; // die Stadt taucht ab hier auf (m)
        public float citySize = 1;
        public float cityStop = 16; // Halt vor dem Tor (m)
        public float cityRoll = 24; // Ausrollweg davor (m)
    }

    IEnumerable<Tool> BikeTools()
    {
        const string Bikes = "Yard Bike",
            Road = "Highway";
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotX), "Bike: sideways", "m", -30, 10);
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotZ), "Bike: front/back", "m", 10, 45);
        yield return Cfg(Bikes, nameof(Tuning.bikeSpotTurn), "Bike: turn", "°", -180, 360);
        yield return Cfg(Bikes, nameof(Tuning.bikeTry), "Tries to start every", "s", 1.5f, 10);
        yield return Cfg(Bikes, nameof(Tuning.bikeHits), "Punches needed", "", 1, 20, whole: true);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendAt), "Inuit helps from punch", "", 0, 10, whole: true);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendBeat), "Inuit punches every", "s", .4f, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeTeamWindow), "Teamwork window", "s", .2f, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeReach), "Punch reach", "m", 1, 4);
        yield return Cfg(Bikes, nameof(Tuning.bikeVolume), "Bike volume", "x", 0, 1.5f);
        yield return Cfg(Bikes, nameof(Tuning.bikeDriftTime), "Drift lasts", "s", .3f, 5);
        yield return Cfg(Bikes, nameof(Tuning.bikeDriftWide), "Drift sweeps out", "m", 0, 8);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatReach), "Jump onto seat within", "m", .8f, 4);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatHigh), "Seat height", "m", .3f, 1.6f);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatFront), "Seat: traveler", "m", -1, 1);
        yield return Cfg(Bikes, nameof(Tuning.bikeSeatBack), "Seat: Inuit", "m", -1.2f, .5f);
        yield return Cfg(Bikes, nameof(Tuning.bikeFriendWait), "Inuit jumps on after", "s", 0, 3);
        yield return Cfg(Bikes, nameof(Tuning.bikeCamera), "Chase camera distance", "m", 3, 15);
        yield return Cfg(Bikes, nameof(Tuning.bikeCameraHigh), "Chase camera height", "m", 1, 8);
        yield return Cfg(Bikes, nameof(Tuning.hoodTime), "One hood flies", "s", .2f, 3);
        yield return Cfg(Bikes, nameof(Tuning.supportTime), "Support car drives under the ramp", "s", .3f, 4);
        yield return Cfg(Bikes, nameof(Tuning.rampLong), "Ramp length", "m", 5, 12);
        yield return Cfg(Bikes, nameof(Tuning.rampHigh), "Ramp height", "m", 1, 4);
        yield return Cfg(Bikes, nameof(Tuning.rampGap), "Ramp ends before the fence", "m", 1, 6);
        yield return Cfg(Road, nameof(Tuning.bikeSpeed), "Run-up speed", "m/s", 6, 25);
        yield return Cfg(Road, nameof(Tuning.bikePull), "Acceleration", "m/s²", 2, 30);
        yield return Cfg(Road, nameof(Tuning.bikeJumpUp), "Jump arc", "m", 1, 6);
        yield return Cfg(Bikes, nameof(Tuning.bikeLaunch), "Launch angle at the ramp lip", "°", 10, 60);
        yield return Cfg(Bikes, nameof(Tuning.bikeBrake), "Brake", "m/s²", 1, 30);
        yield return Cfg(Bikes, nameof(Tuning.bikeRoll), "Rolling resistance", "m/s²", 0, 2);
        yield return Cfg(Bikes, nameof(Tuning.bikeReverse), "Rolls back at most", "m/s", 0, 6);
        yield return Cfg(Bikes, nameof(Tuning.bikeSteer), "Steering on the yard", "m/s", 0, 8);
        yield return Cfg(Road, nameof(Tuning.highwayCreep), "Lowest speed on the highway", "m/s", 0, 10);
        yield return Cfg(Road, nameof(Tuning.bikeJumpFar), "Lands behind the fence", "m", 6, 30);
        yield return Cfg(Road, nameof(Tuning.highwayLong), "Highway length", "m", 60, 600);
        yield return Cfg(Road, nameof(Tuning.highwayPace), "Highway speed", "m/s", 8, 45);
        yield return Cfg(Road, nameof(Tuning.highwaySteer), "Lane steering", "m/s", 0, 12);
        yield return Cfg(Road, nameof(Tuning.highwayView), "Road drawn ahead", "m", 40, 300);
        yield return Cfg(Road, nameof(Tuning.cityView), "City appears within", "m", 40, 400);
        yield return Cfg(Road, nameof(Tuning.citySize), "City size", "x", .4f, 2);
        yield return Cfg(Road, nameof(Tuning.cityStop), "Stop before the gate", "m", 4, 60);
        yield return Cfg(Road, nameof(Tuning.cityRoll), "Rolls to a stop over", "m", 4, 60);
    }
}
