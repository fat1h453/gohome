using System.Collections.Generic;
using UnityEngine;

// Bewohner der Holzburg im Ritter-Universum. Alle gehen stolz auf zwei Beinen und teilen sich ein Skelett:
// Eidechsen fechten mit Doppelschwertern, deren Farbe ständig wechselt, Büffel ziehen ihre beiden Revolver wie Cowboys,
// Füchse sind der Adel, der weiße Fuchs ist König und der Pfau Königin. Sie sind friedlich.
// Darstellung: Creatures/Fernlicht.KnightRendering.cs. Regler: Debug-Seite Knights.
public sealed partial class Fernlicht
{
    const int FolkLizard = 0,
        FolkBuffalo = 1,
        FolkNoble = 2,
        FolkKing = 3,
        FolkQueen = 4,
        FolkMagpie = 5, // Elster neben dem König
        FolkRaven = 6, // Apotheker
        FolkFrog = 7, // Barde im Burghof, siehe Fernlicht.CourtAnimals.cs
        FolkBadger = 8; // Schmied
    const int RoleStroll = 0, // geht eine Runde und bleibt an jedem Punkt kurz stehen
        RoleSpar = 1, // übt zu zweit
        RoleRange = 2, // Büffel am Schießstand
        RoleGuard = 3, // steht Wache
        RoleThrone = 4, // sitzt auf dem Thron und zeigt sich ab und zu dem Hof
        RoleTorch = 5, // Büffel mit dem Feuerbaum an der Eiszelle, siehe Story/Fernlicht.InuitCell.cs
        RoleBard = 6, // Frosch mit der Laute
        RoleSmith = 7; // Dachs am Amboss
    const float ThroneStand = 4.6f, // hier stehen König und Königin vor dem Thron (m vor der Mitte der Halle)
        ThroneBack = .72f, // so weit setzt sich der Körper von dort nach hinten
        StoolTop = .34f; // Höhe des Fußschemels vor dem Thron
    const float DrillSeconds = 9, // ein Durchgang am Schießstand
        SparBeat = .92f; // Zeit je Schlagwechsel
    const int RangeCount = 3,
        SwordHues = 36; // Farbstufen der Klingen

    /// <summary>Ein Bewohner der Burg.</summary>
    class Folk
    {
        public int kind;
        public int look; // Kleid der Adeligen, sonst 0
        public int role;
        public bool offPost; // Büffel: nicht an seinem Platz am Schießstand oder nicht zur Scheibe gedreht
        public float postTime; // so lange ist er schon auf dem Rückweg (s)
        public int index; // Nummer am Schießstand oder Partner im Kampf (0 oder 1)
        public Vector3 at;
        public Vector3 before;
        public float dir;
        public float beforeDir;
        public float pace;
        public float walked; // zurückgelegter Weg, treibt die Beine
        public float notice; // wie sehr die Figur gerade beachtet wird, 0 bis 1
        public float wait; // Rest der Pause an einem Punkt
        public float seat; // 1 = sitzt auf dem Thron
        public float gaze; // geglättete Blickrichtung des Kopfs zur Figur (rad)
        public int stop; // nächster Punkt des Wegs
        public Vector2[] way = System.Array.Empty<Vector2>();
        public float phase; // eigener Takt, damit nicht alle gleich atmen
        public Vector3 heart; // Mitte des Übungskampfs
        public Dart dart; // Takt der Eidechsen, siehe Fernlicht.LizardDarts.cs

        // Gegenangriff, siehe Story/Fernlicht.CastleFight.cs
        public int counter;
        public int counterHits;
        public float counterTime;
        public bool landed; // der erste Treffer saß
        public Vector3 counterHome;
        public Vector3 leapFrom;
        public Vector3 counterAim;
        public float settle; // gleitet nach der Rückkehr in die Übung zurück, 1 bis 0
        public float hop; // Takt der Froschsprünge, 0 = steht
    }

    static readonly Vector2 MagpieSpot = new Vector2(-2.35f, KeepZ - 4.35f); // rechts neben dem König, von ihm aus

    readonly List<Folk> knightFolk = new List<Folk>();
    bool realmGreeted; // König und Königin haben die Figur begrüßt
    float swordHue; // laufende Farbe der Schwerter, 0 bis 1

    static Vector3 RangeTarget(int i) => new Vector3(RealmX + 15.6f, 0, .4f + 3.1f * i);

    static float FolkSpeed(Folk f) =>
        f.kind switch
        {
            FolkLizard => 1.25f,
            FolkBuffalo => 1,
            FolkNoble => .85f,
            _ => .72f,
        };

