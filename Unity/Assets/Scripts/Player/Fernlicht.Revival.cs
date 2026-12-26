using UnityEngine;

// Hilfe des Respawnkanisters nach dem Tod, soweit sie nicht der Transport ist (siehe Fernlicht.RespawnStar.cs):
// Aufstehen am Todesort, Beatmung mit CO2, sicherer Platz und Schutz vor einem zweiten Tod gleich danach.
//
// Trägt die Figur einen Kanister, hilft er ihr dort, wo sie gestorben ist. Kann man dort nicht stehen (in der Luft,
// über der Schlucht, in tiefem Wasser), trägt er sie zuerst zum nächsten sicheren Punkt.
public sealed partial class Fernlicht
{
    bool rescueHere; // der getragene Kanister hilft, nicht der platzierte
    bool rescueCarry; // die Figur wird getragen, sonst steht sie am Todesort auf
    Vector3 rescueSpot; // hier steht die Figur am Ende
    float rescueYaw; // Blickrichtung der Figur am Ende
    int rescueLedge; // Greifhaken-Station dieses Platzes
    float rescueFloor; // Boden unter dem Todesort
    float helperWave; // Winken des Helfers 0 bis 1
    float bubbleDebt; // angefangene Blase der Beatmung
    Vector3 carrySpeed; // Tempo beim Transport, die Luftblasen fliegen mit
    float guardTime; // Schutz nach dem Aufstehen (s): kein Schaden durch Klima, Tiere halten Abstand
    const float BreathCycle = 1.25f, // Dauer eines Atemzugs
        DeepestWater = -1.45f, // tiefer im Wasser kann die Figur nicht knien
        BreathHold = .45f; // Anteil der Beatmungszeit, der nach einem Transport noch im Stehen folgt

    /// <summary>Ort und Blickrichtung des Helfers: der kleine Kanister vom Rucksack oder der platzierte.</summary>
    ref Vector3 HelperAt => ref (rescueHere ? ref petAt : ref starAt);
    ref float HelperTurn => ref (rescueHere ? ref petTurn : ref starTurn);

    /// <summary>Größe des Helfers. Der getragene Kanister wächst beim Anflug.</summary>
    float HelperSize =>
        rescueHere
            ? Lerp(cfg.starCarrySize, cfg.starHelpSize, Curve(Sat(rescueTime / RescueComing * 1.3f)))
            : cfg.starPlacedSize;

    /// <summary>Dauer des Anflugs, solange sinkt die Figur zusammen.</summary>
    float RescueComing => rescueCarry ? RescueCome : cfg.starHelpCome;

    /// <summary>Die Figur steht am Todesort auf.</summary>
    bool Rising => state == StateRescue && !rescueCarry && rescueTime >= cfg.starHelpCome;

    /// <summary>Fortschritt des Aufstehens am Todesort, 0 bis 1.</summary>
    float RiseShare => Sat((rescueTime - cfg.starHelpCome) / cfg.starHelpRise);

    // Die Beatmung beginnt am Todesort schon beim Aufstehen, beim Transport gleich nach dem Anheben. Nach der Landung
    // folgen dann noch ein paar Atemzüge von Angesicht zu Angesicht.
    float BreathFrom =>
        rescueCarry ? RescueCome + .6f * RescueLift : cfg.starHelpCome + .3f * cfg.starHelpRise;
    float BreathTo =>
        rescueCarry
            ? RescueArrival + BreathHold * cfg.starBreathTime
            : cfg.starHelpCome + cfg.starHelpRise + cfg.starBreathTime;

    /// <summary>Anteil der schon erhaltenen Beatmung, 0 bis 1.</summary>
    float BreathShare => Sat((rescueTime - BreathFrom) / Max(.01f, BreathTo - BreathFrom));

    /// <summary>Der Helfer beatmet die Figur gerade.</summary>
    bool Breathing =>
        state == StateRescue && rescueTime >= BreathFrom && rescueTime < BreathTo;

    /// <summary>Atemzug: 0 = der Helfer holt Luft, 1 = er bläst CO2 zur Figur.</summary>
    float BreathPulse =>
        Breathing ? Curve(Sat(1.5f * Sin((rescueTime - BreathFrom) / BreathCycle * 6.2831853f - .9f))) : 0;

