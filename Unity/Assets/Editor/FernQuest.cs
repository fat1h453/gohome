using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Teil von FernGear: Bilder und Prüfungen der Diamantsuche (KI-PLAN2 bis 4 vom Commit bc7a83c): Drachensprung,
/// Kuppel, Elster, Apotheke, Magiestoß, Troll, Schild, Absturz ins Iglu, Werkstatt, Seegefecht.
/// Bilder: FernGear.Run mit FERN_ONLY=birds,apothecary,... Prüfungen: FernGear.CheckQuestAlone.
/// </summary>
public static partial class FernGear
{
    static readonly (string name, Action draw)[] QuestScenes =
    {
        ("birds", ShowBirds),
        ("apothecary", ShowApothecary),
        ("holster", ShowHolsters),
        ("offer", ShowOffer),
        ("lid", ShowLid),
        ("cell", ShowCell),
        ("shove", ShowShove),
        ("troll", ShowTroll),
        ("rush", ShowRush),
        ("shield", ShowShield),
        ("deflect", ShowDeflect),
        ("hurl", ShowHurl),
        ("wreck", ShowWreck),
        ("workshop", ShowWorkshop),
        ("brew", ShowBrew),
        ("diamond", ShowDiamond),
        ("gunners", ShowGunners),
        ("wave", ShowWave),
        ("rotor", ShowRotor),
        ("gate", ShowGate),
    };

    /// <summary>Bild mit der Kamera des Spiels.</summary>
    static void Own() => strip.Add(Pixels(CellWidth, CellHeight));

    static Vector3 Place(string property) => (Vector3)Property(property);

    static void EyeAt(Vector3 at, Vector3 from) =>
        Eye(at.x - 4000 + from.x, at.y + from.y, at.z + from.z, at.x - 4000, at.y, at.z);

    /// <summary>FernGear.Run blendet Pflanzen und Bauten für freie Sicht aus, hier gehören sie ins Bild.</summary>
    static void Overgrown()
    {
        Call("RebuildWorld", 42);
        Set("state", 1);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("fade", 0f);
    }

    static void LeaveQuest()
    {
        Call("ResetStory");
        if ((float)Get("x") > 2000)
            Call("LeaveRealm");
        Set("dragonAct", 0);
        Set("aim", false);
        Set("inuitJailed", false);
        Set("ufoKey", false);
        Set("ufoHome", false);
        Set("ufoInIgloo", false);
        Call("ResetTale");
        Stand(4, -8);
        Set("dir", 0f);
        Set("yaw", 0f);
    }

    static void ShowBirds()
    {
        Call("JumpToRealm");
        Call("WarpTo", 4000f, -8f, 0);
        Play(60);
        object pie = Person(5, 0) ?? Folk(5);
        Portrait(pie, 0, 2.2f);
        Portrait(pie, .8f, 1.5f);
        Portrait(pie, -2.4f, 2.2f);
        Portrait(Folk(3), 0, 2.4f);
        Portrait(Folk(3), .7f, 1.9f);
        Portrait(Folk(2), 0, 2.2f);
        Portrait(Folk(2), .7f, 1.8f);
        Portrait(Folk(2), -.7f, 1.8f);
        Eye(0, 2.6f, -7, 0, 1.6f, -15);
        LeaveQuest();
    }

    static object Folk(int kind)
    {
        foreach (object f in (IList)Get("knightFolk"))
            if ((int)Of(f, "kind") == kind)
                return f;
        return null;
    }

    static void ShowApothecary()
    {
        Call("WarpToStall");
        Play(120);
        Own();
        Vector3 can = Place("ReactorAt");
        EyeAt(can + Vector3.up * 1.1f, new Vector3(-1.5f, .6f, 3.4f));
        EyeAt(can + Vector3.up * 1.1f, new Vector3(1.8f, 1.2f, 2.4f));
        Eye(13, 1.9f, -4.2f, 13, 1.3f, -8);
        Eye(12, 1.6f, -5.4f, 13, 1.45f, -7.9f);
        Eye(8, 4, 1, 12, 1, -7);
        LeaveQuest();
    }

    static void ShowHolsters()
    {
        Call("JumpToPrison");
        Play(200);
        object torch = Person(1, 5) ?? Folk(1);
        foreach (object f in (IList)Get("knightFolk"))
            if ((int)Of(f, "kind") == 1 && (int)Of(f, "role") == (int)Get("RoleTorch"))
                torch = f;
        Portrait(torch, 0, 2.8f);
        Portrait(torch, 1.5f, 2.4f, 1.1f);
        Portrait(torch, -1.5f, 2.4f, 1.1f);
        Portrait(Folk(1), 0, 2.6f, 1.1f);
        Portrait(Folk(1), 1.4f, 2.2f, 1);
        LeaveQuest();
    }

