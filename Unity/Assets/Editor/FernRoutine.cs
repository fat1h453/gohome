using System.Collections.Generic;
using UnityEngine;

/// <summary>Stadtroutine: kein Raus und wieder rein, Spiegel, Aufsichtsdrohne, Türsteher, kein Urwald in der Stadt.
/// Aufruf über -executeMethod FernHolo.Routine, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void Routine() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            Set("barrierBroken",true);
            Put(cfg, "cityParade", 6f); // die Launen zählen sechs Wagen

            for (int i = 0; i < 200; i++)
                Call("MixSoundscape", (int)Get("biome"), .05f);
            float loud = 0;
            foreach (AudioSource bed in (AudioSource[])Get("breeze"))
                loud = Mathf.Max(loud, bed.volume);
            foreach (AudioSource bed in (AudioSource[])Get("nightBeds"))
                loud = Mathf.Max(loud, bed.volume);
            Expect(loud < .001f, $"kein Urwald auf dem Autoplaneten ({loud:0.000})");

            Place("City", 27, 8, 0, 0); // abseits, sonst warten alle höflich hinter dem Motorrad
            Sim(.3f);
            Call("EnterCity"); // verteilt die Parade, sonst stehen alle auf einem Fleck
            Call("ResetErrands");
            var errands = (System.Collections.IList)Get("errands");
            var visits = (int[])Get("errandVisits");
            System.Array.Clear(visits, 0, visits.Length);
            var previous = new int[errands.Count];
            var phase = new int[errands.Count];
            for (int k = 0; k < previous.Length; k++)
                previous[k] = -1;
            int again = 0, stops = 0;
            for (int i = 0; i < 900 * 30; i++)
            {
                Set("clock", (float)Get("clock") + 1f / 30);
                Call("TickErrands", 1f / 30);
                for (int p = 0; p < 6; p++) // die Parade fährt mit, sonst stünde sie im Weg
                    Call("DriveParade", p, -100f, 100f, 1f / 30);
                for (int k = 0; k < errands.Count; k++)
                {
                    int now = (int)Of(errands[k], "phase"), goal = (int)Of(errands[k], "goal");
                    if (now == 2 && phase[k] != 2)
                    {
                        again += goal == previous[k] ? 1 : 0;
                        previous[k] = goal;
                        stops++;
                    }
                    phase[k] = now;
                }
            }
            Expect(stops > 60 && again == 0, $"{stops} Halte, {again} mal dasselbe Ziel gleich wieder");
            Expect(Mathf.Min(visits) > 0, $"jedes Ziel besucht: {string.Join(", ", visits)}");

            var shots = new List<Color32[]>();
            Vector3 City(float a, float c, float h) => (Vector3)Prop("CarFloor") + (Vector3)Call("CitySpot", a, c, h);
            void Shot(Vector3 eye, Vector3 at)
            {
                LookFrom(eye, at);
                shots.Add(Render());
            }

            // Spiegel: ein Wagen posiert davor
            Call("ResetErrands");
            Call("ForceGoal", 6);
            for (int i = 0; i < 40 * 30 && (int)Of(errands[0], "phase") != 2; i++)
            {
                Set("clock", (float)Get("clock") + 1f / 30);
                Call("TickErrands", 1f / 30);
            }
            Expect((int)Of(errands[0], "phase") == 2, "ein Wagen steht vor dem Spiegel");
            Shot(City(3, 47, 3.5f), City(13, 54, 1));
            Shot(City(8, 54.5f, 1.8f), City(14, 54, 1.2f));

            // Blicke auf das Motorrad
            Call("ResetErrands");
            Set("bikeWashed", false);
            for (int i = 0; i < 2; i++)
            {
                Set("clock", (float)Get("clock") + 5.3f);
                Place("City", 0, 26, 0, 0);
                Sim(.2f);
                Shot(City(-5, 20, 3), City(4, 30, 1));
                var moods = new List<int>();
                for (int p = 0; p < 6; p++)
                {
                    object spot = Call("Parade", ((float[])Get("paradeAt"))[p]);
                    Vector2 at2 = (Vector2)spot.GetType().GetField("Item1").GetValue(spot);
                    moods.Add((int)Call("Stare", "luxCar", (Vector3)Prop("CarFloor") + (Vector3)Call("CitySpot", at2.x, at2.y, 0f), 250 + p));
                }
                Debug.Log($"FernHolo: Launen {string.Join(", ", moods)}, InRichTown {Prop("InRichTown")}");
            }

            // Nah dran: ein staunender Wagen
            for (int i = 0, seen = 0; i < 40 && seen == 0; i++)
            {
                Set("clock", (float)Get("clock") + 1.3f);
                for (int p = 0; p < 6 && seen == 0; p++)
                {
                    object spot = Call("Parade", ((float[])Get("paradeAt"))[p]);
                    Vector2 at2 = (Vector2)spot.GetType().GetField("Item1").GetValue(spot);
                    if ((int)Call("Stare", "luxCar", (Vector3)Prop("CarFloor") + (Vector3)Call("CitySpot", at2.x, at2.y, 0f), 250 + p) != 2)
                        continue;
                    seen = 1;
                    float side = at2.x > 0 ? -1 : 1;
                    Shot(City(at2.x + 7 * side, at2.y + 5, 3), City(at2.x, at2.y, 1.8f));
                }
            }

            // Drohne
            Set("bikeWashed", true);
            Call("ResetErrands");
            Call("CalmDrone");
            Place("City", 13.5f, 18, 0, 0);
            Sim((float)Of(cfg, "droneWait") + 2.6f);
            Expect((float)Get("droneClock") >= 0 && ((Vector3)Get("bikeAt")).y > 1, "die Drohne hebt das Motorrad an");
            Shot(City(6, 9, 5), City(11, 19, 2.5f));
            Shot(City(8.5f, 23, 3), City(13.5f, 18, 4));
            Sim(9);
            float left = ((Vector3)Get("bikeAt")).x - (float)Of(cfg, "bikeSpotX");
            Expect((float)Get("droneClock") < 0 && Mathf.Abs(left) < 5, $"abgesetzt auf der Straße ({left:0.0} m neben der Mitte)");
            Shot(City(9, 10, 5), City(13, 18, 0));

            Call("CalmDrone");
            Place("City", 9.5f, 35, 0, 0);
            Sim((float)Of(cfg,"curbWait")+2.3f);
            Expect((bool)Prop("DroneHolds") && ((Vector3)Get("bikeAt")).y>.5f, "Magnetdrohne auch am normalen Straßenrand");
            Sim(10);

            // Türsteher: erst quer im Weg, dann zur Seite
            Set("ropeOpen", 0f);
            Set("bouncerClock", 0f);
            Place("City", 22, 182, 0, 0);
            Sim(.3f);
            Shot(City(17, 178, 4), City(22, 190, 1.5f));
            Place("City", 22, 186, 0, 0);
            Sim((float)Of(cfg, "bouncerTime") + .55f);
            Shot(City(19, 184.5f, .8f), City(23, 189, .6f));
            Sim(.25f);
            Shot(City(17, 178, 4), City(23, 190, 1));
            Sim(2);
            Expect((float)Get("ropeOpen") >= 1, "der Türsteher rollt zur Seite");
            Shot(City(17, 178, 4), City(23, 190, 1.5f));

            // Waschstraße und Spiegelszene mit der Kamera der Szene
            Set("bikeWashed", false);
            Place("City", -18, 24, 0, 0);
            Sim((float)Of(cfg,"botApproach")+.8f);
            NoLook();
            Call("BikeCamera");
            shots.Add(Render());
            Sim((float)Of(cfg, "washTime") + 2);
            Call("BikeCamera");
            Expect((float)Get("showClock") >= 0, "die Spiegelszene läuft");
            shots.Add(Render());
            Sheet("routine", shots);
        });
}
