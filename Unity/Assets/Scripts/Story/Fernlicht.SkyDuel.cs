using System.Collections.Generic;
using UnityEngine;

// Flug von der Burg zum Horizont: durch bunte Wolken, vorbei an Drachen in anderen Farben. Unterwegs greift der
// Eisdrache an, auf ihm sitzt der Inuit und hilft. Der Kampf endet als Bruchlandung auf dem schwebenden
// Wasserplaneten. Alles folgt dem zurückgelegten Anteil der Flugbahn. Regler: Debug-Seite "Dragon Duel".
public sealed partial class Fernlicht
{
    float DuelStarts => Min(.89f,cfg.skyArrival*.01f);
    float DuelClose => Mathf.Clamp(cfg.skyBattle*.01f,DuelStarts+.015f,.91f);
    float StrikePart => Mathf.Clamp(cfg.skyStrike*.01f,DuelClose+.015f,.93f);
    float ReachPart => Mathf.Clamp(cfg.skyReach*.01f,StrikePart+.015f,.95f);
    float SlipPart => Mathf.Clamp(cfg.skySlip*.01f,ReachPart+.015f,.97f);
    float DuelFalls => Mathf.Clamp(cfg.skyPlunge*.01f,SlipPart+.015f,.99f);
    const float SeaTop = 10; // Wasserspiegel des Planeten
    const int SkyDrakes = 5,
        CloudHues = 7,
        SkyClouds = 90;

    /// <summary>Drache einer anderen Farbe, dem man unterwegs begegnet.</summary>
    class SkyDrake
    {
        public readonly Drake drake = new Drake();
        public float meet; // Anteil der Flugbahn, an dem man ihn trifft
        public float side; // Abstand zur Seite (m)
        public float high;
        public float pace; // über 0 fliegt er mit, unter 0 kommt er entgegen
        public bool roared;
    }

    readonly SkyDrake[] skyDrakes = new SkyDrake[SkyDrakes];
    readonly Vector4[] skyClouds = new Vector4[SkyClouds]; // Ort und Größe
    readonly bool[] cloudGone = new bool[SkyClouds];
    readonly Drake iceDrake = new Drake { style = StyleIce };
    string[] cloudPaints;
    Vector3 iceAt; // Lage neben dem Burgdrachen: rechts, oben, vorne (m)
    float iceFlap;
    int duelBeat; // Nummer des Schlagwechsels
    float duelBeatPart;
    float duelTime; // Sekunden im Kampf
    float riderShot = 9; // Sekunden seit dem letzten Schuss des Inuit
    Vector3 riderGun; // Mündung seiner Waffe

    static readonly Color[] CloudTints =
    {
        new Color(1, .62f, .78f),
        new Color(.72f, .6f, 1),
        new Color(.5f, .86f, 1),
        new Color(1, .82f, .45f),
        new Color(.55f, .95f, .75f),
        new Color(1, .56f, .42f),
        new Color(.98f, .98f, 1),
    };

    void ResetSkyDuel()
    {
        if (dragonAct == DragonDuels)
            dragonAct = DragonNone;
        ClearSky();
        duelTime = 0;
        riderShot = 9;
    }

    float DuelPart => Sat(dragonWay / Max(1, PathLength));

    /// <summary>Ab dem Griff am höchsten Punkt bis zum Aufschlag.</summary>
    void StartSkyFlight()
    {
        Vector3 from = dragonAt;
        PlanPath(
            new List<Vector3>
            {
                from,
                new Vector3(RealmX + 4, from.y + 6, 70),
                new Vector3(RealmX - 26, from.y + 18, 260),
                new Vector3(RealmX + 30, from.y + 26, 480),
                new Vector3(RealmX - 22, from.y + 30, 720),
                new Vector3(RealmX + 24, from.y + 26, 960),
                new Vector3(RealmX - 14, from.y + 40, 1190),
                new Vector3(RealmX + 6, from.y + 44, 1390),
                new Vector3(RealmX, from.y + 20, 1560),
                new Vector3(RealmX, SeaTop + 3, SeaZ - 6),
            }
        );
        dragonPace = 6;
        dragonGrip = 1;
        ClearSky();
        duelBeat = -1;
        duelTime = 0;
        riderShot = 9;
        iceAt = new Vector3(46, -26, -34);
        for (int i = 0; i < SkyDrakes; i++)
            skyDrakes[i] = new SkyDrake
            {
                meet = .06f + .066f * i,
                side = (i % 2 == 0 ? 1 : -1) * (9.5f + 2 * (i % 3)),
                high = -2 + 3 * Sin(i * 2.3f),
                pace = i == 2 ? -.25f : .7f + .05f * (i % 3),
                drake =
                {
                    style = StyleEmber + i,
                    flap = i * .37f,
                    size = .9f + .1f * (i % 3),
                },
            };
        for (int i = 0; i < SkyClouds; i++)
        {
            // Jede dritte liegt auf der Flugbahn, die anderen daneben
            float along = PathLength * (.03f + .86f * i / SkyClouds),
                turn = i * 2.4f,
                far = i % 3 == 0 ? 3 : 16 + 26 * Scatter(i);
            Vector3 at = PathPoint(along);
            skyClouds[i] = new Vector4(
                at.x + Sin(turn) * far,
                at.y + Cos(turn) * far * .6f - 2,
                at.z,
                i % 3 == 0 ? 1.3f + .5f * Scatter(i + 5) : 2 + 2.4f * Scatter(i + 5)
            );
            cloudGone[i] = false;
        }
        StartStory(StoryFlight);
        Remark("feedback.snatched", 2.6f);
    }

