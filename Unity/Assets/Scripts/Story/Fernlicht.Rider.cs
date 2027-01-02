using UnityEngine;

// Fahrer und Beifahrer sitzen sichtbar auf dem Motorrad: Hände am Lenker, Füße auf den Rasten oder am Boden, der Inuit
// hält sich am Fahrer fest. Beide gehen mit Gas, Bremse, Schräglage, Sprung und Landung mit. Reine Darstellung.
//
// Alles hängt an BikeFrame, derselben Matrix, mit der das Motorrad gezeichnet wird: Sitzbank, Rasten und Griffe sind feste
// Punkte darin. Die Figuren drehen sich um ihre Hüfte, und die Hüfte ist ein Punkt der Sitzbank. Wer etwas anderes als
// Drehpunkt nimmt, zieht die Figuren bei Schräglage vom Sattel.
// Regler: Debug-Seiten "Yard Bike", "Rider Pose" und "Rider Height".
public sealed partial class Fernlicht
{
    /// <summary>Fahrzustände mit eigener Sitzhöhe. Die Schräglage blendet stufenlos zu Left und Right.</summary>
    enum RideState
    {
        Ride, // geradeaus
        Sit, // Füße auf den Rasten, das Motorrad steht (Burnout, Aufzug, Spiegelszene)
        Idle, // Halt mit einem Fuß am Boden
        Left,
        Right,
        Push, // mit den Füßen zurück
        Brake,
        Air,
    }

    const float LegStand = ThighLength + ShinLength + AnkleHeight, // Hüfte über dem Boden im Stehen
        FriendHip = .53f, // Hüfte des sitzenden Inuit über friendAt
        ToeLift = .21f; // Knöchel bis Fußspitze, so weit hebt der Zehenstand

    // Identische Phase am Rahmen und an der Kamera, auch beim Anlassen.
    float BikePulse
    {
        get
        {
            if (mild) return 0;
            float idle = bike == Bike.Rusty ? (bikeTry < Max(1.5f, cfg.bikeTry) * .45f ? .35f : 0) : .12f;
            return (idle + bikeShake + .14f * bikeGas) * Sin(clock * 47);
        }
    }

    bool Mounted => InYard && OnBikeSeat;

    /// <summary>Lage des gezeichneten Motorrads: Ort, Federung, Nicken, Schräglage, Rütteln und Atmen.</summary>
    Matrix4x4 BikeFrame
    {
        get
        {
            float size = cfg.vehicleScale,
                jolt = BikePulse * 2.5f,
                hit = OnBikeSeat ? 0 : Sat(bikeShake) * .08f,
                breath = cfg.carBreath * Sin(clock * 2 + 3),
                pivot = cfg.leanPivot;
            return Matrix4x4.Translate(CarFloor + bikeAt + Vector3.up * (hit - bikeSag + JoyLift))
                * Matrix4x4.Rotate(Quaternion.Euler(-(bikePitch + bikeDip + jolt), BikeYaw + jolt, 0))
                * Matrix4x4.Translate(Vector3.up * pivot)
                * Matrix4x4.Rotate(Quaternion.Euler(0, 0, -bikeLean - BikeProp + WashWiggle))
                * Matrix4x4.Translate(Vector3.down * pivot)
                * Matrix4x4.Scale(new Vector3(size, size * (1 + .02f * breath), size));
        }
    }

    /// <summary>1 = linker Fuß steht beim Schieben, -1 = rechter, dazwischen fließend.</summary>
    float PushBeat => Sin(pushWay / Max(.3f, cfg.pushStride) * 2 * Mathf.PI);

    /// <summary>
    /// Zusätzliche Schräglage im Stand: Beim Halt kippt das Motorrad zum linken Fuß, beim Schieben wiegt es zum jeweiligen
    /// Standfuß. So reichen die kurzen Beine zum Boden, ohne dass die Hüfte in die Bank sinkt.
    /// </summary>
    float BikeProp => !Mounted ? 0 : -cfg.idleLean * Smooth01(idleNow) - cfg.pushRock * (mild ? .5f : 1) * PushBeat * Smooth01(pushNow);

    /// <summary>Seitlicher Versatz der Hüfte zum Standfuß (m, rechts positiv).</summary>
    float HipSlide => -cfg.idleSlide * Smooth01(idleNow) - cfg.pushSlide * PushBeat * Smooth01(pushNow);

    /// <summary>Punkt am Motorrad in Modellmaßen (x rechts, y hoch, z vorne) in der Welt, samt Neigung.</summary>
    Vector3 BikePoint(float side, float high, float front) => BikeFrame.MultiplyPoint3x4(new Vector3(side, high, front));

