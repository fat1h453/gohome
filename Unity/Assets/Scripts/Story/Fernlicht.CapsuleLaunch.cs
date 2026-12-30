using UnityEngine;

// Start aus dem Figureneditor: Der Kapselroboter schließt seinen Bauch, wählt am Unterarm das Flugzeug, salutiert,
// springt per Rückwärtssalto bäuchlings auf das Dach und fliegt als zusätzliches Triebwerk mit. Danach beginnt die Absturzsequenz. Jede Taste überspringt den Ablauf. Gezeichnet in
// Rendering/Fernlicht.CapsuleBot.cs, Regler: Debug-Seite Robot Launch.
public sealed partial class Fernlicht
{
    // Zeitmarken in Sekunden bei Tempo 1
    const float BotSealed = 1.2f, // Bauch zu
        BotArmUp = 1.9f, // Unterarm mit Terminal ist oben
        BotCalled = 3, // letzter Druck auf den Knopf
        BotSalutes = 3.55f; // nach dem Ruf hebt er die Hand zum Gruß
    float BotSaluted => BotSalutes + cfg.botSaluteTime; // Hand ist wieder unten
    float BotShipCome => BotSaluted + .1f; // Flugzeug taucht auf
    float BotDocked => BotShipCome + 2; // Roboter liegt auf dem Dach
    float BotJump => BotDocked - Mathf.Clamp(cfg.botFlipTime, .8f, 2); // Absprung zum Salto
    float BotLeave => BotDocked + .35f;
    float BotGone => BotLeave + 1.3f; // Bild ist dunkel, der Absturz beginnt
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
        leverClicked = true;
        if (leverPulled < 0)
            leverPulled = Time.unscaledTime - 9; // ohne Hebel gestartet, etwa aus einer Prüfung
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
        TickBotService(dt);
        TickBarber(Min(dt, .05f));
        TickPaintTurn(Min(dt, .05f));
        TickSpraySound();
        TickCancelModel();
        TickLever();
        TickLookPictures();
        UpdatePortraitDash(Min(dt, .05f));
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
        if (cfg.botSaluteTime > .2f && Passed(BotSalutes + .12f))
            BotSound("botSalute", cfg.botSaluteGain);
        if (Passed(BotLeave))
            Sound("jet", .5f * cfg.botVolume * Min(1.5f, cfg.botLieThrust)); // seine eigenen Düsen
        if (Passed(BotShipCome + .3f))
            Sound("jet", .6f * cfg.botVolume);
        if (Passed(BotJump))
            Sound("botServo", .8f * cfg.botVolume);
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

    float botRun; // 0 bis 1: der Roboter läuft gerade zur Nahaufnahme oder zurück

    /// <summary>
    /// Fahrt zur Nahaufnahme und zurück im Simulationsschritt, damit sie unabhängig vom Zeichnen läuft. Der Roboter
    /// fährt zur Kamera (Porträt) bzw. von ihr weg (Ganzkörper) und läuft dabei.
    /// </summary>
    void UpdatePortraitDash(float dt)
    {
        float goal = portrait ? 1 : 0;
        // Reduzierte Bewegung: sofort umschalten
        portraitDash = mild ? goal : Lerp(portraitDash, goal, Ease(cfg.portraitDash, dt));
        float moving = mild || Abs(goal - portraitDash) < .01f ? 0 : 1;
        botRun = Lerp(botRun, moving, Ease(8, dt));
        // Beim Loslaufen richtet er sich wieder gerade aus, falls die Figur vorher gedreht wurde
        if (moving > 0 && !turning)
        {
            paintTurning = 0;
            turnAngle = Mathf.Repeat(
                Mathf.LerpAngle(turnAngle * Mathf.Rad2Deg, 0, Ease(cfg.botRunStraighten, dt)) * Mathf.Deg2Rad,
                2 * Mathf.PI
            );
        }
    }

