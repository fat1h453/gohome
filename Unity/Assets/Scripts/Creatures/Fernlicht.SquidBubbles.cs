using UnityEngine;

// Blubberblasen des Königstintenfischs. Sie steigen aus dem Zepter, verfolgen die Figur langsamer, als sie rennen
// kann, und zerplatzen an ihr, an Hindernissen, durch Schläge und Schneebälle oder nach einigen Sekunden.
// Der Vorrat ist fest, im Spiel entstehen keine neuen Objekte. Werte: Debug-Menü, Seite Animals.
public sealed partial class Fernlicht
{
    class Bubble
    {
        public bool alive;
        public Animal owner; // Tintenfisch, der sie geschickt hat
        public Vector3 at; // Position
        public Vector3 speed; // Geschwindigkeit
        public float left; // Restzeit (s)
        public float age; // Alter (s)
        public float size; // Radius (m)
        public float seed; // Zufallswert für Schlingern und Schwarmabstand
        public Vector3 before; // Glättung, siehe Fernlicht.Smoothing.cs
        public Vector3 now;
    }

    readonly Bubble[] bubbles = MakeBubbles(40);
    readonly Matrix4x4[] bubbleAt = new Matrix4x4[40];
    int bubblesAlive;

    static Bubble[] MakeBubbles(int count)
    {
        var all = new Bubble[count];
        for (int i = 0; i < count; i++)
            all[i] = new Bubble();
        return all;
    }

    /// <summary>Blasring des Zepters in der Welt. sweep: -1 bis 1, das Zepter schwenkt beim Zaubern hin und her.</summary>
    static Vector3 SquidWand(Animal e, float sweep) =>
        new Vector3(e.x, e.y, e.z) + Rotation(e.dir, 0, 0) * WandAt(sweep);

    /// <summary>Lage des Blasrings zum Tier: neben dem Monitor, im Bogen geschwenkt.</summary>
    static Vector3 WandAt(float sweep) => new Vector3(.8f + .35f * sweep, 2.4f, .75f);

    void SendBubble(Animal e, int number)
    {
        foreach (Bubble b in bubbles)
        {
            if (b.alive)
                continue;
            float sweep = SquidSweep(e.night.time);
            b.alive = true;
            b.owner = e;
            b.at = b.before = b.now = SquidWand(e, sweep);
            b.speed =
                Rotation(e.dir + sweep * 1.1f, -.5f, 0) * Vector3.forward * Rand(3.4f, 5.2f);
            b.left = cfg.squidBubbleLife * Rand(.85f, 1.1f);
            b.age = 0;
            b.size = cfg.squidBubbleSize * Rand(.75f, 1.25f);
            b.seed = number * 2.4f + Rand(0, 1);
            return;
        }
    }

    static float SquidSweep(float time) => Sin(time * 11);

