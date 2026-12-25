using UnityEngine;

// Klima: Hitze, Kälte, Wasser und Heilstationen.
public sealed partial class Fernlicht
{
    /// <summary>Prüft, ob die Biene freie Sicht auf die Spielfigur hat.</summary>
    bool Exposed()
    {
        float dx = x - beeX,
            dz = z - beeZ;
        float len2 = Max(.001f, dx * dx + dz * dz);
        float eyeY = beeY + .08f;
        if (
            Segment(beeX, eyeY, beeZ, dx, y + (sneak ? 1.18f : 1.55f) - eyeY, dz, .02f, false)
            < .99f
        )
            return false;
        float target = y + (sneak ? 1.19f : 1.67f);
        for (int i = 1; i < 16; i++)
        {
            float t = i / 16f;
            if (H(beeX + dx * t, beeZ + dz * t) > Lerp(eyeY, target, t))
                return false;
        }
        for (int i = 0; i < rocks.Count; i++)
        {
            Thing r = rocks[i];
            if (Abs(r.x - beeX) > 17 || Abs(r.z - beeZ) > 17)
                continue;
            float t = ((r.x - beeX) * dx + (r.z - beeZ) * dz) / len2;
            if (t <= 0 || t >= 1)
                continue;
            float width = r.r * 1.03f;
            if (
                Sq(r.x - beeX - dx * t) + Sq(r.z - beeZ - dz * t) < width * width
                && Lerp(eyeY, target, t) < r.y + 4 * r.s
            )
                return false;
        }
        return true;
    }

    /// <summary>Wendet das Biom auf die Spielfigur an: Hitze, Durst, Kälte, Heilung an Stationen und Umgebungsgeräusche.</summary>
    void Climate(float dt)
    {
        biome = Zone(x, z);

        leaf = Lerp(leaf, biome == BiomeAutumn ? 1 : 0, dt * 1.35f);
        dust = Lerp(dust, biome == BiomeDesert ? 1 : 0, dt * 1.35f);
        snow = Lerp(snow, biome == BiomeSnow ? 1 : 0, dt * 1.35f);
        tide = Lerp(tide, biome == BiomeWater ? 1 : 0, dt * 1.35f);
        if (biome == BiomeDesert)
        {
            water = Max(0, water - dt * cfg.thirst * (fast ? 2.45f : 1.55f));
            heat = Min(100, heat + dt * cfg.heating);
        }
        else
        {
            heat = Max(0, heat - cfg.cooling * dt);
            water = Min(100, water + cfg.hydration * dt);
        }
        if (
            biome != BiomeWater
            && (nearestFire < 0 || biome == BiomeDesert || biome == BiomeSnow && !coat)
        )
        {
            float rate =
                biome == BiomeJungle
                    ? cfg.jungle
                    : (
                        biome == BiomeAutumn
                            ? cfg.autumn
                            : (
                                biome == BiomeDesert
                                    ? cfg.desert + heat * .018f
                                    : (coat ? cfg.insulated : cfg.frost)
                            )
                    );
            life -= dt * rate * cfg.exposure;
            if (life <= 0)
            {
                BeginDeath();
                return;
            }
        }
        if (biome == BiomeDesert && heat >= 99 && pant <= 0)
        {
            Sound("burn", .29f);
            pant = 4.8f;
        }
        reactionTime -= dt;
        if (reactionTime <= 0 && (biome == BiomeSnow || (biome == BiomeDesert && heat > 40)))
        {
            Sound(
                biome == BiomeSnow ? (Rand(0, 1) < .5f ? "shiver" : "cold") : "panting",
                biome == BiomeSnow && coat ? .22f : .52f
            );
            if (feedbackTimer <= 0 && ((biome == BiomeSnow && !coat) || heat > 68))
                Feedback(
                    biome == BiomeSnow ? "I'm freezing!" : "It's way too hot here!",
                    2.4f,
                    true
                );
            reactionTime = biome == BiomeSnow && coat ? Rand(10, 18) : Rand(3.4f, 5.3f);
        }
        bool atFire = nearestFire >= 0 && biome != BiomeDesert && (biome != BiomeSnow || coat);
        if (atFire && life < maxLife - 1 && (!wasAtFire || fireComforted))
        {
            fireComforted = false;
            Sound("heal", .59f);
            Feedback("The air is filtered here. I can breathe again.", 2.2f, true);
        }
        if (atFire && life < maxLife - 1)
        {
            healBubbleTimer -= dt;
            if (healBubbleTimer <= 0)
            {
                SpawnAirBubbles(fires[nearestFire]);
                healBubbleTimer = .28f;
            }
        }
        else
            healBubbleTimer = 0;
        if (atFire)
        {
            float healed = Min(maxLife - life, dt * cfg.healing);
            life += healed;
            GainHpSkill(healed);
            if (life >= maxLife - .1f && !fireComforted)
            {
                fireComforted = true;
                Sound("well", .64f);
                Feedback("I'm feeling great again!", 2.2f, true);
            }
        }
        wasAtFire = atFire;
        pant -= dt;
        if (pant <= 0 && biome == BiomeWater && life < 53)
        {
            pant = 1.4f + life * .018f;
            Sound("breath", .53f);
        }
        animalCall -= dt;
        if (biome == BiomeJungle && animalCall <= 0)
        {
            Sound(Rand(0, 1) < .49f ? "monkeys" : "frogs", Rand(.22f, .39f));
            animalCall = Rand(5, 10);
        }
        soundTime -= dt;
        if (soundTime <= 0)
        {
            if (biome == BiomeJungle || biome == BiomeAutumn)
                Sound("chirp", .242f);
            if (biome == BiomeWater)
                Sound("splash", .32f);
            soundTime = Rand(4.1f, 9.73f);
        }
    }

    /// <summary>Stellt die Tageszeit ein: 0 automatisch, 1 Tag, 2 Nacht.</summary>
    void SetDayMode(int mode)
    {
        dayMode = mode;
        if (mode == 1)
            dayPhase = 0;
        else if (mode == 2)
            dayPhase = .5f;
    }
}
