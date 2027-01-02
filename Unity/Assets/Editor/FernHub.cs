using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Straßennetz, Hub und Flughafen (KI-Plan 05): Erreichbarkeit, Zaun, Schranke, Verkehr, Aufzugschild, Wracks, Bildzeit und
/// Bilder. Aufruf über -executeMethod FernHolo.Hub (ohne -quit), nur der Verkehr: FernHolo.HubTraffic.
/// </summary>
public static partial class FernHolo
{
    static Vector3 CityAt(float a, float c, float h) => (Vector3)Prop("CarFloor") + (Vector3)Call("CitySpot", a, c, h);

    static Vector2 InCity(Vector3 spot)
    {
        Vector3 zero = (Vector3)Call("CitySpot", 0f, 0f, 0f);
        return new Vector2(spot.x - zero.x, spot.z - zero.z) / (float)Prop("CityScale");
    }

    static bool FreeSpot(float a, float c)
    {
        var at = (Vector3)Call("CitySpot", a, c, 0f);
        return ((Vector3)Call("CityFree", at) - at).sqrMagnitude < .0001f;
    }

    /// <summary>Alle Felder zu 0,5 m, die das Motorrad von der Hubmitte aus erreicht.</summary>
    static HashSet<(int, int)> Flood()
    {
        var seen = new HashSet<(int, int)> { (0, 192) };
        var open = new Queue<(int, int)>(seen);
        while (open.Count > 0)
        {
            var (a, c) = open.Dequeue();
            foreach (var next in new[] { (a + 1, c), (a - 1, c), (a, c + 1), (a, c - 1) })
                if (!seen.Contains(next) && FreeSpot(next.Item1 * .5f, next.Item2 * .5f))
                {
                    seen.Add(next);
                    open.Enqueue(next);
                }
        }
        return seen;
    }

    public static void HubTraffic() => Play(() => { HubStart(); Traffic(); });

    static void HubStart()
    {
        Set("dayMode", 1);
        Set("daylight", 1f);
        Call("ChapterJump", 17);
        Sim(3);
        Set("barrierBroken", true);
        Set("barrierClock", 999f);
        Place("City", 0, 30, 0, 0);
        Call("EnterCity");
        Call("ResetErrands");
    }

