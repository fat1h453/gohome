using System.Collections.Generic;
using UnityEngine;

// Das verrostete Motorrad auf dem Schrottplatz. Alle Motoren stehen still, nur dieses versucht es immer wieder. Schläge
// helfen, bald schlägt der Inuit mit, und gemeinsam springt der Motor an. Das Motorrad driftet seitlich heran, Figur und
// Inuit springen auf, der Abschleppwagen reißt Motorhauben ab und baut eine Rampe, und über den Zaun geht es auf den
// Highway bis in die Großstadt. Lage relativ zu CarFloor, Regler: Debug-Seiten "Yard Bike" und "Highway".
public sealed partial class Fernlicht
{
    enum Bike
    {
        Rusty, // würgt beim Starten ab
        Drifting, // Motor läuft, es driftet zur Figur
        Offer, // Sitz frei, wartet auf den Sprung
        Seated, // Figur sitzt, der Inuit springt nach
        Building, // Rampe aus Motorhauben
        Ride, // Anfahrt und Rampe
        Jump, // Flug über den Zaun
        Highway,
        City, // Fortsetzung folgt
        Done, // zurück auf dem Platz, die Rampe steht
    }

    const int Hoods = 6;

    Bike bike;
    float bikeClock, // Zeit im Zustand
        bikeTry, // Zeit im Startversuch
        bikeShake, // Ruck nach einem Schlag
        bikeSpeed,
        bikeTurn, // Grad
        bikePitch, // Grad, Bug hoch
        friendStrike, // Schlag des Inuit, 0 bis 1
        friendHitAge = 99, // Sekunden seit seinem letzten Schlag
        friendSeat; // Sitzhaltung des Inuit auf dem Motorrad
    int bikeHits;
    float bikeLaunch; // Tempo an der Rampenkante beim Abflug
    // Fahrverhalten: Gasannahme, Lenkeinschlag, Schräglage (Grad, rechts positiv), Nick- und Federweg samt Tempo
    float bikeGas,
        bikeSteerNow,
        bikeLean,
        bikeDip,
        bikeDipSpeed,
        bikeSag,
        bikeSagSpeed,
        bikeLaunchX;
    bool bikeDriven; // die Figur fährt selbst, nachdem der Motor sie zum Anlauf gebracht hat
    // Stützautos: je zwei Hauben ein Auto, das freiwillig unter die Rampe fährt
    const int SupportCars = Hoods / 2;
    readonly Vector3[] supportAt = new Vector3[SupportCars];
    readonly float[] supportTurn = new float[SupportCars], supportLift = new float[SupportCars];
    readonly string[] supportModel = new string[SupportCars];
    int supportCount;
    // Spenderautos der Hauben, Platz und Modell, damit ihr Motorraum nach dem Abriss offen gezeichnet wird
    readonly Vector3[] donorAt = new Vector3[Hoods];
    readonly string[] donorModel = new string[Hoods];
    Vector3 bikeAt,
        bikeFrom,
        friendFrom;
    readonly Vector3[] hoodFrom = new Vector3[Hoods];

    /// <summary>Die Figur sitzt auf dem Motorrad und steuert nicht selbst.</summary>
    bool OnBikeSeat => bike >= Bike.Seated && bike <= Bike.City;
    bool BikeCheers => bike > Bike.Rusty;
    bool RampBuilt => bike >= Bike.Ride;

    Vector3 BikeHome => new Vector3(cfg.bikeSpotX, 0, cfg.bikeSpotZ);
    float RampStart => YardNorth - cfg.rampGap - cfg.rampLong;
    float RampLip => RampStart + cfg.rampLong;
    float LandZ => YardNorth + cfg.bikeJumpFar;
    float CityZ => LandZ + cfg.highwayLong;

    void ResetBike()
    {
        bike = Bike.Rusty;
        bikeClock = bikeTry = bikeShake = bikeSpeed = bikePitch = friendStrike = friendSeat = 0;
        bikeHits = 0;
        bikeLaunch = 0;
        bikeGas = bikeSteerNow = bikeLean = bikeDip = bikeDipSpeed = bikeSag = bikeSagSpeed = bikeLaunchX = 0;
        bikeDriven = false;
        supportCount = 0;
        friendHitAge = 99;
        bikeAt = BikeHome;
        bikeTurn = cfg.bikeSpotTurn;
    }

    void BikeStage(Bike next)
    {
        bike = next;
        bikeClock = 0;
    }

    /// <summary>Höhe der Rampe über dem Platz an der Stelle z.</summary>
    float RampHeight(float z) => cfg.rampHigh * Sat((z - RampStart) / cfg.rampLong);

    /// <summary>Höhe des Flugs über dem Zaun, k läuft von 0 (Rampenkante) bis 1 (Landung).</summary>
    float JumpHeight(float k) => cfg.rampHigh * (1 - k) + cfg.bikeJumpUp * 4 * k * (1 - k);

    void BikeSound(string id, float volume) => SoundAt(id, volume * cfg.bikeVolume, CarFloor.x + bikeAt.x, CarFloor.y + 1, CarFloor.z + bikeAt.z);

