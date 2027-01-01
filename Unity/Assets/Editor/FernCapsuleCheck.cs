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

            foreach (string id in new[] { "botShell", "botDoor", "botHead", "botEye", "botSmile", "termFrame", "botPelvis", "botLeg", "botUpper", "botDial", "botTool", "botPinion", "botDie", "botDiePin", "cancelBase", "cancelCap", "grime01", "grime02", "grime03", "grime11", "grime12", "grime13", "scar01", "scar02", "scar03", "scar11", "scar12", "scar13" })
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
                for (int i = 0; (bool)Get("characterEditorOpen") && i < 1700; i++, spent += .1f)
                {
                    drawn &= i % 5 != 0 || Draws();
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

            OpenEditor();
            Set("headOut", 1f);
            Require(Draws() && ((Rect)Get("gearArea")).width > 0, "Das Zahnrad hat keine Schaltfläche");
            float angleBeforeOptions = (float)Get("turnAngle");
            Call("Toggle");
            Require((int)Get("state") == 2 && (bool)Get("characterEditorOpen"), "Editoroptionen öffnen nicht");
            Tick(.1f);
            Require((float)Get("turnAngle") == angleBeforeOptions, "Die Figur dreht sich in den Optionen");
            Call("Toggle");
            Require((int)Get("state") == 0 && (bool)Get("characterEditorOpen"), "Rückweg zum Editor fehlt");
            CheckIntro(Require);
            CheckService(Require);
            CheckScope(Require);
            CheckGearClear(Require);
            CheckBrushClear(Require);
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
                    neck = ((Matrix4x4)Call("BotHeadPose", somewhere, Call("LandingGuard", 3.55f))).GetColumn(3);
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
            Set("characterGender", 0);
            Set("characterHairStyle", 0);
            Keep("editor");
            // Teleskop auf dem Weg vor die Linse
            Set("portrait", true);
            for (int i = 0; i < 9; i++)
            {
                Tick(i == 0 ? .9f : .065f);
                Keep("teleskop_" + i);
            }
            Set("portrait", false);
            Tick(3);
            // Typwirbel und Würfel
            Call("ChangeGender", 1);
            for (int i = 0; i < 5; i++)
            {
                Tick(.3f);
                Keep("wirbel_" + i);
            }
            Tick(2);
            Call("RandomLookPressed");
            for (int i = 0; i < 4; i++)
            {
                Tick(i == 0 ? .04f : .2f);
                Keep("wuerfel_" + i);
            }
            Tick(3);
            Set("portrait", true);
            Keep("editor_nah_mann");
            Set("characterGender", 1);
            Set("characterHairStyle", 1);
            Keep("editor_nah_frau");
            // Teleskop klein am Rand, Zoomstufe
            Tick(2);
            Set("portrait", true);
            Tick(3);
            Keep("nah_teleskop");
            Call("ZoomScope", 1, true);
            Tick(.5f);
            Keep("nah_zoom_1");
            Set("portrait", false);
            Tick(3);
            // Hebel-Szene, die Uhr wird gestellt
            float Mark(string name) => (float)Property(name);
            foreach (var (label, at) in new[]
            {
                ("hebel_0_griff", Mark("TriesFrom") - .02f),
                ("hebel_1_sprung_a", Mark("JumpFrom") + .08f),
                ("hebel_2_sprung_b", Mark("JumpFrom") + .16f),
                ("hebel_3_sprung_c", Mark("JumpFrom") + .28f),
                ("hebel_4_sprung_d", Mark("JumpFrom") + .42f),
                ("hebel_5_haengt", Mark("PullFrom") - .1f),
                ("hebel_6_zieht", Mark("PullFrom") + .25f),
                ("hebel_7_fall_a", Mark("DropFrom") + .12f),
                ("hebel_8_fall_b", Mark("DropFrom") + .3f),
            })
            {
                Set("leverByHand", true);
                Set("leverClicked", false);
                Set("leverPulled", Time.unscaledTime - at);
                Keep(label);
            }
            Set("leverPulled", -1000f);
            Set("leverByHand", false);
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
            Set("turnAngle", 3.6f);
            Tick(1.5f);
            Keep("editor_hinten");
            Set("editorEdge", .64f); // Fenster auf 1,6-facher Größe
            Keep("editor_grosses_fenster");
            Set("editorEdge", 0f);
            Set("gazeProbe", null);
            ShowIntro(Keep);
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
    /// <summary>Teleskop hin und zurück, Zoom und Schwenk, der schwergängige Hebel und der Freiraum der Arme.</summary>
    static void CheckScope(Action<bool, string> require)
    {
        OpenEditor();
        Tick(1);
        foreach (string id in new[] { "botScopeOuter", "botScopeMid", "botScopeInner", "botScopeMount", "botTabLid" })
            require(((IDictionary)Get("meshes")).Contains(id), "Modell fehlt: " + id);
        Set("portrait", true);
        Tick(.1f);
        require((float)Get("portraitDash") == 0 && (float)Get("scopeClock") > 0, "Vor der Nahaufnahme greift er zum Teleskop");
        bool drawn = true;
        for (int i = 0; i < 100; i++)
        {
            Call("TickCapsule", .02f);
            drawn &= i % 6 != 0 || Draws();
        }
        require((float)Get("portraitDash") == 1, "Das Teleskop endet nicht in der Nahaufnahme");
        float Cfg(string name) => (float)cfg.GetType().GetField(name).GetValue(cfg);
        float wait = Cfg("spyExitWait");
        Put(cfg, "spyExitWait", 0f);
        for (int i = 0; i < 20; i++)
            Call("ZoomScope", 1, true);
        require(Mathf.Abs((float)Get("scopeZoomGoal") - Cfg("spyZoomMax")) < .001f, "Zoom endet nicht am oberen Wert");
        require((int)Get("scopeStep") == (int)Cfg("spyZoomSteps") - 1, "Die Zahl der Zoomstufen stimmt nicht");
        for (int i = 0; i < 20 && (int)Get("scopeStep") > 0; i++)
            Call("ZoomScope", -1, true);
        require(Mathf.Abs((float)Get("scopeZoomGoal") - Cfg("spyZoomStart")) < .001f && (bool)Get("portrait"), "Zoom endet nicht am Anfangswert");
        require((bool)Get("scopeWarned"), "Am unteren Ende warnt nichts");
        Call("PanScope", 10f);
        require((float)Get("scopeView") == Cfg("spyHigh"), "Schwenk endet nicht bei den Haaren");
        Call("PanScope", -10f);
        require((float)Get("scopeView") == Cfg("spyLow"), "Schwenk endet nicht bei den Schuhen");
        drawn &= Draws();
        require(((Rect)Get("scopeArea")).width > 10, "In der Nahaufnahme fehlt das Teleskop zum Anklicken");
        Call("ZoomScope", -1, false);
        require((bool)Get("portrait"), "Ein gehaltener Trigger nimmt das Teleskop ab");
        Call("ZoomScope", -1, true);
        require(!(bool)Get("portrait"), "Der zweite Schritt heraus nimmt das Teleskop nicht ab");
        Tick(2);
        require((float)Get("scopeClock") == 0 && (float)Get("portraitDash") == 0, "Das Teleskop kommt nicht zurück");
        Call("ZoomScope", -1, true);
        require(!(bool)Get("portrait"), "Herauszoomen in der Ganzkörper-Einstellung holt das Teleskop");
        Call("ZoomScope", 1, true);
        Tick(3);
        require((float)Get("portraitDash") == 1, "Hineinzoomen holt das Teleskop nicht");
        Call("ZoomScope", -1, true);
        require((bool)Get("portrait"), "Schon der erste Schritt heraus nimmt das Teleskop ab");
        Call("ToggleScope");
        require(!(bool)Get("portrait"), "Ein Klick aufs Teleskop nimmt es nicht ab");
        Tick(3);
        drawn &= Draws();
        require(((Rect)Get("scopeArea")).width > 10, "Das Teleskop hat in der Halterung keine Fläche");
        Call("ToggleScope");
        Tick(3);
        require((float)Get("portraitDash") == 1, "Ein Klick aufs Teleskop holt es nicht");
        Call("ToggleScope");
        Tick(3);
        Put(cfg, "spyExitWait", wait);
        foreach (string id in new[] { "scopeLens", "scopeIn", "scopeOut", "scopeStop" })
            require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);

        // Würfel und Quit sind Flächen am Roboter, Quit im Bild links vom Hebel
        drawn &= Draws();
        var lever = (Rect)Get("leverArea");
        var quit = (Rect)Get("quitArea");
        require(quit.width > 10 && quit.center.x < lever.center.x && !quit.Overlaps(lever), $"Quit liegt nicht links vom Hebel: {quit} zu {lever}");
        var die = (Rect)Get("dieArea");
        require(die.width > 10 && die.center.y > lever.center.y, $"Der Würfel liegt nicht in der Kabine: {die}");
        Set("punchTime", -1f);
        float beforePunch = (float)Get("turnAngle");
        Call("RandomLookPressed");
        Tick(.2f);
        require((float)Get("genderTime") < 0 && (float)Get("turnAngle") == beforePunch, "Der Würfel dreht die Plattform");
        require((float)Get("dieTime") < .3f, "Der Würfel dreht beim Zufall nicht");
        drawn &= Draws();
        float fist = Vector3.Distance(((Vector3[])Get("ropeHands"))[0], (Vector3)Get("punchSpot"));
        require(fist < .35f, $"Die Faust bleibt {fist:0.00} m vor dem Würfel");
        Tick(3);

        // Typwechsel: erst der Wirbel, mitten darin das neue Modell, danach steht die Figur wie zuvor
        int gender = (int)Get("characterGender");
        float turn = (float)Get("turnAngle");
        Call("ChangeGender", 1 - gender);
        Tick(.2f);
        require((int)Get("characterGender") == gender, "Der Typ wechselt ohne Wirbel");
        for (int i = 0; i < 150; i++)
        {
            Call("TickCapsule", .02f);
            drawn &= i % 6 != 0 || Draws();
        }
        require((int)Get("characterGender") == 1 - gender, "Der Typ wechselt nicht");
        require(Mathf.Abs(Mathf.DeltaAngle(turn * Mathf.Rad2Deg, (float)Get("turnAngle") * Mathf.Rad2Deg)) < .5f, "Nach dem Wirbel steht die Figur anders");
        Set("punchTime", -1f);

        // Beim Schlag bleiben die Arme vom Hebel weg
        drawn &= Draws();
        Set("leverGap", 9f);
        Set("joltTime", 99f);
        Call("SmashButton");
        for (int i = 0; i < 60; i++)
        {
            Call("TickCapsule", 1f / 60);
            drawn &= Draws();
        }
        require((float)Get("leverGap") > -.04f, $"Arm steckt beim Schlag {-(float)Get("leverGap"):0.00} m im Hebel");

        // Hebel-Szene: die Uhr wird gestellt, im Batchmodus steht sie
        float Mark(string name) => (float)Property(name);
        void At(float clock) => Set("leverPulled", Time.unscaledTime - clock);
        Set("leverPulled", -1000f);
        Set("leverClicked", false);
        Set("leverByHand", false);
        Call("PullLever");
        require((bool)Property("LeverBusy"), "Die Szene am Hebel beginnt nicht");
        Set("punchTime", -1f);
        Call("SmashButton");
        require((float)Get("punchTime") < 0, "Während der Szene schlägt er auf den Knopf");
        At(Mark("TriesFrom") + .05f);
        require((float)Call("LeverPart") < .3f && Mark("HangPart") == 0, "Beim ersten Versuch gibt der Hebel zu weit nach");
        At(Mark("PullFrom") - .05f);
        require((float)Call("LeverPart") < .4f && Mark("HangPart") > .95f, "Die Figur hängt nicht am klemmenden Hebel");
        drawn &= Draws();
        At(Mark("DropFrom"));
        require((float)Call("LeverPart") > .9f, "Zu zweit rastet der Hebel nicht ein");
        float deep = HangDepth(out string part);
        require(deep < .15f, $"Die Figur taucht am Hebel {deep:0.00} m in den Roboter: {part}");
        At(Mark("LeverLength") + .1f);
        require(Mark("HangPart") == 0, "Die Figur landet nicht wieder");
        Call("TickCapsule", .02f);
        require((float)Get("launchTime") >= 0, "Nach der Szene beginnt kein Start");
        require(drawn && Draws(), "Ein Bild mit Teleskop oder Hebel bricht ab");
        Set("launchTime", -1f);
        Set("leverPulled", -1000f);
        Set("leverClicked", false);
        Set("leverByHand", false);
    }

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
            int most = Mathf.CeilToInt(60 * (float)cfg.GetType().GetField("botPunchHit").GetValue(cfg)) + 2;
            require(steps <= most, $"Der Schlag trifft erst nach {steps} Bildern");
            drawn &= Draws();
        }
        Put(cfg, "botPunchHit", 0f);
        Tick(1);
        Call("SmashButton");
        require((float)Get("joltTime") == 0, "Ohne Verzögerung trifft der Schlag nicht im selben Bild");
        Put(cfg, "botPunchHit", .16f);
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
        require(fresh != null && fresh.Count == 51, $"{fresh?.Count} statt 51 neue Kleidungsstücke");
        foreach (DictionaryEntry piece in fresh)
            require(((IDictionary)Get("meshes")).Contains(piece.Key), "Neue Kleidung ohne Gegenstück: " + piece.Key);
        require(Get("dress") == null, "Die neue Kleidung bleibt nach dem Editor an");
    }

    /// <summary>Die Pinselstiele gehen in keinem Bild durch den Kopf der Figur oder die Hülle des Roboters.</summary>
    static void CheckBrushClear(Action<bool, string> require)
    {
        var shafts = (System.Collections.IList)Get("brushShafts");
        int head = 0,
            hull = 0,
            die = 0,
            frames = 0;
        var cube = new Bounds((Vector3)Property("DieLocal"), Vector3.one * (.3f * (float)cfg.GetType().GetField("dieSize").GetValue(cfg)));
        string first = "";
        foreach (int gender in new[] { 0, 1 })
        {
            OpenEditor();
            Set("characterGender", gender);
            Call("SetCharacterAppearance");
            Set("turnAngle", 0f);
            Tick(2);
            Call("ApplyColor", 0, gender == 0 ? new Color(.9f, .6f, .4f) : new Color(.5f, .35f, .25f));
            for (int i = 0; i < 130; i++)
            {
                Call("TickCapsule", 1f / 60);
                if (!Draws())
                    require(false, "Ein Bild beim Lackieren bricht ab");
                var face = (Matrix4x4)Get("editorHead");
                Bounds b = ((Mesh)((IDictionary)Get("meshes"))[(string)Call("FaceModel")]).bounds;
                var root = (Matrix4x4)Get("brushRoot");
                if ((float)Call("PaintAmount") <= 0)
                    continue;
                frames++;
                foreach (object shaft in shafts)
                {
                    var type = shaft.GetType();
                    var grip = (Vector3)type.GetField("Item1").GetValue(shaft);
                    var tip = (Vector3)type.GetField("Item2").GetValue(shaft);
                    for (float s = 0; s < .9f; s += .05f)
                    {
                        Vector3 at = Vector3.Lerp(grip, tip, s),
                            local = face.inverse.MultiplyPoint3x4(root.MultiplyPoint3x4(at)) - b.center;
                        var scaled = new Vector3(local.x / b.extents.x, local.y / b.extents.y, local.z / b.extents.z);
                        var args = new object[] { at, .03f, true, null };
                        bool inHead = scaled.magnitude < .85f,
                            inHull = (float)Call("HullDepth", args) > .05f;
                        head += inHead ? 1 : 0;
                        hull += inHull ? 1 : 0;
                        die += cube.Contains(at) ? 1 : 0;
                        if ((inHead || inHull) && first == "")
                            first = $"Bild {i}, Typ {gender}, {s:0.00} am Stiel, {(inHead ? "Kopf" : "Hülle")} bei {at}";
                    }
                }
            }
            Set("paintTime", 99f);
        }
        require(frames > 100, $"Nur {frames} Bilder mit Pinseln");
        require(die == 0, $"Pinsel stecken {die}-mal im Würfel");
        require(head == 0 && hull == 0, $"Pinsel stecken {head}-mal im Kopf, {hull}-mal in der Hülle: {first}");
        Set("characterGender", 0);
        Call("SetCharacterAppearance");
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

    /// <summary>Wie tief die Figur während der Hebel-Szene höchstens in der Wand des Roboters steckt (m).</summary>
    static float HangDepth(out string where)
    {
        var meshes = (IDictionary)Get("meshes");
        float top = ((Mesh)meshes["botDoor"]).bounds.max.y,
            low = ((Mesh)meshes["botDoor"]).bounds.min.y,
            stretch = (float)Property("BotStretch"),
            worst = 0;
        string found = "";
        var figure = new System.Collections.Generic.List<(string id, Matrix4x4 at)>();
        Matrix4x4 root = Matrix4x4.identity;
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if (id == "botShell")
                root = at * Matrix4x4.Scale(new Vector3(1, 1 / stretch, 1));
            if ((bool)Get("renderingPlayer") && meshes.Contains(id))
                figure.Add((id, at));
        };
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        try
        {
            float from = (float)Property("JumpFrom"),
                to = (float)Property("LeverLength");
            for (float clock = from; clock < to; clock += .12f)
            {
                Set("leverPulled", Time.unscaledTime - clock);
                figure.Clear();
                Draws();
                foreach (var (id, at) in figure)
                    foreach (Vector3 corner in ((Mesh)meshes[id]).vertices)
                    {
                        Vector3 p = root.inverse.MultiplyPoint3x4(at.MultiplyPoint3x4(corner));
                        var args = new object[] { p, 0f, p.y < top * stretch && p.y > low * stretch, null };
                        float depth = (float)Call("HullDepth", args);
                        if (depth > worst)
                            (worst, found) = (depth, $"{id} bei {clock - from:0.00} s, {p}");
                    }
            }
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        }
        where = found;
        return worst;
    }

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
