using UnityEngine;

// Papageien im Dschungel und Vögel im Herbst. Tagsüber kreisen sie nur, nachts stößt immer höchstens einer auf die
// Spielfigur herab: heranfliegen und warnen, geradeaus stürzen, zurück auf die Kreisbahn. Das Ziel steht beim Start
// des Sturzflugs fest, wer einen Schritt zur Seite macht, weicht aus. Werte: Debug-Menü, Seiten Wildlife und Animals.
public sealed partial class Fernlicht
{
    const float BirdReturn = 1.8f; // Dauer des Rückflugs auf die Kreisbahn (s)
    const float BirdFall = 1.2f; // Dauer des Absturzes nach einem Treffer (s)

    readonly Animal[] birds = new Animal[7];
    int diver = -1; // Vogel im Angriff oder -1
    float birdPause = 0; // Zeit bis zum nächsten Angriff
    bool diveHit = false; // dieser Sturzflug hat schon getroffen
    Vector3 diveWay; // Richtung des Sturzflugs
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
    }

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
        bird.slope = .12f * Sin(a * 3);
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
            if (bird.health <= 0)
            {
                bird.death = Max(0, bird.death - dt);
                bird.y = Max(H(bird.x, bird.z) + .1f, bird.y - dt * 9 * (1.2f - bird.death));
                bird.respawn -= dt * Mathf.Lerp(1, cfg.nightRespawn, nightLevel);
                if (bird.respawn > 0)
                    continue;
                bird.death = 0;
                bird.health = most;
            }
            // Unverletzte Vögel folgen einer Änderung im Debug-Menü sofort
            bird.health = bird.health >= bird.life ? most : Min(bird.health, most);
            bird.life = most;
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
            at = Vector3.Lerp(at, post, 1 - Mathf.Exp(-dt * 7 / Mathf.Max(.2f, bird.windSpan)));
            bird.dir += Delta(Atan2(x - at.x, z - at.z) - bird.dir) * Min(1, dt * 9);
            bird.slope = Lerp(bird.slope, -.3f, dt * 6);
            if (bird.wind <= 0)
            {
                bird.wind = 0;
                diveWay = (chest - at).normalized;
                bird.timer = (chest - at).magnitude / cfg.birdSpeed + .35f;
                bird.dir = Atan2(diveWay.x, diveWay.z);
                bird.slope = Mathf.Asin(-diveWay.y);
            }
        }
        else if (bird.timer > 0)
        {
            bird.timer -= dt;
            Vector3 next = at + diveWay * cfg.birdSpeed * dt;
            // Nach dem Vorbeiflug zieht der Vogel über dem Boden wieder hoch
            next.y = Max(next.y, H(next.x, next.z) + .75f);
            at = next;
            if (!diveHit && (at - chest).sqrMagnitude < .72f * .72f)
            {
                diveHit = true;
                Bite(bird, nightLevel);
            }
            if (bird.timer <= 0)
            {
                bird.timer = 0;
                bird.recovery = BirdReturn;
                bird.angry = false;
                diveLeft = at;
            }
        }
        else
        {
            bird.recovery -= dt;
            float back = Curve(Sat(1 - bird.recovery / BirdReturn));
            float heading = bird.dir;
            BirdOrbit(diver, bird);
            bird.dir = heading + Delta(bird.dir - heading) * back;
            at = Vector3.Lerp(diveLeft, new Vector3(bird.x, bird.y, bird.z), back);
            if (bird.recovery <= 0)
                EndDive();
        }
        bird.x = at.x;
        bird.y = at.y;
        bird.z = at.z;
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
            if (bird.health <= 0)
                continue;
            var centre = new Vector3(bird.x, bird.y, bird.z);
            float along = Mathf.Clamp01(
                Vector3.Dot(centre - snowballPosition, delta)
                    / Mathf.Max(.0001f, delta.sqrMagnitude)
            );
            if ((snowballPosition + delta * along - centre).sqrMagnitude > .5f * .5f)
                continue;
            bird.health -= cfg.snowballPower;
            hit = .157f;
            Sound("hit", .457f);
            Burst(bird.x, bird.y, bird.z, "flake", 12, .1f);
            if (bird.health <= 0)
            {
                bird.health = 0;
                bird.death = BirdFall;
                bird.respawn = Max(cfg.respawnTime, BirdFall);
                MaybeDropStar(bird.x, bird.y, bird.z);
            }
            if (i == diver)
                EndDive();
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
            if (down && bird.death <= 0)
                continue;
            if (!down && i != diver)
                BirdOrbit(i, bird);
            bool diving = i == diver && bird.wind <= 0 && bird.timer > 0;
            bool warning = i == diver && bird.wind > 0;
            float orbit = .34f * clock + i * 2.4f;
            Root(
                bird.x,
                bird.y,
                bird.z,
                bird.dir,
                bird.slope + (down ? clock * 7 : 0),
                diving ? .5f * Sin(clock * 9) : .31f * Sin(6 * orbit),
                1
            );
            Part(model, 0, 0, 0, 0, 0);
            // Beim Warnen schlagen die Flügel schnell und weit, im Sturzflug liegen sie an
            float flap =
                .023f
                + .746f
                    * LoopPose(32, clock * 12 + i + .32f * Sin(clock * 3 + i))
                    * Sat(.8f + Sin(clock * 1.69f + i));
            if (warning)
                flap = .85f * Sin(clock * 24);
            else if (diving)
                flap = .95f;
            else if (down)
                flap = -.7f + .2f * Sin(clock * 30);
            for (int side = -1; side <= 1; side += 2)
                Put(model + "Wing", .083f * side, .027f, 0, 0, 0, side * flap, side, 1, 1, true);
            if (i != diver)
                continue;
            AnimalEyes(.05f, .2f, .05f, Sat((.58f - daylight) / .3f) * .8f);
            WarningSign(bird);
        }
    }
}
