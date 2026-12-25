using System.Collections.Generic;
using UnityEngine;

// Kollisionskörper und Kollisionsauflösung.
public sealed partial class Fernlicht
{
    List<Thing> solids = new List<Thing>(); // feste Hindernisse
    float solvedX = 0; // Ergebnis von Resolve: Position
    float solvedZ = 0; // Ergebnis von Resolve: Position
    float solvedFloor = 0; // Ergebnis von Resolve: Standhöhe auf Hindernissen
    float solvedRoof = 999; // Ergebnis von Resolve: höchste erlaubte Höhe
    float cameraReach = 1; // Anteil des freien Kameraabstands
    float lastCameraTime = 0; // Zeitpunkt der letzten Kameraberechnung
    List<BoxCollider> pickups = new List<BoxCollider>();
    List<CapsuleCollider> actors = new List<CapsuleCollider>();

    /// <summary>Liefert den Lautstärkeregler, der zu einem Klang gehört. Wird derzeit nirgends aufgerufen.</summary>
    float Volume(string id)
    {
        if (
            id == "cold"
            || id == "shiver"
            || id == "burn"
            || id == "panting"
            || id == "well"
            || id == "heal"
            || id == "pain0"
            || id == "pain1"
            || id == "talk0"
            || id == "talk1"
            || id == "talk2"
            || id == "old0"
            || id == "old1"
            || id == "old2"
            || id == "radioTalk"
            || id == "breath"
            || id == "ouch"
            || id == "jump"
        )
            return bodySounds;
        if (
            id == "monkeys"
            || id == "frogs"
            || id == "fox"
            || id == "gorilla"
            || id == "gorillaAtk"
            || id == "foxAtk"
            || id == "wolfAtk"
            || id == "crabAtk"
            || id == "beetleAtk"
            || id == "chirp"
            || id == "splash"
            || id == "fire"
            || id == "squirrel"
            || id == "wolf"
            || id == "crab"
            || id == "beetle"
            || id == "bee"
            || id == "fly"
        )
            return nature * Mathf.Lerp(.58f, 1f, daylight);
        return effects;
    }

    /// <summary>Legt einen gedrehten Quader als festes Hindernis an.</summary>
    void Box(
        string id,
        float a,
        float b,
        float c,
        float width,
        float height,
        float depth,
        float yawAngle
    )
    {
        Thing o = Spot(a, b, c);
        o.id = id;
        o.rx = width * .5f;
        o.rz = depth * .5f;
        o.top = b + height;
        o.a = yawAngle;
        o.ca = Cos(yawAngle);
        o.sa = Sin(yawAngle);
        o.r = Dist(o.rx, o.rz);
        solids.Add(o);
    }

    /// <summary>Legt einen Quader relativ zu einem Objekt an (Position, Drehung und Größe des Objekts werden übernommen).</summary>
    void Shape(Thing p, float a, float b, float c, float width, float height, float depth)
    {
        float co = Cos(p.a),
            si = Sin(p.a);
        Box(
            p.id,
            p.x + (co * a + si * c) * p.s,
            p.y + b * p.s,
            p.z + (co * c - si * a) * p.s,
            width * p.s,
            height * p.s,
            depth * p.s,
            p.a
        );
    }

