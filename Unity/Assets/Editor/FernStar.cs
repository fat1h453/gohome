using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft den Respawnkanister (Seestern) und zeichnet seine Szenen.
/// FernCheck.Run ruft Check auf. Bilder: -executeMethod FernStar.Run mit FERN_OUT = Zielordner.
/// </summary>
public static class FernStar
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;

    static Fernlicht game;

    /// <summary>Spielregeln: fallen lassen, einsammeln, platzieren, ersetzen, einmalige Rettung.</summary>
    internal static void Check(Fernlicht world, Action<bool, string> expect)
    {
        game = world;
        void Expect(bool ok, string text) => expect(ok, "Seestern: " + text);
        object cfg = Get("cfg");
        PlayerPrefs.DeleteKey("fernlicht.respawnStar");
        Set("state", 1);
        Set("invul", 9999f);
        Put(cfg, "starChance", 0f);
        for (int i = 0; i < 300; i++)
            Call("MaybeDropStar", 3f, 1f, 3f);
        Expect(!(bool)Get("starDropped"), "fällt trotz Wahrscheinlichkeit 0");
        Put(cfg, "starChance", 25f);
        int drops = 0;
        for (int i = 0; i < 4000; i++)
        {
            Call("MaybeDropStar", 3f, 1f, 3f);
            drops += (bool)Get("starDropped") ? 1 : 0;
            Set("starDropped", false);
        }
        Expect(drops > 850 && drops < 1150, "25 % ergeben " + drops + " von 4000");

        // Ein echter Sieg mit dem Schneeball
        Put(cfg, "starChance", 100f);
        object prey = ((IList)Get("creatures"))[0];
        for (int shot = 0; shot < 20 && (float)Of(prey, "health") > 0; shot++)
        {
            Set(
                "snowballPosition",
                new Vector3((float)Of(prey, "x"), (float)Of(prey, "y") + .6f, (float)Of(prey, "z"))
            );
            Set("snowballVelocity", new Vector3(.1f, 0, 0));
            Set("snowballFlying", true);
            Call("TickSnowball", Step);
        }
        Expect((bool)Get("starDropped"), "besiegter Feind lässt bei 100 % nichts fallen");
        for (int i = 0; i < 90 * 60 && !(bool)Get("starOwned"); i++)
            Tick();
        Expect((bool)Get("starOwned"), "kommt nicht bei der Figur an");
        Call("MaybeDropStar", 3f, 1f, 3f);
        Expect(!(bool)Get("starDropped"), "zweiter fällt, obwohl die Figur schon einen hat");
        Expect(PlayerPrefs.GetInt("fernlicht.respawnStar", 0) == 1, "wird nicht gespeichert");

        Stand(0, 0);
        Call("PlaceStar");
        Expect((bool)Get("starPlaced") && !(bool)Get("starOwned"), "lässt sich nicht platzieren");
        Vector3 first = (Vector3)Get("starAt");
        Call("MaybeDropStar", 3f, 1f, 3f);
        Expect((bool)Get("starDropped"), "nach dem Platzieren fällt kein neuer");
        for (int i = 0; i < 900 && !(bool)Get("starOwned"); i++)
            Tick();
        Stand(12, 6);
        Call("PlaceStar");
        Expect((Vector3)Get("starAt") != first, "neue Platzierung ersetzt die alte nicht");
        Vector3 spot = (Vector3)Get("starSpot");

        // Drehen aus der Ferne, Ausrichten und Winken aus der Nähe
        Stand(12 + 40, 6);
        for (int i = 0; i < 270; i++)
            Call("TickPlacedStar", Step);
        Expect(Mathf.Abs((float)Get("starRollSpeed")) > 1, "dreht sich nicht wie ein Windrad");
        Expect((float)Get("starWave") < .05f, "winkt aus der Ferne");
        Stand(spot.x + 3, spot.z);
        for (int i = 0; i < 360; i++)
            Call("TickPlacedStar", Step);
        Vector3 star = (Vector3)Get("starAt");
        float want = Mathf.Atan2((float)Get("x") - star.x, (float)Get("z") - star.z);
        float off = Mathf.DeltaAngle(want * Mathf.Rad2Deg, (float)Get("starTurn") * Mathf.Rad2Deg);
        Expect(Mathf.Abs(off) < 12, "schaut die Figur nicht an, Abweichung " + off);
        Expect((float)Get("starWave") > .8f, "winkt nicht");
        Expect(Mathf.Abs((float)Get("starRollSpeed")) < .2f, "dreht sich in der Nähe weiter");

        // Tod weit weg: genau eine Rettung zum Platz, beim nächsten Tod der normale Bildschirm
        Set("starOwned", false);
        Stand(-20, -30);
        Kill();
        Expect((int)Get("state") == 9, "Tod startet keine Rettung");
        float highest = 0;
        for (int i = 0; i < 90 * 30 && (int)Get("state") == 9; i++)
        {
            Call("Sim", Step);
            highest = Mathf.Max(highest, (float)Get("y"));
        }
        var here = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        Expect((int)Get("state") == 1, "Rettung endet nicht im Spiel");
        Expect(Vector3.Distance(here, spot) < .3f, "setzt bei " + here + " ab statt " + spot);
        Expect(highest > spot.y + 4, "trägt die Figur nicht durch die Luft");
        Expect((float)Get("life") > 1, "Figur hat nach der Rettung kein Leben");
        Expect(!(bool)Get("starPlaced"), "bleibt nach der Rettung stehen");
        Expect(PlayerPrefs.GetInt("fernlicht.respawnStar", 0) == 0, "ist nach der Rettung noch da");
        Kill();
        Expect((int)Get("state") == 8, "zweiter Tod führt nicht zur Todessequenz");
        for (int i = 0; i < 400; i++)
            Call("Sim", Step);
        Expect((int)Get("state") == 7, "zweiter Tod endet nicht im Todesbildschirm");

        Set("starPlaced", true);
        Call("ResetWorld", 0);
        Expect(!(bool)Get("starPlaced") && !(bool)Get("starOwned"), "überlebt ein neues Spiel");
        Put(cfg, "starChance", 12f);
    }

    static void Kill()
    {
        Set("invul", 0f);
        Set("life", 1f);
        Call("Pain", 50f);
    }

    static void Tick()
    {
        Set("life", 100f);
        Set("invul", 9f);
        Call("Sim", Step);
    }

    static void Stand(float a, float c)
    {
        Set("x", a);
        Set("z", c);
        Set("y", Call("H", a, c));
        Set("grounded", true);
        Set("dialog", 0);
        Set("grapple", 0f);
        Set("petAt", Call("PetPlace"));
    }

    /// <summary>Bilder: getragen, platziert, winkend und die ganze Rettung als Bildstreifen.</summary>
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernStar").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            Set("fade", 0f);
            Stand(6, -14);
            Set("starOwned", true);
            for (int i = 0; i < 60; i++)
                Tick();
            Shot(target, "star_carried", 1280, 800);
            // Für die übrigen Bilder ohne Pflanzen, sie verdecken sonst die Hälfte
            ((IList)Get("props")).Clear();
            ((IList)Get("decor")).Clear();
            Set("aim", true);
            for (int i = 0; i < 60; i++)
                Tick();
            Shot(target, "star_aiming", 1280, 800);
            Set("aim", false);
            Call("PlaceStar");
            var strip = new List<Color[]>();
            for (int i = 0; i < 90 * 3; i++)
            {
                Tick();
                if (i % 30 == 0)
                    strip.Add(Pixels(320, 200));
            }
            Shot(target, "star_wave", 1280, 800);
            Sheet(Path.Combine(target, "star_place.png"), strip);
            Vector3 star = (Vector3)Get("starAt");
            Stand(star.x, star.z - 19);
            Set("yaw", 0f);
            for (int i = 0; i < 200; i++)
                Tick();
            strip.Clear();
            for (int i = 0; i < 48; i++)
            {
                Tick();
                if (i % 6 == 0)
                    strip.Add(Pixels(320, 200));
            }
            Sheet(Path.Combine(target, "star_pinwheel.png"), strip);
            Stand(-30, -34);
            for (int i = 0; i < 30; i++)
                Tick();
            strip.Clear();
            Kill();
            for (int i = 0; i < 90 * 26; i++)
            {
                if ((int)Get("state") == 9)
                    Call("Sim", Step);
                else
                    Tick();
                Call("CameraPose");
                if (i % 27 == 0 && strip.Count < 60)
                    strip.Add(Pixels(320, 200));
            }
            Sheet(Path.Combine(target, "star_rescue.png"), strip);
            Debug.Log("FernStar: fertig");
        }
        finally
        {
            restore();
        }
    }

    static void Shot(string target, string name, int width, int height)
    {
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.SetPixels(Pixels(width, height));
        File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
    }

    static Color[] Pixels(int width, int height)
    {
        Call("DrawScene", width / (float)height);
        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(width, height, 24);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.targetTexture = screen;
        camera.aspect = width / (float)height;
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        Color[] pixels = image.GetPixels();
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
        return pixels;
    }

    static void Sheet(string file, List<Color[]> strip)
    {
        const int columns = 6;
        int rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(columns * 320, rows * 200, TextureFormat.RGB24, false);
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(i % columns * 320, (rows - 1 - i / columns) * 200, 320, 200, strip[i]);
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    static object Of(object target, string name) =>
        (
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht")
        ).GetValue(target);

    static void Put(object target, string name, object value) =>
        target.GetType().GetField(name, Any).SetValue(target, value);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
