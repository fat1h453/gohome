using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

// Das Ölgemälde im Gorillatempel: Die Figur schleudert mit der Angel den Felsen vom Gorilla. Der Hintergrund besteht aus
// Pinselstrichen aus Blender/build_story_models.py. Die Figur wird im Spiel selbst gemalt, mit Gesicht, Haaren und genau
// der Kleidung und Ausrüstung, die sie in diesem Augenblick der Spielsession trug. Beides kommt einmal in eine Textur,
// an der Wand hängt nur noch eine Fläche. Shader: Resources/Painting.shader. Regler: Debug-Seite "Gorilla Planet".
public sealed partial class Fernlicht
{
    const float PortraitWide = 4, // halbe Breite und Höhe des Bildes (m), passend zu Blender
        PortraitHigh = 3.24f,
        PortraitClock = 2.732f; // Augenblick des Schleuderns: Der Felsen ist gerade in der Luft
    const int PortraitPixels = 1536; // Breite der Textur

    int portraitOutfit = -1; // Kleidung und Ausrüstung beim Schleudern, ein Merkmal je Bit, -1 = noch nie geschleudert
    int portraitShown = -2; // Merkmale auf dem fertigen Bild
    float portraitDone; // Pinselstärke, mit der es gemalt wurde
    bool paintingSelf; // Render läuft gerade
    RenderTexture portraitPicture;
    Material portraitMaterial;
    MaterialPropertyBlock portraitTint;
    Mesh portraitQuad;

    int OutfitNow() =>
        (coat ? 1 : 0)
        | (boots ? 2 : 0)
        | (laser ? 4 : 0)
        | (gloveOn ? 8 : 0)
        | (stinger ? 16 : 0)
        | (antennaOwned ? 32 : 0)
        | (starOwned ? 64 : 0)
        | (bananaOwned ? 128 : 0)
        | (stage == StageFish ? 256 : 0)
        | Mathf.Clamp(ropes, 0, 7) << 9;

    /// <summary>Hält fest, was die Figur beim Schleudern trägt. Aus StartFling.</summary>
    void KeepPortraitOutfit() => portraitOutfit = OutfitNow();

    void DressForPortrait(int outfit)
    {
        coat = (outfit & 1) != 0;
        boots = (outfit & 2) != 0;
        laser = (outfit & 4) != 0;
        gloveOn = (outfit & 8) != 0;
        stinger = (outfit & 16) != 0;
        antennaOwned = (outfit & 32) != 0;
        starOwned = (outfit & 64) != 0;
        bananaOwned = (outfit & 128) != 0;
        stage = (outfit & 256) != 0 ? StageFish : StageStart;
        ropes = outfit >> 9 & 7;
        rod = rodInHand = true;
    }

    // ---------------------------------------------------------------- Zustand anhalten

    /// <summary>
    /// Merkt sich alle einfachen Werte des Spiels samt Gelenken und Füßen. Für das Gemälde stellt sich die Figur kurz an
    /// einen anderen Ort und in eine andere Haltung, danach muss alles wieder genau so sein wie vorher.
    /// </summary>
    List<(object owner, FieldInfo field, object value)> Freeze()
    {
        const BindingFlags all =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var kept = new List<(object, FieldInfo, object)>();
        void Keep(object owner)
        {
            foreach (FieldInfo field in owner.GetType().GetFields(all))
                if (
                    !field.IsInitOnly
                    && (field.FieldType.IsValueType || field.FieldType == typeof(string))
                )
                    kept.Add((owner, field, field.GetValue(owner)));
        }
        Keep(this);
        foreach (FieldInfo field in GetType().GetFields(all))
            if (field.FieldType == typeof(Spring) && field.GetValue(this) is Spring spring)
                Keep(spring);
        foreach (Spring joint in joints ?? System.Array.Empty<Spring>())
            Keep(joint);
        foreach (Foot foot in feet)
            Keep(foot);
        return kept;
    }

    static void Thaw(List<(object owner, FieldInfo field, object value)> kept)
    {
        foreach (var (owner, field, value) in kept)
            field.SetValue(owner, value);
    }

    // ---------------------------------------------------------------- Malen

