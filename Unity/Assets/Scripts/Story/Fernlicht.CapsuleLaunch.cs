using UnityEngine;

// Start aus dem Figureneditor: Der Kapselroboter schließt seinen Bauch, wählt am Unterarm das Flugzeug, salutiert,
// springt per Rückwärtssalto bäuchlings auf das gestartete Flugzeug und fliegt als zusätzliches Triebwerk mit. Danach geht
// es ohne Schnitt weiter durch den Weltraum bis in die Absturzsequenz, siehe Story/Fernlicht.SpaceFlight.cs. Jede Taste
// überspringt den Ablauf. Gezeichnet in Rendering/Fernlicht.CapsuleBot.cs, Regler: Debug-Seite Robot Launch.
public sealed partial class Fernlicht
{
    // Zeitmarken in Sekunden bei Tempo 1
    const float BotSealed = 1.2f, // Bauch zu
        BotArmUp = 1.9f, // Unterarm mit Terminal ist oben
        BotCalled = 3, // letzter Druck auf den Knopf
        BotSalutes = 3.55f; // nach dem Ruf hebt er die Hand zum Gruß
    float BotSaluted => BotSalutes + cfg.botSaluteTime; // Hand ist wieder unten
    float BotDocked => BotSaluted + 2.1f; // Roboter liegt auf dem Dach
    float BotJump => BotDocked - Mathf.Clamp(cfg.botFlipTime, .8f, 2); // Absprung zum Salto
    float BotLeave => BotDocked + .35f; // seine eigenen Düsen zünden
    static readonly float[] BotTaps = { 2.15f, 2.55f, BotCalled };

    float launchTime = -1; // Ablaufzeit des Starts, -1 = der Editor ist zu bedienen
    float botClock; // läuft im Editor und beim Start
    bool launchVeil; // übersprungen: die Absturzsequenz blendet aus dem Dunkel auf

#if UNITY_EDITOR
    static bool skipProbe; // Tastendruck in Prüfungen, siehe Editor/FernIntroCheck.cs
#endif

    bool Launching => characterEditorOpen && launchTime >= 0;

    /// <summary>Schaltfläche "Start": Der Roboter übernimmt.</summary>
    void LaunchCapsule()
    {
        if (launchTime >= 0)
            return;
        orbitSeed = System.Environment.TickCount & 65535;
        launchTime = 0;
        pickerPart = -1;
        leverClicked = true;
        if (leverPulled <= NotPulled)
            leverPulled = Time.unscaledTime - 60; // ohne Hebel gestartet, etwa aus einer Prüfung
        leverWanted = false;
        FinishGenderSpin();
        portrait = turning = false;
        scopeClock = portraitDash = 0;
        Lock(true);
        Sound("botDoor", cfg.botVolume);
    }

    /// <summary>Uhr des Roboters, Geräusche des Starts und Überspringen, einmal je Bild.</summary>
    void TickCapsule(float dt)
    {
        if (!characterEditorOpen || debugOpen && Launching || state == StatePaused && !debugOpen)
            return;
        float step = Min(dt, .05f);
        botClock += step * Tempo(cfg.tempoIdle);
        TickBotService(dt);
        TickBarber(step * Tempo(cfg.tempoBarber));
        TickPaintTurn(step * Tempo(cfg.tempoPaint));
        TickSpraySound();
        // Während der Roboter arbeitet, wandert die Farbe am Modell von alt nach neu
        if (paintTime < PaintLength + .2f)
            ApplyLookTints();
        TickDie(step * Tempo(cfg.tempoDie));
        TickGenderSpin(step * Tempo(cfg.tempoSwirl));
        TickBotPanel(step * Tempo(cfg.tempoHead));
        TickLever();
        TickLookPictures();
        UpdateScope(step * Tempo(cfg.tempoScope));
        if (launchTime < 0)
            return;
        float before = launchTime;
        launchTime += Min(dt, .05f) * cfg.botPace;
        clock += Min(dt, .05f); // Flammen, Rauch und Wasser, die Simulation ruht hier noch
        FlightSounds(before, launchTime);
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
        if (Passed(BotJump))
            Sound("botServo", .8f * cfg.botVolume);
        if (Passed(BotDocked))
            Sound("magnetClang", .6f * cfg.botVolume);
        bool pressed =
            Input.anyKeyDown || Down(PadA) || Down(PadB) || Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
#if UNITY_EDITOR
        pressed |= skipProbe;
#endif
        bool done = launchTime >= BotGone;
        if (done || launchTime > .5f && pressed && !Down(KeyCode.P) && !Down(PadView)
            && (!debugMovie || Time.unscaledTime - movieStarted > .4f))
        {
            launchVeil = !done;
            BeginFromCharacterEditor();
            cameByFlight = done; // der letzte Blick des Flugs ist der erste der Bruchlandung
        }
    }

    /// <summary>Weicher Übergang von 0 nach 1 zwischen zwei Zeitmarken des Starts.</summary>
    float LaunchPart(float from, float to) => Smooth01(Sat((launchTime - from) / (to - from)));

