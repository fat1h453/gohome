using UnityEngine;

// Greifhaken: welche Station erreichbar ist, der Haken auf dem Weg zum Anker und das schwingende Seil.
// Der Ablauf nach dem Auslösen: Der Haken schnellt los und wird kurz vor dem Mast vom Anker angezogen (hookTime). Erst
// danach zieht das Seil die Figur, siehe Travel. Während des ganzen Flugs läuft eine Welle durch das Seil.
public sealed partial class Fernlicht
{
    const float PlateauRadius = 11.5f; // ebene Fläche der Hügel, siehe H
    const float SteepSlope = 1.31f; // ab dieser Steigung kommt man in der Wüste nicht mehr hinauf

    float hookLeft = 0; // Restzeit, bis der Haken am Anker sitzt (s)
    float hookStart = 0; // Zeitpunkt des Auswerfens (Spieluhr)
    float footing = 0; // Höhe, auf der die Figur zuletzt stand

    readonly Vector3[] ropeHands = new Vector3[2]; // Hände in der Welt, links und rechts, aus DrawExplorer
    Mesh ropeMesh; // Seil als Schlauch, wird je Bild verformt
    readonly Vector3[] ropePoints = new Vector3[RopeRings * RopeSides];
    const int RopeRings = 44,
        RopeSides = 5;

    /// <summary>Öse am Mast der Zielstation, dort sitzt der Haken.</summary>
    Vector3 HookPlace => new Vector3(gx + 1.55f, gy + 2.18f, gz);

    /// <summary>Station, auf der die Figur steht: 0 ist das Tor, 1 bis 5 sind die Hügel, -1 heißt am Boden.</summary>
    int StationHere()
    {
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing p = Anchor(i);
            if (Abs(y - p.y) < 2.12f && D(p.x, p.z) < (i == 0 ? 4.4f : PlateauRadius + 1))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Sucht die Station, auf die die Spielfigur schaut. Von einer Station geht es nur zu ihren Nachbarn, vom
    /// Wüstenboden nur auf die untersten Hügel. Der höchste ist vom Boden aus nie erreichbar.
    /// </summary>
    int TetherTarget()
    {
        int here = StationHere(),
            fromGround = Mathf.Min(Mathf.RoundToInt(cfg.grappleGround), peaks.Count - 1),
            best = -1;
        if (here < 0 && DX(x, z) < 87)
            return -1;
        float score = -2,
            bestDistance = 999;
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing t = Anchor(i);
            float dis = D(t.x, t.z);
            if (dis > cfg.grappleRange || dis < 2.1f)
                continue;
            if (here >= 0 ? Abs(i - here) != 1 : i < 1 || i > fromGround)
                continue;
            float facing = ((t.x - x) * Sin(yaw) + (t.z - z) * Cos(yaw)) / dis;
            if (facing > score + .025f || (Abs(facing - score) <= .025f && dis < bestDistance))
            {
                best = i;
                score = facing;
                bestDistance = dis;
            }
        }
        // Abseits des Masts erscheint der Hinweis nur, wenn man zum Ziel schaut
        bool atMast = here >= 0 && D(Anchor(here).x, Anchor(here).z) < 4.4f;
        return atMast || score > .55f ? best : -1;
    }

    /// <summary>Schlägt den Greifhaken vor, wenn eine Station erreichbar ist.</summary>
    void OfferGrapple()
    {
        if (!HasGrapple || latch > 0)
            return;
        int target = TetherTarget();
        if (target < 0)
            return;
        Thing next = Anchor(target);
        action = StationHere() >= 0 ? ActionGrapple : ActionGrappleReturn;
        promptX = next.x;
        promptY = next.y + 2.86f;
        promptZ = next.z;
    }

    /// <summary>Wirft den Haken aus. Die Figur bleibt stehen, bis er sitzt.</summary>
    void Tether()
    {
        if (!HasGrapple || grapple > 0 || latch > 0)
            return;
        int best = TetherTarget();
        if (best < 0)
            return;
        Thing p = Anchor(best);
        gx = p.x;
        gy = p.y;
        gz = p.z;
        markIndex = best;
        startX = x;
        startY = y;
        startZ = z;
        grapple = 1;
        hookLeft = Max(.01f, cfg.hookTime);
        hookStart = clock;
        u = 0;
        v = 0;
        w = 0;
        walkRate = 0;
        ResetBoost();
        dir = Atan2(gx - x, gz - z);
        Sound("rope", .86f);
    }

