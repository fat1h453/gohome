using UnityEngine;

// Seed, Anordnung der Regionen, Geländehöhe und Platzierung.
public sealed partial class Fernlicht
{
    int north = 1; // Biom im Norden
    int east = 2; // Biom im Osten
    int south = 3; // Biom im Süden
    int west = 4; // Biom im Westen
    float nx = 0; // Standort des Inuit
    float nz = 0; // Standort des Inuit
    float hiveX = 0; // Bienenstock
    float hiveZ = 0; // Bienenstock
    float apeX = 0; // Platz des Gorillas
    float apeZ = 0; // Platz des Gorillas
    float ropeAX = 0; // Seil A
    float ropeAZ = 0; // Seil A
    float ropeBX = 0; // Seil B
    float ropeBZ = 0; // Seil B
    float boxX = 0; // Kiste mit dem Schneeanzug
    float boxZ = 0; // Kiste mit dem Schneeanzug
    float gateX = 0; // Tor zur Greifhaken-Route
    float gateZ = 0; // Tor zur Greifhaken-Route
    float bendSign = 1; // Seite, zu der die Greifhaken-Route ausweicht
    float shelfOffset = 0; // seitlicher Versatz der Greifhaken-Route
    float pondA = -172; // Angelteich im ungedrehten Wasserbiom
    float pondC = 14; // Angelteich im ungedrehten Wasserbiom
    float poolX = 32; // Teich im Dschungel
    float poolZ = -25; // Teich im Dschungel
    float mastX = 0; // Funkmast
    float mastZ = 0;
    float mastY = 0;
    float shoreSound = 0; // Sperrzeit zwischen Angriffsgeräuschen
    bool siege = false; // Krabbenüberfall wurde schon ausgelöst
    int worldSeed; // Seed der aktuellen Welt
    int layoutState; // innerer Zustand des Zufallsgenerators
    string seedEntry = ""; // Eingabefeld für den Seed
    string seedNote = ""; // Hinweis unter dem Seed-Feld
    GameObject worldRoot; // Wurzelobjekt der Kollisionskörper
    int pendingWorld = -1; // angeforderter Seed, 0 = zufällig, -1 = keiner

    /// <summary>Bestimmt die Himmelsrichtung eines Punktes: 0 Mitte, 1 Norden, 2 Osten, 3 Süden, 4 Westen.</summary>
    int Side(float a, float c)
    {
        if (RealmPoint(a))
            return 0;
        if (Max(Abs(a), Abs(c)) <= 65)
            return 0;
        if (Abs(a) > Abs(c))
            return a > 0 ? 2 : 4;
        return c > 0 ? 1 : 3;
    }

    /// <summary>Bestimmt das Biom an einem Weltpunkt.</summary>
    int Zone(float a, float c)
    {
        int k = Side(a, c);
        return k == 0 ? 0 : (k == 1 ? north : (k == 2 ? east : (k == 3 ? south : west)));
    }

    /// <summary>Vierteldrehungen zwischen der ursprünglichen und der gewürfelten Lage eines Bioms.</summary>
    int Turn(int k)
    {
        if (k == 0)
            return 0;
        return ((north == k ? 1 : (east == k ? 2 : (south == k ? 3 : 4))) + 4 - k) % 4;
    }

    /// <summary>X-Koordinate eines Punktes, nachdem Biom k an seine gewürfelte Lage gedreht wurde.</summary>
    float RX(int k, float a, float c)
    {
        int r = Turn(k);
        return r == 0 ? a : (r == 1 ? c : (r == 2 ? -a : -c));
    }

    /// <summary>Z-Koordinate, Gegenstück zu RX.</summary>
    float RZ(int k, float a, float c)
    {
        return RX(k, c, -a);
    }

    /// <summary>Rechnet einen Weltpunkt zurück in die ungedrehte Wüste (X). Ab 87 beginnt das Plateau hinter der Schlucht.</summary>
    float DX(float a, float c)
    {
        if (RealmPoint(a))
            return 0;
        return RX(2, a, -c);
    }

    /// <summary>Rechnet einen Weltpunkt zurück in die ungedrehte Wüste (Z). Wird derzeit nirgends aufgerufen.</summary>
    float DZ(float a, float c)
    {
        return RZ(2, -a, c);
    }

