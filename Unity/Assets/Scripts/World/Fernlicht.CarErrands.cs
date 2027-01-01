using System.Collections.Generic;
using UnityEngine;

// Alltag der reichen Fahrzeuge: Sie kreisen auf dem Boulevard, biegen zu zufälligen Zielen ab (Tiefgarage, Villa,
// Appartement, Benzincafé, Boxenstopp, Waschstraße, Spiegel), bleiben eine Weile, fahren eine Strecke weiter und
// suchen sich dann ein anderes Ziel. Unterwegs unterhalten sie sich. Ein
// Düsenflugzeug hebt von der Bahn ab, dreht eine Runde und landet. Orte in Stadtmaßen wie in Story/Fernlicht.City.cs,
// Modelle: Blender/build_errands.py. Reine Kulisse ohne Spielregeln und ohne Rand-Aufrufe.
// Regler: Debug-Seite "Car Life".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float errandCars = 8;
        public float errandGarage = 1; // Gewichte der Ziele, 0 = nie
        public float errandVilla = 1;
        public float errandFlat = 1;
        public float errandCafe = 1;
        public float errandCare = 1;
        public float errandWash = 1;
        public float errandMirror = .5f; // je Spiegel
        public float errandCruise = 70; // Fahrstrecke, bevor es wieder irgendwo abbiegt
        public float errandPose = 6; // s vor dem Spiegel
        public float errandStay = 9; // s am Ziel
        public float errandDrive = 7; // m/s
        public float errandLift = 1.6f;
        public float errandFly = 22;
        public float errandChat = 6; // s zwischen zwei Sätzen
        public float errandChatVolume = .5f;
        public float errandSounds = .5f; // Aufzug, Trinken, Pflege
    }

    const int GoalGarage = 0, GoalVilla = 1, GoalFlat = 2, GoalCafe = 3, GoalCare = 4, GoalWash = 5, GoalMirror = 6, GoalCount = 12;
    const int MaxErrands = 8;
    static readonly string[] GoalNames = { "Garage", "Villa", "Apartment", "Cafe", "Pit stop", "Car wash", "Mirror 1", "Mirror 2", "Mirror 3", "Mirror 4", "Mirror 5", "Mirror 6" };

    // Die sechs Spiegel: Seite (x) und Höhe entlang der Straße (y). Rechts stehen die ersten drei
    static readonly Vector2[] MirrorSpots =
    {
        new Vector2(1, 54),
        new Vector2(1, 102),
        new Vector2(1, 134),
        new Vector2(-1, 72),
        new Vector2(-1, 88),
        new Vector2(-1, 124),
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

    // Hinweg beginnt auf der Fahrspur, der Rückweg endet wieder auf ihr. Rechts geht es stadteinwärts, links zurück
    static readonly Leg[][] GoalIn =
    {
        new[] { new Leg(-10.6f, 63.45f), new Leg(-17, 63.45f, -2.2f), new Leg(-23.6f, 63.45f, -3.2f), new Leg(-27, 62.6f, -3.2f), new Leg(-27, 56, -3.2f), new Leg(-19.2f, 56, -3.2f) },
        new[] { new Leg(14.6f, 108), new Leg(18.8f, 108, .32f), new Leg(18.8f, 108, 3.55f), new Leg(25.1f, 108, 3.55f) },
        new[] { new Leg(28.7f, 124.6f), new Leg(33.2f, 124.6f, .32f), new Leg(33.2f, 124.6f, 3.55f), new Leg(38.5f, 124.6f, 3.55f) },
        new[] { new Leg(-12.67f, 148) },
        new[] { new Leg(-15.5f, 96) },
        new[] { new Leg(-3.6f, 42), new Leg(-9, 38), new Leg(-16, 34), new Leg(-18, 30), new Leg(-18, 24) },
        MirrorIn(0), MirrorIn(1), MirrorIn(2), MirrorIn(3), MirrorIn(4), MirrorIn(5),
    };

    static readonly Leg[][] GoalOut =
    {
        new[] { new Leg(-27, 56, -3.2f, true), new Leg(-27, 66.45f, -3.2f), new Leg(-23.6f, 66.45f, -3.2f), new Leg(-17, 66.45f, -2.2f), new Leg(-10.6f, 66.45f), new Leg(-LaneSide, 66.45f) },
        new[] { new Leg(18.8f, 108, 3.55f, true), new Leg(18.8f, 108, .32f, true), new Leg(14.6f, 108, 0, true), new Leg(LaneSide, 108, 0, true) },
        new[] { new Leg(33.2f, 124.6f, 3.55f, true), new Leg(33.2f, 124.6f, .32f, true), new Leg(28.7f, 124.6f, 0, true), new Leg(LaneSide, 124.6f, 0, true) },
        new[] { new Leg(-LaneSide, 148, 0, true) },
        new[] { new Leg(-LaneSide, 96, 0, true) },
        new[] { new Leg(-18, 18), new Leg(-13, 19), new Leg(-LaneSide, 22) },
        MirrorOut(0), MirrorOut(1), MirrorOut(2), MirrorOut(3), MirrorOut(4), MirrorOut(5),
    };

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

    static bool IsMirror(int goal) => goal >= GoalMirror;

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
        public float cruise; // Strecke, die er noch fährt, bevor er ein Ziel sucht
        public float stay, held, chat, talking;
        public float pace; // Tempo (m/s)
        public float flair; // s, die der Wagen noch sprintet, siehe World/Fernlicht.HardBraking.cs
        public bool lifting, skids, merging;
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
        : cfg.errandMirror;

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

    static float GoalTurnOff(int goal) => LaneAt(GoalIn[goal][0].to.x > 0, GoalIn[goal][0].to.z);

    static float GoalMerge(int goal)
    {
        Leg last = GoalOut[goal][GoalOut[goal].Length - 1];
        return LaneAt(last.to.x > 0, last.to.z);
    }

    void ResetErrands()
    {
        errands.Clear();
        for (int i = 0; i < MaxErrands; i++)
        {
            var e = new Errand { model = RichCars[i % 3], round = LaneRound * i / MaxErrands, chat = 2 + i, pace = cfg.errandDrive, cruise = 6 * i };
            (e.at, e.turn) = Lane(e.round);
            errands.Add(e);
        }
    }

    int ErrandCount => Mathf.Clamp(Whole(cfg.errandCars), 0, errands.Count);

    /// <summary>Ein freies Ziel nach den Gewichten. Je Ziel nur ein Wagen.</summary>
    int PickGoal(int skip = -1)
    {
        // Wo gerade das Motorrad gewaschen oder bespiegelt wird, stellt sich niemand dazu
        bool washBusy = showClock >= 0 || (BikeInCity - CityStations[CityWash]).sqrMagnitude < 90;
        float sum = 0;
        var weight = new float[GoalCount];
        for (int g = 0; g < GoalCount; g++)
        {
            weight[g] = g == skip || g == GoalWash && washBusy || errands.Exists(e => e.goal == g) ? 0 : Max(0, GoalWeight(g));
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
        pick.merging = false;
        pick.round = GoalTurnOff(goal) - 6;
        (pick.at, pick.turn) = Lane(pick.round);
    }

    /// <summary>Steht vor dem Wagen ein anderer oder das Motorrad?</summary>
    bool ErrandBlocked(Errand me, Vector3 next, Vector3 way)
    {
        bool Ahead(Vector3 other, float reach)
        {
            Vector3 gap = other - me.at;
            return Abs(gap.y) < 2 && gap.magnitude > .1f && gap.magnitude < reach && Vector3.Dot(gap.normalized, way) > .7f;
        }
        for (int i = 0; i < ErrandCount; i++)
            if (errands[i] != me && Ahead(errands[i].at, 6.5f))
                return true;
        for (int i = 0; i < ParadeCount; i++)
        {
            var (at, _) = Parade(paradeAt[i]);
            if (Ahead(new Vector3(at.x, 0, at.y), 5))
                return true;
        }
        Vector2 bikeHere = BikeInCity;
        return Ahead(new Vector3(bikeHere.x, bikeAt.y / CityScale, bikeHere.y), 4.5f);
    }

    void TickErrands(float dt)
    {
        if (errands.Count == 0)
            ResetErrands();
        flyClock += dt;
        for (int i = 0; i < ErrandCount; i++)
            TickErrand(errands[i], i, dt);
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
                ErrandSound("carChat", cfg.errandChatVolume, e.at, 1 + .15f * (index % 3));
            }
        }
        e.lifting = false;
        if (e.phase == 2)
        {
            e.pace = 0;
            e.stay -= dt;
            if (e.stay <= 0)
                (e.phase, e.leg) = (3, 0);
            return;
        }
        if (e.phase == 0)
        {
            var (_, facing) = Lane(e.round);
            Vector3 way = Quaternion.Euler(0, facing, 0) * Vector3.forward;
            float step = DriveErrand(e, index, way, dt);
            e.cruise -= step;
            if (e.goal < 0 && e.cruise <= 0)
                e.goal = PickGoal(e.last);
            if (e.goal >= 0 && Mathf.Repeat(GoalTurnOff(e.goal) - e.round, LaneRound) <= step)
            {
                e.round = GoalTurnOff(e.goal);
                (e.at, e.turn) = Lane(e.round);
                (e.phase, e.leg) = (1, 0);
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
        Vector3 left = leg.to - e.at;
        float flat = Dist(left.x, left.z);
        e.lifting = flat < .05f && Abs(left.y) > .02f;
        if (!e.lifting && flat > .01f)
        {
            Vector3 way = new Vector3(left.x, 0, left.z) / flat;
            if (ErrandBlocked(e, e.at, way) && (e.held += dt) < 4)
            {
                e.pace = 0;
                return;
            }
            e.held = 0;
            float face = Atan2(way.x, way.z) * Mathf.Rad2Deg + (leg.back ? 180 : 0);
            float yawRate=Mathf.Clamp(4.6f/Max(1,e.pace*CityScale)*Mathf.Rad2Deg,36,145);
            e.turn=Mathf.MoveTowardsAngle(e.turn,face,yawRate*dt);
        }
        float pace = e.lifting ? cfg.errandLift : cfg.errandDrive * (leg.back || path.Length > 1 ? .6f : .8f);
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
            e.stay = IsMirror(e.goal) ? cfg.errandPose : cfg.errandStay;
            errandVisits[e.goal]++;
            return;
        }
        e.merging = false;
        e.round = GoalMerge(e.goal);
        e.last = e.goal;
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

    Vector3 ErrandWorld(Vector3 at) => CarFloor + CitySpot(at.x, at.z, at.y);

    void ErrandSound(string id, float volume, Vector3 at, float pitch)
    {
        if (volume <= 0)
            return;
        if (!clips.ContainsKey("carChat"))
        {
            clips["carChat"] = MakeClip("carChat", .7f, t =>
                t % .18f < .12f ? .3f * Mathf.Sin(6.2831853f * (420 + 180 * Mathf.Floor(t / .18f) % 3) * t) * Mathf.Sin(Mathf.PI * (t % .18f) / .12f) : 0);
            clips["carHum"] = MakeClip("carHum", .5f, t => .18f * Mathf.Sin(6.2831853f * 96 * t) * Mathf.Sin(Mathf.PI * t * 2));
            clips["carSip"] = MakeClip("carSip", .5f, t => .2f * (Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1) * Mathf.Sin(Mathf.PI * t * 2) * (.5f + .5f * Mathf.Sin(70 * t)));
            clips["carScoff"] = MakeClip("carScoff", .6f, t => .35f * Mathf.Sin(6.2831853f * (300 * t - 130 * t * t)) * Mathf.Sin(Mathf.PI * t / .6f) * (t > .18f && t < .24f ? 0 : 1));
            clips["carGiggle"] = MakeClip("carGiggle", .7f, t => .3f * Mathf.Sin(6.2831853f * (520 - 180 * t) * t) * Mathf.Max(0, Mathf.Sin(6.2831853f * 7 * t)) * (1 - t));
        }
        Vector3 spot = ErrandWorld(at + Vector3.up);
        SoundAt(id, volume, spot.x, spot.y, spot.z);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Bauten der Ziele, die wartenden Wagen, ihre Becher und Geräte, dazu das Flugzeug.</summary>
    void DrawErrands(Vector3 floor)
    {
        if (errands.Count == 0)
            ResetErrands();
        CityPiece("erGarage", floor, -10.6f, 59.4f, 0, -90);
        CityPiece("erVilla", floor, 22, 108, 0, -90);
        CityPiece("erFuelBar", floor, -16, 148, 0, 90);
        DrawRadio(Matrix4x4.TRS(floor + CitySpot(-16.17f, 148, 1.51f), Quaternion.Euler(0, 180, 0), Vector3.one * (cfg.radioSize * CityScale)));
        CityPiece("erLiftFoot", floor, 33.2f, 124.6f, 0, -90);
        CityPiece("erLiftSeg", floor, 33.2f, 124.6f, 0, -90);
        CityPiece("erLiftSeg", floor, 33.2f, 124.6f, 3.3f, -90);
        CityPiece("erLiftHead", floor, 33.2f, 124.6f, 6.6f, -90);
        ExtraPiece("cityGantry", floor + CitySpot(-15.5f, 96), Quaternion.identity, new Vector3(1, 4.3f, 1) * CityScale);
        // Plattformen: fahren mit dem Wagen, sonst warten sie unten
        float villa = .32f, flat = .32f;
        for (int i = 0; i < ErrandCount; i++)
        {
            Errand e = errands[i];
            if (e.goal == GoalVilla && Abs(e.at.x - 18.8f) < .2f && e.phase > 0)
                villa = e.at.y;
            if (e.goal == GoalFlat && Abs(e.at.x - 33.2f) < .2f && e.phase > 0)
                flat = e.at.y;
        }
        CityPiece("erLiftPlate", floor, 18.8f, 108, villa, -90);
        CityPiece("erLiftPlate", floor, 33.2f, 124.6f, flat, -90);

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
            Matrix4x4 body = DrawLiveCar(e.model, at, e.turn, 1, 400 + i, look, hop, nose + slope, 0, roll);
            DrawExhaust(6 + i, body, e.model);
            DrawRoofRadio(6 + i, body, e.model);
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
        Vector3 rest = new Vector3(-15.5f, 0, 96);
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
        new Vector3(-24, 0, 200),
        new Vector3(-24, 0, 236),
        new Vector3(-24, 8, 276),
        new Vector3(-8, 22, 322),
        new Vector3(42, 28, 308),
        new Vector3(56, 28, 236),
        new Vector3(30, 26, 168),
        new Vector3(-16, 18, 140),
        new Vector3(-24, 7, 172),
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
        yield return Cfg(page, nameof(Tuning.mirrorHop), "Mirror pose: hop height", "m", 0, 1);
        yield return Cfg(page, nameof(Tuning.errandGarage), "How often: garage", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandVilla), "How often: villa", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandFlat), "How often: apartment", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandCafe), "How often: fuel cafe", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandCare), "How often: pit stop", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandStay), "Time spent there", "s", 2, 60);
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
        for (int g = GoalMirror; g < GoalCount; g++)
            mirrors += errandVisits[g];
        ToolNote($"Visits so far: garage {errandVisits[0]}, villa {errandVisits[1]}, apartment {errandVisits[2]}, cafe {errandVisits[3]}, pit stop {errandVisits[4]}, wash {errandVisits[5]}, mirrors {mirrors}.");
        for (int g = 0; g < GoalCount; g++)
            if (GridButton(g, "Force " + GoalNames[g], false))
                ForceGoal(g);
        if (GridButton(GoalCount, "Force take-off", false))
            flyClock = 6.5f;
        EndGrid(GoalCount + 1);
    }
}
