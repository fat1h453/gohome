using UnityEngine;

// Drehregler statt Touch-Schieber: Ändert sich ein Schieberegler der Optionen, ploppt ein Saugnapf seitlich an den
// rechten Bildschirmrand, Saugfläche zum Rand. Daumen- und Zeigefingerkuppe drehen das Rädchen an seinem Ende wie ein
// Mini-Drehteil, rechtsherum für größere Werte. Jeder Schritt knarrt. Modelle: Blender/build_menu_touch.py, fehlende
// zeichnet Put nicht. Regler: Debug-Seite Menu Dial.
public sealed partial class Fernlicht
{
    // Beide Modelle haben den Ursprung in der Mitte des Saugrands, Achse = x, Stiel und Rädchen wachsen nach +x
    const string DialKnobModel = "dialSuction";
    const string DialHandleModel = "dialHandle";
    const string DialClip = "dialRatchet";
    const string PlopClip = "dialPlop";

    const float DialKnobWidth = .048f; // Durchmesser des Saugrands im Modell (m)
    const float DialReach = .040f, // Saugfläche bis Mitte Rädchen
        DialWheel = .0115f; // Radius des Rädchens

    float dialLanded = 9; // Sekunden seit dem Plopp
    int dialWay = 1; // Richtung des letzten Schritts
    float dialHold; // so lange bleibt der Regler noch haften (s)
    float dialStick; // 0 = weg, 1 = angesaugt
    float dialRow; // Höhe der Zeile in Bildpunkten der Optionen
    float dialPixel; // Breite des Knopfs in Bildpunkten
    float dialTravel; // noch nicht als Schritt gezählter Weg, Anteil des Reglerbereichs
    int dialPending; // Schritte, die noch zu drehen sind
    float dialClickWait; // Zeit bis zum nächsten Schritt (s)
    float dialAngle, // Ziel in Grad, + = rechtsherum
        dialSeen; // gezeichnete Drehung
    float dialKick; // Ruck der Hand nach einem Schritt, 1 bis 0
    int dialClicks; // Schritte seit dem Start, für Prüfungen

    /// <summary>Ein Regler hat sich um change (Anteil seines Bereichs) geändert.</summary>
    void DialTurn(Rect area, float change)
    {
        if (!menuCapture && !menuTouching || change == 0)
            return;
        float unit = Max(.5f, cfg.dialValueStep) * .01f;
        dialTravel += change;
        int steps = Mathf.RoundToInt(dialTravel / unit);
        if (steps == 0 && dialHold <= 0)
            steps = change > 0 ? 1 : -1; // beim Ansaugen mindestens ein Schritt
        dialTravel -= steps * unit;
        if (steps != 0 && dialPending != 0 && steps > 0 != dialPending > 0)
            dialPending = 0;
        dialPending = Mathf.Clamp(dialPending + steps, -6, 6);
        dialRow = area.center.y;
        dialPixel = cfg.dialSize * Unit;
        dialHold = Max(.2f, cfg.dialKeep);
        if (cfg.dialShow >= .5f)
            ShowTouch(TouchDrag, KnobGrip(), KnobGrip());
    }

    /// <summary>Platz neben dem Fenster auf der Höhe der Zeile, in Bildpunkten der Optionen.</summary>
    Vector2 KnobPlace() =>
        new Vector2(menuWindow.xMax + dialPixel, Mathf.Clamp(dialRow, dialPixel, Max(dialPixel, ScreenH - dialPixel)));

    /// <summary>Mitte des Rädchens, dort fassen Daumen und Zeigefinger an.</summary>
    Vector2 KnobGrip() => KnobPlace() - new Vector2(DialReach / DialKnobWidth * dialPixel, 0);

    /// <summary>Vergrößerung der Modelle gegenüber ihren Maßen.</summary>
    // +x der Modelle zeigt vom rechten Bildrand weg, die Gummiseite liegt damit plan am Rand
    Quaternion DialFace => viewCamera.transform.rotation * Quaternion.Euler(0, 180 + cfg.dialTwist, 0);

    float DialSize => dialPixel * menuTall / ScreenH / DialKnobWidth;

