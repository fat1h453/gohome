using UnityEngine;

// Das Ritter-Universum: eine schwebende Wieseninsel mit großer Holzburg. Es liegt weit neben der eigentlichen Welt
// (RealmX), so gelten dieselben Regeln für Laufen, Kollision und Kamera. Solange die Figur hier ist, stehen Klima und
// Tiere zu Hause still. Bewohner: Creatures/Fernlicht.Knights.cs. Modelle: Blender/build_realm_models.py.
public sealed partial class Fernlicht
{
    const float RealmX = 4000, // Mitte der Insel, z ist dort 0
        CourtHalf = 18, // halbe Breite des Burghofs
        KeepZ = -9; // Mitte der Thronhalle

    /// <summary>Ein Weltpunkt gehört zum Ritter-Universum.</summary>
    static bool RealmPoint(float a) => a > RealmX - 1500;

    bool InRealm => RealmPoint(x);

    /// <summary>Boden der Insel: Wiese, Graben mit Brücke, Hallenboden und Thronpodest mit sanften Rampen.</summary>
    float RealmGround(float a, float c)
    {
        if (PlaceAt(c) != PlaceCastle)
            return StoryGround(a, c);
        a -= RealmX;
        float far = Dist(a, c),
            hall = c - KeepZ;
        if (Abs(a) < 8.2f && Abs(hall) < 7.6f)
        {
            float floor = .24f * Sat((7.6f - hall) / .9f) * Sat((8.2f - Abs(a)) * 6);
            float dais = Sat((-2.6f - hall) / 1.3f) * Sat((3.7f - Abs(a)) / .7f);
            return floor + .6f * dais;
        }
        if (far > 29.5f && far < 35.5f)
        {
            if (c > 0 && Abs(a) < 2.25f)
                return .1f * Sat((far - 28.6f) * 1.4f) * Sat((36.6f - far) * 1.4f);
            return -1.15f * Sat(Min(far - 29.5f, 35.5f - far));
        }
        return RealmRelief(a, c, far) + (far < 64 ? 0 : -.4f * Sat((far - 64) / 8) - Max(0, far - 72) * .65f);
    }

    // Feste Plätze auf der Außenwiese, die eben bleiben: Schlafplatz des Drachen und Lager des Trolls. x, z, Halbmesser
    static readonly Vector3[] RealmFlats = { new Vector3(13, 47, 6), new Vector3(-20.5f, 49, 7.5f) };

    /// <summary>
    /// Sanfte Hügel auf der Wiese jenseits des Grabens. Burg, Graben, der Streifen von der Brücke zum Landeplatz und die
    /// festen Plätze bleiben auf Höhe 0, damit alle Wege, Szenen und Ablagen dort stimmen. Verbraucht keinen Zufall.
    /// a und c relativ zur Burg, dieselbe Welle steht für die Farben in Blender/world_sites.py (realm_land).
    /// </summary>
    float RealmRelief(float a, float c, float far)
    {
        if (cfg.realmHills <= 0 || far <= 37 || far >= 69)
            return 0;
        float k = Curve(Sat((far - 37) / 9)) * (1 - Curve(Sat((far - 60) / 9)));
        if (c > 0)
            k *= Curve(Sat((Abs(a) - 6) / 6));
        foreach (Vector3 flat in RealmFlats)
            k *= Curve(Sat((Dist(a - flat.x, c - flat.y) - flat.z) / 6));
        return cfg.realmHills
            * k
            * (.5f + .3f * Sin(a * .121f + 1.3f) * Cos(c * .104f - .6f) + .2f * Sin(a * .067f - c * .083f + 2.1f));
    }

    Vector3[] realmFlat, // Punkte der Insel aus dem Modell, ohne Hügel
        realmShaped;
    float realmShapedFor; // Hügelhöhe, für die das Modell gerade gebaut ist

    /// <summary>
    /// Hebt die Punkte des Inselmodells um dieselben Hügel an, auf denen die Figur läuft. So passen Bild und Boden immer
    /// zusammen, auch wenn der Regler "Meadow hills" sich ändert. Gras, Blumen und Steine wandern mit.
    /// </summary>
    void ShapeRealm()
    {
        if (realmFlat != null && realmShapedFor == cfg.realmHills || !meshes.TryGetValue("realmLand", out Mesh land))
            return;
        if (realmFlat == null)
        {
            realmFlat = land.vertices;
            realmShaped = new Vector3[realmFlat.Length];
        }
        realmShapedFor = cfg.realmHills;
        for (int i = 0; i < realmFlat.Length; i++)
        {
            Vector3 p = realmFlat[i];
            p.y += RealmRelief(p.x, p.z, Dist(p.x, p.z));
            realmShaped[i] = p;
        }
        land.vertices = realmShaped;
        land.RecalculateBounds();
    }

