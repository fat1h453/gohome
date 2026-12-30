using System.Collections.Generic;
using UnityEngine;

// Zorn des Königspaars: Die Königin verschießt Pfauenfedern, die sich um die Figur legen und sie fesseln. Der König
// hebt den Stab, umhüllt sie mit Magie und schleudert sie hoch über die Burg. Am höchsten Punkt schnappt der Drache zu,
// danach geht es in Fernlicht.SkyDuel.cs weiter. Regler: Debug-Seite "Castle Fight".
public sealed partial class Fernlicht
{
    const int FeatherCount = 14;
    const float FeathersFly = 1, // Beginn des Beschusses nach dem Angriff (s)
        FeatherGap = .07f, // Abstand zwischen zwei Federn
        FeatherSeconds = .42f, // Flugzeit einer Feder
        RodRise = 2.7f; // der König hebt den Stab

    Folk wrathKing;
    Folk wrathQueen;
    readonly List<Vector3> tossPath = new List<Vector3>();
    float tossLength;
    int feathersLanded;

    /// <summary>Die Figur hat König oder Königin angegriffen.</summary>
    void StartWrath()
    {
        wrathKing = wrathQueen = null;
        foreach (Folk f in knightFolk)
            if (f.kind == FolkKing)
                wrathKing = f;
            else if (f.kind == FolkQueen)
                wrathQueen = f;
        if (
            wrathKing == null
            || wrathQueen == null
            || dragonAct > DragonNone && dragonAct < DragonLeaves
        )
            return;
        feathersLanded = 0;
        ResetBoost();
        StartStory(StoryBind);
        Sound("fanfare", .5f * cfg.realmVolume);
        Remark("feedback.wrath", 2.6f);
    }

    bool Wrathful(Folk f) =>
        story >= StoryBind && story <= StoryToss && (f == wrathKing || f == wrathQueen)
        || story >= StoryShove && story <= StoryHurl && f == wrathKing;

    /// <summary>Beide stehen auf und wenden sich der Figur zu.</summary>
    void TickWrathful(Folk f, float dt)
    {
        f.seat = Mathf.MoveTowards(f.seat, 0, dt * 2.6f);
        f.notice = Mathf.MoveTowards(f.notice, 0, dt * 3);
        f.pace = Lerp(f.pace, 0, dt * 8);
        f.dir += Delta(Atan2(x - f.at.x, z - f.at.z) - f.dir) * Sat(dt * 7);
    }

    static float FeatherLands(int i) => FeathersFly + i * FeatherGap + FeatherSeconds;

    void TickBinding()
    {
        float before = storyTime - 1 / 90f;
        for (int i = 0; i < FeatherCount; i++)
        {
            float start = FeathersFly + i * FeatherGap;
            if (before < start && storyTime >= start)
                SoundAt(
                    "featherShot",
                    .5f * cfg.realmVolume,
                    wrathQueen.at.x,
                    wrathQueen.at.y + 1.3f,
                    wrathQueen.at.z
                );
            if (before >= FeatherLands(i) || storyTime < FeatherLands(i))
                continue;
            feathersLanded++;
            Sound("featherBind", .35f * cfg.realmVolume);
            Burst(x, y + 1, z, "kitGlowFlake", 2, .05f);
            if (i > 0)
                continue;
            RoyalHurt(cfg.counterQueen);
            shake = Max(shake, .12f);
        }
        if (before < RodRise && storyTime >= RodRise)
            Sound("royalMagic", .8f * cfg.realmVolume);
        if (storyTime >= RodRise + cfg.royalCharge)
            StartToss();
    }

    /// <summary>Schaden durch das Königspaar. Er tötet nie, sonst endete die Reise, bevor sie beginnt.</summary>
    void RoyalHurt(float damage)
    {
        if (invul > cfg.grace || cfg.damage <= 0)
            return;
        life = Max(Min(life, 1), life - damage * cfg.damage);
        ouch = .33f;
        Sound("pain0", .6f);
        TakeHit();
    }

