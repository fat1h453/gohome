using UnityEngine;

// Deckkoordinaten relativ zur Mitte der 48 × 40 m großen Plattform.
public sealed partial class Fernlicht
{
    static readonly Vector2 ClubBar = new Vector2(-18,-5), ClubStar = new Vector2(11,-6);
    bool LargeClub => cfg.skyClub >= .5f && girlClock < 0 || toastTime >= 0;
    bool OnParty => LargeClub && InYard && bike==Bike.City && onDeck && liftClock<0;
    Vector2 ClubPosition => BikeInCity-new Vector2(22,216);
    Vector3 DeckPoint(Vector2 pos,float h=0) => CarFloor+CitySpot(22+pos.x,216+pos.y,DeckHigh+h);
    bool hasIce, offered, welcomed, girlTalk;
    float toastTime=-1, visitAge;
    float ToastEnd => cfg.spraySeconds+cfg.sipSeconds+cfg.strokeSeconds;
    bool NearStar => (ClubPosition-ClubStar).magnitude < 2.65f + 2.05f*cfg.vehicleScale/CityScale;
    bool NearBar => Abs(ClubPosition.x-ClubBar.x)<4.4f && Abs(ClubPosition.y-ClubBar.y)<5.65f;

    void ResetClub()
    {
        hasIce=offered=welcomed=girlTalk=false;
        toastTime=-1;
        visitAge=0; clownBeat=-1;
    }

    float PhotoSnub(int seed)
    {
        float t=Mathf.Repeat(clock+Scatter(seed+9)*cfg.photoReaction,Max(1,cfg.photoReaction));
        return t<1.6f ? Sin(t*Mathf.PI/1.6f) : 0;
    }

    void TickClub(float dt)
    {
        if (!OnParty) { ResetClub(); return; }
        visitAge+=dt;
        TickPierrot();
        if (!welcomed && visitAge>=cfg.clubDelay)
        {
            welcomed=true;
            Remark("club.welcome",2.5f);
            if (cfg.mockShare>0) ErrandSound("carGiggle",cfg.clubLaugh,new Vector3(22,DeckHigh+1,216),1);
        }
        if (!girlTalk && NearStar)
        {
            girlTalk=true;
            Remark("club.girl",3);
        }
        if (toastTime>=0)
        {
            Vector2 toward=ClubStar-ClubPosition;
            bikeTurn=Mathf.MoveTowardsAngle(bikeTurn,Atan2(toward.x,toward.y)*Mathf.Rad2Deg,220*dt);
            bikeSpeed=bikeSlip=0;
            float prev=toastTime;
            toastTime+=dt;
            if (prev<cfg.spraySeconds && toastTime>=cfg.spraySeconds)
                ErrandSound("carSip",cfg.clubSip,new Vector3(33,DeckHigh,210),1);
            if (toastTime>=ToastEnd)
            {
                toastTime=-1;
                bikeFinishStage=2;
                FreeJump();
                Remark("club.end",3);
            }
            return;
        }
        if (!use || bikeAir) return;
        if (NearBar)
        {
            hasIce=true;
            offered=false;
            Sound("magClick",cfg.botClick);
            Remark("club.carry",3);
        }
        else if (NearStar && hasIce)
        {
            hasIce=false;
            offered=true;
            Remark("club.offer",3);
        }
        else if (NearStar && offered)
        {
            offered=false;
            toastTime=0;
            bikeSpeed=bikeSlip=0;
            Sound("fusePop",cfg.clubPop);
            Sound("reactorHiss",cfg.clubHiss);
            Remark("club.pop",2);
        }
    }

