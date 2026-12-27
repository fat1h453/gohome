using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prüft und zeigt die Spielfigur: Gesichtsausdrücke, Kleidung, LEDs, Brustanzeige und zufälliger Start im Editor.
/// FernCheck.Run ruft Check auf. Bilder: -executeMethod FernFigure.Run mit FERN_OUT = Zielordner.
/// </summary>
public static class FernFigure
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static Fernlicht game;

    /// <summary>Regeln: HP-Schwellen, vollständige Modelle, kaputte LEDs, wechselnde Figur zu Beginn.</summary>
    internal static void Check(Fernlicht world, Action<bool, string> expect)
    {
        game = world;
        void Expect(bool ok, string text) => expect(ok, "Figur: " + text);
        object cfg = Get("cfg");
        Set("characterEditorOpen", false);
        Set("state", 1);

        // Ausdruck an den Schwellen, mit etwas Spielraum bei der Erholung
        Set("maxLife", 160f);
        Stage(1f, 0, "voll");
        Stage(.76f, 0, "knapp über der ersten Schwelle");
        Stage(.74f, 1, "unter der ersten Schwelle");
        Stage(.76f, 1, "erholt, aber noch im Spielraum");
        Stage(.78f, 0, "erholt");
        Stage(.44f, 2, "unter der zweiten Schwelle");
        Stage(0, 3, "tot");
        Stage(.21f, 3, "kritisch, noch im Spielraum");
        Stage(.3f, 2, "wieder verletzt");
        Put(cfg, "faceHurt", 1f);
        Stage(1f, 1, "Schwelle 100 %");
        Put(cfg, "faceHurt", .5f);
        Stage(1f, 0, "Schwelle geändert");
        Put(cfg, "faceHurt", .75f);
        Put(cfg, "facePreview", 3f);
        Stage(1f, 2, "festgehalten");
        Put(cfg, "facePreview", 0f);
        Set("maxLife", 100f);
        void Stage(float share, int want, string when)
        {
            Set("life", share * (float)Get("maxLife"));
            Call("UpdateFace");
            Expect(
                (int)Get("faceStage") == want,
                when + ": Stufe " + Get("faceStage") + " statt " + want
            );
        }

        // Jede Kombination hat alle Teile
        var meshes = (IDictionary)Get("meshes");
        if (meshes.Count == 0) // FernCheck legt Welten ohne Modelle an
            Call("LoadMeshes", Resources.Load<TextAsset>("PlayerModels").bytes);
        foreach (
            string list in new[]
            {
                "FaceModels",
                "JacketModels",
                "UpperModels",
                "ForeModels",
                "ThighModels",
                "ShinModels",
                "FootModels",
                "HarnessModels",
                "SleeveModels",
            }
        )
        foreach (string id in (string[])Get(list))
            Expect(meshes.Contains(id), "Modell " + id + " fehlt");
        foreach (
            string id in new[]
            {
                "chestCO2",
                "newGearMast",
                "newGearHover",
                "polarHood",
                "tear10",
                "tear11",
                "tear12",
            }
        )
            Expect(meshes.Contains(id), "Modell " + id + " fehlt");

        // LEDs: drei tot, die übrigen flackern unregelmäßig
        var levels = (float[])Get("ledLevels");
        var lowest = new float[levels.Length];
        var highest = new float[levels.Length];
        for (int i = 0; i < levels.Length; i++)
            lowest[i] = 9;
        float clock = (float)Get("clock");
        for (int step = 0; step < 90 * 60; step++)
        {
            Set("clock", step / 90f);
            Call("UpdateLeds");
            for (int i = 0; i < levels.Length; i++)
            {
                lowest[i] = Mathf.Min(lowest[i], levels[i]);
                highest[i] = Mathf.Max(highest[i], levels[i]);
            }
        }
        Set("clock", clock);
        int dead = 0;
        for (int i = 0; i < levels.Length; i++)
        {
            dead += highest[i] <= 0 ? 1 : 0;
            Expect(
                highest[i] <= 0 || highest[i] > .3f && lowest[i] < highest[i] * .5f,
                $"LED {i} flackert nicht, {lowest[i]} bis {highest[i]}"
            );
        }
        Expect(dead == 3, dead + " statt 3 tote LEDs");

        // Drehen im Editor: ganze Umdrehungen bleiben im Bereich, das Tempo ist einstellbar
        Set("turnAngle", 0f);
        Call("TurnFigure", 1f);
        Expect(Mathf.Abs((float)Get("turnAngle") - 1) < .001f, "Figur dreht sich nicht");
        Put(cfg, "lookDrag", 2f);
        Call("TurnFigure", -1f);
        Expect(
            Mathf.Abs((float)Get("turnAngle") - (2 * Mathf.PI - 1)) < .001f,
            "Drehtempo wirkt nicht"
        );
        Put(cfg, "lookDrag", 1f);

        // Zufällige Figur: nie zweimal hintereinander fast dieselbe, alle Möglichkeiten kommen vor
        string[] traits =
        {
            "characterGender",
            "characterSkinTone",
            "characterHairStyle",
            "characterHairTone",
            "characterHeadwear",
            "characterPack",
        };
        var seen = new HashSet<string>();
        var before = new int[traits.Length];
        for (int round = 0; round < 400; round++)
        {
            Call("RandomizeLook");
            int different = 0;
            for (int i = 0; i < traits.Length; i++)
            {
                int value = (int)Get(traits[i]);
                different += value != before[i] ? 1 : 0;
                before[i] = value;
                seen.Add(traits[i] + value);
            }
            Expect(
                round == 0 || different >= 3,
                "nur " + different + " Merkmale anders als zuletzt"
            );
        }
        Expect(
            seen.Count == 2 + 6 + 6 + 6 + 1 + 6,
            "Zufall nutzt " + seen.Count + " statt 27 Möglichkeiten"
        );
        Put(cfg, "randomLook", 0f);
        Call("RandomizeLook");
        for (int i = 0; i < traits.Length; i++)
            Expect((int)Get(traits[i]) == before[i], "ausgeschalteter Zufall ändert " + traits[i]);
        Put(cfg, "randomLook", 1f);
        Set("life", 100f);
    }

    /// <summary>Bilder der Figur von allen Seiten, Nahaufnahmen und eine Bildfolge der LEDs.</summary>
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            game = new GameObject("FernFigure").AddComponent<Fernlicht>();
            Call("Awake");
            object cfg = Get("cfg");
            Set("characterEditorOpen", true);
            Set("state", 0);
            Set("daylight", 1f);
            Set("dayMode", 1);
            Set("maxLife", 100f);

            for (int gender = 0; gender < 2; gender++)
            {
                var sheet = new Sheet(5, 2, 380, 640);
                Wear(gender, gender == 0 ? 1 : 3, gender == 0 ? 0 : 5, gender == 0 ? 0 : 1, 0);
                for (int suit = 0; suit < 2; suit++)
                    foreach (float turn in new[] { .35f, Mathf.PI, 1.5708f, -1.5708f, 2.5f })
                        sheet.Shoot(new Vector3(0, .98f, 0), 3.3f, 0, turn, suit);
                sheet.Save(Path.Combine(target, "figur" + gender + ".png"));
            }

            // Ausrüstung aus der Nähe. Zeile 1 Startkleidung, Zeile 2 Winteranzug
            var near = new Sheet(6, 2, 420, 420);
            Wear(0, 1, 0, 0, 0);
            for (int suit = 0; suit < 2; suit++)
            {
                Set("life", suit == 0 ? 62f : 14f);
                near.Shoot(new Vector3(0, .95f, .15f), .75f, .1f, .1f, suit); // Gürtel
                near.Shoot(new Vector3(-.36f, .98f, .1f), .55f, .15f, .95f, suit); // Bedienfeld links
                near.Shoot(new Vector3(0, 1.25f, .15f), .7f, .05f, .1f, suit); // Brustanzeige
                near.Shoot(new Vector3(.1f, 1.66f, -.36f), .75f, .2f, 2.7f, suit); // Antenne
                near.Shoot(new Vector3(0, .15f, 0), .9f, .35f, .5f, suit); // Stiefel
                near.Shoot(new Vector3(0, 1.3f, 0), 1.3f, .25f, 2.6f, suit); // Rücken
            }
            near.Save(Path.Combine(target, "nah.png"));

            // Ausdrücke unter der Haube und mit anderer Haut
            var faces = new Sheet(4, 4, 420, 420);
            for (int row = 0; row < 4; row++)
            {
                Wear(row % 2, row * 2 % 6, row == 0 ? 3 : row, row + 1, 0);
                for (int stage = 1; stage <= 4; stage++)
                {
                    Put(cfg, "facePreview", (float)stage);
                    faces.Shoot(new Vector3(0, 1.66f, .1f), 1.05f, .02f, .15f - .1f * row, row / 2);
                }
            }
            faces.Save(Path.Combine(target, "gesichter.png"));

            // Risse im Winteranzug je Stufe, vorne und hinten
            var rips = new Sheet(4, 2, 420, 560);
            Wear(1, 1, 1, 1, 0);
            foreach (float turn in new[] { .5f, 2.5f })
                for (int stage = 1; stage <= 4; stage++)
                {
                    Put(cfg, "facePreview", (float)stage);
                    rips.Shoot(new Vector3(0, 1.2f, 0), 2, .05f, turn, 1);
                }
            rips.Save(Path.Combine(target, "risse.png"));
            Put(cfg, "facePreview", 0f);

            // Bildfolge der LEDs bei Nacht, ein Bild alle 0,13 Sekunden
            var leds = new Sheet(6, 5, 380, 190);
            Set("daylight", 0f);
            Set("dayMode", 2);
            Wear(0, 1, 0, 0, 0);
            float clock = 40;
            for (int i = 0; i < 30; i++)
            {
                Set("clock", clock += .13f);
                leds.Shoot(new Vector3(0, .95f, .15f), .5f, .1f, .1f, 0);
            }
            leds.Save(Path.Combine(target, "leds.png"));
            ShootMoves(target);
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Gehen, Rennen und Gesten im Spiel, je Zeile ein Anzug.</summary>
    static void ShootMoves(string target)
    {
        Set("characterEditorOpen", false);
        UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
        Call("RebuildWorld", 42);
        Set("dayMode", 1);
        Set("daylight", 1f);
        var sheet = new Sheet(6, 4, 330, 440);
        for (int row = 0; row < 4; row++)
        {
            int suit = row / 2;
            Set("coat", suit == 1);
            Set("ropes", 0);
            Set("laser", false);
            Wear(row / 2, 1, 1, 0, 0);
            Set("state", 1);
            Set("safeX", 6f);
            Set("safeZ", -14f);
            Set("safeYaw", 0f);
            Call("Spawn");
            Set("fade", 0f);
            Set("bodyClock", -1f);
            Go(.4f, 0, false);
            if (row % 2 == 0)
            {
                Go(1, 1, false);
                for (int i = 0; i < 3; i++, Go(.12f, 1, false))
                    Take(1.3f);
                Go(.8f, 1, true);
                for (int i = 0; i < 3; i++, Go(.1f, 1, true))
                    Take(i == 1 ? 2.6f : 1.3f);
            }
            else
            {
                Set("ropeAX", (float)Get("x") + .5f);
                Set("ropeAZ", (float)Get("z") + .1f);
                Set("ropes", 1); // Aufheben
                for (int i = 0; i < 3; i++)
                {
                    Go(.27f, 0, false);
                    Take(-.7f);
                }
                Go(1.2f, 0, false);
                Set("laser", true); // Handschuh anziehen
                for (int i = 0; i < 3; i++)
                {
                    Go(.5f, 0, false);
                    Take(.4f);
                }
            }

            void Go(float seconds, float side, bool run)
            {
                for (float t = 0; t < seconds; t += 1f / 60)
                {
                    Call(
                        "InputFrame",
                        side,
                        0f,
                        0f,
                        0f,
                        run,
                        false,
                        false,
                        false,
                        false,
                        false,
                        false
                    );
                    Set("life", 70f);
                    Set("invul", 9f);
                    Call("Tick", 1f / 60);
                    Call(
                        "UpdateBody",
                        (float)Get("x"),
                        (float)Get("y"),
                        (float)Get("z"),
                        (float)Get("dir")
                    );
                    Call("SolveLegs", (float)Get("y"));
                }
            }

            void Take(float turn)
            {
                stand = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
                heading = (float)Get("dir");
                sheet.Shoot(new Vector3(0, .95f, 0), 3.3f, .05f, turn, suit);
            }
        }
        sheet.Save(Path.Combine(target, "haltung.png"));
    }

    static Vector3 stand; // Standort der Figur
    static float heading; // ihre Blickrichtung

    static void Wear(int gender, int skin, int hair, int tone, int headwear)
    {
        Set("characterGender", gender);
        Set("characterSkinTone", skin);
        Set("characterHairStyle", hair);
        Set("characterHairTone", tone);
        Set("characterHeadwear", headwear);
        Call("SetCharacterAppearance");
    }

    /// <summary>Mehrere Aufnahmen auf einem Blatt, von links oben nach rechts unten.</summary>
    class Sheet
    {
        readonly Texture2D page;
        readonly int columns,
            rows,
            width,
            height;
        int count;

        public Sheet(int columns, int rows, int width, int height)
        {
            this.columns = columns;
            this.rows = rows;
            this.width = width;
            this.height = height;
            page = new Texture2D(columns * width, rows * height, TextureFormat.RGB24, false);
        }

        /// <summary>focus = Punkt an der Figur, turn = Kamera um die Figur, 0 = von vorne, positiv = von ihrer linken Seite.</summary>
        public void Shoot(Vector3 focus, float distance, float tilt, float turn, int suit)
        {
            // Die Kamera wandert um die Figur herum
            float flat = distance * Mathf.Cos(tilt),
                look = heading - turn;
            Vector3 at =
                stand
                + Quaternion.Euler(0, heading * Mathf.Rad2Deg, 0) * focus
                + new Vector3(
                    Mathf.Sin(look) * flat,
                    distance * Mathf.Sin(tilt),
                    Mathf.Cos(look) * flat
                );
            Call("Illuminate");
            Call("View", at.x, at.y, at.z, look + Mathf.PI, tilt, 0f, 38f);
            Call("Obj", "sky", at.x, at.y, at.z, 0f, 1f);
            Call("Person", stand.x, stand.y, stand.z, heading, suit, false);
            Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
            var camera = (Camera)Get("viewCamera");
            var screen = new RenderTexture(width * 2, height * 2, 24);
            var small = new RenderTexture(width, height, 0);
            camera.targetTexture = screen;
            camera.aspect = width / (float)height;
            camera.Render();
            camera.targetTexture = null;
            Graphics.Blit(screen, small); // doppelte Auflösung verkleinert, glättet die Kanten
            RenderTexture.active = small;
            int x = count % columns * width,
                y = (rows - 1 - count / columns) * height;
            page.ReadPixels(new Rect(0, 0, width, height), x, y);
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(screen);
            UnityEngine.Object.DestroyImmediate(small);
            count++;
        }

        public void Save(string file)
        {
            File.WriteAllBytes(file, page.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(page);
            Debug.Log("FernFigure: " + Path.GetFileName(file));
        }
    }

    static FieldInfo Field(object target, string name) =>
        target.GetType().GetField(name, Any)
        ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Get(string field) => Field(game, field).GetValue(game);

    static void Set(string field, object value) => Field(game, field).SetValue(game, value);

    static void Put(object target, string field, float value) =>
        Field(target, field).SetValue(target, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
