using System.Collections.Generic;
using UnityEngine;

// Begegnung mit dem König, wenn die Figur den Schildkrötenschild ausrichtet: Der Magiestoß prallt ab und trifft die
// Elster. Aus ihrem Gewand fliegt ein silberner Magnet mit roten Enden heran und heftet sich an den Schild. Der König
// wirkt die Magie stärker, schleudert die Figur in ihr UFO und lenkt es nach Hause. Dort setzt es am Schiffswrack hart
// auf, kracht in das Iglu des Inuit und bleibt wie eine Frisbeescheibe darin stecken. Debug-Seite "Troll / Shield".
public sealed partial class Fernlicht
{
    const float BounceSeconds = .45f, // vom Schild zur Elster
        MagnetLeaves = .8f, // der Magnet löst sich
        MagnetFlight = 1.35f,
        DeflectEnds = 3.3f;

    Folk magpie;
    float magpieDown; // liegt benommen am Boden, 0 bis 1
    Vector3 magnetFrom;
    bool ufoInIgloo; // das UFO steckt im Iglu, steht im Spielstand
    bool ufoHome; // das UFO wartet zu Hause, weil die Figur ohne Magneten zurückkam
    Vector3 hurlFrom;
    bool hurlFlies;
    bool fallTouched; // das UFO hat am Wrack aufgesetzt
    bool fallEnds; // die Figur fliegt aus der Kuppel
    float fallTurn; // Drehung des UFOs um seine Achse
    Vector3 fallAt;
    Vector3 fallWay = Vector3.forward;
    const float FallExit = 1.7f; // Flug der Figur aus dem Iglu heraus (s)

    /// <summary>Prallt der Magiestoß am ausgerichteten Schild ab?</summary>
    bool DeflectShove()
    {
        // Der Magnet am Schild kommt nur einmal, danach wirft der König die Figur immer vor das Tor
        if (magnetState != MagnetNone || wrathKing == null || !ShieldFaces(wrathKing.at))
            return false;
        magpie = null;
        foreach (Folk f in knightFolk)
            if (f.kind == FolkMagpie)
                magpie = f;
        if (magpie == null)
            return false;
        StartStory(StoryDeflect);
        shieldJolt = 1;
        shake = Max(shake, .16f);
        Sound("magicDeflect", cfg.realmVolume);
        Sound("turtleSqueak", .8f * cfg.turtleVolume);
        Burst(shieldAt.x, shieldAt.y, shieldAt.z, "kitGlowSpark", 24, .09f);
        return true;
    }

    void TickDeflect(float dt)
    {
        float before = storyTime - dt;
        bool Reached(float moment) => before < moment && storyTime >= moment;
        magpieDown = Mathf.MoveTowards(magpieDown, storyTime > BounceSeconds ? 1 : 0, dt * 2);
        yaw += Delta(Atan2(magpie.at.x - x, magpie.at.z - z) - yaw) * Sat(dt * 2);
        dir += Delta(yaw - dir) * Sat(dt * 6);
        grounded = true;
        if (Reached(BounceSeconds))
        {
            Vector3 at = magpie.at + Vector3.up * 1.2f;
            SoundAt("magpieCry", cfg.realmVolume, at.x, at.y, at.z);
            Burst(at.x, at.y, at.z, "kitGlowSpark", 20, .1f);
            shake = Max(shake, .1f);
        }
        if (Reached(MagnetLeaves))
        {
            magnetFrom = magpie.at + Vector3.up * 1.1f;
            if (magnetState == MagnetNone)
                Sound("magnetHum", .7f * cfg.realmVolume);
        }
        if (Reached(MagnetLeaves + MagnetFlight) && magnetState == MagnetNone)
        {
            magnetState = MagnetPlain;
            shieldJolt = .7f;
            Sound("magnetClang", cfg.realmVolume);
            Burst(shieldAt.x, shieldAt.y, shieldAt.z, "kitGlowSpark", 14, .07f);
            Remark("feedback.magnet", 3.2f);
        }
        if (storyTime < DeflectEnds)
            return;
        if (ufoParked)
            StartHurl();
        else
            StartStory(StoryNone);
    }

    /// <summary>Der König wirkt die Magie noch einmal, diesmal mit voller Kraft.</summary>
    void StartHurl()
    {
        hurlFlies = false;
        StartStory(StoryHurl);
        Sound("royalMagic", 1.1f * cfg.realmVolume);
        Remark("feedback.hurl", 2.2f);
    }

