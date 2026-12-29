using UnityEngine;

// KI-PLAN 20: Der Flug der Eiszelle. Sie prallt an Planeten, Meteoriten, Sternen und Raumschiffen ab, dreht sich dabei immer
// schneller und schlägt mit Überschall auf dem Autoplaneten ein. Regler: Debug-Seiten "Cell Tumble" und "Panic Faces".
public sealed partial class Fernlicht
{
    const int HitPlanet = 0,
        HitRock = 1,
        HitStar = 2,
        HitShower = 3,
        HitShip = 4,
        HitKinds = 5;

    int cellHits; // bisherige Zusammenstöße
    float podSpin, // Drehung der Zelle (Grad/s)
        lastHitTime = -9,
        heroMouth,
        friendMouth,
        heroScream,
        friendScream;
    int heroCall,
        friendCall;
    float hornWait;

    static readonly string[] HeroCries = { "voyagerCry", "ahhCryC", "ahhCryD" },
        FriendCries = { "ahhCryB", "ahhCryD", "ahhCryC" };

    int HitCount => Mathf.Clamp(Whole(cfg.hitCount), 1, 40);

    /// <summary>Zeitpunkt des Zusammenstoßes k ab 1. Die Abstände werden immer kürzer.</summary>
    float HitMoment(int k) => .88f * cfg.podJourney * Mathf.Pow(k / (float)HitCount, .72f) * .98f;

    float FlightPart(float t)
    {
        float q = Sat(t / Max(.1f, cfg.podJourney));
        return Lerp(q, Mathf.Pow(q, Max(1, cfg.flightRush)), .8f);
    }

    /// <summary>Seitliche Lage am Zusammenstoß k. Vor dem ersten und nach dem letzten ist die Zelle auf Kurs.</summary>
    Vector3 HitSide(int k)
    {
        if (k <= 0 || k > HitCount)
            return Vector3.zero;
        float a = k * 2.399f + .5f * Scatter(k);
        return new Vector3(Cos(a), .72f * Sin(a), 0) * (cfg.hitWidth * (.7f + .5f * Scatter(k + 40)));
    }

    Vector3 SpaceEnd => LandingSpot + Vector3.up * (cfg.podApproach + 120);

    Vector3 SpacePoint(float t)
    {
        int next = 1;
        while (next <= HitCount && HitMoment(next) < t)
            next++;
        float from = next == 1 ? 0 : HitMoment(next - 1),
            to = next > HitCount ? cfg.podJourney : HitMoment(next),
            q = Sat((t - from) / Max(.01f, to - from));
        Vector3 side = Vector3.Lerp(HitSide(next - 1), HitSide(next), q);
        return SpaceEnd + side + Vector3.back * (cfg.flightLong * (1 - FlightPart(t)));
    }

    /// <summary>0 bis 1: Überschallflug mit Feuerschweif am Ende der Reise und im Sturz auf den Planeten.</summary>
    float Hyper =>
        courtScene == DescentScene ? 1
        : courtScene != SpaceScene ? 0
        : Smooth01(Sat((courtClock / Max(.1f, cfg.podJourney) - cfg.hyperPart) / .12f));

    void StartTumble()
    {
        cellHits = cellBooms = 0;
        lastHitTime = -9;
        podCentre = SpacePoint(0);
    }

    void TickTumble(float dt)
    {
        podCentre = SpacePoint(courtClock);
        while (cellHits < HitCount && courtClock >= HitMoment(cellHits + 1))
            HitSpace(++cellHits);
        if (Hyper > .02f)
            Cue(ExtraSound.HyperLoop, "hyperRoar", podCentre, true);
    }

    void HitSpace(int k)
    {
        lastHitTime = courtClock;
        impactStrength = cfg.podImpact * Lerp(.7f, 1.2f, k / (float)HitCount);
        Cue(ExtraSound.SpaceHit, "spaceHit", podCentre);
        CellBoom(Lerp(.75f, 1, k / (float)HitCount));
        if (k % HitKinds == HitShip)
            Cue(ExtraSound.CarHorn, "carHorn", podCentre);
        Vector3 away = -HitSide(k).normalized;
        for (int i = 0; i < 2; i++)
        {
            // Der Stoß wirft die Insassen in Richtung des Hindernisses
            inertia[i] -= away * (cfg.podSpeed * (.8f - .25f * i));
            inertia[i].y += 1.5f * (Scatter(k + i * 9) - .5f);
        }
        Vector3 spot = podCentre - away * PodScale;
        Burst(spot.x, spot.y, spot.z, "kitGlowFlake", Whole(cfg.hitSparks), .16f);
        // Bei jedem Schlag kippt auch die Drehachse
        heroCry = Min(heroCry, .08f);
        friendCry = Min(friendCry, .3f);
    }

