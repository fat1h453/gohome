using UnityEngine;

// Fortbewegung. Der Greifhaken steht in Fernlicht.Grapple.cs, der Dämpfungssprung in Fernlicht.JumpBoots.cs.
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
        // Nach dem Absturz bleibt die Figur stehen, bis der Blick zur Erde vorbei ist
        if (EarthHolds)
        {
            a = b = 0;
            run = low = leap = false;
            jumpHeld = false;
        }
        // Während der Kamerazoom zur Erde läuft, bleiben Stick und Maus ohne Wirkung. Die Eingaben gelten je Bild und
        // stauen sich nicht auf, danach springt also nichts.
        if (EarthZooms || LookHeld)
            dx = dy = 0;
        if (Uppercut) // im Flug ohne Steuerung, nur der Blick bleibt frei
        {
            a = b = 0;
            run = low = leap = interact = fire = pressed = focus = false;
            jumpHeld = false;
        }
        dx *= cfg.sensitivity;
        dy *= cfg.sensitivity;
        if (InYard && OnBikeSeat)
        {
            // Die Kamera auf dem Motorrad folgt von selbst, siehe Story/Fernlicht.BikeCamera.cs
            // Wie zu Fuß: Die Kamera beim Fahren rechnet ihre Höhe andersherum. "Invert Drive Camera" dreht beide Achsen
            float way = invertDrive ? -1 : 1;
            LookFromBike(way * dx, -way * dy);
            GazeInput(way * dx);
            dx = dy = 0;
        }
        yaw += dx;
        pitch = Max(-.35f, Min(1.13f, pitch + dy));
        tilt = Max(-.131f, Min(.131f, tilt - dx * .29f));
        float n = Max(1, Dist(a, b));
        moveX = (a * Cos(yaw) + b * Sin(yaw)) / n;
        moveZ = (b * Cos(yaw) - a * Sin(yaw)) / n;
        rudder = a;
        throttle = b;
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

    /// <summary>Bewegt die Spielfigur: Greifhaken, Laufen, Springen, Schwerkraft, Schritte und Sprint-Training.</summary>
    void Travel(float dt)
    {
        if (DragonHolds)
        {
            CarryByDragon(dt);
            return;
        }
        if (StoryHolds)
        {
            HoldByStory();
            return;
        }
        if (Uppercut)
        {
            TickUppercut(dt);
            return;
        }
        if (Swimming)
        {
            Swim(dt);
            return;
        }
        if (grapple > 0)
        {
            if (HookFlying(dt))
                return;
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
        // Nach dem Tritt des Kängurus trägt der Schwung, bis die Figur landet
        kickAir = grounded ? 0 : Max(0, kickAir - dt);
        float hold = dt * cfg.accel * (kickAir > 0 ? cfg.kangSteer : 1);
        u = Lerp(u, moveX * speed, hold);
        w = Lerp(w, moveZ * speed, hold);
        KeyFlight();
        if (!BootJump(dt) && grounded && jump && !sneak)
        {
            ascent = true; ascentTop = y;
            v = cfg.jumpForce;
            grounded = false;
            hopping = true;
            Sound("jump", .52f);
        }
        float a = x + u * dt,
            c = z + w * dt;
        Resolve(a, y, c, .304f, sneak ? 1.44f : 1.859f, true);
        // solvedFloor gehört sonst den Kreaturen, die später im Bild Resolve aufrufen. Die Füße brauchen den Wert der Figur.
        footSolid = solvedFloor;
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
        float h = DeckFloor(a,c,Max(solvedFloor,H(a,c)));
        if (
            h > y + .176f
            || ClimbsHill(a, c)
            || (DX(a, c) > 87 && h - y > Max(.024f, Dist(a - x, c - z) * 1.31f) && v <= 0)
        )
        {
            a = x;
            c = z;
            h = DeckFloor(x,z,Max(H(x, z), solvedFloor));
        }
        float covered = Dist(x - a, z - c);
        x = a;
        z = c;
        v -= cfg.gravity * dt;
        float previousFoot = y;
        y += v * dt;
        if (ascent) ascentTop = Max(ascentTop,y);
        if (!InRealm && v < 0 && BellyContact(previousFoot,y))
        {
            ascent = false;
            return;
        }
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
                LandingSound();
            }
            y = h;
            v = 0;
            // Der Speicherknopf wirft die Figur gleich wieder hoch
            ascent = false;
            grounded = !LandsOnKey(h);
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
            }
            if (sprintSkillLevel >= sprintSkillMaxLevel)
                sprintSkillProgress = 0;
        }
        if (sp > .35f)
        {
            // Mit Eingabe gilt die gewünschte Richtung, die Geschwindigkeit folgt ihr erst mit Verzögerung
            bool steering = Dist(moveX, moveZ) > .1f;
            if (kickAir <= 0)
                dir += Delta(Atan2(steering ? moveX : u, steering ? moveZ : w) - dir) * Sat(dt * 24);
            gait += (u * Sin(dir) + w * Cos(dir) < -.1f ? -1 : 1) * dt * GaitRate(sp);
            foot -= dt;
            if (grounded && foot <= 0)
            {
                StepSound();
                foot = 3.14159f / Max(4.3f, GaitRate(sp));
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
        AbortExcursion();
        x = a;
        z = c;
        y = H(x, z);
        u = 0;
        v = 0;
        w = 0;
        camY = y;
        peak = stepIndex;
        grapple = 0;
        ResetBoost();
        keyFling = false;
        latch = 0;
        grounded = true;
        invul = 4;
        EndVisit();
        flingClock = castRun = -1;
        biome = Zone(x, z);
        Nearby();
    }
}
