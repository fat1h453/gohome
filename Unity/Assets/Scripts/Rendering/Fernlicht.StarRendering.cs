using UnityEngine;

// Zeichnet den Respawnkanister: getragen, fallen gelassen, platziert, bei der Rettung und beim Abflug.
public sealed partial class Fernlicht
{
    // Ansatzpunkte der Modelle bei 1 m Größe, passend zu Blender
    static readonly Vector3 StarShoulder = new Vector3(.17f, .05f, 0); // rechts, links gespiegelt
    const float StarMastLow = .585f, // Höhe des unteren Propellers
        StarMastHigh = .685f; // Höhe des oberen Propellers

    /// <summary>Alle Seesterne dieses Bildes.</summary>
    void DrawStars()
    {
        if (starDropped)
        {
            float bob = .08f * Sin(clock * 3);
            float grow = cfg.starCarrySize * (1.25f - .25f * Sat(dropTime - 1.4f));
            DrawStar(
                petAt + Vector3.up * bob,
                petTurn,
                0,
                0,
                grow * Curve(Sat(dropTime * 3)),
                0,
                0
            );
            Obj("ring", petAt.x, petAt.y + bob, petAt.z, clock, .2f + .03f * Sin(clock * 5));
        }
        else if (starOwned)
        {
            // Beim Fliegen neigt er sich nach vorne, im Stand schaut er sich um
            float speed = Dist(petSpeed.x, petSpeed.z);
            DrawStar(
                petAt,
                petTurn + .35f * Sin(clock * .8f) * (1 - Sat(speed)),
                Min(.5f, speed * .09f),
                .09f * Sin(clock * 2.1f),
                cfg.starCarrySize,
                0,
                0
            );
        }
        if (starPlaced)
            DrawPlacedStar();
        if (starLeave > 0)
            DrawLeavingStar();
    }

    /// <summary>Platziert oder unterwegs bei der Rettung.</summary>
    void DrawPlacedStar()
    {
        bool rescuing = state == StateRescue;
        float grow = Curve(starGrow),
            size = Lerp(cfg.starCarrySize, cfg.starPlacedSize, grow);
        Vector3 at = starAt;
        if (!rescuing)
        {
            at = Vector3.Lerp(starFrom, starAt, grow);
            at.y += Sin(grow * 3.1415927f) * .7f + .06f * Sin(clock * 1.9f);
        }
        float hug = 0,
            tilt = 0;
        if (rescuing)
        {
            float t = rescueTime - RescueArrival;
            hug = Curve(Sat(t * 1.6f - .3f)) * (1 - Curve(Sat((t - RescueHug + .2f) * 2.2f)));
            tilt =
                rescueTime < RescueCome ? .5f * Sin(Sat(rescueTime / RescueCome) * 3.1415927f)
                : t < -RescueLower ? .22f
                : 0;
        }
        DrawStar(at, starTurn, tilt, starRoll, size, starWave, hug);
        if (rescuing && rescueTime > RescueCome - .3f && rescueTime < RescueArrival)
            DrawGravity(at);
    }

    /// <summary>Gravitationseffekt: Ringe laufen von den Füßen der Figur hinauf zum Seestern.</summary>
    void DrawGravity(Vector3 star)
    {
        float strength =
            Curve(Sat((rescueTime - RescueCome + .3f) * 2.5f))
            * Curve(Sat((RescueArrival - rescueTime) * 1.6f));
        float bottom = y - .5f,
            height = star.y - cfg.starPlacedSize * .45f - bottom;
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
        float heading = starTurn + 3.1415927f;
        var at =
            starFrom
            + new Vector3(Sin(heading + 2.4f) * 26, 24, Cos(heading + 2.4f) * 26) * away
            + Vector3.up * (.5f * Sin(t * 9));
        float turn = starTurn + 2.4f * Curve(Sat(t * 2 - .6f));
        DrawStar(at, turn, .45f * Sat(t * 2 - .6f), 0, cfg.starPlacedSize, 1 - Sat(t * 2 - .8f), 0);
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
            float raise = s == 1 ? wave : 0,
                sway = .08f * Sin(clock * 2.6f + s);
            // Winken: Arm hoch und hin und her. Umarmen: beide Arme nach vorne um die Figur
            float turn = s * (.12f * sway - 1.15f * hug),
                lift = s * (sway + raise * (.75f + .42f * Sin(clock * 10)));
            Put(
                s == 1 ? "starArmR" : "starArmL",
                StarShoulder.x * s,
                StarShoulder.y,
                StarShoulder.z,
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
    }
}