    /// <summary>Die Drehung der Eishülle nimmt mit jedem Aufprall zu und läuft erst im Krater aus.</summary>
    void SpinPod(float dt)
    {
        Vector3 turn = new Vector3(cfg.podPitch, cfg.podYaw, cfg.podRoll);
        float wanted = Min(cfg.spinMax, turn.magnitude * cfg.spinStart * Mathf.Pow(Max(1, cfg.spinGrow), cellHits));
        if (mild)
            wanted = Min(wanted, 90);
        if (courtScene == LaunchScene)
            wanted *= Sat(courtClock * 2);
        if (courtScene == SkidScene)
        {
            float k = Sat(courtClock / Max(.01f, cfg.podSkid));
            podSpin *= Mathf.Exp(-3.2f * dt);
            podTurn = Quaternion.Slerp(podTurn, CrashTurn, Sat(dt * 9 * Sq(k)));
        }
        else
            podSpin = Lerp(podSpin, wanted, Sat(dt * 5));
        if (turn.sqrMagnitude < .01f)
            return;
        Vector3 axis = Quaternion.Euler(67 * cellHits, 41 * cellHits, 0) * turn.normalized;
        podTurn = Quaternion.Normalize(Quaternion.AngleAxis(podSpin * dt, axis) * podTurn);
    }

    /// <summary>Die Insassen taumeln eigenständig in der Zelle, ihr Gesicht bleibt meist zur Kamera gewandt.</summary>
    Quaternion RiderTurn(int i)
    {
        if (AfterCrash)
            return rescueTurn[i];
        float wild =
            courtScene == LaunchScene ? .4f * Sat(courtClock)
            : courtScene == SpaceScene ? .45f + .55f * Sat(courtClock / Max(.1f, cfg.podJourney))
            : courtScene == DescentScene ? 1
            : courtScene == SkidScene ? Sq(1 - Sat(courtClock / Max(.01f, cfg.podSkid)))
            : 0;
        float face = courtScene >= SpaceScene ? 180 : 0,
            t = clock * (1 + wild) + i * 2.4f,
            throwTurn = cfg.riderTumble * wild * (mild ? .35f : 1);
        return Quaternion.Euler(0, face, 0)
            * Quaternion.Euler(
                throwTurn * .55f * Sin(t * 1.9f),
                throwTurn * .8f * Sin(t * 1.3f + 1),
                throwTurn * Sin(t * 1.6f + 2 * i)
            );
    }

    void TickCries(float dt)
    {
        heroCry -= dt;
        friendCry -= dt;
        heroScream -= dt;
        friendScream -= dt;
        if (heroCry <= 0)
        {
            string call = HeroCries[heroCall++ % HeroCries.Length];
            Cue(ExtraSound.HeroYell, call, HeroPoint);
            heroScream = CallLength(call);
            heroCry = heroScream + BetweenTimes(cfg.heroCryMin, cfg.heroCryMax);
        }
        if (friendCry <= 0)
        {
            string call = FriendCries[friendCall++ % FriendCries.Length];
            Cue(ExtraSound.InuitYell, call, HeroPoint);
            friendScream = CallLength(call);
            friendCry = friendScream + BetweenTimes(cfg.inuitCryMin, cfg.inuitCryMax);
        }
        heroMouth = Mathf.MoveTowards(heroMouth, heroScream > .2f ? 1 : 0, dt * 7);
        friendMouth = Mathf.MoveTowards(friendMouth, friendScream > .2f ? 1 : 0, dt * 7);
    }

    float CallLength(string clip) =>
        clips.TryGetValue(clip, out AudioClip audio) && audio ? audio.length : 1.2f;

