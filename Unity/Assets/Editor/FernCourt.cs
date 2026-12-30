using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Prüfung: Frosch-Barde, Dachs-Schmied und Burgschnecke, Bruch der Angel, Glühwürmchen am Terminal des Erfinders.
// Aufruf: -executeMethod FernGear.CheckCourtAlone, ohne -nographics. Mit FERN_OUT entstehen Bilder.
public static partial class FernGear
{
    public static void CheckCourtAlone()
    {
        Action restore = FernCheck.BackupSave();
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        bool pictures = !string.IsNullOrEmpty(target);
        int wrong = 0,
            count = 0;
        void Expect(bool good, string message)
        {
            count++;
            if (good)
                return;
            wrong++;
            Debug.Log("FernCourt: FEHLER " + message);
        }
        void Shot(string name, Vector3? eye = null, Vector3 at = default)
        {
            if (!pictures)
                return;
            if (eye.HasValue)
                Put(typeof(Fernlicht), "cameraProbe", new[] { eye.Value, at }, true);
            Pixels(320, 200);
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            Put(typeof(Fernlicht), "cameraProbe", null, true);
        }
        void World()
        {
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Set("fade", 0f);
        }
        try
        {
            if (pictures)
                Directory.CreateDirectory(target);
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernCourt").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            cfg = Get("cfg");
            World();
            Set("characterEditorOpen", false);
            CheckCourtModels(Expect);
            CheckRodBreak(Expect, Shot);
            World();
            CheckGlowBugs(Expect, Shot);
            World();
            CheckCourtAnimals(Expect, Shot);
        }
        catch (Exception problem)
        {
            wrong++;
            Debug.Log("FernCourt: FEHLER " + problem);
        }
        finally
        {
            Put(typeof(Fernlicht), "cameraProbe", null, true);
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
        Debug.Log($"FernCourt: {count} Prüfungen, {wrong} Fehler" + (wrong == 0 ? ", BESTANDEN" : ""));
        if (wrong > 0)
            throw new Exception("FernCourt: " + wrong + " Fehler");
    }

    static void CheckCourtModels(Action<bool, string> expect)
    {
        var meshes = (IDictionary)Get("meshes");
        foreach (string id in new[] { "fro", "bad" })
        foreach (string part in new[] { "Body", "Head", "Arm", "Fore", "Thigh", "Shin" })
            expect(meshes.Contains(id + part), "Modell fehlt: " + id + part);
        foreach (
            string id in new[]
            {
                "froLute", "froThroat", "badTail", "badHammer", "badTongs", "badAnvil", "badBlade", "badForge",
                "burgTail", "burgFoot", "burgNeck", "burgHead", "burgEye", "burgShell", "burgFlag",
                "glowBug", "glowBugLamp", "glowBugWing",
            }
        )
            expect(meshes.Contains(id), "Modell fehlt: " + id);
        var clips = (IDictionary)Get("clips");
        foreach (string id in new[] { "rodSnap", "luteRiff", "frogSing", "anvilHit", "snailHide" })
            expect(clips.Contains(id), "Klang fehlt: " + id);
    }

    static void CheckRodBreak(Action<bool, string> expect, Action<string, Vector3?, Vector3> shot)
    {
        Call("WarpToEnding", 2);
        expect((bool)Get("rod"), "vor dem Felsen fehlt die Angel");
        Play(30);
        Call("StartFling");
        float snapAt = (float)Of(cfg, "rodSnapAt");
        bool early = true;
        Vector3 Body() => new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        Vector3 Side(float far)
        {
            float turn = (float)Get("dir") + 1.2f;
            return Body() + new Vector3(far * Mathf.Sin(turn), 1.7f, far * Mathf.Cos(turn));
        }
        int tries = 0;
        while ((float)Get("flingClock") < snapAt - .06f && tries++ < 2000)
        {
            Play(3);
            early &= (bool)Get("rod");
        }
        expect(early, "die Angel bricht schon vor dem Wurf");
        shot("rod0_crack", Side(3.2f), Body() + Vector3.up * 1.4f);
        Play(18);
        expect(!(bool)Get("rod") && !(bool)Get("rodInHand"), "die Angel ist nach dem Wurf noch im Inventar");
        expect(((ICollection)Get("rodBits")).Count > 2, "die Angel zerfällt nicht in Stücke");
        shot("rod1_snap", Side(3.2f), Body() + Vector3.up * 1.2f);
        Play(20);
        shot("rod2_fall", Side(3.2f), Body() + Vector3.up * .9f);
        Play(180);
        shot("rod3_ground", Side(3), Body() + Vector3.up * .4f);
        expect((int)Get("ending") == 3 && (float)Get("flingClock") < 0, "der Wurf endet nicht");
        expect(!(bool)Call("Owns", 2), "die Angel lässt sich noch auswählen");
        // Auf der Felsnadel liegt keine neue
        float dropX = (float)Get("dropX"),
            dropZ = (float)Get("dropZ");
        Set("jungleScene", 0);
        Set("x", dropX);
        Set("z", dropZ);
        Set("y", Get("dropY"));
        Call("Nearby");
        expect((int)Get("action") != (int)Get("ActionTakeRod"), "die Felsnadel bietet wieder eine Angel an");
        // Spielstand: nach dem Bruch ohne Angel, ein älterer mit vermerkter Angel behält sie
        int code = 1 + 110 + 7 + 64000 + 512000;
        foreach ((int stored, bool has, string text) in new[]
        {
            (code, false, "nach dem Laden ist die Angel wieder da"),
            (code + 256000, true, "ein älterer Spielstand verliert die Angel"),
        })
        {
            Set("ending", 3);
            Call("ResetWorld", stored);
            expect((bool)Get("rod") == has, text);
        }
        Play((int)((float)Of(cfg, "rodBitsLie") * 0 + 1));
    }

    static void CheckGlowBugs(Action<bool, string> expect, Action<string, Vector3?, Vector3> shot)
    {
        Call("TestCraft", 1, 0);
        Vector3 Screen()
        {
            Vector3 foot = (Vector3)Property("BenchPoint");
            return foot + Vector3.up * (float)Of(cfg, "benchHeight");
        }
        Vector3 Front(float far)
        {
            // Der Monitor dreht sich zur Kamera, benchTurn dreht ihn ein Stück weiter
            object e = Get("inventor");
            float way = (float)Of(e, "dir") + .35f;
            return Screen() + new Vector3(far * Mathf.Sin(way), .15f, far * Mathf.Cos(way));
        }
        Play(90);
        float[] red = (float[])Get("redSeat"),
            green = (float[])Get("greenSeat");
        expect(red[0] == 1 && red[1] == 1 && red[2] == 1 && red[3] == 0, "die roten Tiere sitzen nicht unter den Teilen");
        expect(green[0] + green[1] + green[2] + green[3] == 0, "grüne Tiere sitzen, obwohl Teile fehlen");
        shot("bug0_red", Front(1.9f), Screen() + Vector3.up * .15f);
        shot("bug0_close", Front(.75f) - Vector3.up * .25f, Screen() - Vector3.up * .12f);
        Set("craftAct", 0);
        Set("partsHave", 1);
        bool crossed = false,
            together = false;
        for (int i = 0; i < 24; i++)
        {
            Play(12);
            crossed |= red[0] > 0 && green[0] > 0 && red[0] < 1 && green[0] < 1;
            together |= red[0] > .6f && green[0] > .6f;
            if (i == 5 || i == 8 || i == 11)
                shot("bug1_swap" + i, Front(1.9f), Screen() + Vector3.up * .15f);
        }
        expect(crossed && !together, "Rot und Grün wechseln den Platz nicht im Flug");
        expect(red[0] == 0 && green[0] == 1, "das grüne Tier übernimmt den Platz nicht");
        expect(red[1] == 1 && green[1] == 0, "ein unbeteiligtes Tier hat den Platz gewechselt");
        shot("bug2_green", Front(1.9f), Screen() + Vector3.up * .15f);
        shot("bug2_close", Front(.75f) - Vector3.up * .25f, Screen() - Vector3.up * .12f);
        // Zu weit weg wechselt niemand, sonst sähe die Figur es nicht
        Vector3 bench = Screen();
        Call("WarpTo", bench.x + 20, bench.z, 0);
        Set("partsHave", 3);
        Play(200);
        expect(red[1] == 1, "der Wechsel läuft ab, bevor die Figur da ist");
        var colors = new System.Collections.Generic.HashSet<Color>((Color[])Get("CarrierColors"));
        expect(colors.Count == ((Color[])Get("CarrierColors")).Length, "zwei Träger haben dieselbe Farbe");
        shot("bug3_night", Front(2.2f), Screen() + Vector3.up * .15f);
        Set("partsHave", 0);
        Call("ResetTale");
    }

    static void CheckCourtAnimals(Action<bool, string> expect, Action<string, Vector3?, Vector3> shot)
    {
        Call("JumpToRealm");
        Play(30);
        object frog = Folk(7),
            badger = Folk(8);
        expect(frog != null && badger != null, "Frosch oder Dachs fehlt in der Burg");
        Vector3 At(object f) => (Vector3)Of(f, "at");
        void Around(string name, object f, float turn, float far, float high)
        {
            float way = (float)Of(f, "dir") + turn;
            Vector3 at = At(f) + Vector3.up * high;
            shot(name, at + new Vector3(far * Mathf.Sin(way), .25f, far * Mathf.Cos(way)), at);
        }
        Vector3 smithPlace = At(badger);
        Call("WarpToCourt", 0);
        float highest = 0;
        for (int i = 0; i < 12; i++)
        {
            Play(24);
            highest = Mathf.Max(highest, (float)Get("bardSong"));
            if (i == 3 || i == 5)
                Around("frog" + i, frog, i == 3 ? .1f : .75f, 2.3f, 1);
        }
        expect(highest > 0, "der Frosch spielt nicht");
        shot("frog_own", null, default);
        Around("frog_side", frog, 1.7f, 2.2f, 1);
        Around("frog_head", frog, .3f, 1.1f, 1.45f);
        Call("WarpTo", 4000f - 9f, -14f, 0);
        int blows = 0;
        float before = 0;
        for (int i = 0; i < 270; i++)
        {
            Play(3);
            float heat = (float)Get("smithHeat");
            if (heat > before)
            {
                blows++;
                if (blows == 2)
                {
                    Around("badger_hit", badger, .9f, 2.5f, 1);
                    Around("badger_front", badger, -.4f, 2.6f, 1);
                }
            }
            if (blows == 3 && heat > .1f && heat < .16f)
                Around("badger_raise", badger, .9f, 2.5f, 1);
            before = heat;
        }
        expect(blows >= 4, "der Schmied schlägt nur " + blows + "-mal");
        expect(Vector3.Distance(At(badger), smithPlace) < .3f, "der Schmied verlässt seinen Platz");
        Around("badger_head", badger, .4f, 1.2f, 1.45f);
        Around("badger_smithy", badger, .5f, 5, 1);
        // Gegenangriff wie bei allen Bewohnern, danach kehren beide zurück
        foreach (object f in new[] { frog, badger })
        {
            Vector3 home = At(f);
            Call("WarpTo", home.x + 1.2f, home.z + 1.2f, 0);
            Call("StrikeFolk", f, home + Vector3.up);
            expect((int)Of(f, "counter") != 0, "Schlag gegen Art " + Of(f, "kind") + " bleibt ohne Antwort");
            Play(60);
            Around("counter" + Of(f, "kind"), f, .8f, 2.6f, 1);
            Call("WarpTo", 4000f, 13f, 0);
            Play(1500);
            expect((int)Of(f, "counter") == 0 && Vector3.Distance(At(f), home) < .3f, "Art " + Of(f, "kind") + " kehrt nicht zurück");
        }
        // Schnecke
        Vector3 Snail() => (Vector3)Get("snailAt");
        Vector3 start = Snail();
        Call("WarpToCourt", 2);
        Play(120);
        expect((float)Get("snailIn") == 0, "die Schnecke erschrickt ohne Grund");
        void Beside(string name, float turn, float far)
        {
            float way = (float)Get("snailDir") + turn;
            Vector3 at = Snail() + Vector3.up * .8f;
            shot(name, at + new Vector3(far * Mathf.Sin(way), .6f, far * Mathf.Cos(way)), at);
        }
        Beside("snail_front", .5f, 3.2f);
        Beside("snail_side", 1.57f, 3.4f);
        Beside("snail_back", 2.6f, 3.4f);
        shot("snail_own", null, default);
        Call("StrikeSnail", Snail() + Vector3.up);
        Play(60);
        expect((float)Get("snailIn") > .95f, "die Schnecke versteckt sich nicht");
        Beside("snail_hidden", .5f, 3.2f);
        Play(1100);
        expect((float)Get("snailIn") == 0, "die Schnecke bleibt im Haus");
        Call("WarpTo", 4000f, 30f, 0);
        Play(1800);
        float gone = Vector3.Distance(Snail(), start);
        expect(gone > 1, $"die Schnecke kriecht nur {gone:0.0} m");
        float edge = float.MaxValue;
        foreach (Vector2 stop in (Vector2[])Get("SnailWay"))
            edge = Mathf.Min(edge, -(float)Call("RealmEdge", 4000 + stop.x, stop.y));
        expect(edge > .8f, $"der Weg der Schnecke führt bis {edge:0.0} m an den Graben");
        Call("ResetStory");
        Call("LeaveRealm");
        Set("dragonAct", 0);
    }
}
