using UnityEngine;

// Drehregler statt Touch-Schieber: Ändert sich ein Schieberegler der Optionen, ploppt ein Saugnapf seitlich an den
// rechten Terminalrand, Saugfläche zum Rand. Daumen- und Zeigefingerkuppe drehen das Rädchen an seinem Ende wie ein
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
    float dialHold; // so lange bleibt der Regler noch haften (s)
    float dialStick; // 0 = weg, 1 = angesaugt
    float dialRow; // Höhe der Zeile in Bildpunkten der Optionen
    float dialPixel; // Breite des Knopfs in Bildpunkten
    float dialTravel; // noch nicht als Schritt gezählter Weg, Anteil des Reglerbereichs
    int dialPending; // Schritte, die noch zu drehen sind
    float dialClickWait; // Zeit bis zum nächsten Schritt (s)
    float dialAngle, // Ziel in Grad, + = rechtsherum
        dialSeen; // gezeichnete Drehung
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

    // Die Gummifläche liegt links am Schaft, die Achse zeigt nach rechts.
    Vector2 KnobPlace() => new Vector2(menuWindow.xMax + cfg.dialOut * ScreenW,
        Mathf.Clamp(dialRow + cfg.dialEdgeY * Unit, menuWindow.yMin + dialPixel * .5f,
            menuWindow.yMax - dialPixel * .5f));

    Vector2 KnobGrip() => KnobPlace() + Vector2.right * (DialReach / DialKnobWidth * dialPixel);
    Quaternion DialFace => menuPlane.rotation * Quaternion.Euler(cfg.dialTwist, 0, 0);
    float DialSize => dialPixel * menuTall / ScreenH / DialKnobWidth;
    float DialSquish => mild ? 0 : cfg.dialSquash * Mathf.Exp(-dialLanded * 14) * Cos(dialLanded * 42);
    float DialLift => MenuLift + (.5f * dialPixel / ScreenH + cfg.handGap) * menuTall;
    Vector3 DialAnchor => MenuWorld(KnobPlace(), DialLift)
        + DialFace * Vector3.right * (mild ? 0 : (1 - Curve(dialStick)) * .12f);

    void DialFingers(out Vector3 index, out Vector3 thumb)
    {
        float squash = DialSquish;
        Vector3 middle = DialAnchor + DialFace * Vector3.right * (DialReach * DialSize * (1 - squash));
        // Pro Rastung umgreifen, ohne dass Zeigefinger und Daumen die Seiten wechseln.
        float angle = Mathf.DeltaAngle(dialStartAngle, dialSeen);
        float arc = mild ? 0 : Mathf.Clamp(angle * cfg.dialRoll, -52, 52);
        Vector3 radius = DialFace * Quaternion.Euler(arc, 0, 0) * Vector3.up
            * ((DialWheel * (1 + squash * .6f) + cfg.dialGrip * DialKnobWidth * .5f) * DialSize);
        index = middle + radius;
        thumb = middle - radius;
    }

    float dialStartAngle;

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
        if (Mathf.Abs(Mathf.DeltaAngle(dialSeen, dialAngle)) > .01f)
            dialHold = Max(dialHold, cfg.dialKeep);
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
            dialStartAngle = dialSeen;
            dialLanded = 0;
            Sound(PlopClip, cfg.dialPlopVolume);
        }
        bool gripping = cfg.touchShow < .5f || cfg.dialShow < .5f || touchKind != TouchDrag || touchClock >= cfg.touchReach;
        if (gripping && dialPending != 0 && dialStick >= 1 && dialClickWait <= 0
            && Mathf.Abs(Mathf.DeltaAngle(dialSeen, dialAngle)) < .01f)
        {
            int way = dialPending > 0 ? 1 : -1;
            dialPending -= way;
            dialAngle = Mathf.Repeat(dialAngle + way * cfg.dialStepAngle, 360);
            dialClickWait = cfg.dialClickGap;
            dialClicks++;
            Sound(DialClip, cfg.dialVolume);
        }
        // Mit "Reduce camera motion" springt der Knopf ohne Zwischenbilder
        float old = dialSeen;
        dialSeen = mild ? dialAngle : Mathf.MoveTowardsAngle(dialSeen, dialAngle, dt * cfg.dialSpeed);
        float change = Mathf.DeltaAngle(old, dialSeen);
        float roll = Mathf.Clamp(Mathf.DeltaAngle(dialStartAngle, old) + change, -52, 52);
        if (Abs(change) < .001f)
            roll = Mathf.MoveTowards(roll, 0, dt * cfg.dialSpeed * .5f);
        dialStartAngle = dialSeen - roll;
        if (touchKind == TouchDrag)
            touchTo = KnobGrip();
    }

    /// <summary>Saugnapf mit Rädchen am rechten Terminalrand.</summary>
    void DrawDial(float shown)
    {
        if (shown < .97f || dialStick <= 0 || cfg.dialShow < .5f || quitAsk || numberOpen)
            return;
        float size = DialSize,
            squash = DialSquish;
        Quaternion face = DialFace;
        Vector3 at = DialAnchor;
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
