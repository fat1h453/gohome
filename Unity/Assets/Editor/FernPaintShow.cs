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
            Set("characterGender", 0);
            Set("characterHairStyle", 0);
            // Wie im Spiel: Das Terminal ist längst ausgefahren
            for (int i = 0; i < 100; i++)
                Call("TickCapsule", .02f);
            Keep("farbe_0_ruhe");
            // Hautfarbe: Dose holen, sprühen, zurückziehen
            Call("ApplyColor", 0, new Color(.95f, .45f, .25f));
            float[] times = { .06f, .16f, .28f, .45f, .65f, .75f, .95f, 1.15f, 1.35f, 1.44f, 1.54f, 1.8f };
            float now = 0;
            foreach (float at in times)
            {
                while (now < at)
                {
                    Call("TickCapsule", .02f);
                    now += .02f;
                }
                Keep("farbe_t" + at.ToString("0.00").Replace(",", "."));
                if (at == .75f)
                    LogPaintPlacement();
            }
            // Plattform gedreht, Haarfarbe sprühen: Beine und untere Kugel dürfen sich nicht durchdringen
            Set("turnAngle", 1.2f);
            Call("ApplyColor", 1, new Color(.7f, .45f, .95f));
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
            // Rucksack, Bart und Schuhe: drei, zwei und eine Dose
            foreach (var (part, name, tone) in new[] { (2, "pack", new Color(.9f, .8f, .3f)), (3, "bart", new Color(.8f, .3f, 0)), (4, "schuh", new Color(0, .6f, 0)) })
            {
                Set("characterBeard", 1);
                Set("turnAngle", 0f);
                Call("ApplyColor", part, tone);
                for (float t = 0; t < .9f; t += .02f)
                    Call("TickCapsule", .02f);
                Keep("dosen_" + name);
                for (float t = 0; t < 1.5f; t += .02f)
                    Call("TickCapsule", .02f);
                Keep("fertig_" + name);
            }
            // Farbkreis offen
            Call("OpenPicker", 0, new Vector2(400, 200));
            Set("pickerSince", -10f);
            Keep("farbkreis");
            Call("ClosePicker");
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
