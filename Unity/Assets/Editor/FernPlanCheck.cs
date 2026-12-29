using System;
using System.Collections;
using UnityEngine;

// Prüft die zwanzig Punkte aus KI-PLAN.md in der Simulation. Einzeln und stumm im Batchmodus:
// -executeMethod FernGear.CheckPlanAlone
public static partial class FernGear
{
    public static void CheckPlanAlone()
    {
        Action restore = FernCheck.BackupSave();
        int good = 0,
            bad = 0;
        void Require(bool fine, string description)
        {
            if (fine)
                good++;
            else
            {
                bad++;
                Debug.Log("FernPlan: FEHLER " + description);
            }
        }
        try
        {
            foreach (
                Action<Action<bool, string>> part in new Action<Action<bool, string>>[]
                {
                    PlanWreck,
                    PlanPickup,
                    PlanNet,
                    PlanPortrait,
                    PlanUfo,
                    PlanWorkshop,
                    PlanShield,
                    PlanCastle,
                    PlanCell,
                }
            )
            {
                foreach (string key in FernCheck.StoredKeys())
                    PlayerPrefs.DeleteKey(key);
                game = new GameObject("FernPlan").AddComponent<Fernlicht>();
                Call("Awake"); // lädt Modelle und Klänge, das übernimmt NewWorld nicht
                UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
                Call("RebuildWorld", 42);
                Set("characterEditorOpen", false); // sonst gelten Schild, Handschuh und Angel als abgelegt
                cfg = Get("cfg");
                Set("state", 1);
                Set("dayMode", 1);
                Set("daylight", 1f);
                Call("Spawn");
                try
                {
                    part(Require);
                }
                catch (Exception error)
                {
                    Require(false, part.Method.Name + " bricht ab: " + (error.InnerException ?? error));
                }
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            }
            Debug.Log($"FernPlan: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            restore();
        }
    }

    static Vector3 Hero => new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));

    static bool CueRuns(int id) => ((float[])Get("cueLife"))[id] > 0;

    /// <summary>1, 2: Feuer hörbar, kein Tier läuft oder schläft im Wrack.</summary>
    static void PlanWreck(Action<bool, string> expect)
    {
        var wreck = new Vector3((float)Get("WreckX"), 0, (float)Get("WreckZ"));
        Stand(wreck.x + 9, wreck.z + 9);
        Until(.4f, () => false);
        expect(((IDictionary)Get("clips")).Contains("wreckFire"), "1: Klang wreckFire fehlt");
        expect(CueRuns(17), "1: Am Wrack ist kein Feuer zu hören");
        int inside = 0,
            tried = 0;
        foreach (object e in (IList)Get("creatures"))
        {
            int kind = (int)Of(e, "kind");
            if (kind == 5 || kind == 16)
                continue;
            tried++;
            Put(e, "x", wreck.x + .3f * (tried % 5));
            Put(e, "z", wreck.z + .4f * (tried % 7) - 1);
            Put(e, "y", 0f);
        }
        Until(1.2f, () => false);
        foreach (object e in (IList)Get("creatures"))
        {
            object[] spot = { Of(e, "x"), Of(e, "z"), 0f };
            int kind = (int)Of(e, "kind");
            if (kind == 5 || kind == 16 || (float)Of(e, "health") <= 0)
                continue;
            if ((float)Of(e, "y") < (float)Call("H", spot[0], spot[1]) + 1.8f && (bool)Call("PushFromWreck", spot))
                inside++;
        }
        expect(tried > 20 && inside == 0, $"2: {inside} von {tried} Tieren stehen im Wrack");
    }

    /// <summary>3, 4, 15, 16: Beben, Sicht aus der Höhe, Libelle.</summary>
    static void PlanPickup(Action<bool, string> expect)
    {
        Call("ChapterJump", 1);
        Stand(20, -30);
        Set("ending", 3);
        Set("shake", 0f);
        Call("CallDragon");
        float quake = 0;
        Until(1, () =>
        {
            quake = Mathf.Max(quake, (float)Get("shake"));
            return false;
        });
        expect(quake > .2f, $"3: Kein Beben beim Auftauchen, höchstens {quake:0.00}");

        Call("ChapterJump", 11);
        float fastest = 0,
            lowest = 9,
            tilt = 0;
        Vector3 last = (Vector3)Get("dragonAt");
        bool lands = Until(60, () =>
        {
            Vector3 at = (Vector3)Get("dragonAt");
            float step = (at - last).magnitude;
            if (step < 3)
                fastest = Mathf.Max(fastest, step / Step);
            last = at;
            tilt = Mathf.Max(tilt, Mathf.Abs((float)Get("dragonPitch")));
            lowest = Mathf.Min(lowest, at.y - (float)Call("H", at.x, at.z));
            return (int)Get("returnStage") == 3;
        });
        expect(lands, "15: Die Libelle bringt die Figur nicht an");
        expect(fastest < 30, $"15: Die Libelle fliegt {fastest:0.0} m/s");
        expect(tilt > .08f, "15: Die Libelle neigt sich nicht");
        expect(lowest > -.5f, $"16: Die Libelle taucht {lowest:0.0} m in den Boden");
    }

    /// <summary>5 bis 7: Netz nach der Landung, Wachen vor dem Eingang, König im letzten Moment.</summary>
    static void PlanNet(Action<bool, string> expect)
    {
        Call("JumpToStory", 13);
        expect(Until(3, () => (bool)Property("InNet")), "5: Nach der Landung fehlt das Netz");
        expect(Until(14, () => (int)Get("story") == 25), "6: Kein Halt im Netz vor dem Tempel");
        expect((bool)Property("InNet") && (bool)Property("StoryHolds"), "6: Vor dem Tempel ist die Figur frei");
        var apes = (Array)Get("apes");
        float temple = (float)Get("TempleZ"),
            loads = 0,
            aims = 0;
        for (int i = 0; i < 6; i++)
        {
            var at = (Vector3)Of(apes.GetValue(i), "at");
            expect(at.z > 0 && at.z < temple && Mathf.Abs(at.x) > 1.2f, $"6: Wache {i} steht nicht vor dem Eingang");
        }
        bool tied = Until(16, () =>
        {
            loads = Mathf.Max(loads, (float)Of(apes.GetValue(1), "kick"));
            aims = Mathf.Max(aims, (float)Of(apes.GetValue(1), "gun"));
            return (int)Get("story") == 14;
        });
        expect(tied && loads > .3f && aims > .9f, "6: Die Wachen laden nicht nach oder zielen nicht");
        expect(Mathf.Abs((float)Get("dir")) < .01f, "6: Am Kreuz blickt die Figur nicht zum Eingang");
        float king = 0;
        var ruler = apes.GetValue(6);
        float ready = (float)Of(cfg, "sacrificeTime");
        Until(ready - 1.6f, () =>
        {
            king = Mathf.Min(king == 0 ? 99 : king, ((Vector3)Of(ruler, "at")).z);
            return false;
        });
        expect(king > temple, "7: Der König erscheint zu früh");
        expect(Until(9, () => ((Vector3)Of(ruler, "at")).z < temple - 2), "7: Der König kommt nicht durch das Tor");
        expect(Until(14, () => (int)Get("story") == 15), "7: Der König befreit die Figur nicht");
        WalkTo(0, 4, 8);
        WalkTo(0, 28, 30);
        for (int i = 0; i < 40 && (int)Get("story") == 15; i++)
            Until(1, () => (int)Get("story") != 15);
        expect((int)Get("story") == 16, "7: Der Weg führt nicht in die Halle");
    }

    /// <summary>8: Der König hält den Schlüssel hin, bis die Figur ihn holt.</summary>
    static void PlanPortrait(Action<bool, string> expect)
    {
        Call("JumpToStory", 16);
        var ruler = ((Array)Get("apes")).GetValue(6);
        expect(Until(20, () => (bool)Property("KeyWaits")), "8: Der König hält keinen Schlüssel hin");
        Until(8, () => false);
        expect((int)Get("story") == 16 && !(bool)Get("ufoKey"), "8: Die Übergabe wartet nicht auf die Figur");
        expect((float)Of(ruler, "bow") > .85f, "8: Der König bleibt nicht verbeugt");
        expect(!(bool)Property("StoryHolds"), "8: Die Figur kann sich nicht bewegen");
        var at = (Vector3)Of(ruler, "at") + new Vector3((float)Get("RealmX"), 0, (float)Get("ApesZ"));
        Set("x", at.x - 1.4f);
        Set("z", at.z - .9f);
        expect(Until(1, () => (bool)Get("ufoKey")), "8: Der Schlüssel wird nicht aufgesammelt");
        expect(Until(8, () => (int)Get("story") == 17), "8: Danach geht es nicht weiter");
    }

    /// <summary>9, 10: Geteilter Sitz mit der Klappe, das UFO hebt mit der Figur ab und bleibt im Iglu.</summary>
    static void PlanUfo(Action<bool, string> expect)
    {
        var meshes = (IDictionary)Get("meshes");
        expect(meshes.Contains("ufoSeatHalf"), "9: Modell des Sitzes fehlt");
        Call("JumpToStory", 17);
        Vector3 board = Place("BoardSpot");
        Set("x", board.x + 30);
        Until(2, () => false);
        expect((float)Get("lidOpen") < .01f, "9: Dach und Sitz stehen von Anfang an offen");
        Set("ufoKey", true);
        Set("x", board.x + 7);
        Set("z", board.z);
        expect(Until(4, () => (float)Get("lidOpen") > .99f), "9: Dach und Sitz öffnen sich nicht");

        Call("JumpBeforeKing");
        Until(.2f, () => false);
        Set("ufoParked", true);
        foreach (object f in (IList)Get("knightFolk"))
            if ((int)Of(f, "kind") == (int)Get("FolkKing"))
                Set("wrathKing", f);
        Set("magnetState", 1);
        Set("hurlFlies", false);
        Call("StartStory", 23);
        float high = 0;
        bool falls = Until(20, () =>
        {
            high = Mathf.Max(high, (float)Get("rideHigh"));
            return (int)Get("story") == 24;
        });
        expect(falls && high > 20, $"10: Das UFO steigt nur {high:0.0} m");
        bool bounced = false,
            turned = false;
        expect(Until(20, () =>
            {
                bounced |= (bool)Get("fallTouched");
                turned |= bounced && (float)Get("fallSpin") < 0;
                return (int)Get("story") == 0;
            }), "10: Der Absturz endet nicht");
        expect(bounced && turned, "10: Das UFO prallt nicht mit gebremster Drehung ab");
        expect((bool)Get("ufoInIgloo") && !(bool)Property("InRealm"), "10: Das UFO steckt nicht im Iglu");
    }

    /// <summary>11, 12: Erst die Untersuchung, dann das Terminal. Der Diamant schwebt über dem Rucksack.</summary>
    static void PlanWorkshop(Action<bool, string> expect)
    {
        Call("ChapterJump", 2);
        float early = 0;
        bool tuned = Until(60, () =>
        {
            if ((int)Get("craft") == 0)
                early = Mathf.Max(early, (float)Property("BuildFraction"));
            return (int)Get("craft") == 1;
        });
        expect(tuned, "11: Der Affe untersucht den Magneten nicht");
        expect(early <= 0, "11: Das Terminal entsteht vor der Untersuchung");
        expect(Until(20, () => (int)Get("workshopStage") == 2), "11: Das Terminal wird nicht gebaut");
        var meshes = (IDictionary)Get("meshes");
        expect(meshes.Contains("flutterBody") && meshes.Contains("flutterWingC"), "11: Schmetterlinge fehlen");
        expect(!(bool)Property("PackShowsGem"), "12: Diamant ohne Besitz sichtbar");
        Call("ChapterJump", 6);
        Until(.5f, () => false);
        expect((bool)Property("PackShowsGem"), "12: Der Diamant fehlt über dem Rucksack");
    }

    /// <summary>13, 14: Schadensblock je Art und Kühlung unter der Fontäne.</summary>
    static void PlanShield(Action<bool, string> expect)
    {
        Set("shieldOwned", true);
        Set("rodInHand", false);
        Set("biome", 0);
        Stand(12, -22);
        var kinds = new[] { "bee", "fox", "wolf", "beetle", "wasp", "troll", "knightFox" };
        foreach (string kind in kinds)
        {
            float share = (float)Call("BlockShare", kind);
            expect(share >= 0 && share <= 100, $"13: {kind} hat keinen gültigen Anteil");
        }
        for (int raised = 0; raised < 2; raised++)
        {
            for (int i = 0; i < 90; i++)
                Hold(raised == 1);
            Vector3 front = Hero + Quaternion.Euler(0, (float)Get("dir") * Mathf.Rad2Deg, 0) * Vector3.forward * 2;
            Set("life", 100f);
            Set("invul", 0f);
            Call("Assault", "wolf", front, 20f);
            float lost = 100 - (float)Get("life"),
                share = (float)Call("BlockShare", "wolf") * .01f;
            expect(
                raised == 0 ? lost > 15 : lost <= 20 * (1 - share) + .2f,
                $"13: Mit Schild {raised} kostet der Biss {lost:0.0}, erhoben {Get("shieldUp")}, bereit {Property("ShieldReady")}"
            );
        }
        Call("ChapterJump", 8);
        float usual = (float)Of(cfg, "desert");
        expect(Mathf.Approximately((float)Call("DesertRate", 90f, true), usual), "14: Unter dem Wasser bleibt Hitzeschaden");
        expect((float)Call("DesertRate", 90f, false) > usual, "14: Ohne Wasser fehlt der Hitzeschaden");
    }

    static void Hold(bool raise)
    {
        Set("life", 100f);
        Set("invul", 9f);
        Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, raise);
        Call("Sim", Step);
    }

    /// <summary>17 bis 19: Fäuste, Atemkanister, Königsmagie trotz Diamant.</summary>
    static void PlanCastle(Action<bool, string> expect)
    {
        Set("gloveOn", true);
        Call("JumpToPrison");
        Until(.5f, () => false);
        expect(!(bool)Get("gloveOn") && !(bool)Get("rodInHand"), "17: Nach der Ankunft fehlen die Fäuste");
        Set("gloveOn", true);
        expect((float)Of(cfg, "reactorSkill") > .5f, "18: Vorgabe des Atemkanisters geändert");

        Set("inuitJailed", true);
        Set("shieldOwned", false);
        Set("craft", 4);
        Set("returnStage", 3);
        Call("StartShove");
        expect((int)Get("story") == 21, "19: Der König reagiert mit Diamant nicht");
        float gate = (float)Get("z");
        expect(Until(12, () => (int)Get("story") == 0), "19: Der Zauber endet nicht");
        expect((float)Get("z") > gate + 8, $"19: Die Figur landet nicht vor dem Tor, z {Get("z")}");
    }

    /// <summary>20: Wurf, Zusammenstöße, wachsende Drehung, Überschall, Krater und stabiles Schlussbild.</summary>
    static void PlanCell(Action<bool, string> expect)
    {
        Put(cfg, "yardOpen", 0f); // hier zählt das frühere, ruhende Schlussbild
        Call("ChapterJump", 13);
        float spinAtFirst = 0,
            fastest = 0,
            hyper = 0;
        int most = 0;
        Vector3 last = Vector3.zero;
        float early = 0,
            late = 0;
        bool lands = Until(45, () =>
        {
            int scene = (int)Get("courtScene");
            if (scene == 5)
            {
                Vector3 at = (Vector3)Get("podCentre");
                float pace = (at - last).magnitude / Step;
                if (last != Vector3.zero && pace < 2000)
                {
                    if ((float)Get("courtClock") < 2)
                        early = Mathf.Max(early, pace);
                    late = Mathf.Max(late, pace);
                }
                last = at;
                most = Mathf.Max(most, (int)Get("cellHits"));
                if (most == 1)
                    spinAtFirst = Mathf.Max(spinAtFirst, (float)Get("podSpin"));
                fastest = Mathf.Max(fastest, (float)Get("podSpin"));
                hyper = Mathf.Max(hyper, (float)Property("Hyper"));
            }
            return scene == 8;
        });
        expect(lands, "20: Die Zelle landet nicht");
        expect(most == Mathf.RoundToInt((float)Of(cfg, "hitCount")), $"20: Nur {most} Zusammenstöße");
        expect(fastest > spinAtFirst * 3, $"20: Drehung wächst nur von {spinAtFirst:0} auf {fastest:0} Grad/s");
        expect(late > early * 2, $"20: Tempo wächst nur von {early:0} auf {late:0} m/s");
        expect(hyper > .95f, "20: Kein Überschallflug");
        // Sie liegt schief im Krater, danach kommt die Bergung aus KI-PLAN3 (FernGear.CheckRescueAlone)
        Quaternion lies = (Quaternion)typeof(Fernlicht).GetField("CrashTurn", Any).GetValue(null);
        expect(Quaternion.Angle((Quaternion)Get("podTurn"), lies) < 2, "20: Die Zelle dreht sich im Krater weiter");
        Until(60, () => (int)Get("courtScene") == 9);
        Until(5, () => false);
        expect((int)Get("courtScene") == 9 && (int)Get("returnStage") == 6, "20: Schlussbild instabil");
        var meshes = (IDictionary)Get("meshes");
        foreach (string id in new[] { "crashCrater", "digArm", "craneBoom", "coinCup", "carEye", "sportCar", "borderWall", "panicMouth" })
            expect(meshes.Contains(id), "20: Modell fehlt: " + id);
        foreach (string id in new[] { "voyagerCry", "ahhCryB", "ahhCryC", "ahhCryD", "spaceHit", "hyperRoar", "scrapMotor" })
            expect(((IDictionary)Get("clips")).Contains(id), "20: Klang fehlt: " + id);
    }
}
