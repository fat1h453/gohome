using UnityEngine;

// Gesten der Spielfigur: Aufheben, Anziehen, Sprechen, Angeln, Heilstation. Reine Darstellung.
//
// Der Auslöser wird aus dem Spielzustand abgelesen: Interact setzt hand auf .54 und ändert dabei ropes, coat, rod,
// laser, stinger, catchTime oder dialog. UpdateGesture vergleicht diese Werte mit dem letzten Bild.
public sealed partial class Fernlicht
{
    const int GestureNone = 0;
    const int GesturePick = 1; // vom Boden aufheben und einstecken
    const int GestureSuit = 2; // Schneeanzug schließen
    const int GestureGlove = 3; // Handschuh überziehen
    const int GestureUnglove = 8; // Handschuh ausziehen, dieselbe Bewegung rückwärts
    const int GestureBreathe = 4; // Ventil der Heilstation öffnen und durchatmen
    const int GestureGreet = 5; // dem Inuit winken
    const int GestureSnatch = 6; // Biene mit beiden Händen fangen
    const int GestureGive = 7; // Fisch überreichen
    const int GestureEarth = 9; // nach der Bruchlandung die Hand zur Erde strecken
    float earthWait = -1; // Sekunden bis dahin, negativ = steht nicht an
    bool statsAfterEarth; // V-tistics klappt erst auf, wenn der Blick zur Erde vorbei ist

    // Dauer je Geste in Sekunden
    static readonly float[] gestureSeconds = { 0, 1.15f, 1.9f, 2.2f, 2.8f, 1.3f, .8f, 1.7f, .9f, 3.4f };

    int gesture = GestureNone;
    float gestureClock = 0; // Sekunden seit Beginn der Geste
    Vector3 gestureSpot; // Ort des Gegenstands in der Welt
    string gestureItem; // Modell, das die Figur beim Aufheben in der Hand hält

    // Spielwerte des letzten Bildes
    float bodyHand = 0;
    float bodyCatch = 0;
    int bodyDialog = 0;
    int bodyEnding = 0;
    bool bodyCoat = false;
    bool bodyRod = false;
    bool bodyGlove = false;
    bool bodyStinger = false;

    // Angeln
    float rodHold = 0; // 0 = Angel auf dem Rücken, 1 = in den Händen
    float rodClock = 0; // Sekunden seit dem Auswerfen
    float rodBusy = 0; // 1 = beide Hände sind beim Auswerfen und Einholen, 0 = eine Hand trägt sie
    float reelClock = 9; // Sekunden seit dem Anbiss
    bool rodCasting = false; // Schnur ist ausgeworfen
    Vector3 floatSpot; // Schwimmer im Wasser
    Matrix4x4 torsoMatrix = Matrix4x4.identity; // Lage des Oberkörpers im letzten Bild
    Vector3 rodTip; // Rutenspitze in der Welt

    // Verläufe über die Dauer der Geste von 0 bis 1
    static readonly float[] pickBendTrack = { 0, 0, .34f, 1, .46f, 1, .78f, 0 };
    static readonly float[] pickReachTrack = { .06f, 0, .32f, 1, .44f, 1, .6f, 0 };
    static readonly float[] pickStowTrack = { .44f, 0, .62f, 1, .84f, 1, 1, 0 };
    static readonly float[] suitZipTrack = { .16f, 0, .3f, .1f, .56f, 1 };
    static readonly float[] suitHandsTrack = { 0, 0, .15f, 1, .58f, 1, .7f, 0 };
    static readonly float[] suitShakeTrack = { .58f, 0, .72f, 1, .82f, .8f, 1, 0 };
    static readonly float[] gloveRaiseTrack = { 0, 0, .16f, 1, .86f, 1, 1, 0 };
    static readonly float[] glovePullTrack = { .16f, 0, .24f, .12f, .5f, 1 };
    static readonly float[] gloveOtherTrack = { .04f, 0, .18f, 1, .52f, 1, .62f, 0 };
    static readonly float[] gloveFistTrack = { .56f, 0, .68f, 1, .74f, .6f, .8f, 1, .95f, 0 };
    static readonly float[] valveTrack = { 0, 0, .12f, 1, .34f, 1, .44f, 0 };
    static readonly float[] inhaleTrack = { .34f, 0, .58f, 1, .68f, 1, .86f, -.35f, 1, 0 };
    static readonly float[] waveTrack = { 0, 0, .2f, 1, .74f, 1, 1, 0 };
    static readonly float[] snatchTrack = { 0, 0, .22f, 1, .45f, 1, 1, 0 };
    static readonly float[] giveTrack = { 0, 0, .24f, 1, .74f, 1, 1, 0 };