    /// <summary>Lässt den Haken fliegen. Liefert true, solange die Figur noch warten muss.</summary>
    bool HookFlying(float dt)
    {
        if (hookLeft <= 0)
            return false;
        hookLeft -= dt;
        if (hookLeft > 0)
            return true;
        hookLeft = 0;
        Vector3 at = HookPlace;
        SoundAt("hookSnap", .8f, at.x, at.y, at.z);
        Sound("hookSnap", .4f);
        Burst(at.x, at.y, at.z, "ember", 12, .08f);
        shake = .091f;
        return false;
    }

    /// <summary>
    /// Steiler Hang in der Wüste, der höher liegt als der letzte Standplatz der Figur. In der Luft wirkt er wie eine
    /// Wand. Sonst käme man mit vielen kleinen Sprüngen ohne Greifhaken auf jeden Hügel.
    /// </summary>
    bool ClimbsHill(float a, float c)
    {
        if (grounded)
            footing = y;
        if (DX(a, c) <= 87)
            return false;
        float next = H(a, c),
            way = Dist(a - x, c - z);
        return way > .0001f && next > footing + .2f && next - H(x, z) > SteepSlope * way;
    }

    /// <summary>
    /// Ort des Hakens im Flug von 0 bis 1. Er wird langsamer, bis ihn der Magnet auf dem letzten Stück an den Anker
    /// reißt.
    /// </summary>
    Vector3 HookAt(float t)
    {
        float reach = t < .62f ? .72f * (1 - Sq(1 - t / .62f)) : .72f + .28f * Sq((t - .62f) / .38f);
        var from = new Vector3(startX, startY + 1.3f, startZ);
        return Vector3.Lerp(from, HookPlace, reach)
            + Vector3.up * (1.3f * Sin(reach * 3.1415927f) * (1 - t));
    }

    /// <summary>Zeichnet Haken, Magnetpuls und Seil. Läuft nach der Figur, weil das Seil in ihren Händen beginnt.</summary>
    void DrawGrapple()
    {
        if (grapple <= 0)
            return;
        float since = clock - hookStart,
            t = hookLeft > 0 ? Sat(since / Max(.01f, cfg.hookTime)) : 1,
            seated = since - cfg.hookTime; // Sekunden, seit der Haken sitzt
        Vector3 anchor = HookPlace,
            hook = HookAt(t),
            way = anchor - new Vector3(startX, startY + 1.3f, startZ);
        // Am Anker zittert er kurz nach
        float shiver = seated > 0 ? .3f * Mathf.Exp(-9 * seated) * Sin(seated * 60) : 0,
            throwing = 1 - Curve(Sat(t * 4)); // verlässt gerade die Hand
        const float size = 1.2f;
        // Der Haken zeigt vom Seil weg, seine Krümmung greift von oben um den Anker
        Vector3 along = way.normalized,
            side = Vector3.Cross(Vector3.up, along).normalized;
        Quaternion turn = Quaternion.AngleAxis(shiver * Mathf.Rad2Deg, side) * Quaternion.LookRotation(side, -along);
        Vector3 bend = turn * new Vector3(.09f, -.5f, 0) * size, // Innenseite des Bogens ab dem Seilende
            knot = Vector3.Lerp(hook - bend, ropeHands[1] + along * cfg.hookGripGap, throwing);
        parent = Matrix4x4.TRS(knot, turn, Vector3.one * size);
        DrawHookOnRope();
        DrawMagnet(anchor, t, seated);
        DrawRope(knot);
    }

    /// <summary>Ringe, die sich vor dem Einrasten um den Anker zusammenziehen und danach aufplatzen.</summary>
    void DrawMagnet(Vector3 at, float t, float seated)
    {
        if (seated > .45f)
            return;
        for (int i = 0; i < 3; i++)
        {
            float size =
                seated <= 0
                    ? (1.7f - .45f * i) * (1 - Sq(t)) + .16f
                    : (.2f + (2.2f + .8f * i) * seated) * Sat((.45f - seated) * 6);
            Put("ring", at.x, at.y, at.z, dir, 1.5707963f, 0, size, size, size, false);
        }
    }

