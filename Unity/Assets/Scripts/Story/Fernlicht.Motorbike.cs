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
        if (OnBikeSeat)
            SitOnBike();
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
        CarFloor + bikeAt + Quaternion.Euler(-bikePitch, bikeTurn, 0) * new Vector3(0, high, along) * cfg.vehicleScale;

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

    /// <summary>Von diesen Fahrzeugen reißt der Haken die Hauben.</summary>
    void PickHoods()
    {
        int n = 0;
        foreach (Parked p in parked)
        {
            if (n == Hoods)
                break;
            if (p.crowd == Crowd.Rich || p.model == "motorBike" || p.model == "rideToy")
                continue;
            hoodFrom[n++] = p.at + Quaternion.Euler(0, p.turn, 0) * new Vector3(0, .95f, 1.1f) * cfg.vehicleScale;
        }
        for (; n < Hoods; n++)
            hoodFrom[n] = new Vector3(cfg.bikeSpotX - 8 - n, .9f, cfg.bikeSpotZ);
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

    void TickRideBike(float dt)
    {
        bikeSpeed = Min(cfg.bikeSpeed, bikeSpeed + cfg.bikePull * dt);
        var start = new Vector3(cfg.bikeSpotX, 0, RampStart - 4);
        bool onRamp = bikeAt.z >= RampStart - .01f && Abs(bikeAt.x - cfg.bikeSpotX) < .05f,
            lined = onRamp || Abs(bikeAt.x - cfg.bikeSpotX) < .05f && bikeAt.z >= start.z - .01f;
        Vector3 goal = lined ? new Vector3(cfg.bikeSpotX, 0, RampLip) : start;
        var flat = new Vector3(bikeAt.x, 0, bikeAt.z);
        Vector3 way = goal - flat;
        float left = way.magnitude,
            step = Min(left, (lined ? bikeSpeed : Min(bikeSpeed, 6)) * dt);
        if (left > .001f)
        {
            flat += way * (step / left);
            bikeTurn = Mathf.LerpAngle(bikeTurn, Atan2(way.x, way.z) * Mathf.Rad2Deg, Sat(dt * 10));
        }
        if (lined)
            bikeTurn = Mathf.LerpAngle(bikeTurn, 0, Sat(dt * 12));
        bikeAt = new Vector3(flat.x, lined ? RampHeight(flat.z) : 0, flat.z);
        bikePitch = bikeAt.z > RampStart && lined ? Mathf.Atan2(cfg.rampHigh, cfg.rampLong) * Mathf.Rad2Deg : 0;
        if (Whole(bikeClock * 10) != Whole((bikeClock - dt) * 10))
            BikeSmoke("coal", 2, .07f);
        if (lined && bikeAt.z >= RampLip - .01f)
        {
            BikeStage(Bike.Jump);
            bikeSpeed = Max(bikeSpeed, cfg.bikeSpeed * .8f);
            BikeSound("jet", .8f);
        }
    }

    void TickJump(float dt)
    {
        float span = (LandZ - RampLip) / Max(4, bikeSpeed),
            k = Sat(bikeClock / Max(.6f, span));
        bikeAt = new Vector3(cfg.bikeSpotX, JumpHeight(k), Lerp(RampLip, LandZ, k));
        float rise = (-cfg.rampHigh + cfg.bikeJumpUp * 4 * (1 - 2 * k)) / Max(1, LandZ - RampLip);
        bikePitch = Mathf.Atan(rise) * Mathf.Rad2Deg;
        if (k >= 1)
        {
            BikeStage(Bike.Highway);
            bikePitch = 0;
            shake = Max(shake, .3f);
            BikeSound("magnetClang", 1);
            BikeSmoke("ember", 20, .1f);
        }
    }

    /// <summary>Geradeaus auf dem Highway, mit dem linken Stick darf man die Spur wechseln, muss aber nicht.</summary>
    void TickHighway(float dt)
    {
        bikeSpeed = Min(cfg.highwayPace, bikeSpeed + cfg.bikePull * dt);
        float steer = moveX; // Stick, A/D oder Touch; die Kamera blickt fest nach vorne
        bikeAt.x = Mathf.Clamp(bikeAt.x + Mathf.Clamp(steer, -1, 1) * cfg.highwaySteer * dt, cfg.bikeSpotX - 3.6f, cfg.bikeSpotX + 3.6f);
        bikeAt.z += bikeSpeed * dt;
        bikeTurn = Mathf.LerpAngle(bikeTurn, Mathf.Clamp(steer, -1, 1) * 8, Sat(dt * 6));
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
            // Der Blick auf die wachsende Rampe
            Vector3 ramp = floor + new Vector3(cfg.bikeSpotX, 1.4f, RampStart + .5f * cfg.rampLong);
            (cx, cy, cz) = (ramp.x + cfg.bikeCamera * 1.7f, ramp.y + 3.4f, ramp.z - cfg.bikeCamera);
            LookAt(ramp.x, ramp.y, ramp.z);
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
            floor + bikeAt + Vector3.up * seated,
            bikeTurn + jolt,
            BikeCheers ? 1 : -1,
            91,
            OnBikeSeat ? floor + bikeAt + Quaternion.Euler(0, bikeTurn, 0) * new Vector3(0, 1, 9) : HeroPoint + Vector3.up,
            0,
            bikePitch + jolt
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
            if (!loose && (RampBuilt || bikeClock > (i + 1) * Max(.2f, cfg.hoodTime)))
                for (int s = -1; s <= 1; s += 2)
                    ExtraPiece("oilDrum", floor + new Vector3(at.x + .7f * s, 0, at.z), Quaternion.identity, new Vector3(1, Max(.05f, high / .9f), 1));
        }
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