    // Angel in Sekunden seit dem Auswerfen: Neigung der Rute, 0 = senkrecht, positiv = nach vorne
    static readonly float[] castTrack =
    {
        0,
        .35f,
        .42f,
        -.75f,
        .6f,
        1.25f,
        .85f,
        .85f,
        1.1f,
        .95f,
    };
    static readonly float[] reelTrack = { 0, .95f, .14f, -.25f, .4f, .1f, .82f, -.1f, 1.3f, .1f };

    /// <summary>Erkennt den Beginn einer Interaktion und lässt die laufende Geste weiterlaufen.</summary>
    void UpdateGesture(float dt, bool jumped)
    {
        gestureClock += dt;
        if (jumped || gestureClock > gestureSeconds[gesture] || Fallen)
            gesture = GestureNone;
        if (!jumped)
        {
            var hands = new Vector3(
                bodyX + Sin(bodyFace) * .6f,
                bodyY,
                bodyZ + Cos(bodyFace) * .6f
            );
            // Seil und Stiefel kommen von selbst, siehe Player/Fernlicht.Stow.cs
            if (coat && !bodyCoat)
                StartGesture(GestureSuit, hands, null);
            else if (rod && !bodyRod)
                StartGesture(GesturePick, new Vector3(dropX, dropY + .2f, dropZ), null);
            else if (GloveWorn != bodyGlove && laser)
            {
                // Beim ersten Mal in Ruhe, danach so schnell wie eingestellt
                gestureSeconds[GestureGlove] = SwappingHands ? cfg.gloveSwapTime : 2.2f;
                gestureSeconds[GestureUnglove] = cfg.gloveSwapTime;
                StartGesture(GloveWorn ? GestureGlove : GestureUnglove, hands, null);
            }
            else if (stinger && !bodyStinger)
                StartGesture(GestureSnatch, new Vector3(beeX, beeY, beeZ), null);
            else if (ending == EndingInvited && bodyEnding == EndingNone)
                StartGesture(GestureGive, HostAt() + Vector3.up * 1.1f, null);
            else if (dialog > 0 && bodyDialog == 0)
                StartGesture(GestureGreet, HostAt() + Vector3.up * HostHead, null);
            else if (hand > bodyHand && catchTime <= bodyCatch && nearestFire >= 0 && grapple <= 0)
            {
                Thing station = fires[nearestFire];
                StartGesture(
                    GestureBreathe,
                    new Vector3(station.x, station.y + 1.15f, station.z),
                    null
                );
            }
        }
        UpdateEarthReach(dt);
        UpdateFishing(dt, jumped);
        bodyHand = hand;
        bodyCatch = catchTime;
        bodyDialog = dialog;
        bodyEnding = ending;
        bodyCoat = coat;
        bodyRod = rod;
        bodyGlove = GloveWorn;
        bodyStinger = stinger;
    }

    /// <summary>Startet nach dem Aufwachen die Geste zur Erde, sobald der erste Gruß vorbei ist.</summary>
    void UpdateEarthReach(float dt)
    {
        if (statsAfterEarth && state == StatePlaying && earthWait < 0 && gesture != GestureEarth && earthCam <= 0)
        {
            statsAfterEarth = false;
            skillStatsOpen = true;
        }
        if (earthWait < 0 || state != StatePlaying)
            return;
        if (EarthPassed) // sie gehört nur zum Aufwachen nach dem Absturz und wird nirgends nachgeholt
        {
            earthWait = -1;
            return;
        }
        earthWait = Max(0, earthWait - dt);
        if (earthWait > 0 || gesture != GestureNone || !grounded)
            return;
        earthWait = -1;
        if (cfg.earthReachTime <= 0)
            return;
        gestureSeconds[GestureEarth] = cfg.earthReachTime;
        StartGesture(GestureEarth, EarthSpot(), null);
    }

