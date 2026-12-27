using UnityEngine;

// Schild aus einer lebenden, umgedrehten Schildkröte. Sie hängt am linken Arm und bewegt ständig Kopf und Beine. Mit der
// Taste für den Kamerazoom hält die Figur sie nach vorne. An ihr haftet später der Magnet der Elster, siehe
// Story/Fernlicht.MagpieMagnet.cs. Regler: Debug-Seite "Troll / Shield".
public sealed partial class Fernlicht
{
    const int MagnetNone = 0,
        MagnetPlain = 1, // haftet am Schild
        MagnetTuned = 2; // vom Erfinder umgebaut, zieht die Teile an

    bool shieldOwned;
    bool shieldDropped;
    Vector3 shieldDrop;
    Vector3 shieldFrom;
    float shieldDropClock;
    float shieldUp; // 0 = am Arm, 1 = nach vorne gerichtet
    float shieldJolt; // Rückstoß nach einem Treffer, klingt von 1 auf 0 ab
    int magnetState;
    Vector3 shieldAt; // Mitte des Schilds im letzten Bild
    Matrix4x4 shieldMatrix = Matrix4x4.identity;

    bool ShieldReady => shieldOwned && !Stowing("shield") && !RodWorn && !characterEditorOpen;

    /// <summary>Der Schild ist ausgerichtet und zeigt zum Punkt from.</summary>
    bool ShieldFaces(Vector3 from) =>
        ShieldReady
        && shieldUp > .55f
        && Abs(Delta(Atan2(from.x - x, from.z - z) - dir)) < cfg.shieldArc;

    /// <summary>Lässt den Schild neben dem umgefallenen Troll liegen.</summary>
    void DropShield()
    {
        if (shieldOwned || shieldDropped)
            return;
        shieldDropped = true;
        Vector3 side = Rotation(trollDir, 0, 0) * new Vector3(-1.5f * cfg.trollSize, 0, .7f);
        shieldFrom = trollAt + side * .5f + Vector3.up * 1.4f;
        Resolve(trollAt.x + side.x, trollAt.y, trollAt.z + side.z, .5f, 1, false);
        shieldDrop = new Vector3(solvedX, H(solvedX, solvedZ), solvedZ);
        if (RealmEdge(shieldDrop.x, shieldDrop.z) > -2.6f)
        {
            // Zu nah am Graben oder am Rand der Insel: zur Feuerstelle hin
            Vector3 camp = CampAt - trollAt;
            camp.y = 0;
            shieldDrop = trollAt + camp.normalized * 2;
            shieldDrop.y = H(shieldDrop.x, shieldDrop.z);
        }
        shieldDropClock = clock;
        Sound("reward", .4f);
        Remark("feedback.shieldFalls", 3.4f);
    }

    void TakeShield()
    {
        StartStow("shield", shieldDrop + Vector3.up * cfg.lootHeight);
        shieldDropped = false;
        shieldOwned = true;
        Sound("take", .7f);
        Sound("turtleSqueak", .7f * cfg.turtleVolume);
        Feedback(Txt("feedback.shield"), 4.4f, true);
        Burst(shieldDrop.x, shieldDrop.y + .5f, shieldDrop.z, "kitGlowSpark", 14, .08f);
    }

    void TickShield(float dt)
    {
        bool front =
            ShieldReady
            && (story == StoryDeflect || aim && !Carried && !Visiting && !Swimming && !Flinging);
        if (front && shieldUp <= 0)
            Sound("turtleSqueak", .25f * cfg.turtleVolume);
        shieldUp = Mathf.MoveTowards(shieldUp, front ? 1 : 0, dt / Max(.05f, cfg.shieldRaise));
        shieldJolt = Max(0, shieldJolt - dt * 2.2f);
    }

    /// <summary>Der linke Arm hält den Schild vor den Körper.</summary>
    void PoseShield()
    {
        if (!ShieldReady || shieldUp <= 0 && !shieldOwned)
            return;
        float raised = Curve(shieldUp),
            carried = Fallen || Carried || Swimming || Visiting ? 0 : .55f * (1 - raised);
        // Getragen: leicht angewinkelt, damit die Schildkröte nicht am Bein scheuert
        arms[0].spread.Aim(.34f, carried);
        arms[0].elbow.Aim(-.85f, carried);
        if (raised <= 0)
            return;
        arms[0].swing.Aim(-.95f + .25f * shieldJolt, raised);
        arms[0].elbow.Aim(-1.05f, raised);
        arms[0].spread.Aim(-.3f, raised);
        torsoTwist.Aim(.12f, .6f * raised);
        torsoLean.Aim(.1f - .3f * shieldJolt, .7f * raised);
    }

