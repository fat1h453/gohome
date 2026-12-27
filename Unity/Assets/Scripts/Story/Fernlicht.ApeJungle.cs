using System.Collections.Generic;
using UnityEngine;

// Der Dschungel auf dem Gorillaplaneten: Bäume, Bananenstauden, Farne und Blüten rund um Tempel und Landegrube, dazu
// grüne Affen, Papageien und Echsen und das pinke Fell der Gorilladamen. Die Plätze entstehen aus festen Streuwerten
// (Scatter), nie aus Rand. Regler: Debug-Seite "Gorilla Planet".
public sealed partial class Fernlicht
{
    const int ApeTreeCount = 30;
    static readonly string[] ApeTreeModels =
    {
        "canopy0",
        "plantain",
        "canopy0",
        "palm",
        "plantain",
        "canopy2",
        "plantain",
    };
    static readonly string[] ApeUndergrowth =
    {
        "fern0",
        "grass1",
        "plantain",
        "fern2",
        "bloom",
        "grass3",
        "fern2",
        "mushrooms",
        "grass0",
        "fern2",
        "grass4",
    };

    // Reviere der grünen Tiere, relativ zum Planeten: Mitte und Radius ihres Rundgangs
    static readonly Vector3[] ApeBeastHomes =
    {
        new Vector3(-14, 0, -9),
        new Vector3(15, 0, -6),
        new Vector3(-21, 0, 10),
        new Vector3(22, 0, 6),
        new Vector3(-12, 0, -20),
        new Vector3(14, 0, -19),
    };

    List<Vector3> apeTrees; // Bäume: x, Größe in y, z
    List<Thing> apePlants;
    float apePlantsFor = -1; // Dichte, für die apePlants gilt
    Dictionary<string, string> dress; // Kostüm: Put zeichnet statt eines Modells ein anderes an derselben Stelle
    Dictionary<string, string> pinkDress,
        greenDress;
    readonly Animal greenBeast = new Animal { life = 1, health = 1 };

    /// <summary>Freier Platz für Pflanzen. gap ist der Abstand zu Wegen, Pfahl, Grube und Tempel.</summary>
    bool ApeWild(float a, float c, float gap) =>
        Dist(a, c - 8) < 39.5f
        && BoxGap(a, c - TempleZ - 16, 16.5f, 17.5f) > gap * .4f
        && Dist(a - PoleSpot.x, c - PoleSpot.z) > 9.5f + gap
        && Dist(a - PadSpot.x, c - PadSpot.z) > 9 + gap
        && (Mathf.Abs(a) > 5 + gap || c > 6);

    /// <summary>Feste Plätze der Bäume. Sie sind Hindernisse und deshalb unabhängig von den Reglern.</summary>
    List<Vector3> ApeTrees()
    {
        if (apeTrees != null)
            return apeTrees;
        apeTrees = new List<Vector3>();
        for (int i = 0; apeTrees.Count < ApeTreeCount && i < 400; i++)
        {
            float turn = i * 2.39996f,
                far = 12 + 26 * Mathf.Sqrt(Scatter(i + 500)),
                a = Sin(turn) * far,
                c = 8 + Cos(turn) * far;
            bool free = ApeWild(a, c, 3);
            foreach (Vector3 other in apeTrees)
                free &= Dist(other.x - a, other.z - c) > 4.2f;
            foreach (Vector3 home in ApeBeastHomes)
                free &= Dist(home.x - a, home.z - c) > 3.6f;
            if (free)
                apeTrees.Add(new Vector3(a, .9f + .5f * Scatter(i + 900), c));
        }
        return apeTrees;
    }

    /// <summary>Stämme als Hindernisse. Läuft in PlaceRealm nach der eigentlichen Welt.</summary>
    void PlaceApeTrees()
    {
        foreach (Vector3 tree in ApeTrees())
            Box("realm", RealmX + tree.x, -1, ApesZ + tree.z, .8f * tree.y, 6, .8f * tree.y, 0);
    }

    void PlantApeJungle()
    {
        apePlantsFor = cfg.apeJungle;
        apePlants = new List<Thing>();
        void Plant(string id, float a, float c, float size, float turn) =>
            apePlants.Add(
                new Thing
                {
                    id = id,
                    x = RealmX + a,
                    z = ApesZ + c,
                    s = size,
                    a = turn,
                }
            );
        List<Vector3> trees = ApeTrees();
        for (int i = 0; i < trees.Count; i++)
            Plant(
                ApeTreeModels[i % ApeTreeModels.Length],
                trees[i].x,
                trees[i].z,
                trees[i].y,
                i * 1.9f
            );
        for (int i = 0; i < 300 * cfg.apeJungle; i++)
        {
            float turn = i * 2.39996f + .3f,
                far = 39 * Mathf.Sqrt(Scatter(i + 1300)),
                a = Sin(turn) * far,
                c = 8 + Cos(turn) * far;
            string id = ApeUndergrowth[i % ApeUndergrowth.Length];
            if (!ApeWild(a, c, id == "plantain" ? 2.4f : 0))
                continue;
            float size =
                (
                    id == "plantain" ? .55f
                    : id == "bloom" ? .5f
                    : .8f
                )
                + .6f * Scatter(i + 700);
            Plant(id, a, c, size, i * 1.3f);
        }
    }

