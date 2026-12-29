using System.Collections.Generic;
using UnityEngine;

// Zusätzliche Dekoration je Biom. Große, harte Stücke sind Hindernisse (DecorHull), Pflanzen und Kleinteile nicht.
// Die Modelle stammen aus Blender/build_props.py (PropModels.bytes).
// Die Plätze hängen nur vom Seed ab. Die Zufallsfolge der Weltgenerierung und die Liste props bleiben unberührt.
public sealed partial class Fernlicht
{
    class DecorKind
    {
        public string id; // Modellname
        public int count; // Anzahl im Biom
        public float range = 48; // Sichtweite in Metern, mal cfg.seeDecor
        public float scale = 1; // mittlere Größe
        public float room = 2.2f; // freier Platz zu Bäumen und Hindernissen
        public bool shore; // großes Stück: nur nahe am Inselrand, abseits der Wege
        public bool pond; // nur am Ufer des Angelteichs
        public bool flat; // braucht ebenen Boden
    }

    class DecorItem
    {
        public DecorKind kind;
        public float x; // Position
        public float y;
        public float z;
        public float turn; // Drehung
        public float size; // Größe
    }

    const int TumbleweedCount = 6; // rollende Steppenläufer rund um die Spielfigur

    static readonly DecorKind[][] decorKinds =
    {
        // Dschungel
        new[]
        {
            new DecorKind
            {
                id = "fernVine",
                count = 26,
                range = 58,
                room = 2.8f,
            },
            new DecorKind
            {
                id = "branchPile",
                scale = 1.35f,
                count = 34,
            },
            new DecorKind
            {
                id = "fernGlow",
                scale = 1.15f,
                count = 62,
                room = 1.5f,
            },
        },
        // Herbst
        new[]
        {
            new DecorKind
            {
                id = "leafPile",
                scale = 1.4f,
                count = 50,
            },
            new DecorKind
            {
                id = "fernMaple",
                count = 34,
                range = 58,
            },
            new DecorKind { id = "logStack", count = 14 },
            new DecorKind
            {
                id = "mushrooms",
                scale = 1.5f,
                count = 48,
                range = 30,
                room = 1.2f,
            },
        },
        // Wüste
        new[]
        {
            new DecorKind
            {
                id = "bones",
                count = 13,
                room = 3,
            },
            new DecorKind
            {
                id = "solarWreck",
                count = 8,
                range = 66,
                room = 4,
            },
        },
        // Schnee
        new[]
        {
            new DecorKind
            {
                id = "snowDrift",
                scale = 1.25f,
                count = 56,
            },
            new DecorKind
            {
                id = "icicles",
                count = 20,
                room = 2.8f,
            },
            new DecorKind
            {
                id = "signalMast",
                count = 9,
                range = 75,
            },
        },
        // Wasser
        new[]
        {
            new DecorKind
            {
                id = "puddle",
                count = 46,
                range = 38,
                flat = true,
            },
            new DecorKind
            {
                id = "fernReed",
                count = 26,
                room = 1.2f,
                pond = true,
            },
            new DecorKind
            {
                id = "fernReed",
                count = 24,
                room = 1.5f,
            },
            new DecorKind
            {
                id = "pipeFall",
                count = 7,
                range = 62,
                room = 3.4f,
                shore = true,
            },
        },
    };

    readonly List<DecorItem> decor = new List<DecorItem>(); // alle Stücke dieser Welt
    readonly List<DecorItem> decorNear = new List<DecorItem>(); // die in diesem Bild sichtbaren
    int worldSolids; // Zahl der Hindernisse ohne Dekoration, sie stehen in solids zuerst
    uint decorState; // eigene Zufallsfolge, unabhängig von Rand

    /// <summary>Zufallszahl der Dekoration.</summary>
    float DecorRand(float a, float b)
    {
        decorState ^= decorState << 13;
        decorState ^= decorState >> 17;
        decorState ^= decorState << 5;
        return a + (b - a) * ((decorState >> 8) / 16777216f);
    }