    /// <summary>Hinauf: aus der Halle erst durchs Portal in den Hof, dann im Bogen über die Burg.</summary>
    void StartToss()
    {
        RoyalHurt(cfg.counterKing);
        var from = new Vector3(x, y, z);
        var stops = new List<Vector3> { from };
        float top = Max(cfg.royalHeight, 24);
        bool hall = Abs(x - RealmX) < 8.4f && z < KeepZ + 7.4f;
        if (hall)
        {
            stops.Add(new Vector3(Lerp(x, RealmX, .6f), y + 1.6f, Min(z + 2, KeepZ + 2)));
            stops.Add(new Vector3(RealmX, 1.9f, KeepZ + 8.6f));
            stops.Add(new Vector3(RealmX, top * .32f, KeepZ + 15));
        }
        else
            stops.Add(from + Vector3.up * (top * .4f));
        stops.Add(new Vector3(RealmX, top, 13));
        PlanTossPath(stops);
        StartStory(StoryToss);
        grounded = false;
        Sound("royalToss", cfg.realmVolume);
        shake = Max(shake, .2f);
        Burst(x, y + 1, z, "kitGlowSpark", 26, .09f);
        // Der Drache steigt von seinem Platz auf und ist genau am höchsten Punkt da
        if (dragonAct != DragonRests)
        {
            dragonAt = new Vector3(RealmX + 60, 30, 70);
            dragonDir = Atan2(RealmX - dragonAt.x, 13 - dragonAt.z);
        }
        dragonFrom = dragonAt;
        dragonGrip = 0;
        StartAct(DragonDuels);
        Sound("dragonRoar", .55f * cfg.dragonVolume);
    }

    /// <summary>Flugbahn der Figur. Die des Drachen bleibt unberührt.</summary>
    void PlanTossPath(List<Vector3> stops)
    {
        var keep = new List<Vector3>(dragonPath);
        float way = dragonWay;
        PlanPath(stops);
        tossPath.Clear();
        tossPath.AddRange(dragonPath);
        tossLength = (tossPath.Count - 1) * WaySpacing;
        dragonPath.Clear();
        dragonPath.AddRange(keep);
        dragonWay = way;
    }

    Vector3 TossPoint(float along)
    {
        float at = Mathf.Clamp(along / WaySpacing, 0, tossPath.Count - 1.001f);
        int i = Whole(at);
        return Vector3.Lerp(tossPath[i], tossPath[i + 1], at - i);
    }

    void TickToss(float dt)
    {
        float span = Max(1, cfg.royalTossTime),
            t = Sat(storyTime / span),
            // Mit Schwung hinauf, oben hängt die Figur einen Moment in der Luft
            way = tossLength * (1 - Sq(1 - t));
        Vector3 at = TossPoint(way),
            high = tossPath[tossPath.Count - 1];
        x = at.x;
        y = at.y;
        z = at.z;
        v = 2;
        camY = y;
        grounded = false;
        dir = yaw;
        if (storyTime >= .3f && storyTime - dt < .3f)
            Cue(ExtraSound.HeroYell, "voyagerCry", HeroPoint);
        heroMouth = storyTime < 1.8f ? Sat(storyTime * 4) : Mathf.MoveTowards(heroMouth, 0, dt * 4);
        // Anflug des Drachen von der Seite, die Krallen voraus
        Vector3 goal = high + Vector3.up * (ClawHeight + ClawBelow),
            middle = Vector3.Lerp(dragonFrom, goal, .5f) + new Vector3(16, 10, 6),
            before = dragonAt;
        float k = Sq(t) * (3 - 2 * t);
        dragonAt = Vector3.Lerp(
            Vector3.Lerp(dragonFrom, middle, k),
            Vector3.Lerp(middle, goal, k),
            k
        );
        dragonGrip = Curve(Sat((t - .9f) * 10));
        Steer(dragonAt - before, dt);
        dragonView = Mathf.MoveTowards(dragonView, 1, dt * .9f);
        yaw += Delta(0 - yaw) * Sat(dt * 1.2f);
        pitch = Lerp(pitch, .3f, dt * 1.5f);
        if (t < 1)
            return;
        Sound("dragonGrab", cfg.dragonVolume);
        Sound("dragonRoar", .8f * cfg.dragonVolume);
        shake = Max(shake, .2f);
        StartSkyFlight();
    }

