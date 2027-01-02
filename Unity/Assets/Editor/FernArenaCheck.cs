using UnityEngine;
public static partial class FernHolo
{
    public static void ArenaApproach() => Play(() =>
    {
        HubStart();
        float shift=(float)Prop("RowShift");
        Place("City",-58-shift,96,-90,0);
        void View(int index,float x,float y,float z,float tx,float ty,float tz)
        {
            LookFrom(CityAt(x-shift,z,y),CityAt(tx-shift,tz,ty));
            Render("avenue_"+index);
        }
        View(0,-35,3,96,-68,4,96);
        View(1,-60,3,96,-80,6,96);
        View(2,-64,23,96,-64,0,96.5f);
        View(3,-77,4,96,-107,6,96);
        Place("City",-110-shift,96,-90,0);
        View(4,-112,4,96,-127,10,60);
    });

    public static void ArenaCheck() => Play(() =>
    {
        foreach (string model in new[]{"scrapChopper","fireTender","fanPennant","fanPlacard","jetWater","raceBowlFar"})
            Expect(((System.Collections.IDictionary)Get("meshes")).Contains(model),"Loaded "+model);
        foreach (string clip in new[]{"raceChant","raceGo","raceInside","raceLastLap","racePodium"})
            Expect(((System.Collections.IDictionary)Get("clips")).Contains(clip),"Loaded "+clip);
        Put(Get("cfg"),"hopeSeeds",5f);
        foreach (int world in new[]{1,17,321,8001,42})
        {
            Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld",world);
            Set("seedMask",0);
            for (int i=0;i<5;i++)
            {
                Vector3 point=(Vector3)Call("SeedPoint",i);
                Set("x",point.x); Set("y",point.y-.4f); Set("z",point.z);
                Expect((bool)Call("SeedClear",point) && (bool)Call("UseGarden"),"Seed "+i+" world "+world);
            }
            Expect((int)Get("seedMask")==31,"All seeds collected "+world);
        }
        Set("seedMask",0);
        Vector3 seed = (Vector3)Call("SeedPoint",0);
        Set("x",seed.x); Set("y",seed.y-.4f); Set("z",seed.z);
        Expect((bool)Call("UseGarden") && !(bool)Call("UseGarden"),"Pick seed only once");
        Call("ChapterJump",23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && (bool)Get("barrierBroken") && (bool)Prop("InYard") &&
            Mathf.Abs(((Vector2)Prop("BikeInCity")).y-14)<.5f, "Car City shortcut beyond gate");
        object tune=Get("cfg");
        foreach (var (hold,field) in new[]{(8,"Ride"),(1,"Sit"),(5,"Idle"),(2,"Left"),(3,"Right"),(4,"Push"),(6,"Brake"),(7,"Air")})
        {
            Set("rideHold",hold);
            var pair=(System.Runtime.CompilerServices.ITuple)Call("SelectedSeatTools");
            Expect((string)Of(pair[0],"key")=="solstice.cfg.high"+field && (string)Of(pair[1],"key")=="solstice.cfg.mate"+field,"Seat sliders "+field);
            float old=(float)Of(tune,"high"+field);
            Put(tune,"high"+field,.1f);
            Put(tune,"mate"+field,-.06f);
            Call("TickRiderPose",2f);
            float offset=hold==4 ? .04f : 0;
            Expect(Mathf.Abs((float)Get("riderHeight")-.1f-offset)<.001f && Mathf.Abs((float)Get("friendHeight")+.06f)<.001f,"Separate seat heights "+field);
            Put(tune,"high"+field,old);
            Put(tune,"mate"+field,0f);
        }
        Set("rideHold",0);
        Call("CalmRiders");
        Vector3 planet=(Vector3)Prop("BiomeCenter");
        Vector3 oldPort=(Vector3)Get("portAt");
        Set("portAt",oldPort+Vector3.right*50);
        Expect((Vector3)Prop("BiomeCenter")==planet,"Planet independent of camera framing");
        Set("portAt",oldPort);
        Put(tune,"biomeFixedX",12f);
        Put(tune,"biomeFixedY",650f);
        Put(tune,"biomeFixedZ",-410f);
        Vector3 safe=(Vector3)Prop("BiomeCenter");
        float radius=(float)Prop("BiomeRadius");
        Expect(Vector3.Distance(safe,new Vector3(12,650,-410))>=220+radius,"Planet clears robot flight path");
        Expect(Vector3.Distance(safe+Vector3.up*radius,oldPort+(Vector3)Prop("LandShift")+new Vector3(-7,0,9))<.001f,"Crash site on moved planet");
        Put(tune,"biomeFixedX",3f);
        Put(tune,"biomeFixedY",545f);
        Put(tune,"biomeFixedZ",-551f);
        Put(tune,"raceCars",5f);
        for (int mask=0;mask<4;mask++)
        {
            Put(tune,"yardLook",(float)(mask&1));
            Put(tune,"localRain",(float)(mask>>1));
            Set("barrierBroken",false);
            Call("MixYardWeather",20f);
            Expect(((float)Get("yardSoak")>.9f)==((mask&1)!=0),"Yard weather "+mask);
            Set("barrierBroken",true);
            Call("MixYardWeather",20f);
            Expect((bool)Prop("LocalShower")==((mask&2)!=0),"City rain "+mask);
        }
        string[] pages = (string[])typeof(Fernlicht).GetField("ToolPages",Any).GetValue(null);
        foreach (string page in new[]{"City View","Return","Biome","Arena","Palace"})
            Expect(System.Array.IndexOf(pages,page)>=0,"Controller page "+page);
        float entryZ = Bike3.z;
        Ride(1,0,1);
        Expect(Bike3.z > entryZ+.2f, "Can drive after city shortcut");
        HubStart();
        float center = (float)Prop("BowlX");
        bool Asphalt(float x,float z) => (bool)Call("CityAsphalt",new Vector2(x,z));
        Expect(Asphalt(-68,96) && Asphalt(35,96) && Asphalt(-22,140) && Asphalt(22,140)
            && Asphalt(22,85) && Asphalt(0,75),"All hub road arms");
        Expect(!Asphalt(-68,100.4f) && !Asphalt(13.75f,82) && !Asphalt(34,65),"Curbs, bays and service courts excluded");
        void Step(float dt) => Call("TickRace",dt);
        void At(float a,float c) => Place("City",a>44 ? center+a : (float)Call("TrackX",a),96+c,0,0);
        string Phase() => Get("raceState").ToString();
        foreach(float yaw in new[]{-97f,-83f})
        {
            Place("City",center+54,96,yaw,11);
            Set("bikeJumps",true);
            Set("jump",true);
            Ride(1,0,1.45f);
            Expect(((Vector2)Prop("BikeInCity")).x<center+44 && Phase()=="Grid","Angled jump "+yaw);
            Call("CalmPlanet");
        }
        Place("City",center+54,96,-90,11);
        Set("bikeJumps",true);
        Set("jump",true);
        Ride(1,0,1.45f);
        Expect(((Vector2)Prop("BikeInCity")).x < center+44 && Phase()=="Grid","Jump across gate under power");
        Call("CalmPlanet");
        Set("bikeJumps",false);
        At(50,0);
        Step(.1f);
        Vector3 solid=(Vector3)Call("CityFree",(Vector3)Call("CitySpot",center+45,96f,0f));
        Expect(solid.x > ((Vector3)Call("CitySpot",center+46,96f,0f)).x,"Physical gate");
        Expect(Phase()=="Locked","Gate locked without a jump");
        Place("City",center+51,96,-90,10);
        bool bounced=false;
        Ride(0,0,.8f,()=>bounced |= (float)Get("bikeSpeed")<0);
        Expect(bounced && ((Vector2)Prop("BikeInCity")).x>center+46,"Ground impact rebounds");
        At(50,0);
        Set("bikeJumps",true);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up);
        Vector3 launch=Bike3;
        Ride(0,0,.05f);
        Expect(Mathf.Abs(Bike3.x-launch.x)<1,"Airborne bike stays at the arena gate");
        Step(.1f);
        Set("bikeAir",false);
        Step(1);
        Expect(Phase()=="Locked","A jump outside the gate does not unlock the arena");
        At(46,0);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up*2);
        Step(.02f);
        At(43,0);
        Set("bikeAir",false);
        Step(.02f);
        Expect(Phase()=="Grid","Cleared the fixed barrier");
        Vector3 inside=(Vector3)Call("CityFree",(Vector3)Call("CitySpot",center+46,96f,0f));
        Expect(inside.x < ((Vector3)Call("CitySpot",center+46,96f,0f)).x,"Barrier stays down");
        At(32,0);
        Step(1);
        Expect(Phase()=="Grid","Grid waits");
        At(25.5f,0);
        for(int i=0;i<50;i++)Step(.01f);
        Expect(Phase()=="Countdown","Box starts countdown");
        Vector3 start = Bike3;
        Ride(1,1,1);
        Expect((Bike3-start).magnitude<.01f,"No false start");
        Render("arena_grid",true);
        for(int i=0;i<300;i++)Step(.01f);
        Expect(Phase()=="Racing","Pistol starts race");
        Render("arena_race");
        Expect((int)Get("raceCount")==5,"Full starting field");
        for (int i=0;i<5;i++)
        {
            string key = "rivalPace"+(i+1);
            Put(tune,key,10f+i);
            Expect((float)Call("RivalPace",i)==10+i && (float)Call("RivalPace",(i+1)%5)==14,"Independent rival speed "+i);
            Put(tune,key,0f);
        }
        Set("bikeClean",.75f);
        for(int i=0;i<=721;i++)
        {
            Vector2 point = (Vector2)Call("TrackPoint",(float)i,26f);
            Place("City",point.x,point.y,0,0);
            Vector2 local = (Vector2)Call("TrackLocal",point);
            if (i%90==0) Expect(Mathf.Abs(local.magnitude-26)<.001f,"Track coordinates "+i);
            Step(.04f);
        }
        Expect(Phase()=="Won" && (float)Get("bikeClean")<.2f,"Muddy racing line wins");
        Expect((bool)Get("saidInside") && (bool)Get("saidLast"),"Race commentary cues");
        Call("TickAwards",2f);
        Render("vip_award");
        Call("TickAwards",5f);
        Render("vip_wash");
        Call("TickAwards",5f);
        Expect((bool)Get("champion") && (float)Get("bikeClean")==1,"Champion clean");
        bool launched=false;
        Ride(1,0,5f,()=>
        {
            float approach=((Vector2)Prop("BikeInCity")).x-center;
            if (!launched && approach>=38)
            {
                Set("jump",true);
                launched=true;
            }
        });
        Expect(launched && ((Vector2)Prop("BikeInCity")).x>center+55,"Return to city from podium");
        Place("City",0,166,0,0);
        Set("champion",false);
        Call("TickPalaceGate",.1f);
        Expect(!(bool)Prop("PalaceScene"),"No entry without win");
        Set("champion",true);
        Call("TickPalaceGate",.1f);
        Expect((bool)Prop("PalaceScene"),"Champion invited");
        Ride(0,0,1.9f);
        Render("vip_wheel");
        Ride(0,0,3);
        Expect((bool)Prop("Tossed") && !(bool)Get("leftBehind"),"Waiting after impact");
        Ride(0,0,8);
        Expect((bool)Prop("Broadcasting"),"Return flight on screens");
        Render("return_flight");
        Expect((bool)Get("showingHaul"),"Switch live camera from arena to helicopter");
        Vector3 screen=CityAt(-10,108,5.1f);
        for (int face=0;face<4;face++)
        {
            LookFrom(screen+Quaternion.Euler(0,90*face,0)*Vector3.back*9,screen);
            Render("broadcast_"+face);
        }
        NoLook();
        Ride(0,0,(float)Prop("HaulDuration")+4);
        Ride(0,0,1.2f);
        Render("return_welcome");
        Ride(0,0,24);
        Expect((bool)Get("backInYard") && !(bool)Prop("Broadcasting"),"Return to yard");
        Expect((bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat"),"On foot");
        Render("vip_shoot",true);
        Vector3 hero = (Vector3)Prop("HeroPoint");
        Set("moveZ",-1f);
        Sim(1);
        Set("moveZ",0f);
        Expect(Vector3.Distance(hero,(Vector3)Prop("HeroPoint"))>.15f,"Walk after departure");
        Expect((int)Get("seedMask")==1,"Seed carried to scrapyard");
        Vector3 planter = (Vector3)Call("Planter",0);
        Set("x",planter.x); Set("z",planter.z);
        Expect((bool)Call("UseGarden"),"Plant seed");
        Call("TickGarden",12f);
        Vector3 lamp = (Vector3)Prop("GardenLamp");
        Set("x",lamp.x); Set("z",lamp.z); Set("use",true);
        Call("TickGardenLamp",.02f);
        Expect((float)Get("savedGlow")>0,"Manual save lamp");
        Set("leftBehind",false);
        Call("LoadPlanet",true);
        Call("RestoreMoment");
        Expect((bool)Get("backInYard") && (int)Get("plantedMask")==1 && ((float[])Get("plantAge"))[0]>=12,"Growth restored");
        Expect((bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat") && (bool)Prop("InYard"),"Restore on foot");
        Set("moveX",1f);
        hero = (Vector3)Prop("HeroPoint");
        Sim(.65f);
        Expect(Vector3.Distance(hero,(Vector3)Prop("HeroPoint"))>.15f,"Walk after reload");
        Set("moveX",0f);
        Call("ReplayFinale",false);
        Call("TickAwards",1f);
        Set("use",true);
        Call("TickAwards",.1f);
        Expect((float)Get("raceCeremony")>=0,"Skip award separately");
        Set("use",true);
        Call("TickAwards",.6f);
        Expect(!(bool)Prop("PalaceScene"),"Skip wash");
        Call("ReplayFinale",true);
        Expect((bool)Prop("PalaceScene"),"Replay pickup");
        Call("ChapterJump",23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && !(bool)Get("champion") && !(bool)Get("bikeWashed") && !(bool)Get("bikeJumps"),"Car City shortcut resets later progress");
        Call("CalmPlanet");
        Set("bikeJumps",true);
        At(50,0);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up);
        Step(.1f);
        At(25.5f,0);
        for(int i=0;i<6000 && Phase()!="Lost";i++)Step(.02f);
        Expect(Phase()=="Lost","Rivals finish");
        Step(4);
        Step(.5f);
        Expect(Phase()=="Countdown","Retry from box");
        Put(tune,"racePace",21f);
        Put(tune,"raceScale",2f);
        for(int i=0;i<6000 && Phase()!="Lost";i++)Step(.02f);
        Expect(Phase()=="Lost","Rivals finish at maximum pace");
        Set("liteGraphics",true);
        Call("ApplyQuality");
        Place("City",center+54,96,-90,0);
        LookFrom(CityAt(center+54,96,6),CityAt(center,96,4));
        Render("arena_lite");
        Place("City",center+104,96,-90,0);
        LookFrom(CityAt(center+104,96,22),CityAt(center,96,4));
        Render("arena_far");
        NoLook();
    });
}
