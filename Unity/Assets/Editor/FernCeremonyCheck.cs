using System.Collections.Generic;
using UnityEngine;

/// <summary>Siegerehrung und Wäsche. Aufruf über -executeMethod FernHolo.CeremonyCheck, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void CeremonyCheck() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            Set("champion", false);
            var spot = (Vector2)Prop("AwardSpot"); Place("City", spot.x, spot.y, 90, 0);
            Call("BeginAwards");
            var shots = new List<Color32[]>();
            var models = new HashSet<string>();
            float[] moments = { 3f, 7.5f, 10.5f, 14f, 17f };
            float now = 0;
            for (int step = 0; step < moments.Length; step++)
            {
                Call("TickAwards", moments[step] - now);
                now = moments[step];
                Expect((int)Prop("CeremonyStep") == step, "07 Schritt " + step);
                foreach (var d in Drawn())
                    models.Add(d.id);
                shots.Add(Render());
            }
            foreach (string id in new[] { "vipPodium", "raceHost", "camDrone", "washBrush", "fireTruck", "foam", "hostCloth", "autoCard" })
                Expect(models.Contains(id), "07 gezeichnet: " + id);
            Call("TickAwards", 5f);
            Expect((bool)Get("champion") && (float)Get("raceCeremony") < 0, "07 endet mit freier Steuerung");
            // Überspringen: erst zur Wäsche, dann zu Ende
            Set("champion", false);
            Call("BeginAwards");
            Call("TickAwards", 1f);
            Set("use", true);
            Call("TickAwards", .02f);
            Expect((int)Prop("CeremonyStep") == 1, "07 Überspringen führt zur Wäsche");
            Call("TickAwards", 1f);
            Set("use", true);
            Call("TickAwards", .02f);
            Expect((bool)Get("champion"), "07 zweites Überspringen beendet");
            Sheet("ehrung", shots);
        });
}
