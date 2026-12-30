using UnityEngine;

// Hautfarbe im Figureneditor: Der Roboter lackiert, statt zu sprühen. Neben dem Gesicht schweben weiße Eimer, aus denen
// Rot, Grün oder Blau quillt, nur so viele, wie die Farbe Kanäle braucht. In der linken Faust stecken ebenso viele
// Pinsel, sie tauchen gleichzeitig ein und streichen dann schnell hin und her über das Gesicht. Die Haut nimmt dabei die
// neue Farbe an. Modelle: Blender/hero_robot.py. Regler: Debug-Seite Color Mix.
public sealed partial class Fernlicht
{
    const float BrushTip = .338f, // Griffmitte bis Borstenspitze, Maße wie die Dose
        TuftRoot = .222f, // Zwinge, dort beginnt das Büschel
        BucketTop = .27f, // Farbspiegel im Eimer
        BucketScale = .8f;

    const string SlapClip = "brushSlap";

    int brushBeat; // schon gespielte Klatscher

    float DipEnd => .3f + (PaintLength - .6f) * .3f; // eingetaucht
    float StrokeStart => DipEnd + (PaintLength - .6f) * .15f; // am Gesicht angekommen
    float StrokeEnd => Max(StrokeStart, PaintLength - .3f - Max(.05f, cfg.brushRetract)); // dann erst weg vom Gesicht
#if UNITY_EDITOR
    readonly System.Collections.Generic.List<(Vector3 grip, Vector3 tip)> brushShafts =
        new System.Collections.Generic.List<(Vector3, Vector3)>(); // Kabinenraum, für Prüfungen
    Matrix4x4 brushRoot; // Kabine dazu
#endif

    /// <summary>Größe von Pinsel und Eimer in Kabinenkoordinaten.</summary>
    float BrushScale => CanScale * cfg.brushSize;

    float BucketGap => .4f * cfg.brushSize;

    /// <summary>Platz von Eimer i im Kabinenraum: unter dem Gesicht, zur Pinselhand hin.</summary>
    Vector3 BucketSpot(int i) =>
        paintTarget
        + new Vector3(-cfg.bucketOut - i * BucketGap, -cfg.bucketDown + .03f * Sin(botClock * 2.4f + i * 2), cfg.bucketFront);

    /// <summary>Mitte der Borstenspitzen, Richtung der Pinsel und Richtung, in der sie nebeneinander stehen.</summary>
    void BrushPath(out Vector3 tip, out Vector3 along, out Vector3 across)
    {
        // Der Pinsel kommt steiler von der Seite als die Dose, so bleibt das Gesicht frei
        Vector3 from = Quaternion.Euler(0, -cfg.brushAngle, 0) * Vector3.forward;
        int count = MixChannels(paintTint);
        // Eintauchen: von oben in alle Eimer zugleich
        float dip = Sat((paintTime - .2f) / Max(.05f, DipEnd - .2f));
        Vector3 pot = BucketSpot(0) + Vector3.left * (BucketGap * (count - 1) * .5f);
        Vector3 inside = pot + Vector3.up * ((BucketTop * BucketScale - .07f) * BrushScale - .07f),
            bucketTip = inside + Vector3.up * (.3f * (1 - Sin(dip * 3.1415927f)));
        // Streichen: schnell hin und her, dabei etwas tiefer. Quer vor dem Gesicht, so taucht kein Pinsel in den Kopf
        float stroke = Sat((paintTime - StrokeStart) / Max(.05f, StrokeEnd - StrokeStart)),
            swing = cfg.brushSwing * (mild ? .5f : 1),
            strokes = mild ? 1 : cfg.brushStrokes;
        Vector3 faceTip =
            paintTarget
            + Vector3.right * (swing * Cos(stroke * 3.1415927f * strokes))
            + Vector3.up * (.12f - .24f * stroke)
            + Vector3.forward * cfg.brushClear;
        float go = Smooth01(Sat((paintTime - DipEnd) / Max(.05f, StrokeStart - DipEnd))),
            back = Smooth01(Sat((paintTime - StrokeEnd) / Max(.05f, cfg.brushRetract)));
        tip =
            Vector3.Lerp(bucketTip, faceTip, go)
            + (Vector3.up + Vector3.forward) * (.2f * Sin(go * 3.1415927f))
            // Zum Schluss gerade vom Gesicht weg, erst dann geht der Arm zurück
            + (from + Vector3.forward).normalized * (back * cfg.brushBack);
        along = Vector3.Slerp(Vector3.down, -from, go).normalized;
        across = Vector3.Slerp(Vector3.left, Vector3.up, go).normalized;
    }

    /// <summary>Linker Arm mit den Pinseln.</summary>
    void BrushPose(Matrix4x4 root, float amount, ref BotPose p)
    {
        paintTarget = PaintSpot(root);
        BrushPath(out Vector3 tip, out Vector3 along, out Vector3 across);
        Vector3 forward = Vector3.ProjectOnPlane(Vector3.Cross(across, along), along).normalized;
        Quaternion fist = Quaternion.LookRotation(forward, along),
            hand = fist * Quaternion.Euler(0, 180, 0);
        Vector3 grip = tip - along * (BrushTip * BrushScale * cfg.brushLength),
            wrist = grip - hand * (CanInHand * BotArm),
            way = new Vector3(-cfg.sprayWaySide, wrist.y, cfg.sprayWayFront); // vorne auf der eigenen Seite
        p.left = Vector3.Lerp(Vector3.Lerp(p.left, way, amount), Vector3.Lerp(way, wrist, amount), amount);
        p.leftTurn = hand;
        p.leftAim = amount;
        p.leftGrip = amount;
        p.elbowLeft = amount;
        p.headTurn = Lerp(p.headTurn, -cfg.sprayLook, amount);
        p.headTilt = Lerp(p.headTilt, cfg.sprayLook * .6f, amount);
    }

