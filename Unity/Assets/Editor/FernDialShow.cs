using UnityEngine;

/// <summary>Bild des Saugnapf-Reglers mit Hand (KI-Plan 04). Aufruf über -executeMethod FernHolo.Knob.</summary>
public static partial class FernHolo
{
    public static void Knob() =>
        Play(() =>
        {
            Set("uiFlatTest", true);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(6, -14, .6f);
            for (float turn = .6f; turn < 6.8f && !(bool)Call("RoomForDevice"); turn += .3f)
            {
                Set("yaw", turn);
                Set("dir", turn);
            }
            Flush();
            Set("escapePage", 0);
            Call("Toggle");
            for (int i = 0; i < 60; i++)
            {
                Call("TickMenuRide", tick);
                Flush();
            }
            MenuFrame(null, 10);
            Press(700, 210);
            MenuFrame(null, 10);
            for (int i = 0; i < 4; i++)
            {
                Set("dialPending", 2);
                MenuFrame("regler_dreh" + i, 6);
            }
            Expect((float)Get("dialStick") >= 1, "04 der Saugnapf haftet");
            Call("Toggle");
            Set("uiFlatTest", false);
        });
}

/// <summary>Butter-Gimmick (KI-Plan 05): ab 120 Bildern, nicht darunter. Aufruf über -executeMethod FernHolo.Butter.</summary>
public static partial class FernHolo
{
    public static void Butter() =>
        Play(() =>
        {
            Set("uiFlatTest", true);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(6, -14, .6f);
            for (float turn = .6f; turn < 6.8f && !(bool)Call("RoomForDevice"); turn += .3f)
            {
                Set("yaw", turn);
                Set("dir", turn);
            }
            Flush();
            Set("escapePage", 4);
            Call("Toggle");
            for (int i = 0; i < 60; i++)
            {
                Call("TickMenuRide", tick);
                Flush();
            }
            Set("frameLimit", 30);
            Call("StepLimit", 1);
            Expect((int)Get("frameLimit") >= 120 || (float)Get("butterClock") < 0, "05 unter 120 kein Gimmick");
            for (int i = 0; i < 8 && (int)Get("frameLimit") < 120; i++)
                Call("StepLimit", 1);
            Expect((float)Get("butterClock") >= 0, "05 ab " + Get("frameLimit") + " Bildern läuft es");
            MenuFrame();
            Call("PlayButter");
            for (int i = 1; i <= 120; i++)
            {
                Call("TickMenuRide", 1f / 60);
                if (i <= 93)
                    Render($"butter{i:000}", true);
            }
            Expect((float)Get("butterClock") < 0, "34 Gimmick nach zwei Sekunden beendet");
            Call("Toggle");
            Set("uiFlatTest", false);
        });
}
