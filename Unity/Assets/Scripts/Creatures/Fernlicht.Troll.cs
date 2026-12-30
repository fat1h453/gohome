using UnityEngine;

// Der dicke Troll am Lagerfeuer vor der Holzburg. Er steht faul herum und sabbert beim Anblick seines schleimigen
// Bratens. Wird er angegriffen, lädt er im Stehen seinen Ansturm auf und rennt mit vorgestreckter Keule los. Wer ihn
// gegen einen Baum lockt, setzt ihn außer Gefecht: Die Keule fliegt hoch und fällt ihm auf den Kopf, dabei verliert er
// seinen Schild (Player/Fernlicht.TurtleShield.cs). Modelle: Blender/build_tale_models.py. Debug-Seite "Troll / Shield".
public sealed partial class Fernlicht
{
    const int TrollLazy = 0,
        TrollCharge = 1, // lädt den Ansturm im Stehen auf
        TrollRush = 2,
        TrollCrash = 3, // gegen den Baum
        TrollOut = 4, // sitzt ausgeknockt da
        TrollRest = 5, // verschnauft nach einem Ansturm ins Leere
        TrollHome = 6; // trottet zurück ans Feuer
    float ClubFlies => cfg.clubSeconds; // so lange ist die Keule nach dem Aufprall in der Luft (s)
    float TrollFalls => cfg.fallSeconds; // so lange fällt er auf den Hintern

    static readonly Vector2 CampSpot = new Vector2(-20.5f, 49); // Feuerstelle, relativ zur Burg
    static readonly float CampTurn = Mathf.Atan2(-20.5f, 13); // der Troll steht dahinter und blickt zur Brücke

    int trollAct;
    float trollTime; // Sekunden seit Beginn des Abschnitts
    Vector3 trollAt;
    float trollDir;
    float trollPace;
    float trollWalked;
    float trollSnore; // Zeit bis zum nächsten Laut
    bool trollHit; // dieser Ansturm hat die Figur schon getroffen
    Vector3 trollTree; // Baum, gegen den er gerannt ist
    float roastSizzle;

    Vector3 CampAt =>
        new Vector3(RealmX + CampSpot.x, H(RealmX + CampSpot.x, CampSpot.y), CampSpot.y);

    Vector3 TrollBed
    {
        get
        {
            Vector3 at = CampAt + Rotation(CampTurn, 0, 0) * new Vector3(.2f, 0, 1.95f);
            at.y = H(at.x, at.z);
            return at;
        }
    }

    /// <summary>Stellt den Troll ans Feuer. Wer seinen Schild schon hat, findet ihn weiter ausgeknockt vor.</summary>
    void ResetTroll()
    {
        if (trollFixed)
        {
            trollAt = trollRestAt;
            trollAt.y = H(trollAt.x, trollAt.z); // ältere Stände kennen die Hügel noch nicht
            trollDir = trollRestDir;
            trollPace = trollWalked = 0;
            SetTroll(TrollOut);
            trollTime = 99;
            return;
        }
        trollAt = TrollBed;
        trollDir = CampTurn + 3.1415927f;
        trollPace = trollWalked = 0;
        SetTroll(shieldOwned || shieldDropped ? TrollOut : TrollLazy);
        trollTime = 99;
    }

    void SetTroll(int act)
    {
        trollAct = act;
        trollTime = 0;
        trollHit = false;
    }

    // JailInuit wird beim Wechsel vom UFO zur Burg gesetzt und im Spielstand erhalten.
    bool TrollPresent => trollFixed || inuitJailed || cfg.trollEarly > .5f;

    bool TrollFights => trollAct == TrollCharge || trollAct == TrollRush || trollAct == TrollRest;

    float TrollRoom => .42f * cfg.trollSize;

    bool PunchTroll()
    {
        if (!TrollPresent)
            return false;
        if (
            D(trollAt.x, trollAt.z) - TrollRoom > cfg.punchReach
            || Abs(trollAt.y - y) > 2.4f
            || Abs(Delta(Atan2(trollAt.x - x, trollAt.z - z) - yaw)) > 1.1f
        )
            return false;
        StrikeTroll(trollAt + Vector3.up * (.9f * cfg.trollSize));
        return true;
    }

