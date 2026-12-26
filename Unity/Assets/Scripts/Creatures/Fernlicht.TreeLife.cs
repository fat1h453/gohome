using System.Collections.Generic;
using UnityEngine;

// Leben in den Dschungelbäumen: Affen klettern an Stämmen, hängen kopfüber am Schwanz und schwingen an Lianen von Baum
// zu Baum. Papageien setzen sich zwischen zwei Runden auf Äste. Kommt die Spielfigur einem Affen zu nahe, lässt er sich
// fallen und greift an wie bisher. Werte: Debug-Menü, Seite Wildlife.
public sealed partial class Fernlicht
{
    // Abschnitte des Kletterns, Animal.play
    const int PlayNone = 0;
    const int PlayWalk = 1; // läuft zum Baum
    const int PlayClimb = 2; // am Stamm nach oben
    const int PlayOut = 3; // vom Stamm auf den Ast
    const int PlayHang = 4; // hängt kopfüber am Schwanz
    const int PlaySwing = 5; // an der Liane zum nächsten Baum
    const int PlayBack = 6; // vom Ast zurück an den Stamm
    const int PlayDown = 7; // am Stamm nach unten
    const int PlayDrop = 8; // lässt sich fallen

    const float SwingReach = .55f; // Zeit, in der die Liane herankommt (s)
    const float SwingSeconds = 1.9f; // Dauer des Schwungs von Baum zu Baum (s)
    const float BranchSight = 48; // so weit sind Äste zu sehen (m)
    const float PerchRound = 46; // Dauer einer Runde aus Fliegen und Sitzen (s)

    readonly List<Thing> climbTrees = new List<Thing>();
    Thing climbKey; // erstes Objekt der Welt, zu der climbTrees gehört
    readonly Thing[] perchTree = new Thing[7];
    readonly int[] perchRound = { -1, -1, -1, -1, -1, -1, -1 };

    /// <summary>Alle Urwaldbäume, an denen geklettert wird.</summary>
    List<Thing> ClimbTrees()
    {
        Thing key = props.Count > 0 ? props[0] : null;
        if (climbKey == key)
            return climbTrees;
        climbKey = key;
        climbTrees.Clear();
        for (int i = 0; i < perchRound.Length; i++)
            perchRound[i] = -1;
        foreach (Thing t in props)
            if (t.id == "canopy0" && Zone(t.x, t.z) == BiomeJungle && Edge(t.x, t.z) < -4)
                climbTrees.Add(t);
        return climbTrees;
    }

    // ---------------------------------------------------------------- Äste

    static float BranchAngle(Thing tree) => tree.a * 3.7f + tree.x * .9f;

    static float BranchHeight(Thing tree) => tree.y + 3.05f * tree.s;

    /// <summary>Halbmesser des Stamms in der Höhe up über dem Boden.</summary>
    float TrunkRadius(Thing tree, float up) => tree.s * Lerp(.66f, .43f, up / (3 * tree.s));

    /// <summary>Stelle auf dem Ast, along Meter vom Stamm entfernt (bei Baumgröße 1).</summary>
    static Vector3 OnBranch(Thing tree, float along)
    {
        float turn = BranchAngle(tree),
            gap = (.35f + along) * tree.s;
        return new Vector3(tree.x + Sin(turn) * gap, BranchHeight(tree), tree.z + Cos(turn) * gap);
    }

    void DrawBranches()
    {
        if (biome != BiomeJungle && Dist(cx, cz) > 110)
            return;
        foreach (Thing tree in ClimbTrees())
        {
            float far = D(tree.x, tree.z);
            if (far > BranchSight || Ahead(tree.x, tree.z) < -4)
                continue;
            float grow = tree.s * Sat((BranchSight - far) * .25f);
            Vector3 root = OnBranch(tree, 0);
            Obj("kitBranch", root.x, root.y, root.z, BranchAngle(tree), grow);
        }
    }

    // ---------------------------------------------------------------- Affen

    static bool MonkeyAloft(Animal e) => e.play >= PlayClimb;

