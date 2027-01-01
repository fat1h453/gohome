using UnityEngine;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

/// <summary>
/// Misst die Bildzeiten beim Durchfahren der Schranke, erstes und zweites Mal. Aufruf über -executeMethod FernHolo.GateTime
/// (ohne -quit).
/// </summary>
public static partial class FernHolo
{
    public static void GateTime() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            object cfg = Get("cfg");
            float gate = (float)Of(cfg, "gateSpeed");
            var watch = new Stopwatch();
            for (int pass = 1; pass <= 3; pass++)
            {
                Set("barrierBroken", false);
                Set("barrierClock", -1f);
                Place("City", 0, -14, 0, gate + 3);
                Set("throttle", 1f);
                // Bilder vor der Fahrt, damit nur die Schranke neu ist
                for (int i = 0; i < 5; i++)
                    Call("DrawScene", 1.6f);
                float worstSim = 0,
                    worstDraw = 0,
                    sumDraw = 0;
                int frames = 90,
                    brokeAt = -1;
                string worst = "";
                for (int i = 0; i < frames; i++)
                {
                    Set("throttle", 1f);
                    watch.Restart();
                    Call("Sim", 1f / 60);
                    float sim = (float)watch.Elapsed.TotalMilliseconds;
                    watch.Restart();
                    Call("DrawScene", 1.6f);
                    float draw = (float)watch.Elapsed.TotalMilliseconds;
                    if (brokeAt < 0 && (bool)Get("barrierBroken"))
                        brokeAt = i;
                    sumDraw += draw;
                    if (sim > worstSim)
                        (worstSim, worst) = (sim, "Bild " + i);
                    if (draw > worstDraw)
                        worstDraw = draw;
                    if (brokeAt >= 0 && i - brokeAt < 3)
                        Debug.Log($"FernGate: Durchgang {pass}, Bild {i - brokeAt} nach dem Bruch: Sim {sim:0.00} ms, Zeichnen {draw:0.00} ms");
                }
                Debug.Log($"FernGate: Durchgang {pass}: Bruch in Bild {brokeAt}, schlimmste Sim {worstSim:0.00} ms ({worst}), schlimmstes Zeichnen {worstDraw:0.00} ms, Mittel {sumDraw / frames:0.00} ms");
            }
        });

    /// <summary>Bilder der Fotostände, Spiegel und der Zeppelin-Werbung nach FERN_OUT (KI-Plan 02).</summary>
    public static void Pictures() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            float cityZ = (float)Prop("CityZ"),
                spotX = (float)Of(cfg, "bikeSpotX"),
                scale = (float)Prop("CityScale");
            Vector3 origin = (Vector3)Prop("CarFloor") + new Vector3(spotX, 0, cityZ);
            var shots = new System.Collections.Generic.List<Color32[]>();
            void View(Vector3 eye, Vector3 at)
            {
                Place("City", at.x / scale * .6f, at.z / scale, 0, 0);
                LookFrom(origin + eye * scale, origin + at * scale);
                shots.Add(Render());
            }
            View(new Vector3(-24, 2.2f, 58), new Vector3(-33.6f, 1.6f, 56.5f));
            Sim(6);
            View(new Vector3(-24, 2.2f, 58), new Vector3(-33.6f, 1.6f, 56.5f));
            View(new Vector3(25, 2.2f, 65), new Vector3(33.6f, 1.6f, 66.5f));
            // Spiegel, während die Wagen unterwegs sind
            for (int i = 0; i < 6; i++)
            {
                Sim(7);
                View(new Vector3(5, 2.6f, 50), new Vector3(13.8f, 1.2f, 54));
            }
            Sheet("pictures", shots);
        });
}


public static partial class FernHolo
{
    /// <summary>Blicke und Mimik beim Fahren (KI-Plan 03): Prüfungen und Bilder der drei Sauberkeitsstufen nach FERN_OUT.</summary>
    public static void Gaze() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            float cityZ = (float)Prop("CityZ"),
                spotX = (float)Of(cfg, "bikeSpotX"),
                scale = (float)Prop("CityScale");
            var shots = new System.Collections.Generic.List<Color32[]>();
            Vector3 origin = (Vector3)Prop("CarFloor") + new Vector3(spotX, 0, cityZ);
            void Close()
            {
                var at = (Vector3)Prop("CarFloor") + (Vector3)Get("bikeAt");
                LookFrom(at + new Vector3(-1.6f, 2.3f, 3.6f), at + new Vector3(0, 1.4f, 0));
                shots.Add(Render());
            }
            // Drei Sauberkeitsstufen
            Place("City", 0, 20, 0, 0);
            foreach (int stage in new[] { 0, 1, 2 })
            {
                Set("bikeWashed", stage == 2);
                Set("bikePride", stage == 0 ? 0f : stage == 1 ? (float)Of(cfg, "prideCheer") : 1f);
                if (stage == 0)
                    Put(cfg, "prideCheer", 0f);
                else
                    Put(cfg, "prideCheer", .45f);
                Sim(.5f);
                Close();
            }
            Set("bikeWashed", false);
            // Blick per Stick, danach Rückkehr
            Call("GazeInput", .6f);
            Sim(.6f);
            Expect((float)Get("rideGaze") > 30, $"03 Blick folgt dem Stick ({(float)Get("rideGaze"):0} Grad)");
            Close();
            Call("GazeInput", -1.4f);
            Sim(.6f);
            Expect((float)Get("rideGaze") < -30, $"03 Blick folgt nach links ({(float)Get("rideGaze"):0} Grad)");
            Close();
            Sim(4);
            Expect(Mathf.Abs((float)Get("rideGaze")) < 2, $"03 Blick kehrt zurück ({(float)Get("rideGaze"):0} Grad)");
            // Jeder Spiegel aus beiden Richtungen
            for (int i = 0; i < 6; i++)
                foreach (float turn in new[] { 0f, 180f })
                {
                    var spot = (Vector3)Call("MirrorWorld", i, Vector3.zero);
                    float c = spot.z / scale - cityZ / scale;
                    Place("City", spot.x / scale > 0 ? 6 : -6, spot.z - cityZ - (turn == 0 ? 5 : -5), turn, 0);
                    Sim(1.2f);
                    float bearing = (float)Call("MirrorBearing", i),
                        gaze = (float)Get("rideGaze");
                    if (Mathf.Abs(bearing) <= (float)Of(cfg, "gazeHead") + 25)
                        Expect((int)Get("rideMirror") == i && Mathf.Abs(gaze - Mathf.Clamp(bearing, -70, 70)) < 6, $"03 Spiegel {i} bei Kurs {turn:0}: Blick {gaze:0}, Spiegel {bearing:0}");
                    if (i == 0 && turn == 0)
                        Close();
                }
            // Zehn Minuten Fahren: Nach jeder Pause steht kein Blick zur Seite
            int stuck = 0;
            var random = new System.Random(3);
            for (int k = 0; k < 200; k++)
            {
                Place("City", random.Next(-8, 8), random.Next(-40, 160), random.Next(0, 360), random.Next(0, 10));
                Call("GazeInput", (float)(random.NextDouble() - .5));
                Sim(1);
                Place("City", 0, 20, 0, 0);
                Sim(3);
                if ((int)Get("rideMirror") < 0 && Mathf.Abs((float)Get("rideGaze")) > 2)
                    stuck++;
            }
            Expect(stuck == 0, $"03 kein eingefrorener Blick ({stuck})");
            Sheet("gaze", shots);
        });
}

