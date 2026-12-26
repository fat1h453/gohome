using UnityEngine;

// Respawnkanister: ein kleiner Seestern mit zwei Propellern. Besiegte Feinde lassen ihn mit einstellbarer
// Wahrscheinlichkeit fallen. Er schwebt der Figur hinterher, wird mit einer Taste als Respawnpunkt platziert und holt
// die Figur nach dem Tod genau einmal dorthin zurück. Gezeichnet wird er in Rendering/Fernlicht.StarRendering.cs.
public sealed partial class Fernlicht
{
    bool starOwned; // eingesammelt, schwebt neben dem Rucksack
    bool starDropped; // von einem Feind fallen gelassen, noch nicht eingesammelt
    bool starPlaced; // steht als Respawnpunkt in der Welt
    KeyCode respawnKey = KeyCode.R; // Taste zum Platzieren
    bool waitingForRespawnKey; // ein Menü wartet auf eine neue Taste

    Vector3 petAt; // Ort des kleinen Seesterns, auch auf dem Weg zur Figur
    Vector3 petSpeed;
    float petTurn; // Blickrichtung des kleinen Seesterns
    float dropTime; // Sekunden seit dem Fallenlassen

    Vector3 starAt; // Ort des platzierten Seesterns
    Vector3 starFrom; // von hier schwebt er beim Platzieren los
    Vector3 starSpot; // hier steht die Figur nach dem Respawn
    float starYaw; // Blickrichtung der Figur beim Platzieren
    int starPeak; // Greifhaken-Station des Respawnpunkts
    float starGrow; // 0 = klein, 1 = ausgewachsen am Platz
    float starTurn; // Blickrichtung des platzierten Seesterns
    float starRoll; // Drehung als Windrad
    float starRollSpeed;
    float starWave; // Winken 0 bis 1
    bool starGreeted; // hat bei diesem Besuch schon gegrüßt

    float rescueTime; // Ablaufzeit der Rettung
    float rescueFlight; // Dauer des Flugs zum Respawnpunkt
    Vector3 rescueFrom; // hier ist die Figur gestorben
    float starLeave; // Restzeit des Abflugs nach der Rettung
    const float RescueCome = 2.5f, // Anflug, die Figur sinkt zusammen
        RescueLift = 1.7f, // Anheben
        RescueLower = 1.4f, // Absetzen
        RescueHug = 2.3f, // Umarmung
        RescueWave = 2.1f, // Winken
        RescueHeight = 1.5f, // so hoch schwebt die Figur
        LeaveSeconds = 4.5f;

    /// <summary>Zeitpunkt, zu dem die Figur am Respawnpunkt steht.</summary>
    float RescueArrival => RescueCome + RescueLift + rescueFlight + RescueLower;

    /// <summary>Die Figur liegt am Boden: sterbend, tot oder kurz vor der Rettung.</summary>
    bool Fallen =>
        state == StateDying
        || state == StateDead
        || state == StateRescue && rescueTime < RescueCome;

    /// <summary>Höhe der Sternmitte über dem Boden im platzierten Zustand.</summary>
    float StarHover => cfg.starPlacedSize * .5f + cfg.starHover;

    /// <summary>Ein Feind wurde von der Spielfigur besiegt. Vielleicht lässt er einen Seestern fallen.</summary>
    void MaybeDropStar(float a, float b, float c)
    {
        if (starOwned || starDropped || Rand(0, 100) >= cfg.starChance)
            return;
        starDropped = true;
        dropTime = 0;
        petAt = new Vector3(a, b + .4f, c);
        petSpeed = Vector3.up * 2.4f;
        petTurn = dir + 3.1415927f;
        Burst(a, b + .4f, c, "light", 14, .1f);
        Sound("reward", .4f);
    }

    /// <summary>Gibt der Figur den Seestern. Mehr als einen kann sie nicht tragen.</summary>
    void TakeStar()
    {
        starDropped = false;
        starOwned = true;
        SaveStar();
        Sound("starGet", .6f);
        Burst(petAt.x, petAt.y, petAt.z, "light", 16, .08f);
        StarSay("star.got", 4.2f);
    }

