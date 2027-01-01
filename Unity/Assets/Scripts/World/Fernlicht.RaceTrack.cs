using System.Collections.Generic;
using UnityEngine;

// Allgemeine Beschreibung einer Rennstrecke. Die Rennphysik (Fernlicht.RacePhysics.cs) kennt nur diese Klasse.
//
// Eine neue Strecke braucht nur andere Stützpunkte (Mittellinie samt Breite), Hindernisse und Startplätze, siehe
// BuildOval(). Daraus entstehen Bogenlänge, Krümmung, Ideallinie und deren Krümmung.
//
// Alle Längen in Metern, Ebene (x nach rechts, z in die Stadt) relativ zu CitySpot(0, 0). Querablage und Krümmung sind
// nach rechts positiv, in Fahrtrichtung gesehen. Winkel wie überall: 0 = z, im Uhrzeigersinn.
public sealed partial class Fernlicht
{
    sealed class RaceTrack
    {
        /// <summary>Stützpunkt der Mittellinie mit dem Platz bis zur linken und rechten Wand.</summary>
        public readonly struct Knot
        {
            public readonly Vector2 at;
            public readonly float left,
                right;

            public Knot(Vector2 at, float left, float right) => (this.at, this.left, this.right) = (at, left, right);
        }

        /// <summary>Schlechter Belag, den das Feld umfährt: Mitte als Weg und Querablage, halbe Länge und Breite.</summary>
        public readonly struct Hazard
        {
            public readonly float way,
                offset,
                halfLong,
                halfWide;

            public Hazard(float way, float offset, float halfLong, float halfWide) => (this.way, this.offset, this.halfLong, this.halfWide) = (way, offset, halfLong, halfWide);
        }

        public readonly int count; // Abtastpunkte, durch 16 teilbar
        public readonly float length,
            step; // Abstand der Abtastpunkte
        public readonly Hazard[] hazards;
        public readonly Vector2[] grid; // Startplätze: x Weg, y Querablage
        readonly Vector2[] at,
            right;
        readonly float[] heading,
            bend, // Krümmung der Mittellinie (1/m)
            wallLeft, // Querablage der linken Wand, negativ
            wallRight,
            softLeft, // so weit darf die Ideallinie, samt Wagenbreite und Hindernissen
            softRight,
            line, // Ideallinie
            lineBend;

        const int Coarsest = 16;

        /// <param name="knots">Geschlossene Mittellinie in Fahrtrichtung. Der erste Punkt liegt auf der Ziellinie.</param>
        /// <param name="body">Abstand der Wagenmitte zu Wand und Hindernis</param>
        /// <param name="swing">So weit vor einem Hindernis ist das Feld schon daneben</param>
        public RaceTrack(IList<Knot> knots, IList<Hazard> hazards, Vector2[] grid, float body, float swing)
        {
            // Weiche Kurve durch die Stützpunkte, fein abgetastet
            var fine = new List<Vector2>();
            var wide = new List<Vector2>();
            var run = new List<float> { 0 };
            int n = knots.Count;
            for (int i = 0; i < n; i++)
            {
                Knot a = knots[(i + n - 1) % n],
                    b = knots[i],
                    c = knots[(i + 1) % n],
                    d = knots[(i + 2) % n];
                int parts = Mathf.Max(2, Mathf.CeilToInt((c.at - b.at).magnitude / .25f));
                for (int k = 0; k < parts; k++)
                {
                    float u = k / (float)parts;
                    fine.Add(.5f * (2 * b.at + (c.at - a.at) * u + (2 * a.at - 5 * b.at + 4 * c.at - d.at) * (u * u) + (3 * b.at - a.at - 3 * c.at + d.at) * (u * u * u)));
                    wide.Add(new Vector2(Mathf.Lerp(b.left, c.left, u), Mathf.Lerp(b.right, c.right, u)));
                }
            }
            for (int i = 0; i < fine.Count; i++)
                run.Add(run[i] + (fine[(i + 1) % fine.Count] - fine[i]).magnitude);
            length = run[fine.Count];

            // Gleiche Abstände nach Bogenlänge, rund 1 m
            count = Mathf.Max(4, Mathf.RoundToInt(length / Coarsest)) * Coarsest;
            step = length / count;
            at = new Vector2[count];
            right = new Vector2[count];
            heading = new float[count];
            bend = new float[count];
            wallLeft = new float[count];
            wallRight = new float[count];
            softLeft = new float[count];
            softRight = new float[count];
            line = new float[count];
            lineBend = new float[count];
            for (int i = 0, k = 0; i < count; i++)
            {
                while (k < fine.Count - 1 && run[k + 1] < i * step)
                    k++;
                float u = Mathf.InverseLerp(run[k], run[k + 1], i * step);
                int next = (k + 1) % fine.Count;
                at[i] = Vector2.Lerp(fine[k], fine[next], u);
                wallLeft[i] = -Mathf.Lerp(wide[k].x, wide[next].x, u);
                wallRight[i] = Mathf.Lerp(wide[k].y, wide[next].y, u);
            }
            Shape(at, heading, bend);
            for (int i = 0; i < count; i++)
                right[i] = new Vector2(Mathf.Cos(heading[i]), -Mathf.Sin(heading[i]));
            this.hazards = new List<Hazard>(hazards).ToArray();
            this.grid = grid;
            FindLine(body, swing);
        }

