using UnityEngine;

// Kapselroboter: Er trägt die Spielfigur im Figureneditor in seinem Bauch, schließt ihn beim Start, ruft über den Knopf
// am linken Unterarm das Flugzeug und fliegt auf dessen Rücken mit. Beim Aufprall zerbricht er, übrig bleiben der linke
// Arm, der spätere Speicherarm (Rendering/Fernlicht.RobotArm.cs), und der Kopf, das spätere Speicherterminal
// (Rendering/Fernlicht.TerminalRendering.cs). Ablauf: Story/Fernlicht.CapsuleLaunch.cs, Modelle: Blender/build_heroes.py.
public sealed partial class Fernlicht
{
    const float BotArm = .74f, // Größe der Arme, wie der Speicherarm in seiner Vorgabe
        BotBelly = 1.27f, // Rumpfmitte bis zur geschlossenen Bauchklappe
        BotMiddle = 1.12f, // Höhe der Rumpfmitte über dem Kabinenboden
        BotCrown = 2.74f, // Oberkante des Halses über dem Kabinenboden, darum dreht sich der Kopf
        BotCabin = 2.21f, // Höhe der Kabine im Modell, siehe BELLY in Blender/hero_robot.py
        BotHead = .8f; // Größe des Kopfs, am Wrack gilt termSize
    static readonly Vector3 BotEyeSpot = new Vector3(.36f, .1f, .106f), // auf der Bildröhre, Maße wie in Blender
        BotAerial = new Vector3(-.903f, 1.27f, -.16f); // Spitze der Antenne am Kopf
    static readonly Vector3 BotShoulder = new Vector3(1.42f, 1.9f, 0),
        BotDock = new Vector3(0, 1.4f, -1.5f), // Liegeplatz auf dem Dach des Flugzeugs
        BotRestWrist = new Vector3(1.74f, .33f, .4f),
        BotRestRight = new Vector3(1.8f, .36f, .1f); // weiter hinten, vor der Hand steht das Zahnrad

    /// <summary>Streckung des Rumpfs, 1 = wie im Modell. Kabine, Schultern, Hals und Zahnrad gehen gemeinsam mit.</summary>
    float BotStretch => Mathf.Clamp(cfg.botBelly, 1.6f, 3) / BotCabin;

    /// <summary>So viel höher sitzen die Schultern als bei den Maßen, für die die Armhaltungen entworfen sind.</summary>
    float BotRise => BotShoulder.y * BotStretch - 1.66f;

    /// <summary>Haltung des Roboters in seinen eigenen Koordinaten, Handgelenke je Seite.</summary>
    struct BotPose
    {
        public float door; // 1 = Bauch offen, 0 = verschlossen
        public Vector3 left,
            right;
        public float leftUp; // 1 = Oberseite des linken Unterarms zeigt nach oben
        public Vector3? tap; // dorthin fährt der rechte Zeigefinger aus
        public float headTurn,
            headTilt;
        public float blink; // 1 = Augen zu
        public bool fear; // Mund nach unten, beim Absturz
        public float leg; // Beine pendeln im All
        public float callLeft, callRight, flying, jet;
        public float press; // Knopf am Unterarm eingedrückt
        public Quaternion rightTurn; // Richtung der rechten Hand, x zeigt zu den Fingern
        public float rightAim, // so stark gilt rightTurn
            rightCurl, // 0 lockere Hand, 1 Faust, unter 0 gestreckte Finger
            tool, // 0 Hand, 1 Werkzeug mit Ritzel
            pinion, // Drehung des Ritzels
            dial, // Drehung des Zahnrads an seiner Seite
            punch, // Schlagknopf am Kopf eingedrückt
            elbow, // 1 = rechter Ellbogen vor dem Körper statt außen
            leftGrip, // 1 = linke Hand umfasst die Farbdose
            leftAim, // so stark gilt leftTurn
            stretch; // 1 = linker Arm fährt bis zum Ziel aus, für das Teleskop vor der Linse
        public Quaternion leftTurn; // Richtung der linken Handfläche zur Farbdose, wie rightTurn
        public Vector2 eyes; // die Augen wandern auf dem Bildschirm mit dem Blick
        public float elbowLeft, // 1 = Ellbogen vor dem Körper, der Arm greift vorne um die Hülle herum
            elbowRight;
        public bool cannon, // Kanonenmündung anstelle der rechten Hand
            burnt, // rechter Arm verbrannt
            out_; // bewusstlos, Augen durchgestrichen
        public float cracks; // glühende Risse im rechten Arm, 0 bis 1
        public string toolLeft, // Werkzeug anstelle der Hand (Friseur), null = Hand
            toolRight;
    }

    BotPose BotAtRest(float open) =>
        new BotPose
        {
            door = open,
            left = Vector3.Scale(BotRestWrist, new Vector3(-1, 1, 1)) + Vector3.up * (.7f * BotRise),
            right = BotRestRight + Vector3.up * (.7f * BotRise),
            rightTurn = Quaternion.identity,
            rightCurl = .22f,
        };