    /// <summary>Die Geschichte ist weiter: Auf dem Ritterplaneten und dem Schrottplatz gibt es keinen Blick zur Erde.</summary>
    bool EarthPassed => InRealm || courtScene != 0 || story != StoryNone;

    /// <summary>Der Blick zur Erde steht an, läuft oder die Kamera fährt noch zurück: keine Bewegung.</summary>
    bool EarthHolds => earthWait >= 0 && !EarthPassed || gesture == GestureEarth || earthCam > 0;

    /// <summary>Die Kamera fährt zur Erde, hält dort oder gleitet zurück.</summary>
    bool EarthZooms => cfg.earthCamLock > 0 && (earthCam > 0 || gesture == GestureEarth && !mild);

    /// <summary>Punkt in Richtung der Erde, von der Schulter der Figur aus.</summary>
    Vector3 EarthSpot() => new Vector3(bodyX, bodyY + 1.3f, bodyZ) + EarthWay() * 4;

    /// <summary>Wie weit der Handschuh über die Hand gezogen ist, 0 bis 1.</summary>
    float GlovePulled(float t) =>
        gesture == GestureUnglove ? 1 - Track(glovePullTrack, t) : Track(glovePullTrack, t);

    void StartGesture(int kind, Vector3 spot, string item)
    {
        gesture = kind;
        gestureClock = 0;
        gestureSpot = spot;
        gestureItem = item;
    }

