using UnityEngine;

// Der Start der Expedition ist ein breiter Hebel mit Flugzeugsymbol oben auf der Brust des Kapselroboters, Sockel und
// Hebel aus Blender/hero_robot.py. Seine Fläche im Bild ist die Schaltfläche: Nach Maus, Finger, Enter oder A greift der
// Roboter mit der rechten Hand zu. Der Hebel klemmt, siehe Fernlicht.LeverStruggle.cs, erst danach beginnt der Start. Aus
// der Nahaufnahme steckt er zuerst das Teleskop zurück. Regler: Debug-Seite Robot Lever.
public sealed partial class Fernlicht
{
    const float NotPulled = -1000, // Hebel steht oben
        LeverAxisOut = .12f, // Drehachse vor der Brust
        LeverGrip = .3f, // Griffmitte über der Drehachse
        LeverWide = .36f, // halbe Breite des Sockels
        LeverFoot = .11f; // halbe Höhe des Sockels

    float leverPulled = NotPulled; // Zeitpunkt des Zugs (s, ohne Pause)
    bool leverClicked; // eingerastet, der Start läuft
    bool leverByHand; // der Roboter zieht selbst, nicht bei einem Start aus einer Prüfung
    bool leverWanted; // gedrückt, der Roboter läuft noch aus der Nahaufnahme zurück
    bool leverHot; // Maus oder Controller zeigen auf ihn
    Rect leverArea; // Fläche des Hebels im Bild, aus dem letzten gezeichneten Bild

    /// <summary>Schaltfläche über dem gezeichneten Hebel. Ein zweiter Druck ändert nichts mehr.</summary>
    void LeverButton()
    {
        Rect area = leverArea;
        if (area.width <= 0)
            return;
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
            string label = Txt("look.start");
            if (!Blank(label))
            {
                // Eigene Platte, sonst verschwände die Schrift vor dem gelben Rumpf
                var sign = new Rect(area.center.x - 46 * uiScale, area.yMax, 92 * uiScale, 28 * uiScale);
                DrawPlate(sign, leverHot ? platePrimary : plateButton);
                Write(
                    sign,
                    label,
                    18,
                    leverHot ? theme.ink : Cream,
                    TextAnchor.MiddleCenter,
                    true
                );
            }
        }
        if (focus)
            DrawFocus(area);
        if (!hit || leverPulled > NotPulled || leverWanted || launchTime >= 0)
            return;
        ShowTap(area);
        if (portrait || scopeClock > 0)
        {
            portrait = false;
            leverWanted = true;
        }
        else
            PullLever();
    }

    /// <summary>Sitz des Sockels auf der Brust, in Roboterkoordinaten.</summary>
    Matrix4x4 LeverSeat =>
        Matrix4x4.TRS(
            new Vector3(cfg.leverX, cfg.leverY * BotStretch, cfg.leverZ),
            Quaternion.Euler(cfg.leverLean, cfg.leverTurn, 0),
            Vector3.one * cfg.chestSize
        );

    /// <summary>Drehachse des Hebels im Sockel.</summary>
    static Matrix4x4 LeverHinge(float angle) => Matrix4x4.TRS(new Vector3(0, 0, LeverAxisOut), Quaternion.Euler(angle, 0, 0), Vector3.one);

    float LeverAngle => Mathf.LerpUnclamped(cfg.chestRest, cfg.chestDown, LeverPart());

    /// <summary>Sockel und Hebel auf der Brust. Im Editor entsteht dabei auch die Schaltfläche.</summary>
    void DrawChestLever(Matrix4x4 root)
    {
        bool editing = characterEditorOpen && launchTime < 0;
        Matrix4x4 seat = root * LeverSeat;
        if (editing && portraitDash > .001f)
        {
            // Nahaufnahme: die Brust ist nicht im Bild, der Hebel gleitet an den rechten Rand
            Vector3 spot = viewCamera.ViewportToWorldPoint(new Vector3(cfg.chestCloseX, cfg.chestCloseY, CloseDepth));
            seat = Matrix4x4.TRS(
                Vector3.Lerp(seat.GetColumn(3), spot, portraitDash),
                seat.rotation,
                Vector3.one * Lerp(cfg.chestSize, cfg.chestSize * cfg.chestCloseSize * (CloseDepth / 1.6f), portraitDash)
            );
        }
        BotPiece("chestLeverBase", seat);
        DrawChestQuit(seat, editing);
        Matrix4x4 arm = seat * LeverHinge(LeverAngle);
        if (characterEditorOpen)
            arm = Matrix4x4.Translate(root.MultiplyVector(LeverShake())) * arm;
        BotPiece("chestLeverArm", arm);
        if (!editing)
        {
            leverArea = new Rect();
            return;
        }
        // Der Griff glimmt, damit er als Start auffällt, unter Maus oder Controller heller
        float pulse = flashes && !mild ? .5f + .5f * Sin(botClock * 3.2f) : .5f;
        DrawGlow(
            arm.MultiplyPoint3x4(new Vector3(0, LeverGrip, 0)),
            .5f * cfg.chestSize,
            cfg.leverLight * (leverHot ? .8f : .22f + .2f * pulse),
            new Color(1, .72f, .2f)
        );
        // Fläche um Sockel und Hebel in seiner Ruhestellung
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = -low;
        void Take(Matrix4x4 pose, float a, float b)
        {
            Vector3 v = viewCamera.WorldToViewportPoint(pose.MultiplyPoint3x4(new Vector3(a, b, 0)));
            var at = new Vector2(v.x * ScreenW, (1 - v.y) * ScreenH);
            low = Vector2.Min(low, at);
            high = Vector2.Max(high, at);
        }
        Matrix4x4 rest = seat * LeverHinge(cfg.chestRest);
        for (int i = -1; i <= 1; i += 2)
        {
            Take(seat, LeverWide * i, -LeverFoot);
            Take(rest, LeverWide * i, LeverGrip + .1f);
        }
        leverArea = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }
}