    /// <summary>Rand der Insel und Ufer des Grabens, dort geht es nicht weiter. Negativ bedeutet begehbar.</summary>
    float RealmEdge(float a, float c)
    {
        if (PlaceAt(c) != PlaceCastle)
            return StoryEdge(a, c);
        a -= RealmX;
        float far = Dist(a, c);
        bool bridge = c > 0 && Abs(a) < 2.05f;
        // Die Kuppel des geparkten UFOs, hinein geht es nur im Sprung
        float dome = ufoParked ? 2.5f - Dist(a - parkSpot.x, c - parkSpot.z) - 2.36f : -9;
        // Die Eiszelle ist fest, auch wenn sie schwebt
        if (inuitJailed)
            dome = Max(dome, CellRadius + .35f - Dist(a - CellSpot.x, c - CellSpot.z) - 2.36f);
        // Das Lagerfeuer des Trolls
        if (TrollPresent)
            dome = Max(dome, 1.05f - Dist(a - CampSpot.x, c - CampSpot.y) - 2.36f);
        float moat = bridge ? -9 : Min(far - 29.3f, 35.7f - far) - 2;
        return Max(dome, Max(far - 61, moat));
    }

    /// <summary>Hindernisse der Burg. Läuft in Layout nach allem anderen und verbraucht keinen Zufall.</summary>
    void PlaceRealm()
    {
        void Block(float a, float c, float wide, float deep, float high, float low = -1)
        {
            Box("realm", RealmX + a, low, c, wide, high - low, deep, 0);
        }
        // Mauern, vorne mit Lücke für das Tor, und Ecktürme
        Block(0, -CourtHalf, 2 * CourtHalf, 1, 5);
        for (int s = -1; s <= 1; s += 2)
        {
            Block(CourtHalf * s, 0, 1, 2 * CourtHalf, 5);
            Block(10.6f * s, CourtHalf, 15, 1, 5);
            Block(3.1f * s, CourtHalf, 1.3f, 3, 7.3f);
            Block(2.15f * s, CourtHalf + 2.4f, .3f, 2, 4.8f);
            for (int end = -1; end <= 1; end += 2)
                Block(CourtHalf * s, CourtHalf * end, 5.6f, 5.6f, 9);
            // Thronhalle: Seitenwände, Säulen, Fassade
            Block(8 * s, KeepZ + .1f, .8f, 13.4f, 7.5f);
            Block(6.4f * s, KeepZ + 6.7f, 3.4f, .8f, 7.5f);
            foreach (float at in new[] { 6.2f, 2, -2.2f })
                Block(4.6f * s, KeepZ + at, .75f, .75f, 7.5f);
            Block(.8f * s, KeepZ - 5.55f, 1.15f, 1, 2.9f);
        }
        Block(0, KeepZ - 6.6f, 16.6f, .8f, 12);
        Block(0, CourtHalf, 6.6f, 3, 7.3f, 5.3f);
        for (int i = 0; i < RealmBarrels.Length; i++)
            Block(RealmBarrels[i].x, RealmBarrels[i].y, .8f, .8f, .9f);
        // Die Bäume reichen auch bei hoch eingestellten Hügeln vom Boden bis über den Kopf
        foreach (Vector2 tree in RealmTrees)
            Block(tree.x, tree.y, .6f, .6f, 6);
        PlaceApeTrees();
        PlaceApothecary((a, c, wide, deep, high) => Block(a, c, wide, deep, high));
        PlaceSmithy((a, c, wide, deep, high) => Block(a, c, wide, deep, high));
    }

    static readonly Vector2[] RealmBarrels =
    {
        new Vector2(14.8f, 9.5f),
        new Vector2(14.6f, 10.6f),
        new Vector2(-14.7f, 13.4f),
        new Vector2(10.3f, -13.6f),
        new Vector2(-10.4f, -14.2f),
    };

