using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Stadtleben (KI-Plan 06): Orte mit Gästen, Tankwart, Schleuse, Brunnen, Kinder und Fußball.
/// Aufruf über -executeMethod FernHolo.CityPlaces, .Football oder .CityWatch (ohne -quit), Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static object FunGuest(int goal)
    {
        foreach (object e in (System.Collections.IList)Get("errands"))
            if ((int)Of(e, "goal") == goal && (int)Of(e, "phase") == 2)
                return e;
        return null;
    }

    /// <summary>Lässt die Stadt laufen, ohne das Motorrad zu bewegen.</summary>
    static void Town(float seconds, System.Func<bool> until = null)
    {
        var me = InCity((Vector3)Get("bikeAt"));
        for (int i = 0; i < seconds * 30; i++)
        {
            Set("clock", (float)Get("clock") + 1f / 30);
            Call("TickErrands", 1f / 30);
            Call("TickScrapLock", me, 1f / 30);
            Call("TickFootball", 1f / 30);
            Call("TickWell", me, 1f / 30);
            for (int p = 0; p < (int)Prop("ParadeCount"); p++)
                Call("DriveParade", p, -100f, 100f, 1f / 30);
            if (until != null && until())
                return;
        }
    }

    public static void CityPlaces() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            var meshes = (Dictionary<string, Mesh>)Get("meshes");
            foreach (string id in new[]
            {
                "ladyBelle#0", "ladyMini~#3", "kidBug#0", "kidVan~#5", "kidRace#1", "hostCar", "hostArm", "hostCloth", "carLash", "carEye~", "carLid~", "erLuxLid~", "hatSun", "hatBow",
                "pumpNozzle", "pumpHose", "luxStation", "photoStand", "photoCam", "viewDeck", "viewScope", "espBar", "espTray", "hatShop", "kidRide", "kidRideTop", "ballField", "ballGoal",
                "playBall", "ballBoard", "lockHouse", "lockBelt", "lockLeaf", "lockPiston", "lockCrate", "lockWreckA", "lockWreckB", "wreckEye", "wreckLid", "fuelWell", "fuelPool", "fuelArc", "fuelSpurt",
                "fuelDrop", "fuelRing", "fuelPuddle",
            })
                Expect(meshes.ContainsKey(id), "Modell " + id);
            foreach (string id in new[] { "ballKick", "ballWhistle", "ballCheer", "fuelGlug", "clothRub", "pumpBell", "cameraClick", "carWhine", "carChat", "siren" })
                Expect(((Dictionary<string, AudioClip>)Get("clips")).ContainsKey(id), "Klang " + id);

            // Neue Orte sind fest und vom Hub aus erreichbar
            foreach (var (name, a, c) in new[] { ("Espressobar", -38f, 19.5f), ("Hüte", -38f, 36f), ("Aussicht", 34f, 175f), ("Karussell", 38f, 135f), ("Fußballplatz", -36.6f, 221f), ("Schleuse", 52f, 96f), ("Zapfinsel", 34.7f, 64.5f) })
                Expect(!FreeSpot(a, c), "fest: " + name);
            var open = Flood();
            foreach (var (name, a, c) in new[] { ("Säule 1", 31.6f, 64.5f), ("Säule 2", 37.8f, 64.5f), ("Foto", 35.5f, 79.5f), ("Espressobar", -30.5f, 19.5f), ("Karussell", 30.6f, 136f), ("Fußballplatz", -28.7f, 220f), ("Schleuse", 46f, 96f), ("Brunnen", 11f, 40f) })
                Expect(open.Contains((Mathf.RoundToInt(a * 2), Mathf.RoundToInt(c * 2))), "erreichbar: " + name);

            var shots = new List<Color32[]>();
            void Shot(Vector3 eye, Vector3 at, string name = null)
            {
                LookFrom(CityAt(eye.x, eye.z, eye.y), CityAt(at.x, at.z, at.y));
                shots.Add(Render(name));
            }
            object Send(int goal)
            {
                Call("ResetErrands");
                Call("ForceGoal", goal);
                Town(70, () => FunGuest(goal) != null);
                object guest = FunGuest(goal);
                Expect(guest != null, $"Ziel {goal} erreicht");
                return guest;
            }

            // Tankstelle: Gruß, Zapfen, Polieren, Abschied
            Place("City", 0, 30, 0, 0);
            var steps = new HashSet<int>();
            foreach (int goal in new[] { 19, 20 })
            {
                steps.Clear();
                object guest = Send(goal);
                float took = 0;
                int seen = -1;
                Town(40, () =>
                {
                    took += 1f / 30;
                    int step = (int)Get("hostStep");
                    if ((float)Get("hostClock") > .5f)
                        steps.Add(step);
                    if (step != seen && (float)Get("hostClock") > .8f)
                    {
                        seen = step;
                        if (goal == 19)
                            Shot(step == 2 ? new Vector3(30.2f, 2.6f, 59.5f) : new Vector3(29, 2.4f, 71), new Vector3(33, 1, 64.8f), "fuel_" + step);
                        else if (step == 2)
                            Shot(new Vector3(40, 2.4f, 59.5f), new Vector3(36.3f, 1, 64.5f));
                    }
                    return guest == null || (int)Of(guest, "phase") != 2;
                });
                Expect(steps.Count >= 4, $"07 Säule {goal - 18}: {steps.Count} Schritte in {took:0.0} s");
                Expect(took < 30, "07 danach fährt der Wagen weiter");
            }
            Shot(new Vector3(20, 6, 50), new Vector3(35, 2, 65), "fuel_far");
            // Das schmutzige Motorrad
            Set("bikeWashed", false);
            Call("ResetErrands");
            Place("City", 31.6f, 64, 0, 0);
            Set("hostSay", 0f);
            Sim(1.2f);
            Expect((float)Get("hostShoo") > 0, "07 der Tankwart scheucht das schmutzige Motorrad weg");
            Shot(new Vector3(30.5f, 2.2f, 72), new Vector3(34, 1, 67.5f), "fuel_shoo");
            Shot(new Vector3(30.6f, 1.9f, 64.5f), new Vector3(34.4f, 1.1f, 68.5f), "fuel_shoo2");
            Sim(6);
            Expect((int)Get("hostStep") == 0, "07 bedient wird es nicht");
            Place("City", 0, 30, 0, 0);

            // Andere Orte
            foreach (var (goal, eye, at, wait) in new[]
            {
                (21, new Vector3(-26, 2.6f, 14.5f), new Vector3(-32, 1.4f, 19.5f), 3.5f), (22, new Vector3(-24, 3, 31), new Vector3(-32, 1.8f, 36), 4.6f), (23, new Vector3(36.5f, 3.4f, 91), new Vector3(35.5f, 1.2f, 79), 3.24f),
                (24, new Vector3(25, 5, 160), new Vector3(34, 2, 174), 2f), (25, new Vector3(22, 4, 129), new Vector3(36, 1.8f, 135.5f), 7f), (26, new Vector3(-20, 5, 211), new Vector3(-34, .5f, 221), 4f),
            })
            {
                object guest = Send(goal);
                Town(wait);
                Shot(eye, at, "goal_" + goal);
                if (goal == 22)
                {
                    Town(4);
                    Expect((int)Of(guest, "hat") > 0, "01 der Wagen trägt den neuen Hut");
                    Vector3 car = (Vector3)Of(guest, "at");
                    Shot(new Vector3(car.x + 4, 2, car.z - 4), new Vector3(car.x, 1, car.z), "hat");
                }
            }
            // Familie am Karussell
            Call("ResetErrands");
            var errands = (System.Collections.IList)Get("errands");
            object mother = null;
            foreach (object e in errands)
                mother ??= Of(e, "kid") != null ? e : null;
            Expect(mother != null, "04 es gibt Mütter mit Kind");
            Put(mother, "goal", 25);
            Put(mother, "phase", 0);
            Put(mother, "round", (float)Call("GoalTurnOff", 25) - 6);
            {
                object lane = Call("Lane", (float)Of(mother, "round"));
                Put(mother, "at", (Vector3)lane.GetType().GetField("Item1").GetValue(lane));
                Put(mother, "turn", (float)lane.GetType().GetField("Item2").GetValue(lane));
            }
            Town(4);
            {
                var car = (Vector3)Of(mother, "at");
                Shot(new Vector3(car.x - 5, 3, car.z + 5), new Vector3(car.x, .6f, car.z - 1.5f), "family");
            }
            Town(70, () => (int)Of(mother, "phase") == 2 && (float)Of(mother, "stayed") > 5);
            var kid = (Vector3)Of(mother, "kidAt");
            Expect(kid.y > .3f && Vector2.Distance(new Vector2(kid.x, kid.z), new Vector2(37.9f, 135)) < 3.4f, $"04 das Kind fährt Karussell ({kid})");
            Shot(new Vector3(28, 2.6f, 131), new Vector3(36, 1, 135.5f), "ride");

            // Damen, Kinder nah und fern
            shots.Clear();
            LookFrom(CityAt(0, 40, 3), CityAt(0, 50, 1));
            foreach (var (name, front) in new[] { ("lady_front", 1f), ("lady_back", -1f) })
            {
                shots.Add(Parked(new[] { "ladyBelle#0", "ladyMini#1", "ladyBelle#2", "ladyMini#3", "kidBug#0", "kidVan#4", "kidRace#2", "hostCar" }, front, name));
            }

            // Brunnen
            Place("City", 9, 30, 0, 0);
            Town(2);
            Shot(new Vector3(9, 3.4f, 31), new Vector3(18, 1.8f, 40), "well");
            Shot(new Vector3(18.5f, 2.2f, 32.5f), new Vector3(18, 1.6f, 40), "well_near");
            Put(cfg, "wellHigh", 2.4f);
            Put(cfg, "wellRed", .5f);
            Put(cfg, "wellBlue", 1.3f);
            Shot(new Vector3(9, 3.4f, 31), new Vector3(18, 1.8f, 40), "well_tuned");
            Put(cfg, "wellHigh", 1.5f);
            Put(cfg, "wellRed", 1f);
            Put(cfg, "wellBlue", 1f);

            // Flimmern: Die Kamera rückt um Millimeter, die Uhr steht
            foreach (var (name, eye, to) in new[]
            {
                ("Brunnen", new Vector3(5, 4, 20), new Vector3(18, 0, 40)), ("Tankstelle und Foto", new Vector3(4, 4, 40), new Vector3(35, 1, 72)), ("Läden", new Vector3(-6, 4, 50), new Vector3(-36, 1, 24)),
                ("Karussell und Aussicht", new Vector3(8, 6, 112), new Vector3(36, 1, 150)), ("Fußball", new Vector3(-20, 6, 190), new Vector3(-36, 0, 222)), ("Schleuse", new Vector3(10, 4, 96), new Vector3(52, 2, 96)),
            })
            {
                float most = 0;
                Color32[] before = null;
                for (int i = 0; i < 4; i++)
                {
                    LookFrom(CityAt(eye.x + .003f * i, eye.z, eye.y), CityAt(to.x + .003f * i, to.z, to.y));
                    Color32[] now = Render(i == 0 ? "flicker_" + name.Split(' ')[0].Replace("ä", "ae").Replace("ß", "ss") : null);
                    int flips = 0;
                    for (int p = 0; before != null && p < now.Length; p++)
                        flips += Mathf.Abs(now[p].r - before[p].r) + Mathf.Abs(now[p].g - before[p].g) + Mathf.Abs(now[p].b - before[p].b) > 90 ? 1 : 0;
                    most = Mathf.Max(most, 100f * flips / now.Length);
                    before = now;
                }
                Expect(most < 1, $"kein Flimmern {name}: höchstens {most:0.00} % der Bildpunkte kippen je 3 mm");
            }

            // Schleuse: fünf Minuten ohne Lücke und ohne Überlappung
            Place("City", 46, 95, 90, 0);
            var crates = (List<Vector2>)Get("beltCrates");
            Call("ResetLock");
            float tight = 99, empty = 0;
            int pumped = (int)Get("lockNumber");
            Town(300, () =>
            {
                for (int i = 1; i < crates.Count; i++)
                    for (int j = 0; j < i; j++)
                        tight = Mathf.Min(tight, Mathf.Abs(crates[i].x - crates[j].x));
                // Der Container beim Schieben gegen den davor
                float push = (float)Prop("LockPush");
                if (push > 0 && push < 1 && 3.5f - 5 * Mathf.SmoothStep(0, 1, push) < .7f)
                    foreach (Vector2 crate in crates)
                        tight = Mathf.Min(tight, Mathf.Abs(4.6f - crate.x));
                empty = crates.Count == 0 ? empty + 1f / 30 : 0;
                return false;
            });
            pumped = (int)Get("lockNumber") - pumped;
            Expect(pumped > 38 && tight >= 2.5f && empty == 0, $"05 {pumped} Container in 5 Minuten, engster Abstand {tight:0.00} m");
            Shot(new Vector3(45, 2.4f, 94), new Vector3(51, 1.6f, 97), "lock");
            Shot(new Vector3(47.2f, 2.3f, 97.5f), new Vector3(50, 1.7f, 96), "lock_near");
            Set("lockClock", (float)Prop("LockBeat") * .58f);
            Shot(new Vector3(46.5f, 2.6f, 99), new Vector3(53, 1.8f, 100.6f), "lock_push");
            Shot(new Vector3(24, 5, 96), new Vector3(54, 3, 96), "lock_far");
            Place("City", 46, 97, 90, 0);
            Set("lockCall", 0f);
            Set("feedbackTimer", 0f);
            Sim(.2f);
            Expect((float)Get("lockCryUntil") > (float)Get("clock"), "05 ein Wrack ruft");
            NoLook();
            Set("bikeEyeTurn", 90f);
            Sim(.6f);
            shots.Add(Render("lock_bike"));
        });

    /// <summary>Stellt Wagen nebeneinander und zeigt sie von vorn oder hinten.</summary>
    static Color32[] Parked(string[] models, float front, string name)
    {
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        LookFrom(CityAt(0, 46, 3.2f), CityAt(0, 56, .6f));
        camera.targetTexture = screen;
        camera.aspect = size.x / (float)size.y;
        Place("City", 0, 20, 0, 0);
        Call("DrawScene", camera.aspect);
        for (int i = 0; i < models.Length; i++)
        {
            bool small = i >= 4;
            Vector3 at = CityAt(small ? -3.6f + 2.3f * (i - 4) : -4.6f + 3.1f * i, small ? 52 : 56.5f, .01f);
            Call("DrawLiveCar", models[i], at, front > 0 ? 200f : 20f, 1f, 700 + i, CityAt(0, front > 0 ? 46 : 70, 1.5f), 0f, 0f, 0f, 0f, 1f, false, 0f);
        }
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Target, name + ".png"), image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        return image.GetPixels32();
    }

    public static void Football() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            Place("City", 0, 30, 0, 0);
            foreach (float field in new[] { 1f, .7f })
            {
                Put(cfg, "matchSize", field);
                Call("ResetMatch");
                var kids = (System.Collections.IList)Get("kickers");
                var last = new Vector2[kids.Count];
                var still = new float[kids.Count];
                float longest = 0, outside = 0, resting = 0, mostRest = 0, tight = 99, play = 0;
                int goals = (int)Get("matchTotal"), kicks = (int)Get("matchKicks"), sets = 0, state = -1;
                string who = "";
                float halfX = 5.05f * field, halfZ = 14.2f * field;
                for (int i = 0; i < 300 * 90; i++)
                {
                    Set("clock", (float)Get("clock") + 1f / 90);
                    Call("TickFootball", 1f / 90);
                    var ball = (Vector3)Get("matchBallAt");
                    outside = Mathf.Max(outside, Mathf.Max(Mathf.Abs(ball.x) - halfX, Mathf.Abs(ball.z) - Mathf.Max(halfZ, 13.6f * field + .56f)));
                    int now = (int)Get("matchState");
                    sets += now == 2 && state != 2 ? 1 : 0;
                    state = now;
                    play += now == 0 ? 1f / 90 : 0;
                    resting = now == 0 && ((Vector3)Get("matchBallWay")).magnitude < .3f ? resting + 1f / 90 : 0;
                    mostRest = Mathf.Max(mostRest, resting);
                    for (int k = 0; k < kids.Count; k++)
                    {
                        var at = (Vector2)Of(kids[k], "at");
                        still[k] = now == 0 && (at - last[k]).sqrMagnitude < 4e-6f ? still[k] + 1f / 90 : 0;
                        if (still[k] > longest)
                            (longest, who) = (still[k], $"Kind {k} bei {at}");
                        last[k] = at;
                        for (int j = 0; j < k; j++)
                            tight = Mathf.Min(tight, (at - (Vector2)Of(kids[j], "at")).magnitude);
                    }
                }
                goals = (int)Get("matchTotal") - goals;
                kicks = (int)Get("matchKicks") - kicks;
                int reds = 0;
                Debug.Log($"FernHolo: Feld {field}: {goals} Tore, {kicks} Schüsse, {sets} Anstöße, {play:0} s Spiel, engster Abstand {tight:0.00} m, Ball lag {mostRest:0.0} s {reds}");
                Expect(goals >= 3 && goals <= 40, $"03 {goals} Tore in 5 Minuten (Feld {field})");
                Expect(outside <= .01f, $"03 der Ball bleibt im Feld ({outside:0.00} m)");
                Expect(longest < 10 && mostRest < 8, $"03 niemand steht länger als {longest:0.0} s ({who}), der Ball liegt höchstens {mostRest:0.0} s");
                Expect(tight > 1.2f, $"03 die Kinder fahren nicht ineinander ({tight:0.00} m)");
            }
            Put(cfg, "matchSize", 1f);
            Call("ResetMatch");
            var shots = new List<Color32[]>();
            void Shot(Vector3 eye, Vector3 at)
            {
                LookFrom(CityAt(eye.x, eye.z, eye.y), CityAt(at.x, at.z, at.y));
                shots.Add(Render());
            }
            Town(.1f);
            Shot(new Vector3(-22, 7, 212), new Vector3(-36, 0, 221));
            for (int i = 0; i < 5; i++)
            {
                Town(1.1f);
                Shot(new Vector3(-27, 4, 216 + 2 * i), new Vector3(-37, .3f, 221));
            }
            Town(1, () => (int)Get("matchState") == 0);
            Call("GoalScored", 0);
            Town(.9f);
            Shot(new Vector3(-27, 4, 219), new Vector3(-37, .3f, 221));
            Town(.4f);
            Shot(new Vector3(-28, 3, 228), new Vector3(-38, 1, 219));
            Sheet("football", shots);
        });

    /// <summary>Fünf Minuten am Hub: Niemand kreist ohne Halt, kein fremdes Motorrad, Dreiecke und Bildzeit.</summary>
    public static void CityWatch() =>
        Play(() =>
        {
            HubStart();
            Place("City", 0, 84, 0, 0);
            Place("City", 9.5f, 104, -20, 0);
            var errands = (System.Collections.IList)Get("errands");
            int n = errands.Count, again = 0, stops = 0;
            var goal = new int[n];
            var phase = new int[n];
            var recent = new List<int>[n];
            float lap = 0, paradeStill = 0;
            for (int i = 0; i < n; i++)
                recent[i] = new List<int>();
            for (int i = 0; i < 300 * 30; i++)
            {
                Town(.02f);
                for (int k = 0; k < n; k++)
                {
                    lap = Mathf.Max(lap, (float)Of(errands[k], "driven"));
                    int now = (int)Of(errands[k], "phase");
                    if (now == 2 && phase[k] != 2)
                    {
                        int g = (int)Of(errands[k], "goal");
                        stops++;
                        again += recent[k].Contains(g) ? 1 : 0;
                        recent[k].Add(g);
                        if (recent[k].Count > 3)
                            recent[k].RemoveAt(0);
                    }
                    phase[k] = now;
                }
                paradeStill += ((float[])Get("shuttleWait"))[0] > 0 ? 1f / 30 : 0;
            }
            Expect(lap < 312, $"01 längste Fahrt auf der Allee ohne Halt {lap:0} m, eine Runde hat 312 m");
            Expect(again == 0 && stops > 40, $"01 {stops} Halte, {again} mal eines der letzten drei Ziele");
            Expect(paradeStill > 40, $"01 die Limousine steht {paradeStill:0} von 300 s an Haltestellen");

            // Kein Motorrad außer dem eigenen
            var odd = new HashSet<string>();
            var watch = new Stopwatch();
            var meshes = (Dictionary<string, Mesh>)Get("meshes");
            foreach (var (name, a, c, turn) in new[]
            {
                ("Tor", 0f, 8f, 0f), ("Brunnen", 5f, 30f, 20f), ("Tankstelle", 24f, 58f, 50f), ("Hub", 0f, 70f, 0f), ("Hub zurück", 0f, 120f, 180f), ("Schleuse", 40f, 96f, 90f),
                ("Aufzugstraße", 22f, 130f, 0f), ("Fußball", -22f, 205f, -20f),
            })
            {
                Place("City", a, c, turn, 0);
                NoLook();
                Set("bikeEyeTurn", turn);
                Sim(.5f);
                float draw = 0, most = 0, sim = 0;
                for (int i = -10; i < 40; i++)
                {
                    if (i == 0) // die ersten Bilder übersetzt der Editor noch
                        draw = most = sim = 0;
                    watch.Restart();
                    Call("Sim", 1f / 60);
                    sim += (float)watch.Elapsed.TotalMilliseconds;
                    watch.Restart();
                    Call("DrawScene", 1.6f);
                    float d = (float)watch.Elapsed.TotalMilliseconds;
                    (draw, most) = (draw + d, Mathf.Max(most, d));
                }
                int triangles = 0, calls = 0;
                var heavy = new Dictionary<string, int>();
                foreach (var m in Drawn())
                {
                    calls++;
                    if (m.id.StartsWith("motorBike") || m.id.StartsWith("rideToy"))
                        odd.Add(m.id);
                    if (!meshes.TryGetValue(m.id, out Mesh mesh))
                        continue;
                    int count = (int)mesh.GetIndexCount(0) / 3;
                    triangles += count;
                    heavy[m.id] = (heavy.TryGetValue(m.id, out int had) ? had : 0) + count;
                }
                var top = new List<KeyValuePair<string, int>>(heavy);
                top.Sort((p, q) => q.Value - p.Value);
                Debug.Log($"FernHolo: Bildzeit {name}: Zeichnen {draw / 40:0.00} ms (höchstens {most:0.00}), Simulation {sim / 40:0.00} ms, {triangles} Dreiecke vor dem Ausblenden, {calls} Teile. Schwerste: {string.Join(", ", top.GetRange(0, 9))}");
                Expect((draw + sim) / 40 < 8, $"60 Bilder/s: CPU-Zeit {name} {(draw + sim) / 40:0.0} ms");
            }
            Expect(odd.Count == 0, $"02 kein fremdes Motorrad gezeichnet{string.Join(", ", odd)}");
        });
}
