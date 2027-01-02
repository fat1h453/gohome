using UnityEngine;

// Vorspann nach dem Figureneditor: Start vom Weltraumbahnhof, Überschall, ruhiger Flug über der Erde, Angriff der
// Außerirdischen, Niederlage und Wiedereintritt bis in den ersten Augenblick der Bruchlandung. Eine einzige Uhr
// (launchTime) bestimmt alles: Flugzeug, Kamera, Gegner und Schüsse sind stetige Funktionen der Zeit, ohne Zufallsaufrufe.
// Bis FlightLands gelten die Koordinaten des Bahnhofs, danach die der Absturzwelt. Beide sind um LandShift verschoben, den
// Wechsel verdeckt die Wolkendecke. Gezeichnet in Rendering/Fernlicht.SpaceFlight.cs, Regler: Seiten Intro Flight,
// Intro Battle und Intro Sound.
public sealed partial class Fernlicht
{
    // Zeitmarken bei Tempo 1, die Teile davor stehen in Story/Fernlicht.CapsuleLaunch.cs
    float FlightRolls => BotCalled + .15f; // das Flugzeug rollt an
    float FlightSpace => BotDocked + Max(3, cfg.introClimb); // im Weltraum
    float FlightFight => FlightSpace + Max(2, cfg.introCalm); // der Angriff beginnt
    float FlightDoom => FlightFight + Max(6, cfg.introBattle); // der entscheidende Treffer
    float FlightReveal => FlightBlown + Max(.5f, cfg.introFail);
    float CriticalTravel => Max(1, cfg.criticalTravel);
    float CriticalFire => FlightDoom - CriticalTravel;
    float CriticalProgress(float t) => Smooth01(Sat((t - CriticalFire) / CriticalTravel));
    float FlightDive => FlightReveal + Max(2, cfg.introFall); // Wiedereintritt, davor Story/Fernlicht.Sacrifice.cs
    float BotGone => FlightDive + Max(3.5f, cfg.introEntry); // der Absturz übernimmt
    float FlightClouds => Lerp(BotDocked, FlightSpace, .6f); // mitten in der Wolkendecke über dem Bahnhof
    float FlightBoom => Lerp(BotDocked, FlightSpace, .8f); // Durchbruch der Schallmauer
    float FlightLands => BotGone - Min(2.4f * Max(.1f, cfg.botPace), .44f * (BotGone - FlightDive)); // Wechsel in die Absturzwelt, ganz im Weiß

    const float CloudHold = .15f, // so lange ist das Bild vor und nach der Wolkenmitte ganz weiß
        CloudFade = .42f;
    Vector3 LandShift => BiomeCenter - portAt - new Vector3(-7,-BiomeRadius,9);
    Vector3 plannedLanding;

    /// <summary>Ab hier fliegt das Wrack statt des heilen Flugzeugs. Der Feuerball des Treffers ist dann am größten und verdeckt den Wechsel.</summary>
    float PlaneBreaks => FlightDoom + .14f;

    /// <summary>Uhr der Absturzsequenz, vor ihrem Beginn negativ.</summary>
    float CrashClock(float t) => (t - BotGone) / Max(.1f, cfg.botPace);

    /// <summary>Der Anflug spielt schon in der Absturzwelt.</summary>
    bool FlightInWorld => Launching && launchTime >= FlightLands;

    /// <summary>Weiß der Wolkendecken, 0 bis 1.</summary>
    float CloudVeil(float t)
    {
        float White(float mark) => Smooth01(Sat(1 - (Abs(t - mark) - CloudHold) / CloudFade));
        return Max(Max(White(FlightClouds), White(FlightLands)), t > FlightLands ? Smooth01(Sat(1 - (t - FlightLands - CloudHold) / .85f)) : 0);
    }

    /// <summary>
    /// Wolkenbank im Anflug, 0 bis 1. Sie liegt hinter dem Flugzeug und verdeckt die ferne Landschaft, bis die Kamera
    /// zwischen die Baumkronen des Dschungels gesunken ist. Bei der Übergabe an die Bruchlandung ist sie weg.
    /// </summary>
    float CloudBank(float t) => 1 - Smooth01(Sat(((t - FlightLands) / (BotGone - FlightLands) - .3f) / .64f));

    // ---------------------------------------------------------------- Stetige Bahnen

    /// <summary>Stützpunkte mehrerer Werte über der Zeit. Dazwischen glatt und ohne Überschwingen.</summary>
    sealed class FlightTrack
    {
        readonly int width;
        readonly float[] times,
            values;
        int count;

        public FlightTrack(int width, int most)
        {
            this.width = width;
            times = new float[most];
            values = new float[most * width];
        }

        public void Clear() => count = 0;

        public void Add(float t, Vector3 a, Vector3 b, float c = 0)
        {
            if (count > 0)
                t = Mathf.Max(t, times[count - 1] + .001f);
            times[count] = t;
            int k = count++ * width;
            (values[k], values[k + 1], values[k + 2]) = (a.x, a.y, a.z);
            (values[k + 3], values[k + 4], values[k + 5]) = (b.x, b.y, b.z);
            if (width > 6)
                values[k + 6] = c;
        }