    static readonly Vector2[] RealmTrees =
    {
        new Vector2(-12, 44),
        new Vector2(-24, 40),
        new Vector2(27, 41),
        new Vector2(-40, 22),
        new Vector2(44, 12),
        new Vector2(-50, -8),
        new Vector2(41, -28),
        new Vector2(-34, -38),
        new Vector2(10, -48),
        new Vector2(-12, -54),
        new Vector2(54, -8),
        new Vector2(-14, 57),
    };

    /// <summary>Platz, an dem der Drache neben dem Weg auf die Figur wartet.</summary>
    Vector3 DragonBed() => new Vector3(RealmX + 13, 1.72f * cfg.dragonSize + .16f, 47);

    void EnterRealm()
    {
        x = RealmX;
        z = 90;
        realmVisited = true;
        apeFollows = false; // der Gorilla bleibt zu Hause und wartet am Bananenbaum
        ResetCompanion();
        CallBackElves();
        PopulateRealm();
    }

    void LeaveRealm()
    {
        x = 0;
        z = 0;
        realmGreeted = false;
        // Ein hier aufgestellter Respawnkanister käme sonst nie zurück
        if (starPlaced && RealmPoint(starAt.x))
        {
            starPlaced = false;
            starOwned = true;
        }
    }

    void GreetVisitor()
    {
        Sound("fanfare", .8f * cfg.realmVolume);
        Remark("feedback.realm", 4);
    }

