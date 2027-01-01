using System.Collections.Generic;
using UnityEngine;

// Körperbewegung der Spielfigur. Alles hier ist reine Darstellung und verändert keine Spielwerte.
//
// Ablauf je Bild, siehe UpdateBody in Fernlicht.BackpackFeedback.cs:
//   1. PoseBody setzt für jedes Gelenk ein Ziel. Spätere Schichten überschreiben frühere:
//      Gang, Haltung, Sprung, Geste, Angriff, Treffer, Sterben, Blick.
//   2. Jedes Gelenk folgt seinem Ziel als gedämpfte Feder. Daher kommen Nachschwingen und weiche Übergänge.
//   3. UpdateFeet setzt die Füße auf den Boden, siehe Fernlicht.Footwork.cs.
// Winkel im Bogenmaß. Oberarm: negativ = nach vorne. Ellbogen: negativ = gebeugt. Neigung: positiv = nach vorne.
public sealed partial class Fernlicht
{
    /// <summary>Ein Gelenk oder Abstand, der seinem Ziel als gedämpfte Feder folgt.</summary>
    class Spring
    {
        public float goal; // Ziel dieses Bildes
        public float at; // aktueller Wert
        public float speed; // Geschwindigkeit
        public readonly float pull; // Eigenfrequenz in rad/s, höher = straffer
        public readonly float damping; // 1 = kein Überschwingen

        public Spring(float pull, float damping)
        {
            this.pull = pull;
            this.damping = damping;
        }

        /// <summary>Zieht das Ziel anteilig zu einem Wert.</summary>
        public void Aim(float value, float weight)
        {
            goal += (value - goal) * Mathf.Clamp01(weight);
        }

        public void Snap()
        {
            at = goal;
            speed = 0;
        }

        public void Step(float dt, float stiffness)
        {
            float k = pull * stiffness;
            speed += ((goal - at) * k * k - speed * 2 * damping * k) * dt;
            at += speed * dt;
        }
    }

    class Arm
    {
        public readonly Spring swing = new Spring(34, .8f); // Oberarm vor und zurück
        public readonly Spring elbow = new Spring(30, .75f); // Beugung des Unterarms
        public readonly Spring spread = new Spring(30, .8f); // Abstand vom Körper, nach außen positiv
    }

    const float UpperArm = .297f,
        ForeArm = .31f, // bis zur Handmitte
        ShoulderY = .43f;

    readonly Spring torsoLean = new Spring(24, .72f); // Oberkörper nach vorne
    readonly Spring torsoRoll = new Spring(22, .7f); // Oberkörper zur Seite, positiv = nach links
    readonly Spring torsoTwist = new Spring(26, .75f); // Oberkörper um die Hochachse
    readonly Spring headNod = new Spring(24, .7f); // Kopf nach unten, relativ zum Oberkörper
    readonly Spring headTurn = new Spring(17, .85f); // Kopf zur Seite
    readonly Spring headTilt = new Spring(20, .7f); // Kopf zur Schulter
    readonly Spring hipHeight = new Spring(36, .85f); // Hüfte über dem Boden
    readonly Spring hipSide = new Spring(24, .85f); // Hüfte über das Standbein
    readonly Spring hipFront = new Spring(26, .85f); // Hüfte vor und zurück
    readonly Spring hipTurn = new Spring(16, .95f); // Becken zur Laufrichtung, wenn der Blick woandershin geht
    readonly Spring landing = new Spring(17, .5f); // Einfedern nach dem Sprung
    readonly Arm[] arms = { new Arm(), new Arm() }; // links, rechts
    Spring[] joints; // alle Gelenke zusammen

    float bodyFace = 0; // geglättete Blickrichtung der Figur
    float bodyTurnRate = 0; // Drehgeschwindigkeit
    float bodyX = 0; // Standort im letzten Bild
    float bodyY = 0;
    float bodyZ = 0;
    float bodyU = 0; // Geschwindigkeit in X
    float bodyW = 0; // Geschwindigkeit in Z
    float bodyPushFront = 0; // Beschleunigung nach vorne, geglättet
    float bodyPushSide = 0; // Beschleunigung nach rechts, geglättet
    float bodyFall = 0; // Fallgeschwindigkeit im letzten Bild
    float bodyLow = 0; // Hocke von 0 bis 1
    float striding = 0; // Anteil der Laufbewegung von 0 bis 1
    float runness = 0; // 0 = Gehen, 1 = Rennen
    float airTime = 0; // Sekunden seit dem Absprung
    float flinch = 0; // Schmerzreaktion, klingt von 1 auf 0 ab
    float gazeWeight = 0; // Anteil der gezielten Blickrichtung
    float gazeTurn = 0;
    float gazeNod = 0;
    float poseSnow = 0; // Stapfen im Schnee
    float poseTalk = 0; // Zuhören im Gespräch

    float punchClock = 9; // Sekunden seit dem Schlag, gerechnet bei normalem Angriffstempo
    int punchSide = 1; // schlagende Hand: 1 = rechts, -1 = links
    float throwClock = 9; // Sekunden seit dem Wurf
    float bodyAttack = 0; // attack im letzten Bild

