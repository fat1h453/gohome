using System.Collections.Generic;
using UnityEngine;

// Fußball der Kinder zwischen Autokino und Flughafen: drei gegen drei mit je einem Torwart. Der nächste Feldspieler stellt
// sich hinter den Ball und schießt mit der Nase, der andere bietet sich an. Tor, Jubel, Anstoß; wer hängt oder wenn der Ball
// liegen bleibt, geht es mit dem nächsten Schuss oder einem Anstoß weiter. Ort und Maße: mds/STADTPLAN.md.
// Modelle: Blender/build_city_fun.py. Regler: Debug-Seite "Kids Football". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float matchKick = 7.5f; // m/s
        public float matchBall = 1; // Tempo des Balls
        public float matchRun = 3.4f; // m/s
        public float matchKeeper = .9f; // m/s des Torwarts
        public float matchSize = 1; // Feldgröße
        public float matchJoy = 4; // s
        public float matchGoals = 5; // bis zum neuen Spiel
        public float matchVolume = .6f;
        public float goMatch = 1;
        public float stayMatch = 18;
    }

    IEnumerable<Tool> FootballTools()
    {
        const string page = "Kids Football";
        yield return Cfg(page, nameof(Tuning.matchKick), "Kick strength", "m/s", 3, 14);
        yield return Cfg(page, nameof(Tuning.matchBall), "Ball speed", "x", .4f, 2);
        yield return Cfg(page, nameof(Tuning.matchRun), "Players: speed", "m/s", 1, 7);
        yield return Cfg(page, nameof(Tuning.matchKeeper), "Goalkeepers: speed", "m/s", .2f, 5);
        yield return Cfg(page, nameof(Tuning.matchSize), "Pitch size", "x", .7f, 1);
        yield return Cfg(page, nameof(Tuning.matchJoy), "Goal celebration", "s", 1, 12);
        yield return Cfg(page, nameof(Tuning.matchGoals), "Goals until a new match", "", 1, 9, whole: true);
        yield return Cfg(page, nameof(Tuning.matchVolume), "Kicks, whistle and cheers: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.goMatch), "How often: cars watch the match", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayMatch), "Watching for", "s", 4, 60);
    }

    static readonly Vector2 MatchSpot = new Vector2(-36.6f, 221);
    float FieldX => 5.05f * MatchScale; // Banden innen
    float FieldZ => 13.6f * MatchScale; // Torlinie
    const float BallRound = .32f, GoalHalf = 1.62f, GoalHigh = 1.6f;
    const int MatchPlay = 0, MatchCheer = 1, MatchSet = 2;

    class Kicker
    {
        public Vector2 at; // in Feldmaßen, x = quer, y = längs
        public float turn, pace, nod, hop, wait;
        public int team, role; // role 0 = Torwart
        public string model;
    }

    readonly List<Kicker> kickers = new List<Kicker>();
    Vector3 matchBallAt, // x quer, y Höhe der Mitte, z längs
        matchBallWay;
    Quaternion ballRoll = Quaternion.identity;
    readonly int[] matchScore = new int[2];
    string matchBoard = "0-0";
    int matchState = MatchSet, matchKicks, matchStarter, matchScorer = -1, matchTotal;
    float matchClock, // s im Zustand
        ballRest, // s, die der Ball liegt
        matchIdle; // s ohne Schuss

    static float GoalSide(int team) => team == 0 ? 1 : -1; // auf dieses Tor spielt die Mannschaft

    /// <summary>Platz beim Anstoß.</summary>
    Vector2 KickOffSpot(Kicker k)
    {
        float s = -GoalSide(k.team); // eigene Hälfte
        return k.role == 0 ? new Vector2(0, s * (FieldZ - .9f)) : k.role == 1 ? new Vector2(.4f * s, s * (k.team == matchStarter ? 1.7f : 4.6f)) : new Vector2(-2.9f * s, s * 5.4f);
    }

    void ResetMatch()
    {
        kickers.Clear();
        for (int i = 0; i < 6; i++)
        {
            var k = new Kicker { team = i / 3, role = i % 3, model = KidModel(i % 3, i / 3) };
            k.at = KickOffSpot(k);
            k.turn = k.team == 0 ? 0 : 180;
            kickers.Add(k);
        }
        matchScore[0] = matchScore[1] = 0;
        matchBoard = "0-0";
        (matchBallAt, matchBallWay) = (new Vector3(0, BallRound, 0), Vector3.zero);
        StartSet();
    }

    void StartSet()
    {
        (matchState, matchClock, ballRest, matchIdle) = (MatchSet, 0, 0, 0);
    }

    float MatchScale => Mathf.Clamp(cfg.matchSize, .7f, 1);

    Vector3 MatchPoint(float a, float high, float c) => new Vector3(MatchSpot.x + a, high, MatchSpot.y + c);

    void MatchSound(string id, float volume, float pitch = 1)
    {
        Vector3 at = CarFloor + CitySpot(MatchSpot.x + matchBallAt.x, MatchSpot.y + matchBallAt.z, 1);
        if (volume * cfg.matchVolume > 0 && (at - CarFloor - bikeAt).sqrMagnitude < 60 * 60)
            SoundAt(id, volume * cfg.matchVolume, at.x, at.y, at.z, pitch);
    }

    void TickFootball(float dt)
    {
        if (kickers.Count == 0)
            ResetMatch();
        matchClock += dt;
        if (matchState == MatchPlay)
            TickPlay(dt);
        else if (matchState == MatchCheer)
        {
            TickBall(dt);
            bool over = matchScore[matchScorer] >= Max(1, Whole(cfg.matchGoals));
            foreach (Kicker k in kickers)
            {
                k.pace = Mathf.MoveTowards(k.pace, 0, 8 * dt);
                bool glad = k.team == matchScorer;
                // Erst noch ausrollen, dann Hüpfer und Drehung. Die anderen lassen die Nase hängen
                k.hop = glad ? .45f * Abs(Sin(matchClock * 6 + k.role)) : 0;
                k.nod = glad ? 6 * Sin(matchClock * 12 + k.role) : -9;
                if (glad)
                    k.turn += 260 * dt * (k.role == 1 ? 1 : -1);
            }
            if (matchClock < Max(.5f, cfg.matchJoy) * (over ? 1.6f : 1))
                return;
            matchStarter = 1 - matchScorer;
            if (over)
            {
                matchScore[0] = matchScore[1] = 0;
                matchBoard = "0-0";
            }
            StartSet();
        }
        else
        {
            // Ball auf den Punkt, alle fahren auf ihre Plätze
            matchBallWay = Vector3.zero;
            matchBallAt = Vector3.MoveTowards(matchBallAt, new Vector3(0, BallRound, 0), 9 * dt);
            bool ready = matchClock > 1;
            foreach (Kicker k in kickers)
            {
                k.hop = 0;
                k.nod = Mathf.MoveTowards(k.nod, 0, 60 * dt);
                Vector2 home = KickOffSpot(k);
                float left = (home - k.at).magnitude;
                if (left > .5f)
                    DriveKicker(k, home, cfg.matchRun, dt);
                else
                {
                    k.pace = 0;
                    k.turn = Mathf.MoveTowardsAngle(k.turn, k.team == 0 ? 0 : 180, 240 * dt);
                    left = Abs(Mathf.DeltaAngle(k.turn, k.team == 0 ? 0 : 180)) > 8 ? 1 : 0;
                }
                ready &= left < .6f;
            }
            PartKickers();
            if (!ready && matchClock < 7 || (matchBallAt - new Vector3(0, BallRound, 0)).sqrMagnitude > .01f)
                return;
            (matchState, matchClock) = (MatchPlay, 0);
            MatchSound("ballWhistle", .7f);
        }
    }

    void TickPlay(float dt)
    {
        matchIdle += dt;
        ballRest = new Vector2(matchBallWay.x, matchBallWay.z).sqrMagnitude < .09f ? ballRest + dt : 0;
        if (matchIdle > 25)
        {
            StartSet();
            return;
        }
        var ball = new Vector2(matchBallAt.x, matchBallAt.z);
        for (int team = 0; team < 2; team++)
        {
            float s = GoalSide(team);
            var goal = new Vector2(0, s * (FieldZ + .5f));
            // Der nähere Feldspieler jagt den Ball. Wer davor steht, hat es weiter
            Kicker first = null, second = null;
            float best = 999;
            foreach (Kicker k in kickers)
            {
                if (k.team != team || k.role == 0)
                    continue;
                float way = (k.at - ball).magnitude + (s * (k.at.y - ball.y) > 0 ? 1.6f : 0) + k.wait * 2;
                if (way < best)
                    (second, first, best) = (first, k, way);
                else
                    second = k;
            }
            Vector2 lead = ball + new Vector2(matchBallWay.x, matchBallWay.z) * .35f,
                aim = (goal - lead).normalized,
                behind = lead - aim * 1.25f;
            behind.x = Mathf.Clamp(behind.x, -FieldX + .7f, FieldX - .7f);
            behind.y = Mathf.Clamp(behind.y, -FieldZ + .7f, FieldZ - .7f);
            // Steht er schon hinter dem Ball, geht es hindurch
            Vector2 gap = lead - first.at;
            bool lined = Vector2.Dot(gap.normalized, aim) > .55f || ballRest > 1.5f;
            Vector2 target = lined ? lead + aim * .6f : behind;
            if (!lined && gap.sqrMagnitude < 1.7f) // außen herum statt durch den Ball
                target = first.at + new Vector2(aim.y, -aim.x) * (Vector2.Dot(first.at - lead, new Vector2(aim.y, -aim.x)) > 0 ? 1.2f : -1.2f) - aim * 1.2f;
            DriveKicker(first, target, cfg.matchRun, dt);
            var open = new Vector2(Mathf.Clamp(-.8f * ball.x + 1.6f * Sin(clock * .4f + team * 2), -3.8f, 3.8f), Mathf.Clamp(ball.y + s * 4.5f * Sin(clock * .23f + team), -9.5f, 9.5f));
            DriveKicker(second, open, cfg.matchRun * .8f, dt);
            foreach (Kicker k in kickers)
            {
                if (k.team != team || k.role != 0)
                    continue;
                // Torwart: quer vor dem Tor, den Blick zum Ball, er fährt seitlich wie ein Krebs
                float own = -s * (FieldZ - .9f),
                    want = Mathf.Clamp(ball.x * .4f, -.85f, .85f) + .4f * Sin(clock * 1.3f + team * 2);
                k.at = Vector2.MoveTowards(k.at, new Vector2(want, own), cfg.matchKeeper * dt);
                Vector2 see = ball - k.at;
                k.turn = Mathf.MoveTowardsAngle(k.turn, Mathf.Clamp(Mathf.DeltaAngle(s > 0 ? 0 : 180, Atan2(see.x, see.y) * Mathf.Rad2Deg), -50, 50) + (s > 0 ? 0 : 180), 200 * dt);
            }
        }
        foreach (Kicker k in kickers)
        {
            k.wait = Max(0, k.wait - dt);
            k.hop = Mathf.MoveTowards(k.hop, 0, 2 * dt);
            k.nod = Mathf.MoveTowards(k.nod, 0, 60 * dt);
            TryKick(k);
        }
        PartKickers();
        TickBall(dt);
    }

    void TryKick(Kicker k)
    {
        if (k.wait > 0 || matchBallAt.y > 1.1f)
            return;
        var ball = new Vector2(matchBallAt.x, matchBallAt.z);
        var nose = new Vector2(Sin(k.turn * Mathf.Deg2Rad), Cos(k.turn * Mathf.Deg2Rad));
        Vector2 gap = ball - k.at - nose * .55f;
        if (gap.magnitude > .5f + BallRound)
            return;
        float s = GoalSide(k.team),
            luck = Scatter(++matchKicks * 7),
            far = s * (s * FieldZ - ball.y);
        Vector2 to;
        float loft = .25f * Scatter(matchKicks * 17),
            power = cfg.matchKick * (.75f + .5f * Scatter(matchKicks * 11));
        if (k.role == 0) // Abschlag nach vorn zur Seite
            to = new Vector2(luck < .5f ? -3.5f : 3.5f, ball.y + s * 9);
        else if (far > 15 && luck < .7f) // antreiben
            (to, power) = (new Vector2(ball.x * .5f, ball.y + s * 6), power * .55f);
        else if (luck < .2f)
            to = new Vector2(-ball.x, ball.y + s * 4); // Pass auf die andere Seite
        else
        {
            // Torschuss in eine Ecke, gern als Heber über den Torwart
            to = new Vector2((Scatter(matchKicks * 13) < .5f ? -1 : 1) * (.5f + .8f * Scatter(matchKicks * 19)), s * (FieldZ + .5f));
            power *= 1.15f;
            loft = Scatter(matchKicks * 23) < .6f ? .55f : .12f;
        }
        Vector2 way = (to - ball).normalized;
        matchBallWay = new Vector3(way.x, 0, way.y) * (power * cfg.matchBall) + Vector3.up * (power * loft);
        k.wait = .7f;
        k.nod = -14;
        k.hop = .1f;
        (ballRest, matchIdle) = (0, 0);
        MatchSound("ballKick", .5f + .05f * power, .9f + .3f * luck);
    }

    /// <summary>Fährt wie ein kleines Auto zum Ziel: erst drehen, dann Gas.</summary>
    void DriveKicker(Kicker k, Vector2 to, float most, float dt)
    {
        Vector2 way = to - k.at;
        float left = way.magnitude,
            face = left < .05f ? k.turn : Atan2(way.x, way.y) * Mathf.Rad2Deg,
            off = Abs(Mathf.DeltaAngle(k.turn, face));
        k.turn = Mathf.MoveTowardsAngle(k.turn, face, 330 * dt);
        k.pace = Mathf.MoveTowards(k.pace, off > 80 ? .3f : most * Min(1, left * 1.4f) * (off > 35 ? .5f : 1), 9 * dt);
        k.at += new Vector2(Sin(k.turn * Mathf.Deg2Rad), Cos(k.turn * Mathf.Deg2Rad)) * Min(k.pace * dt, left + .02f);
    }

    /// <summary>Niemand steht in einem anderen, alle bleiben im Feld.</summary>
    void PartKickers()
    {
        // Halber Platz eines Wagens in Richtung des anderen: längs mehr als quer
        static float Half(Kicker k, Vector2 way) => .66f + .44f * Mathf.Abs(way.x * Mathf.Sin(k.turn * Mathf.Deg2Rad) + way.y * Mathf.Cos(k.turn * Mathf.Deg2Rad));
        for (int i = 0; i < kickers.Count; i++)
            for (int j = i + 1; j < kickers.Count; j++)
            {
                Vector2 gap = kickers[j].at - kickers[i].at;
                float far = gap.magnitude;
                if (far >= 2.2f)
                    continue;
                gap = far < .01f ? new Vector2(1, .3f).normalized : gap / far;
                float room = Half(kickers[i], gap) + Half(kickers[j], gap);
                if (far >= room)
                    continue;
                Vector2 push = gap * (.5f * (room - far));
                if (kickers[i].role == 0 || kickers[j].role == 0) // der Torwart weicht nicht
                    (kickers[i].at, kickers[j].at) = kickers[i].role == 0 ? (kickers[i].at, kickers[j].at + 2 * push) : (kickers[i].at - 2 * push, kickers[j].at);
                else
                    (kickers[i].at, kickers[j].at) = (kickers[i].at - push, kickers[j].at + push);
            }
        foreach (Kicker k in kickers)
            k.at = new Vector2(Mathf.Clamp(k.at.x, -FieldX + .75f, FieldX - .75f), Mathf.Clamp(k.at.y, -FieldZ + .8f, FieldZ - .8f));
    }

    void TickBall(float dt)
    {
        Vector3 from = matchBallAt;
        matchBallWay.y -= 9.81f * dt;
        matchBallAt += matchBallWay * dt;
        if (matchBallAt.y < BallRound)
        {
            matchBallAt.y = BallRound;
            matchBallWay.y = matchBallWay.y < -1 ? -.5f * matchBallWay.y : 0;
        }
        bool rolls = matchBallAt.y < BallRound + .05f;
        float slow = Mathf.Exp(-(rolls ? .55f : .1f) * dt),
            pace = new Vector2(matchBallWay.x, matchBallWay.z).magnitude,
            kept = Max(0, pace * slow - (rolls ? .5f * dt : 0));
        if (pace > 0)
            (matchBallWay.x, matchBallWay.z) = (matchBallWay.x * kept / pace, matchBallWay.z * kept / pace);
        if (Abs(matchBallAt.x) > FieldX - BallRound)
        {
            matchBallAt.x = Mathf.Sign(matchBallAt.x) * (FieldX - BallRound);
            matchBallWay.x *= -.7f;
        }
        bool mouth = Abs(matchBallAt.x) < GoalHalf && matchBallAt.y < GoalHigh;
        float end = FieldZ - (mouth || Abs(from.z) > FieldZ ? -.55f : BallRound);
        if (Abs(matchBallAt.z) > end)
        {
            matchBallAt.z = Mathf.Sign(matchBallAt.z) * end;
            matchBallWay.z *= end > FieldZ ? -.1f : -.7f;
        }
        if (Abs(matchBallAt.z) > FieldZ) // im Netz
            matchBallAt.x = Mathf.Clamp(matchBallAt.x, -GoalHalf + BallRound, GoalHalf - BallRound);
        // An den Wagen prallt er ab
        if (matchState == MatchPlay && matchBallAt.y < 1)
            foreach (Kicker k in kickers)
            {
                var gap = new Vector2(matchBallAt.x - k.at.x, matchBallAt.z - k.at.y);
                float far = gap.magnitude,
                    room = .62f + BallRound;
                if (far >= room || far < .001f)
                    continue;
                gap /= far;
                (matchBallAt.x, matchBallAt.z) = (k.at.x + gap.x * room, k.at.y + gap.y * room);
                float into = matchBallWay.x * gap.x + matchBallWay.z * gap.y;
                if (into < 0)
                    matchBallWay -= new Vector3(gap.x, 0, gap.y) * (1.4f * into);
                matchBallAt.x = Mathf.Clamp(matchBallAt.x, -FieldX + BallRound, FieldX - BallRound);
                if (Abs(matchBallAt.x) >= GoalHalf)
                    matchBallAt.z = Mathf.Clamp(matchBallAt.z, -FieldZ + BallRound, FieldZ - BallRound);
            }
        Vector3 step = matchBallAt - from;
        if (new Vector2(step.x, step.z).sqrMagnitude > 1e-8f)
            ballRoll = Quaternion.AngleAxis(new Vector2(step.x, step.z).magnitude / BallRound * Mathf.Rad2Deg, new Vector3(step.z, 0, -step.x)) * ballRoll;
        if (matchState != MatchPlay || Abs(matchBallAt.z) < FieldZ + .05f)
            return;
        GoalScored(matchBallAt.z > 0 ? 0 : 1);
    }

    void GoalScored(int team)
    {
        matchScorer = team;
        matchScore[team]++;
        matchTotal++;
        matchBoard = matchScore[0] + "-" + matchScore[1];
        (matchState, matchClock) = (MatchCheer, 0);
        MatchSound("ballCheer", 1, 1.1f);
        foreach (Errand e in errands) // die Zuschauer freuen sich mit
            if (e.goal == GoalMatch && e.phase == 2)
                (e.talking, e.kidTalks) = (1.2f, clock + 1.2f);
    }

    void MatchClips()
    {
        float Noise(float t) => Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1;
        clips["ballKick"] = MakeClip("ballKick", .22f, t => .7f * Mathf.Sin(6.2831853f * (150 * t - 190 * t * t)) * Mathf.Exp(-16 * t) + .12f * Noise(t) * Mathf.Exp(-60 * t));
        clips["ballWhistle"] = MakeClip("ballWhistle", .5f, t => .22f * Mathf.Sin(6.2831853f * 2350 * t + 5 * Mathf.Sin(6.2831853f * 32 * t)) * Mathf.Clamp01(t * 40) * Mathf.Clamp01((.5f - t) * 20));
        clips["ballCheer"] = MakeClip("ballCheer", 1.4f, t =>
        {
            // Mehrere helle Hupen durcheinander
            float sum = 0;
            for (int i = 0; i < 4; i++)
                sum += Mathf.Sin(6.2831853f * (560 + 130 * i) * t) * Mathf.Max(0, Mathf.Sin(6.2831853f * (2.1f + .7f * i) * t + i));
            return .13f * sum * Mathf.Clamp01(t * 20) * Mathf.Clamp01((1.4f - t) * 3);
        });
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawFootball(Vector3 floor)
    {
        Vector3 mid = floor + CitySpot(MatchSpot.x, MatchSpot.y);
        float away = Dist(mid.x - cx, mid.z - cz);
        if (away > SightRange(Sight.Npc) + 20 || !InView(mid.x, mid.z, 18))
            return;
        float scale = MatchScale;
        ExtraPiece(away > 60 ? "ballField~" : "ballField", mid, Quaternion.identity, new Vector3(scale, 1, scale) * CityScale);
        for (int s = -1; s <= 1; s += 2)
            CityPiece("ballGoal", floor, MatchSpot.x, MatchSpot.y + FieldZ * s, 0, s > 0 ? 180 : 0);
        CityPiece("ballBoard", floor, MatchSpot.x - 6, MatchSpot.y, 0, 0);
        if (away < 90)
            SignText(matchBoard, CityPose(floor, MatchSpot.x - 5.87f, MatchSpot.y, 2.9f, 90), 1.9f, .8f, 1);
        Vector3 at = MatchPoint(matchBallAt.x, matchBallAt.y, matchBallAt.z);
        ExtraPiece("playBall", floor + CitySpot(at.x, at.z, at.y), ballRoll, Vector3.one * CityScale);
        Vector3 look = floor + CitySpot(at.x, at.z, at.y);
        for (int i = 0; i < kickers.Count; i++)
        {
            Kicker k = kickers[i];
            Vector3 spot = MatchPoint(k.at.x, .01f, k.at.y);
            bool sad = matchState == MatchCheer && k.team != matchScorer;
            // Nicken über die Neigung: Gefühle allein kippen Fahrzeuge nicht, siehe DrawLiveCar
            DrawLiveCar(k.model, floor + CitySpot(spot.x, spot.z, spot.y), k.turn, sad ? -.7f : 1, 600 + i, sad ? look + Vector3.down * 3 : look, k.hop * (mild ? .3f : 1), 0, 0, 0, 1, false, k.nod);
        }
    }

    void DrawFootballTools()
    {
        ToolNote($"Score {matchBoard}, {matchTotal} goals and {matchKicks} kicks so far.");
        DrawGrid(
            ("Goal for red", false, () => { if (matchState == MatchPlay) GoalScored(0); }),
            ("Goal for blue", false, () => { if (matchState == MatchPlay) GoalScored(1); }),
            ("Kick-off", false, StartSet),
            ("New match", false, ResetMatch)
        );
    }
}
