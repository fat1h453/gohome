using UnityEngine;

// KI-PLAN 20: Der Autoplanet. Autos, Motorräder und Propellerflugzeuge leben hier, ihre Lampen sind Augen. Links der Grenze
// liegt der arme Schrottplatz mit dem Einschlagkrater, rechts die reiche Stadt.
// Plätze: World/Fernlicht.CarParking.cs, Bergung der Zelle: Story/Fernlicht.CraneRescue.cs, Modelle: Blender/build_vehicles.py.
// Regler: Debug-Seiten "Scrapyard", "Living Cars", "Rich and Poor" und "Car Planet".
public sealed partial class Fernlicht
{
    readonly struct LiveBody
    {
        public readonly Vector3 eye; // rechtes Auge, bei side = 0 das einzige
        public readonly float size;

        public LiveBody(float side, float high, float front, float size)
        {
            eye = new Vector3(side, high, front);
            this.size = size;
        }
    }

    static LiveBody BodyOf(string model) =>
        model.EndsWith("NoHood", System.StringComparison.Ordinal) ? BodyOf(model[..^6]) : ShapeOf(model) switch
        {
            "junkCar" or "towCar" or "beatCar" => new LiveBody(.55f, .76f, 1.78f, 1),
            "junkVan" or "beatVan" => new LiveBody(.6f, .97f, 2.03f, 1.05f),
            "littleCar" or "beatLittle" => new LiveBody(.55f, .74f, 1.92f, .95f),
            "bigRig" => new LiveBody(.76f, 1.24f, 3.02f, 1.25f),
            "motorBike" => new LiveBody(0, 1.02f, .72f, .95f),
            "rideToy" => new LiveBody(.109f, .27f, .42f, .3f),
            "junkPlane" => new LiveBody(0, 1.02f, 1.98f, 1.6f),
            "craneBase" => new LiveBody(.66f, 1.18f, 3.3f, 1.3f),
            "digBase" => new LiveBody(.8f, 1.66f, 1.1f, .95f),
            "luxLimo" => new LiveBody(.6f, .64f, 3.35f, .92f),
            "policeCar" => new LiveBody(.56f, .76f, 1.98f, .9f),
            "policeVan" => new LiveBody(.66f, 1.02f, 2.28f, 1.05f),
            "waiterCar" => new LiveBody(.54f, .8f, 1.86f, .95f),
            "bouncerCar" => new LiveBody(.46f, 1.02f, 2.1f, .78f),
            "airliner" => new LiveBody(.4f, 1.28f, 3.14f, 1.05f),
            "helicopter" => new LiveBody(.42f, 1.06f, 1.62f, .95f),
            "jetPlane" => new LiveBody(0, 1.02f, 2.36f, 1.45f),
            "policeHeli" => new LiveBody(.42f, 1.06f, 1.62f, .95f),
            "newsHeli" => new LiveBody(.46f, 1.02f, 1.78f, .95f),
            "ladyBelle" => new LiveBody(.58f, .66f, 2.05f, .9f),
            "ladyMini" => new LiveBody(.54f, .78f, 1.62f, 1),
            "kidBug" => new LiveBody(.29f, .52f, .93f, .74f),
            "kidVan" => new LiveBody(.3f, .62f, .98f, .74f),
            "kidRace" => new LiveBody(.3f, .44f, .98f, .7f),
            "hostCar" => new LiveBody(.27f, 1.12f, .9f, .62f),
            "zeppelin" => new LiveBody(1.25f, .35f, 8.05f, 2.6f),
            _ => new LiveBody(.6f, .6f, 2.1f, .86f), // Sportwagen
        };

    /// <summary>Größere Augen rücken nach vorn, damit sie nicht in die Karosserie wachsen.</summary>
    float EyeShift(LiveBody face) => .1f * face.size * (cfg.carEyes - 1);

    Vector3 CarFloor => LandingSpot - Vector3.up * (1.14f * PodScale + Max(0, cfg.podLandY));
    float BorderX => cfg.borderAt;
    float GateZ => 9;

