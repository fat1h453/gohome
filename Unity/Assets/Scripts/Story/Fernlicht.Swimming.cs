using UnityEngine;

// Schwimmen auf dem Wasserplaneten: langsame Züge mit Armen und Beinen, die Maus gibt die Richtung vor.
public sealed partial class Fernlicht
{
    float swimStroke; // Ablauf der Schwimmzüge
    float swimHigh; // gewollte Höhe über dem Grund, Springen steigt, Ducken sinkt (m)
    bool jumpHeld; // Sprungtaste ist unten
    float swimBank; // Schräglage in Kurven

    bool Swimming => story == StorySwim || story == StorySink;

    void ResetSwim()
    {
        swimStroke = swimBank = 0;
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
        float pace = cfg.swimSpeed * (fast ? 1.35f : 1);
        u = Lerp(u, moveX * pace, dt * 2.2f);
        w = Lerp(w, moveZ * pace, dt * 2.2f);
        SwimStep(dt);
        float speed = Dist(u, w);
        if (speed > .25f)
            dir += Delta(Atan2(u, w) - dir) * Sat(dt * 3);
        swimStroke += dt * (.5f + .35f * speed);
    }

    /// <summary>Gemeinsamer Teil: Höhe halten und an den Riffhängen entlanggleiten.</summary>
    void SwimStep(float dt)
    {
        grounded = false;
        hopping = false;
        v = 0;
        walkRate = 0;
        swimHigh = Mathf.Clamp(swimHigh + ((jumpHeld ? 2.4f : 0) - (sneak ? 2.4f : 0)) * dt, 0, 5);
        if (jump)
            swimHigh = Min(5, swimHigh + .5f);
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
        float flat = story == StorySink ? .3f * Sin(storyTime) : 66 + 3 * Sin(clock * 1.4f);
        return Rotation(dir, 0, 0)
            * Quaternion.Euler(flat, 0, -swimBank * Mathf.Rad2Deg)
            * Quaternion.Inverse(Rotation(dir, 0, 0));
    }

    /// <summary>Armzüge und Beine beim Schwimmen.</summary>
    void PoseSwim()
    {
        if (!Swimming)
            return;
        float beat = Loop(swimStroke, 1),
            reach = Curve(Sat(beat / .35f)) * (1 - Curve(Sat((beat - .4f) / .4f)));
        hipHeight.Aim(.88f, 1);
        torsoLean.Aim(-.08f, 1);
        torsoTwist.Aim(0, 1);
        headNod.Aim(-.55f, 1);
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(Lerp(-.5f, -2.9f, reach), 1);
            arm.elbow.Aim(Lerp(-1.5f, -.1f, reach), 1);
            arm.spread.Aim(Lerp(.9f, .12f, reach), 1);
        }
    }
}
