using UnityEngine;

// Kraftmoment des Gorillas nach der Eisbanane: Er kauert sich zusammen und zittert, springt brüllend in die Luft, landet
// krachend und trommelt sich auf die Brust. Dabei schießen die neuen Eisarme wie Eisbrocken aus ihm heraus. Zum Schluss
// steht er in voller Muskelpose da. Läuft im Anschluss an das Essen in Fernlicht.IceBanana.cs. Regler: Seite Jungle.
public sealed partial class Fernlicht
{
    const float PowerCharge = .7f, // kauern und zittern
        PowerLeap = 1.35f, // Sprung
        PowerDrum = 2.3f, // auf die Brust schlagen
        PowerBurst = PowerCharge + PowerLeap + .85f; // die Eisarme schießen heraus

    /// <summary>Haltung im Kraftmoment, alle Werte 0 bis 1.</summary>
    struct ApePower
    {
        public bool on;
        public float charge;
        public float air;
        public float drum;
        public float flex;
        public float roar;
        public float burst;
    }

    /// <summary>Sekunden seit dem letzten Bissen, mit dem Tempo aus dem Debug-Menü.</summary>
    float PowerTime => (apeEating - EatSeconds) * Max(.1f, cfg.apeShowSpeed);

    float PowerEnd => PowerCharge + PowerLeap + PowerDrum + cfg.apeFlexTime;

    ApePower PowerOf(Animal e)
    {
        var power = new ApePower();
        if (apeEating < EatSeconds || e != Ape())
            return power;
        float t = PowerTime,
            land = PowerCharge + PowerLeap,
            flexed = land + PowerDrum,
            leap = Sat((t - PowerCharge) / PowerLeap);
        power.on = true;
        power.charge =
            Curve(Sat(t * 3)) * (1 - Curve(Sat((t - PowerCharge) * 7)))
            + .7f * Sat(1 - Abs(t - land - .08f) * 6); // federt die Landung ab
        power.air = 4 * leap * (1 - leap);
        power.drum = Curve(Sat((t - land - .2f) * 5)) * (1 - Curve(Sat((t - flexed + .15f) * 4)));
        power.flex =
            Curve(Sat((t - flexed) * 3.2f)) * (1 - Curve(Sat((t - PowerEnd + .45f) * 2.4f)));
        power.roar = Max(
            Sat((t - PowerCharge) * 6) * (1 - Sat((t - land) * 3)),
            Max(Sat(1 - Abs(t - PowerBurst - .3f) * 2.4f), .55f * power.flex)
        );
        float shot = t - PowerBurst;
        power.burst = shot < 0 ? 0 : Sat(shot * 9) * (1 - Curve(Sat((shot - .16f) * 2.2f)));
        return power;
    }

    void TickApePower(Animal ape, float before)
    {
        if (apeEating < EatSeconds)
            return;
        float pace = Max(.1f, cfg.apeShowSpeed),
            now = PowerTime,
            last = (before - EatSeconds) * pace;
        bool Reached(float moment) => last < moment && now >= moment;
        float land = PowerCharge + PowerLeap;
        if (Reached(0))
            SoundAt("icecrack", .7f, ape.x, ape.y + 1.4f, ape.z);
        if (Reached(PowerCharge))
        {
            JungleSound("gorillaAtk", 1.2f, ape.x, ape.y + 1.6f, ape.z);
            Burst(ape.x, ape.y + .2f, ape.z, "ember", 14, .09f);
        }
        if (Reached(land))
        {
            SoundAt("thump", 1, ape.x, ape.y, ape.z);
            shake = Max(shake, .22f);
            Burst(ape.x, ape.y + .15f, ape.z, "kitGlowFlake", 26, .1f);
        }
        for (int i = 0; i < 6; i++)
            if (Reached(land + .35f + .3f * i))
                SoundAt("apeDrum", .55f, ape.x, ape.y + 1.4f, ape.z);
        if (Reached(PowerBurst))
        {
            apeIce = true;
            SoundAt("iceGrow", 1, ape.x, ape.y + 1.4f, ape.z);
            SoundAt("iceShards", 1, ape.x, ape.y + 1.4f, ape.z);
            Burst(ape.x, ape.y + 1.5f, ape.z, "kitGlowFlake", 34, .13f);
            SnowSplash(new Vector3(ape.x, ape.y + 1.6f, ape.z), Vector3.up);
            shake = Max(shake, .18f);
            Remark("feedback.apeIce", 3.6f);
        }
        if (Reached(land + PowerDrum))
            JungleSound("gorillaHappy", 1.1f, ape.x, ape.y + 1.4f, ape.z);
        if (now < PowerEnd)
            return;
        apeEating = -1;
        ape.mood.up = 0;
    }

    /// <summary>Eisbrocken, die mit den Armen aus den Schultern fliegen, am Boden aufschlagen und schmelzen.</summary>
    void DrawIceBurst(Animal ape)
    {
        float t = apeEating < EatSeconds ? -1 : PowerTime - PowerBurst;
        int count = Whole(cfg.apeIceShards);
        if (t < 0 || t > 2 || count <= 0)
            return;
        Matrix4x4 before = parent;
        Quaternion heading = Rotation(ape.dir, 0, 0);
        for (int i = 0; i < count; i++)
        {
            int s = i % 2 == 0 ? 1 : -1;
            float a = Hash(i * 3.7f),
                b = Hash(i * 5.3f + 2),
                c = Hash(i * 7.1f + 5);
            Vector3 from = new Vector3(.55f * s, 1.35f + .4f * b, .25f),
                speed = new Vector3((3.2f + 4.5f * a) * s, 1.4f + 4.2f * b, (c - .3f) * 4.6f),
                at = from + speed * t + Vector3.down * (5.5f * t * t);
            float spin = (5 + 9 * c) * t,
                size = (.22f + .42f * b * a + .16f * c) * (1 - Curve(Sat((t - 1.3f) / .7f)));
            if (at.y < .06f)
            {
                at.y = .06f;
                spin = 4 * c;
            }
            if (size < .01f)
                continue;
            parent = Matrix4x4.TRS(
                new Vector3(ape.x, ape.y, ape.z) + heading * at,
                heading * Quaternion.Euler(spin * 50 + i * 40, spin * 33, i * 71 + spin * 60),
                new Vector3(size * 1.5f, size, size * 1.5f)
            );
            Put("iceShard", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        parent = before;
        var chest = new Vector3(ape.x, ape.y + 1.5f, ape.z);
        DrawGlow(chest, 5.5f * Sat(t * 6 + .4f), 1.1f * Sat(1 - t * 1.7f), new Color(.55f, .9f, 1));
    }
}
