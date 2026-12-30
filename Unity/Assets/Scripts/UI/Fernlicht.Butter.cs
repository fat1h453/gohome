using System.Collections.Generic;
using UnityEngine;

// Gimmick: Wählt man ein FPS-Limit ab 120, streicht die Figur vor dem Optionsmenü mit einem Messer über zarte Butter,
// darunter "Smooth as butter". Modelle: Blender/build_errands.py, Hand aus dem Menü. Regler: Debug-Seite "Butter".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float butterTime = 3; // s Animation
        public float butterStrokes = 2;
        public float butterText = 3.5f; // s Text
        public float butterVolume = .7f;
        public float butterSize = .42f; // Tellerbreite, Anteil der Tafelhöhe
    }

    const int ButterLimit = 120;
    const string ButterLive = "erButterLive";

    float butterClock = -1; // Sekunden seit dem Start, -1 = aus
    Vector3[] butterHard, butterSoft, butterNow;
    Color32[] butterHardPaint, butterSoftPaint, butterPaint;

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
        float stroke = Max(.2f, cfg.butterTime) / Max(1, Whole(cfg.butterStrokes));
        if (butterClock < cfg.butterTime && (before <= 0 || Whole(butterClock / stroke) != Whole(before / stroke)))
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
            float k = Sat((passed - butterHard[i].x) * 90);
            butterNow[i] = Vector3.Lerp(butterHard[i], butterSoft[i], k);
            butterPaint[i] = Color32.Lerp(butterHardPaint[i], butterSoftPaint[i], k);
        }
        live.vertices = butterNow;
        live.colors32 = butterPaint;
    }

    void DrawButter()
    {
        if (butterClock < 0 || butterClock > cfg.butterTime || !MenuProjected)
            return;
        float stroke = Max(.2f, cfg.butterTime) / Max(1, Whole(cfg.butterStrokes)),
            part = Mathf.Repeat(butterClock / stroke, 1),
            run = Smooth01(Sat(part / .75f)), // Strich, dann zurück durch die Luft
            x = part < .75f ? Lerp(-.075f, .075f, run) : Lerp(.075f, -.075f, Smooth01((part - .75f) / .25f)),
            lift = part < .75f ? 0 : .03f * Sin((part - .75f) * 4 * 3.141593f),
            passed = butterClock >= stroke * .75f ? 1 : x;
        ShapeButter(passed);
        float size = cfg.butterSize * menuTall / .21f,
            enter = Smooth01(Sat(butterClock * 5)) * Smooth01(Sat((cfg.butterTime - butterClock) * 5));
        Quaternion view = viewCamera.transform.rotation;
        Vector3 toViewer = -viewCamera.transform.forward;
        Matrix4x4 table = Matrix4x4.TRS(
            menuPlane.MultiplyPoint3x4(new Vector3(0, -.2f * menuTall, 0)) + toViewer * (.3f * menuTall),
            view * Quaternion.Euler(-32, 0, 0),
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
        if (part < .75f && x > -.04f)
            Piece("erButterCurl", table * Matrix4x4.TRS(new Vector3(x + .012f, .048f, 0), Quaternion.identity, Vector3.one * run));
        Matrix4x4 knife = table * Matrix4x4.TRS(
            new Vector3(x + .09f, .07f + lift, -.06f),
            // Klinge nach links hinten, der Arm kommt von rechts
            Quaternion.LookRotation(new Vector3(-.78f, -.1f, .62f), new Vector3(.68f, .5f, .45f)),
            Vector3.one
        );
        Piece("erKnife", knife);
        // Die Hand so ansetzen, dass der Griff in der Faust liegt
        KnifeHand(knife * Matrix4x4.Translate(new Vector3(.030f, .340f, -.030f)));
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
        var area = new Rect(0, ScreenH * .8f, ScreenW, ScreenH * .09f);
        float shadow = ScreenH * .004f;
        Write(new Rect(area.x + shadow, area.y + shadow, area.width, area.height), Txt("butter.smooth"), ScreenH * .05f / Max(.01f, uiScale), new Color(0, 0, 0, .8f * fade), TextAnchor.MiddleCenter, true);
        Write(area, Txt("butter.smooth"), ScreenH * .05f / Max(.01f, uiScale), new Color(1, .9f, .45f, fade), TextAnchor.MiddleCenter, true);
    }

    IEnumerable<Tool> ButterTools()
    {
        const string page = "Butter";
        yield return Cfg(page, nameof(Tuning.butterTime), "Spreading time", "s", 1, 8);
        yield return Cfg(page, nameof(Tuning.butterStrokes), "Strokes (tempo)", "", 1, 6, whole: true);
        yield return Cfg(page, nameof(Tuning.butterText), "Text shown for", "s", 1, 10);
        yield return Cfg(page, nameof(Tuning.butterVolume), "Volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.butterSize), "Plate size", "", .2f, .7f);
    }
}