    /// <summary>
    /// Mitte des Saugrands in der Welt: auf der Höhe der Zeile, am rechten Rand des Bildes. Die Tafel reicht nicht bis
    /// dorthin, deshalb trifft ein Sichtstrahl ihre verlängerte Ebene. Die Achse steht um den Napfradius davor.
    /// </summary>
    Vector3 DialAnchor
    {
        get
        {
            Vector3 beside = MenuWorld(KnobPlace(), -DialKnobWidth * .5f * DialSize);
            float high = viewCamera.WorldToViewportPoint(beside).y;
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(1 - cfg.dialOut, high, 0));
            var plane = new Plane(menuPlane.MultiplyVector(Vector3.forward).normalized, beside);
            return plane.Raycast(ray, out float far) ? ray.GetPoint(far) : beside;
        }
    }

    /// <summary>Mitte zwischen den Kuppen und ihr halber Abstand. Beim Schritt rollen die Kuppen gegeneinander.</summary>
    void DialFingers(out Vector3 index, out Vector3 thumb)
    {
        float size = DialSize,
            apart = (DialWheel + cfg.dialGrip * DialKnobWidth * .5f) * size,
            roll = mild ? 0 : Sin(dialKick * 3.1415927f) * DialWheel * size * cfg.dialRoll * dialWay;
        Vector3 middle = DialAnchor + DialFace * new Vector3(DialReach * size, 0, 0),
            up = menuPlane.MultiplyVector(Vector3.up).normalized,
            toViewer = -menuPlane.MultiplyVector(Vector3.forward).normalized;
        index = middle + up * apart + toViewer * roll;
        thumb = middle - up * apart - toViewer * roll;
    }

    /// <summary>Ansaugen, Schritte und Knarren in echter Zeit, einmal je Bild aus TickTouch.</summary>
    void TickDial(float dt)
    {
        if (state != StatePaused)
        {
            dialHold = dialStick = dialTravel = 0;
            dialPending = 0;
            dialLanded = 9;
            return;
        }
        dialClickWait -= dt;
        dialLanded += dt;
        float stuck = dialStick;
        dialKick = Max(0, dialKick - dt * 9);
        if (dialPending != 0)
            dialHold = Max(dialHold, Max(.2f, cfg.dialKeep));
        else
            dialHold -= dt;
        dialStick = Mathf.MoveTowards(
            dialStick,
            dialHold > 0 ? 1 : 0,
            dt / Max(.01f, cfg.dialStickTime)
        );
        if (stuck < 1 && dialStick >= 1 && cfg.dialShow >= .5f)
        {
            dialLanded = 0;
            Sound(PlopClip, cfg.dialPlopVolume);
        }
        if (dialPending != 0 && dialStick >= 1 && dialClickWait <= 0)
        {
            int way = dialPending > 0 ? 1 : -1;
            dialPending -= way;
            dialWay = way;
            dialAngle = Mathf.Repeat(dialAngle + way * cfg.dialStepAngle, 360);
            dialClickWait = cfg.dialClickGap;
            dialKick = 1;
            dialClicks++;
            Sound(DialClip, cfg.dialVolume);
        }
        // Mit "Reduce camera motion" springt der Knopf ohne Zwischenbilder
        dialSeen = mild ? dialAngle : Mathf.MoveTowardsAngle(dialSeen, dialAngle, dt * 900);
        if (touchKind == TouchDrag)
            touchTo = KnobGrip();
    }

    /// <summary>Saugnapf mit Rädchen am rechten Bildschirmrand.</summary>
    void DrawDial(float shown)
    {
        if (shown < .97f || dialStick <= 0 || cfg.dialShow < .5f || quitAsk || numberOpen)
            return;
        float size = DialSize,
            away = mild ? 0 : 1 - Curve(dialStick), // Anflug von innen zum Rand
            squash = mild ? 0 : cfg.dialSquash * Mathf.Exp(-dialLanded * 14) * Cos(dialLanded * 42);
        Quaternion face = DialFace;
        Vector3 at = DialAnchor + face * new Vector3(away * .12f, 0, 0);
        // Beim Aufprall staucht sich der Napf längs und wird breiter
        var scale = new Vector3(1 - squash, 1 + squash * .6f, 1 + squash * .6f) * size;
        Matrix4x4 before = parent;
        renderingPlayer = true;
        parent = Matrix4x4.TRS(at, face, scale);
        Put(DialKnobModel, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = Matrix4x4.TRS(at, face * Quaternion.Euler(dialSeen, 0, 0), scale);
        Put(DialHandleModel, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        renderingPlayer = false;
        parent = before;
    }

    /// <summary>Erzeugt das Knarren eines Drehschritts im Speicher, es gibt dafür keine Klangdatei.</summary>
    void MakeDialSounds()
    {
        const int rate = 22050;
        var noise = new System.Random(2903); // eigener Zufall, die Welt bleibt unberührt
        var ratchet = new float[(int)(rate * .09f)];
        for (int i = 0; i < ratchet.Length; i++)
        {
            float t = i / (float)rate,
                sample = 0;
            // Die Sperrklinke springt über drei Zähne, jeder etwas leiser
            for (int k = 0; k < 3; k++)
            {
                float s = t - k * .022f;
                if (s < 0)
                    continue;
                float white = (float)noise.NextDouble() * 2 - 1;
                sample +=
                    (white * .55f + .35f * Sin(s * 6.2831853f * 2300) + .3f * Sin(s * 6.2831853f * 740))
                    * Mathf.Exp(-s * 420)
                    * (1 - .22f * k);
            }
            ratchet[i] = Mathf.Clamp(sample, -1, 1) * Sat((.09f - t) * 200);
        }
        AddClip(DialClip, ratchet, rate);
        // Plopp: ein kurzer, abfallender Ton mit etwas Luft
        var plop = new float[(int)(rate * .14f)];
        float phase = 0;
        for (int i = 0; i < plop.Length; i++)
        {
            float t = i / (float)rate;
            phase += 6.2831853f * (170 + 520 * Mathf.Exp(-t * 45)) / rate;
            plop[i] =
                Mathf.Clamp(Sin(phase) * .8f + ((float)noise.NextDouble() * 2 - 1) * .3f * Mathf.Exp(-t * 160), -1, 1)
                * Mathf.Exp(-t * 28)
                * Sat((.14f - t) * 200);
        }
        AddClip(PlopClip, plop, rate);
    }
}
