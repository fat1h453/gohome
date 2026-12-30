using System.Collections.Generic;
using UnityEngine;

// Sitzplätze der Papageien und Glühwürmchen auf der Figur, abgeleitet aus den gezeichneten Modellen.
//
// Jeder Vogel wird rechnerisch von oben auf die Punkte von Jacke, Kopf, Frisur oder Kapuze, Rückengerät und Oberarmen
// abgesenkt, bis seine Unterseite den ersten Punkt berührt. So passt der Platz für beide Körperformen, beide Anzüge und
// jede Frisur. Neu gerechnet wird nur, wenn sich davon etwas ändert. Der Platz hängt fest am Oberkörper, am Kopf oder am
// Rückengerät und geht deshalb beim Ducken, Gehen und Umschauen ohne Abstand und ohne Einsinken mit.
public sealed partial class Fernlicht
{
    /// <summary>Körperteil, an dem ein Platz hängt.</summary>
    enum LandOn
    {
        Torso,
        Head,
        Pack,
    }

    struct LandPlaceAt
    {
        public LandOn on;
        public Vector3 at; // Ursprung des Vogelmodells im Raum des Körperteils
        public float turn; // Blickrichtung darin (rad)
    }

    readonly Dictionary<string, Vector3[]> seatShapes = new Dictionary<string, Vector3[]>(); // Punkte der Modelle, siehe LoadMeshes
    readonly LandPlaceAt[] landSeats = new LandPlaceAt[7]; // 0 Kopf, 1 und 2 Schultern, 3 und 6 Rückengerät, 4 und 5 Unterarme
    readonly LandPlaceAt[] landSpots = new LandPlaceAt[LandFlyMax]; // Glühwürmchen
    int landFit; // Kennzahl der Kleidung, für die gerechnet wurde
    float landArm = .1f; // Halbmesser des Unterarms samt Ärmel
    Matrix4x4 landHeadMatrix = Matrix4x4.identity, // Kopf im letzten Bild
        landPackMatrix = Matrix4x4.identity; // Rückengerät im letzten Bild
    readonly Vector3[] landElbows = new Vector3[2]; // Ellbogen in der Welt, zu ropeHands

    /// <summary>Von diesen Modellen bleiben die Punkte im Speicher, um Sitzplätze daraus abzuleiten.</summary>
    static bool SeatShape(string id) =>
        id is "parrot" or "polarHood" or "harness0" or "harness1" or "face00" or "face10"
        || id.Length == 8 && id.StartsWith("jacket", System.StringComparison.Ordinal)
        || id.StartsWith("locks", System.StringComparison.Ordinal)
        || id.StartsWith("newupper", System.StringComparison.Ordinal)
        || id.StartsWith("newfore", System.StringComparison.Ordinal);

    void AddShape(List<Vector3> cloud, string id, Matrix4x4 pose)
    {
        if (seatShapes.TryGetValue(id, out Vector3[] points))
            foreach (Vector3 p in points)
                cloud.Add(pose.MultiplyPoint3x4(p));
    }

    static readonly Vector3 HeadJoint = new Vector3(0, .756f, .041f); // wie in DrawHead

    /// <summary>Rechnet alle Plätze neu, sobald sich Kleidung, Frisur oder Größe geändert haben.</summary>
    void FitLanding()
    {
        int suit = coat ? 1 : 0,
            look = characterGender * 2 + suit,
            fit = Mix(Mix(Mix(Mix(17, look), ShownHair), ShoulderX), PackLift(suit));
        fit = Mix(Mix(Mix(fit, cfg.landSize), cfg.hoodHigh), cfg.packGap);
        if (fit == landFit || !seatShapes.TryGetValue("parrot", out Vector3[] bird))
            return;
        landFit = fit;

        var head = new List<Vector3>(); // im Raum des Kopfs
        AddShape(head, characterGender == 0 ? "face00" : "face10", Matrix4x4.identity);
        if (suit == 1)
            AddShape(head, "polarHood", Matrix4x4.Translate(new Vector3(0, cfg.hoodHigh, 0)));
        if (ShownHair != HairBald)
            AddShape(head, suit == 1 ? "locksHood" + ShownHair : "locks" + ShownHair + "0", Matrix4x4.identity);

        // Schulterpartie: Die Arme schwingen beim Gehen, der Kopf dreht und neigt sich
        var body = new List<Vector3>();
        AddShape(body, JacketModels[look], Matrix4x4.identity);
        for (int side = -1; side <= 1; side += 2)
            foreach (float swing in new[] { -.6f, 0, .6f })
                AddShape(
                    body,
                    UpperModels[Look(look, side)],
                    Matrix4x4.TRS(new Vector3(ShoulderX * side, ShoulderY, 0), Rotation(0, swing, .12f * side), Vector3.one)
                );
        var pack = new List<Vector3>(); // im Raum des Rückengeräts
        AddShape(pack, HarnessModels[suit], Matrix4x4.identity);
        Vector3 hover = new Vector3(0, PackLift(suit), -cfg.packGap);
        var around = new List<Vector3>(body); // alles zusammen im Raum des Oberkörpers
        foreach (Vector3 p in pack)
            around.Add(p + hover);
        foreach (float turn in new[] { -.6f, 0, .6f })
            foreach (Vector3 p in head)
                around.Add(HeadJoint + Rotation(turn, 0, 0) * p);
        var behind = new List<Vector3>(); // dasselbe aus Sicht des Rückengeräts
        foreach (Vector3 p in around)
            behind.Add(p - hover);

        float size = Max(.05f, cfg.landSize);
        landSeats[0] = Settle(LandOn.Head, bird, size, head, 0, -.01f, 0, .35f);
        for (int side = -1; side <= 1; side += 2)
            landSeats[side < 0 ? 1 : 2] = ShoulderSeat(bird, size, around, body, head, side);
        // Auf dem Rückengerät sitzen sie quer, sonst stieße der Schnabel an den Hinterkopf
        landSeats[3] = PackSeat(bird, size, behind, 1);
        landSeats[6] = PackSeat(bird, size, behind, -1);
        landSeats[4] = new LandPlaceAt { turn = 2.1f };
        landSeats[5] = new LandPlaceAt { turn = -2.1f };

        landArm = .06f;
        if (seatShapes.TryGetValue(ForeModels[look], out Vector3[] arm))
            foreach (Vector3 p in arm)
                if (p.y < -.08f && p.y > -.3f)
                    landArm = Max(landArm, Dist(p.x, p.z));
        SpreadFlies(around, head);
    }