    void StopPlay(Animal e)
    {
        e.play = PlayNone;
        e.playPause = Random.Range(3f, 9f) / Max(.1f, cfg.monkeyPlay);
        e.mood.hang = e.mood.grip = e.mood.cling = 0;
    }

    void NextPlay(Animal e, int play)
    {
        e.play = play;
        e.playTime = 0;
        e.playFrom = new Vector3(e.x, e.y, e.z);
    }

    /// <summary>
    /// Klettern, Hängen und Schwingen eines Affen. Liefert true, solange das seine Bewegung bestimmt. land = true holt
    /// ihn auf den Boden, zum Beispiel für den Schlaf.
    /// </summary>
    bool MonkeyPlay(int index, Animal e, float dt, bool land = false)
    {
        bool leave = land || e.angry || e.flash > 0;
        if (e.play == PlayNone)
        {
            e.playPause -= dt;
            if (leave || cfg.monkeyPlay <= 0 || e.playPause > 0)
                return false;
            e.playTree = NearTree(e.ox, e.oz, 0, 13, null);
            if (e.playTree == null)
            {
                e.playPause = 8;
                return false;
            }
            NextPlay(e, PlayWalk);
        }
        e.playTime += dt;
        if (leave && e.play == PlayWalk)
        {
            StopPlay(e);
            return false;
        }
        if (leave && e.play != PlayDrop)
            NextPlay(e, PlayDrop);
        e.playVine += dt;
        Thing tree = e.playTree;
        Species species = SpeciesOf(e);
        switch (e.play)
        {
            case PlayWalk:
                WalkFriend(index, e, tree.x, tree.z, species.stroll * 1.7f * cfg.patrol, dt);
                float gap = Dist(e.x - tree.x, e.z - tree.z);
                if (gap < TrunkRadius(tree, .3f) + species.radius + .5f)
                {
                    e.playTurn = Atan2(e.x - tree.x, e.z - tree.z);
                    e.playUp = 0;
                    NextPlay(e, PlayClimb);
                }
                else if (e.playTime > 14)
                    StopPlay(e);
                break;
            case PlayClimb:
                Cling(e, tree, BranchHeight(tree) - tree.y - .75f, dt);
                if (e.playUp >= BranchHeight(tree) - tree.y - .76f)
                    NextPlay(e, PlayOut);
                break;
            case PlayOut:
                GoHanging(e, tree, Curve(Sat(e.playTime / .9f)), dt);
                if (e.playTime >= .9f)
                {
                    NextPlay(e, PlayHang);
                    e.playSpan = cfg.monkeyHang * Random.Range(.6f, 1.4f);
                }
                break;
            case PlayHang:
                GoHanging(e, tree, 1, dt);
                if (e.playTime < e.playSpan)
                    break;
                e.playNext = Random.value < cfg.monkeySwing ? NearTree(tree.x, tree.z, 4.5f, 13, tree) : null;
                NextPlay(e, e.playNext == null ? PlayBack : PlaySwing);
                if (e.play == PlaySwing && !StartSwing(e))
                    NextPlay(e, PlayBack);
                break;
            case PlaySwing:
                Swing(e, dt);
                break;
            case PlayBack:
                GoHanging(e, tree, 1 - Curve(Sat(e.playTime / .9f)), dt);
                if (e.playTime >= .9f)
                    NextPlay(e, PlayDown);
                break;
            case PlayDown:
                Cling(e, tree, 0, dt);
                if (e.playUp <= .02f)
                    StopPlay(e);
                break;
            case PlayDrop:
                float ground = H(e.x, e.z);
                e.y = Max(ground, e.y - dt * (1.5f + 15 * e.playTime));
                Ease(ref e.mood.hang, 0, dt * 5);
                Ease(ref e.mood.cling, 0, dt * 6);
                Ease(ref e.mood.grip, 0, dt * 6);
                e.dir += Delta(Atan2(x - e.x, z - e.z) - e.dir) * Min(1, dt * 7);
                e.pace = Lerp(e.pace, 0, dt * 9);
                if (e.y > ground)
                    break;
                Resolve(e.x, e.y, e.z, species.radius, 1.19f, false); // nicht im Stamm stehen
                e.x = solvedX;
                e.z = solvedZ;
                e.y = H(e.x, e.z);
                StopPlay(e);
                Burst(e.x, e.y + .1f, e.z, "coal", 6, .06f);
                break;
        }
        e.slope = Lerp(e.slope, 0, dt * 8);
        return e.play != PlayNone;
    }

