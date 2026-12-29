using UnityEngine;

// Touch-Bedienung des Hologramm-Menüs. Jeder Druck in den Optionen gilt sofort, die Figur stellt ihn danach nur dar:
//   Schaltfläche, Schalter, Reiter, Monitor   der Zeigefinger tippt auf die Stelle
//   Pfeile links und rechts                   der Finger wischt in die Richtung
//   Regler                                    der Finger zieht den Griff mit
//   Vollbild aus und an                       zwei Finger zusammen (herauszoomen) und auseinander (hineinzoomen)
//   Apply                                     die flache Hand schlägt seitlich gegen die Tafel, bis slapTime Sekunden nach
//                                             der neuen Auflösung
// Mit Rückengerät ist es der rechte Arm der Figur, sonst eine Hand aus der unteren Bildecke. Die Uhr läuft in echter Zeit.
// Hände und Finger baut Blender/build_menu_touch.py. Regler: Debug-Seite Menu Touch.
public sealed partial class Fernlicht
{
    const int TouchNone = 0,
        TouchTap = 1,
        TouchSwipe = 2,
        TouchDrag = 3,
        TouchPinchIn = 4,
        TouchPinchOut = 5;

    int touchKind; // laufende Geste
    int touchCount; // Gesten seit dem Start, für Prüfungen
    bool menuTouching; // DrawOptions verarbeitet gerade ein Ereignis
    Vector2 touchFrom,
        touchTo; // Bildpunkte der Optionen
    float touchClock; // Sekunden seit Beginn der Geste
    float touchFresh; // Sekunden seit der letzten Bewegung am Regler
    float touchRing = 9; // Alter der Welle am Finger
    bool touchHeard; // der Klang der Geste ist gespielt
    Vector2 touchLast; // letzte Berührung
    Vector3 touchStart, // Ort der Fingerspitze in Höhen der Tafel: x rechts, y oben, z vom Betrachter weg
        touchNow = new Vector3(.75f, -.6f, -.3f);
    float touchPinch; // Abstand von Daumen und Zeigefinger, 0 bis 1
    float touchPair; // 1 = Daumen liegt mit auf der Tafel
    float touchFlat; // 1 = flache Hand

    float slapLeft; // Restzeit des Schlagens nach der neuen Auflösung (s)
    float slapWait = -1; // wartet auf die neue Auflösung, Sekunden seit Apply, -1 = nein
    float slapBeat; // Phase des Schlags, bei jeder ganzen Zahl trifft die Hand
    float slapShake; // Nachschwingen der Tafel, 1 beim Treffer

    bool Slapping => slapWait >= 0 || slapLeft > 0;

    /// <summary>Ausschlag der Tafel nach einem Schlag, mit reduzierter Bewegung null.</summary>
    float MenuJolt =>
        mild ? 0 : slapShake * slapShake * Mathf.Cos((1 - slapShake) * 19) * cfg.slapPower;

    /// <summary>Merkt eine Geste vor. Außerhalb der Optionen (Debug-Menü, Figureneditor) geschieht nichts.</summary>
    void ShowTouch(int kind, Vector2 from, Vector2 to)
    {
        if (!menuCapture && !menuTouching || cfg.touchShow < .5f)
            return;
        if (kind == TouchDrag && touchKind == TouchDrag)
        {
            touchTo = to;
            touchFresh = 0;
            return;
        }
        touchKind = kind;
        touchFrom = from;
        touchTo = to;
        touchClock = touchFresh = 0;
        touchHeard = false;
        touchStart = touchNow;
        touchCount++;
    }

    void ShowTap(Rect area)
    {
        // Auf breiten Flächen tippt der Finger neben die Schrift, damit sie lesbar bleibt
        Vector2 at = area.center + new Vector2(Min(area.width * .3f, 70 * Unit), area.height * .12f);
        ShowTouch(TouchTap, at, at);
    }

