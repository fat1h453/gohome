using System.Collections.Generic;
using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float cityDrawFactor = 1f;
        public float cityBlend = 18f;
        public float arenaReach = 200f;
        public float trafficReach = 140f;
        public float guestReach = 120f;
        public float boardReach = 115f;
        public float advertReach = 115f;
        public float postReach = 110f;
        public float fumesReach = 45f;
        public float raceBike = 18f;
        public float raceScale = 1f;
        public float raceAccel = 6f;
        public float raceBrake = 9f;
        public float raceGrip = 1f;
        public float raceDrift = .4f;
        public float raceDraft = .12f;
        public float raceAttack = .65f;
        public float raceSpread = .025f;
        public float raceCatch = .08f;
        public float gateHeight = .58f;
        public float gateKick = 3f;
        public float jumpRange = 1f;
        public float jumpSound = .35f;
        public float landSound = 1f;
        public float trackStretch = 2.4f;
        public float trackWidth = 1f;
        public float raceDrones = 2f;
        public float crowdEnergy = 1f;
        public float fanCooldown = 5f;
        public float fanTurn = 55f;
        public float fanPower = 1f;
        public float fanVolume = .5f;
        public float washHelpers = 6f;
        public float washSpray = 48f;
        public float awardPaper = 48f;
        public float biomeFixedX = 3f;
        public float biomeFixedY = 545f;
        public float biomeFixedZ = -551f;
        public float biomeSafe = 220f;
        public float hopeSeeds = 3f;
        public float hopeTime = 60f;
        public float hopeLight = .8f;
        public float hopeVolume = .6f;
        public float haulWait = 5f;
        public float haulApproach = 3f;
        public float haulSpeed = 48f;
        public float haulHeight = 32f;
        public float haulDrop = 2f;
        public float haulRotor = .5f;
        public float haulGrab = .6f;
        public float haulWelcome = 1f;
        public float haulRest = 4f;
        public float haulHelpers = 2f;
        public float haulLamp = .7f;
        public float haulBroadcast = 1f;
        public float haulMock = 24f;
        public float haulLaugh = .5f;
        public float haulDisplay = 6f;
        public float arenaVideo = 1f;
        public float arenaCut = 4f;
        public float arenaRefresh = 10f;
        public float washBubbles = 20f;
        public float rustPreview = -1f;
        public float rustStart = 1f;
        public float rustCity = .8f;
        public float rustWash = .45f;
        public float rustParty = .2f;
        public float rustFinal = 0f;
        public float jumpGrace = .12f;
        public float haulOffsetX = 0f;
        public float haulOffsetZ = 0f;
        public float haulWelcomeGain = .45f;
        public float haulHorn = .4f;
        public float raceVendors = 2f;
        public float skyBurst = 1f;
        public float treeReach = 145f;
        public float buildingReach = 260f;
        public float decorReach = 125f;
        public float effectReach = 110f;
        public float lightReach = 1f;
        public float autographKids = 3f;
        public float washJet = 32f;
        public float commentatorGap = 8f;
        public float commentatorGain = .55f;
        public float arenaHorn = .4f;
        public float standRise=1, standRows=5;
        public float raceCheck = 12f;
        public float raceCars = 4f;
        public float raceRounds = 2f;
        public float raceBox = 1.8f;
        public float raceHold = 0.35f;
        public float raceBeat = 1f;
        public float rivalPace1 = 0f;
        public float rivalPace2 = 0f;
        public float rivalPace3 = 0f;
        public float rivalPace4 = 0f;
        public float rivalPace5 = 0f;
        public float racePace = 14f;
        public float raceAvoid = 12f;
        public float raceCrash = 0.45f;
        public float raceDirt = 0.12f;
        public float raceCrowd = 0.7f;
        public float raceShot = 1f;
        public float raceBeep = 1f;
        public float raceFlare = 2f;
        public float raceFlash = 1f;
    }

    IEnumerable<Tool> ArenaTools()
    {
        yield return Cfg("City View", nameof(Tuning.cityDrawFactor), "Overall range", "x", .5f, 3f);
        yield return Cfg("City View", nameof(Tuning.cityBlend), "Fade zone", "m", 2f, 60f);
        yield return Cfg("City View", nameof(Tuning.arenaReach), "Stadium", "m", 60f, 400f);
        yield return Cfg("City View", nameof(Tuning.trafficReach), "Vehicles", "m", 40f, 280f);
        yield return Cfg("City View", nameof(Tuning.guestReach), "Spectators", "m", 30f, 260f);
        yield return Cfg("City View", nameof(Tuning.boardReach), "Signs", "m", 30f, 250f);
        yield return Cfg("City View", nameof(Tuning.advertReach), "Billboards", "m", 30f, 250f);
        yield return Cfg("City View", nameof(Tuning.postReach), "Lamp posts", "m", 35f, 230f);
        yield return Cfg("City View", nameof(Tuning.fumesReach), "Exhaust", "m", 8f, 100f);
        yield return Cfg("Arena", nameof(Tuning.raceBike), "Bike top speed", "m/s", 5f, 35f);
        yield return Cfg("Arena", nameof(Tuning.raceScale), "Race pace", "x", .5f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceAccel), "Acceleration", "m/s²", 1f, 16f);
        yield return Cfg("Arena", nameof(Tuning.raceBrake), "Braking", "m/s²", 2f, 24f);
        yield return Cfg("Arena", nameof(Tuning.raceGrip), "Grip", "x", .4f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceDrift), "Drift", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceDraft), "Slipstream", "", 0f, .4f);
        yield return Cfg("Arena", nameof(Tuning.raceAttack), "Overtaking", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceSpread), "Driver variation", "", 0f, .08f);
        yield return Cfg("Arena", nameof(Tuning.raceCatch), "Catch up", "", 0f, .2f);
        yield return Cfg("Arena", nameof(Tuning.gateHeight), "Barrier height", "m", .15f, 1.5f);
        yield return Cfg("Arena", nameof(Tuning.gateKick), "Barrier rebound", "m/s", 1f, 8f);
        yield return Cfg("Arena", nameof(Tuning.jumpRange), "Jump distance", "x", .5f, 2f);
        yield return Cfg("Arena", nameof(Tuning.jumpSound), "Takeoff volume", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.landSound), "Landing volume", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.trackStretch), "Track length", "x", 1f, 4f);
        yield return Cfg("Arena", nameof(Tuning.trackWidth), "Usable track width", "x", .85f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceDrones), "Camera drones", "", 0f, 5f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.crowdEnergy), "Crowd movement", "x", 0f, 2f);
        yield return Cfg("Palace", nameof(Tuning.fanCooldown), "Rest between reactions", "s", 0f, 15f);
        yield return Cfg("Palace", nameof(Tuning.fanTurn), "Fan turn", "deg", 0f, 120f);
        yield return Cfg("Palace", nameof(Tuning.fanPower), "Fan excitement", "x", 0f, 2f);
        yield return Cfg("Palace", nameof(Tuning.fanVolume), "Fan horns", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.washHelpers), "Wash crew", "", 0f, 8f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.washSpray), "Water jets", "", 0f, 120f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.awardPaper), "Confetti", "", 0f, 120f, whole: true);
        yield return Cfg("Biome", nameof(Tuning.biomeFixedX), "Planet X", "m", -900f, 900f);
        yield return Cfg("Biome", nameof(Tuning.biomeFixedY), "Planet Y", "m", -900f, 900f);
        yield return Cfg("Biome", nameof(Tuning.biomeFixedZ), "Planet Z", "m", -900f, 900f);
        yield return Cfg("Biome", nameof(Tuning.biomeSafe), "Robot clearance", "m", 100f, 650f);
        yield return Cfg("Biome", nameof(Tuning.hopeSeeds), "Seeds", "", 1f, 5f, whole: true);
        yield return Cfg("Biome", nameof(Tuning.hopeTime), "Growth", "s", 2f, 300f);
        yield return Cfg("Biome", nameof(Tuning.hopeLight), "Seed glow", "x", 0f, 2f);
        yield return Cfg("Biome", nameof(Tuning.hopeVolume), "Planting sound", "", 0f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulWait), "Rest after fall", "s", 0f, 15f);
        yield return Cfg("Return", nameof(Tuning.haulApproach), "Helicopter approach", "s", 1f, 8f);
        yield return Cfg("Return", nameof(Tuning.haulSpeed), "Return flight", "m/s", 10f, 100f);
        yield return Cfg("Return", nameof(Tuning.haulHeight), "Flight altitude", "m", 18f, 70f);
        yield return Cfg("Return", nameof(Tuning.haulDrop), "Drop height", "m", 1f, 6f);
        yield return Cfg("Return", nameof(Tuning.haulRotor), "Rotor sound", "", 0f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulGrab), "Grab sound", "", 0f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulWelcome), "Welcome", "", 0f, 1f, whole: true);
        yield return Cfg("Return", nameof(Tuning.haulRest), "Welcome duration", "s", 1f, 10f);
        yield return Cfg("Return", nameof(Tuning.haulHelpers), "Helpers", "", 1f, 4f, whole: true);
        yield return Cfg("Return", nameof(Tuning.haulLamp), "Lantern", "x", 0f, 2f);
        yield return Cfg("Return", nameof(Tuning.haulBroadcast), "City screens", "", 0f, 1f, whole: true);
        yield return Cfg("Return", nameof(Tuning.haulMock), "Mockery radius", "m", 5f, 60f);
        yield return Cfg("Return", nameof(Tuning.haulLaugh), "Laughter", "", 0f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulDisplay), "Screen duration", "s", 1f, 15f);
        yield return Cfg("Arena", nameof(Tuning.arenaVideo), "Race screen", "", 0f, 1f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.arenaCut), "Camera change", "s", 1f, 12f);
        yield return Cfg("Arena", nameof(Tuning.arenaRefresh), "Live picture", "Hz", 2f, 24f);
        yield return Cfg("Palace", nameof(Tuning.washBubbles), "Foam", "", 0f, 60f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.rustPreview), "Rust stage (-1 automatic)", "", -1f, 4f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.rustStart), "Rust at start", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.rustCity), "Rust after gate", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.rustWash), "Rust after wash", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.rustParty), "Rust after party", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.rustFinal), "Rust after victory", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.jumpGrace), "Late jump", "s", 0f, .3f);
        yield return Cfg("Return", nameof(Tuning.haulOffsetX), "Drop offset east", "m", -3f, 3f);
        yield return Cfg("Return", nameof(Tuning.haulOffsetZ), "Drop offset north", "m", -3f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulWelcomeGain), "Welcome sound", "", 0f, 1f);
        yield return Cfg("Return", nameof(Tuning.haulHorn), "Mocking horn", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceVendors), "Snack cars", "", 0f, 4f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.skyBurst), "Victory fireworks", "x", 0f, 2f);
        yield return Cfg("City View", nameof(Tuning.treeReach), "Avenue trees", "m", 40f, 320f);
        yield return Cfg("City View", nameof(Tuning.buildingReach), "Building rows", "m", 100f, 460f);
        yield return Cfg("City View", nameof(Tuning.decorReach), "Street furniture", "m", 40f, 260f);
        yield return Cfg("City View", nameof(Tuning.effectReach), "Fountain effects", "m", 30f, 180f);
        yield return Cfg("City View", nameof(Tuning.lightReach), "Street lighting", "x", .3f, 2f);
        yield return Cfg("Palace", nameof(Tuning.autographKids), "Autograph seekers", "", 0f, 4f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.washJet), "Water spray", "", 0f, 60f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.commentatorGap), "Announcer interval", "s", 3f, 30f);
        yield return Cfg("Arena", nameof(Tuning.commentatorGain), "Announcer voice", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.arenaHorn), "Crowd horns", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.standRise), "Grandstand height", "x", .9f, 1.4f);
        yield return Cfg("Arena", nameof(Tuning.standRows), "Spectator rows", "", 1, 5, whole:true);
        yield return Cfg("Arena", nameof(Tuning.raceCheck), "Jump check", "m", 4f, 22f);
        yield return Cfg("Arena", nameof(Tuning.raceCars), "Rivals", "", 1f, 5f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceRounds), "Laps", "", 1f, 6f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceBox), "Grid tolerance", "m", 1f, 3f);
        yield return Cfg("Arena", nameof(Tuning.raceHold), "Wait on grid", "s", 0.1f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceBeat), "Countdown", "s", 0.3f, 2f);
        yield return Cfg("Arena", nameof(Tuning.rivalPace1), "Rival 1 speed (0 = auto)", "m/s", 0f, 35f);
        yield return Cfg("Arena", nameof(Tuning.rivalPace2), "Rival 2 speed (0 = auto)", "m/s", 0f, 35f);
        yield return Cfg("Arena", nameof(Tuning.rivalPace3), "Rival 3 speed (0 = auto)", "m/s", 0f, 35f);
        yield return Cfg("Arena", nameof(Tuning.rivalPace4), "Rival 4 speed (0 = auto)", "m/s", 0f, 35f);
        yield return Cfg("Arena", nameof(Tuning.rivalPace5), "Rival 5 speed (0 = auto)", "m/s", 0f, 35f);
        yield return Cfg("Arena", nameof(Tuning.racePace), "Rival speed", "m/s", 5f, 21f);
        yield return Cfg("Arena", nameof(Tuning.raceAvoid), "Avoidance", "deg", 4f, 20f);
        yield return Cfg("Arena", nameof(Tuning.raceCrash), "Crash chance", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceDirt), "Mud per puddle", "", 0f, 0.4f);
        yield return Cfg("Arena", nameof(Tuning.raceCrowd), "Crowd", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceShot), "Start pistol", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceBeep), "Signal", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceFlare), "Flare", "s", 0.3f, 4f);
        yield return Cfg("Arena", nameof(Tuning.raceFlash), "Flash", "", 0f, 1f);
    }

    enum Heat { Locked, Grid, Countdown, Racing, Lost, Won }
    Heat raceState;
    float raceWait, raceTime, raceDegrees, raceLast, mudTimer, crashTimer;
    int startSignal, raceCount, raceLaps;
    readonly float[] rivalAngle = new float[5], rivalLane = new float[5], rivalSpin = new float[5];
    readonly float[] rivalSpeed = new float[5];
    bool saidInside, saidLast;
    float raceStepDebt, arenaCheer, announceAt, crowdAt;

    float BowlX => -140 - RowShift;
    Vector2 Bowl => new Vector2(BowlX, HubC);
    bool Staged => raceState == Heat.Countdown;
    float GridLane => Max(25.5f, TrackInner+1.4f);
    // Das Osttor bleibt am Ende der Allee. Strecke und Tribuene wachsen nach Westen.
    float TrackX(float local) => BowlX + 44 + (local - 44) * cfg.trackStretch;
    // Zwei gegenlaeufige Boegen mit waagerechten Anschluessen an die Zielkurve.
    static float TrackBend(float local)
    {
        if (Mathf.Abs(local)>=23) return 0;
        float phase = local*Mathf.PI/23;
        return 5*Mathf.Sin(phase)*(1+Mathf.Cos(phase));
    }

    Vector2 TrackLocal(Vector2 city)
    {
        float local = 44 + (city.x-BowlX-44)/cfg.trackStretch;
        return new Vector2(local, city.y-HubC-TrackBend(local));
    }

    Vector2 TrackPoint(float angle, float radius)
    {
        float rad = angle * Mathf.Deg2Rad;
        float local = Cos(rad)*radius;
        return new Vector2(TrackX(local),HubC+Sin(rad)*radius+TrackBend(local));
    }

    Vector2 TrackTangent(float angle,float radius) =>
        (TrackPoint(angle+1,radius)-TrackPoint(angle-1,radius))*.5f;

    float TrackYaw(float angle,float radius)
    {
        Vector2 forward = TrackTangent(angle,radius);
        return Mathf.Atan2(forward.x,forward.y)*Mathf.Rad2Deg;
    }

    float BendRadius(float angle,float radius)
    {
        Vector2 before = TrackTangent(angle-2,radius);
        Vector2 after = TrackTangent(angle+2,radius);
        float change = Vector2.Angle(before,after)*Mathf.Deg2Rad;
        return 2*(before.magnitude+after.magnitude)*CityScale/Max(.001f,change);
    }

    float TrackInner => 44 - 21 * cfg.trackWidth;

    void RaceBounds(ref float a, ref float c, float round, float height)
    {
        VehicleContact(ref a,ref c,bikeAt.y/CityScale,round,new Vector3(BowlX+48,0,HubC+4),90,"policeVan");
        int cars = raceState == Heat.Racing ? raceCount : Whole(cfg.raceCars);
        for (int i=0;i<cars;i++)
        {
            bool racing = raceState == Heat.Racing;
            float angle = racing ? rivalAngle[i] : -5;
            Vector2 car=TrackPoint(angle,racing ? rivalLane[i] : 29+i*3.2f);
            VehicleContact(ref a,ref c,bikeAt.y/CityScale,round,new Vector3(car.x,0,car.y),TrackYaw(angle,racing ? rivalLane[i] : 29+i*3.2f)+(racing?360*rivalSpin[i]:0),RichCars[i%3]);
        }
        Vector2 v = new Vector2(a,c) - Bowl;
        // Feste Schranke. Auch von innen muss das Bike darueber springen.
        if (Abs(v.y) < 6 && height < cfg.gateHeight && (Abs(v.x-46) < .5f+round || (v.x-46)*(BikeInCity.x-BowlX-46)<0))
        {
            float side = BikeInCity.x >= BowlX+46 ? 1 : -1;
            a = BowlX + 46 + side * (.5f+round);
            v.x = a-BowlX;
        }
        // Die Rundstrecke ist in X gestreckt, die Zufahrt bleibt in Stadtmetern.
        // Die Zufahrt muss vor dem inneren Kollisionsrand beginnen.
        if (v.x > 44 - (round+1)*cfg.trackStretch && Abs(v.y) < 5)
        {
            c = Mathf.Clamp(c, HubC - 5 + round, HubC + 5 - round);

            return;
        }
        v = TrackLocal(new Vector2(a,c));
        float length = v.magnitude;
        v = (length < .001f ? Vector2.right : v / length) * Mathf.Clamp(length, TrackInner + round, 44 - round);
        a = TrackX(v.x);
        c = HubC + v.y + TrackBend(v.x);
    }

    void TickRace(float dt)
    {
        arenaCheer = Max(0,arenaCheer-dt);
        Vector2 v = BikeInCity - Bowl;
        float radius = TrackLocal(BikeInCity).magnitude;
        float edge = .5f + cfg.bikeRound / CityScale;
        if (Abs(v.y) < 5 && Abs(v.x-46) <= edge+.72f*cfg.vehicleScale/CityScale && bikeAt.y < cfg.gateHeight*CityScale)
        {
            float facing = Sin(bikeTurn*Mathf.Deg2Rad) * Mathf.Sign(v.x-46);
            if (!bikeAir && bikeSpeed*facing < 0 && Abs(facing)>.25f) bikeSpeed = Mathf.Sign(facing)*cfg.gateKick;
        }
        if (raceState == Heat.Locked)
        {
            if (v.x > 46 + cfg.raceCheck || Abs(v.y) > 5) return;
            if (v.x >= 46 || !bikeJumps)
            {
                if (feedbackTimer <= 0) Remark("race.jump", 2);
                return;
            }
            raceState = Heat.Grid;
            BikeSound("cheer", cfg.raceCrowd);
            Remark("race.grid", 4);
        }
        if (v.x > 46 && raceState == Heat.Racing) { raceState = Heat.Grid; raceWait = 0; }
        if (v.x > 47)
        {
            raceState = Heat.Grid;
            raceWait = 0;
            return;
        }
        v = TrackLocal(BikeInCity);
        if (raceState == Heat.Lost || raceState == Heat.Won)
        {
            if ((raceWait -= dt) <= 0) { raceWait = 0; raceState = Heat.Grid; }
            return;
        }
        if (raceState == Heat.Grid)
        {
            bool inBox = Abs(v.x - GridLane) <= cfg.raceBox && Abs(v.y) <= 3.2f && !bikeAir;
            raceWait = inBox ? raceWait + dt : 0;
            if (raceWait < cfg.raceHold) return;
            raceState = Heat.Countdown;
            raceCount = Whole(cfg.raceCars);
            raceLaps = Whole(cfg.raceRounds);
            bikeSpeed = bikeSlip = bikeTurn = bikeGas = bikeSteerNow = 0;
            bikeAt = CitySpot(TrackX(GridLane), HubC);
            raceLast = 0;
            raceDegrees = raceLast;
            saidInside = saidLast = false;
            announceAt = crowdAt = raceStepDebt = 0;
            startSignal = 4;
            raceTime = 0;
            for (int i=0;i<raceCount;i++)
            {
                rivalAngle[i] = -5;
                rivalLane[i] = 29 + 3.2f*i;
                rivalSpin[i] = rivalSpeed[i] = 0;
            }
        }
        raceTime += dt;
        if (Staged)
        {
            int signal = Mathf.Max(0, 3 - Mathf.FloorToInt(raceTime / cfg.raceBeat));
            if (signal == startSignal) return;
            startSignal = signal;
            if (signal > 0) { BikeSound("magClick", cfg.raceBeep); return; }
            raceState = Heat.Racing;
            raceTime = 0;
            BikeSound("champPop", cfg.raceShot);
            Sound("raceGo",cfg.commentatorGain);
            announceAt = Max(4,cfg.commentatorGap);
            return;
        }
        float angle = Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg;
        float previous = raceDegrees;
        raceDegrees += Mathf.DeltaAngle(raceLast, angle);
        for (int i=0; i<raceCount; i++)
            if (previous < rivalAngle[i] && raceDegrees >= rivalAngle[i]) arenaCheer = 1;
        raceLast = angle;
        bool finalLap = raceDegrees>=360*(raceLaps-1);
        if (raceTime >= announceAt && !(finalLap ? saidLast : saidInside))
        {
            announceAt = raceTime + Max(4,cfg.commentatorGap);
            if (finalLap) saidLast = true; else saidInside = true;
            Sound(finalLap ? "raceLastLap" : "raceInside",cfg.commentatorGain);
            if (feedbackTimer<=0) Remark(raceDegrees>=360*(raceLaps-1) ? "race.finalLap" : "race.live",2);
        }
        if (raceTime >= crowdAt && (arenaCheer>.8f || bikeAir))
        {
            crowdAt = raceTime + 6;
            Sound("raceChant",cfg.raceCrowd);
            BikeSound("carHorn",cfg.arenaHorn);
        }
        mudTimer -= dt;
        crashTimer -= dt;
        float hazard = Mathf.Repeat(angle, 60);
        if (hazard > 21 && hazard < 39 && radius < 34 && !bikeAir && mudTimer <= 0)
        {
            bikeClean = Max(0, bikeClean - cfg.raceDirt);
            mudTimer = 1;
            BikeSound("champFizz", .45f);
        }
        if (raceDegrees >= 360 * raceLaps)
        {
            raceState = Heat.Won;
            BeginAwards();
            raceWait = 4;
            Remark("race.win", 4);
            BikeSound("cheer", cfg.raceCrowd);
            return;
        }
        const float step = 1f / 90;
        raceStepDebt += dt;
        while (raceStepDebt >= step && raceState == Heat.Racing)
        {
            raceStepDebt -= step;
            AdvanceRivals(step, angle, radius);
        }
    }

    float RivalPace(int i)
    {
        float speed = i switch
        {
            0 => cfg.rivalPace1, 1 => cfg.rivalPace2, 2 => cfg.rivalPace3,
            3 => cfg.rivalPace4, _ => cfg.rivalPace5
        };
        return (speed>0 ? speed : cfg.racePace)*cfg.raceScale;
    }

    void AdvanceRivals(float dt, float playerAngle, float playerRadius)
    {
        for (int i=0; i<raceCount; i++)
        {
            float angle = rivalAngle[i], lane = rivalLane[i];
            float metres = Max(.01f, TrackTangent(angle,lane).magnitude*CityScale);
            float phase = Mathf.Repeat(angle, 60);
            bool dodge = phase > 20 - cfg.raceAvoid && phase < 45;
            float target = dodge ? 37 + i%2*3 : 27 + i*3.2f;
            float pace = RivalPace(i);
            float catchUp = Mathf.Clamp((raceDegrees-angle)/90,-1,1) * cfg.raceCatch;
            float limit = pace * (1 - cfg.raceSpread*i + catchUp);
            bool drafting = false;
            for (int j=-1; j<raceCount; j++)
            {
                if (j==i || j<0 && bikeAir) continue;
                float otherLane = j<0 ? playerRadius : rivalLane[j];
                float gap = Mathf.DeltaAngle(angle,j<0 ? playerAngle : rivalAngle[j])*metres;
                if (gap<=0 || gap>16 || Abs(lane-otherLane)>2.8f) continue;
                drafting = true;
                if (gap < 5+10*cfg.raceAttack)
                    target = otherLane + (otherLane > 34 ? -3.4f : 3.4f);
            }
            if (drafting) limit *= 1 + cfg.raceDraft;
            // Die engere Linie der naechsten Kurve bestimmt den Bremspunkt.
            float preview = angle + rivalSpeed[i]*.8f/metres;
            float curvatureRadius = Min(BendRadius(angle,lane),BendRadius(preview,target));
            float corner = Mathf.Sqrt(9.81f * cfg.raceGrip * curvatureRadius);
            float drift = Sat((rivalSpeed[i]-corner)/4) * cfg.raceDrift;
            target = Mathf.Clamp(target + 3*drift,Max(26,TrackInner+1.5f),41);
            limit = Min(limit, corner*(1+.08f*drift));
            float speed = Mathf.MoveTowards(rivalSpeed[i], limit,
                dt * (limit>rivalSpeed[i] ? cfg.raceAccel : cfg.raceBrake));
            float next = Mathf.MoveTowards(lane,target,dt*6*cfg.raceGrip);
            for (int j=-1; j<raceCount; j++)
            {
                if (j==i || j<0 && bikeAir) continue;
                float otherLane = j<0 ? playerRadius : rivalLane[j];
                float gap = Mathf.DeltaAngle(angle,j<0 ? playerAngle : rivalAngle[j])*metres;
                if (Abs(gap)<5*CityScale && Abs(next-otherLane)<2.9f && Abs(next-otherLane)<Abs(lane-otherLane))
                    next = lane;
                if (gap<0 || gap>10*CityScale || Abs(next-otherLane)>=2.8f) continue;
                float room = Max(0,gap-4.6f*CityScale);
                float ahead = j<0 ? Max(0,bikeSpeed) : rivalSpeed[j];
                speed = Min(speed,Min(room/dt,Mathf.Sqrt(ahead*ahead+2*cfg.raceBrake*room)));
                if (room<.1f && rivalSpeed[i]>ahead+2 && crashTimer<=0)
                {
                    crashTimer = 1;
                    speed = 0;
                    if (j<0) bikeSpeed += 1;
                    else rivalSpeed[j] += 1;
                    if (Scatter(i + 17*Whole(raceTime)) < cfg.raceCrash) rivalSpin[i]=1;
                    BikeSound("carScoff",.6f);
                }
            }
            rivalSpin[i] = Max(0,rivalSpin[i]-dt);
            rivalLane[i] = next;
            rivalSpeed[i] = rivalSpin[i]>0 ? 0 : speed;
            rivalAngle[i] += rivalSpeed[i]*dt/metres;
            if (angle < raceDegrees && rivalAngle[i] >= raceDegrees) arenaCheer = 1;
            if (rivalAngle[i]<360*raceLaps) continue;
            raceState = Heat.Lost;
            raceWait = 3;
            Remark("race.retry",4);
            return;
        }
    }

    void RacePart(string id, Vector3 floor, float a, float c, float h, float w, float ySize, float d, float yaw=0) =>
        ExtraPiece(id, floor + CitySpot(a,c,h), Quaternion.Euler(0,yaw,0), new Vector3(w,ySize,d)*CityScale);

    void DrawArena(Vector3 floor)
    {
        if (CityFade((TrackLocal(BikeInCity).magnitude-60)*CityScale, cfg.arenaReach) <= 0) return;
        float x0 = BowlX;
        bool farStands = TrackLocal(BikeInCity).magnitude > (liteGraphics ? 64 : 82);
        ExtraPiece(farStands ? "raceBowlFar" : "raceBowl",floor+CitySpot(TrackX(0),HubC),Quaternion.identity,new Vector3(cfg.trackStretch,cfg.standRise,1)*CityScale);
        if (farStands) return;
        for(int i=0;i<18;i++)
        {
            Vector2 point=TrackPoint(10+i*20,21);
            Vector3 lamp=floor+CitySpot(point.x,point.y,3.35f);
            RacePart("raceDark",floor,point.x,point.y,1.6f,.17f,3.2f,.17f);
            ExtraPiece("vipLamp",lamp,Quaternion.identity,Vector3.one*.7f);
            DrawGlow(lamp,2.4f,.55f,new Color(1,.74f,.38f));
        }
        Vector3 booth = floor+CitySpot(TrackX(0),HubC+10,1.3f);
        RacePart("raceDark",floor,TrackX(0),HubC+10,.65f,6,1.3f,4);
        DrawLiveCar("hostCar",booth,90,1,9810,floor+bikeAt,
            mild || raceState!=Heat.Racing ? 0 : .15f*Abs(Sin(clock*6)));
        if (RaceFeed)
        {
            Vector3 screen = floor+CitySpot(TrackX(0),HubC,11);
            for (int side=-1;side<=1;side+=2)
                PrintQuad(liveFeed.image,screen+Vector3.right*.1f*side,Quaternion.Euler(0,-90*side,0),22*CityScale,15*CityScale);
        }
        for (int i=0;i<Whole(cfg.raceVendors);i++)
        {
            float angle = 20 + i*82 + Mathf.PingPong(clock*(mild ? .8f : 2),65);
            Vector2 stop = TrackPoint(angle, 44.65f);
            Vector3 at = floor+CitySpot(stop.x,stop.y,1.1f);
            if (!InView(at.x,at.z,4)) continue;
            Matrix4x4 seller = DrawLiveCar("hostCar",at,TrackYaw(angle,44.65f),1,9800+i,floor+bikeAt,0,0,.65f*CityScale);
            for (int j=-1;j<=1;j++)
                Piece("erFuelCup",seller*Matrix4x4.Translate(new Vector3(j*.38f,1.2f,1.05f)));
        }
        // Fahrzeuge sitzen auf den fünf Terrassen. Nur nahe Gäste bewegen ihre Augen.
        for(int i=0;i<48*Whole(cfg.standRows);i++)
        {
            int row=i/48;
            float angle=12+336*(i%48)/47f;
            float height=(2.2f+row*3.1f)*cfg.standRise;
            if ((row & 1)==1) angle+=3;
            Vector2 seat=TrackPoint(angle,46.575f+row*2.35f);
            Vector3 at=floor+CitySpot(seat.x,seat.y,height);
            if(!InView(at.x,at.z,4) || CityFade(Dist(at.x-cx,at.z-cz), cfg.guestReach)<=0) continue;
            string car=i%5==1?"ladyBelle":RichCars[i%3];
            float excitement = raceCeremony>=0 || bikeAir ? 1 : arenaCheer;
            float hop = mild ? 0 : Max(0,Sin(clock*3+i*.72f))*(.07f+.5f*excitement*cfg.crowdEnergy);
            vehicleReach = cfg.guestReach;
            if (i%5==0)
                ExtraPiece(i%2==0?"fanPennant":"fanPlacard",at+Vector3.up*(2.5f*cfg.vehicleScale+hop),
                    Quaternion.Euler(0,-90-angle,mild ? 0 : 14*Sin(clock*4+i)),Vector3.one*cfg.vehicleScale);
            if((at-viewCamera.transform.position).sqrMagnitude<900)
                DrawLiveCar(car,at,-90-angle,1,9200+i,floor+bikeAt,hop,0,cfg.vehicleScale);
            else CityPiece(meshes.ContainsKey(CarNames(car).far)?CarNames(car).far:car,floor,seat.x,seat.y,height+hop,-90-angle,cfg.vehicleScale/CityScale);
            vehicleReach = 0;
        }
        RacePart("raceDark",floor,x0+46,HubC,-.09f,6,.16f,10);
        RacePart("raceGold",floor,x0+46,HubC,cfg.gateHeight*.5f,1,cfg.gateHeight,10);
        DrawLiveCar("policeVan",floor+CitySpot(x0+48,HubC+4),90,1,8500,floor+bikeAt);
        if (raceCeremony>=0) return;
        CityPiece("raceBox",floor,TrackX(GridLane),HubC,0,0);
        bool active = Staged || raceState == Heat.Racing;
        int n = active ? raceCount : Whole(cfg.raceCars);
        for (int i=0;i<n;i++)
        {
            float angle = active ? rivalAngle[i] : -5;
            Vector2 pos = TrackPoint(angle,active ? rivalLane[i] : 29+i*3.2f);
            float spin = active ? rivalSpin[i] : 0;
            DrawLiveCar(RichCars[i%3],floor+CitySpot(pos.x,pos.y),TrackYaw(angle,active ? rivalLane[i] : 29+i*3.2f)+360*spin,1,8510+i,floor+bikeAt,
                Sin(spin*Mathf.PI),0,0,spin*23);
            RacePart("raceWhite",floor,TrackX(29+i*3.2f),HubC-6,.04f,2.7f,.04f,.3f);
        }
        for (int i=0;i<6;i++)
        {
            Vector2 p = TrackPoint(30+60*i,28);
            RacePart("raceMud",floor,p.x,p.y,0,6,1,4,TrackYaw(30+60*i,28));
        }
        if (mudTimer > .5f && raceState == Heat.Racing)
            for(int i=0;i<14;i++)
                ExtraPiece("raceBrown",floor+bikeAt+new Vector3(Sin(i*5),Sin(6*(1-mudTimer)),Cos(i*5))*2*(1-mudTimer),Quaternion.identity,Vector3.one*.13f);
        for(int i=0;i<Whole(cfg.raceDrones);i++)
        {
            float lead = raceState == Heat.Racing ? raceDegrees : 0;
            Vector2 point = TrackPoint(lead + 12 + i*23, 31+i*2);
            Vector3 at = floor + CitySpot(point.x,point.y,6+i);
            ExtraPiece("goldDrone",at,Quaternion.LookRotation(floor+bikeAt-at),Vector3.one*CityScale);
        }
        RacePart("raceDark",floor,TrackX(29),HubC,5.6f,.3f,1.4f,.3f);
        for (int i=0;i<3;i++)
            RacePart(!Staged ? "raceMint" : i<startSignal ? "raceRed":"raceDark",floor,TrackX(24+i),HubC,4,.8f,.8f,.8f);
        if (raceState == Heat.Racing && raceTime < cfg.raceFlare)
        {
            Vector3 at = floor+CitySpot(TrackX(29),HubC,6+raceTime*10);
            DrawGlow(at,3,flashes ? cfg.raceFlash : .15f,Color.yellow);
            ExtraPiece("raceGold",at,Quaternion.identity,Vector3.one*.4f);
        }
    }
}
