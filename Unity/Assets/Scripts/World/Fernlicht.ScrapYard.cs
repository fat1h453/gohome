using System.Collections.Generic;
using UnityEngine;

// Der Schrottplatz auf dem Autoplaneten: ein umzäuntes, verschlossenes Gelände voller Schrott und Autoleichen, aus denen
// Dampf steigt. Rechts schließt die Grenzmauer zur reichen Stadt den Platz ab. Nach der Kopflandung stehen Figur und Inuit
// auf (Story/Fernlicht.YardWake.cs), danach läuft die Figur hier frei herum und der Inuit folgt ihr.
// Modelle: Blender/build_scrapyard.py. Regler: Debug-Seiten "Yard Fence", "Yard Scrap", "Yard Steam" und "Yard Play".
public sealed partial class Fernlicht
{
    const int YardFree = 7; // Wert von returnStage: Die Figur läuft frei auf dem Schrottplatz

    /// <summary>Die Figur spielt auf dem Schrottplatz.</summary>
    bool InYard => returnStage == YardFree && courtScene == 0 && InRealm && StoryPlace == PlaceMotors;

    float yardClock; // Sekunden seit der Freigabe

    // ---------------------------------------------------------------- Gelände, relativ zu CarFloor

    float YardWest => BorderX - cfg.yardWide;
    float YardSouth => -cfg.yardFront;
    float YardNorth => cfg.yardBack;

    readonly struct YardThing
    {
        public readonly string model;
        public readonly Vector3 at;
        public readonly float turn,
            size;

        public YardThing(string model, Vector3 at, float turn, float size)
        {
            (this.model, this.at, this.turn, this.size) = (model, at, turn, size);
        }
    }

    readonly List<YardThing> yardScrap = new List<YardThing>();
    readonly List<Vector3> yardVents = new List<Vector3>();
    readonly List<Thing> yardSolids = new List<Thing>(); // Hindernisse, das erste ist die Rostlaube an der Grenze
    static readonly string[] WreckModels = { "wreckCar", "wreckVan", "crushStack", "wreckRed", "wreckRoof" };

    int YardPrint(int h)
    {
        h = Mix(Mix(Mix(Mix(h, cfg.wreckCount), cfg.wreckGapWide), cfg.scrapPiles), cfg.scrapDrums);
        h = Mix(Mix(Mix(Mix(h, cfg.carTowers), cfg.wreckNoses), cfg.girderPiles), cfg.tyreStacks);
        h = Mix(Mix(Mix(Mix(h, cfg.steamPipes), cfg.yardWide), cfg.yardFront), cfg.yardBack);
        h = Mix(Mix(Mix(Mix(h, cfg.bikeSpotX), cfg.bikeSpotZ), cfg.rampLong), cfg.rampHigh);
        h = Mix(Mix(Mix(h, cfg.rampGap), cfg.bikeLaunch), RampBuilt ? 1 : 0);
        return Mix(h, PodScale * cfg.craneHigh);
    }

    /// <summary>Gleichmäßig gestreute Wunschplätze auf dem ganzen Gelände.</summary>
    Vector3 YardWish(int i, float from) =>
        new Vector3(
            Lerp(YardWest + 3, BorderX - 3, Mathf.Repeat(from + .7548777f * i, 1)),
            0,
            Lerp(YardSouth + 3, YardNorth - 3, Mathf.Repeat(.31f + from + .5698403f * i, 1))
        );

    bool InsideYard(Vector3 at, float air) =>
        at.x > YardWest + air && at.x < BorderX - air && at.z > YardSouth + air && at.z < YardNorth - air;