    bool SnowballHitsTroll(Vector3 delta)
    {
        if (!TrollPresent)
            return false;
        Vector3 centre = trollAt + Vector3.up * (.85f * cfg.trollSize);
        if (!Crosses(snowballPosition, delta, centre, .62f * cfg.trollSize))
            return false;
        Burst(centre.x, centre.y, centre.z, "flake", 12, .13f);
        StrikeTroll(centre);
        return true;
    }

    void StrikeTroll(Vector3 at)
    {
        hit = .157f;
        Sound("hit", .457f);
        Burst(at.x, at.y, at.z, "leafBit", 9, .09f);
        SoundAt("trollGrunt", .8f * cfg.trollVolume, trollAt.x, trollAt.y + 2, trollAt.z);
        if (trollAct == TrollLazy || trollAct == TrollHome)
            ChargeTroll();
    }

    void ChargeTroll()
    {
        if (trollFixed) return;
        SetTroll(TrollCharge);
        SoundAt("trollRoar", cfg.trollVolume, trollAt.x, trollAt.y + 2, trollAt.z);
        shake = Max(shake, .06f);
        if (!trollWarned)
            Remark("feedback.troll", 3.4f);
        trollWarned = true;
    }

    bool trollWarned; // der Hinweis auf die Bäume kam schon

    void TickTroll(float dt)
    {
        if (!TrollPresent)
            return;
        trollTime += dt;
        float near = D(trollAt.x, trollAt.z),
            toFigure = Atan2(x - trollAt.x, z - trollAt.z),
            speed = 0;
        TickRoast(dt);
        switch (trollAct)
        {
            case TrollLazy:
                trollDir += Delta(CampTurn + 3.1415927f - trollDir) * Sat(dt * 2);
                trollSnore -= dt;
                if (trollSnore <= 0 && near < 24)
                {
                    trollSnore = Rand(3.5f, 7);
                    SoundAt(
                        Rand(0, 1) < .5f ? "trollGrunt" : "trollDrool",
                        .5f * cfg.trollVolume,
                        trollAt.x,
                        trollAt.y + 2,
                        trollAt.z
                    );
                }
                break;
            case TrollCharge:
                trollDir += Delta(toFigure - trollDir) * Sat(dt * 5);
                // Er scharrt mit dem Fuß, der Boden zittert
                if (Whole(trollTime * 3) != Whole((trollTime - dt) * 3))
                {
                    SoundAt("trollStep", .6f * cfg.trollVolume, trollAt.x, trollAt.y, trollAt.z);
                    Burst(trollAt.x, trollAt.y + .1f, trollAt.z, "leafBit", 5, .07f);
                }
                if (trollTime < cfg.trollCharge)
                    break;
                if (near > 40 || !InKnightLand || Carried)
                {
                    SetTroll(TrollHome);
                    break;
                }
                SetTroll(TrollRush);
                trollDir = toFigure;
                SoundAt("trollRoar", .8f * cfg.trollVolume, trollAt.x, trollAt.y + 2, trollAt.z);
                break;
            case TrollRush:
                speed = cfg.trollSpeed * Sat(.3f + trollTime * 2.5f);
                RushTroll(speed, near, toFigure, dt);
                break;
            case TrollCrash:
                TickTrollCrash(dt);
                break;
            case TrollRest:
                trollDir += Delta(toFigure - trollDir) * Sat(dt * 2);
                if (trollTime > 1.1f)
                    SetTroll(near < 34 && !Carried && !InCastle ? TrollCharge : TrollHome);
                break;
            case TrollHome:
            {
                Vector3 way = TrollBed - trollAt;
                if (Dist(way.x, way.z) < .4f)
                {
                    SetTroll(TrollLazy);
                    break;
                }
                trollDir += Delta(Atan2(way.x, way.z) - trollDir) * Sat(dt * 4);
                speed = 1.6f;
                MoveTroll(speed, dt);
                break;
            }
        }
        trollPace = Lerp(trollPace, speed, dt * 8);
        float before = trollWalked;
        trollWalked += trollPace * dt;
        if (Whole(before / .95f) != Whole(trollWalked / .95f))
        {
            SoundAt(
                "trollStep",
                (speed > 3 ? .9f : .4f) * cfg.trollVolume,
                trollAt.x,
                trollAt.y,
                trollAt.z
            );
            if (speed > 3 && near < 14)
                shake = Max(shake, .05f);
        }
        if (!trollFixed) trollAt.y = Lerp(trollAt.y, H(trollAt.x, trollAt.z), dt * 14);
        float room = TrollRoom + .3f;
        if (
            trollAct != TrollRush
            && near < room
            && near > .01f
            && !Carried
            && Abs(y - trollAt.y) < 2
        )
        {
            float push = (room - near) * .4f / near;
            Resolve(x + (x - trollAt.x) * push, y, z + (z - trollAt.z) * push, .304f, 1.859f, true);
            if (solvedFloor <= y + .2f)
            {
                x = solvedX;
                z = solvedZ;
            }
        }
        if (shieldDropped && Touches(shieldDrop, shieldDropClock))
            TakeShield();
    }