    // Unterseite des Vogels als Raster: tiefster Punkt je Feld, längs 3 cm, quer 3 cm
    const int UnderLong = 32,
        UnderWide = 9;
    const float UnderCell = .03f;
    readonly float[] underside = new float[UnderLong * UnderWide];

    /// <summary>
    /// Senkt den Vogel an der Stelle a, c ab, bis er aufliegt. swing: so weit darf er sich dort später noch drehen (rad),
    /// auch dann liegt er frei.
    /// </summary>
    LandPlaceAt Settle(LandOn on, Vector3[] bird, float size, List<Vector3> cloud, float a, float c, float turn, float swing)
    {
        for (int i = 0; i < underside.Length; i++)
            underside[i] = 99;
        foreach (Vector3 p in bird)
        {
            int along = Whole(p.z * size / UnderCell + UnderLong * .62f),
                across = Whole(p.x * size / UnderCell + UnderWide * .5f);
            if (along < 0 || across < 0 || along >= UnderLong || across >= UnderWide)
                continue;
            int cell = along * UnderWide + across;
            underside[cell] = Min(underside[cell], p.y * size);
        }
        float high = -9;
        foreach (float extra in swing > 0 ? new[] { -swing, 0, swing } : new[] { 0f })
        {
            float sin = Sin(turn + extra),
                cos = Cos(turn + extra);
            foreach (Vector3 p in cloud)
            {
                float dx = p.x - a,
                    dz = p.z - c;
                if (Abs(dx) > .6f || Abs(dz) > .6f)
                    continue;
                float right = dx * cos - dz * sin,
                    ahead = dx * sin + dz * cos;
                int along = Whole(ahead / UnderCell + UnderLong * .62f),
                    across = Whole(right / UnderCell + UnderWide * .5f);
                if (along < 0 || across < 0 || along >= UnderLong || across >= UnderWide)
                    continue;
                float low = underside[along * UnderWide + across];
                if (low < 50)
                    high = Max(high, p.y - low);
            }
        }
        return new LandPlaceAt { on = on, at = new Vector3(a, high, c), turn = turn };
    }

    /// <summary>
    /// Schulter: von innen nach außen die erste Stelle, an der der Vogel auf der Schulter steht und nicht an Kopf, Haaren
    /// oder Rückengerät hängt. Unter der weiten Kapuze gibt es keine, dann sitzt er seitlich oben auf ihr.
    /// </summary>
    LandPlaceAt ShoulderSeat(Vector3[] bird, float size, List<Vector3> cloud, List<Vector3> body, List<Vector3> head, int side)
    {
        float top = ShoulderY;
        foreach (Vector3 p in body)
            if (p.x * side > ShoulderX - .02f)
                top = Max(top, p.y);
        for (int step = 0; step <= 9; step++)
        {
            float a = side * (ShoulderX - .04f + .015f * step + cfg.landShoulderOut);
            LandPlaceAt seat = Settle(LandOn.Torso, bird, size, cloud, a, .06f, -.2f * side, .12f);
            if (seat.at.y <= top - ParrotLow * size + .045f)
                return seat;
        }
        return Settle(LandOn.Head, bird, size, head, .19f * side, -.05f, -.35f * side, .12f);
    }

