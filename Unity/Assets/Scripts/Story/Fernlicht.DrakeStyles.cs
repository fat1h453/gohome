using UnityEngine;

// Farben und Effekte der Drachen. Alle teilen sich die Modelle des grünen Burgdrachen, umgefärbt wird einmal beim
// ersten Zeichnen. Jede Farbe hat ihren eigenen Effekt an Maul, Flügeln und Schweif.
public sealed partial class Fernlicht
{
    const int StyleEarth = 0, // Burgdrache: Blätter und Erdbrocken
        StyleEmber = 1, // Flammen
        StyleStorm = 2, // Blitze
        StyleSun = 3, // Sonnenring und Goldfunken
        StyleMoon = 4, // Sternenstaub und Monde
        StyleBloom = 5, // Blütenwirbel
        StyleIce = 6, // Eiskristalle und Reif
        StyleCount = 7;
    const int DrakeBody = 0,
        DrakeNeck = 1,
        DrakeHead = 2,
        DrakeJaw = 3,
        DrakeWing = 4,
        DrakeWingOut = 5,
        DrakeLeg = 6,
        DrakeShin = 7,
        DrakeToe = 8,
        DrakeTail = 9,
        DrakeTailTip = 10;

    static readonly string[] DrakeParts =
    {
        "drakeBody",
        "drakeNeck",
        "drakeHead",
        "drakeJaw",
        "drakeWing",
        "drakeWingOut",
        "drakeLeg",
        "drakeShin",
        "drakeToe",
        "drakeTail",
        "drakeTailTip",
    };

    // Haut, helle Stellen und Panzer je Farbe
    static readonly Color[][] DrakeStyles =
    {
        null,
        new[] { new Color(.72f, .13f, .08f), new Color(1, .5f, .12f), new Color(.42f, .3f, .3f) },
        new[] { new Color(.36f, .2f, .7f), new Color(.66f, .5f, 1), new Color(.6f, .62f, .8f) },
        new[] { new Color(.9f, .58f, .1f), new Color(1, .86f, .34f), new Color(1, .94f, .78f) },
        new[]
        {
            new Color(.08f, .12f, .34f),
            new Color(.24f, .38f, .74f),
            new Color(.7f, .76f, .95f),
        },
        new[] { new Color(.88f, .34f, .56f), new Color(1, .7f, .8f), new Color(.98f, .92f, .94f) },
        new[] { new Color(.42f, .74f, .95f), new Color(.86f, .97f, 1), new Color(.8f, .94f, 1) },
    };
    static readonly Color[] DrakeGlow =
    {
        new Color(.5f, 1, .4f),
        new Color(1, .42f, .1f),
        new Color(.7f, .5f, 1),
        new Color(1, .84f, .36f),
        new Color(.5f, .66f, 1),
        new Color(1, .56f, .76f),
        new Color(.6f, .92f, 1),
    };
    readonly string[][] drakePaints = new string[StyleCount][];

