using UnityEngine;

// Die Arme des Kapselroboters weichen seinem Rumpf aus. Frisieren, Sprühen und die übrigen Haltungen geben nur Handgelenk
// und Richtung vor. Läge dabei ein Teil des Arms in der Hülle, wird der Ellbogen (notfalls auch das Handgelenk) nach außen
// geschoben, die Segmente fahren dafür etwas aus. Durch die offene Bauchklappe darf er hineingreifen.
// Maße wie hk, DEEP und GATE in Blender/hero_robot.py. Regler: Debug-Seite Robot Stage.
public sealed partial class Fernlicht
{
    const float BotHullDeep = .92f, // der Rumpf ist vorne und hinten flacher als zur Seite
        BotGate = .80f; // halber Öffnungswinkel der Bauchklappe (rad)

    // Erst um die Tür herum, dann von vorne durchs Fenster. Der Ellbogen bleibt
    // draußen, auch wenn das Handgelenk schon wieder in die Kabine eintaucht.
    float ToolFront => Max(BotBelly + .35f * BotArm + cfg.botArmGap, cfg.sprayWayFront);

    Vector3 ToolPath(int side, Vector3 rest, Vector3 goal, float amount)
    {
        Vector3 corner = new Vector3(side * Max(BotShoulder.x, cfg.sprayWaySide), goal.y, ToolFront);
        Vector3 front = new Vector3(goal.x, goal.y, Max(goal.z, ToolFront));
        return Vector3.Lerp(
            Vector3.Lerp(rest, corner, Smooth01(Sat(amount * 2))),
            Vector3.Lerp(front, goal, Smooth01(Sat((amount - .75f) * 4))),
            Smooth01(Sat((amount - .4f) / .4f))
        );
    }

    // Höhe (im Modell) und Radius des Rumpfs
    static readonly Vector2[] botHull =
    {
        new Vector2(-.36f, .60f), new Vector2(-.24f, .90f), new Vector2(-.10f, 1.06f), new Vector2(.06f, 1.16f),
        new Vector2(.30f, 1.245f), new Vector2(.64f, 1.295f), new Vector2(1.04f, 1.312f), new Vector2(1.42f, 1.29f),
        new Vector2(1.78f, 1.215f), new Vector2(2.02f, 1.105f), new Vector2(2.22f, .965f), new Vector2(2.36f, .82f),
        new Vector2(2.46f, .63f), new Vector2(2.52f, .46f),
    };

    float HullRadius(float y)
    {
        if (y < botHull[0].x || y > botHull[botHull.Length - 1].x)
            return 0;
        for (int i = 1; i < botHull.Length; i++)
            if (y <= botHull[i].x)
                return Lerp(botHull[i - 1].y, botHull[i].y, (y - botHull[i - 1].x) / (botHull[i].x - botHull[i - 1].x));
        return 0;
    }

    /// <summary>
    /// Wie tief eine Kugel mit dem Halbmesser thick an der Stelle at (Kabinenkoordinaten) in der Wand des Rumpfs steckt.
    /// push zeigt den Weg hinaus.
    /// </summary>
    float HullDepth(Vector3 at, float thick, bool open, out Vector3 push)
    {
        push = Vector3.zero;
        float radius = HullRadius(at.y / BotStretch);
        if (radius <= 0)
            return 0;
        float deep = at.z / BotHullDeep,
            far = Sqrt(at.x * at.x + deep * deep);
        if (far < .001f)
            return 0;
        // Außen die Tür (.09 über dem Blech), innen Polster und Leuchten
        float outer = radius + .09f + thick,
            depth = outer - far;
        if (depth <= 0 || far < radius - .17f - thick)
            return 0;
        if (open) // weich zum Rand der Öffnung hin, sonst zuckte der Arm
            depth = Min(depth, Max(0, (Abs(Atan2(at.x, deep)) - BotGate) * far + thick));
        if (depth > 0)
            push = new Vector3(at.x / far, 0, deep / far * BotHullDeep) * depth;
        return depth;
    }

    // Stellen am Arm, die frei bleiben müssen: Anteil auf dem Segment und Dicke in Modellmaßen der Arme
    static readonly Vector2[] upperProbes = { new Vector2(.4f, .30f), new Vector2(.6f, .33f), new Vector2(.8f, .34f), new Vector2(1f, .28f) },
        foreProbes = { new Vector2(.2f, .28f), new Vector2(.4f, .30f), new Vector2(.6f, .29f), new Vector2(.8f, .25f), new Vector2(1f, .19f) };

    /// <summary>Tiefste Stelle, an der der Arm gerade in der Hülle steckt (m), 0 = frei.</summary>
    float ArmDepth(Vector3 shoulder, Vector3 elbow, Vector3 wrist, bool open)
    {
        float worst = 0;
        foreach (Vector2 probe in upperProbes)
            worst = Max(worst, HullDepth(Vector3.Lerp(shoulder, elbow, probe.x), probe.y * BotArm, open, out _));
        foreach (Vector2 probe in foreProbes)
            worst = Max(worst, HullDepth(Vector3.Lerp(elbow, wrist, probe.x), probe.y * BotArm, open, out _));
        return worst;
    }

