using UnityEngine;

// Angriffe und Projektile des Spielers.
public sealed partial class Fernlicht
{
    float fxBeam = 0; // letzter Trefferpunkt
    float fyBeam = 0;
    float fzBeam = 0;
    float inuitShotCooldown = 0; // Zeit bis zum nächsten Schuss des Inuit
    float inuitBeamTimer = 0; // Restzeit des sichtbaren Schusses
    float inuitBeamX = 0; // Ziel des Schusses
    float inuitBeamY = 0;
    float inuitBeamZ = 0;
    bool snowballFlying = false; // Schneeball ist unterwegs
    Vector3 snowballPosition; // Position des Schneeballs
    Vector3 snowballVelocity; // Geschwindigkeit des Schneeballs

    /// <summary>Löst einen Angriff aus: Faustschlag, mit Handschuh Schneeball, mit Angel Auswerfen.</summary>
    void Combat()
    {
        if (Carried || Swimming || attack > 0 || grapple > 0 || BoostBlocksAttack || SwappingHands)
            return;
        if (RodWorn)
        {
            CastRod();
            return;
        }
        if (GloveWorn)
        {
            ThrowSnowball();
            return;
        }
        int tier = 0; // Fäuste
        attack = (tier == 0 ? .47f : (tier == 1 ? .35f : .245f)) / attackSpeed;
        kick = .116f / attackSpeed;
        dir = yaw;
        if (tier == 0)
        {
            delay = .135f / attackSpeed;
            return;
        }
        Impact(tier);
    }

    /// <summary>Wirft einen Schneeball in Blickrichtung. Es fliegt immer nur einer.</summary>
    void ThrowSnowball()
    {
        if (snowballFlying)
            return;
        snowballFlying = true;
        float cp = Cos(pan);
        snowballPosition = new Vector3(x + .38f * Cos(yaw), y + 1.34f, z - .38f * Sin(yaw));
        snowballVelocity =
            new Vector3(Sin(ang) * cp, -Sin(pan), Cos(ang) * cp).normalized * cfg.snowballSpeed;
        attack = 1f / Mathf.Max(.1f, cfg.snowballFireRate);
        kick = .12f / attackSpeed;
        SnowThrown();
    }

    /// <summary>Schaden des Schneeballs. Tiere aus dem Winterbiom macht er nichts aus.</summary>
    float SnowballDamage(int home) =>
        cfg.snowballPower * (home == BiomeSnow ? cfg.snowballWinter : 1);

