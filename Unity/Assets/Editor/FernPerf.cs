using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Misst, was die Sichtweiten der Debug-Seite Distance kosten: Zeit je Bild bei 1280x800 in allen Biomen, einmal mit
/// den früheren festen Werten und einmal mit den Vorgaben. Dauert etwa eine halbe Minute.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernPerf.Run -logFile perf.log
/// </summary>
public static class FernPerf
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static readonly (string name, float before)[] Distances =
    {
        ("lodDetail", 30),
        ("lodShadow", 14),
        ("seeShadow", 50),
        ("seeProps", 91),
        ("seeGrass", 57),
        ("seeLand", 153),
        ("seeSky", 325),
        ("seeDecor", 1),
        ("decorLimit", 24),
        ("seeEffects", 28),
        ("seeAnimals", 66),
        ("seeEyes", 30),
        ("seePeople", 85),
        ("seeLamps", 25),
    };

    static Fernlicht game;

    public static void Run()
    {
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernPerf").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Set("fade", 0f);
            object cfg = Get("cfg");
            FieldInfo Field(string name) => cfg.GetType().GetField(name, Any);
            var after = new float[Distances.Length];
            for (int i = 0; i < after.Length; i++)
                after[i] = (float)Field(Distances[i].name).GetValue(cfg);
            var screen = new RenderTexture(1280, 800, 24);
            for (int biome = 0; biome < 5; biome++)
            {
                // Die Tiere stehen in ihrem Biom, dort ist auch die Landschaft typisch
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
                    break;
                }
                var spent = new double[2];
                // Abwechselnd messen, damit Aufwärmen und Takt beide Seiten gleich treffen
                for (int round = 0; round < 6; round++)
                for (int side = 0; side < 2; side++)
                {
                    for (int i = 0; i < after.Length; i++)
                        Field(Distances[i].name)
                            .SetValue(cfg, side == 0 ? Distances[i].before : after[i]);
                    double time = Measure(screen);
                    if (round > 0)
                        spent[side] += time / 5;
                }
                // Dieselbe Runde mit vollem Wetter, Böe und Gewitter des Bioms
                string[] shares = { "", "leaf", "dust", "snow", "tide" };
                if (biome > 0)
                    Set(shares[biome], 1f);
                Set("gustLevel", 1f);
                double stormy = 0;
                for (int round = 0; round < 6; round++)
                {
                    double time = Measure(screen);
                    if (round > 0)
                        stormy += time / 5;
                }
                if (biome > 0)
                    Set(shares[biome], 0f);
                Set("gustLevel", 0f);
                Debug.Log($"FernPerf: Biom {biome}  mit Wetter {stormy:0.00} ms je Bild");
                Debug.Log(
                    $"FernPerf: Biom {biome}  frühere Werte {spent[0]:0.00} ms  Vorgaben {spent[1]:0.00} ms je Bild"
                );
            }
            MeasureStage(screen);
            UnityEngine.Object.DestroyImmediate(screen);
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Verregneter Schrottplatz, Highway und Stadt vom Motorrad aus.</summary>
    static void MeasureStage(RenderTexture screen)
    {
        Call("ChapterJump", 17);
        object cfg = Get("cfg");
        float Value(string name) => (float)cfg.GetType().GetField(name, Any).GetValue(cfg);
        Type stages = typeof(Fernlicht).GetNestedType("Bike", Any);
        float Line(string name) => (float)typeof(Fernlicht).GetProperty(name, Any).GetValue(game);
        for (int place = 0; place < 3; place++)
        {
            string name = place == 0 ? "Schrottplatz" : place == 1 ? "Highway" : "Stadt";
            Set("bike", Enum.Parse(stages, place == 0 ? "Ride" : place == 1 ? "Highway" : "City"));
            float z = place == 0 ? Value("bikeSpotZ") : place == 1 ? Line("CityZ") - 90 : Line("CityZ") + 20;
            Set("bikeAt", new Vector3(Value("bikeSpotX"), 0, z));
            Set("bikeTurn", 0f);
            Set("yardSoak", place == 0 ? 1f : 0f);
            Set("cityGlow", place == 2 ? 1f : 0f);
            Call("MixYardWeather", 0f);
            Call("SitOnBike");
            double spent = 0;
            for (int round = 0; round < 6; round++)
            {
                double time = Measure(screen);
                if (round > 0)
                    spent += time / 5;
            }
            Debug.Log($"FernPerf: {name}  {spent:0.00} ms je Bild");
        }
    }

    /// <summary>Mittlere Zeit je Bild bei einer vollen Drehung, einschließlich Warten auf die Grafikkarte.</summary>
    static double Measure(RenderTexture screen)
    {
        const int frames = 24;
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            Set("yaw", i * 6.2831853f / frames);
            Call("DrawScene", 1.6f);
            Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
            camera.Render();
            RenderTexture.active = screen;
            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        }
        double time = watch.Elapsed.TotalMilliseconds / frames;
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
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
