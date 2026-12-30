using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// Prüft KI-PLAN3.md: Bergung der Eiszelle durch Autokran und Abschleppauto, Kopflandung beider Insassen und den Abstand
// aller Fahrzeuge auf dem Autoplaneten. Einzeln und stumm im Batchmodus: -executeMethod FernGear.CheckRescueAlone
// Bilder: FernGear.ShowRescueAlone mit FERN_OUT, einzelne Zeitpunkte in Sekunden mit FERN_ONLY=2,5.5,9
public static partial class FernGear
{
    static readonly string[] Vehicles =
    {
        "junkCar", "junkVan", "junkPlane", "littleCar", "bigRig", "motorBike", "rideToy", "sportCar", "superCar", "luxCar",
        "jetPlane", "towCar", "craneBase", "digBase",
    };

    static float RescueNow
    {
        get => (float)Get("courtClock");
        set
        {
            Set("courtClock", value);
            Call("PoseRescue");
            // Im Spiel stellt TickCourt die Figur danach an ihren Platz in der Zelle
            Vector3 foot = (Vector3)Call("PodFoot", 0);
            Set("x", foot.x);
            Set("y", foot.y);
            Set("z", foot.z);
            Set("camY", foot.y);
        }
    }

    static float CraneBeat(int i) => ((float[])Get("beats"))[i];

    /// <summary>Alle gezeichneten Modelle eines Bildes mit ihrer Lage.</summary>
    static List<(string id, Matrix4x4 at, bool hero)> DrawnNow()
    {
        var found = new List<(string, Matrix4x4, bool)>();
        Action<string, Matrix4x4> probe = (id, at) => found.Add((id.TrimEnd('~'), at, (bool)Get("renderingPlayer")));
        FieldInfoOf("drawProbe").SetValue(null, probe);
        try
        {
            Pixels(48, 32);
        }
        finally
        {
            FieldInfoOf("drawProbe").SetValue(null, null);
        }
        return found;
    }

    static System.Reflection.FieldInfo FieldInfoOf(string name) => typeof(Fernlicht).GetField(name, Any);

    static void RescueWorld()
    {
        GaitWorld("FernRescue");
        Set("characterEditorOpen", false);
        Set("state", 1);
        Call("Spawn");
        Set("fade", 0f);
        Put(cfg, "yardOpen", 0f); // hier zählt das ruhende Schlussbild, das Aufstehen prüft FernHolo.Wake
        Call("ChapterJump", 16);
        Until(20, () => (int)Get("courtScene") == 8);
    }

