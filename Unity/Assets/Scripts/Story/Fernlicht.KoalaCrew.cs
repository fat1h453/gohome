using UnityEngine;

// Mannschaft des Piratenschiffs: Koalas mit Säbeln als Armen und zwei Holzbeinen, dazu der Kapitän, ein
// Eukalyptus-Bambus-Stäbchen mit Augenklappe und Kanonenhand. Jeder Treffer stößt einen Koala zurück. Wer dabei über
// die Reling gerät oder genug abbekommen hat, fliegt über Bord.
public sealed partial class Fernlicht
{
    const float BladeWindup = .5f, // Ausholen vor dem Hieb (s)
        BladeSeconds = .95f;
    static readonly Vector3 CaptainSpot = new Vector3(0, 0, -10.4f);

    class Koala
    {
        public Vector3 at; // relativ zum Schiff
        public Vector3 push;
        public float dir;
        public float stride;
        public float pace;
        public int hits;
        public float hurt; // Restzeit des Zurückzuckens
        public float swing = -1; // Zeit im Hieb, unter 0 = keiner
        public float wait; // Pause bis zum nächsten Hieb
        public bool landed;
        public bool over; // über Bord
        public float overTime;
        public Vector3 spin;
    }

    Koala[] crew = new Koala[0];
    float captainAim; // Zeit bis zum nächsten Schuss
    int captainShots;
    float captainHurt;
    float captainKick; // Rückstoß seiner Kanone
    Vector3 ballAt;
    Vector3 ballWay;
    float ballTime; // Restzeit der fliegenden Kugel, 0 = keine
    bool ballForUfo;

    int CrewLeft
    {
        get
        {
            int left = 0;
            foreach (Koala k in crew)
                left += k.over ? 0 : 1;
            return left;
        }
    }

    void ResetCrew()
    {
        crew = new Koala[Mathf.Clamp(Whole(cfg.koalaCount), 1, 14)];
        for (int i = 0; i < crew.Length; i++)
            crew[i] = new Koala
            {
                at = new Vector3((i % 3 - 1) * 2.3f, 0, 3.5f + 2 * (i / 3) + .7f * (i % 2)),
                dir = 3.1415927f,
                wait = 1 + .5f * i,
                stride = i,
            };
        captainAim = 3;
        captainShots = 0;
        captainHurt = captainKick = ballTime = 0;
    }

    void TickCrew(float dt)
    {
        for (int i = 0; i < crew.Length; i++)
            TickKoala(crew[i], i, dt);
        TickCaptain(dt);
    }

    void TickKoala(Koala k, int number, float dt)
    {
        if (k.over)
        {
            // Der Fahrtwind reißt ihn nach hinten fort
            k.overTime += dt;
            k.push += new Vector3(0, -7, -9) * dt;
            k.at += k.push * dt;
            return;
        }
        k.hurt = Max(0, k.hurt - dt);
        k.wait -= dt;
        k.at += k.push * dt;
        k.push *= Mathf.Exp(-3.2f * dt);
        if (k.push.sqrMagnitude > 2 && ShipRail(k.at.x, k.at.z) > -.15f)
        {
            Overboard(k, k.push.normalized);
            return;
        }
        var me = new Vector3(x - RealmX, 0, z - ShipZ);
        Vector3 way = me - k.at;
        way.y = 0;
        float gap = way.magnitude,
            pace = 0;
        if (k.hurt <= 0)
            k.dir += Delta(Atan2(way.x, way.z) - k.dir) * Sat(dt * 6);
        if (k.swing >= 0)
            SwingBlades(k, gap, dt);
        else if (k.hurt <= 0 && story == StoryShip)
        {
            // Nur zwei greifen gleichzeitig an, die anderen lauern in Reichweite
            bool front = Attackers(k) < 2;
            float keep = front ? 1.25f : 3 + .4f * (number % 3);
            if (gap > keep)
                pace = cfg.koalaPace;
            else if (gap < keep - .6f && !front)
                pace = -.5f * cfg.koalaPace;
            if (front && gap < 1.55f && k.wait <= 0)
            {
                k.swing = 0;
                k.landed = false;
                Sound("koalaCry", .4f);
            }
        }
        Vector3 step = gap > .01f ? way / gap * (pace * dt) : Vector3.zero;
        foreach (Koala other in crew)
        {
            Vector3 off = k.at - other.at;
            if (other != k && !other.over && off.sqrMagnitude < 1.1f && off.sqrMagnitude > .0001f)
                step += off.normalized * dt;
        }
        step += AroundGunners(k.at, way) * (Max(.6f, Abs(pace)) * dt);
        // Lebende Koalas gehen nicht von selbst über die Reling und nicht durch den Mast
        // Wer nach einem Stoß schon am Rand steht, darf jeden Schritt machen, der davon wegführt
        float allowed = Max(-2.5f, ShipEdge(k.at.x, k.at.z) - .0001f);
        if (ShipEdge(k.at.x + step.x, k.at.z + step.z) < allowed)
            k.at += step;
        else if (ShipEdge(k.at.x + step.x, k.at.z) < allowed)
            k.at.x += step.x;
        else if (ShipEdge(k.at.x, k.at.z + step.z) < allowed)
            k.at.z += step.z;
        k.pace = Lerp(k.pace, Abs(pace) / Max(.1f, cfg.koalaPace), dt * 8);
        k.stride += dt * 9 * k.pace;
    }

