using System.Collections.Generic;
using UnityEngine;

// Leben im Wasser: Korallen und Tang an den Hängen, leuchtende Fischschwärme, Aale und die Bildschirme, die an den
// Abzweigungen den Weg zeigen. Alles entsteht einmal aus der Karte der Rinnen, ohne Zufall aus dem Spiel.
public sealed partial class Fernlicht
{
    const int ReefHues = 6,
        ReefSchools = 18,
        FishPerSchool = 6,
        ReefEels = 9,
        EelLinks = 9;

    struct ReefThing
    {
        public string id;
        public Vector3 at; // relativ zum Startbecken
        public float turn;
        public float size;
        public bool weed;
    }

    /// <summary>Bildschirm: Ort, wohin er zeigt und ob er vor einer Sackgasse warnt.</summary>
    struct ReefScreen
    {
        public Vector3 at;
        public float turn;
        public float arrow; // Winkel des Pfeils: 0 = nach rechts, 90 = weiter geradeaus, 180 = nach links
        public bool cross;
    }

    static readonly Color[] ReefTints =
    {
        new Color(1, .38f, .5f),
        new Color(1, .68f, .2f),
        new Color(.7f, .42f, 1),
        new Color(.25f, .9f, .75f),
        new Color(.3f, .62f, 1),
        new Color(1, .95f, .35f),
    };
    readonly List<ReefThing> reef = new List<ReefThing>();
    readonly List<ReefScreen> reefScreens = new List<ReefScreen>();
    readonly string[] fishPaints = new string[ReefHues];
    readonly string[] fishTails = new string[ReefHues];
    float eelBite; // Zeit bis ein Aal wieder zubeißen kann

    void BuildReef()
    {
        string[] kinds = { "seaCoralA", "seaCoralB", "seaCoralC", "seaCoralD" };
        for (int i = 0; i < ReefHues; i++)
        {
            Color tint = ReefTints[i];
            // Fische: nur die hellen Flächen färben, die Augen bleiben dunkel
            System.Func<Color, Color> paint = c =>
                c.grayscale > .5f && Mathf.Abs(c.r - c.b) < .1f
                    ? tint * Mathf.Lerp(.55f, 1.1f, c.r)
                    : c;
            fishPaints[i] = Repaint("seaFish", i, paint);
            fishTails[i] = Repaint("seaFishTail", i, paint);
            foreach (string kind in kinds)
                Repaint(kind, i, c => Color.Lerp(tint * c.r, Color.white, Mathf.Max(0, c.r - .8f)));
        }
        int n = 0;
        foreach (Vector2Int link in SeaLinks)
        {
            Vector3 from = SeaNodes[link.x],
                to = SeaNodes[link.y];
            Vector2 way = to - from;
            var right = new Vector2(way.y, -way.x).normalized;
            int steps = Whole(way.magnitude / 2.3f);
            for (int i = 0; i < steps; i++)
            for (int s = -1; s <= 1; s += 2, n++)
            {
                float t = (i + Scatter(n)) / steps;
                Vector2 at =
                    (Vector2)from
                    + way * t
                    + right * (s * (Lerp(from.z, to.z, t) - .7f + 3.6f * Scatter(n + 500)));
                float bank = SeaBank(at.x, at.y);
                // Nicht mitten in eine andere Rinne und nicht vor den Kugelfisch
                if (bank < -1.2f || at.y > PufferZ - 10)
                    continue;
                bool weed = Scatter(n + 900) < .3f;
                reef.Add(
                    new ReefThing
                    {
                        id = weed
                            ? "seaWeed"
                            : kinds[n % 4] + "#" + Whole(Scatter(n + 40) * ReefHues),
                        at = new Vector3(at.x, SeaGround(at.x, at.y) - .1f, at.y),
                        turn = 6.28f * Scatter(n + 70),
                        size = .8f + 1.1f * Scatter(n + 110),
                        weed = weed,
                    }
                );
            }
        }
        // Wegweiser: Der längere Weg führt auch zum Ziel, nur links am dritten Knoten ist eine Sackgasse
        AddScreen(5, 20, 90, false);
        AddScreen(0, 50, 0, false);
        AddScreen(-3, 101, 0, false);
        AddScreen(-37, 108, 0, true);
        AddScreen(8, 157, 180, false);
        AddScreen(-6, 192, 90, false);
        AddScreen(14, 192, 90, false);
    }