    float HurlRelease => 1.25f;
    float HurlLands => HurlRelease + Max(.8f, cfg.hurlTime);

    void TickHurl(float dt)
    {
        float before = storyTime - dt;
        bool Reached(float moment) => before < moment && storyTime >= moment;
        Vector3 dome = BoardSpot;
        if (!hurlFlies)
        {
            dir += Delta(Atan2(wrathKing.at.x - x, wrathKing.at.z - z) - dir) * Sat(dt * 6);
            yaw += Delta(dir - yaw) * Sat(dt * 2);
            shake = Max(shake, .05f * Sat(storyTime));
            if (storyTime < HurlRelease)
                return;
            hurlFlies = true;
            var stops = new List<Vector3> { new Vector3(x, y + .3f, z) };
            if (Abs(x - RealmX) < 8.4f && z < KeepZ + 7.4f)
            {
                stops.Add(new Vector3(Lerp(x, RealmX, .7f), 1.5f, Min(z + 3, KeepZ + 4)));
                stops.Add(new Vector3(RealmX, 1.4f, KeepZ + 8.6f));
            }
            if (z < 13)
                stops.Add(new Vector3(RealmX, 2, 13));
            stops.Add(new Vector3(RealmX, 2.6f, 20));
            stops.Add(new Vector3(RealmX, 8.5f, 41));
            stops.Add(dome + Vector3.up * 3.6f);
            stops.Add(dome + Vector3.up * .2f);
            PlanTossPath(stops);
            RoyalHurt(cfg.shoveDamage);
            Sound("royalToss", 1.2f * cfg.realmVolume);
            shake = Max(shake, .28f);
            Burst(x, y + 1, z, "kitGlowSpark", 34, .11f);
            return;
        }
        float t = Sat((storyTime - HurlRelease) / Max(.8f, cfg.hurlTime));
        if (t < 1)
        {
            Vector3 at = TossPoint(tossLength * Lerp(t, Curve(t), .5f));
            (x, y, z) = (at.x, at.y, at.z);
            camY = y;
            v = 0;
            grounded = false;
            yaw += Delta(0 - yaw) * Sat(dt * 5);
            dir += dt * 9;
            dragonView = Mathf.MoveTowards(dragonView, .55f, dt);
            return;
        }
        // In der Kuppel: Die Magie packt das UFO, es steigt trudelnd auf
        if (Reached(HurlLands))
        {
            rideAt = dome;
            Sound("domeSlide", .8f);
            Sound("ufoLift", .9f);
            shake = Max(shake, .2f);
        }
        float rise = Sat((storyTime - HurlLands - .7f) / 2.2f);
        rideHigh = 1.2f * Sat((storyTime - HurlLands) * 1.5f) + 90 * rise * rise * rise;
        fallTurn += dt * (.4f + cfg.fallSpin * rise);
        dir = fallTurn;
        storyVeil = new Color(.72f, .45f, 1, .75f * Sq(Sat((rise - .7f) / .3f)));
        HoldInDome();
        grounded = false;
        if (rise < 1)
            return;
        FallHome();
    }

    // ---------------------------------------------------------------- Absturz zu Hause

    const float IglooDome = 4.1f, // Halbmesser des Iglus außen
        UfoRim = 7.6f; // Halbmesser des UFOs in voller Größe

    /// <summary>Von der Mitte des Iglus schräg nach oben zum UFO, vorne links über dem Eingang.</summary>
    Vector3 IglooWound => Quaternion.Euler(-cfg.wreckedTilt, -42, 0) * Vector3.forward;
    Vector3 IglooHit =>
        new Vector3(IglooX, H(IglooX, IglooZ), IglooZ)
        + IglooWound * (IglooDome + UfoRim * cfg.wreckedSize - cfg.wreckedDeep);

    /// <summary>So steckt das UFO im Iglu: Wie eine geworfene Frisbeescheibe, der Rand voran im Schnee.</summary>
    Matrix4x4 WreckedUfo =>
        Matrix4x4.TRS(
            IglooHit,
            Quaternion.LookRotation(-IglooWound) * Quaternion.Euler(0, 24, 7),
            Vector3.one * cfg.wreckedSize
        );

