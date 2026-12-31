using System.Collections.Generic;
using UnityEngine;

// Exklusive Parkplätze: Bleibt das Motorrad darauf stehen, kommt die goldene Aufsichtsdrohne, packt es mit ihrem
// Magneten von oben und stellt es zurück auf die Straße. Modelle vipBay, goldDrone, droneRotor: Blender/build_planet.py.
// Regler: Debug-Seite "Gold Drone". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float droneWait = 5; // s auf dem Platz, bis sie kommt
        public float droneCome = 1.6f; // s Anflug und Abflug
        public float droneCarry = 6; // m/s
        public float droneHigh = 3.2f; // m
        public float droneSize = 1.2f;
        public float droneRotor = 1400; // Grad/s
        public float droneVolume = .6f;
        public float droneGlow = .7f;
    }

    // Stadtmaße. Die Seite bestimmt die Spur, auf die das Motorrad kommt
    static readonly Vector2[] VipBays =
    {
        new Vector2(13.5f, 18),
        new Vector2(13.5f, 74),
        new Vector2(-13.5f, 12),
        new Vector2(-13.5f, 140),
    };

    const float DroneLift = 1, DroneLower = 1; // s Anheben und Absetzen

    float droneClock = -1, // seit dem Alarm, -1 = keine Drohne unterwegs
        vipClock; // Standzeit auf einem Platz
    Vector3 droneFrom, // Motorrad, relativ zu CarFloor
        droneTo;

    float DroneCarryTime => Vector3.Distance(droneFrom, droneTo) / Max(1, cfg.droneCarry);
    float DroneDrop => Max(.2f, cfg.droneCome) + DroneLift + DroneCarryTime + DroneLower; // abgesetzt
    bool DroneHolds => droneClock >= 0 && droneClock < DroneDrop;

    void CalmDrone()
    {
        droneClock = -1;
        vipClock = 0;
    }

    int VipBayAt(Vector2 me)
    {
        for (int i = 0; i < VipBays.Length; i++)
            if (Abs(me.x - VipBays[i].x) < 1.6f && Abs(me.y - VipBays[i].y) < 2.4f)
                return i;
        return -1;
    }

    /// <summary>Höhe des getragenen Motorrads: anheben, tragen, absetzen.</summary>
    Vector3 DroneLoad(float t)
    {
        float grabbed = t - Max(.2f, cfg.droneCome),
            carry = DroneCarryTime,
            up = Smooth01(Sat(grabbed / DroneLift)) * (1 - Smooth01(Sat((grabbed - DroneLift - carry) / DroneLower)));
        Vector3 at = Vector3.Lerp(droneFrom, droneTo, Smooth01(Sat((grabbed - DroneLift) / Max(.01f, carry))));
        at.y = up * Min(5, cfg.droneHigh);
        return at;
    }

    void TickDrone(Vector2 me, float dt)
    {
        if (droneClock < 0)
        {
            int bay = VipBayAt(me);
            if (bay < 0 || onDeck || bikeAir || Abs(bikeSpeed) > .6f || BikeBusy)
            {
                vipClock = 0;
                return;
            }
            float before = vipClock;
            vipClock += dt;
            if (before < cfg.droneWait * .4f && vipClock >= cfg.droneWait * .4f)
                Remark("drone.warn", Max(2, cfg.droneWait * .6f));
            if (vipClock < cfg.droneWait)
                return;
            vipClock = 0;
            droneClock = 0;
            float side = Mathf.Sign(VipBays[bay].x);
            droneFrom = new Vector3(bikeAt.x, 0, bikeAt.z);
            droneTo = CitySpot(side * LaneSide, VipBays[bay].y);
            return;
        }
        float was = droneClock,
            come = Max(.2f, cfg.droneCome);
        droneClock += dt;
        Vector3 spot = CarFloor + (DroneHolds ? bikeAt : droneTo);
        if (Whole(was * 1.6f) != Whole(droneClock * 1.6f))
            SoundAt("cityRotor", cfg.droneVolume, spot.x, spot.y + 2, spot.z);
        if (was < come && droneClock >= come)
            BikeSound("magnetClang", cfg.droneVolume);
        if (DroneHolds)
        {
            bikeSpeed = 0;
            bikeAt = DroneLoad(droneClock);
            bikeTurn = Mathf.MoveTowardsAngle(bikeTurn, droneTo.x > cfg.bikeSpotX ? 0 : 180, 90 * dt);
            return;
        }
        if (was < DroneDrop)
        {
            bikeAt = droneTo;
            BikeSound("botServo", cfg.droneVolume);
            Remark("drone.done", 3.5f);
        }
        if (droneClock >= DroneDrop + come)
            droneClock = -1;
    }

    /// <summary>Die goldenen Plätze und, falls unterwegs, die Drohne mit Rotoren und Magnetstrahl.</summary>
    void DrawDrone(Vector3 floor)
    {
        for (int i = 0; i < VipBays.Length; i++)
        {
            Vector2 bay = VipBays[i];
            CityPiece("vipBay", floor, bay.x, bay.y, 0, 0);
            if (vipClock > 0 && VipBayAt(BikeInCity) == i)
                DrawFloorGlow(floor + CitySpot(bay.x, bay.y, .08f), 4.5f * CityScale, .3f + .5f * Sat(vipClock / Max(.5f, cfg.droneWait)), new Color(1, .75f, .2f));
        }
        if (droneClock < 0)
            return;
        float size = cfg.droneSize,
            come = Max(.2f, cfg.droneCome);
        Vector3 over = Vector3.up * (1.45f * cfg.vehicleScale + .9f * size),
            far = new Vector3(droneTo.x > cfg.bikeSpotX ? 9 : -9, 9, 5),
            at;
        if (droneClock < come)
            at = droneFrom + over + far * (1 - Smooth01(droneClock / come));
        else if (DroneHolds)
            at = bikeAt + over;
        else
            at = droneTo + over + far * Smooth01(Sat((droneClock - DroneDrop) / come));
        at += floor + Vector3.up * (.08f * Sin(clock * 5));
        Matrix4x4 body = Matrix4x4.TRS(at, Quaternion.Euler(0, droneTo.x > cfg.bikeSpotX ? -90 : 90, 3 * Sin(clock * 3)), Vector3.one * size);
        Piece("goldDrone", body);
        foreach (Vector3 hub in DroneHubs)
            Piece("droneRotor", body * Matrix4x4.TRS(hub, Quaternion.Euler(0, clock * cfg.droneRotor, 0), Vector3.one));
        if (DroneHolds && droneClock >= come)
            for (int i = 0; i < 3; i++)
                DrawGlow(at + Vector3.down * ((.85f + .2f * i) * size), .7f - .12f * i, cfg.droneGlow * (.6f + .4f * Sin(clock * 12 + i)), new Color(1, .82f, .3f));
    }

    static readonly Vector3[] DroneHubs =
    {
        new Vector3(.55f, .18f, .55f),
        new Vector3(-.55f, .18f, .55f),
        new Vector3(.55f, .18f, -.55f),
        new Vector3(-.55f, .18f, -.55f),
    };

    IEnumerable<Tool> DroneTools()
    {
        const string page = "Gold Drone";
        yield return Cfg(page, nameof(Tuning.droneWait), "Comes after standing on a VIP bay for", "s", 1, 60);
        yield return Cfg(page, nameof(Tuning.droneCome), "Flying in and out takes", "s", .3f, 5);
        yield return Cfg(page, nameof(Tuning.droneCarry), "Carrying speed", "m/s", 1, 20);
        yield return Cfg(page, nameof(Tuning.droneHigh), "Lifts the bike by", "m", .5f, 5);
        yield return Cfg(page, nameof(Tuning.droneSize), "Drone size", "x", .5f, 3);
        yield return Cfg(page, nameof(Tuning.droneRotor), "Rotor speed", "°/s", 0, 3000);
        yield return Cfg(page, nameof(Tuning.droneVolume), "Drone volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.droneGlow), "Magnet beam", "x", 0, 1.5f);
    }
}
