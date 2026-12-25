using UnityEngine;

// Darstellung von Spielfigur und Nebenfiguren.
public sealed partial class Fernlicht
{
    /// <summary>Zeichnet Spielfigur oder Inuit samt Haltung, Kleidung und Rucksackgerät.</summary>
    void Person(float a, float h, float c, float face, int suit, bool npc)
    {
        renderingPlayer = !npc;
        float hurt = npc || characterEditorOpen ? 0 : injury;
        float run = npc ? 0 : Min(1, walkRate / 1.82f);
        float dying =
            !npc && (state == StateDying || state == StateDead)
                ? ClipPose(38, deathTimer / 2.2f)
                : 0;
        float low = npc ? 0 : Max(ClipPose(45, crouch), dying * .88f);
        float speaking =
            Max(speechTimer, feedbackTimer) > 0 && speaker == (npc ? 1 : 0)
                ? Sat(Max(speechTimer, feedbackTimer) * 4)
                : 0;
        float tremble =
            npc || biome != BiomeSnow
                ? 0
                : (coat ? .003f : .014f) * Sin(clock * 39) * Sat(.56f + Sin(clock * 3));
        float wave = tremble + LoopPose(36, clock * (2.68f + hurt * 2.7f)) * (.012f + .015f * hurt);
        float airborne = npc
            ? 0
            : airBlend * (grapple > 0 ? 1 : .24f + .76f * ClipPose(43, Sat(.5f - v * .0667f)));
        float stride = run * (1 - airborne) * (1 - dying);
        float swing = (Sin(gait) + .061f * Sin(3 * gait)) * stride;
        float runPhase = Mathf.Repeat(gait * .15915494f, 1f);
        float runBob = GaitPose(0, runPhase) * stride;
        float runPitch = GaitPose(1, runPhase) * stride;
        float runRoll = GaitPose(2, runPhase) * stride;
        float punchTime = npc || laser ? 0 : Sat(1 - attack / (.47f / attackSpeed));
        float cross = npc || laser ? 0 : ClipPose(63, punchTime);
        float punchStep = Sat(-cross * 4.3f);
        float firePhase = Sat(1 - kick * attackSpeed / .116f);
        float strike = npc ? 0 : (laser ? -ClipPose(71, firePhase) * 3.2f : punchStep);
        float armWeight = Curve(Sat(punchTime * 8)) * Curve(Sat((1 - punchTime) * 3));
        float grab = npc ? 0 : ClipPose(42, Sin(hand * 5.81776f));
        bool gun = npc;
        bool snowGlove =
            !npc && laser && conversation < .18f && state == StatePlaying && grapple <= 0;
        float rise = -(npc ? 0 : landDip) - .052f * Sq(swing) - hurt * .057f * Max(0, swing);
        float hip = h + .911f - low * .235f - hurt * .051f + rise - dying * .31f + runBob;
        float lean =
            tremble
            + (npc ? 0 : landDip + Sat(heat * .01f) * .109f)
            + low * .54f
            + runPitch
            + hurt * .414f
            + grab * .27f
            + (npc ? 0 : ouch * .683f)
            + dying * 1.31f;
        float rock =
            tremble
            + speaking * .023f * Sin(clock * 4)
            + swing * (.046f + hurt * .068f)
            + runRoll
            + hurt * .112f
            + dying * .2f;
        Root(a, hip, c, face + cross, 0, 0, 1);
        float genderWidth = 1f;
        for (int s = -1; s <= 1; s += 2)
        {
            float strideNow = swing * s * (1 - hurt * (s == 1 ? .51f : .19f));
            float bend =
                .153f
                + (npc ? 0 : landDip * 4)
                + 1.29f * low
                + .418f * hurt
                + GaitPose(s == 1 ? 6 : 5, runPhase) * stride
                + airborne * .93f;
            float front = Cos(gait) * s;
            float hipRot =
                GaitPose(s == 1 ? 4 : 3, runPhase) * stride
                - bend * .51f
                - airborne * s * .534f
                - (s == -1 ? punchStep * .28f : 0);
            if (s == -1)
                bend += punchStep * .44f;
            float plant = (1 - airborne) * Sat(-front * 3);
            float across = .127f * s;
            float floorDiff =
                npc || characterEditorOpen
                    ? 0
                    : H(
                        a + across * Cos(face) + strideNow * .32f * Sin(face),
                        c - across * Sin(face) + strideNow * .32f * Cos(face)
                    ) - h;
            float tuck = Max(-.1f, Min(.26f, floorDiff * 2.9f)) * plant;
            hipRot -= tuck * .5f;
            bend += tuck;
            float dx = .127f * s;
            Part(
                (npc ? "thigh" + suit : "newthigh" + characterGender + suit),
                dx,
                -.051f,
                0,
                hipRot,
                0
            );
            Part(
                (npc ? "shin" + suit : "newshin" + characterGender + suit),
                dx,
                -.051f - .413f * Cos(hipRot),
                -.413f * Sin(hipRot),
                hipRot + bend,
                0
            );
        }
        Root(
            a,
            hip + wave,
            c,
            face + cross + .08f * swing + ClipPose(64, punchTime),
            lean + ClipPose(69, punchTime) + (npc || !laser ? 0 : ClipPose(70, firePhase)),
            rock + cross * .17f,
            1
        );
        Put(
            (npc ? "body" + suit : "jacket" + characterGender + suit),
            0,
            0,
            0,
            0,
            0,
            0,
            genderWidth,
            1,
            1,
            true
        );
        Put("harness" + suit, 0, 0, 0, 0, 0, 0, genderWidth, 1, 1, true);
        float nod =
            speaking
                * (.11f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f))
            + Sin(clock * 2.36f) * .035f
            + (npc ? (dialog > 0 ? .19f * Sin(clock * 5) : 0) : pitch * .32f - .074f)
            - strike * .055f;
        if (speechTimer > 0 && speaker == (npc ? 1 : 0))
            nod += .053f * Sin(clock * 14);
        Put(
            npc ? "head2" : "face" + characterGender,
            0,
            .756f,
            .041f,
            Sin(clock * 1.3f) * .076f - swing * .084f,
            nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
            -rock * .56f + GaitPose(12, runPhase) * stride,
            1,
            1,
            1,
            true
        );
        if (!npc && suit == 1)
            Put(
                "polarHood",
                0,
                .756f,
                .041f,
                Sin(clock * 1.3f) * .076f - swing * .084f,
                nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
                -rock * .56f + GaitPose(12, runPhase) * stride,
                1,
                1,
                1,
                true
            );
        if (!npc && suit == 1 && characterHairStyle != 3)
            Put(
                "locksCold" + characterGender,
                0,
                .756f,
                .041f,
                Sin(clock * 1.3f) * .076f - swing * .084f,
                nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
                -rock * .56f + GaitPose(12, runPhase) * stride,
                1,
                1,
                1,
                true
            );
        if (!npc && suit == 0 && characterHairStyle != 3)
            Put(
                "locks" + characterHairStyle + (characterHeadwear % 2),
                0,
                .756f,
                .041f,
                Sin(clock * 1.3f) * .076f - swing * .084f,
                nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
                -rock * .56f + GaitPose(12, runPhase) * stride,
                1,
                1,
                1,
                true
            );
        if (!npc && suit == 0 && characterHeadwear % 2 == 1)
            Put(
                "trailCap",
                0,
                .756f,
                .041f,
                Sin(clock * 1.3f) * .076f - swing * .084f,
                nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
                -rock * .56f + GaitPose(12, runPhase) * stride,
                1,
                1,
                1,
                true
            );
        if (!npc && suit == 0 && characterHeadwear >= 2)
            Put(
                "phones",
                0,
                .756f,
                .041f,
                Sin(clock * 1.3f) * .076f - swing * .084f,
                nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride,
                -rock * .56f + GaitPose(12, runPhase) * stride,
                1,
                1,
                1,
                true
            );
        if (!npc && suit == 1 && !characterEditorOpen)
        {
            if (life < 83)
                Part("tear" + suit + "0", 0, 0, 0, 0, 0);
            if (life < 57)
                Part("tear" + suit + "1", 0, 0, 0, 0, 0);
            if (life < 31)
                Part("tear" + suit + "2", 0, 0, 0, 0, 0);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            float arm =
                .172f + GaitPose(s == 1 ? 8 : 7, runPhase) * stride + airborne * .21f + wave * .85f;
            float elbow = -.293f + GaitPose(s == 1 ? 10 : 9, runPhase) * stride;
            float side = s * (.127f + airborne * .821f);
            if (npc && s == 1)
            {
                arm -= speaking * (.63f + .24f * Sin(clock * 3));
                elbow -= .67f * speaking;
            }
            if (!npc && s == 1)
            {
                if (grab > .04f && grapple <= 0)
                {
                    arm = -1.24f * grab;
                    elbow = -.51f;
                }
                else if (gun)
                {
                    arm = -1.047f + pitch * .68f - lean + ClipPose(71, firePhase);
                    elbow = -.651f + ClipPose(72, firePhase);
                }
                else if (snowGlove)
                {
                    arm = -.73f + pitch * .25f - lean;
                    elbow = -.53f;
                }
                else if (grapple > 0)
                {
                    float tension = ClipPose(46, 1 - grapple);
                    arm = Lerp(arm, -2.129f, tension);
                    elbow = Lerp(elbow, -.347f, tension);
                }
                else
                {
                    arm = Lerp(arm, ClipPose(65, punchTime), armWeight) - grab * 1.076f;
                    elbow = Lerp(elbow, ClipPose(66, punchTime), armWeight) - grab * .57f;
                    side -= .16f * punchStep;
                }
            }
            if (!npc && s == -1)
            {
                if (gun)
                {
                    arm = -.99f + pitch * .54f - strike * .22f;
                    side = .15f;
                    elbow = -.81f;
                }
                else
                {
                    arm = Lerp(arm, ClipPose(67, punchTime), armWeight);
                    elbow = Lerp(elbow, ClipPose(68, punchTime), armWeight);
                }
                arm = Lerp(arm, -.29f, hurt);
                elbow = Lerp(elbow, -1.62f, hurt);
                side += hurt * .18f;
            }
            if (npc)
            {
                arm =
                    Lerp(
                        arm,
                        s == 1 ? -1.03f + guardPitch : -.89f + guardPitch,
                        ClipPose(47, guardBlend)
                    ) + ClipPose(71, 1 - inuitBeamTimer / .14f);
                elbow = Lerp(elbow, s == 1 ? -.53f : -.74f, ClipPose(47, guardBlend));
                side = Lerp(side, s == 1 ? .04f : .46f, ClipPose(47, guardBlend));
            }
            if (dying > 0)
            {
                arm += (s == 1 ? -1 : 1) * dying * .72f;
                elbow -= dying * .88f;
            }
            float ax = .277f * s,
                ay = .43f;
            Part(
                (npc ? "upper" + suit : "newupper" + characterGender + suit),
                ax,
                ay,
                0,
                arm,
                side
            );
            if (!npc && suit == 1 && !characterEditorOpen && s == 1 && life < 72)
                Part(suit == 0 ? "wound" : "sleeve", ax, ay, 0, arm, side);
            float bx = ax + .297f * Sin(side),
                by = ay - .297f * Cos(side) * Cos(arm),
                bz = -.297f * Cos(side) * Sin(arm);
            float twist = s == -1 ? -hurt * .84f : 0;
            Part(
                (npc ? "fore" + suit : "newfore" + characterGender + suit),
                bx,
                by,
                bz,
                arm + elbow,
                side - twist
            );
            if (snowGlove && s == 1)
            {
                float wristY = by - .259f * Cos(arm + elbow) + .105f;
                float wristZ = bz - .259f * Sin(arm + elbow) + .105f;
                Put("light", bx, wristY, wristZ, 0, 0, 0, .13f, .095f, .16f, true);
                float orbit = clock * 3.4f;
                Put(
                    "light",
                    bx + .16f * Sin(orbit),
                    wristY + .24f + .035f * Sin(orbit * 2),
                    wristZ + .16f * Cos(orbit),
                    orbit,
                    orbit * .7f,
                    orbit,
                    .115f,
                    .115f,
                    .115f,
                    true
                );
            }
            if (gun && s == 1)
            {
                if (npc ? inuitBeamTimer > .1f : kick > .072f)
                    Put(
                        "light",
                        bx,
                        by
                            - .259f * Cos(arm + elbow)
                            + .147f
                            - .64f
                                * Sin(
                                    (
                                        npc
                                            ? Lerp(.93f, guardPitch, ClipPose(47, guardBlend))
                                                - inuitBeamTimer * .33f
                                            : pitch - lean - strike * .247f
                                    )
                                ),
                        bz
                            - .259f * Sin(arm + elbow)
                            + .64f
                                * Cos(
                                    (
                                        npc
                                            ? Lerp(.93f, guardPitch, ClipPose(47, guardBlend))
                                                - inuitBeamTimer * .33f
                                            : pitch - lean - strike * .247f
                                    )
                                )
                            - strike * .09f,
                        0,
                        pitch - lean,
                        0,
                        .108f,
                        .108f,
                        .237f,
                        true
                    );
                Put(
                    "gun2",
                    bx,
                    by - .259f * Cos(arm + elbow) + .105f,
                    bz - .259f * Sin(arm + elbow) + .105f - strike * .09f,
                    0,
                    (
                        npc
                            ? Lerp(.93f, guardPitch, ClipPose(47, guardBlend))
                                - inuitBeamTimer * .33f
                            : pitch - lean - strike * .247f
                    ),
                    0,
                    1.35f,
                    1.35f,
                    1.35f,
                    true
                );
            }
        }
        if (!npc && ropes >= 3)
        {
            Put("rope", -.271f, .069f, -.187f, 0, 1.47f, .22f, .246f, .246f, .246f, true);
            if (grapple <= 0)
                Put(
                    "grapnel",
                    -.322f,
                    .072f,
                    -.286f,
                    .122f,
                    -.1f + .12f * swing,
                    -.37f + .107f * swing,
                    .96f,
                    .96f,
                    .96f,
                    true
                );
        }
        else if (!npc && ropes != 0)
            Put("rope", -.237f, .091f, -.21f, 0, 1.47f, .22f, .33f, .33f, .33f, true);
        if (!npc && rod)
            Put("fishingRod", .31f, .32f, -.31f, 0, .24f, 1.04f, 1, 1, 1, true);
        if (!npc && stage < StageGrapple && stinger)
            Part("sting", .246f, .027f, -.161f, .27f, .119f);
        if (!npc && stage == StageFish && catchTime <= 0)
            Put("fish", -.27f, .28f, -.343f, .23f, 1.23f, 0, .64f, .64f, .64f, true);
        renderingPlayer = false;
    }
}
