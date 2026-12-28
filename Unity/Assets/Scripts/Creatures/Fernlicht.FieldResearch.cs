using System.Collections.Generic;
using UnityEngine;

public sealed partial class Fernlicht
{
    int workshopStage, inspectTask, patrolIndex;
    float benchProgress, inspectTime, inspectPause, routeRetry;
    Vector3 benchSpot, lastBenchRequest, lastBenchGoal;
    readonly Stack<Vector3> studyPath = new Stack<Vector3>();
    readonly Queue<Vector2Int> studyQueue = new Queue<Vector2Int>();
    readonly Dictionary<Vector2Int, Vector2Int> studyPrevious = new Dictionary<Vector2Int, Vector2Int>();
    bool workCacheValid;
    float stuckTime;
    Vector3 cachedWork, lastTerminal;
    bool trollFixed;
    Vector3 trollRestAt;
    float trollRestDir;
    float BuildFraction => workshopStage == 2 ? 1 : benchProgress;
    Vector3 WreckPoint(float side, float front)
    {
        float a = WreckX + Cos(WreckTurn) * side + Sin(WreckTurn) * front;
        float c = WreckZ - Sin(WreckTurn) * side + Cos(WreckTurn) * front;
        return new Vector3(a, H(a,c), c);
    }

    Vector3 BenchPoint
    {
        get
        {
            Vector3 req = new Vector3(Max(1, cfg.benchLeft + cfg.benchStandX),
                cfg.benchForward + cfg.benchStandZ, cfg.benchClear + cfg.monitorSize);
            Vector3 savePoint = new Vector3(terminal.x,terminal.y,terminal.z);
            if (lastBenchRequest != req || lastTerminal != savePoint)
            {
                lastTerminal = savePoint;
                workCacheValid = false;
                lastBenchRequest = req;
                benchSpot = WreckPoint(req.x, req.y);
                float best = float.MaxValue;
                for (int i = 0; i < 145; ++i)
                {
                    float r = .55f * Sqrt(i), angle = i * 2.4f;
                    Vector3 q = WreckPoint(Max(1, req.x + r * Cos(angle)), req.y + r * Sin(angle));
                    if (Dist(q.x - terminal.x, q.z - terminal.z) < 3 + cfg.monitorSize) continue;
                    Resolve(q.x, q.y, q.z, Max(cfg.benchClear, cfg.monitorSize * .82f), 2, false);
                    float cost = r + 30 * Dist(solvedX - q.x, solvedZ - q.z) + 10 * Max(0, solvedFloor - q.y);
                    if (cost >= best) continue;
                    best = cost;
                    benchSpot = q;
                    if (cost < .01f) break;
                }
            }
            return benchSpot + Vector3.up * cfg.benchStandY;
        }
    }

    Vector3 WorkSpot
    {
        get
        {
            Vector3 p = BenchPoint;
            if (workCacheValid) return cachedWork;
            Vector3 toward = new Vector3(-p.x, 0, -p.z).normalized;
            p += toward * (.95f + .68f * cfg.monitorSize);
            p.y = H(p.x, p.z);
            Resolve(p.x, p.y, p.z, .43f, 1.4f, false);
            workCacheValid = true;
            return cachedWork = new Vector3(solvedX, H(solvedX, solvedZ), solvedZ);
        }
    }

    void PushFromBench(ref float a, ref float c, float radius)
    {
        Vector3 p = benchSpot;
        Vector2 away = new Vector2(a - p.x, c - p.z);
        float min = radius + Max(.34f, cfg.monitorSize * .65f);
        if (away.sqrMagnitude >= min * min) return;
        away = away.sqrMagnitude < .00001f ? Vector2.right : away.normalized;
        a = p.x + away.x * min;
        c = p.z + away.y * min;
    }

    void PlaceInventor(int phase)
    {
        workshopStage = phase;
        inspectTask = 0;
        benchProgress = routeRetry = 0;
        studyPath.Clear();
        if (inventor == null) return;
        Vector3 p = WorkSpot;
        (inventor.x, inventor.y, inventor.z) = (p.x,p.y,p.z);
        inventor.dir = Atan2(-p.x, -p.z);
    }

