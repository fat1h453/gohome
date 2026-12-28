using UnityEngine;

// KI-PLAN 20: Der Autoplanet. Autos, Motorräder und Propellerflugzeuge leben hier, ihre Lampen sind Augen. Links der Grenze
// liegt der arme Schrottplatz mit dem Einschlagkrater, rechts die reiche Stadt.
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
        model switch
        {
            "junkCar" => new LiveBody(.55f, .76f, 1.78f, 1),
            "junkVan" => new LiveBody(.6f, .97f, 2.03f, 1.05f),
            "littleCar" => new LiveBody(.55f, .74f, 1.92f, .95f),
            "bigRig" => new LiveBody(.76f, 1.24f, 3.02f, 1.25f),
            "motorBike" => new LiveBody(0, 1.02f, .72f, .95f),
            "rideToy" => new LiveBody(.109f, .27f, .42f, .3f),
            "junkPlane" => new LiveBody(0, 1.02f, 1.98f, 1.6f),
            "jetPlane" => new LiveBody(0, 1.02f, 2.36f, 1.45f),
            _ => new LiveBody(.6f, .6f, 2.1f, .86f), // Sportwagen
        };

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
        bool rich = Whole(courtClock) % 2 == 0;
        Cue(ExtraSound.CarHorn, rich ? "sportMotor" : "carHorn", CarFloor + new Vector3(rich ? BorderX + 6 : -4, 1, 4));
    }

    /// <summary>
    /// Ein lebendiges Fahrzeug. mood -1 = traurig, 1 = stolz. Die Augen folgen look, blinzeln und bleiben im Scheinwerfer.
    /// </summary>
    void DrawLiveCar(string model, Vector3 at, float turn, float mood, int seed, Vector3 look, float hop = 0)
    {
        float size = cfg.vehicleScale,
            breath = cfg.carBreath * Sin(clock * (mood < 0 ? 9 : 2.4f) + seed * 1.7f);
        Matrix4x4 body = Matrix4x4.TRS(
            at + Vector3.up * hop,
            Quaternion.Euler(mood < 0 ? 1.2f * breath : 0, turn, 1.6f * breath),
            new Vector3(size, size * (1 + .02f * breath), size)
        );
        parent = body;
        Put(model, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        LiveBody shape = BodyOf(model);
        float beat = Mathf.Repeat(clock * .27f + Scatter(seed), 1),
            blink = Sat(Abs(beat - .5f) * 60),
            eyes = shape.size * cfg.carEyes;
        for (int s = shape.eye.x == 0 ? 1 : -1; s <= 1; s += 2)
        {
            var place = new Vector3(s * shape.eye.x, shape.eye.y, shape.eye.z);
            Vector3 aim = body.inverse.MultiplyPoint3x4(look) - place;
            float side = Mathf.Clamp(Mathf.Atan2(aim.x, Max(.1f, aim.z)) * Mathf.Rad2Deg, -34, 34),
                high = Mathf.Clamp(Mathf.Atan2(aim.y, Max(.4f, Dist(aim.x, aim.z))) * Mathf.Rad2Deg, -22, 26);
            parent = body * Matrix4x4.TRS(place, Quaternion.Euler(-high, side, 0), new Vector3(eyes, eyes * Max(.08f, blink), eyes));
            Put("carEye", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            // Traurige Lider hängen außen, stolze sinken lässig
            float slant = shape.eye.x == 0 ? 0 : s * mood * 20,
                droop = mood < 0 ? .02f : .05f;
            parent = body * Matrix4x4.TRS(place + Vector3.up * (-droop * eyes), Quaternion.Euler(mood < 0 ? 8 : 16, 0, slant), Vector3.one * eyes);
            Put("carLid", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        if (model == "junkPlane")
        {
            parent = body * Matrix4x4.TRS(new Vector3(0, .95f, 1.88f), Quaternion.Euler(0, 0, 25 * Sin(clock * 3 + seed)), Vector3.one);
            Put("planeProp", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }

    /// <summary>Bettelndes Auto am Straßenrand: Auf der Motorhaube steht der Becher mit Münzen.</summary>
    void DrawBeggar(string model, Vector3 at, float turn, int seed, Vector3 look)
    {
        float plea = Mathf.Repeat(clock * .4f + .37f * seed, 1),
            hop = .1f * Max(0, Sin(plea * 12.566f)) * Sat((.5f - plea) * 9) * cfg.begHop;
        DrawLiveCar(model, at, turn, -1, seed, look, hop);
        Vector3 bonnet = model switch
        {
            "junkVan" => new Vector3(.2f, 1.2f, 1.72f),
            "motorBike" => new Vector3(0, 1.13f, .16f),
            "junkPlane" => new Vector3(0, 1.41f, .95f),
            _ => new Vector3(.12f, .935f, 1.2f),
        };
        Vector3 cup = at + Quaternion.Euler(0, turn, 0) * (bonnet * cfg.vehicleScale) + Vector3.up * (hop * 1.6f);
        ExtraPiece("coinCup", cup, Quaternion.Euler(6 * Sin(clock * 14) * Sat(hop * 20), 40 * seed, 0), Vector3.one * (cfg.cupSize * cfg.vehicleScale));
        DrawGlow(cup + Vector3.up * .3f * cfg.cupSize, .5f, .3f + .3f * Sat(Sin(clock * 3 + seed)), new Color(1, .8f, .25f));
    }

    static readonly string[] RichCars = { "sportCar", "superCar", "luxCar" };

    void DrawCarPlanet()
    {
        Vector3 floor = CarFloor,
            me = podCentre;
        bool hit = courtScene > DescentScene;
        ExtraPiece("motorLand", floor + Vector3.down * .16f, Quaternion.identity, Vector3.one);
        ExtraPiece("scrapField", floor + new Vector3(BorderX - 31, .02f, 20), Quaternion.identity, Vector3.one);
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
        DrawScrapyard(floor);
        DrawPoorFolk(floor, me);
        DrawBorder(floor);
        DrawRichFolk(floor);
        if (courtScene == SkidScene)
            TrailFX(ExtraFX.DustFx, podCentre - Vector3.up * PodScale, Vector3.up * 2, Color.white, 3, .65f);
    }

    void DrawScrapyard(Vector3 floor)
    {
        for (int i = 0; i < Whole(cfg.heapCount); i++)
        {
            Vector3 at = i switch
            {
                0 => new Vector3(-11.5f, 0, 11),
                1 => new Vector3(-22, 0, 18),
                2 => new Vector3(6.5f, 0, 24),
                3 => new Vector3(-4, 0, 30),
                _ => new Vector3(-17 - 6.5f * (i - 4), 0, 5 + 12 * Scatter(i)),
            };
            ExtraPiece("scrapHeap", floor + at, Quaternion.Euler(0, 71 * i, 0), Vector3.one * (cfg.heapSize * (1 + .4f * Scatter(i + 5))));
        }
        // Der Bagger wühlt im Haufen
        float dig = clock * cfg.diggerPace,
            swing = 26 * Sin(dig * .7f);
        Vector3 digger = floor + new Vector3(-14.5f, 0, 4.6f);
        ExtraPiece("digBase", digger, Quaternion.Euler(0, 40 + swing, 0), Vector3.one);
        ExtraPiece(
            "digArm",
            digger + Quaternion.Euler(0, 40 + swing, 0) * new Vector3(.35f, 1.7f, .9f),
            Quaternion.Euler(0, 40 + swing, 0) * Quaternion.Euler(9 + 13 * Sin(dig), 0, 0),
            Vector3.one
        );
        // Der Kranwagen hebt ein Wrack
        Vector3 crane = floor + new Vector3(5.5f, 0, 16);
        float slew = -52 + 24 * Sin(clock * cfg.cranePace * .5f),
            pull = 4.2f + 1.5f * Sin(clock * cfg.cranePace);
        ExtraPiece("craneBase", crane, Quaternion.Euler(0, -28, 0), Vector3.one);
        Quaternion boom = Quaternion.Euler(-50, slew, 0);
        Vector3 joint = crane + new Vector3(0, 2.4f, 0),
            tip = joint + boom * new Vector3(0, 0, 11),
            hook = tip + Vector3.down * pull;
        ExtraPiece("craneBoom", joint, boom, Vector3.one);
        Bar("ashRail", tip, hook, .05f);
        ExtraPiece("craneClaw", hook, Quaternion.Euler(0, 30 * Sin(clock), 0), Vector3.one);
        ExtraPiece(
            "junkCar",
            hook + Vector3.down * 2.2f,
            Quaternion.Euler(9, slew + 60 + 20 * Sin(clock * .6f), 12 * Sin(clock * .8f)),
            Vector3.one * .9f
        );
    }

    void DrawPoorFolk(Vector3 floor, Vector3 me)
    {
        // Bettler an der Straße, vorne im Bild
        for (int i = 0; i < Whole(cfg.beggarCount); i++)
        {
            string model = (i % 4) switch { 1 => "junkVan", 2 => "motorBike", 3 => "junkPlane", _ => "junkCar" };
            Vector3 at = i switch
            {
                0 => new Vector3(-6.2f, 0, 1.2f),
                1 => new Vector3(6.8f, 0, 3.4f),
                2 => new Vector3(-3.7f, 0, 5.4f),
                3 => new Vector3(-9.5f, 0, 5.4f),
                _ => new Vector3(BorderX - 3.2f, 0, GateZ - 5 - 4.6f * (i - 4)),
            };
            if (i > 0 && i < 4)
                at += new Vector3(0, 0, .6f * Scatter(i));
            at += i % 4 == 2 ? new Vector3(cfg.bikeSetX, cfg.bikeSetY, cfg.bikeSetZ) : Vector3.zero;
            float turn = i >= 4 ? 90 : 180 - 24 * Mathf.Clamp(at.x / 6, -1.4f, 1.4f) * -1;
            // Alle schauen abwechselnd zur Zelle und zur Kamera
            Vector3 look = Sin(clock * .5f + i) > 0 ? me : new Vector3(cx, cy, cz);
            DrawBeggar(model, floor + at, turn, i, look);
            if (i == 0)
                ExtraPiece("begBoard", floor + at + new Vector3(1.5f, 0, -.9f), Quaternion.Euler(0, 170, 0), Vector3.one * cfg.vehicleScale);
        }
        PoorRow("junkCar", Whole(cfg.carCount), 0, floor + new Vector3(cfg.carSetX, cfg.carSetY, cfg.carSetZ), me);
        PoorRow("bigRig", Whole(cfg.truckCount), 1, floor + new Vector3(cfg.truckSetX, cfg.truckSetY, cfg.truckSetZ), me);
        PoorRow("motorBike", Whole(cfg.bikeCount), 2, floor + new Vector3(cfg.bikeSetX, cfg.bikeSetY, cfg.bikeSetZ), me);
        PoorRow("rideToy", Whole(cfg.toyCount), 3, floor + new Vector3(cfg.toySetX, cfg.toySetY, cfg.toySetZ), me);
        // Eine Rostlaube versucht es immer wieder an der Grenze
        float q = Mathf.Repeat(clock / Max(4, cfg.borderTry), 1);
        float drive = q < .3f ? Smooth01(q / .3f) : q < .62f ? 1 : 1 - Smooth01((q - .62f) / .3f),
            turnBack = q < .62f ? 0 : 180 * Smooth01((q - .62f) / .1f) - 180 * Smooth01((q - .94f) / .06f);
        Vector3 car = floor + new Vector3(Lerp(BorderX - 13, BorderX - 4.4f, drive), 0, GateZ);
        DrawLiveCar("littleCar", car, 90 + turnBack, -1, 77, floor + new Vector3(BorderX + 10, 2, GateZ), q > .32f && q < .6f ? .05f * Abs(Sin(clock * 11)) : 0);
    }

    void PoorRow(string model, int count, int family, Vector3 origin, Vector3 me)
    {
        for (int i = 0; i < count; i++)
        {
            float gap = Max(3.4f * cfg.vehicleScale, cfg.vehicleGap);
            string kind = family == 0 && i % 3 == 1 ? "junkVan" : family == 0 && i % 5 == 4 ? "junkPlane" : model;
            var at = new Vector3(
                -13 + (i * 2.1f + family * .8f) * gap * .55f - 1.5f * family,
                0,
                13.5f + 4.6f * family + 2.4f * Scatter(i + 9 * family)
            );
            if (family == 3)
                at = new Vector3(-1.6f + 3.4f * i, 0, 6.2f + .8f * i);
            if (at.x > BorderX - 3)
                at.x = BorderX - 3 - 2 * Scatter(i);
            DrawLiveCar(kind, origin + at, 180 + 70 * (Scatter(i + 31 * family) - .5f), -.8f, 10 + i + 9 * family, me);
        }
    }

    void DrawBorder(Vector3 floor)
    {
        for (int i = -4; i < 9; i++)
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
        DrawLiveCar("superCar", floor + new Vector3(BorderX + 3.4f, 0, GateZ), -90, 1, 55, floor + new Vector3(BorderX - 5, 1, GateZ));
    }

    void DrawRichFolk(Vector3 floor)
    {
        int towers = Whole(cfg.glassTowers);
        for (int i = 0; i < towers; i++)
        {
            var at = new Vector3(BorderX + 9 + 9.5f * (i % 4), 0, 38 + 9 * (i / 4) - 3 * (i % 3));
            float size = .9f + .55f * Scatter(i + 60);
            ExtraPiece(i % 3 == 0 ? "richTowerA" : i % 3 == 1 ? "richTowerB" : "richTowerC", floor + at, Quaternion.Euler(0, 20 * i, 0), new Vector3(1, size, 1));
        }
        ExtraPiece("fuelPalace", floor + new Vector3(BorderX + 23, 0, 16), Quaternion.Euler(0, 200, 0), Vector3.one);
        float road = BorderX + 15.8f;
        int count = Whole(cfg.richCount);
        for (int i = 0; i < count; i++)
        {
            // Zwei Fahrspuren, die Sportwagen kreisen ohne Pause
            bool up = i % 2 == 0;
            float z = Mathf.Repeat(i * 13.7f + clock * cfg.richPace * (up ? 1 : 1.25f), 66) - 14;
            Vector3 at = floor + new Vector3(road + (up ? 1.6f : -1.6f), .06f, up ? z : 38 - z);
            DrawLiveCar(RichCars[i % 3], at, up ? 0 : 180, 1, 100 + i, at + new Vector3(0, .5f, up ? 20 : -20));
        }
        // Am Rand glänzen geparkte Wagen und ein Privatjet
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = floor + new Vector3(BorderX + 6.6f, .06f, 1.5f + 4.4f * i + (i > 0 ? 6 : 0));
            DrawLiveCar(RichCars[(i + 1) % 3], at, 205, 1, 130 + i, new Vector3(cx, cy, cz));
            float glint = Sat(Sin(clock * 1.7f + i * 2) * 4 - 3);
            DrawGlow(at + new Vector3(-.5f, 1.2f, -.6f), 1.6f * glint, 1.1f * glint, Color.white);
        }
        DrawLiveCar("jetPlane", floor + new Vector3(BorderX + 24, .06f, 5), 215, 1, 140, new Vector3(cx, cy, cz));
    }

    /// <summary>Schlussbild: Krater, Bettler, Grenze mit beiden Welten, reiche Seite. Danach geht es zurück zum Krater.</summary>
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
                1 => (floor + new Vector3(-5, 1.2f, 3), new Vector3(3.4f, 1.6f, -7.2f)),
                2 => (floor + new Vector3(BorderX, 2.6f, GateZ + 3), new Vector3(-3.5f, 7.5f, -19)),
                3 => (floor + new Vector3(BorderX + 9, 2, 9), new Vector3(-1.5f, 3.6f, -13)),
                _ => (podCentre + Vector3.down * .5f, new Vector3(-.8f, 3.8f, -cfg.finalDistance)),
            };
        var a = Shot(from);
        var b = Shot((from + 1) % 4);
        ChapterView(
            ExtraView.GroundView,
            Vector3.Lerp(a.focus, b.focus, slide),
            Vector3.Lerp(a.offset, b.offset, slide),
            1,
            .2f * impactStrength
        );
    }
}
