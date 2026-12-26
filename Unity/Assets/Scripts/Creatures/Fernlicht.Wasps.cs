using System.Collections.Generic;
using UnityEngine;

// Düsenwespe der Wüste. Sie schwebt mit zwei Düsen über dem Boden, umkreist die Spielfigur auf Abstand und schießt
// nach einer Vorwarnung winzige Raketen. Die Raketen lenken nur wenig nach: Wer rennt, läuft ihnen davon.
// Werte: Debug-Menü, Seite Animals. Ansatzpunkte der Modelle: Fernlicht.Mounts.cs.
public sealed partial class Fernlicht
{
    class Rocket
    {
        public Animal owner; // Wespe, die sie abschießt
        public float wait; // Zeit bis zum Abschuss
        public int side; // Rohr: 1 = rechts, -1 = links
        public Vector3 at; // Position
        public Vector3 way; // Flugrichtung, Länge 1
        public float flown; // zurückgelegter Weg (m)
        public Vector3 before; // Glättung, siehe Fernlicht.Smoothing.cs
        public Vector3 now;
    }

    const float RocketGap = .22f; // Pause zwischen zwei Raketen eines Angriffs (s)
    const float WaspClimb = 3; // so viel höher steigt sie höchstens, um über ein Hindernis zu sehen (m)
    const float RocketTouch = .38f; // so nah an der Körperachse trifft eine Rakete (m)

    readonly List<Rocket> rockets = new List<Rocket>();

    /// <summary>Verhalten einer Wespe: schweben, umkreisen, vorwarnen und schießen.</summary>
    void WaspFly(int index, Animal e, Species species, float dis, float nightLevel, float dt)
    {
        // Weit über oder unter ihr, zum Beispiel auf einer Greifhaken-Plattform, bemerkt sie die Figur nicht
        if (Notice(e, species, dis, nightLevel, Abs(y + 1.1f - e.y) < 7))
            e.timer = Max(e.timer, .7f);
        e.alert = Max(0, e.alert - dt);
        e.recovery = Max(0, e.recovery - dt);
        if (e.voice <= 0 && dis < 14)
        {
            SoundAt(e.id, e.angry ? .45f : .24f, e.x, e.y, e.z);
            e.voice = Rand(1.6f, 3.4f);
        }
        float t = clock + e.phase;
        float tx = e.ox + 5.2f * Sin(t * .31f),
            tz = e.oz + 4.6f * Cos(t * .24f);
        float speed = species.stroll * cfg.patrol;
        if (e.angry)
        {
            // Auf dem Ring um die Figur seitlich weiterfliegen, jede zweite Wespe andersherum.
            // Hängt sie an einem Hindernis fest, kehrt sie um.
            if (e.circling == 0)
                e.circling = index % 2 == 0 ? 1 : -1;
            e.stuck = e.pace < .12f && e.wind <= 0 && e.flash <= 0 ? e.stuck + dt : 0;
            if (e.stuck > .8f)
            {
                e.circling = -e.circling;
                e.stuck = 0;
            }
            float bearing = Atan2(e.x - x, e.z - z) + e.circling * (.45f + .2f * Sin(t * .7f));
            tx = x + Sin(bearing) * cfg.waspDistance;
            tz = z + Cos(bearing) * cfg.waspDistance;
            speed = species.speed * cfg.chase;
        }
        // Ohne freie Schusslinie steigt sie, bis sie über das Hindernis hinwegsieht
        bool blind = e.angry && e.wind <= 0 && !WaspSees(e);
        e.climb = Mathf.Clamp(e.climb + (blind ? 1.6f : -.5f) * dt, 0, WaspClimb);
        AttackWithRockets(e, species, dis, nightLevel, dt);
        if (e.wind > 0)
            speed *= .25f; // beim Zielen steht sie fast still
        speed *= 1 + cfg.nightRush * nightLevel;
        float wayX = tx - e.x,
            wayZ = tz - e.z,
            far = Max(.001f, Dist(wayX, wayZ));
        speed *= Sat(far * .8f);
        if (e.flash > 0)
        {
            wayX = e.x - x;
            wayZ = e.z - z;
            far = Max(.001f, Dist(wayX, wayZ));
            speed = 2.9f;
        }
        float face = e.angry ? Atan2(x - e.x, z - e.z) : Atan2(wayX, wayZ);
        e.dir += Delta(face - e.dir) * Min(1, dt * cfg.turnRate * species.turn);
        MoveWasp(index, e, species, wayX / far, wayZ / far, speed, dt);
        e.y = Mathf.MoveTowards(
            e.y,
            Max(H(e.x, e.z), H(e.x + wayX / far * 1.3f, e.z + wayZ / far * 1.3f))
                + cfg.waspHeight
                + e.climb
                + .14f * Sin(t * 2.1f),
            dt * 4.5f
        );
    }