    /// <summary>Verteilt die Dekoration für den aktuellen Seed. Läuft in Layout nach BuildHulls.</summary>
    void PlaceDecor()
    {
        decor.Clear();
        worldSolids = solids.Count;
        decorState = (uint)worldSeed * 2654435761u + 97u;
        if (decorState == 0)
            decorState = 1;
        for (int k = 0; k < decorKinds.Length; k++)
            foreach (DecorKind kind in decorKinds[k])
                for (int i = 0; i < kind.count; i++)
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    FindDecorSpot(k, kind, out float a, out float c);
                    if (!DecorFits(k, kind, a, c))
                        continue;
                    float h = H(a, c);
                    decor.Add(
                        new DecorItem
                        {
                            kind = kind,
                            x = a,
                            y = h,
                            z = c,
                            turn = DecorRand(0, 6.283f),
                            size = kind.scale * DecorRand(.82f, 1.22f),
                        }
                    );
                    break;
                }
        foreach (DecorItem item in decor)
            DecorHull(item);
    }

    /// <summary>Legt die Hindernisse eines harten Dekorationsstücks an. Maße in Metern bei Größe 1.</summary>
    void DecorHull(DecorItem item)
    {
        Thing p = Spot(item.x, item.y, item.z);
        p.id = item.kind.id;
        p.a = item.turn;
        p.s = item.size;
        if (p.id == "logStack")
            Shape(p, 0, -.3f, 0, 1.62f, 1.33f, 1.64f);
        if (p.id == "fernMaple")
            Shape(p, 0, -.3f, 0, .24f, 2, .24f);
        if (p.id == "icicles")
            Shape(p, 0, -.3f, 0, 2.5f, 2.2f, .86f);
        if (p.id == "signalMast")
            Shape(p, 0, -.3f, 0, .5f, 4.6f, .5f);
        if (p.id == "solarWreck")
            Shape(p, 0, -.4f, 0, 2.2f, 1.6f, 1.4f);
        if (p.id == "pipeFall")
            Shape(p, 0, -.3f, -.65f, 2.6f, 3, 1.8f);
    }

    /// <summary>Würfelt einen Punkt im Biom k.</summary>
    void FindDecorSpot(int k, DecorKind kind, out float a, out float c)
    {
        float side = DecorRand(-60, 60),
            depth = DecorRand(k == BiomeDesert ? 92 : 68, 198);
        if (kind.pond)
        {
            float angle = DecorRand(0, 6.283f),
                rim = DecorRand(13.6f, 15.8f);
            side = pondC + rim * Cos(angle);
            depth = -pondA - rim * Sin(angle);
        }
        if (k == BiomeJungle)
        {
            a = side;
            c = DecorRand(-60, 60);
            return;
        }
        // Lage in der ungedrehten Welt: Herbst +z, Wüste +x, Schnee -z, Wasser -x
        float localX = k == BiomeDesert ? depth : (k == BiomeWater ? -depth : side),
            localZ = k == BiomeDesert || k == BiomeWater ? side : (k == BiomeSnow ? -depth : depth);
        a = RX(k, localX, localZ);
        c = RZ(k, localX, localZ);
    }

    /// <summary>Prüft Biom, Gelände und Abstand zu Start, Wegen, Questorten, Heilstationen, Bäumen und Hindernissen.</summary>
    bool DecorFits(int k, DecorKind kind, float a, float c)
    {
        float edge = Edge(a, c);
        if (Zone(a, c) != k || edge > -5 || kind.shore && edge < -22)
            return false;
        float h = H(a, c);
        if (!kind.pond && h < (kind.shore ? -.75f : -.45f))
            return false;
        if (k == BiomeJungle && (Dist(a, c) < 12 || Dist(a - poolX, c - poolZ) < 14))
            return false;
        if (
            Dist(a + 7, c - 9) < 13 // Wrack
            || Dist(a - gateX, c - gateZ) < 12
            || Dist(a - apeX, c - apeZ) < 9
            || Dist(a - hiveX, c - hiveZ) < 11
            || Dist(a - ropeAX, c - ropeAZ) < 6
            || Dist(a - ropeBX, c - ropeBZ) < 6
            || Dist(a - boxX, c - boxZ) < 8
            || Dist(a - nx, c - nz) < 17
            || Dist(a - mastX, c - mastZ) < 7
        )
            return false;
        if (
            k == BiomeWater
            && !kind.pond
            && Dist(a - RX(k, pondA, pondC), c - RZ(k, pondA, pondC)) < 18
        )
            return false;
        foreach (Thing platform in peaks)
            if (Dist(a - platform.x, c - platform.z) < 12)
                return false;
        foreach (Thing station in fires)
            if (Dist(a - station.x, c - station.z) < 6)
                return false;
        foreach (Thing tree in rocks)
            if (Dist(a - tree.x, c - tree.z) < kind.room)
                return false;
        foreach (Thing solid in solids)
            if (Dist(a - solid.x, c - solid.z) < solid.r + kind.room * .6f)
                return false;
        foreach (DecorItem other in decor)
            if (Dist(a - other.x, c - other.z) < kind.room + other.kind.room)
                return false;
        // Auf steilem Boden würden breite Stücke in der Luft hängen
        float slope = 0;
        for (int i = 0; i < 4; i++)
            slope = Max(slope, Abs(H(a + Sin(i * 1.5708f), c + Cos(i * 1.5708f)) - h));
        return slope < (kind.flat ? .09f : (kind.pond ? 1 : .34f));
    }

    /// <summary>Zeichnet die nächstgelegene Dekoration und die Steppenläufer.</summary>
    void DrawDecor()
    {
        if (Aloft)
        {
            DrawDecorFromAbove();
            return;
        }
        decorNear.Clear();
        float sight = Reach(cfg.seeDecor, LiteDecor);
        int limit = (int)Reach(cfg.decorLimit, LiteDecorCount);
        foreach (DecorItem item in decor)
        {
            float distance = Dist(item.x - cx, item.z - cz);
            if (distance > item.kind.range * sight || Ahead(item.x, item.z) < -3 || HiddenByMenu(item.x, item.z))
                continue;
            int place = decorNear.Count;
            while (
                place > 0
                && Dist(decorNear[place - 1].x - cx, decorNear[place - 1].z - cz) > distance
            )
                place--;
            if (place >= limit)
                continue;
            decorNear.Insert(place, item);
            if (decorNear.Count > limit)
                decorNear.RemoveAt(decorNear.Count - 1);
        }
        foreach (DecorItem item in decorNear)
            DrawDecorItem(item);
        if (biome == BiomeDesert)
            DrawTumbleweeds();
    }

    void DrawDecorItem(DecorItem item)
    {
        string id = item.kind.id;
        float s = item.size;
        if (id == "puddle")
        {
            Obj("puddleRim", item.x, item.y + .03f, item.z, item.turn, s);
            DrawPuddle(item);
            return;
        }
        // Ab hier genügt das Fernmodell. Es hat denselben Umriss
        string far = DecorFar(id);
        if (far != null && Dist(item.x - cx, item.z - cz) > cfg.decorDetail)
            id = far;
        Obj(id, item.x, item.y - .03f * s, item.z, item.turn, s * DecorSize(item.kind.id));
        id = item.kind.id;
        if (id == "signalMast")
        {
            // Langsames Blinken, jeder Mast im eigenen Takt
            float glow = Sq(Max(0, Sin(clock * 1.3f + item.turn * 3)));
            Obj("light", item.x, item.y + 4.27f * s, item.z, 0, (.05f + .13f * glow) * s * Glow(cfg.glowSignal, item.x, item.z));
        }
        if (id == "pipeFall")
            DrawWaterfall(item);
    }

    /// <summary>Pfütze mit dem Wellen- und Glanzbild des Meeres.</summary>
    void DrawPuddle(DecorItem item)
    {
        if (!meshes.TryGetValue("puddle", out Mesh model))
            return;
        Graphics.DrawMesh(
            model,
            Matrix4x4.TRS(
                new Vector3(item.x, item.y + .06f, item.z),
                Rotation(item.turn, 0, 0),
                Vector3.one * item.size
            ),
            materials[2],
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

    /// <summary>Wasserstrahl, Becken und Gischt am Kühlrohr.</summary>
    void DrawWaterfall(DecorItem item)
    {
        float s = item.size,
            si = Sin(item.turn),
            co = Cos(item.turn);
        float pulse = 1 + .05f * Sin(clock * 7.3f + item.turn);
        Put(
            "fallStream",
            item.x,
            item.y,
            item.z,
            item.turn,
            0,
            0,
            s * (1 + .09f * Sin(clock * 11 + item.turn)),
            s,
            s * pulse,
            false
        );
        float baseX = item.x + si * 1.2f * s,
            baseZ = item.z + co * 1.2f * s;
        DrawPuddle(
            new DecorItem
            {
                x = baseX,
                y = item.y + .05f,
                z = baseZ,
                turn = item.turn,
                size = s * .78f,
            }
        );
        if (Dist(item.x - cx, item.z - cz) > cfg.seeEffects)
            return;
        for (int i = 0; i < 6; i++)
        {
            float t = Loop(clock * 1.5f + i * .167f, 1),
                angle = i * 2.4f + Whole(clock * 1.5f + i * .167f);
            float out_ = (.12f + .5f * t) * s;
            Obj(
                "flake",
                baseX + Sin(angle) * out_,
                item.y + (.1f + 1.5f * t * (1 - t)) * s,
                baseZ + Cos(angle) * out_,
                angle,
                .06f * (1 - t) * s
            );
        }
    }

    /// <summary>Steppenläufer, die mit dem Wüstenwind über den Sand rollen und dabei leicht hüpfen.</summary>
    void DrawTumbleweeds()
    {
        const float field = 90; // Kantenlänge des Bereichs um die Spielfigur
        for (int i = 0; i < TumbleweedCount; i++)
        {
            float size = .75f + .2f * (i % 4),
                travel = clock * cfg.sandWind * cfg.wind * (.3f + .06f * (i % 3));
            // An die Welt gebunden: Nur am Rand des Bereichs springt ein Busch auf die andere Seite
            float px = x + Loop(i * 37.7f + travel - x, field) - field * .5f;
            float pz = z + Loop(i * 23.3f + 3.5f * Sin(travel * .06f + i) - z, field) - field * .5f;
            if (Zone(px, pz) != BiomeDesert || Edge(px, pz) > -4)
                continue;
            float h = H(px, pz);
            if (h < -1)
                continue;
            float fade = Sat((field * .5f - Max(Abs(px - x), Abs(pz - z))) * .25f);
            if (fade < .02f || Ahead(px, pz) < -2)
                continue;
            float radius = .5f * size;
            float hop = Abs(Sin(travel * .55f + i * 1.7f));
            Put(
                "tumbleweed",
                px,
                h + radius * .9f + .34f * hop * hop,
                pz,
                0,
                i,
                -travel / radius,
                size * fade,
                size * fade,
                size * fade,
                false
            );
        }
    }
}
