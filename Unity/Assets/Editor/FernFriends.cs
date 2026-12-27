using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zu Eidechsen, fliegenden Elfen, Freude im Vorbeilaufen, stummer Antenne und dem Handschuh an der
/// Hose. Dritter Teil von FernGear, läuft in CheckSaga mit. Bilder: FERN_ONLY=friends,hip,elves
/// </summary>
public static partial class FernGear
{
    const int LizardKind = 7,
        MonkeyKind = 8;

    static void CheckFriends(Action<bool, string> expect)
    {
        CheckLizards(expect);
        CheckPassing(expect);
        CheckSilentAntenna(expect);
    }

    /// <summary>Eidechsen wechseln zwischen Spurt und Starre und drehen sich in kurzer Zeit weit.</summary>
    static void CheckLizards(Action<bool, string> expect)
    {
        int ending = (int)Get("ending");
        foreach (int peace in new[] { 0, 3 })
        {
            Set("ending", peace);
            Set("jungleScene", 0);
            object e = Beast(LizardKind);
            Call("ReviveAll");
            Stand((float)Of(e, "ox") + 12, (float)Of(e, "oz"));
            int still = 0,
                quick = 0,
                turns = 0;
            var last = new Vector2((float)Of(e, "x"), (float)Of(e, "z"));
            float before = (float)Of(e, "dir");
            const int steps = 90 * 20;
            for (int i = 0; i < steps; i++)
            {
                Until(Step * 1.01f, () => false);
                Set("jungleScene", 0);
                var now = new Vector2((float)Of(e, "x"), (float)Of(e, "z"));
                float speed = (now - last).magnitude / Step;
                last = now;
                still += speed < .05f ? 1 : 0;
                quick += speed > 1.8f ? 1 : 0;
                if (i % 18 == 17)
                {
                    float dir = (float)Of(e, "dir");
                    if (
                        Mathf.Abs(Mathf.DeltaAngle(before * Mathf.Rad2Deg, dir * Mathf.Rad2Deg))
                        > 40
                    )
                        turns++;
                    before = dir;
                }
            }
            string who = peace == 0 ? "feindliche" : "friedliche";
            Debug.Log(
                $"FernFriends: {who} Eidechse {100f * still / steps:0} % starr, {100f * quick / steps:0} % im Spurt, {turns} schnelle Wendungen in 20 s"
            );
            expect(still > steps / 4, $"die {who} Eidechse erstarrt kaum");
            expect(quick > steps / 25, $"die {who} Eidechse spurtet kaum");
            expect(turns >= 4, $"die {who} Eidechse wechselt nur {turns}-mal schnell die Richtung");
        }
        Set("ending", ending);
    }

    /// <summary>Jedes befreundete Tier freut sich bei jedem Vorbeilaufen, der Radius ist einstellbar.</summary>
    static void CheckPassing(Action<bool, string> expect)
    {
        int ending = (int)Get("ending");
        Set("ending", 3);
        Set("apeFollows", false);
        Set("greetWaiting", false);
        Call("ReviveAll");
        float radius = (float)Of(cfg, "passRadius");
        foreach (int kind in new[] { Gorilla, LizardKind, MonkeyKind })
        {
            object e = Beast(kind);
            for (int pass = 0; pass < 3; pass++)
            {
                Set("jungleScene", 0);
                Set("awayTime", 0f);
                Stand((float)Of(e, "x") + radius + 4, (float)Of(e, "z"));
                // Das Tier läuft weiter umher und darf dabei selbst in den Radius kommen
                float met = 99;
                bool early = Until(3, () =>
                    {
                        met = Mathf.Min(
                            met,
                            new Vector2(
                                (float)Of(e, "x") - (float)Get("x"),
                                (float)Of(e, "z") - (float)Get("z")
                            ).magnitude
                        );
                        return (float)Of(e, "glad") > 0;
                    }) && met > radius + .1f;
                expect(!early, $"Tierart {kind} freut sich außerhalb des Radius");
                Stand((float)Of(e, "x") + radius * .6f, (float)Of(e, "z"));
                expect(
                    Until(1, () => (float)Of(e, "glad") > 0),
                    $"Tierart {kind} freut sich beim {pass + 1}. Vorbeilaufen nicht"
                );
                float most = 0;
                Until(5, () =>
                {
                    object mood = Of(e, "mood");
                    foreach (string part in new[] { "bow", "wave", "up", "hop", "flip", "spin" })
                        most = Mathf.Max(most, (float)Of(mood, part));
                    return most > .6f;
                });
                expect(most > .6f, $"Tierart {kind} zeigt ihre Freude nicht");
                Until(8, () => (float)Of(e, "glad") <= 0);
                expect(
                    !Until(3, () => (float)Of(e, "glad") > 0),
                    $"Tierart {kind} freut sich ohne Pause weiter"
                );
            }
        }
        Put(cfg, "passRadius", 2f);
        object lizard = Beast(LizardKind);
        Stand((float)Of(lizard, "x") + 12, (float)Of(lizard, "z"));
        Until(2, () => false);
        Stand((float)Of(lizard, "x") + 4.5f, (float)Of(lizard, "z"));
        expect(
            !Until(.5f, () => (float)Of(lizard, "glad") > 0),
            "der eingestellte Radius gilt nicht"
        );
        Put(cfg, "passRadius", radius);
        // Papageien: mindestens einer kommt in einer Minute vorbei und fliegt eine Runde
        bool any = Until(60, () =>
        {
            foreach (object bird in (Array)Get("birds"))
                if ((float)Of(bird, "glad") > 0)
                    return true;
            return false;
        });
        Debug.Log("FernFriends: Papagei freut sich: " + any);
        Set("ending", ending);
        Set("jungleScene", 0);
        Call("ReviveAll");
    }

