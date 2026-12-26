using System.Collections.Generic;
using UnityEngine;

// Speicherterminal am Flugzeugwrack: Platz, Hindernis, Bedienung und Funken. Nur hier wird die Spielsession
// gespeichert (SaveSession), so oft man möchte. Gezeichnet wird es in Rendering/Fernlicht.TerminalRendering.cs,
// Datum und Uhrzeit kommen aus Core/Fernlicht.SaveTime.cs.
public sealed partial class Fernlicht
{
    const float WreckX = -7, // Lage des Wracks wie in BuildHulls und DrawScene
        WreckZ = 9,
        WreckTurn = 2.6f;
    const float TerminalHalf = 1.25f, // halbe Breite des Rahmens bei Größe 1, passend zu Blender
        TerminalLow = .97f, // Unterkante unter der Mitte
        TerminalHigh = .85f; // Oberkante über der Mitte
    const float PressSeconds = .42f, // der Knopf federt ein und wieder aus
        ScrambleSeconds = .5f, // Ziffern springen auf die neue Zeit
        SavedSeconds = 2.2f; // so lange bestätigt die Anzeige

    Thing terminal; // Platz am Boden, a ist die Drehung
    Thing terminalHull; // sein Hindernis in solids
    readonly List<Thing> nearTerminal = new List<Thing>(); // Pflanzen und Felsen um den gewünschten Platz
    BoxCollider terminalBody; // sein Kollisionskörper
    Vector4 terminalAt; // Einstellwerte, für die Platz und Hindernis zuletzt berechnet wurden
    float terminalSaved = 99; // Sekunden seit der letzten Speicherung an diesem Terminal
    float sparkTimer = 1.5f; // Zeit bis zum nächsten Funkenschlag
    float sparkFlash; // Aufblitzen an der Bruchstelle, 1 bis 0
    Vector3 sparkAt; // Ort des letzten Funkenschlags
    int sparkSlot; // nächster freier Funke
    const int SparkCount = 40; // so viele Funken fliegen höchstens gleichzeitig
    readonly Spark[] sparks = new Spark[SparkCount];

    struct Spark
    {
        public Vector3 at;
        public Vector3 speed;
        public float ttl;
        public float span; // Lebensdauer am Anfang
    }

    /// <summary>Stellt das Terminal ans Wrack. Läuft in Layout, verbraucht keinen Zufall des Seeds.</summary>
    void PlaceTerminal()
    {
        terminal = Spot(0, 0, 0);
        terminal.id = "terminal";
        Box("terminal", 0, 0, 0, 1, 1, 1, 0);
        terminalHull = solids[solids.Count - 1];
        terminalBody = null;
        MoveTerminal();
    }

    static Vector4 TerminalSettings(Tuning t) =>
        new Vector4(t.termSide, t.termAhead, t.termHeight, t.termSize);

