using System.Collections.Generic;
using UnityEngine;

// Der Inuit ist ein Pinguin und watschelt: Er kippt den ganzen Körper über das Standbein, das andere hebt dadurch fast
// gestreckt ab und schwingt in kleinem Bogen nach vorne. Der Schwerpunkt pendelt dabei seitlich, der Rumpf dreht sich mit,
// die Flossen stehen ab und der Kopf bleibt ruhig. Der Standfuß bleibt fest am Boden. Modelle: Blender/inuit_forms.py,
// der übrige Aufbau der Figur in Fernlicht.PersonRendering.cs, Regler: Debug-Seite Penguin.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float waddleLean = .17f; // Kippen über das Standbein (rad)
        public float waddleTwist = .16f; // Drehung des Rumpfs (rad)
        public float waddleStep = .34f; // Ausschlag der Beine beim gemütlichen Gehen (rad)
        public float waddleRun = .62f; // beim Laufen
        public float waddleFastest = 17; // höchste Schrittfrequenz (rad/s), darüber rutschen die Füße lieber
        public float waddleHead = .6f; // so viel des Kippens gleicht der Kopf aus
        public float waddleToes = .28f; // Füße zeigen nach außen (rad)
        public float waddleIdle = .022f; // leichtes Wiegen im Stehen (rad)
        public float flipperOut = .42f; // Flossen stehen vom Bauch ab (rad)
        public float flipperFlap = .16f; // und wippen beim Gehen
        public float beakTalk = .34f; // Schnabel beim Reden (rad)
        public float beakScream = .62f; // beim Schreien
        public float penguinSquash = .62f; // so weit staucht sich der Bauch im Sitzen
    }

    IEnumerable<Tool> PenguinTools()
    {
        const string page = "Penguin";
        yield return Cfg(page, nameof(Tuning.waddleLean), "Waddle: lean over the standing foot", "rad", 0, .4f);
        yield return Cfg(page, nameof(Tuning.waddleTwist), "Waddle: body turns", "rad", 0, .5f);
        yield return Cfg(page, nameof(Tuning.waddleStep), "Waddle: leg swing, walking", "rad", .1f, .8f);
        yield return Cfg(page, nameof(Tuning.waddleRun), "Waddle: leg swing, running", "rad", .1f, 1);
        yield return Cfg(page, nameof(Tuning.waddleFastest), "Waddle: fastest steps", "rad/s", 4, 30);
        yield return Cfg(page, nameof(Tuning.waddleHead), "Waddle: head stays level", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.waddleToes), "Toes point outward", "rad", 0, .8f);
        yield return Cfg(page, nameof(Tuning.waddleIdle), "Sways while standing", "rad", 0, .1f);
        yield return Cfg(page, nameof(Tuning.flipperOut), "Flippers away from the belly", "rad", 0, 1);
        yield return Cfg(page, nameof(Tuning.flipperFlap), "Flippers flap while walking", "rad", 0, .6f);
        yield return Cfg(page, nameof(Tuning.beakTalk), "Beak opens: talking", "rad", 0, .8f);
        yield return Cfg(page, nameof(Tuning.beakScream), "Beak opens: screaming", "rad", 0, 1);
        yield return Cfg(page, nameof(Tuning.penguinSquash), "Belly squashes when seated", "x", 0, .8f);
    }

    const float PenguinHip = .911f, // Hüfthöhe im Stehen
        PenguinFoot = .127f, // Fuß neben der Körpermitte
        KneeShare = .4f; // Anteil des Ausschlags, den der Unterschenkel mitmacht, damit die Sohle fast flach bleibt
    static readonly Vector3 BeakJoint = new Vector3(0, -.066f, .118f); // wie JAW in Blender/inuit_forms.py

    float PenguinStep(float pace) => Mathf.Lerp(cfg.waddleStep, cfg.waddleRun, Sat((pace - .45f) / .55f));

    /// <summary>0 = steht, 1 = watschelt. Schon langsames Gehen hat volle Schritte, sonst rutschen die Füße.</summary>
    float Waddle(float pace) => Sat(pace * 3.5f);

    /// <summary>
    /// Schrittphase je Meter Weg. Ein halber Umlauf ist ein Schritt, so lang wie der Bogen des Standbeins. Deshalb bleibt der
    /// Fuß stehen, wo er aufsetzt.
    /// </summary>
    float PenguinPhase(float pace) => 3.1415927f / Max(.05f, 2 * (.413f + .45f * KneeShare) * Sin(PenguinStep(pace)));

    /// <summary>Schrittphase je Sekunde beim Tempo speed (m/s).</summary>
    float PenguinRate(float speed, float pace) => Min(cfg.waddleFastest, speed * PenguinPhase(pace));

    /// <summary>Kippen zur Seite, positiv = nach rechts. Im Sitzen und in der Zelle 0.</summary>
    float PenguinLean() =>
        inPodNpc
            ? 0
            : (1 - Curve(hostSeat))
                * (cfg.waddleLean * Waddle(hostPace) * Sin(hostStride) * (mild ? .6f : 1) + cfg.waddleIdle * (1 - Waddle(hostPace)) * Sin(clock * 1.1f));

    /// <summary>
    /// Verschiebt die Hüfte beim Kippen so, dass der Standfuß genau an seinem Platz bleibt: Der Körper dreht sich um ihn.
    /// side und up sind der Versatz der Hüfte zur Seite und nach oben.
    /// </summary>
    static void PenguinShift(float lean, out float side, out float up)
    {
        float foot = lean > 0 ? PenguinFoot : -PenguinFoot;
        side = foot * (1 - Cos(lean)) + PenguinHip * Sin(lean);
        up = foot * Sin(lean) + PenguinHip * (Cos(lean) - 1);
    }

    /// <summary>Höhe der Hüfte über dem Boden. Mit weit ausgestellten Beinen sinkt sie, im Sitzen liegt sie auf Stuhlhöhe.</summary>
    float InuitHip()
    {
        float swing = inPodNpc ? 0 : PenguinStep(hostPace) * Waddle(hostPace) * Cos(hostStride),
            sink = .413f * (1 - Cos(swing)) + .45f * (1 - Cos(KneeShare * swing));
        return Lerp(PenguinHip - sink, .53f, Curve(hostSeat));
    }

    /// <summary>Beine: stehen, watscheln oder sitzen. Der Bezugspunkt ist die gekippte Hüfte, siehe DrawInuit.</summary>
    void DrawInuitLegs()
    {
        float sit = Curve(hostSeat),
            step = PenguinStep(hostPace) * Waddle(hostPace);
        for (int s = -1; s <= 1; s += 2)
        {
            float ahead = s * Cos(hostStride), // 1 = Fuß vorne
                lifted = Max(0, -s * Sin(hostStride)) * Waddle(hostPace), // dieses Bein ist gerade in der Luft
                swing = -step * ahead,
                thigh = Lerp(swing - .12f * lifted, -1.42f, sit),
                shin = Lerp(KneeShare * swing + .22f * lifted, .02f, sit),
                apart = 0,
                toes = cfg.waddleToes * s * (1 - .5f * sit);
            float wide = PenguinFoot;
            if (friendHold > 0) // die Beine greifen neben dem Fahrer und der Bank nach unten
            {
                wide = Lerp(wide, cfg.friendLegWide, friendHold);
                thigh = Lerp(thigh, cfg.friendThigh * Mathf.Deg2Rad, friendHold);
                shin = Lerp(shin, cfg.friendShin * Mathf.Deg2Rad, friendHold);
            }
            if (inPodNpc)
                KickLegs(true, s, ref thigh, ref shin, ref apart);
            Part("thigh2", wide * s, -.051f, 0, thigh, 0);
            Put("shin2", wide * s, -.051f - .413f * Cos(thigh), -.413f * Sin(thigh), toes, shin, 0, 1, 1, 1, true);
        }
    }

    /// <summary>Unterer Bauch mit Saum und Schwanzfedern. fold 0 bis 1: im Sitzen schiebt er sich zusammen.</summary>
    void DrawPenguinBelly(float tilt, float fold)
    {
        float high = 1 - cfg.penguinSquash * Sat(fold);
        Vector3 at = Rotation(0, tilt, 0) * new Vector3(0, -.16f, 0);
        Put("belly2", at.x, at.y, at.z, 0, tilt, 0, 1, high, 1, true);
    }

    /// <summary>Kopf mit beweglichem Unterschnabel. open: Öffnung in rad.</summary>
    void DrawPenguinHead(string id, Matrix4x4 pose, float open)
    {
        Matrix4x4 before = parent;
        parent = before * pose;
        Part(id, 0, 0, 0, 0, 0);
        Part("beak2", BeakJoint.x, BeakJoint.y, BeakJoint.z, Max(0, open), 0);
        parent = before;
    }

    /// <summary>Öffnung des Schnabels: reden, rufen, schreien, vor Hunger hecheln.</summary>
    float BeakOpen(float speaking)
    {
        if (inPodNpc && !Waking && cfg.inuitFear > 0)
        {
            float tall = FaceShape(1).tall;
            return cfg.beakScream * Lerp(.3f, 1, friendMouth) * tall + .05f * friendMouth * Sin(clock * 23);
        }
        float chatter = speaking * (.35f + .65f * Abs(Sin(clock * 9.5f) * Sin(clock * 5.3f + 1)));
        return cfg.beakTalk * Max(chatter, HungryFace ? .32f + .12f * Sin(clock * 2.1f) : 0);
    }
}