    /// <summary>Erzeugt die Hindernisse, die zu einem platzierten Objekt gehören.</summary>
    void StaticHull(Thing p)
    {
        string id = p.id;
        if (id == "peak")
            Shape(p, 0, 0, 0, 12, 22, 12);
        if (id == "rock")
            Shape(p, 0, -.34f, 0, 1.52f, 1.17f, 1.26f);
        if (id == "ice")
            Shape(p, 0, -.31f, 0, 1.69f, 2.88f, 1.01f);
        if (id == "spire")
            Shape(p, 0, -2, 0, 5.91f, 14.43f, 5.9f);
        if (id == "lamp")
            Shape(p, 0, -.32f, 0, .32f, 2.29f, .32f);
        if (id == "crate")
            Shape(p, 0, -.23f, 0, 1.34f, 1.36f, 1.28f);
        if (id == "wood")
            Shape(p, 0, -.36f, 0, 1.15f, 1.8f, 1.15f);
        if (id == "jug")
            Shape(p, 0, -.08f, 0, .67f, .89f, .65f);
        if (id == "ruin")
        {
            for (int j = -1; j <= 1; j += 2)
                Shape(p, 2.26f * j, -.5f, 0, .78f, 3.6f, .78f);
            Shape(p, 0, 3.38f, 0, 4.35f, 1.68f, .63f);
        }
        if (id == "igloo")
        {
            for (int k = 2; k < 30; k++)
            {
                float angle = k * .19634954f;
                Box(
                    id,
                    p.x + 3.86f * Sin(angle),
                    p.y - 1,
                    p.z + 3.86f * Cos(angle),
                    .87f,
                    4.37f,
                    .82f,
                    angle
                );
            }
            for (int side = -1; side <= 1; side += 2)
                Shape(p, side * 1.16f, -.5f, 4.48f, .49f, 2.59f, 2.29f);
            Shape(p, 0, 2.08f, 4.35f, 2.3f, .33f, 2.2f);
            Shape(p, 0, 3.01f, 0, 5.77f, 1.13f, 5.77f);
        }
    }

