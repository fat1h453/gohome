using UnityEngine;

// Bewegung der beiden Insassen in der fliegenden Eiszelle. Die Zelle reißt sie über Reibung mit, beide kreisen gemeinsam um
// die Flugachse und die Fliehkraft drückt sie auseinander an die Wand. Jeder Körper ist eine Kapsel aus Kopf und Füßen, die
// innerhalb der Eishülle bleibt. Regler: Debug-Seiten "Cell Physics" und "Cell Flight".
public sealed partial class Fernlicht
{
    const float RiderHalf = .74f, // Körpermitte bis Mitte von Kopf und Füßen
        RiderRound = .27f; // Halbmesser der Kapsel

    float riderTurnAt, // gemeinsame Drehung um die Flugachse in Grad
        riderTurnPace, // Grad je Sekunde
        riderPress; // 0 bis 1, wie stark die Fliehkraft drückt
    readonly Vector3[] riderTilt = new Vector3[2], // Neigung in Grad: nicken, drehen, rollen
        riderTiltPace = new Vector3[2];

    /// <summary>Freier Halbmesser in der Eishülle, sie dreht sich beliebig um die Insassen.</summary>
    float PodRoom => PodScale * cfg.cellRoom;

    Quaternion RiderSpin => Quaternion.AngleAxis(riderTurnAt, Vector3.forward);

    void ResetRiders()
    {
        riderTurnAt = riderTurnPace = riderPress = 0;
        for (int i = 0; i < 2; i++)
            riderTilt[i] = riderTiltPace[i] = Vector3.zero;
    }

    /// <summary>Lage eines Insassen in der Welt. Im All schauen beide zur Kamera hinter der Zelle.</summary>
    Quaternion RiderTurn(int i)
    {
        if (AfterCrash)
            return rescueTurn[i];
        return RiderSpin * Quaternion.Euler(0, courtScene >= SpaceScene ? 180 : 0, 0) * Quaternion.Euler(riderTilt[i]);
    }

    /// <summary>Stoß von außen: wirft beide zur Seite und kippt sie.</summary>
    void KickRiders(Vector3 push, int k)
    {
        for (int i = 0; i < 2; i++)
        {
            inertia[i] += push * (1 - .3f * i);
            riderTiltPace[i] += new Vector3(Jitter(k + 9 * i), 1.4f * Jitter(k + 5 + 9 * i), .6f * Jitter(k + 13 + 9 * i)) * (190 * cfg.riderKick * (mild ? .3f : 1));
        }
        riderTurnPace += 60 * Jitter(k + 31) * cfg.riderKick * (mild ? .2f : 1);
    }