    float CapsuleFar = 9.2f; // Abstand der Kamera in der Ganzkörper-Einstellung, aus dem letzten Bild

    /// <summary>Bild des Figureneditors: Der Roboter schwebt über dem Startplatz, die Figur steht in seinem Bauch.</summary>
    void DrawCapsuleEditor(float aspect)
    {
        Illuminate();
        EnterPort();
        // Auf schmalen Bildschirmen weiter weg, damit neben dem Fenster beide Arme Platz haben
        // Ein großes Fenster schiebt den Roboter nach rechts und macht ihn kleiner, Zahnrad und Knopf bleiben sichtbar
        // Der Roboter bleibt stehen. In der Nahaufnahme steht die Kamera vor der Figur, die Blende verdeckt den Wechsel
        float room = Mathf.Clamp((.98f - editorEdge) / .55f, .45f, 1),
            far = cfg.botView * Max(1, 1.6f / Max(.5f, aspect)) / room,
            dash = portraitDash,
            d = Lerp(far, 1.62f / Max(.1f, scopeZoom), dash),
            focus = Lerp(cfg.botFocus, scopeView, dash),
            side = .344f * (1 - Lerp(.645f, .674f, dash) * room) * aspect * Lerp(far, 1.62f, dash), // .344 = halber Öffnungswinkel
            dashZ = 0,
            bob = portrait || mild || LeverBusy ? 0 : cfg.botHover * Sin(botClock * .9f);
        CapsuleFar = far;
        var home = new Vector3(side, bob, dashZ);
        portAt = new Vector3(side, 0, dashZ);
        PlanFlight();
        Matrix4x4 root = BotJolt(home) * Matrix4x4.TRS(home, Rotation(3.141593f, 0, 0), Vector3.one);
        BotPose pose = BotIdle();
        Matrix4x4 ship = Matrix4x4.Translate(portAt) * FlightShip(0);
        if (launchTime >= 0)
            LaunchPose(home, ref root, ref pose, out ship);
        float cabin = cfg.botLight * (launchTime < 0 ? 1 : 1 - LaunchPart(BotSealed, BotArmUp));
        if (cabin > 0)
        {
            // Kabinenlicht, sonst läge die Figur im Schatten des Rumpfs
            OfferLight(side, 1.9f + BotRise, dashZ - .75f, cabin, -2); // fährt mit Roboter und Figur mit
        }
        if (launchTime > FlightDoom)
        {
            Vector3 blaze = ship.MultiplyPoint3x4(new Vector3(1, 2.4f, -1.6f)); // das Feuer beleuchtet Dach und Roboter
            OfferLight(blaze.x, blaze.y, blaze.z, 2.2f * Sat((launchTime - FlightDoom) * 2) * (1 + .15f * Sin(launchTime * 19)), -1);
        }

        LaunchCamera(home, focus, d, ship);
        View(cx, cy, cz, ang, pan, roll, fov);
        Obj("sky", cx, cy, cz, 0, 1);
        DrawFlightSky(launchTime);
        DrawPort();
        DrawFlight(ship, root);
        UpdateScreenEffects(aspect);
        if (editorOptionsBackdrop)
            return;
        Vector3 key = DrawCapsuleBot(root, pose);
        if (launchTime < BotSealed)
        {
            float turn = launchTime < 0 ? turnAngle : Mathf.LerpAngle(turnAngle * Mathf.Rad2Deg, 0, LaunchPart(0, .5f)) * Mathf.Deg2Rad;
            dress = FreshDress();
            var at = new Vector3(side, bob + .02f, dashZ);
            float face = 3.14159f + turn;
            HangPlace(root, ref at, ref face);
            Person(at.x, at.y, at.z, face, 0, false);
            dress = null;
        }
        if (launchTime >= 0)
            DrawLaunchEffects(root, pose, key);
    }

    /// <summary>Haltung und Ort von Roboter und Flugzeug zum Zeitpunkt launchTime.</summary>
    float CallFront => 1.68f + cfg.callClearance;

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
        p.callLeft = raise;
        p.callRight = tap;
        Vector3 reach = Quaternion.AngleAxis(cfg.callAngle, Vector3.forward) * Vector3.right * cfg.callReach;
        p.left = ToolPath(-1, p.left, new Vector3(-1.72f, 1.42f + BotRise, CallFront) + reach, raise);
        p.leftUp = raise;
        p.press = 0;
        foreach (float mark in BotTaps)
            p.press = Max(p.press, Sat(1 - Abs(t - mark - .04f) * 9));
        p.press *= cfg.callDepth;
        p.right = ToolPath(1, p.right, new Vector3(.38f, 1.76f + BotRise, CallFront + .12f), tap);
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

