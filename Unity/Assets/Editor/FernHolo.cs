using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zum KI-Plan vom 29.12.2026: Kanisterschein, Affenglas, Schuhe, Känguru, Schnecke und
/// Hologramm-Menü. Aufruf einzeln über -executeMethod FernHolo.Name, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static Fernlicht game;
    static Vector2Int size = new Vector2Int(1280, 800);
    static int faults;

    static string Target
    {
        get
        {
            string at = Environment.GetEnvironmentVariable("FERN_OUT") ?? "Temp/FernHolo";
            Directory.CreateDirectory(at);
            return at;
        }
    }

    static void Expect(bool ok, string text)
    {
        if (ok)
        {
            Debug.Log("FernHolo: ok, " + text);
            return;
        }
        faults++;
        Debug.LogError("FernHolo: FEHLER, " + text);
    }

    /// <summary>Startet das Spiel ohne Intro in Welt 42, führt work aus und stellt die Einstellungen wieder her.</summary>
    static void Play(Action work)
    {
        faults = 0;
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernHolo").AddComponent<Fernlicht>();
            Call("Awake");
            Set("introTime", 99f);
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("uiTestSize", size);
            FernUi.Attach(game, size);
            Set("state", 1);
            work();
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
        Debug.Log(faults == 0 ? "FernHolo: BESTANDEN" : $"FernHolo: {faults} FEHLER");
        if (Application.isBatchMode)
            EditorApplication.Exit(faults == 0 ? 0 : 1);
    }

    public static void PackBanana() =>
        Play(() =>
        {
            Stand(6, -14, .6f);
            Set("bananaOwned", true);
            Set("rideActive", true);
            var probe = typeof(Fernlicht).GetField("drawProbe", Any);
            try
            {
                foreach (float t in new[] { 0f, .35f, .6f, 1f })
                {
                    Matrix4x4 pack = Matrix4x4.identity;
                    Vector3 banana = Vector3.zero;
                    int count = 0;
                    probe.SetValue(null, (Action<string, Matrix4x4>)((id, matrix) =>
                    {
                        if (id == "harness0" || id == "harness1") pack = matrix;
                        if (id != "iceBanana") return;
                        banana = matrix.GetColumn(3);
                        count++;
                    }));
                    Set("menuRide", t);
                    Flush();
                    Vector3 local = pack.inverse.MultiplyPoint3x4(banana);
                    Expect(count == 1 && Vector3.Distance(local, (Vector3)Prop("BananaPlace")) < .001f,
                        $"Eisbanane am Gerät bei {t}, Anzahl {count}, Ort {local}");
                }
            }
            finally { probe.SetValue(null, null); }
        });

    public static void Resolution() =>
        Play(() =>
        {
            Stand(6, -14, .6f);
            Vector2Int original = size;
            foreach (bool lite in new[] { false, true })
            foreach (int day in new[] { 1, 0 })
            {
                Set("liteGraphics", lite);
                Call("ApplyQuality");
                Set("daylight", (float)day);
                string name = $"screen-{lite}-{day}";
                Render();
                Color32[] before = Render(name + "-before");
                foreach (int width in new[] { 960, 1600, 1024, 1280 })
                {
                    size = new Vector2Int(width, width * 5 / 8);
                    var map = (RenderTexture)Get("shadowMap");
                    if (width == 960 || width == 1280)
                    {
                        Set("shadowTurn", true);
                        map.Release();
                    }
                    else
                        Call("SettleScreen");
                    Color32[] after = Render(name + "-" + width);
                    Expect(map.IsCreated() && (bool)Get("shadowTurn"), name + " Schatten bei " + width);
                    if (size == original)
                    {
                        int diff = Different(before, after);
                        Expect(diff < before.Length / 1000, name + " abweichende Pixel " + diff);
                    }
                }
            }
        });

    static void Sim(float seconds)
    {
        for (int i = 0; i < seconds * 90; i++)
            Call("Sim", 1f / 90);
    }

    static void Stand(float a, float c, float yaw)
    {
        Set("safeX", a);
        Set("safeZ", c);
        Set("safeYaw", yaw);
        Call("Spawn");
        Set("fade", 0f);
        Set("life", 80f);
        Sim(.5f);
        Set("yaw", yaw);
        Set("dir", yaw);
    }

    static Color32[] Render(string name = null, bool gui = false)
    {
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        camera.aspect = size.x / (float)size.y;
        Call("DrawScene", camera.aspect);
        Call("PaintShadows");
        camera.Render();
        RenderTexture.active = screen;
        if (gui)
            FernUi.DrawGui();
        RenderTexture.active = screen;
        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        if (name != null)
            File.WriteAllBytes(Path.Combine(Target, name + ".png"), image.EncodeToPNG());
        Color32[] pixels = image.GetPixels32();
        UnityEngine.Object.DestroyImmediate(image);
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(screen);
        return pixels;
    }

    /// <summary>Zeichnet in ein winziges Bild, damit sich keine Zeichenaufrufe ansammeln.</summary>
    static void Flush()
    {
        Vector2Int kept = size;
        size = new Vector2Int(64, 40);
        Render();
        size = kept;
    }

    static int Different(Color32[] a, Color32[] b)
    {
        int count = 0;
        for (int i = 0; i < a.Length; i++)
            if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 24)
                count++;
        return count;
    }

    // ---------------------------------------------------------------- Kanisterschein

    /// <summary>Weit entfernte Kanister müssen mit größerem Leuchtabstand im Bild erscheinen.</summary>
    public static void Glow() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            int seen = 0, far = 0;
            float limit = (float)Of(cfg, "glowStation");
            for (int k = 0; k < 8; k++)
            {
                float turn = k * .785f;
                Stand(0, 0, turn);
                float px = (float)Get("x"), pz = (float)Get("z");
                foreach (object fire in (IList)Get("fires"))
                {
                    float dx = (float)Of(fire, "x") - px, dz = (float)Of(fire, "z") - pz;
                    float away = Mathf.Sqrt(dx * dx + dz * dz);
                    float bearing = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, turn * Mathf.Rad2Deg));
                    if (away > 120 && bearing < 22)
                    {
                        far++;
                        Debug.Log($"FernHolo: Blick {turn:0.0}, Kanister in {away:0} m, Höhe {Of(fire, "y")}");
                    }
                }
                var shots = new List<Color32[]>();
                foreach (float range in new[] { 120f, 250f, 1000f })
                {
                    Put(cfg, "glowStation", range);
                    ((Camera)Get("viewCamera")).farClipPlane = 2100;
                    Render();
                    shots.Add(Render(k % 2 == 0 ? $"glow_{k}_{range:0}" : null));
                }
                int gain = Different(shots[0], shots[1]);
                seen += gain;
                Debug.Log($"FernHolo: Blick {turn:0.0}: 120→250 m {gain} Bildpunkte, 250→1000 m {Different(shots[1], shots[2])}");
            }
            Put(cfg, "glowStation", limit);
            Expect(far == 0 || seen > 40, $"{far} ferne Kanister ändern {seen} Bildpunkte");
        });

    static void LookFrom(Vector3 eye, Vector3 at) =>
        typeof(Fernlicht).GetField("cameraProbe", Any).SetValue(null, new[] { eye, at });

    static void NoLook() => typeof(Fernlicht).GetField("cameraProbe", Any).SetValue(null, null);

    /// <summary>Das Glas mit dem Gehirn sitzt auf dem Kopf des Entwickler-Affen.</summary>
    public static void Ape() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(4, -10, 0);
            object ape = Get("inventor");
            float x = (float)Get("x"), z = (float)Get("z") + 3;
            var at = new Dictionary<string, Matrix4x4>();
            Action<string, Matrix4x4> probe = (id, m) =>
            {
                // Andere Affen im Bild zählen nicht, es gilt der Kopf unmittelbar vor dem Glas
                if (id == "brainCap")
                    at["myHead"] = at["monkeyHead"];
                at[id] = m;
            };
            for (int i = 0; i < 4; i++)
            {
                Put(ape, "x", x);
                Put(ape, "z", z);
                Put(ape, "y", Call("H", x, z));
                Put(ape, "dir", 3.1f);
                Set("clock", 100f + i * 1.7f);
                float y = (float)Of(ape, "y");
                LookFrom(new Vector3(x + 1.6f * Mathf.Sin(i * 1.5f), y + 1.5f, z + 1.6f * Mathf.Cos(i * 1.5f)), new Vector3(x, y + 1.1f, z));
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
                Render("ape_" + i);
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
                Matrix4x4 head = at["myHead"], cap = at["brainCap"];
                Expect(Vector3.Distance(head.GetColumn(3), cap.GetColumn(3)) < .02f
                    && Vector3.Angle(head.GetColumn(1), cap.GetColumn(1)) < 1, $"Glas sitzt auf dem Kopf (Bild {i})");
            }
            NoLook();
        });

    // ---------------------------------------------------------------- Schuhe

    /// <summary>
    /// Schuh und Unterschenkel beim Gehen, Ducken und Lenken: Abstand vom geplanten Knöchel, Beugung im Knöchel und
    /// Verdrehung gegen das Bein.
    /// </summary>
    public static void Shoes() =>
        Play(() =>
        {
            foreach (string list in new[] { "props", "decor" })
                ((IList)Get(list)).Clear(); // freie Sicht
            foreach (bool boots in new[] { false, true })
            foreach (string way in new[] { "Gehen", "Ducken", "Rennen", "Kurven", "Duckkurven" })
                Walk(way, boots);
        });

    static void Walk(string way, bool boots)
    {
        Set("boots", boots);
        Stand(6, -14, 0);
        Set("sprintSkillLevel", 1);
        Set("accum", 0f);
        var feet = (Array)Get("feet");
        var shots = new List<Color32[]>();
        float miss = 0, sum = 0, bendLow = 9, bendHigh = -9, twist = 0;
        int count = 0, late = 0;
        const float frame = 1f / 60;
        bool low = way.StartsWith("Duck"), curve = way.EndsWith("urven");
        for (int i = 0; i < 160; i++)
        {
            float t = i * frame;
            Call("HideBetween");
            Call("InputFrame", 1f, 0f, curve ? 4.5f * frame * Mathf.Sin(t * 3) : 0f, 0f, way == "Rennen", low, false, false, false, false, false);
            Set("life", 100f);
            Set("invul", 9f);
            Call("Tick", frame);
            Call("ShowBetween", (float)Get("accum") * 90);
            Flush(); // zeichnet die Figur und leert die Zeichenaufrufe
            if (t < .8f)
                continue;
            if (!curve && i >= 60 && i < 100 && i % 5 == 0)
            {
                var at = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
                LookFrom(at + new Vector3(0, .5f, 1.6f), at + new Vector3(0, .45f, 0));
                shots.Add(Render());
            }
            foreach (object foot in feet)
            {
                float gap = ((Vector3)Of(foot, "miss")).magnitude,
                    bend = (float)Of(foot, "pitch") + (float)Of(foot, "roll") + (float)Of(foot, "slope") - (float)Of(foot, "shin"),
                    turn = Mathf.Abs(Mathf.DeltaAngle((float)Of(foot, "yaw") * 57.3f, (float)Get("bodyFace") * 57.3f));
                miss = Mathf.Max(miss, gap);
                sum += gap;
                late += gap > .01f ? 1 : 0;
                count++;
                bendLow = Mathf.Min(bendLow, bend);
                bendHigh = Mathf.Max(bendHigh, bend);
                twist = Mathf.Max(twist, turn);
            }
        }
        Debug.Log($"FernHolo: {way}{(boots ? " mit Sprungstiefeln" : "")}: Schuh neben dem Plan höchstens {miss * 100:0.0} cm, im Mittel {sum / count * 100:0.0} cm, {100f * late / count:0} % über 1 cm; Knöchel {bendLow * 57.3f:0} bis {bendHigh * 57.3f:0} Grad, Verdrehung bis {twist:0} Grad");
        Call("HideBetween");
        NoLook();
        Sheet((boots ? "stiefel_" : "schuhe_") + way, shots);
    }

    /// <summary>Bilder in halber Größe nebeneinander, vier je Reihe.</summary>
    static void Sheet(string name, List<Color32[]> shots)
    {
        if (shots.Count == 0)
            return;
        int w = size.x / 2, h = size.y / 2, rows = (shots.Count + 3) / 4;
        var sheet = new Texture2D(4 * w, rows * h, TextureFormat.RGB24, false);
        for (int n = 0; n < shots.Count; n++)
        {
            var half = new Color32[w * h];
            for (int i = 0; i < half.Length; i++)
                half[i] = shots[n][i / w * 2 * size.x + i % w * 2];
            sheet.SetPixels32(n % 4 * w, (rows - 1 - n / 4) * h, w, h, half);
        }
        File.WriteAllBytes(Path.Combine(Target, "_" + name + ".jpg"), sheet.EncodeToJPG(85));
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    // ---------------------------------------------------------------- Hologramm-Menü

    static float tick = 1f / 60;

    /// <summary>Ein Bild des offenen Menüs: Uhr, Welt, Optionen.</summary>
    static Color32[] MenuFrame(string name = null, int skip = 0)
    {
        Color32[] picture = null;
        for (int i = 0; i <= skip; i++)
        {
            Call("TickMenuRide", tick);
            if (i < skip)
                Flush();
            else
            {
                Render(null, true); // die Tafel zeigt das Bild der Optionen aus dem vorigen Durchgang
                picture = Render(name, true);
            }
        }
        return picture;
    }

    /// <summary>Speichert das Bild der Optionen ohne Welt.</summary>
    static void SavePicture(string name)
    {
        var picture = (RenderTexture)Get("menuPicture");
        RenderTexture.active = picture;
        var image = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Target, name + ".png"), image.EncodeToPNG());
        Debug.Log($"FernHolo: Bild der Optionen {picture.width}x{picture.height}, Schirm {Screen.width}x{Screen.height}");
        UnityEngine.Object.DestroyImmediate(image);
    }

    /// <summary>Mittlere Helligkeit eines Bildes, 0 bis 255.</summary>
    static float MeanLight(Color32[] picture)
    {
        double sum = 0;
        foreach (Color32 p in picture)
            sum += .299 * p.r + .587 * p.g + .114 * p.b;
        return (float)(sum / Math.Max(1, picture.Length));
    }

    /// <summary>
    /// Helligkeit der Optionen vor und nach Apply einer neuen Auflösung. Ein Lauf ohne echtes Fenster kann den
    /// Moduswechsel selbst nicht zeigen, deshalb auch Schattenbild und Schlüsselwort je Stand ausgeben.
    /// </summary>
    public static void Light() =>
        Play(() =>
        {
            Set("uiFlatTest", true);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(6, -14, .6f);
            Flush();
            Set("escapePage", 0);
            Call("Toggle");
            Set("escapePage", 4);
            Put(Get("cfg"), "monitorTest", 3f);
            Set("monitorsRead", -9f);
            var modes = (List<Vector2Int>)Get("screenModes");
            modes.Clear();
            modes.Add(new Vector2Int(1280, 800));
            modes.Add(new Vector2Int(1920, 1080));
            Set("screenMode", modes[0]);
            Set("screenDraft", modes[1]);
            Color32[] before = MenuFrame("light_vorher", 20);
            Press(970, 210);
            Expect((Vector2Int)Get("screenMode") == modes[1], "Apply übernimmt die Auflösung");
            float slapped = 0;
            while ((bool)Prop("Slapping") && slapped < 9)
            {
                Call("TickMenuRide", tick);
                slapped += tick;
                Flush();
            }
            Color32[] after = MenuFrame("light_nachher", 20);
            var shadow = (RenderTexture)Get("shadowMap");
            Debug.Log(
                $"FernHolo: Helligkeit vorher {MeanLight(before):0.0}, nachher {MeanLight(after):0.0}, "
                    + $"Schattenbild {shadow.width} px, FERN_LITE {Shader.IsKeywordEnabled("FERN_LITE")}"
            );
        });

    /// <summary>Klick auf einen Bildpunkt der Optionen.</summary>
    static void Press(float a, float b)
    {
        var at = new Vector2(a, b);
        var screen = new RenderTexture(size.x, size.y, 24);
        RenderTexture.active = screen;
        FernUi.DrawGui();
        FernUi.DrawGui(EventType.MouseDown, at);
        FernUi.DrawGui(EventType.MouseUp, at);
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(screen);
    }

    /// <summary>
    /// Pausemenü als Hologramm: Die Karte bleibt der Hintergrund, die Maus trifft die Tafel, jede Eingabe zeigt die passende
    /// Geste, jeder Monitor ist mit einem Druck wählbar.
    /// </summary>
    public static void Menu() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("uiFlatTest", true);
            Set("coat", Environment.GetEnvironmentVariable("FERN_COAT") == "1"); // auch mit Kapuze prüfen
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(6, -14, .6f);
            for (float turn = .6f; turn < 6.8f && !(bool)Call("RoomForDevice"); turn += .3f)
            {
                Set("yaw", turn);
                Set("dir", turn);
            }
            Expect((bool)Call("RoomForDevice"), "Platz für die Fahrt");
            Debug.Log(
                "FernHolo: Debug-Menü "
                    + ((string[])typeof(Fernlicht).GetField("ToolPages", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Length
                    + " Seiten, "
                    + ((Array)Call("Tools")).Length
                    + " Regler, "
                    + ((Array)Call("Texts")).Length
                    + " Texte"
            );
            Flush();
            float clock = (float)Get("clock");
            Set("escapePage", 0);
            Call("Toggle");
            var strip = new List<Color32[]>();
            for (int i = 0; i < 60; i++)
                if (i % 8 == 7)
                    strip.Add(MenuFrame());
                else
                {
                    Call("TickMenuRide", tick);
                    Flush();
                }
            Expect((int)Get("rideWay") == 0 && (float)Get("menuRide") == 1, "Menü ist offen");
            MenuFrame("menu_audio", 30);
            Sheet("menu_oeffnen", strip);

            // Abseits der Tafel bleibt die Karte stehen: gleiches Bild mit und ohne Tafel am Rand
            CheckAim("am Rückengerät");

            strip.Clear();
            Set("escapePage", 4);
            Put(cfg, "monitorTest", 3f);
            Set("monitorsRead", -9f);
            MenuFrame("menu_graphics", 20);
            SavePicture("optionen");
            Press(848, 354); // Pfeil rechts der FPS-Grenze
            Expect((int)Get("touchKind") == 2, "Pfeil wischt: " + Get("touchKind"));
            Expect(((Vector2)Get("touchTo")).x > ((Vector2)Get("touchFrom")).x, "Pfeil rechts wischt nach rechts");
            Gesture(strip, "wischen");
            Press(540, 306);
            Expect((int)Get("touchKind") == ((bool)Get("screenFull") ? 5 : 4), "Vollbild zieht die Finger auf oder zu");
            Expect(!(bool)Get("screenFull") && (int)Get("touchKind") == 4, "Vollbild aus: Finger zusammen");
            Gesture(strip, "vollbild_aus");
            Press(540, 306);
            Expect((bool)Get("screenFull") && (int)Get("touchKind") == 5, "Vollbild an: Finger auseinander");
            Gesture(strip, "vollbild_an");
            var screens = (IList)Get("menuScreens");
            Expect(screens.Count == 3, screens.Count + " Monitore stehen in der Zeile");
            Rect pane = (Rect)Of(screens[2], "area");
            Press(pane.center.x, pane.center.y);
            Expect((int)Get("monitorNow") == 2 && (int)Get("touchKind") == 1, "ein Druck wählt den dritten Monitor");
            Gesture(strip, "monitor");
            // Apply: eine zweite Auflösung in die Liste legen
            var modes = (List<Vector2Int>)Get("screenModes");
            modes.Clear();
            modes.Add(new Vector2Int(1280, 800));
            modes.Add(new Vector2Int(1920, 1080));
            Set("screenMode", modes[0]);
            Set("screenDraft", modes[1]);
            Press(970, 210);
            Expect((Vector2Int)Get("screenMode") == modes[1] && (bool)Prop("Slapping"), "Apply lässt die Hand schlagen");
            float slapping = 0;
            float strongest = 0;
            while ((bool)Prop("Slapping") && slapping < 9)
            {
                Call("TickMenuRide", tick);
                strongest = Mathf.Max(strongest, (float)Get("slapShake"));
                slapping += tick;
                int n = Mathf.RoundToInt(slapping / tick);
                if (n > 30 && n < 76 && n % 6 == 0)
                    strip.Add(MenuFrame(n == 48 ? "menu_schlag" : null));
                else
                    Flush();
            }
            Expect(Mathf.Abs(slapping - 3) < .15f, $"Schlagen endet {slapping:0.00} s nach Apply");
            Expect(strongest > .9f, "Schläge erschüttern die Tafel");
            Sheet("menu_gesten", strip);

            // Regler: der Finger liegt am Griff
            Set("escapePage", 0);
            MenuFrame(null, 10);
            Press(700, 210);
            Expect((int)Get("touchKind") == 3, "Regler zieht den Finger mit");
            MenuFrame("menu_regler", 9);
            foreach (int page in new[] { 1, 2, 3 })
            {
                Set("escapePage", page);
                MenuFrame("menu_seite" + page, 20);
            }
            Call("Toggle");
            for (int i = 0; i < 60; i++)
            {
                Call("TickMenuRide", tick);
                Flush();
            }
            Expect((int)Get("state") == 1 && !(bool)Get("rideActive"), "Schließen endet im Spiel");
            Expect((float)Get("clock") == clock, "die Spieluhr stand");

            // Ohne Rückengerät: schwebt vor der Kamera, die Karte bleibt sichtbar
            Color32[] plain = Render();
            Set("grounded", false);
            Set("y", (float)Get("y") + 2);
            Call("Toggle");
            Expect(!(bool)Get("rideActive"), "in der Luft ohne Fahrt");
            MenuFrame(null, 3);
            CheckAim("in der Luft");
            Set("escapePage", 4);
            MenuFrame("menu_luft", 3);
            Press(540, 258);
            MenuFrame("menu_luft_tippen", 9);
            Call("Toggle");
            Set("uiFlatTest", false);
        });

    static object Prop(string name) => typeof(Fernlicht).GetProperty(name, Any).GetValue(game);

    /// <summary>Hin- und Rückrechnung der Maus, und die Tafel muss ganz im Bild liegen.</summary>
    static void CheckAim(string where)
    {
        float worst = 0;
        bool inside = true;
        var window = (Rect)Get("menuWindow");
        for (int i = 0; i <= 4; i++)
        for (int k = 0; k <= 4; k++)
        {
            var at = new Vector2(Mathf.Lerp(window.xMin, window.xMax, i / 4f), Mathf.Lerp(window.yMin, window.yMax, k / 4f));
            var seen = (Vector2)Call("MenuOnScreen", at);
            inside &= seen.x > 0 && seen.y > 0 && seen.x < size.x && seen.y < size.y;
            worst = Mathf.Max(worst, ((Vector2)Call("MenuPoint", seen) - at).magnitude);
        }
        Expect(worst < .5f, $"{where}: Maus trifft die Tafel auf {worst:0.00} Bildpunkte genau");
        Expect(inside, where + ": Fenster liegt ganz im Bild");
    }

    /// <summary>Bilder einer Geste. Die Fingerspitze muss die Tafel dort berühren, wo gedrückt wurde.</summary>
    static void Gesture(List<Color32[]> strip, string name)
    {
        for (int i = 0; i < 36; i++)
        {
            Call("TickMenuRide", tick);
            if (i == 8 || i == 26)
                strip.Add(MenuFrame("geste_" + name + i));
            else
                Flush();
        }
    }

    // ---------------------------------------------------------------- Känguru

    static object Beast(string id)
    {
        foreach (object e in (IList)Get("creatures"))
            if ((string)Of(e, "id") == id)
                return e;
        throw new Exception("Tier " + id + " gibt es nicht");
    }

    static float F(object thing, string name) => (float)Of(thing, name);

    /// <summary>Stellt die Figur neben ein Tier. side 1 = vor ihm, -1 = in seinem Rücken.</summary>
    static void Beside(object e, float side, float gap, bool sneaking)
    {
        float face = F(e, "dir"), a = F(e, "x") + side * gap * Mathf.Sin(face), c = F(e, "z") + side * gap * Mathf.Cos(face);
        Set("x", a);
        Set("z", c);
        Set("y", Call("H", a, c));
        Set("u", 0f);
        Set("w", 0f);
        Set("v", 0f);
        Set("grounded", true);
        Set("sneak", sneaking);
        Set("invul", 0f);
        Set("life", 100f);
        Set("fade", 0f);
    }

    /// <summary>Seilspringen, Tritt von vorne, Anschleichen und Schlag von hinten, Seil am Boden.</summary>
    public static void Kangaroo() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            object e = Beast("kangaroo"), cfg = Get("cfg");
            Stand(F(e, "ox"), F(e, "oz") + 12, 3.14f);
            Sim(.3f);
            Expect(Get("ropeCarrier") == e, "Känguru trägt das Seil");
            Expect(Get("inventor") != null && Get("inventor") != e, "Erfinder ist ein Affe");
            foreach (string list in new[] { "props", "decor" })
                ((IList)Get(list)).Clear();
            // Seilspringen bei Nacht: nie ein Schlaf, das Seil streift weder Boden noch Füße
            Set("dayMode", 2);
            Set("daylight", 0f);
            float jumps = F(e, "stride"), low = 9;
            var at = new Dictionary<string, Matrix4x4>();
            Action<string, Matrix4x4> probe = (id, m) => at[id] = m;
            Sim(6);
            Expect(F(e, "stride") - jumps > 6, $"springt nachts weiter ({F(e, "stride") - jumps:0.0} Sprünge in 6 s)");
            Set("dayMode", 1);
            Set("daylight", 1f);
            var shots = new List<Color32[]>();
            for (int i = 0; i < 16; i++)
            {
                Beside(e, 1, 11, true);
                while (Mathf.Repeat(F(e, "stride"), 1) < i / 16f || Mathf.Repeat(F(e, "stride"), 1) > i / 16f + .05f)
                    Sim(1f / 90);
                Look(e, i < 8 ? 1.2f : 1.2f, 2.9f);
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
                shots.Add(Render());
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
                Matrix4x4 rope = at["kangRope"];
                Vector3 bow = rope.MultiplyPoint3x4(new Vector3(0, -1, 0));
                low = Mathf.Min(low, bow.y - F(e, "y"));
            }
            Expect(low > -.02f && low < .4f, $"tiefster Punkt des Seils {low * 100:0} cm über dem Boden");
            Sheet("seil", shots);

            // Von hinten geschlichen bemerkt es nichts, von vorne tritt es zu
            Beside(e, -1, 2.2f, true);
            Sim(.5f);
            Expect(!(bool)Of(e, "angry"), "Anschleichen von hinten bleibt unbemerkt");
            shots.Clear();
            Beside(e, 1, 1.8f, false);
            Put(e, "timer", 0f);
            float px = (float)Get("x"), pz = (float)Get("z"), top = 0, far = 0;
            Vector3 stage = new Vector3(F(e, "x"), F(e, "y"), F(e, "z"));
            bool kicked = false;
            for (int i = 0; i < 270; i++)
            {
                Sim(1f / 90);
                kicked |= F(e, "kick") > 0;
                top = Mathf.Max(top, (float)Get("y") - (float)Call("H", (float)Get("x"), (float)Get("z")));
                far = Mathf.Max(far, new Vector2((float)Get("x") - px, (float)Get("z") - pz).magnitude);
                if (kicked && shots.Count < 16 && i % 5 == 0)
                {
                    float side = F(e, "dir") + 1.5f;
                    LookFrom(stage + new Vector3(Mathf.Sin(side) * 5, 1.5f, Mathf.Cos(side) * 5), stage + new Vector3(Mathf.Sin(side - 1.5f) * 1.3f, 1, Mathf.Cos(side - 1.5f) * 1.3f));
                    shots.Add(Render());
                }
            }
            Expect(kicked && far > 3 && top > .7f, $"Tritt wirft die Figur {far:0.0} m weit und {top:0.0} m hoch, Leben {Get("life")}");
            Sheet("tritt", shots);

            // Schlag von vorne prallt ab, von hinten geht es KO
            Sim(1.5f);
            Put(e, "kick", 0f);
            Beside(e, 1, 1.2f, true);
            Call("Impact", 0);
            Expect(F(e, "health") > 0, "Schlag von vorne prallt ab");
            Put(e, "kick", 0f);
            Beside(e, -1, 1.2f, true);
            Call("Impact", 0);
            Expect(F(e, "health") <= 0, "ein Schlag von hinten reicht");
            shots.Clear();
            for (int i = 0; i < 16; i++)
            {
                Sim(.3f);
                if (i == 0)
                    Expect((bool)Get("ropeDropped"), "Seil liegt da");
                Look(e, 1.2f, 3.4f);
                shots.Add(Render());
            }
            Sheet("ko", shots);
            NoLook();
        });

    /// <summary>Nach dem Rope Drop boxt es an einem Baum, die Pogo-Füße bleiben über dem Boden.</summary>
    public static void KangarooBoxing() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            object e = Beast("kangaroo");
            Stand(F(e, "ox"), F(e, "oz") + 25, 3.14f);
            Sim(.3f);
            Set("ropeDropped", true);
            Set("ropeCarrier", null);
            var at = new Dictionary<string, Matrix4x4>();
            Action<string, Matrix4x4> probe = (id, m) => at[id] = m;
            Sim(12);
            object tree = Of(e, "punchTree");
            Expect(tree != null, "findet einen Baum");
            Expect((bool)Of(e, "boxing"), "steht und boxt");
            if (tree != null)
            {
                float gap = new Vector2(F(tree, "x") - F(e, "x"), F(tree, "z") - F(e, "z")).magnitude;
                Expect(gap < 2.5f, $"steht {gap:0.00} m vor der Stammmitte");
            }
            var shots = new List<Color32[]>();
            float low = 9;
            for (int i = 0; i < 16; i++)
            {
                Sim(.14f);
                Look(e, 1.4f, 3.2f);
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
                shots.Add(Render());
                typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
                Expect(!at.ContainsKey("kangRope"), "kein Seil mehr");
                float sole = at["kangPad"].MultiplyPoint3x4(new Vector3(0, -.05f, 0)).y;
                low = Mathf.Min(low, sole - F(e, "y"));
            }
            Expect(low > -.06f && low < .12f, $"Gummifuß tiefstens {low * 100:0} cm über dem Boden");
            Sheet("boxen", shots);
            NoLook();
        });

    /// <summary>Jede Seite des Debug-Menüs steht in genau einem Überpunkt und jeder Regler auf einer davon.</summary>
    public static void DebugGroups() =>
        Play(() =>
        {
            var statics = BindingFlags.Static | BindingFlags.NonPublic;
            var pages = (string[])typeof(Fernlicht).GetField("ToolPages", statics).GetValue(null);
            var seen = new HashSet<string>(pages);
            Expect(seen.Count == pages.Length, $"{seen.Count} verschiedene von {pages.Length} Seiten einsortiert");
            foreach (object chapter in (Array)typeof(Fernlicht).GetField("ToolChapters", statics).GetValue(null))
            {
                var type = chapter.GetType();
                var title = (string)type.GetField("Item1").GetValue(chapter);
                int count = ((string[])type.GetField("Item2").GetValue(chapter)).Length;
                // Aufgeklappt muss ein Überpunkt samt Zeile in die Liste passen
                Expect(count > 0 && count <= 17, $"{title}: {count} Seiten");
            }
            var tools = (Array)Call("Tools");
            var lost = new List<string>();
            foreach (object tool in tools)
                if (Of(tool, "page") is string page && !seen.Contains(page))
                    lost.Add($"{Of(tool, "key")} ({page})");
            Expect(lost.Count == 0, $"{tools.Length} Regler, ohne Seite: {lost.Count} {string.Join(", ", lost)}");
        });

    static void Look(object e, float turn, float gap)
    {
        float side = F(e, "dir") + turn;
        var at = new Vector3(F(e, "x"), F(e, "y"), F(e, "z"));
        LookFrom(at + new Vector3(Mathf.Sin(side) * gap, 1.5f, Mathf.Cos(side) * gap), at + Vector3.up * .95f);
    }

    // ---------------------------------------------------------------- Schnecke

    /// <summary>Angriff und Drift im Rückwärtsgang, überfahrene Tiere.</summary>
    public static void Snail() =>
        Play(() =>
        {
            object cfg = Get("cfg"), e = Beast("tireSnail");
            Set("dayMode", 2);
            foreach (string list in new[] { "props", "decor", "solids" })
                ((IList)Get(list)).Clear();
            foreach (float gear in new[] { 0f, 1f })
            {
                Put(cfg, "snailReverse", gear);
                Stand(0, -20, 0);
                Set("daylight", 0f);
                Sim(3);
                object n = Of(e, "night");
                Call("CallNightCreature");
                int strikes = 0, last = 0;
                float hits = 0, back = 0, drift = 0;
                var shots = new List<Color32[]>();
                for (int i = 0; i < 90 * 30; i++)
                {
                    Set("daylight", 0f);
                    float before = (float)Get("life");
                    Sim(1f / 90);
                    int phase = (int)Of(n, "phase");
                    var speed = (Vector2)Of(n, "speed");
                    float along = speed.x * Mathf.Sin(F(e, "dir")) + speed.y * Mathf.Cos(F(e, "dir"));
                    if (phase == 2 && last != 2)
                        strikes++;
                    if (phase == 2)
                        back = Mathf.Min(back, along);
                    if (phase == 3 && gear > 0)
                        drift = Mathf.Max(drift, Mathf.Abs(speed.x * Mathf.Cos(F(e, "dir")) - speed.y * Mathf.Sin(F(e, "dir"))));
                    if ((float)Get("life") < before - 1)
                        hits++;
                    last = phase;
                    if (strikes == 1 && gear > 0 && phase >= 2 && i % 14 == 0 && shots.Count < 8)
                    {
                        Look(e, 1.2f, 7);
                        shots.Add(Render());
                    }
                    Set("life", 100f);
                }
                NoLook();
                Sheet("schnecke_" + gear, shots);
                Expect(strikes > 1 && hits > 0, $"Rückwärts {gear}: {strikes} Angriffe, {hits} Treffer in 30 s");
                Expect(gear > 0 ? back < -4 && drift > 1 : back > -1, $"Rückwärts {gear}: Tempo {back:0.0} m/s, Rutschen {drift:0.0} m/s");
            }
            // Eine Eidechse im Weg
            object prey = Beast("lizard");
            Put(e, "x", 20f); Put(e, "z", -20f); Put(e, "y", Call("H", 20f, -20f)); Put(e, "dir", 0f);
            Put(prey, "health", 2f); Put(prey, "x", 20f); Put(prey, "z", -18.8f); Put(prey, "y", Call("H", 20f, -18.8f));
            Put(Of(e, "night"), "speed", new Vector2(0, 8));
            Call("RunOverAnimals", ((IList)Get("creatures")).IndexOf(e), e, Of(e, "night"));
            Expect(F(prey, "health") <= 0 && (bool)Of(prey, "flat"), "Eidechse wird überfahren");
            Sim(.6f);
            Look(prey, 1, 3);
            Render("platt");
            Sim(5);
            Expect(F(prey, "death") <= 0, "Eidechse flieht danach in den Boden");
            NoLook();
        });

    // ---------------------------------------------------------------- Zugriff

    static FieldInfo Field(object thing, string name) =>
        thing.GetType().GetField(name, Any) ?? throw new Exception("Feld " + name + " gibt es nicht");

    static object Of(object thing, string name) => Field(thing, name).GetValue(thing);

    static void Put(object thing, string name, object value) => Field(thing, name).SetValue(thing, value);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length >= args.Length)
            {
                ParameterInfo[] wants = m.GetParameters();
                bool fits = true;
                var all = new object[wants.Length];
                for (int i = 0; i < wants.Length; i++)
                {
                    if (i >= args.Length)
                        fits &= wants[i].IsOptional;
                    else
                        fits &= args[i] == null || wants[i].ParameterType.IsInstanceOfType(args[i]);
                    all[i] = i < args.Length ? args[i] : wants[i].HasDefaultValue ? wants[i].DefaultValue : null;
                }
                if (fits)
                    return m.Invoke(game, all);
            }
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
