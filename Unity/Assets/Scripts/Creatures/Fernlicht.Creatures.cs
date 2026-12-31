using UnityEngine;

// Tiere: Erzeugung, Verhalten und Wiederkehr.
public sealed partial class Fernlicht
{
    float alertSound; // Mindestabstand zwischen zwei Warnklängen (s)

    /// <summary>Legt ein Tier an und sucht im passenden Biom einen freien Platz.</summary>
    void Beast(int kind, string id, float a, float c, float hp)
    {
        Animal e = new Animal();
        if (kind >= 1 && kind <= 4)
        {
            for (int q = 0; q < 20; q++)
            {
                float sx = Rand(-50, 50),
                    sz = Rand(80, 178);
                if (kind == 3)
                    sz = -sz;
                if (kind == 2 || kind == 4)
                {
                    float tmp = sx;
                    sx = kind == 2 ? sz : -sz;
                    sz = tmp;
                }
                if (kind == 2 && Abs(sz) < 22)
                    continue;
                if (kind == 3 && Dist(RX(3, sx, sz) - nx, RZ(3, sx, sz) - nz) < 26)
                    continue;
                if (kind == 1 && Dist(RX(1, sx, sz) - hiveX, RZ(1, sx, sz) - hiveZ) < 10)
                    continue;
                bool tooNear = false;
                for (int l = 0; l < creatures.Count; l++)
                    if (
                        Dist(creatures[l].ox - RX(kind, sx, sz), creatures[l].oz - RZ(kind, sx, sz))
                        < 9
                    )
                    {
                        tooNear = true;
                        break;
                    }
                if (tooNear)
                    continue;
                if (Side(sx, sz) != kind || Edge(sx, sz) > -6 || (kind == 2 && sx < 91))
                    continue;
                if (kind == 4 && Dist(sx - pondA, sz - pondC) < 18)
                    continue;
                a = sx;
                c = sz;
                break;
            }
        }
        e.kind = kind;
        e.id = id;
        int zone = kind == 6 ? 0 : (kind == 5 ? 4 : kind);
        e.ox = RX(zone, a, c);
        e.oz = RZ(zone, a, c);
        e.life = hp;
        e.phase = Rand(0, 6.283f);
        creatures.Add(e);
    }

    /// <summary>Einstellwerte zu einem Tier.</summary>
    AnimalTuning AnimalConfig(Animal animal)
    {
        foreach (AnimalTuning tuning in animalTunings)
            if (tuning.id == animal.id)
                return tuning;
        return animalTunings[1];
    }

    /// <summary>Höchste Lebenspunkte eines Tiers, abhängig von der Nacht.</summary>
    float AnimalMaxHealth(Animal animal, float nightLevel)
    {
        AnimalTuning tuning = AnimalConfig(animal);
        return tuning.hp * Mathf.Lerp(1f, tuning.nightHp, nightLevel);
    }

    /// <summary>Wie direkt die Biene zur Spielfigur schaut: 1 genau hin, -1 genau weg.</summary>
    float BeeView()
    {
        return ((x - beeX) * Sin(beeAngle) + (z - beeZ) * Cos(beeAngle))
            / Max(.001f, D(beeX, beeZ));
    }

