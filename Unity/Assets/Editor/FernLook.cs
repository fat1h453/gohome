using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Figureneditor: Abbilder, Schuhfarbe, keine Antenne, Werkzeugklänge. Dazu der Blick zur Erde, der nur zum Aufwachen gehört.
// Aufruf: -executeMethod FernGear.CheckLookAlone, ohne -nographics. Mit FERN_OUT entstehen Bilder zur Sichtprüfung.
public static partial class FernGear
{
    public static void CheckLookAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        Action restore = FernCheck.BackupSave();
        int good = 0,
            bad = 0;
        void Require(bool fine, string what)
        {
            if (fine)
                good++;
            else
                bad++;
            Debug.Log("FernLook: " + (fine ? "ok, " : "FEHLER ") + what);
        }
        void Keep(string name, int width, int height, Color[] pixels)
        {
            if (string.IsNullOrEmpty(target))
                return;
            Directory.CreateDirectory(target);
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.SetPixels(pixels);
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        try
        {
            GaitWorld("FernLook");
            Set("daylight", 1f);
            // Blick zur Erde: am Anfang ja, nach der Landung auf dem Schrottplatz nie
            void WakeUp() => typeof(Fernlicht).GetMethod("Wake", Any, null, Type.EmptyTypes, null).Invoke(game, null);
            bool Reaches(float seconds)
            {
                bool seen = false;
                for (int i = 0; i < seconds * 30; i++)
                {
                    for (int n = 0; n < 3; n++)
                        Call("Sim", 1f / 90);
                    Draws();
                    seen |= (int)Get("gesture") == 9 || (float)Get("earthCam") > 0;
                }
                return seen;
            }
            Set("characterEditorOpen", false);
            WakeUp();
            Require(!(bool)Get("skillStatsOpen"), "V-tistics bleibt beim Aufwachen zu");
            Reaches((float)Get("cfg").GetType().GetField("earthReachDelay").GetValue(Get("cfg")) + .3f);
            Require((int)Get("gesture") == 9 && !(bool)Get("skillStatsOpen"), "während des Blicks zur Erde bleibt V-tistics zu");
            void Walk() => Call("InputFrame", 0f, 1f, 0f, 0f, true, false, true, false, false, false, false);
            Walk();
            Require((float)Get("throttle") == 0 && !(bool)Get("jump") && !(bool)Get("fast"), "während des Blicks zur Erde bewegt sich nichts");
            Require(Reaches(4), "nach dem Absturz streckt die Figur die Hand zur Erde");
            Reaches(3);
            Require((bool)Get("skillStatsOpen"), "danach klappt V-tistics auf");
            Set("skillStatsOpen", false);
            Walk();
            Require((float)Get("throttle") == 1, "nach dem Blick zur Erde lässt sich die Figur bewegen");
            Call("InputFrame", 0f, 0f, 0f, 0f, false, false, false, false, false, false, false);
            Set("jump", false);
            WakeUp();
            Reaches(.3f);
            Require((float)Get("earthWait") > 0, "Geste steht beim Kapitelsprung noch an");
            Call("ChapterJump", 15);
            Set("earthWait", 1f); // wie ein liegen gebliebener Rest
            Until(20, () => (int)Get("courtScene") == 0);
            Require((bool)Property("InYard"), "Schrottplatz ist frei");
            Require(!Reaches(5), "auf dem Schrottplatz kein Blick zur Erde");

            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            UnityEngine.Object.DestroyImmediate(game.gameObject);
            GaitWorld("FernLook");
            Set("daylight", 1f);
            OpenEditor();
            Set("botClock", 1f);
            // Antenne
            foreach (bool owned in new[] { false, true })
            {
                Set("antennaOwned", owned);
                var ids = DrawnNow().Select(d => d.id).ToList();
                Require(ids.Any(id => id.StartsWith("newfoot")) && !ids.Any(id => id == "kitMastNew" || id == "newGearMast" || id == "kitGlowBeacon"), "keine Antenne im Editor, im Besitz: " + owned);
            }
            Set("antennaOwned", false);
            // Schuhe: jede Fassung bekommt die Farbe, auf der Insel wie im Editor
            var tones = (Color[])typeof(Fernlicht).GetField("ShoeColors", Any).GetValue(null);
            var meshes = (IDictionary)Get("meshes");
            var feet = (string[])typeof(Fernlicht).GetField("FootModels", Any).GetValue(null);
            // Auch im Winteranzug die normalen Schuhe
            Require(feet.All(n => n.TrimEnd('L').EndsWith("0")), "Winteranzug mit normalen Schuhen");
            Set("renderingPlayer", true);
            foreach (string id in feet.Distinct().SelectMany(n => new[] { n, "n_" + n }))
            {
                Set("characterShoes", 0);
                Require(Call("ShoeModel", id) == null, id + ": lila ist das Original");
                Set("characterShoes", 1);
                var painted = (Mesh)Call("ShoeModel", id);
                var plain = (Mesh)meshes[id];
                Require(painted && painted.name == id + "_t", $"neutrale Fassung für {id}");
                if (!painted)
                    continue;
                Require((painted.bounds.center - plain.bounds.center).magnitude < .004f && (painted.bounds.size - plain.bounds.size).magnitude < .008f, $"{painted.name} sitzt wie das Original");
                float tinted = painted.colors32.Count(k => k.a == 120) / (float)painted.vertexCount;
                Require(tinted > .04f, $"{painted.name}: {tinted:P0} der Punkte färbbar");
            }
            Set("renderingPlayer", false);
            // Im fertigen Spiel gibt Unity die Punkte aller übrigen Modelle frei, die Abbilder brauchen sie
            foreach (string id in new[] { "face00", "face10", "beardM", "beardF", "n_harness0", "n_newfoot00", "n_newfoot00_t", "locks00", "locks10", "locks20", "locks40", "locks50" })
                Require((bool)Call("Repainted", id), id + " bleibt im Spiel lesbar");
            // Speichern und Laden
            Set("characterShoes", 2);
            Call("SetCharacterAppearance");
            Call("SaveLook");
            Set("characterShoes", 1);
            Call("LoadLook");
            Require((int)Get("characterShoes") == 2 && PlayerPrefs.GetInt("fernlicht.characterShoes") == 2, "Schuhfarbe im Spielstand");
            // Mischung: nur die benötigten Kanäle, zusammen ergeben sie genau die Farbe
            foreach (var (want, needed) in new[] { (new Color32(200, 40, 0, 255), 2), (new Color32(0, 0, 90, 255), 1), (new Color32(250, 250, 250, 255), 3) })
            {
                int count = (int)Call("MixChannels", (Color)want);
                var channels = (int[])Get("mixChannels");
                var amounts = (float[])Get("mixAmounts");
                var sum = new Color(0, 0, 0, 1);
                for (int i = 0; i < count; i++)
                    sum[channels[i]] += amounts[i];
                Require(count == needed && ((Color32)sum).Equals(want), $"Mischung {want}: {count} Kanäle, Summe {(Color32)sum}");
            }
            // Farbkreis: Übernehmen färbt, schickt den Roboter los und steht im Spielstand
            Set("paintTime", 99f);
            Set("characterBeard", 1);
            foreach (int part in new[] { 0, 1, 2, 3, 4 })
            {
                Call("OpenPicker", part, Vector2.zero);
                Set("pickerHue", .6f);
                Set("pickerSat", .8f);
                Set("pickerValue", 0f); // unter der Mindesthelligkeit
                { Call("CommitPicker"); Call("ClosePicker"); }
                var now = (Color)Call("PartColor", part);
                Require(now.maxColorComponent > .05f && now.b > now.r && (int)Get("paintPart") == part && (float)Get("paintTime") == 0, $"Farbkreis Teil {part}: {now}");
            }
            int skin = (int)Get("skinRgb"),
                shoe = (int)Get("shoeRgb");
            Call("SaveLook");
            Set("skinRgb", -1);
            Set("shoeRgb", -1);
            Call("LoadLook");
            Require(skin >= 0 && (int)Get("skinRgb") == skin && (int)Get("shoeRgb") == shoe, "freie Farben im Spielstand");
            // Ein Stand von früher kennt nur die Indizes
            PlayerPrefs.SetString((string)typeof(Fernlicht).GetField("LookKey", Any).GetValue(null), "0,1,1,0,3,2,4,1");
            Call("LoadLook");
            Require((int)Get("skinRgb") == -1 && (int)Get("characterSkinTone") == 3, "alter Spielstand behält seine Farben");
            Call("ClearPartColors");
            Set("paintTime", 99f);
            foreach (string id in new[] { "editSpray", "editShake", "editSnip", "editComb", "editTrimmer", "editRazor" })
                Require(((IDictionary)Get("clips")).Contains(id), "Klang " + id);
            // Abläufe: jeder Klang kommt an die Reihe
            void Pass(float seconds)
            {
                for (float t = 0; t < seconds; t += 1 / 60f)
                    Call("TickCapsule", 1 / 60f);
            }
            Call("StartBarber", 0, 1, true, 0);
            Pass(.8f);
            Require((int)Get("barberSnips") > 2 && (int)Get("barberCombs") > 0, $"Schere {Get("barberSnips")}, Kamm {Get("barberCombs")} Züge");
            Pass(1);
            Call("StartBarber", 1, 1, true, 0);
            Pass(.4f);
            Require((float)Get("trimmerNext") > 0, "Trimmer brummt");
            Pass(.6f);
            Require((int)Get("barberShaves") > 2, $"Rasiermesser {Get("barberShaves")} Striche");
            Pass(1);
            // Bartfarbe wechseln: Friseur statt Dose, unter dem Schaum springt die Farbe um
            Set("characterBeard", 1);
            Set("characterBeardTone", 1);
            Set("paintTime", 99f);
            Call("ChooseBeard", 4);
            Require((bool)Property("Barbering") && (int)Get("barberKind") == 1 && (float)Get("paintTime") > 9, "Bartfarbe: Friseur arbeitet, keine Dose");
            Require((bool)Property("ShownBeard") && (int)Property("ShownBeardTone") == 1, "Bart zeigt zuerst die alte Farbe");
            Pass(.6f * (float)Property("BarberLength"));
            Draws();
            Keep("bartfarbe", 1280, 800, Pixels(1280, 800));
            Pass(.5f * (float)Property("BarberLength"));
            Require(!(bool)Property("Barbering") && (int)Property("ShownBeardTone") == 4, "danach die neue Farbe");
            Set("portrait", true);
            Call("PaintBot", 4, tones[2]);
            Require((bool)Get("portrait") && (float)Get("scopeView") < 1, "Schuhe: die Nahaufnahme schwenkt nach unten");
            Pass(.7f);
            Require((float)Get("sprayNext") > 0, "Dose zischt");
            Draws();
            Pass(.05f);
            Keep("schuhe_spruehen", 1280, 800, Pixels(1280, 800));
            Pass(3);
            // Bilder: Schuhfarben in beiden Anzügen
            foreach (bool winter in new[] { false, true })
                foreach (int tone in new[] { 0, 1, 2 })
                {
                    Set("coat", winter);
                    Set("characterShoes", tone);
                    Draws();
                    Keep($"schuhe_{(winter ? "winter" : "normal")}_{tone}", 1280, 800, Pixels(1280, 800));
                }
            // Abbilder: jedes Feld zeigt etwas, die leeren bleiben leer
            Set("characterGender", 0);
            Call("TickLookPictures");
            var atlas = (RenderTexture)Get("lookPictures");
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = atlas;
            var copy = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0);
            RenderTexture.active = before;
            Color[] all = copy.GetPixels();
            Keep("abbilder", atlas.width, atlas.height, all);
            int cells = atlas.width / atlas.height,
                n = atlas.height;
            for (int cell = 0; cell < cells; cell++)
            {
                int filled = 0,
                    rim = 0;
                for (int py = 0; py < n; py++)
                for (int px = 0; px < n; px++)
                    if (all[py * atlas.width + cell * n + px].a > .5f)
                    {
                        filled++;
                        if (px == 0 || py == 0 || px == n - 1 || py == n - 1)
                            rim++;
                    }
                float share = filled / (float)(n * n);
                // Der Schnauzer ist ein schmaler Streifen und füllt sein Feld nur wenig (Feld 10)
                Require(cell == 5 ? filled == 0 : share > (cell == 10 ? .06f : .1f) && rim == 0, $"Abbild {cell}: {share:P0} gefüllt, {rim} Punkte am Rand");
            }
            UnityEngine.Object.DestroyImmediate(copy);
            Debug.Log(bad == 0 ? $"FernLook: BESTANDEN, {good} Prüfungen" : $"FernLook: {bad} FEHLER");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