    static void Ease(ref float value, float goal, float step) => value = Mathf.MoveTowards(value, goal, step);

    /// <summary>Hält sich am Stamm fest und klettert zur Höhe goal. Dabei kommt er auf die Seite des Astes.</summary>
    void Cling(Animal e, Thing tree, float goal, float dt)
    {
        float before = e.playUp;
        e.playUp = Mathf.MoveTowards(e.playUp, goal, cfg.monkeyClimb * dt);
        if (goal > 0)
            e.playTurn += Delta(BranchAngle(tree) + .5f - e.playTurn) * Min(1, dt * 1.6f);
        float gap = TrunkRadius(tree, e.playUp) + .14f,
            part = Curve(Sat(e.playTime / .45f));
        var at = new Vector3(tree.x + Sin(e.playTurn) * gap, 0, tree.z + Cos(e.playTurn) * gap);
        at.y = Lerp(H(at.x, at.z), tree.y, Sat(e.playUp)) + e.playUp;
        PlaceMonkey(e, Vector3.Lerp(e.playFrom, at, part));
        e.dir += Delta(e.playTurn + 3.14159f - e.dir) * Min(1, dt * 9);
        e.stride += Abs(e.playUp - before) * 5.5f;
        e.pace = Lerp(e.pace, .55f, dt * 9);
        Ease(ref e.mood.cling, 1, dt * 4);
        Ease(ref e.mood.grip, 0, dt * 4);
        Ease(ref e.mood.hang, 0, dt * 4);
    }

    /// <summary>Bewegung zwischen Stamm (part 0) und Hängeplatz unter dem Ast (part 1).</summary>
    void GoHanging(Animal e, Thing tree, float part, float dt)
    {
        Vector3 hang = OnBranch(tree, 1.05f);
        hang.y -= 1.32f;
        float up = BranchHeight(tree) - tree.y - .75f,
            turn = BranchAngle(tree) + .5f,
            gap = TrunkRadius(tree, up) + .14f;
        var trunk = new Vector3(tree.x + Sin(turn) * gap, tree.y + up, tree.z + Cos(turn) * gap);
        Vector3 goal = Vector3.Lerp(trunk, hang, part);
        goal += Vector3.up * (.25f * Sin(part * 3.14159f));
        // Nach einem kurzen Aufstieg ist er noch nicht auf der Seite des Astes
        PlaceMonkey(e, e.play == PlayOut ? Vector3.Lerp(e.playFrom, goal, Curve(Sat(e.playTime / .7f))) : goal);
        e.playUp = up;
        e.playTurn = turn;
        float face = Lerp(turn + 3.14159f, turn + 1.5708f, part);
        e.dir += Delta(face - e.dir) * Min(1, dt * 6);
        e.pace = Lerp(e.pace, 0, dt * 7);
        e.mood.hang = part;
        e.mood.cling = 1 - part;
        Ease(ref e.mood.grip, 0, dt * 4);
    }

    /// <summary>
    /// Legt fest, wo die Liane hängt, die den Affen zum nächsten Baum trägt. Liefert false, wenn ein Hügel im Weg ist.
    /// </summary>
    bool StartSwing(Animal e)
    {
        Thing goal = e.playNext;
        Vector3 from = OnBranch(e.playTree, 1.05f);
        from.y -= .85f; // Höhe der Hände
        float turn = Atan2(from.x - goal.x, from.z - goal.z),
            up = 2.1f * goal.s,
            gap = TrunkRadius(goal, up) + .3f;
        var to = new Vector3(goal.x + Sin(turn) * gap, goal.y + up + 1.35f, goal.z + Cos(turn) * gap);
        e.playFrom = from;
        e.playTo = to;
        float half = Max(1, Dist(to.x - from.x, to.z - from.z) * .5f);
        e.playRope = Max(4.6f, half * 1.45f);
        // Eine längere Liane schwingt flacher. So bleiben die Füße auf dem ganzen Weg über dem Boden.
        bool clear = false;
        for (int i = 0; i < 5 && !clear; i++)
        {
            float flat = Sqrt(e.playRope * e.playRope - half * half);
            e.playPivot = (from + to) * .5f + Vector3.up * flat;
            clear = true;
            for (float phase = -.8f; phase < .85f && clear; phase += .2f)
            {
                Vector3 hands = SwingHands(e, phase);
                clear = hands.y - 1.35f > H(hands.x, hands.z) + .1f;
            }
            if (!clear)
                e.playRope *= 1.25f;
        }
        if (!clear)
            return false;
        e.playVine = 0;
        SoundAt("vine", .35f, from.x, from.y, from.z);
        return true;
    }

