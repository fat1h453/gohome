using System.Collections.Generic;
using UnityEngine;

// Der grüne Erddrache in Ritterrüstung. Angelockt von der neuen Antenne greift er die Figur mit den Krallen, fliegt mit
// ihr hoch über alle Biome und durch einen Lichtring ins Ritter-Universum (World/Fernlicht.KnightRealm.cs). Dort wartet
// er vor der Burg, neigt sich und trägt sie nach einem Sprung auf seinen Rücken zurück (Fernlicht.DragonMount.cs). Regler: Debug-Seite "Antenna and Dragon".
//
// Ablauf in dragonAct: DragonComes, DragonGrabs, DragonCarries (Rundflug bis zum Lichtring), DragonCrosses (auf der
// anderen Seite bis zur Landung), danach DragonRests im Ritter-Universum oder DragonLeaves zu Hause.
public sealed partial class Fernlicht
{
    const int DragonNone = 0,
        DragonComes = 1,
        DragonGrabs = 2,
        DragonCarries = 3,
        DragonCrosses = 4,
        DragonLeaves = 5,
        DragonRests = 6,
        DragonDuels = 7; // die Handlung führt ihn, siehe Story/Fernlicht.SkyDuel.cs
    const float ClawHeight = 1.42f, // hier greifen die Krallen die Schultern der Figur
        ClawBelow = 2.2f, // Krallen unter der Körpermitte des Drachen
        WaySpacing = 1.5f; // Abstand der Stützpunkte auf der Flugbahn (m)

    int dragonAct;
    float dragonTime; // Sekunden seit Beginn des Abschnitts
    Vector3 dragonAt; // Körpermitte
    float dragonDir;
    float dragonPitch;
    float dragonBank;
    float dragonFlap; // Ablauf des Flügelschlags
    float dragonPace; // Tempo auf der Flugbahn (m/s)
    float dragonGrip; // Krallen: 0 = offen, 1 = geschlossen
    float dragonView; // Kamera weicht für den Flug zurück, 0 bis 1
    float dragonWay; // zurückgelegter Weg auf der Bahn (m)
    float flashWhite; // weißes Bild beim Wechsel des Universums, 0 bis 1
    Vector3 dragonFrom; // Anfang des Anflugs oder Abflugs
    Vector3 dragonGate; // Mitte des Lichtrings
    float dragonGateDir;
    readonly List<Vector3> dragonPath = new List<Vector3>();
    bool realmVisited; // die Figur war schon im Ritter-Universum

    bool DragonBusy => dragonAct != DragonNone;

    /// <summary>Die Figur hängt in den Krallen und kann nichts tun.</summary>
    bool DragonHolds => dragonAct >= DragonGrabs && dragonAct <= DragonCrosses;

    void ResetDragon()
    {
        dragonAct = DragonNone;
        dragonView = dragonGrip = flashWhite = dragonOffer = 0;
        dragonRidden = dragonOffered = false;
        realmVisited = false;
        knightFolk.Clear();
        CallBackElves();
        ResetStory();
    }

    /// <summary>Der Drache greift nur zu, wenn die Figur frei auf ihren Füßen steht.</summary>
    bool DragonMayCome() =>
        state == StatePlaying
        && !DragonBusy
        && !InRealm
        && grounded
        && grapple <= 0
        && dialog == 0
        && !Visiting
        && !Flinging
        && apeEating < 0
        && jungleScene == SceneNone
        && !InIgloo(x, z, 6);

    void StartAct(int act)
    {
        dragonAct = act;
        dragonTime = 0;
    }

    /// <summary>Er kommt von hinten aus dem Himmel.</summary>
    void CallDragon()
    {
        if (greenDragonLost || mastBroken) return;
        dragonFrom = new Vector3(x - Sin(yaw + .5f) * 85, y + 58, z - Cos(yaw + .5f) * 85);
        dragonAt = dragonFrom;
        dragonDir = Atan2(x - dragonAt.x, z - dragonAt.z);
        dragonGrip = 0;
        StartAct(DragonComes);
        BeginMystery();
        Sound("dragonRoar", .75f * cfg.dragonVolume);
        Remark("feedback.dragon", 4);
        quakeTime = 0;
    }

    /// <summary>Zurück nach Hause, siehe MountDragon.</summary>
    void RideHome()
    {
        Sound("dragonRoar", .5f * cfg.dragonVolume);
        StartGrab();
    }