    void ClubHints()
    {
        if (!InYard || bike!=Bike.City) return;
        string key=null;
        if (showClock>=0) key=usingPad?"club.goPad":"club.go";
        else if (OnParty && toastTime<0)
        {
            if (NearBar) key="club.take";
            else if (NearStar) key=hasIce?"club.give":offered?"club.open":"club.find";
            else key=hasIce||offered?"club.toGirl":"club.toBar";
        }
        if (key!=null)
        {
            string hint=Txt(key);
            if (OnParty && (NearBar || NearStar && (hasIce||offered)) && !Blank(hint))
                hint=(usingPad?"[X] ":"[E] ")+hint;
            Write(Place(1020,45,1,new Vector2(.5f,.82f)),hint,21,Cream,TextAnchor.MiddleCenter,true);
        }
        if (onDeck) return;
        void Label(Vector3 p,string id)
        {
            Vector3 spot=viewCamera.WorldToViewportPoint(p);
            if (spot.z<=0 || spot.z>18 || spot.x<0 || spot.x>1 || spot.y<0 || spot.y>1) return;
            Rect area=Place(320,30,1,new Vector2(.5f,.5f));
            area.center=new Vector2(spot.x*ScreenW,(1-spot.y)*ScreenH);
            Write(area,Txt(id),17,Cream,TextAnchor.MiddleCenter,true);
        }
        if (showClock>=0)
        {
            Label(WashGlass+Vector3.up*1.46f,"club.after");
            Label(HeldPicture+Vector3.down*(cfg.photoSize*.4f+.19f),"club.before");
        }
        else
        {
            for (int i=0;i<Whole(cfg.galleryCount);i++)
            {
                Vector3 p=DisplaySlot(i);
                if ((p-viewCamera.transform.position).sqrMagnitude<130)
                    Label(p+Vector3.up*1.1f,i==0 && Posted?"club.album":"club.same");
            }
        }
    }

    int GuestCount(int role) => Whole(role==0?cfg.dancers:role==1?cfg.tuxes:role==2?cfg.servers:cfg.bathers);
    static Vector2 GuestAt(int role,int i) => role switch
    {
        0 => new Vector2(-6+i*5,6),
        1 => new Vector2(-10,-12+i*5.7f),
        2 => new Vector2(8+i*6,-15),
        _ => new Vector2(16,6+i*5)
    };

    void ClubSolids(ref float a,ref float c,float r)
    {
        PushOut(ref a,ref c,4,211,1.85f+r,5.1f+r);
        PushOut(ref a,ref c,38,225,4.4f+r,6.4f+r);
        PushOut(ref a,ref c,22,230.7f,3.55f+r,4.25f+r);
        for(int side=-1;side<=1;side+=2)
        {
            PushOut(ref a,ref c,22+side*4.6f,230,1.15f+r,1+r);
            PushOut(ref a,ref c,22+side*21,232,.65f+r,.65f+r);
            PushOut(ref a,ref c,22+side*21,201,.65f+r,.65f+r);
        }
        float radius=2.3f*cfg.vehicleScale/CityScale;
        if(cfg.clownOn>.5f) PushOut(ref a,ref c,18,215,1.34f*cfg.vehicleScale/CityScale+r,2.4f*cfg.vehicleScale/CityScale+r);
        PushOut(ref a,ref c,33,210,radius+r,radius+r);
        for (int role=0;role<3;role++)
            for (int i=0;i<GuestCount(role);i++)
            {
                Vector2 pos=GuestAt(role,i);
                PushOut(ref a,ref c,22+pos.x,216+pos.y,radius+r,radius+r);
            }
    }

