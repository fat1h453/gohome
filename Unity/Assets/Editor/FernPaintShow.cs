using System;
using System.IO;
using UnityEngine;

// Bilder zur Sichtprüfung: Farbdose am Roboter in mehreren Momenten und Porträtfahrt hin und zurück.
// Aufruf: -executeMethod FernGear.ShowPaintAlone mit Umgebungsvariable FERN_OUT (Zielordner), ohne -nographics.
public static partial class FernGear
{
    /// <summary>Protokolliert, wo die Dose und die Hand beim Sprühen gezeichnet werden, und wie groß das Dosenmodell ist.</summary>
    static void LogPaintPlacement()
    {
        var found = new System.Collections.Generic.Dictionary<string, Matrix4x4>();
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            if (id == "sprayCan" || id == "armHand" || id == "botShell")
                found[id] = at;
        };
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        Draws();
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        foreach (var pair in found)
            Debug.Log("FernPaint: " + pair.Key + " bei " + pair.Value.GetColumn(3) + ", Skala " + pair.Value.lossyScale);
        if (found.ContainsKey("sprayCan"))
            Debug.Log("FernPaint: Modellgröße sprayCan " + ((Mesh)((System.Collections.IDictionary)Get("meshes"))["sprayCan"]).bounds);
        Debug.Log("FernPaint: Hauptkamera bei " + new Vector3((float)Get("cx"), (float)Get("cy"), (float)Get("cz")));
    }

    public static void ShowPaintAlone()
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
            game = new GameObject("FernPaint").AddComponent<Fernlicht>();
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
            Keep("farbe_0_ruhe");
            // Hautfarbe: Dose holen, sprühen, zurückziehen
            Call("PaintBot", 0, new Color(.95f, .45f, .25f));
            float[] times = { .15f, .4f, .7f, .95f, 1.3f, 1.8f };
            float now = 0;
            foreach (float at in times)
            {
                while (now < at)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("farbe_t" + at.ToString("0.00").Replace(",", "."));
                if (at == .7f)
                    LogPaintPlacement();
            }
            // Plattform gedreht, Haarfarbe sprühen: Beine und untere Kugel dürfen sich nicht durchdringen
            Set("turnAngle", 1.2f);
            Call("PaintBot", 1, new Color(.2f, .45f, .95f));
            now = 0;
            foreach (float at in new[] { .5f, .8f, 1.1f })
            {
                while (now < at)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("drehung_haar_t" + at.ToString("0.0").Replace(",", "."));
            }
            Set("turnAngle", 0f);
            // Porträt: die Figur rennt zur Kamera, bei Full Body zurück
            Set("portrait", true);
            now = 0;
            foreach (float at in new[] { .3f, .8f, 1.6f, 3f })
            {
                while (now < at)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("porträt_t" + at.ToString("0.0").Replace(",", "."));
            }
            Set("portrait", false);
            now = 0;
            foreach (float at in new[] { .3f, .8f, 1.6f, 3f })
            {
                while (now < at)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("fullbody_t" + at.ToString("0.0").Replace(",", "."));
            }
            Debug.Log("FernPaint: Bilder fertig");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