    /// <summary>Verhalten der Biene: schweben, hören, sehen, fliehen und stechen.</summary>
    void Swarm(float dt)
    {
        beeAttackCooldown = Max(0, beeAttackCooldown - dt);
        if (!beePresent)
        {
            beeRespawn -= dt;
            if (beeRespawn <= 0)
            {
                beePresent = true;
                beeHealth =
                    animalTunings[0].hp * Mathf.Lerp(1, animalTunings[0].nightHp, NightLevel());
                beeFall = 0;
                beeBorn = clock;
                flee = 0;
                buzz = 0;
                beeX = hiveX;
                beeZ = hiveZ;
                beeY = H(beeX, beeZ) + 1.2f;
            }
            else
                return;
        }
        float maxBeeHealth =
            animalTunings[0].hp * Mathf.Lerp(1, animalTunings[0].nightHp, NightLevel());
        if (beeHealth > maxBeeHealth)
            beeHealth = maxBeeHealth;
        if (HasGrapple)
            return;
        flee = Max(0, flee - dt);
        buzz -= dt;
        float t = 1 - Sat(Abs(flee - cfg.escapeTime * .5f) / (cfg.escapeTime * .5f));
        beeX = hiveX + 1.23f * Sin(clock * .48f) + 13 * t;
        beeZ = hiveZ + 1.04f * Cos(clock * .39f) + 7 * t;
        beeY = H(beeX, beeZ) + 1.27f + .126f * Sin(clock * 4.74f) + 6 * t;
        beeY -= 1.2f * (1 - Curve(Sat((clock - beeBorn) * .8f))); // steigt nach dem Ausgraben auf
        beeAngle = 3.14159f + .63f * Sin(clock * .66f) + .21f * Sin(clock * 1.18f);
        if (flee > 0)
        {
            beeAngle = flee > cfg.escapeTime * .5f ? 1.08f : -2.06f;
            return;
        }
        float dis = D(beeX, beeZ);
        if (dis > cfg.vision)
            return;
        if (buzz < 0)
        {
            SoundAt("bee", .47f, beeX, beeY, beeZ);
            buzz = .749f;
        }
        bool sees = BeeView() > cfg.cone && Exposed();
        // Ein Faustschlag aus der Hocke ist leise, sonst käme niemand unbemerkt an den Stachel
        bool loud = (tap || shoot) && (!sneak || GloveWorn || RodWorn),
            hears =
            dis < cfg.hearing * (!sneak ? (fast ? 10 : 6.7f) : cfg.beeSneak)
            || ((!grounded || loud) && dis < 9);
        if (sees || hears)
        {
            flee = cfg.escapeTime;
            SoundAt("fly", .56f, beeX, beeY, beeZ);
        }
        if (
            BeeArmed
            && dis < cfg.stingReach
            && Abs(y + 1.1f - beeY) < 1.9f
            && beeAttackCooldown <= 0
        )
        {
            AnimalTuning tuning = animalTunings[0];
            float night = NightLevel();
            Assault(
                "bee",
                new Vector3(beeX, beeY, beeZ),
                tuning.damage
                    * cfg.animalDamage
                    * Mathf.Lerp(1, tuning.nightDamage, night)
                    * Mathf.Lerp(1, cfg.nightDamageMultiplier, night)
            );
            beeAttackCooldown = cfg.stingPause;
        }
    }

    /// <summary>Lässt Krabben um die Spielfigur auftauchen, sobald sie das Wasserbiom betritt.</summary>
    void Ambush()
    {
        if (biome != BiomeWater)
        {
            HideCrabs();
            siege = false;
            return;
        }
        if (siege)
            return;
        siege = true;
        float offset = Rand(0, 6.28f);
        for (int i = 21; i < 29; i++)
        {
            Animal e = creatures[i];
            if (e.kind != KindCrab || e.health <= 0 && !CrabWaits(e))
                continue;
            float t = offset + (i - 21) * .785398f;
            for (int j = 0; j < 12; j++)
            {
                float r = Rand(6.7f, 9.3f);
                float a = x + Sin(t) * r,
                    c = z + Cos(t) * r;
                if (Edge(a, c) < -3 && Abs(H(a, c) - y) < 1.9f)
                {
                    e.x = a;
                    e.z = c;
                    e.y = H(a, c);
                    e.dir = Atan2(x - a, z - c);
                    e.timer = .3f;
                    e.wind = 0;
                    e.voice = Rand(1, 7);
                    break;
                }
                t += .42f;
            }
            // Sie buddeln sich eine nach der anderen aus dem Boden
            e.health = 0;
            e.death = 0;
            e.rising = true;
            e.looted = false;
            e.respawn = RiseSeconds + cfg.crabStagger * (i - 21) * Rand(.6f, 1);
        }
    }

