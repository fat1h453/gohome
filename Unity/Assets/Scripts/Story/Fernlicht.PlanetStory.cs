using UnityEngine;

// Car Planet: Aufsteigen, Umsehen, Schranke und Polizei, Waschstraße, Sprung, Türsteher und Aufzug. Springen kann das
// Motorrad erst nach dem Champagner auf der Party, siehe Story/Fernlicht.RichGirl.cs.
// Lage der Stadt wie in Fernlicht.City.cs, Darstellung in World/Fernlicht.Planet.cs, Regler in Debug/Fernlicht.PlanetTuning.cs.
public sealed partial class Fernlicht
{
    const string PaintKey="fernlicht.bikeFinishStage";
    int bikeFinishStage;
    float eyeRecovery=1;
    float EyeStage => !bikeWashed ? 0 : Smooth01(eyeRecovery) * CleanScale(
        dirtClean<0 ? bikeClean : dirtClean,0,cfg.washEyeTint,cfg.champEyeTint,1);
    Color BikeEyeTint => Color.Lerp(Color.gray,new Color(cfg.eyeRed,cfg.eyeGreen,cfg.eyeBlue),EyeStage);
    float BikeColour=>bikeWashed?Sat(cfg.washColour+cfg.prestigeStep*bikeFinishStage):0;
    const string WashedKey = "fernlicht.bikeWashed",
        BarrierKey = "fernlicht.barrierBroken",
        JumpsKey = "fernlicht.bikeJumps",
        BikeCleanKey = "fernlicht.bikeClean",
        GirlKey = "fernlicht.girlMet";
    const float GateLine = -3, // Schranke, relativ zum Stadttor
        BlockLine = 10, // ab hier hält die Polizeisperre
        DeckHigh = 12.5f; // darüber stieße man an den Kopf des Schachts
    static readonly Vector2 RopeSpot = new Vector2(22, 188),
        ShaftSpot = new Vector2(22, 193.5f);
    Rect DeckArea => LargeClub ? new Rect(-2, 196, 48, 40) : new Rect(12, 196, 20, 20);

    bool bikeWashed,
        barrierBroken,
        bikeJumps, // kann selbst springen, seit dem Champagner
        bikeBrakeAlt, // Hinterradbremse, sobald A springt (X oder Shift)
        onDeck,
        liftArmed = true;
    float bikeClean, // 0 = schmutzig, gewaschen und Champagner siehe cfg.washClean und cfg.champClean, 1 = makellos
        dirtClean = -1, // der gezeichnete Wert folgt weich, -1 = noch nicht gesetzt
        washClock, // Zeit in der Waschstraße
        showClock = -1, // Spiegelszene, -1 = keine
        jumpCool,
        barrierClock = -1, // seit dem Bruch
        barrierShake, // Wackeln nach zu langsamem Anprall
        liftClock = -1,
        bouncerClock, // Musterung
        ropeOpen,
        planetTalk,
        mountClock = 99,
        lookTurn,
        lookLift,
        lookIdle = 99,
        riderLean;
    int policeLine;
    Vector3 mountStart;

    /// <summary>Spielstand: Wäsche, Sauberkeit, Sprung und Schranke bleiben, geschrieben wird nur am Terminal.</summary>
    void SavePlanet()
    {
        PlayerPrefs.SetInt(FameKey, leftBehind ? 2 : champion ? 1 : 0);
        PlayerPrefs.SetInt(PaintKey,bikeWashed?bikeFinishStage:0);
        StorePrint(DirtyKey, dirtyPrint);
        StorePrint(CleanKey, cleanPrint);
        PlayerPrefs.SetInt(WashedKey, bikeWashed ? 1 : 0);
        PlayerPrefs.SetInt(BarrierKey, barrierBroken ? 1 : 0);
        PlayerPrefs.SetInt(JumpsKey, bikeJumps ? 1 : 0);
        PlayerPrefs.SetInt(GirlKey, girlMet ? 1 : 0);
        PlayerPrefs.SetFloat(BikeCleanKey, bikeClean);
    }