    /// <summary>Hände des Affen an der Liane. Abflug und Ankunft liegen nicht genau auf dem Bogen, das gleicht sich aus.</summary>
    Vector3 SwingHands(Animal e, float phase)
    {
        Vector3 hands = VineEnd(e, phase);
        hands.y += Lerp(e.playFrom.y - VineEnd(e, -1).y, e.playTo.y - VineEnd(e, 1).y, phase * .5f + .5f);
        return hands;
    }

    /// <summary>Winkel der Liane von -1 (Abflug) bis 1 (Ankunft), danach pendelt sie leer aus.</summary>
    static float SwingPhase(float time) =>
        time < SwingReach ? -1
        : time < SwingReach + SwingSeconds ? -Cos((time - SwingReach) / SwingSeconds * 3.14159f)
        : Cos((time - SwingReach - SwingSeconds) * 1.65f) * Mathf.Exp(-(time - SwingReach - SwingSeconds) * .5f);

    /// <summary>Ende der Liane in der Welt.</summary>
    Vector3 VineEnd(Animal e, float phase)
    {
        Vector3 way = e.playTo - e.playFrom;
        float half = Max(1, Dist(way.x, way.z) * .5f),
            widest = Mathf.Asin(Min(.95f, half / e.playRope)),
            angle = widest * phase;
        way.y = 0;
        return e.playPivot + way.normalized * (e.playRope * Sin(angle)) + Vector3.down * (e.playRope * Cos(angle));
    }

    void Swing(Animal e, float dt)
    {
        float phase = SwingPhase(e.playTime),
            reach = Curve(Sat(e.playTime / SwingReach));
        Vector3 goal = SwingHands(e, phase) + Vector3.down * 1.35f;
        Vector3 hang = OnBranch(e.playTree, 1.05f);
        hang.y -= 1.32f;
        PlaceMonkey(e, Vector3.Lerp(hang, goal, reach));
        e.mood.hang = 1 - reach;
        e.mood.grip = reach;
        e.mood.cling = 0;
        Vector3 way = e.playTo - e.playFrom;
        e.dir += Delta(Atan2(way.x, way.z) - e.dir) * Min(1, dt * 7);
        e.slope = -.75f * phase * reach;
        e.stride += dt * 3;
        if (e.playTime < SwingReach + SwingSeconds)
            return;
        e.playTree = e.playNext;
        e.playTurn = Atan2(-way.x, -way.z);
        e.playUp = 2.1f * e.playTree.s;
        // Sein Revier wandert mit, sonst könnte er von hier aus nicht mehr angreifen (Species.leash)
        if (Dist(e.x - e.ox, e.z - e.oz) > SpeciesOf(e).leash - 5)
        {
            e.ox = e.x;
            e.oz = e.z;
        }
        SoundAt("monkey", .3f, e.x, e.y + 1, e.z);
        // Nach einem Schwung klettert er meist weiter nach oben, sonst hinunter
        NextPlay(e, Random.value < .6f ? PlayClimb : PlayDown);
    }

    static void PlaceMonkey(Animal e, Vector3 at)
    {
        e.x = at.x;
        e.y = at.y;
        e.z = at.z;
    }