    /// <summary>Erzeugt die Hindernisse für Wrack, Greifhaken-Stationen, Seile, Kiste und Inuit.</summary>
    void BuildHulls()
    {
        Thing wreck = Spot(-7, 1.52f, 9);
        wreck.id = "wreck";
        wreck.s = 1;
        wreck.a = 2.6f;
        Shape(wreck, 0, -1.34f, 0, 2.63f, 2.9f, 9.96f);
        Shape(wreck, 0, -.68f, 0, 13.43f, .65f, 2.68f);
        Shape(wreck, 0, -.51f, -5.27f, 5.26f, 2.01f, 1.49f);
        for (int j = -1; j <= 1; j += 2)
            Shape(wreck, 3.23f * j, -1.1f, 0, 1.62f, 1.81f, 4.21f);
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing p = Anchor(i);
            Box("dock", p.x + 1.55f, p.y - .27f, p.z, .88f, 2.61f, .84f, 0);
        }
        Box("spoolA", ropeAX, H(ropeAX, ropeAZ) - .15f, ropeAZ, 1.47f, 1.19f, 1.47f, .5f);
        Box("spoolB", ropeBX, H(ropeBX, ropeBZ) - .15f, ropeBZ, 1.47f, 1.19f, 1.47f, 1.38f);
        Box("pulse", boxX, H(boxX, boxZ) - .12f, boxZ, 1.79f, 1.26f, 1.04f, .81f);
        Box("resident", nx, H(nx, nz), nz, .63f, 2, .63f, 0);
    }

    /// <summary>Prüft, ob ein Hindernis noch da ist. Seile und Kiste verschwinden nach dem Einsammeln.</summary>
    bool Exists(string id)
    {
        if (id == "spoolA")
            return ropes == 0 || ropes == 2;
        if (id == "spoolB")
            return ropes == 0 || ropes == 1;
        if (id == "pulse")
            return stage < StageSuit;
        return true;
    }

    /// <summary>Schiebt einen Körper aus Hindernissen heraus. Ergebnis steht in solvedX, solvedZ, solvedFloor und solvedRoof.</summary>
    void Resolve(float a, float b, float c, float radius, float height, bool human)
    {
        solvedFloor = -100;
        solvedRoof = 999;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int j = 0; j < solids.Count; j++)
            {
                Thing o = solids[j];
                if (
                    Abs(a - o.x) > o.r + radius
                    || Abs(c - o.z) > o.r + radius
                    || b > o.top + .42f
                    || b + height < o.y - .33f
                    || !Exists(o.id)
                )
                    continue;
                float ax = (a - o.x) * o.ca - (c - o.z) * o.sa,
                    az = (a - o.x) * o.sa + (c - o.z) * o.ca;
                float dx = ax - Max(-o.rx, Min(o.rx, ax)),
                    dz = az - Max(-o.rz, Min(o.rz, az));
                float ds = Sq(dx) + Sq(dz);
                if (ds >= radius * radius)
                    continue;
                if (b >= o.top - .057f)
                {
                    solvedFloor = Max(solvedFloor, o.top);
                    continue;
                }
                if (b + height <= o.y + .019f)
                {
                    solvedRoof = Min(solvedRoof, o.y - height);
                    continue;
                }
                if (ds < .000001f)
                {
                    if (o.rx - Abs(ax) < o.rz - Abs(az))
                    {
                        dx = (ax < 0 ? -1 : 1) * (o.rx + radius - Abs(ax));
                        dz = 0;
                    }
                    else
                    {
                        dz = (az < 0 ? -1 : 1) * (o.rz + radius - Abs(az));
                        dx = 0;
                    }
                }
                else
                {
                    float mult = radius / Sqrt(ds) - 1;
                    dx *= mult;
                    dz *= mult;
                }
                a += dx * o.ca + dz * o.sa;
                c += dz * o.ca - dx * o.sa;
            }
        }
        if (human)
            for (int j = 0; j < creatures.Count; j++)
            {
                Animal e = creatures[j];
                if (e.health <= 0 || Abs(e.y - b) > 1.21f)
                    continue;
                float ds = Max(.001f, Dist(a - e.x, c - e.z)),
                    width = e.kind == KindForest ? .56f : (e.kind == KindGorilla ? 1.16f : .754f);
                if (ds < width)
                {
                    a = e.x + (a - e.x) * width / ds;
                    c = e.z + (c - e.z) * width / ds;
                }
            }
        solvedX = a;
        solvedZ = c;
    }

    /// <summary>Prüft eine Strecke gegen Hindernisse. 1 bedeutet frei, kleinere Werte den Anteil bis zum ersten Treffer.</summary>
    float Segment(
        float a,
        float b,
        float c,
        float dx,
        float dy,
        float dz,
        float radius,
        bool cameraProbe
    )
    {
        float fraction = 1;
        for (int j = 0; j < solids.Count; j++)
        {
            Thing o = solids[j];
            if (
                Abs(o.x - a) > Abs(dx) + o.r + radius
                || Abs(o.z - c) > Abs(dz) + o.r + radius
                || !Exists(o.id)
            )
                continue;
            float t0 = 0,
                t1 = fraction;
            for (int k = 0; k < 3; k++)
            {
                float p =
                    k == 0
                        ? (a - o.x) * o.ca - (c - o.z) * o.sa
                        : (k == 1 ? (a - o.x) * o.sa + (c - o.z) * o.ca : b - (o.y + o.top) * .5f);
                float rate = k == 0 ? dx * o.ca - dz * o.sa : (k == 1 ? dx * o.sa + dz * o.ca : dy);
                float halfSpan = radius + (k == 0 ? o.rx : (k == 1 ? o.rz : (o.top - o.y) * .5f));
                if (Abs(rate) < .00001f)
                {
                    if (Abs(p) > halfSpan)
                        t1 = -1;
                }
                else
                {
                    float start = (-halfSpan - p) / rate,
                        end = (halfSpan - p) / rate;
                    t0 = Max(t0, Min(start, end));
                    t1 = Min(t1, Max(start, end));
                }
                if (t1 < t0)
                    break;
            }
            if (t1 >= t0 && (!cameraProbe || t0 > .002f))
                fraction = Min(fraction, t0);
        }
        if (cameraProbe)
        {
            float len = Max(.001f, dx * dx + dz * dz);
            for (int j = 0; j < rocks.Count; j++)
            {
                Thing p = rocks[j];
                if (Abs(p.x - a) > 7 || Abs(p.z - c) > 7)
                    continue;
                float t = ((p.x - a) * dx + (p.z - c) * dz) / len;
                if (t < .12f || t > 1.3f)
                    continue;
                float square = Sq(p.r + radius) - Sq(a + t * dx - p.x) - Sq(c + t * dz - p.z);
                if (square > 0)
                    fraction = Min(fraction, Max(.148f, t - Sqrt(square / len)));
            }
        }
        return fraction;
    }

    /// <summary>Erzeugt die Unity-Kollisionskörper der Welt.</summary>
    void BuildWorldBodies()
    {
        worldRoot = new GameObject("Seed " + worldSeed);
        worldRoot.transform.SetParent(transform, false);
        foreach (var land in lands)
        {
            if (land.r == 4 || land.r == 0 || land.r == 2)
            {
                var tile = meshes[land.id];
                var vertices = tile.vertices;
                for (int q = 0; q < vertices.Length; q++)
                {
                    var p = vertices[q];
                    int zone = (int)land.r;
                    vertices[q].y = H(RX(zone, p.x, p.z), RZ(zone, p.x, p.z));
                }
                tile.vertices = vertices;
                tile.RecalculateBounds();
            }
            var surface = Body(land.id);
            surface.transform.rotation = Quaternion.Euler(0, land.a * Mathf.Rad2Deg, 0);
            surface.AddComponent<MeshCollider>().sharedMesh = meshes[land.id];
        }
        foreach (var p in solids)
        {
            var box = Body(p.id).AddComponent<BoxCollider>();
            box.transform.SetPositionAndRotation(
                new Vector3(p.x, (p.y + p.top) * .5f, p.z),
                Quaternion.Euler(0, p.a * Mathf.Rad2Deg, 0)
            );
            box.size = new Vector3(2 * p.rx, p.top - p.y, 2 * p.rz);
            if (p.id == "pulse" || p.id.StartsWith("spool"))
                pickups.Add(box);
        }
        for (int i = 0; i < creatures.Count + 3; i++)
        {
            var capsule = Body(
                    i == 0 ? "Player"
                    : i == 1 ? "Bee"
                    : i == 2 ? "Catch"
                    : creatures[i - 3].id
                )
                .AddComponent<CapsuleCollider>();
            bool gorilla = i >= 3 && creatures[i - 3].kind == 6;
            capsule.radius = i == 0 ? .304f : (gorilla ? .56f : .35f);
            capsule.height =
                i == 0
                    ? 1.86f
                    : (gorilla ? 2.45f : (i < 3 || creatures[i - 3].kind == 5 ? .7f : 1.19f));
            actors.Add(capsule);
        }
        SyncBodies();
    }

    /// <summary>Erzeugt ein leeres Objekt unter dem Wurzelobjekt der Welt.</summary>
    GameObject Body(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(worldRoot.transform, false);
        return go;
    }

    /// <summary>Gleicht die Unity-Kollisionskörper mit dem Spielzustand ab.</summary>
    void SyncBodies()
    {
        foreach (var box in pickups)
            box.enabled = Exists(box.name);
        actors[0].height = sneak ? 1.44f : 1.859f;
        actors[0].transform.position = new Vector3(x, y + actors[0].height * .5f, z);
        actors[1].enabled = stage < 2 && beePresent;
        actors[1].transform.position = new Vector3(beeX, beeY, beeZ);
        actors[2].enabled = catchTime > 0;
        actors[2].transform.position = new Vector3(fx, fy + .14f, fz);
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            actors[i + 3].enabled = e.health > 0;
            actors[i + 3].transform.position = new Vector3(
                e.x,
                e.y + (e.kind == KindFish ? 0 : actors[i + 3].height * .5f),
                e.z
            );
        }
    }
}
