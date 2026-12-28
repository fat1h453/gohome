using UnityEngine;

public sealed partial class Fernlicht
{
    // Die Bahn liegt seitlich der dritten Greifhakenplattform. Die Außenregion dreht alles gemeinsam.
    struct LavaRoute
    {
        public Vector3 start, entrance, finish, centre, side, forward;
        public float length, width, curve, drop, duration;
        public Quaternion turn;
        public Vector3 At(float t) =>
            Vector3.Lerp(entrance,finish,t)+side*(curve*Sin(t*6.283185f)*Sin(t*Mathf.PI));
        public Vector3 Local(Vector3 p) => Quaternion.Inverse(turn)*(p-centre);
    }

    LavaRoute course;
    int sliding;
    float slideTime, slideAngle, slideProgress, slideWarn;
    Vector3 embarkFrom, boardPos;
    Quaternion boardRotation;
    bool entryLocked, ascent;
    float ascentTop;
    bool OnShell => sliding != 0;
    bool SprayOn => !InRealm && (OnShell || ShieldReady && aim && shieldUp >= cfg.sprayRaise*.01f
        && Zone(x,z)==BiomeDesert && !Carried && !Visiting && !Flinging);

    void SetCourse()
    {
        if (OnShell) return;
        float sign = (cfg.slideSide < 0 ? -1 : 1)*bendSign;
        float lateral = sign*Mathf.Clamp(43 + cfg.slideAcross, 39+Max(0,sign*shelfOffset), 50);
        float start = Mathf.Clamp(139+cfg.slideOffset,128,154);
        float length = Mathf.Clamp(cfg.slideLength,12,start-103);
        float drop = cfg.slideDrop;
        Vector3 Point(float a,float b,float c) => new Vector3(RX(2,a,c),b,RZ(2,a,c));
        Vector3 forward = Point(-1,0,0), right = Vector3.Cross(Vector3.up,forward);
        Vector3 end = Point(start-length,5,lateral);
        Vector3 entry = Point(start,5+drop,lateral);
        Vector3 origin = Point(139,17.04f,shelfOffset-5*bendSign);
        Quaternion turn = Quaternion.LookRotation(forward);
        course = new LavaRoute
        {
            start = origin, entrance = entry, finish = end,
            centre = end + forward*Min(cfg.stationGap, start-length-94)
                + turn*new Vector3(cfg.ruinSetX,Mathf.Clamp(cfg.ruinSetY,0,.1f),Mathf.Clamp(cfg.ruinSetZ,-2,2)),
            length = length, width = cfg.slideWidth, curve = Min(cfg.slideBend,8),
            forward = forward, side = right, turn = turn, drop = drop,
            duration = (length+cfg.slideBrake)/cfg.slideSpeed
        };
    }

    // Dieselben Mittellinien treiben die Trittflächen und das sichtbare Holzdeck.
    float DeckFloor(float a,float c,float floor)
    {
        if (Zone(a,c)!=BiomeDesert || course.length<=0) return floor;
        if (Abs(a-course.entrance.x)>92 || Abs(c-course.entrance.z)>92) return floor;
        Vector3 p = new Vector3(a,0,c);
        float Ramp(Vector3 l,Vector3 r,float radius)
        {
            Vector3 d = r-l;
            float t = Sat(Vector2.Dot(new Vector2(a-l.x,c-l.z),new Vector2(d.x,d.z))/Max(.01f,Sq(d.x)+Sq(d.z)));
            Vector3 q = Vector3.Lerp(l,r,t);
            return Dist(q.x-a,q.z-c)<=radius ? q.y : -100;
        }
        float top = Ramp(course.start,course.entrance,Max(1.7f,cfg.slideEntry+.15f));
        Vector3 local = course.Local(p);
        if (Abs(local.x)<=9 && Abs(local.z)<=10) top = Max(top,course.centre.y);
        top = Max(top,Ramp(course.centre - course.forward*8,ReturnRamp,2));
        if (top > y + .25f && !grounded && v > 0) return floor;
        return Max(top,floor);
    }