    /// <summary>Malt das Bild neu, wenn es fehlt, verloren ging oder die Figur darauf etwas anderes tragen muss.</summary>
    bool PreparePortrait()
    {
        if (paintingSelf || !meshes.TryGetValue("portrait", out Mesh strokes))
            return false;
        int outfit = portraitOutfit >= 0 ? portraitOutfit : OutfitNow();
        // Aussehen aus dem Figureneditor gehört dazu, Bits über der Ausrüstung
        int look =
            outfit
            + 4096
                * (
                    characterGender
                    + 4
                        * (
                            characterSkinTone
                            + 8 * (characterHairStyle + 8 * (characterHairTone + 8 * (characterPack + 8 * characterShoes)))
                        )
                );
        // Freie Farben aus dem Farbkreis ändern das Bild ebenfalls
        look = System.HashCode.Combine(look, skinRgb, hairRgb, packRgb, shoeRgb, beardRgb);
        if (
            portraitPicture != null
            && portraitPicture.IsCreated()
            && look == portraitShown
            && portraitDone == cfg.portraitBrush
        )
            return true;
        if (portraitMaterial == null)
        {
            var shader = Resources.Load<Shader>("Painting");
            if (shader == null)
                return false;
            portraitMaterial = new Material(shader);
        }
        int high = Mathf.RoundToInt(PortraitPixels * PortraitHigh / PortraitWide);
        if (portraitPicture == null)
            portraitPicture = new RenderTexture(PortraitPixels, high, 24)
            {
                name = "Gemälde",
                antiAliasing = 4,
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
        portraitPicture.Create();
        // Hintergrund: alle Striche nahe am Ursprung, dort reicht die Genauigkeit für ihre Reihenfolge
        var brush = new CommandBuffer { name = "Fernlicht • Gemälde" };
        brush.SetRenderTarget(portraitPicture);
        brush.ClearRenderTarget(true, true, new Color(.2f, .14f, .08f, 1));
        brush.SetViewProjectionMatrices(
            Matrix4x4.Scale(new Vector3(1, 1, -1))
                * Matrix4x4.TRS(Vector3.forward, Quaternion.Euler(0, 180, 0), Vector3.one).inverse,
            Matrix4x4.Ortho(
                PortraitWide, // gespiegelt: so steht die Figur links wie in Wirklichkeit
                -PortraitWide,
                -PortraitHigh,
                PortraitHigh,
                .4f,
                1.2f
            )
        );
        brush.DrawMesh(strokes, Matrix4x4.identity, portraitMaterial, 0, 0);
        Graphics.ExecuteCommandBuffer(brush);
        brush.Release();
        // Davor die Figur
        RenderTexture self = RenderTexture.GetTemporary(PortraitPixels / 2, high / 2, 24);
        var (tip, hook) = PaintSelf(self, outfit);
        portraitMaterial.SetFloat("_Brush", cfg.portraitBrush);
        PaintLine(tip, hook);
        Graphics.Blit(self, portraitPicture, portraitMaterial, 1);
        RenderTexture.ReleaseTemporary(self);
        portraitPicture.GenerateMips();
        portraitShown = look;
        portraitDone = cfg.portraitBrush;
        return true;
    }

    /// <summary>Zieht die Angelschnur mit einem feinen hellen Pinselstrich von der Rutenspitze zum Felsen, 0 bis 1 von unten links.</summary>
    void PaintLine(Vector3 lineFrom, Vector3 lineTo)
    {
        const int parts = 14;
        var points = new Vector3[parts * 2 + 2];
        var tones = new Color[points.Length];
        var links = new List<int>();
        for (int i = 0; i <= parts; i++)
        {
            float t = i / (float)parts,
                wide = (1.5f + .7f * Hash(i * 3.1f)) / PortraitPixels;
            Vector3 at =
                Vector3.Lerp(lineFrom, lineTo, t) + Vector3.down * (.03f * 4 * t * (1 - t));
            if (i == 0) // die dünne Rutenspitze, die der grobe Pinsel verschluckt
                at = lineFrom - new Vector3(.018f, .036f);
            at.z = 0;
            Vector3 side = Vector3.Cross(lineTo - lineFrom, Vector3.forward);
            side.z = 0;
            side = side.normalized * wide;
            points[2 * i] = at + side;
            points[2 * i + 1] = at - side;
            tones[2 * i] = tones[2 * i + 1] =
                i == 0
                    ? new Color(.16f, .3f, .3f)
                    : Color.Lerp(
                        new Color(1, .97f, .8f),
                        new Color(.95f, .82f, .55f),
                        Hash(i * 1.7f)
                    );
            if (i < parts)
                links.AddRange(
                    new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 2, 2 * i + 1, 2 * i + 3 }
                );
        }
        var stroke = new Mesh
        {
            vertices = points,
            colors = tones,
            triangles = links.ToArray(),
        };
        var brush = new CommandBuffer { name = "Fernlicht • Angelschnur" };
        brush.SetRenderTarget(portraitPicture);
        brush.ClearRenderTarget(true, false, Color.clear);
        brush.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, 1, 0, 1, -1, 1));
        brush.DrawMesh(stroke, Matrix4x4.identity, portraitMaterial, 0, 0);
        Graphics.ExecuteCommandBuffer(brush);
        brush.Release();
        if (Application.isPlaying)
            Destroy(stroke);
        else
            DestroyImmediate(stroke);
    }

    /// <summary>Rendert nur die Figur beim Schleudern, aus dem Blickwinkel des Hintergrunds. Liefert Rutenspitze und Haken im Bild.</summary>
    (Vector3 tip, Vector3 hook) PaintSelf(RenderTexture target, int outfit)
    {
        var kept = Freeze();
        Camera usual = viewCamera;
        var easel = new GameObject("Staffelei") { hideFlags = HideFlags.HideAndDontSave };
        Camera eye = easel.AddComponent<Camera>();
        eye.enabled = false;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = Color.clear;
        eye.nearClipPlane = .1f;
        eye.farClipPlane = 60;
        eye.fieldOfView = 55;
        eye.aspect = PortraitWide / PortraitHigh;
        eye.targetTexture = target;
        paintingSelf = true;
        try
        {
            // Derselbe Platz und Augenblick wie auf der Vorlage, siehe FernEnding.ShowPainting
            DressForPortrait(outfit);
            state = StatePlaying;
            story = StoryNone;
            dragonAct = DragonNone;
            ending = EndingTold;
            characterEditorOpen = rideActive = false;
            Vector3 rock = BoulderRest();
            x = rock.x + 6 * Sin(TrapTurn);
            z = rock.z + 6 * Cos(TrapTurn);
            y = camY = H(x, z);
            yaw = dir = Atan2(rock.x - x, rock.z - z);
            u = v = w = 0;
            grounded = true;
            grapple = injury = crouch = attack = delay = ouch = kick = 0;
            life = maxLife;
            flingClock = PortraitClock;
            boulderHeight = 2.3f;
            gesture = GestureNone;
            reelClock = 9;
            rodHold = rodBusy = 1;
            clock += 9; // die Gelenke springen sofort in die Haltung
            var me = new Vector3(x, y, z);
            Vector3 middle = Vector3.Lerp(me, rock, .45f) + Vector3.up * 1.7f;
            float side = TrapTurn - 1.2f;
            Vector3 from = middle + new Vector3(7.4f * Sin(side), -.5f, 7.4f * Cos(side));
            eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from));
            (cx, cy, cz) = (from.x, from.y, from.z);
            viewCamera = eye;
            UpdateBody(x, y, z, dir);
            clock += .01f;
            Person(x, y, z, dir, coat ? 1 : 0, false);
            eye.Render();
            Vector3 stone = rock + Vector3.up * boulderHeight;
            return (
                eye.WorldToViewportPoint(rodTip),
                eye.WorldToViewportPoint(
                    stone + (rodTip - stone).normalized * (cfg.boulderSize * .93f)
                )
            );
        }
        finally
        {
            viewCamera = usual;
            eye.targetTexture = null;
            Thaw(kept);
            if (Application.isPlaying)
                Destroy(easel);
            else
                DestroyImmediate(easel);
        }
    }

    /// <summary>Das fertige Bild als eine Fläche im Rahmen. wall ist die Mitte des Bildes, Blick nach +z.</summary>
    void DrawPicture(Matrix4x4 wall, float light)
    {
        if (!PreparePortrait())
            return;
        if (portraitQuad == null)
        {
            const float w = PortraitWide,
                h = PortraitHigh;
            portraitQuad = new Mesh
            {
                name = "Gemälde",
                vertices = new[]
                {
                    new Vector3(-w, -h, .02f),
                    new Vector3(w, -h, .02f),
                    new Vector3(w, h, .02f),
                    new Vector3(-w, h, .02f),
                },
                // Wer davorsteht, blickt nach -z und hat rechts die negative x-Achse
                uv = new[]
                {
                    new Vector2(1, 0),
                    new Vector2(0, 0),
                    new Vector2(0, 1),
                    new Vector2(1, 1),
                },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            portraitQuad.RecalculateBounds();
        }
        portraitTint ??= new MaterialPropertyBlock();
        portraitTint.SetTexture("_MainTex", portraitPicture);
        portraitTint.SetColor("_Tint", new Color(1.03f, 1, .9f) * light);
        Graphics.DrawMesh(
            portraitQuad,
            wall,
            ShowingMaterial(),
            0,
            viewCamera,
            0,
            portraitTint,
            false,
            false
        );
    }

    Material portraitShow;

    /// <summary>Graphics.DrawMesh zeichnet alle Durchgänge eines Materials, an der Wand gilt nur der letzte.</summary>
    Material ShowingMaterial()
    {
        if (portraitShow == null)
            portraitShow = new Material(Resources.Load<Shader>("PaintingShow"));
        return portraitShow;
    }

    void ReleasePortrait()
    {
        if (portraitPicture)
            portraitPicture.Release();
        if (portraitMaterial)
            Destroy(portraitMaterial);
        if (portraitShow)
            Destroy(portraitShow);
        if (portraitQuad)
            Destroy(portraitQuad);
    }
}
