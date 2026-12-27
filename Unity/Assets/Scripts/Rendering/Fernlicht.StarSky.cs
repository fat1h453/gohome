using System.Collections.Generic;
using UnityEngine;

// Lichtfunken der gelben LED des Respawnkanisters: Sie steigen in den Himmel und werden dort zu kosmischen Kreisen, die
// sich ausbreiten und langsam auflösen. Dasselbe nutzt die neue Antenne, siehe Player/Fernlicht.Antenna.cs.
// Regler: Debug-Seite des Respawnkanisters.
public sealed partial class Fernlicht
{
    class SkySpark
    {
        public Vector3 from;
        public float height; // so hoch steigt er
        public float age;
        public float turn; // Ausrichtung seines Kreises
        public float lean;
        public string id; // Modell seiner Lichter
        public float size = 1;
    }

    const int MostSkySparks = 24;
    readonly List<SkySpark> skySparks = new List<SkySpark>();
    float skyTimer;
    MaterialPropertyBlock skyBlock;

    float SkyRise(SkySpark spark) => spark.height / Max(2, cfg.starSkySpeed);

    void SendSkySpark(Vector3 from, float height, string id, float size)
    {
        if (skySparks.Count >= MostSkySparks)
            skySparks.RemoveAt(0);
        // Eigener Zufall wie in Drops, der Seed der Welt bleibt unberührt
        skySparks.Add(
            new SkySpark
            {
                from = from,
                height = height * Random.Range(.85f, 1.15f),
                turn = Random.Range(0, 6.28f),
                lean = Random.Range(-.45f, .45f),
                id = id,
                size = size,
            }
        );
    }

    /// <summary>Spitze der Stange, auf der die LED des Respawnkanisters sitzt.</summary>
    static Vector3 StarTip(Vector3 at, float heading, float tilt, float roll, float size) =>
        at + Rotation(heading, tilt, roll) * (Vector3.up * (StarMastTip * size));

    void TickStarSky(float dt)
    {
        for (int i = skySparks.Count - 1; i >= 0; i--)
        {
            skySparks[i].age += dt;
            if (skySparks[i].age > SkyRise(skySparks[i]) + cfg.starSkyLast)
                skySparks.RemoveAt(i);
        }
        bool sends =
            starPlaced && starGrow >= 1 || starDropped || starOwned && cfg.starSkyCarried > .5f;
        if (!sends || cfg.starSkyEvery <= 0 || state != StatePlaying)
        {
            skyTimer = .5f;
            return;
        }
        skyTimer -= dt;
        if (skyTimer > 0)
            return;
        skyTimer = cfg.starSkyEvery;
        Vector3 tip = starPlaced
            ? StarTip(starAt, starTurn, 0, PinwheelRoll(starRoll), cfg.starPlacedSize)
            : StarTip(petAt, petTurn, 0, 0, cfg.starCarrySize);
        SendSkySpark(tip, cfg.starSkyHeight, "starLed", 1);
    }

    /// <summary>Alle Funken und Kreise. Sie leuchten durch den Nebel, sonst sähe man am Himmel nichts davon.</summary>
    void DrawStarSky()
    {
        if (skySparks.Count == 0)
            return;
        skyBlock ??= new MaterialPropertyBlock();
        skyBlock.SetFloat("_GlowRange", 600);
        skyBlock.SetFloat("_CanisterShow", .92f);
        forcedGlow = skyBlock;
        foreach (SkySpark spark in skySparks)
            DrawSkySpark(spark);
        forcedGlow = null;
    }

    /// <summary>Ein Licht mit diesem Radius, egal wie groß das Modell gebaut ist.</summary>
    void SkyLight(string id, Vector3 at, float turn, float radius) =>
        Obj(id, at.x, at.y, at.z, turn, radius / Max(.001f, meshes[id].bounds.extents.y));

    void DrawSkySpark(SkySpark spark)
    {
        float rise = SkyRise(spark),
            t = spark.age / rise,
            far = Dist(spark.from.x - cx, spark.from.z - cz);
        if (t < 1)
        {
            // Ein heller Funke mit Schweif, er schraubt sich nach oben
            for (int i = 0; i < 9; i++)
            {
                float k = Sat(t - .012f * i),
                    curl = .5f * Sin(k * 3.14159f),
                    size = spark.size * (.05f + .16f * k) * (1 - i / 9f);
                SkyLight(
                    spark.id,
                    new Vector3(
                        spark.from.x + curl * Sin(k * 13 + spark.turn),
                        spark.from.y + spark.height * k,
                        spark.from.z + curl * Cos(k * 13 + spark.turn)
                    ),
                    k * 9,
                    size * (.6f + .012f * far) * 2.4f
                );
            }
            return;
        }
        float since = spark.age - rise,
            part = Sat(since / Max(.1f, cfg.starSkyLast)),
            fade = Sat(since * 3) * (1 - Curve(part)),
            wide = cfg.starSkySize * spark.size * (1 - (1 - part) * (1 - part));
        Vector3 middle = spark.from + Vector3.up * spark.height;
        Quaternion plane = Rotation(spark.turn, spark.lean, 0);
        // Drei Kreise ineinander, die sich gegenläufig drehen, dazwischen Speichen aus Sternen
        for (int ring = 0; ring < 3; ring++)
        {
            float reach = wide * (1 - .3f * ring);
            int count = 30 - 8 * ring;
            for (int i = 0; i < count; i++)
            {
                float turn = 6.2831853f * i / count + since * (ring % 2 == 0 ? .16f : -.24f),
                    wave = 1 + .05f * Sin(turn * 5 + since * 1.6f),
                    twinkle = .65f + .35f * Sin(since * 4 + i * 2.4f + ring);
                Vector3 at =
                    middle
                    + plane
                        * new Vector3(
                            reach * wave * Sin(turn),
                            .4f * Sin(turn * 3),
                            reach * wave * Cos(turn)
                        );
                float size =
                    fade * twinkle * spark.size * (.17f - .03f * ring) * (i % 5 == 0 ? 1.7f : 1);
                if (size > .012f)
                    SkyLight(spark.id, at, turn, size);
            }
        }
        float core = fade * (1 - part) * 1.1f * spark.size;
        if (core > .02f)
            SkyLight(spark.id, middle, since, core);
    }
}
