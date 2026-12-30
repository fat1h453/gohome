using System.Collections.Generic;
using UnityEngine;

// Der Kapselroboter bedient den Figureneditor: Er dreht am Zahnrad auf seiner rechten Seite, sobald sich die Figur dreht,
// schlägt bei jeder Auswahl auf den roten Knopf an seinem Kopf, schaut dem Mauszeiger nach und zeigt Text auf dem
// Bildschirm. Dazu gehört die fabrikneue Kleidung der Figur, sie gilt bis zum Absturz. Darstellung des Roboters in
// Fernlicht.CapsuleBot.cs, Regler: Debug-Seiten Traveler Outfit und Robot ... .
public sealed partial class Fernlicht
{
    // Maße wie in Blender/hero_robot.py
    static readonly Vector3 BotDial = new Vector3(1.6f, .42f, 1.02f), // Mitte des Zahnrads
        BotButton = new Vector3(1.21f, 0, -.2f); // Fassung des Schlagknopfs am Kopf
    const float DialRadius = .34f,
        PinionRadius = .1313f * BotArm,
        PinionReach = .8f * BotArm, // vom Handgelenk zur Achse des Ritzels
        DialGear = 28f / 8, // Zähne am Regler zu Zähnen am Ritzel
        PalmReach = .27f * BotArm, // vom Handgelenk zur Mitte der Handfläche
        PalmThick = .15f * BotArm; // von der Handmitte zur Innenseite

    float botDial, // Stellung des Zahnrads
        botDialSeen = float.NaN, // Drehung der Figur im letzten Bild
        botDialHeld, // Restzeit, die das Werkzeug am Zahnrad bleibt
        botDialReach, // 0 = Hand in Ruhe, 1 = Werkzeug greift
        botCreakLeft, // Winkel bis zum nächsten Klacken
        botCreakSince = 9; // Zeit seit dem letzten Klacken
    int botCreakTurn;
    static readonly string[] botCreaks = { "botCreakA", "botCreakB", "botCreakC" };
    float punchTime = -1, // Sekunden seit der Auswahl, -1 = Ruhe
        punchFrom, // so nah war die Hand dem Knopf bei der Auswahl schon
        joltTime = 99; // Zeit seit dem letzten Aufprall
    float botGaze, // 0 = schaut sich um, 1 = folgt dem Mauszeiger
        botGazeTurn,
        botGazeTilt;
    bool punchLanded; // dieser Schlag hat den Knopf schon getroffen
    bool cursorSeen; // eine Maus hat sich bewegt, auf dem Steam Deck bleibt das aus
    Vector3 botHeadAt; // Kopf in der Welt, letztes Bild
#if UNITY_EDITOR
    Vector2? gazeProbe; // Zeigerort für die Prüfungen, 0 bis 1
#endif

    /// <summary>Der Kopf folgt dem Zeiger. Ohne Zeiger, zum Beispiel am Steam Deck, schaut er sich wie gewohnt um.</summary>
    bool GazeTarget(out Vector2 point)
    {
        point = default;
        if (cfg.botGazeOn < .5f || launchTime >= 0)
            return false;
#if UNITY_EDITOR
        if (gazeProbe != null)
        {
            point = gazeProbe.Value;
            return true;
        }
#endif
        if (usingPad || !cursorSeen || !Input.mousePresent)
            return false;
        point = new Vector2(
            Input.mousePosition.x / Mathf.Max(1, Screen.width),
            Input.mousePosition.y / Mathf.Max(1, Screen.height)
        );
        return true;
    }

    /// <summary>Mitte des Zahnrads am gestreckten Rumpf.</summary>
    Vector3 DialSpot => new Vector3(BotDial.x, BotDial.y * BotStretch, BotDial.z);

    /// <summary>Eine Auswahl im Editor: Der Roboter schlägt ohne Ausholen auf den roten Knopf, bei jedem Klick neu.</summary>
    void SmashButton()
    {
        if (!characterEditorOpen || launchTime >= 0 || cfg.botPunchTime < .05f)
            return;
        // Die Hand ist noch unterwegs, dieser Treffer gilt für beide Klicks
        if (punchTime >= 0 && !punchLanded)
            return;
        punchFrom = punchTime < 0 ? 0 : Min(PunchReach(), .8f); // vom Knopf federt sie für den nächsten Schlag kurz zurück
        punchTime = 0;
        punchLanded = false;
        if (cfg.botPunchHit <= 0)
            LandPunch();
    }

    void LandPunch()
    {
        punchLanded = true;
        joltTime = 0;
        BotSound("botSmash", cfg.botPunchGain);
    }

