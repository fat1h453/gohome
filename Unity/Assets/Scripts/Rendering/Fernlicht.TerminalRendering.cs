using System;
using System.Collections.Generic;
using UnityEngine;

// Zeichnet das Speicherterminal, den abgerissenen Kopf des Kapselroboters: Rahmen und Kabel als Modelle, davor das Hologramm mit dem Zeitpunkt der letzten
// Speicherung, den Knopf und die Funken. Alles Leuchtende benutzt Resources/Hologram.shader.
public sealed partial class Fernlicht
{
    // Betriebsarten in Hologram.shader
    const int HoloScreen = 0,
        HoloText = 1,
        HoloCone = 2,
        HoloButton = 3,
        HoloGlow = 4,
        HoloSpark = 5,
        HoloPuff = 6, // Dampfwolke, deckt den Hintergrund ab
        HoloShell = 7; // leuchtende Hülle um ein Modell
    const float ScreenWidth = 2.12f, // Größe der Projektion bei Größe 1
        ScreenHeight = 1.26f,
        LineRoom = 1.92f, // so breit darf eine Zeile werden
        ScreenPart = .86f; // Projektion samt Schrift verkleinert, damit ringsum der Rahmen zu sehen ist

    static readonly Color HoloGreen = new Color(.12f, 1, .30f);

    Material[] holoMaterials; // eins je Betriebsart
    MaterialPropertyBlock holoBlock;
    Mesh holoQuad, // Fläche von -.5 bis .5
        holoWords, // alle Zeilen der Anzeige
        holoCone, // Lichtkegel zwischen Rahmen und Projektion
        holoScreen, // Fläche der Projektion
        holoSparks; // alle fliegenden Funken
    float holoConeDepth = -1; // Abstand, für den der Lichtkegel gebaut wurde
    int holoShown = -1; // Kennung des gezeigten Inhalts, -1 = neu schreiben
    float holoChecked = -99; // wann die Einstellungen des Betriebssystems zuletzt gelesen wurden
    readonly string[] holoRows = new string[4]; // Überschrift, Datum, Uhrzeit, Zeitzone
    bool holoTimed; // die Zeilen zeigen einen Zeitpunkt
    bool holoScrambled; // zuletzt mit springenden Ziffern geschrieben

    // Aufhängung, Größe und Modell der losen Kabel, in Rahmenkoordinaten
    static readonly (Vector3 at, float size, string id)[] terminalCables =
    {
        (new Vector3(.98f, .42f, -.06f), 1.05f, "termCableA"),
        (new Vector3(.80f, .52f, -.05f), .85f, "termCableB"),
        (new Vector3(-.34f, -.80f, -.03f), .95f, "termCableA"),
        (new Vector3(-.12f, -.80f, .02f), .80f, "termCableB"),
    };

    /// <summary>Ende eines Kabels in Rahmenkoordinaten.</summary>
    static Vector3 CableEnd(int index)
    {
        var (at, size, id) = terminalCables[index];
        return at + new Vector3(.09f, id == "termCableA" ? -.66f : -.44f, 0) * size;
    }

