using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Vergleicht die volle mit der einfachen Grafik (Rendering/Fernlicht.Quality.cs), ohne ein Tablet zu brauchen:
/// Rechenzeit für Simulation und Zeichenbefehle, Speicher je Bild und die Kosten der Bildpunkte. Die Millisekunden
/// gelten für den Entwicklungsrechner, auf andere Geräte übertragbar ist nur das Verhältnis. Dauert unter einer Minute.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernPhone.Run -logFile phone.log
/// </summary>
public static class FernPhone
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const int Frames = 24,
        Rounds = 4;

    static Fernlicht game;
    static readonly Dictionary<string, MethodInfo> found = new Dictionary<string, MethodInfo>();

    public static void Run()
    {
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernPhone").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Set("fade", 0f);
            var tiny = new RenderTexture(64, 40, 24);
            var large = new RenderTexture(3840, 2400, 24);
            const float million = (3840 * 2400 - 64 * 40) / 1e6f;
            string[] shares =  { "", "leaf", "dust", "snow", "tide" },
                extra =  { "Drachenflug", "Ritterburg" };
            for (int biome = 0; biome < 7; biome++)
            {
                if (biome < 5)
                    GoTo(biome);
                else if (biome == 5)
                {
                    // Hoch über der Insel, dort ist am meisten zu sehen
                    GoTo(0);
                    Set("invul", 999f);
                    Call("CallDragon");
                    for (int i = 0; i < 1300; i++)
                        Call("Sim", 1f / 90);
                }
                else
                {
                    Call("ResetDragon");
                    Call("JumpToRealm");
                    for (int i = 0; i < 90; i++)
                        Call("Sim", 1f / 90);
                }
                if (biome > 0 && biome < 5)
                    Set(shares[biome], 1f);
                var scene = new double[2]; // Aufbau eines Bildes ohne Grafikkarte
                var small = new double[2]; // ganzes Bild, fast ohne Bildpunkte
                var full = new double[2]; // ganzes Bild mit 9 Millionen Bildpunkten
                var memory = new double[2];
                for (int round = 0; round < Rounds; round++)
                for (int lite = 0; lite < 2; lite++)
                {
                    Set("liteGraphics", lite == 1);
                    Call("ApplyQuality");
                    Measure(tiny, 4, out _, out _); // Umschalten nicht mitmessen
                    double a = Measure(tiny, Frames, out double build, out double bytes),
                        b = Measure(large, Frames, out _, out _);
                    if (round == 0)
                        continue;
                    scene[lite] += build / (Rounds - 1);
                    small[lite] += a / (Rounds - 1);
                    full[lite] += b / (Rounds - 1);
                    memory[lite] += bytes / (Rounds - 1);
                }
                if (biome > 0 && biome < 5)
                    Set(shares[biome], 0f);
                for (int lite = 0; lite < 2; lite++)
                    Debug.Log(
                        $"FernPhone: {(biome < 5 ? "Biom " + biome : extra[biome - 5])} {(lite == 1 ? "einfach" : "voll   ")}  Aufbau {scene[lite]:0.00} ms"
                            + $"  Bild ohne Pixel {small[lite]:0.00} ms"
                            + $"  je Million Pixel {(full[lite] - small[lite]) / million:0.000} ms"
                            + $"  Speicher {memory[lite] / 1024:0.0} KB"
                    );
            }
            Call("ResetDragon");
            GoTo(0);
            Set("invul", 999f);
            var watch = Stopwatch.StartNew();
            const int steps = 450;
            for (int i = 0; i < steps; i++)
                Call("Sim", 1f / 90);
            Debug.Log(
                $"FernPhone: Simulation {watch.Elapsed.TotalMilliseconds / steps:0.000} ms je Schritt (90 je Sekunde)"
            );
            foreach (
                string part in new[]
                {
                    "TickWeather",
                    "TickMotes",
                    "TickTerminal",
                    "PassTime",
                    "Travel",
                    "Swarm",
                    "TickBeeLook",
                    "Nearby",
                    "Climate",
                    "Wildlife",
                    "SenseThreat",
                    "TickStar",
                    "TickHost",
                    "RememberStep",
                }
            )
            {
                bool bare = part == "Nearby" || part == "RememberStep";
                watch.Restart();
                for (int i = 0; i < 90; i++)
                    if (bare)
                        Call(part);
                    else
                        Call(part, 1f / 90);
                Debug.Log(
                    $"FernPhone:   {part} {watch.Elapsed.TotalMilliseconds / 90:0.000} ms je Schritt"
                );
            }
            UnityEngine.Object.DestroyImmediate(tiny);
            UnityEngine.Object.DestroyImmediate(large);
        }
        finally
        {
            Shader.DisableKeyword("FERN_LITE");
            restore();
        }
    }

    /// <summary>Stellt die Figur zu einem Tier des Bioms, dort ist auch die Landschaft typisch.</summary>
    static void GoTo(int biome)
    {
        foreach (object animal in (IList)Get("creatures"))
        {
            float a = (float)animal.GetType().GetField("ox").GetValue(animal),
                c = (float)animal.GetType().GetField("oz").GetValue(animal);
            if ((int)Call("Zone", a, c) != biome)
                continue;
            Set("x", a);
            Set("z", c);
            Set("y", (float)Call("H", a, c));
            Set("camY", (float)Get("y"));
            Set("biome", biome);
            return;
        }
    }

    /// <summary>Zeit je Bild bei einer vollen Drehung, einschließlich Warten auf die Grafikkarte.</summary>
    static double Measure(RenderTexture screen, int frames, out double build, out double bytes)
    {
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        var building = new Stopwatch();
        long used = 0;
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            Set("yaw", i * 6.2831853f / frames);
            long start = GC.GetTotalMemory(false);
            building.Start();
            Call("DrawScene", 1.6f);
            building.Stop();
            used += Math.Max(0, GC.GetTotalMemory(false) - start);
            Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
            camera.Render();
            RenderTexture.active = screen;
            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        }
        double time = watch.Elapsed.TotalMilliseconds / frames;
        build = building.Elapsed.TotalMilliseconds / frames;
        bytes = used / (double)frames;
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(pixel);
        return time;
    }

    static object Get(string name) => typeof(Fernlicht).GetField(name, Any).GetValue(game);

    static void Set(string name, object value) =>
        typeof(Fernlicht).GetField(name, Any).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        // Das Suchen dauert länger als mancher Simulationsschritt
        string key = method + args.Length;
        if (found.TryGetValue(key, out MethodInfo known))
            return known.Invoke(game, args);
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return (found[key] = m).Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
