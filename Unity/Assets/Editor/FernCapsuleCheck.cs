using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Prüft Kapselroboter, Start aus dem Figureneditor und Bruchlandung. Einzeln und stumm im Batchmodus:
// -executeMethod FernGear.CheckCapsuleAlone
// Bilder in 1280 x 800: -executeMethod FernGear.ShowCapsuleAlone mit FERN_OUT = Zielordner
public static partial class FernGear
{
    public static void CheckCapsuleAlone()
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
                Debug.Log("FernCapsule: FEHLER " + description);
            }
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernCapsule").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            var camera = (Camera)Get("viewCamera");
            camera.targetTexture = RenderTexture.GetTemporary(64, 40, 24);

            foreach (string id in new[] { "botShell", "botDoor", "botHead", "botEye", "botSmile", "termFrame", "botPelvis", "botLeg", "botUpper", "botDial", "botTool", "botPinion", "botButton", "grime01", "grime02", "grime03", "grime11", "grime12", "grime13", "scar01", "scar02", "scar03", "scar11", "scar12", "scar13" })
                Require(((IDictionary)Get("meshes")).Contains(id), "Modell fehlt: " + id);
            foreach (string id in new[] { "botDoor", "botServo", "botKey", "botCall", "botCreakA", "botCreakB", "botCreakC", "botMorph", "botSmash", "botSalute" })
                Require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);

            // Der Ablauf endet bei jedem Tempo und jeder Blickrichtung der Figur im Absturz
            foreach (float pace in new[] { 1, .4f, 3 })
            {
                Put(cfg, "botPace", pace);
                OpenEditor();
                Call("TickCapsule", 1f);
                Require((float)Get("launchTime") < 0, "Der Start läuft ohne Knopfdruck los");
                Set("turnAngle", 2.4f);
                Call("LaunchCapsule");
                Tick(.5f);
                float before = (float)Get("launchTime");
                Call("LaunchCapsule");
                Require((float)Get("launchTime") == before && before > 0, "Ein zweiter Druck setzt den Start zurück");
                Require((bool)Get("characterEditorOpen"), "Der Editor endet vor dem Ablauf");
                bool drawn = true;
                float spent = .5f;
                for (int i = 0; (bool)Get("characterEditorOpen") && i < 300; i++, spent += .1f)
                {
                    drawn &= Draws();
                    Tick(.1f);
                }
                Require(drawn, "Ein Bild des Starts bricht ab");
                Require((int)Get("state") == Crash && (float)Get("sceneTime") == 0, "Nach dem Start beginnt kein Absturz");
                Require((float)Get("launchTime") < 0, "Die Startuhr bleibt stehen");
                Require(Mathf.Abs(spent - (float)Property("BotGone") / pace) < .3f, $"Der Start dauert {spent:0.0} s bei Tempo {pace}");
            }
            Put(cfg, "botPace", 1f);

            // Rückwärtssalto: unterwegs steht er kopfüber, die Landung sitzt ohne Sprung auf dem Dach
            (float lowest, float gap) Flight(int flips)
            {
                Put(cfg, "botFlips", (float)flips);
                OpenEditor();
                float docked = (float)Property("BotDocked"),
                    jump = (float)Property("BotJump");
                Matrix4x4 At(float time)
                {
                    Set("launchTime", time);
                    var args = new object[] { Vector3.zero, Matrix4x4.identity, Call("BotIdle"), null };
                    Call("LaunchPose", args);
                    return (Matrix4x4)args[1];
                }
                float low = 1;
                for (float time = jump; time < docked; time += .02f)
                    low = Mathf.Min(low, At(time).MultiplyVector(Vector3.up).normalized.y);
                float jumpGap = Apart(At(docked - .001f), At(docked));
                Set("launchTime", -1f);
                return (low, jumpGap);
            }
            var flip = Flight(1);
            var plain = Flight(0);
            Put(cfg, "botFlips", 1f);
            Require(flip.lowest < -.8f, "Beim Salto steht der Roboter nie kopfüber");
            Require(plain.lowest > -.2f, "Ohne Salto überschlägt er sich trotzdem");
            Require(flip.gap < .05f && plain.gap < .05f, $"Die Landung springt um {flip.gap:0.00}");

            CheckService(Require);
            CheckGearClear(Require);
            CheckFaceMarks(Require);

            // Der direkte Weg der übrigen Prüfungen bleibt offen
            OpenEditor();
            Call("BeginFromCharacterEditor");
            Require((int)Get("state") == Crash && !(bool)Get("characterEditorOpen"), "Der direkte Start fehlt");

            // Bruchlandung: am Ende liegt der linke Arm genau in der Lage des Speicherarms
            var rest = (Matrix4x4)Call("ArmPose");
            Matrix4x4 somewhere = Matrix4x4.TRS(new Vector3(4, 9, -3), Quaternion.Euler(9, 80, 4), Vector3.one);
            foreach (float time in new[] { .4f, 1.25f, 2.1f })
            {
                Put(cfg, "botArmTime", time);
                Require(Apart((Matrix4x4)Call("LostArmPose", somewhere, time + .4f), rest) < .001f, "Der Arm landet daneben");
                Require(Apart((Matrix4x4)Call("LostArmPose", somewhere, time * .3f), rest) > 1, "Der Arm fliegt nicht");
            }
            Put(cfg, "botArmTime", 1.25f);
            // Der Kopf wird zum Speicherterminal: Er beginnt am Hals und endet genau in dessen Lage
            var frame = (Matrix4x4)Call("TerminalPose");
            foreach (float time in new[] { .4f, 1.6f, 2.1f })
            {
                Put(cfg, "botHeadTime", time);
                Require(Apart((Matrix4x4)Call("LostHeadPose", somewhere, time + .01f), frame) < .001f, "Der Kopf landet nicht als Terminal");
                Require(Apart((Matrix4x4)Call("LostHeadPose", somewhere, time * .999f), frame) < .1f, "Der Kopf springt beim Landen");
                Vector3 start = ((Matrix4x4)Call("LostHeadPose", somewhere, 0f)).GetColumn(3),
                    neck = somewhere.MultiplyPoint3x4(new Vector3(0, 3.428f, 0));
                Require(Vector3.Distance(start, neck) < .01f, "Der Kopf löst sich nicht vom Hals");
            }
            Put(cfg, "botHeadTime", 1.6f);
            string stored = string.Join(",", FernCheck.StoredKeys());
            bool fall = true;
            for (int i = 0; i < 400 && (int)Get("state") == Crash; i++)
            {
                if (i % 12 == 0)
                    fall &= Draws();
                Call("Sim", 1f / 60);
            }
            Require(fall, "Ein Bild des Absturzes bricht ab");
            Require((int)Get("state") == 1, "Nach dem Absturz wacht die Figur nicht auf");
            Require(Draws(), "Das erste Bild am Wrack bricht ab");
            Require(Get("savedAt") == null, "Der Start setzt einen Speicherzeitpunkt");
            Require(stored == string.Join(",", FernCheck.StoredKeys()), "Der Start speichert von selbst");
            UnityEngine.Object.DestroyImmediate(game.gameObject);
            Debug.Log($"FernCapsule: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            restore();
        }
    }

    /// <summary>Bilder vom Figureneditor, vom Start, von der Bruchlandung und vom Terminal am Wrack.</summary>
    public static void ShowCapsuleAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        void Keep(string name)
        {
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernCapsule").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            OpenEditor();
            Set("botClock", 1f);
            Set("previewWinter", false);
            Set("characterGender", 0);
            Set("characterHairStyle", 0);
            Keep("editor");
            Set("portrait", true);
            Keep("editor_nah_mann");
            Set("characterGender", 1);
            Set("characterHairStyle", 1);
            Keep("editor_nah_frau");
            Set("previewWinter", true);
            Keep("editor_nah_winter");
            Set("portrait", false);
            Set("previewWinter", false);
            Set("characterGender", 0);
            Set("characterHairStyle", 0);
            // Drehen, Schlag, Mausblick und beide Körperformen
            Call("TickCapsule", .01f);
            for (int i = 0; i < 40; i++)
            {
                Set("turnAngle", (float)Get("turnAngle") + .02f);
                Call("TickCapsule", .02f);
            }
            Keep("editor_dreht");
            // Weg der Hand vom Zahnrad zurück und wieder hin
            for (int i = 0; i < 6; i++)
            {
                Tick(i == 0 ? .5f : .06f);
                Keep("hand_zurueck_" + i);
            }
            Tick(1.5f);
            Set("characterGender", 1);
            Set("characterHairStyle", 1);
            Set("gazeProbe", (Vector2?)new Vector2(.15f, .3f));
            Tick(1);
            Keep("editor_frau_blick_links");
            Set("gazeProbe", (Vector2?)new Vector2(.97f, .95f));
            Tick(1);
            Keep("editor_blick_rechts");
            Call("SmashButton");
            Tick(.02f);
            Keep("schlag_bild_1");
            Tick(.04f);
            Keep("schlag_treffer");
            Tick(.08f);
            Keep("schlag_wackeln");
            Tick(.16f);
            Keep("schlag_zurueck");
            Set("previewWinter", true);
            Set("turnAngle", 3.6f);
            Tick(1.5f);
            Keep("editor_winter_hinten");
            Set("previewWinter", false);
            Keep("editor_hinten");
            Set("editorEdge", .64f); // Fenster auf 1,6-facher Größe
            Keep("editor_grosses_fenster");
            Set("editorEdge", 0f);
            Set("gazeProbe", null);
            Call("LaunchCapsule");
            foreach (float time in new[] { 1, 2.6f, 4.3f, 6.3f, 6.5f, 6.7f, 6.9f, 7.1f, 7.45f, 8, 8.5f })
            {
                Tick(time - (float)Get("launchTime"));
                Keep("start_" + time.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            Call("BeginFromCharacterEditor");
            foreach (float time in new[] { 2.4f, 3.3f, 3.7f, 4.1f, 4.5f, 4.9f, 5.3f, 5.8f })
            {
                while ((int)Get("state") == Crash && (float)Get("sceneTime") < time)
                    Call("Sim", 1f / 90);
                Keep("absturz_" + time.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        finally
        {
            restore();
        }
        ShowFaces(Keep);
        Debug.Log("FernCapsule: Bilder fertig");
    }

    /// <summary>Zahnrad, Werkzeug, Schlagknopf, Mausblick, Bildschirmtext und neue Kleidung.</summary>
    static void CheckService(Action<bool, string> require)
    {
        OpenEditor();
        Set("turnAngle", 6.2f);
        Tick(2);
        float dial = (float)Get("botDial");
        require((float)Get("botDialReach") == 0, "Die Hand ist ohne Drehung am Zahnrad");
        bool drawn = true;
        for (int i = 0; i < 30; i++)
        {
            Set("turnAngle", (float)Get("turnAngle") + .02f); // über den Sprung bei einer vollen Umdrehung hinweg
            Call("TickCapsule", .02f);
            drawn &= i % 6 != 0 || Draws();
        }
        float moved = Mathf.DeltaAngle(dial * Mathf.Rad2Deg, (float)Get("botDial") * Mathf.Rad2Deg);
        require(Mathf.Abs(moved - .6f * Mathf.Rad2Deg) < .5f, $"Zahnrad dreht {moved:0.0} statt 34,4 Grad");
        require((float)Get("botDialReach") == 1, "Das Werkzeug greift beim Drehen nicht");
        Tick(2);
        require((float)Get("botDialReach") == 0, "Das Werkzeug wird nicht wieder zur Hand");

        // Der Schlag trifft sofort, auch wenn die Faust noch vom letzten Klick unterwegs ist
        foreach (float gap in new[] { 2, .06f, .2f, .4f })
        {
            Tick(gap);
            Set("joltTime", 99f);
            Call("SmashButton");
            int steps = 0;
            for (; steps < 60 && (float)Get("joltTime") > 90; steps++)
                Call("TickCapsule", 1f / 60);
            require(steps <= 3, $"Der Schlag trifft erst nach {steps} Bildern");
            drawn &= Draws();
        }
        Put(cfg, "botPunchHit", 0f);
        Tick(1);
        Call("SmashButton");
        require((float)Get("joltTime") == 0, "Ohne Verzögerung trifft der Schlag nicht im selben Bild");
        Put(cfg, "botPunchHit", .04f);
        for (int i = 0; i < 60; i++)
        {
            Call("TickCapsule", .02f);
            drawn &= i % 6 != 0 || Draws();
        }
        require((float)Get("punchTime") < 0, "Der Schlag endet nicht");
        Set("mild", true);
        Set("joltTime", .08f);
        float calm = Apart((Matrix4x4)Call("BotJolt", Vector3.zero), Matrix4x4.identity);
        Set("mild", false);
        float full = Apart((Matrix4x4)Call("BotJolt", Vector3.zero), Matrix4x4.identity);
        require(calm < full * .5f && full > .01f, "Weniger Bewegung dämpft das Wackeln nicht");
        Set("joltTime", 99f);

        // Rechts im Bild ist für den Roboter links
        Set("gazeProbe", (Vector2?)new Vector2(.99f, .5f));
        Tick(1.5f);
        float right = (float)Get("botGazeTurn");
        Set("gazeProbe", (Vector2?)new Vector2(.01f, .5f));
        Tick(1.5f);
        require(right < -.1f && (float)Get("botGazeTurn") > .1f, "Der Kopf folgt dem Zeiger nicht");
        Set("gazeProbe", null);
        Set("usingPad", true);
        Tick(1);
        require((float)Get("botGaze") == 0, "Mit Controller folgt der Kopf weiter dem Zeiger");
        Set("usingPad", false);

        foreach (string text in new[] { "", "...", "Übung 12", new string('W', 90) })
        {
            Call("Texts");
            object entry = ((IDictionary)Get("textByKey"))["look.terminal"];
            System.Reflection.PropertyInfo shown = entry.GetType().GetProperty("Text");
            object kept = shown.GetValue(entry);
            shown.SetValue(entry, text); // gilt nur für diesen Lauf, gespeichert wird nichts
            drawn &= Draws();
            shown.SetValue(entry, kept);
        }
        require(drawn, "Ein Bild des Editors bricht ab");

        var fresh = (IDictionary)Call("FreshDress");
        require(fresh != null && fresh.Count == 71, $"{fresh?.Count} statt 71 neue Kleidungsstücke");
        foreach (DictionaryEntry piece in fresh)
            require(((IDictionary)Get("meshes")).Contains(piece.Key), "Neue Kleidung ohne Gegenstück: " + piece.Key);
        require(Get("dress") == null, "Die neue Kleidung bleibt nach dem Editor an");
    }

    /// <summary>Hand, Werkzeug und Unterarm dürfen das Zahnrad und seinen Ausleger in keinem Bild durchdringen.</summary>
    static void CheckGearClear(Action<bool, string> require)
    {
        var meshes = (IDictionary)Get("meshes");
        var corners = new System.Collections.Generic.Dictionary<string, Vector3[]>();
        foreach (string id in new[] { "armHand", "armFinger", "armThumb", "armFore", "botUpper", "botTool" })
            corners[id] = ((Mesh)meshes[id]).vertices;
        var pieces = new System.Collections.Generic.List<(string id, Matrix4x4 at)>();
        Matrix4x4 dial = default;
        float worst = 0,
            all = 0;
        string where = "";
        string deepest = "";
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if (id == "botDial")
                dial = at;
            else if (corners.ContainsKey(id))
                pieces.Add((id, at));
        };
        bool launching = false;
        void Look(string when)
        {
            pieces.Clear();
            if (launching)
                Draws();
            else // nur der Roboter, das ganze Bild bräuchte ein Vielfaches der Zeit
                Call("DrawCapsuleBot", Matrix4x4.identity, Call("BotIdle"));
            Matrix4x4 local = dial.inverse;
            foreach (var (id, at) in pieces)
            {
                Matrix4x4 near = local * at;
                if (((Vector3)near.GetColumn(3)).magnitude > 1.7f)
                    continue;
                foreach (Vector3 corner in corners[id])
                {
                    Vector3 p = near.MultiplyPoint3x4(corner);
                    // Scheibe samt Zähnen, dahinter die Nabe am Ausleger
                    float round = Mathf.Sqrt(p.x * p.x + p.y * p.y),
                        deep = Mathf.Max(
                            Mathf.Min(.368f - round, .052f - Mathf.Abs(p.z)),
                            Mathf.Min(.15f - round, .11f - Mathf.Abs(p.z + .11f))
                        );
                    if (deep <= worst)
                        continue;
                    worst = deep;
                    where = $"{id} {when}";
                }
            }
        }
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        try
        {
            foreach (float belly in new[] { 2.21f, 1.97f, 2.5f })
            foreach (float lift in new[] { .25f, .1f, .4f })
            foreach (float way in new[] { 1, -1 })
            {
                Put(cfg, "botBelly", belly);
                Put(cfg, "botDialLift", lift);
                OpenEditor();
                Tick(1.5f);
                string about = $"bei Bauch {belly}, Hub {lift}, Richtung {way}";
                void Run(int frames, bool turns, string when)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        if (turns)
                            Set("turnAngle", Mathf.Repeat((float)Get("turnAngle") + .03f * way, 6.2831853f));
                        Call("TickCapsule", 1f / 60);
                        Look($"{when} in Bild {i} {about}");
                    }
                }
                Run(50, true, "beim Drehen");
                Run(70, false, "beim Loslassen");
                Run(12, true, "beim Greifen");
                Call("SmashButton");
                Run(40, false, "beim Schlag aus dem Griff");
                Run(40, true, "nach dem Schlag");
                Call("SmashButton");
                Run(60, true, "beim Schlag im Drehen");
                Call("LaunchCapsule");
                launching = true;
                Run(45, false, "beim Start");
                launching = false;
                Set("launchTime", -1f);
                require(worst < .004f, $"Die Hand geht {worst * 1000:0.0} mm tief durch das Zahnrad: {where}");
                if (worst > all)
                    (all, deepest) = (worst, where);
                worst = 0;
            }
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
            Put(cfg, "botBelly", 2.21f);
            Put(cfg, "botDialLift", .25f);
        }
        Debug.Log($"FernCapsule: Hand und Zahnrad, tiefste Berührung {all * 1000:0.0} mm {deepest}");
        require(dial != default, "Das Zahnrad fehlt im Bild");
    }

    /// <summary>Gesichter nach der Bruchlandung in der Nahansicht des Editors, alle Ausdrücke und mehrere Hauttöne.</summary>
    static void ShowFaces(Action<string> keep)
    {
        OpenEditor();
        Set("portrait", true);
        Put(cfg, "freshOutfit", 0f);
        for (int body = 0; body < 2; body++)
        {
            Set("characterGender", body);
            Set("characterHairStyle", body);
            foreach (int tone in new[] { 0, 3 })
            {
                Set("characterSkinTone", tone);
                Call("SetCharacterAppearance");
                foreach (float turn in new[] { -.6f, 0, .6f })
                {
                    Set("turnAngle", turn);
                    Tick(1);
                    keep($"narben_{body}_haut{tone}_{turn * 10:0}");
                }
            }
            Set("characterSkinTone", 1);
            Call("SetCharacterAppearance");
            Set("turnAngle", 0f);
            for (int stage = 2; stage <= 4; stage++)
            {
                Put(cfg, "facePreview", (float)stage);
                Tick(1);
                keep($"narben_{body}_ausdruck{stage}");
            }
            Put(cfg, "facePreview", 0f);
        }
        Put(cfg, "freshOutfit", 1f);
        Set("portrait", false);
    }

    /// <summary>Narben und Schmutz: im Editor keine, danach je nach Regler, für beide Köpfe.</summary>
    static void CheckFaceMarks(Action<bool, string> require)
    {
        int marks = 0;
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if (id.StartsWith("scar") || id.StartsWith("grime"))
                marks++;
        };
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        try
        {
            int Count(bool editor, float scars, float dirt)
            {
                Set("characterEditorOpen", editor);
                Put(cfg, "faceScars", scars);
                Put(cfg, "faceDirt", dirt);
                marks = 0;
                Call("Person", 0f, 0f, 0f, 0f, 0, false);
                return marks;
            }
            for (int body = 0; body < 2; body++)
            {
                Set("characterGender", body);
                require(Count(true, 3, 3) == 0, "Im Figureneditor ist das Gesicht schon gezeichnet");
                require(Count(false, 3, 3) == 6, "Nach der Landung fehlen Narben oder Schmutz");
                require(Count(false, 1, 0) == 1 && Count(false, 0, 2) == 2, "Die Regler für Narben und Schmutz greifen nicht");
            }
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
            Put(cfg, "faceScars", 3f);
            Put(cfg, "faceDirt", 3f);
            Set("characterGender", 0);
        }
    }

    const int Crash = 4;

    static void OpenEditor()
    {
        Set("state", 0);
        Set("characterEditorOpen", true);
        Set("launchTime", -1f);
    }

    static void Tick(float seconds)
    {
        for (float t = 0; t < seconds - .001f; t += .02f)
            Call("TickCapsule", .02f);
    }

    static bool Draws()
    {
        try
        {
            Call("DrawScene", 1.6f);
            return true;
        }
        catch (Exception error)
        {
            Debug.Log("FernCapsule: " + (error.InnerException ?? error));
            return false;
        }
    }

    static float Apart(Matrix4x4 a, Matrix4x4 b)
    {
        float most = 0;
        for (int i = 0; i < 16; i++)
            most = Mathf.Max(most, Mathf.Abs(a[i] - b[i]));
        return most;
    }
}