    /// <summary>
    /// Sucht den Platz nach den Einstellwerten. Sie beschreiben einen Punkt neben der Nase des Wracks. Steht dort in
    /// dieser Welt ein Baum oder Fels, rückt das Terminal so wenig wie möglich zur Seite.
    /// </summary>
    void MoveTerminal()
    {
        terminalAt = TerminalSettings(cfg);
        float ca = Cos(WreckTurn),
            sa = Sin(WreckTurn);
        // Die Startseite des Wracks liegt auf seiner negativen x-Achse
        float wantX = WreckX - ca * cfg.termSide + sa * cfg.termAhead,
            wantZ = WreckZ + sa * cfg.termSide + ca * cfg.termAhead;
        // Nur was in der Nähe steht, kann stören
        nearTerminal.Clear();
        foreach (Thing p in props)
            if (Abs(p.x - wantX) < 9 && Abs(p.z - wantZ) < 9 && p.id[0] != 'g' && p.id != "cloud" && p.id != "peak")
                nearTerminal.Add(p);
        float best = 1e9f;
        for (int ring = 0; ring <= 8; ring++)
        for (int step = 0; step < (ring == 0 ? 1 : 12); step++)
        {
            float a = wantX + ring * .45f * Sin(step * .5235988f),
                c = wantZ + ring * .45f * Cos(step * .5235988f);
            float cost = ring * .45f + 4 * TerminalTrouble(a, c) + 6 * Abs(H(a, c) - H(0, 0));
            if (cost >= best - .001f)
                continue;
            best = cost;
            terminal.x = a;
            terminal.z = c;
        }
        terminal.y = Max(H(terminal.x, terminal.z), -.9f);
        // Die Vorderseite (-z) schaut zum Startpunkt der Figur
        terminal.a = Atan2(terminal.x, terminal.z);
        terminal.s = cfg.termSize;

        Thing o = terminalHull;
        MoveSolid(o, terminal.x, terminal.z);
        o.y = terminal.y + cfg.termHeight - TerminalLow * cfg.termSize;
        o.top = terminal.y + cfg.termHeight + TerminalHigh * cfg.termSize;
        o.a = terminal.a;
        o.ca = Cos(o.a);
        o.sa = Sin(o.a);
        o.rx = TerminalHalf * cfg.termSize;
        o.rz = .24f * cfg.termSize;
        o.r = Dist(o.rx, o.rz);
        gridStale = true;
        if (!terminalBody)
            return;
        terminalBody.transform.SetPositionAndRotation(
            new Vector3(o.x, (o.y + o.top) * .5f, o.z),
            Quaternion.Euler(0, o.a * Mathf.Rad2Deg, 0)
        );
        terminalBody.size = new Vector3(2 * o.rx, o.top - o.y, 2 * o.rz);
    }

    /// <summary>
    /// Wie sehr ein Platz stört: Hindernisse, Bäume und Pflanzen am Terminal und davor, wo die Figur steht, dazu die
    /// Nähe zum Startpunkt. 0 heißt frei.
    /// </summary>
    float TerminalTrouble(float a, float c)
    {
        float away = Dist(a, c),
            trouble = Max(0, 4.2f - away) * 2;
        float ahead = Max(.1f, away),
            frontX = -a / ahead,
            frontZ = -c / ahead; // zum Startpunkt
        // Drei Kreise über die Breite des Rahmens und zwei davor
        for (int i = 0; i < 5; i++)
        {
            float side = i < 3 ? (i - 1) * .82f : 0,
                front = i < 3 ? 0 : (i - 2) * 1.05f,
                room = i < 3 ? .5f : .7f;
            float px = a - frontZ * side + frontX * front,
                pz = c + frontX * side + frontZ * front;
            foreach (Thing o in solids)
            {
                if (o == terminalHull || Abs(px - o.x) > o.r + room || Abs(pz - o.z) > o.r + room)
                    continue;
                float ax = (px - o.x) * o.ca - (pz - o.z) * o.sa,
                    az = (px - o.x) * o.sa + (pz - o.z) * o.ca;
                float gap = Dist(
                    ax - Mathf.Clamp(ax, -o.rx, o.rx),
                    az - Mathf.Clamp(az, -o.rz, o.rz)
                );
                trouble += Max(0, room - gap) * 3;
            }
            foreach (Thing p in nearTerminal)
            {
                float reach = room + Max(p.r, .45f * p.s);
                trouble += Max(0, reach - Dist(px - p.x, pz - p.z));
            }
        }
        // Kein Baum zwischen Startpunkt und Terminal
        foreach (Thing tree in rocks)
        {
            float along = Mathf.Clamp(tree.x * -frontX + tree.z * -frontZ, 0, away);
            trouble += Max(
                0,
                tree.r + .35f - Dist(tree.x + frontX * along, tree.z + frontZ * along)
            );
        }
        return trouble;
    }

