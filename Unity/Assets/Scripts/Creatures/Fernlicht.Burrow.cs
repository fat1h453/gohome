using UnityEngine;

// Besiegte Tiere bohren sich in den Boden, statt umzufallen und zu versinken. Der Ablauf hängt nur am Fortschritt von
// 0 bis 1 (BurrowOf) und gilt für jedes Tier, das in Burrows steht. Bisher ist das der Gorilla.
public sealed partial class Fernlicht
{
    const float BurrowSeconds = 3.24f; // gleich lang wie Animal.death

    /// <summary>Diese Tiere graben sich ein. Weitere Arten hier ergänzen.</summary>
    static bool Burrows(Animal e) => e.kind == KindGorilla;

    /// <summary>Fortschritt des Eingrabens: 0 = steht noch, 1 = verschwunden.</summary>
    float BurrowOf(Animal e) => e.health > 0 || !Burrows(e) ? 0 : Sat(1 - e.death / BurrowSeconds);

    /// <summary>Klang und aufspritzende Erde. Läuft je Simulationsschritt, solange das Tier gräbt.</summary>
    void TickBurrow(Animal e, float dt)
    {
        float left = e.death - dt;
        if (e.death > 2.9f && left <= 2.9f && D(e.x, e.z) < 30)
            SoundAt("burrowEarth", .95f, e.x, e.y + .3f, e.z);
        float done = BurrowOf(e);
        if (done > .15f && done < .85f && Whole(e.death * 9) != Whole(left * 9))
            Burst(e.x, H(e.x, e.z) + .15f, e.z, biome == BiomeSnow ? "flake" : "coal", 5, .09f);
    }

    /// <summary>
    /// Setzt Drehung und Tiefe für die Zeichenfunktion eines Tiers. Es taumelt kurz, dreht sich immer schneller und
    /// verschwindet. depth ist die Höhe des Tiers in Metern. Liefert, wie weit es versunken ist.
    /// </summary>
    float PoseBurrow(Animal e, ref Pose p, float depth)
    {
        float done = BurrowOf(e);
        if (done <= 0)
            return 0;
        p.fallen = 0;
        p.pace = 0;
        p.still = 0;
        p.recoil = Max(p.recoil, .7f * (1 - Sat(done * 7)));
        p.mood = default;
        p.mood.spin = 46 * Sq(Sat((done - .08f) / .92f));
        // Fäuste über dem Kopf, damit er schmal in das Loch passt
        p.windup = Lerp(p.windup, 1, done * 6);
        p.held = Max(p.held, Curve(Sat(done * 6)));
        p.strike *= 1 - Sat(done * 9);
        return depth * Curve(Sat((done - .14f) / .8f)) + .03f * Sin(clock * 60) * Sat(done * 6);
    }

    /// <summary>Erdwall und Brocken, die rund um das Loch hochfliegen. radius ist die Breite des Tiers.</summary>
    void DrawBurrow(Animal e, float radius)
    {
        float done = BurrowOf(e);
        if (done <= .1f)
            return;
        bool creature = creatureRendering;
        creatureRendering = false;
        float grow = Curve(Sat((done - .1f) * 4)),
            sink = Curve(Sat((done - .86f) / .14f)),
            ground = H(e.x, e.z);
        for (int i = 0; i < 11; i++)
        {
            float turn = i * .5712f + .3f * Sin(i * 7),
                size = radius * (.27f + .08f * Sin(i * 5)) * grow,
                gap = radius * (.86f + .12f * Sin(i * 3));
            Obj("kitClod", e.x + gap * Sin(turn), ground + size * .25f - .5f * sink, e.z + gap * Cos(turn), i, size);
        }
        for (int i = 0; i < 9; i++)
        {
            float t = Loop(clock * 1.55f + i * .111f, 1),
                turn = i * 2.4f + Whole(clock * 1.55f + i * .111f) * 1.3f,
                gap = radius * (.5f + 1.5f * t),
                size = radius * .13f * Sat(t * 8) * (1 - sink) * grow;
            Obj("kitClod", e.x + gap * Sin(turn), ground + 5.2f * t * (1 - t) * radius, e.z + gap * Cos(turn), clock * 5 + i, size);
        }
        creatureRendering = creature;
    }
}
