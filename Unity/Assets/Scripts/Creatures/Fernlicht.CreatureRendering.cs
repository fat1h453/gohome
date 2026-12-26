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
        SetAnimalGlow("bee");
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
                beeBody.turn + drop,
                .66f * drop,
                2.4f * drop,
                1
            );
            DrawBee(beeFall * .61f * LoopPose(31, clock * 39), .5f * drop, nightLevel);
        }
        if (BeeOut && D(hiveX, hiveZ) < cfg.seePeople)
        {
            float tense = beeBody.tense,
                sting = beeBody.sting * cfg.blowPower,
                forward = .42f * sting - .14f * tense;
            Root(
                beeX + Sin(beeBody.turn) * forward,
                beeY - .1f * sting,
                beeZ + Cos(beeBody.turn) * forward,
                beeBody.turn + .057f * Cos(clock * 2.5f) + .06f * Sin(clock * 34) * tense,
                .096f * Sin(clock * 4.74f) * (1 - tense)
                    + .29f * beeBody.away
                    - .4f * tense
                    - .35f * sting,
                (.12f * Sin(clock * 3) + .19f * Cos(clock * .66f)) * (1 - tense),
                1
            );
            DrawBee(
                .91f * LoopPose(31, clock * 47),
                .16f * beeBody.away + .55f * tense + .5f * sting,
                nightLevel
            );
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
            SetAnimalGlow(e.id);
            float dead = e.health > 0 ? 0 : 3.24f - e.death;
            float fallen = ClipPose(38, dead / (e.kind == KindGorilla ? .97f : .72f));
            float sink = Curve(Sat((dead - 2.34f) / .9f)) * (e.kind == KindGorilla ? 2.3f : 1.57f);
            Pose p = PoseOf(e, dead, fallen, nightLevel);
            ApplyMood(e, ref p);
            if (Burrows(e))
                sink = PoseBurrow(e, ref p, 2.6f);
            if (e.id == "fox")
                DrawFox(e, p, sink);
            else if (e.kind == KindFish)
                DrawFish(e, p, sink);
            else
                DrawNewSpecies(e, p, sink);
            if (Burrows(e))
                DrawBurrow(e, SpeciesOf(e).radius * 1.35f);
        }
        creatureRendering = false;
        DrawDrops();
        SetAnimalGlow("bird");
        DrawBirds();
        SetAnimalGlow("wasp");
        DrawRockets();
    }

    /// <summary>Fuchs. Trabt über Kreuz, wedelt mit dem buschigen Schwanz und springt zum Biss nach vorne.</summary>
    void DrawFox(Animal e, Pose p, float sink)
    {
        float t = p.step,
            pace = p.pace,
            idle = p.time,
            fallen = p.fallen,
            recoil = p.recoil;
        float step = LoopPose(26, t) * pace * (1 - p.charge);
        float thrust = p.strike * (1 - fallen),
            lunge = .48f * thrust - .13f * p.charge;
        float bow =
            e.slope
            + thrust * .3f
            - .3f * p.leap
            - .24f * p.charge
            - recoil * .31f
            + .016f * Sin(idle * 3)
            - .26f * Cos(t) * pace
            + .43f * Sin(fallen * 4.1f);
        float height =
            e.y
            + .516f
            + .266f * LoopPose(28, t) * pace
            + .17f * p.leap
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
            .24f * Sin(idle * 1.7f) * p.still * (1 - .8f * p.angry),
            .083f * Cos(t * 2) * pace
                + .2f * p.charge
                + .35f * thrust
                - .3f * p.leap
                + .25f * fallen,
            .076f * Sin(idle),
            1,
            1,
            1,
            true
        );
        if (p.night > .03f)
            AnimalEyes(.49f, .76f, .102f, p.night);
        Put(
            "foxTail",
            0,
            0,
            -.46f,
            .46f * LoopPose(35, idle * 3.17f) + step * .29f,
            -.3f + .23f * Sin(t - .7f) * pace - .3f * p.charge + .3f * thrust,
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
                -.65f * LoopPose(26, beat) * pace
                    + .55f * leg * fallen
                    - leg * (.75f * p.leap + .22f * p.charge),
                0
            );
        }
    }

    /// <summary>Schwimmender Fisch. Vor dem Biss weicht er zitternd zurück und schnellt dann vor.</summary>
    void DrawFish(Animal e, Pose p, float sink)
    {
        float t = e.stride,
            fallen = p.fallen,
            nightLevel = p.night;
        float forward = .42f * p.strike - .16f * p.charge,
            eager = p.charge + p.strike;
        Root(
            e.x + Sin(e.dir) * forward,
            Lerp(e.y, e.y + .271f, fallen) + .104f * Sin(fallen * 6.28f) + .12f * p.leap - sink,
            e.z + Cos(e.dir) * forward,
            e.dir + .13f * Sin(t - .68f) + .1f * Sin(clock * 31) * p.charge,
            -.178f * Sin(p.time * 2.28f) * (1 - Sat(eager))
                + .2f * p.charge
                - .3f * p.leap
                + .43f * Sin(fallen * 4.1f),
            .156f * Sin(t) + fallen * 1.48f,
            1
        );
        Part("fish", 0, 0, 0, 0, 0);
        Part("circuit5", 0, 0, 0, 0, 0);
        Put(
            "fin",
            0,
            0,
            -.394f,
            .59f * LoopPose(30, t) + .35f * Sin(clock * 38) * Sat(eager),
            .112f * Cos(t),
            0,
            1,
            1,
            1,
            true
        );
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
                eyeBlock,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false,
                null,
                UnityEngine.Rendering.LightProbeUsage.Off,
                null
            );
        }
    }
}
