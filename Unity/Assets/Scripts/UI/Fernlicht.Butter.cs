using System.Collections.Generic;
using UnityEngine;

// Gimmick: Wählt man ein FPS-Limit ab 120, streicht die Figur vor dem Optionsmenü mit einem Messer über zarte Butter,
// darunter "Smooth as butter". Modelle: Blender/build_errands.py, Hand aus dem Menü. Regler: Debug-Seite "Butter".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float butterTime = 1.55f; // s Animation
        public float butterSet = 1;
        public float butterSpread = 1;
        public float butterFinish = 1;
        public float butterDepth = .75f;
        public float butterShine = 1;
        public float butterText = 1.9f; // s Text
        public float butterVolume = .7f;
        public float butterSize = .42f; // Tellerbreite, Anteil der Tafelhöhe
    }

    const int ButterLimit = 120;
    const string ButterLive = "erButterLive";

    float butterClock = -1; // Sekunden seit dem Start, -1 = aus
    Vector3[] butterHard, butterSoft, butterNow;
    Color32[] butterHardPaint, butterSoftPaint, butterPaint;

    // Relative Geschwindigkeiten, normiert auf die eingestellte Gesamtdauer.
    (float contact, float end) ButterPhases()
    {
        float a = .24f / Max(.1f, cfg.butterSet),
            b = .49f / Max(.1f, cfg.butterSpread),
            c = .27f / Max(.1f, cfg.butterFinish);
        float unit = cfg.butterTime / (a + b + c);
        return (a * unit, (a + b) * unit);
    }

    void PlayButter()
    {
        butterClock = 0;
    }

    /// <summary>Läuft in echter Zeit, solange die Optionen offen sind.</summary>
    void TickButter(float dt)
    {
        if (butterClock < 0)
            return;
        float before = butterClock;
        butterClock += dt;
        float contact = ButterPhases().contact;
        if (before < contact && butterClock >= contact && butterClock <= cfg.butterTime)
        {
            if (!clips.ContainsKey("butterSwish"))
                clips["butterSwish"] = MakeClip("butterSwish", .7f, t =>
                    (Mathf.Repeat(Mathf.Sin(t * 12345.6f) * 4375.8f, 2) - 1) * .12f * Mathf.Sin(Mathf.PI * t / .7f)
                    + .14f * Mathf.Sin(6.2831853f * (330 * t + 140 * t * t)) * Mathf.Sin(Mathf.PI * t / .7f));
            Sound("butterSwish", cfg.butterVolume);
        }
        if (butterClock > Max(cfg.butterTime, cfg.butterText))
            butterClock = -1;
    }

    /// <summary>Butter, die unter der Klinge nachgibt: Punkte links der Klinge nehmen die gestrichene Form an.</summary>
    void ShapeButter(float passed)
    {
        if (!meshes.TryGetValue("erButter", out Mesh hard) || !meshes.TryGetValue("erButterSoft", out Mesh soft))
            return;
        if (!meshes.TryGetValue(ButterLive, out Mesh live) || !live)
        {
            (butterHard, butterSoft) = (hard.vertices, soft.vertices);
            (butterHardPaint, butterSoftPaint) = (hard.colors32, soft.colors32);
            if (butterHard.Length != butterSoft.Length)
                return;
            live = meshes[ButterLive] = Instantiate(hard);
            butterNow = (Vector3[])butterHard.Clone();
            butterPaint = (Color32[])butterHardPaint.Clone();
        }
        for (int i = 0; i < butterHard.Length; i++)
        {
            float k = cfg.butterDepth * Smooth01(Sat((passed - butterHard[i].x + .39f * butterHard[i].z + .006f) * 115));
            butterNow[i] = Vector3.Lerp(butterHard[i], butterSoft[i], k);
            butterPaint[i] = Color32.Lerp(butterHardPaint[i], butterSoftPaint[i], k);
        }
        live.vertices = butterNow;
        live.colors32 = butterPaint;
        live.RecalculateNormals();
    }

    void DrawButter()
    {
        if (butterClock < 0 || butterClock > cfg.butterTime || !MenuProjected)
            return;
        var (contact, end) = ButterPhases();
        float set = Smooth01(Sat(butterClock / contact)),
            run = Smooth01(Sat((butterClock - contact) / (end - contact))),
            finish = Smooth01(Sat((butterClock - end) / (cfg.butterTime - end))),
            x = Lerp(-.071f, .073f, run) - .013f * (1 - set) + .018f * finish,
            lift = .044f * (1 - set) + .054f * finish,
            cut = cfg.butterDepth * Smooth01(Sat(run * 5)) * (1 - Smooth01(Sat((run - .68f) * 4))),
            edge = .055f - .0165f * cut + lift;
        ShapeButter(x);
        float size = cfg.butterSize * menuTall / .21f,
            enter = Smooth01(Sat(butterClock / contact * 2)) * Smooth01(Sat((cfg.butterTime - butterClock) / (cfg.butterTime - end) * 2));
        if (enter <= 0) return;
        Quaternion view = viewCamera.transform.rotation;
        Vector3 toViewer = -viewCamera.transform.forward;
        Matrix4x4 table = Matrix4x4.TRS(
            menuPlane.MultiplyPoint3x4(new Vector3(0, -.2f * menuTall, 0)) + toViewer * (.3f * menuTall),
            view * Quaternion.Euler(-32, 0, 0) * Quaternion.Euler(0, -28, 0),
            Vector3.one * (size * enter)
        );
        Matrix4x4 before = parent;
        renderingPlayer = true;
        void Piece(string id, Matrix4x4 pose)
        {
            parent = pose;
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        Piece("erPlate", table);
        Piece(ButterLive, table * Matrix4x4.Translate(new Vector3(0, .009f, 0)));
        Vector3 contactPoint = new Vector3(x, edge, 0);
        Quaternion blade = Quaternion.Euler(0, -21.3f, 22 + 15 * (1 - set) - 14 * finish);
        Matrix4x4 knife = table * Matrix4x4.TRS(
            contactPoint - blade * new Vector3(0, -.0125f, .115f), blade, Vector3.one);
        Piece("erKnife", knife);
        float curl = Smooth01(Sat((run - .1f) * 1.4f)) * cfg.butterDepth;
        if (curl > 0)
        {
            Quaternion turn = Quaternion.Euler(0, -21.3f, 0);
            Vector3 centre = contactPoint + turn * new Vector3(.009f * curl, .020f * curl, 0);
            Quaternion spin = turn * Quaternion.Euler(0, 0, (mild ? -90 : -310) * run);
            Piece("erButterCurl", table * Matrix4x4.TRS(centre - spin * Vector3.up * (.0113f * curl),
                spin, new Vector3(curl, curl, Mathf.Sqrt(curl))));
        }
        float shine = flashes ? cfg.butterShine * Sin(run * Mathf.PI) : 0;
        if (shine > .001f)
            Piece("erGlint", knife * Matrix4x4.TRS(new Vector3(-.002f, .004f, .08f + .07f * run),
                Quaternion.Euler(0, 90, 0), Vector3.one * (.009f * shine)));
        // Die Hand so ansetzen, dass der Griff in der Faust liegt
        KnifeHand(knife * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, -98), Vector3.one * .64f)
            * Matrix4x4.Translate(new Vector3(.030f, .340f, -.030f)));
        renderingPlayer = false;
        parent = before;
    }

    static readonly float[][] KnifeBends =
    {
        new[] { 42f, 80f, 58f },
        new[] { 48f, 92f, 46f },
        new[] { 42f, 86f, 46f },
        new[] { 24f, 62f, 52f },
    };

    void KnifeHand(Matrix4x4 hand)
    {
        const float Grown = 1.17f;
        int look = characterGender * 2 + (coat ? 1 : 0);
        Vector3 Joint(Vector3 p) => new Vector3(p.x * Grown, -.262f + (p.y + .262f) * Grown, p.z * Grown);
        parent = hand;
        Part(UpperModels[look], 0, UpperArm, 0, 0, 0);
        Part(GripPalm[look], 0, 0, 0, 0, 0);
        void Bone(string model, Vector3 from, Vector3 way, float length, Vector3 nail, float thick)
        {
            way = way.normalized;
            nail = Vector3.ProjectOnPlane(nail, way).normalized;
            parent = hand * Matrix4x4.TRS(from, Quaternion.LookRotation(Vector3.Cross(nail, -way), -way), new Vector3(thick, length / .04f, thick));
            Put(model, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        for (int i = 0; i < 4; i++)
        {
            var (at, a, b, c) = i == 0 ? (new Vector3(.004f, -.325f, .034f), .040f, .027f, .025f) : CurlFingers[i - 1];
            Vector3 joint = Joint(at);
            float angle = 0;
            for (int k = 0; k < 3; k++)
            {
                angle += KnifeBends[i][k] * Mathf.Deg2Rad;
                float length = (k == 0 ? a : k == 1 ? b : c) * Grown;
                var way = new Vector3(-Sin(angle), -Cos(angle), 0);
                Bone(k == 2 ? PinchTip[look] : PinchSegment[look], joint, way, length, new Vector3(Cos(angle), -Sin(angle), 0), Grown);
                joint += way * length;
            }
        }
        Vector3 thumb = Joint(new Vector3(-.006f, -.285f, .034f)),
            first = new Vector3(-.707f, -.309f, .636f).normalized,
            second = new Vector3(-.355f, -.848f, .394f).normalized,
            thumbNail = new Vector3(-1, .1f, .35f);
        Bone(PinchSegment[look], thumb, first, .040f * Grown, thumbNail, Grown * 1.12f);
        Bone(PinchTip[look], thumb + first * (.040f * Grown), second, .036f * Grown, thumbNail, Grown * 1.12f);
    }

    void DrawButterText()
    {
        if (butterClock < 0 || butterClock > cfg.butterText || Event.current.type != EventType.Repaint)
            return;
        float fade = Sat(butterClock * 4) * Sat((cfg.butterText - butterClock) * 3);
        string label = Txt("butter.smooth");
        if (string.IsNullOrEmpty(label)) return;
        var area = new Rect(ScreenW * .25f, ScreenH * .24f, ScreenW * .5f, ScreenH * .105f);
        Fill(area, new Color(.075f, .05f, .025f, .96f * fade));
        float shadow = ScreenH * .004f;
        Write(new Rect(area.x + shadow, area.y + shadow, area.width, area.height), label, ScreenH * .05f / Max(.01f, uiScale), new Color(0, 0, 0, .8f * fade), TextAnchor.MiddleCenter, true);
        Write(area, label, ScreenH * .05f / Max(.01f, uiScale), new Color(1, .9f, .45f, fade), TextAnchor.MiddleCenter, true);
    }

    IEnumerable<Tool> ButterTools()
    {
        const string page = "Butter";
        yield return Cfg(page, nameof(Tuning.butterTime), "Spreading time", "s", 1, 8);
        yield return Cfg(page, nameof(Tuning.butterSet), "Approach speed", "x", .25f, 3);
        yield return Cfg(page, nameof(Tuning.butterSpread), "Stroke speed", "x", .25f, 3);
        yield return Cfg(page, nameof(Tuning.butterFinish), "Release speed", "x", .25f, 3);
        yield return Cfg(page, nameof(Tuning.butterDepth), "Cut depth", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.butterShine), "Blade glint", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.butterText), "Text shown for", "s", 1, 10);
        yield return Cfg(page, nameof(Tuning.butterVolume), "Volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.butterSize), "Plate size", "", .2f, .7f);
    }
}
