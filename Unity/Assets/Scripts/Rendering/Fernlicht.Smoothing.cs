using UnityEngine;

// Glättung zwischen zwei Simulationsschritten.
//
// Das Spiel rechnet fest 90-mal je Sekunde, der Bildschirm zeigt aber 60, 144 oder 165 Bilder. Ohne Glättung bewegt
// sich die Figur in manchen Bildern gar nicht und in anderen doppelt, das sieht aus wie Ruckeln. Deshalb zeigt jedes
// Bild einen Zwischenstand der letzten beiden Schritte. Update stellt danach den echten Stand wieder her.
public sealed partial class Fernlicht
{
    /// <summary>Alle Werte der Spielfigur, die man im Bild als Bewegung sieht.</summary>
    struct Moment
    {
        public float x,
            y,
            z,
            dir,
            u,
            w,
            walkRate,
            clock,
            gait,
            camY,
            zoom,
            crouch,
            grapple,
            rescueTime;
        public Vector3 pet,
            star,
            snowball,
            dragon, // Ort
            flight; // Neigung, Schräglage und Flügelschlag des Drachen
        public float dragonDir;
        public Vector3 bike, // Motorrad: Ort
            bikeTilt, // Bug, Nicken, Schräglage
            bikeWay, // Richtung, Heck, Federweg
            friend, // Inuit auf dem Schrottplatz
            riderA, // Haltung auf dem Motorrad: Schräglage der Körper, Sitzhöhen
            riderB, // Fuß am Boden, Schieben samt Weg
            riderC, // Aufsprung, Lenker, Gas
            air; // Weg der Luftfahrzeuge über der Stadt
        public float friendDir;
    }

    const float SmoothLimit = 1.2f; // weitere Sprünge in einem Schritt sind Ortswechsel, keine Bewegung (m)

    Moment stepBefore; // Stand vor dem letzten Simulationsschritt
    Moment stepNow; // echter Stand, solange ein Zwischenstand gezeigt wird
    Moment stepShown; // gezeigter Zwischenstand
    bool showingBetween = false;
    float betweenPart = 1; // Anteil des letzten Schritts im gezeigten Bild

    Moment ReadMoment() =>
        new Moment
        {
            x = x,
            y = y,
            z = z,
            dir = dir,
            u = u,
            w = w,
            walkRate = walkRate,
            clock = clock,
            gait = gait,
            camY = camY,
            zoom = zoom,
            crouch = crouch,
            grapple = grapple,
            rescueTime = rescueTime,
            pet = petAt,
            star = starAt,
            snowball = snowballPosition,
            dragon = dragonAt,
            flight = new Vector3(dragonPitch, dragonBank, dragonFlap),
            dragonDir = dragonDir,
            bike = bikeAt,
            bikeTilt = new Vector3(bikePitch, bikeDip, bikeLean),
            bikeWay = new Vector3(bikeTurn, bikeSlip, bikeSag),
            friend = friendAt,
            friendDir = friendDir,
            riderA = new Vector3(riderLean, riderHeight, friendHeight),
            riderB = new Vector3(idleNow, pushNow, pushWay),
            riderC = new Vector3(mountClock, bikeSteerNow, bikeGas),
            air = airWay,
        };

    /// <summary>Merkt sich den Stand vor einem Simulationsschritt.</summary>
    void RememberStep()
    {
        stepBefore = ReadMoment();
        foreach (Animal e in creatures)
            RememberAnimal(e);
        foreach (Animal bird in birds)
            if (bird != null)
                RememberAnimal(bird);
        RememberBee();
        foreach (Rocket r in rockets)
            r.before = r.at;
        foreach (Bubble b in bubbles)
            b.before = b.at;
    }

    /// <summary>Haltung eines Tiers, soweit man sie im Bild als Bewegung sieht.</summary>
    struct Stance
    {
        public float pace,
            stride,
            slope,
            kick,
            death;
        public BlowPose look;
    }

    static Stance ReadStance(Animal e) =>
        new Stance
        {
            pace = e.pace,
            stride = e.stride,
            slope = e.slope,
            kick = e.kick,
            death = e.death,
            look = e.look,
        };

    static void RememberAnimal(Animal e)
    {
        e.before = new Vector3(e.x, e.y, e.z);
        e.beforeDir = e.dir;
        e.beforeStance = ReadStance(e);
    }

