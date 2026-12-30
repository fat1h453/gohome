using UnityEngine;

// Herstellung des Diamanten: Der Erfinder-Affe baut den Magneten um und zeigt auf seinem schwebenden Monitor, welche
// Teile er braucht. Der ausgerichtete Schild zieht sie im passenden Biom an, besiegte Tiere verlieren sie ebenfalls. Mit
// drei Teilen tüftelt er, danach fehlt noch der Schnabel der Nachteule. Am Ende mischt er bunte Flüssigkeiten, tanzt,
// duckt sich, und aus der Explosion entsteht der Diamant. Modelle: Blender/build_tale_models.py, Funktion workshop.
// Regler: Debug-Seite "Diamond Quest".
public sealed partial class Fernlicht
{
    const int PartFlake = 0, // Schneeflocke, Winter
        PartScrew = 1, // Käferschraube, Dschungel
        PartClam = 2, // rauchende Muschel, Wasser
        PartBeak = 3, // Schnabel der Nachteule, Herbst
        PartKinds = 4;
    const int CraftNone = 0,
        CraftParts = 1, // drei Teile fehlen
        CraftBeak = 2, // der Schnabel fehlt
        CraftDone = 3; // der Diamant ist fertig
    const int ActNone = 0,
        ActTune = 1, // baut den Magneten um
        ActTinker = 2, // tüftelt an den drei Teilen
        ActBrew = 3, // mischt, tanzt, Explosion
        ActShow = 4; // der Diamant schwebt vor der Kamera
    float TuneSeconds => cfg.analysisTime;
    const float TinkerSeconds = 6.5f,
        BrewDance = .4f, // Anteile von brewTime: Beginn des Tanzes
        BrewDuck = .8f, // er geht in die Hocke
        BrewBoom = .95f; // Explosion

    static readonly string[] PartModels = { "partFlake", "partScrew", "partClam", "partBeak" };
    static readonly string[] Flasks = { "flaskA", "flaskB", "flaskC", "flaskD", "flaskE" };
    static readonly Color[] Liquids =
    {
        new Color(1, .24f, .56f),
        new Color(.3f, .96f, .36f),
        new Color(1, .56f, .12f),
        new Color(.24f, .62f, 1),
        new Color(.76f, .36f, 1),
    };

    int craft; // Stand der Suche, steht im Spielstand
    int partsHave; // Bitmuster der gesammelten Teile
    int craftAct;
    float craftTime;
    float partPause; // Zeit bis zum nächsten Versuch des Magneten (s)
    int partFlies = -1; // Teil, das gerade zum Schild fliegt
    float partTime;
    Vector3 partFrom;
    bool partDropped; // ein besiegtes Tier hat ein Teil verloren
    int partKind;
    Vector3 partDrop;
    Vector3 partDropFrom;
    float partDropClock;
    float craftDuck; // Hocke des Erfinders, 0 bis 1
    float craftHands; // Hände über dem Kopf
    bool craftBoomed;
    bool craftHinted; // Hinweis auf die fehlenden Teile bei diesem Besuch

    bool HasPart(int part) => (partsHave & 1 << part) != 0;

    bool NeedsPart(int part) =>
        !HasPart(part)
        && (craft == CraftParts && part != PartBeak || craft == CraftBeak && part == PartBeak);

    bool AllThree => (partsHave & 7) == 7;

    /// <summary>Ab dem Magneten bleibt der Erfinder als Freund bei seiner Werkstatt.</summary>
    bool Crafting(Animal e) =>
        e != null && e == inventor && JunglePeace;

    /// <summary>Vergisst die ganze Suche: neues Spiel oder Laden ohne Spielstand.</summary>
    void ResetTale()
    {
        ResetContinuation();
        shieldOwned = shieldDropped = ufoInIgloo = ufoHome = false;
        magnetState = MagnetNone;
        craft = CraftNone;
        partsHave = 0;
        partDropped = trollWarned = false;
        partFlies = -1;
        shieldUp = 0;
        EndCraft();
    }

    void EndCraft()
    {
        craftAct = ActNone;
        craftTime = craftDuck = craftHands = 0;
        craftBoomed = false;
    }

    // ---------------------------------------------------------------- Teile

    int BiomePart =>
        biome == BiomeSnow ? PartFlake
        : biome == BiomeJungle ? PartScrew
        : biome == BiomeWater ? PartClam
        : -1;

    float PartChance(int part) =>
        part == PartFlake ? cfg.chanceFlake
        : part == PartScrew ? cfg.chanceScrew
        : part == PartClam ? cfg.chanceClam
        : cfg.chanceBeak;

