using UnityEngine;

// Besiegen und Wiedererscheinen. Ein besiegtes Tier ist nicht tot, es hat Angst: Es rennt ein Stück weg, formt seinen
// Unterkörper zu einem Bohrer und verschwindet im Boden. Zurück kommt es an einer zufälligen Stelle seines Bioms und
// bohrt sich dort nach oben. Danach sieht der Boden aus wie zuvor.
//
// Der Ablauf hängt nur an BurrowOf: 0 = steht frei, 1 = ganz im Boden. Beim Besiegen läuft der Wert mit Animal.death von
// 0 nach 1, beim Wiedererscheinen mit Animal.respawn von 1 nach 0 (Animal.rising), bei Nachttieren mit NightState.shown.
// Werte: Debug-Menü, Seite Wildlife.
public sealed partial class Fernlicht
{
    const float BurrowSeconds = 3.24f; // Flucht und Eingraben zusammen, so lange läuft Animal.death
    const float CrabsWaiting = 1e9f; // respawn der Krabben, die im Boden auf die Spielfigur warten

    static readonly string[] BurrowSounds =
    {
        "burrowEarth",
        "burrowLeaves",
        "burrowSand",
        "burrowSnow",
        "burrowWater",
    };

    // Zurück an die Oberfläche: erst dumpf im Boden, dann bricht der Bohrer durch und dreht frei
    static readonly string[] RiseSounds =
    {
        "riseEarth",
        "riseLeaves",
        "riseSand",
        "riseSnow",
        "riseWater",
    };
    static readonly string[] BurrowClods =
    {
        "kitClod",
        "kitClodLeaf",
        "kitClodSand",
        "kitClodSnow",
        "kitClodMud",
    };

    Animal fallenBee; // die Biene hat keinen Platz in creatures, dies ist ihr Stellvertreter beim Graben
    bool animalCut = false; // der Shader blendet gerade alles unter _DrillCut aus

    float FleeSeconds => Mathf.Clamp(cfg.fleeTime, 0, BurrowSeconds - .8f);
    float RiseSeconds => Max(.4f, cfg.riseTime);

    /// <summary>Das Tier bohrt sich gerade nach oben und ist noch nicht angreifbar.</summary>
    bool Emerging(Animal e) =>
        e.rising && e.health <= 0 && e.death <= 0 && e.respawn <= RiseSeconds;

    /// <summary>Wie weit das Tier im Boden steckt: 0 = steht frei, 1 = verschwunden.</summary>
    float BurrowOf(Animal e)
    {
        if (e.health > 0)
            return e.night != null ? 1 - Sat(e.night.shown) : 0;
        if (e.death > 0)
            return Sat((BurrowSeconds - e.death - FleeSeconds) / (BurrowSeconds - FleeSeconds));
        return e.rising ? Sat(e.respawn / RiseSeconds) : 1;
    }

    // ---------------------------------------------------------------- Ablauf

    /// <summary>Ein Schritt der Niederlage, solange death läuft: erst fliehen, dann eingraben.</summary>
    void TickDefeated(int index, Animal e, float dt)
    {
        float since = BurrowSeconds - e.death,
            was = BurrowOf(e);
        // Wer am Ast oder an der Liane getroffen wurde, dreht sich wieder um, bevor er flieht
        Ease(ref e.mood.hang, 0, dt * 5);
        Ease(ref e.mood.grip, 0, dt * 6);
        Ease(ref e.mood.cling, 0, dt * 6);
        if (since < 0)
        {
            e.pace = 0; // liegt noch benommen oder platt da
            if (e.kind == KindKangaroo)
            {
                e.boxing = false;
                e.kick = 0;
                e.stride = 0; // beginnt die Flucht mit dem Absprung vom Boden
            }
        }
        else if (since < FleeSeconds)
            Flee(index, e, since, dt);
        else
        {
            e.pace = Lerp(e.pace, 0, dt * 12);
            if (e.kind == KindKangaroo)
                LandHop(e, dt); // der letzte Sprung endet am Boden, bevor er sich eingräbt
        }
        e.death = Max(0, e.death - dt);
        TickDrill(e, was);
    }

