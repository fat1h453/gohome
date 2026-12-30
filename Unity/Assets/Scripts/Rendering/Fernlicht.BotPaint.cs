using UnityEngine;

// Farbwahl im Figureneditor: Der Roboter sprüht wie ein Graffitisprüher. In der linken Faust stecken bis zu drei Dosen
// in Rot, Grün und Blau, nur die Kanäle, die die gewählte Farbe braucht. Alle sprühen gleichzeitig auf denselben Punkt,
// die Stärke entspricht dem Kanalwert, zusammen ergibt das additiv die Farbe. Der Zielpunkt kommt aus den Maßen des
// gezeichneten Modells (Haare: Frisur, Bart: Kinn, Rückenteil: Rückengerät, Schuhe). Fürs Rückengerät dreht die Plattform
// die Figur so, dass der Rücken zur Dose zeigt, danach zurück. Die Haut wird lackiert, siehe Fernlicht.BotBrush.cs.
// Regler: Debug-Seiten Robot Spray und Color Mix.
public sealed partial class Fernlicht
{
    const int PaintBody = 0; // Hautfarbe
    const int PaintHair = 1; // Haarfarbe
    const int PaintPack = 2; // Farbe des Rückenteils
    const int PaintBeard = 3; // Bartfarbe
    const int PaintShoes = 4; // Farbe der Schuhe

    const float CanScale = 1.6f; // Welt-Maßstab der Dose
    static readonly Vector3 CanNozzle = new Vector3(0, .374f, .06f); // Düse in der Dose, siehe Blender/hero_robot.py
    static readonly Vector3 CanInHand = new Vector3(.31f, -.11f, -.245f); // Griffmitte der Dose in der Faust

    float paintTime = 9; // Sekunden seit dem letzten Farbwechsel
    Color paintTint = Color.white;
    int paintPart;
    MaterialPropertyBlock paintBlock;
    Color canTint = Color.white; // Farbe des nächsten eingefärbten Teils (Dose, Eimer, Borsten)
    Matrix4x4 leftHand; // Handmatrix des linken Arms im letzten Bild, an ihr hängt die Dose
    Vector3 paintTarget; // Zielpunkt in Kabinenkoordinaten
    float paintTurnBack; // Drehung der Figur vor dem Sprühen
    int paintTurning; // 0 nichts, 1 dreht zum Sprühen, 2 dreht zurück

    // Lage von Kopf und Rückengerät der Figur im Editor, aus dem letzten Bild
    Matrix4x4 editorHead = Matrix4x4.identity,
        editorPack = Matrix4x4.identity;

    /// <summary>Startet die Farbdose für einen Teil der Figur. Im Figureneditor, nicht während des Starts.</summary>
    void PaintBot(int part, Color tint)
    {
        if (!characterEditorOpen || launchTime >= 0)
            return;
        if (paintTurning == 0)
            paintTurnBack = turnAngle;
        paintTurning = 1;
        barberTime = 99;
        paintPart = part;
        paintTint = paintFrom = tint; // wer von einer anderen Farbe her mischt, setzt paintFrom danach
        paintTime = sprayNext = 0;
        if (portrait)
        {
            // In der Nahaufnahme schwenkt der Blick zu den Schuhen und für alles andere wieder hinauf
            if (part == PaintShoes)
                scopeView = cfg.spyLow;
            else if (scopeView < cfg.spyFace - .5f)
                scopeView = cfg.spyFace;
        }
        BotSound("botServo", .5f);
        brushBeat = 0;
        if (part != PaintBody)
            BotSound("editShake", cfg.spraySound);
    }

    bool Brushing => paintPart == PaintBody;

    static Color Primary(int channel) => channel == 0 ? Color.red : channel == 1 ? Color.green : Color.blue;

    readonly int[] mixChannels = new int[3];
    readonly float[] mixAmounts = new float[3];

    /// <summary>Die benötigten Kanäle der Farbe: nur sie bekommen eine Dose oder einen Eimer. Liefert ihre Anzahl.</summary>
    int MixChannels(Color color)
    {
        Color32 c = color;
        int count = 0;
        for (int i = 0; i < 3; i++)
        {
            int value = i == 0 ? c.r : i == 1 ? c.g : c.b;
            if (value <= 1)
                continue;
            mixChannels[count] = i;
            mixAmounts[count++] = value / 255f;
        }
        return count;
    }

    float PaintLength => Max(.6f, Brushing ? cfg.brushTime : cfg.botPaintTime);

    /// <summary>Wie weit der Arm zur Dose geholt ist, 0 bis 1 und wieder zurück.</summary>
    float PaintAmount()
    {
        if (paintTime < 0 || paintTime >= PaintLength)
            return 0;
        float fade = Max(.02f, cfg.paintFadeTime);
        return Smooth01(Sat(paintTime / fade)) * (1 - Smooth01(Sat((paintTime - (PaintLength - fade)) / fade)));
    }

