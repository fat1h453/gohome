using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zur Etappe Car Planet. Aufruf über -executeMethod FernHolo.Planet, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static Vector3 Bike3 => (Vector3)Get("bikeAt");

    static void Place(string stage, float a, float c, float turn, float speed)
    {
        object cfg = Get("cfg");
        Set("bike", BikeStageNamed(stage));
        Set("bikeClock", 1f);
        Set("bikeDriven", true);
        Set("bikeAir", false);
        Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX") + a, 0, (float)Prop("CityZ") + c));
        Set("bikeTurn", turn);
        Set("bikeSpeed", speed);
        Set("mountClock", 99f);
    }

    public static void Planet() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            float cityZ = (float)Prop("CityZ"),
                spotX = (float)Of(cfg, "bikeSpotX");

            // 12: Aufsprung ohne Teleport
            var stand = (Vector3)Call("BikePoint", -1.6f, 0f, 0f);
            Set("x", stand.x);
            Set("y", stand.y);
            Set("z", stand.z);
            Call("MountBike");
            Vector3 last = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
            float jerk = 0;
            for (int i = 0; i < 120; i++)
            {
                Call("Sim", 1f / 90);
                var now = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
                jerk = Mathf.Max(jerk, (now - last).magnitude);
                last = now;
            }
            Expect(jerk < .2f, $"12 Aufsteigen ohne Sprung in der Lage ({jerk:0.00} m je Schritt)");

            // 02: zehn Sekunden schieben
            Place("Ride", 0, -cityZ, 0, 0);
            Set("bikeAt", new Vector3(spotX, 0, (float)Of(cfg, "bikeSpotZ")));
            Ride(0, 0, .5f);
            Ride(-1, 0, 1);
            Vector3 from = Bike3;
            float slowest = 99;
            Ride(-1, 0, 10, () =>
            {
                if ((bool)Get("bikePushing"))
                    slowest = Mathf.Min(slowest, -(float)Get("bikeSpeed"));
            });
            Expect((bool)Get("bikePushing") || (Bike3 - from).magnitude > 6, $"02 schiebt 10 s durch ({(Bike3 - from).magnitude:0.0} m, langsamstes Tempo {slowest:0.00})");
            Ride(0, 0, .3f);
            Expect(Mathf.Abs((float)Get("bikeSpeed")) < .05f, "02 Loslassen stoppt");

            // 14: knapp unter dem Mindesttempo hält die Schranke, auch mit Anstoßen
            float gate = (float)Of(cfg, "gateSpeed"),
                line = cityZ - 3;
            Set("barrierBroken", false);
            Set("barrierClock", -1f);
            Place("City", 0, -9, 0, gate - 1);
            Ride(.0f, 0, 2);
            Expect(!(bool)Get("barrierBroken") && Bike3.z < line, "14 unter dem Mindesttempo kein Durchkommen");
            Ride(.25f, 0, 1.2f);
            Expect(Bike3.z < line, "14 auch kein Durchschleichen");

            // 08: darüber bricht sie
            Place("City", 0, -8, 0, gate + 3);
            Ride(1, 0, 1);
            Expect((bool)Get("barrierBroken") && Bike3.z > line, "08 mit Tempo bricht die Schranke");
            Ride(1, 0, 1.5f);

            // 09: Sperre hält, nichts schließt ein
            Ride(0, 0, 4);
            Place("City", 0, 16, 180, 12);
            Ride(1, 0, 3);
            Expect(Bike3.z > cityZ + 8, $"09 die Sperre ist dicht ({Bike3.z - cityZ:0.0} m vor dem Tor)");

            // 07: vor der Wäsche kein Sprung, danach schon
            Set("bikeWashed", false);
            Place("City", 0, 24, 0, 0);
            Set("jump", true);
            Call("Sim", 1f / 90);
            Expect(!(bool)Get("bikeAir"), "07 vor der Wäsche kein Sprung");
            Place("City", -18, 24, 0, 0);
            Ride(0, 0, (float)Of(cfg, "washTime") + .5f);
            Expect((bool)Get("bikeWashed"), "07 die Waschstraße wäscht");
            Ride(0, 0, (float)Of(cfg, "mirrorTime") + (float)Of(cfg, "joyHops") * .55f + 2);
            Expect((float)Get("showClock") < 0, "07 Spiegelszene endet");
            Place("City", 36, 138, 0, 7);
            Ride(1, 0, 1);
            Expect(Bike3.z - cityZ < 144, "07 die Mauer hält am Boden");
            Place("City", 36, 140, 0, 7);
            Ride(1, 0, .2f);
            Set("jump", true);
            Ride(1, 0, .8f);
            Expect(Bike3.z - cityZ > 144.5f, $"07 per Sprung in den Pokalgarten ({Bike3.z - cityZ:0.0})");

            // 16: Seil auf, hinauf und wieder hinunter
            Set("ropeOpen", 0f);
            Set("bouncerClock", 0f);
            Place("City", 22, 186, 0, 0);
            Ride(0, 0, (float)Of(cfg, "bouncerTime") + (float)Of(cfg, "bouncerSlide") + .5f);
            Expect((float)Get("ropeOpen") >= 1, "16 der Türsteher lässt das saubere Motorrad ein");
            Ride(.3f, 0, 4, () =>
            {
                if ((float)Get("liftClock") >= 0)
                    Set("throttle", 0f);
            });
            Ride(0, 0, (float)Of(cfg, "liftTime") + .5f);
            Expect((bool)Get("onDeck") && Bike3.y > 10, $"16 oben ({Bike3.y:0.0} m)");
            Ride(.35f, 0, 1.5f);
            Set("bikeTurn", 180f);
            Ride(.35f, 0, 5);
            Ride(0, 0, (float)Of(cfg, "liftTime") + .5f);
            Expect(!(bool)Get("onDeck") && Bike3.y < 1, $"16 wieder unten ({Bike3.y:0.0} m)");

            var land = ((System.Collections.Generic.Dictionary<string, Mesh>)Get("meshes"))["motorLand"].bounds;
            Debug.Log($"FernHolo: motorLand {land.min} bis {land.max}");

            // Bilder
            var shots = new System.Collections.Generic.List<Color32[]>();
            Vector3 origin = (Vector3)Prop("CarFloor") + new Vector3(spotX, 0, cityZ);
            void View(float a, float c, float turn, Vector3 eye, Vector3 at)
            {
                Place("City", a, c, turn, 0);
                Sim(.3f);
                LookFrom(origin + eye, origin + at);
                shots.Add(Render());
            }
            Set("bikeWashed", false);
            View(0, 24, 0, new Vector3(2.6f, 1.6f, 26.5f), new Vector3(0, .8f, 24));
            View(0, 24, 0, new Vector3(-3.2f, 1.4f, 24), new Vector3(0, .8f, 24));
            View(0, 24, 0, new Vector3(1.8f, 2.2f, 20), new Vector3(0, .9f, 24));
            View(0, 16, 180, new Vector3(3, 5, 22), new Vector3(0, 1, 4));
            View(-4, 20, 0, new Vector3(0, 2.4f, 0), new Vector3(10, 2, 40));
            View(-22, 155, 0, new Vector3(-20, 6, 138), new Vector3(-36, 2, 155));
            View(-22, 103, 0, new Vector3(-19, 5, 98), new Vector3(-36, 2, 111));
            View(36, 138, 0, new Vector3(24, 8, 134), new Vector3(36, 1, 150));
            View(22, 182, 0, new Vector3(25, 5, 176), new Vector3(22, 3, 194));
            View(22, 182, 0, new Vector3(31, 24, 184), new Vector3(20, 12, 206));
            View(-28, 176, 0, new Vector3(-27, 5, 174), new Vector3(-35, 3.5f, 196));
            View(30, 205, 0, new Vector3(20, 15, 236), new Vector3(38, 2, 214));
            View(0, 60, 180, new Vector3(0, 6, 70), new Vector3(0, 1, -80));
            Set("bikeWashed", true);
            Place("City", -18, 24, 0, 0);
            Set("showClock", .01f);
            Ride(0, 0, 1.8f);
            Sim(.3f);
            LookFrom(origin + new Vector3(-9, 3.5f, 49), origin + new Vector3(-18, 1, 51));
            shots.Add(Render());
            Set("showClock", -1f);
            Sheet("planet", shots);
        });
}