    /// <summary>Er rennt fast geradeaus und lenkt nur wenig nach, so lässt er sich gegen einen Baum locken.</summary>
    void RushTroll(float speed, float near, float toFigure, float dt)
    {
        float miss = Delta(toFigure - trollDir);
        if (Abs(miss) < 1.4f)
            trollDir += Mathf.Clamp(miss, -cfg.trollTurn * dt, cfg.trollTurn * dt);
        MoveTroll(speed, dt);
        float reach = .3f + TrollRoom;
        foreach (Vector2 tree in RealmTrees)
        {
            float a = RealmX + tree.x - trollAt.x,
                c = tree.y - trollAt.z;
            if (Dist(a, c) > reach + .25f || a * Sin(trollDir) + c * Cos(trollDir) < 0)
                continue;
            CrashTroll(new Vector3(RealmX + tree.x, trollAt.y, tree.y));
            return;
        }
        if (!trollHit && near < TrollRoom + .75f && Abs(y - trollAt.y) < 1.9f && !Carried)
        {
            trollHit = true;
            var way = new Vector3(Sin(trollDir), 0, Cos(trollDir));
            // Der Schildkrötenschild fängt die Keule ab, die Figur rutscht nur zurück
            bool blocked = ShieldFaces(trollAt);
            Sound(blocked ? "shieldBlock" : "trollBonk", .9f * cfg.trollVolume);
            if (!blocked || cfg.blockTroll < 100)
                Assault("troll", trollAt, cfg.trollDamage);
            else
            {
                shieldJolt = 1;
                BlockFlash(Vector3.Lerp(HeroPoint + Vector3.up * 1.1f, trollAt + Vector3.up * 1.4f, .3f));
            }
            if (state == StatePlaying)
                Knock(way, blocked ? 5 : cfg.trollPush, blocked ? 1.6f : 4.2f);
        }
        bool edge = RealmEdge(trollAt.x + Sin(trollDir), trollAt.z + Cos(trollDir)) > -2.4f;
        if (trollTime > cfg.trollRush || edge)
            SetTroll(TrollRest);
    }

    /// <summary>Wirft die Figur in Richtung way. In der Luft lenkt sie nicht dagegen, wie am Speicherknopf.</summary>
    void Knock(Vector3 way, float push, float lift)
    {
        u = way.x * push;
        w = way.z * push;
        v = lift;
        grounded = false;
        ResetBoost();
        keyFling = true;
        keyFlingAngle = Atan2(way.x, way.z);
        keyFlingPace = push;
        shake = Max(shake, .22f);
    }

    void MoveTroll(float speed, float dt)
    {
        float a = trollAt.x + Sin(trollDir) * speed * dt,
            c = trollAt.z + Cos(trollDir) * speed * dt;
        // Um das Feuer herum
        Vector3 camp = CampAt;
        float fire = Dist(a - camp.x, c - camp.z),
            room = 1.1f + TrollRoom;
        if (fire < room && fire > .01f)
        {
            a = camp.x + (a - camp.x) * room / fire;
            c = camp.z + (c - camp.z) * room / fire;
        }
        if (RealmEdge(a, c) > -2.36f)
            return;
        trollAt.x = a;
        trollAt.z = c;
    }

    void CrashTroll(Vector3 tree)
    {
        SetTroll(TrollCrash);
        trollTree = tree;
        trollDir = Atan2(tree.x - trollAt.x, tree.z - trollAt.z);
        shake = Max(shake, .3f);
        SoundAt("trollCrash", 1.1f * cfg.trollVolume, tree.x, tree.y + 2, tree.z);
        for (int i = 0; i < 5; i++)
            Burst(
                tree.x + Rand(-1.5f, 1.5f),
                tree.y + 4,
                tree.z + Rand(-1.5f, 1.5f),
                "leafBit",
                9,
                .16f
            );
    }

