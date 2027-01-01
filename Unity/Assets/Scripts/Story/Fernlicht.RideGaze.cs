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
        public float prideCheerLid = -12; // angefahren, aber ungewaschen
        public float prideCleanLid = 7; // sauber: halb gesenkt wie die arroganten Wagen
        public float prideDirtyNose = -4; // Kopfhöhe schmutzig in Grad, minus = hängend
        public float prideCleanNose = 7; // sauber: gehobene Schnauze
        public float prideCheer = .45f; // Stolz nach dem Aufblühen, 0 = schmutzig, 1 = sauber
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
        float clean = bikeWashed ? 1 : BikeCheers ? cfg.prideCheer : 0;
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

    float PrideLid()
    {
        float p = Max(0, bikePride),
            mid = Max(.01f, Mathf.Min(.99f, cfg.prideCheer));
        return p < mid ? Lerp(cfg.prideDirtyLid, cfg.prideCheerLid, p / mid) : Lerp(cfg.prideCheerLid, cfg.prideCleanLid, (p - mid) / (1 - mid));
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
        yield return Cfg(page, nameof(Tuning.prideCheerLid), "Bike lids when cheered up", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideCleanLid), "Bike lids when clean", "°", -40, 40);
        yield return Cfg(page, nameof(Tuning.prideDirtyNose), "Bike head when dirty", "°", -12, 12);
        yield return Cfg(page, nameof(Tuning.prideCleanNose), "Bike head when clean", "°", -12, 20);
        yield return Cfg(page, nameof(Tuning.prideCheer), "Pride when cheered up", "", .05f, .95f);
        yield return Cfg(page, nameof(Tuning.prideBlend), "Pride blends within", "s", .1f, 10);
    }
}
