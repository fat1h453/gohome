using System.Collections.Generic;
using UnityEngine;

/// <summary>Sichtweiten in Car City. Aufruf über -executeMethod FernHolo.CitySight, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void CitySight() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(1);
            Vector3 floor = V("CarFloor");
            Set("barrierBroken", true);
            Set("barrierClock", 999f);
            Set("bike", BikeStageNamed("City"));
            Set("bikeClock", 0f);
            Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Prop("CityZ") + 40));
            Set("bikeTurn", 0f);
            Set("bikeSpeed", 0f);
            Call("SitOnBike");
            Set("yardSoak", 0f);
            Set("cityGlow", 1f);
            Call("MixYardWeather", 0f);
            Ride(0, 0, 2.5f);
            int Count() => Drawn().Count;
            var shots = new List<Color32[]> { Render() };
            int all = Count();
            string[] groups = { "sightArena", "sightNpc", "sightVehicle", "sightBoard", "sightBuilding", "sightLantern", "sightTree", "sightDeco", "sightEffect" };
            Put(cfg, "sightFactor", .25f);
            int near = Count();
            shots.Add(Render());
            Expect(near < all, $"02 Gesamtfaktor wirkt: {all} -> {near}");
            Put(cfg, "sightFactor", 1f);
            foreach (string group in groups)
            {
                float before = (float)Of(cfg, group);
                Put(cfg, group, 1f);
                int less = Count();
                Put(cfg, group, before);
                Debug.Log($"FernHolo: 02 {group}: {all} -> {less}");
                if (group != "sightBoard" && group != "sightEffect" && group != "sightArena")
                    Expect(less < all, "02 Regler wirkt sofort: " + group);
            }
            Expect(Mathf.Abs(Count() - all) < 40, "02 Standard wiederhergestellt");
            // Anfahrt über den Highway: die Stadt wächst stetig, kein Sprung
            Set("bike", BikeStageNamed("Highway"));
            int last = -1, worst = 0;
            for (int back = 250; back >= 0; back -= 10)
            {
                Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Prop("CityZ") - back));
                Call("SitOnBike");
                Sim(.1f);
                int now = Count();
                Debug.Log($"FernHolo: 02 Anfahrt {back} m: {now}");
                if (last >= 0)
                    worst = Mathf.Max(worst, now - last);
                last = now;
                if (back % 50 == 0)
                    shots.Add(Render());
            }
            Debug.Log($"FernHolo: 02 größter Zuwachs je 10 m: {worst}");
            Sheet("sicht", shots);
        });
}
