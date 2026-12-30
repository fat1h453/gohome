using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Abbilder auf den Knöpfen des Figureneditors: die beiden Grundköpfe ohne Haare und Bart, jede Frisur und jeder Barttyp für
// sich allein, Haut, Haar, Bart, Rucksack und Schuh in jeder Farbe, dazu die Symbole für Ansicht, Winter, Zufall, "ohne" und
// Abbruch aus Blender/hero_robot.py. Alle liegen nebeneinander in einem Bild, das nur neu entsteht, wenn sich Hautton,
// Haarfarbe, Frisur, Bart, Körper oder Regler ändern. Das Licht rechnet das Skript wie beim Abbruchknopf in die Vertexfarben.
// Regler: Debug-Seite Robot Stage.
public sealed partial class Fernlicht
{
    const int PictureHair = 2, // erstes Abbild der Frisuren, davor die beiden Köpfe
        PictureSkin = PictureHair + 6, // Gesicht je Hautton
        PictureHairTone = PictureSkin + 6, // gewählte Frisur je Haarfarbe
        PictureBeard = PictureHairTone + 6, // Barttypen
        PictureBeardTone = PictureBeard + BeardStyles, // gewählter Bart je Farbe
        PicturePack = PictureBeardTone + 6, // Rucksack je Farbe
        PictureShoes = PicturePack + 6, // Schuh je Farbe
        IconPortrait = PictureShoes + 3,
        IconBody = IconPortrait + 1,
        IconDice = IconBody + 1,
        IconSnow = IconDice + 1,
        IconNone = IconSnow + 1,
        IconExit = IconNone + 1,
        IconAsk = IconExit + 1,
        PictureCount = IconAsk + 1;
    static readonly string[] LookIcons = { "iconPortrait", "iconBody", "iconDice", "iconSnow", "iconNone", "iconExit", "iconAsk" };

    /// <summary>Pixel je Abbild. Kleine Grafikchips begrenzen die Breite des gemeinsamen Bildes.</summary>
    static int PictureSize => Mathf.Clamp(SystemInfo.maxTextureSize / PictureCount, 64, 160);

    const int HairStyles = 6,
        HairBald = 3;

    RenderTexture lookPictures;
    CommandBuffer picturePass;
    (int gender, int skin, int hair, int cut, int beard, int beardTone, float turn, float light) picturesShown;
    readonly Mesh[] pictureMeshes = new Mesh[PictureCount];
    readonly string[] pictureIds = new string[PictureCount];
    readonly (Color, Color, Color, float, float)[] pictureLooks = new (Color, Color, Color, float, float)[PictureCount];
    readonly Vector3[][] pictureNormals = new Vector3[PictureCount][];

    /// <summary>Malt die Abbilder neu, wenn sie fehlen oder veraltet sind. Außerhalb von OnGUI, einmal je Bild.</summary>
    void TickLookPictures()
    {
        var look = (characterGender, characterSkinTone, characterHairTone, characterHairStyle, characterBeardStyle, BeardTone, cfg.pictureTurn, cfg.pictureLight);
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
        string cut = "locks" + (characterHairStyle == HairBald ? 0 : characterHairStyle) + "0";
        for (int i = 0; i < SkinToneColors.Length; i++)
            Picture(PictureSkin + i, FaceModels[characterGender * 4], new Vector3(0, .04f, 0), .235f, SkinToneColors[i], hair);
        for (int i = 0; i < HairToneColors.Length; i++)
        {
            Picture(PictureHairTone + i, cut, new Vector3(0, .03f, -.05f), .33f, skin, HairToneColors[i]);
            Picture(PictureBeardTone + i, BeardModel(characterBeardStyle), BeardMiddle(characterBeardStyle), BeardHalf(characterBeardStyle), skin, HairToneColors[i]);
        }
        for (int i = 0; i < BeardStyles; i++)
            Picture(PictureBeard + i, BeardModel(i), BeardMiddle(i), BeardHalf(i), skin, HairToneColors[BeardTone]);
        for (int i = 0; i < LookIcons.Length; i++)
            Picture(IconPortrait + i, LookIcons[i], Vector3.zero, .54f, Color.white, Color.white, default, IconPortrait + i >= IconExit ? -cfg.pictureTurn : 0);
        // Der Rucksack zeigt seine Rückseite, der Schuh seine Seite
        for (int i = 0; i < PackColors.Length; i++)
            Picture(PicturePack + i, "n_harness0", new Vector3(0, .355f, -.325f), .315f, Color.white, Color.white, PackColors[i], 180);
        for (int i = 0; i < ShoeColors.Length; i++)
            Picture(PictureShoes + i, "n_newfoot00" + ShoeEndings[i], new Vector3(0, 0, .055f), .2f, Color.white, Color.white, default, 90);
        RenderTexture before = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(picturePass);
        RenderTexture.active = before;
    }

