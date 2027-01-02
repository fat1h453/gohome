using UnityEngine;

// Fahrphysik des Motorrads: Schwerpunkt mit Rad- und Hangkräften, wie in Rennspielen auf gute Steuerbarkeit gerechnet.
//
//   Längs: Motorkraft (Drehmoment, darüber Leistung) am Hinterrad, begrenzt durch dessen Haftung. Beim Gasgeben wandert
//   Gewicht nach hinten, beim Bremsen nach vorne. Zu viel Gas lässt das Rad durchdrehen, zu viel Bremse blockiert es.
//   Quer: Der Stick gibt eine Schräglage vor, das Motorrad legt sich als gedämpftes Pendel hinein. Die Drehrate folgt aus
//   g · tan(Schräglage) / Tempo, erst im Schritttempo aus dem Lenkeinschlag. Brems- und Kurvenkraft teilen sich die
//   Haftung (Kammscher Kreis). Mit der Hinterradbremse bricht das Heck aus.
//   Hoch: Fällt der Boden schneller weg als der freie Fall, hebt es ab und fliegt ballistisch. Gas hebt den Bug, Bremse
//   senkt ihn. Die Landung nehmen die Federn auf; schräg aufgesetzt kostet sie Tempo und das Motorrad schlingert.
//
// Der Ablauf (Anlauf, Rampe, Highway, Stadt) steht in Fernlicht.Motorbike.cs, Regler: Debug-Seiten "Yard Bike", "Bike
// Physics" und "Highway".
public sealed partial class Fernlicht
{
    float bikeLeanSpeed, // Grad/s
        bikeSlip, // Heck gegen die Fahrtrichtung (Grad)
        bikeSpin, // durchdrehendes Hinterrad, 0 bis 1
        bikeRise, // senkrechtes Tempo in der Luft (m/s)
        bikePitchSpeed, // Drehung um die Querachse in der Luft (Grad/s)
        bikeWobble, // Schlingern nach einer schrägen Landung, 0 bis 1
        bikeRumble, // Weg seit der letzten Fuge im Belag (m)
        bikeSmokeWait; // s bis zur nächsten Rauchwolke
    bool bikeAir; // beide Räder in der Luft
    bool bikeScraping; // streift gerade den Rand der Spur

    /// <summary>Richtung des Rahmens: Fahrtrichtung samt ausbrechendem Heck (Grad).</summary>
    float BikeYaw => bikeTurn + bikeSlip + (mild ? .3f : 1) * 5 * bikeWobble * Sin(clock * 21);

    float BikeGravity => Max(1, cfg.bikeGravity);

    /// <summary>Gas 0 bis 1: rechter Trigger, Stick nach vorne oder W.</summary>
    float BikeGasInput() => Mathf.Max(Sat(throttle), BikeTrigger("Pad RT"));

    /// <summary>Bremse 0 bis 1: linker Trigger, Stick zurück oder S.</summary>
    float BikeBrakeInput() => Mathf.Max(Sat(-throttle), BikeTrigger("Pad LT"));

    static float BikeTrigger(string axis) =>
        Application.isBatchMode || Application.isMobilePlatform ? 0 : Mathf.Clamp01((Input.GetAxisRaw(axis) - .06f) / .9f);

    // ---------------------------------------------------------------- Fahrbahn

    /// <summary>Höhe einer Schanze bei s = 0 bis 1. bend 0 = gerade Rampe, 1 = läuft flach an und wird immer steiler.</summary>
    static float KickHeight(float s, float high, float bend)
    {
        s = Mathf.Clamp01(s);
        return high * s * (1 - bend + bend * s);
    }

    /// <summary>Steigung derselben Schanze (Höhe je Meter).</summary>
    static float KickSlope(float s, float wide, float high, float bend) =>
        s < 0 || s > 1 ? 0 : high / Mathf.Max(.1f, wide) * (1 - bend + 2 * bend * s);

