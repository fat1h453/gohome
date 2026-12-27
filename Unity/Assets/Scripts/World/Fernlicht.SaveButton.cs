using UnityEngine;

// Speicherknopf: ein weiches Kissen auf einem Trichter, das über dem Unterarm eines abgerissenen Roboterarms vor dem
// Terminal schwebt und nach oben zeigt. Er liegt zu hoch zum Hinaufgehen. Wer mit den Füßen darauf landet, speichert und
// wird auf den Boden zurückgeworfen, danach hebt der Arm kurz den Daumen. Gezeichnet in Rendering/Fernlicht.RobotArm.cs.
public sealed partial class Fernlicht
{
    const float ArmKeyAt = .55f, // der Knopf sitzt auf dieser Stelle des Unterarms, Maße wie in Blender
        ArmTop = .335f, // Oberkante der Fassung über der Armachse
        KeyDepth = .46f; // Höhe des Trichters bei Breite 1
    const float PressSeconds = .75f; // der Knopf federt ein und schwingt aus

    Thing keyHull, // Hindernisse in solids: Knopf und Arm
        armHull;
    BoxCollider keyBody, // ihre Kollisionskörper
        armBody;
    bool keyFling; // die Figur fliegt gerade vom Knopf zurück
    float keyFlingPace; // Tempo des Rückstoßes (m/s)
    float keyFlingAngle; // Richtung des Rückstoßes
    Vector3? landingPlace; // dort steht die Figur nach dem Rückstoß, das merkt sich der Spielstand

    /// <summary>Höhe der Knopfoberseite über dem Boden. Immer mit einem normalen Sprung erreichbar, nie zu Fuß.</summary>
    float KeyTop =>
        Mathf.Clamp(cfg.keyTop, .3f, Max(.32f, Sq(cfg.jumpForce) / (2 * cfg.gravity) - .12f));

    /// <summary>Mitte des Knopfs am Boden vor dem Terminal, side zeigt entlang des Arms.</summary>
    Vector3 KeySpot(float side = 0)
    {
        float ca = Cos(terminal.a),
            sa = Sin(terminal.a),
            along = cfg.keySide + side;
        return new Vector3(
            terminal.x + ca * along - sa * cfg.keyGap,
            terminal.y,
            terminal.z - sa * along - ca * cfg.keyGap
        );
    }

    /// <summary>Höhe der Armachse über dem Boden: so tief, dass der Knopf darüber noch schwebt.</summary>
    float ArmAxis =>
        Max(
            .27f * cfg.armSize,
            KeyTop - KeyDepth * cfg.keyWide - cfg.keyHover - ArmTop * cfg.armSize
        );

    Vector4 KeySettings() =>
        new Vector4(
            cfg.keySide + 10 * cfg.keyGap,
            KeyTop,
            cfg.keyWide + 10 * cfg.keyHover,
            cfg.armSize
        );

    /// <summary>Legt die Hindernisse an. Läuft in Layout nach dem Terminal.</summary>
    void PlaceKey()
    {
        Box("terminal", 0, 0, 0, 1, 1, 1, 0);
        keyHull = solids[solids.Count - 1];
        Box("terminal", 0, 0, 0, 1, 1, 1, 0);
        armHull = solids[solids.Count - 1];
        keyBody = armBody = null;
    }

    void MoveKey()
    {
        float half = .46f * cfg.keyWide,
            top = terminal.y + KeyTop;
        FitHull(keyHull, keyBody, KeySpot(), half, half, top - KeyDepth * cfg.keyWide, top);
        // Der Arm reicht von der abgerissenen Schulter bis zu den Fingern
        float size = cfg.armSize;
        FitHull(
            armHull,
            armBody,
            KeySpot((.2f - ArmKeyAt) * size),
            1.4f * size,
            .36f * size,
            terminal.y - .1f,
            terminal.y + ArmAxis + .26f * size
        );
    }

    /// <summary>Rückt ein Hindernis samt Kollisionskörper an seinen Platz, gedreht wie das Terminal.</summary>
    void FitHull(
        Thing o,
        BoxCollider body,
        Vector3 at,
        float halfX,
        float halfZ,
        float low,
        float top
    )
    {
        if (o == null)
            return;
        MoveSolid(o, at.x, at.z);
        o.y = low;
        o.top = top;
        o.a = terminal.a;
        o.ca = Cos(o.a);
        o.sa = Sin(o.a);
        o.rx = halfX;
        o.rz = halfZ;
        o.r = Dist(halfX, halfZ);
        gridStale = true;
        if (!body)
            return;
        body.transform.SetPositionAndRotation(
            new Vector3(o.x, (low + top) * .5f, o.z),
            Quaternion.Euler(0, o.a * Mathf.Rad2Deg, 0)
        );
        body.size = new Vector3(2 * halfX, top - low, 2 * halfZ);
    }

