using UnityEngine;

// KI-PLAN 3 und 4: Sitzhaltung kopfüber auf dem hängenden Pilotensitz des UFOs und Embryonalhaltung im Fangnetz.
// Der Sprung in die Kuppel ist ein Kopfsprung, er endet schon kopfüber. Danach schließen sich beide Sitzhälften um die
// Figur, sie folgt dann jeder Bewegung des Rumpfs. Regler: Debug-Seiten "UFO and Igloo" und "Net and Cross".
public sealed partial class Fernlicht
{
    const float BoardSeconds = 1.1f, // Sprung in die Kuppel
        AlightSeconds = 1.2f; // Sprung hinaus vor die Burg

    /// <summary>Die Figur sitzt angeschnallt im fliegenden UFO.</summary>
    bool SitsInUfo =>
        story == StoryRide
        || story == StoryHurl && storyTime > HurlLands
        || story == StoryUfoFall && !fallEnds;

    /// <summary>0 = aufrecht außerhalb, 1 = kopfüber im Sitz.</summary>
    float SeatPart =>
        SitsInUfo ? 1
        : story == StoryBoard ? Sat(storyTime / BoardSeconds)
        : story == StoryAlight ? 1 - Sat(storyTime / (.7f * AlightSeconds))
        : story == StoryHurl && hurlFlies ? Sat(1 - (HurlLands - storyTime) / .55f)
        : 0;

    /// <summary>Auf dem Gorillaplaneten steht das UFO gerade, sonst leicht gedreht.</summary>
    float UfoYaw => InRealm && StoryPlace == PlaceApes ? 0 : .3f;

    /// <summary>Lage des Rumpfs, in dem die Figur sitzt oder in den sie gerade springt.</summary>
    Matrix4x4 BoardedHull()
    {
        if (story == StoryUfoFall)
            return FallingHull();
        if (story == StoryHurl && storyTime > HurlLands)
            return HurledHull();
        Vector3 at =
            story == StoryRide ? rideAt + Vector3.up * rideHigh
            : story == StoryAlight ? rideAt
            : BoardSpot;
        return Matrix4x4.TRS(at, Rotation(UfoYaw, 0, 0), Vector3.one);
    }

    /// <summary>Pendeln des Sitzes unter der Klappe (Grad).</summary>
    float SeatSway => (SitsInUfo ? cfg.seatSway : .3f * cfg.seatSway) * Sin(clock * (SitsInUfo ? 5 : 1.1f));

    /// <summary>Hüfte der sitzenden Figur in der Welt: y zeigt nach unten zum Kopf, z nach vorne.</summary>
    Matrix4x4 SeatPose() =>
        BoardedHull()
        * Matrix4x4.TRS(Vector3.up * LidHigh, Quaternion.Euler(SeatSway, 0, 0), Vector3.one)
        * Matrix4x4.TRS(
            new Vector3(0, -cfg.seatHip * cfg.seatSize, cfg.seatFront),
            Quaternion.Euler(0, 0, 180),
            Vector3.one
        );

    /// <summary>Dreht die ganze Figur in den Sitz. a, h, c ist der Platz ihrer Füße.</summary>
    bool TurnIntoSeat(float a, float h, float c)
    {
        float part = SeatPart;
        if (part <= 0)
            return false;
        Matrix4x4 seat = SeatPose();
        var hip = new Vector3(a, h + SeatHip, c);
        Quaternion upright = Rotation(bodyFace, 0, 0),
            half = Quaternion.Euler(180, 0, 0),
            from = story == StoryHurl && !SitsInUfo ? HurlTumble() * upright : upright;
        // Der halbe Überschlag geht nach vorne. Darum schaut die Figur vorher entgegen der Sitzrichtung
        float k = Smooth01(part);
        Quaternion turn =
            Quaternion.Slerp(from, seat.rotation * Quaternion.Inverse(half), Sat(1.6f * k))
            * Quaternion.Euler(180 * k, 0, 0);
        figureTurn =
            Matrix4x4.TRS(
                Vector3.Lerp(hip, seat.GetColumn(3), k * k),
                turn,
                Vector3.one * Lerp(1, seat.lossyScale.x, k)
            ) * Matrix4x4.TRS(hip, upright, Vector3.one).inverse;
        figureMoved = true;
        return true;
    }

