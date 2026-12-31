using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüft Seil, Greifhaken, Winteranzugskiste, Sprungstiefel, Dämpfungssprung, Gorillasprung und den Weg zur Angel.
/// Ein Testspieler läuft und springt dabei mit der echten Bewegung (Travel). FernCheck.Run ruft Check auf.
/// Bilder: -executeMethod FernGear.Run mit FERN_OUT = Zielordner.
/// </summary>
public static partial class FernGear
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;

    static Fernlicht game;
    static object cfg;
    static Action<float> travel;
    static Action<bool, string> expect;
    static readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();

    internal static void Check(
        Func<int, Fernlicht> newWorld,
        IEnumerable<int> seeds,
        Action<bool, string> expectation
    )
    {
        expect = expectation;
        foreach (int seed in seeds)
        {
            Use(newWorld(seed));
            string where = "Seed " + seed + ": ";
            CheckDesertCanisters(where);
            CheckHills(where);
            CheckClimbing(where);
            CheckChest(where);
            CheckRodRoute(where, true);
            Leave();
        }
        // Weitere Welten: Hier zählen nur Platz und Erreichbarkeit
        float flaws = 0;
        const int many = 40; // jede Welt kostet rund eine Sekunde
        for (int seed = 1001; seed <= 1000 + many; seed++)
        {
            Use(newWorld(seed));
            string where = "Seed " + seed + ": ";
            CheckRodRoute(where, seed % 10 == 0);
            CheckChest(where);
            flaws += (float)Get("routeFlaws");
            Leave();
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Use(newWorld(42));
        long world = watch.ElapsedMilliseconds;
        watch.Restart();
        Call("PlaceRodRoute");
        Debug.Log($"FernCheck: Platzsuche {watch.ElapsedMilliseconds} ms, ganze Welt {world} ms");
        Leave();
        Debug.Log($"FernCheck: Stammroute, Mängel je Welt im Mittel {flaws / many:0.0}");

        Use(newWorld(42));
        CheckRopes();
        CheckJumps();
        CheckSkill();
        Leave();
        CheckSaves(newWorld);
        Use(newWorld(42));
        CheckGorilla();
        Leave();
    }

    /// <summary>Nur Seil, Stachel, Greifhaken und alte Spielstände, ohne den Rest von FernCheck.</summary>
    public static void CheckRopesAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        expect = (good, message) =>
        {
            if (good)
                return;
            wrong++;
            Debug.Log("FernGear: FEHLER " + message);
        };
        try
        {
            Use(FernCheck.NewWorld(42));
            CheckRopes();
            Leave();
            CheckSaves(FernCheck.NewWorld);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernGear: BESTANDEN" : $"FernGear: {wrong} FEHLER");
    }

    static void Use(Fernlicht world)
    {
        game = world;
        cfg = Get("cfg");
        travel =
            (Action<float>)
                Delegate.CreateDelegate(
                    typeof(Action<float>),
                    world,
                    typeof(Fernlicht).GetMethod("Travel", Any)
                );
        Set("state", 1);
        // Der Testspieler soll nur gegen die Welt laufen, nicht gegen Tiere
        foreach (object e in Creatures)
            Put(e, "health", 0f);
        Set("invul", 9999f);
    }

    static void Leave() => UnityEngine.Object.DestroyImmediate(game.gameObject);

    static void Expect(bool ok, string text) => expect(ok, text);

    // ---------------------------------------------------------------- Wüste

    static void CheckDesertCanisters(string where)
    {
        foreach (string list in new[] { "props", "solids" })
        foreach (object thing in (IList)Get(list))
        {
            string id = (string)Of(thing, "id");
            if (id != "jug" && id != "wood")
                continue;
            int zone = (int)Call("Zone", Of(thing, "x"), Of(thing, "z"));
            Expect(zone != 2, where + "Atmungskanister in der Wüste (" + list + ")");
        }
    }

    /// <summary>Von Hügel zu Hügel bis zum höchsten, und vom Boden aus nie auf ihn, auch nicht bei größter Reichweite.</summary>
    static void CheckHills(string where)
    {
        Set("ropes", 3);
        Set("stinger", true);
        Set("stage", 3);
        for (int i = 0; i < 5; i++)
        {
            object from = Call("Anchor", i),
                to = Call("Anchor", i + 1);
            Stand((float)Of(from, "x"), (float)Of(from, "z"));
            Set("y", Of(from, "y"));
            Look(to);
            Call("Nearby");
            Expect((int)Get("action") == 10, where + $"kein Greifhaken von Station {i} zu {i + 1}");
            Call("Tether");
            float before = (float)Get("x");
            Walk(Vector2.zero, false, .1f);
            Expect(
                (float)Get("x") == before && (float)Get("grapple") == 1,
                where + "die Figur fliegt los, bevor der Haken sitzt"
            );
            for (int n = 0; n < 900 && (float)Get("grapple") > 0; n++)
                travel(Step);
            Expect(
                Mathf.Abs((float)Get("y") - (float)Of(to, "y")) < .1f,
                where + $"Station {i + 1} wird nicht erreicht"
            );
            Set("latch", 0f);
        }
        float range = (float)Of(cfg, "grappleRange");
        int offers = 0;
        foreach (float reach in new[] { range, 80f })
        {
            Put(cfg, "grappleRange", reach);
            for (float a = 88; a < 205; a += 4)
            for (float c = -58; c < 60; c += 4)
            {
                float wx = (float)Call("RX", 2, a, c),
                    wz = (float)Call("RZ", 2, a, c);
                if ((int)Call("Zone", wx, wz) != 2 || (float)Call("Edge", wx, wz) > -3)
                    continue;
                Stand(wx, wz);
                if ((int)Call("StationHere") >= 0 || (float)Get("y") > 4.9f)
                    continue;
                for (int turn = 0; turn < 8; turn++)
                {
                    Set("yaw", turn * Mathf.PI / 4);
                    int target = (int)Call("TetherTarget");
                    offers += target == 1 ? 1 : 0;
                    Expect(
                        target == 1 || target == -1,
                        where + $"vom Wüstenboden direkt auf Hügel {target}"
                    );
                }
            }
        }
        Put(cfg, "grappleRange", range);
        Expect(offers > 0, where + "vom Wüstenboden geht es nirgends hinauf");
    }

    /// <summary>Auch mit Sprungstiefeln auf höchster Stufe führt kein Weg vom Boden auf die Hügel.</summary>
    static void CheckClimbing(string where)
    {
        Set("boots", true);
        Set("boostSkillLevel", 10);
        Set("sprintSkillLevel", 10);
        for (int hill = 1; hill <= 5; hill++)
        {
            object p = Call("Anchor", hill);
            float px = (float)Of(p, "x"),
                pz = (float)Of(p, "z"),
                highest = -99;
            for (int turn = 0; turn < 8; turn++)
            {
                float angle = turn * Mathf.PI / 4,
                    away = 13 + (float)Of(p, "y") / 2.65f;
                float a = px + away * Mathf.Sin(angle),
                    c = pz + away * Mathf.Cos(angle);
                if ((int)Call("Zone", a, c) != 2 || (float)Call("H", a, c) > 4.5f)
                    continue;
                if ((float)Call("H", a, c) < -1 || (float)Call("Edge", a, c) > -3)
                    continue;
                Stand(a, c);
                var way = new Vector2(px - a, pz - c).normalized;
                for (int n = 0; n < 90 * 9; n++)
                {
                    // Springen, sobald es geht: normal, vom Boden abgestoßen und noch einmal in der Luft
                    bool press = n % 5 == 0 && ((bool)Get("grounded") || (float)Get("v") < 1);
                    Drive(way, true, press);
                    if ((bool)Get("grounded") && Dist(px, pz) < 11.5f)
                        highest = Mathf.Max(highest, (float)Get("y"));
                }
            }
            Expect(
                highest < (float)Of(p, "y") - 1,
                where + $"Hügel {hill} lässt sich ohne Greifhaken erklettern"
            );
        }
        Set("boots", false);
        Set("boostSkillLevel", 1);
        Set("sprintSkillLevel", 1);
    }

    /// <summary>
    /// Kiste mit dem Winteranzug. Der frühere Fehler: Wer beide Seile, aber noch keinen Stachel hatte, kam mit dem
    /// Greifhaken hinauf, die Kiste verlangte aber einen späteren Questschritt und blieb zu.
    /// </summary>
    static void CheckChest(string where)
    {
        float boxX = (float)Get("boxX"),
            boxZ = (float)Get("boxZ");
        object summit = Call("Anchor", 5);
        foreach (int stage in new[] { 0, 1, 3 })
        {
            Set("coat", false);
            Set("stage", stage);
            Set("ropes", 3);
            Set("stinger", stage == 3);
            Stand((float)Of(summit, "x"), (float)Of(summit, "z"));
            Set("y", Of(summit, "y"));
            for (int n = 0; n < 90 * 12; n++)
            {
                var way = new Vector2(boxX - (float)Get("x"), boxZ - (float)Get("z")).normalized;
                // Mast oder Fels im Weg: abwechselnd links und rechts herum
                if (n % 180 > 110)
                    way = (n / 180 % 2 == 0 ? 1 : -1) * new Vector2(-way.y, way.x);
                Drive(way, false, false);
                Call("Nearby");
                if ((int)Get("action") == 12)
                    break;
            }
            Expect((int)Get("action") == 12, where + $"Kiste geht bei Schritt {stage} nicht auf");
            Call("Interact");
            Expect((bool)Get("coat") && (int)Get("stage") == 7, where + "Kiste ohne Winteranzug");
            Expect(!(bool)Call("Exists", "pulse"), where + "leere Kiste steht noch im Weg");
        }
        Set("coat", false);
        Set("stage", 0);
        Set("ropes", 0);
        Set("stinger", false);
    }

    // ---------------------------------------------------------------- Stammroute

    /// <summary>
    /// Alle Hindernisse rund um den ersten Stamm, auf die man ohne Stiefel kommt: vom Boden aus oder über andere.
    /// Sprungweite und Höhe sind großzügig gerechnet (Sprint auf Stufe 10).
    /// </summary>
    static List<object> Climbable(Vector3 centre, float push, float fall, float sprint)
    {
        var left = new List<object>();
        var found = new List<object>();
        float height = push * push / (2 * fall);
        foreach (object solid in (IList)Get("solids"))
        {
            string id = (string)Of(solid, "id");
            float a = (float)Of(solid, "x"),
                c = (float)Of(solid, "z"),
                r = (float)Of(solid, "r"),
                top = (float)Of(solid, "top") - .176f;
            if (id.StartsWith("kit") || !(bool)Call("Exists", id))
                continue;
            if (new Vector2(a - centre.x, c - centre.z).magnitude > 45)
                continue;
            float ground = (float)Call("H", a, c);
            for (int turn = 0; turn < 12; turn++)
            for (float away = r; away < r + 3; away += .7f)
                ground = Mathf.Max(
                    ground,
                    (float)Call(
                        "H",
                        a + away * Mathf.Sin(turn * .5236f),
                        c + away * Mathf.Cos(turn * .5236f)
                    )
                );
            (top - ground <= height ? found : left).Add(solid);
        }
        // found wächst in der Schleife: Von jedem Fund aus wird weitergesucht
        for (int i = 0; i < found.Count; i++)
        for (int k = left.Count - 1; k >= 0; k--)
        {
            object from = found[i],
                to = left[k];
            float rise = (float)Of(to, "top") - .176f - (float)Of(from, "top");
            if (rise > height)
                continue;
            float time = (push + Mathf.Sqrt(push * push - 2 * fall * rise)) / fall,
                gap =
                    new Vector2(
                        (float)Of(from, "x") - (float)Of(to, "x"),
                        (float)Of(from, "z") - (float)Of(to, "z")
                    ).magnitude;
            if (gap > (float)Of(from, "r") + (float)Of(to, "r") + sprint * time)
                continue;
            found.Add(to);
            left.RemoveAt(k);
        }
        return found;
    }

    static void CheckRodRoute(string where, bool climb)
    {
        var route = (Array)Get("rodRoute");
        var top = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            object p = route.GetValue(i);
            top[i] = new Vector3((float)Of(p, "x"), (float)Of(p, "y"), (float)Of(p, "z"));
            Expect((int)Call("Zone", top[i].x, top[i].z) == 1, where + "Stamm nicht im Herbstbiom");
        }
        // Höchster Sprung ohne Stiefel, samt der Stufe, die Travel noch hinaufsteigt
        float push = (float)Of(cfg, "jumpForce"),
            fall = (float)Of(cfg, "gravity"),
            normal = push * push / (2 * fall) + .176f,
            sprint =
                (float)Get("sprintSpeed") * Mathf.Pow((float)Get("sprintSkillSpeedMultiplier"), 9);
        for (int i = 1; i < 4; i++)
            Expect(
                top[i].y - top[i - 1].y > normal + .5f,
                where + $"Stamm {i + 1} ist ohne Stiefel erreichbar"
            );
        List<object> climbable = Climbable(top[0], push, fall, sprint);
        for (int i = 0; i < 4; i++)
        {
            for (float away = .5f; away < 9; away += .7f)
            for (int turn = 0; turn < 12; turn++)
                Expect(
                    top[i].y
                        - (float)Call(
                            "H",
                            top[i].x + away * Mathf.Sin(turn * .5236f),
                            top[i].z + away * Mathf.Cos(turn * .5236f)
                        )
                        > normal + .3f,
                    where + $"Stamm {i + 1} ist vom Boden ohne Stiefel erreichbar"
                );
            foreach (object solid in climbable)
            {
                string id = (string)Of(solid, "id");
                float rise = top[i].y - .176f - (float)Of(solid, "top");
                if (rise > push * push / (2 * fall))
                    continue;
                float time = (push + Mathf.Sqrt(push * push - 2 * fall * rise)) / fall,
                    gap =
                        new Vector2(
                            (float)Of(solid, "x") - top[i].x,
                            (float)Of(solid, "z") - top[i].z
                        ).magnitude;
                Expect(
                    gap > (float)Of(solid, "r") + sprint * time + 2.2f,
                    where + $"{id} dient als Treppe zu Stamm {i + 1}"
                );
            }
        }
        if (!climb)
            return;
        var start = new Vector2(top[0].x - top[1].x, top[0].z - top[1].z).normalized * 2.1f;
        foreach (bool boots in new[] { false, true })
        {
            Set("boots", boots);
            Set("rod", false);
            bool all = true;
            float highest = -99;
            Stand(top[0].x + start.x, top[0].z + start.y);
            for (int i = 0; i < 4 && all; i++)
            {
                if (i > 0)
                {
                    // An den Rand, der dem nächsten Stamm am nächsten liegt
                    var edge = Vector3.MoveTowards(top[i - 1], top[i], .55f);
                    for (int n = 0; n < 200 && Dist(edge.x, edge.z) > .06f; n++)
                        Drive(
                            new Vector2(edge.x - (float)Get("x"), edge.z - (float)Get("z")),
                            false,
                            false
                        );
                    Walk(Vector2.zero, false, .5f);
                }
                all = ClimbOnto(top[i], i < 3 ? .95f : 1.6f, ref highest);
            }
            Expect(
                all == boots,
                where
                    + (
                        boots
                            ? "Angel ist mit Stiefeln nicht erreichbar"
                            : "Angel geht ohne Stiefel"
                    )
            );
            Call("Nearby");
            Expect((int)Get("action") == 15 == boots, where + "Angel wird falsch angeboten");
            if (!boots)
                Expect(highest < top[0].y - .5f, where + "ohne Stiefel auf dem ersten Stamm");
        }
        Set("boots", false);
        Set("ropes", 3);
        Stand(top[0].x + start.x, top[0].z + start.y);
        for (int turn = 0; turn < 8; turn++)
        {
            Set("yaw", turn * Mathf.PI / 4);
            Expect((int)Call("TetherTarget") < 0, where + "Greifhaken hilft im Herbstbiom");
        }
        Set("ropes", 0);
    }

    /// <summary>Springt auf Stufe 1 auf eine höhere Fläche: normaler Sprung, dann in der Luft erneut springen.</summary>
    static bool ClimbOnto(Vector3 top, float radius, ref float highest)
    {
        Set("boostSkillLevel", 1);
        for (int tries = 0; tries < 8; tries++)
        {
            bool pressed = false,
                left = false;
            float from = (float)Get("y");
            for (int n = 0; n < 90 * 4; n++)
            {
                Set("boostSkillProgress", 0f);
                bool grounded = (bool)Get("grounded"),
                    boosting = (bool)Get("boosting");
                float x = (float)Get("x"),
                    y = (float)Get("y"),
                    z = (float)Get("z");
                highest = Mathf.Max(highest, y);
                var way = new Vector2(top.x - x, top.z - z);
                if (grounded && way.magnitude < radius && Mathf.Abs(y - top.y) < .1f)
                {
                    Walk(Vector2.zero, false, .3f);
                    return Mathf.Abs((float)Get("y") - top.y) < .1f;
                }
                if (grounded && left && y < from - .5f)
                    return false; // hinuntergefallen
                bool press = grounded && !left || !grounded && !pressed && (float)Get("v") < 0;
                pressed |= !grounded && press;
                left |= !grounded;
                // Erst steigen, dann hinüber
                bool go = boosting && y > top.y - 1.4f || !boosting && tries > 3;
                Drive(
                    way.magnitude > .15f && go ? way.normalized : Vector2.zero,
                    tries % 2 == 0,
                    press
                );
                if (grounded && left && !boosting && (float)Get("boostSquash") <= 0 && n > 200)
                    break;
            }
            Walk(Vector2.zero, false, .5f);
        }
        return false;
    }

    // ---------------------------------------------------------------- Beute

    static void CheckRopes()
    {
        object kangaroo = Find("kangaroo");
        int Drops(int count, float chance, float certain)
        {
            Put(cfg, "ropeChance", chance);
            Put(cfg, "ropeCertain", certain);
            Set("emptyMonkeys", 0);
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                Set("ropeDropped", false);
                Defeat(kangaroo);
                found += (bool)Get("ropeDropped") ? 1 : 0;
            }
            return found;
        }
        Expect(Drops(300, 0, 4) == 0, "Seil: fällt trotz Wahrscheinlichkeit 0");
        Expect(Drops(50, 100, 0) == 50, "Seil: fällt bei 100 % nicht immer");
        int half = Drops(2000, 50, 0);
        Expect(half > 900 && half < 1100, $"Seil: 50 % ergeben {half} von 2000");
        Expect(Drops(400, .001f, 4) >= 100, "Seil: fällt nicht spätestens beim vierten KO");
        // Liegt eins da oder ist es eingesammelt, fällt kein zweites
        Set("ropeDropped", true);
        var place = (Vector3)Get("ropeDrop");
        Put(kangaroo, "x", (float)Of(kangaroo, "x") + 5);
        Put(cfg, "ropeChance", 100f);
        Defeat(kangaroo);
        Expect((Vector3)Get("ropeDrop") == place, "Seil: ein zweites fällt, obwohl eins daliegt");
        Set("ropeDropped", false);
        foreach (int have in new[] { 1, 3 })
        {
            Set("ropes", have);
            Defeat(kangaroo);
            Expect(!(bool)Get("ropeDropped"), "Seil: fällt, obwohl die Figur eins hat");
        }
        // Mit Greifhaken gibt es auch keinen Stachel mehr
        Set("beePresent", true);
        Expect(!(bool)Property("BeeOut"), "Biene fliegt trotz Greifhaken");
        Set("ropes", 0);
        Expect((bool)Property("BeeOut"), "Biene fehlt ohne Greifhaken");

        // Beide Reihenfolgen ergeben den Greifhaken
        foreach (bool stingFirst in new[] { true, false })
        {
            Set("ropes", 0);
            Set("stage", 0);
            Set("stinger", stingFirst);
            Call("TakeRope");
            Expect(
                (bool)Property("HasGrapple") == stingFirst,
                "Seil: Greifhaken entsteht zur falschen Zeit"
            );
            if (!stingFirst)
            {
                Set("beePresent", true);
                Set("flee", 0f);
                Set("laser", false);
                Set("sneak", true);
                Set("grounded", true);
                float angle = (float)Get("beeAngle"),
                    a = (float)Get("beeX") - 1.2f * Mathf.Sin(angle),
                    c = (float)Get("beeZ") - 1.2f * Mathf.Cos(angle);
                Set("x", a);
                Set("z", c);
                Set("y", Call("H", a, c));
                Expect((bool)Call("BeeUnaware"), "Biene: bemerkt die angeschlichene Figur");
                Call("PunchBee", 999f);
                Expect((bool)Get("stingDropped"), "Biene: verliert den Stachel nicht");
                Expect(!(bool)Property("HasGrapple"), "Stachel: ohne Aufheben schon in der Hand");
                Call("TakeSting");
                Expect((bool)Property("HasGrapple"), "Stachel: ein Seil reicht nicht");
                Set("sneak", false);
            }
            Expect((int)Get("stage") == 3, "Greifhaken: falscher Questschritt");
        }
        Set("ropes", 0);
        Set("stage", 0);
        Set("stinger", false);
        Put(cfg, "ropeChance", 100f);
        Put(cfg, "ropeCertain", 4f);
    }

    /// <summary>Besiegt ein Tier so, wie es der Schneeball tut.</summary>
    static void Defeat(object animal)
    {
        Put(animal, "health", 1f);
        Set("ropeCarrier", animal); // trägt das Seil
        Call("TickDrops", Step);
        Put(animal, "health", 0f);
        Put(animal, "death", 3.24f);
        Call("TickDrops", Step);
        Call("TickDrops", Step);
    }

    // ---------------------------------------------------------------- Dämpfungssprung

    /// <summary>Springt auf der Stelle und liefert die größte Höhe. again: in der Luft erneut springen.</summary>
    static float Jump(bool again, bool twice, out bool boosted)
    {
        Stand(0, 0);
        Call("ResetBoost");
        Walk(Vector2.zero, false, .5f); // die Zeit nach dem letzten Aufkommen verstreichen lassen
        float ground = (float)Get("y"),
            best = 0;
        boosted = false;
        bool asked = false,
            second = false;
        for (int n = 0; n < 90 * 4; n++)
        {
            bool grounded = (bool)Get("grounded"),
                boosting = (bool)Get("boosting"),
                falling = (float)Get("v") < 0;
            bool press = n == 0;
            if (again && !asked && !grounded && falling)
                press = asked = true;
            if (twice && !second && boosting && falling)
                press = second = true;
            Drive(Vector2.zero, false, press);
            boosted |= (bool)Get("boosting");
            best = Mathf.Max(best, (float)Get("y") - ground);
            if ((bool)Get("grounded") && n > 30 && (float)Get("boostSquash") <= 0 && !again)
                break;
        }
        return best;
    }

    static void CheckJumps()
    {
        Set("boots", false);
        float bare = Jump(true, false, out bool boosted);
        Expect(!boosted, "Dämpfungssprung ohne Stiefel");
        Set("boots", true);
        Set("boostSkillLevel", 1);
        float normal = Jump(false, false, out boosted);
        Expect(!boosted && Mathf.Abs(normal - bare) < .001f, "normaler Sprung ist verändert");
        float before = 0;
        foreach (int level in new[] { 1, 4, 10 })
        {
            Set("boostSkillLevel", level);
            Set("boostSkillProgress", 0f);
            float wanted = (float)Call("BoostHeight"),
                height = Jump(true, false, out boosted);
            Expect(
                boosted && Mathf.Abs(height - wanted) < .25f,
                $"Dämpfungssprung Stufe {level}: {height:0.00} statt {wanted:0.00} m"
            );
            Expect(height > before, "Dämpfungssprung wird mit der Stufe nicht höher");
            before = height;
        }
        // Zweiter Abstoß in der Luft erst ab der eingestellten Stufe
        float air = (float)Of(cfg, "boostAirLevel");
        foreach (int level in new[] { (int)air - 1, (int)air })
        {
            Set("boostSkillLevel", level);
            Set("boostSkillProgress", 0f);
            float single = Jump(true, false, out _);
            Set("boostSkillLevel", level);
            Set("boostSkillProgress", 0f);
            float twice = Jump(true, true, out _);
            Expect(
                twice > single + 1 == level >= air,
                $"Abstoß in der Luft auf Stufe {level}: {twice:0.0} statt {single:0.0} m"
            );
        }
        // Angriffssperre
        float attack = (float)Of(cfg, "boostAttackLevel");
        Set("laser", true);
        foreach (int level in new[] { (int)attack - 1, (int)attack })
        {
            Set("boostSkillLevel", level);
            Set("boosting", true);
            Set("snowballFlying", false);
            Set("attack", 0f);
            Call("Combat");
            Expect(
                (bool)Get("snowballFlying") == level >= attack,
                $"Angriff im Dämpfungssprung auf Stufe {level} falsch geregelt"
            );
            Set("boosting", false);
            Set("snowballFlying", false);
            Set("attack", 0f);
            Call("Combat");
            Expect((bool)Get("snowballFlying"), "Angriff am Boden gesperrt");
        }
        Set("laser", false);
        Set("snowballFlying", false);
        Set("attack", 0f);
    }

    static void CheckSkill()
    {
        Set("boostSkillLevel", 1);
        Set("boostSkillProgress", 0f);
        int jumps = 0;
        float need = (float)Call("BoostSkillRequirement");
        while ((int)Get("boostSkillLevel") == 1 && jumps < 500)
        {
            Call("GainBoostSkill");
            jumps++;
        }
        Expect(jumps == Mathf.RoundToInt(need), $"Stufe 2 nach {jumps} statt {need} Sprüngen");
        Expect((float)Get("orbLevelUpType") == 3, "Stufenanzeige des Dämpfungssprungs fehlt");
        for (; (int)Get("boostSkillLevel") < 10 && jumps < 5000; jumps++)
            Call("GainBoostSkill");
        Debug.Log($"FernCheck: Dämpfungssprung Stufe 10 nach {jumps} Sprüngen");
        for (int i = 0; i < 300; i++)
            Call("GainBoostSkill");
        Expect((int)Get("boostSkillLevel") == 10, "Dämpfungssprung steigt über Stufe 10");
        Set("boots", true);
        Set("stage", 8);
        Call("SaveSession");
        int code = (int)Get("stored");
        Set("boots", false);
        Set("boostSkillLevel", 1);
        Call("LoadSession", true);
        Call("ResetWorld", code);
        Expect((bool)Get("boots"), "Sprungstiefel werden nicht gespeichert");
        Expect(
            (int)Get("boostSkillLevel") == 10,
            "Stufe des Dämpfungssprungs wird nicht gespeichert"
        );
        Call("LoadSession", false);
        Call("ResetWorld", 0);
        Expect(!(bool)Get("boots"), "neues Spiel beginnt mit Sprungstiefeln");
        Expect((int)Get("boostSkillLevel") == 1, "neues Spiel beginnt mit geübtem Dämpfungssprung");
        Set("boostSkillLevel", 1);
        Set("boostSkillProgress", 0f);
    }

    // ---------------------------------------------------------------- Spielstände

    /// <summary>Alte Spielstände: zwei Seile, Angel beim Gorilla und spätere Schritte laufen sinnvoll weiter.</summary>
    static void CheckSaves(Func<int, Fernlicht> newWorld)
    {
        const int coat = 64000,
            rod = 256000,
            glove = 512000,
            rodLying = 1024000;
        // Code, danach erwartet: Schritt, Seil (0, 1, 3), Stachel, Anzug, Handschuh, Angel
        var cases = new (
            string name,
            int code,
            int stage,
            int ropes,
            bool sting,
            bool c,
            bool g,
            bool r
        )[]
        {
            ("Seil A", 1 + 1, 1, 1, false, false, false, false),
            ("Seil B", 1 + 2, 1, 1, false, false, false, false),
            ("beide Seile", 1 + 10 + 3, 1, 1, false, false, false, false),
            ("nur Stachel", 1 + 4, 0, 0, true, false, false, false),
            ("ein Seil und Stachel", 1 + 1 + 4, 3, 3, true, false, false, false),
            ("Greifhaken", 1 + 30 + 7, 3, 3, true, false, false, false),
            ("Schritt 5", 1 + 50 + 7, 3, 3, true, false, false, false),
            ("Anzug", 1 + 70 + 7 + coat, 7, 3, true, true, false, false),
            ("Handschuh", 1 + 80 + 7 + coat + glove, 8, 3, true, true, true, false),
            ("Angel liegt", 1 + 90 + 7 + coat + glove + rodLying, 8, 3, true, true, true, false),
            ("Angel", 1 + 90 + 7 + coat + glove + rod, 9, 3, true, true, true, true),
            ("Fisch", 1 + 100 + 7 + coat + glove + rod, 10, 3, true, true, true, true),
        };
        Use(newWorld(42));
        PlayerPrefs.DeleteKey("fernlicht.jumpBoots");
        foreach (var one in cases)
        {
            for (int round = 0; round < 2; round++)
            {
                // Beim zweiten Mal mit dem Code, den das Spiel selbst daraus macht
                if (round == 0)
                    Call("ResetWorld", one.code);
                else
                {
                    Call("SaveSession");
                    Call("ResetWorld", (int)Get("stored"));
                }
                string now =
                        $"{Get("stage")} {Get("ropes")} {Get("stinger")} {Get("coat")} {Get("laser")} {Get("rod")}",
                    wanted = $"{one.stage} {one.ropes} {one.sting} {one.c} {one.g} {one.r}";
                Expect(now == wanted, $"Alter Spielstand {one.name}: {now} statt {wanted}");
                Expect(
                    (float)Of(Creatures[13], "health") > 0,
                    $"Alter Spielstand {one.name}: Gorilla mit den Stiefeln fehlt"
                );
            }
        }
        Call("ResetWorld", 0);
        Leave();
    }

    // ---------------------------------------------------------------- Gorilla

    static void CheckGorilla()
    {
        object ape = Creatures[13];
        Set("boots", false);
        Set("daylight", 1f);
        // Freies Feld, damit nur der Sprung zählt
        ((IList)Get("solids")).Clear();
        float Attack(float flee, bool kill, out bool warned, out float height)
        {
            Put(ape, "health", 9f);
            foreach (string field in new[] { "x", "z", "ox", "oz" })
                Put(ape, field, 0f);
            Put(ape, "y", Call("H", 0f, 0f));
            Put(ape, "angry", true);
            foreach (
                string field in new[] { "leapSpan", "leapWarn", "leapPause", "leapRest", "wind" }
            )
                Put(ape, field, 0f);
            Put(ape, "timer", 9f);
            Stand(9, 0);
            Set("life", 1000f);
            Set("fade", 0f);
            warned = false;
            height = 0;
            bool leapt = false;
            for (int n = 0; n < 90 * 5; n++)
            {
                Set("clock", n * Step);
                Set("invul", 0f);
                bool flying = (float)Of(ape, "leapSpan") > 0;
                if (flying)
                    Set("z", (float)Get("z") + flee * Step);
                Set("y", Call("H", Get("x"), Get("z")));
                if (!flying && !leapt)
                    warned |= (float)Of(ape, "leapWarn") > 0;
                leapt |= flying;
                height = Mathf.Max(
                    height,
                    (float)Of(ape, "y") - (float)Call("H", Of(ape, "x"), Of(ape, "z"))
                );
                if (kill && height > 2 && (float)Of(ape, "health") > 0)
                {
                    Put(ape, "health", 0f);
                    Put(ape, "death", 3.24f);
                    Put(ape, "respawn", 30f);
                }
                Call("Wildlife", Step);
                if (leapt && !flying && !kill)
                    break;
            }
            return 1000 - (float)Get("life");
        }
        float hurt = Attack(0, false, out bool warning, out float high);
        float booted = high;
        Expect(warning && high > 2, $"Gorilla springt nicht (Warnung {warning}, {high:0.0} m)");
        Expect(hurt > 5, "Gorillasprung trifft eine stehende Figur nicht");
        float missed = Attack(6, false, out _, out _);
        Expect(missed <= 0, $"Gorillasprung lässt sich nicht ausweichen ({missed:0})");
        Set("bootsDropped", false);
        Attack(0, true, out _, out _);
        Expect((bool)Get("bootsDropped"), "Gorilla lässt die Stiefel im Sprung nicht fallen");
        Expect(
            Mathf.Abs((float)Of(ape, "y") - (float)Call("H", Of(ape, "x"), Of(ape, "z"))) < .05f,
            "besiegter Gorilla bleibt in der Luft hängen"
        );
        Set("bootsDropped", false);
        Set("boots", true);
        Attack(0, false, out warning, out high);
        Expect(
            warning && high > .8f && high < booted * .7f,
            $"Gorilla springt ohne Stiefel {high:0.0} m, mit {booted:0.0} m"
        );
        Set("boots", false);
    }

    // ---------------------------------------------------------------- Bilder

    static readonly List<Color[]> strip = new List<Color[]>();
    const int CellWidth = 420,
        CellHeight = 340;

    /// <summary>Bilder: Handschuh, Wurf, Stiefel an Figur und Gorilla, Drehsprung, Seilwelle und Stammroute.</summary>
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            only = Environment.GetEnvironmentVariable("FERN_ONLY") ?? "";
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernGear").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            Set("fade", 0f);
            void Scene(string name, Action draw)
            {
                if (only != "" && Array.IndexOf(only.Split(','), name) < 0)
                    return;
                strip.Clear();
                draw();
                if (strip.Count > 0)
                    Sheet(Path.Combine(target, name + ".png"));
                Debug.Log("FernGear: " + name);
            }
            Scene("route", ShowRoute);
            Scene("hook", ShowHook);
            // Für die übrigen Bilder ohne Pflanzen, sie verdecken sonst die Hälfte
            ((IList)Get("props")).Clear();
            ((IList)Get("decor")).Clear();
            Scene("glove", ShowGlove);
            Scene("throw", ShowThrow);
            Scene("boots", ShowBoots);
            Scene("spin", ShowSpin);
            Scene("ape", ShowApe);
            Scene("leap", ShowLeap);
            Scene("drops", ShowDrops);
            Scene("antenna", ShowAntenna);
            Scene("icearms", ShowIceArms);
            Scene("save", ShowSaveButton);
            Scene("fusion", ShowFusion);
            Scene("gift", ShowGift);
            Scene("winter", ShowWinter);
            Scene("beasts", ShowBeasts);
            Scene("signals", ShowSignals);
            Scene("elves", ShowElves);
            Scene("friends", ShowFriends);
            Scene("hip", ShowHip);
            Scene("castleFight", ShowCastleFight);
            Scene("royal", ShowRoyalWrath);
            Scene("skyDuel", ShowSkyDuel);
            Scene("sinking", ShowSinking);
            Scene("reef", ShowReef);
            Scene("pirates", ShowPirates);
            Scene("hat", ShowPirates);
            foreach (string part in new[] { "apes", "apeHall", "apeRide", "portrait" })
                Scene(part, () => ShowApes(part));
            Scene("ufoSeat", ShowUfoSeat);
            Scene("cageNet", ShowCageNet);
            Scene("inuit", ShowInuit);
            Scene("prison", ShowPrison);
            Scene("power", ShowPower);
            Scene("gulp", ShowGulp);
            Scene("faces", ShowFaces);
            Scene("heads", ShowHeads);
            Scene("foxes", ShowFoxes);
            Scene("dragon", ShowDragon);
            Scene("flight", ShowFlight);
            Scene("castle", ShowCastle);
            Scene("hall", ShowHall);
            Scene("folk", ShowFolk);
            foreach ((string name, Action draw) in TaleScenes)
                Scene(name, draw);
            foreach ((string name, Action draw) in QuestScenes)
                Scene(name, draw);
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Ein Bild von der Seite turn (0 = von hinten, Pi = von vorne) im Abstand distance.</summary>
    static void Snap(float turn, float tilt, float distance, float lower = 0)
    {
        float yaw = (float)Get("yaw"),
            pitch = (float)Get("pitch"),
            before = (float)Of(cfg, "distance"),
            shoulder = (float)Of(cfg, "shoulderOffset");
        Set("yaw", yaw + turn);
        Set("pitch", tilt);
        Set("cameraReach", 1f);
        float height = (float)Get("camY");
        Set("camY", height - lower);
        Put(cfg, "distance", distance);
        Put(cfg, "shoulderOffset", 0f);
        strip.Add(Pixels(CellWidth, CellHeight));
        Set("camY", height);
        Set("yaw", yaw);
        Set("pitch", pitch);
        Put(cfg, "distance", before);
        Put(cfg, "shoulderOffset", shoulder);
    }

    /// <summary>Lässt das Spiel laufen und zeichnet dabei, damit sich auch die Haltung weiterbewegt.</summary>
    static void Play(int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            Set("life", 100f);
            Set("invul", hunted ? 0f : 9f);
            Set("water", 100f);
            Set("heat", 0f);
            Call("Sim", Step);
            if (i % 3 == 2 || i == steps - 1)
                Pixels(48, 32);
        }
    }

    static bool hunted; // Tiere dürfen angreifen

    static void ShowRoute()
    {
        var route = (Array)Get("rodRoute");
        object first = route.GetValue(0),
            second = route.GetValue(1);
        float away = Mathf.Atan2(
            (float)Of(first, "x") - (float)Of(second, "x"),
            (float)Of(first, "z") - (float)Of(second, "z")
        );
        foreach (float gap in new[] { 5f, 12f })
        foreach (float side in new[] { 0f, .9f, -.9f })
        {
            Stand(
                (float)Of(first, "x") + gap * Mathf.Sin(away + side),
                (float)Of(first, "z") + gap * Mathf.Cos(away + side)
            );
            Look(route.GetValue(2));
            Set("dir", Get("yaw"));
            Play(6);
            Snap(0, -.12f, 5);
        }
        for (int i = 0; i < 4; i++)
        {
            object p = route.GetValue(i);
            Stand((float)Of(p, "x") + (i == 3 ? .8f : 0), (float)Of(p, "z"));
            Set("y", Of(p, "y"));
            Look(route.GetValue(Mathf.Min(3, i + 1)));
            Set("dir", Get("yaw"));
            Play(9);
            Snap(0, .3f, 5);
        }
    }

    static void ShowHook()
    {
        Set("ropes", 3);
        Set("stinger", true);
        Set("stage", 3);
        object from = Call("Anchor", 1),
            to = Call("Anchor", 2);
        Stand((float)Of(from, "x"), (float)Of(from, "z"));
        Set("y", Of(from, "y"));
        Look(to);
        Set("dir", Get("yaw"));
        Play(30);
        Snap(.9f, .12f, 5);
        Call("Nearby");
        Call("Tether");
        for (int i = 0; i < 5; i++)
        {
            Play(4);
            Snap(.7f, .05f, 5);
        }
        for (int i = 0; i < 12; i++)
        {
            Play(7);
            Snap(i % 2 == 0 ? 1.1f : 2.4f, .1f, 4.5f);
        }
        Play(90);
        Set("ropes", 0);
    }

    static void Ready(float a = 6, float c = -14)
    {
        Stand(a, c);
        Set("yaw", 0f);
        Set("dir", 0f);
        Set("moveX", 0f);
        Set("moveZ", 0f);
        Set("fast", false);
        Set("biome", 0);
        Set("jump", false);
        Play(60);
    }

    static void ShowGlove()
    {
        Set("laser", true);
        foreach (bool suit in new[] { false, true })
        {
            Set("coat", suit);
            Ready();
            Snap(3.14f, .2f, 1.5f);
            Snap(2.2f, .5f, 1.4f);
            Snap(-2.2f, .3f, 1.4f);
            Snap(1.5f, .1f, 1.4f);
            Set("moveZ", 1f);
            Play(50);
            Snap(2.6f, .2f, 1.7f);
            Set("fast", true);
            Play(60);
            Snap(2.6f, .2f, 1.9f);
        }
        Set("coat", false);
    }

    static void ShowThrow()
    {
        Set("laser", true);
        Ready();
        Call("Box", "wall", 6f, -2f, -6f, 4f, 8f, .5f, 0f);
        Set("pitch", .1f);
        Set("tap", true);
        for (int i = 0; i < 12; i++)
        {
            Play(i < 6 ? 2 : 5);
            Snap(.75f, .15f, 3.4f);
        }
        Set("pitch", .272f);
        var solids = (IList)Get("solids");
        solids.RemoveAt(solids.Count - 1);
    }

    static void ShowBoots()
    {
        Set("laser", false);
        Set("boots", true);
        Ready();
        Play(120); // Aufheben abwarten
        foreach (bool suit in new[] { false, true })
        {
            Set("coat", suit);
            Ready();
            Snap(2.7f, .1f, 1.9f, 1);
            Snap(1.5f, .05f, 1.9f, 1);
            Snap(.5f, .2f, 2.6f, .5f);
            Set("moveZ", 1f);
            Play(50);
            Snap(1.5f, .15f, 2.4f, .5f);
            Set("fast", true);
            Play(50);
            Snap(1.5f, .15f, 2.4f, .5f);
            Play(8);
            Snap(1.5f, .15f, 2.4f, .5f);
        }
        Set("coat", false);
    }

    static void ShowSpin()
    {
        Set("laser", false);
        Set("boots", true);
        Ready();
        Set("moveZ", .8f);
        Set("jump", true);
        Play(24);
        Snap(1.2f, .15f, 4);
        Play(16);
        Set("jump", true); // in der Luft: abfedern
        Play(24);
        for (int i = 0; i < 17; i++)
        {
            Snap(1.2f, .1f, 4);
            Play(6);
        }
        Set("moveZ", 0f);
    }

    static object PlaceApe(float gap)
    {
        Set("boots", false);
        Set("bootsDropped", false);
        Ready();
        object ape = Creatures[13];
        Put(ape, "health", 9f);
        Put(ape, "x", 6f);
        Put(ape, "z", -14 + gap);
        Put(ape, "y", Call("H", 6f, -14 + gap));
        Put(ape, "dir", Mathf.PI);
        Put(ape, "leapPause", 0f);
        return ape;
    }

    static void ShowApe()
    {
        object ape = PlaceApe(3);
        Put(ape, "x", 8.2f);
        Put(ape, "angry", false);
        Put(ape, "leapPause", 99f);
        foreach (float turn in new[] { .6f, 1.6f, 2.8f, -1.2f })
        {
            Put(ape, "dir", turn);
            Snap(0, .05f, 1.6f, .3f);
        }
        Put(ape, "leapWarnSpan", .75f);
        Put(ape, "leapWarn", .2f);
        Put(ape, "dir", 2.4f);
        Snap(0, .05f, 1.6f, .3f);
        Put(ape, "leapWarn", 0f);
        Put(ape, "pace", 1f);
        Put(ape, "stride", 1f);
        Snap(0, .05f, 1.6f, .3f);
        Put(ape, "pace", 0f);
    }

    static void ShowLeap()
    {
        object ape = PlaceApe(10);
        Put(ape, "angry", true);
        Put(ape, "timer", 9f);
        Put(ape, "ox", 6f);
        Put(ape, "oz", -8f);
        hunted = true;
        for (int i = 0; i < 18; i++)
        {
            Play(10);
            Snap(.35f, -.05f, 4.5f);
        }
        hunted = false;
        Put(ape, "health", 0f);
        Put(ape, "death", 0f);
        Put(ape, "respawn", 999f);
    }

    static void ShowDrops()
    {
        Set("boots", false);
        Ready();
        float ground = (float)Call("H", 5f, -11.5f);
        Set("ropeDropped", true);
        Set("ropeDrop", new Vector3(5f, ground, -11.5f));
        Set("bootsDropped", true);
        Set("bootsDrop", new Vector3(7f, (float)Call("H", 7f, -11.5f), -11.5f));
        Snap(0, .3f, 2.5f);
        Snap(.4f, .5f, 2f);
        Set("ropeDropped", false);
        Set("bootsDropped", false);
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

    static void Sheet(string file)
    {
        int columns = Mathf.Min(6, strip.Count),
            rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(
            columns * CellWidth,
            rows * CellHeight,
            TextureFormat.RGB24,
            false
        );
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(
                i % columns * CellWidth,
                (rows - 1 - i / columns) * CellHeight,
                CellWidth,
                CellHeight,
                strip[i]
            );
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    // ---------------------------------------------------------------- Testspieler

    static void Stand(float a, float c)
    {
        Set("x", a);
        Set("z", c);
        Set("y", Call("H", a, c));
        Set("grounded", true);
        foreach (string field in new[] { "u", "v", "w", "grapple", "latch", "boostSquash" })
            Set(field, 0f);
        foreach (string field in new[] { "boosting", "hopping", "boostWish" })
            Set(field, false);
        Set("footing", Get("y"));
    }

    static void Look(object target) =>
        Set(
            "yaw",
            Mathf.Atan2(
                (float)Of(target, "x") - (float)Get("x"),
                (float)Of(target, "z") - (float)Get("z")
            )
        );

    static void Drive(Vector2 way, bool run, bool jump)
    {
        Set("moveX", way.x);
        Set("moveZ", way.y);
        Set("fast", run);
        Set("jump", jump);
        travel(Step);
        Set("jump", false);
    }

    static void Walk(Vector2 way, bool run, float seconds)
    {
        for (float t = 0; t < seconds; t += Step)
            Drive(way, run, false);
    }

    static float Dist(float a, float c) =>
        new Vector2((float)Get("x") - a, (float)Get("z") - c).magnitude;

    // ---------------------------------------------------------------- Zugriff

    static IList Creatures => (IList)Get("creatures");

    static object Find(string id)
    {
        foreach (object e in Creatures)
            if ((string)Of(e, "id") == id)
                return e;
        throw new Exception("FernGear: " + id + " fehlt");
    }

    static FieldInfo Field(Type type, string name)
    {
        string key = type.Name + "." + name;
        if (!fields.TryGetValue(key, out FieldInfo field))
        {
            field = type.GetField(name, Any);
            if (field == null)
                throw new Exception("FernGear: Feld " + key + " fehlt");
            fields[key] = field;
        }
        return field;
    }

    static object Get(string name) => Field(typeof(Fernlicht), name).GetValue(game);

    static void Set(string name, object value) =>
        Field(typeof(Fernlicht), name).SetValue(game, value);

    static object Of(object target, string name) => Field(target.GetType(), name).GetValue(target);

    static void Put(object target, string name, object value) =>
        Field(target.GetType(), name).SetValue(target, value);

    static object Property(string name) => typeof(Fernlicht).GetProperty(name, Any).GetValue(game);

    static object Call(string name, params object[] args) =>
        typeof(Fernlicht).GetMethod(name, Any).Invoke(game, args);
}