    /// <summary>Über das Wrack hinweg, kurz aufsetzen, dann ins Iglu.</summary>
    void FallHome()
    {
        flashWhite = 1;
        Sound("warpJump", .8f);
        LeaveRealm();
        ufoParked = false;
        dragonAct = DragonNone;
        dragonWait = -1;
        Vector3 end = IglooHit,
            wreck = new Vector3(-7, 0, 9);
        wreck.y = H(wreck.x, wreck.z) + 5.2f;
        Vector3 way = end - wreck;
        way.y = 0;
        way.Normalize();
        Vector3 middle = Vector3.Lerp(wreck, end, .55f);
        middle.y = Max(H(middle.x, middle.z), end.y) + 11;
        PlanTossPath(
            new List<Vector3>
            {
                wreck - way * 62 + Vector3.up * 46,
                wreck - way * 26 + Vector3.up * 17,
                wreck,
                wreck + way * 9 + Vector3.up * 11, // steil hoch, sonst reißt es durch die Baumkronen
                middle,
                end - way * 5 + Vector3.up * 3,
                end,
            }
        );
        fallTouched = fallEnds = false;
        fallSpin = cfg.fallSpin;
        TimeFall();
        fallAt = TossPoint(0);
        fallWay = way;
        yaw = dir = Atan2(way.x, way.z);
        pitch = .2f;
        StartStory(StoryUfoFall);
        SitInFall();
        lastCameraTime = clock;
        Sound("ufoFall", 1);
        Remark("feedback.ufoFalls", 2.6f);
    }

    float fallSpin, // Drehung um die eigene Achse (rad/s)
        fallTip = 13; // Ausschlag des Taumelns (Grad)
    readonly float[] fallClock = new float[97];

    /// <summary>
    /// Zeitplan der Bahn nach dem Energiesatz: Bergab wird das UFO schneller, im Bogen oben langsamer. Die Gesamtdauer
    /// bleibt cfg.ufoFallTime.
    /// </summary>
    void TimeFall()
    {
        fallTip = 13;
        float top = TossPoint(0).y,
            sum = 0;
        for (int i = 0; i < fallClock.Length; i++)
        {
            float drop = top - TossPoint(tossLength * i / (fallClock.Length - 1)).y;
            sum += 1 / Mathf.Sqrt(Max(90, 260 + 19.6f * cfg.fallGravity * drop));
            fallClock[i] = sum;
        }
        for (int i = 0; i < fallClock.Length; i++)
            fallClock[i] = (fallClock[i] - fallClock[0] * (1 - i / (fallClock.Length - 1f))) / sum;
    }

    float FallWay(float t)
    {
        for (int i = 1; i < fallClock.Length; i++)
            if (fallClock[i] >= t)
            {
                float last = i == 1 ? 0 : fallClock[i - 1];
                return tossLength * (i - 1 + (t - last) / Max(.00001f, fallClock[i] - last)) / (fallClock.Length - 1);
            }
        return tossLength;
    }

    /// <summary>Nach dem Einschlag wippt das UFO im Iglu gedämpft aus und sackt in den Schnee.</summary>
    Matrix4x4 SettlingUfo
    {
        get
        {
            Matrix4x4 rest = WreckedUfo;
            float t = story == StoryUfoFall && fallEnds ? storyTime : 9,
                swing = cfg.crashWobble * Mathf.Exp(-2.4f * t);
            if (t > 4)
                return rest;
            Vector3 push = IglooWound * (.55f * Mathf.Exp(-5 * t) * Cos(t * 15));
            return Matrix4x4.Translate(push)
                * rest
                * Matrix4x4.Rotate(Quaternion.Euler(swing * Sin(t * 13), swing * .8f * Sin(t * 9), swing * .7f * Cos(t * 11)));
        }
    }

    void SitInFall()
    {
        (x, y, z) = (fallAt.x, fallAt.y, fallAt.z);
        camY = y;
        grounded = true;
        biome = Zone(x, z);
    }

