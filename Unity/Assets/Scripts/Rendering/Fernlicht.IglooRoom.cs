using UnityEngine;

// Darstellung des Iglubesuchs: Einrichtung, sitzende Figuren und die Kamera am Tisch. Ablauf und Orte stehen in
// World/Fernlicht.IglooVisit.cs, die Modelle baut Blender/build_quest_gear.py.
public sealed partial class Fernlicht
{
    /// <summary>Einrichtung. Von außen sieht man sie nur durch den Eingang.</summary>
    void DrawIglooRoom()
    {
        if (D(IglooX, IglooZ) > 30)
            return;
        Root(IglooX, iglooFloor, IglooZ, 0, 0, 0, 1);
        Part("kitIglooRoom", 0, 0, 0, 0, 0);
        Part("kitGlowBulbs", 0, 0, 0, 0, 0);
        Part("kitTable", 0, 0, .15f, 0, 0);
        for (int side = -1; side <= 1; side += 2)
            Put("kitChair", ChairSide * side, 0, ChairFront, -1.5707963f * side, 0, 0, 1, 1, 1, true);
        if (hostSeat > .5f)
            Put("gun2", 2.05f, .82f, 1.55f, .9f, -1.32f, 0, 1, 1, 1, true); // lehnt an der Wand
        // Dampf über den Suppenschalen und dem Topf
        for (int i = 0; i < 6; i++)
        {
            float rise = Loop(clock * .3f + i * .37f, 1),
                a = i < 2 ? -.19f : (i < 4 ? .19f : -2.72f),
                c = i < 4 ? .15f : -1.6f;
            Put(
                "flake",
                a + .05f * Sin(clock * 1.3f + i * 2),
                (i < 4 ? .72f : 1.3f) + .4f * rise,
                c + .04f * Cos(clock + i),
                i,
                0,
                0,
                .016f * Sin(rise * 3.14159f),
                .024f * Sin(rise * 3.14159f),
                .016f * Sin(rise * 3.14159f),
                true
            );
        }
    }

    /// <summary>Warmes Licht der Hängelampe. Nur innerhalb von Illuminate aufrufen.</summary>
    void LightIgloo()
    {
        float near = Glow(cfg.glowRoom, IglooX, IglooZ);
        if (near <= 0 || D(IglooX, IglooZ) > 14)
            return;
        OfferLight(IglooX, iglooFloor + 1.9f, IglooZ + .2f, cfg.roomLight * near, InIgloo(x, z) ? -1 : 30);
    }

    /// <summary>Blendet zur Kamera am Tisch über, die beide von der Seite zeigt.</summary>
    void VisitCamera()
    {
        if (visitView <= .001f)
            return;
        float q = Curve(visitView),
            heading = ang,
            nod = pan;
        cx = Lerp(cx, IglooX + .12f * Sin(clock * .21f), q);
        cy = Lerp(cy, iglooFloor + 1.52f, q);
        cz = Lerp(cz, IglooZ + 2.72f, q);
        LookAt(IglooX, iglooFloor + 1.02f, IglooZ + ChairFront);
        ang = heading + Delta(ang - heading) * q;
        pan = Lerp(nod, pan, q);
        roll *= 1 - q;
        fov = Lerp(fov, 52, q);
    }

    /// <summary>Uhren der Darstellung, je Simulationsschritt.</summary>
    void TickVisitView(float dt)
    {
        bool table = visitStep >= VisitWalk && visitStep <= VisitTalk && InIgloo(x, z);
        visitView = Mathf.MoveTowards(visitView, table ? 1 : 0, dt / (table ? 1.3f : .8f));
        indoors = Mathf.MoveTowards(indoors, InIgloo(cx, cz) ? 1 : 0, dt * 5);
    }

    /// <summary>Haltung auf dem Stuhl: Hände auf den Knien, beim Sprechen hebt sich die rechte.</summary>
    void PoseSeat()
    {
        if (visitSeat <= 0)
            return;
        float sit = Curve(visitSeat),
            between = Sin(3.1415927f * visitSeat),
            talk = Sat(Talking(0) * 4),
            nodding = 1 - talk;
        hipHeight.Aim(.575f, sit);
        hipFront.Aim(-.03f, sit);
        hipSide.Aim(0, sit);
        torsoLean.Aim(.05f + .02f * Sin(clock * 1.1f) + .05f * talk, sit);
        torsoLean.goal += .42f * between;
        torsoTwist.Aim(.05f * Sin(clock * .7f), sit);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.Aim(-.5f, sit);
            arm.elbow.Aim(-.95f, sit);
            arm.spread.Aim(.1f, sit);
        }
        arms[1].swing.Aim(-.75f - .22f * Sin(clock * 3), sit * talk);
        arms[1].elbow.Aim(-1.45f + .3f * Sin(clock * 3.7f), sit * talk);
        arms[1].spread.Aim(.22f, sit * talk);
        headNod.goal += .05f * nodding * sit * Sat(Sin(clock * 1.3f)) * Sin(clock * 6);
    }

    /// <summary>Beine des Inuit: stehen, gehen oder sitzen. hip ist die Höhe seiner Hüfte in der Welt.</summary>
    void DrawInuitLegs()
    {
        float sit = Curve(hostSeat);
        for (int s = -1; s <= 1; s += 2)
        {
            float beat = hostStride + (s > 0 ? 0 : 3.1415927f),
                thigh = Lerp(-.078f - .42f * Sin(beat) * hostPace, -1.42f, sit),
                shin = Lerp(.075f + .7f * Max(0, Cos(beat)) * hostPace, .02f, sit) + thigh * (1 - sit) * hostPace * .5f;
            float apart = 0;
            if (inPodNpc)
                KickLegs(true, s, ref thigh, ref shin, ref apart);
            Part("thigh2", .127f * s, -.051f, 0, thigh, 0);
            Part("shin2", .127f * s, -.051f - .413f * Cos(thigh), -.413f * Sin(thigh), shin, 0);
        }
    }

    /// <summary>Höhe der Hüfte des Inuit über dem Boden.</summary>
    float InuitHip() =>
        Lerp(.911f - .02f * hostPace * Abs(Cos(hostStride)), .53f, Curve(hostSeat));
}
