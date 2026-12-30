using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bilder zum Sitzen auf dem Motorrad: Halt, Fahrt, Neigung links und rechts, Sprung, Schieben als Folge, jeweils von
/// der Seite und von hinten. Aufruf über -executeMethod FernHolo.Seats, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    public static void Seats() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            var shots = new List<Color32[]>();
            float cityZ = (float)Prop("CityZ");
            void Views()
            {
                Vector3 at = (Vector3)Prop("CarFloor") + Bike3;
                Quaternion turn = Quaternion.Euler(0, (float)Prop("BikeYaw"), 0);
                var mate = (Vector3)Get("friendAt");
                if (System.Environment.GetEnvironmentVariable("FERN_ALONE") == "1")
                    Set("friendAt", mate + Vector3.right * 500);
                Debug.Log($"FernHolo: y {Get("y")} Sitz {Get("bikeAt")} Freund {mate}");
                LookFrom(at + turn * new Vector3(3.4f, 1.3f, 0), at + Vector3.up * .95f);
                shots.Add(Render());
                LookFrom(at + turn * new Vector3(0, 1.7f, -3.4f), at + Vector3.up * .95f);
                shots.Add(Render());
            }
            void Pose(float speed, float lean)
            {
                Place("City", 0, 60, 0, speed);
                Ride(speed > 0 ? .3f : 0, 0, 1.5f);
                Set("bikeLean", lean);
                Set("riderLean", lean);
                Sim(.02f);
                Set("bikeLean", lean);
                Views();
            }
            Pose(0, 0);
            Pose(9, 0);
            Pose(9, 32);
            Pose(9, -32);
            Place("Ride", 0, -cityZ, 0, 0);
            Set("bikeAt", new Vector3((float)Of(cfg, "bikeSpotX"), 0, (float)Of(cfg, "bikeSpotZ")));
            Ride(0, 0, .5f);
            Ride(-1, 0, 1.5f);
            Expect((bool)Get("bikePushing"), "18 Rückwärtsschieben läuft");
            for (int i = 0; i < 4; i++)
            {
                Ride(-1, 0, .22f);
                Views();
            }
            Sheet("seats", shots);
        });
}