    /// <summary>Verteilt Autoleichen und Schrott auf die Plätze, die den lebenden Fahrzeugen nicht gehören.</summary>
    void FillYard()
    {
        yardScrap.Clear();
        for (int i = 0; i < Whole(cfg.wreckCount); i++)
            Park(WreckModels[i % WreckModels.Length], YardWish(i, .13f), 360 * Scatter(i + 300), 300 + i, Crowd.Dead, cfg.wreckGapWide);
        // Die großen Stücke zuerst, solange noch Platz ist
        ScatterScrap("carTower", Whole(cfg.carTowers), 2.1f, .19f);
        ScatterScrap("girderPile", Whole(cfg.girderPiles), 1.8f, .57f);
        ScatterScrap("wreckNose", Whole(cfg.wreckNoses), 1.7f, .83f);
        ScatterScrap("tyreStack", Whole(cfg.tyreStacks), 1f, .91f);
        ScatterScrap("steamPipe", Whole(cfg.steamPipes), .4f, .47f);
        ScatterScrap("scrapBits", Whole(cfg.scrapPiles), 1.55f, .71f);
        ScatterScrap("oilDrum", Whole(cfg.scrapDrums), .36f, .29f);
        FindVents();
        BuildYardSolids();
    }

    void ScatterScrap(string model, int count, float round, float from)
    {
        for (int i = 0; i < count; i++)
        {
            float size = model == "scrapBits" ? .75f + .6f * Scatter(i + 77) : 1;
            Vector3 wish = YardWish(i, from);
            for (int step = 0; step < 400; step++)
            {
                float far = .5f * Mathf.Sqrt(step),
                    a = step * 2.39996f + i;
                Vector3 at = wish + new Vector3(far * Cos(a), 0, far * Sin(a));
                var lot = new Lot(at.x, at.z, round * size + .4f);
                if (!InsideYard(at, round * size + .5f) || !LotFree(lot))
                    continue;
                lots.Add(lot);
                yardScrap.Add(new YardThing(model, at, 360 * Scatter(i + 130), size));
                break;
            }
        }
    }

    // ---------------------------------------------------------------- Hindernisse

    void YardBox(float a, float c, float turn, float wide, float high, float deep, float low = 0)
    {
        Vector3 floor = CarFloor;
        var o = new Thing
        {
            id = "yard",
            x = floor.x + a,
            y = floor.y + low,
            z = floor.z + c,
            s = 1,
            rx = .5f * wide,
            rz = .5f * deep,
            top = floor.y + low + high,
            a = turn * Mathf.Deg2Rad,
        };
        o.ca = Cos(o.a);
        o.sa = Sin(o.a);
        o.r = Dist(o.rx, o.rz);
        yardSolids.Add(o);
    }

    /// <summary>Rundes Hindernis aus zwei gekreuzten Quadraten.</summary>
    void YardRound(float a, float c, float round, float high)
    {
        for (int i = 0; i < 2; i++)
            YardBox(a, c, 22.5f + 45 * i, 1.76f * round, high, 1.76f * round);
    }

    /// <summary>Karosserie und Kabine. Auf Haube und Dach kann die Figur stehen.</summary>
    void YardCar(string model, Vector3 at, float turn, float size)
    {
        if (!meshes.TryGetValue(model, out Mesh mesh))
            return;
        Bounds box = mesh.bounds;
        Vector3 ahead = Quaternion.Euler(0, turn, 0) * Vector3.forward;
        void Hull(float back, float front, float wide, float high)
        {
            Vector3 middle = at + ahead * (.5f * (front + back) * size);
            YardBox(middle.x, middle.z, turn, 2 * wide * size, high * size, (front - back) * size);
        }
        float top = box.max.y,
            wide = Mathf.Min(box.max.x, -box.min.x);
        switch (model)
        {
            case "junkCar":
            case "littleCar":
            case "towCar":
            case "superCar":
                Hull(box.min.z, box.max.z, .9f, .96f);
                Hull(-1.1f, .6f, .68f, model == "superCar" ? 1.2f : 1.48f);
                break;
            case "wreckCar":
            case "wreckRed":
                Hull(-1.9f, 1.85f, .9f, .82f);
                Hull(-1.1f, .6f, .68f, 1.24f);
                break;
            case "junkVan":
            case "wreckVan":
                Hull(-1.95f, 1.95f, .92f, 1.02f);
                Hull(-1.88f, 1.2f, .84f, model == "junkVan" ? 1.78f : 1.58f);
                break;
            case "junkPlane":
                Hull(box.min.z, box.max.z, .5f, 1.3f);
                Hull(.12f, .98f, 1.9f, 1.8f);
                break;
            default:
                Hull(box.min.z, box.max.z, wide, .94f * top);
                break;
        }
    }