    /// <summary>Rennt von der Spielfigur weg. Steht etwas im Weg, dreht das Tier zur Seite ab.</summary>
    void Flee(int index, Animal e, float since, float dt)
    {
        if (since < dt * 1.5f)
            e.swerve = 0;
        float heading = Atan2(e.x - x, e.z - z) + e.swerve;
        e.dir += Delta(heading - e.dir) * Min(1, dt * 15);
        float speed = cfg.fleeSpeed * Sat(since * 6) * Sat((FleeSeconds - since) * 5 + .2f),
            a = e.x + Sin(e.dir) * speed * dt,
            c = e.z + Cos(e.dir) * speed * dt,
            oldX = e.x,
            oldZ = e.z;
        bool swims = e.kind == KindFish || e.kind == KindShark,
            flies = e.kind == KindWasp || e.kind == KindBird || e == fallenBee;
        if (!swims && !flies)
        {
            Resolve(a, e.y, c, SpeciesOf(e).radius, 1.19f, false);
            a = solvedX;
            c = solvedZ;
        }
        // Das Känguru flieht in Sprüngen wie sonst auch: am Boden steht es, in der Luft kommt es voran
        if (e.kind == KindKangaroo)
        {
            float air = FleeHop(e, dt) ? speed / (1 - KangStance) : 0;
            a = e.x + Sin(e.dir) * air * dt;
            c = e.z + Cos(e.dir) * air * dt;
            Resolve(a, e.y, c, SpeciesOf(e).radius, 1.19f, false);
            a = solvedX;
            c = solvedZ;
        }
        if (
            Edge(a, c) < -2.4f
            && Zone(a, c) == Zone(e.x, e.z)
            && (
                swims
                    ? H(a, c) < -1.3f
                    : flies || Abs(H(a, c) - H(e.x, e.z)) < .3f + Dist(a - e.x, c - e.z)
            )
        )
        {
            e.x = a;
            e.z = c;
        }
        float travel = Dist(e.x - oldX, e.z - oldZ);
        if (travel < speed * dt * .4f && (e.kind != KindKangaroo || Loop(e.stride, 1) >= KangStance))
            e.swerve += dt * 6 * (index % 2 == 0 ? 1 : -1);
        if (flies)
            e.y = Mathf.MoveTowards(e.y, H(e.x, e.z) + .5f, dt * (3 + 5 * since));
        else if (!swims && e.leapSpan <= 0)
            e.y = Max(H(e.x, e.z), e.y - dt * (4 + 9 * since)); // kann beim Klettern besiegt worden sein
        if (e.kind != KindBird && e.kind != KindKangaroo && e != fallenBee)
            ShowSteps(e, travel, dt);
    }

    /// <summary>Klang und aufspritzender Boden. was ist BurrowOf vor diesem Schritt.</summary>
    void TickDrill(Animal e, float was)
    {
        float done = BurrowOf(e);
        if (done == was || D(e.x, e.z) > 60)
            return;
        int zone = Zone(e.x, e.z);
        if (was <= 0 || was >= 1)
            DrillSound(e, was >= 1);
        float now = done * 18,
            before = was * 18;
        if (done > .1f && done < .92f && Whole(now) != Whole(before))
            Burst(
                e.x,
                H(e.x, e.z) + .15f,
                e.z,
                zone == BiomeSnow || zone == BiomeWater ? "flake"
                    : zone == BiomeJungle ? "coal"
                    : "ember",
                5,
                .085f
            );
    }

    /// <summary>Bohrgeräusch, passend zum Boden des Bioms und zur Richtung.</summary>
    void DrillSound(Animal e, bool up)
    {
        if (cfg.drillVolume > 0 && D(e.x, e.z) < 34)
            SoundAt(
                (up ? RiseSounds : BurrowSounds)[Zone(e.x, e.z)],
                cfg.drillVolume,
                e.x,
                H(e.x, e.z) + .3f,
                e.z
            );
    }

    /// <summary>Lässt ein besiegtes Tier am Ende seiner Wartezeit auftauchen. Liefert true, solange es damit beschäftigt ist.</summary>
    bool TickRise(Animal e, float dt)
    {
        if (e.death > 0 || !e.rising && e.respawn > RiseSeconds)
            return false;
        if (!e.rising)
        {
            PlaceRise(e);
            e.rising = true;
            e.respawn = RiseSeconds;
        }
        float was = BurrowOf(e);
        e.respawn -= dt;
        if (e.respawn < RiseSeconds)
            TickDrill(e, was);
        if (e.respawn <= 0)
            Wake(e);
        return true;
    }