    /// <summary>Schild am linken Arm. hand gilt im Raum des Oberkörpers.</summary>
    void DrawShieldOnArm(Vector3 hand)
    {
        if (!ShieldReady)
            return;
        Matrix4x4 torso = parent;
        float raised = Curve(shieldUp),
            size = cfg.shieldSize;
        Vector3 at = Vector3.Lerp(
                hand + new Vector3(-.13f, .13f, .02f),
                hand + new Vector3(.05f, .06f, .17f - .1f * shieldJolt),
                raised
            ),
            away = Vector3.Slerp(new Vector3(-1, .05f, .15f), new Vector3(.04f, 0, 1), raised);
        // Ausgerichtet steht er senkrecht, auch wenn sich die Figur vorbeugt
        Vector3 front = torso.MultiplyVector(away).normalized,
            up = Vector3.Slerp(torso.MultiplyVector(Vector3.up), Vector3.up, raised);
        shieldMatrix = Matrix4x4.TRS(
            torso.MultiplyPoint3x4(at),
            Quaternion.LookRotation(front, up),
            Vector3.one * size
        );
        shieldAt = shieldMatrix.GetColumn(3);
        DrawTurtle(shieldMatrix, 1 + .8f * raised);
        DrawMagnetOnShield();
        parent = torso;
    }

    /// <summary>Die lebende Schildkröte. lively beschleunigt ihr Strampeln.</summary>
    void DrawTurtle(Matrix4x4 at, float lively)
    {
        Matrix4x4 before = parent;
        float t = clock * cfg.turtleKick * (.7f + .5f * lively);
        parent = at;
        Put("turtShell", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        // Der Kopf streckt sich, schaut sich um und zuckt zurück
        float peek = .5f + .5f * Sin(t * .9f),
            shy = Curve(Sat(Sin(t * .37f) * 5 - 3.6f));
        parent =
            at
            * Matrix4x4.TRS(
                new Vector3(0, .4f + .05f * peek - .16f * shy, .03f),
                Quaternion.Euler(8 * Sin(t * 1.7f), 0, 26 * Sin(t * 1.1f))
                    * Quaternion.Euler(0, 24 * Sin(t * .7f), 0),
                Vector3.one
            );
        Put("turtHead", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
        {
            float phase = t * 4.6f + s * .9f + end * 1.7f;
            parent =
                at
                * Matrix4x4.Scale(new Vector3(s, 1, 1))
                * Matrix4x4.TRS(
                    new Vector3(.31f, .23f * end, .01f),
                    Quaternion.Euler(0, 22 * Sin(phase * .8f), 24 * end + 30 * Sin(phase)),
                    Vector3.one
                );
            Put("turtLeg", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        parent =
            at
            * Matrix4x4.TRS(
                new Vector3(0, -.42f, 0),
                Quaternion.Euler(0, 0, 30 * Sin(t * 5.3f)),
                Vector3.one
            );
        Put("turtTail", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = before;
    }

    /// <summary>Lage des Magneten auf dem Panzer, relativ zum Schild.</summary>
    static readonly Matrix4x4 MagnetSeat = Matrix4x4.TRS(
        new Vector3(0, -.03f, .285f),
        Quaternion.Euler(-10, 0, 0),
        Vector3.one * 1.05f
    );

    void DrawMagnetOnShield()
    {
        if (magnetState == MagnetNone)
            return;
        Matrix4x4 seat = shieldMatrix * MagnetSeat;
        DrawMagnet(seat, magnetState == MagnetTuned);
        DrawStuckParts(seat);
        if (magnetState == MagnetTuned && shieldUp > .5f)
            DrawMagnetField(seat);
    }

    void DrawMagnet(Matrix4x4 at, bool tuned)
    {
        parent = at;
        Put("magHorse", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (!tuned)
            return;
        Put("magCoil", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Kraftlinien: Ringe laufen auf den Magneten zu.</summary>
    void DrawMagnetField(Matrix4x4 seat)
    {
        Vector3 middle = seat.MultiplyPoint3x4(new Vector3(0, .2f, 0)),
            front = shieldMatrix.MultiplyVector(Vector3.forward).normalized;
        for (int i = 0; i < 4; i++)
        {
            float t = Mathf.Repeat(clock * .8f + i * .25f, 1);
            parent = Matrix4x4.TRS(
                middle + front * (2.6f * (1 - t)),
                Quaternion.LookRotation(front) * Quaternion.Euler(90, 0, 0),
                Vector3.one * ((.2f + 1.1f * (1 - t)) * Sin(t * 3.1415927f))
            );
            Put("kitGlowWave", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        DrawGlow(middle, 1.1f + .2f * Sin(clock * 9), .5f, new Color(1, .35f, .3f));
    }
}
