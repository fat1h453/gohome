using UnityEngine;

// Das UFO der Gorillas. Sie sehen aus wie der Gorilla aus dem Dschungel, tragen schwarze Piratenhüte und Harpunen auf
// dem Rücken, die sie wie Gewehre anlegen. Springt die Figur an Bord, fangen sie sie mit einem Netz, und das UFO rast
// zum Gorillaplaneten.
public sealed partial class Fernlicht
{
    const int UfoApes = 3;
    const float NetSeconds = 4.6f,
        BoltSeconds = .4f;

    /// <summary>Haltung, in die die Handlung einen Gorilla zwingt. Punkte relativ zu seinen Füßen.</summary>
    struct ApeAct
    {
        public float upright; // steht aufrecht, 0 bis 1
        public float left; // wie stark die linke Hand zu leftAt greift
        public float right;
        public Vector3 leftAt;
        public Vector3 rightAt;
    }

    ApeAct apeAct; // gilt für den nächsten DrawGorilla
    Matrix4x4 apeHead; // Kopf des zuletzt gezeichneten Gorillas
    Matrix4x4 apeTrunk; // Rumpf des zuletzt gezeichneten Gorillas
    readonly Animal storyApe = new Animal
    {
        id = "gorilla",
        life = 1,
        health = 1,
    };

    readonly float[] apeShot = new float[UfoApes]; // Sekunden seit dem letzten Schuss
    Vector3 boltGoal;
    int boltApe;
    float ufoJolt; // Stoß durch eine Kanonenkugel
    float warpPart; // Zeitsprung, 0 bis 1

    static readonly Vector3[] UfoPosts =
    {
        new Vector3(-2.7f, 0, 2.9f),
        new Vector3(-2.7f, 0, -2.9f),
        new Vector3(.6f, 0, 3.9f),
    };

    Vector3 UfoAt =>
        new Vector3(RealmX, 0, ShipZ)
        + UfoHome
        + new Vector3(
            .5f * Sin(clock * .8f),
            (.35f * Sin(clock * 1.3f) + .5f * ufoJolt * Sin(clock * 21)) * (1 - warpPart),
            .7f * Sin(clock * .5f)
        );

    /// <summary>Platz der gefangenen Figur auf dem UFO.</summary>
    Vector3 NetSpot => UfoAt + new Vector3(-3.2f, 0, 0);

    void ResetUfo()
    {
        for (int i = 0; i < UfoApes; i++)
            apeShot[i] = 1.2f * i;
        ufoJolt = warpPart = 0;
    }

    void TickUfo(float dt)
    {
        ufoJolt = Max(0, ufoJolt - dt * 1.6f);
        if (story >= StoryNet)
            return;
        for (int i = 0; i < UfoApes; i++)
        {
            float before = apeShot[i];
            apeShot[i] += dt;
            float pause = Max(1.5f, cfg.gorillaPause);
            if (before < BoltSeconds && apeShot[i] >= BoltSeconds && boltApe == i)
            {
                Burst(boltGoal.x, boltGoal.y, boltGoal.z, "ember", 9, .14f);
                SoundAt("harpoonHit", .5f, boltGoal.x, boltGoal.y, boltGoal.z);
            }
            if (apeShot[i] < pause + .4f * i)
                continue;
            apeShot[i] = 0;
            boltApe = i;
            boltGoal = new Vector3(RealmX + 4.4f, -Rand(.3f, 1.6f), ShipZ + Rand(-9, 9));
            Vector3 from = UfoAt + UfoPosts[i];
            SoundAt("harpoonShot", .6f, from.x, from.y + 1, from.z);
        }
    }

    void StartNet()
    {
        StartStory(StoryNet);
        for (int i = 0; i < UfoApes; i++)
            apeShot[i] = 9;
    }

    void TickNet(float dt)
    {
        StepShip(dt);
        Vector3 at = NetSpot;
        (x, y, z) = (at.x, at.y, at.z);
        grounded = true;
        dir += Delta(1.2f - dir) * Sat(dt * 3);
        yaw += Delta(.55f - yaw) * Sat(dt * 1.4f);
        pitch = Lerp(pitch, .22f, dt);
        float before = storyTime - dt;
        if (before < .5f && storyTime >= .5f)
        {
            apeShot[0] = apeShot[1] = 0;
            Sound("harpoonShot", .9f);
        }
        if (before < .85f && storyTime >= .85f)
        {
            Sound("netThrow", .8f);
            Remark("feedback.net", 3);
            shake = .1f;
        }
        if (storyTime < NetSeconds)
            return;
        StartStory(StoryWarp);
        Sound("warpRise", .9f);
        Remark("feedback.warp", 3);
    }

    /// <summary>Der Hintergrund läuft auch weiter, wenn die Figur nicht mehr an Deck ist.</summary>
    void StepShip(float dt)
    {
        int now = story;
        TickShip(dt);
        if (story != now)
            StartStory(now);
    }

