using System.Collections.Generic;
using UnityEngine;

// Nach der Kopflandung richten sich Figur und Inuit auf, reiben sich den schmerzenden Kopf und sind dann frei. Die Haltung
// hängt nur von der Zeit ab, wie bei der Bergung davor. Danach folgt der Inuit der Figur auf ihrer eigenen Spur.
// Regler: Debug-Seiten "Yard Wake" und "Yard Play".
public sealed partial class Fernlicht
{
    /// <summary>Das Schlussbild ist die Aufstehszene, sonst die frühere Kamerafahrt.</summary>
    bool WakeScene => courtScene == FinalScene && cfg.yardOpen > .5f;

    /// <summary>Der Schreck ist vorbei: keine aufgerissenen Augen mehr.</summary>
    bool Waking => WakeScene && courtClock > .6f * cfg.wakeRest;

    float WakeSecondsAll => cfg.wakeRest + cfg.wakeRise + cfg.wakeRub;

    float WakeTime(int i) => courtClock - .35f * i;

    /// <summary>Fortschritt des Aufstehens von 0 (liegt) bis 1 (steht).</summary>
    float WakePart(int i) => !WakeScene ? 0 : Between(WakeTime(i), cfg.wakeRest, cfg.wakeRest + cfg.wakeRise);

    /// <summary>Anteil, mit dem die Hand auf dem Kopf liegt.</summary>
    float RubPart(int i)
    {
        if (!WakeScene)
            return 0;
        float up = cfg.wakeRest + cfg.wakeRise;
        return Smooth01(Between(WakeTime(i), up - .3f, up + .35f)) * (1 - Smooth01(Between(courtClock, WakeSecondsAll - .5f, WakeSecondsAll - .05f)));
    }

    // Verläufe über den Fortschritt: Neigung des Körpers in Grad (90 = Rücken am Boden), Oberschenkel und Unterschenkel
    static readonly float[] WakeLean = { 0, 90, .30f, 80, .62f, -24, 1, 0 },
        WakeThigh = { 0, -.07f, .28f, -1.3f, .62f, -1.95f, 1, -.07f },
        WakeShin = { 0, 0, .28f, .02f, .62f, .30f, 1, .1f }; // gegen die Senkrechte

    float WakeShinTurn(float k) =>
        Lerp(.12f, Track(WakeLean, k) * Mathf.Deg2Rad + Track(WakeShin, k), Sat(k * 5));

    static readonly Vector3 WakeHip = new Vector3(0, -.131f, 0); // Hüftgelenk unter der Körpermitte

    /// <summary>Sohle im Raum des Körpers.</summary>
    Vector3 WakeSole(float k)
    {
        float thigh = Track(WakeThigh, k),
            shin = WakeShinTurn(k);
        return WakeHip + new Vector3(0, -.413f * Cos(thigh) - .406f * Cos(shin), -.413f * Sin(thigh) - .406f * Sin(shin));
    }

    /// <summary>Blickrichtung nach dem Aufstehen in Grad.</summary>
    float WakeFace(int i) => 270 - cfg.wakeTurn * (i == 0 ? 1 : .9f);

    Quaternion WakeRotation(int i, float k)
    {
        float t = beats[BeatEnd];
        Quaternion yaw = CellYaw(t);
        Quaternion body = Quaternion.AngleAxis(Track(WakeLean, k), yaw * Vector3.right) * yaw * Quaternion.Euler(0, 180, 0);
        return Quaternion.Euler(0, (WakeFace(i) - 270) * Smooth01(Between(k, .6f, 1)), 0) * body;
    }

    (Vector3 at, Quaternion turn) WakePose(int i)
    {
        var (from, lying) = RiderPose(i, beats[BeatEnd]);
        float k = WakePart(i);
        if (k <= 0)
            return (from, lying);
        const float Plant = .3f; // ab hier stehen die Füße fest
        Quaternion turn = Quaternion.Slerp(lying, WakeRotation(i, k), Sat(k * 8));
        // Bis dahin bleibt das Becken liegen
        Vector3 hip = from + lying * WakeHip,
            at = hip - turn * WakeHip;
        if (k > Plant)
        {
            Quaternion planted = WakeRotation(i, Plant);
            Vector3 foot = hip + planted * (WakeSole(Plant) - WakeHip);
            at = foot - turn * WakeSole(k);
        }
        // Der tiefste Punkt berührt den Boden: Sohle, Gesäß, Schultern oder Hinterkopf
        float low = (turn * WakeSole(k)).y;
        low = Min(low, (turn * new Vector3(0, -.17f, -.13f)).y);
        low = Min(low, (turn * new Vector3(0, .42f, -.15f)).y);
        low = Min(low, (turn * new Vector3(0, .76f, -.15f)).y);
        at.y = Lerp(from.y, CarFloor.y - low, Smooth01(k * 6));
        return (at, turn);
    }

