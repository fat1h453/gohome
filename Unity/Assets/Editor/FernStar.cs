using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft den Respawnkanister (das kleine R, im Code "Star") und zeichnet seine Szenen.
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
        object cfg = Get("cfg"),
            bee = ((Array)Get("animalTunings")).GetValue(0);
        PlayerPrefs.DeleteKey("fernlicht.respawnStar");
        Set("state", 1);
        Set("invul", 9999f);
        Put(cfg, "starChance", 0f);
        for (int i = 0; i < 300; i++)
            Call("MaybeDropStar", bee, false, 3f, 1f, 3f);
        Expect(!(bool)Get("starDropped"), "fällt trotz Wahrscheinlichkeit 0");
        Put(cfg, "starChance", 25f);
        int drops = 0;
        for (int i = 0; i < 4000; i++)
        {
            Call("MaybeDropStar", bee, false, 3f, 1f, 3f);
            drops += (bool)Get("starDropped") ? 1 : 0;
            Set("starDropped", false);
        }
        Expect(drops > 850 && drops < 1150, "25 % ergeben " + drops + " von 4000");

        // Nacht getrennt vom Tag, der Wert der Tierart geht vor, 0 heißt nie, -1 heißt allgemeiner Wert
        Put(cfg, "starChanceNight", 80f);
        float Chance(bool night) => (float)Call("StarChance", bee, night);
        Expect(Chance(false) == 25 && Chance(true) == 80, "Tag und Nacht sind nicht getrennt");
        Put(bee, "dropDay", 0f);
        Put(bee, "dropNight", 55f);
        Expect(Chance(false) == 0 && Chance(true) == 55, "der Wert der Tierart gilt nicht");
        Put(bee, "dropDay", -1f);
        Put(bee, "dropNight", -1f);
        Expect(Chance(false) == 25 && Chance(true) == 80, "-1 gilt nicht als allgemeiner Wert");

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
        Call("MaybeDropStar", bee, false, 3f, 1f, 3f);
        Expect(!(bool)Get("starDropped"), "zweiter fällt, obwohl die Figur schon einen hat");
        Expect((bool)Get("StarKept"), "gehört nicht zum Spielstand");

        Stand(0, 0);
        Call("PlaceStar");
        Expect((bool)Get("starPlaced") && !(bool)Get("starOwned"), "lässt sich nicht platzieren");
        Vector3 first = (Vector3)Get("starAt");
        Call("MaybeDropStar", bee, false, 3f, 1f, 3f);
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
        Stand(star.x + 2, star.z);
        Set("starOwned", true);
        Call("PlaceStar");
        for (int i = 0; i < 100; i++)
        {
            Call("TickPlacedStar", Step);
            Expect((float)Get("starRoll") == 0, "kippt beim Platzieren neben der Figur");
        }
        spot = (Vector3)Get("starSpot");

        // Tod weit weg: genau eine Rettung zum Platz, beim nächsten Tod der normale Bildschirm
        Set("starOwned", false);
        Stand(-20, -30);
        Kill();
        Expect((int)Get("state") == 9, "Tod startet keine Rettung");
        float highest = 0;
        bool aired = false;
        for (int i = 0; i < 90 * 40 && (int)Get("state") == 9; i++)
        {
            Call("Sim", Step);
            aired |= (bool)Get("Breathing") && !(bool)Get("grounded") && (float)Get("life") > 1;
            highest = Mathf.Max(highest, (float)Get("y"));
        }
        var here = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        Expect((int)Get("state") == 1, "Rettung endet nicht im Spiel");
        Expect(aired, "Transport: keine Beatmung unterwegs");
        Expect(Vector3.Distance(here, spot) < .3f, "setzt bei " + here + " ab statt " + spot);
        Expect(highest > spot.y + 4, "trägt die Figur nicht durch die Luft");
        float share = (float)Get("life") / (float)Get("maxLife") * 100;
        Expect(
            Mathf.Abs(share - (float)Of(cfg, "starLife")) < 1,
            "Transport: Leben " + share + " %"
        );
        Expect(!(bool)Get("starPlaced"), "bleibt nach der Rettung stehen");
        Expect(!(bool)Get("StarKept"), "ist nach der Rettung noch da");
        Kill();
        Expect((int)Get("state") == 8, "zweiter Tod führt nicht zur Todessequenz");
        for (int i = 0; i < 400; i++)
            Call("Sim", Step);
        Expect((int)Get("state") == 7, "zweiter Tod endet nicht im Todesbildschirm");

        CheckPickup(cfg, Expect);
        CheckDeath(cfg, Expect);
        CheckRevival(cfg, Expect);

        Set("starPlaced", true);
        Call("ResetWorld", 0);
        Expect(!(bool)Get("starPlaced") && !(bool)Get("starOwned"), "überlebt ein neues Spiel");
        Put(cfg, "starChance", 12f);
    }

    /// <summary>Platzierten Kanister mit E aufheben, Propeller nur im Winkradius, LED an der Spitze der Stange.</summary>
    static void CheckPickup(object cfg, Action<bool, string> Expect)
    {
        const int take = 22; // ActionTakeStar
        Set("state", 1);
        Stand(12, 6);
        Set("starOwned", true);
        Call("PlaceStar");
        Expect((bool)Get("starPlaced"), "Aufheben: lässt sich nicht platzieren");
        Call("Nearby");
        Expect((int)Get("action") != take, "Aufheben: schon möglich, während er noch wächst");
        for (int i = 0; i < 110; i++)
            Call("TickPlacedStar", Step);
        float wave = (float)Of(cfg, "starWaveRadius"),
            level = (float)Call("StarHumLevel");
        Expect(level > .5f, "Propeller: daneben nur zu " + level + " zu hören");
        Vector3 star = (Vector3)Get("starAt");
        Stand(star.x + wave - .8f, star.z);
        float edge = (float)Call("StarHumLevel");
        Expect(edge > 0 && edge < level, "Propeller: am Rand des Winkradius " + edge);
        Call("Nearby");
        Expect((int)Get("action") != take, "Aufheben: geht aus " + wave + " m");
        Stand(star.x + wave + 1, star.z);
        Expect((float)Call("StarHumLevel") == 0, "Propeller: außerhalb des Winkradius zu hören");
        Stand(12, 6);
        Set("starOwned", true); // mit einem zweiten am Rucksack bleibt er stehen
        Call("Nearby");
        Expect((int)Get("action") != take, "Aufheben: trägt danach zwei");
        Set("starOwned", false);
        Call("Nearby");
        Expect(
            (int)Get("action") == take,
            "Aufheben: kein Hinweis, sondern Aktion " + Get("action")
        );
        Call("Interact");
        Expect(
            (bool)Get("starOwned") && !(bool)Get("starPlaced"),
            "Aufheben: liegt nicht wieder am Rucksack"
        );
        Expect((float)Call("StarHumLevel") == 0, "Propeller: nach dem Aufheben noch zu hören");
        for (int i = 0; i < 90; i++)
            Tick();
        Expect((float)Get("petShrink") == 0, "Aufheben: bleibt groß");
        Expect(
            Vector3.Distance((Vector3)Get("petAt"), (Vector3)Call("PetPlace")) < .5f,
            "Aufheben: folgt nicht"
        );
        Call("PlaceStar");
        Expect((bool)Get("starPlaced"), "Aufheben: lässt sich danach nicht neu platzieren");
        Set("starPlaced", false);
        Set("starOwned", false);

        foreach (string clip in new[] { "starHum", "respirator", "choke" })
            Expect(Resources.Load<AudioClip>(clip) != null, "Klang " + clip + " fehlt");
    }

    /// <summary>
    /// Tod ohne Kanister: Mit Spielstand wird er geladen, sonst kommt das Todesmenü. Atmungskanister füllen das CO2.
    /// </summary>
    static void CheckDeath(object cfg, Action<bool, string> Expect)
    {
        bool stored = (bool)Get("sessionStored");
        foreach (bool saved in new[] { true, false })
        {
            Set("state", 1);
            Stand(12, 6);
            Set("sessionStored", saved);
            Kill();
            for (int i = 0; i < 400; i++)
                Call("Sim", Step);
            Expect((int)Get("state") == 7, "Tod: endet in Zustand " + Get("state"));
            Expect(
                (bool)Get("loadingSave") == saved,
                saved ? "Tod: lädt den Spielstand nicht" : "Tod: kein Todesmenü"
            );
            Expect(
                !saved || (float)Get("loadFade") > (float)Of(cfg, "deathLoadTime"),
                "Tod: Abblenden endet nicht"
            );
        }
        Put(cfg, "deathLoads", 0f);
        Set("sessionStored", true);
        Call("EndDeath");
        Expect(!(bool)Get("loadingSave"), "Tod: lädt trotz abgeschalteter Einstellung");
        Put(cfg, "deathLoads", 1f);
        Set("sessionStored", stored);
        Set("loadingSave", false);
        Set("state", 1);
        Set("life", 100f);
        Expect((float)Of(cfg, "starLife") == 100, "CO2 nach dem Respawn ist nicht voll");
    }

    /// <summary>
    /// Getragener Kanister: Er hilft vor dem platzierten, direkt am Todesort, und bringt die Figur nur dann woanders
    /// hin, wenn sie dort nicht stehen kann.
    /// </summary>
    static void CheckRevival(object cfg, Action<bool, string> Expect)
    {
        float goal = (float)Of(cfg, "starLife");
        Set("state", 1);
        // Einer steht, einen trägt sie. Neben ihr ein wütendes Tier, dazu Hitze und Durst
        Stand(12, 6);
        Set("starOwned", true);
        Call("PlaceStar");
        Vector3 placed = (Vector3)Get("starAt"),
            spot = (Vector3)Get("starSpot");
        Stand(-20, -30);
        Set("starOwned", true);
        Set("heat", 90f);
        Set("water", 3f);
        object beast = null;
        foreach (object e in (IList)Get("creatures"))
            if ((int)Of(e, "kind") == 8 && (float)Of(e, "health") > 0)
                beast = e;
        if (beast != null)
        {
            Put(beast, "x", -18.4f);
            Put(beast, "z", -30f);
            Put(beast, "y", Call("H", -18.4f, -30f));
            Put(beast, "angry", true);
        }
        var before = new Vector3(-20, (float)Get("y"), -30);
        Kill();
        Expect((int)Get("state") == 9, "vor Ort: Tod startet keine Hilfe");
        Expect(!(bool)Get("starOwned"), "vor Ort: der getragene wird nicht verbraucht");
        // Pause mitten in der Szene: alles steht still und geht danach weiter
        for (int i = 0; i < 200; i++)
            Call("Sim", Step);
        float held = (float)Get("rescueTime");
        Call("Pause");
        for (int i = 0; i < 90; i++)
            Call("Sim", Step);
        Expect(
            (int)Get("state") == 2 && (float)Get("rescueTime") == held,
            "vor Ort: Pause hält die Szene nicht an"
        );
        Call("Pause");
        Expect((int)Get("state") == 9, "vor Ort: Szene geht nach der Pause nicht weiter");
        Expect((bool)Get("StarKept"), "vor Ort: der platzierte ist nicht gesichert");
        Follow("vor Ort", goal, Expect);
        Expect(
            Vector3.Distance(Here(), before) < .1f,
            "vor Ort: Figur steht bei " + Here() + " statt " + before
        );
        Expect(
            (bool)Get("starPlaced") && (Vector3)Get("starAt") == placed,
            "vor Ort: der platzierte ist weg"
        );
        Expect(
            (float)Get("heat") < 1 && (float)Get("water") > 99,
            "vor Ort: Hitze oder Durst bleiben"
        );
        if (beast != null)
        {
            float gap = Vector2.Distance(
                new Vector2((float)Of(beast, "x"), (float)Of(beast, "z")),
                new Vector2(-20, -30)
            );
            Expect(
                gap > 5 && !(bool)Of(beast, "angry"),
                "vor Ort: Tier steht noch " + gap + " m entfernt"
            );
        }
        else
            Expect(false, "vor Ort: kein Tier zum Prüfen");
        // Der nächste Tod gehört dem platzierten, der danach ist endgültig
        Kill();
        Expect(!(bool)Get("rescueHere"), "zweiter Tod verwendet nicht den platzierten");
        Follow("danach", goal, Expect);
        Expect(
            Vector3.Distance(Here(), spot) < .3f && !(bool)Get("starPlaced"),
            "danach: falscher Platz"
        );
        Kill();
        Expect((int)Get("state") == 8, "dritter Tod führt nicht zur Todessequenz");

        // Im Sprung: fällt zu Boden und steht dort auf
        Stand(-20, -30);
        Set("y", (float)Get("y") + 1.5f);
        Set("grounded", false);
        Revive("im Sprung", goal, Expect);
        Expect(
            Mathf.Abs((float)Get("y") - (float)Call("H", -20f, -30f)) < .02f,
            "im Sprung: landet nicht"
        );

        // Zwischen zwei Greifhaken-Stationen in der Luft
        for (int i = 0; i < 5; i += 2)
        {
            object a = Call("Anchor", i),
                b = Call("Anchor", i + 1);
            float part = i == 2 ? .8f : .35f;
            Set("peak", i);
            Set("markIndex", i + 1);
            Set("x", Mathf.Lerp((float)Of(a, "x"), (float)Of(b, "x"), part));
            Set("z", Mathf.Lerp((float)Of(a, "z"), (float)Of(b, "z"), part));
            Set("y", Mathf.Lerp((float)Of(a, "y"), (float)Of(b, "y"), part) + 5);
            Set("grounded", false);
            Set("grapple", 1 - part);
            string name = "am Seil " + i;
            Revive(name, goal, Expect);
            object near = part > .5f ? b : a;
            var dock = new Vector3(
                (float)Of(near, "x"),
                (float)Of(near, "y"),
                (float)Of(near, "z")
            );
            Expect(
                Vector3.Distance(Here(), dock) < .4f,
                name + ": steht bei " + Here() + " statt " + dock
            );
            Expect((int)Get("peak") == (part > .5f ? i + 1 : i), name + ": falsche Station");
        }
        Set("peak", 0);

        // In jedem Biom an vielen Orten: Die Figur steht danach fest, nicht im tiefen Wasser und nicht im Hindernis
        var dice = new System.Random(5);
        var seen = new HashSet<int>();
        int deep = 0;
        for (int i = 0; i < 90; i++)
        {
            float a = 0,
                c = 0;
            do
            {
                a = (float)dice.NextDouble() * 360 - 180;
                c = (float)dice.NextDouble() * 360 - 180;
            } while ((float)Call("Edge", a, c) > -2.4f);
            if (i == 0) // Mitte des Teichs
            {
                a = (float)Get("poolX");
                c = (float)Get("poolZ");
            }
            Stand(a, c);
            Set("safeX", 0f);
            Set("safeZ", 0f);
            deep += (float)Get("y") < -1.45f ? 1 : 0;
            int zone = (int)Call("Zone", a, c);
            string name = "Biom " + zone + " bei " + a.ToString("0") + "/" + c.ToString("0");
            Set("starOwned", true);
            Set("invul", 0f);
            Call("BeginDeath");
            // Den vollen Ablauf je Biom einmal, sonst nur den gewählten Platz
            if (seen.Add(zone) || i == 0)
                Follow(name, goal, Expect);
            else
            {
                var to = (Vector3)Get("rescueSpot");
                Set("x", to.x);
                Set("y", to.y);
                Set("z", to.z);
                Set("state", 1);
            }
            Vector3 end = Here();
            Expect(end.y > -1.46f, name + ": steht zu tief, " + end.y);
            Expect(
                (bool)Call("Standable", end.x, end.y, end.z),
                name + ": steht in einem Hindernis"
            );
            Expect(
                Vector2.Distance(new Vector2(a, c), new Vector2(end.x, end.z)) < 26,
                name + ": nächster Platz ist zu weit weg"
            );
        }
        Expect(
            seen.Count == 5 && deep > 0,
            "Orte: nicht alle Biome oder kein tiefes Wasser geprüft"
        );

        // Schneebiom ohne Anzug: Während der Schutzzeit kostet das Klima kein Leben
        bool coat = (bool)Get("coat");
        Set("coat", false);
        Stand((float)Get("nx") + 6, (float)Get("nz"));
        Revive("im Schnee", goal, Expect);
        float life = (float)Get("life");
        for (int i = 0; i < 90 * ((float)Of(cfg, "starShield") - .2f); i++)
            Call("Sim", Step);
        Expect(
            (float)Get("life") >= life - .01f,
            "im Schnee: Schutz hält nicht, Leben " + Get("life")
        );
        for (int i = 0; i < 90 * 2; i++)
            Call("Sim", Step);
        Expect(
            (float)Get("life") < life && (int)Get("state") == 1,
            "im Schnee: Schutz endet nicht"
        );
        Set("coat", coat);
        Set("life", 100f);
        Debug.Log("FernStar: Hilfe am Todesort geprüft, " + deep + " Orte in tiefem Wasser");
    }

    static Vector3 Here() => new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));

    static void Revive(string name, float goal, Action<bool, string> expect)
    {
        Set("state", 1);
        Set("starOwned", true);
        Set("invul", 0f);
        Call("BeginDeath");
        Follow(name, goal, expect);
    }

    /// <summary>Spielt eine Rettung bis zum Ende: keine Sprünge, und das Leben steigt stetig mit der Beatmung.</summary>
    static void Follow(string name, float goal, Action<bool, string> expect)
    {
        Vector3 at = Here(),
            helper = (Vector3)Get("HelperAt");
        float life = (float)Get("life"),
            jump = 0,
            leap = 0,
            gain = 0,
            rising = 0;
        bool falls = false;
        expect(life <= 0, name + ": Leben beginnt bei " + life);
        for (int i = 0; i < 90 * 45 && (int)Get("state") == 9; i++)
        {
            Call("Sim", Step);
            jump = Mathf.Max(jump, Vector3.Distance(at, at = Here()));
            Vector3 next = (Vector3)Get("HelperAt");
            // Der erste Schritt zählt nicht: Von weit her taucht der platzierte absichtlich näher auf
            leap = Mathf.Max(leap, i == 0 ? 0 : Vector3.Distance(helper, next));
            helper = next;
            float now = (float)Get("life");
            falls |= now < life - .001f;
            gain = Mathf.Max(gain, now - life);
            rising += now > life ? Step : 0;
            life = now;
        }
        expect((int)Get("state") == 1, name + ": endet nicht im Spiel");
        expect((bool)Get("grounded"), name + ": steht nicht auf dem Boden");
        expect(jump < 1.3f, name + ": Figur springt um " + jump + " m in einem Schritt");
        expect(leap < 1.6f, name + ": Helfer springt um " + leap + " m in einem Schritt");
        expect(
            !falls && gain < 1.5f && rising > 3,
            name + ": Leben steigt nicht stetig, " + gain + " in " + rising + " s"
        );
        float share = life / (float)Get("maxLife") * 100;
        expect(Mathf.Abs(share - goal) < 1, name + ": Leben " + share + " % statt " + goal);
        expect(
            (float)Get("invul") >= (float)Of(Get("cfg"), "starShield") - .1f,
            name + ": kein Schutz danach"
        );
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
            Icon(target);
            Close(target);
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
            Sequence(target, "star_rescue", 36);
            // Der getragene hilft am Todesort, der platzierte bleibt stehen
            Set("starOwned", true);
            Stand(20, -14);
            Call("PlaceStar");
            Stand(6, -14);
            Set("dir", 0f);
            Set("yaw", 0f);
            Set("starOwned", true);
            for (int i = 0; i < 150; i++)
                Tick();
            Sequence(target, "star_revival", 36);
            // Hüfttief im Teich
            float side = 0;
            while (
                side < 13
                && (float)Call("H", (float)Get("poolX") + side, (float)Get("poolZ")) < -1.4f
            )
                side += .1f;
            Stand((float)Get("poolX") + side, (float)Get("poolZ"));
            Set("starOwned", true);
            for (int i = 0; i < 90; i++)
                Tick();
            Sequence(target, "star_water", 18);
            Debug.Log("FernStar: fertig");
        }
        finally
        {
            restore();
        }
    }

    /// <summary>
    /// Lässt die Figur sterben und nimmt die Rettung auf: alle Phasen als Bildstreifen, dazu einzelne große Bilder.
    /// </summary>
    static void Sequence(string target, string name, int pictures)
    {
        Kill();
        float end =
            (float)Get("BreathTo")
            + ((bool)Get("rescueCarry") ? 2.3f + 2.1f : (float)Of(Get("cfg"), "starHelpWave"));
        var strip = new List<Color[]>();
        float next = 0,
            part = .125f;
        for (int i = 0; strip.Count < pictures && i < 90 * 60; i++)
        {
            if ((int)Get("state") == 9)
                Call("Sim", Step);
            else
                Tick();
            // Auch zwischen den Bildern zeichnen, sonst gelten sie als Zeitsprung und die Figur bewegt sich nicht
            if (i % 3 == 0)
                Pixels(16, 10);
            float now = i * Step;
            if (now >= next)
            {
                strip.Add(Pixels(480, 300));
                next += (end + 2) / pictures;
            }
            if (now > part * end && part < 1)
            {
                Shot(target, name + "_" + Mathf.RoundToInt(part * 8), 1280, 800);
                part += .125f;
            }
        }
        Sheet(Path.Combine(target, name + ".png"), strip, 480, 300);
    }

    /// <summary>Kompasssymbol groß und in der Größe, in der es im Kompass steht.</summary>
    static void Icon(string target)
    {
        var icon = (Texture2D)Call("MakeStarIcon");
        var sheet = new Texture2D(320, 256, TextureFormat.RGB24, false);
        var paint = new RenderTexture(320, 256, 0);
        RenderTexture.active = paint;
        GL.Clear(true, true, new Color(.05f, .13f, .17f));
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, 320, 256, 0);
        Graphics.DrawTexture(new Rect(0, 0, 256, 256), icon);
        Graphics.DrawTexture(new Rect(273, 40, 30, 30), icon);
        Graphics.DrawTexture(new Rect(277, 100, 22, 22), icon);
        GL.PopMatrix();
        sheet.ReadPixels(new Rect(0, 0, 320, 256), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(target, "star_icon.png"), sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(paint);
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    /// <summary>LED an der Propellerstange, an und aus, bei Tag und Nacht.</summary>
    static void Close(string target)
    {
        var meshes = (IDictionary)Get("meshes");
        float tip = ((Mesh)meshes["starBody"]).bounds.max.y;
        if (
            !meshes.Contains("starLed")
            || !meshes.Contains("starLedGlass")
            || Mathf.Abs(tip - .746f) > .02f
        )
            Debug.LogError(
                "FernStar: LED fehlt oder sitzt nicht auf der Stange, Spitze bei " + tip
            );
        var strip = new List<Color[]>();
        foreach (float light in new[] { 1f, 0f })
        {
            Set("daylight", light);
            Set("dayMode", light > 0 ? 1 : 2);
            for (int i = 0; i < 3; i++)
            {
                for (int k = 0; k < 25; k++)
                    Tick();
                strip.Add(Pixels(640, 400));
            }
        }
        Set("dayMode", 1);
        Set("daylight", 1f);
        Sheet(Path.Combine(target, "star_led.png"), strip, 640, 400);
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

    static void Sheet(string file, List<Color[]> strip, int width = 320, int height = 200)
    {
        const int columns = 6;
        int rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(columns * width, rows * height, TextureFormat.RGB24, false);
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(
                i % columns * width,
                (rows - 1 - i / columns) * height,
                width,
                height,
                strip[i]
            );
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    static object Of(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, Any);
        if (field != null)
            return field.GetValue(target);
        // Umwege über Eigenschaften, HelperAt liefert einen Verweis und lässt sich nicht direkt lesen
        if (name == "HelperAt")
            return Get((bool)Get("rescueHere") ? "petAt" : "starAt");
        PropertyInfo property = target.GetType().GetProperty(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht");
        return property.GetValue(target);
    }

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