    void TickWarp(float dt)
    {
        float seconds = Max(2, cfg.warpTime);
        warpPart = Sat(storyTime / seconds);
        starSpeed = Lerp(cfg.shipSpeed, cfg.warpSpeed, Sq(warpPart));
        shipLeft += dt * (4 + 260 * Sq(warpPart));
        StepShip(dt);
        Vector3 at = NetSpot;
        (x, y, z) = (at.x, at.y, at.z);
        yaw += Delta(.12f - yaw) * Sat(dt);
        pitch = Lerp(pitch, .02f, dt * 1.2f);
        shake = Max(shake, (mild ? .02f : .07f) * warpPart);
        storyVeil = new Color(.7f, .85f, 1, .5f * Sq(Sat((warpPart - .7f) / .3f)));
        if (warpPart < 1)
            return;
        Sound("warpJump", 1);
        flashWhite = 1;
        storyVeil = new Color(1, 1, 1, 1);
        shake = .25f;
        LandOnApePlanet();
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawUfo() => DrawUfoAt(UfoAt, 0, false);

    bool domeReady;

    /// <summary>Das Glas der Kuppel. Der Shader liest die Helligkeit aus den UVs: unten zart, oben und in Streifen heller.</summary>
    Mesh DomeGlass()
    {
        if (!meshes.TryGetValue("ufoGlass", out Mesh glass) || domeReady)
            return glass;
        domeReady = true;
        Vector3[] points = glass.vertices;
        var shine = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            float turn = Mathf.Atan2(points[i].x, points[i].z),
                streak = Mathf.Pow(Mathf.Max(0, Mathf.Sin(2 * turn + .8f)), 6),
                bright = Mathf.Clamp01(.36f + .09f * points[i].y + .28f * streak);
            shine[i] = new Vector2(.5f + .5f * (1 - bright), .5f);
        }
        glass.uv = shine;
        return glass;
    }

    /// <summary>Die Figur ist an Bord des fliegenden UFOs.</summary>
    bool AboardUfo =>
        story >= StoryNet && story <= StoryLanding
        || story == StoryRide
        || story == StoryHurl && storyTime > HurlLands
        || story == StoryUfoFall && !fallEnds;

    /// <summary>UFO samt Besatzung. home = es steht auf dem Gorillaplaneten, dann ist niemand an Bord.</summary>
    void DrawUfoAt(Vector3 at, float turn, bool home)
    {
        float lean = home ? 0 : -.06f * Sin(clock * .8f) + .1f * ufoJolt * Sin(clock * 17);
        DrawUfoHull(Matrix4x4.TRS(at, Rotation(turn, 0, lean * (1 - warpPart)), Vector3.one), home);
        if (home)
            return;
        for (int i = 0; i < UfoApes; i++)
            DrawUfoApe(i, at);
        DrawUfoGunners(at);
        DrawNet();
    }

    /// <summary>Rumpf, Kuppel, Klappe und Lichter in beliebiger Lage. lights dämpft Lampen und Antrieb.</summary>
    void DrawUfoHull(Matrix4x4 hull, bool home, float lights = 1)
    {
        float size = hull.lossyScale.x;
        parent = hull;
        Part("ufoHull", 0, 0, 0, 0, 0);
        parent = hull;
        Part("ufoFrame", 0, 0, 0, 0, 0);
        if (DomeGlass() is Mesh glass)
            DrawHolo(HoloGlow, glass, hull, .8f, new Color(.5f, .9f, 1));
        DrawLid(hull);
        for (int i = 0; i < 16; i++)
        {
            float a = i * .3927f;
            float lit = .5f + .5f * Sin(clock * 6 - i * .785f);
            DrawGlow(
                hull.MultiplyPoint3x4(new Vector3(5.55f * Cos(a), -.33f, 5.55f * Sin(a))),
                .9f * size,
                (.25f + .9f * lit) * lights,
                i % 2 == 0 ? new Color(1, .8f, .3f) : new Color(.4f, 1, .8f)
            );
        }
        DrawGlow(
            hull.MultiplyPoint3x4(Vector3.down * 2.6f),
            (6 + 5 * (home ? 0 : warpPart)) * size,
            .7f * lights,
            new Color(1, .5f, .25f)
        );
    }