    /// <summary>Wölbung der großen Rampe, so dass sie an der Kante im Abflugwinkel endet.</summary>
    float RampBend => Sat(Mathf.Tan(cfg.bikeLaunch * Mathf.Deg2Rad) * cfg.rampLong / Max(.1f, cfg.rampHigh) - 1);

    /// <summary>Neigung an der Rampenkante (rad), das ist der Abflugwinkel.</summary>
    float LipAngle => Mathf.Atan(KickSlope(1, cfg.rampLong, cfg.rampHigh, RampBend));

    const int MostKicks = 6;

    int KickCount => Mathf.Clamp(Whole(cfg.kickCount), 0, MostKicks);

    /// <summary>Anfang der Schanze i auf dem Highway. Sie stehen im ersten Teil, danach bleibt Platz für Flug und Bremsweg.</summary>
    float KickStart(int i) => LandZ + cfg.highwayLong * (.26f + .30f * i / Mathf.Max(1, KickCount - 1));

    float KickSide(int i) => cfg.bikeSpotX + cfg.kickSide * (i % 2 == 0 ? 1 : -1);

    /// <summary>Boden unter der Mitte des Motorrads. bow: Krümmung der Fahrbahn (1/m), positiv = Senke.</summary>
    float BikeGround(float a, float c, out float slope, out float bow)
    {
        slope = bow = 0;
        if (bike == Bike.City)
            return onDeck ? DeckHigh * CityScale : CityRise((a - cfg.bikeSpotX) / CityScale, (c - CityZ) / CityScale) * CityScale;
        if (RampBuilt && c >= RampStart && c <= RampLip && Abs(a - cfg.bikeSpotX) < 1.1f)
        {
            float bend = RampBend;
            slope = KickSlope((c - RampStart) / cfg.rampLong, cfg.rampLong, cfg.rampHigh, bend);
            bow = 2 * bend * cfg.rampHigh / Sq(cfg.rampLong);
            return RampHeight(c);
        }
        for (int i = 0; i < KickCount; i++)
        {
            float s = (c - KickStart(i)) / Max(.5f, cfg.kickLong);
            if (s < 0 || s > 1 || Abs(a - KickSide(i)) > KickHalf)
                continue;
            slope = KickSlope(s, cfg.kickLong, cfg.kickHigh, .6f);
            bow = 1.2f * cfg.kickHigh / Sq(Max(.5f, cfg.kickLong));
            return KickHeight(s, cfg.kickHigh, .6f);
        }
        return 0;
    }

    const float KickHalf = 1.1f; // halbe Breite einer Schanze samt Reifen (m)

    float cornerTime, cornerSlide;

    float CornerSlide(float steer, float dt)
    {
        float demand = Sat((Abs(steer) - cfg.slideInput) / Max(.01f, 1 - cfg.slideInput));
        if (demand <= 0 || bikeSpeed < cfg.bikeSlideMinimum || bikeAir || gateBraking || cornerTime * steer < 0)
            cornerTime = cornerSlide = 0;
        if (demand > 0 && bikeSpeed >= cfg.bikeSlideMinimum && !bikeAir && !gateBraking)
            cornerTime += Mathf.Sign(steer) * demand * dt;
        float target = demand * Smooth01(Sat((Abs(cornerTime) - cfg.slideDelay) / .38f));
        cornerSlide = Mathf.MoveTowards(cornerSlide, Mathf.Sign(steer) * target, dt * 4);
        return cornerSlide * steer > 0 ? Abs(cornerSlide) : 0;
    }

    // ---------------------------------------------------------------- Kräfte

