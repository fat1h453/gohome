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

    bool ShieldReady => !OnShell && courtScene==0 && shieldOwned && !Stowing("shield") && !RodWorn && !characterEditorOpen;

    // Angehobener Schild fängt den zusätzlichen Wüstenhitzeschaden ab, auch ohne Zielen (Auftrag 09).
    bool ShieldRaised => ShieldReady && shieldUp >= cfg.sprayRaise*.01f;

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

    // Blickrichtung wie bei der Schulterkamera. Die Simulation benötigt keine Renderdaten.
    Vector3 ShieldDirection
    {
        get
        {
            float tilt = Mathf.Clamp(pitch - .085f, -1.35f, 1.35f);
            return new Vector3(Sin(yaw) * Cos(tilt), -Sin(tilt), Cos(yaw) * Cos(tilt));
        }
    }

    bool MagnetCollects(Vector3 item)
    {
        if (state != StatePlaying || magnetState == MagnetNone || !ShieldReady
            || !aim || shieldUp < cfg.lootAim || StoryHolds || Visiting || Carried
            || Flinging || Swimming || craftAct == ActTune || cfg.lootRange <= 0)
            return false;
        Vector3 offset = item - new Vector3(x, y + 1.15f - crouch * .31f, z);
        Vector3 axis = ShieldDirection;
        float along = Vector3.Dot(offset, axis);
        if (along <= 0 || offset.sqrMagnitude > Sq(cfg.lootRange)
            || (offset - axis * along).sqrMagnitude > Sq(cfg.lootRadius))
            return false;
        Sound("magnetHum", cfg.lootHum);
        Burst(item.x, item.y, item.z, "kitGlowSpark", 7, .05f);
        return true;
    }

    void TickShield(float dt)
    {
        bool front =
            ShieldReady
            && (story == StoryDeflect || aim && !Carried && !Visiting && !Swimming && !Flinging);
        if (SprayOn) Cue(ExtraSound.SprayHiss,"drips",HeroPoint,true);
        if (front && shieldUp <= 0)
            Sound("turtleSqueak", .25f * cfg.turtleVolume);
        shieldUp = Mathf.MoveTowards(shieldUp, front ? 1 : 0, dt / Max(.05f, cfg.shieldRaise));
        shieldJolt = Max(0, shieldJolt - dt * 2.2f);
        blockTime += dt;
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
        if (!ShieldReady || Mounted) // auf dem Motorrad ragte er in den Motor
            return;
        Matrix4x4 torso = parent;
        float raised = Curve(shieldUp),
            size = cfg.shieldSize;
        // Der Griff hat seinen Ursprung in der Hand. Rückstoß bewegt den ganzen Arm.
        Vector3 grip = torso.MultiplyPoint3x4(hand);
        Vector3 side = torso.MultiplyVector(new Vector3(-1, .05f, .15f)).normalized;
        Vector3 front = Vector3.Slerp(side, ShieldDirection, raised);
        Vector3 up = Vector3.Slerp(torso.MultiplyVector(Vector3.up), Vector3.up, raised);
        Quaternion rotation = Quaternion.LookRotation(front, up);
        float depth = cfg.shieldGrip,
            caged = NetPart;
        if (caged > 0)
        {
            Matrix4x4 bed = NetTurtle(size);
            rotation = Quaternion.Slerp(rotation, bed.rotation, caged);
            front = rotation * Vector3.forward;
            grip = Vector3.Lerp(grip, (Vector3)bed.GetColumn(3) - front * depth, caged);
        }
        parent = Matrix4x4.TRS(grip, rotation, new Vector3(1, 1, depth / .14f));
        Put("shellHandle", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        shieldMatrix = Matrix4x4.TRS(grip + front * depth, rotation, Vector3.one * size);
        shieldAt = shieldMatrix.GetColumn(3);
        DrawTurtle(shieldMatrix, 1 + .8f * raised);
        DrawMagnetOnShield();
        DrawBlockFlash();
        parent = torso;
    }

    /// <summary>Die lebende Schildkröte. lively beschleunigt ihr Strampeln.</summary>
    void DrawTurtle(Matrix4x4 at, float lively)
    {
        Matrix4x4 before = parent;
        float t = clock * cfg.turtleKick * (.7f + .5f * lively);
        parent = at;
        renderingMetal = true; // der Panzer ist aus Metall, deshalb hält der Magnet daran
        Put("turtShell", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        renderingMetal = false;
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
        if (SprayOn)
        {
            Vector3 headPos = parent.MultiplyPoint3x4(Vector3.zero);
            // Der Kopf zeigt in die Wurfrichtung des Strahls, schräg nach oben zur Figur
            SprayArc(headPos, out Vector3 launch, out _);
            parent = Matrix4x4.TRS(headPos,
                Quaternion.FromToRotation(parent.MultiplyVector(Vector3.up),launch)*parent.rotation,
                parent.lossyScale);
            SprayWater(parent);
        }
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
        if (magnetState == MagnetNone || craftAct == ActTune && craftTime > .1f && craftTime < TuneSeconds - .8f)
            return;
        Matrix4x4 seat = shieldMatrix * MagnetSeat;
        DrawMagnet(seat, magnetState == MagnetTuned);
        DrawStuckParts(seat);
        if (shieldUp > .5f && (cfg.lootRange > 0 || magnetState == MagnetTuned))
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