    /// <summary>Der offene Mund bewegt sich mit dem Schrei, dazwischen bleibt er vor Schreck stehen.</summary>
    void DrawScream(float turn, float nod, float tilt, float open)
    {
        Matrix4x4 saved = parent;
        float shiver = open * .06f * Sin(clock * 41);
        parent =
            saved
            * Matrix4x4.TRS(new Vector3(0, .756f, .041f), Rotation(turn, nod, tilt), Vector3.one)
            * Matrix4x4.Translate(new Vector3(0, -.112f - .012f * open, .182f));
        float size = cfg.panicFace;
        Put(
            "panicMouth",
            0,
            0,
            0,
            0,
            0,
            0,
            size * (.78f - .1f * open),
            size * (Lerp(cfg.mouthRest, cfg.mouthScream, open) + shiver),
            size,
            true
        );
        parent = saved;
    }

    Vector3 DescentPoint(float k)
    {
        // Schräg aus dem Himmel über den Schrottplatz, die Kamera wartet unten
        Vector3 from = new Vector3(-.42f * cfg.podApproach, cfg.podApproach, 1.05f * cfg.podApproach);
        return LandingSpot + new Vector3(0, 0, .35f * cfg.skidLength) + from * (1 - Mathf.Pow(k, 1.25f));
    }

