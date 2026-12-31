using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zu Eisbanane, Antenne, Erddrache, Ritter-Universum und Elfen. Zweiter Teil von FernGear.
/// Einzeln: -executeMethod FernGear.CheckSagaAlone. Bilder: FernGear.Run mit FERN_ONLY=fusion,gift,dragon,flight,castle,hall,folk,elves,icearms,antenna,save,swap,winter
/// </summary>
public static partial class FernGear
{
    const int Gorilla = 6,
        Yeti = 33,
        Squid = 34;

    public static void CheckSagaAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            CheckSaga(FernCheck.NewWorld, (good, message) =>
            {
                if (good)
                    return;
                wrong++;
                Debug.Log("FernSaga: FEHLER " + message);
            });
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernSaga: alles in Ordnung" : $"FernSaga: {wrong} Fehler");
    }

    public static void CheckSaga(Func<int, Fernlicht> world, Action<bool, string> expect)
    {
        foreach (int seed in new[] { 42, 12345 })
        {
            game = world(seed);
            cfg = Get("cfg");
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            CheckFusion(expect);
            CheckBanana(expect);
            CheckAntennaAndDragon(expect, seed);
            CheckElves(expect);
            CheckFriends(expect);
            CheckJourney(expect);
            if (seed == 42)
            {
                CheckActs(expect);
                CheckTale(expect);
                CheckQuest(expect);
            }
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
    }

    /// <summary>Simulation ohne Bilder, wahlweise mit Eingabe nach vorne. Endet früher, sobald done gilt.</summary>
    static bool Until(float seconds, Func<bool> done, float forward = 0)
    {
        for (int i = 0; i < seconds * 90; i++)
        {
            Set("life", 100f);
            Set("invul", 9f);
            Call(
                "InputFrame",
                0f,
                forward,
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
            if (done())
                return true;
        }
        return false;
    }

    // Nur die letzte Niederlage zählt, wie im Kampf mit laufendem Todesablauf
    /// <summary>Erstes Tier dieser Art. Der Entwickler-Affe arbeitet im Frieden am Wrack und zählt dann nicht.</summary>
    static object Beast(int kind)
    {
        foreach (object e in (IList)Get("creatures"))
            if ((int)Of(e, "kind") == kind && !(bool)Call("Crafting", e))
                return e;
        return null;
    }

    static void Beat(int kind)
    {
        object e = Beast(kind);
        Stand((float)Of(e, "x") + 3, (float)Of(e, "z"));
        Put(e, "health", 0f);
        Put(e, "death", 3.24f);
        Put(e, "looted", false);
        Until(.2f, () => false);
    }

    static float Far(object e) =>
        Vector2.Distance(
            new Vector2((float)Of(e, "x"), (float)Of(e, "z")),
            new Vector2((float)Get("x"), (float)Get("z"))
        );

    /// <summary>Kombinieren: Der Greifhaken gilt sofort, die Vorführung endet von selbst und stört nichts.</summary>
    static void CheckFusion(Action<bool, string> expect)
    {
        Set("stinger", true);
        Call("Assemble");
        expect((bool)Property("HasGrapple"), "der Greifhaken fehlt nach dem Zusammenbau");
        expect((string)Get("fuseItem") == "grapple", "das Kombinieren zeigt nichts");
        float seconds = (float)Of(cfg, "fuseTime") + (float)Of(cfg, "fuseEndTime"),
            spin = (float)Of(cfg, "fuseTime"),
            last = 0,
            slow = 0,
            quick = 0;
        for (float t = 0; t < 1; t += .1f)
        {
            float turn = (float)Call("FuseTurn", t),
                step = turn - last;
            expect(step >= 0, "die Gegenstände drehen sich zurück");
            if (t > .35f && t < .45f)
                slow = step;
            if (t > .75f && t < .85f)
                quick = step;
            last = turn;
        }
        expect(quick > slow * 3, "die Drehung wird nicht schneller");
        expect(!Until(seconds - .3f, () => Get("fuseItem") == null), "die Vorführung ist zu kurz");
        expect(Until(.6f, () => Get("fuseItem") == null), "die Vorführung endet nicht");
        expect((bool)Call("Stowing", "grapple"), "der Greifhaken fliegt nicht zum Rucksack");
        expect(Until(4, () => !(bool)Call("Fusing", "grapple")), "der Greifhaken kommt nicht an");
        // Ohne Vorführung ist alles sofort fertig
        Put(cfg, "fuseTime", 0f);
        Call("Assemble");
        expect(Get("fuseItem") == null, "fuseTime 0 schaltet die Vorführung nicht ab");
        Put(cfg, "fuseTime", spin);
        Set("ropes", 0);
        Set("stinger", false);
        Set("stage", 0);
    }

    /// <summary>Bilder der Vorführung von den einzelnen Teilen bis zum Greifhaken, bei Tag und in der Nacht.</summary>
    static void ShowFusion()
    {
        Stand(4, -8);
        Set("yaw", .5f);
        Set("dir", .5f);
        Play(20);
        for (int night = 0; night < 2; night++)
        {
            Set("daylight", night == 0 ? 1f : 0f);
            Set("dayMode", night + 1);
            Call("StartFusion", "rope", "sting", "grapple", null);
            float[] times = { .1f, .22f, .36f, .46f, .54f, .62f, .7f, .78f, .81f, .84f, .9f, .98f };
            foreach (float time in times)
            {
                while (Get("fuseItem") != null && (float)Get("fuseTime") < time)
                    Play(1);
                strip.Add(Pixels(CellWidth, CellHeight));
            }
            Play(140);
        }
        Set("daylight", 1f);
        Set("dayMode", 1);
    }

    /// <summary>Der Königstintenfisch kniet, übergibt die Eisbanane und bohrt sich ein.</summary>
    static void ShowGift()
    {
        for (int night = 0; night < 2; night++)
        {
            Set("bananaOwned", false);
            Set("daylight", night == 0 ? 1f : 0f);
            Set("dayMode", night + 1);
            object squid = Beast(Squid);
            Put(squid, "health", 0f);
            Put(squid, "respawn", 60f);
            Put(squid, "looted", true);
            Put(squid, "death", 3.24f);
            Put(Of(squid, "night"), "shown", 1f);
            Stand((float)Of(squid, "x") + 7, (float)Of(squid, "z") + 2);
            Look(squid);
            Call("DropBanana", squid);
            Play(6);
            foreach (int wait in new[] { 20, 40, 60, 60 })
            {
                Beside(squid, .5f, 4.2f, 1.7f, .9f);
                Play(wait);
            }
            Beside(squid, .1f, 2.9f, 1.5f, .8f);
            Beside(squid, 1.2f, 2.9f, 1.4f, .8f);
            Stand((float)Of(squid, "x") + 2.4f, (float)Of(squid, "z") + .8f);
            Look(squid);
            Set("dir", Get("yaw"));
            foreach (int wait in new[] { 12, 24, 40, 60, 60, 80 })
            {
                Play(wait);
                Beside(squid, .9f, 5, 2, .9f);
            }
        }
        Set("daylight", 1f);
        Set("dayMode", 1);
    }

    static void CheckBanana(Action<bool, string> expect)
    {
        Beat(Squid);
        expect((bool)Get("bananaDropped"), "der Königstintenfisch verliert keine Eisbanane");
        object squid = Beast(Squid);
        // Aus der Ferne wartet er kniend, ohne sich einzugraben oder wiederzukommen
        Stand((float)Of(squid, "x") + 9, (float)Of(squid, "z"));
        var place = new Vector2((float)Of(squid, "x"), (float)Of(squid, "z"));
        Until(60, () => false);
        expect((bool)Get("bananaDropped"), "die Eisbanane verschwindet, bevor jemand sie nimmt");
        expect((float)Call("KneelOf", squid) > .99f, "der Königstintenfisch kniet nicht");
        expect((float)Call("OfferOf", squid) > .99f, "er streckt die Eisbanane nicht aus");
        expect((float)Call("BurrowOf", squid) <= 0, "er gräbt sich vor der Übergabe ein");
        expect(
            (new Vector2((float)Of(squid, "x"), (float)Of(squid, "z")) - place).magnitude < .01f,
            "er läuft mit der Eisbanane weg"
        );
        // Speichern und Laden: Er kniet danach wieder
        Call("StoreMoment");
        Call("EndGift");
        Put(squid, "death", 0f);
        Call("RestoreMoment");
        expect(
            Get("bananaGiver") == squid,
            "nach dem Laden kniet der Königstintenfisch nicht mehr"
        );
        Until(2, () => false);
        var at = (Vector3)Get("bananaDrop");
        Stand(at.x, at.z);
        expect(Until(3, () => (bool)Get("bananaOwned")), "die Eisbanane lässt sich nicht aufheben");
        expect(Until(3, () => (float)Call("BurrowOf", squid) > .1f), "er bohrt sich nicht ein");
        float rest = (float)Of(squid, "respawn"),
            wish = (float)Of(cfg, "respawnTime");
        expect(rest > wish - 4 && rest <= wish + .1f, $"Wiederkehr in {rest:0} statt {wish:0} s");
        Set("dayMode", 2);
        Set("daylight", 0f);
        expect(!Until(5, () => (float)Of(squid, "health") > 0), "er ist zu früh wieder da");
        Put(squid, "respawn", .5f);
        expect(
            Until(4, () => (float)Of(squid, "health") > 0 && (bool)Of(Of(squid, "night"), "here")),
            "er kommt nach der Wartezeit nicht wieder"
        );
        expect((float)Call("BurrowOf", squid) > .3f, "er bohrt sich nicht nach oben");
        Set("dayMode", 1);
        Set("daylight", 1f);
        object ape = Beast(Gorilla),
            yeti = Beast(Yeti);
        // Vor der Rettung nimmt er sie nicht
        Set("ending", 3);
        Call("RestGorilla");
        // Ohne Eisarme verliert er gegen den Jeti und taucht am Bananenbaum auf
        Debug.Log(
            $"FernSaga: Jeti {Of(yeti, "health")}/{Of(yeti, "life")}, Gorilla {Of(ape, "health")}/{Of(ape, "life")}"
        );
        Put(yeti, "health", 40f);
        float life = 40;
        for (int i = 0; i < 12 && (float)Of(ape, "health") > 0; i++)
            Call("ApeHits", ape, yeti, 0f, -1f);
        expect((float)Of(ape, "health") <= 0, "der Gorilla hält dem Jeti ohne Eisarme stand");
        expect(
            (float)Of(yeti, "health") >= life - .01f,
            "der Gorilla verletzt den Jeti ohne Eisarme"
        );
        Stand((float)Get("apeX") + 12, (float)Get("apeZ") + 6);
        Set("bananaOwned", false);
        expect(
            Until(150, () => (float)Of(ape, "health") > 0),
            "der besiegte Gorilla kommt nicht wieder"
        );
        float home = Vector2.Distance(
            new Vector2((float)Of(ape, "x"), (float)Of(ape, "z")),
            new Vector2((float)Get("apeX"), (float)Get("apeZ"))
        );
        expect(home < 5, $"der Gorilla taucht {home:0} m neben seinem Bananenbaum auf");
        Set("bananaOwned", true);
        Until(6, () => false);
        Stand((float)Of(ape, "x") + 2.4f, (float)Of(ape, "z"));
        expect(Until(12, () => (bool)Get("apeIce")), "der Gorilla isst die Eisbanane nicht");
        expect(!(bool)Get("bananaOwned"), "die Eisbanane hängt nach dem Essen noch am Rucksack");
        Until(3, () => false);
        expect((float)Property("ApeSize") > 1.05f, "der Gorilla wächst nicht");
        for (int i = 0; i < 60 && (float)Of(yeti, "health") > 0; i++)
            Call("ApeHits", ape, yeti, 0f, -1f);
        expect((float)Of(yeti, "health") <= 0, "auch mit Eisarmen besiegt er den Jeti nicht");
    }

    static void CheckAntennaAndDragon(Action<bool, string> expect, int seed)
    {
        Beat(Yeti);
        expect((bool)Get("antennaDropped"), "der Jeti verliert keine Antenne");
        var at = (Vector3)Get("antennaDrop");
        Until(1.5f, () => false);
        Stand(at.x, at.z);
        expect(Until(3, () => (bool)Get("antennaOwned")), "die Antenne lässt sich nicht aufheben");
        Set("apeFollows", false);
        Stand(4, -8);
        Until(3, () => false);
        float wait = (float)Get("dragonWait");
        expect(
            wait > 60 && wait < 60 * 7.01f,
            $"der Drache kommt nach {wait:0} s statt nach 2 bis 7 Minuten"
        );
        Set("dragonWait", 0f);
        expect(Until(12, () => (int)Get("dragonAct") == 3), "der Drache greift die Figur nicht");
        // Flug: hoch und über alle Biome
        var seen = new System.Collections.Generic.HashSet<int>();
        float top = 0,
            fastest = 0,
            spent = 0;
        var last = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        bool there = Until(120, () =>
        {
            var now = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
            spent += Step;
            if ((bool)Property("InRealm"))
                return true;
            fastest = Mathf.Max(fastest, (now - last).magnitude);
            last = now;
            top = Mathf.Max(top, now.y);
            if (now.y > 40)
                seen.Add((int)Call("Zone", now.x, now.z));
            return false;
        });
        expect(there, "der Drache erreicht das Ritter-Universum nicht");
        expect(seen.Count == 5, $"der Flug führt nur über {seen.Count} Biome");
        expect(top > 50 && fastest < .6f, $"Flughöhe {top:0} m, größter Sprung {fastest:0.00} m");
        bool landed = Until(60, () => (int)Get("dragonAct") == 6);
        expect(landed && (bool)Get("grounded"), "keine Landung vor der Burg");
        Debug.Log($"FernSaga: Seed {seed}, Flug {spent:0} s, höchster Punkt {top:0} m");
        // Zu Fuß über die Brücke durchs Tor in die Halle bis vor den Thron
        Until(4, () => false);
        float centre = (float)Get("x");
        foreach (float goal in new[] { 30f, 18f, 4f, -2.5f, -11f })
        {
            bool Arrived()
            {
                Set("yaw", Mathf.Atan2(centre - (float)Get("x"), goal - (float)Get("z")));
                return Mathf.Abs((float)Get("z") - goal) < .3f;
            }
            Arrived();
            expect(
                Until(25, Arrived, 1),
                $"zu Fuß geht es bei z = {(float)Get("z"):0.0} statt {goal:0} nicht weiter"
            );
        }
        expect((float)Get("y") > .15f, "der Hallenboden trägt die Figur nicht");
        // Mauer, Graben und Inselrand halten
        foreach (float heading in new[] { .8f, 2.2f, 4.1f, 5.4f })
        {
            Set("x", centre + 27 * Mathf.Sin(heading));
            Set("z", 27 * Mathf.Cos(heading));
            Set("y", 0f);
            Set("yaw", heading);
            Until(12, () => false, 1);
            float far = new Vector2((float)Get("x") - centre, (float)Get("z")).magnitude;
            expect(far < 30.5f, $"die Figur läuft durch den Graben bis {far:0} m");
            Set("x", centre + 45 * Mathf.Sin(heading));
            Set("z", 45 * Mathf.Cos(heading));
            Until(12, () => false, 1);
            far = new Vector2((float)Get("x") - centre, (float)Get("z")).magnitude;
            expect(far < 61, $"die Figur fällt bei {far:0} m von der Insel");
        }
        // Mit einem Sprung auf seinen Rücken zurück
        var bed = (Vector3)Get("dragonAt");
        Set("x", bed.x);
        Set("z", bed.z + 5);
        Set("y", 0f);
        Until(3, () => false);
        expect((float)Get("dragonOffer") >= 1, "der Drache bietet seinen Rücken nicht an");
        Set("jump", true);
        expect(Until(2, () => (bool)Get("dragonRidden")), "der Sprung auf den Drachen misslingt");
        expect(Until(120, () => !(bool)Property("InRealm")), "der Drache fliegt nicht zurück");
        expect(
            Until(60, () => (int)Get("dragonAct") == 5 && (bool)Get("grounded")),
            "keine Landung zu Hause"
        );
        object wreck = Get("terminal");
        expect(Far(wreck) < 8, $"Landung {Far(wreck):0} m neben dem Terminal");
        expect(Until(12, () => (int)Get("dragonAct") == 0), "der Drache fliegt nicht weg");
        Until(3, () => false);
        expect((float)Get("dragonWait") < 0, "nach dem ersten Besuch kommt er ungefragt wieder");
    }

    static void CheckElves(Action<bool, string> expect)
    {
        Set("coat", true);
        Stand((float)Get("nx"), (float)Get("nz") + 14);
        var carts = (Array)Get("elfCarts");
        expect(Until(1, () => (bool)Get("elvesOut")), "die Elfen kommen nicht");
        Until(9, () => false);
        foreach (object cart in carts)
        {
            var at = (Vector3)Of(cart, "at");
            float far = Vector2.Distance(
                new Vector2(at.x, at.z),
                new Vector2((float)Get("x"), (float)Get("z"))
            );
            expect(far < 3, $"ein Kamin fliegt {far:0.0} m entfernt");
            // Das linke Paar links, das rechte rechts, beide hinter der Figur und in der Luft
            float heading = (float)Get("dir"),
                a = at.x - (float)Get("x"),
                c = at.z - (float)Get("z"),
                right = a * Mathf.Cos(heading) - c * Mathf.Sin(heading),
                front = a * Mathf.Sin(heading) + c * Mathf.Cos(heading);
            expect(
                right * (int)Of(cart, "side") > 1,
                $"ein Kamin ist auf der falschen Seite: {right:0.0} m"
            );
            expect(front < -.8f, $"ein Kamin fliegt nicht hinterher: {front:0.0} m");
            float high = at.y - (float)Call("H", at.x, at.z);
            expect(high > .5f, $"die Elfen fliegen nur {high:0.0} m hoch");
        }
        expect((float)Get("elfWarmth") > .8f, "der Feuerelefant wärmt nicht");
        Set("coat", false);
        expect(Until(1, () => !(bool)Get("elvesOut")), "die Elfen bleiben ohne Winterkleidung");
        Set("coat", true);
        Until(1, () => false);
        Stand(4, -8);
        expect(Until(1, () => !(bool)Get("elvesOut")), "die Elfen folgen aus dem Winterbiom");
    }

    // ---------------------------------------------------------------- Bilder

    static void ShowDragon()
    {
        Stand(4, -8);
        Set("antennaOwned", true);
        Play(20);
        Snap(2.6f, .1f, 2.6f);
        Call("CallDragon");
        Play(330);
        Snap(0, .1f, 9);
        Play(120);
        Snap(.9f, .05f, 11);
        for (int i = 0; i < 4; i++)
        {
            Play(28);
            Snap(i % 2 == 0 ? .9f : 2.3f, .12f, 10);
        }
        Play(90);
        Snap(2.6f, .1f, 5);
    }

    static void ShowFlight()
    {
        if (!(bool)Property("DragonBusy"))
        {
            Stand(4, -8);
            Play(10);
            Call("CallDragon");
            Play(560);
        }
        for (int i = 0; i < 7; i++)
        {
            Play(270);
            Snap(i % 3 == 2 ? .8f : 0, .5f, 13);
        }
        for (int i = 0; i < 4000 && !(bool)Property("InRealm"); i += 60)
        {
            if ((float)Property("PathLength") - (float)Get("dragonWay") < 70)
                break;
            Play(60);
        }
        Snap(0, .15f, 13);
        while (!(bool)Property("InRealm"))
            Play(6);
        Play(60);
        Snap(0, .3f, 13);
        for (int i = 0; i < 6; i++)
        {
            Play(240);
            Snap(0, .3f, 13);
        }
        Play(700);
        Snap(-1.2f, .12f, 7);
    }

    static void InCastle(float a, float c, float heading)
    {
        if (!(bool)Property("InRealm"))
            Call("JumpToRealm");
        Set("x", 4000 + a);
        Set("z", c);
        Set("y", Call("H", 4000 + a, c));
        Set("camY", Get("y"));
        Set("yaw", heading);
        Set("dir", heading);
        Set("u", 0f);
        Set("w", 0f);
    }

    static void ShowCastle()
    {
        Set("arrivedInRealm", false);
        InCastle(0, 47, 3.14f);
        Play(300);
        Snap(0, .12f, 6);
        Snap(1.2f, .12f, 6);
        InCastle(7, 50, 1.9f);
        Play(20);
        Snap(0, .08f, 5);
        InCastle(0, 30, 3.14f);
        Play(20);
        Snap(0, .1f, 5);
        Eye(46, 40, 74, 0, 2, 0);
        InCastle(0, 13, 3.14f);
        Play(20);
        Snap(0, .1f, 5);
        Snap(1.3f, .1f, 5);
        Snap(-1.3f, .1f, 5);
        Set("dayMode", 2);
        Set("daylight", 0f);
        InCastle(0, 30, 3.14f);
        Play(20);
        Snap(0, .1f, 5);
        Set("dayMode", 1);
        Set("daylight", 1f);
    }

    static void ShowHall()
    {
        InCastle(0, -4, 3.14f);
        Play(60);
        Snap(0, .1f, 4);
        InCastle(0, -11.4f, 3.14f);
        Play(140);
        Snap(0, .02f, 2.6f);
        Snap(.6f, .05f, 3.4f);
        foreach (object f in (IList)Get("knightFolk"))
            Put(f, "wait", 0f);
        Play(500);
        InCastle(0, 2, 3.14f);
        Play(30);
        Snap(0, .05f, 3.2f);
        Play(200);
        Snap(0, .05f, 3);
    }

    /// <summary>Bild aus freier Sicht, Orte relativ zur Mitte der Burg.</summary>
    static void Eye(float a, float b, float c, float toA, float toB, float toC)
    {
        Put(
            typeof(Fernlicht),
            "cameraProbe",
            new[] { new Vector3(4000 + a, b, c), new Vector3(4000 + toA, toB, toC) },
            true
        );
        strip.Add(Pixels(CellWidth, CellHeight));
        Put(typeof(Fernlicht), "cameraProbe", null, true);
    }

    static void Put(Type type, string name, object value, bool shared) =>
        Field(type, name).SetValue(null, value);

    static object Person(int kind, int role)
    {
        foreach (object f in (IList)Get("knightFolk"))
            if ((int)Of(f, "kind") == kind && (int)Of(f, "role") == role)
                return f;
        return null;
    }

    /// <summary>Nahaufnahme eines Bewohners. turn = 0 zeigt ihn von vorne.</summary>
    static void Portrait(object f, float turn, float far, float high = 1.5f)
    {
        var at = (Vector3)Of(f, "at");
        float a = (float)Of(f, "dir") + turn;
        Eye(
            at.x - 4000 + far * Mathf.Sin(a),
            at.y + high,
            at.z + far * Mathf.Cos(a),
            at.x - 4000,
            at.y + .95f,
            at.z
        );
    }

    static void ShowFolk()
    {
        InCastle(3, 24, 3.14f);
        Play(200);
        for (int i = 0; i < 6; i++)
        {
            Play(14);
            Eye(-6.6f, 1.7f, 6.5f, -10.5f, 1, 6.5f);
        }
        for (int i = 0; i < 6; i++)
        {
            Play(i == 0 ? 60 : 130);
            Portrait(Person(1, 2), .7f, 2.8f);
        }
        object walker = Person(0, 0);
        for (int i = 0; i < 3; i++)
        {
            Play(15);
            Portrait(walker, 1.2f, 3);
        }
        Portrait(Person(1, 0), .5f, 3);
        Portrait(Person(2, 0), .4f, 2.4f);
        Portrait(Person(2, 0), 2.6f, 2.4f);
        Portrait(Person(3, 4), .5f, 2.8f, 1.8f);
        Portrait(Person(4, 4), -.4f, 3, 1.8f);
        foreach (object f in (IList)Get("knightFolk"))
            Put(f, "wait", 0f);
        Play(620);
        Portrait(Person(3, 4), .5f, 2.8f);
        Portrait(Person(4, 4), -.4f, 3);
        Portrait(Person(3, 4), 2.6f, 2.8f);
        Portrait(Person(4, 4), 2.9f, 3.4f);
    }

    static void ShowElves()
    {
        Set("coat", true);
        Stand((float)Get("nx") + 4, (float)Get("nz") + 15);
        Set("yaw", 0f);
        Set("dir", 0f);
        Play(20);
        Snap(3.14f, .2f, 8);
        Play(420);
        Snap(0, .2f, 5);
        Snap(3.14f, .1f, 4);
        Snap(1.57f, .1f, 4);
        Snap(-2.4f, .15f, 3);
        foreach (object cart in (Array)Get("elfCarts"))
        {
            var at = (Vector3)Of(cart, "at");
            float a = (float)Of(cart, "dir") + .35f;
            Eye(
                at.x - 4000 + 1.9f * Mathf.Sin(a),
                at.y + 1.1f,
                at.z + 1.9f * Mathf.Cos(a),
                at.x - 4000,
                at.y + .65f,
                at.z
            );
        }
        for (int i = 0; i < 90; i++)
        {
            Call("InputFrame", 0f, 1f, 0f, 0f, false, false, false, false, false, false, false);
            Play(1);
        }
        Snap(2.5f, .15f, 5);
        Set("dayMode", 2);
        Set("daylight", 0f);
        Play(60);
        Snap(2.5f, .15f, 5);
        Snap(0, .2f, 5);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("coat", false);
    }

    static void ShowIceArms()
    {
        object ape = Beast(Gorilla);
        Set("ending", 3);
        Call("RestGorilla");
        Set("bananaOwned", true);
        Stand((float)Get("apeX") + 13, (float)Get("apeZ") + 8);
        Set("yaw", .4f);
        Set("dir", .4f);
        Play(20);
        Snap(.4f, .1f, 2.2f);
        Stand((float)Of(ape, "x") + 2.6f, (float)Of(ape, "z") + 1);
        Look(ape);
        Set("dir", Get("yaw"));
        foreach (int wait in new[] { 40, 45, 60, 130, 60, 60, 120 })
        {
            Play(wait);
            Snap(.9f, .08f, 4.2f);
        }
        void Front(float turn)
        {
            float a = (float)Of(ape, "dir") + turn,
                b = (float)Of(ape, "x"),
                c = (float)Of(ape, "z"),
                floor = (float)Of(ape, "y");
            Eye(
                b - 4000 + 5 * Mathf.Sin(a),
                floor + 1.7f,
                c + 5 * Mathf.Cos(a),
                b - 4000,
                floor + 1.2f,
                c
            );
        }
        Stand((float)Of(ape, "x") + 8, (float)Of(ape, "z"));
        Play(30);
        Front(.3f);
        Front(1.2f);
        Put(ape, "wind", .2f);
        Play(6);
        Snap(.9f, .08f, 4.2f);
    }

    static void ShowAntenna()
    {
        Stand(4, -8);
        Set("antennaOwned", false);
        Play(12);
        Snap(.3f, .05f, 1.6f);
        Set("antennaOwned", true);
        for (int i = 0; i < 4; i++)
        {
            Play(11);
            Snap(.3f, .05f, 1.6f);
        }
        Set("beaconSky", 0f);
        foreach (int wait in new[] { 60, 80, 90, 110 })
        {
            Play(wait);
            Eye(-4000 + 4, 3, -44, -4000 + 4, 24, -8);
        }
        Set("daylight", 0f);
        Set("dayMode", 2);
        Play(30);
        Snap(0, .1f, 4);
        Set("dayMode", 1);
        Set("daylight", 1f);
    }

    /// <summary>Kamera seitlich vom Tier, turn zählt ab seiner Blickrichtung.</summary>
    static void Beside(object e, float turn, float far, float high, float middle)
    {
        float a = (float)Of(e, "dir") + turn,
            x = (float)Of(e, "x"),
            y = (float)Of(e, "y"),
            z = (float)Of(e, "z");
        Eye(
            x - 4000 + far * Mathf.Sin(a),
            y + high,
            z + far * Mathf.Cos(a),
            x - 4000,
            y + middle,
            z
        );
    }

    /// <summary>Nachttiere, Affe an der Liane, schlafende Tiere und der Wechsel zwischen Fäusten und Handschuh.</summary>
    static void ShowBeasts()
    {
        foreach (int kind in new[] { 31, 32 }) // Eule, Schnecke
        {
            Set("dayMode", 2);
            Set("daylight", 0f);
            Play(4);
            object e = Beast(kind);
            Stand((float)Of(e, "ox") + 5, (float)Of(e, "oz"));
            Play(120);
            for (int i = 0; i < 6; i++)
            {
                Beside(
                    e,
                    i < 3 ? 1.2f : .3f,
                    kind == 31 ? 4.2f : 5,
                    kind == 31 ? 2.2f : 1.5f,
                    kind == 31 ? 2 : 1
                );
                Play(14);
            }
        }
        Set("dayMode", 1);
        Set("daylight", 1f);
        object monkey = Beast(8);
        Put(cfg, "monkeySwing", 1f);
        Put(cfg, "monkeyHang", .3f);
        Put(monkey, "playPause", 0f);
        Stand((float)Of(monkey, "ox") + 14, (float)Of(monkey, "oz"));
        Until(60, () => (int)Of(monkey, "play") == 5);
        for (int i = 0; i < 6; i++)
        {
            Beside(monkey, 1.57f, 3.2f, .4f, .4f);
            Play(10);
        }
        Set("ending", 3);
        Set("jungleScene", 0);
        Set("dayMode", 2);
        Set("daylight", 0f);
        Until(60, () => (float)Of(Of(monkey, "mood"), "sleep") > .9f);
        Play(200);
        Beside(monkey, 0, 2.2f, .2f, .6f);
        Beside(monkey, 1.57f, 2.2f, .2f, .6f);
        Beside(monkey, 3.1f, 2.6f, .3f, .7f);
        object lizard = Beast(7);
        Stand((float)Of(lizard, "x") + 4, (float)Of(lizard, "z"));
        Play(500);
        Beside(lizard, .6f, 2.6f, 1.2f, .5f);
        Beside(lizard, 2.6f, 2.6f, 1.2f, .5f);
        Beside(lizard, 1.6f, 3.6f, 1.6f, .7f);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("laser", true);
        Set("gloveOn", true);
        Stand(0, -14);
        Play(60);
        for (int turn = 0; turn < 2; turn++)
        {
            Call("WearGlove", turn == 1);
            for (int i = 0; i < 6; i++)
            {
                Play(15);
                Snap(2.7f, .1f, 2.4f);
            }
        }
    }

    /// <summary>Lichtfunken und Kreise, die der platzierte Respawnkanister in den Himmel schickt.</summary>
    static void ShowSignals()
    {
        Set("starOwned", true);
        Stand(0, -14);
        Play(30);
        Call("PlaceStar");
        for (int i = 0; i < 6; i++)
        {
            Play(150);
            float a = (float)Get("x"),
                b = (float)Get("y"),
                c = (float)Get("z");
            Eye(a - 4000, b + 1.7f, c - 16, a - 4000, b + (i % 2 == 0 ? 8 : 22), c + 8);
        }
    }

    static void ShowSaveButton()
    {
        Call("GoToTerminal");
        Play(30);
        Snap(0, .15f, 4);
        Snap(.8f, .2f, 4);
        Set("terminalSaved", 99f);
        for (int i = 0; i < 90 * 4 && (float)Get("terminalSaved") > 1; i++)
        {
            object key = Get("keyHull");
            Set(
                "yaw",
                Mathf.Atan2(
                    (float)Of(key, "x") - (float)Get("x"),
                    (float)Of(key, "z") - (float)Get("z")
                )
            );
            Call(
                "InputFrame",
                0f,
                Far(key) > .25f ? 1f : 0f,
                0f,
                0f,
                false,
                false,
                Far(key) < 1.6f,
                false,
                false,
                false,
                false
            );
            Play(1);
        }
        for (int i = 0; i < 10; i++)
        {
            Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
            Snap(.9f, .15f, 4.6f);
            object key = Get("keyHull");
            float a = (float)Of(Get("terminal"), "a");
            var spot = new Vector3((float)Of(key, "x"), (float)Of(key, "top"), (float)Of(key, "z"));
            Eye(
                spot.x - 4000 - 2.6f * Mathf.Sin(a + .5f),
                spot.y + .9f,
                spot.z - 2.6f * Mathf.Cos(a + .5f),
                spot.x - 4000,
                spot.y - .1f,
                spot.z
            );
            Play(i < 4 ? 12 : 28);
        }
    }

    static void ShowWinter()
    {
        for (int suit = 0; suit < 2; suit++)
        {
            Stand(4, -8);
            Set("coat", suit > 0);
            Set("yaw", 0f);
            Set("dir", 0f);
            Play(30);
            Snap(3.14f, .05f, 2.2f);
            Snap(2.3f, .05f, 2.2f);
            Snap(0, .05f, 2.2f);
            Snap(3.14f, .0f, .9f, -.35f);
        }
        Set("coat", false);
    }
}
