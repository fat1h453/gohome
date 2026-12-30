using UnityEngine;
using UnityEngine.Rendering;

// Der Knopf "Quit": Gehäuse (cancelBase) und Taste (cancelCap) aus Blender sitzen klein auf der Brust des Kapselroboters,
// im Bild links vom Hebel, und gleiten mit ihm. Seine Fläche im Bild ist die Schaltfläche, siehe QuitButton in
// UI/Fernlicht.CharacterEditor.cs. Modellmaße: 2.64 breit, 1 hoch, Vorderseite +z. Regler: Debug-Seite Robot Stage.
public sealed partial class Fernlicht
{
    float cancelPushed = -9; // Zeit des letzten Drucks
    bool quitHot;
    Rect quitArea; // Fläche im Bild, aus dem letzten gezeichneten Bild
    Material cancelMaterial;

    /// <summary>Wie tief die Taste gerade eingedrückt ist, 0 bis 1.</summary>
    float CancelPress => Sat(1 - (Time.unscaledTime - cancelPushed) / Max(.02f, cfg.cancelPressTime));

    /// <summary>Gehäuse und Taste neben dem Hebel. seat ist der Sitz des Hebelsockels.</summary>
    void DrawChestQuit(Matrix4x4 seat, bool editing)
    {
        // Sein Platz in Roboterkoordinaten, der Brustwölbung nach gekippt, relativ zum Hebel befestigt
        Matrix4x4 chest =
            LeverSeat.inverse
            * Matrix4x4.TRS(
                new Vector3(cfg.cancelX, cfg.cancelY * BotStretch, cfg.cancelZ),
                Quaternion.Euler(cfg.cancelLean, cfg.cancelTurn, 0),
                Vector3.one
            );
        // In der Nahaufnahme ist die Brust nicht im Bild: Er rückt auf die Höhe des Hebels, gleich links daneben
        float close = editing ? portraitDash : 0;
        Matrix4x4 pose =
            seat
            * Matrix4x4.TRS(
                Vector3.Lerp(chest.GetColumn(3), new Vector3(cfg.cancelCloseX, 0, 0), close),
                Quaternion.Slerp(chest.rotation, Quaternion.identity, close),
                Vector3.one * cfg.cancelSize
            );
        BotPiece("cancelBase", pose);
        BotPiece("cancelCap", pose * Matrix4x4.Translate(new Vector3(0, 0, -cfg.cancelTravel * CancelPress)));
        if (!editing)
        {
            quitArea = new Rect();
            return;
        }
        bool asking = Time.unscaledTime < cancelUntil;
        if (quitHot || asking)
            DrawGlow(
                pose.MultiplyPoint3x4(new Vector3(0, 0, .4f)),
                3 * cfg.cancelSize,
                asking && flashes && !mild ? .6f + .25f * Sin(botClock * 8) : .6f,
                new Color(1, .25f, .18f)
            );
        quitArea = ScreenArea(pose, new Vector3(-1.32f, -.5f, 0), new Vector3(1.32f, .5f, .5f));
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
}