    Vector3 ReturnRamp
    {
        get
        {
            Vector3 p = course.centre - course.forward*23;
            p.y = H(p.x,p.z)-.04f;
            return p;
        }
    }

    void TryBoard()
    {
        if (InRealm || !grounded || Visiting || Carried || grapple>0 || Flinging || state!=StatePlaying) return;
        float near = Vector3.Distance(HeroPoint,course.entrance);
        if (near>cfg.slideEntry+.6f) entryLocked = false;
        if (near>cfg.slideEntry || entryLocked || ejecting) return;
        if (!shieldOwned)
        {
            Vector3 back = course.start - course.entrance;
            back.y = 0;
            back.Normalize();
            float limit = Min(.48f, cfg.slideEntry * .65f);
            float gap = Vector3.Dot(HeroPoint - course.entrance, back);
            if (gap < limit)
            {
                x += back.x * (limit - gap);
                z += back.z * (limit - gap);
                u = w = 0;
            }
            if (clock>=slideWarn) { if (cfg.needShellNotice>0) Remark("story.needShell",cfg.needShellNotice); slideWarn=clock+cfg.shellReminder; }
            return;
        }
        entryLocked = true;
        sliding = 1;
        slideAngle = slideTime = slideProgress = 0;
        embarkFrom = HeroPoint;
        rodInHand = false;
        castRun = -1;
        shieldUp = 0;
        jump = use = shoot = tap = false;
        ResetBoost();
        ascent = false;
        boardPos = course.entrance+Vector3.up*(.26f*cfg.slideScale);
        boardRotation = course.turn;
        u = v = w = attack = delay = 0;
        Sound("jump",.5f);
    }

    Vector3 DryExit => course.centre - course.forward*4.4f;
    void RideShell(float dt)
    {
        slideTime += dt;
        float t = Sat(slideTime / (sliding==1 ? cfg.slideHop : sliding==2 ? course.duration : cfg.slideExit));
        if (sliding == 2)
        {
            // Der letzte Streckenabschnitt bremst bis auf null.
            float slow = Min(.8f,2*cfg.slideBrake/(course.length+cfg.slideBrake));
            float k = t < 1-slow ? t : t-Sq(t-1+slow)/(2*slow);
            slideProgress = Sat(k/(1-slow*.5f));
            slideAngle += dt*cfg.slideSpin;
        }
        Vector3 q = course.At(slideProgress);
        Vector3 along = course.At(Min(.9999f,slideProgress+.015f))-course.At(Max(0,slideProgress-.015f));
        Quaternion tilt = Quaternion.LookRotation(along);
        boardRotation = tilt*Quaternion.Euler(0,slideAngle,0);
        boardPos = q + boardRotation*Vector3.up*(.26f*cfg.slideScale);
        float seatHeight = Max(.15f*cfg.slideScale+.04f,cfg.slideSeat-.14f);
        Vector3 seat = boardPos + boardRotation*Vector3.up*seatHeight;
        Vector3 pos = sliding==1 ? Vector3.Lerp(embarkFrom,seat,Smooth01(t))
            : sliding==3 ? Vector3.Lerp(seat,DryExit,Smooth01(t)) : seat;
        if (sliding!=2) pos.y += cfg.slideHeight*Sin(Mathf.PI*t);
        (x,y,z) = (pos.x,pos.y,pos.z);
        camY = y;
        dir = Atan2(course.forward.x,course.forward.z);
        grounded = false;
        walkRate = 0;
        jump = use = tap = false;
        Cue(ExtraSound.LavaHiss,"sandhiss",HeroPoint,true);
        Cue(ExtraSound.SprayHiss,"drips",HeroPoint,true);
        if (t<1) return;
        slideTime=0;
        if (++sliding<=3) return;
        sliding=0;
        grounded = true;
        yaw=dir;
        safeX=x; safeZ=z; safeYaw=dir;
        lastCameraTime=clock;
        Sound("thump",.5f);
    }