    void BikeSmoke(string id, int count, float size)
    {
        Vector3 tail = CarFloor + bikeAt - Quaternion.Euler(0, bikeTurn, 0) * new Vector3(0, -.45f, .9f);
        Burst(tail.x, tail.y, tail.z, id, count, size);
    }

    /// <summary>Faustschlag der Figur auf dem Autoplaneten.</summary>
    void PunchBike()
    {
        if (bike != Bike.Rusty)
            return;
        Vector3 to = CarFloor + bikeAt - HeroPoint;
        float away = Dist(to.x, to.z);
        if (away > cfg.bikeReach || (to.x * Sin(dir) + to.z * Cos(dir)) / Max(.05f, away) < .2f)
            return;
        bikeHits++;
        bikeShake = 1;
        BikeSound("knock", 1);
        BikeSmoke("coal", 6, .09f);
        // Erst das Teamwork bringt den Motor in Gang
        if (bikeHits >= Whole(cfg.bikeHits) && friendHitAge <= cfg.bikeTeamWindow)
            StartBike();
    }

    void StartBike()
    {
        BikeStage(Bike.Drifting);
        bikeFrom = bikeAt;
        BikeSound("craneMotor", 1);
        BikeSound("jet", .5f);
        BikeSmoke("ember", 16, .09f);
        shake = Max(shake, .2f);
    }

