using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Abbilder auf den Knöpfen des Figureneditors: die beiden Grundköpfe ohne Haare und Bart, jede Frisur und jeder Bart für
// sich allein, dazu Rucksack und Schuh in jeder Farbe. Alle liegen nebeneinander in einem Bild, das nur neu entsteht, wenn sich Hautton, Haarfarbe, Körper oder
// Regler ändern. Das Licht rechnet das Skript wie beim Abbruchknopf in die Vertexfarben.
// Regler: Debug-Seite Robot Stage.
public sealed partial class Fernlicht
{
    const int PictureSize = 160, // Pixel je Abbild
        PictureHair = 2, // erstes Abbild der Frisuren, davor die beiden Köpfe
        PictureBeard = PictureHair + 6, // erstes Abbild der Bärte, einer je Farbe
        PicturePack = PictureBeard + 6, // Rucksack je Farbe
        PictureShoes = PicturePack + 6, // Schuh je Farbe
        PictureCount = PictureShoes + 3;

    const int HairStyles = 6,
        HairBald = 3;

    RenderTexture lookPictures;
    CommandBuffer picturePass;
    (int gender, int skin, int hair, float turn, float light) picturesShown;
    readonly Mesh[] pictureMeshes = new Mesh[PictureCount];
    readonly string[] pictureIds = new string[PictureCount];
    readonly (Color, Color, Color, float, float)[] pictureLooks = new (Color, Color, Color, float, float)[PictureCount];
    readonly Vector3[][] pictureNormals = new Vector3[PictureCount][];

    /// <summary>Malt die Abbilder neu, wenn sie fehlen oder veraltet sind. Außerhalb von OnGUI, einmal je Bild.</summary>
    void TickLookPictures()
    {
        var look = (characterGender, characterSkinTone, characterHairTone, cfg.pictureTurn, cfg.pictureLight);
        if (lookPictures != null && lookPictures.IsCreated() && look == picturesShown)
            return;
        picturesShown = look;
        if (lookPictures == null)
            lookPictures = new RenderTexture(PictureSize * PictureCount, PictureSize, 24) { antiAliasing = 4, hideFlags = HideFlags.DontSave };
        picturePass ??= new CommandBuffer { name = "Fernlicht • Abbilder im Figureneditor" };
        picturePass.Clear();
        picturePass.SetRenderTarget(lookPictures);
        picturePass.ClearRenderTarget(true, true, Color.clear);
        Color skin = SkinToneColors[characterSkinTone],
            hair = HairToneColors[characterHairTone];
        for (int i = 0; i < 2; i++)
            Picture(i, FaceModels[i * 4], new Vector3(0, .05f, 0), .27f, skin, hair);
        for (int i = 0; i < HairStyles; i++)
            if (i != HairBald)
                Picture(PictureHair + i, "locks" + i + "0", new Vector3(0, .03f, -.05f), .33f, skin, hair);
        string beard = characterGender == 0 ? "beardM" : "beardF";
        for (int i = 0; i < HairToneColors.Length; i++)
            Picture(PictureBeard + i, beard, new Vector3(0, -.08f, .06f), .235f, skin, HairToneColors[i]);
        // Der Rucksack zeigt seine Rückseite, der Schuh seine Seite
        for (int i = 0; i < PackColors.Length; i++)
            Picture(PicturePack + i, "n_harness0", new Vector3(0, .355f, -.325f), .315f, Color.white, Color.white, PackColors[i], 180);
        for (int i = 0; i < ShoeColors.Length; i++)
            Picture(PictureShoes + i, "n_newfoot00" + ShoeEndings[i], new Vector3(0, 0, .055f), .2f, Color.white, Color.white, default, 90);
        RenderTexture before = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(picturePass);
        RenderTexture.active = before;
    }