    // Verläufe als Paare aus Zeit und Wert, dazwischen wird weich überblendet.
    // Faustschlag in Sekunden. Der Treffer fällt nach .135 s, siehe Combat.
    static readonly float[] punchTwistTrack =
    {
        0,
        0,
        .06f,
        .5f,
        .13f,
        -.52f,
        .2f,
        -.62f,
        .32f,
        -.2f,
        .52f,
        0,
    };
    static readonly float[] punchLeanTrack = { 0, 0, .06f, -.07f, .13f, .2f, .22f, .16f, .5f, 0 };
    static readonly float[] punchArmTrack =
    {
        0,
        -.6f,
        .055f,
        .32f,
        .135f,
        -1.52f,
        .2f,
        -1.5f,
        .34f,
        -.95f,
        .55f,
        -.6f,
    };
    static readonly float[] punchElbowTrack =
    {
        0,
        -1.4f,
        .055f,
        -1.95f,
        .135f,
        -.08f,
        .19f,
        -.12f,
        .34f,
        -1.5f,
        .55f,
        -1.5f,
    };
    static readonly float[] punchSpreadTrack =
    {
        0,
        .1f,
        .055f,
        .3f,
        .135f,
        -.12f,
        .22f,
        -.38f,
        .36f,
        -.1f,
        .55f,
        0,
    };
    static readonly float[] punchWeightTrack = { 0, .6f, .03f, 1, .4f, 1, .68f, 0 };
    static readonly float[] punchStepTrack = { 0, 0, .05f, -.05f, .13f, .13f, .3f, .1f, .55f, 0 };

    // Schneeballwurf in Sekunden. Der Ball ist bei 0 schon in der Luft, der Arm schwingt nur noch durch.
    static readonly float[] throwArmTrack =
    {
        0,
        -1.7f,
        .045f,
        -2.35f,
        .17f,
        -.75f,
        .27f,
        -.65f,
        .48f,
        -.85f,
    };
    static readonly float[] throwElbowTrack = { 0, -.9f, .11f, -.1f, .24f, -.2f, .48f, -.53f };
    static readonly float[] throwSpreadTrack = { 0, .3f, .14f, -.2f, .3f, -.25f, .6f, .1f };
    static readonly float[] throwTwistTrack = { 0, .2f, .14f, -.42f, .28f, -.36f, .62f, 0 };
    static readonly float[] throwLeanTrack = { 0, -.05f, .14f, .2f, .3f, .14f, .62f, 0 };

    // Sterben in Sekunden: taumeln, auf die Knie, nach vorne sinken
    static readonly float[] fallHipTrack =
    {
        0,
        .86f,
        .22f,
        .74f,
        .4f,
        .78f,
        .85f,
        .4f,
        1.1f,
        .43f,
        1.7f,
        .34f,
    };
    static readonly float[] fallLeanTrack =
    {
        0,
        .1f,
        .22f,
        .5f,
        .5f,
        -.05f,
        .85f,
        .22f,
        1.15f,
        .3f,
        1.85f,
        1.02f,
    };
    static readonly float[] fallRollTrack = { 0, 0, .25f, .16f, .6f, -.14f, 1, .06f, 1.85f, .1f };
    static readonly float[] fallNodTrack = { 0, .2f, .3f, .45f, .6f, -.2f, 1, .3f, 1.85f, .5f };
    static readonly float[] fallArmTrack =
    {
        0,
        -.6f,
        .3f,
        -.9f,
        .7f,
        .15f,
        1.1f,
        -.2f,
        1.85f,
        -1.15f,
    };
    static readonly float[] fallElbowTrack =
    {
        0,
        -1.4f,
        .3f,
        -1.7f,
        .7f,
        -.35f,
        1.1f,
        -.3f,
        1.85f,
        -.12f,
    };

    /// <summary>Liest einen Verlauf aus Zeit-Wert-Paaren.</summary>
    static float Track(float[] keys, float t)
    {
        if (t <= keys[0])
            return keys[1];
        for (int i = 2; i < keys.Length; i += 2)
            if (t < keys[i])
            {
                float k = (t - keys[i - 2]) / (keys[i] - keys[i - 2]);
                return keys[i - 1] + (keys[i + 1] - keys[i - 1]) * k * k * (3 - 2 * k);
            }
        return keys[keys.Length - 1];
    }

    /// <summary>Anteil, um den sich ein Wert mit der Rate je Sekunde unabhängig von der Bildrate annähert.</summary>
    static float Ease(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);

