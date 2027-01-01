using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>Volle Rennen mit dem ganzen Feld. Aufruf über -executeMethod FernHolo.RaceCheck ohne -quit, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    /// <summary>Messwerte eines Rennens.</summary>
    sealed class RaceLog
    {
        public float outside, // größter Überstand über die Wand (m)
            waited, // so lange stand das Motorrad schon in der Box, als das Feld bereit war (s)
            homeAfter,
            early, // Rempler bis zur Entscheidung
            inside, // tiefste Durchdringung zweier Körper (m)
            jump, // größter Weg eines Wagens in einem Schritt über sein Tempo hinaus (m)
            idle, // längster Stillstand nach dem Start (s)
            seconds,
            drift,
            lean,
            steer;
        public int bumps,
            spins,
            passes;
        public int[] order;
        public string phase;
        public bool home;
    }

    static List<object> Field() => ((IList)Get("racers")).Cast<object>().ToList();

    static float BodyYaw(object r) => (float)r.GetType().GetProperty("Body").GetValue(r);

    static object Ask(object target, string method, params object[] args) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public).Invoke(target, args);

    /// <summary>Ecken eines Wagens, unabhängig von der Rechnung im Spiel.</summary>
    static Vector2[] Corners(Vector2 at, Vector2 half, float yaw)
    {
        var z = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
        var x = new Vector2(z.y, -z.x);
        return new[] { at + x * half.x + z * half.y, at - x * half.x + z * half.y, at - x * half.x - z * half.y, at + x * half.x - z * half.y };
    }

    /// <summary>Tiefe, mit der sich zwei Vierecke überschneiden (Trennachsen an allen Kanten).</summary>
    static float Crossing(Vector2[] a, Vector2[] b)
    {
        float least = 99;
        foreach (Vector2[] box in new[] { a, b })
            for (int i = 0; i < 2; i++)
            {
                Vector2 edge = (box[i + 1] - box[i]).normalized,
                    axis = new Vector2(edge.y, -edge.x);
                float aLow = a.Min(p => Vector2.Dot(p, axis)),
                    aHigh = a.Max(p => Vector2.Dot(p, axis)),
                    bLow = b.Min(p => Vector2.Dot(p, axis)),
                    bHigh = b.Max(p => Vector2.Dot(p, axis));
                least = Mathf.Min(least, Mathf.Min(aHigh, bHigh) - Mathf.Max(aLow, bLow));
            }
        return Mathf.Max(0, least);
    }

    static void Measure(RaceLog log, Dictionary<object, Vector2> last, float[] still, bool withBike, float dt)
    {
        object track = Prop("Circuit");
        var cars = Field();
        var shapes = new List<Vector2[]>();
        for (int i = 0; i < cars.Count; i++)
        {
            object r = cars[i];
            Vector2 at = (Vector2)Of(r, "at"), vel = (Vector2)Of(r, "vel");
            Vector2[] box = Corners(at, (Vector2)Of(r, "half"), BodyYaw(r));
            shapes.Add(box);
            foreach (Vector2 p in box)
            {
                var find = new object[] { p, (float)Of(r, "way") };
                float off = (float)Ask(track, "Project", find), way = (float)find[1];
                log.outside = Mathf.Max(log.outside, off - (float)Ask(track, "WallRight", way), (float)Ask(track, "WallLeft", way) - off);
            }
            if (last.TryGetValue(r, out Vector2 was))
                log.jump = Mathf.Max(log.jump, (at - was).magnitude - vel.magnitude * dt);
            last[r] = at;
            bool waits = vel.magnitude > .5f || (bool)Of(r, "parked") || Get("raceState").ToString() == "Countdown";
            still[i] = waits ? 0 : still[i] + dt;
            log.idle = Mathf.Max(log.idle, still[i]);
            if (still[i] > 1.5f && still[i] - dt <= 1.5f)
                Debug.Log($"FernHolo: 03 Wagen {i} steht ({Get("raceState")}, rennt {Get("fieldRacing")}): " + string.Join(" | ", cars.Select(c => $"{(float)Of(c, "way"):0.0}/{(float)Of(c, "off"):0.0} will {(float)Of(c, "lane"):0.0} {BodyYaw(c) * Mathf.Rad2Deg:0}° {((Vector2)Of(c, "vel")).magnitude:0.0} m/s zurück {(float)Of(c, "back"):0.0} steht {Of(c, "parked")}")) + $" | Motorrad {Get("bikeWay")}/{Get("bikeOff")} {Get("bikeSpeed")}");
            log.drift = Mathf.Max(log.drift, Mathf.Abs((float)Of(r, "slip")) * Mathf.Rad2Deg);
            log.lean = Mathf.Max(log.lean, Mathf.Abs((float)Of(r, "lean")));
            log.steer = Mathf.Max(log.steer, Mathf.Abs((float)Of(r, "steer")));
        }
        if (withBike && (bool)Prop("BikeTouches"))
            shapes.Add(Corners((Vector2)Prop("BikeOnTrack"), new Vector2((float)Of(Get("cfg"), "bikeRound"), 1.12f * (float)Of(Get("cfg"), "vehicleScale")), (float)Prop("BikeYaw") * Mathf.Deg2Rad));
        if (cars.All(r => !(bool)Of(r, "done")))
        {
            int[] now = Enumerable.Range(0, cars.Count).OrderByDescending(k => (float)Of(cars[k], "total")).ToArray();
            if (log.order != null && !now.SequenceEqual(log.order))
                log.passes++;
            log.order = now;
        }
        for (int i = 0; i < shapes.Count; i++)
        for (int k = i + 1; k < shapes.Count; k++)
        {
            float deep = Crossing(shapes[i], shapes[k]);
            if (deep > .05f && deep > log.inside)
                Debug.Log($"FernHolo: 03 Durchdringung {deep:0.000} zwischen {i} und {k}: " + string.Join(" | ", cars.Select(r => $"{(float)Of(r, "way"):0.0}/{(float)Of(r, "off"):0.0} {((Vector2)Of(r, "vel")).magnitude:0} m/s Dreher {(float)Of(r, "spin"):0.0} steht {Of(r, "parked")}")) + $" | Motorrad {Get("bikeWay")}/{Get("bikeOff")}");
            log.inside = Mathf.Max(log.inside, deep);
        }
    }

    /// <summary>Bringt das Motorrad in die Box und wartet auf das Startsignal.</summary>
    static void ToGreen()
    {
        float center = (float)Prop("BowlX");
        Place("City", center + 25.5f, 93, 0, 0);
        for (int i = 0; i < 90 * 60 && Get("raceState").ToString() != "Racing"; i++)
        {
            Set("throttle", 0f);
            Set("rudder", 0f);
            Call("Sim", 1f / 90);
        }
        Expect(Get("raceState").ToString() == "Racing", "03 Startsignal");
    }

    /// <summary>
    /// Ein Rennen über die echte Fahrphysik: Ein einfacher Fahrer hält das Motorrad auf radius und fährt höchstens pace (m/s). Danach fährt das
    /// Feld zu Ende und zurück auf die Startplätze.
    /// </summary>
    static RaceLog RunRace(float radius, float pace, Action<float> each = null)
    {
        ToGreen();
        var log = new RaceLog();
        var last = new Dictionary<object, Vector2>();
        var still = new float[8];
        float center = (float)Prop("BowlX");
        for (int i = 0; i < 90 * 150; i++)
        {
            string phase = Get("raceState").ToString();
            if (log.phase == null && phase != "Racing")
            {
                log.phase = phase;
                log.seconds = i / 90f;
                log.early = Field().Sum(r => (int)Of(r, "bumps"));
            }
            Vector2 me = (Vector2)Prop("BikeInCity") - new Vector2(center, 96);
            float speed = (float)Get("bikeSpeed"),
                goal = pace;
            if (log.phase != null)
            {
                // Nach dem Ziel innen weiter bis in die Startbox
                radius = Mathf.MoveTowards(radius, 25.5f, 3f / 90);
                float left = Mathf.Repeat(-6.7f - Mathf.Atan2(me.y, me.x) * Mathf.Rad2Deg, 360) * Mathf.Deg2Rad * radius;
                goal = left < 1.2f || left > 155 && radius < 27 ? 0 : Mathf.Min(8, Mathf.Sqrt(6 * left));
            }
            if (i % 450 == 0 && log.phase == null)
                Debug.Log($"FernHolo: 03 t {i / 90} Bike Weg {(float)Get("bikeRaceWay"):0} bei {me.magnitude:0.0} m mit {(float)Get("bikeSpeed"):0.0} m/s, Feld {string.Join(" ", Field().Select(r => $"{(float)Of(r, "total"):0}/{(float)Of(r, "off"):0.0}/{((Vector2)Of(r, "vel")).magnitude:0}"))}");
            float look = Mathf.Max(5, .7f * speed),
                ahead = Mathf.Atan2(me.y, me.x) + look / radius,
                aim = Mathf.Atan2(radius * Mathf.Cos(ahead) - me.x, radius * Mathf.Sin(ahead) - me.y) * Mathf.Rad2Deg,
                wrong = Mathf.DeltaAngle((float)Get("bikeTurn"), aim),
                // Schräglage für den Bogen durch den Zielpunkt, im Schritttempo der Lenker
                lean = Mathf.Atan(speed * speed * 2 * Mathf.Sin(wrong * Mathf.Deg2Rad) / look / 9.8f) * Mathf.Rad2Deg / 41,
                steer = speed < 5 ? Mathf.Clamp(wrong / 20, -1, 1) : Mathf.Sign(lean) * Mathf.Pow(Mathf.Clamp01(Mathf.Abs(lean)), 1 / 1.4f);
            Set("throttle", speed < goal - .2f ? 1f : speed > goal + 1 || goal == 0 && speed > .2f ? -1f : 0f);
            Set("rudder", steer);
            Call("Sim", 1f / 90);
            Set("life", 100f);
            log.waited = Mathf.Max(log.waited, log.phase != null ? (float)Get("raceWait") : 0);
            Measure(log, last, still, true, 1f / 90);
            each?.Invoke(i / 90f);
            if (log.phase != null && (Get("raceState").ToString() == "Countdown" || !(bool)Get("fieldRacing") && Field().All(r => (bool)Of(r, "parked"))))
            {
                log.home = log.waited < (float)Of(Get("cfg"), "raceReturn") - .5f; // danach stellt das Spiel das Feld einfach hin
                log.homeAfter = i / 90f - log.seconds;
                break;
            }
        }
        if (!log.home)
            Debug.Log($"FernHolo: 03 noch unterwegs, Motorrad {(Vector2)Prop("BikeInCity") - new Vector2(center, 96)}: " + string.Join(" | ", Field().Select(r => $"Ziel {Of(r, "done")} steht {Of(r, "parked")} Weg {Of(r, "way"):0.0} quer {Of(r, "off"):0.0} Tempo {((Vector2)Of(r, "vel")).magnitude:0.0}")));
        log.bumps = Field().Sum(r => (int)Of(r, "bumps"));
        return log;
    }

    static void Judge(string name, RaceLog log, bool finish = true)
    {
        Debug.Log($"FernHolo: 03 {name}: {log.phase} nach {log.seconds:0.0} s, Überstand {log.outside:0.000} m, Durchdringung {log.inside:0.000} m, Sprung {log.jump:0.000} m, Stillstand {log.idle:0.0} s, bereit nach {log.homeAfter:0} s, Rempler {log.early}/{log.bumps}, Platzwechsel {log.passes}, Drift {log.drift:0}°, Neigung {log.lean:0.0}°, Einschlag {log.steer:0}°");
        Expect(log.outside < .05f, $"03 {name}: niemand verlässt die Strecke");
        Expect(log.inside < .08f, $"03 {name}: niemand fährt durch einen anderen");
        Expect(log.idle < 4, $"03 {name}: niemand bleibt stecken");
        if (finish)
            Expect(log.home, $"03 {name}: das ganze Feld kommt an und fährt auf die Startplätze");
    }

    static float Pace() => Field().Average(r => ((Vector2)Of(r, "vel")).magnitude);

    public static void RaceCheck() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            Set("champion", true); // ohne Ehrung, damit das Feld sichtbar zu Ende fährt
            Set("bikeJumps", true);
            Place("City", (float)Prop("BowlX") + 32, 96, 90, 0);
            Set("raceState", Enum.Parse(typeof(Fernlicht).GetNestedType("Heat", Any), "Grid"));
            Set("raceGate", 1f);
            object track = Prop("Circuit");
            Debug.Log($"FernHolo: 03 Strecke {(float)Of(track, "length"):0.0} m, {(int)Of(track, "count")} Punkte");

            var page = ((Array)Call("Tools")).Cast<object>().Where(t => (string)Of(t, "page") == "Race").Select(t => (string)Of(t, "key")).ToList();
            string[] wanted = { "raceTempo", "raceBike", "racePace", "raceAccel", "raceBrake", "raceGrip", "raceDrift", "raceDraft", "raceAggro", "raceErrors", "raceSpread", "raceBand" };
            Expect(wanted.All(w => page.Any(key => key.EndsWith("cfg." + w))), $"03 Alle Regler auf der Seite Race ({page.Count})");

            var shots = new List<Color32[]>();
            var paint = new Stopwatch();
            int painted = 0;
            bool flushed = false;
            RaceLog good = RunRace(30, 14.6f, t =>
            {
                if (Mathf.Abs(t - Mathf.Round(t / 4) * 4) < .004f && shots.Count < 6)
                    shots.Add(Render());
                if (t < 23 || painted >= 90)
                {
                    if (painted == 90 && !flushed)
                        flushed = Render() != null; // die gesammelten Zeichenaufrufe verbrauchen
                    return;
                }
                paint.Start();
                Call("DrawScene", 1.6f);
                paint.Stop();
                painted++;
            });
            Debug.Log($"FernHolo: 03 Bildzeit im Feld: Zeichnen {paint.Elapsed.TotalMilliseconds / painted:0.00} ms");
            Judge("Guter Fahrer", good);
            Expect(good.phase == "Won", "03 Rennen ist gewinnbar");
            Expect(good.drift > 4 && good.lean > 2 && good.steer > 4, "03 Drift, Neigung und Lenkeinschlag sichtbar");
            Sheet("rennen", shots);

            // Von vorn aus der Nähe: Einschlag, Neigung und Nicken
            var near = new List<Color32[]>();
            RaceLog slow = RunRace(33, 11, t =>
            {
                if (near.Count >= 6 || Mathf.Abs(t - (2 + near.Count * 1.7f)) > .006f)
                    return;
                object car = Field()[near.Count % 4];
                float yaw = BodyYaw(car);
                Vector2 at = (Vector2)Of(car, "at");
                Vector3 spot = V("CarFloor") + (Vector3)Call("CitySpot", at.x, at.y, 0f),
                    fwd = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                LookFrom(spot + fwd * 6.5f + new Vector3(fwd.z, 0, -fwd.x) * 2 + Vector3.up * 1.7f, spot + Vector3.up * .6f);
                near.Add(Render());
                NoLook();
            });
            Sheet("nah", near);
            Judge("Langsamer Fahrer", slow);
            Expect(slow.phase == "Lost", "03 Rennen ist verlierbar");

            // Regler im laufenden Rennen
            Put(cfg, "raceReturn", 90f);
            float before = 0, after = 0, half = 0, bikeBefore = 0, bikeAfter = 0;
            RunRace(32, 99, t =>
            {
                if (Mathf.Abs(t - 7) < .004f)
                {
                    (before, bikeBefore) = (Pace(), (float)Get("bikeSpeed"));
                    Put(cfg, "racePace", 9f);
                    Put(cfg, "raceBike", 8f);
                }
                if (Mathf.Abs(t - 11) < .004f)
                {
                    (after, bikeAfter) = (Pace(), (float)Get("bikeSpeed"));
                    Put(cfg, "raceTempo", .5f);
                }
                if (Mathf.Abs(t - 14) < .004f)
                {
                    half = Pace();
                    Put(cfg, "racePace", 16f);
                    Put(cfg, "raceBike", 16f);
                    Put(cfg, "raceTempo", 1f);
                }
            });
            Debug.Log($"FernHolo: 03 Tempo: Feld {before:0.0} -> {after:0.0} -> {half:0.0} m/s, Bike {bikeBefore:0.0} -> {bikeAfter:0.0} m/s");
            Expect(before > 12 && after < 10 && after > 6, "03 Höchsttempo Teilnehmer wirkt im laufenden Rennen");
            Expect(bikeBefore > 12 && bikeAfter < 9 && bikeAfter > 6, "03 Höchsttempo Bike wirkt im laufenden Rennen");
            Expect(half < .65f * after && half > 2, "03 Gesamtfaktor wirkt im laufenden Rennen");

            // Rauer Umgang: fünf Fahrer, viele Fehler, harte Stöße, das Motorrad steht im Weg
            foreach (var (key, value) in new[] { ("raceCars", 5f), ("raceAggro", 1f), ("raceErrors", 12f), ("raceCrash", 1f), ("raceRecoil", 2f), ("raceSpread", .25f) })
                Put(cfg, key, value);
            Set("raceState", Enum.Parse(typeof(Fernlicht).GetNestedType("Heat", Any), "Grid"));
            Set("fieldReady", false);
            Judge("Rau", RunRace(36, 12));
            Put(cfg, "raceTempo", 1.8f);
            Judge("Rau und schnell", RunRace(31, 15));
            Put(cfg, "raceTempo", .4f);
            Put(cfg, "raceGrip", .5f);
            Judge("Glatt und langsam", RunRace(31, 15));
            foreach (var (key, value) in new[] { ("raceCars", 4f), ("raceAggro", .5f), ("raceErrors", 1.5f), ("raceCrash", .45f), ("raceRecoil", 1f), ("raceSpread", .06f), ("raceTempo", 1f), ("raceGrip", 1.2f) })
                Put(cfg, key, value);
            LongTrack(cfg);
        });

    /// <summary>Dieselbe Physik auf einer langen Strecke mit Geraden und engen Kurven, als Probe für Abschnitt 05.</summary>
    static void LongTrack(object cfg)
    {
        Type kind = typeof(Fernlicht).GetNestedType("RaceTrack", Any),
            knot = kind.GetNestedType("Knot"),
            hazard = kind.GetNestedType("Hazard");
        float[,] plan = { { 0, 0 }, { 0, 90 }, { 0, 180 }, { 12, 250 }, { 60, 290 }, { 130, 285 }, { 170, 240 }, { 150, 190 }, { 100, 165 }, { 95, 130 }, { 130, 105 }, { 200, 110 }, { 260, 90 }, { 285, 30 }, { 265, -40 }, { 200, -75 }, { 120, -70 }, { 50, -95 }, { 10, -70 } };
        var knots = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(knot));
        for (int i = 0; i < plan.GetLength(0); i++)
            knots.Add(Activator.CreateInstance(knot, new Vector2(plan[i, 0] + 3000, plan[i, 1]), 8f, 8f));
        var none = Activator.CreateInstance(typeof(List<>).MakeGenericType(hazard));
        var grid = new Vector2[5];
        for (int i = 0; i < 5; i++)
            grid[i] = new Vector2(-6 - 5 * i, i % 2 == 0 ? -2.5f : 2.5f);
        var watch = Stopwatch.StartNew();
        object track = Activator.CreateInstance(kind, knots, none, grid, 1.5f, 3f);
        Debug.Log($"FernHolo: 03 Lange Strecke {(float)Of(track, "length"):0} m in {watch.Elapsed.TotalMilliseconds:0} ms berechnet");
        Set("raceTrack", track);
        Set("raceTrackFor", new Vector4((float)Prop("CityScale"), (float)Prop("RowShift"), (float)Of(cfg, "raceAvoid"), (float)Of(cfg, "vehicleScale")));
        Put(cfg, "racePace", 38f);
        Put(cfg, "raceCars", 5f);
        Set("raceLaps", 2);
        Call("PlaceField");
        Call("ArmField");
        Set("raceState", Enum.Parse(typeof(Fernlicht).GetNestedType("Heat", Any), "Racing"));
        var log = new RaceLog();
        var last = new Dictionary<object, Vector2>();
        var still = new float[8];
        float slowest = 99, fastest = 0, clock = 0;
        int steps = 0;
        var cost = new Stopwatch();
        var step = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), game, typeof(Fernlicht).GetMethod("FieldStep", Any));
        var done = new Dictionary<object, float>();
        for (; clock < 240 && done.Count < 5; clock += 1f / 90, steps++)
        {
            // Das Gummiband bleibt entspannt: Das Motorrad gilt als Mitfahrer in der Mitte des Felds
            Set("bikeRaceWay", Field().Average(r => (float)Of(r, "total")));
            cost.Start();
            step(1f / 90);
            cost.Stop();
            Measure(log, last, still, false, 1f / 90);
            foreach (object r in Field())
            {
                float v = ((Vector2)Of(r, "vel")).magnitude;
                if (clock > 8 && !(bool)Of(r, "done") && (float)Of(r, "spin") <= 0)
                {
                    slowest = Mathf.Min(slowest, v);
                    fastest = Mathf.Max(fastest, v);
                }
                if ((bool)Of(r, "done") && !done.ContainsKey(r))
                    done[r] = clock;
            }
        }
        log.phase = "Ziel";
        log.seconds = clock;
        log.bumps = Field().Sum(r => (int)Of(r, "bumps"));
        Judge("Lange Strecke", log, false);
        Debug.Log($"FernHolo: 03 Zielzeiten {string.Join(", ", done.Values.Select(d => d.ToString("0.0")))} s, Tempo {slowest:0.0} bis {fastest:0.0} m/s, {cost.Elapsed.TotalMilliseconds / steps:0.000} ms je Schritt");
        Expect(done.Count == 5, "03 Lange Strecke: alle fünf im Ziel");
        Expect(fastest > 28 && slowest < .75f * fastest, "03 Lange Strecke: schnell auf der Geraden, gebremst in der Kurve");
    }
}