        float Slope(int i, int channel)
        {
            if (i <= 0 || i >= count - 1)
                return 0;
            float before = times[i] - times[i - 1],
                after = times[i + 1] - times[i],
                a = (values[i * width + channel] - values[(i - 1) * width + channel]) / before,
                b = (values[(i + 1) * width + channel] - values[i * width + channel]) / after;
            if (a * b <= 0)
                return 0;
            float p = 2 * after + before,
                q = after + 2 * before;
            return (p + q) / (p / a + q / b);
        }

        public float At(float t, int channel)
        {
            if (t <= times[0])
                return values[channel];
            int i = 0;
            while (i < count - 1 && times[i + 1] <= t)
                i++;
            if (i >= count - 1)
                return values[(count - 1) * width + channel];
            float span = times[i + 1] - times[i],
                k = (t - times[i]) / span,
                k2 = k * k,
                k3 = k2 * k;
            return (2 * k3 - 3 * k2 + 1) * values[i * width + channel]
                + (k3 - 2 * k2 + k) * span * Slope(i, channel)
                + (3 * k2 - 2 * k3) * values[(i + 1) * width + channel]
                + (k3 - k2) * span * Slope(i + 1, channel);
        }

        public Vector3 Point(float t, int first) => new Vector3(At(t, first), At(t, first + 1), At(t, first + 2));
    }

    readonly FlightTrack shipTrack = new FlightTrack(6, 40), // Ort, Kurs (Richtung, Neigung, Rollen im Bogenmaß)
        eyeTrack = new FlightTrack(7, 40), // Kamera neben dem Flugzeug, Blickpunkt neben dem Flugzeug, Öffnungswinkel
        earthTrack = new FlightTrack(6, 16);
    float trackKey = float.NaN;

    /// <summary>Lage des Flugzeugs in der Bruchlandung, in die Zeit davor verlängert, in Koordinaten des Bahnhofs.</summary>
    (Vector3 at, Vector3 turn) CrashApproach(float t)
    {
        float fall = 1 - CrashClock(t) / 3.55f;
        return (
            new Vector3(-7, 1.52f + 21 * fall, 9 + 29 * fall) + LandShift,
            new Vector3(2.6f, .214f + .369f * fall, .132f + .489f * fall)
        );
    }