    /// <summary>Beine beim Aufstehen, für Figur und Inuit gleich.</summary>
    bool WakeLegs(int i, int side, ref float thigh, ref float shin, ref float spread)
    {
        float k = WakePart(i);
        if (k <= 0)
            return false;
        thigh = Track(WakeThigh, k);
        shin = WakeShinTurn(k);
        spread = side * (.09f + .1f * Sin(k * Mathf.PI));
        return true;
    }

    /// <summary>Die Hand kreist über die Stelle, auf die die Figur gefallen ist. Punkt im Raum des Oberkörpers.</summary>
    Vector3 RubSpot(int i, int side, float hood)
    {
        float a = clock * 6.283f * cfg.rubPace + i,
            wide = cfg.rubCircle;
        // Mit Kapuze liegt die Hand außen schräg oben darauf, sonst auf dem Scheitel. hood ist ihr Abstand von der Mitte
        var top = hood > 0
            ? new Vector3(side * hood * .82f, .80f + hood * .62f, .05f)
            : new Vector3(side * .12f, .99f, .03f);
        top += new Vector3(side * cfg.rubX, cfg.rubY, cfg.rubZ);
        float dx = side * wide * Cos(a),
            dz = wide * Sin(a);
        return top + new Vector3(dx, -.8f * Abs(dx) * (dx * side > 0 ? 1 : 0), dz);
    }

    Matrix4x4 rubFore = Matrix4x4.identity; // Unterarm der Figur beim Reiben, im Raum des Oberkörpers

    /// <summary>Zeichnet den reibenden Arm und liefert die Handmitte.</summary>
    Vector3 DrawRubArm(int i, int side, string upper, string fore, Vector3 root, float foreLong, float swing, float bend, float spread, float hood)
    {
        float part = RubPart(i);
        Vector3 relaxed = root + Bone(UpperArm, swing, spread) + Bone(foreLong, swing + bend, spread),
            tip = Vector3.Lerp(relaxed, RubSpot(i, side, hood), part);
        // Auf halbem Weg führt der Bogen außen am Gesicht vorbei
        tip += new Vector3(side * .26f, 0, .16f) * Sin(part * Mathf.PI);
        root += new Vector3(-.02f * side, .05f, 0) * part; // die Schulter geht mit hoch
        var bow = new Vector3(side, .1f, .25f);
        Reach(upper, fore, root, tip, UpperArm, foreLong, bow, Vector3.zero, 1, false);
        // Ellbogen wie in Reach, daran hängt der Handschuh
        Vector3 along = (tip - root).normalized,
            off = (bow - along * Vector3.Dot(bow, along)).normalized;
        float span = Mathf.Clamp((tip - root).magnitude, Abs(UpperArm - foreLong) + .01f, (UpperArm + foreLong) * .998f),
            joint = (UpperArm * UpperArm + span * span - foreLong * foreLong) / (2 * span);
        Vector3 elbow = root + along * joint + off * Mathf.Sqrt(Max(0, UpperArm * UpperArm - joint * joint)),
            hand = root + along * span;
        if (i == 0)
            rubFore = Matrix4x4.TRS(elbow, Quaternion.FromToRotation(Vector3.down, hand - elbow), Vector3.one);
        return hand;
    }

    /// <summary>Kopf neigt sich beim Reiben zur Hand und wackelt leicht.</summary>
    float RubTilt(int i) => -RubPart(i) * (.2f + .05f * Sin(clock * 6.283f * cfg.rubPace + i));
    float RubNod(int i) => RubPart(i) * (.16f + .03f * Sin(clock * 3.1f + i));

    void TickWake(float dt)
    {
        float up = cfg.wakeRest + cfg.wakeRise;
        for (int i = 0; i < 2; i++)
        {
            float t = WakeTime(i);
            if (t - dt < up && t >= up)
            {
                Sound("thump", .3f);
                Dust(podCentre + occupant[i] + Vector3.down * .95f, 5, .16f);
            }
        }
        if (courtClock >= WakeSecondsAll)
            OpenYard();
    }

    /// <summary>Kamera der Aufstehszene: Sie wandert um beide herum, bis sie ihnen ins Gesicht sieht.</summary>
    (Vector3 focus, Vector3 offset) WakeShot()
    {
        var last = RescueShot(BeatEnd);
        float q = Smooth01(Between(courtClock, .3f * cfg.wakeRest, cfg.wakeRest + cfg.wakeRise));
        Vector3 middle = .5f * (WakePose(0).at + WakePose(1).at);
        middle.y = CarFloor.y + 1.3f;
        float far = 5.4f * cfg.wakeView,
            // von schräg hinten über die freie Seite nach vorn, als Bogen statt quer durch die Figuren
            angle = Lerp(135, 180 + 26, q) * Mathf.Deg2Rad;
        Vector3 orbit = new Vector3(Sin(angle) * far, Lerp(1, .55f, q), Cos(angle) * far);
        return (Vector3.Lerp(last.focus, middle, q), Vector3.Lerp(last.offset, orbit, Sat(q * 3)));
    }

