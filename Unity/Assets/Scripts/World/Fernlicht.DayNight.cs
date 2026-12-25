using UnityEngine;

// Tageszeit und Übergänge zwischen Tag und Nacht.
public sealed partial class Fernlicht
{
    bool nightAnnounced; // Nachtbeginn wurde bereits gemeldet

    /// <summary>Wie weit die Nacht für Tiere fortgeschritten ist: 0 = Tag, 1 = tiefe Nacht.</summary>
    float NightLevel() => Sat((.52f - daylight) / .32f);

    /// <summary>
    /// Helligkeit zu einer Tageszeit (0 = Mittag, 0.5 = Mitternacht).
    /// Etwa 37 % des Tages sind hell, 29 % dunkel, der Rest ist Dämmerung.
    /// </summary>
    float DaylightAt(float phase) => Curve(Sat(Cos(phase * 6.2831853f) + .62f));

    /// <summary>Lässt die Zeit laufen: automatisch oder zur fest eingestellten Tageszeit.</summary>
    void PassTime(float dt)
    {
        if (dayMode == 0)
        {
            dayPhase = Mathf.Repeat(dayPhase + dt / Mathf.Max(60, dayCycleSeconds), 1);
            daylight = Mathf.MoveTowards(daylight, DaylightAt(dayPhase), dt / 4f);
        }
        else
            daylight = Mathf.MoveTowards(daylight, dayMode == 1 ? 1 : 0, dt / 8f);
        if (state != StatePlaying)
            return;
        float night = NightLevel();
        if (!nightAnnounced && night > .25f)
        {
            nightAnnounced = true;
            Sound("nightfall", .5f);
            if (feedbackTimer <= 0)
                Feedback("It's getting dark. The animals are waking up.", 3.2f, true);
        }
        else if (nightAnnounced && night < .05f)
        {
            nightAnnounced = false;
            Sound("daybreak", .5f);
            if (feedbackTimer <= 0)
                Feedback("The sun is back. That feels better.", 2.8f, true);
        }
    }
}