    static void CheckSilentAntenna(Action<bool, string> expect)
    {
        bool owned = (bool)Get("antennaOwned");
        Set("antennaOwned", true);
        bool visited = (bool)Get("realmVisited");
        object act = Get("dragonAct");
        Set("realmVisited", false);
        Set("dragonAct", 0);
        expect((bool)Property("AntennaSends"), "die Antenne sendet zu Hause nicht");
        Set("dragonAct", typeof(Fernlicht).GetField("DragonGrabs", Any).GetRawConstantValue());
        expect(
            !(bool)Property("AntennaSends"),
            "die Antenne sendet noch, wenn der Drache zugreift"
        );
        Set("dragonAct", 0);
        Set("realmVisited", true);
        expect(!(bool)Property("AntennaSends"), "die Antenne sendet nach der Reise wieder");
        Set("realmVisited", false);
        float x = (float)Get("x"),
            z = (float)Get("z");
        Set("x", 4000f);
        expect(!(bool)Property("AntennaSends"), "die Antenne sendet im Ritter-Universum");
        Set("x", x);
        Set("z", z);
        Set("antennaOwned", owned);
        Set("realmVisited", visited);
        Set("dragonAct", act);
    }

    // ---------------------------------------------------------------- Bilder

    static void ShowFriends()
    {
        Set("ending", 3);
        Call("RestGorilla");
        Call("ReviveAll");
        foreach (int kind in new[] { Gorilla, LizardKind, MonkeyKind })
        {
            object e = Beast(kind);
            Set("jungleScene", 0);
            Stand((float)Of(e, "x") + 14, (float)Of(e, "z"));
            Play(120);
            Stand((float)Of(e, "x") + 3.6f, (float)Of(e, "z") + 1);
            Look(e);
            Set("dir", Get("yaw"));
            for (int i = 0; i < 6; i++)
            {
                Play(38);
                Beside(e, .5f, kind == Gorilla ? 4.4f : 3, 1.6f, .8f);
            }
        }
    }

    /// <summary>Handschuh an der Hose, im Stand, beim Laufen und beim Anziehen.</summary>
    static void ShowHip()
    {
        Set("laser", true);
        Set("gloveOn", false);
        Stand(4, -8);
        Play(30);
        Snap(1.2f, .05f, 1.7f, .4f);
        Snap(-1.57f, .05f, 1.7f, .4f);
        Snap(0, .05f, 1.9f, .4f);
        for (int i = 0; i < 60; i++)
        {
            Call("InputFrame", 0f, 1f, 0f, 0f, true, false, false, false, false, false, false);
            Play(1);
        }
        Snap(-1.57f, .05f, 1.9f, .4f);
        Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
        Play(60);
        Call("WearGlove", true);
        Play(30);
        Snap(-1.9f, .05f, 1.9f, .3f);
        Play(60);
        Snap(-1.9f, .05f, 1.9f, .3f);
        Set("gloveOn", true);
        Set("laser", false);
    }
}
