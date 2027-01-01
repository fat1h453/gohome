using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft das Speicherterminal am Wrack: Fortschritt wird nur dort geschrieben, vollständig wieder geladen, der Platz ist
/// in jeder Welt frei und erreichbar, Datum und Uhrzeit folgen dem Betriebssystem. FernCheck.Run ruft Check auf.
/// Bilder: -executeMethod FernTerminal.Run mit FERN_OUT = Zielordner.
/// </summary>
public static class FernTerminal
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;
    const int SaveAction = 16;

    // Alles, was zum Spielstand gehört
    static readonly string[] progress =
    {
        "fernlicht.nacht",
        "fernlicht.wild",
        "nacht.x",
        "nacht.z",
        "nacht.yaw",
        "nacht.ledge",
        "fernlicht.hpSkillLevel",
        "fernlicht.hpSkillProgress",
        "fernlicht.sprintSkillLevel",
        "fernlicht.sprintSkillProgress",
        "fernlicht.respawnStar",
        "fernlicht.savedAt",
        "fernlicht.savedLook",
        "fernlicht.ending",
        "fernlicht.apeFollows",
    };

    static Fernlicht game;
    static Action<bool, string> expect;

    static void Expect(bool ok, string text) => expect(ok, "Terminal: " + text);

    /// <summary>Nur diese Prüfung, ohne den Rest von FernCheck.</summary>
    public static void CheckAlone()
    {
        var errors = new List<string>();
        Action restore = FernCheck.BackupSave();
        try
        {
            Check(
                (ok, text) =>
                {
                    if (!ok)
                        errors.Add(text);
                }
            );
        }
        finally
        {
            restore();
        }
        if (errors.Count > 0)
            throw new Exception("FernTerminal: " + string.Join(" | ", errors));
        Debug.Log("FernTerminal: alles in Ordnung");
    }

    internal static void Check(Action<bool, string> report)
    {
        expect = report;
        foreach (string key in FernCheck.StoredKeys())
            PlayerPrefs.DeleteKey(key);
        CheckTime();
        CheckPlaces();
        CheckSaving();
        CheckOldSaves();
        Debug.Log("FernTerminal: geprüft");
    }

    /// <summary>Frei, am Wrack und vom Startpunkt aus zu Fuß erreichbar, in jeder Welt.</summary>
    static void CheckPlaces()
    {
        float worst = 0,
            farthest = 0;
        for (int i = 0; i < 24; i++)
        {
            int seed = i < 5 ? new[] { 1, 42, 12345, 20261225, 987654321 }[i] : 5000 + i * 7717;
            var world = new GameObject("FernTerminal").AddComponent<Fernlicht>();
            game = world;
            Call("Roll", seed);
            Call("Layout");
            object spot = Get("terminal");
            float a = (float)Of(spot, "x"),
                c = (float)Of(spot, "z"),
                trouble = (float)Call("TerminalTrouble", a, c),
                wreck = Vector2.Distance(new Vector2(a, c), new Vector2(-7, 9));
            worst = Mathf.Max(worst, trouble);
            farthest = Mathf.Max(farthest, wreck);
            Expect(trouble < .25f, $"Seed {seed}: Platz ist nicht frei ({trouble:0.00})");
            float slope = Mathf.Abs((float)Call("H", a, c) - (float)Call("H", 0f, 0f));
            Expect(
                slope < .6f,
                $"Seed {seed}: steht {slope:0.00} m höher oder tiefer als der Start"
            );
            Expect(wreck < 10, $"Seed {seed}: steht {wreck:0.0} m vom Wrack entfernt");

            // Vom Startpunkt geradeaus hingehen, die Figur muss vor dem Terminal ankommen
            Set("state", 1);
            Set("dayMode", 1);
            Call("Spawn");
            // Der Knopf speichert in PlayerPrefs, deshalb hier nur bis kurz davor gehen
            bool reached = false;
            for (int step = 0; step < 90 * 8 && !reached; step++)
            {
                AimAtKey();
                Set("invul", 9f);
                Call("InputFrame", 0f, 1f, 0f, 0f, false, false, false, false, false, false, false);
                Call("Sim", Step);
                object key = Get("keyHull");
                reached =
                    Vector2.Distance(
                        new Vector2((float)Of(key, "x"), (float)Of(key, "z")),
                        new Vector2((float)Get("x"), (float)Get("z"))
                    ) < 1.1f;
            }
            Expect(reached, $"Seed {seed}: vom Startpunkt nicht zu erreichen");
            for (int step = 0; step < 90; step++)
            {
                AimAtKey();
                Call("InputFrame", 0f, 1f, 0f, 0f, false, false, false, false, false, false, false);
                Call("Sim", Step);
            }
            Expect((float)Get("terminalSaved") > 5, $"Seed {seed}: der Knopf löst ohne Sprung aus");
            UnityEngine.Object.DestroyImmediate(world.gameObject);
        }
        Debug.Log(
            $"FernTerminal: 24 Welten, größte Störung {worst:0.00}, höchstens {farthest:0.0} m vom Wrack"
        );
    }

    /// <summary>Der echte Ablauf mit Awake: spielen, speichern, laden, neues Spiel.</summary>
    static void CheckSaving()
    {
        Start();
        Expect((int)Get("state") == 0, "ohne Spielstand beginnt kein neues Spiel");
        string empty = Snapshot();
        Play("ohne Spielstand", empty);
        Expect(Rows()[1] == "NO SAVE YET", "ohne Spielstand steht da: " + Rows()[1]);

        // Speichern: außerhalb der Reichweite passiert nichts, am Knopf wird alles geschrieben
        Set("state", 1);
        Set("life", 80f);
        for (int i = 0; i < 40; i++)
        {
            float angle = i * 2.4f,
                far = 6 + i * 1.4f;
            object spot = Get("terminal");
            Call(
                "WarpTo",
                (float)Of(spot, "x") + Mathf.Sin(angle) * far,
                (float)Of(spot, "z") + Mathf.Cos(angle) * far,
                0
            );
            Use();
        }
        Expect(Snapshot() == empty, "Taste E speichert auch fern vom Terminal");
        Set("stage", 7);
        Set("ending", 0);
        Set("ropes", 3);
        Set("stinger", true);
        Set("coat", true);
        Set("rod", false);
        Set("laser", false);
        Set("boots", true);
        Set("boostSkillLevel", 3);
        Set("boostSkillProgress", 4f);
        Set("hpSkillLevel", 4);
        Set("hpSkillProgress", 12.5f);
        Set("sprintSkillLevel", 3);
        Set("sprintSkillProgress", 7.25f);
        Set("starOwned", true);
        Set("characterHairStyle", 2);
        Set("characterPack", 4);
        Set("characterSkinTone", 1);
        Call("SetCharacterPalette", 2);
        string wanted = Progress();
        SaveHere();
        string first = Snapshot();
        foreach (string key in progress)
            Expect(
                key == "fernlicht.wild" || PlayerPrefs.HasKey(key),
                key + " fehlt nach dem Speichern"
            );
        DateTime moment = ((DateTime?)Get("savedAt")).Value;
        Expect(
            Math.Abs((DateTime.UtcNow - moment).TotalSeconds) < 5,
            "falscher Zeitpunkt " + moment
        );

        // Danach weiterspielen: Der Spielstand bleibt, wie er ist
        Play("mit Spielstand", first);
        Call("RebuildWorld", 77);
        Expect(Snapshot() == first, "neue Welt schreibt den Spielstand");

        // Laden stellt alles wieder her
        Start();
        Expect((int)Get("state") == 1, "Spielstand wird nicht fortgesetzt");
        Expect(Progress() == wanted, $"geladen {Progress()} statt {wanted}");
        Expect((DateTime?)Get("savedAt") == moment, "Zeitpunkt geht beim Laden verloren");
        Expect(Snapshot() == first, "Laden schreibt den Spielstand");
        string[] rows = Rows();
        var described = ((string, string, string))Call("DescribeMoment", moment, false);
        Expect(
            rows[1] == described.Item1 && rows[2] == described.Item2,
            "Anzeige zeigt " + rows[1] + " " + rows[2]
        );

        // Beliebig oft, jedes Mal mit neuem Zeitpunkt
        for (int i = 0; i < 3; i++)
        {
            string before = PlayerPrefs.GetString("fernlicht.savedAt");
            SaveHere();
            Expect(
                PlayerPrefs.GetString("fernlicht.savedAt") != before,
                "Speichern geht nur einmal"
            );
        }
        string last = Snapshot();

        // Neues Spiel: löscht den Spielstand und beginnt bei null
        Restart();
        foreach (string key in progress)
            Expect(!PlayerPrefs.HasKey(key), key + " bleibt nach dem Neustart liegen");
        Start();
        Expect((int)Get("state") == 0, "Neustart setzt den Spielstand fort");
        string fresh = Progress();
        Expect(
            (int)Get("stage") == 0
                && (int)Get("hpSkillLevel") == 1
                && (float)Get("hpSkillProgress") == 0
                && (int)Get("sprintSkillLevel") == 1
                && !(bool)Get("starOwned")
                && !(bool)Get("coat"),
            "neues Spiel erbt Fortschritt: " + fresh
        );
        Set("characterHairStyle", 0);
        Call("SetCharacterPalette", 4);
        Call("SetCharacterAppearance");
        Play("neues Spiel", Snapshot());
        Start();
        Expect(
            (int)Get("state") == 0 && (int)Get("stage") == 0,
            "nach einem ungespeicherten neuen Spiel taucht der alte Spielstand wieder auf"
        );
        SaveHere();
        Expect(Snapshot() != last, "neues Spiel lässt sich nicht speichern");
        Start();
        Expect(
            (int)Get("state") == 1 && (int)Get("hpSkillLevel") == 1,
            "gespeichertes neues Spiel lädt nicht"
        );

        // Alle Questschritte überstehen Speichern und Laden
        foreach (int stage in new[] { 0, 1, 3, 7, 8, 9, 10 })
        {
            Set("stage", stage);
            Set("ropes", stage >= 3 ? 3 : stage); // ein Seil, mit dem Greifhaken zählt es als 3
            Set("stinger", stage >= 3);
            Set("coat", stage >= 7);
            Set("laser", stage >= 8);
            Set("rod", stage >= 9);
            Set("boots", stage >= 9);
            Set("boostSkillLevel", 1 + stage % 4);
            Set("starOwned", stage % 2 == 0);
            string sent = Progress();
            Call("SaveSession");
            Call("LoadSession", true);
            Call("ResetWorld", PlayerPrefs.GetInt("fernlicht.nacht"));
            Expect(Progress() == sent, $"Questschritt {stage}: geladen {Progress()} statt {sent}");
        }
        // Und der Schluss: Einladung, nach dem Gespräch, Gorilla befreit, Gorilla folgt
        Set("stage", 11);
        Set("starOwned", false);
        for (int ending = 1; ending <= 4; ending++)
        {
            Set("ending", Mathf.Min(3, ending));
            Set("apeFollows", ending == 4);
            string sent = Progress();
            Call("SaveSession");
            Set("ending", 0);
            Set("apeFollows", false);
            Call("LoadSession", true);
            Call("ResetWorld", PlayerPrefs.GetInt("fernlicht.nacht"));
            Expect(Progress() == sent, $"Schluss {ending}: geladen {Progress()} statt {sent}");
            // Die neue Welt eines laufenden Spiels behält ihn ebenfalls
            Call("RebuildWorld", 42);
            Expect(
                Progress() == sent,
                $"Schluss {ending}: nach neuer Welt {Progress()} statt {sent}"
            );
        }
        Restart();
        Start();
        Expect((int)Get("ending") == 0 && !(bool)Get("apeFollows"), "neues Spiel erbt den Schluss");
        Expect(!PlayerPrefs.HasKey("fernlicht.ending"), "neues Spiel behält den alten Schluss");
    }

    /// <summary>Spielstände aus früheren Versionen: ohne Zeitpunkt und ohne Aussehen, und das ganz alte Format.</summary>
    static void CheckOldSaves()
    {
        foreach (string key in new[] { "fernlicht.nacht", "fernlicht.wild" })
        {
            foreach (string old in progress)
                PlayerPrefs.DeleteKey(old);
            PlayerPrefs.SetInt(key, 1 + 70 + 3 + 4 + 64000);
            PlayerPrefs.SetInt("fernlicht.hpSkillLevel", 5);
            string before = Snapshot();
            Start();
            Expect(
                (int)Get("state") == 1
                    && (int)Get("stage") == 7
                    && (bool)Get("coat")
                    && (int)Get("hpSkillLevel") == 5,
                key + ": alter Spielstand lädt nicht: " + Progress()
            );
            Expect(Snapshot() == before, key + ": alter Spielstand wird beim Laden verändert");
            Expect(Rows()[1] == "TIME UNKNOWN", key + ": Anzeige " + Rows()[1]);
        }
        foreach (string old in progress)
            PlayerPrefs.DeleteKey(old);
    }

    /// <summary>Alles, was bisher automatisch gespeichert hat. Danach muss der Spielstand unverändert sein.</summary>
    static void Play(string name, string before)
    {
        void Same(string what) =>
            Expect(Snapshot() == before, $"{name}: {what} schreibt Fortschritt");
        Call("BeginFromCharacterEditor");
        for (int i = 0; i < 90 * 7; i++)
            Call("Sim", Step);
        Expect((int)Get("state") == 1, name + ": Absturz endet nicht");
        // Sim allein zeichnet keine Figur. Ohne UpdateGesture endet die Eingabesperre
        // der Erdgeste nie. Die Geste gehört nicht zum Terminaltest.
        Set("earthWait", -1f);
        Set("statsAfterEarth", false);
        Same("Aufwachen");
        for (int i = 0; i < 90 * 20; i++)
        {
            Set("invul", 9f);
            Set("life", 90f);
            Call("Sim", Step);
        }
        Same("Spielen");
        Call("GainHpSkill", 5000f);
        Expect((int)Get("hpSkillLevel") > 1, name + ": keine Stufe gewonnen");
        Same("HP-Stufe");
        Set("sprintSkillProgress", 9999f);
        Set("fast", true);
        Set("moveZ", 1f);
        for (int i = 0; i < 90; i++)
        {
            Set("invul", 9f);
            Call("Sim", Step);
        }
        Expect((int)Get("sprintSkillLevel") > 1, name + ": keine Sprint-Stufe gewonnen");
        Same("Sprint-Stufe");
        foreach (int action in new[] { 1, 2, 12, 7 })
        {
            Set("action", action);
            Call("Interact");
        }
        Call("Assemble");
        Same("Quest");
        foreach (object animal in (IList)Get("creatures"))
        {
            for (int shot = 0; shot < 20 && (float)Of(animal, "health") > 0; shot++)
            {
                Set(
                    "snowballPosition",
                    new Vector3(
                        (float)Of(animal, "x"),
                        (float)Of(animal, "y") + ((int)Of(animal, "kind") == 6 ? 1.28f : .6f),
                        (float)Of(animal, "z")
                    )
                );
                Set("snowballVelocity", new Vector3(.1f, 0, 0));
                Set("snowballFlying", true);
                Call("TickSnowball", Step);
            }
        }
        Same("Kampf");
        Call("TakeStar");
        Set("grounded", true);
        Call("PlaceStar");
        Call("BeginRescue");
        for (int i = 0; i < 90 * 40 && (int)Get("state") == 9; i++)
            Call("Sim", Step);
        Set("starOwned", true);
        Same("Respawnkanister");
        Set("state", 1);
        Call("Pause");
        Call("Pause");
        Same("Pause");
        for (int item = 0; item < 5; item++)
            Call("GrantDebugItems", item);
        Call("SetCheckpoint");
        Call("RaiseSprintLevel");
        Call("GiveStar");
        Call("RemoveStars");
        foreach (object tool in (Array)Call("Tools"))
            if (((string)Of(tool, "key")).EndsWith("SkillLevel"))
                Call("ChangeTool", tool, 6f);
        Call("KeepTools");
        Expect((int)Get("hpSkillLevel") == 6, name + ": Stufe lässt sich nicht zum Testen ändern");
        Call("LoadTuning");
        Expect((int)Get("hpSkillLevel") == 6, name + ": LoadTuning setzt die Stufe zurück");
        Same("Debug-Menü");
        Call("OnApplicationQuit");
        Same("Beenden");
        // Das Ende der Geschichte
        Set("stage", 10);
        Set("action", 9);
        Call("Interact");
        Same("Rettung");
        Set("state", 1);
        Set("dialog", 0);
    }

    /// <summary>Region, Zeitzone, Nanosekunden und Schrift.</summary>
    static void CheckTime()
    {
        game = new GameObject("FernTerminal").AddComponent<Fernlicht>();
        var moment = new DateTime(2026, 12, 26, 8, 5, 3, DateTimeKind.Utc).AddTicks(1234567);
        var hour = TimeSpan.FromHours(1);
        void Region(string region, string date, string time)
        {
            var got = ((string date, string time, string zone))Call(
                "DescribeMoment",
                moment,
                false,
                region,
                hour
            );
            Expect(
                got.date == date && got.time == time && got.zone == "UTC+01:00",
                $"{region}: {got.date} | {got.time} | {got.zone}"
            );
        }
        Region("de-DE", "26.12.2026", "09:05:03,123456700");
        Region("en-US", "12/26/2026", "9:05:03.123456700 AM");
        Region("en-GB", "26/12/2026", "09:05:03.123456700");
        Region("ja-JP", "2026/12/26", "9:05:03.123456700");
        Region("sv-SE", "2026-12-26", "09:05:03,123456700");

        // Jede Region der Welt muss lesbar sein und alle neun Stellen zeigen
        int regions = 0;
        foreach (CultureInfo culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            foreach (bool words in new[] { false, true })
            {
                var got = ((string date, string time, string zone))Call(
                    "DescribeMoment",
                    moment,
                    words,
                    culture.Name,
                    hour
                );
                Expect(
                    (bool)Call("HoloCovers", got.date) && (bool)Call("HoloCovers", got.time),
                    $"{culture.Name}: Zeichen fehlen in {got.date} {got.time}"
                );
                Expect(
                    got.time.Contains("123456700"),
                    $"{culture.Name}: Nanosekunden fehlen in {got.time}"
                );
                Expect(got.date.Length >= 8, $"{culture.Name}: unvollständiges Datum {got.date}");
            }
            regions++;
        }

        // Speichern und Lesen verliert keine Stelle
        string stamp = (string)Call("StampOf", moment);
        Expect(stamp == "2026-12-26T08:05:03.123456700Z", "Zeitstempel " + stamp);
        PlayerPrefs.SetString("fernlicht.savedAt", stamp);
        Call("LoadSavedAt");
        Expect((DateTime?)Get("savedAt") == moment, "Zeitstempel wird nicht genau gelesen");
        PlayerPrefs.SetString("fernlicht.savedAt", "Unsinn");
        Call("LoadSavedAt");
        Expect(Get("savedAt") == null, "kaputter Zeitstempel wird angenommen");
        PlayerPrefs.DeleteKey("fernlicht.savedAt");

        // Zeitzone des Betriebssystems, im Winter und im Sommer
        foreach (int month in new[] { 1, 7 })
        {
            var day = new DateTime(2026, month, 15, 12, 0, 0, DateTimeKind.Utc);
            Expect(
                (TimeSpan)Call("LocalOffset", day) == TimeZoneInfo.Local.GetUtcOffset(day),
                $"falsche Zeitzone im Monat {month}"
            );
        }
        // Die Uhr zählt feiner als Millisekunden
        bool fine = false;
        for (int i = 0; i < 50; i++)
            fine |= ((DateTime)Call("PreciseNow")).Ticks % 10000 != 0;
        Expect(fine, "Uhr liefert nur Millisekunden");
#if UNITY_EDITOR_WIN
        using (
            var user = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Control Panel\International"
            )
        )
        {
            string wanted = user?.GetValue("sShortDate") as string,
                got = (string)Call("RegionValue", null, 0x1Fu);
            Expect(
                wanted == null || wanted == got,
                $"Datumsformat {got} statt {wanted} aus Windows"
            );
            var now = ((string, string, string))Call("DescribeMoment", DateTime.UtcNow, false);
            Debug.Log(
                $"FernTerminal: {regions} Regionen, Windows {wanted}, CurrentCulture {CultureInfo.CurrentCulture.Name}, jetzt {now}"
            );
        }
