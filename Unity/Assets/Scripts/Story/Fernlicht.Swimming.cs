using UnityEngine;

// Schwimmen auf dem Wasserplaneten. Die Federn der Sprungstiefel drehen sich und treiben die Figur an, gesteuert wird
// sie wie ein Boot: Vor und Zurück sind Gas und Bremse, Links und Rechts das Ruder. Sie treibt in Kurven nach außen und
// gleitet ohne Gas aus. Ohne Sprungstiefel schwimmt sie mit Armzügen, gleiche Steuerung, weniger Tempo.
public sealed partial class Fernlicht
{
    float rudder; // Eingabe links und rechts, -1 bis 1
    float throttle; // Eingabe zurück und vor, -1 bis 1
    float boatSpeed; // Fahrt voraus (m/s)
    float boatTurn; // Drehgeschwindigkeit (1/s)
    float springTurn; // Drehwinkel der Federn
    float springRate; // ihre Drehzahl, 0 bis 1
    float springHum; // Zeit bis zum nächsten Klang
    float swimStroke; // Ablauf der Schwimmzüge
    float swimHigh; // gewollte Höhe über dem Grund, Springen steigt, Ducken sinkt (m)
    float swimBank; // Schräglage in Kurven
    bool jumpHeld; // Sprungtaste ist unten

    bool Swimming => story >= StorySink && story <= StorySuck;

    bool SpringDrive => Swimming && boots;

    void ResetSwim()
    {
        swimStroke = swimBank = boatSpeed = boatTurn = springRate = 0;
        swimHigh = 1.6f;
        ResetBoost();
    }

    /// <summary>Höhe der Füße beim Schwimmen.</summary>
    float SwimHeight(float a, float c) =>
        Mathf.Clamp(H(a, c) + SeaDeep + swimHigh, SeaDeep, SeaTop - 1.6f)
        + .12f * Sin(clock * 1.3f);

    /// <summary>Bewegt die schwimmende Figur. Ersetzt Travel.</summary>
    void Swim(float dt)
    {
        float top = boots ? cfg.boatSpeed : cfg.swimSpeed,
            gas = Mathf.Clamp(throttle, -.35f, 1) * top * (fast ? cfg.boatSprint : 1);
        boatSpeed = Mathf.MoveTowards(
            boatSpeed,
            gas,
            dt * (Abs(throttle) > .05f ? cfg.boatAccel : cfg.boatDrag)
        );
        // Ohne Fahrt greift das Ruder kaum, rückwärts wirkt es umgekehrt
        float grip = Mathf.Clamp(boatSpeed / 2.4f, -.7f, 1);
        grip = Abs(grip) < .4f ? .4f * (grip < 0 ? -1 : 1) : grip;
        boatTurn = Lerp(boatTurn, rudder * cfg.boatRudder * grip, dt * 2.4f);
        dir += boatTurn * dt;
        yaw += Delta(dir - yaw) * Sat(dt * cfg.boatCamera);
        u = Lerp(u, Sin(dir) * boatSpeed, dt * cfg.boatGrip);
        w = Lerp(w, Cos(dir) * boatSpeed, dt * cfg.boatGrip);
        swimBank = Lerp(swimBank, .34f * boatTurn, dt * 3);
        SwimStep(dt);
        TurnSprings(dt, .25f + .75f * Abs(boatSpeed) / Max(1, cfg.boatSpeed));
    }

    /// <summary>Federn als Schiffsschraube: Drehung, Blasen und Klang.</summary>
    void TurnSprings(float dt, float power)
    {
        float before = springTurn;
        springRate = Mathf.MoveTowards(springRate, boots ? power : 0, dt * .6f);
        springTurn += dt * springRate * cfg.springSpin * 6.2831853f;
        swimStroke += dt * (.5f + .3f * Abs(boatSpeed));
        if (springRate < .05f)
            return;
        // Zwei Umdrehungen je Blase
        if (Whole(before / 12.6f) != Whole(springTurn / 12.6f))
            Bubbles(new Vector3(x - Sin(dir) * .95f, y + .75f, z - Cos(dir) * .95f), 2, .16f);
        springHum -= dt;
        if (springHum > 0)
            return;
        springHum = .5f;
        Sound("springHum", .1f + .22f * springRate);
    }

