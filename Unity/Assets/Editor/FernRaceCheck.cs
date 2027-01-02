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
        PlaceInBox();
        for (int i = 0; i < 90 * 60 && Phase != "Racing"; i++)
        {
            Set("throttle", 0f);
            Set("rudder", 0f);
            Call("Sim", 1f / 90);
        }
        Expect(Phase == "Racing", "03 Startsignal");
    }

    /// <summary>
    /// Ein einfacher Fahrer: Er hält side Meter Abstand zur Ideallinie, fährt höchstens pace (m/s) und nutzt in Kurven skill der
    /// Haftung. left: Weg bis zum Halt in der Box, sonst unendlich.
    /// </summary>
    static float pilotSide; // gerade gefahrener Abstand zur Ideallinie

    static void Pilot(float side, float pace, float skill, float left = float.PositiveInfinity)
    {
        object track = Course;
        float speed = (float)Get("bikeSpeed"),
            grip = (float)Prop("BikeRaceTurn"),
            look = Mathf.Max(6, .75f * speed),
            goal = Mathf.Min(pace, Mathf.Sqrt(6 * Mathf.Max(0, left)));
        Vector2 me = (Vector2)Prop("BikeOnTrack");
        var find = new object[] { me, (float)Get("bikeWay") };
        Ask(track, "Project", find);
        float way = (float)find[1];
        // Um Langsamere auf der freieren Seite herum
        float want = (float)Ask(track, "Line", way + look) + side, mine = (float)Get("bikeOff");
        foreach (object r in Field())
        {
            float gap = (float)Ask(track, "Ahead", way, (float)Of(r, "way")), off = (float)Of(r, "off");
            if (gap > 0 && gap < 5 + .5f * speed && Mathf.Abs(off - want) < 2 && ((Vector2)Of(r, "vel")).magnitude < speed + .5f)
            {
                float pass = off + (mine < off ? -2.2f : 2.2f);
                side += (Mathf.Abs(pass) < 6 ? pass : 2 * off - pass) - want;
                break;
            }
        }
        side = pilotSide = Mathf.MoveTowards(pilotSide, side, 5f / 90);
        float Line(float at) => Mathf.Clamp((float)Ask(track, "Line", at) + side, (float)Ask(track, "WallLeft", at) + 1, (float)Ask(track, "WallRight", at) - 1);
        for (float d = 0; d < 70; d += 4)
        {
            float curve = Mathf.Max(Mathf.Abs((float)Ask(track, "LineBend", way + d)), .0005f);
            goal = Mathf.Min(goal, Mathf.Sqrt(skill * 8.8f * grip / curve + 2 * 8 * Mathf.Max(0, d - 4)));
        }
        var ahead = (Vector2)Ask(track, "Spot", way + look, left < 80 ? ((Vector2)Prop("BoxPlace")).y : Line(way + look));
        float aim = Mathf.Atan2(ahead.x - me.x, ahead.y - me.y) * Mathf.Rad2Deg,
            wrong = Mathf.DeltaAngle((float)Get("bikeTurn"), aim),
            // Schräglage für den Bogen durch den Zielpunkt, im Schritttempo der Lenker
            lean = Mathf.Atan(speed * speed * 2 * Mathf.Sin(wrong * Mathf.Deg2Rad) / look / 9.8f / grip) * Mathf.Rad2Deg / 41,
            steer = speed < 5 ? Mathf.Clamp(wrong / 20, -1, 1) : Mathf.Sign(lean) * Mathf.Pow(Mathf.Clamp01(Mathf.Abs(lean)), 1 / 1.4f);
        Set("throttle", speed < goal - .2f ? 1f : speed > goal + .8f || goal < .5f && speed > .2f ? -1f : 0f);
        Set("rudder", steer);
        Call("Sim", 1f / 90);
        Set("life", 100f);
    }

    /// <summary>Ein Rennen über die echte Fahrphysik. Danach fahren Feld und Motorrad vorwärts weiter bis auf ihre Startplätze.</summary>
    static RaceLog RunRace(float side, float pace, float skill, Action<float> each = null)
    {
        ToGreen();
        var log = new RaceLog();
        var last = new Dictionary<object, Vector2>();
        var still = new float[8];
        float length = (float)Of(Course, "length"),
            box = ((Vector2)Prop("BoxPlace")).x;
        for (int i = 0; i < 90 * 600; i++)
        {
            if (log.phase == null && Phase != "Racing")
            {
                log.phase = Phase;
                log.seconds = i / 90f;
                log.early = Field().Sum(r => (int)Of(r, "bumps"));
            }
            float left = float.PositiveInfinity;
            if (log.phase != null)
            {
                left = Mathf.Repeat(box - (float)Get("bikeWay"), length);
                if (left > length - 2)
                    left = 0;
            }
            if (i % 900 == 0 && log.phase == null)
                Debug.Log($"FernHolo: 03 t {i / 90} Bike Weg {(float)Get("bikeRaceWay"):0} quer {(float)Get("bikeOff"):0.0} mit {(float)Get("bikeSpeed"):0.0} m/s, Feld {string.Join(" ", Field().Select(r => $"{(float)Of(r, "total"):0}/{(float)Of(r, "off"):0.0}/{((Vector2)Of(r, "vel")).magnitude:0}"))}");
            Pilot(side, pace, skill, left);
            log.waited = Mathf.Max(log.waited, log.phase != null ? (float)Get("raceWait") : 0);
            // In der Luft greifen die zweidimensionalen Banden und Reifen nicht.
            if (Phase != "Lost")
                Measure(log, last, still, true, 1f / 90);
            each?.Invoke(i / 90f);
            if (log.phase != null && (Phase == "Countdown" || !(bool)Get("fieldRacing") && Field().All(r => (bool)Of(r, "parked"))))
            {
                log.home = log.waited < (float)Of(Get("cfg"), "raceReturn") - .5f; // danach stellt das Spiel das Feld einfach hin
                log.homeAfter = i / 90f - log.seconds;
                break;
            }
        }
        if (!log.home)
            Debug.Log($"FernHolo: 03 noch unterwegs, Motorrad {Get("bikeWay")}: " + string.Join(" | ", Field().Select(r => $"Ziel {Of(r, "done")} steht {Of(r, "parked")} Weg {Of(r, "way"):0.0} quer {Of(r, "off"):0.0} Tempo {((Vector2)Of(r, "vel")).magnitude:0.0}")));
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
            PlaceOnTrack(40, 0);
            StateOfRace("Grid");
            object track = Course;
            Debug.Log($"FernHolo: 03 Strecke {(float)Of(track, "length"):0.0} m, {(int)Of(track, "count")} Punkte");

            var page = ((Array)Call("Tools")).Cast<object>().Where(t => (string)Of(t, "page") == "Race").Select(t => (string)Of(t, "key")).ToList();
            string[] wanted = { "raceTempo", "raceBike", "racePace", "raceAccel", "raceBrake", "raceGrip", "raceDrift", "raceDraft", "raceAggro", "raceErrors", "raceSpread", "raceBand" };
            Expect(wanted.All(w => page.Any(key => key.EndsWith("cfg." + w))), $"03 Alle Regler auf der Seite Race ({page.Count})");

            CourseShape(track);

            var shots = new List<Color32[]>();
            var paint = new Stopwatch();
            int painted = 0;
            bool flushed = false;
            float slowest = 99, fastest = 0;
            ((Camera)Get("viewCamera")).farClipPlane = (float)Prop("FarPlane");
            // Der schnelle Fahrer nutzt auch auf den Geraden das eingestellte Motorradtempo.
            RaceLog good = RunRace(0, (float)Of(cfg, "raceBike"), .85f, t =>
            {
                if (t > 8 && Phase == "Racing")
                    foreach (object r in Field())
                        if (!(bool)Of(r, "done") && (float)Of(r, "spin") <= 0)
                        {
                            float v = ((Vector2)Of(r, "vel")).magnitude;
                            (slowest, fastest) = (Mathf.Min(slowest, v), Mathf.Max(fastest, v));
                        }
                if (Mathf.Abs(t - Mathf.Round(t / 9) * 9) < .004f && shots.Count < 8)
                    shots.Add(Render());
                if (t < 40 || painted >= 90)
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
            Debug.Log($"FernHolo: 05 Bildzeit im Feld bei voller Tribüne: Zeichnen {paint.Elapsed.TotalMilliseconds / painted:0.00} ms, Tempo {slowest:0.0} bis {fastest:0.0} m/s");
            Expect(fastest > 21 && slowest < .8f * fastest, "05 schnell auf der Geraden, gebremst in der Kurve");
            Judge("Guter Fahrer", good);
            Expect(good.phase == "Won", "03 Rennen ist gewinnbar");
            Expect(good.drift > 4 && good.lean > 2 && good.steer > 4, "03 Drift, Neigung und Lenkeinschlag sichtbar");
            Sheet("rennen", shots);

            // Von vorn aus der Nähe: Einschlag, Neigung und Nicken
            var near = new List<Color32[]>();
            RaceLog slow = RunRace(1.5f, 15, .7f, t =>
            {
                if (near.Count >= 6 || Mathf.Abs(t - (4 + near.Count * 6.3f)) > .006f)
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
            Put(cfg, "raceReturn", 180f);
            float normalPace = (float)Of(cfg, "racePace"), normalBike = (float)Of(cfg, "raceBike");
            float before = 0, after = 0, half = 0, bikeBefore = 0, bikeAfter = 0;
            RunRace(-1, 99, .9f, t =>
            {
                if (Mathf.Abs(t - 9) < .004f)
                {
                    (before, bikeBefore) = (Pace(), (float)Get("bikeSpeed"));
                    Put(cfg, "racePace", 9f);
                    Put(cfg, "raceBike", 8f);
                }
                if (Mathf.Abs(t - 13) < .004f)
                {
                    (after, bikeAfter) = (Pace(), (float)Get("bikeSpeed"));
                    Put(cfg, "raceTempo", .5f);
                }
                if (Mathf.Abs(t - 16) < .004f)
                {
                    half = Pace();
                    Put(cfg, "racePace", normalPace);
                    Put(cfg, "raceBike", normalBike);
                    Put(cfg, "raceTempo", 1f);
                }
            });
            Debug.Log($"FernHolo: 03 Tempo: Feld {before:0.0} -> {after:0.0} -> {half:0.0} m/s, Bike {bikeBefore:0.0} -> {bikeAfter:0.0} m/s");
            Expect(before > 12 && after < 10 && after > 6, "03 Höchsttempo Teilnehmer wirkt im laufenden Rennen");
            Expect(bikeBefore > 12 && bikeAfter < 9 && bikeAfter > 6, "03 Höchsttempo Bike wirkt im laufenden Rennen");
            Expect(half < .65f * after && half > 2, "03 Gesamtfaktor wirkt im laufenden Rennen");

        });

    /// <summary>Extreme Regler: rau, schnell, glatt, schmalste und breiteste Strecke. Aufruf wie RaceCheck.</summary>
    public static void RaceStress() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            Set("champion", true);
            Set("bikeJumps", true);
            PlaceOnTrack(40, 0);
            Put(cfg, "raceReturn", 180f);
            // Rauer Umgang: fünf Fahrer, viele Fehler, harte Stöße, das Motorrad steht im Weg
            foreach (var (key, value) in new[] { ("raceCars", 5f), ("raceAggro", 1f), ("raceErrors", 12f), ("raceCrash", 1f), ("raceRecoil", 2f), ("raceSpread", .25f) })
                Put(cfg, key, value);
            StateOfRace("Grid");
            Set("fieldReady", false);
            Put(cfg, "raceRounds", 1f);
            Judge("Rau", RunRace(3, 16, .8f));
            Put(cfg, "raceTempo", 1.8f);
            Judge("Rau und schnell", RunRace(-2, 22, .9f));
            Put(cfg, "raceTempo", .5f);
            Put(cfg, "raceGrip", .5f);
            Judge("Glatt und langsam", RunRace(-2, 22, .6f), false);
            foreach (var (key, value) in new[] { ("raceCars", 4f), ("raceAggro", .5f), ("raceErrors", 1.5f), ("raceCrash", .45f), ("raceRecoil", 1f), ("raceSpread", .06f), ("raceTempo", 1f), ("raceGrip", 1.2f), ("arenaWide", 13f) })
                Put(cfg, key, value);
            // Schmalste und breiteste Strecke, kleinste und größte Arena
            Judge("Schmal", RunRace(0, 22, .9f));
            Put(cfg, "arenaWide", 20f);
            Put(cfg, "arenaSize", 1.25f);
            Judge("Breit und groß", RunRace(0, 24, .9f));
            Put(cfg, "arenaWide", 16f);
            Put(cfg, "arenaSize", 1f);
            Put(cfg, "raceRounds", 2f);
        });

    /// <summary>Mehrere lange Kurven, eine lange Gerade und kein Knick.</summary>
    static void CourseShape(object track)
    {
        float length = (float)Of(track, "length"), run = 0, longest = 0, tightest = 999;
        int corners = 0, lefts = 0;
        float sign = 0, turned = 0;
        for (float way = 0; way < length; way++)
        {
            float bend = (float)Ask(track, "Bend", way);
            tightest = Mathf.Min(tightest, 1 / Mathf.Max(.0001f, Mathf.Abs(bend)));
            run = Mathf.Abs(bend) < .001f ? run + 1 : 0;
            longest = Mathf.Max(longest, run);
            float now = Mathf.Abs(bend) < .003f ? 0 : Mathf.Sign(bend);
            if (now != sign)
            {
                if (turned * Mathf.Rad2Deg > 40)
                    (corners, lefts) = (corners + 1, lefts + (sign < 0 ? 1 : 0));
                (sign, turned) = (now, 0);
            }
            turned += Mathf.Abs(bend);
        }
        Debug.Log($"FernHolo: 05 Runde {length:0} m, {corners} Kurven über 40°, davon {lefts} links, engster Radius {tightest:0} m, längste Gerade {longest:0} m");
        Expect(length > 1000 && corners >= 6 && lefts >= 2 && tightest > 25 && longest > 150, "05 Runde mit langen Kurven und Geraden");
    }
}
