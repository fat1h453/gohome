using UnityEngine;

// "Quit Game": Die Figur zieht ihr Rückengerät wieder an (die Fahrt des Pausemenüs läuft rückwärts), dreht sich zur
// Kamera, legt sich hin und schläft ein. Dann wird das Bild dunkel, und das Spiel endet. Der nächste Programmstart lädt
// den letzten Spielstand vom Terminal, siehe Awake.
//
// Die Spieluhr steht dabei wie in jeder Pause, die Figur läuft mit rideClock. Jede Taste kürzt ab.
// In der Luft, am Seil, im Wasser, im Iglu und auf dem Todesbildschirm kann sie sich nicht hinlegen, dort endet das Spiel
// sofort. Regler: Debug-Seite Menus.
public sealed partial class Fernlicht
{
    bool quitting; // "Quit Game" ist gewählt, Eingaben gelten nicht mehr
    bool quitSent; // das Programm ist schon beendet worden
    float farewell = -1; // Sekunden seit dem angezogenen Rucksack, -1 = noch nicht so weit

    /// <summary>Die Figur legt sich gerade hin oder schläft.</summary>
    bool GoingToSleep => farewell >= 0;

    /// <summary>Abschnitt des Hinlegens als weicher Verlauf von 0 bis 1.</summary>
    float SleepPart(float from, float to) =>
        farewell < 0 ? 0 : Curve(Sat((farewell / Max(.05f, cfg.quitLieTime) - from) / (to - from)));

    float FarewellLength => cfg.quitLieTime + cfg.quitSleepTime + cfg.quitFadeTime;

    /// <summary>Speichert die Einstellungen und beendet das Spiel, wenn möglich mit dem Schlafenlegen.</summary>
    void QuitGame()
    {
        if (quitting)
            return;
        SaveMix();
        if (!CanLieDown())
        {
            QuitNow();
            return;
        }
        quitting = true;
        if (rideActive)
        {
            rideWay = -1;
            Sound("menuClose", .5f);
        }
        else
            BeginSleep();
    }

    bool CanLieDown() =>
        cfg.quitSleep > .5f
        && state == StatePaused
        && resumeState == StatePlaying
        && grounded
        && grapple <= 0
        && !Visiting
        && !Flinging
        && dragonAct != DragonGrabs
        && dragonAct != DragonCarries
        && y > -.9f;

    /// <summary>Der Rucksack sitzt wieder. Die Uhr der Figur läuft ohne Sprung weiter.</summary>
    void BeginSleep()
    {
        if (!rideActive)
            rideClock = bodyClock;
        rideActive = false;
        rideWay = 0;
        menuRide = 0;
        farewell = 0;
    }

    /// <summary>Treibt den Abschied in echter Zeit voran, einmal je Bild.</summary>
    void TickFarewell(float dt)
    {
        if (!GoingToSleep)
            return;
        dt = Min(dt, .05f) * cfg.quitPace;
        float before = farewell,
            snoring = cfg.quitLieTime + .3f;
        farewell += dt;
        rideClock += dt;
        if (before < snoring && farewell >= snoring && cfg.quitSleepTime > .5f)
            Sound("snore", .6f * cfg.quitVolume);
        float dark = FarewellLength - cfg.quitFadeTime;
        if (farewell > .5f && farewell < dark && (Input.anyKeyDown || Down(PadA) || Down(PadB)))
            farewell = dark;
        if (farewell >= FarewellLength)
            QuitNow();
    }

