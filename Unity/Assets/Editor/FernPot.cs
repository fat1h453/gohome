using System.Collections.Generic;
using UnityEngine;

/// <summary>Kochtopf (KI-Plan 06): Reiben, Funken, Flamme, Luke, Flug und Brutzeln als Bildfolge.
/// Aufruf über -executeMethod FernHolo.Pot, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    public static void Pot() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("ChapterJump", 1);
            Set("state", 1);
            float a = (float)Get("nx"), c = (float)Get("nz");
            Set("x", a + 2.4f);
            Set("z", c - 5.5f);
            Set("y", (float)Call("H", a + 2.4f, c - 5.5f));
            var shots = new List<Color32[]>();
            void Shot(float seconds)
            {
                for (int i = 0; i < seconds * 90; i++)
                {
                    Set("clock", (float)Get("clock") + 1f / 90);
                    Call("TickIglooPot", 1f / 90);
                }
                var pot = (Vector3)Prop("PotSpot");
                LookFrom(pot + new Vector3(.9f, .7f, -2.2f), pot + Vector3.up * .15f);
                shots.Add(Render());
            }
            Shot(.3f);
            Expect((float)Get("potFire") <= 0, "06 vor den Funken kein Feuer");
            Shot(2);
            Shot(8);
            Expect((float)Get("potFire") >= 1, "06 nach den Strichen brennt das Kochfeuer");
            Call("CookFish");
            Shot(.5f);
            Shot(.55f);
            Shot(.45f);
            Shot(1.5f);
            Expect((float)Get("cookClock") > 0, "06 der Fisch brutzelt");
            Shot(8);
            Expect((float)Get("cookClock") < 0, "06 die Luke ist wieder zu");
            Sheet("pot", shots);
        });
}