    /// <summary>Rückengerät: zwei Vögel hintereinander, quer zur Figur, in entgegengesetzter Richtung.</summary>
    LandPlaceAt PackSeat(Vector3[] bird, float size, List<Vector3> cloud, int row)
    {
        var best = new LandPlaceAt { at = new Vector3(0, 99, 0) };
        for (int step = 0; step < 6; step++)
        {
            float back = (row > 0 ? -.31f : -.45f) - .015f * step;
            LandPlaceAt seat = Settle(LandOn.Pack, bird, size, cloud, .07f * row, back, 1.5707963f * row, .06f);
            if (seat.at.y < best.at.y - .02f)
                best = seat;
        }
        return best;
    }

    /// <summary>
    /// Verteilt die Glühwürmchen auf die äußerste Hülle. Für jede Richtung und Höhe zählt der am weitesten außen liegende
    /// Punkt von Kleidung, Frisur und Gerät, der Leuchtpunkt sitzt knapp darüber.
    /// </summary>
    void SpreadFlies(List<Vector3> body, List<Vector3> head)
    {
        for (int i = 0; i < LandFlyMax; i++)
        {
            bool top = i % 5 < 2; // zwei von fünf auf Kopf und Haar
            float spin = i * 2.39996f,
                up = Loop(i * .618034f + .31f, 1);
            Vector3 way,
                core;
            List<Vector3> cloud;
            if (top)
            {
                // Obere Kugelhälfte, das Gesicht bleibt frei
                float rise = Lerp(.05f, 1.35f, up),
                    round = .9f + 4.48f * Loop(i * .754877f, 1); // von .9 bis 5.4 rad, vorne ist 0
                way = new Vector3(Sin(round) * Cos(rise), Sin(rise), Cos(round) * Cos(rise));
                core = Vector3.up * .06f;
                cloud = head;
            }
            else
            {
                // Vorne und hinten am Rumpf. An den Seiten schwingen die Arme vorbei
                float round = (i % 2 == 0 ? 0 : 3.1415927f) + .75f * Sin(spin);
                way = new Vector3(Sin(round), 0, Cos(round));
                core = new Vector3(0, Lerp(-.08f, .46f, up), 0);
                cloud = body;
            }
            float far = .05f;
            Vector3 skin = way * far;
            foreach (Vector3 p in cloud)
            {
                Vector3 off = p - core;
                float along = Vector3.Dot(off, way);
                if (along > far && (off - way * along).sqrMagnitude < .04f * .04f)
                    (far, skin) = (along, off);
            }
            landSpots[i] = new LandPlaceAt { on = top ? LandOn.Head : LandOn.Torso, at = core + skin, turn = Atan2(way.x, way.z) };
        }
    }

    Matrix4x4 LandFrame(LandOn on) =>
        on == LandOn.Head ? landHeadMatrix
        : on == LandOn.Pack ? landPackMatrix
        : torsoMatrix;

    /// <summary>Lage des sitzenden Papageis i in der Welt, ohne Größe.</summary>
    Matrix4x4 LandSeat(int i)
    {
        FitLanding();
        LandPlaceAt seat = landSeats[i];
        float restless = Curve(Sat(Sin(clock * .5f + i * 2) * 3));
        if (i == 4 || i == 5)
        {
            // Auf dem waagerecht gehaltenen Unterarm, mit dem Blick zur Figur
            Vector3 elbow = landElbows[i - 4],
                hand = ropeHands[i - 4],
                front = torsoMatrix.GetColumn(2);
            Vector3 at = Vector3.Lerp(elbow, hand, cfg.landArmPlace) + Vector3.up * (landArm - ParrotLow * cfg.landSize + cfg.landLift);
            return Matrix4x4.TRS(at, Rotation(Atan2(front.x, front.z) + seat.turn + .3f * restless, 0, 0), Vector3.one);
        }
        float wander = i == 0 ? .35f : i < 3 ? .15f : .06f;
        return LandFrame(seat.on)
            * Matrix4x4.TRS(seat.at + Vector3.up * cfg.landLift, Rotation(seat.turn + wander * (2 * restless - 1), 0, 0), Vector3.one);
    }

    const float ParrotLow = -.093f; // Fußsohle im Modell

    /// <summary>Sitzt ein Vogel auf dem Unterarm oder ist er im Anflug, hält die Figur ihn wie ein Falkner.</summary>
    void PosePerch()
    {
        for (int k = 0; k < 2; k++)
        {
            float hold = Curve(Sat(landBird[4 + k] * 2.5f));
            if (hold <= 0)
                continue;
            Arm arm = arms[k];
            const float swing = -.3f;
            arm.swing.Aim(swing, hold);
            // Der Unterarm bleibt waagerecht, auch wenn sich die Figur beim Ducken vorbeugt
            arm.elbow.Aim(-1.5f - swing - torsoLean.goal, hold);
            arm.spread.Aim(.2f, hold);
        }
    }

    /// <summary>Mit einem Gegenstand in der Hand landet auf diesem Arm keiner.</summary>
    bool PerchFree(int i) => i < 4 || i > 5 || i == 4 && !ShieldRaised || i == 5 && HeldNow == 0;
}
