using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Dauertest: spielt viele Welten mit zufälligen Eingaben durch und meldet Ausnahmen und unmögliche Zustände.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernSoak.Run -logFile soak.log
/// Umgebungsvariablen (freiwillig): FERN_SOAK_SECONDS = Laufzeit (50), FERN_SOAK_SEED = erster Seed (1000).
/// </summary>
public static class FernSoak
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;

    static Fernlicht game;
    static readonly Dictionary<string, int> problems = new Dictionary<string, int>();
    static readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();
    static string place; // Seed und Spielzeit für Meldungen

    public static void Run()
    {
        float limit = Setting("FERN_SOAK_SECONDS", 50);
        int seed = (int)Setting("FERN_SOAK_SEED", 1000),
            worlds = 0;
        float played = 0;
        problems.Clear();
        Action restore = FernCheck.BackupSave();
        Application.logMessageReceived += OnLog;
        try
        {
            // Immer mit den Vorgaben spielen, unabhängig von gespeicherten Einstellungen
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernSoak").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalSeconds < limit)
            {
                UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
                Call("RebuildWorld", seed);
                played += PlayWorld(seed, watch, limit);
                worlds++;
                seed++;
            }
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            restore();
        }
        Debug.Log($"FernCheck: Dauertest {worlds} Welten, {played / 60:0} Spielminuten");
        foreach (var problem in problems)
            Debug.Log($"FernCheck: {problem.Value}x {problem.Key}");
        if (problems.Count > 0)
            throw new Exception("FernSoak: " + problems.Count + " Auffälligkeiten");
    }

    /// <summary>Spielt eine Welt: alle 8 Sekunden ein neuer Ort, jede halbe Sekunde neue Eingaben.</summary>
    static float PlayWorld(int seed, Stopwatch watch, float limit)
    {
        var random = new System.Random(seed);
        float Roll(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var sim =
            (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), game, Method("Sim", 1));
        MethodInfo input = Method("InputFrame", 11);
        float time = 0;
        for (int stop = 0; stop < 12 && watch.Elapsed.TotalSeconds < limit; stop++)
        {
            Set("state", 1);
            Set("life", 100f);
            Set("dayMode", 1 + random.Next(2));
            Set("coat", random.Next(2) == 1);
            Set("laser", random.Next(2) == 1);
            Call("ReviveAll");
            int zone = stop % 5;
            float side = Roll(-45, 45),
                depth = zone == 0 ? Roll(-45, 45) : Roll(85, 170);
            float px = zone == 2 ? depth : (zone == 4 ? -depth : side),
                pz = zone == 1 || zone == 0 ? depth : (zone == 3 ? -depth : side);
            Set("safeX", (float)Call("RX", zone, px, pz));
            Set("safeZ", (float)Call("RZ", zone, px, pz));
            Call("Spawn");
            for (int part = 0; part < 16; part++)
            {
                place = $"Seed {seed}, Biom {zone}, {time:0} s";
                input.Invoke(
                    game,
                    new object[]
                    {
                        (float)random.Next(-1, 2),
                        (float)random.Next(0, 2),
                        Roll(-.8f, .8f),
                        Roll(-.2f, .2f),
                        random.Next(2) == 1,
                        random.Next(6) == 0,
                        random.Next(3) == 0,
                        random.Next(3) == 0,
                        random.Next(2) == 1,
                        random.Next(2) == 1,
                        random.Next(3) == 0,
                    }
                );
                try
                {
                    for (int i = 0; i < 45; i++)
                        sim(Step);
                    Call("DrawScene", 1.6f);
                    Call("SyncBodies");
                }
                catch (Exception error)
                {
                    Exception inner = error.InnerException ?? error;
                    string line = inner.StackTrace?.Split('\n')[0].Trim();
                    Report(inner.GetType().Name + ": " + inner.Message + " " + line);
                }
                Inspect();
                time += .5f;
            }
        }
        return time;
    }

    /// <summary>Sucht nach Zuständen, die es nicht geben darf.</summary>
    static void Inspect()
    {
        float x = (float)Get("x"),
            y = (float)Get("y"),
            z = (float)Get("z"),
            life = (float)Get("life");
        if (Bad(x) || Bad(y) || Bad(z) || Bad(life))
            Report("Figur hat ungültige Werte");
        if (y < (float)Call("H", x, z) - 1.5f && y < -4)
            Report("Figur steckt unter dem Gelände");
        if (life > (float)Get("maxLife") + .01f)
            Report("Leben über dem Höchstwert");
        var animals = (IList)Get("creatures");
        var table = (IDictionary)Get("speciesTable");
        for (int i = 0; i < animals.Count; i++)
        {
            object animal = animals[i];
            string id = (string)Of(animal, "id");
            float ax = (float)Of(animal, "x"),
                ay = (float)Of(animal, "y"),
                az = (float)Of(animal, "z");
            if (Bad(ax) || Bad(ay) || Bad(az) || Bad((float)Of(animal, "health")))
                Report(id + " hat ungültige Werte");
            if ((float)Of(animal, "health") <= 0 || id == "fish" || id == "shark")
                continue;
            float ground = (float)Call("H", ax, az);
            if (ground < -1.6f && id != "crab") // Krabben kommen aus dem Teich
                Report(id + " steht im tiefen Wasser");
            if (ay < ground - 1)
                Report(id + " steckt im Boden");
            float ox = (float)Of(animal, "ox"),
                oz = (float)Of(animal, "oz"),
                away = Mathf.Sqrt((ax - ox) * (ax - ox) + (az - oz) * (az - oz));
            // leash 0: Die Art darf die Figur durch das ganze Biom verfolgen
            float leash = (float)Of(table[id], "leash");
            if (i >= 29 && leash > 0 && away > leash + 25)
                Report(id + " ist weit von zu Hause weg");
        }
    }

    static bool Bad(float value) => float.IsNaN(value) || float.IsInfinity(value);

    static void Report(string text)
    {
        if (!problems.ContainsKey(text))
        {
            problems[text] = 0;
            Debug.Log("FernCheck: zuerst bei " + place + ": " + text);
        }
        problems[text]++;
    }

    static void OnLog(string text, string stack, LogType type)
    {
        if (type != LogType.Log && type != LogType.Warning)
            Report("Protokoll: " + text);
    }

    static float Setting(string name, float standard) =>
        float.TryParse(Environment.GetEnvironmentVariable(name), out float value)
            ? value
            : standard;

    static object Of(object target, string name)
    {
        string key = target.GetType().Name + "." + name;
        if (!fields.TryGetValue(key, out FieldInfo field))
            fields[key] = field = target.GetType().GetField(name, Any)
                ?? throw new Exception("Feld " + key + " gibt es nicht");
        return field.GetValue(target);
    }

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value)
    {
        Of(game, name);
        fields["Fernlicht." + name].SetValue(game, value);
    }

    static MethodInfo Method(string name, int count)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == name && m.GetParameters().Length == count)
                return m;
        throw new Exception("Methode " + name + " gibt es nicht");
    }

    static object Call(string name, params object[] args) =>
        Method(name, args.Length).Invoke(game, args);
}