    /// <summary>Der getragene Kanister hilft. Er wird dabei verbraucht, ein platzierter bleibt stehen.</summary>
    void BeginRevival()
    {
        rescueHere = true;
        starOwned = false;
        rescueCarry = !CanReviveHere(out rescueFloor);
        if (rescueCarry)
            SafeSpot(out rescueSpot, out rescueLedge);
        else
        {
            rescueSpot = new Vector3(x, rescueFloor, z);
            rescueLedge = peak;
        }
        rescueYaw = rescueCarry ? dir : FreeFacing();
        StartRescue();
        StarSay("star.help", 2.6f);
    }

    /// <summary>Gemeinsamer Anfang beider Wege: Die Figur gibt die Kontrolle ab.</summary>
    void StartRescue()
    {
        state = StateRescue;
        rescueTime = deathTimer = 0;
        life = 0;
        u = v = w = walkRate = 0;
        moveX = moveZ = 0;
        shoot = tap = aim = jump = use = sneak = fast = false;
        delay = attack = 0;
        snowballFlying = false;
        grapple = 0;
        dialog = 0;
        rescueFrom = new Vector3(x, y, z);
        rescueFlight = Mathf.Clamp(
            (rescueSpot - rescueFrom).magnitude / Max(5, cfg.starFlight),
            1.8f,
            7
        );
        // Wer in der Luft gestorben ist, schwebt bis zum Anheben, statt dort zu knien
        if (rescueCarry && y > rescueFloor + .5f)
            grounded = false;
        rescueStart = HelperAt;
        helperWave = 0;
        bubbleDebt = 0;
        carrySpeed = Vector3.zero;
        Sound("fail", .4f);
        Sound("starFly", .6f);
    }

    /// <summary>Kann die Figur dort aufstehen, wo sie gestorben ist? floor ist der Boden darunter.</summary>
    bool CanReviveHere(out float floor)
    {
        floor = FloorBelow(x, y, z);
        return grapple <= 0 && y - floor <= cfg.starFall && Standable(x, floor, z);
    }

    /// <summary>Höhe des Bodens unter einem Punkt, auch auf Kisten, Felsen und dem Wrack.</summary>
    float FloorBelow(float a, float b, float c)
    {
        float floor = H(a, c);
        foreach (Thing o in solids)
        {
            if (o.top > b + .1f || o.top <= floor || !Exists(o.id))
                continue;
            float ax = (a - o.x) * o.ca - (c - o.z) * o.sa,
                az = (a - o.x) * o.sa + (c - o.z) * o.ca;
            if (Abs(ax) < o.rx + .2f && Abs(az) < o.rz + .2f)
                floor = o.top;
        }
        return floor;
    }

    /// <summary>Fester Platz: nicht am Rand der Insel, nicht in tiefem Wasser oder der Schlucht, nicht in einem Hindernis.</summary>
    bool Standable(float a, float b, float c)
    {
        if (b < DeepestWater || Edge(a, c) > -2.4f)
            return false;
        Resolve(a, b, c, .25f, 1.7f, false);
        return Dist(solvedX - a, solvedZ - c) < .3f;
    }

    /// <summary>Nächster sicherer Platz, wenn die Figur am Todesort nicht stehen kann.</summary>
    void SafeSpot(out Vector3 spot, out int ledge)
    {
        ledge = peak;
        if (grapple > 0)
        {
            // Unterwegs am Seil: die nähere der beiden Stationen
            Thing back = Anchor(peak),
                ahead = Anchor(markIndex);
            if (D(ahead.x, ahead.z) < D(back.x, back.z))
            {
                ledge = markIndex;
                back = ahead;
            }
            spot = new Vector3(back.x, H(back.x, back.z), back.z);
            return;
        }
        // Rundum suchen, aber auf derselben Seite der Schlucht
        bool plateau = DX(x, z) > 77;
        for (float far = 1; far <= 24; far += 1)
            for (int i = 0; i < 16; i++)
            {
                float a = x + far * Sin(i * .3926991f),
                    c = z + far * Cos(i * .3926991f),
                    ground = H(a, c);
                bool gorge = DX(a, c) > 66 && DX(a, c) < 88;
                if (peak > 0 || gorge || DX(a, c) > 77 != plateau || ground < -1.1f)
                    continue;
                if (!Standable(a, ground, c))
                    continue;
                spot = new Vector3(a, ground, c);
                return;
            }
        // Auf den Plattformen und als letzter Ausweg: wo die Figur zuletzt sicher stand
        spot = new Vector3(safeX, H(safeX, safeZ), safeZ);
    }