    void StartGrab()
    {
        dragonFrom = dragonAt;
        dragonRidden = false;
        StartAct(DragonGrabs);
        ResetBoost();
        keyFling = false;
        attack = delay = 0;
    }

    /// <summary>Platz der Körpermitte über der Figur, wenn die Krallen an ihren Schultern sind.</summary>
    Vector3 AboveFigure() => new Vector3(x, y + ClawHeight + ClawBelow, z);

    /// <summary>Ein Simulationsschritt des Drachen, solange er die Figur nicht trägt.</summary>
    void TickDragon(float dt)
    {
        flashWhite = Max(0, dragonAct == DragonCarries ? flashWhite : flashWhite - dt * .8f);
        dragonView = Mathf.MoveTowards(dragonView, Carried ? 1 : 0, dt * .7f);
        if (!DragonBusy)
            return;
        dragonTime += dt;
        TickQuake(dt);
        if (flyActive)
        {
            Cue(ExtraSound.RotorLoop,"rotorHum",dragonAt,true);
        }
        else { TickWings(dt); TickDragonVoice(dt); }
        switch (dragonAct)
        {
            case DragonComes:
            {
                float span = (flyActive ? cfg.flyApproach : Max(1.5f, cfg.dragonComeTime)),
                    t = Curve(Sat(dragonTime / span));
                Vector3 goal = AboveFigure() + Vector3.up * .5f,
                    middle = Vector3.Lerp(dragonFrom, goal, .55f) + Vector3.up * 6,
                    before = dragonAt;
                dragonAt = Vector3.Lerp(
                    Vector3.Lerp(dragonFrom, middle, t),
                    Vector3.Lerp(middle, goal, t),
                    t
                );
                Steer(dragonAt - before, dt);
                dragonGrip = 0;
                if (dragonTime < span)
                    return;
                if (grounded && grapple <= 0 && !Visiting && !Flinging && (!flyActive || ClearForPickup()))
                    StartGrab();
                break;
            }
            case DragonLeaves:
            {
                Vector3 before = dragonAt;
                float far = 4 * dragonTime + 3.2f * dragonTime * dragonTime;
                dragonAt =
                    dragonFrom
                    + new Vector3(Sin(dragonDir) * far, far * .62f, Cos(dragonDir) * far);
                Steer(dragonAt - before, dt);
                dragonGrip = Max(0, dragonGrip - dt * 3);
                if (dragonTime > (flyActive ? cfg.flyDepart : 7))
                { dragonAct = DragonNone; flyActive = false; }
                break;
            }
            case DragonRests:
            {
                // Er gleitet zu seinem Platz neben dem Weg und legt dort die Flügel an
                float t = Curve(Sat(dragonTime / 2.6f));
                Vector3 place = DragonBed(),
                    before = dragonAt;
                dragonAt =
                    Vector3.Lerp(dragonFrom, place, t) + Vector3.up * (2.2f * Sin(t * 3.1415927f));
                if (t < .98f)
                    Steer(dragonAt - before, dt);
                else
                    dragonDir +=
                        Delta(Atan2(x - dragonAt.x, z - dragonAt.z) - dragonDir) * Sat(dt * .7f);
                dragonGrip = Max(0, dragonGrip - dt * 2);
                TickDragonOffer(dt);
                break;
            }
        }
    }

    /// <summary>Blickrichtung, Neigung und Schräglage aus der Bewegung dieses Schritts.</summary>
    void Steer(Vector3 move, float dt)
    {
        float flat = Dist(move.x, move.z),
            speed = move.magnitude / dt;
        if (flyActive)
        {
            SteerRotor(flat, move, dt);
            return;
        }
        if (speed < .4f)
        {
            dragonPitch = Lerp(dragonPitch, 0, dt * 2);
            dragonBank = Lerp(dragonBank, 0, dt * 2);
            return;
        }
        float turn = flat > .0005f ? Delta(Atan2(move.x, move.z) - dragonDir) : 0;
        dragonDir += turn * Sat(dt * 3.4f);
        dragonPitch = Lerp(
            dragonPitch,
            Mathf.Clamp(-Atan2(move.y, flat), -.75f, .7f) * Sat(speed * .1f),
            dt * 3
        );
        dragonBank = Lerp(dragonBank, Mathf.Clamp(-turn * 1.5f, -.6f, .6f), dt * 2.4f);
    }

