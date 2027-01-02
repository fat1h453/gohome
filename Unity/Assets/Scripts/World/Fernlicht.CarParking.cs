using System.Collections.Generic;
using UnityEngine;

// KI-PLAN3: Stellplätze auf dem Autoplaneten. Jedes stehende Fahrzeug bekommt den nächsten freien Platz neben seinem
// Wunschplatz. Belegt sind auch Krater, Schrotthaufen, Kran, Bagger, die Gasse der Bergung, Grenze, Straße und Türme. Damit
// steht bei keiner Einstellung ein Fahrzeug in einem anderen. Regler: Debug-Seite "Living Cars", "Space between vehicles".
public sealed partial class Fernlicht
{
    /// <summary>Grundfläche am Boden: gedrehtes Rechteck oder Kreis (round größer 0).</summary>
    readonly struct Lot
    {
        public readonly float x,
            z,
            cos,
            sin,
            wide, // halbe Breite
            deep, // halbe Länge
            round;

        public Lot(float x, float z, float turn, float wide, float deep)
        {
            (this.x, this.z, this.wide, this.deep) = (x, z, wide, deep);
            (cos, sin, round) = (Cos(turn * Mathf.Deg2Rad), Sin(turn * Mathf.Deg2Rad), 0);
        }

        public Lot(float x, float z, float round)
        {
            (this.x, this.z, this.round) = (x, z, round);
            (cos, sin, wide, deep) = (1, 0, round, round);
        }

        /// <summary>Halbe Ausdehnung entlang einer Richtung am Boden.</summary>
        float Reach(float ax, float az) =>
            round > 0 ? round : wide * Abs(ax * cos - az * sin) + deep * Abs(ax * sin + az * cos);

        static bool Parted(in Lot a, in Lot b, float ax, float az) =>
            Abs((b.x - a.x) * ax + (b.z - a.z) * az) >= a.Reach(ax, az) + b.Reach(ax, az);

        public bool Hits(in Lot other)
        {
            // Trennende Achsen: die Kanten beider Rechtecke, bei Kreisen zusätzlich die Verbindung der Mitten
            if (Parted(this, other, cos, -sin) || Parted(this, other, sin, cos))
                return false;
            if (Parted(this, other, other.cos, -other.sin) || Parted(this, other, other.sin, other.cos))
                return false;
            float dx = other.x - x,
                dz = other.z - z,
                far = Mathf.Sqrt(dx * dx + dz * dz);
            return round <= 0 && other.round <= 0 || far < .001f || !Parted(this, other, dx / far, dz / far);
        }
    }

    enum Crowd
    {
        Beggar,
        Poor,
        Rich,
        Dead, // Autoleiche, siehe World/Fernlicht.ScrapYard.cs
    }

    readonly struct Parked
    {
        public readonly string model;
        public readonly Vector3 at; // relativ zu CarFloor
        public readonly float turn;
        public readonly int seed;
        public readonly Crowd crowd;

        public Parked(string model, Vector3 at, float turn, int seed, Crowd crowd)
        {
            this.model = model;
            this.at = at;
            this.turn = turn;
            this.seed = seed;
            this.crowd = crowd;
        }
    }

    readonly List<Parked> parked = new List<Parked>();
    readonly List<Lot> lots = new List<Lot>();
    int parkedFor; // Fingerabdruck der Einstellungen, für die parked gilt

    /// <summary>Schrotthaufen i. Sie stehen hinten und lassen dem Bagger seinen Platz.</summary>
    Vector3 HeapAt(int i) =>
        i switch
        {
            0 => new Vector3(-17.5f, 0, 14),
            1 => new Vector3(-27, 0, 20),
            2 => new Vector3(6.5f, 0, 28),
            3 => new Vector3(-6, 0, 33),
            4 => new Vector3(-36, 0, 6),
            5 => new Vector3(-38, 0, 35),
            6 => new Vector3(-20, 0, 45),
            7 => new Vector3(-39, 0, 49),
            8 => new Vector3(-3, 0, 48),
            _ => new Vector3(8, 0, 45),
        };