    /// <summary>Modelle, deren Farben zur Laufzeit gelesen werden und deshalb im Arbeitsspeicher bleiben.</summary>
    static bool Repainted(string id) =>
        id == "lizBlade"
        || ArenaShaped(id) // folgt der eingestellten Streckenbreite, siehe World/Fernlicht.ArenaPlan.cs
        || id is "erButter" or "erButterSoft" // werden beim Streichen ineinander überblendet
        || id is "bikeDirt" or "bikeDirtSteer" or "bikeDirtWheel" // je nach Stärke wird nur ein Teil gezeichnet
        || id is "glowBugLamp" or "badBlade" // je Farbe eine Kopie, siehe TintedCopy
        || id is "brainGlass" or "ufoLidGlass"
        || id == "silverback"
        || id == "realmLand" // bekommt seine Hügel zur Laufzeit, siehe ShapeRealm
        || id is "cellShell" or "bentShell" or "doorShell" // Texturkoordinaten entstehen zur Laufzeit, siehe IceShell
        || id is "cancelBase" or "cancelCap" or "leverBase" or "leverArm" // werden fürs Menü selbst schattiert
        || id is "face00" or "face10" or "n_harness0" or "n_newfoot00" or "n_newfoot00_t" // Abbilder im Figureneditor, siehe UI/Fernlicht.LookPictures.cs
        || id.StartsWith("beard", System.StringComparison.Ordinal)
        || id.StartsWith("glyph", System.StringComparison.Ordinal) // werden zu Schildern zusammengesetzt, siehe World/Fernlicht.CityText.cs
        || id == "bikeLid"
        || id.StartsWith("fan_lady", System.StringComparison.Ordinal)
        || id.StartsWith("lady", System.StringComparison.Ordinal) // Stadtfahrzeuge in mehreren Farben, siehe World/Fernlicht.CityKids.cs
        || id.StartsWith("kid", System.StringComparison.Ordinal) && !id.StartsWith("kidRide", System.StringComparison.Ordinal)
        || id is "fuelPool" or "fuelArc" or "fuelSpurt" or "fuelDrop" or "fuelRing" or "fuelPuddle" // Benzinfarbe
        || id.StartsWith("icon", System.StringComparison.Ordinal) // Symbole im Figureneditor
        || id.StartsWith("locks", System.StringComparison.Ordinal)
        || id.StartsWith("ape", System.StringComparison.Ordinal)
        || id.StartsWith("monkey", System.StringComparison.Ordinal)
        || id.StartsWith("dino", System.StringComparison.Ordinal)
        || id.StartsWith("parrot", System.StringComparison.Ordinal)
        || id == "ufoGlass"
        || id == "cloud"
        || id.StartsWith("seaCoral", System.StringComparison.Ordinal)
        || id.StartsWith("seaFish", System.StringComparison.Ordinal)
        || id.StartsWith("drake", System.StringComparison.Ordinal);

    /// <summary>Modellnamen eines Drachen in seiner Farbe.</summary>
    string[] DrakePaint(int style)
    {
        if (style == StyleEarth)
            return DrakeParts;
        if (drakePaints[style] != null)
            return drakePaints[style];
        Color[] paint = DrakeStyles[style];
        var names = new string[DrakeParts.Length];
        for (int i = 0; i < names.Length; i++)
            names[i] = Repaint(DrakeParts[i], style, c =>
            {
                // Grün ist Haut, je heller desto mehr vom hellen Ton. Helles Blaugrau ist Panzer
                if (c.g > c.r + .05f && c.g > c.b + .05f)
                    return Color.Lerp(paint[0], paint[1], Sat((c.g - .5f) / .3f));
                return c.b > c.r + .05f && c.b > .7f ? paint[2] : c;
            });
        return drakePaints[style] = names;
    }

    /// <summary>Legt eine umgefärbte Fassung eines Modells an und liefert ihren Namen.</summary>
    string Repaint(string id, int number, System.Func<Color, Color> change)
    {
        string name = id + "#" + number;
        if (meshes.ContainsKey(name) || !meshes.TryGetValue(id, out Mesh plain))
            return name;
        Color32[] colors = plain.colors32;
        for (int i = 0; i < colors.Length; i++)
        {
            Color c = change(colors[i]);
            c.a = colors[i].a / 255f;
            colors[i] = c;
        }
        Mesh painted = Instantiate(plain);
        painted.name = name;
        painted.colors32 = colors;
        meshes[name] = painted;
        return name;
    }