        Matrix4x4 port = Matrix4x4.Translate(new Vector3(home.x, 0, home.z));
        ship = port * FlightShip(t);
        if (t >= BotDocked)
        {
            root = FlightRoot(ship, t);
            FlightPose(ref p, root, ship.GetColumn(3), t);
            return;
        }
        // Er hebt ab, kippt nach vorne und sinkt auf den Platz, an dem das Flugzeug gleich unter ihm durchfliegt
        Matrix4x4 dock = port * FlightShip(BotDocked),
            bed = BotOnShip(dock);
        Quaternion yaw = Quaternion.Slerp(Rotation(3.141593f, 0, 0), dock.rotation, Sat(turn * 1.6f));
        // Vorneigen in die Liegelage, davon abgezogen die ganzen Umdrehungen nach hinten
        float lean = (90 - DeckTilt) * Smooth01(Sat((turn - .3f) / .7f));
        Quaternion tilt = yaw * Quaternion.Euler(lean - 360 * flips * flip, 0, 0);
        // Kurz in die Knie vor dem Absprung
        float dip = mild ? 0 : .3f * Sin(LaunchPart(BotJump - .3f, BotJump + .05f) * 3.141593f);
        Vector3 middle = Vector3.Lerp(home + Vector3.up * BotMiddle, bed.MultiplyPoint3x4(Vector3.up * BotMiddle), turn)
            + Vector3.up * ((flips > 0 ? cfg.botFlipHigh : 1.5f) * Sin(turn * 3.141593f) - dip);
        root = Matrix4x4.TRS(middle, tilt, Vector3.one) * Matrix4x4.Translate(Vector3.down * BotMiddle);
    }

    /// <summary>Kamera des Editors. Beim Start schwenkt sie zum Unterarm, dann fliegt sie neben dem Flugzeug mit.</summary>
    void LaunchCamera(Vector3 home, float focus, float d, Matrix4x4 ship)
    {
        fov = 38;
        cx = cz = 0;
        cy = focus;
        cz = -d;
        ang = pan = roll = 0;
        if (launchTime < 0)
            return;
        float move = LaunchPart(.1f, 1.5f),
            wide = LaunchPart(BotSaluted - .5f, BotDocked - .9f),
            chase = LaunchPart(BotDocked - .9f, BotDocked + .6f);
        // Erst sieht man den Knopf am Unterarm, nach dem Ruf rechts neben ihm die Startbahn
        float around = Lerp(-.55f, -.1f, LaunchPart(BotCalled - .2f, BotSaluted - .6f)),
            aside = 2.6f * LaunchPart(BotCalled - .2f, BotSaluted - .6f);
        float reach = Lerp(8.4f, 12.4f, wide);
        Vector3 middle = home + Vector3.up * Lerp(1.9f + .6f * BotRise, 2.2f, wide),
            eye = middle + new Vector3(Sin(around) * reach, Lerp(1.1f, .6f, wide), -Cos(around) * reach),
            look = middle + Vector3.right * aside;
        eye = Vector3.Lerp(new Vector3(0, focus, -d), eye, move);
        look = Vector3.Lerp(new Vector3(0, focus, 0), look, move);
        float zoomed = Lerp(38, 46, wide);
        if (chase > 0)
        {
            var (chaseEye, chaseLook, chaseWide) = FlightView(launchTime, ship.GetColumn(3));
            eye = Vector3.Lerp(eye, chaseEye, chase);
            look = Vector3.Lerp(look, chaseLook, chase);
            zoomed = Lerp(zoomed, chaseWide, chase);
        }
        AimFlight(eye, look, zoomed);
    }

    /// <summary>Terminal am Unterarm, Funkwellen und die Düsen des Roboters.</summary>
    void DrawLaunchEffects(Matrix4x4 root, BotPose pose, Vector3 key)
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
            BotPiece("planeWhole", model);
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
        // Beim Abflug zündet der Roboter seine eigenen Düsen
        DrawBotJets(root, LaunchPart(BotDocked, BotLeave) * (.6f + .9f * Sat(launchTime - BotLeave)) * (1 - .4f * Sat(launchTime - FlightDoom)) * (1 - LaunchPart(FlightCharge, FlightBeam))); // ausgefallen schweigen sie
        DrawArmSmoke(root, pose, launchTime, LaunchPart(FlightBeam, FlightBlown));
    }

    // Düsen des Flugzeugs: zwei Triebwerke und das Heck
    static readonly Vector3[] botNozzles =
    {
        new Vector3(-3.23f, -.22f, -1.85f),
        new Vector3(3.23f, -.22f, -1.85f),
        new Vector3(0, .42f, -6.2f),
    };

    /// <summary>Hinweis zum Überspringen, solange der Start am Boden läuft.</summary>
    void DrawLaunchOverlay()
    {
        string hint = Txt("launch.skip");
        if (!Blank(hint) && launchTime > .6f && launchTime < BotDocked + 2)
        {
            Color tone = Cream;
            tone.a = .75f * Sat((launchTime - .6f) * 2) * (1 - LaunchPart(BotDocked + 1, BotDocked + 2));
            Write(Place(700, 40, 1, new Vector2(.5f, .96f)), hint, 19, tone, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>Nach dem Überspringen beginnt die Absturzsequenz im Dunkeln, sonst schließt sie nahtlos an.</summary>
    void DrawCrashVeil()
    {
        if (!launchVeil || state != StateCrash)
            return;
        float dark = 1 - Curve(Sat(sceneTime / .5f));
        if (dark > .004f)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
    }
}