    void BlendAnimal(Animal e, float part)
    {
        e.now = new Vector3(e.x, e.y, e.z);
        e.nowDir = e.dir;
        Vector3 at = Between(e.before, e.now, part);
        e.x = at.x;
        e.y = at.y;
        e.z = at.z;
        e.dir = e.beforeDir + Delta(e.dir - e.beforeDir) * part;
        e.shown = at;
        e.shownDir = e.dir;
        e.nowStance = ReadStance(e);
        Stance a = e.beforeStance;
        e.pace = Lerp(a.pace, e.pace, part);
        e.stride = Lerp(a.stride, e.stride, part);
        e.slope = Lerp(a.slope, e.slope, part);
        if (e.kick > a.kick)
            e.kick = Lerp(a.kick, e.kick, part);
        if (a.death >= e.death) // sonst ist es in diesem Schritt gestorben
            e.death = Lerp(a.death, e.death, part);
        e.look = BlowPose.Mix(a.look, e.look, part);
        e.shownStance = ReadStance(e);
    }

    static void RestoreAnimal(Animal e)
    {
        Back(ref e.x, e.shown.x, e.now.x);
        Back(ref e.y, e.shown.y, e.now.y);
        Back(ref e.z, e.shown.z, e.now.z);
        Back(ref e.dir, e.shownDir, e.nowDir);
        Back(ref e.pace, e.shownStance.pace, e.nowStance.pace);
        Back(ref e.stride, e.shownStance.stride, e.nowStance.stride);
        Back(ref e.slope, e.shownStance.slope, e.nowStance.slope);
        Back(ref e.kick, e.shownStance.kick, e.nowStance.kick);
        Back(ref e.death, e.shownStance.death, e.nowStance.death);
        e.look = e.nowStance.look;
    }

    /// <summary>Stellt den Zwischenstand für dieses Bild ein. part: 0 = vorletzter, 1 = letzter Schritt.</summary>
    void ShowBetween(float part)
    {
        stepNow = ReadMoment();
        Moment a = stepBefore,
            b = stepNow;
        bool usable =
            b.clock > a.clock
            && b.clock - a.clock < .05f
            && new Vector3(b.x - a.x, b.y - a.y, b.z - a.z).sqrMagnitude
                < SmoothLimit * SmoothLimit;
        if (!usable)
            return;
        showingBetween = true;
        betweenPart = part;
        x = Lerp(a.x, b.x, part);
        y = Lerp(a.y, b.y, part);
        z = Lerp(a.z, b.z, part);
        dir = a.dir + Delta(b.dir - a.dir) * part;
        u = Lerp(a.u, b.u, part);
        w = Lerp(a.w, b.w, part);
        walkRate = Lerp(a.walkRate, b.walkRate, part);
        clock = Lerp(a.clock, b.clock, part);
        gait = Lerp(a.gait, b.gait, part);
        camY = Lerp(a.camY, b.camY, part);
        zoom = Lerp(a.zoom, b.zoom, part);
        crouch = Lerp(a.crouch, b.crouch, part);
        grapple = a.grapple > 0 && b.grapple > 0 ? Lerp(a.grapple, b.grapple, part) : b.grapple;
        rescueTime = Lerp(a.rescueTime, b.rescueTime, part);
        petAt = Between(a.pet, b.pet, part);
        starAt = Between(a.star, b.star, part);
        snowballPosition = Between(a.snowball, b.snowball, part);
        dragonAt = Between(a.dragon, b.dragon, part);
        dragonPitch = Lerp(a.flight.x, b.flight.x, part);
        dragonBank = Lerp(a.flight.y, b.flight.y, part);
        dragonFlap = Lerp(a.flight.z, b.flight.z, part);
        dragonDir = a.dragonDir + Delta(b.dragonDir - a.dragonDir) * part;
        bikeAt = Between(a.bike, b.bike, part);
        bikePitch = Lerp(a.bikeTilt.x, b.bikeTilt.x, part);
        bikeDip = Lerp(a.bikeTilt.y, b.bikeTilt.y, part);
        bikeLean = Lerp(a.bikeTilt.z, b.bikeTilt.z, part);
        bikeTurn = a.bikeWay.x + Mathf.DeltaAngle(a.bikeWay.x, b.bikeWay.x) * part;
        bikeSlip = Lerp(a.bikeWay.y, b.bikeWay.y, part);
        bikeSag = Lerp(a.bikeWay.z, b.bikeWay.z, part);
        friendAt = Between(a.friend, b.friend, part);
        friendDir = a.friendDir + Delta(b.friendDir - a.friendDir) * part;
        Vector3 pose = Vector3.Lerp(a.riderA, b.riderA, part),
            legs = Between(a.riderB, b.riderB, part),
            drive = Between(a.riderC, b.riderC, part);
        (riderLean, riderHeight, friendHeight) = (pose.x, pose.y, pose.z);
        (idleNow, pushNow, pushWay) = (legs.x, legs.y, legs.z);
        (mountClock, bikeSteerNow, bikeGas) = (drive.x, drive.y, drive.z);
        airWay = Between(a.air, b.air, part);
        stepShown = ReadMoment();
        foreach (Animal e in creatures)
            BlendAnimal(e, part);
        foreach (Animal bird in birds)
            if (bird != null)
                BlendAnimal(bird, part);
        BlendBee(part);
        foreach (Rocket r in rockets)
        {
            r.now = r.at;
            if (r.before != Vector3.zero)
                r.at = Between(r.before, r.now, part);
        }
        foreach (Bubble bubble in bubbles)
        {
            bubble.now = bubble.at;
            bubble.at = Between(bubble.before, bubble.now, part);
        }
    }

