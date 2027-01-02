using System.Collections.Generic;
using UnityEngine;

// Rennphysik des Feldes. Alles läuft in festen Schritten von 1/90 s auf der Strecke aus Fernlicht.RaceTrack.cs.
//
//   Fahrer: zielt auf einen Punkt der Ideallinie voraus. Das Tempo folgt aus der Krümmung voraus (v² = Haftung / Krümmung)
//   und dem Bremsweg dorthin. Langsamere werden auf der freien Seite überholt, sonst bleibt er mit Abstand dahinter.
//   Wagen: Längs- und Querkraft teilen sich die Haftung (Kammscher Kreis). Zu schnell heißt: Er rutscht nach außen. Nahe
//   der Grenze steht das Heck quer, das kostet Tempo.
//   Kontakt: gedrehte Rechtecke, Stoß mit Rückstoß auf beide Seiten, das Motorrad gehört dazu. Wände geben wenig zurück.
//   Aufbau: Karosserie auf Federn (Neigung, Nicken, Einfedern), die Räder bleiben am Boden und lenken sichtbar ein.
//
// Regler: Debug-Seite "Race". Zufall nur über Scatter, der Seed der Welt bleibt unberührt.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float racePower = 1.55f, raceTraction = 1.36f, raceFov = 12;
        public float raceEngine = 1.55f, raceExhaust = .65f, raceMusic = 1.65f;
        public float magnetTime = 6, magnetHeight = 7, magnetVolume = .85f, awardBurst = 1;
        public float raceTempo = 1f; // Faktor auf das ganze Rennen
        public float raceBike = 36f; // m/s
        public float raceBikeTurn = 1.55f; // Kurventempo des Motorrads
        public float racePace = 31f; // m/s, Teilnehmer
        public float rivalPace1, rivalPace2, rivalPace3, rivalPace4, rivalPace5; // 0 = racePace, Startplatz 1 bis 5
        public float raceAccel = 13f; // m/s²
        public float raceBrake = 16f; // m/s²
        public float raceGrip = 1.4f; // g
        public float raceDrift = 12f; // Grad
        public float raceDraft = .08f; // Anteil am Höchsttempo
        public float raceAggro = .5f;
        public float raceErrors = 1.5f; // je Minute und Fahrer
        public float raceSpread = .06f;
        public float raceBand = .1f;
        public float raceRecoil = 1f;
        public float raceCrash = .45f;
        public float raceAvoid = 12f;
        public float raceReturn = 75f; // s, danach steht das Feld auch ohne Heimfahrt am Start
        public float raceLean = 1f;
        public float raceSkid = .35f;
        public float raceBump = .6f;
    }

    IEnumerable<Tool> RaceTools()
    {
        const string page = "Race";
        yield return Cfg(page, nameof(Tuning.racePower), "Bike engine power", "x", .5f, 3);
        yield return Cfg(page, nameof(Tuning.raceTraction), "Bike traction", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.raceFov), "High speed FOV boost", "deg", 0, 25);
        yield return Cfg(page, nameof(Tuning.raceEngine), "Bike engine volume", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.raceExhaust), "Rival exhaust volume", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.raceMusic), "Arena music", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.magnetTime), "Magnetic return time", "s", 3, 14);
        yield return Cfg(page, nameof(Tuning.magnetHeight), "Magnetic lift height", "m", 3, 16);
        yield return Cfg(page, nameof(Tuning.magnetVolume), "Magnet volume", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.awardBurst), "Podium celebration", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.raceTempo), "Race tempo, everyone", "x", .4f, 2);
        yield return Cfg(page, nameof(Tuning.raceBike), "Bike top speed", "m/s", 5, 45);
        yield return Cfg(page, nameof(Tuning.raceBikeTurn), "Bike cornering", "x", .7f, 2);
        yield return Cfg(page, nameof(Tuning.racePace), "Rivals top speed", "m/s", 5, 45);
        yield return Cfg(page, nameof(Tuning.rivalPace1), "Rival 1 speed (0 = auto)", "m/s", 0, 45);
        yield return Cfg(page, nameof(Tuning.rivalPace2), "Rival 2 speed (0 = auto)", "m/s", 0, 45);
        yield return Cfg(page, nameof(Tuning.rivalPace3), "Rival 3 speed (0 = auto)", "m/s", 0, 45);
        yield return Cfg(page, nameof(Tuning.rivalPace4), "Rival 4 speed (0 = auto)", "m/s", 0, 45);
        yield return Cfg(page, nameof(Tuning.rivalPace5), "Rival 5 speed (0 = auto)", "m/s", 0, 45);
        yield return Cfg(page, nameof(Tuning.raceAccel), "Rivals acceleration", "m/s²", 2, 20);
        yield return Cfg(page, nameof(Tuning.raceBrake), "Rivals braking", "m/s²", 4, 25);
        yield return Cfg(page, nameof(Tuning.raceGrip), "Rivals tyre grip", "g", .5f, 2.5f);
        yield return Cfg(page, nameof(Tuning.raceDrift), "Drift angle", "°", 0, 30);
        yield return Cfg(page, nameof(Tuning.raceDraft), "Slipstream", "x", 0, .3f);
        yield return Cfg(page, nameof(Tuning.raceAggro), "Aggression", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.raceErrors), "Driver mistakes", "/min", 0, 12);
        yield return Cfg(page, nameof(Tuning.raceSpread), "Skill spread", "x", 0, .25f);
        yield return Cfg(page, nameof(Tuning.raceBand), "Rubber band", "x", 0, .3f);
        yield return Cfg(page, nameof(Tuning.raceRecoil), "Collision recoil", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.raceCrash), "Spin after a hard hit", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.raceAvoid), "Swing around mud early", "", 4f, 20f);
        yield return Cfg(page, nameof(Tuning.raceReturn), "Field back on the grid within", "s", 0, 180);
        yield return Cfg(page, nameof(Tuning.raceLean), "Body roll and suspension", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.raceSkid), "Tyre squeal volume", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.raceBump), "Bump volume", "x", 0, 1.5f);
    }

    const int MostRivals = 5; // so viele Startplätze stehen im Streckenplan
    const float RaceStep = 1f / 90,
        SpinTime = 1.15f, // Dreher (s)
        BandWay = 35; // ab diesem Abstand zum Motorrad zieht das Gummiband voll (m)

    enum Slip
    {
        None,
        Late, // bremst zu spät und rutscht nach außen
        Wide, // verpasst die Linie
        Lift, // geht vom Gas
        Loose, // das Heck kommt herum
    }

    /// <summary>Ein Teilnehmer. Ort und Tempo in Metern wie in RaceTrack, Winkel in rad.</summary>
    sealed class Racer
    {
        public float backfire = -10;
        public string model;
        public Vector2 at,
            vel,
            half; // halbe Breite und Länge
        public float yaw,
            yawRate,
            slip, // Heck gegen die Fahrtrichtung
            way, // auf der Runde
            total, // seit der Ziellinie am Start, erst negativ
            off; // Querablage
        public float rank, // 0 = bester Fahrer, 1 = schwächster
            bias, // eigene Linie neben der Ideallinie
            react; // Reaktion am Start (s)
        public float lane, // angestrebte Querablage
            tow, // Windschatten, 0 bis 1
            calm, // fährt nach einem Fehler oder Stoß vorsichtig (s)
            slipLeft, // Rest des Fehlers (s)
            slipWait, // bis zum nächsten Fehler (s)
            spin, // Rest eines Drehers (s)
            spinSide,
            stuck,
            back; // setzt zurück (s)
        public Slip fault;
        public int slot, // Startplatz, heimwärts erst kurz davor vergeben, -1 = noch keiner
            tries, // so oft schon zurückgesetzt
            faults,
            bumps;
        public bool done, // im Ziel
            parked; // steht auf seinem Startplatz
        // Aufbau: Grad und Meter samt Tempo
        public float lean,
            leanRate,
            dip,
            dipRate,
            sag,
            sagRate,
            steer;
        public float skidWait,
            squealWait;

        /// <summary>Sichtbare Richtung samt Dreher.</summary>
        public float Body => yaw + (spin > 0 ? spinSide * 2 * Mathf.PI * Mathf.SmoothStep(0, 1, 1 - spin / SpinTime) : 0);
        public Vector2 Nose => new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
    }

    /// <summary>Was die Fahrer von einem anderen sehen. Der letzte Eintrag ist das Motorrad.</summary>
    struct RaceBody
    {
        public Vector2 at,
            vel,
            half;
        public float yaw,
            way,
            off,
            pace, // Tempo entlang der Strecke
            wide, // halbe Ausdehnung quer und längs zur Strecke
            deep;
    }

    readonly List<Racer> racers = new List<Racer>();
    readonly RaceBody[] raceBodies = new RaceBody[MostRivals + 1];
    bool fieldReady, // Teilnehmer sind aufgestellt
        fieldRacing; // das Rennen des Feldes läuft noch, auch nach der Entscheidung
    int raceNumber, // zählt die Rennen, mischt die Fahrer
        raceBodyCount;
    float fieldTime, // seit dem Startsignal
        bikeWay, // Weg des Motorrads auf der Runde
        bikeRaceWay, // zurückgelegt seit der Ziellinie
        bikeOff,
        bikeTow,
        bikeBumpWait;
    Vector2 bikeShove; // Rückstoß quer zum Rad (m/s)

    float RaceTempo => Mathf.Clamp(cfg.raceTempo, .2f, 3);

    /// <summary>Höchsttempo des Motorrads: in der Arena der eigene Regler, sonst das der Stadt.</summary>
    float BikeStreetTop => OnCourse ? cfg.raceBike * RaceTempo * (1 + cfg.raceDraft * bikeTow) : cfg.cityPace;

    /// <summary>Mit dem Gesamttempo wächst das Kurventempo mit, sonst käme niemand herum.</summary>
    float BikeRaceTurn => OnCourse ? cfg.raceBikeTurn * Max(1, Sq(RaceTempo)) : 1;

    Vector2 BikeOnTrack
    {
        get => new Vector2(bikeAt.x - cfg.bikeSpotX, bikeAt.z - CityZ);
        set => (bikeAt.x, bikeAt.z) = (value.x + cfg.bikeSpotX, value.y + CityZ);
    }

    static Vector2 Heading2(float yaw) => new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));

    static float Turn(float from, float to) => Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad;

    // ---------------------------------------------------------------- Aufstellung

    /// <summary>Stellt das Feld auf seine Startplätze.</summary>
    /// <summary>Grundtempo eines Gegners nach Startplatz.</summary>
    float RivalPace(int slot)
    {
        float own = slot switch { 0 => cfg.rivalPace1, 1 => cfg.rivalPace2, 2 => cfg.rivalPace3, 3 => cfg.rivalPace4, _ => cfg.rivalPace5 };
        return own > 0 ? own : cfg.racePace;
    }

    void PlaceField()
    {
        RaceTrack t = Circuit;
        raceCount = Mathf.Clamp(Whole(cfg.raceCars), 1, MostRivals);
        racers.Clear();
        for (int i = 0; i < raceCount; i++)
        {
            var r = new Racer { model = RichCars[i % 3], slot = i, parked = true, done = true };
            r.half = new Vector2(1.06f, 2.34f) * cfg.vehicleScale;
            if (meshes.TryGetValue(r.model, out Mesh mesh))
            {
                Bounds box = mesh.bounds;
                r.half = new Vector2(Max(-box.min.x, box.max.x), Max(-box.min.z, box.max.z)) * cfg.vehicleScale;
            }
            r.way = Mathf.Repeat(t.grid[i].x, t.length);
            r.lane = r.off = t.grid[i].y;
            r.at = t.Spot(r.way, r.off);
            r.yaw = t.Heading(r.way);
            racers.Add(r);
        }
        fieldReady = true;
        fieldRacing = false;
        bikeShove = Vector2.zero;
    }

    /// <summary>Alle stehen auf ihren Startplätzen.</summary>
    bool FieldParked()
    {
        foreach (Racer r in racers)
            if (!r.parked)
                return false;
        return fieldReady;
    }

    /// <summary>Neue Runde: Fahrer mischen, Zähler auf die Ziellinie beziehen.</summary>
    void ArmField()
    {
        RaceTrack t = Circuit;
        raceNumber++;
        fieldTime = 0;
        fieldRacing = true;
        for (int i = 0; i < racers.Count; i++)
        {
            Racer r = racers[i];
            int rank = (racers.Count - 1 - i + raceNumber) % racers.Count;
            r.rank = rank / Max(1f, racers.Count - 1);
            r.bias = 1.1f * Scatter(i * 7 + raceNumber * 31) - .3f;
            r.react = .08f + .35f * Scatter(i * 5 + raceNumber * 17);
            r.slipWait = 60 * (.4f + Scatter(i * 11 + raceNumber * 13));
            r.total = t.Ahead(0, r.way);
            r.done = r.parked = false;
            r.calm = r.slipLeft = r.spin = r.stuck = r.back = r.tow = 0;
            r.fault = Slip.None;
            r.vel = Vector2.zero;
        }
        bikeOff = t.Project(BikeOnTrack, ref bikeWay);
        bikeRaceWay = t.Ahead(0, bikeWay);
        bikeShove = Vector2.zero;
    }

    /// <summary>Weg des Motorrads seit dem Start fortschreiben.</summary>
    void TrackBike()
    {
        float before = bikeWay;
        bikeOff = Circuit.Project(BikeOnTrack, ref bikeWay);
        bikeRaceWay += Circuit.Ahead(before, bikeWay);
    }

    // ---------------------------------------------------------------- Ablauf

    /// <summary>Rechnet das Feld in gleich langen, festen Schritten weiter.</summary>
    void TickField(float dt)
    {
        if (!fieldReady || !fieldRacing && raceCount != Mathf.Clamp(Whole(cfg.raceCars), 1, MostRivals))
        {
            PlaceField();
            // Maßstab oder Breite mitten im Rennen verstellt: neuer Start aus der Box
            if (raceState == Heat.Racing || Staged)
                (raceState, raceWait) = (Heat.Grid, 0);
        }
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / RaceStep - .01f));
        for (int i = 0; i < steps; i++)
            FieldStep(dt / steps);
    }

    /// <summary>Das Rennen des Felds ist vorbei: alle fahren weiter bis auf die Startplätze.</summary>
    void SendHome()
    {
        if (!fieldRacing)
            return;
        fieldRacing = false;
        foreach (Racer r in racers)
            r.slot = -1;
    }

    void FieldStep(float dt)
    {
        RaceTrack t = Circuit;
        if (fieldRacing)
            fieldTime += dt;
        LookAround(t);
        for (int i = 0; i < racers.Count; i++)
            Drive(i, t, dt);
        bikeBumpWait -= dt;
        BikeOnTrack += bikeShove * dt;
        bikeShove *= Mathf.Exp(-4.5f * dt);
        Collide(t);
        bool all = true;
        foreach (Racer r in racers)
        {
            float before = r.way;
            r.off = t.Project(r.at, ref r.way);
            r.total += t.Ahead(before, r.way);
            if (fieldRacing && !r.done && r.total >= t.length * raceLaps)
                r.done = true;
            all &= r.done;
        }
        if (all)
            SendHome();
    }

    /// <summary>Lage aller Wagen und des Motorrads zur Strecke, einmal je Schritt.</summary>
    void LookAround(RaceTrack t)
    {
        raceBodyCount = racers.Count;
        for (int i = 0; i < racers.Count; i++)
        {
            Racer r = racers[i];
            raceBodies[i] = Seen(t, r.at, r.vel, r.half, r.Body, r.way, r.off);
        }
        float wasTow = bikeTow;
        bikeTow = 0;
        if (!BikeTouches)
            return;
        Vector2 at = BikeOnTrack;
        float way = bikeWay,
            off = t.Project(at, ref way);
        if (off < t.WallLeft(way) - 3 || off > t.WallRight(way) + 3)
            return;
        float turn = bikeTurn * Mathf.Deg2Rad;
        Vector2 vel = Heading2(turn) * bikeSpeed + bikeShove;
        RaceBody me = Seen(t, at, vel, new Vector2(cfg.bikeRound, 1.12f * cfg.vehicleScale), BikeYaw * Mathf.Deg2Rad, way, off);
        raceBodies[raceBodyCount++] = me;
        bikeTow = Mathf.MoveTowards(wasTow, Tow(t, raceBodyCount - 1), .05f);
    }

    /// <summary>Das Motorrad fährt am Boden in der Arena. In der Luft fliegt es über die Wagen.</summary>
    bool BikeTouches => bike == Bike.City && !onDeck && raceCeremony < 0 && departure < 0 && !leftBehind && bikeAt.y < 1.1f * cfg.vehicleScale;

    static RaceBody Seen(RaceTrack t, Vector2 at, Vector2 vel, Vector2 half, float yaw, float way, float off)
    {
        float head = t.Heading(way),
            c = Abs(Cos(yaw - head)),
            s = Abs(Sin(yaw - head));
        return new RaceBody
        {
            at = at,
            vel = vel,
            half = half,
            yaw = yaw,
            way = way,
            off = off,
            pace = Vector2.Dot(vel, Heading2(head)),
            wide = half.x * c + half.y * s,
            deep = half.x * s + half.y * c,
        };
    }

    /// <summary>Windschatten hinter dem nächsten Wagen voraus, 0 bis 1.</summary>
    float Tow(RaceTrack t, int self)
    {
        RaceBody me = raceBodies[self];
        float best = 0;
        for (int j = 0; j < raceBodyCount; j++)
        {
            if (j == self)
                continue;
            RaceBody o = raceBodies[j];
            float gap = t.Ahead(me.way, o.way) - me.deep - o.deep;
            if (gap > -.5f && gap < 14 && o.pace > 5)
                best = Max(best, Sat(1.1f - gap / 14) * Sat(1.5f - Abs(o.off - me.off) / 1.4f));
        }
        return best;
    }

    // ---------------------------------------------------------------- Fahrer

    void Drive(int self, RaceTrack t, float dt)
    {
        Racer r = racers[self];
        RaceBody me = raceBodies[self];
        // Wer zuerst kommt, nimmt den vordersten freien Platz, sonst versperrten die hinteren den Weg
        if (r.slot < 0 && Mathf.Repeat(t.grid[0].x - r.way, t.length) < 70)
            for (r.slot = 0; racers.Exists(o => o != r && o.slot == r.slot);)
                r.slot++;
        Vector2 slot = t.grid[Mathf.Max(0, r.slot)];
        if (r.parked)
        {
            // Auf dem Startplatz: sanft ausgerichtet. Weggestoßen fährt er noch eine Runde
            Vector2 home = t.Spot(slot.x, slot.y);
            r.vel = Vector2.zero;
            r.at = Vector2.MoveTowards(r.at, home, 1.1f * dt);
            r.yaw += Mathf.Clamp(Turn(r.yaw, t.Heading(slot.x)), -.6f * dt, .6f * dt);
            r.slip = r.yawRate = 0;
            r.parked = (r.at - home).sqrMagnitude < 9;
            Suspend(r, 0, 0, 0, dt);
            return;
        }
        if (raceState == Heat.Countdown)
        {
            Suspend(r, 0, 0, 0, dt);
            return;
        }
        bool chase = fieldRacing && !r.done;
        float v = r.vel.magnitude,
            tempo = fieldRacing ? RaceTempo : Mathf.Clamp(RaceTempo, 1, 1.2f) * (raceState == Heat.Grid && raceWait > 0 ? 1.25f : 1), // heimwärts trödelt keiner, erst recht nicht, wenn das Motorrad schon wartet
            band = chase ? 1 + cfg.raceBand * Mathf.Clamp((bikeRaceWay - r.total) / BandWay, -1, 1) : 1,
            pace = tempo * band * (1 - cfg.raceSpread * r.rank),
            hold = Max(3, cfg.raceGrip * 9.81f * pace * pace),
            accel = cfg.raceAccel * pace,
            brake = Min(cfg.raceBrake * Max(1, pace), .95f * hold);
        bool mud = t.Dirty(r.way, r.off);
        if (mud)
            hold *= .7f;
        r.tow = Mathf.MoveTowards(r.tow, Tow(t, self), 3 * dt);
        float top = RivalPace(r.slot) * pace * (1 + cfg.raceDraft * r.tow) * (mud ? .85f : 1);
        r.calm = Max(0, r.calm - dt);
        Falter(r, self, chase, v, dt);

        // Strecke voraus
        float here = Max(.3f, 1 - t.Bend(r.way) * r.off), // so viele Meter fährt er hier je Meter Mittellinie
            look = Mathf.Clamp(4 + .42f * v, 5, 24) / here,
            use = r.fault == Slip.Late ? 1.45f : r.calm > 0 ? .66f : .78f,
            limit = r.fault == Slip.Lift ? .7f * top : top,
            stop = .8f * brake,
            reach = v * v / (2 * stop) + 8,
            stride = Max(2, reach / 20);
        for (float d = 0; d < reach; d += stride)
        {
            float there = r.way + d / here,
                curve = Abs(t.LineBend(there));
            if (Abs(r.lane - t.Line(r.way)) > 1.5f) // neben der Ideallinie zählt der eigene Bogen
            {
                float mid = t.Bend(there);
                curve = Max(curve, Abs(mid / Max(.3f, 1 - mid * r.lane)));
            }
            limit = Min(limit, Sqrt(use * hold / Max(curve, .0005f) + 2 * stop * d));
        }

        // Linie: Ideallinie samt eigener Note, auf dem Heimweg der Startplatz
        float want = t.Line(r.way + look) + r.bias,
            low = t.SoftLeft(r.way + look),
            high = t.SoftRight(r.way + look),
            left = Mathf.Repeat(slot.x - r.way, t.length); // Weg bis zum Startplatz
        if (r.fault == Slip.Wide)
            want -= Mathf.Sign(t.Bend(r.way + look)) * 2.8f;
        if (!fieldRacing)
        {
            if (left > t.length - 1.2f)
                left -= t.length;
            if (left < 42)
            {
                want = slot.y;
                low = Min(low, want);
                high = Max(high, want);
                limit = Min(limit, Max(.9f, Sqrt(5 * Max(0, left - .2f))));
            }
            if (Abs(left) < 1.2f && Abs(r.off - slot.y) < 1 && v < 3)
            {
                r.parked = true;
                return;
            }
        }
        want = Mathf.Clamp(want, low, high);
        float lane = ChooseLane(r, self, t, want, low, high, limit, here, out bool free);
        if (!fieldRacing && left < 42)
            (lane, free) = (want, true); // auf den eigenen Startplatz, die Nachbarn stehen daneben
        r.lane = Mathf.MoveTowards(r.lane, lane, (2.5f + .26f * v) * dt);

        // Abstand halten, solange jemand im Weg ist
        float calmGap = Lerp(1.7f, .5f, cfg.raceAggro);
        for (int j = 0; j < raceBodyCount; j++)
        {
            if (j == self)
                continue;
            RaceBody o = raceBodies[j];
            float ahead = t.Ahead(r.way, o.way) * here,
                gap = ahead - me.deep - o.deep;
            // Heimwärts hintereinander, damit sich beim Einparken keine Wege kreuzen
            if (!fieldRacing && j < racers.Count && !racers[j].parked && (ahead > 0 || ahead == 0 && j < self) && ahead < 15 * cfg.vehicleScale)
                limit = Min(limit, Max(0, o.pace - .5f * (15 * cfg.vehicleScale - ahead)));
            // Nebeneinander und kein Platz: Wer weiter hinten liegt, reiht sich ein
            if (!free && gap < .5f && ahead > -.01f && Abs(o.off - r.off) < me.wide + o.wide + 1.4f)
                limit = Min(limit, Max(6, .86f * o.pace));
            if (ahead <= 0 || gap < -1.5f || gap > reach || Abs(o.off - r.off) > me.wide + o.wide + .2f)
                continue;
            float other = Max(0, o.pace);
            limit = Min(limit, gap < calmGap ? .92f * other : Sqrt(other * other + 1.4f * stop * (gap - calmGap)));
        }

        // Lenken: Bogen durch den Zielpunkt (Pure Pursuit)
        if (chase && fieldTime < r.react)
            limit = 0;
        Vector2 nose = r.Nose,
            dir = v > 1.5f ? r.vel / v : nose,
            aside = new Vector2(dir.y, -dir.x),
            aim = t.Spot(r.way + look, r.lane) - r.at;
        float curveWish = Mathf.Clamp(2 * Vector2.Dot(aim, aside) / Max(4, aim.sqrMagnitude), -.18f, .18f);
        bool behind = Vector2.Dot(aim, dir) < 0;
        if (behind) // steht verkehrt herum: voll einschlagen
            curveWish = Vector2.Dot(aim, aside) < 0 ? -.18f : .18f;

        // Festgefahren, auch hinter einem stehenden Hindernis: kurz zurücksetzen, danach ist Platz zum Ausscheren
        r.stuck = v < .7f && fieldTime > 2 ? r.stuck + dt : 0;
        if (v > 7)
            r.tries = 0;
        if (r.stuck > 1.4f && r.back <= 0)
        {
            r.back = Min(.9f + .7f * r.tries++, 3); // jedes Mal etwas weiter
            r.stuck = 0;
        }
        float pull = Mathf.Clamp((limit - v) * 5, -brake, accel * Max(.2f, 1 - .7f * Sq(v / Max(1, top)))),
            side = 0;
        if (r.spin > 0)
        {
            // Quer über die Bahn: nur noch Reibung
            r.spin = Max(0, r.spin - dt);
            pull = -.42f * hold;
            if (r.spin <= 0)
                r.calm = 1.6f;
        }
        else
        {
            side = Mathf.Clamp(curveWish * v * v, -hold, hold);
            float room = Sqrt(Max(.08f * hold * hold, hold * hold - side * side));
            pull = Mathf.Clamp(pull, -room, room);
        }

        float load = Abs(side) / hold,
            drift = Mathf.Sign(side) * cfg.raceDrift * Mathf.Deg2Rad * Smooth01(Sat((load - .5f) / .45f)) * Sat((v - 5) / 5);
        if (r.fault == Slip.Loose)
            drift = drift * 2.4f + .12f * Mathf.Sign(side) * Sat(v / 10);
        r.slip = Lerp(r.slip, drift, Ease(Abs(drift) > Abs(r.slip) ? 4 : 6, dt));
        pull -= 3.5f * Abs(Sin(r.slip)) * Sat(v / 6);

        if (r.back > 0)
        {
            r.back -= dt;
            r.vel = Vector2.MoveTowards(r.vel, nose * -2.2f, 6 * dt);
            r.yaw -= Mathf.Sign(curveWish) * .5f * dt;
        }
        else if (v > 1.5f)
        {
            if (Vector2.Dot(r.vel, nose) < -.2f * v && r.spin <= 0)
                r.vel = Vector2.MoveTowards(r.vel, Vector2.zero, .8f * hold * dt); // rückwärts weggestoßen, erst ausrutschen
            else
            {
                r.vel += aside * (side * dt);
                r.vel = r.vel.normalized * Max(0, v + pull * dt);
                float course = Mathf.Atan2(r.vel.x, r.vel.y);
                r.yawRate += (70 * Turn(r.yaw, course + r.slip) - 14 * r.yawRate) * dt;
            }
        }
        else
        {
            // Schritttempo: Die Räder geben die Richtung vor
            float roll = Max(0, Vector2.Dot(r.vel, nose)) + Max(pull, -20) * dt;
            r.vel = Vector2.Lerp(r.vel, nose * Max(0, roll), Ease(12, dt));
            r.vel = nose * Max(Vector2.Dot(r.vel, nose), Max(0, roll)) + (r.vel - nose * Vector2.Dot(r.vel, nose));
            r.yawRate = Lerp(r.yawRate, limit > .5f ? curveWish * Max(1.4f, roll) : 0, Ease(8, dt));
        }
        r.yawRate = Mathf.Clamp(r.yawRate, -5, 5);
        r.yaw = Mathf.Repeat(r.yaw + r.yawRate * dt, 2 * Mathf.PI);
        // Beim Hochschalten eine kurze Fehlzuendung am jeweiligen Auspuff.
        float interval = Max(1, RivalPace(self) * RaceTempo / 5);
        if (chase && pull > 0 && clock - r.backfire > 1.4f &&
            Mathf.FloorToInt(v / interval) < Mathf.FloorToInt(r.vel.magnitude / interval))
        {
            r.backfire = clock;
            RaceSound(r, "cityBang", cfg.bangVolume * cfg.raceExhaust);
        }
        r.at += r.vel * dt;
        float wheels = Mathf.Atan(2.55f * cfg.vehicleScale * curveWish) - r.slip; // im Drift gegengelenkt
        r.steer = Lerp(r.steer, r.back > 0 ? -20 * Mathf.Sign(curveWish) : Mathf.Clamp(wheels * Mathf.Rad2Deg, -32, 32), Ease(12, dt));
        Suspend(r, side, pull, mud ? 1 : 0, dt);
        Skid(r, v, pull < -.7f * brake && v > 6, dt);
    }

    /// <summary>Fahrfehler im eingestellten Takt. Danach fährt er eine Weile vorsichtig zurück auf die Linie.</summary>
    void Falter(Racer r, int self, bool chase, float v, float dt)
    {
        if (r.fault != Slip.None)
        {
            r.slipLeft -= dt;
            if (r.slipLeft > 0)
                return;
            r.fault = Slip.None;
            r.calm = Max(r.calm, 1.4f);
            return;
        }
        if (!chase || cfg.raceErrors <= 0 || r.spin > 0 || v < 8)
            return;
        r.slipWait -= dt * cfg.raceErrors;
        if (r.slipWait > 0)
            return;
        int roll = self * 23 + raceNumber * 41 + ++r.faults * 7;
        r.slipWait = 60 * (.5f + Scatter(roll));
        r.fault = (Slip)(1 + Whole(3.99f * Scatter(roll + 3)));
        r.slipLeft = .8f + .7f * Scatter(roll + 5);
    }

    /// <summary>
    /// Querablage, auf der niemand im Weg ist: die gewünschte Linie, die bisherige oder knapp neben einem anderen vorbei.
    /// Ist nirgends Platz, bleibt er dahinter.
    /// </summary>
    float ChooseLane(Racer r, int self, RaceTrack t, float want, float low, float high, float pace, float here, out bool free)
    {
        RaceBody me = raceBodies[self];
        float best = r.off, // kein Platz: Spur halten, notfalls durch den Schlamm
            least = float.PositiveInfinity,
            margin = fieldRacing ? Lerp(1, .35f, cfg.raceAggro) : .2f, // beim Einparken reicht wenig
            eager = Lerp(1.3f, 2.4f, cfg.raceAggro);
        void Weigh(float lane)
        {
            if (lane < low - .01f || lane > high + .01f)
                return;
            float cost = Abs(lane - want) + .5f * Abs(lane - r.lane) + .25f * Abs(lane - r.off);
            if (cost >= least)
                return;
            for (int j = 0; j < raceBodyCount; j++)
            {
                if (j == self)
                    continue;
                RaceBody o = raceBodies[j];
                float ahead = t.Ahead(r.way, o.way) * here,
                    gap = Abs(ahead) - me.deep - o.deep;
                // Hinter ihm zählt nur, wer schon daneben liegt
                if (ahead < 0 ? gap > .5f : gap > 3 + Max(0, pace - o.pace) * eager)
                    continue;
                float need = me.wide + o.wide + margin;
                if (Abs(lane - o.off) < need - .03f)
                    return;
                if (gap < .8f && (lane - o.off) * (r.off - o.off) < 0)
                    return; // nicht durch ihn hindurch auf die andere Seite
            }
            (best, least) = (lane, cost);
        }
        Weigh(want);
        Weigh(r.lane);
        for (int j = 0; j < raceBodyCount; j++)
        {
            if (j == self || Abs(t.Ahead(r.way, raceBodies[j].way)) > 60)
                continue;
            float need = me.wide + raceBodies[j].wide + margin;
            Weigh(raceBodies[j].off - need);
            Weigh(raceBodies[j].off + need);
        }
        free = least < float.PositiveInfinity;
        return best;
    }

    // ---------------------------------------------------------------- Kontakt

    /// <summary>Tiefe der Überschneidung zweier gedrehter Rechtecke, 0 = frei. push zeigt von b nach a.</summary>
    static float Overlap(Vector2 a, Vector2 halfA, float yawA, Vector2 b, Vector2 halfB, float yawB, out Vector2 push)
    {
        push = Vector2.right;
        Vector2 d = a - b;
        if (d.sqrMagnitude > 2 * (halfA.sqrMagnitude + halfB.sqrMagnitude))
            return 0;
        Vector2 zA = Heading2(yawA),
            xA = new Vector2(zA.y, -zA.x),
            zB = Heading2(yawB),
            xB = new Vector2(zB.y, -zB.x);
        float least = float.PositiveInfinity;
        for (int k = 0; k < 4; k++)
        {
            Vector2 axis = k == 0 ? xA : k == 1 ? zA : k == 2 ? xB : zB;
            float reach = halfA.x * Abs(Vector2.Dot(xA, axis)) + halfA.y * Abs(Vector2.Dot(zA, axis)) + halfB.x * Abs(Vector2.Dot(xB, axis)) + halfB.y * Abs(Vector2.Dot(zB, axis)),
                apart = Vector2.Dot(d, axis),
                deep = reach - Abs(apart);
            if (deep <= 0)
                return 0;
            if (deep < least)
            {
                least = deep;
                push = apart < 0 ? -axis : axis;
            }
        }
        return least;
    }

    void Collide(RaceTrack t)
    {
        bool rides = raceBodyCount > racers.Count && !Staged;
        for (int pass = 0, last = 1; pass < 20 && pass <= last; pass++)
        {
            for (int i = 0; i < racers.Count; i++)
            {
                Racer a = racers[i];
                for (int j = i + 1; j < racers.Count; j++)
                {
                    Racer b = racers[j];
                    float deep = Overlap(a.at, a.half, a.Body, b.at, b.half, b.Body, out Vector2 n);
                    if (deep <= 0)
                        continue;
                    last = pass + 1; // noch einmal nachsehen, solange sich etwas berührt
                    float heavyA = a.parked ? 4 : 1,
                        heavyB = b.parked ? 4 : 1,
                        part = heavyB / (heavyA + heavyB);
                    a.at += n * (deep * part);
                    b.at -= n * (deep * (1 - part));
                    if (pass == 0)
                        Bump(a, heavyA, b, heavyB, n);
                }
                if (rides)
                {
                    Vector2 me = BikeOnTrack;
                    var half = new Vector2(cfg.bikeRound, 1.12f * cfg.vehicleScale);
                    float deep = Overlap(a.at, a.half, a.Body, me, half, BikeYaw * Mathf.Deg2Rad, out Vector2 n);
                    if (deep > 0)
                    {
                        last = pass + 1;
                        // Das Motorrad ist leichter. Steht es an der Wand, weicht zuletzt der Wagen ganz aus
                        float part = pass >= 2 ? 1 : .4f;
                        a.at += n * (deep * part);
                        BikeOnTrack = KeepInside(t, me - n * (deep * (1 - part)), cfg.bikeRound, ref bikeWay, out _, out _);
                        if (pass == 0)
                            BumpBike(a, n);
                    }
                }
                TouchWall(a, t, pass == 0);
            }
        }
    }

    /// <summary>Hält einen Punkt mit dem Abstand round zwischen den Wänden. wall zeigt ins Freie, falls er anstieß.</summary>
    static Vector2 KeepInside(RaceTrack t, Vector2 spot, float round, ref float way, out Vector2 wall, out float over)
    {
        wall = Vector2.zero;
        over = 0;
        float off = t.Project(spot, ref way),
            low = t.WallLeft(way) + round,
            high = t.WallRight(way) - round;
        if (off >= low && off <= high)
            return spot;
        float head = t.Heading(way);
        var right = new Vector2(Cos(head), -Sin(head));
        over = off < low ? low - off : off - high;
        wall = off < low ? right : -right;
        return spot + wall * over;
    }

    void TouchWall(Racer r, RaceTrack t, bool hits)
    {
        float turn = r.Body - t.Heading(r.way),
            round = r.half.x * Abs(Cos(turn)) + r.half.y * Abs(Sin(turn)) + .5f * r.half.y * r.half.y * Abs(t.Bend(r.way)),
            way = r.way;
        r.at = KeepInside(t, r.at, round, ref way, out Vector2 wall, out float over);
        if (over <= 0 || !hits)
            return;
        float into = -Vector2.Dot(r.vel, wall);
        if (into <= 0)
            return;
        r.vel += wall * (into * (1 + .25f * cfg.raceRecoil));
        r.vel *= 1 - .22f * Sat(into / 7);
        r.yawRate += .3f * Turn(r.yaw, t.Heading(r.way)) * Sat(into / 4);
        if (into < 1.5f)
            return;
        Shake(r, wall * into);
        r.calm = Max(r.calm, 1);
        RaceSound(r, "magnetClang", cfg.raceBump * Sat(into / 9));
    }

    /// <summary>Stoß zwischen zwei Teilnehmern.</summary>
    void Bump(Racer a, float heavyA, Racer b, float heavyB, Vector2 n)
    {
        float into = -Vector2.Dot(a.vel - b.vel, n);
        if (into <= 0)
            return;
        float push = into * (1 + .35f * cfg.raceRecoil) / (1 / heavyA + 1 / heavyB);
        a.vel += n * (push / heavyA);
        b.vel -= n * (push / heavyB);
        Kick(a, b.at - a.at, n * push);
        Kick(b, a.at - b.at, n * -push);
        if (into < 1)
            return;
        Halt(a);
        Halt(b);
        Shake(a, n * into);
        Shake(b, n * -into);
        RaceSound(a, "magnetClang", cfg.raceBump * Sat(into / 7));
        a.bumps++;
        b.bumps++;
        // Ein harter Stoß kann den Vorderen aus der Spur drehen
        Spin(Circuit.Ahead(a.way, b.way) > 0 ? b : a, into, Vector2.Dot(a.at - b.at, n) < 0 ? -1 : 1);
    }

    void BumpBike(Racer r, Vector2 n)
    {
        const float light = .55f;
        float turn = bikeTurn * Mathf.Deg2Rad,
            into = -Vector2.Dot(r.vel - Heading2(turn) * bikeSpeed - bikeShove, n);
        if (into <= 0)
            return;
        Vector2 fwd = Heading2(turn),
            right = new Vector2(fwd.y, -fwd.x);
        float push = into * (1 + .35f * cfg.raceRecoil) / (1 + 1 / light);
        r.vel += n * push;
        Kick(r, BikeOnTrack - r.at, n * push);
        Vector2 back = n * (-push / light);
        if (!bikeAir)
            bikeSpeed = Max(-1.5f, bikeSpeed + Vector2.Dot(back, fwd));
        bikeShove += right * Vector2.Dot(back, right);
        if (into < 1 || bikeBumpWait > 0)
            return;
        bikeBumpWait = .25f;
        r.bumps++;
        float hard = Sat(into / 8);
        Shake(r, n * into);
        Spin(r, into, Vector2.Dot(n, r.Nose) < 0 ? -1 : 1);
        bikeWobble = Max(bikeWobble, .5f * hard);
        bikeSagSpeed += .6f * hard;
        bikeLeanSpeed -= 90 * hard * Vector2.Dot(back.normalized, right);
        shake = Max(shake, mild ? 0 : .16f * hard);
        BikeSound("magnetClang", cfg.raceBump * hard);
        BikeSmoke("ember", 4, .06f);
    }

    /// <summary>Ein Stoß außerhalb der Mitte dreht den Wagen an.</summary>
    static void Kick(Racer r, Vector2 lever, Vector2 push) => r.yawRate += Mathf.Clamp(.12f * (lever.y * push.x - lever.x * push.y), -1.6f, 1.6f);

    /// <summary>Ein Stoß beendet den Dreher. Der Wagen bleibt stehen, wie er gerade steht, und muss selbst wenden.</summary>
    static void Halt(Racer r)
    {
        if (r.spin <= 0)
            return;
        r.yaw = Mathf.Repeat(r.Body, 2 * Mathf.PI);
        r.spin = 0;
        r.calm = 1.6f;
    }

    void Spin(Racer r, float into, float side)
    {
        if (into < 3.5f || r.spin > 0 || r.parked || r.calm > 0 || Scatter(r.bumps * 19 + raceNumber * 7 + Whole(r.total)) >= cfg.raceCrash)
            return;
        r.spin = SpinTime;
        r.spinSide = side;
        r.fault = Slip.None;
        RaceSound(r, "tireDrift", cfg.raceSkid * 1.4f);
    }

    /// <summary>Rempler: Der Aufbau kippt vom Stoß weg und federt nach.</summary>
    void Shake(Racer r, Vector2 push)
    {
        Vector2 nose = r.Nose;
        float much = cfg.raceLean * (mild ? .35f : 1);
        r.leanRate += much * Mathf.Clamp(9 * Vector2.Dot(push, new Vector2(nose.y, -nose.x)), -55, 55);
        r.dipRate += much * Mathf.Clamp(-7 * Vector2.Dot(push, nose), -45, 45);
        r.sagRate += much * .5f * Sat(push.magnitude / 8);
    }

    // ---------------------------------------------------------------- Aufbau, Reifen, Ton

    /// <summary>Federn: side und pull in m/s². Der Aufbau neigt sich nach außen, nickt beim Bremsen und federt ein.</summary>
    void Suspend(Racer r, float side, float pull, float rough, float dt)
    {
        float much = cfg.raceLean * (mild ? .35f : 1),
            lean = Mathf.Clamp(.38f * side, -5.5f, 5.5f) * much,
            dip = Mathf.Clamp(.24f * pull, -3.2f, 2.4f) * much,
            sag = .0022f * Abs(side) * much + rough * .03f * Sin(r.total * 2.3f) * much;
        r.leanRate += ((lean - r.lean) * 80 - 10 * r.leanRate) * dt;
        r.lean = Mathf.Clamp(r.lean + r.leanRate * dt, -8, 8);
        r.dipRate += ((dip - r.dip) * 90 - 11 * r.dipRate) * dt;
        r.dip = Mathf.Clamp(r.dip + r.dipRate * dt, -5, 5);
        r.sagRate += ((sag - r.sag) * 160 - 12 * r.sagRate) * dt;
        r.sag = Mathf.Clamp(r.sag + r.sagRate * dt, -.05f, .08f);
    }

    void Skid(Racer r, float v, bool braking, float dt)
    {
        r.skidWait -= dt;
        r.squealWait -= dt;
        bool slides = r.spin > 0 || Abs(r.slip) > 9 * Mathf.Deg2Rad && v > 7;
        if (!(slides || braking) || r.skidWait > 0)
            return;
        r.skidWait = r.spin > 0 ? .05f : .11f;
        Vector2 tail = (r.at - Heading2(r.Body) * (1.3f * cfg.vehicleScale)) / CityScale;
        Vector3 at = CarFloor + CitySpot(tail.x, tail.y, .1f);
        if ((at - viewCamera.transform.position).sqrMagnitude < 2500)
            Burst(at.x, at.y, at.z, "coal", 1, .09f);
        if (!slides || r.squealWait > 0)
            return;
        r.squealWait = 1.3f + Scatter(Whole(r.total));
        RaceSound(r, "tireDrift", cfg.raceSkid * Sat(.4f + 2 * Abs(r.slip)));
    }

    void RaceSound(Racer r, string id, float volume)
    {
        Vector3 at = CarFloor + CitySpot(r.at.x / CityScale, r.at.y / CityScale, .6f);
        SoundAt(id, volume, at.x, at.y, at.z);
    }

    /// <summary>Zeichnet das Feld: Räder am Boden und eingelenkt, der Aufbau auf seinen Federn.</summary>
    void DrawField(Vector3 floor)
    {
        for (int i = 0; i < racers.Count; i++)
        {
            Racer r = racers[i];
            Vector3 at = floor + CitySpot(r.at.x / CityScale, r.at.y / CityScale, RoadRise);
            if (raceState == Heat.Lost)
            {
                at.y += ReturnLift(i);
                DrawMarshal(at, i);
            }
            float turn = r.Body * Mathf.Rad2Deg;
            RoadMotion m = VehicleBox(r.model, 8510 + i, at, Quaternion.Euler(0, turn, 0), cfg.vehicleScale);
            m.sprung = true;
            (m.steer, m.nose, m.lean, m.sag) = (r.steer, r.dip, r.lean, r.sag);
            // Im Rennen zählt die Straße, sonst mustern sie das Motorrad
            Vector3 look = fieldRacing && !Staged ? at + Quaternion.Euler(0, turn + r.steer, 0) * new Vector3(0, .8f, 14) : floor + bikeAt;
            Matrix4x4 body = DrawLiveCar(r.model, at, turn, 1, 8510 + i, look);
            if (fieldRacing && !Staged) ExhaustAt(body, r.model, clock - r.backfire);
            if (r.sagRate == 0 || !Circuit.Dirty(r.way, r.off) || r.vel.sqrMagnitude < 9 || mild)
                continue;
            for (int k = 0; k < 6; k++) // Schlamm spritzt hinter den Rädern hoch
            {
                float age = Mathf.Repeat(r.total * .3f + k * .37f, 1);
                Vector3 drop = at + Quaternion.Euler(0, turn, 0) * new Vector3((k % 2 * 2 - 1) * (.9f + .5f * age), 1.1f * Sin(age * Mathf.PI), -1.2f - 1.6f * age);
                ExtraPiece("raceBrown", drop, Quaternion.identity, Vector3.one * (.15f * (1 - .5f * age)));
            }
        }
    }
}
