using UnityEngine;

/// <summary>
/// Prüfungen zu KI-Plan 01 bis 03, 07, 08, 10, 11, 15 und 16. Aufruf über -executeMethod FernHolo.Errands, ohne -quit.
/// </summary>
public static partial class FernHolo
{
    public static void Errands() =>
        Play(() =>
        {
            object cfg = Get("cfg");

            // 03 Sonnenzeiten: halb hell zur eingestellten Uhrzeit, nirgends ein Sprung
            float Light(float hour) => (float)Call("DaylightAt", Mathf.Repeat((hour - 12) / 24, 1));
            void Times(float rise, float set)
            {
                Field(cfg, "sunriseHour", rise);
                Field(cfg, "sunsetHour", set);
                float last = Light(0), jump = 0;
                for (float h = .02f; h <= 24; h += .02f)
                {
                    float now = Light(h);
                    jump = Mathf.Max(jump, Mathf.Abs(now - last));
                    last = now;
                }
                Expect(Mathf.Abs(Light(rise) - .5f) < .06f && Mathf.Abs(Light(set) - .5f) < .06f && jump < .2f,
                    $"03 Sonne {rise} bis {set}: halb hell {Light(rise):0.00}/{Light(set):0.00}, größter Schritt {jump:0.000}");
            }
            Times(1, 13);
            Times(11, 23);
            Times(5.54f, 18.46f);

            // 02 Genau ein Termin je Tag
            Set("dayMode", 0);
            Set("state", 1);
            Set("dayCycleSeconds", 120f);
            Set("dayPhase", Mathf.Repeat((3f - 12) / 24, 1));
            Set("roosterSince", -1f);
            int crows = 0;
            float before = -1;
            for (int i = 0; i < 90 * 120 * 3; i++)
            {
                Set("dayPhase", Mathf.Repeat((float)Get("dayPhase") + 1f / 90 / 120, 1));
                Call("TickRooster", 1f / 90);
                float since = (float)Get("roosterSince");
                if (before > 23 && since >= 0 && since < 1)
                    crows++;
                before = since;
            }
            Expect(crows == 3, $"02 drei Tage, {crows} Hahnenschreie");
            Set("dayMode", 1);

            // 11 Pinguinlaute ersetzen die Stimme, das Magenknurren bleibt
            var clips = (System.Collections.Generic.Dictionary<string, AudioClip>)Get("clips");
            foreach (string id in new[] { "old0", "old2", "inuitAgony1", "friendAwe", "friendGasp", "friendGroan", "friendSigh", "friendStrain", "snore" })
            {
                var args = new object[] { id, clips[id], 1f };
                Expect((AudioClip)Invoke("Voiced", args) != clips[id], $"11 {id} ist ein Pinguinruf");
            }
            var growl = new object[] { "stomach", clips.ContainsKey("stomach") ? clips["stomach"] : clips["old0"], 1f };
            Expect((AudioClip)Invoke("Voiced", growl) == (AudioClip)growl[1], "11 das Magenknurren bleibt");

            // 07 und 15 auf dem Autoplaneten
            Call("ChapterJump", 17);
            Set("rod", true);
            Set("shieldOwned", true);
            Set("coat", true);
            Sim(1);
            Expect(!(bool)Get("rod") && !(bool)Get("shieldOwned") && (bool)Get("coat"), "07 nur der Schneeanzug bleibt");
            Expect((int)Prop("TuneNow") != 8 && (bool)Prop("TunesRule"), "15 auf dem Platz keine Biom- und keine Stadtmusik");
            Expect((bool)Prop("YardGloom"), "16 Ambiente läuft");
            Set("courtScene", (int)Get("SkidScene"));
            Expect((bool)Prop("YardGloom"), "16 Ambiente schon beim Aufsetzen");
            Set("courtScene", 0);
            float cityZ = (float)Prop("CityZ");
            Set("barrierBroken", true);
            Set("barrierClock", 999f);
            Place("City", 0, 60, 0, 0);
            Sim(.1f);
            Expect((int)Prop("TuneNow") == 8, "15 in der Stadt die reiche Musik");

            // 01 Kamera gesperrt, solange eine Fahrt läuft
            Set("liftClock", .1f);
            Call("TickLookHold", 1f / 90);
            Set("liftClock", -1f);
            Expect((bool)Prop("LookHeld"), "01 nach der Fahrt noch kurz gesperrt");
            for (int i = 0; i < 90; i++)
                Call("TickLookHold", 1f / 90);
            Expect(!(bool)Prop("LookHeld"), "01 danach frei");

            // 10 Uppercut: hinauf und auf der Stelle zurück
            Call("ChapterJump", 1);
            Set("state", 1);
            Sim(1);
            float x = (float)Get("x"), z = (float)Get("z"), y = (float)Get("y"), top = y;
            Call("StartUppercut");
            for (int i = 0; i < 90 * 4 && (float)Get("upperClock") >= 0; i++)
            {
                Set("moveX", 1f);
                Set("jump", true);
                Call("Sim", 1f / 90);
                top = Mathf.Max(top, (float)Get("y"));
            }
            Expect(top > y + .5f && (float)Get("upperClock") < 0, $"10 fliegt {top - y:0.0} m hoch und landet");
            Expect(Mathf.Abs((float)Get("x") - x) < .05f && Mathf.Abs((float)Get("z") - z) < .05f, "10 kein seitlicher Versatz");
        });

    static void Field(object target, string name, object value) => target.GetType().GetField(name, Any).SetValue(target, value);

    static object Invoke(string name, object[] args) => typeof(Fernlicht).GetMethod(name, Any).Invoke(game, args);
}