    void AddScreen(float a, float c, float arrow, bool cross) =>
        reefScreens.Add(
            new ReefScreen
            {
                at = new Vector3(a, Mathf.Min(7.2f, SeaGround(a, c) + 2.7f), c),
                turn = 3.1415927f + .3f * Mathf.Sin(a),
                arrow = arrow,
                cross = cross,
            }
        );

    /// <summary>Mitte eines Schwarms, er zieht in seiner Rinne hin und her.</summary>
    Vector3 SchoolAt(int i)
    {
        Vector2Int link = SeaLinks[i % SeaLinks.Length];
        Vector3 from = SeaNodes[link.x],
            to = SeaNodes[link.y];
        Vector2 at = Vector2.Lerp(
            from,
            to,
            .5f + .42f * Mathf.Sin(clock * (.11f + .02f * (i % 4)) + i * 1.9f)
        );
        return new Vector3(
            RealmX + at.x + 1.8f * Sin(clock * .3f + i),
            3.2f + 2.2f * Scatter(i + 7) + .5f * Sin(clock * .5f + i * 2),
            SeaZ + at.y
        );
    }

    /// <summary>Glied eines Aals auf seiner Bahn durch die Rinne.</summary>
    Vector3 EelPoint(int eel, float t)
    {
        Vector3 node = SeaNodes[1 + eel * 7 % 10];
        float wide = node.z * .8f,
            turn = t * .5f + eel * 2.1f;
        return new Vector3(
            RealmX + node.x + wide * Sin(turn),
            2.4f + 1.1f * Sin(turn * 1.7f + eel) + .16f * Sin(t * 5),
            SeaZ + node.y + wide * .8f * Sin(turn * 2 + eel)
        );
    }

    /// <summary>Wer einen Aal berührt, bekommt einen Schlag.</summary>
    void TickEels(float dt)
    {
        eelBite -= dt;
        if (eelBite > 0 || cfg.eelShock <= 0 || story != StorySwim)
            return;
        var body = new Vector3(x, y + 1, z);
        for (int i = 0; i < ReefEels; i++)
        for (int k = 0; k < EelLinks; k += 2)
        {
            Vector3 at = EelPoint(i, clock - k * .26f);
            if (Vector3.Distance(at, body) > .75f)
                continue;
            eelBite = 2.5f;
            Sound("eelZap", .6f);
            Burst(at.x, at.y, at.z, "kitGlowSpark", 14, .12f);
            Assault("eel", at, cfg.eelShock);
            Vector3 away = (body - at).normalized;
            u += away.x * 3;
            w += away.z * 3;
            boatSpeed *= .5f;
            return;
        }
    }

    void DrawReef()
    {
        if (reef.Count == 0)
            BuildReef();
        float see = cfg.reefSee;
        foreach (ReefThing r in reef)
        {
            float a = RealmX + r.at.x,
                c = SeaZ + r.at.z;
            if (Dist(a - cx, c - cz) > see || !InView(a, c, 3))
                continue;
            float sway = r.weed ? .14f * Sin(clock * 1.1f + r.turn) : .02f * Sin(clock + r.turn);
            forcedGlow = r.weed ? null : CoralGlow();
            Put(r.id, a, r.at.y, c, r.turn, sway, sway * .7f, r.size, r.size, r.size, false);
            forcedGlow = null;
            if (!r.weed && r.turn < 1.6f)
                DrawGlow(
                    new Vector3(a, r.at.y + r.size, c),
                    3 * r.size,
                    .22f * cfg.reefGlow,
                    ReefTints[r.id[r.id.Length - 1] - '0']
                );
        }
        DrawFishSchools(see);
        DrawEels(see);
        DrawScreens(see);
    }

