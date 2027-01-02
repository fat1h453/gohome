#if FERN_SHOT
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Sichtprüfung im fertigen Programm: speichert Schuhfarben und Knopfabbilder als Bilder nach FERN_OUT und beendet sich.
// Nur im Testbuild von FernBuild.Shot enthalten. Manche Fehler gibt es nur dort, etwa nicht lesbare Modelle.
public partial class Fernlicht
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginShots()
    {
        var found = FindFirstObjectByType<Fernlicht>();
        string pass = System.Environment.GetEnvironmentVariable("FERN_SCREEN_PASS");
        found.StartCoroutine(string.IsNullOrEmpty(pass) ? found.TakeShots() : found.ScreenShots(pass));
    }

    // Echter Windows-Player, kein Kamera-Renderziel. Gleiche Karte und eingefrorene
    // Simulation, damit Beleuchtung und Schatten bei jedem Wechsel vergleichbar sind.
    IEnumerator ScreenShots(string pass)
    {
        Application.runInBackground = true;
        enabled = false;
        string folder = System.Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(folder);
        Debug.Log($"ScreenTest {pass} PID {System.Diagnostics.Process.GetCurrentProcess().Id}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, Modi {string.Join(", ", screenModes)}");
        Debug.Log($"ScreenTest geladen {screenMode} full={screenFull} prefs={PlayerPrefs.GetInt("fernlicht.screen.width", -1)}x{PlayerPrefs.GetInt("fernlicht.screen.height", -1)} full={PlayerPrefs.GetInt("fernlicht.screen.full", -1)}");
        introTime = 999;
        characterEditorOpen = false;
        characterGender = characterSkinTone = characterHairStyle = characterHairTone = 0;
        characterHeadwear = characterPack = characterBeard = characterBeardStyle = characterBeardTone = characterShoes = 0;
        ClearPartColors();
        SetCharacterAppearance();
        RebuildWorld(42);
        state = StatePlaying;
        (safeX, safeZ, safeYaw) = (6, -14, .6f);
        Spawn();
        fade = 0;
        life = 80;
        for (int i = 0; i < 45; i++) Sim(1f / 90);
        yaw = dir = .6f;
        pitch = .12f;
        var end = new WaitForEndOfFrame();
        if (pass == "west")
        {
            ChapterJump(23);
            int index = 0;
            foreach (float z0 in new[] { 14, 43, 96, 150, 185 })
            foreach (float angle in new[] { -90, -65, -115 })
            {
                bikeAt = CitySpot(0, z0);
                bikeTurn = bikeEyeTurn = 0;
                for (int i = 0; i < 12; i++)
                {
                    Sim(1f / 60);
                    lookTurn = angle;
                    DrawScene(viewCamera.aspect);
                    PaintShadows();
                    yield return null;
                }
                DrawScene(viewCamera.aspect);
                PaintShadows();
                yield return end;
                var shot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, "playerWest_" + index++ + ".png"), shot.EncodeToPNG());
                Destroy(shot);
                yield return null;
            }
            Application.Quit();
            yield break;
        }
        int number = 0;
        bool failed = false;

        IEnumerator Check(bool full, int width, int height, bool startup = false, int light = 0)
        {
            string tag = $"{pass}-{number++:00}-{(full ? "full" : "window")}-{width}x{height}";
            if (!startup)
            {
                if (screenFull != full)
                {
                    SwitchFullscreen();
                    // Unity übernimmt den Modus erst am Bildende. Apply folgt separat.
                    float until = Time.realtimeSinceStartup + 1;
                    do { yield return null; } while (Time.realtimeSinceStartup < until);
                }
                screenDraft = new Vector2Int(width, height);
                TakeResolution();
            }
            float start = Time.realtimeSinceStartup;
            int stable = 0;
            bool night = light == 2;
            while (true)
            {
                WatchScreen();
                if (screenSettle > 0)
                {
                    screenSettle -= Time.unscaledDeltaTime;
                    if (screenSettle <= 0) SettleScreen();
                }
                dayMode = night ? 2 : 1;
                daylight = night ? 0 : 1;
                DrawScene(viewCamera.aspect);
                PaintShadows();
                yield return end;
                bool matches = Screen.width == width && Screen.height == height &&
                    Screen.fullScreenMode == (full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
                stable = matches && screenSettle <= 0 ? stable + 1 : 0;
                if (stable < 6 && Time.realtimeSinceStartup - start < 5)
                {
                    yield return null;
                    continue;
                }
                string id = tag + (night ? "-night" : "-day");
                var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, id + ".png"), image.EncodeToPNG());
                Destroy(image);
                ProbeShadows();
                Debug.Log($"ScreenTest {id} actual {Screen.width}x{Screen.height} {Screen.fullScreenMode} settled={stable} light={ShownDaylight} {shadowReport}");
                failed |= stable < 6 || !matches || !shadowMap.IsCreated();
                yield return null;
                if (night || light == 1) break;
                night = true;
                stable = 0;
                start = Time.realtimeSinceStartup;
            }
        }

        if (pass == "first")
        {
            // Der erste Wechsel beginnt bei der nativen Auflösung.
            Vector2Int native = NativeSize();
            yield return Check(true, native.x, native.y, false, 1);
            foreach (int light in new[] { 1, 2 })
            foreach (bool full in new[] { false, true })
            {
                dayMode = light;
                daylight = light == 1 ? 1 : 0;
                yield return Check(full, 1280, 800, false, light);
                yield return Check(full, 1280, 720, false, light);
                yield return Check(full, 1024, 768, false, light);
                yield return Check(full, 1280, 800, false, light);
            }
            yield return Check(false, 1280, 800);
        }
        else
        {
            yield return Check(pass == "restart-full", 1280, 800, true);
            if (pass == "restart-window") yield return Check(true, 1280, 800);
        }
        Debug.Log("ScreenTest Ende " + pass + " failed=" + failed);
        Application.Quit(failed ? 1 : 0);
    }

    IEnumerator TakeShots()
    {
        string folder = System.Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(folder);
        introTime = 999;
        var target = new RenderTexture(1280, 800, 24) { antiAliasing = 4 };
        viewCamera.targetTexture = target;
        viewCamera.aspect = 1.6f;
        for (float wait = 0; wait < 4; wait += Time.unscaledDeltaTime)
            yield return null;
        Debug.Log("FernShot: Editor offen " + characterEditorOpen + ", Modell lesbar " + meshes["n_newfoot00"].isReadable);
        characterGender = 0;
        for (int i = 0; i < 6; i++)
        {
            coat = i > 2;
            characterShoes = i % 3;
            yield return null;
            yield return null;
            viewCamera.Render();
            Store(target, folder + "/build_schuhe_" + i + ".png");
            if (i > 2)
                continue;
            // Das ganze Fenster, mit wechselnden Merkmalen
            characterGender = i % 2;
            characterHairTone = i;
            yield return null;
            yield return null;
            viewCamera.Render();
            RenderTexture.active = target;
            ShotGui(EventType.Layout);
            ShotGui(EventType.Repaint);
            Store(target, folder + "/build_fenster_" + i + ".png");
            characterGender = 0;
        }
        TickLookPictures();
        Store(lookPictures, folder + "/build_abbilder.png");
        Debug.Log("FernShot: fertig");
        Application.Quit();
    }

    /// <summary>Ruft OnGUI wie Unity auf, denn ohne Fenster geschieht das nicht von selbst. Wie in Editor/FernUi.cs.</summary>
    void ShotGui(EventType type)
    {
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type utility = typeof(GUIUtility),
            clip = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
        shotState ??= System.Activator.CreateInstance(typeof(GUI).Assembly.GetType("UnityEngine.ObjectGUIState"), true);
        uiTestSize = new Vector2Int(1280, 800);
        Event before = Event.current;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, 1280, 800, 0);
        Event.current = new Event();
        utility.GetMethod("BeginContainer", any).Invoke(null, new[] { shotState });
        typeof(Event).GetMethod("CopyFrom", any).Invoke(Event.current, new object[] { new Event { type = type, mousePosition = new Vector2(-100, -100) } });
        GUI.skin = null;
        GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
        GUI.matrix = Matrix4x4.identity;
        clip.GetMethod("Internal_PushParentClip", any, null, new[] { typeof(Matrix4x4), typeof(Rect) }, null)
            .Invoke(null, new object[] { Matrix4x4.identity, new Rect(0, 0, 1280, 800) });
        OnGUI();
        clip.GetMethod("Internal_PopParentClip", any).Invoke(null, null);
        utility.GetMethod("Internal_EndContainer", any).Invoke(null, null);
        if (before != null)
            Event.current = before;
        GL.PopMatrix();
    }

    static object shotState;

    static void Store(RenderTexture from, string file)
    {
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = from;
        var image = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
        RenderTexture.active = before;
        File.WriteAllBytes(file, image.EncodeToPNG());
        Destroy(image);
    }
}
#endif
