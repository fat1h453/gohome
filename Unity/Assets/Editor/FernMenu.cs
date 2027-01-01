using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft Umschalter, Bildschirmoptionen, Gefahrenhinweis, Hologramm und den Ablauf des Pausemenüs.
/// FernCheck.Run ruft Check auf. Bilder der Fahrt in das Rückengerät: -executeMethod FernMenu.Run mit
/// FERN_OUT = Zielordner, wahlweise FERN_MENU = nur Szenen, deren Name diesen Text enthält. Braucht eine Grafikkarte.
/// </summary>
public static class FernMenu
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Frame = 1f / 60;
    const int Playing = 1,
        Paused = 2,
        Rescue = 9;

    static Fernlicht game;
    static Action<bool, string> report;

    internal static void Check(Fernlicht world, Action<bool, string> expect)
    {
        game = world;
        report = expect;
        foreach (string source in new[] { "audioOut", "ambientOut", "foley" })
            Set(source, game.gameObject.AddComponent<AudioSource>());
        CheckToggles();
        CheckScreen();
        CheckGlow();
        CheckHologram();
        CheckModels();
        CheckRide();
        CheckNotice();
        CheckQuit();
    }

    static void Expect(bool ok, string text) => report(ok, "Menü: " + text);

    /// <summary>Sprinten und Schleichen, halten und umschalten.</summary>
    static void CheckToggles()
    {
        bool run = false,
            low = false;
        void Step(bool sprint, bool crouch, bool leap = false, bool moving = true, int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                object[] args = { sprint, crouch, leap, moving, Frame, false, false };
                Method("StepToggles").Invoke(game, args);
                run = (bool)args[5];
                low = (bool)args[6];
            }
        }
        void Start(bool sprint, bool crouch)
        {
            Set("sprintToggle", sprint);
            Set("crouchToggle", crouch);
            Set("state", 0);
            Call("RestToggles");
            Set("state", Playing);
            Step(false, false);
        }

        Start(false, false);
        Step(true, false, frames: 20);
        Expect(run && !low, "Halten: Sprint läuft nicht");
        Step(false, true, frames: 20);
        Expect(!run && low, "Halten: Loslassen beendet den Sprint nicht oder Schleichen fehlt");
        Step(false, false);
        Expect(!run && !low, "Halten: bleibt eingerastet");

        Start(true, true);
        Step(true, false, frames: 10);
        Step(false, false, frames: 30);
        Expect(run, "Umschalten: Sprint endet mit dem Loslassen");
        Step(true, false, frames: 10);
        Step(false, false);
        Expect(!run, "Umschalten: zweiter Druck beendet den Sprint nicht");
        Step(true, false);
        Step(false, false, moving: false, frames: 6);
        Expect(run, "Umschalten: Richtungswechsel beendet den Sprint");
        Step(false, false, moving: false, frames: 30);
        Expect(!run, "Umschalten: Stehenbleiben beendet den Sprint nicht");
        Step(false, true, frames: 5);
        Step(false, false, moving: false, frames: 90);
        Expect(low, "Umschalten: Schleichen hält im Stand nicht");
        Step(true, false);
        Expect(run && !low, "Umschalten: Sprint löst das Schleichen nicht ab");
        Step(false, true);
        Expect(!run && low, "Umschalten: Schleichen löst den Sprint nicht ab");
        Step(false, false, leap: true);
        Expect(!low, "Umschalten: Springen beendet das Schleichen nicht");

        // B schließt das Pausemenü und ist zugleich die Taste zum Schleichen
        Step(false, true);
        Step(false, false);
        Set("state", Paused);
        Call("RestToggles");
        Set("state", Playing);
        Step(false, true, frames: 5);
        Expect(low, "Umschalten: gehaltenes B nach der Pause schaltet um");
        Set("state", Rescue);
        Call("RestToggles");
        Set("state", Playing);
        Step(false, false);
        Expect(!low, "Umschalten: Schleichen überlebt die Rettung");

        Start(true, false);
        Step(true, false);
        Set("sprintToggle", false);
        Step(false, false);
        Expect(!run, "Umschalten: Abschalten der Option lässt den Sprint eingerastet");
        Call("SaveInterface");
        Set("sprintToggle", true);
        Set("crouchToggle", true);
        Call("SaveInterface");
        Set("sprintToggle", false);
        Set("crouchToggle", false);
        Call("LoadInterface");
        Expect(
            (bool)Get("sprintToggle") && (bool)Get("crouchToggle"),
            "Umschalter: speichert nicht"
        );
        Start(false, false);
        Call("SaveInterface");
    }

    /// <summary>Auflösungen und Bildrate, ohne den Bildschirm anzufassen.</summary>
    static void CheckScreen()
    {
        foreach (int refresh in new[] { 50, 60, 75, 90, 120, 144, 165, 240 })
        foreach (int limit in (int[])Get("FrameLimits"))
        foreach (bool sync in new[] { false, true })
        {
            object[] args = { limit, sync, (float)refresh, 0, 0 };
            Method("FramePlan").Invoke(null, args);
            int every = (int)args[3],
                target = (int)args[4];
            // Unity: mit Synchronisierung zählt nur der Teiler, sonst nur targetFrameRate
            float rate =
                every > 0 ? refresh / (float)every
                : target > 0 ? target
                : float.MaxValue;
            string what = $"{limit} FPS bei {refresh} Hz, Sync {sync}";
            Expect(limit == 0 || rate <= limit * 1.03f, what + ": Limit überschritten mit " + rate);
            Expect(
                limit == 0 || rate >= Mathf.Min(limit, sync ? refresh : limit) * .97f,
                what + ": unnötig langsam mit " + rate
            );
            Expect(sync || every == 0, what + ": synchronisiert trotzdem");
        }
        var deck = new Vector2Int(1280, 800);
        var desk = new Vector2Int(2560, 1440);
        Resolution Mode(int w, int h) => new Resolution { width = w, height = h };
        var modes =
            (List<Vector2Int>)
                Call(
                    "UsableModes",
                    new[]
                    {
                        Mode(2560, 1440),
                        Mode(640, 480),
                        Mode(1280, 720),
                        Mode(1920, 1080),
                        Mode(1280, 720),
                        Mode(1280, 800),
                    },
                    desk
                );
        Expect(
            modes.Count == 4 && modes[0] == new Vector2Int(1280, 720),
            "Auflösungen: doppelt, zu klein oder unsortiert"
        );
        Expect(
            (Vector2Int)Call("StandardMode", modes, desk, false) == desk,
            "Vorgabe ist nicht der Bildschirm"
        );
        Expect(
            (Vector2Int)Call("StandardMode", modes, desk, true) == deck,
            "Steam Deck: Vorgabe ist nicht 1280x800"
        );
        var none = (List<Vector2Int>)Call("UsableModes", new Resolution[0], desk);
        Expect(none.Count == 1 && none[0] == desk, "ohne Liste vom System fehlt der Bildschirm");
        int before = QualitySettings.vSyncCount;
        float rateBefore = Application.targetFrameRate;
        Call("LoadScreen");
        Set("frameLimit", 30);
        Call("KeepScreen", true);
        Set("frameLimit", 0);
        Call("LoadScreen");
        Expect((int)Get("frameLimit") == 30, "FPS-Limit wird nicht gespeichert");
        Expect(
            before == QualitySettings.vSyncCount && rateBefore == Application.targetFrameRate,
            "Batchmode: Bildrate wurde verändert"
        );
        CheckPhone();
        foreach (string key in new[] { "width", "height", "full", "sync", "limit", "lite", "auto", "monitor" })
            PlayerPrefs.DeleteKey("fernlicht.screen." + key);
        Call("LoadScreen");
    }

    /// <summary>Auflösungen für Tablets und Handys, Herunterschalten und einfache Grafik.</summary>
    static void CheckPhone()
    {
        foreach (
            var native in new[]
            {
                new Vector2Int(2560, 1600),
                new Vector2Int(1600, 2560), // hochkant gemeldet
                new Vector2Int(2400, 1080),
                new Vector2Int(1280, 800),
                new Vector2Int(960, 540),
            }
        )
        {
            var modes = (List<Vector2Int>)Call("PhoneModes", native);
            var first = (Vector2Int)Call("PhoneMode", modes);
            float shape = Mathf.Max(native.x, native.y) / (float)Mathf.Min(native.x, native.y);
            string what = $"Tablet {native.x}x{native.y}: ";
            Expect(
                modes[modes.Count - 1].y == Mathf.Min(native.x, native.y),
                what + "volle Auflösung fehlt"
            );
            Expect(
                first.y == Mathf.Min(720, Mathf.Min(native.x, native.y)),
                what + "Vorgabe ist " + first
            );
            foreach (Vector2Int mode in modes)
                Expect(
                    mode.x > mode.y && Mathf.Abs(mode.x / (float)mode.y - shape) < .01f,
                    what + "verzerrt bei " + mode
                );
            Vector2Int now = first;
            for (int i = 0; i < 9; i++)
                now = (Vector2Int)Call("SlowerMode", modes, now, 12f, 60);
            Expect(now.y == 540, what + "schaltet bis " + now.y + " statt 540 herunter");
            Expect(
                (Vector2Int)Call("SlowerMode", modes, first, 40f, 60) == first
                    && (Vector2Int)Call("SlowerMode", modes, first, 29f, 30) == first,
                what + "schaltet ohne Grund herunter"
            );
        }
        // Die Testwelt hat noch kein Schattenbild, im Spiel legt Start es an
        var before = (RenderTexture)Get("shadowMap");
        var shadow = new RenderTexture(2048, 2048, 24);
        Set("shadowMap", shadow);
        Set("liteGraphics", false);
        Call("SwitchQuality");
        Expect(
            shadow.width == 1024 && Shader.IsKeywordEnabled("FERN_LITE"),
            "einfache Grafik schaltet Schattenbild oder Shader nicht um"
        );
        Set("liteGraphics", false);
        Call("LoadQuality");
        Expect((bool)Get("liteGraphics"), "einfache Grafik wird nicht gespeichert");
        Call("SwitchQuality");
        Expect(
            shadow.width == 2048 && !Shader.IsKeywordEnabled("FERN_LITE"),
            "volle Grafik kommt nicht zurück"
        );
        Set("shadowMap", before);
        shadow.Release();
        UnityEngine.Object.DestroyImmediate(shadow);
    }

    static void CheckGlow()
    {
        object cfg = Get("cfg");
        Set("threatLevel", 1f);
        Expect((float)Call("DangerGlow") == 0, "Gefahrenhinweis ist nicht aus");
        Put(cfg, "dangerGlow", 1f);
        Expect((float)Call("DangerGlow") > 0, "Gefahrenhinweis lässt sich nicht einschalten");
        Put(cfg, "dangerGlow", 0f);
        Set("glowUpgrade", true);
        Expect((float)Call("DangerGlow") > 0, "Upgrade schaltet den Gefahrenhinweis nicht frei");
        Set("glowUpgrade", false);
        Set("threatLevel", 0f);
    }

    static void CheckHologram()
    {
        foreach (string key in new[] { "stats.title", "stats.version", "stats.air" })
            Expect(
                (bool)Call("DigitalKnows", Txt(key)),
                key + ": Digitalschrift kennt nicht alle Zeichen"
            );
        foreach (
            string key in new[]
            {
                "stats.speed",
                "stats.boost",
                "stats.nextSprint",
                "stats.nextHealth",
            }
        )
            Expect((bool)Call("DigitalKnows", Txt(key, 12.5f)), key + ": Zeichen fehlen");
        foreach (string key in new[] { "stats.level", "stats.life" })
            Expect((bool)Call("DigitalKnows", Txt(key, 7, 10)), key + ": Zeichen fehlen");
        Expect(
            !(bool)Call("DigitalKnows", "漢"),
            "fremde Zeichen fallen nicht auf die normale Schrift zurück"
        );
        float low = 9,
            high = 0,
            turns = 0,
            last = 1;
        for (int i = 0; i < 1200; i++)
        {
            float light = (float)Call("StatsFlicker", i * Frame, 1f, 1f);
            low = Mathf.Min(low, light);
            high = Mathf.Max(high, light);
            turns += Mathf.Abs(light - last) > .02f ? 1 : 0;
            last = light;
            Expect((float)Call("StatsFlicker", i * Frame, 0f, 1f) == 1, "Flackern 0 flackert");
        }
        Expect(low > .1f && low < .65f && high <= 1.1f, $"Flackern von {low} bis {high}");
        Expect(turns > 200, "Projektion flackert kaum: " + turns);
        // Der Klang gehört zum Umschalten, nicht zur Taste: Jeder Weg läuft über TickHologram
        Set("skillStatsOpen", true);
        for (int i = 0; i < 120; i++)
            Call("TickHologram", Frame);
        Expect((float)Get("projector") == 1, "Hologramm öffnet nicht");
        Set("skillStatsOpen", false);
        for (int i = 0; i < 120; i++)
            Call("TickHologram", Frame);
        Expect((float)Get("projector") == 0, "Hologramm schließt nicht");
        foreach (string clip in new[] { "holoOpen", "holoClose", "menuOpen", "menuClose" })
            Expect(Resources.Load<AudioClip>(clip), "Klang " + clip + " fehlt");
    }

    /// <summary>Das Rückengerät muss sich in Gerät und Gurte teilen lassen, auch wenn es neu gebaut wurde.</summary>
    static void CheckModels()
    {
        foreach (string file in new[] { "Lumen", "PlayerModels", "MenuModels", "HeroModels" })
            Call("LoadMeshes", Resources.Load<TextAsset>(file).bytes);
        var meshes = (Dictionary<string, Mesh>)Get("meshes");
        Expect(meshes.ContainsKey("newMenuScreen"), "Display fehlt");
        for (int suit = 0; suit < 2; suit++)
        {
            uint all = meshes["harness" + suit].GetIndexCount(0),
                pack = meshes["pack" + suit].GetIndexCount(0),
                strap = meshes["strap" + suit].GetIndexCount(0);
            Debug.Log(
                $"FernMenu: harness{suit} {all / 3} Dreiecke, Gerät {pack / 3}, Gurte {strap / 3}"
            );
            Expect(pack + strap == all, "Rückengerät: Dreiecke gehen beim Teilen verloren");
            Expect(pack > all / 3, "Rückengerät: abnehmbarer Teil ist zu klein");
        }
    }

    /// <summary>Öffnen, Schließen, Umkehren und die Fälle ohne Fahrt.</summary>
    static void CheckQuit()
    {
        // Aus dem offenen Menü: erst Rucksack anziehen, dann schlafen, dann Ende
        Stand();
        Call("Toggle");
        Settle();
        Call("QuitGame");
        Expect((bool)Get("quitting") && (int)Get("rideWay") == -1, "der Rucksack bleibt ab");
        Expect(!(bool)Get("quitSent"), "das Spiel endet sofort");
        Settle();
        Expect(State == Paused && !Riding, "nach dem Anziehen läuft das Spiel weiter");
        Expect((float)Get("farewell") >= 0, "die Figur legt sich nicht hin");
        int frames = 0;
        for (; frames < 3000 && !(bool)Get("quitSent"); frames++)
            Call("TickFarewell", Frame);
        object cfg = Get("cfg");
        float seconds =
            (float)Of(cfg, "quitLieTime")
            + (float)Of(cfg, "quitSleepTime")
            + (float)Of(cfg, "quitFadeTime");
        Expect(Mathf.Abs(frames * Frame - seconds) < .1f, $"Schlafen dauert {frames * Frame} s");
        void Again()
        {
            Set("quitting", false);
            Set("quitSent", false);
            Set("farewell", -1f);
            Set("state", Playing);
        }
        // Ohne Schlaf und dort, wo sich die Figur nicht hinlegen kann, endet das Spiel gleich
        Again();
        Stand();
        Put(cfg, "quitSleep", 0f);
        Call("SwitchPause");
        Call("QuitGame");
        Expect((bool)Get("quitSent"), "quitSleep 0 schaltet den Schlaf nicht ab");
        Put(cfg, "quitSleep", 1f);
        Again();
        Stand();
        Set("grounded", false);
        Call("SwitchPause");
        Call("QuitGame");
        Expect((bool)Get("quitSent"), "in der Luft lässt sich das Spiel nicht beenden");
        Again();
        Set("grounded", true);
        Stand();
    }

    /// <summary>Der Hinweis folgt auf das Intro und entfällt ohne Text oder Dauer.</summary>
    static void CheckNotice()
    {
        object cfg = Get("cfg");
        bool Running() => (bool)typeof(Fernlicht).GetProperty("IntroRunning", Any).GetValue(game);
        float seconds = (float)Of(cfg, "noticeTime"),
            before = (float)Get("introTime");
        Set("introTime", 3.5f);
        Expect(Running(), "nach dem Intro fehlt der Hinweis");
        Set("introTime", 3.4f + seconds + .1f);
        Expect(!Running(), "der Hinweis endet nicht");
        Put(cfg, "noticeTime", 0f);
        Set("introTime", 3.5f);
        Expect(!Running(), "noticeTime 0 schaltet den Hinweis nicht ab");
        Put(cfg, "noticeTime", seconds);
        Set("introTime", before);
    }

    static void CheckRide()
    {
        object cfg = Get("cfg");
        Stand();
        Expect((bool)Call("RoomForDevice"), "auf freier Fläche ist kein Platz für die Fahrt");
        float clock = (float)Get("clock");
        var camera = (Camera)Get("viewCamera");
        Vector3 forward = camera.transform.forward;
        float bearing = Mathf.Atan2(forward.x, forward.z);
        Set("dir", bearing + Mathf.PI);

        Call("Toggle");
        Expect(Mathf.Abs((float)Get("menuBearing") - bearing) < .001f, "Die Tafel folgt der Figur statt der Kamera");
        Expect(
            State == Paused && Riding,
            "Escape startet die Fahrt nicht oder hält das Spiel nicht an"
        );
        float open = Settle();
        Expect(Mathf.Abs(open - .9f) < .06f, "Öffnen dauert " + open + " s");
        Expect(State == Paused && Riding && (float)Get("menuRide") == 1, "Fahrt kommt nicht an");
        Call("Toggle");
        Expect(State == Paused, "Spiel läuft schon während des Schließens");
        float close = Settle();
        Expect(Mathf.Abs(close - .6f) < .06f, "Schließen dauert " + close + " s");
        Expect(State == Playing && !Riding, "Schließen endet nicht im Spiel");
        Expect((float)Get("clock") == clock, "Spieluhr lief in der Pause weiter");

        // Schneller Doppeldruck: kehrt um und endet im Spiel, ein dritter Druck öffnet wieder
        Call("Toggle");
        Ticks(6);
        Call("Toggle");
        Settle();
        Expect(State == Playing && !Riding, "Doppeldruck endet nicht im Spiel");
        Call("Toggle");
        Call("Toggle");
        Settle();
        Expect(State == Playing && !Riding, "zwei Drücke im selben Bild klemmen");
        Call("Toggle");
        Ticks(20);
        Call("Toggle");
        Ticks(5);
        Call("Toggle");
        Settle();
        Expect(
            State == Paused && (float)Get("menuRide") == 1,
            "Umkehren beim Schließen öffnet nicht"
        );
        Call("Toggle");
        Settle();
        var random = new System.Random(7);
        for (int i = 0; i < 400; i++)
        {
            if (random.Next(5) == 0)
                Call("Toggle");
            Ticks(random.Next(12));
            Expect(State == Paused || State == Playing && !Riding, "Fahrt im laufenden Spiel");
        }
        Settle();
        if (State == Paused)
        {
            Call("Toggle");
            Settle();
        }
        Expect(State == Playing && !Riding, "nach wildem Drücken klemmt das Menü");

        // Debug-Menü mitten in der Fahrt: hält sie an, danach geht es weiter
        Call("Toggle");
        Ticks(20);
        float part = (float)Get("menuRide");
        Call("OpenTools");
        Ticks(60);
        Expect((float)Get("menuRide") == part, "Fahrt läuft hinter dem Debug-Menü weiter");
        Expect((float)Call("RidePart", 0f, 1f) == 0, "Debug-Menü zeigt nicht das Spiel");
        Call("CloseTools");
        Settle();
        Expect(
            State == Paused && (float)Get("menuRide") == 1,
            "Fahrt geht nach dem Debug-Menü nicht weiter"
        );
        Set("state", Playing); // zum Beispiel neue Welt aus dem Debug-Menü
        Ticks(1);
        Expect(!Riding, "Fahrt überlebt das Ende der Pause");

        // Fensterwechsel: sofort in 2D
        Call("OnApplicationFocus", false);
        Expect(State == Paused && !Riding, "Fensterwechsel startet eine Fahrt");
        Call("Toggle");

        Set("mild", true);
        Call("Toggle");
        float calm = Settle();
        Expect(calm < open * .6f, "reduzierte Kamerabewegung verkürzt die Fahrt nicht: " + calm);
        Call("Toggle");
        Settle();
        Set("mild", false);
        Put(cfg, "menuOpenTime", 0f);
        Call("Toggle");
        Ticks(1);
        Expect((float)Get("menuRide") == 1, "Öffnungszeit 0 öffnet nicht sofort");
        Put(cfg, "menuOpenTime", .9f);
        Call("Toggle");
        Settle();

        Direct("in der Luft", () => Set("grounded", false));
        Direct("am Seil", () => Set("grapple", .5f));
        Direct("beim Angeln", () => Set("castRun", .5f));
        Direct("mit abgeschalteter Fahrt", () => Put(cfg, "menuRide", 0f));
        Put(cfg, "menuRide", 1f);
        Direct("mit der Kamera an der Wand", () => Set("cameraReach", .16f));
        Direct("bei der Rettung", () => Set("state", Rescue), Rescue);
        Direct("vor einem Hindernis", () =>
        {
            // Vor dem ersten freistehenden Hindernis stehen und es ansehen
            foreach (object solid in (IList)Get("solids"))
            {
                float sx = (float)Of(solid, "x"),
                    sz = (float)Of(solid, "z"),
                    gap = Mathf.Max((float)Of(solid, "rx"), (float)Of(solid, "rz")) + .5f;
                float ground = (float)Call("H", sx, sz - gap);
                if ((float)Of(solid, "y") > ground + .5f || (float)Of(solid, "top") < ground + 2)
                    continue;
                Set("x", sx);
                Set("z", sz - gap);
                Set("y", ground);
                Set("yaw", 0f);
                ((Camera)Get("viewCamera")).transform.rotation = Quaternion.identity;
                return;
            }
        });
        Set("state", Playing);
    }

    /// <summary>Ohne Platz oder festen Stand erscheinen die Optionen sofort und verschwinden sofort.</summary>
    static void Direct(string where, Action arrange, int state = Playing)
    {
        Stand();
        arrange();
        Call("Toggle");
        Expect(State == Paused && !Riding, where + ": Optionen erscheinen nicht sofort");
        Call("Toggle");
        Expect(State == state && !Riding, where + ": Schließen kehrt nicht zurück");
        Stand();
    }

    static int State => (int)Get("state");
    static bool Riding => (bool)Get("rideActive");

    static void Stand()
    {
        Set("state", Playing);
        Set("rideActive", false);
        Set("x", 0f);
        Set("z", 0f);
        Set("y", Call("H", 0f, 0f));
        Set("grounded", true);
        Set("grapple", 0f);
        Set("rodHold", 0f);
        Set("castRun", -1f);
        Set("cameraReach", 1f);
        Set("dialog", 0);
        for (float turn = 0; turn < 6.2f; turn += .3f)
        {
            Set("yaw", turn);
            ((Camera)Get("viewCamera")).transform.rotation = Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0);
            if ((bool)Call("RoomForDevice"))
                return;
        }
    }

    static void Ticks(int count)
    {
        for (int i = 0; i < count; i++)
            Call("TickMenuRide", Frame);
    }

    /// <summary>Lässt die Fahrt zu Ende laufen und liefert ihre Dauer. Nach 5 s gilt sie als verklemmt.</summary>
    static float Settle()
    {
        int count = 0;
        while (Riding && (int)Get("rideWay") != 0 && count++ < 300)
            Ticks(1);
        Expect(count < 300, "Fahrt verklemmt");
        return count * Frame;
    }

    static string Txt(string key, params object[] values)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == "Txt" && m.GetParameters().Length == (values.Length == 0 ? 1 : 2))
                return (string)
                    m.Invoke(
                        game,
                        values.Length == 0 ? new object[] { key } : new object[] { key, values }
                    );
        throw new Exception("Txt gibt es nicht");
    }

    // ---------------------------------------------------------------- Bilder

    static Vector2Int size;
    static string target;

    /// <summary>Bildstreifen der Fahrt in mehreren Lagen, je Szene acht Phasen und die fertige Ansicht.</summary>
    public static void Run()
    {
        target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernMenu").AddComponent<Fernlicht>();
            Call("Awake");
            Set("introTime", 99f);
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Film("day", 1280, 800, 6, -14, .6f, 1, () => { });
            Film("towards_camera", 1280, 800, 6, -14, .6f, 1, () =>
            {
                Set("dir", .6f + 3.1f);
                Set("u", 4 * Mathf.Sin(3.7f));
                Set("w", 4 * Mathf.Cos(3.7f));
                Set("walkRate", 4f);
            });
            Film("suit_night_glove", 1280, 800, 0, -100, .6f, 3, () =>
            {
                Set("coat", true);
                Set("laser", true);
                Set("daylight", 0f);
            });
            Set("coat", false);
            Set("laser", false);
            Film("wide", 1920, 1080, 0, 105, 2.4f, 1, () =>
            {
                Set("crouch", 1f);
            });
            Set("crouch", 0f);
            Film("mild", 1280, 800, 6, -14, .6f, 1, () => Set("mild", true));
            Set("mild", false);
            Sleep("day", 6, -14, .6f, 1, false);
            Sleep("night_suit", 0, -100, .6f, 0, true);
        }
        finally
        {
            Set("uiTestSize", Vector2Int.zero);
            restore();
        }
    }

    /// <summary>Beenden aus dem offenen Menü: Rucksack anziehen, umdrehen, hinlegen, schlafen, abblenden.</summary>
    static void Sleep(string name, float px, float pz, float yaw, float light, bool suit)
    {
        Set("coat", suit);
        Set("daylight", light);
        Set("farewell", -1f);
        Set("quitting", false);
        Set("quitSent", false);
        Film("sleep_" + name, 1280, 800, px, pz, yaw, suit ? 3 : 1, () => Set("daylight", light));
        if (!Directory.Exists(target) || State != Playing)
            return;
        Call("Toggle");
        for (int i = 0; i < 300 && (int)Get("rideWay") != 0; i++)
        {
            Call("TickMenuRide", Frame);
            Render();
        }
        Call("QuitGame");
        var strip = new List<Color32[]>();
        for (int i = 0; i < 900 && !(bool)Get("quitSent"); i++)
        {
            Call("TickMenuRide", Frame);
            Call("TickFarewell", Frame);
            Color32[] picture = Render(i % 26 == 13 ? $"sleep_{name}_q{i / 26:00}" : null);
            if (picture != null)
                strip.Add(picture);
        }
        Sheet(Path.Combine(target, "_quit_" + name + ".png"), strip);
        Set("farewell", -1f);
        Set("quitting", false);
        Set("quitSent", false);
        Set("state", Playing);
        Set("coat", false);
        Set("daylight", 1f);
    }

    /// <summary>Eine Szene: im Spiel einschwingen, öffnen, schließen und dabei Bilder machen.</summary>
    static void Film(
        string name,
        int w,
        int h,
        float px,
        float pz,
        float yaw,
        int biome,
        Action arrange
    )
    {
        string only = Environment.GetEnvironmentVariable("FERN_MENU");
        if (!string.IsNullOrEmpty(only) && !name.Contains(only))
            return;
        size = new Vector2Int(w, h);
        Set("uiTestSize", size);
        FernUi.Attach(game, size);
        Set("state", Playing);
        Set("dayMode", 1);
        Set("daylight", 1f);
        int zone =
            biome == 3 ? 3
            : pz > 50 ? 1
            : 0;
        float ax = (float)Call("RX", zone, px, pz),
            az = (float)Call("RZ", zone, px, pz);
        // Nächste Lichtung, damit keine Pflanze vor der Kamera steht
        for (int i = 0; i < 400 && !Clear(ax, az); i++)
        {
            ax += Mathf.Cos(i * 2.4f) * .12f * i;
            az += Mathf.Sin(i * 2.4f) * .12f * i;
        }
        Set("safeX", ax);
        Set("safeZ", az);
        Set("safeYaw", yaw);
        Call("Spawn");
        Set("fade", 0f);
        Set("life", 80f);
        for (int i = 0; i < 90; i++)
            Call("Sim", 1f / 90);
        Set("yaw", yaw);
        Set("dir", yaw);
        Set("u", 0f);
        Set("w", 0f);
        Set("walkRate", 0f);
        arrange();
        Render();
        Render();
        Call("Toggle");
        Debug.Log($"FernMenu: {name}, Fahrt {Riding}");
        var strip = new List<Color32[]>();
        float[] stops = { 0, .15f, .3f, .45f, .6f, .75f, .9f, 1 };
        int next = 0;
        while (next < stops.Length)
        {
            float ride = (float)Get("menuRide");
            bool shoot = ride >= stops[next] - .001f;
            Color32[] picture = Render(shoot ? $"{name}_{next}" : null);
            if (shoot)
            {
                strip.Add(picture);
                next++;
            }
            else
                Call("TickMenuRide", Frame);
        }
        for (int i = 0; i < 40; i++) // Federn kommen zur Ruhe
        {
            Call("TickMenuRide", Frame);
            Render(i == 39 ? name + "_done" : null);
        }
        Call("Toggle");
        int frames = 0;
        while (Riding && frames++ < 200)
        {
            Call("TickMenuRide", Frame);
            Color32[] picture = Render(frames % 9 == 4 ? $"{name}_close{frames / 9}" : null);
            if (frames % 9 == 4)
                strip.Add(picture);
        }
        strip.Add(Render(name + "_after"));
        Sheet(Path.Combine(target, "_" + name + ".png"), strip);
    }

    static bool Clear(float a, float c)
    {
        foreach (string list in new[] { "props", "decor" })
        foreach (object thing in (IList)Get(list))
            if (
                !(list == "props" && ((string)Of(thing, "id")).StartsWith("g"))
                && new Vector2((float)Of(thing, "x") - a, (float)Of(thing, "z") - c).magnitude < 4
            )
                return false;
        return true;
    }

    /// <summary>Zeichnet Spiel und Oberfläche. Mit Namen wird das Bild gespeichert. Liefert es in halber Größe.</summary>
    static Color32[] Render(string name = null)
    {
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        camera.aspect = size.x / (float)size.y;
        Call("DrawScene", camera.aspect);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.Render();
        RenderTexture.active = screen;
        Color32[] half = null;
        if (name != null)
        {
            FernUi.DrawGui();
            var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            Color32[] full = image.GetPixels32();
            int w = size.x / 2,
                h = size.y / 2;
            half = new Color32[w * h];
            for (int i = 0; i < half.Length; i++)
                half[i] = full[i / w * 2 * size.x + i % w * 2];
            UnityEngine.Object.DestroyImmediate(image);
        }
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(screen);
        return half;
    }

    static void Sheet(string file, List<Color32[]> pictures)
    {
        int w = size.x / 2,
            h = size.y / 2,
            rows = (pictures.Count + 3) / 4;
        var sheet = new Texture2D(4 * w, rows * h, TextureFormat.RGB24, false);
        for (int i = 0; i < pictures.Count; i++)
            sheet.SetPixels32(i % 4 * w, (rows - 1 - i / 4) * h, w, h, pictures[i]);
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    static FieldInfo Field(object thing, string name) =>
        thing.GetType().GetField(name, Any)
        ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Of(object thing, string name) => Field(thing, name).GetValue(thing);

    static void Put(object thing, string name, object value) =>
        Field(thing, name).SetValue(thing, value);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static MethodInfo Method(string name) =>
        typeof(Fernlicht).GetMethod(name, Any)
        ?? throw new Exception("Methode " + name + " gibt es nicht");

    static object Call(string method, params object[] args) => Method(method).Invoke(game, args);
}
