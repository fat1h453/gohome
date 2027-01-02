using UnityEngine;

public sealed partial class Fernlicht
{
    void ContinuationButtons()
    {
        ToolNote("Chapter jumps replace unsaved progress. B during a film reloads the last save.");
        ToolNote($"Workshop {workshopStage}  |  Troll KO {trollFixed}  |  Broken mast {mastBroken}  |  Radio {returnStage}  |  Cell {courtScene}");
        ToolNote($"Flight {DuelPart*100:F1}%   |   Pickup {returnWait:F1}s   |   Slide {slideProgress*100:F0}%   |   Cell size {PodScale:F2}");
        ToolNote($"Track {course.length:F1} m  |  Drop {course.drop:F1} m  |  Strike {100*StrikePart:F1}%  |  Rescue {100*ReachPart:F1}%");
        ToolNote("Track changes apply after dismount. Seat offsets apply on the next launch.");
        DrawGrid(
            ("Before peace",false,()=>ChapterJump(0)),
            ("Inspect wreck",false,()=>ChapterJump(1)),
            ("Magnet at inventor",false,()=>ChapterJump(2)),
            ("Troll rush",false,()=>ChapterJump(3)),
            ("Before lightning",false,()=>ChapterJump(4)),
            ("Rescue attempt",false,()=>ChapterJump(5)),
            ("Diamond packed",false,()=>ChapterJump(6)),
            ("Slide without shield",false,()=>ChapterJump(7)),
            ("Slide with shield",false,()=>ChapterJump(8)),
            ("Radio station",false,()=>ChapterJump(9)),
            ("Call dragonfly",false,()=>ChapterJump(10)),
            ("Dragonfly landing",false,()=>ChapterJump(11)),
            ("Queen's throne",false,()=>ChapterJump(12)),
            ("Cell launch",false,()=>ChapterJump(13)),
            ("Deep space",false,()=>ChapterJump(14)),
            ("Car planet",false,()=>ChapterJump(15)),
            ("Cell descent",false,()=>ChapterJump(18)),
            ("Skid",false,()=>ChapterJump(16)),
            ("Crane rescue",false,()=>ChapterJump(19)),
            ("Magic",false,()=>ChapterJump(20)),
            ("Cell closure",false,()=>ChapterJump(21)),
            ("Crown offering",false,()=>ChapterJump(22)),
            ("Scrapyard walk",InYard && bike!=Bike.City,()=>ChapterJump(17)),
            ("Car City after gate",InYard && bike==Bike.City && barrierBroken && OnBikeSeat,()=>ChapterJump(23)));
    }

    void ChapterJump(int id)
    {
        if (debugOpen) BeginMovie(false);
        if (state!=StatePlaying && state!=StatePaused) return;
        EndVisit();
        earthWait=-1;
        earthCam=0;
        if (gesture==GestureEarth) gesture=GestureNone;
        flingClock=castRun=-1;
        if (InRealm) LeaveRealm();
        ResetDragon();
        ResetTale();
        ResetAntenna();
        stowFlights.Clear();
        inuitJailed=false;
        life=maxLife;
        JumpToEnding(id==0?EndingInvited:EndingFreed);
        ChooseInventor();
        SetCourse();
        WarpTo(0,0,0);
        if (id<=2)
        {
            if (id==0) return;
            PlaceInventor(0);
            if (id==2) { shieldOwned=true; magnetState=MagnetPlain; }
            Vector3 p=WorkSpot;
            WarpTo(p.x+1.5f,p.z+1,0);
            yaw=dir=Atan2(p.x-x,p.z-z);
            return;
        }
        if (id==4 || id==5)
        {
            antennaOwned=true;
            JumpToStory(StoryFlight);
            dragonWay=PathLength*Max(.001f,(id==4?StrikePart:ReachPart)-.012f);
            dragonAt=PathPoint(dragonWay);
            dragonPace=cfg.duelSpeed;
            HangFigure();
            if (id==5) BreakMast();
            return;
        }
        BreakMast();
        realmVisited=greenDragonLost=inuitJailed=true;
        if (id==3)
        {
            JumpToPrison();
            WarpTo(RealmX-25.5f,36,0);
            yaw=dir=0;
            ChargeTroll();
            return;
        }
        trollFixed=true;
        trollRestAt=new Vector3(RealmX-23.5f,0,41);
        trollRestDir=Mathf.PI;
        shieldOwned=id!=7;
        magnetState=shieldOwned?MagnetTuned:MagnetNone;
        ufoInIgloo=true;
        craft=CraftDone;
        partsHave=15;
        PlaceInventor(2);
        returnStage=SeekingRadio;
        if (id==6) return;
        if (id<=11)
        {
            Vector3 p=id<=8 ? course.entrance : DryExit;
            WarpTo(p.x,p.z,0);
            y=camY=p.y;
            yaw=dir=Atan2(course.forward.x,course.forward.z);
            if (id>=10)
            {
                returnStage=CallingFly;
                antennaOwned=true;
                returnWait=0;
                if (id==11)
                {
                    flyActive=true;
                    dragonAt=AboveFigure();
                    StartAct(DragonCarries);
                    CrossOver();
                    dragonWay=Max(0,PathLength-5);
                    dragonAt=PathPoint(dragonWay);
                    HangFigure();
                }
            }
            return;
        }
        antennaOwned=true;
        EnterRealm();
        returnStage=AtCourt;
        WarpTo(QueenStand.x,AudiencePoint.z+cfg.courtRadius+.35f,0);
        yaw=dir=Mathf.PI;
        if (id==12) return;
        if (id==22) { CourtPhase(OfferScene); return; }
        crownLit=true;
        returnStage=Departed;
        if (debugMovie)
        {
            barrierBroken = false;
            barrierClock = -1;
            yardSoak = cityGlow = 0;
        }
        CourtPhase(MagicScene);
        if (id==20) return;
        if (id==19)
        {
            CourtPhase(SkidScene);
            podCentre=LandingSpot;
        }
        CourtPhase(id switch {
            13 => LaunchScene, 14 => SpaceScene, 16 => SkidScene,
            18 => DescentScene, 19 => RescueScene, 21 => SealScene, _ => FinalScene
        });
        TickCourt(0);
        if (id==17 || id==23) OpenYard();
        if (id==23)
        {
            // Start beyond the police line, as on a normal return to the city.
            backInYard = champion = leftBehind = girlMet = bikeWashed = bikeJumps = false;
            bikeFinishStage = 0;
            bikeClean = dirtClean = bikePride = 0;
            barrierBroken = true;
            ResetBike();
            bikeAt = CitySpot(0, BlockLine + 4);
            bikeTurn = bikeEyeTurn = 0;
            bikeDriven = true;
            BikeStage(Bike.City);
            EnterCity();
            ResetErrands();
            SitOnBike();
            BikeCamera();
        }
    }
}
