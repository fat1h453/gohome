using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// Prüft Leuchtabstände, abgeschaltete Texte und das Gewitter im Wasserbiom. Wird von FernCheck.Run aufgerufen.
/// </summary>
public static class FernWelt
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    // Reihenfolge wie beim Laden, spätere Dateien ersetzen gleichnamige Modelle
    static readonly string[] modelFiles =
    {
        "Lumen",
        "CreatureModels",
        "PropModels",
        "PlantModels",
        "StructureModels",
        "PlayerModels",
        "FarModels",
        "WorldModels",
    };

    // Leuchtende Modelle ohne eigenen Regler: Himmel und Boden, reine Effekte (dort wirkt der Regler des Objekts auf
    // die Größe), Teile der Figur und alte Modelle, die niemand mehr zeichnet. Tiere und Figur stehen in eigenen
    // Dateien und haben eigene Regler.
    static readonly HashSet<string> withoutSlider = new HashSet<string>(
        (
            "sky cloud light glow ring gun1 comms0 exo head1 harness0 harness1 earHeadset opticVisor sunshade "
            + "hook solarCap frond0 frond1 frond2 frond3"
        ).Split(' ')
    );

    static Fernlicht game;

    internal static void Check(Fernlicht world, Action<bool, string> expect)
    {
        game = world;
        CheckGlow((ok, text) => expect(ok, "Leuchten: " + text));
        CheckTexts((ok, text) => expect(ok, "Leere Texte: " + text));
        CheckStorm((ok, text) => expect(ok, "Gewitter: " + text));
    }

    static void CheckGlow(Action<bool, string> Expect)
    {
        Set("x", 0f);
        Set("z", 0f);
        Call("ShareGlow");
        float last = 1;
        for (float far = 0; far < 60; far += .5f)
        {
            float glow = (float)Call("Glow", 40f, far, 0f);
            Expect(glow <= last && last - glow < .12f, $"harter Übergang bei {far} m");
            last = glow;
        }
        Expect((float)Call("Glow", 40f, 29f, 0f) == 1, "in der Nähe nicht voll");
        Expect((float)Call("Glow", 40f, 40f, 0f) == 0, "am eingestellten Abstand noch an");
        // Jedes Modell mit leuchtenden Farben braucht seinen Regler
        var known = (IDictionary)Get("glowByModel");
        int bright = 0;
        foreach (string id in GlowingModels())
        {
            bright++;
            Expect(
                known.Contains(id) || withoutSlider.Contains(id) || id.StartsWith("land"),
                $"Modell {id} leuchtet, steht aber nicht in GlowKinds()"
            );
        }
        Expect(bright > 30, $"nur {bright} leuchtende Modelle gefunden");
        int sliders = 0;
        foreach (object tool in (IEnumerable)Call("Tools"))
            if ((string)Of(tool, "page") == "Glow")
                sliders++;
        Expect(sliders >= 35, $"nur {sliders} Regler auf der Seite Glow");
    }

    /// <summary>
    /// Modelle mit Farben, die Island.shader nachts leuchten lässt, dieselbe Rechnung wie dort (shine). Die Meshes
    /// selbst liegen nur auf der Grafikkarte, deshalb liest die Prüfung die Dateien. Aufbau siehe LoadMeshes.
    /// </summary>
    static IEnumerable<string> GlowingModels()
    {
        var glowing = new Dictionary<string, bool>();
        foreach (string file in modelFiles)
        {
            bool own = file == "CreatureModels" || file == "PlayerModels";
            byte[] bytes = Resources.Load<TextAsset>(file).bytes;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    string id = Encoding.ASCII.GetString(reader.ReadBytes(16)).TrimEnd('\0');
                    int points = reader.ReadInt32(),
                        indices = reader.ReadInt32();
                    float most = 0;
                    for (int i = 0; i < points; i++)
                    {
                        reader.ReadBytes(12);
                        float r = reader.ReadByte() / 255f,
                            g = reader.ReadByte() / 255f,
                            b = reader.ReadByte() / 255f;
                        reader.ReadByte();
                        float yellow = Step(.72f, .99f, g) * Step(.72f, .99f, r) * (1 - b),
                            teal = Step(.77f, 1, g) * Step(.73f, .97f, b) * (1 - r);
                        most = Mathf.Max(most, yellow, teal);
                    }
                    reader.ReadBytes(indices * 4);
                    glowing[id] = !own && most > .35f;
                }
        }
        foreach (var model in glowing)
            if (model.Value)
                yield return model.Key;
    }

    static float Step(float from, float to, float value) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

    static void CheckTexts(Action<bool, string> Expect)
    {
        var texts = (Array)Call("Texts");
        var before = new List<string>();
        Set("state", 1);
        foreach (object entry in texts)
            before.Add((string)entry.GetType().GetProperty("Text").GetValue(entry));
        try
        {
            foreach (string empty in new[] { "", "  ", "\n " })
            {
                foreach (object entry in texts)
                    entry.GetType().GetProperty("Text").SetValue(entry, empty);
                Set("feedbackTimer", 0f);
                Set("speechTimer", 0f);
                Set("chatter", 5f);
                foreach (bool dialogue in new[] { false, true })
                    Call("Feedback", Call("Txt", "feedback.air"), 2f, true, dialogue);
                for (int i = 0; i < ((Array)Get("spokenLines")).Length; i++)
                    Call("Speak", i);
                Call("StarSay", "star.none", 2f);
                Expect((float)Get("feedbackTimer") <= 0, "ein leerer Kommentar läuft trotzdem");
                Expect((float)Get("speechTimer") <= 0, "ein leerer Satz läuft trotzdem");
                Expect((float)Get("chatter") == 5, "zu einem leeren Text spricht eine Stimme");
            }
            // Wird ein Text geleert, während er zu sehen ist, verschwindet er sofort
            Set("bubbleId", 0);
            Set("speechTimer", 2f);
            Call("DropEmptySpeech");
            Expect((float)Get("speechTimer") <= 0, "eine geleerte Sprechblase bleibt stehen");
        }
        finally
        {
            for (int i = 0; i < texts.Length; i++)
            {
                object entry = texts.GetValue(i);
                entry.GetType().GetProperty("Text").SetValue(entry, before[i]);
            }
        }
        Expect((bool)Call("Feedback", "x", 1f, false, false), "ein echter Kommentar erscheint nicht");
        Set("feedbackTimer", 0f);
    }

    static void CheckStorm(Action<bool, string> Expect)
    {
        var random = UnityEngine.Random.state;
        Set("state", 1);
        Set("biome", 4);
        Set("tide", 1f);
        float full = Brightest(true, 1, out int most, out int strikes);
        Expect(full > .8f, $"Blitze werden nur {full:0.00} hell");
        Expect(most <= 3, $"{most} Lichtstöße in einer Sekunde, höchstens 3 sind verträglich");
        Expect(strikes > 10, $"nur {strikes} Blitze in drei Minuten");
        float calm = Brightest(false, 1, out most, out _);
        Expect(calm < .25f, $"ohne Blitzlichter noch {calm:0.00} hell");
        Expect(most <= 1, "ohne Blitzlichter flackert es");
        float half = Brightest(true, 0, out _, out _);
        Expect(half < .55f, $"ohne Bildschirmeffekte noch {half:0.00} hell");
        Set("flashes", true);
        Set("screenEffects", 1f);
        Set("biome", 0);
        Set("tide", 0f);
        Set("lightningAge", 99f);
        Call("TickStorm", .01f);
        Expect((float)Call("Flash") == 0, "Blitze außerhalb des Wasserbioms");
        UnityEngine.Random.state = random;
    }

    /// <summary>Drei Minuten Gewitter: größte Helligkeit, meiste Lichtstöße je Sekunde und Zahl der Blitze.</summary>
    static float Brightest(bool flashes, float effects, out int most, out int strikes)
    {
        Set("flashes", flashes);
        Set("screenEffects", effects);
        var rises = new List<float>();
        float top = 0,
            low = 0,
            before = 0,
            age = 99;
        most = strikes = 0;
        bool up = false;
        for (float time = 0; time < 180; time += 1 / 90f)
        {
            Call("TickStorm", 1 / 90f);
            float now = (float)Call("Flash"),
                nowAge = (float)Get("lightningAge");
            if (nowAge < age)
                strikes++;
            age = nowAge;
            top = Mathf.Max(top, now);
            if (now < before)
            {
                up = false;
                low = now;
            }
            else if (!up && now - low > .1f)
            {
                up = true;
                rises.Add(time);
                rises.RemoveAll(rise => rise < time - 1);
                most = Mathf.Max(most, rises.Count);
            }
            before = now;
        }
        return top;
    }

    static object Of(object target, string name)
    {
        FieldInfo field =
            target.GetType().GetField(name, Any)
            ?? throw new Exception("Feld " + name + " gibt es nicht");
        return field.GetValue(target);
    }

    static object Get(string name) => Of(game, name);

    static void Set(string name, object value) =>
        typeof(Fernlicht).GetField(name, Any).SetValue(game, value);

    static object Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
        {
            ParameterInfo[] wanted = m.GetParameters();
            if (m.Name != method || wanted.Length != args.Length)
                continue;
            bool fits = true;
            for (int i = 0; i < args.Length; i++)
                fits &= args[i] == null || wanted[i].ParameterType.IsInstanceOfType(args[i]);
            if (fits)
                return m.Invoke(game, args);
        }
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}
