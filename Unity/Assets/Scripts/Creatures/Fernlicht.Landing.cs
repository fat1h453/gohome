using UnityEngine;

// Freundlicher Dschungel: Steht die Figur eine Weile still, landen Papageien auf ihr, nachts dazu Glühwürmchen.
// Gehen und Ducken stören sie nicht. Springen, Rennen, Angreifen, Interagieren, Zielen, der Wechsel des Werkzeugs,
// Gespräche und Treffer scheuchen sie auf. Werte: Debug-Menü, Seite Jungle.
public sealed partial class Fernlicht
{
    const int LandFlyMax = 40;

    float landIdle; // Sekunden ohne Bewegung und Aktion
    bool landHeld; // Tiere kommen und bleiben, bis etwas sie aufscheucht
    float landLife; // Lebenspunkte im letzten Schritt
    int landItem; // Gegenstand in der Hand im letzten Schritt
    readonly float[] landBird = new float[7]; // 0 = fliegt frei, 1 = sitzt
    readonly float[] landFly = new float[LandFlyMax];

    void ResetLanding()
    {
        landIdle = 0;
        landHeld = false;
        System.Array.Clear(landBird, 0, landBird.Length);
        System.Array.Clear(landFly, 0, landFly.Length);
    }

    bool LandPlace =>
        cfg.landOn > .5f
        && biome == BiomeJungle
        && JunglePeace
        && state == StatePlaying
        && jungleScene == SceneNone
        && !InRealm
        && !InYard
        && !Visiting
        && !InCapsule
        && !OnShell
        && !ejecting
        && !Swimming
        && !Flinging
        && !Carried
        && !DragonHolds
        && !StoryHolds;

    /// <summary>Jede Aktion außer Gehen und Ducken.</summary>
    bool LandScare(bool moving) =>
        jump
        || use
        || tap
        || shoot
        || aim
        || moving && fast
        || delay > 0
        || dialog != 0
        || grapple > 0
        || airBlend > .6f
        || HeldNow != landItem
        || life < landLife - .01f
        || gesture
            is GesturePick
                or GestureSuit
                or GestureGlove
                or GestureUnglove
                or GestureSnatch
                or GestureGive;

    /// <summary>Läuft je Simulationsschritt, bevor die Einmal-Eingaben zurückgesetzt werden.</summary>
    void TickGuests(float dt)
    {
        bool moving = Dist(moveX, moveZ) > .05f,
            place = LandPlace,
            scared = !place || LandScare(moving);
        landLife = life;
        landItem = HeldNow;
        landIdle = scared || moving ? 0 : landIdle + dt;
        bool was = landHeld;
        if (scared)
            landHeld = false;
        else if (landIdle >= cfg.landWait)
            landHeld = true;

        bool night = NightLevel() > .5f;
        int birdsWanted = night && cfg.landNightBirds < .5f ? 0 : Whole(cfg.landParrots);
        float since = landIdle - cfg.landWait;
        for (int i = 0; i < landBird.Length; i++)
        {
            Animal bird = birds[i];
            bool stay = landHeld && i < birdsWanted && PerchFree(i) && bird != null && bird.health > 0;
            // Nacheinander: erst wer an der Reihe ist, hebt zur Figur ab
            bool due = landBird[i] > 0 || since >= i * cfg.landStagger;
            float before = landBird[i];
            landBird[i] = Mathf.MoveTowards(
                before,
                stay && due ? 1 : 0,
                dt / Max(.1f, stay ? cfg.landTime : cfg.landLeave)
            );
            if (bird == null)
                continue;
            if (before < 1 && landBird[i] >= 1 || was && !landHeld && before >= 1 && i % 2 == 0)
                SoundAt("parrot", cfg.landVolume * cfg.jungleVolume, bird.x, bird.y, bird.z);
        }

        int flies = night ? Mathf.Min(LandFlyMax, Whole(cfg.landFlies)) : 0;
        for (int i = 0; i < LandFlyMax; i++)
        {
            bool stay = landHeld && i < flies,
                due = landFly[i] > 0 || since >= i * cfg.landFlyStagger;
            landFly[i] = Mathf.MoveTowards(
                landFly[i],
                stay && due ? 1 : 0,
                dt / Max(.1f, stay ? cfg.landTime : cfg.landLeave)
            );
        }
    }

