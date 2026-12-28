using UnityEngine;

public sealed partial class Fernlicht
{
    // Die Audienz und der Flug haben genau einen Besitzer der Spielerposition.
    const int OfferScene=1, MagicScene=2, SealScene=3, LaunchScene=4, SpaceScene=5,
        DescentScene=6, SkidScene=7, FinalScene=8;
    int courtScene;
    float courtClock, heroCry, friendCry, impactStrength, slamPause;
    bool crownLit, inPodNpc;
    Vector3 approachFrom, throneHand, crownAt, kingWand, podCentre, podOrigin;
    Quaternion podTurn = Quaternion.identity;
    readonly Vector3[] occupant = new Vector3[2], inertia = new Vector3[2];
    bool Audience => returnStage >= AtCourt && InKnightLand;
    bool Offering => courtScene == OfferScene;
    bool InCapsule => courtScene >= SealScene;
    bool BeyondCastle => courtScene >= SpaceScene;
    float PodScale => Max(1.7f,cfg.podSize);
    float GemTransfer => cfg.courtOffer + cfg.courtTake;
    float GemSet => GemTransfer + cfg.courtCrown;
    Vector3 QueenStand => new Vector3(RealmX+.8f,.84f,KeepZ-ThroneStand);
    Vector3 AudiencePoint => QueenStand+Vector3.forward*cfg.courtOffset;
    Vector3 LandingSpot => new Vector3(RealmX+cfg.podLandX,PodScale*1.14f+Max(0,cfg.podLandY),6500+cfg.podLandZ);
    Vector3 PodFoot(int i) => podCentre + podTurn*occupant[i] - Vector3.up*.95f;

    bool CanOffer()
    {
        if (returnStage!=AtCourt || !InKnightLand || !inuitJailed || craft!=CraftDone ||
            !grounded || Carried || Visiting || Flinging || story!=StoryNone || state!=StatePlaying) return false;
        Vector3 p = AudiencePoint;
        return x > RealmX && z>QueenStand.z && D(p.x,p.z)<=cfg.courtRadius &&
            Abs(y-H(p.x,p.z))<=cfg.courtHeight && !Blocked(QueenStand);
    }

    void CourtPhase(int stage)
    {
        courtScene=stage;
        courtClock=0;
        if (stage==OfferScene)
        {
            castRun = -1;
            shieldUp = 0;
            approachFrom=HeroPoint;
            ResetBoost();
            rodInHand=false;
            delay=attack=feedbackTimer=speechTimer=torchHeat=0;
            flyActive=false;
            dragonAct=DragonNone;
            foreach (Folk f in knightFolk)
            {
                f.counter=CounterNone;
                f.before=f.at;
                f.beforeDir=f.dir;
            }
        }
        if (stage==MagicScene)
        {
            impactStrength=slamPause=0;
            approachFrom=HeroPoint;
            podOrigin=CellAt + new Vector3(cfg.podLaunchX,cfg.podLaunchY,cfg.podLaunchZ);
            podOrigin.y=Max(podOrigin.y,PodScale*1.18f+.3f);
            podCentre=podOrigin;
            podTurn=Quaternion.identity;
            for (int i=0;i<2;i++)
            {
                Vector3 delta=i==0 ? new Vector3(cfg.podLeftX,cfg.podLeftY,cfg.podLeftZ) :
                    new Vector3(cfg.podRightX,cfg.podRightY,cfg.podRightZ);
                occupant[i]=Vector3.ClampMagnitude(delta,.3f)+Vector3.right*(i==0?.58f:-.58f);
                inertia[i]=Vector3.zero;
            }
            SeparateRiders();
            Cue(ExtraSound.KingPull,"royalMagic",HeroPoint);
        }
        if (stage==SealScene) Sound("icecrack",.75f);
        if (stage==LaunchScene)
        {
            returnStage=Departed;
            heroCry=0; friendCry=cfg.podLag;
            Sound("royalToss",1);
        }
        if (stage==SpaceScene) podCentre = LandingSpot + Vector3.up*cfg.podApproach;
        if (stage==SkidScene)
        {
            impactStrength=cfg.podImpact;
            Cue(ExtraSound.PodCrash,"crash",HeroPoint);
            inertia[0]=new Vector3(1,-4,-1);
            inertia[1]=new Vector3(-1,-3,1);
        }
        if (stage==FinalScene)
        {
            returnStage=CarWorld;
            podTurn=Quaternion.identity;
            podCentre=LandingSpot;
            impactStrength=0;
            inertia[0]=inertia[1]=Vector3.zero;
        }
    }

