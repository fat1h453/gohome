using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Teil von FernGear: Bilder zu Inuit, Gesichtern, Powerup, Kugelfisch, Gemälde und Folterszene.
/// FERN_ONLY=inuit,faces,...
/// </summary>
public static partial class FernGear
{
    /// <summary>
    /// Aus CheckSaga: Fuchs und Eidechse holen die laufende Figur ein, Schneebälle schaden Wintertieren nicht, Augen
    /// leuchten nur nachts, die Reise zu den Bossen, die Angel als Handgegenstand, Gemälde und Eiszelle.
    /// </summary>
    static void CheckActs(Action<bool, string> expect)
    {
        const float dt = 1f / 90;
        Call("ResetStory");
        Set("state", 1);
        Set("ending", 0);
        // Verfolgung: gebissen, dann mit vollem Tempo geradeaus weg
        foreach (string id in new[] { "fox", "lizard" })
        {
            Call("ReviveAll");
            object hunter = null;
            foreach (object e in Creatures)
                if (hunter == null && (string)Of(e, "id") == id)
                    hunter = e;
                else
                    Put(e, "health", 0f);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand((float)Of(hunter, "x") + 2, (float)Of(hunter, "z"));
            Put(hunter, "angry", true);
            Put(hunter, "hunt", (float)Of(cfg, "huntTime"));
            int bites = 0;
            float run = 0,
                gap = 0,
                heading = (float)Get("yaw");
            for (int i = 0; i < 90 * 9; i++)
            {
                Set("life", 100f);
                Set("invul", 0f);
                float wind = (float)Of(hunter, "wind"),
                    far = Mathf.Sqrt(
                        Mathf.Pow((float)Get("x") - (float)Of(hunter, "x"), 2)
                            + Mathf.Pow((float)Get("z") - (float)Of(hunter, "z"), 2)
                    );
                Call("InputFrame", 0f, 1f, 0f, 0f, true, false, false, false, false, false, false);
                Call("Sim", dt);
                run = Mathf.Max(run, new Vector2((float)Get("u"), (float)Get("w")).magnitude);
                gap = Mathf.Max(gap, far);
                // Ein Biss, der trifft: Ausholen zu Ende und die Figur in Reichweite
                if (wind > 0 && (float)Of(hunter, "wind") <= 0 && far < 2.2f)
                    bites++;
            }
            Debug.Log(
                $"FernActs: {id}: Tempo der Figur {run:0.0} m/s, größter Abstand {gap:0.0} m, {bites} Bisse im Laufen"
            );
            expect(run > 3.5f, "die Figur läuft bei der Verfolgung nicht");
            expect(
                bites > 0,
                $"{id} erreicht die weglaufende Figur nicht, größter Abstand {gap:0.0} m"
            );
        }
        Call("ReviveAll");
        // Schneebälle
        expect((float)Call("SnowballDamage", 3) == 0, "Schneebälle schaden Wintertieren");
        expect((float)Call("SnowballDamage", 0) > 0, "Schneebälle schaden im Dschungel nicht");
        // Handgegenstände: Fäuste, Handschuh, Angel im Kreis
        Set("laser", true);
        Set("rod", true);
        Set("gloveOn", false);
        Set("rodInHand", false);
        var order = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < 3; i++)
        {
            Set("swapReady", 0f);
            Call("Wield", Call("NextItem", 1, true));
            order.Add(Get("rodInHand") + "/" + Property("GloveWorn"));
        }
        expect(
            order.Count == 3,
            "das Mausrad erreicht nicht Fäuste, Handschuh und Angel: " + string.Join(" ", order)
        );
        // Eiszelle: Rückkehr vom Gorillaplaneten, Spielstand, kein Inuit zu Hause
        Set("inuitJailed", false);
        Call("JailInuit");
        expect(!(bool)Property("InuitHome"), "der Inuit ist gefangen und trotzdem zu Hause");
        Call("StoreMoment");
        object saved = typeof(Fernlicht).GetMethod("ReadSession", Any).Invoke(null, null);
        expect((bool)Of(saved, "inuitJailed"), "die Gefangenschaft steht nicht im Spielstand");
        Call("JumpToPrison");
        for (int i = 0; i < 90 * 4; i++)
            Call("Sim", dt);
        object king = Person(3, 4),
            torch = Person(1, 5);
        expect(torch != null, "der Büffel mit dem Feuerbaum fehlt");
        expect((float)Of(king, "seat") > .95f, "der König sitzt bei der Folter nicht");
        expect((bool)Get("jailSeen"), "die Figur bemerkt den Inuit nicht");
        Call("LeaveRealm");
        Set("inuitJailed", false);
        // Direkt zu den vier Bossen
        foreach (int kind in new[] { 31, 32, 33, 34 })
        {
            Call("WarpToBoss", kind);
            float near = 999;
            foreach (object e in Creatures)
                if ((int)Of(e, "kind") == kind)
                    near = Mathf.Min(
                        near,
                        Vector2.Distance(
                            new Vector2((float)Of(e, "x"), (float)Of(e, "z")),
                            new Vector2((float)Get("x"), (float)Get("z"))
                        )
                    );
            expect(near < 30, $"die Reise zum Boss {kind} endet {near:0} m entfernt");
        }
    }

    /// <summary>Nur CheckActs in einer frischen Welt, für den schnellen Lauf zwischendurch.</summary>
    public static void CheckActsAlone()
    {
        Action restore = FernCheck.BackupSave();
        int wrong = 0;
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernActs").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            Set("state", 1);
            Call("Spawn");
            CheckActs(
                (fine, text) =>
                {
                    if (fine)
                        return;
                    wrong++;
                    Debug.Log("FernActs: FEHLER " + text);
                }
            );
            CheckPainting();
        }
        finally
        {
            restore();
        }
        Debug.Log($"FernActs: {wrong} Fehler");
        if (wrong > 0)
            UnityEditor.EditorApplication.Exit(1);
    }

    /// <summary>Gemälde: Kleidung vom Schleudern, nicht die von jetzt. Das Malen darf den Spielstand nicht verändern.</summary>
    static void CheckPainting()
    {
        void expect(bool fine, string text)
        {
            if (!fine)
                throw new Exception("FernActs: " + text);
        }
        Set("coat", true);
        Call("KeepPortraitOutfit");
        object dressed = Get("portraitOutfit");
        Set("coat", false);
        float at = (float)Get("x"),
            time = (float)Get("clock");
        expect((bool)Call("PreparePortrait"), "das Gemälde lässt sich nicht malen");
        expect(
            (float)Get("x") == at && (float)Get("clock") == time && !(bool)Get("coat"),
            "das Malen verändert den Spielstand"
        );
        expect(Equals(Get("portraitOutfit"), dressed), "das Malen vergisst die Kleidung");
        Set("portraitOutfit", -1);
    }

    /// <summary>Eiszelle, Büffel mit Feuerbaum, König, Königin und Banner.</summary>
    static void ShowPrison()
    {
        Set("ending", 5);
        Call("JumpToPrison");
        Play(200);
        strip.Add(Pixels(CellWidth, CellHeight));
        const float z = -9;
        Eye(1.5f, 3.4f, z + 8.5f, -1.6f, 3, z - 3);
        Eye(-1.2f, 2.6f, z + 3.4f, -2.6f, 2.7f, z);
        Eye(-5.4f, 2.4f, z + 4, -5, 2.1f, z);
        Portrait(Person(1, 5), -.9f, 3, 1.3f);
        Portrait(Person(3, 4), -.5f, 2.6f, 1.5f);
        Portrait(Person(3, 4), 1.3f, 3, 1.4f);
        Portrait(Person(4, 4), .4f, 2.6f, 1.5f);
        Portrait(Person(4, 4), -1.3f, 3, 1.4f);
        Eye(1, 3.2f, z + 1.5f, .8f, 4, z - 5);
        Eye(.95f, 4.6f, z - 1.6f, .95f, 4.9f, z - 6);
        Portrait(Person(3, 4), .3f, 1.5f, 1.1f);
        Portrait(Person(3, 4), 1.1f, 1.7f, 1);
        Portrait(Person(3, 4), -1.1f, 1.7f, 1);
        Portrait(Person(4, 4), .5f, 1.7f, 1);
        Eye(-.5f, 1.7f, z - 3.9f, -.8f, 1.3f, z - 4.9f);
        Eye(-.1f, 1.8f, z - 4.3f, -.8f, 1.3f, z - 4.9f);
        for (int i = 0; i < 3; i++)
        {
            Play(110);
            Eye(.8f, 2.8f, z + 5, -2.8f, 2.4f, z - 1);
        }
    }

    /// <summary>Kraftmoment des Gorillas nach der Eisbanane.</summary>
    static void ShowPower()
    {
        Set("ending", 4);
        Call("RestGorilla");
        object ape = Beast(Gorilla);
        Stand((float)Of(ape, "x") + 9, (float)Of(ape, "z") + 1);
        Play(20);
        Set("apeIce", false);
        Set("apeIceGrown", 0f);
        Set("apeEating", 0f);
        foreach (
            int wait in new[]
            {
                60,
                120,
                110,
                40,
                50,
                45,
                60,
                50,
                35,
                14,
                8,
                10,
                14,
                30,
                60,
                70,
                60,
                100,
            }
        )
        {
            Play(wait);
            float turn = (float)Of(ape, "dir") + .45f,
                b = (float)Of(ape, "x"),
                c = (float)Of(ape, "z"),
                floor = (float)Of(ape, "y");
            Eye(
                b - 4000 + 5.2f * Mathf.Sin(turn),
                floor + 2,
                c + 5.2f * Mathf.Cos(turn),
                b - 4000,
                floor + 1.7f,
                c
            );
            if (wait != 60 && wait != 70)
                continue;
            for (int k = 0; k < 3; k++)
                Eye(
                    b - 4000 + 3.4f * Mathf.Sin(turn - .9f + .9f * k),
                    floor + 2.3f,
                    c + 3.4f * Mathf.Cos(turn - .9f + .9f * k),
                    b - 4000,
                    floor + 1.8f,
                    c
                );
        }
    }

    /// <summary>Fahrt durch den Schlund bis in das nächste Becken, alle 0,2 s ein Bild.</summary>
    static void ShowGulp()
    {
        Set("boots", true);
        Call("JumpToStory", 4);
        Set("storyTime", 7.3f);
        Until(.3f, () => false);
        Set("x", 4004f);
        Set("z", 1700f + 222);
        Set("dir", 0f);
        Set("yaw", 0f);
        Until(6, () => (int)Get("story") == 6);
        for (int i = 0; i < 27; i++)
        {
            Play(i < 6 ? 18 : 12);
            strip.Add(Pixels(CellWidth, CellHeight));
        }
        Debug.Log("FernGear: Runde " + Get("seaRound") + ", Schwarz " + Get("storyBlack"));
    }

    static void ShowInuit()
    {
        float a = (float)Get("nx"),
            c = (float)Get("nz");
        Set("coat", true);
        Set("screenEffects", 0f);
        Set("inuitJailed", false);
        Stand(a + 4, c + 4);
        Play(90);
        var host = (Vector3)Call("HostAt");
        (a, c) = (host.x, host.z);
        void Around(float turn, float far, float high, float middle)
        {
            float face = (float)Get("guardYaw") + turn,
                floor = (float)Call("H", a, c);
            Eye(
                a - 4000 + far * Mathf.Sin(face),
                floor + high,
                c + far * Mathf.Cos(face),
                a - 4000,
                floor + middle,
                c
            );
        }
        Around(.5f, 2.2f, 1.4f, 1);
        Around(1.57f, 2.2f, 1.2f, 1);
        Around(-.8f, 2.2f, 1.4f, 1);
        Set("guardBlend", 1f);
        Around(1.57f, 2.2f, 1.4f, 1.1f);
        Around(.6f, 2.2f, 1.4f, 1.1f);
        Set("guardBlend", 0f);
        Around(2.6f, 14, 3, 3);
    }

    /// <summary>König und Adel: im Gehen, im Stand und auf dem Thron, je von vorne, der Seite und hinten.</summary>
    static void ShowFoxes()
    {
        InCastle(0, -9.5f, 3.14f);
        Play(120);
        object king = Person(3, 4),
            noble = Person(2, 0);
        Portrait(king, .5f, 2.6f, 1.4f);
        Portrait(king, 1.3f, 2.6f, 1.2f);
        Portrait(king, -1.2f, 2.6f, 1.2f);
        InCastle(3, 24, 3.14f);
        foreach (object f in (IList)Get("knightFolk"))
            Put(f, "wait", 0f);
        for (int i = 0; i < 6; i++)
        {
            Play(i == 0 ? 90 : 9);
            Portrait(noble, 1.4f, 2.2f, 1);
        }
        Portrait(noble, .3f, 2.2f, 1.2f);
        Portrait(noble, 2.7f, 2.2f, 1.2f);
        Play(80);
        for (int i = 0; i < 7; i++)
        {
            Play(i < 6 ? 11 : 1);
            Portrait(king, i < 6 ? 1.4f : 2.7f, 2.6f, 1.2f);
        }
    }

    /// <summary>Nur die Kopfmodelle, groß und ohne Umgebung: je zwei Tiere in einer Zelle, von schräg vorne.</summary>
    static void ShowHeads()
    {
        var meshes = (System.Collections.Generic.Dictionary<string, Mesh>)Get("meshes");
        Material plain = ((Material[])Get("materials"))[0];
        float a = (float)Get("x") - 4000,
            b = (float)Get("y") + 40,
            c = (float)Get("z");
        var names = new System.Collections.Generic.List<string>();
        foreach (string name in meshes.Keys)
            if (
                (name.EndsWith("Head") || name.EndsWith("Face") || name.StartsWith("face"))
                && name != "bikeHead"
            )
                names.Add(name);
        names.Sort();
        Debug.Log("FernActs: " + string.Join(" ", names));
        for (int i = 0; i < names.Count; i += 2)
        {
            var shown = new System.Collections.Generic.List<GameObject>();
            for (int k = i; k < Mathf.Min(i + 2, names.Count); k++)
            {
                Mesh mesh = meshes[names[k]];
                var item = new GameObject(names[k], typeof(MeshFilter), typeof(MeshRenderer));
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                item.GetComponent<MeshRenderer>().sharedMaterial = plain;
                float size = 1.15f / Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.x);
                Quaternion turn = Quaternion.Euler(
                    0,
                    180 + (names[k].StartsWith("face") ? -18 : 38) * (k % 2 == 0 ? 1 : -1),
                    0
                );
                item.transform.SetPositionAndRotation(
                    new Vector3(a + 4000 + (k % 2 == 0 ? -.62f : .62f), b, c)
                        - turn * mesh.bounds.center * size,
                    turn
                );
                item.transform.localScale = Vector3.one * size;
                shown.Add(item);
            }
            Eye(a, b + .25f, c - 2.1f, a, b, c);
            foreach (GameObject item in shown)
                UnityEngine.Object.DestroyImmediate(item);
        }
    }

    /// <summary>Gesicht jedes Tiers von vorne und von der Seite, dazu die Spielfigur.</summary>
    static void ShowFaces()
    {
        Set("ending", 0);
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (object e in Creatures)
        {
            string id = (string)Of(e, "id");
            if (id == "fish" || id == "shark" || !seen.Add(id))
                continue;
            Set("dayMode", (int)Of(e, "kind") >= 31 ? 2 : 1);
            Set("daylight", (int)Of(e, "kind") >= 31 ? 0f : 1f);
            Stand((float)Of(e, "ox") + 9, (float)Of(e, "oz"));
            Play(3);
            Put(e, "health", 5f);
            if (Of(e, "night") != null)
            {
                Put(Of(e, "night"), "here", true);
                Put(Of(e, "night"), "shown", 1f);
            }
            var kind = Of(e, "id").ToString();
            object species = typeof(Fernlicht)
                .GetMethod("SpeciesOf", Any)
                .Invoke(game, new[] { e });
            float mouth = (float)Of(species, "mouthY"),
                front = (float)Of(species, "mouthForward");
            foreach (float turn in new[] { .35f, 1.2f })
            {
                float face = (float)Of(e, "dir"),
                    x = (float)Of(e, "x") + front * .7f * Mathf.Sin(face),
                    y = (float)Of(e, "y") + mouth + (kind == "wasp" ? -mouth : 0),
                    z = (float)Of(e, "z") + front * .7f * Mathf.Cos(face),
                    far = 1.1f + front * .7f;
                Eye(
                    x - 4000 + far * Mathf.Sin(face + turn),
                    y + .25f,
                    z + far * Mathf.Cos(face + turn),
                    x - 4000,
                    y,
                    z
                );
            }
            Debug.Log("FernActs: Gesicht " + id);
        }
        Set("dayMode", 1);
        Set("daylight", 1f);
    }
}
