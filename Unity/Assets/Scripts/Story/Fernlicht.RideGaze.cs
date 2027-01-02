using UnityEngine;

// Blicke beim Fahren: Char, Inuit und Motorrad schauen gemeinsam dorthin, wohin der rechte Stick oder die Maus zeigt, und
// im Vorbeifahren in die Spiegel der Stadt. Der Blick kehrt immer von selbst zurück. Je sauberer das Motorrad, desto
// arroganter schaut es. Regler: Seite Ride Gaze. Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float gazeSpeed = 220; // Grad je Sekunde
        public float gazeHead = 70; // größter Kopfwinkel in Grad
        public float gazeMirror = 16; // m, so nah wird ein Spiegel angesehen
        public float gazeBack = .8f; // s bis zur Rückkehr nach dem letzten Stickausschlag
        public float gazeAsideMost = 3; // s, längste Dauer des Blicks am Rucksack vorbei
        public float prideDirtyLid = -34; // Lidstellung schmutzig (Grad, mehr = weiter zu)
        public float prideCheerLid = -12; // gewaschen
        public float prideChampagneLid = -2; // nach dem Champagner
        public float prideCleanLid = 7; // makellos: halb gesenkt wie die arroganten Wagen
        public float prideDirtyNose = -4; // Kopfhöhe schmutzig in Grad, minus = hängend
        public float prideCleanNose = 7; // sauber: gehobene Schnauze
        public float prideCheer = .25f; // Stolz nach dem Aufblühen, 0 = schmutzig, 1 = makellos
        public float washClean = .5f; // Sauberkeit nach der Waschstraße
        public float champClean = .75f; // nach dem Champagner
        public float washDirt = .3f; // Restschmutz nach der Waschstraße
        public float champDirt = .1f;
        public float prideBlend = 2.5f; // s Überblendung
    }

    float rideStick, // Blick per Stick in Grad
        rideStickIdle = 99,
        rideGaze, // Blick relativ zur Fahrtrichtung in Grad, geglättet
        bikePride = -1; // 0 bis 1, -1 = noch nicht gesetzt
    int rideMirror = -1; // Spiegel, den alle ansehen

    /// <summary>Rechter Stick und Maus lenken den Blick, auch wenn die Kamera allein folgt.</summary>
    void GazeInput(float dx)
    {
        if (Abs(dx) < .0005f)
            return;
        rideStickIdle = 0;
        rideStick = Mathf.Clamp(rideStick + dx * Mathf.Rad2Deg * 2, -cfg.gazeHead, cfg.gazeHead);
    }

    /// <summary>Winkel zum Spiegel relativ zur Fahrtrichtung, in Grad.</summary>
    float MirrorBearing(int i)
    {
        Vector3 way = MirrorWorld(i, CarFloor) - (CarFloor + bikeAt);
        return Mathf.DeltaAngle(BikeYaw, Atan2(way.x, way.z) * Mathf.Rad2Deg);
    }

    void TickRideGaze(float dt)
    {
        rideStickIdle += dt;
        if (rideStickIdle > cfg.gazeBack)
            rideStick = Lerp(rideStick, 0, Ease(5, dt));
        bool stick = rideStickIdle <= cfg.gazeBack;
        float want = stick ? rideStick : 0;
        rideMirror = -1;
        if (girlClock >= 0) // alle drei sehen zum Rich Girl, nach dem Knall zum Kellner
            want = girlClock < GirlPop ? Mathf.Min(62, cfg.gazeHead) : -Mathf.Min(40, cfg.gazeHead);
        if (InRichTown && !BikeBusy)
        {
            float best = cfg.gazeMirror;
            for (int i = 0; i < MirrorSpots.Length; i++)
            {
                Vector3 way = MirrorWorld(i, CarFloor) - (CarFloor + bikeAt);
                float far = Dist(way.x, way.z),
                    bearing = MirrorBearing(i);
                // Mit dem Stick nur der Spiegel in Blickrichtung, sonst der nächste in Sichtweite des Kopfs
                if (far >= best || (stick ? Abs(Mathf.DeltaAngle(bearing, rideStick)) > 45 : Abs(bearing) > cfg.gazeHead + 25))
                    continue;
                best = far;
                rideMirror = i;
                want = Mathf.Clamp(bearing, -cfg.gazeHead, cfg.gazeHead);
            }
        }
        rideGaze = Mathf.MoveTowards(rideGaze, want, cfg.gazeSpeed * dt);
        float clean = Max(bikeClean, BikeCheers ? cfg.prideCheer : 0);
        bikePride = bikePride < 0 ? clean : Mathf.MoveTowards(bikePride, clean, dt / Max(.05f, cfg.prideBlend));
    }

    /// <summary>So stark gilt der Blick beim Fahren gegenüber anderen Blickzielen, 0 bis 1.</summary>
    float RideGazeHold => Mounted ? Sat(Abs(rideGaze) / 12) : 0;

    /// <summary>
    /// Kopfdrehung des Inuit hinten in Radiant. Ohne Blickziel schaut er höchstens gazeAsideMost Sekunden am Rucksack
    /// vorbei, dann wieder nach vorne.
    /// </summary>
    float FriendGaze()
    {
        float most = Max(.5f, cfg.gazeAsideMost),
            t = Mathf.Repeat(clock, most * 2),
            aside = Smooth01(Sat(t / .6f)) * (1 - Smooth01(Sat((t - most + .6f) / .6f))),
            hold = Sat(Abs(rideGaze) / 12);
        return Lerp(aside * cfg.friendAside, rideGaze, hold) * Mathf.Deg2Rad;
    }

    /// <summary>Wohin das Motorrad schaut, in der Welt.</summary>
    Vector3 BikeLookPoint(Vector3 floor)
    {
        if (rideMirror >= 0 && Abs(Mathf.DeltaAngle(rideGaze, MirrorBearing(rideMirror))) < 10)
            return MirrorWorld(rideMirror, floor) + Vector3.up * (1.2f * CityScale);
        return floor + bikeAt + Quaternion.Euler(0, BikeYaw + rideGaze, 0) * new Vector3(0, 1, 9);
    }

    /// <summary>Wert zur Sauberkeit p: schmutzig, gewaschen, nach dem Champagner und makellos, dazwischen fließend.</summary>
    float CleanScale(float p, float dirty, float washed, float champagne, float spotless)
    {
        float a = Mathf.Clamp(cfg.washClean, .01f, .97f),
            b = Mathf.Clamp(cfg.champClean, a + .01f, .99f);
        return p < a ? Lerp(dirty, washed, Max(0, p) / a) : p < b ? Lerp(washed, champagne, (p - a) / (b - a)) : Lerp(champagne, spotless, Sat((p - b) / (1 - b)));
    }

    float PrideLid() => champion ? cfg.prideCleanLid+8 : CleanScale(bikePride, cfg.prideDirtyLid, cfg.prideCheerLid, cfg.prideChampagneLid, cfg.prideCleanLid);

    /// <summary>So viel vom Schmutz ist noch da, 1 = alles.</summary>
    float StoryRust
    {
        get
        {
            int stage = cfg.rustPreview >= 0 ? Whole(cfg.rustPreview) :
                champion ? 4 : bikeJumps ? 3 : bikeWashed ? 2 : barrierBroken ? 1 : 0;
            return stage switch
            {
                1 => cfg.rustCity, 2 => cfg.rustWash, 3 => cfg.rustParty,
                4 => cfg.rustFinal, _ => cfg.rustStart
            };
        }
    }

    float DirtLeft
    {
        get
        {
            float rust = StoryRust;
            if (cfg.rustPreview >= 0 || champion) return rust;
            float dirt = CleanScale(dirtClean < 0 ? bikeClean : dirtClean,1,cfg.washDirt,cfg.champDirt,0);
            return Min(rust,dirt);
        }
    }

    float PrideNose => Lerp(cfg.prideDirtyNose, cfg.prideCleanNose, Max(0, bikePride));

    System.Collections.Generic.IEnumerable<Tool> RideGazeTools()
    {
        const string page = "Ride Gaze";
        yield return Cfg(page, nameof(Tuning.gazeSpeed), "Gaze turns", "°/s", 30, 720);
        yield return Cfg(page, nameof(Tuning.gazeHead), "Largest head angle", "°", 0, 110);
        yield return Cfg(page, nameof(Tuning.gazeMirror), "Looks into mirrors within", "m", 0, 40);
        yield return Cfg(page, nameof(Tuning.gazeBack), "Gaze returns after", "s", .1f, 5);
        yield return Cfg(page, nameof(Tuning.gazeAsideMost), "Inuit looks past the pack at most", "s", .5f, 12);
        yield return Cfg(page, nameof(Tuning.prideDirtyLid), "Bike lids when dirty", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideCheerLid), "Bike lids when washed", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideChampagneLid), "Bike lids after the champagne", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideCleanLid), "Bike lids when spotless", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideDirtyNose), "Bike head when dirty", "°", -12, 12);
        yield return Cfg(page, nameof(Tuning.prideCleanNose), "Bike head when spotless", "°", -12, 20);
        yield return Cfg(page, nameof(Tuning.washClean), "Cleanliness after the car wash", "", .05f, .95f);
        yield return Cfg(page, nameof(Tuning.champClean), "Cleanliness after the champagne", "", .1f, .99f);
        yield return Cfg(page, nameof(Tuning.washDirt), "Dirt left after the car wash", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.champDirt), "Dirt left after the champagne", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.prideCheer), "Pride when cheered up", "", .05f, .95f);
        yield return Cfg(page, nameof(Tuning.prideBlend), "Pride blends within", "s", .1f, 10);
    }
}