    /// <summary>Baut die Bahnen aus den eingestellten Dauern neu auf, wenn sich eine geändert hat.</summary>
    void PlanFlight()
    {
        float key = BotDocked * 1.7f + FlightSpace * 3.1f + FlightFight * 5.3f + FlightDoom * 7.9f + FlightDive * 11.3f + BotGone * 13.7f + cfg.botPace * 17.9f + FlightSalute * 19.3f + FlightBeam * 23.9f + FlightBlown * 29.3f + (mild ? 1e4f : 0);
        if (key == trackKey && plannedLanding == LandShift)
            return;
        plannedLanding = LandShift;
        trackKey = key;
        const float back = 3.141593f; // Flugrichtung -z
        float roll = FlightRolls,
            dock = BotDocked;
        // Bahnhof: anrollen, abheben, unter dem springenden Roboter hindurch und steil nach oben
        shipTrack.Clear();
        void Ship(float t, float a, float b, float c, float yaw, float pitch, float bank) =>
            shipTrack.Add(t, new Vector3(a, b, c), new Vector3(yaw, pitch, bank));
        float Roll(float k) => Lerp(roll, dock, k);
        Ship(roll, 22, -4.2f, 47, back, 0, 0);
        Ship(Roll(.3f), 22, -4.2f, 45, back, 0, 0);
        Ship(Roll(.55f), 21.4f, -4.2f, 37, back + .06f, -.02f, 0);
        Ship(Roll(.75f), 17.6f, -2.2f, 22.5f, back + .26f, -.16f, -.2f);
        Ship(dock, 9.5f, 4.6f, 5, back + .34f, -.3f, -.12f);
        float Climb(float k) => Lerp(dock, FlightSpace, k);
        Ship(Climb(.12f), 4.5f, 11, -12, back + .16f, -.46f, .1f);
        Ship(Climb(.25f), 1, 30, -38, back + .03f, -.7f, .06f);
        Ship(Climb(.38f), 0, 76, -80, back, -.88f, 0);
        Ship(Climb(.5f), 0, 160, -135, back, -.96f, 0);
        Ship(Climb(.6f), 0, 270, -190, back, -1, 0);
        Ship(Climb(.72f), 1, 420, -250, back, -.98f, 0);
        Ship(Climb(.86f), 4, 545, -300, back, -.8f, .05f);
        Ship(FlightSpace, 7, 612, -340, back, -.45f, .08f);
        // Ruhiger Flug
        float Calm(float k) => Lerp(FlightSpace, FlightFight, k);
        Ship(Calm(.25f), 10, 640, -365, back - .06f, -.12f, .1f);
        Ship(Calm(.6f), 13, 648, -390, back + .05f, .02f, -.1f);
        Ship(FlightFight, 12, 650, -410, back, 0, .02f);
        // Ausweichen im Kampf
        float Fight(float k) => Lerp(FlightFight, FlightDoom, k);
        float swing = mild ? .35f : 1;
        Ship(Fight(.13f), 7, 655, -418, back + .22f * swing, -.1f, -.45f * swing);
        Ship(Fight(.28f), 17, 647, -426, back - .26f * swing, .1f, .55f * swing);
        Ship(Fight(.44f), 9, 657, -434, back + .2f * swing, -.12f, -.5f * swing);
        Ship(Fight(.6f), 15, 650, -442, back - .2f * swing, .06f, .5f * swing);
        Ship(Fight(.78f), 8, 655, -450, back + .16f * swing, -.06f, -.4f * swing);
        Ship(FlightDoom, 11, 652, -458, back - .04f, .02f, .12f);
        // Getroffen: Die Nase sinkt, der Planet zieht das Flugzeug an
        // Bis der Roboter gefeuert hat, hält sich das Flugzeug noch, dann stürzt es
        Ship(FlightSalute, 12, 651.5f, -460, back - .1f, .06f, .24f);
        Ship(FlightBlown, 12.5f, 651, -463, back - .14f, .09f, .2f);
        var (into, turned) = CrashApproach(FlightLands - .5f);
        void Sink(float t, float fraction, float yaw, float pitch, float bank)
        {
            Vector3 at = Vector3.Lerp(new Vector3(12.5f, 651, -463), into, fraction);
            Ship(t, at.x, at.y, at.z, yaw, pitch, bank);
        }
        Sink(FlightReveal, .04f, 2.9f, .34f, .6f);
        Sink(FlightDive, .52f, 2.74f, .56f, .8f);
        Sink(Lerp(FlightDive, FlightLands - .5f, .5f), .84f, 2.66f, turned.y, turned.z);
        for (int i = 0; i < 3; i++)
        {
            float t = FlightLands - .5f + .5f * i;
            (into, turned) = CrashApproach(t);
            shipTrack.Add(t, into, turned);
        }

        // Kamera: Abstand zum Flugzeug, dann der Blickpunkt neben dem Flugzeug und der Öffnungswinkel
        eyeTrack.Clear();
        void Eye(float t, float a, float b, float c, float la, float lb, float lc, float wide) =>
            eyeTrack.Add(t, new Vector3(a, b, c), new Vector3(la, lb, lc), wide);
        Eye(dock - 1.2f, -17, -2, -17, -1, 1, 0, 46);
        Eye(Climb(.1f), -14, 1.5f, -13, 0, 1, 0, 50);
        Eye(Climb(.27f), -9, 9, -13, 0, 1, 0, 58);
        Eye(Climb(.45f), -6, 15, -6, 0, 0, 1, 62);
        Eye(FlightClouds, -9, 13, 2, 0, 1, 0, 60);
        Eye(Climb(.72f), -17, 5, 3, 0, 0, 0, 56);
        Eye(Climb(.86f), -19, 1, 4, 0, -1, 1.5f, 56);
        // Ruhiger Flug: am Rumpf entlang nach vorne, Blick ins Gesicht des Roboters, dann über das Dach zurück
        Eye(FlightSpace, -15, 4, 11, 0, 0, -1, 54);
        Eye(Calm(.3f), -16, 6, -3, 0, .5f, -1, 50);
        Eye(Calm(.55f), -8, 7.5f, -15, 0, .5f, 0, 50);
        Eye(Calm(.78f), 5, 13, -3, 0, 0, 0, 54);
        Eye(FlightFight, 9, 5, 16, 0, 1, -7, 54);
        Eye(Fight(.15f), 9, 6.5f, 14, -1, 2, -7, 62);
        Eye(Fight(.35f), -8, 6, 15, 1, 2, -8, 60);
        Eye(Fight(.55f), -12, 5, 12, 2, 2, -8, 60);
        Eye(Fight(.75f), 6, 6, 17, 1, 3, -9, 62);
        Eye(FlightDoom, -11, 5, 14, 1, 2, -6, 60);
        // Gruß von vorne, Überladung, dann von hinten über den Roboter zum Mutterschiff, zuletzt der verbrannte Arm
        Eye(Lerp(FlightDoom, FlightSalute, .45f), -13, 8, 3, 0, 3, 0, 46); // außen herum, sonst flöge sie durch den Roboter
        Eye(FlightSalute, -4.5f, 5.5f, -8, 0, 4.1f, 2, 42);
        Eye(FlightCharge + .6f, -6.5f, 5.5f, -6.5f, 0, 4.1f, 2, 42);
        Eye(Lerp(FlightCharge + .6f, FlightBeam - .25f, .5f), -13, 7, 2, 1, 5, -3, 52);
        Eye(FlightBeam - .25f, -8, 6, 11, 4, 9, -18, 62);
        Eye(FlightBlown, -10, 7, 14, 5, 10, -24, 62);
        Eye(FlightBlown + .4f * Max(.5f, cfg.introFail), -13, 9, 3, 1, 4, -3, 50);
        Eye(FlightBlown + .8f * Max(.5f, cfg.introFail), -6.5f, 9, -7, 0, 3.2f, 1, 42);
        Eye(Lerp(FlightReveal, FlightDive, .26f), -14, 11, 4, 0, 1, -1, 55);
        Eye(FlightDive, 6, 8, 15, 0, 1, -6, 58);
        Eye(Lerp(FlightDive, FlightLands, .5f), 4, 11, 15, 0, 0, -4, 60);
        Eye(FlightLands, 7, 14, 11, 0, .5f, 0, 57);
        Eye(BotGone, 10, -4, -20, 0, .1f, 0, 56);

        // Erde und Zielplanet: Richtung, dann (halber Winkel in Grad, Anteil Dunst)
        earthTrack.Clear();
        earthTrack.Add(FlightClouds, new Vector3(0, -1, -.05f), new Vector3(74, .8f, 0));
        earthTrack.Add(Climb(.75f), new Vector3(0, -1, -.12f), new Vector3(68, .38f, 0));
        earthTrack.Add(FlightSpace, new Vector3(.04f, -1, -.2f), new Vector3(64, .1f, 0));
        earthTrack.Add(Calm(.5f), new Vector3(.02f, -1, -.03f), new Vector3(63, .04f, 0));
        earthTrack.Add(FlightFight, new Vector3(-.12f, -.8f, -.58f), new Vector3(42, .02f, 0));
        earthTrack.Add(Fight(.5f), new Vector3(-.5f, -.55f, -.66f), new Vector3(17, 0, 0));
        earthTrack.Add(FlightDoom, new Vector3(-.75f, -.3f, -.58f), new Vector3(8, 0, 0));
        earthTrack.Add(FlightDive, new Vector3(-.95f, .15f, -.25f), new Vector3(4, 0, 0));
        earthTrack.Add(BotGone, new Vector3(-.9f, .4f, 0), new Vector3(3, 1, 0));
    }

