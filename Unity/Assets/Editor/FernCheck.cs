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

    static readonly string[] SaveKeys =
    {
        "fernlicht.nacht",
        "fernlicht.layout",
        "nacht.x",
        "nacht.z",
        "nacht.yaw",
        "nacht.dropX",
        "nacht.dropZ",
        "nacht.ledge",
        "fernlicht.hpSkillLevel",
        "fernlicht.hpSkillProgress",
        "fernlicht.hpSkillBaseSeconds",
        "fernlicht.hpSkillRequirementMultiplier",
        "fernlicht.hpPerLevel",
        "fernlicht.hpSkillMaxLevel",
        "fernlicht.sprintSkillLevel",
        "fernlicht.sprintSkillProgress",
        "fernlicht.sprintSkillBaseSeconds",
        "fernlicht.sprintSkillRequirementMultiplier",
        "fernlicht.sprintSkillSpeedMultiplier",
        "fernlicht.sprintSkillMaxLevel",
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
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>Spielt die Quest mit den echten Spielmethoden durch, vom Handschuh bis zur Rettung.</summary>
    static void CheckQuest()
    {
        var game = NewWorld(42);
        Set(game, "state", 1);
        Act(game, 7);
        Expect(!(bool)Get(game, "laser"), "Quest: Handschuh gibt es schon ohne Schneeanzug");
        Act(game, 1);
        Act(game, 2);
        Set(game, "stinger", true);
        Call(game, "Assemble");
        Act(game, 12);
        Expect((bool)Get(game, "coat"), "Quest: kein Schneeanzug");
        Act(game, 7);
        Expect((bool)Get(game, "laser"), "Quest: kein Schneeball-Handschuh");

        object gorilla = ((IList)Get(game, "creatures"))[13];
        ThrowAt(game, gorilla);
        Expect((float)Get(gorilla, "health") <= 0, "Quest: Gorilla lässt sich nicht besiegen");
        Expect((bool)Get(game, "rodDropped"), "Quest: Gorilla lässt die Angel nicht fallen");
        Act(game, 15);
        Expect((bool)Get(game, "rod"), "Quest: Angel lässt sich nicht aufheben");

        object fish = ((IList)Get(game, "creatures"))[14];
        Set(game, "x", Get(fish, "x"));
        Set(game, "z", Get(fish, "z"));
        Act(game, 14);
        Expect((int)Get(game, "stage") == 10, "Quest: Fisch lässt sich nicht fangen");

        Call(game, "Revive", 13);
        ThrowAt(game, gorilla);
        Expect(
            (int)Get(game, "stage") == 10 && !(bool)Get(game, "rodDropped"),
            "Quest: zweiter Sieg über den Gorilla wirft den Fortschritt zurück"
        );

        Act(game, 9);
        Expect((int)Get(game, "state") == 5, "Quest: Rettung startet nicht");
        UnityEngine.Object.DestroyImmediate(game.gameObject);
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

    static void ThrowAt(Fernlicht game, object target)
    {
        for (int shot = 0; shot < 20 && (float)Get(target, "health") > 0; shot++)
        {
            Set(
                game,
                "snowballPosition",
                new Vector3(
                    (float)Get(target, "x"),
                    (float)Get(target, "y") + 1.28f,
                    (float)Get(target, "z")
                )
            );
            Set(game, "snowballVelocity", new Vector3(.1f, 0, 0));
            Set(game, "snowballFlying", true);
            Call(game, "TickSnowball", 1f / 90);
        }
    }

    static void Act(Fernlicht game, int action)
    {
        Set(game, "action", action);
        Call(game, "Interact");
    }

    // Im Editor läuft Awake nicht. Es wird nur angelegt, was Welt und Quest brauchen.
    static Fernlicht NewWorld(int seed)
    {
        var game = new GameObject("FernCheck").AddComponent<Fernlicht>();
        Call(game, "Roll", seed);
        Call(game, "Layout");
        return game;
    }

    static string Fingerprint(Fernlicht game)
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

    // Das Spiel speichert während der Prüfung. Der Spielstand des Editors wird danach wiederhergestellt.
    internal static Action BackupSave()
    {
        var undo = new List<Action>();
        foreach (string key in SaveKeys)
        {
            string k = key;
            if (!PlayerPrefs.HasKey(k))
                undo.Add(() => PlayerPrefs.DeleteKey(k));
            else
            {
                int i = PlayerPrefs.GetInt(k, int.MinValue);
                float f = PlayerPrefs.GetFloat(k, float.NaN);
                if (float.IsNaN(f))
                    undo.Add(() => PlayerPrefs.SetInt(k, i));
                else
                    undo.Add(() => PlayerPrefs.SetFloat(k, f));
            }
        }
        return () =>
        {
            undo.ForEach(u => u());
            PlayerPrefs.Save();
        };
    }
}
