using UnityEngine;

// Darstellung von Spielfigur und Inuit. Die Bewegung der Spielfigur entsteht in Player/Fernlicht.BodyMotion.cs,
// Fernlicht.Footwork.cs und Fernlicht.Gestures.cs, hier wird nur gezeichnet.
public sealed partial class Fernlicht
{
#if UNITY_EDITOR
    bool hideFigure;
#endif

    /// <summary>Zeichnet Spielfigur oder Inuit samt Haltung, Kleidung und Rucksackgerät.</summary>
    void Person(float a, float h, float c, float face, int suit, bool npc)
    {
#if UNITY_EDITOR
        if (hideFigure && !npc) // Hintergrund des Gemäldes, siehe FernEnding.ShowPainting
            return;
#endif
        renderingPlayer = !npc;
        if (npc)
            DrawInuit(a, h, c, face);
        else if (!DrawMenuPose(a, h, c, suit))
            DrawExplorer(a, h, c, face, suit);
        renderingPlayer = false;
        ReleaseFigure();
        if (!npc)
            DrawFishingLine();
    }

    /// <summary>Zeichnet die Spielfigur. suit: 0 = normale Kleidung, 1 = Schneeanzug.</summary>
    void DrawExplorer(float a, float h, float c, float face, int suit)
    {
        UpdateBody(a, h, c, face);
        TurnFigure(a, h, c);
        float hip = h + SolveLegs(h);
        UpdateFace();
        UpdateLeds();
        int look = characterGender * 2 + suit;
        foreach (Foot foot in feet)
            DrawLeg(foot, Look(look, foot.side));

        // Atmung und Zittern liegen über den Federn, damit sie nicht gedämpft werden
        float tremble = .014f * poseCold * Sin(clock * 39) * Sat(.56f + Sin(clock * 3));
        float breath =
            LoopPose(36, poseBreath)
            * (.012f + .015f * injury + .016f * poseHeat + .004f * poseCold);
        Root(
            a + hipSide.at * Cos(bodyFace) + hipFront.at * Sin(bodyFace),
            hip + breath + tremble,
            c - hipSide.at * Sin(bodyFace) + hipFront.at * Cos(bodyFace),
            bodyFace + torsoTwist.at,
            torsoLean.at + tremble,
            torsoRoll.at + tremble,
            1
        );
        torsoMatrix = parent;
        Part(JacketModels[look], 0, 0, 0, 0, 0);
        DrawChestGauge(suit);
        if (!DrawPackInHands(suit))
            DrawPack(suit, Sin(stepPhase) * striding);
        DrawHead(suit);
        if (suit == 1)
            DrawRips();
        Vector3 leftHand = DrawArm(-1, look, breath),
            rightHand = DrawArm(1, look, breath);
        ropeHands[0] = parent.MultiplyPoint3x4(leftHand);
        ropeHands[1] = parent.MultiplyPoint3x4(rightHand);
        DrawShieldOnArm(leftHand);
        DrawGlove(rightHand);
        DrawHeldItem(rightHand, leftHand);
        DrawCarried();
    }

    /// <summary>Kopf mit Frisur, im Schneeanzug mit Kapuze.</summary>
    void DrawHead(int suit)
    {
        // Eine Drehung zur Seite soll waagerecht bleiben, auch wenn der Oberkörper geneigt ist
        float nod = headNod.at;
        void Head(string id) =>
            Put(id, 0, .756f, .041f, headTurn.at, nod, headTilt.at, 1, 1, 1, true);
        Head(FaceModel());
        if (suit == 1)
        {
            Head("polarHood");
            if (characterHairStyle != 3)
                Head("locksHood" + characterHairStyle); // dieselbe Frisur, passend für die Kapuze
            return;
        }
        if (characterHairStyle != 3)
            Head("locks" + characterHairStyle + "0");
    }

    /// <summary>Zeichnet einen Arm und liefert die Mitte der Hand im Koordinatensystem des Oberkörpers.</summary>
    Vector3 DrawArm(int side, int look, float breath)
    {
        Arm arm = arms[(side + 1) / 2];
        float swing = arm.swing.at,
            spread = arm.spread.at * side,
            // Kälte und Nässe ziehen die Schultern hoch, Erschöpfung hebt sie beim Atmen
            shoulder = ShoulderY + .03f * Max(poseCold, poseWet) + .5f * poseHeat * breath;
        Part(UpperModels[Look(look, side)], ShoulderX * side, shoulder, 0, swing, spread);
        if (look % 2 == 1 && side == 1 && faceStage >= FaceWounded)
            Part(SleeveModels[characterGender], ShoulderX * side, shoulder, 0, swing, spread);
        Vector3 joint = new Vector3(ShoulderX * side, shoulder, 0) + Bone(UpperArm, swing, spread);
        Part(ForeModels[Look(look, side)], joint.x, joint.y, joint.z, swing + arm.elbow.at, spread);
        return joint + Bone(ForeArm, swing + arm.elbow.at, spread);
    }

