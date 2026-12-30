using UnityEngine;

// Der Zufallswürfel oben rechts in der Kabine des Kapselroboters (Modell botDie aus Blender/hero_robot.py): Nur ein Druck
// auf ihn, X oder R lässt die Figur dagegen boxen, der Würfel wirbelt auf der Stelle und bleibt auf einer Seite stehen. Dazu der Typwechsel:
// Die Figur wirbelt sehr schnell auf der Plattform, die Hand dreht am Zahnrad, mitten im Wirbel wechselt das Modell.
// Regler: Debug-Seite Robot Die.
public sealed partial class Fernlicht
{
    const float DieHalf = .15f, // halbe Kantenlänge des Modells
        DiePinLong = .205f; // Länge des Lagerzapfens im Modell

    static readonly System.Random dieDice = new System.Random(7); // eigener Zufall, die Welt bleibt unberührt

    float dieTime = 99; // Sekunden seit dem Schlag
    Quaternion dieFrom = Quaternion.identity,
        dieRest = Quaternion.identity;
    Vector3 dieAxis = Vector3.up;
    bool dieHot;
    Rect dieArea; // Fläche des Würfels im Bild, aus dem letzten gezeichneten Bild

    float genderTime = -1; // Sekunden im Typwechsel, unter 0 = keiner
    float genderLead, // so lange greift die Hand erst zum Zahnrad
        genderFrom; // Drehung vor dem Wirbel
    int genderTo;

    /// <summary>Der gewählte Typ, auch während der Wirbel ihn noch nicht zeigt.</summary>
    int ChosenGender => genderTime >= 0 ? genderTo : characterGender;

    Quaternion DieTurn
    {
        get
        {
            float t = Sat(dieTime / Max(.05f, cfg.dieSpinTime)),
                eased = 1 - (1 - t) * (1 - t);
            return t >= 1 || mild
                ? dieRest
                : Quaternion.AngleAxis(eased * 360 * Mathf.Round(cfg.dieSpinTurns), dieAxis)
                    * Quaternion.Slerp(dieFrom, dieRest, eased);
        }
    }

    /// <summary>Beim Aufprall der Hand: neue Seite oben, um eine schräge Achse dorthin gewirbelt.</summary>
    void SpinDie()
    {
        dieFrom = DieTurn;
        dieRest = Quaternion.Euler(90 * dieDice.Next(4), 90 * dieDice.Next(4), 90 * dieDice.Next(4));
        dieAxis = new Vector3(dieDice.Next(2) == 0 ? -.5f : .5f, 1, .35f).normalized;
        dieTime = 0;
    }

    void TickDie(float dt) => dieTime += dt;

    const int PunchArm = -1; // die Figur schaut zur Kamera, ihre linke Hand ist im Bild rechts

    Vector3 punchSpot; // Würfel in der Welt, aus dem letzten Bild
    float punchShoulder = 1.2f; // Höhe der Schulter über den Füßen

    /// <summary>Platz des Würfels in Roboterkoordinaten, -x liegt im Bild rechts, +z zur Kamera.</summary>
    Vector3 DieLocal => new Vector3(-cfg.dieX, cfg.dieY, cfg.dieZ);

