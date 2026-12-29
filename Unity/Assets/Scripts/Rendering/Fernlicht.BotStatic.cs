using UnityEngine;

// Bildrauschen auf der Bildröhre des Kapselroboters, kurz nach jedem Schlag auf den Knopf. Erst ist das Bild ganz
// gestört, dann scheint das Gesicht zwischen den Resten wieder durch. Ohne Blitzlicht steht das Rauschen fast still und
// ist grauer. Regler: Debug-Seite Robot Punch.
public sealed partial class Fernlicht
{
    const int StaticFrames = 4; // je vier volle und vier lückenhafte Bilder
    const int StaticWide = 34,
        StaticHigh = 20; // Bildpunkte der gestörten Röhre
    bool staticBuilt;

    /// <summary>Anteil der Störung: 1 gleich nach dem Treffer, 0 = klares Bild.</summary>
    float BotStatic()
    {
        if (!characterEditorOpen || cfg.botStaticTime <= .01f)
            return 0;
        return 1 - Sat(joltTime / cfg.botStaticTime);
    }

    /// <summary>Zeichnet das Rauschen. Liefert true, solange vom Gesicht nichts zu sehen ist.</summary>
    bool DrawBotStatic(Matrix4x4 head)
    {
        float left = BotStatic();
        if (left <= 0)
            return false;
        if (!staticBuilt)
            BuildStatic();
        bool full = left > .4f;
        // Mit abgeschalteten Blitzen nur vier ruhige Wechsel je Sekunde
        int step = Mathf.FloorToInt(joltTime * (flashes ? Max(1, cfg.botStaticRate) : 4)),
            frame = (step * 7 + step / 3) % StaticFrames;
        BeginBright();
        BotPiece((flashes ? "botNoise" : "botCalm") + (frame + (full ? 0 : StaticFrames)), head);
        EndBright();
        return full;
    }

    /// <summary>Baut die Rauschbilder einmal. Eigener Zufall, damit die Seeds der Welt unberührt bleiben.</summary>
    void BuildStatic()
    {
        staticBuilt = true;
        var dice = new System.Random(77);
        for (int calm = 0; calm < 2; calm++)
            for (int i = 0; i < 2 * StaticFrames; i++)
            {
                string id = (calm == 0 ? "botNoise" : "botCalm") + i;
                meshes[id] = StaticMesh(id, dice, i < StaticFrames, calm == 1);
            }
    }

    static Mesh StaticMesh(string id, System.Random dice, bool full, bool calm)
    {
        var points = new System.Collections.Generic.List<Vector3>();
        var colors = new System.Collections.Generic.List<Color32>();
        var lines = new System.Collections.Generic.List<int>();
        int torn = dice.Next(StaticHigh); // eine Bildzeile ist verrutscht
        for (int row = 0; row < StaticHigh; row++)
        {
            float slip = !calm && Mathf.Abs(row - torn) < 2 ? .5f : 0,
                glow = .55f + .45f * (float)dice.NextDouble();
            for (int k = 0; k < StaticWide; k++)
            {
                if (!full && dice.NextDouble() < .62)
                    continue;
                float shade = (float)dice.NextDouble();
                shade = calm ? .16f + .22f * shade : shade * shade * glow;
                var tone = new Color(.55f * shade + .02f, shade + .03f, .72f * shade + .03f);
                int first = points.Count;
                for (int c = 0; c < 4; c++)
                {
                    float x = ((k + slip + (c == 1 || c == 2 ? 1 : 0)) / (StaticWide + .5f) * 2 - 1) * .99f,
                        y = ((row + (c > 1 ? 1 : 0)) / (float)StaticHigh * 2 - 1) * .56f,
                        bulge = Mathf.Min(1, Mathf.Max(Mathf.Abs(x) / 1.05f, Mathf.Abs(y) / .6f));
                    points.Add(new Vector3(x, y, .052f + .075f * (1 - bulge * bulge) + .05f)); // vor Augen und Mund
                    colors.Add(tone);
                }
                lines.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }
        var mesh = new Mesh { name = id };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(lines, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
