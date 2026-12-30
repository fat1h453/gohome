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
    int barberSnips; // schon gespielte Schnitte
    MaterialPropertyBlock beardBlock;

    float BarberLength => Max(.4f, cfg.barberTime);
    bool Barbering => characterEditorOpen && barberTime < BarberLength;
    bool BarberOld => Barbering && barberTime < BarberLength * cfg.barberSwap;

    int ShownHair => BarberOld && barberKind == BarberHair ? barberOldHair : characterHairStyle;
    bool ShownBeard => BarberOld && barberKind == BarberBeard ? barberOldBeard : Bearded;

    /// <summary>Gewählte Bartfarbe, ohne eigene Wahl die Haarfarbe.</summary>
    int BeardTone => characterBeardTone < 0 ? characterHairTone : characterBeardTone;

    int ShownBeardTone => BarberOld && barberKind == BarberBeard && barberOldBeard ? barberOldTone : BeardTone;

    /// <summary>Färbt den Bart unabhängig vom Haar.</summary>
    MaterialPropertyBlock BeardBlock()
    {
        beardBlock ??= new MaterialPropertyBlock();
        beardBlock.SetColor("_HairTint", HairToneColors[Mathf.Clamp(ShownBeardTone, 0, HairToneColors.Length - 1)]);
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
        barberSnips = 0;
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
        int snips = Whole(barberTime * cfg.barberSnip);
        if (snips != barberSnips && barberTime > .15f && barberTime < BarberLength - .2f)
        {
            barberSnips = snips;
            Sound(barberKind == BarberHair ? "uiOk" : "drips", .35f * cfg.barberGain);
        }
    }

    float BarberAmount()
    {
        if (!Barbering)
            return 0;
        return Smooth01(Sat(barberTime / .16f)) * (1 - Smooth01(Sat((barberTime - (BarberLength - .18f)) / .18f)));
    }

    // Werkzeug für die erste und zweite Hälfte der Rasur
    bool BarberSecondHalf => barberTime > BarberLength * cfg.barberSwap;

    /// <summary>Führt beide Hände an den Kopf. Die Wirkspitze jedes Werkzeugs landet genau am Ziel.</summary>
    void BarberPose(Matrix4x4 root, ref BotPose p)
    {
        float amount = BarberAmount();
        if (amount <= 0)
            return;
        float t = barberTime;
        Vector3 front = root.MultiplyVector(Vector3.forward).normalized,
            right = root.MultiplyVector(Vector3.right).normalized;
        Vector3 Local(Vector3 world) => root.inverse.MultiplyPoint3x4(world);
        Vector3 top = Local(SurfacePoint(editorHead, FaceModel(), front, cfg.barberTopLift)),
            chin = Local(SurfacePoint(editorHead, characterGender == 0 ? "beardM" : "beardF", front, -.35f)) + Vector3.down * cfg.barberChinDrop;
        // Seite -1 ist links in der Kabine (x negativ), +1 rechts
        Vector3 leftSpot,
            rightSpot,
            leftDir,
            rightDir,
            leftTip,
            rightTip;
        if (barberKind == BarberHair)
        {
            float comb = Sin(t * 13) * cfg.barberStroke;
            p.toolLeft = "barberComb";
            p.toolRight = "barberShearBase";
            leftTip = CombTip;
            rightTip = ScissorTip;
            leftSpot = top + new Vector3(-cfg.barberWide, comb * .6f - .02f, .03f);
            rightSpot = top + new Vector3(cfg.barberWide * .6f + .05f * Sin(t * 9), .06f + .04f * Sin(t * 17), .04f);
            leftDir = new Vector3(.92f, -.15f, -.36f);
            rightDir = new Vector3(-.92f, -.2f, -.34f);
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
            leftDir = chin - (leftSpot + new Vector3(-.01f, .001f, .01f));
            rightDir = new Vector3(-.92f, .05f, -.38f);
        }
        // Die y-Achse legt fest, wie das Werkzeug gerollt ist: Kamm und Messer zeigen dem Betrachter ihre flache Seite,
        // Zinken und Schneide nach unten
        Vector3 toCamera = Vector3.forward;
        Aim(-1, leftDir.normalized, barberKind == BarberHair ? -toCamera : Vector3.up, leftSpot, leftTip, ref p.left, ref p.leftTurn);
        Aim(
            1,
            rightDir.normalized,
            barberKind == BarberBeard && BarberSecondHalf ? -toCamera : Vector3.up,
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
            turn = AlongX(dir, roll);
            Vector3 goal = spot - turn * (Vector3.Scale(tip, new Vector3(1, 1, -side)) * BotArm),
                way = new Vector3(side * -cfg.sprayWaySide, goal.y, cfg.sprayWayFront);
            wrist = Vector3.Lerp(Vector3.Lerp(wrist, way, amount), Vector3.Lerp(way, goal, amount), amount);
        }
    }

    /// <summary>Zeichnet das Werkzeug, das an die Stelle einer Hand tritt.</summary>
    void DrawBarberTool(string tool, Matrix4x4 hand)
    {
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
        string beard = characterGender == 0 ? "beardM" : "beardF";
        Vector3 front = root.MultiplyVector(Vector3.forward).normalized,
            right = root.MultiplyVector(Vector3.right).normalized;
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

    /// <summary>Gehzyklus: Beine, Arme und Kopf schwingen, solange der Roboter zur Kamera oder zurück läuft.</summary>
    void WalkPose(ref BotPose p)
    {
        if (botRun < .01f)
            return;
        float step = botClock * cfg.botRunPace,
            swing = Sin(step) * botRun;
        p.walk = botRun;
        p.walkStep = step;
        p.leg *= 1 - botRun;
        // Die Arme schwingen gegengleich zu den Beinen
        p.left += new Vector3(0, .12f * Abs(swing), -cfg.botRunArm * swing);
        p.right += new Vector3(0, .12f * Abs(swing), cfg.botRunArm * swing);
        p.headTilt += cfg.botRunHead * (Abs(swing) - .4f * botRun);
        p.headTurn = Lerp(p.headTurn, cfg.botRunHead * swing, botRun);
    }
}
