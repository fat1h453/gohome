using UnityEngine;

// Lianen als hängende Ketten. Jedes Glied folgt der Schwerkraft und seinem Schwung, nur die Aufhängung und die Stelle, an
// der ein Affe zugreift, sind fest. Dadurch biegt sich die Liane, dehnt sich unter seinem Gewicht, und ihr freies Ende
// schwingt nach. Den Weg des Affen legt Fernlicht.TreeLife.cs fest. Regler: Debug-Seite Wildlife.
public sealed partial class Fernlicht
{
    const int VineLinks = 15; // Glieder einer Liane
    const int VineHold = 12; // an diesem Glied hält sich der Affe fest, der Rest hängt unter ihm
    const float VineFade = 3.4f; // so lange pendelt sie danach aus und zieht sich hoch (s)

    // Griff der Hände relativ zu den Füßen eines Affen, siehe DrawMonkey bei Mood.grip = 1
    static readonly Vector3 MonkeyGrip = new Vector3(0, 1.45f, .09f);

    class Vine
    {
        public readonly Vector3[] at = new Vector3[VineLinks + 1];
        public readonly Vector3[] last = new Vector3[VineLinks + 1]; // Stand davor, zum Schwung und zum Glätten
        public Vector3 pivot;
        public float link; // Länge eines Glieds
        public float time; // Sekunden seit dem Zugreifen
        public float free; // Sekunden seit dem Loslassen
        public bool held;
    }

    /// <summary>Hängt eine neue Liane auf. Sie fällt von der Aufhängung zu den Händen des Affen herunter.</summary>
    void HangVine(Animal e)
    {
        var vine = new Vine
        {
            pivot = e.playPivot,
            link = e.playRope * (1 + cfg.vineSlack) / VineHold,
            held = true,
        };
        Vector3 way = (e.playFrom - vine.pivot).normalized;
        for (int i = 0; i <= VineLinks; i++)
            vine.at[i] = vine.last[i] = vine.pivot + way * (.04f * i * vine.link);
        e.vine = vine;
    }

    /// <summary>Bewegt alle Lianen um einen Schritt.</summary>
    void TickVines(float dt)
    {
        foreach (Animal e in creatures)
        {
            Vine vine = e.vine;
            if (vine == null)
                continue;
            vine.time += dt;
            vine.held = e.play == PlaySwing && e.health > 0;
            if (!vine.held)
                vine.free += dt;
            if (vine.free > VineFade || D(vine.pivot.x, vine.pivot.z) > BranchSight + 12)
            {
                e.vine = null;
                continue;
            }
            StepVine(vine, vine.held ? VineGrab(e) : default, dt);
        }
    }

    /// <summary>Stelle, an der die Hände des Affen gerade zugreifen.</summary>
    static Vector3 VineGrab(Animal e) =>
        new Vector3(e.x, e.y, e.z) + Rotation(e.dir, e.slope, 0) * MonkeyGrip;

    void StepVine(Vine vine, Vector3 hands, float dt)
    {
        // Beim Zugreifen wächst sie herunter, nach dem Loslassen zieht sie sich langsam hoch
        float grow =
                Curve(Sat(vine.time / SwingReach))
                * (1 - Curve(Sat((vine.free - .9f) / (VineFade - .9f)))),
            link = Max(.01f, vine.link * grow),
            drag = Mathf.Exp(-dt * Lerp(2.4f, .25f, cfg.vineLoose));
        bool gripped = vine.held && vine.time > SwingReach * .8f;
        for (int i = 1; i <= VineLinks; i++)
        {
            Vector3 speed = Vector3.ClampMagnitude(vine.at[i] - vine.last[i], 28 * dt) * drag;
            vine.last[i] = vine.at[i];
            vine.at[i] += speed + Vector3.down * (15 * dt * dt);
            // Ein Hauch Wind, damit das freie Ende nie ganz still hängt
            vine.at[i].x += .05f * dt * Sin(clock * 1.3f + i * .5f + vine.pivot.z) * cfg.vineLoose;
        }
        vine.last[0] = vine.at[0] = vine.pivot;
        for (int pass = 0; pass < 14; pass++)
        {
            if (gripped)
                vine.at[VineHold] = hands;
            for (int i = 0; i < VineLinks; i++)
            {
                Vector3 way = vine.at[i + 1] - vine.at[i];
                float length = way.magnitude;
                // Eine Liane zieht, aber sie schiebt nicht
                if (length <= link || length < .0001f)
                    continue;
                Vector3 fix = way * ((length - link) / length);
                bool upper = i == 0,
                    lower = gripped && i + 1 == VineHold;
                float share =
                    upper ? 1
                    : lower ? 0
                    : .5f;
                if (!upper && !(gripped && i == VineHold))
                    vine.at[i] += fix * (1 - share);
                else
                    share = 1;
                if (!lower)
                    vine.at[i + 1] -= fix * share;
            }
        }
        if (gripped)
            vine.at[VineHold] = hands;
    }

    void DrawVines()
    {
        foreach (Animal e in creatures)
        {
            Vine vine = e.vine;
            if (vine == null || D(vine.pivot.x, vine.pivot.z) > BranchSight)
                continue;
            // Zwischen zwei Rechenschritten wie alles Bewegte, am Griff genau in den gezeigten Händen
            Vector3 Shown(int i) => Vector3.Lerp(vine.last[i], vine.at[i], betweenPart);
            Vector3 off = vine.held && vine.time > SwingReach * .8f
                    ? VineGrab(e) - Shown(VineHold)
                    : Vector3.zero,
                from = Shown(0);
            for (int i = 1; i <= VineLinks; i++)
            {
                Vector3 to = Shown(i) + off * Sat(1 - Abs(i - VineHold) * .34f),
                    way = to - from;
                float length = way.magnitude,
                    thick = .034f * (1 - .035f * i);
                if (length > .004f)
                {
                    parent = Matrix4x4.TRS(
                        from,
                        Quaternion.FromToRotation(Vector3.down, way)
                            * Quaternion.Euler(0, i * 77, 0),
                        new Vector3(thick, length, thick)
                    );
                    Put("kitVineLink", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
                }
                from = to;
            }
        }
    }
}
