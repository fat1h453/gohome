using UnityEngine;

// Der schwebende Wasserplanet unter Wasser: ein Netz aus Rinnen zwischen Riffhängen. Koordinaten in dieser Datei sind
// relativ zum Startbecken (RealmX, SeaZ). Nach dem Aufschlag sinken beide Drachen in den Graben neben dem Becken und
// ertrinken, danach schwimmt die Figur. Regler: Debug-Seite "Water Planet".
public sealed partial class Fernlicht
{
    const float SeaDeep = 1.3f, // so tief schwimmt die Figur höchstens über dem Grund
        SeaGraves = 24; // Tiefe des Grabens neben dem Startbecken

    // Knoten der Rinnen (rechts, vorne) und ihre halbe Breite
    static readonly Vector3[] SeaNodes =
    {
        new Vector3(0, 0, 13),
        new Vector3(0, 36, 6.5f),
        new Vector3(-25, 60, 6),
        new Vector3(25, 58, 6),
        new Vector3(-2, 88, 7.5f),
        new Vector3(-34, 104, 6),
        new Vector3(22, 114, 6),
        new Vector3(10, 142, 7),
        new Vector3(-17, 164, 6),
        new Vector3(31, 168, 6),
        new Vector3(4, 196, 9),
        new Vector3(4, 214, 9),
        new Vector3(4, 236, 12),
    };

    // Verbindungen. Nach links am Knoten 4 geht es in eine Sackgasse, alle anderen Abzweigungen führen wieder zusammen
    static readonly Vector2Int[] SeaLinks =
    {
        new Vector2Int(0, 1),
        new Vector2Int(1, 2),
        new Vector2Int(1, 3),
        new Vector2Int(2, 4),
        new Vector2Int(3, 4),
        new Vector2Int(4, 5),
        new Vector2Int(4, 6),
        new Vector2Int(6, 7),
        new Vector2Int(7, 8),
        new Vector2Int(7, 9),
        new Vector2Int(8, 10),
        new Vector2Int(9, 10),
        new Vector2Int(10, 11),
        new Vector2Int(11, 12),
    };

    Mesh seaFloor;