    /// <summary>Wischt über die Anzeige zwischen den Pfeilen. way: -1 = nach links, 1 = nach rechts.</summary>
    void ShowSwipe(Rect area, int way)
    {
        Vector2 half = new Vector2(area.width * .42f * way, 0),
            middle = area.center + new Vector2(0, area.height * .15f);
        ShowTouch(TouchSwipe, middle - half, middle + half);
    }

    void ShowPinch(bool outward) =>
        ShowTouch(outward ? TouchPinchOut : TouchPinchIn, menuWindow.center, menuWindow.center);

    /// <summary>Beginnt das Schlagen gegen die Tafel. Es endet slapTime Sekunden nach der neuen Auflösung.</summary>
    void StartSlap()
    {
        if (!menuCapture && !menuTouching || cfg.touchShow < .5f)
            return;
        slapWait = 0;
        slapLeft = 0;
        slapBeat = 0;
        touchKind = TouchNone; // der Schlag ersetzt das Antippen
        touchCount++;
    }

    void StopTouch()
    {
        touchKind = TouchNone;
        slapWait = -1;
        slapLeft = slapShake = touchFlat = 0;
        touchRing = 9;
        touchNow = new Vector3(.75f, -.6f, -.3f);
    }

    Vector3 TouchSpot(Vector2 at, float lift = 0) =>
        new Vector3((at.x / ScreenW - .5f) * ScreenW / ScreenH, .5f - at.y / ScreenH, -lift);

    float TouchHold =>
        touchKind == TouchTap ? cfg.touchTap
        : touchKind == TouchSwipe ? cfg.touchSwipe
        : touchKind == TouchDrag ? 99
        : cfg.touchPinch;

    /// <summary>Treibt Finger, Schlag und Nachschwingen in echter Zeit voran, einmal je Bild.</summary>
    void TickTouch(float dt)
    {
        if (!MenuProjected)
        {
            if (touchKind != TouchNone || Slapping || slapShake > 0)
                StopTouch();
            return;
        }
        touchRing += dt * 2.2f;
        slapShake = Max(0, slapShake - dt * 3.2f);
        TickSlap(dt);
        float skin = MenuLift / Max(.01f, menuTall); // Höhe der Schaltflächen
        Vector3 rest = rideActive
            ? TouchSpot(new Vector2(menuWindow.xMax + 60 * Unit, menuWindow.yMax - 150 * Unit), .2f)
            : new Vector3(.95f, -.8f, -.35f);
        touchPair = Mathf.MoveTowards(
            touchPair,
            touchKind == TouchPinchIn || touchKind == TouchPinchOut ? 1 : 0,
            dt * 10
        );
        bool striking = Slapping && touchKind == TouchNone;
        touchFlat = Mathf.MoveTowards(touchFlat, striking ? 1 : 0, dt * 9);
        if (striking)
        {
            // Langsam ausholen, schnell treffen
            float part = Mathf.Repeat(slapBeat, 1),
                swing = part < .72f ? Curve(part / .72f) : 1 - Sq((part - .72f) / .28f);
            Vector3 hit = TouchSpot(new Vector2(menuWindow.xMax, menuWindow.center.y - 40 * Unit), .02f);
            Vector3 at = hit + new Vector3(.012f + .24f * swing, .02f * swing, -.05f * swing);
            touchNow = Vector3.Lerp(touchNow, at, Sat(dt * 26));
            return;
        }
        if (touchKind == TouchNone)
        {
            touchNow = Vector3.Lerp(touchNow, rest, Sat(dt * 60 * .09f));
            touchPinch = Mathf.MoveTowards(touchPinch, 0, dt * 4);
            return;
        }
        touchClock += dt;
        touchFresh += dt;
        bool held = GUIUtility.hotControl != 0;
        if (touchKind == TouchDrag && touchFresh > (held ? 9 : .16f) && touchClock > cfg.touchReach + .1f)
        {
            touchKind = TouchNone;
            return;
        }
        float reach = Max(.01f, cfg.touchReach),
            hold = Max(.01f, TouchHold),
            gone = touchClock - reach;
        bool pinching = touchKind == TouchPinchIn || touchKind == TouchPinchOut;
        float open = touchKind == TouchPinchOut ? 0 : 1; // Abstand der Finger am Anfang
        if (gone < 0)
        {
            float way = Curve(touchClock / reach);
            touchNow = Vector3.Lerp(touchStart, TouchSpot(touchFrom, skin), way);
            touchNow.z -= .06f * Sin(way * 3.1415927f);
            touchPinch = Lerp(touchPinch, pinching ? open : 0, way);
            return;
        }
        if (!touchHeard)
        {
            touchHeard = true;
            touchRing = 0;
            Sound(
                touchKind == TouchSwipe ? "touchSwipe"
                    : pinching ? "touchPinch"
                    : "touchTap",
                .5f * cfg.touchVolume
            );
        }
        float done = Sat(gone / hold);
        touchLast =
            touchKind == TouchDrag ? touchTo : Vector2.Lerp(touchFrom, touchTo, Curve(done));
        touchNow = TouchSpot(touchLast, touchKind == TouchTap ? skin * .3f : skin);
        if (pinching)
            touchPinch = Lerp(open, 1 - open, Curve(done));
        if (done >= 1)
            touchKind = TouchNone;
    }

