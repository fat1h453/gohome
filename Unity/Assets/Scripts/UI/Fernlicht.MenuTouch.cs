using UnityEngine;

// Touch-Bedienung des Hologramm-Menüs. Jeder Druck in den Optionen gilt sofort, die Figur stellt ihn danach nur dar:
//   Schaltfläche, Schalter, Reiter, Monitor   der Zeigefinger tippt auf die Stelle
//   Pfeile links und rechts                   der Finger wischt in die Richtung
//   Regler                                    die Hand dreht einen Drehregler am rechten Rand, siehe Fernlicht.Dial.cs
//   Vollbild aus und an                       zwei Finger zusammen (herauszoomen) und auseinander (hineinzoomen)
//   Apply                                     die flache Hand schlägt seitlich gegen die Tafel, bis slapTime Sekunden nach
//                                             der neuen Auflösung
// Die Hand kommt nur für den Druck aus der unteren rechten Bildecke und zieht sich danach wieder zurück. Der rechte Arm
// der Figur ist im offenen Menü nicht zu sehen. Beim Zusammen- und Auseinanderziehen berühren Daumen und Zeigefinger die
// Tafel, ihre Glieder werden auf die beiden Berührpunkte ausgerichtet. Die Uhr läuft in echter Zeit.
// Hände und Finger baut Blender/build_menu_touch.py. Regler: Debug-Seite Menu Touch.
public sealed partial class Fernlicht
{
    const int TouchNone = 0,
        TouchTap = 1,
        TouchSwipe = 2,
        TouchDrag = 3, // Hand am Drehregler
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
    bool pinchHand; // die Hand zeigt Daumen und Zeigefinger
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
        pinchHand = kind is TouchPinchIn or TouchPinchOut or TouchDrag;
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
        pinchHand = false;
        touchCount++;
    }

    void StopTouch()
    {
        touchKind = TouchNone;
        slapWait = -1;
        slapLeft = slapShake = touchFlat = 0;
        touchRing = 9;
        pinchHand = false;
        touchNow = TouchRest;
    }

    static readonly Vector3 TouchRest = new Vector3(.95f, -.8f, -.35f); // außerhalb des Bildes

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
        TickDial(dt);
        TickButter(dt);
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
            touchNow = Vector3.Lerp(touchNow, TouchRest, Sat(dt * cfg.touchLeave));
            touchPinch = Mathf.MoveTowards(touchPinch, 0, dt * 4);
            return;
        }
        touchClock += dt;
        touchFresh += dt;
        // Die Hand bleibt am Griff, solange der Drehregler haftet
        if (touchKind == TouchDrag && dialHold <= 0 && touchClock > cfg.touchReach + .1f)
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
        if (done >= 1 && touchKind != TouchDrag)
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

    /// <summary>Im offenen Menü bleibt der rechte Arm der Figur ungezeichnet, sobald das Gerät sitzt.</summary>
    bool MenuArmHidden => rideActive && cfg.menuArmHide > .5f && RidePart(.62f, .86f) > .5f;

    /// <summary>Ellbogen bis Fingerspitze oder Handfläche (m), Maße aus build_menu_touch.py.</summary>
    float TouchLength(float grown) => touchFlat > .5f ? ForeArm + .03f : .262f + .147f * grown;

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
        Part(TouchIndex[look], index.x, index.y, index.z, 0, 0);
        Put(TouchThumb[look], thumb.x, thumb.y, thumb.z, 0, .35f, 0, 1, 1, 1, true);
        parent = before;
    }

    /// <summary>Die Hand der Figur kommt für jeden Druck aus der unteren rechten Bildecke.</summary>
    void DrawFloatingHand()
    {
        if (cfg.touchShow < .5f || touchKind == TouchNone && !Slapping && touchNow.y < -.72f)
            return;
        float scale = menuTall / Max(.05f, cfg.menuTall),
            grown = characterGender == 1 ? 1.04f : 1.17f,
            length = TouchLength(grown);
        int look = characterGender * 2 + (coat ? 1 : 0);
        Matrix4x4 before = parent;
        renderingPlayer = true;
        if (pinchHand && touchFlat <= .5f)
            DrawPinchHand(look, scale, grown);
        else
        {
            Vector3 tip = menuPlane.MultiplyPoint3x4(touchNow * menuTall),
                way = menuPlane.MultiplyVector(new Vector3(-.42f, .62f, .66f).normalized), // vom Ellbogen zur Spitze
                up = Vector3.ProjectOnPlane(menuPlane.MultiplyVector(Vector3.up), way).normalized;
            // Modell: Finger zeigen nach -y, der Daumen liegt bei +z
            Quaternion turn = Quaternion.LookRotation(up, -way);
            parent = Matrix4x4.TRS(
                tip - way * (length * scale) - up * ((touchFlat > .5f ? 0 : .036f * grown) * scale),
                turn,
                Vector3.one * scale
            );
            Part(UpperModels[look], 0, UpperArm, 0, 0, 0);
            DrawTouchHand(look, Vector3.zero, 0, 0);
        }
        renderingPlayer = false;
        parent = before;
    }

    // ---------------------------------------------------------------- Daumen und Zeigefinger

    static readonly string[] PinchSegment = { "pinchseg00", "pinchseg01", "pinchseg10", "pinchseg11" },
        PinchTip = { "pinchtip00", "pinchtip01", "pinchtip10", "pinchtip11" };
    Vector3 pinchThumbAt,
        pinchIndexAt; // Fingerkuppen in der Welt, für Prüfungen

    /// <summary>
    /// Handrücken zum Betrachter, Finger zur Tafel: Der Zeigefinger liegt oben rechts, der Daumen unten links. Beide Kuppen
    /// liegen auf der Tafel und gehen um den Druckpunkt auseinander oder zusammen.
    /// </summary>
    void DrawPinchHand(int look, float scale, float grown)
    {
        Vector3 right = menuPlane.MultiplyVector(Vector3.right).normalized,
            up = menuPlane.MultiplyVector(Vector3.up).normalized,
            toViewer = -menuPlane.MultiplyVector(Vector3.forward).normalized,
            middle = menuPlane.MultiplyPoint3x4(touchNow * menuTall),
            axis = Quaternion.AngleAxis(cfg.thumbPose, toViewer) * (right * .55f + up * .83f).normalized;
        float apart = .5f * menuTall * Lerp(cfg.pinchClosed, cfg.pinchOpen * cfg.touchSpread, touchPinch),
            size = grown * scale * cfg.pinchHandSize;
        pinchIndexAt = middle + axis * apart;
        pinchThumbAt = middle - axis * apart;
        if (touchKind == TouchDrag)
        {
            // Am Drehregler liegen die Kuppen oben und unten am Rädchen
            DialFingers(out Vector3 top, out Vector3 bottom);
            float there = Curve(Sat(touchClock / Max(.01f, cfg.touchReach)));
            pinchIndexAt = Vector3.Lerp(pinchIndexAt, top, there);
            pinchThumbAt = Vector3.Lerp(pinchThumbAt, bottom, there);
            middle = (pinchIndexAt + pinchThumbAt) * .5f;
        }

        Vector3 fingers = (-right * .35f + up * .8f - toViewer * .45f).normalized,
            back = Vector3.ProjectOnPlane(toViewer, fingers).normalized;
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(back, -fingers), -fingers);
        Vector3 Joint(Vector3 local) => new Vector3(local.x * grown, -.262f + (local.y + .262f) * grown, local.z * grown);
        Vector3 index = Joint(new Vector3(.004f, -.325f, .034f)),
            thumb = Joint(new Vector3(-.006f, -.285f, .034f));
        bool turningDial = touchKind == TouchDrag;
        if (turningDial)
        {
            // Von rechts unten an das Rädchen: Der Arm verdeckt das Menü nicht, der Napf bleibt darüber frei
            fingers = (-right * .62f + up * .7f - toViewer * .35f).normalized;
            back = Vector3.ProjectOnPlane(toViewer, fingers).normalized;
            turn = Quaternion.LookRotation(Vector3.Cross(back, -fingers), -fingers);
        }
        // Am Drehregler sitzen die Knöchel tiefer, damit die Hand unter dem Napf bleibt
        Vector3 joints = middle
                + (right * ((turningDial ? 1.35f : 1) * cfg.pinchBack)
                    - up * ((turningDial ? 1.35f : 2.1f) * cfg.pinchBack)
                    + toViewer * (.7f * cfg.pinchBack)) * size,
            elbow = joints - turn * ((index + thumb) * (.5f * scale));
        // Die gesamte Hand versetzen, nicht nur einzelne Grundgelenke.
        Vector3 nearest = joints - toViewer * (.055f * size);
        elbow += InFront(nearest) - nearest;
        parent = Matrix4x4.TRS(elbow, turn, Vector3.one * scale);
        Matrix4x4 hand = parent;
        Part(UpperModels[look], 0, UpperArm, 0, 0, 0);
        Part(GripPalm[look], 0, 0, 0, 0, 0);
        CurledFingers(look, hand, grown, toViewer);
        PinchFinger(look, hand.MultiplyPoint3x4(index), pinchIndexAt, .046f * size, .040f * size,
            turningDial ? up - right * .5f + toViewer * .4f : toViewer + (right + up) * .2f, back, size);
        PinchFinger(look, hand.MultiplyPoint3x4(thumb), pinchThumbAt, .042f * size, .036f * size,
            turningDial ? right - up * .4f + toViewer * .4f : toViewer * .6f - right, back, size * 1.12f, true);
    }

    static readonly string[] GripPalm = { "grippalm00", "grippalm01", "grippalm10", "grippalm11" };

    // Mittel-, Ringfinger und kleiner Finger: Grundgelenk im Handraum und Längen der drei Glieder
    static readonly (Vector3 at, float a, float b, float c)[] CurlFingers =
    {
        (new Vector3(.005f, -.329f, .0115f), .043f, .030f, .026f),
        (new Vector3(.004f, -.326f, -.0115f), .040f, .027f, .025f),
        (new Vector3(.001f, -.318f, -.0335f), .033f, .021f, .022f),
    };

    /// <summary>Schiebt einen Punkt vor das Display: Kein Finger taucht in die Tafel.</summary>
    Vector3 InFront(Vector3 spot)
    {
        Vector3 toViewer = -menuPlane.MultiplyVector(Vector3.forward).normalized,
            on = menuPlane.MultiplyPoint3x4(Vector3.zero);
        float gap = Vector3.Dot(spot - on, toViewer),
            least = MenuLift + Max(.012f, cfg.handGap) * menuTall;
        return gap < least ? spot + toViewer * (least - gap) : spot;
    }

    /// <summary>Die drei übrigen Finger beugen sich Glied für Glied zur Handfläche (-x) und hängen an der Hand.</summary>
    void CurledFingers(int look, Matrix4x4 hand, float grown, Vector3 toViewer)
    {
        for (int i = 0; i < CurlFingers.Length; i++)
        {
            var (at, a, b, c) = CurlFingers[i];
            float bend = i == 0 ? cfg.curlMiddle : i == 1 ? cfg.curlRing : cfg.curlLittle;
            Vector3 joint = hand.MultiplyPoint3x4(new Vector3(at.x * grown, -.262f + (at.y + .262f) * grown, at.z * grown));
            float angle = 0;
            for (int part = 0; part < 3; part++)
            {
                angle += bend * (part == 1 ? 1.2f : 1) * Mathf.Deg2Rad;
                float length = (part == 0 ? a : part == 1 ? b : c) * grown * hand.lossyScale.x;
                Vector3 way = hand.MultiplyVector(new Vector3(-Sin(angle), -Cos(angle), 0)).normalized,
                    end = InFront(joint + way * length),
                    along = (end - joint).normalized,
                    nail = Vector3.ProjectOnPlane(hand.MultiplyVector(new Vector3(Cos(angle), -Sin(angle), 0)), along).normalized;
                float thick = grown * hand.lossyScale.x;
                ExtraPiece(
                    part == 2 ? PinchTip[look] : PinchSegment[look],
                    joint,
                    Quaternion.LookRotation(Vector3.Cross(nail, -along), -along),
                    new Vector3(thick, (end - joint).magnitude / .04f, thick)
                );
                joint = end;
            }
        }
    }

    /// <summary>Zwei Glieder vom Grundgelenk zur Kuppe. bend: dorthin knickt das Mittelgelenk, nail: Seite des Nagels.</summary>
    void PinchFinger(int look, Vector3 from, Vector3 to, float first, float second, Vector3 bend, Vector3 nail, float thick, bool isThumb = false)
    {
        to = InFront(to);
        float flex = isThumb ? cfg.dialThumbBend : cfg.dialIndexBend;
        if (touchKind == TouchDrag)
        {
            if (isThumb)
                bend = Quaternion.AngleAxis(cfg.thumbPose, (to - from).normalized) * bend;
            float chord = Sqrt(first * first + second * second + 2 * first * second * Cos(flex * Mathf.Deg2Rad));
            float fit = Max(.001f, Vector3.Distance(from, to)) / Max(.0001f, chord);
            first *= fit;
            second *= fit;
        }
        Vector3 way = to - from;
        float far = Max(.0001f, way.magnitude),
            stretch = Max(1, far / ((first + second) * .98f)); // reicht es nicht, streckt sich der Finger
        first *= stretch;
        second *= stretch;
        way /= far;
        float near = Mathf.Clamp((first * first + far * far - second * second) / (2 * first * far), -1, 1);
        Vector3 knee = from + way * (first * near)
            + Vector3.ProjectOnPlane(bend, way).normalized * (first * Sqrt(1 - near * near));
        knee = InFront(knee);
        void Segment(string model, Vector3 a, Vector3 b)
        {
            Vector3 along = (b - a).normalized,
                side = Vector3.ProjectOnPlane(nail, along).normalized;
            // Modell: .04 lang entlang -y, der Nagel liegt bei +x
            ExtraPiece(
                model,
                a,
                Quaternion.LookRotation(Vector3.Cross(side, -along), -along),
                new Vector3(thick, (b - a).magnitude / .04f, thick)
            );
        }
        Segment(PinchSegment[look], from, knee);
        // Die Kuppe endet genau am Berührpunkt
        Segment(PinchTip[look], knee, to);
    }
}
