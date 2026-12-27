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
        InCastle(0, 47, 3.14f);
        Until(.3f, () => false);
        expect((bool)Property("GloveWorn"), "der Handschuh ist schon vor der Burg weg");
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
        float z = (float)Get("z");
        Set("yaw", 0f);
        Until(
            6,
            () =>
            {
                Set("yaw", 0f);
                return false;
            },
            1
        );
        expect((float)Get("z") > z + 8, "die Figur kommt schwimmend nicht voran");
        expect((float)Get("y") > .5f && (float)Get("y") < 9, "die Figur schwimmt nicht im Wasser");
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
            InCastle(at.x - 4000 + 1.8f * Mathf.Sin(dir), at.z + 1.8f * Mathf.Cos(dir), dir + 3.14f);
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
}