public static partial class FernHolo
{
    /// <summary>Fahren (KI-Plan 04): Kamera, Wackeln, Räder nach dem Sprung, Fahrzeuge am Boden, Bilder beim Rückwärtsrollen.</summary>
    public static void Drive() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            var shots = new System.Collections.Generic.List<Color32[]>();
            // Stick nach oben (dy < 0 wie zu Fuß) senkt den Blick nicht anders als zu Fuß
            Place("City", 0, 20, 0, 0);
            Put(cfg, "bikeLookFree", 1f);
            float Height(float dy)
            {
                Set("lookTurn", 0f);
                Set("lookLift", 0f);
                Set("invertDrive", false);
                Call("LookFromBike", 0f, dy);
                return (float)Get("lookLift");
            }
            Expect(Height(.2f) > 0 && Height(-.2f) < 0, "04 Blick hoch und runter folgt dem Eingang");
            // Wackeln: im Stand ruhig, in Fahrt und bei Defekt nicht
            float Spread(float speed, float wobble)
            {
                float low = 99,
                    high = -99;
                for (int i = 0; i < 40; i++)
                {
                    Place("City", 0, 20, 0, speed);
                    Set("bikeWobble", wobble);
                    Set("clock", 10 + i * .013f);
                    Set("lookTurn", 0f);
                    Set("lookLift", 0f);
                    Call("BikeCamera");
                    float y = (float)Get("cy") - ((Vector3)Get("bikeAt")).y;
                    (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y));
                }
                return high - low;
            }
            float still = Spread(0, 0),
                fast = Spread(14, 0),
                broken = Spread(0, 1);
            Expect(still < .001f && fast > .01f && broken > fast, $"04 Wackeln: Stand {still:0.000}, Fahrt {fast:0.000}, Defekt {broken:0.000} m");
            Set("mild", true);
            Expect(Spread(14, 1) < .001f, "04 reduzierte Bewegung ohne Wackeln");
            Set("mild", false);
            Set("bikeWobble", 0f);
            // Räder: Beim stärksten Einfedern und Nicken taucht keins unter den Boden
            float size = (float)Of(cfg, "vehicleScale");
            Set("bikeAir", false);
            foreach (float dip in new[] { -8f, 0, 8 })
                foreach (float sag in new[] { 0f, .1f, .22f })
                    foreach (float z in new[] { .8f, -.8f })
                    {
                        Set("bikeDip", dip);
                        Set("bikeSag", sag);
                        float bottom = -sag + z * size * Mathf.Sin(dip * Mathf.Deg2Rad) + (float)Call("WheelLift", z) * size;
                        if (bottom < -.001f)
                            Expect(false, $"04 Rad unter dem Boden: {bottom:0.000} bei Nicken {dip}, Federweg {sag}, Achse {z}");
                    }
            Expect(true, "04 Räder bleiben über dem Boden");
            Set("bikeDip", 0f);
            Set("bikeSag", 0f);
            // Rückwärts rollen, von vier Seiten
            Place("City", 0, 20, 0, 0);
            Ride(-1, 0, 3);
            Expect((float)Get("bikeSpeed") < -.05f || (bool)Get("bikePushing"), "04 schiebt rückwärts");
            var at = (Vector3)Prop("CarFloor") + (Vector3)Get("bikeAt");
            foreach (var eye in new[] { new Vector3(-3.4f, 1.6f, 0), new Vector3(3.4f, 1.6f, 0), new Vector3(-2, 2.4f, 2.8f), new Vector3(1.5f, 2.6f, -3) })
            {
                LookFrom(at + eye, at + new Vector3(0, 1, 0));
                shots.Add(Render());
            }
            Sheet("drive", shots);
        });
}
