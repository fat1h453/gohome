using UnityEngine;

public sealed partial class Fernlicht
{
    const int SeekingRadio=1, CallingFly=2, AtCourt=3, GemGiven=4, Departed=5, CarWorld=6;
    int returnStage;
    float returnWait, ejectAge, nextNotice;
    bool flyActive, ejecting, sawBelly;
    bool RadioReady => returnStage == CallingFly;
    Vector3 Serpent => course.centre + course.turn * new Vector3(
        Mathf.Clamp(cfg.serpentSetX,-2,2),Mathf.Clamp(cfg.serpentSetY,0,.2f),Mathf.Clamp(cfg.serpentSetZ,-2,2));
    float BellyTop => Serpent.y + .91f;
    float DesertRate(float temperature,bool cooled) =>
        cfg.desert + temperature * cfg.heatDamage * (cooled ? 1-cfg.sprayBlock*.01f : 1);

    bool BellyContact(float before,float after)
    {
        if (!ascent || returnStage != SeekingRadio || ejecting || OnShell || Carried || grapple>0 ||
            before < BellyTop || after > BellyTop || ascentTop < BellyTop+cfg.bellyJump) return false;
        Vector3 p = Quaternion.Inverse(course.turn)*(HeroPoint-Serpent);
        if (Sq(p.x/cfg.bellyWidth)+Sq(p.z/cfg.bellyDepth)>1) return false;
        y = BellyTop;
        grounded = true;
        u = v = w = delay = attack = 0;
        ResetBoost();
        castRun = -1;
        rodInHand = false;
        jump = use = tap = shoot = false;
        ejecting = true;
        ejectAge = 0;
        Cue(ExtraSound.SnakePop,"pufferGape",HeroPoint);
        return true;
    }

    Vector3 Mouth(float side) => Serpent+course.turn*new Vector3(
        cfg.serpentLength*.43f,1.22f,side*1.52f);

    void TickEjection(float dt)
    {
        float before = ejectAge;
        ejectAge += dt;
        if (before < cfg.throatTime && ejectAge>=cfg.throatTime)
        {
            Vector3 p = Mouth(cfg.rightMouth>.5f ? 1 : -1);
            Burst(p.x,p.y,p.z,"kitGlowSpark",14,.08f);
            Sound("bubblePop",.7f);
        }
        if (ejectAge < cfg.throatTime + cfg.ejectTime) return;
        ejecting = false;
        antennaOwned = true;
        antennaDropped = false;
        returnStage = CallingFly;
        returnWait = BetweenTimes(cfg.flyWaitMin,cfg.flyWaitMax);
        Cue(ExtraSound.RadioCatch,"radio",HeroPoint);
        if (cfg.waitRadioNotice>0) Remark("story.waitRadio",cfg.waitRadioNotice);
        grounded = false;
    }

    bool ClearForPickup()
    {
        if (!grounded || OnShell || ejecting || grapple>0 || Flinging || Visiting || InRealm) return false;
        Vector3 here = course.Local(HeroPoint);
        if (Abs(here.x)<9 && Abs(here.z)<10 && (Abs(here.x)>5 || here.z>4)) return false;
        return Segment(x,y+1.79f,z,0,cfg.flyClearance+6,0,.35f,false)>.99f;
    }

    void AwaitFly(float dt)
    {
        if (DragonBusy || !RadioReady || OnShell || ejecting) return;
        returnWait = Max(0,returnWait-dt);
        if (returnWait>0) return;
        if (!DragonMayCome() || !ClearForPickup())
        {
            if (clock>=nextNotice) { if (cfg.clearSkyNotice>0) Remark("story.clearSky",cfg.clearSkyNotice); nextNotice=clock+cfg.signalReminder; }
            return;
        }
        flyActive = true;
        dragonRidden = false;
        dragonAt = dragonFrom = HeroPoint + Rotation(yaw,0,0)*new Vector3(cfg.flyStartX,cfg.flyAltitude,cfg.flyStartZ);
        dragonDir = Atan2(x-dragonAt.x,z-dragonAt.z);
        dragonGrip = dragonOffer = dragonBank = dragonPitch = 0;
        StartAct(DragonComes);
    }