    /// <summary>Bild des Figureneditors: Roboter im All, die Figur steht in seinem Bauch.</summary>
    void DrawCapsuleEditor(float aspect)
    {
        Illuminate();
        // Auf schmalen Bildschirmen weiter weg, damit neben dem Fenster beide Arme Platz haben
        // Ein großes Fenster schiebt den Roboter nach rechts und macht ihn kleiner, Zahnrad und Knopf bleiben sichtbar
        // Die Kamera bleibt immer in der Ganzkörper-Einstellung. Porträt: Roboter und Figur fahren nach vorne
        // zur Kamera, bis sie den Abstand der Nahaufnahme haben (portraitDash 0 bis 1).
        float room = Mathf.Clamp((.98f - editorEdge) / .55f, .45f, 1),
            far = cfg.botView * Max(1, 1.6f / Max(.5f, aspect)) / room,
            dash = portraitDash,
            d = Lerp(far, 1.62f, dash),
            focus = Lerp(cfg.botFocus, 1.66f, dash),
            side = .344f * (1 - Lerp(.645f, .674f, dash) * room) * aspect * d, // .344 = halber Öffnungswinkel
            dashZ = -(far - 1.62f) * dash,
            bob = (portrait || mild ? 0 : cfg.botHover * Sin(botClock * .9f)) + botRun * cfg.botRunBob * Abs(Sin(botClock * cfg.botRunPace));
        var home = new Vector3(side, bob, dashZ);
        Matrix4x4 root = BotJolt(home) * Matrix4x4.TRS(home, Rotation(3.141593f, 0, 0), Vector3.one);
        BotPose pose = BotIdle();
        // Während der Fahrt läuft der Roboter: Beine, Arme und Kopf schwingen, der Rumpf wiegt mit
        WalkPose(ref pose);
        root *= Matrix4x4.Rotate(Quaternion.Euler(0, 0, cfg.botRunSway * botRun * Sin(botClock * cfg.botRunPace)));
        Matrix4x4 ship = Matrix4x4.identity;
        if (launchTime >= 0)
            LaunchPose(home, ref root, ref pose, out ship);
        if (cfg.botLight > 0)
        {
            // Kabinenlicht, sonst läge die Figur im Schatten des Rumpfs
            OfferLight(side, 1.9f + BotRise, dashZ - .75f, cfg.botLight, -2); // fährt mit Roboter und Figur mit
        }

        LaunchCamera(home, focus, far, ship);
        View(cx, cy, cz, ang, pan, 0, fov);
        Obj("sky", cx, cy, cz, 0, 1);
        if (!BeyondCastle)
            DrawHeaven();
        UpdateScreenEffects(aspect);
        Vector3 key = DrawCapsuleBot(root, pose);
        if (launchTime < BotSealed)
        {
            float turn = launchTime < 0 ? turnAngle : Mathf.LerpAngle(turnAngle * Mathf.Rad2Deg, 0, LaunchPart(0, .5f)) * Mathf.Deg2Rad;
            dress = FreshDress();
            Person(side, bob + .02f, dashZ, 3.14159f + turn, previewWinter ? 1 : 0, false);
            dress = null;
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
            turn = LaunchPart(BotJump, BotDocked);
        // Rückwärtssalto im Flug, bei reduzierter Bewegung nur der normale Sprung
        float flips = mild ? 0 : Mathf.RoundToInt(cfg.botFlips),
            flip = Smooth01(Sat((turn - .08f) / .84f)),
            tuck = flips > 0 ? cfg.botFlipTuck * Sin(flip * 3.141593f) : 0;
        p.door = 1 - LaunchPart(.12f, BotSealed - .05f);
        p.blink *= 1 - Sat(t * 2);
        p.leg *= 1 - LaunchPart(BotDocked - .6f, BotDocked);
        p.left = Vector3.Lerp(p.left, new Vector3(-.72f, 1.42f + BotRise, 1.5f), raise);
        p.leftUp = raise;
        p.press = 0;
        foreach (float mark in BotTaps)
            p.press = Max(p.press, Sat(1 - Abs(t - mark - .04f) * 9));
        p.right = Vector3.Lerp(p.right, new Vector3(.42f, 1.5f + BotRise, 1.34f), tap);
        if (tap > .55f)
        {
            // Der Finger wartet knapp über dem Knopf und taucht bei jedem Druck hinunter
            Vector3 over = new Vector3(-.95f, 2.12f + BotRise - .14f * p.press, 1.12f);
            p.tap = Vector3.Lerp(p.right + new Vector3(-.6f, .25f, .1f), over, Sat((tap - .55f) / .4f));
        }
        p.headTurn = Lerp(p.headTurn, -.42f, raise);
        p.headTilt = Lerp(p.headTilt, .34f, raise);
        // Militärischer Gruß: flache Hand an die Kante des Bildschirms, Kopf und Beine still
        float salute = cfg.botSaluteTime > .2f
            ? LaunchPart(BotSalutes, BotSalutes + .28f) * (1 - LaunchPart(BotSaluted - .3f, BotSaluted))
            : 0;
        if (salute > 0)
        {
            p.right = Vector3.Lerp(p.right, new Vector3(1.66f, 2.93f + BotRise, .5f), salute) + Vector3.forward * (.35f * Sin(salute * 3.141593f));
            p.rightTurn = AlongX(new Vector3(-.78f, .60f, -.12f), new Vector3(.45f, .55f, .70f));
            p.rightAim = salute;
            p.rightCurl = Lerp(p.rightCurl, -.24f, salute);
            p.headTurn *= 1 - salute;
            p.headTilt = Lerp(p.headTilt, -.07f, salute);
            p.leg *= 1 - salute;
        }
        // Wenn das Flugzeug kommt, dreht er sich in Flugrichtung und legt sich auf das Dach
        BotPose lying = BotLying();
        float settle = LaunchPart(BotDocked - 1, BotDocked + .15f);
        p.left = Vector3.Lerp(p.left, lying.left, settle) + new Vector3(-.4f, 0, 0) * Sin(settle * 3.141593f);
        p.right = Vector3.Lerp(p.right, lying.right, settle) + new Vector3(.4f, 0, 0) * Sin(settle * 3.141593f);
        p.headTurn = Lerp(p.headTurn, 0, settle);
        p.headTilt = Lerp(p.headTilt, lying.headTilt, settle);
        // Im Salto zieht er Arme und Beine an den Rumpf
        p.left = Vector3.Lerp(p.left, new Vector3(-.95f, 1.35f + BotRise, 1.25f), tuck);
        p.right = Vector3.Lerp(p.right, new Vector3(.95f, 1.35f + BotRise, 1.25f), tuck);
        p.leg = Lerp(p.leg, -2.4f, tuck);

        Quaternion course = Rotation(BotShipYaw, 0, 0);
        float come = 1 - Mathf.Pow(1 - Sat((t - BotShipCome) / (BotDocked - BotShipCome)), 2.2f),
            rest = 1 - come,
            gone = Max(0, t - BotLeave);
        Vector3 dock = new Vector3(home.x, -.6f, home.z) - course * BotDock,
            flown = course * new Vector3(0, 1.6f * gone * gone, 17 * gone * gone);
        ship = Matrix4x4.TRS(
            dock + course * new Vector3(6 * rest, -5 * rest, -62 * rest) + flown,
            course * Rotation(0, -.16f * Sat(gone * 1.5f) - .1f * rest, mild ? 0 : -.5f * rest),
            Vector3.one
        );
        if (t >= BotDocked)
        {
            root = BotOnShip(ship);
            return;
        }
        // Er hebt ab, kippt nach vorne und sinkt auf den Platz, an dem das Flugzeug gleich steht
        Matrix4x4 bed = BotOnShip(Matrix4x4.TRS(dock, course, Vector3.one));
        Quaternion yaw = Rotation(3.141593f + (BotShipYaw + 3.141593f) * Sat(turn * 1.6f), 0, 0);
        // Vorneigen in die Liegelage, davon abgezogen die ganzen Umdrehungen nach hinten
        float lean = (90 - cfg.botLieTilt) * Smooth01(Sat((turn - .3f) / .7f));
        Quaternion tilt = yaw * Quaternion.Euler(lean - 360 * flips * flip, 0, 0);
        // Kurz in die Knie vor dem Absprung
        float dip = mild ? 0 : .3f * Sin(LaunchPart(BotJump - .3f, BotJump + .05f) * 3.141593f);
        Vector3 middle = Vector3.Lerp(home + Vector3.up * BotMiddle, bed.MultiplyPoint3x4(Vector3.up * BotMiddle), turn)
            + Vector3.up * ((flips > 0 ? cfg.botFlipHigh : 1.5f) * Sin(turn * 3.141593f) - dip);
        root = Matrix4x4.TRS(middle, tilt, Vector3.one) * Matrix4x4.Translate(Vector3.down * BotMiddle);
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
            wide = LaunchPart(BotSaluted - .2f, BotDocked - .6f),
            follow = LaunchPart(BotLeave, BotGone);
        const float around = -.55f;
        float reach = Lerp(8.4f, 12.4f, wide);
        Vector3 middle = home + Vector3.up * Lerp(1.9f + .6f * BotRise, .75f, wide),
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
        // Beim Abflug zündet der Roboter seine eigenen Düsen
        DrawBotJets(root, LaunchPart(BotDocked, BotLeave) * (.6f + .9f * Sat(launchTime - BotLeave)));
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
