using UnityEngine;
using System.Collections.Generic;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float awardTime = 6f;
        public float awardCam = 7f;
        public float vipCheer = 0.7f;
        public float vipWash = 4f;
        public float vipShine = 0.65f;
        public float sparkRate = 4f;
        public float vipWater = 0.7f;
        public float fanRange = 15f;
        public float heartSize = 0.65f;
        public float heartRate = 1f;
        public float fanTime = 3f;
        public float vipGuards = 4f;
        public float vipGate = 2f;
        public float vipCheck = 8f;
        public float wheelTime = 2f;
        public float wheelAngle = 48f;
        public float throwFar = 4f;
        public float throwSound = 0.7f;
        public float throwCam = 7f;
        public float vipPose = 3f;
        public float vipFlashTime = 1f;
        public float vipFlash = 0.7f;
        public float vipCams = 4f;
        public float vipClick = 0.6f;
    }

    IEnumerable<Tool> PalaceTools()
    {
        yield return Cfg("Palace", nameof(Tuning.awardTime), "Podium", "s", 2f, 12f);
        yield return Cfg("Palace", nameof(Tuning.awardCam), "Podium camera", "m", 5f, 12f);
        yield return Cfg("Palace", nameof(Tuning.vipCheer), "Cheers", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.vipWash), "Gold wash", "s", 1f, 8f);
        yield return Cfg("Palace", nameof(Tuning.vipShine), "Shine", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.sparkRate), "Spark speed", "", 1f, 8f);
        yield return Cfg("Palace", nameof(Tuning.vipWater), "Water", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.fanRange), "Admirers", "m", 4f, 30f);
        yield return Cfg("Palace", nameof(Tuning.heartSize), "Heart size", "", 0.2f, 1.3f);
        yield return Cfg("Palace", nameof(Tuning.heartRate), "Hearts per second", "", 0.5f, 3f);
        yield return Cfg("Palace", nameof(Tuning.fanTime), "Reaction", "s", 1f, 8f);
        yield return Cfg("Palace", nameof(Tuning.vipGuards), "Guards", "", 2f, 6f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.vipGate), "Gate", "s", 0.5f, 5f);
        yield return Cfg("Palace", nameof(Tuning.vipCheck), "Gate check", "m", 3f, 14f);
        yield return Cfg("Palace", nameof(Tuning.wheelTime), "Wheelie", "s", 1f, 5f);
        yield return Cfg("Palace", nameof(Tuning.wheelAngle), "Wheelie", "deg", 25f, 60f);
        yield return Cfg("Palace", nameof(Tuning.throwFar), "Throw", "m", 2f, 6f);
        yield return Cfg("Palace", nameof(Tuning.throwSound), "Landing", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.throwCam), "Gate camera", "m", 5f, 11f);
        yield return Cfg("Palace", nameof(Tuning.vipPose), "Pose", "s", 2f, 6f);
        yield return Cfg("Palace", nameof(Tuning.vipFlashTime), "Shutter interval", "s", 0.5f, 3f);
        yield return Cfg("Palace", nameof(Tuning.vipFlash), "Flash", "", 0f, 1f);
        yield return Cfg("Palace", nameof(Tuning.vipCams), "Photographers", "", 1f, 6f, whole: true);
        yield return Cfg("Palace", nameof(Tuning.vipClick), "Shutter", "", 0f, 1f);
    }

    const string FameKey = "fernlicht.raceStatus";
    bool champion, leftBehind;
    float raceCeremony = -1, departure = -1, poseClock, flashClock, cheerWait;
    Vector3 awardFrom, gateFrom;
    bool Tossed => departure >= cfg.wheelTime;
    bool Watching => leftBehind || Tossed;
    bool PalaceScene => departure >= 0 || raceCeremony >= 0;
    float GateLift => leftBehind ? 1 : departure < 0 ? 0 : Smooth01(Sat(departure/cfg.vipGate));
    Vector3 Carpet => CitySpot(-1.6f,185);
    Vector3 LandingFoot => CarFloor + CitySpot(-1.4f,169-Min(5,cfg.throwFar));

    void ReplayFinale(bool pickup)
    {
        if (!InYard || bike!=Bike.City || !champion || PalaceScene) return;
        if (debugOpen) BeginMovie(false);
        backInYard = leftBehind = false;
        CalmBike();
        CalmPlanet();
        bikeSpeed = bikeTurn = bikePitch = 0;
        bikeWashed = bikeJumps = girlMet = true;
        bikeClean = dirtClean = 1;
        bikeAt = pickup ? CitySpot(0,166) : CitySpot(TrackX(33),HubC);
        if (!pickup) { raceCeremony=0; awardFrom=bikeAt; BikeSound("cheer",cfg.vipCheer); }
        else
        {
            champion = true;
            TickPalaceGate(0);
        }
    }

    void BeginAwards()
    {
        if(champion) return;
        Sound("racePodium",cfg.commentatorGain);
        raceCeremony = 0;
        awardFrom = bikeAt;
        CalmBike();
        bikeSpeed = 0;
        BikeSound("cheer",cfg.vipCheer);
        Remark("vip.winner",cfg.awardTime);
    }

    void TickAwards(float dt)
    {
        float before = raceCeremony;
        raceCeremony += dt;
        float wash = Sat((raceCeremony-cfg.awardTime)/cfg.vipWash);
        bikeAt = Vector3.Lerp(awardFrom, CitySpot(TrackX(33),HubC,.65f),Smooth01(Sat(raceCeremony)));
        bikeTurn = Mathf.MoveTowardsAngle(bikeTurn,0,180*dt);
        if(before < cfg.awardTime && raceCeremony >= cfg.awardTime)
        {
            BikeSound("champFizz",cfg.vipWater);
            Remark("vip.wash",cfg.vipWash);
        }
        if(wash>0) bikeClean = Max(bikeClean,wash);
        if (use && raceCeremony>.5f && raceCeremony<cfg.awardTime)
        {
            use=false;
            raceCeremony=cfg.awardTime;
            BikeSound("champFizz",cfg.vipWater);
            return;
        }
        if(wash < 1 && !(use && raceCeremony>cfg.awardTime+.35f)) return;
        use = false;
        raceCeremony = -1;
        champion = true;
        bikeWashed = true;
        bikeFinishStage = 2;
        bikeClean = dirtClean = bikePride = 1;
        bikeAt = CitySpot(TrackX(33),HubC);
        bikeTurn = 90;
        raceState = Heat.Grid;
        raceWait = 0;
        Remark("vip.palace",6);
    }

    void TickPalaceGate(float dt)
    {
        cheerWait -= dt;
        Vector2 me = BikeInCity;
        if (champion && cheerWait<=0)
            for(int i=0;i<ErrandCount;i++)
                if ((errands[i].at-bikeAt/CityScale+CitySpot(0,0)/CityScale).sqrMagnitude<Sq(cfg.fanRange))
                {
                    BikeSound("carHorn",cfg.fanVolume); cheerWait=cfg.fanTime+cfg.fanCooldown; break;
                }
        if (Abs(me.x)>4 || me.y < 172-cfg.vipCheck || me.y>172 || bikeAir || onDeck) return;
        if(!champion)
        {
            if(feedbackTimer<=0) Remark("vip.deny",3);
            return;
        }
        departure = 0;
        gateFrom = bikeAt;
        CalmBike();
        bikeSpeed = 0;
        Remark("vip.alone",3);
    }

    void SetOnFoot()
    {
        leftBehind = true;
        departure = -1;
        bikeAt = Carpet;
        bikeTurn = 180;
        bikePitch = friendSeat = 0;
        Vector3 p = LandingFoot;
        (x,y,z) = (p.x,p.y,p.z);
        camY = y;
        friendAt = p + Vector3.right*2.7f;
        friendTrail.Clear();
        yaw = dir = friendDir = 0;
        poseClock = flashClock = savedGlow = 0;
        pitch = .08f;
        u = v = w = 0;
        grounded = true;
        ascent = hopping = false;
        (safeX,safeZ,safeYaw) = (x,z,yaw);
        bodyX = -99999;
        invul = 2;
    }

    void ResumeChampion()
    {
        if (!champion) return;
        bool walking = leftBehind;
        OpenYard();
        barrierBroken = bikeJumps = bikeWashed = true;
        bikeDriven = true;
        BikeStage(Bike.City);
        EnterCity();
        CalmPlanet();
        bikeAt = CitySpot(0,151);
        bikeTurn = 0;
        if (backInYard) FinishHaul();
        else if(walking) SetOnFoot();
        else SitOnBike();
    }

    void TickDeparture(float dt)
    {
        float prev = departure;
        departure += dt;
        float k = Sat(departure/cfg.wheelTime);
        float flight = Sat((departure-cfg.wheelTime)/.9f);
        bikeAt = Vector3.Lerp(gateFrom,CitySpot(0,169),Smooth01(Sat(k*2)));
        bikeTurn = Mathf.MoveTowardsAngle(bikeTurn,0,360*dt);
        bikePitch = cfg.wheelAngle * Smooth01(Sat(2*k-1))*(1-flight);
        bikeAt.y += .72f*Sin(bikePitch*Mathf.Deg2Rad);
        if(!Tossed) return;
        if(prev < cfg.wheelTime) BikeSound("carScoff",cfg.throwSound);
        friendSeat = 0;
        Vector3 p = Vector3.Lerp(CarFloor+CitySpot(0,169,1.3f),LandingFoot,flight)+Vector3.up*(2*Sin(flight*Mathf.PI));
        (x,y,z) = (p.x,p.y,p.z);
        friendAt = p + Vector3.right*(.7f+2*flight);
        if (flight>=1 && prev<cfg.wheelTime+.9f)
        {
            impactStrength = .8f;
            heroMouth = friendMouth = 1;
            BikeSound("bootLand",cfg.throwSound);
        }
        if (flight>=1) TickHaul(dt);
    }

    bool BesideSaveLamp => leftBehind && (HeroPoint-CarFloor-CitySpot(-6,168)).sqrMagnitude<Sq(2*CityScale);
    float savedGlow;
    void PalaceFootBounds()
    {
        Vector3 p=(HeroPoint-CarFloor-CitySpot(0,0))/CityScale;
        for(int i=0;i<ErrandCount;i++)
            VehicleContact(ref p.x,ref p.z,p.y,.48f,errands[i].at,errands[i].turn,errands[i].model);
        PushOut(ref p.x,ref p.z,-6,168,.91f,.91f);
        x=CarFloor.x+cfg.bikeSpotX+Mathf.Clamp(p.x,-11,11)*CityScale;
        z=CarFloor.z+CityZ+Mathf.Clamp(p.z,161.5f,170.5f)*CityScale;
    }

    void TickShoot(float dt)
    {
        poseClock += dt;
        savedGlow=Max(0,savedGlow-dt);
        if(use && BesideSaveLamp && savedGlow<=0)
        {
            use=false;
            SaveSession();
            savedGlow=2;
            BikeSound("magClick",.8f);
        }
        float phase = Mathf.Repeat(poseClock/cfg.vipPose,5);
        float pose = phase<1 ? -24 : phase<2 ? 18 : phase<3 ? 0 : phase<4 ? 32 : -8;
        bikeTurn = Mathf.MoveTowardsAngle(bikeTurn,180+pose,48*dt);
        bikePitch = phase<1 ? 6*Sin(phase*Mathf.PI) : 0;
        flashClock -= dt;
        if(phase<4 && flashClock<=0)
        {
            flashClock = cfg.vipFlashTime;
            BikeSound("magClick",cfg.vipClick);
            if(phase<1) BikeSound("cheer",cfg.vipCheer);
        }
    }

    void VipCamera()
    {
        Vector3 focus = CarFloor+bikeAt+Vector3.up;
        Vector3 eye = raceCeremony>=0 ? focus+new Vector3(.72f,.32f,.8f)*cfg.awardCam :
            CarFloor+CitySpot(cfg.throwCam,163,3.8f);
        if(departure>=0) focus=Vector3.Lerp(focus,HeroPoint+Vector3.up,.5f);
        if (Tossed)
        {
            float airborne = Smooth01(Sat((HaulClock+cfg.haulApproach)/cfg.haulApproach))
                * (1-Smooth01(Sat((HaulClock-HaulDuration-3)/1.7f)));
            float low = ReturningNearYard ? 1-airborne : 0;
            focus = HeroPoint + new Vector3(1.3f,.9f+3*airborne,.6f);
            Vector3 offset = Vector3.Lerp(new Vector3(.65f,.56f,-1),new Vector3(.22f,1.05f,-.5f),low);
            eye = focus + offset*cfg.throwCam*(1+.68f*airborne);
        }
        (cx,cy,cz)=(eye.x,eye.y,eye.z);
        LookAt(focus.x,focus.y,focus.z);
    }

    void AdmireBike(Vector3 at, ref float turn, ref Vector3 look, ref float hop, int seed)
    {
        if (Broadcasting && Dist(at.x-HeroPoint.x,at.z-HeroPoint.z)<cfg.haulMock)
        {
            turn += mild ? 15 : 45 + 8*Sin(clock*5+seed);
            look = at + Quaternion.Euler(0,turn,0)*Vector3.forward*5;
            return;
        }
        if(!champion || departure>=0 || bike!=Bike.City || leftBehind || (at-CarFloor-bikeAt).sqrMagnitude>Sq(cfg.fanRange)) return;
        float t=Mathf.Repeat(clock+Scatter(seed)*3,cfg.fanTime+cfg.fanCooldown);
        if (t >= cfg.fanTime) return;
        float pulse = Sin(Mathf.PI*t/cfg.fanTime);
        Vector3 target = CarFloor+bikeAt+Vector3.up;
        look=Vector3.Lerp(look,target,pulse);
        float face = Atan2(target.x-at.x,target.z-at.z)*Mathf.Rad2Deg;
        turn += Mathf.Clamp(Mathf.DeltaAngle(turn,face),-cfg.fanTurn,cfg.fanTurn)*pulse*(mild ? .25f : 1);
        if (!mild) hop+=Max(0,Sin(t*7))*pulse*.34f*cfg.fanPower;
        DrawGlow(at+Vector3.up*.86f,1.3f,pulse*cfg.fanPower*.45f,Color.yellow);
        float f=Mathf.Repeat(t*cfg.heartRate,1);
        ExtraPiece("vipHeart",at+Vector3.up*(2+f*1.6f),Quaternion.Euler(0,Atan2(cx-at.x,cz-at.z)*Mathf.Rad2Deg,0),Vector3.one*(cfg.heartSize*Sin(f*Mathf.PI)*pulse*cfg.fanPower));
    }

    void DrawFame(Vector3 floor)
    {
        Vector3 at=floor+bikeAt;
        if(champion || raceCeremony>=0)
        {
            ExtraPiece("vipCrown",BikeFrame.MultiplyPoint3x4(new Vector3(0,1.32f,.92f)),Quaternion.Euler(0,bikeTurn,0),Vector3.one*.64f);
            if(champion || raceCeremony>cfg.awardTime)
                for(int i=0;i<5;i++)
                {
                    float t=clock*cfg.sparkRate+i*2.51f;
                    DrawGlow(at+new Vector3(.58f*Sin(i*3),.9f+.45f*Cos(i),Cos(i*3)),.42f,cfg.vipShine*Sq(Sin(t)),Color.white);
                }
        }
        if(raceCeremony>=0)
        {
            float a=TrackX(33);
            if (raceCeremony < 1) return;
            if (flashes && !mild && cfg.skyBurst>0 && raceCeremony<cfg.awardTime)
                for(int i=0;i<36;i++)
                {
                    float age = Mathf.Repeat(raceCeremony*.7f + i%3*.33f,1);
                    Vector3 origin = floor+CitySpot(a-9,HubC+(i%3-1)*7,7);
                    Vector3 ray = new Vector3(Sin(i*3),Cos(i*7),Sin(i*7));
                    DrawGlow(origin+ray*age*4-Vector3.up*age*age*2,.7f,(1-age)*cfg.skyBurst,
                        i%3==0 ? Color.cyan : Color.yellow);
                }
            DrawLiveCar("hostCar",floor+CitySpot(a-4,HubC+4),135,1,9790,at);
            for(int i=0;i<Whole(cfg.raceDrones);i++)
            {
                float phase = i*2.4f + (mild ? 0 : clock*.4f);
                Vector3 drone = at + new Vector3(6*Sin(phase),4+i,6*Cos(phase));
                ExtraPiece("goldDrone",drone,Quaternion.LookRotation(at-drone),Vector3.one);
            }
            RacePart("raceGold",floor,a,HubC,.28f,4,.63f,4);
            CityPiece("trophy",floor,a+1.55f,HubC,.65f,clock*60,.55f);
            RacePart("raceRed",floor,a,HubC+2,.45f,4,.22f,.1f);
            for(int i=0;i<Whole(cfg.washHelpers);i++)
            {
                float side=i%2==0?1:-1;
                Vector3 p=floor+CitySpot(a+side*5.7f,HubC-8+i/2*4);
                bool polish = raceCeremony>=cfg.awardTime && i/2==2;
                float reach = polish ? Smooth01(Sat((raceCeremony-cfg.awardTime)*1.5f)) : 0;
                p.x -= side*2.7f*CityScale*reach;
                var helper = DrawLiveCar(i%2==0?"ladyBelle":"ladyMini",p,-90*side,1,8600+i,at,
                    mild || polish ? 0 : Abs(Sin(clock*4+i))*.7f);
                if (reach>0)
                {
                    float stroke = mild ? 0 : clock*6+i;
                    Vector3 target = at+new Vector3(side*.62f,.96f+.2f*Sin(stroke),.55f*Cos(stroke));
                    Vector3 hand = HostArm(helper,1,Vector3.Lerp(p+Vector3.up,target,reach));
                    ExtraPiece("hostCloth",hand,Quaternion.Euler(0,90,25*Sin(stroke)),Vector3.one);
                }
                ExtraPiece("vipHeart",p+Vector3.up*(2.6f+.4f*Sin(clock*4+i)),Quaternion.identity,Vector3.one*.55f);
            }
            bool rinse=raceCeremony>=cfg.awardTime;
            if (!rinse)
            {
                for (int i=0;i<Whole(cfg.autographKids);i++)
                {
                    float eager = mild ? 0 : Max(0,Sin(clock*5+i));
                    Vector3 guest = floor+CitySpot(a-2.85f+1.9f*i,HubC-4.3f+.3f*eager);
                    DrawLiveCar(KidShapes[i%KidShapes.Length],guest,0,1,9830+i,at,.13f*eager);
                    Vector3 card = guest+Vector3.up*(1.15f+.22f*eager);
                    ExtraPiece("raceWhite",card,Quaternion.Euler(-22,0,7*i-12),new Vector3(.69f,.43f,.04f));
                    ExtraPiece("vipHeart",card+Vector3.forward*.06f,Quaternion.identity,Vector3.one*.19f);
                }
            }
            if(rinse)
            {
                if (cfg.washJet>0)
                {
                    Vector3 engine = floor+CitySpot(a,HubC-7);
                    Matrix4x4 truck = DrawLiveCar("fireTender",engine,0,1,9840,at);
                    Vector3 nozzle = truck.MultiplyPoint3x4(new Vector3(0,3,2.2f));
                    Bar("ashRail",nozzle-Vector3.forward*1.1f,nozzle,.21f);
                    for (int i=0;i<Whole(cfg.washJet);i++)
                    {
                        float f = Mathf.Repeat(clock*(mild ? .7f : 1.6f)+i/cfg.washJet,1);
                        Vector3 water = Vector3.Lerp(nozzle,at+Vector3.up*.62f,f)
                            +new Vector3(.53f*f*Sin(i*13),3*f*(1-f),.7f*f*Sin(i*7));
                        Vector3 tangent = at-nozzle+Vector3.up*(3.62f-6*f);
                        float width = .13f+.17f*f;
                        ExtraPiece("jetWater",water,Quaternion.LookRotation(tangent),new Vector3(width,width,.65f));
                    }
                }
                for(int s=-1;s<=1;s+=2)
                    CityPiece("washBrush",floor,a+s*1.35f,HubC-1.25f, .7f, mild ? 0 : clock*310*s,.65f);
                for(int i=0;i<Whole(cfg.washBubbles);i++)
                {
                    float age = Mathf.Repeat(clock*.7f+Scatter(i),1);
                    CityPiece("foam",floor,a+Sin(i*3)*.65f,HubC+Cos(i)*1.2f,.7f+1.6f*(1-age),i*40,.6f*Sin(age*Mathf.PI));
                }
                RacePart("raceMint",floor,a,HubC,4,4,.5f,1);
                for(int s=-1;s<=1;s+=2) RacePart("raceDark",floor,a+s*2,HubC,2,.25f,4,1);
            }
            for(int i=0;i<Whole(rinse ? cfg.washSpray : cfg.awardPaper);i++)
            {
                float y0=Mathf.Repeat(i*.69f-clock*(rinse?6:2),4);
                ExtraPiece(rinse?"raceMint":i%2==0?"raceGold":"raceRed",floor+CitySpot(a+Sin(i*8)*(rinse?1:3),HubC+Cos(i)*2,.65f+y0),
                    Quaternion.Euler(0,i*35,rinse?0:clock*120),new Vector3(.06f,rinse?.4f:.14f,.07f));
            }
        }
        if(BikeInCity.y<94)return;
        for(int s=-1;s<=1;s+=2) for(int j=0;j<6;j++)
        {
            Vector3 lamp=floor+CitySpot(s*4.4f,178+j*5,1.1f);
            RacePart("raceGold",floor,s*4.4f,178+j*5,.45f,.13f,.9f,.13f);
            ExtraPiece("vipLamp",lamp,Quaternion.identity,Vector3.one*.52f);
            DrawGlow(lamp,1.6f,.48f+.08f*Sin(clock+j),new Color(1,.72f,.41f));
        }
        for(int s=-1;s<=1;s+=2)
        {
            RacePart("raceWhite",floor,s*16.5f,206,1,.4f,2,68);
            RacePart("raceWhite",floor,s*10.25f,172,.6f,12.5f,1.2f,.5f);
            RacePart("raceGold",floor,s*4,172,3,.6f,6,.6f);
            for(int j=0;j<12;j++)RacePart("raceGold",floor,s*(4.5f+j),172,1.7f,.12f,2,.12f);
        }
        for(int j=-7;j<=7;j++) RacePart("raceGold",floor,j*.5f,172,1.6f+GateLift*5,.13f,3.2f,.2f);
        RacePart("raceGold",floor,0,172,3+GateLift*5,8,.35f,.2f);
        RacePart("raceRed",floor,0,188,.04f,7,.05f,31);
        for(int i=0;i<Whole(cfg.vipGuards);i++)
        {
            float a=(i%2==0?1:-1)*(6+4*(i/2));
            DrawLiveCar("policeVan",floor+CitySpot(a,175),180,1,8700+i,HeroPoint);
            RacePart("raceDark",floor,a,175,2,1.8f,.8f,1.5f);
            for(int s=-1;s<=1;s+=2)RacePart("raceDark",floor,a+s*.45f,173.7f,2,.24f,.24f,2.4f);
        }
        RacePart("raceWhite",floor,0,208,.42f,9,.8f,8);
        RacePart("raceMint",floor,0,208,.85f,8,.1f,7);
        for(int i=0;i<12;i++)
        {
            float t=Mathf.Repeat(clock+i*.23f,1);
            RacePart("raceMint",floor,3*t*Sin(i*2.4f),208+3*t*Cos(i*2.4f),1+10*t*(1-t),.22f,.42f,.22f);
        }
        if(!leftBehind)return;
        RacePart("raceGold",floor,-6,168,.55f,.76f,1.1f,.76f);
        Vector3 beacon=floor+CitySpot(-6,168,1.38f);
        ExtraPiece("vipLamp",beacon,Quaternion.identity,Vector3.one*.66f);
        DrawGlow(beacon,2.4f,savedGlow>0?1:.55f+.12f*Sin(clock*2),new Color(.44f,1,.84f));
        DrawLiveCar("luxCar",floor+CitySpot(1.7f,185),180-(bikeTurn-180)*.65f,1,8800,HeroPoint);
        CityPiece("vipCrown",floor,1.7f,185,1.39f,180);
        for(int i=0;i<Whole(cfg.vipCams);i++)
        {
            Vector3 p=floor+CitySpot((i%2==0?1:-1)*(3.6f+i*.32f),179+i*.6f,1.6f+.35f*Sin(clock+i));
            ExtraPiece("goldDrone",p,Quaternion.LookRotation(at-p),Vector3.one*.55f);
            if(flashes && flashClock>cfg.vipFlashTime-.1f && i==Whole(poseClock/cfg.vipFlashTime)%Whole(cfg.vipCams))
                DrawGlow(p,2.8f,cfg.vipFlash,Color.white);
        }
    }
}
