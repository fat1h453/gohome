using UnityEngine;

// Seegefecht zwischen Piratenschiff und UFO: Koalas und Gorillas bedienen auf beiden Seiten Kanonen und beschießen
// einander. Dazu kreisen Papageien um den Mast, und an Deck klirren Säbel. Die Kugeln treffen nur die Schiffe, nie die
// Figur. Modell der Kanone: Blender/build_tale_models.py. Regler: Debug-Seite "Pirate Ship".
public sealed partial class Fernlicht
{
    const int ShipGuns = 3,
        UfoGuns = 2,
        GunBalls = 12;
    const float BallSeconds = .75f;

    /// <summary>Kanone mit ihrem Kanonier.</summary>
    class Gunner
    {
        public Vector3 at; // Kanone, relativ zu Schiff oder UFO
        public float turn; // Richtung des Rohrs
        public float wait; // Zeit bis zum Schuss (s)
        public float kick; // Rückstoß, klingt von 1 auf 0 ab
        public Koala koala; // auf dem Schiff
    }

    struct GunBall
    {
        public Vector3 from;
        public Vector3 to;
        public float time; // ab 1 ist sie eingeschlagen
        public bool forUfo;
    }

    readonly Gunner[] shipGunners = new Gunner[ShipGuns];
    readonly Gunner[] ufoGunners = new Gunner[UfoGuns];
    readonly GunBall[] gunBalls = new GunBall[GunBalls];
    int nextBall;
    float swordNext;
    float parrotNext;

    static readonly float[] ShipGunSpots = { -8.2f, -3.4f, 1.6f }; // vorne steht die Mannschaft

    void ResetGunners()
    {
        for (int i = 0; i < ShipGuns; i++)
        {
            float c = ShipGunSpots[i],
                rail = ShipHalf(c);
            shipGunners[i] = new Gunner
            {
                at = new Vector3(rail - .55f, 0, c),
                turn = 1.5707963f,
                wait = 1 + .9f * i,
                koala = new Koala
                {
                    at = new Vector3(rail - 1.75f, 0, c - .1f),
                    dir = 1.5707963f,
                    stride = 2 * i,
                },
            };
        }
        for (int i = 0; i < UfoGuns; i++)
            ufoGunners[i] = new Gunner
            {
                at = new Vector3(-2.75f, 0, i == 0 ? 4.35f : -4.35f),
                turn = -1.5707963f,
                wait = 1.5f + 1.3f * i,
            };
        for (int i = 0; i < GunBalls; i++)
            gunBalls[i].time = 1;
        swordNext = 1;
        parrotNext = 2;
    }

    /// <summary>Führt einen Koala um einen Kanonier herum, der ihm auf dem Weg zur Figur im Weg steht.</summary>
    static Vector3 AroundGunners(Vector3 at, Vector3 way)
    {
        foreach (float spot in ShipGunSpots)
        {
            Vector3 off = at - new Vector3(ShipHalf(spot) - 1.4f, 0, spot);
            off.y = 0;
            float far = off.magnitude;
            if (far > 1.5f || far < .001f || Vector3.Dot(off, way) > 0)
                continue;
            // An der Reling ist kein Platz, also immer auf der Seite der Decksmitte vorbei
            var side = new Vector3(-Mathf.Abs(off.z), 0, off.x * Mathf.Sign(off.z));
            return (side + off * .6f) / far;
        }
        return Vector3.zero;
    }

    /// <summary>Platz der Kanoniere an Deck, dort kommt die Figur nicht hindurch.</summary>
    static float GunnerRoom(float a, float c)
    {
        float least = 99;
        foreach (float spot in ShipGunSpots)
            least = Mathf.Min(least, new Vector2(a - ShipHalf(spot) + 1.4f, c - spot).magnitude);
        return least;
    }

    Vector3 ShipDeck => new Vector3(RealmX, 0, ShipZ - shipLeft);