    /// <summary>Gemeinsamer Teil: Höhe halten und an den Riffhängen entlanggleiten.</summary>
    void SwimStep(float dt)
    {
        grounded = false;
        hopping = false;
        v = 0;
        walkRate = 0;
        if (jump)
            swimHigh = Min(5, swimHigh + .5f);
        jump = false;
        swimHigh = Mathf.Clamp(swimHigh + ((jumpHeld ? 2.4f : 0) - (sneak ? 2.4f : 0)) * dt, 0, 5);
        float a = x + u * dt,
            c = z + w * dt;
        // An der Riffwand in deren Richtung weitergleiten statt hängenzubleiben
        if (Edge(a, c) > 0)
        {
            const float probe = .4f;
            var away = new Vector2(
                Edge(a - probe, c) - Edge(a + probe, c),
                Edge(a, c - probe) - Edge(a, c + probe)
            ).normalized;
            float into = u * away.x + w * away.y;
            if (into < 0)
            {
                u -= into * away.x;
                w -= into * away.y;
                boatSpeed *= 1 - 1.4f * dt;
            }
            float back = Min(.2f, Edge(a, c));
            a = x + u * dt + away.x * back;
            c = z + w * dt + away.y * back;
        }
        x = a;
        z = c;
        y = Lerp(y, SwimHeight(x, z), dt * 2.6f);
        safeX = x;
        safeZ = z;
        breath -= dt;
        if (breath > 0)
            return;
        breath = Rand(.9f, 1.7f);
        Bubbles(new Vector3(x + Sin(dir) * .8f, y + .9f, z + Cos(dir) * .8f), 3, .12f);
        Sound("bubble", .12f);
    }

    /// <summary>Liegt im Wasser: Der Körper kippt nach vorne, in Kurven neigt er sich.</summary>
    Quaternion SwimTilt()
    {
        float flat =
            story == StorySink
                ? 60 * Curve(Sat((storyTime - SinkTurns) / 1.4f)) + 8 * Sin(storyTime * 2)
            : story == StorySuck ? 80
            : (SpringDrive ? 76 : 66) + 3 * Sin(clock * 1.4f);
        float roll = story == StorySuck ? 540 * Curve(SuckPart) : -swimBank * Mathf.Rad2Deg;
        return Rotation(dir, 0, 0)
            * Quaternion.Euler(flat, 0, 0)
            * Quaternion.Euler(0, roll, 0)
            * Quaternion.Inverse(Rotation(dir, 0, 0));
    }

    /// <summary>Mit Antrieb liegen die Arme vorne und lenken, ohne ihn ziehen sie die Figur durchs Wasser.</summary>
    void PoseSwim()
    {
        if (!Swimming)
            return;
        float beat = Loop(swimStroke, 1),
            reach = Curve(Sat(beat / .35f)) * (1 - Curve(Sat((beat - .4f) / .4f))),
            steer = Mathf.Clamp(boatTurn, -1, 1);
        bool drive = SpringDrive && story != StorySink;
        hipHeight.Aim(.88f, 1);
        torsoLean.Aim(-.08f, 1);
        torsoTwist.Aim(drive ? .25f * steer : 0, 1);
        headNod.Aim(-.6f, 1);
        headTurn.Aim(.4f * steer, 1);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.Aim(drive ? -2.75f + .3f * s * steer : Lerp(-.5f, -2.9f, reach), 1);
            arm.elbow.Aim(drive ? -.18f : Lerp(-1.5f, -.1f, reach), 1);
            arm.spread.Aim(drive ? .06f : Lerp(.9f, .12f, reach), 1);
        }
    }

    /// <summary>Beine beim Schwimmen: mit Antrieb gestreckt, sonst mit Beinschlag.</summary>
    bool SwimFoot(Foot foot, out float front, out float up, out float pitch)
    {
        float kick = SpringDrive ? .02f : .16f;
        front = kick * Sin(clock * 7 + (foot.side > 0 ? 0 : 3.14159f));
        up = .05f;
        pitch = SpringDrive ? .25f : .9f;
        return Swimming;
    }
}
