using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Prüft den Vorspann vom Hebel bis zur Bruchlandung (Story/Fernlicht.SpaceFlight.cs). Läuft in FernGear.CheckCapsuleAlone mit.
// Bilder in 1280 x 800: -executeMethod FernGear.ShowIntroAlone mit FERN_OUT, Teile mit FERN_PART = Anfang des Namens,
// reduzierte Bewegung ohne Blitzlicht mit FERN_CALM = 1
// Zeit je Bild: -executeMethod FernGear.PerfIntroAlone
public static partial class FernGear
{
    static (string name, float from, float to, int tune)[] IntroParts()
    {
        float Mark(string name) => (float)Property(name);
        float space = Mark("FlightSpace"),
            fight = Mark("FlightFight"),
            doom = Mark("FlightDoom");
        return new[]
        {
            ("Start", .6f, Mark("BotDocked"), -1),
            ("Steigflug", Mark("BotDocked"), space - .8f, -1),
            ("Ruhe", space, fight, 9),
            ("Kampf", fight, doom, 10),
            ("Absturz", doom, Mark("FlightLands"), 11),
            ("Anflug", Mark("FlightLands"), Mark("BotGone"), 11),
        };
    }

    static void CheckIntro(Action<bool, string> require)
    {
        foreach (string id in new[] { "ashPalm", "ashThumb", "botUpperBurnt", "armForeBurnt", "armHandBurnt", "portPad", "portLand", "portField", "alienFighter", "alienMother", "alienRing", "botPulse", "botRocket", "alienBolt", "spaceBoom", "shockCone", "shockRing", "cloudDeck", "planeWhole", "flightHull", "flightSimple", "bootJet", "flightBoot", "flightShin", "planeBurn0", "planeBurn1", "burnFlame", "earth", "earthClouds", "seaGlobe", "seaIsles" })
            require(((IDictionary)Get("meshes")).Contains(id), "Modell fehlt: " + id);
        foreach (string id in new[] { "musicPeace", "musicBattle", "musicTragic", "sonicBoom", "spaceBotShot", "spaceRocket", "alienShot", "hullHit", "spaceBlast0", "spaceBlast1", "spaceDoom", "alienHorn", "reentryRoar", "cloudRush" })
            require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);

        float gone = (float)Property("BotGone"),
            lands = (float)Property("FlightLands"),
            impact = gone + 3.55f;
        require(impact > 60 && impact < 70, $"Der Vorspann dauert {impact:0.0} s");
        Debug.Log($"FernIntro: {impact:0.0} s vom Hebel bis zum Aufprall");

        OpenEditor();
        Vector3 center = (Vector3)Property("BiomeCenter");
        float originalTime = (float)Get("launchTime");
        foreach (string mark in new[] {"FlightSpace","FlightFight","FlightDoom","FlightDive","FlightLands"})
        {
            Set("launchTime",(float)Property(mark));
            require(((Vector3)Property("BiomeCenter")-center).sqrMagnitude<1e-8f,"Biomplanet bewegt sich bei "+mark);
        }
        Set("launchTime",originalTime);
        float docked = (float)Property("BotDocked");
        object PoseAt(float at)
        {
            Set("launchTime", at);
            object[] args = { Vector3.zero, Matrix4x4.identity, Call("BotIdle"), null };
            Call("LaunchPose", args);
            return args[2];
        }
        object flight = PoseAt(docked + 1.5f);
        require((float)Of(flight, "jet") > .99f && (float)Of(flight, "flying") > .99f,
            "Düsen oder Flugpose fehlen nach dem Aufsetzen");
        require(((Vector3)Of(flight, "left")).y > 2.8f && ((Vector3)Of(flight, "right")).y > 2.8f,
            "Die Arme zeigen im Steigflug nicht nach vorne");
        object falling = PoseAt((float)Property("FlightDoom") + 1);
        require((float)Of(falling, "jet") == 0 && (float)Of(falling, "flying") == 0,
            "Flugpose oder Düsen bleiben in der Bruchlandung aktiv");
        Set("launchTime", -1f);

        foreach (bool calm in new[] { false, true })
            CheckIntroFlow(require, calm, gone, lands);