    /// <summary>Ein Modell in sein Feld. half ist der halbe Bildausschnitt in Metern um middle.</summary>
    void Picture(int cell, string id, Vector3 middle, float half, Color skin, Color hair, Color pack = default, float face = 0)
    {
        if (!meshes.TryGetValue(id, out Mesh plain))
            return;
        Mesh lit = pictureMeshes[cell];
        if (lit == null || pictureIds[cell] != id)
        {
            if (lit != null)
                DestroyImmediate(lit);
            lit = pictureMeshes[cell] = Instantiate(plain);
            lit.hideFlags = HideFlags.DontSave;
            lit.RecalculateNormals(); // die Modelle bringen keine Normalen mit
            pictureNormals[cell] = lit.normals;
            pictureIds[cell] = id;
            pictureLooks[cell] = default;
        }
        Quaternion turn = Quaternion.Euler(0, cfg.pictureTurn + face, 0);
        var look = (skin, hair, pack, cfg.pictureTurn, cfg.pictureLight);
        if (pictureLooks[cell] != look)
        {
            pictureLooks[cell] = look;
            PaintPicture(plain, lit, pictureNormals[cell], turn, skin, hair, pack);
        }
        picturePass.SetViewport(new Rect(cell * PictureSize, 0, PictureSize, PictureSize));
        picturePass.SetViewProjectionMatrices(
            Matrix4x4.Translate(new Vector3(0, 0, -3)),
            Matrix4x4.Ortho(-half, half, -half, half, .1f, 10)
        );
        picturePass.DrawMesh(lit, Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-middle), VertexPaint(), 0, 0);
    }

    /// <summary>Rechnet Farbe und Licht eines Abbilds in die Punkte.</summary>
    void PaintPicture(Mesh plain, Mesh lit, Vector3[] normals, Quaternion turn, Color skin, Color hair, Color pack)
    {
        Vector3 sun = new Vector3(-.4f, .6f, .7f).normalized,
            glint = (sun + Vector3.forward).normalized;
        Color32[] kinds = plain.colors32;
        Color[] colors = plain.colors;
        for (int i = 0; i < colors.Length; i++)
        {
            // Alpha 41 = Haut, 82 = Haar, 120 = Rucksack, wie im Inselshader
            Color c = kinds[i].a == 41 ? colors[i] * skin : kinds[i].a == 82 ? colors[i] * hair : kinds[i].a == 120 ? colors[i] * pack : colors[i];
            Vector3 n = turn * normals[i];
            float shade = (.55f + .6f * Max(0, Vector3.Dot(n, sun))) * cfg.pictureLight,
                shine = Mathf.Pow(Max(0, Vector3.Dot(n, glint)), 18) * .1f + .1f * Sq(1 - Sat(n.z)); // heller Rand hebt dunkles Haar ab
            colors[i] = new Color(Sat(c.r * shade + shine), Sat(c.g * shade + shine), Sat(c.b * shade + shine), 1);
        }
        lit.colors = colors;
    }

    /// <summary>Setzt ein Abbild mittig in den Knopf.</summary>
    void DrawPicture(Rect area, int cell, Color? ground = null)
    {
        if (lookPictures == null || Event.current.type != EventType.Repaint)
            return;
        float side = Min(area.width, area.height) - 4 * uiScale,
            rim = (ground.HasValue ? 4 : 7) * uiScale;
        // Heller Grund, damit auch dunkles Haar zu erkennen ist
        Fill(new Rect(area.x + rim, area.y + rim, area.width - 2 * rim, area.height - 2 * rim), ground ?? Color.Lerp(new Color(.07f, .19f, .21f), new Color(.72f, .86f, .87f), cfg.pictureBack));
        GUI.DrawTextureWithTexCoords(
            new Rect(area.center.x - side / 2, area.center.y - side / 2, side, side),
            lookPictures,
            new Rect(cell / (float)PictureCount, 0, 1f / PictureCount, 1)
        );
    }

    /// <summary>Durchgestrichener Kreis für "ohne".</summary>
    void DrawNone(Rect area)
    {
        float side = 30 * uiScale;
        GUI.DrawTexture(new Rect(area.center.x - side / 2, area.center.y - side / 2, side, side), CrossedCircle());
    }

    // ---------------------------------------------------------------- Schuhe

    // Je Farbe ein eigenes Modell aus Blender/build_shoes.py, der erste Eintrag ist das Original
    static readonly Color[] ShoeColors =
    {
        new Color(.76f, .16f, .52f), // Lila
        new Color(.59f, .91f, .37f), // Hellgrün
        new Color(.27f, 1f, .08f), // Neongrün
    };
    static readonly string[] ShoeEndings = { "", "_g1", "_g2" };

    int characterShoes; // Farbe der Schuhe
    Mesh shoeMesh; // ersetzt in Put das nächste Modell, siehe DrawLeg
    Matrix4x4 editorShoe = Matrix4x4.identity; // Lage des linken Schuhs im Figureneditor

    /// <summary>Modell von Schuh oder Winterschaft in der gewählten Farbe, null = Original.</summary>
    Mesh ShoeModel(string id)
    {
        if (characterShoes <= 0 || !renderingPlayer)
            return null;
        if (dress != null && dress.TryGetValue(id, out string worn))
            id = worn;
        return meshes.TryGetValue(id + ShoeEndings[characterShoes], out Mesh model) ? model : null;
    }

    // ---------------------------------------------------------------- Klänge der Werkzeuge

    float sprayNext; // ab dieser Sprühzeit beginnt das nächste Zischen
    int barberCombs,
        barberShaves;
    float trimmerNext;

    /// <summary>Zischen der Farbdose, solange der Nebel austritt.</summary>
    void TickSpraySound()
    {
        if (!Spraying || paintTime < sprayNext)
            return;
        sprayNext = paintTime + .75f;
        BotSound("editSpray", cfg.spraySound);
    }

    /// <summary>Schere und Kamm oder Trimmer und Rasiermesser, im Takt der Handbewegung aus BarberPose.</summary>
    void TickBarberSound()
    {
        float t = barberTime,
            end = BarberLength - .15f;
        if (t < .12f || t > end)
            return;
        if (barberKind == BarberHair)
        {
            int snips = Whole(t * cfg.barberSnip),
                combs = Whole(t * 13 / 6.2831853f + .25f); // ein Zug je Schwingung
            if (snips != barberSnips)
                BotSound("editSnip", cfg.snipSound * cfg.barberGain);
            if (combs != barberCombs)
                BotSound("editComb", cfg.combSound * cfg.barberGain);
            (barberSnips, barberCombs) = (snips, combs);
            return;
        }
        if (!BarberSecondHalf)
        {
            if (t < trimmerNext)
                return;
            if (trimmerNext <= 0)
                BotSound("editSpray", .3f * cfg.spraySound); // Rasierschaum
            trimmerNext = t + .42f;
            BotSound("editTrimmer", cfg.trimmerSound * cfg.barberGain);
            return;
        }
        int shaves = Whole(t * 12 / 3.1415927f + .5f); // ein Strich auf, einer ab
        if (shaves != barberShaves)
            BotSound("editRazor", cfg.razorSound * cfg.barberGain);
        barberShaves = shaves;
    }
}