    /// <summary>Weg der Hand: 0 = Ruhehaltung, 1 = auf dem Knopf.</summary>
    float PunchReach()
    {
        float hit = Max(0, cfg.botPunchHit),
            leave = hit + cfg.botPunchStay;
        if (punchTime < 0)
            return 0;
        if (punchTime < hit)
            return Lerp(punchFrom, 1, Mathf.Pow(punchTime / hit, 2));
        return 1 - Smooth01(Sat((punchTime - leave) / Max(.05f, cfg.botPunchTime - leave)));
    }

    /// <summary>Zahnrad, Schlag und Blick, einmal je Bild aus TickCapsule.</summary>
    void TickBotService(float dt)
    {
        dt = Min(dt, .05f);
        paintTime += dt;
        if (usingPad)
            cursorSeen = false;
        else if (Abs(Input.GetAxisRaw("Mouse X")) + Abs(Input.GetAxisRaw("Mouse Y")) > .02f || Input.GetMouseButton(0))
            cursorSeen = Input.touchCount == 0;

        // Zahnrad: jede Drehung der Figur überträgt sich sofort
        float turned = float.IsNaN(botDialSeen)
            ? 0
            : Mathf.DeltaAngle(botDialSeen * Mathf.Rad2Deg, turnAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        botDialSeen = turnAngle;
        bool still = Abs(turned) < .0004f;
        botDial = Mathf.Repeat(botDial + turned * cfg.botDialRatio, 14 * Mathf.PI); // nach sieben Umdrehungen passt das Ritzel wieder
        botDialHeld = still || launchTime >= 0 ? Max(0, botDialHeld - dt) : cfg.botDialHold;
        if (turning && launchTime < 0)
            botDialHeld = Max(botDialHeld, .1f);
        float goal = botDialHeld > 0 && launchTime < 0 && punchTime < 0 ? 1 : 0,
            before = botDialReach;
        botDialReach = Mathf.MoveTowards(botDialReach, goal, dt / Max(.03f, cfg.botDialReach));
        // Bei halbem Weg klappen die Finger ein und das Werkzeug fährt aus, zurück genauso
        if (before < .4f && botDialReach >= .4f || before > .6f && botDialReach <= .6f)
            BotSound("botMorph", cfg.botMorphGain);
        // Die Sperrklinke klackt an jedem Zahn. Dreht es sehr schnell, bleibt eine kurze Pause zwischen zwei Lauten
        botCreakSince += dt;
        if (!still)
        {
            botCreakLeft -= Abs(turned) * cfg.botDialRatio * Mathf.Rad2Deg;
            if (botCreakLeft <= 0 && botCreakSince >= cfg.botCreakGap)
            {
                float every = Max(3, cfg.botCreakEvery);
                botCreakLeft = every - Mathf.Repeat(-botCreakLeft, every);
                botCreakSince = 0;
                botCreakTurn = (botCreakTurn + 1) % botCreaks.Length;
                BotSound(botCreaks[botCreakTurn], cfg.botCreakGain);
            }
        }

        // Schlag auf den Knopf
        joltTime += dt;
        if (launchTime >= 0)
            punchTime = -1;
        if (punchTime >= 0)
        {
            punchTime += dt;
            if (!punchLanded && punchTime >= cfg.botPunchHit)
                LandPunch();
            if (punchTime >= Max(cfg.botPunchTime, cfg.botPunchHit + cfg.botPunchStay + .05f))
                punchTime = -1;
        }

        // Blick zum Zeiger, vom Kopf aus gesehen
        bool follow = GazeTarget(out Vector2 point);
        botGaze = Mathf.MoveTowards(botGaze, follow ? 1 : 0, dt * 3);
        if (follow)
        {
            Vector3 head = viewCamera.WorldToViewportPoint(botHeadAt);
            float side = Mathf.Atan((point.x - head.x) * viewCamera.aspect * 1.9f * cfg.botGazeGain),
                down = Mathf.Atan((head.y - point.y) * 1.5f * cfg.botGazeGain),
                pull = 1 - Mathf.Exp(-cfg.botGazeSpeed * dt);
            float most = cfg.botGazeSide * Mathf.Deg2Rad,
                high = cfg.botGazeUp * Mathf.Deg2Rad;
            // Er steht der Kamera gegenüber: Rechts im Bild ist seine linke Seite
            botGazeTurn = Lerp(botGazeTurn, Mathf.Clamp(-side, -most, most), pull);
            botGazeTilt = Lerp(botGazeTilt, Mathf.Clamp(down, -high, high), pull);
        }
    }

    void BotSound(string id, float gain)
    {
        if (gain * cfg.botVolume > .001f)
            Sound(id, gain * cfg.botVolume);
    }

    /// <summary>Ergänzt die Ruhehaltung um Blick, Zahnrad und Schlag.</summary>
    void PoseService(ref BotPose p)
    {
        float gaze = Smooth01(botGaze);
        p.headTurn = Lerp(p.headTurn, botGazeTurn, gaze);
        p.headTilt = Lerp(p.headTilt, botGazeTilt, gaze);
        p.eyes = new Vector2(Sin(botGazeTurn), -Sin(botGazeTilt)) * (gaze * cfg.botGazeEyes);
        p.dial = botDial;
        float reach = botDialReach;
        if (reach > 0)
        {
            // Das Ritzel sitzt oben auf dem Zahnrad. Unter Last hebt jeder Zahn die Hand kurz an, nie drückt sie ins Rad
            float strain = reach >= 1 ? cfg.botDialShake * Abs(Sin(botDial * 14)) : 0;
            Vector3 grip = DialSpot + Vector3.up * (DialRadius + PinionRadius + PinionReach + strain),
                rest = p.right;
            // In Ruhe hängt die Hand hinter dem Zahnrad. Sie steigt dahinter hoch, geht darüber nach vorne und senkt
            // sich von oben auf die Zähne. Der gerade Weg ginge mitten durch das Rad
            float up = Smooth01(Sat(reach / .45f)),
                over = Smooth01(Sat((reach - .32f) / .43f)),
                down = Smooth01(Sat((reach - .75f) / .25f));
            p.right = new Vector3(
                Lerp(rest.x, grip.x, over),
                Lerp(Lerp(rest.y, grip.y + cfg.botDialLift, up), grip.y, down),
                Lerp(rest.z, grip.z, over)
            );
            p.rightTurn = AlongX(Vector3.down, Vector3.forward);
            p.rightAim = Smooth01(Sat(reach * 2.6f));
            p.tool = Smooth01(Sat((reach - .35f) / .4f));
            p.pinion = -botDial * DialGear;
        }
    }

    /// <summary>
    /// Schlag auf den Knopf. Läuft in DrawCapsuleBot als letzte Schicht: Sprühen, Frisieren und Laufen drehen den Kopf
    /// noch weiter, und die Hand muss den Knopf dort treffen, wo er wirklich gezeichnet wird. Sonst steckt sie im Kopf.
    /// </summary>
    void PosePunch(ref BotPose p)
    {
        // Beim Frisieren gehört die rechte Hand dem Werkzeug
        if (punchTime < 0 || BarberAmount() > 0)
            return;
        float grab = PunchReach();
        Matrix4x4 head = BotHeadPose(Matrix4x4.identity, p);
        Vector3 outside = head.MultiplyVector(Vector3.right).normalized;
        p.punch = Sat((grab - .9f) * 10);
        Vector3 face = head.MultiplyPoint3x4(BotButton + Vector3.right * (.18f - ButtonTravel * p.punch)),
            fingers = (Vector3.ProjectOnPlane(new Vector3(0, .9f, -.4f), outside).normalized + outside * .2f).normalized,
            palm = Vector3.ProjectOnPlane(-outside, fingers).normalized,
            // Die offene Handfläche liegt mitten auf dem Knopf, die Finger zeigen nach oben
            // und leicht vom Kopf weg
            hit = face + outside * PalmThick - fingers * PalmReach,
            side = hit + outside * (.5f * cfg.botPunchSwing) + new Vector3(0, -.42f * cfg.botPunchSwing, .3f * cfg.botPunchSwing);
        // Bogen von der Ruhehaltung außen am Kopf vorbei zum Knopf, zurück auf demselben Weg
        p.right = Vector3.Lerp(Vector3.Lerp(p.right, side, grab), Vector3.Lerp(side, hit, grab), grab);
        p.rightTurn = Quaternion.LookRotation(palm, Vector3.Cross(palm, fingers));
        p.rightAim = Sat(grab * 1.4f);
        p.rightCurl = Lerp(.22f, -.28f, Sat(grab * 2));
        p.elbow = cfg.botPunchFront * Smooth01(Sat(grab * 1.5f));
        p.tool = 0;
        p.blink = Max(p.blink, .85f * p.punch);
    }

    float ButtonTravel => .12f * cfg.botPunchPress;

    /// <summary>Der Aufprall wirft Roboter und Figur gemeinsam zur Seite, danach schwingen beide aus.</summary>
    Matrix4x4 BotJolt(Vector3 home)
    {
        float fade = Max(.05f, cfg.botJoltTime);
        if (joltTime > fade * 5 || cfg.botJolt <= 0)
            return Matrix4x4.identity;
        float swing = Mathf.Exp(-joltTime / fade * 1.6f) * Sin(joltTime * 6.2832f * cfg.botJoltRate) * (mild ? .25f : 1) * (portrait ? .4f : 1);
        // Der Schlag kommt von seiner rechten Seite, im Bild von links
        Vector3 pivot = home + Vector3.up;
        return Matrix4x4.TRS(
                pivot + new Vector3(cfg.botJoltPush * swing, -.35f * cfg.botJoltPush * Abs(swing), 0),
                Quaternion.Euler(0, 0, -cfg.botJolt * swing),
                Vector3.one
            ) * Matrix4x4.Translate(-pivot);
    }

    // ---------------------------------------------------------------- Text auf dem Bildschirm

    Mesh botWords;
    string botWordsFor; // Inhalt und Lage, für die das Netz gebaut wurde

    /// <summary>Text unter dem Gesicht. Er folgt der Wölbung der Bildröhre, die Punkte am Ende laufen mit.</summary>
    void DrawBotText(Matrix4x4 head)
    {
        string text = Txt("look.terminal");
        if (cfg.botTextOn < .5f || cfg.botTextSize <= 0 || Blank(text))
            return;
        text = text.Replace('\n', ' ').TrimEnd();
        int dots = 0;
        while (dots < text.Length && text[text.Length - 1 - dots] == '.')
            dots++;
        int shown = dots;
        if (cfg.botTextPace > .01f && dots > 0)
            shown = (int)Mathf.Repeat(botClock * cfg.botTextPace, dots + 1);
        string wanted = $"{shown}|{text}|{cfg.botTextX}|{cfg.botTextY}|{cfg.botTextSize}|{cfg.botTextWide}";
        if (!botWords)
        {
            botWords = HoloMesh("Robot text");
            botWords.MarkDynamic();
            botWordsFor = null;
        }
        if (wanted != botWordsFor)
        {
            botWordsFor = wanted;
            string spelled = HoloSpell(text);
            float whole = HoloWidth(spelled),
                unit = Min(.062f * cfg.botTextSize, cfg.botTextWide / Max(.1f, whole));
            string part = text.Substring(0, text.Length - (dots - shown));
            // Die Zeile bleibt stehen, auch wenn Punkte am Ende fehlen
            float miss = (whole - HoloWidth(HoloSpell(part))) * .5f * unit;
            holoPoints.Clear();
            holoUvs.Clear();
            holoColors.Clear();
            holoTriangles.Clear();
            HoloLine(part, cfg.botTextY, unit, new Color32(255, 255, 255, 255));
            for (int i = 0; i < holoPoints.Count; i++)
            {
                // Der Kopf schaut nach +z, seine linke Seite liegt im Bild rechts
                Vector3 point = holoPoints[i];
                float px = cfg.botTextX - (point.x - miss),
                    bulge = Min(1, Max(Abs(px) / 1.05f, Abs(point.y) / .6f));
                holoPoints[i] = new Vector3(px, point.y, .052f + .075f * (1 - bulge * bulge) + .022f);
            }
            botWords.Clear();
            botWords.SetVertices(holoPoints);
            botWords.SetUVs(0, holoUvs);
            botWords.SetColors(holoColors);
            botWords.SetTriangles(holoTriangles, 0);
            botWords.RecalculateBounds();
        }
        var tone = new Color(cfg.botTextRed, cfg.botTextGreen, cfg.botTextBlue, 1);
        DrawHolo(HoloText, botWords, head, cfg.botTextLight, tone, 1);
    }

    // ---------------------------------------------------------------- Fabrikneue Kleidung

    Dictionary<string, string> freshDress; // Modell nach dem Absturz und seine neue Fassung

    /// <summary>Im Figureneditor ist alles heil. Die Modelle dazu heißen wie die getragenen mit n_ davor.</summary>
    Dictionary<string, string> FreshDress()
    {
        if (cfg.freshOutfit < .5f)
            return null;
        if (freshDress != null)
            return freshDress;
        freshDress = new Dictionary<string, string>();
        foreach (string id in meshes.Keys)
            if (id.StartsWith("n_", System.StringComparison.Ordinal))
                freshDress[id.Substring(2)] = id;
        return freshDress;
    }

    bool FreshLook => characterEditorOpen && cfg.freshOutfit >= .5f;

    /// <summary>Höhe des Rückengeräts am Körper. Im Schneeanzug sitzt es tiefer, damit es unter der Kapuze bleibt.</summary>
    float PackLift(int suit) => suit == 1 ? cfg.packHighSnow : cfg.packHigh;

    /// <summary>Schulterbreite je Körperform.</summary>
    float ShoulderX => characterGender == 1 ? cfg.shoulderWoman : cfg.shoulderMan;
}