    /// <summary>Abstand zum Rand der Insel. Negativ bedeutet innerhalb.</summary>
    float Edge(float a, float c)
    {
        if (RealmPoint(a))
            return RealmEdge(a, c);
        return Min(Dist(a, c), Dist(Max(Abs(a), Abs(c)) - 130, Min(Abs(a), Abs(c)))) - 76;
    }

    /// <summary>Geländehöhe an einem Weltpunkt, einschließlich Teichen, Schlucht und Wüstenplateaus.</summary>
    float H(float wx, float wz)
    {
        if (RealmPoint(wx))
            return RealmGround(wx, wz);
        int k = Zone(wx, wz);
        float a = RX(k, wx, -wz),
            c = RZ(k, -wx, wz);
        float h =
            .63f
            + (.562f * Sin(a * .117f) * Cos(c * .13f) + .317f * Sin(.181f * c + .07f * a))
                * Sat(Abs(Max(Abs(a), Abs(c)) - 65) / 6);
        if (k == 0)
            h = Lerp(h, -1.62f, Curve(Sat((13 - Dist(wx - poolX, wz - poolZ)) / 6)));
        if (k == 3)
            h += Sat((-c - 65) / 54) * (2.94f + 1.56f * Sin(.112f * a));
        if (k == 4)
        {
            h -= Sat((-a - 65) / 46) * 1.04f;
            h = Lerp(h, -1.91f, (17 - Dist(a - pondA, c - pondC)) / 5);
        }
        if (k == 2)
        {
            h +=
                Sat((a - 87) / 13)
                * (1.57f + 1.18f * Sin(a * .178f + c * .091f) + .68f * Sin(c * .29f + a * .124f));
            for (int i = 0; i < peaks.Count; i++)
            {
                Thing p = peaks[i];
                h = Max(h, p.y - 2.65f * Max(0, Dist(wx - p.x, wz - p.z) - 11.5f));
            }
            if (a > 68 && a < 87)
                h = -8;
        }
        return LevelIgloo(wx, wz, h - Max(0, Edge(wx, wz) + 3) * 1.07f);
    }

    /// <summary>Würfelt die Lage der Biome und alle wichtigen Orte aus: Gorilla, Teich, Bienenstock, Seile, Iglu und Kiste.</summary>
    void Shuffle()
    {
        north = 1 + Whole(Rand(0, 3.999f));
        do
        {
            east = 1 + Whole(Rand(0, 3.999f));
        } while (east == north);
        do
        {
            south = 1 + Whole(Rand(0, 3.999f));
        } while (south == north || south == east);
        west = 10 - north - east - south;
        float t = Rand(0, 6.283f),
            r = Rand(22, 56);
        apeX = Sin(t) * r;
        apeZ = Cos(t) * r;
        float poolAngle = t + Rand(1.38f, 4.91f),
            poolRadius = Rand(28, 49);
        poolX = Sin(poolAngle) * poolRadius;
        poolZ = Cos(poolAngle) * poolRadius;
        float a = 0,
            c = 0;
        for (int q = 0; q < 80; q++)
        {
            a = Rand(-55, 55);
            c = Rand(81, 188);
            if (Edge(a, c) < -13)
                break;
        }
        hiveX = RX(1, a, c);
        hiveZ = RZ(1, a, c);
        for (int i = 0; i < 60; i++)
        {
            a = Rand(-55, 55);
            c = Rand(79, 187);
            if (Edge(a, c) > -8)
                continue;
            ropeAX = RX(1, a, c);
            ropeAZ = RZ(1, a, c);
            if (Dist(ropeAX - hiveX, ropeAZ - hiveZ) > 21)
                break;
        }
        for (int i = 0; i < 60; i++)
        {
            a = Rand(-55, 55);
            c = Rand(79, 187);
            if (Edge(a, c) > -8 || Dist(RX(1, a, c) - ropeAX, RZ(1, a, c) - ropeAZ) < 38)
                continue;
            ropeBX = RX(1, a, c);
            ropeBZ = RZ(1, a, c);
            if (Dist(ropeBX - hiveX, ropeBZ - hiveZ) > 21)
                break;
        }
        float best = 999,
            siteA = Rand(-42, 42),
            siteC = Rand(-172, -98);
        for (int i = 0; i < 35; i++)
        {
            a = siteA + Rand(-8, 8);
            c = siteC + Rand(-9, 9);
            if (Edge(a, c) > -18)
                continue;
            float xx = RX(3, a, c),
                zz = RZ(3, a, c),
                cost = 0;
            for (int j = 0; j < 12; j++)
                cost += Abs(H(xx + 5 * Sin(j * .524f), zz + 5 * Cos(j * .524f)) - H(xx, zz));
            if (cost < best)
            {
                best = cost;
                nx = xx + 3;
                nz = zz + 7;
            }
        }
        if (best == 999)
        {
            nx = RX(3, siteA, siteC);
            nz = RZ(3, siteA, siteC);
        }
        mastX = nx - 9;
        mastZ = nz - 8;
        mastY = H(mastX, mastZ);
        gateX = RX(2, 65, 0);
        gateZ = RZ(2, 65, 0);
        bendSign = Rand(0, 1) < .5f ? -1 : 1;
        shelfOffset = Rand(-6, 6);
        t = Rand(0, 6.28f);
        a = 185 + 5 * Sin(t);
        c = -7 * bendSign + shelfOffset + 5 * Cos(t);
        boxX = RX(2, a, c);
        boxZ = RZ(2, a, c);
    }