    /// <summary>Ein Schritt des Motorrads, läuft nur auf dem Schrottplatz.</summary>
    void TickBike(float dt)
    {
        bikeClock += dt;
        friendHitAge += dt;
        bikeShake = Max(0, bikeShake - dt * 3);
        friendStrike = Max(0, friendStrike - dt * 4);
        Vector3 me = HeroPoint - CarFloor;
        float speedBefore = bikeSpeed,
            turnBefore = bikeTurn;
        switch (bike)
        {
            case Bike.Rusty:
                TickStall(dt);
                break;
            case Bike.Drifting:
                TickDrift(me, dt);
                break;
            case Bike.Offer:
                bikeTry += dt;
                if (bikeTry > 1.1f)
                {
                    bikeTry = 0;
                    BikeSound("craneMotor", .35f);
                    BikeSmoke("coal", 2, .06f);
                }
                Vector3 gap = bikeAt - me;
                // Sprung auf den Sitz: nah genug, in der Luft und schon wieder auf dem Weg nach unten
                if (Dist(gap.x, gap.z) < cfg.bikeSeatReach && !grounded && v <= 0)
                    MountBike();
                else if (Dist(gap.x, gap.z) > 8)
                {
                    BikeStage(Bike.Drifting);
                    bikeFrom = bikeAt;
                }
                break;
            case Bike.Seated:
                TickSeated(dt);
                break;
            case Bike.Building:
                TickBuild();
                break;
            case Bike.Ride:
                TickRideBike(dt);
                break;
            case Bike.Jump:
                TickJump(dt);
                break;
            case Bike.Highway:
                TickHighway(dt);
                break;
            case Bike.City:
                // Ausrollen und vor dem Tor stehen bleiben, damit die ganze Stadt zu sehen ist
                bikeSpeed = Max(0, bikeSpeed - dt * cfg.highwayPace * cfg.highwayPace / (2 * cfg.cityRoll));
                bikeAt.z = Min(CityZ - 4, bikeAt.z + bikeSpeed * dt);
                if (
                    bikeClock > 2
                    && (Input.anyKeyDown || Down(PadA) || Down(PadB) || Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                )
                    LeaveCity();
                break;
        }
        TickBikeSprings(speedBefore, turnBefore, dt);
        if (OnBikeSeat)
            SitOnBike();
    }

    /// <summary>
    /// Schräglage und Federung: In der Kurve legt sich das Motorrad so weit hinein, wie Tempo und Lenkradius es
    /// verlangen. Beim Gasgeben hebt sich der Bug, beim Bremsen taucht er ein, nach der Landung federt es nach.
    /// </summary>
    void TickBikeSprings(float speedBefore, float turnBefore, float dt)
    {
        if (dt <= 0)
            return;
        bool rolling = bike == Bike.Ride || bike == Bike.Highway || bike == Bike.City;
        float yawRate = Mathf.DeltaAngle(turnBefore, bikeTurn) * Mathf.Deg2Rad / dt,
            lean = rolling
                ? Mathf.Clamp(Mathf.Atan(bikeSpeed * yawRate / 9.8f) * Mathf.Rad2Deg * cfg.bikeLeanGain, -cfg.bikeLeanMax, cfg.bikeLeanMax)
                : 0,
            accel = rolling ? Mathf.Clamp((bikeSpeed - speedBefore) / dt, -20, 20) : 0;
        bikeLean = Lerp(bikeLean, lean, Ease(cfg.bikeLeanRate, dt));
        float dipGoal = accel * cfg.bikeSquat;
        // Vollgas aus dem Stand hebt das Vorderrad
        if (bike == Bike.Ride && bikeDriven && bikeAt.z < RampStart)
            dipGoal += cfg.bikeWheelie * Sat(accel / Max(1, cfg.bikePull) * 1.3f) * Sat(1 - bikeSpeed / 9);
        bikeDipSpeed += ((dipGoal - bikeDip) * cfg.bikeSpring - bikeDipSpeed * cfg.bikeDamping) * dt;
        bikeDip += bikeDipSpeed * dt;
        bikeSagSpeed += (-bikeSag * cfg.bikeSpring - bikeSagSpeed * cfg.bikeDamping) * dt;
        bikeSag += bikeSagSpeed * dt;
    }

    /// <summary>Motorkraft: voll bis zum Drehmomentende, darüber begrenzt die Leistung, dazu Luft- und Rollwiderstand.</summary>
    float BikeDrive(float gas, float brake, float dt)
    {
        bikeGas = Lerp(bikeGas, gas, Ease(cfg.bikeThrottleRate, dt));
        float torque = Min(1, cfg.bikePowerFrom / Max(1, Abs(bikeSpeed))),
            sign = Abs(bikeSpeed) < .05f ? 0 : Mathf.Sign(bikeSpeed);
        return bikeGas * cfg.bikePull * torque
            - brake * cfg.bikeBrake * (bikeSpeed > 0 ? 1 : .3f)
            - sign * (cfg.bikeRoll + cfg.bikeDrag * bikeSpeed * bikeSpeed);
    }

    /// <summary>
    /// Lenken wie ein Zweirad: Der Einschlag folgt dem Stick verzögert und wird mit dem Tempo kleiner, die Drehrate ergibt
    /// sich aus Radstand und Einschlag und ist durch die Haftung begrenzt. assist richtet zur Mitte der Spur aus.
    /// </summary>
    void BikeSteering(float input, float assist, float steer, float dt)
    {
        bikeSteerNow = Lerp(bikeSteerNow, Mathf.Clamp(input, -1, 1), Ease(cfg.bikeSteerRate, dt));
        float speed = Abs(bikeSpeed),
            angle = bikeSteerNow * steer * Mathf.Deg2Rad / (1 + speed / 8),
            rate = bikeSpeed / Max(.3f, cfg.bikeWheelbase) * Mathf.Tan(angle),
            grip = cfg.bikeGrip * 9.8f / Max(1, speed);
        rate = Mathf.Clamp(rate, -grip, grip);
        float heading = bikeTurn + rate * Mathf.Rad2Deg * dt,
            // Ohne Lenken richtet sich das Motorrad selbst auf und zieht zur Spurmitte zurück
            home = Mathf.Atan2(cfg.bikeSpotX - bikeAt.x, 7) * Mathf.Rad2Deg * assist;
        float keep = assist * (1 - Abs(bikeSteerNow)) * cfg.bikeSelfRight * Sat(speed / 4);
        heading = Mathf.LerpAngle(heading, home, Ease(keep, dt));
        bikeTurn = Mathf.Clamp(Mathf.DeltaAngle(0, heading), -35, 35);
    }

    /// <summary>Bewegt das Motorrad in Fahrtrichtung und hält es zwischen den Spurrändern.</summary>
    void BikeRollOn(float width, float dt)
    {
        float a = bikeTurn * Mathf.Deg2Rad;
        bikeAt.x += Sin(a) * bikeSpeed * dt;
        bikeAt.z += Cos(a) * bikeSpeed * dt;
        float left = cfg.bikeSpotX - width,
            right = cfg.bikeSpotX + width;
        if (bikeAt.x < left || bikeAt.x > right)
        {
            // Am Rand streift es entlang und richtet sich wieder parallel aus
            bikeAt.x = Mathf.Clamp(bikeAt.x, left, right);
            bikeTurn = Mathf.LerpAngle(bikeTurn, 0, Ease(10, dt));
        }
    }

    /// <summary>Anlassen, husten, abwürgen.</summary>
    void TickStall(float dt)
    {
        float before = bikeTry,
            span = Max(1.5f, cfg.bikeTry);
        bikeTry = Mathf.Repeat(bikeTry + dt, span);
        float far = Dist(x - CarFloor.x - bikeAt.x, z - CarFloor.z - bikeAt.z);
        if (far > 30)
            return;
        if (bikeTry < before)
            BikeSound("craneMotor", .45f);
        if (before < span * .45f && bikeTry >= span * .45f)
        {
            BikeSound("botServo", .8f);
            BikeSmoke("coal", 8, .1f);
        }
        // Nach ein paar Schlägen kommt der Inuit dazu und haut im Takt mit
        if (bikeHits >= Whole(cfg.bikeFriendAt) && Dist(friendAt.x - CarFloor.x - bikeAt.x, friendAt.z - CarFloor.z - bikeAt.z) < 1.7f)
        {
            if (friendHitAge >= cfg.bikeFriendBeat)
            {
                friendHitAge = 0;
                friendStrike = 1;
                bikeShake = .7f;
                BikeSound("knock", .7f);
            }
        }
    }

    /// <summary>Seitlich driftend neben die Figur, dabei quer zu ihr.</summary>
    void TickDrift(Vector3 me, float dt)
    {
        float k = Smooth01(Sat(bikeClock / Max(.2f, cfg.bikeDriftTime)));
        Vector3 away = bikeFrom - me;
        away.y = 0;
        away = away.sqrMagnitude < .01f ? Vector3.right : away.normalized;
        Vector3 side = new Vector3(-away.z, 0, away.x),
            goal = me + away * 1.3f;
        goal.y = 0;
        goal.x = Mathf.Clamp(goal.x, YardWest + 2, BorderX - 2);
        goal.z = Mathf.Clamp(goal.z, YardSouth + 2, YardNorth - 2);
        Vector3 before = bikeAt;
        bikeAt = Vector3.Lerp(bikeFrom, goal, k) + side * (cfg.bikeDriftWide * Sin(k * 3.141593f));
        float face = Atan2(side.x, side.z) * Mathf.Rad2Deg;
        bikeTurn = Mathf.LerpAngle(bikeTurn, face, Sat(dt * 5));
        if (Whole(bikeClock * 12) != Whole((bikeClock - dt) * 12) && (bikeAt - before).sqrMagnitude > .0001f)
            BikeSmoke("coal", 3, .08f);
        if (k >= 1)
        {
            BikeStage(Bike.Offer);
            bikeTry = 0;
        }
    }

    void MountBike()
    {
        BikeStage(Bike.Seated);
        friendFrom = friendAt - CarFloor;
        portrait = false;
        sliding = 0;
        BikeSound("magnetClang", .5f);
        ResetBoost();
        SitOnBike();
    }

    Vector3 SeatSpot(float along, float high) =>
        CarFloor + bikeAt + Vector3.down * bikeSag + Quaternion.Euler(-bikePitch - bikeDip, bikeTurn, -bikeLean) * new Vector3(0, high, along) * cfg.vehicleScale;

    void SitOnBike()
    {
        Vector3 seat = SeatSpot(cfg.bikeSeatFront, cfg.bikeSeatHigh);
        (x, y, z) = (seat.x, seat.y, seat.z);
        dir = bikeTurn * Mathf.Deg2Rad;
        u = v = w = walkRate = 0;
        grounded = true;
        ascent = hopping = false;
        if (bike > Bike.Seated)
        {
            Vector3 back = SeatSpot(cfg.bikeSeatBack, cfg.bikeSeatHigh);
            friendAt = back - Vector3.up * .53f;
            friendDir = dir;
            friendSeat = 1;
        }
    }

    void TickSeated(float dt)
    {
        float k = Sat((bikeClock - cfg.bikeFriendWait) / .8f);
        if (k <= 0)
            return;
        Vector3 back = SeatSpot(cfg.bikeSeatBack, cfg.bikeSeatHigh) - Vector3.up * .53f,
            from = CarFloor + friendFrom;
        friendAt = Vector3.Lerp(from, back, k) + Vector3.up * (1.6f * Sin(k * 3.141593f));
        friendDir = bikeTurn * Mathf.Deg2Rad;
        friendSeat = k;
        friendPace = 0;
        if (k >= 1)
        {
            BikeSound("magnetClang", .5f);
            BikeStage(Bike.Building);
            PickHoods();
        }
    }

    /// <summary>Von diesen Fahrzeugen reißt der Haken die Hauben; die nächsten Autos fahren als Stützen unter die Rampe.</summary>
    void PickHoods()
    {
        var donors = new List<Parked>();
        foreach (Parked p in parked)
            if (p.crowd != Crowd.Rich && p.model != "motorBike" && p.model != "rideToy")
                donors.Add(p);
        for (int n = 0; n < Hoods; n++)
        {
            if (n < donors.Count)
            {
                Parked p = donors[n];
                hoodFrom[n] = p.at + Quaternion.Euler(0, p.turn, 0) * new Vector3(0, .95f, 1.1f) * cfg.vehicleScale;
                donorAt[n] = p.at;
                donorModel[n] = p.model;
            }
            else
            {
                hoodFrom[n] = new Vector3(cfg.bikeSpotX - 8 - n, .9f, cfg.bikeSpotZ);
                donorModel[n] = null;
            }
        }
        supportCount = 0;
        for (int j = 0; j < SupportCars && Hoods + j < donors.Count; j++)
        {
            Parked s = donors[Hoods + j];
            if (s.model == "bigRig" || !meshes.ContainsKey(s.model))
                continue;
            supportAt[supportCount] = s.at;
            supportTurn[supportCount] = s.turn;
            supportModel[supportCount] = s.model;
            supportLift[supportCount] = s.crowd == Crowd.Beggar ? 0 : cfg.carSetY;
            supportCount++;
        }
    }

    /// <summary>Das Modell eines Spenderautos: Ohne Haube, sobald der Haken sie abgerissen hat (Variante "...NoHood").</summary>
    string HoodlessModel(Parked p)
    {
        if (!InYard || bike < Bike.Building)
            return p.model;
        for (int i = 0; i < Hoods; i++)
        {
            if (donorModel[i] != p.model || donorAt[i] != p.at)
                continue;
            bool gone = RampBuilt || bikeClock > (i + 1) * Max(.2f, cfg.hoodTime);
            string variant = p.model + "NoHood";
            return gone && meshes.ContainsKey(variant) ? variant : p.model;
        }
        return p.model;
    }

    /// <summary>Dieses Auto ist gerade eine Stütze und wird nicht mehr am alten Platz gezeichnet.</summary>
    bool SupportsRamp(Parked p)
    {
        if (!InYard || bike < Bike.Building)
            return false;
        for (int j = 0; j < supportCount; j++)
            if (supportModel[j] == p.model && supportAt[j] == p.at)
                return true;
        return false;
    }

    /// <summary>Stützen: Jedes Auto fährt nach dem Abreißen seiner Hauben unter die Rampe und streckt sich bis zum Rampenbauch.</summary>
    void DrawSupports(Vector3 floor)
    {
        float each = Max(.2f, cfg.hoodTime);
        for (int j = 0; j < supportCount; j++)
        {
            if (!meshes.TryGetValue(supportModel[j], out Mesh mesh))
                continue;
            float along = (2 * j + 1f) / Hoods,
                k = RampBuilt ? 1 : Sat((bikeClock - (2 * j + 1) * each) / Max(.3f, cfg.supportTime)),
                s = Smooth01(k),
                slotHigh = cfg.rampHigh * along - .06f,
                full = Max(.1f, mesh.bounds.size.y * cfg.vehicleScale),
                squash = Max(.15f, slotHigh / full);
            Vector3 goal = new Vector3(cfg.bikeSpotX, 0, RampStart + cfg.rampLong * along),
                at = Vector3.Lerp(supportAt[j] + Vector3.up * supportLift[j], goal, s);
            float turn = Mathf.LerpAngle(supportTurn[j], 0, s),
                sy = Mathf.Lerp(1, squash, s);
            ExtraPiece(supportModel[j], floor + at, Quaternion.Euler(0, turn, 0), new Vector3(cfg.vehicleScale, cfg.vehicleScale * sy, cfg.vehicleScale));
        }
    }

    void TickBuild()
    {
        float each = Max(.2f, cfg.hoodTime),
            before = bikeClock - Time.fixedDeltaTime;
        for (int i = 0; i < Hoods; i++)
        {
            if (bikeClock >= i * each && (before < i * each || bikeClock <= Time.fixedDeltaTime))
                SoundAt("doorRip", .8f * cfg.bikeVolume, CarFloor.x + hoodFrom[i].x, CarFloor.y + 1, CarFloor.z + hoodFrom[i].z);
            if (bikeClock >= (i + 1) * each && before < (i + 1) * each)
                BikeSound("magnetClang", .7f);
        }
        if (bikeClock < Hoods * each + .6f)
            return;
        BikeStage(Bike.Ride);
        bikeSpeed = 2;
        BikeSound("jet", .6f);
    }

    /// <summary>Lage der Haube i: erst am Fahrzeug, dann im Bogen an ihren Platz in der Rampe.</summary>
    (Vector3 at, Quaternion turn, bool loose) HoodPose(int i)
    {
        float k = RampBuilt ? 1 : Sat((bikeClock - i * Max(.2f, cfg.hoodTime)) / Max(.2f, cfg.hoodTime)),
            along = (i + .5f) / Hoods,
            slope = Mathf.Atan2(cfg.rampHigh, cfg.rampLong) * Mathf.Rad2Deg;
        var slot = new Vector3(cfg.bikeSpotX, cfg.rampHigh * along - .06f, RampStart + cfg.rampLong * along);
        Vector3 at = Vector3.Lerp(hoodFrom[i], slot, Smooth01(k)) + Vector3.up * (3 * Sin(k * 3.141593f));
        return (at, Quaternion.Euler(-slope * k, (mild ? 0 : 360 * Smooth01(k)), 0), k > 0 && k < 1);
    }

    /// <summary>Neigungswinkel der Rampe, Sinus und Kosinus.</summary>
    float RampSin => cfg.rampHigh / Mathf.Sqrt(cfg.rampHigh * cfg.rampHigh + cfg.rampLong * cfg.rampLong);
    float RampCos => cfg.rampLong / Mathf.Sqrt(cfg.rampHigh * cfg.rampHigh + cfg.rampLong * cfg.rampLong);

    /// <summary>
    /// Fliegt das Motorrad mit Tempo v von der Rampenkante ab, kommt es über den Zaun und landet dahinter?
    /// Ballistisch: Anfangshöhe rampHigh, Geschwindigkeit entlang der Rampe, Schwerkraft 9,8 m/s².
    /// </summary>
    bool ClearsFence(float v)
    {
        float vx = v * Cos(cfg.bikeLaunch * Mathf.Deg2Rad),
            vy = v * Sin(cfg.bikeLaunch * Mathf.Deg2Rad);
        if (vx <= .1f)
            return false;
        float tFence = cfg.rampGap / vx,
            yFence = cfg.rampHigh + vy * tFence - 4.9f * tFence * tFence,
            top = meshes["scrapFence"].bounds.max.y * cfg.fenceHigh;
        if (yFence <= top + .3f)
            return false;
        // Landung: die Flugbahn trifft den Boden hinter dem Zaun
        float tLand = (vy + Mathf.Sqrt(vy * vy + 19.6f * cfg.rampHigh)) / 9.8f;
        return vx * tLand > cfg.rampGap + 1.5f;
    }

    /// <summary>
    /// Die Figur fährt: Gas und Bremse auf dem Platz, Lenkung mit dem Stick. Die Rampe bremst mit der Hangabtriebskraft.
    /// Reicht das Tempo nicht über die Kante, rollt das Motorrad zurück. Ein Stück vor dem Anlauf übernimmt der Motor.
    /// </summary>
    void TickRideBike(float dt)
    {
        var start = new Vector3(cfg.bikeSpotX, 0, RampStart - 4);
        if (!bikeDriven)
        {
            // Erst fährt der Motor selbst zum Anlauf
            bikeSpeed = Min(cfg.bikeSpeed, bikeSpeed + cfg.bikePull * dt);
            var approach = new Vector3(bikeAt.x, 0, bikeAt.z);
            Vector3 way = start - approach;
            float left = way.magnitude,
                step = Min(left, Min(bikeSpeed, 6) * dt);
            if (left > .001f)
            {
                approach += way * (step / left);
                bikeTurn = Mathf.LerpAngle(bikeTurn, Atan2(way.x, way.z) * Mathf.Rad2Deg, Sat(dt * 10));
            }
            bikeAt = new Vector3(approach.x, 0, approach.z);
            bikePitch = 0;
            if (left < .05f)
            {
                bikeDriven = true;
                bikeSpeed = 0;
                bikeTurn = 0;
            }
            return;
        }
        bool onRamp = bikeAt.z >= RampStart;
        float accel = BikeDrive(Sat(throttle), Sat(-throttle), dt);
        if (onRamp)
            accel -= 9.8f * RampSin;
        if (Abs(bikeSpeed) < .05f && Abs(accel) <= cfg.bikeRoll)
            bikeSpeed = 0;
        else
            bikeSpeed += accel * dt;
        bikeSpeed = Mathf.Clamp(bikeSpeed, -cfg.bikeReverse, cfg.bikeSpeed);
        // Auf der Rampe und kurz davor hilft die Ausrichtung, damit der Sprung gerade wird
        float lined = Sat((bikeAt.z - (RampStart - 2)) / 2);
        BikeSteering(rudder, Lerp(.5f, cfg.bikeRampAssist, lined), cfg.bikeLock * (1 - .6f * lined), dt);
        BikeRollOn(Lerp(2.5f, .8f, lined), dt);
        if (bikeAt.z < start.z)
        {
            bikeAt.z = start.z;
            bikeSpeed = Max(0, bikeSpeed);
        }
        onRamp = bikeAt.z >= RampStart;
        bikeAt.y = onRamp ? RampHeight(bikeAt.z) : 0;
        bikePitch = Mathf.MoveTowards(bikePitch, onRamp ? Mathf.Atan2(cfg.rampHigh, cfg.rampLong) * Mathf.Rad2Deg : 0, dt * 110);
        if (Whole(bikeClock * 10) != Whole((bikeClock - dt) * 10))
            BikeSmoke("coal", 2, .07f);
        if (bikeAt.z >= RampLip - .01f)
        {
            if (ClearsFence(bikeSpeed))
            {
                // Abflug mit dem Tempo von der Kante
                bikeLaunch = bikeSpeed;
                bikeLaunchX = bikeAt.x;
                BikeStage(Bike.Jump);
                BikeSound("jet", .8f);
            }
            else
            {
                // Zu langsam für den Zaun: das Motorrad rollt zurück die Rampe hinab
                bikeAt.z = RampLip - .05f;
                bikeSpeed = -Max(.5f, bikeSpeed * .4f);
            }
        }
    }

    /// <summary>Der Flug über den Zaun ist ballistisch: Die Bahn folgt aus dem Tempo an der Rampenkante.</summary>
    void TickJump(float dt)
    {
        float vx = bikeLaunch * Cos(cfg.bikeLaunch * Mathf.Deg2Rad),
            vy = bikeLaunch * Sin(cfg.bikeLaunch * Mathf.Deg2Rad),
            t = bikeClock,
            y = cfg.rampHigh + vy * t - 4.9f * t * t;
        bikeAt = new Vector3(Lerp(bikeLaunchX, cfg.bikeSpotX, Smooth01(Sat(t * 1.5f))), Max(0, y), RampLip + vx * t);
        // In der Luft folgt der Bug der Flugbahn nur träge, mit Gas hebt, mit der Bremse senkt man ihn
        float path = Mathf.Atan2(vy - 9.8f * t, Max(.1f, vx)) * Mathf.Rad2Deg;
        bikePitch = Mathf.MoveTowards(bikePitch, path, cfg.bikeAirRate * dt) + Mathf.Clamp(throttle, -1, 1) * cfg.bikeAirControl * dt;
        bikeTurn = Mathf.LerpAngle(bikeTurn, 0, Ease(3, dt));
        if (y <= 0)
        {
            // Die Landung hinter dem Zaun bleibt auf der Spur, das Tempo geht in den Highway über
            // Harte Landung: Die Federn tauchen tief ein, das Vorderrad schlägt nach, etwas Tempo geht verloren
            bikeSagSpeed = (9.8f * t - vy) * cfg.bikeLandSag;
            bikeDipSpeed = -(9.8f * t - vy) * cfg.bikeLandSag * 40;
            BikeStage(Bike.Highway);
            bikeSpeed = vx * .93f;
            bikeGas = 0;
            bikeAt.y = 0;
            bikePitch = 0;
            shake = Max(shake, .3f);
            BikeSound("magnetClang", 1);
            BikeSmoke("ember", 20, .1f);
        }
    }

    /// <summary>Geradeaus auf dem Highway, mit dem linken Stick darf man die Spur wechseln, muss aber nicht.</summary>
    void TickHighway(float dt)
    {
        // Gas und Bremse der Figur. Ohne Gas rollt es nur langsam weiter, damit man die Stadt erreicht.
        float gas = Sat(throttle),
            brake = Sat(-throttle);
        bikeSpeed = Mathf.Clamp(bikeSpeed + BikeDrive(gas, brake, dt) * dt, cfg.highwayCreep, cfg.highwayPace);
        // Nach der Landung geht die Schrägstellung der Nase zurück
        bikePitch = Mathf.MoveTowards(bikePitch, 0, dt * 160);
        // Stick, A/D oder Touch; die Kamera blickt fest nach vorne
        BikeSteering(rudder, 1, cfg.highwayLock, dt);
        BikeRollOn(3.6f, dt);
        if (Whole(bikeClock) != Whole(bikeClock - dt))
            BikeSound("craneMotor", .5f);
        if (bikeAt.z >= CityZ - cfg.cityStop - cfg.cityRoll)
            BikeStage(Bike.City);
    }

    /// <summary>Zurück auf den Platz. Die Rampe bleibt stehen, das Motorrad wartet.</summary>
    void LeaveCity()
    {
        BikeStage(Bike.Done);
        bikeAt = BikeHome;
        bikeTurn = cfg.bikeSpotTurn;
        bikePitch = bikeSpeed = friendSeat = 0;
        bikeGas = bikeSteerNow = bikeLean = bikeDip = bikeDipSpeed = bikeSag = bikeSagSpeed = 0;
        Vector3 floor = CarFloor;
        (x, y, z) = (floor.x + bikeAt.x + 2.5f, floor.y, floor.z + bikeAt.z - 2);
        friendAt = new Vector3(x + 1.2f, floor.y, z - .8f);
        friendTrail.Clear();
        yaw = dir = 0;
        pitch = .12f;
        grounded = true;
        ResetBoost();
    }

    /// <summary>Der Inuit läuft ans Motorrad, statt der Figur zu folgen. Liefert false, wenn er frei ist.</summary>
    bool BikeHoldsFriend(float dt)
    {
        if (OnBikeSeat)
            return true;
        if (bike != Bike.Rusty || bikeHits < Whole(cfg.bikeFriendAt))
            return false;
        Vector3 spot = CarFloor + bikeAt,
            from = spot - HeroPoint;
        from.y = 0;
        // Gegenüber der Figur, damit beide draufhauen können
        Vector3 goal = spot + (from.sqrMagnitude < .01f ? Vector3.right : from.normalized) * 1.15f;
        float left = Dist(goal.x - friendAt.x, goal.z - friendAt.z),
            speed = cfg.friendRun,
            step = Min(left, speed * dt);
        friendWalks = left > .08f;
        if (friendWalks)
            friendAt += new Vector3(goal.x - friendAt.x, 0, goal.z - friendAt.z) * (step / left);
        float face = friendWalks ? Atan2(goal.x - friendAt.x, goal.z - friendAt.z) : Atan2(spot.x - friendAt.x, spot.z - friendAt.z);
        friendDir += Delta(face - friendDir) * Sat(dt * 8);
        friendPace = Lerp(friendPace, friendWalks ? Sat(speed / 3.2f) : 0, dt * 9);
        friendStride += dt * (friendWalks ? GaitRate(speed) : 0);
        friendTrail.Clear();
        return true;
    }

    /// <summary>Verfolgerkamera: hinter dem Motorrad, am Ende vor dem Tor der Stadt.</summary>
    void BikeCamera()
    {
        Vector3 floor = CarFloor,
            at = floor + bikeAt;
        float behind = bike >= Bike.Ride && bike != Bike.City ? 1 : 0;
        if (bike == Bike.Building)
        {
            // Die Kamera folgt dem Haken, der die gerade abgerissene Haube zu ihrem Platz trägt
            int now = Mathf.Min(Hoods - 1, Mathf.FloorToInt(bikeClock / Max(.2f, cfg.hoodTime)));
            var (hood, _, _) = HoodPose(now);
            Vector3 hook = floor + hood + Vector3.up * .35f;
            (cx, cy, cz) = (hook.x + cfg.bikeCamera * .6f, hook.y + cfg.bikeCameraHigh, hook.z - cfg.bikeCamera);
            LookAt(hook.x, hook.y, hook.z);
            return;
        }
        float side = behind > 0 ? 0 : .7f;
        (cx, cy, cz) = (at.x + cfg.bikeCamera * side, at.y + cfg.bikeCameraHigh, at.z - cfg.bikeCamera * (1 - .5f * side));
        if (bike == Bike.City)
        {
            float k = Smooth01(Sat(bikeClock / 3));
            cy = Lerp(cy, floor.y + 8, k);
            cz -= 12 * k;
            LookAt(floor.x + cfg.bikeSpotX, floor.y + Lerp(1.5f, 13, k), floor.z + CityZ + 12);
        }
        else
            LookAt(at.x, at.y + 1.1f, at.z + 5 * behind);
        yaw = 0;
    }

    /// <summary>Motorrad, Rampe, Highway und Stadt.</summary>
    void DrawBike(Vector3 floor)
    {
        if (!InYard)
            return;
        float rattle = bike == Bike.Rusty ? (bikeTry < Max(1.5f, cfg.bikeTry) * .45f ? .35f : 0) + bikeShake : .12f;
        float jolt = mild ? 0 : rattle * Sin(clock * 47) * 2.5f;
        float seated = OnBikeSeat ? 0 : Sat(bikeShake) * .08f;
        DrawLiveCar(
            "bikeRust",
            floor + bikeAt + Vector3.up * (seated - Mathf.Clamp(bikeSag, -.15f, .25f)),
            bikeTurn + jolt,
            BikeCheers ? 1 : -1,
            91,
            OnBikeSeat ? floor + bikeAt + Quaternion.Euler(0, bikeTurn, 0) * new Vector3(0, 1, 9) : HeroPoint + Vector3.up,
            0,
            bikePitch + bikeDip + jolt,
            roll: -bikeLean
        );
        if (bike == Bike.Offer)
        {
            // Der freie Sitz leuchtet
            Vector3 seat = SeatSpot(cfg.bikeSeatFront, cfg.bikeSeatHigh + .25f);
            DrawGlow(seat, 1.1f, flashes ? .45f + .25f * Sin(clock * 5) : .5f, new Color(1, .8f, .25f));
        }
        if (bike >= Bike.Building)
            DrawRamp(floor);
        if (bike >= Bike.Ride && bike <= Bike.City)
            DrawHighway(floor);
    }

    void DrawRamp(Vector3 floor)
    {
        for (int i = 0; i < Hoods; i++)
        {
            var (at, turn, loose) = HoodPose(i);
            ExtraPiece("carHood", floor + at, turn, new Vector3(1, 1, cfg.rampLong / (Hoods * 1.5f)));
            if (loose)
                ExtraPiece("towHook", floor + at + Vector3.up * .35f, Quaternion.identity, Vector3.one);
            float high = cfg.rampHigh * (i + .5f) / Hoods - .1f;
            // Hauben ohne Stützauto stützen sich noch auf Ölfässer
            if (!loose && i / 2 >= supportCount && (RampBuilt || bikeClock > (i + 1) * Max(.2f, cfg.hoodTime)))
                for (int s = -1; s <= 1; s += 2)
                    ExtraPiece("oilDrum", floor + new Vector3(at.x + .7f * s, 0, at.z), Quaternion.identity, new Vector3(1, Max(.05f, high / .9f), 1));
        }
        DrawSupports(floor);
    }

    void DrawHighway(Vector3 floor)
    {
        float middle = cfg.bikeSpotX,
            start = YardNorth + 2,
            eye = cz - floor.z;
        int count = Mathf.CeilToInt((CityZ - start) / 12);
        // Boden unter der Mitte der Strecke
        ExtraPiece("motorLand", floor + new Vector3(middle, -.75f, .5f * (start + CityZ)), Quaternion.identity, Vector3.one);
        for (int i = 0; i < count; i++)
        {
            float z = start + 12 * i;
            if (z + 12 < eye - 12 || z > eye + cfg.highwayView)
                continue;
            string model = z > eye + cfg.carDetail ? "hwRoad~" : "hwRoad";
            // Das letzte Stück endet genau am Stadttor
            float long_ = Min(12, CityZ - z);
            ExtraPiece(model, floor + new Vector3(middle, .04f, z), Quaternion.identity, new Vector3(1, 1, long_ / 12));
            if (i % 2 == 0)
                for (int s = -1; s <= 1; s += 2)
                    ExtraPiece("hwLamp", floor + new Vector3(middle + 6.78f * s, 0, z), Quaternion.Euler(0, s > 0 ? 0 : 180, 0), Vector3.one);
        }
        var gate = floor + new Vector3(middle, 0, CityZ);
        float away = CityZ - eye;
        if (away < cfg.cityView)
        {
            // Boden unter der Stadt, sonst schwebte sie über dem Rand des Platzes
            ExtraPiece("motorLand", gate + new Vector3(0, -.7f, 25), Quaternion.identity, Vector3.one);
            ExtraPiece(away > cfg.carDetail * 2 ? "cityCore~" : "cityCore", gate, Quaternion.identity, Vector3.one * cfg.citySize);
        }
    }

    /// <summary>"Fortsetzung folgt" vor den Toren der Stadt.</summary>
    void DrawBikeOverlay()
    {
        if (bike != Bike.City || !InYard)
            return;
        float shown = Smooth01(Sat((bikeClock - .5f) / 1.2f));
        Color tone = Cream;
        tone.a = shown;
        string title = Txt("bike.more"),
            back = Txt("bike.back");
        if (!Blank(title))
            Write(Place(900, 80, 1, new Vector2(.5f, .24f)), title, 46, tone, TextAnchor.MiddleCenter);
        if (!Blank(back) && bikeClock > 2)
            Write(Place(700, 40, 1, new Vector2(.5f, .92f)), back, 20, tone, TextAnchor.MiddleCenter);
    }
}
