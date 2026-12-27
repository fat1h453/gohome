using UnityEngine;

// Der riesige Kugelfisch am Ende der Rinnen. Er öffnet das Maul und zieht die Figur hinein. Innen liegt dasselbe
// Gewässer, an dessen Ende der nächste Kugelfisch wartet. Die Kamera fliegt mit ins Maul und durch den Schlund, der im
// nächsten Becken endet: Der Ortswechsel liegt in seiner Biegung, wo man nur Schlund sieht. Nach dem letzten Kugelfisch
// verliert die Figur das Bewusstsein.
public sealed partial class Fernlicht
{
    const float PufferX = 4, // Mitte des Fischs, relativ zum Startbecken
        PufferZ = 233,
        PufferSize = 5.4f,
        GulpBend = .36f, // Stelle im Schlund, an der die Kamera ins nächste Becken wechselt (0 bis 1)
        GulpAfter = .8f, // so lange gleitet sie danach an ihren gewohnten Platz (s)
        FaintSeconds = 3;

    int seaRound; // wie viele Kugelfische die Figur schon verschluckt haben
    float pufferOpen; // Maul, 0 bis 1
    Vector3 suckFrom;
    float gulpRun = -1; // Sekunden seit dem Ortswechsel, -1 = keine Fahrt durch den Schlund
    Matrix4x4 gulpPose; // Lage des Schlunds im nächsten Becken

    bool LastPuffer => seaRound + 1 >= Max(1, Whole(cfg.pufferRounds));

    /// <summary>Lage des Kugelfischs. Modelle: 1 = PufferSize, Blick nach +z.</summary>
    Matrix4x4 PufferPose =>
        Matrix4x4.TRS(
            new Vector3(RealmX + PufferX, 4.6f + .15f * Sin(clock), SeaZ + PufferZ),
            Quaternion.Euler(0, 180 + .05f * Sin(clock * .7f) * 57, 0),
            Vector3.one * (PufferSize * (1 + .02f * Sin(clock * 1.4f) + .07f * pufferOpen))
        );

    /// <summary>Mittellinie des Schlunds im Modell, q von 0 (Maul) bis 1. Gleiche Formel in Blender/build_act_models.py.</summary>
    static Vector3 Gullet(float q)
    {
        float bend = Mathf.Clamp01((q - .15f) / .7f);
        bend = bend * bend * (3 - 2 * bend);
        return new Vector3(1.15f * bend, .12f * Mathf.Sin(q * 3.1415927f), .854f - 3 * q);
    }

    /// <summary>Weg der Kamera durch den Schlund. seen: so weit hat sie ihren gewohnten Platz verlassen, 0 bis 1.</summary>
    float GulpPart(out float seen)
    {
        if (story == StorySuck)
        {
            float t = SuckPart;
            seen = Curve(Sat((t - .22f) / .42f));
            return GulpBend * Sq(Sat((t - .58f) / .42f));
        }
        if (gulpRun < 0)
        {
            seen = 0;
            return 0;
        }
        float way = gulpRun / Max(.3f, cfg.gulpOut);
        seen = 1 - Curve(Sat((gulpRun - cfg.gulpOut) / GulpAfter));
        // Setzt mit dem Tempo fort, mit dem sie in die Biegung geflogen ist
        return Lerp(GulpBend, 1, Min(1, way * (1.25f - .25f * way)));
    }

    /// <summary>Um die Kamera ist nur Schlund zu sehen, die Welt draußen wird nicht gezeichnet.</summary>
    bool InGullet => gulpRun >= 0 && GulpPart(out _) < .62f;

    /// <summary>Kamerafahrt durch das Maul. Läuft nach der gewöhnlichen Kamera.</summary>
    void GulpCamera()
    {
        float q = GulpPart(out float seen);
        if (seen <= 0 || !Swimming)
            return;
        Vector3 rest = new Vector3(cx, cy, cz);
        // Das Ende des Schlunds folgt der gewohnten Kamera, auch wenn die Figur schon losschwimmt
        if (story != StorySuck)
            gulpPose =
                Matrix4x4.Translate(
                    rest + Vector3.back * .35f - gulpPose.MultiplyPoint3x4(Gullet(1))
                ) * gulpPose;
        Matrix4x4 pose = story == StorySuck ? PufferPose : gulpPose;
        Vector3 inside = pose.MultiplyPoint3x4(Gullet(q)),
            ahead = pose.MultiplyPoint3x4(Gullet(q + .16f)),
            at = Vector3.Lerp(rest, inside, seen);
        float heading = ang,
            nod = pan;
        (cx, cy, cz) = (at.x, at.y, at.z);
        LookAt(ahead.x, ahead.y, ahead.z);
        ang = heading + Delta(ang - heading) * seen;
        pan = Lerp(nod, pan, seen);
        roll = (mild ? 0 : .5f) * Sin(q * 3.1415927f) * seen;
        fov = Lerp(fov, 68, Sin(Min(1, q) * 3.1415927f) * seen);
    }

    static Vector3 PufferMouth =>
        new Vector3(RealmX + PufferX, 4.6f, SeaZ + PufferZ - .86f * PufferSize);

    float SuckPart => story == StorySuck ? Sat(storyTime / Max(.5f, cfg.gulpIn)) : 0;

