using System.Collections.Generic;
using UnityEngine;

// Der Erfinder unter den Affen: dick, schwarzes Fell, auf dem offenen Schädel ein Glasbehälter, in dem sein großes
// Gehirn schwimmt. Er hat die Sprungstiefel des Gorillas gebaut.
// Modelle: Blender/build_tale_models.py, Funktion inventor.
public sealed partial class Fernlicht
{
    Animal inventor; // bleibt derselbe, solange die Welt besteht
    Dictionary<string, string> inventorDress;
    readonly HashSet<string> glassReady = new HashSet<string>();

    /// <summary>Der nächste Affe wird zum Erfinder und bleibt es. Das Seil hat jetzt das Känguru.</summary>
    void ChooseInventor()
    {
        if (inventor != null)
            return;
        float nearest = 1e9f;
        foreach (Animal e in creatures)
            if (e.kind == KindMonkey && D(e.x, e.z) < nearest)
            {
                nearest = D(e.x, e.z);
                inventor = e;
            }
    }

    Dictionary<string, string> InventorDress()
    {
        if (inventorDress != null)
            return inventorDress;
        inventorDress = new Dictionary<string, string>();
        foreach (
            string part in new[] { "Body", "Head", "Jaw", "Arm", "Hand", "Leg", "Foot", "Tail" }
        )
            inventorDress["monkey" + part] = "invent" + part;
        return inventorDress;
    }

    /// <summary>
    /// Durchsichtige Hülle für DrawHolo. Der Shader liest die Helligkeit aus den UVs: ein Grundton, dazu helle Streifen.
    /// </summary>
    Mesh GlassMesh(string id, float plain, float streaks)
    {
        if (!meshes.TryGetValue(id, out Mesh glass) || !glassReady.Add(id))
            return glass;
        Vector3[] points = glass.vertices;
        var shine = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            float turn = Mathf.Atan2(points[i].x, points[i].z),
                streak = Mathf.Pow(Mathf.Max(0, Mathf.Sin(2 * turn + .8f)), 6);
            shine[i] = new Vector2(.5f + .5f * (1 - Mathf.Clamp01(plain + streaks * streak)), .5f);
        }
        glass.uv = shine;
        return glass;
    }

    /// <summary>Glasbehälter mit schwimmendem Gehirn auf dem Kopf. head ist die Lage des Kopfes.</summary>
    void DrawBrain(Matrix4x4 head, Pose p)
    {
        Matrix4x4 before = parent;
        head *= Matrix4x4.TRS(
            new Vector3(cfg.brainSide, cfg.brainHeight, cfg.brainFront),
            Quaternion.identity,
            Vector3.one * Max(.05f, cfg.brainSize)
        );
        parent = head;
        Part("brainCap", 0, 0, 0, 0, 0);
        float think = 1 + .035f * Sin(clock * 5.2f) + .06f * p.charge * Sin(clock * 21);
        parent =
            head
            * Matrix4x4.TRS(
                new Vector3(
                    .008f * Sin(clock * 1.3f),
                    .445f + .014f * Sin(clock * 1.9f),
                    -.01f + .008f * Cos(clock * 1.1f)
                ),
                Rotation(
                    .16f * Sin(clock * .8f),
                    .06f * Sin(clock * 1.4f),
                    .07f * Cos(clock * 1.2f)
                ),
                Vector3.one * think
            );
        Part("brainMass", 0, 0, 0, 0, 0);
        if (GlassMesh("brainGlass", .3f, .45f) is Mesh glass)
            DrawHolo(HoloGlow, glass, head, .85f, new Color(.45f, 1, .85f));
        // Luftblasen steigen auf
        for (int i = 0; i < 4; i++)
        {
            float t = Mathf.Repeat(clock * .4f + i * .27f, 1);
            DrawGlow(
                head.MultiplyPoint3x4(
                    new Vector3(.13f * Sin(i * 2.3f), .30f + .27f * t, .13f * Cos(i * 2.3f))
                ),
                .07f,
                .9f * Sin(t * 3.1415927f),
                new Color(.7f, 1, .95f)
            );
        }
        parent = before;
    }
}
