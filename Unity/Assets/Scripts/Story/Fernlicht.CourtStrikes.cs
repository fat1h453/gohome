using System.Collections.Generic;
using UnityEngine;

// Frosch-Barde und Dachs-Schmied: Der Frosch bewegt sich nur in Sprüngen und haut beidhändig die Gitarre auf den Kopf,
// der Schmied schlägt einen Uppercut mit dem Hammer, der die Figur auf der Stelle in die Höhe schickt.
// Regler: Debug-Seite "Castle Fight".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float frogHopLong = .9f; // m je Sprung
        public float frogHopHigh = .45f; // m
        public float frogHopPause = .28f; // s Hocke zwischen zwei Sprüngen
        public float frogSwing = 1; // Tempo des Hiebs
        public float strumVolume = .9f;
        public float upperHigh = 3.2f; // m
        public float upperTime = 1.3f; // s hinauf und zurück
        public float batVolume = 1;
    }

    IEnumerable<Tool> StrikeTools()
    {
        const string page = "Castle Fight";
        yield return Cfg(page, nameof(Tuning.frogHopLong), "Frog: hop length", "m", .3f, 2);
        yield return Cfg(page, nameof(Tuning.frogHopHigh), "Frog: hop height", "m", .1f, 1.2f);
        yield return Cfg(page, nameof(Tuning.frogHopPause), "Frog: pause between hops", "s", .05f, 1.5f);
        yield return Cfg(page, nameof(Tuning.frogSwing), "Frog: guitar swing speed", "x", .4f, 2.5f);
        yield return Cfg(page, nameof(Tuning.strumVolume), "Frog: guitar hit volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.upperHigh), "Uppercut: flight height", "m", .5f, 8);
        yield return Cfg(page, nameof(Tuning.upperTime), "Uppercut: flight time", "s", .5f, 4);
        yield return Cfg(page, nameof(Tuning.batVolume), "Uppercut: bat crack volume", "x", 0, 2);
    }

    const float FrogAir = .36f, // Dauer eines Sprungs (s)
        GuitarAt = .72f, // Treffer im Ablauf des Hiebs
        UpperAt = .6f;

    // ---------------------------------------------------------------- Froschsprünge

    /// <summary>
    /// Takt der Sprünge: liefert das Tempo über Grund, außerhalb der Flugphase null. want = er will weiter; ein
    /// begonnener Sprung wird zu Ende geführt.
    /// </summary>
    float HopPace(Folk f, bool want, float dt)
    {
        float pause = Max(.05f, cfg.frogHopPause);
        if (!want && f.hop <= pause)
        {
            f.hop = 0;
            return 0;
        }
        f.hop += dt;
        if (f.hop >= pause + FrogAir)
            f.hop = 0;
        return f.hop > pause ? cfg.frogHopLong / FrogAir : 0;
    }

    /// <summary>Höhe des Sprungs und Tiefe der Hocke.</summary>
    void HopPose(Folk f, ref float jump, ref float crouch)
    {
        float pause = Max(.05f, cfg.frogHopPause);
        if (f.hop > pause)
            jump += cfg.frogHopHigh * Sin(Sat((f.hop - pause) / FrogAir) * 3.1415927f);
        else if (f.hop > 0)
            crouch += .2f * Sin(Sat(f.hop / pause) * 1.5707963f);
    }

    // ---------------------------------------------------------------- Hiebe

    /// <summary>Beidhändiger Gitarrenhieb auf den Kopf.</summary>
    void TickGuitar(Folk f, float toFigure, float dt)
    {
        float t = f.counterTime * cfg.frogSwing;
        if (t < GuitarAt)
            f.dir += Delta(toFigure - f.dir) * Sat(dt * 10);
        if (f.counterHits > 0 || t < GuitarAt)
            return;
        f.counterHits = 1;
        if (D(f.at.x, f.at.z) > 1.75f || Abs(y - f.at.y) > 1.6f)
            return;
        if (!clips.ContainsKey("guitarHit"))
            clips["guitarHit"] = GuitarHit();
        SoundAt("guitarHit", cfg.strumVolume, x, y + 1.7f, z);
        Burst(x, y + 1.75f, z, "ember", 9, .07f);
        slapped = clock;
        Smack(f, cfg.counterFrog, new Vector3(Sin(f.dir), 0, Cos(f.dir)), 1.2f, 0);
    }

    /// <summary>Uppercut mit dem Schmiedehammer.</summary>
    void TickUpper(Folk f, float toFigure, float dt)
    {
        float t = f.counterTime;
        if (t < UpperAt)
            f.dir += Delta(toFigure - f.dir) * Sat(dt * 10);
        if (f.counterHits > 0 || t < UpperAt)
            return;
        f.counterHits = 1;
        if (D(f.at.x, f.at.z) > 1.75f || Abs(y - f.at.y) > 1.6f)
            return;
        if (!clips.ContainsKey("batCrack"))
            clips["batCrack"] = BatCrack();
        SoundAt("batCrack", cfg.batVolume, x, y + 1.2f, z);
        Burst(x, y + 1.2f, z, "ember", 12, .08f);
        Smack(f, cfg.counterBadger, Vector3.zero, 0, 0);
        if (state == StatePlaying)
            StartUppercut();
    }

    /// <summary>Haltung von Körper und Becken im Hieb der beiden.</summary>
    void StrikePose(Folk f, ref float jump, ref float crouch, ref float lean)
    {
        if (f.counter != CounterStrike)
            return;
        float t = f.counterTime;
        if (f.kind == FolkFrog)
        {
            t *= cfg.frogSwing;
            jump += .55f * Sin(Sat((t - .3f) / .8f) * 3.1415927f);
            crouch += .18f * Sin(Sat(t / .3f) * 3.1415927f);
            lean += -.3f * Curve(Sat(t / .45f)) * (1 - Sat((t - .5f) * 6)) + .45f * Sat((t - .55f) * 6) * (1 - Curve(Sat((t - 1.1f) * 3)));
        }
        else if (f.kind == FolkBadger)
        {
            float low = Curve(Sat(t / .35f)) * (1 - Curve(Sat((t - .45f) / .2f))),
                high = Curve(Sat((t - .45f) / .2f)) * (1 - Curve(Sat((t - 1.2f) / .4f)));
            crouch += .24f * low - .08f * high;
            lean += .4f * low - .28f * high;
        }
    }

    /// <summary>Greifpunkt und Richtung der Gitarre vom Griff zum Korpus, im Raum des Beckens.</summary>
    (Vector3 grip, Vector3 to, float part) GuitarSwing(Folk f)
    {
        float t = f.counterTime * cfg.frogSwing,
            raise = Curve(Sat(t / .45f)),
            down = Curve(Sat((t - GuitarAt + .16f) / .16f)),
            back = Curve(Sat((t - 1.2f) / .45f));
        Vector3 grip = Vector3.Lerp(new Vector3(0, .2f, .3f), new Vector3(0, .82f, .02f), raise),
            to = Vector3.Lerp(new Vector3(-.5f, .5f, .2f), new Vector3(0, .8f, -.6f), raise).normalized;
        grip = Vector3.Lerp(grip, new Vector3(0, .62f, .42f), down);
        to = Vector3.Slerp(to, new Vector3(0, .15f, 1).normalized, down);
        return (grip, to, Sat(t * 6) * (1 - back));
    }

    void StrikeHands(Folk f, int s, ref Vector3 hand, ref Vector3 point)
    {
        if (f.counter != CounterStrike)
            return;
        float t = f.counterTime;
        if (f.kind == FolkFrog)
        {
            var (grip, to, part) = GuitarSwing(f);
            // Beide Hände am Hals, eine etwas weiter zum Korpus hin
            hand = Vector3.Lerp(hand, grip + to * (.05f + .05f * s) + new Vector3(.035f * s, 0, 0), part);
        }
        else if (f.kind == FolkBadger && s > 0)
        {
            float low = Curve(Sat(t / .35f)),
                high = Curve(Sat((t - UpperAt + .15f) / .17f)),
                back = Curve(Sat((t - 1.2f) / .45f));
            Vector3 h = Vector3.Lerp(new Vector3(.34f, 0, -.12f), new Vector3(.12f, .95f, .4f), high),
                p = Vector3.Slerp(new Vector3(0, -.8f, .2f).normalized, new Vector3(0, 1, .25f).normalized, high);
            hand = Vector3.Lerp(hand, h, low * (1 - back));
            point = Vector3.Lerp(point, p, low * (1 - back));
        }
    }

    // ---------------------------------------------------------------- Flug der Figur

    float upperClock = -1, upperBase, upperRise, upperLasts;

    bool Uppercut => upperClock >= 0;

    void StartUppercut()
    {
        // Unter einer niedrigen Decke geht es nur so hoch, wie Platz ist, und entsprechend kürzer
        float high = cfg.upperHigh,
            free = Segment(x, y + 1.9f, z, 0, high, 0, .3f, false);
        upperRise = Max(.05f, free < .999f ? high * free - .15f : high);
        upperLasts = Max(.35f, cfg.upperTime * Mathf.Sqrt(upperRise / Max(.1f, high)));
        upperBase = y;
        upperClock = 0;
        u = v = w = 0;
        keyFling = false;
        grounded = false;
        ResetBoost();
    }

    void TickUppercut(float dt)
    {
        upperClock += dt;
        float k = Sat(upperClock / upperLasts);
        u = v = w = moveX = moveZ = walkRate = 0;
        jump = false;
        y = upperBase + upperRise * 4 * k * (1 - k);
        grounded = false;
        if (k < 1)
            return;
        upperClock = -1;
        y = upperBase;
        grounded = true;
        shake = Max(shake, .15f);
        Sound("thump", .7f);
        Burst(x, y + .1f, z, "coal", 10, .2f);
    }

    // ---------------------------------------------------------------- Klänge

    /// <summary>Angeschlagene Saiten: sechs gezupfte Töne kurz nacheinander über dumpfem Holzschlag.</summary>
    AudioClip GuitarHit()
    {
        const int rate = 22050;
        var data = new float[rate * 8 / 5];
        float[] strings = { 82.4f, 110, 146.8f, 196, 246.9f, 329.6f };
        for (int s = 0; s < strings.Length; s++)
        {
            var ring = new float[Mathf.RoundToInt(rate / strings[s])];
            for (int i = 0; i < ring.Length; i++)
                ring[i] = Mathf.Repeat(Mathf.Sin((i + 97 * s) * 12.9898f) * 43758.5f, 2) - 1;
            for (int i = s * 200, k = 0; i < data.Length; i++, k = (k + 1) % ring.Length)
            {
                data[i] += .14f * ring[k];
                ring[k] = .4975f * (ring[k] + ring[(k + 1) % ring.Length]);
            }
        }
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            data[i] = Mathf.Clamp(data[i] + .5f * Mathf.Sin(690 * t) * Mathf.Exp(-t * 25), -1, 1) * Mathf.Min(1, (data.Length - i) / 2000f);
        }
        var clip = AudioClip.Create("guitarHit", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Baseballschlag: harter Knall und kurzer heller Holzklang.</summary>
    AudioClip BatCrack() =>
        MakeClip(
            "batCrack",
            .45f,
            t =>
                Mathf.Clamp(
                    (Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1) * Mathf.Exp(-t * 160)
                        + .75f * Mathf.Sin(6.2831853f * 1120 * t) * Mathf.Exp(-t * 34)
                        + .45f * Mathf.Sin(6.2831853f * 2630 * t) * Mathf.Exp(-t * 55)
                        + .3f * Mathf.Sin(6.2831853f * 180 * t) * Mathf.Exp(-t * 18),
                    -1,
                    1
                )
        );
}
