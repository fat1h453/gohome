using System;
using System.IO;
using UnityEngine;

// Bilder zur Sichtprüfung des Bartschalters im Figureneditor: Mann und Frau, Bart an und aus.
// Aufruf: -executeMethod FernGear.ShowBeardAlone mit Umgebungsvariable FERN_OUT (Zielordner), ohne -nographics.
public static partial class FernGear
{
    public static void ShowBeardAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        void Keep(string name)
        {
            var image = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(1280, 800));
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernBeard").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            OpenEditor();
            Set("botClock", 1f);
            Set("previewWinter", false);
            Set("characterHairStyle", 0);
            // Nahansicht: Die Figur steht im Roboter, die Kamera schaut auf den Kopf
            Set("portrait", true);
            foreach (int gender in new[] { 0, 1 })
            foreach (int beard in new[] { 0, 1 })
            {
                Set("characterGender", gender);
                Set("characterBeard", beard);
                float now = 0;
                while (now < 3f)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("bart_g" + gender + "_b" + beard);
            }
            Debug.Log("FernBeard: Bilder fertig");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
