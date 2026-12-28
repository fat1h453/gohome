using UnityEngine;

public sealed partial class Fernlicht
{
    void VoyageCamera()
    {
        if (characterEditorOpen) return;
        if (story==StoryFlight)
        {
            Quaternion turn=Rotation(dragonDir,0,0);
            float seconds = PathLength/Max(1,dragonPace);
            float toStrike = (DuelPart-StrikePart)*seconds;
            if (toStrike>-.85f && toStrike<1 && DuelPart<ReachPart)
                ChapterView(ExtraView.ImpactView,HeroPoint+Vector3.up*1.65f,
                    turn*new Vector3(-2,.55f,-3.3f),EaseView(ExtraView.ImpactView,Min(toStrike+.85f,1-toStrike)),.03f);
            if (DuelPart>ReachPart-.025f && DuelPart<DuelFalls)
                ChapterView(ExtraView.RescueView,HeroPoint+turn*new Vector3(.65f,1.58f,0),
                    turn*new Vector3(.7f,-.5f,4.35f),EaseView(ExtraView.RescueView,
                    seconds*Min(DuelPart-ReachPart+.025f,DuelFalls-DuelPart)),.04f);
        }
        if (OnShell)
            ChapterView(ExtraView.RideView,HeroPoint+Vector3.up*.6f,-course.forward*5+Vector3.up*3+course.side*1.8f,
                sliding==1 ? EaseView(ExtraView.RideView,slideTime) : 1,.017f);
        if (ejecting)
            ChapterView(ExtraView.RadioView,Serpent+Vector3.up*1.75f+course.side,
                course.turn*new Vector3(1,2,-7),EaseView(ExtraView.RadioView,ejectAge));
        if (Offering)
            ChapterView(ExtraView.GiftView,QueenStand+Vector3.up*1.25f,new Vector3(2.4f,.55f,1.7f),
                EaseView(ExtraView.GiftView,courtClock));
        if (courtScene==MagicScene || courtScene==SealScene)
            ChapterView(ExtraView.MagicView,Vector3.Lerp(QueenStand+Vector3.up, podCentre,.68f),
                new Vector3(3.9f,2,6.1f),courtScene==MagicScene?EaseView(ExtraView.MagicView,courtClock):1);
        if (courtScene>=LaunchScene && courtScene<=DescentScene)
        {
            float close = courtScene==SpaceScene && !mild ? .5f+.5f*Cos(courtClock*cfg.skyTurn+Mathf.PI) : 0;
            Vector3 far = courtScene==LaunchScene ? new Vector3(5,3,10) :
                new Vector3(4,3,9+4*Cos(courtClock*.6f));
            Vector3 near = podTurn*new Vector3(0,.3f,Max(3.5f,2.1f*PodScale));
            ChapterView(ExtraView.SpaceView,podCentre,Vector3.Lerp(far,near,close),
                courtScene==LaunchScene ? EaseView(ExtraView.SpaceView,courtClock):1,
                .04f+.13f*impactStrength,.13f*Sin(courtClock*2));
        }
        if (courtScene==SkidScene)
            ChapterView(ExtraView.SpaceView,podCentre,new Vector3(4,3,13));
        if (courtScene>=SkidScene)
            ChapterView(ExtraView.GroundView,podCentre+Vector3.down*.5f,
                new Vector3(.8f,3.8f,cfg.finalDistance),courtScene==SkidScene?EaseView(ExtraView.GroundView,courtClock):1,.2f*impactStrength);
    }

    void DrawCeremony()
    {
        if (courtScene==0 || BeyondCastle) return;
        Vector3 stone = crownAt;
        if (Offering)
        {
            Vector3 palms=(ropeHands[0]+ropeHands[1])*.5f;
            float offer=Smooth01(courtClock/cfg.courtOffer);
            Vector3 start=Vector3.Lerp(HeroPoint+Vector3.up,palms,offer);
            stone = Vector3.Lerp(start,throneHand,Smooth01((courtClock-cfg.courtOffer)/cfg.courtTake));
            stone = Vector3.Lerp(stone,crownAt,Smooth01((courtClock-GemTransfer)/cfg.courtCrown));
        }
        ExtraPiece("taleDiamond",stone,Quaternion.identity,Vector3.one*cfg.jewelSize*.36f);
        float glint=Offering && crownLit ? Sat(1-(courtClock-GemSet)/Max(.001f,cfg.jewelFlare)) : 0;
        DrawGlow(stone,.28f+glint,.55f,Color.cyan);
        if (courtScene!=MagicScene) return;
        Vector3 chest = HeroPoint+Vector3.up;
        Bar("ionRay",kingWand,chest,cfg.beamWidth);
        TrailFX(ExtraFX.ArcFx,chest,Vector3.up,Color.cyan,.6f,.6f);
        float open=Smooth01(courtClock/cfg.podOpen);
        Matrix4x4 gate=Matrix4x4.TRS(podCentre,Quaternion.identity,Vector3.one*PodScale);
        DrawCaptive(gate*Matrix4x4.Translate(new Vector3(-.32f*open,0,0))*Matrix4x4.Scale(Vector3.one*.64f));
        DrawCellIce(1-open);
    }