    /// <summary>Legt eine Greifhaken-Plattform in der Wüste an.</summary>
    void Summit(float a, float b, float c)
    {
        peaks.Add(Spot(RX(2, a, c), b, RZ(2, a, c)));
    }

    /// <summary>Legt eine Bodenplatte an und dreht sie mit ihrem Biom.</summary>
    void Ground(string id, int k, float a, float c)
    {
        Thing t = Spot(RX(k, a, c), 0, RZ(k, a, c));
        t.id = id;
        t.r = k;
        t.a = Turn(k) * 1.57079633f;
        lands.Add(t);
    }

    /// <summary>Platziert ein Objekt mit Zufallsversatz und lässt es weg, wenn es Wege oder wichtige Orte blockieren würde.</summary>
    void Prop(string id, float a, float b, float c, float s, float angle, float radius)
    {
        if (id == "igloo")
            return;
        if (id == "jug")
        {
            c = (c - 2.04f) * bendSign + shelfOffset + 2.04f;
        }
        if (id == "cloud" || id == "peak")
        {
            a += Rand(-7, 7);
            c += Rand(-7, 7);
            angle += Rand(-1, 1);
        }
        if (id == "cloud")
        {
            if (peaks.Count > 0)
            {
                Thing summit = peaks[peaks.Count - 1];
                if (Dist(a - summit.x, c - summit.z) < 34 && Abs(b - summit.y) < 28)
                    return;
            }
            Place(id, a, b, c, s, angle, radius);
            return;
        }
        if (id == "peak")
        {
            Place(id, a, b, c, s, angle, radius);
            return;
        }
        int k = Side(a, c);
        bool plant =
            id == "pine"
            || id == "palm"
            || id == "cactus"
            || id == "bloom"
            || id == "lily"
            || id[0] == 'g'
            || id[0] == 'f'
            || id[0] == 'c' && id != "crate";
        if (plant)
        {
            float spread = id[0] == 'g' ? 7.6f : 16.5f;
            float ax = a + Rand(-spread, spread),
                az = c + Rand(-spread, spread);
            if (Side(ax, az) == k && Edge(ax, az) < -4)
            {
                a = ax;
                c = az;
            }
            angle += Rand(-3, 3);
            s *= Rand(.86f, 1.15f);
        }
        if (!plant && id != "jug" && Dist(a, c) > 15)
        {
            float jx = a + Rand(-10, 10),
                jz = c + Rand(-10, 10);
            if (Side(jx, jz) == k && Edge(jx, jz) < -5)
            {
                a = jx;
                c = jz;
                angle += Rand(-1, 1);
            }
        }
        if (k == 0 && Dist(a - poolX, c - poolZ) < 12)
            return;
        if (k == 4 && id == "lily")
        {
            float theta = Rand(0, 6.283f),
                rad = Rand(9, 12);
            a = pondA + Sin(theta) * rad;
            c = pondC + Cos(theta) * rad;
        }
        if (k == 4 && id != "lily" && Dist(a - pondA, c - pondC) < 17)
            return;
        if (!plant && id != "jug" && id != "lily")
        {
            for (int q = 0; q < 14; q++)
                if (Dist(RX(k, a, c) - creatures[q].ox, RZ(k, a, c) - creatures[q].oz) < 3.5f)
                    return;
        }
        float xx = RX(k, a, c),
            zz = RZ(k, a, c);
        bool low = id[0] == 'g';
        if (
            !low
            && (
                Dist(xx, zz) < 4
                || Dist(xx - apeX, zz - apeZ) < 7
                || Dist(xx - hiveX, zz - hiveZ) < 9
                || Dist(xx - nx + 3, zz - nz + 4) < 14
            )
        )
            return;
        if (
            Dist(xx - ropeAX, zz - ropeAZ) < 3
            || Dist(xx - ropeBX, zz - ropeBZ) < 3
            || Dist(xx - gateX, zz - gateZ) < 7
        )
            return;
        if (k == 2 && id != "jug")
        {
            if (a < 88)
                return;
            for (int j = 0; j < peaks.Count; j++)
                if (Dist(xx - peaks[j].x, zz - peaks[j].z) < 8)
                    return;
        }
        float h = H(xx, zz);
        if (plant && h < -.91f && id != "lily")
            return;
        Place(
            id,
            xx,
            id == "spire" ? -2.16f : (id == "lily" ? -.975f : h),
            zz,
            s,
            angle + Turn(k) * 1.57079633f,
            radius
        );
    }