    void DrawFishSchools(float see)
    {
        for (int i = 0; i < ReefSchools; i++)
        {
            Vector3 middle = SchoolAt(i);
            if (Dist(middle.x - cx, middle.z - cz) > see || !InView(middle.x, middle.z, 4))
                continue;
            int hue = i % ReefHues;
            for (int k = 0; k < FishPerSchool; k++)
            {
                float turn = clock * (.55f + .1f * (k % 3)) + k * 1.05f + i,
                    ring = .7f + .35f * k;
                Vector3 at =
                    middle
                    + new Vector3(Sin(turn) * ring, .35f * Sin(turn * 1.7f + k), Cos(turn) * ring);
                // Vor der Figur weichen sie aus
                Vector3 off = at - new Vector3(x, y + 1, z);
                float near = off.magnitude;
                if (near < 2.4f)
                    at += off / Max(.1f, near) * (2.4f - near);
                float size = (.7f + .5f * Scatter(k + i * 9)) * cfg.fishSize;
                Root(at.x, at.y, at.z, turn + 1.57f, 0, .1f * Sin(clock * 9 + k), size);
                forcedGlow = FishGlow();
                Part(fishPaints[hue], 0, 0, 0, 0, 0);
                Put(
                    fishTails[hue],
                    0,
                    0,
                    -.32f,
                    .5f * Sin(clock * 11 + k * 2),
                    0,
                    0,
                    1,
                    1,
                    1,
                    true
                );
                forcedGlow = null;
                DrawGlow(at, 1.5f * size, .5f * cfg.reefGlow, ReefTints[hue]);
            }
        }
    }

    MaterialPropertyBlock fishBlock,
        coralBlock;

    /// <summary>Eigenleuchten der Fische und Bildschirme, schwächer das der Korallen.</summary>
    MaterialPropertyBlock FishGlow() => fishBlock ??= ReefBlock(.8f);

    MaterialPropertyBlock CoralGlow() => coralBlock ??= ReefBlock(.45f);

    static MaterialPropertyBlock ReefBlock(float show)
    {
        var block = new MaterialPropertyBlock();
        block.SetFloat("_GlowRange", 60);
        block.SetFloat("_CanisterShow", show);
        return block;
    }

    void DrawEels(float see)
    {
        for (int i = 0; i < ReefEels; i++)
        {
            Vector3 head = EelPoint(i, clock);
            if (Dist(head.x - cx, head.z - cz) > see || !InView(head.x, head.z, 5))
                continue;
            for (int k = 0; k < EelLinks; k++)
            {
                Vector3 at = EelPoint(i, clock - k * .13f),
                    next = EelPoint(i, clock - (k + 1) * .13f);
                Vector3 way = at - next;
                float thin = k == 0 ? 1 : 1 - .75f * Sq(k / (float)EelLinks);
                parent = Matrix4x4.TRS(
                    at,
                    Quaternion.LookRotation(way),
                    new Vector3(thin, thin, 1)
                );
                Put("seaEelBody", 0, 0, 0, 0, 0, 0, 1, 1, way.magnitude / .42f, true);
                if (k > 0)
                    continue;
                Part("seaEelHead", 0, 0, 0, 0, 0);
                Part("seaEelJaw", 0, -.1f, .1f, .25f + .2f * Sin(clock * 3 + i), 0);
                DrawGlow(at, 1.4f, .3f * cfg.reefGlow, new Color(.9f, 1, .4f));
            }
        }
    }

    void DrawScreens(float see)
    {
        foreach (ReefScreen s in reefScreens)
        {
            float a = RealmX + s.at.x,
                c = SeaZ + s.at.z;
            if (Dist(a - cx, c - cz) > see * 1.4f || !InView(a, c, 3))
                continue;
            var turn = Quaternion.Euler(0, s.turn * Mathf.Rad2Deg, 0);
            parent = Matrix4x4.TRS(new Vector3(a, s.at.y, c), turn, Vector3.one * 1.15f);
            Part("seaScreen", 0, 0, 0, 0, 0);
            float beat = Loop(clock * .8f, 1);
            Color tint = s.cross ? new Color(1, .3f, .25f) : new Color(.35f, 1, .75f);
            forcedGlow = FishGlow();
            // Der Pfeil läuft in seine Richtung, das Kreuz blinkt ruhig
            float slide = s.cross ? 0 : .5f * (beat - .5f),
                angle = 180 - s.arrow;
            if (s.cross)
                Put("seaCross", 0, 0, .06f, 0, 0, 0, .8f + .1f * Sin(clock * 3), .8f, 1, true);
            else
            {
                parent *= Matrix4x4.TRS(
                    new Vector3(0, 0, .06f),
                    Quaternion.Euler(0, 0, angle),
                    Vector3.one * .78f
                );
                Put("seaArrow", slide, 0, 0, 0, 0, 0, 1, 1, 1, true);
            }
            forcedGlow = null;
            DrawGlow(
                new Vector3(a, s.at.y, c) + turn * Vector3.forward * .5f,
                5,
                (.4f + .1f * Sin(clock * 13)) * cfg.reefGlow,
                tint
            );
        }
    }
}
