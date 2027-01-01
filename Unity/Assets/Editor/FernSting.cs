using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// KI-Plan 19 bis 23 aus dem laufenden Spiel: Stachel der Biene, Aufheben und Kombinieren, Seil unter dem Rucksack,
/// Bläschen zur Nase, Spielzeit. Aufruf über -executeMethod FernHolo.Sting und so weiter, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    /// <summary>Ein Bild wie in Update mit allen Tasten.</summary>
    static void GameFrame(float side = 0, float ahead = 0, bool run = false, bool low = false, bool leap = false, bool use = false, bool tap = false, float dx = 0)
    {
        Call("HideBetween");
        Call("InputFrame", side, ahead, dx, 0f, run, low, leap, use, tap, tap, false);
        Call("Tick", 1f / 60);
        Call("ShowBetween", (float)Get("accum") * 90);
    }

    static Vector3 Me => new Vector3((float)Get("x"), (float)Get("y"), (float)Get("z"));

    /// <summary>Stellt die Figur im Abstand gap hinter (back = 1) oder vor die Biene, Blick zu ihr.</summary>
    static void ToBee(float gap, float back)
    {
        Call("HideBetween");
        Set("beePresent", true);
        Set("beeHealth", 1f);
        Set("beeBorn", -99f);
        Set("struckTime", -1f);
        Set("flee", 0f);
        Set("sneak", true);
        Call("Swarm", 0f);
        Set("flee", 0f);
        float turn = (float)Get("beeAngle"),
            a = (float)Get("beeX") - back * gap * Mathf.Sin(turn),
            c = (float)Get("beeZ") - back * gap * Mathf.Cos(turn);
        Call("WarpTo", a, c, 0);
        float look = back > 0 ? turn : turn + Mathf.PI;
        Set("yaw", look);
        Set("dir", look);
        Set("fade", 0f);
        Set("invul", 9999f);
        Set("life", 80f);
        Set("flee", 0f);
        Set("beeAttackCooldown", 5f);
        Set("attack", 0f);
        Set("delay", 0f);
    }

    static void NoGear()
    {
        Set("ropes", 0);
        Set("stinger", false);
        Set("stingDropped", false);
        Set("struckTime", -1f);
        Set("stage", 0);
        Set("laser", false);
        Set("rod", false);
        Set("coat", false);
        ((IList)Get("stowFlights")).Clear();
        Call("CancelFusion");
    }

    /// <summary>19 und 20: Anschleichen, Schlag, Flucht, ein Stachel, Aufheben, Kombinieren, Greifhaken.</summary>
    public static void Sting() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            foreach (object e in (IList)Get("creatures"))
                Put(e, "health", 0f);

            // E ist wirkungslos
            NoGear();
            ToBee(1.8f, 1);
            for (int i = 0; i < 20; i++)
                GameFrame(low: true, use: i == 8);
            Expect(!(bool)Get("stinger") && !(bool)Get("stingDropped") && (bool)Get("beePresent"), "19 E entnimmt nichts mehr");
            Expect((int)Get("action") == 0, "19 kein Hinweis auf E an der Biene");

            // Aufrecht, von vorne und zu weit weg: kein Stachel
            foreach (var (name, gap, back, low) in new[] { ("aufrecht", 1.8f, 1f, false), ("von vorne", 1.8f, -1f, true), ("zu weit weg", 3.2f, 1f, true) })
            {
                NoGear();
                ToBee(gap, back);
                for (int i = 0; i < 30; i++)
                    GameFrame(low: low, tap: i == 4);
                Expect(!(bool)Get("stingDropped") && !(bool)Get("stinger") && (bool)Get("beePresent"), "19 kein Stachel: " + name);
                if (name != "zu weit weg")
                    Expect((float)Get("flee") > 0, $"19 {name}: die Biene fliegt weg und kommt wieder");
            }

            // Angeschlichen: der ganze Ablauf mit der Spielkamera und von der Seite
            NoGear();
            ToBee(1.8f, 1);
            var game1 = new List<Color32[]>();
            var side1 = new List<Color32[]>();
            var bee = new Vector3((float)Get("beeX"), (float)Get("beeY"), (float)Get("beeZ"));
            float yaw = (float)Get("yaw");
            int drops = 0;
            bool lay = false;
            float far = 0;
            for (int i = 0; i < 260; i++)
            {
                GameFrame(low: i < 60, tap: i == 10);
                bool lies = (bool)Get("stingDropped");
                if (lies && !lay)
                    drops++;
                lay = lies;
                if ((float)Get("struckTime") >= 0)
                    far = Mathf.Max(far, ((Vector3)Get("struckAt") - Me).magnitude);
                if (i == 8 || i >= 14 && i < 80 && i % 6 == 0 || i == 100 || i == 130 || i == 170)
                {
                    NoLook();
                    game1.Add(Render(i == 24 ? "19_treffer" : i == 60 ? "19_flucht" : i == 130 ? "19_stachel" : null));
                    Vector3 at = Vector3.Lerp(Me + Vector3.up, bee, .6f);
                    LookFrom(at + new Vector3(Mathf.Cos(yaw), .25f, -Mathf.Sin(yaw)) * 3.4f, at);
                    side1.Add(Render(i == 20 ? "19_seite_treffer" : i == 32 ? "19_seite_faellt" : null));
                    // Biene aus der Nähe
                    if ((float)Get("struckTime") >= 0 && (i == 20 || i == 26 || i == 44 || i == 56))
                    {
                        var now = (Vector3)Get("struckAt");
                        LookFrom(now + new Vector3(1.6f, .5f, 1.2f), now);
                        Render("19_biene_" + i);
                    }
                }
                else
                    Flush();
            }
            NoLook();
            Sheet("19_spielkamera", game1);
            Sheet("19_seite", side1);
            Expect(drops == 1, $"19 genau ein Stachel fällt ({drops})");
            Expect(far > 15 && !(bool)Get("beePresent"), $"19 die Biene fliegt weg, zuletzt {far:0} m");
            Expect(!(bool)Get("stinger"), "19 der Stachel liegt noch, die Figur steht daneben");

            // Speichern und Laden
            var spot = (Vector3)Get("stingDrop");
            Call("HideBetween");
            Call("StoreMoment");
            Set("stingDropped", false);
            Call("RestoreMoment");
            Expect((bool)Get("stingDropped") && ((Vector3)Get("stingDrop") - spot).magnitude < .01f, "19 der Stachel übersteht Speichern und Laden");
            string kept = PlayerPrefs.GetString("fernlicht.session");
            PlayerPrefs.SetString("fernlicht.session", kept.Replace("\"stingDropped\":true,", ""));
            Call("RestoreMoment");
            Expect(!(bool)Get("stingDropped"), "19 ein alter Spielstand ohne das Feld lädt ohne Stachel");
            PlayerPrefs.SetString("fernlicht.session", kept);
            Call("RestoreMoment");

            // Kommt sie wieder, hat sie keinen Stachel und verliert keinen zweiten
            ToBee(1.8f, 1);
            for (int i = 0; i < 30; i++)
                GameFrame(low: true, tap: i == 4);
            Expect(((Vector3)Get("stingDrop") - spot).magnitude < .01f && (float)Get("struckTime") < 0, "19 die Biene ohne Stachel verliert keinen zweiten");
            LookFrom(new Vector3((float)Get("beeX") + 1.4f, (float)Get("beeY") + .4f, (float)Get("beeZ") + 1.4f), new Vector3((float)Get("beeX"), (float)Get("beeY"), (float)Get("beeZ")));
            Render("19_biene_ohne_stachel");
            NoLook();

            // Aufheben durch Berühren
            Call("WarpTo", spot.x - 3 * Mathf.Sin(yaw), spot.z - 3 * Mathf.Cos(yaw), 0);
            Set("yaw", yaw);
            Set("dir", yaw);
            var pick = new List<Color32[]>();
            bool stowed = false;
            for (int i = 0, since = -1; i < 300 && since < 70; i++)
            {
                GameFrame(ahead: (bool)Get("stinger") ? 0 : 1);
                if ((bool)Get("stinger"))
                    since++;
                stowed |= (bool)Call("Stowing", "sting");
                if (since < 0 ? i % 14 == 6 : since % 7 == 0)
                    pick.Add(Render(since == 14 ? "20_aufheben" : null));
                else
                    Flush();
            }
            Sheet("20_aufheben", pick);
            Expect((bool)Get("stinger") && !(bool)Get("stingDropped") && stowed, "20 der Stachel wird durch Berühren aufgehoben und fliegt zum Rückengerät");
            Expect(!(bool)Prop("HasGrapple"), "20 ohne Seil noch kein Greifhaken");
            // Mit Seil entsteht der Greifhaken, auch in umgekehrter Reihenfolge
            Call("TakeRope");
            Expect((bool)Prop("HasGrapple") && (string)Get("fuseItem") == "grapple", "20 Seil nach Stachel: Greifhaken");
            NoGear();
            Call("TakeRope");
            Set("stingDrop", Me);
            Set("stingDropped", true);
            Call("TakeSting");
            Expect((bool)Prop("HasGrapple") && (string)Get("fuseItem") == "grapple", "20 Stachel nach Seil: Greifhaken");

            // Endphase
            foreach (float day in new[] { 1f, 0f })
            {
                Set("dayMode", day > 0 ? 1 : 2);
                Set("daylight", day);
                Stand(4, -8, .5f);
                NoGear();
                Set("ropes", 3);
                Set("stinger", true);
                Call("StartFusion", "rope", "sting", "grapple", null);
                var end = new List<Color32[]>();
                float last = -1;
                int frames = 0;
                while (Get("fuseItem") != null && frames++ < 900)
                {
                    GameFrame();
                    float at = (float)Get("fuseTime") + (float)Get("fuseEnd");
                    if (at >= .78f && at - last > .055f && end.Count < 20)
                    {
                        last = at;
                        end.Add(Render(at > 1.8f && at < 1.87f ? $"20_ende_{day:0}" : at > 1.25f && at < 1.31f ? $"20_knoten_{day:0}" : null));
                    }
                    else
                        Flush();
                }
                Expect(end.Count > 12 && frames < 900, $"20 Endphase endet von selbst nach {frames / 60f:0.0} s");
                for (int i = 0; i < 70; i++)
                {
                    GameFrame();
                    if (i % 12 == 6 && end.Count < 24)
                        end.Add(Render());
                    else
                        Flush();
                }
                Sheet($"20_kombinieren_{day:0}", end);
                Expect(!(bool)Call("Fusing", "grapple"), "20 der Greifhaken kommt am Rückengerät an");
            }
            Set("dayMode", 1);
            Set("daylight", 1f);

            // Wurf in der Wüste: in der Hand, im Flug, am Anker
            object from = Call("Anchor", 0),
                to = Call("Anchor", 1);
            Call("WarpTo", (float)Of(from, "x"), (float)Of(from, "z"), 0);
            Set("y", Of(from, "y"));
            float course = Mathf.Atan2((float)Of(to, "x") - (float)Get("x"), (float)Of(to, "z") - (float)Get("z"));
            Set("yaw", course);
            Set("dir", course);
            for (int i = 0; i < 20; i++)
                GameFrame();
            Set("yaw", course);
            Call("HideBetween");
            Call("Nearby");
            Call("Tether");
            Expect((float)Get("grapple") > 0, "20 der Greifhaken fliegt los");
            var shot = new List<Color32[]>();
            for (int i = 0; i < 90 && (float)Get("grapple") > 0; i++)
            {
                GameFrame();
                if (i < 24 && i % 3 == 0 || i % 12 == 0)
                {
                    NoLook();
                    shot.Add(Render(i == 15 ? "20_wurf" : null));
                    Vector3 right = new Vector3(Mathf.Cos(course), .2f, -Mathf.Sin(course)),
                        mid = Me + Vector3.up * 1.2f;
                    LookFrom(mid + right * 2.6f, mid + new Vector3(Mathf.Sin(course), 0, Mathf.Cos(course)) * .5f);
                    if (i <= 3)
                    {
                        Vector3 hand = ((Vector3[])Get("ropeHands"))[1];
                        LookFrom(hand + right * .85f + Vector3.up * .32f, hand + new Vector3(Mathf.Sin(course), 0, Mathf.Cos(course)) * .2f);
                    }
                    shot.Add(Render(i == 3 ? "20_hand" : i == 0 ? "20_griff" : null));
                    if (i > 20)
                    {
                        var anchor = (Vector3)Prop("HookPlace");
                        LookFrom(anchor + right * 2.2f, anchor);
                        shot.Add(Render(i == 21 || i == 24 ? "20_anker" : null));
                    }
                }
                else
                    Flush();
            }
            NoLook();
            Sheet("20_wurf", shot);
        });

    // ---------------------------------------------------------------- 21 · Seil unter dem Rucksack

    /// <summary>
    /// Tiefste Überschneidung der Punkte von Seil und Haken mit Beinen, Armen und Jacke in m. Negativ ist der kleinste
    /// Abstand, -9 heißt: nichts gemessen.
    /// </summary>
    static float RopeClip(Dictionary<string, Matrix4x4> drawn, out string where)
    {
        var meshes = (Dictionary<string, Mesh>)Get("meshes");
        where = "";
        float worst = -9;
        foreach (var body in drawn)
        {
            if (!body.Key.Contains("thigh") && !body.Key.Contains("shin") && !body.Key.Contains("jacket") && !body.Key.Contains("fore") && !body.Key.Contains("upper"))
                continue;
            string id = body.Key.Split('#')[0];
            // Der Körperteil als Säule aus Scheiben: größter Radius je Höhe und Richtung
            const int slabs = 24, rays = 24;
            var points = meshes[id].vertices;
            Bounds box = meshes[id].bounds;
            var reach = new float[slabs, rays];
            foreach (Vector3 p in points)
            {
                int s = Mathf.Clamp((int)((p.y - box.min.y) / box.size.y * slabs), 0, slabs - 1),
                    r = (int)(Mathf.Repeat(Mathf.Atan2(p.x - box.center.x, p.z - box.center.z) / 6.2832f, 1) * rays) % rays;
                reach[s, r] = Mathf.Max(reach[s, r], new Vector2(p.x - box.center.x, p.z - box.center.z).magnitude);
            }
            foreach (string part in new[] { "packRope", "packHook" })
            {
                if (!drawn.TryGetValue(part, out Matrix4x4 m))
                    continue;
                Matrix4x4 into = body.Value.inverse * m;
                foreach (Vector3 v in meshes[part].vertices)
                {
                    Vector3 p = into.MultiplyPoint3x4(v);
                    if (p.y < box.min.y || p.y > box.max.y)
                        continue;
                    int s = Mathf.Clamp((int)((p.y - box.min.y) / box.size.y * slabs), 0, slabs - 1),
                        r = (int)(Mathf.Repeat(Mathf.Atan2(p.x - box.center.x, p.z - box.center.z) / 6.2832f, 1) * rays) % rays;
                    float deep = reach[s, r] - new Vector2(p.x - box.center.x, p.z - box.center.z).magnitude;
                    if (deep > worst)
                        (worst, where) = (deep, part + " in " + id);
                }
            }
        }
        return worst;
    }

    static Dictionary<string, Matrix4x4> Drawn(Func<Color32[]> render, out Color32[] picture)
    {
        var drawn = new Dictionary<string, Matrix4x4>();
        Action<string, Matrix4x4> take = (id, m) =>
        {
            if (id.StartsWith("new") || id.Contains("jacket") || id.StartsWith("pack") || id.StartsWith("n_"))
                drawn[drawn.ContainsKey(id) ? id + "#" : id] = m;
        };
        var probe = typeof(Fernlicht).GetField("drawProbe", Any);
        probe.SetValue(null, take);
        picture = render();
        probe.SetValue(null, null);
        return drawn;
    }

    public static void PackRope() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            foreach (string list in new[] { "props", "decor" })
                ((IList)Get(list)).Clear();
            foreach (object e in (IList)Get("creatures"))
                Put(e, "health", 0f);
            foreach (bool coat in new[] { false, true })
            {
                NoGear();
                Set("ropes", 3);
                Set("stinger", true);
                Set("stage", 3);
                Set("coat", coat);
                Set("boots", true);
                Set("bananaOwned", true);
                string suit = coat ? "anzug" : "kleidung";
                // Gegenprobe: Ein absichtlich in den Körper geschobenes Seil muss auffallen
                Call("HideBetween");
                Stand(6, -14, 0);
                Put(cfg, "packRopeFront", .22f);
                GameFrame();
                float wrong = RopeClip(Drawn(() => { Flush(); return null; }, out _), out string found);
                Put(cfg, "packRopeFront", 0f);
                Expect(wrong > .03f, $"21 {suit} Gegenprobe, 22 cm nach vorn: Überschneidung {wrong * 100:0.0} cm, {found}");
                foreach (string way in new[] { "stehen", "gehen", "rennen", "springen", "boost", "ducken", "schleichen", "kurven" })
                {
                    Call("HideBetween");
                    Stand(6, -14, 0);
                    Set("sprintSkillLevel", 5);
                    var shots = new List<Color32[]>();
                    float worst = -9;
                    string where = "";
                    int count = way == "boost" ? 150 : 110;
                    for (int i = 0; i < count; i++)
                    {
                        bool still = way == "stehen" || way == "ducken";
                        GameFrame(
                            way == "kurven" ? Mathf.Sin(i * .1f) : 0,
                            still ? 0 : 1,
                            way == "rennen" || way == "boost" || way == "kurven",
                            way == "ducken" || way == "schleichen",
                            way == "springen" && i % 50 == 20 || way == "boost" && (i == 20 || (bool)Get("grounded") && i > 40 && i % 2 == 0),
                            dx: way == "kurven" ? .04f * Mathf.Sin(i * .13f) : 0
                        );
                        Set("life", 80f);
                        if (i < 30)
                        {
                            Flush();
                            continue;
                        }
                        float face = (float)Get("bodyFace");
                        Vector3 back = new Vector3(-Mathf.Sin(face), .1f, -Mathf.Cos(face)),
                            right = new Vector3(Mathf.Cos(face), .1f, -Mathf.Sin(face)),
                            at = Me + Vector3.up * .95f;
                        int turn = (i - 30) % 20 == 0 ? (i - 30) / 20 % 4 : -1;
                        if (turn >= 0 && shots.Count < 12)
                            foreach (var (view, eye) in new[] { ("hinten", back), ("links", -right + .2f * Vector3.up), ("rechts", right) })
                            {
                                LookFrom(at + eye * 2, at);
                                string name = shots.Count < 3 && !coat || shots.Count == 0 ? $"21_{suit}_{way}_{view}" : null;
                                shots.Add(Render(name));
                            }
                        LookFrom(at + back * 2, at);
                        Vector2Int full = size;
                        var drawn = Drawn(() => { Flush(); return null; }, out _);
                        size = full;
                        float deep = RopeClip(drawn, out string spot);
                        if (deep > worst)
                            (worst, where) = (deep, $"{spot}, Bild {i}");
                    }
                    Sheet($"21_{suit}_{way}", shots);
                    Expect(worst > -1 && worst < .012f, $"21 {suit} {way}: {(worst > 0 ? "Überschneidung" : "Abstand mindestens")} {Mathf.Abs(worst) * 100:0.0} cm, {where}");
                }
            }
            NoLook();

            // Sitzen im Iglu, Rückengerät in den Händen, Greifhaken unterwegs, nur Seil
            NoGear();
            Set("ropes", 3);
            Set("stinger", true);
            var rest = new List<Color32[]>();
            Stand(6, -14, .6f);
            for (int i = 0; i < 40; i++)
                GameFrame();
            Call("Toggle");
            for (int i = 0; i < 90; i++)
            {
                Call("TickMenuRide", 1f / 60);
                if (i % 9 == 0)
                    rest.Add(Render(i == 45 ? "21_menue" : null, true));
                else
                    Flush();
            }
            Sheet("21_menue", rest);
        });

    /// <summary>21: Sitzen im Iglu und auf dem Motorrad mit Seil und Haken.</summary>
    public static void RopeSeats() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            Set("dayMode", 1);
            Set("daylight", 1f);
            Set("coat", true);
            Set("ropes", 3);
            Set("stinger", true);
            Set("bananaOwned", true);
            Call("JumpToEnding", 1);
            Call("WarpTo", (float)Prop("IglooX"), (float)Prop("IglooZ") + 3, 0);
            Call("StartVisit");
            var shots = new List<Color32[]>();
            for (int i = 0; i < 90 * 12 && !(bool)Prop("Visiting"); i++)
                Sim(1f / 90);
            Sim(7);
            Vector3 at = Me + Vector3.up * .9f;
            float face = (float)Get("bodyFace");
            Flush();
            for (int i = 0; i < 4; i++)
            {
                float turn = (float)Get("bodyFace") + (i + 1) * 1.25f;
                at = ((Matrix4x4)Get("torsoMatrix")).GetColumn(3);
                LookFrom(at + new Vector3(Mathf.Sin(turn), .25f, Mathf.Cos(turn)) * 1.25f, at + Vector3.up * .1f);
                shots.Add(Render("21_iglu_" + i));
            }
            Sheet("21_iglu", shots);
            shots.Clear();
            Put(cfg, "yardStrip", 0f);
            Put(cfg, "cityParade", 0f);
            Call("ChapterJump", 17);
            Sim(3);
            Set("ropes", 3);
            Set("stinger", true);
            ToCity(0, 40, 9);
            for (int i = 0; i < 40; i++)
            {
                LiveFrame(0, .5f);
                Flush();
            }
            foreach (Vector3 eye in new[] { new Vector3(1.9f, 1.3f, -.3f), new Vector3(-1.9f, 1.3f, -.3f), new Vector3(1.3f, 1.9f, -1.6f), new Vector3(0, 2.2f, -2.4f) })
            {
                BikeView(eye, 1.05f);
                shots.Add(Render("21_motorrad_" + shots.Count));
            }
            Set("rideHold", 6);
            for (int i = 0; i < 36; i++)
            {
                LiveFrame(0, 0);
                Flush();
            }
            BikeView(new Vector3(1.9f, 1.3f, -.3f), 1.05f);
            Render("21_bremse");
            Set("rideHold", 0);
            Set("friendSeat", 0f);
            foreach (Vector3 eye in new[] { new Vector3(1.9f, 1.3f, -.3f), new Vector3(-1.4f, 1.3f, -1.2f) })
            {
                BikeView(eye, 1.05f);
                shots.Add(Render("21_motorrad_" + shots.Count));
            }
            Sheet("21_motorrad", shots);
            NoLook();
            Expect((bool)Prop("RopeStowed"), "21 das Seil war in allen Bildern dabei");
        });

    // ---------------------------------------------------------------- 22 · Bläschen zur Nase

    public static void Nose() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            foreach (object e in (IList)Get("creatures"))
                Put(e, "health", 0f);
            object fire = ((IList)Get("fires"))[0];
            var spot = new Vector3((float)Of(fire, "x"), (float)Of(fire, "y"), (float)Of(fire, "z"));
            Vector3 way = new Vector3(-spot.x, 0, -spot.z).normalized;
            foreach (bool calm in new[] { false, true })
            {
                Set("mild", calm);
                float worst = 0,
                    apart = 0;
                int arrived = 0,
                    most = 0,
                    orb = 0;
                var shots = new List<Color32[]>();
                for (int turn = 0; turn < 8; turn++)
                {
                    Call("HideBetween");
                    Call("WarpTo", spot.x + way.x * 2.4f, spot.z + way.z * 2.4f, 0);
                    Set("fade", 0f);
                    ((IList)Get("noseBubbles")).Clear();
                    float look = turn * Mathf.PI / 4;
                    bool walks = turn % 2 == 1;
                    var parts = new Dictionary<object, Vector3>();
                    for (int i = 0; i < 150; i++)
                    {
                        Set("yaw", look);
                        if (!walks)
                            Set("dir", look);
                        Set("life", 30f);
                        // Im Gehen kreist die Figur um den Kanister
                        GameFrame(walks ? 1 : 0, 0);
                        if (walks)
                            look -= .012f;
                        Flush();
                        var list = (IList)Get("noseBubbles");
                        most = Mathf.Max(most, list.Count);
                        var nose = ((Matrix4x4)Get("landHeadMatrix")).MultiplyPoint3x4(new Vector3(0, -.044f, .206f));
                        foreach (object b in list)
                        {
                            float part = (float)Of(b, "part");
                            var here = (Vector3)Call("NoseBubbleAt", b, Mathf.Min(1, part));
                            if (part > .985f)
                            {
                                arrived++;
                                worst = Mathf.Max(worst, ((Vector3)Call("NoseBubbleAt", b, 1f) - nose).magnitude);
                                apart = Mathf.Max(apart, (here - nose).magnitude);
                            }
                        }
                        foreach (object f in (IList)Get("motes"))
                            if ((string)Of(f, "id") == "airBubble" && (float)Of(f, "ttl") > 0)
                                orb++;
                        if (i == 100 || i == 130)
                        {
                            float face = (float)Get("bodyFace") + .9f;
                            LookFrom(nose + new Vector3(Mathf.Sin(face), .15f, Mathf.Cos(face)) * (i == 100 ? 1.5f : 3), nose);
                            shots.Add(Render(turn < 5 && !calm ? $"22_{turn}_{i}" : null));
                            NoLook();
                            if (turn >= 2 && turn <= 4 && i == 130)
                                Render($"22_spielkamera_{turn}_{(calm ? "ruhig" : "normal")}");
                        }
                    }
                }
                Sheet(calm ? "22_ruhig" : "22_normal", shots);
                Expect(arrived > 20 && worst < .005f, $"22 {(calm ? "reduziert" : "normal")}: {arrived} Ankünfte, Ende höchstens {worst * 100:0.0} cm neben der Nase, letztes Bild {apart * 100:0.0} cm davor");
                Expect(orb > 20, $"22 {(calm ? "reduziert" : "normal")}: Bläschen an der HP-Kugel weiter da ({orb}), höchstens {most} unterwegs");
            }
            Set("mild", false);
        });

    // ---------------------------------------------------------------- 23 · Spielzeit

    public static void PlayTime() =>
        Play(() =>
        {
            float Total()
            {
                float sum = 0;
                foreach (float s in (float[])Get("playSeconds"))
                    sum += s;
                return sum;
            }
            void Count(float seconds)
            {
                for (int i = 0; i < seconds * 60; i++)
                    Call("CountPlayTime", 1f / 60);
            }
            Call("LoadPlayTime", false);
            Set("state", 0);
            Count(2);
            Expect(Total() == 0, "23 im Figureneditor steht 0");
            Call("BeginFromCharacterEditor");
            bool zero = true,
                hits = false;
            float after = 0;
            for (int i = 0; i < 60 * 9 && (int)Get("state") != 1; i++)
            {
                Call("CountPlayTime", 1f / 60);
                Call("Tick", 1f / 60);
                if ((float)Get("sceneTime") < 3.5f && !hits)
                    zero &= Total() == 0;
                else
                    hits = true;
                after = Total();
            }
            Expect(zero && after > 1.5f && after < 3, $"23 vor dem Aufschlag 0, beim Aufwachen {after:0.0} s");
            Count(5);
            float now = Total();
            Expect(Mathf.Abs(now - after - 5) < .1f, "23 zählt im Spiel");
            Call("Pause");
            Count(5);
            Expect(Total() == now, "23 Pause zählt nicht");
            Call("Pause");
            Set("debugOpen", true);
            Count(5);
            Expect(Total() == now, "23 Debug-Menü zählt nicht");
            Set("debugOpen", false);
            Call("SaveSession");
            Array.Clear((float[])Get("playSeconds"), 0, 6);
            Call("LoadPlayTime", true);
            Expect(Mathf.Abs(Total() - now) < .01f, $"23 nach dem Laden wieder {now:0.0} s");
            Count(3);
            Expect(Total() > now + 2.9f, "23 zählt nach dem Laden weiter");
            for (int i = 0; i < 6; i++)
                PlayerPrefs.DeleteKey("fernlicht.playTime." + i);
            Call("LoadSession", true);
            Expect(Total() == 0 && (bool)Get("sessionStored"), "23 ein alter Spielstand ohne Spielzeit lädt und beginnt bei 0");
            ((float[])Get("playSeconds"))[0] = 3723;
            // Anzeige und Knopf im Debug-Menü
            var pages = (string[])typeof(Fernlicht).GetField("ToolPages", Any).GetValue(null);
            Set("state", 1);
            foreach (string page in new[] { "Play Time", "Bee Sting", "Rope on Pack", "Gear", "Breathing Canisters" })
            {
                if (!(bool)Get("debugOpen"))
                    Call("OpenTools");
                Call("OpenToolPage", Array.IndexOf(pages, page));
                Render(null, true);
                Render("menue_" + page.Replace(" ", ""), true);
            }
            Call("ResetPlayTime");
            Expect(Total() == 0 && !PlayerPrefs.HasKey("fernlicht.playTime.0"), "23 Reset play time setzt auf 0");
            Call("CloseTools");
        });
}