    /// <summary>Flügelschlag: kräftig beim Steigen, beim Gleiten nur ab und zu.</summary>
    void TickWings(float dt)
    {
        bool resting = dragonAct == DragonRests && dragonTime > 2.6f;
        if (resting || Swimming)
            return;
        float before = dragonFlap,
            rate = dragonAct == DragonGrabs
                ? 1.5f
                : Lerp(.55f, 1.35f, Sat(.4f - dragonPitch * 1.6f));
        dragonFlap += dt * rate;
        if (Whole(before + .6f) != Whole(dragonFlap + .6f))
            SoundAt("dragonWing", .8f * cfg.dragonVolume, dragonAt.x, dragonAt.y, dragonAt.z);
    }

    /// <summary>Bewegt die Figur mit dem Drachen. Ersetzt Travel, solange die Krallen sie halten.</summary>
    void CarryByDragon(float dt)
    {
        invul = Max(invul, 1);
        u = w = 0;
        v = -1;
        walkRate = 0;
        jump = tap = false;
        attack = Min(attack, 0);
        switch (dragonAct)
        {
            case DragonGrabs when dragonRidden:
                TickMount(dt);
                break;
            case DragonGrabs:
            {
                float t = Sat(dragonTime / (flyActive ? cfg.flyGrab : .75f));
                dragonAt = Vector3.Lerp(dragonFrom, AboveFigure(), Curve(t));
                dragonDir += Delta((InRealm ? 0 : dir) - dragonDir) * Sat(dt * 3);
                dragonPitch = Lerp(dragonPitch, 0, dt * 4);
                dragonBank = Lerp(dragonBank, 0, dt * 4);
                float was = dragonGrip;
                dragonGrip = Sat(t * 2.2f - 1.2f);
                if (was < .5f && dragonGrip >= .5f)
                {
                    if (flyActive) Cue(ExtraSound.ServoGrip,"domeSlide",HeroPoint);
                    else Sound("dragonGrab", .9f * cfg.dragonVolume);
                    shake = Max(shake, .16f);
                }
                if (t < 1)
                    return;
                PlanDeparture();
                StartAct(DragonCarries);
                dragonPace = 3;
                break;
            }
            case DragonCarries:
            {
                dragonPace = Mathf.MoveTowards(
                    dragonPace,
                    flyActive ? cfg.flyVelocity : cfg.dragonSpeed,
                    dt * (flyActive ? cfg.flyAccel : 9)
                );
                FollowPath(dt);
                float left = PathLength - dragonWay;
                flashWhite = Sat(1 - left / Max(6, dragonPace * .5f));
                if (left <= .1f)
                    CrossOver();
                break;
            }
            case DragonCrosses:
            {
                float left = PathLength - dragonWay;
                dragonPace = Mathf.Clamp(left * .55f, 1.6f, flyActive ? cfg.flyVelocity : cfg.dragonSpeed);
                FollowPath(dt);
                if (PathLength - dragonWay <= .12f || y <= H(x, z) + .03f)
                    SetDown();
                break;
            }
        }
    }

    float PathLength => (dragonPath.Count - 1) * WaySpacing;

    Vector3 PathPoint(float along)
    {
        float at = Mathf.Clamp(along / WaySpacing, 0, dragonPath.Count - 1.001f);
        int i = Whole(at);
        return Vector3.Lerp(dragonPath[i], dragonPath[i + 1], at - i);
    }

    void FollowPath(float dt)
    {
        dragonWay = Min(PathLength, dragonWay + dragonPace * dt);
        Vector3 before = dragonAt;
        dragonAt = PathPoint(dragonWay);
        Steer(dragonAt - before, dt);
        HangFigure();
        safeX = x;
        safeZ = z;
    }

    /// <summary>Die Figur hängt unter den Krallen und pendelt etwas nach.</summary>
    void HangFigure()
    {
        if (dragonRidden)
        {
            SeatFigure();
            return;
        }
        float tug = RescueBlend * cfg.riderPull - RescueRecoil * cfg.riderSnap;
        x = dragonAt.x + Cos(dragonDir) * tug;
        z = dragonAt.z - Sin(dragonDir) * tug;
        y = dragonAt.y - ClawBelow - ClawHeight;
        camY = y;
        dir = dragonDir;
        grounded = false;
    }

