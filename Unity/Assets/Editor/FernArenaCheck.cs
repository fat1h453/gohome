using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Arena: Lage, Einfahrt, Start, Ehrung und Speichern. FernHolo.ArenaCheck ohne -quit, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    static float Gate => (float)Prop("GateA");

    static object Course => Prop("Circuit");

    static string Phase => Get("raceState").ToString();

    /// <summary>Stelle auf der Strecke im Stadtmaß, Weg und Querablage in Metern.</summary>
    static Vector2 OnTrack(float way, float off) => (Vector2)Ask(Course, "Spot", way, off) / (float)Prop("CityScale");

    static float TrackTurn(float way) => (float)Ask(Course, "Heading", way) * Mathf.Rad2Deg;

    static void PlaceOnTrack(float way, float off, float speed = 0)
    {
        Vector2 at = OnTrack(way, off);
        Place("City", at.x, at.y, TrackTurn(way), speed);
    }

    static void PlaceInBox()
    {
        var box = (Vector2)Prop("BoxPlace");
        PlaceOnTrack(box.x, box.y);
    }

    static void StateOfRace(string name) => Set("raceState", Enum.Parse(typeof(Fernlicht).GetNestedType("Heat", Any), name));

    /// <summary>Blick auf einen Punkt der Strecke, aus der Höhe oder aus Augenhöhe.</summary>
    static void ViewTrack(string name, float way, float off, float high, float toWay, float toOff, float toHigh)
    {
        Vector2 eye = OnTrack(way, off),
            to = OnTrack(toWay, toOff);
        LookFrom(CityAt(eye.x, eye.y, high), CityAt(to.x, to.y, toHigh));
        ((Camera)Get("viewCamera")).farClipPlane = (float)Prop("FarPlane");
        Render(name);
        NoLook();
    }

    public static void YardAndReturnCheck() => Play(() =>
    {
        Call("ChapterJump", 17);
        Sim(3);
        Flush();
        float Knee(int side) => (float)Of(((Array)Get("feet")).GetValue(side), "shin");
        float left = Knee(0), right = Knee(1);
        SetJump();
        for (int i = 0; i < 10; i++)
        {
            Sim(.02f);
            Flush();
        }
        Expect((bool)Prop("InYard") && !(bool)Get("grounded"), "Standing jump on the scrapyard");
        Expect(Mathf.Abs(left - Knee(0)) > .1f && Mathf.Abs(right - Knee(1)) > .1f, "Both knees bend in flight");
        Call("ChapterJump", 23);
        Sim(.3f);
        Set("bikeJumps", true);
        StateOfRace("Grid");
        PlaceInBox();
        ToGreen();
        PlaceOnTrack(80, 0, 15);
        Call("BeginReturn");
        float span = (float)Get("returnSpan");
        Call("TickRace", span * .48f);
        Render("magnetic_return");
        Expect(Bike3.y > 1, "Bike airborne during return");
        Call("TickRace", span * .53f);
        Expect(Phase == "Countdown", "Automatic restart");
        Set("champion", true);
        StateOfRace("Grid");
        Place("City", Gate - 3, 96, 90, 11);
        SetJump();
        Ride(1, 0, .7f);
        Expect(((Vector2)Prop("BikeInCity")).x > Gate + 1, "Return to town");
        Vector3 target = V("CarFloor") + Bike3;
        foreach (string model in new[] { "ladyBelle", "kidBug", "sportCar" })
        {
            object[] args = { model, target + Vector3.right * 4, 0f, Vector3.zero, 0f, 421 };
            typeof(Fernlicht).GetMethod("Cheer", Any).Invoke(game, args);
            Expect(Vector3.Distance((Vector3)args[3], target + Vector3.up) < .01f, model + " watches Spike");
        }
    });

    public static void CityWestCheck() => Play(() =>
    {
        HubStart();
        Set("daylight", 1f);
        int index = 0;
        foreach (var (x, z) in new[] { (0, 14), (0, 43), (0, 96), (-40, 96), (-65, 96), (0, 150), (22, 185) })
        {
            Place("City", x, z, -90, 0);
            Sim(.12f);
            foreach (int side in new[] { 0, 35, -35 })
            {
                LookFrom(CityAt(x + 4, z, 2.8f), CityAt(x - 60, z + side, 1));
                Render("west_" + index++);
            }
        }
        NoLook();
    });

    public static void ArenaApproach() => Play(() =>
    {
        HubStart();
        float shift=(float)Prop("RowShift");
        Place("City",-58-shift,96,-90,0);
        void View(int index,float x,float y,float z,float tx,float ty,float tz)
        {
            LookFrom(CityAt(x-shift,z,y),CityAt(tx-shift,tz,ty));
            ((Camera)Get("viewCamera")).farClipPlane = (float)Prop("FarPlane");
            Render("avenue_"+index);
        }
        View(0,-35,3,96,-68,4,96);
        View(1,-60,3,96,-80,6,96);
        View(2,-64,23,96,-64,0,96.5f);
        View(3,-77,4,96,-107,6,96);
        Place("City",-110-shift,96,-90,0);
        StateOfRace("Grid");
        View(4,-112,4,96,-170,5,96);
        ArenaViews();
    });

    /// <summary>Rundblick: von oben, aus den Kurven und von den Tribünen.</summary>
    static void ArenaViews()
    {
        float length = (float)Of(Course, "length");
        LookFrom(CityAt(Gate - 60, 40, 190), CityAt(Gate - 250, 215, 0));
        ((Camera)Get("viewCamera")).farClipPlane = (float)Prop("FarPlane");
        Render("arena_above");
        LookFrom(CityAt(Gate - 20, 60, 26), CityAt(Gate - 110, 110, 0));
        Render("arena_entrance");
        NoLook();
        for (int i = 0; i < 10; i++)
        {
            float way = length * i / 10 + 20;
            ViewTrack("arena_lap" + i, way, 2, 2.6f, way + 30, 0, 2);
        }
        ViewTrack("arena_guests", 40, -4, 2.5f, 48, -30, 6);
        // Die Einfahrt bei schmalster und breitester Strecke, dort treffen sich Gasse und Bande
        foreach (float wide in new[] { 13f, 20f })
        {
            Put(Get("cfg"), "arenaWide", wide);
            LookFrom(CityAt(Gate - 52, 96, 9), CityAt(Gate - 92, 94, 0));
            Render("arena_wide" + wide);
            NoLook();
        }
        Put(Get("cfg"), "arenaWide", 16f);
    }

    /// <summary>Kein Teil der Arena reicht in die Stadt oder in den Luftraum, auch nicht bei größtem Maßstab.</summary>
    static void ArenaPlaces()
    {
        object cfg = Get("cfg"), plan = Prop("Plan");
        var stands = ((System.Collections.IEnumerable)Of(plan, "stands")).Cast<object>().ToList();
        foreach (float wide in new[] { 44f, 56f })
            foreach (float scale in new[] { .9f, 1, 1.25f })
            {
                Put(cfg, "cityWide", wide);
                Put(cfg, "arenaSize", scale);
                float east = float.MinValue;
                foreach (object stand in stands)
                    for (float way = (float)Of(stand, "from"); way <= (float)Of(stand, "to"); way += 2)
                    {
                        var find = new object[] { way, (float)Of(stand, "side") * ((float)Of(plan, "front") + (int)Of(stand, "rows") * (float)Of(plan, "deep") + 2), null };
                        east = Mathf.Max(east, ((Vector2)Call("ArenaCity", (Vector2)Ask(plan, "Spot", find))).x);
                    }
                float rows = -82 - (float)Prop("RowShift"), air = float.MaxValue;
                foreach (float route in new[] { 0f, 1f })
                {
                    Put(cfg, "airRoute", route);
                    for (int kind = 0; kind < 3; kind++)
                        for (float way = 0; way < (float)Call("AirLength", kind); way += 3)
                        {
                            object spot = Call("AirSpot", kind, way);
                            air = Mathf.Min(air, ((Vector3)spot.GetType().GetField("Item1").GetValue(spot)).x - 10);
                        }
                }
                Put(cfg, "airRoute", 0f);
                Expect(east < Gate && Gate < rows - 8, $"05 Abstand zur Häuserzeile bei Breite {wide}, Maßstab {scale}: Tribüne bis {east:0.0}, Häuser ab {rows:0.0}");
                Expect(air > Gate, $"05 Luftverkehr bleibt über der Stadt ({air:0.0} gegen {Gate:0.0})");
                Expect((float)Prop("ArenaSize") * 5 >= 4.4f, "05 Einfahrt breit genug");
            }
        Put(cfg, "cityWide", 44f);
        Put(cfg, "arenaSize", 1f);
    }

    /// <summary>Alle Felder zu 1 m, die das Motorrad in der Arena erreicht: nur Strecke und Einfahrt.</summary>
    static void ArenaWalls()
    {
        foreach (float wide in new[] { 13f, 16f, 20f })
        {
            Put(Get("cfg"), "arenaWide", wide);
            Vector2 start = OnTrack(40, 0);
            var seen = new HashSet<(int, int)> { (Mathf.RoundToInt(start.x), Mathf.RoundToInt(start.y)) };
            var open = new Queue<(int, int)>(seen);
            int outside = 0;
            float way = 0;
            while (open.Count > 0)
            {
                var (a, c) = open.Dequeue();
                var find = new object[] { new Vector2(a, c), way };
                float off = (float)Ask(Course, "Project", find);
                way = (float)find[1];
                outside += Mathf.Abs(off) > wide / 2 && !(a > Gate - 97 && Mathf.Abs(c - 96) <= 5) ? 1 : 0;
                foreach (var next in new[] { (a + 1, c), (a - 1, c), (a, c + 1), (a, c - 1) })
                    if (next.Item1 < Gate - 1 && !seen.Contains(next) && FreeSpot(next.Item1, next.Item2))
                    {
                        seen.Add(next);
                        open.Enqueue(next);
                    }
            }
            float area = (float)Of(Course, "length") * (wide - .84f);
            Expect(outside == 0 && seen.Count > .95f * area && seen.Count < area + 900, $"05 Banden dicht bei {wide} m Breite: {seen.Count} Felder frei, Strecke {area:0} m²");
        }
        Put(Get("cfg"), "arenaWide", 16f);
    }

    /// <summary>Von der Allee über die Barriere bis in die Startbox, gefahren wie ein Spieler.</summary>
    static void DriveIn(float lane)
    {
        Set("bikeJumps", true);
        StateOfRace("Locked");
        Call("ResetHurdle");
        Set("fieldReady", false);
        Place("City", Gate + 34, 96 + lane, -90, 0);
        var box = (Vector2)Prop("BoxPlace");
        Vector2 goal = OnTrack(box.x, box.y);
        float slowest = 99, turned = 0, back = 0, last = Bike3.x, seconds = 0;
        bool leapt = false;
        for (; seconds < 40 && Phase != "Countdown"; seconds += 1f / 90)
        {
            var me = (Vector2)Prop("BikeInCity");
            float speed = (float)Get("bikeSpeed"),
                left = me.x - goal.x,
                want = Mathf.Min(11, Mathf.Sqrt(7 * Mathf.Max(0, left - .6f))),
                aim = Mathf.Atan2(-Mathf.Max(8, speed), goal.y - me.y) * Mathf.Rad2Deg,
                wrong = Mathf.DeltaAngle((float)Get("bikeTurn"), aim);
            if (!leapt && me.x < Gate + speed * .22f + .9f)
                (leapt, _) = (true, SetJump());
            Ride(speed < want - .2f ? 1 : speed > want + .5f ? -1 : 0, Mathf.Clamp(wrong / 20, -1, 1), 1f / 90);
            slowest = Mathf.Min(slowest, (float)Get("bikeSpeed"));
            turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle((float)Get("bikeTurn"), -90)));
            back = Mathf.Max(back, Bike3.x - last);
            last = Mathf.Min(last, Bike3.x);
        }
        int bumps = Field().Sum(r => (int)Of(r, "bumps"));
        Expect(Phase == "Countdown" && slowest >= 0 && back < .01f && turned < 25 && bumps == 0,
            $"05 Eingang bis Startbox nur vorwärts (Spur {lane}): {seconds:0.0} s, rückwärts {back:0.000} m, größte Abweichung {turned:0}°, Tempo nie unter {slowest:0.0}, Rempler {bumps}, {Phase}");
    }

    static bool SetJump()
    {
        Set("jump", true);
        return true;
    }

    public static void ArenaCheck() => Play(() =>
    {
        object cfg = Get("cfg");
        Call("ChapterJump",23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && (bool)Get("barrierBroken") && (bool)Prop("InYard") &&
            Mathf.Abs(((Vector2)Prop("BikeInCity")).y-14)<.5f, "Car City shortcut beyond gate");
        float entryZ = Bike3.z;
        Ride(1,0,1);
        Expect(Bike3.z > entryZ+.2f, "Can drive after city shortcut");
        HubStart();
        float gate = Gate;
        bool Asphalt(float x,float z) => (bool)Call("CityAsphalt",new Vector2(x,z));
        Expect(Asphalt(-68,96) && Asphalt(35,96) && Asphalt(-22,140) && Asphalt(22,140)
            && Asphalt(22,85) && Asphalt(0,75) && Asphalt(gate-150,120),"All hub road arms and the arena");
        Expect(!Asphalt(-68,100.4f) && !Asphalt(13.75f,82) && !Asphalt(34,65),"Curbs, bays and service courts excluded");
        ArenaPlaces();
        var page = ((Array)Call("Tools")).Cast<object>().Where(t => (string)Of(t, "page") == "Arena").Select(t => (string)Of(t, "key")).ToList();
        Expect(new[] { "arenaSize", "arenaWide", "raceRounds", "arenaGuests", "sightArena" }.All(w => page.Any(key => key.EndsWith("cfg." + w))), "05 Alle Regler auf der Seite Arena");
        void Step(float dt) => Call("TickRace",dt);
        void At(float a,float c) => Place("City",gate+a,96+c,-90,0);
        At(4,0);
        Step(.1f);
        // Die Barriere hebt sich nie: am Boden wird abgebremst und zurückgeworfen
        Place("City", gate+.4f, 96, -90, 9);
        Step(.02f);
        Expect((float)Get("hurdleKick")>0 && (float)Get("bikeSpeed")==0,"Barrier throws the bike back");
        Expect(((Vector2)Prop("BikeInCity")).x >= gate+.8f,"Bike stays outside");
        for(int i=0;i<100;i++)Step(.02f);
        Expect((float)Get("hurdleKick")==0 && Phase=="Locked","No sticking, still locked");
        // Aus normalem Anlauf mit echter Fahrphysik darüber
        Set("bikeJumps",true);
        foreach (float pace in new[] { 5f, 11f })
        {
            StateOfRace("Locked");
            Call("ResetHurdle");
            Place("City", gate+10, 96, -90, pace);
            Ride(1,0,.1f);
            Render("barrier_"+pace,true);
            bool leapt=false;
            float highest=0;
            for(int i=0;i<150 && Phase=="Locked";i++)
            {
                if(!leapt && ((Vector2)Prop("BikeInCity")).x < gate+(float)Get("bikeSpeed")*.22f+.9f) { Set("jump",true); leapt=true; }
                Ride(1,0,.02f);
                highest=Mathf.Max(highest,Bike3.y);
                if(Mathf.Abs(((Vector2)Prop("BikeInCity")).x-gate)<.4f && Bike3.y>.9f) Render("barrier_air_"+pace,true);
            }
            Expect(Phase=="Grid" && (float)Get("hurdleKick")==0, $"Clean jump at {pace} m/s, height {highest:0.0} m");
        }
        ArenaWalls();
        Put(cfg, "errandArena", 0f); // kein Wagen auf der Zufahrt
        Call("ResetErrands");
        foreach (float wide in new[] { 13f, 16f })
        {
            Put(cfg, "arenaWide", wide);
            foreach (float lane in new[] { 0f, 3.5f, -3.5f })
                DriveIn(lane);
        }
        Put(cfg, "errandArena", 1f);
        StateOfRace("Grid");
        Set("fieldReady",false);
        PlaceOnTrack(40,0);
        Step(1);
        Expect(Phase=="Grid","Grid waits");
        PlaceInBox();
        for(int i=0;i<50;i++)Step(.01f);
        Expect(Phase=="Countdown","Box starts countdown");
        Vector3 start = Bike3;
        Ride(1,1,1);
        Expect((Bike3-start).magnitude<.01f,"No false start");
        Render("arena_grid",true);
        for(int i=0;i<300;i++)Step(.01f);
        Expect(Phase=="Racing","Pistol starts race");
        Set("bikeClean",.75f);
        float length = (float)Of(Course,"length"), half = (float)Prop("CourseHalf");
        for(float way=-5;way<=2*length+4 && Phase=="Racing";way+=2)
        {
            PlaceOnTrack(way,(float)Ask(Course,"Line",way)*.2f+Mathf.Sign((float)Ask(Course,"Bend",way))*.55f*half);
            Step(.03f);
        }
        Expect(Phase=="Won" && (float)Get("bikeClean")<.2f,$"Muddy racing line wins ({Phase}, {(float)Get("bikeClean"):0.00})");
        Call("TickAwards",2f);
        Render("vip_award");
        Call("TickAwards",5f);
        Render("vip_wash");
        Call("TickAwards",12f);
        Expect((bool)Get("champion") && (float)Get("bikeClean")==1,"Champion clean");
        Expect(FreeSpot(((Vector2)Prop("BikeInCity")).x,((Vector2)Prop("BikeInCity")).y),"Podium on free ground");
        Expect((bool)Get("bikeJumps"), "Champion can jump");
        Place("City", Gate - 3, 96, 90, 11);
        SetJump();
        Ride(1, 0, .7f);
        Expect(((Vector2)Prop("BikeInCity")).x > Gate + 1, "Champion jumps back into town");
        Place("City",0,166,0,0);
        Set("champion",false);
        Call("TickPalaceGate",.1f);
        Expect(!(bool)Prop("PalaceScene"),"No entry without win");
        Set("champion",true);
        Call("TickPalaceGate",.1f);
        Expect((bool)Prop("PalaceScene"),"Champion invited");
        Ride(0,0,1.9f);
        Render("vip_wheel");
        Ride(0,0,60); // Müllhelikopter und Empfang, siehe FernHolo.ReturnCheck
        Expect((bool)Get("backInYard") && (bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat"),"On foot");
        Render("vip_shoot",true);
        Vector3 hero = (Vector3)Prop("HeroPoint");
        Set("moveZ",-1f);
        Sim(1);
        Set("moveZ",0f);
        Expect(Vector3.Distance(hero,(Vector3)Prop("HeroPoint"))>.15f,"Walk after departure");
        Vector3 lamp = (Vector3)Prop("GardenLamp");
        Set("x",lamp.x); Set("z",lamp.z); Set("use",true);
        Call("TickGardenLamp",.02f);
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
        StateOfRace("Grid");
        PlaceInBox();
        for(int i=0;i<12000 && Phase!="Lost";i++)Step(.02f);
        Expect(Phase=="Lost","Rivals finish");
        float duration = (float)Of(cfg,"magnetTime");
        Step(duration * .5f);
        Expect(Bike3.y > 1, "Magnet lifts the bike");
        Step(duration * .51f);
        Vector2 grid = (Vector2)Prop("BoxPlace");
        Expect(Phase == "Countdown" && Vector2.Distance((Vector2)Prop("BikeInCity"), OnTrack(grid.x, grid.y)) < .05f,
            "Magnetic return starts countdown automatically");
        Expect(Field().All(r => ((Vector2)Of(r, "vel")).sqrMagnitude == 0), "All rivals reset");
        Set("bikeSpeed", 15f);
        Expect((float)Call("CornerSlide", 1f, .1f) == 0, "Brief corrections keep grip");
        for (int i = 0; i < 12; i++) Call("CornerSlide", 1f, .1f);
        Expect((float)Call("CornerSlide", 1f, .1f) > .9f, "Held turn slides");
        Expect((float)Call("CornerSlide", -1f, .05f) == 0, "Countersteering releases drift");
    });
}
