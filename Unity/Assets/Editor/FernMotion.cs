using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Misst die Geh- und Laufbewegung der Spielfigur: Anlaufen, Anhalten, Hin- und Herlaufen, Kurven.
/// Aufruf: Unity.exe -batchmode -quit -projectPath Unity -executeMethod FernMotion.Run -logFile motion.log
/// Umgebungsvariable FERN_OUT (freiwillig): Zielordner für Bildstreifen von der Seite, ein Bild alle 1/15 Sekunde.
/// Gemessen wird wie im echten Spiel: Die Bildrate ist unabhängig von den 90 Simulationsschritten je Sekunde.
/// FERN_FPS (freiwillig): Bildraten, Vorgabe "144,60". FERN_PLANS (freiwillig): nur diese Abläufe, mit Komma.
/// Beim Rennen steht die Zahl im Namen für die Sprint-Stufe. Zu jedem Streifen gibt es die Ansicht von hinten und eine
/// Tabelle (.csv) mit allen Gelenken je Bild.
/// Ausgabe je Ablauf:
///   Fußtempo   höchstes Tempo eines Fußes gegenüber dem Körper
///   zurück     größter Abstand eines Fußes vom Körper, ab etwa 0,75 m sieht es nach Spagat oder Kleben aus
///   Rutschen   mittleres Tempo der stehenden Füße, 0 = fester Stand
///   Ruckeln    mittlere Abweichung des Körperwegs je Bild vom gleichmäßigen Weg
///   Knie       höchstes Drehtempo des Knies
///   Lücke      größter Abstand zwischen gezeichnetem Fuß und seinem berechneten Platz
///   Ruck       größte Änderung eines Beinwinkels zwischen zwei Bildern, auf 1/90 s gerechnet, in Grad
/// </summary>
public static class FernMotion
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const int Wide = 150,
        High = 210; // Größe eines Bildes im Streifen

    static Fernlicht game;

    // Ablauf: Dauer in Sekunden, Richtung a/b, rennen, schleichen, zielen
    class Leg
    {
        public float time,
            a,
            b;
        public bool run,
            low,
            aim;
    }

    static Leg L(float time, float a, float b = 0, bool run = false, bool aim = false) =>
        new Leg
        {
            time = time,
            a = a,
            b = b,
            run = run,
            aim = aim,
        };

    static Leg Low(float time, float a) => new Leg { time = time, a = a, low = true };

    static readonly Dictionary<string, Leg[]> Plans = new Dictionary<string, Leg[]>
    {
        ["walk"] = new[] { L(.3f, 0), L(3, 1) },
        ["crouch"] = new[] { Low(.3f, 0), Low(3, 1) },
        ["startstop"] = new[] { L(.3f, 0), L(.8f, 1), L(.7f, 0), L(.45f, 1), L(.7f, 0) },
        ["backforth"] = new[] { L(.3f, 0), L(.9f, 1), L(.9f, -1), L(.75f, 1), L(.75f, -1) },
        ["quickturns"] = new[] { L(.4f, 1), L(.35f, -1), L(.35f, 1), L(.35f, -1), L(.8f, 1) },
        ["sprint"] = new[] { L(.3f, 0), L(2.4f, 1, 0, true), L(.8f, 0) },
        ["sprint2"] = new[] { L(.3f, 0), L(2.4f, 1, 0, true), L(.8f, 0) },
        ["sprint5"] = new[] { L(.3f, 0), L(2.4f, 1, 0, true), L(.8f, 0) },
        ["sprint10"] = new[] { L(.3f, 0), L(2.4f, 1, 0, true), L(.8f, 0) },
        ["walkrun"] = new[] { L(1, 1), L(1, 1, 0, true), L(1, 1), L(.6f, 1, 0, true) },
        ["sprintturns"] = new[] { L(1, 1, 0, true), L(1, -1, 0, true), L(1, 1, 0, true) },
        ["sprintwasd2"] = new[]
        {
            L(.8f, 0, 1, true),
            L(.5f, 1, 0, true),
            L(.5f, 0, -1, true),
            L(.5f, -1, 0, true),
            L(.4f, 1, 0, true),
            L(.4f, 1, 1, true),
            L(.4f, -1, 1, true),
        },
        ["corners"] = new[] { L(.8f, 1), L(.8f, 0, 1), L(.8f, -1), L(.8f, 0, -1) },
        ["aimstrafe"] = new[] { L(.8f, 1, 0, false, true), L(.8f, -1, 0, false, true) },
    };

    public static void Run()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        if (!string.IsNullOrEmpty(target))
            Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernMotion").AddComponent<Fernlicht>();
            Call("Awake");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            string only = Environment.GetEnvironmentVariable("FERN_PLANS");
            string rates = Environment.GetEnvironmentVariable("FERN_FPS");
            foreach (string rate in (string.IsNullOrEmpty(rates) ? "144,60" : rates).Split(','))
            foreach (var plan in Plans)
                if (string.IsNullOrEmpty(only) || Array.IndexOf(only.Split(','), plan.Key) >= 0)
                    Play(plan.Key, plan.Value, target, 1f / int.Parse(rate));
        }
        finally
        {
            restore();
        }
    }

    static void Play(string name, Leg[] legs, string target, float frame)
    {
        Set("state", 1);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("safeX", 6f);
        Set("safeZ", -14f);
        Set("safeYaw", 0f);
        Call("Spawn");
        Set("fade", 0f);
        string digits = name.Substring(name.TrimEnd("0123456789".ToCharArray()).Length);
        Set("sprintSkillLevel", digits == "" ? 1 : int.Parse(digits));
        Set("bodyClock", -1f); // Zeitsprung, die Haltung beginnt neu
        Set("accum", 0f);
        var feet = (Array)Get("feet");
        var old = new Vector3[2];
        var stood = new Vector3[2];
        var knee = new float[2];
        var standing = new bool[2];
        Vector3 oldBody = default,
            oldWay = default;
        float time = 0,
            fastest = 0,
            behind = 0,
            slip = 0,
            judder = 0,
            bend = 0,
            gap = 0,
            jerk = 0,
            nextShot = 0;
        var angles = new Vector3[2];
        var spins = new Vector3[2];
        var table = new System.Text.StringBuilder(
            "t;x;dir;bodyface;phase;duty;hip;speed;blend;run;"
                + "Lswing;Lx;Ly;Lz;Lthigh;Lshin;Lpitch;Lmiss;Rswing;Rx;Ry;Rz;Rthigh;Rshin;Rpitch;Rmiss\n"
        );
        int frames = 0,
            stands = 0,
            smooth = 0;
        var strip = new List<Color[]>();
        var behindStrip = new List<Color[]>();
        foreach (Leg leg in legs)
            for (float t = 0; t < leg.time; t += frame)
            {
                Call("HideBetween");
                Call(
                    "InputFrame",
                    leg.a,
                    leg.b,
                    0f,
                    0f,
                    leg.run,
                    leg.low,
                    false,
                    false,
                    false,
                    false,
                    leg.aim
                );
                Set("life", 100f);
                Set("invul", 9f);
                Call("Tick", frame);
                Call("ShowBetween", (float)Get("accum") * 90);
                float x = (float)Get("x"),
                    y = (float)Get("y"),
                    z = (float)Get("z");
                bool shoot = !string.IsNullOrEmpty(target) && time >= nextShot;
                if (shoot)
                {
                    nextShot += name.StartsWith("sprint") ? 1f / 24 : 1f / 15;
                    strip.Add(Side(x, y, z, 0));
                    behindStrip.Add(Side(x, y, z, 1.5707963f));
                }
                else
                {
                    Call("UpdateBody", x, y, z, (float)Get("dir"));
                    Call("SolveLegs", y);
                }
                float hip = ((Vector3)Of(feet.GetValue(0), "hip")).y + .051f - y;
                table.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:0.0000};{1:0.0000};{2:0.000};{3:0.000};{4:0.000};{5:0.000};{6:0.0000};{7:0.000};{8:0.000};{9:0.000}",
                    time,
                    x,
                    Get("dir"),
                    Get("bodyFace"),
                    Get("stepPhase"),
                    Get("stepDuty"),
                    hip,
                    Get("walkRate"),
                    Get("sprintBlend"),
                    Get("runness")
                );
                var body = new Vector3(x, 0, z);
                Vector3 way = body - oldBody;
                // Nur gleichmäßige Fahrt zählt, Anlaufen und Wenden ändern den Weg je Bild von sich aus
                if (frames > 10 && t > .5f && oldWay.magnitude > .2f * frame)
                {
                    judder += Mathf.Abs(way.magnitude - oldWay.magnitude) / oldWay.magnitude;
                    smooth++;
                }
                for (int i = 0; i < 2; i++)
                {
                    object foot = feet.GetValue(i);
                    var at = (Vector3)Of(foot, "at");
                    at.y = 0;
                    Vector3 local = at - body;
                    float shin = (float)Of(foot, "shin") - (float)Of(foot, "thigh");
                    bool stands1 = !(bool)Of(foot, "swinging");
                    if (frames > 10)
                    {
                        fastest = Mathf.Max(fastest, (local - old[i]).magnitude / frame);
                        behind = Mathf.Max(behind, local.magnitude);
                        bend = Mathf.Max(bend, Mathf.Abs(shin - knee[i]) / frame);
                        if (stands1 && standing[i])
                        {
                            slip += (at - stood[i]).magnitude / frame;
                            stands++;
                        }
                    }
                    var miss = (Vector3)Of(foot, "miss");
                    var angle = new Vector3(
                        (float)Of(foot, "thigh"),
                        (float)Of(foot, "shin"),
                        (float)Of(foot, "pitch")
                    );
                    Vector3 spin = (angle - angles[i]) / frame;
                    if (frames > 10)
                    {
                        gap = Mathf.Max(gap, miss.magnitude);
                        Vector3 change = (spin - spins[i]) / 90 * Mathf.Rad2Deg;
                        jerk = Mathf.Max(jerk, Mathf.Max(Mathf.Abs(change.x), Mathf.Abs(change.y)));
                    }
                    angles[i] = angle;
                    spins[i] = spin;
                    float height = ((Vector3)Of(foot, "at")).y - (float)Call("H", at.x, at.z);
                    table.AppendFormat(
                        CultureInfo.InvariantCulture,
                        ";{0};{1:0.0000};{2:0.0000};{3:0.0000};{4:0.000};{5:0.000};{6:0.000};{7:0.0000}",
                        stands1 ? 0 : 1,
                        local.x,
                        height,
                        local.z,
                        angle.x,
                        angle.y,
                        angle.z,
                        miss.magnitude
                    );
                    old[i] = local;
                    stood[i] = at;
                    standing[i] = stands1;
                    knee[i] = shin;
                }
                table.Append('\n');
                oldBody = body;
                oldWay = way;
                frames++;
                time += frame;
            }
        Call("HideBetween");
        Debug.Log(
            string.Format(
                CultureInfo.InvariantCulture,
                "FernMotion: {0,3:0} fps {1,-12} Fußtempo {2,5:0.0} m/s  zurück {3:0.00} m  Rutschen {4:0.00} m/s  Ruckeln {5,5:0.0} %  Knie {6,4:0.0} rad/s  Lücke {7:0.00} m  Ruck {8,4:0.0}°",
                1 / frame,
                name,
                fastest,
                behind,
                slip / Mathf.Max(1, stands),
                100 * judder / Mathf.Max(1, smooth),
                bend,
                gap,
                jerk
            )
        );
        if (strip.Count == 0)
            return;
        string file = Path.Combine(target, $"motion_{name}_{Mathf.RoundToInt(1 / frame)}");
        WriteStrip(file + ".png", strip);
        WriteStrip(file + "_behind.png", behindStrip);
        File.WriteAllText(file + ".csv", table.ToString());
    }

    /// <summary>Bild der Figur. Die Kamera fährt mit. turn: 0 = von der Seite, sonst Blickrichtung der Kamera.</summary>
    static Color[] Side(float x, float y, float z, float turn)
    {
        // Nur Himmel, Boden und Figur, damit keine Pflanze die Beine verdeckt
        Call("Illuminate");
        Call(
            "View",
            x - 4.2f * Mathf.Sin(turn),
            y + .85f,
            z - 4.2f * Mathf.Cos(turn),
            turn,
            0f,
            0f,
            30f
        );
        Call("Obj", "sky", x, y, z, 0f, 1f);
        foreach (object land in (IList)Get("lands"))
            Call("Obj", Of(land, "id"), 0f, 0f, 0f, Of(land, "a"), 1f);
        Call("Person", x, y, z, Get("dir"), 0, false);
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

    static void WriteStrip(string file, List<Color[]> strip)
    {
        const int columns = 12;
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

    static object Of(object target, string name) =>
        (
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht")
        ).GetValue(target);

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) =>
        typeof(Fernlicht).GetField(name, Any).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
                return m.Invoke(game, args);
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