    /// <summary>Hände an den Armlehnen, Rücken an der Lehne, der Kopf hängt nach unten.</summary>
    void PoseUfoSeat()
    {
        float part = Smooth01(SeatPart);
        if (part <= 0)
            return;
        torsoLean.Aim(cfg.seatLean, part);
        torsoTwist.Aim(0, part);
        torsoRoll.Aim(0, part);
        headNod.Aim(cfg.seatLean - .12f + .04f * Sin(clock * 1.7f), part);
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(.16f, part);
            arm.elbow.Aim(-1.5f + .03f * Sin(clock * 3.1f), part);
            arm.spread.Aim(.36f, part);
        }
    }

    // ---------------------------------------------------------------- Fangnetz

    /// <summary>0 = steht noch unter dem Netz, 1 = liegt zusammengerollt darin.</summary>
    float NetPart =>
        story == StoryNet ? Smooth01((storyTime - NetCloses) / .55f)
        : story == StoryWarp || story == StoryLanding || story == StoryCaged ? 1
        : 0;

    const float NetCloses = .9f; // so lange nach Beginn des Abschnitts hat das Netz die Figur erreicht

    /// <summary>Mitte des Netzes am Boden: unter dem liegenden Körper, nicht unter den Füßen.</summary>
    Matrix4x4 NetPose(float part)
    {
        Vector3 at =
            HeroPoint
            + Rotation(dir, 0, 0) * (new Vector3(-cfg.netShift, 0, cfg.netAhead) * part);
        // Das Netz fällt weit und hoch über die stehende Figur und zieht sich mit ihr zusammen
        float wide = cfg.netSize * Lerp(1.12f, 1, part),
            high = Lerp(Max(cfg.netSize, 2.3f / NetHigh), cfg.netSize, part);
        return Matrix4x4.TRS(at, Rotation(dir, 0, 0), new Vector3(wide, high, wide));
    }

    const float NetHigh = 1.22f; // Höhe des Modells harpoonNet bis zum Knoten

    /// <summary>Das Netz samt Seil zu den Wachen. at überschreibt den Platz, solange es noch heranfliegt.</summary>
    void DrawCaptureNet(Matrix4x4 at, bool towed, Vector3 ship)
    {
        float jerk = .02f * Sin(clock * 13) * Sat(Sin(clock * 1.4f) * 3);
        parent = at * Matrix4x4.Rotate(Quaternion.Euler(57 * jerk, 0, 57 * jerk));
        Matrix4x4 net = parent;
        Put("harpoonNet", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (!towed)
            return;
        Vector3 knot = net.MultiplyPoint3x4(Vector3.up * (NetHigh + .27f));
        for (int i = 0; i < 2; i++)
        {
            Vector3 post = ship + UfoPosts[i] + Vector3.up * 1.3f;
            Beam(post.x, post.y, post.z, knot.x, knot.y, knot.z, .022f);
        }
    }

    /// <summary>Der Schildkrötenschild liegt im Netz oben auf der Hüfte, unter dem Körper wäre kein Platz.</summary>
    Matrix4x4 NetTurtle(float size) =>
        NetPose(1)
        * Matrix4x4.TRS(
            new Vector3(.2f, cfg.netTurtle, 0) / Max(.1f, cfg.netSize),
            Quaternion.LookRotation(new Vector3(.25f, 1, 0), Vector3.forward),
            Vector3.one * size / Max(.1f, cfg.netSize)
        );

    // ---------------------------------------------------------------- Beine

    /// <summary>
    /// Beinhaltung, die nicht vom Boden abhängt: sitzend mit angewinkelten Knien oder eng an die Brust gezogen.
    /// Liefert die Hüfthöhe über den Füßen.
    /// </summary>
    float FoldLegs(float h, float hip)
    {
        float seat = Smooth01(SeatPart),
            net = NetPart,
            part = Max(seat, net);
        if (part <= 0)
            return hip;
        bool sits = seat >= net;
        hip = Lerp(hip, h + SeatHip, part);
        foreach (Foot leg in feet)
        {
            float kick = sits ? .05f * Sin(clock * 2.3f + 2 * leg.side) : .03f * Sin(clock * 9 + leg.side);
            leg.hip.y = Lerp(leg.hip.y, hip - HipDrop, part);
            leg.thigh = Lerp(leg.thigh, sits ? -1.5f : -2.18f + kick, part);
            leg.shin = Lerp(leg.shin, sits ? -.08f + kick : .5f + kick, part);
            leg.spread = Lerp(leg.spread, (sits ? .1f : .02f) * leg.side, part);
            leg.pitch = Lerp(leg.pitch, sits ? .12f : .75f, part);
            leg.slope = Lerp(leg.slope, 0, part);
            leg.yaw += Delta(bodyFace + hipTurn.at - leg.yaw) * part;
        }
        return hip;
    }
}
