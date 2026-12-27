using UnityEngine;

// Ruckartige Bewegung der Eidechsen: kurze, schnelle Spurts, dazwischen völlige Starre, und jeder Spurt geht sofort in
// eine andere Richtung. Gilt für die Eidechsen im Dschungel, ob Feind oder Freund, und für die Ritter in der Burg.
// Regler: Debug-Seite Wildlife, lizardJerk 0 schaltet alles ab.
public sealed partial class Fernlicht
{
    /// <summary>Takt einer Eidechse.</summary>
    struct Dart
    {
        public float left; // Rest von Spurt oder Starre (s)
        public bool rest; // starr
        public float swerve; // Abweichung dieses Spurts vom geraden Weg (rad)
        public Vector2 aim; // Ziel beim Umherstreifen, ab dem Heimatplatz (m)
    }

    bool LizardsJerk => cfg.lizardJerk > .01f;

    /// <summary>Zählt den Takt weiter. Liefert true, solange die Eidechse spurtet.</summary>
    bool Darts(ref Dart d, bool hunting, float dt)
    {
        d.left -= dt;
        if (d.left > 0)
            return !d.rest;
        d.rest = !d.rest;
        float pause = hunting ? cfg.lizardHuntPause : cfg.lizardPause;
        d.left = (d.rest ? pause : cfg.lizardDashTime) * Rand(.55f, 1.5f);
        if (!d.rest)
        {
            d.swerve = (Rand(0, 1) < .5f ? -1 : 1) * Rand(.35f, 1) * cfg.lizardZigzag;
            float turn = Rand(0, 6.283f),
                far = Rand(1, 3.4f);
            d.aim = new Vector2(Sin(turn), Cos(turn)) * far;
        }
        return !d.rest;
    }

    /// <summary>
    /// Tempo im Spurt. Bei der Verfolgung bleibt der Schnitt samt Pausen so hoch wie das eingestellte Tempo, damit die
    /// Eidechse weder gefährlicher noch harmloser wird.
    /// </summary>
    float DashSpeed(float speed, bool hunting) =>
        speed
        * Lerp(
            1,
            hunting
                ? 1 + cfg.lizardHuntPause / Max(.05f, cfg.lizardDashTime)
                : Max(1, cfg.lizardDash),
            cfg.lizardJerk
        );

    /// <summary>
    /// Feindliche Eidechse in Wildlife: setzt Ziel, Tempo und Drehtempo für diesen Schritt. In der Starre dreht sie
    /// sich nicht, im Spurt fast sofort.
    /// </summary>
    void DartHunter(
        Animal e,
        float distance,
        ref float tx,
        ref float tz,
        ref float speed,
        ref float turn,
        float dt
    )
    {
        bool runs = Darts(ref e.dart, e.angry, dt);
        if (e.wind > 0 || e.angry && speed == 0) // holt aus oder steht vor der Figur
            return;
        if (!runs)
        {
            speed *= 1 - cfg.lizardJerk;
            turn *= 1 - cfg.lizardJerk;
            return;
        }
        if (!e.angry)
        {
            tx = Lerp(tx, e.ox + e.dart.aim.x, cfg.lizardJerk);
            tz = Lerp(tz, e.oz + e.dart.aim.y, cfg.lizardJerk);
            if (Dist(tx - e.x, tz - e.z) < .25f)
                e.dart.left = 0;
        }
        else
            Swerve(e, distance, ref tx, ref tz);
        speed = DashSpeed(speed, e.angry);
        turn *= Lerp(1, cfg.lizardTurn, cfg.lizardJerk);
    }

    /// <summary>Versetzt das Ziel zur Seite. Kurz davor läuft sie gerade darauf zu.</summary>
    void Swerve(Animal e, float distance, ref float tx, ref float tz)
    {
        float way =
                Atan2(tx - e.x, tz - e.z)
                + e.dart.swerve * cfg.lizardJerk * Sat((distance - 1.6f) / 3),
            far = Dist(tx - e.x, tz - e.z);
        tx = e.x + Sin(way) * far;
        tz = e.z + Cos(way) * far;
    }

    /// <summary>Friedliche Eidechse am Heimatplatz: huschen, erstarren, umschauen, weiterhuschen.</summary>
    void DartAbout(int index, Animal e, float dt)
    {
        float a = e.ox + e.dart.aim.x,
            c = e.oz + e.dart.aim.y;
        if (Dist(a - e.x, c - e.z) < .25f && !e.dart.rest)
            e.dart.left = 0;
        WalkFriend(index, e, a, c, SpeciesOf(e).stroll * cfg.patrol, dt);
    }

    /// <summary>Zufallszahl von -1 bis 1, für dieselbe Nummer immer dieselbe.</summary>
    static float Jitter(int number)
    {
        float s = Mathf.Sin(number * 12.9898f) * 43758.547f;
        return (s - Mathf.Floor(s)) * 2 - 1;
    }

    /// <summary>Wert, der je Takt sprunghaft auf den nächsten Zufallswert schnellt und dort stehen bleibt.</summary>
    static float Snappy(float t, int seed, float quick = 6)
    {
        int beat = Mathf.FloorToInt(t);
        float part = Mathf.Clamp01((t - beat) * quick);
        return Mathf.Lerp(
            Jitter(beat + seed * 57),
            Jitter(beat + 1 + seed * 57),
            part * part * (3 - 2 * part)
        );
    }
}
