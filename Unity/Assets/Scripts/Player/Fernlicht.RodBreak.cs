using System.Collections.Generic;
using UnityEngine;

// Die Angel hält den Riesenfelsen genau einmal aus. Kurz nach dem Wurf zittert sie, bricht in der Mitte und fällt der
// Figur in zwei Stücken aus den Händen. Danach ist sie nicht mehr im Inventar und liegt auch nicht wieder auf der
// Felsnadel. Ablauf des Wurfs: Creatures/Fernlicht.BoulderRescue.cs. Regler: Debug-Seite Jungle.
public sealed partial class Fernlicht
{
    /// <summary>Ein Stück der zerbrochenen Angel.</summary>
    class RodBit
    {
        public int kind; // 0 Griffstück, 1 Spitze, 2 Splitter
        public Vector3 at;
        public Vector3 before;
        public Vector3 speed;
        public Quaternion turn;
        public Quaternion turnBefore;
        public Vector3 spin; // Grad je Sekunde
        public float size;
    }

    const int RodSplinters = 7;
    const float RodSegment = 1.29f / 8, // Länge eines Rutenstücks, wie in DrawBentRod
        RodCrackTime = .7f; // so lange kündigt sich der Bruch an (s der Wurfuhr)

    readonly List<RodBit> rodBits = new List<RodBit>();
    float rodBitsAge; // Sekunden seit dem Bruch
    Matrix4x4 rodGripAt; // letzte gezeichnete Lage des Griffs beim Schleudern
    bool rodGripSeen;

    bool RodBreaks => cfg.rodBreaks > .5f;

    /// <summary>Die Angel ist am Riesenfelsen zerbrochen und lässt sich nicht noch einmal holen.</summary>
    bool RodLost => RodBreaks && ending >= EndingFreed;

    void ClearRodBits()
    {
        rodBits.Clear();
        rodGripSeen = false;
    }

    /// <summary>Zusätzliche Biegung der Rute, kurz bevor sie bricht.</summary>
    float RodCrackBend()
    {
        if (!RodBreaks)
            return 0;
        float near = Sat((flingClock - cfg.rodSnapAt + RodCrackTime) / RodCrackTime);
        return near * near * (1.1f + .12f * Sin(clock * 71));
    }

    /// <summary>Bruch: Die Angel verlässt das Inventar, ihre Stücke fallen zu Boden.</summary>
    void SnapRod()
    {
        rod = rodInHand = rodCasting = false;
        castRun = -1;
        // Ohne Bild (Prüfungen) liegt der Griff vor der Brust
        Matrix4x4 grip = rodGripSeen
            ? rodGripAt
            : Matrix4x4.TRS(new Vector3(x, y + 1.3f, z), Rotation(dir, .3f, 0), Vector3.one);
        float size = grip.lossyScale.y;
        Vector3 ahead = new Vector3(Sin(dir), 0, Cos(dir)),
            side = new Vector3(Cos(dir), 0, -Sin(dir)),
            crack = grip.MultiplyPoint3x4(new Vector3(0, .375f, 0));
        rodBits.Clear();
        rodBitsAge = 0;
        void Drop(int kind, Vector3 at, Vector3 speed, Vector3 spin)
        {
            rodBits.Add(
                new RodBit
                {
                    kind = kind,
                    at = at,
                    before = at,
                    speed = speed,
                    turn = grip.rotation,
                    turnBefore = grip.rotation,
                    spin = spin,
                    size = size,
                }
            );
        }
        Drop(
            0,
            grip.MultiplyPoint3x4(new Vector3(0, -.12f, 0)),
            ahead * .7f + side * .5f + Vector3.up * .9f,
            new Vector3(150, 40, 30)
        );
        Drop(
            1,
            grip.MultiplyPoint3x4(new Vector3(0, .7f, 0)),
            ahead * 1.7f - side * .6f + Vector3.up * 2.4f,
            new Vector3(420, 60, -80)
        );
        for (int i = 0; i < RodSplinters; i++)
            Drop(
                2,
                crack,
                ahead * (.4f + .9f * Scatter(i * 3))
                    + side * (2.4f * Scatter(i * 3 + 1) - 1.2f)
                    + Vector3.up * (1 + 1.8f * Scatter(i * 3 + 2)),
                new Vector3(500 - 130 * i, 90 * i, 240)
            );
        JungleSound("rodSnap", cfg.rodSnapVolume, crack.x, crack.y, crack.z);
        Burst(crack.x, crack.y, crack.z, "leafBit", 6, .035f);
        shake = Max(shake, .12f);
        Remark("feedback.rodBroken", 3.4f);
    }