    void DrawApeJungle(Vector3 planet)
    {
        if (apePlants == null || apePlantsFor != cfg.apeJungle)
            PlantApeJungle();
        foreach (Thing plant in apePlants)
            AddToBatch(plant, Dist(plant.x - cx, plant.z - cz));
        FlushBatches();
        dress = GreenDress();
        for (int i = 0; i < Mathf.Min(Whole(cfg.apeBeasts), ApeBeastHomes.Length); i++)
            DrawGreenBeast(i, planet + ApeBeastHomes[i]);
        for (int i = 0; i < Whole(cfg.apeParrots); i++)
            DrawGreenParrot(i, planet);
        dress = null;
    }

    /// <summary>Affe oder Echse auf ihrem Rundgang. Alle paar Schritte bleiben sie stehen und sehen sich um.</summary>
    void DrawGreenBeast(int i, Vector3 home)
    {
        if (Dist(home.x - cx, home.z - cz) > 70)
            return;
        bool monkey = i % 3 != 2;
        const float round = 2.3f;
        float beat = clock * .16f + i * 1.7f,
            walk = beat + .16f * Sin(beat * 6.2831853f), // läuft an und hält an
            pace = Sat(1 + 1.005f * Cos(beat * 6.2831853f)),
            turn = walk * 2.1f;
        Animal e = greenBeast;
        (e.id, e.kind) = monkey ? ("monkey", KindMonkey) : ("dino", KindDino);
        (e.x, e.y, e.z) = (home.x + Sin(turn) * round, home.y, home.z + Cos(turn) * round);
        e.dir = turn + 1.5707963f;
        DrawNewSpecies(
            e,
            new Pose
            {
                pace = pace,
                still = 1 - pace,
                time = clock + i * 3.1f,
                step = turn * round * (monkey ? 5.2f : 4),
            },
            0
        );
    }

    void DrawGreenParrot(int i, Vector3 planet)
    {
        float turn = clock * (.22f + .05f * Scatter(i)) + i * 2.4f,
            far = 13 + 15 * Scatter(i + 60),
            high = 7.5f + 5 * Scatter(i + 90) + 1.2f * Sin(clock * .7f + i);
        Root(
            planet.x + Sin(turn) * far,
            high,
            planet.z + 2 + Cos(turn) * far,
            turn + 1.5707963f,
            -.08f * Cos(clock * .7f + i),
            -.3f,
            1.5f
        );
        Part("parrot", 0, 0, 0, 0, 0);
        float flap = .1f + .7f * Sin(clock * 11 + i * 2);
        for (int side = -1; side <= 1; side += 2)
            Put("parrotWing", .083f * side, .027f, 0, 0, 0, side * flap, side, 1, 1, true);
    }

    // ---------------------------------------------------------------- Kostüme

    /// <summary>Färbt alle Modelle, deren Name mit einem der Anfänge beginnt, einmalig um.</summary>
    Dictionary<string, string> Costume(
        int number,
        System.Func<Color, Color> change,
        params string[] starts
    )
    {
        var costume = new Dictionary<string, string>();
        foreach (string id in new List<string>(meshes.Keys))
        foreach (string start in starts)
            if (id.StartsWith(start, System.StringComparison.Ordinal) && !id.Contains("#"))
                costume[id] = Repaint(id, number, change);
        return costume;
    }

    static float Shine(Color c) => .3f * c.r + .59f * c.g + .11f * c.b;

    /// <summary>Leuchtfarben erkennt der Shader an ihrem Ton, sie bleiben beim Umfärben unverändert.</summary>
    static bool Glowing(Color c) =>
        c.g > .88f && (c.b > .85f && c.r < .3f || c.r > .95f && c.b < .3f);

    Dictionary<string, string> GreenDress() =>
        greenDress ??= Costume(
            31,
            c =>
                Glowing(c) || Shine(c) < .16f || Shine(c) > .94f
                    ? c
                    : Color.Lerp(
                        new Color(.03f, .26f, .10f),
                        new Color(.60f, .98f, .34f),
                        Shine(c)
                    ),
            "monkey",
            "dino",
            "parrot"
        );

    Dictionary<string, string> PinkDress() =>
        pinkDress ??= Costume(
            32,
            c =>
            {
                // Bläuliche Töne sind Fell, die mittelhellen davon Stahl
                float shine = Shine(c);
                return Glowing(c) || c.b < c.r + .05f || shine > .5f && shine < .66f
                    ? c
                    : Color.Lerp(
                        new Color(.50f, .08f, .30f),
                        new Color(1, .66f, .84f),
                        Sat(shine * 1.35f)
                    );
            },
            "silverback",
            "ape"
        );

    /// <summary>Jede zweite Wache ist eine Gorilladame: pinkes Fell und eine Blüte statt des Piratenhuts.</summary>
    static bool ApeLady(int guard) => guard % 2 == 1;
}