    /// <summary>Überschläge nach dem entscheidenden Treffer. Sie enden als ganze Drehungen, die Bruchlandung schließt ohne Sprung an.</summary>
    Vector3 FlightTumble(float t)
    {
        float from = FlightBlown + Max(.5f, cfg.introFail); // erst wenn der Roboter zusammengesackt ist
        if (mild || t <= from)
            return Vector3.zero;
        float k = Sat((t - from) / (FlightLands - .4f - from)),
            fade = Sin(k * 3.141593f);
        return new Vector3(
            .3f * fade * Sin(k * 9),
            .4f * fade * Sin(k * 13 + .4f),
            6.283185f * Mathf.RoundToInt(cfg.introTumble) * Smooth01(k)
        );
    }

    /// <summary>Lage des Flugzeugs in den Koordinaten des Bahnhofs.</summary>
    Matrix4x4 FlightShip(float t)
    {
        PlanFlight();
        Vector3 at,
            turn;
        if (t >= FlightLands)
            (at, turn) = CrashApproach(t);
        else
            (at, turn) = (shipTrack.Point(t, 0), shipTrack.Point(t, 3));
        turn += FlightTumble(t);
        // Stöße der Treffer, klingen rasch aus
        float jolt = mild || t >= FlightLands - .5f ? 0 : FlightJolt(t);
        if (jolt > .001f)
        {
            jolt = Min(jolt, 1.4f); // stärker würde das Flugzeug von Bild zu Bild springen
            at += .32f * jolt * new Vector3(Sin(t * 33), Cos(t * 29), Sin(t * 23));
            turn.z += .12f * jolt * Sin(t * 31);
        }
        return Matrix4x4.TRS(at, Rotation(turn.x, turn.y, turn.z), Vector3.one);
    }

    /// <summary>Kamera des Flugs in den Koordinaten des Bahnhofs.</summary>
    (Vector3 eye, Vector3 look, float wide) FlightView(float t, Vector3 ship)
    {
        Vector3 eye = ship + eyeTrack.Point(t, 0),
            look = ship + eyeTrack.Point(t, 3);
        float wide = eyeTrack.At(t, 6);
        // Erst die Waffe, dann das Geschoss bis zum Schutzpanzer verfolgen.
        float shot = Smooth01(Sat((t - CriticalFire + 1.35f) / 1.2f))
            * (1 - Smooth01(Sat((t - FlightDoom) / Max(.2f, cfg.introHurt))));
        if (shot > 0 && cfg.introMother > .01f)
        {
            Matrix4x4 craft = Matrix4x4.TRS(shipTrack.Point(t, 0), Rotation(shipTrack.At(t, 3), shipTrack.At(t, 4), shipTrack.At(t, 5)), Vector3.one);
            Vector3 shield = ship + (ShieldPoint(BotOnShip(craft)) - (Vector3)craft.GetColumn(3));
            float progress = CriticalProgress(t);
            Vector3 mouth = MotherMouth(ship, t);
            Vector3 bolt = Vector3.Lerp(mouth, shield, progress);
            eye = Vector3.Lerp(eye, ship + new Vector3(mild ? -10 : -14, 7, 12), shot);
            // Den Schwenk vor dem Einschlag abbremsen, auch wenn der Schuss nahe kommt.
            Vector3 follow = Vector3.Slerp((mouth - eye).normalized, (shield - eye).normalized, progress);
            Vector3 aim = Vector3.Slerp(follow, (bolt - eye).normalized, .32f);
            look = eye + Vector3.Slerp((look - eye).normalized, aim, shot);
            wide = Lerp(wide, Lerp(42, 56, progress), shot);
        }
        if (t > FlightLands)
        {
            // Die Kamera fällt voraus an ihren Platz der Bruchlandung und trifft dort mit deren Tempo ein
            float k = Smooth01(Sat((t - FlightLands) / (BotGone - FlightLands)));
            var (stand, aim) = CrashEye(CrashClock(t));
            eye = Vector3.Lerp(eye, stand + LandShift, k);
            look = Vector3.Lerp(look, aim + LandShift, k);
            wide = Lerp(wide, 56, k);
        }
        return (eye, look, wide);
    }

