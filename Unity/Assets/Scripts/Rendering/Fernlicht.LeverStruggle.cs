using UnityEngine;

// Der Starthebel ist schwergängig. Der Roboter reißt ein paar Mal schnell daran und kommt nicht durch. Dann springt die
// Figur aus der Kabine, hängt sich mit dem Rücken zur Kamera mit beiden Armen an den Quergriff, und zusammen geht es.
// Danach landet sie wieder auf der Plattform, erst dann beginnt der Start. Alles hängt an einer Uhr seit dem Druck
// (leverPulled). Regler: Debug-Seite Robot Lever.
public sealed partial class Fernlicht
{
    float leverSeen; // Stand der Uhr im letzten Bild, für die Geräusche

    float LeverTries => Max(0, Mathf.Round(cfg.leverTries));
    float TriesFrom => Max(.05f, cfg.leverReach);
    float JumpFrom => TriesFrom + LeverTries * Max(.08f, cfg.leverTryTime) + cfg.leverRest;
    float HangFrom => JumpFrom + Max(.1f, cfg.leverJump);
    float PullFrom => HangFrom + cfg.leverStrain;
    float DropFrom => PullFrom + Max(.05f, cfg.leverTime) + cfg.leverHold;
    float LeverLength => DropFrom + Max(.1f, cfg.leverDrop);

    float LeverClock => leverPulled <= NotPulled ? 0 : (Time.unscaledTime - leverPulled) * Tempo(cfg.tempoLever);

    /// <summary>Die Szene läuft, solange gehört die Figur ihr: keine Wahl, kein Teleskop, kein Drehen.</summary>
    bool LeverBusy => leverWanted || leverPulled > NotPulled && !leverClicked;

    /// <summary>Weg des Hebels: 0 = oben, 1 = eingerastet. Er federt am Anschlag kurz nach.</summary>
    float LeverPart()
    {
        if (leverPulled <= NotPulled)
            return 0;
        float clock = LeverClock,
            way = cfg.leverTryWay;
        if (clock <= TriesFrom)
            return 0; // die Hand greift erst zu
        if (clock < TriesFrom + LeverTries * Max(.08f, cfg.leverTryTime))
        {
            float one = Mathf.Repeat((clock - TriesFrom) / Max(.08f, cfg.leverTryTime), 1);
            return way * Sin(Sat(one * 1.6f) * 3.1415927f); // Ruck und zurückfedern
        }
        if (clock <= HangFrom)
            return 0;
        float strain = 1.6f * way;
        if (clock < PullFrom)
            return strain * Smooth01(Sat((clock - HangFrom) / Max(.05f, cfg.leverStrain)));
        float t = (clock - PullFrom) / Max(.05f, cfg.leverTime);
        if (t < 1)
            return Lerp(strain, 1, t * t * (1.6f - .6f * t));
        float after = (t - 1) * cfg.leverTime;
        return mild ? 1 : 1 - .06f * Mathf.Exp(-after * 9) * Abs(Sin(after * 26));
    }

    /// <summary>Zittern unter Last, 0 ohne Belastung.</summary>
    Vector3 LeverShake()
    {
        float clock = LeverClock;
        bool loaded = clock > TriesFrom && clock < JumpFrom - cfg.leverRest || clock > HangFrom && clock < PullFrom;
        if (mild || !loaded)
            return Vector3.zero;
        return new Vector3(Sin(clock * 71), Sin(clock * 93 + 1), 0) * cfg.leverShake * .5f;
    }

    /// <summary>Uhr des Zugs, einmal je Bild aus TickCapsule.</summary>
    void TickLever()
    {
        if (leverWanted && scopeClock <= 0)
            PullLever();
        if (leverPulled <= NotPulled || leverClicked)
            return;
        float clock = LeverClock,
            before = leverSeen;
        leverSeen = clock;
        bool Passed(float mark) => before < mark && clock >= mark;
        for (int i = 0; i < LeverTries; i++)
            if (Passed(TriesFrom + i * Max(.08f, cfg.leverTryTime)))
                BotSound(botCreaks[i % botCreaks.Length], cfg.leverStrainVolume);
        if (Passed(JumpFrom - CrouchTime))
            landing.speed -= cfg.leverCrouch; // die Knie federn vor dem Sprung ein
        if (Passed(JumpFrom))
            Sound("jump", .6f * cfg.leverStrainVolume);
        if (Passed(DropFrom + cfg.leverDrop))
            landing.speed -= cfg.leverCrouch; // und bei der Landung
        if (Passed(HangFrom))
            BotSound("botServo", cfg.leverStrainVolume);
        if (Passed(PullFrom))
            BotSound("leverPull", cfg.leverVolume);
        if (Passed(PullFrom + cfg.leverTime))
            BotSound("magnetClang", .7f * cfg.leverVolume);
        if (clock >= LeverLength)
        {
            leverClicked = true;
            LaunchCapsule();
        }
    }

    void PullLever()
    {
        leverWanted = false;
        leverByHand = true;
        leverPulled = Time.unscaledTime;
        leverSeen = 0;
        ClosePicker();
        turning = false;
    }