    void LoadPlanet(bool resume)
    {
        seedMask = plantedMask = 0;
        System.Array.Clear(plantAge, 0, plantAge.Length);
        backInYard = false;
        int fame = resume ? PlayerPrefs.GetInt(FameKey,0) : 0;
        leftBehind = fame == 2;
        champion = fame > 0;
        bikeWashed = resume && PlayerPrefs.GetInt(WashedKey) == 1;
        bikeFinishStage=bikeWashed?Mathf.Clamp(PlayerPrefs.GetInt(PaintKey,0),0,2):0;
        barrierBroken = resume && PlayerPrefs.GetInt(BarrierKey) == 1;
        ClearPrints();
        dirtyPrint = ReadPrint(DirtyKey);
        cleanPrint = ReadPrint(CleanKey);
        printAge = 99;
        // Ältere Stände kennen nur die Wäsche, mit ihr kam damals der Sprung: Er bleibt erhalten
        bikeJumps = resume && (PlayerPrefs.HasKey(JumpsKey) ? PlayerPrefs.GetInt(JumpsKey) == 1 : bikeWashed);
        girlMet = resume && PlayerPrefs.GetInt(GirlKey) == 1;
        bikeClean = !resume ? 0 : PlayerPrefs.HasKey(BikeCleanKey) ? Sat(PlayerPrefs.GetFloat(BikeCleanKey)) : bikeWashed ? cfg.champClean : 0;
        dirtClean = -1;
        eyeRecovery = 1;
        bikePride = -1;
        CalmPlanet();
    }

    void CalmPlanet()
    {
        raceCeremony = departure = -1;
        raceState = Heat.Locked;
        raceWait = mudTimer = 0;
        ResetHurdle();
        fieldReady = fieldRacing = false;
        washClock = jumpCool = barrierShake = bouncerClock = ropeOpen = planetTalk = lookTurn = lookLift = 0;
        CalmRiders();
        CalmDrone();
        CalmAirport();
        CalmParty();
        showClock = liftClock = -1;
        barrierClock = barrierBroken ? 999 : -1; // längst abgesperrt
        onDeck = false;
        ResetClub();
        if (!bikeWashed) ClearPrints();
        liftArmed = true;
        mountClock = lookIdle = 99;
        appealIndex=-1;
        appealTime=-4;
        depotSeconds=0;
        millClock=0;
        deliveredBales=0;
        matchBall=matchVelocity=Vector2.zero;
        goalPause=playAge=kickCooldown=0;
        pursuitStarted=-1;
        gateBraking=false;
        orbitYaw=orbitPitch=brakeHold=0;
        chaseReach=1;
    }

    /// <summary>Hinterradbremse: A wie früher. Sobald das Motorrad springen kann, springt A und gebremst wird mit X.</summary>
    bool BikeSlides => bikeJumps ? bikeBrakeAlt : jumpHeld;

    /// <summary>Die Figur sitzt gerade fest: Spiegelszene oder Aufzugfahrt.</summary>
    bool BikeBusy => toastTime >= 0 || approachTime > 0 && !bikeWashed || showClock >= 0 || liftClock >= 0 || girlClock >= 0 || DroneHolds;

    float MountPart => Smooth01(Sat(mountClock / Max(.1f, cfg.mountTime)));

    float orbitYaw, orbitPitch, chaseReach=1, brakeHold;
    bool gateBraking;
    void LookFromBike(float dx,float dy)
    {
        if (cfg.bikeLookFree<.5f || BikeBusy || Abs(dx)+Abs(dy)<.0005f) return;
        float limit=Min(165,cfg.bikeLookYaw);
        lookIdle=0;
        orbitYaw=Mathf.Clamp(orbitYaw+Mathf.Clamp(dx*Mathf.Rad2Deg*cfg.bikeLookSpeed,-24,24),-limit,limit);
        orbitPitch=Mathf.Clamp(orbitPitch+Mathf.Clamp(dy*Mathf.Rad2Deg*cfg.bikeLookSpeed,-15,15),-cfg.bikeLookUp,cfg.bikeLookUp);
    }