    /// <summary>Die Stücke fallen, prallen einmal kurz ab, bleiben liegen und verschwinden später.</summary>
    void TickRodBits(float dt)
    {
        if (rodBits.Count == 0)
            return;
        rodBitsAge += dt;
        if (rodBitsAge > cfg.rodBitsLie + 1)
        {
            rodBits.Clear();
            return;
        }
        foreach (RodBit bit in rodBits)
        {
            bit.before = bit.at;
            bit.turnBefore = bit.turn;
            float floor = H(bit.at.x, bit.at.z) + .025f;
            if (bit.at.y > floor + .002f || bit.speed.y > 0)
            {
                bit.speed.y -= 9.8f * dt;
                bit.at += bit.speed * dt;
                bit.turn = bit.turn * Quaternion.Euler(bit.spin * dt);
                if (bit.at.y > floor)
                    continue;
                bit.at.y = floor;
                bit.speed = new Vector3(
                    bit.speed.x * .45f,
                    bit.speed.y < -1.2f ? -bit.speed.y * .28f : 0,
                    bit.speed.z * .45f
                );
                bit.spin *= .35f;
                continue;
            }
            // Am Boden legt sich das Stück flach hin
            Vector3 along = bit.turn * Vector3.up,
                flat = new Vector3(along.x, 0, along.z);
            if (flat.sqrMagnitude < .001f)
                flat = Vector3.forward;
            bit.turn = Quaternion.Slerp(
                bit.turn,
                Quaternion.FromToRotation(along, flat.normalized) * bit.turn,
                Sat(dt * 9)
            );
        }
    }

    void DrawRodBits()
    {
        if (rodBits.Count == 0)
            return;
        Matrix4x4 kept = parent;
        float shown = Sat(cfg.rodBitsLie + 1 - rodBitsAge);
        foreach (RodBit bit in rodBits)
        {
            parent = Matrix4x4.TRS(
                Vector3.Lerp(bit.before, bit.at, betweenPart),
                Quaternion.Slerp(bit.turnBefore, bit.turn, betweenPart),
                Vector3.one * (bit.size * Curve(shown))
            );
            void Stick(float from, float thick, float length, float lean = 0, float turn = 0) =>
                Put("kitRodSeg", 0, from, 0, turn, lean, 0, thick, length, thick, true);
            if (bit.kind == 2)
            {
                Stick(-.035f, .0035f, .07f);
                continue;
            }
            bool tip = bit.kind == 1;
            if (!tip)
                Put("kitRodGrip", 0, .12f, 0, 0, 0, 0, 1, 1, 1, true);
            for (int i = 0; i < 4; i++)
                Stick(
                    (tip ? -.325f : -.15f) + RodSegment * i,
                    Lerp(.019f, .006f, (tip ? i + 4 : i) / 7f),
                    RodSegment * 1.03f
                );
            // Zerfaserte Bruchstelle
            for (int i = 0; i < 4; i++)
                Stick(
                    tip ? -.325f : -.15f + RodSegment * 4,
                    .004f,
                    .05f + .025f * (i % 3),
                    tip ? 3.1415927f - .22f : .22f,
                    i * 1.7f
                );
        }
        parent = kept;
    }
}