    /// <summary>Taste zum Platzieren gedrückt.</summary>
    void PlaceStar()
    {
        if (state != StatePlaying)
            return;
        if (!starOwned)
        {
            StarSay("star.none", 2.2f);
            return;
        }
        if (!grounded || grapple > 0 || dialog > 0)
        {
            StarSay("star.where", 2.2f);
            return;
        }
        if (starPlaced) // der vorherige verschwindet
            Burst(starAt.x, starAt.y, starAt.z, "light", 22, .12f);
        starOwned = false;
        starPlaced = true;
        starLeave = 0;
        starSpot = new Vector3(x, y, z);
        starYaw = dir;
        starPeak = peak;
        starFrom = petAt;
        starAt = StarPlace();
        starTurn = dir + 3.1415927f;
        starGrow = 0;
        starRoll = starRollSpeed = starWave = 0;
        starGreeted = true;
        SaveStar();
        Sound("starPlace", .65f);
        StarSay("star.placed", 3);
    }

    /// <summary>Schwebeplatz neben der Figur: schräg vor ihr, damit sie ihn nicht verdeckt, notfalls woanders, zuletzt über ihr.</summary>
    Vector3 StarPlace()
    {
        float gap = .75f + cfg.starPlacedSize * .5f;
        foreach (float angle in new[] { .75f, -.75f, 1.4f, -1.4f, 0f, 2.2f, -2.2f, 3.14f })
        {
            float a = x + Sin(dir + angle) * gap,
                c = z + Cos(dir + angle) * gap,
                ground = H(a, c);
            // Auf einer Plattform zählt deren Höhe, das Gelände darunter liegt viel tiefer
            if (peak > 0 && ground < y - 1.5f)
                ground = y;
            if (Abs(ground - y) > .7f)
                continue;
            if (Segment(x, y + .9f, z, a - x, 0, c - z, cfg.starPlacedSize * .4f, false) < .98f)
                continue;
            return new Vector3(a, ground + StarHover, c);
        }
        return new Vector3(x, y + 2.1f + cfg.starPlacedSize * .5f, z);
    }

