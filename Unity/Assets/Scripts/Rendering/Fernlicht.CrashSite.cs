using UnityEngine;

// Absturzstelle: das Raumschiff samt Feuer, Funken und Rauch. Das Modell baut spaceship() in
// Blender/build_structures.py, die Brandstellen sind dort eingerußt. Alles bewegt sich nur nach der Uhr.
public sealed partial class Fernlicht
{
    /// <summary>Brandstellen im Modell: Ort in Metern und Größe. Leck, rechter Flügel, rechtes Triebwerk, Heck.</summary>
    static readonly Vector4[] WreckFires =
    {
        new Vector4(1.05f, .85f, -1, 1.7f),
        new Vector4(5.7f, -.12f, -.1f, 1),
        new Vector4(3.3f, .28f, -1.1f, .9f),
        new Vector4(-.3f, 1.2f, -4.5f, 1.15f),
    };

    /// <summary>Lage des Raumschiffs. fall: 1 = noch in der Luft (Vorspann), 0 = liegt am Boden.</summary>
    static Matrix4x4 WreckPlace(float fall) =>
        Matrix4x4.TRS(
            new Vector3(-7, 1.52f + 21 * fall, 9 + 29 * fall),
            Rotation(2.6f, .214f + .369f * fall, .132f + .489f * fall),
            Vector3.one
        );

    void DrawCrashSite()
    {
        if (D(-7, 9) >= fireViewDistance && state != StateCrash && !Aloft)
            return;
        // Im Anflug aus dem Vorspann ist die Uhr negativ und das Flugzeug noch höher
        float fall = state == StateCrash ? 1 - Min(1, sceneTime / 3.55f) : 0;
        Matrix4x4 ship = WreckPlace(fall);
        Vector3 at = ship.GetColumn(3);
        Put(
            "plane",
            at.x,
            at.y,
            at.z,
            2.6f,
            .214f + .369f * fall,
            .132f + .489f * fall,
            1,
            1,
            1,
            false
        );
        if (state == StateCrash)
            DrawCrashBot(ship);
        for (int i = 0; i < WreckFires.Length; i++)
        {
            Vector4 fire = WreckFires[i];
            DrawWreckFire(ship.MultiplyPoint3x4(fire), fire.w * cfg.wreckFire, i * 7.3f);
            if (fall <= 0 && i > 0)
                DrawWreckSmoke(ship.MultiplyPoint3x4(fire), fire.w, i * 3.1f);
        }
        if (fall <= 0)
            DrawSmokeColumn(ship.MultiplyPoint3x4(WreckFires[0]));
    }

    /// <summary>Flackernder Feuerschein am Leck und am Heck. Nur innerhalb von Illuminate aufrufen.</summary>
    void LightCrashSite()
    {
        if (state == StateCrash || cfg.wreckFire <= 0)
            return;
        Matrix4x4 ship = WreckPlace(0);
        for (int i = 0; i < WreckFires.Length; i += 3)
        {
            Vector3 at = ship.MultiplyPoint3x4(WreckFires[i]);
            float flicker = 1 + .16f * Sin(clock * 11 + i) + .1f * Sin(clock * 23.7f + i * 2);
            OfferLight(
                at.x,
                at.y + .8f,
                at.z,
                1.5f * WreckFires[i].w * cfg.wreckLight * flicker * LightFade(cfg.glowWreck, at.x, at.y, at.z),
                Sq(at.x - x) + Sq(at.z - z)
            );
        }
    }

    /// <summary>Züngelnde Flammen und aufsteigende Funken. seed verschiebt den Takt je Brandstelle.</summary>
    void DrawWreckFire(Vector3 at, float size, float seed)
    {
        if (size <= 0)
            return;
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 2.4f + seed,
                away = i == 0 ? 0 : (.22f + .1f * Sin(angle * 3)) * size,
                // Zwei ungleiche Takte, damit sich das Flackern nicht sichtbar wiederholt
                lick = 1 + .24f * Sin(clock * (9 + i) + angle) + .14f * Sin(clock * 17.3f + angle * 5),
                height = size * lick * (i == 0 ? 1.35f : .8f);
            Put(
                "kitGlowFire",
                at.x + away * Sin(angle),
                at.y - .12f * size,
                at.z + away * Cos(angle),
                angle + clock * .7f,
                .16f * Sin(clock * 3.1f + angle),
                .16f * Cos(clock * 2.7f + angle),
                size * (1.15f - .1f * lick),
                height,
                size * (1.15f - .1f * lick),
                false
            );
        }
        for (int i = 0; i < 7; i++)
        {
            float rise = Mathf.Repeat(clock * (.42f + .05f * i) + i * .37f + seed, 1),
                sway = clock * 1.3f + i * 2.1f + seed;
            Obj(
                "ember",
                at.x + (.2f + rise * .6f) * size * Sin(sway),
                at.y + rise * 3.4f * size,
                at.z + (.2f + rise * .6f) * size * Cos(sway * .9f),
                sway,
                .05f * (1 - rise) * Sqrt(size)
            );
        }
    }

    /// <summary>Dünne Rauchfahne einer kleineren Brandstelle.</summary>
    void DrawWreckSmoke(Vector3 at, float size, float seed)
    {
        const int puffs = 8;
        for (int i = 0; i < puffs; i++)
        {
            float age = Mathf.Repeat(clock * .13f + i / (float)puffs + seed, 1),
                spread = (.1f + age * 1.1f) * size,
                turn = clock * .3f + i * 1.9f + seed;
            Obj(
                "smokePuff",
                at.x + spread * Sin(turn) + age * age * 1.6f,
                at.y + (.9f + age * 7) * size,
                at.z + spread * Cos(turn * .8f),
                turn,
                // wächst beim Aufsteigen und löst sich oben auf
                cfg.wreckSmoke * size * (.3f + .75f * age) * Sat((1 - age) * 3)
            );
        }
    }

    /// <summary>Hohe Rauchsäule über dem Leck mit Wolke, weithin sichtbar als Wegmarke.</summary>
    void DrawSmokeColumn(Vector3 at)
    {
        float amount = cfg.wreckSmoke;
        if (amount <= 0)
            return;
        for (int i = 0; i < 16; i++)
        {
            float k = (clock * .16f + i * .47f) % 7.5f,
                spread = .24f + k * .43f,
                phase = clock * .19f + i * 1.71f;
            Obj(
                "smokePuff",
                at.x + Sin(phase) * spread,
                at.y + .5f + k * 4.1f,
                at.z + Cos(phase * .83f) * spread,
                k,
                (.5f + k * .22f) * amount * Sat((7.5f - k) * 2)
            );
        }
        float driftX = at.x + Sin(clock * .07f) * 1.2f,
            driftZ = at.z + Cos(clock * .08f) * .8f;
        Obj("smokePuff", driftX, 32.2f, driftZ, clock * .04f, 3.8f * amount);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * .523599f + clock * .025f,
                radius = 3.1f + .42f * Sin(i * 2.3f);
            Obj(
                "smokePuff",
                driftX + Cos(angle) * radius,
                32.6f + Sin(angle * 2 + clock * .09f) * 1.55f,
                driftZ + Sin(angle) * radius * .76f,
                angle,
                (2.45f + .55f * Sin(i * 1.7f + clock * .12f)) * amount
            );
        }
    }
}
