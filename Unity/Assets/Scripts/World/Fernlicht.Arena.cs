using System.Collections.Generic;
using UnityEngine;

// Die Riesenarena: Ablauf des Rennens, Besucher und Darstellung. Lage und Maße: World/Fernlicht.ArenaPlan.cs, Feld:
// World/Fernlicht.RacePhysics.cs, Modelle: ArenaWorld.bytes aus Blender/build_arena_world.py. Fehlt ein Modell, bleibt
// seine Stelle leer. Kulisse ohne Rand-Aufrufe. Regler: Debug-Seite "Arena".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float standRise=1, standRows=5;
        public float arenaGuests = 2000;
        public float arenaFans = 30; // m, dahinter genügt das einfachste Besuchermodell
        public float arenaLight = .8f;
        public float raceCars = 4f;
        public float raceRounds = 2f;
        public float raceBox = 1.8f;
        public float raceHold = 0.35f;
        public float raceBeat = 1f;
        public float raceDirt = 0.12f;
        public float raceCrowd = 1f;
        public float raceShot = 1f;
        public float raceBeep = 1f;
        public float raceFlare = 2f;
        public float raceFlash = 1f;
    }

    IEnumerable<Tool> ArenaTools()
    {
        yield return Cfg("Arena", nameof(Tuning.arenaSize), "Arena scale", "x", .9f, 1.25f);
        yield return Cfg("Arena", nameof(Tuning.arenaWide), "Track width (at scale 1)", "m", 13, 20);
        yield return Cfg("Arena", nameof(Tuning.arenaGuests), "Spectators", "", 0, 2200, whole: true);
        yield return Cfg("Arena", nameof(Tuning.arenaFans), "Simple spectators beyond", "m", 20, 200);
        yield return Cfg("Arena", nameof(Tuning.arenaDetail), "Simple arena models beyond", "m", 30, 400);
        yield return Cfg("Arena", nameof(Tuning.sightArena), "Arena view distance", "m", 40, 1200);
        yield return Cfg("Arena", nameof(Tuning.arenaLight), "Floodlights", "x", 0, 2);
        yield return Cfg("Arena", nameof(Tuning.standRise), "Grandstand height", "x", .9f, 1.4f);
        yield return Cfg("Arena", nameof(Tuning.standRows), "Spectator rows", "", 1, 5, whole:true);
        yield return Cfg("Arena", nameof(Tuning.raceCars), "Rivals", "", 1f, 5f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceRounds), "Laps", "", 1f, 6f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceBox), "Grid tolerance", "m", 1f, 3f);
        yield return Cfg("Arena", nameof(Tuning.raceHold), "Wait on grid", "s", 0.1f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceBeat), "Countdown", "s", 0.3f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceDirt), "Mud per puddle", "", 0f, 0.4f);
        yield return Cfg("Arena", nameof(Tuning.raceCrowd), "Crowd, overall volume", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceShot), "Start pistol", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceBeep), "Signal", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceFlare), "Flare", "s", 0.3f, 4f);
        yield return Cfg("Arena", nameof(Tuning.raceFlash), "Flash", "", 0f, 1f);
    }

    enum Heat { Locked, Grid, Countdown, Racing, Lost, Won }
    Heat raceState;
    float raceWait, raceTime, mudTimer;
    int startSignal, raceCount, raceLaps;
    bool Staged => raceState == Heat.Countdown;

    /// <summary>In der Arena gilt das Tempo des Rennens, auch auf der Runde zurück in die Box.</summary>
    bool OnCourse => raceState != Heat.Locked && bike == Bike.City && !onDeck && BikeInCity.x < GateA - 25;

    /// <summary>Hält das Motorrad zwischen den Banden. Die Teilnehmer schiebt Collide() in Fernlicht.RacePhysics.cs.</summary>
    void RaceBounds(ref float a, ref float c, float high, float round)
    {
        VehicleContact(ref a, ref c, high, round, new Vector3(GateA + 2, 0, HubC + 4), 90, "policeVan");
        Vector2 free = InArena(new Vector2(a, c), round, ref boundWay);
        (a, c) = (free.x, free.y);
    }

    // Die Aufnahmepunkte bleiben fest, auch wenn ein Bild ausgelassen wird.
    readonly Vector2[] returnFrom = new Vector2[MostRivals + 1];
    float returnY, returnSpan;
    float ReturnPart => Sat(1 - raceWait / Max(.01f, returnSpan));
    float ReturnLift(int i) => (cfg.magnetHeight + i * .85f) * (mild ? .45f : 1)
        * Smooth01(Sat((ReturnPart - .15f) / .2f)) * Smooth01(Sat((.87f - ReturnPart) / .2f));

    void BeginReturn()
    {
        raceState = Heat.Lost;
        raceWait = returnSpan = Max(3, cfg.magnetTime);
        returnFrom[MostRivals] = BikeOnTrack;
        returnY = bikeAt.y;
        CalmBike();
        ResetHurdle();
        bikeSpeed = bikePitch = 0;
        fieldRacing = false;
        for (int i = 0; i < racers.Count; i++)
        {
            returnFrom[i] = racers[i].at;
            racers[i].vel = Vector2.zero;
        }
    }

    void TickReturn(float dt)
    {
        float before = ReturnPart;
        raceWait = Max(0, raceWait - dt);
        float k = ReturnPart, travel = Smooth01(Sat((k - .32f) / .38f));
        if (before < .15f && k >= .15f) BikeSound("magnetClang", cfg.magnetVolume);
        if (before < .87f && k >= .87f) BikeSound("magClick", cfg.magnetVolume);
        BikeOnTrack = Vector2.Lerp(returnFrom[MostRivals], Circuit.Spot(BoxPlace.x, BoxPlace.y), travel);
        bikeAt.y = returnY * (1 - travel) + ReturnLift(MostRivals);
        bikeTurn = Mathf.MoveTowardsAngle(bikeTurn, Circuit.Heading(BoxPlace.x) * Mathf.Rad2Deg, 120 * dt);
        for (int i = 0; i < racers.Count; i++)
        {
            Racer r = racers[i];
            Vector2 grid = Circuit.grid[i];
            r.at = Vector2.Lerp(returnFrom[i], Circuit.Spot(grid.x, grid.y), travel);
            r.yaw += Mathf.Clamp(Turn(r.yaw, Circuit.Heading(grid.x)), -2 * dt, 2 * dt);
        }
        if (raceWait > 0) return;
        PlaceField();
        StartCountdown();
    }

    void DrawMarshal(Vector3 at, int i)
    {
        float k = ReturnPart;
        float reach = Smooth01(Sat(k / .15f)) * Smooth01(Sat((1 - k) / .13f));
        if (reach <= 0) return;
        Vector3 pad = at + Vector3.up * ((i == MostRivals ? 2.45f : 2 * cfg.vehicleScale) + (1 - reach) * 6);
        Quaternion face = Quaternion.Euler(0, i == MostRivals ? bikeTurn + 180 : 90, 0);
        ExtraPiece("camDrone", pad + Vector3.up * .94f, face, Vector3.one * .86f);
        ExtraPiece("botHead", pad + Vector3.up * .51f, face, Vector3.one * .48f);
        ExtraPiece("liftDisc", pad, Quaternion.identity, Vector3.one * .62f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 eye = pad + face * new Vector3(.17f * s, .56f, .08f);
            ExtraPiece("botEye", eye, face, Vector3.one * .46f);
            DrawGlow(eye, .38f, reach, Color.cyan);
        }
        DrawGlow(pad, 2.4f, reach, Color.cyan);
    }

    void StartCountdown()
    {
        raceState = Heat.Countdown;
        raceLaps = Whole(cfg.raceRounds);
        bikeSpeed = bikeSlip = bikeGas = bikeSteerNow = cornerTime = cornerSlide = 0;
        ArmField();
        foreach (Racer racer in racers)
            RaceSound(racer, "cityRev", cfg.revVolume * cfg.raceExhaust);
        startSignal = 4;
        raceTime = 0;
    }

    void TickRace(float dt)
    {
        if (raceState == Heat.Lost)
        {
            TickReturn(dt);
            return;
        }
        TickHurdle(dt);
        Vector2 v = BikeInCity - new Vector2(GateA, HubC);
        if (raceState == Heat.Racing)
        {
            TrackBike();
            if (bikeRaceWay >= Circuit.length * raceLaps)
            {
                raceState = Heat.Won;
                BeginAwards();
                raceWait = 4;
                Remark("race.win", 4);
                return;
            }
        }
        // Außer Sicht ruht das Feld. Wer das Rennen verlässt, findet es wieder auf den Startplätzen
        if (v.x < 90)
            TickField(dt);
        else if (!FieldParked())
            PlaceField();
        if (raceState == Heat.Locked)
        {
            // Wer innen ist, hat die Barriere übersprungen
            if (v.x >= 0) return;
            raceState = Heat.Grid;
            Remark("race.grid", 4);
        }
        if (v.x > .6f)
        {
            raceState = Heat.Grid;
            raceWait = 0;
            SendHome(); // abgebrochen
            return;
        }
        if (raceState == Heat.Won)
        {
            // Die übrigen Teilnehmer fahren ihr Rennen zu Ende
            if ((raceWait -= dt) <= 0) { raceWait = 0; raceState = Heat.Grid; }
            return;
        }
        if (raceState == Heat.Grid)
        {
            bikeOff = Circuit.Project(BikeOnTrack, ref bikeWay);
            bool inBox = Abs(Circuit.Ahead(BoxPlace.x, bikeWay)) < 2.4f && Abs(bikeOff - BoxPlace.y) <= cfg.raceBox && !bikeAir;
            raceWait = inBox ? raceWait + dt : 0;
            // Erst wenn das Feld heimgefahren ist, oder nach der eingestellten Wartezeit
            if (raceWait < cfg.raceHold || !FieldParked() && raceWait < cfg.raceReturn) return;
            if (!FieldParked()) PlaceField();
            StartCountdown();
        }
        raceTime += dt;
        if (Staged)
        {
            // Das Motorrad rollt auf seine Linie und richtet sich aus
            BikeOnTrack = Vector2.MoveTowards(BikeOnTrack, Circuit.Spot(BoxPlace.x, BoxPlace.y), 2.5f * dt);
            bikeTurn = Mathf.MoveTowardsAngle(bikeTurn, Circuit.Heading(BoxPlace.x) * Mathf.Rad2Deg, 120 * dt);
            int signal = Mathf.Max(0, 3 - Mathf.FloorToInt(raceTime / cfg.raceBeat));
            if (signal == startSignal) return;
            startSignal = signal;
            if (signal > 0) { BikeSound("magClick", cfg.raceBeep); return; }
            raceState = Heat.Racing;
            fieldTime = 0;
            raceTime = 0;
            BikeSound("champPop", cfg.raceShot);
            return;
        }
        mudTimer -= dt;
        if (mudTimer <= 0 && !bikeAir && Circuit.Dirty(bikeWay, bikeOff))
        {
            bikeClean = Max(0, bikeClean - cfg.raceDirt);
            mudTimer = 1;
            BikeSound("champFizz", .45f);
        }
        foreach (Racer r in racers)
            if (r.done)
            {
                BeginReturn();
                Remark("race.retry", 4);
                return;
            }
    }

    /// <summary>Weg und Querablage der Startbox in Metern.</summary>
    Vector2 BoxPlace => new Vector2(Plan.box.x, Plan.box.y * CourseHalf) * (ArenaSize * CityScale);

    void RacePart(string id, Vector3 floor, float a, float c, float h, float w, float ySize, float d, float yaw=0) =>
        ExtraPiece(id, floor + CitySpot(a,c,h), Quaternion.Euler(0,yaw,0), new Vector3(w,ySize,d)*CityScale);

    // ---------------------------------------------------------------- Besucher

    /// <summary>Ein Platz auf der Tribüne. Der Rang verteilt eine kleinere Zahl von Besuchern gleichmäßig.</summary>
    struct ArenaGuest
    {
        public Vector3 at; // relativ zu CarFloor
        public float yaw,
            way; // auf der Strecke (m)
        public int row,
            rank;
        public string model,
            mid, // Fernmodell in derselben Farbe
            fan, // einfachstes Modell
            joy; // jubelndes Modell samt Fanartikeln oder null
    }

    /// <summary>Besucher einer Tribüne. Der Ort gilt relativ zu CarFloor.</summary>
    readonly struct GuestBlock
    {
        public readonly Vector3 mid;
        public readonly float reach;
        public readonly int from,
            to;

        public GuestBlock(Vector3 mid, float reach, int from, int to) => (this.mid, this.reach, this.from, this.to) = (mid, reach, from, to);
    }

    readonly List<ArenaGuest> arenaGuests = new List<ArenaGuest>();
    readonly List<GuestBlock> guestBlocks = new List<GuestBlock>();
    (float, float, float, float) arenaGuestsFor;

    void SeatGuests()
    {
        var wanted = (ArenaSize, cfg.standRise, CityScale, RowShift);
        if (arenaGuests.Count > 0 && arenaGuestsFor == wanted)
            return;
        arenaGuestsFor = wanted;
        arenaGuests.Clear();
        guestBlocks.Clear();
        ArenaPlan plan = Plan;
        foreach (ArenaPlan.Stand stand in plan.stands)
        {
            int from = arenaGuests.Count;
            for (int row = 0; row < stand.rows; row++)
            {
                float off = stand.side * (plan.front + (row + .5f) * plan.deep),
                    high = (plan.first + row * plan.rise) * cfg.standRise * ArenaSize,
                    left = .5f * plan.seat;
                Vector2 last = plan.Spot(stand.from, off, out _);
                for (float way = stand.from; way < stand.to; way += .25f)
                {
                    Vector2 spot = plan.Spot(way, off, out Vector2 dir);
                    left -= (spot - last).magnitude;
                    last = spot;
                    if (left > 0)
                        continue;
                    left += plan.seat;
                    int i = arenaGuests.Count;
                    string model = i % 5 == 1 ? LadyModel(i / 5) : RichCars[i % 3],
                        paint = FinishFor(model, GuestSeed + i),
                        mid = meshes.ContainsKey(CarNames(paint).far) ? CarNames(paint).far : paint;
                    Vector2 city = ArenaCity(spot);
                    arenaGuests.Add(new ArenaGuest
                    {
                        at = CitySpot(city.x, city.y, high),
                        yaw = Mathf.Atan2(-stand.side * dir.y, stand.side * dir.x) * Mathf.Rad2Deg, // Blick zur Strecke
                        way = way * ArenaSize * CityScale,
                        row = row,
                        model = model,
                        joy = i % 10 == 7 && meshes.ContainsKey(JoyCars[i / 10 % 4]) ? JoyCars[i / 10 % 4] : null,
                        mid = mid,
                        fan = meshes.ContainsKey("fan_" + paint) ? "fan_" + paint : mid,
                    });
                }
            }
            if (arenaGuests.Count == from)
                continue;
            var box = new Bounds(arenaGuests[from].at, Vector3.zero);
            for (int i = from; i < arenaGuests.Count; i++)
                box.Encapsulate(arenaGuests[i].at);
            guestBlocks.Add(new GuestBlock(box.center, box.extents.magnitude + 4, from, arenaGuests.Count));
        }
        var order = new List<int>();
        for (int i = 0; i < arenaGuests.Count; i++)
            order.Add(i);
        order.Sort((a, b) => Scatter(a * 3 + 77).CompareTo(Scatter(b * 3 + 77)));
        for (int i = 0; i < order.Count; i++)
        {
            ArenaGuest guest = arenaGuests[order[i]];
            guest.rank = i;
            arenaGuests[order[i]] = guest;
        }
    }

    const int GuestSeed = 2000000; // hinter allen anderen Fahrzeugen der Stadt

    /// <summary>Besucher in Originalgröße. Nahe leben, die übrigen gehen gesammelt an die Grafikkarte.</summary>
    void DrawGuests(Vector3 floor)
    {
        SeatGuests();
        Vector3 eye = viewCamera.transform.position;
        float limit = SightRange(Sight.Arena),
            solid = limit - cfg.sightFade,
            near = Sq(Min(30, cfg.arenaFans)),
            mid = Sq(cfg.arenaFans),
            gear = Sq(cfg.showGearFar),
            size = cfg.vehicleScale;
        int count = Whole(cfg.arenaGuests),
            rows = Whole(cfg.standRows);
        foreach (GuestBlock block in guestBlocks)
        {
            Vector3 centre = floor + block.mid;
            if ((centre - eye).magnitude > limit + block.reach || !InView(centre.x, centre.z, block.reach))
                continue;
            float from = arenaGuests[block.from].way,
                to = arenaGuests[block.to - 1].way,
                joyFrom = JoyAt(from),
                joyTo = JoyAt(to);
            for (int i = block.from; i < block.to; i++)
                DrawGuest(i, Lerp(joyFrom, joyTo, Mathf.InverseLerp(from, to, arenaGuests[i].way)));
        }
        FlushBatches();

        void DrawGuest(int i, float joy)
        {
            ArenaGuest guest = arenaGuests[i];
            if (guest.rank >= count || guest.row >= rows)
                return;
            Vector3 at = floor + guest.at;
            float away = (at - eye).sqrMagnitude;
            if (away > limit * limit || !InView(at.x, at.z, 4))
                return;
            float hop = GuestHop(guest.way, joy, i);
            if (away < gear && guest.joy == null)
                DrawFanGear(i, guest.model, at + Vector3.up * hop, guest.yaw, joy);
            if (guest.joy != null && away < gear)
            {
                // Dieser Besucher tobt am meisten: Er wippt hin und her und hüpft höher
                float rock = mild ? 0 : 7 * Min(1, joy) * Sin(clock * 6 + i);
                StackUp(away > mid && meshes.ContainsKey(CarNames(guest.joy).far) ? CarNames(guest.joy).far : guest.joy,
                    Matrix4x4.TRS(at + Vector3.up * (1.3f * hop + .012f * Abs(rock)), Quaternion.Euler(0, guest.yaw, rock), Vector3.one * size));
                return;
            }
            if (away < near)
            {
                DrawLiveCar(guest.model, at, guest.yaw, 1, GuestSeed + i, floor + bikeAt, hop);
                return;
            }
            string id = away < mid ? guest.mid : guest.fan;
            at.y += hop;
            Quaternion turn = Quaternion.Euler(0, guest.yaw, 0);
            if (away > solid * solid)
            {
                ExtraPiece(id, at, turn, Vector3.one * size); // rastert einzeln ein
                return;
            }
            Batch batch = BatchOf(id);
            if (!batch.mesh)
                return;
            batch.visibleAt[batch.visible++] = Matrix4x4.TRS(at, turn, Vector3.one * size);
            if (batch.visible == BatchSize)
                FlushVisible(batch);
        }
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Großes Bauteil mit dem Ursprung in der Barriere. Aus der Entfernung genügt das Fernmodell.</summary>
    bool ArenaPart(string id, Vector3 floor, float high = 1)
    {
        if (!meshes.TryGetValue(id, out Mesh mesh))
            return false;
        Vector3 at = floor + CitySpot(GateA, HubC),
            scale = new Vector3(1, high, 1) * (ArenaSize * CityScale),
            eye = viewCamera.transform.position - at;
        eye = new Vector3(eye.x / scale.x, eye.y / scale.y, eye.z / scale.z);
        string far = CarNames(id).far;
        bool distant = mesh.bounds.SqrDistance(eye) > Sq(cfg.arenaDetail / scale.x) && meshes.ContainsKey(far);
        ExtraPiece(distant ? far : id, at, Quaternion.identity, scale);
        return true;
    }

    static readonly string[] ArenaTracks = Numbered("arenaTrack"),
        ArenaStands = Numbered("arenaStand");

    static string[] Numbered(string name)
    {
        var list = new string[24];
        for (int i = 0; i < list.Length; i++)
            list[i] = name + i;
        return list;
    }

    /// <summary>Kleinteil auf der Strecke: Weg und Querablage in Metern.</summary>
    void TrackPiece(string id, Vector3 floor, float way, float off, float high, Vector3 scale, float turn = 0)
    {
        Vector2 spot = Circuit.Spot(way, off) / CityScale;
        ExtraPiece(id, floor + CitySpot(spot.x, spot.y) + Vector3.up * high, Quaternion.Euler(0, Circuit.Heading(way) * Mathf.Rad2Deg + turn, 0), scale);
    }

    void DrawArena(Vector3 floor)
    {
        if (BikeInCity.x - GateA > SightRange(Sight.Arena) + 20) return;
        sightGroup = Sight.Arena;
        ShapeArena();
        float scale = ArenaSize * CityScale;
        ArenaPart("arenaLand", floor);
        ArenaPart("arenaGate", floor, cfg.standRise);
        for (int i = 0; i < ArenaTracks.Length && ArenaPart(ArenaTracks[i], floor); i++) { }
        for (int i = 0; i < ArenaStands.Length && ArenaPart(ArenaStands[i], floor, cfg.standRise); i++) { }
        int mast = 0;
        foreach (Vector2 place in Plan.lights)
        {
            Vector2 spot = ArenaCity(Plan.Spot(place.x, place.y, out Vector2 dir));
            Vector3 at = floor + CitySpot(spot.x, spot.y);
            float away = (at - viewCamera.transform.position).magnitude;
            ExtraPiece(away > cfg.arenaDetail && meshes.ContainsKey("arenaLight~") ? "arenaLight~" : "arenaLight", at,
                Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0), Vector3.one * scale);
            if (cfg.arenaLight > 0 && InView(at.x, at.z, 8))
                DrawGlow(at + new Vector3(-dir.y, 0, dir.x) * (1.2f * scale) + Vector3.up * (14.2f * scale), 9 * scale, .55f * cfg.arenaLight * LampPulse(mast), new Color(1, .9f, .7f));
            mast++;
        }
        DrawGuests(floor);
        // Die Barriere bleibt immer unten. Das Modell ist 1 m hoch, cfg.hurdleHigh ist in Weltmetern
        RacePart("raceHurdle",floor,GateA,HubC,0,1,cfg.hurdleHigh/CityScale,Max(1,ArenaSize));
        DrawLiveCar("policeVan",floor+CitySpot(GateA+2,HubC+4),90,1,8500,floor+bikeAt);
        float half = CourseHalf * scale,
            ground = RoadRise * CityScale;
        // Startbrücke über der Ziellinie, in der Breite an die Strecke angepasst
        TrackPiece("arenaGantry", floor, GantryWay * scale, 0, 0, new Vector3(half / Plan.half, scale, scale));
        DrawShow(floor);
        if (raceCeremony>=0) return;
        TrackPiece("raceBox", floor, BoxPlace.x, BoxPlace.y, ground, Vector3.one * CityScale);
        showFilm = showTaking; // das Feld kommt auch auf den Großbildschirm
        DrawField(floor);
        if (raceState == Heat.Lost) DrawMarshal(floor + bikeAt, MostRivals);
        showFilm = false;
        foreach (Vector2 slot in Circuit.grid)
            TrackPiece("raceWhite", floor, slot.x + 2.7f * cfg.vehicleScale, slot.y, ground + .01f, new Vector3(2.3f, .04f, .3f) * CityScale);
        foreach (RaceTrack.Hazard mud in Circuit.hazards)
            TrackPiece("raceMud", floor, mud.way, mud.offset, ground, new Vector3(mud.halfWide, 1, mud.halfLong));
        if (mudTimer > .5f && raceState == Heat.Racing)
            for(int i=0;i<14;i++)
                ExtraPiece("raceBrown",floor+bikeAt+new Vector3(Sin(i*5),Sin(6*(1-mudTimer)),Cos(i*5))*2*(1-mudTimer),Quaternion.identity,Vector3.one*.13f);
        // Drei Lampen an der Brücke, darüber die Drohne
        float way = GantryWay * scale;
        TrackPiece("goldDrone", floor, way, 0, 8.6f * scale, Vector3.one * CityScale, 180);
        for (int i=0;i<3;i++)
            TrackPiece(!Staged ? "raceMint" : i<startSignal ? "raceRed":"raceDark", floor, way - .6f * scale, (i - 1) * 1.5f * scale, 5.6f * scale, Vector3.one * (1.1f * scale));
        if (raceState == Heat.Racing && raceTime < cfg.raceFlare)
        {
            Vector2 spot = Circuit.Spot(way, 0) / CityScale;
            Vector3 at = floor+CitySpot(spot.x,spot.y,9+raceTime*10);
            DrawGlow(at,3,flashes ? cfg.raceFlash : .15f,Color.yellow);
            ExtraPiece("raceGold",at,Quaternion.identity,Vector3.one*.4f);
        }
    }

    const float GantryWay = 12; // Startbrücke hinter der Ziellinie (Planmaß)
}