    void TickSkyDuel(float dt)
    {
        dt *= FlightTempo();
        float part = DuelPart,
            top = Max(12, cfg.duelSpeed);
        dragonPace = Mathf.MoveTowards(dragonPace, part > DuelFalls ? top * 1.25f : top, dt * 14);
        FollowPath(dt);
        FlightAccents(part, DuelPart, dt);
        invul = Max(invul, 1);
        v = -1;
        StormStep(dt,part);
        TickSkyDrakes(dt);
        TickSkyClouds();
        TickSkyRoars(dt);
        if (part > DuelStarts)
            TickIceDragon(dt, part);
        if (part >= 1)
            CrashIntoSea();
    }

    void TickSkyDrakes(float dt)
    {
        foreach (SkyDrake s in skyDrakes)
        {
            float gap = dragonWay - s.meet * PathLength;
            Vector3 anchor = PathPoint(s.meet * PathLength),
                way = PathPoint(s.meet * PathLength + 6) - anchor;
            way.y = 0;
            way.Normalize();
            var right = new Vector3(way.z, 0, -way.x);
            Drake d = s.drake;
            d.at =
                anchor
                + way * (gap * s.pace)
                + right * (s.side + 3 * Sin(clock * .7f + s.meet * 40))
                + Vector3.up * (s.high + 2 * Sin(clock * .9f + s.meet * 70));
            d.dir = Atan2(way.x, way.z) + (s.pace < 0 ? 3.1415927f : 0);
            d.bank = .22f * Sin(clock * .7f + s.meet * 40 + 1.5f);
            d.flap += dt * (.7f + .25f * Sin(clock * .5f + s.meet * 30));
            float near = Vector3.Distance(d.at, dragonAt);
            d.growl = Mathf.MoveTowards(
                d.growl,
                s.roared && near < 60 && near > 9 ? 1 : 0,
                dt * 2.2f
            );
            if (s.roared || near > 46)
                continue;
            s.roared = true;
            SoundAt(
                d.style == StyleMoon || d.style == StyleBloom ? "dragonCry"
                    : d.style == StyleStorm ? "dragonGrowl"
                    : "dragonRoar",
                1.2f * cfg.dragonVolume,
                d.at.x,
                d.at.y,
                d.at.z
            );
        }
    }

    /// <summary>Fliegt der Drache durch eine Wolke, zerstiebt sie und färbt kurz das Bild.</summary>
    void TickSkyClouds()
    {
        for (int i = 0; i < SkyClouds; i++)
        {
            Vector4 c = skyClouds[i];
            if (cloudGone[i] || Abs(c.z - dragonAt.z) > 9)
                continue;
            if (Vector3.Distance(c, dragonAt) > 4.4f * c.w)
                continue;
            cloudGone[i] = true;
            Color tint = CloudTints[i % CloudHues];
            storyVeil = new Color(tint.r, tint.g, tint.b, mild ? .2f : .5f);
            Sound("cloudRush", .5f * cfg.dragonVolume);
        }
    }

