using System.Collections.Generic;
using UnityEngine;

// Freie Fahrt mit dem Motorrad: Collider statt Spur, durchdrehendes Hinterrad beim Anfahren und Schieben mit den Beinen.
// Regler: Debug-Seite "Yard Bike". Qualm, Spritzer und Reifenspuren sind reine Darstellung.
public sealed partial class Fernlicht
{
    float burnClock, // Zeit mit durchdrehendem Rad im Stand
        pushClock, // so lange steht es mit gezogener Bremse
        pushWay, // geschobener Weg, daraus die Schritte
        pushSpeedNow, // Tempo der Beine (m/s)
        burnSqueal;
    bool burnDone, // der Reifen hat gegriffen, erst nach losgelassenem Gas im Stand wieder
        bikePushing,
        bikeProbing; // die Rampenstufen gelten gerade nicht als Hindernis

    readonly struct Trace
    {
        public readonly Vector3 at;
        public readonly float turn,
            born;

        public Trace(Vector3 at, float turn, float born) => (this.at, this.turn, this.born) = (at, turn, born);
    }

    readonly List<Trace> skids = new List<Trace>(),
        burnPuffs = new List<Trace>();

    /// <summary>Ohne Spur und ohne Lenkgrenze, nur Collider halten das Motorrad auf.</summary>
    bool BikeRoams => bike == Bike.City || bike == Bike.Ride && cfg.yardFree > 0;

    /// <summary>Das Hinterrad dreht im Stand durch.</summary>
    bool BikeBurns => burnClock > 0 && !burnDone;

    void CalmRide()
    {
        burnClock = pushClock = pushWay = burnSqueal = 0;
        burnDone = bikePushing = false;
        skids.Clear();
        burnPuffs.Clear();
        CalmBrakes();
    }

    /// <summary>Gas im Stand: erst qualmt das Hinterrad, dann greift es. Liefert true, solange noch nichts zieht.</summary>
    bool TickBurnout(float gas, float dt)
    {
        bool still = Abs(bikeSpeed) < .25f && !bikeAir;
        if (still && gas < .15f)
            (burnDone, burnClock) = (false, 0);
        if (!still)
        {
            burnDone = true;
            burnClock = 0;
        }
        if (cfg.burnTime <= 0 || burnDone || !still || gas < cfg.burnGas)
            return false;
        burnClock += dt;
        if (burnClock >= cfg.burnTime)
        {
            burnDone = true;
            burnClock = 0;
            bikeSpeed = cfg.burnKick;
            bikeDipSpeed += 90;
            return false;
        }
        Vector3 fwd = Quaternion.Euler(0, BikeYaw, 0) * Vector3.forward,
            rear = bikeAt - fwd * (.8f * cfg.vehicleScale);
        if (Whole(burnClock * 18) != Whole((burnClock - dt) * 18))
        {
            Remember(burnPuffs, new Trace(rear, BikeYaw, clock), 40);
            Remember(skids, new Trace(rear, BikeYaw, clock), 80);
        }
        if (clock > burnSqueal)
        {
            burnSqueal = clock + .45f;
            BikeSound("tireDrift", cfg.bikeSkidVolume * cfg.burnSqueal);
        }
        shake = Max(shake, mild ? 0 : .04f);
        return true;
    }

    static void Remember(List<Trace> list, Trace entry, int most)
    {
        if (list.Count >= most)
            list.RemoveAt(0);
        list.Add(entry);
    }

    /// <summary>
    /// Kein Rückwärtsgang: Im Stand stößt sich die Figur bei gehaltener Bremse Schritt für Schritt nach hinten ab.
    /// Loslassen stoppt sofort.
    /// </summary>
    void TickPush(float gas, float brake, bool slide, float dt)
    {
        bool push = brake > .3f && gas < .2f && !slide && !bikeAir && bikeSpeed <= .05f;
        if (!push)
        {
            if (bikePushing)
                bikeSpeed = 0; // Loslassen stoppt, Gas fährt sofort an
            bikePushing = false;
            pushClock = 0;
            return;
        }
        if (!bikePushing)
        {
            bikeSpeed = 0; // bergab hält die Bremse, bis die Beine stehen
            pushClock += dt;
            if (pushClock < cfg.pushDelay)
                return;
            bikePushing = true;
            pushSpeedNow = 0;
        }
        // Durchgehend, auch bergauf: Der Hang ändert das Tempo der Beine nicht
        pushSpeedNow = Mathf.MoveTowards(pushSpeedNow, cfg.pushSpeed * Sat(brake), cfg.pushPull * dt);
        bikeSpeed = -pushSpeedNow;
        float before = pushWay;
        pushWay += pushSpeedNow * dt;
        float half = Max(.15f, cfg.pushStride * .5f);
        if (Whole(pushWay / half) != Whole(before / half))
            BikeSound("knock", cfg.pushVolume);
    }