    void BuildYardSolids()
    {
        yardSolids.Clear();
        float size = cfg.vehicleScale;
        var (rover, roverTurn) = BorderRover();
        YardBox(rover.x, rover.z, roverTurn, 1.8f * size, 1.3f * size, 3.9f * size);
        // Zaun und Mauer sind höher als jeder Sprung
        const float High = 60;
        float middle = .5f * (YardWest + BorderX),
            deep = .5f * (YardSouth + YardNorth),
            wide = BorderX - YardWest + 2,
            length = YardNorth - YardSouth + 2;
        YardBox(middle, YardSouth - .2f, 0, wide, High, .7f);
        YardBox(middle, YardNorth + .2f, 0, wide, High, .7f);
        YardBox(YardWest - .2f, deep, 0, .7f, High, length);
        YardBox(BorderX, deep, 0, 1.1f, High, length);
        for(int i=0;i<Mathf.Min(deliveredBales,3);i++)
            YardBox(YardWest+3.5f+(3.2f+i*2.7f)*CityScale,YardNorth-4,0,2.4f*CityScale,CityScale,2.9f*CityScale);
        float crater = cfg.craterSize * PodScale;
        YardRound(0, 0, 1.25f * crater, .3f * crater);
        for (int i = 0; i < Whole(cfg.heapCount); i++)
        {
            Vector3 heap = HeapAt(i);
            float s = HeapScale(i);
            YardRound(heap.x, heap.z, 2.7f * s, .9f * s);
            YardRound(heap.x, heap.z, 1.5f * s, 2 * s);
        }
        YardBox(DiggerAt.x, DiggerAt.z, DiggerTurn, 2.8f, 3, 3.9f);
        Vector3 bucket = DiggerAt + Quaternion.Euler(0, DiggerTurn, 0) * new Vector3(.35f, 0, 5);
        YardRound(bucket.x, bucket.z, 1.6f, 3.2f);
        YardBox(CraneX, cfg.craneZ, 180, 5.2f, 3.2f, 6.6f);
        Vector3 cell = HangSpot - CarFloor;
        if (cell.y - 1.3f * PodScale < 2.1f) // hängt zu tief zum Unterlaufen
            YardRound(cell.x, cell.z, 1.05f * PodScale, cell.y + PodScale);
        // Die fertige Rampe als flache Stufen, so kann man auch zu Fuß hinauf
        if (RampBuilt)
        {
            int steps = Mathf.CeilToInt(cfg.rampHigh / .2f);
            for (int i = 0; i < steps; i++)
            {
                YardBox(cfg.bikeSpotX, RampStart + cfg.rampLong * (i + .5f) / steps, 0, 1.8f, RampHeight(RampStart + cfg.rampLong * (i + 1) / steps), cfg.rampLong / steps);
                yardSolids[^1].id = "yardRamp"; // das Motorrad fährt darauf, die Figur läuft darauf
            }
        }
        Vector3 tow = TowSpot(beats[BeatEnd]) - CarFloor;
        YardCar("towCar", tow, 90, 1);
        foreach (Parked p in parked)
            if (p.crowd != Crowd.Rich && !SupportsRamp(p))
                YardCar(p.model, p.at, p.turn, size);
        foreach (YardThing t in yardScrap)
        {
            if (t.model == "carTower") // höher als jeder Sprung, daher ein Kasten um den ganzen Stapel
            {
                YardBox(t.at.x, t.at.z, t.turn, 2.3f, 3.4f, 3.9f);
                continue;
            }
            if (t.model == "wreckNose" || t.model == "girderPile" || t.model == "tyreStack")
            {
                bool nose = t.model == "wreckNose", tyres = t.model == "tyreStack";
                YardRound(t.at.x, t.at.z, nose ? 1.15f : tyres ? .85f : 1.4f, nose ? 2.2f : tyres ? 1.25f : .9f);
                continue;
            }
            float round = t.model == "scrapBits" ? 1.05f * t.size : t.model == "oilDrum" ? .34f : .3f,
                high = t.model == "scrapBits" ? .42f * t.size : t.model == "oilDrum" ? .9f : 1.05f;
            YardRound(t.at.x, t.at.z, round, high);
        }
        if (allSolids.Length < yardSolids.Count)
        {
            allSolids = new int[yardSolids.Count + 64];
            for (int i = 0; i < allSolids.Length; i++)
                allSolids[i] = i;
        }
    }

