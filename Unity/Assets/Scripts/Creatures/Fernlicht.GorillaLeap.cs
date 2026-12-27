using UnityEngine;

// Sprungstiefel des Gorillas: Er duckt sich, die Gasfedern laden sich lila auf, dann springt er in hohem Bogen dorthin,
// wo die Spielfigur beim Absprung stand. Wer wegläuft, entkommt. Er trägt die Stiefel, bis er sie verliert, siehe
// DropBoots in Fernlicht.Drops.cs. Werte: Debug-Menü, Seite Animals, Gorilla.
public sealed partial class Fernlicht
{
    const float ApeBootSize = 1.95f, // Größe am Gorilla im Verhältnis zur Spielfigur
        ApeBootWidth = 2.15f,
        ApeSpring = .2f; // Höhe seiner Gasfedern (m)

    /// <summary>Der Gorilla trägt die Stiefel, solange sie niemand sonst hat und sie nicht am Boden liegen.</summary>
    bool WearsBoots(Animal e) => e.kind == KindGorilla && !boots && !bootsDropped;

    /// <summary>
    /// Ablauf des Sprungs. Liefert true, solange das übrige Verhalten des Tiers ruhen soll: beim Ducken, in der Luft
    /// und kurz nach der Landung.
    /// </summary>
    bool GorillaLeap(Animal e, float distance, float nightLevel, float dt)
    {
        if (e.kind != KindGorilla)
            return false;
        if (e.leapSpan > 0)
        {
            e.leapTime += dt;
            float t = Sat(e.leapTime / e.leapSpan);
            Vector3 at = Vector3.Lerp(e.leapFrom, e.leapTo, t);
            e.x = at.x;
            e.z = at.z;
            e.y = Max(at.y + 4 * e.leapHeight * t * (1 - t), H(at.x, at.z));
            e.pace = 0;
            if (t >= 1)
                GorillaLands(e, nightLevel);
            return true;
        }
        e.leapPause = Max(0, e.leapPause - dt);
        if (e.leapWarn > 0)
        {
            e.leapWarn -= dt;
            e.pace = Lerp(e.pace, 0, dt * 13);
            e.dir += Delta(Atan2(x - e.x, z - e.z) - e.dir) * dt * 9;
            e.y = H(e.x, e.z);
            if (e.leapWarn <= 0)
                StartLeap(e, distance);
            return true;
        }
        if (e.leapRest > 0)
        {
            e.leapRest -= dt;
            e.recovery = Max(0, e.recovery - dt);
            return true;
        }
        if (
            !WearsBoots(e) && cfg.apeLeapBare <= 0
            || !e.angry
            || cfg.apeLeap < .5f
            || e.leapPause > 0
            || e.wind > 0
            || e.flash > 0
            || distance < cfg.apeLeapNear
            || distance > cfg.apeLeapFar * (WearsBoots(e) ? 1 : .6f)
            || !LeapTarget(e, distance, out _)
        )
            return false;
        e.leapWarn = e.leapWarnSpan = Max(.05f, cfg.apeLeapWarning);
        e.alert = Max(e.alert, e.leapWarn + .2f); // Warnzeichen über dem Kopf
        if (WearsBoots(e))
            SoundAt("bootCharge", .75f, e.x, e.y + .5f, e.z);
        return true;
    }

    /// <summary>Sucht vor der Spielfigur einen Platz, auf dem der Gorilla stehen kann.</summary>
    bool LeapTarget(Animal e, float distance, out Vector3 target)
    {
        float turn = Atan2(x - e.x, z - e.z);
        for (int i = 0; i < 4; i++)
        {
            float way = distance - 1 - i * 1.3f;
            if (way < 2)
                break;
            float a = e.x + Sin(turn) * way,
                c = e.z + Cos(turn) * way;
            Resolve(a, H(a, c), c, .78f, 1.19f, false);
            a = solvedX;
            c = solvedZ;
            float h = H(a, c);
            if (solvedFloor > h + .1f || h < -.9f || Edge(a, c) > -3 || Zone(a, c) != BiomeJungle)
                continue;
            target = new Vector3(a, h, c);
            return true;
        }
        target = Vector3.zero;
        return false;
    }

    void StartLeap(Animal e, float distance)
    {
        e.leapWarn = 0;
        if (!LeapTarget(e, distance, out Vector3 target))
        {
            e.leapPause = 1.5f;
            return;
        }
        e.leapFrom = new Vector3(e.x, e.y, e.z);
        e.leapTo = target;
        e.leapHeight = ApeLeapHeight(e) * Lerp(.6f, 1, distance / Max(1, cfg.apeLeapFar));
        e.leapSpan = Max(.35f, (target - e.leapFrom).magnitude / Max(1, cfg.apeLeapSpeed));
        e.leapTime = 0;
        e.dir = Atan2(target.x - e.x, target.z - e.z);
        SoundAt("gorillaAtk", .5f, e.x, e.y + 1, e.z);
        if (WearsBoots(e))
        {
            SoundAt("bootSpring", .9f, e.x, e.y + .5f, e.z);
            DampingBlast(LeapGround(e), 22, 1.5f);
        }
        else
            Burst(e.x, e.y + .1f, e.z, "ember", 9, .08f);
    }