    // Kurze Wege um die Flügel über ein lokales Raster, ohne die Seed-Folge zu ändern.
    void FindStudyPath(Vector3 start, Vector3 goal)
    {
        studyPath.Clear();
        lastBenchGoal = goal;
        routeRetry = 2;
        var queue = studyQueue;
        var previous = studyPrevious;
        queue.Clear();
        previous.Clear();
        Vector2Int first = Vector2Int.zero, closest = first;
        const float spacing = .68f;
        Vector3 Point(Vector2Int k) => start + new Vector3(k.x * spacing, 0, k.y * spacing);
        float best = float.MaxValue;
        queue.Enqueue(first);
        previous[first] = first;
        while (queue.Count > 0 && previous.Count < 2400)
        {
            Vector2Int k = queue.Dequeue();
            Vector3 p = Point(k);
            float gap = Dist(goal.x - p.x, goal.z - p.z);
            if (gap < best) { closest = k; best = gap; }
            if (best < .52f) break;
            for (int j = 0; j < 8; j++)
            {
                Vector2Int next = k + new Vector2Int(Mathf.RoundToInt(Cos(j*.7854f)), Mathf.RoundToInt(Sin(j*.7854f)));
                if (previous.ContainsKey(next)) continue;
                Vector3 q = Point(next);
                float bottom = H(q.x,q.z);
                Resolve(q.x,bottom,q.z,.39f,1.3f,false);
                if (Dist(q.x-solvedX,q.z-solvedZ) > .05f || solvedFloor > bottom+.16f || bottom < -.9f) continue;
                previous[next] = k;
                queue.Enqueue(next);
            }
        }
        while (closest != first) { studyPath.Push(Point(closest)); closest = previous[closest]; }
    }

    bool Research(Animal e, float near, float dt)
    {
        if (workshopStage == 0 && shieldOwned && magnetState != MagnetNone && near <= cfg.buildRadius
            && Abs(e.y-y) <= cfg.buildHeight && !Carried && !Visiting && !Flinging && !InRealm && state == StatePlaying)
        {
            workshopStage = 1;
            inspectTask = 0;
            routeRetry = 0;
        }
        e.mood.grip = e.mood.hang = e.mood.cling = 0;
        if (Abs(e.y-H(e.x,e.z)) > .2f) return true;
        float angle = patrolIndex * .785398f;
        Vector3 target = workshopStage > 0 ? WorkSpot :
            WreckPoint(Max(7.6f,cfg.inspectRadius)*Cos(angle),Max(6.7f,cfg.inspectRadius)*Sin(angle));
        float gap = Dist(target.x-e.x,target.z-e.z);
        routeRetry -= dt;
        if (inspectTask == 0 && gap > (workshopStage > 0 ? .68f : cfg.inspectStop))
        {
            Vector3 at = new Vector3(e.x,e.y,e.z);
            if (target != lastBenchGoal || routeRetry <= 0 && studyPath.Count == 0)
                FindStudyPath(at,target);
            while (studyPath.Count > 0 && Dist(studyPath.Peek().x-e.x,studyPath.Peek().z-e.z) < .24f)
                studyPath.Pop();
            Vector3 next = studyPath.Count > 0 ? studyPath.Peek() : target;
            e.dir += Delta(Atan2(next.x-e.x,next.z-e.z)-e.dir)*Sat(dt*10);
            Vector3 q = Vector3.MoveTowards(at,new Vector3(next.x,at.y,next.z),cfg.inspectPace*dt);
            Resolve(q.x,e.y,q.z,.34f,1.25f,false);
            float step = Dist(solvedX-e.x,solvedZ-e.z);
            stuckTime = step < cfg.inspectPace*dt*.2f ? stuckTime+dt : 0;
            if (stuckTime > 1)
            {
                studyPath.Clear();
                routeRetry = stuckTime = 0;
                if (workshopStage==0) patrolIndex=(patrolIndex+1)%8;
            }
            ShowSteps(e,step,dt);
            e.x = solvedX; e.z = solvedZ; e.y = H(e.x,e.z);
            e.mood = Mood.Toward(e.mood,default,dt);
            return true;
        }
        // Erst untersucht er den Magneten, danach entsteht das schwebende Terminal
        if (workshopStage == 2 || workshopStage == 1 && craft == CraftNone) return false;
        Vector3 look = workshopStage == 1 ? BenchPoint : WreckPoint(3*Cos(angle),3*Sin(angle));
        FaceFriend(e,look.x,look.z,dt);
        ShowSteps(e,0,dt);
        if (workshopStage == 1)
        {
            e.mood = Mood.Toward(e.mood,new Mood { push = .65f + .35f*Sin(clock*10) },dt);
            benchProgress = Sat(benchProgress + dt / cfg.benchTime);
            if (benchProgress >= 1)
            {
                workshopStage = 2;
                Cue(ExtraSound.BuildSnap, "magClick", look);
            }
            return true;
        }
        e.mood = Mood.Toward(e.mood,new Mood { bow = inspectTask == 1 ? .24f : .07f },dt);
        if (inspectTask == 0) { inspectTask = 1 + patrolIndex % 4; inspectTime = 0; }
        inspectTime += dt;
        float length = inspectTask == 1 ? cfg.lensTime : inspectTask == 2 ? cfg.studyTime
            : inspectTask == 3 ? cfg.notesTime : inspectTask == 4 ? cfg.scratchTime : inspectPause;
        if (inspectTime >= length)
        {
            inspectTime = 0;
            if (inspectTask == 5) { inspectTask = 0; patrolIndex = (patrolIndex+1)%8; }
            else { inspectTask = 5; inspectPause = BetweenTimes(cfg.thinkMin,cfg.thinkMax); }
        }
        return true;
    }