    /// <summary>
    /// Ein Schritt am Boden. top: Höchsttempo, width: halbe Breite der Spur, home: Richtung, in die sich das Motorrad ohne
    /// Lenken aufrichtet (Grad), assist: Stärke davon.
    /// </summary>
    void BikeRoll(float gas, float brake, float steer, float top, float width, float home, float assist, float dt)
    {
        if (gateBraking) { gas=bikeGas=0; brake=1; }
        float sliding = CornerSlide(steer, dt);
        bool slide = sliding > .05f;
        BikeGround(bikeAt.x, bikeAt.z, out float slope, out float bow);
        float tilt = Mathf.Atan(slope * Cos(bikeTurn * Mathf.Deg2Rad)),
            speed = Abs(bikeSpeed),
            g = BikeGravity,
            load = Max(1, g * Cos(tilt) + bikeSpeed * bikeSpeed * bow), // Andruck, in der Senke höher
            grip = cfg.bikeGrip * load * (OnCourse ? cfg.raceTraction : 1),
            wheels = Max(.4f, cfg.bikeWheelbase),
            tall = Max(.1f, cfg.bikeMassHigh);

        // Hinterrad: Beim Beschleunigen drückt das Gewicht nach hinten und gibt ihm mehr Haftung
        bikeGas = Lerp(bikeGas, gas, Ease(cfg.bikeThrottleRate, dt));
        bool burns = TickBurnout(gas, dt);
        float pull = bikeGas * cfg.bikePull * (OnCourse ? cfg.racePower : 1) * Min(1, Max(cfg.bikePowerFrom, OnCourse ? .8f * top : 0) / Max(1, speed)),
            hold = .5f * grip / Max(.25f, 1 - cfg.bikeGrip * tall / wheels);
        bikeSpin = Lerp(bikeSpin, Sat((pull - hold) / Max(.5f, .35f * hold)), Ease(9, dt));
        pull = burns ? 0 : Min(pull, hold);
        // Im Rennen regelt der Motor am Höchsttempo ab, sonst fehlte die Haftung für die Kurve
        if (OnCourse && bikeSpeed > top - .5f)
            pull = Min(pull, cfg.bikeRoll + cfg.bikeDrag * bikeSpeed * bikeSpeed + 2 * pull * Sat(top - bikeSpeed));
        if (burns)
            bikeSpin = 1;
        // Bremse: höchstens die Haftung und nie so stark, dass das Motorrad über das Vorderrad kippt
        float stop = Min(brake * cfg.bikeBrake + sliding * cfg.bikeSlideBrake, Min(grip, .5f * load * wheels / tall));
        if (bikeSpeed <= .05f)
            stop = 0; // im Stand schiebt die Figur mit den Füßen zurück, siehe TickPush
        float way = speed < .05f ? 0 : Mathf.Sign(bikeSpeed),
            drag = way * (cfg.bikeRoll + cfg.bikeDrag * bikeSpeed * bikeSpeed),
            force = pull - stop,
            before = bikeSpeed;
        float accel = force - drag - g * Sin(tilt);
        if (speed < .05f && Abs(accel) <= cfg.bikeRoll)
            bikeSpeed = 0;
        else
            bikeSpeed += accel * dt;
        if (before > 0 && bikeSpeed < 0 && brake > gas)
            bikeSpeed = 0; // erst anhalten, dann zurückschieben
        bikeSpeed = Mathf.Clamp(bikeSpeed, -cfg.bikeReverse, Max(top, before - 4 * dt));
        if (!gateBraking) TickPush(gas, brake, slide, dt);
        else if (bikeSpeed<=.05f)
        {
            bikeSpeed=0;
            brakeHold+=dt;
            if (brakeHold>=.35f) gateBraking=false;
        }
        if(OnParty) bikeSpeed=Mathf.Clamp(bikeSpeed,-top,top);
        speed = Abs(bikeSpeed);
        BikeBrakeStep(stop, slope, dt);

        // Kammscher Kreis: Was Gas und Bremse verbrauchen, fehlt in der Kurve
        float side = Sqrt(Max(.12f * grip * grip, grip * grip - force * force)) * Lerp(1, cfg.bikeSlideGrip, sliding);
        float wish = Mathf.Sign(steer) * Mathf.Pow(Mathf.Clamp01(Abs(steer)), Max(.3f, cfg.bikeSteerCurve));
        wish += assist * (1 - Abs(wish)) * Mathf.Clamp(Mathf.DeltaAngle(bikeTurn, home) / 14, -1, 1) * Sat(cfg.bikeSelfRight);
        bikeSteerNow = Lerp(bikeSteerNow, Mathf.Clamp(wish, -1, 1), Ease(cfg.bikeSteerRate, dt));
        // Mit Tempo zählt die Schräglage, im Schritttempo der Lenker
        float fast = Smooth01(Sat((speed - 2) / 4)),
            most = Min(cfg.bikeLeanMax, Mathf.Atan(side / g) * Mathf.Rad2Deg),
            swing = Max(1, cfg.bikeLeanRate);
        bikeLeanSpeed += ((bikeSteerNow * most * fast - bikeLean) * swing * swing - 2 * .85f * swing * bikeLeanSpeed) * dt;
        bikeLean += bikeLeanSpeed * dt;
        float turn = Lerp(
            bikeSpeed / wheels * Mathf.Tan(bikeSteerNow * cfg.bikeLock * Mathf.Deg2Rad),
            BikeRaceTurn * g * Mathf.Tan(bikeLean * Mathf.Deg2Rad) / Max(3, speed),
            fast
        );
        if (slide)
            turn *= Lerp(1, cfg.bikeSlideTurn, sliding);
        if (bikePushing) // mit den Füßen: voller Lenkeinschlag im Schritttempo
            turn = bikeSpeed / wheels * Mathf.Tan(bikeSteerNow * cfg.pushLock * Mathf.Deg2Rad);
        float range = cfg.bikeTurnMost;
        bikeTurn += turn * Mathf.Rad2Deg * dt;
        if (BikeRoams)
            bikeTurn = Mathf.DeltaAngle(0, bikeTurn);
        else if (Abs(bikeTurn) > range) // die Strecke geht nur nach vorne
        {
            bikeTurn = Mathf.Clamp(bikeTurn, -range, range);
            bikeLeanSpeed -= bikeLean * 6 * dt;
        }

        // Heck: bei langem Einlenken weit, beim Durchdrehen etwas
        float tail = speed < 3 ? 0
            : slide ? sliding * bikeSteerNow * cfg.bikeSlideAngle
            : bikeSpin * bikeSteerNow * .3f * cfg.bikeSlideAngle;
        if (burns) // das Heck bricht leicht aus
            tail = cfg.burnSway * Sin(burnClock * 13);
        bikeSlip = Lerp(bikeSlip, tail, Ease(burns ? 12 : Abs(tail) > Abs(bikeSlip) ? 6 : 4, dt));
        BikeTyreSmoke(slide && speed > 3, dt);

        // Federn: Gewicht nach hinten hebt den Bug, der Andruck drückt beide Räder ein
        float nose = Mathf.Clamp(force, -20, 20) * cfg.bikeSquat;
        // Vollgas aus dem Stand hebt das Vorderrad
        nose += cfg.bikeWheelie * bikeGas * Sat(pull / Max(1, hold)) * Sat(1 - speed / 9) * (tilt > .05f ? .3f : 1);
        BikeSprings(nose, load - g, dt);

        float move = bikeSpeed * Cos(tilt) * dt,
            a = bikeTurn * Mathf.Deg2Rad;
        bikeAt.x += Sin(a) * move;
        bikeAt.z += Cos(a) * move;
        if (!BikeRoams)
            BikeEdge(width, dt);
        bikeWobble = Max(0, bikeWobble - dt / Max(.1f, cfg.bikeWobbleTime));
    }

