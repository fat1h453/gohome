using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft den Schluss der Geschichte: Fisch abgeben, Gespräch im Iglu, Gorilla unter dem Riesenfelsen, Dank der Tiere,
/// Gorilla als Begleiter, Begrüßung und Schlaf. Es läuft immer die echte Simulation (Sim). FernCheck.Run ruft
/// CheckQuestEnd und CheckPlaces auf.
/// Bilder: -executeMethod FernEnding.Run mit FERN_OUT = Zielordner, FERN_ONLY = einzelne Szenen mit Komma.
/// </summary>
public static class FernEnding
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;
    const int ActionDeliver = 9,
        ActionSit = 18,
        ActionNext = 19,
        ActionFollow = 21;
    const int KindLizard = 7,
        KindMonkey = 8,
        KindGorilla = 6;

    static Fernlicht game;
    static object cfg;
    static Action<bool, string> expect;
    static readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();

    static void Expect(bool ok, string text) => expect(ok, "Schluss: " + text);

    /// <summary>Nur diese Prüfung, ohne den Rest von FernCheck.</summary>
    public static void CheckAlone()
    {
        var errors = new List<string>();
        Action restore = FernCheck.BackupSave();
        try
        {
            void Report(bool ok, string text)
            {
                if (!ok)
                    errors.Add(text);
            }
            var world = NewWorld(42);
            game = world;
            Set("state", 1);
            Set("stage", 10);
            Set("ropes", 3);
            Set("stinger", true);
            Set("coat", true);
            Set("laser", true);
            Set("rod", true);
            CheckQuestEnd(world, Report);
            UnityEngine.Object.DestroyImmediate(world.gameObject);
            CheckPlaces(Report);
        }
        finally
        {
            restore();
        }
        if (errors.Count > 0)
            throw new Exception("FernEnding: " + string.Join(" | ", errors));
        Debug.Log("FernEnding: alles in Ordnung");
    }

    static Fernlicht NewWorld(int seed)
    {
        var world = new GameObject("FernEnding").AddComponent<Fernlicht>();
        game = world;
        Call("Roll", seed);
        Call("Layout");
        return world;
    }

    // ---------------------------------------------------------------- Prüfungen

    /// <summary>Spielt ab dem gefangenen Fisch bis zum Gorilla als Begleiter. Erwartet eine Welt im Questschritt 10.</summary>
    internal static void CheckQuestEnd(Fernlicht world, Action<bool, string> report)
    {
        game = world;
        expect = report;
        cfg = Get("cfg");
        Call("SetDayMode", 1);
        Set("daylight", 1f);
        Set("dialog", 0);
        CheckInvitation();
        CheckTalk();
        CheckPeace();
        CheckFling();
        CheckFollow();
        CheckGreeting();
        CheckSleep();
        Debug.Log("FernEnding: Schluss gespielt");
    }

    static void CheckInvitation()
    {
        float nx = (float)Get("nx"),
            nz = (float)Get("nz");
        // Vor dem Fisch steht der Atmungskanister im Eingang
        Stand(nx - 3, nz + 1);
        Walk(nx - 3, nz - 5, 4);
        Expect((float)Get("z") > nz - 3, "das Iglu ist schon ohne Einladung offen");
        Stand(nx + .3f, nz + 1.7f);
        Call("Nearby");
        Expect(
            (int)Get("action") == ActionDeliver,
            "Fisch lässt sich nicht abgeben, Aktion " + Get("action")
        );
        Call("Interact");
        Expect((int)Get("ending") == 1 && (int)Get("stage") == 11, "Fisch abgeben lädt nicht ein");
        Expect(
            (int)Get("state") == 1,
            "nach dem Fisch läuft das Spiel nicht weiter, Zustand " + Get("state")
        );
        Expect((bool)Get("rod"), "die Angel ist nach dem Fisch weg");
        Stand(nx + 1.6f, nz + 1.6f);
        Play(14);
        Expect((float)Get("hostSeat") >= 1, "der Inuit setzt sich nicht");
        Expect((float)Get("canisterShift") >= 1, "der Eingang bleibt versperrt");
    }

    static void CheckTalk()
    {
        float ix = (float)Property("IglooX"),
            iz = (float)Property("IglooZ");
        Walk(ix, iz + 7.5f, 6);
        Walk(ix, iz + 1.4f, 6);
        Expect(
            Dist(ix, iz + 1.4f) < .5f,
            $"das Iglu ist nicht begehbar, Abstand {Dist(ix, iz + 1.4f):0.0} m"
        );
        Call("Nearby");
        Expect(
            (int)Get("action") == ActionSit,
            "der Stuhl wird nicht angeboten, Aktion " + Get("action")
        );
        Call("Interact");
        Play(6);
        Expect(
            (int)Get("visitStep") == 3 && (float)Get("visitSeat") >= 1,
            "die Figur setzt sich nicht"
        );
        int lines = 0;
        for (; lines < 40 && (int)Get("visitStep") == 3; lines++)
        {
            Expect(
                (int)Get("bubbleId") >= 12 && (float)Get("speechTimer") > 0,
                $"Zeile {lines + 1} fehlt"
            );
            Play(.5f);
            Expect(
                (int)Get("action") == ActionNext,
                $"Zeile {lines + 1} lässt sich nicht weiterblättern"
            );
            Call("Interact");
        }
        Expect(lines == 13, $"der Dialog hat {lines} statt 13 Zeilen");
        Play(4);
        Expect((int)Get("visitStep") == 0, "nach dem Dialog steht die Figur nicht auf");
        Expect((int)Get("ending") == 2, "nach dem Dialog passiert im Dschungel nichts");
        Walk(ix, iz + 1.6f, 4);
        Walk(ix, iz + 8, 6);
        Expect(Dist(ix, iz + 8) < .6f, "aus dem Iglu kommt man nicht mehr heraus");
        Play(16);
        Expect((float)Get("hostWay") <= 0, "der Inuit kommt nicht wieder heraus");
    }

    /// <summary>Kein Dschungeltier greift an, auch nachts nicht. Der Gorilla liegt unter dem Felsen fest.</summary>
    static void CheckPeace()
    {
        Vector3 rock = Rock();
        foreach (int dayMode in new[] { 1, 2 })
        {
            Call("SetDayMode", dayMode);
            Set("daylight", dayMode == 1 ? 1f : 0f);
            foreach (object animal in Creatures)
            {
                int kind = (int)Of(animal, "kind");
                if (kind != KindLizard && kind != KindMonkey && kind != KindGorilla)
                    continue;
                Stand((float)Of(animal, "x") + 1.3f, (float)Of(animal, "z"));
                Set("biome", 0);
                Set("life", 100f);
                Set("invul", 0f);
                bool angry = false,
                    hurt = false;
                for (int i = 0; i < 150; i++)
                {
                    float before = (float)Get("life");
                    Call("Sim", Step);
                    // Die Atemluft wird nur langsam weniger. Bisse der Riesenschnecke zählen nicht, sie bleibt feindlich
                    hurt |= (float)Get("life") < before - 1 && !NightCreatureNear();
                    angry |= (bool)Of(animal, "angry");
                }
                Expect(!angry, Of(animal, "id") + " greift noch an");
                Expect(!hurt, Of(animal, "id") + " verletzt die Figur");
            }
        }
        // Die Szene am Felsen gibt es nur in ihrem Zeitfenster. Sie wechselt, wenn niemand hinsieht
        Set("boulderHold", false);
        Warp(rock.x + 90, rock.z);
        foreach (var (hour, shown) in new[] { (12f, true), (23f, false), (4f, false), (9f, true) })
        {
            Set("dayMode", 0);
            Set("dayPhase", Mathf.Repeat(hour / 24 - .5f, 1));
            Play(1);
            Expect(
                (bool)Property("BoulderScene") == shown,
                $"um {hour} Uhr ist die Szene am Felsen falsch"
            );
            Expect(
                (bool)Call("Exists", "boulder") == shown,
                $"um {hour} Uhr ist das Hindernis des Felsens falsch"
            );
        }
        Call("SetDayMode", 1);
        Play(1);
        object ape = Creatures[13];
        Expect(
            Vector2.Distance(
                new Vector2((float)Of(ape, "x"), (float)Of(ape, "z")),
                new Vector2((float)Get("apeX"), (float)Get("apeZ"))
            ) < .1f
                && (float)Of(Of(ape, "mood"), "prone") > .9f,
            "der Gorilla liegt nicht unter dem Felsen"
        );
        Warp(rock.x + 6, rock.z);
        Play(12);
        int helpers = 0,
            monkeys = 0;
        foreach (object animal in Creatures)
        {
            if ((int)Of(animal, "kind") != KindMonkey || Works(animal))
                continue;
            monkeys++;
            if (Gap(animal, rock.x, rock.z) < 2.9f)
                helpers++;
        }
        Expect(
            helpers == monkeys && monkeys >= 2,
            $"nur {helpers} von {monkeys} Affen helfen am Felsen"
        );
    }

    static void CheckFling()
    {
        Vector3 rock = Rock();
        float turn = TrapTurn;
        Stand(rock.x + 5 * Mathf.Sin(turn), rock.z + 5 * Mathf.Cos(turn));
        bool Flings(bool owned, bool held)
        {
            Set("rod", owned);
            Set("rodInHand", held);
            Set("tap", true);
            Call("Sim", Step);
            Set("attack", 0f);
            return (float)Get("flingClock") >= 0;
        }
        Expect(!Flings(false, true), "der Felsen lässt sich ohne Angel schleudern");
        Expect(!Flings(true, false), "der Felsen fliegt, obwohl die Angel auf dem Rücken hängt");
        Expect((int)Get("action") == 0, "am Felsen erscheint ein Hinweis, Aktion " + Get("action"));
        Expect(Flings(true, true), "Angriff mit der Angel schleudert den Felsen nicht");
        Expect((int)Get("portraitOutfit") >= 0, "die Kleidung für das Gemälde ist nicht vermerkt");
        float highest = 0;
        for (int i = 0; i < 90 * 8; i++)
        {
            Call("Sim", Step);
            highest = Mathf.Max(highest, (float)Get("boulderHeight"));
        }
        Expect(
            highest > (float)Of(cfg, "flingHeight"),
            $"der Felsen fliegt nur {highest:0} m hoch"
        );
        Expect(
            (int)Get("ending") == 3 && (float)Get("flingClock") < 0,
            "der Gorilla ist nicht befreit"
        );
        Expect((int)Get("jungleScene") == 1, "die Tiere bedanken sich nicht");
        object worker = Get("inventor");
        float wx = (float)Of(worker, "x"),
            wz = (float)Of(worker, "z");
        Play(7);
        Expect(!Works(worker) || Gap(worker, wx, wz) < 16, "der Dank reißt den Entwickler-Affen von der Arbeit weg");
        Expect(Gathered(out string missing), "beim Dank fehlt " + missing);
        // Wer die Stiefel nie gewonnen hat, bekommt sie geschenkt. Der Rest des Danks läuft hier noch ab.
        Play((float)Of(cfg, "thanksTime"));
        Expect((int)Get("jungleScene") == 0, "der Dank endet nicht");
    }

    /// <summary>Der Entwickler-Affe arbeitet ab dem Frieden am Wrack und macht bei den Szenen nicht mit.</summary>
    static bool Works(object animal) => (bool)Call("Crafting", animal);

    static bool NightCreatureNear()
    {
        foreach (object animal in Creatures)
            if (Of(animal, "night") != null && Dist((float)Of(animal, "x"), (float)Of(animal, "z")) < 12)
                return true;
        return false;
    }

    static bool Gathered(out string missing)
    {
        missing = "";
        foreach (object animal in Creatures)
        {
            int kind = (int)Of(animal, "kind");
            if (kind != KindLizard && kind != KindMonkey && kind != KindGorilla)
                continue;
            if (Works(animal))
                continue;
            float gap = Dist((float)Of(animal, "x"), (float)Of(animal, "z"));
            if (gap > 7.5f)
                missing += $"{Of(animal, "id")} ({gap:0.0} m) ";
        }
        return missing == "";
    }

    static void CheckFollow()
    {
        object ape = Creatures[13];
        // Wer die Stiefel nie gewonnen hat, bekommt sie zum Dank
        if (!(bool)Get("boots"))
        {
            Expect((bool)Get("bootsDropped"), "die Stiefel gibt es nicht geschenkt");
            var gift = (Vector3)Get("bootsDrop");
            Stand(gift.x, gift.z);
            Play(3); // aufgehoben wird durch Berühren, danach fliegen sie in den Rucksack
            Expect((bool)Get("boots"), "die geschenkten Stiefel lassen sich nicht aufheben");
            // Liegen gelassen und neu geladen: Es gibt sie beim nächsten Treffen wieder
            Set("boots", false);
            Warp((float)Of(ape, "x") + 4, (float)Of(ape, "z"));
            Play(1);
            Expect((bool)Get("bootsDropped"), "vergessene Stiefel gibt es nicht noch einmal");
            Set("bootsDropped", false);
            Set("boots", true);
        }
        Stand((float)Of(ape, "x") + 1.8f, (float)Of(ape, "z"));
        Call("Nearby");
        Expect(
            (int)Get("action") == ActionFollow,
            "Folgen wird nicht angeboten, Aktion " + Get("action")
        );
        Call("Interact");
        Expect((bool)Get("apeFollows"), "Folgen lässt sich nicht einschalten");
        string missing = "";
        for (int biome = 0; biome < 5; biome++)
        {
            ToBiome(biome);
            Set("invul", 9f);
            Play(5);
            if (Dist((float)Of(ape, "x"), (float)Of(ape, "z")) > 12)
                missing += $"Biom {biome} ({Dist((float)Of(ape, "x"), (float)Of(ape, "z")):0} m) ";
            Expect(!(bool)Of(ape, "angry"), "der Begleiter greift die Figur an");
        }
        Expect(missing == "", "der Gorilla kommt nicht nach: " + missing);

        // Im Schnee greift ein Wolf an
        object wolf = Creatures[7];
        Call("Revive", 7);
        Warp((float)Of(wolf, "x") + 5, (float)Of(wolf, "z"));
        Set("laser", false);
        for (int i = 0; i < 90 * 25 && (float)Of(wolf, "health") > 0; i++)
        {
            Set("life", 100f);
            Set("water", 100f);
            Set("heat", 0f);
            Call("Sim", Step);
        }
        Set("laser", true);
        Expect((float)Of(wolf, "health") <= 0, "der Gorilla besiegt den angreifenden Wolf nicht");

        // Ausschalten: Er geht nach Hause
        Stand((float)Of(ape, "x") + 1.5f, (float)Of(ape, "z"));
        Set("y", Of(ape, "y"));
        Call("ToggleFollow");
        Expect(!(bool)Get("apeFollows"), "Folgen lässt sich nicht ausschalten");
        for (int i = 0; i < 90 * 40 && Gap(ape, (float)Get("apeX"), (float)Get("apeZ")) > 6; i++)
        {
            Set("invul", 9f);
            Set("life", 100f);
            Call("Sim", Step);
        }
        float home = Gap(ape, (float)Get("apeX"), (float)Get("apeZ"));
        Expect(home <= 6, $"der Gorilla kehrt nicht zum Bananenbaum zurück ({home:0} m)");
    }

    static void CheckGreeting()
    {
        Set("awayTime", 1f);
        Set("jungleScene", 0);
        Warp(4, -8);
        Play(2);
        Expect((int)Get("jungleScene") == 0, "ein kurzer Ausflug löst schon die Begrüßung aus");
        Set("awayTime", 999f);
        Play(1.5f);
        Expect((int)Get("jungleScene") == 2, "keine Begrüßung bei der Rückkehr");
        Play(6.5f);
        Expect(Gathered(out string missing), "bei der Begrüßung fehlt " + missing);
        Play(8);
    }

    static void CheckSleep()
    {
        Call("SetDayMode", 2);
        Play(25);
        string awake = "";
        foreach (object animal in Creatures)
        {
            int kind = (int)Of(animal, "kind");
            if (kind != KindLizard && kind != KindMonkey && kind != KindGorilla)
                continue;
            if (Works(animal))
                continue;
            Stand((float)Of(animal, "x") + 1.5f, (float)Of(animal, "z"));
            Set("invul", 0f);
            // Der Weg zum Schlafbaum darf dauern: Die Entfernung ist zufällig, und nach 30 s ohne Ankunft geht ein Affe
            // nach kurzer Pause noch einmal los
            for (
                int i = 0;
                i < 90 * 100 && (i < 200 || (float)Of(Of(animal, "mood"), "sleep") < .9f);
                i++
            )
            {
                Set("life", 100f); // sonst erstickt die Figur und alles steht still
                Call("Sim", Step);
            }
            if ((float)Of(Of(animal, "mood"), "sleep") < .9f)
            {
                object tree = Of(animal, "playTree");
                awake +=
                    $"{Of(animal, "id")} (Schritt {Of(animal, "play")}, Pause {Of(animal, "playPause"):0.0}"
                    + (tree == null ? ") " : $", Baum {Gap(animal, (float)Of(tree, "x"), (float)Of(tree, "z")):0.0} m) ");
            }
        }
        Expect(awake == "", "nachts schläft nicht: " + awake);
        Call("SetDayMode", 1);
    }

    /// <summary>In vielen Welten: ebener Boden im Iglu, freier Weg hinein und Platz um den Felsen.</summary>
    internal static void CheckPlaces(Action<bool, string> report)
    {
        expect = report;
        for (int i = 0; i < 12; i++)
        {
            int seed = i < 5 ? new[] { 1, 42, 12345, 20261225, 987654321 }[i] : 900 + i * 131;
            var world = NewWorld(seed);
            cfg = Get("cfg");
            Set("state", 1);
            Call("SetDayMode", 1);
            Set("daylight", 1f);
            Call("JumpToEnding", 1);
            float ix = (float)Property("IglooX"),
                iz = (float)Property("IglooZ"),
                floor = (float)Get("iglooFloor"),
                uneven = 0;
            for (float a = -3; a <= 3; a += .5f)
            for (float c = -3; c <= 3; c += .5f)
                uneven = Mathf.Max(uneven, Mathf.Abs((float)Call("H", ix + a, iz + c) - floor));
            Expect(uneven < .02f, $"Seed {seed}: Boden im Iglu ist {uneven:0.00} m uneben");
            Stand(ix, iz + 8.5f);
            Walk(ix, iz + 1.4f, 7);
            Expect(
                Dist(ix, iz + 1.4f) < .6f,
                $"Seed {seed}: kein freier Weg in das Iglu ({Dist(ix, iz + 1.4f):0.0} m)"
            );
            Call("Nearby");
            Expect((int)Get("action") == ActionSit, $"Seed {seed}: der Stuhl wird nicht angeboten");
            Call("JumpToEnding", 2);
            Vector3 rock = Rock();
            float turn = TrapTurn;
            // Der Testspieler läuft nur geradeaus, von zwei Seiten muss es klappen
            int ways = 0;
            foreach (float side in new[] { 0f, .5f, -.5f, 1f, -1f })
            {
                Warp(rock.x + 11 * Mathf.Sin(turn + side), rock.z + 11 * Mathf.Cos(turn + side));
                Walk(rock.x, rock.z, 4);
                ways += (bool)Call("BoulderInReach") ? 1 : 0;
            }
            Expect(ways >= 2, $"Seed {seed}: der Felsen ist nur von {ways} Seiten zu erreichen");
            UnityEngine.Object.DestroyImmediate(world.gameObject);
        }
        Debug.Log("FernEnding: 12 Welten geprüft");
    }

    // ---------------------------------------------------------------- Bilder

    const int CellWidth = 480,
        CellHeight = 300;
    static readonly List<Color[]> strip = new List<Color[]>();

    [UnityEditor.MenuItem("Fernlicht/Ending pictures")]
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            only = Environment.GetEnvironmentVariable("FERN_ONLY") ?? "";
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernEnding").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Call("SetDayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            Set("fade", 0f);
            void Scene(string name, Action draw)
            {
                if (only != "" && Array.IndexOf(only.Split(','), name) < 0)
                    return;
                strip.Clear();
                Call("SetDayMode", 1);
                draw();
                Sheet(Path.Combine(target, name + ".png"));
                Debug.Log("FernEnding: " + name);
            }
            Scene("igloo", ShowIgloo);
            Scene("talk", ShowTalk);
            Scene("boulder", ShowBoulder);
            Scene("fling", ShowFling);
            Scene("painting", ShowPainting);
            Scene("thanks", ShowThanks);
            Scene("greet", ShowGreeting);
            Scene("follow", ShowFollow);
            Scene("sleep", ShowSleep);
            Scene("burrow", ShowBurrow);
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Einladung, der Inuit auf dem Weg, das Iglu von außen, im Eingang und von innen.</summary>
    static void ShowIgloo()
    {
        float nx = (float)Get("nx"),
            nz = (float)Get("nz"),
            ix = (float)Property("IglooX"),
            iz = (float)Property("IglooZ");
        Call("JumpToEnding", 0);
        Warp(nx + .3f, nz + 1.9f);
        Face(nx, nz);
        Draw(1);
        Snap(.5f, .1f, 4);
        Call("Nearby");
        Call("Interact");
        for (int i = 0; i < 4; i++)
        {
            Draw(i == 0 ? 1.5f : 2);
            Snap(.4f, .15f, 5);
        }
        Draw(8);
        Stand(ix, iz + 8.5f);
        Face(ix, iz);
        Draw(.5f);
        Snap(0, .1f, 4);
        Walk(ix, iz + 4, 4);
        Draw(.1f);
        Snap(0, .15f, 4);
        Walk(ix, iz + 1.6f, 4);
        Draw(.4f);
        foreach (float turn in new[] { 0f, .8f, 1.6f, 2.4f, 3.14f, -.8f, -1.6f, -2.4f })
            Snap(turn, .3f, 4.2f);
        Snap(.6f, -.35f, 4.2f);
    }

    static void ShowTalk()
    {
        float ix = (float)Property("IglooX"),
            iz = (float)Property("IglooZ");
        Call("JumpToEnding", 1);
        Warp(ix, iz + 1.6f);
        Face(ix, iz);
        Draw(1.5f);
        Call("Nearby");
        Call("Interact");
        for (int i = 0; i < 6; i++)
        {
            Draw(.6f);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
        for (int i = 0; i < 3; i++)
        {
            Draw(1.2f);
            strip.Add(Pixels(CellWidth, CellHeight));
            Call("Interact");
        }
        // Ohne die Kamera am Tisch, von mehreren Seiten
        foreach (
            Vector3 eye in new[]
            {
                new Vector3(0, 1.3f, 2.6f),
                new Vector3(-2.6f, 1.6f, 1.6f),
                new Vector3(2.6f, 1.6f, 1.6f),
                new Vector3(0, 1.1f, -2.2f),
            }
        )
            Spy(
                new Vector3(ix, (float)Get("iglooFloor"), iz) + eye,
                new Vector3(ix, (float)Get("iglooFloor") + .8f, iz + .1f)
            );
        for (int i = 0; i < 12; i++)
        {
            Draw(.35f);
            Call("Interact");
        }
        for (int i = 0; i < 5; i++)
        {
            Draw(.5f);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
    }

    static void ShowBoulder()
    {
        Vector3 rock = AtBoulder(8);
        for (int i = 0; i < 4; i++)
        {
            Draw(i == 0 ? 8 : 1);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
        float turn = TrapTurn;
        for (int i = 0; i < 8; i++)
        {
            Draw(.7f);
            float side = turn + new[] { 0f, .7f, 1.5f, 2.4f, 3.1f, -2.4f, -1.5f, -.7f }[i];
            Spy(
                rock + new Vector3(5 * Mathf.Sin(side), 1.2f, 5 * Mathf.Cos(side)),
                rock - Vector3.up * .4f
            );
        }
    }

    static Vector3 AtBoulder(float gap)
    {
        Call("JumpToEnding", 2);
        Vector3 rock = Rock();
        float turn = TrapTurn;
        Warp(rock.x + gap * Mathf.Sin(turn), rock.z + gap * Mathf.Cos(turn));
        Face(rock.x, rock.z);
        Set("dir", Get("yaw"));
        return rock;
    }

    static void ShowFling()
    {
        Vector3 rock = AtBoulder(6);
        Draw(4);
        Call("Nearby");
        Call("Interact");
        float side = TrapTurn + 1.5f;
        var middle = new Vector3((float)Get("x"), (float)Get("y") + 1.2f, (float)Get("z"));
        middle = Vector3.Lerp(middle, rock, .45f);
        foreach (
            float moment in new[]
            {
                .3f,
                .6f,
                .85f,
                1.2f,
                1.8f,
                2.4f,
                2.68f,
                2.8f,
                2.95f,
                3.3f,
                4.2f,
                5.4f,
            }
        )
        {
            while ((float)Get("flingClock") < moment && (float)Get("flingClock") >= 0)
                Draw(Step * 3);
            strip.Add(Pixels(CellWidth, CellHeight));
            Spy(middle + new Vector3(6 * Mathf.Sin(side), .6f, 6 * Mathf.Cos(side)), middle);
        }
    }

    const int PaintingWidth = 640,
        PaintingHeight = 518;

    /// <summary>
    /// Vorlage für das Gemälde im Gorillatempel: Die Figur schleudert den Felsen hoch. Schreibt portrait.png mit drei
    /// Bildern nebeneinander (normal, andere Haut, andere Haare) für Blender/build_story_models.py.
    /// </summary>
    static void ShowPainting()
    {
        Vector3 rock = AtBoulder(6);
        Set("coat", false);
        Draw(4);
        Set("rodInHand", true);
        Call("CastRod");
        Set("screenEffects", 0f);
        while ((float)Get("boulderHeight") < 2.3f)
            Draw(Step);
        Set("daylight", 1f);
        var me = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        Vector3 middle = Vector3.Lerp(me, rock, .45f) + Vector3.up * 1.7f;
        float side = TrapTurn - 1.2f;
        spyFrom = middle + new Vector3(7.4f * Mathf.Sin(side), -.5f, 7.4f * Mathf.Cos(side));
        spyTo = middle;
        Debug.Log($"FernEnding: Gemälde bei flingClock {(float)Get("flingClock"):0.000}");
        Set("hideFigure", true); // die Figur malt das Spiel selbst, siehe Fernlicht.Portrait.cs
        var materials = (Material[])Get("materials");
        var all = new Color[3 * PaintingWidth * PaintingHeight];
        // Haut und Haare in Weiß: Ihre Farbe kommt erst im Spiel von der eigenen Figur
        for (int i = 0; i < 3; i++)
        {
            Color skin = materials[12].GetColor("_SkinTint"),
                hair = materials[13].GetColor("_HairTint");
            foreach (Material m in materials)
                if (m != null)
                {
                    m.SetColor("_SkinTint", i == 1 ? Color.blue : Color.white);
                    m.SetColor("_HairTint", i == 2 ? Color.green : Color.white);
                }
            Color[] one = Pixels(PaintingWidth, PaintingHeight);
            foreach (Material m in materials)
                if (m != null)
                {
                    m.SetColor("_SkinTint", skin);
                    m.SetColor("_HairTint", hair);
                }
            for (int row = 0; row < PaintingHeight; row++)
                Array.Copy(
                    one,
                    row * PaintingWidth,
                    all,
                    row * 3 * PaintingWidth + i * PaintingWidth,
                    PaintingWidth
                );
        }
        spyFrom = null;
        var sheet = new Texture2D(3 * PaintingWidth, PaintingHeight, TextureFormat.RGB24, false);
        sheet.SetPixels(all);
        File.WriteAllBytes(
            Path.Combine(Environment.GetEnvironmentVariable("FERN_OUT"), "portrait.png"),
            sheet.EncodeToPNG()
        );
        Set("hideFigure", false);
        strip.Add(Pixels(CellWidth, CellHeight));
    }

    static void ShowThanks()
    {
        Call("JumpToEnding", 3);
        Warp(4, -8);
        Draw(1);
        Call("StartJungleScene", 1);
        ShowJoy(9);
    }

    static void ShowGreeting()
    {
        Call("JumpToEnding", 3);
        Warp(4, -8);
        Set("awayTime", 999f);
        ShowJoy(5);
    }

    static void ShowJoy(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Draw(i == 0 ? 1.2f : 1.45f);
            strip.Add(Pixels(CellWidth, CellHeight));
            float turn = (float)Get("jungleTurn");
            var here = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
            var front = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            // Über die Schulter der Figur und von vorne auf die Runde
            Spy(here - front * 1.2f + new Vector3(0, 2.2f, 0), here + front * 3 + Vector3.up * .7f);
        }
    }

    static void ShowFollow()
    {
        Call("JumpToEnding", 3);
        Set("apeFollows", true);
        for (int biome = 0; biome < 5; biome++)
        {
            ToBiome(biome);
            Draw(5);
            strip.Add(Pixels(CellWidth, CellHeight));
            Snap(2.6f, .2f, 6);
        }
        // Wolf
        object wolf = Creatures[7];
        Call("Revive", 7);
        Warp((float)Of(wolf, "x") + 6, (float)Of(wolf, "z"));
        Face((float)Of(wolf, "x"), (float)Of(wolf, "z"));
        object ape = Creatures[13];
        Draw(1.5f);
        Put(ape, "wind", 0f);
        Set("laser", false);
        for (int i = 0; i < 90 * 20 && (float)Of(ape, "wind") <= 0; i++)
        {
            Set("life", 100f);
            Set("invul", 0f);
            Call("Sim", Step);
        }
        for (int i = 0; i < 6; i++)
        {
            Draw(.14f);
            var at = new Vector3((float)Of(ape, "x"), (float)Of(ape, "y") + 1, (float)Of(ape, "z"));
            float side = (float)Of(ape, "dir") + 1.5f;
            Spy(at + new Vector3(5 * Mathf.Sin(side), 1, 5 * Mathf.Cos(side)), at);
        }
        Set("apeFollows", false);
    }

    static void ShowSleep()
    {
        Call("JumpToEnding", 3);
        Call("SetDayMode", 2);
        Warp(4, -8);
        Draw(8);
        foreach (int kind in new[] { KindGorilla, KindMonkey, KindLizard })
        {
            object animal = null;
            foreach (object e in Creatures)
                if ((int)Of(e, "kind") == kind)
                    animal = e;
            Stand((float)Of(animal, "x") + 3, (float)Of(animal, "z") + 1);
            Face((float)Of(animal, "x"), (float)Of(animal, "z"));
            Draw(4);
            strip.Add(Pixels(CellWidth, CellHeight));
            var at = new Vector3(
                (float)Of(animal, "x"),
                (float)Of(animal, "y") + .6f,
                (float)Of(animal, "z")
            );
            foreach (float side in new[] { .6f, 2.4f })
                Spy(at + new Vector3(3 * Mathf.Sin(side), 1.1f, 3 * Mathf.Cos(side)), at);
        }
        // Papageien auf den Bananenstauden
        float ax = (float)Get("apeX"),
            az = (float)Get("apeZ");
        Stand(ax - 4, az - 5);
        Face(ax, az);
        Draw(1);
        Spy(
            new Vector3(ax, (float)Call("H", ax, az) + 3.4f, az - 6),
            new Vector3(ax, (float)Call("H", ax, az) + 2.6f, az + 1.5f)
        );
        for (int i = 0; i < 3; i++)
        {
            object bird = ((Array)Get("birds")).GetValue(i);
            var at = new Vector3((float)Of(bird, "x"), (float)Of(bird, "y"), (float)Of(bird, "z"));
            Spy(at + new Vector3(1.3f, .5f, -1.6f), at);
        }
        Call("SetDayMode", 1);
    }

    static void ShowBurrow()
    {
        Set("stage", 7);
        Set("ending", 0);
        Set("boots", false);
        Set("daylight", 1f);
        Call("ResetVisit");
        Call("ResetJungle");
        Set("laser", true);
        Call("Revive", 13);
        object ape = Creatures[13];
        Warp((float)Of(ape, "x"), (float)Of(ape, "z") - 7);
        Set("invul", 30f);
        Draw(.5f);
        Put(ape, "health", 0f);
        Put(ape, "death", 3.24f);
        Put(ape, "respawn", 60f);
        for (int i = 0; i < 12; i++)
        {
            var at = new Vector3(
                (float)Of(ape, "x"),
                (float)Of(ape, "y") + .8f,
                (float)Of(ape, "z")
            );
            Spy(at + new Vector3(2.4f, 1.4f, -3.8f), at);
            Draw(.27f);
        }
    }

    /// <summary>Ein Bild mit der Kamera der Figur, um turn gedreht.</summary>
    static void Snap(float turn, float tilt, float distance)
    {
        float yaw = (float)Get("yaw"),
            pitch = (float)Get("pitch"),
            before = (float)Of(cfg, "distance");
        Set("yaw", yaw + turn);
        Set("pitch", tilt);
        Set("cameraReach", 1f);
        Put(cfg, "distance", distance);
        strip.Add(Pixels(CellWidth, CellHeight));
        Set("yaw", yaw);
        Set("pitch", pitch);
        Put(cfg, "distance", before);
    }

    static Vector3? spyFrom;
    static Vector3 spyTo;

    /// <summary>Ein Bild von einem beliebigen Punkt aus.</summary>
    static void Spy(Vector3 from, Vector3 to)
    {
        spyFrom = from;
        spyTo = to;
        strip.Add(Pixels(CellWidth, CellHeight));
        spyFrom = null;
    }

    static Color[] Pixels(int width, int height)
    {
        Call("DrawScene", width / (float)height);
        var camera = (Camera)Get("viewCamera");
        if (spyFrom.HasValue)
        {
            camera.transform.position = spyFrom.Value;
            camera.transform.rotation = Quaternion.LookRotation(spyTo - spyFrom.Value);
            camera.fieldOfView = 55;
        }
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

    static void Sheet(string file)
    {
        int columns = Mathf.Min(4, strip.Count),
            rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(
            columns * CellWidth,
            rows * CellHeight,
            TextureFormat.RGB24,
            false
        );
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(
                i % columns * CellWidth,
                (rows - 1 - i / columns) * CellHeight,
                CellWidth,
                CellHeight,
                strip[i]
            );
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    // ---------------------------------------------------------------- Testspieler

    static void Play(float seconds)
    {
        for (float t = 0; t < seconds; t += Step)
        {
            Set("life", 100f);
            Set("water", 100f);
            Set("heat", 0f);
            Set("invul", Mathf.Max(3, (float)Get("invul")));
            Call("Sim", Step);
        }
    }

    /// <summary>Wie Play, zeichnet aber dabei, damit sich auch die Haltung der Figur weiterbewegt.</summary>
    static void Draw(float seconds)
    {
        int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Step));
        for (int i = 0; i < steps; i++)
        {
            Play(Step * .9f);
            if (i % 4 == 3 || i == steps - 1)
                Pixels(48, 30);
        }
    }

    static void Stand(float a, float c)
    {
        Set("x", a);
        Set("z", c);
        Set("y", Call("H", a, c));
        Set("grounded", true);
        foreach (string field in new[] { "u", "v", "w", "grapple", "latch", "moveX", "moveZ" })
            Set(field, 0f);
        Set("footing", Get("y"));
    }

    static void Warp(float a, float c)
    {
        Call("WarpTo", a, c, 0);
        Set("invul", 9f);
    }

    /// <summary>Versetzt die Figur in ein Biom: an Bienenstock, Kiste, Iglu oder Teich, sonst in den Dschungel.</summary>
    static void ToBiome(int number)
    {
        float pondA = (float)Get("pondA") + 10,
            pondC = (float)Get("pondC");
        (float, float)[] places =
        {
            (4, -8),
            ((float)Get("hiveX"), (float)Get("hiveZ") + 5),
            ((float)Get("boxX"), (float)Get("boxZ") + 3),
            ((float)Get("nx") + 5, (float)Get("nz") + 5),
            ((float)Call("RX", 4, pondA, pondC), (float)Call("RZ", 4, pondA, pondC)),
        };
        Warp(places[number].Item1, places[number].Item2);
    }

    static void Face(float a, float c) =>
        Set("yaw", Mathf.Atan2(a - (float)Get("x"), c - (float)Get("z")));

    /// <summary>Geht mit der echten Bewegung zu einem Punkt.</summary>
    static void Walk(float a, float c, float seconds)
    {
        for (float t = 0; t < seconds && Dist(a, c) > .25f; t += Step)
        {
            Face(a, c);
            Set("moveX", Mathf.Sin((float)Get("yaw")));
            Set("moveZ", Mathf.Cos((float)Get("yaw")));
            Play(Step * .9f);
        }
        Set("moveX", 0f);
        Set("moveZ", 0f);
        Play(.2f);
    }

    static float Dist(float a, float c) =>
        new Vector2((float)Get("x") - a, (float)Get("z") - c).magnitude;

    static float Gap(object animal, float a, float c) =>
        new Vector2((float)Of(animal, "x") - a, (float)Of(animal, "z") - c).magnitude;

    static float TrapTurn => (float)Get("TrapTurn");

    static Vector3 Rock() => (Vector3)Call("BoulderRest");

    // ---------------------------------------------------------------- Zugriff

    static IList Creatures => (IList)Get("creatures");

    static FieldInfo Field(Type type, string name)
    {
        string key = type.Name + "." + name;
        if (!fields.TryGetValue(key, out FieldInfo field))
        {
            field = type.GetField(name, Any);
            if (field == null)
                throw new Exception("FernEnding: Feld " + key + " fehlt");
            fields[key] = field;
        }
        return field;
    }

    static object Get(string name) => Field(typeof(Fernlicht), name).GetValue(game);

    static void Set(string name, object value) =>
        Field(typeof(Fernlicht), name).SetValue(game, value);

    static object Of(object target, string name) => Field(target.GetType(), name).GetValue(target);

    static void Put(object target, string name, object value) =>
        Field(target.GetType(), name).SetValue(target, value);

    static object Property(string name) => typeof(Fernlicht).GetProperty(name, Any).GetValue(game);

    static object Call(string name, params object[] args)
    {
        foreach (MethodInfo method in typeof(Fernlicht).GetMethods(Any))
            if (method.Name == name && method.GetParameters().Length == args.Length)
                return method.Invoke(game, args);
        throw new Exception("FernEnding: Methode " + name + " fehlt");
    }
}