    void TickSlap(float dt)
    {
        if (!Slapping)
            return;
        if (slapWait >= 0)
        {
            slapWait += dt;
            bool ready =
                ScreenFixed || Screen.width == screenMode.x && Screen.height == screenMode.y;
            if (ready || slapWait > 2)
            {
                slapWait = -1;
                slapLeft = cfg.slapTime;
            }
        }
        else
            slapLeft -= dt;
        int before = Mathf.FloorToInt(slapBeat);
        slapBeat += dt * cfg.slapRate;
        if (Mathf.FloorToInt(slapBeat) == before || touchKind != TouchNone)
            return;
        slapShake = 1;
        Sound("tabletSlap", .7f * cfg.touchVolume);
    }

    /// <summary>Wie weit der Finger eine erhabene Fläche gerade eindrückt.</summary>
    float TouchPress(Rect area)
    {
        if (touchKind == TouchNone || touchClock < cfg.touchReach || !area.Contains(touchLast))
            return 0;
        return touchKind == TouchTap ? Sin(Sat((touchClock - cfg.touchReach) / Max(.01f, cfg.touchTap)) * 3.1415927f)
            : touchKind == TouchDrag ? .5f
            : 0;
    }

    /// <summary>Welle am Finger für den Shader: Ort, Alter, Stärke.</summary>
    Vector4 TouchRipple() =>
        new Vector4(
            touchLast.x / ScreenW,
            1 - touchLast.y / ScreenH,
            Sat(touchRing),
            touchRing < 1 ? cfg.touchRipple : 0
        );

    // ---------------------------------------------------------------- Hand

    static readonly string[] TouchFore = { "touchfore00", "touchfore01", "touchfore10", "touchfore11" },
        TouchFlatHand = { "touchflat00", "touchflat01", "touchflat10", "touchflat11" },
        TouchIndex = { "touchindex00", "touchindex01", "touchindex10", "touchindex11" },
        TouchThumb = { "touchthumb00", "touchthumb01", "touchthumb10", "touchthumb11" };

    /// <summary>Anteil, mit dem der rechte Arm der Figur dem Finger folgt.</summary>
    float TouchBlend => rideActive && cfg.touchShow > .5f ? RidePart(.62f, .86f) : 0;

    /// <summary>Ellbogen bis Fingerspitze oder Handfläche (m), Maße aus build_menu_touch.py.</summary>
    float TouchLength(float grown) => touchFlat > .5f ? ForeArm + .03f : .262f + .147f * grown;

