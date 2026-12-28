using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Teil von FernGear: Bilder und Prüfungen zu den Plänen vom Commit bc7a83c: Erfinder-Affe, Dschungelplanet, Troll,
/// Schildkrötenschild, Magnet, Diamant. Bilder: FERN_ONLY=inventor,jungle,embers,...
/// </summary>
public static partial class FernGear
{
    static readonly (string name, Action draw)[] TaleScenes =
    {
        ("inventor", ShowInventor),
        ("jungle", ShowJungle),
        ("embers", ShowEmbers),
    };

    public static void CheckTaleAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            game = FernCheck.NewWorld(42);
            cfg = Get("cfg");
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            CheckTale(
                (good, message) =>
                {
                    if (good)
                        return;
                    wrong++;
                    Debug.Log("FernTale: FEHLER " + message);
                }
            );
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernTale: alles in Ordnung" : $"FernTale: {wrong} Fehler");
    }

    /// <summary>Läuft auch in CheckSaga mit.</summary>
    static void CheckTale(Action<bool, string> expect)
    {
        CheckVisits(expect);
        CheckSlam(expect);
        Call("ReviveAll");
        Stand(4, -8);
        Set("dayMode", 1);
        Set("daylight", 1f);
    }

    static object TuningOf(string id)
    {
        foreach (object tuning in (Array)Get("animalTunings"))
            if ((string)Of(tuning, "id") == id)
                return tuning;
        return null;
    }

    /// <summary>Der Jeti kommt nach der ausgelosten Zeit in die Nähe und ersetzt eine liegende Antenne.</summary>
    static void CheckVisits(Action<bool, string> expect)
    {
        object yeti = Beast(Yeti);
        Set("antennaOwned", false);
        Set("antennaDropped", false);
        Set("mastBroken", false); // nach dem Drachenkampf gibt es sonst keine Antenne mehr
        Put(cfg, "yetiEveryMin", 4f);
        Put(cfg, "yetiEveryMax", 6f);
        Set("yetiWait", -1f);
        Stand((float)Get("nx") + 30, (float)Get("nz") + 22);
        Set("biome", 3);
        Set("dayMode", 2);
        Set("daylight", 0f);
        bool Near() => (bool)Of(Of(yeti, "night"), "here") && Far(yeti) < 24;
        expect(!Until(3, Near), "der Jeti wartet die kürzeste Zeit nicht ab");
        expect(Until(9, Near), $"der Jeti erscheint nicht in der Nähe ({Far(yeti):0} m)");
        Until(3, () => false);
        // Besiegt: Er verliert eine Antenne, beim nächsten Besuch eine neue
        Put(yeti, "health", 0f);
        Put(yeti, "death", 3.24f);
        Put(yeti, "looted", false);
        Until(.2f, () => false);
        expect((bool)Get("antennaDropped"), "der Jeti verliert keine Antenne");
        var first = (Vector3)Get("antennaDrop");
        Stand((float)Get("nx") + 34, (float)Get("nz") - 24); // weg von der Antenne
        Set("biome", 3);
        expect(Until(22, Near), "der besiegte Jeti kommt nicht wieder");
        expect(
            (bool)Get("antennaDropped") && ((Vector3)Get("antennaDrop") - first).magnitude > 1,
            "beim nächsten Besuch liegt keine neue Antenne"
        );
        // Tageszeit der Bosse
        object owl = Beast(31),
            hours = TuningOf("rubberOwl");
        Set("antennaDropped", false);
        for (int choice = 0; choice < 3; choice++)
        {
            Put(hours, "hours", (float)choice);
            foreach (bool night in new[] { false, true })
            {
                Set("dayMode", night ? 2 : 1);
                Set("daylight", night ? 0f : 1f);
                Put(owl, "respawn", -1f);
                Until(8, () => false);
                bool here = (bool)Of(Of(owl, "night"), "here");
                expect(
                    here == (choice == 2 || night == (choice == 0)),
                    $"Eule mit Auswahl {choice} ist {(night ? "nachts" : "tagsüber")} {(here ? "da" : "nicht da")}"
                );
            }
        }
        Put(hours, "hours", 0f);
        Put(cfg, "yetiEveryMin", 25f);
        Put(cfg, "yetiEveryMax", 80f);
        Set("dayMode", 1);
        Set("daylight", 1f);
    }

    /// <summary>Angriffssprung des Gorillas: trifft das laufende Ziel und verletzt andere Tiere daneben.</summary>
    static void CheckSlam(Action<bool, string> expect)
    {
        Call("ReviveAll");
        object ape = Beast(Gorilla);
        var others = new System.Collections.Generic.List<object>();
        foreach (object e in Creatures)
            if ((string)Of(e, "id") == "wolf" && others.Count < 2)
                others.Add(e);
        float a = (float)Get("nx") + 26,
            c = (float)Get("nz") + 20;
        void Set3(object e, float dx, float dz)
        {
            Put(e, "x", a + dx);
            Put(e, "z", c + dz);
            Put(e, "y", Call("H", a + dx, c + dz));
        }
        Set3(ape, 0, 0);
        Set3(others[0], 9, 0);
        Set3(others[1], 9, 2.5f);
        Put(cfg, "apePower", 1f);
        float[] before = { (float)Of(others[0], "health"), (float)Of(others[1], "health") };
        expect((bool)Call("LeapAt", ape, others[0]), "der Gorilla springt nicht");
        for (int i = 0; i < 90 * 3 && (float)Of(ape, "leapSpan") > 0; i++)
        {
            Set3(others[0], 9 + i * .02f, 0); // läuft davon
            Call("TickApeHop", ape, 0f, Step);
        }
        for (int i = 0; i < 2; i++)
            expect(
                (float)Of(others[i], "health") < before[i],
                (i == 0 ? "das Ziel" : "das Tier daneben") + " nimmt bei der Landung keinen Schaden"
            );
        // Ohne Ziel bleibt es ein harmloser Sprung
        float left = (float)Of(others[1], "health");
        Set3(ape, 0, 0);
        Call("HopTo", ape, new Vector3(a + 9, (float)Call("H", a + 9, c), c), 1.8f);
        for (int i = 0; i < 90 * 3 && (float)Of(ape, "leapSpan") > 0; i++)
            Call("TickApeHop", ape, 0f, Step);
        expect((float)Of(others[1], "health") == left, "auch der Sprung ohne Ziel macht Schaden");
        Put(cfg, "apePower", 3f);
    }

    static object InventorMonkey()
    {
        Call("ChooseCarrier");
        Call("ChooseInventor");
        return Get("inventor");
    }

    /// <summary>Kamera im Abstand far rings um ein Tier, Höhe high über seinen Füßen.</summary>
    static void Around(object e, float turn, float far, float high, float middle)
    {
        float a = (float)Of(e, "x"),
            b = (float)Of(e, "y"),
            c = (float)Of(e, "z"),
            way = (float)Of(e, "dir") + turn;
        Eye(
            a - 4000 + far * Mathf.Sin(way),
            b + high,
            c + far * Mathf.Cos(way),
            a - 4000,
            b + middle,
            c
        );
    }

    static void ShowInventor()
    {
        object e = InventorMonkey();
        Stand((float)Of(e, "x") + 6, (float)Of(e, "z"));
        Play(30);
        foreach (float turn in new[] { .4f, 1.6f, 3.1f })
            Around(e, turn, 2.1f, 1.1f, .7f);
        Around(e, .3f, 1.1f, 1.25f, 1.15f);
    }

    static void ShowJungle()
    {
        Call("JumpToStory", 17);
        Play(60);
        Eye(0, 3, 4600 - 9, 0, 3, 4610);
        Eye(0, 2.2f, 4600 + 5, 0, 2.4f, 4622);
        Eye(3, 1.8f, 4600 + 9, -1, 4, 4612);
        Eye(26, 14, 4600 - 34, 0, 5, 4612);
        Eye(-6, 2.5f, 4600 - 8, -20, 2, 4596);
        Eye(8, 2.5f, 4600 - 4, 21, 2, 4600);
        foreach (Vector3 home in (Vector3[])Get("ApeBeastHomes"))
            Eye(home.x, 1.5f, 4600 + home.z + 5.5f, home.x, .8f, 4600 + home.z);
        Call("JumpToStory", 13);
        Play(420);
        Eye(1.5f, 2.6f, 4600 - 9, -4, 1.2f, 4597);
        Eye(-1.5f, 2.2f, 4600 - 8, 5, 1.2f, 4598);
        Call("JumpToRealm");
        Call("LeaveRealm");
        Stand(4, -8);
    }

    static void ShowEmbers()
    {
        Set("coat", true);
        Stand((float)Get("nx") + 4, (float)Get("nz") + 15);
        Set("yaw", 0f);
        Set("dir", 0f);
        Play(440);
        foreach (float jet in new[] { 0f, 1f })
        foreach (object cart in (Array)Get("elfCarts"))
        {
            Put(cfg, "emberJet", jet);
            var at = (Vector3)Of(cart, "at");
            float side = (int)Of(cart, "side");
            Eye(
                at.x - 4000 - 1.1f * side,
                at.y + 1.1f,
                at.z + 1.2f,
                at.x - 4000,
                at.y + .75f,
                at.z
            );
        }
        Set("coat", false);
    }
}
