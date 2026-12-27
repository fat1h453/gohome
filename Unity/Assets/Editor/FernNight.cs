using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Prüft die Nachttiere und den schlafenden Inuit. FernCheck.Run ruft Check auf.
/// -executeMethod FernNight.Perf misst die Zeit je Bild nachts, einmal ohne und einmal mit Nachttieren.
/// </summary>
public static class FernNight
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;
    static readonly string[] Ids = { "rubberOwl", "tireSnail", "yeti", "kingSquid" };

    static Fernlicht game;

    /// <summary>Nur die Nachttiere, etwa eine Minute: -executeMethod FernNight.CheckAlone</summary>
    public static void CheckAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            Fernlicht world = FernCheck.NewWorld(42);
            Check(world, (good, message) =>
            {
                if (good)
                    return;
                wrong++;
                Debug.Log("FernNight: FEHLER " + message);
            });
            UnityEngine.Object.DestroyImmediate(world.gameObject);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernNight: alles in Ordnung" : $"FernNight: {wrong} Fehler");
    }

    internal static void Check(Fernlicht world, Action<bool, string> expect)
    {
        game = world;
        Set("state", 1);
        Set("fade", 0f);
        Light(1);
        Run(3, Refresh);
        foreach (string id in Ids)
        {
            object animal = Find(id);
            expect((float)Of(animal, "health") <= 0 && Shown(animal) <= 0, id + " ist tagsüber da");
        }
        // Nur die Nachttiere sollen Schaden machen
        foreach (object animal in (IList)Get("creatures"))
        {
            if (Of(animal, "night") != null)
                continue;
            Put(animal, "health", 0f);
            Put(animal, "respawn", -1f);
        }
        Put(Get("cfg"), "smallNight", 2f);
        Light(0);
        foreach (string id in Ids)
            CheckAnimal(id, expect);
        Light(1);
        Run(4, Refresh);
        foreach (string id in Ids)
            expect(Shown(Find(id)) <= 0, id + " bleibt nach der Nacht");
        expect((int)Get("bubblesAlive") == 0, "Blubberblasen bleiben am Tag");
        CheckInuit(expect);
    }

    /// <summary>
    /// Stellt die Figur auf den freiesten Platz im Biom. Die Tiere prallen an Bäumen ab, im Dickicht träfen sie selten.
    /// </summary>
    static void Clearing(object animal, int biome)
    {
        float bestX = 0,
            bestZ = 0,
            best = -1;
        for (int i = 0; i < 500; i++)
        {
            float a = UnityEngine.Random.Range(-170f, 170f),
                c = UnityEngine.Random.Range(-170f, 170f);
            if (
                (int)Call("Zone", a, c) != biome
                || (float)Call("Edge", a, c) > -14
                || (float)Call("H", a, c) < -.4f
            )
                continue;
            float room = 12;
            foreach (object o in (IList)Get("solids"))
                room = Mathf.Min(
                    room,
                    Vector2.Distance(
                        new Vector2(a, c),
                        new Vector2((float)Of(o, "x"), (float)Of(o, "z"))
                    ) - (float)Of(o, "r")
                );
            if (room <= best)
                continue;
            best = room;
            bestX = a;
            bestZ = c;
        }
        Stand(bestX, bestZ, biome);
        Put(animal, "x", bestX + 6);
        Put(animal, "z", bestZ);
        Put(animal, "y", Call("H", bestX + 6, bestZ));
    }

    /// <summary>Erscheint, warnt vor jedem Treffer, trifft eine stehende Figur und lässt sich ausweichen.</summary>
    static void CheckAnimal(string id, Action<bool, string> expect)
    {
        object animal = Find(id);
        int biome = (int)Of(((IDictionary)Get("speciesTable"))[id], "biome");
        UnityEngine.Random.InitState(id.Length * 7 + biome); // jeder Lauf prüft dasselbe
        // Freier Platz: Heimatplatz des Tiers, die Figur steht einige Meter daneben
        Stand((float)Of(animal, "ox"), (float)Of(animal, "oz"), biome);
        Run(3, Refresh);
        expect(
            Shown(animal) >= 1 && (float)Of(animal, "health") > 0,
            id + " erscheint nachts nicht"
        );
        Clearing(animal, biome);

        foreach (bool dodge in new[] { false, true })
        {
            int attacks = 0,
                hits = 0,
                early = 0;
            float warned = 0,
                lost = 0,
                shortest = 99;
            bool open = false,
                struck = false;
            float homeX = (float)Get("x"),
                homeZ = (float)Get("z");
            Call("ClearHazards");
            Call("CalmDown", animal);
            Run(60, () =>
            {
                lost += 1000 - (float)Get("life");
                if ((float)Get("life") < 1000)
                {
                    if (!struck)
                        hits++;
                    struck = true;
                    if (!open)
                        early++;
                }
                Refresh();
                int phase = (int)Of(Of(animal, "night"), "phase");
                if (phase == 1)
                {
                    if (warned <= 0)
                    {
                        attacks++;
                        struck = false;
                    }
                    warned += Step;
                    open = true;
                }
                else if (warned > 0)
                {
                    shortest = Mathf.Min(shortest, warned);
                    warned = 0;
                }
                if (!dodge)
                    return;
                // Beim Schlag quer zur Angriffsrichtung davonlaufen, danach zurück auf den Platz
                float x = (float)Get("x"),
                    z = (float)Get("z");
                var away = new Vector2(homeX - x, homeZ - z);
                if (phase == 2 || phase == 1 && warned > .8f || (int)Get("bubblesAlive") > 0)
                {
                    float angle = Mathf.Atan2(
                        x - (float)Of(animal, "x"),
                        z - (float)Of(animal, "z")
                    );
                    angle += id == "kingSquid" ? .5f : 1.5708f;
                    away = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                }
                away = Vector2.ClampMagnitude(away * 90, 4) * Step;
                Call("Resolve", x + away.x, (float)Get("y"), z + away.y, .3f, 1.8f, true);
                Set("x", (float)Get("solvedX"));
                Set("z", (float)Get("solvedZ"));
                Set("y", (float)Call("H", (float)Get("x"), (float)Get("z")));
            });
            Debug.Log(
                $"FernNight: {id} {(dodge ? "Ausweichen" : "Stillstehen")}: {attacks} Angriffe, {hits} Treffer, "
                    + $"{lost:0} HP in 60 s, kürzeste Warnung {shortest:0.00} s"
            );
            expect(attacks > 0, id + " greift nicht an");
            expect(early == 0, id + " trifft ohne Warnung");
            expect(attacks == 0 || shortest > .55f, id + " warnt nur " + shortest + " s");
            if (dodge)
                expect(
                    hits <= attacks * .5f,
                    $"{id}: Ausweichen hilft nicht, {hits} von {attacks} treffen"
                );
            else
                expect(hits >= attacks * .5f, $"{id}: nur {hits} von {attacks} Angriffen treffen");
            Stand(homeX, homeZ, biome);
        }

        Put(animal, "health", 0f);
        Put(animal, "death", 3.24f);
        Put(animal, "respawn", 20f);
        Run(4, Refresh);
        expect((float)Of(animal, "health") <= 0, id + " steht sofort wieder auf");
        if (id == "kingSquid")
            TakeGift(animal, biome, expect);
        // Der Jeti kommt nach seiner eigenen, ausgelosten Zeit wieder, siehe FernTale.CheckVisits
        if (id == "yeti")
            Set("yetiWait", 10f);
        Run(20, Refresh);
        expect((float)Of(animal, "health") > 0 && Shown(animal) >= 1, id + " kehrt nicht zurück");
    }

    /// <summary>Der Königstintenfisch kniet mit der Eisbanane, bis die Figur kommt. Erst danach läuft seine Zeit.</summary>
    static void TakeGift(object squid, int biome, Action<bool, string> expect)
    {
        expect(
            Get("bananaGiver") == squid && Shown(squid) >= 1,
            "kingSquid kniet nicht mit der Eisbanane"
        );
        Stand((float)Of(squid, "x") + 1.2f, (float)Of(squid, "z"), biome);
        Run(4, Refresh);
        expect((bool)Get("bananaOwned"), "kingSquid übergibt die Eisbanane nicht");
        expect(Get("bananaGiver") == null, "kingSquid geht nach der Übergabe nicht");
        Put(squid, "respawn", 16f);
    }

    /// <summary>Nachts weg und nicht ansprechbar, Tür zu; morgens wieder da. Auch bei fester Tageszeit.</summary>
    static void CheckInuit(Action<bool, string> expect)
    {
        float nx = (float)Get("nx"),
            nz = (float)Get("nz");
        bool Talks()
        {
            Stand(nx + 1.2f, nz + 1.2f, 3);
            Call("Nearby");
            return (int)Get("action") == 7;
        }
        bool Solid(string id) => (bool)Call("Exists", id);
        void Hold()
        {
            Refresh();
            Call("TickHost", Step);
        }
        bool Home() => (bool)Get("InuitHome");
        Light(1);
        Run(12, Hold);
        expect(Talks(), "Inuit ist am Tag nicht ansprechbar");
        expect(Home() && !Solid("iglooDoor"), "Iglu ist am Tag zu");
        Light(0);
        Run(2, Hold);
        expect(!Talks(), "Inuit ist auf dem Weg ins Bett ansprechbar");
        Run(12, Hold);
        expect(!Talks(), "Inuit ist nachts ansprechbar");
        expect(!Home() && Solid("iglooDoor"), "Iglu ist nachts offen");
        expect((float)Get("snoreAge") < 5, "Inuit schnarcht nicht");
        // Durch die Tür kommt niemand
        Call("Resolve", nx - 3, (float)Call("H", nx - 3, nz - 1.65f), nz - 1.5f, .3f, 1.8f, false);
        expect((float)Get("solvedZ") > nz - 1.5f, "Iglutür hält nicht");
        // Wer darin steht, wird nicht eingeschlossen
        Stand(nx - 3, nz - 6, 3);
        Run(2, Hold);
        expect(!Solid("iglooDoor"), "Tür schließt die Figur ein");
        Stand(nx + 4, nz + 4, 3);
        Light(1);
        Run(14, Hold);
        expect(Talks(), "Inuit ist am Morgen nicht ansprechbar");
        expect(Home() && !Solid("iglooDoor"), "Iglu bleibt am Morgen zu");
        // Kein Einschlafen mitten im Gespräch
        Stand(nx + 1.2f, nz + 1.2f, 3);
        Set("dialog", 1);
        Light(0);
        Run(1, Hold);
        expect((bool)Get("InuitHome"), "Inuit geht mitten im Gespräch");
        Set("dialog", 0);
        Light(1);
    }

    static object Find(string id)
    {
        foreach (object animal in (IList)Get("creatures"))
            if ((string)Of(animal, "id") == id)
                return animal;
        throw new Exception(id + " fehlt");
    }

    static float Shown(object animal) => (float)Of(Of(animal, "night"), "shown");

    static void Light(float daylight)
    {
        Set("dayMode", daylight > .5f ? 1 : 2);
        Set("daylight", daylight);
    }

    static void Stand(float x, float z, int biome)
    {
        Set("x", x);
        Set("z", z);
        Set("y", (float)Call("H", x, z));
        Set("biome", biome);
    }

    static void Refresh()
    {
        Set("life", 1000f);
        Set("invul", 0f);
        Set("u", 0f);
        Set("w", 0f);
        Set("state", 1);
        Set("fade", 0f);
        Set("feedbackTimer", 0f);
    }

    static void Run(float seconds, Action each)
    {
        var wildlife =
            (Action<float>)
                Delegate.CreateDelegate(
                    typeof(Action<float>),
                    game,
                    typeof(Fernlicht).GetMethod("Wildlife", Any)
                );
        for (float t = 0; t < seconds; t += Step)
        {
            Set("clock", (float)Get("clock") + Step);
            wildlife(Step);
            each();
        }
    }

    /// <summary>Zeit je Bild nachts in den Biomen der Nachttiere, ohne und mit Tier samt Angriff vor der Kamera.</summary>
    public static void Perf()
    {
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernNight").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Refresh();
            Light(0);
            var screen = new RenderTexture(1280, 800, 24);
            foreach (string id in Ids)
            {
                object animal = Find(id);
                int biome = (int)Of(((IDictionary)Get("speciesTable"))[id], "biome");
                Stand((float)Of(animal, "ox"), (float)Of(animal, "oz"), biome);
                Set("camY", (float)Get("y"));
                Run(3, Refresh);
                var spent = new double[2];
                for (int round = 0; round < 7; round++)
                for (int side = 0; side < 2; side++)
                {
                    // Tier 4 m vor die Figur, mitten im Angriff
                    Put(animal, "x", (float)Get("x") + 4);
                    Put(animal, "z", (float)Get("z"));
                    Put(animal, "y", (float)Call("H", (float)Get("x") + 4, (float)Get("z")));
                    Put(Of(animal, "night"), "shown", side == 0 ? 0f : 1f);
                    Call("ClearBubbles");
                    if (side == 1 && id == "kingSquid")
                        for (int i = 0; i < 9; i++)
                            Call("SendBubble", animal, i);
                    Set("bubblesAlive", side == 1 && id == "kingSquid" ? 9 : 0);
                    double time = Measure(screen);
                    if (round > 0)
                        spent[side] += time / 6;
                }
                Debug.Log(
                    $"FernPerf: Nacht, {id} (Biom {biome})  ohne {spent[0]:0.00} ms  mit {spent[1]:0.00} ms je Bild"
                );
            }
            // Rechenzeit der Tiere je Simulationsschritt
            Set("fade", 0f);
            Run(2, Refresh);
            var watch = Stopwatch.StartNew();
            Run(20, Refresh);
            Debug.Log(
                $"FernPerf: Wildlife nachts {watch.Elapsed.TotalMilliseconds / 1800:0.000} ms je Schritt"
            );
            UnityEngine.Object.DestroyImmediate(screen);
        }
        finally
        {
            restore();
        }
    }

    static double Measure(RenderTexture screen)
    {
        const int frames = 30;
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            Set("yaw", 1.2f + .7f * i / frames);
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

    static object Of(object target, string field) =>
        target.GetType().GetField(field, Any).GetValue(target);

    static void Put(object target, string field, object value) =>
        target.GetType().GetField(field, Any).SetValue(target, value);

    static object Get(string name)
    {
        FieldInfo field = typeof(Fernlicht).GetField(name, Any);
        return field != null
            ? field.GetValue(game)
            : typeof(Fernlicht).GetProperty(name, Any).GetValue(game);
    }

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