    /// <summary>Der ausgerichtete Magnet versucht es in festen Abständen, die Wahrscheinlichkeit gilt je Versuch.</summary>
    void TickParts(float dt)
    {
        if (partFlies >= 0)
        {
            partTime += dt / Max(.2f, cfg.partFlight);
            if (partTime < 1)
                return;
            GainPart(partFlies, shieldAt);
            partFlies = -1;
            return;
        }
        if (partDropped && state == StatePlaying && clock - partDropClock > DropSeconds)
        {
            Vector3 item = Hover(partDrop, partDropClock, out _, out _, out _) + Vector3.up * .3f;
            if (WithinPickup(partDrop))
            {
                partDropped = false;
                GainPart(partKind, item);
            }
            else if (MagnetCollects(item))
            {
                partDropped = false;
                partFrom = item;
                partFlies = partKind;
                partTime = 0;
                return;
            }
        }
        int part = BiomePart;
        if (
            magnetState != MagnetTuned
            || shieldUp < .9f
            || part < 0
            || !NeedsPart(part)
            || (partDropped && partKind == part)
            || Visiting
        )
        {
            partPause = Min(partPause, Max(.2f, cfg.partEvery));
            return;
        }
        partPause -= dt;
        if (partPause > 0)
            return;
        partPause = Max(.2f, cfg.partEvery);
        Sound("magnetHum", .4f);
        if (Random.Range(0f, 100f) >= PartChance(part))
            return;
        PullPart(part);
    }

    void PullPart(int part)
    {
        partFlies = part;
        partTime = 0;
        float turn = dir + Random.Range(-.5f, .5f),
            far = 13,
            a = x + Sin(turn) * far,
            c = z + Cos(turn) * far;
        // Flocken fallen vom Himmel, Schrauben und Muscheln lösen sich vom Boden
        partFrom = new Vector3(a, part == PartFlake ? y + 9 : Max(H(a, c), -1) + .2f, c);
        Sound("magnetHum", .8f);
        Burst(
            partFrom.x,
            partFrom.y,
            partFrom.z,
            part == PartFlake ? "flake" : "kitGlowSpark",
            12,
            .08f
        );
    }

    void GainPart(int part, Vector3 at)
    {
        if (HasPart(part))
            return;
        partsHave |= 1 << part;
        shieldJolt = .5f;
        Sound("magnetClang", .8f);
        Sound("reward", .5f);
        Burst(at.x, at.y, at.z, "kitGlowSpark", 16, .07f);
        Feedback(
            Txt(
                part switch
                {
                    PartFlake => "feedback.partFlake",
                    PartScrew => "feedback.partScrew",
                    PartClam => "feedback.partClam",
                    _ => "feedback.partBeak",
                }
            ),
            3,
            true
        );
        if (craft == CraftParts && AllThree)
            Remark("feedback.partsAll", 4);
    }

    /// <summary>
    /// Besiegte Tiere verlieren fehlende Teile: die Käfer (sie leben in der Wüste) die Schraube, Tiere aus Winter und Wasser Flocke und
    /// Muschel, die Nachteule ihren Schnabel.
    /// </summary>
    void DropPart(Animal e)
    {
        int part =
            e.kind == KindOwl ? PartBeak
            : e.kind == KindBeetle ? PartScrew
            : SpeciesOf(e).biome == BiomeSnow ? PartFlake
            : SpeciesOf(e).biome == BiomeWater && e.kind != KindFish ? PartClam
            : -1;
        if (
            part < 0
            || partDropped
            || partFlies == part
            || !NeedsPart(part)
            || Random.Range(0f, 100f) >= PartChance(part)
        )
            return;
        partDropped = true;
        partKind = part;
        partDropFrom = new Vector3(e.x, e.y + 1, e.z);
        partDrop = LootPlace(e);
        partDropClock = clock;
        Sound("reward", .4f);
        Burst(e.x, e.y + 1, e.z, "kitGlowSpark", 14, .08f);
        Remark("feedback.partFalls", 2.6f);
    }

    /// <summary>Ein Teil in der Mitte von pose, etwa size groß.</summary>
    void DrawPart(int part, Matrix4x4 pose, float size)
    {
        parent = pose * Matrix4x4.Scale(Vector3.one * (size * 2));
        Put(PartModels[part], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (part != PartClam)
            return;
        // Die Muschel raucht immer
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Repeat(clock * .5f + i * .2f, 1);
            Vector3 at = pose.MultiplyPoint3x4(new Vector3(0, .1f * size, .12f * size));
            DrawGlow(
                at
                    + new Vector3(
                        .12f * Sin(i * 2.3f + clock),
                        1.5f * t,
                        .12f * Cos(i * 1.9f + clock)
                    ) * size,
                (.35f + 1.1f * t) * size,
                .28f * Sin(t * 3.1415927f),
                new Color(.82f, .76f, .9f)
            );
        }
    }

