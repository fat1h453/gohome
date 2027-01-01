using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zum KI-Plan mit Schrottplatz, Daumen, Wolfsbelagerung, Metallschild, Schießstand und
/// Autoaugen. Aufruf einzeln über -executeMethod FernHolo.Name, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static Vector3 V(string property) => (Vector3)Prop(property);

    static Vector3 At(object thing) => new Vector3(F(thing, "x"), F(thing, "y"), F(thing, "z"));

    /// <summary>Sammelt die Lage aller Modelle eines Bildes.</summary>
    static List<(string id, Matrix4x4 at, bool me)> Drawn()
    {
        var found = new List<(string, Matrix4x4, bool)>();
        Action<string, Matrix4x4> probe = (id, m) => found.Add((id, m, (bool)Get("renderingPlayer")));
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        Flush();
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        return found;
    }

    /// <summary>Der Daumen des Speicherarms muss über die Faust ragen.</summary>
    public static void Thumb() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Vector3 key = (Vector3)Call("KeySpot", 0f);
            Stand(key.x + 1.5f, key.z + 1.5f, 3.9f);
            Vector3 hand = (Vector3)Call("KeySpot", .8f);
            foreach (float t in new[] { 99f, 1.8f })
            {
                Set("terminalSaved", t);
                var shots = new List<Color32[]>();
                foreach (var d in Drawn())
                    if (d.id.ToLower().Contains("thumb") && (d.at.GetColumn(3) - (Vector4)hand).magnitude < 4)
                        Debug.Log($"FernHolo: Daumen bei {t}: Ort {(Vector3)d.at.GetColumn(3)}, X-Achse {(Vector3)d.at.GetColumn(0)}, Y-Achse {(Vector3)d.at.GetColumn(1)}");
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.57f + .4f;
                    LookFrom(hand + new Vector3(2.2f * Mathf.Sin(a), 1.1f, 2.2f * Mathf.Cos(a)), hand + Vector3.up * .65f);
                    shots.Add(Render());
                }
                Sheet("daumen_" + (t > 9 ? "liegt" : "hoch"), shots);
            }
            NoLook();
        });

    /// <summary>Wölfe greifen den wachen Inuit an, kehren wieder und lassen ihn im Schlaf in Ruhe.</summary>
    public static void Siege() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            float nx = (float)Get("nx"), nz = (float)Get("nz");
            Stand(nx + 9, nz + 9, 3.9f);
            float aims = 0;
            int beaten = 0, busy = 0, seconds = 60, near = 0;
            var alive = new Dictionary<object, bool>();
            var shots = new List<Color32[]>();
            for (int i = 0; i < seconds * 3; i++)
            {
                Sim(1f / 3);
                Set("life", 100f);
                Set("daylight", 1f);
                bool any = false;
                if ((float)Get("guardBlend") > .5f)
                    aims++;
                string line = "";
                foreach (object e in (IList)Get("creatures"))
                {
                    if ((string)Of(e, "id") != "wolf")
                        continue;
                    bool now = F(e, "health") > 0;
                    if (alive.TryGetValue(e, out bool before) && before && !now)
                        beaten++;
                    alive[e] = now;
                    if (F(e, "ox") != 0)
                        line += $" {F(e, "health"):0.0}@{F(e, "x") - nx:0.0},{F(e, "z") - nz:0.0},{F(e, "y") - (float)Call("H", nx, nz):0.0}/{F(e, "hunt"):0.0}";
                    if (now && new Vector2(F(e, "x") - nx, F(e, "z") - nz).magnitude < 13)
                        any = true;
                }
                if (i % 6 == 0)
                    Debug.Log($"FernHolo: t{i / 3} Ziel {Get("guardBlend"):0.0}{line}");
                if (any)
                    near++;
                if (i % 15 == 14 && shots.Count < 12)
                {
                    float h = (float)Call("H", nx, nz);
                    LookFrom(new Vector3(nx + 7, h + 5, nz + 9), new Vector3(nx, h + .8f, nz));
                    shots.Add(Render());
                    NoLook();
                }
            }
            Expect(aims / (seconds * 3) > .7f, $"Inuit zielt in {aims / (seconds * 3) * 100:0} % der Zeit");
            busy = near * 100 / (seconds * 3);
            Expect(beaten >= 5, $"Inuit besiegt {beaten} Wölfe in {seconds} s");
            Expect(busy > 60, $"in {busy} % der Zeit ist ein Wolf in seiner Nähe");
            Sheet("woelfe", shots);
        });

    /// <summary>Schild in der Hand der Figur, beim Block grün leuchtend.</summary>
    public static void Shield() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(4, -10, 0);
            Set("shieldOwned", true);
            Set("dir", 0f);
            var shots = new List<Color32[]>();
            void Shot(float side, float gap)
            {
                Vector3 at = V("HeroPoint") + Vector3.up * 1.1f;
                LookFrom(at + new Vector3(Mathf.Sin(side) * gap, .3f, Mathf.Cos(side) * gap), at);
                shots.Add(Render());
            }
            void Pose()
            {
                Set("shieldUp", 1f);
                Set("dir", 0f);
                Flush();
            }
            foreach (float metal in new[] { 0f, F(cfg, "shieldMetal") })
            {
                Put(cfg, "shieldMetal", metal);
                Pose();
                Shot(.5f, 2.4f);
                Pose();
                Shot(-.6f, 1.7f);
            }
            for (int i = 0; i < 4; i++)
            {
                Set("shieldUp", 1f);
                if (i == 0)
                    Call("ShieldTakes", V("HeroPoint") + new Vector3(0, 1.2f, 1.6f));
                Shot(.7f, 2.6f);
                Sim(.09f);
            }
            Sheet("schild", shots);
            NoLook();
            Color green = (Color)Prop("BlockColor");
            Color.RGBToHSV(green, out float hue, out _, out _);
            Expect(hue * 360 > 75 && hue * 360 < 150, $"Blockfarbe {hue * 360:0} Grad ist grün");
        });

    /// <summary>Büffel gehen nach dem Gegenangriff an ihren Platz zurück und sehen wieder zur Scheibe.</summary>
    public static void Range() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 12);
            Sim(1);
            var shooters = new List<object>();
            foreach (object f in (IList)Get("knightFolk"))
                if ((int)Of(f, "role") == (int)typeof(Fernlicht).GetField("RoleRange", Any).GetRawConstantValue())
                    shooters.Add(f);
            Expect(shooters.Count > 0, shooters.Count + " Büffel am Schießstand");
            foreach (object f in shooters)
            {
                Vector3 home = (Vector3)Of(f, "at");
                float face = F(f, "dir");
                Call("WarpTo", home.x - 4, home.z - 2, 0);
                Set("invul", 0f);
                Call("StrikeFolk", f, home + Vector3.up);
                int moved = 0;
                float took = 0;
                for (int i = 0; i < 90 * 30; i++)
                {
                    Sim(1f / 90);
                    Set("life", 100f);
                    if ((int)Of(f, "counter") == 0 && !(bool)Of(f, "offPost") && i > 60)
                    {
                        took = i / 90f;
                        break;
                    }
                    moved++;
                }
                Vector3 now = (Vector3)Of(f, "at");
                float turn = Mathf.Abs(Mathf.DeltaAngle(F(f, "dir") * Mathf.Rad2Deg, face * Mathf.Rad2Deg));
                Expect(took > 0 && (now - home).magnitude < .4f && turn < 6, $"Büffel {Of(f, "index")} schießt nach {took:0.0} s wieder, {(now - home).magnitude:0.00} m daneben, {turn:0} Grad verdreht");
            }
        });

    /// <summary>Nahaufnahmen der Augen aller lebenden Fahrzeuge.</summary>
    public static void Eyes() =>
        Play(() =>
        {
            Call("ChapterJump", 17);
            Sim(3);
            var shots = new List<Color32[]>();
            var seen = new HashSet<string>();
            foreach (object p in (IList)Get("parked"))
            {
                string model = (string)Of(p, "model");
                if (model.StartsWith("wreck") || model == "crushStack" || !seen.Add(model))
                    continue;
                Vector3 at = V("CarFloor") + (Vector3)Of(p, "at");
                float turn = F(p, "turn") * Mathf.Deg2Rad;
                foreach (float side in new[] { .25f, .95f })
                {
                    LookFrom(at + new Vector3(Mathf.Sin(turn + side) * 4.4f, 1.9f, Mathf.Cos(turn + side) * 4.4f), at + new Vector3(Mathf.Sin(turn), 1f, Mathf.Cos(turn)));
                    shots.Add(Render());
                }
            }
            for (int i = 0; i < shots.Count; i += 8)
                Sheet("augen" + i / 8, shots.Skip(i).Take(8).ToList());
            NoLook();
        });

    /// <summary>Aufstehen und Kopfreiben: Bilderfolge, keine Sprünge, Füße am Boden, dann Freigabe.</summary>
    public static void Wake() =>
        Play(() =>
        {
            Call("ChapterJump", 15);
            object cfg = Get("cfg");
            Expect((int)Get("courtScene") == 9, "Sprung 15 beginnt im Schlussbild");
            float total = (float)Prop("WakeSecondsAll"), pace = 0;
            var shots = new List<Color32[]>();
            var close = new List<Color32[]>();
            var last = new Vector3[2];
            float floor = V("CarFloor").y;
            int steps = Mathf.CeilToInt(total * 90) + 20;
            for (int i = 0; i < steps && (int)Get("courtScene") == 9; i++)
            {
                for (int n = 0; n < 2; n++)
                {
                    Vector3 at = (Vector3)Get("podCentre") + ((Vector3[])Get("occupant"))[n];
                    if (i > 1)
                        pace = Mathf.Max(pace, (at - last[n]).magnitude * 90);
                    last[n] = at;
                }
                if (i % (steps / 16) == 0 && shots.Count < 16)
                {
                    shots.Add(Render());
                    float distance = (float)Of(cfg, "quietBoostDistance");
                    Put(cfg, "quietBoostDistance", 7f);
                    close.Add(Render());
                    Put(cfg, "quietBoostDistance", distance);
                    if (shots.Count == 11)
                        Render("reiben");
                }
                Call("Sim", 1f / 90);
            }
            Sheet("aufstehen", shots);
            Sheet("aufstehen_nah", close);
            Expect(pace < 6, $"größtes Tempo beim Aufstehen {pace:0.0} m/s");
            Expect((bool)Prop("InYard"), "danach ist der Schrottplatz frei");
            Expect(Mathf.Abs((float)Get("y") - floor) < .05f, $"Figur steht auf dem Boden ({(float)Get("y") - floor:0.00} m)");
            shots.Clear();
            for (int i = 0; i < 8; i++)
            {
                shots.Add(Render());
                Sim(.33f);
            }
            Sheet("freigabe", shots);
        });

    static void Walk(float turn, float seconds)
    {
        for (int i = 0; i < seconds * 90; i++)
        {
            Set("moveX", Mathf.Sin(turn));
            Set("moveZ", Mathf.Cos(turn));
            Call("Sim", 1f / 90);
        }
        Set("moveX", 0f);
        Set("moveZ", 0f);
    }

    /// <summary>Motorrad: Teamwork-Start, Drift, Aufsitzen, Rampe, Sprung über den Zaun, Highway und Fahrt in die Stadt.</summary>
    public static void Motorbike() =>
        Play(() =>
        {
            Call("ChapterJump", 17);
            object cfg = Get("cfg");
            Sim(1);
            Vector3 floor = V("CarFloor");
            Func<string> stage = () => Get("bike").ToString();
            Func<Vector3> bikeAt = () => (Vector3)Get("bikeAt");
            var shots = new List<Color32[]>();
            var approach = new List<Color32[]>();
            void Stay(float dx, float dz)
            {
                Vector3 at = floor + bikeAt() + new Vector3(dx, 0, dz);
                Set("x", at.x);
                Set("y", floor.y);
                Set("z", at.z);
                float face = Mathf.Atan2(-dx, -dz);
                Set("dir", face);
                Set("yaw", face);
            }
            Expect(stage() == "Rusty" && (bool)Prop("InYard"), "Das Motorrad steht und würgt ab");
            Stay(-1.6f, 0);
            Sim(1);
            shots.Add(Render());
            int punches = 0;
            while (stage() == "Rusty" && punches < 40)
            {
                if (punches == 0)
                {
                    Call("PunchBike");
                    Expect(stage() == "Rusty", "Ein Schlag allein reicht nicht");
                }
                else
                    Call("PunchBike");
                punches++;
                Sim(.45f);
            }
            float needed = (float)Of(cfg, "bikeHits");
            Expect(stage() != "Rusty" && punches >= needed, $"Motor läuft nach {punches} Schlägen");
            shots.Add(Render());
            for (int i = 0; i < 500 && stage() != "Offer"; i++)
                Call("Sim", 1f / 90);
            Expect(stage() == "Offer", "Sitzangebot nach dem Drift");
            shots.Add(Render());
            Stay(-1.2f, 0);
            Sim(.3f);
            Set("jump", true);
            for (int i = 0; i < 200 && stage() == "Offer"; i++)
                Call("Sim", 1f / 90);
            Set("jump", false);
            Expect(stage() == "Seated", $"Sprung auf den Sitz ({stage()})");
            float north = (float)Prop("YardNorth"),
                top = ((Dictionary<string, Mesh>)Get("meshes"))["scrapFence"].bounds.max.y * (float)Of(cfg, "fenceHigh"),
                over = 99,
                off = 0;
            var seen = new HashSet<string>();
            float spent = 0;
            while (stage() != "City" && spent < 60)
            {
                if (stage() == "Ride" && seen.Add("start"))
                {
                    // Seit der freien Fahrt fährt niemand mehr von selbst zum Anlauf: an den Anlauf stellen
                    Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Prop("RampStart") - (float)Of(cfg, "bikeRunUp")));
                    Set("bikeTurn", 0f);
                    Set("bikeSpeed", 0f);
                }
                Vector3 before = bikeAt();
                // Die Figur gibt Gas, sobald sie sitzt und fährt; Rampe und Zaun müssen trotzdem genug Tempo haben
                Set("rudder", 0f);
                Set("throttle", stage() == "Ride" || stage() == "Highway" ? 1f : 0f);
                Sim(.05f);
                spent += .05f;
                Vector3 now = bikeAt();
                if (before.z < north && now.z >= north)
                    over = now.y - top;
                if (stage() == "Ride" && Mathf.Abs(now.x - (float)Of(cfg, "bikeSpotX")) < .02f)
                {
                    float height = (float)Call("RampHeight", now.z);
                    off = Mathf.Max(off, Mathf.Abs(now.y - height));
                }
                foreach (int gapTo in new[] { 170, 110, 60 })
                    if (stage() == "Highway" && now.z > (float)Prop("CityZ") - gapTo && seen.Add("near" + gapTo))
                        approach.Add(Render());
                if (seen.Add(stage()) || stage() == "Building" && shots.Count < 9 && (int)(spent * 20) % 30 == 0 || stage() == "Jump" && (int)(spent * 20) % 6 == 0 && shots.Count < 13)
                    shots.Add(Render());
            }
            Expect(stage() == "City", $"Stadt nach {spent:0.0} s ({string.Join(" ", seen)}), Tempo {(float)Get("bikeSpeed"):0.0} m/s bei z {bikeAt().z:0.0}");
            Expect(over > .3f && over < 20, $"{over:0.00} m über dem Zaun");
            Expect(off < .05f, $"Räder auf der Rampe, Abweichung {off * 100:0} cm");
            Sim(3);
            shots.Add(Render());
            Expect(stage() == "City" && (bool)Prop("OnBikeSeat"), "In der Stadt bleibt man auf dem Motorrad");
            while (shots.Count > 16)
                shots.RemoveAt(shots.Count - 3);
            Sheet("motorrad", shots);
            Sheet("stadt", approach);
        });

    /// <summary>Freies Spiel: Rundgang, Zaun, Hindernisse, Begleiter, Musik und Verlassen.</summary>
    public static void Yard() =>
        Play(() =>
        {
            Call("ChapterJump", 17);
            object cfg = Get("cfg");
            Expect((bool)Prop("InYard"), "Sprung 17 beginnt auf dem Schrottplatz");
            Expect((int)Prop("TuneNow") == 5, "Westerngitarre ist gewählt");
            Expect(((IDictionary)Get("clips")).Contains("musicWestern"), "Klang musicWestern geladen");
            var parked = (IList)Get("parked");
            int dead = 0;
            foreach (object p in parked)
                if (((string)Of(p, "model")).StartsWith("wreck") || (string)Of(p, "model") == "crushStack")
                    dead++;
            int scrap = ((IList)Get("yardScrap")).Count, vents = ((IList)Get("yardVents")).Count;
            Expect(dead >= 20, $"{dead} Autoleichen, {scrap} Stücke Schrott, {vents} mögliche Dampfstellen");
            Sim(3);
            // Bilder aus der Spielkamera in alle Richtungen
            Vector3 floor = V("CarFloor");
            var shots = new List<Color32[]>();
            for (int i = 0; i < 8; i++)
            {
                Set("yaw", i * .785f);
                Sim(.4f);
                shots.Add(Render());
            }
            Sheet("hof_spiel", shots);
            Render("hof_hud", true);
            shots.Clear();
            float w = (float)Prop("YardWest"), s = (float)Prop("YardSouth"), n = (float)Prop("YardNorth"), e = (float)Prop("BorderX");
            LookFrom(floor + new Vector3(w - 14, 34, s - 16), floor + new Vector3(-14, 0, 18));
            Render("hof_oben");
            LookFrom(floor + new Vector3(w + 16, 3, .5f * (s + n) - 6), floor + new Vector3(w, 1.5f, .5f * (s + n)));
            Render("hof_tor");
            LookFrom(floor + new Vector3(-6, 2.2f, 12), floor + new Vector3(-20, 1, 26));
            Render("hof_gasse");
            NoLook();
            // Nach allen Seiten laufen: Niemand kommt durch den Zaun, und nirgends steckt die Figur dauerhaft fest
            var random = new System.Random(5);
            float widest = -99, sink = 0, friend = 0;
            int stuck = 0, inside = 0;
            float x0 = (float)Get("x"), z0 = (float)Get("z"), travelled = 0;
            float heading = 0;
            for (int i = 0; i < 240; i++)
            {
                float ax = (float)Get("x"), az = (float)Get("z");
                Walk(heading, .5f);
                Set("life", 100f);
                float bx = (float)Get("x"), bz = (float)Get("z"), step = new Vector2(bx - ax, bz - az).magnitude;
                travelled += step;
                if (step < .3f)
                {
                    stuck++;
                    heading = (float)random.NextDouble() * 6.283f;
                }
                else if (i % 14 == 0)
                    heading += ((float)random.NextDouble() - .5f) * 2;
                float a = bx - floor.x, c = bz - floor.z;
                widest = Mathf.Max(widest, Mathf.Max(Mathf.Max(w - a, a - e), Mathf.Max(s - c, c - n)));
                sink = Mathf.Min(sink, (float)Get("y") - floor.y);
                Vector3 f = (Vector3)Get("friendAt");
                friend = Mathf.Max(friend, new Vector2(f.x - bx, f.z - bz).magnitude);
                if (!(bool)Prop("InYard"))
                    break;
                inside++;
            }
            Expect(inside == 240, "bleibt auf dem Schrottplatz");
            Expect(widest < 0, $"Zaun hält, nächster Abstand {-widest:0.00} m");
            Expect(sink > -.05f, $"sinkt nie ein ({sink:0.00} m)");
            Expect(travelled > 150, $"{travelled:0} m gelaufen, {stuck} mal angestoßen");
            Expect(friend < 16, $"Inuit höchstens {friend:0.0} m entfernt");
            Sim(5);
            Vector3 last = (Vector3)Get("friendAt");
            float rest = new Vector2(last.x - (float)Get("x"), last.z - (float)Get("z")).magnitude;
            Expect(rest < 5, $"Inuit holt auf, {rest:0.0} m");
            Render("hof_nachlauf");
            // Bildzeit des Aufzeichnens der Szene auf dem Hauptkern
            var watch = new System.Diagnostics.Stopwatch();
            foreach (float steam in new[] { 0f, F(cfg, "yardSteam") })
            {
                Put(cfg, "yardSteam", steam);
                Flush();
                watch.Restart();
                for (int i = 0; i < 40; i++)
                    Flush();
                Debug.Log($"FernHolo: Bild auf dem Schrottplatz mit Dampf {steam}: {watch.Elapsed.TotalMilliseconds / 40:0.0} ms (64 x 40, Editor)");
            }
            // Tod führt zurück zur Königin
            Call("AbortExcursion");
            Expect(!(bool)Prop("InYard") && (int)Get("courtScene") == 0, "Abbruch verlässt den Schrottplatz sauber");
        });
}