    void TickCourt(float dt)
    {
        courtClock+=dt;
        float t=courtClock;
        u=v=w=walkRate=0;
        aim=shoot=jump=tap=use=false;
        grounded=false;
        if (Offering)
        {
            Vector3 p=Vector3.Lerp(approachFrom,QueenStand+Vector3.forward*cfg.jewelReach,Smooth01(t/cfg.courtOffer));
            (x,y,z)=(p.x,p.y,p.z);
            dir=Mathf.PI;
            grounded=true;
            if (t>=GemTransfer) returnStage=GemGiven;
            if (!crownLit && t>=GemSet)
            {
                crownLit=true;
                Cue(ExtraSound.GemClick,"keyShine",HeroPoint);
            }
            if (t>=GemSet+cfg.courtPause) CourtPhase(MagicScene);
        }
        else if (courtScene==MagicScene)
        {
            float k=Sat((t-cfg.podOpen)/cfg.courtSpell);
            Vector3 p=Vector3.Lerp(approachFrom,PodFoot(0),Smooth01(k))+Vector3.up*(cfg.courtArc*Sin(k*Mathf.PI));
            (x,y,z)=(p.x,p.y,p.z);
            dir=Mathf.PI*(1-k);
            if (k>=1) CourtPhase(SealScene);
        }
        else if (courtScene==SealScene)
        {
            podCentre=podOrigin-Vector3.up*(.24f*Smooth01((t-cfg.podClose)/cfg.podDelay));
            if (t>=cfg.podClose+cfg.podDelay) CourtPhase(LaunchScene);
        }
        else if (courtScene==LaunchScene)
        {
            podCentre=podOrigin+new Vector3(0,.5f*cfg.podAccel*t*t-.24f,cfg.podForward*t);
            if (t>=cfg.podBoost) CourtPhase(SpaceScene);
        }
        else if (courtScene==SpaceScene)
        {
            if (t>=cfg.podJourney) CourtPhase(DescentScene);
        }
        else if (courtScene==DescentScene)
        {
            float k=Sat(t/cfg.podDescent);
            podCentre=LandingSpot+new Vector3(0,cfg.podApproach*(1-k*k),-cfg.skidLength*k);
            if (k>=1) CourtPhase(SkidScene);
        }
        else if (courtScene==SkidScene)
        {
            float k=Sat(t/Max(.001f,cfg.podSkid));
            podCentre=LandingSpot+new Vector3(0,Abs(Sin(10*k))*cfg.podHop*(1-k),-cfg.skidLength*Sq(1-k));
            if (k>=1) CourtPhase(FinalScene);
        }
        if (courtScene>=LaunchScene && courtScene<FinalScene) PodPhysics(dt);
        if (InCapsule)
        {
            Vector3 p=PodFoot(0);
            (x,y,z)=(p.x,p.y,p.z);
            dir=0;
        }
        camY=y;
    }