        // Musik je Abschnitt, auch die Lautstärken der Quellen
        var sources = (AudioSource[])Get("tunes");
        Set("music", 1f);
        foreach (var (name, from, to, tune) in IntroParts())
        {
            OpenEditor();
            foreach (float k in new[] { .02f, .5f, .98f })
            {
                Set("launchTime", Mathf.Lerp(from, to, k));
                require((int)Property("IntroTune") == tune, $"Falsche Musik im Teil {name} bei {k}");
            }
            for (int i = 0; i < 300; i++)
                Call("MixTunes", .02f);
            for (int i = 0; i < sources.Length; i++)
                require(i == tune ? sources[i].volume > .2f : sources[i].volume < .01f, $"Musik {i} hat im Teil {name} die Lautstärke {sources[i].volume:0.00}");
        }

        // Überspringen in jedem Teil führt sofort in die gewohnte Bruchlandung
        foreach (var (name, from, to, _) in IntroParts())
        {
            OpenEditor();
            Set("launchTime", .5f * (from + to));
            bool drawn = Draws();
            Set("skipProbe", true);
            Call("TickCapsule", .02f);
            Set("skipProbe", false);
            drawn &= Draws();
            require(drawn, $"Ein Bild beim Überspringen im Teil {name} bricht ab");
            require((int)Get("state") == Crash && !(bool)Get("characterEditorOpen") && (float)Get("sceneTime") == 0 && (float)Get("launchTime") < 0, $"Überspringen im Teil {name} führt nicht in den Absturz");
            require((bool)Get("launchVeil") && !(bool)Get("cameByFlight"), $"Nach dem Überspringen im Teil {name} fehlt die Aufblende");
            require(((Material)Get("lensMaterial")).GetFloat("_Veil") == 0 && Shader.GetGlobalFloat("_Space") == 0 && Shader.GetGlobalFloat("_CloudBank") == 0, $"Nach dem Überspringen im Teil {name} bleibt Himmel oder Weiß des Flugs");
            require(Mathf.Abs(((Camera)Get("viewCamera")).nearClipPlane - .06f) < .001f, "Die Sichtweite des Flugs bleibt in der Welt");
        }