    /// <summary>Blickrichtung, in der vor der Figur Platz für den Helfer ist.</summary>
    float FreeFacing()
    {
        float room = cfg.starBreathGap + cfg.starHelpSize * .3f;
        foreach (float angle in new[] { 0f, .6f, -.6f, 1.2f, -1.2f, 1.8f, -1.8f, 2.5f, -2.5f, 3.14f })
        {
            float turn = dir + angle,
                a = x + Sin(turn) * room,
                c = z + Cos(turn) * room;
            if (H(a, c) > rescueFloor + .6f)
                continue;
            if (Segment(x, rescueFloor + .9f, z, a - x, 0, c - z, .25f, false) > .98f)
                return turn;
        }
        return dir;
    }

    /// <summary>Der Helfer trägt die Figur gerade zum Respawnpunkt.</summary>
    bool RescueFlies => rescueCarry && rescueTime >= RescueCome && rescueTime < RescueArrival;

    /// <summary>Was in beiden Abläufen in jedem Schritt weiterläuft.</summary>
    void TickRescueWorld(float dt)
    {
        feedbackTimer = Max(0, feedbackTimer - dt);
        shake = Max(0, shake - dt * .72f);
        ouch = Max(0, ouch - dt);
        kick = Max(0, kick - dt);
        zoom = Lerp(zoom, 0, Ease(9, dt));
        tilt = Lerp(tilt, 0, Ease(7, dt));
        crouch = Lerp(crouch, 0, Ease(6, dt));
        conversation = Lerp(conversation, 0, Ease(6, dt));
        sprintBlend = Lerp(sprintBlend, 0, Ease(12, dt));
        threatLevel = Lerp(threatLevel, 0, Ease(3, dt));
        if (rescueHere && starPlaced)
            TickPlacedStar(dt);
        // Solange die Figur am Boden ist, leben die Tiere weiter und weichen vor dem Helfer zurück
        if (RescueFlies)
            return;
        invul = Max(invul, 3);
        Wildlife(dt);
    }

    /// <summary>
    /// Verscheucht ein Tier, solange der Helfer da ist oder der Schutz danach gilt. Setzt Ziel und Tempo der Flucht.
    /// </summary>
    bool Shoo(Animal e, float distance, ref float tx, ref float tz, ref float speed)
    {
        if (state != StateRescue && guardTime <= 0 || distance > cfg.starScare)
            return false;
        e.angry = false;
        e.wind = 0;
        e.alert = 0;
        float away = Max(.01f, distance);
        tx = e.x + (e.x - x) / away * 5;
        tz = e.z + (e.z - z) / away * 5;
        speed = ChaseSpeed(e, SpeciesOf(e));
        return true;
    }

    /// <summary>Aufstehen am Todesort: Anflug, Hochziehen, Beatmung und Abschied.</summary>
    void TickRevival(float dt, float before)
    {
        bool Reached(float moment) => before < moment && rescueTime >= moment;
        float come = cfg.starHelpCome,
            up = come + cfg.starHelpRise,
            size = HelperSize;
        // Wer in der Luft gestorben ist, fällt noch auf den Boden
        if (y > rescueSpot.y + .001f)
        {
            v -= cfg.gravity * dt;
            y += v * dt;
        }
        if (y <= rescueSpot.y)
        {
            y = rescueSpot.y;
            v = 0;
            grounded = true;
        }
        dir += Delta(rescueYaw - dir) * Ease(3, dt);
        var front = new Vector3(Sin(dir), 0, Cos(dir));
        var stand = new Vector3(x, y, z);

        if (rescueTime < come)
        {
            // Erschrockener Satz nach oben, dann in einem Bogen um die Figur herum nach vorne
            float t = Curve(Sat((rescueTime / come - .18f) / .82f)),
                start = Atan2(rescueStart.x - x, rescueStart.z - z),
                angle = start + Delta(dir - start) * t,
                far = Lerp(
                    Dist(rescueStart.x - x, rescueStart.z - z),
                    RiseGap(size, 0),
                    t
                );
            far += .7f * Sin(t * 3.1415927f);
            float high =
                Lerp(rescueStart.y - rescueFrom.y, RiseHeight(0), t)
                + .55f * Sin(Sat(rescueTime / come * 1.6f) * 3.1415927f);
            petAt = stand + new Vector3(Sin(angle) * far, high, Cos(angle) * far);
        }
        else
        {
            if (Reached(come))
            {
                Refresh();
                Sound("starLift", .55f);
                Burst(petAt.x, petAt.y, petAt.z, "light", 10, .06f);
            }
            if (Reached(up))
                Sound("starHello", .4f);
            // Vom Hochziehen vor das Gesicht, zum Abschied einen Schritt zurück
            float rise = RiseShare,
                face = Curve(Sat((rescueTime - up) * 1.6f)),
                back = Curve(Sat((rescueTime - BreathTo) * 1.6f));
            float gap = Lerp(Lerp(RiseGap(size, rise), cfg.starBreathGap, face), 1.05f + size * .4f, back),
                high = Lerp(Lerp(RiseHeight(rise), BreathHeight(size), face), 1.25f, back);
            petAt = Vector3.Lerp(petAt, stand + front * gap + Vector3.up * high, Ease(14, dt));
        }
        // Ein Stück zur Kamera gewandt, damit Auge und Buchstabe zu sehen sind
        float look = Atan2(x - petAt.x, z - petAt.z) + (rescueTime > BreathTo ? .55f : .3f);
        petTurn += Delta(look - petTurn) * Ease(rescueTime < come ? 5 : 12, dt);
        helperWave = Lerp(helperWave, rescueTime > BreathTo ? 1 : 0, Ease(7, dt));
        TickBreathing(dt, before);
        if (Reached(BreathTo + .15f))
            Sound("starBye", .6f);
        WatchFrom(dir + 1.2f, dt * Sat(rescueTime));
        if (rescueTime > BreathTo + cfg.starHelpWave)
            EndRescue();
    }