    /// <summary>Platziert Iglu, Funkmast, Lampen, Gorillaplatz und Bienenstock.</summary>
    void Sites()
    {
        for (int q = 0; q < 15; q++)
        {
            float phase = q * 2.39996f,
                rad = Rand(4.1f, 7.3f);
            Place(
                "lily",
                poolX + Sin(phase) * rad,
                -.972f,
                poolZ + Cos(phase) * rad,
                Rand(.63f, 1.15f),
                phase,
                0
            );
        }
        Place("igloo", nx - 3, H(nx - 3, nz - 7), nz - 7, 1, 0, 3.94f);
        Place("wood", nx - 3, H(nx - 3, nz - 2.45f), nz - 2.45f, .86f, 0, 0);
        Place("relay", mastX, mastY, mastZ, 1, 0, 0);
        Box("relay", mastX, mastY - .25f, mastZ, 1.47f, 12.9f + 60, 1.47f, 0); // der Mast ist einstellbar hoch
        for (int i = -1; i <= 1; i += 2)
        {
            float a = nx - 3 + i * 1.95f,
                c = nz - 1.42f;
            Place("lamp", a, H(a, c), c, 1.12f, 0, 0);
        }
        for (int i = 0; i < 3; i++)
        {
            float a = apeX + (i - 1) * 3.76f,
                c = apeZ + (i == 1 ? 3.2f : 1.29f);
            Place("plantain", a, H(a, c), c, i == 1 ? 1.39f : .91f, i * 1.56f, .43f);
        }
        for (int i = 0; i < 7; i++)
        {
            float t = (i - 3) * .65f,
                a = hiveX + 6.6f * Sin(t),
                c = hiveZ - 6.6f * Cos(t);
            float size = 1 + .22f * Cos(t * 4);
            Place("honeycomb", a, H(a, c), c, size, -t, 0);
            Box("comb", a, H(a, c) - .16f, c, 2.84f * size, 2.86f * size, .66f, -t);
        }
    }

    /// <summary>Erzeugt einen einfachen Punkt in der Welt.</summary>
    Thing Spot(float a, float b, float c)
    {
        Thing t = new Thing();
        t.x = a;
        t.y = b;
        t.z = c;
        return t;
    }

    /// <summary>Nimmt ein Objekt endgültig in die Welt auf, samt Hindernis und Licht.</summary>
    void Place(string id, float a, float b, float c, float s, float angle, float radius)
    {
        Thing t = Spot(a, b, c);
        t.id = id;
        t.s = s;
        t.a = angle;
        t.r = radius;
        props.Add(t);
        if (id == "pine" || id == "palm" || id == "canopy0" || id == "canopy1" || id == "canopy2")
            rocks.Add(t);
        StaticHull(t);
        if (id == "wood")
            fires.Add(t);
        if (id == "wood" || id == "lamp" || id == "bloom" || id == "ruin")
        {
            Thing fixture = Spot(a, bHeight(id, b, s), c);
            fixture.id = id;
            fixture.s =
                id == "bloom" ? -1.08f : (id == "wood" ? -1.5f : (id == "ruin" ? -.92f : 1.04f));
            fixtures.Add(fixture);
        }
    }

