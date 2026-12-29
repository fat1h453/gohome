using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Prüft Erde, Flugobjekte und die Hand zur Erde nach der Bruchlandung. Bilder nach FERN_OUT.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernSky.Check -logFile sky.log
/// </summary>
public static class FernSky
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static Fernlicht game;

    public static void Check()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT") ?? "Logs/sky";
        Directory.CreateDirectory(target);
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
                Debug.LogError("FernSky: " + description);
            }
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernSky").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("dayMode", 1);
            Set("daylight", 1f);
            var meshes = (System.Collections.IDictionary)Get("meshes");
            foreach (
                string name in "earth earthClouds skyShip skyPlane skyUfo skyProbe skyCapsule skyTurbine skyFragment skyMeteor skyTrail".Split(
                    ' '
                )
            )
                Require(meshes.Contains(name), "Modell fehlt: " + name);

            object cfg = Get("cfg");
            float bearing = (float)cfg.GetType().GetField("earthBearing", Any).GetValue(cfg);
            Set("characterEditorOpen", true);
            Call("BeginFromCharacterEditor");
            for (int i = 0; i < 600 && (int)Get("state") != 1; i++)
                Call("Sim", 1f / 60);
            Require((int)Get("state") == 1, "Nach dem Absturz wacht die Figur nicht auf");
            Require(
                Mathf.Abs((float)Get("yaw") - bearing * Mathf.Deg2Rad) < .001f,
                "Der Blick zeigt nach dem Aufwachen nicht zur Erde"
            );

            var screen = new RenderTexture(1280, 800, 24);
            float started = -1,
                ended = -1;
            for (int i = 0; i < 480; i++)
            {
                Call("Sim", 1f / 60);
                Keep(screen, target, null); // jedes Bild rendern, sonst sammeln sich die Zeichenbefehle
                bool reaching = (int)Get("gesture") == 9;
                if (reaching && started < 0)
                    started = i / 60f;
                if (!reaching && started >= 0 && ended < 0)
                    ended = i / 60f;
                if (reaching && ended < 0 && Mathf.Abs(i / 60f - started - 1.7f) < .008f)
                    Keep(screen, target, "hand");
                if (reaching && ended < 0 && Mathf.Abs(i / 60f - started - 1.7f) < .008f)
                {
                    var body = new Vector3((float)Get("x"), (float)Get("y") + 1.2f, (float)Get("z"));
                    float face = (float)Get("yaw") + 1.5708f;
                    var side = new Vector3(Mathf.Sin(face), .15f, Mathf.Cos(face)) * 3.2f;
                    Set("cameraProbe", new[] { body + side, body });
                    Keep(screen, target, "hand_seite");
                    Set("cameraProbe", null);
                }
            }
            Require(started >= 0, "Die Figur streckt die Hand nicht zur Erde");
            Require(ended > started + 3, "Die Geste bricht vorzeitig ab");
            Debug.Log($"FernSky: Geste von {started:0.00} bis {ended:0.00} s nach dem Aufwachen");
            Keep(screen, target, "tag");
            // Freie Sicht über den Bäumen: zur Erde und in die Gegenrichtung
            var eye = new Vector3((float)Get("x"), (float)Get("y") + 45, (float)Get("z"));
            var way = (Vector3)Call("EarthWay");
            Set("cameraProbe", new[] { eye, eye + way * 10 });
            Keep(screen, target, "erde_frei");
            Set("cameraProbe", new[] { eye, eye + new Vector3(-way.x, .6f, -way.z) * 10 });
            Keep(screen, target, "himmel_frei");
            Set("cameraProbe", null);

            // Die Erde dreht sich, die Flugobjekte ziehen weiter
            Set("clock", (float)Get("clock") + 60);
            Keep(screen, target, "tag_60s");
            Set("pitch", -.35f);
            Set("yaw", 2.2f);
            Keep(screen, target, "himmel");
            Set("dayMode", 2);
            Set("daylight", 0f);
            Set("yaw", bearing * Mathf.Deg2Rad);
            Set("pitch", -.2f);
            Keep(screen, target, "nacht");
            Set("mild", true);
            Keep(screen, target, "nacht_ruhig");
            UnityEngine.Object.DestroyImmediate(screen);
            UnityEngine.Object.DestroyImmediate(game.gameObject);
            Debug.Log($"FernSky: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Rendert ein Bild und speichert es, ohne Namen wird es nur verworfen.</summary>
    static void Keep(RenderTexture screen, string folder, string name)
    {
        Call("DrawScene", 1.6f);
        var camera = (Camera)Get("viewCamera");
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.targetTexture = screen;
        camera.aspect = 1.6f;
        camera.Render();
        RenderTexture.active = screen;
        if (name == null)
        {
            camera.targetTexture = null;
            return;
        }
        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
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
