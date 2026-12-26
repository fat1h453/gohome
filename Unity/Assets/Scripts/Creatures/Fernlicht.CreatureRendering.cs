using UnityEngine;

// Darstellung der Tiere: Verteiler, Fuchs, Fisch und Vogelschwarm. Die übrigen Arten stehen in
// Fernlicht.SpeciesRendering.cs und Fernlicht.WildlifeRendering.cs.
public sealed partial class Fernlicht
{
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
            DrawBee(beeFall * .61f * LoopPose(31, clock * 39), .5f * drop, nightLevel);
        }
        if (stage < 2 && beePresent && D(hiveX, hiveZ) < cfg.seePeople)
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
            DrawBee(.91f * LoopPose(31, clock * 47), .16f * Sat(flee), nightLevel);
        }
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            if (
                (e.health <= 0 && e.death <= 0)
                || Ahead(e.x, e.z) < -3
                || D(e.x, e.z) > cfg.seeAnimals
            )
                continue;
            WarningSign(e);
            float dead = e.health > 0 ? 0 : 3.24f - e.death;
            float fallen = ClipPose(38, dead / (e.kind == KindGorilla ? .97f : .72f));
            float sink = Curve(Sat((dead - 2.34f) / .9f)) * (e.kind == KindGorilla ? 2.3f : 1.57f);
            float idle = clock - dead + e.phase;
            float pace = e.pace * (1 - fallen);
            float reach = e.wind > 0 ? Sat(e.wind / Max(.01f, e.windSpan)) : 0,
                recoil = Sat(e.flash * 4.57f) * Sat(1 - dead * 4);
            if (e.id == "fox")
                DrawFox(e, pace, idle, reach, recoil, fallen, sink, nightLevel);
            else if (e.kind == KindFish)
                DrawFish(e, idle, fallen, sink, nightLevel);
            else
                DrawNewSpecies(e, pace, idle, reach, recoil, fallen, sink, nightLevel);
        }
        creatureRendering = false;
        if (rodDropped && !rod)
            Obj("fishingRod", dropX, H(dropX, dropZ) + .91f, dropZ, .32f, 1);
        DrawBirds();
        DrawRockets();
    }

    /// <summary>Fuchs. Trabt über Kreuz, wedelt mit dem buschigen Schwanz und springt zum Biss nach vorne.</summary>
    void DrawFox(
        Animal e,
        float pace,
        float idle,
        float reach,
        float recoil,
        float fallen,
        float sink,
        float nightLevel
    )
    {
        float t = e.stride;
        float still = 1 - pace;
        float step = LoopPose(26, t) * pace * (1 - reach);
        float cycleTime =
            e.wind > 0 ? (1 - reach) * .555556f : 1 - .444444f * Sat(e.recovery / .33f);
        float motion = ClipPose(73, cycleTime) * (1 - fallen);
        float thrust = Max(0, motion),
            lunge = .48f * motion;
        float bow =
            e.slope
            + thrust * .39f
            - .24f * ClipPose(49, reach)
            - recoil * .31f
            + .016f * Sin(idle * 3)
            - .26f * Cos(t) * pace
            + .43f * Sin(fallen * 4.1f);
        float height =
            e.y
            + .516f
            + .266f * LoopPose(28, t) * pace
            + .082f * recoil
            + .012f * Sin(idle * 3.1f);
        Root(
            e.x + lunge * Sin(e.dir),
            Lerp(height, e.y + .271f, fallen) + .104f * Sin(fallen * 6.28f) - sink,
            e.z + lunge * Cos(e.dir),
            e.dir + .031f * step,
            bow,
            step * .036f + recoil * .147f + fallen * 1.48f,
            1
        );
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
    }

    /// <summary>Schwimmender Fisch.</summary>
    void DrawFish(Animal e, float idle, float fallen, float sink, float nightLevel)
    {
        float t = e.stride;
        Root(
            e.x,
            Lerp(e.y, e.y + .271f, fallen) + .104f * Sin(fallen * 6.28f) - sink,
            e.z,
            e.dir + .13f * Sin(t - .68f),
            -.178f * Sin(idle * 2.28f) + .43f * Sin(fallen * 4.1f),
            .156f * Sin(t) + fallen * 1.48f,
            1
        );
        Part("fish", 0, 0, 0, 0, 0);
        Part("circuit5", 0, 0, 0, 0, 0);
        Put("fin", 0, 0, -.394f, .59f * LoopPose(30, t), .112f * Cos(t), 0, 1, 1, 1, true);
        if (nightLevel > .03f)
            AnimalEyes(.11f, .4f, .09f, nightLevel);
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