    float bikeLandedUntil; // clock, bis dahin wirkt die Landung nach

    /// <summary>Hebt ein Rad gegenüber dem Rahmen an, damit Einfedern und Nicken es nicht unter den Boden ziehen. z: Lage der Achse im Modell.</summary>
    float WheelLift(float z)
    {
        float size = Max(.1f, cfg.vehicleScale);
        return bikeAir ? 0 : Max(0, bikeSag - z * size * Sin(bikeDip * Mathf.Deg2Rad)) / size;
    }

    /// <summary>Zwei gedämpfte Federn: nicken (Grad, Bug hoch) und einfedern (m, nach unten positiv).</summary>
    void BikeSprings(float nose, float press, float dt)
    {
        // Kurz nach der Landung dämpft die Federung stärker, sie beruhigt sich in der eingestellten Dauer
        float damping = cfg.bikeDamping * (clock < bikeLandedUntil ? 1.6f : 1);
        bikeDipSpeed += ((nose - bikeDip) * cfg.bikeSpring - bikeDipSpeed * damping) * dt;
        bikeDip = Mathf.Clamp(bikeDip + bikeDipSpeed * dt, -28, 28);
        bikeSagSpeed += (press - bikeSag * cfg.bikeSpring - bikeSagSpeed * damping) * dt;
        bikeSag += bikeSagSpeed * dt;
        // Anschlag der Gabel
        if (bikeSag > cfg.bikeTravel || bikeSag < -.6f * cfg.bikeTravel)
        {
            bikeSag = Mathf.Clamp(bikeSag, -.6f * cfg.bikeTravel, cfg.bikeTravel);
            bikeSagSpeed *= -.15f;
        }
    }

