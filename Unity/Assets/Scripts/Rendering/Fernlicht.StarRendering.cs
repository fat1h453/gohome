using UnityEngine;

// Zeichnet den Respawnkanister, das kleine R: getragen, fallen gelassen, platziert, beim Helfen und beim Abflug.
public sealed partial class Fernlicht
{
    // Ansatzpunkte der Modelle bei 1 m Größe, passend zu Blender
    static readonly Vector3 StarShoulderR = new Vector3(.30f, -.02f, 0), // am Stamm des R
        StarShoulderL = new Vector3(-.215f, -.02f, 0), // an der Taille zwischen Bogen und Bein
        StarArm = new Vector3(.265f, -.105f, 0); // von der Schulter zur Hand, links gespiegelt
    const float StarMastLow = .585f, // Höhe des unteren Propellers
        StarMastHigh = .685f, // Höhe des oberen Propellers
        StarMastTip = .760f; // Spitze der Stange mit der LED

    /// <summary>Alle Seesterne dieses Bildes.</summary>
    void DrawStars()
    {
        if (starDropped)
        {
            float bob = .08f * Sin(clock * 3);
            float grow = cfg.starCarrySize * (1.25f - .25f * Sat(dropTime - 1.4f));
            // Wie jede Beute dreht er sich, schwankt und leuchtet
            DrawStar(
                petAt + Vector3.up * bob,
                petTurn + clock * cfg.lootSpin,
                .12f * Sin(clock * 1.3f),
                .2f * Sin(clock * 1.7f),
                grow * Curve(Sat(dropTime * 3)),
                0,
                0
            );
            Obj("ring", petAt.x, petAt.y + bob, petAt.z, clock, (.2f + .03f * Sin(clock * 5)) * Glow(cfg.glowStar, petAt.x, petAt.z));
        }
        else if (starOwned)
        {
            // Beim Fliegen neigt er sich in Flugrichtung, im Stand schaut er sich um
            float speed = Dist(petSpeed.x, petSpeed.z),
                along = petSpeed.x * Sin(petTurn) + petSpeed.z * Cos(petTurn);
            DrawStar(
                petAt,
                petTurn + .22f * Sin(clock * .8f) * (1 - Sat(speed)),
                Mathf.Clamp(along * .06f, -.3f, .3f),
                .09f * Sin(clock * 2.1f),
                Lerp(cfg.starCarrySize, cfg.starPlacedSize, Curve(petShrink)),
                0,
                0
            );
        }
        if (starPlaced && (state != StateRescue || rescueHere))
            DrawPlacedStar();
        if (state == StateRescue)
            DrawHelper();
        if (starLeave > 0)
            DrawLeavingStar();
    }

    /// <summary>Platziert und wartend.</summary>
    void DrawPlacedStar()
    {
        float grow = Curve(starGrow),
            size = Lerp(cfg.starCarrySize, cfg.starPlacedSize, grow);
        Vector3 at = Vector3.Lerp(starFrom, starAt, grow);
        at.y += Sin(grow * 3.1415927f) * .7f + .06f * Sin(clock * 1.9f);
        DrawStar(at, starTurn, 0, PinwheelRoll(starRoll), size, starWave, 0);
    }

    /// <summary>Beim Drehen als Windrad verweilt das R aufrecht und ist schnell wieder oben, so bleibt es lesbar.</summary>
    static float PinwheelRoll(float roll) => roll - .75f * Sin(roll);

    /// <summary>Haltung des Helfers bei der Rettung. Auch die Hände der Figur richten sich danach (HelperHand).</summary>
    void HelperPose(out Vector3 at, out float tilt, out float size, out float hug)
    {
        at = HelperAt;
        size = HelperSize;
        tilt = 0;
        float t = rescueTime - BreathTo; // Sekunden seit dem Ende der Beatmung
        if (rescueCarry)
        {
            hug = Curve(Sat(t * 1.8f - .3f)) * (1 - Curve(Sat((t - RescueHug + .2f) * 2.2f)));
            tilt =
                rescueTime < RescueCome ? .5f * Sin(Sat(rescueTime / RescueCome) * 3.1415927f)
                : rescueTime < RescueArrival - RescueLower ? -.18f
                : 0;
        }
        else
        {
            // Er streckt der Figur die Hände hin und lehnt sich beim Ziehen mit Flügelschlag zurück
            float reach = Curve(Sat((rescueTime - cfg.starHelpCome + .35f) * 3)),
                rise = RiseShare,
                pull = Rising ? Curve(Sat(rise * 5)) * (1 - Curve(Sat((rise - .85f) * 7))) : 0;
            hug = .95f * reach * (1 - Curve(Sat((rise - .88f) * 9)));
            tilt = .3f * Sin(Sat(rescueTime / cfg.starHelpCome) * 3.1415927f) - .24f * pull;
            at.y += .025f * pull * Sin(clock * 17);
        }
        // Beim Beatmen holt er Luft und bläst sie mit vorgebeugtem Körper aus
        float pulse = BreathPulse;
        if (Breathing && hug < .5f)
        {
            tilt += .16f * pulse - .05f;
            size *= 1.05f - .07f * pulse;
        }
        at.y += .03f * Sin(clock * 2.3f);
    }