    /// <summary>Richtet den rechten Arm so aus, dass die Fingerspitze am Ziel liegt. Koordinaten des Oberkörpers.</summary>
    void AimTouch(float shoulder, ref float swing, ref float bend, ref float spread)
    {
        float blend = TouchBlend;
        if (blend <= 0)
            return;
        float grown = characterGender == 1 ? 1.04f : 1.17f,
            length = TouchLength(grown),
            high = touchFlat > .5f ? 0 : .036f * grown; // der Zeigefinger liegt über der Achse des Unterarms
        Vector3 tip = parent.inverse.MultiplyPoint3x4(menuPlane.MultiplyPoint3x4(touchNow * menuTall)),
            goal = tip;
        float s = 0,
            b = 0,
            w = 0;
        for (int i = 0; i < 3; i++)
        {
            SolveArm(1, goal, shoulder, length, out s, out b, out w);
            goal = tip - Rotation(0, s + b, w) * new Vector3(0, 0, high);
        }
        swing = Lerp(swing, s, blend);
        bend = Lerp(bend, b, blend);
        spread = Lerp(spread, w, blend);
    }

    /// <summary>Unterarm mit Zeigehand oder flacher Hand. at = Ellbogen, turn = Lage des Unterarms, ab parent.</summary>
    void DrawTouchHand(int look, Vector3 at, float turn, float spread)
    {
        look %= 4;
        if (touchFlat > .5f)
        {
            Part(TouchFlatHand[look], at.x, at.y, at.z, turn, spread);
            return;
        }
        Part(TouchFore[look], at.x, at.y, at.z, turn, spread);
        float grown = look > 1 ? 1.04f : 1.17f;
        Matrix4x4 before = parent;
        parent = before * Matrix4x4.TRS(at, Rotation(0, turn, spread), Vector3.one);
        Vector3 Joint(float a, float b, float c) =>
            new Vector3(a * grown, -.262f + (b + .262f) * grown, c * grown);
        Vector3 index = Joint(.004f, -.325f, .034f),
            thumb = Joint(-.006f, -.285f, .034f);
        // Finger auseinander: Zeigefinger senkt sich, Daumen spreizt nach oben ab
        float pair = Curve(touchPair),
            wide = 1 + .35f * pair; // beide Spitzen sollen die Tafel erreichen
        Part(TouchIndex[look], index.x, index.y, index.z, cfg.touchSpread * .4f * touchPinch * pair, 0);
        Put(
            TouchThumb[look],
            thumb.x,
            thumb.y,
            thumb.z,
            0,
            Lerp(.35f, .3f - cfg.touchSpread * 1.2f * touchPinch, pair),
            0,
            1,
            wide,
            1,
            true
        );
        parent = before;
    }

    /// <summary>Ohne Rückengerät kommt die Hand der Figur aus der unteren rechten Bildecke.</summary>
    void DrawFloatingHand()
    {
        if (cfg.touchShow < .5f || touchKind == TouchNone && !Slapping && touchNow.y < -.72f)
            return;
        float scale = menuTall / Max(.05f, cfg.menuTall),
            grown = characterGender == 1 ? 1.04f : 1.17f,
            length = TouchLength(grown);
        int look = characterGender * 2 + (coat ? 1 : 0);
        Vector3 tip = menuPlane.MultiplyPoint3x4(touchNow * menuTall),
            way = menuPlane.MultiplyVector(new Vector3(-.42f, .62f, .66f).normalized), // vom Ellbogen zur Spitze
            up = Vector3.ProjectOnPlane(menuPlane.MultiplyVector(Vector3.up), way).normalized;
        // Modell: Finger zeigen nach -y, der Daumen liegt bei +z
        Quaternion turn = Quaternion.LookRotation(up, -way);
        Matrix4x4 before = parent;
        parent = Matrix4x4.TRS(
            tip - way * (length * scale) - up * ((touchFlat > .5f ? 0 : .036f * grown) * scale),
            turn,
            Vector3.one * scale
        );
        renderingPlayer = true;
        Part(UpperModels[look], 0, UpperArm, 0, 0, 0);
        DrawTouchHand(look, Vector3.zero, 0, 0);
        renderingPlayer = false;
        parent = before;
    }
}