    void DrawDragonfly()
    {
        Quaternion turn = Rotation(dragonDir,dragonPitch,dragonBank);
        Vector3 top = dragonAt + turn*Vector3.up*(1.16f*cfg.flyScale);
        ExtraPiece("mechFly",dragonAt,turn,Vector3.one*cfg.flyScale);
        ExtraPiece("mainRotor",top,turn*Quaternion.Euler(0,clock*cfg.rotorRpm*6,0),
            new Vector3(cfg.rotorRadius,1,cfg.rotorRadius));
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 pivot = dragonAt + turn*new Vector3(s*.47f,-.2f,.21f)*cfg.flyScale;
            Vector3 hook = Vector3.Lerp(dragonAt+turn*new Vector3(s*1.32f,-1.85f,.22f),
                HeroPoint + Rotation(dir,0,0)*new Vector3(cfg.gripWidth*s,cfg.gripHeight,cfg.gripDepth),dragonGrip);
            Vector3 elbow = (pivot+hook)*.5f+turn*new Vector3(s*.51f,0,-.18f);
            Bar("mechArm",pivot,elbow,.14f);
            Bar("mechArm",elbow,hook,.105f);
            ExtraPiece("flyClaw",hook,turn,Vector3.one);
        }
        DrawGlow(dragonAt+turn*Vector3.forward*cfg.flyScale,1.8f,.7f,Color.cyan);
        if (dragonAct==DragonComes || dragonAct==DragonGrabs)
            TrailFX(ExtraFX.DustFx,HeroPoint,Vector3.up,Color.yellow,2,.14f*Sat(1-(dragonAt.y-y)/10));
    }

    void DrawStation()
    {
        if (InRealm || course.length<=0 || Vector3.Distance(new Vector3(cx,cy,cz),course.centre)>cfg.stationRange) return;
        Quaternion r = course.turn;
        Vector3 Point(float a,float b,float c) => course.centre+r*new Vector3(a,b,c);
        ExtraPiece("burntBase",course.centre,r,Vector3.one);
        for (int family=0;family<5;family++)
        {
            string model = family==0?"ruinRadio":family==1?"ruinTape":family==2?"ruinCD":family==3?"ruinTube":"ruinMast";
            int n = Whole(family==0?cfg.radioCount:family==1?cfg.tapeCount:family==2?cfg.cdCount:
                family==3?cfg.tvCount:cfg.towerCount);
            for (int i=0;i<n;i++)
            {
                float line = ((i+.5f)/n-.5f)*14;
                Vector3 p = family==4 ? Point(line,0,9) : family==3 ? Point(line,.79f,7) :
                    Point(family==0?-7:7,.79f,family==0?line:line*.48f+(family==1?-3.6f:3.6f));
                float spin = family==4 ? 40*i : family==3 ? 180 : family==0 ? 90 : -90;
                ExtraPiece(model,p,r*Quaternion.Euler(0,spin+Scatter(i)*9,0),Vector3.one*cfg.stationSize);
            }
        }
        float throat = ejecting?Sat(ejectAge/cfg.throatTime):0;
        float side = cfg.rightMouth>.5f?1:-1;
        Vector3 stomach = Serpent+r*new Vector3(0,.35f,0);
        for (int i=0;i<16;i++)
        {
            float t=i/15f;
            Vector3 p = Serpent+r*new Vector3(-cfg.serpentLength*t*.55f,.34f-.19f*t,-.9f*Sin(t*5));
            ExtraPiece("charScale",p,r,Vector3.one*(1.15f-.94f*t));
        }
        for (int s=-1;s<=1;s+=2)
        {
            Vector3 jaw = Mouth(s);
            float open = ejecting ? Sin(Sat((ejectAge-cfg.throatTime*.65f)/(.7f*cfg.throatTime))*Mathf.PI) : 0;
            for (int k=0;k<11;k++)
            {
                float t=k/11f;
                Vector3 p = Vector3.Lerp(stomach,jaw,t)+Vector3.down*(.4f*Sin(t*Mathf.PI));
                float bump = s==side && ejecting ? .65f*Sat(1-Abs(throat-t)*6) : 0;
                ExtraPiece("charScale",p,r,Vector3.one*(.92f-.32f*t+bump));
            }
            Quaternion facing = r*Quaternion.Euler(0,90,0);
            ExtraPiece("charHead",jaw,facing*Quaternion.Euler(-(s==side?52:14)*open,0,0),Vector3.one);
            ExtraPiece("charJaw",jaw,facing*Quaternion.Euler(26*open,0,0),Vector3.one);
        }
        if (RadioReady && !flyActive)
        {
            for (int i=0;i<10;i++)
            {
                float a=i*.628319f;
                DrawGlow(DryExit+new Vector3(Cos(a),.2f,Sin(a)),.35f,
                    cfg.markerPower*(flashes?.65f+.35f*Sin(clock*4):1),Color.cyan);
            }
        }
        if (returnStage>=CallingFly) return;
        Vector3 bulge = Vector3.Lerp(stomach,Mouth(side),throat);
        if (throat<1)
        {
            ExtraPiece("radioBump",bulge,r,new Vector3(cfg.bellyWidth,.57f,cfg.bellyDepth)*(1-.6f*throat));
            DrawGlow(bulge+Vector3.up*.51f,.54f,(flashes?.55f+.4f*Sin(clock*5):.5f),Color.cyan);
        }
        else
        {
            float t=Sat((ejectAge-cfg.throatTime)/cfg.ejectTime);
            Vector3 palm = HeroPoint + Rotation(dir,0,0)*new Vector3(.27f,1.22f,.45f);
            Vector3 at = Vector3.Lerp(Mouth(side),palm,t)+Vector3.up*(cfg.ejectHeight*4*t*(1-t));
            ExtraPiece("rescueRadio",at,r*Quaternion.Euler(360*t,0,0),Vector3.one*cfg.radioScale);
            DrawGlow(at,.7f,.6f,Color.cyan);
        }
    }
}
