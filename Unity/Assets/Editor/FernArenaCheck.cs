using UnityEngine;
public static partial class FernHolo
{
    public static void ArenaCheck() => Play(() =>
    {
        HubStart();
        float center = (float)Prop("BowlX");
        void Step(float dt) => Call("TickRace",dt);
        void At(float a,float c) => Place("City",center+a,96+c,0,0);
        string Phase() => Get("raceState").ToString();
        At(50,0);
        Step(.1f);
        Expect(Phase()=="Locked","Gate locked without a jump");
        Set("bikeJumps",true);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up);
        Step(.1f);
        Set("bikeAir",false);
        Step(1);
        Expect((float)Get("raceGate")==1,"Jump opens gate");
        At(32,0);
        Step(1);
        Expect(Phase()=="Grid","Grid waits");
        At(25.5f,-3);
        for(int i=0;i<50;i++)Step(.01f);
        Expect(Phase()=="Countdown","Box starts countdown");
        Vector3 start = Bike3;
        Ride(1,1,1);
        Expect((Bike3-start).magnitude<.01f,"No false start");
        Render("arena_grid");
        for(int i=0;i<300;i++)Step(.01f);
        Expect(Phase()=="Racing","Pistol starts race");
        Set("bikeClean",.75f);
        for(int i=0;i<=721;i++)
        {
            float angle = i*Mathf.Deg2Rad;
            At(26*Mathf.Cos(angle),26*Mathf.Sin(angle));
            Step(.04f);
        }
        Expect(Phase()=="Won" && (float)Get("bikeClean")<.2f,"Muddy racing line wins");
        // COURT_CHECK
        Call("CalmPlanet");
        Set("bikeJumps",true);
        At(50,0);
        Set("bikeAir",true);
        Set("bikeAt",Bike3+Vector3.up);
        Step(.1f);
        At(25.5f,-3);
        for(int i=0;i<6000 && Phase()!="Lost";i++)Step(.02f);
        Expect(Phase()=="Lost","Rivals finish");
        Step(4);
        Step(.5f);
        Expect(Phase()=="Countdown","Retry from box");
    });
}