    void TickUfoFall(float dt)
    {
        flashWhite = Max(0, flashWhite - dt * .8f);
        dragonView = Mathf.MoveTowards(dragonView, fallEnds ? 0 : .8f, dt);
        if (fallEnds)
        {
            ThrowOut(dt);
            return;
        }
        float t = Sat(storyTime / Max(1.5f, cfg.ufoFallTime));
        Vector3 before = fallAt;
        fallAt = TossPoint(FallWay(t));
        fallTurn += dt * fallSpin;
        fallTip = Lerp(fallTip, 13, Sat(dt * 1.4f));
        SitInFall();
        yaw += Delta(Atan2(fallWay.x, fallWay.z) - yaw) * Sat(dt * 3);
        shake = Max(shake, .05f);
        if (Whole(storyTime * 20) != Whole((storyTime - dt) * 20))
            Burst(fallAt.x, fallAt.y - .5f, fallAt.z, "ember", 3, .2f);
        if (!fallTouched && fallAt.y > before.y)
        {
            // Hier setzt es neben dem Wrack hart auf und springt weiter
            fallTouched = true;
            // Der Rand schrammt über den Boden: Die Drehung bremst und kehrt sich um, das UFO taumelt stärker
            fallSpin *= -cfg.fallGrip;
            fallTip = cfg.fallTumble;
            shake = Max(shake, .3f);
            Sound("crash", .8f);
            for (int i = 0; i < 6; i++)
                Burst(
                    fallAt.x + Rand(-4, 4),
                    fallAt.y - 1.5f,
                    fallAt.z + Rand(-4, 4),
                    "kitGlowSpark",
                    9,
                    .16f
                );
        }
        if (t < 1)
            return;
        fallEnds = true;
        ufoInIgloo = true;
        storyTime = 0;
        Sound("ufoCrash", 1.1f);
        Sound("icecrack", .8f);
        shake = .4f;
        for (int i = 0; i < 10; i++)
            Burst(
                fallAt.x + Rand(-3, 3),
                fallAt.y + Rand(-1, 2),
                fallAt.z + Rand(-2, 3),
                "flake",
                12,
                .2f
            );
        hurlFrom = new Vector3(x, y + 1, z);
    }

    /// <summary>Im Bogen aus der Kuppel in den Schnee vor dem Iglu.</summary>
    void ThrowOut(float dt)
    {
        float t = Sat(storyTime / FallExit);
        var goal = new Vector3(IglooX + 3.4f, 0, IglooZ + 7.6f);
        goal.y = H(goal.x, goal.z);
        // Erst der hohe Bogen, dann ein kurzer Hüpfer durch den Schnee
        float arc = Sat(t / .72f),
            hop = Sat((t - .72f) / .28f);
        Vector3 at = Vector3.Lerp(hurlFrom, goal, arc < 1 ? .84f * arc : .84f + .16f * hop);
        if (arc >= 1)
            at.y = H(at.x, at.z);
        at.y += arc < 1 ? 3.4f * Sin(arc * 3.1415927f) : .55f * Sin(hop * 3.1415927f);
        if (t >= .72f && Sat((storyTime - dt) / FallExit) < .72f)
        {
            Sound("thump", .7f);
            Burst(at.x, at.y + .2f, at.z, "flake", 16, .12f);
        }
        (x, y, z) = (at.x, at.y, at.z);
        camY = y;
        grounded = false;
        dir += dt * 5;
        if (t < 1)
            return;
        ResetStory();
        dragonView = 0;
        biome = Zone(x, z);
        SettleFigure();
        dir = yaw = Atan2(IglooX - x, IglooZ - z);
        lastCameraTime = clock;
        Burst(x, y + .2f, z, "flake", 20, .12f);
        Remark("feedback.ufoCrash", 5);
    }

    // ---------------------------------------------------------------- UFO als Rückweg zur Burg

    /// <summary>Platz des UFOs zu Hause, neben dem Terminal am Wrack.</summary>
    Vector3 HomePad
    {
        get
        {
            Vector3 at = HomeLanding();
            at.x -= Cos(terminal.a) * 9;
            at.z += Sin(terminal.a) * 9;
            at.y = H(at.x, at.z) + 1.1f;
            return at;
        }
    }

    /// <summary>Das wartende UFO zu Hause: Mit dem Schlüssel springt die Figur hinein und fliegt zurück zur Burg.</summary>
    void TickHomeUfo(float dt)
    {
        if (!ufoHome || InRealm || story != StoryNone || state != StatePlaying)
            return;
        Vector3 at = HomePad;
        float near = D(at.x, at.z);
        TickBoarding(at);
        if (story != StoryNone || near > 2.7f || near < .01f || !grounded)
            return;
        x = at.x + (x - at.x) * 2.7f / near;
        z = at.z + (z - at.z) * 2.7f / near;
    }

    // ---------------------------------------------------------------- Darstellung

