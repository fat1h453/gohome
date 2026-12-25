using UnityEngine;

// Darstellung von Spielfigur und Inuit. Die Bewegung der Spielfigur entsteht in Player/Fernlicht.BodyMotion.cs,
// Fernlicht.Footwork.cs und Fernlicht.Gestures.cs, hier wird nur gezeichnet.
public sealed partial class Fernlicht
{
    /// <summary>Zeichnet Spielfigur oder Inuit samt Haltung, Kleidung und Rucksackgerät.</summary>
    void Person(float a, float h, float c, float face, int suit, bool npc)
    {
        renderingPlayer = !npc;
        if (npc)
            DrawInuit(a, h, c, face);
        else
            DrawExplorer(a, h, c, face, suit);
        renderingPlayer = false;
        if (!npc)
            DrawFishingLine();
    }

    /// <summary>Zeichnet die Spielfigur. suit: 0 = normale Kleidung, 1 = Schneeanzug.</summary>
    void DrawExplorer(float a, float h, float c, float face, int suit)
    {
        UpdateBody(a, h, c, face);
        float hip = h + SolveLegs(h);
        string kind = "" + characterGender + suit;
        foreach (Foot foot in feet)
            DrawLeg(foot, kind);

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
        Part("jacket" + kind, 0, 0, 0, 0, 0);
        Part("harness" + suit, 0, 0, 0, 0, 0);
        DrawGear(suit, Sin(stepPhase) * striding);
        DrawHead(suit);
        // Risse im Schneeanzug zeigen den Zustand
        if (suit == 1 && !characterEditorOpen)
        {
            if (life < 83)
                Part("tear10", 0, 0, 0, 0, 0);
            if (life < 57)
                Part("tear11", 0, 0, 0, 0, 0);
            if (life < 31)
                Part("tear12", 0, 0, 0, 0, 0);
        }
        Vector3 leftHand = DrawArm(-1, kind, suit, breath),
            rightHand = DrawArm(1, kind, suit, breath);
        DrawGlove(rightHand);
        DrawHeldItem(rightHand, leftHand);
        DrawCarried();
    }

    /// <summary>Kopf mit Frisur und Kopfbedeckung.</summary>
    void DrawHead(int suit)
    {
        // Eine Drehung zur Seite soll waagerecht bleiben, auch wenn der Oberkörper geneigt ist
        float nod = headNod.at;
        void Head(string id) =>
            Put(id, 0, .756f, .041f, headTurn.at, nod, headTilt.at, 1, 1, 1, true);
        Head("face" + characterGender);
        if (suit == 1)
        {
            Head("polarHood");
            if (characterHairStyle != 3)
                Head("locksCold" + characterGender);
            return;
        }
        if (characterHairStyle != 3)
            Head("locks" + characterHairStyle + (characterHeadwear % 2));
        if (characterHeadwear % 2 == 1)
            Head("trailCap");
        if (characterHeadwear >= 2)
            Head("phones");
    }

    /// <summary>Zeichnet einen Arm und liefert die Mitte der Hand im Koordinatensystem des Oberkörpers.</summary>
    Vector3 DrawArm(int side, string kind, int suit, float breath)
    {
        Arm arm = arms[(side + 1) / 2];
        float swing = arm.swing.at,
            spread = arm.spread.at * side,
            // Kälte und Nässe ziehen die Schultern hoch, Erschöpfung hebt sie beim Atmen
            shoulder = ShoulderY + .03f * Max(poseCold, poseWet) + .5f * poseHeat * breath;
        Part("newupper" + kind, ShoulderX * side, shoulder, 0, swing, spread);
        if (suit == 1 && !characterEditorOpen && side == 1 && life < 72)
            Part("sleeve", ShoulderX * side, shoulder, 0, swing, spread);
        Vector3 joint = new Vector3(ShoulderX * side, shoulder, 0) + Bone(UpperArm, swing, spread);
        Part("newfore" + kind, joint.x, joint.y, joint.z, swing + arm.elbow.at, spread);
        return joint + Bone(ForeArm, swing + arm.elbow.at, spread);
    }

