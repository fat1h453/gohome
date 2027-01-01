using System;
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
        Call("ChapterJump",23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && (bool)Get("barrierBroken") && (bool)Prop("InYard") &&
            Mathf.Abs(((Vector2)Prop("BikeInCity")).y-14)<.5f, "Car City shortcut beyond gate");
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
        void At(float a,float c) => Place("City",center+a,96+c,0,0);
        string Phase() => Get("raceState").ToString();
        At(50,0);
        Step(.1f);
        // Die Barriere hebt sich nie: am Boden wird abgebremst und zurückgeworfen
        Place("City", center+46.4f, 96, -90, 9);
        Step(.02f);
        Expect((float)Get("hurdleKick")>0 && (float)Get("bikeSpeed")==0,"Barrier throws the bike back");
        Expect((float)((Vector2)Prop("BikeInCity")).x >= center+46.8f,"Bike stays outside");
        for(int i=0;i<100;i++)Step(.02f);
        Expect((float)Get("hurdleKick")==0 && Phase()=="Locked","No sticking, still locked");
        // Aus normalem Anlauf mit echter Fahrphysik darüber
        Set("bikeJumps",true);
        foreach (float pace in new[] { 5f, 11f })
        {
            Set("raceState", Enum.Parse(typeof(Fernlicht).GetNestedType("Heat", Any), "Locked"));
            Call("ResetHurdle");
            Place("City", center+56, 96, -90, pace);
            Ride(1,0,.1f);
            Render("barrier_"+pace,true);
            bool leapt=false;
            float highest=0;
            for(int i=0;i<150 && Phase()=="Locked";i++)
            {
                if(!leapt && (float)((Vector2)Prop("BikeInCity")).x < center+46+(float)Get("bikeSpeed")*.22f+.9f) { Set("jump",true); leapt=true; }
                Ride(1,0,.02f);
                highest=Mathf.Max(highest,Bike3.y);
                if(Mathf.Abs((float)((Vector2)Prop("BikeInCity")).x-center-46)<.4f && Bike3.y>.9f) Render("barrier_air_"+pace,true);
            }
            Expect(Phase()=="Grid" && (float)Get("hurdleKick")==0, $"Clean jump at {pace} m/s, height {highest:0.0} m");
        }
        At(32,0);
        Step(1);
        Expect(Phase()=="Grid","Grid waits");
        At(25.5f,-3);
        for(int i=0;i<50;i++)Step(.01f);
        Expect(Phase()=="Countdown","Box starts countdown");
        Vector3 start = Bike3;
        Ride(1,1,1);
        Expect((Bike3-start).magnitude<.01f,"No false start");
        Render("arena_grid",true);
        for(int i=0;i<300;i++)Step(.01f);
        Expect(Phase()=="Racing","Pistol starts race");
        Set("bikeClean",.75f);
        for(int i=0;i<=721;i++)
        {
            float angle = i*Mathf.Deg2Rad;
            At(26*Mathf.Cos(angle),26*Mathf.Sin(angle));
            Step(.03f);
        }
        Expect(Phase()=="Won" && (float)Get("bikeClean")<.2f,"Muddy racing line wins");
        Call("TickAwards",2f);
        Render("vip_award");
        Call("TickAwards",5f);
        Render("vip_wash");
        Call("TickAwards",5f);
        Expect((bool)Get("champion") && (float)Get("bikeClean")==1,"Champion clean");
        Place("City",0,166,0,0);
        Set("champion",false);
        Call("TickPalaceGate",.1f);
        Expect(!(bool)Prop("PalaceScene"),"No entry without win");
        Set("champion",true);
        Call("TickPalaceGate",.1f);
        Expect((bool)Prop("PalaceScene"),"Champion invited");
        Ride(0,0,1.9f);
        Render("vip_wheel");
        Ride(0,0,6);
        Expect((bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat"),"On foot");
        Render("vip_shoot",true);
        Vector3 hero = (Vector3)Prop("HeroPoint");
        Set("moveZ",-1f);
        Sim(1);
        Set("moveZ",0f);
        Expect(Vector3.Distance(hero,(Vector3)Prop("HeroPoint"))>.15f,"Walk after departure");
        Vector3 lamp = (Vector3)Prop("CarFloor") + (Vector3)Call("CitySpot",-6f,166.5f,0f);
        Set("x",lamp.x); Set("z",lamp.z); Set("use",true);
        Call("TickShoot",.02f);
        Expect((float)Get("savedGlow")>0,"Manual save lamp");
        Set("leftBehind",false);
        Call("LoadPlanet",true);
        Call("RestoreMoment");
        Expect((bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat") && (bool)Prop("InYard"),"Restore on foot");
        Set("moveX",1f);
        hero = (Vector3)Prop("HeroPoint");
        Sim(.65f);
        Expect(Vector3.Distance(hero,(Vector3)Prop("HeroPoint"))>.15f,"Walk after reload");
        Set("moveX",0f);
        Call("ChapterJump",23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && !(bool)Get("champion") && !(bool)Get("bikeWashed") && !(bool)Get("bikeJumps"),"Car City shortcut resets later progress");
        Call("CalmPlanet");
        Set("bikeJumps",true);
        At(50,0);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up);
        Step(.1f);
        At(25.5f,-3);
        for(int i=0;i<6000 && Phase()!="Lost";i++)Step(.02f);
        Expect(Phase()=="Lost","Rivals finish");
        // Das Feld fährt zu Ende und rollt auf seine Startplätze, so lange wartet die Ampel
        float waited=0;
        for(;waited<24 && Phase()!="Countdown";waited+=.1f){At(25.5f,-3);Step(.1f);}
        Expect(Phase()=="Countdown" && waited<23.5f,$"Retry from box after {waited:0} s");
    });
}
