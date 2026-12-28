using UnityEngine;

// Respawnkanister: ein kleiner Helfer in Form eines R mit zwei Propellern (im Code "Star", früher ein Seestern).
// Besiegte Feinde lassen ihn mit einstellbarer Wahrscheinlichkeit fallen. Er schwebt der Figur hinterher und hilft ihr
// nach dem Tod an Ort und Stelle auf (Player/Fernlicht.Revival.cs). Mit einer Taste platziert, wird er zum
// Respawnpunkt und holt die Figur dorthin zurück, sobald sie keinen mehr bei sich trägt. Jeder hilft genau einmal.
// Gezeichnet wird er in Rendering/Fernlicht.StarRendering.cs.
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
    float petShrink; // nach dem Aufheben: 1 = noch so groß wie am Platz, 0 = Tragegröße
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
    Vector3 rescueStart; // von hier fliegt der Helfer los
    float starLeave; // Restzeit des Abflugs nach der Rettung
    Vector3 leaveFrom; // Ort, Blickrichtung und Größe beim Abflug
    float leaveTurn;
    float leaveSize;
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
        || state == StateRescue && rescueTime < RescueComing && (grounded || !rescueCarry);

    /// <summary>Höhe der Sternmitte über dem Boden im platzierten Zustand.</summary>
    float StarHover => cfg.starPlacedSize * .5f + cfg.starHover;

    /// <summary>
    /// Wahrscheinlichkeit in Prozent, dass dieses Tier jetzt einen Seestern verliert. Der eigene Wert der Tierart geht
    /// vor, sonst gilt die Seite Respawn Item. Nachttiere zählen immer als Gegner der Nacht.
    /// </summary>
    float StarChance(AnimalTuning tuning, bool atNight)
    {
        float own = atNight ? tuning.dropNight : tuning.dropDay;
        if (own >= 0)
            return own;
        if (tuning.id == "fish")
            return 0; // geangelt, kein besiegter Feind: nur mit eigenem Wert
        return atNight ? cfg.starChanceNight : cfg.starChance;
    }

    /// <summary>Ein Tier wurde besiegt. Vielleicht lässt es einen Seestern fallen.</summary>
    void MaybeDropStar(Animal e, float b) =>
        MaybeDropStar(AnimalConfig(e), e.night != null || NightLevel() >= .5f, e.x, b, e.z);

    void MaybeDropStar(AnimalTuning tuning, bool atNight, float a, float b, float c)
    {
        if (!starOwned && !starDropped && Rand(0, 100) < StarChance(tuning, atNight))
            DropStar(a, b, c);
    }

    void DropStar(float a, float b, float c)
    {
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
        Sound("starPlace", .65f);
        StarSay("star.placed", 3);
    }

    /// <summary>Bietet an, den platzierten Kanister wieder mitzunehmen. Mehr als einen kann die Figur nicht tragen.</summary>
    void OfferStar()
    {
        if (!starPlaced || starOwned || starGrow < 1 || state != StatePlaying)
            return;
        float away = D(starAt.x, starAt.z);
        if (away > cfg.starTake || Abs(starAt.y - y - 1) > 2.4f)
            return;
        if (action != ActionNone && (action != ActionStation || D(promptX, promptZ) < away))
            return;
        action = ActionTakeStar;
        promptX = starAt.x;
        promptY = starAt.y + cfg.starPlacedSize * .85f;
        promptZ = starAt.z;
    }

    /// <summary>Mit E aufgehoben: Er schrumpft und fliegt zurück an den Rucksack.</summary>
    void LiftStar()
    {
        dir = Atan2(starAt.x - x, starAt.z - z);
        starPlaced = false;
        starOwned = true;
        petAt = starAt;
        petSpeed = Vector3.up * 2;
        petTurn = starTurn;
        petShrink = 1;
        Sound("starGet", .6f);
        Burst(starAt.x, starAt.y, starAt.z, "light", 16, .08f);
        StarSay("star.back", 2.4f);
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
    bool StarKept => starOwned || starPlaced && (state != StateRescue || rescueHere);

    /// <summary>Teil des Spielstands, nur von SaveSession am Terminal aufgerufen.</summary>
    void SaveStar() => PlayerPrefs.SetInt("fernlicht.respawnStar", StarKept ? 1 : 0);

    /// <summary>Setzt den Seestern mit der Welt zurück. Bei einem neuen Spiel gibt es keinen.</summary>
    void ResetStar(bool newGame)
    {
        guardTime = petShrink = 0;
        starOwned = !newGame && PlayerPrefs.GetInt("fernlicht.respawnStar", 0) == 1;
        starDropped = starPlaced = false;
        starLeave = 0;
        petAt = PetPlace();
        petSpeed = Vector3.zero;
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
            if (dropTime > .9f && (way.magnitude < 1.1f || MagnetCollects(petAt)))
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
        petShrink = Max(0, petShrink - dt / .7f);
        if (starPlaced)
            TickPlacedStar(dt);
        starLeave = Max(0, starLeave - dt);
        guardTime = Max(0, guardTime - dt);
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
        // Er schaut zur Kamera, sonst wäre das R spiegelverkehrt
        float face = dir + Delta(yaw + 3.1415927f - dir) * cfg.starFaceCamera;
        petTurn += Delta(face - petTurn) * Ease(9, dt);
    }

    /// <summary>Wachsen am Platz, Drehen als Windrad, Ausrichten und Winken.</summary>
    void TickPlacedStar(float dt)
    {
        starGrow = Min(1, starGrow + dt / 1.1f);
        float away = Dist(x - starAt.x, z - starAt.z) + Abs(y + 1 - starAt.y) * .5f;
        bool near = starGrow >= 1 && away < cfg.starSense,
            facing = starGrow >= 1 && away < cfg.starFaceRadius,
            waving = near && away < cfg.starWaveRadius;
        if (away < cfg.starSense) // auch schon beim Wachsen, sonst kippt er neben der Figur zur Seite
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
        rescueHere = false;
        rescueCarry = true;
        rescueSpot = starSpot;
        rescueYaw = starYaw;
        rescueLedge = starPeak;
        rescueFloor = FloorBelow(x, y, z);
        StartRescue();
        // Von weit her käme er zu spät, er taucht deshalb in Sichtweite aus seiner Richtung auf
        Vector3 come = starAt - rescueFrom;
        if (come.magnitude > 34)
            rescueStart = rescueFrom + come.normalized * 34 + Vector3.up * 13;
        starGrow = 1;
    }

    /// <summary>Ein Schritt der Rettung, am Todesort oder mit Transport.</summary>
    void TickRescue(float dt)
    {
        float before = rescueTime;
        rescueTime += dt;
        clock += dt;
        deathTimer = Min(2.2f, rescueTime);
        camY = Lerp(camY, y, Ease(22, dt));
        TickRescueWorld(dt);
        if (rescueCarry)
            TickTransport(dt, before);
        else
            TickRevival(dt, before);
    }

    /// <summary>Anflug, Anheben, Transport, Absetzen, Beatmung, Umarmung und Winken.</summary>
    void TickTransport(float dt, float before)
    {
        bool Reached(float moment) => before < moment && rescueTime >= moment;
        float lift = RescueCome,
            carry = lift + RescueLift,
            lower = carry + rescueFlight,
            stand = RescueArrival,
            hug = BreathTo,
            wave = hug + RescueHug,
            size = HelperSize;
        if (!rescueHere)
            starRoll -= Delta(starRoll) * Ease(6, dt);

        if (rescueTime < lift)
        {
            float t = Curve(rescueTime / lift);
            Vector3 over = rescueFrom + Vector3.up * (2.3f + size * .5f);
            Vector3 mid = Vector3.Lerp(rescueStart, over, t);
            HelperAt = mid + Vector3.up * (Sin(t * 3.1415927f) * 2.5f);
            // Über der Figur angekommen, wendet er sich der Kamera zu, damit das R lesbar ist
            float heading = Atan2(x - rescueStart.x, z - rescueStart.z);
            heading += Delta(yaw + 3.1415927f - heading) * Curve(Sat(t * 2 - 1));
            HelperTurn += Delta(heading - HelperTurn) * Ease(6, dt);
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
            var last = new Vector3(x, y, z);
            x = Lerp(rescueFrom.x, rescueSpot.x, k);
            z = Lerp(rescueFrom.z, rescueSpot.z, k);
            float line = Lerp(rescueFrom.y, rescueSpot.y, k) + RescueHeight * up * (1 - down);
            // Über Hügel und Bäume hinweg, an beiden Enden nah am Boden
            float over = Sat(Min(k, 1 - k) * 5) * Sat((rescueSpot - rescueFrom).magnitude * .05f);
            float high = Max(line, H(x, z) + RescueHeight) + 10 * Curve(over);
            y = k <= 0 || k >= 1 ? line : Lerp(y, high, Ease(6, dt));
            if (k > .97f)
                y = Lerp(y, line, (k - .97f) / .03f);
            float heading = Atan2(rescueSpot.x - rescueFrom.x, rescueSpot.z - rescueFrom.z);
            if (k > 0 && k < 1 && D(rescueSpot.x, rescueSpot.z) > 3)
            {
                dir += Delta(heading - dir) * Ease(3, dt);
                yaw += Delta(heading - yaw) * Ease(1.6f, dt);
            }
            carrySpeed = (new Vector3(x, y, z) - last) / dt;
            biome = Zone(x, z);
            HelperAt = new Vector3(x, y + 2.3f + size * .5f, z);
            // Unterwegs schaut er zur Kamera, damit das R lesbar bleibt
            HelperTurn += Delta(yaw + 3.1415927f - HelperTurn) * Ease(4, dt);
            LiftSparks(1 - down);
            TickBreathing(dt, before);
        }
        else
        {
            if (Reached(stand))
            {
                carrySpeed = Vector3.zero;
                y = rescueSpot.y;
                grounded = true;
                landing.speed -= .8f;
                Sound("step", .5f);
            }
            TickBreathing(dt, before);
            if (Reached(hug + .45f))
                Sound("starHug", .6f);
            if (Reached(wave))
                Sound("starBye", .6f);
            // Vor das Gesicht zum Beatmen, zur Brust für die Umarmung, für das Winken einen guten Schritt zurück
            float close = Curve(Sat((rescueTime - stand) * 1.6f)),
                hold = Curve(Sat((rescueTime - hug) * 2)),
                back = Curve(Sat((rescueTime - wave) * 1.8f));
            float gap = Lerp(
                Lerp(cfg.starBreathGap + size * .1f, .33f + size * .1f, hold),
                1.25f + size * .4f,
                back
            );
            float high = Lerp(BreathHeight(size), 1.06f, hold);
            var front = new Vector3(x + Sin(dir) * gap, y + high, z + Cos(dir) * gap);
            var above = new Vector3(x, y + 2.3f + size * .5f, z);
            HelperAt = Vector3.Lerp(above, front, close);
            HelperAt += new Vector3(Sin(dir), 0, Cos(dir)) * (Sin(close * 3.1415927f) * .8f);
            HelperTurn += Delta(dir + 3.1415927f - HelperTurn) * Ease(9, dt);
            helperWave = Lerp(helperWave, back, Ease(8, dt));
            WatchFrom(dir + 1.15f, dt);
            if (rescueTime > wave + RescueWave)
                EndRescue();
        }
    }

    /// <summary>Am Respawnpunkt angekommen: Werte wie nach jedem Respawn, die Kamera bleibt.</summary>
    void Arrive()
    {
        peak = rescueLedge;
        if (rescueHere) // nur ein kurzes Stück getragen, die Tiere bleiben, wo sie sind
            Refresh();
        else
        {
            float height = y,
                look = yaw,
                tip = pitch;
            safeX = rescueSpot.x;
            safeZ = rescueSpot.z;
            safeYaw = rescueYaw;
            float air = life; // die Beatmung läuft schon
            Spawn();
            life = air;
            y = camY = height;
            yaw = look;
            pitch = tip;
            fade = 0;
        }
        grounded = false;
    }

    /// <summary>Die Figur gehört wieder dem Spieler, der Helfer fliegt für immer davon.</summary>
    void EndRescue()
    {
        state = StatePlaying;
        if (!rescueHere)
            starPlaced = false;
        starLeave = LeaveSeconds;
        leaveFrom = HelperAt;
        leaveTurn = HelperTurn;
        leaveSize = HelperSize;
        invul = Max(cfg.starShield, cfg.grace);
        guardTime = cfg.starShield;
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
        if (Feedback(Txt(key, usingPad ? "R3" : respawnKey.ToString()), seconds, false, true))
            speaker = SpeakerStar;
    }
}