    int Attackers(Koala me)
    {
        int ahead = 0;
        float mine = Dist(x - RealmX - me.at.x, z - ShipZ - me.at.z);
        foreach (Koala k in crew)
            if (k != me && !k.over && Dist(x - RealmX - k.at.x, z - ShipZ - k.at.z) < mine)
                ahead++;
        return ahead;
    }

    void SwingBlades(Koala k, float gap, float dt)
    {
        k.swing += dt;
        if (!k.landed && k.swing >= BladeWindup)
        {
            k.landed = true;
            Sound("bladeWhoosh", .4f);
            if (gap < 1.95f && Abs(y) < 1.2f)
            {
                Assault("koala", HeroPoint - Rotation(k.dir, 0, 0) * Vector3.forward, cfg.koalaDamage);
                u += Sin(k.dir) * 3;
                w += Cos(k.dir) * 3;
            }
        }
        if (k.swing < BladeSeconds)
            return;
        k.swing = -1;
        k.wait = cfg.koalaRest * (.8f + .5f * Scatter(k.hits + Whole(clock)));
    }

    /// <summary>Faustschlag an Deck: trifft den nächsten Koala vor der Figur.</summary>
    void PunchCrew()
    {
        var me = new Vector3(x - RealmX, 0, z - ShipZ);
        var ahead = new Vector3(Sin(yaw), 0, Cos(yaw));
        Koala best = null;
        float closest = cfg.punchReach;
        foreach (Koala k in crew)
        {
            Vector3 way = k.at - me;
            if (k.over || way.magnitude > closest || Vector3.Dot(way.normalized, ahead) < .35f)
                continue;
            closest = way.magnitude;
            best = k;
        }
        if (best != null)
            HitKoala(best, (best.at - me).normalized, 1);
        else if (Vector3.Distance(me, CaptainSpot) < cfg.punchReach)
            HitCaptain();
    }

    bool SnowballHitsCrew(Vector3 delta)
    {
        var ship = new Vector3(RealmX, 0, ShipZ);
        foreach (Koala k in crew)
        {
            if (k.over || !Crosses(snowballPosition, delta, ship + k.at + Vector3.up * .95f, .7f))
                continue;
            Vector3 way = delta;
            way.y = 0;
            HitKoala(k, way.normalized, cfg.koalaSnowPush);
            Burst(ship.x + k.at.x, 1, ship.z + k.at.z, "flake", 12, .13f);
            return true;
        }
        if (!Crosses(snowballPosition, delta, ship + CaptainSpot + Vector3.up * 1.2f, .5f))
            return false;
        HitCaptain();
        return true;
    }

    void HitKoala(Koala k, Vector3 way, float power)
    {
        k.hits++;
        k.hurt = .55f;
        k.swing = -1;
        k.wait = Max(k.wait, .7f);
        k.push = way * (cfg.koalaPush * power);
        shake = Max(shake, .05f);
        SoundAt("koalaYelp", .7f, RealmX + k.at.x, 1, ShipZ + k.at.z);
        Sound("hit", .5f);
        if (k.hits >= Whole(cfg.koalaHits))
            Overboard(k, way);
    }

    void Overboard(Koala k, Vector3 way)
    {
        k.over = true;
        k.overTime = 0;
        // Immer im Bogen über die nähere Reling
        float side = Abs(way.x) > .25f ? Mathf.Sign(way.x) : Mathf.Sign(k.at.x + .01f);
        k.push = new Vector3(side * 9, 7.5f, way.z * 3);
        k.spin = new Vector3(300, 90, 220) * (1 + .3f * Scatter(k.hits + 5));
        SoundAt("koalaFall", .8f, RealmX + k.at.x, 1, ShipZ + k.at.z);
    }

    /// <summary>Der Kapitän bleibt bis zuletzt am Steuer, ein Treffer verdirbt ihm nur den nächsten Schuss.</summary>
    void HitCaptain()
    {
        captainHurt = 1;
        captainAim = Max(captainAim, 2.5f);
        Sound("captainRattle", .6f);
    }