    /// <summary>Gesammelte Teile haften am Magneten, bis der Erfinder sie bekommt.</summary>
    void DrawStuckParts(Matrix4x4 seat)
    {
        int shown = 0;
        for (int part = 0; part < PartKinds; part++)
        {
            bool carried =
                HasPart(part) && (part == PartBeak ? craft == CraftBeak : craft == CraftParts);
            if (!carried || craftAct == ActTinker || craftAct == ActBrew)
                continue;
            float turn = -.9f + .9f * shown++;
            DrawPart(
                part,
                seat
                    * Matrix4x4.TRS(
                        new Vector3(.2f * Sin(turn), .2f + .11f * Cos(turn), .09f),
                        Quaternion.Euler(
                            12 * Sin(clock * 3 + part),
                            25 * Sin(clock * 1.7f + part),
                            -turn * 40
                        ),
                        Vector3.one
                    ),
                .2f
            );
        }
    }

    void DrawParts()
    {
        if (partFlies >= 0)
        {
            float t = Sat(partTime),
                k = t * t * (2.2f - 1.2f * t);
            Vector3 at =
                Vector3.Lerp(partFrom, shieldAt, k)
                + Vector3.up * (1.6f * Sin(k * 3.1415927f))
                + new Vector3(Sin(clock * 11), Cos(clock * 9), Cos(clock * 10)) * (.4f * (1 - k));
            DrawPart(
                partFlies,
                Matrix4x4.TRS(at, Quaternion.Euler(500 * t, 700 * t, 0), Vector3.one),
                Lerp(.62f, .24f, k)
            );
            DrawGlow(at, 1.5f, .8f, new Color(.7f, .95f, 1));
        }
        if (!partDropped)
            return;
        Vector3 place = Hover(
            Falling(partDropFrom, partDrop, partDropClock),
            partDropClock,
            out float turn,
            out float sway,
            out float settled
        );
        DrawPart(
            partKind,
            Matrix4x4.TRS(
                place + Vector3.up * .3f,
                Rotation(turn, .3f * settled + sway, sway),
                Vector3.one
            ),
            .5f
        );
        LootGlow(partDrop, place + Vector3.up * .3f, "kitGlowSpark");
    }

    // ---------------------------------------------------------------- Der Erfinder in seiner Werkstatt

    /// <summary>Lenkt den Erfinder ab dem Magneten. Liefert true, dann entfällt sein übliches Verhalten.</summary>
    bool TickInventor(Animal e, float near, float dt)
    {
        if (!Crafting(e))
            return false;
        e.health = AnimalMaxHealth(e, NightLevel());
        e.death = e.wind = e.flash = e.alert = e.recovery = 0;
        e.angry = false;
        e.play = PlayNone;
        e.leapSpan = 0;
        // Vom Baum fällt er weich auf den Boden seiner Werkstatt
        e.y = Mathf.MoveTowards(e.y, H(e.x, e.z), dt * 5);
        if (BuildFraction > 0)
            Cue(ExtraSound.Flutter, "flutterLoop", BenchPoint + Vector3.up * cfg.benchHeight, true);
        if (Research(e, near, dt)) return true;
        e.pace = Lerp(e.pace, 0, dt * 8);
        TickCraft(e, near, dt);
        var goal = new Mood();
        float t = craftTime,
            face = near < 14 ? Atan2(x - e.x, z - e.z) : e.dir;
        float duck = 0,
            hands = 0;
        switch (craftAct)
        {
            case ActTune:
                goal.push = t < TuneSeconds - 1.2f ? 1 : 0;
                goal.up = t > TuneSeconds - 1 ? 1 : 0;
                goal.hop = goal.up;
                break;
            case ActTinker:
                goal.push = t < TinkerSeconds * .6f ? 1 : 0;
                // Er stutzt, kratzt sich am Kopf und zeigt dann auf den Monitor
                goal.wave = t > TinkerSeconds * .8f ? 1 : 0;
                break;
            case ActBrew:
            {
                float part = t / Max(4, cfg.brewTime),
                    beat = t * 1.15f;
                if (part < BrewDance)
                    goal.push = 1;
                else if (part < BrewDuck)
                {
                    // Tanzschritte: hüpfen, drehen, Salto
                    int step = Whole(beat) % 4;
                    float q = beat - Whole(beat);
                    goal.hop = 1;
                    goal.up = step % 2 == 0 ? 1 : .2f;
                    goal.wave = step == 1 ? 1 : 0;
                    if (step == 1)
                        goal.spin = 6.2831853f * Curve(q);
                    if (step == 3)
                        goal.flip = 6.2831853f * Curve(Sat(q * 1.3f));
                }
                else if (part < BrewBoom)
                    duck = hands = 1;
                break;
            }
            case ActShow:
                goal.up = goal.hop = 1;
                break;
            default:
                bool visitor = near < 7;
                goal.push = visitor ? 0 : .6f + .4f * Sin(clock * .7f);
                goal.wave = near < 14 && near > cfg.craftReach && craft != CraftDone ? 1 : 0;
                break;
        }
        craftDuck = Mathf.MoveTowards(craftDuck, duck, dt * 3.5f);
        craftHands = Mathf.MoveTowards(craftHands, hands, dt * 4);
        e.mood = Mood.Toward(e.mood, goal, dt);
        e.dir += Delta(face - e.dir) * Sat(dt * 5);
        return true;
    }