    float HeapScale(int i) => cfg.heapSize * (1 + .4f * Scatter(i + 5));

    Vector3 TowerAt(int i) => new Vector3(BorderX + 9 + 9.5f * (i % 4), 0, 38 + 9 * (i / 4) - 3 * (i % 3));

    static readonly Vector3 DiggerAt = new Vector3(-21, 0, 6.6f);
    const float DiggerTurn = 32;

    float RoadX => BorderX + 15.8f;
    float LaneX => Max(1.6f, 1.06f * cfg.vehicleScale + .25f); // Mitte der Fahrspur neben der Straßenmitte
    Vector3 PalaceAt => new Vector3(BorderX + 24.5f, 0, 18);

    /// <summary>Grundfläche eines Fahrzeugs samt Augen und etwas Luft für Zittern und Hüpfer.</summary>
    Lot Footprint(string model, Vector3 at, float turn, float extra = 0)
    {
        if (!meshes.TryGetValue(model, out Mesh mesh))
            return new Lot(at.x, at.z, 1.5f);
        Bounds box = mesh.bounds;
        LiveBody face = BodyOf(model);
        float size = cfg.vehicleScale,
            front = Max(box.max.z, face.eye.z + EyeShift(face) + .24f * face.size * cfg.carEyes) * size,
            back = -box.min.z * size,
            wide = Max(Max(box.max.x, -box.min.x), face.eye.x + .23f * face.size * cfg.carEyes) * size,
            air = .5f * Max(0, cfg.parkGap) + .03f * size,
            shift = .5f * (front - back),
            a = turn * Mathf.Deg2Rad;
        return new Lot(at.x + shift * Sin(a), at.z + shift * Cos(a), turn, wide + extra + air, .5f * (front + back) + air);
    }

    bool LotFree(in Lot lot)
    {
        foreach (Lot other in lots)
            if (lot.Hits(other))
                return false;
        return true;
    }

    /// <summary>Sucht in immer weiteren Ringen um den Wunschplatz. Ist alles voll, bleibt das Fahrzeug weg.</summary>
    void Park(string model, Vector3 wish, float turn, int seed, Crowd crowd, float extra = 0)
    {
        bool rich = crowd == Crowd.Rich;
        for (int step = 0; step < 900; step++)
        {
            float far = .42f * Mathf.Sqrt(step) * 1.6f,
                a = step * 2.39996f + seed;
            Vector3 at = wish + new Vector3(far * Cos(a), 0, far * Sin(a));
            if (crowd == Crowd.Dead && !InsideYard(at, 2.6f))
                continue;
            if (at.z < (crowd == Crowd.Dead ? -30 : -13) || at.z > 54 || (rich ? at.x < BorderX : at.x > BorderX) || at.x < BorderX - 58 || at.x > BorderX + 30)
                continue;
            Lot lot = Footprint(model, at, turn, extra);
            if (!LotFree(lot))
                continue;
            lots.Add(lot);
            parked.Add(new Parked(model, at, turn, seed, crowd));
            return;
        }
    }

    static int Mix(int hash, float value) => unchecked(hash * 31 + value.GetHashCode());