    /// <summary>Gorilla aus dem Dschungel mit Hut und Harpune. gun: 0 = auf dem Rücken, 1 = im Anschlag.</summary>
    void DrawPirateApe(
        Vector3 at,
        float turn,
        float gun,
        float kick,
        Mood mood,
        string hat,
        float pace = 0,
        float step = 0
    )
    {
        var hold = new Vector3(.28f, 1.42f - .02f * kick, .55f - .16f * kick);
        if (gun > 0)
            apeAct = new ApeAct
            {
                upright = gun,
                left = gun,
                right = gun,
                leftAt = hold + new Vector3(-.12f, -.02f, .55f),
                rightAt = hold + new Vector3(0, -.12f, -.12f),
            };
        DrawStoryApe(at, turn, mood, pace, step);
        parent = apeHead;
        if (hat == "apeFlower")
            Put(hat, .29f, .33f, .1f, .5f, -.25f, -.3f, 1.25f, 1.25f, 1.25f, true);
        else
            Put(hat, 0, .4f, .1f, 0, -.1f, 0, 1.1f, 1.1f, 1.1f, true);
        Matrix4x4 back =
                apeTrunk
                * Matrix4x4.TRS(
                    new Vector3(.1f, .1f, -.72f),
                    Quaternion.Euler(0, 90, 0) * Quaternion.Euler(-48, 0, 0),
                    Vector3.one
                ),
            front =
                Matrix4x4.TRS(at, Rotation(turn, 0, 0), Vector3.one)
                * Matrix4x4.TRS(hold, Quaternion.Euler(-6 * kick, 0, 0), Vector3.one);
        parent = gun > .5f ? front : back;
        Part("harpoonGun", 0, 0, 0, 0, 0);
        if (kick <= 0)
            Part("harpoonBolt", 0, .05f, .75f, 0, 0);
    }

    /// <summary>Gorilla der Reise in der Haltung apeAct und der Größe apeActSize, beide gelten nur für diesen Aufruf.</summary>
    void DrawStoryApe(Vector3 at, float turn, Mood mood, float pace, float step)
    {
        Animal e = storyApe;
        (e.x, e.y, e.z, e.dir) = (at.x, at.y, at.z, turn);
        // Die Eisarme gehören nur dem Gorilla im Dschungel
        float ice = apeIceGrown;
        apeIceGrown = 0;
        DrawGorilla(
            e,
            new Pose
            {
                still = 1 - Sat(pace),
                pace = Sat(pace * .6f),
                step = step,
                time = clock + at.x + at.z,
                mood = mood,
            },
            0
        );
        apeAct = default;
        apeActSize = 1;
        apeIceGrown = ice;
    }

    void DrawUfoApe(int i, Vector3 ufo)
    {
        Vector3 at = ufo + UfoPosts[i];
        bool capture = story >= StoryLeap && story <= StoryNet;
        Vector3 target =
            capture ? new Vector3(x, y + 1, z)
            : apeShot[i] < 1.2f && boltApe == i ? boltGoal
            : new Vector3(RealmX, 0, at.z);
        float turn = Atan2(target.x - at.x, target.z - at.z),
            pause = Max(1.5f, cfg.gorillaPause) + .4f * i,
            gun = story == StoryWarp ? 0
            : capture ? 1
            : Max(Sat((apeShot[i] - pause + .9f) * 3), Sat((1 - apeShot[i]) * 3)),
            kick = Sat(1 - apeShot[i] * 2.2f);
        DrawPirateApe(at, turn, Curve(gun), kick, default, "pirateHat");
        if (boltApe != i || apeShot[i] >= 1.1f || story >= StoryNet)
            return;
        // Harpune mit Seil: hin, kurz stecken, dann ist sie weg
        Vector3 muzzle = at + Rotation(turn, 0, 0) * new Vector3(.28f, 1.5f, 1.8f);
        Vector3 bolt = Vector3.Lerp(muzzle, boltGoal, Sat(apeShot[i] / BoltSeconds));
        Beam(muzzle.x, muzzle.y, muzzle.z, bolt.x, bolt.y, bolt.z, .02f);
        parent = Matrix4x4.TRS(bolt, Quaternion.LookRotation(boltGoal - muzzle), Vector3.one);
        Part("harpoonBolt", 0, 0, -.4f, 0, 0);
    }

    /// <summary>Das Netz fliegt heran, fällt über die Figur und zieht sich zu.</summary>
    void DrawNet()
    {
        if (story != StoryNet && story != StoryWarp)
            return;
        float t = story == StoryWarp ? 9 : storyTime,
            fall = Curve(Sat((t - .5f) / .4f));
        if (fall <= 0)
            return;
        Vector3 from = UfoAt + UfoPosts[0] + new Vector3(0, 3, 0),
            at = Vector3.Lerp(from, new Vector3(x, y, z), fall);
        float open = Lerp(.4f, 1.35f, Sat(fall * 1.6f)) * (1 - .22f * Sat((t - .9f) * 3)),
            jerk = t > 1.2f ? .03f * Sin(clock * 13) * Sat(Sin(clock * 1.4f) * 3) : 0;
        Put("harpoonNet", at.x, at.y, at.z, jerk, jerk, 0, open, .95f, open, false);
        for (int i = 0; i < 2; i++)
        {
            Vector3 post = UfoAt + UfoPosts[i] + Vector3.up * 1.3f;
            Beam(post.x, post.y, post.z, at.x, at.y + .15f, at.z, .022f);
        }
    }
}