    /// <summary>Drehung, um die die Figuren mit dem Motorrad kippen.</summary>
    Quaternion BikeTilt => BikeFrame.rotation * Quaternion.Inverse(Quaternion.Euler(0, BikeYaw, 0));

    /// <summary>Hüfte des Fahrers auf der Sitzbank.</summary>
    Vector3 RiderHip => BikePoint(HipSlide, cfg.bikeSeatHigh, cfg.bikeSeatFront) + BikeFrame.rotation * Vector3.up * (cfg.rideSeatUp + cfg.rideHipUp + riderHeight);

    /// <summary>Hüfte des Inuit auf der Sitzbank.</summary>
    Vector3 FriendSeat => BikePoint(.5f * HipSlide, cfg.bikeSeatHigh, cfg.bikeSeatBack) + BikeFrame.rotation * Vector3.up * (cfg.friendSeatUp + friendHeight);

    Vector3 riderHipAt; // Hüfte im gezeichneten Bild, beim Aufspringen noch unterwegs
    Matrix4x4 riderTorso = Matrix4x4.identity; // Oberkörper des Fahrers im System des Motorrads, aus dem letzten Bild

    float RideBrake => gateBraking || rideHold == HoldBrake ? 1 : BikeBrakeInput();
    bool RideAir => bikeAir || rideHold == HoldJump;

    RideState RideNow() =>
        rideHold switch
        {
            HoldRide => RideState.Ride,
            HoldSit => RideState.Sit,
            HoldIdle => RideState.Idle,
            HoldLeft => RideState.Left,
            HoldRight => RideState.Right,
            HoldPush => RideState.Push,
            HoldBrake => RideState.Brake,
            HoldJump => RideState.Air,
            _ => bikeAir ? RideState.Air
                : bikePushing ? RideState.Push
                : BikeBusy || BikeBurns ? RideState.Sit
                : Abs(bikeSpeed) < .4f ? RideState.Idle
                : RideBrake > .3f ? RideState.Brake
                : RideState.Ride,
        };

    /// <summary>Haltung je Fahrzustand weich nachführen, läuft in jedem Schritt auf dem Motorrad.</summary>
    void TickRiderPose(float dt)
    {
        RideState now = RideNow();
        riderLean = Lerp(riderLean, bikeLean, Ease(cfg.rideLag, dt));
        float step = dt / Max(.05f, cfg.rideStateTime);
        idleNow = Mathf.MoveTowards(idleNow, now == RideState.Idle ? 1 : 0, step);
        pushNow = Mathf.MoveTowards(pushNow, now == RideState.Push ? 1 : 0, step);
        // Sitzhöhe: erst der Zustand, darüber die Schräglage
        (float me, float friend) = SeatHeight(now);
        if (rideHold==0 && (now == RideState.Ride || now == RideState.Brake))
        {
            (float meLean, float friendLean) = SeatHeight(bikeLean < 0 ? RideState.Left : RideState.Right);
            float part = Smooth01(Sat(Abs(bikeLean) / 25));
            (me, friend) = (Lerp(me, meLean, part), Lerp(friend, friendLean, part));
        }
        float follow = Ease(3 / Max(.05f, cfg.rideStateTime), dt);
        riderHeight = Lerp(riderHeight, me, follow);
        friendHeight = Lerp(friendHeight, friend, follow);
    }

    (float me, float friend) SeatHeight(RideState state) =>
        state switch
        {
            RideState.Sit => (cfg.highSit, cfg.mateSit),
            RideState.Idle => (cfg.highIdle - cfg.rideHaltDrop, cfg.mateIdle),
            RideState.Left => (cfg.highLeft, cfg.mateLeft),
            RideState.Right => (cfg.highRight, cfg.mateRight),
            RideState.Push => (cfg.highPush - cfg.ridePushDrop + cfg.reverseSeat, cfg.matePush),
            RideState.Brake => (cfg.highBrake, cfg.mateBrake),
            RideState.Air => (cfg.highAir, cfg.mateAir),
            _ => (cfg.highRide, cfg.mateRide),
        };

    void CalmRiders()
    {
        idleNow = pushNow = riderLean = 0;
        (riderHeight, friendHeight) = SeatHeight(RideState.Idle);
    }

