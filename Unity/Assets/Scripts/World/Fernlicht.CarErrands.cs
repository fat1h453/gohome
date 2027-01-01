using System.Collections.Generic;
using UnityEngine;

// Alltag der reichen Fahrzeuge: Sie kreisen auf dem Boulevard, biegen zu zufälligen Zielen ab (Tiefgarage, Villa,
// Appartement, Benzincafé, Boxenstopp, Waschstraße, Spiegel, Villa-Garage, Flughafen, Arenastraße, Buchten am Hub, dazu
// Tankstelle, Espressobar, Hüte, Fotostand, Aussicht, Karussell, Fußball), bleiben eine Weile und suchen sich dann ein
// anderes Ziel: je nach Typ (Geschäft, Einkauf, Familie, Angeber), leerem Tank und Schmutz, nie eines der letzten drei und
// möglichst vor Ablauf einer ganzen Runde. Unterwegs unterhalten sie sich. Ein
// Düsenflugzeug hebt von der Bahn ab, dreht eine Runde und landet. Orte in Stadtmaßen wie in Story/Fernlicht.City.cs,
// Modelle: Blender/build_errands.py. Reine Kulisse ohne Spielregeln und ohne Rand-Aufrufe.
// Regler: Debug-Seite "Car Life".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float errandCars = 12;
        public float errandGarage = 1; // Gewichte der Ziele, 0 = nie
        public float errandVilla = 1;
        public float errandFlat = 1;
        public float errandCafe = 1;
        public float errandCare = 1;
        public float errandWash = 1;
        public float errandMirror = .5f; // je Spiegel
        public float errandHome = 1; // Villa-Garage hinter dem Aufzug
        public float errandAir = 1;
        public float errandArena = 1;
        public float errandHub = .6f; // je freie Bucht am Hub
        public float errandYield = 6; // s, die Querverkehr höchstens an der Allee wartet
        public float errandCruise = 70; // Fahrstrecke, bevor es wieder irgendwo abbiegt
        public float carLean = 0; // Grad, so weit neigen Gefühle den Rumpf
        public float carSlopeMost = 16; // Grad
        public float carSlopeRate = 40; // Grad je Sekunde
        public float errandPose = 6; // s vor dem Spiegel
        public float errandStay = 9; // s am Ziel
        public float errandDrive = 7; // m/s
        public float errandLift = 1.6f;
        public float errandFly = 22;
        public float errandChat = 6; // s zwischen zwei Sätzen
        public float errandChatVolume = .5f;
        public float errandSounds = .5f; // Aufzug, Trinken, Pflege
    }

    const int GoalGarage = 0, GoalVilla = 1, GoalFlat = 2, GoalCafe = 3, GoalCare = 4, GoalWash = 5, GoalMirror = 6, GoalHome = 12, GoalAir = 13, GoalArena = 14, GoalHub = 15,
        GoalPumpA = 19, GoalPumpB = 20, GoalCoffee = 21, GoalHats = 22, GoalPhoto = 23, GoalView = 24, GoalRide = 25, GoalMatch = 26, GoalCount = 27;
    const int MaxErrands = 12;
    static readonly string[] GoalNames = { "Garage", "Villa", "Apartment", "Cafe", "Pit stop", "Car wash", "Mirror 1", "Mirror 2", "Mirror 3", "Mirror 4", "Mirror 5", "Mirror 6", "Villa garage", "Airport", "Arena road", "Hub bay 1", "Hub bay 2", "Hub bay 3", "Hub bay 4", "Pump 1", "Pump 2", "Espresso bar", "Hat boutique", "Photo stand", "Viewpoint", "Carousel", "Kids football" };

    readonly float[] errandTilt = new float[64],
        errandTiltAt = new float[64];

    // Die sechs Spiegel: Seite (x) und Höhe entlang der Straße (y). Rechts stehen die ersten drei
    static readonly Vector2[] MirrorSpots =
    {
        new Vector2(1, 54),
        new Vector2(1, 130),
        new Vector2(1, 150),
        new Vector2(-1, 72),
        new Vector2(-1, 126),
        new Vector2(-1, 156),
    };

    const float MirrorSide = 13.8f, MirrorStop = 10; // Spiegel und Halteplatz davor, Abstand zur Straßenmitte

    const float LaneSide = 3.5f, LaneFrom = 20, LaneTo = 165;
    static float LaneStraight => LaneTo - LaneFrom;
    static float LaneBend => Mathf.PI * LaneSide;
    static float LaneRound => 2 * (LaneStraight + LaneBend);

    readonly struct Leg
    {
        public readonly Vector3 to; // a, Höhe, c in Stadtmaßen
        public readonly bool back; // rückwärts

        public Leg(float a, float c, float high = 0, bool back = false) => (to, this.back) = (new Vector3(a, high, c), back);
    }

    // Hinweg beginnt auf der Fahrspur, der Rückweg endet wieder auf ihr. Rechts geht es stadteinwärts, links zurück.
    // Am Hub wird nur nach rechts abgebogen: von der rechten Spur nach Osten, von der linken nach Westen
    Leg[][] GoalIn,
        GoalOut;
    float goalsFor = -1; // Breite und Hubgröße, für die die Wege gelten

    static readonly Vector2 VillaAt = new Vector2(36.4f, 112),
        CareSpot = new Vector2(-32, 140);

    float FlatA => 45.2f + RowShift; // Aufzug am Appartement

    static Leg[] Way(params Leg[][] parts)
    {
        var way = new List<Leg>();
        foreach (Leg[] part in parts)
            way.AddRange(part);
        return way.ToArray();
    }

    static Leg[] One(params Leg[] legs) => legs;

    void BuildGoals()
    {
        float print = RowShift + 100 * HubScale;
        if (GoalIn != null && print == goalsFor)
            return;
        goalsFor = print;
        float flat = FlatA,
            low = HubAt(83), // die freien Buchten
            high = HubAt(109.5f),
            arena = -88 - RowShift;
        Leg[] east = One(new Leg(3.5f, 91), new Leg(4.6f, 93), new Leg(6.6f, 93.8f)), // von der Allee
            west = One(new Leg(-3.5f, 101), new Leg(-4.6f, 99), new Leg(-6.6f, 98.2f)),
            eastUp = Way(east, One(new Leg(20.5f, 93.8f), new Leg(23.2f, 95), new Leg(24.2f, 97.5f))), // in die Aufzugstraße
            westUp = Way(west, One(new Leg(-17, 98.2f), new Leg(-19, 99), new Leg(-19.8f, 101.5f))), // in die Flughafenstraße
            eastBack = One(new Leg(11.5f, 98.2f), new Leg(6.6f, 98.6f), new Leg(3.5f, 102.5f)), // zurück auf die Allee
            westBack = One(new Leg(-11.5f, 93.8f), new Leg(-6.6f, 93.4f), new Leg(-3.5f, 89.5f)),
            eastDown = Way(One(new Leg(19.8f, 100.5f), new Leg(18.8f, 98.8f), new Leg(16.5f, 98.2f)), eastBack),
            westDown = Way(One(new Leg(-24.2f, 96.8f), new Leg(-23.2f, 94.6f), new Leg(-20.5f, 93.8f)), westBack),
            toPumps = One(new Leg(3.5f, 53.5f), new Leg(4.8f, 56.4f), new Leg(7.2f, 58.2f), new Leg(10, 58.8f)),
            fromPumps = One(new Leg(11, 71.3f), new Leg(6.4f, 72.2f), new Leg(4.2f, 74), new Leg(3.5f, 77)),
            toShops = One(new Leg(-3.5f, 49), new Leg(-4.6f, 46), new Leg(-7, 43.6f), new Leg(-10, 42.6f), new Leg(-26.5f, 42.6f), new Leg(-29, 41.6f), new Leg(-30.4f, 39.4f)),
            fromShops = One(new Leg(-30.5f, 14.5f), new Leg(-29.7f, 12.3f), new Leg(-28, 11.4f), new Leg(-26.3f, 12.3f), new Leg(-25.5f, 14.5f), new Leg(-25.5f, 33.5f),
                new Leg(-24.6f, 35.8f), new Leg(-22.4f, 36.6f), new Leg(-8, 36.6f), new Leg(-5, 35.2f), new Leg(-3.5f, 32));
        GoalIn = new[]
        {
            One(new Leg(-10.6f, 63.45f), new Leg(-17, 63.45f, -2.2f), new Leg(-23.6f, 63.45f, -3.2f), new Leg(-27, 62.6f, -3.2f), new Leg(-27, 56, -3.2f), new Leg(-19.2f, 56, -3.2f)),
            Way(eastUp, One(new Leg(24.2f, 109.5f), new Leg(25.6f, 111.4f), new Leg(29, 112), new Leg(33.2f, 112, .32f), new Leg(33.2f, 112, 3.55f), new Leg(39.5f, 112, 3.55f))),
            Way(eastUp, One(new Leg(24.2f, 121.8f), new Leg(25.6f, 124), new Leg(28.5f, 124.6f), new Leg(flat - 4.5f, 124.6f), new Leg(flat, 124.6f, .32f), new Leg(flat, 124.6f, 3.55f), new Leg(flat + 5.3f, 124.6f, 3.55f))),
            One(new Leg(-12.67f, 148)),
            Way(westUp, One(new Leg(-19.8f, 137), new Leg(-21, 139.3f), new Leg(-24, CareSpot.y), new Leg(CareSpot.x, CareSpot.y))),
            One(new Leg(-3.6f, 42), new Leg(-9, 38), new Leg(-16, 34), new Leg(-18, 30), new Leg(-18, 24)),
            MirrorIn(0), MirrorIn(1), MirrorIn(2), MirrorIn(3), MirrorIn(4), MirrorIn(5),
            Way(eastUp, One(new Leg(24.2f, 176), new Leg(25.5f, 180.5f), new Leg(30, 184), new Leg(37, 186.5f), new Leg(40.5f, 190), new Leg(40.5f, 199.5f))),
            Way(westUp, One(new Leg(-19.8f, 250), new Leg(-20, 262))),
            Way(west, One(new Leg(arena, 98.2f))),
            Way(east, One(new Leg(17.5f, 93.8f), new Leg(19.3f, 92.9f), new Leg(19.8f, 91), new Leg(19.8f, low + 2), new Leg(18.6f, low + .4f), new Leg(BaySide, low))),
            Way(eastUp, One(new Leg(24.2f, high - 3), new Leg(22.8f, high - .6f), new Leg(20, high), new Leg(BaySide, high))),
            Way(west, One(new Leg(-21, 98.2f), new Leg(-23.4f, 97.2f), new Leg(-24.2f, 95), new Leg(-24.2f, low + 3), new Leg(-22.8f, low + .6f), new Leg(-20, low), new Leg(-BaySide, low))),
            Way(westUp, One(new Leg(-19.8f, high - 2), new Leg(-18.6f, high - .4f), new Leg(-BaySide, high))),
            Way(toPumps, One(new Leg(27, 58.8f), new Leg(29.6f, 59.4f), new Leg(31.2f, 61), new Leg(31.6f, 63), new Leg(31.6f, 64.5f))),
            Way(toPumps, One(new Leg(24, 58.8f), new Leg(28, 57.4f), new Leg(34.5f, 57), new Leg(37, 58.2f), new Leg(37.8f, 60.6f), new Leg(37.8f, 64.5f))),
            Way(toShops, One(new Leg(-30.5f, 37), new Leg(-30.5f, CoffeeSpot.y))),
            Way(toShops, One(new Leg(-30.5f, HatSpot.y))),
            Way(east, One(new Leg(34, 93.8f), new Leg(37.4f, 93.1f), new Leg(39.5f, 91.2f), new Leg(40.1f, 88.6f), new Leg(40.1f, 83), new Leg(39.3f, 80.8f), new Leg(37.4f, 79.7f), new Leg(35.5f, 79.5f))),
            Way(eastUp, One(new Leg(24.2f, 154.2f), new Leg(25.2f, 157), new Leg(27.4f, 158.4f), new Leg(31.2f, 158.8f), new Leg(33.2f, 159.8f), new Leg(34, 162.4f), new Leg(34, 169.6f, 1.5f), new Leg(34, 175, 1.5f))),
            Way(eastUp, One(new Leg(24.2f, 127.4f), new Leg(25.1f, 130), new Leg(27.4f, 131.4f), new Leg(29.6f, 132.4f), new Leg(30.6f, 134.2f), new Leg(30.6f, 136))),
            Way(westUp, One(new Leg(-19.8f, 223.6f), new Leg(-20.7f, 226.8f), new Leg(-23.2f, 228.7f), new Leg(-26, 228.4f), new Leg(-28.1f, 226.6f), new Leg(-28.7f, 223.8f), new Leg(-28.7f, 220))),
        };
        GoalOut = new[]
        {
            One(new Leg(-27, 56, -3.2f, true), new Leg(-27, 66.45f, -3.2f), new Leg(-23.6f, 66.45f, -3.2f), new Leg(-17, 66.45f, -2.2f), new Leg(-10.6f, 66.45f), new Leg(-LaneSide, 66.45f)),
            Way(One(new Leg(33.2f, 112, 3.55f, true), new Leg(33.2f, 112, .32f, true), new Leg(29, 112, 0, true), new Leg(19.8f, 112, 0, true)), eastDown),
            Way(One(new Leg(flat, 124.6f, 3.55f, true), new Leg(flat, 124.6f, .32f, true), new Leg(flat - 4.5f, 124.6f, 0, true), new Leg(19.8f, 124.6f, 0, true)), eastDown),
            One(new Leg(-LaneSide, 148, 0, true)),
            Way(One(new Leg(-24.2f, CareSpot.y, 0, true)), westDown),
            One(new Leg(-18, 18), new Leg(-13, 19), new Leg(-LaneSide, 22)),
            MirrorOut(0), MirrorOut(1), MirrorOut(2), MirrorOut(3), MirrorOut(4), MirrorOut(5),
            Way(One(new Leg(40.5f, 189.5f, 0, true), new Leg(38, 187, 0, true), new Leg(31, 184.4f, 0, true), new Leg(20.5f, 182.4f, 0, true), new Leg(19.8f, 178)), eastDown),
            Way(One(new Leg(-20, 268), new Leg(-21.4f, 270.6f), new Leg(-23.6f, 270.6f), new Leg(-25, 268), new Leg(-24.6f, 256), new Leg(-24.2f, 250)), westDown),
            Way(One(new Leg(arena - 1.4f, 97.5f), new Leg(arena - 2, 96), new Leg(arena - 1.4f, 94.5f), new Leg(arena, 93.8f)), westBack),
            Way(One(new Leg(24.2f, low, 0, true), new Leg(24.2f, 95), new Leg(23.2f, 97.4f), new Leg(20.5f, 98.2f)), eastBack),
            Way(One(new Leg(19.8f, high, 0, true)), eastDown),
            Way(One(new Leg(-19.8f, low, 0, true), new Leg(-19.8f, 91.5f), new Leg(-18.8f, 93.2f), new Leg(-16.5f, 93.8f)), westBack),
            Way(One(new Leg(-24.2f, high, 0, true)), westDown),
            Way(One(new Leg(31.6f, 68.5f), new Leg(30.9f, 70.6f), new Leg(29, 71.3f)), fromPumps),
            Way(One(new Leg(37.8f, 68.5f), new Leg(37, 70.9f), new Leg(34.8f, 71.7f), new Leg(29, 71.4f)), fromPumps),
            fromShops,
            fromShops,
            Way(One(new Leg(33, 79.5f), new Leg(31.3f, 80.5f), new Leg(30.7f, 82.8f), new Leg(30.7f, 94.6f), new Leg(29.8f, 97.1f), new Leg(27.4f, 98.2f)), eastBack),
            Way(One(new Leg(34, 169.6f, 1.5f, true), new Leg(34, 162.4f, 0, true), new Leg(33.2f, 159.8f, 0, true), new Leg(31.2f, 158.8f, 0, true), new Leg(27.4f, 158.4f, 0, true), new Leg(20.5f, 157.6f, 0, true), new Leg(19.8f, 153)), eastDown),
            Way(One(new Leg(30.6f, 138), new Leg(29.7f, 140.1f), new Leg(27.4f, 141), new Leg(22.8f, 141), new Leg(20.6f, 140), new Leg(19.8f, 137.4f)), eastDown),
            Way(One(new Leg(-28.7f, 213.6f), new Leg(-27.8f, 211), new Leg(-25.6f, 209.2f), new Leg(-24.2f, 206.6f)), westDown),
        };
    }

    // Vorwärts in einem Bogen vor den Spiegel und vorwärts wieder weg, in Fahrtrichtung der jeweiligen Spur
    static Leg[] MirrorIn(int i)
    {
        float s = MirrorSpots[i].x, c = MirrorSpots[i].y;
        return new[] { new Leg(3.6f * s, c - 8 * s), new Leg(6 * s, c - 2 * s), new Leg(8 * s, c), new Leg(MirrorStop * s, c) };
    }

    static Leg[] MirrorOut(int i)
    {
        float s = MirrorSpots[i].x, c = MirrorSpots[i].y;
        return new[] { new Leg(9 * s, c + 4 * s), new Leg(6 * s, c + 8 * s), new Leg(LaneSide * s, c + 11 * s) };
    }

    static bool IsMirror(int goal) => goal >= GoalMirror && goal < GoalHome;

    class Errand
    {
        public string model;
        public float round; // Weg auf der Rundfahrt
        public Vector3 at; // a, Höhe, c
        public float turn;
        public int goal = -1;
        public int phase; // 0 = Spur, 1 = hin, 2 = bleibt, 3 = zurück
        public int leg;
        public int last = -1; // eben besuchtes Ziel, kommt nicht gleich wieder dran
        public int before = -1, // die beiden Ziele davor
            older = -1;
        public int kind; // KindBusiness …, siehe World/Fernlicht.CityKids.cs
        public int hat; // aus der Boutique, 0 = keiner
        public float fuel = 1, // Tank, 0 = leer
            dirt, // 1 = reif für die Waschstraße
            driven, // m auf der Rundfahrt seit dem letzten Halt
            stayed; // s am Ziel
        public bool served; // der Tankwart ist fertig
        public string kid; // Modell des Kindes, null = keins
        public Vector3 kidAt;
        public float kidTurn, kidTalks;
        public readonly List<Vector3> trail = new List<Vector3>(); // gefahrene Spur für das Kind
        public float cruise; // Strecke, die er noch fährt, bevor er ein Ziel sucht
        public float stay, held, chat, talking;
        public float pace; // Tempo (m/s)
        public float flair; // s, die der Wagen noch sprintet, siehe World/Fernlicht.HardBraking.cs
        public bool lifting, skids, merging;
        public bool clear; // hat die Spur der Parade schon freigegeben bekommen
        public float push; // s, die er trotz Gegenverkehr weiterrollt, damit niemand hängen bleibt
    }

    readonly List<Errand> errands = new List<Errand>();
    readonly int[] errandVisits = new int[GoalCount];
    int errandDraws; // Zähler der Zufallswahl, ohne die Zufallsfolge des Spiels
    float flyClock;

    float GoalWeight(int goal) =>
        goal == GoalGarage ? cfg.errandGarage
        : goal == GoalVilla ? cfg.errandVilla
        : goal == GoalFlat ? cfg.errandFlat
        : goal == GoalCafe ? cfg.errandCafe
        : goal == GoalCare ? cfg.errandCare
        : goal == GoalWash ? cfg.errandWash
        : goal == GoalHome ? cfg.errandHome
        : goal == GoalAir ? cfg.errandAir
        : goal == GoalArena ? cfg.errandArena
        : IsPump(goal) ? cfg.goPump
        : goal == GoalCoffee ? cfg.goCoffee
        : goal == GoalHats ? cfg.goHats
        : goal == GoalPhoto ? cfg.goPhoto
        : goal == GoalView ? cfg.goView
        : goal == GoalRide ? cfg.goRide
        : goal == GoalMatch ? cfg.goMatch
        : goal >= GoalHub ? cfg.errandHub
        : cfg.errandMirror;

    /// <summary>So lange bleibt ein Wagen am Ziel. An den Säulen entscheidet der Tankwart.</summary>
    float GoalStay(int goal) =>
        IsMirror(goal) ? cfg.errandPose
        : goal == GoalCoffee ? cfg.stayCoffee
        : goal == GoalHats ? cfg.stayHats
        : goal == GoalPhoto ? cfg.stayPhoto
        : goal == GoalView ? cfg.stayView
        : goal == GoalRide ? cfg.stayRide
        : goal == GoalMatch ? cfg.stayMatch
        : IsPump(goal) ? 1
        : cfg.errandStay;

    static (Vector3 at, float turn) Lane(float round)
    {
        float s = Mathf.Repeat(round, LaneRound);
        if (s < LaneStraight)
            return (new Vector3(LaneSide, 0, LaneFrom + s), 0);
        s -= LaneStraight;
        if (s < LaneBend)
        {
            float a = s / LaneSide;
            return (new Vector3(LaneSide * Cos(a), 0, LaneTo + LaneSide * Sin(a)), -a * Mathf.Rad2Deg);
        }
        s -= LaneBend;
        if (s < LaneStraight)
            return (new Vector3(-LaneSide, 0, LaneTo - s), 180);
        float b = (s - LaneStraight) / LaneSide;
        return (new Vector3(-LaneSide * Cos(b), 0, LaneFrom - LaneSide * Sin(b)), 180 - b * Mathf.Rad2Deg);
    }

    /// <summary>Stelle auf der Rundfahrt neben einem Ziel, rechts oder links.</summary>
    static float LaneAt(bool right, float c) => right ? c - LaneFrom : LaneStraight + LaneBend + LaneTo - c;

    float GoalTurnOff(int goal) => LaneAt(GoalIn[goal][0].to.x > 0, GoalIn[goal][0].to.z);

    float GoalMerge(int goal)
    {
        Leg last = GoalOut[goal][GoalOut[goal].Length - 1];
        return LaneAt(last.to.x > 0, last.to.z);
    }

    void ResetErrands()
    {
        BuildGoals();
        errands.Clear();
        for (int i = 0; i < MaxErrands; i++)
        {
            var e = new Errand { model = RichCars[i % 3], round = LaneRound * i / MaxErrands, chat = 2 + i, pace = cfg.errandDrive, cruise = 6 * i,
                fuel = .3f + .7f * Scatter(i + 60), dirt = .6f * Scatter(i + 80) };
            (e.at, e.turn) = Lane(e.round);
            errands.Add(e);
        }
        dressedFor = -1;
        DressErrands();
        CalmHost();
    }

    int ErrandCount => Mathf.Clamp(Whole(cfg.errandCars), 0, errands.Count);

    /// <summary>
    /// Ein freies Ziel nach Gewicht, Vorliebe und Bedarf. Je Ziel nur ein Wagen. Zuerst kommt infrage, was er noch vor
    /// Ablauf einer Runde erreicht, sonst irgendeines.
    /// </summary>
    int PickGoal(Errand me)
    {
        int goal = PickGoal(me, true);
        return goal >= 0 ? goal : PickGoal(me, false);
    }

    int PickGoal(Errand me, bool soon)
    {
        // Wo gerade das Motorrad gewaschen oder bespiegelt wird, stellt sich niemand dazu
        bool washBusy = showClock >= 0 || (BikeInCity - CityStations[CityWash]).sqrMagnitude < 90,
            liftBusy = !onDeck && (BikeInCity - RopeSpot).sqrMagnitude < 300;
        float sum = 0;
        var weight = new float[GoalCount];
        for (int g = 0; g < GoalCount; g++)
        {
            bool taken = g == me.last || g == me.before || g == me.older || g == GoalWash && washBusy || g == GoalHome && liftBusy || IsPump(g) && BikeAtPumps;
            // Espressobar und Hüte liegen hintereinander an einer Spur
            for (int i = 0; i < ErrandCount && !taken; i++)
                taken = errands[i].goal == g || g is GoalCoffee or GoalHats && errands[i].goal is GoalCoffee or GoalHats;
            if (soon && !taken)
                taken = me.driven + Mathf.Repeat(GoalTurnOff(g) - me.round, LaneRound) > LaneRound - 6;
            weight[g] = taken ? 0 : Max(0, GoalWeight(g)) * Taste(me.kind, g);
            if (IsPump(g))
                weight[g] *= me.fuel < .3f ? 5 : 1.1f - me.fuel;
            if (g == GoalWash)
                weight[g] *= me.dirt > .7f ? 4 : .4f + me.dirt;
            // Was lange nicht besucht wurde, kommt eher dran
            weight[g] /= 1 + errandVisits[g];
            sum += weight[g];
        }
        if (sum <= 0)
            return -1;
        float pick = Scatter(++errandDraws * 7 + 3) * sum;
        for (int g = 0; g < GoalCount; g++)
            if ((pick -= weight[g]) <= 0 && weight[g] > 0)
                return g;
        return -1;
    }

    /// <summary>Knopf "Ziel erzwingen": ein Wagen kurz vor der Abzweigung macht sich auf den Weg.</summary>
    void ForceGoal(int goal)
    {
        if (errands.Count == 0)
            ResetErrands();
        Errand pick = errands.Find(e => e.goal == goal) ?? errands.Find(e => e.phase == 0) ?? errands[0];
        pick.goal = goal;
        pick.phase = 0;
        pick.leg = 0;
        pick.merging = pick.clear = false;
        pick.driven = 0;
        pick.round = GoalTurnOff(goal) - 6;
        (pick.at, pick.turn) = Lane(pick.round);
    }

    /// <summary>Steht vor dem Wagen ein anderer oder das Motorrad? Wer daneben fährt, zählt nicht.</summary>
    bool ErrandBlocked(Errand me, Vector3 way, out bool byBike)
    {
        bool Ahead(Vector3 other, float reach)
        {
            Vector3 gap = other - me.at;
            float ahead = gap.x * way.x + gap.z * way.z,
                aside = Abs(gap.x * way.z - gap.z * way.x);
            return Abs(gap.y) < 2 && ahead > .3f && ahead < reach && aside < 1.9f;
        }
        Vector2 bikeHere = BikeInCity;
        byBike = Ahead(new Vector3(bikeHere.x, bikeAt.y / CityScale, bikeHere.y), 4.5f);
        if (byBike)
            return true;
        for (int i = 0; i < ErrandCount; i++)
            if (errands[i] != me && (Ahead(errands[i].at, 6.2f) || errands[i].kid != null && Ahead(errands[i].kidAt, 4.8f)))
                return true;
        for (int i = 0; i < ParadeCount; i++)
        {
            var (at, _) = Parade(paradeAt[i]);
            if (Ahead(new Vector3(at.x, 0, at.y), 5))
                return true;
        }
        return false;
    }

    /// <summary>Wer quer fährt oder abbiegt, lässt Wagen auf der Längsstraße vor, deren Weg er gleich kreuzt.</summary>
    bool ErrandYields(Errand me, Vector3 way)
    {
        if (Abs(way.x) < .35f)
            return false;
        float mine = Max(me.pace, 2);
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand other = errands[i];
            if (other == me || other.phase == 2 || other.pace < .5f || Abs(other.at.y - me.at.y) > 1.5f || Abs(Cos(other.turn * Mathf.Deg2Rad)) < .95f)
                continue;
            Vector3 gap = other.at - me.at;
            if (gap.sqrMagnitude > 26 * 26 || Abs(gap.x) < 2.3f) // schon auf seiner Spur: weiter, nicht stehen bleiben
                continue;
            float heading = Mathf.Sign(Cos(other.turn * Mathf.Deg2Rad)) * (other.phase == 0 || !GoalBack(other) ? 1 : -1);
            for (float t = .3f; t <= 2.8f; t += .25f)
            {
                float a = gap.x - way.x * mine * t,
                    c = gap.z + heading * other.pace * t - way.z * mine * t;
                if (Abs(a) < 2.2f && Abs(c + (other.kid != null ? -1.9f * heading : 0)) < (other.kid != null ? 6.5f : 4.6f))
                    return true;
            }
        }
        return false;
    }

    /// <summary>Setzt dieser Wagen gerade zurück?</summary>
    bool GoalBack(Errand e) => e.goal >= 0 && (e.phase == 1 ? GoalIn : GoalOut)[e.goal][e.leg].back;

    /// <summary>Kommt ein Wagen der Parade gleich an dieser Stelle ihrer Spur vorbei? Sie hat Vorfahrt.</summary>
    bool ParadeComes(float side, float c, float sight = 2.6f)
    {
        var spot = new Vector2(7 * side, c);
        for (int i = 0; i < ParadeCount; i++)
            for (float t = 0; t <= sight; t += .4f)
                if ((Parade(paradeAt[i] + paradePace[i] * t).at - spot).sqrMagnitude < 4.4f * 4.4f)
                    return true;
        return false;
    }

    /// <summary>Stelle entlang der Allee, an der dieser Weg die Spur der Parade kreuzt.</summary>
    static float CrossAt(Leg[] path, Vector3 from)
    {
        foreach (Leg leg in path)
        {
            if (Abs(from.x) < 7 != Abs(leg.to.x) < 7)
                return Mathf.Lerp(from.z, leg.to.z, (7 - Abs(from.x)) / (Abs(leg.to.x) - Abs(from.x)));
            from = leg.to;
        }
        return from.z;
    }

    void TickErrands(float dt)
    {
        if (errands.Count == 0)
            ResetErrands();
        BuildGoals();
        DressErrands();
        flyClock += dt;
        TickAirport(BikeInCity, dt); // vor den Wagen, sie warten an der Schranke
        for (int i = 0; i < ErrandCount; i++)
        {
            TickErrand(errands[i], i, dt);
            TickKid(errands[i]);
        }
        TickPumpHost(dt);
    }

    void TickErrand(Errand e, int index, float dt)
    {
        e.talking = Max(0, e.talking - dt);
        e.chat -= dt;
        if (e.chat <= 0)
        {
            e.chat = Max(1, cfg.errandChat) * (.7f + .6f * Scatter(index * 31 + errandDraws + Whole(clock)));
            bool company = false;
            for (int k = 0; k < ErrandCount; k++)
                company |= k != index && (errands[k].at - e.at).magnitude < 25;
            for (int k = 0; k < ParadeCount; k++)
            {
                var (at, _) = Parade(paradeAt[k]);
                company |= (new Vector3(at.x, 0, at.y) - e.at).magnitude < 25;
            }
            if (company)
            {
                e.talking = 1.2f;
                bool kid = e.kid != null && errandDraws % 2 == 0;
                if (kid) // mal plappert das Kind, mal die Mutter
                    (e.talking, e.kidTalks) = (0, clock + 1.2f);
                ErrandSound("carChat", kid ? cfg.kidVolume : cfg.errandChatVolume, kid ? e.kidAt : e.at, kid ? cfg.kidPitch : Lady(e.model) ? cfg.ladyPitch : 1 - .08f * (index % 3));
                errandDraws += e.kid != null ? 1 : 0;
            }
        }
        e.lifting = false;
        if (e.phase == 2)
        {
            e.pace = 0;
            e.stayed += dt;
            TickVisit(e, dt);
            if (IsPump(e.goal) && !e.served && e.stayed < 60)
                return;
            e.stay -= dt;
            if (e.stay <= 0)
                (e.phase, e.leg, e.clear, e.push) = (3, 0, false, 0);
            return;
        }
        if (e.phase == 0)
        {
            var (_, facing) = Lane(e.round);
            Vector3 way = Quaternion.Euler(0, facing, 0) * Vector3.forward;
            float step = DriveErrand(e, index, way, dt);
            e.cruise -= step;
            e.driven += step;
            e.fuel = Max(0, e.fuel - step / 700);
            e.dirt = Min(1, e.dirt + step / 900);
            if (e.goal < 0 && e.cruise <= 0 && e.flair <= 0 && !e.skids) // Angeber biegen nicht mitten im Sprint ab
                e.goal = PickGoal(e);
            if (e.goal >= 0 && Mathf.Repeat(GoalTurnOff(e.goal) - e.round, LaneRound) <= step)
            {
                e.round = GoalTurnOff(e.goal);
                (e.at, e.turn) = Lane(e.round);
                (e.phase, e.leg, e.clear, e.push) = (1, 0, false, 0);
                (e.flair, e.skids) = (0, false);
                return;
            }
            e.round = Mathf.Repeat(e.round + step, LaneRound);
            (e.at, e.turn) = Lane(e.round);
            return;
        }
        Leg[] path = e.phase == 1 ? GoalIn[e.goal] : GoalOut[e.goal];
        Leg leg = path[e.leg];
        // Vor dem Einfädeln wartet er, bis die Spur frei ist, sonst müsste der Verkehr voll in die Bremse
        if (e.phase == 3 && e.leg == path.Length - 1 && !e.merging)
        {
            if (LaneBusy(e, GoalMerge(e.goal)) && (e.held += dt) < 8)
            {
                e.pace = 0;
                return;
            }
            (e.merging, e.held) = (true, 0);
        }
        // Die Parade hat Vorfahrt: auf der Spur oder vor der Allee warten, bis ihre Spur frei ist
        if (!e.clear && (e.phase == 1 || Abs(e.at.x) < 11.3f))
        {
            bool busy = ParadeComes(Mathf.Sign(e.at.x), CrossAt(path, e.at), e.kid != null ? 3.8f : 2.6f) || e.phase == 3 && LaneBusy(e, GoalMerge(e.goal));
            if (busy && (e.held += dt) < cfg.errandYield)
            {
                e.pace = 0;
                return;
            }
            (e.clear, e.held) = (true, 0);
            e.merging = e.phase == 3;
        }
        Vector3 left = leg.to - e.at;
        float flat = Dist(left.x, left.z);
        e.lifting = flat < .05f && Abs(left.y) > .02f;
        if (!e.lifting && flat > .01f)
        {
            Vector3 way = new Vector3(left.x, 0, left.z) / flat;
            if (AirGateStops(e, way))
            {
                e.pace = 0;
                return;
            }
            e.push -= dt;
            bool byBike = false;
            if (e.push <= 0 && (ErrandBlocked(e, way, out byBike) || ErrandYields(e, way)))
            {
                e.pace = 0;
                e.held += dt;
                // Zwei versperren sich den Weg: einer fährt nach einer Weile trotzdem, am Motorrad kommt keiner vorbei
                if (!byBike && e.held > 3 + .5f * index)
                    (e.push, e.held) = (1.6f, 0);
                return;
            }
            e.held = 0;
            float face = Atan2(way.x, way.z) * Mathf.Rad2Deg + (leg.back ? 180 : 0);
            float yawRate=Mathf.Clamp(4.6f/Max(1,e.pace*CityScale)*Mathf.Rad2Deg,36,145);
            e.turn=Mathf.MoveTowardsAngle(e.turn,face,yawRate*dt);
        }
        float pace = e.lifting ? cfg.errandLift : cfg.errandDrive * (leg.back ? .5f : Mathf.Clamp(.45f + .05f * flat, .5f, 1));
        if (e.lifting) e.pace=0;
        else
        {
            float exit=0;
            if(e.leg+1<path.Length && leg.back==path[e.leg+1].back)
            {
                Vector3 next=path[e.leg+1].to-leg.to;
                float bend=Vector3.Angle(left,next)*Mathf.Deg2Rad;
                exit=Min(pace,Sqrt(4.6f*2.55f/(CityScale*Max(.05f,bend))));
            }
            float target=Min(pace,Sqrt(exit*exit+2*cfg.carBraking*flat));
            if(flat>.01f)
            {
                float heading=Atan2(left.x,left.z)*Mathf.Rad2Deg+(leg.back?180:0);
                target*=Mathf.Clamp(Cos(Mathf.DeltaAngle(e.turn,heading)*Mathf.Deg2Rad),.08f,1);
            }
            e.pace=Mathf.MoveTowards(e.pace,target,(target>e.pace?3.5f:cfg.carBraking)*dt);
            pace=e.pace;
        }
        e.at = Vector3.MoveTowards(e.at, leg.to, pace * dt);
        if (e.lifting && Whole(clock * 2) != Whole((clock - dt) * 2))
            ErrandSound("carHum", cfg.errandSounds, e.at, 1);
        if ((e.at - leg.to).sqrMagnitude > .0004f || ++e.leg < path.Length)
            return;
        if (e.phase == 1)
        {
            e.phase = 2;
            (e.stay, e.stayed, e.served) = (GoalStay(e.goal), 0, false);
            errandVisits[e.goal]++;
            return;
        }
        e.merging = false;
        e.round = GoalMerge(e.goal);
        (e.older, e.before, e.last, e.driven) = (e.before, e.last, e.goal, 0);
        e.cruise = cfg.errandCruise * (.7f + .6f * Scatter(index * 17 + errandDraws));
        (e.phase, e.goal, e.leg) = (0, -1, 0);
    }

    /// <summary>Kommt auf der Spur gerade jemand an die Einfädelstelle?</summary>
    bool LaneBusy(Errand me, float merge)
    {
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand other = errands[i];
            if (other == me || other.phase != 0 && !other.merging)
                continue;
            float behind = Mathf.Repeat(merge - other.round, LaneRound);
            if (other.phase == 0 && (behind < 16 || behind > LaneRound - 7))
                return true;
        }
        return false;
    }

    Vector3 ErrandWorld(Vector3 at) => CarFloor + RoadSpot(at.x, at.z, at.y);

    void CarClips()
    {
        clips["carChat"] = MakeClip("carChat", .7f, t =>
            t % .18f < .12f ? .3f * Mathf.Sin(6.2831853f * (420 + 180 * Mathf.Floor(t / .18f) % 3) * t) * Mathf.Sin(Mathf.PI * (t % .18f) / .12f) : 0);
        clips["carHum"] = MakeClip("carHum", .5f, t => .18f * Mathf.Sin(6.2831853f * 96 * t) * Mathf.Sin(Mathf.PI * t * 2));
        clips["carSip"] = MakeClip("carSip", .5f, t => .2f * (Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1) * Mathf.Sin(Mathf.PI * t * 2) * (.5f + .5f * Mathf.Sin(70 * t)));
        clips["carScoff"] = MakeClip("carScoff", .6f, t => .35f * Mathf.Sin(6.2831853f * (300 * t - 130 * t * t)) * Mathf.Sin(Mathf.PI * t / .6f) * (t > .18f && t < .24f ? 0 : 1));
        clips["carGiggle"] = MakeClip("carGiggle", .7f, t => .3f * Mathf.Sin(6.2831853f * (520 - 180 * t) * t) * Mathf.Max(0, Mathf.Sin(6.2831853f * 7 * t)) * (1 - t));
    }

    void ErrandSound(string id, float volume, Vector3 at, float pitch)
    {
        if (volume <= 0)
            return;
        Vector3 spot = ErrandWorld(at + Vector3.up);
        SoundAt(id, volume, spot.x, spot.y, spot.z, pitch);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Bauten der Ziele, die wartenden Wagen, ihre Becher und Geräte, dazu das Flugzeug.</summary>
    void DrawErrands(Vector3 floor)
    {
        if (errands.Count == 0)
            ResetErrands();
        BuildGoals();
        float foot = FlatA;
        CityPiece("erGarage", floor, -10.6f, 59.4f, 0, -90);
        CityPiece("erVilla", floor, VillaAt.x, VillaAt.y, 0, -90);
        CityPiece("erFuelBar", floor, -16, 148, 0, 90);
        DrawRadio(Matrix4x4.TRS(floor + CitySpot(-16.17f, 148, 1.51f), Quaternion.Euler(0, 180, 0), Vector3.one * (cfg.radioSize * CityScale)));
        CityPiece("erLiftFoot", floor, foot, 124.6f, 0, -90);
        CityPiece("erLiftSeg", floor, foot, 124.6f, 0, -90);
        CityPiece("erLiftSeg", floor, foot, 124.6f, 3.3f, -90);
        CityPiece("erLiftHead", floor, foot, 124.6f, 6.6f, -90);
        ExtraPiece("cityGantry", floor + CitySpot(CareSpot.x, CareSpot.y), Quaternion.identity, new Vector3(1, 4.3f, 1) * CityScale);
        // Plattformen: fahren mit dem Wagen, sonst warten sie unten
        float villa = .32f, flat = .32f;
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand e = errands[i];
            if (e.goal == GoalVilla && Abs(e.at.x - 33.2f) < .2f && e.phase > 0)
                villa = e.at.y;
            if (e.goal == GoalFlat && Abs(e.at.x - foot) < .2f && e.phase > 0)
                flat = e.at.y;
        }
        CityPiece("erLiftPlate", floor, 33.2f, VillaAt.y, villa, -90);
        CityPiece("erLiftPlate", floor, foot, 124.6f, flat, -90);

        Errand drinker = null, patient = null;
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand e = errands[i];
            if (e.phase == 2 && e.goal == GoalCafe)
                drinker = e;
            if (e.phase == 2 && e.goal == GoalCare)
                patient = e;
            Vector3 at = ErrandWorld(e.at);
            float talk = e.talking > 0 ? Sin(e.talking * 16) : 0,
                nose = 1.5f * talk + (e.phase == 2 && e.goal == GoalCafe ? -3 - 2 * Sin(clock * 3) : 0),
                slope = 0;
            if (e.goal == GoalGarage && e.phase % 2 == 1 && e.at.y < -.05f && e.at.y > -3.15f)
                slope = e.phase == 1 ? -13 : 13;
            if (e.goal == GoalView && e.at.y > .02f && e.at.y < 1.48f) // auf der Rampe, Bug immer oben
                slope = 11.8f;
            // Wer redet, schaut den nächsten an
            Vector3 look = at + Quaternion.Euler(0, e.turn, 0) * new Vector3(0, 1, 12);
            float nearest = 400;
            for (int k = 0; k < ErrandCount; k++)
            {
                float far = (errands[k].at - e.at).sqrMagnitude;
                if (k != i && far < nearest)
                    (nearest, look) = (far, ErrandWorld(errands[k].at) + Vector3.up);
            }
            float hop = .03f * talk, roll = 0;
            if (IsMirror(e.goal) && e.phase == 2)
                (look, hop, nose, roll) = AdmireSelf(e, floor, at, 400 + i);
            else if (e.phase == 2 && e.goal == GoalPhoto) // posiert für die Kamera
                (look, hop) = (floor + CitySpot(PhotoSpot.x, PhotoSpot.y + 5.5f, 1.4f), mild ? 0 : .1f * Abs(Sin(e.stayed * 1.85f)));
            else if (e.phase == 2 && e.goal == GoalMatch)
                look = floor + CitySpot(MatchSpot.x + matchBallAt.x, MatchSpot.y + matchBallAt.z, .5f);
            else if (e.phase == 2 && e.goal == GoalView)
                look = floor + CitySpot(-10 + 40 * Sin(clock * .3f), 240, 6);
            // Auf die Rampe kippt der Wagen zügig, aber ohne Sprung
            if (i < errandTilt.Length)
            {
                float since = clock - errandTiltAt[i];
                errandTilt[i] = since > .25f || since < 0 ? slope : Mathf.MoveTowards(errandTilt[i], slope, cfg.carSlopeRate * since);
                errandTiltAt[i] = clock;
                slope = errandTilt[i];
            }
            Matrix4x4 body = DrawLiveCar(e.model, at, e.turn, 1, 400 + i, look, hop, nose, 0, roll, 1, false, slope);
            DrawExhaust(6 + i, body, e.model);
            if (e.hat > 0)
                DrawHat(e, body);
            else
                DrawRoofRadio(6 + i, body, e.model);
            DrawKid(e, i);
            if (e.talking > 0)
                for (int k = 0; k < 3; k++)
                    DrawGlow(at + new Vector3(.35f * (k - 1), 2.2f + .2f * Sin(clock * 6 + k * 2), 0), .22f, .5f * Sat(e.talking * 2), new Color(.7f, .9f, 1));
        }
        DrawFuelBar(floor, drinker);
        DrawCare(floor, patient);
        DrawFlyer(floor);
    }

    void DrawFuelBar(Vector3 floor, Errand drinker)
    {
        // Bar mit turn 90: lokal +z zeigt nach +a
        float full = drinker == null ? 1 : Sat(drinker.stay / Max(1, cfg.errandStay));
        CityPiece("erFuelCup", floor, -16 + .3f, 148, .1f, 90);
        ExtraPiece("erFuelFill", floor + CitySpot(-16 + .3f, 148, .1f), Quaternion.Euler(0, 90, 0), new Vector3(1, Max(.02f, .4f * full) / .4f, 1) * CityScale);
        CityPiece("erStraw", floor, -16 + .3f, 148, .1f, 90);
        float pour = drinker != null && full > .8f ? 25 : 0;
        ExtraPiece("erTapLever", floor + CitySpot(-16 + .15f, 148, 1.265f), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(pour, 0, 0), Vector3.one * CityScale);
        if (drinker != null && Whole(clock * 1.5f) != Whole((clock - Time.deltaTime) * 1.5f))
            ErrandSound("carSip", cfg.errandSounds, drinker.at, 1);
    }

    void DrawCare(Vector3 floor, Errand patient)
    {
        float busy = patient != null ? 1 : 0,
            sway = busy * Sin(clock * 3);
        Vector3 rest = new Vector3(CareSpot.x, 0, CareSpot.y);
        ExtraPiece("erBuffer", floor + CitySpot(rest.x + 1.1f * sway, rest.z + .6f, 3.6f - 1.2f * busy), Quaternion.identity, Vector3.one * CityScale);
        ExtraPiece("erBuffPad", floor + CitySpot(rest.x + 1.1f * sway, rest.z + .8f, 2.98f - 1.2f * busy), Quaternion.Euler(0, 0, busy * clock * 700), Vector3.one * CityScale);
        ExtraPiece("erDryer", floor + CitySpot(rest.x - 1.2f, rest.z - .8f + .5f * sway, 3.6f - .9f * busy), Quaternion.Euler(20 * busy, 25 * sway, 0), Vector3.one * CityScale);
        ExtraPiece("erSponge", floor + CitySpot(rest.x + .3f * Sin(clock * 5) * busy, rest.z - 1.15f - .25f * (1 - busy), 1.1f + .2f * sway), Quaternion.identity, Vector3.one * CityScale);
        if (patient != null)
            for (int i = 0; i < 6; i++)
            {
                float t = Mathf.Repeat(clock * .7f + i / 6f, 1);
                CityPiece("foam", floor, rest.x + 1.4f * Scatter(i + 90) - .7f, rest.z + 1.6f * Scatter(i + 95) - .8f, .9f + 1.2f * t, i * 60, .25f + .3f * Sin(t * Mathf.PI));
            }
    }

    static readonly Vector3[] FlightWay = // a, Höhe, c
    {
        new Vector3(RunwayA, 0, 266),
        new Vector3(RunwayA, 0, 296),
        new Vector3(RunwayA, 9, 332),
        new Vector3(-18, 22, 374),
        new Vector3(42, 28, 360),
        new Vector3(56, 28, 288),
        new Vector3(30, 26, 220),
        new Vector3(-20, 22, 196),
        new Vector3(RunwayA, 13, 230),
    };

    /// <summary>Sekunden auf der Bahn vor dem Start, dann die Runde. Liefert Ort und Flugrichtung.</summary>
    (Vector3 at, Vector3 way) Flight()
    {
        const float Wait = 7;
        float length = 0;
        for (int i = 0; i < FlightWay.Length; i++)
            length += Vector3.Distance(FlightWay[i], FlightWay[(i + 1) % FlightWay.Length]);
        float fly = length / Max(5, cfg.errandFly),
            t = Mathf.Repeat(flyClock, Wait + fly) - Wait,
            u = t <= 0 ? 0 : t / fly;
        // Weich anrollen und ausrollen
        float s = Mathf.Lerp(u, u * u * (3 - 2 * u), .45f) * FlightWay.Length;
        int k = (int)s % FlightWay.Length;
        float f = s - (int)s;
        Vector3 P(int n) => FlightWay[(n + FlightWay.Length) % FlightWay.Length];
        Vector3 a = P(k - 1), b = P(k), c = P(k + 1), d = P(k + 2);
        Vector3 at = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (-a + 3 * b - 3 * c + d) * f * f * f),
            way = .5f * (c - a + 2 * (2 * a - 5 * b + 4 * c - d) * f + 3 * (-a + 3 * b - 3 * c + d) * f * f);
        at.y = Max(0, at.y);
        if (t <= 0 || way.sqrMagnitude < .01f)
            way = Vector3.forward;
        return (at, way);
    }

    void DrawFlyer(Vector3 floor)
    {
        var (at, way) = Flight();
        float turn = Atan2(way.x, way.z) * Mathf.Rad2Deg,
            climb = at.y > .2f ? Mathf.Clamp(Mathf.Atan2(way.y, Dist(way.x, way.z)) * Mathf.Rad2Deg, -18, 18) : 0;
        Vector3 spot = ErrandWorld(at);
        DrawLiveCar("jetPlane", spot, turn, 1, 470, floor + bikeAt + Vector3.up, 0, climb);
        if (at.y > .5f)
            DrawGlow(spot + Vector3.up - Quaternion.Euler(0, turn, 0) * Vector3.forward * 2.6f, .9f, .6f, new Color(1, .7f, .35f));
    }

    // ---------------------------------------------------------------- Debug-Seite

    IEnumerable<Tool> ErrandTools()
    {
        const string page = "Car Life";
        yield return Cfg(page, nameof(Tuning.errandCars), "Vehicles running errands", "", 0, MaxErrands, whole: true);
        yield return Cfg(page, nameof(Tuning.errandWash), "How often: car wash", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandMirror), "How often: each mirror", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandCruise), "Cruising between two stops", "m", 0, 300);
        yield return Cfg(page, nameof(Tuning.errandPose), "Admiring itself for", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.carLean), "Cars: body tilt by mood", "°", 0, 8);
        yield return Cfg(page, nameof(Tuning.carSlopeMost), "Cars: largest slope", "°", 0, 25);
        yield return Cfg(page, nameof(Tuning.carSlopeRate), "Cars: slope adjusts", "°/s", 5, 180);
        yield return Cfg(page, nameof(Tuning.mirrorRate), "Mirror image rate", "/s", 5, 60);
        yield return Cfg(page, nameof(Tuning.mirrorSharp), "Mirror uses the full model up to", "m", 0, 80);
        yield return Cfg(page, nameof(Tuning.mirrorRange), "Mirror reaches", "m", 2, 30);
        yield return Cfg(page, nameof(Tuning.mirrorMost), "Mirrors with a picture at once", "", 0, 6, whole: true);
        yield return Cfg(page, nameof(Tuning.mirrorHop), "Mirror pose: hop height", "m", 0, 1);
        yield return Cfg(page, nameof(Tuning.errandGarage), "How often: garage", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandVilla), "How often: villa", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandFlat), "How often: apartment", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandCafe), "How often: fuel cafe", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandCare), "How often: pit stop", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandStay), "Time spent at the other places", "s", 2, 60);
        yield return Cfg(page, nameof(Tuning.errandDrive), "Driving speed", "m/s", 2, 16);
        yield return Cfg(page, nameof(Tuning.errandLift), "Lift speed", "m/s", .3f, 6);
        yield return Cfg(page, nameof(Tuning.errandFly), "Flight speed", "m/s", 8, 60);
        yield return Cfg(page, nameof(Tuning.errandChat), "Chat every", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.errandChatVolume), "Chat volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.errandSounds), "Lift and drink volume", "x", 0, 2);
    }

    void DrawErrandTools()
    {
        int mirrors = 0;
        for (int g = GoalMirror; g < GoalHome; g++)
            mirrors += errandVisits[g];
        string needs = "";
        for (int i = 0; i < ErrandCount; i++)
            needs += $"{(i > 0 ? ", " : "")}{KindNames[errands[i].kind]} {(errands[i].goal < 0 ? "cruising" : GoalNames[errands[i].goal])}";
        ToolNote("Now: " + needs + ".");
        ToolNote($"More visits: pumps {errandVisits[GoalPumpA] + errandVisits[GoalPumpB]}, espresso {errandVisits[GoalCoffee]}, hats {errandVisits[GoalHats]}, photo {errandVisits[GoalPhoto]}, viewpoint {errandVisits[GoalView]}, carousel {errandVisits[GoalRide]}, football {errandVisits[GoalMatch]}.");
        ToolNote($"Visits so far: garage {errandVisits[0]}, villa {errandVisits[1]}, apartment {errandVisits[2]}, cafe {errandVisits[3]}, pit stop {errandVisits[4]}, wash {errandVisits[5]}, mirrors {mirrors}, villa garage {errandVisits[GoalHome]}, airport {errandVisits[GoalAir]}, arena road {errandVisits[GoalArena]}, hub {errandVisits[GoalHub] + errandVisits[GoalHub + 1] + errandVisits[GoalHub + 2] + errandVisits[GoalHub + 3]}.");
        for (int g = 0; g < GoalCount; g++)
            if (GridButton(g, "Force " + GoalNames[g], false))
                ForceGoal(g);
        if (GridButton(GoalCount, "Force take-off", false))
            flyClock = 6.5f;
        EndGrid(GoalCount + 1);
    }
}
