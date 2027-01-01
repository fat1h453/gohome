using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Leben der Stadt (KI-Plan 25 bis 29): Modelle und Klänge, Bremsen, Auspuffflamme, Radio, Flugrouten, Bildzeit und Bilder.
/// Aufruf über -executeMethod FernHolo.CityLife, ohne -quit und ohne -nographics, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static float CitySpotX => (float)Of(Get("cfg"), "bikeSpotX");

    static Vector3 InCity(float a, float c, float high = 0) =>
        (Vector3)Prop("CarFloor") + new Vector3(CitySpotX + a, high, (float)Prop("CityZ") + c);

    /// <summary>Zeichnet ein Bild und zählt die Modelle, deren Name mit einem der Anfänge beginnt.</summary>
    static Dictionary<string, List<Matrix4x4>> Drawn(params string[] starts)
    {
        var seen = new Dictionary<string, List<Matrix4x4>>();
        var probe = typeof(Fernlicht).GetField("drawProbe", Any);
        probe.SetValue(null, (Action<string, Matrix4x4>)((id, at) =>
        {
            if (!starts.Any(id.StartsWith))
                return;
            if (!seen.TryGetValue(id, out var list))
                seen[id] = list = new List<Matrix4x4>();
            list.Add(at);
        }));
        try
        {
            Flush();
        }
        finally
        {
            probe.SetValue(null, null);
        }
        return seen;
    }

    static int CountOf(string list) => ((ICollection)Get(list)).Count;

    /// <summary>Höchster Punkt je Zelle von 1 m, gelesen aus der Modelldatei. Dreiecke zählen mit ihrem ganzen Rechteck.</summary>
    static void Raise(Dictionary<(int, int), float> grid, string file, string model, float dx, float dz)
    {
        using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(file).bytes));
        int count = reader.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            string id = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(16)).TrimEnd('\0');
            int n = reader.ReadInt32(),
                m = reader.ReadInt32();
            if (id != model)
            {
                reader.BaseStream.Position += 16L * n + 4L * m;
                continue;
            }
            var points = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                points[i] = new Vector3(reader.ReadSingle() + dx, reader.ReadSingle(), reader.ReadSingle() + dz);
                reader.ReadInt32();
            }
            for (int i = 0; i < m; i += 3)
            {
                Vector3 a = points[reader.ReadInt32()], b = points[reader.ReadInt32()], c = points[reader.ReadInt32()];
                Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), top = Vector3.Max(a, Vector3.Max(b, c));
                if (top.y < 3)
                    continue;
                for (int x = Mathf.FloorToInt(low.x); x <= Mathf.FloorToInt(top.x); x++)
                    for (int z = Mathf.FloorToInt(low.z); z <= Mathf.FloorToInt(top.z); z++)
                        grid[(x, z)] = Mathf.Max(grid.TryGetValue((x, z), out float h) ? h : 0, top.y);
            }
            return;
        }
        throw new Exception("Modell " + model + " fehlt in " + file);
    }

    public static void CityLife() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            void Tune(string name, float value) => Put(cfg, name, value);
            float Value(string name) => (float)Of(cfg, name);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(2);
            Set("barrierBroken", true);
            Set("barrierClock", 999f);
            Set("bikeWashed", true);

            // Modelle und Klänge
            var meshes = (Dictionary<string, Mesh>)Get("meshes");
            string[] models =
            {
                "exhaustFlameA", "exhaustFlameB", "exhaustPuff", "tyreSmokeA", "tyreSmokeB", "tyreSmokeC", "brakeMark0", "brakeMark1",
                "brakeMark2", "brakeMark3", "rubberCrumbA", "rubberCrumbB", "radioBody", "radioKnob", "radioNeedle", "cityDetail0L",
                "cityDetail1L", "cityDetail2L", "cityDetail0R", "cityDetail1R", "cityDetail2R", "policeHeli", "policeHeli~", "newsHeli", "newsHeli~", "policeLight", "newsCamera",
                "heliRotor", "heliTail", "zeppelin", "zepProp", "zepAdA", "zepAdB", "zepAdC",
            };
            var gone = models.Where(m => !meshes.ContainsKey(m) || meshes[m].vertexCount == 0).ToArray();
            Expect(gone.Length == 0, $"{models.Length} Modelle geladen, fehlend: {string.Join(", ", gone)}");
            var clips = (Dictionary<string, AudioClip>)Get("clips");
            string[] sounds =
            {
                "cityRev", "cityPass", "cityShift", "cityBang", "cityEngine", "citySqueal", "cityRotor", "cityZep", "cityAmbience",
                "tunerNoise", "tunerTurn", "tunerBeep", "tunerVoice0", "tunerVoice1", "tunerVoice2",
            };
            gone = sounds.Where(s => !clips.ContainsKey(s) || clips[s].length < .3f).ToArray();
            Expect(gone.Length == 0, $"{sounds.Length} Klänge geladen, fehlend: {string.Join(", ", gone)}");

            // Place überspringt den Eintritt in die Stadt, erst er verteilt die Parade
            Place("City", 1, 30, 0, 0);
            Call("EnterCity");
            Tune("carShowEvery", 9999f);
            Set("flairWait", 9999f);

            // 27: Motorrad. Halbe Bremse nichts, volle Bremse alles, langsam nichts
            void Fresh(float a, float c, float turn, float speed)
            {
                Place("City", a, c, turn, speed);
                Call("CalmBrakes");
                Ride(0, 0, .05f);
                Set("bikeSpeed", speed);
            }
            Fresh(1, 30, 0, 12);
            Ride(1, 0, .5f);
            Ride(-.6f, 0, 1);
            Expect(CountOf("brakeMarks") + CountOf("tyrePuffs") + CountOf("tyreCrumbs") == 0, "27 mit Gas und 60 % Bremse keine Spur, kein Qualm");
            Fresh(1, 30, 0, 3.5f);
            Ride(-1, 0, .4f);
            Expect(CountOf("brakeMarks") + CountOf("tyrePuffs") == 0, "27 volle Bremse unter dem Mindesttempo ohne Wirkung");
            Fresh(1, 30, 0, 12);
            Vector3 from = Bike3;
            Ride(-1, 0, 1.6f);
            float slid = (Bike3 - from).magnitude,
                trail = 0,
                tilt = 0,
                high = 0;
            foreach (object mark in (IEnumerable)Get("brakeMarks"))
                trail += (float)Of(mark, "size");
            foreach (var pair in Drawn("brakeMark"))
                foreach (Matrix4x4 at in pair.Value)
                {
                    tilt = Mathf.Max(tilt, Vector3.Angle(at.MultiplyVector(Vector3.up), Vector3.up));
                    high = Mathf.Max(high, at.m13 + .014f - ((Vector3)Prop("CarFloor")).y);
                }
            Expect(trail > 3 && trail <= slid + .1f && CountOf("tyrePuffs") > 8, $"27 volle Bremse: Spur {trail:0.0} m auf {slid:0.0} m, {CountOf("tyrePuffs")} Wolken, {CountOf("tyreCrumbs")} Krümel");
            Expect(tilt < .01f && high > 0 && high < .03f, $"27 Spuren plan, höchstens {high * 1000:0} mm über der Straße");
            // Verblassen: alle vier Stufen der Reihe nach, dann nichts mehr
            float clock = (float)Get("clock"),
                lasts = Value("brakeMarkLasts");
            var steps = new List<string>();
            for (int i = 0; i < 6; i++)
            {
                Set("clock", clock + lasts * (.05f + .24f * i));
                var seen = Drawn("brakeMark", "tyreSmoke");
                steps.Add(string.Join("+", seen.Keys.Where(k => k.StartsWith("brake")).OrderBy(k => k)));
                if (i > 0)
                    Expect(!seen.Keys.Any(k => k.StartsWith("tyreSmoke")), $"27 Qualm weg nach {lasts * (.05f + .24f * i):0.0} s");
            }
            Set("clock", clock);
            Expect(steps[0] == "brakeMark0" && steps[3].Contains("brakeMark3") && steps[5] == "", "27 Spuren verblassen: " + string.Join(" > ", steps.Select(s => s == "" ? "nichts" : s)));

            // Stadtfahrzeuge: im Alltag sanft, knapp davor stark und ohne Berührung
            Place("City", 25, 20, 0, 0);
            Call("ResetErrands");
            Call("CalmBrakes");
            Sim(40);
            Expect(CountOf("brakeMarks") == 0, $"27 40 s Alltag ohne Angeber: {CountOf("brakeMarks")} Bremsspuren");
            var errands = (IList)Get("errands");
            object car = errands[0];
            Call("ResetErrands");
            errands = (IList)Get("errands");
            car = errands[0];
            Put(car, "round", 30f);
            Put(car, "pace", 7f);
            Put(car, "goal", 0);
            Sim(.1f);
            var spot = (Vector3)Of(car, "at");
            Place("City", spot.x, spot.z + 7, 90, 0);
            Call("CalmBrakes");
            float nearest = 99;
            for (int i = 0; i < 180; i++)
            {
                Call("Sim", 1f / 90);
                Vector3 me = (Vector3)Of(car, "at");
                nearest = Mathf.Min(nearest, Bike3.z - (float)Prop("CityZ") - me.z);
            }
            Expect(CountOf("brakeMarks") > 0 && nearest > 3.2f, $"27 Wagen bremst vor dem Motorrad stark, {CountOf("brakeMarks")} Spuren, bleibt {nearest:0.0} m vor ihm stehen");
            object cfg6 = Get("cfg");
            float paraded = (float)Of(cfg6, "cityParade");
            Put(cfg6, "cityParade", 6f);
            // Stau: Steht das Motorrad auf der Spur, reihen sich die Paradewagen auf, statt ineinanderzufahren
            var parade = (float[])Get("paradeAt");
            float loop = 2 * 130 + 2 * Mathf.PI * 7,
                tight = 999;
            Place("City", 7, 60, 0, 0);
            Call("EnterCity");
            for (int i = 0; i < 80 * 90; i++)
            {
                Call("Sim", 1f / 90);
                for (int a = 0; a < 6; a++)
                    for (int b = a + 1; b < 6; b++)
                    {
                        float gap = Mathf.Repeat(parade[a] - parade[b], loop);
                        tight = Mathf.Min(tight, Mathf.Min(gap, loop - gap));
                    }
            }
            Expect(tight > 7.3f, $"27 Paradewagen hintereinander nie näher als {tight:0.0} m (Mitte zu Mitte)");
            Put(cfg6, "cityParade", paraded);
            Shot27();
            void Shot27()
            {
                LookFrom(InCity(16, 38, 7), InCity(7, 48));
                Render("21_stau");
                NoLook();
            }
            Place("City", 25, 60, 0, 0);
            Call("ResetErrands");
            Call("CalmBrakes");
            bool shows = (bool)Call("CarFlair");
            int tries = 1;
            Sim(shows ? 3.5f : .5f);
            for (; tries < 60 && CountOf("brakeMarks") <= 3; tries++) // erst wenn einer freie Bahn hat und behält
            {
                Call("CalmBrakes");
                shows = (bool)Call("CarFlair");
                Sim(shows ? 3.5f : .5f);
            }
            Expect(shows && CountOf("brakeMarks") > 3, $"27 Angeber sprintet (Versuch {tries}) und bremst, {CountOf("brakeMarks")} Spuren");

            // 25: Flamme folgt der Blitzlicht-Option
            Place("City", 2, 40, 0, 0);
            Sim(.5f);
            foreach (bool on in new[] { true, false })
            {
                Set("flashes", on);
                Call("CarBang", Call("NearestCar"));
                Set("clock", (float)Get("clock") + .15f);
                LookFrom(InCity(0, 20, 20), InCity(0, 80));
                var seen = Drawn("exhaustFlame", "exhaustPuff");
                bool flame = seen.Keys.Any(k => k.StartsWith("exhaustFlame"));
                Expect(flame == on && seen.ContainsKey("exhaustPuff"), $"25 Blitzlicht {(on ? "an" : "aus")}: Flamme {flame}, Rauch {seen.ContainsKey("exhaustPuff")}");
                Set("clock", (float)Get("clock") + 2);
            }
            Set("flashes", true);
            NoLook();

            // 25 und 26: Ton in der Stadt, außerhalb still, Radio ohne Sprünge
            var hums = (AudioSource[])Get("cityHums");
            float jump = 0,
                needleJump = 0,
                needle = (float)Prop("RadioNeedle"),
                speech = 0,
                tune = 0;
            int turns = 0;
            var stations = new HashSet<int>();
            var before = new float[hums.Length];
            Place("City", -8, 146, 0, 0);
            for (int i = 0; i < 100 * 60; i++)
            {
                if (i % 2 == 0)
                    Sim(.03f);
                // Wie im Spiel den Wetterübergang und damit die Stadtmusik aktualisieren.
                Call("MixYardWeather", 1f / 60);
                Call("MixTunes", 1f / 60);
                Call("MixCityLife", 1f / 60);
                float now = (float)Prop("RadioNeedle");
                needleJump = Mathf.Max(needleJump, Mathf.Abs(now - needle));
                needle = now;
                if (stations.Add((int)Get("radioStation")))
                    turns++;
                for (int k = 0; k < hums.Length; k++)
                {
                    float volume = hums[k] ? hums[k].volume : 0;
                    jump = Mathf.Max(jump, Mathf.Abs(volume - before[k]));
                    before[k] = volume;
                }
                speech = Mathf.Max(speech, before[6]);
                tune = ((AudioSource[])Get("tunes"))[8].volume;
            }
            float Loud(string id)
            {
                var data = new float[clips[id].samples];
                clips[id].LoadAudioData();
                clips[id].GetData(data, 0);
                return Mathf.Sqrt(data.Average(v => v * v));
            }
            Expect(turns >= 4 && needleJump < .08f, $"26 {turns} Sender, Zeiger höchstens {needleJump:0.000} je Bild");
            Expect(jump <= .04f, $"26 Lautstärken ohne Sprung, höchstens {jump:0.000} je Bild");
            float voiceLoud = speech * new[] { "tunerVoice0", "tunerVoice1", "tunerVoice2" }.Max(Loud),
                tuneLoud = tune * Loud("musicRich");
            Expect(speech > 0 && voiceLoud <= tuneLoud, $"26 Sprecher höchstens {voiceLoud:0.0000}, Stadtmusik {tuneLoud:0.0000} (Lautheit am Gerät)");
            Expect(before[7] > 0 && before[2] >= 0, $"28 Geräuschkulisse {before[7]:0.00}, Polizei {before[2]:0.00}, Nachrichten {before[3]:0.00}, Zeppelin {before[4]:0.00}");
            Place("Ride", 0, 0, 0, 0);
            for (int i = 0; i < 60; i++)
                Call("MixCityLife", 1f / 60);
            Expect((float)Get("cityHear") == 0 && hums.All(h => !h || h.volume == 0), "25 außerhalb der Stadt still");

            // 29: Routen gegen die Höhen der Stadt, über alle Reglergrenzen
            Place("City", 0, 40, 0, 0);
            var grid = new Dictionary<(int, int), float>();
            foreach (string part in new[] { "cityCore", "cityRowLA", "cityRowLB", "cityRowRA", "cityRowRB", "cityTrain" })
                Raise(grid, "HighwayModels", part, 0, 0);
            Raise(grid, "HighwayModels", "cityPalace", 0, 229);
            Raise(grid, "HubModels", "hubGantry", 0, 76);
            Raise(grid, "CityModels", "parkTower", -36, 126);
            Raise(grid, "ErrandModels", "erVilla", 36, 112);
            string[] kinds = { "Polizei", "Nachrichten", "Zeppelin" },
                heights = { "airPoliceHigh", "airNewsHigh", "airZepHigh" };
            // Hüllen: Rotor mit Heck, Zeppelin mit seinen 4 m Rand
            (Vector3 low, Vector3 top)[] hulls =
            {
                (new Vector3(-3.3f, -.3f, -4.6f), new Vector3(3.3f, 3, 3.3f)),
                (new Vector3(-3.3f, -.3f, -4.6f), new Vector3(3.3f, 3, 3.3f)),
                (new Vector3(-7.3f, -4.6f, -13.9f), new Vector3(7.3f, 3.5f, 13.9f)),
            };
            var flights = new List<Vector3>();
            float whole = (float)Get("flyClock");
            for (float t = 0; t < 60; t += .1f)
            {
                Set("flyClock", t);
                var flight = Call("Flight");
                flights.Add((Vector3)flight.GetType().GetField("Item1").GetValue(flight));
            }
            Set("flyClock", whole);
            for (int kind = 0; kind < 3; kind++)
                foreach (float route in new[] { 0f, 1f })
                {
                    float kept = Value(heights[kind]),
                        least = kind == 2 ? 42 : 36,
                        clear = 999,
                        jet = 999;
                    Tune("airRoute", route);
                    Tune(heights[kind], least);
                    float length = (float)Call("AirLength", kind);
                    for (float way = 0; way < length; way += 1)
                    {
                        object s = Call("AirSpot", kind, way);
                        var at = (Vector3)s.GetType().GetField("Item1").GetValue(s);
                        Quaternion turn = Quaternion.Euler(0, (float)s.GetType().GetField("Item2").GetValue(s), -(float)s.GetType().GetField("Item3").GetValue(s));
                        foreach (Vector3 f in flights)
                            jet = Mathf.Min(jet, (f - at).magnitude);
                        for (float u = 0; u <= 1; u += .1f)
                            for (float w = 0; w <= 1; w += .1f)
                            {
                                Vector3 p = at + turn * new Vector3(Mathf.Lerp(hulls[kind].low.x, hulls[kind].top.x, u), hulls[kind].low.y, Mathf.Lerp(hulls[kind].low.z, hulls[kind].top.z, w));
                                if (grid.TryGetValue((Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)), out float roof))
                                    clear = Mathf.Min(clear, p.y - roof);
                            }
                    }
                    Tune(heights[kind], kept);
                    Expect(clear > 2 && jet > 6, $"29 {kinds[kind]}, {(route > 0 ? "Ring" : "Allee")}, niedrigste Höhe: {(clear > 900 ? "nichts darunter" : clear.ToString("0.0") + " m über den Dächern")}, {jet:0.0} m zum Düsenflugzeug");
                }
            Tune("airRoute", 0f);
            // Rufen: binnen acht Sekunden über dem Motorrad, auch bei Anzahl 0
            Place("City", 0, 90, 0, 0);
            for (int kind = 0; kind < 2; kind++)
            {
                string number = kind == 0 ? "airPolice" : "airNews";
                Tune(number, 0f);
                Expect((int)Call("AirCount", kind) == 0, $"29 {kinds[kind]} abgeschaltet");
                Call("CallAir", kind);
                float near = 99;
                for (int i = 0; i < 8 * 90; i++)
                {
                    Call("Sim", 1f / 90);
                    object s = Call("AirSpot", kind, ((Vector3)Get("airWay"))[kind]);
                    var at = (Vector3)s.GetType().GetField("Item1").GetValue(s);
                    near = Mathf.Min(near, Vector2.Distance(new Vector2(at.x, at.z), (Vector2)Prop("BikeInCity")));
                }
                Expect(near < 20 && (int)Call("AirCount", kind) == 1, $"29 {kinds[kind]} gerufen, kommt auf {near:0.0} m heran");
                Tune(number, 1f);
            }

            CityCost(Tune);
            CityPictures(Tune);
        });

    /// <summary>Bildzeit bei 1280 x 800 von der Allee aus, je Fassung gemittelt.</summary>
    static void CityCost(Action<string, float> tune)
    {
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        string[] names = { "ohne Neues", "Mobiliar", "Laternen", "Luftverkehr", "alles samt Radio, Qualm und Spuren" };
        var spent = new double[names.Length];
        Place("City", 1, 30, 0, 12);
        Call("CalmBrakes");
        Ride(-1, 0, .7f);
        for (int round = 0; round < 7; round++)
            for (int k = 0; k < names.Length; k++)
            {
                bool all = k == 4;
                tune("cityLayers", all || k == 1 ? 3 : 0);
                tune("lampGlow", all || k == 2 ? .5f : 0);
                foreach (string number in new[] { "airPolice", "airNews", "airZep" })
                    tune(number, all || k == 3 ? 1 : 0);
                Set("airCalled", new float[3]);
                tune("radioSets", all ? 5 : 0);
                tune("brakeSmokeTime", all ? 1.6f : .1f);
                var watch = Stopwatch.StartNew();
                camera.targetTexture = screen;
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12;
                    LookFrom(InCity(3, 26, 2.4f), InCity(3 + 10 * Mathf.Sin(a), 26 + 10 * Mathf.Cos(a), 4));
                    Call("DrawScene", 1.6f);
                    Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
                    camera.Render();
                    RenderTexture.active = screen;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                }
                if (round > 0)
                    spent[k] += watch.Elapsed.TotalMilliseconds / 24 / 6;
                RenderTexture.active = null;
                camera.targetTexture = null;
            }
        for (int k = 0; k < names.Length; k++)
            Debug.Log($"FernHolo: Bildzeit {names[k]}: {spent[k]:0.00} ms");
        Expect(spent[4] < 16.6, $"60 Bilder/s auf diesem Rechner ({spent[4]:0.00} ms je Bild)");
        NoLook();
        UnityEngine.Object.DestroyImmediate(screen);
    }

    /// <summary>Bild mit Oberfläche. Wie in FernUi: Windows zeichnet sie hier anderthalbfach, also auch das Bild größer.</summary>
    static Color32[] WithGui(string name = null)
    {
        Vector2Int kept = size;
        size = new Vector2Int(1920, 1200);
        FernUi.Attach(game, size);
        try
        {
            return Render(name, true);
        }
        finally
        {
            size = kept;
            FernUi.Attach(game, size);
        }
    }

    static void CityPictures(Action<string, float> tune)
    {
        void Shot(string name, Vector3 eye, Vector3 at)
        {
            LookFrom(eye, at);
            Render(name);
        }
        Vector3 Air(int kind, float ahead = 0)
        {
            object s = Call("AirSpot", kind, ((Vector3)Get("airWay"))[kind] + ahead);
            var at = (Vector3)s.GetType().GetField("Item1").GetValue(s);
            return InCity(at.x, at.z, at.y);
        }
        Place("City", 1, 34, 0, 0);
        Call("EnterCity");
        Sim(1);
        NoLook();
        WithGui("01_spielkamera");
        Shot("02_allee", InCity(3, 26, 2.4f), InCity(12, 70, 5));
        Shot("03_gehweg", InCity(27, 30, 1.8f), InCity(34, 46, 1.6f));
        Shot("04_gehweg_links", InCity(-30, 104, 1.8f), InCity(-34, 122, 1.6f));
        tune("cityLayers", 0);
        tune("lampGlow", 0);
        Shot("02_allee_ohne", InCity(3, 26, 2.4f), InCity(12, 70, 5));
        Shot("03_gehweg_ohne", InCity(27, 30, 1.8f), InCity(34, 46, 1.6f));
        tune("cityLayers", 3);
        tune("lampGlow", .5f);

        // Bremsen: von der Seite und in der Spielkamera
        Place("City", 1, 30, 0, 12);
        Call("CalmBrakes");
        Ride(0, 0, .05f);
        Set("bikeSpeed", 12f);
        Ride(-1, 0, .75f);
        Vector3 bike = (Vector3)Prop("CarFloor") + Bike3;
        Shot("05_bremsen", bike + new Vector3(4.5f, 1.8f, 1), bike + new Vector3(0, .5f, -2.5f));
        NoLook();
        WithGui("06_bremsen_spielkamera");
        Ride(0, 0, 3);
        Shot("07_spuren", bike + new Vector3(2.2f, 1.7f, 1.5f), bike + new Vector3(0, 0, -3));

        // Angeber bremst
        Place("City", 12, 60, 0, 0);
        Call("ResetErrands");
        Call("CalmBrakes");
        var errands = (IList)Get("errands");
        if ((bool)Call("CarFlair"))
        {
            object show = errands.Cast<object>().First(e => (float)Of(e, "flair") > 0);
            Sim(2);
            var spot = (Vector3)Of(show, "at");
            float way = Mathf.Cos((float)Of(show, "turn") * Mathf.Deg2Rad);
            Shot("08_wagen_bremst", InCity(spot.x + 5.5f, spot.z - 5 * way, 2), InCity(spot.x, spot.z - 1.5f * way, .5f));
        }

        // Fehlzündung
        Place("City", 2, 40, 0, 0);
        Sim(.2f);
        foreach (int car in new[] { 1, 0 })
        {
            Call("CarBang", car);
            Set("clock", (float)Get("clock") + .08f);
            var parade = Call("Parade", ((float[])Get("paradeAt"))[car]);
            var at = (Vector2)parade.GetType().GetField("Item1").GetValue(parade);
            float turn = (float)parade.GetType().GetField("Item2").GetValue(parade);
            Vector3 back = Quaternion.Euler(0, turn, 0) * Vector3.back;
            Debug.Log($"FernHolo: Auspuffbild {car}: {at}, {turn}");
            Vector3 side = Quaternion.Euler(0, turn, 0) * Vector3.right;
            Shot(car == 1 ? "09_auspuff" : "10_auspuff_limousine", InCity(at.x, at.y, 1.3f) + back * 5.2f + side * 2.2f, InCity(at.x, at.y, .5f) + back * 2.4f);
            if (car == 1)
                Shot("11_radio_dach", InCity(at.x, at.y, 1.9f) + back * 2.6f + side * .5f, InCity(at.x, at.y, 1.3f));
        }
        Shot("12_radio_bar", InCity(-15.4f, 145.9f, 2), InCity(-16.1f, 148, 1.6f));
        for (int i = 0; i < 11; i++)
            if ((bool)Call("HasRadio", i))
            {
                var args = new object[] { i, null, null, null, null };
                typeof(Fernlicht).GetMethod("StreetCar", Any).Invoke(game, args);
                Vector3 at = (Vector3)Prop("CarFloor") + (Vector3)args[1],
                    back = Quaternion.Euler(0, (float)args[2], 0) * Vector3.back;
                Shot("13_radio_wagen" + i, at + back * 2.4f + Vector3.up * 1.9f, at + Vector3.up * 1.35f);
            }

        // Luftverkehr
        Place("City", 1, 60, 0, 0);
        Sim(.1f);
        Vector3 police = Air(0);
        Shot("14_polizei", police + new Vector3(7, -1.5f, 9), police + Vector3.up);
        Vector3 news = Air(1);
        Shot("15_nachrichten", news + new Vector3(7, -1.5f, -8), news + Vector3.up);
        Vector3 zep = Air(2);
        Shot("16_zeppelin", zep + new Vector3(20, -5, 12), zep);
        Call("CallAir", 0);
        Call("CallAir", 1);
        Set("airWay", new Vector3(((Vector3)Get("airWay")).x, ((Vector3)Get("airWay")).y, 75));
        Sim(1.5f);
        NoLook();
        WithGui("17_himmel_spielkamera");
        Shot("18_himmel", InCity(3, 40, 2), InCity(2, 90, 34));
        Shot("19_scheinwerfer", InCity(14, 44, 3), InCity(1, 62, 14));
        NoLook();
        // Untertitel des Radios
        Place("City", -11, 146, 0, 0);
        Call("TurnRadio");
        Sim(2.5f);
        Debug.Log($"FernHolo: Untertitel: spricht {Prop("RadioTalks")}, Stadt {Prop("InRichTown")}, Sender {Get("radioStation")}, Text {Call("Txt", "radio." + Get("radioStation"))}, Uhr {Get("clock")}, seit {Get("radioSaid")}");
        WithGui(null); // der Zeichensatz nimmt neue Buchstaben erst nach einem Bild auf
        Color32[] with = WithGui("20_radio_untertitel");
        float distance = (float)Of(Get("cfg"), "radioCaption");
        tune("radioCaption", 0);
        Color32[] without = WithGui(null);
        tune("radioCaption", distance);
        int letters = Different(with, without);
        Expect(letters > 600, $"26 Untertitel sichtbar, {letters} Pixel");
    }
}
