using UnityEngine;
using UnityEngine.Rendering;

// Der Start der Expedition ist ein gelber Hebel: Konsole (leverBase) und Hebel (leverArm) aus Blender/hero_robot.py werden
// wie der Abbruchknopf in ein eigenes Bild gerendert, das der Figureneditor als Schaltfläche zeigt. Maus, Finger, Enter
// oder A ziehen ihn sichtbar nach unten, erst wenn er einrastet, beginnt der Start. Regler: Debug-Seite Robot Lever.
public sealed partial class Fernlicht
{
    const float LeverShape = 1.54f; // Breite zu Höhe des Bildes
    static readonly Vector3 LeverAxis = new Vector3(0, 0, -.1f); // Drehachse, wie LEVER_AT in Blender

    float leverPulled = -1; // Zeitpunkt des Zugs (s, ohne Pause), -1 = Hebel steht oben
    bool leverClicked; // eingerastet, der Start läuft
    bool leverHot; // Maus oder Controller zeigen auf ihn
    RenderTexture leverImage;
    CommandBuffer leverPass;
    Vector4 leverShown = new Vector4(-9, 0, 0, 0); // womit das Bild zuletzt entstand

    /// <summary>Weg des Hebels: 0 = oben, 1 = eingerastet. Er federt am Anschlag kurz nach.</summary>
    float LeverPart()
    {
        if (leverPulled < 0)
            return 0;
        float t = (Time.unscaledTime - leverPulled) / Max(.05f, cfg.leverTime);
        if (t < 1)
            return (mild ? 0 : -.05f * Sin(Sat(t * 4) * 3.1415927f)) + t * t * (1.6f - .6f * t); // erst ein kleiner Ruck nach oben
        float after = (t - 1) * cfg.leverTime;
        return mild ? 1 : 1 - .06f * Mathf.Exp(-after * 9) * Abs(Sin(after * 26));
    }

    /// <summary>Schaltfläche. Ein zweiter Druck ändert nichts mehr.</summary>
    void LeverButton(Rect area)
    {
        bool focus = Focused(area),
            hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        if (Event.current.type == EventType.Repaint)
        {
            leverHot = focus || Hovered(area);
            if (leverImage != null)
                GUI.DrawTexture(area, leverImage);
        }
        if (focus)
            DrawFocus(area);
        if (!hit || leverPulled >= 0 || launchTime >= 0)
            return;
        leverPulled = Time.unscaledTime;
        ShowTap(area);
        BotSound("leverPull", cfg.leverVolume);
    }

    /// <summary>Uhr des Zugs und Bild des Hebels, einmal je Bild aus TickCapsule.</summary>
    void TickLever()
    {
        if (leverPulled >= 0 && !leverClicked && Time.unscaledTime - leverPulled >= cfg.leverTime + cfg.leverHold)
        {
            leverClicked = true;
            LaunchCapsule();
        }
        PaintLever();
    }

    void PaintLever()
    {
        float part = LeverPart(),
            light = cfg.leverLight * (leverHot && leverPulled < 0 ? 1.15f + (flashes ? .06f * Sin(botClock * 6) : 0) : 1);
        var look = new Vector4(part, light, cfg.leverTilt, cfg.leverUp * 1000 + cfg.leverDown);
        if (leverImage != null && leverImage.IsCreated() && look == leverShown)
            return;
        if (!meshes.ContainsKey("leverBase") || !meshes.ContainsKey("leverArm"))
            return;
        leverShown = look;
        if (leverImage == null)
            leverImage = new RenderTexture(616, 400, 24) { antiAliasing = 4, hideFlags = HideFlags.DontSave };
        leverPass ??= new CommandBuffer { name = "Fernlicht • Starthebel" };
        Quaternion tilt = Quaternion.Euler(-cfg.leverTilt, 0, 0);
        const float half = .955f,
            high = half / LeverShape;
        leverPass.Clear();
        leverPass.SetRenderTarget(leverImage);
        leverPass.ClearRenderTarget(true, true, Color.clear);
        leverPass.SetViewProjectionMatrices(
            Matrix4x4.Translate(new Vector3(0, 0, -3)),
            Matrix4x4.Ortho(-half, half, -high, high, .1f, 10)
        );
        // Der Hebel steht schräg nach oben und kippt nach vorne herunter. Er ragt dabei zum Betrachter
        float up = Mathf.LerpUnclamped(cfg.leverUp, -cfg.leverDown, part);
        PaintedPiece(leverPass, "leverBase", Matrix4x4.Rotate(tilt), 1);
        PaintedPiece(
            leverPass,
            "leverArm",
            Matrix4x4.TRS(tilt * LeverAxis, tilt * Quaternion.Euler(90 - up, 0, 0), Vector3.one),
            light
        );
        RenderTexture before = RenderTexture.active;
        Graphics.ExecuteCommandBuffer(leverPass);
        RenderTexture.active = before;
    }
}
