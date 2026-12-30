using UnityEngine;

// Drehregler statt Touch-Schieber: Ändert sich ein Schieberegler der Optionen, saugt die Figur einen Regler mit
// Saugnapf an den rechten Rand der Tafel und dreht ihn je Schritt weiter, rechtsherum für größere Werte. Jeder Schritt
// knarrt. Modelle: Blender/build_menu_touch.py, fehlende zeichnet Put nicht. Regler: Debug-Seite Menu Dial.
public sealed partial class Fernlicht
{
    // dialSuction: Saugnapf mit Stiel, Vorderseite +z, Drehpunkt Mitte der Achse. dialArm: Stab mit Drehpunkt im Griff
    const string DialKnobModel = "dialSuction";
    const string DialArmModel = "dialArm";
    const string DialHandleModel = "dialHandle";
    const string DialClip = "dialRatchet";

    const float DialKnobWidth = .048f; // Breite des Knopfs im Modell (m)
    static readonly Vector3 DialSeat = new Vector3(.066f, 0, .014f); // Platz des Knopfs im Arm, wie DIAL_SEAT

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

    /// <summary>Mitte des Knopfs, rechts neben dem Fenster und immer im Bild.</summary>
    Vector2 KnobPlace() =>
        new Vector2(
            Min(menuWindow.xMax + dialPixel * cfg.dialOut, ScreenW - dialPixel * 1.6f),
            Mathf.Clamp(dialRow, dialPixel, Max(dialPixel, ScreenH - dialPixel))
        );

    /// <summary>Griff des Arms, dort fasst die Hand an. dialGrip schiebt die Fingerkuppe neben den Stiel, damit sie nicht im Arm steckt.</summary>
    Vector2 KnobGrip() =>
        KnobPlace() + new Vector2((DialSeat.x / DialKnobWidth + cfg.dialGrip) * dialPixel, 0);

    /// <summary>Ansaugen, Schritte und Knarren in echter Zeit, einmal je Bild aus TickTouch.</summary>
    void TickDial(float dt)
    {
        if (state != StatePaused)
        {
            dialHold = dialStick = dialTravel = 0;
            dialPending = 0;
            return;
        }
        dialClickWait -= dt;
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
        if (dialPending != 0 && dialStick >= 1 && dialClickWait <= 0)
        {
            int way = dialPending > 0 ? 1 : -1;
            dialPending -= way;
            dialAngle = Mathf.Repeat(dialAngle + way * cfg.dialStepAngle, 360);
            dialClickWait = cfg.dialClickGap;
            dialKick = 1;
            dialClicks++;
            Sound(DialClip, cfg.dialVolume);
        }
        // Mit "Reduce camera motion" springt der Knopf ohne Zwischenbilder
        dialSeen = mild ? dialAngle : Mathf.MoveTowardsAngle(dialSeen, dialAngle, dt * 900);
        if (touchKind == TouchDrag)
            touchTo = KnobGrip() + new Vector2(0, mild ? 0 : dialKick * dialPixel * .08f);
    }

    /// <summary>Arm mit Saugnapf und Knopf auf der Tafel.</summary>
    void DrawDial(float shown)
    {
        if (shown < .97f || dialStick <= 0 || cfg.dialShow < .5f || quitAsk || numberOpen)
            return;
        float size = dialPixel * menuTall / ScreenH / DialKnobWidth,
            away = mild ? 0 : 1 - Curve(dialStick); // Anflug von rechts vorne
        // Vorderseite der Modelle ist +z, zum Betrachter gedreht zeigt ihr +x zur Tafel
        Quaternion face = menuPlane.rotation * Quaternion.Euler(0, 180, 0);
        // Der neue Saugnapf liegt flach auf der Tafel (z = +.004 im Modell), der Griff sitzt dahinter
        Vector3 grip =
            MenuWorld(KnobPlace(), -.004f * size)
            + face * new Vector3(-DialSeat.x * size - away * .12f, 0, away * .05f);
        Matrix4x4 before = parent;
        renderingPlayer = true;
        parent = Matrix4x4.TRS(grip, face, Vector3.one * size);
        Put(DialArmModel, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = Matrix4x4.TRS(
            grip + face * (DialSeat * size),
            face * Quaternion.Euler(0, 0, dialSeen),
            Vector3.one * size
        );
        Put(DialKnobModel, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        // Griff des Saugnapfs, dreht mit dem Napf; dort fasst die Hand an
        parent = Matrix4x4.TRS(
            grip + face * ((DialSeat + new Vector3(0, 0, .025f)) * size),
            face * Quaternion.Euler(0, 0, dialSeen),
            Vector3.one * size
        );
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
    }
}