    // Bildausschnitt je Barttyp: Der lange Bart hängt tiefer, der Schnauzer ist klein
    static Vector3 BeardMiddle(int style) =>
        style == 1 ? new Vector3(0, -.075f, .12f)
        : style == 2 ? new Vector3(0, -.135f, .1f)
        : style == 3 ? new Vector3(0, -.14f, .06f)
        : new Vector3(0, -.08f, .06f);

    static float BeardHalf(int style) =>
        style == 1 ? .15f
        : style == 2 ? .15f
        : style == 3 ? .24f
        : .215f;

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
        int side = PictureSize;
        picturePass.SetViewport(new Rect(cell * side, 0, side, side));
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

    /// <summary>
    /// Knopf mit Bild statt Text. Alle sehen gleich aus: Platte wie überall im Menü, darin eine vertiefte Mulde mit weichem
    /// Licht hinter dem Bild. tone färbt das Licht, damit Farben auch am kleinen Bild zu erkennen sind.
    /// </summary>
    bool LookButton(Rect area, int cell, bool chosen, Color? tone = null)
    {
        bool hit = MenuButton(area, null, chosen);
        if (Event.current.type != EventType.Repaint)
            return hit;
        float rim = (chosen ? 4 : 3) * uiScale,
            grow = (chosen || Hovered(area) ? 1.06f : 1) * cfg.lookPicture;
        var bowl = new Rect(area.x + rim, area.y + rim, area.width - 2 * rim, area.height - 2 * rim);
        DrawPlate(bowl, plateWell);
        Color light = Color.Lerp(new Color(.48f, .78f, .78f), new Color(.84f, .97f, .95f), chosen ? .5f : 0);
        if (tone.HasValue)
            light = Color.Lerp(light, Color.Lerp(tone.Value, Color.white, .55f), cfg.lookTint);
        light.a = cfg.pictureBack * (chosen ? 1 : .8f);
        Color old = GUI.color;
        GUI.color = light;
        float inset = 2 * uiScale;
        GUI.DrawTexture(new Rect(bowl.x + inset, bowl.y + inset, bowl.width - 2 * inset, bowl.height - 2 * inset), SoftLight());
        GUI.color = old;
        float side = Min(area.width, area.height) * grow;
        DrawIcon(new Rect(area.center.x - side * .5f, area.center.y - side * .5f, side, side), cell);
        return hit;
    }

    /// <summary>Ein Feld des Sammelbilds ohne Grund.</summary>
    void DrawIcon(Rect area, int cell)
    {
        if (lookPictures == null || Event.current.type != EventType.Repaint)
            return;
        GUI.DrawTextureWithTexCoords(area, lookPictures, new Rect(cell / (float)PictureCount, 0, 1f / PictureCount, 1));
    }

    Texture2D softLight; // weicher Lichtkreis hinter den Abbildern

    Texture2D SoftLight()
    {
        if (softLight)
            return softLight;
        const int n = 64;
        softLight = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float a = (x + .5f) / n * 2 - 1,
                b = (y + .5f) / n * 2 - 1,
                far = Sqrt(a * a + b * b * 1.1f);
            // Am Rand bleibt ein Rest, damit dunkles Haar sich auch dort abhebt
            softLight.SetPixel(x, y, new Color(1, 1, 1, .48f + .52f * (1 - Curve(Sat(far)))));
        }
        softLight.Apply();
        return softLight;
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