    /// <summary>Blendet einen Papagei von seiner Bahn auf den Sitzplatz. Gilt für Simulation und Bild.</summary>
    void LandBlend(int i, Animal bird)
    {
        float part = Curve(landBird[i]);
        if (part <= 0)
            return;
        Matrix4x4 place = LandSeat(i);
        Vector3 seat = place.GetColumn(3),
            front = place.GetColumn(2);
        float heading = Atan2(front.x, front.z);
        seat.y += cfg.landRise * Sin(part * 3.14159f); // im Bogen an und ab
        BlendBird(bird, seat, heading, part);
    }

    /// <summary>
    /// Sitzende Papageien und die Glühwürmchen. Läuft nach der Figur, damit sie ohne Nachziehen mitgehen.
    /// </summary>
    void DrawLanded()
    {
        if (biome != BiomeJungle)
            return;
        for (int i = 0; i < landBird.Length; i++)
        {
            if (landBird[i] < 1 || birds[i] == null)
                continue;
            Animal bird = birds[i];
            Matrix4x4 place = LandSeat(i);
            Vector3 seat = place.GetColumn(3),
                front = place.GetColumn(2);
            bird.x = seat.x;
            bird.y = seat.y;
            bird.z = seat.z;
            bird.dir = Atan2(front.x, front.z);
            bird.slope = 0;
            Matrix4x4 pose = place * Matrix4x4.Scale(Vector3.one * cfg.landSize);
            parent = pose;
            Part("parrot", 0, 0, 0, 0, 0);
            // Ab und zu lüftet einer kurz die Flügel, sonst liegen sie am Körper an und hängen nicht in die Kleidung
            float shake = Sat(Sin(clock * .9f + i * 2.6f) * 8 - 7) * (.5f + .5f * Sin(clock * 22));
            for (int side = -1; side <= 1; side += 2)
            {
                parent = pose * FoldedWing(side, shake);
                Part("parrotWing", 0, 0, 0, 0, 0);
            }
        }
        DrawLandedFlies();
    }

    /// <summary>
    /// Angelegter Flügel: Die Spannweite zeigt nach hinten zum Schwanz, die Fläche liegt an der Flanke. open 0 bis 1 hebt
    /// ihn leicht nach außen.
    /// </summary>
    static Matrix4x4 FoldedWing(int side, float open)
    {
        Vector3 along = new Vector3(side * (.02f + .5f * open), .02f + .25f * open, -1).normalized,
            out_ = new Vector3(side, .38f - .3f * open, 0).normalized;
        out_ = (out_ - along * Vector3.Dot(out_, along)).normalized;
        Vector3 lead = Vector3.Cross(along, out_) * side; // Vorderkante nach unten
        var pose = Matrix4x4.identity;
        pose.SetColumn(0, along * .72f);
        pose.SetColumn(1, out_);
        pose.SetColumn(2, lead * .52f);
        pose.SetColumn(3, new Vector4(side * .1f, .13f, .1f, 1));
        return pose;
    }

    void DrawLandedFlies()
    {
        FitLanding();
        for (int i = 0; i < LandFlyMax; i++)
        {
            float part = Curve(landFly[i]);
            if (part <= 0)
                continue;
            // Fest über die Hülle verteilt, siehe SpreadFlies. Der Abstand wächst mit der Größe, damit nichts einsinkt
            LandPlaceAt spot = landSpots[i];
            float glow = cfg.landFlySize * .05f;
            Vector3 seat = LandFrame(spot.on)
                .MultiplyPoint3x4(spot.at + Rotation(spot.turn, 0, 0) * Vector3.forward * (glow + cfg.landFlyGap));
            float away = (1 - part) * cfg.landFlyFrom,
                swirl = clock * 2.2f + i;
            seat += new Vector3(
                away * Sin(swirl),
                away * (.5f + .3f * Sin(swirl * 1.7f)),
                away * Cos(swirl)
            );
            float blink = 1 - cfg.landFlyBlink * (.5f + .5f * Sin(clock * 3.1f + i * 1.9f)),
                size = cfg.landFlySize * blink * Sat(part * 3);
            Put("firefly", seat.x, seat.y, seat.z, 0, 0, 0, size, size, size, false);
        }
    }
}