    /// <summary>Standort und Blickpunkt der Kamera, solange das Flugzeug fällt. Auch vor dem Beginn, dann ist time negativ.</summary>
    static (Vector3 eye, Vector3 look) CrashEye(float time)
    {
        float k = Min(1, time / 3.55f);
        return (new Vector3(12 - 4 * k, 12 - 7 * k, -1 + 2 * k), new Vector3(-7, 1.62f + 21 * (1 - k), 9 + 29 * (1 - k)));
    }

    /// <summary>Zittern der Kamera: Triebwerke, Schallmauer, Treffer, Wiedereintritt.</summary>
    float FlightShake(float t)
    {
        if (mild)
            return 0;
        float boom = t - FlightBoom,
            climb = .035f * Smooth01(Sat((t - BotDocked) / 2)) * (1 - Smooth01(Sat((t - FlightBoom) / 1.2f))),
            crack = boom > 0 ? .5f * Mathf.Exp(-3.2f * boom) * Sat(boom * 20) : 0,
            entry = .14f * Smooth01(Sat((t - FlightDive + .6f) / 2)) * (1 - Smooth01(Sat((t - FlightLands) / 1.2f)));
        float beam = cfg.introBeamShake * .3f * Sat((t - FlightBeam) * 8) * (1 - Sat((t - FlightBlown) * 2));
        return cfg.introShake * (climb + crack + entry + beam + .32f * FlightJolt(t));
    }

    // ---------------------------------------------------------------- Kampf, alles neben dem Flugzeug gemessen

    static readonly float[] HullHits = { .34f, .52f, .68f, .82f, .92f }; // Treffer am Flugzeug, Anteil des Kampfs
    const float FirstBurn = .52f; // ab hier brennt es sichtbar

    int Foes => Mathf.Clamp(Mathf.RoundToInt(cfg.introFoes), 1, 14);
    int Kills => Mathf.Clamp(Mathf.RoundToInt(cfg.introKills), 0, Foes - 1); // mindestens einer überlebt
    float FightLength => FlightDoom - FlightFight;

    /// <summary>Stärke des Stoßes durch Treffer zur Zeit t.</summary>
    float FlightJolt(float t)
    {
        float sum = 0;
        foreach (float mark in HullHits)
        {
            float since = t - (FlightFight + mark * FightLength);
            if (since > 0 && since < 1.5f)
                sum += Mathf.Exp(-5 * since) * Sat(since * 25);
        }
        float doom = t - FlightDoom;
        if (doom > 0 && doom < 4)
            sum += 2.6f * Mathf.Exp(-2.4f * doom) * Sat(doom * 25);
        return sum;
    }

    /// <summary>Zeitpunkt nach Kampfbeginn, zu dem Jäger i getroffen wird. Überlebende: unendlich.</summary>
    float FoeFalls(int i) =>
        i < Kills ? FightLength * (.24f + (Kills > 1 ? .5f * i / (Kills - 1) : .2f)) : float.PositiveInfinity;

    float FoeEnters(int i) => i < 3 ? .1f + .35f * i : FightLength * (.08f + .42f * (i - 2) / Max(1, Foes - 2));

    /// <summary>Ort eines Jägers neben dem Flugzeug, b Sekunden nach Kampfbeginn.</summary>
    Vector3 FoeAt(int i, float b)
    {
        float side = i % 2 == 0 ? 1 : -1,
            turn = (.62f + .3f * Scatter(i + 5)) * b + 2.4f * i,
            wide = 15 + 9 * Scatter(i + 13),
            come = 1 - Sat((b - FoeEnters(i)) / 2.6f),
            leave = Max(0, b - FightLength - .3f * i);
        var orbit = new Vector3(
            side * wide * Sin(turn),
            (i % 3 == 2 ? -1 : 7) + 5 * Scatter(i + 31) + 3 * Sin(1.3f * turn + i),
            -30 + 26 * Cos(turn) // immer vor der Kamera, die hinter dem Flugzeug steht
        );
        // Die Eskorte gibt die Feuerlinie frei, bevor die Hauptwaffe feuert.
        if (i >= Kills && cfg.introMother > .01f)
        {
            float clear = Smooth01(Sat((b - FightLength + CriticalTravel + 1.8f) / 1.6f));
            orbit.x = Lerp(orbit.x, side * (36 + 2 * i), clear);
            orbit.y += clear * (12 + 2 * i);
        }
        return orbit
            + new Vector3(side * 70 * Jitter(i + 2), 40 + 20 * Scatter(i), -340) * (come * come * come)
            + new Vector3(side * 6, 9, -14) * (leave * leave);
    }