    void QuitNow()
    {
        if (quitSent)
            return;
        quitSent = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Blickrichtung: dreht sich zuerst zur Kamera um.</summary>
    float FarewellFace() => dir + Delta(yaw + 2.7f - dir) * SleepPart(0, .3f);

    /// <summary>Haltung: in die Hocke, auf die Seite, Knie angezogen, Hände unter der Wange. Letzte Schicht in PoseBody.</summary>
    void PoseSleep()
    {
        float down = SleepPart(.18f, .5f),
            over = SleepPart(.42f, .85f);
        if (down <= 0)
            return;
        float breath = Sin(rideClock * 1.5f) * over;
        hipHeight.Aim(Lerp(.46f, .6f, over), down);
        hipFront.Aim(-.1f, down);
        hipSide.Aim(0, down);
        torsoLean.Aim(Lerp(.62f, .3f, over) + .02f * breath, down);
        torsoRoll.Aim(0, down);
        torsoTwist.Aim(0, down);
        headNod.Aim(Lerp(.1f, .32f, over), down);
        headTurn.Aim(0, down);
        headTilt.Aim(.1f * over, down);
        // Erst stützt sich die rechte Hand am Boden ab, dann schieben sich beide unter die Wange
        ReachLocal(
            1,
            Vector3.Lerp(new Vector3(.42f, -.1f, .3f), new Vector3(.16f, .66f, .27f), over),
            down
        );
        ReachLocal(
            -1,
            Vector3.Lerp(new Vector3(-.2f, .1f, .35f), new Vector3(.05f, .6f, .33f), over),
            down
        );
    }

    /// <summary>
    /// Kippt die ganze Figur auf ihre rechte Seite. Sie folgt der Neigung des Bodens und bleibt mit der Körpermitte
    /// dort, wo sie stand. Gilt wie die Drehung der Sprungstiefel für alles, was mit Root gezeichnet wird.
    /// </summary>
    void LayFigure(float a, float h, float c)
    {
        float over = SleepPart(.42f, .85f);
        if (over <= 0)
            return;
        const float half = .55f, // halbe Körperlänge in dieser Haltung
            thick = .2f; // halbe Breite des Körpers
        Vector3 ahead = new Vector3(Sin(bodyFace), 0, Cos(bodyFace)),
            right = new Vector3(ahead.z, 0, -ahead.x),
            foot = new Vector3(a, h, c);
        bool flat = h > H(a, c) + .12f; // auf einem Felsen oder einer Plattform
        float head = flat ? h : H(a + right.x * half, c + right.z * half),
            feet = flat ? h : H(a - right.x * half, c - right.z * half),
            slope = Mathf.Clamp(Atan2(head - feet, 2 * half), -.5f, .5f);
        Matrix4x4 lay =
            Matrix4x4.Translate(
                foot
                    - right * (half * over)
                    + Vector3.up * ((thick + Mathf.Clamp(feet - h, -.4f, .4f)) * over)
            )
            * Matrix4x4.Rotate(Quaternion.AngleAxis(-(90 - slope * Mathf.Rad2Deg) * over, ahead))
            * Matrix4x4.Translate(-foot);
        figureTurn = figureMoved ? lay * figureTurn : lay;
        figureMoved = true;
    }

    /// <summary>Die Kamera senkt sich vor die liegende Figur. Mit "Reduce camera motion" bleibt sie stehen.</summary>
    void FarewellCamera()
    {
        float q = mild ? 0 : SleepPart(.1f, 1);
        if (q <= 0)
            return;
        float near = Mathf.Clamp(Dist(cx - x, cz - z), 1.5f, 2.5f),
            a = x - Sin(yaw) * near,
            c = z - Cos(yaw) * near;
        cx = Lerp(cx, a, q);
        cz = Lerp(cz, c, q);
        cy = Lerp(cy, Max(y + 1.25f, H(a, c) + .5f), q);
        fov = Lerp(fov, 46, q);
        float way = Dist(x - cx, z - cz);
        ang += Delta(Atan2(x - cx, z - cz) - ang) * q;
        pan = Lerp(pan, Atan2(cy - y - .3f, way), q);
        roll *= 1 - q;
    }

    /// <summary>Drei Z steigen über dem Kopf auf, sobald die Figur schläft.</summary>
    void DrawSleepLetters()
    {
        float shown = Sat((farewell - cfg.quitLieTime) * 2);
        if (!GoingToSleep || shown <= 0)
            return;
        Vector3 head = torsoMatrix.MultiplyPoint3x4(new Vector3(0, .8f, .1f));
        float toward = Atan2(head.x - cx, head.z - cz);
        for (int i = 0; i < 3; i++)
        {
            float rise = Loop(rideClock * .3f + i * .333f, 1),
                big = (.09f + .12f * rise) * Sat(rise * 5) * Sat((1 - rise) * 4) * shown;
            Put(
                "kitSleepZ",
                head.x + .16f * Sin(rise * 5 + i),
                head.y + .22f + .85f * rise,
                head.z,
                toward,
                0,
                .25f * Sin(rise * 6),
                big,
                big,
                big,
                false
            );
        }
    }

    /// <summary>Blendet am Ende nach Schwarz ab.</summary>
    void DrawFarewell()
    {
        float dark = Curve(
            Sat((farewell - FarewellLength + cfg.quitFadeTime) / Max(.01f, cfg.quitFadeTime * .85f))
        );
        if (dark > 0)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
    }
}
