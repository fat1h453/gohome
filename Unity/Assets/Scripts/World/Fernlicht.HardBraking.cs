using System.Collections.Generic;
using UnityEngine;

// Starkes Bremsen: Reifen quietschen, qualmen, verlieren Gummikrümel und hinterlassen Spuren, die verblassen. Gilt für das
// Motorrad und die Fahrzeuge der Stadt. Diese bremsen jetzt mit einer Verzögerung statt schlagartig, meist sanft; stark,
// wenn das Motorrad knapp vor ihnen auftaucht oder einer gerade angibt.
// Modelle: Blender/build_city_life.py. Regler: Debug-Seite "Hard Braking". Der Burnout bleibt in Story/Fernlicht.YardRide.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float brakeHard = 7; // ab dieser Verzögerung (m/s²)
        public float brakeFrom = 4; // und ab diesem Tempo (m/s)
        public float carBraking = 11; // stärkste Verzögerung der Fahrzeuge
        public float carShowEvery = 16; // s zwischen zwei Angebern
        public float brakeSmoke = 1;
        public float brakeSmokeSize = 1;
        public float brakeSmokeTime = 1.6f; // s
        public float brakeCrumbs = 1;
        public float brakeMarkLong = 25; // m je Bremsung
        public float brakeMarkLasts = 18; // s
        public float squealVolume = .55f;
        public float squealPitch = 1;
    }

    IEnumerable<Tool> BrakeTools()
    {
        const string page = "Hard Braking";
        yield return Cfg(page, nameof(Tuning.brakeHard), "Hard braking from", "m/s²", 1, 12);
        yield return Cfg(page, nameof(Tuning.brakeFrom), "Only faster than", "m/s", 1, 20);
        yield return Cfg(page, nameof(Tuning.carBraking), "City cars brake with up to", "m/s²", 4, 20);
        yield return Cfg(page, nameof(Tuning.carShowEvery), "A city car shows off every", "s", 4, 120);
        yield return Cfg(page, nameof(Tuning.brakeSmoke), "Tyre smoke: amount", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.brakeSmokeSize), "Tyre smoke: size", "x", .2f, 3);
        yield return Cfg(page, nameof(Tuning.brakeSmokeTime), "Tyre smoke: lasts", "s", .3f, 5);
        yield return Cfg(page, nameof(Tuning.brakeCrumbs), "Rubber crumbs", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.brakeMarkLong), "Skid marks: longest", "m", 0, 60);
        yield return Cfg(page, nameof(Tuning.brakeMarkLasts), "Skid marks: last", "s", 2, 90);
        yield return Cfg(page, nameof(Tuning.squealVolume), "Squeal: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.squealPitch), "Squeal: pitch", "x", .5f, 2);
    }

    /// <summary>Ein Stück Bremsspur, wächst auf höchstens einen Meter.</summary>
    class BrakeMark
    {
        public Vector3 at; // Mitte, relativ zu CarFloor
        public float turn,
            born,
            size, // Länge (m)
            track; // halbe Spurweite, 0 = Motorrad
    }

    readonly struct TyrePuff
    {
        public readonly Vector3 at,
            drift;
        public readonly float born;
        public readonly int seed;

        public TyrePuff(Vector3 at, Vector3 drift, float born, int seed) => (this.at, this.drift, this.born, this.seed) = (at, drift, born, seed);
    }

    /// <summary>Laufende Vollbremsung eines Fahrzeugs.</summary>
    class Braker
    {
        public bool on;
        public float way, // gebremster Weg (m)
            smokeWait,
            squealWait;
        public BrakeMark mark;
    }

    const int MostMarks = 110,
        MostPuffs = 90,
        MostCrumbs = 60;
    readonly List<BrakeMark> brakeMarks = new List<BrakeMark>();
    readonly List<TyrePuff> tyrePuffs = new List<TyrePuff>(),
        tyreCrumbs = new List<TyrePuff>();
    readonly Braker[] brakers = new Braker[StreetCars + 1]; // 0 = Motorrad, danach die Fahrzeuge der Straße
    int tyreDraws;

    void CalmBrakes()
    {
        brakeMarks.Clear();
        tyrePuffs.Clear();
        tyreCrumbs.Clear();
        System.Array.Clear(brakers, 0, brakers.Length);
    }

    /// <summary>
    /// Ein Schritt einer Bremsung. at: Boden unter der Fahrzeugmitte, relativ zu CarFloor, back: Abstand der Hinterachse,
    /// track: halbe Spurweite, 0 beim Motorrad.
    /// </summary>
    void BrakeStep(int who, bool hard, Vector3 at, float turn, float pace, float back, float track, float dt)
    {
        Braker b = brakers[who] ??= new Braker();
        // Der Anfang braucht Tempo, danach rutscht er bis fast zum Stand
        if (!hard || pace < (b.on ? .8f : cfg.brakeFrom))
        {
            b.on = false;
            b.mark = null;
            return;
        }
        if (!b.on)
            (b.on, b.way, b.smokeWait, b.squealWait) = (true, 0, 0, 0);
        Quaternion facing = Quaternion.Euler(0, turn, 0);
        Vector3 fwd = facing * Vector3.forward,
            side = facing * Vector3.right,
            axle = at - fwd * back;
        float step = pace * dt;
        b.way += step;
        if (b.way <= cfg.brakeMarkLong)
        {
            if (b.mark == null || b.mark.size >= 1)
            {
                if (brakeMarks.Count >= MostMarks)
                    brakeMarks.RemoveAt(0);
                brakeMarks.Add(b.mark = new BrakeMark { at = axle, turn = turn, born = clock, track = track });
            }
            b.mark.size += step;
            b.mark.at += fwd * (.5f * step);
        }
        b.smokeWait -= dt;
        if (b.smokeWait <= 0 && cfg.brakeSmoke > 0)
        {
            b.smokeWait = .055f / cfg.brakeSmoke * (liteGraphics ? 2 : 1);
            for (int s = track > 0 ? -1 : 1; s <= 1; s += 2)
            {
                int seed = ++tyreDraws;
                Vector3 wheel = axle + side * (track * s) + Vector3.up * .12f;
                if (tyrePuffs.Count >= MostPuffs)
                    tyrePuffs.RemoveAt(0);
                tyrePuffs.Add(new TyrePuff(wheel, fwd * (.25f * pace) + side * (1.2f * Scatter(seed) - .6f) + Vector3.up * (.5f + .6f * Scatter(seed + 7)), clock, seed));
                if (Scatter(seed + 3) > .5f * cfg.brakeCrumbs)
                    continue;
                if (tyreCrumbs.Count >= MostCrumbs)
                    tyreCrumbs.RemoveAt(0);
                tyreCrumbs.Add(new TyrePuff(wheel, fwd * (.5f * pace) + side * (3 * Scatter(seed + 5) - 1.5f) + Vector3.up * (1 + 2 * Scatter(seed + 9)), clock, seed));
            }
        }
        b.squealWait -= dt;
        if (b.squealWait > 0)
            return;
        b.squealWait = .85f / Max(.3f, cfg.squealPitch);
        if (who > 0)
            CitySound("citySqueal", cfg.squealVolume, cfg.squealPitch, who - 1);
        else
        {
            Vector3 spot = CarFloor + bikeAt + Vector3.up * .3f;
            SoundAt("citySqueal", cfg.squealVolume, spot.x, spot.y, spot.z, cfg.squealPitch);
        }
    }

    /// <summary>Bremse des Motorrads. force: Verzögerung durch die Bremse (m/s²), auf Rampen bleibt nichts liegen.</summary>
    void BikeBrakeStep(float force, float slope, float dt)
    {
        bool hard = force >= cfg.brakeHard && bikeSpeed > 0 && slope == 0 && !BikeBusy;
        // Der Belag des Highways liegt 4 cm höher, das Schrottfeld 2 cm
        float road = bike == Bike.Highway ? .04f : bike == Bike.City ? 0 : .025f;
        BrakeStep(0, hard, bikeAt + Vector3.up * road, BikeYaw, bikeSpeed, .8f * cfg.vehicleScale, 0, dt);
    }

    // ---------------------------------------------------------------- Fahrzeuge der Stadt

    readonly float[] paradePace = new float[6];
    float flairWait = 8;

    /// <summary>
    /// Tempo nach einem Schritt. room: freier Weg bis zum Haltepunkt, unendlich = frei. Gebremst wird nur so stark wie
    /// nötig.
    /// </summary>
    float CarPace(float pace, float goal, float room, float gain, float dt, out float force)
    {
        force = 0;
        if (float.IsInfinity(room) && pace <= goal)
            return Mathf.MoveTowards(pace, goal, gain * dt);
        force = float.IsInfinity(room) ? 3 : Mathf.Clamp(pace * pace / (2 * Max(.3f, room)), 1.5f, cfg.carBraking);
        return Mathf.MoveTowards(pace, float.IsInfinity(room) ? goal : 0, force * dt);
    }

    void CarBrakeStep(int car, float force, float dt)
    {
        StreetCar(car, out Vector3 at, out float turn, out float pace, out string model);
        BrakeStep(car + 1, force >= cfg.brakeHard, at, turn, pace, (model == "luxLimo" ? 2.2f : 1.35f) * cfg.vehicleScale, .8f * cfg.vehicleScale, dt);
    }

    // Haltestellen der Limousinen am Hub, Weg auf der Rundfahrt: rechts bei c 114, links bei c 108
    static readonly float[] ShuttleStops = { 94, 130 + Mathf.PI * 7 + 42 };
    readonly float[] shuttleWait = new float[6]; // s, die sie noch steht
    readonly int[] shuttleLast = { -1, -1, -1, -1, -1, -1 };

    /// <summary>Shuttle-Halt: Liefert den Weg bis zur nächsten Haltestelle, 0 = sie steht dort gerade.</summary>
    float ShuttleRoom(int i, float dt)
    {
        if (cfg.shuttleStay <= 0)
            return float.PositiveInfinity;
        if (shuttleWait[i] > 0)
        {
            shuttleWait[i] -= dt;
            return 0;
        }
        for (int s = 0; s < ShuttleStops.Length; s++)
        {
            float left = Mathf.Repeat(ShuttleStops[s] - paradeAt[i], ParadeLength);
            if (s == shuttleLast[i] || left > paradePace[i] * paradePace[i] / 3 + .6f)
                continue;
            if (paradePace[i] > .1f || left > .8f)
                return left;
            (shuttleWait[i], shuttleLast[i]) = (cfg.shuttleStay, s);
            return 0;
        }
        return float.PositiveInfinity;
    }

    /// <summary>Fahrspur der Parade: Sie hält vor dem Motorrad, hinter dem Wagen davor und an den Haltestellen.</summary>
    void DriveParade(int i, float front, float lateral, float dt)
    {
        float room = front > 0 && front < 9 && lateral < 2.2f ? Max(0, front - 5) : float.PositiveInfinity;
        bool touching = front > 0 && front < 4.6f && lateral < 2.2f;
        const float Halt = 8.2f; // zwei Limousinen Stoßstange an Stoßstange brauchen 7,3 m
        for (int k = 0; k < ParadeCount; k++)
        {
            float ahead = Mathf.Repeat(paradeAt[k] - paradeAt[i], ParadeLength);
            if (k == i || ahead > ParadeLength / 2)
                continue;
            if (ahead < Halt + paradePace[i] * paradePace[i] / 7 + .3f)
                room = Min(room, Max(0, ahead - Halt));
            touching |= ahead < Halt - .3f;
        }
        room = Min(room, ShuttleRoom(i, dt));
        // Wer gerade noch ihre Spur kreuzt, darf erst hinüber, auch das Kind dahinter
        var (here, facing) = Parade(paradeAt[i]);
        var ahead_ = new Vector2(Sin(facing * Mathf.Deg2Rad), Cos(facing * Mathf.Deg2Rad));
        void Crossing(Vector3 other)
        {
            Vector2 gap = new Vector2(other.x, other.z) - here;
            float away = Vector2.Dot(gap, ahead_);
            if (other.y < 1 && away > 0 && away < 10 && Abs(gap.x * ahead_.y - gap.y * ahead_.x) < 2)
                room = Min(room, Max(0, away - (i < 2 ? 5.6f : 4.6f)));
        }
        for (int k = 0; k < ErrandCount; k++)
            if (errands[k].phase != 0)
            {
                Crossing(errands[k].at);
                if (errands[k].kid != null)
                    Crossing(errands[k].kidAt);
            }
        paradePace[i] = CarPace(paradePace[i], CornerLimit(cfg.cityParadePace, paradeAt[i], true), room, 2.5f, dt, out float force);
        if (touching)
            paradePace[i] = 0; // letzte Sicherung, sonst stünde er im Vordermann oder das Motorrad im Kühler
        CarBrakeStep(i, force, dt);
        paradeAt[i] += paradePace[i] * dt;
    }

    /// <summary>Freier Weg eines Wagens auf der Spur bis zum Haltepunkt vor dem nächsten Hindernis.</summary>
    float ErrandRoom(Errand me, Vector3 way, out bool touching)
    {
        float room = float.PositiveInfinity,
            sight = me.pace * me.pace / 7 + .5f; // reicht für eine sanfte Bremsung
        bool close = false;
        void Look(Vector3 other, float halt, float least)
        {
            Vector3 gap = other - me.at;
            if (Abs(gap.y) >= 2 || gap.magnitude <= .1f)
                return;
            float ahead = Vector3.Dot(gap, way),
                aside = Abs(gap.x * way.z - gap.z * way.x);
            bool near = gap.magnitude < halt && ahead / gap.magnitude > .7f,
                coming = ahead > 0 && ahead < halt + sight && aside < 1.9f;
            if (!near && !coming)
                return;
            room = Min(room, Max(0, ahead - halt));
            close |= near && ahead < least;
        }
        for (int i = 0; i < ErrandCount; i++)
            if (errands[i] != me)
            {
                Look(errands[i].at, 6.5f, 5.2f);
                if (errands[i].kid != null)
                    Look(errands[i].kidAt, 5, 3.9f);
            }
        // In der unteren Kehre läuft die Parade außen herum: Wer dort auf der Spur ist, kann sie nie treffen
        bool inside = me.phase == 0 && me.at.z < LaneFrom + .5f;
        for (int i = 0; i < ParadeCount && !inside; i++)
        {
            var (at, _) = Parade(paradeAt[i]);
            Look(new Vector3(at.x, 0, at.y), 5, 4.8f);
        }
        Vector2 here = BikeInCity;
        Look(new Vector3(here.x, bikeAt.y / CityScale, here.y), 4.5f, 3.6f);
        touching = close;
        return room;
    }

    /// <summary>Ab und zu gibt ein Wagen an: Er sprintet los und steigt dann voll in die Bremse.</summary>
    void TickFlair(float dt)
    {
        flairWait -= dt;
        if (flairWait > 0)
            return;
        flairWait = Max(2, cfg.carShowEvery) * (.7f + .6f * Scatter(++cityDraws * 11));
        if (!CarFlair())
            flairWait = 1; // gerade hat keiner freie Bahn
    }

    bool CarFlair()
    {
        Errand pick = null;
        float near = 70;
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand e = errands[i];
            float gap = StreetGap(i + 6);
            var (_, facing) = Lane(e.round);
            Vector3 way = Quaternion.Euler(0, facing, 0) * Vector3.forward;
            // Nur auf freier Gerade und nicht kurz vor der Abzweigung
            // Platz für den ganzen Sprint samt Bremsweg, sonst bremst er vorher sanft ab
            float kept = e.pace;
            e.pace = 2.05f * cfg.errandDrive;
            bool open = float.IsInfinity(ErrandRoom(e, way, out _));
            e.pace = kept;
            bool free = e.phase == 0 && gap < near && open
                && Mathf.Repeat(e.round, LaneStraight + LaneBend) < LaneStraight - 32
                && e.kid == null // mit Kind rast niemand
                && (e.goal < 0 || Mathf.Repeat(GoalTurnOff(e.goal) - e.round, LaneRound) > 32);
            if (free)
                (pick, near) = (e, gap);
        }
        if (pick == null)
            return false;
        pick.flair = 1.3f;
        CitySound("cityShift", cfg.shiftVolume, cfg.shiftPitch, errands.IndexOf(pick) + 6);
        return true;
    }

    /// <summary>Ein Schritt auf der Fahrspur. Liefert den gefahrenen Weg.</summary>
    float DriveErrand(Errand e, int index, Vector3 way, float dt)
    {
        float room = ErrandRoom(e, way, out bool touching);
        bool blocked = !float.IsInfinity(room);
        if (blocked)
            e.flair = 0;
        if (e.flair > 0)
        {
            e.flair -= dt;
            e.skids = e.flair <= 0;
        }
        float before = e.pace,
            force;
        if (e.skids && !blocked)
        {
            force = cfg.carBraking;
            e.pace = Mathf.MoveTowards(e.pace, 0, force * dt);
            e.skids = e.pace > 1;
        }
        else
        {
            e.skids = false;
            e.pace = CarPace(e.pace, CornerLimit(cfg.errandDrive * (e.flair > 0 ? 1.7f : 1),e.round,false), room, e.flair > 0 ? 8 : 4, dt, out force);
        }
        if (touching)
            e.pace = 0;
        CarBrakeStep(index + 6, before > e.pace ? force : 0, dt);
        if (e.pace > .05f || !blocked)
            e.held = 0;
        else if ((e.held += dt) >= 6)
        {
            // Zwei warten aufeinander: ein Stück weiterrücken, damit niemand hängen bleibt
            e.held = 0;
            return cfg.errandDrive * dt;
        }
        return e.pace * dt;
    }

    // ---------------------------------------------------------------- Darstellung

    static readonly string[] TyreClouds = { "tyreSmokeA", "tyreSmokeB", "tyreSmokeC" };

    void DrawBrakes(Vector3 floor)
    {
        float lasts = Max(.5f, cfg.brakeMarkLasts);
        for (int i = brakeMarks.Count - 1; i >= 0; i--)
        {
            BrakeMark m = brakeMarks[i];
            float age = (clock - m.born) / lasts;
            if (age >= 1 || age < 0)
                continue;
            Vector3 at = floor + m.at;
            if (Dist(at.x - cx, at.z - cz) > SightRange(Sight.Effect) || !InView(at.x, at.z, 2))
                continue;
            // Vier Modelle von frisch bis fast weg, am Ende wird die Spur schmal
            string id = "brakeMark" + Mathf.Clamp(Whole(age * 4), 0, 3);
            Quaternion turn = Quaternion.Euler(0, m.turn, 0);
            var size = new Vector3((m.track > 0 ? 1 : .7f) * Sat((1 - age) * 8), 1, Min(1, m.size) * 1.04f);
            // Ein Millimeter Abstand je Stück, sonst flimmern überlappende Enden
            at.y += .001f * (i & 3);
            for (int s = m.track > 0 ? -1 : 1; s <= 1; s += 2)
                ExtraPiece(id, at + turn * new Vector3(m.track * s, 0, 0), turn, size);
        }
        foreach (TyrePuff p in tyrePuffs)
        {
            float age = (clock - p.born) / Max(.1f, cfg.brakeSmokeTime);
            if (age >= 1 || age < 0)
                continue;
            float far = 1 - (1 - age) * (1 - age); // erst schnell, dann treibt sie nur noch
            ExtraPiece(
                TyreClouds[p.seed % 3],
                floor + p.at + p.drift * (far * .5f * cfg.brakeSmokeTime),
                Quaternion.Euler(20 * age, p.seed * 67 + 60 * age, 30 * age),
                Vector3.one * (cfg.brakeSmokeSize * (.35f + 1.15f * far) * Sat((1 - age) * 2.2f))
            );
        }
        foreach (TyrePuff p in tyreCrumbs)
        {
            float t = clock - p.born;
            if (t >= 5 || t < 0)
                continue;
            float land = p.drift.y / 4.9f, // ab hier liegt er
                fly = Min(t, land);
            Vector3 at = p.at + new Vector3(p.drift.x * fly, 0, p.drift.z * fly);
            at.y += Max(-.09f, p.drift.y * fly - 4.9f * fly * fly - .09f * fly / land);
            ExtraPiece((p.seed & 1) == 0 ? "rubberCrumbA" : "rubberCrumbB", floor + at, Quaternion.Euler(fly * 700, p.seed * 50, fly * 400), Vector3.one * (1.4f * Sat((5 - t) * 2)));
        }
    }
}
