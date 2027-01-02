using System.Collections.Generic;
using UnityEngine;

// Damen und Kinder unter den Fahrzeugen: zwei Damenformen mit Wimpern und Schleife, drei Kinderfahrzeuge, alle in mehreren
// Farben (grüner Lack im Modell wird umgefärbt). Kinder rollen ihrer Mutter auf deren eigener Spur hinterher, am Karussell
// steigen sie ein. Ziele und Wege: World/Fernlicht.CarErrands.cs, Fußball: World/Fernlicht.KidsFootball.cs.
// Modelle: Blender/build_city_fun.py. Regler: Debug-Seite "City Kids". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float ladyShare = .42f; // Anteil der Damen
        public float kidFollow = 2; // Mütter mit Kind
        public float kidGap = 3.8f; // m hinter der Mutter
        public float lashSize = 1;
        public float kidLid = 34; // Grad, so weit sind die Lider der Kinder gehoben
        public float ladyPitch = 1.35f;
        public float kidPitch = 1.8f;
        public float kidVolume = .45f;
        public float kidSayEvery = 11; // s zwischen zwei Familiensprüchen
        public float rideSpeed = 16; // Grad/s
        public float goRide = 1;
        public float stayRide = 15;
    }

    IEnumerable<Tool> CityKidTools()
    {
        const string page = "City Kids";
        yield return Cfg(page, nameof(Tuning.ladyShare), "Ladies among the cars", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.kidFollow), "Mothers with a child", "", 0, 3, whole: true);
        yield return Cfg(page, nameof(Tuning.kidGap), "Child follows at", "m", 3.6f, 5.5f);
        yield return Cfg(page, nameof(Tuning.lashSize), "Eyelashes: size", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.kidLid), "Children: eyes wide open", "°", 0, 50);
        yield return Cfg(page, nameof(Tuning.ladyPitch), "Ladies: voice pitch", "x", .6f, 2.5f);
        yield return Cfg(page, nameof(Tuning.kidPitch), "Children: voice pitch", "x", .6f, 3);
        yield return Cfg(page, nameof(Tuning.kidVolume), "Children: voice volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.kidSayEvery), "Families comment on you every", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.goRide), "How often: carousel", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayRide), "Carousel: time spent there", "s", 4, 60);
        yield return Cfg(page, nameof(Tuning.rideSpeed), "Carousel: speed", "°/s", 0, 90);
    }

    // ---------------------------------------------------------------- Modelle und Farben

    static readonly string[] LadyShapes = { "ladyBelle", "ladyMini" },
        KidShapes = { "kidBug", "kidVan", "kidRace" };
    static readonly Color[] LadyPaint = { new Color(.95f, .38f, .58f), new Color(.95f, .8f, .5f), new Color(.68f, .5f, .92f), new Color(.3f, .72f, .88f) },
        // Die ersten beiden sind die Trikots beim Fußball
        KidPaint = { new Color(.9f, .2f, .18f), new Color(.2f, .42f, .95f), new Color(1, .78f, .18f), new Color(.98f, .5f, .15f), new Color(.64f, .36f, .9f), new Color(.25f, .78f, .74f) };

    static string LadyModel(int i) => PaintNames[i % 2 * 4 + i / 2 % 4];
    static string KidModel(int shape, int coat) => PaintNames[8 + shape % 3 * 6 + coat % 6];

    static readonly string[] PaintNames = AllPaintNames();

    static string[] AllPaintNames()
    {
        var names = new List<string>();
        foreach (string shape in LadyShapes)
            for (int i = 0; i < 4; i++)
                names.Add(shape + "#" + i);
        foreach (string shape in KidShapes)
            for (int i = 0; i < 6; i++)
                names.Add(shape + "#" + i);
        return names.ToArray();
    }

    /// <summary>Färbt alle Fassungen einmal beim Start, damit in der Stadt nichts ruckelt.</summary>
    void PaintCityCars()
    {
        void Coat(string shape, Color[] coats)
        {
            for (int i = 0; i < coats.Length; i++)
            {
                Color paint = coats[i];
                Color Change(Color c)
                {
                    if (c.g <= c.r + .05f || c.g <= c.b + .05f)
                        return c;
                    float k = c.g / .8f; // Grundton im Modell
                    return k <= 1 ? paint * k : Color.Lerp(paint, Color.white, (k - 1) * 1.2f);
                }
                Repaint(shape, i, Change);
                Repaint(shape + "~", i, Change);
            }
        }
        foreach (string shape in LadyShapes)
        {
            Coat(shape, LadyPaint);
            Coat("fan_" + shape, LadyPaint); // Besucher der Arena aus der Ferne
        }
        foreach (string shape in KidShapes)
            Coat(shape, KidPaint);
    }

    static readonly Dictionary<string, (string shape, string far)> carNames = new Dictionary<string, (string, string)>();

    /// <summary>Form ohne Farbnummer und Name des Fernmodells.</summary>
    static (string shape, string far) CarNames(string model)
    {
        if (carNames.TryGetValue(model, out var names))
            return names;
        int mark = model.IndexOf('#');
        return carNames[model] = mark < 0 ? (model, model + "~") : (model[..mark], model[..mark] + "~" + model[mark..]);
    }

    static string ShapeOf(string model) => CarNames(model).shape;

    static bool Child(string model) => ShapeOf(model) is "kidBug" or "kidVan" or "kidRace";

    static bool Lady(string model) => ShapeOf(model) is "ladyBelle" or "ladyMini";

    /// <summary>Wagen in einer Parkbucht, als Badegast und so weiter: gleichmäßig gemischt nach dem Anteil der Damen.</summary>
    string MixedCar(int i) => Scatter(i * 3 + 300) < cfg.ladyShare ? LadyModel(i) : RichCars[i % 3];

    // ---------------------------------------------------------------- Besetzung der Besorger

    const int KindBusiness = 0, KindShopper = 1, KindFamily = 2, KindShow = 3;
    static readonly string[] KindNames = { "business", "shopper", "family", "show-off" };
    static readonly int[] LadyOrder = { 1, 7, 4, 10, 2, 8, 5, 11, 0, 6, 3, 9 }; // gleichmäßig über die Runde verteilt
    float dressedFor = -1;

    /// <summary>Verteilt Damen, Mütter und Typen neu, sobald sich ein Regler ändert.</summary>
    void DressErrands()
    {
        float print = Whole(cfg.ladyShare * MaxErrands + .5f) * 10 + Whole(cfg.kidFollow) + 1000 * errands.Count;
        if (print == dressedFor)
            return;
        dressedFor = print;
        int ladies = Mathf.Clamp(Whole(cfg.ladyShare * MaxErrands + .5f), 0, MaxErrands),
            mothers = Mathf.Clamp(Whole(cfg.kidFollow), 0, Mathf.Min(3, ladies));
        for (int n = 0; n < errands.Count; n++)
        {
            int i = LadyOrder[n];
            if (i >= errands.Count)
                continue;
            Errand e = errands[i];
            bool lady = n < ladies,
                family = n < mothers;
            e.model = lady ? LadyModel(n) : RichCars[i % 3];
            e.kind = family ? KindFamily : lady ? KindShopper : n % 2 == 0 ? KindBusiness : KindShow;
            e.kid = family ? KidModel(n, 2 + n) : null;
            e.trail.Clear();
        }
    }

    /// <summary>Hierhin kommt ein Kind mit: nur Wege, die die Mutter vorwärts fährt.</summary>
    static bool KidGoal(int goal) => goal == GoalWash || IsMirror(goal) || goal == GoalAir || goal == GoalArena || goal >= GoalPumpA && goal != GoalView;

    /// <summary>Vorliebe je Typ, 1 = üblich.</summary>
    static float Taste(int kind, int goal)
    {
        bool hub = goal >= GoalHub && goal < GoalPumpA;
        switch (kind)
        {
            case KindBusiness:
                return hub || goal is GoalAir or GoalGarage ? 1.8f : goal is GoalHats or GoalRide or GoalMatch ? .25f : goal is GoalCoffee or GoalArena or GoalHome ? 1.4f : IsMirror(goal) ? .6f : 1;
            case KindShopper:
                return goal == GoalHats ? 2.4f : goal is GoalCoffee or GoalPhoto or GoalCare ? 1.8f : IsMirror(goal) ? 1.4f : goal is GoalArena or GoalMatch or GoalRide ? .4f : 1;
            case KindFamily:
                return !KidGoal(goal) ? 0 : goal is GoalRide or GoalMatch ? 3.5f : goal == GoalPhoto ? 1.6f : .7f;
            default:
                return goal is GoalView or GoalPhoto ? 2.2f : IsMirror(goal) || goal is GoalWash or GoalArena ? 1.5f : goal is GoalRide or GoalMatch ? .4f : 1;
        }
    }

    // ---------------------------------------------------------------- Kinder hinter der Mutter

    /// <summary>Stelle auf der gefahrenen Spur, so viele Meter hinter dem Wagen.</summary>
    static Vector3 TrailAt(Errand e, float back)
    {
        Vector3 at = e.at;
        for (int i = e.trail.Count - 1; i >= 0; i--)
        {
            float step = (e.trail[i] - at).magnitude;
            if (step >= back)
                return Vector3.MoveTowards(at, e.trail[i], back);
            back -= step;
            at = e.trail[i];
        }
        return at;
    }

    void TickKid(Errand e)
    {
        if (e.kid == null)
            return;
        List<Vector3> trail = e.trail;
        if (trail.Count == 0 || (trail[trail.Count - 1] - e.at).sqrMagnitude > 4)
        {
            // Neu gesetzt: eine gerade Spur nach hinten
            trail.Clear();
            Vector3 back = Quaternion.Euler(0, e.turn, 0) * Vector3.back;
            for (int k = 24; k >= 0; k--)
                trail.Add(e.at + back * (.25f * k));
        }
        else if ((trail[trail.Count - 1] - e.at).sqrMagnitude > .0625f)
        {
            trail.Add(e.at);
            if (trail.Count > 40)
                trail.RemoveAt(0);
        }
        float gap = Mathf.Clamp(cfg.kidGap, 3.6f, 5.5f);
        Vector3 at = TrailAt(e, gap),
            way = TrailAt(e, gap - .7f) - at;
        e.kidAt = at;
        if (way.sqrMagnitude > .01f)
            e.kidTurn = Atan2(way.x, way.z) * Mathf.Rad2Deg;
        // Am Karussell: hinaufhüpfen, mitfahren, zurückhüpfen
        float ride = e.phase == 2 && e.goal == GoalRide ? Min(Sat(e.stayed - .6f), Sat(e.stay)) : 0;
        if (ride <= 0)
            return;
        float k2 = Smooth01(ride);
        var (seat, seatTurn) = RideSeat(0);
        e.kidAt = Vector3.Lerp(at, seat, k2) + Vector3.up * (1.3f * Sin(k2 * Mathf.PI));
        e.kidTurn = Mathf.LerpAngle(e.kidTurn, seatTurn, k2);
    }

    void DrawKid(Errand e, int i)
    {
        if (e.kid == null)
            return;
        Vector3 at = ErrandWorld(e.kidAt);
        if (!InView(at.x, at.z, 3))
            return;
        Vector3 bike_ = CarFloor + bikeAt + Vector3.up,
            look = (bike_ - at).sqrMagnitude < 90 ? bike_ : ErrandWorld(e.at) + Vector3.up; // neugierig auf das Motorrad, sonst bei Mama
        bool rolls = e.pace > .5f;
        DrawLiveCar(e.kid, at, e.kidTurn, 1, 640 + i, look, mild ? 0 : rolls ? .03f * Abs(Sin(clock * 9 + i)) : .1f * Sat(Sin(clock * 1.7f + i) * 3 - 2) * Abs(Sin(clock * 10)));
        if (e.kidTalks > clock)
            DrawGlow(at + Vector3.up * (1.5f + .1f * Sin(clock * 9)), .25f, .6f, new Color(1, .85f, .5f));
    }

    float kidSayWait;
    int kidLine;

    /// <summary>Familien reden über das Motorrad.</summary>
    void TickFamilies(float dt)
    {
        kidSayWait -= dt;
        if (kidSayWait > 0 || !InYard || bike != Bike.City || feedbackTimer > 0)
            return;
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand e = errands[i];
            if (e.kid == null || (new Vector2(e.kidAt.x, e.kidAt.z) - BikeInCity).magnitude * CityScale > cfg.luxNear)
                continue;
            kidSayWait = cfg.kidSayEvery;
            snobWait = Max(snobWait, 4); // nicht gleich der nächste Spruch
            string line = champion ? Txt("kid.hero") : Txt("kid." + kidLine++ % 4 + (bikeWashed ? "c" : ""));
            if (!Blank(line))
                Feedback(line, 3, true);
            e.kidTalks = clock + 1.2f;
            ErrandSound("carGiggle", cfg.kidVolume, e.kidAt, cfg.kidPitch);
            return;
        }
    }

    // ---------------------------------------------------------------- Karussell

    static readonly Vector2 RideSpot = new Vector2(37.9f, 135);

    float RideSpin => clock * cfg.rideSpeed;

    /// <summary>Platz k auf der Scheibe in Stadtmaßen und die Blickrichtung. Platz 0 bleibt für Gäste frei.</summary>
    (Vector3 at, float turn) RideSeat(int k)
    {
        float a = RideSpin + 72 * k;
        return (new Vector3(RideSpot.x + 3.2f * Sin(a * Mathf.Deg2Rad), .36f, RideSpot.y + 3.2f * Cos(a * Mathf.Deg2Rad)), a + 90);
    }

    void DrawRide(Vector3 floor)
    {
        PoiPiece("kidRide", floor, RideSpot.x, RideSpot.y, 0);
        PoiPiece("kidRideTop", floor, RideSpot.x, RideSpot.y, 0, RideSpin);
        Vector3 mid = floor + CitySpot(RideSpot.x, RideSpot.y, 4);
        if (!InView(mid.x, mid.z, 7))
            return;
        for (int k = 1; k < 5; k++)
        {
            var (at, turn) = RideSeat(k);
            Vector3 spot = floor + CitySpot(at.x, at.z, at.y);
            DrawLiveCar(KidModel(k, k + 1), spot, turn, 1, 650 + k, spot + Quaternion.Euler(0, turn, 0) * new Vector3(-1, 1, 4), mild ? 0 : .05f * Abs(Sin(clock * 3 + k)));
        }
        for (int k = 0; k < 5; k++)
        {
            float a = (RideSpin + 36 + 72 * k) * Mathf.Deg2Rad;
            DrawGlow(floor + CitySpot(RideSpot.x + 4.05f * Sin(a), RideSpot.y + 4.05f * Cos(a), 3.3f), .8f, .5f + (mild ? 0 : .25f * Sin(clock * 4 + k)), new Color(1, .8f, .45f));
        }
    }
}