    /// <summary>Stellt alle Bewohner auf. Jeder Besuch beginnt gleich.</summary>
    void PopulateRealm()
    {
        knightFolk.Clear();
        realmGreeted = false;
        Folk Add(int kind, int role, float a, float c, float heading, params Vector2[] way)
        {
            var f = new Folk
            {
                kind = kind,
                role = role,
                dir = heading,
                beforeDir = heading,
                way = way,
                phase = knightFolk.Count * 1.37f,
            };
            f.at = f.before = new Vector3(RealmX + a, H(RealmX + a, c), c);
            knightFolk.Add(f);
            return f;
        }
        Vector2 P(float a, float c) => new Vector2(a, c);
        // Zwei Fechtpaare im Hof
        for (int pair = 0; pair < 2; pair++)
        for (int i = 0; i < 2; i++)
        {
            Vector2 centre = pair == 0 ? P(-10.5f, 6.5f) : P(-12, -6);
            Folk f = Add(FolkLizard, RoleSpar, centre.x, centre.y + 1 - 2 * i, 0);
            f.index = i;
            f.heart = new Vector3(RealmX + centre.x, 0, centre.y);
            f.phase = pair * 3.1f;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Add(FolkLizard, RoleGuard, 4.4f * s, 21.4f, 0);
            Add(FolkLizard, RoleGuard, 2.9f * s, KeepZ - 2.6f, 0);
        }
        // Streife über die Brücke und zurück
        Add(
            FolkLizard,
            RoleStroll,
            1,
            12,
            0,
            P(1, 12),
            P(1.1f, 38),
            P(5, 43),
            P(-1.1f, 38),
            P(-1, 12)
        );
        Add(
            FolkBuffalo,
            RoleStroll,
            -5,
            14.5f,
            0,
            P(-5, 14.5f),
            P(-15, 14.6f),
            P(-15.2f, 1),
            P(-6, 1.4f)
        );
        for (int i = 0; i < RangeCount; i++)
            Add(FolkBuffalo, RoleRange, 9.4f, RangeTarget(i).z, 1.5707963f).index = i;
        // Adel in der Halle und im Hof
        Vector2[][] strolls =
        {
            new[]
            {
                // Steht dort die Eiszelle, bleibt der Adel auf Abstand
                P(-3, KeepZ + 5.6f),
                P(-3, KeepZ + (inuitJailed ? 3.6f : -.6f)),
                P(-6, KeepZ + (inuitJailed ? 3.5f : -1)),
                P(-6.2f, KeepZ + 5),
            },
            new[]
            {
                P(3, KeepZ + .5f),
                P(3.1f, KeepZ + 5),
                P(6.2f, KeepZ + 4.4f),
                P(6, KeepZ - 1.4f),
            },
            new[] { P(4, 8.5f), P(-4, 9), P(-4.4f, 3), P(4.6f, 2.6f) },
            new[] { P(5.4f, 12.8f), P(9, 14.5f), P(2.6f, 15), P(2.4f, 11) },
        };
        for (int i = 0; i < strolls.Length; i++)
        {
            Folk f = Add(
                FolkNoble,
                RoleStroll,
                strolls[i][0].x,
                strolls[i][0].y,
                i * 1.6f,
                strolls[i]
            );
            f.look = i % 3;
            f.wait = 2 + i;
        }
        // Das Königspaar schreitet gemeinsam durch die Halle in den Hof
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -.8f : .8f;
            Folk f = Add(
                i == 0 ? FolkKing : FolkQueen,
                RoleThrone,
                side,
                KeepZ - ThroneStand,
                0,
                P(side, KeepZ - ThroneStand),
                P(side, KeepZ - 3.4f),
                P(side, KeepZ + 6),
                P(side * 1.2f, 5),
                P(side, KeepZ + 6),
                P(side, KeepZ - 3.6f)
            );
            f.seat = 1;
            f.stop = 1;
            f.wait = 24;
        }
        Add(FolkMagpie, RoleGuard, MagpieSpot.x, MagpieSpot.y, .25f);
        Add(FolkRaven, RoleGuard, StallSpot.x, StallSpot.z - .1f, 0);
        ravenGreeted = false;
        magpieDown = 0;
        ResetTroll();
        if (inuitJailed)
            Add(FolkBuffalo, RoleTorch, TorchSpot.x, TorchSpot.z, 1.5707963f);
        // Neue Bewohner immer ans Ende, sonst verschiebt sich der Takt aller anderen
        Add(FolkFrog, RoleBard, BardSpot.x, BardSpot.y, BardTurn);
        Add(FolkBadger, RoleSmith, SmithSpot.x, SmithSpot.y, 0);
        ResetCourt();
    }

    void TickKnights(float dt)
    {
        biome = BiomeJungle; // milde Luft, siehe RealmLife
        swordHue = Mathf.Repeat(swordHue + dt * cfg.swordColorSpeed, 1);
        foreach (Folk f in knightFolk)
        {
            f.before = f.at;
            f.beforeDir = f.dir;
            float near = Dist(f.at.x - x, f.at.z - z);
            bool sees = near < cfg.folkNotice && !Carried;
            f.notice = Mathf.MoveTowards(
                f.notice,
                sees && f.role != RoleSpar && f.role != RoleRange ? 1 : 0,
                dt * 1.6f
            );
            f.settle = Max(0, f.settle - dt * 1.4f);
            // Geht die Figur hinter ihm vorbei, schaut er nach vorne, statt den Kopf von einer Schulter zur anderen zu reißen
            float side = Delta(Atan2(x - f.at.x, z - f.at.z) - f.dir);
            f.gaze = Lerp(f.gaze, Abs(side) > 2 ? 0 : Mathf.Clamp(side, -1.1f, 1.1f), dt * 5);
            if (Audience && f.role == RoleThrone)
            {
                f.seat = 1;
                f.at = QueenStand + (f.kind == FolkKing ? Vector3.left * 1.6f : Vector3.zero);
                f.dir = f.pace = 0;
                f.counter = CounterNone;
                KeepApart(f,near);
                continue;
            }
            if (Wrathful(f))
                TickWrathful(f, dt);
            else if (f.counter != CounterNone)
                TickCounter(f, dt);
            else if (PartnerBusy(f))
            {
                f.dir += Delta(Atan2(x - f.at.x, z - f.at.z) - f.dir) * Sat(dt * 5);
                f.pace = 0;
                f.settle = 1;
                f.leapFrom = f.at;
            }
            else
                switch (f.role)
                {
                    case RoleSpar:
                        Spar(f, dt);
                        break;
                    case RoleRange:
                        ShootTargets(f, dt);
                        break;
                    case RoleTorch:
                        AimFireTree(f, dt);
                        break;
                    case RoleBard:
                        TickBard(f, dt, near);
                        break;
                    case RoleSmith:
                        TickSmith(f, dt, near);
                        break;
                    default:
                        Stroll(f, dt, near);
                        break;
                }
            f.at.y = Lerp(f.at.y, H(f.at.x, f.at.z), dt * 14);
            KeepApart(f, near);
        }
        TickPrison(dt);
        TickApothecary(dt);
        TickTroll(dt);
        TickSnail(dt);
        TickCourtTalk();
        if (story != StoryDeflect && story != StoryHurl)
            magpieDown = Mathf.MoveTowards(magpieDown, 0, dt * .5f);
        if (!realmGreeted && z < KeepZ + 6 && Abs(x - RealmX) < 7 && !Carried)
        {
            realmGreeted = true;
            Sound("fanfare", .7f * cfg.realmVolume);
            Remark("feedback.king", 4.5f);
        }
    }

    /// <summary>Gehen von Punkt zu Punkt. Wer die Figur bemerkt, bleibt stehen und wendet sich ihr zu.</summary>
    void Stroll(Folk f, float dt, float near)
    {
        float heading = f.dir,
            speed = 0;
        bool polite = f.notice > .5f && f.role != RoleThrone;
        f.wait -= dt;
        if (inuitJailed && f.role == RoleThrone && f.stop == 1)
            f.wait = Max(f.wait, 5); // das Königspaar bleibt bei der Folter sitzen
        if (f.way.Length > 0 && f.wait <= 0 && !polite && f.seat < .02f)
        {
            Vector2 goal = f.way[f.stop];
            float a = RealmX + goal.x - f.at.x,
                c = goal.y - f.at.z,
                far = Dist(a, c);
            if (far < .1f)
            {
                bool throne = f.role == RoleThrone && f.stop == 0;
                f.wait =
                    throne ? cfg.kingRest
                    : f.role == RoleThrone ? (f.stop == 3 ? 6 : 0)
                    : f.kind == FolkNoble ? 3.5f
                    : 1.2f;
                f.stop = (f.stop + 1) % f.way.Length;
            }
            else
            {
                heading = Atan2(a, c);
                // Erst drehen, dann losgehen. Steht die Figur im Weg, warten
                bool blocked =
                    near < 1.1f && Abs(Delta(Atan2(x - f.at.x, z - f.at.z) - heading)) < 1;
                speed = blocked
                    ? 0
                    : FolkSpeed(f)
                        * cfg.folkPace
                        * Sat(1.3f - Abs(Delta(heading - f.dir)))
                        * Sat(.25f + far * 1.5f);
            }
        }
        else if (polite)
            heading = Atan2(x - f.at.x, z - f.at.z);
        else if (f.role == RoleGuard || f.role == RoleThrone && (f.stop == 1 || f.stop == 4))
            heading = 0;
        // Eidechsen huschen in Spurts von Punkt zu Punkt und erstarren dazwischen, Wachen schauen sich ruckartig um
        float quick = 1;
        if (f.kind == FolkLizard && LizardsJerk)
        {
            bool runs = Darts(ref f.dart, speed > 0, dt);
            if (speed > 0)
            {
                heading += .5f * f.dart.swerve * cfg.lizardJerk;
                speed = runs ? DashSpeed(speed, true) : speed * (1 - cfg.lizardJerk);
            }
            else if (!polite)
                heading += .6f * Snappy(clock * .8f, knightFolk.IndexOf(f)) * cfg.lizardJerk;
            quick = Lerp(1, cfg.lizardTurn, cfg.lizardJerk);
        }
        // Vor dem Thron setzen und später wieder aufstehen
        // Erst ganz zum Saal drehen, sonst säße er schräg in der Lehne
        bool sit =
            f.role == RoleThrone
            && f.stop == 1
            && f.wait > .9f
            && (f.seat > 0 || Abs(Delta(f.dir)) < .12f && f.pace < .05f);
        f.seat = Mathf.MoveTowards(f.seat, sit ? 1 : 0, dt * .9f);
        f.dir += Delta(heading - f.dir) * Sat(dt * 3 * quick);
        f.pace = Lerp(f.pace, speed, dt * 5 * quick);
        if (f.pace < .01f)
            return;
        f.at += new Vector3(Sin(f.dir), 0, Cos(f.dir)) * (f.pace * dt);
        f.walked += f.pace * dt;
    }

    /// <summary>Takt des Fechtpaars: Nummer des Schlagwechsels und Fortschritt darin.</summary>
    float SparTime(Folk f, out int beat)
    {
        float t = clock / SparBeat + f.phase;
        beat = Whole(t);
        return t - beat;
    }

    /// <summary>Wer in diesem Schlagwechsel angreift. Nach drei Schlägen wechselt es.</summary>
    static bool Attacks(Folk f, int beat) => beat / 3 % 2 == f.index;

    /// <summary>Jeder achte Schlag ist ein gedrehter Sprung.</summary>
    static bool LeapBeat(int beat) => beat % 8 == 7;

    /// <summary>Die Eidechsen umkreisen einander und treiben sich vor und zurück.</summary>
    void Spar(Folk f, float dt)
    {
        float t = SparTime(f, out int beat),
            // Seitenwechsel im Kampf: je Schlagwechsel ein schneller Satz, dazwischen stehen sie fest
            turn =
                f.phase
                + Lerp(
                    .8f * Sin(clock * .37f + f.phase) * 2.2f + clock * .22f,
                    .75f * Snappy(clock / SparBeat + f.phase, 11 + Whole(f.phase), 4),
                    cfg.lizardJerk
                ),
            push = .32f * Sin((clock / SparBeat + f.phase) * 1.0471976f);
        float side = f.index == 0 ? 1 : -1,
            gap = .98f + .1f * Cos(t * 6.2831853f);
        Vector3 along = new Vector3(Sin(turn), 0, Cos(turn)),
            goal = f.heart + along * (side * gap + push);
        f.pace = Lerp(f.pace, Dist(goal.x - f.at.x, goal.z - f.at.z) / dt, dt * 6);
        f.walked += Min(f.pace, 4) * dt;
        f.at.x = Lerp(goal.x, f.leapFrom.x, Curve(f.settle));
        f.at.z = Lerp(goal.z, f.leapFrom.z, Curve(f.settle));
        f.dir = Atan2(-along.x * side, -along.z * side);
        if (f.index > 0)
            return;
        // Die Klingen treffen sich
        SparTime(f, out int next);
        float last = (clock - dt) / SparBeat + f.phase;
        if (last - Whole(last) < .66f && t >= .66f && beat == next)
        {
            Vector3 clash = f.heart + along * push + Vector3.up * (H(f.at.x, f.at.z) + 1.5f);
            SoundAt("swordClash", .5f * cfg.realmVolume, clash.x, clash.y, clash.z);
            Burst(clash.x, clash.y, clash.z, "kitGlowSpark", 5, .05f);
        }
        else if (last - Whole(last) < .5f && t >= .5f)
            SoundAt("swordSwing", .35f * cfg.realmVolume, f.at.x, f.at.y + 1.4f, f.at.z);
    }

    /// <summary>Zeit im Durchgang. Abseits seines Platzes steht der Büffel mit leeren Händen da.</summary>
    float DrillTime(Folk f) => f.offPost ? 0 : Mathf.Repeat(clock + f.index * 2.9f, DrillSeconds);

    /// <summary>
    /// Führt den Büffel nach einem Gegenangriff an seinen Platz zurück und dreht ihn zur Scheibe. Erst zu Beginn des
    /// nächsten Durchgangs zieht er wieder. Liefert true, solange er damit beschäftigt ist.
    /// </summary>
    bool ReturnsToRange(Folk f, float dt)
    {
        const float toTarget = 1.5707963f;
        float a = RealmX + 9.4f - f.at.x,
            c = RangeTarget(f.index).z - f.at.z,
            far = Dist(a, c),
            speed = 0;
        f.postTime = far > .12f ? f.postTime + dt : 0;
        if (far > .12f)
        {
            f.offPost = true;
            float home = Atan2(a, c);
            if (far > .5f)
            {
                f.dir += Delta(home - f.dir) * Sat(dt * cfg.rangeTurn);
                speed = cfg.rangeWalk * Sat(1.3f - Abs(Delta(home - f.dir)));
            }
            else // die letzten Schritte geht er schon mit Blick zur Scheibe
            {
                f.dir += Delta(toTarget - f.dir) * Sat(dt * cfg.rangeTurn);
                speed = Min(cfg.rangeWalk, far * 3 + .15f);
            }
            StepFolk(f, home, Min(speed, far / dt), dt);
            // Versperrt ihm jemand dauerhaft den Weg, steht er trotzdem wieder an seinem Platz
            if (f.postTime > 12 && D(f.at.x, f.at.z) > 3)
            {
                f.at.x += a;
                f.at.z += c;
            }
        }
        else
            f.dir += Delta(toTarget - f.dir) * Sat(dt * cfg.rangeTurn);
        f.pace = Lerp(f.pace, speed, dt * 9);
        f.walked += f.pace * dt;
        if (f.pace < .02f)
            f.pace = 0;
        if (Abs(Delta(toTarget - f.dir)) > .06f)
            f.offPost = true;
        else if (far <= .12f && Mathf.Repeat(clock + f.index * 2.9f, DrillSeconds) < .5f)
            f.offPost = false;
        return f.offPost;
    }

    /// <summary>Welcher der sechs Schüsse zuletzt fiel (0 bis 5) und wie lange er her ist. -1 = keiner.</summary>
    static int LastShot(float drill, out float since)
    {
        since = 9;
        if (drill < 2.9f || drill >= 5.3f)
            return -1;
        int shot = Whole((drill - 2.9f) / .4f);
        since = drill - 2.9f - shot * .4f;
        return shot;
    }

    /// <summary>Die Büffel ziehen, schießen sechsmal abwechselnd links und rechts und wirbeln die Revolver ein.</summary>
    void ShootTargets(Folk f, float dt)
    {
        if (ReturnsToRange(f, dt))
            return;
        float drill = DrillTime(f);
        int shot = LastShot(drill, out float since);
        if (shot < 0 || since >= 1 / 90f)
            return;
        Vector3 target =
                RangeTarget(f.index)
                + new Vector3(-.12f, 1.45f + .16f * Sin(shot * 2.6f), .18f * Cos(shot * 2.1f)),
            muzzle = f.at + new Vector3(.85f, 1.42f, shot % 2 == 0 ? -.27f : .27f);
        SoundAt("sixShooter", .5f * cfg.realmVolume, muzzle.x, muzzle.y, muzzle.z);
        Burst(muzzle.x, muzzle.y, muzzle.z, "ember", 4, .05f);
        Burst(target.x, target.y, target.z, "ember", 5, .05f);
    }

    /// <summary>Schiebt die Figur sanft weg, statt sie durch die Bewohner laufen zu lassen.</summary>
    void KeepApart(Folk f, float near)
    {
        float room = f.kind == FolkBuffalo ? FolkRoom(f) + .12f : .62f;
        if (near >= room || near < .01f || Carried || Abs(y - f.at.y) > 1.8f)
            return;
        float push = (room - near) * .3f / near;
        Resolve(x + (x - f.at.x) * push, y, z + (z - f.at.z) * push, .304f, 1.859f, true);
        if (solvedFloor > y + .2f)
            return;
        x = solvedX;
        z = solvedZ;
    }
}
