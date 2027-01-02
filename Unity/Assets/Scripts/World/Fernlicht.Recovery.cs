using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float streetAppeal=1;
        public float appealEvery=16;
        public float patrolMin=12;
        public float patrolMax=28;
    }

    // Freie Randabschnitte außerhalb der Einfahrten und der sechs Spiegelbuchten.
    static readonly Vector2[] appealStops={
        new Vector2(11,25), new Vector2(11,47), new Vector2(-11,41),
        new Vector2(11,59), new Vector2(-11,103), new Vector2(11,118),
        new Vector2(-11,132), new Vector2(11,146)
    };
    static readonly string[] appealModels={"junkCar","junkVan","littleCar"};
    float appealTime=-4, patrolDelay, depotSeconds;
    int appealIndex=-1,appealRound;
    string appealCar;
    Vector3 appealAt,loaderAt,bedAt;
    float appealYaw,hookDrop,hookLift,hookAcross,hookSet,releaseHook;
    float PatrolTime=>appealTime-5-patrolDelay;
    bool RecoveryOpen=>appealTime>=0 && appealIndex>=0 && cfg.streetAppeal>.5f;
    float Passage=>RecoveryOpen && PatrolTime>=11?Sat((33-Abs(bedAt.z))/10):0;
    int depotArrivals;

    void TickRecovery(float dt)
    {
        if(!barrierBroken || cfg.streetAppeal<.5f)
        {
            appealTime=-4; appealIndex=-1; depotSeconds=0;
            return;
        }
        appealTime+=dt;
        if(appealTime<0) return;
        if(appealIndex<0)
        {
            int seed=worldSeed%10000+87*(++appealRound);
            int start=Mathf.Clamp(Mathf.FloorToInt(Scatter(seed)*appealStops.Length),0,appealStops.Length-1);
            float best=float.MaxValue;
            for(int j=0;j<appealStops.Length;j++)
            {
                int k=(start+j)%appealStops.Length;
                float d=(appealStops[k]-BikeInCity).magnitude;
                if(d<6) continue;
                float rank=d+Scatter(seed+1+j)*38;
                if(rank<best){ best=rank; appealIndex=k; }
            }
            if(appealIndex<0){ appealTime=-1; return; }
            patrolDelay=Lerp(Min(cfg.patrolMin,cfg.patrolMax),Max(cfg.patrolMin,cfg.patrolMax),Scatter(seed+31));
            appealCar=appealModels[Mathf.Clamp(Mathf.FloorToInt(Scatter(seed+39)*appealModels.Length),0,appealModels.Length-1)];
        }
        Vector2 bay=appealStops[appealIndex];
        float side=Mathf.Sign(bay.x), ratio=cfg.vehicleScale/CityScale;
        float t=PatrolTime;
        float In(float value,float start,float duration)=>Smooth01(Sat((value-start)/duration));
        float approach=In(appealTime,0,5);
        float drive=In(t,0,4);
        hookDrop=In(t,4,1.35f);
        hookLift=In(t,5.35f,1.55f);
        hookAcross=In(t,6.9f,2.4f);
        hookSet=In(t,9.3f,1.45f);
        releaseHook=In(t,10.75f,1.4f);
        float run=Max(0,t-12.15f);
        float metres=run<3 ? 2*run*run : 18+(run-3)*12;
        float depot=(CityZ-YardNorth+5)/CityScale;
        float travel=Min(bay.y+depot,metres/CityScale);
        bedAt=new Vector3(0,0,bay.y+31*(1-drive)-travel);
        loaderAt=bedAt+Vector3.back*(6*ratio);
        float unload=In(depotSeconds,0,2.5f);
        float xPos=bay.x-side*2.15f*(1-approach);
        float zPos=bay.y+19*(1-approach);
        float height=(3.9f*hookLift-3.08f*hookSet)*ratio;
        appealAt=Vector3.Lerp(new Vector3(xPos,0,zPos),bedAt,hookAcross)+Vector3.up*height;
        appealAt+=new Vector3(side*4*unload,ratio*(2*Sin(unload*Mathf.PI)-.82f*unload),0);
        appealYaw=180-side*6.45f+side*6.45f*approach+side*65*In(appealTime,3.8f,1.2f)*(1-hookLift);
        if(!BikeBusy && !onDeck && (BikeInCity-bay).sqrMagnitude<400)
        {
            if(t>=4 && t-dt<4) Remark("police.tow",2.7f);
            if(t>=11 && t-dt<11) Remark("police.gone",3);
        }
        if(t>=5.35f && t-dt<5.35f) ErrandSound("magnetClang",.87f,appealAt,1);
        if(t>=10.75f && t-dt<10.75f) ErrandSound("doorRip",.38f,bedAt,1);
        if(travel>=bay.y+depot)
        {
            depotSeconds+=dt;
            if(depotSeconds>3)
            {
                depotArrivals++;
                depotSeconds=0;
                appealIndex=-1;
                appealTime=-Max(1,cfg.appealEvery);
            }
        }
    }

    void RecoveryContact(ref float x0,ref float z0,float h,float r)
    {
        if(!RecoveryOpen) return;
        VehicleContact(ref x0,ref z0,h,r,appealAt,appealYaw,appealCar);
        if(PatrolTime<0) return;
        VehicleContact(ref x0,ref z0,h,r,loaderAt,180,"policeVan");
        VehicleContact(ref x0,ref z0,h,r,bedAt,180,"towDeck");
    }

    void DrawRecovery(Vector3 floor)
    {
        if(!RecoveryOpen) return;
        Vector3 World(Vector3 loc)=>floor+CitySpot(loc.x,loc.z,loc.y);
        float s=cfg.vehicleScale,t=PatrolTime;
        Vector3 car=World(appealAt);
        Quaternion q=Quaternion.Euler(0,appealYaw,0);
        Vector3 look=car+q*new Vector3(.35f*Sin(clock),-.45f,3);
        Matrix4x4 sad=DrawLiveCar(appealCar,car,appealYaw,-1,710,look,0,-2);
        if(appealTime>3 && t<5.35f)
        {
            float rise=Smooth01(Sat(appealTime-3))*(1-hookDrop);
            bool van=appealCar=="junkVan";
            Vector3 bonnet=new Vector3(0,van?1.22f:.94f,van?1.64f:1.26f);
            ExtraPiece("coinCup",sad.MultiplyPoint3x4(bonnet+Vector3.right*.42f),q,Vector3.one*(s*cfg.cupSize));
            ExtraPiece("fuelPlea",sad.MultiplyPoint3x4(bonnet+new Vector3(-.25f,.9f*rise,-.1f)),q,Vector3.one*(s*rise));
        }
        if(t<0) return;
        Vector3 cab=World(loaderAt),bed=World(bedAt);
        Quaternion back=Quaternion.Euler(0,180,0);
        DrawLiveCar("policeVan",cab,180,1,711,cab+new Vector3(4,4,-8),0,3);
        ExtraPiece("towDeck",bed,back,Vector3.one*s);
        VehicleBox("towDeck",712,bed,back,s);
        float spin=(appealStops[appealIndex].y-bedAt.z)*CityScale*Mathf.Rad2Deg/(.36f*s);
        for(int i=0;i<6;i++)
        {
            float side=i%2==0?-1:1;
            Vector3 hub=new Vector3(side*1.22f,.36f,i<2?-1.71f:i<4?-.79f:1.42f);
            Quaternion wheel=back*Quaternion.Euler(spin,0,0);
            Vector3 axle=new Vector3(side*.84f,.36f,1.3f);
            ExtraPiece(side<0?"w0_sportCar":"w2_sportCar",bed+(back*hub-wheel*axle)*s,wheel,Vector3.one*s);
        }
        if(t>16) return;
        float air=Smooth01(Sat(t/4)),exit=Smooth01(Sat((t-12.15f)/3.85f));
        Vector3 above=World(new Vector3(appealStops[appealIndex].x*(1-hookAcross),0,appealStops[appealIndex].y));
        Vector3 heli=above+new Vector3(0,9*s+11*(1-air+exit),24*(1-air)-36*exit);
        Matrix4x4 pose=DrawLiveCar("policeHeli",heli,180,1,713,heli+new Vector3(-5,3,-7),0,4);
        Piece("heliRotor",pose*Matrix4x4.TRS(HeliHubAt,Quaternion.Euler(0,clock*cfg.airRotor,0),Vector3.one));
        Piece("heliTail",pose*Matrix4x4.TRS(HeliTailAt,Quaternion.Euler(clock*cfg.airRotor*1.7f,0,0),Vector3.one));
        Vector3 line=heli+Vector3.up*.27f*s;
        float roof=meshes[appealCar].bounds.max.y;
        Vector3 magnet=Vector3.Lerp(line-Vector3.up*1.48f*s,car+Vector3.up*roof*s,hookDrop*(1-releaseHook));
        Bar("ashRail",line,magnet+Vector3.up*.69f*s,.045f*s);
        ExtraPiece("liftDisc",magnet,back,Vector3.one*s);
        float pulse=flashes && !mild?.7f+.25f*Sin(clock*7):.55f;
        DrawGlow(heli+Vector3.up*2.2f*s,3,pulse,new Color(.2f,.45f,1));
        DrawGlow(cab+Vector3.up*2.45f*s,3,pulse,new Color(.2f,.45f,1));
        DrawGlow(magnet,2.25f*s,hookDrop*(1-releaseHook),new Color(.25f,.85f,1));
    }
}
