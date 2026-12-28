using UnityEngine;

// Kapselroboter: Er trägt die Spielfigur im Figureneditor in seinem Bauch, schließt ihn beim Start, ruft über den Knopf
// am linken Unterarm das Flugzeug und fliegt auf dessen Rücken mit. Beim Aufprall zerbricht er, übrig bleibt nur der
// linke Arm, der spätere Speicherarm (Rendering/Fernlicht.RobotArm.cs). Ablauf: Story/Fernlicht.CapsuleLaunch.cs,
// Modelle: Tools/build_voyage.py, Unterarme und Hände aus Blender/build_saga_models.py.
public sealed partial class Fernlicht
{
    const float BotArm = .74f, // Größe der Arme, wie der Speicherarm in seiner Vorgabe
        BotSole = 1.03f, // Sohlen unter dem Kabinenboden
        BotCrown = 2.26f; // Hals über dem Kabinenboden
    static readonly Vector3 BotShoulder = new Vector3(1.42f, 1.66f, 0),
        BotDock = new Vector3(0, 1.4f, -1.5f), // Standplatz auf dem Rücken des Flugzeugs
        BotRestWrist = new Vector3(1.74f, .33f, .4f);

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
        public float leg; // Beine pendeln im All
        public float press; // Knopf eingedrückt
    }

    static BotPose BotAtRest(float open) =>
        new BotPose
        {
            door = open,
            left = Vector3.Scale(BotRestWrist, new Vector3(-1, 1, 1)),
            right = BotRestWrist,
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
        BotPiece("botShell", root);
        BotPiece("botPelvis", root);
        // Beide Türhälften schieben sich um den Rumpf zur Seite
        Matrix4x4 squash = Matrix4x4.Scale(new Vector3(1, 1, .92f)),
            back = Matrix4x4.Scale(new Vector3(1, 1, 1 / .92f));
        float slide = p.door * cfg.botGape;
        for (int s = -1; s <= 1; s += 2)
            BotPiece(
                "botDoor",
                root
                    * squash
                    * Matrix4x4.Rotate(Quaternion.Euler(0, s * slide, 0))
                    * back
                    * Matrix4x4.Scale(new Vector3(s, 1, 1))
            );
        for (int s = -1; s <= 1; s += 2)
            BotPiece(
                "botLeg",
                root
                    * Matrix4x4.TRS(
                        new Vector3(.48f * s, -.42f, 0),
                        Quaternion.Euler(5 * p.leg * s, 0, 2.5f * s * Abs(p.leg)),
                        Vector3.one
                    )
            );
        DrawBotHead(root, p);
        Matrix4x4 left = DrawBotArm(root, -1, p.left, p.leftUp, null);
        DrawBotArm(root, 1, p.right, 0, p.tap);
        // Der grüne Knopf schwebt wie später am Wrack über der Fassung des linken Unterarms
        float wide = cfg.keyWide / Max(.1f, cfg.armSize);
        Matrix4x4 key =
            left
            * Matrix4x4.TRS(
                new Vector3(ArmKeyAt, ArmTop + .03f + KeyDepth * wide * (1 - .4f * p.press), 0),
                Quaternion.identity,
                new Vector3(1, 1 - .4f * p.press, 1) * wide
            );
        BotPiece("armKey", key);
        return key.GetColumn(3);
    }

    void DrawBotHead(Matrix4x4 root, BotPose p)
    {
        Matrix4x4 head =
            root
            * Matrix4x4.TRS(new Vector3(0, BotCrown, 0), Rotation(p.headTurn, p.headTilt, 0), Vector3.one);
        BotPiece("botHead", head);
        BeginBright();
        for (int s = -1; s <= 1; s += 2)
            BotPiece(
                "botEye",
                head
                    * Matrix4x4.TRS(
                        new Vector3(.2f * s, .3f, .575f),
                        Quaternion.Euler(0, 9 * s, 0),
                        new Vector3(1, Max(.08f, 1 - p.blink), 1)
                    )
            );
        EndBright();
        if (cfg.botGlow > .01f && p.blink < .5f)
            for (int s = -1; s <= 1; s += 2)
                DrawGlow(
                    head.MultiplyPoint3x4(new Vector3(.2f * s, .3f, .66f)),
                    .62f,
                    .35f * cfg.botGlow,
                    new Color(1, .82f, .3f)
                );
    }

    /// <summary>Spitze der kurzen Antenne in der Welt.</summary>
    static Vector3 BotAntenna(Matrix4x4 root, BotPose p) =>
        (root * Matrix4x4.TRS(new Vector3(0, BotCrown, 0), Rotation(p.headTurn, p.headTilt, 0), Vector3.one))
            .MultiplyPoint3x4(new Vector3(.36f, 1, -.14f));

    /// <summary>Ein Arm mit gebeugtem Ellbogen. Mit tap fährt die Hand am Teleskop zu diesem Punkt. Liefert den Unterarm.</summary>
    Matrix4x4 DrawBotArm(Matrix4x4 root, int side, Vector3 wrist, float up, Vector3? tap)
    {
        const float upper = 1.05f * BotArm,
            fore = 1.25f * BotArm;
        Vector3 shoulder = new Vector3(side * BotShoulder.x, BotShoulder.y, BotShoulder.z),
            reach = wrist - shoulder;
        float span = Mathf.Clamp(reach.magnitude, .4f, upper + fore - .01f);
        Vector3 dir = reach.normalized;
        float along = (upper * upper + span * span - fore * fore) / (2 * span),
            away = Sqrt(Max(0, upper * upper - along * along));
        // Der Ellbogen weicht nach außen aus, weg vom Rumpf
        Vector3 pole = new Vector3(side, -.1f, -.25f);
        pole = (pole - dir * Vector3.Dot(pole, dir)).normalized;
        Vector3 elbow = shoulder + dir * along + pole * away;
        wrist = shoulder + dir * span;
        Vector3 size = Vector3.one * BotArm,
            forward = (wrist - elbow).normalized,
            top = Vector3.Slerp(new Vector3(side, .25f, .2f), new Vector3(-.25f * side, 1, .1f), up);
        Matrix4x4 lower = root * Matrix4x4.TRS(elbow, AlongX(forward, top), size);
        BotPiece("botUpper", root * Matrix4x4.TRS(elbow, AlongX((elbow - shoulder).normalized, Vector3.up), size));
        BotPiece("armFore", lower);

        // Die Handmodelle zeigen eine linke Hand, rechts werden sie gespiegelt
        var mirror = new Vector3(1, 1, -side) * BotArm;
        Matrix4x4 hand;
        if (tap == null)
            hand = root * Matrix4x4.TRS(wrist, AlongX(forward, Vector3.Slerp(Vector3.forward, Vector3.up, up)), mirror);
        else
        {
            Vector3 toward = tap.Value - wrist;
            float rod = Max(0, toward.magnitude - .86f * BotArm);
            Quaternion aimed = AlongX(toward.normalized, Vector3.up);
            Vector3 end = wrist + toward.normalized * rod;
            if (rod > .02f)
                BotPiece(
                    "armRod",
                    root * Matrix4x4.TRS(end, aimed * Quaternion.Euler(0, 0, -90), new Vector3(BotArm, rod, BotArm))
                );
            hand = root * Matrix4x4.TRS(end, aimed, mirror);
        }
        DrawArmHand(hand, tap == null ? .22f : 1, tap != null, tap == null ? -35 : 20);
        return lower;
    }

    /// <summary>Hand des Roboterarms. turn: 0 offen, 1 Faust. point streckt den Zeigefinger.</summary>
    void DrawArmHand(Matrix4x4 palm, float turn, bool point, float thumb)
    {
        BotPiece("armHand", palm);
        for (int i = 0; i < 4; i++)
        {
            float curl = point && i == 0 ? 0 : Lerp(17 + 5 * i, 84, turn);
            Matrix4x4 joint = palm * Matrix4x4.Translate(new Vector3(.41f, .155f - .103f * i, 0));
            for (int k = 0; k < 3; k++)
            {
                joint *= Matrix4x4.Rotate(Quaternion.Euler(0, k == 0 ? curl * .9f : curl, 0));
                BotPiece("armFinger", joint);
                joint *= Matrix4x4.Translate(new Vector3(.15f, 0, 0));
            }
        }
        BotPiece(
            "armThumb",
            palm * Matrix4x4.TRS(new Vector3(.16f, .25f, -.02f), Quaternion.Euler(0, 0, thumb), Vector3.one)
        );
    }

    /// <summary>Lage des Roboters auf dem Rücken des Flugzeugs.</summary>
    static Matrix4x4 BotOnShip(Matrix4x4 ship) => ship * Matrix4x4.Translate(BotDock + Vector3.up * BotSole);

    // ---------------------------------------------------------------- Bruchlandung

    const float BotImpact = 3.55f; // Aufprall in der Absturzsequenz, siehe Sim

    // Trümmer: Modell, Ort am Roboter, Wurf, Drehung (Grad/s)
    static readonly (string id, Vector3 at, Vector3 speed, Vector3 spin)[] botScrap =
    {
        ("botShell", new Vector3(0, .3f, 0), new Vector3(-1.4f, 4.6f, 1.2f), new Vector3(110, 40, 80)),
        ("botDoor", new Vector3(.5f, .4f, .8f), new Vector3(6.2f, 6.5f, -1.8f), new Vector3(380, 120, 60)),
        ("botDoor", new Vector3(-.5f, .4f, .8f), new Vector3(-4.6f, 7.4f, -3), new Vector3(-300, 200, 90)),
        ("botHead", new Vector3(0, 2.3f, 0), new Vector3(2.6f, 9, -2.6f), new Vector3(240, 170, 260)),
        ("botPelvis", new Vector3(0, -.3f, 0), new Vector3(-3, 3.6f, 3), new Vector3(90, 200, 30)),
        ("botLeg", new Vector3(.5f, -.4f, 0), new Vector3(4.4f, 5, 2.4f), new Vector3(420, 0, 160)),
        ("botLeg", new Vector3(-.5f, -.4f, 0), new Vector3(-6, 5.6f, .8f), new Vector3(-360, 60, 210)),
        ("botUpper", new Vector3(1.4f, 1.6f, 0), new Vector3(7, 7.2f, 1), new Vector3(0, 340, 300)),
        ("armFore", new Vector3(1.8f, 1, 0), new Vector3(5.2f, 8.2f, -3.6f), new Vector3(120, 420, 80)),
    };

    /// <summary>Der Roboter in der Absturzsequenz: erst rudernd auf dem Flugzeug, dann in Stücken. ship: Lage des Flugzeugs.</summary>
    void DrawCrashBot(Matrix4x4 ship)
    {
        Matrix4x4 root = BotOnShip(ship);
        float q = sceneTime - BotImpact;
        if (q < 0)
        {
            BotPose p = BotAtRest(0);
            float flail = sceneTime * (mild ? 4 : 9);
            p.left = new Vector3(-1.9f, 2.5f + .3f * Sin(flail), .5f * Cos(flail));
            p.right = new Vector3(1.9f, 2.5f - .3f * Sin(flail + .8f), .5f * Sin(flail));
            p.headTurn = .5f * Sin(flail * .6f);
            p.leg = Sin(flail * .5f);
            DrawCapsuleBot(root, p);
            return;
        }
        // Alles außer dem linken Arm verglüht
        float left = 1 - Smooth01(Sat((q - cfg.botScrapTime * .5f) / Max(.05f, cfg.botScrapTime * .5f)));
        if (left > .01f)
            foreach (var (id, spot, speed, spin) in botScrap)
            {
                Vector3 at =
                    root.MultiplyPoint3x4(spot) + q * cfg.botScrapThrow * speed + Vector3.down * (6.2f * q * q);
                at.y = Max(at.y, H(at.x, at.z) + .25f * left);
                BotPiece(
                    id,
                    Matrix4x4.TRS(at, root.rotation * Quaternion.Euler(spin * Min(q, 1.1f)), Vector3.one * left)
                );
                Obj("ember", at.x, at.y + .3f, at.z, q * 5, .16f * (1 - left) * Sat(left * 4) + .05f * left);
            }
        DrawLostArm(root, q);
    }

    /// <summary>Der abgerissene linke Arm wirbelt durch die Luft und fällt genau dorthin, wo er im Spiel liegt.</summary>
    Matrix4x4 LostArmPose(Matrix4x4 root, float q)
    {
        float k = Sat(q / Max(.1f, cfg.botArmTime)),
            after = q - cfg.botArmTime,
            hop = after > 0 && after < .32f ? .16f * Sin(after / .32f * 3.141593f) : 0;
        Vector3 from = root.MultiplyPoint3x4(new Vector3(-BotShoulder.x, 1.4f, .3f));
        Matrix4x4 rest = ArmPose();
        Vector3 at = Vector3.Lerp(from, rest.GetColumn(3), k) + Vector3.up * (4 * cfg.botArmHigh * k * (1 - k) + hop);
        float turns = (mild ? 180 : 720) * (1 - k);
        return Matrix4x4.TRS(at, rest.rotation * Quaternion.Euler(turns * .5f, turns, 0), Vector3.one * cfg.armSize);
    }

    void DrawLostArm(Matrix4x4 root, float q)
    {
        Matrix4x4 arm = LostArmPose(root, q);
        DrawArmBody(arm, 0, 0);
        // Der Knopf hält seinen Abstand über der Fassung, nach dem Aufwachen zeichnet ihn DrawRobotArm
        float size = Max(.1f, cfg.armSize);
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