    /// <summary>Läuft auf dem Motorrad in jedem Schritt.</summary>
    void TickRiding(float dt)
    {
        mountClock += dt;
        lookIdle += dt;
        wheelAngle = Mathf.Repeat(wheelAngle + bikeSpeed * dt / (.345f * cfg.vehicleScale) * Mathf.Rad2Deg, 360);
        if (BikeBusy || cfg.bikeLookFree<.5f) orbitYaw=orbitPitch=0;
        if (lookIdle > cfg.bikeLookWait && Abs(bikeSpeed)>.45f)
        {
            float k = Ease(cfg.bikeLookReturn, dt);
            orbitYaw *= 1-k;
            orbitPitch *= 1-k;
        }
        lookTurn = Lerp(lookTurn, orbitYaw, Ease(16, dt));
        lookLift = Lerp(lookLift, orbitPitch, Ease(16, dt));
        TickRideGaze(dt);
        if (bikeWashed) eyeRecovery=Min(1,eyeRecovery+dt/Max(.1f,cfg.washEyeTime));
        dirtClean = dirtClean < 0 ? bikeClean : Mathf.MoveTowards(dirtClean, bikeClean, dt * .35f);
        TickRiderPose(dt);
        jumpCool -= dt;
        barrierShake = Max(0, barrierShake - dt);
        if (barrierClock >= 0)
            barrierClock += dt;
        TickAlarm(dt);
    }

    void TickAlarm(float dt)
    {
        if (barrierClock < 0 || barrierClock > 900)
            return;
        Vector3 at = CarFloor + CitySpot(0, GateLine, 2);
        if (barrierClock < cfg.alarmTime && Whole(barrierClock * 1.6f) != Whole((barrierClock - dt) * 1.6f))
            SoundAt("alarm", cfg.alarmVolume, at.x, at.y, at.z);
        float since = barrierClock - cfg.policeArrive;
        if (since >= 0 && since < cfg.sirenTime && Whole(since / 1.4f) != Whole((since - dt) / 1.4f))
            SoundAt("siren", cfg.sirenVolume, at.x, at.y, at.z + 8);
    }

    bool PoliceThere => barrierBroken && barrierClock >= cfg.policeArrive;

    /// <summary>
    /// Die Schranke: Mit Tempo bricht sie, darunter prallt das Motorrad ab. Die Höhe zählt nicht, ein Sprung hilft nicht.
    /// before ist die Stelle vor diesem Schritt.
    /// </summary>
    void GateCheck(Vector3 before)
    {
        if (barrierBroken)
            return;
        float line = CityZ + GateLine * CityScale - .95f * cfg.vehicleScale; // das Vorderrad stößt zuerst an
        if (bikeAt.z < line || before.z > line + .5f)
            return;
        if (bikeSpeed >= cfg.gateSpeed)
        {
            barrierBroken = true;
            gateBraking=true;
            bikePushing=false;
            brakeHold=bikeGas=0;
            barrierClock = 0;
            Vector3 at = CarFloor + CitySpot(0, GateLine, 1);
            SoundAt("doorRip", 1, at.x, at.y, at.z);
            BikeSound("magnetClang", 1);
            BikeSmoke("ember", 24, .1f);
            shake = Max(shake, mild ? .08f : .35f);
            return;
        }
        float hit = Abs(bikeSpeed);
        bikeAt.z = line - .05f;
        if (hit > 1.5f)
        {
            bikeSpeed = -cfg.gateRecoil * Sat(hit / Max(1, cfg.gateSpeed));
            barrierShake = cfg.gateWobble;
            BikeSound("knock", cfg.gateThud);
            bikeDipSpeed -= 60;
            shake = Max(shake, mild ? 0 : .12f);
        }
        else
            bikeSpeed = Min(0, bikeSpeed); // Schieben und Anstoßen helfen nicht
    }

    /// <summary>Vor der Schranke rollt das Motorrad nicht von selbst weiter, so kann man neu Anlauf nehmen.</summary>
    bool GateHoldsCreep => !barrierBroken && bikeAt.z > CityZ - 40;