    /// <summary>Bewegt alle Blasen. Sie kreisen als Schwarm um die Brust der Figur und treffen nacheinander.</summary>
    void TickBubbles(float dt)
    {
        bubblesAlive = 0;
        foreach (Bubble b in bubbles)
        {
            if (!b.alive)
                continue;
            b.age += dt;
            b.left -= dt;
            if (b.left <= 0)
            {
                PopBubble(b);
                continue;
            }
            var chest = new Vector3(x, y + (sneak ? .85f : 1.15f), z);
            float far = (chest - b.at).magnitude;
            // Aus der Ferne zielt jede Blase auf einen eigenen Punkt, so bleibt der Schwarm breit
            Vector3 spread =
                new Vector3(Sin(b.seed * 3 + clock), .35f + .5f * Sin(b.seed * 5), Cos(b.seed * 3 + clock))
                * Min(1.6f, far * .28f);
            Vector3 wish = (chest + spread - b.at).normalized;
            float pace = Mathf.Lerp(b.speed.magnitude, cfg.squidBubbleSpeed, dt * 2.2f);
            Vector3 way = Vector3.RotateTowards(
                b.speed.normalized,
                wish,
                cfg.squidBubbleSteer * Sat(b.age * 1.6f) * dt,
                0
            );
            b.speed = way * pace;
            foreach (Bubble other in bubbles)
            {
                if (other == b || !other.alive)
                    continue;
                Vector3 gap = b.at - other.at;
                float room = (b.size + other.size) * 1.1f,
                    square = gap.sqrMagnitude;
                if (square < room * room && square > .0001f)
                    b.speed += gap / Sqrt(square) * (4 * dt);
            }
            Vector3 step =
                (b.speed + new Vector3(0, .35f * Sin(clock * 3.1f + b.seed * 4), 0)) * dt;
            float free = Segment(b.at.x, b.at.y, b.at.z, step.x, step.y, step.z, .06f, false);
            b.at += step;
            float ground = Max(H(b.at.x, b.at.z), -1) + b.size + .12f;
            if (b.at.y < ground)
                b.at.y = Lerp(b.at.y, ground, dt * 9);
            if (free < .99f)
            {
                PopBubble(b);
                continue;
            }
            if (BodyGap(b.at) < b.size + .2f)
            {
                PopBubble(b);
                Assault(b.owner.id, b.at, AnimalDamage(b.owner, NightLevel()));
                if (state != StatePlaying)
                {
                    ClearBubbles();
                    return;
                }
                continue;
            }
            if (
                snowballFlying
                && (snowballPosition - b.at).sqrMagnitude < Sq(b.size + .22f)
            )
            {
                PopBubble(b);
                continue;
            }
            bubblesAlive++;
        }
    }

    void PopBubble(Bubble b)
    {
        b.alive = false;
        Burst(b.at.x, b.at.y, b.at.z, "flake", 4, .035f);
        SoundAt("bubblePop", .4f, b.at.x, b.at.y, b.at.z);
    }

    /// <summary>Ein Faustschlag lässt die Blasen vor der Figur platzen.</summary>
    void PunchBubbles()
    {
        foreach (Bubble b in bubbles)
        {
            Vector3 way = b.at - new Vector3(x, y + 1.1f, z);
            if (
                b.alive
                && way.magnitude < cfg.punchReach * .85f
                && way.x * Sin(yaw) + way.z * Cos(yaw) > .3f * way.magnitude
            )
                PopBubble(b);
        }
    }

    /// <summary>Ohne ihren Tintenfisch platzen die Blasen bald.</summary>
    void FadeBubbles()
    {
        foreach (Bubble b in bubbles)
            b.left = Min(b.left, .2f + .1f * Abs(b.seed % 5));
    }

    void ClearBubbles()
    {
        foreach (Bubble b in bubbles)
            b.alive = false;
        bubblesAlive = 0;
    }

    /// <summary>Alle Blasen in einem Zeichenaufruf. Es sind offene Ringe, die immer zur Kamera schauen.</summary>
    void DrawBubbles()
    {
        if (
            bubblesAlive == 0
            || state != StatePlaying && (state != StatePaused || resumeState != StatePlaying)
            || !meshes.TryGetValue("squidBubble", out Mesh mesh)
        )
            return;
        Quaternion face = Rotation(ang, pan, 0);
        int count = 0;
        foreach (Bubble b in bubbles)
        {
            if (!b.alive)
                continue;
            // Wächst beim Entstehen und bläht sich kurz vor dem Platzen auf
            float size =
                b.size
                * Curve(Sat(b.age * 4))
                * (1 + .07f * Sin(clock * 6 + b.seed * 7) + .35f * Sat(1 - b.left * 4));
            bubbleAt[count++] = Matrix4x4.TRS(
                b.at,
                face * Quaternion.Euler(0, 0, 14 * Sin(clock * 1.4f + b.seed)),
                Vector3.one * size
            );
        }
        if (count > 0)
            Graphics.DrawMeshInstanced(
                mesh,
                0,
                NightGlow(),
                bubbleAt,
                count,
                null,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false,
                0,
                viewCamera,
                UnityEngine.Rendering.LightProbeUsage.Off
            );
    }
}