    /// <summary>Höhe der Lichtquelle über dem Boden eines Objekts.</summary>
    float bHeight(string id, float b, float size)
    {
        return b
            + size
                * (id == "lamp" ? 1.62f : (id == "ruin" ? 2.52f : (id == "wood" ? .76f : 1.03f)));
    }

    /// <summary>
    /// Wählt die acht wichtigsten Lichtquellen für den Shader aus. Ab welchem Abstand jede Art leuchtet, steht in
    /// Rendering/Fernlicht.Glow.cs.
    /// </summary>
    void Illuminate()
    {
        ShareStorm();
        ShareGlow();
        for (int j = 0; j < 8; j++)
        {
            localLights[j].r = 1e9f;
            localLights[j].s = 0;
        }
        for (int j = 0; j < fixtures.Count; j++)
        {
            Thing lamp = fixtures[j];
            bool fire = lamp.id == "wood";
            float distance = fire
                ? Sq(lamp.x - cx) + Sq(lamp.z - cz) + Sq(lamp.y - cy)
                : Sq(lamp.x - x) + Sq(lamp.z - z) + Sq(lamp.y - y);
            OfferLight(
                lamp.x,
                lamp.y,
                lamp.z,
                lamp.s * LightFade(LightRange(lamp.id), lamp.x, lamp.y, lamp.z),
                distance
            );
        }
        LightCrashSite();
        LightIgloo();
        // Die Früchte am Gorillaplatz gehen jeder anderen Lichtquelle vor
        float ape = Sat((cfg.glowApe - D(apeX, apeZ)) * .21f);
        for (int j = 0; j < 3; j++)
        {
            float a = apeX + (j - 1) * 3.76f,
                c = apeZ + (j == 1 ? 3.2f : 1.29f);
            OfferLight(a, H(a, c) + (j == 1 ? 4.6f : 3.1f), c, 1.19f * ape, -1);
        }
    }

    /// <summary>Baut die Welt aus dem aktuellen Seed auf. Die Reihenfolge der Schritte ist Teil des Seeds.</summary>
    void Layout()
    {
        iglooLevel = false;
        canisterShift = 0;
        doorCanister = null;
        for (int q = 0; q < 64; q++)
        {
            pondA = Rand(-182, -100);
            pondC = Rand(-50, 50);
            if (Edge(pondA, pondC) < -21)
                break;
        }
        Summit(96, 5, shelfOffset);
        Summit(116, 11, shelfOffset + 17 * bendSign);
        Summit(139, 17, shelfOffset - 5 * bendSign);
        Summit(162, 23, shelfOffset + 12 * bendSign);
        Summit(185, 29, shelfOffset - 7 * bendSign);
        for (int i = 0; i < 8; i++)
            localLights.Add(Spot(0, 0, 0));
        for (int i = 0; i < 200; i++)
            motes.Add(new Particle());
        Beast(1, "fox", -17, 85, 2);
        Beast(1, "squirrel", 29, 123, 2);
        Beast(1, "squirrel", -36, 108, 2);
        Beast(1, "fox", 43, 164, 2);
        Beast(2, "beetle", 107, -8, 3);
        Beast(2, "beetle", 129, 9, 3);
        Beast(2, "beetle", 165, -11, 3);
        Beast(3, "wolf", -11, -81, 3);
        Beast(3, "wolf", 16, -111, 3);
        Beast(3, "wolf", -24, -133, 4);
        Beast(4, "crab", -81, 8, 3);
        Beast(4, "crab", -109, -19, 4);
        Beast(4, "crab", -146, 18, 4);
        Beast(6, "gorilla", apeX, apeZ, 9);
        float school = Rand(0, 6.28f);
        for (int i = 0; i < 7; i++)
        {
            float spread = Rand(3, 7);
            Beast(
                5,
                "fish",
                pondA + spread * Sin(school + i * 2.38f),
                pondC + spread * Cos(school + i * 2.38f),
                1
            );
        }
        for (int i = 0; i < 8; i++)
            Beast(4, "crab", -114 + Rand(-12, 12), Rand(-22, 22), 3);
        float flank = Rand(-1.22f, 1.22f);
        if (
            Edge(nx + Sin(flank) * 16, nz + Cos(flank) * 16) > -5
            || Zone(nx + Sin(flank) * 16, nz + Cos(flank) * 16) != 3
        )
            flank = Atan2(-nx, -nz);
        creatures[9].ox = nx + Sin(flank) * 16;
        creatures[9].oz = nz + Cos(flank) * 16;
        ReadLand();
        Sites();
        BuildHulls();
        PlaceDecor();
        PlaceNewSpecies();
        PlaceRodRoute();
        PlaceTerminal();
        HideDesertCanisters();
        PlaceIglooRoom();
        PlaceBoulder();
        PlaceTreeHulls();
        PlaceRealm();
        ResetStations();
        ClearHazards();
        ResetWorld(0);
    }

