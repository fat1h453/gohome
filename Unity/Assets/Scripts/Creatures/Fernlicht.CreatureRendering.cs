using UnityEngine;

// Darstellung der Tiere.
public sealed partial class Fernlicht
{
    /// <summary>Zeichnet den Gorilla.</summary>
    void Silverback(
        Animal e,
        float pace,
        float t,
        float reach,
        float push,
        float recoil,
        float fall,
        float sink,
        float nightLevel
    )
    {
        float windup = Max(0, -ClipPose(78, (1 - reach) * .555556f)) * 1.4f,
            breathing = .024f * LoopPose(36, clock * 2.7f + e.phase) * (1 - fall);
        float sway = LoopPose(29, t) * pace;
        float sniff = Sq(Max(0, Sin(clock * 1.4f))) * (1 - pace) * (1 - fall) * (e.angry ? 0 : 1);
        float up = .27f * windup + .061f * pace * Sq(Cos(t)) - .117f * push;
        float y0 = Lerp(1.14f + up + breathing, .555f, fall) - sink;
        float surge = .46f * push - .24f * windup - .23f * recoil;
        Root(
            e.x + Sin(e.dir) * surge,
            e.y + y0,
            e.z + Cos(e.dir) * surge,
            e.dir + .069f * sway,
            e.slope + .101f * push - .24f * windup - .14f * recoil + .21f * fall,
            .057f * sway + fall * 1.35f,
            1
        );
        Part("silverback", 0, 0, 0, 0, 0);
        float nod =
            .23f * sniff + .065f * Sin(t * 2) * pace - .21f * windup + .21f * push + .34f * fall;
        float turn = (e.angry ? .026f : .19f) * LoopPose(36, clock * 1.13f) * (1 - fall);
        Put("apeFace", 0, .66f, .48f, turn, nod, -sway * .067f, 1, 1, 1, true);
        float jaw = .038f + windup * .57f + push * .34f + recoil * .35f + .022f * Sin(clock * 4);
        Put(
            "apeJaw",
            .28f * Sin(turn),
            .66f - .21f * Cos(nod) - .285f * Sin(nod),
            .48f + .285f * Cos(nod) - .21f * Sin(nod),
            turn,
            nod + jaw,
            0,
            1,
            1,
            1,
            true
        );
        for (int s = -1; s <= 1; s += 2)
        {
            float lift = LoopPose(27, t + (s == 1 ? 0 : 3.14159f)) * pace;
            float upper =
                .16f
                - .16f * sniff
                - sway * s * .48f
                + lift * .28f
                - (s == 1 ? 2.16f : .77f) * windup
                - 1.09f * push
                + .58f * fall;
            float fore = upper - .42f - .71f * lift - .84f * windup + .32f * push - .76f * fall;
            float ax = s * .653f;
            Part("apeArm", ax, .341f, .136f, upper, 0);
            Put(
                "apeWrist",
                ax,
                .341f - .656f * Cos(upper),
                .136f - .656f * Sin(upper),
                0,
                fore,
                0,
                s,
                1,
                1,
                true
            );
            float thigh =
                -.54f + sway * s * .446f - Max(0, -Cos(t) * s) * pace * .34f - .42f * fall;
            Part("apeHip", s * .329f, -.201f, -.354f, thigh, 0);
            Put(
                "apeCalf",
                s * .329f,
                -.201f - .431f * Cos(thigh),
                -.354f - .431f * Sin(thigh),
                0,
                .41f + sway * s * .33f + .56f * fall,
                0,
                s,
                1,
                1,
                true
            );
        }
        if (nightLevel > .03f)
            AnimalEyes(.84f, .82f, .11f, nightLevel);
    }

