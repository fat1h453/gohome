using UnityEngine;

// Fortbewegung und Greifhaken.
public sealed partial class Fernlicht
{
    /// <summary>Übernimmt die Eingaben eines Bildes, unabhängig vom Eingabegerät.</summary>
    void InputFrame(
        float a,
        float b,
        float dx,
        float dy,
        bool run,
        bool low,
        bool leap,
        bool interact,
        bool fire,
        bool pressed,
        bool focus
    )
    {
        if (state != StatePlaying)
            return;
        dx *= cfg.sensitivity;
        dy *= cfg.sensitivity;
        yaw += dx;
        pitch = Max(-.35f, Min(1.13f, pitch + dy));
        tilt = Max(-.131f, Min(.131f, tilt - dx * .29f));
        float n = Max(1, Dist(a, b));
        moveX = (a * Cos(yaw) + b * Sin(yaw)) / n;
        moveZ = (b * Cos(yaw) - a * Sin(yaw)) / n;
        sneak = low;
        fast = run && !low;
        shoot = fire;
        tap = tap || pressed;
        aim = focus;
        jump = jump || leap;
        use = use || interact;
    }

    /// <summary>Greifhaken-Station: 0 ist das Tor, 1 bis 5 sind die Plattformen.</summary>
    Thing Anchor(int index)
    {
        if (index == 0)
            return Spot(gateX, H(gateX, gateZ), gateZ);
        return peaks[index - 1];
    }

