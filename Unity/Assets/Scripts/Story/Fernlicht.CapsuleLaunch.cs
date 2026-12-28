using UnityEngine;

// Start aus dem Figureneditor: Der Kapselroboter schließt seinen Bauch, wählt am Unterarm das Flugzeug, steigt auf und
// fliegt davon. Danach beginnt die Absturzsequenz. Jede Taste überspringt den Ablauf. Gezeichnet in
// Rendering/Fernlicht.CapsuleBot.cs, Regler: Debug-Seite Capsule Robot.
public sealed partial class Fernlicht
{
    // Zeitmarken in Sekunden bei Tempo 1
    const float BotSealed = 1.2f, // Bauch zu
        BotArmUp = 1.9f, // Unterarm mit Terminal ist oben
        BotCalled = 3, // letzter Druck auf den Knopf
        BotShipCome = 3.2f, // Flugzeug taucht auf
        BotDocked = 5.2f, // Roboter steht auf dem Flugzeug
        BotLeave = 5.5f,
        BotGone = 6.8f; // Bild ist dunkel, der Absturz beginnt
    const float BotShipYaw = -.75f; // Flugrichtung
    static readonly float[] BotTaps = { 2.15f, 2.55f, BotCalled };

    float launchTime = -1; // Ablaufzeit des Starts, -1 = der Editor ist zu bedienen
    float botClock; // läuft im Editor und beim Start
    bool launchVeil; // die Absturzsequenz blendet aus dem Dunkel auf

    bool Launching => characterEditorOpen && launchTime >= 0;

    /// <summary>Schaltfläche "Start": Der Roboter übernimmt.</summary>
    void LaunchCapsule()
    {
        if (launchTime >= 0)
            return;
        launchTime = 0;
        portrait = turning = false;
        Lock(true);
        Sound("botDoor", cfg.botVolume);
    }

    /// <summary>Uhr des Roboters, Geräusche des Starts und Überspringen, einmal je Bild.</summary>
    void TickCapsule(float dt)
    {
        if (!characterEditorOpen)
            return;
        botClock += Min(dt, .05f);
        if (launchTime < 0)
            return;
        float before = launchTime;
        launchTime += Min(dt, .05f) * cfg.botPace;
        bool Passed(float mark) => before < mark && launchTime >= mark;
        if (Passed(BotSealed))
            Sound("botServo", .8f * cfg.botVolume);
        foreach (float tap in BotTaps)
            if (Passed(tap))
                Sound("botKey", cfg.botVolume);
        if (Passed(BotCalled + .1f))
            Sound("botCall", cfg.botVolume);
        if (Passed(BotShipCome + .3f))
            Sound("jet", .6f * cfg.botVolume);
        if (Passed(BotDocked))
            Sound("magnetClang", .6f * cfg.botVolume);
        bool pressed =
            Input.anyKeyDown || Down(PadA) || Down(PadB) || Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
        if (launchTime >= BotGone || launchTime > .5f && pressed)
        {
            launchVeil = true;
            BeginFromCharacterEditor();
        }
    }

    /// <summary>Weicher Übergang von 0 nach 1 zwischen zwei Zeitmarken des Starts.</summary>
    float LaunchPart(float from, float to) => Smooth01(Sat((launchTime - from) / (to - from)));

    /// <summary>Bild des Figureneditors: Roboter im All, die Figur steht in seinem Bauch.</summary>
    void DrawCapsuleEditor(float aspect)
    {
        Illuminate();
        // Auf schmalen Bildschirmen weiter weg, damit neben dem Fenster beide Arme Platz haben
        float far = cfg.botView * Max(1, 1.6f / Max(.5f, aspect)),
            d = portrait ? 1.44f : far,
            focus = portrait ? 1.66f : cfg.botFocus,
            side = (portrait ? .145f : .122f) * aspect * d,
            bob = portrait || mild ? 0 : cfg.botHover * Sin(botClock * .9f);
        var home = new Vector3(side, bob, 0);
        Matrix4x4 root = Matrix4x4.TRS(home, Rotation(3.141593f, 0, 0), Vector3.one);
        BotPose pose = BotIdle();
        Matrix4x4 ship = Matrix4x4.identity;
        if (launchTime >= 0)
            LaunchPose(home, ref root, ref pose, out ship);
        if (cfg.botLight > 0)
        {
            // Kabinenlicht, sonst läge die Figur im Schatten des Rumpfs
            OfferLight(side, 1.9f, -.75f, cfg.botLight, -2);
        }

        LaunchCamera(home, focus, d, ship);
        View(cx, cy, cz, ang, pan, 0, fov);
        Obj("sky", cx, cy, cz, 0, 1);
        UpdateScreenEffects(aspect);
        Vector3 key = DrawCapsuleBot(root, pose);
        if (launchTime < BotSealed)
        {
            float turn = launchTime < 0 ? turnAngle : Mathf.LerpAngle(turnAngle * Mathf.Rad2Deg, 0, LaunchPart(0, .5f)) * Mathf.Deg2Rad;
            Person(side, bob + .02f, 0, 3.14159f + turn, previewWinter ? 1 : 0, false);
        }
        if (launchTime >= 0)
            DrawLaunchEffects(root, pose, key, ship);
    }

