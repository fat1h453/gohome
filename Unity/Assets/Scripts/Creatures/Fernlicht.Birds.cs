using UnityEngine;

// Papageien im Dschungel und Vögel im Herbst. Tagsüber kreisen sie nur, nachts stößt immer höchstens einer auf die
// Spielfigur herab: heranfliegen und warnen, geradeaus stürzen, zurück auf die Kreisbahn. Das Ziel steht beim Start
// des Sturzflugs fest, wer einen Schritt zur Seite macht, weicht aus. Werte: Debug-Menü, Seiten Wildlife und Animals.
public sealed partial class Fernlicht
{
    const float BirdGlide = .35f; // so lange trägt der Schwung nach dem Sturzflug nach (s)
    const float BirdFall = BurrowSeconds; // Flucht zum Boden und Eingraben nach einem Treffer (s)

    readonly Animal[] birds = new Animal[7];
    int diver = -1; // Vogel im Angriff oder -1
    float birdPause = 0; // Zeit bis zum nächsten Angriff
    bool diveHit = false; // dieser Sturzflug hat schon getroffen
    Vector3 diveWay; // Richtung des Sturzflugs
    Vector3 diveSpeed; // Geschwindigkeit des Vogels (m/s)
    Vector3 diveLeft; // Punkt, an dem der Rückflug beginnt

    bool BirdBiome => biome == BiomeJungle || biome == BiomeAutumn;

    /// <summary>Belebt alle Vögel wieder und bricht einen laufenden Angriff ab.</summary>
    void ResetBirds()
    {
        for (int i = 0; i < birds.Length; i++)
            birds[i] = new Animal
            {
                id = "bird",
                kind = KindBird,
                health = 1,
                life = 1,
                phase = i,
            };
        diver = -1;
        birdPause = cfg.birdInterval;
        ResetLanding();
    }

    /// <summary>Neigung eines Vogels auf seiner Kreisbahn.</summary>
    float BirdSlope(int i) => .12f * Sin((.34f * clock + i * 2.4f) * 3);

    /// <summary>Setzt einen Vogel auf seine Kreisbahn um die Biommitte.</summary>
    void BirdOrbit(int i, Animal bird)
    {
        float a = .34f * clock + i * 2.4f,
            across = Sin(a) * 22,
            along = biome * 130 + Cos(a) * 26;
        bird.x = RX(biome, across, along);
        bird.y = 8.7f + Sin(a * 3) * 2;
        bird.z = RZ(biome, across, along);
        bird.dir = Atan2(22 * Cos(a), -26 * Sin(a)) + Turn(biome) * 1.57079633f;
        bird.slope = BirdSlope(i);
        PerchBird(i, bird);
        if (bird.climb > 0) // gerade aus dem Boden gekommen, steigt zur Kreisbahn auf
            BlendBird(bird, bird.leapFrom, bird.dir, Curve(bird.climb));
        BirdMood(i, bird);
    }

    /// <summary>Blendet Flügelschlag und Lage weich zwischen Kreisen, Warnen, Sturzflug und Rückflug über.</summary>
    void TickBirdLook(Animal bird, bool attacking, float dt)
    {
        ref BlowPose look = ref bird.look;
        float quick = dt * 7;
        look.held = Mathf.MoveTowards(look.held, attacking && bird.wind > 0 ? 1 : 0, quick);
        look.strike = Mathf.MoveTowards(
            look.strike,
            attacking && bird.wind <= 0 && bird.timer > 0 ? 1 : 0,
            quick
        );
        look.retreat = Mathf.MoveTowards(
            look.retreat,
            attacking && bird.recovery > cfg.birdReturn * .5f ? 1 : 0,
            dt * 4
        );
    }

    /// <summary>Flug, Angriff, Absturz und Wiederkehr der Vögel.</summary>
    void TickBirds(float dt)
    {
        if (birds[0] == null)
            ResetBirds();
        if (!BirdBiome)
        {
            if (diver >= 0)
                EndDive();
            return;
        }
        float nightLevel = NightLevel();
        for (int i = 0; i < birds.Length; i++)
        {
            Animal bird = birds[i];
            float most = AnimalMaxHealth(bird, nightLevel);
            bird.alert = Max(0, bird.alert - dt);
            TickBirdLook(bird, i == diver, dt);
            if (bird.health <= 0)
            {
                if (bird.death > 0)
                    TickDefeated(i, bird, dt);
                bird.life = most;
                if (!TickRise(bird, dt))
                    CountRespawn(bird, nightLevel, dt);
                if (bird.health <= 0)
                    continue;
                bird.climb = 1;
                bird.leapFrom = new Vector3(bird.x, H(bird.x, bird.z) + .2f, bird.z);
            }
            bird.climb = Max(0, bird.climb - dt / 3.4f);
            // Unverletzte Vögel folgen einer Änderung im Debug-Menü sofort
            bird.health = bird.health >= bird.life ? most : Min(bird.health, most);
            bird.life = most;
            TickGladBird(bird, dt);
            if (i != diver)
                BirdOrbit(i, bird);
        }
        if (diver >= 0)
            Dive(birds[diver], nightLevel, dt);
        else
            StartDive(nightLevel, dt);
    }