    void ResearchHands(Matrix4x4 ground, int side, ref Vector3 hand)
    {
        if (workshopStage != 0 || inspectTask == 0 || inspectTask == 5) return;
        (float duration, float enter, float leave, float reach, float pace) action = inspectTask switch
        {
            1 => (cfg.lensTime,cfg.lensEaseIn,cfg.lensEaseOut,cfg.lensReach,cfg.lensPace),
            2 => (cfg.studyTime,cfg.studyEaseIn,cfg.studyEaseOut,cfg.studyReach,cfg.studyPace),
            3 => (cfg.notesTime,cfg.notesEaseIn,cfg.notesEaseOut,cfg.notesReach,cfg.notesPace),
            _ => (cfg.scratchTime,cfg.scratchEaseIn,cfg.scratchEaseOut,cfg.scratchReach,cfg.scratchPace)
        };
        Vector3 idle = hand;
        float weight = Smooth01(Min(inspectTime/Max(.001f,action.enter),
            (action.duration-inspectTime)/Max(.001f,action.leave)));
        float beat = inspectTime*action.pace;
        string model = null;
        Vector3 offset = Vector3.zero;
        if (inspectTask == 1 && side == 1)
        {
            hand = new Vector3(.14f,.76f,.42f+.04f*Sin(beat*4));
            model = "fieldLens";
            offset = new Vector3(cfg.glassToolX,cfg.glassToolY,cfg.glassToolZ);
        }
        if (inspectTask == 2 || inspectTask == 3)
        {
            hand = new Vector3(.14f*side,.62f+.024f*Sin(beat*3),.42f);
            if (side < 0)
            {
                model = "fieldPad";
                offset = new Vector3(cfg.paperToolX,cfg.paperToolY,cfg.paperToolZ);
            }
            else if (inspectTask == 3)
            {
                hand += new Vector3(-.12f+.07f*Sin(beat*15),.08f,.025f*Sin(beat*9));
                model = "fieldPen";
                offset = new Vector3(cfg.pencilToolX,cfg.pencilToolY,cfg.pencilToolZ);
            }
        }
        if (inspectTask == 4 && side > 0)
            hand = new Vector3(.29f,1.01f+.045f*Sin(beat*6.283f*cfg.scratchHz),.05f);
        hand = Vector3.Lerp(idle,hand + Vector3.forward*((action.reach-1)*.14f),weight);
        if (model == null || weight<.01f) return;
        Matrix4x4 saved = parent;
        parent = ground * Matrix4x4.Translate(hand + offset) * PropPose(model) * Matrix4x4.Scale(Vector3.one*weight);
        Put(model,0,0,0,0,0,0,cfg.toolScale,cfg.toolScale,cfg.toolScale,true);
        parent = saved;
    }
}
