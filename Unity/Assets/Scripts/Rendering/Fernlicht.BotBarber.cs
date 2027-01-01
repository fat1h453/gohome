using UnityEngine;

// Friseur im Figureneditor: Bei einem neuen Frisurstil wird eine Hand zur Schere und die andere zum Kamm. Beim Bart sprüht
// eine Hand Rasierschaum, die andere ist erst Trimmer und dann Rasiermesser. Die neue Frisur erscheint mitten in der
// Bewegung. Außerdem der Laufschritt des Roboters bei der Fahrt zur Porträtansicht und die Bartfarben.
// Modelle: Blender/hero_robot.py. Regler: Debug-Seite Robot Barber.
public sealed partial class Fernlicht
{
    const int BarberHair = 0,
        BarberBeard = 1;

    // Maße in Handkoordinaten, siehe die Werkzeuge in Blender/hero_robot.py
    static readonly Vector3 ScissorJoint = new Vector3(.6f, 0, 0), // Drehpunkt der Scherenblätter
        ScissorTip = new Vector3(.85f, 0, 0),
        CombTip = new Vector3(.66f, 0, -.255f),
        TrimmerTip = new Vector3(1.01f, 0, 0),
        RazorTip = new Vector3(.65f, 0, -.13f),
        FoamTip = new Vector3(.665f, .365f, 0),
        GripIndexJoint = new Vector3(.4f, .155f, -.03f), // Grundgelenk des Zeigefingers an der Dose
        GripIndexAxis = Vector3.right;

    float barberTime = 99; // Sekunden seit der Wahl, groß = keine Friseurbewegung
    int barberKind;
    int barberOldHair; // Frisur vor der Wahl, bis zum Wechsel sichtbar
    bool barberOldBeard;
    int barberOldTone;
    int barberOldStyle; // Barttyp vor der Wahl
    Color barberOldColor; // Bartfarbe vor der Wahl
    int barberSnips; // schon gespielte Schnitte
    MaterialPropertyBlock beardBlock;

    float BarberLength => Max(.4f, cfg.barberTime);
    bool Barbering => characterEditorOpen && barberTime < BarberLength;
    bool BarberOld => Barbering && barberTime < BarberLength * cfg.barberSwap;

    int ShownHair => BarberOld && barberKind == BarberHair ? barberOldHair : characterHairStyle;
    bool ShownBeard => BarberOld && barberKind == BarberBeard ? barberOldBeard : Bearded;

    int ShownBeardStyle => BarberOld && barberKind == BarberBeard && barberOldBeard ? barberOldStyle : characterBeardStyle;

    /// <summary>Gewählte Bartfarbe, ohne eigene Wahl die Haarfarbe.</summary>
    int BeardTone => characterBeardTone < 0 ? characterHairTone : characterBeardTone;

    int ShownBeardTone => BarberOld && barberKind == BarberBeard && barberOldBeard ? barberOldTone : BeardTone;

    /// <summary>Bartfarbe, die das Modell gerade zeigt.</summary>
    Color ShownBeardColor =>
        BarberOld && barberKind == BarberBeard && barberOldBeard ? barberOldColor : ShownColor(PaintBeard, BeardColor);

    /// <summary>Färbt den Bart unabhängig vom Haar.</summary>
    MaterialPropertyBlock BeardBlock()
    {
        beardBlock ??= new MaterialPropertyBlock();
        beardBlock.SetColor("_HairTint", ShownBeardColor);
        return beardBlock;
    }

    /// <summary>Merkt sich den alten Stand und beginnt die Friseurbewegung.</summary>
    void StartBarber(int kind, int oldHair, bool oldBeard, int oldTone)
    {
        if (!characterEditorOpen || launchTime >= 0)
            return;
        barberKind = kind;
        barberOldHair = oldHair;
        barberOldBeard = oldBeard;
        barberOldTone = oldTone;
        barberTime = 0;
        barberSnips = barberCombs = barberShaves = 0;
        trimmerNext = 0;
        paintTime = 99;
        punchTime = -1;
        BotSound("botMorph", cfg.barberGain);
    }