    /// <summary>Weiche Kurve durch die Wegpunkte in gleichmäßigen Schritten.</summary>
    void PlanPath(List<Vector3> stops)
    {
        dragonPath.Clear();
        dragonWay = 0;
        Vector3 last = stops[0];
        dragonPath.Add(last);
        for (int i = 0; i < stops.Count - 1; i++)
        {
            Vector3 a = stops[Mathf.Max(0, i - 1)],
                b = stops[i],
                c = stops[i + 1],
                d = stops[Mathf.Min(stops.Count - 1, i + 2)];
            int fine = Mathf.CeilToInt((c - b).magnitude * 2) + 2;
            for (int k = 1; k <= fine; k++)
            {
                float t = k / (float)fine;
                Vector3 at =
                    .5f
                    * (
                        2 * b
                        + (c - a) * t
                        + (2 * a - 5 * b + 4 * c - d) * (t * t)
                        + (3 * b - a - 3 * c + d) * (t * t * t)
                    );
                while ((at - last).magnitude >= WaySpacing)
                {
                    last = Vector3.MoveTowards(last, at, WaySpacing);
                    dragonPath.Add(last);
                }
            }
        }
        if (dragonPath.Count < 2)
            dragonPath.Add(last + Vector3.up * WaySpacing);
    }

    /// <summary>Flug bis zum Lichtring: zu Hause einmal über alle Biome, im Ritter-Universum über die Burg.</summary>
    void PlanDeparture()
    {
        var stops = new List<Vector3>
        {
            dragonAt,
            dragonAt + new Vector3(Sin(dir) * 5, 9, Cos(dir) * 5),
        };
        if (InRealm)
        {
            stops.Add(new Vector3(RealmX - 34, 26, 30));
            stops.Add(new Vector3(RealmX - 30, 40, -22));
            stops.Add(new Vector3(RealmX + 22, 52, -34));
            stops.Add(new Vector3(RealmX + 40, 66, 20));
            stops.Add(new Vector3(RealmX + 34, 82, 74));
        }
        else
        {
            // Im Kreis über die vier äußeren Biome, dann über den Dschungel in der Mitte
            float start = Atan2(x, z),
                high = flyActive ? Max(32,cfg.flyAltitude) : cfg.dragonHeight;
            for (int i = 1; i <= 9; i++)
            {
                float turn = start + i * .7f;
                stops.Add(new Vector3(Sin(turn) * 112, high + 7 * Sin(i * 1.9f), Cos(turn) * 112));
            }
            stops.Add(new Vector3(0, high + 8, 0));
            float away = start + 6.3f + 3.14f;
            stops.Add(new Vector3(Sin(away) * 60, high + 34, Cos(away) * 60));
        }
        PlanPath(stops);
        Vector3 end = dragonPath[dragonPath.Count - 1],
            into = end - dragonPath[Mathf.Max(0, dragonPath.Count - 6)];
        dragonGate = end;
        dragonGateDir = Atan2(into.x, into.z);
    }

    /// <summary>Durch den Lichtring: Im weißen Bild wechselt das Universum.</summary>
    void CrossOver()
    {
        bool home = InRealm;
        if (home)
            LeaveRealm();
        else
            EnterRealm();
        Vector3 goal = home ? HomeLanding() : new Vector3(RealmX, 0, 47);
        goal.y = H(goal.x, goal.z) + (dragonRidden ? DragonStand : ClawBelow + ClawHeight);
        var stops = home
            ? new List<Vector3>
            {
                new Vector3(-70, 92, 62),
                new Vector3(-46, 64, -14),
                new Vector3(8, 46, -44),
                new Vector3(44, 30, -4),
                new Vector3(goal.x + 16, goal.y + 13, goal.z + 12),
                goal,
            }
            : new List<Vector3>
            {
                new Vector3(RealmX + 24, 88, 118),
                new Vector3(RealmX - 42, 52, 46),
                new Vector3(RealmX - 46, 36, -20),
                new Vector3(RealmX + 6, 31, -48),
                new Vector3(RealmX + 48, 28, -6),
                new Vector3(RealmX + 36, 21, 44),
                new Vector3(RealmX + 6, 11, 62),
                goal,
            };
        PlanPath(stops);
        dragonAt = dragonPath[0];
        Vector3 way = dragonPath[1] - dragonPath[0];
        dragonDir = yaw = Atan2(way.x, way.z);
        dragonBank = 0;
        dragonGate = dragonAt;
        dragonGateDir = dragonDir;
        HangFigure();
        lastCameraTime = clock;
        flashWhite = 1;
        StartAct(DragonCrosses);
        Sound("skyPing", .6f);
    }