        // Andere Dauern, Tempi und Mengen brechen nichts ab
        foreach (var (field, low, high) in new[] { ("introClimb", 4f, 20f), ("introCalm", 3f, 40f), ("introBattle", 8f, 60f), ("introFall", 2.5f, 15f), ("introEntry", 4f, 14f), ("introFoes", 1f, 14f), ("introKills", 0f, 13f), ("introMother", 0f, 2f), ("introFoeRate", .05f, 3f), ("introBotRate", .2f, 8f), ("botPace", .4f, 3f) })
        {
            float normal = (float)cfg.GetType().GetField(field).GetValue(cfg);
            foreach (float value in new[] { low, high })
            {
                Put(cfg, field, value);
                OpenEditor();
                bool drawn = true;
                float end = (float)Property("BotGone");
                for (int i = 0; i < 40; i++)
                {
                    Set("launchTime", end * i / 40);
                    drawn &= Draws();
                }
                require(drawn, $"Mit {field} = {value} bricht ein Bild ab");
            }
            Put(cfg, field, normal);
        }
        Set("launchTime", -1f);
    }

    /// <summary>
    /// Zeichnet jedes Bild vom Hebel bis in die Bruchlandung hinein und vergleicht Flugzeug, Roboter und Kamera mit den
    /// beiden Bildern davor. Ein Schnitt oder Ruck fällt als Sprung der Geschwindigkeit auf.
    /// </summary>
    static void CheckIntroFlow(Action<bool, string> require, bool calm, float gone, float lands)
    {
        const float step = 1f / 60;
        Matrix4x4 plane = default,
            shell = default;
        int seen = 0;
        string shown = "";
        bool burnt = false;
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if ((id == "plane" || id == "flightHull" || id == "flightSimple" || id == "planeWhole") && ((Vector3)at.GetColumn(0)).magnitude > .9f)
                (plane, seen, shown) = (at, seen + 1, id);
            if (id == "planeBurn1")
                burnt = true;
            if (id == "botShell")
                shell = at;
        };

        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        Set("mild", calm);
        Put(cfg, "introShake", 0f);
        try
        {
            OpenEditor();
            Set("turnAngle", 0f);
            string[] names = { "Flugzeug", "Roboter", "Kamera", "Blick", "Drehung des Flugzeugs", "Öffnungswinkel" };
            // Größte erlaubte Änderung der Geschwindigkeit zwischen zwei Bildern: Meter, Meter, Meter, Bogenmaß, Achse, Grad
            float[] limits = { calm ? .1f : .7f, 1.2f, calm ? .1f : .7f, .01f, .02f, .05f },
                worst = new float[6],
                when = new float[6];
            var one = new Vector3[6];
            var two = new Vector3[6];
            var now = new Vector3[6];
            bool drawn = true;
            int count = 0,
                missing = 0,
                hidden = 0,
                wrong = 0;
            float quickest = 0;
            for (float t = .02f; t < gone + 1.5f; t += step, count++)
            {
                bool crash = t >= gone;
                if (crash && (bool)Get("characterEditorOpen"))
                {
                    Call("BeginFromCharacterEditor");
                    Set("cameByFlight", true);
                }
                if (crash)
                    Set("sceneTime", t - gone);
                else
                    Set("launchTime", t);
                seen = 0;
                burnt = false;
                drawn &= Draws();
                missing += seen == 1 ? 0 : 1;
                // Bis zum entscheidenden Treffer das heile Flugzeug, danach das Wrack mit seinen Brandstellen
                bool wreck = t >= (float)Property("PlaneBreaks");
                string intact = (float)Of(cfg, "deckDetail") >= .5f ? "flightHull" : "flightSimple";
                if (shown != (wreck ? "plane" : intact) || burnt && !wreck)
                    wrong++;
                Vector3 home = t >= lands ? (Vector3)Property("LandShift") : -(Vector3)Get("portAt"),
                    at = plane.GetColumn(3);
                var eye = new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz"));
                float ang = (float)Get("ang"),
                    pan = (float)Get("pan");
                now[0] = at + home;
                now[1] = shell.MultiplyPoint3x4(Vector3.zero) + home;
                now[2] = eye + home;
                now[3] = new Vector3(Mathf.Sin(ang) * Mathf.Cos(pan), -Mathf.Sin(pan), Mathf.Cos(ang) * Mathf.Cos(pan));
                now[4] = plane.GetColumn(2);
                now[5] = new Vector3((float)Get("fov"), 0, 0);
                // Ab dem Absprung muss das Flugzeug im Bild sein
                if (t > (float)Property("BotDocked") - .8f)
                {
                    // Bei Gruß, Schuss und Ausfall gilt das Bild dem Roboter auf dem Dach
                    bool robot = t > (float)Property("FlightDoom") && t < (float)Property("FlightBlown") + 2;
                    Vector3 way = (robot ? shell.MultiplyPoint3x4(Vector3.up * 1.5f) : at) - eye;
                    // Beim letzten Schuss ist die Waffe bzw. das Geschoss das Bildmotiv.
                    float fire = (float)Property("CriticalFire");
                    if (t >= fire - 1.35f && t < (float)Property("FlightDoom"))
                    {
                        Vector3 mouth = (Vector3)Call("MotherMouth", at, t);
                        Vector3 shield = (Vector3)Call("ShieldPoint", Call("BotOnShip", plane));
                        Vector3 bolt = Vector3.Lerp(mouth, shield, (float)Call("CriticalProgress", t));
                        if (t >= fire - .15f || Vector3.Angle(bolt - eye, now[3]) < Vector3.Angle(way, now[3]))
                            way = bolt - eye;
                    }
                    if (Vector3.Angle(way, now[3]) > (robot ? .72f : .5f) * now[5].x) // quer ist das Bild breiter als hoch
                        hidden++;
                }
                if (count > 1)
                    for (int i = 0; i < 6; i++)
                    {
                        float jump = (now[i] - 2 * one[i] + two[i]).magnitude;
                        if (jump > worst[i])
                            (worst[i], when[i]) = (jump, t);
                    }
                if (count > 0)
                    quickest = Mathf.Max(quickest, (now[2] - one[2]).magnitude);
                (two, one, now) = (one, now, two);
            }
            string mode = calm ? "bei weniger Bewegung" : "";
            require(drawn, "Ein Bild des Vorspanns bricht ab " + mode);
            require(missing == 0, $"In {missing} Bildern fehlt das Flugzeug oder steht doppelt da {mode}");
            require(wrong == 0, $"In {wrong} Bildern ist das falsche Flugzeug zu sehen {mode}");
            require(hidden == 0, $"In {hidden} Bildern liegt das Flugzeug außerhalb des Bildes {mode}");
            for (int i = 0; i < 6; i++)
            {
                Debug.Log($"FernIntro: {names[i]} {mode} ändert sich höchstens um {worst[i]:0.000} bei {when[i]:0.00} s (Grenze {limits[i]})");
                require(worst[i] <= limits[i], $"{names[i]} springt {mode} bei {when[i]:0.00} s um {worst[i]:0.000}");
            }
            require(quickest < 3, $"Die Kamera springt {mode} um {quickest:0.00} m");
            Debug.Log($"FernIntro: {count} Bilder verglichen {mode}, Übergabe bei {gone:0.00} s, Weltwechsel bei {lands:0.00} s");

            // Letztes Bild des Flugs und erstes der Bruchlandung
            OpenEditor();
            Set("launchTime", gone - .0001f);
            Draws();
            Matrix4x4 last = plane;
            var lastEye = new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz"));
            Call("BeginFromCharacterEditor");
            Set("cameByFlight", true);
            Draws();
            var firstEye = new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz"));
            require((float)Call("CloudBank", gone - .02f) < .001f && Shader.GetGlobalFloat("_CloudBank") == 0, "Die Wolkenbank des Anflugs reicht in die Bruchlandung");
            require(Apart(last, plane) < .02f && Vector3.Distance(lastEye, firstEye) < .02f, $"Die Bruchlandung beginnt {Apart(last, plane):0.000} m und die Kamera {Vector3.Distance(lastEye, firstEye):0.000} m daneben");
            // Beim Wechsel der Welt ist das Bild ganz weiß
            foreach (float t in new[] { lands - .02f, lands, lands + .02f, (float)Property("FlightClouds") })
                require((float)Call("CloudVeil", t) > .999f, $"Beim Weltwechsel ist das Bild bei {t:0.00} s nicht verdeckt");
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
            Set("mild", false);
            Put(cfg, "introShake", 1f);
            Set("cameByFlight", false);
        }
    }

    static void IntroGame()
    {
        foreach (string key in FernCheck.StoredKeys())
            PlayerPrefs.DeleteKey(key);
        game = new GameObject("FernIntro").AddComponent<Fernlicht>();
        Call("Awake");
        UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
        Call("RebuildWorld", 42);
        cfg = Get("cfg");
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("introTime", 99f);
        Set("characterGender", 0);
        Set("characterHairStyle", 0);
    }

    /// <summary>Nur die Bilder des Vorspanns.</summary>
    public static void ShowIntroAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            part = Environment.GetEnvironmentVariable("FERN_PART");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            IntroGame();
            // Reduzierte Bewegung und kein Blitzlicht
            if (Environment.GetEnvironmentVariable("FERN_CALM") == "1")
            {
                Set("mild", true);
                Set("flashes", false);
            }
            ShowIntro(name =>
            {
                if (!string.IsNullOrEmpty(part) && !name.StartsWith(part, StringComparison.Ordinal))
                    return;
                var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
                image.SetPixels(Pixels(1280, 800));
                File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            });
            if (string.IsNullOrEmpty(part))
                ShowIntroEditor(target);
        }
        finally
        {
            restore();
        }
        Debug.Log("FernIntro: Bilder fertig");
    }

    static void ShowIntro(Action<string> keep)
    {
        OpenEditor();
        Tick(.5f);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        float gone = (float)Property("BotGone"),
            clouds = (float)Property("FlightClouds"),
            boom = (float)Property("FlightBoom"),
            doom = (float)Property("FlightDoom"),
            lands = (float)Property("FlightLands");
        var times = new System.Collections.Generic.SortedSet<float>();
        void Span(float from, float to, float step)
        {
            for (float t = from; t <= to; t += step)
                times.Add(t);
        }
        Span(1, 4.5f, 1);
        Span(5, 9, .25f);
        Span(9, gone - .2f, 1);
        Span(clouds - .7f, clouds + .9f, .2f);
        Span(boom - .8f, boom + 1.2f, .2f);
        Span((float)Property("CriticalFire") - .3f, doom + 1.6f, .2f);
        Span(doom + .02f, doom + .4f, .04f); // hier wird aus dem heilen Flugzeug das Wrack
        Span(doom + 1.7f, (float)Property("FlightDive") + .6f, .3f); // Gruß, Überladung, Strahl, Ausfall
        Span(lands - .8f, gone, .2f);
        Span(gone - .3f, gone - .01f, .1f);
        Call("LaunchCapsule");
        foreach (float time in times)
        {
            // Die Uhr läuft in Schritten mit, damit auch Klang und Kampf jeden Zeitpunkt sehen
            while ((float)Get("launchTime") < time - .02f)
                Call("TickCapsule", .02f);
            Set("launchTime", time);
            keep("intro_" + time.ToString("00.00", culture));
        }
        Call("BeginFromCharacterEditor");
        Set("cameByFlight", true);
        foreach (float time in new[] { 0, .1f, .2f, .5f, 1, 2, 3, 3.5f })
        {
            while ((int)Get("state") == Crash && (float)Get("sceneTime") < time)
                Call("Sim", 1f / 90);
            keep("intro_" + (gone + time).ToString("00.00", culture) + "_absturz");
        }
    }

    /// <summary>Figureneditor vor dem Bahnhof mitsamt seiner Bedienung.</summary>
    static void ShowIntroEditor(string target)
    {
        var size = new Vector2Int(1280, 800);
        OpenEditor();
        Set("uiTestSize", size);
        FernUi.Attach(game, size);
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        try
        {
            foreach (bool near in new[] { false, true })
            {
                Set("portrait", near);
                Tick(3);
                RenderTexture.active = screen;
                FernUi.DrawGui();
                camera.targetTexture = screen;
                camera.aspect = 1.6f;
                Call("DrawScene", 1.6f);
                Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
                camera.Render();
                RenderTexture.active = screen;
                FernUi.DrawGui();
                var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                File.WriteAllBytes(Path.Combine(target, near ? "editor_nah.png" : "editor.png"), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(screen);
            Set("portrait", false);
            Set("uiTestSize", Vector2Int.zero);
        }
    }

    /// <summary>Zeit je Bild bei 1280 x 800 in jedem Teil des Vorspanns, zum Vergleich die Bruchlandung.</summary>
    public static void PerfIntroAlone()
    {
        Action restore = FernCheck.BackupSave();
        try
        {
            IntroGame();
            var screen = new RenderTexture(1280, 800, 24);
            var camera = (Camera)Get("viewCamera");
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            (double all, double cpu, double most) Measure(Action<int> prepare)
            {
                double sum = 0,
                    own = 0,
                    most = 0;
                camera.targetTexture = screen;
                for (int i = -12; i < 60; i++)
                {
                    prepare(Mathf.Max(0, i));
                    var watch = Stopwatch.StartNew();
                    Call("DrawScene", 1.6f);
                    double built = watch.Elapsed.TotalMilliseconds;
                    Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
                    camera.Render();
                    RenderTexture.active = screen;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    double time = watch.Elapsed.TotalMilliseconds;
                    if (i < 0)
                        continue;
                    sum += time;
                    own += built;
                    most = Math.Max(most, time);
                }
                RenderTexture.active = null;
                return (sum / 60, own / 60, most);
            }
            OpenEditor();
            Tick(.5f);
            var idle = Measure(_ => { });
            Debug.Log($"FernPerf: Editor  {idle.all:0.00} ms je Bild, davon Aufbau {idle.cpu:0.00}, höchstens {idle.most:0.00}");
            foreach (var (name, from, to, _) in IntroParts())
            {
                OpenEditor();
                var spent = Measure(i => Set("launchTime", Mathf.Lerp(from, to - .01f, i / 59f)));
                Debug.Log($"FernPerf: {name}  {spent.all:0.00} ms je Bild, davon Aufbau {spent.cpu:0.00}, höchstens {spent.most:0.00}");
            }
            Call("BeginFromCharacterEditor");
            var crash = Measure(i => Set("sceneTime", 3.4f * i / 59));
            Debug.Log($"FernPerf: Bruchlandung  {crash.all:0.00} ms je Bild, davon Aufbau {crash.cpu:0.00}, höchstens {crash.most:0.00}");
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(screen);
        }
        finally
        {
            restore();
        }
    }
}