    /// <summary>Uhr und Klänge der Friseurbewegung, einmal je Bild.</summary>
    void TickBarber(float dt)
    {
        if (!Barbering)
            return;
        barberTime += dt;
        TickBarberSound();
    }

    float BarberAmount()
    {
        if (BarberPreview)
            return 1;
        if (!Barbering)
            return 0;
        return Smooth01(Sat(barberTime / .16f)) * (1 - Smooth01(Sat((barberTime - (BarberLength - .18f)) / .18f)));
    }

    // Werkzeug für die erste und zweite Hälfte der Rasur
    bool BarberPreview => debugOpen && characterEditorOpen && launchTime < 0 && cfg.groomPreview >= .5f;
    bool BarberSecondHalf => BarberPreview ? cfg.groomPreview > 2.5f : barberTime > BarberLength * cfg.barberSwap;

    /// <summary>Führt beide Hände an den Kopf. Die Wirkspitze jedes Werkzeugs landet genau am Ziel.</summary>
    void BarberPose(Matrix4x4 root, ref BotPose p)
    {
        float amount = BarberAmount();
        if (amount <= 0)
            return;
        float t = BarberPreview ? botClock : barberTime;
        bool hair = BarberPreview ? cfg.groomPreview < 1.5f : barberKind == BarberHair;
        Vector3 front = root.MultiplyVector(Vector3.forward).normalized;
        Vector3 Local(Vector3 world) => root.inverse.MultiplyPoint3x4(world);
        Vector3 top = Local(SurfacePoint(editorHead, FaceModel(), front, cfg.barberTopLift)),
            chin = Local(SurfacePoint(editorHead, BeardModel(0), front, -.35f)) + Vector3.down * cfg.barberChinDrop;
        // Seite -1 ist links in der Kabine (x negativ), +1 rechts
        Vector3 leftSpot,
            rightSpot,
            leftDir,
            rightDir,
            leftTip,
            rightTip;
        if (hair)
        {
            float comb = Sin(t * 13) * cfg.barberStroke;
            p.toolLeft = "barberComb";
            p.toolRight = "barberShearBase";
            leftTip = CombTip;
            rightTip = ScissorTip;
            leftSpot = top + new Vector3(-cfg.barberWide, comb * .6f - .02f, .03f);
            rightSpot = top + new Vector3(cfg.barberWide * .6f + .05f * Sin(t * 9), .06f + .04f * Sin(t * 17), .04f);
            leftDir = new Vector3(.25f, -.15f, -1);
            rightDir = new Vector3(-.45f, -.2f, -1);
        }
        else
        {
            float stroke = Sin(t * 12) * cfg.barberStroke;
            p.toolLeft = "barberFoam";
            p.toolRight = BarberSecondHalf ? "barberRazor" : "barberTrimmer";
            leftTip = FoamTip;
            rightTip = BarberSecondHalf ? RazorTip : TrimmerTip;
            leftSpot = chin + new Vector3(-cfg.barberFoamGap, -.05f, cfg.barberFoamGap * .6f);
            rightSpot = chin + new Vector3(.07f, stroke, .03f);
            leftDir = new Vector3(.25f, .05f, -1);
            rightDir = new Vector3(-.45f, .05f, -1);
        }
        // Die y-Achse legt fest, wie das Werkzeug gerollt ist: Kamm und Messer zeigen dem Betrachter ihre flache Seite,
        // Zinken und Schneide nach unten
        Vector3 toCamera = Vector3.forward;
        Aim(-1, leftDir.normalized, hair ? -toCamera : Vector3.up, leftSpot, leftTip, ref p.left, ref p.leftTurn);
        Aim(
            1,
            rightDir.normalized,
            !hair && BarberSecondHalf ? -toCamera : Vector3.up,
            rightSpot,
            rightTip,
            ref p.right,
            ref p.rightTurn
        );
        p.leftAim = p.rightAim = p.elbowLeft = p.elbowRight = amount;
        p.headTilt = Lerp(p.headTilt, .25f, amount);
        p.headTurn *= 1 - amount;

        void Aim(int side, Vector3 dir, Vector3 roll, Vector3 spot, Vector3 tip, ref Vector3 wrist, ref Quaternion turn)
        {
            float angle = side < 0 ? (hair ? cfg.combYaw : cfg.foamYaw)
                : hair ? cfg.shearYaw : BarberSecondHalf ? cfg.razorYaw : cfg.trimmerYaw;
            dir = Quaternion.AngleAxis(side * angle, Vector3.up) * dir;
            turn = AlongX(dir, roll) * Quaternion.AngleAxis(side * cfg.groomRoll, Vector3.right);
            spot.x += side * cfg.groomSide;
            spot.z += .035f;
            Vector3 goal = spot - turn * (Vector3.Scale(tip, new Vector3(1, 1, -side)) * BotArm);
            wrist = ToolPath(side, wrist, goal, amount);
        }
    }

