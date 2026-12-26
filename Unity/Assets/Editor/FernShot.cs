using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Macht Bilder aus dem Spiel, ohne ein Fenster zu öffnen. Braucht eine Grafikkarte, also kein -nographics.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernShot.Run -logFile shot.log
/// Umgebungsvariablen: FERN_SHOTS = Textdatei mit einer Aufnahme je Zeile, FERN_OUT = Zielordner,
/// FERN_SIMPLE=1 = einfache Grafik wie auf dem Tablet.
/// Zeile: name art schlüssel=wert ...
///   view     Spielansicht. biome=0-4 day=0-1 yaw= pitch= dist= fov= secs= sowie jedes Zahlen- oder Ja/Nein-Feld
///            des Spiels als set.feld=wert, zum Beispiel set.coat=1 set.life=20 set.walkRate=1.8 set.gait=1
///            pre.feld=wert setzt das Feld schon vor der Simulation, zum Beispiel pre.birdPause=0
///            cfg.wert=zahl ändert einen Einstellwert aus der Klasse Tuning, zum Beispiel cfg.seeProps=91
///   animal   wie view, dazu id=fox turn= pace= stride= wind= death= gap= (Abstand zur Figur)
///            Nachttier: night.feld=wert (NightState), angry=1, bubbles= Sekunden seit dem Start der Blasen
///            Wespe: hover= Flughöhe, rocket= Sekunden seit dem Abschuss der Raketen
///            at=hive dx= dz= stellt die Figur neben einen Ort (Feldpaar hiveX/hiveZ; igloo steht für nx/nz)
///   mesh     einzelnes Modell. id= turn= tilt= dist= day=  Mehrere Modelle: id=a,b,c
/// </summary>
public static class FernShot
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const int Width = 1280,
        Height = 800;

    static Fernlicht game;
    static readonly List<Color32[]> small = new List<Color32[]>(); // halbe Größe für die Übersicht

    public static void Run()
    {
        string list = Environment.GetEnvironmentVariable("FERN_SHOTS"),
            target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string line in File.ReadAllLines(list))
            {
                string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || parts[0].StartsWith("#"))
                    continue;
                var options = new Dictionary<string, string>();
                for (int i = 2; i < parts.Length; i++)
                {
                    int split = parts[i].IndexOf('=');
                    options[parts[i].Substring(0, split)] = parts[i].Substring(split + 1);
                }
                try
                {
                    Shoot(Path.Combine(target, parts[0] + ".png"), parts[1], options);
                    Debug.Log("FernShot: " + parts[0]);
                }
                catch (Exception problem)
                {
                    Debug.LogError(
                        "FernShot: " + parts[0] + " " + (problem.InnerException ?? problem)
                    );
                }
            }
        }
        finally
        {
            restore();
        }
        WriteSheet(Path.Combine(target, "_sheet.png"));
    }

    /// <summary>Alle Aufnahmen verkleinert auf einer Seite, drei je Reihe, in der Reihenfolge der Liste.</summary>
    static void WriteSheet(string file)
    {
        if (small.Count == 0)
            return;
        int w = Width / 2,
            h = Height / 2,
            columns = Math.Min(3, small.Count),
            rows = (small.Count + columns - 1) / columns;
        var sheet = new Texture2D(columns * w, rows * h, TextureFormat.RGB24, false);
        for (int i = 0; i < small.Count; i++)
            sheet.SetPixels32(i % columns * w, (rows - 1 - i / columns) * h, w, h, small[i]);
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        small.Clear();
    }

    static void Shoot(string file, string kind, Dictionary<string, string> o)
    {
        float Num(string key, float standard) =>
            o.TryGetValue(key, out string text)
                ? float.Parse(text, CultureInfo.InvariantCulture)
                : standard;

        if (game == null)
        {
            PlayerPrefs.DeleteKey("fernlicht.nacht");
            game = new GameObject("FernShot").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            Set("liteGraphics", Environment.GetEnvironmentVariable("FERN_SIMPLE") == "1");
            Call("ApplyQuality");
        }
        int seed = (int)Num("seed", 42);
        if ((int)Get("worldSeed") != seed)
        {
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Set("worldRoot", null);
            Call("RebuildWorld", seed);
        }
        Call("ReviveAll");
        Set("state", 1);
        float day = Num("day", 1);
        Set("dayMode", day > .5f ? 1 : 2);
        Set("daylight", day);
        Set("dayPhase", Mathf.Acos(day * 2 - 1) / 6.2831853f);
        Set("life", 80f);
        Set("invul", 0f);
        int biome = (int)Num("biome", 0);
        float[] spotX =  { 6, 0, 112, 0, -100 },
            spotZ =  { -14, 105, 0, -100, 0 };
        float px = Num("x", (float)Call("RX", biome, spotX[biome], spotZ[biome])),
            pz = Num("z", (float)Call("RZ", biome, spotX[biome], spotZ[biome]));
        // at=n Iglu, at=hive Bienenstock, at=box Kiste, at=mast Funkmast: Umgebung eines Questorts
        if (o.TryGetValue("at", out string site))
        {
            bool igloo = site == "igloo";
            px = (float)Get(igloo ? "nx" : site + "X") + Num("dx", 5);
            pz = (float)Get(igloo ? "nz" : site + "Z") + Num("dz", 5);
        }
        Set("safeX", px);
        Set("safeZ", pz);
        Set("safeYaw", Num("yaw", .6f));
        Call("Spawn");
        Set("invul", 0f);
        Set("life", 80f);
        Set("fade", 0f);
        Set("pitch", Num("pitch", .2f));
        object tuning = Get("cfg");
        Field(tuning, "distance").SetValue(tuning, Num("dist", 4.43f));
        Field(tuning, "baseFov").SetValue(tuning, Num("fov", 56));
        foreach (var pair in o)
            if (pair.Key.StartsWith("cfg."))
                Field(tuning, pair.Key.Substring(4)).SetValue(tuning, Num(pair.Key, 0));
        SetFields("pre.");
        for (float t = 0; t < Num("secs", 1.5f); t += 1f / 90)
            Call("Sim", 1f / 90);
        SetFields("set.");
        void SetFields(string prefix)
        {
            foreach (var pair in o)
            {
                if (!pair.Key.StartsWith(prefix))
                    continue;
                FieldInfo field = Field(game, pair.Key.Substring(prefix.Length));
                field.SetValue(
                    game,
                    field.FieldType == typeof(bool)
                        ? pair.Value == "1"
                        : Convert.ChangeType(
                            pair.Value,
                            field.FieldType,
                            CultureInfo.InvariantCulture
                        )
                );
            }
        }
        if (kind == "animal")
            PlaceAnimal(o["id"], Num);
        if (kind == "mesh")
            DrawMeshes(o["id"].Split(','), Num);
        else
            Call("DrawScene", Width / (float)Height);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));

        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(Width, Height, 24);
        camera.targetTexture = screen;
        camera.aspect = Width / (float)Height;
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        File.WriteAllBytes(file, image.EncodeToPNG());
        Color32[] full = image.GetPixels32();
        var half = new Color32[Width / 2 * (Height / 2)];
        for (int i = 0; i < half.Length; i++)
            half[i] = full[i / (Width / 2) * 2 * Width + i % (Width / 2) * 2];
        small.Add(half);
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
    }

    /// <summary>Stellt ein Tier neben die Spielfigur ins Bild, alle anderen verschwinden.</summary>
    static void PlaceAnimal(string id, Func<string, float, float> num)
    {
        object chosen = null;
        foreach (object animal in (IList)Get("creatures"))
        {
            if (chosen == null && (string)Field(animal, "id").GetValue(animal) == id)
                chosen = animal;
            else
            {
                Field(animal, "health").SetValue(animal, 0f);
                Field(animal, "death").SetValue(animal, 0f);
            }
        }
        void Put(string field, float value) => Field(chosen, field).SetValue(chosen, value);
        float yaw = (float)Get("yaw"),
            gap = num("gap", 2.2f);
        float ax = (float)Get("x") + Mathf.Sin(yaw + .35f) * gap,
            az = (float)Get("z") + Mathf.Cos(yaw + .35f) * gap;
        Put("x", ax);
        Put("z", az);
        // Wespen schweben: Bei ihnen ist y die Körpermitte
        float hover = id == "wasp" ? num("hover", 1.9f) : 0;
        Put("y", num("height", (float)Call("H", ax, az)) + hover);
        Put("dir", yaw + num("turn", 2.4f));
        Put("pace", num("pace", 0));
        Put("stride", num("stride", 0));
        Put("slope", 0);
        Put("windSpan", 1);
        Put("wind", num("wind", 0));
        Put("recovery", num("recovery", 0));
        float death = num("death", 0);
        Put("health", death > 0 ? 0 : 5);
        Put("death", death > 0 ? 3.24f - death : 0);
        // Nachttiere: night.feld=wert setzt ein Feld aus NightState, bubbles= Sekunden seit dem Start der Blasen
        object night = Field(chosen, "night").GetValue(chosen);
        if (night != null)
        {
            Field(night, "here").SetValue(night, true);
            Field(night, "shown").SetValue(night, 1f);
            foreach (FieldInfo info in night.GetType().GetFields(Any))
            {
                float value = num("night." + info.Name, float.NaN);
                if (!float.IsNaN(value) && info.FieldType != typeof(bool))
                    info.SetValue(night, Convert.ChangeType(value, info.FieldType));
            }
            Field(chosen, "angry").SetValue(chosen, num("angry", 0) > 0);
            float drift = num("bubbles", 0);
            for (int i = 0; i < 9 && drift > 0; i++)
            {
                Call("SendBubble", chosen, i);
                for (float t = 0; t < drift / 9; t += 1f / 90)
                    Call("TickBubbles", 1f / 90);
            } if (drift > 0) foreach (object b in (IList)Get("bubbles")) if ((float)Field(b, "seed").GetValue(b) != 0) Debug.Log("FernShot: Blase " + Field(b, "alive").GetValue(b) + " " + Field(b, "at").GetValue(b) + " alter " + Field(b, "age").GetValue(b) + " Figur " + Get("x") + "/" + Get("y") + "/" + Get("z") + " tier " + ax + "/" + az + " state " + Get("state")); //TMP
        }
        float flight = num("rocket", 0);
        if (flight <= 0)
            return;
        Call("FireRockets", chosen);
        for (float t = 0; t < flight; t += 1f / 90)
            Call("TickRockets", 1f / 90);
    }

    static void DrawMeshes(string[] ids, Func<string, float, float> num)
    {
        float dist = num("dist", 3),
            tilt = num("tilt", .25f);
        Call("Illuminate");
        Call(
            "View",
            0f,
            500 + dist * Mathf.Sin(tilt),
            -dist * Mathf.Cos(tilt),
            0f,
            tilt,
            0f,
            num("fov", 38)
        );
        Call("Obj", "sky", 0f, 500f, 0f, 0f, 1f);
        float gap = num("gap", dist * .6f);
        for (int i = 0; i < ids.Length; i++)
            Call(
                "Obj",
                ids[i],
                (i - (ids.Length - 1) * .5f) * gap,
                500 + num("lift", 0),
                0f,
                num("turn", 2.5f),
                1f
            );
    }

    static FieldInfo Field(object target, string name) =>
        target.GetType().GetField(name, Any)
        ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Get(string field) => Field(game, field).GetValue(game);

    static void Set(string field, object value) => Field(game, field).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