    int ParkingPrint()
    {
        int h = 17;
        h = Mix(Mix(Mix(Mix(h, PodScale), cfg.craterSize), cfg.heapCount), cfg.heapSize);
        h = Mix(Mix(Mix(Mix(h, cfg.vehicleScale), cfg.vehicleGap), cfg.parkGap), cfg.carEyes);
        h = Mix(Mix(Mix(Mix(h, cfg.carCount), cfg.truckCount), cfg.bikeCount), cfg.toyCount);
        h = Mix(Mix(Mix(Mix(h, cfg.carSetX), cfg.carSetZ), cfg.truckSetX), cfg.truckSetZ);
        h = Mix(Mix(Mix(Mix(h, cfg.bikeSetX), cfg.bikeSetZ), cfg.toySetX), cfg.toySetZ);
        h = Mix(Mix(Mix(h, cfg.beggarCount), cfg.borderAt), cfg.glassTowers);
        h = Mix(Mix(Mix(Mix(h, cfg.rescueX), cfg.rescueZ), cfg.craneX), cfg.craneZ);
        return YardPrint(Mix(Mix(h, cfg.towFar), parked.Capacity > 0 ? 1 : 0));
    }

    /// <summary>Verteilt alle stehenden Fahrzeuge neu, sobald sich eine Einstellung ändert.</summary>
    void ParkVehicles()
    {
        if (parked.Capacity == 0)
            parked.Capacity = 64;
        int print = ParkingPrint();
        if (print == parkedFor)
            return;
        parkedFor = print;
        parked.Clear();
        lots.Clear();
        float size = cfg.vehicleScale;
        // Was schon feststeht
        lots.Add(new Lot(0, 0, 1.85f * cfg.craterSize * PodScale));
        for (int i = 0; i < Whole(cfg.heapCount); i++)
            lots.Add(new Lot(HeapAt(i).x, HeapAt(i).z, 3.5f * HeapScale(i)));
        lots.Add(new Lot(DiggerAt.x, DiggerAt.z, 2.6f));
        Vector3 bucket = DiggerAt + Quaternion.Euler(0, DiggerTurn, 0) * new Vector3(0, 0, 5);
        lots.Add(new Lot(bucket.x, bucket.z, 3.2f));
        lots.Add(new Lot(CraneX, cfg.craneZ, 180, 3, 3.9f));
        // Gasse der Bergung: Abschleppauto links, Zelle in der Mitte, Landeplatz rechts. Davor bleibt die Sicht frei
        float left = cfg.rescueX - cfg.towFar - 9.5f * size,
            right = cfg.rescueX + 5;
        lots.Add(new Lot(.5f * (left + right), cfg.rescueZ, 90, 2.6f, .5f * (right - left)));
        lots.Add(new Lot(cfg.rescueX - 1.5f, cfg.rescueZ - 9.5f, 0, 9, 7));
        // Grenze mit dem Weg der Rostlaube und dem Wächter
        lots.Add(new Lot(BorderX, 17, 0, .9f, 32));
        lots.Add(new Lot(BorderX - 8.6f, GateZ, 90, 2.35f * size, 5 + 2.4f * size));
        lots.Add(new Lot(BorderX + 1 + 2.5f * size, GateZ, 90, 1.3f * size, 2.6f * size));
        lots.Add(new Lot(RoadX, 20, 0, LaneX + 1.3f * size, 40));
        for (int i = 0; i < Whole(cfg.glassTowers); i++)
            lots.Add(new Lot(TowerAt(i).x, TowerAt(i).z, 4));
        lots.Add(new Lot(PalaceAt.x, PalaceAt.z, 200, 3.9f, 3));

        // Platz für das Motorrad, seine Rampe und den Anlauf
        // Landeplatz, Helfer, Speicherlampe und Pflanzreifen bleiben frei.
        lots.Add(new Lot(cfg.bikeSpotX+1, cfg.bikeSpotZ-4, 0, 7.5f, 5.5f));
        lots.Add(new Lot(cfg.bikeSpotX+3.2f, cfg.bikeSpotZ+2.5f, 0, 1, 3.5f));
        lots.Add(new Lot(cfg.bikeSpotX, .5f * (cfg.bikeSpotZ + cfg.yardBack), 0, 2.2f, .5f * (cfg.yardBack - cfg.bikeSpotZ)));
        for (int i = 0; i < Whole(cfg.beggarCount); i++)
        {
            string model = (i % 4) switch { 1 => "junkVan", 2 => "motorBike", 3 => "junkPlane", _ => "junkCar" };
            Vector3 at = i switch
            {
                0 => new Vector3(7.4f, 0, -2.6f),
                1 => new Vector3(11.3f, 0, -3),
                2 => new Vector3(5.4f, 0, 5.4f),
                3 => new Vector3(1.6f, 0, 15.6f),
                _ => new Vector3(BorderX - 3.4f, 0, GateZ - 5.2f - 4.6f * (i - 4)),
            };
            if (i % 4 == 2)
                at += new Vector3(cfg.bikeSetX, 0, cfg.bikeSetZ);
            float turn = i >= 4 ? 90 : 180 + 24 * Mathf.Clamp(at.x / 6, -1.4f, 1.4f);
            Park(model, at, turn, i, Crowd.Beggar, i == 0 ? 1.1f * size : 0); // neben dem ersten steht sein Schild
        }
        ParkRow("junkCar", Whole(cfg.carCount), 0, new Vector3(cfg.carSetX, 0, cfg.carSetZ));
        ParkRow("bigRig", Whole(cfg.truckCount), 1, new Vector3(cfg.truckSetX, 0, cfg.truckSetZ));
        ParkRow("motorBike", Whole(cfg.bikeCount), 2, new Vector3(cfg.bikeSetX, 0, cfg.bikeSetZ));
        ParkRow("rideToy", Whole(cfg.toyCount), 3, new Vector3(cfg.toySetX, 0, cfg.toySetZ));
        // Am Straßenrand der reichen Seite glänzen geparkte Wagen und ein Privatjet
        for (int i = 0; i < 3; i++)
            Park(RichCars[(i + 1) % 3], new Vector3(BorderX + 6.6f, 0, 1.5f + 4.4f * i + (i > 0 ? 8 : 0)), 205, 130 + i, Crowd.Rich);
        Park("jetPlane", new Vector3(BorderX + 24, 0, 5), 215, 140, Crowd.Rich);
        FillYard();
    }