    /// <summary>Mit den Stiefeln springt er immer höher als ohne, auch wenn die Regler anders stehen.</summary>
    float ApeLeapHeight(Animal e) =>
        WearsBoots(e) ? Max(cfg.apeLeapHeight, cfg.apeLeapBare * 1.2f) : cfg.apeLeapBare;

    Vector3 LeapGround(Animal e) => new Vector3(e.x, H(e.x, e.z) + .08f, e.z);

    /// <summary>Landung mit Stoßwelle. Sie trifft nur, wer dicht daneben am Boden steht.</summary>
    void GorillaLands(Animal e, float nightLevel)
    {
        e.leapSpan = 0;
        e.leapPause = cfg.apeLeapPause;
        e.leapRest = .55f;
        e.recovery = .33f;
        e.timer = Max(e.timer, .9f);
        e.y = H(e.x, e.z);
        SoundAt("fall", .5f, e.x, e.y + .3f, e.z);
        if (WearsBoots(e))
        {
            SoundAt("bootLand", 1, e.x, e.y + .3f, e.z);
            DampingBlast(LeapGround(e), 26, 1.7f);
        }
        else
        {
            SoundAt("thump", .9f, e.x, e.y + .3f, e.z);
            Burst(e.x, e.y + .1f, e.z, "ember", 16, .1f);
        }
        float away = D(e.x, e.z);
        if (away < 16)
            shake = Max(shake, .2f * (1 - away / 16));
        if (away < cfg.apeLeapRadius && Abs(y - e.y) < 1.1f)
            Bite(e, nightLevel);
    }

    /// <summary>Wird der Gorilla mitten im Sprung besiegt, fällt er zu Boden.</summary>
    void FallFromLeap(Animal e, float dt)
    {
        e.leapWarn = e.leapRest = 0;
        if (e.leapSpan <= 0)
            return;
        e.leapTime += dt;
        float ground = H(e.x, e.z);
        e.y = Max(ground, e.y - 11 * dt);
        if (e.y <= ground)
            e.leapSpan = 0;
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>
    /// Haltung für den Sprung: ducken, mit erhobenen Fäusten fliegen, beim Landen zuschlagen. Liefert, wie weit der
    /// Körper über dem Boden steht, weil er auf seinen Gasfedern läuft.
    /// </summary>
    float PoseLeap(Animal e, ref Pose p, out float crouch)
    {
        crouch = 0;
        float spring = ApeSpring;
        if (e.health > 0 && e.leapWarn > 0)
        {
            crouch = Curve(Sat((1 - e.leapWarn / e.leapWarnSpan) * 2.2f));
            spring *= 1 - .72f * crouch;
            p.recoil += .12f * crouch * Sin(clock * 55);
        }
        else if (e.health > 0 && e.leapSpan > 0)
        {
            float t = e.leapTime / e.leapSpan;
            p.windup = Lerp(.35f, .95f, t * 1.6f);
            p.strike = Curve(Sat(t * 5 - 4.2f));
            p.pace = 0;
            p.still = 0;
            spring *= 1.25f;
        }
        else if (e.leapRest > 0)
        {
            crouch = .8f * Sat(e.leapRest * 3.5f);
            spring *= 1 - .7f * crouch;
        }
        return WearsBoots(e) ? spring + .074f * ApeBootSize : 0;
    }

    /// <summary>Ein Riesenstiefel am Hinterfuß. foot ist die Sohle des Fußes relativ zum Bezugspunkt.</summary>
    void DrawApeBoot(Animal e, Vector3 foot, float lift)
    {
        if (!WearsBoots(e))
            return;
        Matrix4x4 before = parent;
        bool creature = creatureRendering;
        creatureRendering = false;
        // Zehen hängen, solange der Fuß in der Luft ist
        parent =
            before * Matrix4x4.TRS(foot, Rotation(0, Sat(foot.y * 1.7f) * .6f, 0), Vector3.one);
        BootParts(
            new Vector3(0, .08f * ApeBootSize, .02f),
            new Vector3(ApeBootWidth, ApeBootSize, ApeBootSize),
            Max(.02f, lift - .074f * ApeBootSize)
        );
        // Beim Aufladen steigen lila Funken aus den Federn
        if (e.leapWarn > 0)
            for (int i = 0; i < 4; i++)
            {
                float rise = Loop(clock * 2.2f + i * .25f, 1),
                    turn = i * 1.7f + clock * 5;
                Put(
                    "kitGlowSpark",
                    .42f * Sin(turn),
                    -.3f + 1.1f * rise,
                    .15f + .5f * Cos(turn),
                    turn,
                    0,
                    0,
                    .07f * (1 - rise),
                    .07f * (1 - rise),
                    .07f * (1 - rise),
                    true
                );
            }
        creatureRendering = creature;
        parent = before;
    }
}
