using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// Prüft die Punkte aus KI-PLAN2.md: Handfläche und Bildrauschen des Roboters, Zufallsknopf, Schritte beim Gehen und
// Ducken am gezeichneten Fuß, Drehung im Dämpfungssprung beim Lenken. Einzeln und stumm im Batchmodus:
// -executeMethod FernGear.CheckGaitAlone, Bilder: FernGear.ShowGaitAlone mit FERN_OUT
public static partial class FernGear
{
    static void GaitWorld(string name)
    {
        foreach (string key in FernCheck.StoredKeys())
            PlayerPrefs.DeleteKey(key);
        game = new GameObject(name).AddComponent<Fernlicht>();
        Call("Awake");
        cfg = Get("cfg");
        UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
        Call("RebuildWorld", 42);
        Set("dayMode", 1);
        Set("daylight", 1f);
        ((Camera)Get("viewCamera")).targetTexture = RenderTexture.GetTemporary(64, 40, 24);
    }

    public static void CheckGaitAlone()
    {
        Action restore = FernCheck.BackupSave();
        int good = 0,
            bad = 0;
        void Require(bool fine, string description)
        {
            if (fine)
                good++;
            else
            {
                bad++;
                Debug.Log("FernGait: FEHLER " + description);
            }
        }
        try
        {
            GaitWorld("FernGait");
            CheckPalm(Require);
            CheckStatic(Require);
            CheckRandomLook(Require);
            Set("characterEditorOpen", false);
            Set("state", 1);
            Call("Spawn");
            Set("fade", 0f);
            CheckSpin(Require);
            foreach (string name in new[] { "Gehen", "Ducken", "Rennen" })
            {
                // Zum Vergleich dieselbe Messung mit dem früheren Abrollen über den Ballen
                object[] kept = SetSteps(.075f, .075f, .72f, .47f, .22f, .8f, 0);
                StepMeasure old = MeasureSteps(name);
                SetSteps(kept);
                StepMeasure now = MeasureSteps(name);
                Debug.Log($"FernGait: {name}: früher {old}");
                Debug.Log($"FernGait: {name}: jetzt  {now}");
                Require(now.deepest < .012f, $"{name}: Der Schuh steckt {now.deepest * 100:0.0} cm im Boden");
                Require(now.toeHigh > (name == "Ducken" ? .06f : .05f), $"{name}: Die Schuhspitze hebt nur {now.toeHigh * 100:0.0} cm ab");
                Require(now.dragging < .3f, $"{name}: Die Spitze schleift {now.dragging * 100:0} % des Schwungs am Boden");
                Require(now.flat > .4f, $"{name}: Der Fuß steht nur {now.flat * 100:0} % der Standzeit ganz auf");
            }
            CheckWreckGait(Require);
            Debug.Log($"FernGait: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }

    // ---------------------------------------------------------------- Wrack

    /// <summary>
    /// Die Figur steht auf einem Wrackdach (festes Hindernis, 1,2 m hoch). Die Füße müssen auf dessen Dach liegen,
    /// nicht im Gelände darunter, und die Schritte dürfen dort nicht einsinken oder schleifen.
    /// </summary>
    static void CheckWreckGait(Action<bool, string> require)
    {
        Set("characterEditorOpen", false);
        Set("state", 1);
        Set("safeX", 6f);
        Set("safeZ", -14f);
        Set("safeYaw", 0f);
        Call("Spawn");
        Set("fade", 0f);
        Call("Box", "fernWreckTest", 6f, 0f, -14f, 40f, 1.2f, 40f, 0f); // groß genug, damit auch der Lauf nicht herunterfällt
        // Die Figur startet auf dem Dach; ein Hindernis, in dem sie steckt, würde sie seitlich hinausschieben
        Set("y", 1.2f);
        for (int i = 0; i < 90; i++)
        {
            Call("HideBetween");
            Call("Tick", 1f / 60);
        }
        float standing = (float)Get("y");
        require(Mathf.Abs(standing - 1.2f) < .05f, $"Die Figur steht nicht auf dem Wrackdach ({standing:0.00} m)");
        foreach (string name in new[] { "Gehen", "Ducken", "Rennen" })
        {
            StepMeasure m = MeasureSteps(name, true);
            Debug.Log($"FernGait: Wrack {name}: {m}");
            require(m.bodyLow > 1.1f, $"Wrack {name}: Die Figur fällt vom Dach, tiefster Punkt {m.bodyLow:0.00} m");
            require(m.deepest < .012f, $"Wrack {name}: Der Schuh steckt {m.deepest * 100:0.0} cm im Dach");
            require(m.toeHigh > .05f, $"Wrack {name}: Die Schuhspitze hebt nur {m.toeHigh * 100:0.0} cm ab");
            require(m.dragging < .3f, $"Wrack {name}: Die Spitze schleift {m.dragging * 100:0} % des Schwungs");
            require(m.flat > .4f, $"Wrack {name}: Der Fuß steht nur {m.flat * 100:0} % der Standzeit ganz auf");
        }
        Call("HideBetween");
        var solids = (System.Collections.IList)Get("solids");
        for (int i = solids.Count - 1; i >= 0; i--)
            if ((string)Of(solids[i], "id") == "fernWreckTest")
                solids.RemoveAt(i);
    }

    // ---------------------------------------------------------------- Schritte

    static readonly string[] stepNames = { "stepLift", "stepLiftLow", "stepPush", "stepPushLow", "stepTouchLow", "stepEarly", "stepRoll" };

    static object[] SetSteps(params object[] values)
    {
        var before = new object[stepNames.Length];
        for (int i = 0; i < stepNames.Length; i++)
        {
            System.Reflection.FieldInfo field = cfg.GetType().GetField(stepNames[i], Any);
            before[i] = field.GetValue(cfg);
            field.SetValue(cfg, Convert.ToSingle(values[i]));
        }
        return before;
    }

    struct StepMeasure
    {
        public float deepest, // tiefster Punkt des Schuhs unter dem Boden
            toeHigh, // größte Höhe der Schuhspitze im Schwung
            dragging, // Anteil des Schwungs, in dem die Spitze unter einem Zentimeter bleibt
            flat, // Anteil der Standzeit mit ganzer Sohle am Boden
            bodyLow; // tiefste Höhe der Figur nach dem Einschwingen

        public override string ToString() =>
            string.Format(
                CultureInfo.InvariantCulture,
                "im Boden {0:0.0} cm, Spitze hebt {1:0.0} cm, schleift {2:0} % des Schwungs, Sohle flach {3:0} % der Standzeit",
                deepest * 100,
                toeHigh * 100,
                dragging * 100,
                flat * 100
            );
    }

    static StepMeasure MeasureSteps(string name, bool wreck = false)
    {
        var result = new StepMeasure();
        float lowBody = 99;
        Set("safeX", 6f);
        Set("safeZ", -14f);
        Set("safeYaw", 0f);
        Call("Spawn");
        if (wreck)
            Set("y", 1.2f); // auf dem Wrackdach, siehe CheckWreckGait
        Set("fade", 0f);
        Set("sprintSkillLevel", 1);
        Set("bodyClock", -1f);
        Set("accum", 0f);
        var feet = (Array)Get("feet");
        var meshes = (IDictionary)Get("meshes");
        var shoes = new List<(string id, Matrix4x4 at)>();
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if ((bool)Get("renderingPlayer") && id.StartsWith("newfoot", StringComparison.Ordinal))
                shoes.Add((id, at));
        };
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        int swings = 0,
            drags = 0,
            stands = 0,
            flats = 0;
        const float frame = 1f / 60;
        try
        {
            for (float t = 0; t < 2.6f; t += frame)
            {
                Call("HideBetween");
                Call("InputFrame", 1f, 0f, 0f, 0f, name == "Rennen", name == "Ducken", false, false, false, false, false);
                Set("life", 100f);
                Set("invul", 9f);
                Call("Tick", frame);
                Call("ShowBetween", (float)Get("accum") * 90);
                float x = (float)Get("x"),
                    y = (float)Get("y"),
                    z = (float)Get("z");
                shoes.Clear();
                Call("Person", x, y, z, Get("dir"), 0, false);
                if (t < .8f)
                    continue;
                lowBody = Mathf.Min(lowBody, y);
                foreach ((string id, Matrix4x4 at) in shoes)
                {
                    object foot = feet.GetValue(id.EndsWith("L", StringComparison.Ordinal) ? 0 : 1);
                    float toe = 9,
                        heel = 9;
                    foreach (Vector3 corner in ((Mesh)meshes[id]).vertices)
                    {
                        if (corner.y > -.06f || corner.z > -.06f && corner.z < .17f)
                            continue;
                        Vector3 p = at.MultiplyPoint3x4(corner);
                        float ground = wreck ? (float)Call("StandFloor", p.x, p.z) : (float)Call("H", p.x, p.z),
                            high = p.y - ground;
                        if (corner.z > 0)
                            toe = Mathf.Min(toe, high);
                        else
                            heel = Mathf.Min(heel, high);
                    }
                    result.deepest = Mathf.Max(result.deepest, -Mathf.Min(toe, heel));
                    if ((bool)Of(foot, "swinging"))
                    {
                        swings++;
                        drags += toe < .01f ? 1 : 0;
                        result.toeHigh = Mathf.Max(result.toeHigh, toe);
                    }
                    else
                    {
                        stands++;
                        flats += Mathf.Abs(toe) < .02f && Mathf.Abs(heel) < .02f ? 1 : 0;
                    }
                }
            }
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
            Call("HideBetween");
        }
        result.dragging = drags / Mathf.Max(1f, swings);
        result.flat = flats / Mathf.Max(1f, stands);
        result.bodyLow = lowBody;
        return result;
    }

    // ---------------------------------------------------------------- Dämpfungssprung

    static void CheckSpin(Action<bool, string> require)
    {
        object clock = Get("clock"),
            face = Get("bodyFace");
        Set("boostSkillLevel", 5);
        foreach (int rate in new[] { 60, 144 })
            foreach (float steer in new[] { 0, 6, -6, 9, -9, -14, 99 })
            {
                float now = 100,
                    turn = .4f,
                    slowest = 99,
                    total = 0,
                    last = 0;
                Set("clock", now);
                Set("bodyFace", turn);
                Set("spinAngle", 0f);
                Set("grounded", true);
                Call("PushOff", false);
                float whole = (float)Get("spinSeconds"),
                    step = 1f / rate;
                Call("TickSpin");
                last = turn + (float)Get("spinAngle");
                for (float t = step; t < whole + .1f; t += step)
                {
                    // 99: heftiges Hin- und Herlenken
                    turn += step * (steer == 99 ? 12 * Mathf.Sin(t * 19) : steer) * (t < whole * .85f ? 1 : 0);
                    Set("clock", now + t);
                    Set("bodyFace", Mathf.Repeat(turn, 6.2831853f));
                    Call("TickSpin");
                    float seen = turn + (float)Get("spinAngle"),
                        moved = Mathf.DeltaAngle(last * Mathf.Rad2Deg, seen * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    total += moved;
                    if (t < whole * .6f)
                        slowest = Mathf.Min(slowest, moved / step);
                    last = seen;
                }
                require(slowest > 1.5f, $"Lenken mit {steer} rad/s bremst die Drehung auf {slowest:0.0} rad/s ({rate} Bilder/s)");
                require(Mathf.Abs(Mathf.DeltaAngle(last * Mathf.Rad2Deg, turn * Mathf.Rad2Deg)) < 1, $"Nach dem Sprung schaut die Figur nicht nach vorne (Lenken {steer})");
                require(total > 4, $"Mit Lenken {steer} dreht sich die Figur nur {total * Mathf.Rad2Deg:0} Grad");
            }
        Set("boosting", false);
        Set("hopping", false);
        Set("spinStart", -99f);
        Set("clock", clock);
        Set("bodyFace", face);
    }

    // ---------------------------------------------------------------- Roboter und Editor

    /// <summary>Die Faust der Figur erreicht den Würfel, auch wenn sie anders herum steht oder der Bauch höher ist.</summary>
    static void CheckPalm(Action<bool, string> require)
    {
        float hit = (float)Of(cfg, "botPunchHit");
        object kept = Of(cfg, "botBelly");
        foreach (float belly in new[] { (float)kept, 1.7f, 2.6f })
        foreach (float turn in new[] { 0f, 3.14f })
        {
            Put(cfg, "botBelly", belly);
            OpenEditor();
            Set("turnAngle", turn);
            Tick(1);
            Call("SmashButton");
            Tick(hit);
            require(Draws(), "Die Figur lässt sich beim Schlag nicht zeichnen");
            float gap = Vector3.Distance(((Vector3[])Get("ropeHands"))[0], (Vector3)Get("punchSpot"));
            require(gap < .35f, $"Die Faust bleibt {gap:0.00} m vor dem Würfel (Bauch {belly}, Drehung {turn})");
            Tick(1);
        }
        Put(cfg, "botBelly", kept);
        Set("turnAngle", 0f);
    }

    static void CheckStatic(Action<bool, string> require)
    {
        OpenEditor();
        Set("headOut", 0f); // das Rauschen gehört zum Gesicht auf dem Rumpf
        int noise = 0,
            eyes = 0;
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            noise += id.StartsWith("botNoise") || id.StartsWith("botCalm") ? 1 : 0;
            eyes += id == "botEye" ? 1 : 0;
        };
        (int, int) Look(float after)
        {
            Set("joltTime", after);
            noise = eyes = 0;
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
            Draws();
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
            return (noise, eyes);
        }
        float time = (float)Of(cfg, "botStaticTime");
        foreach (bool flash in new[] { true, false })
        {
            Set("flashes", flash);
            require(Look(.02f) == (1, 0), "Gleich nach dem Schlag fehlt das Rauschen");
            require(Look(time * .8f) == (1, 2), "Das Gesicht kommt nicht durch das Rauschen zurück");
            require(Look(time + .05f) == (0, 2), "Das Rauschen hört nicht auf");
        }
        Set("flashes", true);
        Put(cfg, "botStaticTime", 0f);
        require(Look(0) == (0, 2), "Der Regler schaltet das Rauschen nicht ab");
        Put(cfg, "botStaticTime", time);
        Set("joltTime", 99f);
        Set("headOut", 1f);
    }

    static void CheckRandomLook(Action<bool, string> require)
    {
        OpenEditor();
        string[] traits = { "characterGender", "characterSkinTone", "characterHairStyle", "characterHairTone", "characterPack" };
        float kept = (float)Of(cfg, "randomLook");
        foreach (float automatic in new[] { 1f, 0f })
        {
            Put(cfg, "randomLook", automatic);
            for (int i = 0; i < 20; i++)
            {
                Tick(.6f);
                var before = new int[traits.Length];
                for (int k = 0; k < traits.Length; k++)
                    before[k] = (int)(k == 0 ? Property("ChosenGender") : Get(traits[k]));
                Call("RandomLookPressed");
                int changed = 0;
                for (int k = 0; k < traits.Length; k++)
                    changed += (int)(k == 0 ? Property("ChosenGender") : Get(traits[k])) != before[k] ? 1 : 0;
                require(changed >= 3, $"Der Zufallsknopf ändert nur {changed} Merkmale");
                require((float)Get("punchTime") >= 0, "Die Figur schlägt beim Zufall nicht zu");
            }
        }
        Put(cfg, "randomLook", kept);
        Tick(1);
    }

    /// <summary>Bilder: Schlag mit Rauschen, Editorfenster und Schrittfolgen von der Seite.</summary>
    public static void ShowGaitAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        void Keep(string name)
        {
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        try
        {
            GaitWorld("FernGait");
            OpenEditor();
            Tick(1);
            Call("SmashButton");
            Call("TickCapsule", .02f);
            Keep("schlag_1");
            for (int i = 0; i < 3; i++)
                Call("TickCapsule", .02f);
            Keep("schlag_2");
            Tick(.24f);
            Keep("schlag_3");
            Debug.Log("FernGait: Bilder fertig");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