    /// <summary>
    /// Seil vom losen Ende durch beide Hände zum Haken. Die Welle läuft wie eine La Ola von der Figur zum Anker, an den
    /// Händen und am Haken bleibt das Seil fest.
    /// </summary>
    void DrawRope(Vector3 hook)
    {
        if (!ropeMesh)
            BuildRopeMesh();
        Vector3 front = ropeHands[1],
            back = ropeHands[0],
            way = hook - front;
        float length = way.magnitude;
        if (length < .05f)
            return;
        Vector3 along = way / length,
            side = Vector3.Cross(Vector3.up, along).normalized,
            rise = Vector3.Cross(along, side);
        float height = Min(cfg.ropeWaveHeight, length * .16f),
            turns = 6.2831853f / Max(.5f, cfg.ropeWaveLength),
            phase = clock * cfg.ropeWaveSpeed * 6.2831853f;
        const int tail = 6; // Ringe hinter der vorderen Hand
        // Kurze Stücke am Knoten nicht auf die volle Länge verdrillen.
        float twist = .5f * Sat(length / (RopeRings * .042f));
        Vector3 last = Vector3.zero,
            heading = along;
        for (int i = 0; i < RopeRings; i++)
        {
            Vector3 at;
            if (i < tail)
            {
                // Loses Ende: hängt unter der hinteren Hand und weht nach
                float k = i / (float)tail;
                Vector3 end =
                    back
                    + Vector3.down * .55f
                    - along * .35f
                    + side * (.09f * Sin(clock * 9));
                at =
                    k < .6f
                        ? Vector3.Lerp(end, back, k / .6f)
                        : Vector3.Lerp(back, front, (k - .6f) / .4f);
            }
            else
            {
                float k = (i - tail) / (float)(RopeRings - 1 - tail),
                    gap = (1 - k) * length, // Abstand vom Haken, damit die Welle beim Verkürzen ruhig weiterläuft
                    fixedEnds = Mathf.Pow(Max(0, Sin(k * 3.1415927f)), .6f),
                    wave = -gap * turns - phase;
                at =
                    front
                    + way * k
                    + rise * (height * fixedEnds * Sin(wave))
                    + side * (.3f * height * fixedEnds * Cos(wave));
            }
            if (i > 0 && (at - last).sqrMagnitude > .000001f)
                heading = (at - last).normalized;
            Vector3 left = Vector3.Cross(Vector3.up, heading);
            left = left.sqrMagnitude < .01f ? side : left.normalized;
            Vector3 top = Vector3.Cross(heading, left);
            float radius = Lerp(.017f, .042f, Smooth01(Sat((at - front).magnitude / .26f)));
            float angle = Min(i, tail) * .5f + Max(0, i - tail) * twist;
            for (int j = 0; j < RopeSides; j++)
            {
                float turn = 6.2831853f * j / RopeSides + angle;
                ropePoints[i * RopeSides + j] =
                    at + (left * Cos(turn) + top * Sin(turn)) * radius;
            }
            last = at;
        }
        ropeMesh.vertices = ropePoints;
        ropeMesh.RecalculateBounds();
        Graphics.DrawMesh(
            ropeMesh,
            Matrix4x4.identity,
            materials[0],
            0,
            viewCamera,
            0,
            null,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }

    /// <summary>Legt Flächen und Farben des Seils an. Je Bild ändern sich danach nur die Punkte.</summary>
    void BuildRopeMesh()
    {
        var colors = new Color32[ropePoints.Length];
        var triangles = new int[(RopeRings - 1) * RopeSides * 6];
        for (int i = 0; i < ropePoints.Length; i++)
            colors[i] =
                (i / RopeSides + i % RopeSides) % 3 == 0
                    ? new Color32(140, 98, 52, 255)
                    : new Color32(204, 160, 92, 255);
        for (int i = 0; i < RopeRings - 1; i++)
        for (int j = 0; j < RopeSides; j++)
        {
            int a = i * RopeSides + j,
                b = i * RopeSides + (j + 1) % RopeSides,
                at = (i * RopeSides + j) * 6;
            triangles[at] = a;
            triangles[at + 1] = triangles[at + 4] = a + RopeSides;
            triangles[at + 2] = triangles[at + 3] = b;
            triangles[at + 5] = b + RopeSides;
        }
        ropeMesh = new Mesh { name = "grappleRope" };
        ropeMesh.MarkDynamic();
        ropeMesh.vertices = ropePoints;
        ropeMesh.colors32 = colors;
        ropeMesh.triangles = triangles;
        meshes[ropeMesh.name] = ropeMesh; // OnDestroy gibt alle Modelle dieser Liste frei
    }

    /// <summary>Haltung beim Auswerfen: Die rechte Hand schleudert den Haken, die linke hält das Seil.</summary>
    void PoseHook()
    {
        if (grapple <= 0 || hookLeft <= 0)
            return;
        float t = Sat((clock - hookStart) / Max(.01f, cfg.hookTime)),
            weight = Curve(Sat(t * 4));
        Vector3 local = torsoMatrix.inverse.MultiplyPoint3x4(HookPlace).normalized;
        ReachLocal(1, new Vector3(.24f, .45f, .1f) + local * .55f, weight);
        ReachLocal(-1, new Vector3(-.1f, .2f, .36f), weight);
        torsoLean.Aim(.16f, weight);
        torsoTwist.Aim(-.35f * weight, weight);
        hipHeight.goal -= .05f * weight;
    }
}
