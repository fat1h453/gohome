using UnityEngine;

// Fundort der Angel: eine Felsnadel im Herbstbiom. Hinauf führen drei abgesägte Baumstämme, jeder RouteStep höher als
// der vorige. Ein normaler Sprung schafft knapp 1,5 m, ein Dämpfungssprung auf Stufe 1 mehr als 3 m.
// Der Ort hängt nur vom Seed ab, hat eine eigene Zufallsfolge und steht hinter der eigentlichen Welt in solids. Er
// verändert deshalb keinen bekannten Seed. Rundherum bleibt so viel Platz frei, dass kein anderes Hindernis als Treppe
// dienen kann: Laternen, Ruine und Wabe meidet die Suche, harte Dekoration räumt ClearAroundRoute weg. Die Modelle stammen aus Blender/build_quest_gear.py.
public sealed partial class Fernlicht
{
    const float RouteStep = 2.6f; // Höhe je Stamm (m)
    const float RouteGlade = 7; // in diesem Umkreis stehen keine Bäume, ihr Laub nähme beim Klettern die Sicht (m)
    const string HiddenTree = "treeOff"; // Kennung ausgeblendeter Bäume, sie bleiben in den Weltdaten
    const float RouteClearing = 9.2f; // freier Umkreis: so weit trägt höchstens ein Sprung mit Anlauf (m)

    readonly Thing[] rodRoute = new Thing[4]; // drei Stämme und die Felsnadel, y ist die Standfläche
    float dropY = 0; // Höhe, auf der die Angel steht
    float routeFlaws = 0; // Mängel des gewählten Platzes, siehe RouteRoom und RouteGround
    static readonly string[] routeModels = { "kitTrunk0", "kitTrunk1", "kitTrunk2", "kitPerch" };

    /// <summary>Sucht den Platz für Stämme und Felsnadel. Läuft in Layout nach allen Tieren.</summary>
    void PlaceRodRoute()
    {
        uint before = decorState;
        decorState = (uint)worldSeed * 3266489917u + 668265263u;
        if (decorState == 0)
            decorState = 1;
        float bestCost = float.MaxValue;
        var best = new Vector4(0, 130, 0, 1);
        // Der erste fast einwandfreie Platz gewinnt (Kronen dürfen etwas hineinragen), sonst der mit den wenigsten Mängeln
        for (int attempt = 0; attempt < 900 && bestCost > 3; attempt++)
        {
            var place = new Vector4(
                DecorRand(-52, 52),
                DecorRand(82, 182),
                DecorRand(0, 6.283f),
                DecorRand(0, 1) < .5f ? -1 : 1
            );
            LayRoute(place);
            float cost = RouteRoom(bestCost);
            // Das Gelände ist teuer zu berechnen, deshalb nur für Plätze, die sonst passen
            if (cost < bestCost)
            {
                LevelRoute();
                cost += RouteGround();
            }
            if (cost >= bestCost)
                continue;
            bestCost = cost;
            best = place;
        }
        LayRoute(best);
        LevelRoute();
        ClearAroundRoute();
        routeFlaws = bestCost;
        decorState = before;
        for (int i = 0; i < 4; i++)
        {
            Thing p = rodRoute[i];
            float half = i < 3 ? .74f : 1.3f;
            // Zwei verdrehte Quader ergeben eine fast runde Standfläche
            for (int turn = 0; turn < 2; turn++)
                Box(p.id, p.x, p.y - 13, p.z, 2 * half, 13, 2 * half, p.a + turn * .7854f);
        }
        dropX = rodRoute[3].x;
        dropY = rodRoute[3].y;
        dropZ = rodRoute[3].z;
    }

    /// <summary>Legt die Stämme auf einen Bogen. place: Lage im ungedrehten Biom, Richtung und Drehsinn.</summary>
    void LayRoute(Vector4 place)
    {
        float a = RX(BiomeAutumn, place.x, place.y),
            c = RZ(BiomeAutumn, place.x, place.y),
            heading = place.z;
        for (int i = 0; i < 4; i++)
        {
            Thing p = Spot(a, 0, c);
            p.id = routeModels[i];
            p.a = heading + i;
            p.s = 1;
            rodRoute[i] = p;
            float gap = i < 2 ? 2.8f : 3.5f;
            a += Sin(heading) * gap;
            c += Cos(heading) * gap;
            heading += place.w * .62f;
        }
    }

    /// <summary>Setzt die Höhe der Stämme passend zum Gelände.</summary>
    void LevelRoute()
    {
        float ground = -9;
        // Bezug ist der höchste Boden ringsum, sonst wäre der erste Stamm von einer Kuppe aus zu niedrig
        foreach (Thing p in rodRoute)
            for (int i = 0; i < 8; i++)
            for (float away = 0; away < 7; away += 2.3f)
                ground = Max(ground, H(p.x + away * Sin(i * .7854f), p.z + away * Cos(i * .7854f)));
        for (int i = 0; i < 4; i++)
            rodRoute[i].y = ground + RouteStep * (i + 1);
    }

