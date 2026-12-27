using UnityEngine;

// Der Burgdrache als Reittier: Kommt die Figur nah genug, neigt er sich zu ihr, senkt den Kopf und bietet seinen Rücken an.
// Ein Sprung genügt, dann sitzt sie auf und fliegt nach Hause. In die Krallen nimmt er sie nur, wenn er sie abholt.
// Regler: Debug-Seite "Antenna and Dragon".
public sealed partial class Fernlicht
{
    const float SeatHip = .86f, // Hüfte der Figur über ihren Füßen
        MountSeconds = .7f; // Dauer des Sprungs auf den Rücken

    bool dragonRidden; // die Figur sitzt auf dem Rücken, statt in den Krallen zu hängen
    float dragonOffer; // so weit ist der Drache verneigt, 0 bis 1
    bool dragonOffered; // der Hinweis auf den Sprung kam bei diesem Besuch schon
    Vector3 mountFrom;

    bool OnDragon => dragonRidden && DragonHolds;

    /// <summary>Höhe der Körpermitte, wenn der Drache am Boden steht.</summary>
    float DragonStand => 1.72f * cfg.dragonSize + .16f;

    /// <summary>Der ruhende Drache verneigt sich in der Nähe der Figur und wartet auf ihren Sprung.</summary>
    void TickDragonOffer(float dt)
    {
        float near = D(dragonAt.x, dragonAt.z);
        mountFrom = new Vector3(x, y, z); // zu dieser Seite neigt er sich
        bool waits = dragonTime > 3 && near < cfg.mountNear && story == StoryNone && !Carried;
        if (waits && dragonOffer <= 0)
            SoundAt("dragonGrowl", .35f * cfg.dragonVolume, dragonAt.x, dragonAt.y, dragonAt.z);
        dragonOffer = Mathf.MoveTowards(dragonOffer, waits ? 1 : 0, dt * 1.1f);
        if (waits && dragonOffer >= 1 && !dragonOffered && cfg.hintDragon > .5f)
        {
            dragonOffered = true;
            Remark("feedback.dragonBow", 4);
        }
        if (waits && dragonOffer > .35f && near < cfg.mountReach && !grounded && !keyFling)
            MountDragon();
    }

    void MountDragon()
    {
        RideHome();
        dragonRidden = true;
        Sound("jump", .5f);
    }

    /// <summary>Sprung im Bogen in den Sattel, dann richtet sich der Drache auf und hebt ab.</summary>
    void TickMount(float dt)
    {
        float t = Sat(dragonTime / MountSeconds);
        dragonOffer = Mathf.MoveTowards(dragonOffer, t < 1 ? 1 : 0, dt * 2.2f);
        dragonPitch = Lerp(dragonPitch, 0, dt * 4);
        dragonBank = Lerp(dragonBank, 0, dt * 4);
        float was = dir;
        HangFigure();
        dir = was + Delta(dragonDir - was) * Sat(dt * 9);
        Vector3 at =
            Vector3.Lerp(mountFrom, new Vector3(x, y, z), Curve(t))
            + Vector3.up * (1.3f * Sin(t * 3.1415927f));
        (x, y, z) = (at.x, at.y, at.z);
        camY = Lerp(camY, y, dt * 8);
        if (t >= 1 && dragonTime - dt < MountSeconds)
        {
            Sound("thump", .4f);
            Sound("dragonGrab", .5f * cfg.dragonVolume);
            shake = Max(shake, .08f);
        }
        if (dragonTime < MountSeconds + .7f)
            return;
        dir = dragonDir;
        PlanDeparture();
        StartAct(DragonCarries);
        dragonPace = 3;
    }

    /// <summary>Lage des Drachenkörpers im Bild, samt Verneigung und Wippen im Flügelschlag.</summary>
    Matrix4x4 DragonBody()
    {
        float offer = Curve(dragonOffer),
            lift = dragonAct == DragonRests || dragonAct == DragonGrabs
                ? -.62f * offer
                : -.22f * Sin(dragonFlap * 6.2831853f);
        return Matrix4x4.TRS(
            dragonAt + Vector3.up * lift,
            Rotation(dragonDir, dragonPitch + .2f * offer, dragonBank + OfferLean * offer),
            Vector3.one * cfg.dragonSize
        );
    }

    /// <summary>Zur Seite, auf der die Figur steht.</summary>
    float OfferLean =>
        (
            Delta(Atan2(mountFrom.x - dragonAt.x, mountFrom.z - dragonAt.z) - dragonDir) > 0
                ? -.26f
                : .26f
        );

    /// <summary>Setzt die Figur in den Sattel. Die Füße hängen links und rechts am Körper.</summary>
    void SeatFigure()
    {
        Vector3 hip = DragonBody().MultiplyPoint3x4(new Vector3(0, 1.16f, .72f));
        (x, y, z) = (hip.x, hip.y - SeatHip, hip.z);
        camY = y;
        dir = dragonDir;
        grounded = false;
    }

    /// <summary>Zu Hause springt sie neben ihm ab.</summary>
    void DismountDragon()
    {
        dragonRidden = false;
        x += Cos(dragonDir) * 2.1f;
        z -= Sin(dragonDir) * 2.1f;
        y = Max(y, H(x, z) + .5f);
        grounded = false;
        v = 2.2f;
        u = w = 0;
        invul = 3;
        safeX = x;
        safeZ = z;
        Sound("jump", .4f);
    }

    void PoseSaddle()
    {
        float speed = Sat(dragonPace / Max(1, cfg.dragonSpeed));
        for (int s = 0; s < 2; s++)
        {
            arms[s].swing.Aim(-1.05f + .05f * Sin(clock * 2.3f + s), 1);
            arms[s].elbow.Aim(-.55f, 1);
            arms[s].spread.Aim(-.05f, 1);
        }
        torsoLean.Aim(.14f + .26f * speed + .04f * Sin(clock * 1.7f), 1);
        headNod.Aim(-.05f, 1);
    }

    /// <summary>Beine zu beiden Seiten des Drachenrückens.</summary>
    bool SaddleFoot(out float front, out float up, out float pitch, ref float side)
    {
        front = .2f;
        up = .4f;
        pitch = .15f;
        if (!OnDragon)
            return false;
        side = .5f;
        return true;
    }
}