    void MoveRiders(float dt)
    {
        bool gravity = courtScene == SkidScene,
            space = courtScene == SpaceScene || courtScene == DescentScene;
        float skid = gravity ? Sat(courtClock / Max(.01f, cfg.podSkid)) : 0;
        // Reibung an der Wand nimmt sie mit, aber nur bis zu einem Tempo, bei dem man die Gesichter noch erkennt
        float wanted = space ? Min(podSpin * cfg.riderGrip, mild ? 20 : cfg.riderSpinMax) : 0,
            before = riderTurnAt;
        riderTurnPace = Lerp(riderTurnPace, wanted, Sat(dt * (gravity ? 6 : 1.3f)));
        riderTurnAt = Mathf.DeltaAngle(0, riderTurnAt + riderTurnPace * dt);
        if (gravity) // unten angekommen stehen sie wieder aufrecht
            riderTurnAt *= Mathf.Exp(-(3 + 9 * skid) * dt);
        Quaternion step = Quaternion.AngleAxis(Mathf.DeltaAngle(before, riderTurnAt), Vector3.forward),
            frame = RiderSpin;
        float turn = riderTurnPace * Mathf.Deg2Rad,
            shell = Min(podSpin * Mathf.Deg2Rad, 14),
            pull = space ? cfg.centrifugal * (turn * turn + .06f * shell * shell) : 0;
        riderPress = Lerp(riderPress, Sat(pull / 9), Sat(dt * 3));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1 : -1;
            occupant[i] = step * occupant[i];
            inertia[i] = step * inertia[i];
            Vector3 at = occupant[i],
                v = inertia[i],
                home = frame * new Vector3(.5f * RiderGap * side, 0, 0),
                outward = new Vector3(at.x, at.y, 0);
            Vector3 force = outward * pull + 7 * (home - at);
            force += 2 * turn * new Vector3(v.y, -v.x, 0) * .35f; // Corioliskraft, gedämpft durch das Festhalten
            float tau = courtClock * 2 + i * 1.9f;
            if (space) // sanftes Schweben statt Zittern
                force += frame * new Vector3(0, .8f * Sin(tau * .9f), .9f * Sin(tau * .7f)) * cfg.podJolt;
            if (courtScene == LaunchScene && courtClock > i * cfg.podLag)
                force += Vector3.down * Min(9, .2f * cfg.podAccel);
            if (gravity)
                force += Vector3.down * 9.81f;
            v = Vector3.ClampMagnitude((v + force * dt) * Mathf.Exp(-(cfg.podDrag + 1.2f) * dt), cfg.podSpeed);
            inertia[i] = v;
            occupant[i] = at + v * dt;
            // Der Körper folgt den Kräften wie an einer weichen Feder
            Vector3 local = Quaternion.Inverse(frame) * v,
                sway = new Vector3(6 * Sin(tau * .55f), 13 * Sin(tau * .4f + 1), 4 * Sin(tau * .5f + 2)),
                goal = sway + new Vector3(5 * local.z, 0, -side * 7 * riderPress - 3 * local.x);
            if (gravity)
                goal *= Sq(1 - skid);
            float reach = cfg.riderTumble / 46 * (mild ? .35f : 1);
            riderTiltPace[i] += (goal * reach - riderTilt[i]) * (38 * dt);
            riderTiltPace[i] *= Mathf.Exp(-6.5f * dt);
            riderTilt[i] += riderTiltPace[i] * dt;
            riderTilt[i] = new Vector3(
                Mathf.Clamp(riderTilt[i].x, -20 * reach, 20 * reach),
                Mathf.Clamp(riderTilt[i].y, -38 * reach, 38 * reach),
                Mathf.Clamp(riderTilt[i].z, -10 * reach, 10 * reach)
            );
            if (gravity && skid > .6f)
                riderTilt[i] *= 1 - Sat(dt * 8);
        }
        SeparateRiders();
    }

    float RiderGap => Max(.95f, cfg.podGap);

    /// <summary>Hält beide in der Hülle und auseinander. Langsame Berührungen federn nicht, sonst zitterten sie an der Wand.</summary>
    void SeparateRiders()
    {
        Vector3 across = RiderSpin * Vector3.right;
        for (int round = 0; round < 4; round++)
        {
            float missing = RiderGap - Vector3.Dot(occupant[0] - occupant[1], across);
            if (missing > 0)
            {
                occupant[0] += across * (.5f * missing);
                occupant[1] -= across * (.5f * missing);
                float closing = Vector3.Dot(inertia[0] - inertia[1], across);
                if (closing < 0)
                {
                    inertia[0] -= across * (.5f * closing);
                    inertia[1] += across * (.5f * closing);
                }
            }
            LimitRider(0);
            LimitRider(1);
        }
    }

    void LimitRider(int i)
    {
        Vector3 up = RiderTurn(i) * Vector3.up * RiderHalf;
        float room = PodRoom - RiderRound;
        for (int end = -1; end <= 1; end += 2)
        {
            Vector3 tip = occupant[i] + end * up;
            float over = tip.magnitude - room;
            if (over <= 0)
                continue;
            Vector3 wall = tip.normalized;
            occupant[i] -= wall * over;
            float speed = Vector3.Dot(inertia[i], wall);
            if (speed <= 0)
                continue;
            bool hard = speed > 1.6f;
            inertia[i] -= wall * (speed * (hard ? 1 + cfg.podBounce : 1));
            if (!hard || slamPause > 0 || courtScene < LaunchScene)
                continue;
            impactStrength = Max(impactStrength, .35f * cfg.podImpact * Sat(speed / 4));
            Cue(ExtraSound.PodSlam, "thump", HeroPoint);
            slamPause = cfg.podRestitutionDelay;
        }
    }

    /// <summary>Im Flug hängen die Beine locker und schwingen langsam nach.</summary>
    void FloatLegs(int i, int side, ref float thigh, ref float shin, ref float spread)
    {
        float t = clock * 1.9f + side * 1.2f + 2 * i;
        thigh = -.24f + .2f * Sin(t);
        shin = .3f + .2f * Sin(t - .8f);
        spread = side * (.05f + .03f * Sin(t * .6f));
    }

    /// <summary>Arme in der Zelle: rudern vor dem Körper, unter Fliehkraft stemmen sie sich ruhiger ab.</summary>
    void FlightArm(bool npc, int side, ref float swing, ref float bend, ref float spread)
    {
        float wide = (npc ? cfg.inuitArms : cfg.heroArms) / 70,
            fear = (npc ? cfg.inuitFear : cfg.heroFear) * .01f,
            calm = 1 - .45f * riderPress,
            phase = clock * 6.283f * .42f * (npc ? cfg.inuitHz : cfg.heroHz) + side * 1.3f + (npc ? 2.3f : 0);
        swing = Lerp(swing, -1.5f + wide * calm * .38f * Sin(phase), fear);
        bend = Lerp(bend, -1.15f + .25f * calm * Cos(phase * .74f), fear);
        spread = Lerp(spread, side * (.04f + .1f * wide * calm * Cos(phase * .8f)), fear);
    }
}