    /// <summary>Der Helfer bei der Rettung, am Todesort oder beim Transport.</summary>
    void DrawHelper()
    {
        HelperPose(out Vector3 at, out float tilt, out float size, out float hug);
        DrawStar(at, HelperTurn, tilt, rescueHere ? 0 : starRoll, size, helperWave, hug);
        if (rescueCarry && rescueTime > RescueCome - .3f && rescueTime < RescueArrival)
            DrawGravity(at);
        if (!Breathing)
            return;
        // Der gleiche helle Ring wie an den Atmungskanistern zieht zwischen Helfer und Figur hin
        Vector3 from = HelperMouth(),
            to = PlayerMouth();
        renderingCanister = true;
        for (int i = 0; i < 2; i++)
        {
            float k = Mathf.Repeat((rescueTime - BreathFrom) / BreathCycle + i * .5f, 1);
            Vector3 ring = Vector3.Lerp(from, to, k);
            // Der Ring steht quer zum Luftstrom, beim Transport geht der nach unten
            float level = Dist(to.x - from.x, to.z - from.z);
            Root(
                ring.x,
                ring.y,
                ring.z,
                Atan2(to.x - from.x, to.z - from.z),
                Atan2(level, to.y - from.y),
                0,
                1
            );
            float wide = (.07f + .1f * k) * Sat(Min(k, 1 - k) * 6);
            Put("ring", 0, 0, 0, 0, 0, 0, wide, wide, wide, true);
        }
        renderingCanister = false;
    }

    /// <summary>Hand des Helfers in der Welt, side 1 = seine rechte.</summary>
    Vector3 HelperHand(int side)
    {
        HelperPose(out Vector3 at, out float tilt, out float size, out float hug);
        StarArmTurn(side, helperWave, hug, out float turn, out float lift);
        var hand = new Vector3(StarArm.x * side, StarArm.y, 0);
        Vector3 local = (side == 1 ? StarShoulderR : StarShoulderL) + Rotation(turn, 0, lift) * hand;
        return at + Rotation(HelperTurn, tilt, 0) * (local * size);
    }

    /// <summary>Gravitationseffekt: Ringe laufen von den Füßen der Figur hinauf zum Seestern.</summary>
    void DrawGravity(Vector3 star)
    {
        float strength =
            Curve(Sat((rescueTime - RescueCome + .3f) * 2.5f))
            * Curve(Sat((RescueArrival - rescueTime) * 1.6f));
        float bottom = y - .5f,
            height = star.y - HelperSize * .45f - bottom;
        for (int i = 0; i < 6; i++)
        {
            float k = Mathf.Repeat(clock * .85f + i / 6f, 1);
            float size = Lerp(.95f, .34f, k) * strength * Sat(Min(k, 1 - k) * 7);
            if (size > .02f)
                Obj("ring", x, bottom + height * k, z, clock * 1.3f + i, size);
        }
    }

    /// <summary>Abschied für immer: winkend nach oben und davon.</summary>
    void DrawLeavingStar()
    {
        float t = 1 - starLeave / LeaveSeconds,
            away = t * t;
        float heading = leaveTurn + 3.1415927f;
        var at =
            leaveFrom
            + new Vector3(Sin(heading + 2.4f) * 26, 24, Cos(heading + 2.4f) * 26) * away
            + Vector3.up * (.5f * Sin(t * 9));
        float turn = leaveTurn + 2.4f * Curve(Sat(t * 2 - .6f));
        DrawStar(at, turn, .45f * Sat(t * 2 - .6f), 0, leaveSize, 1 - Sat(t * 2 - .8f), 0);
    }

    /// <summary>Drehung eines Arms. Winken: hoch und hin und her. Umarmen und Zugreifen: beide nach vorne.</summary>
    void StarArmTurn(int side, float wave, float hug, out float turn, out float lift)
    {
        float raise = side == 1 ? wave : 0,
            sway = .08f * Sin(clock * 2.6f + side);
        turn = side * (.12f * sway - 1.15f * hug);
        lift = side * (sway + .38f * hug + raise * (1.1f + .42f * Sin(clock * 10)));
    }

    /// <summary>
    /// Zeichnet einen Seestern. at ist seine Mitte, roll dreht ihn wie ein Windrad, wave hebt den rechten Arm zum
    /// Winken, hug legt beide Arme nach vorne.
    /// </summary>
    void DrawStar(
        Vector3 at,
        float heading,
        float tilt,
        float roll,
        float size,
        float wave,
        float hug
    )
    {
        if (size < .01f || Dist(at.x - cx, at.z - cz) > cfg.seePeople)
            return;
        Root(at.x, at.y, at.z, heading, tilt, roll, size);
        Put("starBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int s = -1; s <= 1; s += 2)
        {
            StarArmTurn(s, wave, hug, out float turn, out float lift);
            Vector3 shoulder = s == 1 ? StarShoulderR : StarShoulderL;
            Put(
                s == 1 ? "starArmR" : "starArmL",
                shoulder.x,
                shoulder.y,
                shoulder.z,
                turn,
                0,
                lift,
                1,
                1,
                1,
                true
            );
        }
        // Die beiden Propeller laufen gegeneinander
        float spin = clock * cfg.starPropeller * 6.2831853f;
        Put("starProp", 0, StarMastLow, 0, spin, 0, 0, 1, 1, 1, true);
        Put("starProp", 0, StarMastHigh, 0, -spin * 1.13f, 0, 0, .8f, .8f, .8f, true);
        // Die LED blitzt kurz auf und glimmt aus, dazwischen sieht man nur ihr dunkles Glas
        float led = cfg.starLedSize,
            blink = cfg.starLed <= 0 ? 0 : 1 - Curve(Sat(Mathf.Repeat(clock * cfg.starLed, 1) * 2.2f - .35f));
        Put("starLedGlass", 0, StarMastTip, 0, 0, 0, 0, led, led, led, true);
        led *= 1.02f + .55f * blink;
        if (blink > .05f)
            Put("starLed", 0, StarMastTip, 0, 0, 0, 0, led, led, led, true);
    }
}