    /// <summary>
    /// Ort und Drehung der sitzenden Figur für dieses Bild. a, h und c werden zum Punkt unter der Hüfte, von dem aus die
    /// übrige Haltung rechnet. Beim Aufspringen führt ein Bogen vom Stand in den Sattel.
    /// </summary>
    void SeatFigure(ref float a, ref float h, ref float c)
    {
        float part = MountPart;
        riderHipAt = RiderHip;
        if (part < 1)
            riderHipAt = Vector3.Lerp(CarFloor + mountStart + Vector3.up * LegStand, riderHipAt, part)
                + Vector3.up * (cfg.mountArc * Sin(Sat(mountClock / Max(.1f, cfg.mountTime)) * Mathf.PI));
        (a, h, c) = (riderHipAt.x, riderHipAt.y - Lerp(LegStand, cfg.bikeSitDrop, part), riderHipAt.z);
    }

    /// <summary>Kippt die Figur mit dem Motorrad, Drehpunkt ist ihre Hüfte auf der Bank.</summary>
    void TurnOnSeat()
    {
        figureMoved = true;
        figureTurn =
            Matrix4x4.Translate(riderHipAt)
            * Matrix4x4.Rotate(Quaternion.Slerp(Quaternion.identity, BikeTilt, MountPart))
            * Matrix4x4.Translate(-riderHipAt);
    }

    /// <summary>Griff des Lenkers in Modellmaßen, dreht mit der Gabel.</summary>
    Vector3 GripPoint(int side) => SteerTurn.MultiplyPoint3x4(new Vector3(side * cfg.rideGripWide, cfg.rideGripHigh, cfg.rideGripFront));

    /// <summary>Oberkörper, Kopf und Arme des Fahrers.</summary>
    void PoseRider()
    {
        if (!Mounted)
            return;
        float sway = cfg.rideSway,
            steer = cfg.rideTurn * bikeSteerNow,
            hunch = .34f * cfg.rideLean
                + sway * (-.16f * bikeGas * Sat(1 - Abs(bikeSpeed) / 25) + .22f * RideBrake * (rideHold > 0 ? 1 : Sat(Abs(bikeSpeed) / 4)) + .012f * bikeDip + .7f * bikeSag),
            bend = RiderBend;
        torsoLean.Aim(hunch, 1);
        torsoTwist.Aim(sway * steer * .14f, 1);
        torsoRoll.Aim(-bend, 1);
        headNod.Aim(RideAir ? -.18f * sway : -.05f, 1);
        headTurn.Aim(sway * steer * .3f + Mathf.Lerp(rideGaze, cfg.reverseLook, Smooth01(pushNow)) * Mathf.Deg2Rad, 1);
        headTilt.Aim(bend, 1);
        // Im System des Motorrads gerechnet, sonst griffe die Hand bei Tempo um den Weg eines Bildes daneben. Die genaue
        // Lage am Griff setzt GripArm beim Zeichnen.
        for (int s = -1; s <= 1; s += 2)
            ReachLocal(s, riderTorso.inverse.MultiplyPoint3x4(GripPoint(s)), MountPart);
    }

    /// <summary>
    /// Seitliche Beugung beider Oberkörper gegen das Motorrad (rad, rechts positiv): etwas weiter in die Kurve, beim
    /// Abstützen im Stand dagegen fast aufrecht.
    /// </summary>
    float RiderBend => cfg.rideSway * cfg.rideLeanMore * riderLean * Mathf.Deg2Rad - .7f * BikeProp * Mathf.Deg2Rad;

    /// <summary>Arm des Fahrers genau an den Griff, ohne Nachlauf der Federn. Läuft beim Zeichnen des Oberkörpers.</summary>
    void GripArm(int side, float shoulder, ref float swing, ref float bend, ref float spread)
    {
        Matrix4x4 bikeNow = BikeFrame;
        if (side < 0)
            riderTorso = bikeNow.inverse * parent;
        Vector3 local = parent.inverse.MultiplyPoint3x4(bikeNow.MultiplyPoint3x4(GripPoint(side)));
        SolveArm(side, local, shoulder, ForeArm, out float upper, out float elbow, out float wide);
        float part = MountPart;
        swing += Delta(upper - swing) * part;
        bend += Delta(elbow - bend) * part;
        spread = Lerp(spread, wide * side, part);
    }

    /// <summary>Flossen des Inuit seitlich am Fahrer, im System seines eigenen Oberkörpers (parent).</summary>
    Vector3 FriendGrip(int side)
    {
        Matrix4x4 hero = BikeFrame * riderTorso;
        return parent.inverse.MultiplyPoint3x4(hero.MultiplyPoint3x4(new Vector3(side * cfg.friendGripWide, cfg.friendGripHigh, cfg.friendGripFront)));
    }

