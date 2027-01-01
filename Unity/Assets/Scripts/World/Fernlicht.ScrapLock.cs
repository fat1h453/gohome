using System.Collections.Generic;
using UnityEngine;

// Schleuse mit Fließband in der Nische gegenüber der Arenastraße: Ein Kolben pumpt Schrottcontainer aus dem Keller hoch, die
// Türen öffnen, der Container gleitet aufs Band und verschwindet hinter dem Gummivorhang. Die Wracks darin leben noch: Sie
// blinzeln, zucken, schauen dem Motorrad nach und rufen. Maße: mds/STADTPLAN.md, Modelle: Blender/build_city_fun.py.
// Regler: Debug-Seite "Scrap Lock". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float lockBeat = 7; // s je Container
        public float lockPace = .45f; // m/s
        public float lockTwitch = 1;
        public float lockCallEvery = 7; // s
        public float lockCallReach = 26; // m
        public float lockCallVolume = .5f;
        public float lockText = 1; // Rufe auch als Text
        public float lockVolume = .5f;
    }

    IEnumerable<Tool> LockTools()
    {
        const string page = "Scrap Lock";
        yield return Cfg(page, nameof(Tuning.lockBeat), "Pumps up a container every", "s", 3.5f, 25);
        yield return Cfg(page, nameof(Tuning.lockPace), "Conveyor speed", "m/s", .1f, 1.5f);
        yield return Cfg(page, nameof(Tuning.lockTwitch), "Wrecks: twitching", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.lockCallEvery), "Wrecks: call every", "s", 2, 60);
        yield return Cfg(page, nameof(Tuning.lockCallReach), "Wrecks: heard within", "m", 5, 80);
        yield return Cfg(page, nameof(Tuning.lockCallVolume), "Wrecks: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.lockText), "Wrecks: show what they say", "", 0, 1, whole: true);
        yield return Cfg(page, nameof(Tuning.lockVolume), "Pump and doors: volume", "x", 0, 1.5f);
    }

    static readonly Vector2 LockSpot = new Vector2(51.5f, 96);
    const float CrateLong = 2.5f, LockIn = 4.6f, LockOut = -6.05f, // Mitte des Containers beim Auflegen und hinter dem Vorhang
        BeltX = -1.5f, ChamberX = 3.5f, BeltHigh = 1;

    /// <summary>Augen der Wracks im Container, aus WRECK_EYES in build_city_fun.py.</summary>
    static readonly Vector3[][] WreckEyes =
    {
        new[] { new Vector3(-.98f, .72f, -.75f), new Vector3(-.98f, .72f, -.25f), new Vector3(-.7f, 1.28f, .35f), new Vector3(-.7f, 1.28f, .8f) },
        new[] { new Vector3(-.98f, .6f, .3f), new Vector3(-.98f, 1.05f, .3f), new Vector3(-.9f, 1.2f, -.65f) },
    };

    readonly List<Vector2> beltCrates = new List<Vector2>(); // x = Stelle auf dem Band, y = laufende Nummer
    float lockClock, // s im Takt
        beltWay, // gelaufener Weg des Bands
        lockCall;
    int lockNumber, lockCalls;
    float lockCryUntil;
    int lockCryOf;

    /// <summary>Takt, mindestens so lang, dass der Container davor weit genug weg ist.</summary>
    float LockBeat => Max(Mathf.Clamp(cfg.lockBeat, 3.5f, 25), (CrateLong + .5f) / Max(.1f, cfg.lockPace));

    void ResetLock()
    {
        beltCrates.Clear();
        (lockClock, lockCall, lockNumber) = (0, 3, 20);
        float gap = LockBeat * Max(.1f, cfg.lockPace);
        for (float z = LockIn - .25f * gap; z > LockOut; z -= gap)
            beltCrates.Add(new Vector2(z, lockNumber--));
        lockNumber = 20;
    }

    // Abschnitte des Takts: hochpumpen, Türen auf, schieben, Türen zu
    float LockRise => Between(lockClock / LockBeat, 0, .34f);
    float LockDoors => Between(lockClock / LockBeat, .34f, .43f) * (1 - Between(lockClock / LockBeat, .82f, .92f));
    float LockPush => Between(lockClock / LockBeat, .43f, .75f);

    void TickScrapLock(Vector2 me, float dt)
    {
        if (lockNumber == 0)
            ResetLock();
        float beat = LockBeat,
            was = lockClock / beat;
        lockClock += dt;
        float now = lockClock / beat,
            step = Max(.1f, cfg.lockPace) * dt;
        beltWay = Mathf.Repeat(beltWay + step, 1);
        for (int i = beltCrates.Count - 1; i >= 0; i--)
        {
            beltCrates[i] += Vector2.left * step;
            if (beltCrates[i].x < LockOut)
                beltCrates.RemoveAt(i);
        }
        bool Passes(float t) => was < t && now >= t;
        bool near = !onDeck && (LockSpot - me).sqrMagnitude * CityScale * CityScale < 40 * 40;
        if (near)
        {
            for (int k = 0; k < 3; k++)
                if (Passes(.02f + .11f * k))
                    LockSound("hiss", .8f, .7f);
            if (Passes(.34f) || Passes(.82f))
                LockSound("botServo", .8f, .7f);
            if (Passes(.75f))
                LockSound("magnetClang", .5f, .6f);
        }
        if (Passes(.75f))
            beltCrates.Add(new Vector2(LockIn, ++lockNumber));
        if (now >= 1)
            lockClock = 0;
        lockCall -= dt;
        if (lockCall > 0 || beltCrates.Count == 0)
            return;
        lockCall = Max(1, cfg.lockCallEvery) * (.7f + .6f * Scatter(++lockCalls * 5));
        // Der Container, der dem Motorrad am nächsten ist, ruft
        Vector2 best = beltCrates[0];
        foreach (Vector2 crate in beltCrates)
            if (crate.x > LockOut + 2.6f && Abs(LockSpot.y + crate.x - me.y) < Abs(LockSpot.y + best.x - me.y))
                best = crate;
        float gap = (new Vector2(LockSpot.x + BeltX, LockSpot.y + best.x) - me).magnitude * CityScale;
        if (onDeck || gap > cfg.lockCallReach)
            return;
        (lockCryOf, lockCryUntil) = ((int)best.y, clock + 1.2f);
        ErrandSound(lockCalls % 3 == 2 ? "knock" : "carWhine", cfg.lockCallVolume * (1 - .6f * gap / cfg.lockCallReach), new Vector3(LockSpot.x + BeltX, 1, LockSpot.y + best.x), .6f + .35f * Scatter(lockCalls * 3));
        if (cfg.lockText < .5f || gap > 16 || feedbackTimer > 0)
            return;
        string line = Txt("lock." + lockCalls % 5);
        if (!Blank(line))
            Feedback(line, 2.8f, true);
    }

    void LockSound(string id, float volume, float pitch) => ErrandSound(id, volume * cfg.lockVolume, new Vector3(LockSpot.x + 1, 2, LockSpot.y + LockIn), pitch);

    // ---------------------------------------------------------------- Darstellung

    void DrawScrapLock(Vector3 floor)
    {
        PoiPiece("lockHouse", floor, LockSpot.x, LockSpot.y, 0);
        Vector3 mid = floor + CitySpot(LockSpot.x, LockSpot.y);
        float away = Dist(mid.x - cx, mid.z - cz);
        if (away > 120 || !InView(mid.x, mid.z, 10) || lockNumber == 0)
            return;
        SignText(Txt("sign.lock"), CityPose(floor, LockSpot.x + 1.93f, LockSpot.y, 5.9f, -90), 5.6f, .7f, cfg.signTextSize);
        // Der Gurt: ganze Stücke laufen nach Süden, das letzte oben ist angeschnitten
        const float Top = 6.4f, Low = -7.2f;
        for (float z = Low - beltWay + 1; z < Top; z += 1)
        {
            float from = Max(Low, z),
                size = Min(Top, z + 1) - from;
            ExtraPiece("lockBelt", floor + CitySpot(LockSpot.x + BeltX, LockSpot.y + from, BeltHigh), Quaternion.identity, new Vector3(1, 1, size) * CityScale);
        }
        float open = 1.45f * Smooth01(LockDoors),
            rise = Smooth01(LockRise),
            push = Smooth01(LockPush);
        ExtraPiece("lockLeaf", floor + CitySpot(LockSpot.x + 2.07f, LockSpot.y + 3.1f - open, BeltHigh), Quaternion.identity, Vector3.one * CityScale);
        ExtraPiece("lockLeaf", floor + CitySpot(LockSpot.x + 2.07f, LockSpot.y + 6.1f + open, BeltHigh), Quaternion.identity, new Vector3(1, 1, -1) * CityScale);
        float stroke = LockRise > 0 && LockRise < 1 ? .5f - .5f * Cos(LockRise * 6 * Mathf.PI) : 0;
        CityPiece("lockPiston", floor, LockSpot.x + 1.7f, LockSpot.y + .5f, 2.2f - .9f * stroke, 0);
        bool close = away < cfg.placeDetail;
        // Im Keller, in der Kammer und beim Schieben
        if (LockPush < 1 && lockClock / LockBeat < .75f)
            DrawCrate(floor, Lerp(ChamberX, BeltX, push), Lerp(-.5f, BeltHigh, rise) + .01f, LockIn, lockNumber + 1, close);
        foreach (Vector2 crate in beltCrates)
            DrawCrate(floor, BeltX, BeltHigh + .04f, crate.x, (int)crate.y, close);
        if (!close)
            return;
        // Dampf an der Kammer, rotes Glimmen hinter dem Milchglas
        for (int i = 0; i < 3; i++)
        {
            float t = Mathf.Repeat(clock * .5f + i / 3f, 1);
            DrawGlow(floor + CitySpot(LockSpot.x + 1.6f - .8f * t, LockSpot.y + LockIn + 1.3f * (i - 1), 1.3f + 1.6f * t), .5f + t, .3f * LockDoors * (1 - t), new Color(.85f, .85f, .9f));
        }
        DrawGlow(floor + CitySpot(LockSpot.x + 1.7f, LockSpot.y + LockIn, 3.6f), .8f, LockDoors > 0 ? .5f + (flashes ? .4f * Sin(clock * 9) : 0) : .2f, new Color(1, .3f, .15f));
    }

    void DrawCrate(Vector3 floor, float a, float high, float c, int number, bool close)
    {
        int kind = number & 1;
        Vector3 at = floor + CitySpot(LockSpot.x + a, LockSpot.y + c, high);
        if (!InView(at.x, at.z, 3))
            return;
        Matrix4x4 box = Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * CityScale);
        Piece(close ? "lockCrate" : "lockCrate~", box);
        bool cries = clock < lockCryUntil && lockCryOf == number;
        // Zucken in kurzen Schüben, beim Rufen dauernd
        float fit = cries ? 1 : Sq(Sat(Sin(clock * (1.1f + .3f * Scatter(number)) + number * 2.3f) * 3 - 2)),
            shake = cfg.lockTwitch * (mild ? .25f : 1) * fit;
        Matrix4x4 wreck = box * Matrix4x4.TRS(
            new Vector3(0, .018f * Abs(Sin(clock * 31 + number)), .02f * Sin(clock * 37 + number)) * shake,
            Quaternion.Euler(1.3f * shake * Sin(clock * 29 + number), 0, 1.1f * shake * Sin(clock * 33 + number * 2)),
            new Vector3(.985f, .985f, .985f));
        Piece(kind == 0 ? close ? "lockWreckA" : "lockWreckA~" : close ? "lockWreckB" : "lockWreckB~", wreck);
        Vector3 bike_ = floor + bikeAt + Vector3.up * .9f;
        for (int i = 0; i < WreckEyes[kind].Length; i++)
        {
            Vector3 eye = WreckEyes[kind][i];
            Matrix4x4 socket = wreck * Matrix4x4.TRS(eye, Quaternion.Euler(0, -90, 0), Vector3.one);
            Vector3 aim = socket.inverse.MultiplyPoint3x4(bike_);
            float side = Mathf.Clamp(Atan2(aim.x, Max(.1f, aim.z)) * Mathf.Rad2Deg, -32, 32),
                up = Mathf.Clamp(Atan2(aim.y, Max(.4f, Dist(aim.x, aim.z))) * Mathf.Rad2Deg, -18, 22);
            int pair = kind == 1 && i == 2 || kind == 0 && i > 1 ? 7 : 0; // jedes Gesicht blinzelt für sich
            float beat = Mathf.Repeat(clock * .31f + Scatter(number * 5 + pair), 1),
                lid = Lerp(74, cries ? -16 : 6 + 10 * Sin(clock * .8f + number + pair), Sat(Abs(beat - .5f) * 40)); // müde, beim Rufen aufgerissen
            Piece("wreckEye", socket * Matrix4x4.Rotate(Quaternion.Euler(-up, side, 0)));
            Piece("wreckLid", socket * Matrix4x4.Rotate(Quaternion.Euler(lid, 0, 0)));
        }
    }

    void DrawLockTools()
    {
        ToolNote($"Container {lockNumber}, {beltCrates.Count} on the belt. The beat never gets shorter than the belt needs to clear the gate. The lines are on the page Texts, search for lock.");
        DrawGrid(
            ("Call now", false, () => lockCall = 0)
        );
    }
}
