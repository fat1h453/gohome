using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prüfungen und Bilder zur Etappe Schrottplatz und Stadt. Aufruf über -executeMethod FernHolo.Stage, Bilder nach
/// FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    static object BikeStageNamed(string name) => Enum.Parse(typeof(Fernlicht).GetNestedType("Bike", Any), name);

    static void Ride(float gas, float steer, float seconds, Action each = null)
    {
        for (int i = 0; i < seconds * 90; i++)
        {
            Set("throttle", gas);
            Set("rudder", steer);
            Call("Sim", 1f / 90);
            Set("life", 100f);
            each?.Invoke();
        }
    }

    public static void Stage() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);

            // 01: Blick während des Zooms gesperrt
            Set("earthCam", 1f);
            float yaw = (float)Get("yaw");
            Call("InputFrame", 0f, 0f, 1f, .5f, false, false, false, false, false, false, false);
            Expect(Mathf.Abs((float)Get("yaw") - yaw) < .001f, "01 Blick beim Erdzoom gesperrt");
            Set("earthCam", 0f);
            Call("InputFrame", 0f, 0f, 1f, 0f, false, false, false, false, false, false, false);
            Expect(Mathf.Abs((float)Get("yaw") - yaw) > .1f, "01 danach wieder frei");

            // 02: Erde über mehrere Welten sichtbar
            foreach (int seed in new[] { 1, 7, 42, 1234, 9001 })
            {
                Call("RebuildWorld", seed);
                Stand(0, 0, (float)Prop("EarthBearing") * Mathf.Deg2Rad);
                Set("yaw", (float)Prop("EarthBearing") * Mathf.Deg2Rad);
                Set("pitch", -.1f);
                Flush();
                var cam = new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz"));
                Vector3 spot = (Vector3)Call("EarthViewSpot", cam);
                float seen = (float)Call("EarthVisible", spot);
                Expect(seen >= .75f, $"02 Welt {seed}: {seen * 100:0} % der Erde frei, Kamera {(spot - cam).magnitude:0.0} m verschoben");
            }

            // Schrottplatz
            Call("ChapterJump", 17);
            Sim(3);
            Set("yardSoak", 1f);
            Call("MixYardWeather", 0f);
            Vector3 floor = V("CarFloor");
            float w = (float)Prop("YardWest"), e = (float)Prop("BorderX"), s = (float)Prop("YardSouth"), n = (float)Prop("YardNorth");
            var shots = new List<Color32[]>();
            var names = new HashSet<string>();
            float hop = 0;
            for (int i = 0; i < 12; i++)
            {
                Sim(.4f);
                foreach (var d in Drawn())
                {
                    names.Add(d.id);
                    if (d.id.StartsWith("junkCar") || d.id.StartsWith("littleCar") || d.id.StartsWith("junkVan"))
                        hop = Mathf.Max(hop, ((Vector3)d.at.GetColumn(3)).y - floor.y - (float)Of(cfg, "carSetY"));
                }
            }
            Expect(!names.Contains("cityCore") && !names.Contains("cityCore~") && !names.Contains("richField") && !names.Contains("richTowerA"), "03 keine Stadt vom Platz aus");
            Expect(names.Contains("yardPuddle") && names.Contains("dryTuft"), "03/05 Pfützen und Pampa");
            Expect(hop < .1f, $"04 kein Wagen springt ({hop:0.00} m)");
            for (int i = 0; i < 4; i++)
            {
                Set("yaw", i * 1.57f);
                Sim(.5f);
                shots.Add(Render());
            }

            // 07, 08, 09: Fahren
            Set("bike", BikeStageNamed("Ride"));
            Set("bikeDriven", true);
            Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Of(cfg, "bikeSpotZ")));
            Set("bikeTurn", 90f);
            Set("bikeSpeed", 0f);
            Call("SitOnBike");
            Ride(0, 0, .5f);
            Vector3 from = (Vector3)Get("bikeAt");
            Ride(1, 0, .5f);
            Expect(((Vector3)Get("bikeAt") - from).magnitude < .25f && (bool)Prop("BikeBurns"), "08 Hinterrad dreht im Stand durch");
            shots.Add(Render());
            Ride(1, 0, .8f);
            Expect((float)Get("bikeSpeed") > 2 && !(bool)Prop("BikeBurns"), $"08 danach fährt es los ({(float)Get("bikeSpeed"):0.0} m/s)");
            Ride(0, 0, 6);
            Set("bikeSpeed", 0f);
            float turn = (float)Get("bikeTurn") * Mathf.Deg2Rad;
            from = (Vector3)Get("bikeAt");
            Ride(-1, 0, 1.9f);
            float back = -Vector3.Dot((Vector3)Get("bikeAt") - from, new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)));
            shots.Add(Render());
            Expect(back > .2f && back < 2.5f, $"09 schiebt {back:0.00} m zurück");
            Ride(0, 0, .05f);
            Expect(Mathf.Abs((float)Get("bikeSpeed")) < .05f, "09 Loslassen stoppt sofort");

            float outside = 0, minX = 99, maxX = -99, minZ = 99, maxZ = -99;
            var random = new System.Random(3);
            // Wie ein Spieler: fahren und lenken, wer nicht mehr vorankommt, schiebt eingeschlagen zurück
            bool wedged = false;
            float side = 1;
            var cells = new HashSet<int>();
            for (int leg = 0; leg < 200; leg++)
            {
                float steer = wedged ? side : leg % 7 == 0 ? (random.NextDouble() < .5 ? -1 : 1) : (float)random.NextDouble() * 1.2f - .6f;
                var start = (Vector3)Get("bikeAt");
                Ride(wedged ? -1 : .45f, steer, wedged ? 2.5f : 1f, () =>
                {
                    var at = (Vector3)Get("bikeAt");
                    outside = Mathf.Max(outside, Mathf.Max(Mathf.Max(w - at.x, at.x - e), Mathf.Max(s - at.z, at.z - n)));
                    minX = Mathf.Min(minX, at.x);
                    maxX = Mathf.Max(maxX, at.x);
                    minZ = Mathf.Min(minZ, at.z);
                    maxZ = Mathf.Max(maxZ, at.z);
                    cells.Add(Mathf.FloorToInt(at.x / 6) * 100 + Mathf.FloorToInt(at.z / 6));
                });
                bool still = !wedged && ((Vector3)Get("bikeAt") - start).magnitude < .6f;
                if (still)
                    side = random.NextDouble() < .5 ? -1 : 1;
                wedged = still;
                if (Get("bike").ToString() != "Ride")
                {
                    break;
                }
            }
            Debug.Log($"FernHolo: {cells.Count} Felder zu 6 m befahren, bis {minX:0}..{maxX:0} / {minZ:0}..{maxZ:0}");
            Expect(outside <= 0, $"07 Zaun hält ({outside:0.00} m)");
            Expect(maxX - minX > 25 && maxZ - minZ > 25, $"07 freie Fahrt über {maxX - minX:0} x {maxZ - minZ:0} m");

            // 06: Sitzhaltung aus vier Richtungen
            Set("bike", BikeStageNamed("Ride"));
            Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Of(cfg, "bikeSpotZ")));
            Set("bikeTurn", 0f);
            Set("bikeSpeed", 0f);
            Call("SitOnBike");
            Ride(0, 0, 1.5f);
            var rider = new List<Color32[]>();
            Vector3 bikeWorld = floor + (Vector3)Get("bikeAt") + Vector3.up;
            foreach (float a in new[] { 0f, 1.57f, 3.14f, -1.57f, .8f, -2.3f })
            {
                LookFrom(bikeWorld + new Vector3(Mathf.Sin(a) * 3.2f, .6f, Mathf.Cos(a) * 3.2f), bikeWorld);
                rider.Add(Render());
            }
            NoLook();
            Sheet("fahrer", rider);
            Sheet("platz", shots);
            Render("regen");

            // 10: Stadt
            Set("bike", BikeStageNamed("City"));
            Set("bikeClock", 0f);
            Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Prop("CityZ")));
            Set("bikeTurn", 0f);
            Set("bikeSpeed", 0f);
            Call("SitOnBike");
            Set("yardSoak", 0f);
            Set("cityGlow", 1f);
            Call("MixYardWeather", 0f);
            Ride(1, 0, 3);
            Expect((float)((Vector3)Get("bikeAt")).z > (float)Prop("CityZ") + 8, "10 freie Fahrt in die Stadt");
            var city = new List<Color32[]>();
            var models = new HashSet<string>();
            Vector3 origin = floor + new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Prop("CityZ"));
            foreach (var spot in new[] { new Vector2(0, 14), new Vector2(-10, 40), new Vector2(10, 40), new Vector2(-9, 80), new Vector2(11, 80), new Vector2(-12, 122), new Vector2(0, 60) })
            {
                Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX") + spot.x, 0, (float)Prop("CityZ") + spot.y));
                Set("bikeSpeed", 0f);
                Ride(0, 0, 2.5f);
                foreach (var d in Drawn())
                    models.Add(d.id);
                city.Add(Render());
            }
            foreach (string id in new[] { "cityBarrier", "washArch", "fuelFountain", "boutique", "spaLift", "parkTower", "luxLimo", "parkPlate", "gripArm", "drone" })
                Expect(models.Contains(id), "10 gezeichnet: " + id);
            LookFrom(origin + new Vector3(30, 40, -25), origin + new Vector3(0, 0, 70));
            city.Add(Render());
            NoLook();
            Sheet("stadt_fahrt", city);
            var probe = (Vector3)Call("CityFree", new Vector3((float)Of(cfg, "bikeSpotX") + 18, 0, (float)Prop("CityZ") + 40));
            Expect(Mathf.Abs(probe.x - (float)Of(cfg, "bikeSpotX") - 18) > 4 || Mathf.Abs(probe.z - (float)Prop("CityZ") - 40) > 4, "10 Brunnen ist fest");
        });
}
