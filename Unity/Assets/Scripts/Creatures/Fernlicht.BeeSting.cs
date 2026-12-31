using System.Collections.Generic;
using UnityEngine;

// Der Bienenstachel: Wer sich geduckt von hinten anschleicht und zuschlägt, erschreckt die Biene. Sie taumelt, fliegt
// davon und verliert den Stachel. Er fällt im Bogen zu Boden, schwebt dort wie jede Beute und wird durch Berühren
// aufgehoben (Player/Fernlicht.Stow.cs). Ein Schlag ohne Anschleichen verscheucht sie nur.
// Modelle: Blender/build_sting_gear.py. Regler: Debug-Seite "Bee Sting".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float beeSneak = .82f; // geduckt hört sie die Figur erst näher als das (m)
        public float beeBlind = 132; // toter Winkel hinter ihr (Grad)
        public float beeHitReach = 2.3f; // so weit trifft der Schlag (m)
        public float beeHurtTime = .5f; // Taumeln nach dem Treffer (s)
        public float beeFleeSpeed = 9; // Tempo beim Wegfliegen (m/s)
        public float beeFleeClimb = .4f; // davon nach oben (Anteil)
        public float stingThrow = 1.7f; // so weit neben der Biene landet der Stachel (m)
        public float beeHitVolume = .65f; // Treffer
        public float beeFleeVolume = .6f; // Wegflug
        public float stingVolume = .4f; // der Stachel löst sich
    }

    IEnumerable<Tool> BeeTools()
    {
        const string page = "Bee Sting";
        yield return Cfg(page, nameof(Tuning.beeSneak), "Sneaking: hears you closer than", "m", 0, 3);
        yield return Cfg(page, nameof(Tuning.beeBlind), "Blind angle behind her", "°", 20, 300);
        yield return Cfg(page, nameof(Tuning.beeHitReach), "Punch reaches her within", "m", .8f, 5);
        yield return Cfg(page, nameof(Tuning.beeHurtTime), "Tumbles after the hit", "s", 0, 2);
        yield return Cfg(page, nameof(Tuning.beeFleeSpeed), "Flees at", "m/s", 2, 25);
        yield return Cfg(page, nameof(Tuning.beeFleeClimb), "Flees upwards", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.stingThrow), "Sting lands away from her", "m", .3f, 6);
        yield return Cfg(page, nameof(Tuning.beeHitVolume), "Hit: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.beeFleeVolume), "Flight: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.stingVolume), "Sting comes off: volume", "x", 0, 2);
    }

    const float StruckSeconds = 9, // danach ist sie verschwunden
        StruckFar = 55, // oder ab dieser Entfernung (m)
        StingLies = .5f; // so lange liegt der Stachel, bevor er zu schweben beginnt

    bool stingDropped = false; // der Stachel liegt in der Welt
    Vector3 stingDrop, // Fundort am Boden
        stingFrom; // von hier fällt er
    float stingDropClock = 0; // Zeitpunkt des Fallenlassens (Spieluhr)

    float struckTime = -1; // Zeit seit dem Treffer, -1 = keine fliehende Biene
    Vector3 struckAt,
        struckWas, // Ort vor dem letzten Schritt
        struckSpeed;
    float struckDir;

    /// <summary>Sie trägt ihren Stachel noch.</summary>
    bool BeeArmed => !stinger && !stingDropped;

    /// <summary>Geduckt, in ihrem Rücken und in Reichweite: Dieser Schlag kostet sie den Stachel.</summary>
    bool BeeUnaware() =>
        BeeOut
        && BeeArmed
        && flee <= 0
        && sneak
        && grounded
        && D(beeX, beeZ) < cfg.beeHitReach
        && BeeView() < -Cos(cfg.beeBlind * .5f * Mathf.Deg2Rad)
        && Exposed();

    /// <summary>
    /// Faustschlag auf die Biene. nearest ist der Abstand des nächsten Tiers, das der Schlag sonst träfe. Liefert true,
    /// wenn er ihr galt.
    /// </summary>
    bool PunchBee(float nearest)
    {
        float far = D(beeX, beeZ);
        if (!BeeOut || flee > 0 || far > cfg.beeHitReach || far > nearest || Abs(beeY - y - 1) > 2.04f || !Exposed())
            return false;
        if (BeeUnaware())
        {
            StrikeBee();
            return true;
        }
        // Sie hat den Schlag kommen sehen oder ihren Stachel schon verloren
        flee = cfg.escapeTime;
        SoundAt("fly", cfg.beeFleeVolume, beeX, beeY, beeZ);
        Burst(beeX, beeY, beeZ, "flake", 6, .06f);
        return true;
    }

    /// <summary>Sie verliert den Stachel und fliegt davon. Wiederkommen wird sie wie nach jeder Niederlage.</summary>
    void StrikeBee()
    {
        hit = .157f;
        Sound("hit", cfg.beeHitVolume);
        SoundAt("bee", cfg.beeHitVolume, beeX, beeY, beeZ);
        Burst(beeX, beeY, beeZ, "light", 19, .11f);
        float away = Atan2(beeX - x, beeZ - z);
        struckTime = 0;
        struckAt = struckWas = new Vector3(beeX, beeY, beeZ);
        struckSpeed = new Vector3(4.5f * Sin(away), 2.4f, 4.5f * Cos(away));
        struckDir = beeBody.turn;
        beePresent = false;
        beeRespawn = Max(BeeRespawnTime(), StruckSeconds);
        flee = 0;
        DropSting();
        Feedback(Txt("feedback.bee"), 2.2f, true);
    }

    void DropSting()
    {
        stingFrom = struckAt - new Vector3(Sin(struckDir), .1f, Cos(struckDir)) * .6f;
        stingDrop = StingPlace();
        stingDropClock = clock;
        stingDropped = true;
        Sound("reward", cfg.stingVolume);
    }

    /// <summary>Freier Platz neben der Biene, nicht unter den Füßen der Figur, damit man ihn fallen sieht.</summary>
    Vector3 StingPlace()
    {
        float side = Atan2(x - beeX, z - beeZ) + 1.7f,
            ground = H(beeX, beeZ);
        for (int i = 0; i < 24; i++)
        {
            float turn = side + (i % 2 == 0 ? 1 : -1) * .27f * i,
                gap = cfg.stingThrow * (i < 12 ? 1 : .6f),
                a = beeX + Sin(turn) * gap,
                c = beeZ + Cos(turn) * gap;
            Resolve(a, H(a, c), c, .4f, 1, false);
            if (
                Dist(solvedX - a, solvedZ - c) < .05f
                && H(a, c) > -.9f
                && Abs(H(a, c) - ground) < 1.6f
                && Edge(a, c) < -3
                && (i >= 12 || D(a, c) > cfg.pickupReach + .4f)
            )
                return new Vector3(a, H(a, c), c);
        }
        return new Vector3(beeX, Max(ground, -.95f), beeZ);
    }

    /// <summary>Rückstoß, Taumeln und Wegflug der getroffenen Biene.</summary>
    void TickStruckBee(float dt)
    {
        if (struckTime < 0)
            return;
        float before = struckTime;
        struckTime += dt;
        struckWas = struckAt;
        float free = struckTime - cfg.beeHurtTime;
        if (free < 0)
        {
            struckSpeed *= Mathf.Exp(-3 * dt);
            struckSpeed.y -= 5 * dt;
        }
        else
        {
            if (before < cfg.beeHurtTime)
                SoundAt("fly", cfg.beeFleeVolume, struckAt.x, struckAt.y, struckAt.z);
            // In Schlangenlinien von der Figur weg und hinauf
            float away = Atan2(struckAt.x - x, struckAt.z - z) + .7f * Sin(free * 3.4f) * Sat(1.4f - free * .3f);
            struckDir += Delta(away - struckDir) * Sat(dt * 7);
            struckSpeed = Vector3.Lerp(
                struckSpeed,
                new Vector3(Sin(struckDir), cfg.beeFleeClimb, Cos(struckDir)) * cfg.beeFleeSpeed,
                Sat(dt * 4)
            );
        }
        struckAt += struckSpeed * dt;
        struckAt.y = Max(struckAt.y, H(struckAt.x, struckAt.z) + .6f);
        if (struckTime > StruckSeconds || D(struckAt.x, struckAt.z) > StruckFar)
            struckTime = -1;
    }

    void DrawStruckBee()
    {
        if (struckTime < 0)
            return;
        Vector3 at = showingBetween ? Between(struckWas, struckAt, betweenPart) : struckAt;
        float dizzy = 1 - Curve(Sat((struckTime - cfg.beeHurtTime) * 5)),
            spin = Curve(Sat(struckTime / Max(.05f, cfg.beeHurtTime))),
            small = Sat((StruckSeconds - struckTime) * 1.5f) * Sat((StruckFar - D(at.x, at.z)) / 8);
        bool hurt = struckTime < cfg.beeHurtTime;
        Root(
            at.x,
            at.y,
            at.z,
            struckDir,
            Lerp(.15f, -.3f, dizzy),
            mild ? .2f * Sin(clock * 9) : hurt ? 6.2831853f * spin : .16f * Sin(clock * 11),
            small
        );
        DrawBee(
            hurt ? .5f * LoopPose(31, clock * 24) : .91f * LoopPose(31, clock * 58),
            Lerp(-.1f, -.4f, dizzy),
            0,
            hurt ? "beeHurt" : "beeFlee"
        );
    }

    /// <summary>Der Stachel wirbelt herunter, federt einmal ab, bleibt kurz liegen und schwebt dann wie andere Beute.</summary>
    void DrawStingDrop()
    {
        if (!stingDropped)
            return;
        float since = clock - stingDropClock,
            fall = Sat(since / DropSeconds),
            bounce = Sat((since - DropSeconds) / .26f);
        Vector3 at = Hover(
            Falling(stingFrom, stingDrop, stingDropClock),
            stingDropClock + StingLies,
            out float turn,
            out float sway,
            out float settled
        );
        at.y += .15f * fall + .16f * Sin(bounce * 3.1415927f);
        float tumble = (mild ? 2 : 11) * (1 - fall) + 1.5f * (1 - settled);
        Put("stingDrop", at.x, at.y, at.z, turn, tumble + .3f * settled + sway, sway, 1, 1, 1, false);
        LootGlow(stingDrop, at + Vector3.up * .05f, "ember");
    }

    /// <summary>Legt den Stachel vor die Figur, um das Aufheben anzusehen (Debug-Menü).</summary>
    void DropStingHere()
    {
        if (HasGrapple || stinger)
            return;
        float a = x + 2.4f * Sin(yaw),
            c = z + 2.4f * Cos(yaw);
        stingDrop = new Vector3(a, Max(H(a, c), -.95f), c);
        stingFrom = stingDrop + Vector3.up * 1.4f;
        stingDropClock = clock;
        stingDropped = true;
    }

    /// <summary>Stellt die Figur mit Abstand hinter die Biene (Debug-Menü).</summary>
    void WarpBehindBee()
    {
        CloseTools();
        if (HasGrapple || stinger)
        {
            ropes = 0;
            stinger = false;
            if (stage < StageSuit)
                stage = StageStart;
        }
        stingDropped = false;
        beePresent = true;
        beeHealth = animalTunings[0].hp;
        beeBorn = clock - 99;
        flee = 0;
        Swarm(0);
        WarpTo(beeX - 7.5f * Sin(beeAngle), beeZ - 7.5f * Cos(beeAngle), 0);
        yaw = dir = beeAngle;
        flee = 0;
    }
}