    // ---------------------------------------------------------------- Freigabe

    Vector3 friendAt;
    float friendDir,
        friendPace,
        friendStride;
    bool friendWalks;
    readonly List<Vector3> friendTrail = new List<Vector3>(); // Spur der Figur, die der Inuit abläuft

    /// <summary>Ab hier steuert wieder der Spieler.</summary>
    void OpenYard()
    {
        PoseRescue();
        var shot = WakeShot();
        Vector3 me = WakePose(0).at,
            friend = WakePose(1).at;
        courtScene = 0;
        returnStage = YardFree;
        (x, y, z) = (me.x, CarFloor.y, me.z);
        (friendAt, friendDir, friendPace, friendWalks) = (new Vector3(friend.x, CarFloor.y, friend.z), WakeFace(1) * Mathf.Deg2Rad, 0, false);
        friendTrail.Clear();
        ResetBike();
        dir = WakeFace(0) * Mathf.Deg2Rad;
        // Die Spielkamera beginnt auf der Seite, von der die Aufstehszene zuletzt schaute
        yaw = Atan2(-shot.offset.x, -shot.offset.z);
        pitch = .12f;
        u = v = w = walkRate = 0;
        grounded = true;
        ascent = false;
        ResetBoost();
        story = StoryNone;
        dragonAct = DragonNone;
        dragonView = dragonGrip = 0;
        (safeX, safeZ, safeYaw) = (x, z, yaw);
        camY = y;
        cameraReach = 1;
        impactStrength = heroMouth = friendMouth = 0;
        bodyX = -99999; // Haltung neu aufsetzen, statt sie aus der Zelle herüberzuziehen
        invul = Max(invul, 1);
        yardClock = 0;
        parkedFor = 0;
        ParkVehicles();
    }

    /// <summary>Ein Schritt auf dem Schrottplatz, die Bewegung der Figur folgt danach wie überall.</summary>
    void TickYard(float dt)
    {
        yardClock += dt;
        PoseRescue();
        ParkVehicles();
        TickCarWorld(dt);
        var (rover, turn) = BorderRover();
        if (yardSolids.Count > 0)
        {
            Thing o = yardSolids[0];
            (o.x, o.z, o.a) = (CarFloor.x + rover.x, CarFloor.z + rover.z, turn * Mathf.Deg2Rad);
            (o.ca, o.sa) = (Cos(o.a), Sin(o.a));
        }
        TickBike(dt);
        TickFriend(dt);
    }

    void TickFriend(float dt)
    {
        if (BikeHoldsFriend(dt))
            return;
        Vector3 me = HeroPoint;
        Vector3 last = friendTrail.Count > 0 ? friendTrail[friendTrail.Count - 1] : friendAt;
        if (grounded && y < CarFloor.y + .3f && Dist(me.x - last.x, me.z - last.z) > .7f)
            friendTrail.Add(new Vector3(x, CarFloor.y, z));
        float far = Dist(me.x - friendAt.x, me.z - friendAt.z);
        friendWalks = cfg.friendFollow > .5f && friendTrail.Count > 0 && far > (friendWalks ? cfg.friendNear : cfg.friendNear + 1.2f);
        float speed = 0,
            face = Atan2(me.x - friendAt.x, me.z - friendAt.z);
        if (friendWalks)
        {
            Vector3 next = friendTrail[0];
            float left = Dist(next.x - friendAt.x, next.z - friendAt.z);
            // Weiter weg läuft er schneller
            speed = Min(cfg.friendRun, 1.6f + .9f * Max(0, far - cfg.friendNear));
            float step = Min(left, speed * dt);
            if (left > .001f)
            {
                face = Atan2(next.x - friendAt.x, next.z - friendAt.z);
                friendAt += new Vector3(next.x - friendAt.x, 0, next.z - friendAt.z) * (step / left);
            }
            if (left - step < .05f)
                friendTrail.RemoveAt(0);
        }
        else if (far < cfg.friendNear && friendTrail.Count > 1)
            friendTrail.RemoveRange(0, friendTrail.Count - 1); // schon bei ihr, die alte Spur ist überholt
        friendDir += Delta(face - friendDir) * Sat(dt * 8);
        friendPace = Lerp(friendPace, Sat(speed / 3.2f), dt * 9);
        friendStride += dt * (friendWalks ? PenguinRate(speed, friendPace) : 0);
    }

    bool friendFree; // der Inuit wird gerade auf dem Schrottplatz gezeichnet, seine Waffe blieb in der Burg

    void DrawFriend()
    {
        (float seat, float pace, float stride, float gun) = (hostSeat, hostPace, hostStride, guardBlend);
        (hostSeat, hostPace, hostStride, guardBlend) = (friendSeat, friendPace, friendStride, 0);
        friendFree = true;
        DrawInuit(friendAt.x, friendAt.y, friendAt.z, friendDir);
        friendFree = false;
        (hostSeat, hostPace, hostStride, guardBlend) = (seat, pace, stride, gun);
    }
}
