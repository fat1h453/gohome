using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Party, Rich Girl, Champagner und erster Sprung (KI-Plan 07, mds/PARTY.md).
/// Aufruf über -executeMethod FernHolo.Party (ohne -quit), Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static readonly Dictionary<string, Vector3[]> partyFaces = new Dictionary<string, Vector3[]>();

    /// <summary>Dreiecke eines Modells als Punktfolge, aus der Datei gelesen: Die Netze im Spiel sind nicht lesbar.</summary>
    static Vector3[] Faces(string id)
    {
        if (partyFaces.Count == 0)
            foreach (string file in new[] { "VehicleModels", "PlanetModels", "ErrandModels", "CityFunModels", "PartyModels" })
            {
                byte[] data = Resources.Load<TextAsset>(file).bytes;
                int at = 4;
                for (int n = BitConverter.ToInt32(data, 0); n > 0; n--)
                {
                    string name = System.Text.Encoding.ASCII.GetString(data, at, 16).TrimEnd('\0');
                    int points = BitConverter.ToInt32(data, at + 16),
                        corners = BitConverter.ToInt32(data, at + 20),
                        from = at + 24;
                    var faces = new Vector3[corners];
                    for (int i = 0; i < corners; i++)
                    {
                        int p = from + 16 * BitConverter.ToInt32(data, from + 16 * points + 4 * i);
                        faces[i] = new Vector3(BitConverter.ToSingle(data, p), BitConverter.ToSingle(data, p + 4), BitConverter.ToSingle(data, p + 8));
                    }
                    partyFaces[name] = faces;
                    at = from + 16 * points + 4 * corners;
                }
            }
        return partyFaces.TryGetValue(id, out Vector3[] found) ? found : Array.Empty<Vector3>();
    }

    /// <summary>Zeichnet einmal und liefert alle gezeichneten Modelle mit Lage.</summary>
    static List<(string id, Matrix4x4 at)> PartyDrawn(string shot, List<Color32[]> shots = null)
    {
        var list = new List<(string, Matrix4x4)>();
        var probe = typeof(Fernlicht).GetField("drawProbe", Any);
        probe.SetValue(null, (Action<string, Matrix4x4>)((id, at) => list.Add((id, at))));
        Color32[] picture = Render(shot);
        probe.SetValue(null, null);
        shots?.Add(picture);
        return list;
    }

    /// <summary>Name des Modells, das zwischen Auge und Ziel steht, oder null.</summary>
    static string Blocker(List<(string id, Matrix4x4 at)> drawn, Vector3 eye, Vector3 to, float stop, params string[] except)
    {
        Vector3 way = to - eye;
        float length = way.magnitude - stop;
        way.Normalize();
        foreach (var (id, at) in drawn)
        {
            if (Array.IndexOf(except, id) >= 0 || id is "partyDeck" or "partyDeck~" || (((Vector3)at.GetColumn(3)) - to).magnitude > 12)
                continue;
            Vector3[] faces = Faces(id);
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = at.MultiplyPoint3x4(faces[i]),
                    u = at.MultiplyPoint3x4(faces[i + 1]) - a,
                    v = at.MultiplyPoint3x4(faces[i + 2]) - a,
                    p = Vector3.Cross(way, v);
                float det = Vector3.Dot(u, p);
                if (Mathf.Abs(det) < 1e-9f)
                    continue;
                Vector3 t = eye - a,
                    q = Vector3.Cross(t, u);
                float s = Vector3.Dot(t, p) / det,
                    r = Vector3.Dot(way, q) / det,
                    far = Vector3.Dot(v, q) / det;
                if (s >= 0 && r >= 0 && s + r <= 1 && far > .1f && far < length)
                    return id;
            }
        }
        return null;
    }

    static float GapTo(Vector3 p, Vector3[] faces, Matrix4x4 at, out bool inside)
    {
        float best = 99;
        inside = false;
        for (int i = 0; i < faces.Length; i += 3)
        {
            Vector3 a = at.MultiplyPoint3x4(faces[i]),
                b = at.MultiplyPoint3x4(faces[i + 1]),
                c = at.MultiplyPoint3x4(faces[i + 2]),
                n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f)
                continue;
            n.Normalize();
            float h = Vector3.Dot(p - a, n);
            if (Mathf.Abs(h) >= best)
                continue;
            Vector3 q = p - n * h;
            if (Vector3.Dot(Vector3.Cross(b - a, q - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, q - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, q - c), n) >= 0)
                best = Mathf.Abs(h);
        }
        return best;
    }

    static Vector3 OnDeck(float x0, float z0, float high = 0) => (Vector3)Prop("CarFloor") + (Vector3)Call("DeckSpot", x0, z0, high);

    static void PlaceOnDeck(float x0, float z0, float turn)
    {
        Place("City", 0, 30, 0, 0);
        Set("onDeck", true);
        Set("liftClock", -1f);
        Set("bikeAt", (Vector3)Call("DeckSpot", x0, z0, 0f));
        Set("bikeTurn", turn);
    }

    static Vector2 AtDeck()
    {
        Vector3 d = (Vector3)Get("bikeAt") - (Vector3)Call("DeckSpot", 0f, 0f, 0f);
        return new Vector2(d.x, d.z);
    }

    static bool Jumps()
    {
        Set("jumpCool", 0f);
        Set("jump", true);
        Call("Sim", 1f / 90);
        bool air = (bool)Get("bikeAir");
        Sim(1.6f);
        return air;
    }

    public static void Party() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            foreach (string id in new[]
            {
                "champCan", "champCork", "champFoam", "champBlob", "champBucket", "canGlass", "canFlute", "canMini", "canTray", "richGirl", "richGirl~", "girlHair", "girlWheel", "girlLid", "girlRod", "girlJoint",
                "girlBlade", "bikeEyeWide", "bikeIrisWide", "partyDeck", "partyBar", "partyFloor", "partyTilesA", "partyTilesB", "partyBall", "partyDesk", "djPhones", "tuxBow", "tuxHat",
            })
                Expect(((Dictionary<string, Mesh>)Get("meshes")).ContainsKey(id), "Modell " + id);
            foreach (string id in new[] { "partyBeat", "champPop", "champFizz", "wiperRub" })
            {
                var clip = ((Dictionary<string, AudioClip>)Get("clips"))[id];
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                float most = 0;
                foreach (float s in data)
                    most = Mathf.Max(most, Mathf.Abs(s));
                Expect(most > .05f && most <= 1, $"Klang {id}, Spitze {most:0.00}");
            }

            // Spielstand: alte Stände behalten den Sprung, neue nur mit Champagner
            void Load(bool washed, int jumps, float clean)
            {
                PlayerPrefs.SetInt("fernlicht.bikeWashed", washed ? 1 : 0);
                foreach (string key in new[] { "fernlicht.bikeJumps", "fernlicht.bikeClean", "fernlicht.girlMet" })
                    PlayerPrefs.DeleteKey(key);
                if (jumps >= 0)
                {
                    PlayerPrefs.SetInt("fernlicht.bikeJumps", jumps);
                    PlayerPrefs.SetFloat("fernlicht.bikeClean", clean);
                }
                Call("LoadPlanet", true);
            }
            Load(true, -1, 0);
            Expect((bool)Get("bikeJumps") && (float)Get("bikeClean") == .75f, "04 alter Stand nach der Wäsche behält den Sprung");
            Load(false, -1, 0);
            Expect(!(bool)Get("bikeJumps") && (float)Get("bikeClean") == 0, "04 alter Stand ohne Wäsche ohne Sprung");
            Load(true, 0, .5f);
            Expect(!(bool)Get("bikeJumps") && (float)Get("bikeClean") == .5f, "04 neuer Stand: gewaschen, aber noch kein Sprung");
            Set("bikeJumps", true);
            Set("girlMet", true);
            Set("bikeClean", .75f);
            Call("SavePlanet");
            Call("LoadPlanet", true);
            Expect((bool)Get("bikeJumps") && (bool)Get("girlMet") && (float)Get("bikeClean") == .75f, "04 Sprung und Sauberkeit bleiben gespeichert");
            var keys = (string[])typeof(Fernlicht).GetField("SessionKeys", Any).GetValue(null);
            Expect(Array.IndexOf(keys, "fernlicht.bikeJumps") >= 0 && Array.IndexOf(keys, "fernlicht.bikeClean") >= 0, "04 ein neues Spiel löscht beides");
            Load(false, 0, 0);
            Set("barrierBroken", true); // LoadPlanet restores the gate, too.

            // Kein Sprung vor und nach der Wäsche
            Place("City", 0, 30, 0, 0);
            Expect(!Jumps(), "04 schmutzig kein Sprung");
            Place("City", -18, 24, 0, 0);
            Ride(0, 0, (float)Of(cfg, "washTime") + (float)Of(cfg, "botApproach") + 5.4f);
            Expect((bool)Get("bikeWashed") && !(bool)Get("bikeJumps") && (float)Get("bikeClean") == .5f, "04 die Waschstraße gibt keinen Sprung mehr");
            float lift = 0;
            Ride(0, 0, (float)Of(cfg, "mirrorTime") + 3, () => lift = Mathf.Max(lift, (float)Prop("JoyLift")));
            Ride(1, 0, .15f);
            Ride(0, 0, 1);
            Expect((float)Get("showClock") < 0 && lift == 0, "04 die Spiegelszene endet ohne Hüpfer");
            Place("City", 0, 30, 0, 0);
            Expect(!Jumps(), "04 gewaschen noch kein Sprung");

            // Wege auf dem Deck
            Func<Vector2, bool> free = p =>
            {
                Vector3 want = (Vector3)Call("DeckSpot", p.x, p.y, 0f),
                    got = (Vector3)Call("CityFree", want);
                return (want - got).magnitude < .01f;
            };
            PlaceOnDeck(0, -8, 0);
            var seen = new HashSet<(int, int)> { (0, -32) };
            var open = new Queue<(int, int)>(seen);
            while (open.Count > 0)
            {
                var (i, j) = open.Dequeue();
                foreach (var next in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) })
                    if (Mathf.Abs(next.Item1) < 40 && Mathf.Abs(next.Item2) < 40 && free(new Vector2(next.Item1, next.Item2) * .25f) && seen.Add(next))
                        open.Enqueue(next);
            }
            Expect(seen.Contains((0, 4)) && seen.Contains((0, 20)) && seen.Contains((-4, 20)), $"Halt, Platz davor und Kellnerweg erreichbar ({seen.Count} freie Felder)");
            foreach (var (name, p) in new[] { ("Rich Girl", new Vector2(2.75f, 1.62f)), ("Bar", new Vector2(-8, -1)), ("Pult", new Vector2(-2, 7.5f)), ("Smoking", new Vector2(6.5f, -6)), ("Tänzerin", new Vector2(5, 7.6f)), ("Gast", new Vector2(-4, -2)) })
                Expect(!free(p), "fest: " + name);

            // Ankunft
            var shots = new List<Color32[]>();
            Set("bikeWashed", true);
            Set("bikeClean", .5f);
            Set("partyClock", 0f);
            PlaceOnDeck(0, -8, 0);
            NoLook();
            Sim(1.5f);
            PartyDrawn("party_arrive", shots);
            LookFrom(OnDeck(-8.5f, -8.5f, 5.5f), OnDeck(1.5f, 2, 0));
            PartyDrawn("party_total", shots);
            LookFrom(OnDeck(8.5f, -9, 5), OnDeck(-2, 3, 0));
            PartyDrawn("party_total2", shots);
            LookFrom(OnDeck(-5.8f, 2.6f, 1.7f), OnDeck(-8, -1.5f, 1));
            PartyDrawn("party_bar", shots);
            LookFrom(OnDeck(1.5f, 3.6f, 2), OnDeck(5, 7.5f, 1.2f));
            PartyDrawn("party_dance", shots);
            LookFrom(OnDeck(-2, 3.2f, 1.9f), OnDeck(-2.3f, 8, 1.1f));
            PartyDrawn("party_dj", shots);
            LookFrom(OnDeck(2.6f, -3.2f, 1.8f), OnDeck(6.5f, -5, .7f));
            PartyDrawn("party_tux", shots);
            LookFrom(OnDeck(-3.9f, 3.9f, 1.5f), OnDeck(-6.2f, 4.4f, 1));
            PartyDrawn("party_waiter", shots);
            LookFrom(OnDeck(-1, 3.4f, 1.3f), OnDeck(2.3f, 1.7f, 1));
            PartyDrawn("girl_front", shots);
            LookFrom(OnDeck(-.6f, 1.62f, 1.05f), OnDeck(2.3f, 1.62f, .95f));
            PartyDrawn("girl_face", shots);
            LookFrom(OnDeck(5.5f, -2, 2.6f), OnDeck(2.9f, 1.6f, .9f));
            PartyDrawn("girl_back", shots);
            NoLook();
            Expect(!Jumps(), "04 auf der Party vor dem Knall kein Sprung");

            // Von selbst, mit leeren Texten
            Set("partyClock", 20f);
            PlaceOnDeck(.3f, .4f, 10);
            Sim((float)Of(cfg, "girlAuto") + .3f);
            Expect((float)Get("girlClock") >= 0, "startet nach 3 s Stehen von selbst");
            // Abbruch mitten in der Szene
            Sim(4);
            Call("CalmPlanet");
            Expect((float)Get("girlClock") < 0 && !(bool)Get("bikeJumps") && !(bool)Get("girlMet"), "Abbruch lässt alles beim Alten");
            Sim(.1f);

            // Per Taste, ganz ansehen
            PlaceOnDeck(.5f, .2f, -14);
            Set("partyClock", 20f);
            Sim(.5f);
            Render(null);
            PartyDrawn("scene_prompt");
            Render("scene_prompt_ui", true);
            Set("use", true);
            Sim(.1f);
            Expect((float)Get("girlClock") >= 0, "Taste X startet die Szene");
            float touch = 2.8f,
                pop = (float)Prop("GirlPop"),
                hop = (float)Prop("GirlHop"),
                end = (float)Prop("GirlEnd");
            void Until(float time)
            {
                for (int i = 0; i < 3000 && (float)Get("girlClock") >= 0 && (float)Get("girlClock") < time; i++)
                {
                    Call("Sim", 1f / 90);
                    if (i % 6 == 0)
                    {
                        Call("BikeCamera"); // sonst fehlt der Kamera der Übergang
                        Call("BlendBikeCamera");
                    }
                }
            }
            var camera = (Camera)Get("viewCamera");
            foreach (float time in new[] { .9f, 1.7f, 2.2f, 2.5f })
            {
                Until(time);
                PartyDrawn($"scene_{time:0.0}".Replace(',', '.'), shots);
            }
            float widest = 0,
                deepest = 9;
            foreach (float time in new[] { touch + .2f, touch + .6f, touch + 1, hop + .15f, hop + .3f, hop + .55f, touch + 2.4f, touch + 3.1f })
            {
                Until(time);
                var drawn = PartyDrawn($"touch_{time:0.00}".Replace(',', '.'), shots);
                Matrix4x4 steer = drawn.Find(d => d.id == "bikeSteer").at,
                    blade = Matrix4x4.zero;
                float near = 99;
                foreach (var (id, at) in drawn)
                    if (id == "girlBlade" && ((Vector3)at.GetColumn(3) - (Vector3)steer.GetColumn(3)).magnitude < 2)
                        blade = at;
                Vector3 touchAt = Vector3.zero;
                for (float z = -.3f; z <= .3f; z += .02f)
                {
                    Vector3 p = blade.MultiplyPoint3x4(new Vector3(0, -.07f, z));
                    float gap = GapTo(p, Faces("bikeSteer"), steer, out _);
                    if (gap < near)
                        (near, touchAt) = (gap, p);
                }
                widest = Mathf.Max(widest, near);
                Vector3 eye = camera.transform.position,
                    iris = steer.MultiplyPoint3x4(new Vector3(0, 1.02f, .93f));
                Vector3 a2 = camera.WorldToViewportPoint(touchAt),
                    b2 = camera.WorldToViewportPoint(iris);
                string hidesTouch = Blocker(drawn, eye, touchAt + Vector3.up * .03f, .1f, "girlBlade", "girlRod", "girlJoint"),
                    hidesEye = Blocker(drawn, eye, iris, .12f, "bikeEyeWide", "bikeIrisWide", "bikeLid", "bikeEyeball", "bikeIris");
                Expect(a2.x > .05f && a2.x < .95f && a2.y > .05f && a2.y < .95f && b2.x > .05f && b2.x < .95f && b2.y > .05f && b2.y < .95f,
                    $"03 {time:0.0} s: Berührung ({a2.x:0.00}, {a2.y:0.00}) und Auge ({b2.x:0.00}, {b2.y:0.00}) im Bild, Abstand der Lippe {near * 100:0.0} cm");
                Expect(hidesTouch == null && hidesEye == null, $"03 {time:0.0} s: nichts verdeckt (Berührung: {hidesTouch ?? "frei"}, Auge: {hidesEye ?? "frei"})");
                Expect(drawn.Exists(d => d.id == "bikeEyeWide"), "03 das Auge ist aufgerissen");
                // Der Wischer steckt nicht in Motorrad oder Motorhaube
                deepest = Mathf.Min(deepest, near);
            }
            Expect(widest <= .03f, $"03 der Wischer bleibt am Helm, auch im Aufsprung (höchstens {widest * 100:0.0} cm)");
            float high = 0;
            Call("CalmPlanet");
            Set("onDeck", true);
            Call("ForceGirl", hop - .05f);
            Ride(0, 0, 1, () => high = Mathf.Max(high, (float)Prop("JoyLift")));
            Expect(high > .4f && high < .5f, $"04 Aufsprung beim Streicheln {high:0.00} m");
            Expect(!(bool)Get("bikeJumps"), "04 vor dem Knall noch nicht freigeschaltet");
            foreach (float time in new[] { pop - .1f, pop + .06f, pop + .25f, pop + .6f, pop + 1.2f, pop + 2.2f })
            {
                Until(time);
                var drawn = PartyDrawn($"pop_{time - pop:0.00}".Replace(',', '.'), shots);
                if (time > pop && time < pop + 1)
                {
                    Expect(drawn.Exists(d => d.id == "champFoam") && drawn.Exists(d => d.id == "fuelDrop"), "01 der Knall spritzt Benzin");
                    Expect((bool)Get("bikeJumps") && (float)Get("bikeClean") == .75f, "04 mit dem Knall frei und sauberer");
                }
            }
            Until(99);
            Expect((float)Get("girlClock") < 0, "Szene endet");
            Sim(.5f);
            Render("after_ui", true);
            Expect(Jumps(), "04 danach springt das Motorrad");
            Sim(2);
            Expect((float)Get("girlClock") < 0, "die Szene wiederholt sich nicht von selbst");

            // Überspringen
            Call("ForceGirl", 0f);
            Set("bikeJumps", false);
            Set("bikeClean", .5f);
            Sim(1);
            Set("use", true);
            Sim(.1f);
            Expect((float)Get("girlClock") < 0 && (bool)Get("bikeJumps") && (bool)Get("girlMet") && (float)Get("bikeClean") == .75f, "X überspringt mit demselben Endstand");
            Sim(3);

            // Zurück in den Aufzug
            PlaceOnDeck(0, 1, 180);
            Set("liftArmed", true);
            Ride(.35f, 0, 12, () =>
            {
                if ((float)Get("liftClock") >= 0)
                    Set("throttle", 0f);
            });
            Ride(0, 0, (float)Of(cfg, "liftTime") + .5f);
            Expect(!(bool)Get("onDeck") && Bike3.y < 1, "zurück nach unten");

            // Sauberkeitsstufen
            Place("City", 0, 30, 0, 0);
            var steps = new List<Color32[]>();
            foreach (float clean in new[] { 0f, .5f, .75f, 1f })
            {
                Set("bikeClean", clean);
                Set("dirtClean", -1f);
                Set("bikePride", clean);
                Place("City", 0, 30, 0, 0);
                Sim(.2f);
                Vector3 at = (Vector3)Prop("CarFloor") + Bike3;
                LookFrom(at + new Vector3(-1.5f, 1.5f, 2.6f), at + new Vector3(0, .95f, .2f));
                steps.Add(Render("clean_" + Mathf.RoundToInt(clean * 100)));
                Debug.Log($"FernHolo: Stufe {clean}: Lid {(float)Call("PrideLid"):0.0} Grad, Schmutz {(float)Prop("DirtLeft"):0.00}");
            }
            Sheet("clean", steps);

            // Aufwand oben und Blick von unten
            Set("bikeClean", .75f);
            PlaceOnDeck(0, -8, 0);
            NoLook();
            Sim(1);
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 40; i++)
                Call("DrawScene", 1.6f);
            double draw = watch.Elapsed.TotalMilliseconds / 40;
            int count = 0;
            var meshes = (Dictionary<string, Mesh>)Get("meshes");
            foreach (var (id, _) in PartyDrawn(null))
                if (meshes.TryGetValue(id, out Mesh mesh))
                    count += (int)mesh.GetIndexCount(0) / 3;
            watch.Restart();
            for (int i = 0; i < 300; i++)
                Call("Sim", 1f / 90);
            Debug.Log($"FernHolo: auf dem Deck {count} Dreiecke vor dem Ausblenden, Zeichnen {draw:0.00} ms, Simulation {watch.Elapsed.TotalMilliseconds / 300:0.00} ms");
            Place("City", 22, 168, 0, 0);
            Set("onDeck", false);
            Sim(.5f);
            LookFrom(CityAt(12, 160, 3), CityAt(23, 200, 10));
            PartyDrawn("party_below", shots);

            // Luftverkehr über dem Bogen (Oberkante 16.93)
            float lowest = 99;
            for (int kind = 0; kind < 3; kind++)
                for (float way = 0; way < (float)Call("AirLength", kind); way += 1)
                {
                    object spot = Call("AirSpot", kind, way);
                    var p = (Vector3)spot.GetType().GetField("Item1").GetValue(spot);
                    if (p.x > 4 && p.x < 40 && p.z > 188 && p.z < 224)
                        lowest = Mathf.Min(lowest, p.y);
                }
            Expect(lowest > 21, $"Hubschrauber und Zeppelin über der Party: tiefster Punkt {lowest:0.0} m");
            Sheet("party", shots);
        });
}