    /// <summary>Erzeugt einen neuen zufälligen Seed.</summary>
    int FreshSeed()
    {
        return 1 + ((System.Guid.NewGuid().GetHashCode() & 0x7fffffff) % 999999999);
    }

    /// <summary>Setzt den Seed (0 = zufällig) und würfelt die Welt aus. Vermeidet zweimal hintereinander dieselbe Biom-Anordnung.</summary>
    void Roll(int requested)
    {
        iglooLevel = false; // sonst verschiebt das Plateau der vorigen Welt das neue Iglu, trotz gleichem Seed
        int previous = LastLayout();
        do
        {
            worldSeed = requested > 0 ? requested : FreshSeed();
            layoutState = worldSeed;
            Rand(0, 1);
            Rand(0, 1);
            Shuffle();
        } while (requested == 0 && north * 100 + east * 10 + south == previous);
        Remember(north * 100 + east * 10 + south);
        seedEntry = worldSeed.ToString();
    }

    /// <summary>Zuletzt gespielte Biom-Anordnung.</summary>
    int LastLayout()
    {
        return PlayerPrefs.GetInt("fernlicht.layout", 0);
    }

    /// <summary>Merkt sich die Biom-Anordnung.</summary>
    void Remember(int layout)
    {
        PlayerPrefs.SetInt("fernlicht.layout", layout);
        PlayerPrefs.Save();
    }

    /// <summary>Baut die Welt im laufenden Spiel neu und behält Ausrüstung, Quest und Werte.</summary>
    void RebuildWorld(int requested)
    {
        if (worldRoot)
        {
            worldRoot.SetActive(false);
            Destroy(worldRoot);
        }
        int oldStage = stage,
            oldRopes = ropes;
        bool kit = coat,
            pole = rod,
            gun = laser,
            sting = stinger,
            shoes = boots,
            friend = apeFollows;
        int oldEnding = ending;
        float hp = life,
            hydration = water,
            warmth = heat;
        lands.Clear();
        props.Clear();
        rocks.Clear();
        peaks.Clear();
        fixtures.Clear();
        localLights.Clear();
        fires.Clear();
        creatures.Clear();
        motes.Clear();
        solids.Clear();
        gridStale = true;
        actors.Clear();
        pickups.Clear();
        oldSave = false;
        Roll(requested);
        Layout();
        stage = oldStage;
        ropes = oldRopes;
        coat = kit;
        rod = pole;
        laser = gun;
        stinger = sting;
        boots = shoes;
        ending = oldEnding;
        apeFollows = friend;
        ResetVisit();
        ResetJungle();
        RestGorilla();
        if (stage >= StageFish)
        {
            creatures[14].health = 0;
            StartRespawn(creatures[14]);
        }
        life = hp;
        water = hydration;
        heat = warmth;
        injury = Sat((95 - life) / 76);
        oldSave = false;
        sprintBlend = 0;
        airBlend = 0;
        landDip = 0;
        landingStage = 1;
        slot = 0;
        fishIndex = -1;
        beeFall = 0;
        catchTime = 0;
        snowballFlying = false;
        guardBlend = 0;
        guardYaw = Atan2(-nx, -nz);
        guardPitch = 0;
        inuitBeamTimer = 0;
        inuitShotCooldown = 0;
        feedbackTimer = 0;
        speechTimer = 0;
        conversation = 0;
        wasAtFire = false;
        Nearby();
        BuildWorldBodies();
        seedNote = "New terrain ready. Gear and progress kept.";
    }

    /// <summary>Erkennt Pflanzen. Sie verwenden ein eigenes Material.</summary>
    static bool IsPlant(string id) =>
        id.StartsWith("grass", System.StringComparison.Ordinal)
        || id.StartsWith("fern", System.StringComparison.Ordinal)
        || id.StartsWith("canopy", System.StringComparison.Ordinal)
        || id == "palm"
        || id == "pine";
}