    /// <summary>Das Tier ist wieder da, wo es gerade steht.</summary>
    void Wake(Animal e)
    {
        e.health = e.life;
        e.death = 0;
        e.respawn = 0;
        e.angry = false;
        e.wind = 0;
        e.recovery = 0;
        e.timer = .6f;
        e.flash = 0;
        e.play = PlayNone;
        e.mood.hang = e.mood.grip = e.mood.cling = 0; // im Baum getroffen: nicht kopfüber wiederkommen
        e.playPause = Random.Range(2f, 8f);
        e.voice = Rand(2.78f, 5.81f);
        if (!e.rising)
        {
            e.x = e.ox;
            e.z = e.oz;
        }
        if (e.kind == KindFish)
            e.phase = e.swerve - clock; // schwimmt genau hier weiter, siehe SwimFish
        else if (e.kind == KindShark || !e.rising)
            e.y = HomeHeight(e);
        else
            e.y = H(e.x, e.z) + (e.kind == KindWasp ? .4f : 0);
        e.rising = e.flat = false;
        e.kick = 0;
        ClearBlow(e);
    }

    /// <summary>Sucht eine zufällige Stelle im Biom des Tiers, nicht direkt neben der Spielfigur.</summary>
    void PlaceRise(Animal e)
    {
        e.pace = 0;
        e.slope = 0;
        e.dir = Random.Range(0, 6.283f);
        e.x = e.ox;
        e.z = e.oz;
        if (PlaceSiege(e))
            return;
        // Der befreundete Gorilla taucht an seinem Bananenbaum wieder auf
        if (e.kind == KindGorilla && ending == EndingFreed)
        {
            e.x = apeX + 1.6f;
            e.z = apeZ + 2.4f;
            return;
        }
        if (e.kind == KindFish)
        {
            // Fische und Haie bleiben in ihrem Gewässer
            e.swerve = Random.Range(0f, 40f);
            e.x = e.ox + 2.67f * Sin(e.swerve * .69f);
            e.z = e.oz + 2.31f * Cos(e.swerve * .69f);
            return;
        }
        if (e.kind == KindShark)
        {
            float turn = Random.Range(0, 6.283f),
                far = Random.Range(0f, 8f);
            e.x += Sin(turn) * far;
            e.z += Cos(turn) * far;
            return;
        }
        if (e.kind == KindBird)
        {
            for (int i = 0; i < 40; i++)
            {
                float turn = Random.Range(0, 6.283f),
                    far = Random.Range(14f, 34f),
                    a = x + Sin(turn) * far,
                    c = z + Cos(turn) * far;
                if (Zone(a, c) != biome || Edge(a, c) > -5 || H(a, c) < 0)
                    continue;
                e.x = a;
                e.z = c;
                break;
            }
            return;
        }
        Species species = SpeciesOf(e);
        float spotX = 0,
            spotZ = 0;
        bool found = false;
        for (int i = 0; i < 80 && !found; i++)
            found = FindHome(species, out spotX, out spotZ) && D(spotX, spotZ) > 12;
        if (!found)
            return;
        e.x = spotX;
        e.z = spotZ;
        // Der Gorilla und der Wolf am Iglu gehören zu ihrem Platz und laufen dorthin zurück
        if (e.kind == KindGorilla || creatures.Count > 9 && e == creatures[9])
            return;
        e.ox = spotX;
        e.oz = spotZ;
    }

    /// <summary>Der Schneeball besiegt die Biene: Sie flieht und gräbt sich ein. Den Stachel behält sie.</summary>
    void DropBee()
    {
        beeFall = BurrowSeconds;
        fallenBee = new Animal
        {
            id = "bee",
            kind = KindBee,
            x = beeX,
            y = beeY,
            z = beeZ,
            dir = beeAngle,
            life = 1,
            death = BurrowSeconds,
        };
    }

    /// <summary>Flucht der Biene und ihr Auftauchen am Bienenstock kurz vor der Wiederkehr.</summary>
    void TickBeeBurrow(float dt)
    {
        if (beePresent || HasGrapple && beeFall <= 0)
        {
            fallenBee = null;
            return;
        }
        if (fallenBee == null)
        {
            if (beeRespawn > RiseSeconds)
                return;
            fallenBee = new Animal
            {
                id = "bee",
                kind = KindBee,
                x = hiveX + 1.23f * Sin((clock + RiseSeconds) * .48f), // von hier steigt sie auf, siehe Swarm
                z = hiveZ + 1.04f * Cos((clock + RiseSeconds) * .39f),
                life = 1,
                rising = true,
                respawn = RiseSeconds,
            };
        }
        float was = BurrowOf(fallenBee);
        if (fallenBee.death > 0)
        {
            TickDefeated(0, fallenBee, dt);
            return;
        }
        if (!fallenBee.rising)
            fallenBee = null;
        else
        {
            fallenBee.respawn = Max(0, beeRespawn);
            TickDrill(fallenBee, was);
        }
    }