    /// <summary>Nach dem Champagner: A-Taste oder Leertaste springt. Die Controllertaste ist ein Regler.</summary>
    void BikeJump()
    {
        if (!jump)
            return;
        jump = false;
        // Kurz nach dem Verlassen des Bodens zählt der Tastendruck noch (später Absprung)
        bool late = bikeAir && !bikeLeapt && bikeAirTime <= cfg.jumpGrace;
        if (gateBraking || !bikeJumps || bikeAir && !late || jumpCool > 0 || BikeBusy)
            return;
        if (!bikeAir)
            BikeTakeOff(0);
        bikeLeapt = true;
        bikeRise = Sqrt(2 * BikeGravity * cfg.jumpGravity * cfg.bikeJumpHigh);
        bikePitchSpeed = cfg.jumpNose;
        bikeSagSpeed -= 2;
        jumpCool = cfg.jumpWait;
        BikeSound("jet", cfg.jumpVolume);
        BikeSmoke("coal", 6, .07f);
    }

    /// <summary>Waschstraße, Spiegelszene, Sperre, Türsteher und Aufzug. me: Lage in der Stadt.</summary>
    void TickPlanet(Vector2 me, float dt)
    {
        planetTalk -= dt;
        TickWash(me, dt);
        TickBouncer(me, dt);
        TickLift(me, dt);
        TickDrone(me, dt);
        TickClub(dt);
        if (PoliceThere && planetTalk <= 0 && me.y < BlockLine + 14 && !onDeck && cfg.policeTalk > 0)
        {
            planetTalk = cfg.policeTalk;
            Remark("police." + (1 + policeLine++ % 3), 3.5f);
        }
    }

    float WashBeat => Max(.1f,cfg.washBeat);
    float WashCheerAt => Max(cfg.washNotice+cfg.washOpen+.35f,cfg.mirrorTime);
    float WashAmazement => showClock<0 ? 0 : Smooth01(Sat((showClock-cfg.washNotice)/Max(.01f,cfg.washOpen))) *
        (1-Smooth01(Sat((showClock-WashCheerAt-.28f)/.5f)));
    float WashWiggle
    {
        get
        {
            float t=showClock-WashCheerAt;
            if(t<0 || t>=Whole(cfg.joyHops)*WashBeat) return 0;
            float phase=Mathf.Repeat(t/WashBeat,1)*Mathf.PI;
            return cfg.washRock*(mild ? .22f : 1f)*Sin(2*phase)*Sin(phase);
        }
    }

    void TickWash(Vector2 me, float dt)
    {
        if (Album && showClock<0) printAge += dt;
        if (showClock >= 0)
        {
            if (dirtyPrint && !cleanPrint && !photoFailed)
            {
                approachTime += dt;
                if (approachTime < cfg.botApproach + cfg.washTime + 10) return;
                photoFailed = true;
            }
            float before = showClock;
            showClock += dt;
            bikeSpeed = 0;
            // Erst rollt es aus der Halle, sonst stünde die Kamera in der Wand
            Vector3 outside = WashOutside;
            bikeAt = Vector3.MoveTowards(bikeAt, outside, 8 * dt);
            bikeTurn = Mathf.MoveTowardsAngle(bikeTurn, 0, 120 * dt);
            float joyAt = WashCheerAt;
            if (before < cfg.washNotice && showClock >= cfg.washNotice) BikeSound("carGiggle", cfg.washGiggle*cfg.joyVolume);
            // Er sieht sich und dankt. Springen lernt er erst auf der Party
            if (before < joyAt * .55f && showClock >= joyAt * .55f)
                Remark("bike.thanks1", 3);
            if (before < joyAt && showClock >= joyAt)
            {
                Remark("bike.thanks2", 3);
            }
            int hops = Whole(cfg.joyHops);
            float beat = WashBeat;
            for (int i = 0; i < hops; i++)
                if (before < joyAt + i * beat && showClock >= joyAt + i * beat)
                    BikeSound("cheer", cfg.joyVolume);
            if (showClock>=1.4f && (outside-bikeAt).sqrMagnitude<.01f && BikeGasInput() < .08f) gasReady = true;
            if (gasReady && BikeGasInput() > .2f && showClock>=1.4f && (outside-bikeAt).sqrMagnitude < .01f)
            {
                printAge = 0;
                showClock = -1;
                Remark("bike.thanks3", 4);
            }
            return;
        }
        Vector2 gap = me - CityStations[CityWash];
        if (!barrierBroken || bikeWashed || onDeck || DroneHolds || (approachTime<=0 && (bikeAir || Abs(gap.x)>2.95f || Abs(gap.y)>5.1f)))
        {
            washClock = 0;
            if (!bikeWashed && approachTime>0) ClearPrints();
            return;
        }
        if (approachTime<=0)
        {
            ClearPrints();
            bikePushing=gateBraking=false;
            bikeGas=bikeSteerNow=bikeLean=0;
        }
        approachTime += dt;
        bikeSpeed = bikeSlip = 0;
        bikeTurn = Mathf.MoveTowardsAngle(bikeTurn,0,240*dt);
        bikeAt = Vector3.MoveTowards(bikeAt,CitySpot(-18,24),10*dt);
        if (!dirtyPrint && !photoFailed)
        {
            if (approachTime < cfg.botApproach + 5) return;
            photoFailed = true;
        }
        float was = washClock;
        washClock += dt;
        bikeSpeed = Mathf.Clamp(bikeSpeed, -1.3f, 1.5f); // die Bürsten halten ihn
        if (Whole(washClock * 2) != Whole(was * 2))
            BikeSound("botServo", .5f);
        if (washClock < cfg.washTime)
            return;
        bikeFinishStage=0;
        bikeWashed = true;
        bikeClean = Max(bikeClean, cfg.washClean);
        dirtClean = bikeClean; // Der Foto-Bot nimmt schon im nächsten Bild auf.
        eyeRecovery = 0;
        showClock = 0;
        washClock = 0;
        bikeSpeed = 0;
    }