    /// <summary>Er feuert auf das UFO, jeder dritte Schuss gilt der Figur.</summary>
    void TickCaptain(float dt)
    {
        captainHurt = Max(0, captainHurt - dt * 1.4f);
        captainKick = Max(0, captainKick - dt * 3);
        captainAim -= dt;
        var ship = new Vector3(RealmX, 0, ShipZ);
        if (ballTime > 0)
        {
            ballTime -= dt;
            ballAt += ballWay * dt;
            if (ballForUfo && Vector3.Distance(ballAt, UfoAt) < 5)
            {
                ballTime = 0;
                ufoJolt = 1;
                Burst(ballAt.x, ballAt.y, ballAt.z, "ember", 16, .2f);
                Sound("ufoHit", .4f);
            }
            else if (!ballForUfo && Vector3.Distance(ballAt, new Vector3(x, y + 1, z)) < .8f)
            {
                ballTime = 0;
                Burst(ballAt.x, ballAt.y, ballAt.z, "ember", 12, .16f);
                Assault("captain", ballAt, cfg.captainDamage);
            }
        }
        if (captainAim > 0 || shipLeft > 0 || story == StoryWake)
            return;
        captainAim = Max(1, cfg.captainPause);
        captainShots++;
        captainKick = 1;
        ballForUfo = story != StoryShip || captainShots % 3 != 0;
        Vector3 target = ballForUfo ? UfoAt : new Vector3(x, y + 1, z);
        ballAt = ship + CaptainSpot + new Vector3(0, 1.1f, 0);
        Vector3 way = (target - ballAt).normalized;
        ballAt += way * .9f;
        ballWay = way * (ballForUfo ? 26 : cfg.captainBall);
        ballTime = 3;
        Sound("cannonShot", .5f);
        Burst(ballAt.x, ballAt.y, ballAt.z, "ember", 10, .16f);
    }

    // ---------------------------------------------------------------- Darstellung

    void DrawCrew()
    {
        for (int i = 0; i < crew.Length; i++)
            if (!crew[i].over || crew[i].overTime < 5)
                DrawKoala(crew[i], i);
        DrawCaptain();
        if (ballTime <= 0)
            return;
        Obj("coal", ballAt.x, ballAt.y, ballAt.z, clock * 5, .34f);
        DrawGlow(ballAt, 1.3f, .6f, new Color(1, .5f, .2f));
    }

    void DrawKoala(Koala k, int number)
    {
        float hop = .06f * Abs(Sin(k.stride)) * k.pace,
            lean = .12f * k.pace - .5f * Curve(Sat(k.hurt * 2)),
            raise = k.swing < 0 ? 0 : Curve(Sat(k.swing / BladeWindup)),
            chop = k.swing < 0 ? 0 : Curve(Sat((k.swing - BladeWindup + .1f) / .14f)),
            calm = k.swing < 0 ? 0 : Curve(Sat((k.swing - .75f) / .2f));
        parent = Matrix4x4.TRS(
            new Vector3(RealmX, 0, ShipZ - shipLeft) + k.at + Vector3.up * (.52f + hop),
            k.over
                ? Quaternion.Euler(k.spin * k.overTime)
                : Rotation(k.dir, lean, .1f * Sin(k.stride) * k.pace),
            Vector3.one * cfg.koalaSize
        );
        Matrix4x4 hip = parent;
        Part("koalaBody", 0, 0, 0, 0, 0);
        for (int s = -1; s <= 1; s += 2)
        {
            float step = k.over
                ? .8f * Sin(clock * 14 + s)
                : .55f * Sin(k.stride + (s > 0 ? 0 : 3.14f)) * k.pace;
            Part("koalaPeg", .15f * s, -.04f, 0, step - lean, 0);
            // Säbel: gekreuzt drohen, über den Kopf heben, nach vorne herabhauen
            float arm = Lerp(-1.05f + .12f * Sin(clock * 3 + number + s), -2.9f, raise);
            arm = Lerp(arm, -.7f, chop);
            arm = Lerp(arm, -1.05f, calm);
            if (k.over)
                arm = -2.6f + .7f * Sin(clock * 16 + s);
            Put(
                "koalaBlade",
                .32f * s,
                .44f,
                0,
                .25f * s,
                arm,
                .3f * s * (1 - chop),
                1,
                1,
                1,
                true
            );
            parent = hip;
        }
        parent =
            hip
            * Matrix4x4.TRS(
                new Vector3(0, .56f, .02f),
                Quaternion.Euler(
                    57 * (-lean * .6f + .06f * Sin(clock * 2 + number)),
                    0,
                    5 * Sin(clock * 1.3f + number)
                ),
                Vector3.one
            );
        Part("koalaHead", 0, 0, 0, 0, 0);
        Part(number % 2 == 0 ? "koalaScarfA" : "koalaScarfB", 0, 0, 0, 0, 0);
    }

    void DrawCaptain()
    {
        Vector3 at = new Vector3(RealmX, 0, ShipZ - shipLeft) + CaptainSpot,
            look = (ballForUfo ? UfoAt : new Vector3(x, 1, z)) - at;
        float turn = Atan2(look.x, look.z);
        parent = Matrix4x4.TRS(
            at,
            Rotation(
                turn,
                .05f * Sin(clock * 1.7f) - .2f * captainKick,
                .5f * captainHurt * Sin(clock * 26)
            ),
            Vector3.one * cfg.captainSize
        );
        Part("captainBody", 0, 0, 0, 0, 0);
        Put(
            "captainCannon",
            .13f,
            1.12f,
            -.16f * captainKick,
            0,
            -.05f - .3f * captainKick,
            0,
            1,
            1,
            1,
            true
        );
    }
}