        int Index(int i) => (i % count + count) % count;

        /// <summary>Richtung und Krümmung einer geschlossenen Punktfolge, leicht geglättet.</summary>
        void Shape(Vector2[] path, float[] turn, float[] curve)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 d = path[Index(i + 1)] - path[Index(i - 1)];
                turn[i] = Mathf.Atan2(d.x, d.y);
            }
            for (int i = 0; i < count; i++)
                curve[i] = Mathf.DeltaAngle(turn[Index(i - 1)] * Mathf.Rad2Deg, turn[Index(i + 1)] * Mathf.Rad2Deg) * Mathf.Deg2Rad / Mathf.Max(.01f, (path[Index(i + 1)] - path[Index(i - 1)]).magnitude);
            var old = new float[count];
            for (int pass = 0; pass < 3; pass++)
            {
                curve.CopyTo(old, 0);
                for (int i = 0; i < count; i++)
                    curve[i] = .25f * old[Index(i - 1)] + .5f * old[i] + .25f * old[Index(i + 1)];
            }
        }

        /// <summary>
        /// Ideallinie: Ein federnder Stab zwischen den Wänden. Er will gerade sein (großer Radius) und kurz. Erst grob,
        /// dann immer feiner gerechnet, damit auch lange Kurven in wenigen Durchgängen stimmen.
        /// </summary>
        void FindLine(float body, float swing)
        {
            const float stiff = 12, // ab dieser Länge (m) zählt der kürzere Weg mehr als der größere Radius
                slope = .3f; // so schnell rücken die Grenzen vor einem Hindernis heran (m je m)
            for (int i = 0; i < count; i++)
            {
                softLeft[i] = wallLeft[i] + body;
                softRight[i] = wallRight[i] - body;
            }
            foreach (Hazard h in hazards)
                for (int i = 0; i < count; i++)
                {
                    if (Mathf.Abs(Ahead(h.way, i * step)) > h.halfLong + swing)
                        continue;
                    float roomLeft = h.offset - h.halfWide - wallLeft[i],
                        roomRight = wallRight[i] - h.offset - h.halfWide;
                    if (Mathf.Max(roomLeft, roomRight) < 2.5f * body)
                        continue; // kein Platz daneben, dann eben hindurch
                    if (roomRight >= roomLeft)
                        softLeft[i] = Mathf.Max(softLeft[i], h.offset + h.halfWide + body);
                    else
                        softRight[i] = Mathf.Min(softRight[i], h.offset - h.halfWide - body);
                }
            for (int i = 0; i < 2 * count; i++)
            {
                int a = Index(i),
                    b = Index(i + 1),
                    c = Index(-i),
                    d = Index(-i - 1);
                softLeft[b] = Mathf.Max(softLeft[b], softLeft[a] - slope * step);
                softRight[b] = Mathf.Min(softRight[b], softRight[a] + slope * step);
                softLeft[d] = Mathf.Max(softLeft[d], softLeft[c] - slope * step);
                softRight[d] = Mathf.Min(softRight[d], softRight[c] + slope * step);
            }
            for (int i = 0; i < count; i++)
            {
                if (softLeft[i] > softRight[i])
                    softLeft[i] = softRight[i] = .5f * (softLeft[i] + softRight[i]);
                line[i] = Mathf.Clamp(0, softLeft[i], softRight[i]);
            }
            for (int s = Coarsest; s >= 1; s /= 2)
            {
                float bendy = stiff * stiff / (s * step * s * step);
                for (int pass = 0; pass < 80; pass++)
                    for (int i = 0; i < count; i += s)
                    {
                        Vector2 near = LinePoint(i - s) + LinePoint(i + s),
                            wide = LinePoint(i - 2 * s) + LinePoint(i + 2 * s),
                            goal = (bendy * (4 * near - wide) + near) / (6 * bendy + 2);
                        float o = Vector2.Dot(goal - at[i], right[i]);
                        line[i] = Mathf.Clamp(line[i] + 1.3f * (o - line[i]), softLeft[i], softRight[i]);
                    }
                for (int i = 0; s > 1 && i < count; i += s)
                    line[i + s / 2] = Mathf.Clamp(.5f * (line[i] + line[Index(i + s)]), softLeft[i + s / 2], softRight[i + s / 2]);
            }
            var path = new Vector2[count];
            for (int i = 0; i < count; i++)
                path[i] = LinePoint(i);
            Shape(path, new float[count], lineBend);
        }

        Vector2 LinePoint(int i)
        {
            i = Index(i);
            return at[i] + right[i] * line[i];
        }

        float Read(float[] data, float way)
        {
            float u = Mathf.Repeat(way, length) / step;
            int i = Mathf.Min((int)u, count - 1);
            return Mathf.Lerp(data[i], data[i + 1 < count ? i + 1 : 0], u - i);
        }

        /// <summary>Weg von a nach b auf der Runde, vorwärts positiv, höchstens eine halbe Runde.</summary>
        public float Ahead(float a, float b) => Mathf.Repeat(b - a + .5f * length, length) - .5f * length;

        public float Bend(float way) => Read(bend, way);

        public float LineBend(float way) => Read(lineBend, way);

        public float Line(float way) => Read(line, way);

        public float SoftLeft(float way) => Read(softLeft, way);

        public float SoftRight(float way) => Read(softRight, way);

        public float WallLeft(float way) => Read(wallLeft, way);

        public float WallRight(float way) => Read(wallRight, way);

        /// <summary>Fahrtrichtung (rad).</summary>
        public float Heading(float way)
        {
            float u = Mathf.Repeat(way, length) / step;
            int i = Mathf.Min((int)u, count - 1);
            return Mathf.LerpAngle(heading[i] * Mathf.Rad2Deg, heading[i + 1 < count ? i + 1 : 0] * Mathf.Rad2Deg, u - i) * Mathf.Deg2Rad;
        }

        public Vector2 Spot(float way, float offset)
        {
            float u = Mathf.Repeat(way, length) / step;
            int i = Mathf.Min((int)u, count - 1),
                k = i + 1 < count ? i + 1 : 0;
            return Vector2.Lerp(at[i], at[k], u - i) + Vector2.Lerp(right[i], right[k], u - i).normalized * offset;
        }

        /// <summary>Querablage eines Punkts. way: letzter bekannter Weg, danach der neue (0 bis length).</summary>
        public float Project(Vector2 spot, ref float way)
        {
            int i = Index(Mathf.RoundToInt(way / step));
            float best = (at[i] - spot).sqrMagnitude;
            for (int moved = 0; moved < 80; moved++)
            {
                int ahead = Index(i + 1),
                    back = Index(i - 1);
                float a = (at[ahead] - spot).sqrMagnitude,
                    b = (at[back] - spot).sqrMagnitude;
                if (Mathf.Min(a, b) >= best)
                    break;
                i = a < b ? ahead : back;
                best = Mathf.Min(a, b);
            }
            float reach = 2 + Mathf.Max(-wallLeft[i], wallRight[i]);
            if (best > reach * reach) // versetzt: überall suchen
                for (int k = 0; k < count; k++)
                    if ((at[k] - spot).sqrMagnitude < best)
                        (i, best) = (k, (at[k] - spot).sqrMagnitude);
            Vector2 d = spot - at[i];
            float aside = Vector2.Dot(d, right[i]),
                along = Vector2.Dot(d, new Vector2(Mathf.Sin(heading[i]), Mathf.Cos(heading[i])));
            way = Mathf.Repeat(i * step + Mathf.Clamp(along / Mathf.Max(.2f, 1 - bend[i] * aside), -step, step), length);
            return aside;
        }

        public bool Dirty(float way, float offset)
        {
            foreach (Hazard h in hazards)
                if (Mathf.Abs(Ahead(h.way, way)) < h.halfLong && Mathf.Abs(offset - h.offset) < h.halfWide)
                    return true;
            return false;
        }
    }

    RaceTrack raceTrack;
    Vector4 raceTrackFor; // Werte, mit denen die Strecke gebaut ist
    const float TrackMid = 34; // Radius der Mittellinie

    /// <summary>Die Strecke des Rennens. Abschnitt 05 ersetzt nur BuildOval().</summary>
    RaceTrack Circuit
    {
        get
        {
            var wanted = new Vector4(CityScale, RowShift, cfg.raceAvoid, cfg.vehicleScale);
            if (raceTrack == null || raceTrackFor != wanted)
            {
                raceTrack = BuildOval();
                raceTrackFor = wanted;
            }
            return raceTrack;
        }
    }

    /// <summary>Das Rund der Arena, linksherum. Die Wände stehen bei 23 und 44, der Schlamm liegt innen.</summary>
    RaceTrack BuildOval()
    {
        const int parts = 48;
        float scale = CityScale;
        var knots = new List<RaceTrack.Knot>();
        for (int i = 0; i < parts; i++)
            knots.Add(new RaceTrack.Knot(TrackPoint(360f * i / parts, TrackMid) * scale, (TrackMid - 23) * scale, (44 - TrackMid) * scale));
        float degree = TrackMid * Mathf.Deg2Rad * scale;
        var mud = new List<RaceTrack.Hazard>();
        for (int i = 0; i < 6; i++)
            mud.Add(new RaceTrack.Hazard((30 + 60 * i) * degree, -6 * scale, 9 * degree, 6 * scale));
        var grid = new Vector2[MostRivals];
        for (int i = 0; i < grid.Length; i++)
            grid[i] = new Vector2(-5 * degree, (29 + 3.2f * i - TrackMid) * scale);
        return new RaceTrack(knots, mud, grid, 1.5f * cfg.vehicleScale, .3f * cfg.raceAvoid);
    }
}
