using UnityEngine;

// Der riesige Kugelfisch am Ende der Rinnen. Er öffnet das Maul und zieht die Figur hinein. Innen liegt dasselbe
// Gewässer, an dessen Ende der nächste Kugelfisch wartet. Nach dem letzten verliert die Figur das Bewusstsein.
public sealed partial class Fernlicht
{
    const float PufferX = 4, // Mitte des Fischs, relativ zum Startbecken
        PufferZ = 233,
        PufferSize = 5.4f,
        SuckSeconds = 2.4f,
        FaintSeconds = 3;

    int seaRound; // wie viele Kugelfische die Figur schon verschluckt haben
    float pufferOpen; // Maul, 0 bis 1
    Vector3 suckFrom;

    static Vector3 PufferMouth =>
        new Vector3(RealmX + PufferX, 4.6f, SeaZ + PufferZ - .86f * PufferSize);

    float SuckPart => story == StorySuck ? Sat(storyTime / SuckSeconds) : 0;

    void TickPuffer(float dt)
    {
        storyBlack = story == StorySwim ? Mathf.MoveTowards(storyBlack, 0, dt * .9f) : storyBlack;
        float gap = Vector3.Distance(new Vector3(x, y + 1, z), PufferMouth);
        bool near = gap < Max(8, cfg.pufferReach);
        if (near && pufferOpen <= 0)
        {
            Sound("pufferGape", .9f);
            Remark(seaRound == 0 ? "feedback.puffer" : "feedback.pufferAgain", 3);
        }
        pufferOpen = Mathf.MoveTowards(pufferOpen, near || story == StorySuck ? 1 : 0, dt * .8f);
        if (story == StorySwim)
        {
            if (pufferOpen > .5f)
                Inhale(dt, .3f);
            if (pufferOpen < 1 || gap > Max(8, cfg.pufferReach) * .6f)
                return;
            suckFrom = new Vector3(x, y, z);
            Sound("pufferSuck", .9f);
            StartStory(StorySuck);
            return;
        }
        // Der Sog wird immer schneller, die Figur dreht sich dabei um sich selbst
        Inhale(dt, 1);
        float t = SuckPart;
        Vector3 at = Vector3.Lerp(
            suckFrom,
            PufferMouth + new Vector3(0, -1, 2.6f),
            t * t * (1.6f - .6f * t)
        );
        x = at.x;
        y = at.y;
        z = at.z;
        dir += Delta(Atan2(PufferMouth.x - x, PufferMouth.z + 3 - z) - dir) * Sat(dt * 4);
        yaw += Delta(dir - yaw) * Sat(dt * 3);
        TurnSprings(dt, .4f);
        storyBlack = Sat((t - .62f) / .3f);
        if (t >= 1)
            Swallowed();
    }

    /// <summary>Blasen und Wasser strömen zum Maul.</summary>
    void Inhale(float dt, float power)
    {
        shake = Max(shake, .03f * power);
        if (Whole(storyTime * 24) == Whole((storyTime - dt) * 24))
            return;
        Vector3 at = PufferMouth + new Vector3(Rand(-4, 4), Rand(-3, 3), -Rand(4, 13)),
            way = (PufferMouth - at).normalized * Rand(6, 11);
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        (f.id, f.x, f.y, f.z) = ("seaBubble", at.x, at.y, at.z);
        (f.u, f.v, f.w) = (way.x, way.y, way.z);
        f.ttl = 1.1f;
        f.size = Rand(.05f, .14f);
    }

    void Swallowed()
    {
        seaRound++;
        pufferOpen = 0;
        storyBlack = 1;
        if (seaRound >= Max(1, Whole(cfg.pufferRounds)))
        {
            Sound("faint", .7f);
            StartStory(StoryFaint);
            return;
        }
        EnterPool();
        StartStory(StorySwim);
        Remark("feedback.insidePuffer", 3);
    }

    /// <summary>Setzt die Figur an den Anfang der Rinnen, mit etwas Fahrt aus dem Schlund.</summary>
    void EnterPool()
    {
        x = RealmX;
        z = SeaZ - 5;
        yaw = dir = 0;
        ResetSwim();
        y = camY = SwimHeight(x, z);
        boatSpeed = w = 3;
        u = 0;
        springRate = .6f;
        pitch = .12f;
        cameraReach = 1;
        lastCameraTime = clock;
        drownTime = 99;
    }

    void TickFaint()
    {
        storyBlack = 1;
        if (storyTime >= FaintSeconds)
            WakeOnShip();
    }

    void DrawPuffer()
    {
        var at = new Vector3(RealmX + PufferX, 4.6f, SeaZ + PufferZ);
        if (Dist(at.x - cx, at.z - cz) > 75)
            return;
        float breathe = 1 + .02f * Sin(clock * 1.4f) + .07f * pufferOpen,
            sway = .05f * Sin(clock * .7f);
        parent = Matrix4x4.TRS(
            at + Vector3.up * (.15f * Sin(clock)),
            Quaternion.Euler(0, 180 + sway * 57, 0),
            Vector3.one * (PufferSize * breathe)
        );
        Matrix4x4 body = parent;
        Part("pufferBody", 0, 0, 0, 0, 0);
        for (int s = -1; s <= 1; s += 2)
        {
            Put(
                "pufferFin",
                .93f * s,
                -.1f,
                -.1f,
                0,
                0,
                .3f * Sin(clock * 4) * s,
                s * .6f,
                .6f,
                .6f,
                true
            );
            // Ober- und Unterlippe klappen am Rand des Mauls auf
            parent =
                body
                * Matrix4x4.TRS(
                    new Vector3(0, .54f * s, .85f),
                    Quaternion.Euler(-s * (6 + 112 * Curve(pufferOpen)), 0, s > 0 ? 0 : 180),
                    Vector3.one
                );
            Part("pufferLip", 0, 0, 0, 0, 0);
            parent = body;
        }
        parent = body * Matrix4x4.Translate(new Vector3(0, 0, -1));
        Put("pufferFin", 0, 0, 0, 1.57f + .4f * Sin(clock * 3), 0, 0, .9f, .9f, .9f, true);
        if (pufferOpen > 0)
            DrawGlow(PufferMouth, 7 * pufferOpen, .5f * pufferOpen, new Color(1, .45f, .5f));
    }
}
