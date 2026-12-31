using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Teil von FernGear: Prüfungen der Diamantsuche, die Bilder dazu macht FernQuest.cs. Laufen in CheckSaga mit.
/// Einzeln: -executeMethod FernGear.CheckQuestAlone (unter 15 s).
/// </summary>
public static partial class FernGear
{
    // Abschnitte der Reise, siehe Story/Fernlicht.Story.cs
    const int StoryFree = 0,
        StoryShove = 21,
        StoryDeflect = 22,
        StoryHurl = 23,
        StoryUfoFall = 24;

    public static void CheckQuestAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            game = FernCheck.NewWorld(42);
            Set("characterEditorOpen", false); // sonst gelten Schild, Handschuh und Angel als abgelegt
            cfg = Get("cfg");
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            CheckQuest(
                (good, message) =>
                {
                    if (good)
                        return;
                    wrong++;
                    Debug.Log("FernQuest: FEHLER " + message);
                }
            );
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernQuest: alles in Ordnung" : $"FernQuest: {wrong} Fehler");
    }

    static void CheckQuest(Action<bool, string> expect)
    {
        Set("ending", 0);
        CheckMount(expect);
        CheckLid(expect);
        CheckStall(expect);
        CheckDash(expect);
        CheckCell(expect);
        CheckTroll(expect);
        CheckDeflect(expect);
        CheckParts(expect);
        CheckQuestSave(expect);
        CheckTunes(expect);
        CheckGunners(expect);
        CheckGate(expect);
        LeaveQuest();
    }

    static int StoryNow => (int)Get("story");

    static float Away(Vector3 at) =>
        Vector2.Distance(new Vector2(at.x, at.z), new Vector2((float)Get("x"), (float)Get("z")));

    /// <summary>Aufsitzen gelingt nur mit einem Sprung in der Nähe, die Taste E bewirkt nichts.</summary>
    static void CheckMount(Action<bool, string> expect)
    {
        Call("JumpToRealm");
        Until(4, () => false); // erst landet er
        var bed = (Vector3)Get("dragonAt");
        Call("WarpTo", bed.x - 6, bed.z, 0);
        Until(6, () => (float)Get("dragonOffer") >= 1);
        expect((float)Get("dragonOffer") >= 1, "der Drache verneigt sich nicht");
        Call("Nearby");
        Call("Interact");
        Until(.5f, () => false);
        expect(!(bool)Get("dragonRidden"), "der Drache nimmt die Figur ohne Sprung auf");
        Set("jump", true);
        expect(
            Until(1.5f, () => (bool)Get("dragonRidden")),
            "der Sprung setzt die Figur nicht auf den Drachen"
        );
        expect(
            Until(60, () => (float)Get("x") < 2000 && !(bool)Get("dragonRidden")),
            "der Ritt endet nicht zu Hause"
        );
        LeaveQuest();
    }

    /// <summary>Die Kuppel öffnet sich nur mit Schlüssel und in der Nähe.</summary>
    static void CheckLid(Action<bool, string> expect)
    {
        Call("JumpToStory", 17);
        Vector3 pad = Place("BoardSpot");
        Set("ufoKey", false);
        Call("WarpTo", pad.x, pad.z + 6, 0);
        Until(2.5f, () => false);
        expect((float)Get("lidOpen") <= 0, "die Kuppel öffnet sich ohne Schlüssel");
        Set("ufoKey", true);
        Until(3, () => false);
        expect((float)Get("lidOpen") >= 1, "die Kuppel bleibt trotz Schlüssel zu");
        Call("WarpTo", pad.x, pad.z + 40, 0);
        Until(3, () => false);
        expect((float)Get("lidOpen") <= 0, "die Kuppel bleibt in der Ferne offen");
        LeaveQuest();
    }

    static void CheckStall(Action<bool, string> expect)
    {
        Call("JumpToRealm");
        Vector3 can = Place("ReactorAt");
        float Healed(float away)
        {
            Call("WarpTo", can.x, can.z + away, 0);
            Set("life", 10f);
            for (int i = 0; i < 90; i++)
                Call("Sim", Step);
            return (float)Get("life") - 10;
        }
        float reach = (float)Of(cfg, "reactorRadius"),
            near = Healed(reach * .8f),
            far = Healed(reach + 3);
        expect(near > 20, $"der Reaktor heilt nur {near:0} in einer Sekunde");
        expect(far < 5, $"der Reaktor heilt auch außerhalb des Radius ({far:0})");
        LeaveQuest();
    }

    /// <summary>Eine getroffene Eidechse ist in weniger als einer Sekunde beim Spieler, der Büffel bleibt fern.</summary>
    static void CheckDash(Action<bool, string> expect)
    {
        Call("JumpToRealm");
        Set("dragonAct", 0);
        Until(1, () => false);
        object lizard = Folk(0);
        var home = (Vector3)Of(lizard, "at");
        Call("WarpTo", home.x + 9, home.z, 0);
        Set("invul", 0f);
        Call("StrikeFolk", lizard, home + Vector3.up);
        float closest = 99,
            when = 0;
        for (int i = 0; i < 90 * 3; i++)
        {
            Set("life", 100f);
            Call("Sim", Step);
            float gap = Away((Vector3)Of(lizard, "at"));
            if (gap < 2.3f && closest >= 2.3f)
                when = i * Step;
            closest = Mathf.Min(closest, gap);
        }
        Debug.Log($"FernQuest: Eidechse nach {when:0.00} s beim Spieler, {closest:0.0} m");
        expect(
            closest < 2.3f && when < 1.6f,
            $"die Eidechse stürmt nicht zum Spieler ({closest:0.0} m nach {when:0.0} s)"
        );
        LeaveQuest();
    }

    static void CheckCell(Action<bool, string> expect)
    {
        foreach (string target in new[] { "Zelle", "König", "Königin" })
        {
            Call("JumpToPrison");
            Until(1, () => false);
            Vector3 cell = Place("CellAt");
            if (target == "Zelle")
            {
                // Von vorn in die Zelle laufen: sie muss die Figur aufhalten
                Call("WarpTo", cell.x, cell.z + 4, 0);
                Set("yaw", 3.1415927f);
                Set("dir", 3.1415927f);
                Until(2, () => false, 1);
                expect(
                    Away(cell) > .8f * (float)Property("CellRadius"),
                    $"die Figur läuft in die Zelle ({Away(cell):0.0} m)"
                );
                Call("WarpTo", cell.x, cell.z + 2.2f, 0);
                Set("yaw", 3.1415927f);
                Set("dir", 3.1415927f);
                expect((bool)Call("PunchCell"), "der Schlag trifft die Zelle nicht");
            }
            else
            {
                Call("WarpTo", 4000f, -8f, 0);
                object f = Folk(target == "König" ? 3 : 4);
                Call("StrikeFolk", f, (Vector3)Of(f, "at") + Vector3.up);
            }
            expect(StoryNow == StoryShove, target + ": der König wehrt sich nicht mit dem Stoß");
            float ground = (float)Get("y"),
                top = ground;
            Until(9, () =>
            {
                top = Mathf.Max(top, (float)Get("y"));
                return StoryNow == StoryFree;
            });
            float c = (float)Get("z");
            expect(c > 24.5f, $"{target}: der Stoß endet bei z {c:0} statt vor dem Tor");
            expect(top - ground < 4.5f, $"{target}: der Stoß wirft {top - ground:0.0} m nach oben");
            expect((float)Get("life") > 0 && (int)Get("state") == 1, target + ": der Stoß tötet");
            LeaveQuest();
        }
    }

    static void CheckTroll(Action<bool, string> expect)
    {
        Call("JumpToPrison"); // Burg nach dem UFO-Flug
        Set("dragonAct", 0);
        Until(.5f, () => false);
        // Faul am Feuer, bis er angegriffen wird
        Call("WarpTo", 4000 - 25.5f, 36f, 0);
        Until(3, () => false);
        expect((int)Get("trollAct") == 0, "der Troll greift ungereizt an");
        // Hinter dem Baum bei (-24, 40)
        Call("ChargeTroll");
        var start = (Vector3)Get("trollAt");
        Until(.5f, () => false);
        expect((Vector3)Get("trollAt") == start, "der Troll lädt nicht im Stehen auf");
        bool dropped = false;
        expect(Until(12, () =>
            {
                dropped |= (bool)Get("shieldDropped");
                return (int)Get("trollAct") == 4;
            }), "der Troll rennt nicht gegen den Baum, Zustand " + Get("trollAct"));
        Until(1, () => dropped |= (bool)Get("shieldDropped"));
        expect(dropped, "der Troll verliert den Schild nicht");
        var knockedOut = (Vector3)Get("trollAt");
        float facing = (float)Get("trollDir");
        Call("ResetTroll");
        expect((bool)Get("trollFixed") && knockedOut == (Vector3)Get("trollAt") &&
            facing == (float)Get("trollDir"), "Troll beim Neuaufbau versetzt");
        var shield = (Vector3)Get("shieldDrop");
        Call("WarpTo", shield.x, shield.z + 1, 0);
        expect(
            Until(4, () => (bool)Get("shieldOwned")),
            "der Schild wird bei Berührung nicht aufgehoben"
        );
        Until(20, () => false);
        expect((int)Get("trollAct") == 4, "der Troll bleibt nicht ausgeknockt");
        LeaveQuest();
    }

    static void CheckDeflect(Action<bool, string> expect)
    {
        // Ohne ausgerichteten Schild wirft der König die Figur vor das Tor
        Call("JumpBeforeKing");
        Call("StrikeFolk", Folk(3), new Vector3(4000, 1, -14));
        Until(4, () => StoryNow != StoryShove);
        expect((int)Get("magnetState") == 0, "der Stoß prallt auch ohne Ausrichten ab");
        LeaveQuest();
        PrepareAim();
        Call("StrikeFolk", Folk(3), new Vector3(4000, 1, -14));
        bool Aimed(int steps, Func<bool> done)
        {
            for (int i = 0; i < steps; i++)
            {
                Set("life", 100f);
                Set("aim", true);
                Call("Sim", Step);
                if (done())
                    return true;
            }
            return false;
        }
        expect(Aimed(360, () => StoryNow == StoryDeflect), "die Magie prallt nicht am Schild ab");
        expect(
            Aimed(900, () => (int)Get("magnetState") == 1),
            "der Magnet heftet sich nicht an den Schild"
        );
        expect((float)Get("magpieDown") > 0, "die Elster ist nicht getroffen");
        expect(Aimed(900, () => StoryNow == StoryHurl), "der König wirft die Figur nicht ins UFO");
        expect(Aimed(1800, () => StoryNow == StoryUfoFall), "das UFO fliegt nicht nach Hause");
        expect((float)Get("x") < 2000, "der Absturz beginnt nicht zu Hause");
        expect(Aimed(1800, () => StoryNow == StoryFree), "der Absturz endet nicht");
        expect((bool)Get("ufoInIgloo"), "das UFO steckt nicht im Iglu");
        float gap = Vector2.Distance(
            new Vector2((float)Get("x"), (float)Get("z")),
            new Vector2((float)Property("IglooX"), (float)Property("IglooZ"))
        );
        expect(gap > 4 && gap < 14, $"die Figur landet {gap:0} m vom Iglu entfernt");
        bool stands = false;
        foreach (object p in (IList)Get("props"))
            stands |= (string)Of(p, "id") == "igloo";
        expect(stands, "das Iglu ist weg");
    }

    static void PrepareAim()
    {
        Set("rodInHand", false); // mit der Angel in der Hand ist der Schild nicht bereit
        Call("JumpBeforeKing");
        for (int i = 0; i < 40; i++)
        {
            Set("aim", true);
            Call("Sim", Step);
        }
    }

    /// <summary>Magnet zum Erfinder, drei Teile anziehen, Schnabel erbeuten, Diamant.</summary>
    static void CheckParts(Action<bool, string> expect)
    {
        Set("ending", 3);
        object monkey = InventorMonkey();
        Call("PlaceInventor", 0);
        void Visit()
        {
            Stand((float)Of(monkey, "x") + 2.2f, (float)Of(monkey, "z"));
            Set("biome", 0);
        }
        Set("shieldOwned", true);
        Set("magnetState", 1);
        Set("craft", 0);
        Set("partsHave", 0);
        Visit();
        expect(
            Until(20, () => (int)Get("magnetState") == 2 && (int)Get("craft") == 1),
            "der Affe baut den Magneten nicht um"
        );
        string[] chances = { "chanceFlake", "chanceScrew", "chanceClam" };
        var before = Array.ConvertAll(chances, chance => Of(cfg, chance));
        (int biome, int part)[] places = { (3, 0), (0, 1), (4, 2) };
        foreach ((int biome, int part) in places)
        {
            foreach (string chance in chances)
                Put(cfg, chance, 0f);
            (float a, float c) = Within(biome);
            bool Pull(float seconds)
            {
                for (int i = 0; i < seconds * 90; i++)
                {
                    Stand(a, c);
                    Set("life", 100f);
                    Set("invul", 9f);
                    Set("water", 100f);
                    Set("aim", true);
                    Call("Sim", Step);
                    if (((int)Get("partsHave") & 1 << part) != 0)
                        return true;
                }
                return false;
            }
            expect(!Pull(4), $"Teil {part} kommt trotz 0 %");
            Put(cfg, chances[part], 100f);
            expect(Pull(9), $"der Magnet zieht Teil {part} in Biom {biome} nicht an");
        }
        Set("aim", false);
        expect(
            (int)Get("partsHave") == 7,
            "nach drei Biomen sind es nicht drei Teile: " + Get("partsHave")
        );
        Visit();
        expect(
            Until(25, () => (int)Get("craft") == 2),
            "der Affe bemerkt nicht, dass ein Teil fehlt"
        );
        // Schnabel von der Nachteule
        Put(cfg, "chanceBeak", 100f);
        Set("dayMode", 2);
        Set("daylight", 0f);
        object owl = Beast(31);
        Stand((float)Of(owl, "x") + 5, (float)Of(owl, "z"));
        Until(1, () => false);
        Put(owl, "health", 0f);
        Put(owl, "death", 3.24f);
        Put(owl, "looted", false);
        Until(.3f, () => false);
        expect(
            (bool)Get("partDropped") && (int)Get("partKind") == 3,
            "die Eule verliert keinen Schnabel"
        );
        var beak = (Vector3)Get("partDrop");
        Until(2, () => false);
        Stand(beak.x, beak.z);
        expect(
            Until(4, () => ((int)Get("partsHave") & 8) != 0),
            "der Schnabel wird nicht aufgehoben"
        );
        Set("dayMode", 1);
        Set("daylight", 1f);
        Visit();
        expect(Until(60, () => (int)Get("craft") == 3), "der Affe stellt keinen Diamanten her");
        expect(
            Until(20, () => (int)Get("craftAct") == 0),
            "die Vorführung des Diamanten endet nicht"
        );
        for (int i = 0; i < chances.Length; i++)
            Put(cfg, chances[i], before[i]);
    }

    /// <summary>Ein Platz mitten in einem Biom, weit weg von den anderen.</summary>
    static (float, float) Within(int biome)
    {
        for (int i = 0; i < 40000; i++)
        {
            float a = -190 + 380 * Mathf.Repeat(i * .6180339f, 1),
                c = -330 + 660 * Mathf.Repeat(i * .7548777f, 1);
            if (
                (int)Call("Zone", a, c) == biome
                && (float)Call("Edge", a, c) < -6
                && (float)Call("H", a, c) > .4f
            )
                return (a, c);
        }
        Debug.Log("FernQuest: kein Platz in Biom " + biome);
        return (0, 0);
    }

    static void CheckQuestSave(Action<bool, string> expect)
    {
        Stand(4, -8);
        Set("shieldOwned", true);
        Set("magnetState", 2);
        Set("craft", 2);
        Set("partsHave", 13);
        Set("workshopStage", 2);
        Set("trollFixed", true);
        Set("trollRestAt", new Vector3(3972, 0, 40));
        Set("trollRestDir", 1.25f);
        Set("ufoInIgloo", true);
        Call("SaveSession");
        Call("ResetTale");
        Set("ufoInIgloo", false);
        expect(!(bool)Get("shieldOwned") && (int)Get("craft") == 0, "ResetTale lässt etwas übrig");
        Call("LoadSession", true);
        Call("RestoreMoment");
        expect(
            (bool)Get("shieldOwned")
                && (int)Get("magnetState") == 2
                && (int)Get("craft") == 2
                && (int)Get("partsHave") == 13
                && (int)Get("workshopStage") == 2
                && (bool)Get("trollFixed")
                && (Vector3)Get("trollAt") == new Vector3(3972, (float)Call("H", 3972f, 40f), 40) // steht auf dem Gelände
                && (float)Get("trollDir") == 1.25f
                && (bool)Get("ufoInIgloo"),
            $"Schild, Magnet, Teile oder UFO fehlen nach dem Laden: Schild {Get("shieldOwned")}, Magnet {Get("magnetState")}, Bau {Get("craft")}, Teile {Get("partsHave")}, Werkstatt {Get("workshopStage")}, Troll {Get("trollFixed")} {Get("trollAt")} {Get("trollDir")}, UFO {Get("ufoInIgloo")}, Stand {PlayerPrefs.GetString("fernlicht.session").Length} Zeichen, Welt {Get("worldSeed")}/{Call("SavedSeed")}"
        );
        Set("state", 1);
        LeaveQuest();
    }

    static void CheckTunes(Action<bool, string> expect)
    {
        int Now() => (int)Property("TuneNow");
        // Die Prüfwelt läuft ohne Awake: Klänge und Hörer fehlen noch
        if (Get("seaFilter") == null || !(AudioLowPassFilter)Get("seaFilter"))
        {
            if (!(Camera)Get("viewCamera"))
            {
                var ears = new GameObject("Ears").AddComponent<Camera>();
                ears.transform.SetParent(game.transform);
                ears.gameObject.AddComponent<AudioListener>();
                Set("viewCamera", ears);
            }
            var clips = (System.Collections.Generic.Dictionary<string, AudioClip>)Get("clips");
            foreach (string name in (string[])Get("TuneClips"))
                clips[name] = Resources.Load<AudioClip>(name);
            Call("StartTunes");
            foreach (AudioSource tune in (AudioSource[])Get("tunes"))
                expect(tune.clip && tune.clip.length > 10, "eine Musik der Reise fehlt");
        }
        expect(Now() == -1, "zu Hause läuft Musik der Reise");
        Call("JumpToRealm");
        expect(Now() == 0, "in der Burg fehlt die königliche Musik");
        LeaveQuest();
        Call("JumpToStory", 3);
        Until(1, () => false);
        expect(Now() == 1, "im Drachenflug fehlt die epische Musik, Abschnitt " + StoryNow);
        Call("JumpToStory", 4);
        expect(Until(25, () => StoryNow == 5), "der Sturz endet nicht im Meer");
        for (int i = 0; i < 90; i++)
            Call("MixTunes", Step);
        var ear = (AudioLowPassFilter)Get("seaFilter");
        expect(ear.enabled && ear.cutoffFrequency < 2000, "unter Wasser klingt es nicht gedämpft");
        LeaveQuest();
        for (int i = 0; i < 180; i++)
            Call("MixTunes", Step);
        expect(!ear.enabled, "der Klang bleibt nach dem Wasser gedämpft");
        Call("JumpToStory", 8);
        expect(Now() == 2, "auf dem Schiff fehlt die Piratenmusik");
        LeaveQuest();
    }

    static void CheckGunners(Action<bool, string> expect)
    {
        Call("JumpToStory", 8);
        int toUfo = 0,
            toShip = 0,
            next = (int)Get("nextBall");
        var balls = (Array)Get("gunBalls");
        Until(14, () =>
        {
            while (next != (int)Get("nextBall"))
            {
                if ((bool)Of(balls.GetValue(next), "forUfo"))
                    toUfo++;
                else
                    toShip++;
                next = (next + 1) % balls.Length;
            }
            return StoryNow > 9;
        });
        Debug.Log($"FernQuest: {toUfo} Schüsse der Koalas, {toShip} der Gorillas");
        expect(toUfo > 0 && toShip > 0, $"es schießt nur eine Seite ({toUfo} und {toShip})");
        LeaveQuest();
    }

    static void CheckGate(Action<bool, string> expect)
    {
        Call("JumpToStory", 17);
        Set("ufoKey", true);
        Call("WarpTo", 4000f, 4600f - 6, 0);
        Until(6, () => false);
        float Bow() => (float)Of(((Array)Get("apes")).GetValue(0), "bow");
        expect(Bow() < .1f, "die Gorillas verbeugen sich, bevor die Figur am Eingang ist");
        Call("WarpTo", 4000f, 4600f + 11, 0);
        Until(3, () => false);
        expect(Bow() > .9f, "am Tempeleingang verbeugt sich niemand");
        LeaveQuest();
    }
}