    /// <summary>Zehn Minuten Verkehr: jedes Ziel, niemand hängt, keiner fährt durch einen anderen.</summary>
    static void Traffic()
    {
        Place("City", 30, 8, 0, 0); // abseits
        Call("EnterCity");
        Call("ResetErrands");
        var errands = (System.Collections.IList)Get("errands");
        var visits = (int[])Get("errandVisits");
        System.Array.Clear(visits, 0, visits.Length);
        int parade = (int)Prop("ParadeCount"), n = errands.Count, ticks = 0, touch = 0, again = 0;
        var last = new Vector3[n];
        var still = new float[n];
        var goal = new int[n];
        float longest = 0, leap = 0, mostParade = 0;
        string where = "", bumps = "";
        var halt = new float[6];
        var way = new float[6];
        var hit = new HashSet<(int, int)>();
        for (int i = 0; i < n; i++)
            (last[i], goal[i]) = ((Vector3)Of(errands[i], "at"), -1);
        for (int i = 0; i < 600 * 30; i++, ticks++)
        {
            Set("clock", (float)Get("clock") + 1f / 30);
            Call("TickErrands", 1f / 30);
            for (int p = 0; p < parade; p++)
            {
                Call("DriveParade", p, -100f, 100f, 1f / 30);
                float at = ((float[])Get("paradeAt"))[p];
                halt[p] = at - way[p] < .002f ? halt[p] + 1f / 30 : 0;
                way[p] = at;
                mostParade = Mathf.Max(mostParade, halt[p]);
            }
            var boxes = new List<(Vector2 at, Vector2 dir, float half, float high, int id)>();
            for (int k = 0; k < n; k++)
            {
                object e = errands[k];
                var at = (Vector3)Of(e, "at");
                int phase = (int)Of(e, "phase");
                float step = (at - last[k]).magnitude;
                leap = Mathf.Max(leap, step);
                still[k] = phase != 2 && step < .003f ? still[k] + 1f / 30 : 0;
                if (still[k] > longest)
                    (longest, where) = (still[k], $"Wagen {k}, Ziel {Of(e, "goal")}, Phase {phase} bei {at}");
                if (phase == 2 && goal[k] != (int)Of(e, "goal"))
                {
                    again += (int)Of(e, "last") == (int)Of(e, "goal") ? 1 : 0;
                    goal[k] = (int)Of(e, "goal");
                }
                if (phase == 0)
                    goal[k] = -1;
                last[k] = at;
                float turn = (float)Of(e, "turn") * Mathf.Deg2Rad;
                boxes.Add((new Vector2(at.x, at.z), new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), 2, at.y, k));
                if (Of(e, "kid") != null)
                {
                    var kid = (Vector3)Of(e, "kidAt");
                    float look = (float)Of(e, "kidTurn") * Mathf.Deg2Rad;
                    boxes.Add((new Vector2(kid.x, kid.z), new Vector2(Mathf.Sin(look), Mathf.Cos(look)), 1.3f, kid.y, 50 + k));
                }
            }
            for (int p = 0; p < parade; p++)
            {
                object s = Call("Parade", ((float[])Get("paradeAt"))[p]);
                float turn = (float)s.GetType().GetField("Item2").GetValue(s) * Mathf.Deg2Rad;
                boxes.Add(((Vector2)s.GetType().GetField("Item1").GetValue(s), new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)), p < 2 ? 3.4f : 2, 0, 100 + p));
            }
            // Zwei Wagen überlappen, wenn sich ihre Mittellinien auf unter 1,7 m nahekommen
            for (int x = 0; x < boxes.Count; x++)
                for (int y = x + 1; y < boxes.Count; y++)
                {
                    if (boxes[x].id >= 100 || Mathf.Abs(boxes[x].high - boxes[y].high) > 1.5f || (boxes[x].at - boxes[y].at).sqrMagnitude > 36)
                        continue;
                    if (boxes[y].id == 50 + boxes[x].id) // das eigene Kind
                        continue;
                    float near = 99;
                    for (float u = -1; u <= 1; u += .25f)
                        for (float v = -1; v <= 1; v += .25f)
                            near = Mathf.Min(near, (boxes[x].at + boxes[x].dir * (boxes[x].half - .85f) * u - boxes[y].at - boxes[y].dir * (boxes[y].half - .85f) * v).magnitude);
                    if (near < 1.35f)
                    {
                        if (hit.Add((boxes[x].id, boxes[y].id)))
                        {
                            touch++;
                            if (touch < 14)
                                bumps += $" {boxes[x].id}/{boxes[y].id} bei {boxes[x].at}";
                        }
                    }
                    else
                        hit.Remove((boxes[x].id, boxes[y].id));
                }
        }
        int sum = 0, least = 999;
        foreach (int v in visits)
            (sum, least) = (sum + v, Mathf.Min(least, v));
        Expect(least > 0, $"01 {sum} Halte in 10 Minuten, je Ziel {string.Join(", ", visits)}");
        Expect(longest < 20, $"01 längster Stillstand unterwegs {longest:0.0} s ({where})");
        Expect(mostParade < 20, $"01 die Parade steht höchstens {mostParade:0.0} s");
        Expect(leap < .4f, $"01 kein Sprung, größter Schritt {leap:0.00} m");
        Expect(again == 0, $"01 {again} mal dasselbe Ziel gleich wieder");
        Expect(touch <= sum / 20, $"01 {touch} Berührungen:{bumps}");
    }

    public static void Hub() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            var meshes = (Dictionary<string, Mesh>)Get("meshes");

            // Alles, was gezeichnet werden soll, gibt es auch
            foreach (string id in new[] { "hubPlaza", "cityRoad", "arenaRoad", "liftCourt", "cityLamp", "hubGantry", "hubSign", "liftSign", "glyphA", "airFence", "airFenceRun", "airGate", "airBoom", "airBooth", "courtEdge", "cityPalace", "cityVerge", "cityTrain", "beatCar", "beatVan~", "beatShiner", "beatBumper" })
                Expect(meshes.ContainsKey(id), "Modell " + id);

            // Straßen sind frei, bei jeder Reglerstellung
            float paraded = (float)Of(cfg, "cityParade");
            Put(cfg, "cityParade", 0f); // stehende Wagen zählen hier nicht
            foreach (var (wide, deep) in new[] { (44f, 44f), (44f, 38f), (56f, 46f), (50f, 38f) })
                {
                    Put(cfg, "cityWide", wide);
                    Put(cfg, "hubDeep", deep);
                    Put(cfg, "hubParked", 16f);
                    string stuck = "";
                    void Line(float a0, float c0, float a1, float c1)
                    {
                        float step = .4f / Mathf.Max(.4f, Vector2.Distance(new Vector2(a0, c0), new Vector2(a1, c1)));
                        for (float t = 0; t <= 1; t += step)
                            if (!FreeSpot(Mathf.Lerp(a0, a1, t), Mathf.Lerp(c0, c1, t)))
                            {
                                stuck += $" ({Mathf.Lerp(a0, a1, t):0.0}, {Mathf.Lerp(c0, c1, t):0.0})";
                                return;
                            }
                    }
                    foreach (float a in new[] { -7, -3.5f, 0, 3.5f, 7 })
                        Line(a, 24, a, 168);
                    foreach (float a in new[] { 18.5f, 22, 25.5f })
                        Line(a, 76, a, 183);
                    foreach (float a in new[] { -18.5f, -22, -25.5f })
                        Line(a, 76, a, 243);
                    foreach (float c in new[] { 92.5f, 96, 99.5f })
                        Line(-90 - (wide - 44), c, 46.5f, c);
                    // Die Wege der Wagen berühren keine festen Teile, außer Ziele in Gebäuden und Kabinen
                    Call("BuildGoals");
                    var ways = new[] { (System.Array)Get("GoalIn"), (System.Array)Get("GoalOut") };
                    foreach (System.Array way in ways)
                        foreach (int g in new[] { 4, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 25, 26 })
                        {
                            var legs = (System.Array)way.GetValue(g);
                            Vector3? from = null;
                            foreach (object leg in legs)
                            {
                                var to = (Vector3)Of(leg, "to");
                                if (from != null && !(g == 13 && to.z > 243 != from.Value.z > 243))
                                    Line(from.Value.x, from.Value.z, to.x, to.z);
                                from = to;
                            }
                        }
                    Expect(stuck == "", $"01 frei bei Breite {wide}, Hub {deep}:{stuck}");
                }
            Put(cfg, "cityWide", 44f);
            Put(cfg, "hubDeep", 44f);
            Put(cfg, "hubParked", 8f);
            Put(cfg, "cityParade", paraded);

            // Erreichbar vom Hub, der Flughafen nur durch die Schranke
            Set("airOpen", 0f);
            var shut = Flood();
            Set("airOpen", 1f);
            var open = Flood();
            Set("airOpen", 0f);
            bool In(HashSet<(int, int)> set, float a, float c) => set.Contains((Mathf.RoundToInt(a * 2), Mathf.RoundToInt(c * 2)));
            foreach (var (name, a, c) in new[]
            {
                ("Waschstraße", -18f, 24f), ("Brunnen", 11f, 40f), ("Boutique", -25f, 78f), ("Salon", -26f, 111f), ("Spa", 32f, 34f),
                ("Parkturm", -29f, 126f), ("Pflege", -29f, 140f), ("Café", -28f, 150f), ("Autokino", -35f, 185f), ("Villa", 27.5f, 112f),
                ("Garten", 29f, 150f), ("Türsteher", 22f, 185f), ("Hoftor", 0f, 170.5f), ("Arenastraße", -90f, 96f), ("Nische Ost", 46f, 96f),
                ("Villa-Garage", 40.5f, 200f), ("Flughafentor", -22f, 242f),
            })
                Expect(In(shut, a, c), $"01 {name} vom Hub erreichbar");
            int leaks = 0, inside = 0;
            foreach (var (a, c) in shut)
                leaks += a > -100 && c > 489 ? 1 : 0; // links davon liegt die Arena
            foreach (var (a, c) in open)
                inside += a > -100 && c > 489 ? 1 : 0;
            Expect(leaks == 0 && inside > 20000, $"04 Schranke zu: {leaks} Felder im Flughafen erreichbar, offen: {inside}");
            int court = 0;
            foreach (var (a, c) in open)
                court += Mathf.Abs(a) < 32 && c > 346 && c < 478 ? 1 : 0;
            Expect(court == 0, "01 der Hof bleibt bis Plan 09 zu");

            // Mit Tempo und im Sprung gegen den Zaun
            Set("bikeWashed", true);
            int through = 0;
            foreach (var (a, c, turn, jump) in new[]
            {
                (-35f, 234f, 0f, true), (-36f, 236f, 20f, true), (-12f, 236f, -20f, true), (-30f, 260f, 180f, true), (0f, 256f, 180f, true),
                (38f, 300f, 90f, true), (-38f, 300f, -90f, true), (0f, 338f, 0f, true), (42f, 340f, 45f, true), (-35f, 234f, 0f, false), (42f, 250f, 135f, true),
            })
            {
                bool outside = c < 244;
                Place("City", a, c, turn, 12);
                int step = 0;
                float crossed = 999;
                var was = new Vector2(a, c);
                Ride(1, 0, 2.5f, () =>
                {
                    Vector2 now = InCity((Vector3)Get("bikeAt"));
                    if (now.y > 244 != was.y > 244)
                        crossed = now.x;
                    was = now;
                    if (jump && step++ == 20)
                        Set("jump", true);
                });
                Vector2 at = InCity((Vector3)Get("bikeAt"));
                if (Mathf.Abs(crossed + 22) < 4.3f)
                    Debug.Log($"FernHolo: ({a}, {c}) rutscht am Zaun entlang bis vor die Schranke und fährt dort durch ({crossed:0.0})");
                else if (outside ? at.y > 244 : at.y < 244 || at.y > 348 || Mathf.Abs(at.x) > 44)
                {
                    through++;
                    Debug.Log($"FernHolo: durch den Zaun von ({a}, {c}) nach {at}, Linie bei {crossed:0.00}");
                }
            }
            Expect(through == 0, $"04 {through} von 11 Anläufen kommen durch den Zaun");

            // Die Schranke: öffnet rechtzeitig, schließt danach
            foreach (float speed in new[] { 4f, 12f })
            {
                Place("City", -22, 222, 0, speed);
                Set("airOpen", 0f);
                float slowest = 99;
                Ride(1, 0, speed < 5 ? 5 : 3.2f, () =>
                {
                    if (InCity((Vector3)Get("bikeAt")).y is > 236 and < 248)
                        slowest = Mathf.Min(slowest, (float)Get("bikeSpeed"));
                });
                Expect(InCity((Vector3)Get("bikeAt")).y > 246 && slowest > speed * .8f, $"04 Durchfahrt mit {speed} m/s ohne Anprall (mindestens {slowest:0.0} m/s)");
            }
            Place("City", -22, 290, 0, 0);
            Sim(6);
            Expect((float)Get("airOpen") == 0, "04 danach schließt sie wieder");

            // Aufzugschild: Hülle gegen Hof, Türsteher und Schacht
            foreach (float away in new[] { 4.4f, 4.9f, 5.1f })
            {
                Bounds sign = meshes["liftSign"].bounds;
                float mast = 22 - away;
                float left = mast - sign.max.x, right = mast - sign.min.x;
                Expect(left > 16.56f && right < 22.6f && 186.2f - sign.min.z < 190.9f, $"03 Schild von {left:0.00} bis {right:0.00}, Hof bis 16.52, Schacht ab 190.9");
            }
            float low = 99;
            foreach (Vector3 p in meshes["liftSign"].vertices)
                if (p.x < -.3f)
                    low = Mathf.Min(low, p.y);
            Expect(low * .85f > meshes["bouncerCar"].bounds.max.y + .3f, $"03 Tafel ab {low:0.00} m über dem Türsteher ({meshes["bouncerCar"].bounds.max.y:0.00} m)");

            // Wracks schauen zum Türsteher und stehen nicht im Weg
            Place("City", 22, 180, 0, 0);
            Sim(.3f);
            foreach (string id in new[] { "beatCar", "beatVan", "beatLittle" })
                Expect(Drawn(id).Count > 0, "05 gezeichnet: " + id);

            // Bildzeit
            var watch = new Stopwatch();
            foreach (var (name, a, c, turn) in new[] { ("Tor", 0f, 8f, 0f), ("Hub", 0f, 70f, 0f), ("Hub zurück", 0f, 120f, 180f), ("Aufzugstraße", 22f, 150f, 0f), ("Flughafen", -22f, 215f, 0f) })
            {
                Place("City", a, c, turn, 0);
                float sum = 0, most = 0, sim = 0;
                int triangles = 0;
                var heavy = new Dictionary<string, int>();
                for (int i = 0; i < 50; i++)
                {
                    watch.Restart();
                    Call("Sim", 1f / 60);
                    float s = (float)watch.Elapsed.TotalMilliseconds;
                    watch.Restart();
                    Call("DrawScene", 1.6f);
                    float d = (float)watch.Elapsed.TotalMilliseconds;
                    if (i < 10)
                        continue;
                    (sum, sim, most) = (sum + d, sim + s, Mathf.Max(most, d + s));
                }
                foreach (var m in Drawn())
                    if (meshes.TryGetValue(m.id, out Mesh mesh))
                    {
                        triangles += (int)mesh.GetIndexCount(0) / 3;
                        heavy[m.id] = (heavy.TryGetValue(m.id, out int had) ? had : 0) + (int)mesh.GetIndexCount(0) / 3;
                    }
                var top = new List<KeyValuePair<string, int>>(heavy);
                top.Sort((p, q) => q.Value - p.Value);
                Debug.Log($"FernHolo: schwerste in {name}: {string.Join(", ", top.GetRange(0, 14))}");
                Debug.Log($"FernHolo: Bildzeit {name}: Zeichnen {sum / 40:0.00} ms, Simulation {sim / 40:0.00} ms, schlimmstes Bild {most:0.00} ms, {triangles} Dreiecke vor dem Ausblenden");
            }

            // Bilder
            var shots = new List<Color32[]>();
            void Shot(float a, float c, float turn, Vector3 eye, Vector3 at)
            {
                Place("City", a, c, turn, 0);
                Sim(.2f);
                LookFrom(CityAt(eye.x, eye.z, eye.y), CityAt(at.x, at.z, at.y));
                shots.Add(Render());
            }
            void Chase(float a, float c, float turn)
            {
                Place("City", a, c, turn, 0);
                Set("bikeEyeTurn", turn);
                NoLook();
                Sim(.6f);
                shots.Add(Render());
            }
            Shot(0, 60, 0, new Vector3(0, 75, 40), new Vector3(0, 0, 105));
            Chase(0, 52, 0);
            Chase(0, 64, 0);
            Shot(0, 70, 0, new Vector3(0, 16, 62), new Vector3(0, 0, 100));
            Chase(-18, 98, -90);
            Chase(-60, 97, -90);
            Chase(22, 104, 0);
            Chase(22, 160, 0);
            Sheet("hub", shots);
            shots.Clear();
            Chase(22, 181, 0);
            Shot(22, 181, 0, new Vector3(20, 2.6f, 177), new Vector3(20, 2.4f, 187));
            Shot(22, 181, 0, new Vector3(12, 4, 186), new Vector3(19, 3, 187));
            Shot(22, 181, 0, new Vector3(20, 3.2f, 198), new Vector3(18.5f, 3, 186));
            Shot(22, 181, 0, new Vector3(26, 3.2f, 186), new Vector3(33, .8f, 195));
            Shot(22, 181, 0, new Vector3(30.4f, 1.5f, 189.5f), new Vector3(31, .8f, 193.5f));
            Chase(-22, 205, 0);
            Chase(-22, 228, 0);
            Sheet("lift", shots);
            shots.Clear();
            Shot(-22, 238, 0, new Vector3(-17, 4, 232), new Vector3(-23, 1, 246));
            Shot(-22, 200, 0, new Vector3(-60, 45, 215), new Vector3(0, 0, 290));
            Shot(0, 166, 0, new Vector3(0, 5, 150), new Vector3(0, 9, 200));
            Shot(0, 166, 0, new Vector3(0, 60, 130), new Vector3(0, 0, 235));
            Shot(52, 96, 90, new Vector3(28, 5, 96), new Vector3(56, 2, 96));
            Shot(-88, 96, -90, new Vector3(-70, 5, 96), new Vector3(-96, 1, 96));
            Set("onDeck", true);
            Shot(22, 206, 0, new Vector3(20, 15, 200), new Vector3(-10, 0, 270));
            Shot(22, 206, 0, new Vector3(20, 15, 200), new Vector3(10, 0, 100));
            Set("onDeck", false);
            Sheet("airport", shots);

            // Flimmern: Die Kamera rückt um Millimeter, ohne zeitabhängige Teile dürfen nur Kanten kippen
            shots.Clear();
            Put(cfg, "cityParade", 0f);
            Put(cfg, "errandCars", 0f);
            foreach (var (name, eye, to) in new[]
            {
                ("Aussichtsdeck", new Vector3(13, 15.5f, 200), new Vector3(0, 0, 100)), ("Flugzeug", new Vector3(-20, 30, 200), new Vector3(-22, 0, 150)),
                ("Hubschrauber", new Vector3(0, 45, 20), new Vector3(0, 0, 100)), ("Motorrad", new Vector3(0, 3, 60), new Vector3(0, 0, 100)),
            })
            {
                Place("City", 0, 20, 180, 0);
                Sim(.1f);
                float most = 0;
                Color32[] before = null;
                for (int i = 0; i < 5; i++)
                {
                    LookFrom(CityAt(eye.x + .003f * i, eye.z, eye.y), CityAt(to.x + .003f * i, to.z, to.y));
                    Color32[] now = Render();
                    int flips = 0;
                    for (int p = 0; before != null && p < now.Length; p++)
                        flips += Mathf.Abs(now[p].r - before[p].r) + Mathf.Abs(now[p].g - before[p].g) + Mathf.Abs(now[p].b - before[p].b) > 90 ? 1 : 0;
                    most = Mathf.Max(most, 100f * flips / now.Length);
                    before = now;
                }
                shots.Add(before);
                Expect(most < 1, $"kein Flimmern vom {name}: höchstens {most:0.00} % der Bildpunkte kippen je 3 mm");
            }
            Sheet("flimmern", shots);
        });
}
