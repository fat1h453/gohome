using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Prüfung: Arme am Roboterrumpf, Abbruchknopf, Klima mit Elfen, Laserpistole, hungriger Inuit.
// Aufruf: -executeMethod FernGear.CheckFeedbackAlone, ohne -nographics. Mit FERN_OUT entstehen Bilder.
public static partial class FernGear
{
    public static void CheckFeedbackAlone()
    {
        Action restore = FernCheck.BackupSave();
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        int wrong = 0;
        void Expect(bool good, string message)
        {
            if (good)
                return;
            wrong++;
            Debug.Log("FernFeedback: FEHLER " + message);
        }
        void Keep(string name, Texture2D image)
        {
            if (!string.IsNullOrEmpty(target))
                File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        void Shot(string name)
        {
            Pixels(320, 200);
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            Keep(name, image);
        }
        try
        {
            if (!string.IsNullOrEmpty(target))
                Directory.CreateDirectory(target);
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernFeedback").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            var meshes = (System.Collections.IDictionary)Get("meshes");
            foreach (string id in new[] { "cancelBase", "cancelCap", "head2Hungry" })
                Expect(meshes.Contains(id), "Modell fehlt: " + id);

            // Arme bei jeder Aktion im Figureneditor
            OpenEditor();
            Set("botClock", 1f);
            void Run(string what, float seconds)
            {
                Set("botArmDepth", 0f);
                Set("botArmRaw", 0f);
                for (float t = 0; t < seconds; t += .04f)
                {
                    Call("TickCapsule", .04f);
                    Draws();
                }
                float depth = (float)Get("botArmDepth"),
                    raw = (float)Get("botArmRaw");
                Debug.Log($"FernFeedback: Arm {what}: ohne Ausweichen {raw:0.000} m, mit {depth:0.000} m");
                if (depth > 0)
                    Debug.Log("FernFeedback: " + Get("botArmWorst"));
                Expect(depth < .06f, $"Arm steckt {depth:0.00} m im Rumpf ({what})");
            }
            foreach (int gender in new[] { 0, 1 })
            {
                Set("characterGender", gender);
                Set("characterBeard", 1);
                Set("portrait", false);
                Run("Ruhe " + gender, 3);
                for (int part = 0; part < 4; part++)
                {
                    Set("turnAngle", 0f);
                    Call("PaintBot", part, new Color(.2f, .55f, .95f));
                    Run($"Farbe {part} {gender}", 2.6f);
                }
                foreach (int kind in new[] { 0, 1 })
                {
                    Call("StartBarber", kind, 0, true, 0);
                    Run($"Friseur {kind} {gender}", 2.6f);
                }
            }
            Call("StartBarber", 0, 0, true, 0);
            for (int i = 0; i < 20; i++)
            {
                Call("TickCapsule", .04f);
                Draws();
            }
            Shot("arme_friseur");
            Set("barberTime", 99f);
            Call("PaintBot", 0, new Color(.95f, .45f, .25f));
            for (int i = 0; i < 20; i++)
            {
                Call("TickCapsule", .04f);
                Draws();
            }
            Shot("arme_farbe");

            // Abbruchknopf in seinen Zuständen
            string[] states = { "knopf_ruhe", "knopf_maus", "knopf_frage" };
            for (int state = 0; state < states.Length; state++)
            {
                Set("cancelLook", state);
                Call("TickCancelModel");
                var image = (RenderTexture)Get("cancelImage");
                Expect(image != null, "Abbruchknopf ohne Bild");
                if (image == null)
                    break;
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = image;
                var copy = new Texture2D(image.width, image.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
                copy.Apply();
                RenderTexture.active = before;
                Color middle = copy.GetPixel(image.width / 2, image.height / 2);
                Expect(middle.a > .5f && middle.r > middle.g * 1.5f, "die Mitte der Taste ist nicht rot: " + middle);
                Keep(states[state], copy);
            }

            // Elfen: Im Winterbiom bleibt der gewöhnliche Klimaschaden
            Set("characterEditorOpen", false);
            Set("state", 1);
            Call("Spawn");
            bool found = false;
            for (float a = -300; a <= 300 && !found; a += 10)
                for (float c = -300; c <= 300 && !found; c += 10)
                    if ((int)Call("Zone", a, c) == 3) // BiomeSnow
                    {
                        Set("x", a);
                        Set("z", c);
                        found = true;
                    }
            Expect(found, "kein Winterbiom gefunden");
            float Loss(float warmth, bool coat)
            {
                Set("coat", coat);
                Set("elfWarmth", warmth);
                Set("nearestFire", -1);
                Set("guardTime", 0f);
                Set("life", 80f);
                Call("Climate", 1f);
                return 80 - (float)Get("life");
            }
            float exposure = (float)Tune("exposure");
            Expect(Mathf.Abs(Loss(1, true) - (float)Tune("elfClimate") * exposure) < .01f, "mit Elfen falscher Klimaschaden");
            Expect(Mathf.Abs(Loss(0, true) - (float)Tune("insulated") * exposure) < .01f, "ohne Elfen falscher Klimaschaden");
            Expect((float)Tune("elfClimate") == (float)Tune("jungle"), "Klimaschaden mit Elfen weicht vom Dschungel ab");

            // Laserpistole
            var clips = (System.Collections.IDictionary)Get("clips");
            Expect(clips.Contains("laserShot"), "kein Laserklang");
            int shots = (int)Get("laserShots");
            Call("LaserShot", 1f);
            Expect((int)Get("laserShots") == shots + 1, "der Laser schießt stumm");

            // Hunger: Er fasst sich beim Knurren an den Bauch
            Set("stage", 0);
            Set("inuitJailed", false);
            Set("inuitBedtime", false);
            Set("dialog", 0);
            Set("growlAt", (float)Get("clock") - 1);
            Expect((float)Call("BellyAche") > .9f, "beim Knurren fasst er sich nicht an den Bauch");
            Expect((bool)Property("HungryFace"), "kein hungriges Gesicht");
            // Bild: der Inuit von vorne, mitten im Magenkrampf
            Set("state", 1);
            float hostX = (float)Get("nx"),
                hostZ = (float)Get("nz"),
                face = (float)Call("H", hostX, hostZ);
            Stand(hostX, hostZ - 3.2f);
            Set("yaw", 0f);
            Set("pitch", .1f);
            Play(90);
            Set("dialog", 0);
            Set("growlAt", (float)Get("clock") - 1);
            Set("yaw", Mathf.Atan2(hostX - (float)Get("x"), hostZ - (float)Get("z")));
            Set("guardYaw", Mathf.Atan2((float)Get("x") - hostX, (float)Get("z") - hostZ));
            Set("guardBlend", 0f);
            Set("hideFigure", true);
            Set("life", 100f);
            Set("coat", true);
            Set("cameraReach", 1f);
            Tune("distance", .6f);
            Tune("shoulderOffset", 0f);
            Shot("inuit_hunger");
            Set("growlAt", -99f);
            Shot("inuit_ruhig");
            Set("hideFigure", false);
            Set("growlAt", -99f);
            Expect((float)Call("BellyAche") == 0, "ohne Knurren bleibt die Hand am Bauch");

            Expect((float)Tune("flightDetail") >= (float)Tune("flightSight"), "im Flug schaltet die Detailstufe noch um");
        }
        catch (Exception e)
        {
            wrong++;
            Debug.Log("FernFeedback: FEHLER " + e);
        }
        finally
        {
            restore();
        }
        Debug.Log(wrong == 0 ? "FernFeedback: BESTANDEN" : $"FernFeedback: {wrong} FEHLER");
    }

    static void Tune(string name, float value) => cfg.GetType().GetField(name).SetValue(cfg, value);

    static object Tune(string name) => cfg.GetType().GetField(name).GetValue(cfg);

}