    void HitCarPlanet()
    {
        flashWhite = flashes ? .8f : .15f;
        Sound("ufoCrash", 1);
        CellBoom(1.25f);
        heroCry = friendCry = .1f;
        Vector3 at = LandingSpot;
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.047f;
            Burst(at.x + 2 * Cos(a), at.y, at.z + 2 * Sin(a), "ember", 12, .3f);
            Burst(at.x + 2 * Cos(a), at.y - .8f, at.z + 2 * Sin(a), "kitGlowSpark", 8, .2f);
        }
    }

    // ---------------------------------------------------------------- Darstellung im All

    void DrawTumbleSpace(Vector3 eye)
    {
        float t = courtClock,
            path = FlightPart(t),
            hyper = Hyper;
        ExtraPiece("spaceDome", eye, Quaternion.identity, Vector3.one * 310);
        for (int k = 1; k <= HitCount; k++)
        {
            float moment = HitMoment(k),
                since = t - moment;
            Vector3 side = HitSide(k),
                outward = side.normalized,
                spot = SpacePoint(moment);
            if (spot.z - eye.z > 275 || spot.z - eye.z < -40)
                continue;
            DrawObstacle(k, spot, outward, since);
        }
        // Ferne Planeten ziehen seitlich vorbei
        for (int i = 0; i < Whole(cfg.planetCount); i++)
        {
            float z = (i + .6f) / Max(1, cfg.planetCount) * cfg.flightLong;
            Vector3 p = SpaceEnd + new Vector3((i % 2 == 0 ? 1 : -1) * (48 + 26 * Scatter(i)), 40 * (Scatter(i + 7) - .5f), z - cfg.flightLong);
            if (p.z - eye.z > -30 && p.z - eye.z < 280)
                Obj(i % 3 == 2 ? "knightOrb" : "passingOrb", p.x, p.y, p.z, i + .1f * t, 12 + 10 * Scatter(i + 3));
        }
        // Der Autoplanet wächst aus der Ferne heran
        Vector3 globe = SpaceEnd + new Vector3(0, -14, 95) - eye;
        float far = globe.magnitude,
            near = Min(far, 270);
        Vector3 place = eye + globe * (near / far);
        Obj("roadGlobe", place.x, place.y, place.z, .3f + .05f * t, 74 * near / far);
        float stretch = mild ? .15f : cfg.starLength * (1 + 9 * hyper + 3 * path);
        for (int i = 0; i < Whole(cfg.starStreaks); i++)
        {
            float z = Mathf.Repeat(i * 61.8f - path * cfg.flightLong * 1.02f, 170) - 25,
                a = i * 2.4f,
                r = 11 + 34 * Scatter(i + 90);
            Vector3 p = podCentre + new Vector3(r * Cos(a), r * .8f * Sin(a), z);
            Bar("ionRay", p, p + Vector3.forward * stretch, .04f + .03f * hyper);
        }
        DrawFireTrail(hyper, Vector3.back);
        float flash = Sat(1 - (t - lastHitTime) * 4);
        if (flash > 0)
            DrawGlow(podCentre + HitSide(cellHits).normalized * PodScale, 4 + 5 * flash, (flashes ? 1.3f : .3f) * flash, new Color(.75f, .95f, 1));
    }

    void DrawObstacle(int k, Vector3 spot, Vector3 outward, float since)
    {
        float after = Max(0, since),
            size = cfg.obstacleSize * (.8f + .5f * Scatter(k + 20));
        switch (k % HitKinds)
        {
            case HitPlanet:
            {
                float r = 9 * size;
                Vector3 at = spot + outward * (PodScale + r);
                ExtraPiece(k % 2 == 0 ? "passingOrb" : "knightOrb", at, Quaternion.Euler(12, 30 * k + 9 * clock, 8), Vector3.one * r);
                break;
            }
            case HitRock:
            {
                Vector3 at = spot + outward * (PodScale + 2.6f * size + 16 * after);
                ExtraPiece("skyRock", at, Quaternion.Euler(clock * 50, clock * 71, k), Vector3.one * (2.8f * size));
                for (int i = 0; i < 7; i++)
                {
                    float a = i * .9f + k;
                    Vector3 bit = at + new Vector3(Cos(a), Sin(a * 1.7f), Sin(a)) * ((3.6f + 14 * after) * size);
                    ExtraPiece("skyRock", bit, Quaternion.Euler(90 * a, clock * 90, 0), Vector3.one * (.5f + .5f * Scatter(i + k)) * size);
                }
                break;
            }
            case HitStar:
            {
                Vector3 at = spot + outward * (PodScale + 2.4f * size + 9 * after);
                ExtraPiece("skyStar", at, Quaternion.Euler(0, 180, 20 * Sin(clock * 3) + 500 * after), Vector3.one * (2.6f * size));
                DrawGlow(at, 9 * size, .6f, new Color(1, .8f, .3f));
                break;
            }
            case HitShower:
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 2.4f,
                        r = 1 + 3.4f * Scatter(i + k);
                    Vector3 at =
                        spot
                        + outward * (PodScale + 2 + 12 * after)
                        + new Vector3(Cos(a) * r, Sin(a) * r, 5 * (Scatter(i) - .5f)) * (1 + 3 * after)
                        + new Vector3(-9, 6, 0) * (Mathf.Repeat(clock * .5f + i * .13f, 1) - .5f);
                    ExtraPiece("skyStar", at, Quaternion.Euler(0, 180, 200 * clock + 40 * i), Vector3.one * (.55f * size));
                    Bar("ionRay", at, at + new Vector3(3.2f, -2.1f, 0), .07f);
                    DrawGlow(at, 1.8f, .5f, new Color(1, .85f, .45f));
                }
                break;
            default:
            {
                Vector3 at = spot + outward * (PodScale + 2.1f * size + 13 * after) + Vector3.forward * (6 * after);
                ExtraPiece(
                    "skyShip",
                    at,
                    Quaternion.Euler(8, 180 + 24 * Scatter(k) + 260 * after, 14 + 340 * after),
                    Vector3.one * (1.7f * size)
                );
                DrawGlow(at + Vector3.forward * 5 * size, 3.4f, .8f, new Color(1, .5f, .16f));
                break;
            }
        }
    }

    /// <summary>Feuerschweif gegen die Flugrichtung und glühende Stoßwelle vor der Zelle.</summary>
    void DrawFireTrail(float power, Vector3 back, float reach = 15, float wide = 1)
    {
        power *= cfg.fireTrail;
        if (power <= .01f)
            return;
        Vector3 side = Vector3.Cross(back, Mathf.Abs(back.y) > .9f ? Vector3.right : Vector3.up).normalized,
            up = Vector3.Cross(side, back);
        int count = mild ? 14 : 34;
        for (int i = 0; i < count; i++)
        {
            float q = Mathf.Repeat(i / (float)count + clock * 2.6f, 1),
                a = i * 2.4f + clock * 7,
                r = PodScale * (.95f - .55f * q);
            Vector3 at = podCentre + back * (q * reach) + (side * Cos(a) + up * Sin(a)) * r;
            DrawGlow(
                at,
                wide * (3.1f - 2.1f * q) * (.6f + .4f * power),
                (.62f - .56f * q) * power,
                Color.Lerp(new Color(1, .82f, .3f), new Color(1, .2f, .06f), q * 1.4f)
            );
        }
        for (int i = 0; i < 12; i++)
        {
            float a = i * .5236f + clock * 3;
            Vector3 rim = podCentre - back * (.72f * PodScale) + (side * Cos(a) + up * Sin(a)) * (1.05f * PodScale);
            DrawGlow(rim, 1.5f, .3f * power, new Color(1, .55f, .2f));
        }
    }
}