#endif
        UnityEngine.Object.DestroyImmediate(game.gameObject);
    }

    /// <summary>Startet das Spiel wie Unity, mit dem Spielstand aus den PlayerPrefs.</summary>
    static void Start()
    {
        if (game)
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        game = new GameObject("FernTerminal").AddComponent<Fernlicht>();
        Call("Awake");
    }

    /// <summary>"Restart game". Die Szene lässt sich im Editor nicht neu laden, das übernimmt danach Start.</summary>
    static void Restart()
    {
        try
        {
            Call("RestartGame");
        }
        catch (TargetInvocationException problem)
            when (problem.InnerException is InvalidOperationException) { }
    }

    /// <summary>Lässt die Figur auf den Speicherknopf springen.</summary>
    static void SaveHere()
    {
        Set("state", 1);
        Set("characterEditorOpen", false);
        Set("speechTimer", 0f);
        Set("dialog", 0);
        Set("grapple", 0f);
        Call("GoToTerminal");
        // Hingehen und kurz vor dem Knopf springen
        Set("terminalSaved", 99f);
        for (int i = 0; i < 90 * 4 && (float)Get("terminalSaved") > 1; i++)
        {
            object key = Get("keyHull");
            float gap = Vector2.Distance(
                new Vector2((float)Of(key, "x"), (float)Of(key, "z")),
                new Vector2((float)Get("x"), (float)Get("z"))
            );
            AimAtKey();
            Set("invul", 9f);
            Call(
                "InputFrame",
                0f,
                gap > .25f ? 1f : 0f,
                0f,
                0f,
                false,
                false,
                gap < 1.6f,
                false,
                false,
                false,
                false
            );
            Call("Sim", Step);
        }
        Expect((float)Get("terminalSaved") < .1f, "ein Sprung auf den Knopf speichert nicht");
        for (int i = 0; i < 90 * 2; i++)
        {
            Set("invul", 9f);
            Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
            Call("Sim", Step);
        }
        object hull = Get("keyHull");
        Expect(
            (bool)Get("grounded") && (float)Get("y") < (float)Of(hull, "top") - .4f,
            "der Knopf wirft die Figur nicht auf den Boden zurück"
        );
        Expect((float)Get("terminalSaved") > 1.5f, "die Figur ist mehrmals auf dem Knopf gelandet");
    }

    static void AimAtKey()
    {
        object key = Get("keyHull");
        Set(
            "yaw",
            Mathf.Atan2(
                (float)Of(key, "x") - (float)Get("x"),
                (float)Of(key, "z") - (float)Get("z")
            )
        );
    }

    static void Use()
    {
        Set("invul", 9f);
        Set("use", true);
        Call("Sim", Step);
    }

    static string[] Rows()
    {
        if (Get("holoMaterials") == null)
            Call("InitializeTerminal");
        Set("holoShown", -1);
        Set("terminalSaved", 99f);
        Call("WriteScreen");
        return (string[])Get("holoRows");
    }

    static string Progress() =>
        string.Join(
            " ",
            Array.ConvertAll(
                new[]
                {
                    "stage",
                    "ropes",
                    "stinger",
                    "coat",
                    "rod",
                    "laser",
                    "boots",
                    "boostSkillLevel",
                    "boostSkillProgress",
                    "hpSkillLevel",
                    "hpSkillProgress",
                    "sprintSkillLevel",
                    "sprintSkillProgress",
                    "starOwned",
                    "ending",
                    "apeFollows",
                    "characterPalette",
                    "characterPack",
                    "characterHairStyle",
                    "characterSkinTone",
                },
                name => Convert.ToString(Get(name), CultureInfo.InvariantCulture)
            )
        );

    /// <summary>Alle gespeicherten Fortschrittswerte als Text.</summary>
    static string Snapshot() =>
        string.Join(
            "|",
            Array.ConvertAll(progress, key =>
                !PlayerPrefs.HasKey(key)
                    ? "-"
                    : PlayerPrefs.GetInt(key, int.MinValue)
                        + "/"
                        + PlayerPrefs
                            .GetFloat(key, float.MinValue)
                            .ToString("R", CultureInfo.InvariantCulture)
                        + "/"
                        + PlayerPrefs.GetString(key, "")
            )
        );

    /// <summary>Bilder: nah und fern, Tag und Nacht, mit und ohne Spielstand, beim Speichern und andere Regionen.</summary>
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        expect = (ok, text) =>
        {
            if (!ok)
                Debug.LogError("FernTerminal: " + text);
        };
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            Start();
            Set("characterEditorOpen", false);
            foreach (int seed in new[] { 42, 7 })
            {
                UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
                Call("RebuildWorld", seed);
                foreach (bool day in new[] { true, false })
                {
                    string light = seed + (day ? "_tag" : "_nacht");
                    Set("state", 1);
                    Set("dayMode", day ? 1 : 2);
                    Set("daylight", day ? 1f : 0f);
                    Set("dayPhase", day ? 0f : .5f);
                    Set("savedAt", null);
                    Set("sessionStored", false);
                    Call("Spawn");
                    Shot(target, light + "_start", 90, 0, true);
                    if (seed != 42)
                        continue;
                    Shot(target, light + "_leer", 30, 2.3f);
                    SaveHere();
                    for (int i = 0; i < 30; i++) // noch einen Schritt näher
                    {
                        Call(
                            "InputFrame",
                            0f,
                            .5f,
                            0f,
                            0f,
                            false,
                            false,
                            false,
                            false,
                            false,
                            false,
                            false
                        );
                        Call("Sim", Step);
                    }
                    Set("moveX", 0f);
                    Set("moveZ", 0f);
                    Shot(target, light + "_davor", 60, 0, true);
                    Use();
                    Shot(target, light + "_speichern", 18, 0, true);
                    Shot(target, light + "_nah", 300, 2.3f);
                    Shot(target, light + "_schraeg", 45, 2.8f, false, .8f);
                    Shot(target, light + "_12m", 45, 12);
                    Shot(target, light + "_25m", 45, 25);
                }
            }
            object cfg = Get("cfg");
            SaveHere();
            Set("terminalSaved", 99f);
            Put(cfg, "termLongDate", 1f);
            Shot(target, "worte", 20, 2.3f);
            Shot(target, "hinten", 20, -3);
            Measure();
            Debug.Log("FernTerminal: fertig");
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Rechenzeit und Speicherzuteilungen von Simulation und Zeichnen des Terminals, direkt davor stehend.</summary>
    static void Measure()
    {
        Call("GoToTerminal");
        Call("DrawScene", 1.6f);
        var draw = (Action)
            Delegate.CreateDelegate(
                typeof(Action),
                game,
                typeof(Fernlicht).GetMethod("DrawTerminal", Any)
            );
        var tick =
            (Action<float>)
                Delegate.CreateDelegate(
                    typeof(Action<float>),
                    game,
                    typeof(Fernlicht).GetMethod("TickTerminal", Any)
                );
        const int frames = 3000;
        for (int i = 0; i < 60; i++)
            draw();
        GC.Collect();
        long before = GC.GetTotalMemory(false);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < frames; i++)
        {
            tick(Step);
            draw();
        }
        watch.Stop();
        Debug.Log(
            $"FernTerminal: {watch.Elapsed.TotalMilliseconds / frames:0.000} ms und {(GC.GetTotalMemory(false) - before) / frames} Byte je Bild"
        );
    }

    /// <summary>Ein Bild nach einigen Schritten. gap = Abstand der Kamera vor dem Bildschirm, own = Kamera des Spiels.</summary>
    static void Shot(
        string folder,
        string name,
        int steps,
        float gap,
        bool own = false,
        float side = 0
    )
    {
        if (!own)
            Call("WarpTo", 0f, -9f, 0); // nicht im Bild
        for (int i = 0; i < steps; i++)
        {
            Set("invul", 9f);
            Set("life", 90f);
            Set("fade", 0f);
            Call("Sim", Step);
        }
        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(1280, 800, 24);
        camera.targetTexture = screen;
        camera.aspect = 1.6f;
        Call("DrawScene", 1.6f);
        if (own)
            Debug.Log(
                $"FernTerminal: {name}: Aktion {Get("action")}, Tastenhinweis {Get("showKey")} bei {(float)Get("ex") * 1280:0}, {(float)Get("ey") * 800:0}"
            );
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        if (!own)
        {
            object spot = Get("terminal");
            float turn = (float)Of(spot, "a") + side;
            var middle = new Vector3(
                (float)Of(spot, "x"),
                (float)Of(spot, "y") + 1.95f,
                (float)Of(spot, "z")
            );
            camera.transform.position =
                middle
                - new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * gap * 1.0f
                + Vector3.up * .1f;
            camera.transform.LookAt(middle);
            camera.fieldOfView = 56;
        }
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
    }

    static object Of(object target, string name) =>
        (
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht")
        ).GetValue(target);

    static void Put(object target, string name, object value) =>
        (
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht")
        ).SetValue(target, value);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(m.IsStatic ? null : game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