    /// <summary>Auf dem Schrottplatz gelten nur seine eigenen Hindernisse, sonst die der Welt.</summary>
    List<Thing> SolidPool(ref int[] list, ref int from, ref int to, ref bool near)
    {
        if (!InYard)
            return solids;
        (list, from, to, near) = (allSolids, 0, yardSolids.Count, false);
        return yardSolids;
    }

    /// <summary>Letzte Sicherung, falls die Figur doch einmal hinter den Zaun gerät. Negativ bedeutet begehbar.</summary>
    float YardEdge(float a, float c)
    {
        if (!InYard)
            return -60;
        if (leftBehind && !backInYard)
        {
            float localZ = (c-CarFloor.z-CityZ)/CityScale;
            return Max(Abs((a-CarFloor.x-cfg.bikeSpotX)/CityScale)-11,Abs(localZ-166)-4.5f)*CityScale;
        }
        a -= CarFloor.x;
        c -= CarFloor.z;
        return Max(Max(YardWest - a, a - BorderX), Max(YardSouth - c, c - YardNorth)) - 2.36f;
    }

    // ---------------------------------------------------------------- Dampf

    void FindVents()
    {
        yardVents.Clear();
        var other = new List<Vector3>();
        foreach (YardThing t in yardScrap)
            if (t.model == "steamPipe")
                yardVents.Add(t.at + Vector3.up * 1.05f);
            else if (t.model == "scrapBits")
                other.Add(t.at + Vector3.up * (.35f * t.size));
        foreach (YardThing t in yardScrap)
            if (t.model == "girderPile" || t.model == "carTower")
                other.Add(t.at + Vector3.up * (t.model == "carTower" ? 2.6f : 1.1f));
        int n = 0;
        foreach (Parked p in parked)
        {
            if (p.crowd == Crowd.Rich || p.crowd == Crowd.Dead && p.model == "wreckRoof")
                continue;
            // Aus dem Motorraum, bei den lebenden Autos nur aus jedem dritten
            if (p.crowd != Crowd.Dead && p.seed % 3 != 0)
                continue;
            Vector3 bonnet = p.model == "crushStack" ? new Vector3(0, 2.1f, 0) : new Vector3(0, .85f, 1.05f);
            other.Insert(Mathf.Min(other.Count, 2 * n++), p.at + Quaternion.Euler(0, p.turn, 0) * bonnet * cfg.vehicleScale);
        }
        for (int i = 0; i < Whole(cfg.heapCount); i++)
            yardVents.Add(HeapAt(i) + new Vector3(.8f * Sin(i), 1.7f * HeapScale(i), .8f * Cos(i)));
        yardVents.AddRange(other);
    }

