using System.Collections.Generic;
using UnityEngine;

// CO2-Bläschen der Atmungskanister und des Respawnkanisters. Sie steigen auf, ziehen im Bogen vor das Gesicht der Figur
// und verschwinden in der Nase. Der Weg wird erst beim Zeichnen berechnet: So enden sie auch dann genau an der Nase,
// wenn die Figur läuft oder sich dreht. Der Effekt an der HP-Kugel steht in Player/Fernlicht.BackpackFeedback.cs.
// Regler: Debug-Seite "Breathing Canisters".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float noseCount = 3; // Bläschen je Schub
        public float noseSize = .052f; // Radius (m)
        public float noseSpeed = 2.2f; // m/s
        public float noseArc = .45f; // Bogenhöhe (m)
        public float noseSide = 0; // Versatz des Ziels gegenüber der Nasenspitze (m)
        public float noseHigh = 0;
        public float noseFront = 0;
        public float noseVolume = .25f;
    }

    IEnumerable<Tool> NoseTools()
    {
        yield return Cfg(PageCanisters, nameof(Tuning.noseCount), "CO₂ bubbles: per puff", "", 0, 10, whole: true);
        yield return Cfg(PageCanisters, nameof(Tuning.noseSize), "CO₂ bubbles: size", "m", .01f, .15f);
        yield return Cfg(PageCanisters, nameof(Tuning.noseSpeed), "CO₂ bubbles: speed", "m/s", .3f, 8);
        yield return Cfg(PageCanisters, nameof(Tuning.noseArc), "CO₂ bubbles: height of the arc", "m", 0, 2);
        yield return Cfg(PageCanisters, nameof(Tuning.noseSide), "CO₂ bubbles: nose, right", "m", -.1f, .1f);
        yield return Cfg(PageCanisters, nameof(Tuning.noseHigh), "CO₂ bubbles: nose, up", "m", -.1f, .1f);
        yield return Cfg(PageCanisters, nameof(Tuning.noseFront), "CO₂ bubbles: nose, ahead", "m", -.05f, .1f);
        yield return Cfg(PageCanisters, nameof(Tuning.noseVolume), "CO₂ bubbles: volume", "x", 0, 2);
    }

    class NoseBubble
    {
        public Vector3 from, // hier löste es sich
            drift; // Fahrt der Quelle (m/s)
        public float part, // Fortschritt von 0 bis 1
            before, // vor dem letzten Schritt
            span, // Dauer (s)
            size,
            side; // so weit geht es seitlich um den Kopf, -1 bis 1
    }

    static readonly Vector3 NoseTip = new Vector3(0, -.044f, .206f); // Nasenlöcher ab HeadJoint, an face00 gemessen
    const float NoseFar = 14; // nach einem Ortswechsel ziehen sie nicht durch die halbe Welt (m)

    readonly List<NoseBubble> noseBubbles = new List<NoseBubble>();
    float noseSniff; // Zeit bis zum nächsten Klang

    /// <summary>Nase der Figur in der Welt samt Blickrichtung des Kopfes, aus dem letzten Bild.</summary>
    Vector3 PlayerNose(out Vector3 ahead)
    {
        Vector3 nose = landHeadMatrix.MultiplyPoint3x4(NoseTip + new Vector3(cfg.noseSide, cfg.noseHigh, cfg.noseFront));
        ahead = landHeadMatrix.MultiplyVector(Vector3.forward).normalized;
        if (Dist(nose.x - x, nose.z - z) < 1.6f && Abs(nose.y - y - 1) < 1.8f)
            return nose;
        ahead = new Vector3(Sin(dir), 0, Cos(dir));
        return new Vector3(x, y + 1.6f, z) + ahead * .25f;
    }

    void SpawnNoseBubble(Vector3 from, Vector3 drift, float speed)
    {
        float away = (PlayerNose(out _) - from).magnitude;
        if (away > NoseFar || noseBubbles.Count > 60)
            return;
        noseBubbles.Add(
            new NoseBubble
            {
                from = from,
                drift = drift,
                span = Mathf.Clamp((away + .5f) / Max(.1f, speed), .3f, 4) * Rand(.85f, 1.2f),
                size = cfg.noseSize * Rand(.7f, 1.25f),
                side = Rand(-1f, 1f),
            }
        );
    }

    /// <summary>Ein Schub aus dem Kanister, an dem die Figur gerade atmet.</summary>
    void PuffCanister(Thing canister)
    {
        int count = Mathf.CeilToInt(cfg.noseCount * (mild ? .5f : 1));
        for (int i = 0; i < count; i++)
            SpawnNoseBubble(
                new Vector3(
                    canister.x + Rand(-.28f, .28f),
                    canister.y + 1.13f + Rand(0, .24f),
                    canister.z + Rand(-.28f, .28f)
                ),
                Vector3.zero,
                cfg.noseSpeed
            );
    }

    void TickNoseBubbles(float dt)
    {
        noseSniff -= dt;
        for (int i = noseBubbles.Count - 1; i >= 0; i--)
        {
            NoseBubble b = noseBubbles[i];
            b.before = b.part;
            b.part += dt / b.span;
            b.from += b.drift * dt;
            if (b.part < 1 && D(b.from.x, b.from.z) < NoseFar * 2)
                continue;
            noseBubbles.RemoveAt(i);
            if (noseSniff > 0 || b.part < 1)
                continue;
            noseSniff = .4f;
            Sound("bubblePop", cfg.noseVolume);
        }
    }

    /// <summary>Ort eines Bläschens. Es kommt immer von vorne an die Nase, von hinten geht es seitlich um den Kopf.</summary>
    Vector3 NoseBubbleAt(NoseBubble b, float part)
    {
        Vector3 nose = PlayerNose(out Vector3 ahead),
            way = nose - b.from,
            level = new Vector3(way.x, 0, way.z).normalized;
        float behind = Sat(.5f + .5f * Vector3.Dot(level, ahead)), // 1 = die Quelle liegt im Rücken
            arc = cfg.noseArc * (mild ? .3f : 1),
            t = part * part * (3 - 2 * part) * .5f + part * .5f, // sanfter Beginn, zügig in die Nase
            u = 1 - t;
        Vector3 right = Vector3.Cross(Vector3.up, ahead).normalized,
            round = right * ((b.side < 0 ? -1 : 1) * behind * (.42f + .2f * Abs(b.side)) + (mild ? 0 : .12f * b.side)),
            rise = b.from + way * .3f + Vector3.up * (arc * 1.3f) + round * 1.4f,
            face = nose + ahead * (.3f + .25f * behind) + Vector3.up * (arc * .25f) + round * 1.1f;
        return u * u * u * b.from + 3 * u * u * t * rise + 3 * u * t * t * face + t * t * t * nose;
    }

    /// <summary>Läuft nach der Figur, weil das Ziel an ihrem Kopf sitzt.</summary>
    void DrawNoseBubbles()
    {
        if (noseBubbles.Count == 0)
            return;
        renderingCanister = true;
        foreach (NoseBubble b in noseBubbles)
        {
            float part = Mathf.Min(1, showingBetween ? Lerp(b.before, b.part, betweenPart) : b.part);
            Vector3 at = NoseBubbleAt(b, part);
            // Kurz vor der Nase werden sie so klein, dass sie hineinpassen
            float size = b.size * Curve(Sat(part * 7)) * Lerp(1, .22f, Curve(Sat((part - .6f) / .4f)));
            Obj("light", at.x, at.y, at.z, clock * 1.7f + b.side * 9, size);
        }
        renderingCanister = false;
    }
}