    void TickTrollCrash(float dt)
    {
        float before = trollTime - dt;
        bool Reached(float moment) => before < moment && trollTime >= moment;
        // Er taumelt vom Stamm zurück und schaut der Keule nach
        if (trollTime < .8f)
        {
            float back = -2.5f * cfg.trollBack * (1 - trollTime / .8f);
            trollAt.x += Sin(trollDir) * back * dt;
            trollAt.z += Cos(trollDir) * back * dt;
        }
        if (Reached(ClubFlies))
        {
            SoundAt("trollBonk", 1.1f * cfg.trollVolume, trollAt.x, trollAt.y + 3, trollAt.z);
            Vector3 top = trollAt + Vector3.up * (1.85f * cfg.trollSize);
            Burst(top.x, top.y, top.z, "kitGlowSpark", 14, .1f);
        }
        if (trollTime >= ClubFlies + TrollFalls)
        {
            SoundAt("trollStep", 1.2f * cfg.trollVolume, trollAt.x, trollAt.y, trollAt.z);
            SoundAt("trollGrunt", .8f * cfg.trollVolume, trollAt.x, trollAt.y + 1, trollAt.z);
            Burst(trollAt.x, trollAt.y + .1f, trollAt.z, "leafBit", 16, .12f);
            shake = Max(shake, .16f);
            trollAt.y = H(trollAt.x, trollAt.z);
            trollRestAt = trollAt;
            trollRestDir = trollDir;
            trollFixed = true;
            trollPace = 0;
            DropShield();
            SetTroll(TrollOut);
        }
    }

