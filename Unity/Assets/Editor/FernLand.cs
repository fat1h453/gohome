using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Prüft die Tiere, die im freundlichen Dschungel auf der Figur landen, und das Dropdown der Auflösungen.
/// -executeMethod FernGear.CheckLandAlone (mit Grafik). Mit FERN_OUT entstehen dazu Bilder.
/// </summary>
public static partial class FernGear
{
    public static void CheckLandAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        void Expect(bool good, string message)
        {
            if (good)
                return;
            wrong++;
            Debug.Log("FernLand: FEHLER " + message);
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernLand").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            Set("fade", 0f);
            CheckLanding(Expect);
            CheckResolutionList(Expect);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernLand: BESTANDEN" : $"FernLand: {wrong} FEHLER");
    }

    static float[] Birds() => (float[])Get("landBird");

    static int Seated()
    {
        int seated = 0;
        foreach (float part in Birds())
            seated += part >= 1 ? 1 : 0;
        return seated;
    }

    static int InAir()
    {
        int any = 0;
        foreach (float part in Birds())
            any += part > 0 ? 1 : 0;
        return any;
    }

    static void Calm()
    {
        foreach (string field in new[] { "moveX", "moveZ" })
            Set(field, 0f);
        foreach (string field in new[] { "jump", "use", "tap", "shoot", "aim", "fast", "sneak" })
            Set(field, false);
    }

    static void CheckLanding(Action<bool, string> expect)
    {
        float x = (float)Get("x"),
            z = (float)Get("z");
        void Home()
        {
            Calm();
            Stand(x, z);
        }
        Set("ending", 3);
        Set("jungleScene", 0);
        Set("greetWaiting", false);
        Set("apeFollows", false);
        Put(cfg, "landWait", 1f);
        ((IList)Get("creatures")).Clear();

        Home();
        Play(60);
        expect(InAir() == 0, "vor der Wartezeit fliegt schon einer an");
        Play(90 * 9);
        expect(Seated() == 7, "nur " + Seated() + " von 7 Papageien sitzen");

        Set("moveX", .6f);
        Play(90);
        expect(Seated() == 7, "beim Gehen verlassen sie die Figur");
        Set("moveX", 0f);
        Set("sneak", true);
        Play(90);
        expect(Seated() == 7, "beim Ducken verlassen sie die Figur");

        foreach (string action in new[] { "jump", "use", "tap", "shoot", "aim", "fast" })
        {
            Home();
            Play(90 * 9);
            expect(Seated() == 7, "vor " + action + " sitzen sie nicht");
            Set(action, true);
            if (action == "fast")
                Set("moveX", 1f);
            Play(2);
            expect(!(bool)Get("landHeld"), action + " scheucht sie nicht auf");
            Calm();
            Set("moveX", .4f); // im Gehen kommen keine neuen
            Play(90 * 2);
            expect(InAir() == 0, "nach " + action + " bleiben " + InAir() + " in der Nähe der Figur");
        }

        Home();
        Set("ending", 0);
        Play(90 * 9);
        expect(InAir() == 0, "im feindlichen Dschungel landen sie");
        Set("ending", 3);

        var flies = (float[])Get("landFly");
        Home();
        Play(90 * 9);
        expect(flies[0] == 0, "Glühwürmchen am Tag");
        Set("dayMode", 2);
        Set("daylight", 0f);
        Set("jungleScene", 0);
        Play(90 * 6);
        expect(flies[0] >= 1 && flies[15] >= 1, "nachts sitzen keine Glühwürmchen");
        Set("dayMode", 1);
        Set("daylight", 1f);
    }

    static void CheckResolutionList(Action<bool, string> expect)
    {
        var modes = (System.Collections.Generic.List<Vector2Int>)Get("screenModes");
        modes.Clear();
        foreach (int high in new[] { 720, 800, 900, 1024, 1050, 1080, 1200, 1440, 1600, 2160 })
            modes.Add(new Vector2Int(high * 16 / 9, high));
        Set("screenMode", modes[5]);
        Set("screenDraft", modes[5]);
        Calm();
        var size = new Vector2Int(1280, 800);
        FernUi.Attach((Fernlicht)game, size);
        Set("uiTestSize", size);
        Set("uiFlatTest", true);
        Set("introTime", 99f);
        Set("state", 2);
        Set("escapePage", 4);
        Set("usingPad", true);
        var screen = new RenderTexture(size.x, size.y, 24);
        RenderTexture.active = screen;
        FernUi.DrawGui();
        Call("OpenResolutionList");
        Put(cfg, "dropTime", 0f);
        FernUi.DrawGui();
        FernUi.DrawGui();
        expect((bool)Get("resolutionOpen"), "Liste nicht offen");
        expect((int)Get("menuFocus") == 6, "Fokus nicht auf der gewählten Zeile: " + Get("menuFocus"));
        ResolutionPicture("resolution_list", screen);
        Set("menuSubmit", true);
        Set("menuFocus", 7);
        FernUi.DrawGui();
        expect(!(bool)Get("resolutionOpen"), "Auswahl schließt die Liste nicht");
        expect((Vector2Int)Get("screenDraft") == modes[6], "Auswahl nicht übernommen: " + Get("screenDraft"));
        expect((Vector2Int)Get("screenMode") == modes[5], "Auflösung ohne Apply geändert");
        FernUi.DrawGui();
        ResolutionPicture("resolution_closed", screen);
        Call("OpenResolutionList");
        FernUi.DrawGui();
        expect((bool)Call("CloseSubMenu") && !(bool)Get("resolutionOpen"), "B schließt die Liste nicht");
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(screen);
        Set("uiTestSize", Vector2Int.zero);
    }

    static void ResolutionPicture(string name, RenderTexture screen)
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        if (string.IsNullOrEmpty(target))
            return;
        Directory.CreateDirectory(target);
        var camera = (Camera)Get("viewCamera");
        Set("projector", 1f);
        camera.targetTexture = screen;
        camera.aspect = screen.width / (float)screen.height;
        Call("DrawScene", camera.aspect);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.Render();
        camera.targetTexture = null;
        RenderTexture.active = screen;
        FernUi.DrawGui();
        var image = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, screen.width, screen.height), 0, 0);
        File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
    }

    /// <summary>Bilder: die Figur mit ihren Gästen von vorn, hinten und der Seite, am Tag und in der Nacht.</summary>
    public static void ShowLandAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernLand").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Call("Spawn");
            Set("fade", 0f);
            Set("ending", 3);
            Set("jungleScene", 0);
            Set("greetWaiting", false);
            Put(cfg, "landWait", 1f);
            ((IList)Get("creatures")).Clear();
            ((IList)Get("props")).Clear();
            ((IList)Get("decor")).Clear();
            foreach (bool night in new[] { false, true })
            {
                Set("dayMode", night ? 2 : 1);
                Set("daylight", night ? 0f : 1f);
                Calm();
                Set("jungleScene", 0);
                Play(90 * 10);
                strip.Clear();
                foreach (float turn in new[] { 0f, 1.57f, 3.14159f })
                    Snap(turn, .12f, 3.2f);
                Set("sneak", true);
                Play(60);
                Snap(3.14159f, .12f, 3.2f);
                Set("sneak", false);
                Set("moveZ", .6f);
                Play(45);
                Snap(1.57f, .12f, 3.2f);
                Set("moveZ", 0f);
                Sheet(Path.Combine(target, night ? "landing_night.png" : "landing_day.png"));
            }
        }
        finally
        {
            restore();
        }
    }
}