    /// <summary>Fugen im Belag: kleine Stöße in die Federn, mit dem Tempo dichter.</summary>
    void BikeSeams(float dt)
    {
        bikeRumble += Abs(bikeSpeed) * dt;
        if (bikeRumble < 6)
            return;
        bikeRumble -= 6;
        bikeSagSpeed += cfg.bikeSeam * Sat(Abs(bikeSpeed) / 15);
        bikeDipSpeed += 60 * cfg.bikeSeam * Sat(Abs(bikeSpeed) / 15);
    }

    /// <summary>Rand der Spur: Das Motorrad streift entlang, sprüht Funken, verliert Tempo und richtet sich aus.</summary>
    void BikeEdge(float width, float dt)
    {
        float left = cfg.bikeSpotX - width,
            right = cfg.bikeSpotX + width;
        if (bikeAt.x >= left && bikeAt.x <= right)
        {
            bikeScraping = false;
            return;
        }
        float into = Abs(Sin(bikeTurn * Mathf.Deg2Rad) * bikeSpeed);
        bikeAt.x = Mathf.Clamp(bikeAt.x, left, right);
        if (!bikeScraping && into > 1.2f)
        {
            BikeSound("magnetClang", Sat(into / 8) * .7f);
            BikeSmoke("ember", 6, .06f);
            shake = Max(shake, .12f * Sat(into / 8));
            bikeWobble = Max(bikeWobble, .5f * Sat(into / 8));
            bikeSpeed *= 1 - .18f * Sat(into / 8);
        }
        bikeScraping = true;
        bikeSpeed -= bikeSpeed * .35f * dt;
        bikeTurn = Mathf.LerpAngle(bikeTurn, 0, Ease(8, dt));
        bikeLean = Lerp(bikeLean, 0, Ease(8, dt));
    }

    void BikeTyreSmoke(bool sliding_, float dt)
    {
        bikeSmokeWait -= dt;
        if (bikeSmokeWait > 0 || !(sliding_ || bikeSpin > .35f && bikeGas > .3f))
            return;
        bikeSmokeWait = .07f;
        BikeSmoke("coal", 2, .08f);
        if (sliding_ && Abs(bikeSlip) > 5 && clock > bikeSquealNext)
        {
            bikeSquealNext = clock + .8f;
            BikeSound("tireDrift", cfg.bikeSkidVolume);
        }
    }

    float bikeSquealNext; // clock, ab der die Reifen wieder quietschen dürfen

    // ---------------------------------------------------------------- Luft

