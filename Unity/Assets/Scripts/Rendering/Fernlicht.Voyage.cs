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
            FlightCamera();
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
        if (courtScene==LaunchScene)
            ChapterView(ExtraView.SpaceView,podCentre,Vector3.Lerp(new Vector3(5,3,10),new Vector3(1.2f,-.4f,3.4f*PodScale),Smooth01(courtClock*1.3f)),
                EaseView(ExtraView.SpaceView,courtClock*2),.04f+.13f*impactStrength,.1f*Sin(courtClock*4));
        if (courtScene==LaunchScene && CineCuts && courtClock<.45f*cfg.podBoost)
        {
            // Froschperspektive vom Thronsaal aus, die Zelle schießt über das Bild hinaus
            Vector3 low=podOrigin+new Vector3(3.6f,-.8f,6.5f);
            CineView(podCentre,low-podCentre,60,1,.06f,.12f);
        }
        if (courtScene==SpaceScene && CineCuts) SpaceCamera();
        else if (courtScene==SpaceScene)
        {
            // Schnell heran an die Gesichter und wieder weit hinaus, die Hindernisse kommen von hinten ins Bild
            float beat = courtClock*cfg.zoomRate,
                close = mild ? .35f : Smooth01(Sat(.5f+1.35f*Sin(beat*6.283f-1.2f))),
                hyper = Hyper;
            Vector3 far = new Vector3(4.5f*Sin(courtClock*.7f),2.6f+1.6f*Cos(courtClock*.9f),-cfg.zoomFar-5*hyper),
                near = new Vector3(.5f*Sin(courtClock*1.9f),.15f,-Max(PodScale+1.15f,cfg.zoomNear*PodScale));
            ChapterView(ExtraView.SpaceView,podCentre,Vector3.Lerp(far,near,close),1,
                .04f+.2f*impactStrength+.07f*hyper,cfg.zoomBank*Mathf.Deg2Rad*Sin(courtClock*2.1f)*(1-.6f*close));
            if (!mild) fov += .3f*hyper*(1-close);
        }
        if (courtScene==DescentScene)
            ChapterView(ExtraView.SpaceView,Vector3.Lerp(podCentre,LandingSpot+Vector3.up*3,.25f),
                LandingSpot+new Vector3(4.5f,.6f,-15)-Vector3.Lerp(podCentre,LandingSpot+Vector3.up*3,.25f),1,.16f*Sq(courtClock/cfg.podDescent));
        if (courtScene==DescentScene && CineCuts && courtClock<.42f*cfg.podDescent)
        {
            // Erst mit der Zelle in die Tiefe, dann Schnitt auf den wartenden Schrottplatz
            Vector3 back=(DescentPoint(0)-DescentPoint(1)).normalized;
            CineView(podCentre-back*9,back*18+new Vector3(9,6,0),64,1,.1f,.2f);
        }
        if (courtScene==SkidScene)
            ChapterView(ExtraView.SpaceView,podCentre,Vector3.Lerp(new Vector3(4.5f,2,-15),new Vector3(-.8f,3.8f,-cfg.finalDistance),
                Smooth01(courtClock/Max(.01f,cfg.podSkid))),1,.5f*impactStrength);
        if (courtScene==RescueScene)
        {
            var shot=RescueShotAt(courtClock);
            // Der erste Blick kommt weich aus der Einstellung der Bruchlandung
            float arrive=Smooth01(courtClock/1.4f);
            ChapterView(ExtraView.GroundView,Vector3.Lerp(podCentre,shot.focus,arrive),
                Vector3.Lerp(new Vector3(-.8f,3.8f,-cfg.finalDistance),shot.offset,arrive),1,.3f*impactStrength);
            if (CineCuts) RescueCuts(courtClock);
        }
        if (courtScene==FinalScene)
        {
            if (WakeScene)
            {
                var wake=WakeShot();
                ChapterView(ExtraView.GroundView,wake.focus,wake.offset);
            }
            else
                TourCarPlanet();
        }
        if (InYard && yardClock<cfg.yardBlend)
        {
            // Von der Aufstehszene weich in die Spielkamera
            var wake=WakeShot();
            ChapterView(ExtraView.GroundView,wake.focus,wake.offset,1-yardClock/Max(.01f,cfg.yardBlend));
        }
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
        Vector3 centre=podCentre+occupant[1];
        float sit=hostSeat, pace=hostPace, gun=guardBlend;
        hostSeat=hostPace=guardBlend=0;
        inPodNpc=figureMoved=true;
        figureTurn=Matrix4x4.TRS(centre,RiderTurn(1),Vector3.one)*Matrix4x4.Translate(Vector3.down*.95f);
        DrawInuit(0,0,0,0);
        figureMoved=inPodNpc=false;
        hostSeat=sit; hostPace=pace; guardBlend=gun;
        if (courtScene>=SkidScene) DrawBentCell();
        else DrawCellIce(courtScene==SealScene?Smooth01(courtClock/cfg.podClose):1);
    }

    void DrawDeepSpace()
    {
        BeginFar();
        Vector3 eye=new Vector3(cx,cy,cz);
        if (courtScene==SpaceScene) DrawTumbleSpace(eye);
        if (courtScene>=DescentScene) DrawCarPlanet();
        if (courtScene==DescentScene)
        {
            Vector3 back=(DescentPoint(0)-DescentPoint(1)).normalized;
            DrawFireTrail(1.4f,back,44,2.6f);
            DrawGlow(podCentre,16,.6f,new Color(1,.5f,.18f));
        }
        EndFar();
    }
}
