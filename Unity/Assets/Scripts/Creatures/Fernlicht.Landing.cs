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
            bool stay = landHeld && i < birdsWanted && bird != null && bird.health > 0;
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

    /// <summary>Sitzplatz eines Papageis am Körper in der Welt.</summary>
    Vector3 LandSeat(int i, out float heading)
    {
        Vector3 front = torsoMatrix.GetColumn(2);
        heading = Atan2(front.x, front.z) + .5f * Curve(Sat(Sin(clock * .5f + i * 2) * 3));
        float lift = cfg.landLift * cfg.landSize,
            out_ = ShoulderX + cfg.landShoulderOut;
        Vector3 seat;
        switch (i)
        {
            case 0:
                seat = torsoMatrix.MultiplyPoint3x4(new Vector3(0, cfg.landHead, .02f));
                break;
            case 1:
            case 2:
                seat = torsoMatrix.MultiplyPoint3x4(
                    new Vector3(i == 1 ? -out_ : out_, ShoulderY + .05f, 0)
                );
                break;
            case 3:
                seat = torsoMatrix.MultiplyPoint3x4(new Vector3(.02f, .64f, -.27f));
                break;
            case 4:
            case 5:
                seat = ropeHands[i - 4] + Vector3.up * .03f; // liegt schon in Weltkoordinaten vor
                break;
            default:
                seat = torsoMatrix.MultiplyPoint3x4(new Vector3(-.14f, .48f, -.22f));
                break;
        }
        return seat + Vector3.up * lift;
    }

    /// <summary>Blendet einen Papagei von seiner Bahn auf den Sitzplatz. Gilt für Simulation und Bild.</summary>
    void LandBlend(int i, Animal bird)
    {
        float part = Curve(landBird[i]);
        if (part <= 0)
            return;
        Vector3 seat = LandSeat(i, out float heading);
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
            Vector3 seat = LandSeat(i, out float heading);
            bird.x = seat.x;
            bird.y = seat.y;
            bird.z = seat.z;
            bird.dir = heading;
            bird.slope = 0;
            Root(seat.x, seat.y, seat.z, heading, 0, 0, cfg.landSize);
            Part("parrot", 0, 0, 0, 0, 0);
            // Ab und zu schüttelt einer das Gefieder
            float shake = Sat(Sin(clock * .9f + i * 2.6f) * 8 - 7),
                flap = Lerp(-1.25f, -.7f + .4f * Sin(clock * 22), shake);
            for (int side = -1; side <= 1; side += 2)
                Put("parrotWing", .083f * side, .027f, 0, 0, 0, side * flap, side, 1, 1, true);
        }
        DrawLandedFlies();
    }

    void DrawLandedFlies()
    {
        for (int i = 0; i < LandFlyMax; i++)
        {
            float part = Curve(landFly[i]);
            if (part <= 0)
                continue;
            // Fest über den Körper verteilt, ohne Zufallszahlen
            float turn = i * 2.39996f,
                up = Loop(i * .618034f, 1),
                wide = .19f + .04f * Sin(i * 5.3f);
            Vector3 seat = torsoMatrix.MultiplyPoint3x4(
                new Vector3(wide * Sin(turn), -.12f + up * 1.05f, wide * .85f * Cos(turn))
            );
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