    /// <summary>Abheben mit dem Tempo entlang der Fahrbahn. Die ausfedernde Gabel gibt keinen zusätzlichen Schwung.</summary>
    void BikeTakeOff(float slope)
    {
        float tilt = Mathf.Atan(slope);
        cornerTime = cornerSlide = 0;
        bikeAir = true;
        bikeLeapt = false;
        bikeAirTime = 0;
        bikeRise = bikeSpeed * Sin(tilt);
        bikeSpeed *= Cos(tilt); // ab jetzt das waagerechte Tempo
        bikePitchSpeed = 0;
    }

    /// <summary>Freier Fall. Liefert true, sobald die Räder aufsetzen.</summary>
    bool BikeFly(float gas, float brake, float steer, float width, float dt)
    {
        if (gateBraking) gas=brake=0;
        // Beim eigenen Sprung wirken Schwerkraft und Weite aus den Sprungreglern, auf den Schanzen nicht
        float g = BikeGravity * (bikeLeapt ? cfg.jumpGravity : 1),
            reach = bikeLeapt ? cfg.jumpReach : 1,
            a = bikeTurn * Mathf.Deg2Rad;
        bikeAirTime += dt;
        bikeAt.x = Mathf.Clamp(bikeAt.x + Sin(a) * bikeSpeed * reach * dt, cfg.bikeSpotX - width, cfg.bikeSpotX + width);
        bikeAt.z += Cos(a) * bikeSpeed * reach * dt;
        bikeAt.y += (bikeRise - .5f * g * dt) * dt; // genaue Wurfparabel, unabhängig von der Schrittweite
        bikeRise -= g * dt;
        // Der Bug folgt träge der Flugbahn. Gas dreht ihn über das Hinterrad hoch, die Bremse drückt ihn herunter
        float path = Atan2(bikeRise, Max(.5f, Abs(bikeSpeed))) * Mathf.Rad2Deg,
            follow = Mathf.Clamp((path - bikePitch) * 2.2f, -cfg.bikeAirRate, cfg.bikeAirRate),
            goal = follow + (gas - brake) * cfg.bikeAirControl;
        bikePitchSpeed = Lerp(bikePitchSpeed, goal, Ease(7, dt));
        bikePitch = Mathf.Clamp(bikePitch + bikePitchSpeed * dt, -60, 70);
        // Schräglage in der Luft nur aus dem Schwung des Körpers, die Richtung bleibt
        bikeLeanSpeed += ((steer * cfg.bikeAirLean - bikeLean) * 25 - 9 * bikeLeanSpeed) * dt;
        bikeLean += bikeLeanSpeed * dt;
        bikeSlip = Lerp(bikeSlip, 0, Ease(3, dt));
        bikeSteerNow = Lerp(bikeSteerNow, steer * .5f, Ease(cfg.bikeSteerRate, dt));
        bikeGas = Lerp(bikeGas, gas, Ease(cfg.bikeThrottleRate, dt));
        bikeSpin = 0;
        BikeSprings(0, -g, dt);
        float floor = BikeGround(bikeAt.x, bikeAt.z, out _, out _);
        if (bikeAt.y > floor || bikeRise > 0)
            return false;
        bikeAt.y = floor;
        return true;
    }