    /// <summary>Bewegt eine Wespe, ohne die Wüste zu verlassen oder in Hindernisse und Hänge zu fliegen.</summary>
    void MoveWasp(
        int index,
        Animal e,
        Species species,
        float wayX,
        float wayZ,
        float speed,
        float dt
    )
    {
        float oldX = e.x,
            oldZ = e.z;
        Vector2 apart = KeepApart(index, species);
        Resolve(
            e.x + (wayX * speed + apart.x) * dt,
            e.y - .35f,
            e.z + (wayZ * speed + apart.y) * dt,
            species.radius,
            .7f,
            false
        );
        float a = solvedX,
            c = solvedZ,
            ground = H(a, c);
        if (
            Zone(a, c) == species.biome
            && Edge(a, c) < -2.4f
            && (DX(a, c) < 67) == (DX(e.x, e.z) < 67)
            && ground > -1
            && ground < e.y - .45f
        )
        {
            e.x = a;
            e.z = c;
        }
        float dx = e.x - oldX,
            dz = e.z - oldZ;
        e.pace = Lerp(e.pace, Sat(Dist(dx, dz) / (dt * 4)), dt * 8);
        // Beim Vorwärtsfliegen senkt sie den Kopf
        float forward = (dx * Sin(e.dir) + dz * Cos(e.dir)) / dt;
        e.slope = Lerp(e.slope, Mathf.Clamp(forward * .07f, -.35f, .35f), dt * 6);
    }

    /// <summary>Vorwarnung und Abschuss.</summary>
    void AttackWithRockets(Animal e, Species species, float dis, float nightLevel, float dt)
    {
        if (e.wind > 0)
        {
            e.wind -= dt;
            if (e.wind > 0)
                return;
            e.wind = 0;
            e.recovery = .33f;
            FireRockets(e);
        }
        else if (e.angry && dis < species.strike && e.timer <= 0 && grapple <= 0)
        {
            if (!WaspSees(e))
            {
                e.timer = .3f;
                return;
            }
            e.wind = e.windSpan = species.windup * Mathf.Lerp(1, cfg.nightWindup, nightLevel);
            e.timer = species.cooldown * Mathf.Lerp(1, cfg.nightPause, nightLevel);
            SoundAt("waspAtk", .6f, e.x, e.y, e.z);
        }
    }

    /// <summary>Freie Schusslinie: kein Hindernis und kein Gelände zwischen Wespe und Spielfigur.</summary>
    bool WaspSees(Animal e)
    {
        float dx = x - e.x,
            dy = y + 1.1f - e.y,
            dz = z - e.z;
        if (Segment(e.x, e.y, e.z, dx, dy, dz, .05f, false) < .97f)
            return false;
        for (int i = 1; i < 10; i++)
            if (H(e.x + dx * i * .1f, e.z + dz * i * .1f) > e.y + dy * i * .1f)
                return false;
        return true;
    }

    /// <summary>Lädt die Raketen eines Angriffs. Sie verlassen die Rohre nacheinander, siehe TickRockets.</summary>
    void FireRockets(Animal e)
    {
        for (int i = 0; i < Mathf.RoundToInt(cfg.waspSalvo); i++)
            rockets.Add(
                new Rocket
                {
                    owner = e,
                    wait = i * RocketGap,
                    side = i % 2 == 0 ? 1 : -1,
                }
            );
    }

    /// <summary>Mündung eines Raketenrohrs in der Welt.</summary>
    Vector3 WaspMuzzle(Animal e, int side)
    {
        Vector3 local = (WaspTubeAt + WaspMuzzleAt) * WaspScale;
        local.x = (WaspTubeAt.x + WaspMuzzleAt.x) * side * WaspScale;
        return new Vector3(e.x, e.y, e.z) + Rotation(e.dir, 0, 0) * local;
    }