    /// <summary>Zufälliger Baum im Abstand near bis far, dessen Weg dorthin kein anderer Stamm versperrt.</summary>
    Thing NearTree(float a, float c, float near, float far, Thing from)
    {
        List<Thing> trees = ClimbTrees();
        Thing found = null;
        int count = 0;
        foreach (Thing t in trees)
        {
            float gap = Dist(t.x - a, t.z - c);
            if (t == from || gap < near || gap > far || TreeTaken(t) || from != null && Blocked(from, t))
                continue;
            count++;
            if (Random.Range(0, count) == 0)
                found = t;
        }
        return found;
    }

    /// <summary>Auf diesem Ast sitzt schon jemand.</summary>
    bool TreeTaken(Thing tree)
    {
        foreach (Animal other in creatures)
            if (other.play != PlayNone && other.health > 0 && (other.playTree == tree || other.playNext == tree))
                return true;
        for (int i = 0; i < perchTree.Length; i++)
            if (perchTree[i] == tree && PerchPart(i) > 0)
                return true;
        return false;
    }

    bool Blocked(Thing from, Thing to)
    {
        foreach (Thing t in ClimbTrees())
        {
            if (t == from || t == to)
                continue;
            float dx = to.x - from.x,
                dz = to.z - from.z,
                along = Sat(((t.x - from.x) * dx + (t.z - from.z) * dz) / (dx * dx + dz * dz));
            if (Dist(t.x - from.x - dx * along, t.z - from.z - dz * along) < 1.3f)
                return true;
        }
        return false;
    }

    /// <summary>Lianen, an denen gerade ein Affe schwingt oder die danach auspendeln und sich hochziehen.</summary>
    void DrawVines()
    {
        const float fade = 3.2f;
        foreach (Animal e in creatures)
        {
            if (e.kind != KindMonkey || e.playRope <= 0)
                continue;
            float time = e.playVine,
                over = time - SwingReach - SwingSeconds;
            if (over > fade || e.play == PlayNone && over < 0 || D(e.playPivot.x, e.playPivot.z) > BranchSight)
                continue;
            Vector3 end = e.play == PlaySwing ? SwingHands(e, SwingPhase(time)) : VineEnd(e, SwingPhase(time));
            float length = Curve(Sat(time / SwingReach)) * (1 - Curve(Sat(over / fade)));
            Vector3 way = (end - e.playPivot) * (1.12f * length);
            if (way.magnitude < .05f)
                continue;
            parent = Matrix4x4.TRS(
                e.playPivot,
                Quaternion.FromToRotation(Vector3.down, way),
                new Vector3(.035f, way.magnitude, .035f)
            );
            Put("kitVine", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }

    // ---------------------------------------------------------------- Papageien

    /// <summary>Anteil, mit dem ein Papagei auf seinem Ast sitzt: 0 = kreist, 1 = sitzt.</summary>
    float PerchPart(int i)
    {
        if (biome != BiomeJungle || cfg.parrotPerch <= 0 || perchTree[i] == null)
            return 0;
        float part = Loop(clock / PerchRound + i * .381f, 1);
        return Curve(Sat(part / .13f)) * Curve(Sat((cfg.parrotPerch - part) / .13f));
    }

    /// <summary>Setzt den Vogel zwischen seinen Runden auf einen Ast in der Nähe der Spielfigur, siehe BirdOrbit.</summary>
    void PerchBird(int i, Animal bird)
    {
        if (biome != BiomeJungle || cfg.parrotPerch <= 0)
            return;
        int round = Whole(clock / PerchRound + i * .381f);
        if (perchRound[i] != round || climbKey != (props.Count > 0 ? props[0] : null))
        {
            ClimbTrees();
            perchRound[i] = round;
            perchTree[i] = null;
            perchTree[i] = NearTree(x, z, 5, 26, null);
        }
        float part = PerchPart(i);
        if (part <= 0)
            return;
        Vector3 seat = OnBranch(perchTree[i], .75f + .5f * (i % 2));
        // Sitzend schaut er sich ab und zu um
        float look = BranchAngle(perchTree[i]) + 1.5708f + .8f * Curve(Sat(Sin(clock * .5f + i * 2) * 3));
        BlendBird(bird, seat + Vector3.up * (.21f * perchTree[i].s), look, part);
    }
}