    /// <summary>Nach dem Holen sprüht die Dose, zwischen den Anfahrten.</summary>
    bool Spraying => !Brushing && paintTime >= cfg.paintFadeTime && paintTime < PaintLength - cfg.paintFadeTime;

    /// <summary>Färbung von Dose, Eimerinhalt und Borsten über den Charakter-Tint des Materials.</summary>
    MaterialPropertyBlock PaintBlock()
    {
        paintBlock ??= new MaterialPropertyBlock();
        paintBlock.SetColor("_CharacterTint", canTint);
        paintBlock.SetColor("_PackTint", Color.white); // sonst färbte die Rucksackfarbe des Materials mit
        return paintBlock;
    }

    /// <summary>Richtung vom Ziel zur Dose in Kabinenkoordinaten: schräg von vorne links.</summary>
    Vector3 SprayFrom => Quaternion.Euler(0, -cfg.botSprayAngle, 0) * Vector3.forward;

    /// <summary>Dreht die Plattform zum Sprühen und zurück, einmal je Bild.</summary>
    void TickPaintTurn(float dt)
    {
        if (paintTurning == 0)
            return;
        // Wer selbst dreht, behält seine Drehung
        if (turning || Abs(padLook.x) > .2f || Held(KeyCode.LeftArrow) + Held(KeyCode.RightArrow) > 0 || launchTime >= 0)
        {
            paintTurning = 0;
            return;
        }
        if (paintTurning == 1 && paintTime >= PaintLength - .2f)
            paintTurning = 2;
        float goal = paintTurnBack;
        if (paintTurning == 1)
        {
            // Gesicht, Haare und Bart zeigen nach vorne, der Rücken zur Dose
            Vector3 from = SprayFrom;
            goal = paintPart == PaintPack ? Mathf.Atan2(-from.x, -from.z) : 0;
        }
        float next = Mathf.LerpAngle(turnAngle * Mathf.Rad2Deg, goal * Mathf.Rad2Deg, Ease(cfg.botSprayTurn, dt)) * Mathf.Deg2Rad;
        turnAngle = Mathf.Repeat(next, 2 * Mathf.PI);
        if (paintTurning == 2 && Abs(Mathf.DeltaAngle(turnAngle * Mathf.Rad2Deg, goal * Mathf.Rad2Deg)) < .5f)
        {
            turnAngle = Mathf.Repeat(goal, 2 * Mathf.PI);
            paintTurning = 0;
        }
    }

    /// <summary>Punkt auf der Oberfläche des Teils, das gerade eingefärbt wird, in Kabinenkoordinaten.</summary>
    Vector3 PaintSpot(Matrix4x4 root)
    {
        Vector3 toCan = root.MultiplyVector(SprayFrom).normalized;
        Matrix4x4 pose = editorHead;
        string model;
        float lift;
        switch (paintPart)
        {
            case PaintHair:
                bool bald = characterHairStyle == 3;
                model = bald ? FaceModel() : "locks" + characterHairStyle + "0";
                lift = bald ? cfg.sprayLiftHair * 2 : cfg.sprayLiftHair;
                break;
            case PaintPack:
                pose = editorPack;
                model = HarnessModels[0];
                lift = cfg.sprayLiftPack;
                break;
            case PaintBeard:
                model = BeardModel(characterBeardStyle);
                lift = cfg.sprayLiftSkin;
                break;
            case PaintShoes:
                pose = editorShoe;
                model = FootModels[0];
                lift = cfg.sprayLiftShoes;
                break;
            default:
                model = FaceModel();
                lift = cfg.sprayLiftSkin;
                break;
        }
        return root.inverse.MultiplyPoint3x4(SurfacePoint(pose, model, toCan, lift));
    }

    /// <summary>Punkt an der Hülle eines Modells in Richtung toward, lift hebt oder senkt ihn.</summary>
    Vector3 SurfacePoint(Matrix4x4 pose, string model, Vector3 toward, float lift)
    {
        if (!meshes.TryGetValue(model, out Mesh mesh))
            return pose.GetColumn(3);
        Bounds b = mesh.bounds;
        Vector3 n = (pose.inverse.MultiplyVector(toward).normalized + Vector3.up * lift).normalized;
        return pose.MultiplyPoint3x4(b.center + Vector3.Scale(n, b.extents) * .92f);
    }