    void TickGunners(float dt)
    {
        bool fights = story == StoryWake || story == StoryShip || story == StoryLeap;
        foreach (Gunner g in shipGunners)
        {
            g.kick = Max(0, g.kick - dt * 1.8f);
            if (g.koala.over)
            {
                g.koala.overTime += dt;
                g.koala.push += new Vector3(0, -7, -9) * dt;
                g.koala.at += g.koala.push * dt;
                continue;
            }
            if (ShipBurns)
            {
                // Das Schiff brennt: Auch die Kanoniere springen, auf der Seite ohne UFO
                Overboard(g.koala, Vector3.left);
                g.koala.push = new Vector3(-13, 8.5f, 2);
                continue;
            }
            g.wait -= dt;
            if (!fights || g.wait > 0)
                continue;
            Vector3 muzzle = ShipDeck + g.at + Rotation(g.turn, 0, 0) * new Vector3(0, .62f, 1.12f);
            ShootGun(g, muzzle, UfoAt + new Vector3(-4.6f, Rand(-.6f, .9f), Rand(-3, 3)), true);
        }
        foreach (Gunner g in ufoGunners)
        {
            g.kick = Max(0, g.kick - dt * 1.8f);
            g.wait -= dt;
            if (!fights || g.wait > 0)
                continue;
            Vector3 muzzle = UfoAt + g.at + Rotation(g.turn, 0, 0) * new Vector3(0, .62f, 1.12f);
            float c = Rand(-10, 10);
            // Sie zielen auf die Bordwand unter der Reling
            ShootGun(
                g,
                muzzle,
                new Vector3(RealmX + ShipHalf(c), -Rand(.3f, 1.8f), ShipZ + c),
                false
            );
        }
        for (int i = 0; i < GunBalls; i++)
        {
            if (gunBalls[i].time >= 1)
                continue;
            gunBalls[i].time += dt / BallSeconds;
            if (gunBalls[i].time >= 1)
                HitByGun(gunBalls[i]);
        }
        TickDeckSounds(dt, fights);
    }

    void ShootGun(Gunner g, Vector3 from, Vector3 to, bool forUfo)
    {
        g.wait = Max(.5f, cfg.gunEvery) * Rand(.75f, 1.3f);
        g.kick = 1;
        gunBalls[nextBall] = new GunBall
        {
            from = from,
            to = to,
            forUfo = forUfo,
        };
        nextBall = (nextBall + 1) % GunBalls;
        SoundAt("cannonShot", .55f * cfg.gunVolume, from.x, from.y, from.z);
        Burst(from.x, from.y, from.z, "ember", 9, .15f);
    }

    void HitByGun(GunBall ball)
    {
        Vector3 at = ball.to;
        Burst(at.x, at.y, at.z, ball.forUfo ? "kitGlowSpark" : "ember", 14, .18f);
        SoundAt(ball.forUfo ? "ufoHit" : "shipCreak", .45f * cfg.gunVolume, at.x, at.y, at.z);
        if (ball.forUfo)
            ufoJolt = Max(ufoJolt, .45f);
        else if (story == StoryShip)
            shake = Max(shake, .05f);
    }

    /// <summary>Säbelklirren und Papageien, irgendwo an Deck.</summary>
    void TickDeckSounds(float dt, bool fights)
    {
        if (!fights)
            return;
        swordNext -= dt;
        if (swordNext <= 0 && CrewLeft > 0)
        {
            swordNext = Max(.3f, cfg.swordEvery) * Rand(.5f, 1.5f);
            SoundAt(
                Rand(0, 1) < .65f ? "swordClash" : "swordSwing",
                .5f * cfg.swordVolume,
                RealmX + Rand(-3, 3),
                1.2f,
                ShipZ + Rand(-8, 10)
            );
        }
        parrotNext -= dt;
        if (parrotNext > 0 || cfg.shipParrots < .5f)
            return;
        parrotNext = Rand(2.2f, 5);
        Vector3 bird = ParrotAt(Whole(Rand(0, cfg.shipParrots - .01f)));
        SoundAt("parrot", .7f, bird.x, bird.y, bird.z);
    }

    // ---------------------------------------------------------------- Darstellung

