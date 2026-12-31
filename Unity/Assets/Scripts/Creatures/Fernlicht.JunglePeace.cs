using UnityEngine;

// Die Dschungeltiere als Freunde, ab JunglePeace (siehe Core/Fernlicht.Ending.cs): Sie greifen nicht mehr an und sind
// selbst nicht mehr zu treffen. Nach der Rettung des Gorillas kommen alle zur Spielfigur und bedanken sich, bei jeder
// Rückkehr in den Dschungel begrüßen sie sie, und nachts schlafen sie tief.
//
// Jede Körpersprache ist ein Wert in Mood. TickFriend setzt Ziele, die Haltung folgt weich, und die Zeichenfunktionen
// der Arten rechnen sie in Rumpf, Arme und Beine um. Werte: Debug-Menü, Seite Jungle.
public sealed partial class Fernlicht
{
    /// <summary>Stimmung eines friedlichen Tiers, alle Werte von 0 bis 1, Winkel in rad.</summary>
    struct Mood
    {
        public float push; // stemmt sich gegen den Felsen
        public float pull; // zerrt daran
        public float bow; // verbeugt sich
        public float wave; // winkt
        public float up; // Männchen, Arme hoch, Gorilla: trommelt auf die Brust
        public float hop; // hüpft
        public float sleep;
        public float prone; // Gorilla: liegt unter dem Felsen
        public float effort; // Gorilla: stemmt sich hoch
        public float flip; // Winkel eines Purzelbaums
        public float spin; // Winkel einer Drehung auf der Stelle
        public float hang; // Affe: hängt kopfüber am Schwanz
        public float grip; // Affe: beide Hände oben an der Liane
        public float cling; // Affe: hält sich am Stamm fest

        public static Mood Toward(Mood from, Mood goal, float dt) =>
            new Mood
            {
                hang = from.hang, // diese drei führt Fernlicht.TreeLife.cs
                grip = from.grip,
                cling = from.cling,
                push = Mathf.MoveTowards(from.push, goal.push, dt * 4),
                pull = Mathf.MoveTowards(from.pull, goal.pull, dt * 4),
                bow = Mathf.MoveTowards(from.bow, goal.bow, dt * 3),
                wave = Mathf.MoveTowards(from.wave, goal.wave, dt * 4),
                up = Mathf.MoveTowards(from.up, goal.up, dt * 3.4f),
                hop = Mathf.MoveTowards(from.hop, goal.hop, dt * 5),
                sleep = Mathf.MoveTowards(from.sleep, goal.sleep, dt * .7f),
                prone = Mathf.MoveTowards(from.prone, goal.prone, dt * .75f),
                effort = Mathf.MoveTowards(from.effort, goal.effort, dt * 2.6f),
                flip = goal.flip,
                spin = goal.spin,
            };
    }

    const int SceneNone = 0;
    const int SceneThanks = 1; // Dank nach der Rettung
    const int SceneGreet = 2; // Begrüßung bei der Rückkehr

    int jungleScene = SceneNone;
    float jungleClock = 0; // Sekunden seit Beginn der Szene
    float jungleTurn = 0; // Richtung, in der die Tiere vor der Figur stehen
    float awayTime = 0; // so lange war die Figur in einem anderen Biom (s)
    bool greetWaiting = false; // Begrüßung steht noch aus, nachts schlafen die Tiere
    float joyPause = 0; // Mindestabstand zwischen zwei Freudenlauten
    float birdJoy = 0; // Anteil, mit dem die Papageien um die Figur kreisen
    float birdSleep = 0; // Anteil, mit dem sie auf den Bananenstauden sitzen

    /// <summary>Dieses Tier ist ein Freund. Die Riesenschnecke gehört ausdrücklich nicht dazu.</summary>
    bool Peaceful(Animal e) =>
        Crafting(e)
        || JunglePeace
            && (
                e.kind == KindGorilla
                || e.kind == KindLizard
                || e.kind == KindMonkey
                || e.kind == KindKangaroo // tritt nicht mehr, springt aber weiter
                || e.kind == KindBird && biome == BiomeJungle
            );

    /// <summary>Es ist Nacht und keine Szene hält die Dschungeltiere wach.</summary>
    bool JungleSleeps => NightLevel() > .5f && jungleScene == SceneNone;