    void DrawCourse()
    {
        if (course.length<=0 || InRealm || Vector3.Distance(course.entrance,new Vector3(cx,cy,cz))>Max(cfg.courseRange,course.length+24)) return;
        void Strip(Vector3 a,Vector3 b,float width,string model,float depth)
        {
            Vector3 d=b-a;
            if (d.sqrMagnitude < .00001f) return;
            Quaternion tilt = Quaternion.LookRotation(d);
            ExtraPiece(model,(a+b)*.5f-tilt*Vector3.up*(depth*.5f),tilt,new Vector3(width,depth,d.magnitude+.06f));
        }
        Strip(course.start,course.entrance,2*Max(1.7f,cfg.slideEntry+.15f),"walkDeck",.23f);
        Strip(course.centre-course.forward*8,ReturnRamp,4,"walkDeck",.25f);
        ExtraPiece("walkDeck",course.centre-Vector3.up*.21f,course.turn,new Vector3(18,.42f,20));
        for (int i=0;i<32;i++)
        {
            Vector3 p=course.At(i/32f), q=course.At((i+1)/32f);
            Strip(p,q,course.width,"magmaBed",.36f);
            Vector3 wing=Vector3.Cross(Vector3.up,q-p).normalized*course.width*.5f;
            for (int s=-1;s<=1;s+=2)
                Bar("ashRail",p+wing*s,q+wing*s,.29f);
            if (i%4==0)
            {
                DrawGlow(p,course.width,.45f*cfg.lavaGlow,new Color(1,.24f,.02f));
                Bar("ashRail",p-Vector3.up*.31f,new Vector3(p.x,H(p.x,p.z),p.z),.74f);
            }
        }
        ExtraPiece("shellSign",course.entrance+course.side*(course.width*.5f+1),course.turn,Vector3.one);
        if (!OnShell) return;
        float flip = sliding==1 ? Smooth01(slideTime/cfg.slideHop) : sliding==3 ? 1-Smooth01(slideTime/cfg.slideExit) : 1;
        Matrix4x4 mat = Matrix4x4.TRS(Vector3.Lerp(HeroPoint+Vector3.up,boardPos,flip),
            boardRotation*Quaternion.Euler(90*flip,0,0),Vector3.one*Lerp(cfg.shieldSize,cfg.slideScale,flip));
        DrawTurtle(mat,2);
        if (magnetState!=MagnetNone)
        {
            Matrix4x4 old=parent;
            DrawMagnet(mat*Matrix4x4.Translate(new Vector3(.38f,0,0))*Matrix4x4.Scale(Vector3.one*.5f),magnetState==MagnetTuned);
            parent=old;
        }
        TrailFX(ExtraFX.SteamFx,boardPos,Vector3.up*.8f-course.forward,Color.white,.4f,.24f);
    }

    void SprayWater(Matrix4x4 head)
    {
        Vector3 start = head.MultiplyPoint3x4(new Vector3(cfg.sprayMouthX,.273f+cfg.sprayMouthY,cfg.sprayMouthZ));
        Vector3 target = HeroPoint+Vector3.up*(OnShell?.64f:1.55f);
        Vector3 delta = Vector3.ClampMagnitude(target-start,cfg.sprayReach);
        float duration = delta.magnitude/cfg.spraySpeed;
        int n = Mathf.CeilToInt(cfg.sprayDrops*duration);
        for (int i=0;i<n;i++)
        {
            float t = Mathf.Repeat(clock/Max(.01f,duration)+i/(float)n,1);
            float sweep = Sin((clock-t*duration)*6.283f*cfg.sprayHz);
            Vector3 jet = Quaternion.Euler(0,cfg.sprayArc*(sweep*.33f+.28f*(Scatter(i)-.5f)),0)*delta;
            Vector3 p = start + t*jet + Vector3.up*(t*(1-t)*.8f);
            ExtraPiece("dropAqua",p,Quaternion.identity,Vector3.one*cfg.spraySize);
        }
        if (n>0) TrailFX(ExtraFX.PlumeFx,target,Vector3.down*.5f,Color.cyan,.17f,.22f);
    }
}