    void TickCarWorld(float dt)
    {
        heroMouth = Mathf.MoveTowards(heroMouth, 0, dt);
        friendMouth = Mathf.MoveTowards(friendMouth, 0, dt);
        flashWhite = Max(0, flashWhite - dt);
        Cue(ExtraSound.ScrapMotor, "scrapMotor", CarFloor + new Vector3(-4, 1, 3), true);
        hornWait -= dt;
        if (hornWait > 0)
            return;
        hornWait = Max(1, cfg.hornEvery) * BetweenTimes(.7f, 1.3f);
        // Arme Autos hupen müde, drüben heult ein Sportwagen auf
        bool rich = !InYard && Whole(clock) % 2 == 0;
        Cue(ExtraSound.CarHorn, rich ? "sportMotor" : "carHorn", CarFloor + new Vector3(rich ? BorderX + 6 : -4, 1, 4));
    }

    // Bagger, Kran und Abschleppwagen richten sich in ihren Szenen auf, Flugzeug und Zeppelin fliegen
    static bool Wheeled(string model) =>
        !(model.StartsWith("crane", System.StringComparison.Ordinal) || model.StartsWith("tow", System.StringComparison.Ordinal)
            || model.StartsWith("dig", System.StringComparison.Ordinal) || model is "jetPlane" or "junkPlane" or "zeppelin");