    void TickBouncer(Vector2 me, float dt)
    {
        bool near = !onDeck && (me - RopeSpot).sqrMagnitude < 60;
        if (!near)
        {
            if (ropeOpen < 1)
                bouncerClock = 0;
            return;
        }
        if (!bikeWashed)
        {
            if (planetTalk <= 0)
            {
                planetTalk = 5;
                Remark("bouncer.no", 3.5f);
            }
            return;
        }
        float before = bouncerClock;
        bouncerClock += dt;
        if (before <= 0 && ropeOpen <= 0)
            Remark("bouncer.look", Max(1, cfg.bouncerTime - .5f));
        if (bouncerClock < cfg.bouncerTime)
            return;
        if (ropeOpen <= 0)
        {
            Remark("bouncer.ok", 3);
            BikeSound("botServo", .8f);
        }
        ropeOpen = Min(1, ropeOpen + dt / Max(.2f, cfg.bouncerSlide));
    }

    void TickLift(Vector2 me, float dt)
    {
        bool inside = Abs(me.x - ShaftSpot.x) < 1.2f && Abs(me.y - ShaftSpot.y) < 1.2f && !bikeAir;
        if (liftClock < 0)
        {
            if (!inside)
                liftArmed |= Abs(me.y - ShaftSpot.y) > 2.2f || Abs(me.x - ShaftSpot.x) > 2.2f;
            else if (liftArmed && bikeWashed)
            {
                liftClock = 0;
                liftArmed = false;
                bikeSpeed = 0;
            }
            return;
        }
        liftClock += dt;
        bikeSpeed = 0;
        float k = Smooth01(Sat(liftClock / Max(.5f, cfg.liftTime))),
            high = (onDeck ? 1 - k : k) * DeckHigh;
        bikeAt = CitySpot(ShaftSpot.x, ShaftSpot.y, high);
        if (liftClock < cfg.liftTime)
            return;
        onDeck = !onDeck;
        if(onDeck) bikeFinishStage=Mathf.Max(bikeFinishStage,1);
        liftClock = -1;
        // Oben geht es nach vorne aufs Deck, unten zurück zum Seil
        bikeTurn = onDeck ? 0 : 180;
        BikeSound("magnetClang", .5f);
    }

    /// <summary>Höhe des Aufzugkorbs über dem Boden der Stadt.</summary>
    float CabinHigh =>
        liftClock < 0
            ? (onDeck ? DeckHigh : 0)
            : (onDeck ? 1 - Smooth01(Sat(liftClock / Max(.5f, cfg.liftTime))) : Smooth01(Sat(liftClock / Max(.5f, cfg.liftTime)))) * DeckHigh;
}