    float botArmDepth, // größte verbliebene Tiefe seit dem Zurücksetzen, für Prüfungen
        botArmRaw; // dasselbe vor dem Ausweichen
#if UNITY_EDITOR
    string botArmWorst;
#endif

    // Stellen am Arm, die Hebel und Halterung frei lassen: Anteil auf dem Unterarm, über 1 ist die Hand
    static readonly float[] spotProbes = { 0, .2f, .4f, .6f, .8f, 1, 1.2f };

    /// <summary>
    /// Hält Ellbogen, Unterarm und Hand aus der Kugel um center heraus. Geschoben wird immer in Richtung way, so springt
    /// der Arm nicht, wenn er nahe an der Mitte vorbeikommt.
    /// </summary>
    void ClearSpot(Vector3 center, float radius, Vector3 way, ref Vector3 elbow, ref Vector3 wrist)
    {
        if (radius <= 0)
            return;
        way = way.normalized;
        for (int round = 0; round < 4; round++)
            foreach (float at in spotProbes)
            {
                Vector3 from = Vector3.LerpUnclamped(elbow, wrist, at) - center;
                if (from.sqrMagnitude >= radius * radius)
                    continue;
                float along = Vector3.Dot(from, way),
                    need = -along + Sqrt(Max(0, along * along - from.sqrMagnitude + radius * radius));
                elbow += way * (need * (at < .5f ? 1 : .5f));
                wrist += way * (need * Sat(at));
            }
    }

#if UNITY_EDITOR
    float leverGap = 9; // kleinster Abstand eines Arms zur Kugel um den Hebel seit dem Zurücksetzen, für Prüfungen
#endif

    /// <summary>Hebel und Teleskop-Halterung sind Hindernisse, außer die Hand greift gerade danach.</summary>
    void ClearFittings(int side, ref Vector3 elbow, ref Vector3 wrist)
    {
        if (!LeverBusy)
            ClearSpot(LeverSeat.MultiplyPoint3x4(new Vector3(0, .14f, .14f)), cfg.leverClear * cfg.chestSize,
                new Vector3(.6f, .2f, 1), ref elbow, ref wrist);
#if UNITY_EDITOR
        if (!LeverBusy)
            foreach (float at in spotProbes)
                leverGap = Min(leverGap, (Vector3.LerpUnclamped(elbow, wrist, at) - LeverSeat.MultiplyPoint3x4(new Vector3(0, .14f, .14f))).magnitude
                    - cfg.leverClear * cfg.chestSize);
#endif
        if (side > 0 || ScopeReach <= 0)
            ClearSpot(ScopeSeat.MultiplyPoint3x4(new Vector3(0, 0, .14f)), cfg.spyClear * cfg.spySize,
                new Vector3(-.6f, .2f, 1), ref elbow, ref wrist);
    }

    /// <summary>Schiebt Ellbogen und Handgelenk so weit hinaus, dass der Arm möglichst nicht durch den Rumpf geht.</summary>
    void ClearHull(Vector3 shoulder, ref Vector3 elbow, ref Vector3 wrist, float upper, bool open)
    {
        if (cfg.botArmClear < .5f)
            return;
#if UNITY_EDITOR
        botArmRaw = Max(botArmRaw, ArmDepth(shoulder, elbow, wrist, open));
#endif
        float longest = Mathf.Max(1, cfg.botArmStretch),
            extra = cfg.botArmGap;
        // Liegt das Handgelenk selbst in der Wand, rückt es nur nach vorne: Von vorne gesehen bleiben Schere und Dose so am
        // selben Platz. Der Oberarm weicht nach außen aus, der Unterarm nach vorne, so dass er durch die Klappe hineingreift
        float palm = foreProbes[foreProbes.Length - 1].y * BotArm + extra;
        for (int i = 0; i < 16; i++)
        {
            float stuck = HullDepth(wrist, palm, open, out Vector3 out_);
            if (stuck <= 0)
                break;
            wrist += open ? Vector3.forward * stuck : out_;
        }
        for (int round = 0; round < 32; round++)
        {
            Vector3 move = Vector3.zero;
            foreach (Vector2 probe in upperProbes)
            {
                HullDepth(Vector3.Lerp(shoulder, elbow, probe.x), probe.y * BotArm + extra, open, out Vector3 push);
                Vector3 need = push / probe.x;
                if (need.sqrMagnitude > move.sqrMagnitude)
                    move = need;
            }
            foreach (Vector2 probe in foreProbes)
            {
                float depth = HullDepth(Vector3.Lerp(elbow, wrist, probe.x), probe.y * BotArm + extra, open, out Vector3 push);
                if (depth <= 0)
                    continue;
                Vector3 need = (open ? Vector3.forward * depth : push) / Max(.3f, 1 - probe.x);
                if (need.sqrMagnitude > move.sqrMagnitude)
                    move = need;
            }
            if (move.sqrMagnitude < 1e-6f)
                break;
            elbow = shoulder + Vector3.ClampMagnitude(elbow + move * .5f - shoulder, upper * longest);
        }
#if UNITY_EDITOR
        float left = ArmDepth(shoulder, elbow, wrist, open);
        if (left > botArmDepth)
        {
            botArmDepth = left;
            botArmWorst = $"S {shoulder:F3} E {elbow:F3} W {wrist:F3} open {open} stretch {BotStretch:F3}";
        }
#endif
    }
}