    /// <summary>
    /// Aufsetzen: Die Federn schlucken das Fallen. Je schräger der Bug zur Fahrbahn steht, desto mehr Tempo kostet es,
    /// ab etwa 30° schlingert das Motorrad. Umkippen kann es nicht.
    /// </summary>
    void BikeTouchDown()
    {
        BikeGround(bikeAt.x, bikeAt.z, out float slope, out _);
        float tilt = Mathf.Atan(slope) * Mathf.Rad2Deg,
            hit = Max(0, bikeSpeed * Sin(tilt * Mathf.Deg2Rad) - bikeRise), // Tempo in den Boden hinein
            crooked = Abs(bikePitch - tilt - 4) + .5f * Abs(bikeLean),
            rough = Sat((crooked - cfg.bikeLandClean) / 35);
        bikeAir = false;
        bikeLandedUntil = clock + cfg.bikeLandTime;
        bikeSpeed *= 1 - cfg.bikeLandLoss * Sat(hit / 9) - .3f * rough;
        bikeSagSpeed += hit * cfg.bikeLandSag;
        // Erst schlägt das tiefere Rad auf, dann klappt das andere nach
        bikeDip = Mathf.Clamp(bikeDip + bikePitch - tilt, -28, 28);
        bikeDipSpeed -= hit * cfg.bikeLandSag * 25;
        bikePitch = tilt;
        bikeWobble = Max(bikeWobble, rough);
        shake = Max(shake, (mild ? .1f : .34f) * Sat(hit / 9));
        BikeSound("magnetClang", Sat(hit / 7) * cfg.jumpLandVolume);
        bikeLeapt = false;
        if (rough > .15f && clock > bikeSquealNext)
        {
            bikeSquealNext = clock + .8f;
            BikeSound("tireDrift", cfg.bikeSkidVolume);
        }
        BikeSmoke("ember", Mathf.RoundToInt(20 * Sat(hit / 8)), .1f);
        // Nach einem harten Aufschlag springt es noch einmal klein hoch
        float hop = hit > 4 ? hit * cfg.bikeBounce : 0;
        if (hop > .3f && bike == Bike.Highway)
        {
            bikeAir = true;
            bikeRise = hop;
            bikePitchSpeed = 0;
        }
    }

    // ---------------------------------------------------------------- Motorklang

    AudioSource bikeEngine;

    /// <summary>
    /// Laufender Motor als ein einziger nahtloser Ton, dessen Höhe und Lautstärke dem Gas folgen. Läuft einmal je Bild,
    /// stumm in Menü und Pause.
    /// </summary>
    void HumBike(float dt)
    {
        HumLift();
        MixParty(dt);
        bool runs = InYard && bike > Bike.Rusty && bike < Bike.Done;
        if (!bikeEngine)
        {
            if (!runs)
                return;
            bikeEngine = gameObject.AddComponent<AudioSource>();
            bikeEngine.clip = EngineLoop();
            bikeEngine.playOnAwake = false;
            bikeEngine.loop = true;
            bikeEngine.volume = 0;
            bikeEngine.spatialBlend = 0;
        }
        float speed = Sat(Abs(bikeSpeed) / Max(5, cfg.highwayPace)),
            turns = Mathf.Max(.55f * bikeGas + .45f * speed, bikeSpin),
            full = cfg.bikeHum * cfg.bikeVolume * effects * (OnCourse ? cfg.raceEngine : 1),
            goal = 0;
        if (OnCourse && !bikeAir)
        {
            float gear = Sat(Abs(bikeSpeed) / Max(1, BikeStreetTop)) * 4.99f;
            turns = .5f * bikeGas + .23f * Sat(gear) + .27f * Mathf.Repeat(gear, 1);
        }
        if (bikeAir)
            turns = Max(turns, bikeGas);
        if (runs && state == StatePlaying)
            goal = full * (.35f + .65f * bikeGas) * Sat(1.3f - Vector3.Distance(HeroPoint, CarFloor + bikeAt) / 30);
        if (state != StatePlaying)
            bikeEngine.volume = 0;
        else
        {
            float fade = Max(.02f, goal > bikeEngine.volume ? cfg.humIn : cfg.humOut);
            bikeEngine.volume = Mathf.MoveTowards(bikeEngine.volume, goal, dt * Max(.05f, full) / fade);
        }
        bikeEngine.pitch = Lerp(bikeEngine.pitch, cfg.humBase + cfg.humSpan * turns, Ease(8, dt));
        if (bikeEngine.volume > 0 && !bikeEngine.isPlaying)
            bikeEngine.Play();
        else if (bikeEngine.volume <= 0 && bikeEngine.isPlaying && state == StatePlaying)
            bikeEngine.Stop();
    }
}