    /// <summary>Haltung und Ort von Roboter und Flugzeug zum Zeitpunkt launchTime.</summary>
    void LaunchPose(Vector3 home, ref Matrix4x4 root, ref BotPose p, out Matrix4x4 ship)
    {
        float t = launchTime,
            raise = LaunchPart(BotSealed, BotArmUp) * (1 - LaunchPart(BotCalled + .15f, BotCalled + .8f)),
            tap = LaunchPart(BotSealed + .3f, BotTaps[0] - .05f) * (1 - LaunchPart(BotCalled + .1f, BotCalled + .5f)),
            turn = LaunchPart(4, 5);
        p.door = 1 - LaunchPart(.12f, BotSealed - .05f);
        p.blink *= 1 - Sat(t * 2);
        p.leg *= 1 - LaunchPart(4.6f, BotDocked);
        p.left = Vector3.Lerp(p.left, new Vector3(-.72f, 1.42f, 1.5f), raise);
        p.leftUp = raise;
        p.press = 0;
        foreach (float mark in BotTaps)
            p.press = Max(p.press, Sat(1 - Abs(t - mark - .04f) * 9));
        p.right = Vector3.Lerp(p.right, new Vector3(.42f, 1.5f, 1.34f), tap);
        if (tap > .55f)
        {
            // Der Finger wartet knapp über dem Knopf und taucht bei jedem Druck hinunter
            Vector3 over = new Vector3(-.95f, 2.12f - .14f * p.press, 1.12f);
            p.tap = Vector3.Lerp(p.right + new Vector3(-.6f, .25f, .1f), over, Sat((tap - .55f) / .4f));
        }
        p.headTurn = Lerp(p.headTurn, -.42f, raise);
        p.headTilt = Lerp(p.headTilt, .34f, raise);
        // Wenn das Flugzeug kommt, breitet er die Arme aus und dreht sich in Flugrichtung
        float balance = turn * (1 - .5f * LaunchPart(BotDocked, BotLeave));
        p.left += new Vector3(-.12f, .75f, .1f) * balance;
        p.right += new Vector3(.12f, .75f, .1f) * balance;

        Quaternion course = Rotation(BotShipYaw, 0, 0);
        float come = 1 - Mathf.Pow(1 - Sat((t - BotShipCome) / (BotDocked - BotShipCome)), 2.2f),
            rest = 1 - come,
            gone = Max(0, t - BotLeave);
        Vector3 dock = new Vector3(home.x, 0, home.z) - Vector3.up * BotSole - course * BotDock,
            flown = course * new Vector3(0, 1.6f * gone * gone, 17 * gone * gone);
        ship = Matrix4x4.TRS(
            dock + course * new Vector3(6 * rest, -5 * rest, -62 * rest) + flown,
            course * Rotation(0, -.16f * Sat(gone * 1.5f) - .1f * rest, mild ? 0 : -.5f * rest),
            Vector3.one
        );
        Quaternion face = Rotation(3.141593f + (BotShipYaw + 3.141593f) * turn, 0, 0);
        if (t >= BotDocked)
            root = BotOnShip(ship);
        else
            root = Matrix4x4.TRS(
                Vector3.Lerp(home, new Vector3(home.x, 0, home.z), turn) + Vector3.up * (.7f * Sin(turn * 3.141593f)),
                face,
                Vector3.one
            );
    }