    /// <summary>Beim Laufen und in der Luft bewegt eine Geste nur Arme und Kopf, im Stand den ganzen Körper.</summary>
    void PoseGesture()
    {
        if (gesture == GestureNone)
            return;
        float t = gestureClock / gestureSeconds[gesture],
            still = grounded ? 1 - striding : 0;
        Arm right = arms[1],
            left = arms[0];
        // Schulter und Kopf zum Gegenstand drehen
        float turn = Mathf.Clamp(
            Delta(Atan2(gestureSpot.x - bodyX, gestureSpot.z - bodyZ) - bodyFace),
            -.6f,
            .6f
        );
        switch (gesture)
        {
            case GesturePick:
            {
                float bend = Track(pickBendTrack, t) * still,
                    reach = Track(pickReachTrack, t),
                    stow = Track(pickStowTrack, t);
                hipHeight.goal -= .3f * bend;
                hipFront.goal -= .06f * bend;
                torsoLean.goal += .72f * bend;
                torsoTwist.goal += turn * bend;
                torsoRoll.goal -= .1f * bend;
                ReachFor(1, gestureSpot, reach);
                // Einstecken: Hand führt den Gegenstand am Bauch vorbei an die linke Hüfte
                ReachLocal(1, new Vector3(-.12f, .06f, .24f), stow);
                torsoTwist.goal -= .25f * stow;
                left.swing.Aim(-.5f, bend * .7f);
                left.elbow.Aim(-1.1f, bend * .7f);
                left.spread.Aim(.2f, bend * .7f);
                break;
            }
            case GestureSuit:
            {
                float hands = Track(suitHandsTrack, t),
                    zip = Track(suitZipTrack, t),
                    shake = Track(suitShakeTrack, t);
                ReachLocal(
                    1,
                    new Vector3(.03f, Lerp(-.06f, .5f, zip), Lerp(.27f, .25f, zip)),
                    hands
                );
                ReachLocal(-1, new Vector3(-.05f, Lerp(-.06f, .1f, zip), .27f), hands);
                torsoLean.goal += hands * Lerp(.22f, -.06f, zip) - .1f * shake;
                headNod.goal += hands * Lerp(.38f, -.2f, zip);
                hipHeight.goal -= .05f * hands * (1 - zip) * still;
                // Schultern lockern: Arme ausschütteln und ein kleiner Wippschritt
                torsoTwist.goal += .22f * shake * Sin(gestureClock * 15);
                hipHeight.goal -= .03f * shake * Sat(Sin(gestureClock * 15)) * still;
                foreach (Arm arm in arms)
                {
                    arm.swing.Aim(-.2f, shake);
                    arm.elbow.Aim(-.55f + .22f * Sin(gestureClock * 15), shake);
                    arm.spread.Aim(.62f, shake);
                }
                break;
            }
            case GestureGlove:
            case GestureUnglove:
            {
                float raise = Track(gloveRaiseTrack, t),
                    pull = GlovePulled(t),
                    other = Track(gloveOtherTrack, t),
                    fist = Track(gloveFistTrack, t);
                var palm = new Vector3(.13f, Lerp(.27f, .36f, fist), Lerp(.42f, .37f, fist));
                ReachLocal(1, palm, raise);
                // Die linke Hand zieht den Handschuh von den Fingern zum Unterarm
                ReachLocal(
                    -1,
                    palm + new Vector3(-.07f, Lerp(.08f, -.03f, pull), Lerp(.12f, -.1f, pull)),
                    other
                );
                torsoLean.goal += .1f * raise - .1f * fist;
                torsoTwist.goal += -.12f * raise + .1f * pull;
                headNod.goal += .1f * raise;
                left.swing.Aim(-.2f, fist * .6f);
                break;
            }
            case GestureBreathe:
            {
                float valve = Track(valveTrack, t),
                    inhale = Track(inhaleTrack, t);
                Vector3 toward = gestureSpot;
                toward.x += .08f * Sin(gestureClock * 9);
                toward.y += .06f * Cos(gestureClock * 9);
                ReachFor(1, toward, valve);
                torsoLean.goal += .16f * valve - .15f * inhale;
                torsoTwist.goal += turn * valve;
                headNod.goal -= .3f * inhale;
                hipHeight.goal += .012f * inhale;
                foreach (Arm arm in arms)
                {
                    float open = Max(0, inhale);
                    arm.swing.Aim(.3f, open);
                    arm.elbow.Aim(-.55f, open);
                    arm.spread.Aim(.42f, open);
                }
                break;
            }
            case GestureGreet:
            {
                float wave = Track(waveTrack, t);
                right.swing.Aim(-2.35f, wave);
                right.elbow.Aim(-.75f, wave);
                right.spread.Aim(.42f + .3f * Sin(gestureClock * 13), wave);
                torsoRoll.goal += .07f * wave;
                headTilt.goal -= .1f * wave;
                break;
            }
            case GestureSnatch:
            {
                float snatch = Track(snatchTrack, t),
                    clap = Curve(Sat((t - .12f) * 7));
                Vector3 local = torsoMatrix.inverse.MultiplyPoint3x4(gestureSpot);
                float gap = Lerp(.3f, .07f, clap);
                ReachLocal(1, local + new Vector3(gap, 0, 0), snatch);
                ReachLocal(-1, local - new Vector3(gap, 0, 0), snatch);
                torsoLean.goal += .3f * snatch;
                torsoTwist.goal += turn * snatch;
                hipFront.goal += .12f * snatch * still;
                break;
            }
            case GestureEarth:
            {
                float reach = Track(waveTrack, t);
                // Etwas höher und nach außen als die Blickrichtung, sonst verdeckt der Körper den Arm von hinten
                Vector3 toward = new Vector3(bodyX, bodyY + 1.3f, bodyZ)
                    + SkyWay(EarthBearing + cfg.earthReachSide, cfg.earthHeight + cfg.earthReachLift) * 4;
                ReachFor(1, toward, reach);
                torsoLean.goal -= .12f * reach * still;
                torsoTwist.goal += turn * .5f * reach;
                headNod.goal -= .22f * reach;
                break;
            }
            case GestureGive:
            {
                float give = Track(giveTrack, t);
                ReachLocal(1, new Vector3(.13f, .22f, .52f), give);
                ReachLocal(-1, new Vector3(-.13f, .22f, .52f), give);
                torsoLean.goal += .22f * give;
                hipHeight.goal -= .04f * give * still;
                break;
            }
        }
    }