    void DrawYardSteam(Vector3 floor)
    {
        if (cfg.yardSteam <= 0 || holoMaterials == null)
            return;
        int count = Mathf.Min(Whole(cfg.steamVents), yardVents.Count),
            puffs = liteGraphics ? 2 : 4;
        float pace = cfg.steamPace / Max(.5f, cfg.steamHigh);
        for (int i = 0; i < count; i++)
        {
            Vector3 vent = floor + yardVents[i];
            float away = Dist(vent.x - cx, vent.z - cz);
            if (away > cfg.steamFar || !InView(vent.x, vent.z, cfg.steamHigh))
                continue;
            float fade = Sat((cfg.steamFar - away) * .1f),
                // Manche Stellen zischen in Stößen, andere dampfen ruhig
                push = i % 3 == 0 ? .55f + .45f * Sin(clock * .8f + 2 * i) : 1;
            for (int k = 0; k < puffs; k++)
            {
                float t = Mathf.Repeat(clock * pace * (.8f + .4f * Scatter(i + 500)) + k / (float)puffs + Scatter(i + 40), 1),
                    high = cfg.steamHigh * (.7f + .6f * Scatter(i + 90)),
                    size = (.45f + 2.3f * t) * cfg.steamSize;
                Vector3 at =
                    vent
                    + new Vector3(
                        cfg.steamWind * t * t + .3f * t * Sin(clock * .7f + i),
                        high * t,
                        .35f * cfg.steamWind * t * t + .3f * t * Cos(clock * .6f + 2 * i)
                    );
                float power = cfg.yardSteam * push * fade * Sat(t * 7) * (1 - t);
                // _Press ist der Startwert der Wolkenform
                DrawHolo(
                    HoloPuff,
                    holoQuad,
                    Matrix4x4.TRS(at, viewCamera.transform.rotation * Quaternion.Euler(0, 0, 50 * t + 77 * (i + k)), Vector3.one * size),
                    Sat(power),
                    new Color(.80f, .82f, .84f),
                    i * 3.7f + k * 1.3f
                );
            }
        }
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawYard(Vector3 floor)
    {
        DrawYardFence(floor);
        foreach (YardThing t in yardScrap)
        {
            Vector3 at = floor + t.at;
            if (InView(at.x, at.z, 3.5f))
                ExtraPiece(YardModel(t.model, at), at, Quaternion.Euler(0, t.turn, 0), Vector3.one * t.size);
        }
        foreach (Parked p in parked)
        {
            if (p.crowd != Crowd.Dead)
                continue;
            Vector3 at = floor + p.at;
            if (!InView(at.x, at.z, 4))
                continue;
            float sink = p.model == "wreckRoof" || p.model == "crushStack" ? 0 : 1;
            ExtraPiece(
                YardModel(p.model, at),
                at + Vector3.down * (.05f * sink),
                Quaternion.Euler(3 * sink * Sin(p.seed * 2.1f), p.turn, 3.5f * sink * Sin(p.seed * 1.3f)),
                Vector3.one * cfg.vehicleScale
            );
        }
        DrawYardSteam(floor);
    }

    string YardModel(string model, Vector3 at)
    {
        string far = model + "~";
        return Dist(at.x - cx, at.z - cz) > cfg.carDetail && meshes.ContainsKey(far) ? far : model;
    }

    void DrawYardFence(Vector3 floor)
    {
        void Side(Vector3 from, Vector3 to, float turn, bool outside, int gate)
        {
            // Steht die Kamera draußen, versperrt dieses Stück Zaun nur die Sicht
            if (outside)
                return;
            float length = (to - from).magnitude;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 6));
            for (int i = 0; i < count; i++)
            {
                Vector3 at = floor + Vector3.Lerp(from, to, (i + .5f) / count);
                if (!InView(at.x, at.z, 4))
                    continue;
                string model = i == gate ? "scrapGate" : YardModel("scrapFence", at);
                // Der rechte Pfosten gehört zum nächsten Feld
                ExtraPiece(model, at, Quaternion.Euler(0, turn, 0), new Vector3(length / count / 6, cfg.fenceHigh, 1));
            }
        }
        float west = YardWest,
            south = YardSouth,
            north = YardNorth,
            a = cx - floor.x,
            c = cz - floor.z;
        Side(new Vector3(west, 0, south), new Vector3(BorderX, 0, south), 0, c < south + .4f, -1);
        Side(new Vector3(BorderX, 0, north), new Vector3(west, 0, north), 180, c > north - .4f, -1);
        Side(new Vector3(west, 0, north), new Vector3(west, 0, south), 90, a < west + .4f, Whole((north - south) / 12));
        Side(new Vector3(BorderX, 0, south), new Vector3(BorderX, 0, north), 270, a > BorderX - .4f, -1);
    }

    /// <summary>Alles, was die Figur auf dem Schrottplatz sieht, außer ihr selbst.</summary>
    void DrawYardWorld()
    {
        BeginFar();
        DrawCarPlanet();
        EndFar();
        DrawBentCell();
        DrawFriend();
    }
}