    // Platz des Helfers beim Hochziehen: erst tief und nah, dann mit der Figur nach oben und etwas zurück
    float RiseGap(float size, float rise) => .5f + size * .22f + .14f * Sin(rise * 3.1415927f);

    float RiseHeight(float rise) => Lerp(.72f, 1.22f, Curve(rise));

    /// <summary>Höhe des Helfers beim Beatmen: Sein Mund ist auf Höhe des Mundes der Figur.</summary>
    static float BreathHeight(float size) => 1.6f + .05f * size;

    /// <summary>Werte wie nach jedem Respawn, ohne dass sich Ort oder Tiere ändern.</summary>
    void Refresh()
    {
        water = 100;
        heat = 0;
        burnLeft = 0;
        hit = latch = hand = foot = 0;
        fade = 0;
    }

    /// <summary>
    /// Beatmung mit CO2 wie an einem Atmungskanister: gleiche Blasen, gleiche Klänge. Das Leben steigt mit jedem
    /// Augenblick der Beatmung bis zum eingestellten Wert.
    /// </summary>
    void TickBreathing(float dt, float before)
    {
        if (rescueTime < BreathFrom)
            return;
        if (before < BreathFrom)
        {
            Sound("heal", .59f);
            StarSay("star.breathe", 2.8f);
        }
        life = Max(life, Max(1, maxLife * cfg.starLife * .01f * BreathShare));
        injury = Lerp(injury, Sat((95 - life) / 76), Ease(4, dt));
        if (rescueTime >= BreathTo)
        {
            if (before < BreathTo)
                Sound("well", .64f);
            return;
        }
        float cycle = (rescueTime - BreathFrom) / BreathCycle;
        if (Mathf.Floor(cycle - .2f) > Mathf.Floor((before - BreathFrom) / BreathCycle - .2f))
        {
            Sound("breath", .42f);
            Vector3 mouth = HelperMouth();
            SpawnBreath(mouth.x, mouth.y, mouth.z, HelperTurn, .3f);
        }
        bubbleDebt += dt * cfg.starBreathBubbles * (.35f + 1.3f * BreathPulse);
        while (bubbleDebt >= 1)
        {
            bubbleDebt -= 1;
            SpawnAirStream();
        }
    }

    /// <summary>Mund des Helfers in der Welt.</summary>
    Vector3 HelperMouth()
    {
        float size = HelperSize;
        return HelperAt
            + new Vector3(Sin(HelperTurn), 0, Cos(HelperTurn)) * (.17f * size)
            + Vector3.up * (-.05f * size);
    }

    /// <summary>Mund der Figur in der Welt, auch gebückt.</summary>
    Vector3 PlayerMouth()
    {
        Vector3 mouth = torsoMatrix.MultiplyPoint3x4(new Vector3(0, .8f, .2f));
        return Dist(mouth.x - x, mouth.z - z) < 1.2f && Abs(mouth.y - y - 1) < 1.2f
            ? mouth
            : new Vector3(x + .2f * Sin(dir), y + 1.62f, z + .2f * Cos(dir));
    }

