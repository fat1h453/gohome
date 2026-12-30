using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Prüft Sitz im UFO, Fangnetz sowie Musik und Geräusche der Eiszelle. Einzeln und stumm im Batchmodus:
// -executeMethod FernGear.CheckCellAlone, Bilder: FernGear.Run mit FERN_ONLY=ufoSeat,cageNet
public static partial class FernGear
{
    public static void CheckCellAlone()
    {
        Action restore = FernCheck.BackupSave();
        int good = 0,
            bad = 0;
        void Require(bool fine, string description)
        {
            if (fine)
                good++;
            else
            {
                bad++;
                Debug.Log("FernCell: FEHLER " + description);
            }
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernCell").AddComponent<Fernlicht>();
            Call("Awake");
            cfg = Get("cfg");
            Set("characterEditorOpen", false);
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");
            Set("fade", 0f);
            ((IList)Get("props")).Clear();
            ((IList)Get("decor")).Clear();
            foreach (int gender in new[] { 0, 1 })
            {
                Set("characterGender", gender);
                CheckNet(Require, gender);
                CheckSeat(Require, gender);
            }
            CheckCellSound(Require);
            Debug.Log($"FernCell: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }

    static readonly Dictionary<string, Vector3[]> cellCorners = new Dictionary<string, Vector3[]>();

    /// <summary>Alle Eckpunkte der gezeichneten Spielfigur in der Welt, je Modell.</summary>
    static List<(string id, Vector3 at)> FigurePoints(Action<string, Matrix4x4> also = null)
    {
        var meshes = (IDictionary)Get("meshes");
        var points = new List<(string, Vector3)>();
        Action<string, Matrix4x4> probe = (id, at) =>
        {
            also?.Invoke(id, at);
            if (!(bool)Get("renderingPlayer") || !meshes.Contains(id))
                return;
            if (!cellCorners.TryGetValue(id, out Vector3[] own))
                cellCorners[id] = own = ((Mesh)meshes[id]).vertices;
            for (int i = 0; i < own.Length; i += 2)
                points.Add((id, at.MultiplyPoint3x4(own[i])));
        };
        typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, probe);
        try
        {
            Pixels(48, 32);
        }
        finally
        {
            typeof(Fernlicht).GetField("drawProbe", Any).SetValue(null, null);
        }
        return points;
    }

    const int NetRound = 24,
        NetTall = 12;

    static int NetBin(Vector3 p, out float far)
    {
        far = p.magnitude;
        int turn = (int)(Mathf.Repeat(Mathf.Atan2(p.z, p.x) / 6.2832f, 1) * NetRound) % NetRound,
            tall = Mathf.Clamp((int)((.5f - Mathf.Asin(Mathf.Clamp(p.y / Mathf.Max(.001f, far), -1, 1)) / 3.1416f) * NetTall), 0, NetTall - 1);
        return tall * NetRound + turn;
    }

    /// <summary>Kleinste Entfernung der Seile von der Netzmitte je Richtung. Lücken füllt der Nachbar.</summary>
    static float[] NetSkin(Vector3 middle)
    {
        var skin = new float[NetRound * NetTall];
        for (int i = 0; i < skin.Length; i++)
            skin[i] = 99;
        foreach (Vector3 rope in ((Mesh)((IDictionary)Get("meshes"))["harpoonNet"]).vertices)
        {
            int bin = NetBin(rope - middle, out float far);
            skin[bin] = Mathf.Min(skin[bin], far);
        }
        return skin;
    }

    static void CheckNet(Action<bool, string> require, int gender)
    {
        var middle = new Vector3(0, .45f, 0);
        float[] skin = NetSkin(middle);
        foreach (int part in new[] { 11, 13, 25 })
        {
            Call("JumpToStory", part == 25 ? 13 : part);
            if (part == 25)
            {
                Until(12, () => (int)Get("story") == 25);
                Until(1, () => false);
            }
            Set("shieldOwned", gender == 1); // einmal mit, einmal ohne Schildkröte
            for (int look = 0; look < 6; look++)
            {
                Play(look == 0 ? 170 : 40);
                Matrix4x4 net = default;
                var body = FigurePoints((id, at) =>
                {
                    if (id == "harpoonNet")
                        net = at;
                });
                string where = $"Abschnitt {Get("story")}, Figur {gender}, Blick {look}";
                if (net == default)
                {
                    require(false, "kein Netz gezeichnet: " + where);
                    continue;
                }
                Matrix4x4 inside = net.inverse;
                float worst = 0;
                string which = "";
                Vector3 low = Vector3.one * 99,
                    high = -low;
                foreach ((string id, Vector3 at) in body)
                {
                    Vector3 p = inside.MultiplyPoint3x4(at);
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                    float room = skin[NetBin(p - middle, out float far)];
                    if (room < 98 && far / room > worst)
                        (worst, which) = (far / room, id);
                }
                Debug.Log($"FernCell: Netz {where}: Körper {low:0.00} bis {high:0.00}, füllt {worst * 100:0} % ({which})");
                require(worst < 1, $"{which} ragt durch das Netz ({worst * 100:0} %): {where}");
                require(low.y > -.06f, $"die Figur liegt {-low.y:0.00} m unter dem Netzboden: {where}");
            }
        }
    }

    static void CheckSeat(Action<bool, string> require, int gender)
    {
        void Look(string where)
        {
            Matrix4x4 hull = (Matrix4x4)Call("BoardedHull"),
                inside = hull.inverse;
            var body = FigurePoints();
            Vector3 head = default,
                hip = default,
                foot = default;
            float floor = 99,
                roof = 0;
            string lowest = "";
            int heads = 0,
                hips = 0,
                feet = 0;
            foreach ((string id, Vector3 at) in body)
            {
                Vector3 p = inside.MultiplyPoint3x4(at);
                if (id.StartsWith("face"))
                    (head, heads) = (head + p, heads + 1);
                else if (id.StartsWith("newthigh"))
                    (hip, hips) = (hip + p, hips + 1);
                else if (id.StartsWith("newfoot"))
                    (foot, feet) = (foot + p, feet + 1);
                if (p.y < floor)
                    (floor, lowest) = (p.y, id);
                // Kuppel des UFOs: Halbmesser 2.1 am Boden, 1.17 an der Klappe in 1.95 m Höhe
                roof = Mathf.Max(roof, Mathf.Sqrt(p.x * p.x + p.z * p.z) / Mathf.Lerp(2.1f, 1.17f, Mathf.Pow(Mathf.Clamp01(p.y / 1.95f), 2)));
                roof = Mathf.Max(roof, p.y / 2.2f);
            }
            head /= Mathf.Max(1, heads);
            hip /= Mathf.Max(1, hips);
            foot /= Mathf.Max(1, feet);
            Debug.Log($"FernCell: Sitz {where}, Figur {gender}: Kopf {head:0.00}, Beine {hip:0.00}, Füße {foot:0.00}, tiefster Punkt {floor:0.00} ({lowest}), Kuppel {roof * 100:0} %");
            require(head.y < hip.y - .5f && hip.y < foot.y + .05f, "die Figur sitzt nicht kopfüber: " + where);
            require(foot.z > hip.z, "die Unterschenkel zeigen nicht nach vorne: " + where);
            require(floor > 0, $"{lowest} steckt {-floor:0.00} m im Boden des UFOs: {where}");
            require(roof < 1, "die Figur ragt aus der Kuppel: " + where);
        }
        Call("JumpToStory", 17);
        Play(30);
        WalkTo(0, -20, 4, true);
        require(Until(4, () => (int)Get("story") == 19), "der Sprung ins UFO gelingt nicht");
        Play(20);
        for (int i = 0; i < 5; i++)
        {
            Play(70);
            if ((int)Get("story") == 19)
                Look("Flug " + i);
        }
        Call("JumpToFall");
        for (int i = 0; i < 5; i++)
        {
            Play(100);
            if ((int)Get("story") == 24 && !(bool)Get("fallEnds"))
                Look("Absturz " + i);
        }
    }

    static void CheckCellSound(Action<bool, string> require)
    {
        foreach (string id in new[] { "musicWar", "musicTrumpets", "cellBoom0", "cellBoom1", "cellBoom2", "cellBurn", "musicSoar", "musicRescue", "cineBraam", "cineRise", "cineSwell", "heroGasp", "heroStrain", "heroAwe", "heroSigh", "heroGroan", "friendGasp", "friendStrain", "friendAwe", "friendSigh", "friendGroan" })
            require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);
        Call("ChapterJump", 12);
        Vector3 seat = Place("AudiencePoint");
        Call("WarpTo", seat.x, seat.z, 0);
        int scene = 0,
            hits = 0;
        var tunes = new Dictionary<int, HashSet<int>>();
        bool burnt = false,
            gap = false,
            early = false;
        require(
            Until(70, () =>
            {
                scene = (int)Get("courtScene");
                if (!tunes.TryGetValue(scene, out HashSet<int> heard))
                    tunes[scene] = heard = new HashSet<int>();
                heard.Add((int)Property("TuneNow"));
                bool burns = (bool)Property("CellBurns");
                gap |= burnt && !burns && scene < 8;
                early |= burns && scene < 5;
                burnt |= burns;
                if (scene == 5)
                {
                    hits = (int)Get("cellHits");
                    if ((int)Get("cellBooms") != hits)
                        require(false, $"{Get("cellBooms")} Explosionen nach {hits} Zusammenstößen");
                }
                return scene == 8;
            }),
            "die Zelle landet nicht"
        );
        bool Only(int part, int tune) => tunes.TryGetValue(part, out HashSet<int> heard) && heard.SetEquals(new[] { tune });
        require(Only(2, 3) && Only(3, 3) && Only(4, 3), "keine Kriegsmusik beim Zauber des Königs");
        require(Only(5, 4) && Only(6, 4), "keine Trompeten beim Flug durch das Universum");
        require(Only(8, 7), "bei der Bergung spielt nicht die Spannungsmusik");
        require(Until(40, () => (int)Get("courtScene") == 9) && (int)Property("TuneNow") == 5, "nach der Kopflandung spielt nicht die Westerngitarre");
        CheckCinema(require);
        require(hits == (int)Property("HitCount"), "die Zelle trifft nicht alle Himmelskörper");
        require((int)Get("cellBooms") == hits + 3, $"{Get("cellBooms")} statt {hits + 3} Explosionen bis zum Stillstand");
        require(burnt && !gap && !early, "die Brandgeräusche haben Lücken oder beginnen zu früh");
    }

    /// <summary>Kinobalken, Schnittfolge und Zeitlupe der Zellensequenz sowie des Drachenflugs.</summary>
    static void CheckCinema(Action<bool, string> require)
    {
        int last = 0;
        float journey = (float)Of(cfg, "podJourney"),
            hold = (float)Of(cfg, "cineHold"),
            since = 0;
        for (float t = 0; t < journey; t += .01f)
        {
            int shot = ((ValueTuple<int, float, float>)Call("SpaceShot", t)).Item1;
            if (shot == last)
                continue;
            require(shot == last + 1 && (last == 0 || t - since > hold - .03f), $"Schnitt {shot} im All nach {t - since:0.00} s");
            (last, since) = (shot, t);
        }
        require(last >= 4, $"nur {last} Schnitte im All");
        Call("JumpToStory", 3);
        var heard = new HashSet<int>();
        float slowest = 1;
        bool finite = true;
        require(
            Until(80, () =>
            {
                if ((int)Get("story") != 3)
                    return true;
                heard.Add((int)Property("TuneNow"));
                slowest = Mathf.Min(slowest, (float)Call("FlightTempo"));
                Call("CameraPose");
                Call("VoyageCamera");
                finite &= !float.IsNaN((float)Get("cx") + (float)Get("ang") + (float)Get("fov"));
                return false;
            }),
            "der Drachenflug endet nicht"
        );
        require(heard.SetEquals(new[] { 1, 6 }), "im Drachenflug fehlt die ruhige oder die epische Musik: " + string.Join(",", heard));
        require(slowest < .7f, "keine Zeitlupe beim Schlag des Eisdrachen");
        require(finite, "die Kamera im Drachenflug ist ungültig");
    }

    /// <summary>
    /// Misst im Flug bei jedem Schritt, ob ein Körperteil durch die Eishülle ragt, ob sich beide durchdringen und wie oft ihre
    /// Bewegung ruckt. Die Hülle ist konvex, ein Punkt liegt innen, wenn er hinter allen Flächen liegt.
    /// </summary>
    public static void CheckRidersAlone()
    {
        Action restore = FernCheck.BackupSave();
        int bad = 0;
        void Require(bool fine, string description)
        {
            if (!fine)
                bad++;
            Debug.Log("FernRiders: " + (fine ? "ok, " : "FEHLER ") + description);
        }
        try
        {
            GaitWorld("FernRiders");
            Set("characterEditorOpen", false);
            Set("state", 1);
            Call("Spawn");
            Set("fade", 0f);
            var meshes = (IDictionary)Get("meshes");
            Mesh shell = (Mesh)meshes["cellShell"];
            Vector3[] corner = shell.vertices;
            int[] face = shell.triangles;
            var planes = new List<(Vector3 n, float d)>();
            for (int i = 0; i < face.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(corner[face[i + 1]] - corner[face[i]], corner[face[i + 2]] - corner[face[i]]).normalized;
                float d = Vector3.Dot(n, corner[face[i]]);
                planes.Add(d < 0 ? (-n, -d) : (n, d));
            }
            float inner = 9;
            foreach (var (n, d) in planes)
                inner = Mathf.Min(inner, d);
            Debug.Log($"FernRiders: Innenkreis der Hülle {inner:0.000} im Maß der Zelle");
            var cornersOf = new Dictionary<string, Vector3[]>();
            foreach (bool dressed in new[] { true, false })
            {
                Set("coat", dressed);
                Call("ChapterJump", 13);
                float worst = -9,
                    near = 9,
                    shake = 0;
                string which = "";
                int step = 0,
                    flips = 0,
                    struck = 0,
                    hits = 0,
                    lastHit = -99,
                    outside = 0,
                    all = 0;
                var parts = new Dictionary<string, int>();
                var was = new Vector3[2];
                var pace = new Vector3[2];
                Until(40, () =>
                {
                    int scene = (int)Get("courtScene");
                    if (scene > 7)
                        return true;
                    if (scene < 5)
                        return false;
                    var at = (Vector3[])Get("occupant");
                    Quaternion back = Quaternion.Inverse((Quaternion)Property("RiderSpin"));
                    near = Mathf.Min(near, (at[0] - at[1]).magnitude);
                    if ((int)Get("cellHits") != hits)
                        (hits, lastHit) = ((int)Get("cellHits"), step);
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 here = back * at[i],
                            now = here - was[i];
                        // Ein Ruck: Die Bewegung kehrt sich von einem Schritt zum nächsten spürbar um
                        if (step > 2 && Vector3.Dot(now, pace[i]) < 0 && Mathf.Min(now.magnitude, pace[i].magnitude) > .004f)
                        {
                            // Kurz nach einem Zusammenstoß ist die Umkehr gewollt
                            if (step - lastHit < 14)
                                struck++;
                            else
                                flips++;
                        }
                        if (step > 2)
                            shake = Mathf.Max(shake, (now - pace[i]).magnitude);
                        (was[i], pace[i]) = (here, now);
                    }
                    if (step++ % 12 != 0)
                        return false;
                    Matrix4x4 inside = Matrix4x4.TRS((Vector3)Get("podCentre"), (Quaternion)Get("podTurn"), Vector3.one * (float)Property("PodScale")).inverse;
                    foreach (var (id, place, hero) in DrawnNow())
                    {
                        bool inuit = id is "body2" or "belly2" or "beak2" or "head2" or "upper2" or "fore2" or "thigh2" or "shin2";
                        if (!hero && !inuit || !(meshes[id] is Mesh mesh))
                            continue;
                        if (!cornersOf.TryGetValue(id, out Vector3[] own))
                            cornersOf[id] = own = mesh.vertices;
                        float most = -9;
                        for (int i = 0; i < own.Length; i += 5)
                        {
                            Vector3 p = inside.MultiplyPoint3x4(place.MultiplyPoint3x4(own[i]));
                            foreach (var (n, d) in planes)
                                most = Mathf.Max(most, Vector3.Dot(n, p) - d);
                        }
                        all++;
                        if (most > .02f)
                        {
                            outside++;
                            parts[id] = parts.TryGetValue(id, out int seen) ? seen + 1 : 1;
                        }
                        if (most > worst)
                            (worst, which) = (most, id);
                    }
                    return false;
                });
                string who = dressed ? "Schneeanzug" : "ohne Anzug";
                Debug.Log($"FernRiders: {who}: {all} Teile gemessen, {outside} ragen über 3 cm hinaus, {struck} Umkehrungen durch Zusammenstöße: " + string.Join(", ", parts));
                Require(worst < .06f, $"{who}: weitester Punkt {worst * 170:0.0} cm außerhalb der Hülle ({which})");
                Require(near > .9f, $"{who}: kleinster Abstand der beiden {near:0.00} m");
                Require(flips < 12, $"{who}: {flips} Rucke in {step} Schritten, größte Änderung {shake * 100:0.0} cm je Schritt");
            }
            // Zeichenaufwand des Universums mitten im Flug, nur die Zeit des Hauptprozessors
            Call("ChapterJump", 13);
            Until(40, () => (int)Get("courtScene") == 5 && (float)Get("courtClock") > 6);
            Pixels(1280, 800);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 60; i++)
                Call("DrawLivingSpace", (Vector3)Get("podCentre") + Vector3.back * 15);
            Debug.Log($"FernRiders: Das Universum kostet {watch.Elapsed.TotalMilliseconds / 60:0.00} ms je Bild auf diesem Rechner");
            Debug.Log(bad == 0 ? "FernRiders: BESTANDEN" : $"FernRiders: {bad} FEHLER");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }

    /// <summary>Einzelbilder der ganzen Sequenz vom Zauber bis zur Kopflandung und des Drachenflugs nach FERN_OUT.</summary>
    public static void ShowCinemaAlone()
    {
        string target = Environment.GetEnvironmentVariable("FERN_OUT");
        System.IO.Directory.CreateDirectory(target);
        Action restore = FernCheck.BackupSave();
        int number = 0;
        void Keep(string name)
        {
            var image = new Texture2D(640, 400, TextureFormat.RGB24, false);
            image.SetPixels(Pixels(640, 400));
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(target, $"{number++:000}_{name}.png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        try
        {
            GaitWorld("FernCinema");
            Set("characterEditorOpen", false);
            Set("state", 1);
            Call("Spawn");
            Set("fade", 0f);
            Call("ChapterJump", 13);
            for (int i = 0; i < 160 && (int)Get("courtScene") < 9; i++)
            {
                int scene = (int)Get("courtScene");
                Keep($"s{scene}_{(float)Get("courtClock"):00.0}");
                Play(scene == 4 || scene == 6 ? 25 : 60);
            }
            Call("JumpToStory", 3);
            for (int i = 0; i < 80 && (int)Get("story") == 3; i++)
            {
                Keep($"flug_{(float)Property("DuelPart") * 100:00}");
                Play(75);
            }
            Debug.Log("FernCinema: Bilder fertig, " + number);
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }

    static void ShowUfoSeat()
    {
        Call("JumpToStory", 17);
        Play(60);
        WalkTo(0, -20, 4, true);
        for (int i = 0; i < 5; i++)
        {
            Play(18);
            Own();
        }
        Play(60);
        Vector3 ship = (Vector3)((Matrix4x4)Call("BoardedHull")).GetColumn(3);
        foreach (float turn in new[] { 0, .8f, 1.6f, 2.6f, 3.14f, 4.4f })
            EyeAt(ship + Vector3.up * 1f, new Vector3(3.1f * Mathf.Sin(turn + .3f), .35f, 3.1f * Mathf.Cos(turn + .3f)));
        Play(300);
        Own();
        for (int i = 0; i < 4; i++)
        {
            Play(i == 0 ? 190 : 22);
            Own();
        }
        Call("JumpToFall");
        for (int i = 0; i < 4; i++)
        {
            Play(110);
            Own();
            ship = (Vector3)((Matrix4x4)Call("BoardedHull")).GetColumn(3);
            EyeAt(ship + Vector3.up * .8f, new Vector3(2.6f, .8f, 2.4f));
        }
    }

    static void ShowCageNet()
    {
        Call("JumpToStory", 11);
        foreach (int wait in new[] { 45, 20, 20, 15, 15, 20, 30, 120 })
        {
            Play(wait);
            Vector3 at = new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));
            EyeAt(at + Vector3.up * .6f, new Vector3(-3.4f, 1.6f, .8f));
        }
        Call("JumpToStory", 13);
        Play(120);
        Own();
        Until(12, () => (int)Get("story") == 25);
        Play(150);
        Own();
        var middle = (Vector3)((Matrix4x4)Call("NetPose", 1f)).GetColumn(3);
        foreach (Vector3 from in new[] { new Vector3(0, .8f, 2.6f), new Vector3(2.4f, .7f, .4f), new Vector3(-2.4f, .9f, 0), new Vector3(0, 1, -2.4f), new Vector3(.2f, 3, -.2f) })
            EyeAt(middle + Vector3.up * .45f, from);
    }
}