    /// <summary>Teilchen, die hinter einem Drachen herziehen. Sie entstehen aus der Uhr und brauchen keinen Speicher.</summary>
    void DrawTrail(Drake d, string id, int count, float length, float wide, float size)
    {
        var turn = Rotation(d.dir, d.pitch, 0);
        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Repeat(i * .618f + clock * (.5f + .3f * Scatter(i)), 1);
            Vector3 at =
                d.at
                + turn
                    * new Vector3(
                        (Scatter(i + 40) * 2 - 1) * wide * (.4f + t),
                        (Scatter(i + 80) * 2 - 1) * wide * .5f - t,
                        1 - t * length
                    )
                    * d.size;
            Obj(id, at.x, at.y, at.z, clock * 3 + i, size * (1 - .6f * t) * Sat(t * 8) * d.size);
        }
    }

    /// <summary>Gezackter Lichtbogen aus kurzen Leuchtpunkten.</summary>
    void DrawArc(Vector3 from, Vector3 to, float wild, float size, Color tint, int seed)
    {
        const int steps = 14;
        int beat = Whole(clock * 16) + seed;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps,
                off = wild * Sin(t * 3.1415927f);
            Vector3 at =
                Vector3.Lerp(from, to, t)
                + new Vector3(
                    Scatter(beat + i) - .5f,
                    Scatter(beat + i + 50) - .5f,
                    Scatter(beat + i + 90) - .5f
                ) * off;
            DrawGlow(at, size, 1.5f, tint);
        }
    }

    /// <summary>Eigener Effekt jeder Farbe. head und body sind die Lage von Kopf und Rumpf.</summary>
    void DrawDrakeEffects(Drake d, Matrix4x4 head, Matrix4x4 body)
    {
        float power = cfg.drakeEffects * (1 - d.folded);
        if (power <= 0 || d.resting)
            return;
        int many(int n) => Whole(n * Min(power, 2));
        Vector3 mouth = head.MultiplyPoint3x4(new Vector3(0, -.1f, 1.7f)),
            ahead = head.MultiplyVector(Vector3.forward).normalized;
        Color glow = DrakeGlow[d.style];
        if (d.style != StyleEarth)
        {
            DrawGlow(d.at, 9 * d.size, .16f * power, glow);
            DrawGlow(mouth, (1 + 2.4f * d.growl) * d.size, (.3f + .8f * d.growl) * power, glow);
        }
        switch (d.style)
        {
            case StyleEarth:
                DrawTrail(d, "storyLeaf", many(12), 9, 2.4f, .5f);
                DrawTrail(d, "coal", many(6), 7, 1.4f, .07f);
                break;
            case StyleEmber:
                DrawTrail(d, "ember", many(26), 12, 2.4f, .16f);
                if (d.growl > .05f)
                    for (int i = 0; i < 9; i++)
                    {
                        parent = Matrix4x4.TRS(
                            mouth + ahead * (i * .55f * d.growl),
                            Quaternion.LookRotation(Vector3.up, ahead)
                                * Quaternion.Euler(0, 40 * i + clock * 300, 0),
                            Vector3.one * (d.growl * (.7f + .16f * i) * d.size)
                        );
                        DrawGlowing("emberFlame");
                    }
                break;
            case StyleStorm:
                Vector3 left = body.MultiplyPoint3x4(new Vector3(-5, .6f, -.6f)),
                    right = body.MultiplyPoint3x4(new Vector3(5, .6f, -.6f));
                if (flashes)
                {
                    DrawArc(d.at, left, 2, .5f, glow, 0);
                    DrawArc(d.at, right, 2, .5f, glow, 7);
                }
                if (d.growl > .3f)
                    DrawArc(mouth, mouth + ahead * 11, 3, .7f, Color.white, 3);
                break;
            case StyleSun:
                for (int i = 0; i < 24; i++)
                {
                    float turn = i * .2618f + clock * .7f;
                    Vector3 at = body.MultiplyPoint3x4(
                        new Vector3(Sin(turn) * 2.7f, Cos(turn) * 2.7f, -.4f)
                    );
                    DrawGlow(at, .7f * d.size, .9f * power, glow);
                }
                DrawTrail(d, "light", many(16), 12, 2.6f, .1f);
                break;
            case StyleMoon:
                DrawTrail(d, "kitGlowFlake", many(26), 16, 3, .12f);
                for (int i = 0; i < 3; i++)
                {
                    float turn = clock * .9f + i * 2.094f;
                    Vector3 at = body.MultiplyPoint3x4(
                        new Vector3(Sin(turn) * 3.2f, .5f, Cos(turn) * 3.2f)
                    );
                    DrawGlow(at, 1.3f * d.size, 1.1f * power, new Color(.86f, .92f, 1));
                }
                break;
            case StyleBloom:
                DrawTrail(d, "storyPetal", many(34), 13, 3.2f, .34f);
                break;
            case StyleIce:
                DrawTrail(d, "flake", many(20), 12, 2.6f, .13f);
                DrawTrail(d, "iceShard", many(9), 9, 2, .3f);
                break;
        }
    }
}