    /// <summary>
    /// Ein getragener oder platzierter Seestern bleibt beim nächsten Start erhalten. Weil dann eine neue Welt
    /// entsteht, liegt er danach wieder am Rucksack.
    /// </summary>
    void SaveStar()
    {
        bool keep = starOwned || starPlaced && state != StateRescue;
        PlayerPrefs.SetInt("fernlicht.respawnStar", keep ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Setzt den Seestern mit der Welt zurück. Bei einem neuen Spiel gibt es keinen.</summary>
    void ResetStar(bool newGame)
    {
        starOwned = !newGame && PlayerPrefs.GetInt("fernlicht.respawnStar", 0) == 1;
        starDropped = starPlaced = false;
        starLeave = 0;
        petAt = PetPlace();
        petSpeed = Vector3.zero;
        if (newGame)
            PlayerPrefs.DeleteKey("fernlicht.respawnStar");
    }

    /// <summary>Platz des kleinen Seesterns: rechts neben der HP-Kugel, hinter der Figur.</summary>
    Vector3 PetPlace()
    {
        float right = cfg.starSide,
            back = cfg.starBack;
        return new Vector3(
            x + right * Cos(dir) - back * Sin(dir),
            y + cfg.starHeight - .45f * crouch + .05f * Sin(clock * 2.3f),
            z - right * Sin(dir) - back * Cos(dir)
        );
    }

    /// <summary>Bewegt den kleinen und den platzierten Seestern im laufenden Spiel.</summary>
    void TickStar(float dt)
    {
        if (starDropped)
        {
            dropTime += dt;
            Vector3 way = new Vector3(x, y + 1.2f, z) - petAt;
            if (dropTime > .9f && way.magnitude < 1.1f)
                TakeStar();
            else
            {
                // Erst schwebt er kurz auf der Stelle, dann kommt er von selbst zur Figur
                Vector3 goal =
                    dropTime < 1.4f
                        ? Vector3.zero
                        : way.normalized * Min(16, 3 + (dropTime - 1.4f) * 5);
                petSpeed = Vector3.Lerp(petSpeed, goal, Ease(4, dt));
                petAt += petSpeed * dt;
                petAt.y = Max(petAt.y, H(petAt.x, petAt.z) + .5f);
                petTurn += Delta(Atan2(way.x, way.z) - petTurn) * Ease(6, dt);
            }
        }
        else if (starOwned)
            FollowPlayer(dt);
        if (starPlaced)
            TickPlacedStar(dt);
        starLeave = Max(0, starLeave - dt);
    }

    /// <summary>Der kleine Seestern fliegt mit leichtem Nachlauf hinterher.</summary>
    void FollowPlayer(float dt)
    {
        Vector3 goal = PetPlace();
        if ((goal - petAt).magnitude > 9)
        {
            petAt = goal; // Zeitsprung oder Reise
            petSpeed = Vector3.zero;
        }
        petSpeed += ((goal - petAt) * 70 - petSpeed * 13) * dt;
        petAt += petSpeed * dt;
        petTurn += Delta(dir - petTurn) * Ease(5, dt);
    }

    /// <summary>Wachsen am Platz, Drehen als Windrad, Ausrichten und Winken.</summary>
    void TickPlacedStar(float dt)
    {
        starGrow = Min(1, starGrow + dt / 1.1f);
        float away = Dist(x - starAt.x, z - starAt.z) + Abs(y + 1 - starAt.y) * .5f;
        bool near = starGrow >= 1 && away < cfg.starSense,
            facing = near && away < cfg.starFaceRadius,
            waving = near && away < cfg.starWaveRadius;
        if (near)
        {
            // Bemerkt: Das Windrad läuft aus und bleibt aufrecht stehen
            starRollSpeed = Lerp(starRollSpeed, 0, Ease(3, dt));
            starRoll += starRollSpeed * dt;
            starRoll -= Delta(starRoll) * Ease(4, dt) * (1 - Sat(Abs(starRollSpeed) * .3f));
        }
        else
        {
            starRollSpeed = Lerp(starRollSpeed, cfg.starSpin * 6.2831853f, Ease(1.5f, dt));
            starRoll += starRollSpeed * dt;
        }
        starRoll = Mathf.Repeat(starRoll, 6.2831853f);
        if (facing)
            starTurn += Delta(Atan2(x - starAt.x, z - starAt.z) - starTurn) * Ease(5, dt);
        starWave = Lerp(starWave, waving ? 1 : 0, Ease(6, dt));
        if (waving && !starGreeted)
            Sound("starHello", .5f);
        starGreeted = waving || starGreeted && away < cfg.starWaveRadius + 3;
    }

    /// <summary>Der platzierte Seestern holt die sterbende Figur ab.</summary>
    void BeginRescue()
    {
        state = StateRescue;
        rescueTime = 0;
        deathTimer = 0;
        life = 0;
        u = v = w = 0;
        moveX = moveZ = 0;
        shoot = tap = aim = jump = use = false;
        snowballFlying = false;
        grapple = 0;
        dialog = 0;
        rescueFrom = new Vector3(x, y, z);
        float way = (starSpot - rescueFrom).magnitude;
        rescueFlight = Mathf.Clamp(way / Max(5, cfg.starFlight), 1.8f, 7);
        starFrom = starAt;
        // Von weit her käme er zu spät, er taucht deshalb in Sichtweite aus seiner Richtung auf
        Vector3 come = starAt - rescueFrom;
        if (come.magnitude > 34)
            starFrom = rescueFrom + come.normalized * 34 + Vector3.up * 13;
        starGrow = 1;
        starWave = 0;
        SaveStar();
        Sound("fail", .4f);
        Sound("starFly", .6f);
    }

    /// <summary>Anflug, Anheben, Transport, Absetzen, Umarmung und Winken.</summary>
    void TickRescue(float dt)
    {
        float before = rescueTime;
        rescueTime += dt;
        clock += dt;
        deathTimer = Min(2.2f, rescueTime);
        bool Reached(float moment) => before < moment && rescueTime >= moment;
        float lift = RescueCome,
            carry = lift + RescueLift,
            lower = carry + rescueFlight,
            stand = RescueArrival,
            wave = stand + RescueHug,
            size = cfg.starPlacedSize;
        starRoll -= Delta(starRoll) * Ease(6, dt);
        camY = Lerp(camY, y, Ease(22, dt));

        if (rescueTime < lift)
        {
            float t = Curve(rescueTime / lift);
            Vector3 over = rescueFrom + Vector3.up * (2.3f + size * .5f);
            Vector3 mid = Vector3.Lerp(starFrom, over, t);
            starAt = mid + Vector3.up * (Sin(t * 3.1415927f) * 2.5f);
            starTurn += Delta(Atan2(x - starFrom.x, z - starFrom.z) - starTurn) * Ease(6, dt);
        }
        else if (rescueTime < stand)
        {
            if (Reached(lift))
            {
                grounded = false;
                Sound("starLift", .65f);
            }
            if (Reached(carry))
                Sound("starFly", .55f);
            if (Reached(lower))
                Arrive();
            float up = Curve(Sat((rescueTime - lift) / RescueLift)),
                k = Curve(Sat((rescueTime - carry) / rescueFlight)),
                down = Curve(Sat((rescueTime - lower) / RescueLower));
            x = Lerp(rescueFrom.x, starSpot.x, k);
            z = Lerp(rescueFrom.z, starSpot.z, k);
            float line = Lerp(rescueFrom.y, starSpot.y, k) + RescueHeight * up * (1 - down);
            // Über Hügel und Bäume hinweg, an beiden Enden nah am Boden
            float over = Sat(Min(k, 1 - k) * 5) * Sat((starSpot - rescueFrom).magnitude * .05f);
            float high = Max(line, H(x, z) + RescueHeight) + 10 * Curve(over);
            y = k <= 0 || k >= 1 ? line : Lerp(y, high, Ease(6, dt));
            if (k > .97f)
                y = Lerp(y, line, (k - .97f) / .03f);
            float heading = Atan2(starSpot.x - rescueFrom.x, starSpot.z - rescueFrom.z);
            if (k > 0 && k < 1 && D(starSpot.x, starSpot.z) > 3)
            {
                dir += Delta(heading - dir) * Ease(3, dt);
                yaw += Delta(heading - yaw) * Ease(1.6f, dt);
            }
            biome = Zone(x, z);
            starAt = new Vector3(x, y + 2.3f + size * .5f, z);
            starTurn += Delta(dir - starTurn) * Ease(4, dt);
            LiftSparks(1 - down);
        }
        else
        {
            if (Reached(stand))
            {
                y = starSpot.y;
                grounded = true;
                landing.speed -= .8f;
                Sound("step", .5f);
            }
            if (Reached(stand + .45f))
                Sound("starHug", .6f);
            if (Reached(wave))
                Sound("starBye", .6f);
            // Nach vorne zur Brust, für das Winken einen guten Schritt zurück
            float t = rescueTime - stand,
                close = Curve(Sat(t * 1.6f)),
                back = Curve(Sat((t - RescueHug) * 1.8f));
            float gap = Lerp(.33f + size * .1f, 1.25f + size * .4f, back);
            var front = new Vector3(x + Sin(dir) * gap, y + 1.06f, z + Cos(dir) * gap);
            var above = new Vector3(x, y + 2.3f + size * .5f, z);
            starAt = Vector3.Lerp(above, front, close);
            starAt += new Vector3(Sin(dir), 0, Cos(dir)) * (Sin(close * 3.1415927f) * .8f);
            starTurn += Delta(dir + 3.1415927f - starTurn) * Ease(9, dt);
            starWave = Lerp(starWave, back, Ease(8, dt));
            // Die Kamera schaut von der Seite zu
            yaw += Delta(dir + 1.15f - yaw) * Ease(2.2f, dt);
            pitch = Lerp(pitch, .16f, Ease(2.2f, dt));
            if (rescueTime > wave + RescueWave)
                EndRescue();
        }
    }

    /// <summary>Am Respawnpunkt angekommen: Werte wie nach jedem Respawn, die Kamera bleibt.</summary>
    void Arrive()
    {
        float height = y,
            look = yaw,
            tip = pitch;
        safeX = starSpot.x;
        safeZ = starSpot.z;
        safeYaw = starYaw;
        peak = starPeak;
        Spawn();
        y = camY = height;
        yaw = look;
        pitch = tip;
        fade = 0;
        grounded = false;
    }

    /// <summary>Die Figur gehört wieder dem Spieler, der Seestern fliegt für immer davon.</summary>
    void EndRescue()
    {
        state = StatePlaying;
        starPlaced = false;
        starLeave = LeaveSeconds;
        starFrom = starAt;
        invul = 3;
        Save();
        SaveStar();
        StarSay("star.bye", 3);
    }

    /// <summary>Funken, die im Sog unter dem Seestern aufsteigen.</summary>
    void LiftSparks(float strength)
    {
        if (Rand(0, 1) > .35f * strength)
            return;
        float angle = Rand(0, 6.28f),
            radius = Rand(.3f, .8f);
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        f.id = "light";
        f.x = x + Sin(angle) * radius;
        f.y = y - .4f;
        f.z = z + Cos(angle) * radius;
        f.ttl = .8f;
        f.u = -Sin(angle) * radius;
        f.v = 5.5f;
        f.w = -Cos(angle) * radius;
        f.size = Rand(.02f, .045f);
    }

    /// <summary>Kurzer Satz als Sprechblase, {0} steht für die Taste zum Platzieren.</summary>
    void StarSay(string key, float seconds)
    {
        Feedback(Txt(key, usingPad ? "R3" : respawnKey.ToString()), seconds, false, true);
        speaker = SpeakerStar;
    }
}
