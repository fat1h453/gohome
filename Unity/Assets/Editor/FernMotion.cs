using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Misst die Geh- und Laufbewegung der Spielfigur: Anlaufen, Anhalten, Hin- und Herlaufen, Kurven.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernMotion.Run -logFile motion.log
/// Umgebungsvariable FERN_OUT (freiwillig): Zielordner für Bildstreifen von der Seite, ein Bild alle 1/15 Sekunde.
/// Ausgabe je Ablauf: kürzester Schritt, höchstes Fußtempo und höchste Fußbeschleunigung, größter Winkel zwischen
/// Fuß und Becken, höchstes Drehtempo des Knies.
/// </summary>
public static class FernMotion
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;
    const int Wide = 150,
        High = 210; // Größe eines Bildes im Streifen

    static Fernlicht game;

    // Ablauf: Dauer in Sekunden, Richtung a/b, rennen, schleichen, zielen
    class Leg
    {
        public float time,
            a,
            b;
        public bool run,
            low,
            aim;
    }

    static Leg L(float time, float a, float b = 0, bool run = false, bool aim = false) =>
        new Leg
        {
            time = time,
            a = a,
            b = b,
            run = run,
            aim = aim,
        };

    static readonly Dictionary<string, Leg[]> Plans = new Dictionary<string, Leg[]>
    {
        ["walk"] = new[] { L(.3f, 0), L(3, 1) },
        ["startstop"] = new[] { L(.3f, 0), L(.8f, 1), L(.7f, 0), L(.45f, 1), L(.7f, 0) },
        ["backforth"] = new[] { L(.3f, 0), L(.9f, 1), L(.9f, -1), L(.75f, 1), L(.75f, -1) },
        ["quickturns"] = new[] { L(.4f, 1), L(.35f, -1), L(.35f, 1), L(.35f, -1), L(.8f, 1) },
        ["sprint"] = new[] { L(.3f, 0), L(2.4f, 1, 0, true), L(.8f, 0) },
        ["sprintturns"] = new[] { L(1, 1, 0, true), L(1, -1, 0, true), L(1, 1, 0, true) },
        ["corners"] = new[] { L(.8f, 1), L(.8f, 0, 1), L(.8f, -1), L(.8f, 0, -1) },
        ["aimstrafe"] = new[] { L(.8f, 1, 0, false, true), L(.8f, -1, 0, false, true) },
    };

    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        if (!string.IsNullOrEmpty(target))
            Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernMotion").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            foreach (var plan in Plans)
                Play(plan.Key, plan.Value, target);
        }
        finally
        {
            restore();
        }
    }

    static void Play(string name, Leg[] legs, string target)
    {
        Set("state", 1);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("safeX", 6f);
        Set("safeZ", -14f);
        Set("safeYaw", 0f);
        Call("Spawn");
        Set("fade", 0f);
        Set("bodyClock", -1f); // Zeitsprung, die Haltung beginnt neu
        var feet = (Array)Get("feet");
        var old = new Vector3[2];
        var oldSpeed = new Vector3[2];
        var knee = new float[2];
        var began = new float[2];
        float time = 0,
            fastest = 0,
            hardest = 0,
            shortest = 9,
            twist = 0,
            bend = 0,
            nextShot = 0;
        int frames = 0,
            steps = 0;
        var strip = new List<Color[]>();
        foreach (Leg leg in legs)
            for (float t = 0; t < leg.time; t += Step)
            {
                Call(
                    "InputFrame",
                    leg.a,
                    leg.b,
                    0f,
                    0f,
                    leg.run,
                    leg.low,
                    false,
                    false,
                    false,
                    false,
                    leg.aim
                );
                Set("life", 100f);
                Set("invul", 9f);
                Call("Sim", Step);
                float x = (float)Get("x"),
                    y = (float)Get("y"),
                    z = (float)Get("z");
                Call("UpdateBody", x, y, z, (float)Get("dir"));
                Call("SolveLegs", y);
                float heading = (float)Get("bodyFace") + (float)Of(Get("hipTurn"), "at");
                for (int i = 0; i < 2; i++)
                {
                    object foot = feet.GetValue(i);
                    var at = (Vector3)Of(foot, "at");
                    Vector3 speed = (at - old[i]) / Step;
                    float shin = (float)Of(foot, "shin") - (float)Of(foot, "thigh");
                    bool swinging = (bool)Of(foot, "swinging");
                    if (frames > 10)
                    {
                        fastest = Mathf.Max(fastest, new Vector2(speed.x, speed.z).magnitude);
                        hardest = Mathf.Max(hardest, (speed - oldSpeed[i]).magnitude / Step);
                        twist = Mathf.Max(
                            twist,
                            Mathf.Abs(
                                Mathf.DeltaAngle(
                                    (float)Of(foot, "yaw") * Mathf.Rad2Deg,
                                    heading * Mathf.Rad2Deg
                                )
                            )
                        );
                        bend = Mathf.Max(bend, Mathf.Abs(shin - knee[i]) / Step);
                    }
                    if (swinging && began[i] <= 0)
                        began[i] = time;
                    else if (!swinging && began[i] > 0)
                    {
                        shortest = Mathf.Min(shortest, time - began[i]);
                        steps++;
                        began[i] = 0;
                    }
                    old[i] = at;
                    oldSpeed[i] = speed;
                    knee[i] = shin;
                }
                frames++;
                time += Step;
                if (!string.IsNullOrEmpty(target) && time >= nextShot)
                {
                    nextShot += 1f / 15;
                    strip.Add(Side(x, y, z));
                }
            }
        Debug.Log(
            string.Format(
                CultureInfo.InvariantCulture,
                "FernMotion: {0,-12} Schritte {1,2}  kürzester {2:0.000} s  Fußtempo {3,5:0.0} m/s  Beschleunigung {4,5:0} m/s²  Fuß gegen Becken {5,4:0}°  Knie {6,4:0.0} rad/s",
                name,
                steps,
                shortest,
                fastest,
                hardest,
                twist,
                bend
            )
        );
        if (strip.Count > 0)
            WriteStrip(Path.Combine(target, "motion_" + name + ".png"), strip);
    }

    /// <summary>Bild der Figur von der Seite. Die Kamera fährt mit, der Boden verschiebt sich darunter.</summary>
    static Color[] Side(float x, float y, float z)
    {
        // Nur Himmel, Boden und Figur, damit keine Pflanze die Beine verdeckt
        Call("Illuminate");
        Call("View", x, y + .85f, z - 4.2f, 0f, 0f, 0f, 30f);
        Call("Obj", "sky", x, y, z, 0f, 1f);
        foreach (object land in (IList)Get("lands"))
            Call("Obj", Of(land, "id"), 0f, 0f, 0f, Of(land, "a"), 1f);
        Call("Person", x, y, z, Get("dir"), 0, false);
        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(Wide, High, 24);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.targetTexture = screen;
        camera.aspect = Wide / (float)High;
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        Color[] pixels = image.GetPixels();
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
        return pixels;
    }

    static void WriteStrip(string file, List<Color[]> strip)
    {
        const int columns = 12;
        int rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(columns * Wide, rows * High, TextureFormat.RGB24, false);
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(
                i % columns * Wide,
                (rows - 1 - i / columns) * High,
                Wide,
                High,
                strip[i]
            );
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    static object Of(object target, string name) =>
        (
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht")
        ).GetValue(target);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) =>
        typeof(Fernlicht).GetField(name, Any).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