    /// <summary>Bewegt den Schneeball und prüft Treffer.</summary>
    void TickSnowball(float dt)
    {
        if (!snowballFlying)
            return;
        Vector3 next = snowballPosition + snowballVelocity * dt;
        Vector3 delta = next - snowballPosition;
        if (BeeOut)
        {
            Vector3 beeCenter = new Vector3(beeX, beeY, beeZ);
            float beeT = Mathf.Clamp01(
                Vector3.Dot(beeCenter - snowballPosition, delta)
                    / Mathf.Max(.0001f, delta.sqrMagnitude)
            );
            if ((snowballPosition + delta * beeT - beeCenter).sqrMagnitude < .42f * .42f)
            {
                beeHealth -= cfg.snowballPower;
                Burst(beeX, beeY, beeZ, "light", 12, .12f);
                if (beeHealth <= 0)
                {
                    beeHealth = 0;
                    beePresent = false;
                    beeRespawn = BeeRespawnTime();
                    DropBee();
                    flee = 0;
                    MaybeDropStar(animalTunings[0], NightLevel() >= .5f, beeX, beeY, beeZ);
                }
                snowballFlying = false;
                return;
            }
        }
        if (SnowballHitsBird(delta) || InRealm && SnowballHitsStory(delta))
        {
            snowballFlying = false;
            return;
        }
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal target = creatures[i];
            if (target.health <= 0 || target.kind == KindFish || Peaceful(target))
                continue;
            float targetY = target.y + SpeciesOf(target).centre;
            Vector3 center = new Vector3(target.x, targetY, target.z);
            float t = Mathf.Clamp01(
                Vector3.Dot(center - snowballPosition, delta)
                    / Mathf.Max(.0001f, delta.sqrMagnitude)
            );
            Vector3 closest = snowballPosition + delta * t;
            float radius = SpeciesOf(target).hitRadius;
            if ((closest - center).sqrMagnitude > radius * radius)
                continue;
            if (LaughAtSnowball(target))
            {
                snowballFlying = false;
                return;
            }
            if (target.kind == KindKangaroo)
            {
                StartleKangaroo(target); // das kreisende Seil fegt den Ball weg
                snowballFlying = false;
                return;
            }
            float damage = SnowballDamage(SpeciesOf(target).biome);
            target.angry = true;
            if (damage <= 0) // Wintertiere kennen Schnee: Der Ball zerplatzt nur
            {
                Sound("hit", .2f);
                Burst(center.x, center.y, center.z, "flake", 16, .1f);
                snowballFlying = false;
                return;
            }
            target.health -= damage;
            target.flash = .219f;
            hit = .157f;
            Sound("hit", .457f);
            if (target.health <= 0)
            {
                target.health = 0;
                target.death = 3.24f;
                StartRespawn(target);
                target.wind = 0;
                target.recovery = 0;
                MaybeDropStar(target, center.y);
            }
            Burst(center.x, center.y, center.z, "flake", 12, .13f);
            snowballFlying = false;
            return;
        }
        if (
            Segment(
                snowballPosition.x,
                snowballPosition.y,
                snowballPosition.z,
                delta.x,
                delta.y,
                delta.z,
                .12f,
                false
            ) < .99f
        )
        {
            snowballFlying = false;
            return;
        }
        if (H(next.x, next.z) > next.y)
        {
            Burst(next.x, next.y, next.z, "flake", 7, .08f);
            snowballFlying = false;
            return;
        }
        snowballPosition = next;
        if ((snowballPosition - new Vector3(x, y, z)).sqrMagnitude > cfg.beamRange * cfg.beamRange)
            snowballFlying = false;
    }

    /// <summary>Trefferprüfung für Nahkampf (tier 0) und frühere Strahlenwaffen (tier 1 und 2).</summary>
    void Impact(int tier)
    {
        Sound(tier == 0 ? "knock" : (tier == 1 ? "shot" : "nova"), .59f);
        if (tier == 0)
            PunchBubbles();
        CameraPose();
        float dx = Sin(ang) * Cos(pan),
            dy = -Sin(pan),
            dz = Cos(ang) * Cos(pan);
        float range =
            cfg.beamRange
            * Segment(
                cx,
                cy,
                cz,
                dx * cfg.beamRange,
                dy * cfg.beamRange,
                dz * cfg.beamRange,
                .02f,
                false
            );
        if (tier > 0)
        {
            for (float q = 2; q < range; q += .33f)
            {
                if (H(cx + q * dx, cz + q * dz) > cy + q * dy + .08f)
                {
                    range = q;
                    break;
                }
            }
        }
        if (InRealm)
        {
            PunchStory();
            return;
        }
        float best = 999;
        int found = -1;
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            if (
                e.health <= 0
                || e.kind == KindFish
                || (e.kind == KindGorilla && !GloveWorn)
                || Peaceful(e)
            )
                continue;
            float dis = D(e.x, e.z);
            if (dis > cfg.beamRange + 4)
                continue;
            float a = e.x - cx,
                b = e.y + SpeciesOf(e).centre - cy,
                c = e.z - cz;
            float d = a * dx + b * dy + c * dz;
            float error = Dist(Dist(a - d * dx, c - d * dz), b - d * dy);
            if (tier == 0)
            {
                if (dis > cfg.punchReach || Abs(e.y - y) > 2.04f)
                    continue;
                error = dis;
            }
            else if (dis < 2.63f && Abs(e.y - y) < 2.13f)
                error = .22f;
            else if (d < 0 || d > range + .71f || error > cfg.aimRadius + Min(1.71f, d * .052f))
                continue;
            if (
                Segment(
                    x,
                    y + 1.24f,
                    z,
                    e.x - x,
                    e.y + SpeciesOf(e).centre - y - 1.24f,
                    e.z - z,
                    .017f,
                    false
                ) < .984f
            )
                continue;
            float cost = error + .026f * dis;
            if (cost < best)
            {
                best = cost;
                found = i;
            }
        }

        fxBeam = cx + range * dx;
        fyBeam = cy + range * dy;
        fzBeam = cz + range * dz;
        if (tier == 0 && PunchBee(best))
            return;
        if (found < 0)
            return;
        Animal enemy = creatures[found];
        fxBeam = enemy.x;
        fyBeam = enemy.y + SpeciesOf(enemy).centre;
        fzBeam = enemy.z;
        if ((enemy.kind == KindGorilla || enemy.kind == KindCrab) && (!GloveWorn || tier != 2))
            return;
        // Den Jeti besiegt nur der Gorilla mit den Eisarmen
        if (LaughAtSnowball(enemy))
            return;
        if (!PunchLands(enemy))
            return;
        if (tier == 0 && !SpeciesOf(enemy).punchable)
        {
            return;
        }

        if (enemy.kind == KindFish && stage < StageGlove)
        {
            return;
        }
        float attackDamage =
            tier == 2 && (enemy.kind <= KindCrab || enemy.kind == KindGorilla)
                ? cfg.laserPower
                : cfg.punchPower;
        float nightArmor = NightLevel();
        enemy.health -= attackDamage / (1 + cfg.armor * nightArmor);
        enemy.flash = .219f;
        enemy.angry = true;
        hit = .157f;
        Sound("hit", .457f);
        Burst(fxBeam, fyBeam, fzBeam, enemy.kind == KindWolf ? "flake" : "ember", 9, .119f);
        if (enemy.health > 0)
            return;
        enemy.death = 3.24f;
        StartRespawn(enemy);
        enemy.wind = 0;
        enemy.recovery = 0;
        Sound(enemy.id, .45f);
        Burst(fxBeam, fyBeam, fzBeam, "light", 22, .14f);
        MaybeDropStar(enemy, fyBeam);
        if (enemy.kind == KindFish)
        {
            fishIndex = found;
            fx = enemy.x;
            fy = -.89f;
            fz = enemy.z;
            Sound("splash", .69f);
            Advance(StageRod);
        }
        else if (enemy.kind == KindWolf && Count(3) == 0)
            Advance(stage);
        else if (enemy.kind == KindCrab && Count(4) == 0)
            Sound("reward", .72f);
    }
}
