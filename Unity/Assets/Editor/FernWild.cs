using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft Besiegen, Eingraben und Auftauchen aller Tiere, die Krabben im Hinterhalt, kletternde und schwingende Affen,
/// sitzende Papageien und das sichtbare Seil. FernCheck.Run ruft Check auf.
/// Einzeln: -executeMethod FernWild.CheckAlone. Bilder: -executeMethod FernWild.Run mit FERN_OUT = Zielordner, FERN_ONLY = Teile der Namen (optional).
/// </summary>
public static class FernWild
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 60;

    static Fernlicht game;
    static Action<float> wildlife;

    static void Open()
    {
        FernBlows.Open();
        game = FernBlows.game;
        wildlife =
            (Action<float>)
                Delegate.CreateDelegate(
                    typeof(Action<float>),
                    game,
                    typeof(Fernlicht).GetMethod("Wildlife", Any)
                );
    }

    internal static void Check(Action<bool, string> expect)
    {
        Open();
        try
        {
            UnityEngine.Random.InitState(5);
            CheckBurrow(expect);
            CheckCrabs(expect);
            CheckMonkeys(expect);
            CheckParrots(expect);
            CheckCarrier(expect);
        }
        finally
        {
            FernBlows.Close();
        }
    }

    /// <summary>Nur diese Prüfung, ohne den Rest von FernCheck: -executeMethod FernWild.CheckAlone.</summary>
    public static void CheckAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            Check(
                (good, what) =>
                {
                    if (good)
                        return;
                    wrong++;
                    Debug.LogError("FernWild: " + what);
                }
            );
        }
        finally
        {
            restore();
        }
        Debug.Log("FernWild: " + (wrong == 0 ? "alles in Ordnung" : wrong + " Fehler"));
    }

    // ---------------------------------------------------------------- Regeln

    static void CheckBurrow(Action<bool, string> expect)
    {
        var done = new HashSet<string>();
        foreach (object e in new ArrayList((IList)Get("creatures")))
        {
            string id = (string)Of(e, "id");
            if (Of(e, "night") != null || !done.Add(id))
                continue;
            int zone = (int)Call("Zone", Of(e, "x"), Of(e, "z"));
            Fresh(e);
            Vector3 home = At(e);
            Stand(home.x - 3, home.z);
            Run(.1f);
            Beat(e, 6);
            float gap = Away(e);
            Run(1.3f);
            expect(
                Away(e) > gap + .8f,
                $"{id}: flieht nicht, {gap:0.0} auf {Away(e):0.0} m, {home} jetzt {At(e)} Rand {Call("Edge", home.x, home.z)} swerve {Of(e, "swerve")}"
            );
            expect((float)Call("BurrowOf", e) < .2f, id + ": gräbt sich schon auf der Flucht ein");
            Run(1.95f);
            expect((float)Call("BurrowOf", e) >= 1, id + ": ist nach der Niederlage noch da");
            Vector3 left = At(e);
            float last = 1;
            bool smooth = true;
            for (int i = 0; i < 480 && (float)Of(e, "health") <= 0; i++)
            {
                Run(Step);
                float now = (float)Call("BurrowOf", e);
                smooth &= now <= last + .001f && last - now < .05f;
                last = now;
            }
            expect((float)Of(e, "health") > 0, id + ": kehrt nicht zurück");
            expect(smooth, id + ": erscheint ruckartig");
            expect(
                (int)Call("Zone", Of(e, "x"), Of(e, "z")) == zone,
                id + ": erscheint im falschen Biom"
            );
            if (id != "fish" && id != "shark")
                expect((At(e) - left).magnitude > 3, id + ": erscheint, wo es verschwand");
        }
    }

    static void CheckCrabs(Action<bool, string> expect)
    {
        // Nur diese umzingeln die Figur, die drei übrigen leben sichtbar an ihrem Platz
        var crabs = new List<object>();
        for (int i = 21; i < 29; i++)
            crabs.Add(((IList)Get("creatures"))[i]);
        Stand(0, 0);
        Set("siege", false);
        Call("ReviveAll");
        Run(.1f);
        foreach (object e in crabs)
            expect(
                (float)Call("BurrowOf", e) >= 1,
                "Krabbe: wartet sichtbar außerhalb des Wasserbioms"
            );
        Vector2 shore = Middle(4);
        Stand(shore.x, shore.y);
        Run(Step);
        foreach (object e in crabs)
            expect(
                (float)Call("BurrowOf", e) > .9f,
                "Krabbe: steht beim Betreten des Bioms plötzlich da"
            );
        Run(6);
        int up = 0;
        foreach (object e in crabs)
            up += (float)Of(e, "health") > 0 ? 1 : 0;
        expect(up == crabs.Count, $"Krabben: nur {up} von {crabs.Count} graben sich aus");
    }

    static void CheckMonkeys(Action<bool, string> expect)
    {
        // Reihum, denn nicht jeder hat zwei Bäume in Reichweite
        var all = new List<object>();
        foreach (object e in (IList)Get("creatures"))
            if ((string)Of(e, "id") == "monkey")
                all.Add(e);
        object monkey = all[0];
        Put(Get("cfg"), "monkeySwing", 1f);
        Stand(0, 0);
        var seen = new HashSet<int>();
        float jump = 0,
            deepest = 0;
        string jumpAt = "",
            deepAt = "";
        for (int round = 0; round < 9 && seen.Count < 8; round++)
        {
            monkey = all[round % all.Count];
            Fresh(monkey);
            // Im ersten Schritt nach dem Zurücksetzen schiebt die Kollision ihn vom Baum an seinem Heimatplatz weg
            Put(monkey, "playPause", 1f);
            Run(Step);
            Put(monkey, "playPause", 0f);
            Vector3 before = At(monkey);
            for (float t = 0; t < 50; t += Step)
            {
                // Die Figur bleibt außer Reichweite
                Set("x", Mathf.Clamp(before.x + 20, -50, 50));
                Set("z", Mathf.Clamp(before.z + 20, -50, 50));
                Run(Step);
                Vector3 now = At(monkey);
                int play = (int)Of(monkey, "play");
                seen.Add(play);
                if (play > 1)
                    Most(ref jump, (now - before).magnitude, ref jumpAt, play, monkey);
                Most(ref deepest, (float)Call("H", now.x, now.z) - now.y, ref deepAt, play, monkey);
                before = now;
            }
            if (round == 5)
                Put(Get("cfg"), "monkeySwing", 0f);
        }
        for (int play = 1; play <= 7; play++)
            expect(seen.Contains(play), "Affe: Abschnitt " + play + " kommt nie vor");
        expect(
            jump < 14 * Step,
            $"Affe: springt beim Klettern {jump:0.00} m in einem Schritt, {jumpAt}"
        );
        expect(
            deepest < .35f,
            $"Affe: gerät beim Klettern {deepest:0.00} m unter den Boden, {deepAt}"
        );
        Put(Get("cfg"), "monkeySwing", .65f);
        // Vom Baum aus greift er an, sobald die Figur in seine Nähe kommt
        Fresh(monkey);
        Put(monkey, "playPause", 0f);
        for (int i = 0; i < 6000 && (int)Of(monkey, "play") != 4; i++)
            Run(Step);
        Vector3 aloft = At(monkey);
        expect((int)Of(monkey, "play") == 4, "Affe: hängt nicht");
        Stand(aloft.x + 1.4f, aloft.z); // am Tag bemerkt er die Figur erst aus der Nähe
        Run(2.5f);
        expect(
            (int)Of(monkey, "play") == 0 && (bool)Of(monkey, "angry"),
            $"Affe: greift vom Baum aus nicht an, Abschnitt {Of(monkey, "play")} wütend {Of(monkey, "angry")} Heimat {Of(monkey, "ox"):0} {Of(monkey, "oz"):0} hier {aloft.x:0} {aloft.z:0} Abstand {Away(monkey):0.0} Höhe {At(monkey).y:0.0} Biom {Get("biome")}"
        );
    }

    /// <summary>Merkt sich den größten Wert und den Abschnitt des Affen dazu.</summary>
    static void Most(ref float most, float value, ref string where, int play, object monkey)
    {
        if (value <= most)
            return;
        most = value;
        where = $"Abschnitt {play} nach {Of(monkey, "playTime"):0.00} s";
    }

    static void CheckParrots(Action<bool, string> expect)
    {
        Stand(0, 0);
        int sitting = 0;
        float jump = 0;
        var before = new Vector3[7];
        var birds = (IList)Get("birds");
        for (int i = 0; i < 60 * 60; i++)
        {
            Run(Step);
            for (int k = 0; k < 7; k++)
            {
                if ((float)Call("PerchPart", k) >= 1)
                    sitting++;
                Vector3 now = At(birds[k]);
                if (i > 0)
                    jump = Mathf.Max(jump, (now - before[k]).magnitude);
                before[k] = now;
            }
        }
        expect(sitting > 60 * 60, "Papageien sitzen kaum auf Ästen");
        expect(jump < 32 * Step, $"Papagei: springt {jump:0.00} m in einem Schritt");
    }

    static void CheckCarrier(Action<bool, string> expect)
    {
        Set("ropes", 0);
        Set("ropeDropped", false);
        Set("ropeCarrier", null);
        Call("ReviveAll");
        Stand(0, 0);
        Run(Step);
        object carrier = Get("ropeCarrier");
        expect(carrier != null, "Seil: kein Affe trägt es");
        foreach (object e in (IList)Get("creatures"))
            if ((string)Of(e, "id") == "monkey" && e != carrier)
                Beat(e, 60);
        Run(Step * 2);
        expect(!(bool)Get("ropeDropped"), "Seil: ein Affe ohne Seil lässt eins fallen");
        Beat(carrier, 60);
        Run(Step * 2);
        expect(
            (bool)Get("ropeDropped") && Get("ropeCarrier") == null,
            "Seil: der Affe mit dem Seil verliert es nicht"
        );
        Set("ropeDropped", false);
    }

    // ---------------------------------------------------------------- Bilder

    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            only = Environment.GetEnvironmentVariable("FERN_ONLY") ?? "";
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            Open();
            bool Wanted(string name) =>
                only == "" || Array.Exists(only.Split(','), part => name.Contains(part));
            var done = new HashSet<string>();
            foreach (object e in new ArrayList((IList)Get("creatures")))
            {
                string id = (string)Of(e, "id");
                if (Of(e, "night") != null || !done.Add(id) || !Wanted("dig_" + id))
                    continue;
                Fresh(e);
                Vector3 home = At(e);
                Stand(home.x - 2.4f, home.z);
                Run(.1f);
                var strip = new List<Color[]>();
                strip.Add(Shoot(e, 5));
                Beat(e, 5.2f);
                for (int i = 0; i < 11; i++)
                {
                    Run(.27f);
                    strip.Add(Shoot(e, 5));
                }
                Run(.4f);
                for (int i = 0; i < 4; i++)
                {
                    Run(.42f);
                    strip.Add(Shoot(e, 5));
                }
                FernBlows.WriteStrip(Path.Combine(target, "dig_" + id + ".png"), strip);
                Debug.Log("FernWild: " + id);
            }
            if (Wanted("monkey_climb"))
                ShowMonkey(target);
            if (Wanted("monkey_vine"))
                ShowVine(target);
            if (Wanted("parrot_perch"))
                ShowParrots(target);
            if (Wanted("loot"))
                ShowLoot(target);
            if (Wanted("angry"))
                ShowAngry(target);
        }
        finally
        {
            FernBlows.Close();
            restore();
        }
    }

    static void ShowMonkey(string target)
    {
        object monkey = Find("monkey");
        Put(Get("cfg"), "monkeySwing", 1f);
        Put(Get("cfg"), "monkeyHang", 1.5f);
        Fresh(monkey);
        Put(monkey, "playPause", 0f);
        Set("ropeCarrier", monkey);
        Vector3 home = At(monkey);
        Stand(Mathf.Clamp(home.x + 24, -50, 50), Mathf.Clamp(home.z + 24, -50, 50));
        for (int i = 0; i < 3000 && (int)Of(monkey, "play") != 2; i++)
            Run(Step);
        var strip = new List<Color[]>();
        for (int i = 0; i < 40; i++)
        {
            strip.Add(Shoot(monkey, 6.5f, (float)Of(monkey, "playTurn") + 1.3f));
            Run((int)Of(monkey, "play") == 5 ? .12f : .3f);
        }
        FernBlows.WriteStrip(Path.Combine(target, "monkey_climb.png"), strip);
    }

    /// <summary>Nah am Affen: an der Liane und kopfüber schlafend.</summary>
    static void ShowVine(string target)
    {
        object monkey = Find("monkey");
        Put(Get("cfg"), "monkeySwing", 1f);
        Put(Get("cfg"), "monkeyHang", .3f);
        Fresh(monkey);
        Put(monkey, "playPause", 0f);
        Vector3 home = At(monkey);
        Stand(Mathf.Clamp(home.x + 24, -50, 50), Mathf.Clamp(home.z + 24, -50, 50));
        for (int i = 0; i < 9000 && (int)Of(monkey, "play") != 5; i++)
            Run(Step);
        var strip = new List<Color[]>();
        for (int i = 0; i < 16; i++)
        {
            strip.Add(Shoot(monkey, i < 8 ? 3 : 4.5f, (float)Of(monkey, "dir") + 1.57f));
            Run(.09f);
        }
        Set("ending", 3);
        Set("dayMode", 2);
        Fresh(monkey);
        Put(monkey, "playPause", 0f);
        for (int i = 0; i < 9000; i++)
        {
            Set("daylight", 0f);
            Run(Step);
            if ((float)Of(Of(monkey, "mood"), "sleep") > .95f && (int)Of(monkey, "play") == 4)
                break;
        }
        for (int i = 0; i < 8; i++)
        {
            strip.Add(Shoot(monkey, 2.2f, (float)Of(monkey, "dir") + i * .8f));
            for (int k = 0; k < 40; k++)
            {
                Set("daylight", 0f);
                Run(Step);
            }
        }
        Set("dayMode", 1);
        FernBlows.WriteStrip(Path.Combine(target, "monkey_vine.png"), strip);
    }

    static void ShowParrots(string target)
    {
        Stand(0, 0);
        var strip = new List<Color[]>();
        var birds = (IList)Get("birds");
        for (int i = 0; i < 60 * 60 && strip.Count < 8; i++)
        {
            Run(Step);
            for (int k = 0; k < 7 && i % 200 == 0 && strip.Count < 8; k++)
                if ((float)Call("PerchPart", k) > .4f)
                    strip.Add(ShootAt(At(birds[k]), 3, k, -.35f));
        }
        FernBlows.WriteStrip(Path.Combine(target, "parrot_perch.png"), strip);
    }

    static void ShowLoot(string target)
    {
        object monkey = Find("monkey"),
            ape = Find("gorilla");
        var strip = new List<Color[]>();
        foreach (object e in new[] { monkey, ape })
        {
            Fresh(e);
            Vector3 home = At(e);
            Stand(home.x - 6, home.z);
            Set("ropeCarrier", monkey);
            strip.Add(Shoot(e, 4, 2.4f));
            Beat(e, 60);
            Run(1.2f);
            Vector3 drop = (Vector3)Get(e == monkey ? "ropeDrop" : "bootsDrop");
            for (int i = 0; i < 3; i++)
            {
                Run(.7f);
                strip.Add(ShootAt(drop + Vector3.up * .5f, 3.2f, 1));
            }
        }
        FernBlows.WriteStrip(Path.Combine(target, "loot.png"), strip);
    }

    static void ShowAngry(string target)
    {
        var strip = new List<Color[]>();
        var done = new HashSet<string>();
        foreach (object e in new ArrayList((IList)Get("creatures")))
        {
            string id = (string)Of(e, "id");
            if (Of(e, "night") != null || !done.Add(id))
                continue;
            Fresh(e);
            Vector3 home = At(e);
            Stand(home.x - 2, home.z);
            Call("SetAnimalGlow", id);
            foreach (float angry in new[] { 0f, 1f })
            {
                object look = Of(e, "look");
                Put(look, "angry", angry);
                Put(e, "look", look);
                strip.Add(
                    Shoot(
                        e,
                        id == "gorilla" || id == "bear" || id == "brownBear" || id == "fireDino"
                            ? 4.2f
                            : 2.4f,
                        (float)Of(e, "dir") + .45f
                    )
                );
            }
        }
        FernBlows.WriteStrip(Path.Combine(target, "angry.png"), strip);
    }

    /// <summary>Bild eines Tiers aus der Entfernung far, turn ist die Seite der Kamera.</summary>
    static Color[] Shoot(object e, float far, float turn = 3.5f) =>
        ShootAt(At(e) + Vector3.up * .6f, far, turn);

    static Color[] ShootAt(Vector3 middle, float far, float turn, float lift = .22f)
    {
        Vector3 eye = middle + new Vector3(Mathf.Sin(turn), lift, Mathf.Cos(turn)) * far;
        eye.y = Mathf.Max(eye.y, (float)Call("H", eye.x, eye.z) + .4f);
        Vector3 way = middle - eye;
        float ang = Mathf.Atan2(way.x, way.z),
            down = -Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude);
        Call("CameraPose");
        Set("cx", eye.x);
        Set("cz", eye.z);
        Set("cy", eye.y);
        Set("daylight", 1f);
        Set("ang", ang);
        Call("Illuminate");
        Call("View", eye.x, eye.y, eye.z, ang, down, 0f, 42f);
        Call("Obj", "sky", eye.x, eye.y, eye.z, 0f, 1f);
        foreach (object land in (IList)Get("lands"))
            Call("Obj", Of(land, "id"), 0f, 0f, 0f, Of(land, "a"), 1f);
        foreach (object thing in (IList)Get("props"))
            if (
                Mathf.Abs((float)Of(thing, "x") - middle.x) < 14
                && Mathf.Abs((float)Of(thing, "z") - middle.z) < 14
            )
                Call(
                    "Obj",
                    Of(thing, "id"),
                    Of(thing, "x"),
                    Of(thing, "y"),
                    Of(thing, "z"),
                    Of(thing, "a"),
                    Of(thing, "s")
                );
        Call("Fauna");
        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(FernBlows.Wide, FernBlows.High, 24);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.targetTexture = screen;
        camera.aspect = FernBlows.Wide / (float)FernBlows.High;
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(FernBlows.Wide, FernBlows.High, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, FernBlows.Wide, FernBlows.High), 0, 0);
        Color[] pixels = image.GetPixels();
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
        return pixels;
    }

    // ---------------------------------------------------------------- Helfer

    static void Run(float seconds)
    {
        for (float t = 0; t < seconds - .0001f; t += Step)
        {
            Set("state", 1);
            Set("fade", 0f);
            Set("life", 1000f);
            Set("invul", 0f);
            Set("clock", (float)Get("clock") + Step);
            wildlife(Step);
        }
    }

    static void Stand(float a, float c)
    {
        Set("x", a);
        Set("z", c);
        Set("y", (float)Call("H", a, c));
        Set("grounded", true);
        Set("biome", (int)Call("Zone", a, c));
    }

    static void Fresh(object e)
    {
        Call("Revive", ((IList)Get("creatures")).IndexOf(e));
        Put(e, "respawn", 0f);
        Put(e, "looted", false);
        if ((string)Of(e, "id") == "crab")
            Set("siege", true); // sonst wartet sie im Boden
    }

    static void Beat(object e, float respawn)
    {
        Put(e, "health", 0f);
        Put(e, "death", 3.24f);
        Put(e, "respawn", respawn);
        Put(e, "wind", 0f);
        Put(e, "recovery", 0f);
    }

    /// <summary>Freie Stelle an Land in der Mitte eines Bioms.</summary>
    static Vector2 Middle(int zone)
    {
        for (int i = 0; i < 5000; i++)
        {
            float a = UnityEngine.Random.Range(-170f, 170f),
                c = UnityEngine.Random.Range(-170f, 170f);
            if (
                (int)Call("Zone", a, c) == zone
                && (float)Call("Edge", a, c) < -25
                && (float)Call("H", a, c) > .3f
            )
                return new Vector2(a, c);
        }
        throw new Exception("Kein Platz in Biom " + zone);
    }

    static float Away(object e) =>
        new Vector2(
            (float)Of(e, "x") - (float)Get("x"),
            (float)Of(e, "z") - (float)Get("z")
        ).magnitude;

    static Vector3 At(object e) =>
        new Vector3((float)Of(e, "x"), (float)Of(e, "y"), (float)Of(e, "z"));

    static object Find(string id)
    {
        foreach (object e in (IList)Get("creatures"))
            if ((string)Of(e, "id") == id)
                return e;
        throw new Exception("Kein Tier " + id);
    }

    static FieldInfo Field(object target, string name) =>
        target.GetType().GetField(name, Any)
        ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Of(object target, string name) => Field(target, name).GetValue(target);

    static void Put(object target, string name, object value) =>
        Field(target, name).SetValue(target, value);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static object Call(string name, params object[] args) =>
        typeof(Fernlicht).GetMethod(name, Any).Invoke(game, args);
}
