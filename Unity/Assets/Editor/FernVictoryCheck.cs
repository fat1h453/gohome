using UnityEngine;

/// <summary>Siegerstatus. Aufruf über -executeMethod FernHolo.VictoryCheck, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void VictoryCheck() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            HubStart();
            Set("barrierBroken", true);
            Set("bikeWashed", false);
            Set("bikeJumps", false);
            Set("girlMet", false);
            Set("champion", false);
            Place("City", 0, 60, 0, 0);
            Expect((int)Prop("StoryRustStage") == 2, "08 Rost in der Stadt");
            var shots = new System.Collections.Generic.List<Color32[]> { Render() };
            Set("bikeWashed", true);
            Expect((int)Prop("StoryRustStage") == 3, "08 Rost nach der Wäsche");
            var joy = (System.Collections.IDictionary)Get("joySince");
            Drawn();
            Expect(joy.Count == 0, "08 keine Ekstase ohne Sieg");
            Set("champion", true);
            Expect((int)Prop("StoryRustStage") == 5 && (float)Prop("RustAmount") == 0, "08 Sieger glänzt");
            Put(cfg, "joyRadius", 40f);
            Drawn();
            Expect(joy.Count > 0, $"08 Fahrzeuge jubeln ({joy.Count})");
            Sim(1);
            shots.Add(Render());
            Sheet("sieg", shots);
        });
}