    /// <summary>Eimer, Pinsel in der Faust und Farbspritzer.</summary>
    void DrawBrush(Matrix4x4 root)
    {
        int count = MixChannels(paintTint);
        float shown = PaintAmount(),
            scale = BrushScale;
        for (int i = 0; i < count; i++)
        {
            Matrix4x4 pot =
                root
                * Matrix4x4.TRS(BucketSpot(i), Quaternion.identity, Vector3.one * (scale * BucketScale * shown));
            BotPiece("paintBucket", pot);
            canTint = Primary(mixChannels[i]);
            BotPiece("paintOver", pot);
        }

        BrushPath(out Vector3 tip, out Vector3 along, out Vector3 across);
        // Die Pinsel stecken fest in der Faust, beim Holen wachsen sie heraus und am Ende ziehen sie sich zurück. Erst
        // wenn der Arm fast da ist, zielen ihre Spitzen genau auf Eimer und Gesicht: Nie spannen sie quer durch den Körper
        float amount = PaintAmount(),
            grow = Smooth01(Sat((amount - .3f) / .55f)),
            aim = Sat((amount - .85f) / .15f);
        Vector3 grip = leftHand.MultiplyPoint3x4(CanInHand),
            axis = leftHand.MultiplyVector(Vector3.up).normalized,
            spread = leftHand.MultiplyVector(Vector3.left).normalized,
            wideway = root.MultiplyVector(across),
            middle = root.MultiplyPoint3x4(tip);
#if UNITY_EDITOR
        brushShafts.Clear();
        brushRoot = root;
#endif
        for (int i = 0; i < count && grow > .02f; i++)
        {
            float off = (i - (count - 1) * .5f) * BucketGap;
            Vector3 fixedEnd = grip + axis * (BrushTip * scale * cfg.brushLength) + spread * off,
                end = Vector3.Lerp(fixedEnd, middle + wideway * off, aim);
            Vector3 y = (end - grip).normalized,
                x = Vector3.ProjectOnPlane(Vector3.Lerp(spread, wideway, aim), y).normalized;
            float length = Min((end - grip).magnitude / (BrushTip * scale), cfg.brushLength * 1.3f) * grow;
#if UNITY_EDITOR
            Matrix4x4 cabin = root.inverse;
            brushShafts.Add((cabin.MultiplyPoint3x4(grip), cabin.MultiplyPoint3x4(grip + y * (length * BrushTip * scale))));
#endif
            var size = new Vector3(scale * 1.25f, scale * length, scale * 1.25f);
            Matrix4x4 brush = Matrix4x4.TRS(grip, Quaternion.LookRotation(Vector3.Cross(x, y), y), size);
            BotPiece("paintBrush", brush);
            canTint = Primary(mixChannels[i]);
            BotPiece("paintTuft", brush * Matrix4x4.Translate(new Vector3(0, TuftRoot, 0)));
        }
        // Der Zeigefinger bleibt abgespreizt, sonst steckte er in der Zwinge
        BotPiece(
            "armGripIndex",
            leftHand * Matrix4x4.TRS(GripIndexJoint, Quaternion.AngleAxis(70, GripIndexAxis), Vector3.one)
        );

        if (paintTime < StrokeStart || paintTime > StrokeEnd)
            return;
        // Spritzer in der Mischfarbe fliegen von den Borsten weg
        Color mix = Color.Lerp(paintFrom, paintTint, MixProgress);
        int drops = Whole(cfg.sprayMist * .5f);
        for (int i = 0; i < drops; i++)
        {
            float k = Mathf.Repeat(botClock * 3 + i * .618f, 1),
                angle = i * 2.4f;
            Vector3 spot =
                middle
                + root.MultiplyVector(new Vector3(Cos(angle), Sin(angle) - k, .2f)) * (k * .35f);
            DrawGlow(spot, cfg.sprayMistSize * (.9f - k * .5f), 1.1f * (1 - k), mix);
        }
    }

    /// <summary>Klatschen beim Eintauchen und an jeder Umkehr des Strichs.</summary>
    void TickBrushSound()
    {
        if (!Brushing || paintTime >= StrokeEnd)
            return;
        int beat =
            paintTime < DipEnd - .12f ? 0
            : paintTime < StrokeStart ? 1
            : 2 + Whole((paintTime - StrokeStart) / Max(.05f, StrokeEnd - StrokeStart) * cfg.brushStrokes);
        if (beat == brushBeat)
            return;
        brushBeat = beat;
        if (beat > 0)
            BotSound(SlapClip, cfg.brushVolume);
    }

    /// <summary>Erzeugt das nasse Klatschen des Pinsels im Speicher, es gibt dafür keine Klangdatei.</summary>
    void MakeBrushSounds()
    {
        const int rate = 22050;
        var noise = new System.Random(3011); // eigener Zufall, die Welt bleibt unberührt
        var slap = new float[(int)(rate * .11f)];
        float soft = 0;
        for (int i = 0; i < slap.Length; i++)
        {
            float t = i / (float)rate;
            soft += ((float)noise.NextDouble() * 2 - 1 - soft) * .28f;
            slap[i] =
                Mathf.Clamp((soft * 1.9f + .3f * Sin(t * 6.2831853f * 190)) * Mathf.Exp(-t * 38), -1, 1)
                * Sat(t * 700)
                * Sat((.11f - t) * 200);
        }
        AddClip(SlapClip, slap, rate);
    }
}