    /// <summary>Der Eisdrache kommt von rechts unten, drängt den Burgdrachen ab und speit Eiskristalle.</summary>
    void TickIceDragon(float dt, float part)
    {
        if (duelTime <= 0)
        {
            SoundAt("iceRoar", 1.4f * cfg.dragonVolume, dragonAt.x, dragonAt.y, dragonAt.z);
            Remark("feedback.inuitRides", 3.4f);
        }
        duelTime += dt;
        riderShot += dt;
        iceFlap += dt * 1.15f;
        float arrive = Curve(Sat((part - DuelStarts) / (DuelClose - DuelStarts))),
            tangled = Curve(Sat((part - DuelFalls) / .04f)),
            slam = 0;
        if (arrive >= 1)
        {
            float beat = Max(.8f, cfg.duelBeat),
                t = duelTime / beat;
            int now = Whole(t);
            duelBeatPart = t - now;
            slam = Sin(Sat((duelBeatPart - .25f) / .5f) * 3.1415927f);
            if (now != duelBeat)
            {
                duelBeat = now;
                if (part < ReachPart && tangled < .5f && now % 3 == 1)
                {
                    riderShot = 0;
                    LaserShot(cfg.laserRide);
                }
            }
            if (Crossed(dt, beat, .5f))
                DuelHit(tangled);
        }
        float mean = Lerp(cfg.duelGap, Min(cfg.duelGap, cfg.duelNear), Smooth01((part-DuelClose)/(ReachPart-DuelClose)));
        Vector3 goal = new Vector3(
            Max(2.8f, mean - (mean - 3) * .68f * slam * cfg.duelBlow),
            Lerp(.6f + 1.2f * Sin(duelTime * .8f), 1.6f, tangled),
            Lerp(1.5f + Sin(duelTime * .6f), .4f, tangled)
        );
        // Der Reiter muss die Schulter der getragenen Figur erreichen können.
        float saddle = cfg.dragonSize * cfg.iceDragonSize;
        goal = Vector3.Lerp(goal,new Vector3(1.05f,-ClawBelow-ClawHeight+1.75f-1.6f*saddle,-.72f*saddle),RescueBlend);
        iceAt = Vector3.Lerp(iceAt, goal, Sat(dt * (arrive < 1 ? 1.4f : 6)));
        if (tangled > 0)
            shake = Max(shake, .1f * tangled);
    }

    /// <summary>Der Schlagwechsel hat gerade die Stelle at (0 bis 1) überschritten.</summary>
    bool Crossed(float dt, float beat, float at) =>
        duelBeatPart >= at && duelBeatPart - dt / beat < at;

    void DuelHit(float tangled)
    {
        bool claws = duelBeat % 2 == 0;
        Vector3 at = Vector3.Lerp(dragonAt, IceDragonAt(), .5f);
        shake = Max(shake, .2f);
        Sound(claws ? "dragonClaw" : "iceShards", .9f * cfg.dragonVolume);
        Sound(claws ? "dragonGrowl" : "iceRoar", .55f * cfg.dragonVolume);
        Burst(at.x, at.y, at.z, claws ? "kitGlowSpark" : "flake", 16, .2f);
        Burst(at.x, at.y, at.z, "iceShard", 9, .4f);
        if (tangled > .5f)
            Sound("dragonCry", .6f * cfg.dragonVolume);
    }

    /// <summary>Wie weit der Eisdrache den Burgdrachen wegdrückt, 0 bis 1.</summary>
    float DuelPush => Sat((13 - iceAt.x) / 9);

    Vector3 IceDragonAt()
    {
        Quaternion turn = Rotation(dragonDir, 0, 0);
        return dragonAt + turn * iceAt;
    }

    /// <summary>Haltung des Burgdrachen im Kampf: Er lehnt sich dagegen, schlägt mit den Krallen und brüllt.</summary>
    void ShapeDuelDragon(Drake d)
    {
        if (Swimming)
        {
            ShapeDrowning(d, 0);
            return;
        }
        d.reach = 1;
        if (story != StoryFlight || duelTime <= 0)
            return;
        float push = DuelPush,
            tangled = Curve(Sat((DuelPart - DuelFalls) / .04f));
        bool claws = duelBeat % 2 == 0;
        d.bank += -.5f * push + tangled * (.9f * Sin(duelTime * 3.1f));
        d.pitch += .3f * tangled * Sin(duelTime * 2.3f);
        d.look = .75f * push;
        d.growl = Max(d.growl, Sat(1.2f - Abs(duelBeatPart - .45f) * 4));
        if (claws)
            d.swipe = Sin(Sat((duelBeatPart - .25f) / .45f) * 3.1415927f);
    }

    /// <summary>Die Drachen schlagen auf dem Wasserplaneten ein.</summary>
    void CrashIntoSea()
    {
        greenDragonLost = true;
        BreakMast();
        flashWhite = flashes ? 1 : .15f;
        Sound("bigSplash", 1.1f * cfg.dragonVolume);
        Sound("crash", .6f);
        shake = .3f;
        EnterSea();
    }