    // ---------------------------------------------------------------- Krabben im Hinterhalt

    /// <summary>Die Krabbe wartet unsichtbar im Boden, bis die Spielfigur das Wasserbiom betritt.</summary>
    static bool CrabWaits(Animal e) => e.kind == KindCrab && e.respawn >= CrabsWaiting * .5f;

    /// <summary>Außerhalb des Wasserbioms warten die Krabben im Boden. In Sichtweite graben sie sich dafür ein.</summary>
    void HideCrabs()
    {
        for (int i = 21; i < 29 && i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            if (e.kind != KindCrab || e.health <= 0 && !e.rising)
                continue;
            bool seen = e.health > 0 && D(e.x, e.z) < 45 && siege;
            e.health = 0;
            e.rising = false;
            e.angry = false;
            e.wind = 0;
            e.looted = true;
            e.death = seen ? BurrowSeconds - FleeSeconds : 0;
            e.respawn = CrabsWaiting;
        }
    }

    // ---------------------------------------------------------------- Darstellung

    struct BurrowView
    {
        public float x,
            y,
            z,
            dir,
            slope; // Lage des Tiers vor dem Zeichnen
    }

    /// <summary>
    /// Maße fürs Graben: half ist die halbe Höhe des Körpers, foot der Abstand von Animal.y bis zu seiner Unterseite.
    /// </summary>
    void BurrowShape(Animal e, out float half, out float radius, out float foot)
    {
        foot = 0;
        switch (e.kind)
        {
            case KindBird:
            case KindBee:
                half = foot = .17f;
                radius = .2f;
                return;
            case KindFish:
                half = foot = .2f;
                radius = .22f;
                return;
            case KindWasp:
                half = foot = .36f;
                radius = .3f;
                return;
            case KindShark:
                half = foot = .4f;
                radius = .42f;
                return;
        }
        Species species = SpeciesOf(e);
        half =
            e.kind == KindBeetle || e.kind == KindSnake || e.kind == KindScorpion ? .3f
            : e.kind == KindCrab ? .32f
            : e.id == "squirrel" ? .34f
            : e.kind == KindForest || e.kind == KindDog ? .45f
            : species.centre;
        radius = Mathf.Clamp(species.radius * 1.05f, .24f, 1.1f);
    }

    /// <summary>
    /// Richtet ein grabendes Tier für das Zeichnen aus und zeichnet den Bohrer darunter. Der Unterkörper verschwindet von
    /// den Füßen her, an seiner Stelle wächst der Bohrer. Danach EndBurrow aufrufen.
    /// </summary>
    BurrowView BeginBurrow(Animal e, float done)
    {
        var view = new BurrowView
        {
            x = e.x,
            y = e.y,
            z = e.z,
            dir = e.dir,
            slope = e.slope,
        };
        BurrowShape(e, out float half, out float radius, out float foot);
        float size = Max(.1f, cfg.drillSize),
            morph = Curve(Sat(done / .3f)),
            down = Curve(Sat((done - .2f) / .8f)),
            ground = H(e.x, e.z),
            cut = .72f * half * morph,
            length = (.75f * half + .9f * radius) * size,
            wings = e.kind == KindWasp || e.kind == KindBird || e.kind == KindBee ? .7f : 0, // ragen beim Schlagen weit auf
            deep = (2.7f * half + length + .4f + wings) * down,
            shake = .035f * Sin(clock * 61) * morph;
        // Wer schwimmt oder fliegt, senkt sich dabei auf den Boden
        float stand = Lerp(Max(ground, e.y - foot), ground, Curve(Sat(done / .25f)));
        e.y = stand + foot + length * morph - cut - deep;
        e.x += shake;
        e.dir += 34 * Sq(down) + .14f * Sin(clock * 29) * morph;
        e.slope *= 1 - morph;
        float top = stand + length * morph - deep;
        bool creature = creatureRendering;
        creatureRendering = false;
        float wide = radius * size * (.3f + .7f * morph);
        Put(
            "kitDrill",
            e.x,
            top,
            e.z,
            clock * 21,
            0,
            0,
            wide,
            Max(.01f, length * morph),
            wide,
            false
        );
        DrawDirt(e, done, radius * Max(1, size));
        creatureRendering = creature;
        animalBlock ??= new MaterialPropertyBlock();
        animalBlock.SetVector("_DrillCut", new Vector4(top, 1, 0, 0));
        animalCut = true;
        return view;
    }