    /// <summary>Bewegt alle Raketen und prüft Spielfigur, Hindernisse und Boden.</summary>
    void TickRockets(float dt)
    {
        for (int i = rockets.Count - 1; i >= 0; i--)
        {
            Rocket r = rockets[i];
            if (r.wait >= 0)
            {
                r.wait -= dt;
                // Ist die Wespe vorher besiegt, bleiben ihre Raketen im Rohr
                if (r.owner.health <= 0)
                    rockets.RemoveAt(i);
                else if (r.wait < 0)
                    LaunchRocket(r);
                continue;
            }
            var chest = new Vector3(x, y + (sneak ? .8f : 1.05f), z);
            Vector3 wish = chest - r.at;
            if (Vector3.Dot(wish, r.way) > 0 && state != StateRescue)
                r.way = Vector3
                    .RotateTowards(r.way, wish.normalized, cfg.waspRocketSteer * dt, 0)
                    .normalized;
            Vector3 step = r.way * (cfg.waspRocketSpeed * dt);
            float free = Segment(r.at.x, r.at.y, r.at.z, step.x, step.y, step.z, .04f, false);
            r.at += step * free;
            r.flown += step.magnitude;
            bool touch = BodyGap(r.at) < RocketTouch;
            if (
                !touch
                && free > .999f
                && r.at.y > Max(H(r.at.x, r.at.z), -.98f) + .04f
                && r.flown < cfg.waspRocketRange
            )
                continue;
            rockets.RemoveAt(i);
            Explode(r, touch);
        }
    }

    void LaunchRocket(Rocket r)
    {
        r.at = WaspMuzzle(r.owner, r.side);
        r.owner.blow = 0; // jeder Abschuss gibt einen eigenen Rückstoß
        r.way = (new Vector3(x, y + (sneak ? .8f : 1.05f), z) - r.at).normalized;
        SoundAt("waspRocket", .6f, r.at.x, r.at.y, r.at.z);
        Burst(r.at.x, r.at.y, r.at.z, "ember", 3, .05f);
    }

    /// <summary>Abstand eines Punktes zur Körperachse der Spielfigur.</summary>
    float BodyGap(Vector3 point)
    {
        float height = Mathf.Clamp(point.y, y + .2f, y + (sneak ? 1.15f : 1.6f));
        return Dist(Dist(point.x - x, point.z - z), point.y - height);
    }

    /// <summary>Eine Rakete zerplatzt. Ein direkter Treffer kostet vollen Schaden, daneben nimmt er mit dem Abstand ab.</summary>
    void Explode(Rocket r, bool direct)
    {
        Burst(r.at.x, r.at.y, r.at.z, "flame", 7, .11f);
        Burst(r.at.x, r.at.y, r.at.z, "ember", 6, .07f);
        SoundAt("rocketHit", .6f, r.at.x, r.at.y, r.at.z);
        float part = direct ? 1 : 1 - .7f * BodyGap(r.at) / Max(.01f, cfg.waspBlast);
        if (direct || part > .3f)
            Pain(AnimalDamage(r.owner, NightLevel()) * part);
    }

    /// <summary>Abgeschossene Wespe: trudelt zu Boden.</summary>
    void DropWasp(Animal e, float dt)
    {
        float ground = H(e.x, e.z) + .28f;
        float since = 3.24f - e.death;
        e.y = Max(ground, e.y - dt * (1.5f + since * 11));
    }

