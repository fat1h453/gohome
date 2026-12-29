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
        foreach (string id in new[] { "musicWar", "musicTrumpets", "cellBoom0", "cellBoom1", "cellBoom2", "cellBurn" })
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
        require(Only(8, 5), "nach der Landung spielt nicht die Westerngitarre");
        require(hits == (int)Property("HitCount"), "die Zelle trifft nicht alle Himmelskörper");
        require((int)Get("cellBooms") == hits + 3, $"{Get("cellBooms")} statt {hits + 3} Explosionen bis zum Stillstand");
        require(burnt && !gap && !early, "die Brandgeräusche haben Lücken oder beginnen zu früh");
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