    /// <summary>Sprung ins Ritter-Universum ohne Flug (Debug-Menü).</summary>
    void JumpToRealm()
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        EnterRealm();
        WarpTo(RealmX, 47, 0);
        yaw = dir = 3.1415927f;
        dragonFrom = dragonAt = AboveFigure();
        dragonGrip = 0;
        StartAct(DragonRests);
        GreetVisitor();
    }

    /// <summary>Alles, was im Ritter-Universum an die Stelle von Klima und Tieren tritt.</summary>
    void RealmLife(float dt)
    {
        FlySnowball(dt); // sonst bliebe ein Schneeball hier in der Luft stehen und sperrte jeden weiteren Wurf
        TickStow(dt);
        TickStarSky(dt);
        TickAntenna(dt);
        TickKnights(dt);
        TickArrivalFists();
        TickCastleRules(dt);
        TickElves(dt);
        StoryMood(out float gold, out float wet);
        leaf = Lerp(leaf, gold, dt * 1.35f); // in der Burg warmes, goldenes Licht wie im Herbst
        dust = Lerp(dust, 0, dt * 1.35f);
        snow = Lerp(snow, 0, dt * 1.35f);
        tide = Lerp(tide, wet, dt * 1.35f);
        heat = Max(0, heat - cfg.cooling * dt);
        water = Min(100, water + cfg.hydration * dt);
    }

    /// <summary>Zeichnet Insel, Burg und Himmel. Nur, wenn die Kamera dort ist.</summary>
    void DrawRealm()
    {
        if (!InRealm || cz > 600)
            return;
        void Place(string id, float a, float b, float c, float turn = 0, float wide = 1)
        {
            Put(id, RealmX + a, b, c, turn, 0, 0, wide, 1, 1, false);
        }
        ShapeRealm();
        Place("realmLand", 0, 0, 0);
        Place("realmBridge", 0, .02f, 32.5f);
        // Mauerstücke: je Seite sechs, vorne zwei gestreckte neben dem Tor
        for (int i = 0; i < 6; i++)
        {
            float at = -15 + 6 * i;
            Place("woodWall", at, 0, -CourtHalf, 3.1415927f);
            Place("woodWall", CourtHalf, 0, at, 1.5707963f);
            Place("woodWall", -CourtHalf, 0, at, -1.5707963f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Place("woodWall", 6.9f * s, 0, CourtHalf, 0, 1.13f);
            Place("woodWall", 13.7f * s, 0, CourtHalf, 0, 1.13f);
            for (int end = -1; end <= 1; end += 2)
            {
                Place("woodTower", CourtHalf * s, 0, CourtHalf * end, s * .4f + end);
                DrawRealmFlag(
                    new Vector3(RealmX + CourtHalf * s, 16.2f, CourtHalf * end),
                    1.5f,
                    s + end
                );
            }
            DrawTorch(3.4f * s, CourtHalf + 3.6f);
            DrawTorch(2.4f * s, 26.8f);
            DrawTorch(5.8f * s, KeepZ + 8.2f);
            DrawTorch(3.7f * s, KeepZ - 3.2f);
            DrawRealmFlag(new Vector3(RealmX + 3.4f * s, 8.9f, CourtHalf + 1.5f), 1.2f, s);
        }
        Place("woodGate", 0, 0, CourtHalf);
        Place("woodKeep", 0, 0, KeepZ);
        for (int s = -1; s <= 1; s += 2)
        {
            Place("woodThrone", .8f * s, .84f, KeepZ - 5.5f);
            Place("royalStool", .8f * s, .84f, KeepZ - 4.88f);
        }
        for (int i = 0; i < RealmBarrels.Length; i++)
            Place("woodBarrel", RealmBarrels[i].x, 0, RealmBarrels[i].y, i);
        for (int i = 0; i < RealmTrees.Length; i++)
        {
            float size = 1 + .22f * Sin(i * 2.3f);
            Put(
                "realmTree",
                RealmX + RealmTrees[i].x,
                H(RealmX + RealmTrees[i].x, RealmTrees[i].y) - .06f,
                RealmTrees[i].y,
                i * 1.7f,
                .015f * Sin(clock * .9f + i),
                0,
                size,
                size,
                size,
                false
            );
        }
        // Schießstand der Büffel
        for (int i = 0; i < RangeCount; i++)
        {
            Vector3 target = RangeTarget(i);
            Put("woodTarget", target.x, 0, target.z, -1.5707963f, 0, 0, 1, 1, 1, false);
        }
        // Wolken unter und um die Insel, sie schwebt im Himmel
        for (int i = 0; i < 16; i++)
        {
            float turn = i * .3927f + clock * .004f,
                away = 105 + 34 * Sin(i * 2.1f);
            Put(
                "cloud",
                RealmX + Sin(turn) * away,
                -26 + 19 * Sin(i * 1.7f),
                Cos(turn) * away,
                i,
                0,
                0,
                2.6f,
                1.5f,
                2.6f,
                false
            );
        }
        DrawKnights();
        DrawSmithy();
        DrawSnail();
        DrawApothecary();
        DrawPrison();
        DrawTrollCamp();
    }

    void DrawTorch(float a, float c)
    {
        float ground = H(RealmX + a, c);
        Put("woodTorch", RealmX + a, ground, c, a, 0, 0, 1, 1, 1, false);
        DrawFlames(new Vector3(RealmX + a, ground + 1.7f, c), .55f, 3, .09f);
        DrawGlow(
            new Vector3(RealmX + a, ground + 2, c),
            2.2f,
            .35f + .35f * (1 - daylight),
            new Color(1, .62f, .22f)
        );
    }

    /// <summary>Flackernde Flammenzungen, auch für die Feuerstellen der Elfen.</summary>
    void DrawFlames(Vector3 at, float high, int count, float spread)
    {
        Matrix4x4 before = parent;
        for (int i = 0; i < count; i++)
        {
            float turn = i * 6.2831853f / count + .4f * Sin(clock * 2 + i),
                grow =
                    high * (.72f + .28f * Sin(clock * (9 + i) + i * 2.1f)) * (i == 0 ? 1.25f : .9f);
            parent = Matrix4x4.TRS(
                at + new Vector3(Sin(turn) * spread, 0, Cos(turn) * spread),
                Rotation(
                    clock * (i % 2 == 0 ? 3 : -4) + i,
                    .12f * Sin(clock * 6 + i),
                    .12f * Cos(clock * 7 + i)
                ),
                new Vector3(high * .8f, grow, high * .8f)
            );
            DrawGlowing("emberFlame");
        }
        parent = before;
    }

    /// <summary>Fahne aus vier Streifen, durch die eine Welle läuft.</summary>
    void DrawRealmFlag(Vector3 at, float size, float phase)
    {
        Matrix4x4 strip = Matrix4x4.TRS(
            at,
            Rotation(.6f + .25f * Sin(clock * .4f), 0, 0),
            Vector3.one * size
        );
        for (int i = 0; i < 5; i++)
        {
            strip *= Matrix4x4.Rotate(
                Rotation(.34f * Sin(clock * 4.2f + phase - i * 1.1f), 0, -.03f)
            );
            parent = strip;
            Put("woodFlag", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            strip *= Matrix4x4.Translate(new Vector3(.4f, 0, 0));
        }
    }
}