    /// <summary>Fehlender Platz an der gewählten Stelle, 0 = genug. Bricht ab, sobald limit erreicht ist.</summary>
    float RouteRoom(float limit)
    {
        float cost = 0;
        foreach (Thing p in rodRoute)
        {
            if (Zone(p.x, p.z) != BiomeAutumn || Edge(p.x, p.z) > -9)
                return float.MaxValue;
            cost += Lack(p, hiveX, hiveZ, 20) + Lack(p, ropeAX, ropeAZ, 9) + Lack(p, ropeBX, ropeBZ, 9);
            if (cost >= limit)
                return cost;
            foreach (Thing tree in rocks)
                // Bäume weichen der Lichtung, trotzdem gewinnt ein von Natur aus freier Platz
                cost += .1f * Lack(p, tree.x, tree.z, RouteGlade);
            if (cost >= limit)
                return cost;
            // Niedriges wäre eine Treppe und muss weiter weg sein als ein Sprung mit Anlauf trägt.
            // Dekoration steht hinter worldSolids und zählt nicht, sie wird weggeräumt
            for (int i = 0; i < worldSolids; i++)
            {
                Thing solid = solids[i];
                if (Lack(p, solid.x, solid.z, solid.r + RouteClearing) <= 0)
                    continue;
                cost += solid.top - H(solid.x, solid.z) < 5
                    ? 30 * Lack(p, solid.x, solid.z, solid.r + RouteClearing)
                    : 6 * Lack(p, solid.x, solid.z, solid.r + 4);
                if (cost >= limit)
                    return cost;
            }
            foreach (Thing station in fires)
                cost += Lack(p, station.x, station.z, 9);
            foreach (Animal animal in creatures)
                cost += Lack(p, animal.ox, animal.oz, 9);
        }
        return cost;
    }

    /// <summary>Mängel des Geländes, 0 = einwandfrei: Wasser und zu tiefer Boden neben dem ersten Stamm.</summary>
    float RouteGround()
    {
        float cost = 0;
        foreach (Thing p in rodRoute)
            cost += 20 * Max(0, -.2f - H(p.x, p.z));
        // Der Boden muss hoch genug für einen Sprung auf Stufe 1 sein
        Thing first = rodRoute[0];
        for (int i = 0; i < 8; i++)
            cost +=
                20
                * Max(
                    0,
                    first.y
                        - H(first.x + 1.8f * Sin(i * .7854f), first.z + 1.8f * Cos(i * .7854f))
                        - 3.05f
                );
        return cost;
    }

    /// <summary>
    /// Räumt Dekoration weg, die als Treppe dienen oder in den Stämmen stecken würde, und blendet Bäume aus.
    /// </summary>
    void ClearAroundRoute()
    {
        // rocks und props teilen sich dieselben Objekte. In props bleibt der Baum als unsichtbarer Eintrag stehen
        rocks.RemoveAll(tree =>
        {
            foreach (Thing p in rodRoute)
                if (Lack(p, tree.x, tree.z, RouteGlade) > 0)
                {
                    tree.id = HiddenTree;
                    return true;
                }
            return false;
        });
        for (int i = solids.Count - 1; i >= worldSolids; i--)
            foreach (Thing p in rodRoute)
                if (Lack(p, solids[i].x, solids[i].z, solids[i].r + RouteClearing) > 0)
                {
                    Thing hull = solids[i];
                    solids.RemoveAt(i);
                    decor.RemoveAll(item => Dist(item.x - hull.x, item.z - hull.z) < 1.5f);
                    break;
                }
        decor.RemoveAll(item =>
        {
            foreach (Thing p in rodRoute)
                if (Lack(p, item.x, item.z, 2.6f) > 0)
                    return true;
            return false;
        });
    }

    /// <summary>Fehlender Abstand zu einem Punkt in Metern.</summary>
    float Lack(Thing p, float a, float c, float wanted) =>
        Max(0, wanted - Dist(p.x - a, p.z - c));

    /// <summary>Hält zusätzliche Stationen von den Stämmen fern, sie wären sonst eine Treppe.</summary>
    bool NearRoute(float a, float c)
    {
        foreach (Thing p in rodRoute)
            if (p != null && Lack(p, a, c, 10) > 0)
                return true;
        return false;
    }

    /// <summary>Zeichnet Stämme, Felsnadel und die Angel.</summary>
    void DrawRodRoute()
    {
        for (int i = 0; i < 4; i++)
        {
            Thing p = rodRoute[i];
            if (Dist(p.x - cx, p.z - cz) < cfg.seeProps && Ahead(p.x, p.z) > -6)
                Obj(p.id, p.x, p.y, p.z, p.a, 1);
        }
        if (rod || RodLost || Dist(dropX - cx, dropZ - cz) > cfg.seeProps)
            return;
        Obj("fishingRod", dropX, dropY + .95f, dropZ, .32f, 1);
        LootGlow(new Vector3(dropX, dropY, dropZ), new Vector3(dropX, dropY + .95f, dropZ), "kitGlowFlake");
    }
}