    /// <summary>Zeichnet das Werkzeug, das an die Stelle einer Hand tritt.</summary>
    void DrawBarberTool(string tool, Matrix4x4 hand)
    {
        // Erst vor der Tür ausfahren, bevor die Klingen zur Figur schwenken.
        hand *= Matrix4x4.Scale(Vector3.one * Smooth01(Sat(BarberAmount() * 2)));
        BotPiece(tool, hand);
        if (tool != "barberShearBase")
            return;
        float open = 1 + cfg.barberScissorOpen * Abs(Sin(barberTime * cfg.barberSnip * Mathf.PI));
        BotPiece("barberBladeA", hand * Matrix4x4.TRS(ScissorJoint, Quaternion.Euler(0, 0, open), Vector3.one));
        BotPiece("barberBladeB", hand * Matrix4x4.TRS(ScissorJoint, Quaternion.Euler(0, 0, -open), Vector3.one));
    }

    /// <summary>Rasierschaum: erst wächst er am Kinn, beim Rasieren verschwindet er wieder.</summary>
    void DrawBarberFoam(Matrix4x4 root)
    {
        if (!Barbering || barberKind != BarberBeard)
            return;
        float half = BarberLength * cfg.barberSwap,
            grow = Smooth01(Sat((barberTime - .12f) / Max(.05f, half - .12f))),
            wipe = Smooth01(Sat((barberTime - half) / Max(.05f, BarberLength - half - .18f)));
        string beard = BeardModel(0); // der Schaum bedeckt immer das ganze Kinn, auch vor einem Schnauzer
        Vector3 front = root.MultiplyVector(Vector3.forward).normalized;
        Vector3 right = root.MultiplyVector(Vector3.right).normalized;
        int count = Whole(cfg.barberFoamCount);
        for (int i = 0; i < count; i++)
        {
            float a = i / Max(1f, count - 1f); // von oben rechts nach unten links abgerasiert
            if (grow <= a * .7f || wipe > 1 - a * .9f)
                continue;
            Vector3 toward = (front + right * (1.6f * (Scatter(i) - .5f)) + Vector3.up * (.8f * (Scatter(i + 9) - .65f))).normalized;
            Vector3 at = SurfacePoint(editorHead, beard, toward, -.1f);
            BotPiece("barberPuff", Matrix4x4.TRS(at, Quaternion.Euler(0, 40 * i, 25 * i), Vector3.one * cfg.barberFoamSize));
        }
        if (barberTime > .1f && barberTime < half)
        {
            Vector3 chin = SurfacePoint(editorHead, beard, front, -.35f),
                from = leftHand.MultiplyPoint3x4(FoamTip);
            for (int i = 0; i < 5; i++)
            {
                float k = Mathf.Repeat(botClock * 4 + i * .2f, 1);
                DrawGlow(Vector3.Lerp(from, chin, k), .06f, .9f, Color.white);
            }
        }
    }

    // ---------------------------------------------------------------- Laufen zur Nahaufnahme

}
