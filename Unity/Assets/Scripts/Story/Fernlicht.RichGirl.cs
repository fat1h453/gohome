using System.Collections.Generic;
using UnityEngine;

// Das hochnäsige Rich Girl auf der Party: Es mustert das Motorrad, streichelt es mit dem Scheibenwischer, das Motorrad reißt
// das Auge auf und springt zum ersten Mal. Die Landung löst den Champagnerknall aus: Benzin spritzt, das Motorrad wird etwas
// sauberer und kann ab dann selbst springen. Ablauf in TickGirl je Simulationsschritt, girlClock = Zeit in der Szene.
// Lageplan, Zeiten und Maße: mds/PARTY.md, Modelle: Blender/build_party.py. Regler: Debug-Seite "Rich Girl".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float girlLids = 8; // Grad, mehr = weiter zu
        public float girlHead = 5; // Grad, gehobene Nase
        public float girlHair = 4; // Grad Schwung
        public float girlAuto = 3; // s Stehen, bis es von selbst losgeht
        public float girlSayEvery = 11; // s
        public float petFar = 3.7f; // m, Abstand der Kamera zum Berührpunkt
        public float petHigh = 1.5f; // m über dem Deck
        public float petAngle = 22; // Grad von der Motorradnase zum Rich Girl hin
        public float petTime = 3.2f; // s
        public float petStrokes = 3;
        public float petEyes = 1.18f;
        public float petHopAt = 1.4f; // s nach der ersten Berührung
        public float petVolume = .5f;
        public float champPower = 1; // Stärke des Knalls
        public float champSpray = 1;
        public float champTime = 1.6f; // s
        public float champCork = 7; // m/s
        public float champPopVolume = 1;
        public float champFizzVolume = .8f;
    }

    IEnumerable<Tool> GirlTools()
    {
        const string page = "Rich Girl";
        yield return Cfg(page, nameof(Tuning.girlLids), "Eyelids lowered by", "°", -20, 50);
        yield return Cfg(page, nameof(Tuning.girlHead), "Nose up in the air", "°", 0, 8);
        yield return Cfg(page, nameof(Tuning.girlHair), "Hair sways", "°", 0, 5);
        yield return Cfg(page, nameof(Tuning.girlAuto), "Scene starts by itself after standing for", "s", .5f, 20);
        yield return Cfg(page, nameof(Tuning.girlSayEvery), "Comments on you every", "s", 4, 60);
        yield return Cfg(page, nameof(Tuning.petFar), "Stroking camera: distance", "m", 2.2f, 7);
        yield return Cfg(page, nameof(Tuning.petHigh), "Stroking camera: height", "m", .5f, 4);
        yield return Cfg(page, nameof(Tuning.petAngle), "Stroking camera: angle", "°", -60, 70);
        yield return Cfg(page, nameof(Tuning.petTime), "Stroking takes", "s", 1, 10);
        yield return Cfg(page, nameof(Tuning.petStrokes), "Strokes", "", 1, 8, whole: true);
        yield return Cfg(page, nameof(Tuning.petEyes), "Bike eye when touched", "x", 1, 1.3f);
        yield return Cfg(page, nameof(Tuning.petVolume), "Wiper squeak volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.petHopAt), "First jump after the touch", "s", .2f, 6);
        yield return Cfg(page, nameof(Tuning.joyHigh), "First jump: height", "m", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.joyHops), "First jump: hops", "", 1, 5, whole: true);
        yield return Cfg(page, nameof(Tuning.champPower), "Champagne bang: strength", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.champSpray), "Petrol spray: amount", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.champTime), "Foam lasts", "s", .4f, 5);
        yield return Cfg(page, nameof(Tuning.champCork), "Cork flies at", "m/s", 2, 14);
        yield return Cfg(page, nameof(Tuning.champPopVolume), "Bang volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.champFizzVolume), "Fizz volume", "x", 0, 1.5f);
    }

    static readonly Vector2 GirlSpot = new Vector2(2.75f, 1.62f), // Blick nach -x
        GirlMark = new Vector2(0, 1); // hier hält das Motorrad
    const float GirlReach = 1.8f, // s: Wischer fährt aus
        GirlTouch = 2.8f;

    float girlClock = -1, // Zeit in der Szene, -1 = keine
        girlWait, // Standzeit auf der Marke
        girlSay,
        girlTurnFrom,
        jumpHint; // s, die der Sprunghinweis noch steht
    Vector3 girlFrom;
    bool girlMet; // die Szene ist gelaufen
    int girlLine;

    float GirlStroked => GirlTouch + Max(1, cfg.petTime);
    float GirlHop => GirlTouch + Min(cfg.petHopAt, Max(1, cfg.petTime) - .3f);
    float GirlPop => Max(GirlStroked, GirlHop + 1.2f) + 1;
    float GirlEnd => GirlPop + Max(3.5f, cfg.champTime + 1.5f);

    void CalmGirl()
    {
        girlClock = -1;
        girlWait = girlSay = jumpHint = 0;
    }

    bool OnGirlMark(Vector2 me) =>
        Abs(me.x - GirlMark.x) < .9f && Abs(me.y - GirlMark.y) < 1.3f && Abs(bikeSpeed) < 1 && !bikeAir && Abs(Mathf.DeltaAngle(bikeTurn, 0)) < 35;

    /// <summary>me: Motorrad ab Deckmitte.</summary>
    void TickGirl(Vector2 me, float dt)
    {
        jumpHint = Max(0, jumpHint - dt);
        girlSay -= dt;
        // Der Kellner fährt auch nach einem Abbruch von selbst zurück
        bool serves = girlClock >= GirlReach && girlClock < GirlPop + 1.9f;
        waiterWay = Mathf.MoveTowards(waiterWay, serves ? 1 : 0, dt / 2.4f);
        if (girlClock < 0)
        {
            bool here = !girlMet && OnGirlMark(me) && !BikeBusy;
            girlWait = here && Abs(bikeSpeed) < .4f ? girlWait + dt : 0;
            // Wer schon springen kann (alter Spielstand), trifft sie nur auf Wunsch
            if (here && (use || !bikeJumps && girlWait >= cfg.girlAuto))
            {
                use = false;
                girlClock = 0;
                girlWait = 0;
                girlFrom = bikeAt;
                girlTurnFrom = bikeTurn;
                bikeSpeed = 0;
                Remark("girl.look", 2.6f);
                return;
            }
            if (girlSay <= 0 && feedbackTimer <= 0 && partyClock > 5 && (me - GirlSpot).magnitude < 7)
            {
                girlSay = Max(3, cfg.girlSayEvery);
                Remark("girl.idle" + girlLine++ % 3, 2.8f);
            }
            return;
        }
        float before = girlClock;
        girlClock += dt;
        bikeSpeed = 0;
        float slide = Smooth01(Sat(girlClock / .6f));
        bikeAt = Vector3.Lerp(girlFrom, DeckSpot(GirlMark.x, GirlMark.y), slide);
        bikeTurn = Mathf.LerpAngle(girlTurnFrom, 0, slide);
        bool At(float time) => before < time && girlClock >= time;

        if (use && before > .4f)
        {
            // Überspringen: derselbe Endstand wie nach der ganzen Szene
            use = false;
            FreeJump();
            EndGirl();
            return;
        }
        if (At(GirlTouch))
        {
            Remark("girl.pet", 2.6f);
            BikeSound("cheer", .5f * cfg.joyVolume);
        }
        float each = Max(1, cfg.petTime) / Max(1, Whole(cfg.petStrokes));
        for (int i = 0; i < Whole(cfg.petStrokes); i++)
            if (At(GirlTouch + each * i))
                BikeSound("wiperRub", cfg.petVolume);
        if (At(GirlHop))
        {
            BikeSound("jet", .35f);
            BikeSound("cheer", cfg.joyVolume);
        }
        for (int i = HopsDone(before - GirlHop); i < HopsDone(girlClock - GirlHop); i++)
        {
            BikeSound("magnetClang", i == 0 ? .7f : .35f);
            bikeSagSpeed += i == 0 ? 1.1f : .5f;
            shake = Max(shake, mild ? 0 : i == 0 ? .14f : .06f);
        }
        if (At(GirlPop))
        {
            FreeJump();
            PartySound("champPop", cfg.champPopVolume * Mathf.Min(1.5f, .4f + .6f * cfg.champPower), DeckSpot(WaiterServes.x, WaiterServes.y, 1.3f));
            PartySound("champFizz", cfg.champFizzVolume, DeckSpot(WaiterServes.x, WaiterServes.y, 1.3f));
            shake = Max(shake, mild ? 0 : .22f * cfg.champPower);
        }
        if (At(GirlPop + 1.8f))
            Remark("girl.after", 2.8f);
        if (girlClock >= GirlEnd)
            EndGirl();
    }

    /// <summary>Der Champagner: etwas sauberer, und ab jetzt kann das Motorrad selbst springen.</summary>
    void FreeJump()
    {
        bikeJumps = true;
        girlMet = true;
        bikeClean = Max(bikeClean, cfg.champClean);
    }

    void EndGirl()
    {
        girlClock = -1;
        bikeAt = DeckSpot(GirlMark.x, GirlMark.y);
        bikeTurn = 0;
        jumpCool = .3f;
        girlSay = 6;
        jumpHint = Max(3, cfg.bikeHintTime);
    }

    // ---------------------------------------------------------------- Aufsprung

    /// <summary>Höhe und Dauer des Hüpfers i: Jeder ist deutlich kleiner als der davor.</summary>
    (float high, float time) Hop(int i)
    {
        float high = cfg.joyHigh * (mild ? .25f : 1) * Mathf.Pow(.3f, i);
        return (high, 2 * Sqrt(2 * high / 9.81f) + .02f);
    }

    int HopsDone(float t)
    {
        int done = 0;
        for (int i = 0; i < Whole(cfg.joyHops) && t >= Hop(i).time; i++)
        {
            t -= Hop(i).time;
            done++;
        }
        return done;
    }

    /// <summary>Höhe des Aufsprungs beim Streicheln.</summary>
    float JoyLift
    {
        get
        {
            float t = girlClock - GirlHop;
            if (girlClock < 0 || t < 0)
                return 0;
            for (int i = 0; i < Whole(cfg.joyHops); i++)
            {
                var (high, time) = Hop(i);
                if (t < time)
                    return 4 * high * (t / time) * (1 - t / time);
                t -= time;
            }
            return 0;
        }
    }

    /// <summary>Das Motorrad reißt das Auge auf: 0 = normal, 1 = weit offen.</summary>
    float BikeShock => girlClock < GirlTouch ? 0 : Sat((girlClock - GirlTouch) / .1f) * (1 - Sat((girlClock - GirlPop - 1.6f) / .2f));

    // ---------------------------------------------------------------- Kamera

    /// <summary>Erst ihr Gesicht, dann seitlich auf Wischer, Auge und Kellner.</summary>
    void GirlCamera()
    {
        Vector3 eye,
            at;
        if (girlClock < GirlReach)
        {
            eye = CarFloor + DeckSpot(-.75f, 3.5f, 1.35f);
            at = CarFloor + DeckSpot(1.25f, 1.55f, 1.05f);
        }
        else
        {
            at = CarFloor + DeckSpot(GirlMark.x + .2f, GirlMark.y + .62f, 1.15f);
            float a = cfg.petAngle * Mathf.Deg2Rad;
            eye = at + new Vector3(Sin(a), 0, Cos(a)) * cfg.petFar;
            eye.y = CarFloor.y + DeckSpot(0, 0).y + cfg.petHigh;
        }
        (cx, cy, cz) = (eye.x, eye.y, eye.z);
        LookAt(at.x, at.y, at.z);
    }

    // ---------------------------------------------------------------- Wischer

    // Weg des Streichelns über Helm und Schirm der Lampe im System von bikeSteer, Normalen dazu. Mit Strahlen gemessen.
    static readonly Vector3[] StrokeAt =
    {
        new Vector3(.21f, 1.141f, .7f),
        new Vector3(.173f, 1.193f, .7f),
        new Vector3(.123f, 1.233f, .7f),
        new Vector3(.1f, 1.245f, .7f),
        new Vector3(0, 1.267f, .7f),
        new Vector3(-.1f, 1.243f, .7f),
    },
        StrokeUp =
        {
            new Vector3(.847f, .53f, -.053f),
            new Vector3(.742f, .671f, .007f),
            new Vector3(.562f, .827f, .029f),
            new Vector3(.307f, .951f, .034f),
            new Vector3(0, 1, .03f),
            new Vector3(-.4f, .916f, .03f),
        };

    /// <summary>Stelle auf dem Helm in der Welt, s = 0 am Rand bis 1 jenseits der Mitte.</summary>
    (Vector3 at, Vector3 up) StrokePoint(float s)
    {
        float q = Sat(s) * (StrokeAt.Length - 1);
        int i = Mathf.Min(StrokeAt.Length - 2, Whole(q));
        Matrix4x4 steer = BikeSteerFrame;
        return (steer.MultiplyPoint3x4(Vector3.Lerp(StrokeAt[i], StrokeAt[i + 1], q - i)), steer.MultiplyVector(Vector3.Lerp(StrokeUp[i], StrokeUp[i + 1], q - i)).normalized);
    }

    float StrokeNow
    {
        get
        {
            float q = Sat((girlClock - GirlTouch) / Max(1, cfg.petTime)) * Max(1, Whole(cfg.petStrokes));
            return .5f - .5f * Cos(q * Mathf.PI);
        }
    }

    /// <summary>0 = Wischer liegt an der Scheibe, 1 = am Motorrad.</summary>
    float WiperOut => girlClock < 0 ? 0 : Smooth01(Sat((girlClock - GirlReach) / (GirlTouch - GirlReach))) * (1 - Smooth01(Sat((girlClock - GirlStroked - .1f) / .9f)));

    /// <summary>Lage des Wischerblatts: in Ruhe schräg an der Scheibe, sonst mit der Lippe auf dem Helm.</summary>
    Matrix4x4 BladePose(Matrix4x4 head, int side, float reach)
    {
        float size = cfg.vehicleScale;
        Vector3 up = new Vector3(0, .77f, .64f),
            along = Vector3.Cross(up, Vector3.Cross(new Vector3(-.35f * side, .64f, -.77f), up)).normalized;
        Matrix4x4 rest = head * Matrix4x4.TRS(new Vector3(.2f * side, 1.245f, .775f) + up * .085f, Quaternion.LookRotation(along, up), Vector3.one);
        if (reach <= 0)
            return rest;
        var (at, normal) = StrokePoint(StrokeNow);
        // Das Blatt liegt längs zum Motorrad und ragt nach vorn, hinten wären die Hände am Lenker
        Vector3 ahead = Vector3.ProjectOnPlane(BikeSteerFrame.MultiplyVector(Vector3.forward), normal).normalized;
        Vector3 hold = at + normal * (.07f * size) + ahead * (.14f * size);
        Vector3 from = rest.GetColumn(3);
        Vector3 spot = Vector3.Lerp(from, hold, reach) + Vector3.up * (.45f * size * Sin(reach * Mathf.PI));
        return Matrix4x4.TRS(spot, Quaternion.Slerp(rest.rotation, Quaternion.LookRotation(ahead, normal), reach), Vector3.one * size);
    }

    void DrawWiper(Matrix4x4 head, int side, float reach)
    {
        float size = cfg.vehicleScale;
        Matrix4x4 blade = BladePose(head, side, reach);
        Piece("girlBlade", blade);
        Vector3 foot = head.MultiplyPoint3x4(new Vector3(.28f * side, 1.07f, 1.02f)),
            hold = blade.GetColumn(3),
            bend = (foot + hold) * .5f + Vector3.up * ((.07f + .2f * reach) * size);
        void Rod(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            if (way.sqrMagnitude > .0001f)
                Piece("girlRod", Matrix4x4.TRS(a, Quaternion.LookRotation(way), new Vector3(size, size, way.magnitude)));
        }
        Rod(foot, bend);
        Rod(bend, hold);
        Piece("girlJoint", Matrix4x4.TRS(bend, Quaternion.identity, Vector3.one * size));
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Karosserie mit gehobener Nase: Sie dreht um die Hinterachse, die Räder bleiben am Boden.</summary>
    Matrix4x4 GirlHeadFrame(Vector3 floor, out Matrix4x4 ground)
    {
        ground = Matrix4x4.TRS(floor + DeckSpot(GirlSpot.x, GirlSpot.y), Quaternion.Euler(0, -90, 0), Vector3.one * cfg.vehicleScale);
        float up = Mathf.Clamp(cfg.girlHead + (girlClock < 0 ? .8f * Sin(clock * .7f) : girlClock < GirlReach ? 1.5f * Sin(Mathf.PI * Sat(girlClock / GirlReach)) : 0), 0, 8);
        // Sie weicht dem Knall kurz aus
        float since = girlClock - GirlPop;
        if (since > 0 && since < .9f && !mild)
            up = Mathf.Clamp(up + 2.5f * Sin(Mathf.PI * since / .9f), 0, 8);
        var axle = new Vector3(0, .33f, -1.04f);
        return ground * Matrix4x4.Translate(axle) * Matrix4x4.Rotate(Quaternion.Euler(-up, 0, 0)) * Matrix4x4.Translate(-axle);
    }

    void DrawGirl(Vector3 floor)
    {
        Matrix4x4 head = GirlHeadFrame(floor, out Matrix4x4 ground);
        Vector3 at = ground.GetColumn(3);
        string far = Vector3.Distance(at, new Vector3(cx, cy, cz)) > 16 ? "~" : "";
        Piece("richGirl" + far, head);
        float sway = cfg.girlHair;
        Piece("girlHair" + far, head * Matrix4x4.TRS(new Vector3(0, 1.48f, -.45f), Quaternion.Euler(Mathf.Clamp(1.5f + sway * .8f * Sin(clock * 1.3f), -5, 8), 0, sway * Sin(clock * .9f + 1)), Vector3.one));
        for (int s = -1; s <= 1; s += 2)
            for (int f = 0; f < 2; f++)
                Piece("girlWheel" + far, ground * Matrix4x4.TRS(new Vector3(.775f * s, .33f, f == 0 ? 1.02f : -1.04f), Quaternion.Euler(0, s < 0 ? 180 : 0, 0), Vector3.one));

        // Blick: in der Szene zum Motorrad, sonst meist demonstrativ weg, mit kurzen neugierigen Seitenblicken
        Vector3 bikeEyes = floor + bikeAt + Vector3.up * 1.1f;
        float beat = Mathf.Repeat(clock / 6.5f, 1);
        bool away = girlClock >= GirlPop + 2.2f || girlClock < 0 && (girlMet ? beat > .15f : beat > .45f);
        float every = Mathf.Repeat(clock * .22f + .3f, 1),
            blink = Sat(1 - Abs(every - .5f) / .018f);
        for (int s = -1; s <= 1; s += 2)
        {
            var place = new Vector3(.54f * s, .78f, 1.62f);
            Vector3 aim = head.inverse.MultiplyPoint3x4(bikeEyes) - place;
            float side = Mathf.Clamp(Mathf.Atan2(aim.x, Max(.1f, aim.z)) * Mathf.Rad2Deg, -32, 32),
                high = Mathf.Clamp(Mathf.Atan2(aim.y, Max(.4f, Dist(aim.x, aim.z))) * Mathf.Rad2Deg, -22, 6);
            if (away)
                (side, high) = (30, 9);
            Piece(far == "" ? "carEye" : "carEye~", head * Matrix4x4.TRS(place, Quaternion.Euler(-high, side, 0), Vector3.one));
            Piece("girlLid" + far, head * Matrix4x4.TRS(place, Quaternion.Euler(Lerp(cfg.girlLids, 70, blink), 0, 0), Vector3.one));
        }
        float reach = WiperOut;
        DrawWiper(head, 1, reach);
        DrawWiper(head, -1, 0);
        if (cfg.partyLight > 0)
        {
            // Lichtkegel: Sie ist von überall zu erkennen
            DrawFloorGlow(floor + DeckSpot(GirlSpot.x, GirlSpot.y, .04f), 5.2f, .5f * cfg.partyLight, new Color(1, .45f, .75f));
            DrawGlow(head.MultiplyPoint3x4(new Vector3(0, 1.9f, .1f)), 1.3f, .22f * cfg.partyLight, new Color(1, .6f, .85f));
        }
        if (!girlMet && girlClock < 0)
            DrawFloorGlow(floor + DeckSpot(GirlMark.x, GirlMark.y, .04f), 2.8f, flashes ? .35f + .2f * Sin(clock * 3) : .4f, new Color(1, .8f, .3f));
    }

    /// <summary>Der Kellner hält den Champagnerkanister: Er zittert nach der Landung, dann fliegt der Korken.</summary>
    void DrawChampagne(Matrix4x4 waiter)
    {
        float since = girlClock < 0 ? 99 : girlClock - GirlPop, // der Kanister bleibt nach dem Knall offen
            size = cfg.vehicleScale,
            nervous = girlClock < 0 ? 0 : Sat((girlClock - GirlHop - Hop(0).time) / 1.5f) * (since < 0 ? 1 : 0),
            tilt = 32 * Smooth01(Sat((girlClock - GirlHop) / 1.5f)) * (1 - Smooth01(Sat(since - 1.9f))),
            jitter = mild ? 1 : 4;
        Matrix4x4 can = waiter * Matrix4x4.TRS(
            new Vector3(0, .52f, 1.12f),
            Quaternion.Euler(tilt + nervous * jitter * Sin(clock * 53), 0, nervous * jitter * Sin(clock * 47 + 1)),
            Vector3.one
        );
        Piece("champCan", can);
        for (int s = -1; s <= 1; s += 2)
            HostArm(waiter, s, can.MultiplyPoint3x4(new Vector3(.24f * s, .42f, 0)));
        Vector3 mouth = can.MultiplyPoint3x4(new Vector3(0, .84f, 0)),
            up = can.MultiplyVector(Vector3.up).normalized;
        if (since < 0)
        {
            if (!girlMet)
                Piece("champCork", can * Matrix4x4.Translate(new Vector3(0, .81f, 0)));
            return;
        }
        if (since > 90)
            return;
        // Korken im Bogen, bleibt liegen
        float deck = CarFloor.y + DeckSpot(0, 0).y;
        Vector3 speed = up * cfg.champCork;
        float drop = mouth.y - deck - .05f,
            land = (speed.y + Sqrt(speed.y * speed.y + 2 * 9.81f * drop)) / 9.81f,
            fly = Min(since, land);
        Vector3 cork = mouth + speed * fly + Vector3.down * (4.905f * fly * fly);
        Piece("champCork", Matrix4x4.TRS(cork, Quaternion.Euler(since < land ? 900 * fly : 90, 40, 0), Vector3.one * size));
        float length = Max(.2f, cfg.champTime),
            gush = Sat(since * 14) * (1 - Smooth01(Sat((since - .55f * length) / (.45f * length))));
        if (flashes && !mild && since < .18f)
            DrawGlow(mouth, 2.2f * cfg.champPower, .9f * (1 - since / .18f), new Color(1, .92f, .7f));
        if (gush > .02f)
        {
            float pulse = 1 + .12f * Sin(clock * 31);
            Piece("champFoam", Matrix4x4.TRS(mouth, Quaternion.LookRotation(Vector3.Cross(up, Vector3.up).normalized, up), new Vector3(1, 1.35f * gush * pulse, 1) * (size * (.7f + .3f * cfg.champPower))));
        }
        // Benzintropfen: fliegen aus der Mündung auf das Motorrad und zerplatzen dort
        int drops = Mathf.RoundToInt(46 * cfg.champSpray * (liteGraphics ? .5f : 1));
        for (int i = 0; i < drops; i++)
        {
            const float Air = .42f;
            float t = (since - .7f * length * Scatter(i + 5)) / Air;
            if (t < 0 || t > 1)
                continue;
            Vector3 goal = SplashSpot(i);
            Vector3 way = Vector3.Lerp(mouth, goal, t) + Vector3.up * (.55f * 4 * t * (1 - t) * (.5f + Scatter(i + 71)));
            Piece(i % 3 == 0 ? "champBlob" : "fuelDrop", Matrix4x4.TRS(way, Quaternion.Euler(t * 300, 50 * i, 0), Vector3.one * (size * (.35f + .5f * Scatter(i + 31)))));
        }
        // Schaum sitzt auf dem Motorrad, rutscht ab und nimmt den Schmutz mit
        int foam = Mathf.RoundToInt(26 * cfg.champSpray);
        for (int i = 0; i < foam; i++)
        {
            float t = (since - .3f - .5f * length * Scatter(i + 11)) / (length + .6f);
            if (t < 0 || t > 1)
                continue;
            Vector3 spot = SplashSpot(i * 3 + 1) + Vector3.down * (.35f * t * t);
            Piece("champBlob", Matrix4x4.TRS(spot, Quaternion.Euler(40 * i, 70 * i, 0), Vector3.one * (size * (.35f + .5f * Scatter(i + 17)) * Sin(Mathf.PI * Mathf.Pow(t, .6f)))));
        }
    }

    /// <summary>Stellen auf Rumpf, Tank und Lampenhelm, die Benzin abbekommen. Das Auge bleibt frei.</summary>
    Vector3 SplashSpot(int i)
    {
        float q = Scatter(i + 41),
            side = Scatter(i + 53) < .7f ? -1 : 1; // der Kellner steht links
        return q < .35f ? BikePoint(.2f * side, .95f + .2f * Scatter(i + 61), .5f + .1f * Scatter(i + 67))
            : q < .75f ? BikePoint(.19f * side, .5f + .5f * Scatter(i + 61), -.35f + .8f * Scatter(i + 67))
            : BikePoint(.12f * side, .35f + .3f * Scatter(i + 61), .75f + .25f * Scatter(i + 67));
    }

    /// <summary>Hinweise auf dem Deck: ansprechen, überspringen und danach der neue Sprung.</summary>
    void DrawGirlOverlay()
    {
        if (!InYard || bike != Bike.City || !onDeck)
            return;
        string key = Txt(usingPad ? "prompt.pad" : "prompt.key"),
            line = null;
        float seen = 1;
        if (girlClock > .6f && girlClock < GirlEnd - 1)
        {
            line = Txt("party.skip", key);
            seen = .6f;
        }
        else if (girlClock < 0 && jumpHint > 0)
        {
            line = Txt(!usingPad ? "bike.jumpKeys" : "bike.jumpPad", cfg.bikeJumpPad < .5f ? "A" : "RB");
            seen = Sat(jumpHint);
        }
        else if (girlClock < 0 && !girlMet && OnGirlMark(new Vector2(BikeInCity.x - ShaftSpot.x, BikeInCity.y - DeckMid)))
            line = Txt("party.prompt", key);
        if (Blank(line))
            return;
        Color soft = Cream;
        soft.a = seen;
        Write(Place(1000, 40, 1, new Vector2(.5f, .9f)), line, girlClock >= 0 ? 16 : 22, soft, TextAnchor.MiddleCenter);
    }

    void DrawGirlTools()
    {
        ToolNote($"{(onDeck ? "" : "Not at the party yet. ")}Scene at {Max(0, girlClock):0.0} of {GirlEnd:0.0} s. Bike can jump: {(bikeJumps ? "yes" : "no")}, cleanliness {bikeClean:0.00}. Lines are on the page Texts, search for girl.");
        DrawGrid(
            ("Go to the party", false, GoParty),
            ("Start scene", false, () => ForceGirl(0)),
            ("Pop the cork", false, () => ForceGirl(GirlPop - .05f)),
            ("Reset jump", false, () => (bikeJumps, girlMet, bikeClean) = (false, false, bikeWashed ? cfg.washClean : 0)),
            ("Test bang", false, () => TestCitySound("champPop", cfg.champPopVolume, 1)),
            ("Test squeak", false, () => TestCitySound("wiperRub", cfg.petVolume, 1))
        );
    }

    void ForceGirl(float time)
    {
        GoParty();
        if (!onDeck)
            return;
        girlMet = false;
        girlFrom = bikeAt = DeckSpot(GirlMark.x, GirlMark.y);
        girlTurnFrom = bikeTurn = 0;
        partyClock = Max(partyClock, 3);
        waiterWay = time > GirlReach ? 1 : 0;
        girlClock = time;
    }
}