    /// <summary>Ort des Mutterschiffs neben dem Flugzeug.</summary>
    Vector3 MotherAt(float b)
    {
        float k = b / FightLength,
            come = 1 - Smooth01(Sat((k - .42f) / .4f)),
            leave = Max(0, b - (FlightBlown - FlightFight)), // erst nach dem Strahl dreht es ab
            thrown = Smooth01(Sat((b - (BeamHits - FlightFight)) / .8f));
        return new Vector3(16, 27, -100)
            + new Vector3(5, 7, -28) * thrown
            + new Vector3(60, 90, -760) * (come * come)
            + new Vector3(3, 9, -16) * (leave * leave)
            + new Vector3(3 * Sin(b * .5f), 1.5f * Sin(b * .8f), 0);
    }

    /// <summary>Jäger, auf den der Roboter gerade zielt, und seit wann.</summary>
    (int foe, float since) BotTarget(float b)
    {
        float since = 1;
        for (int i = 0; i < Kills; i++)
        {
            if (b < FoeFalls(i) + .1f)
                return (i, since);
            since = FoeFalls(i) + .1f;
        }
        return (Foes - 1, since);
    }

    /// <summary>Punkt neben dem Flugzeug, auf den der Roboter zielt. Beim Wechsel schwenkt er weich um.</summary>
    Vector3 BotAims(float b)
    {
        var (foe, since) = BotTarget(b);
        Vector3 now = FoeAt(foe, b);
        if (since <= 1 || foe == 0)
            return now;
        int last = foe < Kills ? foe - 1 : Kills - 1;
        return last < 0 ? now : Vector3.Lerp(FoeAt(last, FoeFalls(last)), now, Smooth01(Sat((b - since) / .6f)));
    }

    const float GuardLead=1.45f;
    float BotShotGap => 1 / Max(.2f, cfg.introBotRate);
    float FoeShotGap => 1 / Max(.05f, cfg.introFoeRate);
    const float BotShotFirst = 2.2f, // erster Schuss nach Kampfbeginn
        PulseFlight = .42f, // Flugzeit eines Pulses
        RocketFlight = .85f,
        BoltFlight = .6f;

    /// <summary>So weit sind die Arme zum Schießen gehoben.</summary>
    float BotArmed(float t) =>
        Smooth01(Sat((t - FlightFight - 1.1f) / .9f)) * (1 - Smooth01(Sat((t - FlightDoom) / .5f)));