    void PodPhysics(float dt)
    {
        float t=courtClock;
        float level=courtScene==LaunchScene ? Smooth01(t/cfg.podBoost) :
            courtScene==DescentScene ? 1-Smooth01(t/cfg.podDescent) : courtScene==SkidScene ? 0 : 1;
        podTurn=Quaternion.Slerp(Quaternion.identity,
            podTurn * Quaternion.Euler(new Vector3(cfg.podPitch,cfg.podYaw,cfg.podRoll)*dt),
            courtScene==DescentScene?Mathf.Pow(level,dt*4):courtScene==SkidScene?0:1);
        float wob=t*cfg.podHz*6.283f;
        Vector3 shakeDir=new Vector3(Sin(wob),Sin(wob*.81f),Cos(wob*.6f));
        if (courtScene==SpaceScene) podCentre=LandingSpot+Vector3.up*cfg.podApproach;
        podCentre+=shakeDir*(cfg.podWobble*level);
        impactStrength=Max(0,impactStrength-dt*3);
        slamPause-=dt;
        for (int i=0;i<2;i++)
        {
            float tau=t-i*cfg.podLag;
            Vector3 force=courtScene==LaunchScene ? Vector3.down*cfg.podAccel :
                courtScene==SkidScene ? Vector3.down*9.81f :
                cfg.podJolt*(Quaternion.Inverse(podTurn)*new Vector3(8*Sin(tau*2.7f),7*Cos(tau*3.1f),9*Sin(tau*2)));
            if (tau<0) force=Vector3.zero;
            inertia[i] = Vector3.ClampMagnitude((inertia[i]+force*dt)*Mathf.Exp(-cfg.podDrag*dt),cfg.podSpeed);
            occupant[i]+=inertia[i]*dt;
            Vector3 bounds=PodBounds;
            for (int axis=0;axis<3;axis++)
            {
                if (Abs(occupant[i][axis])<=bounds[axis]) continue;
                float sign=Mathf.Sign(occupant[i][axis]);
                occupant[i][axis]=sign*bounds[axis];
                float speed=sign*inertia[i][axis];
                if (speed<=0) continue;
                inertia[i][axis]=-sign*speed*cfg.podBounce;
                if (speed>1 && slamPause<=0)
                {
                    impactStrength=cfg.podImpact*Sat(speed/3);
                    Cue(ExtraSound.PodSlam,"icecrack",HeroPoint);
                    slamPause=cfg.podRestitutionDelay;
                }
            }
        }
        SeparateRiders();
        heroCry-=dt; friendCry-=dt;
        if (heroCry<=0)
        {
            Cue(ExtraSound.HeroYell,"voyagerCry",HeroPoint);
            heroCry=.87f+BetweenTimes(cfg.heroCryMin,cfg.heroCryMax);
        }
        if (friendCry<=0)
        {
            Cue(ExtraSound.InuitYell,"inuitAgony1",HeroPoint);
            friendCry=.9f+BetweenTimes(cfg.inuitCryMin,cfg.inuitCryMax);
        }
    }
    // Bewegungsraum für die Mittelpunkte. Kopf, Schultern und Füße bleiben innerhalb der Eisfacetten.
    Vector3 PodBounds => new Vector3(PodScale-.88f,PodScale-1.27f,PodScale-.88f);

    void LimitRider(int i)
    {
        Vector3 at=occupant[i];
        at.y=Mathf.Clamp(at.y,-PodBounds.y,PodBounds.y);
        float radius=PodBounds.x;
        Vector3 radial=new Vector3(at.x,0,at.z);
        if (radial.sqrMagnitude>radius*radius)
        {
            Vector3 normal=radial.normalized;
            float outward=Vector3.Dot(inertia[i],normal);
            if (outward>0) inertia[i]-=normal*((1+cfg.podBounce)*outward);
            radial=normal*radius;
            at.x=radial.x;
            at.z=radial.z;
        }
        occupant[i]=at;
    }

    void SeparateRiders()
    {
        LimitRider(0);
        LimitRider(1);
        Vector3 d=occupant[0]-occupant[1];
        float min=Max(.7f,cfg.podGap);
        if (d.magnitude>=min) return;
        Vector3 axis=d.sqrMagnitude<.0001f ? Vector3.right : d.normalized;
        Vector3 half=axis*(.5f*min);
        Vector3 cap=PodBounds-new Vector3(Abs(half.x),Abs(half.y),Abs(half.z));
        if (cap.y<0)
        {
            axis=Vector3.right;
            half=axis*(min*.5f);
            cap=PodBounds-half;
        }
        Vector3 mid=Vector3.Min(cap,Vector3.Max(-cap,(occupant[0]+occupant[1])*.5f));
        float drift=Max(0,PodBounds.x-Dist(half.x,half.z));
        Vector3 horizontal=Vector3.ClampMagnitude(new Vector3(mid.x,0,mid.z),drift);
        mid.x=horizontal.x;
        mid.z=horizontal.z;
        occupant[0]=mid+half; occupant[1]=mid-half;
        float approaching=Vector3.Dot(inertia[0]-inertia[1],axis);
        if (approaching>=0) return;
        Vector3 impulse=axis*(.5f*(1+cfg.podBounce)*approaching);
        inertia[0]-=impulse;
        inertia[1]+=impulse;
    }

    void PanicArm(bool npc,int side,ref float swing,ref float bend,ref float spread)
    {
        float a=(npc?cfg.inuitArms:cfg.heroArms)*Mathf.Deg2Rad;
        float phase=clock*6.283f*(npc?cfg.inuitHz:cfg.heroHz)+side*1.8f+(npc?2.3f:0);
        float fear=(npc?cfg.inuitFear:cfg.heroFear)*.01f*(courtScene==FinalScene?.08f:1);
        swing=Lerp(swing,-1.67f+a*.68f*Sin(phase)-impactStrength*.25f,fear);
        bend=Lerp(bend,-.68f+.48f*Cos(phase*.74f),fear);
        spread=Lerp(spread,side*(.66f+.48f*a*Cos(phase)),fear);
    }
}