    public static void CheckRescueAlone()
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
                Debug.Log("FernRescue: FEHLER " + description);
            }
        }
        try
        {
            RescueWorld();
            Require((int)Get("courtScene") == 8, "die Bergung beginnt nicht nach der Bruchlandung");
            var meshes = (IDictionary)Get("meshes");
            foreach (string id in Vehicles.Concat(new[] { "craneCab", "craneBoom", "craneYoke", "craneArm", "towWinch", "towHook", "bentFrame", "bentDoor", "bentShell", "doorShell" }))
                Require(meshes.Contains(id), "Modell fehlt: " + id);
            foreach (string id in new[] { "craneMotor", "hookShot", "doorRip", "headBonk" })
                Require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);
            CheckRescuePath(Require);
            CheckHeads(Require);
            CheckRescueLimits(Require);
            CheckParking(Require);
            MeasureCarPlanet();
            Debug.Log($"FernRescue: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }

    static Vector3 RiderAt(int i) => (Vector3)Get("podCentre") + ((Vector3[])Get("occupant"))[i];

    /// <summary>Spielt die Bergung einmal in Echtzeitschritten ab und misst Reihenfolge und Sprünge.</summary>
    static void CheckRescuePath(Action<bool, string> require)
    {
        for (int i = 1; i < 16; i++)
            if (i != 12 && i != 13) // Figur und Inuit fallen überlappend
                require(CraneBeat(i) > CraneBeat(i - 1), $"Zeitpunkt {i} liegt vor {i - 1}");
        Vector3 pod = (Vector3)Get("podCentre");
        var rider = new[] { RiderAt(0), RiderAt(1) };
        float podPace = 0,
            riderPace = 0,
            upside = 0,
            high = 0,
            lastClock = 0;
        bool ends = Until(60, () =>
        {
            if ((int)Get("courtScene") != 8)
                return true;
            Vector3 now = (Vector3)Get("podCentre");
            podPace = Mathf.Max(podPace, (now - pod).magnitude * 90);
            pod = now;
            high = Mathf.Max(high, now.y);
            for (int i = 0; i < 2; i++)
            {
                riderPace = Mathf.Max(riderPace, (RiderAt(i) - rider[i]).magnitude * 90);
                rider[i] = RiderAt(i);
            }
            upside = Mathf.Max(upside, Vector3.Angle((Quaternion)Get("podTurn") * Vector3.up, Vector3.up));
            lastClock = RescueNow;
            return false;
        });
        require(ends && (int)Get("courtScene") == 9, "die Bergung endet nicht im Schlussbild");
        Debug.Log($"FernRescue: Dauer {lastClock:0.0} s, Zelle höchstens {podPace:0.0} m/s, Insassen {riderPace:0.0} m/s, größter Winkel {upside:0} Grad");
        require(podPace < 9, $"die Zelle springt, {podPace:0.0} m/s");
        require(riderPace < 16, $"ein Insasse springt, {riderPace:0.0} m/s");
        require(upside > 178, $"die Zelle steht nie kopfüber, nur {upside:0} Grad");
        require((int)Get("returnStage") == 6, "falscher Fortschritt nach der Bergung");
        Vector3 end = (Vector3)Get("podCentre");
        Until(4, () => false);
        require((int)Get("courtScene") == 9 && (end - (Vector3)Get("podCentre")).magnitude < .2f, "das Schlussbild ist nicht stabil");
        require(Vector3.Angle((Quaternion)Get("podTurn") * Vector3.up, Vector3.down) < 6, "die leere Zelle hängt am Ende nicht kopfüber");
        // Ein Sprung oder ein geladener Stand zeigt dasselbe Ende
        Vector3 lies = RiderAt(0);
        Call("ChapterJump", 15);
        require((RiderAt(0) - lies).magnitude < .1f, "nach einem Sprung liegt die Figur woanders");
        Call("ChapterJump", 16);
        Until(20, () => (int)Get("courtScene") == 8);
    }

    /// <summary>Misst an den gezeichneten Eckpunkten, dass beide mit dem Kopf zuerst am Boden ankommen.</summary>
    static void CheckHeads(Action<bool, string> require)
    {
        float floor = Place("CarFloor").y;
        var meshes = (IDictionary)Get("meshes");
        bool dressed = (bool)Get("coat");
        for (int run = 0; run < 3; run++)
        {
            // Die Figur einmal mit und einmal ohne Schneeanzug, dazu der Inuit
            int i = run == 1 ? 1 : 0;
            Set("coat", run != 2);
            Call("PoseRescue"); // Die Kapuze verschiebt den Zeitpunkt der Landung
            RescueNow = CraneBeat(13 + i) + .001f;
            // Die Modelle des Inuit tragen eine 2 am Ende
            string low = "";
            float lowest = 99,
                feet = 99;
            foreach (var (id, at, hero) in DrawnNow())
            {
                bool inuit = id is "body2" or "belly2" or "beak2" or "harness2" or "head2" or "upper2" or "fore2" or "thigh2" or "shin2";
                if ((i == 0 ? !hero : hero || !inuit) || !(meshes[id] is Mesh))
                    continue;
                foreach (Vector3 corner in ((Mesh)meshes[id]).vertices)
                {
                    float y = at.MultiplyPoint3x4(corner).y - floor;
                    if (y < lowest)
                        (lowest, low) = (y, id);
                    if (id.Contains("shin") || id.Contains("foot"))
                        feet = Mathf.Min(feet, y);
                }
            }
            string who = run == 0 ? "Figur im Schneeanzug" : run == 1 ? "Inuit" : "Figur ohne Schneeanzug";
            Debug.Log($"FernRescue: {who} landet, tiefster Punkt {lowest * 100:0.0} cm ({low}), Beine ab {feet:0.00} m");
            require(lowest > -.09f && lowest < .06f, $"{who}: Kopf {lowest * 100:0.0} cm über dem Boden ({low})");
            require(feet > .7f, $"{who} landet nicht auf dem Kopf, Beine auf {feet:0.00} m");
            Quaternion turn = ((Quaternion[])Get("rescueTurn"))[i];
            require(Vector3.Angle(turn * Vector3.up, Vector3.down) < 14, $"{who} steht schief auf dem Kopf");
            // Der Weg nach draußen führt durch die Türöffnung
            RescueNow = CraneBeat(11 + i) + .42f;
            Matrix4x4 cell = Matrix4x4.TRS((Vector3)Get("podCentre"), (Quaternion)Get("podTurn"), Vector3.one * (float)Property("PodScale"));
            Vector3 gate = cell.inverse.MultiplyPoint3x4(RiderAt(i));
            require(gate.z < -.8f && Mathf.Abs(gate.x) < .45f && Mathf.Abs(gate.y) < .5f, $"{who} fällt nicht durch die Tür, {gate:0.00}");
        }
        Set("coat", dressed);
        float apart = ((Vector3)Call("HeadSpot", 0) - (Vector3)Call("HeadSpot", 1)).magnitude;
        require(apart > 1, $"beide landen ineinander, {apart:0.00} m");
    }

    /// <summary>Jeder Regler der neuen Seiten auf Minimum und Maximum: Reihenfolge, Boden und Landung bleiben gültig.</summary>
    static void CheckRescueLimits(Action<bool, string> require)
    {
        foreach (object tool in (Array)Call("Tools"))
        {
            string page = (string)Of(tool, "page");
            if (page != "Crane Rescue" && page != "Tow Hook" && page != "Head Landing")
                continue;
            string key = (string)Of(tool, "key");
            foreach (string side in new[] { "low", "high" })
            {
                ((Action<float>)Of(tool, "set"))((float)Of(tool, side));
                Call("PoseRescue");
                bool fine = true;
                for (int i = 1; i < 16; i++)
                    fine &= i == 12 || i == 13 || CraneBeat(i) >= CraneBeat(i - 1);
                float floor = Place("CarFloor").y;
                for (int i = 0; i < 2; i++)
                {
                    RescueNow = CraneBeat(13 + i);
                    Vector3 at = RiderAt(i);
                    fine &= !float.IsNaN(at.x) && Mathf.Abs(at.y - floor - (float)Call("HeadHigh", i)) < .05f;
                }
                RescueNow = CraneBeat(15);
                fine &= !float.IsNaN(((Vector3)Get("podCentre")).x);
                require(fine, $"{page}, {key} auf {side}");
            }
            ((Action<float>)Of(tool, "set"))((float)Of(tool, "standard"));
        }
        Call("PoseRescue");
    }

    static Vector2[] Corners(string id, Matrix4x4 at)
    {
        Bounds box = ((Mesh)((IDictionary)Get("meshes"))[id]).bounds;
        Vector3 Point(float x, float z) => at.MultiplyPoint3x4(new Vector3(x, 0, z));
        return new[] { Point(box.min.x, box.min.z), Point(box.max.x, box.min.z), Point(box.max.x, box.max.z), Point(box.min.x, box.max.z) }
            .Select(p => new Vector2(p.x, p.z))
            .ToArray();
    }

    /// <summary>Überlappung zweier Vierecke in Metern, 0 = getrennt.</summary>
    static float Overlap(Vector2[] a, Vector2[] b)
    {
        float least = 99;
        foreach (Vector2[] shape in new[] { a, b })
            for (int i = 0; i < 4; i++)
            {
                Vector2 edge = shape[(i + 1) % 4] - shape[i],
                    axis = new Vector2(edge.y, -edge.x).normalized;
                float a0 = a.Min(p => Vector2.Dot(p, axis)),
                    a1 = a.Max(p => Vector2.Dot(p, axis)),
                    b0 = b.Min(p => Vector2.Dot(p, axis)),
                    b1 = b.Max(p => Vector2.Dot(p, axis));
                least = Mathf.Min(least, Mathf.Min(a1, b1) - Mathf.Max(a0, b0));
            }
        return Mathf.Max(0, least);
    }

    /// <summary>Fahrzeuge zu mehreren Zeiten und mit Grenzwerten: Keines darf in einem anderen oder in der Mauer stehen.</summary>
    static void CheckParking(Action<bool, string> require)
    {
        var cases = new (string name, (string key, float value)[] with)[]
        {
            ("Vorgaben", new (string, float)[0]),
            ("groß", new[] { ("vehicleScale", 2f) }),
            ("klein", new[] { ("vehicleScale", .5f) }),
            ("eng", new[] { ("vehicleGap", 1f), ("parkGap", 0f) }),
            ("viele", new[] { ("carCount", 40f), ("truckCount", 12f), ("bikeCount", 40f), ("toyCount", 40f), ("beggarCount", 8f), ("richCount", 14f) }),
            ("Grenze nah", new[] { ("borderAt", 10f) }),
            ("Grenze fern, großer Krater", new[] { ("borderAt", 30f), ("craterSize", 2.4f) }),
        };
        foreach (var (name, with) in cases)
        {
            object[] kept = with.Select(w => Of(cfg, w.key)).ToArray();
            foreach (var (key, value) in with)
                Put(cfg, key, value);
            float worst = 0;
            string pair = "";
            int most = 0;
            for (int step = 0; step < 9; step++)
            {
                RescueNow = step < 6 ? CraneBeat(15) * step / 5f : CraneBeat(15);
                Set("clock", (float)Get("clock") + 2.37f);
                var here = DrawnNow().Where(d => Vehicles.Contains(d.id)).ToList();
                most = Mathf.Max(most, here.Count);
                var shapes = here.Select(d => Corners(d.id, d.at)).ToList();
                for (int i = 0; i < shapes.Count; i++)
                for (int k = 0; k < i; k++)
                {
                    float deep = Overlap(shapes[i], shapes[k]);
                    if (deep > worst)
                        (worst, pair) = (deep, here[i].id + " in " + here[k].id);
                }
            }
            Debug.Log($"FernRescue: {name}: {most} Fahrzeuge, größte Überschneidung {worst * 100:0.0} cm {pair}");
            require(worst < .001f, $"{name}: {pair}, {worst * 100:0.0} cm");
            require(most >= 20, $"{name}: nur {most} Fahrzeuge");
            for (int i = 0; i < with.Length; i++)
                Put(cfg, with[i].key, kept[i]);
        }
    }

    /// <summary>Bildzeit und Dreiecke bei 1280 x 800 im Schlussbild, abwechselnd ohne und mit Fernmodellen.</summary>
    static void MeasureCarPlanet()
    {
        Call("CourtPhase", 9);
        var meshes = (IDictionary)Get("meshes");
        object kept = Of(cfg, "carDetail");
        var spent = new double[2];
        var tris = new long[2];
        const int Rounds = 6,
            Frames = 12;
        for (int round = -1; round < Rounds; round++)
            for (int mode = 0; mode < 2; mode++)
            {
                Put(cfg, "carDetail", mode == 0 ? 9999f : kept);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < Frames; i++)
                {
                    RescueNow = 32f * i / Frames;
                    Pixels(1280, 800);
                }
                if (round < 0)
                {
                    long sum = 0;
                    Action<string, Matrix4x4> probe = (id, at) => sum += meshes[id] is Mesh mesh ? mesh.GetIndexCount(0) / 3 : 0;
                    RescueNow = 8;
                    FieldInfoOf("drawProbe").SetValue(null, probe);
                    Pixels(48, 32);
                    FieldInfoOf("drawProbe").SetValue(null, null);
                    tris[mode] = sum;
                }
                else // der erste Durchgang wärmt nur auf
                    spent[mode] += watch.Elapsed.TotalMilliseconds;
            }
        Put(cfg, "carDetail", kept);
        Debug.Log($"FernRescue: Bildzeit samt Auslesen {spent[0] / Rounds / Frames:0.0} ms ohne, {spent[1] / Rounds / Frames:0.0} ms mit Fernmodellen, einzeln gezeichnete Dreiecke {tris[0]} und {tris[1]}");
    }

    /// <summary>Bilder in 1280 x 800 zu gleichmäßig verteilten oder gewählten Zeitpunkten.</summary>
    public static void ShowRescueAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            only = Environment.GetEnvironmentVariable("FERN_ONLY");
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
            RescueWorld();
            float end = CraneBeat(15);
            IEnumerable<float> times = string.IsNullOrEmpty(only)
                ? Enumerable.Range(0, 24).Select(i => end * i / 23f)
                : only.Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture));
            foreach (float t in times)
            {
                if (t > end && (int)Get("courtScene") == 8)
                    Call("CourtPhase", 9);
                RescueNow = t > end ? t - end : t;
                Set("clock", (float)Get("clock") + .31f);
                Pixels(48, 32);
                Keep("bergung_" + t.ToString("00.0", CultureInfo.InvariantCulture));
            }
            Debug.Log("FernRescue: Bilder fertig, Dauer " + end.ToString("0.0", CultureInfo.InvariantCulture));
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
