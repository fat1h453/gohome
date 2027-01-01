using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Sitzen und Neigen auf dem Motorrad aus dem laufenden Spiel: gleiche Schleife wie Update mit 60 Bildern je Sekunde und
/// Zwischenständen. Gemessen wird im System des Motorrads, wie weit Hüfte, Füße und Hände von ihrem Platz abweichen.
/// Aufruf über -executeMethod FernHolo.Lean, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    /// <summary>Gemessene Punkte im System des Motorrads (m), je links und rechts.</summary>
    class SeatProbe
    {
        public Matrix4x4 bike,
            torso; // Oberkörper des Fahrers
        public readonly List<Vector3> hips = new List<Vector3>(),
            feet = new List<Vector3>(),
            hands = new List<Vector3>(),
            mateHips = new List<Vector3>(),
            mateHands = new List<Vector3>(),
            mateFeet = new List<Vector3>();

        public void Take(string id, Matrix4x4 m)
        {
            if (id == "bikeBody")
                bike = m;
            else if (id.StartsWith("jacket"))
                torso = m;
            else if (id.StartsWith("newthigh"))
                hips.Add(m.GetColumn(3));
            else if (id.StartsWith("newfoot"))
                feet.Add(m.GetColumn(3));
            else if (id.StartsWith("newfore"))
                hands.Add(m.MultiplyPoint3x4(new Vector3(0, -.31f, 0)));
            else if (id == "thigh2")
                mateHips.Add(m.GetColumn(3));
            else if (id == "shin2")
                mateFeet.Add(m.MultiplyPoint3x4(new Vector3(0, -.45f, 0)));
            else if (id == "fore2")
                mateHands.Add(m.MultiplyPoint3x4(new Vector3(0, -.285f, 0)));
        }

        /// <summary>Flosse des Inuit im System des Oberkörpers, an dem sie sich hält.</summary>
        public Vector3 Held(int i) => i < mateHands.Count ? torso.inverse.MultiplyPoint3x4(mateHands[i]) : new Vector3(9, 9, 9);

        public Vector3 In(List<Vector3> list, int i) => i < list.Count ? bike.inverse.MultiplyPoint3x4(list[i]) : new Vector3(9, 9, 9);
    }

    static SeatProbe Probe()
    {
        var found = new SeatProbe();
        Action<string, Matrix4x4> take = found.Take;
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, take);
        Flush();
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        return found;
    }

    /// <summary>Ein Bild wie in Update: Eingabe, Schritte, Zwischenstand.</summary>
    static void LiveFrame(float steer, float gas, float frame = 1f / 60, float dx = 0, float dy = 0)
    {
        Call("HideBetween");
        Call("InputFrame", steer, gas, dx, dy, false, false, false, false, false, false, false);
        Set("life", 100f);
        Call("Tick", frame);
        Call("ShowBetween", (float)Get("accum") * 90);
    }

    static void BikeView(Vector3 from, float high = .95f)
    {
        Vector3 at = (Vector3)Prop("CarFloor") + Bike3;
        Quaternion turn = Quaternion.Euler(0, (float)Prop("BikeYaw"), 0);
        LookFrom(at + turn * from, at + Vector3.up * high);
    }

    static readonly Vector3 FromBehind = new Vector3(0, 1.7f, -3.4f),
        FromSide = new Vector3(3.4f, 1.3f, 0),
        FromLeft = new Vector3(-3.4f, 1.3f, 0);

    static string Cm(Vector3 v) => $"({v.x * 100:0.0} {v.y * 100:0.0} {v.z * 100:0.0})";

    /// <summary>
    /// Fährt eine Folge und misst. shots: so viele Zeitpunkte als Bild, je von hinten und von der Seite. Liefert die
    /// größten Abweichungen von home (Hüfte, Hände, Füße, Inuit) in m.
    /// </summary>
    static float[] LiveRun(string name, float seconds, Func<float, Vector2> input, SeatProbe home, int shots, bool pegs = true)
    {
        var pictures = new List<Color32[]>();
        int frames = Mathf.RoundToInt(seconds * 60),
            every = Mathf.Max(1, frames / Mathf.Max(1, shots));
        var worst = new float[6];
        float left = 0, right = 0;
        for (int i = 0; i < frames; i++)
        {
            Vector2 want = input(i / 60f);
            LiveFrame(want.x, want.y);
            BikeView(FromBehind);
            SeatProbe now = Probe();
            left = Mathf.Min(left, (float)Get("bikeLean"));
            right = Mathf.Max(right, (float)Get("bikeLean"));
            var steer = (Matrix4x4)Prop("SteerTurn");
            object cfg = Get("cfg");
            for (int s = 0; s < 2; s++)
            {
                int side = s * 2 - 1;
                Vector3 grip = steer.MultiplyPoint3x4(new Vector3(side * F(cfg, "rideGripWide"), F(cfg, "rideGripHigh"), F(cfg, "rideGripFront"))),
                    peg = new Vector3(side * .36f, F(cfg, "ridePegHigh"), F(cfg, "ridePegFront"));
                if (home != null)
                    worst[0] = Mathf.Max(worst[0], (now.In(now.hips, s) - home.In(home.hips, s)).magnitude);
                worst[1] = Mathf.Max(worst[1], (now.In(now.hands, s) - grip).magnitude);
                if (pegs)
                    worst[2] = Mathf.Max(worst[2], (now.In(now.feet, s) - peg).magnitude);
                if (home != null)
                {
                    worst[3] = Mathf.Max(worst[3], (now.In(now.mateHips, s) - home.In(home.mateHips, s)).magnitude);
                    worst[4] = Mathf.Max(worst[4], (now.Held(s) - home.Held(s)).magnitude);
                    worst[5] = Mathf.Max(worst[5], (now.In(now.mateFeet, s) - home.In(home.mateFeet, s)).magnitude);
                }
            }
            if (shots > 0 && i % every == every - 1 && pictures.Count < shots * 2)
            {
                pictures.Add(Render(pictures.Count / 2 == shots / 2 ? name + "_hinten" : null));
                BikeView(FromSide);
                pictures.Add(Render(pictures.Count / 2 == shots / 2 ? name + "_seite" : null));
            }
        }
        Sheet("lean_" + name, pictures);
        Debug.Log(
            $"FernHolo: {name}: Neigung {left:0} bis {right:0} Grad, Tempo {(float)Get("bikeSpeed"):0.0}; Abweichung in cm: Hüfte {worst[0] * 100:0.0}, Hand vom Griff {worst[1] * 100:0.0}, Fuß von der Raste {worst[2] * 100:0.0}, Inuit Hüfte {worst[3] * 100:0.0}, Hände {worst[4] * 100:0.0}, Füße {worst[5] * 100:0.0}"
        );
        return worst;
    }

    static void ToCity(float a, float c, float speed)
    {
        Place("City", a, c, 0, speed);
        Call("CalmBike");
        Set("bikeSpeed", speed);
        Set("riderLean", 0f);
        Set("friendSeat", 1f);
        Set("accum", 0f);
    }

    public static void Lean() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Put(cfg, "cityParade", 0f); // freie Sicht
            Call("ChapterJump", 17);
            Sim(3);
            float limit = .015f;
            void Check(string name, float[] w, bool feet = true)
            {
                Expect(w[0] < limit && w[3] < limit, $"32 {name}: beide sitzen fest auf der Bank ({w[0] * 100:0.0} und {w[3] * 100:0.0} cm)");
                Expect(w[1] < limit, $"32 {name}: Hände am Lenker ({w[1] * 100:0.0} cm)");
                Expect(w[4] < limit, $"32 {name}: Flossen am Fahrer ({w[4] * 100:0.0} cm)");
                if (feet)
                    Expect(w[2] < limit, $"32 {name}: Füße auf den Rasten ({w[2] * 100:0.0} cm)");
            }
            Vector2 In(float steer, float gas) => new Vector2(steer, gas);

            ToCity(0, 40, 9);
            LiveRun("anlauf", .8f, t => In(0, .5f), null, 0);
            SeatProbe home = Probe();
            Debug.Log($"FernHolo: Sitz geradeaus: Hüfte {Cm(home.In(home.hips, 0))} {Cm(home.In(home.hips, 1))}, Füße {Cm(home.In(home.feet, 0))} {Cm(home.In(home.feet, 1))}, Hände {Cm(home.In(home.hands, 0))} {Cm(home.In(home.hands, 1))}, Inuit Hüfte {Cm(home.In(home.mateHips, 0))}, Hände {Cm(home.In(home.mateHands, 0))} {Cm(home.In(home.mateHands, 1))}, Füße {Cm(home.In(home.mateFeet, 0))}");
            Check("rechts", LiveRun("rechts", 1.4f, t => In(1, .5f), home, 4));
            ToCity(0, 40, 9);
            LiveRun("anlauf", .5f, t => In(0, .5f), null, 0);
            Check("links", LiveRun("links", 1.4f, t => In(-1, .5f), home, 4));
            ToCity(0, 40, 9);
            LiveRun("anlauf", .5f, t => In(0, .5f), null, 0);
            Check("wechsel", LiveRun("wechsel", 2, t => In(t % .8f < .4f ? 1 : -1, .5f), home, 8));
            ToCity(0, 40, 12);
            LiveRun("anlauf", .5f, t => In(0, 1), null, 0);
            Check("bremsen", LiveRun("bremsen", .9f, t => In(.4f, -1), home, 4));
            ToCity(0, 40, 12);
            LiveRun("anlauf", 1.1f, t => In(-1, 1), null, 0);
            Check("kurvenbremse", LiveRun("kurvenbremse", .8f, t => In(-1, -1), home, 4));

            // Sprung: Rampe, Flug über den Zaun, Landung
            Place("Ride", 0, 0, 0, 14);
            Call("CalmBike");
            Set("friendSeat", 1f);
            Set("bikeAt", new Vector3(F(cfg, "bikeSpotX"), 0, (float)Prop("RampStart") - 1));
            Set("bikeSpeed", 14f);
            LiveRun("anfahrt", .3f, t => In(0, 1), null, 0);
            Check("sprung", LiveRun("sprung", 3, t => In(t > 1 && t < 1.6f ? .8f : 0, 1), home, 10));
            NoLook();
        });

    // ---------------------------------------------------------------- 31 · Höhe je Fahrzustand

    /// <summary>Alle Fahrzustände von der Seite und von hinten, dazu Übergänge aus der echten Fahrt.</summary>
    public static void Heights() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Put(cfg, "cityParade", 0f);
            Call("ChapterJump", 17);
            Sim(3);
            ToCity(0, 40, 0);
            var shots = new List<Color32[]>();
            float jump = 0;
            Vector3 last = Vector3.zero;
            SeatProbe now = null;
            void Step(float steer, float gas)
            {
                LiveFrame(steer, gas);
                BikeView(FromSide);
                now = Probe();
                Vector3 hip = .5f * (now.In(now.hips, 0) + now.In(now.hips, 1));
                if (last != Vector3.zero)
                    jump = Mathf.Max(jump, (hip - last).magnitude);
                last = hip;
            }
            var near = new Vector3(2.5f, 1.15f, .1f);
            foreach (var (name, hold) in new[] { ("sit", 1), ("idle", 5), ("left", 2), ("right", 3), ("push", 4), ("brake", 6), ("jump", 7) })
            {
                Set("rideHold", hold);
                for (int i = 0; i < 75; i++)
                    Step(0, 0);
                var feet = (Array)Get("feet");
                float ground = V("CarFloor").y + Bike3.y;
                if (hold == 5)
                    Expect(now.feet[0].y - ground < .08f + .21f * Mathf.Sin(F(cfg, "idleToes") * Mathf.Deg2Rad) + .01f, $"31 Halt: linker Fuß am Boden, Knöchel {(now.feet[0].y - ground) * 100:0.0} cm");
                Debug.Log($"FernHolo: {name}: Hüftgelenk {Cm(now.In(now.hips, 0))}, Inuit {Cm(now.In(now.mateHips, 0))}, Knöchel über dem Boden {(now.feet[0].y - ground) * 100:0.0} und {(now.feet[1].y - ground) * 100:0.0} cm, Griff {Cm(now.In(now.hands, 0))}");
                BikeView(near);
                shots.Add(Render("hoehe_" + name + "_rechts"));
                BikeView(new Vector3(-near.x, near.y, near.z));
                shots.Add(Render("hoehe_" + name + "_links"));
                BikeView(FromBehind);
                shots.Add(Render("hoehe_" + name + "_hinten"));
                BikeView(new Vector3(1.1f, 2.3f, -1.1f), 1.3f);
                shots.Add(Render("hoehe_" + name + "_oben"));
            }
            Sheet("hoehen", shots);
            Expect(jump < .03f, $"31 Übergänge zwischen den Posen ohne Sprung, größter Schritt der Hüfte {jump * 100:0.0} cm je Bild");

            // Echte Fahrt: anhalten, stehen, zurückschieben, anfahren
            Set("rideHold", 0);
            ToCity(0, 40, 8);
            shots.Clear();
            jump = 0;
            last = Vector3.zero;
            float slip = 0,
                high = 0;
            Vector3 stood = Vector3.zero;
            for (int i = 0; i < 390; i++)
            {
                float gas = i < 60 ? -1 : i < 130 ? 0 : i < 300 ? -1 : 1;
                Step(0, gas);
                if (i > 180 && i < 300)
                {
                    // Der linke Standfuß bleibt stehen, während das Motorrad zurückrollt
                    float phase = Mathf.Repeat((float)Get("pushWay") / F(cfg, "pushStride"), 1);
                    Vector3 foot = now.feet[0];
                    if (phase > .06f && phase < .44f)
                    {
                        if (stood != Vector3.zero)
                            slip = Mathf.Max(slip, new Vector2(foot.x - stood.x, foot.z - stood.z).magnitude);
                        stood = foot;
                        // Soll: Zehenspitze am Boden, je nach Stelle im Schritt steiler
                        float ends = Mathf.Pow((phase - .25f) / .25f, 2),
                            tip = Mathf.Lerp(F(cfg, "idleToes"), F(cfg, "pushToes"), ends) * Mathf.Deg2Rad;
                        high = Mathf.Max(high, foot.y - V("CarFloor").y - Bike3.y - .08f - .21f * Mathf.Sin(tip));
                    }
                    else
                        stood = Vector3.zero;
                }
                if (i == 20 || i == 60 || i == 75 || i == 120 || i > 200 && i < 240 && i % 6 == 0 || i == 330 || i == 380)
                {
                    BikeView(new Vector3(-near.x, near.y, near.z));
                    shots.Add(Render());
                    BikeView(FromBehind);
                    shots.Add(Render());
                }
            }
            Sheet("halt_schieben", shots);
            Expect(jump < .03f, $"31 Halt, Schieben und Anfahren ohne Sprung, größter Schritt der Hüfte {jump * 100:0.0} cm je Bild");
            Expect(high < .015f, $"31 Standfuß beim Schieben am Boden, höchstens {high * 100:0.0} cm darüber");
            Expect(slip < .02f, $"31 Standfuß rutscht beim Schieben höchstens {slip * 100:0.0} cm je Bild");
            NoLook();
        });

    // ---------------------------------------------------------------- 30 · Kamera

    /// <summary>Stick und Maus wirken beim Fahren nicht, Auf- und Absteigen laufen ohne Bildsprung.</summary>
    public static void BikeCam() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Put(cfg, "cityParade", 0f);
            Call("ChapterJump", 17);
            Sim(3);
            float eye = 0,
                turn = 0;
            Vector3 lastEye = Vector3.zero;
            float lastAng = 0;
            var shots = new List<Color32[]>();
            void Step(float steer, float gas, float dx = 0, float dy = 0)
            {
                LiveFrame(steer, gas, 1f / 60, dx, dy);
                Flush();
                var at = new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz"));
                float ang = (float)Get("ang") * Mathf.Rad2Deg;
                if (lastEye != Vector3.zero)
                {
                    eye = Mathf.Max(eye, (at - lastEye).magnitude);
                    turn = Mathf.Max(turn, Mathf.Abs(Mathf.DeltaAngle(ang, lastAng)));
                }
                (lastEye, lastAng) = (at, ang);
            }

            // Aufsteigen vom Platz aus, der Blick zeigt irgendwohin
            Set("bike", BikeStageNamed("Offer"));
            var stand = (Vector3)Call("BikePoint", -1.4f, 0f, 0f);
            Set("x", stand.x);
            Set("y", stand.y);
            Set("z", stand.z);
            Set("yaw", 2.4f);
            for (int i = 0; i < 40; i++)
                Step(0, 0);
            shots.Add(Render());
            (eye, turn) = (0, 0);
            Call("HideBetween");
            Call("MountBike");
            for (int i = 0; i < 80; i++)
            {
                Step(0, 0, .05f, .02f);
                if (i % 12 == 5)
                    shots.Add(Render());
            }
            Expect(eye < .35f && turn < 8, $"30 Aufsteigen ohne Bildsprung: Kamera höchstens {eye:0.00} m und {turn:0.0} Grad je Bild");
            Sheet("kamera_aufsteigen", shots);

            // Mit "Look around" aus, Fahrt zweimal gleich, einmal mit gerührtem Stick: Die Bilder müssen übereinstimmen
            Put(Get("cfg"), "bikeLookFree", 0f);
            var way = new List<Vector4>();
            float apart = 0;
            for (int run = 0; run < 2; run++)
            {
                ToCity(0, 40, 9);
                Set("bikeEyeTurn", 0f);
                Set("bikeEyeClock", (float)Get("clock"));
                Set("bikeShotClock", -99f);
                for (int i = 0; i < 150; i++)
                {
                    float t = i / 60f;
                    Step(Mathf.Sin(t * 2), .6f, run == 0 ? 0 : .08f * Mathf.Sin(t * 5), run == 0 ? 0 : .06f * Mathf.Cos(t * 3));
                    var view = new Vector4(lastEye.x, lastEye.y, lastEye.z, lastAng);
                    if (run == 0)
                        way.Add(view);
                    else
                        apart = Mathf.Max(apart, (view - way[i]).magnitude);
                }
            }
            Expect(apart < .02f, $"30 Stick und Maus ohne Wirkung beim Fahren, Abweichung {apart:0.000}");
            Expect((float)Get("lookTurn") == 0 && (bool)Prop("LookHeld"), "30 der Blick ist gesperrt");

            Put(Get("cfg"), "bikeLookFree", 1f);

            // Absteigen: Die Kamera gleitet zurück und ist danach frei
            ToCity(0, 40, 0);
            Set("bikeTurn", 60f);
            for (int i = 0; i < 90; i++)
                Step(0, 0);
            (eye, turn) = (0, 0);
            shots.Clear();
            shots.Add(Render());
            Call("HideBetween");
            Set("bike", BikeStageNamed("Done"));
            Set("y", V("CarFloor").y);
            for (int i = 0; i < 80; i++)
            {
                Step(0, 0);
                if (i % 12 == 5)
                    shots.Add(Render());
            }
            Expect(eye < .35f && turn < 8, $"30 Absteigen ohne Bildsprung: Kamera höchstens {eye:0.00} m und {turn:0.0} Grad je Bild");
            Sheet("kamera_absteigen", shots);
            float before = (float)Get("yaw");
            for (int i = 0; i < 20; i++)
                Step(0, 0, .03f);
            Expect(Mathf.Abs((float)Get("yaw") - before) > .2f, "30 zu Fuß ist die Kamera wieder frei");
            Put(cfg, "bikeLookFree", 1f);
            ToCity(0, 40, 0);
            for (int i = 0; i < 40; i++)
                Step(0, 0, .03f);
            Expect(Mathf.Abs((float)Get("lookTurn")) > 5, "30 der Regler schaltet das Umsehen zum Ausprobieren ein");
        });
}