    /// <summary>
    /// Ein lebendiges Fahrzeug. mood -1 = traurig, 1 = stolz. Die Augen folgen look, blinzeln und bleiben im Scheinwerfer.
    /// </summary>
    Matrix4x4 DrawLiveCar(string model, Vector3 at, float turn, float mood, int seed, Vector3 look, float hop = 0, float nose = 0, float size = 0, float roll = 0, float flat = 1, bool coarse = false, float slope = 0)
    {
        if (size <= 0)
            size = cfg.vehicleScale;
        // Bedrückte Wagen atmen schwer und langsam, ab und zu sinken sie mit einem Seufzer ein
        float sad = Sat(-mood),
            breath = cfg.carBreath * Sin(clock * Lerp(2.4f, 1.1f, sad) + seed * 1.7f),
            sigh = sad * cfg.sadSigh * Sq(Max(0, Sin((clock / Max(1, cfg.sadSighEvery) + Scatter(seed + 9)) * Mathf.PI * 2)));
        sigh *= sigh;
        nose -= cfg.sadNose * sad + 2 * sigh; // hängende Front
        bool lux = mood > 0 && Luxury(model);
        float snub = lux ? Snub(at, seed) : 0;
        if (lux)
            nose += cfg.luxNose + 3 * snub;
        // Das Motorrad in der Nähe: Die einen wenden sich ab, die anderen lachen oder staunen (World/Fernlicht.CityGlances.cs)
        int stare = flat < 1 ? -1 : Stare(model, at, seed);
        if (stare == StareMock || stare == StareWonder)
        {
            snub = 0;
            look = CarFloor + bikeAt + Vector3.up;
        }
        if (stare == StareMock)
        {
            float laugh = Sat(Sin(clock * 1.9f + seed) * 2);
            hop += mild ? 0 : cfg.stareChuckle * laugh * Abs(Sin(clock * 13 + seed));
            roll += 4 * laugh * Sin(clock * 13 + seed);
            nose += 3;
        }
        if (stare == StareWonder)
            roll += 8;
        look = Vector3.Lerp(look, at + Quaternion.Euler(0, turn, 0) * new Vector3(0, -.6f, 4.5f), sad * cfg.sadGlance);
        float side_ = 1.6f * breath * (1 - .6f * sad) + roll;
        // Fahrzeuge am Boden liegen mit allen Rädern auf: Gefühle neigen den Rumpf höchstens um carLean, die Rampe zählt voll
        if (flat >= 1 && Wheeled(model))
        {
            nose = Mathf.Clamp(nose, -cfg.carLean, cfg.carLean);
            side_ = Mathf.Clamp(side_, -cfg.carLean, cfg.carLean);
        }
        nose += Mathf.Clamp(slope, -cfg.carSlopeMost, cfg.carSlopeMost);
        Matrix4x4 body = Matrix4x4.TRS(
            at + Vector3.up * hop,
            Quaternion.Euler(-nose, turn, side_),
            new Vector3(size, size * (1 + .02f * breath - .025f * sigh), size * flat)
        );
        parent = body;
        string far = CarNames(model).far; // Fernmodell aus Blender/build_vehicles.py
        bool distant = (coarse || Dist(at.x - cx, at.z - cz) > cfg.carDetail) && meshes.ContainsKey(far);
        Put(distant ? far : model, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (InYard && Dist(at.x - cx, at.z - cz) > cfg.carFace)
            return body; // Augen und Lider wären hier nur noch ein paar Bildpunkte groß
        LiveBody shape = BodyOf(model);
        float beat = Mathf.Repeat(clock * .27f + Scatter(seed), 1),
            blink = Sat(Abs(beat - .5f) * 60),
            eyes = shape.size * cfg.carEyes * (stare == StareWonder ? cfg.stareEyes : 1);
        bool child = Child(model),
            plain = distant && meshes.ContainsKey("carEye~"), // aus der Ferne reichen Auge und Lid mit je 100 Dreiecken
            lashes = cfg.lashSize > 0 && flat >= 1 && Lady(model) && Dist(at.x - cx, at.z - cz) < 60;
        for (int s = shape.eye.x == 0 ? 1 : -1; s <= 1; s += 2)
        {
            var place = new Vector3(s * shape.eye.x, shape.eye.y, shape.eye.z + EyeShift(shape));
            Vector3 aim = body.inverse.MultiplyPoint3x4(look) - place;
            float side = Mathf.Clamp(Mathf.Atan2(aim.x, Max(.1f, aim.z)) * Mathf.Rad2Deg, -34, 34),
                high = Mathf.Clamp(Mathf.Atan2(aim.y, Max(.4f, Dist(aim.x, aim.z))) * Mathf.Rad2Deg, -22, 26);
            if (snub > 0) // schaut demonstrativ zur anderen Seite und nach oben
            {
                side = Lerp(side, side > 0 ? -34 : 34, snub);
                high = Lerp(high, 18, snub);
            }
            parent = body * Matrix4x4.TRS(place, Quaternion.Euler(-high, side, 0), Vector3.one * eyes);
            Put(plain ? "carEye~" : "carEye", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            // Das Lid ist eine Kugelschale um den Augapfel und dreht sich um dessen Mitte, so stößt es nie an ihn. Traurige
            // Lider hängen außen, stolze sinken lässig. Geschlossen liegt die Kante weit unten.
            float slant = shape.eye.x == 0 ? 0 : s * (lux ? cfg.luxSlant : Min(0, mood) * 20),
                lid = Lerp(70, stare == StareWonder ? -cfg.lidProud - 16 : stare == StareMock ? 16 : lux ? cfg.luxLid + 14 * snub : child && mood > 0 ? -cfg.kidLid : mood < 0 ? -cfg.lidSad + 16 * sad + 14 * sigh : -cfg.lidProud, blink); // trübe, halb gesenkt
            parent = body * Matrix4x4.TRS(place, Quaternion.Euler(0, 0, slant) * Quaternion.Euler(lid, 0, 0), Vector3.one * eyes);
            Put(lux ? plain ? "erLuxLid~" : "erLuxLid" : plain ? "carLid~" : "carLid", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            if (lashes)
                Put("carLash", 0, 0, 0, 0, 0, 0, cfg.lashSize, cfg.lashSize, cfg.lashSize, true);
        }
        if (model == "junkPlane")
        {
            parent = body * Matrix4x4.TRS(new Vector3(0, shape.eye.y, shape.eye.z + EyeShift(shape) - .14f), Quaternion.Euler(0, 0, 25 * Sin(clock * 3 + seed)), Vector3.one);
            Put("planeProp", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        if (stare == StareWonder && cfg.stareMark > 0)
            ExtraPiece("askMark", body.MultiplyPoint3x4(new Vector3(0, 2.3f + .12f * Sin(clock * 3 + seed), 1)), Quaternion.Euler(0, turn, 12 * Sin(clock * 2 + seed)), Vector3.one * cfg.stareMark);
        return body;
    }

    /// <summary>
    /// Ein Wagen des Schrottplatzes: bedrückt, nie vom Boden weg. Läuft das Motorrad, blinkt er schwach und wippt leicht.
    /// </summary>
    void DrawHopefulCar(string model, Vector3 at, float turn, int seed, Vector3 look)
    {
        float mood = Lerp(-1, .35f, carJoy),
            rock = cfg.cheerRock * Sin(clock * 2.6f + seed) * carJoy;
        Matrix4x4 body = DrawLiveCar(model, at, turn, mood, seed, look, 0, 0, 0, rock);
        LiveBody shape = BodyOf(model);
        float blink = carJoy * cfg.cheerBlink * Sat(Sin(clock * 2.2f + seed * 2) * 2 - .6f);
        if (blink <= 0)
            return;
        for (int s = shape.eye.x == 0 ? 1 : -1; s <= 1; s += 2)
            DrawGlow(body.MultiplyPoint3x4(new Vector3(s * shape.eye.x, shape.eye.y, shape.eye.z + .25f)), .55f, .4f * blink, new Color(1, .86f, .5f));
    }

    /// <summary>Bettelndes Auto am Straßenrand: Auf der Motorhaube steht der Becher mit Münzen.</summary>
    void DrawBeggar(string model, Vector3 at, float turn, int seed, Vector3 look)
    {
        if (InYard)
            DrawHopefulCar(model, at, turn, seed, look);
        else
            DrawLiveCar(model, at, turn, -1, seed, look);
        Vector3 bonnet = model switch
        {
            "junkVan" => new Vector3(.2f, 1.2f, 1.72f),
            "motorBike" => new Vector3(0, 1.185f, .18f),
            "junkPlane" => new Vector3(0, 1.41f, .95f),
            _ => new Vector3(.12f, .935f, 1.2f),
        };
        Vector3 cup = at + Quaternion.Euler(0, turn, 0) * (bonnet * cfg.vehicleScale);
        ExtraPiece("coinCup", cup, Quaternion.Euler(0, 40 * seed, 0), Vector3.one * (cfg.cupSize * cfg.vehicleScale));
        DrawGlow(cup + Vector3.up * .3f * cfg.cupSize, .5f, .3f + .3f * Sat(Sin(clock * 3 + seed)), new Color(1, .8f, .25f));
    }

    static readonly string[] RichCars = { "sportCar", "superCar", "luxCar" };

    void DrawCarPlanet()
    {
        Vector3 floor = CarFloor,
            me = InYard ? HeroPoint + Vector3.up * 1.5f : podCentre;
        bool hit = courtScene > DescentScene || InYard;
        ExtraPiece("motorLand", floor + Vector3.down * .16f, Quaternion.identity, Vector3.one);
        ExtraPiece("scrapField", floor + new Vector3(BorderX - 31, .02f, 20), Quaternion.identity, Vector3.one);
        // Auf dem Schrottplatz ist von der reichen Seite nichts zu sehen
        if (!InYard)
            ExtraPiece("richField", floor + new Vector3(BorderX + 15.8f, .02f, 20), Quaternion.identity, new Vector3(.5f, 1, 1));
        if (hit)
        {
            float grown = courtScene == SkidScene ? Smooth01(courtClock * 5) : 1;
            ExtraPiece(
                "crashCrater",
                floor + Vector3.up * .03f,
                Quaternion.Euler(0, 40, 0),
                new Vector3(1, .4f * grown, 1) * (cfg.craterSize * PodScale * Lerp(.4f, 1, grown))
            );
            for (int i = 0; i < 7; i++)
            {
                float t = Mathf.Repeat(clock * .16f + i / 7f, 1),
                    a = i * 2.1f;
                DrawGlow(
                    floor + new Vector3(3.2f * Cos(a) + t, .3f + 4.5f * t, 2.6f * Sin(a) + 1.4f * t),
                    1 + 2.4f * t,
                    cfg.craterSmoke * .2f * Sin(t * Mathf.PI),
                    new Color(.5f, .46f, .46f)
                );
            }
        }
        ParkVehicles();
        if (InYard && bike == Bike.City)
        {
            DrawBike(floor); // der Platz liegt weit hinter der Stadt
            return;
        }
        DrawYard(floor);
        DrawScrapyard(floor);
        DrawPoorFolk(floor, me);
        DrawBike(floor);
        if (InYard)
            DrawPampa(floor);
        else
        {
            DrawBorder(floor);
            DrawRichFolk(floor);
        }
        if (courtScene == SkidScene)
            TrailFX(ExtraFX.DustFx, podCentre - Vector3.up * PodScale, Vector3.up * 2, Color.white, 3, .65f);
    }

    void DrawScrapyard(Vector3 floor)
    {
        for (int i = 0; i < Whole(cfg.heapCount); i++)
        {
            ExtraPiece("scrapHeap", floor + HeapAt(i), Quaternion.Euler(0, 71 * i, 0), Vector3.one * HeapScale(i));
        }
        // Der Bagger wühlt im Haufen
        // Stotternder Antrieb: Der Arm bleibt hängen und ruckt weiter
        float dig = (clock + (InYard ? .35f * cfg.yardRuin * Sin(clock * 3.1f) : 0)) * cfg.diggerPace,
            swing = DiggerTurn + 22 * Sin(dig * .7f);
        Vector3 digger = floor + DiggerAt;
        DrawLiveCar("digBase", digger, swing, .3f, 61, Sin(clock * .4f) > .3f ? podCentre : floor + HeapAt(0) + Vector3.up, 0, 0, 1);
        ExtraPiece(
            "digArm",
            digger + Quaternion.Euler(0, swing, 0) * new Vector3(.35f, 1.7f, .9f),
            Quaternion.Euler(0, swing, 0) * Quaternion.Euler(9 + 13 * Sin(dig), 0, 0),
            Vector3.one
        );
        DrawRescueCrew(floor);
    }

    void DrawPoorFolk(Vector3 floor, Vector3 me)
    {
        foreach (Parked p in parked)
        {
            if (p.crowd == Crowd.Rich || p.crowd == Crowd.Dead || SupportsRamp(p))
                continue;
            bool bike = p.model == "motorBike";
            float lift = bike ? cfg.bikeSetY : p.model == "bigRig" ? cfg.truckSetY : p.model == "rideToy" ? cfg.toySetY : cfg.carSetY;
            Vector3 at = floor + p.at + Vector3.up * (p.crowd == Crowd.Beggar && !bike ? 0 : lift);
            string model = HoodlessModel(p); // ein Spenderauto ohne Haube zeigt den offenen Motorraum
            if (p.crowd == Crowd.Poor)
            {
                if (InYard)
                    DrawHopefulCar(model, at, p.turn, p.seed, floor + bikeAt + Vector3.up);
                else
                    DrawLiveCar(model, at, p.turn, -.8f, p.seed, me);
                continue;
            }
            // Alle schauen abwechselnd zur Zelle und zur Kamera
            DrawBeggar(model, at, p.turn, p.seed, Sin(clock * .5f + p.seed) > 0 ? me : new Vector3(cx, cy, cz));
            if (p.seed == 0)
                ExtraPiece(
                    "begBoard",
                    at + Quaternion.Euler(0, p.turn, 0) * new Vector3(-1.55f, 0, .9f) * cfg.vehicleScale,
                    Quaternion.Euler(0, p.turn - 10, 0),
                    Vector3.one * cfg.vehicleScale
                );
        }
        // Eine Rostlaube versucht es immer wieder an der Grenze
        float q = Mathf.Repeat(clock / Max(4, cfg.borderTry), 1);
        var (rover, roverTurn) = BorderRover();
        DrawLiveCar("littleCar", floor + rover, roverTurn, -1, 77, floor + new Vector3(BorderX + 10, 2, GateZ));
    }

    /// <summary>Platz und Drehung der Rostlaube, relativ zu CarFloor.</summary>
    (Vector3 at, float turn) BorderRover()
    {
        float q = InYard ? 0 : Mathf.Repeat(clock / Max(4, cfg.borderTry), 1);
        float drive = q < .3f ? Smooth01(q / .3f) : q < .62f ? 1 : 1 - Smooth01((q - .62f) / .3f),
            turnBack = q < .62f ? 0 : 180 * Smooth01((q - .62f) / .1f) - 180 * Smooth01((q - .94f) / .06f);
        return (new Vector3(Lerp(BorderX - 13, BorderX - 4.4f, drive), 0, GateZ), 90 + turnBack);
    }

    void DrawBorder(Vector3 floor)
    {
        for (int i = -5; i < 9; i++)
        {
            float z = GateZ + 6.5f * (i + .5f) * .96f + (i < 0 ? -.7f : .7f);
            if (Abs(z - GateZ) > 3.3f)
                ExtraPiece("borderWall", floor + new Vector3(BorderX, 0, z), Quaternion.identity, Vector3.one);
        }
        ExtraPiece("borderGate", floor + new Vector3(BorderX, 0, GateZ), Quaternion.identity, Vector3.one);
        ExtraPiece("gateBar", floor + new Vector3(BorderX - .3f, 1.15f, GateZ - 2.6f), Quaternion.identity, Vector3.one);
        for (int s = -1; s <= 1; s += 2)
        {
            float lamp = flashes ? Sat(Sin(clock * 5 + s)) : .5f;
            DrawGlow(floor + new Vector3(BorderX, 4.8f, GateZ + 3.1f * s), 2.2f, .3f + .6f * lamp, new Color(1, .2f, .1f));
        }
        // Der Grenzwächter lässt keine Rostlaube durch
        DrawLiveCar("superCar", floor + new Vector3(BorderX + 1 + 2.4f * cfg.vehicleScale, 0, GateZ), -90, 1, 55, floor + new Vector3(BorderX - 5, 1, GateZ));
    }

    void DrawRichFolk(Vector3 floor)
    {
        int towers = Whole(cfg.glassTowers);
        for (int i = 0; i < towers; i++)
        {
            float size = .9f + .55f * Scatter(i + 60);
            ExtraPiece(i % 3 == 0 ? "richTowerA" : i % 3 == 1 ? "richTowerB" : "richTowerC", floor + TowerAt(i), Quaternion.Euler(0, 20 * i, 0), new Vector3(1, size, 1));
        }
        ExtraPiece("fuelPalace", floor + PalaceAt, Quaternion.Euler(0, 200, 0), Vector3.one);
        int count = TrafficCount;
        for (int i = 0; i < count; i++)
        {
            // Zwei Fahrspuren, die Sportwagen kreisen ohne Pause
            var (at, turn) = Traffic(i, count);
            at += floor;
            DrawLiveCar(RichCars[i % 3], at, turn, 1, 100 + i, at + new Vector3(0, .5f, turn == 0 ? 20 : -20));
        }
        foreach (Parked p in parked)
        {
            if (p.crowd != Crowd.Rich)
                continue;
            Vector3 at = floor + p.at + Vector3.up * .06f;
            DrawLiveCar(p.model, at, p.turn, 1, p.seed, new Vector3(cx, cy, cz));
            float glint = p.model == "jetPlane" ? 0 : Sat(Sin(clock * 1.7f + p.seed * 2) * 4 - 3);
            DrawGlow(at + new Vector3(-.5f, 1.2f, -.6f), 1.6f * glint, 1.1f * glint, Color.white);
        }
    }

    /// <summary>Platz des ersten Bettlers für die Kamerafahrt.</summary>
    Vector3 BeggarAt
    {
        get
        {
            foreach (Parked p in parked)
                if (p.crowd == Crowd.Beggar)
                    return p.at;
            return new Vector3(7.4f, 0, -2.6f);
        }
    }

    /// <summary>Schlussbild: Zelle mit den Gestrandeten, Bettler, Grenze mit beiden Welten, reiche Seite. Danach geht es zurück zur Zelle.</summary>
    void TourCarPlanet()
    {
        Vector3 floor = CarFloor;
        float whole = cfg.finalTour,
            q = whole <= 0 ? 0 : Mathf.Repeat(courtClock / whole, 1) * 4;
        int from = Whole(q) % 4;
        float slide = Smooth01(Sat((q - Whole(q) - .55f) / .45f));
        (Vector3 focus, Vector3 offset) Shot(int i) =>
            i switch
            {
                1 => (floor + BeggarAt + Vector3.up * 1.1f, new Vector3(2.4f, 1.6f, -7.2f)),
                2 => (floor + new Vector3(BorderX, 2.6f, GateZ + 3), new Vector3(-3.5f, 7.5f, -19)),
                3 => (floor + new Vector3(BorderX + 9, 2, 9), new Vector3(-1.5f, 3.6f, -13)),
                _ => (Vector3.Lerp(podCentre, RiderGround(0), .55f), new Vector3(.5f * cfg.finalDistance, 2.2f, -.8f * cfg.finalDistance)),
            };
        var a = Shot(from);
        var b = Shot((from + 1) % 4);
        // Weicher Übergang von der letzten Einstellung der Bergung
        var last = RescueShot(BeatEnd);
        float settle = Smooth01(courtClock / 1.6f);
        ChapterView(
            ExtraView.GroundView,
            Vector3.Lerp(last.focus, Vector3.Lerp(a.focus, b.focus, slide), settle),
            Vector3.Lerp(last.offset, Vector3.Lerp(a.offset, b.offset, slide), settle),
            1,
            .2f * impactStrength
        );
    }
}