    /// <summary>Haltung im Figureneditor: Er schwebt ruhig, schaut sich um und blickt ab und zu nach der Figur.</summary>
    BotPose BotIdle()
    {
        BotPose p = BotAtRest(1);
        float t = botClock,
            care = Smooth01(Sat(3 * Sin(t * .55f) - 1.6f)); // Blick in den eigenen Bauch
        var drift = new Vector3(.05f * Sin(t * .9f), .06f * Sin(t * 1.1f + 1), .05f * Cos(t * .8f));
        p.left += drift;
        p.right += new Vector3(-drift.x, drift.y, -drift.z);
        p.headTurn = .28f * Sin(t * .37f) * (1 - care);
        p.headTilt = .06f * Sin(t * .7f) + .3f * care;
        p.leg = Sin(t * .8f);
        p.blink = Sat(1 - Abs(Mathf.Repeat(t, 3.7f) - .1f) * 11);
        PoseService(ref p);
        return p;
    }

    /// <summary>Drehung, deren x-Achse in Richtung along zeigt, die y-Achse so weit wie möglich nach up.</summary>
    static Quaternion AlongX(Vector3 along, Vector3 up)
    {
        Vector3 deep = Vector3.Cross(along, up);
        if (deep.sqrMagnitude < 1e-6f)
            deep = Vector3.Cross(along, Vector3.forward);
        return Quaternion.LookRotation(deep, Vector3.Cross(deep, along));
    }

