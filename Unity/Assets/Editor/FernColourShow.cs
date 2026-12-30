using System;
using System.IO;
using UnityEngine;

// Bilder zur Prüfung der Dosenfarben: jede Farbe auf Haut, Haare und Rückenteil, Bild im Spray-Moment.
// Aufruf: -executeMethod FernGear.ShowColoursAlone mit Umgebungsvariable FERN_OUT (Zielordner), ohne -nographics.
public static partial class FernGear
{
    public static void ShowColoursAlone()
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
            game = new GameObject("FernColours").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            OpenEditor();
            Set("botClock", 1f);
            Set("previewWinter", false);
            Set("characterGender", 0);
            Set("characterHairStyle", 0);
            Call("TickCapsule", .02f);
            // Vier Farben, je ein Teil: Haut, Haare, Rückenteil
            Color[] colours =
            {
                new Color(.95f, .45f, .25f),
                new Color(.2f, .45f, .95f),
                new Color(.35f, .85f, .4f),
                new Color(.85f, .25f, .75f),
            };
            string[] parts = { "haut", "haare", "rueckenteil" };
            for (int part = 0; part < parts.Length; part++)
            for (int c = 0; c < colours.Length; c++)
            {
                Call("PaintBot", part, colours[c]);
                float now = 0;
                while (now < .7f)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("farbe_" + parts[part] + "_" + c);
                // Pause, damit die Dose vor dem nächsten Teil zurückgezogen ist
                now = 0;
                while (now < 2f)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
            }
            Debug.Log("FernColours: Bilder fertig");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