    /// <summary>Lage des schwebenden Rahmens in diesem Augenblick.</summary>
    Matrix4x4 TerminalPose()
    {
        float t = clock * cfg.termSpeed,
            sway = cfg.termSway,
            wobble = cfg.termWobble * Mathf.Deg2Rad;
        var place = new Vector3(
            terminal.x + .4f * sway * Sin(t * .53f + 2),
            terminal.y + cfg.termHeight + sway * (.7f * Sin(t * 1.07f) + .3f * Sin(t * 1.9f + 1.3f)),
            terminal.z + .4f * sway * Sin(t * .61f)
        );
        float kick = Curve(sparkFlash) * wobble * .25f; // ein Funkenschlag lässt es zucken
        return Matrix4x4.TRS(
            place,
            Rotation(
                terminal.a + wobble * .8f * Sin(t * .47f + .6f),
                -cfg.termLean * Mathf.Deg2Rad + wobble * .6f * Sin(t * .83f + 2.1f),
                -cfg.termRoll * Mathf.Deg2Rad + wobble * Sin(t * .71f) + kick
            ),
            Vector3.one * cfg.termSize
        );
    }

    /// <summary>Lage des Knopfs. Er schwebt eigenständig vor dem Rahmen.</summary>
    Matrix4x4 KeyPose()
    {
        float t = clock * cfg.termSpeed,
            sway = cfg.termKeySway,
            press = KeyPress();
        Vector3 rest = TerminalPose()
            .MultiplyPoint3x4(new Vector3(cfg.termKeySide, cfg.termKeyHeight, -cfg.termKeyFront));
        rest +=
            new Vector3(.35f * Sin(t * 1.13f + 4), Sin(t * 1.61f + .7f), .35f * Sin(t * .9f)) * sway;
        rest += new Vector3(Sin(terminal.a), 0, Cos(terminal.a)) * (.13f * press); // zum Rahmen hin
        return Matrix4x4.TRS(
            rest,
            Rotation(
                terminal.a + 1.7f * sway * Sin(t * .77f),
                -.10f + 1.2f * sway * Sin(t * 1.27f + 1),
                1.5f * sway * Sin(t * 1.03f + 2)
            ),
            Vector3.one * (cfg.termKeySize / .4f * (1 - .16f * press))
        );
    }

    /// <summary>Wie weit der Knopf eingedrückt ist, 0 bis 1.</summary>
    float KeyPress() =>
        terminalSaved >= PressSeconds
            ? 0
            : Sat(terminalSaved * 14) * (1 - Curve(Sat(terminalSaved / PressSeconds * 1.3f - .3f)));

    /// <summary>Bietet das Speichern an, wenn nichts anderes in Reichweite ist oder der Knopf näher liegt.</summary>
    void OfferTerminal()
    {
        if (state != StatePlaying || terminal == null)
            return;
        Vector3 key = KeyPose().GetColumn(3);
        float away = D(key.x, key.z);
        // Der gedrückte Knopf weicht zurück und darf dabei nicht aus der Reichweite rutschen
        float reach = cfg.termReach + (terminalSaved < PressSeconds ? .3f : 0);
        if (away > reach || Abs(terminal.y - y) > 2.5f)
            return;
        if (action != ActionNone && (action != ActionStation || D(promptX, promptZ) < away))
            return;
        // Von hinten steht der Rahmen im Weg
        if (Segment(x, y + 1.33f, z, key.x - x, key.y - y - 1.33f, key.z - z, .013f, false) < .874f)
            return;
        action = ActionSave;
        promptX = key.x;
        promptY = key.y + cfg.termKeySize * .5f + .22f;
        promptZ = key.z;
    }

    /// <summary>Speichert die Spielsession. Aufgerufen nur aus Interact, wenn die Figur am Terminal steht.</summary>
    void UseTerminal()
    {
        dir = Atan2(promptX - x, promptZ - z);
        SaveSession();
        terminalSaved = 0;
        holoShown = -1; // die Anzeige sofort neu schreiben
        Vector3 key = KeyPose().GetColumn(3);
        SoundAt("termSave", 1.1f * cfg.termVolume, key.x, key.y, key.z);
        SparkBurst(6);
        Feedback(Txt("terminal.done"), 2.2f, false, true);
        speaker = 0;
    }