    void BotPiece(string id, Matrix4x4 pose)
    {
        parent = pose;
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Zeichnet den ganzen Roboter. root: Kabinenboden, z zeigt nach vorne. Liefert die Knopfoberseite in der Welt.</summary>
    Vector3 DrawCapsuleBot(Matrix4x4 root, BotPose p)
    {
        if (characterEditorOpen && launchTime < 0)
        {
            PaintPose(root, ref p);
            BarberPose(root, ref p);
            PoseScope(root, ref p);
        }
        if (characterEditorOpen)
            PoseLever(ref p);
        Matrix4x4 tall = root * Matrix4x4.Scale(new Vector3(1, BotStretch, 1));
        BotPiece("botShell", tall);
        // Im Figureneditor dreht sich die Plattform mit der Figur, die darauf steht
        Matrix4x4 platform = characterEditorOpen && launchTime < 0
            ? root * Matrix4x4.Rotate(Quaternion.Euler(0, turnAngle * Mathf.Rad2Deg, 0))
            : root;
        BotPiece("botPelvis", platform);
        // Beide Türhälften schieben sich um den Rumpf zur Seite
        Matrix4x4 squash = Matrix4x4.Scale(new Vector3(1, 1, .92f)),
            back = Matrix4x4.Scale(new Vector3(1, 1, 1 / .92f));
        float slide = p.door * cfg.botGape;
        for (int s = -1; s <= 1; s += 2)
            BotPiece(
                "botDoor",
                tall
                    * squash
                    * Matrix4x4.Rotate(Quaternion.Euler(0, s * slide, 0))
                    * back
                    * Matrix4x4.Scale(new Vector3(s, 1, 1))
            );
        // Die Beine drehen mit der Plattform mit, sonst schneidet der sich drehende Unterteil durch sie hindurch
        for (int s = -1; s <= 1; s += 2)
        {
            Matrix4x4 shin = platform * Matrix4x4.TRS(
                new Vector3(Lerp(.48f, cfg.jetSpan * .5f, p.jet) * s, -.42f, 0),
                Quaternion.Euler(5 * p.leg * s, 0, 2.5f * s * Abs(p.leg)), Vector3.one);
            if (p.jet <= 0)
            {
                BotPiece("botLeg", shin);
                continue;
            }
            BotPiece("flightShin", shin);
            Matrix4x4 ankle = shin * Matrix4x4.Translate(Vector3.down * .395f);
            if (p.jet < .99f)
                BotPiece("flightBoot", ankle * Matrix4x4.Scale(Vector3.one * (1 - p.jet))
                    * Matrix4x4.Translate(Vector3.up * .395f));
            float length = cfg.jetLength * p.jet;
            BotPiece("bootJet", ankle * Matrix4x4.Scale(new Vector3(p.jet, length, p.jet)));
            DrawDrive(ankle.MultiplyPoint3x4(Vector3.down*(.46f*length)),
                ankle.MultiplyVector(Vector3.down), .30f*p.jet, 1.55f*length, cfg.jetGlow*p.jet);
        }
        DrawBotHead(root, p);
        zoomArmPass = characterEditorOpen && launchTime < 0 && portraitDash > .5f && PanelReady;
        Matrix4x4 left = DrawBotArm(root, -1, p.left, p.leftUp, null, p);

        zoomArmPass = false;
        DrawChestLever(root);
        DrawScope(root);
        DrawCabinDie(root);
        if (characterEditorOpen && launchTime < 0)
        {
            DrawPaint(root);
            DrawBarberFoam(root);
        }
        Matrix4x4 gear = root * Matrix4x4.Translate(DialSpot);
        bool canUseGear = characterEditorOpen && launchTime < 0 && portraitDash < .5f && !PickerOpen && !LeverBusy;
        gearArea = canUseGear ? ScreenArea(gear, new Vector3(-.34f, -.34f, -.05f), new Vector3(.34f, .34f, .05f)) : default;
        if (!canUseGear)
            gearHot = false;
        if (gearHot)
            DrawGlow(gear.GetColumn(3), 1.05f, cfg.gearLight, new Color(1, .72f, .2f));
        BotPiece("botDial", gear * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, -p.dial * Mathf.Rad2Deg),
            Vector3.one * (gearHot ? cfg.gearScale : 1)));
        // Der grüne Knopf schwebt wie später am Wrack über der Fassung des linken Unterarms
        float wide = cfg.keyWide / Max(.1f, cfg.armSize);
        Matrix4x4 key =
            left
            * Matrix4x4.TRS(
                new Vector3(ArmKeyAt, ArmTop + .03f + KeyDepth * wide * (1 - .4f * p.press), 0),
                Quaternion.identity,
                new Vector3(1, 1 - .4f * p.press, 1) * wide
            );
        // Ziel aus der wirklichen Oberseite des Knopfes, auch bei anderer Armgröße.
        if (p.tap.HasValue)
        {
            Vector3 contact = root.inverse.MultiplyPoint3x4(key.MultiplyPoint3x4(new Vector3(0, .055f, 0)));
            p.tap = Vector3.Lerp(p.tap.Value, contact + Vector3.up * (.12f * (1 - p.press)),
                Smooth01(Sat((p.callRight - .55f) / .4f)));
        }
        zoomArmPass = characterEditorOpen && launchTime < 0 && portraitDash > .5f && PanelReady;
        DrawBotArm(root, 1, p.right, 0, p.tap, p);
        zoomArmPass = false;
        // Beim Sprühen und Frisieren verschwindet der Knopf, er stünde sonst groß vor dem Gesicht
        if (!characterEditorOpen || launchTime >= 0 || PaintAmount() + BarberAmount() < .3f)
        {
            zoomArmPass = characterEditorOpen && launchTime < 0 && portraitDash > .5f && PanelReady;
            BotPiece("armKey", key);
            zoomArmPass = false;
        }
        return key.GetColumn(3);
    }

    /// <summary>Lage des Kopfs, Ursprung in der Bildschirmmitte. Er dreht und neigt sich um die Oberkante des Halses.</summary>
    Matrix4x4 BotHeadPose(Matrix4x4 root, BotPose p)
    {
        bool editing = characterEditorOpen && launchTime < BotSealed;
        float yaw = editing ? Mathf.Clamp(p.headTurn * Mathf.Rad2Deg, cfg.monitorMin, cfg.monitorMax)
            * Mathf.Deg2Rad : p.headTurn;
        Quaternion rotation = Rotation(yaw, p.headTilt, 0);
        float pivot = editing ? cfg.monitorPivot : 0;
        float height = editing ? cfg.monitorGap + .16f * Abs(Sin(p.headTilt)) : 0;
        return root * Matrix4x4.TRS(new Vector3(0, BotCrown * BotStretch + height, pivot),
            rotation, Vector3.one * BotHead) * Matrix4x4.Translate(new Vector3(0, .86f, -pivot / BotHead));
    }

    /// <summary>Der Kopf ist das noch heile Speicherterminal. Augen und Mund leuchten auf seiner Bildröhre.</summary>
    void DrawBotHead(Matrix4x4 root, BotPose p)
    {
        Matrix4x4 head = BotHeadPose(root, p);
        botHeadAt = head.GetColumn(3);
        if (DrawBotPanel(root, p, ref head))
            return;
        BotPiece("botHead", head);
        Vector3 look = p.eyes;
        if (DrawBotStatic(head))
            return;
        BeginBright();
        for (int s = -1; s <= 1; s += 2)
            BotPiece(
                p.out_ ? "botEyeOff" : "botEye",
                head
                    * Matrix4x4.TRS(
                        Vector3.Scale(BotEyeSpot, new Vector3(s, 1, 1)) + look,
                        Quaternion.identity,
                        new Vector3(1, Max(.08f, 1 - p.blink), 1)
                    )
            );
        if (!p.out_)
        BotPiece(
            "botSmile",
            p.fear
                ? head * Matrix4x4.TRS(new Vector3(0, -.485f, 0), Quaternion.identity, new Vector3(1, -1, 1))
                : head * Matrix4x4.Translate(look * .6f)
        );
        EndBright();
        if (characterEditorOpen && headOut <= 0 && launchTime < BotSealed)
            if (!Wordless) DrawBotText(head);
        if (cfg.botGlow > .01f && p.blink < .5f && !p.out_)
            for (int s = -1; s <= 1; s += 2)
                DrawGlow(
                    head.MultiplyPoint3x4(Vector3.Scale(BotEyeSpot, new Vector3(s, 1, 1)) + look + Vector3.forward * .12f),
                    .6f,
                    .3f * cfg.botGlow,
                    new Color(.43f, 1, .5f)
                );
    }

    /// <summary>Spitze der Antenne in der Welt.</summary>
    Vector3 BotAntenna(Matrix4x4 root, BotPose p) => BotHeadPose(root, p).MultiplyPoint3x4(BotAerial);

    /// <summary>Ein Arm mit gebeugtem Ellbogen. Mit tap fährt die Hand am Teleskop zu diesem Punkt. Liefert den Unterarm.</summary>
    (Vector3 shoulder, Vector3 elbow, Vector3 dir, float span, float upper, float fore) BotArmJoint(int side, Vector3 wrist, BotPose p)
    {
        const float upperRest = 1.05f * BotArm,
            foreRest = 1.25f * BotArm;
        Vector3 shoulder = new Vector3(side * BotShoulder.x, BotShoulder.y * BotStretch, BotShoulder.z),
            reach = wrist - shoulder;
        // Ausgefahren wachsen beide Segmente gemeinsam
        float longer = side < 0 && p.stretch > 0 ? Max(1, reach.magnitude / (upperRest + foreRest - .01f)) : 1,
            upper = upperRest * longer,
            fore = foreRest * longer,
            span = Mathf.Clamp(reach.magnitude, .4f, upper + fore - .01f * (1 - p.flying));
        Vector3 dir = reach.normalized;
        float along = (upper * upper + span * span - fore * fore) / (2 * span),
            away = Sqrt(Max(0, upper * upper - along * along));
        // Der Ellbogen weicht nach außen aus, weg vom Rumpf
        Vector3 pole = new Vector3(side, -.1f, -.25f);
        if (side > 0)
            pole = Vector3.Lerp(pole, new Vector3(.45f, -.35f, 1), p.elbow); // zum Schlag beugt sich der Arm nach vorne
        // Zum Sprühen und Frisieren weicht der Ellbogen nach vorne aus, sonst schnitte der Arm durch die Hülle
        pole = Vector3.Slerp(pole, new Vector3(side * cfg.sprayElbowOut, -.2f, 1), side < 0 ? p.elbowLeft : p.elbowRight);
        pole = (pole - dir * Vector3.Dot(pole, dir)).normalized;
        Vector3 elbow = shoulder + dir * along + pole * away;
        return (shoulder,elbow,dir,span,upper,fore);
    }

    Matrix4x4 DrawBotArm(Matrix4x4 root, int side, Vector3 wrist, float up, Vector3? tap, BotPose p)
    {
        var (shoulder, elbow, dir, span, upper, fore) = BotArmJoint(side,wrist,p);
        const float upperRest = 1.05f * BotArm, foreRest = 1.25f * BotArm;
        float working = side < 0 ? p.elbowLeft : p.elbowRight;
        if (working > 0 && (side < 0 ? p.leftGrip > 0 || p.toolLeft != null : p.toolRight != null))
        {
            Vector3 corner = new Vector3(side * (BotShoulder.x + cfg.sprayElbowOut), (shoulder.y + wrist.y) * .5f, ToolFront);
            elbow = Vector3.Lerp(elbow, corner, Smooth01(Sat(working * 2)));
            // Beim Absenken zu den Schuhen zuerst seitlich an der Schulter vorbeiführen.
            elbow.x += side * cfg.sprayElbowOut * Sin(Mathf.PI * working);
        }
        else
            wrist = shoulder + dir * span;
        float calling = side < 0 ? p.callLeft : p.callRight;
        if (calling > 0)
        {
            // Der Ellbogen läuft außen um die geschlossene Tür. Danach erst nach innen.
            float front = CallFront;
            Vector3 safe = new Vector3(side * 1.72f, p.left.y + .1f, front);
            elbow = Vector3.Lerp(elbow, safe, Smooth01(Sat(calling * 1.7f)));
            wrist = side < 0 ? p.left : p.right;
            ClearHull(shoulder, ref elbow, ref wrist, Max(upper, Vector3.Distance(shoulder, elbow)), false);
        }
        if (characterEditorOpen && launchTime < 0) // beim Start zielt die Hand genau auf den Knopf
        {
            ClearHull(shoulder, ref elbow, ref wrist, upper, p.door > .5f);
            if (side > 0 || p.stretch <= 0) // vor der Linse liegt der Arm weit außerhalb
                ClearFittings(side, ref elbow, ref wrist);
        }
        Vector3 size = Vector3.one * BotArm,
            // Ausgefahrene Segmente sind länger als im Modell
            upperSize = new Vector3(BotArm * Vector3.Distance(shoulder, elbow) / upperRest, BotArm, BotArm),
            foreSize = new Vector3(BotArm * Vector3.Distance(elbow, wrist) / foreRest, BotArm, BotArm),
            forward = (wrist - elbow).normalized,
            top = Vector3.Slerp(new Vector3(side, .25f, .2f), new Vector3(-.25f * side, 1, .1f), up);
        Matrix4x4 lower = root * Matrix4x4.TRS(elbow, AlongX(forward, top), size);
        bool burnt = side > 0 && p.burnt;
        Matrix4x4 above = root * Matrix4x4.TRS(elbow, AlongX((elbow - shoulder).normalized, Vector3.up), upperSize),
            below = root * Matrix4x4.TRS(elbow, AlongX(forward, top), foreSize);
        BotPiece(burnt ? "botUpperBurnt" : "botUpper", above);
        BotPiece(burnt ? "armForeBurnt" : "armFore", below);
        if (burnt)
            DrawArmEmbers(above, below);
        if (side > 0 && !burnt && p.cracks > (mild || !flashes ? .05f : .5f + .45f * Sin(botClock * 31))) // die Risse flackern auf
        {
            BeginShine();
            BotPiece("armCracksFore", below);
            BotPiece("armCracksUpper", above);
            EndBright();
        }

        // Die Handmodelle zeigen eine linke Hand, rechts werden sie gespiegelt
        var mirror = new Vector3(1, 1, -side) * BotArm;
        Matrix4x4 hand;
        if (tap == null)
        {
            Quaternion turn = AlongX(forward, Vector3.Slerp(Vector3.forward, Vector3.up, up));
            if (side > 0 && p.rightAim > 0)
                turn = Quaternion.Slerp(turn, p.rightTurn, p.rightAim);
            if (side < 0 && p.leftAim > 0)
                turn = Quaternion.Slerp(turn, p.leftTurn, p.leftAim);
            hand = root * Matrix4x4.TRS(wrist, turn, mirror);
        }
        else
        {
            Vector3 toward = tap.Value - wrist;
            // Die gestreckte Fingerspitze liegt um .155 lokale Einheiten über der Handachse.
            Vector3 fingerUp = Vector3.ProjectOnPlane(Vector3.up, toward).normalized;
            toward -= fingerUp * (.155f * BotArm);
            float rod = Max(0, toward.magnitude - .86f * BotArm);
            Quaternion aimed = AlongX(toward.normalized, Vector3.up);
            Vector3 end = wrist + toward.normalized * rod;
            if (rod > .001f)
                BotPiece(
                    "armRod",
                    root * Matrix4x4.TRS(end, aimed * Quaternion.Euler(0, 0, -90), new Vector3(BotArm, rod, BotArm))
                );
            hand = root * Matrix4x4.TRS(end, aimed, mirror);
        }
        if (burnt || side > 0 && p.cannon)
        {
            BotPiece(burnt ? "armHandBurnt" : "botCannon", hand);
            return lower;
        }
        string held = side < 0 ? p.toolLeft : p.toolRight;
        if (side < 0 && tap == null)
            leftHand = hand; // an ihr hängen Dose und Schaumspender
        if (held != null && tap == null)
            DrawBarberTool(held, hand);
        else if (side < 0 && p.flying > 0)
            DrawArmHand(hand, Lerp(.22f, cfg.skyFist, p.flying), false, -35);
        else if (side > 0 && tap == null)
        {
            // Zum Werkzeug schließt er die Faust, zieht die Finger ein und fährt die Gabel mit dem Ritzel aus
            float fold = Sat(p.tool * 2),
                grown = Sat(p.tool * 2 - 1);
            DrawArmHand(hand, fold > 0 ? Max(p.rightCurl, fold) : p.rightCurl, false, -35, 1 - grown);
            if (grown > .01f)
            {
                var size_ = new Vector3(grown, Lerp(.6f, 1, grown), Lerp(.6f, 1, grown));
                Matrix4x4 tool = hand * Matrix4x4.Scale(size_);
                BotPiece("botTool", tool);
                BotPiece(
                    "botPinion",
                    tool * Matrix4x4.TRS(new Vector3(.8f, 0, 0), Quaternion.Euler(0, 22.5f + p.pinion * Mathf.Rad2Deg, 0), Vector3.one)
                );
            }
        }
        else if (side < 0 && tap == null && p.leftGrip > .5f)
            // Zum Sprühen umfasst die Faust die Dose; der Zeigefinger kommt einzeln, siehe DrawPaint
            BotPiece("armHandGrip", hand);
        else
            DrawArmHand(hand, tap == null ? Lerp(.22f, cfg.botGrip, p.leftGrip) : 1, tap != null, tap == null ? -35 : 20);
        return lower;
    }

    /// <summary>
    /// Hand des Roboterarms. turn: 0 offen, 1 Faust. point streckt den Zeigefinger. raise hält den Daumen aus der Faust
    /// heraus nach oben, sonst liegt er quer vor den Fingern.
    /// </summary>
    void DrawArmHand(Matrix4x4 palm, float turn, bool point, float thumb, float grown = 1, float raise = 0)
    {
        float across = point ? 0 : Sat((turn - .3f) / .7f) * (1 - Sat(raise));
        BotPiece("armHand", palm);
        if (grown < .02f)
            return;
        for (int i = 0; i < 4; i++)
        {
            float curl = point && i == 0 ? 0 : Mathf.LerpUnclamped(17 + 5 * i, 84, turn); // unter 0 ganz gestreckt
            Matrix4x4 joint = palm * Matrix4x4.Translate(new Vector3(.41f - .1f * (1 - grown), .155f - .103f * i, 0)) * Matrix4x4.Scale(Vector3.one * grown);
            for (int k = 0; k < 3; k++)
            {
                joint *= Matrix4x4.Rotate(Quaternion.Euler(0, k == 0 ? curl * .9f : curl, 0));
                BotPiece("armFinger", joint);
                joint *= Matrix4x4.Translate(new Vector3(.15f, 0, 0));
            }
        }
        BotPiece(
            "armThumb",
            palm
                * Matrix4x4.TRS(
                    Vector3.Lerp(new Vector3(.16f, .25f, -.02f), new Vector3(.27f, .21f, -.17f), across),
                    Quaternion.Slerp(Quaternion.Euler(0, 0, thumb), Quaternion.Euler(0, 0, -148), across),
                    Vector3.one * (grown * Lerp(1, cfg.thumbLong, Sat(raise)))
                )
        );
    }

    /// <summary>
    /// Der Roboter liegt bäuchlings auf dem Dach, der Kopf zeigt zum Bug und die Düsen am Rücken nach hinten. So dient er
    /// als zusätzliches Triebwerk.
    /// </summary>
    float DeckDepth => Mathf.Clamp(cfg.deckInset - cfg.deckHeight - cfg.botLieHigh, .25f, .82f);
    float DeckFront => Mathf.Clamp(cfg.botLieFront, -.24f, .24f);
    float DeckTilt => Mathf.Clamp(cfg.botLieTilt, -3, 5);
    float FlightFitAmount => characterEditorOpen && launchTime >= 0
        ? 1 - LaunchPart(FlightDoom - .45f, FlightDoom + .13f) : 0;

    // Vor dem Schuss stemmt sich der Roboter aus der Mulde und fängt ihn mit dem Rücken ab.
    float ShieldRise => characterEditorOpen && launchTime>=0
        ? .72f*LaunchPart(FlightDoom-GuardLead,FlightDoom-.48f)
            *(1-LaunchPart(FlightDoom,FlightDoom+.38f)) : 0;

    Matrix4x4 BotOnShip(Matrix4x4 ship) =>
        ship
        * Matrix4x4.TRS(
            BotDock + new Vector3(0, BotBelly + ShieldRise + Lerp(cfg.botLieHigh, -DeckDepth, FlightFitAmount), Lerp(cfg.botLieFront, DeckFront, FlightFitAmount)),
            Quaternion.Euler(90 - Lerp(cfg.botLieTilt, DeckTilt, FlightFitAmount), 0, 0),
            Vector3.one
        )
        * Matrix4x4.Translate(Vector3.down * BotMiddle);

    /// <summary>Haltung im Liegen: Er hält sich vorne am Dach fest und schaut nach vorne.</summary>
    BotPose BotLying()
    {
        BotPose p = BotAtRest(0);
        p.left = new Vector3(-1.5f, 2.55f + BotRise, 1.05f);
        p.right = new Vector3(1.5f, 2.55f + BotRise, 1.05f);
        p.headTilt = -cfg.botLieHead * Mathf.Deg2Rad;
        p.dial = botDial;
        return p;
    }

    // Düsen an seinem Rücken, siehe shell() in Blender/hero_robot.py
    static readonly Vector3[] botJets = { new Vector3(-.42f, .06f, -1.36f), new Vector3(.42f, .06f, -1.36f) };

    /// <summary>Flammen aus den Düsen am Rücken des Roboters.</summary>
    void DrawBotJets(Matrix4x4 root, float thrust)
    {
        thrust *= cfg.botLieThrust;
        if (thrust <= .01f)
            return;
        foreach (Vector3 jet in botJets)
            DrawDrive(root.MultiplyPoint3x4(jet),root.MultiplyVector(Vector3.down),
                .21f,1.35f*thrust,Sat(thrust));
    }

    // Gleiche Silhouette an allen Düsen. Die Ringe atmen mit dem Schub.
    void DrawDrive(Vector3 at, Vector3 axis, float radius, float length, float light)
    {
        if (radius < .002f || length < .005f) return;
        axis.Normalize();
        Quaternion turn=Quaternion.FromToRotation(Vector3.forward,axis);
        FlightPiece("fluxCollar",at,turn,radius);
        float pulse=mild ? 0f : Sin(botClock*8);
        Vector3 start=at+axis*(.08f*radius);
        FlightPiece("fluxStream",Matrix4x4.TRS(start,
            turn*Quaternion.AngleAxis(mild ? 0f : botClock*65,Vector3.forward),
            new Vector3(radius,radius,length*(1+.045f*pulse))));
        if (light<=0) return;
        DrawGlow(start,3.8f*radius,.76f*light,new Color(.2f,.85f,1));
        DrawGlow(start+axis*(.29f*length),2.1f*radius,.55f*light,new Color(.58f,1,.95f));
    }

    // ---------------------------------------------------------------- Bruchlandung

    const float BotImpact = 3.55f; // Aufprall in der Absturzsequenz, siehe Sim

    // Trümmer: Modell, Ort am Roboter, Wurf, Drehung (Grad/s)
    static readonly (string id, Vector3 at, Vector3 speed, Vector3 spin)[] botScrap =
    {
        ("botShell", new Vector3(0, .3f, 0), new Vector3(-1.4f, 4.6f, 1.2f), new Vector3(110, 40, 80)),
        ("botDoor", new Vector3(0, 2, 0), new Vector3(.8f, 7, 1), new Vector3(200, 30, 70)),
        ("botUpper", new Vector3(-1.4f, 1.84f, 0), new Vector3(-7, 6, 1), new Vector3(30, 310, 160)),
        ("botDoor", new Vector3(.5f, .4f, .8f), new Vector3(6.2f, 6.5f, -1.8f), new Vector3(380, 120, 60)),
        ("botDoor", new Vector3(-.5f, .4f, .8f), new Vector3(-4.6f, 7.4f, -3), new Vector3(-300, 200, 90)),
        ("botPelvis", new Vector3(0, -.3f, 0), new Vector3(-3, 3.6f, 3), new Vector3(90, 200, 30)),
        ("botLeg", new Vector3(.5f, -.4f, 0), new Vector3(4.4f, 5, 2.4f), new Vector3(420, 0, 160)),
        ("botLeg", new Vector3(-.5f, -.4f, 0), new Vector3(-6, 5.6f, .8f), new Vector3(-360, 60, 210)),
        ("botDial", new Vector3(1.6f, .42f, 1), new Vector3(3.4f, 9.2f, 2.2f), new Vector3(260, 90, 480)),
        ("armFore", new Vector3(-1.8f, 1.2f, 0), new Vector3(5.2f, 8.2f, -3.6f), new Vector3(120, 420, 80)),
    };

    // Die Arme umfassen die Seiten der Kapsel. Die Bauchklappe liegt am Deck.
    void ProtectCabin(ref BotPose p, float weight, float time, float recoil)
    {
        float brace=Smooth01(Sat((time-BotImpact+1.55f)/1.15f));
        float close=brace*.24f;
        float h=BotShoulder.y*BotStretch-.47f-close;
        Vector3 grip=new Vector3(1.22f-close,h,1.04f+.13f*brace);
        p.left=Vector3.Lerp(p.left,new Vector3(-grip.x,grip.y,grip.z),weight);
        p.right=Vector3.Lerp(p.right,grip,weight);
        p.leftAim*=1-weight;
        p.rightAim*=1-weight;
        p.rightCurl=Lerp(p.rightCurl,1,weight);
        p.headTurn=Lerp(p.headTurn,0,weight);
        p.headTilt=Lerp(p.headTilt,-.38f+.52f*brace+.24f*recoil,weight);
        p.blink=Max(p.blink,weight*Max(recoil,Smooth01(Sat((time-BotImpact+.45f)/.3f))));
        p.leg*=1-weight;
        p.fear=false;
    }

    BotPose LandingGuard(float time)
    {
        BotPose pose=BotLying();
        ProtectCabin(ref pose,1,time,0);
        return pose;
    }

    void DrawCrashBot(Matrix4x4 ship)
    {
        Matrix4x4 root = BotOnShip(ship);
        float q = sceneTime - BotImpact;
        if (q < 0)
        {
            BotPose p = BotLying();
            BotFallsLimp(ref p, 1);
            // Der Fahrtwind rüttelt nur an den schlaffen Gliedern
            if (!mild)
            {
                p.left.y += .07f * Sin(sceneTime * 11);
                p.right.y += .07f * Sin(sceneTime * 13 + 1);
            }
            DrawCapsuleBot(root, p);
            DrawArmSmoke(root, p, sceneTime + 10, 1);
            return;
        }
        // Die beiden bleibenden Teile sind unabhängig von der Dauer der Trümmer sichtbar.
        if (terminal!=null)
        {
            Matrix4x4 previous=parent;
            DrawLostArm(root,q);
            Matrix4x4 frame=LostHeadPose(root,q);
            DrawTerminalBody(frame);
            if (q>=cfg.botHeadTime)
            {
                if (holoMaterials==null) InitializeTerminal();
                DrawHologram(frame,Dist(terminal.x-cx,terminal.z-cz));
            }
            parent=previous;
        }

        float u = Sat(q / Max(.1f, cfg.botScrapTime));
        if (u >= 1) return;
        DrawBlast(root.MultiplyPoint3x4(Vector3.up), q, cfg.burstPower, 42, true);
        float scale = 1 - Smooth01(Sat((u - .65f) / .35f));
        for (int i = 0; i < Whole(cfg.burstParts); i++)
        {
            var (id, spot, speed, spin) = botScrap[i % botScrap.Length];
            Vector3 at = root.MultiplyPoint3x4(spot);
            float travel = cfg.botScrapThrow * u;
            at += Quaternion.Euler(0, 137 * (i / botScrap.Length), 0) * speed * travel;
            at.y += (4 * u + 145 * u * u * u) * Max(.2f, cfg.botScrapThrow);
            float turn = mild ? .1f : cfg.burstSpin;
            BotPiece(id, Matrix4x4.TRS(at, root.rotation * Quaternion.Euler(spin * (q * turn)), Vector3.one * scale));
            Obj("ember", at.x, at.y - .35f, at.z, q * 5, .12f * scale);
        }
    }

    /// <summary>
    /// Der Kopf reißt beim Aufprall ab, überschlägt sich und schwebt am Ende genau dort, wo das Speicherterminal steht.
    /// Das Terminal zeigt nach -z, der Kopf nach +z, deshalb beginnt der Flug um 180 Grad gedreht.
    /// </summary>
    Matrix4x4 LostHeadPose(Matrix4x4 root, float q)
    {
        float k = Sat(q / Max(.1f, cfg.botHeadTime));
        Matrix4x4 rest = TerminalPose();
        if (k >= 1)
            return rest;
        Matrix4x4 from = BotHeadPose(root, LandingGuard(BotImpact));
        float soft = Smooth01(k),
            turns = mild ? 0 : 360 * soft; // eine ganze Umdrehung, sie endet ohne Sprung
        Vector3 at =
            Vector3.Lerp(from.GetColumn(3), rest.GetColumn(3), k) + Vector3.up * (4 * cfg.botHeadHigh * k * (1 - k));
        return Matrix4x4.TRS(
            at,
            Quaternion.Slerp(from.rotation * Quaternion.Euler(0, 180, 0), rest.rotation, soft)
                * Quaternion.Euler(turns, 0, turns),
            Vector3.one * Lerp(BotHead, cfg.termSize, soft)
        );
    }

    /// <summary>Der verbrannte rechte Arm wirbelt durch die Luft und fällt genau dorthin, wo er im Spiel liegt.</summary>
    Matrix4x4 LostArmPose(Matrix4x4 root, float q)
    {
        float k = Sat(q / Max(.1f, cfg.botArmTime)),
            after = q - cfg.botArmTime,
            hop = after > 0 && after < .32f ? .16f * Sin(after / .32f * 3.141593f) : 0;
        BotPose pose = BotLying();
        BotFallsLimp(ref pose,1);
        if (!mild) pose.right.y += .07f * Sin(BotImpact * 13 + 1);
        var joint = BotArmJoint(1,pose.right,pose);
        Vector3 from = root.MultiplyPoint3x4(joint.elbow);
        Matrix4x4 rest = ArmPose();
        Vector3 at = Vector3.Lerp(from, rest.GetColumn(3), k) + Vector3.up * (4 * cfg.botArmHigh * k * (1 - k) + hop);
        if (k>=1 && hop==0) return rest;
        float turns = (mild ? 0 : 720) * (1 - k);
        Quaternion start = root.rotation * AlongX((joint.dir * joint.span + joint.shoulder - joint.elbow).normalized,
            new Vector3(1,.25f,.2f));
        Quaternion bend = Quaternion.Slerp(start,rest.rotation,Smooth01(k));
        return Matrix4x4.TRS(at, bend * Quaternion.Euler(turns * .5f, turns, 0), Vector3.one * Lerp(BotArm,cfg.armSize,Smooth01(k)));
    }

    void DrawLostArm(Matrix4x4 root, float q)
    {
        Matrix4x4 arm = LostArmPose(root, q);
        DrawArmBody(arm, 0, 0);
        // Der Knopf hält seinen Abstand über der Fassung, nach dem Aufwachen zeichnet ihn DrawRobotArm
        float size = Max(.1f, arm.lossyScale.x);
        BotPiece(
            "armKey",
            arm
                * Matrix4x4.TRS(
                    new Vector3(ArmKeyAt, (KeyTop - ArmAxis) / size, 0),
                    Quaternion.identity,
                    Vector3.one * (cfg.keyWide / size)
                )
        );
    }
}
