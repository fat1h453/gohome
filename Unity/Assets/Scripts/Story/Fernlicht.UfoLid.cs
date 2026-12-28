using UnityEngine;

// Klappe über der runden Öffnung der UFO-Kuppel. Sie bleibt zu, bis die Figur den UFO-Schlüssel hat und nah genug ist,
// dann schwingen beide Glashälften zur Seite. Regler: Debug-Seite "Gorilla Planet".
public sealed partial class Fernlicht
{
    const float LidRing = 1.17f, // Radius der Öffnung
        LidHigh = 1.95f; // Höhe über der Mitte des UFOs

    float lidOpen; // 0 = zu, 1 = offen

    /// <summary>Die Figur darf hinein: Schlüssel vorhanden, UFO frei und nah genug.</summary>
    bool LidInvites
    {
        get
        {
            if (story == StoryHurl)
                return storyTime < HurlLands + .15f; // sobald die Figur sitzt, schließen Dach und Sitz
            if (story == StoryBoard || story == StoryAlight)
                return true;
            if (!ufoKey || state != StatePlaying)
                return false;
            bool waits = InRealm
                ? story == StoryFree || story == StoryNone && ufoParked
                : ufoHome && story == StoryNone;
            return waits && D(BoardSpot.x, BoardSpot.z) < cfg.lidNear;
        }
    }

    void TickLid(float dt)
    {
        bool open = LidInvites;
        if (open && lidOpen <= 0 || !open && lidOpen >= 1)
        {
            Vector3 at = AboardUfo ? new Vector3(x, y, z) : BoardSpot;
            SoundAt("domeSlide", .7f, at.x, at.y + 2, at.z);
        }
        lidOpen = Mathf.MoveTowards(lidOpen, open ? 1 : 0, dt / Max(.1f, cfg.lidTime));
    }

    /// <summary>
    /// Der Pilotensitz hängt kopfüber unter der Klappe, die Beine zeigen zum Glasdach. Öffnet sich das Dach, gleitet je
    /// eine Hälfte zur Seite. Solange die Figur an Bord ist, bleibt ihr dazwischen Platz.
    /// </summary>
    void DrawUfoSeat(Matrix4x4 hull)
    {
        bool aboard = story == StoryRide || story == StoryUfoFall && !fallEnds
            || story == StoryHurl && storyTime > HurlLands;
        float apart = Max(Smooth01(lidOpen * 1.25f), aboard ? cfg.seatAboard : 0),
            sway = aboard ? 4 * Sin(clock * 5) : 1.2f * Sin(clock * 1.1f);
        for (int s = -1; s <= 1; s += 2)
        {
            parent =
                hull
                * Matrix4x4.TRS(
                    new Vector3(s * cfg.seatApart * apart, LidHigh - .4f * apart, 0),
                    Quaternion.Euler(sway, s > 0 ? 0 : 180, 0)
                        * Quaternion.Euler(0, 0, cfg.seatTilt * apart),
                    new Vector3(cfg.seatSize, cfg.seatSize, s * cfg.seatSize)
                );
            Put("ufoSeatHalf", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }

    void DrawLid(Matrix4x4 hull)
    {
        DrawUfoSeat(hull);
        Mesh glass = GlassMesh("ufoLidGlass", .42f, .3f);
        float swing = Curve(lidOpen);
        for (int s = -1; s <= 1; s += 2)
        {
            parent =
                hull
                * Matrix4x4.Rotate(Quaternion.Euler(0, s > 0 ? 0 : 180, 0))
                * Matrix4x4.TRS(
                    new Vector3(LidRing, LidHigh, 0),
                    Quaternion.Euler(0, 0, -118 * swing),
                    Vector3.one
                );
            Put("ufoLidFrame", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            if (glass != null)
                DrawHolo(HoloGlow, glass, parent, .8f, new Color(.5f, .9f, 1));
        }
        if (swing > 0)
            DrawGlow(
                hull.MultiplyPoint3x4(new Vector3(0, LidHigh + .1f, 0)),
                2.6f * swing,
                (.5f + .2f * Sin(clock * 5)) * swing,
                new Color(.6f, 1, .85f)
            );
    }
}