    /// <summary>Schiebt das Motorrad aus den Hindernissen des Platzes. Vorder- und Hinterrad werden einzeln geprüft.</summary>
    void BikeBumpYard(float dt)
    {
        Vector3 floor = CarFloor;
        bikeProbing = true;
        BikeBump(
            spot =>
            {
                Resolve(floor.x + spot.x, floor.y + bikeAt.y, floor.z + spot.z, cfg.bikeRound, .9f, false);
                return new Vector3(solvedX - floor.x, spot.y, solvedZ - floor.z);
            },
            dt
        );
        bikeProbing = false;
    }

    /// <summary>solve liefert zu einem Punkt den nächsten freien Platz.</summary>
    void BikeBump(System.Func<Vector3, Vector3> solve, float dt)
    {
        float a = bikeTurn * Mathf.Deg2Rad,
            half = .7f * cfg.vehicleScale,
            hardest = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            var fwd = new Vector3(Sin(a), 0, Cos(a));
            var side = new Vector3(fwd.z, 0, -fwd.x);
            Vector3 front = bikeAt + fwd * half,
                rear = bikeAt - fwd * half,
                pushFront = solve(front) - front,
                pushRear = solve(rear) - rear,
                push = .5f * (pushFront + pushRear);
            push.y = 0;
            // Gegensätzliche Schübe in einer Enge: der größere zählt
            if (Vector3.Dot(pushFront, pushRear) < 0)
                push = pushFront.sqrMagnitude > pushRear.sqrMagnitude ? pushFront : pushRear;
            float turn = Vector3.Dot(pushFront - pushRear, side) / (2 * half);
            if (push.sqrMagnitude < 1e-7f && Abs(turn) < 1e-4f)
                break;
            bikeAt += new Vector3(push.x, 0, push.z);
            bikeTurn += Mathf.Clamp(turn, -.12f, .12f) * Mathf.Rad2Deg;
            a = bikeTurn * Mathf.Deg2Rad;
            if (push.sqrMagnitude > 1e-6f)
                hardest = Max(hardest, -Vector3.Dot(push.normalized, fwd) * Mathf.Sign(bikeSpeed));
        }
        if (hardest <= .2f)
            return;
        // Festgefahren dreht die Figur das Motorrad mit den Füßen in Lenkrichtung, so bleibt niemand hängen
        if (Abs(bikeSpeed) < 2)
            bikeTurn += rudder * 70 * dt;
        float speed = Abs(bikeSpeed);
        if (speed > 2.5f)
        {
            BikeSound("magnetClang", Sat(speed / 9) * .7f);
            BikeSmoke("ember", 5, .06f);
            shake = Max(shake, mild ? 0 : .15f * Sat(speed / 9));
            bikeWobble = Max(bikeWobble, .4f * Sat(speed / 9));
        }
        // Nur der Aufprall kostet Tempo, beim Entlangschleifen bleibt genug zum Weiterlenken
        float most = 1 + 5 * (1 - Sat(hardest));
        bikeSpeed = Mathf.Clamp(speed > 2.5f ? bikeSpeed * (1 - .7f * Sat(hardest)) : bikeSpeed, -most, most);
    }

    /// <summary>Spuren, Qualm und bei Nässe Spritzwasser.</summary>
    void DrawBurnout(Vector3 floor)
    {
        foreach (Trace t in skids)
        {
            float left = 1 - (clock - t.born) / Max(1, cfg.skidLasts);
            if (left > 0)
                ExtraPiece("skidMark", floor + t.at, Quaternion.Euler(0, t.turn, 0), new Vector3(Sat(left * 3), 1, .5f));
        }
        bool wet = InYard && cfg.yardRain > 0 && (barrierBroken || cfg.yardLook > .5f);
        for (int i = 0; i < burnPuffs.Count; i++)
        {
            Trace t = burnPuffs[i];
            float age = (clock - t.born) / 1.3f;
            if (age >= 1)
                continue;
            Vector3 back = Quaternion.Euler(0, t.turn, 0) * Vector3.back,
                at = floor + t.at + back * (age * 1.8f) + Vector3.up * (.2f + age * 1.4f);
            Obj("smokePuff", at.x + .3f * Sin(i * 2.4f) * age, at.y, at.z + .3f * Cos(i * 2.4f) * age, i, cfg.burnSmoke * (.25f + .9f * age) * Sat((1 - age) * 3));
            if (!wet || age > .5f)
                continue;
            float fly = age * 2;
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 drop = floor + t.at + back * (fly * 1.5f) + Quaternion.Euler(0, t.turn, 0) * new Vector3(k * fly * .6f, 0, 0) + Vector3.up * (1.3f * Sin(fly * Mathf.PI));
                DrawGlow(drop, .12f * cfg.burnSplash, .7f * (1 - fly), new Color(.6f, .7f, .8f));
            }
        }
    }
}