    static readonly string[] outfits={"galaCrown","galaBow","clubServe","galaCrown","clubDJ"};
    void DrawClub(Vector3 floor)
    {
        // Die Bühne läuft unabhängig von der Besuchszeit des Bikes.
        float s=CityScale, beat=clubSong && (clubSong.isPlaying || clubPaused) ? clubSong.time*4*Mathf.PI : clock*cfg.discoBpm*Mathf.PI/30;
        float move=mild ? .15f:1, wave=move*cfg.clubWave*Sin(clock*2);
        void PropAt(string id,float a,float h,float c,float turn=0,float scale=1) =>
            ExtraPiece(id,DeckPoint(new Vector2(a,c),h),Quaternion.Euler(0,turn,0),Vector3.one*(scale*s));
        PropAt("galaBar",-18,0,-5);
        PropAt("clubPool",16,0,9,0,2);
        PropAt("clubWater",16,1.22f+wave,9,0,2);
        PropAt("clubBooth",0,0,13,0,1.55f);
        PropAt("galaOrb",0,4.54f,6,clock*cfg.clubSpin*move);
        for(int side=-1;side<=1;side+=2)
        {
            PropAt("galaSpeaker",side*4.6f,0,14,side*16);
            PropAt("galaPalm",side*21,0,16,side*72);
            PropAt("galaPalm",side*21,0,-15,side*43);
            PropAt("galaRing",16+side*2.6f,1.32f+wave,9+side*2,beat*2);
        }
        for(int i=0;i<6;i++)
        {
            float phase=i*Mathf.PI/3+(mild||!flashes?0:clock*cfg.clubSpin*Mathf.Deg2Rad);
            Color tint=Color.HSVToRGB(i%2==0?cfg.clubHueA:cfg.clubHueB,.8f,1);
            DrawGlow(DeckPoint(new Vector2(7*Sin(phase),6+7*Cos(phase)),.45f),3*s,
                .45f+(mild||!flashes?0:.1f*Sin(beat*.5f+i)),tint);
        }
        Vector3 target=floor+bikeAt+Vector3.up;
        Vector3 performer=DeckPoint(ClownSpot,1);
        float jeer=cfg.clownOn>.5f?DrawPierrot():0;
        for(int role=0;role<=4;role++)
            for(int i=0;i<(role==4?1:GuestCount(role));i++)
            {
                int seed=810+8*role+i;
                Vector2 pos=role==4?new Vector2(0,16.5f):GuestAt(role,i);
                Vector3 p=DeckPoint(pos,role==3 ? .65f+wave:.03f);
                Vector3 delta=target-p;
                float look=OnParty && delta.sqrMagnitude<Sq(cfg.gazeRange)?Smooth01(Sat((visitAge-cfg.clubDelay-Scatter(seed)*.45f)*2)):0;
                float angle=Mathf.LerpAngle(role==1?90:role==3?-90:180,Atan2(delta.x,delta.z)*Mathf.Rad2Deg,look);
                float laugh=Scatter(seed+17)<cfg.mockShare?look*Sat(1-visitAge/10):0;
                float mock=role<2 && Scatter(seed+17)<cfg.mockShare?jeer:0;
                Vector3 toAct=performer-p;
                angle=Mathf.LerpAngle(angle,Atan2(toAct.x,toAct.z)*Mathf.Rad2Deg,mock);
                laugh=Max(laugh,mock);
                float rhythm=Sin(beat+seed), tilt=move*((role==0?13:3)*rhythm+6*laugh*Sin(clock*14));
                float bounce=move*s*((role==0 ? .21f:.04f)*Abs(rhythm)+laugh*.09f*Abs(Sin(clock*14)));
                Matrix4x4 car=DrawLiveCar(role==1?"luxCar":"sportCar",p,angle,.8f,seed,
                    Vector3.Lerp(Vector3.Lerp(DeckPoint(Vector2.zero,1),target,look),performer,mock),bounce,4*look,cfg.vehicleScale,tilt);
                Piece(outfits[role],car);
            }
        DrawRichGirl(target,move);
    }

    static readonly Vector2 ClownSpot=new Vector2(-4,-1);
    int clownBeat=-1;
    float ActTime=>Mathf.Repeat(clock,Max(14,cfg.clownCycle));

    void TickPierrot()
    {
        if(cfg.clownOn<.5f || visitAge<5) return;
        float t=ActTime;
        int cue=t<3.6f?0:t<7?1:t<10.5f?2:3;
        if(cue==clownBeat) return;
        clownBeat=cue;
        if(cue==3 || NearStar || NearBar || toastTime>=0 || (ClubPosition-ClownSpot).sqrMagnitude>144) return;
        if(cue!=0 && cfg.mockShare<=0) return;
        Remark(cue==0?"pierrot.ask":cue==1?"pierrot.mock":"pierrot.bow",3.1f);
        ErrandSound(cue==1?"carGiggle":"carChat",cue==1?cfg.clubLaugh:cfg.errandSounds,
            cue==1?new Vector3(16,DeckHigh+1,222):new Vector3(18,DeckHigh+1,215),cue==1?1.12f:.67f);
    }

    float DrawPierrot()
    {
        float t=ActTime;
        float laugh=cfg.mockShare<=0?0:Smooth01(Sat((t-3.3f)*2))*Smooth01(Sat(8-t));
        float bow=Smooth01(Sat(t-6))*Smooth01(Sat(10-t));
        Vector3 at=DeckPoint(ClownSpot,.035f);
        Vector3 focus=Vector3.Lerp(DeckPoint(new Vector2(-6,6),1),at+Vector3.forward*2,laugh+bow);
        Matrix4x4 car=DrawLiveCar("junkCar",at,0,-1,869,focus,.045f*bow,-4*bow,cfg.vehicleScale,mild?0:1.6f*Sin(clock*3));
        Piece("pierrot",car);
        Piece("coinCup",car*Matrix4x4.TRS(new Vector3(.43f,1,1.15f),Quaternion.identity,Vector3.one*cfg.cupSize));
        for(int i=0;i<3;i++)
        {
            float u=Mathf.Repeat(clock*.69f+i/3f,1);
            float h=(1-bow)*4*u*(1-u);
            Piece("pierrotBall",car*Matrix4x4.Translate(new Vector3((i-1)*.33f,1.19f+1.53f*h,.78f)));
        }
        return laugh;
    }

