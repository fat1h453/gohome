using UnityEngine;

// Rückweg mit dem UFO: vom Gorillaplaneten vor die Holzburg. Dort bleibt es stehen und ist der Heimweg, denn der
// Burgdrache ist auf dem Wasserplaneten ertrunken.
public sealed partial class Fernlicht
{
    float rideHigh; // Höhe des UFOs über dem Startplatz (m)
    Vector3 rideAt; // Platz, von dem es startet oder an dem es landet
    bool rideLands; // es sinkt schon zum Ziel
    float parkTime; // Sekunden, seit das UFO vor der Burg steht

    /// <summary>Im Bogen von oben durch die offene Kuppel.</summary>
    void TickBoard(float dt)
    {
        const float seconds = BoardSeconds;
        Vector3 goal = BoardSpot;
        float t = Sat(storyTime / seconds);
        Vector3 at = Vector3.Lerp(boardFrom, goal, Curve(t));
        at.y += 3 * Sin(t * 3.1415927f);
        (x, y, z) = (at.x, at.y, at.z);
        grounded = false;
        if (t < 1)
            return;
        rideAt = goal;
        rideHigh = 0;
        rideLands = false;
        grounded = true;
        Sound("ufoLift", .9f);
        StartStory(StoryRide);
        Remark(StoryPlace == PlaceApes || !InRealm ? "feedback.toCastle" : "feedback.toHome", 3);
    }

    /// <summary>Mitte des UFOs, in das die Figur gerade steigt.</summary>
    Vector3 BoardSpot =>
        !InRealm ? HomePad
        : StoryPlace == PlaceApes ? ApesPoint(PadSpot)
        : new Vector3(RealmX + parkSpot.x, parkSpot.y, parkSpot.z);

    /// <summary>Senkrecht hinauf, im weißen Blitz ans Ziel, dort senkrecht hinab.</summary>
    void TickRide(float dt)
    {
        float up = Max(1.5f, cfg.ufoRide);
        dragonView = Mathf.MoveTowards(dragonView, .55f, dt);
        flashWhite = Max(0, flashWhite - dt * .7f);
        if (!rideLands)
        {
            float t = Sat(storyTime / up);
            rideHigh = 90 * t * t * t;
            shake = Max(shake, (mild ? .01f : .04f) * t);
            storyVeil = new Color(.7f, .85f, 1, Sq(Sat((t - .72f) / .28f)));
            HoldInDome();
            if (t < 1)
                return;
            Sound("warpJump", .8f);
            flashWhite = 1;
            if (!InRealm)
            {
                // Zurück zur Burg, der Magnet fehlt noch
                ufoHome = false;
                EnterRealm();
            }
            else if (StoryPlace != PlaceApes)
            {
                ArriveHome();
                return;
            }
            rideAt = new Vector3(RealmX + parkSpot.x, parkSpot.y, parkSpot.z);
            rideLands = true;
            storyTime = 0;
            JailInuit();
            PopulateRealm();
            dragonAct = DragonNone; // er liegt auf dem Grund des Wasserplaneten
            dragonWait = -1;
            yaw = 3; // Blick zum Burgtor
            pitch = .16f;
            rideHigh = 40;
            HoldInDome();
            camY = y;
            return;
        }
        float down = Sat(storyTime / 3.4f);
        rideHigh = 40 * Sq(1 - down);
        HoldInDome();
        if (storyTime - dt < 2 && storyTime >= 2)
            Sound("ufoLand", .8f);
        if (down < 1)
            return;
        // Hinaus auf die Wiese neben dem UFO, Blick zur Burg
        boardFrom = new Vector3(x, y, z);
        StartStory(StoryAlight);
        Sound("jump", .5f);
    }

    void HoldInDome()
    {
        (x, y, z) = (rideAt.x, rideAt.y + rideHigh, rideAt.z);
        camY = y; // die Kamera hält beim Abheben mit
        grounded = true;
        dir += Delta(yaw - dir) * .05f;
    }

