using UnityEngine;

// Das fliegende Piratenschiff in der Galaxis. Die Figur wacht benommen an Deck auf, daneben fliegt das UFO der
// Gorillas und beschießt das Schiff. Sind alle Koalas über Bord, brennt es, und die Figur muss zum UFO springen.
// Koordinaten relativ zu (RealmX, ShipZ), Bug bei +z. Regler: Debug-Seite "Pirate Ship".
public sealed partial class Fernlicht
{
    const float ShipZ = 3200,
        WakeSeconds = 4.2f, // so lange liegt die Figur, bevor sie aufsteht
        MastZ = 1.5f;
    static readonly Vector3 UfoHome = new Vector3(14.5f, -.3f, 1);

    float shipFire; // 0 = brennt nicht, 1 = lichterloh
    float shipFireTime; // Sekunden seit Ausbruch
    float shipLeft; // so weit bleibt das Schiff im Zeitsprung zurück (m)
    float starSpeed; // Tempo, mit dem die Sterne vorbeiziehen (m/s)
    float starDrift;
    Vector3 leapStart;

    bool ShipBurns => shipFireTime > 0;

    static float ShipHalf(float c)
    {
        float t = Mathf.Clamp01((c + 14) / 29);
        return 4.6f
            * (.8f + .2f * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.25f)))
            * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Clamp01((c - 6) / 9), 2.2f)));
    }

    /// <summary>Abstand über die Reling hinaus, negativ heißt an Deck.</summary>
    static float ShipRail(float a, float c) =>
        Mathf.Max(Mathf.Abs(a) - ShipHalf(c), Mathf.Max(c - 12.5f, -13.4f - c));

    static float ShipEdge(float a, float c) =>
        Mathf.Max(
            ShipRail(a, c) + .45f,
            Mathf.Max(.8f - new Vector2(a, c - MastZ).magnitude, .95f - GunnerRoom(a, c))
        ) - 2.36f;

    /// <summary>Nach der Ohnmacht: Die Figur liegt an Deck, das Bild wird langsam hell.</summary>
    void WakeOnShip()
    {
        x = RealmX;
        z = ShipZ - 5;
        y = camY = 0;
        u = v = w = 0;
        yaw = dir = 0;
        pitch = .3f;
        cameraReach = 1;
        lastCameraTime = clock;
        tide = leaf = dust = snow = 0;
        grounded = true;
        shipFire = shipFireTime = shipLeft = 0;
        starSpeed = cfg.shipSpeed;
        ResetSwim();
        ResetCrew();
        ResetUfo();
        ResetGunners();
        StartStory(StoryWake);
        storyBlack = 1;
        Sound("shipCreak", .6f);
    }

    /// <summary>Benommenheit: 1 beim Aufwachen, klingt dann aus.</summary>
    float Daze =>
        story == StoryWake ? 1
        : story == StoryShip ? 1 - Sat(storyTime / Max(.1f, cfg.dazeTime))
        : 0;

    void TickShip(float dt)
    {
        starDrift += starSpeed * dt;
        flashWhite = Max(0, flashWhite - dt * .7f);
        if (story <= StoryShip)
            dragonView = 0;
        TickUfo(dt);
        TickCrew(dt);
        TickGunners(dt);
        if (story == StoryWake)
        {
            // Zweimal blinzeln, dann aufstehen
            float t = storyTime;
            storyBlack = Sat(
                1 - Sat(t / 1.2f) + Sat(1 - Abs(t - 1.7f) * 4) + Sat(1 - Abs(t - 2.7f) * 5)
            );
            if (t < WakeSeconds)
                return;
            storyBlack = 0;
            StartStory(StoryShip);
            Remark("feedback.pirates", 4);
            return;
        }
        if (story != StoryShip)
            return;
        if (CrewLeft == 0)
            BurnShip(dt);
        // Sprung über die Reling auf der Seite des UFOs
        if (
            ShipBurns
            && !grounded
            && x - RealmX > ShipHalf(z - ShipZ) - 2.4f
            && Abs(z - ShipZ) < 11
        )
        {
            leapStart = new Vector3(x, y, z);
            StartStory(StoryLeap);
            Sound("jump", .6f);
        }
    }

    void BurnShip(float dt)
    {
        float before = shipFireTime;
        shipFireTime += dt;
        if (before <= 0)
        {
            Sound("fireBurst", .9f);
            Remark("feedback.shipBurns", 5);
            shake = .15f;
        }
        shipFire = Curve(Sat(shipFireTime / 7));
        // Wer zu lange an Deck bleibt, verbrennt sich
        if (shipFireTime > cfg.fireGrace && Whole(shipFireTime * 1.5f) != Whole(before * 1.5f))
            Pain(cfg.fireDamage);
        if (Whole(shipFireTime / 9) != Whole(before / 9))
            Remark("feedback.shipBurns", 4);
    }

    void TickLeap(float dt)
    {
        const float seconds = 1.5f;
        TickShip(dt);
        float t = Sat(storyTime / seconds);
        Vector3 goal = NetSpot;
        Vector3 at = Vector3.Lerp(leapStart, goal, t);
        at.y += 3.2f * Sin(t * 3.1415927f);
        (x, y, z) = (at.x, at.y, at.z);
        grounded = false;
        dir += Delta(Atan2(goal.x - leapStart.x, goal.z - leapStart.z) - dir) * Sat(dt * 9);
        yaw += Delta(dir - yaw) * Sat(dt * 3);
        if (t < 1)
            return;
        Sound("thump", .5f);
        shake = .12f;
        StartNet();
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawShipPlace()
    {
        DrawGalaxy();
        DrawUfo();
        if (shipLeft > 400)
            return;
        float drop = -.0006f * shipLeft * shipLeft,
            back = ShipZ - shipLeft;
        Matrix4x4 deck = Matrix4x4.TRS(
            new Vector3(RealmX, drop, back),
            Quaternion.Euler(0, 0, -.08f * shipLeft),
            Vector3.one
        );
        parent = deck;
        Part("shipHull", 0, 0, 0, 0, 0);
        Part("shipMast", 0, 0, MastZ, 0, 0);
        // Das Segel verbrennt von oben her
        float left = 1 - .75f * shipFire,
            wind = 1 + .04f * Sin(clock * 5);
        Put("shipSail", 0, 3.5f * (1 - left), MastZ, 0, 0, 0, 1, left, wind, true);
        Put("shipWheel", 0, 1.05f, -9.3f, 0, 0, .5f * Sin(clock * .8f), 1, 1, 1, true);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 jet = deck.MultiplyPoint3x4(new Vector3(2.3f * s, -1.2f, -15.8f));
            for (int k = 0; k < 6; k++)
                DrawGlow(
                    jet + Vector3.back * (k * .8f),
                    2.8f - .35f * k,
                    1.1f - .15f * k + .1f * Sin(clock * 30 + k),
                    Color.Lerp(new Color(.6f, .9f, 1), new Color(.6f, .3f, 1), k / 5f)
                );
        }
        // Laternen an Bug, Heck und Mast
        for (int i = 0; i < 5; i++)
        {
            Vector3 lamp = deck.MultiplyPoint3x4(
                i == 4
                    ? new Vector3(0, 3, MastZ - .5f)
                    : new Vector3(i % 2 == 0 ? -3.6f : 3.6f, 1.25f, i < 2 ? -12.4f : 8)
            );
            Obj("ember", lamp.x, lamp.y, lamp.z, clock, .16f);
            DrawGlow(lamp, 7, .55f + .04f * Sin(clock * 9 + i), new Color(1, .74f, .36f));
        }
        DrawCrew();
        DrawShipGunners(deck);
        DrawShipFire(deck);
    }

    void DrawShipFire(Matrix4x4 deck)
    {
        if (shipFire <= 0)
            return;
        // Links und am Bug beginnt es, die Seite zum UFO bleibt frei
        for (int i = 0; i < 15; i++)
        {
            float grow = Sat(shipFire * 2.2f - i * .08f);
            if (grow <= 0)
                continue;
            float c = -11.5f + 23 * Scatter(i + 3),
                a = i % 5 == 4 ? .3f : -ShipHalf(c) * (.35f + .6f * Scatter(i + 31)),
                high = i % 5 == 4 ? 3 + 2 * (i / 5) : 0;
            Vector3 at = deck.MultiplyPoint3x4(new Vector3(a, high, i % 5 == 4 ? MastZ : c));
            DrawFlames(at, 1.7f * grow, 4, .35f);
            DrawGlow(
                at + Vector3.up * .8f,
                5 * grow,
                .6f + .1f * Sin(clock * 11 + i),
                new Color(1, .5f, .15f)
            );
        }
        if (Whole(clock * 9) % 2 == 0)
            Burst(RealmX - Rand(0, 3), 1, ShipZ - shipLeft + Rand(-9, 9), "ember", 1, .12f);
    }

    /// <summary>Sterne, Nebel, Asteroiden und Planeten ziehen vorbei. starSpeed streckt die Sterne zu Strichen.</summary>
    void DrawGalaxy()
    {
        BeginFar();
        float rush = Sat((starSpeed - 90) / 400);
        for (int i = 0; i < 150; i++)
        {
            float turn = i * 2.39996f,
                far = 16 + 60 * Scatter(i + 1),
                along =
                    130
                    - Mathf.Repeat(
                        starDrift * (.6f + .8f * Scatter(i + 200)) + 260 * Scatter(i + 60),
                        260
                    );
            float a = RealmX + 6 + Sin(turn) * far,
                h = Cos(turn) * far * .8f,
                c = ShipZ + along,
                length = Min(80, .6f + starSpeed * .045f);
            Put("line", a, h, c, 0, 0, 0, .05f + .16f * rush, .05f + .16f * rush, length, false);
        }
        for (int i = 0; i < 9; i++)
        {
            float along = 260 - Mathf.Repeat(starDrift * .22f + 70 * i, 620),
                side = (i % 2 == 0 ? 1 : -1) * (46 + 34 * Scatter(i + 9));
            var at = new Vector3(RealmX + side, -30 + 62 * Scatter(i + 17), ShipZ + along);
            DrawGlow(at, 120, .34f * cfg.nebulaGlow, CloudTints[i % CloudHues]);
            DrawGlow(
                at + new Vector3(18, 14, 22),
                70,
                .3f * cfg.nebulaGlow,
                CloudTints[(i + 2) % CloudHues]
            );
            if (i % 3 == 0)
                Put(
                    "spacePlanet",
                    at.x,
                    at.y - 6,
                    at.z,
                    clock * .05f + i,
                    .3f,
                    0,
                    9 + i,
                    9 + i,
                    9 + i,
                    false
                );
        }
        for (int i = 0; i < 16; i++)
        {
            float turn = i * 1.7f,
                far = 21 + 24 * Scatter(i + 70),
                along = 120 - Mathf.Repeat(starDrift * .9f + 240 * Scatter(i + 90), 240),
                size = .6f + 1.9f * Scatter(i + 33);
            Obj(
                "spaceRock",
                RealmX + 7 + Sin(turn) * far,
                Cos(turn) * far,
                ShipZ + along,
                clock + i,
                size
            );
        }
        EndFar();
    }

    /// <summary>Kamera schwankt, solange die Figur benommen ist.</summary>
    void DazeCamera()
    {
        float daze = Daze * (mild ? .3f : 1);
        if (daze <= 0)
            return;
        pitch += .0016f * daze * Sin(clock * 1.9f);
        yaw += .0022f * daze * Sin(clock * 1.3f);
        tilt = .1f * daze * Sin(clock * 1.1f);
    }
}