    void DrawRichGirl(Vector3 target,float move)
    {
        float s=cfg.vehicleScale;
        Vector3 p=DeckPoint(ClubStar);
        Vector3 delta=target-p;
        float yawToBike=Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        float sip=toastTime<0?0:Sat((toastTime-cfg.spraySeconds)/cfg.sipSeconds);
        float stroke=toastTime<0?0:Sat((toastTime-cfg.spraySeconds-cfg.sipSeconds)/cfg.strokeSeconds);
        float interest=toastTime>=0?1:OnParty?Smooth01(Sat((visitAge-cfg.clubDelay)*2)):0;
        Quaternion q=Quaternion.Euler(-5*interest+move*7*Sin(sip*Mathf.PI),Mathf.LerpAngle(-135,yawToBike,interest),0);
        ExtraPiece("galaCoupe",p,q,Vector3.one*s);
        VehicleBox("galaCoupe",899,p,q,s);
        float blink=Sat(1-Abs(Mathf.Repeat(clock,3.9f)-2)*10);
        Vector3 glance=Quaternion.Inverse(q)*delta.normalized*interest;
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 eye=new Vector3(side*.535f,.935f,1.914f);
            ExtraPiece("galaIris",p+q*(eye+new Vector3(.067f*glance.x,.04f*glance.y,0))*s,q,Vector3.one*s);
            if(blink>.01f) ExtraPiece("galaLid",p+q*new Vector3(eye.x,eye.y,2)*s,q,new Vector3(1,blink,1)*s);
        }
        Vector3 bucket=hasIce?BikePoint(.59f,.88f,-.48f):
            offered||toastTime>=0?p+q*new Vector3(1.26f,.08f,1.06f)*s:DeckPoint(ClubBar,1.43f);
        Quaternion bq=hasIce?BikeFrame.rotation:q;
        ExtraPiece("galaIce",bucket,bq,Vector3.one*(s*.76f));
        float flight=Sat(toastTime/cfg.spraySeconds);
        Vector3 mouth=bucket+Vector3.up*(s*.91f);
        if(toastTime<0 || flight<1)
            ExtraPiece("clubCork",mouth+s*cfg.corkHeight*(Vector3.up*(4*flight*(1-flight))+q*Vector3.right*flight),Quaternion.Euler(0,0,flight*540),Vector3.one*s);
        if (toastTime<0) return;
        if (flight<1)
            for(int i=0;i<Whole(cfg.clubFoam);i++)
            {
                float t=Mathf.Repeat(flight*2+Scatter(i+14),1);
                Vector3 f=mouth+s*(Vector3.up*(4*t*(1-t)*move)+q*new Vector3(-t,.15f*Sin(i),.48f*t*Sin(i)));
                ExtraPiece("foam",f,q,Vector3.one*(s*.35f*(1-t)*Sin(flight*Mathf.PI)));
            }
        Vector3 glassPos=p+q*Vector3.Lerp(new Vector3(1,.49f,1.6f),new Vector3(0,.5f,2.03f),Sin(sip*Mathf.PI))*s;
        ExtraPiece("clubGlass",glassPos,q*Quaternion.Euler(-35*Sin(sip*Mathf.PI),0,0),Vector3.one*s);
        if (stroke<=0) return;
        Vector3 start=p+q*new Vector3(0,1.36f,.81f)*s;
        Vector3 tip=BikePoint(.22f*move*Sin(stroke*4*Mathf.PI),1.16f,.85f);
        Vector3 arm=Vector3.Lerp(q*Vector3.forward*.6f*s,tip-start,Sat(6*Min(stroke,1-stroke)));
        ExtraPiece("clubStroke",start,Quaternion.LookRotation(arm),new Vector3(s,s,arm.magnitude));
    }
}