    void InitializeTerminal()
    {
        holoBlock = new MaterialPropertyBlock();
        holoMaterials = new Material[8];
        var shader = Resources.Load<Shader>("Hologram");
        BuildHoloAtlas();
        for (int i = 0; i < holoMaterials.Length; i++)
        {
            var material = holoMaterials[i] = new Material(shader)
            {
                name = "Hologram " + i,
                hideFlags = HideFlags.HideAndDontSave,
            };
            material.SetFloat("_Mode", i);
            material.SetTexture("_MainTex", holoAtlas);
            // Der Knopf ist ein fester Körper, alles andere ist durchsichtig: Licht dazu, Hintergrund nach Deckkraft
            bool solid = i == HoloButton;
            material.SetFloat(
                "_To",
                (float)(
                    solid
                        ? UnityEngine.Rendering.BlendMode.Zero
                        : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha
                )
            );
            material.SetFloat("_Write", solid ? 1 : 0);
            // Reihenfolge hinter dem Knopf: Schein, Lichtkegel, Projektion, Schrift, Funken
            int order =
                i == HoloPuff ? 0
                : i == HoloGlow ? 1
                : i == HoloCone ? 2
                : i == HoloScreen ? 3
                : i == HoloText ? 4
                : 5;
            material.renderQueue = solid ? 2450 : 3000 + order;
        }
        holoQuad = HoloMesh("Hologram quad");
        holoQuad.vertices = new[]
        {
            new Vector3(-.5f, -.5f, 0),
            new Vector3(.5f, -.5f, 0),
            new Vector3(.5f, .5f, 0),
            new Vector3(-.5f, .5f, 0),
        };
        holoQuad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        holoQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        holoQuad.triangles = quadCorners;
        holoWords = HoloMesh("Hologram text");
        holoWords.MarkDynamic();
        holoCone = HoloMesh("Hologram light");
        holoScreen = HoloMesh("Hologram screen");
        float w = ScreenWidth * .5f,
            h = ScreenHeight * .5f;
        holoScreen.vertices = new[]
        {
            new Vector3(-w, -h, 0),
            new Vector3(w, -h, 0),
            new Vector3(w, h, 0),
            new Vector3(-w, h, 0),
        };
        holoScreen.uv = holoQuad.uv;
        holoScreen.colors = holoQuad.colors;
        holoScreen.triangles = quadCorners;
        BuildSparkMesh();
    }