    // ---------------------------------------------------------------- Kamera und Darstellung

    /// <summary>Kamera auf der Reise, je Bild.</summary>
    void FollowStory()
    {
        if (story != StoryFlight || state != StatePlaying)
            return;
        float dt = Mathf.Clamp(clock - lastCameraTime, 0, .1f),
            duel =
                Curve(Sat((DuelPart - DuelStarts) / .05f))
                * (1 - Curve(Sat((DuelPart - DuelFalls) / .06f)));
        // Im Kampf von links hinten, damit beide Drachen im Bild sind
        yaw += Delta(dragonDir + .34f * duel - yaw) * Sat(dt * 1.6f);
        pitch = Lerp(pitch, Lerp(.1f, .3f, Sat((DuelPart - DuelFalls) * 8)), Sat(dt * .9f));
    }

    void DrawSkyDuel()
    {
        if (Swimming)
        {
            DrawDrowned();
            return;
        }
        if (story != StoryFlight)
            return;
        BeginFar();
        DrawDuelWeather();
        DrawSeaGlobe();
        DrawColouredClouds();
        foreach (SkyDrake s in skyDrakes)
            if (Vector3.Distance(s.drake.at, dragonAt) < 260)
                DrawDrake(s.drake);
        if (duelTime > 0)
            DrawIceDragon();
        EndFar();
    }

    /// <summary>Alles bis EndFar leuchtet durch den Nebel, sonst sähe man am Himmel nur bis 60 m.</summary>
    void BeginFar()
    {
        skyBlock ??= new MaterialPropertyBlock();
        skyBlock.SetFloat("_GlowRange", 900);
        skyBlock.SetFloat("_CanisterShow", .93f);
        forcedGlow = skyBlock;
    }

    void EndFar() => forcedGlow = null;

    /// <summary>Der Wasserplanet von außen. Sein höchster Punkt ist der Wasserspiegel des Startbeckens.</summary>
    void DrawSeaGlobe()
    {
        const float radius = 70;
        float grow = Curve(Sat((DuelPart - .3f) / .2f));
        if (grow <= 0)
            return;
        var at = new Vector3(RealmX, SeaTop - radius, SeaZ);
        Obj("seaGlobe", at.x, at.y, at.z, clock * .02f, radius * grow);
        Obj("seaIsles", at.x, at.y, at.z, clock * .02f, radius * grow);
        DrawGlow(at, radius * 3.4f * grow, .3f, new Color(.3f, .85f, 1));
    }

    void DrawColouredClouds()
    {
        if (cloudPaints == null)
        {
            cloudPaints = new string[CloudHues];
            for (int i = 0; i < CloudHues; i++)
            {
                Color tint = CloudTints[i];
                cloudPaints[i] = Repaint("cloud", i, c =>
                    Color.Lerp(tint * .8f, tint, c.grayscale)
                );
            }
        }
        for (int i = 0; i < SkyClouds; i++)
        {
            Vector4 c = skyClouds[i];
            if (cloudGone[i] || c.z < cz - 20 || c.z > cz + 380)
                continue;
            // Wolken, in denen die Kamera steckt, lösen sich auf
            float gap = Vector3.Distance(c, new Vector3(cx, cy, cz)),
                size = c.w * cfg.cloudSize * (DuelPart >= DuelStarts ? cfg.skyCloud : 1) * Curve(Sat((gap - 4.6f * c.w) / (2.2f * c.w)));
            if (size <= .01f)
                continue;
            Put(cloudPaints[i % CloudHues], c.x, c.y, c.z, i, 0, 0, size, size * .8f, size, false);
        }
    }