    /// <summary>Wählt nachts nach einer Pause den nächsten Vogel für einen Angriff.</summary>
    void StartDive(float nightLevel, float dt)
    {
        if (state != StatePlaying || JunglePeace && biome == BiomeJungle)
            return;
        birdPause -= dt;
        if (birdPause > 0 || nightLevel < cfg.smallNight || invul > 0 || grapple > 0)
            return;
        float nearest = 28;
        for (int i = 0; i < birds.Length; i++)
        {
            float distance = D(birds[i].x, birds[i].z);
            if (birds[i].health <= 0 || distance >= nearest)
                continue;
            nearest = distance;
            diver = i;
        }
        if (diver < 0)
            return;
        Animal bird = birds[diver];
        bird.angry = true;
        bird.wind = bird.windSpan = cfg.birdWarning;
        bird.recovery = 0;
        diveHit = false;
        SoundAt(biome == BiomeJungle ? "parrot" : "birdcall", .7f, bird.x, bird.y, bird.z);
    }

    /// <summary>Ein Angriff: warnen, stürzen, zurückkehren.</summary>
    void Dive(Animal bird, float nightLevel, float dt)
    {
        var at = new Vector3(bird.x, bird.y, bird.z);
        var chest = new Vector3(x, y + 1.15f, z);
        if (bird.wind > 0)
        {
            bird.wind -= dt;
            // Vor der Figur in Stellung gehen, damit das Warnzeichen im Bild ist
            var post = new Vector3(x + Sin(yaw) * 4.6f, y + 2.75f, z + Cos(yaw) * 4.6f);
            post.y = Max(post.y, H(post.x, post.z) + 1.9f);
            // Weich aus der Kreisbahn lösen, statt in einem Bild quer über den Platz zu springen
            float span = Mathf.Max(.2f, bird.windSpan),
                fastest =
                    Max(3.2f * cfg.birdSpeed, 34 / span) * Curve(Sat((1 - bird.wind / span) * 4));
            at += Vector3.ClampMagnitude(
                (post - at) * (1 - Mathf.Exp(-dt * 7 / span)),
                fastest * dt
            );
            bird.dir += Delta(Atan2(x - at.x, z - at.z) - bird.dir) * Min(1, dt * 9);
            bird.slope = Lerp(bird.slope, -.3f, dt * 6);
            if (bird.wind <= 0)
            {
                bird.wind = 0;
                diveWay = (chest - at).normalized;
                diveSpeed = diveWay * cfg.birdSpeed;
                bird.timer = (chest - at).magnitude / cfg.birdSpeed + .35f;
            }
        }
        else if (bird.timer > 0)
        {
            bird.timer -= dt;
            // An der Figur vorbei zieht der Vogel in weitem Bogen wieder hoch
            if (Vector3.Dot(at - chest, diveWay) > .75f)
                diveSpeed.y = Lerp(diveSpeed.y, cfg.birdSpeed * .3f, dt * 7);
            Vector3 next = at + diveSpeed * dt;
            next.y = Max(next.y, H(next.x, next.z) + .75f);
            at = next;
            TurnBird(bird, diveSpeed, 16, dt);
            if (!diveHit && (at - chest).sqrMagnitude < .72f * .72f)
            {
                diveHit = true;
                Bite(bird, nightLevel);
            }
            if (bird.timer <= 0)
                LeaveDive(bird);
        }
        else
        {
            bird.recovery -= dt;
            float since = cfg.birdReturn - bird.recovery,
                back = Curve(Sat(since / cfg.birdReturn));
            float heading = bird.dir,
                slope = bird.slope;
            BirdOrbit(diver, bird);
            bird.dir = heading + Delta(bird.dir - heading) * back;
            bird.slope = Lerp(slope, bird.slope, dt * 3 + back * back);
            // Der Schwung trägt den Vogel weiter, während ihn die Kreisbahn langsam aufnimmt
            Vector3 glide =
                diveLeft + diveSpeed * (BirdGlide * (1 - Mathf.Exp(-since / BirdGlide)));
            glide.y = Max(glide.y, H(glide.x, glide.z) + .75f);
            at = Vector3.Lerp(glide, new Vector3(bird.x, bird.y, bird.z), back);
            if (bird.recovery <= 0)
                EndDive();
        }
        bird.x = at.x;
        bird.y = at.y;
        bird.z = at.z;
    }

    /// <summary>Dreht einen Vogel weich in seine Flugrichtung.</summary>
    void TurnBird(Animal bird, Vector3 way, float rate, float dt)
    {
        float part = 1 - Mathf.Exp(-rate * dt);
        bird.dir += Delta(Atan2(way.x, way.z) - bird.dir) * part;
        bird.slope += (Atan2(-way.y, Dist(way.x, way.z)) - bird.slope) * part;
    }