    /// <summary>Die rechte Hand greift den Quergriff und bleibt daran, bis der Start beginnt.</summary>
    void PoseLever(ref BotPose p)
    {
        if (leverPulled <= NotPulled || !leverByHand)
            return;
        float clock = LeverClock,
            reach = Smooth01(Sat(clock / Max(.05f, cfg.leverReach)));
        if (launchTime >= 0)
            reach *= 1 - Smooth01(Sat(launchTime / .5f));
        if (reach <= 0)
            return;
        // Die Hand fasst von außen: Finger nach innen, Handfläche zur Brust
        Vector3 grip = (LeverSeat * LeverHinge(LeverAngle)).MultiplyPoint3x4(new Vector3(cfg.leverRobotGrip, LeverGrip, 0)),
            fingers = Vector3.left,
            palm = Vector3.back,
            wrist = grip - fingers * PalmReach - palm * PalmThick + LeverShake();
        p.right = Vector3.Lerp(p.right, wrist, reach) + Vector3.forward * (.5f * Sin(reach * 3.1415927f));
        p.rightTurn = Quaternion.LookRotation(palm, Vector3.Cross(palm, fingers));
        p.rightAim = reach;
        p.rightCurl = Lerp(p.rightCurl, .9f, Smooth01(Sat(reach * 2 - 1)));
        p.elbow = Max(p.elbow, .6f * reach);
        p.tool *= 1 - reach;
        if (launchTime < 0 && !mild && clock > TriesFrom && clock < PullFrom)
        {
            // Er strengt sich an: Kopf gesenkt, Augen schmal
            p.headTilt = Lerp(p.headTilt, .3f, reach);
            p.blink = Max(p.blink, .55f);
        }
    }

    /// <summary>0 = Figur steht auf der Plattform, 1 = sie hängt am Hebel.</summary>
    float HangPart
    {
        get
        {
            if (leverPulled <= NotPulled || leverClicked || !characterEditorOpen || launchTime >= 0)
                return 0;
            float clock = LeverClock;
            return clock < DropFrom
                ? Smooth01(Sat((clock - JumpFrom) / Max(.1f, cfg.leverJump)))
                : 1 - Smooth01(Sat((clock - DropFrom) / Max(.1f, cfg.leverDrop)));
        }
    }

    /// <summary>Neigung des Oberkörpers: kurzes Ducken vor dem Sprung, am Griff Hüfte vom Rumpf weg.</summary>
    float HangLean
    {
        get
        {
            if (leverPulled <= NotPulled || leverClicked || !characterEditorOpen || launchTime >= 0)
                return 0;
            float crouch = Sin(Sat((LeverClock - JumpFrom + CrouchTime) / (2 * CrouchTime)) * 3.1415927f);
            return cfg.leverHangLean * HangPart + .25f * crouch * (cfg.leverCrouch > 0 ? 1 : 0);
        }
    }

    const float CrouchTime = .16f;

    /// <summary>Stelle am Quergriff in der Welt, side: -1 linke, 1 rechte Hand der Figur.</summary>
    Vector3 HangGrip(Matrix4x4 root, int side) =>
        (root * LeverSeat * LeverHinge(LeverAngle)).MultiplyPoint3x4(
            // Die Figur schaut vom Betrachter weg, ihre rechte Seite ist die linke des Roboters
            new Vector3(cfg.leverHangX - side * .5f * cfg.leverHandsApart, LeverGrip, 0)
        );

    Vector3 hangLeft,
        hangRight; // Griffpunkte der Figur in der Welt

    /// <summary>Platz und Blickrichtung der Figur, während sie an den Hebel springt, hängt und zurückfällt.</summary>
    void HangPlace(Matrix4x4 root, ref Vector3 at, ref float face)
    {
        float part = HangPart;
        if (part <= 0)
            return;
        hangLeft = HangGrip(root, -1);
        hangRight = HangGrip(root, 1);
        Vector3 middle = (hangLeft + hangRight) * .5f,
            hung = new Vector3(middle.x, middle.y - cfg.leverHangDrop, middle.z - cfg.leverHangFront) + LeverShake(),
            from = at;
        // Erst aus der Kabine hinaus, dann vor dem Rumpf hoch. Zurück läuft derselbe Weg rückwärts
        float share = Mathf.Clamp(cfg.leverOutShare, .1f, .8f),
            outward = Smooth01(Sat(part / share)),
            rise = Smooth01(Sat((part - .6f * share) / (1 - .6f * share)));
        at = new Vector3(
            Mathf.Lerp(from.x, hung.x, rise),
            Mathf.Lerp(from.y, hung.y, rise) + cfg.leverJumpHigh * Sin(rise * 3.1415927f),
            Mathf.Lerp(from.z, hung.z, outward) - cfg.leverJumpOut * Sin(part * 3.1415927f) // zur Kamera ist -z
        );
        // Rücken zur Kamera: Er schaut in die Tiefe
        face = Mathf.LerpAngle(face * Mathf.Rad2Deg, 0, Sat(part * 1.6f)) * Mathf.Deg2Rad;
    }
}
