using UnityEngine;

// Verhalten der Wache im Schnee.
public sealed partial class Fernlicht
{
    float guardYaw = 0; // Blickrichtung des Inuit
    float guardPitch = 0; // Neigung beim Zielen
    float guardBlend = 0; // Anteil der Zielhaltung

    /// <summary>Der Inuit verteidigt sein Iglu gegen Wölfe.</summary>
    void Guard(float dt, float night)
    {
        float range = cfg.guardRadius,
            eye = H(nx, nz) + 1.46f;
        if (HostAway)
        {
            guardBlend = Lerp(guardBlend, 0, dt * 10); // im Iglu und auf dem Weg dorthin zielt er nicht
            return;
        }
        Animal wolf = null;
        if (cfg.guardEnabled > .5f)
            for (int i = 7; i <= 9; i++)
            {
                Animal target = creatures[i];
                if (target.health <= 0)
                    continue;
                float dx = target.x - nx,
                    dz = target.z - nz,
                    d = Dist(dx, dz),
                    dy = target.y + .62f - eye;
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
        float goal = wolf == null ? Atan2(x - nx, z - nz) : Atan2(wolf.x - nx, wolf.z - nz);
        guardYaw += Delta(goal - guardYaw) * Sat(dt * cfg.guardTurn);
        guardBlend = Lerp(guardBlend, wolf == null ? 0 : 1, dt * 10);
        if (wolf == null)
            return;
        guardPitch = Lerp(guardPitch, Atan2(eye - wolf.y - .62f, range), dt * 12);
        if (guardBlend < .91f || Abs(Delta(goal - guardYaw)) > .11f || inuitShotCooldown > 0)
            return;
        inuitShotCooldown = cfg.guardInterval;
        inuitBeamTimer = .14f;
        inuitBeamX = wolf.x;
        inuitBeamY = wolf.y + .62f;
        inuitBeamZ = wolf.z;
        wolf.health -= cfg.guardDamage / (1 + cfg.armor * night);
        wolf.flash = .18f;
        if (D(nx, nz) < 45)
        {
            Sound("nova", .55f * Sat(1 - D(nx, nz) / 45));
            Burst(wolf.x, wolf.y + .62f, wolf.z, "light", 9, .079f);
        }
        if (wolf.health <= 0)
        {
            wolf.health = 0;
            wolf.death = 3.24f;
            wolf.respawn = cfg.respawnTime;
            wolf.wind = 0;
            wolf.recovery = 0;
            if (D(wolf.x, wolf.z) < 24)
                Sound("wolf", .5f);
        }
    }
}
