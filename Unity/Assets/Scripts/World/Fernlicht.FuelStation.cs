using System.Collections.Generic;
using UnityEngine;

// Luxus-Tankstelle mit Tankwart: Er rollt zum Gast, grüßt, tankt, poliert und verabschiedet sich, erst dann fährt der
// Wagen weiter. Ein Tankwart bedient beide Säulen nacheinander. Das schmutzige Motorrad scheucht er mit dem Tuch weg, das
// gewaschene duldet er. Ort und Maße: mds/STADTPLAN.md, Modelle: Blender/build_city_fun.py.
// Regler: Debug-Seite "Fuel Station". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float goPump = 1.2f; // je Säule
        public float tankTime = 6; // s
        public float tankPolish = 3; // s
        public float hostPace = 1.7f; // m/s
        public float hostSayEvery = 8; // s
        public float stationLight = .7f;
        public float stationVolume = .5f;
    }

    IEnumerable<Tool> FuelTools()
    {
        const string page = "Fuel Station";
        yield return Cfg(page, nameof(Tuning.goPump), "How often: each pump", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.tankTime), "Fuelling takes", "s", 1, 20);
        yield return Cfg(page, nameof(Tuning.tankPolish), "Polishing takes", "s", 0, 12);
        yield return Cfg(page, nameof(Tuning.hostPace), "Attendant: speed", "m/s", .5f, 5);
        yield return Cfg(page, nameof(Tuning.hostSayEvery), "Attendant comments on you every", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.stationLight), "Canopy lights", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.stationVolume), "Fuelling and polishing: volume", "x", 0, 1.5f);
    }

    static readonly Vector2 FuelSpot = new Vector2(35, 64.5f),
        HostHome = new Vector2(34.7f, 68.5f);
    const int HostIdle = 0, HostGreet = 1, HostFill = 2, HostPolish = 3, HostBow = 4;
    const float HostNorth = 68.4f; // hier wechselt er die Seite der Insel

    Vector2 hostAt = HostHome;
    int hostStep, hostPump = -1, // 0 oder 1, -1 = niemand
        hostLine, hostServed;
    float hostClock, // s im Schritt, läuft erst am Platz
        hostYaw, // Drehung gegenüber dem Blick nach Süden
        hostSay,
        hostShoo; // s, die er noch wedelt

    static bool IsPump(int goal) => goal == GoalPumpA || goal == GoalPumpB;

    /// <summary>Lücke zwischen Wagen und Insel, in der er arbeitet.</summary>
    static float HostLane(int pump) => pump == 0 ? 33.38f : 36.02f;

    bool BikeAtPumps
    {
        get
        {
            Vector2 me = BikeInCity;
            return !onDeck && me.x > 28.5f && me.x < 40.6f && me.y > 55.5f && me.y < 73;
        }
    }

    void CalmHost() => (hostAt, hostStep, hostPump, hostClock, hostYaw, hostShoo) = (HostHome, HostIdle, -1, 0, 0, 0);

    Errand PumpGuest(int pump)
    {
        for (int i = 0; i < ErrandCount; i++)
            if (errands[i].goal == GoalPumpA + pump && errands[i].phase == 2 && !errands[i].served)
                return errands[i];
        return null;
    }

    /// <summary>Rollt zum Platz, nur über das Nordende der Insel. Liefert true, sobald er da ist.</summary>
    bool HostRolls(Vector2 to, float dt)
    {
        Vector2 way = to;
        if (Abs(hostAt.x - to.x) > .04f)
            way = hostAt.y < HostNorth - .05f ? new Vector2(hostAt.x, HostNorth) : new Vector2(to.x, hostAt.y);
        float aside = way.x - hostAt.x;
        hostYaw = Mathf.MoveTowards(hostYaw, Abs(aside) > .1f ? -18 * Mathf.Sign(aside) : 0, 120 * dt);
        hostAt = Vector2.MoveTowards(hostAt, way, Max(.3f, cfg.hostPace) * dt);
        return (hostAt - to).sqrMagnitude < .0004f;
    }

    void TickPumpHost(float dt)
    {
        hostShoo = Max(0, hostShoo - dt);
        hostSay -= dt;
        bool dirty = BikeAtPumps && !bikeWashed;
        if (BikeAtPumps && hostSay <= 0 && feedbackTimer <= 0)
        {
            hostSay = Max(2, cfg.hostSayEvery);
            if (dirty)
                hostShoo = 3.5f;
            string line = Txt((dirty ? "host.dirty" : "host.clean") + hostLine++ % 3);
            if (!Blank(line))
                Feedback(line, 3.2f, true);
            ErrandSound("carScoff", cfg.luxVolume * (dirty ? 1 : .5f), new Vector3(hostAt.x, 0, hostAt.y), .9f);
        }
        Errand guest = hostPump < 0 ? null : PumpGuest(hostPump);
        if (guest == null)
        {
            (hostStep, hostPump, hostClock) = (HostIdle, -1, 0);
            // Wer länger wartet, kommt zuerst dran
            Errand a = PumpGuest(0), b = PumpGuest(1);
            if (a != null || b != null)
                (hostPump, hostStep) = (b == null || a != null && a.stayed >= b.stayed ? 0 : 1, HostGreet);
            else
                HostRolls(HostHome, dt);
            return;
        }
        float lane = HostLane(hostPump),
            spot = hostStep == HostFill ? 64.35f : hostStep == HostPolish ? 64.9f + .75f * Cos(hostClock * 1.6f) : 66.9f;
        bool there = HostRolls(new Vector2(lane, spot), dt);
        if (!there && hostStep != HostPolish)
            return;
        float before = hostClock;
        hostClock += dt;
        var ear = new Vector3(lane, 0, 63.5f);
        if (hostStep == HostFill && Whole(before * 2) != Whole(hostClock * 2))
            ErrandSound("fuelGlug", cfg.stationVolume, ear, .8f + .05f * hostClock);
        if (hostStep == HostPolish && Whole(before * 3) != Whole(hostClock * 3))
            ErrandSound("clothRub", cfg.stationVolume * .7f, ear, 1 + .1f * (Whole(hostClock * 3) % 2));
        float lasts = hostStep == HostGreet ? 1.7f : hostStep == HostFill ? cfg.tankTime : hostStep == HostPolish ? cfg.tankPolish : 1.3f;
        if (hostClock < lasts)
            return;
        hostClock = 0;
        if (hostStep == HostGreet || hostStep == HostBow)
            ErrandSound("pumpBell", cfg.stationVolume, ear, hostStep == HostBow ? 1.25f : 1);
        if (hostStep != HostBow)
        {
            hostStep++;
            return;
        }
        guest.served = true;
        guest.fuel = 1;
        hostServed++;
        hostPump = -1;
        hostStep = HostIdle;
    }

    void StationClips()
    {
        float Noise(float t) => Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1;
        // Zähes Gluckern: aufsteigender Ton mit Blase
        clips["fuelGlug"] = MakeClip("fuelGlug", .42f, t => .4f * Mathf.Sin(6.2831853f * (110 * t + 170 * t * t)) * Mathf.Sin(Mathf.PI * t / .42f) * (.6f + .4f * Mathf.Sin(6.2831853f * 15 * t)));
        clips["clothRub"] = MakeClip("clothRub", .25f, t => .16f * Noise(t) * Mathf.Sin(Mathf.PI * t / .25f));
        clips["pumpBell"] = MakeClip("pumpBell", .8f, t => .25f * (Mathf.Sin(6.2831853f * 1318 * t) + .5f * Mathf.Sin(6.2831853f * 2637 * t)) * Mathf.Exp(-6 * t));
    }

    void StationSolids(ref float a, ref float c, float round)
    {
        CityBox(ref a, ref c, 34.7f, 64.5f, .65f, 2.75f, round);
        CityBox(ref a, ref c, 41.9f, 64.5f, 1.4f, 4.6f, round);
        CityBox(ref a, ref c, hostAt.x, hostAt.y, .6f, .95f, round);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Arm des Tankwarts von der Schulter zum Ziel, feste Länge.</summary>
    Vector3 HostArm(Matrix4x4 body, int side, Vector3 to)
    {
        Vector3 shoulder = body.MultiplyPoint3x4(new Vector3(.56f * side, .95f, .25f)),
            way = (to - shoulder).normalized;
        Piece("hostArm", Matrix4x4.TRS(shoulder, Quaternion.LookRotation(way), Vector3.one * cfg.vehicleScale));
        return shoulder + way * (.84f * cfg.vehicleScale);
    }

    void DrawHose(Vector3 from, Vector3 to, float sag)
    {
        const int Parts = 8;
        Vector3 last = from;
        for (int i = 1; i <= Parts; i++)
        {
            float t = i / (float)Parts;
            Vector3 next = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4 * t * (1 - t)),
                way = next - last;
            Piece("pumpHose", Matrix4x4.TRS(last, Quaternion.LookRotation(way), new Vector3(1, 1, way.magnitude * 1.03f)));
            last = next;
        }
    }

    void DrawStation(Vector3 floor)
    {
        PoiPiece("luxStation", floor, FuelSpot.x, FuelSpot.y, 0);
        Vector3 mid = floor + CitySpot(FuelSpot.x, FuelSpot.y);
        float away = Dist(mid.x - cx, mid.z - cz);
        if (away > SightRange(Sight.Building) || !InView(mid.x, mid.z, 12))
            return;
        SignText(Txt("sign.fuel"), CityPose(floor, FuelSpot.x - 5.37f, FuelSpot.y, 4.85f, -90), 3.8f, .36f, cfg.signTextSize);
        bool upset = BikeAtPumps && !bikeWashed;
        if (cfg.stationLight > 0)
            for (int i = 0; i < 6; i++)
                DrawGlow(floor + CitySpot(FuelSpot.x + (i % 2 == 0 ? -3.3f : 2.8f), FuelSpot.y + 3.4f * (i / 2 - 1), 4.45f), 1.6f, cfg.stationLight * .6f, new Color(1, .86f, .6f));
        float turn = 180 + hostYaw;
        Vector3 at = floor + CitySpot(hostAt.x, hostAt.y, RoadRise);
        Errand guest = hostPump < 0 ? null : PumpGuest(hostPump);
        bool arrived = guest != null && hostClock > 0,
            fills = arrived && hostStep == HostFill,
            shoos = hostShoo > 0 && !fills;
        int side = hostPump == 1 ? -1 : 1; // der Gast steht für ihn rechts oder links
        Vector3 bikeEyes = floor + bikeAt + Vector3.up,
            look = guest != null ? ErrandWorld(guest.at) + Vector3.up
                : upset ? at + (at - bikeEyes).normalized * 4 + Vector3.up * 3 // er sieht weg
                : (bikeEyes - at).sqrMagnitude < 200 ? bikeEyes : at + new Vector3(3 * Sin(clock * .4f), 1, -6);
        float nod = arrived && hostStep == HostBow ? -12 * Sin(Mathf.PI * Sat(hostClock / 1.3f)) : arrived && hostStep == HostGreet ? -5 * Sin(Mathf.PI * Sat(hostClock * 1.2f)) : 0;
        Matrix4x4 body = DrawLiveCar("hostCar", at, turn, upset ? .4f : .8f, 620, look, 0, 0, 0, 0, 1, false, nod);

        // Zapfpistolen: je Spur eine, die andere Seite hängt immer
        for (int lane = 0; lane < 2; lane++)
            for (int end = -1; end <= 1; end += 2)
            {
                bool mine = end == (lane == 0 ? -1 : 1),
                    used = mine && fills && hostPump == lane;
                float out_ = lane == 0 ? -1 : 1;
                Vector3 pumpTop = floor + CitySpot(FuelSpot.x - .3f + .2f * out_, FuelSpot.y + 1.1f * end, 1.72f);
                Matrix4x4 gun = used
                    ? Matrix4x4.TRS(floor + CitySpot(HostLane(lane) + .3f * out_, 63.2f, .8f), Quaternion.Euler(12, 90 * out_, 0), Vector3.one)
                    : Matrix4x4.TRS(floor + CitySpot(FuelSpot.x - .3f + .36f * out_, FuelSpot.y + 1.1f * end, 1.09f), Quaternion.Euler(78, 90 * out_, 0), Vector3.one);
                Piece("pumpNozzle", gun);
                if (away < 40)
                    DrawHose(pumpTop, gun.MultiplyPoint3x4(new Vector3(0, -.1f, -.07f)), used ? .45f : .3f);
            }

        // Arme: einer arbeitet, der andere hält sich zurück
        Vector3 Rest(int s) => body.MultiplyPoint3x4(new Vector3(.62f * s, .28f, .85f));
        Vector3 busy = Rest(side), idle = Rest(-side);
        bool cloth = false;
        if (shoos)
        {
            busy = body.MultiplyPoint3x4(new Vector3(.75f * side + .3f * Sin(clock * 9), 1.25f + .12f * Cos(clock * 9), 1.1f));
            cloth = true;
        }
        else if (arrived && hostStep == HostGreet)
            busy = body.MultiplyPoint3x4(new Vector3(.8f * side + .15f * Sin(clock * 7), 1.9f, .5f));
        else if (fills)
            busy = floor + CitySpot(HostLane(hostPump) - .3f * side, 63.2f, .8f);
        else if (guest != null && hostStep == HostPolish)
        {
            busy = floor + CitySpot(HostLane(hostPump) - .62f * side, hostAt.y - 1 + .18f * Cos(clock * 11), .78f + .12f * Sin(clock * 11));
            cloth = true;
        }
        else if (arrived && hostStep == HostBow)
            busy = body.MultiplyPoint3x4(new Vector3(0, .8f, 1.0f));
        Vector3 hand = HostArm(body, side, busy);
        HostArm(body, -side, idle);
        if (cloth || guest == null)
            Piece("hostCloth", Matrix4x4.TRS(cloth ? hand : body.MultiplyPoint3x4(new Vector3(.62f * side, .34f, .8f)), Quaternion.Euler(cloth ? 25 * Sin(clock * 11) : 0, turn + 90, 0), Vector3.one));
        if (fills)
            DrawGlow(floor + CitySpot(FuelSpot.x - .3f, FuelSpot.y + (hostPump == 0 ? -1.1f : 1.1f), 2.1f), .9f, .5f, new Color(1, .75f, .3f));
        if (shoos && flashes)
            DrawGlow(floor + CitySpot(FuelSpot.x - .3f, FuelSpot.y, 2.3f), 1.4f, .3f + .3f * Sat(Sin(clock * 6)), new Color(1, .25f, .15f));
    }

    void DrawFuelTools()
    {
        string[] steps = { "waiting", "greeting", "fuelling", "polishing", "farewell" };
        ToolNote($"Attendant: {steps[hostStep]}{(hostPump < 0 ? "" : " at pump " + (hostPump + 1))}. Served so far: {hostServed}. His lines are on the page Texts, search for host.");
        DrawGrid(
            ("Send a car to pump 1", false, () => ForceGoal(GoalPumpA)),
            ("Send a car to pump 2", false, () => ForceGoal(GoalPumpB)),
            ("Test fuelling sound", false, () => TestCitySound("fuelGlug", cfg.stationVolume, 1)),
            ("Test bell", false, () => TestCitySound("pumpBell", cfg.stationVolume, 1))
        );
    }
}