    /// <summary>Düsenwespe. Beim Zielen krümmt sie den Hinterleib vor, die Rohre glühen und die Düsen fauchen.</summary>
    void DrawWasp(Animal e, Pose p, float sink)
    {
        float forward = -.16f * p.strike - .25f * p.recoil;
        Root(
            e.x + Sin(e.dir) * forward,
            e.y - sink * .35f,
            e.z + Cos(e.dir) * forward,
            e.dir + 5 * p.fallen,
            e.slope - .14f * p.charge + .22f * p.strike,
            .1f * Sin(p.time * 1.7f) * (1 - p.fallen)
                + 2.7f * p.fallen
                + .12f * p.recoil * Sin(clock * 47),
            WaspScale
        );
        Put("waspBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        for (int s = -1; s <= 1; s += 2)
        {
            float beat = p.fallen > .2f ? .5f : .75f * Sin(clock * 71 + s);
            Put(
                "waspWing",
                WaspWingAt.x * s,
                WaspWingAt.y,
                WaspWingAt.z,
                0,
                0,
                s * (.35f + beat),
                s,
                1,
                1,
                true
            );
            for (int i = 0; i < 3; i++)
                Put(
                    "waspLeg",
                    waspLegsAt[i].x * s,
                    waspLegsAt[i].y,
                    waspLegsAt[i].z,
                    0,
                    .3f * p.pace + .12f * Sin(p.time * 3 + i * 1.3f + s) + .5f * p.fallen,
                    0,
                    s,
                    1,
                    1,
                    true
                );
            Put(
                "waspTube",
                WaspTubeAt.x * s,
                WaspTubeAt.y,
                WaspTubeAt.z - .06f * p.strike,
                0,
                0,
                0,
                s,
                1,
                1,
                true
            );
            DrawWaspJet(p, s);
            parent = body;
        }
        Put(
            "waspBelly",
            WaspBellyAt.x,
            WaspBellyAt.y,
            WaspBellyAt.z,
            .06f * Sin(p.time * 2.3f),
            -.25f - .55f * p.charge + .06f * Sin(p.time * 4.1f) - .3f * p.fallen,
            0,
            1,
            1,
            1,
            true
        );
        Joint(
            "waspHead",
            WaspHeadAt.x,
            WaspHeadAt.y,
            WaspHeadAt.z,
            .3f * Sin(p.time * 1.4f) * (1 - p.angry),
            .12f * p.charge,
            .1f * Sin(p.time * 1.9f)
        );
        Eyes(p, WaspEyesAt.y, WaspEyesAt.z, WaspEyesAt.x);
        parent = body;
        if (p.charge <= .05f || p.fallen > 0)
            return;
        // Glut in den Rohren: das Warnsignal vor dem Abschuss
        creatureRendering = false;
        float glow = (.02f + .05f * p.charge) * (1 + .25f * Sin(clock * 31)) * FlameGlow();
        for (int s = -1; s <= 1; s += 2)
            Put(
                "ember",
                (WaspTubeAt.x + WaspMuzzleAt.x) * s,
                WaspTubeAt.y + WaspMuzzleAt.y,
                WaspTubeAt.z + WaspMuzzleAt.z,
                clock * 5,
                0,
                0,
                glow,
                glow,
                glow,
                true
            );
        creatureRendering = true;
    }

    /// <summary>Triebwerk samt Flamme. Im Schwebeflug zeigt es schräg nach unten, bei Tempo nach hinten.</summary>
    void DrawWaspJet(Pose p, int side)
    {
        Joint(
            "waspJet",
            WaspJetAt.x * side,
            WaspJetAt.y,
            WaspJetAt.z,
            0,
            -.95f + .7f * p.pace,
            0,
            1,
            side
        );
        if (p.fallen > .1f || cfg.waspJetSize <= 0)
            return;
        creatureRendering = false;
        float flicker = 1 + .22f * Sin(clock * 43 + side * 1.9f) + .1f * Sin(clock * 97);
        float jet = cfg.waspJetSize * FlameGlow(),
            length = jet * flicker * (.36f + .24f * p.pace + .12f * p.charge),
            width = jet * (.32f + .08f * flicker);
        Put(
            "jetFlame",
            WaspNozzleAt.x,
            WaspNozzleAt.y,
            WaspNozzleAt.z,
            0,
            0,
            0,
            width,
            width,
            length,
            true
        );
        creatureRendering = true;
    }

    /// <summary>Zeichnet fliegende Raketen mit Flamme und kurzer Rauchspur.</summary>
    void DrawRockets()
    {
        // Im Pausenbild bleiben sie stehen, beim Tod der Figur fliegen sie zu Ende
        int shown = state == StatePaused ? resumeState : state;
        if (
            shown != StatePlaying
            && shown != StateDying
            && shown != StateDead
            && shown != StateRescue
        )
            return;
        float size = cfg.waspRocketSize;
        foreach (Rocket r in rockets)
        {
            if (r.wait >= 0)
                continue;
            float heading = Atan2(r.way.x, r.way.z),
                tilt = -Mathf.Asin(Mathf.Clamp(r.way.y, -1, 1));
            Root(r.at.x, r.at.y, r.at.z, heading, tilt, clock * 9, size);
            Put("waspRocket", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            float flicker = 1 + .25f * Sin(clock * 61 + r.side),
                jet = .22f * FlameGlow();
            Put("jetFlame", 0, 0, RocketTail, 0, 0, 0, jet, jet, jet * flicker, true);
            int puffs = Mathf.Min(6, Whole(r.flown / .24f));
            for (int i = 1; i <= puffs; i++)
            {
                float back = (.12f + i * .24f) * size;
                Obj(
                    "coal",
                    r.at.x - r.way.x * back,
                    r.at.y - r.way.y * back + .012f * i,
                    r.at.z - r.way.z * back,
                    i + clock,
                    (.03f + .012f * i) * size
                );
            }
        }
    }
}