    /// <summary>Bewegungszustand aus Spielwerten ableiten, einmal je Bild vor den Haltungen.</summary>
    void UpdateMotion(float a, float h, float c, float face, float dt, bool jumped)
    {
        if (joints == null)
            CollectJoints();
        if (jumped)
        {
            bodyFace = face;
            bodyTurnRate = bodyPushFront = bodyPushSide = bodyFall = 0;
            bodyU = walkRate * Sin(face);
            bodyW = walkRate * Cos(face);
            flinch = 0;
            punchClock = attack > 0 && !GloveWorn && !RodWorn ? .47f - attack * attackSpeed : 9;
            throwClock = GloveWorn && attack > 0 ? 1 / Max(.1f, cfg.snowballFireRate) - attack : 9;
        }
        else
        {
            // Die Figur dreht sich sofort in die neue Richtung, eine Kehrtwende dauert rund eine Sechstelsekunde
            bool facing = aim || shoot || attack > .13f;
            float swift = facing ? 20 : 24;
            float turn = Delta(face - bodyFace) * Ease(facing ? 22 : 34, dt);
            turn = Mathf.Clamp(turn, -swift * dt, swift * dt);
            bodyFace += turn;
            bodyTurnRate = Lerp(bodyTurnRate, turn / dt, Ease(14, dt));
            float oldU = bodyU,
                oldW = bodyW,
                share = state == StatePlaying ? Min(1, walkRate / Max(.01f, Dist(u, w))) : 0;
            bodyU = u * share; // vor einem Hindernis ist walkRate kleiner als die gewünschte Geschwindigkeit
            bodyW = w * share;
            float pushX = Mathf.Clamp((bodyU - oldU) / dt, -30, 30),
                pushZ = Mathf.Clamp((bodyW - oldW) / dt, -30, 30);
            float front = pushX * Sin(bodyFace) + pushZ * Cos(bodyFace),
                side = pushX * Cos(bodyFace) - pushZ * Sin(bodyFace);
            bodyPushFront = Lerp(bodyPushFront, front, Ease(12, dt));
            bodyPushSide = Lerp(bodyPushSide, side, Ease(12, dt));
        }

        bool airborne = Airborne(h);
        airTime = airborne ? airTime + dt : 0;
        if (airborne)
            bodyFall = v;
        else if (bodyFall < -1)
        {
            // Aufprall: Hüfte, Oberkörper, Kopf und Arme federn nach
            float impact = Min(1.6f, -bodyFall * .135f);
            landing.speed -= 2.5f * impact;
            torsoLean.speed += 3.2f * impact;
            headNod.speed += 3.6f * impact;
            foreach (Arm arm in arms)
            {
                arm.spread.speed -= 3 * impact;
                arm.elbow.speed -= 5 * impact;
            }
            bodyFall = 0;
        }
        else
            bodyFall = 0;

        punchClock += dt * attackSpeed;
        throwClock += dt;
        if (!jumped && attack > bodyAttack + .05f)
        {
            if (GloveWorn)
                throwClock = 0;
            else
            {
                punchSide = punchClock < 1 ? -punchSide : 1; // schnelle Folge: Hände abwechseln
                punchClock = 0;
            }
        }
        flinch = Max(0, flinch - dt / .45f);
        if (!jumped && ouch > bodyOuch && !characterEditorOpen)
            TakeHit();
        bodyAttack = attack;
        bodyX = a;
        bodyY = h;
        bodyZ = c;

        float blend = jumped ? 1 : Ease(11, dt);
        float speed = state == StatePlaying ? walkRate : 0;
        striding = Lerp(striding, airborne ? 0 : Curve(Sat((speed - .1f) / 1.1f)), blend);
        runness = Lerp(runness, Max(sprintBlend, Curve(Sat((speed - 2.3f) / 1.6f))), blend);
        bodyLow = ClipPose(45, crouch);
        float slow = jumped ? 1 : Ease(2.5f, dt);
        poseSnow = Lerp(poseSnow, state == StatePlaying && biome == BiomeSnow ? 1 : 0, slow);
        poseTalk = Lerp(poseTalk, dialog > 0 ? 1 : 0, jumped ? 1 : Ease(4, dt));
    }

    void CollectJoints()
    {
        var all = new List<Spring>
        {
            torsoLean,
            torsoRoll,
            torsoTwist,
            headNod,
            headTurn,
            headTilt,
            hipHeight,
            hipSide,
            hipFront,
            hipTurn,
            landing,
        };
        foreach (Arm arm in arms)
        {
            all.Add(arm.swing);
            all.Add(arm.elbow);
            all.Add(arm.spread);
        }
        joints = all.ToArray();
    }

    /// <summary>In der Luft: Sprung oder Greifhaken.</summary>
    bool Airborne(float h)
    {
        if (characterEditorOpen)
            return false;
        return !Fallen && (!grounded || grapple > 0 && hookLeft <= 0);
    }

    /// <summary>Lässt alle Gelenke ihren Zielen folgen, in kleinen Schritten, damit auch 20 Bilder je Sekunde stabil sind.</summary>
    void StepJoints(float dt, bool jumped)
    {
        // Schläge und Würfe brauchen straffe Arme, sonst kämen sie zu spät an
        float tense =
            1 + Max(.9f * Sat((.3f - punchClock) * 8), .7f * Sat((.25f - throwClock) * 8));
        int steps = Mathf.CeilToInt(dt * 300);
        foreach (Spring joint in joints)
        {
            if (jumped)
                joint.Snap();
            else
                for (int i = 0; i < steps; i++)
                    joint.Step(dt / steps, joint == landing || joint == hipHeight ? 1 : tense);
        }
    }

