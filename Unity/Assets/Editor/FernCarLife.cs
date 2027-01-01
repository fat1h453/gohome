using System.Collections.Generic;
using UnityEngine;

/// <summary>Fahrzeugalltag (KI-Plan 13, 14, 17): zehn Minuten Betrieb, jedes Ziel und der Reifenplanet im Bild.
/// Aufruf über -executeMethod FernHolo.CarLife, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void CarLife() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 17);
            Sim(3);
            Place("City", 0, 60, 0, 0);
            Sim(.3f);
            Call("ResetErrands");

            // Zehn Minuten: jede Aktivität kommt vor, keiner hängt länger als eine Minute
            var errands = (System.Collections.IList)Get("errands");
            var visits = (int[])Get("errandVisits");
            var last = new Vector3[errands.Count];
            var still = new float[errands.Count];
            float longest = 0;
            for (int i = 0; i < 600 * 30; i++)
            {
                Set("clock", (float)Get("clock") + 1f / 30);
                Call("TickErrands", 1f / 30);
                for (int k = 0; k < errands.Count; k++)
                {
                    var at = (Vector3)Of(errands[k], "at");
                    bool waits = (int)Of(errands[k], "phase") != 2 && (at - last[k]).magnitude < .01f;
                    still[k] = waits ? still[k] + 1f / 30 : 0;
                    longest = Mathf.Max(longest, still[k]);
                    last[k] = at;
                }
            }
            Expect(Mathf.Min(visits[0], visits[1], visits[2], visits[3], visits[4]) > 0,
                $"13 Besuche in 10 Minuten: {string.Join(", ", visits)}");
            Expect(longest < 30, $"13 längster Stillstand unterwegs {longest:0.0} s");

            var shots = new List<Color32[]>();
            Vector3 floor = (Vector3)Prop("CarFloor");
            float cityZ = (float)Prop("CityZ"), spotX = (float)Of(Get("cfg"), "bikeSpotX");
            Vector3 City(float a, float c, float h) => floor + new Vector3(spotX + a, h, cityZ + c);
            void Shot(Vector3 eye, Vector3 at)
            {
                LookFrom(eye, at);
                shots.Add(Render());
            }
            void Run(float seconds)
            {
                for (int i = 0; i < seconds * 30; i++)
                {
                    Set("clock", (float)Get("clock") + 1f / 30);
                    Call("TickErrands", 1f / 30);
                }
            }
            (Vector3 eye, Vector3 at)[] views =
            {
                (City(-8, 48, 12), City(-19, 60, -2)),
                (City(20, 98, 9), City(37, 113, 3)),
                (City(42, 120.5f, 6.5f), City(50, 125, 3.6f)),
                (City(-5, 140, 4), City(-15, 149, 1)),
                (City(-22, 134, 4), City(-32, 141, 1)),
            };
            for (int g = 0; g < 5; g++)
            {
                Call("ResetErrands");
                Call("ForceGoal", g);
                var car = errands[0];
                for (int i = 0; i < 30 * 40 && (int)Of(car, "phase") != 2; i++)
                    Run(1f / 30);
                Expect((int)Of(car, "phase") == 2, $"13 Ziel {g} erreicht ({Of(car, "at")})");
                Run(2);
                Shot(views[g].eye, views[g].at);
            }
            Call("ResetErrands");
            Call("ForceGoal", 1);
            Run(3.2f);
            Shot(views[1].eye, views[1].at);
            Set("flyClock", 6.5f);
            Run(9);
            Shot(City(-14, 262, 5), City(-32, 310, 7));

            // 14: Luxuswagen aus der Nähe
            Place("City", 0, 30, 0, 0);
            Sim(.3f);
            Call("ResetErrands");
            var lux = (Vector3)Of(errands[0], "at");
            Shot(City(lux.x + 1.5f, lux.z + 6, 1.4f), City(lux.x, lux.z, .8f));

            // 17: Reifenplanet im Zellenflug
            var cam = City(0, 30, 60);
            Set("clock", 3f);
            LookFrom(cam, cam + new Vector3(0, 0, 20));
            Call("DrawScene", 1.6f);
            shots.Add(PlanetShot(cam));
            Sheet("carlife", shots);
        });

    static Color32[] PlanetShot(Vector3 cam)
    {
        Call("DrawTyrePlanet", cam + new Vector3(0, 0, 22), 6f);
        var screen = new RenderTexture(size.x, size.y, 24);
        var camera = (Camera)Get("viewCamera");
        camera.targetTexture = screen;
        camera.transform.SetPositionAndRotation(cam, Quaternion.identity);
        Call("DrawTyrePlanet", cam + new Vector3(0, 0, 22), 6f);
        camera.Render();
        RenderTexture.active = screen;
        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        return image.GetPixels32();
    }
}