    void TickPuffer(float dt)
    {
        if (gulpRun >= 0)
        {
            gulpRun += dt;
            if (gulpRun > cfg.gulpOut + GulpAfter)
                gulpRun = -1;
        }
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
        // Bis ins Maul, dann vor der Kamera her durch den Schlund und hinter die Biegung
        float reach = Sat(t / .46f),
            deep = Sat((t - .46f) / .44f);
        Vector3 mouth = PufferPose.MultiplyPoint3x4(Gullet(.78f * deep)),
            at = Vector3.Lerp(suckFrom, mouth + Vector3.down, reach * reach * (1.6f - .6f * reach));
        x = at.x;
        y = at.y;
        z = at.z;
        dir += Delta(Atan2(PufferMouth.x - x, PufferMouth.z + 3 - z) - dir) * Sat(dt * 4);
        yaw += Delta(dir - yaw) * Sat(dt * 3);
        TurnSprings(dt, .4f);
        if (LastPuffer) // hier verliert sie das Bewusstsein
            storyBlack = Sat((t - .72f) / .26f);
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
        if (seaRound >= Max(1, Whole(cfg.pufferRounds)))
        {
            storyBlack = 1;
            Sound("faint", .7f);
            StartStory(StoryFaint);
            return;
        }
        EnterPool();
        StartStory(StorySwim);
        // Der Schlund mündet knapp hinter dem gewohnten Platz der Kamera
        gulpRun = 0;
        gulpPose = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.Euler(0, 180, 0),
            Vector3.one * (PufferSize * 1.07f)
        );
        Bubbles(new Vector3(x, y + 1, z), 30, 1.6f);
        Sound("deepBubble", .7f);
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
        gulpRun = -1;
        drownTime = 99;
    }

    void TickFaint()
    {
        storyBlack = 1;
        if (storyTime >= FaintSeconds)
            WakeOnShip();
    }

    int throatCoat = -1; // Material des Schlunds in materials

    void DrawThroat(string id)
    {
        if (throatCoat < 0)
        {
            // Ohne Schlagschatten: Der Körper des Fischs würde ihn sonst nur im ersten Becken abdunkeln
            throatCoat = LitMaterial(.62f);
            materials[throatCoat].SetTexture("_Sun", Texture2D.blackTexture);
        }
        if (meshes.TryGetValue(id, out Mesh mesh))
            Graphics.DrawMesh(
                mesh,
                parent,
                materials[throatCoat],
                0,
                viewCamera,
                0,
                null,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false
            );
    }

    /// <summary>Schließmuskel aus acht Lappen, open von 0 (zu) bis 1.</summary>
    void DrawValve(Matrix4x4 fish, float q, float open)
    {
        if (open > .99f)
            return;
        Vector3 at = Gullet(q),
            way = (Gullet(q + .02f) - Gullet(q - .02f)).normalized;
        Matrix4x4 ring = fish * Matrix4x4.TRS(at, Quaternion.LookRotation(way), Vector3.one);
        float breath = .03f * Sin(clock * 5);
        for (int i = 0; i < 8; i++)
        {
            parent =
                ring
                * Matrix4x4.Rotate(Quaternion.Euler(0, 0, i * 45))
                * Matrix4x4.TRS(
                    new Vector3(0, .385f, 0),
                    Quaternion.Euler(-(open + Max(0, breath)) * 95, 0, 0),
                    Vector3.one
                );
            DrawThroat("pufferFlap");
        }
    }

    /// <summary>Der Schlund als Röhre, in der Tiefe glimmt er. Bezugspunkt ist der Fisch.</summary>
    void DrawGullet(float open, float exit)
    {
        Matrix4x4 fish = parent;
        // Selbstleuchtend: Er sieht in beiden Becken genau gleich aus, egal wie dort Licht und Schatten fallen
        DrawThroat("pufferGullet");
        DrawValve(fish, .5f, open);
        DrawValve(fish, .95f, exit);
        for (int i = 0; i < 4; i++)
            DrawGlow(
                fish.MultiplyPoint3x4(Gullet(.2f + .2f * i)),
                2.6f,
                .16f,
                i < 3 ? new Color(1, .4f, .5f) : new Color(.5f, .9f, 1)
            );
        parent = fish;
    }

    void DrawPuffer()
    {
        if (gulpRun >= 0 && GulpPart(out _) < 1)
        {
            parent = gulpPose;
            DrawGullet(Curve(Sat((gulpRun / Max(.3f, cfg.gulpOut) - .04f) * 3)), 1);
        }
        var at = new Vector3(RealmX + PufferX, 4.6f, SeaZ + PufferZ);
        if (Dist(at.x - cx, at.z - cz) > 75 || InGullet)
            return;
        parent = PufferPose;
        Matrix4x4 body = parent;
        // Die Kamera ist im Maul: Vom Fisch selbst ist nur noch der Schlund zu sehen
        bool within = story == StorySuck && SuckPart > .69f;
        if (!within)
            Part("pufferBody", 0, 0, 0, 0, 0);
        if (story == StorySuck)
            // Der Schließmuskel lässt die Figur durch und ist wieder zu, wenn die Kamera ins nächste Becken wechselt
            DrawGullet(
                Curve(Sat((SuckPart - .74f) * 14)) * (1 - Curve(Sat((SuckPart - .9f) * 12))),
                0
            );
        else
            Part("pufferMaw", 0, 0, 0, 0, 0);
        if (within)
            return;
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
        float shine =
            pufferOpen * (story == StorySuck ? 1 - Curve(Sat((SuckPart - .15f) / .4f)) : 1);
        if (shine > 0) // verlischt, bevor die Kamera hindurchfliegt
            DrawGlow(PufferMouth, 7 * pufferOpen, .5f * shine, new Color(1, .45f, .5f));
    }
}