    /// <summary>Punkt, auf den die Figur bei einer Geste oder beim Angeln schaut.</summary>
    bool GestureLook(out Vector3 target)
    {
        target = gestureSpot;
        float t = gesture == GestureNone ? 1 : gestureClock / gestureSeconds[gesture];
        if (gesture == GestureGlove || gesture == GestureUnglove)
        {
            target = torsoMatrix.MultiplyPoint3x4(new Vector3(.13f, .3f, .6f));
            return t < .85f;
        }
        if (gesture == GestureEarth)
        {
            target = EarthSpot();
            return t < .9f;
        }
        if (gesture == GestureSuit)
            return false;
        if (gesture != GestureNone)
            return t < .5f;
        if (rodHold < .4f || !Flinging && !rodCasting)
            return false;
        target =
            Flinging ? BoulderRest() + Vector3.up * Min(boulderHeight, 60)
            : reelClock < .82f ? FlyingFish()
            : floatSpot;
        return true;
    }

    /// <summary>
    /// Haltung beim Angeln: Eine Hand trägt die ausgerüstete Rute, beim Auswerfen und Einholen helfen beide. Den Ablauf
    /// führt Fernlicht.Fishing.cs, hier entsteht nur die Darstellung.
    /// </summary>
    void UpdateFishing(float dt, bool jumped)
    {
        reelClock += dt;
        if (Flinging)
        {
            rodHold = Mathf.MoveTowards(rodHold, 1, dt / .3f);
            rodBusy = Mathf.MoveTowards(rodBusy, 1, dt / .3f);
            rodCasting = false;
            return;
        }
        if (!jumped && catchTime > bodyCatch)
        {
            reelClock = 0;
            rodCasting = true;
            floatSpot = new Vector3(fx, fy, fz);
        }
        bool reeling = reelClock < 1.3f && state == StatePlaying && grapple <= 0,
            ready =
                RodWorn
                && grapple <= 0
                && !rideActive
                && !Visiting
                && !Carried
                && !Swimming
                && gesture != GestureGlove
                && gesture != GestureUnglove;
        if (jumped)
        {
            rodHold = ready ? 1 : 0;
            rodBusy = 0;
            reelClock = 9;
            rodCasting = false;
            return;
        }
        rodHold = Mathf.MoveTowards(
            rodHold,
            ready || reeling ? 1 : 0,
            dt / (reeling ? .12f : .38f)
        );
        rodBusy = Mathf.MoveTowards(rodBusy, Casting || reeling ? 1 : 0, dt / .2f);
        if (Casting)
        {
            rodCasting = true;
            rodClock = castRun;
            floatSpot = castAt;
        }
        else if (!reeling || reelClock > .82f)
            rodCasting = false;
    }

    /// <summary>Neigung der Rute im Moment, 0 = senkrecht.</summary>
    float RodPitch()
    {
        if (Flinging)
            return Track(flingTrack, flingClock);
        if (reelClock < 1.3f)
            return Track(reelTrack, reelClock);
        return rodCasting
            ? Track(castTrack, rodClock) + .03f * Sin(clock * 1.7f) * Sat(rodClock - 1)
            : castTrack[1];
    }

    /// <summary>Lage der Rute im Koordinatensystem des Oberkörpers, zwischen Rücken und Händen überblendet.</summary>
    void RodPlace(out Vector3 place, out Quaternion turn)
    {
        float hold = Curve(rodHold),
            pitchNow = RodPitch() - torsoLean.at;
        Quaternion inHand = Rotation(.06f, pitchNow, -.04f);
        float back = Sat(-pitchNow * 1.2f);
        // Griff bei y = -.62 im Modell
        Vector3 grip = new Vector3(.12f, Lerp(.16f, .42f, back), Lerp(.36f, .2f, back)),
            carried = grip - inHand * new Vector3(0, -.62f, 0);
        place = Vector3.Lerp(new Vector3(.25f, .42f, -.33f), carried, hold);
        place += new Vector3(.22f, .1f, 0) * Sin(hold * 3.1415927f); // außen um die Schulter herum
        turn = Quaternion.Slerp(Rotation(0, .13f, -.12f), inHand, hold);
    }