    Vector3 ParrotAt(int i)
    {
        float turn = clock * (.35f + .12f * Scatter(i)) + i * 2.4f,
            far = 5.5f + 4 * Scatter(i + 60);
        return ShipDeck
            + new Vector3(
                Sin(turn) * far,
                5 + 2.6f * Scatter(i + 90) + .8f * Sin(clock * .9f + i),
                MastZ + Cos(turn) * far
            );
    }

    void DrawShipParrots()
    {
        for (int i = 0; i < Whole(cfg.shipParrots); i++)
        {
            Vector3 at = ParrotAt(i);
            float turn = clock * (.35f + .12f * Scatter(i)) + i * 2.4f;
            Root(at.x, at.y, at.z, turn + 1.5707963f, -.08f * Cos(clock * .9f + i), -.35f, 1.7f);
            Part("parrot", 0, 0, 0, 0, 0);
            float flap = .1f + .7f * Sin(clock * 12 + i * 2);
            for (int side = -1; side <= 1; side += 2)
                Put("parrotWing", .083f * side, .027f, 0, 0, 0, side * flap, side, 1, 1, true);
        }
    }

    void DrawGun(Gunner g, Vector3 at)
    {
        float kick = Curve(g.kick);
        Vector3 back = Rotation(g.turn, 0, 0) * new Vector3(0, 0, -.35f * kick);
        parent = Matrix4x4.TRS(at + back, Rotation(g.turn, -.1f * kick, 0), Vector3.one);
        Put("shipGun", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (g.kick < .75f)
            return;
        DrawGlow(
            parent.MultiplyPoint3x4(new Vector3(0, .62f, 1.3f)),
            2.4f,
            1.5f * (g.kick - .5f),
            new Color(1, .65f, .25f)
        );
    }

    /// <summary>Kanonen, Koalas und Papageien am Schiff.</summary>
    void DrawShipGunners(Matrix4x4 deck)
    {
        for (int i = 0; i < ShipGuns; i++)
        {
            Gunner g = shipGunners[i];
            DrawGun(g, deck.MultiplyPoint3x4(g.at));
            // Nach dem Schuss zuckt er zurück, kurz davor duckt er sich
            g.koala.hurt = .3f * g.kick;
            if (g.koala.overTime < 5)
                DrawKoala(g.koala, i + 7);
        }
        DrawShipParrots();
    }

    /// <summary>Gorillas an den Kanonen des UFOs und alle Kugeln in der Luft.</summary>
    void DrawUfoGunners(Vector3 ufo)
    {
        for (int i = 0; i < UfoGuns; i++)
        {
            Gunner g = ufoGunners[i];
            Vector3 gun = ufo + g.at,
                stand = gun + new Vector3(1.35f, 0, 0);
            DrawGun(g, gun);
            // Beide Hände liegen am Verschluss der Kanone, beim Schuss reißt es ihn zurück
            apeAct = new ApeAct
            {
                upright = .75f,
                left = 1,
                right = 1,
                leftAt = new Vector3(-.2f, .85f, .72f - .3f * g.kick),
                rightAt = new Vector3(.2f, .85f, .72f - .3f * g.kick),
            };
            DrawStoryApe(stand, g.turn, new Mood(), 0, 0);
            parent = apeHead;
            Put("pirateHat", 0, .4f, .1f, 0, -.1f, 0, 1.1f, 1.1f, 1.1f, true);
        }
        foreach (GunBall ball in gunBalls)
        {
            if (ball.time >= 1)
                continue;
            for (int k = 0; k < 5; k++)
            {
                float t = Max(0, ball.time - .035f * k);
                Vector3 at =
                    Vector3.Lerp(ball.from, ball.to, t) + Vector3.up * (1.2f * Sin(t * 3.1415927f));
                if (k == 0)
                    Obj("coal", at.x, at.y, at.z, clock * 5, .3f);
                DrawGlow(at, 1.2f - .18f * k, .6f - .1f * k, new Color(1, .5f, .2f));
            }
        }
    }
}