    void DrawIceDragon()
    {
        Drake d = iceDrake;
        float tangled = Curve(Sat((DuelPart - DuelFalls) / .04f));
        bool spits = duelBeat % 2 == 1;
        d.at = IceDragonAt();
        d.dir = dragonDir - .12f * DuelPush;
        d.pitch = dragonPitch + .2f * tangled * Sin(duelTime * 2.7f);
        d.bank = dragonBank + .45f * DuelPush + tangled * .8f * Sin(duelTime * 2.9f + 1);
        d.flap = iceFlap;
        d.look = -.7f * DuelPush;
        d.reach = 0;
        d.growl = spits || duelTime < 1.6f ? Sat(1.3f - Abs(duelBeatPart - .45f) * 3) : .1f;
        d.size = cfg.dragonSize * cfg.iceDragonSize;
        if (RescueBlend>0)
        {
            // Der gemeinsame Griffpunkt bestimmt die letzte Annäherung des Sattels.
            Quaternion mount = Rotation(d.dir,d.pitch,d.bank);
            Quaternion lean = mount * Quaternion.Euler(cfg.riderLean*RescueBlend,-82*RescueBlend,0);
            Vector3 shoulder = mount * new Vector3(0,.62f,.72f)*d.size
                + lean * new Vector3(-.277f,.53f+.43f,0)*1.25f;
            Vector3 aimAt = RescueHand + Rotation(dragonDir,0,0)*new Vector3(.49f,.31f,-.08f);
            d.at = Vector3.Lerp(d.at,aimAt-shoulder,RescueBlend);
        }
        DrawDrake(d);
        DrawRider(d);
        if (RescueBlend > 0 || !spits || tangled > .5f)
            return;
        // Strahl aus Eiskristallen vom Maul zum Burgdrachen
        Quaternion turn = Rotation(d.dir, d.pitch, d.bank);
        Vector3 mouth = d.at + turn * new Vector3(-1.6f, 1.2f, 4.6f) * d.size,
            target = dragonAt + turn * new Vector3(.6f, .4f, 1.2f);
        float open = Sat((duelBeatPart - .15f) * 5) * Sat((.85f - duelBeatPart) * 5);
        for (int i = 0; i < 26; i++)
        {
            float t = Mathf.Repeat(i * .618f + clock * 2.4f, 1);
            Vector3 at =
                Vector3.Lerp(mouth, target, t)
                + new Vector3(Scatter(i) - .5f, Scatter(i + 30) - .5f, Scatter(i + 60) - .5f)
                    * (2.4f * t);
            parent = Matrix4x4.TRS(
                at,
                Quaternion.LookRotation(target - mouth) * Quaternion.Euler(90, 0, 200 * t + i),
                Vector3.one * (.5f * open * (.6f + Scatter(i + 9)))
            );
            Put("iceShard", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        DrawGlow(mouth, 3 * open, 1.1f * open, DrakeGlow[StyleIce]);
    }

    float inuitWaves; // er winkt mit dem linken Arm, 0 bis 1
    bool inuitRides; // der Inuit wird gerade auf dem Eisdrachen gezeichnet

    /// <summary>Der Inuit sitzt im Sattel auf dem Rücken und schießt auf den Burgdrachen.</summary>
    void DrawRider(Drake d)
    {
        Matrix4x4 body = Matrix4x4.TRS(
            d.at,
            Rotation(d.dir, d.pitch, d.bank),
            Vector3.one * d.size
        );
        parent = body * Matrix4x4.Translate(new Vector3(0, 1.02f, .72f));
        Put("iceSaddle", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float seat = hostSeat,
            pace = hostPace,
            aims = guardBlend,
            tip = guardPitch,
            shot = inuitBeamTimer;
        (hostSeat, hostPace, guardPitch) = (1, 0, 0);
        // Zuerst winkt er der Figur zu, danach wird gekämpft
        inuitWaves = Curve(Sat(duelTime * 1.5f)) * Curve(Sat(cfg.inuitWave - duelTime));
        guardBlend = Sat(1.5f - Abs(riderShot - .2f) * 1.4f) * (1 - inuitWaves);
        inuitBeamTimer = Max(0, .14f - riderShot);
        if (RescueBlend > 0) guardBlend = inuitBeamTimer = inuitWaves = 0;
        inuitRides = figureMoved = true;
        // Er dreht sich im Sattel zum Gegner nach links
        figureTurn = Matrix4x4.TRS(
            body.MultiplyPoint3x4(new Vector3(0, .62f, .72f)),
            Rotation(d.dir, d.pitch, d.bank)
                * Quaternion.Euler(cfg.riderLean*RescueBlend, -82 * Max(RescueBlend,Max(guardBlend, inuitWaves)), 0),
            Vector3.one * 1.25f
        );
        DrawInuit(0, 0, 0, 0);
        inuitRides = figureMoved = false;
        inuitWaves = 0;
        riderGun = guardMuzzle;
        (hostSeat, hostPace, guardPitch, guardBlend, inuitBeamTimer) = (
            seat,
            pace,
            tip,
            aims,
            shot
        );
        if (RescueBlend > 0 || riderShot > .16f)
            return;
        Beam(riderGun.x, riderGun.y, riderGun.z, dragonAt.x, dragonAt.y + .6f, dragonAt.z, .05f);
        DrawGlow(riderGun, 1.2f, 1.4f, new Color(.4f, .95f, 1));
    }
}