    /// <summary>
    /// Stellt nach dem Bild den echten Stand wieder her. Was inzwischen jemand geändert hat, etwa das Debug-Menü,
    /// bleibt geändert.
    /// </summary>
    void HideBetween()
    {
        if (!showingBetween)
            return;
        showingBetween = false;
        Moment s = stepShown,
            n = stepNow;
        if (x == s.x && z == s.z)
        {
            x = n.x;
            z = n.z;
        }
        Back(ref y, s.y, n.y);
        Back(ref dir, s.dir, n.dir);
        Back(ref u, s.u, n.u);
        Back(ref w, s.w, n.w);
        Back(ref walkRate, s.walkRate, n.walkRate);
        Back(ref clock, s.clock, n.clock);
        Back(ref gait, s.gait, n.gait);
        Back(ref camY, s.camY, n.camY);
        Back(ref zoom, s.zoom, n.zoom);
        Back(ref crouch, s.crouch, n.crouch);
        Back(ref grapple, s.grapple, n.grapple);
        Back(ref rescueTime, s.rescueTime, n.rescueTime);
        Back(ref petAt, s.pet, n.pet);
        Back(ref starAt, s.star, n.star);
        Back(ref snowballPosition, s.snowball, n.snowball);
        Back(ref dragonAt, s.dragon, n.dragon);
        Back(ref dragonPitch, s.flight.x, n.flight.x);
        Back(ref dragonBank, s.flight.y, n.flight.y);
        Back(ref dragonFlap, s.flight.z, n.flight.z);
        Back(ref dragonDir, s.dragonDir, n.dragonDir);
        Back(ref bikeAt, s.bike, n.bike);
        Back(ref bikePitch, s.bikeTilt.x, n.bikeTilt.x);
        Back(ref bikeDip, s.bikeTilt.y, n.bikeTilt.y);
        Back(ref bikeLean, s.bikeTilt.z, n.bikeTilt.z);
        Back(ref bikeTurn, s.bikeWay.x, n.bikeWay.x);
        Back(ref bikeSlip, s.bikeWay.y, n.bikeWay.y);
        Back(ref bikeSag, s.bikeWay.z, n.bikeWay.z);
        Back(ref friendAt, s.friend, n.friend);
        Back(ref friendDir, s.friendDir, n.friendDir);
        Back(ref riderLean, s.riderA.x, n.riderA.x);
        Back(ref riderHeight, s.riderA.y, n.riderA.y);
        Back(ref friendHeight, s.riderA.z, n.riderA.z);
        Back(ref idleNow, s.riderB.x, n.riderB.x);
        Back(ref pushNow, s.riderB.y, n.riderB.y);
        Back(ref pushWay, s.riderB.z, n.riderB.z);
        Back(ref mountClock, s.riderC.x, n.riderC.x);
        Back(ref bikeSteerNow, s.riderC.y, n.riderC.y);
        Back(ref bikeGas, s.riderC.z, n.riderC.z);
        Back(ref airWay, s.air, n.air);
        foreach (Animal e in creatures)
            RestoreAnimal(e);
        foreach (Animal bird in birds)
            if (bird != null)
                RestoreAnimal(bird);
        RestoreBee();
        foreach (Rocket r in rockets)
            if (r.before != Vector3.zero)
                r.at = r.now;
        foreach (Bubble b in bubbles)
            b.at = b.now;
    }

    static Vector3 Between(Vector3 a, Vector3 b, float part) =>
        (b - a).sqrMagnitude < SmoothLimit * SmoothLimit ? Vector3.Lerp(a, b, part) : b;

    static void Back(ref float value, float shown, float real)
    {
        if (value == shown)
            value = real;
    }

    static void Back(ref Vector3 value, Vector3 shown, Vector3 real)
    {
        if (value == shown)
            value = real;
    }
}
