using System;
using System.IO;
using UnityEngine;

// Bilder zur Sichtprüfung des Figureneditors: Sprühen auf alle Teile, Friseur, Rasur, Laufen zur Nahaufnahme und Menü.
// Aufruf: -executeMethod FernGear.ShowEditorAlone mit Umgebungsvariable FERN_OUT (Zielordner), ohne -nographics.
public static partial class FernGear
{
    public static void ShowEditorAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        void Keep(string name)
        {
            Pixels(320, 200); // einmal zeichnen, damit die Lage von Kopf und Händen aktuell ist
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        float now = 0;
        void Step(float until)
        {
            while (now < until - .001f)
            {
                Call("TickCapsule", .02f);
                now += .02f;
            }
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernEditor").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            OpenEditor();
            Set("botClock", 1f);
            Set("characterGender", 0);
            Set("characterHairStyle", 1);
            Set("characterBeard", 1);
            Step(.3f);
            Keep("ruhe");
            // Sprühen: Haut, Haare, Rückenteil, Bart
            string[] parts = { "haut", "haar", "pack", "bart" };
            for (int part = 0; part < parts.Length; part++)
            {
                Set("turnAngle", 0f);
                Call("PaintBot", part, new Color(.2f, .55f, .95f));
                now = 0;
                foreach (float at in new[] { .2f, .8f })
                {
                    Step(at);
                    Keep("spruehen_" + parts[part] + "_" + (int)(at * 10));
                }
                Set("portrait", true);
                Set("portraitDash", 1f);
                Set("paintTime", .8f);
                Set("turnAngle", part == 2 ? 2.7f : 0f);
                Set("paintTurning", 0);
                Draws();
                Draws();
                Keep("spruehen_" + parts[part] + "_nah");
                Set("portrait", false);
                Set("portraitDash", 0f);
                Set("paintTime", 99f);
                Step(now + 1);
            }
            // Friseur und Rasur
            foreach (int kind in new[] { 0, 1 })
            {
                Set("turnAngle", 0f);
                Call("StartBarber", kind, 0, true, 0);
                now = 0;
                foreach (float at in new[] { .3f, .5f, .9f })
                {
                    Step(at);
                    Keep((kind == 0 ? "friseur_" : "rasur_") + (int)(at * 10));
                }
                Set("portrait", true);
                Set("portraitDash", 1f);
                foreach (float at in new[] { .4f, .8f })
                {
                    Set("barberTime", at);
                    Draws();
                    Draws();
                    Keep((kind == 0 ? "friseur_nah_" : "rasur_nah_") + (int)(at * 10));
                }
                Set("portrait", false);
                Set("portraitDash", 0f);
                Set("barberTime", 99f);
                Step(now + 1);
            }
            Set("turnAngle", 1.3f);
            Set("portrait", true);
            now = 0;
            foreach (float at in new[] { .25f, .45f, .65f })
            {
                Step(at);
                Keep("laufen_" + (int)(at * 100));
            }
            Set("portrait", false);
            now = 0;
            foreach (float at in new[] { .25f, .45f })
            {
                Step(at);
                Keep("zurueck_" + (int)(at * 100));
            }
            // Teleskop, Deckel, Schlag und die Szene am Hebel
            Set("portrait", false);
            Set("turnAngle", 0f);
            now = 0;
            Step(3);
            Keep("halterung");
            Set("portrait", true);
            now = 0;
            foreach (float at in new[] { .2f, .6f, .9f, 1.1f, 1.6f })
            {
                Step(at);
                Keep("teleskop_" + (int)(at * 10));
            }
            Call("PanScope", -10f);
            Keep("nah_schuhe");
            Call("PanScope", 10f);
            Keep("nah_haare");
            Set("portrait", false);
            now = 0;
            Step(3);
            Set("pickerPart", 0);
            now = 0;
            Step(.6f);
            Keep("deckel_offen");
            Set("pickerPart", -1);
            Step(1.2f);
            Keep("deckel_zu");
            Call("SmashButton");
            now = 0;
            foreach (float at in new[] { .04f, .1f, .16f })
            {
                Step(at);
                Keep("schlag_" + (int)(at * 100));
            }
            Step(2);
            Call("PullLever");
            float Mark(string name) => (float)Property(name);
            foreach (var (name, clock) in new[] { ("versuch", Mark("TriesFrom") + .08f), ("sprung", Mark("JumpFrom") + .3f), ("haengt", Mark("PullFrom") - .1f), ("gezogen", Mark("DropFrom") - .05f), ("zurueck_hebel", Mark("DropFrom") + .25f) })
            {
                Set("leverPulled", Time.unscaledTime - clock);
                Keep("hebel_" + name);
            }
            Debug.Log("FernEditor: Bilder fertig");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