    /// <summary>Linker Arm mit der Dose: Die Düse steht kurz vor dem Ziel, die Dose aufrecht.</summary>
    void PaintPose(Matrix4x4 root, ref BotPose p)
    {
        float amount = PaintAmount();
        if (amount <= 0)
            return;
        if (Brushing)
        {
            BrushPose(root, amount, ref p);
            return;
        }
        Vector3 from = SprayFrom;
        paintTarget = PaintSpot(root);
        // Beim Sprühen wackelt das Handgelenk leicht und fährt das Ziel ab
        float wave = Spraying ? Sin(botClock * 11) * cfg.botSprayWiggle : 0;
        Quaternion can = Quaternion.LookRotation(-from, Vector3.up) * Quaternion.Euler(0, wave * 12, 0),
            hand = can * Quaternion.Euler(0, 180, 0);
        Vector3 nozzle = paintTarget + from * cfg.botSprayNear,
            grip = nozzle - can * (CanNozzle * CanScale) + can * (Vector3.up * (.16f * CanScale)),
            wrist = grip - hand * (CanInHand * BotArm),
            // Der Arm geht vor der Hülle herum, nicht durch sie hindurch
            way = new Vector3(-cfg.sprayWaySide, wrist.y, cfg.sprayWayFront);
        p.left = Vector3.Lerp(Vector3.Lerp(p.left, way, amount), Vector3.Lerp(way, wrist, amount), amount);
        p.leftTurn = hand;
        p.leftAim = amount;
        p.leftGrip = amount;
        p.elbowLeft = amount;
        p.headTurn = Lerp(p.headTurn, -cfg.sprayLook, amount);
        p.headTilt = Lerp(p.headTilt, cfg.sprayLook * .6f, amount);
    }

    /// <summary>Die Dosen in der Faust, Sprühköpfe, drückender Zeigefinger und Farbnebel.</summary>
    void DrawPaint(Matrix4x4 root)
    {
        if (PaintAmount() <= 0)
            return;
        if (Brushing)
        {
            DrawBrush(root);
            return;
        }
        float press = Spraying ? 1 : 0;
        Matrix4x4 fist =
            leftHand
            * Matrix4x4.TRS(CanInHand, Quaternion.Euler(0, 180, 0), Vector3.one * (CanScale / BotArm))
            * Matrix4x4.Translate(new Vector3(0, -.16f, 0));
        int cans = MixChannels(paintTint);
        Vector3 focus = root.MultiplyPoint3x4(paintTarget);
        for (int c = 0; c < cans; c++)
        {
            // Die Dosen stecken nebeneinander in der Faust und sind alle auf denselben Punkt gerichtet
            float aside = (c - (cans - 1) * .5f) * cfg.canSpread,
                yaw = -Mathf.Atan2(aside * CanScale, Max(.1f, cfg.botSprayNear)) * Mathf.Rad2Deg;
            Matrix4x4 can = fist * Matrix4x4.TRS(new Vector3(aside, 0, 0), Quaternion.Euler(0, yaw, 0), Vector3.one);
            Color tone = Primary(mixChannels[c]);
            canTint = tone;
            BotPiece("sprayCanBody", can);
            BotPiece("sprayCanCap", can);
            Matrix4x4 button = can * Matrix4x4.Translate(Vector3.down * (.012f * press));
            BotPiece("sprayCanHead", button);
            if (!Spraying)
                continue;
            Vector3 nozzle = button.MultiplyPoint3x4(CanNozzle),
                way = focus - nozzle,
                side = Vector3.Cross(way, Vector3.up).normalized,
                up = Vector3.Cross(side, way).normalized;
            float strength = mixAmounts[c];
            int dots = Mathf.Max(3, Whole(cfg.sprayMist * strength));
            for (int i = 0; i < dots; i++)
            {
                float k = Mathf.Repeat(botClock * 4 + i * .618f + c * .21f, 1),
                    turn = i * 2.4f + c,
                    wide = k * cfg.sprayMistWide * (.4f + .6f * Scatter(i));
                Vector3 spot = nozzle + way * k + (side * Cos(turn) + up * Sin(turn)) * wide;
                DrawGlow(spot, cfg.sprayMistSize * (.5f + k), (.6f + .8f * strength) * (1 - k * .4f), tone);
            }
        }
        // Der Zeigefinger drückt von oben auf den Sprühkopf, ohne Druck hebt er sich etwas
        BotPiece(
            "armGripIndex",
            leftHand
                * Matrix4x4.TRS(GripIndexJoint, Quaternion.AngleAxis(cfg.sprayFingerLift * (1 - press), GripIndexAxis), Vector3.one)
        );
        if (Spraying) // Wo sich die Strahlen treffen, entsteht die Mischfarbe
            DrawGlow(focus, cfg.sprayMistSize * 2.6f, .6f, Color.Lerp(paintFrom, paintTint, MixProgress));
    }
}
