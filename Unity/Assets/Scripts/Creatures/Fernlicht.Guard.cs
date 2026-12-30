using UnityEngine;

// Verhalten der Wache im Schnee.
public sealed partial class Fernlicht
{
    float guardYaw = 0; // Blickrichtung des Inuit
    float guardPitch = 0; // Neigung beim Zielen
    float guardBlend = 0; // Anteil der Zielhaltung

    /// <summary>
    /// Auf jedes feindliche Wintertier in Reichweite schießt er. Den Jeti lassen Kugeln kalt, den besiegt nur der Gorilla.
    /// </summary>
    bool GuardTarget(Animal e) =>
        e.health > 0
        && e.kind != KindYeti
        && !NightHidden(e)
        && SpeciesOf(e).biome == BiomeSnow
        && !Peaceful(e);

    /// <summary>Der Inuit verteidigt sein Iglu gegen alle Wintertiere.</summary>
    void Guard(float dt, float night)
    {
        float range = cfg.guardRadius,
            eye = H(nx, nz) + 1.46f;
        if (HostAway)
        {
            guardBlend = Lerp(guardBlend, 0, dt * 10); // im Iglu und auf dem Weg dorthin zielt er nicht
            return;
        }
        Animal wolf = null,
            watched = null; // belagernder Wolf ohne freie Schusslinie, er behält ihn im Visier
        float nearest = range;
        if (cfg.guardEnabled > .5f)
            foreach (Animal target in creatures)
            {
                if (!GuardTarget(target))
                    continue;
                float dx = target.x - nx,
                    dz = target.z - nz,
                    d = Dist(dx, dz),
                    dy = target.y + SpeciesOf(target).centre - eye;
                if (d < nearest && SiegeWolf(target))
                {
                    watched = target;
                    nearest = d;
                }
                if (d >= range)
                    continue;
                float f = Min(.98f, 1.02f / Max(.01f, d));
                if (
                    d > 1.1f
                    && Segment(
                        nx + dx * f,
                        eye + dy * f,
                        nz + dz * f,
                        dx * (1 - f),
                        dy * (1 - f),
                        dz * (1 - f),
                        .02f,
                        false
                    ) < .99f
                )
                    continue;
                bool clear = true;
                for (int j = 1; j < 16; j++)
                {
                    float p = j * .0625f;
                    if (H(nx + p * dx, nz + p * dz) > eye + p * dy)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear)
                {
                    wolf = target;
                    range = d;
                }
            }
        if (inuitBeamTimer > 0)
            return;
        Animal aimed = wolf ?? watched;
        float goal = aimed == null ? Atan2(x - nx, z - nz) : Atan2(aimed.x - nx, aimed.z - nz);
        guardYaw += Delta(goal - guardYaw) * Sat(dt * cfg.guardTurn);
        guardBlend = Lerp(guardBlend, aimed == null ? 0 : 1, dt * 10);
        if (aimed == null)
            return;
        guardPitch = Lerp(guardPitch, Atan2(eye - aimed.y - SpeciesOf(aimed).centre, Max(1, wolf == null ? nearest : range)), dt * 12);
        if (wolf == null)
            return;
        if (guardBlend < .91f || Abs(Delta(goal - guardYaw)) > .11f || inuitShotCooldown > 0)
            return;
        inuitShotCooldown = cfg.guardInterval;
        inuitBeamTimer = .14f;
        inuitBeamX = wolf.x;
        inuitBeamY = wolf.y + SpeciesOf(wolf).centre;
        inuitBeamZ = wolf.z;
        // Belagernde Wölfe halten eine feste Zahl Schüsse aus, sonst wäre der Kampf nach einem Augenblick vorbei
        wolf.health -= SiegeWolf(wolf) ? wolf.life / Max(1, cfg.siegeShots) + .001f : cfg.guardDamage / (1 + cfg.armor * night);
        wolf.flash = .18f;
        if (D(nx, nz) < cfg.laserHear)
        {
            LaserShot(Sat(1 - D(nx, nz) / cfg.laserHear));
            Burst(wolf.x, inuitBeamY, wolf.z, "light", 9, .079f);
        }
        if (wolf.health <= 0)
        {
            wolf.health = 0;
            wolf.death = 3.24f;
            StartRespawn(wolf);
            wolf.wind = 0;
            wolf.recovery = 0;
            if (D(wolf.x, wolf.z) < 24)
                Sound(wolf.id, .5f);
        }
    }
}