    static void ShowOffer()
    {
        Call("JumpToRealm");
        Play(420);
        var bed = (Vector3)Get("dragonAt");
        Eye(bed.x - 4000 - 9, 3, bed.z + 9, bed.x - 4000, 2, bed.z);
        Call("WarpTo", bed.x - 6.5f, bed.z, 0);
        Set("yaw", 1.57f);
        Set("dir", 1.57f);
        Play(200);
        Eye(bed.x - 4000 - 9, 3, bed.z + 9, bed.x - 4000, 2, bed.z);
        Own();
        Set("jump", true);
        for (int i = 0; i < 4; i++)
        {
            Play(i == 0 ? 30 : 45);
            var d = (Vector3)Get("dragonAt");
            Eye(d.x - 4000 - 9, d.y + 2, d.z + 5, d.x - 4000, d.y, d.z);
        }
        Own();
        Play(200);
        Own();
        LeaveQuest();
    }

    static void ShowLid()
    {
        Call("JumpToStory", 17);
        Play(30);
        Vector3 pad = Place("BoardSpot");
        Set("ufoKey", false);
        Play(60);
        EyeAt(pad + Vector3.up * 1.6f, new Vector3(3, 2.5f, -6));
        Set("ufoKey", true);
        Call("WarpTo", pad.x, pad.z + 6, 0);
        Set("yaw", 3.14f);
        Set("dir", 3.14f);
        Play(40);
        EyeAt(pad + Vector3.up * 1.6f, new Vector3(3, 2.5f, -6));
        Play(80);
        EyeAt(pad + Vector3.up * 1.6f, new Vector3(3, 2.5f, -6));
        EyeAt(pad + Vector3.up * 1.6f, new Vector3(-9, 5, -12));
        Own();
        LeaveQuest();
    }

    static void ShowCell()
    {
        Call("JumpToPrison");
        Play(200);
        Vector3 cell = Place("CellAt");
        EyeAt(cell, new Vector3(1.2f, .3f, 2.6f));
        EyeAt(cell + Vector3.up * .3f, new Vector3(.4f, .2f, 1.5f));
        EyeAt(cell, new Vector3(3, 1.6f, 4));
        for (int i = 0; i < 4; i++)
        {
            Vector3 way = Quaternion.Euler(0, 90 * i + 45, 0) * Vector3.forward;
            EyeAt(cell + Vector3.down * .35f, way * 1.9f + Vector3.down * .1f);
        }
        Own();
        LeaveQuest();
    }

    static void ShowShove()
    {
        Call("JumpToPrison");
        Play(60);
        Vector3 cell = Place("CellAt");
        Call("WarpTo", cell.x + .3f, cell.z + 2, 0);
        Set("dir", 3.14f);
        Set("yaw", 3.14f);
        Call("StrikeCell");
        Play(9);
        EyeAt(cell, new Vector3(3, 1.2f, 4));
        Play(70);
        Eye(3, 2.6f, -5, -.5f, 1.4f, -14);
        for (int i = 0; i < 6; i++)
        {
            Play(i == 0 ? 60 : 22);
            if (i == 1)
                Eye(2, 3, 0, 0, 1, -10);
            else
                Own();
        }
        LeaveQuest();
    }

    static void ShowTroll()
    {
        Call("JumpToPrison"); // Burg nach dem UFO-Flug
        Set("dragonAct", 0);
        Play(120);
        Vector3 troll = (Vector3)Get("trollAt"),
            camp = Place("CampAt");
        Eye(-12, 2.6f, 42, -20.5f, 1.4f, 49);
        EyeAt(troll + Vector3.up * 1.4f, Toward(troll, camp) * 3.4f + Vector3.up * .5f);
        EyeAt(troll + Vector3.up * 2.2f, Toward(troll, camp) * 1.9f + Vector3.up * .1f);
        EyeAt(troll + Vector3.up * 1.4f, Quaternion.Euler(0, 80, 0) * Toward(troll, camp) * 3.4f);
        EyeAt(troll + Vector3.up * 1.4f, Quaternion.Euler(0, -80, 0) * Toward(troll, camp) * 3.4f);
        EyeAt(camp + Vector3.up * .9f, new Vector3(1.2f, .5f, -1.5f));
        Play(50);
        EyeAt(camp + Vector3.up * .9f, new Vector3(1.5f, .2f, -1.2f));
        LeaveQuest();
    }

