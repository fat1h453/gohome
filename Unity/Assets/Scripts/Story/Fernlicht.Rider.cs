using UnityEngine;

// Fahrer und Beifahrer sitzen sichtbar auf dem Motorrad: Hände am Lenker, Füße auf den Rasten oder am Boden, der Inuit
// hält sich hinten fest. Beide gehen mit Gas, Bremse, Schräglage, Sprung und Landung mit. Reine Darstellung.
// Regler: Debug-Seite "Yard Bike".
public sealed partial class Fernlicht
{
    bool Mounted => InYard && OnBikeSeat;

    /// <summary>Punkt am Motorrad in Modellmaßen (x rechts, y hoch, z vorne) in der Welt, samt Neigung.</summary>
    Vector3 BikePoint(float side, float high, float front) =>
        CarFloor + bikeAt + Vector3.down * bikeSag
        + Quaternion.Euler(-bikePitch - bikeDip, BikeYaw, -bikeLean) * new Vector3(side, high, front) * cfg.vehicleScale;

    /// <summary>Drehung, um die die Figuren mit dem Motorrad kippen.</summary>
    Quaternion BikeTilt => Quaternion.Euler(0, BikeYaw, 0) * Quaternion.Euler(-bikePitch - bikeDip, 0, -bikeLean) * Quaternion.Euler(0, -BikeYaw, 0);

    /// <summary>Oberkörper, Kopf und Arme des Fahrers.</summary>
    void PoseRider()
    {
        if (!Mounted)
            return;
        float sway = cfg.rideSway,
            steer = cfg.rideTurn * bikeSteerNow,
            hunch = .34f * cfg.rideLean
                + sway * (-.16f * bikeGas * Sat(1 - Abs(bikeSpeed) / 25) + .22f * BikeBrakeInput() * Sat(Abs(bikeSpeed) / 4) + .012f * bikeDip + .7f * bikeSag),
            bend = sway * riderLean * Mathf.Deg2Rad * .25f;
        torsoLean.Aim(hunch, 1);
        torsoTwist.Aim(sway * steer * .14f, 1);
        torsoRoll.Aim(-bend, 1);
        headNod.Aim(bikeAir ? -.18f * sway : -.05f, 1);
        headTurn.Aim(sway * steer * .3f, 1);
        headTilt.Aim(bend, 1);
        for (int s = -1; s <= 1; s += 2)
        {
            // Die Griffe drehen mit dem Lenker um die Gabelachse
            Vector3 grip = SteerTurn.MultiplyPoint3x4(new Vector3(s * cfg.rideGripWide, cfg.rideGripHigh, cfg.rideGripFront));
            ReachFor(s, BikePoint(grip.x, grip.y, grip.z), MountPart);
        }
    }

    /// <summary>Beide Beine zu den Rasten, beim Halt ein Fuß am Boden, beim Schieben beide Schritt für Schritt.</summary>
    void RiderLegs(float a, float h, float c)
    {
        var seat = new Vector3(a, h, c);
        Quaternion untilt = Quaternion.Inverse(BikeTilt);
        float heading = bodyFace + hipTurn.at,
            stride = Max(.3f, cfg.pushStride),
            mounted = MountPart;
        bool halts = Abs(bikeSpeed) < .4f && !bikeAir && !BikeBurns;
        foreach (Foot leg in feet)
        {
            Vector3 target = BikePoint(.36f * leg.side, cfg.ridePegHigh, cfg.ridePegFront);
            if (bikePushing)
            {
                // Beide Beine im Wechsel: Der Standfuß bleibt genau am Boden stehen, während das Motorrad zurückrollt
                float phase = Mathf.Repeat(pushWay / stride + (leg.side > 0 ? .5f : 0), 1),
                    swing = phase < .5f ? 0 : (phase - .5f) * 2,
                    front = phase < .5f ? stride * (phase - .25f) : stride * (.25f - .5f * Smooth01(swing));
                target = BikePoint(.42f * leg.side, 0, front / cfg.vehicleScale);
                target.y = CarFloor.y + bikeAt.y + AnkleHeight + .12f * Sin(swing * Mathf.PI);
            }
            else if (halts && leg.side < 0)
            {
                target = BikePoint(-.44f, 0, .05f);
                target.y = CarFloor.y + bikeAt.y + AnkleHeight;
            }
            // Beim Aufspringen hängen die Beine angezogen unter der Hüfte und finden dann die Rasten
            Vector3 tucked = seat + Rotation(bodyFace, 0, 0) * new Vector3(.2f * leg.side, -.55f, .15f);
            target = Vector3.Lerp(tucked, target, mounted);
            target = seat + untilt * (target - seat);
            Vector3 joint = seat + Rotation(bodyFace, 0, 0) * new Vector3(.13f * leg.side, -.05f, 0),
                way = target - joint;
            float dx = way.x * Cos(heading) - way.z * Sin(heading),
                dz = way.x * Sin(heading) + way.z * Cos(heading),
                dy = way.y / Max(.2f, cfg.rideKnee);
            // Mindestens so weit gespreizt, dass die Oberschenkel am Tank vorbeigehen
            leg.spread = leg.side * Mathf.Clamp(Mathf.Asin(Mathf.Clamp(dx * leg.side / (ThighLength + ShinLength), -.7f, .7f)), .32f, .6f);
            float shrink = Cos(leg.spread),
                upper = ThighLength * shrink,
                lower = ShinLength * shrink,
                reach = Mathf.Clamp(Dist(dy, dz), .28f, (upper + lower) * .998f),
                open = Mathf.Acos(Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2 * upper * reach), -1, 1));
            leg.hip = joint;
            leg.thigh = Atan2(-dz, -dy) - open;
            leg.shin = leg.thigh + Mathf.PI - KneeAngle(upper, lower, reach);
            leg.yaw = bodyFace;
            leg.pitch = leg.roll = leg.slope = 0;
        }
    }
}
