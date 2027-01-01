using UnityEngine;

public sealed partial class Fernlicht
{
    // Die Audienz und der Flug haben genau einen Besitzer der Spielerposition.
    const int OfferScene=1, MagicScene=2, SealScene=3, LaunchScene=4, SpaceScene=5,
        DescentScene=6, SkidScene=7, RescueScene=8, FinalScene=9;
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
    Vector3 PodFoot(int i) => podCentre + occupant[i] - Vector3.up*.95f;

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
            ResetRiders();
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
        if (stage==SpaceScene) StartTumble();
        if (stage == DescentScene)
        {
            ResetBike();
            podCentre = DescentPoint(0);
            flashWhite = flashes ? 1 : .25f;
        }
        if (stage==SkidScene)
        {
            impactStrength=cfg.podImpact;
            Cue(ExtraSound.PodCrash,"crash",HeroPoint);
            if (bike != Bike.Rusty || bikeAt != BikeHome) ResetBike();
            HitCarPlanet();
            inertia[0]=new Vector3(1,-4,-1);
            inertia[1]=new Vector3(-1,-3,1);
        }
        if (stage==RescueScene) CraneStart();
        if (stage==FinalScene)
        {
            if (bike != Bike.Rusty || bikeAt != BikeHome) ResetBike();
            // Nach dem Laden oder einem Sprung steht das Ende der Bergung sofort fest
            returnStage=CarWorld;
            impactStrength=0;
            heroMouth=friendMouth=0;
            PoseRescue();
        }
    }

    void TickCourt(float dt)
    {
        dt*=CourtTempo();
        courtClock+=dt;
        float t=courtClock;
        CourtAccents(t-dt,t);
        u=v=w=walkRate=0;
        aim=shoot=jump=tap=use=false;
        grounded=false;
        if (courtScene == DescentScene || courtScene == SkidScene) TickCarWorld(dt);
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
            TickTumble(dt);
            if (t>=cfg.podJourney) CourtPhase(DescentScene);
        }
        else if (courtScene==DescentScene)
        {
            float k=Sat(t/cfg.podDescent);
            podCentre=DescentPoint(k);
            Cue(ExtraSound.HyperLoop,"hyperRoar",podCentre,true);
            if (k>=1) CourtPhase(SkidScene);
        }
        else if (courtScene==SkidScene)
        {
            float k=Sat(t/Max(.001f,cfg.podSkid));
            SkidBooms(Sat((t-dt)/Max(.001f,cfg.podSkid)),k);
            podCentre=LandingSpot+new Vector3(0,Abs(Sin(SkidHops*k))*cfg.podHop*Sq(1-k),.35f*cfg.skidLength*Sq(1-k));
            if (k>=1) CourtPhase(RescueScene);
        }
        else if (courtScene==RescueScene) TickCrane(dt);
        else if (courtScene==FinalScene)
        {
            TickCarWorld(dt);
            PoseRescue();
            if (WakeScene)
            {
                TickWake(dt);
                if (InYard) return; // ab jetzt gehört die Figur dem Spieler
            }
        }
        if (courtScene>=LaunchScene && courtScene<RescueScene) PodPhysics(dt);
        TickCellFire();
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
        SpinPod(dt);
        float wob=t*cfg.podHz*6.283f;
        Vector3 shakeDir=new Vector3(Sin(wob),Sin(wob*.81f),Cos(wob*.6f));
        podCentre+=shakeDir*(cfg.podWobble*level);
        impactStrength=Max(0,impactStrength-dt*3);
        slamPause-=dt;
        MoveRiders(dt);
        TickCries(dt);
    }
    void PanicArm(bool npc,int side,ref float swing,ref float bend,ref float spread)
    {
        if (!AfterCrash) { FlightArm(npc,side,ref swing,ref bend,ref spread); return; }
        float a=(npc?cfg.inuitArms:cfg.heroArms)*Mathf.Deg2Rad;
        float phase=clock*6.283f*(npc?cfg.inuitHz:cfg.heroHz)+side*1.8f+(npc?2.3f:0);
        float fear=(npc?cfg.inuitFear:cfg.heroFear)*.01f*RescueFear(npc);
        swing=Lerp(swing,-1.67f+a*.68f*Sin(phase)-impactStrength*.25f,fear);
        bend=Lerp(bend,-.68f+.48f*Cos(phase*.74f),fear);
        spread=Lerp(spread,side*(.66f+.48f*a*Cos(phase)),fear);
    }
}