    /// <summary>Würfel an seinem Zapfen in der oberen rechten Ecke der Kabine. Der Treffer drückt ihn nach außen.</summary>
    void DrawCabinDie(Matrix4x4 root)
    {
        if (!characterEditorOpen || launchTime >= BotSealed || portraitDash > .5f)
        {
            dieArea = new Rect();
            return;
        }
        float press = ButtonTravel * Sat((PunchReach() - .9f) * 10);
        Vector3 at = DieLocal + Vector3.left * press;
        Matrix4x4 seat = root * Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * cfg.dieSize);
        BotPiece("botDie", seat * Matrix4x4.Rotate(DieTurn));
        // Der Lagerzapfen dreht sich nicht mit, er reicht von der Würfelmitte zur Kabinenwand
        float pin = Max(.01f, cfg.diePin - press);
        BotPiece("botDiePin", root * Matrix4x4.TRS(at + Vector3.left * pin, Quaternion.identity, new Vector3(pin / DiePinLong, 1, 1)));
        if (launchTime >= 0)
        {
            dieArea = new Rect();
            return;
        }
        if (dieHot)
            DrawGlow(seat.GetColumn(3), .6f * cfg.dieSize, .5f, new Color(1, .72f, .2f));
        dieArea = ScreenArea(seat, -Vector3.one * DieHalf, Vector3.one * DieHalf);
    }

    /// <summary>Platz und Blickrichtung der Figur beim Schlag: Sie dreht sich zum Würfel und springt ihm entgegen.</summary>
    void PunchPlace(Matrix4x4 root, ref Vector3 at, ref float face)
    {
        punchSpot = root.MultiplyPoint3x4(DieLocal);
        float grab = PunchReach();
        if (grab <= 0 || launchTime >= 0 || LeverBusy || portraitDash > .5f) // nah ist der Würfel nicht im Bild
            return;
        Vector3 way = punchSpot - (at + Vector3.up * punchShoulder);
        face = Mathf.LerpAngle(face * Mathf.Rad2Deg, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Sat(grab * 1.5f)) * Mathf.Deg2Rad;
        float far = way.magnitude;
        if (far > cfg.dieReach)
            at += way / far * ((far - cfg.dieReach) * grab);
    }

    /// <summary>Schaltfläche über dem Würfel.</summary>
    void DieButton()
    {
        Rect area = dieArea;
        if (area.width <= 0)
            return;
        bool focus = Focused(area),
            hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        if (Event.current.type == EventType.Repaint)
            dieHot = focus || Hovered(area);
        if (focus)
            DrawFocus(area);
        if (!hit || LeverBusy || launchTime >= 0)
            return;
        ShowTap(area);
        RandomLookPressed();
    }

    /// <summary>Wahl des Typs: Die Figur wirbelt und verwandelt sich. Bei reduzierter Bewegung sofort.</summary>
    void ChangeGender(int gender)
    {
        if (launchTime >= 0 || gender == ChosenGender)
            return;
        genderTo = gender;
        if (mild || cfg.genderSpinTime < .05f)
        {
            genderTime = -1;
            ShowGender();
            return;
        }
        if (genderTime >= 0)
        {
            // Umentschieden: nach der Mitte des Wirbels gleich zeigen
            if (genderTime >= genderLead + .5f * cfg.genderSpinTime)
                ShowGender();
            return;
        }
        if (paintTurning != 0)
        {
            turnAngle = paintTurnBack;
            paintTurning = 0;
        }
        genderFrom = turnAngle;
        genderTime = 0;
        // in der Uhr des Wirbels gemessen: erst greift die Hand, ein laufender Schlag endet vorher
        genderLead = (cfg.botDialReach / Tempo(cfg.tempoHand) + (punchTime >= 0 ? cfg.botPunchTime / Tempo(cfg.tempoDie) : 0)) * Tempo(cfg.tempoSwirl);
    }

    void ShowGender()
    {
        if (characterGender == genderTo)
            return;
        characterGender = genderTo;
        LookChosen();
    }

    void TickGenderSpin(float dt)
    {
        if (genderTime < 0)
            return;
        genderTime += dt;
        // Die Hand bleibt am Zahnrad, auch bevor es sich dreht
        botDialHeld = Max(botDialHeld, .1f);
        float t = Sat((genderTime - genderLead) / Max(.05f, cfg.genderSpinTime));
        turnAngle = Mathf.Repeat(genderFrom + Mathf.Round(cfg.genderSpinTurns) * 2 * Mathf.PI * Smooth01(t), 2 * Mathf.PI);
        if (t >= .5f)
            ShowGender();
        if (t >= 1)
            FinishGenderSpin();
    }

    void FinishGenderSpin()
    {
        if (genderTime < 0)
            return;
        turnAngle = genderFrom;
        genderTime = -1;
        ShowGender();
    }
}