    /// <summary>Beim Wurf überschlägt sich die Figur, oben kommt sie wieder aufrecht an.</summary>
    Quaternion TossTumble()
    {
        float t = Sat(storyTime / Max(1, cfg.royalTossTime));
        return Quaternion.Euler(720 * Curve(t), 360 * Curve(t), 0);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Platz einer Feder an der gefesselten Figur: drei Ringe um Brust, Hüfte und Beine.</summary>
    Matrix4x4 FeatherBand(int i)
    {
        int ring = i % 3;
        float turn = i * 2.4f + ring * .7f,
            wide = ring == 0 ? .31f
            : ring == 1 ? .27f
            : .22f,
            high = ring == 0 ? 1.18f
            : ring == 1 ? .8f
            : .42f,
            tight = 1 + .03f * Sin(clock * 6 + i);
        // Jede Feder liegt schräg um den Körper, die Spitze zeigt am Umfang entlang
        return Matrix4x4.TRS(
            new Vector3(Sin(turn) * wide * tight, high - .1f, Cos(turn) * wide * tight),
            Rotation(turn, 0, 0) * Quaternion.Euler(-6, 0, i % 2 == 0 ? 68 : -68),
            Vector3.one * .46f
        );
    }

    /// <summary>Fliegende Federn, die Fesseln und die Magie des Stabs.</summary>
    void DrawWrath()
    {
        if (story < StoryBind || story > StoryFlight || wrathQueen == null)
            return;
        float released = story == StoryFlight ? storyTime : 0;
        if (released > 2.4f)
            return;
        BeginBright();
        var figure = Matrix4x4.TRS(new Vector3(x, y, z), Rotation(dir, 0, 0), Vector3.one);
        if (figureTilted)
            figure = figureTurn * figure;
        for (int i = 0; i < FeatherCount; i++)
        {
            float t =
                story == StoryBind
                    ? (storyTime - FeathersFly - i * FeatherGap) / FeatherSeconds
                    : 1;
            if (t <= 0)
                continue;
            Matrix4x4 goal = figure * FeatherBand(i);
            if (released > 0)
            {
                // Im Griff des Drachen lösen sich die Federn und wehen davon
                Vector3 blown =
                    new Vector3(Sin(i * 2.1f) * 2, -1.5f * released, Cos(i * 1.3f) * 2 - 14)
                    * released;
                goal =
                    Matrix4x4.Translate(blown)
                    * goal
                    * Matrix4x4.Rotate(Quaternion.Euler(300 * released, 200 * released, 0));
            }
            if (t < 1)
            {
                Vector3 from =
                        wrathQueen.at
                        + new Vector3(0, 1.9f, 0)
                        + Rotation(wrathQueen.dir, 0, 0)
                            * new Vector3(1.1f * Sin(i * 2.4f), .35f * Cos(i * 1.9f), .2f),
                    to = goal.GetColumn(3),
                    at =
                        Vector3.Lerp(from, to, t)
                        + Vector3.up * (.5f * Sin(t * 3.1415927f))
                        + new Vector3(Cos(wrathQueen.dir), 0, -Sin(wrathQueen.dir))
                            * (.9f * Sin(i * 2.4f) * Sin(t * 3.1415927f));
                parent = Matrix4x4.TRS(
                    at,
                    Quaternion.LookRotation(to - from + Vector3.up * .001f)
                        * Quaternion.Euler(90, 0, 720 * t),
                    Vector3.one * .62f
                );
            }
            else
                parent = goal;
            Put("queenPlume", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        EndBright();
        if (story != StoryFlight)
            DrawRoyalMagic();
    }

    /// <summary>Goldviolettes Leuchten am Stab und um die Figur, mit kreisenden Funken.</summary>
    void DrawRoyalMagic()
    {
        float power =
            story == StoryBind
                ? Curve(Sat((storyTime - RodRise) / Max(.1f, cfg.royalCharge)))
                : 1 - .6f * Sat(storyTime / Max(1, cfg.royalTossTime));
        if (power <= 0)
            return;
        var violet = new Color(.72f, .35f, 1);
        var gold = new Color(1, .78f, .3f);
        Vector3 body = new Vector3(x, y + 1, z);
        DrawGlow(body, 3.4f * power, .8f * power, violet);
        DrawGlow(body, 1.7f * power, .6f * power, gold);
        for (int i = 0; i < 22; i++)
        {
            float turn = i * .57f + clock * (i % 2 == 0 ? 5 : -4),
                high = Mathf.Repeat(i * .31f + clock * .9f, 1) * 2.2f - .1f,
                wide = (.55f + .25f * Sin(i * 1.7f)) * power;
            Obj(
                i % 3 == 0 ? "light" : "kitGlowSpark",
                x + Sin(turn) * wide,
                y + high,
                z + Cos(turn) * wide,
                turn,
                .05f * power
            );
        }
        if (story != StoryBind || wrathKing == null)
            return;
        // Strahl vom Stab des Königs zur Figur
        Vector3 rod = RodTip(wrathKing);
        DrawGlow(rod, 1.5f * power, 1.3f * power, violet);
        for (int i = 0; i < 16; i++)
        {
            float t = Mathf.Repeat(i / 16f + clock * 1.4f, 1);
            Vector3 at =
                Vector3.Lerp(rod, body, t)
                + new Vector3(Sin(clock * 9 + i), Cos(clock * 8 + i * 2), Sin(clock * 7 + i))
                    * (.12f * Sin(t * 3.1415927f));
            DrawGlow(at, .34f * power, .9f, i % 2 == 0 ? violet : gold);
        }
    }

    /// <summary>Spitze des erhobenen Zepters.</summary>
    static Vector3 RodTip(Folk king) =>
        king.at + Rotation(king.dir, 0, 0) * new Vector3(.42f, 2.75f, .5f);

    /// <summary>Hände des Königspaars im Zorn, im Raum des Beckens.</summary>
    void WrathHands(Folk f, int s, ref Vector3 hand, ref Vector3 point)
    {
        if (story >= StoryShove)
        {
            ShoveHands(s, ref hand, ref point);
            return;
        }
        if (f == wrathQueen)
        {
            // Beide Arme breit, beim Verschießen nach vorne
            float shoot = story == StoryBind ? Curve(Sat((storyTime - FeathersFly + .15f) * 5)) : 1;
            hand = Vector3.Lerp(
                new Vector3(.4f * s, .66f, .05f),
                new Vector3(.2f * s, .5f, .46f),
                shoot
            );
            return;
        }
        float rise = story == StoryBind ? Curve(Sat((storyTime - RodRise + .5f) * 2.2f)) : 1,
            throwUp = story == StoryToss
                ? Curve(Sat(storyTime * 5)) * (1 - Curve(Sat(storyTime - 1.2f)))
                : 0;
        if (s > 0)
        {
            hand = Vector3.Lerp(hand, new Vector3(.34f, .8f, .3f), rise);
            point = Vector3.Lerp(point, new Vector3(.05f, 1, .3f), rise);
            hand = Vector3.Lerp(hand, new Vector3(.3f, .98f, .12f), throwUp);
            point = Vector3.Lerp(point, new Vector3(0, 1, -.35f), throwUp);
        }
        else
            hand = Vector3.Lerp(hand, new Vector3(-.36f, .5f, .3f), rise);
    }

    /// <summary>Haltung der gefesselten Figur: Arme am Körper, sie windet sich.</summary>
    void PoseBound()
    {
        if (story != StoryBind && story != StoryToss)
            return;
        float held = story == StoryBind
                ? Curve(Sat((storyTime - FeathersFly - FeatherSeconds) * 4))
                : 1,
            struggle = Sin(clock * 11) * held;
        torsoLean.Aim(.06f + .05f * struggle, held);
        torsoTwist.Aim(.16f * Sin(clock * 7), held);
        torsoRoll.Aim(.06f * Sin(clock * 9), held);
        headNod.Aim(story == StoryToss ? -.4f : -.12f, held);
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(.02f, held);
            arm.elbow.Aim(-.12f, held);
            arm.spread.Aim(-.06f, held);
        }
    }
}