    /// <summary>Kamera des Editors, beim Start schwenkt sie zum Unterarm und schaut dem Flugzeug nach.</summary>
    void LaunchCamera(Vector3 home, float focus, float d, Matrix4x4 ship)
    {
        fov = 38;
        cx = cz = 0;
        cy = focus;
        cz = -d;
        ang = pan = 0;
        if (launchTime < 0)
            return;
        float move = LaunchPart(.1f, 1.5f),
            wide = LaunchPart(BotCalled, BotDocked - .6f),
            follow = LaunchPart(BotLeave, BotGone);
        const float around = -.55f;
        float reach = Lerp(7.2f, 11.5f, wide);
        Vector3 middle = home + Vector3.up * Lerp(1.6f, .4f, wide),
            eye = middle + new Vector3(Sin(around) * reach, Lerp(1.1f, 2.6f, wide), -Cos(around) * reach),
            look = Vector3.Lerp(middle, ship.GetColumn(3), .75f * follow);
        eye = Vector3.Lerp(new Vector3(0, focus, -d), eye, move);
        look = Vector3.Lerp(new Vector3(0, focus, 0), look, move);
        cx = eye.x;
        cy = eye.y;
        cz = eye.z;
        LookAt(look.x, look.y, look.z);
        fov = Lerp(38, 44, wide);
    }

    /// <summary>Terminal am Unterarm, Funkwellen und Flugzeug.</summary>
    void DrawLaunchEffects(Matrix4x4 root, BotPose pose, Vector3 key, Matrix4x4 ship)
    {
        float open = LaunchPart(BotArmUp - .15f, BotArmUp + .15f) * (1 - LaunchPart(BotCalled + .15f, BotCalled + .4f)),
            flash = pose.press * (flashes ? 1 : .35f);
        if (open > .01f)
        {
            DrawGlow(key, 1.1f + .5f * flash, open * (.4f + .6f * flash), new Color(.18f, 1, .08f));
            // Die Anzeige steht über dem Knopf und zeigt das kleine Flugzeug
            Quaternion facing = viewCamera.transform.rotation;
            Vector3 at = key + Vector3.up * (.95f * cfg.botScreen);
            DrawHolo(
                HoloScreen,
                holoScreen,
                Matrix4x4.TRS(at, facing, new Vector3(1, open, 1) * (.62f * cfg.botScreen)),
                .9f * open,
                HoloGreen
            );
            BeginBright();
            Vector3 icon = at + facing * new Vector3(0, 0, -.12f);
            Matrix4x4 model = Matrix4x4.TRS(
                icon,
                Rotation(botClock * 1.6f, .35f, 0),
                Vector3.one * (.075f * open * cfg.botScreen)
            );
            BotPiece("plane", model);
            EndBright();
        }
        float call = launchTime - BotCalled;
        if (call > 0 && call < 1.6f)
        {
            Vector3 tip = BotAntenna(root, pose);
            for (int i = 0; i < 3; i++)
            {
                float k = Sat(call * 1.3f - i * .3f);
                if (k > 0 && k < 1)
                    DrawGlow(tip, .4f + 3.2f * k, .5f * (1 - k), new Color(.4f, 1, .9f));
            }
        }
        if (launchTime < BotShipCome)
            return;
        BotPiece("plane", ship);
        float thrust = launchTime < BotLeave ? .5f : 1 + 1.4f * Sat(launchTime - BotLeave);
        foreach (Vector3 nozzle in botNozzles)
        {
            Vector3 at = ship.MultiplyPoint3x4(nozzle);
            DrawGlow(at, 2.2f * thrust, .8f, new Color(1, .55f, .15f));
            DrawGlow(at, thrust, .9f, new Color(.7f, .95f, 1));
        }
    }

    // Düsen des Flugzeugs: zwei Triebwerke und das Heck
    static readonly Vector3[] botNozzles =
    {
        new Vector3(-3.25f, .35f, -2.35f),
        new Vector3(3.25f, .35f, -2.35f),
        new Vector3(0, .35f, -6),
    };

    /// <summary>Hinweis zum Überspringen und Abblende am Ende des Starts.</summary>
    void DrawLaunchOverlay()
    {
        float dark = LaunchPart(BotGone - .55f, BotGone - .05f);
        string hint = Txt("launch.skip");
        if (!Blank(hint) && launchTime > .6f)
        {
            Color tone = Cream;
            tone.a = .75f * Sat((launchTime - .6f) * 2) * (1 - dark);
            Write(Place(700, 40, 1, new Vector2(.5f, .96f)), hint, 19, tone, TextAnchor.MiddleCenter);
        }
        if (dark > .004f)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
    }

    /// <summary>Die Absturzsequenz beginnt nach dem Start im Dunkeln.</summary>
    void DrawCrashVeil()
    {
        if (!launchVeil || state != StateCrash)
            return;
        float dark = 1 - Curve(Sat(sceneTime / .5f));
        if (dark > .004f)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
    }
}