    /// <summary>Verhalten aller übrigen Tiere: Wiederkehr, Aufmerksamkeit, Verfolgung, Angriff und Bewegung.</summary>
    void Wildlife(float dt)
    {
        if (fade > .9f) // gerade erst erschienen
            ClearHazards();
        FlySnowball(dt);
        TickDrops(dt);
        TickBirds(dt);
        TickRockets(dt);
        TickBubbles(dt);
        TickBurn(dt);
        if (state != StatePlaying && state != StateRescue)
            return;
        Ambush();
        shoreSound -= dt;
        alertSound -= dt;
        inuitShotCooldown = Max(0, inuitShotCooldown - dt);
        inuitBeamTimer = Max(0, inuitBeamTimer - dt);
        float nightLevel = NightLevel();
        TickInuitSleep(dt, nightLevel);
        TickIglooPot(dt); // Magenknurren und Feuersteine
        if (InuitHome)
            Guard(dt, nightLevel);
        else
            guardBlend = Lerp(guardBlend, 0, dt * 10); // mit gesenkter Waffe schlafen gehen und am Tisch sitzen
        TickJungle(dt);
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            e.life = AnimalMaxHealth(e, nightLevel);
            if (e.health > e.life)
                e.health = e.life;
            if (TickInventor(e, D(e.x, e.z), dt)) // siehe Story/Fernlicht.DiamondCraft.cs
                continue;
            if (e.night != null && NightCreature(i, e, nightLevel, dt))
                continue;
            if (e.health <= 0)
            {
                if (e.respawn < 0 || TickGift(e, dt))
                    continue;
                if (e.death > 0)
                    TickDefeated(i, e, dt);
                if (CrabWaits(e) || e.night == null && TickRise(e, dt))
                    continue;
                CountRespawn(e, nightLevel, dt);
                if (e.respawn <= 0)
                    Wake(e);
                continue;
            }
            Species species = SpeciesOf(e);
            float dis = D(e.x, e.z);
            e.breathTimer -= dt;
            if (biome == BiomeSnow && dis < 36 && e.breathTimer <= 0)
            {
                SpawnBreath(
                    e.x + Sin(e.dir) * species.mouthForward,
                    e.y + species.mouthY,
                    e.z + Cos(e.dir) * species.mouthForward,
                    e.dir,
                    species.breath
                );
                e.breathTimer = Rand(1.7f, 3.2f);
            }
            if (KangarooLife(i, e, dis, nightLevel, dt))
                continue;
            if (TickFriend(i, e, dis, nightLevel, dt))
                continue;
            if (dis > Max(57, cfg.seeAnimals)) // wer zu sehen ist, soll sich auch bewegen
                continue;
            e.timer -= dt;
            e.voice -= dt;
            e.flash = Max(0, e.flash - dt);
            float t = clock + e.phase;
            if (e.kind == KindFish)
            {
                SwimFish(e, dt);
                if (dis < 9 && e.voice <= 0)
                {
                    e.voice = Rand(4, 10);
                    SoundAt("splash", .3f, e.x, e.y + 1, e.z);
                    Burst(e.x, -.94f, e.z, "flake", 4, .044f);
                }
                FishNibble(e, dis, nightLevel, dt);
                continue;
            }
            if (e.kind == KindShark)
            {
                SharkSwim(e, species, dis, nightLevel, dt);
                continue;
            }
            if (e.kind == KindWasp)
            {
                WaspFly(i, e, species, dis, nightLevel, dt);
                continue;
            }
            bool sieges = Besieges(e, dis);
            if (sieges)
                e.angry = false;
            else
                Notice(e, species, dis, nightLevel);
            e.alert = Max(0, e.alert - dt);
            if (e.kind == KindCrab && biome == BiomeWater)
                e.angry = true;
            if (e.voice <= 0 && dis < 12)
            {
                float callVolume = (e.angry ? .51f : .223f);
                if (e.kind == KindGorilla)
                    SoundAt("gorilla", callVolume * 1.36f, e.x, e.y + 1, e.z);
                else
                    SoundAt(e.id, callVolume, e.x, e.y + 1, e.z);
                e.voice = Rand(2.78f, 5.81f);
            }
            if (GorillaLeap(e, dis, nightLevel, dt))
                continue;
            if (e.kind == KindMonkey && MonkeyPlay(i, e, dt))
                continue;
            float tx = e.angry ? x : e.ox + 3.1f * Sin(t * .44f),
                tz = e.angry ? z : e.oz + 2.63f * Cos(t * .44f);
            float speed = e.angry ? ChaseSpeed(e, species) : species.stroll;
            if (e.kind == KindCrab && e.angry)
            {
                speed = laser ? cfg.crabSpeed : cfg.swarmSpeed;
                tx = x;
                tz = z;
                if (CrabsCloser(e, dis) >= cfg.crabPack)
                {
                    // Die übrigen Krabben umkreisen die Figur, bis eine Angreiferin ausfällt
                    float arc = Atan2(e.x - x, e.z - z) + (i % 2 == 0 ? .35f : -.35f);
                    tx = x + Sin(arc) * cfg.crabRing;
                    tz = z + Cos(arc) * cfg.crabRing;
                    if (Abs(dis - cfg.crabRing) < 1)
                        speed *= .4f;
                }
            }
            if (sieges)
                Siege(i, e, species, ref tx, ref tz, ref speed, dt); // siehe Fernlicht.WolfSiege.cs
            bool shooed = Shoo(e, dis, ref tx, ref tz, ref speed);
            e.recovery = Max(0, e.recovery - dt);
            bool hunts = !sieges && Hunts(e, dis, dt);
            if (e.wind > 0)
            {
                e.wind -= dt;
                speed = 0;
                if (e.wind <= 0)
                {
                    e.recovery = .33f;
                    if (e.kind == KindDino)
                        BreatheFire(e);
                    if (e.id == "bear")
                        FlamePunch(e);
                }
                if (
                    e.wind <= 0
                    && !sieges
                    && dis < cfg.bite + species.reach
                    && Abs(y - e.y) < 1.86f
                    && Segment(e.x, e.y + .77f, e.z, x - e.x, y - e.y, z - e.z, .06f, false) > .99f
                )
                    Bite(e, nightLevel);
            }
            else if (e.angry && dis < species.strike)
            {
                speed = 0;
                if (e.timer <= 0)
                {
                    e.wind = species.windup * Mathf.Lerp(1, cfg.nightWindup, nightLevel);
                    e.windSpan = e.wind;
                    e.timer = species.cooldown * Mathf.Lerp(1, cfg.nightPause, nightLevel);
                    if (e.kind != KindCrab || shoreSound <= 0)
                    {
                        SoundAt(
                            clips.ContainsKey(e.id + "Atk") ? e.id + "Atk" : e.id,
                            .59f,
                            e.x,
                            e.y + 1,
                            e.z
                        );
                        shoreSound = .27f;
                    }
                }
            }
            speed *= (1 + cfg.nightRush * nightLevel) * (e.angry ? cfg.chase : cfg.patrol);
            float turnRate = cfg.turnRate * species.turn;
            if (e.kind == KindLizard && LizardsJerk && !shooed)
                DartHunter(e, dis, ref tx, ref tz, ref speed, ref turnRate, dt);
            else if (!e.angry && !shooed && !sieges && Sin(t * .937f) > .69f)
                speed = 0;
            if (hunts && !shooed)
                CatchUp(e, species, dis, ref tx, ref tz, ref speed, ref turnRate);
            if (e.flash > 0)
                speed = -2.9f;
            e.dir += Delta(Atan2(tx - e.x, tz - e.z) - e.dir) * Min(1, dt * turnRate);
            float oldX = e.x,
                oldZ = e.z;
            float walkDir = e.kind == KindCrab ? Atan2(tx - e.x, tz - e.z) : e.dir;
            Vector2 apart = KeepApart(i, species);
            float a = e.x + (Sin(walkDir) * speed + apart.x) * dt,
                c = e.z + (Cos(walkDir) * speed + apart.y) * dt;
            Resolve(a, e.y, c, species.radius, 1.19f, false);
            a = solvedX;
            c = solvedZ;
            if (
                Abs(H(a, c) - e.y) < .26f
                && Edge(a, c) < -2.4f
                && (DX(a, c) < 67) == (DX(e.x, e.z) < 67)
            )
            {
                e.x = a;
                e.z = c;
            }
            e.y = H(e.x, e.z);
            float travel = Dist(e.x - oldX, e.z - oldZ);
            e.pace = Lerp(e.pace, Sat(travel / (dt * 2.18f)), dt * 13);
            e.stride += travel * cfg.animalCadence * species.step;
            float dx = .49f * Sin(e.dir),
                dz = .49f * Cos(e.dir);
            e.slope = Lerp(
                e.slope,
                Max(-.42f, Min(.42f, H(e.x - dx, e.z - dz) - H(e.x + dx, e.z + dz))),
                dt * 10
            );
        }
        foreach (Animal e in creatures)
        {
            TickBlow(e, dt);
            KeepOffWreck(e);
        }
    }

    /// <summary>
    /// Entscheidet, ob ein Tier die Spielfigur angreift. reachable = false schließt sie aus, zum Beispiel wegen der
    /// Höhe. Liefert true, wenn es sie gerade erst bemerkt hat.
    /// </summary>
    bool Notice(Animal e, Species species, float distance, float nightLevel, bool reachable = true)
    {
        float sense =
            species.daySense < 0
                ? species.sense
                : Mathf.Lerp(species.daySense, species.sense, nightLevel);
        sense *= Mathf.Lerp(1, cfg.nightSense, nightLevel);
        bool wasAngry = e.angry;
        e.angry =
            reachable
            && distance < cfg.aggro * (e.angry ? 18 : (sneak ? Min(sense, cfg.sneakSense) : sense))
            && invul < 1.53f
            && Zone(x, z) == species.biome
            && (species.leash == 0 || Dist(x - e.ox, z - e.oz) < species.leash);
        if (!e.angry || wasAngry)
            return false;
        e.alert = .8f;
        if (alertSound <= 0)
            SoundAt("alert", .5f, e.x, e.y + 1, e.z);
        alertSound = 2.5f;
        return true;
    }

    /// <summary>Ein Fisch schwimmt seine Bahn. Zum Biss dreht er sich zur Spielfigur und danach wieder zurück.</summary>
    void SwimFish(Animal e, float dt)
    {
        float t = clock + e.phase;
        e.x = e.ox + 2.67f * Sin(t * .69f);
        e.z = e.oz + 2.31f * Cos(t * .69f);
        e.stride += dt * cfg.animalCadence * (8 + 2 * Sin(t));
        e.y = -1.036f + .091f * Sin(t * 2.35f) + .315f * Sq(Max(0, Sin(t * 1.14f)));
        bool biting = e.wind > 0 || e.look.strike > .3f;
        e.aim = Mathf.MoveTowards(e.aim, biting ? 1 : 0, dt * 5);
        float way = Atan2(1.8423f * Cos(t * .69f), -1.5939f * Sin(t * .69f));
        e.dir = way + Delta(Atan2(x - e.x, z - e.z) - way) * Curve(e.aim);
    }

    /// <summary>Nachts knabbern Fische an, wer neben ihnen im Wasser steht. Ein Spritzer und das Warnzeichen gehen voraus.</summary>
    void FishNibble(Animal fish, float distance, float nightLevel, float dt)
    {
        bool near = y < -.55f && distance < cfg.fishReach;
        fish.angry = nightLevel >= cfg.smallNight && near && AnimalConfig(fish).damage > 0;
        if (fish.wind > 0)
        {
            fish.wind -= dt;
            if (fish.wind > 0)
                return;
            fish.wind = 0;
            if (y < -.55f && distance < cfg.fishReach + .4f)
                Bite(fish, nightLevel);
        }
        else if (fish.angry && fish.timer <= 0)
        {
            fish.wind = fish.windSpan = cfg.fishWarning;
            fish.timer = cfg.fishPause;
            SoundAt("splash", .4f, fish.x, fish.y + 1, fish.z);
            Burst(fish.x, -.94f, fish.z, "flake", 6, .05f);
        }
    }

    /// <summary>Der Hai kreist im Teich und schnappt nach der Spielfigur, sobald sie im Wasser oder am Ufer steht.</summary>
    void SharkSwim(Animal e, Species species, float dis, float nightLevel, float dt)
    {
        const float pondRadius = 10.5f; // so weit schwimmt der Hai
        float playerFromPond = Dist(x - e.ox, z - e.oz);
        bool wasAngry = e.angry;
        e.angry =
            invul < 1.53f
            && dis < cfg.aggro * species.sense * Mathf.Lerp(1, cfg.nightSense, nightLevel)
            && playerFromPond < pondRadius + 2.6f
            && y < .5f;
        if (e.angry && !wasAngry)
        {
            e.alert = .8f;
            SoundAt("shark", .5f, e.x, e.y + 1, e.z);
        }
        e.alert = Max(0, e.alert - dt);
        e.recovery = Max(0, e.recovery - dt);
        float angle = clock * .24f + e.phase;
        float tx = e.angry ? x : e.ox + Sin(angle) * 8.6f,
            tz = e.angry ? z : e.oz + Cos(angle) * 8.6f;
        float speed = e.angry
            ? species.speed * cfg.chase * (1 + cfg.nightRush * nightLevel)
            : species.stroll * cfg.patrol;
        if (e.wind > 0)
        {
            e.wind -= dt;
            speed = 0;
            if (e.wind <= 0)
            {
                e.recovery = .45f;
                Burst(e.x + Sin(e.dir), -.8f, e.z + Cos(e.dir), "flake", 16, .11f);
                SoundAt("splash", .6f, e.x, e.y + 1, e.z);
                if (dis < cfg.bite + species.reach)
                    Bite(e, nightLevel);
            }
        }
        else if (e.angry && dis < species.strike && e.timer <= 0)
        {
            e.wind = e.windSpan = species.windup * Mathf.Lerp(1, cfg.nightWindup, nightLevel);
            e.timer = species.cooldown * Mathf.Lerp(1, cfg.nightPause, nightLevel);
            SoundAt("sharkAtk", .6f, e.x, e.y + 1, e.z);
        }
        if (e.flash > 0)
            speed = -2.4f;
        e.dir += Delta(Atan2(tx - e.x, tz - e.z) - e.dir) * dt * cfg.turnRate * species.turn;
        float a = e.x + Sin(e.dir) * speed * dt,
            c = e.z + Cos(e.dir) * speed * dt;
        float out_ = Dist(a - e.ox, c - e.oz);
        if (out_ > pondRadius)
        {
            a = e.ox + (a - e.ox) * pondRadius / out_;
            c = e.oz + (c - e.oz) * pondRadius / out_;
        }
        float travel = Dist(a - e.x, c - e.z);
        e.x = a;
        e.z = c;
        FloatShark(e, dt);
        e.pace = Lerp(e.pace, Sat(travel / (dt * 2.18f)), dt * 8);
        e.stride += travel * cfg.animalCadence * species.step;
    }

    /// <summary>Nur die Rückenflosse ragt aus dem Wasser, beim Zuschnappen kommt der Hai hoch.</summary>
    void FloatShark(Animal e, float dt)
    {
        float lift = Max(.35f * e.look.held, .75f * e.look.strike);
        e.y = Lerp(e.y, -1.32f + lift + .05f * Sin(clock * 1.7f + e.phase), dt * 12);
    }

    /// <summary>Zahl der lebenden Krabben, die näher an der Spielfigur sind als diese.</summary>
    int CrabsCloser(Animal crab, float distance)
    {
        int count = 0;
        foreach (Animal other in creatures)
            if (
                other != crab
                && other.kind == KindCrab
                && other.health > 0
                && D(other.x, other.z) < distance
            )
                count++;
        return count;
    }

    /// <summary>Schiebt Tiere auseinander, damit ein Schwarm nicht ineinander steht. Ergebnis in m/s.</summary>
    Vector2 KeepApart(int index, Species species)
    {
        Animal e = creatures[index];
        var push = Vector2.zero;
        for (int j = 0; j < creatures.Count; j++)
        {
            Animal other = creatures[j];
            // Vor der heranrasenden Schnecke weicht niemand von selbst aus
            if (j == index || other.health <= 0 || other.kind == KindFish || RunsOver(other))
                continue;
            // Wespen schweben über den Bodentieren
            if (e.kind == KindWasp != (other.kind == KindWasp))
                continue;
            float dx = e.x - other.x,
                dz = e.z - other.z;
            float room = (species.Room + SpeciesOf(other).Room) * .8f;
            float square = dx * dx + dz * dz;
            if (square >= room * room)
                continue;
            float distance = Max(.01f, Sqrt(square));
            // Stehen zwei Tiere genau aufeinander, entscheidet die Reihenfolge über die Richtung
            if (distance < .05f)
                dx = index < j ? .05f : -.05f;
            float strength = (1 - distance / room) * 26 / distance;
            push += new Vector2(dx, dz) * strength;
        }
        return Vector2.ClampMagnitude(push, 14);
    }

    /// <summary>Fügt der Spielfigur den Schaden eines Tiers zu, nachts entsprechend mehr.</summary>
    void Bite(Animal e, float nightLevel)
    {
        bool hurts = state == StatePlaying && invul <= 0 && grapple <= 0;
        var from = new Vector3(e.x, e.y + .8f, e.z);
        float let = ShieldPass(e.id, from);
        Assault(e.id, from, AnimalDamage(e, nightLevel));
        if (hurts && let > 0 && e.id == "bear" && state == StatePlaying)
            Ignite(e, nightLevel);
    }

    /// <summary>Schaden eines Treffers, noch ohne den allgemeinen Faktor aus Pain.</summary>
    float AnimalDamage(Animal e, float nightLevel)
    {
        AnimalTuning tuning = AnimalConfig(e);
        return tuning.damage * DamageFactor(tuning, nightLevel);
    }

    /// <summary>Schadensfaktor aller Tiere, nachts entsprechend mehr.</summary>
    float DamageFactor(AnimalTuning tuning, float nightLevel) =>
        cfg.animalDamage
        * Mathf.Lerp(1, tuning.nightDamage, nightLevel)
        * Mathf.Lerp(1, cfg.nightDamageMultiplier, nightLevel);

    /// <summary>Flammenstoß des Feuer-Dinos in Blickrichtung.</summary>
    void BreatheFire(Animal e)
    {
        for (int i = 1; i <= 4; i++)
            Burst(
                e.x + Sin(e.dir) * (1.1f + i * .8f),
                e.y + 1.35f - i * .12f,
                e.z + Cos(e.dir) * (1.1f + i * .8f),
                i % 2 == 0 ? "ember" : "flame",
                5,
                .1f + i * .05f
            );
    }

    /// <summary>Belebt ein Tier an seinem Heimatplatz wieder.</summary>
    void Revive(int q)
    {
        Animal e = creatures[q];
        e.health = e.life;
        e.death = 0;
        e.respawn = 0;
        e.wind = 0;
        e.flash = 0;
        e.recovery = 0;
        e.timer = 0;
        e.x = e.ox;
        e.z = e.oz;
        e.y = HomeHeight(e);
        e.angry = false;
        e.rising = e.flat = false;
        e.kick = 0;
        e.play = PlayNone;
        e.mood.hang = e.mood.grip = e.mood.cling = 0;
        ClearBlow(e);
    }

    /// <summary>Belebt alle Tiere wieder.</summary>
    void ReviveAll()
    {
        for (int q = 0; q < creatures.Count; q++)
            Revive(q);
        ResetBirds();
    }

    /// <summary>Testsituation: Spielfigur und Wolf beim Iglu.</summary>
    void TestWolf()
    {
        WarpTo(nx - 3, nz + 2, 0);
        dir = yaw = .48f;
        Revive(9);
        Animal e = creatures[9];
        e.x = nx;
        e.z = nz + 8;
        e.y = H(e.x, e.z);
        inuitShotCooldown = 0;
    }

    /// <summary>Höhe eines Tiers an seinem Heimatplatz. Fische und Haie schwimmen, Wespen schweben.</summary>
    float HomeHeight(Animal e)
    {
        if (e.kind == KindFish)
            return -.966f;
        if (e.kind == KindWasp)
            return H(e.x, e.z) + cfg.waspHeight;
        return e.kind == KindShark ? -1.32f : H(e.x, e.z);
    }
}