    /// <summary>Sucht die Station, auf die die Spielfigur schaut. Erlaubt sind nur benachbarte Stationen.</summary>
    int TetherTarget()
    {
        int best = -1;
        float score = -2,
            bestDistance = 999;
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing t = Anchor(i);
            float dis = D(t.x, t.z);
            if (dis > cfg.grappleRange || dis < 2.1f)
                continue;
            if (action != ActionGrappleReturn && Abs(i - peak) > 1)
                continue;
            if (i == peak && Abs(y - t.y) < 2.5f)
                continue;
            float facing = ((t.x - x) * Sin(yaw) + (t.z - z) * Cos(yaw)) / dis;
            if (facing > score + .025f || (Abs(facing - score) <= .025f && dis < bestDistance))
            {
                best = i;
                score = facing;
                bestDistance = dis;
            }
        }
        return best;
    }

    /// <summary>Startet den Flug mit dem Greifhaken.</summary>
    void Tether()
    {
        if (ropes < 3 || grapple > 0 || latch > 0)
            return;
        int best = TetherTarget();
        if (best < 0)
            return;
        Thing p = Anchor(best);
        gx = p.x;
        gy = p.y;
        gz = p.z;
        markIndex = best;
        startX = x;
        startY = y;
        startZ = z;
        grapple = 1;
        u = 0;
        v = 0;
        w = 0;
        dir = Atan2(gx - x, gz - z);
        Sound("rope", .86f);
        shake = .091f;
    }

    /// <summary>Bewegt die Spielfigur: Greifhaken, Laufen, Springen, Schwerkraft, Schritte und Sprint-Training.</summary>
    void Travel(float dt)
    {
        if (grapple > 0)
        {
            grapple = Max(0, grapple - dt * cfg.grappleSpeed);
            float t = 1 - grapple;
            float k = Curve(t);
            x = Lerp(startX, gx, k);
            z = Lerp(startZ, gz, k);
            y = Lerp(startY, gy, k) + Sin(t * 3.141593f) * 6.13f;
            grounded = false;

            if (grapple <= 0)
            {
                grounded = true;
                y = gy;
                peak = markIndex;
                safeX = x;
                safeZ = z;
                safeYaw = yaw;
                Save();
                shake = .117f;
                latch = .35f;
                Sound("take", .42f);
                Burst(x, y + .11f, z, "ember", 13, .09f);
            }
            return;
        }
        float sprintMultiplier = Mathf.Pow(sprintSkillSpeedMultiplier, sprintSkillLevel - 1);
        float speed =
            sneak ? cfg.sneakSpeed
            : fast ? sprintSpeed * sprintMultiplier
            : walkSpeed * sprintMultiplier;
        if (y < -1.04f)
            speed *= cfg.wetSpeed;
        speed *= 1 - injury * .154f;
        if (aim)
            speed *= cfg.aimSpeed;
        u = Lerp(u, moveX * speed, dt * cfg.accel);
        w = Lerp(w, moveZ * speed, dt * cfg.accel);
        if (grounded && jump && !sneak)
        {
            v = cfg.jumpForce;
            grounded = false;
            Sound("jump", .52f);
        }
        float a = x + u * dt,
            c = z + w * dt;
        Resolve(a, y, c, .304f, sneak ? 1.44f : 1.859f, true);
        a = solvedX;
        c = solvedZ;
        if (DX(a, c) > 67 && DX(a, c) < 87)
        {
            a = x;
            c = z;
        }
        if (Edge(a, c) > -2.36f)
        {
            a = x;
            c = z;
        }
        float h = Max(solvedFloor, H(a, c));
        if (
            h > y + .176f
            || (DX(a, c) > 87 && h - y > Max(.024f, Dist(a - x, c - z) * 1.31f) && v <= 0)
        )
        {
            a = x;
            c = z;
            h = Max(H(x, z), solvedFloor);
        }
        float covered = Dist(x - a, z - c);
        x = a;
        z = c;
        v -= cfg.gravity * dt;
        y += v * dt;
        if (v > 0 && y > solvedRoof)
        {
            y = solvedRoof;
            v = 0;
        }
        if (y <= h + .041f && v <= 0)
        {
            if (!grounded && v < -4)
            {
                shake = Min(.228f, -v * .014f);
                Sound(y < -.99f ? "splash" : "step", .65f);
            }
            y = h;
            v = 0;
            grounded = true;
        }
        else
            grounded = false;
        float sp = Min(Dist(u, w), covered / dt);
        walkRate = Lerp(walkRate, sp, dt * 19);
        float sprintTarget =
            fast && !aim && grounded ? Curve(Sat((walkRate - cfg.sprintGate + .35f) / .7f)) : 0;
        sprintBlend = Lerp(sprintBlend, sprintTarget, dt * 12);
        if (grounded && fast && sp > .35f && !sneak && sprintSkillLevel < sprintSkillMaxLevel)
        {
            sprintSkillProgress += dt * cfg.xp;
            while (
                sprintSkillLevel < sprintSkillMaxLevel
                && sprintSkillProgress >= SprintSkillRequirement()
            )
            {
                sprintSkillProgress -= SprintSkillRequirement();
                sprintSkillLevel++;
                skillLevelUpToast = cfg.notice;
                orbLevelUpType = 1;
                Sound("reward", .72f);
                Save();
            }
            if (sprintSkillLevel >= sprintSkillMaxLevel)
                sprintSkillProgress = 0;
        }
        if (sp > .35f)
        {
            dir += Delta(Atan2(u, w) - dir) * dt * 16;
            gait +=
                (u * Sin(dir) + w * Cos(dir) < -.1f ? -1 : 1)
                * dt
                * cfg.cadence
                * Lerp(
                    Min(15, sp * 2.15f + Min(1, sp) * 1.76f),
                    Min(15.3f, 8.35f + sp * .94f),
                    sprintBlend
                );
            foot -= dt;
            if (grounded && foot <= 0)
            {
                string id =
                    y < -.96f
                        ? "splash"
                        : (
                            biome == BiomeSnow
                                ? (Sin(gait) > 0 ? "snowstep" : "snow")
                                : (
                                    biome == BiomeAutumn
                                        ? (Sin(gait) > 0 ? "leafstep" : "leaves")
                                        : (biome == BiomeDesert ? "sand" : "step")
                                )
                        );
                Sound(id, sneak ? .087f : .29f);
                foot =
                    3.14159f
                    / Max(
                        4.3f,
                        cfg.cadence
                            * Lerp(
                                Min(15, sp * 2.15f + Min(1, sp) * 1.76f),
                                Min(15.3f, 8.35f + sp * .94f),
                                sprintBlend
                            )
                    );
                if (y < -.96f)
                    Burst(x, -.95f, z, "flake", 3, .037f);
            }
            breath -= dt;
            if (breath <= 0 && fast && biome == BiomeWater)
            {
                breath = 2.64f;
                Sound("breath", .32f);
            }
        }
        if (aim || shoot || attack > .13f)
            dir += Delta(yaw - dir) * Sat(dt * 26);
    }

    /// <summary>Versetzt die Spielfigur (Debug-Menü).</summary>
    void WarpTo(float a, float c, int stepIndex)
    {
        x = a;
        z = c;
        y = H(x, z);
        u = 0;
        v = 0;
        w = 0;
        camY = y;
        peak = stepIndex;
        grapple = 0;
        latch = 0;
        grounded = true;
        invul = 4;
        biome = Zone(x, z);
        Nearby();
    }
}