    /// <summary>Beginnt und führt die Szenen. Sie laufen nur, solange die Figur in der Nähe ist.</summary>
    void TickCraft(Animal e, float near, float dt)
    {
        if (craftAct == ActNone)
        {
            if (near > 16)
                craftHinted = false;
            if (
                near > cfg.craftReach
                || Abs(y - e.y) > 3
                || Carried
                || state != StatePlaying
                || partFlies >= 0
            )
                return;
            if (craft == CraftNone && magnetState != MagnetNone)
                StartCraft(ActTune);
            else if (craft == CraftParts && AllThree)
                StartCraft(ActTinker);
            else if (craft == CraftBeak && HasPart(PartBeak))
                StartCraft(ActBrew);
            else if (!craftHinted && craft != CraftDone && speechTimer <= 0)
            {
                craftHinted = true;
                Remark(craft == CraftParts ? "feedback.partsNeeded" : "feedback.beakNeeded", 4);
            }
            return;
        }
        if (near > 18 && craftAct != ActShow)
            return;
        float before = craftTime;
        craftTime += dt;
        bool Reached(float moment) => before < moment && craftTime >= moment;
        switch (craftAct)
        {
            case ActTune:
                if (
                    Whole(craftTime * 2.4f) != Whole(before * 2.4f)
                    && craftTime < TuneSeconds - 1.2f
                )
                    Tinker(e);
                if (craftTime >= TuneSeconds - 1.1f && magnetState != MagnetTuned)
                {
                    magnetState = MagnetTuned;
                    Sound("magnetClang", .8f);
                    Sound("monkeyHappy", .5f);
                    Burst(e.x, e.y + 1.2f, e.z, "kitGlowSpark", 20, .08f);
                }
                if (craftTime < TuneSeconds)
                    return;
                craft = CraftParts;
                EndCraft();
                Sound("monitorPing", .8f);
                Remark("feedback.magnetTuned", 5);
                craftHinted = true;
                break;
            case ActTinker:
                if (
                    Whole(craftTime * 2.4f) != Whole(before * 2.4f)
                    && craftTime < TinkerSeconds * .6f
                )
                    Tinker(e);
                if (Reached(TinkerSeconds * .7f))
                    SoundAt("monkey", .6f, e.x, e.y + 1, e.z);
                if (craftTime < TinkerSeconds)
                    return;
                craft = CraftBeak;
                EndCraft();
                Sound("monitorPing", .8f);
                Remark("feedback.beakNeeded", 5);
                craftHinted = true;
                break;
            case ActBrew:
                TickBrew(e, before);
                break;
            case ActShow:
                if (craftTime < Max(2, cfg.diamondTime))
                    return;
                EndCraft();
                StartStow("diamond", fusePlace);
                Remark("feedback.diamond", 5);
                break;
        }
    }

    void StartCraft(int act)
    {
        EndCraft();
        craftAct = act;
        Sound("monkeyHappy", .5f);
        if (act != ActTune)
            Sound("magClick", .6f);
        if (act == ActBrew)
            Remark("feedback.brew", 3);
    }

    void Tinker(Animal e)
    {
        Vector3 at = BenchAt(e);
        SoundAt("tinker", .7f, at.x, at.y, at.z);
        Burst(at.x, at.y, at.z, "kitGlowSpark", 6, .05f);
    }

    void TickBrew(Animal e, float before)
    {
        float whole = Max(4, cfg.brewTime),
            part = craftTime / whole,
            was = before / whole;
        bool Reached(float moment) => was < moment && part >= moment;
        Vector3 at = BenchAt(e);
        if (part < BrewDance)
        {
            // Ein Kolben nach dem anderen wird eingeschenkt
            if (
                Whole(part / BrewDance * Flasks.Length) != Whole(was / BrewDance * Flasks.Length)
                || was <= 0
            )
                SoundAt("flaskPour", .8f, at.x, at.y, at.z);
        }
        else if (part < BrewDuck)
        {
            if (Reached(BrewDance))
                Sound("inventorDance", .7f);
            if (Whole(craftTime * 1.15f) != Whole(before * 1.15f))
                SoundAt("monkeyHappy", .5f, e.x, e.y + 1, e.z);
        }
        if (Whole(craftTime * 8) != Whole(before * 8) && part < BrewBoom)
            Burst(at.x, at.y + .3f, at.z, "kitGlowSpark", 2, .05f);
        if (Reached(BrewDuck))
            Sound("brewRise", .9f);
        if (part > BrewDuck)
            shake = Max(shake, .06f * Sat((part - BrewDuck) / (BrewBoom - BrewDuck)));
        if (Reached(BrewBoom) && !craftBoomed)
        {
            craftBoomed = true;
            Sound("craftBoom", 1.1f);
            shake = Max(shake, mild ? .12f : .42f);
            flashWhite = flashes ? 1 : .35f;
            for (int i = 0; i < 6; i++)
                Burst(at.x, at.y + .3f, at.z, i % 2 == 0 ? "kitGlowSpark" : "ember", 14, .16f);
            partsHave = 0;
            craft = CraftDone;
        }
        if (part < 1)
            return;
        EndCraft();
        craftAct = ActShow;
        Sound("diamondTheme", 1);
    }