    /// <summary>Freier Platz vor dem Terminal am Wrack.</summary>
    Vector3 HomeLanding()
    {
        float gap = cfg.keyGap + 3;
        return new Vector3(
            terminal.x - Sin(terminal.a) * gap,
            0,
            terminal.z - Cos(terminal.a) * gap
        );
    }

    void SetDown()
    {
        if (dragonRidden)
            DismountDragon();
        else
        {
            y = H(x, z);
            grounded = true;
            v = 0;
            invul = 3;
            safeX = x;
            safeZ = z;
        }
        camY = y;
        dragonFrom = dragonAt;
        Sound("thump", .4f);
        Burst(x, y + .1f, z, "light", 14, .08f);
        landing.speed += 1.2f;
        if (InRealm)
        {
            if (flyActive)
            {
                returnStage = AtCourt;
                StartAct(DragonLeaves);
                realmGreeted = true;
                yaw = dir = Mathf.PI;
                if (cfg.queenNotice>0) Remark("story.queen",cfg.queenNotice);
            }
            else { StartAct(DragonRests); GreetVisitor(); }
        }
        else
        {
            StartAct(DragonLeaves);
            dragonDir = Atan2(Sin(dragonDir), Cos(dragonDir));
            dragonWait = -1;
        }
    }

    /// <summary>Die Kamera dreht sich mit in Flugrichtung, solange die Maus sie nicht wegdreht. Je Bild, nicht je Schritt.</summary>
    void FollowFlight()
    {
        if (dragonAct != DragonCarries && dragonAct != DragonCrosses || state != StatePlaying)
            return;
        float dt = Mathf.Clamp(clock - lastCameraTime, 0, .1f);
        // Beim Anflug auf die Burg halb zu ihr hinüber
        float wanted = InRealm
            ? dragonDir + .5f * Delta(Atan2(RealmX - x, -z) - dragonDir)
            : dragonDir;
        yaw += Delta(wanted - yaw) * Sat(dt * .9f);
        pitch = Lerp(pitch, dragonAct == DragonCarries ? .5f : .34f, Sat(dt * .6f)); // auf die Biome hinunter
    }

    /// <summary>Nebeldichte. Beim Flug lichtet er sich, damit man die Biome unter sich sieht.</summary>
    float ViewFog =>
        AtPort ? PortFog
        : InRealm && StoryPlace != PlaceCastle
            ? StoryFog
            : cfg.fog * Lerp(1, cfg.dragonFog, Curve(dragonView)) * ArrivalFog;

    float DragonCamera(float length) =>
        Lerp(length, Max(length, cfg.dragonCamera), Curve(dragonView));