    static Mesh HoloMesh(string name) =>
        new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };

    void ReleaseTerminal()
    {
        Discard(holoAtlas);
        Discard(holoQuad);
        Discard(holoWords);
        Discard(botWords);
        Discard(holoCone);
        Discard(holoScreen);
        Discard(holoSparks);
        Discard(vapourCone);
        Discard(vapourRing);
        if (holoMaterials != null)
            foreach (Material material in holoMaterials)
                Discard(material);
        holoMaterials = null;
    }

    /// <summary>Zeichnet einen leuchtenden Teil.</summary>
    void DrawHolo(int mode, Mesh mesh, Matrix4x4 matrix, float power, Color tint, float press = 0)
    {
        holoBlock.Clear();
        holoBlock.SetFloat("_Power", power);
        holoBlock.SetFloat("_Phase", clock);
        holoBlock.SetFloat("_Flicker", flashes ? cfg.termFlicker : 0);
        holoBlock.SetFloat("_FogScale", ViewFog);
        holoBlock.SetFloat("_Press", press);
        holoBlock.SetColor("_Tint", tint);
        holoBlock.SetVector("_Size", new Vector4(ScreenWidth, ScreenHeight, 0, 0));
        Graphics.DrawMesh(
            mesh,
            matrix,
            holoMaterials[mode],
            0,
            viewCamera,
            0,
            holoBlock,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }

    /// <summary>Runder Schein, der immer zur Kamera zeigt.</summary>
    void DrawGlow(Vector3 at, float size, float power, Color tint)
    {
        if (sightGroup != Sight.None)
        {
            power *= 1 - Faded((at - viewCamera.transform.position).magnitude, SightRange(Sight.Light));
            if (power <= 0)
                return;
        }
        DrawHolo(
            HoloGlow,
            holoQuad,
            Matrix4x4.TRS(at, viewCamera.transform.rotation, Vector3.one * size),
            power,
            tint
        );
    }

    /// <summary>Das ganze Terminal eines Bildes. Während des Absturzes fliegt es noch, siehe DrawLostHead.</summary>
    void DrawTerminal()
    {
        if (terminal == null || state == StateCrash)
            return;
        if (terminalAt != TerminalSettings(cfg))
            MoveTerminal();
        else if (keyAt != KeySettings())
        {
            keyAt = KeySettings();
            MoveKey();
        }
        float away = Dist(terminal.x - cx, terminal.z - cz);
        if (away > cfg.termSee || !InView(terminal.x, terminal.z, 4))
            return;
        if (holoMaterials == null)
            InitializeTerminal();
        Matrix4x4 pose = TerminalPose();
        DrawTerminalBody(pose);
        DrawHologram(pose, away);
        DrawRobotArm(away);
        DrawSparks(away);
    }

    /// <summary>Gehäuse mit der Bruchstelle und den losen Kabeln, ohne Licht.</summary>
    float WreckHeat => state == StateCrash
        ? Lerp(1, cfg.remnantHeat, Smooth01(Sat((sceneTime - BotImpact) / Max(.1f, cfg.botHeadTime))))
        : cfg.remnantHeat;

    void DrawHeadHeat(Matrix4x4 pose, float heat)
    {
        if (heat <= 0 || cfg.introOverload <= 0) return;
        for (int i = 0; i < terminalCables.Length; i++)
            DrawGlow(pose.MultiplyPoint3x4(terminalCables[i].at), .64f * pose.lossyScale.x,
                .85f * heat * cfg.introOverload, new Color(1, .32f, .06f));
    }

    void DrawTerminalBody(Matrix4x4 pose)
    {
        DrawHeadHeat(pose, WreckHeat);
        parent = pose;
        Put("termFrame", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int i = 0; i < terminalCables.Length; i++)
        {
            var (at, size, id) = terminalCables[i];
            float swing = Sin(clock * (1.3f + i * .23f) + i * 1.9f);
            Put(
                id,
                at.x,
                at.y,
                at.z,
                i * 1.4f,
                .10f * Sin(clock * (1.1f + i * .17f) + i),
                (i == 0 ? .30f : .06f) + .09f * swing,
                size,
                size,
                size,
                true
            );
        }
    }

    /// <summary>1 im Nahbereich, 0 ab der Leuchtdistanz, dazwischen blendet das Terminal weich ein.</summary>
    float TerminalGlow(float away) =>
        Sat((cfg.termGlow - away) / Max(.5f, cfg.termGlow * .2f)) * cfg.termBright;

    /// <summary>Projektion mit Schrift, leicht vor dem Rahmen, und ihr Schein auf dem Boden.</summary>
    void DrawHologram(Matrix4x4 pose, float away)
    {
        float power = TerminalGlow(away) * HoloFlicker();
        if (power < .004f)
            return;
        if (holoConeDepth != cfg.termProject)
            BuildCone(cfg.termProject);
        WriteScreen();
        Matrix4x4 front =
            pose
            * Matrix4x4.TRS(
                new Vector3(0, 0, -.13f - cfg.termProject),
                Quaternion.identity,
                new Vector3(ScreenPart, ScreenPart, 1)
            );
        DrawHolo(HoloCone, holoCone, pose, power * .5f, Color.white);
        DrawHolo(
            HoloScreen,
            holoScreen,
            front,
            power * (terminalSaved < .3f ? 1.35f - terminalSaved : 1),
            Color.white
        );
        DrawHolo(
            HoloText,
            holoWords,
            front * Matrix4x4.Translate(new Vector3(0, 0, -.025f)),
            Max(power, Min(1, power * 1.2f)),
            Color.white
        );
        // Schein auf dem Boden, nachts deutlich zu sehen
        DrawHolo(
            HoloGlow,
            holoQuad,
            Matrix4x4.TRS(
                new Vector3(
                    terminal.x - Sin(terminal.a) * .7f,
                    terminal.y + .035f,
                    terminal.z - Cos(terminal.a) * .7f
                ),
                Quaternion.Euler(90, 0, 0),
                Vector3.one * (4.6f * cfg.termSize)
            ),
            power * (.16f + .22f * (1 - daylight)),
            HoloGreen
        );
    }

    /// <summary>Helligkeitsschwankung: feines Zittern, ab und zu ein kurzer Aussetzer. Ruhig, wenn Blitze aus sind.</summary>
    float HoloFlicker()
    {
        if (!flashes || cfg.termFlicker <= 0)
            return 1;
        float light = 1 + .03f * cfg.termFlicker * Sin(clock * 47) * Sin(clock * 13.7f);
        // Etwa alle acht Sekunden für eine Zehntelsekunde schwächer
        float beat = Mathf.Repeat(clock + .9f * Sin(clock * .31f), 7.7f);
        if (beat < .11f || beat > .19f && beat < .24f)
            light -= .34f * Min(1.6f, cfg.termFlicker);
        return Max(.2f, light - .12f * cfg.termFlicker * sparkFlash);
    }

    /// <summary>Vier Lichtflächen von den Linsen am Rahmen zu den Kanten der Projektion.</summary>
    void BuildCone(float depth)
    {
        holoConeDepth = depth;
        float w = ScreenWidth * ScreenPart * .5f,
            h = ScreenHeight * ScreenPart * .5f;
        var near = new[]
        {
            new Vector3(-w * .88f, -h * .84f, -.14f),
            new Vector3(w * .88f, -h * .84f, -.14f),
            new Vector3(w * .88f, h * .84f, -.14f),
            new Vector3(-w * .88f, h * .84f, -.14f),
        };
        var points = new List<Vector3>();
        var colors = new List<Color>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int i = 0; i < 4; i++)
        {
            int n = (i + 1) % 4,
                first = points.Count;
            var far0 = new Vector3(near[i].x / .88f, near[i].y / .84f, -.13f - depth);
            var far1 = new Vector3(near[n].x / .88f, near[n].y / .84f, -.13f - depth);
            points.AddRange(new[] { near[i], near[n], far1, far0 });
            colors.AddRange(
                new[]
                {
                    new Color(1, 1, 1, .55f),
                    new Color(1, 1, 1, .55f),
                    new Color(1, 1, 1, .12f),
                    new Color(1, 1, 1, .12f),
                }
            );
            uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            foreach (int corner in quadCorners)
                triangles.Add(first + corner);
        }
        holoCone.Clear();
        holoCone.SetVertices(points);
        holoCone.SetColors(colors);
        holoCone.SetUVs(0, uvs);
        holoCone.SetTriangles(triangles, 0);
    }

    /// <summary>Schreibt die Anzeige neu, wenn sich ihr Inhalt ändert.</summary>
    void WriteScreen()
    {
        // Region und Zeitzone können sich im laufenden Spiel ändern, alle paar Sekunden nachsehen genügt
        bool scrambling = terminalSaved < ScrambleSeconds && savedAt != null;
        bool confirmed = terminalSaved < SavedSeconds && savedAt != null;
        int wanted =
            (confirmed ? 1 : 0)
            + (usingPad ? 2 : 0)
            + (cfg.termLongDate > .5f ? 4 : 0)
            + Mathf.RoundToInt(cfg.termText * 1000) * 8;
        bool stale = holoShown != wanted || Abs(clock - holoChecked) >= 4;
        if (!stale && !scrambling && !holoScrambled)
            return;
        holoScrambled = scrambling; // nach dem Einrasten einmal mit den echten Ziffern schreiben
        if (stale)
        {
            holoChecked = clock;
            holoShown = wanted;
            holoTimed = savedAt != null;
            if (holoTimed)
            {
                holoRows[0] = Txt(confirmed ? "terminal.saved" : "terminal.last");
                (holoRows[1], holoRows[2], holoRows[3]) = DescribeMoment(
                    savedAt.Value,
                    cfg.termLongDate > .5f
                );
            }
            else
            {
                holoRows[0] = Txt("terminal.last");
                holoRows[1] = Txt(sessionStored ? "terminal.unknown" : "terminal.never");
                holoRows[2] = cfg.hintTerminal > .5f ? Txt("terminal.hint") : "";
                holoRows[3] = "";
            }
        }
        holoPoints.Clear();
        holoUvs.Clear();
        holoColors.Clear();
        holoTriangles.Clear();
        var green = new Color32(96, 255, 128, 255);
        var white = new Color32(255, 255, 255, 255);
        ScreenLine(holoRows[0], .43f, .072f, green);
        ScreenLine(Scrambled(holoRows[1], scrambling), .03f, .185f, white);
        ScreenLine(
            Scrambled(holoRows[2], scrambling),
            -.27f,
            holoTimed ? .125f : .075f,
            holoTimed ? white : green
        );
        ScreenLine(holoRows[3], -.50f, .066f, green);
        holoWords.Clear();
        holoWords.SetVertices(holoPoints);
        holoWords.SetUVs(0, holoUvs);
        holoWords.SetColors(holoColors);
        holoWords.SetTriangles(holoTriangles, 0);
        holoWords.RecalculateBounds();
    }

    /// <summary>Eine Zeile der Anzeige. Zu lange Texte werden kleiner, damit sie in die Projektion passen.</summary>
    void ScreenLine(string text, float bottom, float unit, Color32 color)
    {
        if (string.IsNullOrEmpty(text))
            return;
        text = text.Replace('\n', ' ');
        float width = HoloWidth(HoloSpell(text));
        HoloLine(text, bottom, Min(unit * cfg.termText, LineRoom / Max(.1f, width)), color);
    }

    /// <summary>Beim Speichern springen die Ziffern, bis sie von links nach rechts einrasten.</summary>
    string Scrambled(string text, bool active)
    {
        if (!active || string.IsNullOrEmpty(text))
            return text;
        char[] letters = text.ToCharArray();
        for (
            int i = (int)(letters.Length * terminalSaved / ScrambleSeconds);
            i < letters.Length;
            i++
        )
            if (char.IsDigit(letters[i]))
                letters[i] = (char)('0' + UnityEngine.Random.Range(0, 10));
        return new string(letters);
    }

    /// <summary>Funken als kurze Lichtstriche in Flugrichtung, dazu das Aufblitzen am Ursprung.</summary>
    void DrawSparks(float away)
    {
        if (away > cfg.termSparkSee)
            return;
        if (sparkFlash > 0)
            DrawGlow(
                sparkAt,
                .5f + .5f * sparkFlash,
                sparkFlash * (flashes ? 1.1f : .3f),
                new Color(1, .82f, .45f)
            );
        // Alle Funken in einem Netz, also ein Zeichenaufruf
        Vector3 eye = viewCamera.transform.position;
        bool any = false;
        for (int i = 0; i < sparks.Length; i++)
        {
            Spark s = sparks[i];
            Vector3 along = Vector3.zero,
                across = Vector3.zero;
            var color = new Color(0, 0, 0, 0);
            if (s.ttl > 0)
            {
                any = true;
                float speed = Mathf.Max(.05f, s.speed.magnitude),
                    left = s.ttl / s.span;
                Vector3 way = s.speed / speed;
                along = way * ((.025f + speed * .0225f) * cfg.termSparkSize);
                across = Vector3.Cross(way, eye - s.at).normalized * (.014f * cfg.termSparkSize);
                color = Color.Lerp(new Color(1, .35f, .06f), new Color(1, .86f, .42f), left);
                color.a = Sat(left * 2.2f);
            }
            sparkPoints[i * 4] = s.at - along - across;
            sparkPoints[i * 4 + 1] = s.at - along + across;
            sparkPoints[i * 4 + 2] = s.at + along + across;
            sparkPoints[i * 4 + 3] = s.at + along - across;
            for (int k = 0; k < 4; k++)
                sparkColors[i * 4 + k] = color;
        }
        if (!any)
            return;
        holoSparks.SetVertices(sparkPoints);
        holoSparks.SetColors(sparkColors);
        holoSparks.bounds = new Bounds(
            new Vector3(terminal.x, terminal.y + 1.5f, terminal.z),
            Vector3.one * 30
        );
        DrawHolo(HoloSpark, holoSparks, Matrix4x4.identity, 1.5f, Color.white);
    }

    readonly Vector3[] sparkPoints = new Vector3[SparkCount * 4];
    readonly Color[] sparkColors = new Color[SparkCount * 4];

    /// <summary>Netz mit einem Rechteck je Funke. Ecken und Farben setzt DrawSparks in jedem Bild.</summary>
    void BuildSparkMesh()
    {
        holoSparks = HoloMesh("Hologram sparks");
        holoSparks.MarkDynamic();
        var uvs = new Vector2[SparkCount * 4];
        var triangles = new int[SparkCount * 6];
        for (int i = 0; i < SparkCount; i++)
        {
            for (int k = 0; k < 4; k++)
                uvs[i * 4 + k] = holoQuad.uv[k];
            for (int k = 0; k < 6; k++)
                triangles[i * 6 + k] = i * 4 + quadCorners[k];
        }
        holoSparks.vertices = sparkPoints;
        holoSparks.uv = uvs;
        holoSparks.triangles = triangles;
    }
}