    void TickAlight(float dt)
    {
        const float seconds = AlightSeconds;
        var goal = new Vector3(rideAt.x + 1.5f, 0, rideAt.z - 7.6f);
        goal.y = H(goal.x, goal.z);
        float t = Sat(storyTime / seconds);
        Vector3 at = Vector3.Lerp(boardFrom, goal, t);
        at.y += 2.9f * Sin(t * 3.1415927f);
        (x, y, z) = (at.x, at.y, at.z);
        grounded = false;
        dir += Delta(3.1415927f - dir) * Sat(dt * 6);
        dragonView = Mathf.MoveTowards(dragonView, 0, dt);
        if (t < 1)
            return;
        ResetStory();
        ufoParked = true;
        parkTime = 0;
        dragonView = 0;
        SettleFigure();
        Remark("feedback.castleAgain", 4.4f);
    }

    /// <summary>Zurück auf der Insel, am selben Platz wie nach dem Drachenflug.</summary>
    void ArriveHome()
    {
        ResetStory();
        ufoParked = false;
        // Ohne den Magneten der Elster geht die Diamantsuche nur in der Burg weiter, also wartet das UFO hier
        ufoHome = inuitJailed && magnetState == MagnetNone;
        LeaveRealm();
        Vector3 goal = HomeLanding();
        x = goal.x;
        z = goal.z;
        SettleFigure();
        dragonView = 0;
        dragonAct = DragonNone;
        dragonWait = -1;
        biome = Zone(x, z);
        yaw = dir;
        lastCameraTime = clock;
        Remark("feedback.homeAgain", 4);
    }

    void SettleFigure()
    {
        y = camY = H(x, z);
        u = v = w = 0;
        grounded = true;
        invul = 3;
        safeX = x;
        safeZ = z;
        landing.speed += 1.2f;
        Sound("thump", .4f);
    }

    /// <summary>Das wartende UFO vor der Burg.</summary>
    void TickParkedUfo(float dt)
    {
        if (!InRealm)
        {
            ufoParked = false;
            return;
        }
        if (story != StoryNone || state != StatePlaying)
            return;
        parkTime += dt;
        if (parkTime > 9 && parkTime - dt <= 9)
            Remark("feedback.parked", 4);
        TickBoarding(BoardSpot);
    }

    /// <summary>Rumpf im Griff der Königsmagie: Er steigt, trudelt und schwankt.</summary>
    Matrix4x4 HurledHull()
    {
        float loose = Sat(rideHigh / 14);
        Quaternion tilt = Quaternion.Euler(
            cfg.hurlTilt * loose * Sin(clock * 3.1f),
            0,
            cfg.hurlTilt * loose * Cos(clock * 2.3f)
        );
        return Matrix4x4.TRS(
            rideAt + Vector3.up * rideHigh,
            tilt * Quaternion.Euler(0, .3f * 57.3f + fallTurn * 57.3f, 0),
            Vector3.one
        );
    }

    void DrawHomewardUfo()
    {
        bool rides = story == StoryRide || story == StoryAlight;
        if (story == StoryHurl && storyTime > HurlLands)
        {
            // Die Königsmagie hebt das ganze UFO mit der Figur an
            Vector3 ship = rideAt + Vector3.up * rideHigh;
            DrawUfoHull(HurledHull(), true);
            for (int i = 0; i < 10; i++)
            {
                float a = i * .6283f + clock * 4;
                DrawGlow(
                    ship + new Vector3(6.2f * Cos(a), -.6f + .5f * Sin(clock * 5 + i), 6.2f * Sin(a)),
                    1.5f,
                    .5f,
                    new Color(.78f, .4f, 1)
                );
            }
        }
        else if (rides)
            DrawUfoAt(rideAt + Vector3.up * (story == StoryRide ? rideHigh : 0), UfoYaw, true);
        else if (ufoParked && StoryPlace == PlaceCastle)
            DrawUfoAt(BoardSpot, .3f, true);
    }
}