    void DrawCellIce(float sealedAmount)
    {
        // Zwei Ringe kennzeichnen die Öffnung auch dann, wenn die Eishülle fast durchsichtig ist.
        if (sealedAmount<1)
            for (int s=-1;s<=1;s+=2)
                ExtraPiece("iceHoop",podCentre+podTurn*Vector3.up*(s*PodScale*(1-sealedAmount)),
                    podTurn,Vector3.one*PodScale);
        Matrix4x4 mat = Matrix4x4.TRS(podCentre,podTurn,Vector3.one*PodScale);
        if (sealedAmount>.5f)
            ExtraPiece("cellFrame",podCentre,podTurn,Vector3.one*PodScale);
        if (CellShell() is Mesh shell)
            DrawHolo(HoloGlow,shell,mat,cfg.cellGlow*sealedAmount,new Color(.4f,.78f,1));
        TrailFX(ExtraFX.FrostFx,podCentre,Vector3.up*.6f,Color.cyan,PodScale,.28f*cfg.cellFrost);
    }

    void DrawPodActors()
    {
        Person(x,y,z,dir,coat ? 1 : 0,false);
        Vector3 centre=podCentre+podTurn*occupant[1];
        float sit=hostSeat, pace=hostPace, gun=guardBlend;
        hostSeat=hostPace=guardBlend=0;
        inPodNpc=figureMoved=true;
        figureTurn=Matrix4x4.TRS(centre,podTurn,Vector3.one)*Matrix4x4.Translate(Vector3.down*.95f);
        DrawInuit(0,0,0,0);
        figureMoved=inPodNpc=false;
        hostSeat=sit; hostPace=pace; guardBlend=gun;
        DrawCellIce(courtScene==SealScene?Smooth01(courtClock/cfg.podClose):1);
    }

    void DrawDeepSpace()
    {
        BeginFar();
        Vector3 eye=new Vector3(cx,cy,cz);
        if (courtScene==SpaceScene || courtScene==DescentScene)
        {
            ExtraPiece("spaceDome",eye,Quaternion.identity,Vector3.one*310);
            float path=courtScene==SpaceScene?Sat(courtClock/cfg.podJourney):1;
            Vector3 home=podCentre+new Vector3(-10-65*path,3,-48-135*path);
            Obj("knightOrb",home.x,home.y,home.z,path,30/(1+5*path));
            for (int i=0;i<Whole(cfg.planetCount);i++)
            {
                float k=(i+.45f)/Max(1,cfg.planetCount)-path;
                Vector3 p=podCentre+new Vector3(19*(i%2==0?1:-1),9*Sin(i*7),-k*270);
                Obj("passingOrb",p.x,p.y,p.z,i+path,4+4*Scatter(i));
            }
            Vector3 world=podCentre+new Vector3(9,-24,-175+135*path);
            if (courtScene==SpaceScene) Obj("roadGlobe",world.x,world.y,world.z,.3f*path,12+16*path);
            for (int i=0;i<Whole(cfg.starStreaks);i++)
            {
                float t=Mathf.Repeat(i*.618f+path*6,1);
                Vector3 p=podCentre+new Vector3(Sin(i*7)*24,Cos(i*5)*17,10-85*t);
                Bar("ionRay",p,p+Vector3.forward*(mild?.15f:cfg.starLength),.034f);
            }
        }
        if (courtScene>=DescentScene)
        {
            Vector3 floor=LandingSpot-Vector3.up*(1.14f*PodScale+Max(0,cfg.podLandY));
            ExtraPiece("motorLand",floor,Quaternion.identity,Vector3.one);
            ShowFleet("littleCar",Whole(cfg.carCount),0,floor,new Vector3(cfg.carSetX,cfg.carSetY,cfg.carSetZ));
            ShowFleet("bigRig",Whole(cfg.truckCount),1,floor,new Vector3(cfg.truckSetX,cfg.truckSetY,cfg.truckSetZ));
            ShowFleet("motorBike",Whole(cfg.bikeCount),2,floor,new Vector3(cfg.bikeSetX,cfg.bikeSetY,cfg.bikeSetZ));
            ShowFleet("rideToy",Whole(cfg.toyCount),3,floor,new Vector3(cfg.toySetX,cfg.toySetY,cfg.toySetZ));
            if (courtScene==SkidScene)
                TrailFX(ExtraFX.DustFx,podCentre-Vector3.up*PodScale,Vector3.up*2,Color.white,3,.65f);
        }
        EndFar();
    }

    void ShowFleet(string model,int count,int family,Vector3 origin,Vector3 offset)
    {
        float gap=Max(6.6f*cfg.vehicleScale,cfg.vehicleGap);
        for (int i=0;i<count;i++)
        {
            int k=(i-1)*2+family%2;
            float side=family<2?-1:1;
            float strip=PodScale+2.55f+cfg.vehicleScale;
            Vector3 p=i==0 ?
                new Vector3(side*(family==0||family==2?strip:strip-.95f),0,
                    (family==0?-5:family==1?.7f:family==2?-2:2.6f)*cfg.vehicleScale)
                : new Vector3(side*(strip+(k%9)*gap),0,-12*cfg.vehicleScale-(k/9)*gap);
            if (family==3 && i==0) p.x=strip-1.6f;
            p+=offset;
            if (Abs(p.x)<PodScale+1.3f) p.x=side*(PodScale+1.3f);
            ExtraPiece(model,origin+p,Quaternion.Euler(0,-side*(i==0?32:55*Scatter(k)),0),
                Vector3.one*cfg.vehicleScale);
        }
    }
}