    /// <summary>Eine Luftblase, die vom Mund des Helfers zum Gesicht der Figur zieht.</summary>
    void SpawnAirStream()
    {
        Vector3 from = HelperMouth(),
            way = PlayerMouth() - from;
        float seconds = Rand(.42f, .62f);
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        f.id = "airBubble";
        f.x = from.x + Rand(-.05f, .05f);
        f.y = from.y + Rand(-.04f, .04f);
        f.z = from.z + Rand(-.05f, .05f);
        f.ttl = seconds + Rand(.1f, .45f); // was ankommt, verteilt sich noch um den Kopf
        f.u = carrySpeed.x + way.x / seconds * .85f + Rand(-.09f, .09f);
        f.v = carrySpeed.y + way.y / seconds * .85f + Rand(0, .16f);
        f.w = carrySpeed.z + way.z / seconds * .85f + Rand(-.09f, .09f);
        f.size = Rand(.03f, .062f);
    }

    /// <summary>Die Kamera schaut von der Seite zu.</summary>
    void WatchFrom(float heading, float dt)
    {
        yaw += Delta(heading - yaw) * Ease(2.2f, dt);
        pitch = Lerp(pitch, .16f, Ease(2.2f, dt));
    }

    // Aufstehen über den Anteil von 0 bis 1: Kopf heben, aufrecht knien, Fuß aufstellen, hochdrücken
    static readonly float[] riseHipTrack =
    {
        0,
        .34f,
        .3f,
        .43f,
        .42f,
        .43f,
        .56f,
        .5f,
        .86f,
        .84f,
        1,
        .876f,
    };
    static readonly float[] riseLeanTrack =
    {
        0,
        1.02f,
        .3f,
        .3f,
        .44f,
        .26f,
        .62f,
        .46f,
        .86f,
        .2f,
        1,
        .05f,
    };
    static readonly float[] riseNodTrack = { 0, .5f, .26f, -.1f, .6f, .15f, 1, 0 };
    static readonly float[] riseHandsTrack = { .06f, 0, .24f, 1, .9f, 1, 1, 0 };

    /// <summary>Aufstehen an den Händen des Helfers.</summary>
    void PoseRise()
    {
        float t = RiseShare,
            weight = 1 - Curve(Sat((t - .86f) / .14f));
        if (weight <= 0)
            return;
        hipHeight.Aim(Track(riseHipTrack, t), weight);
        hipFront.Aim(.05f * Sin(t * 3.1415927f), weight);
        hipSide.Aim(-.04f * Sin(Sat((t - .35f) * 1.8f) * 3.1415927f), weight);
        torsoLean.Aim(Track(riseLeanTrack, t), weight);
        torsoRoll.Aim(.1f * (1 - t) + .05f * Sin(t * 9), weight);
        torsoTwist.Aim(.1f * (1 - t), weight);
        headNod.Aim(Track(riseNodTrack, t), weight);
        headTurn.Aim(0, weight);
        headTilt.Aim(.18f * (1 - Sat(t * 3)), weight);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.Aim(-1.15f, weight);
            arm.elbow.Aim(-.12f, weight);
            arm.spread.Aim(.12f, weight);
            // Der Helfer schaut die Figur an, seine linke Hand gehört also zu ihrer rechten
            ReachFor(s, HelperHand(-s), Track(riseHandsTrack, t));
        }
    }

    /// <summary>Beatmung: Bei jedem Zug hebt sich die Brust, Kopf und Arme öffnen sich.</summary>
    void PoseBreathing()
    {
        if (!Breathing)
            return;
        float still = rescueCarry ? 1 : Sat(RiseShare * 5 - 4),
            fill = BreathPulse * still;
        torsoLean.goal += still * (.05f - .17f * fill);
        headNod.goal += still * (.02f - .16f * fill);
        hipHeight.goal += .014f * fill;
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(.22f, fill * .8f);
            arm.elbow.Aim(-.5f, fill * .8f);
            arm.spread.Aim(.34f, fill * .8f);
        }
    }

    /// <summary>
    /// Wie weit ein Fuß noch kniend hinter der Figur steht, 1 bis 0. Beim Aufstehen kommt zuerst der rechte nach vorne.
    /// </summary>
    float Kneel(Foot foot)
    {
        if (Fallen)
            return Curve(Sat((deathTimer - .3f) * 2));
        return Rising ? 1 - Curve(Sat((RiseShare - (foot.side == 1 ? .34f : .68f)) * 7)) : 0;
    }

    /// <summary>So weit steht der rechte Fuß beim Hochdrücken vor der Figur.</summary>
    float RiseStep(Foot foot) =>
        Rising && foot.side == 1 ? .2f * (1 - Kneel(foot)) * (1 - Curve(Sat((RiseShare - .8f) * 5))) : 0;
}