    /// <summary>Ausrüstung am Körper: Seile, Greifhaken, Angel, Stachel und Fisch.</summary>
    void DrawCarried()
    {
        float swing = Sin(stepPhase) * striding + 6 * landing.at;
        // Fliegt noch oder entsteht gerade, siehe Player/Fernlicht.Stow.cs und Fernlicht.Fusion.cs
        int stored = Stowing("rope") || Fusing("grapple") ? 0 : ropes;
        if (stored >= 3)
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
        else if (stored != 0)
            Put("rope", -.237f, .091f, -.21f, 0, 1.47f, .22f, .33f, .33f, .33f, true);
        DrawBananaOnPack(swing);
        DrawHangingGlove(swing);
        if (rod && !Stowing("rod"))
            DrawRod();
        if (!HasGrapple && stinger)
            Part("sting", .246f, .027f, -.161f, .27f, .119f);
        if (stage == StageFish && catchTime <= 0)
            Put("fish", -.27f, .28f, -.343f, .23f, 1.23f, 0, .64f, .64f, .64f, true);
    }

    /// <summary>Zeichnet den Inuit am Iglu. Er steht davor, zielt auf Wölfe oder sitzt im Iglu.</summary>
    void DrawInuit(float a, float h, float c, float face)
    {
        float speaking = Sat(Talking(1) * 4);
        float breath = .012f * LoopPose(36, clock * 2.68f),
            hip = h + InuitHip(),
            rock = speaking * .023f * Sin(clock * 4);
        Root(a, hip, c, face, 0, 0, 1);
        DrawInuitLegs();
        Root(a, hip + breath, c, face, .3f * Sin(3.1415927f * hostSeat), rock, 1);
        Part("body2", 0, 0, 0, 0, 0);
        Part("harness2", 0, 0, 0, 0, 0);

        float nod =
            speaking
                * (.11f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f))
            + Sin(clock * 2.36f) * .035f
            + (dialog > 0 ? .19f * Sin(clock * 5) : 0);
        if (speechTimer > .25f && speaker == 1)
            nod += .053f * Sin(clock * 14);
        Put("head2", 0, .756f, .041f, Sin(clock * 1.3f) * .076f, nod, -rock * .56f, 1, 1, 1, true);

        float aiming = ClipPose(47, guardBlend),
            recoil = ClipPose(71, 1 - inuitBeamTimer / .14f);
        for (int s = -1; s <= 1; s += 2)
        {
            float arm = .172f + breath * .85f,
                elbow = -.293f,
                side = s * .127f;
            if (s == 1)
            {
                arm -= speaking * (.63f + .24f * Sin(clock * 3));
                elbow -= .67f * speaking;
            }
            // Im Sitzen liegen die Hände auf den Knien, im Gehen schwingen sie mit
            arm +=
                .4f * hostPace * Sin(hostStride) * s
                - .62f * hostSeat * (s == 1 ? 1 - speaking : 1);
            elbow -= .6f * hostSeat * (s == 1 ? 1 - speaking : 1);
            arm = Lerp(arm, (s == 1 ? -1.03f : -.89f) + guardPitch, aiming) + recoil;
            elbow = Lerp(elbow, s == 1 ? -.53f : -.74f, aiming);
            side = Lerp(side, s == 1 ? .04f : .46f, aiming);
            if (s < 0 && inuitWaves > 0)
            {
                arm = Lerp(arm, -2.75f, inuitWaves);
                elbow = Lerp(elbow, -.25f, inuitWaves);
                side = Lerp(side, .5f * Sin(clock * 9) - .15f, inuitWaves);
            }
            Part("upper2", .277f * s, .43f, 0, arm, side);
            Vector3 joint = new Vector3(.277f * s, .43f, 0) + Bone(.297f, arm, side);
            Part("fore2", joint.x, joint.y, joint.z, arm + elbow, side);
            if (s == 1 && (hostSeat <= .5f || inuitRides)) // im Iglu lehnt sie an der Wand
                DrawInuitWeapon(joint, arm + elbow, side, aiming);
        }
    }

    /// <summary>Waffe in der rechten Hand des Inuit samt Mündungsfeuer.</summary>
    void DrawInuitWeapon(Vector3 elbow, float foreArm, float side, float aiming)
    {
        const float size = 1.35f;
        // Die Mitte des Griffs liegt in der Faust, egal wohin der Arm zeigt
        Vector3 fist = elbow + Bone(.285f, foreArm, side),
            grip = new Vector3(0, -.12f, -.035f) * size;
        Quaternion turn = Rotation(
            0,
            Lerp(.93f, guardPitch, aiming) - inuitBeamTimer * .33f,
            side * (1 - aiming)
        );
        Vector3 at = fist - turn * grip,
            muzzle = at + turn * (new Vector3(0, .031f, .53f) * size);
        Vector3 angles = turn.eulerAngles * Mathf.Deg2Rad;
        if (inuitBeamTimer > .1f)
            Put("light", muzzle.x, muzzle.y, muzzle.z, 0, pitch, 0, .108f, .108f, .237f, true);
        Put("gun2", at.x, at.y, at.z, angles.y, angles.x, angles.z, size, size, size, true);
    }
}