    /// <summary>Handschuh am rechten Arm und der Schneeball, der darüber schwebt.</summary>
    void DrawGlove(Vector3 hand)
    {
        float pulled =
            gesture == GestureGlove
                ? Track(glovePullTrack, gestureClock / gestureSeconds[gesture])
                : 1;
        if (!laser || !GloveReady() && gesture != GestureGlove || pulled < .1f)
            return;
        Vector3 wrist = hand + new Vector3(0, .055f, .04f);
        float grow = .4f + .6f * pulled;
        Put("light", wrist.x, wrist.y, wrist.z, 0, 0, 0, .13f * grow, .095f, .16f * grow, true);
        // Nach einem Wurf wächst der nächste Ball nach
        float ball = .115f * Curve(Sat((throwClock - .22f) * 3.5f)) * Curve(Sat(pulled * 3 - 2));
        if (ball < .01f || rodHold > .3f)
            return;
        float orbit = clock * 3.4f;
        Put(
            "light",
            wrist.x + .16f * Sin(orbit),
            wrist.y + .24f + .035f * Sin(orbit * 2),
            wrist.z + .16f * Cos(orbit),
            orbit,
            orbit * .7f,
            orbit,
            ball,
            ball,
            ball,
            true
        );
    }

    /// <summary>Ausrüstung am Körper: Seile, Greifhaken, Angel, Stachel und Fisch.</summary>
    void DrawCarried()
    {
        float swing = Sin(stepPhase) * striding + 6 * landing.at;
        // Ein Seil, das gerade aufgehoben wird, ist noch in der Hand
        bool stowing =
            gesture == GesturePick
            && gestureItem != null
            && gestureClock < .84f * gestureSeconds[gesture];
        int stored = stowing && ropes < 3 ? 0 : ropes;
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
        if (rod)
            DrawRod();
        if (stage < StageGrapple && stinger)
            Part("sting", .246f, .027f, -.161f, .27f, .119f);
        if (stage == StageFish && catchTime <= 0)
            Put("fish", -.27f, .28f, -.343f, .23f, 1.23f, 0, .64f, .64f, .64f, true);
    }

    /// <summary>Zeichnet den Inuit am Iglu. Er steht immer, dreht sich zur Figur oder zielt auf Wölfe.</summary>
    void DrawInuit(float a, float h, float c, float face)
    {
        float speaking =
            Max(speechTimer, feedbackTimer) > 0 && speaker == 1
                ? Sat(Max(speechTimer, feedbackTimer) * 4)
                : 0;
        float breath = .012f * LoopPose(36, clock * 2.68f),
            hip = h + .911f,
            rock = speaking * .023f * Sin(clock * 4);
        Root(a, hip, c, face, 0, 0, 1);
        for (int s = -1; s <= 1; s += 2)
        {
            float bend = .153f,
                thigh = -bend * .51f;
            Part("thigh2", .127f * s, -.051f, 0, thigh, 0);
            Part(
                "shin2",
                .127f * s,
                -.051f - .413f * Cos(thigh),
                -.413f * Sin(thigh),
                thigh + bend,
                0
            );
        }
        Root(a, hip + breath, c, face, 0, rock, 1);
        Part("body2", 0, 0, 0, 0, 0);
        Part("harness2", 0, 0, 0, 0, 0);

        float nod =
            speaking
                * (.11f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f))
            + Sin(clock * 2.36f) * .035f
            + (dialog > 0 ? .19f * Sin(clock * 5) : 0);
        if (speechTimer > 0 && speaker == 1)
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
            arm = Lerp(arm, (s == 1 ? -1.03f : -.89f) + guardPitch, aiming) + recoil;
            elbow = Lerp(elbow, s == 1 ? -.53f : -.74f, aiming);
            side = Lerp(side, s == 1 ? .04f : .46f, aiming);
            Part("upper2", .277f * s, .43f, 0, arm, side);
            Vector3 joint = new Vector3(.277f * s, .43f, 0) + Bone(.297f, arm, side);
            Part("fore2", joint.x, joint.y, joint.z, arm + elbow, side);
            if (s == 1)
                DrawInuitWeapon(joint, arm + elbow, aiming);
        }
    }

    /// <summary>Waffe in der rechten Hand des Inuit samt Mündungsfeuer.</summary>
    void DrawInuitWeapon(Vector3 elbow, float foreArm, float aiming)
    {
        float up = elbow.y - .259f * Cos(foreArm),
            front = elbow.z - .259f * Sin(foreArm),
            aim = Lerp(.93f, guardPitch, aiming) - inuitBeamTimer * .33f;
        if (inuitBeamTimer > .1f)
            Put(
                "light",
                elbow.x,
                up + .147f - .64f * Sin(aim),
                front + .64f * Cos(aim),
                0,
                pitch,
                0,
                .108f,
                .108f,
                .237f,
                true
            );
        Put("gun2", elbow.x, up + .105f, front + .105f, 0, aim, 0, 1.35f, 1.35f, 1.35f, true);
    }
}
