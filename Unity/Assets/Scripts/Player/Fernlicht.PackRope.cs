using System.Collections.Generic;
using UnityEngine;

// Seil und Greifhaken unter dem Rückengerät. Die Schlaufen (packSling) sitzen fest an der Deckenrolle, die Seilrolle
// (packRope) und der Haken (packHook) pendeln darunter um dieselbe Achse. Nach vorne weicht die Rolle den Beinen aus.
// Modelle: Blender/build_sting_gear.py. Regler: Debug-Seite "Rope on Pack".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float packRopeSide = 0; // Versatz (m)
        public float packRopeHigh = 0;
        public float packRopeFront = 0;
        public float packRopeTilt = 0; // Drehung (Grad)
        public float packRopeTurn = 0;
        public float packRopeRoll = 0;
        public float packRopeSize = 1;
        public float packRopeSwing = 1; // Schwingstärke
        public float packRopeClear = .012f; // Luft zwischen Rolle und Beinen (m)

        // Aufheben und Kombinieren, Seite Gear
        public float pickupPower = 1; // Funken und Lichtspur beim Aufheben
        public float pickupVolume = 1;
        public float fuseEndTime = 1.8f; // Endphase: Der Knoten zieht sich fest, danach steht der fertige Greifhaken (s)
        public float hookGripGap = .105f; // Abstand des Knotens von der Hand beim Wurf
        public float hookSeat = 0; // der Haken sitzt so viel tiefer am Seil (m)
    }

    IEnumerable<Tool> PackRopeTools()
    {
        const string page = "Rope on Pack";
        yield return Cfg(page, nameof(Tuning.packRopeSide), "Offset: right", "m", -.2f, .2f);
        yield return Cfg(page, nameof(Tuning.packRopeHigh), "Offset: up", "m", -.2f, .2f);
        yield return Cfg(page, nameof(Tuning.packRopeFront), "Offset: ahead", "m", -.2f, .2f);
        yield return Cfg(page, nameof(Tuning.packRopeTilt), "Tilt", "°", -45, 45);
        yield return Cfg(page, nameof(Tuning.packRopeTurn), "Turn", "°", -45, 45);
        yield return Cfg(page, nameof(Tuning.packRopeRoll), "Roll", "°", -45, 45);
        yield return Cfg(page, nameof(Tuning.packRopeSize), "Size", "x", .3f, 1.6f);
        yield return Cfg(page, nameof(Tuning.packRopeSwing), "Swing", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.packRopeClear), "Keeps clear of the legs by", "m", 0, .1f);
        yield return Cfg(PageGear, nameof(Tuning.pickupPower), "Picking up: sparks and trail", "x", 0, 3);
        yield return Cfg(PageGear, nameof(Tuning.pickupVolume), "Picking up: volume", "x", 0, 2);
        yield return Cfg(PageGear, nameof(Tuning.fuseEndTime), "Combining: knot and finished grapple", "s", 0, 6);
        yield return Cfg(PageGear, nameof(Tuning.hookGripGap), "Grapple: knot clearance", "m", .05f, .18f);
        yield return Cfg(PageGear, nameof(Tuning.hookSeat), "Grapple: hook lower on the rope", "m", -.03f, .03f);
    }

    static readonly Vector3 SlingAxis = new Vector3(0, .0495f, -.315f); // Drehachse im Rückengerät, SLING im Bauskript
    const float RollDrop = .1f, // Mitte der Seilrolle unter der Achse
        RollRadius = .086f, // samt Riemen
        ThighRadius = .15f; // Oberschenkel mit Hose

    float ropePitch, // Auslenkung nach hinten (rad)
        ropeRoll, // zur Seite
        ropePitchSpeed,
        ropeRollSpeed,
        ropeAway; // so weit drücken die Beine sie nach hinten (rad)

    /// <summary>Liegt das Seil unter dem Rückengerät? Während es dorthin fliegt oder kombiniert wird, noch nicht.</summary>
    bool RopeStowed => ropes > 0 && !Stowing("rope") && !Fusing("grapple");

    /// <summary>Platz der Eisbanane. Hängt dort schon das Seil, rückt sie darunter.</summary>
    Vector3 BananaPlace => RopeStowed ? new Vector3(.02f, -.115f, -.4f) : new Vector3(.02f, .02f, -.37f);

    /// <summary>Pendel an einer Feder, angestoßen von Schritten, Drehung, Sprüngen und Landungen.</summary>
    void SwingPackRope(float dt, float turn, bool jumped)
    {
        // Die Oberschenkel schwingen bis unter das Rückengerät
        float away = 0;
        foreach (Foot leg in feet)
            away = Max(away, ClearOfThigh(leg.thigh - torsoLean.at));
        ropeAway = jumped ? away : Lerp(ropeAway, away, Sat(dt * 26));
        if (jumped)
        {
            ropePitch = ropeRoll = ropePitchSpeed = ropeRollSpeed = 0;
            return;
        }
        float power = cfg.packRopeSwing * (mild ? .4f : 1),
            stride = Sat(walkRate * .4f);
        ropePitchSpeed += (power * (4.5f * Sin(gait * 2) * stride - 1.6f * v * airBlend + 40 * landing.at) - ropePitch * 95 - ropePitchSpeed * 6) * dt;
        ropeRollSpeed += (power * (5 * Sin(gait) * stride + 2.4f * turn) - ropeRoll * 95 - ropeRollSpeed * 6) * dt;
        ropePitch = Mathf.Clamp(ropePitch + ropePitchSpeed * dt, -.06f, .5f);
        ropeRoll = Mathf.Clamp(ropeRoll + ropeRollSpeed * dt, -.22f, .22f);
    }

    /// <summary>
    /// Nötige Auslenkung der Rolle, damit sie einen Oberschenkel nicht berührt. thigh ist sein Winkel nach hinten,
    /// gesehen vom Oberkörper.
    /// </summary>
    float ClearOfThigh(float thigh)
    {
        if (thigh <= 0)
            return 0;
        float high = SlingAxis.y + .05f, // über dem Hüftgelenk
            free = high * Sin(thigh) - SlingAxis.z * Cos(thigh), // Abstand der Achse vom Bein
            need = (ThighRadius + (RollRadius + cfg.packRopeClear) * cfg.packRopeSize - free) / (RollDrop * cfg.packRopeSize);
        return need <= Sin(-thigh) ? 0 : Mathf.Clamp(thigh + Mathf.Asin(Mathf.Clamp(need, -1, 1)), 0, 1.3f);
    }

    /// <summary>Zeichnet Schlaufen, Seil und Haken. Bezugspunkt ist das Rückengerät, auf dem Rücken wie in den Händen.</summary>
    void DrawPackRope(int suit)
    {
        if (!RopeStowed || characterEditorOpen)
            return;
        Matrix4x4 pack = parent;
        float wide = suit == 1 ? 1.07f : 1,
            size = cfg.packRopeSize;
        parent = pack * Matrix4x4.Scale(new Vector3(wide, 1, 1));
        Put("packSling", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent =
            pack
            * Matrix4x4.TRS(
                SlingAxis + new Vector3(cfg.packRopeSide, cfg.packRopeHigh, cfg.packRopeFront),
                Rotation(
                    cfg.packRopeTurn * Mathf.Deg2Rad,
                    cfg.packRopeTilt * Mathf.Deg2Rad + Max(ropePitch, ropeAway),
                    cfg.packRopeRoll * Mathf.Deg2Rad + ropeRoll
                ),
                new Vector3(wide, 1, 1) * size
            );
        // Auf dem Motorrad liegt der Haken auf der fahrerseitigen Hälfte der Rolle.
        if (Mounted && !rideActive)
            parent *= Matrix4x4.Rotate(Quaternion.Euler(0, 180 * MountPart, 0));
        Put("packRope", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (HasGrapple && grapple <= 0)
            Put("packHook", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = pack;
    }

    // ---------------------------------------------------------------- Fertiger Greifhaken

    static readonly Vector3 GrappleCentre = new Vector3(.006f, .0355f, .0245f); // Mitte von grappleDone und seinen Teilen
    const float GrappleHalf = .3755f; // größte Halbachse
    const int KnotSteps = 8; // fuseKnot0 bis fuseKnot7

    static readonly string[] KnotModels = { "fuseKnot0", "fuseKnot1", "fuseKnot2", "fuseKnot3", "fuseKnot4", "fuseKnot5", "fuseKnot6", "fuseKnot7" };

    /// <summary>Haken mit festem Knoten am gespannten Seil. Ursprung ist das Seilende im Bezugspunkt parent.</summary>
    void DrawHookOnRope() => Put("grappleHook", 0, -cfg.hookSeat, 0, 0, 0, 0, 1, 1, 1, true);

    /// <summary>
    /// Greifhaken mit aufgeschossenem Seil, um seine Mitte gedreht. tied ist der Fortschritt des Knotens: unter 1 liegen
    /// Haken, Seil und Knoten einzeln da, ab 1 ist er fertig.
    /// </summary>
    void DrawGrappleDone(Matrix4x4 place, float tied = 1)
    {
        parent = place * Matrix4x4.Translate(-GrappleCentre);
        if (tied >= 1 && cfg.hookSeat == 0)
        {
            Put("grappleDone", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            return;
        }
        Put("fuseCoil", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put("fuseHook", 0, -cfg.hookSeat, 0, 0, 0, 0, 1, 1, 1, true);
        Put(KnotModels[Mathf.Clamp(Whole(tied * KnotSteps), 0, KnotSteps - 1)], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }
}
