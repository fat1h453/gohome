using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Headless-Prüfungen für Weltgenerierung und Quest.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernCheck.Run -logFile check.log
/// </summary>
public static class FernCheck
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    // Fingerabdrücke der Welten. Ändert sich einer, sehen bekannte Seeds anders aus als bisher.
    static readonly Dictionary<int, string> KnownWorlds = new Dictionary<int, string>
    {
        { 1, "d0388a10df227945/14772" },
        { 42, "d1d3fdb847c2cd00/14634" },
        { 12345, "1fdca1dc00bc7cb8/14631" },
        { 20261225, "7ab843e03d2e4f48/14577" },
        { 987654321, "944c89e6a9ed5d02/14678" },
    };

    static readonly List<string> errors = new List<string>();

    [MenuItem("Fernlicht/Check world and quest")]
    public static void Run()
    {
        errors.Clear();
        var restore = BackupSave();
        try
        {
            foreach (int seed in KnownWorlds.Keys)
                CheckWorld(seed);
            CheckQuest();
            CheckSettings();
            CheckAnimals();
            CheckSmallAnimals();
            CheckRockets();
            CheckBears();
            CheckStations();
            var starWorld = NewWorld(42);
            FernStar.Check(starWorld, Expect);
            FernWelt.Check(starWorld, Expect);
            UnityEngine.Object.DestroyImmediate(starWorld.gameObject);
            var figureWorld = NewWorld(42);
            FernFigure.Check(figureWorld, Expect);
            UnityEngine.Object.DestroyImmediate(figureWorld.gameObject);
            FernTerminal.Check(Expect);
            FernBlows.Check(Expect);
            FernWild.Check(Expect);
            FernGear.Check(NewWorld, KnownWorlds.Keys, Expect);
            FernGear.CheckSaga(NewWorld, Expect);
            FernEnding.CheckPlaces(Expect);
            var nightWorld = NewWorld(42);
            FernNight.Check(nightWorld, Expect);
            UnityEngine.Object.DestroyImmediate(nightWorld.gameObject);
            var menuWorld = NewWorld(42);
            FernMenu.Check(menuWorld, Expect);
            UnityEngine.Object.DestroyImmediate(menuWorld.gameObject);
            ExportIntro();
        }
        finally
        {
            restore();
        }
        if (errors.Count > 0)
            throw new Exception("FernCheck: " + string.Join(" | ", errors));
        Debug.Log("FernCheck: alles in Ordnung");
    }

    static void CheckWorld(int seed)
    {
        var game = NewWorld(seed);
        string print = Fingerprint(game);
        Debug.Log($"FernCheck: Seed {seed} = {print}");
        if (KnownWorlds.TryGetValue(seed, out string known))
            Expect(known == print, $"Seed {seed} erzeugt eine andere Welt");
        Expect((int)Call(game, "Zone", 0f, 0f) == 0, $"Seed {seed}: Mitte ist kein Dschungel");
        int sum = 0;
        foreach (string side in new[] { "north", "east", "south", "west" })
            sum += 1 << (int)Get(game, side);
        Expect(sum == 30, $"Seed {seed}: Außenregionen sind nicht vollständig");
        var peaks = (IList)Get(game, "peaks");
        Expect(peaks.Count == 5, $"Seed {seed}: Greifhaken-Plattformen fehlen");
        for (int i = 0; i < peaks.Count; i++)
        {
            object a = Call(game, "Anchor", i),
                b = Call(game, "Anchor", i + 1);
            float dx = (float)Get(a, "x") - (float)Get(b, "x"),
                dz = (float)Get(a, "z") - (float)Get(b, "z");
            float gap = Mathf.Sqrt(dx * dx + dz * dz);
            Expect(gap <= 37, $"Seed {seed}: Station {i} bis {i + 1} ist {gap:0.0} m weit");
        }
        CheckSolidGrid(game, seed);
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>Kollision mit Suchraster (World/Fernlicht.SolidGrid.cs) und mit der ganzen Liste muss exakt gleich sein.</summary>
    static void CheckSolidGrid(Fernlicht game, int seed)
    {
        var solids = (IList)Get(game, "solids");
        var random = new System.Random(seed);
        float Pick(float low, float high) => low + (float)random.NextDouble() * (high - low);
        int wrong = 0,
            touched = 0;
        for (int i = 0; i < 1500; i++)
        {
            // Dicht an einem Hindernis, manchmal mittendrin, dazu Strecken bis über den Rand des Rasters
            object solid = solids[random.Next(solids.Count)];
            float room = (float)Get(solid, "r") + 1.5f,
                a = (float)Get(solid, "x") + Pick(-room, room),
                c = (float)Get(solid, "z") + Pick(-room, room),
                b = (float)Get(solid, "y") + Pick(-.5f, 2.5f),
                radius = Pick(.2f, 1.6f),
                dx = Pick(-6, 6),
                dz = Pick(-6, 6);
            var results = new string[2];
            for (int way = 0; way < 2; way++)
            {
                Set(game, "gridOff", way == 1);
                Call(game, "Resolve", a, b, c, radius, 1.19f, false);
                results[way] = "";
                foreach (
                    string field in new[] { "solvedX", "solvedZ", "solvedFloor", "solvedRoof" }
                )
                    results[way] += ((float)Get(game, field)).ToString("R") + " ";
                if (way == 0 && (float)Get(game, "solvedX") != a)
                    touched++;
                results[way] += (
                    (float)Call(game, "Segment", a, b, c, dx, 0f, dz, .1f, false)
                ).ToString("R");
            }
            if (results[0] != results[1])
                wrong++;
        }
        Set(game, "gridOff", false);
        Expect(wrong == 0, $"Seed {seed}: Suchraster weicht bei {wrong} von 1500 Proben ab");
        Expect(touched > 200, $"Seed {seed}: nur {touched} Proben berühren ein Hindernis");
    }

    /// <summary>Spielt die Quest mit den echten Spielmethoden durch, vom Handschuh bis zum Gorilla als Begleiter.</summary>
    static void CheckQuest()
    {
        var game = NewWorld(42);
        Set(game, "state", 1);
        Act(game, 7);
        Expect(!(bool)Get(game, "laser"), "Quest: Handschuh gibt es schon ohne Schneeanzug");
        // Das Känguru verliert das Seil nach einem Schlag von hinten, dazu kommt der Stachel
        Set(Get(game, "cfg"), "ropeChance", 100f);
        object kangaroo = FindAnimal(game, "kangaroo");
        Call(game, "TickDrops", 1f / 90);
        Expect(Get(game, "ropeCarrier") == kangaroo, "Quest: Das Känguru trägt das Seil nicht");
        ThrowAt(game, kangaroo, .6f);
        Expect((float)Get(kangaroo, "health") > 0, "Quest: Ein Schneeball besiegt das Känguru");
        float back = (float)Get(kangaroo, "dir");
        StandAt(
            game,
            (float)Get(kangaroo, "x") - 1.2f * Mathf.Sin(back),
            (float)Get(kangaroo, "y"),
            (float)Get(kangaroo, "z") - 1.2f * Mathf.Cos(back)
        );
        // Der Schlag geht dorthin, wohin die Kamera blickt
        Set(game, "yaw", back);
        Set(game, "dir", back);
        Set(game, "ang", back);
        Call(game, "Impact", 0);
        Expect((float)Get(kangaroo, "health") <= 0, "Quest: Känguru übersteht den Schlag von hinten");
        Call(game, "TickDrops", 1f / 90);
        Expect((bool)Get(game, "ropeDropped"), "Quest: Känguru lässt das Seil nicht fallen");
        var rope = (Vector3)Get(game, "ropeDrop");
        StandAt(game, rope.x + 3, rope.y, rope.z);
        Touch(game);
        Expect((int)Get(game, "ropes") == 0, "Quest: Seil kommt schon aus drei Metern");
        StandAt(game, rope.x + .8f, rope.y, rope.z);
        Expect((int)Get(game, "action") != 1, "Quest: Seil braucht noch eine Taste");
        Touch(game);
        Expect((int)Get(game, "ropes") == 1, "Quest: Seil wird bei Berührung nicht aufgehoben");
        Expect((int)Get(game, "stage") == 1, "Quest: Seil bringt den Fortschritt nicht weiter");
        Set(game, "stinger", true);
        Call(game, "Assemble");
        Expect((bool)Property(game, "HasGrapple"), "Quest: kein Greifhaken");
        StandAt(
            game,
            (float)Get(game, "boxX") + 1.5f,
            (float)Call(game, "H", Get(game, "boxX"), Get(game, "boxZ")),
            (float)Get(game, "boxZ")
        );
        Expect((int)Get(game, "action") == 12, "Quest: Kiste wird nicht angeboten");
        Act(game, 12);
        Expect((bool)Get(game, "coat"), "Quest: kein Schneeanzug");
        Act(game, 7);
        Expect((bool)Get(game, "laser"), "Quest: kein Schneeball-Handschuh");

        object gorilla = ((IList)Get(game, "creatures"))[13];
        ThrowAt(game, gorilla);
        Expect((float)Get(gorilla, "health") <= 0, "Quest: Gorilla lässt sich nicht besiegen");
        Call(game, "TickDrops", 1f / 90);
        Expect((bool)Get(game, "bootsDropped"), "Quest: Gorilla lässt die Stiefel nicht fallen");
        Expect((int)Get(game, "stage") == 8, "Quest: Gorilla bringt noch die Angel");
        var found = (Vector3)Get(game, "bootsDrop");
        StandAt(game, found.x + .8f, found.y, found.z);
        Touch(game);
        Expect((bool)Get(game, "boots"), "Quest: Stiefel werden bei Berührung nicht aufgehoben");
        Expect((bool)Call(game, "Stowing", "boots"), "Quest: Stiefel fliegen nicht an ihren Platz");
        for (int i = 0; i < 180; i++)
            Call(game, "TickStow", 1f / 90);
        Expect(!(bool)Call(game, "Stowing", "boots"), "Quest: Stiefel kommen nie an");
        // Die Angel gibt es nur oben auf der Felsnadel
        float rodX = (float)Get(game, "dropX"),
            rodZ = (float)Get(game, "dropZ");
        StandAt(game, rodX + 1.9f, (float)Call(game, "H", rodX, rodZ), rodZ);
        Expect((int)Get(game, "action") != 15, "Quest: Angel ist vom Boden aus erreichbar");
        StandAt(game, rodX + .5f, (float)Get(game, "dropY"), rodZ);
        Expect((int)Get(game, "action") == 15, "Quest: Angel wird nicht angeboten");
        Act(game, 15);
        Expect((int)Get(game, "stage") == 9, "Quest: Angel bringt den Fortschritt nicht weiter");
        Expect((bool)Get(game, "rod"), "Quest: Angel lässt sich nicht aufheben");

        object fish = ((IList)Get(game, "creatures"))[14];
        float fishX = (float)Get(fish, "x"),
            fishZ = (float)Get(fish, "z"),
            range = (float)Get(Get(game, "cfg"), "fishing");
        // Der trockenste Platz in Reichweite
        Vector3 shore = Vector3.down * 99;
        for (float away = 1.5f; away < range - .4f; away += .4f)
        for (float turn = 0; turn < 6.2f; turn += .3f)
        {
            float a = fishX + away * Mathf.Sin(turn),
                c = fishZ + away * Mathf.Cos(turn),
                floor = (float)Call(game, "H", a, c);
            if (floor > shore.y)
                shore = new Vector3(a, floor, c);
        }
        StandAt(game, shore.x, shore.y, shore.z);
        Set(game, "grounded", true);
        for (int i = 0; i < 90; i++)
            Call(game, "Sim", 1f / 90);
        // Die Angel ist ein Handgegenstand: ausrüsten und mit der Angriffstaste auswerfen
        Set(game, "rodInHand", true);
        Expect((int)Get(game, "action") != 14, "Quest: am Fisch erscheint ein Hinweis");
        for (int cast = 0; cast < 4 && (int)Get(game, "stage") == 9; cast++)
        {
            Set(game, "tap", true);
            Call(game, "Sim", 1f / 90);
            Set(game, "tap", false);
            for (int i = 0; i < 90 * 3; i++)
                Call(game, "Sim", 1f / 90);
        }
        Expect(
            (int)Get(game, "stage") == 10,
            $"Quest: Fisch lässt sich nicht fangen, Ufer {shore}, am Boden {Get(game, "grounded")}, Geste {Get(game, "gesture")}, Fische {Call(game, "FishInReach", 0f)}"
        );

        Call(game, "Revive", 13);
        ThrowAt(game, gorilla);
        Call(game, "TickDrops", 1f / 90);
        Expect(
            (int)Get(game, "stage") == 10 && !(bool)Get(game, "bootsDropped"),
            "Quest: zweiter Sieg über den Gorilla wirft den Fortschritt zurück"
        );

        // Der Schluss: Fisch abgeben, Besuch im Iglu, Riesenfelsen, Begleiter
        FernEnding.CheckQuestEnd(game, Expect);
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>
    /// Debug-Menü: Vorgaben, Bereiche, temporäre Änderung, Speichern, Verwerfen und eigenes Preset für jeden Wert.
    /// </summary>
    static void CheckTools(Fernlicht game)
    {
        foreach (string key in StoredKeys())
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.SetInt("fernlicht.particleDensity2Applied", 1);
        foreach (string source in new[] { "audioOut", "ambientOut", "foley" })
            Set(game, source, game.gameObject.AddComponent<AudioSource>());
        var tools = (Array)Call(game, "Tools");
        var presets = new HashSet<string>();
        float Value(object tool) => ((Func<float>)Get(tool, "get"))();
        foreach (object tool in tools)
        {
            string key = (string)Get(tool, "key");
            float low = (float)Get(tool, "low"),
                high = (float)Get(tool, "high"),
                standard = (float)Get(tool, "standard");
            Expect(Value(tool) == standard, $"{key}: startet mit {Value(tool)} statt {standard}");
            foreach (string field in new[] { "standard", "cozy", "hard" })
                Expect(
                    low <= (float)Get(tool, field) && (float)Get(tool, field) <= high,
                    $"{key}: {field} liegt außerhalb des Bereichs"
                );
            Expect(presets.Add((string)Get(tool, "presetKey")), key + ": Preset-Name doppelt");
        }
        Call(game, "LoadTuning");
        Expect((int)Call(game, "ChangedTools") == 0, "Debug-Menü: nach dem Laden schon geändert");

        // Jeder Wert einmal geändert. Abhängige Werte passen sich an, deshalb zählt der Stand danach.
        void ChangeAll(float part)
        {
            foreach (object tool in tools)
                Call(
                    game,
                    "ChangeTool",
                    tool,
                    Mathf.Lerp((float)Get(tool, "low"), (float)Get(tool, "high"), part)
                );
        }
        var original = (float[])Call(game, "ToolValues");
        ChangeAll(.6f);
        var changed = (float[])Call(game, "ToolValues");
        Expect(
            (int)Call(game, "ChangedTools") > 100,
            "Debug-Menü: Änderungen werden nicht erkannt"
        );
        Expect(!PlayerPrefs.HasKey("solstice.cfg.gravity"), "Debug-Menü: speichert ungefragt");
        Call(game, "LoadTuning");
        Same(game, changed, "Laden verwirft temporäre Werte", true);
        Call(game, "Preset", true);
        Call(game, "DiscardTools");
        Same(game, original, "Verwerfen stellt den alten Wert nicht her", false);
        Call(game, "Preset", false);
        Same(game, changed, "eigenes Preset stellt den Wert nicht her", false);
        Call(game, "KeepTools");
        Expect(
            (int)Call(game, "ChangedTools") == 0,
            "Debug-Menü: nach dem Speichern noch geändert"
        );
        Expect(
            !PlayerPrefs.HasKey("fernlicht.hpSkillLevel"),
            "Debug-Menü: speichert Fertigkeitsstufen, das darf nur das Terminal"
        );
        Set(game, "tools", null);
        Call(game, "LoadTuning");
        Same(game, changed, "wird nicht gespeichert", false);
        Call(game, "BuiltInPreset", 2);
        Call(game, "BuiltInPreset", 1);
        foreach (object tool in (Array)Call(game, "Tools"))
            if (
                !(bool)Get(tool, "live")
                && !(bool)Get(tool, "shared")
                && Array.IndexOf(new[] { "Camera", "Menus", "Hologram", "Menu Hologram", "Menu Touch", "Monitors" }, (string)Get(tool, "page"))
                    < 0
            )
                Expect(
                    Value(tool) == (float)Get(tool, "standard"),
                    Get(tool, "key") + ": Preset Standard setzt die Vorgabe nicht"
                );
    }

    /// <summary>Vergleicht alle Einstellwerte. skipLive lässt laufende und sofort gespeicherte Werte aus.</summary>
    static void Same(Fernlicht game, float[] wanted, string problem, bool skipLive)
    {
        var tools = (Array)Call(game, "Tools");
        for (int i = 0; i < tools.Length; i++)
        {
            object tool = tools.GetValue(i);
            if (skipLive && (bool)Get(tool, "live") || (bool)Get(tool, "shared"))
                continue;
            float now = ((Func<float>)Get(tool, "get"))();
            Expect(now == wanted[i], $"{Get(tool, "key")}: {problem} ({now} statt {wanted[i]})");
        }
    }

    static void CheckSettings()
    {
        var game = new GameObject("FernCheck").AddComponent<Fernlicht>();
        var values = (float[])Call(game, "ToolValues");
        var names = (string[])Call(game, "ToolNames");
        Expect(
            values.Length == names.Length,
            $"Debug-Menü: {values.Length} Werte, aber {names.Length} Namen"
        );
        Expect(
            new HashSet<string>(names).Count == names.Length,
            "Debug-Menü: doppelte Speichernamen"
        );
        CheckTools(game);
        // Todesbildschirm: Nach Ablauf der Todessequenz muss der Zustand weiterschalten
        Set(game, "state", 8);
        Set(game, "deathTimer", 2.19f);
        Call(game, "Sim", .05f);
        Expect((int)Get(game, "state") == 7, "Todessequenz endet nicht");
        // Ein Schneeball muss im Gelände enden
        UnityEngine.Object.DestroyImmediate(game.gameObject);
        game = NewWorld(42);
        Set(game, "snowballPosition", new Vector3(0, (float)Call(game, "H", 0f, 0f) + .1f, 0));
        Set(game, "snowballVelocity", new Vector3(0, -26, 0));
        Set(game, "snowballFlying", true);
        Call(game, "TickSnowball", 1f / 90);
        Expect(!(bool)Get(game, "snowballFlying"), "Schneeball fliegt durch den Boden");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>Jede Tierart muss vorkommen, im eigenen Biom stehen und eine Zeit lang fehlerfrei laufen.</summary>
    static void CheckAnimals()
    {
        foreach (int seed in KnownWorlds.Keys)
        {
            var game = NewWorld(seed);
            Set(game, "state", 1);
            var found = new Dictionary<string, int>();
            var animals = (IList)Get(game, "creatures");
            var table = (IDictionary)Get(game, "speciesTable");
            foreach (object animal in animals)
            {
                string id = (string)Get(animal, "id");
                found[id] = found.TryGetValue(id, out int n) ? n + 1 : 1;
                int home = (int)Call(
                    game,
                    "Zone",
                    (float)Get(animal, "ox"),
                    (float)Get(animal, "oz")
                );
                Expect(
                    home == (int)Get(table[id], "biome"),
                    $"Seed {seed}: {id} steht im falschen Biom"
                );
            }
            foreach (string id in table.Keys)
                Expect(found.ContainsKey(id), $"Seed {seed}: {id} fehlt");
            foreach (float daylight in new[] { 1f, 0f })
                for (int i = 0; i < animals.Count; i += 3)
                {
                    object animal = animals[i];
                    Set(game, "daylight", daylight);
                    Set(game, "x", (float)Get(animal, "x") + 1.6f);
                    Set(game, "z", (float)Get(animal, "z"));
                    Set(game, "y", (float)Get(animal, "y"));
                    Set(game, "life", 1000f);
                    Set(game, "invul", 0f);
                    for (int step = 0; step < 60; step++)
                        Call(game, "Wildlife", 1f / 90);
                    Expect(
                        !float.IsNaN((float)Get(animal, "x")),
                        $"Seed {seed}: {Get(animal, "id")} hat keine gültige Position"
                    );
                }
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
    }

    /// <summary>Vögel und Fische greifen nachts an, warnen vorher und lassen die Figur tagsüber in Ruhe.</summary>
    static void CheckSmallAnimals()
    {
        foreach (bool night in new[] { false, true })
        {
            var game = NewWorld(42);
            Set(game, "state", 1);
            Set(game, "daylight", night ? 0f : 1f);
            Set(game, "life", 1000f);
            Set(game, "biome", 0);
            Set(game, "x", 0f);
            Set(game, "z", 0f);
            Set(game, "y", (float)Call(game, "H", 0f, 0f));
            bool warned = false,
                early = false;
            for (int step = 0; step < 90 * 30; step++)
            {
                float before = (float)Get(game, "life");
                Set(game, "invul", 0f);
                Set(game, "clock", step / 90f);
                Call(game, "TickBirds", 1f / 90);
                int diver = (int)Get(game, "diver");
                bool warning =
                    diver >= 0 && (float)Get(((IList)Get(game, "birds"))[diver], "wind") > 0;
                warned |= warning;
                early |= (float)Get(game, "life") < before && !warned;
            }
            float lost = 1000 - (float)Get(game, "life");
            Expect(!early, "Vogel trifft ohne Warnung");
            Expect(lost > 0 == night, $"Vogelangriff nachts {night}: Schaden {lost}");

            object fish = ((IList)Get(game, "creatures"))[14];
            Set(game, "life", 1000f);
            Set(game, "biome", 4);
            for (int step = 0; step < 90 * 6; step++)
            {
                Set(game, "invul", 0f);
                Set(game, "x", (float)Get(fish, "x") + .5f);
                Set(game, "z", Get(fish, "z"));
                Set(game, "y", -1f);
                Call(game, "FishNibble", fish, .5f, night ? 1f : 0f, 1f / 90);
            }
            lost = 1000 - (float)Get(game, "life");
            Expect(lost > 0 == night, $"Fischbiss nachts {night}: Schaden {lost}");
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
    }

    static object FindAnimal(Fernlicht game, string id)
    {
        foreach (object animal in (IList)Get(game, "creatures"))
            if ((string)Get(animal, "id") == id)
                return animal;
        throw new Exception("FernCheck: " + id + " fehlt");
    }

    /// <summary>Stellt die Spielfigur im Abstand gap neben den Heimatplatz eines Tiers, zur Biommitte hin.</summary>
    static void StandNear(Fernlicht game, object animal, float gap)
    {
        float a = (float)Get(animal, "ox"),
            c = (float)Get(animal, "oz"),
            middle = 130 / Mathf.Max(Mathf.Abs(a), Mathf.Abs(c));
        var way = new Vector2(a * middle - a, c * middle - c);
        if (way.magnitude < 1)
            way = new Vector2(-c, a);
        way = way.normalized * gap;
        Set(game, "x", a + way.x);
        Set(game, "z", c + way.y);
        Set(game, "y", (float)Call(game, "H", a + way.x, c + way.y));
        Set(game, "life", 1000f);
        Set(game, "invul", 0f);
        Set(game, "fade", 0f);
        Set(game, "daylight", 1f);
    }

    /// <summary>Setzt eine Wespe an ihren Heimatplatz, auf Flughöhe über der Spielfigur und mit Blick zu ihr.</summary>
    static void PoseWasp(Fernlicht game, object wasp)
    {
        float a = (float)Get(wasp, "ox"),
            c = (float)Get(wasp, "oz");
        Set(wasp, "health", 5f);
        Set(wasp, "x", a);
        Set(wasp, "z", c);
        Set(wasp, "y", Mathf.Max((float)Get(game, "y"), (float)Call(game, "H", a, c)) + 1.9f);
        Set(wasp, "dir", Mathf.Atan2((float)Get(game, "x") - a, (float)Get(game, "z") - c));
    }

    /// <summary>
    /// Raketen der Wespen: Sie treffen, wer stehen bleibt, verfehlen, wer zur Seite rennt, und zerplatzen an
    /// Hindernissen. Die Wespe warnt vor dem Schuss und lässt sich besiegen.
    /// </summary>
    static void CheckRockets()
    {
        var game = NewWorld(42);
        Set(game, "state", 1);
        object wasp = FindAnimal(game, "wasp");
        var rockets = (IList)Get(game, "rockets");

        // Freies Feld: Hier zählt nur der Flug
        var solids = (IList)Get(game, "solids");
        var kept = new object[solids.Count];
        solids.CopyTo(kept, 0);
        solids.Clear();
        float Attack(float strafe)
        {
            StandNear(game, wasp, 7);
            PoseWasp(game, wasp);
            float a = (float)Get(game, "x"),
                c = (float)Get(game, "z");
            var side = new Vector2(c - (float)Get(wasp, "z"), (float)Get(wasp, "x") - a);
            side = side.normalized * strafe;
            Call(game, "FireRockets", wasp);
            Expect(rockets.Count > 0, "Wespe schießt keine Raketen");
            for (int step = 0; step < 90 * 5 && rockets.Count > 0; step++)
            {
                Set(game, "x", a + side.x * step / 90f);
                Set(game, "z", c + side.y * step / 90f);
                Set(game, "invul", 0f);
                Call(game, "TickRockets", 1f / 90);
            }
            Expect(rockets.Count == 0, "Raketen fliegen endlos");
            return 1000 - (float)Get(game, "life");
        }
        float hit = Attack(0);
        Expect(hit > 5, $"Rakete trifft eine stehende Figur nicht (Schaden {hit})");
        float missed = Attack(4);
        Expect(missed == 0, $"Raketen lassen sich nicht ausweichen (Schaden {missed})");

        // Eine besiegte Wespe schießt nicht mehr
        Call(game, "FireRockets", wasp);
        Set(wasp, "health", 0f);
        Call(game, "TickRockets", 1f / 90);
        Expect(rockets.Count == 0, "besiegte Wespe schießt weiter");

        // Eine Wand zwischen Wespe und Figur fängt die Raketen ab
        StandNear(game, wasp, 8);
        PoseWasp(game, wasp);
        Expect((bool)Call(game, "WaspSees", wasp), "Wespe sieht die Figur auf freiem Feld nicht");
        Call(
            game,
            "Box",
            "wall",
            ((float)Get(game, "x") + (float)Get(wasp, "x")) * .5f,
            (float)Get(game, "y") - 9,
            ((float)Get(game, "z") + (float)Get(wasp, "z")) * .5f,
            9f,
            22f,
            .5f,
            Get(wasp, "dir")
        );
        Expect(!(bool)Call(game, "WaspSees", wasp), "Wespe sieht durch eine Wand");
        Call(game, "FireRockets", wasp);
        for (int step = 0; step < 90 * 5; step++)
            Call(game, "TickRockets", 1f / 90);
        Expect((float)Get(game, "life") == 1000, "Rakete fliegt durch eine Wand");
        solids.Clear();
        foreach (object solid in kept)
            solids.Add(solid);

        // Ganzer Ablauf mit den Tierregeln: erst Warnung, dann Raketen, und die Wespe bleibt in der Luft
        bool warned = false,
            early = false,
            fired = false;
        float lowest = 99;
        Call(game, "ReviveAll");
        Set(game, "biome", 2);
        for (int step = 0; step < 90 * 14; step++)
        {
            StandNear(game, wasp, 6);
            Set(game, "clock", step / 90f);
            Call(game, "Wildlife", 1f / 90);
            warned |= (float)Get(wasp, "wind") > 0;
            foreach (object rocket in rockets)
                fired |= Get(rocket, "owner") == wasp;
            early |= fired && !warned;
            float ground = (float)Call(game, "H", (float)Get(wasp, "x"), (float)Get(wasp, "z"));
            lowest = Mathf.Min(lowest, (float)Get(wasp, "y") - ground);
        }
        Expect(warned && fired, $"Wespe greift nicht an (Warnung {warned}, Raketen {fired})");
        Expect(!early, "Wespe schießt ohne Warnung");
        Expect(lowest > .4f, $"Wespe fliegt zu tief ({lowest:0.00} m)");
        ThrowAt(game, wasp, 0);
        Expect((float)Get(wasp, "health") <= 0, "Wespe lässt sich nicht abschießen");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>Der Eisbär setzt in Brand, der Braunbär nicht. Der Feuerschaden entspricht dem Regler.</summary>
    static void CheckBears()
    {
        var game = NewWorld(42);
        Set(game, "state", 1);
        foreach (string id in new[] { "bear", "brownBear" })
        {
            object bear = FindAnimal(game, id);
            StandNear(game, bear, 2);
            Set(game, "y", 5f); // nicht im Wasser
            Call(game, "Bite", bear, 0f);
            float bitten = (float)Get(game, "life");
            Expect(bitten < 1000, id + " verletzt nicht");
            Set(game, "invul", 9f); // Feuer wirkt auch in der Schonzeit nach dem Treffer
            for (int step = 0; step < 90 * 4; step++)
                Call(game, "TickBurn", 1f / 90);
            float burned = bitten - (float)Get(game, "life"),
                wanted = id == "bear" ? (float)Get(Get(game, "cfg"), "bearFlameDamage") : 0;
            Expect(
                Mathf.Abs(burned - wanted) < .1f,
                $"{id}: Feuerschaden {burned:0.00} statt {wanted:0.00}"
            );
            Call(game, "Bite", bear, 0f);
            Expect((float)Get(game, "burnLeft") <= 0, id + " zündet trotz Schonzeit");
        }
        // Tod durch Feuer führt in die normale Todessequenz
        object polar = FindAnimal(game, "bear");
        StandNear(game, polar, 2);
        Set(game, "y", 5f);
        Call(game, "Ignite", polar, 0f);
        Set(game, "life", 1f);
        for (int step = 0; step < 90 * 3; step++)
            Call(game, "TickBurn", 1f / 90);
        Expect((int)Get(game, "state") == 8, "Tod durch Feuer wird nicht erkannt");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    static int CountId(IList things, string id)
    {
        int count = 0;
        foreach (object thing in things)
            if ((string)Get(thing, "id") == id)
                count++;
        return count;
    }

    static readonly string[] CanisterRates =
    {
        "canisterJungle",
        "canisterAutumn",
        "canisterDesert",
        "canisterSnow",
        "canisterWater",
    };

    /// <summary>
    /// Häufigkeit der Atmungskanister: 0 entfernt alle, 3 verdreifacht sie, 1 stellt die Welt wieder her. Danach jedes
    /// Biom für sich, auch die Wüste.
    /// </summary>
    static void CheckStations()
    {
        foreach (int seed in KnownWorlds.Keys)
        {
            var game = NewWorld(seed);
            Set(game, "state", 1);
            object tuning = Get(game, "cfg");
            IList fires = (IList)Get(game, "fires"),
                props = (IList)Get(game, "props"),
                solids = (IList)Get(game, "solids"),
                lamps = (IList)Get(game, "fixtures");
            List<object> Snapshot()
            {
                var all = new List<object>();
                foreach (IList list in new[] { fires, props, solids, lamps })
                foreach (object thing in list)
                    all.Add(thing);
                return all;
            }
            void Rate(float rate)
            {
                for (int k = 0; k < 5; k++)
                    if (k != 2)
                        Set(tuning, CanisterRates[k], rate);
                Call(game, "UpdateStations");
                foreach (IList list in new[] { props, solids, lamps })
                    Expect(
                        CountId(list, "wood") == fires.Count,
                        $"Seed {seed}, Häufigkeit {rate}: {fires.Count} Stationen, aber {CountId(list, "wood")} Modelle, Hindernisse oder Lichter"
                    );
            }
            List<object> before = Snapshot();
            int normal = fires.Count;
            object spot = fires[0];
            Rate(1);
            Rate(.5f);
            int half = 0;
            foreach (int count in (int[])Get(game, "stationCount"))
                half += Mathf.CeilToInt(count * .5f);
            Expect(
                fires.Count == half,
                $"Seed {seed}: halbe Häufigkeit ergibt {fires.Count} von {normal} Stationen"
            );
            Rate(0);
            Expect(fires.Count == 0, $"Seed {seed}: Häufigkeit 0 lässt Stationen stehen");
            Set(game, "x", (float)Get(spot, "x") + 1.2f);
            Set(game, "z", Get(spot, "z"));
            Set(game, "y", Get(spot, "y"));
            Call(game, "Nearby");
            Expect((int)Get(game, "nearestFire") < 0, $"Seed {seed}: ausgeblendete Station heilt");

            Rate(3);
            Debug.Log($"FernCheck: Seed {seed}: {normal} Atmungskanister, bei 3x {fires.Count}");
            Expect(
                fires.Count == normal * 3,
                $"Seed {seed}: dreifache Häufigkeit ergibt {fires.Count} statt {normal * 3} Stationen"
            );
            for (int i = normal; i < fires.Count; i++)
            {
                float a = (float)Get(fires[i], "x"),
                    c = (float)Get(fires[i], "z");
                Expect(
                    (int)Call(game, "Zone", a, c) != 2,
                    $"Seed {seed}: zusätzliche Station in der Wüste"
                );
                Expect(
                    (float)Call(game, "Edge", a, c) < -4 && (float)Call(game, "H", a, c) > -.9f,
                    $"Seed {seed}: zusätzliche Station im Wasser"
                );
                for (int j = 0; j < i; j++)
                {
                    var apart = new Vector2(
                        a - (float)Get(fires[j], "x"),
                        c - (float)Get(fires[j], "z")
                    );
                    Expect(apart.magnitude > 10, $"Seed {seed}: Stationen stehen aufeinander");
                }
            }
            object extra = fires[fires.Count - 1];
            Set(game, "x", (float)Get(extra, "x") + 1.2f);
            Set(game, "z", Get(extra, "z"));
            Set(game, "y", Get(extra, "y"));
            Call(game, "Nearby");
            Expect((int)Get(game, "nearestFire") >= 0, $"Seed {seed}: neue Station heilt nicht");

            // Ein Biom allein: Die anderen behalten ihre Stationen
            Rate(1);
            int[] CountZones()
            {
                var zones = new int[5];
                foreach (object fire in fires)
                    zones[(int)Call(game, "Zone", Get(fire, "x"), Get(fire, "z"))]++;
                return zones;
            }
            int[] usual = CountZones();
            Expect(usual[2] == 0, $"Seed {seed}: Die Wüste hat schon bei 0 Stationen");
            for (int k = 0; k < 5; k++)
            {
                Set(tuning, CanisterRates[k], 2f);
                Call(game, "UpdateStations");
                int[] now = CountZones();
                for (int other = 0; other < 5; other++)
                    Expect(
                        other == k ? now[k] > usual[k] : now[other] == usual[other],
                        $"Seed {seed}: Regler für Biom {k} ergibt in Biom {other} {now[other]} statt {usual[other]} Stationen"
                    );
                Set(tuning, CanisterRates[k], k == 2 ? 0f : 1f);
            }

            Rate(1);
            List<object> after = Snapshot();
            bool same = before.Count == after.Count;
            for (int i = 0; same && i < before.Count; i++)
                same = before[i] == after[i];
            Expect(
                same && Fingerprint(game) == KnownWorlds[seed],
                $"Seed {seed}: Häufigkeit 1 stellt die Welt nicht wieder her"
            );
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
    }

    /// <summary>Schreibt den Introhintergrund als Bild, wenn FERN_INTRO_PNG einen Pfad enthält.</summary>
    static void ExportIntro()
    {
        string path = Environment.GetEnvironmentVariable("FERN_INTRO_PNG");
        if (string.IsNullOrEmpty(path))
            return;
        var image = (Texture2D)
            typeof(Fernlicht)
                .GetMethod("MakeIntroBackdrop", Any)
                .Invoke(null, new object[] { 640, 360 });
        System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
    }

    static void ThrowAt(Fernlicht game, object target, float height = 1.28f)
    {
        for (int shot = 0; shot < 20 && (float)Get(target, "health") > 0; shot++)
        {
            Set(
                game,
                "snowballPosition",
                new Vector3(
                    (float)Get(target, "x"),
                    (float)Get(target, "y") + height,
                    (float)Get(target, "z")
                )
            );
            Set(game, "snowballVelocity", new Vector3(.1f, 0, 0));
            Set(game, "snowballFlying", true);
            Call(game, "TickSnowball", 1f / 90);
        }
    }

    /// <summary>Stellt die Figur an einen Ort und ermittelt die angebotene Aktion.</summary>
    static void StandAt(Fernlicht game, float a, float b, float c)
    {
        Set(game, "x", a);
        Set(game, "y", b);
        Set(game, "z", c);
        Call(game, "Nearby");
    }

    /// <summary>Lässt die Beute zu Ende fallen und prüft einen Schritt lang die Berührung.</summary>
    static void Touch(Fernlicht game)
    {
        Set(game, "clock", (float)Get(game, "clock") + 3);
        Call(game, "TickStow", 1f / 90);
    }

    static object Property(object target, string name) =>
        target.GetType().GetProperty(name, Any).GetValue(target);

    static void Act(Fernlicht game, int action)
    {
        Set(game, "action", action);
        Call(game, "Interact");
    }

    // Im Editor läuft Awake nicht. Es wird nur angelegt, was Welt und Quest brauchen.
    public static Fernlicht NewWorld(int seed)
    {
        var game = new GameObject("FernCheck").AddComponent<Fernlicht>();
        Call(game, "Roll", seed);
        Call(game, "Layout");
        return game;
    }

    internal static string Fingerprint(Fernlicht game)
    {
        ulong hash = 14695981039346656037;
        void Add(float value)
        {
            // Auf Millimeter gerundet, damit winzige Rechenunterschiede nicht zählen
            hash = (hash ^ (ulong)(long)Math.Round(value * 1000.0)) * 1099511628211;
        }
        foreach (string list in new[] { "lands", "props", "peaks", "solids" })
        {
            var things = (IList)Get(game, list);
            // Hindernisse der Dekoration stehen hinten und zählen nicht zur festen Welt
            int count = list == "solids" ? (int)Get(game, "worldSolids") : things.Count;
            for (int i = 0; i < count; i++)
                foreach (string field in new[] { "x", "y", "z", "s", "a" })
                    Add((float)Get(things[i], field));
        }
        // Nur die 29 ursprünglichen Tiere zählen, spätere Arten dürfen hinzukommen
        var animals = (IList)Get(game, "creatures");
        for (int i = 0; i < 29; i++)
        {
            Add((float)Get(animals[i], "ox"));
            Add((float)Get(animals[i], "oz"));
        }
        foreach (
            string site in new[]
            {
                "nx",
                "nz",
                "hiveX",
                "hiveZ",
                "ropeAX",
                "ropeAZ",
                "ropeBX",
                "ropeBZ",
                "boxX",
                "boxZ",
                "poolX",
                "poolZ",
            }
        )
            Add((float)Get(game, site));
        return hash.ToString("x16") + "/" + ((IList)Get(game, "props")).Count;
    }

    static void Expect(bool ok, string message)
    {
        if (!ok)
            errors.Add(message);
    }

    static object Get(object target, string field) =>
        target.GetType().GetField(field, Any).GetValue(target);

    static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, Any).SetValue(target, value);

    static object Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Any).Invoke(target, args);

    /// <summary>Alle Speichernamen des Spiels, die der Editor gerade kennt. Unity-eigene Werte fehlen.</summary>
    internal static List<string> StoredKeys()
    {
        PlayerPrefs.Save();
        var keys = new List<string>();
#if UNITY_EDITOR_WIN
        using (
            var folder = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}"
            )
        )
            if (folder != null)
                foreach (string name in folder.GetValueNames())
                {
                    // Unity hängt "_h" und eine Prüfsumme an
                    int end = name.LastIndexOf("_h", StringComparison.Ordinal);
                    string key = end > 0 ? name.Substring(0, end) : name;
                    if (!key.StartsWith("unity", StringComparison.OrdinalIgnoreCase))
                        keys.Add(key);
                }
#else
        throw new NotSupportedException("Die Prüfungen sichern den Spielstand nur unter Windows");
#endif
        return keys;
    }

    /// <summary>
    /// Merkt sich alle gespeicherten Werte. Das Spiel speichert während der Prüfung, die zurückgegebene Aktion
    /// stellt danach den alten Stand her und löscht neu entstandene Werte.
    /// </summary>
    internal static Action BackupSave()
    {
        var undo = new List<Action>();
        var before = new HashSet<string>(StoredKeys());
        foreach (string key in before)
        {
            string k = key;
            int i = PlayerPrefs.GetInt(k, int.MinValue);
            float f = PlayerPrefs.GetFloat(k, float.NaN);
            if (!float.IsNaN(f))
                undo.Add(() => PlayerPrefs.SetFloat(k, f));
            else if (i != int.MinValue)
                undo.Add(() => PlayerPrefs.SetInt(k, i));
            else
            {
                string text = PlayerPrefs.GetString(k);
                undo.Add(() => PlayerPrefs.SetString(k, text));
            }
        }
        return () =>
        {
            foreach (string key in StoredKeys())
                if (!before.Contains(key))
                    PlayerPrefs.DeleteKey(key);
            undo.ForEach(u => u());
            PlayerPrefs.Save();
        };
    }
}