    void ResetJungle()
    {
        jungleScene = SceneNone;
        jungleClock = awayTime = joyPause = birdJoy = birdSleep = 0;
        greetWaiting = false;
        foreach (Animal e in creatures)
        {
            e.mood = default;
            e.arrived = e.gladSeen = false;
            e.glad = e.gladRest = 0;
        }
        ResetBoulder();
        ResetCompanion();
    }

    /// <summary>Beginnt Dank oder Begrüßung: Alle Dschungeltiere kommen zur Spielfigur, auch besiegte und entfernte.</summary>
    void StartJungleScene(int scene)
    {
        jungleScene = scene;
        jungleClock = 0;
        jungleTurn = yaw;
        int slot = 0;
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            // Der Entwickler-Affe bleibt bei seiner Arbeit am Wrack
            if (!Peaceful(e) || Crafting(e) || e.kind == KindKangaroo || e.kind == KindGorilla && apeFollows)
                continue;
            if (e.health <= 0)
            {
                Revive(i);
                ArriveUnseen(e, 13);
            }
            else if (D(e.x, e.z) > 19)
                ArriveUnseen(e, 13 + slot % 3);
            // Der Gorilla steht links vor der Figur, damit die Kamera ihn sieht, die anderen verteilen sich daneben
            e.slot =
                e.kind == KindGorilla ? -.46f
                : slot % 2 == 0 ? .2f + .36f * (slot / 2)
                : -1 - .34f * (slot / 2);
            if (e.kind != KindGorilla)
                slot++;
            e.arrived = false;
            e.moodClock = slot * .7f;
            e.voice = .3f + .35f * slot;
        }
        if (scene == SceneThanks)
            Speak(SayThanks);
        else
            Speak(SayGreeting);
    }

    void EndJungleScene()
    {
        jungleScene = SceneNone;
    }

    /// <summary>
    /// Wer die Stiefel nie im Kampf gewonnen hat, bekommt sie vom befreundeten Gorilla geschenkt, nach dem Dank oder
    /// beim nächsten Wiedersehen. Liegen gelassene Stiefel stehen nicht im Spielstand und kommen so wieder.
    /// </summary>
    void GiveBoots()
    {
        if (boots || bootsDropped || ending != EndingFreed || jungleScene != SceneNone || Flinging)
            return;
        Animal ape = Ape();
        if (ape != null && ape.health > 0 && ape.mood.sleep < .1f && D(ape.x, ape.z) < 9)
            DropBoots(ape);
    }

    Animal Ape()
    {
        foreach (Animal e in creatures)
            if (e.kind == KindGorilla)
                return e;
        return null;
    }

    /// <summary>
    /// Setzt ein Tier außerhalb des Blickfelds in die Nähe der Spielfigur, von dort läuft es selbst herbei. Liefert
    /// false, wenn es keinen passenden Platz gibt.
    /// </summary>
    bool ArriveUnseen(Animal e, float gap, bool anyBiome = false)
    {
        for (int i = 0; i < 26; i++)
        {
            float turn = ang + 3.1415927f + (i % 2 == 0 ? 1 : -1) * .17f * (i / 2),
                far = gap + (i % 3) * .9f,
                a = x + Sin(turn) * far,
                c = z + Cos(turn) * far;
            if (Ahead(a, c) > -1 && Dist(a - cx, c - cz) < 60)
                continue;
            if (!FreeSpot(e, a, c, anyBiome))
                continue;
            PutAnimal(e, a, c);
            return true;
        }
        return false;
    }

    /// <summary>Ein Tier kann hier stehen: festes, trockenes Land ohne Hindernis.</summary>
    bool FreeSpot(Animal e, float a, float c, bool anyBiome)
    {
        float h = H(a, c);
        if (
            Edge(a, c) > -4
            || h < (anyBiome ? -1.6f : -.9f)
            || !anyBiome && Zone(a, c) != BiomeJungle
        )
            return false;
        Resolve(a, h, c, SpeciesOf(e).radius, 1.19f, false);
        return Dist(solvedX - a, solvedZ - c) < .05f && solvedFloor < h + .1f;
    }

    void PutAnimal(Animal e, float a, float c)
    {
        e.x = a;
        e.z = c;
        e.y = H(a, c);
        e.dir = Atan2(x - a, z - c);
        e.pace = 0;
        e.leapSpan = e.leapWarn = e.leapRest = 0;
    }

    /// <summary>Szenen, Heimkehr und Papageien, einmal je Simulationsschritt vor den einzelnen Tieren.</summary>
    void TickJungle(float dt)
    {
        joyPause = Max(0, joyPause - dt);
        bool here = biome == BiomeJungle && !OnMotorPlanet;
        birdJoy = Mathf.MoveTowards(birdJoy, here && jungleScene != SceneNone ? 1 : 0, dt / 2.2f);
        birdSleep = Mathf.MoveTowards(
            birdSleep,
            JunglePeace && here && JungleSleeps ? 1 : 0,
            dt / 3.5f
        );
        if (!JunglePeace)
            return;
        TickBoulder(dt);
        if (jungleScene != SceneNone)
        {
            jungleClock += dt;
            float span = jungleScene == SceneThanks ? cfg.thanksTime : cfg.greetTime;
            if (!here || jungleClock > span)
                EndJungleScene();
        }
        if (!here)
        {
            awayTime += dt;
            greetWaiting = false;
            return;
        }
        // Kurze Ausflüge am Rand zählen nicht als Rückkehr
        greetWaiting |= ending == EndingFreed && awayTime >= cfg.greetPause;
        awayTime = 0;
        if (greetWaiting && jungleScene == SceneNone && !JungleSleeps && grounded && grapple <= 0)
        {
            greetWaiting = false;
            StartJungleScene(SceneGreet);
        }
        GiveBoots();
        if (birdJoy > .6f && joyPause <= 0 && Rand(0, 1) < dt * 1.1f)
        {
            JungleSound("parrotHappy", .5f, x, y + 3.4f, z);
            joyPause = .5f;
        }
    }

    /// <summary>
    /// Verhalten eines friedlichen Tiers. Liefert false, wenn dieses Tier keins ist und das übliche Verhalten gilt.
    /// </summary>
    bool TickFriend(int index, Animal e, float distance, float nightLevel, float dt)
    {
        if (!Peaceful(e))
            return false;
        bool companion = apeFollows && e.kind == KindGorilla;
        e.angry = false;
        e.alert = 0;
        e.timer -= dt;
        e.voice -= dt;
        e.flash = Max(0, e.flash - dt);
        e.recovery = Max(0, e.recovery - dt);
        var goal = new Mood();
        if (
            SleepsAloft(e)
            && distance <= Max(57, cfg.seeAnimals)
            && !BoulderScene
            && MonkeyPlay(index, e, dt)
        )
        {
            // Kopfüber auf seinem Ast, siehe Fernlicht.TreeLife.cs
            goal.sleep = e.play == PlayHang ? 1 : 0;
            e.mood = Mood.Toward(e.mood, goal, dt);
            if (e.play == PlayHang)
                SnoreNow(e, distance);
            return true;
        }
        bool glad = MayRejoice(e) && Rejoices(e, distance, cfg.passRadius, dt);
        if (glad && MonkeyAloft(e))
            e.glad += dt; // erst herunterklettern, dann jubeln
        if (
            MonkeyAloft(e)
            && (glad || BoulderScene || jungleScene != SceneNone || JungleSleeps)
            && MonkeyPlay(index, e, dt, true)
        )
            return true; // kommt erst vom Baum herunter
        if (companion)
            Accompany(index, e, nightLevel, ref goal, dt);
        else
        {
            e.wind = 0;
            if (e.leapSpan > 0)
                TickApeHop(e, nightLevel, dt); // Der Begleiter wurde mitten im Sprung nach Hause geschickt
            else if (BoulderScene && e.kind == KindGorilla)
                TickTrapped(e, ref goal);
            else if (BoulderScene && e.kind == KindMonkey)
                TickHelper(index, e, ref goal, dt);
            else if (jungleScene != SceneNone)
                TickJoy(index, e, ref goal, dt);
            else if (glad)
                TickGlad(e, ref goal, dt);
            else if (e.kind == KindGorilla && Dist(e.x - e.ox, e.z - e.oz) > 5)
                GoHome(index, e, dt);
            else if (distance > Max(57, cfg.seeAnimals))
                return true;
            else if (JungleSleeps)
                TickSleep(index, e, distance, ref goal, dt);
            else if (e.kind != KindMonkey || !MonkeyPlay(index, e, dt))
                Potter(index, e, distance, dt);
        }
        e.mood = Mood.Toward(e.mood, goal, dt);
        return true;
    }

    /// <summary>Läuft auf ein Ziel zu, um Hindernisse herum wie alle Tiere. Liefert die zurückgelegte Strecke.</summary>
    float WalkFriend(
        int index,
        Animal e,
        float tx,
        float tz,
        float speed,
        float dt,
        bool anyBiome = false
    )
    {
        Species species = SpeciesOf(e);
        float quick = 1.4f;
        if (e.kind == KindLizard && LizardsJerk)
        {
            bool haste = speed > species.stroll * cfg.patrol + .1f;
            if (!Darts(ref e.dart, haste, dt))
            {
                ShowSteps(e, 0, dt);
                return 0;
            }
            speed = DashSpeed(speed, haste);
            quick *= Lerp(1, cfg.lizardTurn, cfg.lizardJerk);
            if (haste)
                Swerve(e, Dist(tx - e.x, tz - e.z), ref tx, ref tz);
        }
        float aim = Atan2(tx - e.x, tz - e.z);
        if (e.detour > 0)
        {
            // Seitlich am Hindernis vorbei
            e.detour -= dt;
            aim += e.detours % 2 == 0 ? 1.45f : -1.45f;
        }
        e.dir += Delta(aim - e.dir) * Min(1, dt * cfg.turnRate * species.turn * quick);
        Vector2 apart = KeepApart(index, species);
        float a = e.x + (Sin(e.dir) * speed + apart.x) * dt,
            c = e.z + (Cos(e.dir) * speed + apart.y) * dt;
        Resolve(a, e.y, c, species.radius, 1.19f, false);
        a = solvedX;
        c = solvedZ;
        float oldX = e.x,
            oldZ = e.z;
        if (
            Abs(H(a, c) - H(e.x, e.z)) < (anyBiome ? .4f : .26f)
            && Edge(a, c) < -2.4f
            && (anyBiome || Zone(a, c) == BiomeJungle)
        )
        {
            e.x = a;
            e.z = c;
        }
        e.y = Max(H(e.x, e.z), anyBiome ? cfg.apeWade : -99);
        float travel = Dist(e.x - oldX, e.z - oldZ);
        ShowSteps(e, travel, dt);
        // Hängt er fest, geht er abwechselnd links und rechts herum, jedes Mal etwas weiter. Der Begleiter springt stattdessen.
        // Gemessen wird der Ort seit dem letzten Schritt, denn das Wrack schiebt Tiere erst danach wieder zurück.
        float real = Dist(oldX - e.walkX, oldZ - e.walkZ);
        (e.walkX, e.walkZ) = (oldX, oldZ);
        if (!(apeFollows && e.kind == KindGorilla) && speed > .5f)
        {
            e.blocked = real < .35f * speed * dt ? e.blocked + dt : Max(0, e.blocked - dt * .5f);
            if (e.blocked > .45f)
            {
                e.blocked = 0;
                e.detours++;
                e.detour = .7f + .45f * (e.detours % 5);
            }
        }
        return travel;
    }

    /// <summary>Schrittphase, Lauftempo und Neigung am Hang nach einer Bewegung.</summary>
    void ShowSteps(Animal e, float travel, float dt)
    {
        e.pace = Lerp(e.pace, Sat(travel / (dt * 2.18f)), dt * 13);
        e.stride += travel * cfg.animalCadence * SpeciesOf(e).step;
        float dx = .49f * Sin(e.dir),
            dz = .49f * Cos(e.dir);
        e.slope = Lerp(
            e.slope,
            Mathf.Clamp(H(e.x - dx, e.z - dz) - H(e.x + dx, e.z + dz), -.42f, .42f),
            dt * 10
        );
    }

    /// <summary>Bleibt stehen und dreht sich zu einem Punkt.</summary>
    void FaceFriend(Animal e, float tx, float tz, float dt)
    {
        e.dir += Delta(Atan2(tx - e.x, tz - e.z) - e.dir) * Min(1, dt * 7);
        ShowSteps(e, 0, dt);
    }

    /// <summary>Tagsüber, wenn nichts los ist: am Heimatplatz umherstreifen und der Figur nachschauen.</summary>
    void Potter(int index, Animal e, float distance, float dt)
    {
        float t = clock + e.phase;
        if (distance < 4.5f)
            FaceFriend(e, x, z, dt);
        else if (e.kind == KindLizard && LizardsJerk)
            DartAbout(index, e, dt);
        else if (Sin(t * .937f) > .4f)
            FaceFriend(e, e.x + Sin(e.dir), e.z + Cos(e.dir), dt);
        else
            WalkFriend(
                index,
                e,
                e.ox + 3.1f * Sin(t * .44f),
                e.oz + 2.63f * Cos(t * .44f),
                SpeciesOf(e).stroll * cfg.patrol,
                dt
            );
        if (e.voice > 0 || distance > 12)
            return;
        JungleSound(HappySound(e), .2f, e.x, e.y + 1, e.z);
        e.voice = Rand(5, 11);
    }

    /// <summary>Tiefer Schlaf mit Schnarchen. Auch direkt daneben wacht niemand auf.</summary>
    void TickSleep(int index, Animal e, float distance, ref Mood goal, float dt)
    {
        // Der Gorilla legt sich auf seinen Platz, sonst läge er zwischen den Bananenstauden
        if (
            e.kind == KindGorilla
            && e.mood.sleep < .05f
            && apeStuck < 2
            && Dist(e.x - e.ox, e.z - e.oz) > .7f
        )
        {
            float travel = WalkFriend(index, e, e.ox, e.oz, 1.6f, dt);
            apeStuck = travel < .5f * dt ? apeStuck + dt : 0;
            return;
        }
        ShowSteps(e, 0, dt);
        goal.sleep = 1;
        SnoreNow(e, distance);
    }

    void SnoreNow(Animal e, float distance)
    {
        if (e.voice > 0 || distance > 14)
            return;
        JungleSound("jungleSnore", e.kind == KindGorilla ? .55f : .28f, e.x, e.y + .5f, e.z);
        e.voice = Rand(3.6f, 6.5f);
    }

    static string HappySound(Animal e) =>
        e.kind == KindGorilla ? "gorillaHappy"
        : e.kind == KindMonkey ? "monkeyHappy"
        : "lizardHappy";

    // Reihenfolge der Gesten je Art, jede dauert cfg.joyBeat Sekunden
    const int JoyBow = 0,
        JoyWave = 1,
        JoyUp = 2,
        JoyHop = 3,
        JoyFlip = 4,
        JoySpin = 5;
    static readonly int[] gorillaJoy = { JoyBow, JoyUp, JoyWave };
    static readonly int[] monkeyJoy = { JoyHop, JoyWave, JoyFlip, JoyBow, JoyHop };
    static readonly int[] lizardJoy = { JoyUp, JoyBow, JoySpin, JoyUp, JoyHop };

    static int[] JoyList(Animal e) =>
        e.kind == KindGorilla ? gorillaJoy
        : e.kind == KindMonkey ? monkeyJoy
        : lizardJoy;

    /// <summary>Dank und Begrüßung: herbeilaufen, im Halbkreis vor der Figur aufstellen und Gesten zeigen.</summary>
    void TickJoy(int index, Animal e, ref Mood goal, float dt)
    {
        float ring = cfg.joyRing + (e.kind == KindGorilla ? .6f : 0),
            turn = jungleTurn + e.slot,
            tx = x + Sin(turn) * ring,
            tz = z + Cos(turn) * ring,
            gap = Dist(tx - e.x, tz - e.z);
        e.arrived = gap < (e.arrived ? 2.6f : .8f);
        if (e.voice <= 0 && joyPause <= 0)
        {
            JungleSound(HappySound(e), .62f, e.x, e.y + 1, e.z);
            e.voice = Rand(1.8f, 3.6f);
            joyPause = .3f;
        }
        // Wer nicht durchkommt, bleibt nach einer Weile einfach in der Nähe stehen
        bool stuck = jungleClock > 6 && D(e.x, e.z) < ring + 3;
        if (!e.arrived && !stuck)
        {
            float before = Dist(e.x - x, e.z - z);
            WalkFriend(index, e, tx, tz, Mathf.Clamp(gap * 2.2f, 1.4f, cfg.joyRun), dt);
            // Nicht durch die Figur hindurch, sondern außen herum
            float after = Dist(e.x - x, e.z - z),
                room = SpeciesOf(e).width + .5f;
            if (after < room && after < before)
            {
                e.x = x + (e.x - x) / Max(.05f, after) * room;
                e.z = z + (e.z - z) / Max(.05f, after) * room;
            }
            goal.up = e.kind == KindMonkey ? .5f : 0; // Arme hoch schon beim Laufen
            return;
        }
        FaceFriend(e, x, z, dt);
        e.moodClock += dt;
        int[] list = JoyList(e);
        float beat = e.moodClock / Max(.5f, cfg.joyBeat);
        ShowJoy(list[Whole(beat) % list.Length], beat - Whole(beat), ref goal);
    }

    /// <summary>Ziele einer Geste. t läuft von 0 bis 1.</summary>
    void ShowJoy(int gesture, float t, ref Mood goal)
    {
        float on = t < .8f ? 1 : 0;
        switch (gesture)
        {
            case JoyBow:
                goal.bow = t < .62f ? 1 : 0;
                break;
            case JoyWave:
                goal.wave = on;
                break;
            case JoyUp:
                goal.up = on;
                break;
            case JoyHop:
                goal.hop = on;
                goal.up = on;
                break;
            case JoyFlip:
                goal.flip = 6.2831853f * Curve(Sat((t - .25f) * 2.2f));
                goal.hop = t > .75f ? 1 : 0;
                break;
            case JoySpin:
                goal.spin = 12.566371f * Curve(Sat((t - .05f) * 1.2f));
                break;
        }
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Überträgt die Stimmung auf die Haltung, die auch der Angriff benutzt.</summary>
    void ApplyMood(Animal e, ref Pose p)
    {
        p.mood = e.mood;
        if (!Peaceful(e))
            return;
        p.night = 0; // nie rote Augen
        Mood mood = e.mood;
        if (e.health <= 0)
            return;
        if (e.kind == KindGorilla)
        {
            // Aufrichten und auf die Brust trommeln
            p.windup = Lerp(p.windup, .4f, mood.up);
            p.held = Max(p.held, mood.up);
        }
        else
            p.charge = Max(p.charge, .9f * mood.up);
        if (e.kind != KindLizard)
            p.fallen = Max(p.fallen, .96f * Curve(mood.sleep) * (1 - mood.hang));
        if (mood.sleep > .5f)
            p.lid =
                e.kind == KindGorilla ? "kitLidGray"
                : e.kind == KindLizard ? "kitLidGreen"
                : "kitLidPeach";
        float work = Max(mood.push, mood.pull);
        p.pace = Max(p.pace, .38f * work);
        p.step += 5 * p.time * work;
        p.still *= 1 - Max(work, mood.sleep);
        // Im Traum zucken ab und zu die Beine
        float dream = mood.sleep * SleepDream(e);
        p.pace = Max(p.pace, .3f * dream);
        p.step += dream * 9 * clock;
    }

    /// <summary>Atemzug im Schlaf von 0 bis 1: ruhig ein, kurze Pause, langsam aus.</summary>
    float SleepBreath(Animal e)
    {
        float t = Loop(clock * .21f * cfg.sleepMotion + e.phase, 1);
        return t < .36f ? Curve(t / .36f)
            : t < .46f ? 1
            : 1 - Curve(Sat((t - .46f) / .42f));
    }

    /// <summary>Kurze Traumphasen, in denen das Tier mit den Beinen zuckt.</summary>
    float SleepDream(Animal e) =>
        Sat(Sin(clock * .43f * cfg.sleepMotion + e.phase * 3) * 6 - 4.9f) * Sat(cfg.sleepMotion);

    /// <summary>Alle paar Atemzüge dreht es sich ein wenig um.</summary>
    float SleepTurn(Animal e) =>
        (Curve(Sat(Sin(clock * .17f * cfg.sleepMotion + e.phase * 2) * 3 + .5f)) - .5f)
        * Sat(cfg.sleepMotion);

    /// <summary>Hüpfen, Purzelbaum, Drehung und Atmung im Schlaf. Verändert den Bezugspunkt aus Stand.</summary>
    void MoodRoot(Animal e, Mood mood, float size)
    {
        if (mood.sleep > .5f)
            Snooze(e, mood.sleep, size);
        float jump =
            Abs(Sin(clock * 6.2f + e.phase)) * .34f * mood.hop + .9f * Sin(mood.flip * .5f);
        float middle = .55f * size;
        if (mood.hang > 0) // kopfüber, schaukelt leicht am Schwanz
            parent =
                parent
                * Matrix4x4.Translate(Vector3.up * middle * 1.9f)
                * Matrix4x4.Rotate(
                    Rotation(
                        0,
                        0,
                        .13f
                            * mood.hang
                            * (1 - .55f * mood.sleep)
                            * Sin(clock * (1.7f - .8f * Curve(mood.sleep)) + e.phase)
                    )
                )
                * Matrix4x4.Translate(Vector3.down * middle * .9f)
                * Matrix4x4.Rotate(Rotation(0, 3.14159f * mood.hang, 0))
                * Matrix4x4.Translate(Vector3.down * middle);
        if (jump <= 0 && mood.spin == 0)
            return;
        parent =
            Matrix4x4.Translate(Vector3.up * jump * size)
            * parent
            * Matrix4x4.Translate(Vector3.up * middle)
            * Matrix4x4.Rotate(Rotation(mood.spin, mood.flip, 0))
            * Matrix4x4.Translate(Vector3.down * middle);
    }

    /// <summary>Drei Z steigen über einem schlafenden Tier auf.</summary>
    void Snooze(Animal e, float weight, float size)
    {
        if (cfg.snoreLetters < .5f || D(e.x, e.z) > 30)
            return;
        bool creature = creatureRendering;
        creatureRendering = false;
        float toward = Atan2(e.x - cx, e.z - cz); // Vorderseite zur Kamera, sonst stehen die Buchstaben verkehrt herum
        for (int i = 0; i < 3; i++)
        {
            float rise = Loop(clock * .27f + i * .333f + e.phase, 1),
                big =
                    (.16f + .2f * rise)
                    * Sat(rise * 5)
                    * Sat((1 - rise) * 4)
                    * weight
                    * Min(1.6f, size + .3f);
            Put(
                "kitSleepZ",
                e.x + .5f * Sin(rise * 5 + e.phase) * .5f,
                e.y + .55f + size * .35f + 1.5f * rise,
                e.z + .3f * rise,
                toward,
                0,
                .25f * Sin(rise * 6),
                big,
                big,
                big,
                false
            );
        }
        creatureRendering = creature;
    }

    /// <summary>
    /// Papageien: zum Dank niedrig um die Figur kreisen, nachts auf den Bananenstauden am Gorillaplatz sitzen. Gilt für
    /// Simulation und Bild, siehe BirdOrbit.
    /// </summary>
    void BirdMood(int i, Animal bird)
    {
        GladFlight(i, bird);
        if (birdJoy > 0)
        {
            float part = Curve(birdJoy),
                turn = clock * 1.15f + i * .8976f,
                ring = 3.4f + .35f * (i % 3);
            BlendBird(
                bird,
                new Vector3(
                    x + ring * Sin(turn),
                    y + 2.7f + .4f * (i % 3) + .25f * Sin(clock * 2 + i),
                    z + ring * Cos(turn)
                ),
                turn + 1.5707963f,
                part
            );
        }
        if (birdSleep > 0)
        {
            int j = i % 3;
            float turn = i * 1.9f,
                a = apeX + (j - 1) * 3.76f + .34f * Sin(turn),
                c = apeZ + (j == 1 ? 3.2f : 1.29f) + .34f * Cos(turn);
            BlendBird(
                bird,
                new Vector3(a, H(a, c) + (j == 1 ? 3.4f : 2.6f), c),
                turn,
                Curve(birdSleep)
            );
        }
        LandBlend(i, bird);
    }

    void BlendBird(Animal bird, Vector3 goal, float heading, float part)
    {
        bird.x = Lerp(bird.x, goal.x, part);
        bird.y = Lerp(bird.y, goal.y, part);
        bird.z = Lerp(bird.z, goal.z, part);
        bird.dir += Delta(heading - bird.dir) * part;
        bird.slope *= 1 - part;
    }
}