    /// <summary>Beginnt den Rückflug auf die Kreisbahn, auch mitten in der Warnung oder nach einem Treffer.</summary>
    void LeaveDive(Animal bird)
    {
        if (bird.timer <= 0 && bird.wind > 0)
            diveSpeed = Vector3.zero; // stand noch in der Luft
        bird.wind = bird.timer = 0;
        bird.recovery = cfg.birdReturn;
        bird.angry = false;
        diveLeft = new Vector3(bird.x, bird.y, bird.z);
    }

    /// <summary>Beendet den Angriff und beginnt die Pause bis zum nächsten.</summary>
    void EndDive()
    {
        Animal bird = birds[diver];
        bird.angry = false;
        bird.wind = bird.timer = bird.recovery = 0;
        diver = -1;
        birdPause = cfg.birdInterval;
    }

    /// <summary>Prüft, ob der Schneeball auf dem Weg delta einen Vogel trifft.</summary>
    bool SnowballHitsBird(Vector3 delta)
    {
        if (!BirdBiome || birds[0] == null)
            return false;
        for (int i = 0; i < birds.Length; i++)
        {
            Animal bird = birds[i];
            if (bird.health <= 0 || Peaceful(bird))
                continue;
            var centre = new Vector3(bird.x, bird.y, bird.z);
            float along = Mathf.Clamp01(
                Vector3.Dot(centre - snowballPosition, delta)
                    / Mathf.Max(.0001f, delta.sqrMagnitude)
            );
            if ((snowballPosition + delta * along - centre).sqrMagnitude > .5f * .5f)
                continue;
            bird.health -= SnowballDamage(biome);
            hit = .157f;
            Sound("hit", .457f);
            Burst(bird.x, bird.y, bird.z, "flake", 12, .1f);
            if (bird.health <= 0)
            {
                bird.health = 0;
                bird.death = BirdFall;
                StartRespawn(bird);
                MaybeDropStar(bird, bird.y);
            }
            if (i == diver && bird.health <= 0)
                EndDive();
            else if (i == diver && bird.recovery <= 0)
                LeaveDive(bird);
            return true;
        }
        return false;
    }

    /// <summary>Zeichnet die Vögel. Außerhalb eines Angriffs folgt die Lage direkt der Uhr.</summary>
    void DrawBirds()
    {
        if (!BirdBiome)
            return;
        if (birds[0] == null)
            ResetBirds();
        string model = biome == BiomeJungle ? "parrot" : "bird";
        for (int i = 0; i < birds.Length; i++)
        {
            Animal bird = birds[i];
            bool down = bird.health <= 0;
            float done = BurrowOf(bird);
            if (done >= 1 || landBird[i] >= 1) // sitzt auf der Figur, siehe DrawLanded
                continue;
            if (!down && i != diver)
                BirdOrbit(i, bird);
            BlowPose look = bird.look;
            float scared = down ? 1 : 0,
                landing = landBird[i],
                // Im Anflug wird geschlagen, erst kurz vor dem Sitzen legen sich die Flügel an
                rest = Max(Max(birdSleep, PerchPart(i)) * (1 - landing), Sat((landing - .85f) / .15f));
            BurrowView view = done > 0 ? BeginBurrow(bird, done) : default;
            float orbit = .34f * clock + i * 2.4f;
            Root(
                bird.x,
                bird.y,
                bird.z,
                bird.dir,
                bird.slope,
                Lerp(.31f * Sin(6 * orbit) * (1 - rest), .5f * Sin(clock * 9), look.strike),
                Lerp(1, cfg.landSize, Curve(landing))
            );
            Part(model, 0, 0, 0, 0, 0);
            // Beim Warnen schlagen die Flügel schnell und weit, im Sturzflug liegen sie an
            float flap =
                .023f
                + .746f
                    * LoopPose(32, clock * 12 + i + .32f * Sin(clock * 3 + i))
                    * Sat(.8f + Sin(clock * 1.69f + i));
            flap = Lerp(flap, .8f * Sin(clock * 15 + i), birdJoy);
            flap = Lerp(flap, -1.25f, rest); // sitzt und schläft mit angelegten Flügeln
            flap = Lerp(flap, .8f * Sin(clock * 16), look.retreat);
            flap = Lerp(flap, .85f * Sin(clock * 24), look.held);
            flap = Lerp(flap, .95f, look.strike);
            flap = Lerp(flap, .9f * Sin(clock * 27) * (1 - done), scared); // flattert davon
            for (int side = -1; side <= 1; side += 2)
                Put(model + "Wing", .083f * side, .027f, 0, 0, 0, side * flap, side, 1, 1, true);
            if (birdSleep > .8f && landing <= 0)
                for (int side = -1; side <= 1; side += 2)
                    Put(
                        "kitLidPeach",
                        .085f * side,
                        .155f,
                        .265f,
                        0,
                        0,
                        0,
                        .032f,
                        .032f,
                        .032f,
                        true
                    );
            if (done > 0)
                EndBurrow(bird, view);
            if (i != diver)
                continue;
            float dark = NightLevel(); // rot nur bei Nacht
            if (dark > .03f)
                AnimalEyes(.05f, .2f, .05f, Max(.8f * dark, Sat(cfg.threat) * Sat(dark * 6)));
            WarningSign(bird);
        }
    }
}
