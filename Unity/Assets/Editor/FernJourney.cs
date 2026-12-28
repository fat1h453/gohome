using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zur Reise hinter der Holzburg (Scripts/Story). Vierter Teil von FernGear, läuft in CheckSaga
/// mit, allein: FernGear.CheckJourneyAlone. Bilder: FERN_ONLY=castleFight,royal,skyDuel,sinking
/// </summary>
public static partial class FernGear
{
    public static void CheckJourneyAlone()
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
            CheckJourney(
                (good, message) =>
                {
                    if (good)
                        return;
                    wrong++;
                    Debug.Log("FernJourney: FEHLER " + message);
                }
            );
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernJourney: alles in Ordnung" : $"FernJourney: {wrong} Fehler");
    }

    static void CheckJourney(Action<bool, string> expect)
    {
        CheckCastleRules(expect);
        CheckCounters(expect);
        CheckRoyalWrath(expect);
        CheckFlightToSea(expect);
        CheckPuffers(expect);
        CheckPirates(expect);
        CheckApes(expect);
        Call("JumpToRealm");
        Set("boots", false);
        Set("laser", false);
        Call("LeaveRealm");
        Stand(4, -8);
        Set("dragonAct", 0);
        Until(.2f, () => false);
        expect((int)Get("story") == 0, "die Reise endet nicht, wenn die Figur nach Hause kommt");
    }

    static void CheckCastleRules(Action<bool, string> expect)
    {
        Call("JumpToRealm");
        Set("boots", true);
        Set("laser", true);
        Set("gloveOn", true);
        Set("arrivedInRealm", false);
        InCastle(0, 47, 3.14f);
        Until(.3f, () => false);
        // Seit KI-PLAN 17 legt die Figur ihn schon beim Aufsetzen im Ritteruniversum ab
        expect(!(bool)Property("GloveWorn"), "der Handschuh bleibt nach der Ankunft an der Hand");
        expect(
            !(bool)Property("BootsLocked"),
            "die Sprungstiefel sind schon vor der Burg gesperrt"
        );
        InCastle(0, 10, 3.14f);
        Until(.3f, () => false);
        expect(!(bool)Property("GloveWorn"), "der Handschuh bleibt in der Burg an");
        Until(1, () => false);
        Call("WearGlove", true);
        expect(!(bool)Property("GloveWorn"), "der Handschuh lässt sich in der Burg anziehen");
        Set("boostWish", true);
        Until(.2f, () => false);
        expect(
            !(bool)Get("boosting") && (float)Get("boostSquash") <= 0,
            "die Sprungstiefel federn in der Burg"
        );
    }

    /// <summary>Jede Art antwortet genau einmal und mit ihrem eigenen Schaden.</summary>
    static void CheckCounters(Action<bool, string> expect)
    {
        string[] names = { "counterLizard", "counterBuffalo", "counterFox" };
        for (int kind = 0; kind < 3; kind++)
        {
            InCastle(0, 10, 3.14f);
            Until(4, () => false);
            object f = Person(kind, kind == 0 ? 3 : 0);
            var at = (Vector3)Of(f, "at");
            float dir = (float)Of(f, "dir");
            Set("x", at.x + 1.6f * Mathf.Sin(dir));
            Set("z", at.z + 1.6f * Mathf.Cos(dir));
            Set("yaw", dir + Mathf.PI);
            Set("attack", 0f);
            Set("delay", 0f);
            Set("life", 100f);
            Set("invul", 0f);
            Call("Combat");
            float least = 100,
                pushed = 0;
            int strikes = 0,
                before = 0;
            for (int i = 0; i < 90 * 9; i++)
            {
                Set("invul", Mathf.Min((float)Get("invul"), .6f));
                Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
                Call("Sim", Step);
                least = Mathf.Min(least, (float)Get("life"));
                pushed = Mathf.Max(pushed, new Vector2((float)Get("u"), (float)Get("w")).magnitude);
                int now = (int)Of(f, "counter");
                strikes += now == 3 && before != 3 ? 1 : 0;
                before = now;
            }
            float wanted = (float)Of(cfg, names[kind]) * (float)Of(cfg, "damage");
            expect(strikes == 1, $"Tierart {kind}: {strikes} Gegenangriffe statt einem");
            expect(
                Mathf.Abs(100 - least - wanted) < wanted * .35f,
                $"Tierart {kind}: {100 - least:0.0} Schaden statt {wanted:0.0}"
            );
            if (kind == 1)
                expect(pushed > 5, $"der Doppelschuss stößt nur mit {pushed:0.0} m/s zurück");
            Set("life", 100f);
        }
    }

    static void CheckRoyalWrath(Action<bool, string> expect)
    {
        Call("JumpToRealm");
        InCastle(0, -11.4f, 3.14f);
        Until(1, () => false);
        Call("TestCounter", 3);
        expect((int)Get("story") == 1, "der König reagiert nicht auf einen Angriff");
        expect(Until(8, () => (int)Get("story") == 2), "der König wirft die Figur nicht hoch");
        expect((int)Get("feathersLanded") == 14, "nicht alle Federn fesseln die Figur");
        float top = 0,
            fastest = 0,
            last = (float)Get("y");
        bool caught = Until(9, () =>
        {
            float now = (float)Get("y");
            top = Mathf.Max(top, now);
            fastest = Mathf.Max(fastest, Mathf.Abs(now - last));
            last = now;
            return (int)Get("story") == 3;
        });
        expect(caught, "der Drache schnappt die Figur nicht");
        expect(top > 40 && fastest < 1.2f, $"Wurf bis {top:0} m, größter Sprung {fastest:0.0} m");
    }

    static void CheckFlightToSea(Action<bool, string> expect)
    {
        int beats = 0,
            before = -1,
            roars = 0;
        float spent = 0;
        bool there = Until(120, () =>
        {
            spent += Step;
            int beat = (int)Get("duelBeat");
            beats += beat != before ? 1 : 0;
            before = beat;
            return (int)Get("story") == 4;
        });
        foreach (object s in (Array)Get("skyDrakes"))
            roars += (bool)Of(s, "roared") ? 1 : 0;
        expect(there, "der Flug erreicht den Wasserplaneten nicht");
        expect(roars == 5, $"nur {roars} von 5 Drachen begegnen der Figur");
        expect(beats >= 6, $"der Kampf hat nur {beats} Schlagwechsel");
        expect(Until(9, () => (int)Get("story") == 5), "die Figur beginnt nicht zu schwimmen");
        Debug.Log($"FernJourney: Flug zum Wasserplaneten {spent:0} s, {beats} Schlagwechsel");
        // Steuerung wie ein Boot: Gas, Ruder, Ausgleiten
        Set("boots", true);
        float z = (float)Get("z");
        Steer(0, 1, 4);
        float fast = (float)Get("boatSpeed");
        expect((float)Get("z") > z + 10, "die Figur kommt schwimmend nicht voran");
        expect((float)Get("y") > .5f && (float)Get("y") < 9, "die Figur schwimmt nicht im Wasser");
        expect((float)Get("springRate") > .5f, "die Federn drehen sich nicht");
        Steer(1, 1, .8f);
        expect((float)Get("dir") > .25f, "das Ruder dreht die Figur nicht");
        Steer(0, 0, 1);
        expect(
            (float)Get("boatSpeed") > 1 && (float)Get("boatSpeed") < fast,
            "die Figur gleitet ohne Gas nicht aus"
        );
    }

    /// <summary>Hält Ruder und Gas für einige Sekunden.</summary>
    static void Steer(float rudder, float gas, float seconds)
    {
        for (int i = 0; i < seconds * 90; i++)
        {
            Set("invul", 9f);
            Call(
                "InputFrame",
                rudder,
                gas,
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
    }

    /// <summary>Fährt die Rinnen ab. Nach drei Kugelfischen wird es schwarz, dann beginnt das Piratenschiff.</summary>
    static void CheckPuffers(Action<bool, string> expect)
    {
        Vector2[] route =
        {
            new Vector2(0, 36),
            new Vector2(25, 58),
            new Vector2(-2, 88),
            new Vector2(22, 114),
            new Vector2(10, 142),
            new Vector2(-17, 164),
            new Vector2(4, 196),
            new Vector2(4, 240),
        };
        for (int round = 0; round < 3; round++)
        {
            int next = 0;
            float spent = 0;
            expect((int)Get("seaRound") == round, $"Runde {round} beginnt nicht");
            while (spent < 90 && (int)Get("story") == 5)
            {
                float a = (float)Get("x") - 4000,
                    c = (float)Get("z") - 1700;
                if (next < route.Length - 1 && (route[next] - new Vector2(a, c)).magnitude < 5)
                    next++;
                float wanted = Mathf.Atan2(route[next].x - a, route[next].y - c),
                    off = Mathf.DeltaAngle((float)Get("dir") * 57.29578f, wanted * 57.29578f);
                Steer(Mathf.Clamp(off / 20, -1, 1), Mathf.Abs(off) > 50 ? .3f : 1, .1f);
                spent += .1f;
            }
            expect(
                (int)Get("story") == 6,
                $"Kugelfisch {round + 1} saugt die Figur nicht ein, sie steht bei {(float)Get("x") - 4000:0}, {(float)Get("z") - 1700:0}"
            );
            Debug.Log($"FernJourney: Kugelfisch {round + 1} nach {spent:0} s");
            Until(5, () => (int)Get("story") != 6);
        }
        expect(
            (float)Get("storyBlack") > .99f,
            "das Bild wird nach dem letzten Kugelfisch nicht schwarz"
        );
        expect(Until(5, () => (int)Get("story") == 8), "die Figur wacht nicht auf dem Schiff auf");
    }

    static void CheckPirates(Action<bool, string> expect)
    {
        expect(Until(9, () => (int)Get("story") == 9), "die Figur steht nicht auf");
        Set("laser", false);
        var crew = (Array)Get("crew");
        expect(crew.Length == 6, "die Mannschaft fehlt");
        // Nichts tun: Die Koalas müssen treffen, dürfen aber nicht von selbst verschwinden
        float least = 100;
        for (int i = 0; i < 90 * 8; i++)
        {
            Set("invul", Mathf.Min((float)Get("invul"), .3f));
            Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
            Call("Sim", Step);
            least = Mathf.Min(least, (float)Get("life"));
            if (least < 60)
                Set("life", 100f);
        }
        expect(least < 100, "die Koalas treffen nie");
        expect((int)Property("CrewLeft") == 6, "Koalas gehen ohne Treffer über Bord");
        expect(!(bool)Property("ShipBurns"), "das Schiff brennt zu früh");
        float spent = 0;
        while ((int)Property("CrewLeft") > 0 && spent < 120)
        {
            var me = new Vector3((float)Get("x") - 4000, 0, (float)Get("z") - 3200);
            object target = null;
            float best = 99;
            foreach (object k in crew)
            {
                float far = ((Vector3)Of(k, "at") - me).magnitude;
                if ((bool)Of(k, "over") || far > best)
                    continue;
                best = far;
                target = k;
            }
            Vector3 way = (Vector3)Of(target, "at") - me;
            Set("yaw", Mathf.Atan2(way.x, way.z));
            Set("life", 100f);
            Set("invul", 9f);
            bool hit = best < 2.2f && (float)Get("delay") <= 0;
            Call(
                "InputFrame",
                0f,
                best > 1.6f ? 1f : 0f,
                0f,
                0f,
                false,
                false,
                false,
                false,
                hit,
                hit,
                false
            );
            Call("Sim", Step);
            spent += Step;
        }
        expect((int)Property("CrewLeft") == 0, "die Fäuste schlagen nicht alle Koalas über Bord");
        Debug.Log($"FernJourney: Schiff geräumt nach {spent:0} s");
        expect(Until(2, () => (bool)Property("ShipBurns")), "das Schiff fängt kein Feuer");
        for (int i = 0; i < 90 * 14 && (int)Get("story") == 9; i++)
        {
            // Um den Mast herum zur rechten Reling
            Set("yaw", 1.57f + (Mathf.Abs((float)Get("z") - 3201.5f) < 1.2f ? .8f : 0));
            Set("invul", 9f);
            bool rail = (float)Get("x") > 4002.6f;
            Call(
                "InputFrame",
                0f,
                1f,
                0f,
                0f,
                false,
                false,
                rail && (bool)Get("grounded"),
                false,
                false,
                false,
                false
            );
            Call("Sim", Step);
        }
        expect((int)Get("story") == 10, "der Sprung zum UFO gelingt nicht");
        expect(Until(4, () => (int)Get("story") == 11), "die Figur landet nicht im Netz");
        expect(Until(8, () => (int)Get("story") == 12), "das UFO fliegt nicht los");
        float flash = 0;
        expect(Until(12, () =>
            {
                flash = Mathf.Max(flash, (float)Get("flashWhite"));
                return (int)Get("story") != 12;
            }), "das UFO kommt nicht an");
        expect(Mathf.Max(flash, (float)Get("flashWhite")) > .8f, "bei der Ankunft blitzt es nicht");
    }

    // ---------------------------------------------------------------- Bilder

    static void ShowCastleFight()
    {
        foreach (int kind in new[] { 0, 1, 2 })
        {
            Call("JumpToRealm");
            object f = Person(kind, kind == 0 ? 1 : 0);
            var at = (Vector3)Of(f, "at");
            float dir = (float)Of(f, "dir") + 1.2f;
            InCastle(
                at.x - 4000 + 1.8f * Mathf.Sin(dir),
                at.z + 1.8f * Mathf.Cos(dir),
                dir + 3.14f
            );
            Play(3);
            Portrait(f, .5f, 3.4f);
            Call("StrikeFolk", f, at + Vector3.up);
            for (int i = 0; i < 400 && (int)Of(f, "counter") != 3; i++)
                Play(1);
            foreach (
                int wait in kind == 0 ? new[] { 24, 20, 22, 18 }
                : kind == 1 ? new[] { 40, 11, 12, 20 }
                : new[] { 36, 16, 8, 50 }
            )
            {
                Play(wait);
                Portrait(f, 1.35f, 4.2f);
            }
        }
    }

    static void ShowRoyalWrath()
    {
        Call("JumpToRealm");
        InCastle(0, -11, 3.14f);
        Play(30);
        Call("TestCounter", 3);
        Play(100);
        Snap(.5f, .1f, 4);
        Play(25);
        Snap(.5f, .1f, 4);
        Play(80);
        Snap(.5f, .1f, 4);
        Snap(2.6f, .1f, 2.4f);
        Play(100);
        Snap(.5f, .1f, 4);
        Play(80);
        Snap(0, .2f, 7);
        Play(120);
        Snap(0, .2f, 9);
        Play(100);
        Snap(0, .1f, 9);
    }

    static void ShowSkyDuel()
    {
        if ((int)Get("story") != 3)
            Call("JumpToStory", 3);
        for (int i = 0; i < 24 && (int)Get("story") == 3; i++)
        {
            Play(135);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
    }

    static void ShowSinking()
    {
        if ((int)Get("story") < 4)
            Call("JumpToStory", 4);
        for (int i = 0; i < 5; i++)
        {
            Play(100);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
        for (int i = 0; i < 3; i++)
        {
            Set("yaw", 0f);
            Until(4, () => false, 1);
            Play(20);
            Snap(i * .9f, .1f, 4);
        }
    }

    static void ShowReef()
    {
        Set("boots", true);
        if ((int)Get("story") != 5)
        {
            Call("JumpToStory", 4);
            Set("storyTime", 7.3f);
            Until(.3f, () => false);
        }
        foreach (
            Vector4 v in new[]
            {
                new Vector4(0, 12, 0, 0),
                new Vector4(0, 36, 0, .7f),
                new Vector4(24, 60, -.8f, -.5f),
                new Vector4(-2, 88, 0, 0),
                new Vector4(-33, 101, -.4f, 0),
                new Vector4(10, 140, 0, 2.6f),
                new Vector4(4, 192, 0, 0),
            }
        )
        {
            Set("x", 4000 + v.x);
            Set("z", 1700 + v.y);
            Set("dir", v.z);
            Set("yaw", v.z);
            Set("boatSpeed", 6f);
            Steer(0, 1, .4f);
            Play(3);
            Snap(v.w, .1f, v.w == 0 ? 6 : 3.4f);
        }
        Steer(0, 1, 1.4f);
        for (int i = 0; i < 7; i++)
        {
            Play(38);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
    }

    /// <summary>Läuft mit den Tasten zu einem Punkt (a, c relativ zum Planeten). Liefert false, wenn es nicht vorangeht.</summary>
    static bool WalkTo(float a, float c, float seconds, bool leap = false)
    {
        for (float t = 0; t < seconds; t += Step)
        {
            float wayX = 4000 + a - (float)Get("x"),
                wayZ = 4600 + c - (float)Get("z");
            if (wayX * wayX + wayZ * wayZ < .3f)
                return true;
            Set("yaw", Mathf.Atan2(wayX, wayZ));
            Call(
                "InputFrame",
                0f,
                1f,
                0f,
                0f,
                false,
                false,
                leap && (bool)Get("grounded"),
                false,
                false,
                false,
                false
            );
            Call("Sim", Step);
            if ((int)Get("story") is 18 or 16)
                return true;
        }
        return false;
    }

    /// <summary>Gorillaplanet: Landung, Pfahl, König, Halle, Verbeugung, Zugang, Flug zur Burg und nach Hause.</summary>
    static void CheckApes(Action<bool, string> expect)
    {
        expect((int)Get("story") == 13, "nach dem Zeitsprung beginnt die Landung nicht");
        expect(Until(24, () => (int)Get("story") == 14), "die Figur hängt nicht am Pfahl");
        Call("InputFrame", 0f, 1f, 0f, 0f, false, false, true, false, false, false, false);
        float spun = 0,
            aimed = 0;
        bool king = Until(20, () =>
        {
            spun = Mathf.Max(spun, Mathf.Abs((float)Get("poleTurn")));
            aimed = Mathf.Max(aimed, (float)Of(((Array)Get("apes")).GetValue(0), "gun"));
            return (int)Get("story") == 15;
        });
        expect(king, "der König befreit die Figur nicht");
        expect(spun > 1.5f, $"der Pfahl dreht sich nur um {spun:0.0}");
        expect(aimed > .9f, "die Gorillas heben die Harpunen nicht");
        expect((bool)Get("grounded"), "die Figur steht nach der Befreiung nicht am Boden");
        // Die Mauer hält auf
        WalkTo(9, 6, 6);
        expect(!WalkTo(9, 16, 4), "man läuft durch die Tempelmauer");
        expect(WalkTo(0, 4, 8), "der Weg zum Tor ist versperrt");
        WalkTo(0, 28, 30);
        for (int i = 0; i < 40 && (int)Get("story") == 15; i++)
            Until(1, () => false);
        expect((int)Get("story") == 16, "in der Halle beginnt die Szene nicht");
        float bow = 0,
            point = 0;
        expect(Until(25, () =>
            {
                float least = 1,
                    points = 1;
                foreach (object e in (Array)Get("apes"))
                {
                    least = Mathf.Min(least, (float)Of(e, "bow"));
                    points = Mathf.Min(points, (float)Of(e, "point"));
                }
                bow = Mathf.Max(bow, least);
                point = Mathf.Max(point, points);
                if ((bool)Property("KeyWaits") && !(bool)Get("ufoKey") && least > .85f)
                {
                    // Der König hält den Schlüssel hin, die Figur geht zu ihm
                    var king = (Vector3)Of(((Array)Get("apes")).GetValue(6), "at");
                    Set("x", 4000 + king.x - 1.4f);
                    Set("z", 4600 + king.z - .9f);
                }
                return (int)Get("story") == 17;
            }), "die Szene vor dem Gemälde endet nicht");
        expect(bow > .85f, "nicht alle Gorillas verbeugen sich");
        expect(point > .95f, "nicht alle Gorillas zeigen auf die Figur");
        expect((bool)Get("ufoKey"), "der König übergibt den Zugang nicht");
        expect(WalkTo(0, 4, 20), "der Rückweg aus dem Tempel ist versperrt");
        expect(WalkTo(3, -6, 9), "der Weg zum UFO ist versperrt");
        WalkTo(1, -15.6f, 9);
        expect((int)Get("story") == 17, "das UFO startet ohne Sprung");
        WalkTo(0, -20, 4, true);
        expect((int)Get("story") == 18, "der Sprung in die Kuppel gelingt nicht");
        expect(Until(16, () => (int)Get("story") == 0), "der Flug zur Burg endet nicht");
        float far = Mathf.Abs((float)Get("z") - 49);
        expect((bool)Property("InKnightLand") && far < 6, "das UFO landet nicht vor der Holzburg");
        expect((bool)Get("ufoParked"), "das UFO wartet nicht vor der Burg");
        // Mit einem zweiten Sprung nach Hause
        for (int i = 0; i < 90 * 9 && (int)Get("story") == 0; i++)
        {
            Set("yaw", Mathf.Atan2(4000 - (float)Get("x"), 57 - (float)Get("z")));
            bool near = (float)Get("z") > 53;
            Call(
                "InputFrame",
                0f,
                1f,
                0f,
                0f,
                false,
                false,
                near && (bool)Get("grounded"),
                false,
                false,
                false,
                false
            );
            Call("Sim", Step);
        }
        expect((int)Get("story") == 18, "der Sprung ins geparkte UFO gelingt nicht");
        expect(
            Until(12, () => !(bool)Property("InRealm")),
            "das UFO bringt die Figur nicht nach Hause"
        );
        Until(1, () => false);
        expect(
            (int)Get("story") == 0 && (bool)Get("grounded"),
            "zu Hause steht die Figur nicht am Boden"
        );
    }

    static void ShowApes(string only)
    {
        void Shots(params int[] waits)
        {
            foreach (int wait in waits)
            {
                Play(wait);
                strip.Add(Pixels(CellWidth, CellHeight));
            }
        }
        if (only == "portrait")
        {
            Call("JumpToStory", 15);
            Play(300);
            Set("portraitLight", 1f);
            Eye(0, 3.4f, 4600 + 25.6f, 0, 4, 4634);
            Eye(-2, 3.2f, 4600 + 30, -2.4f, 3.4f, 4634);
            return;
        }
        if (only == "apeHall")
        {
            Call("JumpToStory", 15);
            Shots(20, 260);
            Set("story", 16);
            Set("storyTime", 0f);
            Shots(200, 240, 170, 120, 200, 200, 330, 100);
            return;
        }
        if (only == "apeRide")
        {
            Call("JumpToStory", 17);
            Shots(90);
            WalkTo(0, -20, 4, true);
            Shots(40, 60, 200, 160, 60, 130, 130, 90, 60, 120);
            return;
        }
        Call("JumpToStory", 13);
        Shots(60, 200, 130, 150, 220, 330, 120, 160, 200);
        Eye(26, 14, 4600 - 34, 0, 5, 4612);
        Eye(1.6f, 2.8f, 4600 - 7.5f, 0, 2.2f, 4597);
        object king = ((Array)Get("apes")).GetValue(6);
        var at = (Vector3)Of(king, "at");
        Eye(at.x + .3f, 2.3f, 4600 + at.z - 4.2f, at.x, 1.8f, 4600 + at.z);
        Eye(at.x + 3.6f, 2.3f, 4600 + at.z + 1.6f, at.x, 1.4f, 4600 + at.z);
    }

    static void ShowPirates()
    {
        if (Environment.GetEnvironmentVariable("FERN_ONLY") == "hat")
        {
            Call("JumpToStory", 8);
            Play(500);
            foreach (float side in new[] { 1.2f, 2.9f })
                Eye(9.3f, 2.4f, 3200 + side, 11.8f, 1.7f, 3203.9f);
            return;
        }
        Call("JumpToStory", 8);
        foreach (int wait in new[] { 60, 150, 150 })
        {
            Play(wait);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
        Set("invul", 9f);
        Play(180);
        Snap(0, .15f, 5);
        Snap(1.5f, .2f, 9);
        Snap(3.1f, .15f, 6);
        Eye(2, 1.6f, 3194 + 5, 0, 1, 3200);
        var crew = (Array)Get("crew");
        object koala = crew.GetValue(0);
        var at = (Vector3)Of(koala, "at");
        float turn = (float)Of(koala, "dir");
        Eye(
            at.x + 1.9f * Mathf.Sin(turn + .5f),
            1.2f,
            3200 + at.z + 1.9f * Mathf.Cos(turn + .5f),
            at.x,
            .8f,
            3200 + at.z
        );
        Eye(1.4f, 1.6f, 3192.4f, 0, 1.2f, 3189.6f);
        Eye(9, 3.2f, 3198, 14, 1, 3201);
        Eye(24, 9, 3228, 3, 1, 3199);
        Eye(9.3f, 2.4f, 3202.6f, 11.8f, 1.5f, 3203.9f);
        Call("ClearCrew");
        Play(40);
        Snap(.4f, .2f, 8);
        Play(600);
        Snap(-.6f, .2f, 8);
        Call("JumpToStory", 11);
        foreach (int wait in new[] { 30, 40, 60, 240, 260, 160, 80 })
        {
            Play(wait);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
    }
}