    /// <summary>Abstand zum Rand der nächsten Rinne. Negativ heißt mitten im Wasser.</summary>
    static float SeaBank(float a, float c)
    {
        float best = 99;
        var at = new Vector2(a, c);
        foreach (Vector2Int link in SeaLinks)
        {
            Vector3 from = SeaNodes[link.x],
                to = SeaNodes[link.y];
            Vector2 way = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(at - (Vector2)from, way) / way.sqrMagnitude);
            best = Min(
                best,
                Vector2.Distance(at, (Vector2)from + way * t) - Mathf.Lerp(from.z, to.z, t)
            );
        }
        return best;
    }

    float SeaGround(float a, float c)
    {
        float bank = SeaBank(a, c) + .7f * Sin(a * .6f + 1.3f * Sin(c * .31f)),
            floor = .35f * Sin(a * .37f) * Cos(c * .29f) + .12f * Sin(a * 1.3f + c * .9f);
        floor += 7.4f * Curve(Sat((bank + 1.5f) / 6.5f)) + .12f * Max(0, bank - 5);
        // Graben hinter dem Startbecken, dort versinken die Drachen
        return floor - SeaGraves * Curve(Sat((9 - Dist(a, (c + 16) * .8f)) / 7));
    }

    /// <summary>Bis hierher darf die Figur schwimmen. H ist der Grund, dort steigt das Riff an.</summary>
    static float SeaEdge(float a, float c) => SeaBank(a, c) - 2.4f;

    void EnterSea()
    {
        dragonAct = DragonDuels;
        x = RealmX;
        z = SeaZ;
        y = SeaTop - 3.6f;
        camY = y;
        u = w = 0;
        v = -4;
        grounded = false;
        yaw = dir = 0;
        pitch = .12f;
        cameraReach = 1;
        lastCameraTime = clock;
        tide = 1;
        leaf = dust = snow = 0;
        storyVeil = new Color(.75f, .95f, 1, .9f);
        StartStory(StorySink);
        ResetSwim();
        seaRound = 0;
        pufferOpen = 0;
        Bubbles(new Vector3(x, y, z), 40, 3);
    }

    /// <summary>Luftblasen in einer Wolke um den Punkt.</summary>
    void Bubbles(Vector3 at, int count, float wide)
    {
        for (int i = 0; i < count; i++)
        {
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            f.id = "seaBubble";
            f.x = at.x + Rand(-wide, wide);
            f.y = at.y + Rand(-wide, wide) * .6f;
            f.z = at.z + Rand(-wide, wide);
            f.ttl = Rand(1, 2.4f);
            f.u = Rand(-.4f, .4f);
            f.v = Rand(.7f, 2);
            f.w = Rand(-.4f, .4f);
            f.size = Rand(.05f, .16f);
        }
    }

    /// <summary>Unter Wasser bleibt auch die Kamera unter dem Wasserspiegel.</summary>
    void DiveCamera()
    {
        if (InRealm && StoryPlace == PlaceSea && story != StoryFlight)
            cy = Min(cy, SeaTop - .8f);
    }

    const float SinkSeconds = 7.4f, // so lange sieht die Figur den Drachen nach
        SinkTurns = 5; // dann dreht sie sich zur Rinne, die Federn laufen an

    void TickWaterPlanet(float dt)
    {
        biome = BiomeWater;
        flashWhite = Max(0, flashWhite - dt * .6f);
        dragonView = Mathf.MoveTowards(dragonView, story == StorySink ? .35f : 0, dt * .5f);
        drownTime = story == StorySink ? storyTime : drownTime + dt;
        if (drownTime < DrownSeconds && Whole(drownTime * 5) != Whole((drownTime - dt) * 5))
            for (int i = 0; i < 2; i++)
                Bubbles(DrownedAt(i) + Vector3.up, 3, 1.6f);
        if (drownTime > DrownSeconds)
            dragonAct = DragonNone;
        if (story != StorySink)
        {
            TickEels(dt);
            TickPuffer(dt);
            return;
        }
        if (storyTime - dt < 1.1f && storyTime >= 1.1f)
            Sound("dragonDrown", cfg.dragonVolume);
        // Die Figur sinkt aus den Krallen und schaut den Drachen nach
        y = Lerp(SeaTop - 3.6f, SwimHeight(x, z), Curve(Sat(storyTime / 2.6f)));
        camY = y;
        bool leaves = storyTime > SinkTurns;
        yaw += Delta((leaves ? 0 : 3.05f) - yaw) * Sat(dt * (leaves ? 1.9f : 1.3f));
        dir = yaw;
        if (leaves)
            TurnSprings(dt, .8f);
        if (leaves && storyTime - dt <= SinkTurns)
        {
            Sound(boots ? "bootSpring" : "bubble", .7f);
            Remark("feedback.drowned", 3.4f);
        }
        pitch = Lerp(pitch, leaves ? .14f : .32f, dt);
        if (storyTime < SinkSeconds)
            return;
        StartStory(StorySwim);
        yaw = dir = 0;
        Remark(boots ? "feedback.springs" : "feedback.swimming", 4);
    }

    // ---------------------------------------------------------------- die ertrinkenden Drachen

    const float DrownSeconds = 17;
    float drownTime = 99;

    /// <summary>Ort eines sinkenden Drachen: 0 = Burgdrache, 1 = Eisdrache.</summary>
    Vector3 DrownedAt(int i)
    {
        float t = drownTime,
            deep = Curve(Sat(t / DrownSeconds)),
            side = i == 0 ? -5.5f : 6;
        return new Vector3(
            RealmX + side * (1 - .55f * deep) + .5f * Sin(t * .8f + i),
            Lerp(SeaTop - 1.5f, -SeaGraves + 3.4f + 1.5f * i, deep),
            SeaZ - 9.5f - 5 * deep + 3 * i
        );
    }

    /// <summary>Erst schlagen sie noch um sich, dann erschlaffen Flügel und Hals.</summary>
    void ShapeDrowning(Drake d, int i)
    {
        float t = drownTime,
            limp = Curve(Sat((t - 4) / 6)),
            fight = 1 - limp;
        d.at = DrownedAt(i);
        d.dir = 2.2f + 1.9f * i + .1f * t;
        d.pitch = -.35f * limp + .3f * fight * Sin(t * 2.4f + i);
        d.bank = (i == 0 ? 1 : -1) * (.9f * limp + .5f * fight * Sin(t * 1.9f + i));
        d.flap = i * .3f + Min(t, 9) * .55f * fight;
        d.look = .6f * fight * Sin(t * 1.7f + i);
        d.growl = fight * (.5f + .5f * Sin(t * 3 + i));
        d.reach = 0;
        d.grip = 0;
        d.swipe = 0;
        d.resting = false;
    }

    void DrawDrowned()
    {
        if (drownTime > DrownSeconds || cz > SeaZ + 60)
            return;
        ShapeDrowning(iceDrake, 1);
        iceDrake.size = cfg.dragonSize * cfg.iceDragonSize;
        DrawDrake(iceDrake);
    }

    // ---------------------------------------------------------------- Darstellung

    const int FloorCells = 96;

    /// <summary>Meeresboden aus der Bodenfunktion, einmal beim ersten Besuch gebaut.</summary>
    void BuildSeaFloor()
    {
        const float left = -62,
            back = -44,
            wide = 126,
            deep = 290;
        const int rows = 200;
        var points = new Vector3[(FloorCells + 1) * (rows + 1)];
        var colors = new Color32[points.Length];
        var corners = new int[FloorCells * rows * 6];
        Color sand = new Color(.86f, .76f, .5f),
            rock = new Color(.34f, .4f, .56f),
            weed = new Color(.2f, .55f, .42f),
            pink = new Color(.8f, .42f, .56f);
        for (int j = 0, k = 0; j <= rows; j++)
        for (int i = 0; i <= FloorCells; i++, k++)
        {
            float a = left + wide * i / FloorCells,
                c = back + deep * j / rows,
                high = SeaGround(a, c),
                spot = .5f + .5f * Sin(a * .9f + 2 * Sin(c * .4f)) * Cos(c * .7f);
            points[k] = new Vector3(a, high, c);
            Color bank = Color.Lerp(Color.Lerp(rock, weed, spot), pink, Sat(spot * 3 - 2.1f));
            colors[k] =
                Color.Lerp(sand * (.86f + .14f * spot), bank, Sat((high - .9f) / 1.8f))
                * (high < -2 ? .45f : 1);
        }
        for (int j = 0, k = 0; j < rows; j++)
        for (int i = 0; i < FloorCells; i++)
        {
            int p = j * (FloorCells + 1) + i,
                q = p + FloorCells + 1;
            foreach (int corner in new[] { p, q, p + 1, p + 1, q, q + 1 })
                corners[k++] = corner;
        }
        seaFloor = new Mesh
        {
            name = "seaFloor",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
        };
        seaFloor.vertices = points;
        seaFloor.colors32 = colors;
        seaFloor.triangles = corners;
        seaFloor.RecalculateBounds();
        meshes["seaFloor"] = seaFloor;
    }

    void DrawWaterPlanet()
    {
        if (story == StoryFlight)
            return;
        if (InGullet)
        {
            DrawPuffer();
            return;
        }
        if (seaFloor == null)
            BuildSeaFloor();
        Obj("seaFloor", RealmX, 0, SeaZ, 0, 1);
        // Wasserspiegel von unten, dasselbe Material wie das Meer zu Hause
        Put("seaRoof", RealmX, SeaTop, SeaZ + 100, 0, 0, 0, 1, 1, 1, false);
        DrawSunShafts();
        DrawReef();
        DrawPuffer();
    }

    /// <summary>Lichtbündel, die von der Oberfläche herabfallen und langsam wandern.</summary>
    void DrawSunShafts()
    {
        for (int i = 0; i < 9; i++)
        {
            float along = Mathf.Floor(cz / 14) * 14 + (i % 3 - .5f) * 14,
                side = (i / 3 - 1) * 9 + 4 * Sin(clock * .2f + i * 2);
            for (int k = 0; k < 5; k++)
                DrawGlow(
                    new Vector3(cx + side + k * .6f, SeaTop - 1 - k * 1.7f, along + 9),
                    5 - .5f * k,
                    .05f * (1 + .5f * Sin(clock * .7f + i)),
                    new Color(.6f, 1, .95f)
                );
        }
    }
}