    static Vector3 Toward(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        way.y = 0;
        return way.normalized;
    }

    static void ShowRush()
    {
        Call("JumpToRealm");
        Set("dragonAct", 0);
        Play(30);
        // Der Baum bei (-24, 40) steht zwischen Troll und Figur
        Call("WarpTo", 4000 - 25.5f, 36f, 0);
        Call("ChargeTroll");
        void Follow()
        {
            var at = (Vector3)Get("trollAt");
            EyeAt(at + Vector3.up * 1.6f, new Vector3(5, 1, -2.5f));
        }
        Play(70);
        Follow();
        for (int i = 0; i < 300 && (int)Get("trollAct") != 2; i++)
            Play(1);
        Play(30);
        Follow();
        for (int i = 0; i < 400 && (int)Get("trollAct") == 2; i++)
            Play(1);
        Debug.Log("FernQuest: nach dem Ansturm Zustand " + Get("trollAct"));
        Play(10);
        Follow();
        Play(60);
        Follow();
        Play(66);
        Follow();
        Play(40);
        Follow();
        Play(200);
        Follow();
        Play(30);
        Follow();
        LeaveQuest();
    }

    static void ShowShield()
    {
        Set("shieldOwned", true);
        Stand(4, -8);
        Set("yaw", 0f);
        Set("dir", 0f);
        Play(40);
        Vector3 me() => new Vector3((float)Get("x"), (float)Get("y") + 1.1f, (float)Get("z"));
        EyeAt(me(), new Vector3(-1.4f, .3f, 2));
        Hold("aim", true, 40);
        EyeAt(me(), new Vector3(-1.4f, .3f, 2));
        EyeAt(me(), new Vector3(-2.2f, .2f, .3f));
        Own();
        Set("magnetState", 1);
        Hold("aim", true, 4);
        EyeAt(me(), new Vector3(-.5f, .3f, 1.7f));
        Set("magnetState", 2);
        Set("craft", 1);
        Set("partsHave", 7);
        Hold("aim", true, 9);
        EyeAt(me(), new Vector3(-.5f, .3f, 1.7f));
        LeaveQuest();
    }