    /// <summary>Haltung in den Krallen: Arme hoch an den Beinen des Drachen, die Beine baumeln.</summary>
    void PoseCarried()
    {
        if (OnDragon)
            PoseSaddle();
        if (!DragonHolds || dragonRidden || dragonAct == DragonGrabs && dragonGrip < .4f)
            return;
        for (int s = 0; s < 2; s++)
        {
            arms[s].swing.Aim(-2.75f + .06f * Sin(clock * 2 + s), 1);
            arms[s].elbow.Aim(-.35f, 1);
            arms[s].spread.Aim(.12f, 1);
        }
        torsoLean.Aim(.1f + .05f * Sin(clock * 1.7f), 1);
        headNod.Aim(.2f + .1f * Sin(clock * .6f), 1);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Ein Drache im Bild. Der Burgdrache, der Eisdrache und alle anderen teilen sich Modell und Bewegung.</summary>
    class Drake
    {
        public Vector3 at;
        public float dir,
            pitch,
            bank,
            flap,
            grip,
            folded, // 1 = Flügel angelegt am Boden
            look, // Kopf zur Seite
            growl, // Maul offen, 0 bis 1
            reach, // Beine: 0 = angezogen, 1 = halten etwas fest
            swipe, // Hieb mit den Krallen zur Seite, -1 bis 1
            bow, // verneigt sich und senkt den Kopf, 0 bis 1
            size = 1;
        public bool resting;
        public float settled; // am Boden: Beine stehen, 0 bis 1
        public int style; // Farbe und Effekt, siehe DrakeStyles in Story/Fernlicht.DrakeStyles.cs
    }

    readonly Drake ownDrake = new Drake();

    /// <summary>Der Burgdrache aus den Werten der Simulation und der Lichtring.</summary>
    void DrawDragon()
    {
        if (!DragonBusy)
            return;
        if (flyActive) { DrawDragonfly(); DrawDragonGate(); return; }
        Drake d = ownDrake;
        bool mounts = dragonRidden && dragonAct == DragonGrabs;
        float offer = Curve(dragonOffer);
        d.resting = dragonAct == DragonRests || mounts;
        d.at = dragonAt + Vector3.down * (.62f * offer);
        d.dir = dragonDir;
        d.pitch = dragonPitch + .2f * offer;
        d.bank = dragonBank + OfferLean * offer;
        d.bow = offer;
        d.flap = dragonFlap;
        d.grip = dragonGrip;
        d.size = cfg.dragonSize;
        d.folded =
            mounts ? 1 - Curve(Sat((dragonTime - MountSeconds) / .7f))
            : d.resting ? Curve(Sat((dragonTime - 1.7f) / 1.4f))
            : 0;
        d.settled = d.resting ? Max(d.folded, Curve(Sat(dragonTime / 2.2f))) : 0;
        d.look = d.resting
            ? Mathf.Clamp(Delta(Atan2(x - dragonAt.x, z - dragonAt.z) - dragonDir), -.9f, .9f)
            : dragonBank * -.6f;
        d.growl =
            Sat(1 - Abs(dragonTime - .5f) * 1.4f)
            * (dragonAct == DragonComes || dragonAct == DragonGrabs ? 1 : 0);
        d.reach =
            dragonAct == DragonComes
                ? Curve(Sat((dragonTime / Max(1.5f, cfg.dragonComeTime) - .6f) * 3))
            : dragonAct == DragonLeaves ? Sat(1 - dragonTime)
            : dragonRidden && !mounts ? 0
            : 1;
        d.swipe = 0;
        if (dragonAct == DragonDuels)
            ShapeDuelDragon(d);
        DrawDrake(d);
        DrawDragonGate();
    }

    /// <summary>Drachenteile. Modelle: Blender/build_realm_models.py, Funktion dragon.</summary>
    void DrawDrake(Drake d)
    {
        BeginBright();
        string[] paint = DrakePaint(d.style);
        float folded = d.folded,
            t = d.flap * 6.2831853f,
            flap = Sin(t) * (1 - folded),
            late = Sin(t - .9f) * (1 - folded),
            breath = Sin(clock * 1.5f),
            size = d.size;
        var body = Matrix4x4.TRS(
            d.at + Vector3.up * (.03f * breath * folded - .22f * flap * (1 - folded)),
            Rotation(d.dir, d.pitch, d.bank),
            Vector3.one * size
        );
        void Piece(int part, Matrix4x4 pose)
        {
            parent = pose;
            Put(paint[part], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        Piece(DrakeBody, body);

        // Hals: fünf Glieder im Bogen nach oben, der Kopf bleibt waagerecht und schaut zur Figur oder nach vorne
        Matrix4x4 link =
            body
            * Matrix4x4.TRS(
                new Vector3(0, .12f, 1.5f),
                Rotation(0, -.5f - .2f * folded + .72f * d.bow, 0),
                Vector3.one
            );
        float lifted = -.5f - .2f * folded + .72f * d.bow;
        for (int i = 0; i < 5; i++)
        {
            Piece(DrakeNeck, link * Matrix4x4.Scale(Vector3.one * (1 - .035f * i)));
            // Verneigt streckt er den Hals flach nach vorne, der Kopf liegt knapp über dem Boden
            float bend = Lerp(i < 2 ? -.12f : .26f, -.1f, d.bow) + .03f * Sin(clock * 1.3f + i);
            lifted += bend;
            link *= Matrix4x4.TRS(
                new Vector3(0, 0, .58f),
                Rotation(d.look * .2f + .03f * Sin(clock * .9f + i), bend, 0),
                Vector3.one
            );
        }
        Matrix4x4 head =
            link
            * Matrix4x4.Rotate(
                Rotation(0, -lifted - d.pitch * .6f + (d.resting ? .25f : .1f) - .3f * d.growl, 0)
            );
        Piece(DrakeHead, head);
        Piece(
            DrakeJaw,
            head
                * Matrix4x4.TRS(
                    new Vector3(0, -.1f, .35f),
                    Rotation(0, .06f + .55f * d.growl + .03f * breath, 0),
                    Vector3.one
                )
        );

        for (int s = -1; s <= 1; s += 2)
        {
            // Flügel: Der äußere Teil läuft dem inneren nach. Am Boden liegen sie zusammengefaltet am Körper
            Quaternion inner = Quaternion.Slerp(
                Quaternion.Euler(4 * late, -6, 8 + 36 * flap),
                Quaternion.Euler(0, 62, 34),
                folded
            );
            Quaternion outer = Quaternion.Slerp(
                Quaternion.Euler(0, 8 + 10 * late, -8 + 34 * late),
                Quaternion.Euler(0, 118, -46),
                folded
            );
            Matrix4x4 wing =
                body
                * Matrix4x4.Scale(new Vector3(s, 1, 1))
                * Matrix4x4.TRS(new Vector3(.82f, .62f, .62f), inner, Vector3.one);
            Piece(DrakeWing, wing);
            Piece(DrakeWingOut, wing * Matrix4x4.TRS(new Vector3(3, 0, .25f), outer, Vector3.one));
            DrawDrakeLeg(d, paint, body, s);
        }

        Matrix4x4 tail =
            body * Matrix4x4.TRS(new Vector3(0, .06f, -2), Quaternion.identity, Vector3.one);
        for (int i = 0; i < 7; i++)
        {
            float wave = .13f * Sin(clock * 1.6f - i * .7f);
            tail *= Matrix4x4.Rotate(
                Rotation(
                    wave + (d.resting ? .16f * folded : d.bank * .16f),
                    .05f * late + (i < 3 ? .1f : -.07f) * folded + .05f,
                    0
                )
            );
            float narrow = 1 - .075f * i;
            Piece(i < 6 ? DrakeTail : DrakeTailTip, tail * Matrix4x4.Scale(Vector3.one * narrow));
            tail *= Matrix4x4.Translate(new Vector3(0, 0, -.72f * narrow));
        }
        EndBright();
        DrawDrakeEffects(d, head, body);
    }

    /// <summary>Bein mit vier Krallen. Es trägt die Figur, steht am Boden oder ist im freien Flug angezogen.</summary>
    void DrawDrakeLeg(Drake d, string[] paint, Matrix4x4 body, int side)
    {
        Vector3 hip = body.MultiplyPoint3x4(new Vector3(.5f * side, -.5f, -.45f));
        Vector3 right = new Vector3(Cos(d.dir), 0, -Sin(d.dir)),
            ahead = new Vector3(Sin(d.dir), 0, Cos(d.dir));
        // Knöchel: an den Schultern der Figur, am Boden oder nach hinten gestreckt
        Vector3 hold = d.at + Vector3.down * (ClawBelow - .3f) + right * (.27f * side),
            tuck = body.MultiplyPoint3x4(new Vector3(.62f * side, -1.35f, -1.5f)),
            stand = d.at + right * (.72f * side) - ahead * .25f;
        stand.y = H(stand.x, stand.z) + .16f;
        Vector3 ankle = Vector3.Lerp(
            tuck,
            d.resting ? Vector3.Lerp(hold, stand, d.settled) : hold,
            d.reach
        );
        // Hieb: das Bein auf der Seite des Gegners holt aus und fährt nach außen
        if (d.swipe * side > 0)
            ankle = Vector3.Lerp(
                ankle,
                d.at + right * (3.1f * side) + ahead * .9f + Vector3.down * .3f,
                Abs(d.swipe)
            );
        float size = d.size,
            upper = .95f * size,
            lower = .8f * size;
        Vector3 way = ankle - hip;
        float span = Mathf.Clamp(way.magnitude, Abs(upper - lower) + .02f, upper + lower - .004f);
        Vector3 along = way.normalized,
            bend = (-ahead - along * Vector3.Dot(-ahead, along)).normalized;
        float part = (upper * upper + span * span - lower * lower) / (2 * span);
        Vector3 knee = hip + along * part + bend * Mathf.Sqrt(Max(0, upper * upper - part * part));
        ankle = hip + along * span;
        void Bit(int part, Vector3 from, Vector3 to)
        {
            parent = Matrix4x4.TRS(
                from,
                Quaternion.LookRotation(Vector3.Cross(right, to - from), from - to),
                Vector3.one * size
            );
            Put(paint[part], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        Bit(DrakeLeg, hip, knee);
        Bit(DrakeShin, knee, ankle);
        // Krallen: drei nach vorne, eine nach hinten. Beim Greifen krümmen sie sich um die Schulter
        for (int i = 0; i < 4; i++)
        {
            float turn = i < 3 ? (i - 1) * .6f : 3.1415927f,
                curl = Lerp(d.resting ? .12f : .5f, 1.25f, d.resting ? 0 : d.grip);
            parent = Matrix4x4.TRS(
                ankle,
                Quaternion.LookRotation(ahead, Vector3.up) * Rotation(turn, curl, 0),
                Vector3.one * (size * (i < 3 ? .8f : .66f))
            );
            Put(paint[DrakeToe], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }

    /// <summary>Lichtring am Ende der Flugbahn: drei gegenläufige Ringe und ein heller Kern.</summary>
    void DrawDragonGate()
    {
        bool near =
            dragonAct == DragonCarries && PathLength - dragonWay < 240
            || dragonAct == DragonCrosses && dragonTime < 5;
        if (!near)
            return;
        float grow =
            dragonAct == DragonCarries
                ? Curve(Sat((240 - PathLength + dragonWay) / 90))
                : 1 - Curve(Sat(dragonTime / 5));
        skyBlock ??= new MaterialPropertyBlock();
        skyBlock.SetFloat("_GlowRange", 900);
        skyBlock.SetFloat("_CanisterShow", .95f);
        forcedGlow = skyBlock;
        for (int i = 0; i < 4; i++)
        {
            float wide = (15 - 2.6f * i) * grow * (1 + .04f * Sin(clock * 3 + i));
            parent = Matrix4x4.TRS(
                dragonGate,
                Rotation(dragonGateDir, 1.5707963f, 0)
                    * Quaternion.Euler(0, clock * (i % 2 == 0 ? 50 : -70), 6 * Sin(clock + i)),
                new Vector3(wide, wide * 1.6f, wide)
            );
            Put("kitGlowWave", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        for (int i = 0; i < 40; i++)
        {
            float turn = i * 2.4f + clock * 1.3f,
                far = 15 * grow * Mathf.Repeat(i * .137f - clock * .3f, 1);
            Vector3 at =
                dragonGate
                + Rotation(dragonGateDir, 0, 0) * new Vector3(Sin(turn) * far, Cos(turn) * far, 0);
            Obj(i % 3 == 0 ? "kitGlowBeacon" : "light", at.x, at.y, at.z, turn, .16f * grow);
        }
        forcedGlow = null;
        DrawGlow(dragonGate, 30 * grow, .8f * grow, new Color(.75f, .95f, 1));
    }

    /// <summary>Figuren und Drache behalten auch nachts erkennbare Farben, wie die Nachttiere.</summary>
    void BeginBright()
    {
        if (nightCoat < 0)
            nightCoat = LitMaterial(.16f);
        creatureRendering = true;
        creatureMaterial = nightCoat;
    }

    void EndBright()
    {
        creatureRendering = false;
        creatureMaterial = 6;
    }

    /// <summary>Weißes Bild beim Wechsel, gezeichnet vor den Anzeigen.</summary>
    void DrawFlashWhite()
    {
        if (flashWhite > .004f)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(1, .99f, .94f, Curve(flashWhite)));
    }

    /// <summary>Schaltflächen der Debug-Seite.</summary>
    void DrawAntennaTools()
    {
        ToolNote(
            !antennaOwned
                ? "The yeti drops the antenna. Only the gorilla with ice arms can defeat it."
            : InRealm ? "In the knight universe. The dragon waits outside the castle."
            : dragonWait >= 0 ? $"The dragon comes in {Mathf.CeilToInt(dragonWait)} s."
            : realmVisited ? "The dragon has already been here."
            : "The antenna is sending."
        );
        DrawGrid(
            ("Antenna", antennaOwned, () => antennaOwned = !antennaOwned),
            ("Drop antenna here", antennaDropped, () =>
                DropHere(ref antennaDropped, ref antennaFrom, ref antennaDrop, ref antennaDropClock)
            ),
            ("Call the dragon", dragonAct == DragonComes, () =>
            {
                if (DragonMayCome())
                    CallDragon();
            }),
            ("Knight universe", InRealm, JumpToRealm),
            ("Fly home", false, () =>
            {
                if (dragonAct == DragonRests)
                    RideHome();
            }),
            ("Light signal", false, () => beaconSky = 0)
        );
    }

    /// <summary>Legt ein Fundstück vor die Figur (Debug-Menü).</summary>
    void DropHere(ref bool dropped, ref Vector3 from, ref Vector3 at, ref float since)
    {
        float a = x + Sin(yaw) * 3,
            c = z + Cos(yaw) * 3;
        dropped = true;
        at = new Vector3(a, H(a, c), c);
        from = at + Vector3.up * 1.5f;
        since = clock;
    }
}