    /// <summary>Die Figur ist auf der Höhe floor aufgekommen. War es der Knopf, speichert er und wirft sie zurück.</summary>
    bool LandsOnKey(float floor)
    {
        if (keyHull == null || state != StatePlaying || Abs(floor - keyHull.top) > .02f)
            return false;
        float reach = .304f + .02f,
            ax = (x - keyHull.x) * keyHull.ca - (z - keyHull.z) * keyHull.sa,
            az = (x - keyHull.x) * keyHull.sa + (z - keyHull.z) * keyHull.ca;
        if (Abs(ax) > keyHull.rx + reach || Abs(az) > keyHull.rz + reach)
            return false;
        PressSaveKey();
        return true;
    }

    /// <summary>Speichert die Spielsession. Nur von hier aus, wenn die Figur auf dem Knopf landet.</summary>
    void PressSaveKey()
    {
        // Zurück geht es vom Terminal weg. Prallt die Figur sofort wieder auf, versperrt etwas den Weg: dann zur Seite
        keyFlingAngle = terminalSaved < 1.4f ? keyFlingAngle + 1.9f : terminal.a + 3.141593f;
        float rise = cfg.keyThrowUp,
            air = (rise + Sqrt(rise * rise + 2 * cfg.gravity * KeyTop)) / Max(1, cfg.gravity),
            far = cfg.keyThrow * air;
        float a = x + Sin(keyFlingAngle) * far,
            c = z + Cos(keyFlingAngle) * far;
        landingPlace = new Vector3(a, H(a, c), c);
        ResetBoost();
        SaveSession();
        landingPlace = null;
        v = rise;
        grounded = false;
        keyFling = true;
        keyFlingPace = cfg.keyThrow;
        terminalSaved = 0;
        thumbDropped = false;
        holoShown = -1; // die Anzeige sofort neu schreiben
        shake = Max(shake, .08f);
        landing.speed += 1.4f;
        SoundAt("keySpring", 1.1f * cfg.termVolume, keyHull.x, keyHull.top, keyHull.z);
        SoundAt("termSave", .9f * cfg.termVolume, keyHull.x, keyHull.top, keyHull.z);
        SparkBurst(6);
        Feedback(Txt("terminal.done"), 2.2f, false, true);
        speaker = 0;
    }

    /// <summary>Während des Rückstoßes lenkt die Figur nicht. Aufgerufen aus Travel vor dem Bewegen.</summary>
    void KeyFlight()
    {
        if (!keyFling)
            return;
        if (grounded)
        {
            keyFling = false;
            u = w = 0;
            return;
        }
        u = Sin(keyFlingAngle) * keyFlingPace;
        w = Cos(keyFlingAngle) * keyFlingPace;
    }

    /// <summary>Wie weit der Knopf eingedrückt ist: 1 ganz unten, unter 0 schnellt er über seine Ruhelage hinaus.</summary>
    float KeyPress()
    {
        float t = terminalSaved / PressSeconds;
        return t >= 1 ? 0 : Mathf.Exp(-4.2f * t) * Mathf.Cos(t * 17) * (1 - t);
    }

    /// <summary>Lage des schwebenden Knopfs, Ursprung in der Mitte seiner Oberseite.</summary>
    Matrix4x4 KeyPose()
    {
        float t = clock * cfg.termSpeed,
            sway = cfg.keySway,
            press = KeyPress();
        Vector3 at = KeySpot();
        at.y += KeyTop + sway * Sin(t * 1.61f + .7f) - press * .55f * KeyDepth * cfg.keyWide;
        return Matrix4x4.TRS(
            at,
            Rotation(
                terminal.a + .12f * Sin(t * .5f),
                1.4f * sway * Sin(t * 1.27f + 1),
                1.4f * sway * Sin(t * 1.03f + 2)
            ),
            new Vector3(1 + .16f * press, 1 - .55f * press, 1 + .16f * press) * cfg.keyWide
        );
    }
}
