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
        float seated = 0; // 1 = sitzt fest auf dem Motorrad
        if (Mounted)
        {
            SeatFigure(ref a, ref h, ref c);
            face = BikeYaw * Mathf.Deg2Rad;
            seated = MountPart;
        }
        UpdateBody(a, h, c, face);
        if (seated >= 1)
            bodyFace = face; // kein Nachlauf gegen die Sitzbank
        TurnFigure(a, h, c);
        if (InYard && Tossed) HaulPose(new Vector3(a,h,c));
        float hip = h + SolveLegs(h);
        if (Mounted)
        {
            hip = riderHipAt.y;
            RiderLegs();
        }
        else if (OnShell)
        {
            hip = h;
            foreach (Foot leg in feet)
            {
                leg.hip = new Vector3(a,h,c) + Rotation(bodyFace,0,0)*new Vector3(.13f*leg.side,-.05f,0);
                leg.thigh = -1.78f;
                leg.shin = -.44f;
                leg.spread = leg.side*.28f;
            }
        }
        else if (!characterEditorOpen)
            hip = FoldLegs(h, hip);
        // Auf dem Sattel nicht: die Hinkepose überschriebe sonst die Sitzbeine
        if ((AfterCrash || InCapsule) && !Mounted && !(InYard && Airborne(h)))
            hip = LimpLegs(h, hip);
        if (InCapsule)
            foreach (Foot leg in feet)
                KickLegs(false, leg.side, ref leg.thigh, ref leg.shin, ref leg.spread);
        float hang = characterEditorOpen ? HangPart : 0;
        if (hang > 0) // am Hebel hängt sie, die Beine baumeln
            foreach (Foot leg in feet)
            {
                float swing = mild ? 0 : Sin(botClock * 9 + leg.side * 1.6f) * .5f;
                leg.thigh += hang * cfg.leverHangLegs * (swing - .3f);
                leg.shin += hang * cfg.leverHangLegs * (1 + .5f * swing);
            }
        if (RubPart(0) > 0)
        {
            headTilt.at = Lerp(headTilt.at, RubTilt(0), RubPart(0));
            headNod.at = Lerp(headNod.at, RubNod(0), RubPart(0));
        }
        UpdateFace();
        UpdateLeds();
        int look = characterGender * 2 + suit;
        foreach (Foot foot in feet)
            DrawLeg(foot, Look(look, foot.side));

        // Atmung und Zittern liegen über den Federn, damit sie nicht gedämpft werden
        float tremble = .014f * poseCold * Sin(clock * 39) * Sat(.56f + Sin(clock * 3));
        tremble += SkyCold * cfg.skyTremble * .003f * Sin(clock*6.283f*cfg.skyShiverHz);
        float breath =
            LoopPose(36, poseBreath)
            * (.012f + .015f * injury + .016f * poseHeat + .004f * poseCold);
        Root(
            a + (hipSide.at * Cos(bodyFace) + hipFront.at * Sin(bodyFace)) * (1 - seated),
            hip + (breath + tremble) * (1 - seated),
            c + (hipFront.at * Cos(bodyFace) - hipSide.at * Sin(bodyFace)) * (1 - seated),
            bodyFace + torsoTwist.at,
            torsoLean.at + tremble + (characterEditorOpen ? HangLean : 0),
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
        float nod = headNod.at - (characterEditorOpen ? HangLean * cfg.leverHeadUp : 0); // am Hebel schaut sie hoch
        // Miene in der Zelle und in den Krallen des Drachen, siehe Story/Fernlicht.Cinema.cs
        bool acting = !characterEditorOpen && cfg.heroFear > 0 && (InCapsule && !Waking || InRealm && (story == StoryToss || story == StoryFlight));
        float lean = headTilt.at + (acting ? MoodTilt(0) : 0),
            turn = headTurn.at + (characterEditorOpen ? HangPart * cfg.leverHeadTurn : 0); // über die Schulter
        if(renderingPlayer && !characterEditorOpen) MirrorHead(ref turn,ref nod);
        void Head(string id) =>
            Put(id, 0, .756f, .041f, turn, nod, lean, 1, 1, 1, true);
        if (renderingPlayer && !characterEditorOpen)
            landHeadMatrix = parent * Matrix4x4.TRS(HeadJoint, Rotation(turn, nod, lean), Vector3.one);
        if (characterEditorOpen && renderingPlayer)
            editorHead = parent * Matrix4x4.TRS(new Vector3(0, .756f, .041f), Rotation(turn, nod, headTilt.at), Vector3.one);
        Head(FaceModel());
        if (ShownBeard)
            Head(BeardModel(ShownBeardStyle));
        if (!FreshLook) // im Figureneditor ist das Gesicht noch sauber und heil
            for (int i = 0; i < 3; i++)
            {
                if (i < cfg.faceDirt)
                    Head(GrimeModels[characterGender * 3 + i]);
                if (i < cfg.faceScars)
                    Head(ScarModels[characterGender * 3 + i]);
            }
        if (acting)
        {
            Put("panicMask",0,.756f,.041f,headTurn.at,nod,lean,cfg.panicFace,(.6f+.004f*cfg.heroFear)*cfg.panicFace*FaceShape(0).eyes,1,true);
            DrawScream(headTurn.at,nod,lean,heroMouth,0);
        }
        if (suit == 1)
        {
            Put("polarHood", 0, .756f + cfg.hoodHigh, .041f, turn, nod, lean, 1, 1, 1, true);
            if (ShownHair != 3)
                Head("locksHood" + ShownHair); // dieselbe Frisur, passend für die Kapuze
            return;
        }
        if (ShownHair != 3)
            Head("locks" + ShownHair + "0");
    }

    /// <summary>Zeichnet einen Arm und liefert die Mitte der Hand im Koordinatensystem des Oberkörpers.</summary>
    Vector3 DrawArm(int side, int look, float breath)
    {
        Arm arm = arms[(side + 1) / 2];
        float swing = arm.swing.at,
            spread = arm.spread.at * side,
            // Kälte und Nässe ziehen die Schultern hoch, Erschöpfung hebt sie beim Atmen
            shoulder = ShoulderY + .03f * Max(SkyCold, Max(poseCold, poseWet)) + .5f * poseHeat * breath;
        float bend = arm.elbow.at;
        if (InCapsule) PanicArm(false,side,ref swing,ref bend,ref spread);
        if (Mounted && renderingPlayer)
            GripArm(side, shoulder, ref swing, ref bend, ref spread);
        float hang = characterEditorOpen ? HangPart : 0;
        if (hang > 0)
        {
            // Beide Hände am Quergriff des Hebels, siehe Fernlicht.LeverStruggle.cs
            Vector3 root = new Vector3(ShoulderX * side, shoulder, 0),
                relaxed = root + Bone(UpperArm, swing, spread) + Bone(ForeArm, swing + bend, spread),
                tip = Vector3.Lerp(relaxed, parent.inverse.MultiplyPoint3x4(side < 0 ? hangLeft : hangRight), Sat(hang * 1.3f));
            Reach(UpperModels[Look(look, side)], ForeModels[Look(look, side)], root, tip,
                UpperArm, ForeArm, new Vector3(side, -.3f, -.4f), Vector3.zero, side, false);
            return root + Vector3.ClampMagnitude(tip - root, UpperArm + ForeArm);
        }
        if (characterEditorOpen && side == PunchArm && launchTime < 0 && portraitDash <= .5f && PunchReach() > 0)
        {
            // Faust an den Würfel, siehe Fernlicht.BotDie.cs
            Vector3 root = new Vector3(ShoulderX * side, shoulder, 0),
                relaxed = root + Bone(UpperArm, swing, spread) + Bone(ForeArm, swing + bend, spread),
                spot = parent.inverse.MultiplyPoint3x4(punchSpot);
            spot -= (spot - root).normalized * (DieHalf * cfg.dieSize);
            Vector3 axis = (spot - root).normalized;
            float hit = PunchReach();
            // Der Schwingbogen verschwindet am Treffpunkt. Den Handrücken aus der
            // kürzesten Drehung der Ruheachse ableiten, auch bei seitlichem Schlag.
            Vector3 bendPole = Quaternion.AngleAxis(cfg.punchAlign, axis) * new Vector3(side, -.7f, -.3f);
            Vector3 tip = Vector3.Lerp(relaxed, spot, hit) + bendPole.normalized * (cfg.punchArc * Sin(hit * Mathf.PI));
            Vector3 strike = (tip - root).normalized;
            Vector3 face = Quaternion.AngleAxis(cfg.punchTwist, strike)
                * (Quaternion.FromToRotation(Vector3.down, strike) * Vector3.forward);
            // Nur den Schlagarm verlängern, auch bei weggedrehter Plattform.
            float stretch = Max(1, (tip - root).magnitude / ((UpperArm + ForeArm) * .998f));
            Reach(UpperModels[Look(look, side)], ForeModels[Look(look, side)], root, tip,
                UpperArm * stretch, ForeArm * stretch, bendPole, face, side, false, stretch);
            return tip;
        }
        if (side > 0 && RubPart(0) > 0)
            return DrawRubArm(0, side, UpperModels[Look(look,side)], ForeModels[Look(look,side)],
                new Vector3(ShoulderX,shoulder,0), ForeArm, swing, bend, spread, look % 2 == 1 ? cfg.rubHood : 0);
        if (side > 0 && RescueBlend > 0)
        {
            Vector3 root = new Vector3(ShoulderX,shoulder,0);
            Vector3 relaxed = root + Bone(UpperArm,swing,spread) + Bone(ForeArm,swing+bend,spread);
            Vector3 tip = Vector3.Lerp(relaxed,parent.inverse.MultiplyPoint3x4(RescueHand),RescueBlend);
            Reach(UpperModels[Look(look,side)],ForeModels[Look(look,side)],root,tip,
                UpperArm,ForeArm,new Vector3(.35f,-1,-.4f),Vector3.zero,1,false);
            return root + Vector3.ClampMagnitude(tip-root,UpperArm+ForeArm);
        }
        if (ejecting && side > 0) { swing = -.94f; bend = -.72f; spread = 0; }
        if (Offering) { swing = -1.12f; bend = -.72f; spread = -.35f*side; }
        if (side > 0 && MenuArmHidden) // im Optionsmenü verdeckt er das Fenster nicht, siehe UI/Fernlicht.MenuTouch.cs
            return new Vector3(ShoulderX, shoulder, 0) + Bone(UpperArm, swing, spread) + Bone(ForeArm, swing + bend, spread);
        Part(UpperModels[Look(look, side)], ShoulderX * side, shoulder, 0, swing, spread);
        if (look % 2 == 1 && side == 1 && faceStage >= FaceWounded)
            Part(SleeveModels[characterGender], ShoulderX * side, shoulder, 0, swing, spread);
        Vector3 joint = new Vector3(ShoulderX * side, shoulder, 0) + Bone(UpperArm, swing, spread);
        landElbows[(side + 1) / 2] = parent.MultiplyPoint3x4(joint);
        Part(ForeModels[Look(look, side)], joint.x, joint.y, joint.z, swing + bend, spread);
        return joint + Bone(ForeArm, swing + bend, spread);
    }

    /// <summary>Ausrüstung am Körper: Angel, Stachel, Handschuh und Fisch. Seil und Haken: Player/Fernlicht.PackRope.cs.</summary>
    void DrawCarried()
    {
        float swing = Sin(stepPhase) * striding + 6 * landing.at;
        DrawHangingGlove(swing);
        if (rod && !Stowing("rod"))
            DrawRod();
        if (!HasGrapple && stinger && !Stowing("sting"))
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
        // Watscheln: Der ganze Körper kippt über den Standfuß, siehe Fernlicht.PenguinWalk.cs
        float lean = PenguinLean(),
            sit = Curve(hostSeat),
            twist = -cfg.waddleTwist * Waddle(hostPace) * (1 - sit) * Cos(hostStride);
        PenguinShift(lean, out float aside, out float raise);
        a += aside * Cos(face);
        c -= aside * Sin(face);
        hip += raise;
        bool rides = friendFree && Mounted && friendSeat > 0;
        friendHold = rides ? Smooth01(friendSeat) : 0;
        if (rides)
        {
            // Er sitzt hinten und kippt mit dem Motorrad, Drehpunkt ist seine Hüfte auf der Bank
            if (friendSeat >= 1)
            {
                Vector3 seat = FriendSeat;
                (a, hip, c) = (seat.x, seat.y, seat.z);
                face = BikeYaw * Mathf.Deg2Rad;
            }
            var pivot = new Vector3(a, hip, c);
            figureMoved = true;
            figureTurn = Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Slerp(Quaternion.identity, BikeTilt, friendHold)) * Matrix4x4.Translate(-pivot);
        }
        if (friendFree && Tossed) HaulPose(friendAt);
        Root(a, hip, c, face, 0, -lean, 1);
        DrawInuitLegs();
        float ache = BellyAche(),
            hunch = HungryFace ? cfg.hungryHunch + cfg.acheHunch * ache : 0; // krümmt sich vor Hunger
        if (rides) // er sitzt mit Abstand zum Rucksack, beim Gasgeben klammert er, beim Bremsen rutscht er nach vorn
            hunch += friendHold * (cfg.friendHunch * Mathf.Deg2Rad * cfg.rideLean + cfg.rideSway * (.14f * bikeGas * Sat(1 - Abs(bikeSpeed) / 25) + .06f * RideBrake + .012f * bikeDip));
        Root(a, hip + breath * (1 - friendHold), c, face + twist, .3f * Sin(3.1415927f * hostSeat) + hunch, rock - lean - friendHold * RiderBend, 1);
        Part("body2", 0, 0, 0, 0, 0);
        DrawPenguinBelly(0, inPodNpc ? .5f : sit);

        float nod =
            speaking
                * (.11f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f))
            + Sin(clock * 2.36f) * .035f
            + (dialog > 0 ? .19f * Sin(clock * 5) : 0);
        if (speechTimer > .25f && speaker == 1)
            nod += .053f * Sin(clock * 14);
        bool rubs = inPodNpc && RubPart(1) > 0;
        float daze = inPodNpc && !Waking ? MoodTilt(1) : 0;
        float passengerTurn=Sin(clock*1.3f)*.076f-.8f*twist+friendHold*FriendGaze();
        if(rides) MirrorHead(ref passengerTurn,ref nod);
        DrawPenguinHead(
            HungryFace ? "head2Hungry" : "head2",
            Matrix4x4.TRS(
                HeadJoint,
                Rotation(
                    passengerTurn,
                    nod + (rubs ? RubNod(1) : 0),
                    -rock * .56f + (rubs ? RubTilt(1) : 0) + daze + cfg.waddleHead * lean
                ),
                Vector3.one
            ),
            BeakOpen(speaking)
        );

        if (inPodNpc && !Waking && cfg.inuitFear>0)
            Put("panicMask",0,.756f,.041f,Sin(clock*1.3f)*.076f,nod,daze,cfg.panicFace,(.6f+.004f*cfg.inuitFear)*cfg.panicFace*FaceShape(1).eyes,1,true);
        float aiming = ClipPose(47, guardBlend),
            recoil = ClipPose(71, 1 - inuitBeamTimer / .14f);
        for (int s = -1; s <= 1; s += 2)
        {
            float arm = .172f + breath * .85f,
                elbow = -.293f,
                side = s * (cfg.flipperOut - .12f * sit + cfg.flipperFlap * Waddle(hostPace) * (1 - sit) * (.5f + .5f * Sin(2 * hostStride + s)));
            if (s == 1)
            {
                arm -= speaking * (.63f + .24f * Sin(clock * 3));
                elbow -= .67f * speaking;
            }
            // Im Sitzen liegen die Hände auf den Knien, im Gehen schwingen sie mit
            arm +=
                (.16f + .12f * Sin(hostStride) * s) * Waddle(hostPace) // leicht nach hinten gestreckt
                - .62f * hostSeat * (s == 1 ? 1 - speaking : 1);
            elbow -= .6f * hostSeat * (s == 1 ? 1 - speaking : 1);
            arm = Lerp(arm, (s == 1 ? -1.03f : -.89f) + guardPitch, aiming) + recoil;
            if (rides)
            {
                // Beide Flossen nach vorn um den Fahrer
                arm = Lerp(arm, cfg.friendArm * Mathf.Deg2Rad, friendHold);
                elbow = Lerp(elbow, cfg.friendElbow * Mathf.Deg2Rad, friendHold);
                side = Lerp(side, s * cfg.friendArmWide, friendHold);
                float grips = Sat(cfg.friendGrip) * Sat(friendHold * 3 - 2);
                if (grips > 0)
                {
                    // Die Flossen bleiben am Fahrer, auch wenn sich beide verschieden weit beugen
                    Vector3 root = new Vector3(.277f * s, .43f, 0),
                        relaxed = root + Bone(.297f, arm, side) + Bone(.285f, arm + elbow, side);
                    Reach("upper2", "fore2", root, Vector3.Lerp(relaxed, FriendGrip(s), grips), .297f, .285f,
                        new Vector3(s, -.8f, -.2f), Vector3.zero, 1, false);
                    continue;
                }
            }
            if (friendFree && !rides && friendStrike>0 && bike==Bike.Rusty)
            {
                float t=1-friendStrike;
                float wind=Smooth01(Sat(t/.32f));
                float sweep=Smooth01(Sat((t-.32f)/.2f));
                float release=Smooth01(Sat((t-.52f)/.48f));
                if(s==1)
                {
                    Vector3 root=new Vector3(.277f,.43f,0);
                    Vector3 rest=root+Bone(.297f,arm,side)+Bone(.285f,arm+elbow,side);
                    Vector3 cheek=parent.inverse.MultiplyPoint3x4(BikeSteerFrame.MultiplyPoint3x4(BikeEyeAt));
                    cheek.z=Min(.55f,cheek.z-.21f*cfg.vehicleScale);
                    Vector3 lifted=root+new Vector3(cfg.slapArc,.15f,.15f);
                    Vector3 tip=Vector3.Lerp(Vector3.Lerp(rest,lifted,wind),cheek,sweep);
                    tip.y+=.08f*Sin(sweep*Mathf.PI);
                    tip.x-=.09f*Sin(release*Mathf.PI);
                    Reach("upper2","fore2",root,Vector3.Lerp(tip,rest,release),.297f,.285f,
                        new Vector3(1,-.38f,-.2f),Vector3.zero,1,false);
                    continue;
                }
                side-=.35f*wind*(1-release);
            }
            elbow = Lerp(elbow, s == 1 ? -.53f : -.74f, aiming);
            side = Lerp(side, s == 1 ? .04f : .46f, aiming);
            if (s < 0 && inuitWaves > 0)
            {
                arm = Lerp(arm, -2.75f, inuitWaves);
                elbow = Lerp(elbow, -.25f, inuitWaves);
                side = Lerp(side, .5f * Sin(clock * 9) - .15f, inuitWaves);
            }
            if (inuitRides && s < 0 && RescueBlend > 0)
            {
                Vector3 root = new Vector3(-.277f,.43f,0);
                Vector3 relaxed = root + Bone(.297f,arm,side) + Bone(.285f,arm+elbow,side);
                Vector3 tip = Vector3.Lerp(relaxed,parent.inverse.MultiplyPoint3x4(RescueHand),RescueBlend);
                Reach("upper2","fore2",root,tip,.297f,.285f,new Vector3(-.55f,-1,-.3f),Vector3.zero,1,false);
                continue;
            }
            if (s < 0 && ache > 0 && inuitWaves <= 0)
            {
                // Die freie Hand fasst an den Bauch und reibt in kleinen Kreisen
                Vector3 root = new Vector3(-.277f, .43f, 0),
                    relaxed = root + Bone(.297f, arm, side) + Bone(.285f, arm + elbow, side),
                    rub = new Vector3(Sin(clock * cfg.acheRub), Cos(clock * cfg.acheRub), 0) * .035f,
                    belly = new Vector3(-.07f, cfg.acheHandHigh, cfg.acheHandFront) + rub;
                Reach("upper2", "fore2", root, Vector3.Lerp(relaxed, belly, ache), .297f, .285f,
                    new Vector3(-1, -.35f, -.15f), Vector3.zero, 1, false);
                continue;
            }
            if (inPodNpc) PanicArm(true,s,ref arm,ref elbow,ref side);
            if (rubs && s > 0) // auf der anderen Seite steht die Figur davor
            {
                DrawRubArm(1, s, "upper2", "fore2", new Vector3(.277f,.43f,0), .285f, arm, elbow, side, cfg.rubHood);
                continue;
            }
            Part("upper2", .277f * s, .43f, 0, arm, side);
            Vector3 joint = new Vector3(.277f * s, .43f, 0) + Bone(.297f, arm, side);
            Part("fore2", joint.x, joint.y, joint.z, arm + elbow, side);
            if (s == 1 && !inPodNpc && !friendFree && (!inuitRides || RescueBlend <= 0) && (hostSeat <= .5f || inuitRides)) // im Iglu lehnt sie an der Wand
                DrawInuitWeapon(joint, arm + elbow, side, aiming);
        }
        if (rides || friendFree && Tossed) figureMoved = false;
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