    /// <summary>Treffer: Stoß weg vom Angreifer. Ohne Angreifer, etwa bei Hitze, krümmt sich die Figur nur.</summary>
    void TakeHit()
    {
        flinch = 1;
        float best = 4.5f,
            bearing = 0;
        bool found = false;
        foreach (Animal e in creatures)
        {
            float d = D(e.x, e.z);
            if (e.health <= 0 || !(e.angry || e.recovery > 0) || d > 5)
                continue;
            d -= e.recovery > 0 ? 3 : 0; // wer gerade zugebissen hat, ruht sich aus
            if (d >= best)
                continue;
            best = d;
            bearing = Atan2(e.x - x, e.z - z);
            found = true;
        }
        if (beeAttackCooldown > 2 && D(beeX, beeZ) < 2.5f)
        {
            bearing = Atan2(beeX - x, beeZ - z);
            found = true;
        }
        if (!found)
        {
            torsoLean.speed += 5;
            headNod.speed += 4;
            return;
        }
        float front = Cos(bearing - bodyFace), // 1 = Angreifer steht vor der Figur
            right = Sin(bearing - bodyFace);
        torsoLean.speed -= 14 * front;
        torsoRoll.speed += 12 * right;
        torsoTwist.speed += 9 * right;
        headNod.speed += 9 * front;
        headTilt.speed -= 9 * right;
        hipFront.speed -= 3.4f * front;
        hipSide.speed -= 3 * right;
        landing.speed -= .9f;
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.speed -= 13 * front;
            arm.spread.speed += 9 + 7 * right * s;
        }
        // Ausfallschritt weg vom Angreifer, siehe RestFeet
        staggerX = -.26f * Sin(bearing);
        staggerZ = -.26f * Cos(bearing);
    }

    /// <summary>Setzt die Ziele aller Gelenke für dieses Bild.</summary>
    void PoseBody(float h, float dt, bool jumped)
    {
        PoseGait();
        PoseBiome();
        if (Airborne(h))
            PoseAir();
        PoseFishing();
        PoseGesture();
        PosePerch();
        PoseHook();
        PoseSquash();
        PoseAttack();
        PoseHurt();
        PoseFling();
        PoseCarried();
        PoseSlapped();
        PoseShield();
        PoseStory();
        PoseSeat();
        PoseGaze(dt, jumped);
        // Bis hierher gilt die Kopfneigung zur Welt, das Gelenk sitzt aber am geneigten Oberkörper
        headNod.goal -= torsoLean.goal * .8f;
        if (Fallen)
            PoseFall();
        else if (state == StateRescue)
        {
            if (Rising)
                PoseRise();
            PoseBreathing();
            PoseGoodbye();
        }
        PoseMenu();
        PoseSleep();
    }

    /// <summary>Grundbewegung im Stehen, Gehen, Rennen und Schleichen.</summary>
    void PoseGait()
    {
        float still = 1 - striding,
            low = bodyLow,
            stride = Cos(stepPhase - .2f), // 1 = rechter Fuß vorne
            weight = Cos(stepPhase - 3.14159f * stepDuty); // 1 = Gewicht auf dem rechten Bein
        float breathe = LoopPose(36, poseBreath);
        float limp = injury * striding;

        // Beim Gehen ist die Hüfte über dem Standbein am höchsten, beim Rennen federt sie dort ein
        float bob = Lerp(.014f, -.045f, runness) * Cos(2 * (stepPhase - 3.14159f * stepDuty));
        hipHeight.goal =
            Lerp(.876f, Lerp(.84f, .85f, runness), striding)
            - .2f * low
            + bob * striding * (1 - .6f * low)
            - .035f * injury
            - .05f * limp * Max(0, weight)
            - .02f * poseAlert * still;
        landing.goal = 0;
        hipSide.goal =
            striding * weight * Lerp(.03f, .012f, runness)
            + still * (.012f * Sin(clock * .7f) + .02f * poseEase * Sin(clock * .43f));
        hipFront.goal = -.05f * low;

        // Beschleunigen neigt nach vorne, Bremsen nach hinten, Kurven nach innen
        float effort = Mathf.Clamp(bodyPushFront * .016f, -.2f, .16f);
        float curve = Mathf.Clamp(
            -bodyTurnRate * Dist(bodyU, bodyW) * .011f - bodyPushSide * .006f,
            -.2f,
            .2f
        );
        torsoLean.goal =
            Lerp(.02f, Lerp(.07f, .22f, runness), striding)
            + effort
            + .5f * low
            + .026f * striding * Cos(2 * stepPhase + .6f)
            + .012f * breathe * still;
        torsoRoll.goal =
            curve
            - .03f * weight * striding
            - .13f * limp * Max(0, weight)
            + .015f * still * Sin(clock * .7f);
        // Schultern drehen gegen die Beine
        torsoTwist.goal =
            striding * Lerp(.11f, .2f, runness) * stride * (1 - .5f * low)
            - hipTurn.at * .12f
            + Mathf.Clamp(bodyTurnRate * .02f, -.12f, .12f);

        float reach = Lerp(.4f, .82f, runness) * (1 - .65f * low),
            bend = Lerp(.42f, 1.42f, runness);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            float back = Cos(stepPhase - .38f) * s, // 1 = Arm hinten
                fold = Cos(stepPhase - .75f) * s; // der Unterarm kommt etwas später
            arm.swing.goal =
                Lerp(.05f + .02f * breathe, reach * back + .06f, striding)
                - .34f * low
                + Mathf.Clamp(bodyPushFront * .02f, -.3f, .3f)
                - .5f * (torsoLean.goal - .02f) * still;
            arm.elbow.goal =
                -Lerp(.26f, bend - Lerp(.18f, .3f, runness) * fold, striding) - .6f * low;
            arm.spread.goal =
                Lerp(.1f, .11f, striding)
                + .03f * breathe * still
                + Abs(bodyTurnRate) * .02f
                + .08f * low;
        }

        headNod.goal = pitch * .32f - .04f + .02f * striding * Cos(2 * stepPhase + 1.4f);
        headTilt.goal = -torsoRoll.goal * .6f;
        headTurn.goal =
            -torsoTwist.goal * .9f
            + Mathf.Clamp(bodyTurnRate * .09f, -.5f, .5f)
            + still * .07f * Sin(clock * 1.3f);
        // Im Stand folgt der Kopf der Kamera, solange sie nicht hinter der Figur steht
        float glance = Delta(yaw - bodyFace);
        if (!characterEditorOpen && Abs(glance) < 2.2f)
            headTurn.goal += Mathf.Clamp(glance, -.9f, .9f) * (.75f - .3f * striding);
    }

    /// <summary>Haltung je nach Biom, Wetter, Verletzung und Kampfbereitschaft.</summary>
    void PoseBiome()
    {
        float still = 1 - striding,
            weight = Cos(stepPhase - 3.14159f * stepDuty),
            breathe = LoopPose(36, poseBreath);
        // Schnee: stapfen, Oberkörper arbeitet mit, Arme halten Abstand vom dicken Anzug
        hipHeight.goal += poseSnow * striding * .012f * Cos(2 * stepPhase - 1);
        hipSide.goal += poseSnow * striding * .022f * weight;
        torsoLean.goal += .07f * poseSnow * striding;
        torsoRoll.goal -= .045f * poseSnow * striding * weight;
        // Wüste: schwerer Oberkörper, hängende Arme, tiefer Kopf
        torsoLean.goal += (.09f + .03f * Sin(poseBreath)) * poseHeat;
        torsoRoll.goal -= .05f * poseHeat * striding * weight;
        hipHeight.goal -= .018f * poseHeat;
        headNod.goal += .13f * poseHeat - .05f * poseEase;
        // Herbst: lockerer, federnder Gang mit weitem Armschwung
        hipHeight.goal += .014f * poseEase * striding * Cos(2 * stepPhase);
        torsoLean.goal -= .05f * poseEase;
        torsoRoll.goal += poseEase * (.03f * still * Sin(clock * .8f) - .03f * striding * weight);
        headTilt.goal += .07f * poseEase * striding * Sin(stepPhase);
        headTurn.goal += .3f * poseEase * still * Sin(clock * .43f);
        // Wasser: aufrecht und vorsichtig, Blick auf den Grund
        torsoLean.goal -= .03f * poseWet * striding;
        headNod.goal += .16f * poseWet;
        torsoLean.goal += .07f * poseCold + .3f * injury + .07f * poseAlert * (1 - bodyLow);
        headNod.goal += .07f * poseCold + .1f * injury;
        torsoRoll.goal += .07f * injury;

        float shiver = poseCold * Sat(.56f + Sin(clock * 3)),
            hug = poseCold * (.3f + .7f * still) * (1 - Sat(poseTalk)),
            guard = poseAlert * (still + .35f * striding * (1 - runness)) * (1 - poseCold * .5f);
        headTurn.goal += .05f * poseCold * Sin(clock * 27) * Sat(Sin(clock * 3));
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.goal *= 1 - striding * (.3f * poseHeat + .35f * poseWet - .3f * poseEase);
            arm.elbow.goal += striding * (.12f * poseHeat - .3f * poseWet * (1 - runness));
            arm.spread.goal +=
                .1f * poseSnow
                + poseWet * (.11f + .3f * striding)
                + .05f * poseHeat
                + .05f * poseEase * striding;
            arm.swing.goal += poseEase * still * .07f * Sin(clock * .9f + s);
            // Kälte: Arme an den Körper gezogen, im Laufen nur angedeutet
            arm.swing.Aim(-.62f + .05f * s, hug);
            arm.elbow.Aim(-1.5f - .12f * s, hug);
            arm.spread.Aim(-.34f, hug);
            arm.elbow.goal += .05f * shiver * Sin(clock * 33 + s);
            // Kampfbereit: Fäuste vor der Brust
            arm.swing.Aim((s == 1 ? -.6f : -.78f) + .04f * breathe, guard);
            arm.elbow.Aim(-1.62f, guard);
            arm.spread.Aim(-.1f, guard);
        }
        // Verletzt: linke Hand an den Rippen
        arms[0].swing.Aim(-.29f - torsoLean.goal * .3f, injury);
        arms[0].elbow.Aim(-1.62f, injury);
        arms[0].spread.Aim(-.12f, injury);
        // Schweiß abwischen, mit dem Handschuh in Gebrauch links
        Arm wiping = arms[GloveWorn ? 0 : 1];
        wiping.swing.Aim(-2.15f - torsoLean.goal * .4f, poseWipe);
        wiping.elbow.Aim(-.95f, poseWipe);
        wiping.spread.Aim(-.36f - .12f * Sin(clock * 5), poseWipe);
        PoseGlove();
    }

    /// <summary>Absprung, Flug und Fall sowie die Haltung am Greifhaken.</summary>
    void PoseAir()
    {
        float blend = Curve(Sat(airTime * 11));
        if (grapple > 0)
        {
            PoseGrapple(blend);
            return;
        }
        bool floating = state == StateRescue;
        float rise = floating ? 0 : Sat(v * .16f), // 1 = kräftig nach oben
            fall = floating ? .25f : Sat(-v * .13f),
            speed = Sat(Dist(bodyU, bodyW) * .25f);
        hipHeight.Aim(.88f, blend);
        torsoLean.Aim(.04f + .1f * speed + .12f * fall - .1f * rise, blend);
        torsoTwist.Aim(.16f * speed * airLead * (1 - fall), blend);
        headNod.Aim(pitch * .32f - .2f * rise + .22f * fall, blend);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            // Im Laufsprung greifen die Arme gegengleich zu den Beinen aus, im Stand schwingen beide hoch
            float opposite = s == airLead ? .45f : -1.35f;
            float up = Lerp(-1.25f, opposite, speed);
            arm.swing.Aim(Lerp(Lerp(-.35f, up, rise), -.55f, fall), blend);
            arm.elbow.Aim(Lerp(-.7f, -.95f, rise) + .3f * fall, blend);
            arm.spread.Aim(Lerp(Lerp(.5f, .2f, rise), .95f, fall), blend);
        }
        if (boosting)
            PoseBoost(blend);
        // Der Ball bleibt auch im Dämpfungssprung über der Hand
        if (boosting && !BoostBlocksAttack)
            PoseGlove();
    }

    /// <summary>Flug am Seil: beide Hände am Seil, der Körper hängt nach und schwingt vor der Landung nach vorne.</summary>
    void PoseGrapple(float blend)
    {
        float t = 1 - grapple,
            arrive = Curve(Sat((t - .62f) * 3.2f)),
            sway = Sin(t * 9) * (1 - arrive);
        hipHeight.Aim(.88f, blend);
        torsoLean.Aim(Lerp(.42f, -.22f, arrive) + .06f * sway, blend);
        torsoRoll.Aim(.09f * Sin(t * 7 + 1), blend);
        torsoTwist.Aim(-.12f, blend);
        Vector3 start = new Vector3(bodyX, bodyY + 1.27f, bodyZ),
            along = (HookPlace - start).normalized;
        ReachFor(1, start + along * .5f, blend);
        ReachFor(-1, start + along * .3f, blend);
        headNod.Aim(-Mathf.Clamp(along.y, -.5f, .5f), blend);
    }

    /// <summary>Faustschlag und Schneeballwurf.</summary>
    void PoseAttack()
    {
        if (state != StatePlaying)
            return;
        if (punchClock < .68f)
        {
            int s = punchSide;
            float weight = Track(punchWeightTrack, punchClock),
                still = 1 - striding;
            Arm hit = arms[(s + 1) / 2],
                other = arms[(1 - s) / 2];
            torsoTwist.goal += Track(punchTwistTrack, punchClock) * s;
            torsoLean.goal += Track(punchLeanTrack, punchClock);
            hipFront.goal += Track(punchStepTrack, punchClock) * (.3f + .7f * still);
            hipHeight.goal -= .05f * weight * still;
            // Die Faust zielt auf Augenhöhe der Kamera
            hit.swing.Aim(
                Track(punchArmTrack, punchClock) - torsoLean.goal * .6f + pitch * .35f,
                weight
            );
            hit.elbow.Aim(Track(punchElbowTrack, punchClock), weight);
            hit.spread.Aim(Track(punchSpreadTrack, punchClock), weight);
            other.swing.Aim(-.72f, weight * .9f);
            other.elbow.Aim(-1.75f, weight * .9f);
            other.spread.Aim(-.08f, weight * .9f);
            headTurn.goal -= Track(punchTwistTrack, punchClock) * s * .85f;
        }
        if (throwClock < .62f && GloveReady())
        {
            float weight = Sat((.62f - throwClock) * 5);
            arms[1].swing.Aim(Track(throwArmTrack, throwClock) + pitch * .4f, weight);
            arms[1].elbow.Aim(Track(throwElbowTrack, throwClock), weight);
            arms[1].spread.Aim(Track(throwSpreadTrack, throwClock), weight);
            // Der linke Arm hält das Gleichgewicht
            arms[0].swing.Aim(Track(throwTwistTrack, throwClock) * -1.4f, weight * .8f);
            arms[0].elbow.Aim(-.7f, weight * .8f);
            arms[0].spread.Aim(.45f, weight * .8f);
            torsoTwist.goal += Track(throwTwistTrack, throwClock);
            torsoLean.goal += Track(throwLeanTrack, throwClock);
            hipFront.goal += .06f * Sat(throwClock * 9) * weight * (1 - striding);
            headTurn.goal -= Track(throwTwistTrack, throwClock) * .85f;
        }
    }

    /// <summary>Nach einem Treffer krümmt sich die Figur kurz zusammen. Den ersten Stoß gibt TakeHit.</summary>
    void PoseHurt()
    {
        if (flinch <= 0)
            return;
        float weight = Curve(Sat((.75f - flinch) * 3)) * Curve(Sat(flinch * 1.6f));
        torsoLean.goal += .2f * weight;
        headNod.goal += .16f * weight;
        hipHeight.goal -= .06f * weight;
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(-.55f, weight * .7f);
            arm.elbow.Aim(-1.5f, weight * .7f);
            arm.spread.Aim(.12f, weight * .7f);
        }
    }

    /// <summary>Sterben: taumeln, auf die Knie sinken, nach vorne zusammensacken.</summary>
    void PoseFall()
    {
        float t = state == StateDead ? 9 : deathTimer,
            weight = Curve(Sat(t * 5));
        hipHeight.Aim(Track(fallHipTrack, t), weight);
        hipFront.Aim(0, weight);
        torsoLean.Aim(Track(fallLeanTrack, t), weight);
        torsoRoll.Aim(Track(fallRollTrack, t), weight);
        torsoTwist.Aim(.1f * Sat(t), weight);
        headNod.Aim(Track(fallNodTrack, t), weight);
        headTurn.Aim(-.2f * Sat(t), weight);
        headTilt.Aim(.18f * Sat(t - .8f), weight);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.Aim(Track(fallArmTrack, t - (s == 1 ? .06f : 0)), weight);
            arm.elbow.Aim(Track(fallElbowTrack, t - (s == 1 ? .06f : 0)), weight);
            arm.spread.Aim(.12f, weight);
        }
    }

    /// <summary>Abschied vom Helfer: Nach einem Transport drückt ihn die Figur an sich, dann winkt sie zurück.</summary>
    void PoseGoodbye()
    {
        float t = rescueTime - BreathTo;
        if (t < 0)
            return;
        float hug = rescueCarry
                ? Curve(Sat(t * 2 - .5f)) * (1 - Curve(Sat((t - RescueHug + .2f) * 3)))
                : 0,
            wave = Curve(Sat((t - (rescueCarry ? RescueHug + .3f : .35f)) * 3)),
            size = HelperSize;
        torsoLean.Aim(.12f, hug);
        headNod.Aim(.25f, hug);
        for (int s = -1; s <= 1; s += 2)
            ReachLocal(s, new Vector3(.16f * s, .28f, .3f + .12f * size), hug);
        // Winkende Hand über der Schulter, die linke, weil die Kamera von links zuschaut
        var hand = new Vector3(-.42f - .12f * Sin(clock * 9), .95f, .12f);
        ReachLocal(-1, hand, wave);
        headTurn.Aim(0, Max(hug, wave));
    }

    /// <summary>
    /// Blick zum nächsten Gegner, im Gespräch zum Inuit, beim Greifen zum Gegenstand.
    /// Bei Tag nur zu angreifenden Tieren, nachts auch zu lauernden.
    /// </summary>
    void PoseGaze(float dt, bool snap)
    {
        bool watching = GazeTarget(out Vector3 target);
        if (watching)
        {
            float dx = target.x - bodyX,
                dz = target.z - bodyZ,
                turn = Delta(Atan2(dx, dz) - bodyFace);
            // Hinter der Figur bleibt der Kopf auf der Seite, auf der er schon ist
            if (Abs(turn) > 2.4f && gazeWeight > .2f)
                turn = Abs(turn) * (gazeTurn < 0 ? -1 : 1);
            float nod = Atan2(bodyY + 1.62f - target.y, Max(.5f, Dist(dx, dz)));
            float follow = snap || gazeWeight < .02f ? 1 : Ease(9, dt);
            gazeTurn = Lerp(gazeTurn, Mathf.Clamp(turn, -1.15f, 1.15f), follow);
            gazeNod = Lerp(gazeNod, Mathf.Clamp(nod, -.5f, .6f), follow);
        }
        gazeWeight = Lerp(gazeWeight, watching ? 1 : 0, snap ? 1 : Ease(6, dt));
        // Der Oberkörper dreht ein Stück mit
        float body = gazeWeight * (1 - .6f * runness) * (punchClock < .5f ? 0 : 1);
        torsoTwist.goal += .22f * gazeTurn * body;
        // Beim Fahren hat der Blick von Stick und Spiegel Vorrang
        headTurn.Aim(gazeTurn - torsoTwist.goal, gazeWeight * .92f * (1 - RideGazeHold));
        headNod.Aim(gazeNod, gazeWeight * .8f);

        // Sprechen und Zuhören
        float speaking = Sat(Talking(0) * 4);
        if (speaking > 0)
        {
            headNod.goal +=
                speaking
                * (.09f * ClipPose(48, .5f + .5f * Sin(clock * 3.1f)) + .024f * Cos(clock * 4.73f));
            torsoRoll.goal += speaking * .023f * Sin(clock * 4);
        }
        else
            headNod.goal += poseTalk * .07f * Sat(Sin(clock * 1.9f)) * Sin(clock * 7.6f);
    }

    bool GazeTarget(out Vector3 target)
    {
        target = Vector3.zero;
        if (characterEditorOpen || state != StatePlaying)
            return false;
        if (GestureLook(out target))
            return true;
        if (dialog > 0 || Visiting)
        {
            target = HostAt() + Vector3.up * HostHead;
            return Dist(target.x - bodyX, target.z - bodyZ) < 9;
        }
        bool night = NightLevel() > .5f;
        float best = night ? 13 : 10;
        bool found = false;
        foreach (Animal e in creatures)
        {
            if (
                e.health <= 0
                || e.kind == KindFish
                || cfg.gazeFriends < .5f && Peaceful(e) // zu Verbündeten dreht sich der Kopf nicht
                || !(e.angry || e.alert > 0 || e.wind > 0 || night)
            )
                continue;
            float d = D(e.x, e.z) - (e.wind > 0 ? 3 : 0); // wer gerade ausholt, geht vor
            if (d >= best || Abs(e.y - y) > 6)
                continue;
            best = d;
            target = new Vector3(e.x, e.y + SpeciesOf(e).centre, e.z);
            found = true;
        }
        return found;
    }

    /// <summary>
    /// Führt eine Hand zu einem Punkt in der Welt (Zwei-Knochen-Kette). side: 1 = rechts, -1 = links.
    /// Unerreichbare Punkte werden mit gestrecktem Arm angezeigt.
    /// </summary>
    void ReachFor(int side, Vector3 point, float weight)
    {
        ReachLocal(side, torsoMatrix.inverse.MultiplyPoint3x4(point), weight);
    }

    /// <summary>Wie ReachFor, aber mit einem Punkt im Koordinatensystem des Oberkörpers.</summary>
    void ReachLocal(int side, Vector3 local, float weight)
    {
        if (weight <= .001f)
            return;
        Arm arm = arms[(side + 1) / 2];
        SolveArm(side, local, ShoulderY, ForeArm, out float swing, out float bend, out float spread);
        arm.swing.Aim(swing, weight);
        arm.elbow.Aim(bend, weight);
        arm.spread.Aim(spread, weight);
    }

    /// <summary>Winkel eines Arms, dessen Unterarm der Länge foreArm am Punkt local endet. spread nach außen positiv.</summary>
    void SolveArm(
        int side,
        Vector3 local,
        float shoulder,
        float foreArm,
        out float swing,
        out float elbow,
        out float spread
    )
    {
        float dx = local.x - ShoulderX * side,
            dy = local.y - shoulder,
            dz = local.z;
        float length = Dist(dx, Dist(dy, dz)),
            limit = Min(1, (UpperArm + foreArm) * .99f / Max(.01f, length));
        dx *= limit;
        dy *= limit;
        dz *= limit;
        spread = Mathf.Asin(Mathf.Clamp(dx * side / (UpperArm + foreArm), -.8f, .95f));
        float shrink = Cos(spread),
            upper = UpperArm * shrink,
            fore = foreArm * shrink,
            reach = Mathf.Clamp(Dist(dy, dz), Abs(upper - fore) + .06f, (upper + fore) * .995f);
        float line = Atan2(-dz, -dy);
        if (line > 1.9f) // über Kopf nach hinten statt unter der Schulter hindurch
            line -= 6.2831853f;
        float open = Mathf.Acos(
                Mathf.Clamp(
                    (upper * upper + reach * reach - fore * fore) / (2 * upper * reach),
                    -1,
                    1
                )
            ),
            bend = Mathf.Acos(
                Mathf.Clamp(
                    (upper * upper + fore * fore - reach * reach) / (2 * upper * fore),
                    -1,
                    1
                )
            );
        swing = line + open;
        elbow = bend - 3.14159f;
    }
}