    /// <summary>Handgelenke und Blick beim Schießen. aim: Ziel in den Koordinaten des Roboters.</summary>
    void BotFires(ref BotPose p, Vector3 aim, float t)
    {
        float armed = BotArmed(t),
            b = t - FlightFight;
        if (armed <= 0)
            return;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 way = ShootWay(aim, s);
            // Rückstoß im Wechsel der beiden Arme
            float beat = (b - BotShotFirst) / BotShotGap - (s > 0 ? 0 : 1),
                since = beat < 0 ? 9 : Mathf.Repeat(beat, 2) * BotShotGap;
            Vector3 wrist = BotShootWrist(aim, s) - way * (.3f * Mathf.Exp(-9 * since) * Sat(since * 40));
            if (s < 0)
            {
                p.leftTurn = Quaternion.Slerp(p.leftTurn, AlongX(way, Vector3.forward), armed);
                p.left = Vector3.Lerp(p.left, wrist, armed);
                p.leftUp = Lerp(p.leftUp, 0, armed);
            }
            else
            {
                p.rightTurn = Quaternion.Slerp(p.rightTurn, AlongX(way, Vector3.forward), armed);
                p.right = Vector3.Lerp(p.right, wrist, armed);
            }
        }
        p.rightCurl = Lerp(p.rightCurl, 1, armed);
        // Oben am Kopf ist für den liegenden Roboter vorne. Er dreht ihn höchstens 60 Grad
        Vector3 eye = aim - new Vector3(0, 3.6f, 0);
        p.headTurn = Lerp(p.headTurn, Mathf.Clamp(Atan2(eye.x, Max(4, Abs(eye.y))), -1, 1), armed);
    }

    /// <summary>Schussrichtung eines Arms, nie durch den eigenen Rumpf oder das Dach.</summary>
    static Vector3 ShootWay(Vector3 aim, int side)
    {
        Vector3 way = (aim - new Vector3(side * BotShoulder.x, 2, 0)).normalized;
        way.x = side > 0 ? Max(way.x, -.12f) : Min(way.x, .12f);
        way.y = Max(way.y, .15f);
        way.z = Min(way.z, .28f);
        return way.normalized;
    }

    Vector3 BotShootWrist(Vector3 aim, int side) =>
        new Vector3(side * BotShoulder.x, BotShoulder.y * BotStretch, 0) + ShootWay(aim, side) * 1.6f + new Vector3(side * .12f, 0, 0);

    /// <summary>Mündung an der Hand des Roboters, in der Welt.</summary>
    Vector3 BotMuzzle(Matrix4x4 root, Vector3 aim, int side) =>
        root.MultiplyPoint3x4(BotShootWrist(aim, side) + ShootWay(aim, side) * .95f);

    /// <summary>Haltung des Roboters auf dem Flugzeug, vom Aufsetzen bis in die Bruchlandung.</summary>
    void FlightPose(ref BotPose p, Matrix4x4 root, Vector3 ship, float t)
    {
        float reach = LaunchPart(BotDocked, BotDocked + cfg.skyBlend) * FlightFitAmount;
        p.jet = LaunchPart(BotDocked, BotDocked + cfg.jetBlend)
            * (1 - LaunchPart(FlightDoom - cfg.jetBlend, FlightDoom));
        p.flying = reach;
        p.rightCurl = Lerp(p.rightCurl, cfg.skyFist, reach);
        p.headTilt = Lerp(p.headTilt, -cfg.deckSight * Mathf.Deg2Rad, reach);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 axis = Quaternion.AngleAxis(-side * cfg.skyAngle, Vector3.forward) * Vector3.up;
            Vector3 target = new Vector3(side * BotShoulder.x, BotShoulder.y * BotStretch, 0)
                + axis * (2.3f * BotArm);
            Quaternion fist = AlongX(axis, Vector3.forward);
            if (side < 0)
            {
                p.left = Vector3.Lerp(p.left, target, reach);
                p.leftAim = reach;
                p.leftTurn = fist;
            }
            else
            {
                p.right = Vector3.Lerp(p.right, target, reach);
                p.rightAim = reach;
                p.rightTurn = fist;
            }
        }
        if (t > FlightFight && t < FlightDoom + 1)
            BotFires(ref p, root.inverse.MultiplyPoint3x4(ship + BotAims(Min(t, FlightDoom) - FlightFight)), t);
        if (t >= FlightDoom)
            SacrificePose(ref p, root, ship, t);
    }

    // ---------------------------------------------------------------- Uhr und Klang

    /// <summary>Musik des Vorspanns, TuneNone vor dem Weltraum und nach dem Aufprall.</summary>
    int IntroTune
    {
        get
        {
            if (Launching)
                return launchTime < FlightSpace - .7f ? TuneNone
                    : launchTime < FlightFight ? TunePeace
                    : launchTime < FlightDoom ? TuneBattle
                    : TuneTragic;
            return (state == StatePaused ? resumeState : state) == StateCrash && sceneTime < BotImpact ? TuneTragic : TuneNone;
        }
    }

    /// <summary>Ab dem Überschallknall schweigt die Musik des Editors, damit die friedliche in die Stille einsetzt.</summary>
    bool IntroRules => IntroTune != TuneNone || Launching && launchTime >= FlightBoom;

    /// <summary>Geräusche zwischen zwei Zeitpunkten der Uhr.</summary>
    AudioClip alarmTone, sosTone;
    AudioSource signalOut;

    // Morsefolge mit einer Einheit Pause im Buchstaben, drei zwischen den Buchstaben.
    static AudioClip RobotTone(bool sos)
    {
        const int rate = 24000, unit = 1800;
        string pattern = sos ? "... --- ..." : "----";
        float[] samples = new float[unit * (sos ? 27 : 15)];
        int start = 0;
        foreach (char mark in pattern)
        {
            if (mark == ' ') { start += unit * 2; continue; }
            int length = unit * (mark == '.' ? 1 : 3);
            float hz = sos ? 885 : start % (8 * unit) == 0 ? 645 : 990;
            for (int i = 0; i < length; i++)
            {
                float edge = Mathf.Clamp01(Mathf.Min(i, length - 1 - i) / 160f);
                samples[start + i] = .55f * edge * Mathf.Sin(2 * Mathf.PI * hz * i / rate);
            }
            start += length + unit;
        }
        var clip = AudioClip.Create(sos ? "Robot SOS" : "Robot alarm", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void SignalRobot(bool sos)
    {
        if (!signalOut)
        {
            signalOut = gameObject.AddComponent<AudioSource>();
            signalOut.playOnAwake = false;
            signalOut.loop = false;
        }
        if (sos && !sosTone) sosTone = RobotTone(true);
        if (!sos && !alarmTone) alarmTone = RobotTone(false);
        signalOut.Stop();
        signalOut.clip = sos ? sosTone : alarmTone;
        signalOut.volume = Sat(effects * (sos ? cfg.sosGain : cfg.alarmGain));
        signalOut.Play();
    }

    void FlightSounds(float before, float now)
    {
        bool Passed(float mark) => before < mark && now >= mark;
        float loud = cfg.introEffects;
        float gap = Max(2.2f, cfg.signalGap);
        if (now >= FlightFight && now < FlightDoom)
        {
            int index = Whole((now - FlightFight) / gap);
            if (before < FlightFight + index * gap)
                SignalRobot((index & 1) != 0);
        }
        if (Passed(FlightDoom) && signalOut) signalOut.Stop();
        if (Passed(FlightRolls))
            Sound("jet", .8f * loud);
        if (Passed(BotDocked + .6f))
            Sound("jet", .9f * loud);
        if (Passed(FlightClouds - .35f))
            Sound("cloudRush", .8f * loud);
        if (Passed(FlightBoom - .36f)) // der Knall sitzt im Klang nach dem Ansaugen
            Sound("sonicBoom", 1.5f * cfg.introBoom);
        if (Passed(FlightFight + .42f * FightLength))
            Sound("alienHorn", 1.1f * loud);
        if (Passed(CriticalFire) && cfg.introMother > .01f)
            Sound("alienShot", 1.25f * loud);
        if (Passed(FlightDoom))
            Sound("spaceDoom", 1.5f * loud);
        if (Passed(FlightCharge))
            Sound("botOverload", cfg.introOverSound);
        if (Passed(FlightBeam))
            Sound("botBeam", 1.3f * cfg.introBeamSound);
        if (Passed(FlightBlown))
            Sound("botShutdown", cfg.introShutdown);
        if (Passed(BeamHits))
            Sound("spaceBlast0", 1.2f * loud);
        if (Passed(FlightDive - .5f))
            Sound("reentryRoar", 1.2f * loud);
        for (int i = 0; i < Kills; i++)
            if (Passed(FlightFight + FoeFalls(i)))
                Sound("spaceBlast" + i % 2, 1.1f * loud);
            else if (Passed(FlightFight + FoeFalls(i) - RocketFlight))
                Sound("spaceRocket", loud);
        foreach (float mark in HullHits)
            if (Passed(FlightFight + mark * FightLength))
                Sound("hullHit", 1.1f * loud);
        float from = before - FlightFight,
            to = now - FlightFight;
        if (to < 0 || from > FightLength)
            return;
        int shot = Whole((to - BotShotFirst) / BotShotGap);
        if (shot >= 0 && to < FightLength - GuardLead && shot > Whole((from - BotShotFirst) / BotShotGap))
            Sound("spaceBotShot", .75f * cfg.introShots);
        for (int i = 0; i < Foes; i++)
        {
            float first = FoeEnters(i) + 1.5f + .37f * i;
            int bolt = Whole((to - first) / FoeShotGap);
            if (bolt >= 0 && to < Min(FoeFalls(i), FightLength - CriticalTravel) && bolt > Whole((from - first) / FoeShotGap))
                Sound("alienShot", (.3f + .25f * Scatter(i + bolt)) * cfg.introShots);
        }
    }

    bool debugMovie;
    float movieStarted;

    void BeginMovie(bool intro)
    {
        if (debugOpen) CloseTools();
        if (signalOut) signalOut.Stop();
        launchTime = -1;
        previousQuiet = -1;
        debugMovie = true;
        movieStarted = Time.unscaledTime;
        quitAsk = skillStatsOpen = false;
        if (intro)
        {
            if (!characterEditorOpen)
            {
                if (InRealm) LeaveRealm();
                ResetStory();
                StartGame(false);
            }
            state = StateEditor;
            return;
        }
        characterEditorOpen = false;
        state = StatePlaying;
        EndVisit();
        flingClock = castRun = -1;
        if (InRealm) LeaveRealm();
        ResetDragon();
        ResetTale();
        ResetStory();
        earthWait = -1;
        earthCam = 0;
        life = maxLife;
        Lock(true);
    }

    void PlayIntroFrom(float mark)
    {
        BeginMovie(true);
        LaunchCapsule();
        launchTime = Max(0, mark);
        if (launchTime == FlightFight) launchTime -= .001f;
    }

    void DrawIntroHead()
    {
        ToolNote("Debug jumps replace unsaved progress. B reloads the last save.");
        DrawGrid(
            ("Opening titles", false, () => { CloseTools(); introTime = 0; }),
            ("Launch", false, () => PlayIntroFrom(0)),
            ("Climb", false, () => PlayIntroFrom(BotDocked)),
            ("Sound barrier", false, () => PlayIntroFrom(FlightBoom - 1)),
            ("Calm flight", false, () => PlayIntroFrom(FlightSpace)),
            ("Alien attack", false, () => PlayIntroFrom(FlightFight)),
            ("Final hit", false, () => PlayIntroFrom(FlightDoom - 1)),
            ("Salute", false, () => PlayIntroFrom(FlightSalute - .5f)),
            ("Cannon beam", false, () => PlayIntroFrom(FlightBeam - 1)),
            ("Re-entry", false, () => PlayIntroFrom(FlightDive)),
            ("Crash world", false, () => PlayIntroFrom(FlightLands - .5f))
        );
    }
}