    void EndBurrow(Animal e, BurrowView view)
    {
        animalBlock.SetVector("_DrillCut", Vector4.zero);
        animalCut = false;
        e.x = view.x;
        e.y = view.y;
        e.z = view.z;
        e.dir = view.dir;
        e.slope = view.slope;
    }

    /// <summary>
    /// Wall und fliegende Brocken aus dem Boden des Bioms. Beides ist nur während des Bohrens zu sehen, am Ende sinkt der
    /// Wall zurück.
    /// </summary>
    void DrawDirt(Animal e, float done, float radius)
    {
        if (done <= .08f)
            return;
        string clod = BurrowClods[Zone(e.x, e.z)];
        float grow = Curve(Sat((done - .08f) * 4)),
            sink = Curve(Sat((done - .84f) / .16f)),
            ground = H(e.x, e.z);
        if (grow * (1 - sink) <= .01f)
            return;
        for (int i = 0; i < 11; i++)
        {
            float turn = i * .5712f + .3f * Sin(i * 7),
                size = radius * (.3f + .09f * Sin(i * 5)) * grow * (1 - .5f * sink),
                gap = radius * (1.05f + .14f * Sin(i * 3));
            Obj(
                clod,
                e.x + gap * Sin(turn),
                ground + size * .25f - radius * .6f * sink,
                e.z + gap * Cos(turn),
                i,
                size
            );
        }
        for (int i = 0; i < 9; i++)
        {
            float beat = clock * 1.55f + i * .111f,
                t = Loop(beat, 1),
                turn = i * 2.4f + Whole(beat) * 1.3f,
                gap = radius * (.6f + 1.6f * t),
                size = radius * .15f * Sat(t * 8) * (1 - sink) * grow;
            Obj(
                clod,
                e.x + gap * Sin(turn),
                ground + 5.2f * t * (1 - t) * Max(.5f, radius),
                e.z + gap * Cos(turn),
                clock * 5 + i,
                size
            );
        }
    }

    /// <summary>
    /// Haltung auf der Flucht: keine Drohung mehr, der Kopf geht hoch, das Tier zittert. Kleine Tropfen fliegen von ihm
    /// weg, damit man die Angst auch von weitem sieht.
    /// </summary>
    void PoseFear(Animal e, ref Pose p)
    {
        float since = BurrowSeconds - e.death;
        float calm = 1 - Sat(since * 7);
        p.fallen = 0;
        p.angry *= calm;
        p.night *= calm;
        p.windup *= calm;
        p.held *= calm;
        p.charge *= calm;
        p.strike *= calm;
        p.leap *= calm;
        p.bite *= calm;
        p.recoil *= Sat(1 - since * 4);
        if (e.death <= 0 || since < 0 || since > FleeSeconds + .3f)
            return;
        BurrowShape(e, out float half, out float radius, out float foot);
        bool creature = creatureRendering;
        creatureRendering = false;
        for (int i = 0; i < 4; i++)
        {
            float t = Loop(clock * 2.1f + i * .25f, 1),
                turn = e.dir + 3.14159f + (i - 1.5f) * .8f,
                gap = radius * .7f + .6f * t;
            Obj(
                "flake",
                e.x + gap * Sin(turn),
                e.y - foot + 1.9f * half + .5f * t - .9f * t * t,
                e.z + gap * Cos(turn),
                i,
                .05f * Sat(t * 6) * Sat((1 - t) * 3)
            );
        }
        creatureRendering = creature;
    }

    /// <summary>Die Biene auf der Flucht, beim Eingraben und beim Auftauchen.</summary>
    void DrawFallenBee(float nightLevel)
    {
        if (fallenBee == null)
            return;
        Animal e = fallenBee;
        float done = BurrowOf(e);
        if (done >= 1)
            return;
        BurrowView view = done > 0 ? BeginBurrow(e, done) : default;
        Root(e.x, e.y, e.z, e.dir, 0, .1f * Sin(clock * 21), 1);
        DrawBee(.91f * LoopPose(31, clock * 52) * (1 - done), 0, nightLevel);
        if (done > 0)
            EndBurrow(e, view);
    }
}