    /// <summary>Hier schweben die Werkstücke vor dem Erfinder.</summary>
    Vector3 BenchAt(Animal e) =>
        new Vector3(e.x + Sin(e.dir) * .62f, e.y + .78f, e.z + Cos(e.dir) * .62f);

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Monitor und Werkbank des Erfinders, aufgerufen nach den Tieren.</summary>
    void DrawWorkshop()
    {
        Animal e = inventor;
        if (!Crafting(e) || InRealm || Dist(e.x - cx, e.z - cz) > Max(60, cfg.seeAnimals))
            return;
        if (BuildFraction > 0) DrawCraftMonitor(e);
        Matrix4x4 bench = Matrix4x4.TRS(BenchAt(e), Rotation(e.dir, 0, 0), Vector3.one);
        if (craftAct == ActTune && craftTime < TuneSeconds - .6f)
        {
            float lifted =
                Curve(Sat(craftTime * 2)) * (1 - Curve(Sat((craftTime - TuneSeconds + 1.2f) * 2)));
            // Das Präparat schwebt zwischen Objekttisch und Objektiv.
            float bob = cfg.scopeBob * Sin(craftTime * cfg.scopeSpeed);
            float scale = cfg.scopeSize * lifted;
            parent = bench;
            Put("labScope", 0, .12f + bob, 0, 0, 0, 0, scale, scale, scale, true);
            BeginBright();
            DrawMagnet(
                bench
                    * Matrix4x4.TRS(
                        new Vector3(0, .12f + bob, 0),
                        Quaternion.Euler(0, cfg.analysisSpin * craftTime, 90),
                        Vector3.one * (.72f * scale)
                    ),
                magnetState == MagnetTuned
            );
            EndBright();
            DrawGlow(
                bench.GetColumn(3),
                1.2f,
                .5f + .5f * Hash(Mathf.Floor(clock * 15)),
                new Color(.5f, .9f, 1)
            );
        }
        else if (craftAct == ActTinker || craftAct == ActBrew && !craftBoomed)
            DrawBrew(bench);
    }