    /// <summary>
    /// Zeichnet die Arten aus PlaceNewSpecies.
    /// pace Lauftempo 0-1, e.stride Schrittphase, idle Zeit für Ruhebewegung, reach Ausholen 1-0,
    /// thrust Zuschlagen 0-1, recoil Treffer 0-1, fallen Sterben 0-1, sink Versinken in Metern.
    /// </summary>
    void DrawNewSpecies(
        Animal e,
        float pace,
        float idle,
        float reach,
        float thrust,
        float recoil,
        float fallen,
        float sink,
        float nightLevel
    )
    {
        // Platzhalter, bis die eigenen Modelle da sind
        Root(e.x, e.y + .7f - sink, e.z, e.dir, e.slope, fallen * 1.5f, 1);
        Part("wolf", 0, 0, 0, 0, 0);
    }

    /// <summary>Zeichnet alle Tiere und die Biene.</summary>
    void Fauna()
    {
        float nightLevel = Sat((.58f - daylight) / .3f);
        creatureRendering = true;
        if (catchTime > 0)
        {
            float progress = 1 - catchTime / .82f;
            Obj(
                "fish",
                Lerp(fx, x, progress),
                Lerp(fy, y + 1, progress) + 1.4f * Sin(progress * 3.14159f),
                Lerp(fz, z, progress),
                progress * 8,
                1
            );
        }
        if (beeFall > 0)
        {
            float drop = ClipPose(38, 1 - beeFall / 1.1f);
            Root(
                beeX,
                Lerp(beeY, H(beeX, beeZ) + .27f, Sat(drop * drop * 3))
                    - Curve(Sat((drop - .7f) * 3.4f)),
                beeZ,
                beeAngle + drop,
                .66f * drop,
                2.4f * drop,
                1
            );
            Part("bee", 0, 0, 0, 0, 0);
            for (int j = -1; j <= 1; j += 2)
                Put(
                    "wing",
                    j * .23f,
                    .22f,
                    -.098f,
                    0,
                    0,
                    j * (.3f + beeFall * .61f * LoopPose(31, clock * 39)),
                    j,
                    1,
                    1,
                    true
                );
            if (nightLevel > .03f)
                AnimalEyes(.13f, .21f, .055f, nightLevel);
        }
        if (stage < 2 && beePresent && D(hiveX, hiveZ) < 75)
        {
            Root(
                beeX,
                beeY,
                beeZ,
                beeAngle + .057f * Cos(clock * 2.5f),
                .096f * Sin(clock * 4.74f) + .29f * Sat(flee),
                .12f * Sin(clock * 3) + .19f * Cos(clock * .66f),
                1
            );
            Part("bee", 0, 0, 0, 0, 0);
            for (int j = -1; j <= 1; j += 2)
                Put(
                    "wing",
                    j * .23f,
                    .22f,
                    -.098f,
                    0,
                    0,
                    j * (.381f + .91f * LoopPose(31, clock * 47)),
                    j,
                    1,
                    1,
                    true
                );
            if (nightLevel > .03f)
                AnimalEyes(.13f, .21f, .055f, nightLevel);
        }
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            if ((e.health <= 0 && e.death <= 0) || Ahead(e.x, e.z) < -3 || D(e.x, e.z) > 66)
                continue;
            float dead = e.health > 0 ? 0 : 3.24f - e.death;
            float fallen = ClipPose(38, dead / (e.kind == KindGorilla ? .97f : .72f));
            float sink = Curve(Sat((dead - 2.34f) / .9f)) * (e.kind == KindGorilla ? 2.3f : 1.57f);
            float t = e.stride;
            float idle = clock - dead + e.phase;
            float pace = e.pace * (1 - fallen);
            float reach = e.wind > 0 ? Sat(e.wind / Max(.01f, e.windSpan)) : 0,
                recoil = Sat(e.flash * 4.57f) * Sat(1 - dead * 4);
            float step = LoopPose(26, t) * pace * (1 - reach);
            float hop = LoopPose(28, t) * pace;
            float still = 1 - pace;
            float b =
                e.y
                + (
                    e.kind == KindForest
                        ? .516f
                        : (
                            (e.kind == KindWolf || e.kind == KindGorilla)
                                ? .881f
                                : (e.kind == KindFish ? 0 : .49f)
                        )
                );
            int track =
                e.id == "fox"
                    ? 73
                    : (
                        e.kind == KindForest
                            ? 74
                            : (
                                e.kind == KindBeetle
                                    ? 75
                                    : (e.kind == KindWolf ? 76 : (e.kind == KindCrab ? 77 : 78))
                            )
                    );
            float cycleTime =
                e.wind > 0 ? (1 - reach) * .555556f : 1 - .444444f * Sat(e.recovery / .33f);
            float motion = ClipPose(track, cycleTime) * (1 - fallen);
            float thrust = Max(0, motion),
                lunge = (e.kind == KindWolf ? .64f : .48f) * motion;
            float bank = step * .036f + recoil * .147f;
            float bow =
                e.slope
                + thrust * .39f
                - .24f * ClipPose(49, reach)
                - recoil * .31f
                + .016f * Sin(idle * 3);
            if (e.kind == KindGorilla)
            {
                Silverback(e, pace, t, reach, thrust, recoil, fallen, sink, nightLevel);
                continue;
            }
            if (e.kind >= KindLizard)
            {
                DrawNewSpecies(e, pace, idle, reach, thrust, recoil, fallen, sink, nightLevel);
                continue;
            }
            if (e.kind != KindFish)
                b +=
                    (
                        e.kind == KindForest
                            ? .266f * hop
                            : (
                                (e.kind == KindWolf || e.kind == KindGorilla)
                                    ? -.054f * Abs(step)
                                    : .026f * LoopPose(37, t) * pace
                            )
                    )
                    + .082f * recoil
                    + .012f * Sin(idle * 3.1f);
            if (e.kind == KindForest)
                bow -= .26f * Cos(t) * pace;
            if (e.kind == KindFish)
            {
                bank = .156f * Sin(t);
                bow = -.178f * Sin(idle * 2.28f);
            }
            float heading = e.dir + .031f * step;
            if (e.kind == KindCrab)
            {
                heading += pace * .52f * Sin(idle * .96f);
                b += .072f + .026f * pace * Sin(t * 2);
                bank += .061f * step;
            }
            float creatureScale = e.kind == KindCrab ? 1.16f : 1;
            b =
                Lerp(b, e.y + (e.kind == KindWolf ? .397f : .271f), fallen)
                + .104f * Sin(fallen * 6.28f)
                - sink;
            bank += fallen * (e.kind == KindBeetle ? 2.87f : 1.48f);
            bow += .43f * Sin(fallen * 4.1f);
            if (e.kind == KindFish)
                heading += .13f * Sin(t - .68f);

            Root(
                e.x + lunge * Sin(e.dir),
                b,
                e.z + lunge * Cos(e.dir),
                heading,
                bow,
                bank,
                creatureScale
            );
            if (e.id == "fox")
            {
                Part("fox", 0, 0, 0, 0, 0);
                Put(
                    "foxHead",
                    0,
                    .301f,
                    .469f,
                    .24f * Sin(idle * 1.7f) * still,
                    .083f * Cos(t * 2) * pace + .35f * thrust + .25f * fallen,
                    .076f * Sin(idle),
                    1,
                    1,
                    1,
                    true
                );
                if (nightLevel > .03f)
                    AnimalEyes(.49f, .76f, .102f, nightLevel);
                Put(
                    "foxTail",
                    0,
                    0,
                    -.46f,
                    .46f * LoopPose(35, idle * 3.17f) + step * .29f,
                    -.3f + .23f * Sin(t - .7f) * pace,
                    .09f,
                    1,
                    1,
                    1,
                    true
                );
                for (int side = -1; side <= 1; side += 2)
                for (int leg = -1; leg <= 1; leg += 2)
                {
                    float beat = t + (side == leg ? 0 : 3.14159f) + leg * .16f;
                    Part(
                        "foxLeg",
                        .13f * side,
                        -.034f + .115f * LoopPose(27, beat) * pace,
                        .339f * leg,
                        -.65f * LoopPose(26, beat) * pace + .55f * leg * fallen,
                        0
                    );
                }
                continue;
            }
            Part(e.id, 0, 0, 0, 0, 0);
            if (e.kind != KindGorilla)
                Part("circuit" + e.kind, 0, 0, 0, 0, 0);
            if (e.kind == KindFish)
            {
                Put("fin", 0, 0, -.394f, .59f * LoopPose(30, t), .112f * Cos(t), 0, 1, 1, 1, true);
                if (nightLevel > .03f)
                    AnimalEyes(.11f, .4f, .09f, nightLevel);
                continue;
            }
            if (e.kind == KindForest || e.kind == KindWolf || e.kind == KindGorilla)
            {
                bool wolf = e.kind == KindWolf || e.kind == KindGorilla;
                float sniff = still * Sq(Max(0, Sin(idle * 1.8f))) * (1 - fallen);
                float turn =
                    still * .41f * Sin(idle * 1.69f) * (e.angry ? .27f : 1)
                    + .14f * Sin(2.7f * idle) * pace
                    - .18f * thrust;
                Put(
                    e.id + "Head",
                    0,
                    wolf ? .342f : .39f,
                    wolf ? .557f : .188f,
                    turn + .073f * Cos(t),
                    .18f * sniff - .55f * bow + .089f * Sin(t * 2) * pace,
                    .106f * Sin(idle * 2.15f) * still,
                    1,
                    1,
                    1,
                    true
                );
                if (nightLevel > .03f)
                    AnimalEyes(
                        wolf ? .45f : .39f,
                        wolf ? 1.05f : .49f,
                        wolf ? .15f : .15f,
                        nightLevel
                    );
                Put(
                    e.id + "Tail",
                    0,
                    wolf ? .103f : -.109f,
                    wolf ? -.691f : -.21f,
                    .31f * Sin(idle * 3.25f) + .21f * LoopPose(35, t - .1f),
                    .29f * Sin(t - .71f) * pace + .138f * Sin(idle * 2.08f) + reach * .39f,
                    .15f * Sin(idle),
                    1,
                    1,
                    1,
                    true
                );
                for (int s = -1; s <= 1; s += 2)
                {
                    if (wolf)
                    {
                        for (int j = -1; j <= 1; j += 2)
                        {
                            float cycle = t + (s == j ? 0 : 3.141593f) + (j < 0 ? .33f : 0);
                            float flex = LoopPose(27, cycle) * pace;
                            float bend = j * (.154f + .87f * flex + .71f * fallen);
                            float swing =
                                -LoopPose(26, cycle) * pace * (e.angry ? .593f : .371f)
                                - bend * .43f;
                            float zz = .444f * j - .071f;
                            Part("haunch", .237f * s, -.041f, zz, swing, 0);
                            Part(
                                "houndPaw",
                                .237f * s,
                                -.041f - .36f * Cos(swing),
                                zz - .36f * Sin(swing),
                                swing + bend,
                                0
                            );
                        }
                    }
                    else
                    {
                        Part(
                            "paw",
                            .195f * s,
                            -.15f,
                            -.017f,
                            (.739f * Cos(t) + .15f * s) * pace,
                            0
                        );
                        Part(
                            "clutch",
                            .293f * s,
                            .126f,
                            .158f,
                            -step * .462f
                                - reach * 1.2f
                                - thrust * .91f
                                - .49f * sniff
                                - .73f * fallen,
                            s * .159f
                        );
                    }
                }
            }
            else
            {
                if (e.kind == KindBeetle)
                    Part(
                        "beetleHead",
                        0,
                        0,
                        .49f,
                        step * .1f + reach * .4f + .094f * Sin(idle * 4),
                        0
                    );
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int j = -1; j <= 1; j++)
                    {
                        float cycle = t + j * 2.09f + (s == 1 ? 3.14f : 0);
                        float lift = LoopPose(33, cycle) * pace + .16f * thrust;
                        Put(
                            "bugLeg",
                            s * (e.kind == KindBeetle ? .396f : .52f),
                            -.034f,
                            j * .272f,
                            -.46f * s * j + s * .33f * Cos(cycle) * pace,
                            .171f * LoopPose(26, cycle) * pace,
                            s * (.55f * lift + .72f * fallen),
                            s,
                            1,
                            1,
                            true
                        );
                    }
                    if (e.kind == KindCrab)
                        Put(
                            "pincer",
                            s * .51f,
                            .043f + .16f * reach,
                            .19f + .24f * thrust,
                            s
                                * (
                                    .16f
                                    + .46f * reach
                                    - .27f * thrust
                                    + .047f * LoopPose(34, idle * 4 + s)
                                ),
                            -.19f * step * s
                                - reach * .688f
                                + thrust * .51f
                                + .164f * Sin(idle * 3 + s),
                            s * .25f * Sin(idle * 2),
                            1 * s,
                            1,
                            1,
                            true
                        );
                }
            }
            if (
                nightLevel > .03f
                && e.kind != KindForest
                && e.kind != KindWolf
                && e.kind != KindGorilla
                && e.kind != KindFish
            )
                AnimalEyes(
                    e.kind == KindBeetle ? .2f : .27f,
                    e.kind == KindBeetle ? 1.03f : .55f,
                    e.kind == KindBeetle ? .1f : .12f,
                    nightLevel
                );
        }
        creatureRendering = false;
        if (rodDropped && !rod)
            Obj("fishingRod", dropX, H(dropX, dropZ) + .91f, dropZ, .32f, 1);
        if (biome == BiomeJungle || biome == BiomeAutumn)
            for (int j = 0; j < 7; j++)
            {
                float a = .34f * clock + j * 2.4f;
                float xx = Sin(a) * 22;
                Root(
                    RX(biome, xx, biome * 130 + Cos(a) * 26),
                    8.7f + Sin(a * 3) * 2,
                    RZ(biome, xx, biome * 130 + Cos(a) * 26),
                    Atan2(22 * Cos(a), -26 * Sin(a)) + Turn(biome) * 1.57079633f,
                    .12f * Sin(a * 3),
                    .31f * Sin(6 * a),
                    1
                );
                Part("bird", 0, 0, 0, 0, 0);
                for (int s = -1; s <= 1; s += 2)
                    Put(
                        "birdWing",
                        .083f * s,
                        .027f,
                        0,
                        0,
                        0,
                        s
                            * (
                                .023f
                                + .746f
                                    * LoopPose(32, clock * 12 + j + .32f * Sin(clock * 3 + j))
                                    * Sat(.8f + Sin(clock * 1.69f + j))
                            ),
                        s,
                        1,
                        1,
                        true
                    );
            }
    }

    /// <summary>Zeichnet leuchtende Tieraugen bei Nacht.</summary>
    void AnimalEyes(float y, float z, float offset, float nightLevel)
    {
        float size = .028f * nightLevel;
        for (int side = -1; side <= 1; side += 2)
        {
            var matrix =
                parent
                * Matrix4x4.TRS(
                    new Vector3(side * offset, y, z),
                    Quaternion.identity,
                    new Vector3(size, size, size)
                );
            Graphics.DrawMesh(
                meshes["light"],
                matrix,
                materials[7],
                0,
                viewCamera,
                0,
                null,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false,
                null,
                UnityEngine.Rendering.LightProbeUsage.Off,
                null
            );
        }
    }
}
