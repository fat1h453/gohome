using UnityEngine;

// Zeichnet den abgerissenen Roboterarm mit dem Speicherknopf. Nach dem Speichern fährt die Hand am Handgelenk hoch und
// zeigt den Daumen, nach ein paar Sekunden fällt sie kraftlos herunter. Modelle: Blender/build_saga_models.py.
public sealed partial class Fernlicht
{
    const float HandDelay = .3f, // Pause zwischen Landung und Handbewegung (s)
        HandRise = .55f,
        HandFall = .38f;
    MaterialPropertyBlock thumbBlock; // Eigenlicht der Hand, siehe ThumbGlow
    bool thumbDropped = true; // das Aufschlagen der Hand war schon zu hören

    /// <summary>Stellung der Hand: 0 liegt schlaff, 1 zeigt den Daumen. Nach dem Fallen prallt sie einmal leicht ab.</summary>
    float HandUp()
    {
        float t = terminalSaved - HandDelay;
        if (t <= 0)
            return 0;
        if (t < HandRise)
        {
            float k = t / HandRise;
            return 1 + 2.4f * (k - 1) * (k - 1) * (k - 1) + 1.4f * (k - 1) * (k - 1); // schießt kurz über das Ziel hinaus
        }
        t -= HandRise + cfg.thumbTime;
        if (t <= 0)
            return 1;
        if (t < HandFall)
            return 1 - Sq(t / HandFall);
        float bounce = (t - HandFall) / .3f;
        return bounce < 1 ? .14f * Sin(bounce * 3.141593f) : 0;
    }

    /// <summary>
    /// Eigenlicht der Hand, solange sie den Daumen zeigt: gelb, auch bei Tag und im Schatten. lit = 0 zeichnet sie wie
    /// immer.
    /// </summary>
    MaterialPropertyBlock ThumbGlow(float lit)
    {
        if (lit <= .004f)
            return null;
        thumbBlock ??= new MaterialPropertyBlock();
        Color tint = Color.HSVToRGB(Mathf.Repeat(cfg.thumbGlowHue / 360, 1), .9f, 1);
        thumbBlock.SetFloat("_Fill", 1.1f * lit);
        thumbBlock.SetColor("_CharacterTint", Color.Lerp(Color.white, tint, Sat(lit * 1.4f)));
        return thumbBlock;
    }

    /// <summary>Geräusch, wenn die Hand wieder auf dem Boden aufschlägt.</summary>
    void TickRobotArm()
    {
        if (thumbDropped || terminalSaved < HandDelay + HandRise + cfg.thumbTime + HandFall)
            return;
        thumbDropped = true;
        Vector3 hand = KeySpot((1.5f - ArmKeyAt) * cfg.armSize);
        SoundAt("bootPress", .6f * cfg.termVolume, hand.x, hand.y, hand.z);
    }

    /// <summary>Ruhelage des Arms neben dem Wrack, Ursprung im Ellbogen.</summary>
    Matrix4x4 ArmPose() =>
        Matrix4x4.TRS(
            KeySpot(-ArmKeyAt * cfg.armSize) + Vector3.up * ArmAxis,
            Rotation(terminal.a, 0, 0),
            Vector3.one * cfg.armSize
        );

    void DrawRobotArm(float away)
    {
        float hand = HandUp(),
            shiver = (hand > .5f ? .006f : .002f) * Sin(clock * 31) * Sin(clock * 7.3f),
            pressed = Max(0, KeyPress()) * .05f; // die Landung drückt den Arm mit herunter
        Matrix4x4 arm = Matrix4x4.Translate(Vector3.down * pressed) * ArmPose();
        Matrix4x4 palm = DrawArmBody(arm, hand, shiver);
        float lit = Sat(hand * 1.6f - .6f) * cfg.thumbGlow;
        if (lit > .004f)
        {
            // Schein hinter der Hand, damit Finger und Daumen lesbar bleiben
            Vector3 middle = palm.MultiplyPoint3x4(new Vector3(.3f, .12f, 0));
            float breath = 1 + .08f * Sin(clock * 4);
            DrawGlow(
                middle + (middle - viewCamera.transform.position).normalized * .35f,
                1.9f * cfg.thumbGlowSize * cfg.armSize * breath,
                .75f * lit,
                Color.HSVToRGB(Mathf.Repeat(cfg.thumbGlowHue / 360, 1), .85f, 1)
            );
        }

        // Knopf: fester Körper mit grünem Schein, heller, wenn man ihn mit einem Sprung erreicht
        Matrix4x4 key = KeyPose();
        BotPiece("armKey", key);
        float glow = TerminalGlow(away) * cfg.keyBright;
        if (glow < .004f)
            return;
        float pulse = D(keyHull.x, keyHull.z) < 3 ? .2f + .14f * Sin(clock * 5) : 0,
            flash = Sat(1 - terminalSaved * 2.5f);
        Vector3 top = key.GetColumn(3),
            back = (top - viewCamera.transform.position).normalized * .3f;
        DrawGlow(
            top + back,
            cfg.keyWide * (2.2f + flash),
            glow * (.34f + pulse + .8f * flash),
            new Color(.18f, 1, .08f)
        );
        // Lichtschein zwischen Knopf und Fassung, er trägt den Knopf
        DrawHolo(
            HoloGlow,
            holoQuad,
            Matrix4x4.TRS(
                arm.MultiplyPoint3x4(new Vector3(ArmKeyAt, ArmTop + .01f, 0)),
                Quaternion.Euler(90, 0, 0),
                Vector3.one * (1.5f * cfg.armSize)
            ),
            glow * (.6f + .5f * flash),
            new Color(.25f, 1, .35f)
        );
    }

    /// <summary>
    /// Der abgerissene Arm samt Hand. arm liegt im Ellbogen, hand ist die Stellung der Hand (siehe HandUp). Liefert die
    /// Lage der Handfläche. Auch der Kapselroboter verliert ihn so, siehe DrawLostArm.
    /// </summary>
    Matrix4x4 DrawArmBody(Matrix4x4 arm, float hand, float shiver)
    {
        // Der Oberarm hängt etwas nach hinten, als wäre er so liegen geblieben
        BotPiece("armUpper", arm * Matrix4x4.Rotate(Quaternion.Euler(0, 9, -2 + shiver * 80)));
        BotPiece("armFore", arm * Matrix4x4.Rotate(Quaternion.Euler(shiver * 60, 0, shiver * 40)));

        // Hand: liegt mit der Innenfläche nach unten, oben zeigt der Daumen in den Himmel
        float turn = Sat(hand),
            lift = .62f * Max(0, hand);
        Vector3 wrist = new Vector3(1.25f + .05f * turn, lift + shiver, 0);
        Matrix4x4 palm =
            arm
            * Matrix4x4.TRS(
                wrist,
                Quaternion.Euler(0, 0, Lerp(-13, 3 * Sin(clock * 9) * Sat(hand * 2 - 1), turn))
                    * Quaternion.Euler(Lerp(-82, -6, turn), 0, 0),
                Vector3.one
            );
        if (lift > .02f)
            BotPiece("armRod", arm * Matrix4x4.TRS(wrist, Quaternion.identity, new Vector3(1, lift, 1)));
        forcedGlow = ThumbGlow(Sat(hand * 1.6f - .6f) * cfg.thumbGlow);
        // Der Daumen löst sich früh von den Fingern und steht dann senkrecht über der Faust
        DrawArmHand(palm, turn, false, Lerp(-62, cfg.thumbAngle, Curve(turn)), 1, Sat(hand * 3));
        forcedGlow = null;
        return palm;
    }
}