    /// <summary>Funken und Anzeigezeiten, ein Simulationsschritt.</summary>
    void TickTerminal(float dt)
    {
        if (terminal == null)
            return;
        terminalSaved = Min(99, terminalSaved + dt);
        sparkFlash = Max(0, sparkFlash - dt * 6);
        sparkTimer -= dt * cfg.termSparks / 60;
        if (sparkTimer <= 0)
        {
            sparkTimer = Rand(.25f, 1.75f);
            if (Dist(terminal.x - cx, terminal.z - cz) < cfg.termSparkSee)
            {
                SparkBurst(Mathf.RoundToInt(Rand(.6f, 1.4f) * cfg.termSparkCount));
                SoundAt(
                    "termSpark" + Whole(Rand(0, 2.999f)),
                    .5f * cfg.termVolume,
                    sparkAt.x,
                    sparkAt.y,
                    sparkAt.z
                );
            }
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            if (sparks[i].ttl <= 0)
                continue;
            sparks[i].ttl -= dt;
            sparks[i].speed.y -= 8.5f * dt;
            sparks[i].at += sparks[i].speed * dt;
            float floor = terminal.y + .02f;
            if (sparks[i].at.y < floor && sparks[i].speed.y < 0) // springt einmal flach weiter
            {
                sparks[i].at.y = floor;
                sparks[i].speed = Vector3.Scale(sparks[i].speed, new Vector3(.5f, -.35f, .5f));
            }
        }
    }

    /// <summary>Lässt Funken aus der abgerissenen Ecke oder einem Kabelende springen.</summary>
    void SparkBurst(int count)
    {
        Matrix4x4 pose = TerminalPose();
        // Drei von fünf aus der Bruchstelle, sonst aus den beiden losen Kabeln
        int source = Whole(Rand(0, 4.999f));
        Vector3 from =
            source < 3 ? new Vector3(Rand(.72f, 1.05f), Rand(.25f, .62f), -.08f)
            : source == 3 ? CableEnd(0)
            : CableEnd(2);
        sparkAt = pose.MultiplyPoint3x4(from);
        sparkFlash = 1;
        Vector3 outward = pose.MultiplyVector(
            source < 3 ? new Vector3(.7f, .55f, -.7f) : new Vector3(0, -.3f, -.5f)
        );
        for (int i = 0; i < count; i++)
        {
            Spark s;
            s.at = sparkAt;
            s.speed =
                outward * Rand(.6f, 2.2f)
                + new Vector3(Rand(-1.4f, 1.4f), Rand(-.4f, 2.2f), Rand(-1.4f, 1.4f));
            s.ttl = s.span = Rand(.28f, .85f);
            sparks[sparkSlot] = s;
            sparkSlot = (sparkSlot + 1) % sparks.Length;
        }
    }

    /// <summary>Schaltflächen und Stand auf der Debug-Seite. Speichern kann man auch hier nicht.</summary>
    void DrawTerminalTools()
    {
        ToolNote(
            savedAt == null
                ? (sessionStored ? "Saved with an older version, time unknown." : "Nothing saved yet.")
                : "Last save (UTC): " + StampOf(savedAt.Value)
        );
        DrawGrid(
            ("Go to terminal", false, GoToTerminal),
            ("Spark now", false, () => SparkBurst(12)),
            ("Preview saving", false, () => terminalSaved = 0)
        );
        // Der Hinweis hält Abstand zum ersten Regler, sonst springt das Steuerkreuz von der mittleren Schaltfläche dorthin
        ToolNote("Saving works only at the terminal itself. Trees and rocks can shift its place a little.");
    }

    /// <summary>Stellt die Figur vor das Terminal, mit Blick darauf.</summary>
    void GoToTerminal()
    {
        float gap = 2.3f + cfg.termSize * .4f;
        WarpTo(terminal.x - Sin(terminal.a) * gap, terminal.z - Cos(terminal.a) * gap, 0);
        yaw = dir = terminal.a;
        pitch = .12f;
    }
}