    void ParkRow(string model, int count, int family, Vector3 shift)
    {
        float gap = Max(3.4f * cfg.vehicleScale, cfg.vehicleGap);
        for (int i = 0; i < count; i++)
        {
            string kind = family == 0 && i % 3 == 1 ? "junkVan" : family == 0 && i % 5 == 4 ? "junkPlane" : model;
            Vector3 at =
                family == 3
                    ? new Vector3(2.2f + 1.4f * i, 0, -7 - .5f * i)
                    : new Vector3(
                        -13 + (i * 2.1f + family * .8f) * gap * .55f - 1.5f * family,
                        0,
                        14.5f + 4.6f * family + 2.4f * Scatter(i + 9 * family)
                    );
            if (at.x > BorderX - 3)
                at.x = BorderX - 3 - 2 * Scatter(i);
            Park(kind, at + shift, 180 + 70 * (Scatter(i + 31 * family) - .5f), 10 + i + 9 * family, Crowd.Poor);
        }
    }

    /// <summary>Verkehr: gleiche Abstände je Spur, mehr Wagen als hintereinander passen fahren nicht.</summary>
    (Vector3 at, float turn) Traffic(int i, int count)
    {
        const float Loop = 66;
        bool up = i % 2 == 0;
        int lane = up ? (count + 1) / 2 : count / 2;
        float z = Mathf.Repeat(i / 2 * Loop / Max(1, lane) + (up ? 0 : 7) + clock * cfg.richPace * (up ? 1 : 1.25f), Loop) - 14;
        return (new Vector3(RoadX + (up ? LaneX : -LaneX), .06f, up ? z : 38 - z), up ? 0 : 180);
    }

    int TrafficCount => Mathf.Min(Whole(cfg.richCount), 2 * Whole(66 / (4.8f * cfg.vehicleScale + .6f)));
}
