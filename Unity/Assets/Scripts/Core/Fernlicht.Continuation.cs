using UnityEngine;

public sealed partial class Fernlicht
{
    void AbortExcursion()
    {
        if (OnShell) { sliding=0; shieldUp=0; entryLocked=true; }
        ascent=ejecting=false;
        if (returnStage==YardFree && courtScene==0)
        {
            // Der Schrottplatz ist verlassen, das Kapitel beginnt wieder bei der Königin
            crownLit=false;
            returnStage=AtCourt;
        }
        if (courtScene!=0)
        {
            courtScene=0;
            crownLit=false;
            returnStage=AtCourt;
        }
        if (flyActive)
        {
            flyActive=false;
            dragonAct=DragonNone;
            dragonView=dragonGrip=0;
        }
    }

    void ResetContinuation()
    {
        AbortExcursion();
        courtScene=returnStage=workshopStage=inspectTask=patrolIndex=0;
        benchProgress=returnWait=routeRetry=nextNotice=slideWarn=0;
        trollFixed=mastBroken=greenDragonLost=sawBelly=crownLit=entryLocked=false;
        lastBenchRequest=Vector3.zero;
        workCacheValid=false;
        stuckTime=impactStrength=slamPause=0;
        studyPath.Clear();
        podTurn=Quaternion.identity;
        for (int i=0;i<chapterVoices.Length;i++)
        {
            if (chapterVoices[i]) chapterVoices[i].Stop();
            cueNext[i]=cueLife[i]=0;
        }
    }

    void RestoreContinuation(SessionData data)
    {
        bool legacy=data.chapterVersion<1;
        bool pastDuel=inuitJailed || craft!=CraftNone || magnetState!=MagnetNone;
        workshopStage=legacy ? (craft!=CraftNone ? 2 : 0) : Mathf.Clamp(data.workshopStage,0,2);
        trollFixed=legacy ? shieldOwned : data.trollFixed;
        trollRestAt=legacy ? TrollBed : data.trollRestAt;
        trollRestDir=legacy ? CampTurn+Mathf.PI : data.trollRestDir;
        shieldDropped=!shieldOwned && data.shieldDropped;
        shieldFrom=shieldDrop=data.shieldDrop;
        if (RealmPoint(shieldDrop.x)) shieldFrom.y=shieldDrop.y=H(shieldDrop.x,shieldDrop.z); // ältere Stände kennen die Hügel noch nicht
        shieldDropClock=clock-DropSeconds-1;
        greenDragonLost=legacy?pastDuel:data.greenDragonLost;
        mastBroken=greenDragonLost || data.mastBroken;
        returnStage=data.returnStage;
        if (craft==CraftDone && returnStage==0) returnStage=SeekingRadio;
        if (legacy && pastDuel) inuitJailed=true;
        if (mastBroken) { BreakMast(); antennaOwned=returnStage>=CallingFly; }
        returnWait=Max(0,data.returnWait);
        if (workshopStage!=0)
        {
            ending=Mathf.Max(ending,EndingTold);
            PlaceInventor(workshopStage);
        }
        if (trollFixed) ResetTroll();
        if (returnStage>=AtCourt)
        {
            if (!InRealm) EnterRealm();
            if (returnStage==GemGiven) { crownLit=true; CourtPhase(MagicScene); }
            if (returnStage>=Departed)
            {
                crownLit=true;
                CourtPhase(MagicScene);
                if (returnStage==Departed) CourtPhase(SpaceScene);
            }
            if (returnStage>=CarWorld) CourtPhase(FinalScene);
        }
    }

    bool TickContinuation(float dt)
    {
        if (courtScene==0 && CanOffer()) CourtPhase(OfferScene);
        if (courtScene!=0)
        {
            TickCourt(dt);
            return true;
        }
        if (AfterCrash && cfg.yardStrip > .5f) LoseGear();
        if (InYard) TickYard(dt);
        if (InYard && OnBikeSeat) HoldRidePose(dt);
        if (InYard && (OnBikeSeat || Tossed))
        {
            jump=use=tap=shoot=false;
            nearestFire=-1;
            RealmLife(dt); // wie zu Fuß auf dem Platz, hier gibt es kein Klima
            return true;
        }
        if (InRealm) return false;
        if (ejecting || OnShell)
        {
            if (OnShell) RideShell(dt);
            else TickEjection(dt);
            jump=use=tap=shoot=false;
            nearestFire=-1;
            Climate(dt);
            return true;
        }
        if (craft==CraftDone && craftAct==ActNone && !Stowing("diamond") && returnStage==0)
        {
            returnStage=SeekingRadio;
            if (cfg.findRadioNotice>0) Remark("story.findRadio",cfg.findRadioNotice);
        }
        if (returnStage==SeekingRadio && !sawBelly && Vector3.Distance(HeroPoint,Serpent)<cfg.bellyNoticeRange)
        {
            sawBelly=true;
            if (cfg.bellyNotice>0) Remark("story.belly",cfg.bellyNotice);
        }
        return false;
    }
}
