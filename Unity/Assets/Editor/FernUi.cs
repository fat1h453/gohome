using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Nimmt alle Oberflächen auf, ohne ein Fenster zu öffnen. Braucht eine Grafikkarte, also kein -nographics.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernUi.Run -logFile ui.log
/// Umgebungsvariablen: FERN_OUT = Zielordner, FERN_SIZES = Größen wie 1280x800,1920x1080 (wahlweise),
/// FERN_UI = nur Aufnahmen, deren Name diesen Text enthält (wahlweise).
/// OnGUI läuft im Batchmode nicht von selbst. Deshalb wird es hier mit einem eigenen Zeichenereignis aufgerufen.
/// </summary>
public static class FernUi
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static Fernlicht game;
    static Vector2Int size;
    static string target;
    static int faults;
    static object guiState; // Unitys Zustand der Bedienelemente, gilt über alle Ereignisse

    public static void Run()
    {
        target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        string sizes = Environment.GetEnvironmentVariable("FERN_SIZES");
        if (string.IsNullOrEmpty(sizes))
            sizes = "1280x800,1920x1080";
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernUi").AddComponent<Fernlicht>();
            Call("Awake");
            CheckInput();
            Call("BuiltInPreset", 1);
            Call("KeepTools");
            foreach (string entry in sizes.Split(','))
            {
                string[] parts = entry.Split('x');
                size = new Vector2Int(int.Parse(parts[0]), int.Parse(parts[1]));
                Set("uiTestSize", size);
                ShootAll();
            }
        }
        finally
        {
            Set("uiTestSize", Vector2Int.zero);
            restore();
        }
    }

    /// <summary>Nur der Figureneditor bei 1280x800, dauert Sekunden statt Minuten.</summary>
    public static void Character()
    {
        target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernUi").AddComponent<Fernlicht>();
            Call("Awake");
            size = new Vector2Int(1280, 800);
            Set("uiTestSize", size);
            size = new Vector2Int(1920, 1200); // Windows zeichnet die Oberfläche hier anderthalbfach
            Set("introTime", 99f);
            Set("characterEditorOpen", true);
            Set("state", 0);
            foreach (int gender in new[] { 0, 1 })
            {
                Set("characterGender", gender);
                Set("characterHairTone", gender);
                Call("TickLookPictures");
                Shot("editor_" + gender);
            }
            // Der aufgezogene Farbkreis
            Call("OpenPicker", 0, new Vector2(200, 200));
            Set("pickerSince", -10f);
            Call("TickBotPanel", 1f); // X-Klappe aufklappen
            Shot("editor_farbkreis");
            // Ein Tipp in den Kreis wirkt sofort und lässt ihn offen
            DrawGui();
            var at = (Vector2)Get("uiAt");
            float unit = (float)Get("uiScale");
            var wheel = at + new Vector2(310, 183) * unit;
            var skin = (Color)Call("PartColor", 0);
            Drag(wheel.x, wheel.y, wheel.x, wheel.y);
            Expect((Color)Call("PartColor", 0) != skin && (int)Get("pickerPart") == 0, "Farbwahl wirkt sofort");
            var tab = (Rect)Get("tabArea");
            Expect(tab.width > 10 && tab.xMax <= size.x, "X-Klappe liegt im Bild: " + tab);
            Drag(tab.center.x, tab.center.y, tab.center.x, tab.center.y);
            Expect((int)Get("pickerPart") < 0, "X-Klappe führt zurück");
            Call("TickBotPanel", 1f);
            Set("portrait", false);

            // Controller: Stick bewegt den Punkt, nach kurzer Ruhe wirkt die Farbe
            Call("OpenPicker", 1, new Vector2(200, 200));
            var hair = (Color)Call("PartColor", 1);
            Call("TickColorPicker", new Vector2(.7f, -.7f), .6f);
            Expect((Color)Call("PartColor", 1) == hair, "während der Stick läuft, bleibt die Farbe");
            Call("TickColorPicker", Vector2.zero, .5f);
            Expect((Color)Call("PartColor", 1) != hair, "Controller: Farbwahl wirkt nach kurzer Ruhe");
            Call("ClosePicker");
            Call("TickBotPanel", 1f);
            Set("paintTime", 99f);

            // Nahaufnahme: der Hebel muss erreichbar bleiben
            size = new Vector2Int(1920, 1200);
            Set("portrait", true);
            Set("portraitDash", 1f);
            Shot("editor_nah");
            var close = (Rect)Get("leverArea");
            Expect(close.width > 20 && close.center.x > 0 && close.center.x < 1280 && close.center.y > 0 && close.center.y < 800, "Hebel in der Nahaufnahme im Bild: " + close);
            Set("portrait", false);
            Set("portraitDash", 0f);

            // Ein Klick auf den Schulterhebel zieht ihn und startet die Expedition
            size = new Vector2Int(1280, 800);
            Shot("editor_hebel");
            var area = (Rect)Get("leverArea");
            Expect(area.width > 20 && area.x >= 0 && area.xMax <= size.x && area.y >= 0, "Hebel liegt im Bild: " + area);
            Drag((int)area.center.x, (int)area.center.y, (int)area.center.x, (int)area.center.y);
            Expect((float)Get("leverPulled") >= 0, "Klick zieht den Hebel");
            float pulled = (float)Get("leverPulled");
            size = new Vector2Int(1920, 1200);
            Shot("editor_vor_hebel");
            Set("leverPulled", pulled - .35f); // Hand am Griff
            Shot("editor_hand_am_hebel");
            Set("leverPulled", pulled - (float)Property("PullFrom") + .2f); // die Figur hängt am Griff
            Shot("editor_haengt");
            Set("leverPulled", pulled - (float)Property("DropFrom")); // gezogen
            Shot("editor_gezogen");
            // Kopf auf dem Weg zurück
            Set("headOut", .7f);
            Shot("editor_kopf_unterwegs");
            Set("headOut", .3f);
            Shot("editor_kopf_nah");
            Set("headOut", 1f);
            size = new Vector2Int(1280, 800);
            // Im Batchmodus steht die Uhr fast bei null, deshalb ohne Wartezeit einrasten
            object tuning = Get("cfg");
            tuning.GetType().GetField("leverHold").SetValue(tuning, -99f);
            Call("TickLever");
            Expect((float)Get("launchTime") >= 0, "Hebel startet die Expedition");
            Debug.Log("FernUi: Figureneditor fertig");
        }
        finally
        {
            Set("uiTestSize", Vector2Int.zero);
            restore();
        }
    }

    /// <summary>Bedient Optionen, Anzeigen-Editor und Debug-Menü mit Maus und Controller bei 1280x800.</summary>
    static void CheckInput()
    {
        size = new Vector2Int(1280, 800);
        Set("uiTestSize", size);
        Set("uiFlatTest", true); // die Klicks gelten den Optionen selbst, nicht ihrer Tafel in der Welt
        var screen = new RenderTexture(size.x, size.y, 24);
        RenderTexture.active = screen;
        Set("introTime", 99f);
        Set("characterEditorOpen", false);
        Set("state", 2);
        Set("escapePage", 0);

        Drag(533, 147, 533, 147);
        Expect((int)Get("escapePage") == 1, "Klick auf Reiter Display");
        Drag(683, 210, 800, 210);
        Expect((float)Get("textScale") > 1.15f, "Regler Textgröße mit der Maus");
        Expect(PlayerPrefs.GetFloat("fernlicht.textScale") > 1.15f, "Textgröße gespeichert");
        Drag(550, 306, 550, 306);
        Expect(!(bool)Get("flashes"), "Schalter Blitze");
        Drag(927, 610, 927, 610);
        Expect((bool)Get("flashes") && (float)Get("textScale") == 1, "Reset display");

        Set("escapePage", 2);
        Drag(926, 562, 926, 562);
        Expect((bool)Get("hudEditing"), "Arrange on screen");
        Drag(500, 30, 372, 110);
        object compass = Get("hudCompass");
        float moved = (float)compass.GetType().GetField("x").GetValue(compass),
            down = (float)compass.GetType().GetField("y").GetValue(compass);
        Expect(Mathf.Abs(moved + .1f) < .002f, "Kompass ziehen, x = " + moved);
        Expect(Mathf.Abs(down - .1f) < .002f, "Kompass ziehen, y = " + down);
        Expect(PlayerPrefs.GetFloat("fernlicht.hud.compass.x") == moved, "Lage gespeichert");
        Drag(694, 610, 694, 610);
        Expect((float)compass.GetType().GetField("x").GetValue(compass) == 0, "Reset all");
        Expect((bool)Call("CloseSubMenu") && !(bool)Get("hudEditing"), "Zurück aus dem Editor");

        CheckDebugWindow();

        // Controller: Fokus steht auf dem ersten Element der Seite
        Set("usingPad", true);
        Set("state", 2);
        Set("escapePage", 0);
        DrawGui();
        Set("menuAdjust", -1);
        DrawGui();
        Expect((float)Get("master") < 1, "Controller ändert Regler");
        Set("menuReset", true);
        DrawGui();
        Expect((float)Get("master") == 1, "Controller setzt zurück");
        Set("menuTab", 1);
        DrawGui();
        Expect((int)Get("escapePage") == 1, "Schultertaste wechselt die Seite");
        CheckReach();
        Set("usingPad", false);
        Set("state", 1);
        Set("uiFlatTest", false);
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(screen);
    }

    static int PageIndex(string name) => Array.IndexOf((string[])Get("ToolPages"), name);

    /// <summary>
    /// Nur das Debug-Menü bei 1280x800: Maus, Suche, Überpunkte mit dem Controller und Bilder nach FERN_OUT.
    /// </summary>
    public static void Tools()
    {
        target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        faults = 0;
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernUi").AddComponent<Fernlicht>();
            Call("Awake");
            size = new Vector2Int(1280, 800);
            Set("uiTestSize", size);
            Set("introTime", 99f);
            Set("characterEditorOpen", false);
            Call("BuiltInPreset", 1);
            Call("KeepTools");
            var screen = new RenderTexture(size.x, size.y, 24);
            RenderTexture.active = screen;
            CheckDebugWindow();
            CheckChapters();
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(screen);

            Play();
            Set("debugOpen", true);
            Set("debugPlace", new Vector2(.5f, .5f));
            Set("usingPad", true);
            foreach (string page in new[] { "Player", "Yard Bike", "Highway", "Robot Screen", "Animals", "Hologram", "Butter" })
            {
                Set("toolPage", PageIndex(page));
                Shot("debug_" + page);
            }
            Set("menuNumber", true);
            DrawGui();
            Shot("debug_liste");
            Set("chapterOpen", -1);
            Shot("debug_zugeklappt");
            Set("usingPad", false);
            Set("toolSearch", "bike speed");
            Shot("debug_suche");
            Set("toolSearch", "");
            Set("chaptersHidden", true);
            Set("toolPage", PageIndex("Player"));
            Shot("debug_ohne_liste");
        }
        catch (Exception e)
        {
            faults++;
            Debug.LogException(e.InnerException ?? e);
        }
        finally
        {
            Set("uiTestSize", Vector2Int.zero);
            restore();
        }
        Debug.Log(faults == 0 ? "FernUi.Tools: BESTANDEN" : $"FernUi.Tools: {faults} FEHLER");
        if (faults > 0 && Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    /// <summary>Überpunkte: auf- und zuklappen, Seite öffnen, blättern und hin und her springen, alles ohne Maus.</summary>
    static void CheckChapters()
    {
        Set("state", 1);
        Call("OpenTools");
        Set("usingPad", true);
        Set("toolPage", PageIndex("Player"));
        DrawGui();
        DrawGui();
        Expect((int)Get("menuFocus") == 0 && (int)Get("chapterOpen") == 0, "Überpunkt der Seite ist offen, Auswahl steht auf der Seite");
        void Press(string button, object value)
        {
            Set(button, value);
            DrawGui();
            DrawGui();
        }
        Call("MoveFocus", Vector2.down);
        int left = (int)Get("menuFocus");
        Press("menuNumber", true);
        Expect((int)Get("menuFocus") == (int)Get("chapterHere"), "Y springt zur geöffneten Seite in der Liste");
        Press("menuNumber", true);
        Expect(left > 0 && (int)Get("menuFocus") == left, "Y springt an dieselbe Stelle der Seite zurück");

        // Jeden Überpunkt anwählen, auf- und zuklappen und seine letzte Seite öffnen
        var chapters = (Array)Get("ToolChapters");
        int first = 0;
        for (int i = 0; i < chapters.Length; i++)
        {
            object chapter = chapters.GetValue(i);
            var name = (string)chapter.GetType().GetField("Item1").GetValue(chapter);
            int count = ((string[])chapter.GetType().GetField("Item2").GetValue(chapter)).Length;
            Set("menuFocus", (int)Get("chapterFirst") + i);
            DrawGui();
            if ((int)Get("chapterOpen") == i)
                Press("menuSubmit", true);
            Press("menuSubmit", true);
            bool open = (int)Get("chapterOpen") == i,
                stays = (int)Get("menuFocus") == (int)Get("chapterFirst") + i;
            Press("menuSubmit", true);
            bool closed = (int)Get("chapterOpen") == -1;
            Press("menuSubmit", true);
            Set("menuFocus", (int)Get("chapterFirst") + chapters.Length + count - 1);
            DrawGui();
            DrawGui();
            var focus = ((System.Collections.Generic.List<Rect>)Get("menuItems"))[(int)Get("menuFocus")];
            object area = ((System.Collections.IList)Get("scrollAreas"))[1];
            bool visible =
                focus.yMin >= (float)area.GetType().GetField("top").GetValue(area) - 1
                && focus.yMax <= (float)area.GetType().GetField("bottom").GetValue(area) + 1;
            Press("menuSubmit", true);
            Expect(
                open && stays && closed && visible && (int)Get("toolPage") == first + count - 1 && (int)Get("menuFocus") == 0,
                $"{name}: auf {open}, zu {closed}, Auswahl bleibt {stays}, sichtbar {visible}, Seite {Get("toolPage")}"
            );
            first += count;
        }
        int pages = ((string[])Get("ToolPages")).Length;
        Press("menuTab", 1);
        Expect(first == pages && (int)Get("toolPage") == 0 && (int)Get("chapterOpen") == 0, "RB blättert vom Ende zum Anfang");
        Press("menuTab", -1);
        Expect((int)Get("toolPage") == pages - 1 && (int)Get("chapterOpen") == chapters.Length - 1, "LB blättert zurück und klappt den Überpunkt auf");
        Set("chaptersHidden", true);
        DrawGui();
        Press("menuNumber", true);
        Expect(!(bool)Get("chaptersHidden") && (int)Get("menuFocus") == (int)Get("chapterHere"), "Y blendet die Liste ein und springt hinein");

        // Das Steuerkreuz erreicht Liste, Seite und Fußzeile, auch ohne Y
        foreach (string page in new[] { "Rider Pose", "Actions", "Audio" })
        {
            Set("toolPage", PageIndex(page));
            Reachable("Debug " + page + " mit Liste");
        }
        Set("usingPad", false);
        Call("CloseTools");
    }

    static void CheckDebugWindow()
    {
        Set("state", 1);
        Call("OpenTools");
        Set("toolPage", PageIndex("Player"));
        Drag(400, 72, 480, 92);
        var place = (Vector2)Get("debugPlace");
        Expect(place.x > .7f && place.y > .7f, "Debug-Fenster ziehen: " + place);
        Set("debugPlace", new Vector2(.5f, .5f));
        Drag(1, 1, 1, 1);
        Drag(656, 365, 740, 365); // Walk speed
        float walk = (float)Get("walkSpeed");
        Expect(walk > 3, "Regler Walk speed: " + walk);
        Expect((int)Call("ChangedTools") > 0, "temporär geändert");
        Expect(!PlayerPrefs.HasKey("solstice.walkSpeed"), "nicht ungefragt gespeichert");
        Drag(1162, 611, 1162, 611);
        Expect(PlayerPrefs.GetFloat("solstice.walkSpeed") == walk, "Save speichert");
        Drag(1170, 365, 1170, 365);
        Expect((float)Get("walkSpeed") == 2, "Reset an der Zeile");
        Drag(1007, 611, 1007, 611);
        Expect((float)Get("walkSpeed") == walk, "Discard stellt her");
        Drag(1162, 657, 1162, 657);
        Expect(!(bool)Get("debugOpen") && (int)Get("state") == 1, "Resume schließt das Menü");

        CheckSearch();
    }

    static int Found(string words)
    {
        Set("toolSearch", words);
        DrawGui();
        DrawGui();
        return (int)Get("searchShown");
    }

    /// <summary>Volltextsuche im Debug-Menü: nur Treffer, bedienbar, Sprung zur Seite, Leeren.</summary>
    static void CheckSearch()
    {
        Set("state", 1);
        Call("OpenTools");
        Set("toolPage", PageIndex("Player"));
        Expect(Found("") == 0 && (string)Get("toolSearch") == "", "Ohne Begriff bleibt die Seite stehen");
        int all = Found("e"),
            walk = Found("walk"),
            both = Found("WALK speed");
        Expect(all > walk && walk >= both && both > 0, $"Suche grenzt ein: {all}, {walk}, {both}");
        Expect(Found("qqxyz") == 0, "Unsinn liefert keine Treffer");
        Expect(Found("Autumn: owl") > 0, "Schaltflächen werden gefunden");
        Expect(Found("butter.smooth") == 1, "Texte werden gefunden");
        Expect(Found("Apply seed") > 0, "Die Seed-Zeile wird gefunden");
        Expect(Found("Living Cars") >= 8, "Der Name einer Seite zeigt ihre Regler");

        // Erste Zeile unter der ersten Überschrift bedienen, dann zur Seite springen
        Expect(Found("solstice.walkSpeed") == 1, "Speichername trifft genau einen Regler");
        float before = (float)Get("walkSpeed");
        Drag(656, 215, 820, 215);
        Expect((float)Get("walkSpeed") > before, "Regler in der Trefferliste ändert den Wert");
        Set("toolPage", PageIndex("Animals"));
        Drag(1143, 172, 1143, 172);
        Expect(
            (int)Get("toolPage") == PageIndex("Player") && (string)Get("toolSearch") == "",
            "Open page öffnet die Seite des Treffers"
        );
        Found("walk");
        Drag(1170, 115, 1170, 115);
        Expect((string)Get("toolSearch") == "", "Clear leert die Suche");
        Call("DiscardTools");
        Expect((float)Get("walkSpeed") == before, "Discard gilt auch für die Trefferliste");

        // Controller: jede Zeile der Liste ist erreichbar, X auf dem Suchfeld leert es
        Set("usingPad", true);
        Found("wolf");
        Expect(Reachable("Suche nach wolf"), "Steuerkreuz erreicht alle Treffer");
        object list = ((System.Collections.IList)Get("scrollAreas"))[0];
        Set("menuFocus", (int)list.GetType().GetField("end").GetValue(list)); // das Suchfeld meldet sich gleich hinter der Liste an
        DrawGui();
        Set("menuReset", true);
        DrawGui();
        Expect((string)Get("toolSearch") == "", "X auf dem Suchfeld leert es");
        Set("usingPad", false);
        DrawGui();
        Call("CloseTools");
    }

    /// <summary>Jedes Element jeder Menüseite muss mit dem Steuerkreuz erreichbar sein.</summary>
    static void CheckReach()
    {
        var pages = (string[])Get("ToolPages");
        for (int page = -6; page < pages.Length; page++)
        {
            string name = page < 0 ? "Optionen " + (page + 6) : "Debug " + pages[page];
            Set("debugOpen", page >= 0);
            Set("hudEditing", page == -1);
            Set("escapePage", Mathf.Clamp(page + 6, 0, 4));
            Set("toolPage", Mathf.Max(0, page));
            Set("chaptersHidden", page % 20 != 0); // die Liste ist überall gleich, sie kostet hier nur Zeit
            Reachable(name);
        }
        Set("chaptersHidden", false);
        Set("debugOpen", false);
        Set("hudEditing", false);
        Set("menuFocus", 0);
    }

    /// <summary>Läuft vom ersten Element aus in alle Richtungen und meldet, was dabei nicht erreicht wurde.</summary>
    static bool Reachable(string name)
    {
        DrawGui();
        DrawGui();
        int count = ((System.Collections.ICollection)Get("menuItems")).Count;
        var seen = new System.Collections.Generic.HashSet<int> { 0 };
        var open = new System.Collections.Generic.Queue<int>(seen);
        while (open.Count > 0)
        {
            int from = open.Dequeue();
            foreach (
                Vector2 step in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }
            )
            {
                Set("menuFocus", from);
                DrawGui(); // meldet das Element an
                DrawGui(); // scrollt es ins Bild
                // Links und rechts ändern bei Reglern den Wert
                if (step.y == 0 && (bool)Get("focusIsSlider"))
                    continue;
                Call("MoveFocus", step);
                int to = (int)Get("menuFocus");
                if (seen.Add(to))
                    open.Enqueue(to);
            }
        }
        string missing = "";
        for (int i = 0; i < count; i++)
            if (!seen.Contains(i))
                missing += " " + i + " " + ((System.Collections.IList)Get("menuItems"))[i];
        Expect(
            seen.Count == count,
            $"{name}: {seen.Count} von {count} Elementen erreichbar{missing}"
        );
        return seen.Count == count;
    }

    /// <summary>Drückt die linke Maustaste, zieht in Schritten und lässt los. Gleiche Punkte ergeben einen Klick.</summary>
    static void Drag(float x0, float y0, float x1, float y1)
    {
        Vector2 from = new Vector2(x0, y0),
            to = new Vector2(x1, y1);
        DrawGui();
        DrawGui(EventType.MouseDown, from);
        if (from != to)
            for (int i = 1; i <= 4; i++)
                DrawGui(EventType.MouseDrag, Vector2.Lerp(from, to, i / 4f), (to - from) / 4);
        DrawGui(EventType.MouseUp, to);
        DrawGui();
    }

    static void Expect(bool ok, string what)
    {
        if (ok)
            Debug.Log("FernUi: ok, " + what);
        else
        {
            faults++;
            Debug.LogError("FernShot: Bedienung fehlerhaft, " + what);
        }
    }

    static void ShootAll()
    {
        Set("introTime", 1.8f);
        Shot("intro");
        Set("introTime", 5.6f);
        Shot("intro_notice");
        Set("introTime", 99f);

        Set("characterEditorOpen", true);
        Set("state", 0);
        Call("TickLookPictures");
        Shot("character");
        Set("usingPad", true);
        Shot("character_pad");
        Set("usingPad", false);
        Set("characterEditorOpen", false);

        Play();
        Set("projector", 1f);
        Set("skillStatsOpen", true);
        Set("showKey", true);
        Set("ex", .42f);
        Set("ey", .62f);
        Set("skillLevelUpToast", 2f);
        Set("orbLevelUpType", 2f);
        Shot("hud_day");
        Set("projector", 0f);
        Set("skillLevelUpToast", 0f);
        Set("usingPad", true);
        Set("dayMode", 2);
        Set("daylight", 0f);
        Set("feedbackText", "The gorilla dropped something!");
        Set("showFeedbackText", true);
        Set("feedbackTimer", 2f);
        Set("bxScreen", .5f);
        Set("byScreen", .4f);
        Shot("hud_night_pad");
        Set("speaker", 1);
        Set(
            "feedbackText",
            "I need a fish for my soup. Here, take this snowball glove. Maybe it will help."
        );
        Shot("hud_hint_long");
        Set("speaker", 0);
        Set("showFeedbackText", false);
        Set("feedbackTimer", 0f);
        Call("Speak", 1);
        Set("speechTimer", 1.5f);
        Set("usingPad", false);
        Set("showKey", false);
        Set("dayMode", 0);
        Set("daylight", 1f);
        Shot("hud_speech");
        foreach (int line in new[] { 0, 5, 16 }) // zweizeilig, je Sprecher eine Farbe
        {
            Set("bubbleId", line);
            Shot("hud_speech" + line);
        }
        Set("speechTimer", 0f);
        // Tastenhinweis mit Text: Stuhl, Felsen und Gorilla
        Set("showKey", true);
        foreach (int action in new[] { 18, 20, 21 })
        {
            Set("action", action);
            Set("usingPad", action == 20);
            Shot("hud_prompt" + action);
        }
        Set("action", 0);
        Set("usingPad", false);
        Set("showKey", false);

        // Schlafender Inuit: "zZzZzZz" über der Iglutür
        Set("dayMode", 2);
        Set("daylight", 0f);
        Set("safeX", (float)Get("nx") - 2);
        Set("safeZ", (float)Get("nz") + 5);
        Set("safeYaw", 3.3f);
        Call("Spawn");
        for (int i = 0; i < 270; i++)
            Call("Sim", 1f / 90);
        Set("fade", 0f);
        Set("feedbackTimer", 0f);
        Set("snoreAge", 1.4f);
        Shot("hud_snore");
        Set("safeX", 0f);
        Set("safeZ", 0f);
        Set("safeYaw", 0f);
        Play();
        Set("feedbackTimer", 0f);

        Set("state", 2);
        for (int page = 0; page < 5; page++)
        {
            Set("escapePage", page);
            Set("usingPad", page == 1);
            Set("menuFocus", 0);
            Shot("options_" + page);
        }
        Set("usingPad", false);
        Set("hudEditing", true);
        Shot("hud_editor");
        Set("hudEditing", false);

        Set("debugOpen", true);
        string[] pages = (string[])Get("ToolPages");
        for (int page = 0; page < pages.Length; page++)
        {
            Set("toolPage", page);
            Set("usingPad", page == 2);
            Shot($"debug_{page:00}_{pages[page].Replace(" / ", "_")}");
        }
        Set("usingPad", false);
        Set("toolPage", PageIndex("Player"));
        Set("walkSpeed", 3f);
        Set("debugPlace", new Vector2(1, 0));
        Set("toolSearch", "speed");
        Shot("debug_search");
        Set("toolSearch", "");
        Set("debugAlpha", .5f);
        Shot("debug_changed");
        Set("debugAlpha", 0f);
        Shot("debug_clear");
        Set("walkSpeed", 2f);
        Set("debugPlace", new Vector2(.5f, .5f));
        Set("debugAlpha", 1f);
        Set("debugOpen", false);

        Set("textScale", 1.5f);
        Set("escapePage", 1);
        Shot("options_large_text");
        Set("textScale", 1f);
        // Ersatzschrift, falls unter Proton keine der bekannten Schriften da ist
        object font = Get("hudFont");
        Set("hudFont", Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        Set("uiSkinCorner", 0);
        Shot("options_fallback_font");
        Set("hudFont", font);
        Set("uiSkinCorner", 0);
        Set("state", 7);
        Shot("death");
        Set("loadingSave", true);
        Set("loadFade", 1f);
        Shot("star_loading");
        Set("loadingSave", false);
        // Platzierter Respawnkanister: Symbol im Kompass und der Hinweis zum Aufheben
        Play();
        Set("starOwned", true);
        Call("PlaceStar");
        for (int i = 0; i < 120; i++)
            Call("Sim", 1f / 90);
        Set("yaw", (float)Get("dir"));
        Set("fade", 0f);
        Shot("star_pickup");
        Set("starPlaced", false);
        Set("state", 6);
        Shot("finish");
    }

    /// <summary>Stellt eine Spielszene her.</summary>
    static void Play()
    {
        Set("state", 1);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("dayPhase", .1f);
        Call("Spawn");
        Set("fade", 0f);
        for (int i = 0; i < 60; i++)
            Call("Sim", 1f / 90);
    }

    static void Shot(string name)
    {
        string only = Environment.GetEnvironmentVariable("FERN_UI");
        if (!string.IsNullOrEmpty(only) && !name.Contains(only))
            return;
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        try
        {
            // Der erste Durchgang füllt Größen, die erst nach einem Bild feststehen
            RenderTexture.active = screen;
            DrawGui();
            camera.targetTexture = screen;
            camera.aspect = size.x / (float)size.y;
            Call("DrawScene", camera.aspect);
            Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
            camera.Render();
            RenderTexture.active = screen;
            DrawGui();
            var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            File.WriteAllBytes(
                Path.Combine(target, $"{size.x}x{size.y}_{name}.png"),
                image.EncodeToPNG()
            );
            UnityEngine.Object.DestroyImmediate(image);
            Debug.Log("FernShot: " + size.x + " " + name);
        }
        catch (Exception problem)
        {
            Debug.LogError("FernShot: " + name + " " + (problem.InnerException ?? problem));
        }
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(screen);
    }

    /// <summary>Für andere Prüfungen, die mit DrawGui eine Oberfläche über ihr Bild legen.</summary>
    internal static void Attach(Fernlicht other, Vector2Int screen)
    {
        game = other;
        size = screen;
    }

    /// <summary>Ruft OnGUI so auf, wie Unity es tut: vor jedem Ereignis zuerst eines für das Layout.</summary>
    internal static void DrawGui(
        EventType type = EventType.Repaint,
        Vector2? mouse = null,
        Vector2 delta = default
    )
    {
        SendEvent(EventType.Layout, mouse, delta);
        SendEvent(type, mouse, delta);
    }

    static void SendEvent(EventType type, Vector2? mouse, Vector2 delta)
    {
        Type utility = typeof(GUIUtility),
            clip = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip"),
            stateType = typeof(GUI).Assembly.GetType("UnityEngine.ObjectGUIState");
        guiState ??= Activator.CreateInstance(stateType, true);
        var area = new Rect(0, 0, size.x, size.y);
        Event before = Event.current;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, size.x, size.y, 0);
        Event.current = new Event();
        utility.GetMethod("BeginContainer", Any).Invoke(null, new[] { guiState });
        typeof(Event)
            .GetMethod("CopyFrom", Any)
            .Invoke(
                Event.current,
                new object[]
                {
                    new Event
                    {
                        type = type,
                        mousePosition = mouse ?? new Vector2(-100, -100),
                        delta = delta,
                    },
                }
            );
        try
        {
            GUI.skin = null;
            GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
            GUI.matrix = Matrix4x4.identity;
            // Im Batchmode steht der Zeiger für Unity immer bei null. Für Mausereignisse wird deshalb die
            // Fläche unter ihm verschoben, gezeichnet wird dabei nichts.
            Matrix4x4 shift = Matrix4x4.identity;
            if (type != EventType.Repaint && mouse.HasValue)
            {
                shift = Matrix4x4.Translate(-mouse.Value);
                area = new Rect(-9999, -9999, 29999, 29999);
            }
            clip.GetMethod(
                    "Internal_PushParentClip",
                    Any,
                    null,
                    new[] { typeof(Matrix4x4), typeof(Rect) },
                    null
                )
                .Invoke(null, new object[] { shift, area });
            try
            {
                if (type == EventType.MouseDown)
                    Debug.Log("FernUi: Maus " + Event.current.mousePosition);
                Call("OnGUI");
            }
            finally
            {
                clip.GetMethod("Internal_PopParentClip", Any).Invoke(null, null);
            }
        }
        finally
        {
            utility.GetMethod("Internal_EndContainer", Any).Invoke(null, null);
            Event.current = before;
            GL.PopMatrix();
        }
    }

    static FieldInfo Field(string name) =>
        typeof(Fernlicht).GetField(name, Any)
        ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Get(string field) => Field(field).GetValue(game);

    static object Property(string name) => typeof(Fernlicht).GetProperty(name, Any).GetValue(game);

    static void Set(string field, object value) => Field(field).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