    void TickRoast(float dt)
    {
        roastSizzle -= dt;
        Vector3 camp = CampAt;
        if (roastSizzle > 0 || D(camp.x, camp.z) > 20)
            return;
        roastSizzle = Rand(1.4f, 2.6f);
        SoundAt("slimeSizzle", .5f * cfg.trollVolume, camp.x, camp.y + 1, camp.z);
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawTrollCamp()
    {
        if (!TrollPresent)
            return;
        if (!InRealm || cz > 600 || Dist(CampSpot.x + RealmX - cx, CampSpot.y - cz) > 110)
            return;
        Vector3 camp = CampAt;
        Matrix4x4 place = Matrix4x4.TRS(camp, Rotation(CampTurn, 0, 0), Vector3.one);
        parent = place;
        // Der umgestürzte Stamm liegt auf der Seite der Brücke
        Put("trollFire", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        DrawFlames(camp + Vector3.up * .12f, .95f, 6, .2f);
        DrawGlow(
            camp + Vector3.up * .6f,
            4.4f,
            .75f + .1f * Sin(clock * 13),
            new Color(1, .55f, .2f)
        );
        // Der Klumpen dreht sich ruckelnd, Schleim zieht Fäden ins Feuer
        float turn = clock * cfg.roastSpin + .2f * Sin(clock * 3);
        Matrix4x4 spit =
            place
            * Matrix4x4.TRS(
                new Vector3(0, 1.02f, 0),
                Quaternion.Euler(turn * 57.3f, 0, 0),
                Vector3.one
            );
        parent = spit;
        float wobble = 1 + .05f * Sin(clock * 5.1f);
        Put("trollRoast", 0, 0, 0, 0, 0, 0, 1, wobble, 2 - wobble, true);
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Repeat(clock * .42f + i * .23f, 1),
                stretch = Sat(t * 1.8f),
                fall = Sq(Sat((t - .56f) / .44f));
            Vector3 at = place.MultiplyPoint3x4(
                new Vector3(-.24f + .12f * i, .84f - .62f * fall, .04f * Sin(i * 3))
            );
            Put(
                "slimeDrop",
                at.x,
                at.y,
                at.z,
                0,
                0,
                0,
                .22f,
                .05f + .26f * stretch * (1 - .5f * fall),
                .22f,
                false
            );
            if (t > .93f)
                DrawGlow(new Vector3(at.x, camp.y + .25f, at.z), .5f, .7f, new Color(.7f, 1, .3f));
        }
        for (int i = 0; i < 6; i++)
        {
            float t = Mathf.Repeat(clock * .3f + i / 6f, 1);
            DrawGlow(
                camp
                    + new Vector3(
                        .3f * Sin(i * 2 + clock),
                        1.2f + 2.4f * t,
                        .3f * Cos(i * 2.3f + clock)
                    ),
                .5f + 1.1f * t,
                .16f * Sin(t * 3.1415927f),
                new Color(.75f, .85f, .5f)
            );
        }
        BeginBright();
        DrawTroll();
        EndBright();
        if (shieldDropped)
        {
            Vector3 at = Hover(
                Falling(shieldFrom, shieldDrop, shieldDropClock),
                shieldDropClock,
                out float spin,
                out float sway,
                out float settled
            );
            DrawTurtle(
                Matrix4x4.TRS(
                    at + Vector3.up * .4f,
                    Rotation(spin, -.5f + sway, sway),
                    Vector3.one * cfg.shieldSize
                ),
                1
            );
            LootGlow(shieldDrop, at + Vector3.up * .3f, "kitGlowSpark");
        }
    }

    void DrawTroll()
    {
        float size = cfg.trollSize,
            t = clock,
            cycle = trollWalked / (1.15f * size),
            moving = Sat(trollPace * .8f),
            rush = trollAct == TrollRush ? Sat(trollTime * 4) : 0,
            load = trollAct == TrollCharge ? Sat(trollTime / Max(.1f, cfg.trollCharge)) : 0,
            fallen = trollAct == TrollOut ? 1
            : trollAct == TrollCrash ? Curve(Sat((trollTime - ClubFlies) / TrollFalls))
            : 0,
            crash = trollAct == TrollCrash ? trollTime : 9,
            lazy = trollAct == TrollLazy || trollAct == TrollHome ? 1 : 0,
            belly = 1 + .025f * Sin(t * 1.4f);
        folkBulk = 1;
        // Faul: das Gewicht auf einem Bein, der Bauch vorgestreckt. Im Ansturm weit nach vorne gebeugt
        float lean =
                -.13f * lazy
                + (.2f + .06f * Sin(t * 31)) * load
                + .5f * rush
                - .35f * Sat(1 - crash * 2)
                - .78f * fallen
                + .1f * (trollAct == TrollRest ? 1 : 0),
            sway = .04f * Sin(t * .8f) * lazy + .05f * Sin(cycle * 6.2831853f) * moving;
        Matrix4x4 ground = Matrix4x4.TRS(trollAt, Rotation(trollDir, 0, 0), Vector3.one * size);
        float hip = Lerp(
            FolkHip - .02f - .1f * load - .08f * rush + .02f * Cos(cycle * 12.566371f) * moving,
            .3f,
            fallen
        );
        Matrix4x4 pelvis =
            ground
            * Matrix4x4.TRS(
                new Vector3(.07f * lazy + sway, hip, -.25f * fallen),
                Rotation(.05f * Sin(cycle * 6.2831853f) * moving, lean, -sway - .05f * lazy),
                Vector3.one
            );
        parent = pelvis * Matrix4x4.Scale(new Vector3(belly, 1, belly));
        Put("trollBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);

        // Kopf: Blick zum Braten, zur Figur oder benommen im Kreis
        float dizzy = fallen * cfg.trollDizzy * cfg.trollHeadAngle / 5,
            look = .25f * Sin(t * .6f) * lazy + .5f * Sin(t * 2.3f) * dizzy,
            nod =
                -lean
                + .24f * lazy
                - .75f * Sat(crash * 3) * (crash < ClubFlies ? 1 : 0)
                + .3f * Cos(t * 2.3f) * dizzy
                - .1f * fallen;
        Matrix4x4 head =
            pelvis
            * Matrix4x4.TRS(
                new Vector3(0, .63f, .02f),
                Rotation(look, nod, .34f * Sin(t * 2.3f + .9f) * dizzy),
                Vector3.one
            );
        parent = head;
        Put("trollHead", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float open =
            .1f
            + .16f * lazy * (.6f + .4f * Sin(t * 1.4f))
            + .5f * load * Abs(Sin(t * 9))
            + .45f * rush
            + .3f * fallen;
        parent =
            head * Matrix4x4.TRS(new Vector3(0, .06f, .03f), Rotation(0, open, 0), Vector3.one);
        Matrix4x4 jaw = parent;
        Put("trollJaw", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (lazy > 0 || fallen > .5f)
            DrawDrool(jaw, size);

        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 root = pelvis.MultiplyPoint3x4(new Vector3(.19f * s, -.04f, 0)),
                foot = TrollFoot(s, cycle, moving, load);
            foot = Vector3.Lerp(foot, new Vector3(.27f * s, .1f, .52f), fallen);
            FolkLimb(
                "trollThigh",
                "trollShin",
                root,
                ground.MultiplyPoint3x4(foot),
                .42f * size,
                .42f * size,
                ground.MultiplyVector(new Vector3(.35f * s, 0, 1)),
                ground.MultiplyVector(Vector3.forward),
                s,
                size
            );
        }
        for (int s = -1; s <= 1; s += 2)
            DrawTrollArm(s, pelvis, cycle, moving, lazy, load, rush, fallen, crash, size);
        if (crash < ClubFlies + 1 || trollAct == TrollOut)
            DrawFlyingClub(head, crash, size);
        if (fallen > .6f)
            DrawDizzy(head.MultiplyPoint3x4(new Vector3(0, .5f, 0)), .42f * size, 5);
    }

    Vector3 TrollFoot(int side, float cycle, float moving, float load)
    {
        float p = Mathf.Repeat(cycle + (side > 0 ? 0 : .5f), 1),
            z = p < .5f ? .3f * (1 - 4 * p) : .3f * (-1 + 2 * Curve((p - .5f) * 2)),
            lift = p < .5f ? 0 : .17f * Sin((p - .5f) * 6.2831853f);
        // Vor dem Ansturm scharrt der rechte Fuß
        float scrape = side > 0 && load > 0 ? Sin(trollTime * 18.8f) : 0;
        return new Vector3(
            (.21f + .03f * load) * side,
            .045f + lift * moving + .06f * Max(0, scrape),
            Lerp(side > 0 ? .06f : -.05f, z, moving)
                - .16f * load * (side > 0 ? 1 : 0)
                + .14f * scrape
        );
    }

    /// <summary>Rechts die Keule, links der Schild. Im Ansturm zeigt sie nach vorne, der Schild liegt am Körper.</summary>
    void DrawTrollArm(
        int s,
        Matrix4x4 pelvis,
        float cycle,
        float moving,
        float lazy,
        float load,
        float rush,
        float fallen,
        float crash,
        float size
    )
    {
        float t = clock,
            swing = Sin(cycle * 6.2831853f + (s > 0 ? 3.1415927f : 0)) * moving;
        Vector3 hand = new Vector3(.5f * s, -.02f + .02f * Sin(t * 1.4f), .1f + .14f * swing),
            point = new Vector3(.12f, -.75f, .75f);
        if (s > 0)
        {
            // Faul auf der Schulter, beim Aufladen hoch erhoben, dann vorgestreckt
            hand = Vector3.Lerp(hand, new Vector3(.4f, .3f + .015f * Sin(t * 1.4f), .24f), lazy);
            point = Vector3.Lerp(point, new Vector3(.12f, 1, -.42f), lazy);
            hand = Vector3.Lerp(hand, new Vector3(.4f, .74f, .1f + .03f * Sin(t * 33)), load);
            point = Vector3.Lerp(point, new Vector3(.1f, 1, -.1f), load);
            hand = Vector3.Lerp(hand, new Vector3(.22f, .42f, .55f), rush);
            point = Vector3.Lerp(point, new Vector3(-.08f, .1f, 1), rush);
            if (crash < ClubFlies)
                hand = Vector3.Lerp(hand, new Vector3(.42f, .75f, .2f), Sat(crash * 5));
        }
        else
        {
            hand = Vector3.Lerp(hand, new Vector3(-.5f, .12f, .24f), lazy);
            hand = Vector3.Lerp(hand, new Vector3(-.3f, .3f, .44f), Max(load, rush));
        }
        hand = Vector3.Lerp(
            hand,
            new Vector3(.62f * s, .02f + .02f * Sin(t * 2 + s), .05f),
            fallen
        );
        Vector3 shoulder = pelvis.MultiplyPoint3x4(new Vector3(.36f * s, .5f, 0)),
            tip = pelvis.MultiplyPoint3x4(hand),
            way = tip - shoulder;
        float longest = .545f * size;
        if (way.magnitude > longest)
            tip = shoulder + way.normalized * longest;
        FolkLimb(
            "trollArm",
            "trollFore",
            shoulder,
            tip,
            .28f * size,
            .27f * size,
            pelvis.MultiplyVector(new Vector3(.8f * s, -.2f, -.8f)),
            pelvis.MultiplyVector(Vector3.forward),
            s,
            size
        );
        if (trollAct >= TrollCrash && trollAct <= TrollOut)
        {
            // Bis er umfällt, hält er den Schild noch
            if (s < 0 && trollAct == TrollCrash)
                TrollShield(pelvis, tip, 0, size);
            return;
        }
        if (s > 0)
            Held(
                "trollClub",
                tip,
                pelvis.MultiplyVector(point).normalized,
                pelvis.MultiplyVector(Vector3.right),
                size
            );
        else
            TrollShield(pelvis, tip, Max(load, rush), size);
    }

    void TrollShield(Matrix4x4 pelvis, Vector3 hand, float front, float size)
    {
        Vector3 away = pelvis
            .MultiplyVector(Vector3.Slerp(new Vector3(-1, 0, .25f), Vector3.forward, front))
            .normalized;
        DrawTurtle(
            Matrix4x4.TRS(
                hand + away * (.16f * size),
                Quaternion.LookRotation(away, pelvis.MultiplyVector(Vector3.up)),
                Vector3.one * (.8f * size)
            ),
            1 + front
        );
    }

    /// <summary>Die Keule fliegt nach dem Aufprall hoch, fällt ihm auf den Kopf und bleibt neben ihm liegen.</summary>
    void DrawFlyingClub(Matrix4x4 head, float crash, float size)
    {
        Vector3 crown = head.MultiplyPoint3x4(new Vector3(0, .42f, 0)),
            side = Rotation(trollDir, 0, 0) * new Vector3(1.05f * size, .12f * size, .1f);
        Vector3 rest = trollAt + side;
        Vector3 at;
        Quaternion turn;
        if (trollAct == TrollOut || crash > ClubFlies + .8f)
        {
            at = rest;
            turn = Rotation(trollDir + .7f, 1.5f, 0);
        }
        else if (crash < ClubFlies)
        {
            float t = crash / ClubFlies;
            Vector3 from = Vector3.Lerp(trollAt, trollTree, .5f) + Vector3.up * (1.5f * size);
            at =
                Vector3.Lerp(from, crown + Vector3.up * .1f, t)
                + Vector3.up * (cfg.clubFlight * 4 * t * (1 - t));
            turn = Rotation(trollDir, 14 * t, 0);
        }
        else
        {
            float t = (crash - ClubFlies) / .8f;
            at = Vector3.Lerp(crown, rest, t) + Vector3.up * (1.3f * 4 * t * (1 - t));
            turn = Rotation(trollDir + .7f * t, 14 + 6.6f * t, 0);
        }
        parent =
            Matrix4x4.TRS(at, turn, Vector3.one * size) * Matrix4x4.Translate(Vector3.down * .4f);
        Put("trollClub", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Zwei Speichelfäden an den Mundwinkeln, die länger werden und abreißen.</summary>
    void DrawDrool(Matrix4x4 jaw, float size)
    {
        for (int i = 0; i < 2; i++)
        {
            float t = Mathf.Repeat(clock * (.31f + .06f * i) + .45f * i, 1),
                stretch = Sat(t * 1.5f),
                fall = Sq(Sat((t - .66f) / .34f));
            Vector3 at = jaw.MultiplyPoint3x4(new Vector3(i == 0 ? -.07f : .045f, -.03f, .2f));
            at.y -= 1.5f * fall;
            float wide = .13f * size * cfg.trollDrool;
            Put(
                "slimeDrop",
                at.x,
                at.y,
                at.z,
                0,
                0,
                0,
                wide,
                wide * (.4f + 2.2f * stretch * (1 - .7f * fall)),
                wide,
                false
            );
        }
    }

    /// <summary>Sterne, die um einen benommenen Kopf kreisen.</summary>
    void DrawDizzy(Vector3 at, float wide, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float turn = clock * 3.4f + i * 6.2831853f / count;
            Vector3 star =
                at + new Vector3(Sin(turn) * wide, .06f * Sin(turn * 2), Cos(turn) * wide);
            Obj("kitGlowSpark", star.x, star.y, star.z, turn * 2, .09f);
            DrawGlow(star, .32f, .8f, new Color(1, .9f, .4f));
        }
    }
}