    void DrawBrew(Matrix4x4 bench)
    {
        BeginBright();
        float whole = Max(4, cfg.brewTime),
            part = craftAct == ActBrew ? craftTime / whole : 0,
            pour = part / BrewDance * Flasks.Length;
        int count = craftAct == ActBrew ? PartKinds : PartBeak,
            pours = Whole(pour);
        float melt = craftAct == ActBrew ? Curve(Sat((part - .1f) / BrewDance)) : 0;
        for (int i = 0; i < count; i++)
        {
            float turn = i * 6.2831853f / count + clock * (1.4f + 6 * part);
            DrawPart(
                i,
                bench
                    * Matrix4x4.TRS(
                        new Vector3(Sin(turn), .3f, Cos(turn)) * (.34f * (1 - melt))
                            + Vector3.up * .15f,
                        Rotation(turn * 2, turn, 0),
                        Vector3.one
                    ),
                .24f * (1 - .85f * melt)
            );
        }
        if (craftAct == ActTinker)
        {
            EndBright();
            return;
        }
        // Mischkolben in der Mitte, seine Farbe wechselt mit jeder Zutat
        Color brew = pours <= 0 ? Color.white : Liquids[Mathf.Min(pours, Flasks.Length) - 1];
        if (pours >= Flasks.Length)
            brew = Color.HSVToRGB(Mathf.Repeat(clock * .7f, 1), .7f, 1);
        float boil = Sat((part - BrewDance) / (BrewBoom - BrewDance));
        // Zum Schluss schwebt er zur Seite, damit der hockende Affe zu sehen bleibt
        float aside = Curve(boil);
        parent =
            bench
            * Matrix4x4.TRS(
                new Vector3(
                    .75f * aside + .03f * boil * Sin(clock * 47),
                    -.1f + .25f * aside,
                    -.2f * aside
                ),
                Quaternion.Euler(6 * Sin(clock * 9) * boil, 0, 6 * Cos(clock * 8) * boil),
                Vector3.one * (2.1f + .5f * boil)
            );
        Put(Flasks[1], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Vector3 pot = parent.MultiplyPoint3x4(new Vector3(0, .1f, 0));
        DrawGlow(pot, .9f + 1.1f * boil, .8f + .4f * boil, brew);
        for (int i = 0; i < Flasks.Length; i++)
        {
            // Kolben in verschiedenen Formen kreisen im Halbrund und neigen sich zum Einschenken
            float turn = -1.1f + .55f * i,
                tip = i == pours && part < BrewDance ? Sin(Sat(pour - pours) * 3.1415927f) : 0;
            Vector3 seat = Vector3.Lerp(
                new Vector3(.78f * Sin(turn), .2f + .05f * Sin(clock * 2 + i), .5f * Cos(turn)),
                new Vector3(.2f * Mathf.Sign(turn + .01f), .72f, .02f),
                Curve(tip)
            );
            seat.y += (.55f + .3f * Abs(Sin(clock * 5 + i))) * boil;
            parent =
                bench
                * Matrix4x4.TRS(
                    seat,
                    Quaternion.Euler(0, 0, 112 * tip * Mathf.Sign(turn + .01f)),
                    Vector3.one * 1.15f
                );
            Put(Flasks[i], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            if (tip < .75f)
                continue;
            Vector3 from = parent.MultiplyPoint3x4(new Vector3(0, .25f, 0));
            for (int k = 0; k < 6; k++)
                DrawGlow(
                    Vector3.Lerp(from, pot + Vector3.up * .3f, Mathf.Repeat(clock * 3 + k / 6f, 1)),
                    .2f,
                    1.2f,
                    Liquids[i]
                );
        }
        EndBright();
        // Dampf in den Farben der Zutaten
        for (int i = 0; i < 9; i++)
        {
            float t = Mathf.Repeat(clock * .6f + i / 9f, 1);
            DrawGlow(
                pot
                    + new Vector3(
                        .3f * Sin(i * 2 + clock),
                        .4f + 1.6f * t,
                        .3f * Cos(i * 1.7f + clock)
                    ),
                .3f + .9f * t,
                .4f * (.4f + boil) * Sin(t * 3.1415927f),
                Liquids[i % Liquids.Length]
            );
        }
    }

    /// <summary>Schwebender Monitor neben dem Erfinder. Er zeigt die Teile nur als Symbole.</summary>
    /// <summary>Fortschritt je Marke, 0 = rot am Platz, 1 = grün im Wartepunkt darunter.</summary>
    readonly float[] markLift = new float[4];

    /// <summary>Farben der Glühwürmchen am Monitor: orange, blau, pink.</summary>
    static readonly Color[] FireflyColors =
    {
        new Color(1f, .58f, .15f),
        new Color(.28f, .73f, 1f),
        new Color(.96f, .36f, .69f),
    };

    /// <summary>Schmetterlinge halten den Monitor an dünnen Fäden. Beine hat er keine.</summary>
    void DrawCarriers(Matrix4x4 screen)
    {
        int count = Mathf.Max(2, Whole(cfg.flyCount));
        for (int i = 0; i < count; i++)
        {
            float part = count < 2 ? 0 : 2f * i / (count - 1) - 1,
                own = clock * (1.3f + .2f * (i % 3)) + i * 2.1f;
            Vector3 knot = screen.MultiplyPoint3x4(new Vector3(.62f * part, .36f, 0)),
                at = screen.MultiplyPoint3x4(new Vector3(.86f * part, .82f - .2f * part * part, 0))
                    + new Vector3(.05f * Sin(own * 1.7f), .05f * Sin(own * 2.3f), .06f * Cos(own));
            Beam(knot.x, knot.y, knot.z, at.x, at.y, at.z, .006f);
            // Glühwürmchen: jedes leuchtet in einer eigenen Farbe und pulsiert im Takt von flyBeat
            parent = Matrix4x4.TRS(
                at,
                Rotation(clock * .2f + i * 1.3f, -.35f + .15f * Sin(own), .2f * Sin(own * 1.4f)),
                Vector3.one * cfg.flySize
            );
            Put("firefly", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            float pulse = .7f + .3f * Sin(clock * cfg.flyBeat * 6.283f + i * 1.9f);
            DrawGlow(at, .16f * cfg.flySize, pulse, FireflyColors[i % FireflyColors.Length]);
        }
    }

    void DrawCraftMonitor(Animal e)
    {
        Vector3 foot = BenchPoint;
        float built = Curve(BuildFraction);
        // Die Schmetterlinge bringen das Terminal von oben
        float bob = cfg.airBob * Sin(clock * 1.7f);
        Vector3 at = foot + Vector3.up * (cfg.benchHeight + bob + cfg.airDrop * (1 - built))
            + new Vector3(.7f * cfg.airDrop * Sq(1 - built), 0, 0);
        Matrix4x4 screen = Matrix4x4.TRS(
            at,
            Rotation(
                Atan2(cx - at.x, cz - at.z) + cfg.benchTurn * Mathf.Deg2Rad,
                .05f * Sin(clock * 1.1f),
                .03f * Sin(clock * 1.3f) + .25f * (1 - built)
            ),
            Vector3.one * (cfg.monitorSize * Sat(built * 4))
        );
        BeginBright();
        parent = screen;
        Put("inventScreen", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        EndBright();
        DrawCarriers(screen);
        BeginBright();
        if (craft == CraftNone) { EndBright(); return; }
        int count =
            craft == CraftDone ? 1
            : craft == CraftBeak ? PartKinds
            : PartBeak;
        for (int i = 0; i < count; i++)
        {
            // Vorhandene Teile leuchten ruhig, gesuchte blinken
            bool done = craft == CraftDone || HasPart(i) || craft == CraftBeak && i != PartBeak;
            float place = (i - .5f * (count - 1)) * (count > 3 ? .2f : .26f),
                blink = done ? 1 : .82f + .18f * Sin(clock * 6);
            Matrix4x4 icon =
                screen
                * Matrix4x4.TRS(
                    new Vector3(place, craft == CraftDone ? 0 : .03f, .012f),
                    Quaternion.identity,
                    new Vector3(1, 1, .12f)
                );
            if (craft == CraftDone)
            {
                parent = icon * Matrix4x4.Scale(Vector3.one * .4f);
                Put("taleDiamond", 0, 0, 0, clock, 0, 0, 1, 1, 1, true);
            }
            else if (i == PartBeak)
            {
                parent = icon;
                float scale = cfg.beakIcon * blink;
                Put("owlBadge", 0, 0, .08f, 0, 0, 0, scale, scale, 1, true);
            }
            else
            {
                parent =
                    icon
                    * Matrix4x4.TRS(
                        Vector3.zero,
                        Quaternion.Euler(8, 0, 0),
                        Vector3.one * ((count > 3 ? .33f : .42f) * blink)
                    );
                Put(PartModels[i], 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            }
            // Das Glühwürmchen der Marke: rot solange das Teil fehlt, grün wenn es da ist. Es wechselt die Lage, weil
            // es vom Platz zu einem tieferen Wartepunkt fliegt, sobald es grün leuchtet.
            markLift[i] = Mathf.MoveTowards(markLift[i], done ? 1 : 0, Time.deltaTime * 1.5f);
            float lift = Curve(markLift[i]);
            Vector3 spot = new Vector3(place, -.17f - .1f * lift, .03f);
            parent = screen * Matrix4x4.TRS(spot, Quaternion.identity, Vector3.one * .07f);
            Put("firefly", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            DrawGlow(
                screen.MultiplyPoint3x4(spot),
                .13f,
                done ? 1.3f : .5f + .5f * Sin(clock * 6),
                Color.Lerp(new Color(1, .4f, .25f), new Color(.3f, 1, .5f), lift)
            );
        }
        EndBright();
        DrawGlow(
            screen.MultiplyPoint3x4(new Vector3(0, 0, .1f)),
            1.5f * cfg.monitorSize,
            .22f,
            new Color(.4f, 1, .9f)
        );
        // Weithin sichtbares Zeichen über der Werkstatt
        float far = Sat((D(e.x, e.z) - 9) / 14);
        for (int i = 0; i < 6 && far > 0 && craft != CraftDone; i++)
        {
            float t = Mathf.Repeat(clock * .35f + i / 6f, 1);
            DrawGlow(
                new Vector3(e.x, e.y + 2.6f + 7 * t, e.z),
                1.6f * (1 - .5f * t),
                far * .8f * Sin(t * 3.1415927f),
                new Color(.45f, 1, .85f)
            );
        }
    }

    MaterialPropertyBlock diamondBlock;

    /// <summary>Der Diamant schwebt majestätisch vor der Kamera: Lichtstrahlen, Funkeln, langsame Drehung.</summary>
    void DrawDiamondShow(float aspect)
    {
        if (craftAct != ActShow || state != StatePlaying)
            return;
        Transform eye = viewCamera.transform;
        float t = craftTime,
            whole = Max(2, cfg.diamondTime),
            body = Vector3.Distance(eye.position, new Vector3(x, y + 1.2f, z)),
            far = Mathf.Clamp(body * .55f, .45f, cfg.fuseDistance),
            unit = far * Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * Min(1, aspect),
            rise = Curve(Sat(t / 2.2f)),
            leave = Curve(Sat((t - whole + .7f) / .7f)),
            shown = rise * (1 - leave),
            size = cfg.diamondSize * unit * shown;
        if (size <= .0005f)
            return;
        Matrix4x4 stage = Matrix4x4.TRS(
            eye.position + eye.forward * far,
            eye.rotation,
            Vector3.one
        );
        Vector3 at = stage.MultiplyPoint3x4(
            new Vector3(0, unit * (-.75f * (1 - rise) + .05f * Sin(t * 1.3f)), 0)
        );
        fusePlace = at;
        var blue = new Color(.55f, .9f, 1);
        // Strahlenkranz hinter dem Stein
        Vector3 behind = at + eye.forward * (.35f * unit);
        for (int ray = 0; ray < 12; ray++)
        {
            float turn = ray * .5236f + t * .16f * (ray % 2 == 0 ? 1 : -1),
                reach = unit * (1.1f + .3f * Sin(t * 1.9f + ray * 1.7f)) * shown;
            Vector3 way = eye.right * Sin(turn) + eye.up * Cos(turn);
            for (int k = 1; k < 9; k++)
                DrawGlow(
                    behind + way * (reach * k / 8f),
                    unit * (.3f - .022f * k),
                    .3f * (1 - k / 9f),
                    ray % 3 == 0 ? new Color(1, .86f, .5f) : blue
                );
        }
        DrawGlow(behind, unit * (1.9f + .15f * Sin(t * 2.2f)) * shown, .55f, blue);
        diamondBlock ??= new MaterialPropertyBlock();
        diamondBlock.SetFloat("_Fill", Lerp(.22f, .05f, ShownDaylight));
        bool shadows = shadowTurn;
        shadowTurn = false;
        forcedGlow = diamondBlock;
        parent = Matrix4x4.TRS(
            at,
            eye.rotation
                * Quaternion.Euler(-14, 0, 5 * Sin(t * .8f))
                * Quaternion.Euler(0, 46 * t + 500 * (1 - rise), 0),
            Vector3.one * size
        );
        Matrix4x4 gem = parent;
        Put("taleDiamond", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        forcedGlow = null;
        shadowTurn = shadows;
        // Funkeln auf wechselnden Facetten
        for (int i = 0; i < 9; i++)
        {
            float beat = t * .9f + i * .37f,
                spark = Sat(Sin(beat * 6.2831853f) * 4 - 3);
            if (spark <= 0)
                continue;
            int seed = Whole(beat) * 9 + i;
            float turn = 6.2831853f * Scatter(seed),
                high = .2f - .5f * Sq(Scatter(seed + 40));
            Vector3 glint =
                gem.MultiplyPoint3x4(new Vector3(.42f * Sin(turn), high, .42f * Cos(turn)))
                - eye.forward * (.3f * size);
            DrawGlow(glint, unit * .26f * spark, 1.6f, Color.white);
            for (int arm = -2; arm <= 2; arm++)
            {
                DrawGlow(glint + eye.right * (.05f * unit * arm), unit * .07f * spark, 1.3f, blue);
                DrawGlow(glint + eye.up * (.05f * unit * arm), unit * .07f * spark, 1.3f, blue);
            }
        }
    }

    // ---------------------------------------------------------------- Debug-Menü

    void DrawCraftTools()
    {
        DrawGrid(
            ("Inventor tunes the magnet", craftAct == ActTune, () => TestCraft(CraftNone, 0)),
            ("Monitor asks for three parts", craft == CraftParts, () => TestCraft(CraftParts, 0)),
            ("Bring all three parts", craftAct == ActTinker, () => TestCraft(CraftParts, 7)),
            ("Monitor asks for the beak", craft == CraftBeak, () => TestCraft(CraftBeak, 7)),
            ("Bring the beak: diamond", craftAct == ActBrew, () => TestCraft(CraftBeak, 15)),
            ("Show the diamond", craftAct == ActShow, () =>
            {
                TestCraft(CraftDone, 0);
                craftAct = ActShow;
                Sound("diamondTheme", 1);
            }),
            ("Pull the part of this biome", partFlies >= 0, () =>
            {
                shieldOwned = true;
                magnetState = MagnetTuned;
                craft = Mathf.Max(craft, CraftParts);
                if (BiomePart >= 0 && !HasPart(BiomePart))
                    PullPart(BiomePart);
            })
        );
    }

    /// <summary>Stellt die Figur vor den Erfinder, mit dem Stand step und den Teilen have.</summary>
    void TestCraft(int step, int have)
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        if (InRealm)
        {
            ResetStory();
            LeaveRealm();
            dragonAct = DragonNone;
        }
        ending = Mathf.Max(ending, EndingTold);
        ChooseInventor();
        if (inventor == null)
            return;
        EndCraft();
        shieldOwned = true;
        magnetState = step == CraftNone ? MagnetPlain : MagnetTuned;
        PlaceInventor(step == CraftNone ? 0 : 2);
        craft = step;
        partsHave = have;
        partFlies = -1;
        Animal e = inventor;
        e.y = H(e.x, e.z);
        for (int i = 0; i < 12; i++)
        {
            float turn = e.dir + .5236f * i,
                a = e.x + 2.3f * Sin(turn),
                c = e.z + 2.3f * Cos(turn);
            Resolve(a, H(a, c), c, .4f, 1.8f, true);
            if (Edge(a, c) > -3 || H(a, c) < -.9f || Dist(solvedX - a, solvedZ - c) > .05f)
                continue;
            WarpTo(a, c, 0);
            yaw = dir = turn + 3.1415927f;
            break;
        }
    }
}