    void PoseFishing()
    {
        if (rodHold <= 0)
            return;
        float hold = Curve(rodHold),
            reel = reelClock < 1.3f ? Sat((1.3f - reelClock) * 3) : 0,
            lean = RodPitch();
        torsoLean.Aim(.04f + .1f * lean - .12f * reel, hold * rodBusy);
        torsoTwist.Aim(-.12f + .1f * lean, hold * .7f * rodBusy);
        hipFront.goal -= .05f * reel;
        hipHeight.goal -= (.035f * hold + .03f * reel) * rodBusy;
        RodPlace(out Vector3 place, out Quaternion turn);
        ReachLocal(1, place + turn * new Vector3(0, -.6f, 0), Sat(rodHold * 3));
        // Die linke Hand kurbelt beim Einholen an der Rolle
        float crank = reel * clock * 22;
        var wheel = new Vector3(
            -.02f + .035f * Sin(crank),
            -.45f + .035f * Cos(crank) * reel,
            .02f
        );
        ReachLocal(-1, place + turn * wheel, Sat(rodHold * 2.5f - 1.5f) * rodBusy);
    }

    /// <summary>Fisch auf dem Weg vom Wasser zur Figur, gleiche Bahn wie in Fauna.</summary>
    Vector3 FlyingFish()
    {
        float progress = 1 - catchTime / .82f;
        return new Vector3(
            Lerp(fx, x, progress),
            Lerp(fy, y + 1, progress) + 1.4f * Sin(progress * 3.14159f),
            Lerp(fz, z, progress)
        );
    }

    /// <summary>Zeichnet die Angel auf dem Rücken oder in den Händen. Bezugspunkt ist der Oberkörper.</summary>
    void DrawRod()
    {
        if (AfterCrash)
            return; // Bei der Bruchlandung verloren, im Kopfstand steckte sie sonst im Boden
        RodPlace(out Vector3 place, out Quaternion turn);
        if (Flinging)
        {
            DrawBentRod(place, turn);
            return;
        }
        Vector3 angles = turn.eulerAngles * Mathf.Deg2Rad;
        Put("fishingRod", place.x, place.y, place.z, angles.y, angles.x, angles.z, 1, 1, 1, true);
        rodTip = parent.MultiplyPoint3x4(place + turn * new Vector3(.02f, 1.01f, 0));
    }

    /// <summary>Schnur und Schwimmer, solange ausgeworfen ist.</summary>
    void DrawFishingLine()
    {
        if (rod && Flinging)
        {
            DrawFlingLine();
            return;
        }
        if (!rod || !rodCasting || rodHold < .9f)
            return;
        Vector3 end = floatSpot;
        float sag = .3f;
        if (reelClock < .82f)
        {
            end = FlyingFish();
            sag = 0;
        }
        else
        {
            // Die Schnur verlässt die Rutenspitze, wenn die Rute nach vorne schwingt
            float fly = Sat((rodClock - .5f) / .55f);
            if (fly <= 0)
                return;
            end =
                Vector3.Lerp(rodTip, floatSpot, fly) + Vector3.up * (1.1f * Sin(fly * 3.1415927f));
            if (fly >= 1)
                end.y += .02f * Sin(clock * 2.6f) - .05f * Sat(Sin(clock * .9f) * 6 - 5);
            Put("ember", end.x, end.y, end.z, clock * .3f, 0, 0, .05f, .05f, .05f, false);
        }
        Vector3 last = rodTip;
        for (int i = 1; i <= 6; i++)
        {
            float t = i / 6f;
            Vector3 next = Vector3.Lerp(rodTip, end, t) - Vector3.up * (sag * 4 * t * (1 - t));
            Beam(last.x, last.y, last.z, next.x, next.y, next.z, .006f);
            last = next;
        }
    }

    /// <summary>Gegenstand in der Hand während einer Geste. Bezugspunkt ist der Oberkörper.</summary>
    void DrawHeldItem(Vector3 rightHand, Vector3 leftHand)
    {
        float t = gesture == GestureNone ? 1 : gestureClock / gestureSeconds[gesture];
        if (gesture == GesturePick && gestureItem != null && t > .38f && t < .84f)
            Put(
                gestureItem,
                rightHand.x,
                rightHand.y - .05f,
                rightHand.z + .04f,
                0,
                1.2f,
                .3f,
                .3f,
                .3f,
                .3f,
                true
            );
        if (gesture == GestureGive && t < .8f)
        {
            Vector3 middle = (rightHand + leftHand) * .5f;
            Put(
                "fish",
                middle.x,
                middle.y + .1f,
                middle.z + .04f,
                1.57f,
                0,
                0,
                .5f,
                .5f,
                .5f,
                true
            );
        }
    }
}
