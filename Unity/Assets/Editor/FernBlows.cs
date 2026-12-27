using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// Prüft und misst die Angriffsbewegungen der Tiere. Jede Art greift eine stehende Figur an, gezeichnet wird wie im
/// Spiel mit Zwischenständen. Gemessen werden der größte Sprung eines Körperteils je Bild (ohne das Laufen selbst) und
/// der Zeitpunkt der weitesten Bewegung nach vorne gegenüber dem Schaden.
/// FernCheck.Run ruft Check auf. Tabelle und Bildfolgen: -executeMethod FernBlows.Run mit FERN_OUT = Zielordner,
/// freiwillig FERN_ANIMALS = nur diese Arten, mit Komma.
/// </summary>
public static class FernBlows
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Step = 1f / 90;

    /// <summary>Was während des Angriffs passiert.</summary>
    public enum Ending
    {
        Hit, // die Figur bleibt stehen und wird getroffen
        Miss, // die Figur weicht kurz vor dem Biss aus
        Kill, // der Biss tötet die Figur
        Beaten, // das Tier wird kurz nach dem Biss besiegt
        BeatenEarly, // das Tier wird beim Ausholen besiegt
    }

    /// <summary>Messwerte eines Angriffs.</summary>
    public class Result
    {
        public float jump; // größte Bewegung eines Körperteils in einem Bild (m)
        public string part = "-"; // dieses Teil
        public float when; // Zeitpunkt gegenüber dem Biss (s)
        public float peak; // weiteste Reichweite nach vorne, Zeitpunkt gegenüber dem Biss (s)
        public float reach; // diese Reichweite (m)
        public float share; // Anteil dieser Reichweite, der beim Biss schon zu sehen ist
        public int stuck; // stehende Bilder mitten in der Bewegung
        public bool struck; // der Angriff kam zustande
        public bool broken; // ungültige Zahlen
    }

    internal static readonly string[] Attackers =
    {
        "fox",
        "squirrel",
        "beetle",
        "wolf",
        "crab",
        "fish",
        "gorilla",
        "lizard",
        "monkey",
        "husky",
        "rescueDog",
        "bear",
        "brownBear",
        "shark",
        "scorpion",
        "snake",
        "fireDino",
        "wasp",
        "bird",
        "bee",
    };

    static readonly bool trace = Environment.GetEnvironmentVariable("FERN_TRACE") == "1"; // schnelle Teile auflisten
    internal static Fernlicht game;
    static readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();
    static readonly Dictionary<string, MethodInfo> methods = new Dictionary<string, MethodInfo>();

    // Gezeichnete Teile des beobachteten Tiers: Mitte und drei Punkte auf den Achsen, damit auch Drehungen zählen
    static Dictionary<string, Vector3[]> now = new Dictionary<string, Vector3[]>();
    static Dictionary<string, Vector3[]> before = new Dictionary<string, Vector3[]>();
    static readonly Dictionary<string, int> seen = new Dictionary<string, int>();

    // Flammen, Zeichen und schwirrende Flügel springen mit Absicht
    static readonly HashSet<string> ignored = new HashSet<string>
    {
        "kitBrow",
        "flame",
        "ember",
        "flake",
        "coal",
        "light",
        "jetFlame",
        "knuckleFlame",
        "strikeArrows",
        "strikeSign",
        "alertSign",
        "wing",
        "waspWing",
        "waspRocket",
        "snakeTongue",
        "snakeRattle",
        "parrotWing",
        "birdWing",
        "fishingRod",
    };

    /// <summary>Tabelle aller Arten und Ausgänge bei 60, 144 und 360 Bildern je Sekunde, dazu Bildfolgen.</summary>
    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT"),
            only = Environment.GetEnvironmentVariable("FERN_ANIMALS");
        Directory.CreateDirectory(target);
        var table = new StringBuilder(
            "Art;Ausgang;Bilder/s;Sprung m;Teil;bei s;Tempo m/s;Spitze bei s;Reichweite m;beim Biss %;Stehbilder\n"
        );
        Action restore = FernCheck.BackupSave();
        try
        {
            Open();
            foreach (string id in Attackers)
            {
                if (!string.IsNullOrEmpty(only) && Array.IndexOf(only.Split(','), id) < 0)
                    continue;
                foreach (Ending ending in Enum.GetValues(typeof(Ending)))
                foreach (float rate in new[] { 60f, 144f, 360f })
                {
                    Result r = Attack(id, ending, rate);
                    table.Append(
                        FormattableString.Invariant(
                            $"{id};{ending};{rate};{r.jump:0.000};{r.part};{r.when:0.000};{r.jump * rate:0.0};{r.peak:0.000};{r.reach:0.00};{r.share * 100:0};{r.stuck}{(r.struck ? "" : ";KEIN ANGRIFF")}\n"
                        )
                    );
                }
                var strip = new List<Color[]>();
                Attack(id, Ending.Hit, 30, strip);
                WriteStrip(Path.Combine(target, "blow_" + id + ".png"), strip);
            }
        }
        finally
        {
            Close();
            restore();
        }
        File.WriteAllText(Path.Combine(target, "blows.csv"), table.ToString());
        Debug.Log("FernBlows: fertig");
    }

    /// <summary>Nur diese Prüfung, ohne den Rest von FernCheck.</summary>
    public static void CheckAlone()
    {
        Action restore = FernCheck.BackupSave();
        var bad = new List<string>();
        try
        {
            Check(
                (ok, message) =>
                {
                    if (!ok)
                        bad.Add(message);
                }
            );
        }
        finally
        {
            restore();
        }
        Debug.Log("FernBlows: " + (bad.Count == 0 ? "alles in Ordnung" : string.Join(" | ", bad)));
    }

    /// <summary>Misst denselben Schlag mehrmals: FERN_ANIMALS = Art. Zeigt, wie stark das Ergebnis schwankt.</summary>
    public static void Repeat()
    {
        string id = Environment.GetEnvironmentVariable("FERN_ANIMALS");
        Action restore = FernCheck.BackupSave();
        try
        {
            for (int world = 0; world < 6; world++)
            {
                Open();
                var line = new StringBuilder();
                for (int i = 0; i < 2; i++)
                {
                    Result r = Attack(id, Ending.Hit, 360);
                    line.Append(FormattableString.Invariant($" {r.share * 100:0}%/{r.peak:0.00}"));
                }
                Debug.Log("FernBlows: " + id + line);
                Close();
            }
        }
        finally
        {
            restore();
        }
    }

    const float Fastest = 60; // schneller bewegt sich kein Körperteil, darüber ist es ein Sprung (m/s)

    /// <summary>
    /// Aus FernCheck: Jede Art schlägt vollständig und ohne Sprung zu, auch wenn die Figur dabei stirbt. Mit 360
    /// Bildern je Sekunde fällt jeder harte Wechsel als unmögliches Tempo auf. Der Schlag kommt beim Schaden an.
    /// </summary>
    internal static void Check(Action<bool, string> expect)
    {
        Open();
        try
        {
            // Im laufenden Spiel neu gebaut entsteht dieselbe Welt wie beim Start, egal welche vorher da war
            string world = FernCheck.Fingerprint(game);
            for (int other = 1; other <= 6; other++)
            {
                UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
                Call("RebuildWorld", other * 977);
                UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
                Call("RebuildWorld", 42);
                expect(
                    FernCheck.Fingerprint(game) == world,
                    $"Seed 42 nach Seed {other * 977} ergibt eine andere Welt"
                );
            }
            foreach (string id in Attackers)
            foreach (Ending ending in new[] { Ending.Hit, Ending.Kill })
            {
                Result r = Attack(id, ending, 360);
                string where = $"Angriff {id} ({ending}): ";
                expect(r.struck, where + "kommt nicht zustande");
                expect(!r.broken, where + "ungültige Zahlen");
                expect(
                    r.jump * 360 < Fastest,
                    where + $"{r.part} springt {r.jump:0.00} m bei {r.when:0.00} s nach dem Biss"
                );
                expect(r.stuck == 0, where + "stehende Bilder mitten im Schlag");
                if (ending == Ending.Hit && id != "wasp" && id != "bird" && id != "bee")
                    expect(
                        r.share > .5f && r.peak < .25f,
                        where
                            + $"beim Schaden erst {r.share * 100:0} % zu sehen, Spitze nach {r.peak:0.00} s"
                    );
            }
        }
        finally
        {
            Close();
        }
    }

    internal static void Open()
    {
        foreach (string key in FernCheck.StoredKeys())
            PlayerPrefs.DeleteKey(key);
        game = new GameObject("FernBlows").AddComponent<Fernlicht>();
        Call("Awake");
        Set("characterEditorOpen", false);
        UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
        Call("RebuildWorld", 42);
    }

    internal static void Close()
    {
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        if (game)
            UnityEngine.Object.DestroyImmediate(game.gameObject);
        game = null;
    }

    /// <summary>Lässt eine Art einmal angreifen und misst jedes Bild. Mit strip entstehen Bilder um den Biss.</summary>
    internal static Result Attack(string id, Ending ending, float rate, List<Color[]> strip = null)
    {
        var result = new Result();
        bool bird = id == "bird",
            bee = id == "bee";
        object cfg = Get("cfg");
        Call("ReviveAll");
        object animal = null;
        foreach (object one in (IList)Get("creatures"))
            if (animal == null && (string)Of(one, "id") == id)
                animal = one;
            else
            {
                Put(one, "health", 0f);
                Put(one, "death", 0f);
                Put(one, "respawn", 9999f);
            }
        Set("state", 1);
        // Nachts greifen alle Arten an, und sie holen kürzer aus als am Tag
        Set("dayMode", 2);
        Set("daylight", 0f);
        Put(cfg, "smallNight", 0f);
        Put(cfg, "exposure", 0f);
        Put(cfg, "birdInterval", bird ? .5f : 9999f);
        Set("birdPause", bird ? .5f : 9999f);
        Set("deathTimer", 0f);
        Set("laser", false);
        Set("siege", true); // kein Krabbenüberfall
        Set("clock", 20f);
        Set("beeAttackCooldown", bee ? 1f : 9999f);
        Set("beePresent", bee);
        Set("flee", 0f);
        Set("beeFall", 0f);
        Set("stage", 0);
        ((IList)Get("rockets")).Clear();
        Stand(animal, id);
        Set("yaw", .3f);
        Set("maxLife", 100000f);
        Set("life", ending == Ending.Kill ? .5f : 1000f);
        Set("fade", 0f);
        Set("invul", 0f);
        Set("burnLeft", 0f); // sonst stirbt sie am Feuer des vorigen Bären

        typeof(Fernlicht)
            .GetField("drawProbe", Any)
            .SetValue(null, (Action<string, Matrix4x4>)Record);
        now.Clear();
        before.Clear();
        var reaches = new List<float>(); // Reichweite je Bild ab dem Ausholen
        var moves = new List<float>(); // größter Weg je Bild
        int biteFrame = -1;
        float accum = 0,
            time = 0,
            bite = -1,
            dt = 1 / rate,
            stop = 9;
        bool dodged = false,
            beaten = false;
        for (int frame = 0; time < stop; frame++, time += dt)
        {
            Call("HideBetween");
            for (accum += dt; accum >= Step; accum -= Step)
            {
                if (bee)
                    Set("sneak", true); // sonst hört sie die Figur und flieht
                if (bird && animal != Diver())
                    animal = Diver() ?? animal;
                float wind = animal == null ? 0 : (float)Of(animal, "wind");
                if (bite < 0 && ending != Ending.Kill)
                    Set("invul", 0f);
                Call("RememberStep");
                Call("Sim", Step);
                if (bee)
                {
                    // Die Figur geht auf die Biene zu, bis sie sticht
                    if (bite < 0)
                    {
                        Set("x", Mathf.MoveTowards((float)Get("x"), (float)Get("beeX"), .034f));
                        Set(
                            "z",
                            Mathf.MoveTowards((float)Get("z"), (float)Get("beeZ") + .6f, .034f)
                        );
                    }
                    if (bite < 0 && (float)Get("beeAttackCooldown") > 1.5f)
                    {
                        bite = time;
                        stop = time + 1.5f;
                        result.struck = true;
                    }
                    continue;
                }
                if (animal == null)
                    continue;
                float left = (float)Of(animal, "wind");
                if (bird && bite < 0 && (bool)Get("diveHit") || !bird && wind > 0 && left <= 0)
                    if (bite < 0 && !beaten)
                    {
                        bite = time;
                        stop = time + 2.6f;
                        result.struck = true;
                    }
                if (!dodged && ending == Ending.Miss && wind > 0 && left < .05f)
                {
                    dodged = true;
                    Set("x", (float)Get("x") + 7);
                    if (bird)
                        stop = time + 4;
                }
                bool strike =
                    ending == Ending.Beaten && bite >= 0 && time - bite > .02f
                    || ending == Ending.BeatenEarly && left > 0 && left < .3f;
                if (!beaten && strike)
                {
                    beaten = true;
                    Beat(animal, bird);
                    if (bite < 0)
                    {
                        bite = time;
                        stop = time + 2.6f;
                        result.struck = true;
                    }
                }
            }
            Call("ShowBetween", accum * 90);
            if (bird)
                Call("CameraPose");
            else
                Aim(animal);
            if (strip != null)
            {
                // Bilder: vier Zehntelsekunden vor dem Biss bis eine Sekunde danach. Vorher ist der Biss unbekannt,
                // deshalb behält die Liste nur die jüngsten.
                strip.Add(Side(animal, id));
                if (bite < 0 && strip.Count > 12)
                    strip.RemoveAt(0);
                if (bite >= 0 && time - bite > .9f)
                    break;
                continue;
            }
            (before, now) = (now, before);
            now.Clear();
            seen.Clear();
            Call("Fauna");
            Set("creatureRendering", false);
            if (animal == null && !bee)
                continue;
            Vector3 at = bee
                ? new Vector3((float)Get("beeX"), (float)Get("beeY"), (float)Get("beeZ"))
                : new Vector3(
                    (float)Of(animal, "x"),
                    (float)Of(animal, "y"),
                    (float)Of(animal, "z")
                );
            float dir = bee
                ? Mathf.Atan2((float)Get("x") - at.x, (float)Get("z") - at.z)
                : (float)Of(animal, "dir");
            var ahead = new Vector3(Mathf.Sin(dir), 0, Mathf.Cos(dir));
            // Weit weg kreisen noch die Vögel
            foreach (string key in new List<string>(now.Keys))
                if ((now[key][0] - at).sqrMagnitude > 25)
                    now.Remove(key);
            foreach (var part in now)
                for (int i = 0; i < 4; i++)
                {
                    // Das Laufen selbst zählt nicht, nur die Bewegung gegenüber dem Tier. Vögel fliegen den Angriff.
                    if (!bird)
                        part.Value[i] -= at;
                    result.broken |= float.IsNaN(part.Value[i].sqrMagnitude);
                }
            // Ab dem Ausholen messen, vorher zählt nur das Laufen
            bool started = bite >= 0 || (bee ? time > .4f : (float)Of(animal, "wind") > 0);
            if (!started)
                continue;
            float far = 0,
                most = 0;
            foreach (var part in now)
            {
                far = Mathf.Max(
                    far,
                    Vector3.Dot(part.Value[0] - (bird ? at : Vector3.zero), ahead)
                );
                if (!before.TryGetValue(part.Key, out Vector3[] old))
                    continue;
                for (int i = 0; i < 4; i++)
                {
                    float jump = (part.Value[i] - old[i]).magnitude;
                    most = Mathf.Max(most, jump);
                    if (trace && jump * rate > 20)
                        Debug.Log(
                            $"FernBlows: Spur {id} {time - bite:0.000} {part.Key}[{i}] {jump * rate:0} m/s {old[i]:0.00} {part.Value[i]:0.00} Wurzel {part.Value[0]:0.00} ausholen {(animal == null ? 0 : (float)Of(animal, "wind")):0.000}"
                        );
                    if (jump <= result.jump)
                        continue;
                    result.jump = jump;
                    result.part = part.Key;
                    result.when = time;
                }
            }
            if (bite >= 0 && biteFrame < 0)
                biteFrame = reaches.Count;
            reaches.Add(far);
            moves.Add(most);
            // Nur der Schlag selbst, später läuft das Tier womöglich schon wieder
            if (far > result.reach && (bite < 0 || time < bite + .5f))
            {
                result.reach = far;
                result.peak = time;
            }
        }
        if (biteFrame >= 0)
        {
            float low = result.reach;
            for (
                int i = Mathf.Max(0, biteFrame - Mathf.RoundToInt(.35f * rate));
                i <= biteFrame;
                i++
            )
                low = Mathf.Min(low, reaches[i]);
            result.share = (reaches[biteFrame] - low) / Mathf.Max(.001f, result.reach - low);
            int last = Mathf.Min(moves.Count - 1, biteFrame + Mathf.RoundToInt(.3f * rate));
            for (int i = Mathf.Max(1, biteFrame - 6); i < last; i++)
                if (moves[i - 1] > .003f && moves[i] < .15f * Mathf.Min(moves[i - 1], moves[i + 1]))
                    result.stuck++;
        }
        result.when -= bite;
        result.peak -= bite;
        Call("HideBetween");
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        return result;
    }

    /// <summary>Stellt das Tier frei auf und die Figur in Angriffsweite davor.</summary>
    static void Stand(object animal, string id)
    {
        float a = 6,
            c = -14;
        if (id == "bee")
        {
            Stand((float)Get("hiveX"), (float)Get("hiveZ") + 4.2f);
            return;
        }
        if (animal != null)
        {
            a = (float)Of(animal, "ox");
            c = (float)Of(animal, "oz");
        }
        float gap =
            id == "bird" ? 0
            : id == "wasp" ? 6
            : id == "fish" ? .9f
            : 1.7f;
        float middle = 130 / Mathf.Max(1, Mathf.Max(Mathf.Abs(a), Mathf.Abs(c)));
        var way = new Vector2(a * middle - a, c * middle - c);
        way = (way.magnitude < 1 ? new Vector2(-c, a) : way).normalized * gap;
        Stand(a + way.x, c + way.y);
        if (animal == null)
            return;
        Put(animal, "x", a);
        Put(animal, "z", c);
        Put(animal, "dir", Mathf.Atan2(way.x, way.y));
        Put(animal, "health", 50f);
        Put(animal, "timer", .4f);
        if (id == "fish" || id == "shark")
            Set("y", -1f);
    }

    /// <summary>Stellt die Figur an diese Stelle.</summary>
    static void Stand(float a, float c)
    {
        Set("x", a);
        Set("z", c);
        Set("y", (float)Call("H", a, c));
        Set("grounded", true);
        Set("grapple", 0f);
        Set("dialog", 0);
        Set("biome", (int)Call("Zone", a, c));
    }

    /// <summary>Besiegt das Tier so wie Impact und TickSnowball.</summary>
    static void Beat(object animal, bool bird)
    {
        Put(animal, "health", 0f);
        Put(animal, "death", 3.24f);
        Put(animal, "respawn", 30f);
        if (bird)
        {
            Call("EndDive");
            return;
        }
        Put(animal, "flash", .219f);
        Put(animal, "wind", 0f);
        Put(animal, "recovery", 0f);
    }

    static object Diver()
    {
        int diver = (int)Get("diver");
        return diver < 0 ? null : ((IList)Get("birds"))[diver];
    }

    static void Aim(object animal)
    {
        Set("cx", (float)(animal == null ? Get("beeX") : Of(animal, "x")) - 6);
        Set("cz", animal == null ? Get("beeZ") : Of(animal, "z"));
        Set("cy", (float)(animal == null ? Get("beeY") : Of(animal, "y")) + 2);
        Set("ang", 1.5707963f);
    }

    internal const int Wide = 300,
        High = 240; // Größe eines Bildes im Streifen

    /// <summary>Bild des Angriffs von der Seite, links das Tier, rechts die Figur.</summary>
    static Color[] Side(object animal, string id)
    {
        var player = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
        Vector3 root =
            id == "bee"
                ? new Vector3((float)Get("beeX"), (float)Get("beeY") - 1, (float)Get("beeZ"))
            : animal == null || id == "bird" ? player + new Vector3(-1.5f, 0, 0)
            : new Vector3((float)Of(animal, "x"), (float)Of(animal, "y"), (float)Of(animal, "z"));
        Vector3 way = player - root;
        way.y = 0;
        way.Normalize();
        float wide =
            id == "bear" || id == "brownBear" || id == "gorilla" || id == "fireDino" ? 7.2f
            : id == "bird" ? 8f
            : 5.4f;
        var side = new Vector3(way.z, 0, -way.x);
        Vector3 eye = root + way * .7f - side * wide;
        float turn = Mathf.Atan2(side.x, side.z);
        Call("CameraPose");
        Set("cx", eye.x);
        Set("cz", eye.z);
        Set("cy", root.y + 1.2f);
        Set("daylight", 1f);
        Set("ang", turn);
        Call("Illuminate");
        Call("View", eye.x, root.y + 1.3f, eye.z, turn, .06f, 0f, 38f);
        Call("Obj", "sky", eye.x, eye.y, eye.z, 0f, 1f);
        foreach (object land in (IList)Get("lands"))
            Call("Obj", Of(land, "id"), 0f, 0f, 0f, Of(land, "a"), 1f);
        Call("Fauna");
        Call("Person", Get("x"), Get("y"), Get("z"), Get("dir"), 0, false);
        Set("daylight", 0f);
        var camera = (Camera)Get("viewCamera");
        var screen = new RenderTexture(Wide, High, 24);
        Graphics.ExecuteCommandBuffer((UnityEngine.Rendering.CommandBuffer)Get("depthPass"));
        camera.targetTexture = screen;
        camera.aspect = Wide / (float)High;
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        Color[] pixels = image.GetPixels();
        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(screen);
        return pixels;
    }

    internal static void WriteStrip(string file, List<Color[]> strip)
    {
        const int columns = 8;
        if (strip.Count == 0)
            return;
        int rows = (strip.Count + columns - 1) / columns;
        var sheet = new Texture2D(columns * Wide, rows * High, TextureFormat.RGB24, false);
        for (int i = 0; i < strip.Count; i++)
            sheet.SetPixels(
                i % columns * Wide,
                (rows - 1 - i / columns) * High,
                Wide,
                High,
                strip[i]
            );
        File.WriteAllBytes(file, sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }

    static void Record(string id, Matrix4x4 at)
    {
        if (ignored.Contains(id))
            return;
        seen.TryGetValue(id, out int count);
        seen[id] = count + 1;
        // Gespiegelte und skalierte Teile: nur Lage und Richtung zählen
        var origin = new Vector3(at.m03, at.m13, at.m23);
        const float arm = .25f;
        now[id + count] = new[]
        {
            origin,
            origin + at.MultiplyVector(Vector3.right).normalized * arm,
            origin + at.MultiplyVector(Vector3.up).normalized * arm,
            origin + at.MultiplyVector(Vector3.forward).normalized * arm,
        };
    }

    static object Of(object target, string name)
    {
        string key = target.GetType().Name + "." + name;
        if (!fields.TryGetValue(key, out FieldInfo field))
            fields[key] = field = target.GetType().GetField(name, Any)
                ?? throw new Exception("Feld " + key + " gibt es nicht");
        return field.GetValue(target);
    }

    static void Put(object target, string name, object value)
    {
        Of(target, name);
        fields[target.GetType().Name + "." + name].SetValue(target, value);
    }

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) => Put(game, name, value);

    static object Call(string name, params object[] args)
    {
        string key = name + args.Length;
        if (!methods.TryGetValue(key, out MethodInfo method))
        {
            foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
                if (m.Name == name && m.GetParameters().Length == args.Length)
                    method = m;
            methods[key] = method ?? throw new Exception("Methode " + name + " gibt es nicht");
        }
        return method.Invoke(game, args);
    }
}