    /// <summary>Hält eine Eingabe über mehrere Schritte.</summary>
    static void Hold(string input, bool value, int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            Set(input, value);
            Play(1);
        }
    }

    static void PrepareDeflect()
    {
        Call("JumpBeforeKing");
        Hold("aim", true, 40);
        Call("StrikeFolk", Folk(3), new Vector3(4000, 1, -14));
    }

    static void ShowDeflect()
    {
        PrepareDeflect();
        for (int i = 0; i < 400 && (int)Get("story") != 22; i++)
            Hold("aim", true, 1);
        Debug.Log("FernQuest: Abprall, story " + Get("story"));
        Play(16);
        Own();
        Eye(3.4f, 2.4f, -6.5f, -1.2f, 1.2f, -13);
        Play(30);
        Portrait(Folk(5), 0, 2.6f, 1.1f);
        Play(60);
        Eye(3.4f, 2.4f, -6.5f, -1.2f, 1.2f, -13);
        Play(80);
        Own();
        LeaveQuest();
    }

    static void ShowHurl()
    {
        Overgrown();
        PrepareDeflect();
        for (int i = 0; i < 900 && (int)Get("story") != 23; i++)
            Hold("aim", true, 1);
        Play(100);
        Eye(3.4f, 2.4f, -6.5f, 0, 1.2f, -13);
        for (int i = 0; i < 9; i++)
        {
            Play(i < 5 ? 62 : 55);
            Own();
        }
        for (int i = 0; i < 900 && (int)Get("story") != 24; i++)
            Play(1);
        Debug.Log("FernQuest: Absturz, story " + Get("story"));
        for (int i = 0; i < 12; i++)
        {
            Play(55);
            Own();
        }
        LeaveQuest();
    }

    static void ShowWreck()
    {
        Overgrown();
        Set("ufoInIgloo", true);
        float a = (float)Property("IglooX"),
            c = (float)Property("IglooZ"),
            b = (float)Call("H", a, c);
        Stand(a + 4, c + 9);
        Set("biome", 3);
        Play(60);
        foreach (
            Vector3 from in new[]
            {
                new Vector3(4, 3, 12),
                new Vector3(12, 4, 2),
                new Vector3(-11, 5, 5),
                new Vector3(3, 6, -12),
                new Vector3(6, 3.4f, 15),
            }
        )
            Eye(a - 4000 + from.x, b + from.y, c + from.z, a - 4000, b + 2.2f, c);
        Eye(a - 4000 + 2.2f, b + 1.7f, c - 2.4f, a - 4000 - 1, b + 2.4f, c + 1.6f); // von innen
        LeaveQuest();
    }

    static void WorkshopEyes()
    {
        object e = Get("inventor");
        float x = (float)Of(e, "x"),
            y = (float)Of(e, "y"),
            z = (float)Of(e, "z"),
            way = (float)Of(e, "dir") + .35f;
        Eye(
            x - 4000 + 3.1f * Mathf.Sin(way),
            y + 1.7f,
            z + 3.1f * Mathf.Cos(way),
            x - 4000,
            y + 1.05f,
            z
        );
    }

    static void ShowWorkshop()
    {
        Overgrown();
        Call("TestCraft", 0, 0);
        for (int i = 0; i < 3; i++)
        {
            Play(i == 0 ? 60 : 130);
            WorkshopEyes();
        }
        Own();
        Play(260);
        Own();
        WorkshopEyes();
        Call("TestCraft", 1, 7);
        Play(200);
        WorkshopEyes();
        Play(480);
        WorkshopEyes();
        LeaveQuest();
    }

    static void ShowBrew()
    {
        Put(cfg, "brewTime", 9f);
        Call("TestCraft", 2, 15);
        for (int i = 0; i < 12; i++)
        {
            Play(i == 0 ? 60 : 64);
            WorkshopEyes();
            if (i > 8)
                Own();
        }
        Play(40);
        Own();
        Put(cfg, "brewTime", 15f);
        LeaveQuest();
    }

    static void ShowDiamond()
    {
        Call("TestCraft", 3, 0);
        Set("craftAct", 4);
        Set("craftTime", 0f);
        for (int i = 0; i < 6; i++)
        {
            Play(i == 0 ? 60 : 130);
            Own();
        }
        LeaveQuest();
    }

    static void ShowGunners()
    {
        Call("JumpToStory", 8);
        Play(460);
        Own();
        Eye(-3, 3.2f, 3200 - 12, 4, 1, 3203);
        Eye(2, 2.2f, 3200 - 5.5f, 4, 1, 3198);
        Eye(8, 3.5f, 3200 + 9, 13, .8f, 3202);
        Eye(9.5f, 2.2f, 3200 - 7.5f, 12.5f, .8f, 3197);
        Eye(-9, 9, 3200 - 14, 2, 3, 3203);
        Play(50);
        Eye(7, 5, 3200 - 16, 8, 1, 3202);
        LeaveQuest();
    }

    static void ShowWave()
    {
        Call("JumpToStory", 3);
        for (int i = 0; i < 6000 && (float)Get("duelTime") < 1.8f; i++)
            Play(1);
        for (int i = 0; i < 5; i++)
        {
            Play(24);
            if (i % 2 == 0)
                Own();
            var ice = (Vector3)Call("IceDragonAt");
            float d = (float)Get("dragonDir");
            Vector3 from = Quaternion.Euler(0, d * 57.3f, 0) * new Vector3(-5, 3.4f, 4);
            EyeAt(ice + Vector3.up * 2.4f, from);
        }
        LeaveQuest();
    }

    static void ShowRotor()
    {
        Set("boots", true);
        Call("JumpToStory", 4);
        for (int i = 0; i < 2000 && (int)Get("story") != 5; i++)
            Play(1);
        Set("throttle", 1f);
        Play(160);
        Own();
        float d = (float)Get("dir");
        var me = new Vector3((float)Get("x"), (float)Get("y") + .5f, (float)Get("z"));
        EyeAt(me, Quaternion.Euler(0, d * 57.3f, 0) * new Vector3(1.6f, .4f, -1.8f));
        EyeAt(me, Quaternion.Euler(0, d * 57.3f, 0) * new Vector3(-1.7f, .2f, -.4f));
        Set("throttle", 0f);
        LeaveQuest();
    }

    static void ShowGate()
    {
        Call("JumpToStory", 17);
        Play(900);
        Call("WarpTo", 4000f, 4600f + 11, 0);
        Set("yaw", 3.14f);
        Set("dir", 3.14f);
        Play(100);
        Own();
        Eye(0, 3, 4600 - 3, 0, 1.6f, 4610);
        Eye(-7, 3, 4600 + 2, 0, 1, 4606);
        LeaveQuest();
    }
}