    Quaternion HurlTumble()
    {
        float t = Sat((storyTime - HurlRelease) / Max(.8f, cfg.hurlTime));
        return Quaternion.Euler(1080 * t, 0, 360 * t);
    }

    /// <summary>Abgeprallter Stoß, Magnet und der zweite Zauber des Königs.</summary>
    void DrawMagpieMagnet()
    {
        var violet = new Color(.72f, .35f, 1);
        var gold = new Color(1, .78f, .3f);
        if (story == StoryDeflect)
        {
            Vector3 target = magpie.at + Vector3.up * 1.2f;
            if (storyTime < BounceSeconds)
                DrawShoveBolt(shieldAt, target, storyTime / BounceSeconds, violet, gold);
            DrawGlow(shieldAt, 2.6f, 1.4f * Sat(1 - storyTime * 2), violet);
            DrawGlow(target, 3.4f, 1.5f * Sat(1 - Abs(storyTime - BounceSeconds) * 3), violet);
            float t = (storyTime - MagnetLeaves) / MagnetFlight;
            if (t > 0 && t < 1 && magnetState == MagnetNone)
            {
                // Er steigt aus dem Gewand auf, zögert und schießt dann auf den Schild zu
                float k = t * t * (1.6f - .6f * t);
                Vector3 goal = (shieldMatrix * MagnetSeat).GetColumn(3),
                    at =
                        Vector3.Lerp(magnetFrom, goal, k)
                        + Vector3.up * (1.2f * Sin(k * 3.1415927f) + .5f * Sin(t * 3.1415927f));
                BeginBright();
                DrawMagnet(
                    Matrix4x4.TRS(
                        at,
                        Quaternion.Slerp(
                            Quaternion.Euler(720 * t, 500 * t, 0),
                            (shieldMatrix * MagnetSeat).rotation,
                            Sat((t - .75f) * 4)
                        ),
                        Vector3.one * Lerp(1.5f, 1.05f * cfg.shieldSize, k)
                    ),
                    false
                );
                EndBright();
                DrawGlow(at, 1.3f, .7f, new Color(1, .5f, .45f));
            }
        }
        if (story != StoryHurl || wrathKing == null)
            return;
        Vector3 body = new Vector3(x, y + 1, z),
            rod = RodTip(wrathKing);
        float load = Curve(Sat(storyTime / HurlRelease));
        if (!hurlFlies)
        {
            DrawGlow(rod, 3.4f * load, 1.7f * load, violet);
            DrawGlow(body, 3 * load, .9f * load, violet);
            for (int i = 0; i < 26; i++)
            {
                float t = Mathf.Repeat(i / 26f + clock * 1.8f, 1);
                Vector3 at =
                    Vector3.Lerp(rod, body, t)
                    + new Vector3(Sin(clock * 9 + i), Cos(clock * 8 + i * 2), Sin(clock * 7 + i))
                        * (.3f * Sin(t * 3.1415927f));
                DrawGlow(at, .5f * load, 1.1f, i % 2 == 0 ? violet : gold);
            }
            return;
        }
        if (storyTime < HurlLands)
        {
            DrawGlow(body, 3.4f, .9f, violet);
            DrawGlow(body, 1.8f, .7f, gold);
            return;
        }
        // Magie rings um das UFO
        Vector3 hull = rideAt + Vector3.up * rideHigh;
        for (int i = 0; i < 24; i++)
        {
            float turn = i * .2618f + clock * (i % 2 == 0 ? 3 : -2.4f);
            DrawGlow(
                hull + new Vector3(6.6f * Sin(turn), 1.4f * Sin(clock * 3 + i), 6.6f * Cos(turn)),
                1.9f,
                .8f,
                i % 2 == 0 ? violet : gold
            );
        }
        DrawGlow(hull, 16, .4f, violet);
    }

    /// <summary>UFO in der eigentlichen Welt: im Absturz, im Iglu steckend oder wartend am Wrack.</summary>
    /// <summary>
    /// Beim Absturz folgt die Kamera ohne an Ästen hängen zu bleiben. Nach dem Einschlag schaut sie von außen auf das Iglu,
    /// aus dem die Figur herausfliegt.
    /// </summary>
    void CrashCamera()
    {
        if (story != StoryUfoFall || !fallEnds)
            return;
        float a = IglooX + 6,
            c = IglooZ + 15;
        (cx, cy, cz) = (a, H(a, c) + 3.4f, c);
        LookAt(IglooX - .6f, H(IglooX, IglooZ) + 3, IglooZ + 1.5f);
        roll = 0;
        fov = 58;
        if (!mild)
            cy += shake * cfg.shakeScale * .4f * Sin(clock * 81);
    }

