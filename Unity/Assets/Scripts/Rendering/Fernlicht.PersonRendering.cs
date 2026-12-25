using UnityEngine;

// Darstellung von Spielfigur und Nebenfiguren.
public sealed partial class Fernlicht
{
    /// <summary>Zeichnet Spielfigur oder Inuit samt Haltung, Kleidung und Rucksackgerät.</summary>
    void Person(float a, float h, float c, float face, int suit, bool npc)
    {
        renderingPlayer = !npc;
        if (!npc)
            UpdateBody();
        // Haltung der Spielfigur, siehe UpdatePose. Die Nebenfigur bleibt davon unberührt.
        float hot = npc ? 0 : poseHeat,
            cold = npc ? 0 : poseCold,
            ease = npc ? 0 : poseEase,
            wet = npc ? 0 : poseWet,
            alert = npc ? 0 : poseAlert,
            wipe = npc ? 0 : poseWipe;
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
        float tremble = .014f * cold * Sin(clock * 39) * Sat(.56f + Sin(clock * 3));
        float wave =
            tremble
            + LoopPose(36, npc ? clock * 2.68f : poseBreath)
                * (.012f + .015f * hurt + .016f * hot + .004f * cold);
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
        // Wurf mit dem Handschuh: 0 = Ball verlässt die Hand, 1 = Arm ist wieder in Bereitschaft
        float throwTime =
            npc || !laser ? 1 : Sat(1 - attack * Mathf.Max(.1f, cfg.snowballFireRate));
        float idle = 1 - Min(1, run * 1.4f);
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
            + (.1f + .035f * Sin(poseBreath)) * hot
            + .085f * cold
            + .045f * wet
            - .035f * ease
            + .07f * alert * (1 - low)
            + dying * 1.31f;
        float rock =
            tremble
            + speaking * .023f * Sin(clock * 4)
            + swing * (.046f + hurt * .068f)
            + runRoll
            + ease * idle * .028f * Sin(clock * .8f)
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
        if (!npc)
            DrawGear(suit, swing);
        float nod =
            speaking
                * (.11f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f))
            + Sin(clock * 2.36f) * .035f
            + (npc ? (dialog > 0 ? .19f * Sin(clock * 5) : 0) : pitch * .32f - .074f)
            - strike * .055f
            + .07f * cold
            + .09f * wet
            + .06f * hot
            - .05f * ease;
        if (speechTimer > 0 && speaker == (npc ? 1 : 0))
            nod += .053f * Sin(clock * 14);
        float look =
            Sin(clock * 1.3f) * .076f
            - swing * .084f
            + ease * idle * .3f * Sin(clock * .43f)
            + cold * .05f * Sin(clock * 27) * Sat(Sin(clock * 3));
        float headTilt = nod - lean * .53f + hurt * .31f + GaitPose(11, runPhase) * stride;
        float headRoll = -rock * .56f + GaitPose(12, runPhase) * stride;
        void Head(string id) => Put(id, 0, .756f, .041f, look, headTilt, headRoll, 1, 1, 1, true);
        Head(npc ? "head2" : "face" + characterGender);
        if (!npc && suit == 1)
        {
            Head("polarHood");
            if (characterHairStyle != 3)
                Head("locksCold" + characterGender);
        }
        else if (!npc)
        {
            if (characterHairStyle != 3)
                Head("locks" + characterHairStyle + (characterHeadwear % 2));
            if (characterHeadwear % 2 == 1)
                Head("trailCap");
            if (characterHeadwear >= 2)
                Head("phones");
        }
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
            if (!npc)
            {
                float still = idle * (1 - airborne) * (1 - dying);
                // Schleichen: Arme angewinkelt vor dem Körper
                arm -= low * .3f * (1 - dying);
                elbow -= low * .55f * (1 - dying);
                // Kälte: Arme an den Körper gezogen, im Laufen nur angedeutet
                float hug = cold * (.3f + .7f * still);
                arm = Lerp(arm, -.62f + .05f * s, hug);
                elbow = Lerp(elbow, -1.5f - .12f * s, hug);
                side = Lerp(side, -s * .34f, hug);
                // Regen: Ellbogen leicht abgespreizt. Hitze: Arme hängen schwer. Herbst: lockeres Schlenkern
                side += s * (.11f * wet + .05f * hot) * still;
                elbow += .13f * hot * still;
                arm += ease * still * .07f * Sin(clock * .9f + s);
                // Kampfbereit: Fäuste vor der Brust
                float guard = alert * still * (1 - cold * .5f);
                arm = Lerp(arm, s == 1 ? -.6f : -.78f, guard);
                elbow = Lerp(elbow, -1.62f, guard);
                side = Lerp(side, -s * .1f, guard);
            }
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
                    // Der Ball fliegt sofort, der Arm schwingt von oben durch und kehrt zurück
                    float whip = Curve(Sat(throwTime * 3)),
                        back = Curve(Sat((throwTime - .4f) * 1.7f));
                    arm = Lerp(Lerp(-2.3f, -.35f, whip), -.73f + pitch * .25f, back) - lean;
                    elbow = Lerp(Lerp(-.75f, -.15f, whip), -.53f, back);
                    side = s * .127f;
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
            // Schweiß abwischen, mit dem Handschuh in Gebrauch links
            if (wipe > .01f && s == (snowGlove ? -1 : 1))
            {
                arm = Lerp(arm, -2.15f - lean * .4f, wipe);
                elbow = Lerp(elbow, -.95f, wipe);
                side = Lerp(side, -s * (.36f + .12f * Sin(clock * 5)), wipe);
            }
            if (dying > 0)
            {
                arm += (s == 1 ? -1 : 1) * dying * .72f;
                elbow -= dying * .88f;
            }
            float ax = .277f * s,
                ay = .43f + .03f * Max(cold, wet) + (npc ? 0 : .5f * hot * wave);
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
            Put("fishingRod", .25f, .42f, -.33f, 0, .13f, -.12f, 1, 1, 1, true);
        if (!npc && stage < StageGrapple && stinger)
            Part("sting", .246f, .027f, -.161f, .27f, .119f);
        if (!npc && stage == StageFish && catchTime <= 0)
            Put("fish", -.27f, .28f, -.343f, .23f, 1.23f, 0, .64f, .64f, .64f, true);
        renderingPlayer = false;
    }
}
