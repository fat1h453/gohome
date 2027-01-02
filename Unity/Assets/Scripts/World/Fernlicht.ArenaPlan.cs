using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Streckenplan der Arena. Resources/ArenaTrack.txt (erzeugt von Tools/arena_track.py) ist die einzige Quelle für die
// Rennphysik, die Plätze der Besucher und die Modelle aus Blender/build_arena_world.py.
//
// Planmaße: Meter bei Arenamaßstab 1, Ursprung in der Mitte der Barriere, x nach rechts, y in die Stadt hinein. Die Arena
// liegt ganz bei x < 0 und wächst mit dem Maßstab von der Stadt weg. Weg ab der Ziellinie, Querablage nach rechts positiv.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float arenaSize = 1;
        public float arenaWide = 16; // m bei Maßstab 1, Bande zu Bande
        public float arenaDetail = 110; // m, dahinter genügen die Fernmodelle
    }

    sealed class ArenaPlan
    {
        public readonly struct Stand
        {
            public readonly float from,
                to,
                side; // -1 = links der Strecke
            public readonly int rows;

            public Stand(float from, float to, float side, int rows) => (this.from, this.to, this.side, this.rows) = (from, to, side, rows);
        }

        public readonly float half, // Mitte bis Bande, so sind die Modelle gebaut
            front, // Mitte bis Tribüne
            laneEnd, // Ende der Einfahrt (x)
            laneHalf,
            deep, // Tiefe einer Reihe
            first, // Höhe der ersten Reihe
            rise, // Stufe je Reihe
            seat; // Abstand der Besucher
        public readonly float length,
            step;
        public readonly List<Vector2> at = new List<Vector2>(),
            mud = new List<Vector2>(), // Weg, Querablage als Anteil von half
            grid = new List<Vector2>(),
            lights = new List<Vector2>(); // Weg, Querablage in m
        public readonly List<Stand> stands = new List<Stand>();
        public readonly Vector2 box,
            award;
        public readonly int sectors;
        readonly Vector2[] way_; // Fahrtrichtung je Stützpunkt

        public ArenaPlan(string text)
        {
            foreach (string line in text.Split('\n'))
            {
                string[] part = line.Trim().Split(' ');
                if (part.Length < 2 || part[0] == "#")
                    continue;
                float N(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                switch (part[0])
                {
                    case "half": half = N(1); break;
                    case "front": front = N(1); break;
                    case "lane": (laneEnd, laneHalf) = (N(1), N(2)); break;
                    case "rows": (deep, first, rise) = (N(1), N(2), N(3)); break;
                    case "seat": seat = N(1); break;
                    case "stand": stands.Add(new Stand(N(1), N(2), N(3), (int)N(4))); break;
                    case "mud": mud.Add(new Vector2(N(1), N(2))); break;
                    case "grid": grid.Add(new Vector2(N(1), N(2))); break;
                    case "light": lights.Add(new Vector2(N(1), N(2))); break;
                    case "box": box = new Vector2(N(1), N(2)); break;
                    case "award": award = new Vector2(N(1), N(2)); break;
                    case "sector": sectors++; break;
                    case "point": at.Add(new Vector2(N(1), N(2))); break;
                }
            }
            for (int i = 0; i < at.Count; i++)
                length += (at[(i + 1) % at.Count] - at[i]).magnitude;
            step = length / at.Count;
            way_ = new Vector2[at.Count];
            for (int i = 0; i < at.Count; i++)
                way_[i] = (at[(i + 1) % at.Count] - at[(i + at.Count - 1) % at.Count]).normalized;
        }

        /// <summary>Ort neben der Mittellinie und Fahrtrichtung dort.</summary>
        public Vector2 Spot(float way, float off, out Vector2 dir)
        {
            float u = Mathf.Repeat(way, length) / step;
            int i = Mathf.Min((int)u, at.Count - 1),
                k = (i + 1) % at.Count;
            dir = Vector2.Lerp(way_[i], way_[k], u - i).normalized;
            return Vector2.Lerp(at[i], at[k], u - i) + new Vector2(dir.y, -dir.x) * off;
        }

        /// <summary>Weg und Querablage eines Punkts. near: Stützpunkt, bei dem die Suche beginnt.</summary>
        public Vector2 Project(Vector2 spot, ref int near)
        {
            int best = near;
            float least = float.MaxValue;
            for (int k = -30; k <= 30; k++)
                Try((near + k + at.Count) % at.Count);
            if (least > front * front)
                for (int i = 0; i < at.Count; i++)
                    Try(i);
            void Try(int i)
            {
                float d = (at[i] - spot).sqrMagnitude;
                if (d < least)
                    (least, best) = (d, i);
            }
            near = best;
            float way = best * step + Vector2.Dot(spot - at[best], way_[best]);
            Vector2 mid = Spot(way, 0, out Vector2 dir);
            return new Vector2(way, Vector2.Dot(spot - mid, new Vector2(dir.y, -dir.x)));
        }
    }

    ArenaPlan arenaPlan;
    ArenaPlan Plan => arenaPlan ??= new ArenaPlan(Resources.Load<TextAsset>("ArenaTrack").text);

    float GateA => -94 - RowShift; // Barriere am Eingang, Stadtmaß
    float ArenaSize => Mathf.Clamp(cfg.arenaSize, .9f, 1.25f);

    /// <summary>Halbe Breite der Strecke im Planmaß.</summary>
    float CourseHalf => .5f * Mathf.Clamp(cfg.arenaWide, 13, 20);

    /// <summary>Planmaß zu Stadtmaß und zurück.</summary>
    Vector2 ArenaCity(Vector2 plan) => new Vector2(GateA, HubC) + plan * ArenaSize;

    Vector2 ArenaLocal(Vector2 city) => (city - new Vector2(GateA, HubC)) / ArenaSize;

    /// <summary>Stelle auf der Strecke im Stadtmaß. x: Weg, y: Anteil der halben Breite.</summary>
    Vector2 TrackSpot(Vector2 place, out float turn)
    {
        Vector2 spot = ArenaCity(Plan.Spot(place.x, place.y * CourseHalf, out Vector2 dir));
        turn = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        return spot;
    }

    RaceTrack raceTrack;
    (float, float, float, float, float, float) raceTrackFor; // Werte, mit denen die Strecke gebaut ist

    /// <summary>Die Strecke des Rennens, in Metern relativ zu CitySpot(0, 0).</summary>
    RaceTrack Circuit
    {
        get
        {
            var wanted = (CityScale, RowShift, cfg.raceAvoid, cfg.vehicleScale, ArenaSize, CourseHalf);
            if (raceTrack == null || raceTrackFor != wanted)
            {
                raceTrack = BuildCircuit();
                raceTrackFor = wanted;
                fieldReady = false; // die Startplätze liegen jetzt anders
            }
            return raceTrack;
        }
    }

    RaceTrack BuildCircuit()
    {
        ArenaPlan plan = Plan;
        float scale = ArenaSize * CityScale,
            half = CourseHalf;
        var knots = new List<RaceTrack.Knot>();
        foreach (Vector2 spot in plan.at)
            knots.Add(new RaceTrack.Knot(ArenaCity(spot) * CityScale, half * scale, half * scale));
        var mud = new List<RaceTrack.Hazard>();
        foreach (Vector2 m in plan.mud)
            mud.Add(new RaceTrack.Hazard(m.x * scale, m.y * half * scale, MudLong * scale, MudWide * half * scale));
        var grid = new Vector2[MostRivals];
        for (int i = 0; i < grid.Length; i++)
            grid[i] = new Vector2(plan.grid[i].x, plan.grid[i].y * half) * scale;
        return new RaceTrack(knots, mud, grid, 1.5f * cfg.vehicleScale, .3f * cfg.raceAvoid);
    }

    /// <summary>Strecke, Breite und Plätze schon beim Laden berechnen, sonst ruckelt es auf der Fahrt zur Arena.</summary>
    void WarmArena()
    {
        _ = Circuit;
        SeatGuests();
        ShapeArena();
    }

    const float MudLong = 5, // halbe Länge einer Pfütze
        MudWide = .36f; // halbe Breite als Anteil der halben Strecke

    /// <summary>Hält einen Punkt (Stadtmaß) in der Einfahrt von der Barriere bis auf die Zielgerade.</summary>
    Vector2 InLane(Vector2 city, float round)
    {
        // Am Eingang so breit wie der Damm davor, danach im Maßstab der Arena
        float half = Plan.laneHalf * Lerp(1, ArenaSize, Sat((GateA - city.x) / 6)) - round;
        return new Vector2(Max(city.x, GateA + Plan.laneEnd * ArenaSize), Mathf.Clamp(city.y, HubC - half, HubC + half));
    }

    float boundWay; // letzter Weg für InArena, damit die Suche kurz bleibt

    /// <summary>Nächster freier Punkt (Stadtmaß): auf der Strecke zwischen den Banden oder in der Einfahrt.</summary>
    Vector2 InArena(Vector2 city, float round, ref float way)
    {
        Vector2 lane = InLane(city, round);
        if (lane == city)
            return city;
        Vector2 track = KeepInside(Circuit, city * CityScale, round * CityScale, ref way, out _, out _) / CityScale;
        return (track - city).sqrMagnitude <= (lane - city).sqrMagnitude ? track : lane;
    }

    // ---------------------------------------------------------------- Streckenbreite

    /// <summary>Streckenmodell in Planlage, damit die Breite ohne neues Modell stimmt.</summary>
    sealed class ArenaMesh
    {
        public Vector3[] points;
        public Vector2[] place; // Weg und Querablage
    }

    readonly Dictionary<string, ArenaMesh> arenaMeshes = new Dictionary<string, ArenaMesh>();
    float arenaShapedFor; // halbe Breite, in der die Modelle gerade stehen, 0 = wie gebaut

    static bool ArenaShaped(string id) => id.StartsWith("arenaTrack", System.StringComparison.Ordinal);

    /// <summary>
    /// Passt alle arenaTrack-Modelle an die eingestellte Breite an: Der Belag wird gestreckt, Randstein und Bande rücken als
    /// Ganzes mit, der Streifen bis zur Tribüne gleicht aus. Ab Plan.front bleibt alles stehen.
    /// </summary>
    void ShapeArena()
    {
        float half = CourseHalf,
            was = arenaShapedFor > 0 ? arenaShapedFor : Plan.half;
        if (Abs(half - was) < .001f)
            return;
        arenaShapedFor = half;
        const float kerb = 1.3f, // so weit innen beginnt der Randstein
            wall = 1.7f; // so weit außen endet die Bande
        float more = half - Plan.half,
            inner = Plan.half - kerb,
            outer = Plan.half + wall;
        int near = 0;
        foreach (string id in new List<string>(meshes.Keys))
        {
            if (!ArenaShaped(id))
                continue;
            Mesh mesh = meshes[id];
            if (!arenaMeshes.TryGetValue(id, out ArenaMesh shape))
            {
                arenaMeshes[id] = shape = new ArenaMesh { points = mesh.vertices };
                shape.place = new Vector2[shape.points.Length];
                for (int i = 0; i < shape.place.Length; i++)
                    shape.place[i] = Plan.Project(new Vector2(shape.points[i].x, shape.points[i].z), ref near);
            }
            var moved = (Vector3[])shape.points.Clone();
            for (int i = 0; i < moved.Length; i++)
            {
                float off = shape.place[i].y,
                    far = Abs(off);
                if (far >= Plan.front)
                    continue;
                float add = far < inner ? more * far / inner : far < outer ? more : more * (Plan.front - far) / (Plan.front - outer);
                Plan.Spot(shape.place[i].x, 0, out Vector2 dir);
                Vector3 to = moved[i] + new Vector3(dir.y, 0, -dir.x) * (Mathf.Sign(off) * add);
                // Was neben der Einfahrt steht, bleibt neben der Einfahrt
                if (off < -inner && to.x > Plan.laneEnd && Abs(to.z) < Plan.laneHalf && Abs(moved[i].z) > Plan.laneHalf - .01f)
                    to.z = Mathf.Sign(moved[i].z) * Plan.laneHalf;
                moved[i] = to;
            }
            mesh.vertices = moved;
            mesh.RecalculateBounds();
        }
    }
}