    /// <summary>Beide Beine zu den Rasten, beim Halt ein Fuß am Boden, beim Schieben beide Schritt für Schritt.</summary>
    void RiderLegs()
    {
        Matrix4x4 bikeNow = BikeFrame,
            upright = figureTurn.inverse;
        float heading = bodyFace + hipTurn.at,
            stride = Max(.3f, cfg.pushStride),
            mounted = MountPart,
            idle = Smooth01(idleNow),
            push = Smooth01(pushNow),
            floor = CarFloor.y + bikeAt.y;
        foreach (Foot leg in feet)
        {
            (float thigh, float shin, float spread, float yaw) = (leg.thigh, leg.shin, leg.spread, leg.yaw);
            Vector3 target = bikeNow.MultiplyPoint3x4(new Vector3(.36f * leg.side, cfg.ridePegHigh, cfg.ridePegFront));
            float toes = 0;
            if (idle > 0 && leg.side < 0)
            {
                // Standfuß auf den Zehen neben dem Motorrad
                Vector3 down = bikeNow.MultiplyPoint3x4(new Vector3(-cfg.idleFootWide, 0, cfg.idleFootFront));
                down.y = floor + AnkleHeight + ToeLift * Sin(cfg.idleToes * Mathf.Deg2Rad);
                target = Vector3.Lerp(target, down, idle);
                toes = cfg.idleToes * Mathf.Deg2Rad * idle;
            }
            if (push > 0)
            {
                // Beide Beine im Wechsel: Der Standfuß bleibt genau am Boden stehen, während das Motorrad zurückrollt
                float phase = Mathf.Repeat(pushWay / stride + (leg.side > 0 ? .5f : 0), 1),
                    swing = phase < .5f ? 0 : (phase - .5f) * 2,
                    front = phase < .5f ? stride * (phase - .25f) : stride * (.25f - .5f * Smooth01(swing));
                // Am Anfang und Ende des Schritts steht der Fuß steiler auf den Zehen, das überbrückt die Beinlänge
                float tip = Lerp(cfg.idleToes, cfg.pushToes, Sq(front / (.25f * stride))) * Mathf.Deg2Rad;
                Quaternion way = Quaternion.Euler(0, BikeYaw, 0);
                Vector3 step = CarFloor + bikeAt + way * new Vector3((cfg.idleFootWide + cfg.reverseLegs) * leg.side, 0, front + cfg.idleFootFront);
                step.y = floor + AnkleHeight + ToeLift * Sin(tip) + .1f * Sin(swing * Mathf.PI);
                target = Vector3.Lerp(target, step, push);
                toes = Lerp(toes, tip, push);
            }
            // Gerechnet wird aufrecht, die Neigung kommt beim Zeichnen mit figureTurn dazu
            target = upright.MultiplyPoint3x4(target);
            Vector3 joint = riderHipAt + Rotation(bodyFace, 0, 0) * new Vector3(.13f * leg.side, -.05f, 0),
                reachTo = target - joint;
            float dx = reachTo.x * Cos(heading) - reachTo.z * Sin(heading),
                dz = reachTo.x * Sin(heading) + reachTo.z * Cos(heading),
                dy = reachTo.y / Max(.2f, cfg.rideKnee);
            // Nur beim Bodenkontakt den fehlenden Weg auf beide Beinsegmente verteilen.
            float planted = Max(push, leg.side<0 ? idle : 0)*mounted;
            float needed = new Vector3(dx,dy,dz).magnitude / ((ThighLength+ShinLength)*.998f);
            leg.seatReach=Lerp(1,Mathf.Clamp(needed,1,cfg.stanceReach),planted);
            leg.spread = Mathf.Asin(Mathf.Clamp(dx / ((ThighLength + ShinLength)*leg.seatReach), -.7f, .7f));
            float shrink = Cos(leg.spread)*leg.seatReach,
                upper = ThighLength * shrink,
                lower = ShinLength * shrink,
                reach = Mathf.Clamp(Dist(dy, dz), .28f, (upper + lower) * .998f),
                open = Mathf.Acos(Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2 * upper * reach), -1, 1));
            leg.hip = joint;
            leg.thigh = Atan2(-dz, -dy) - open;
            leg.shin = leg.thigh + Mathf.PI - KneeAngle(upper, lower, reach);
            leg.yaw = bodyFace;
            leg.pitch = toes;
            leg.roll = leg.slope = 0;
            if (mounted >= 1)
                continue;
            // Beim Aufspringen gehen die Beine aus der Sprunghaltung weich in den Sitz über
            leg.thigh = thigh + Delta(leg.thigh - thigh) * mounted;
            leg.shin = shin + Delta(leg.shin - shin) * mounted;
            leg.spread = Lerp(spread, leg.spread, mounted);
            leg.yaw = yaw + Delta(leg.yaw - yaw) * mounted;
        }
    }
}
