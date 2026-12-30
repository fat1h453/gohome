using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Der Knopf "Cancel expedition": Gehäuse (cancelBase) und Taste (cancelCap) aus Blender werden in ein eigenes Bild
// gerendert, das der Figureneditor als Schaltfläche zeigt. Licht rechnet das Skript in die Vertexfarben, dafür genügt
// der immer vorhandene Shader Hidden/Internal-Colored. Modellmaße: 2.64 breit, 1 hoch, Vorderseite +z.
public sealed partial class Fernlicht
{
    const int CancelIdle = 0,
        CancelHover = 1,
        CancelAsking = 2;
    const float CancelWide = 2.64f;

    int cancelLook;
    float cancelPushed = -9; // Zeit des letzten Drucks
    RenderTexture cancelImage;
    Material cancelMaterial;
    CommandBuffer cancelPass;
    readonly Dictionary<string, Mesh> cancelMeshes = new Dictionary<string, Mesh>();
    Vector4 cancelShown; // womit das Bild zuletzt entstand

    /// <summary>Wie tief die Taste gerade eingedrückt ist, 0 bis 1.</summary>
    float CancelPress => Sat(1 - (Time.unscaledTime - cancelPushed) / .22f);

    void DrawCancelModel(Rect area)
    {
        if (cancelImage == null || Event.current.type != EventType.Repaint)
            return;
        // Im Seitenverhältnis des Modells mittig in die Fläche
        float wide = Min(area.width, area.height * CancelWide),
            high = wide / CancelWide;
        GUI.DrawTexture(new Rect(area.center.x - wide * .5f, area.center.y - high * .5f, wide, high), cancelImage);
    }

    /// <summary>Rendert das Bild neu, wenn sich Zustand oder Regler geändert haben. Außerhalb von OnGUI, einmal je Bild.</summary>
    void TickCancelModel()
    {
        float light = cfg.cancelRed
            * (cancelLook == CancelHover ? 1.2f : cancelLook == CancelAsking ? 1.35f + (flashes ? .2f * Sin(botClock * 8) : 0) : 1);
        var look = new Vector4(light, CancelPress, cfg.cancelTilt, cfg.cancelTravel);
        if (cancelImage != null && cancelImage.IsCreated() && look == cancelShown)
            return;
        if (!meshes.ContainsKey("cancelBase") || !meshes.ContainsKey("cancelCap"))
            return;
        cancelShown = look;
        if (cancelImage == null)
            cancelImage = new RenderTexture(528, 200, 24) { antiAliasing = 4, hideFlags = HideFlags.DontSave };
        cancelPass ??= new CommandBuffer { name = "Fernlicht • Abbruchknopf" };
        Quaternion tilt = Quaternion.Euler(-cfg.cancelTilt, 0, 0);
        float half = CancelWide * .5f * 1.02f,
            high = half * cancelImage.height / cancelImage.width;
        cancelPass.Clear();
        cancelPass.SetRenderTarget(cancelImage);
        cancelPass.ClearRenderTarget(true, true, Color.clear);
        cancelPass.SetViewProjectionMatrices(
            Matrix4x4.Translate(new Vector3(0, 0, -3)),
            Matrix4x4.Ortho(-half, half, -high, high, .1f, 10)
        );
        PaintedPiece(cancelPass, "cancelBase", Matrix4x4.Rotate(tilt), 1);
        PaintedPiece(cancelPass, "cancelCap", Matrix4x4.TRS(tilt * new Vector3(0, 0, -cfg.cancelTravel * CancelPress), tilt, Vector3.one), light);
        RenderTexture before = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(cancelPass);
        RenderTexture.active = before;
    }

    /// <summary>Material, das nur die Vertexfarben zeigt.</summary>
    Material VertexPaint()
    {
        if (cancelMaterial == null)
        {
            cancelMaterial = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.DontSave };
            cancelMaterial.SetInt("_SrcBlend", (int)BlendMode.One);
            cancelMaterial.SetInt("_DstBlend", (int)BlendMode.Zero);
            cancelMaterial.SetInt("_Cull", (int)CullMode.Off);
            cancelMaterial.SetInt("_ZWrite", 1);
            cancelMaterial.SetInt("_ZTest", (int)CompareFunction.LessEqual);
        }
        return cancelMaterial;
    }

    /// <summary>Zeichnet ein Modell mit gerechnetem Licht in einen Befehlspuffer, auch für den Starthebel.</summary>
    void PaintedPiece(CommandBuffer pass, string id, Matrix4x4 pose, float light)
    {
        if (!cancelMeshes.TryGetValue(id, out Mesh lit))
        {
            lit = Instantiate(meshes[id]);
            lit.hideFlags = HideFlags.DontSave;
            lit.RecalculateNormals(); // die Modelle bringen keine Normalen mit
            cancelMeshes[id] = lit;
        }
        Mesh plain = meshes[id];
        Vector3[] normals = lit.normals;
        Color[] colors = plain.colors;
        Vector3 sun = new Vector3(-.35f, .65f, .68f).normalized;
        for (int i = 0; i < colors.Length; i++)
        {
            Vector3 n = pose.MultiplyVector(normals[i]).normalized;
            float shade = (.45f + .65f * Max(0, Vector3.Dot(n, sun))) * light,
                shine = Mathf.Pow(Max(0, Vector3.Dot(n, (sun + Vector3.forward).normalized)), 24) * .22f;
            Color c = colors[i];
            colors[i] = new Color(Sat(c.r * shade + shine), Sat(c.g * shade + shine), Sat(c.b * shade + shine), 1);
        }
        lit.colors = colors;
        pass.DrawMesh(lit, pose, VertexPaint(), 0, 0);
    }
}