    float FallingSize(float t) => Lerp(1, cfg.wreckedSize, Curve(Sat((t - .5f) * 2)));

    /// <summary>Rumpf im Absturz: Er trudelt, ganz am Ende dreht er in die Lage, in der er im Iglu steckt.</summary>
    Matrix4x4 FallingHull()
    {
        float t = Sat(storyTime / Max(1.5f, cfg.ufoFallTime));
        Quaternion spin =
            Quaternion.Euler(0, 0, fallTip * Sin(clock * 6))
            * Quaternion.Euler(.7f * fallTip * Cos(clock * 5), fallTurn * 57.3f, 0);
        return Matrix4x4.TRS(
            fallAt,
            Quaternion.Slerp(spin, WreckedUfo.rotation, Curve(Sat((t - .85f) / .15f))),
            Vector3.one * FallingSize(t)
        );
    }

    void DrawUfoAtHome()
    {
        if (InRealm)
            return;
        if (story == StoryUfoFall && !fallEnds)
        {
            float t = Sat(storyTime / Max(1.5f, cfg.ufoFallTime));
            // Vor dem Aufprall schrumpft es auf die Größe, in der es im Iglu steckt
            float size = FallingSize(t);
            DrawUfoHull(FallingHull(), true);
            for (int i = 1; i < 9; i++)
                DrawGlow(
                    TossPoint(FallWay(t) - 2.2f * i),
                    (5.5f - .5f * i) * size,
                    .55f - .055f * i,
                    i % 2 == 0 ? new Color(.72f, .35f, 1) : new Color(1, .5f, .2f)
                );
        }
        else if (ufoInIgloo && Dist(IglooX - cx, IglooZ - cz) < Max(90, cfg.seeProps))
        {
            Matrix4x4 at = SettlingUfo;
            DrawUfoHull(at, true, .35f);
            // Rauch und Funken aus dem Rumpf
            for (int i = 0; i < 6; i++)
            {
                float t = Mathf.Repeat(clock * .22f + i / 6f, 1);
                DrawGlow(
                    at.MultiplyPoint3x4(new Vector3(2.4f, .6f, 1))
                        + new Vector3(.8f * t, 3.4f * t, .4f * Sin(i + clock)),
                    .6f + 1.7f * t,
                    .16f * Sin(t * 3.1415927f),
                    new Color(.7f, .72f, .78f)
                );
            }
        }
        if (ufoHome)
        {
            Vector3 pad = HomePad;
            if (story == StoryRide)
                DrawUfoAt(rideAt + Vector3.up * rideHigh, .3f, true);
            else if (Dist(pad.x - cx, pad.z - cz) < 120)
                DrawUfoAt(pad, .3f, true);
        }
    }

    // ---------------------------------------------------------------- Debug-Menü

    void DrawShieldTools()
    {
        ToolNote(
            "The troll arrives on the UFO return trip. Aim his shield at the king to get the magnet. Aim at fallen loot to collect it."
        );
        DrawGrid(("Turtle shield", shieldOwned, () =>
            {
                shieldOwned = !shieldOwned;
                shieldDropped = false;
            }), ("Magnet on the shield", magnetState == MagnetPlain, () =>
            {
                shieldOwned = true;
                magnetState = magnetState == MagnetPlain ? MagnetNone : MagnetPlain;
            }), ("Before the king with shield", story == StoryDeflect, JumpBeforeKing), ("UFO crashes into the igloo", story == StoryUfoFall, JumpToFall), ("UFO sticks in the igloo", ufoInIgloo, () => ufoInIgloo = !ufoInIgloo), ("UFO waits at the wreck", ufoHome, () => ufoHome = ufoKey = !ufoHome));
    }

    void JumpBeforeKing()
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        shieldOwned = true;
        magnetState = MagnetNone;
        JumpToPrison();
        WarpTo(RealmX - .3f, KeepZ + 1.6f, 0);
        yaw = dir = 3.1415927f;
    }

    void JumpToFall()
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        ResetStory();
        shieldOwned = true;
        if (magnetState == MagnetNone)
            magnetState = MagnetPlain;
        ufoInIgloo = false;
        FallHome();
    }
}
