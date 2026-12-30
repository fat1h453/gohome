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
        TickRooster(dt);
        if (state != StatePlaying)
            return;
        float night = NightLevel();
        if (!nightAnnounced && night > .25f)
        {
            nightAnnounced = true;
            if (feedbackTimer <= 0)
                Feedback(Txt("feedback.dusk"), 3.2f, true);
        }
        else if (nightAnnounced && night < .05f)
        {
            nightAnnounced = false;
            if (feedbackTimer <= 0)
                Feedback(Txt("feedback.dawn"), 2.8f, true);
        }
    }

    // ---------------------------------------------------------------- Hahn am Morgen

    bool roosterReady; // es war dunkel genug, der nächste Morgen darf krähen
    int roosterCalls; // noch offene Schreie dieses Morgens
    float roosterWait; // Sekunden bis zum nächsten Schrei

    /// <summary>
    /// Beim Anbruch des Morgens kräht ein Hahn, überall in der Heimwelt gleich gut zu hören. Maßgeblich ist die
    /// steigende Helligkeit, deshalb klappt es auch bei eingestellter Tageszeit und anderer Tageslänge. Wer am Tag lädt,
    /// hört ihn erst am nächsten Morgen. Regler: Debug-Seite Rooster.
    /// </summary>
    void TickRooster(float dt)
    {
        float dawn = Mathf.Clamp(cfg.roosterLight, .02f, .98f);
        if (InRealm || state != StatePlaying)
        {
            roosterCalls = 0;
            return;
        }
        if (daylight < dawn * .5f)
            roosterReady = true;
        else if (roosterReady && daylight >= dawn)
        {
            roosterReady = false;
            roosterCalls = Whole(cfg.roosterTimes);
            roosterWait = cfg.roosterDelay;
        }
        if (roosterCalls <= 0)
            return;
        roosterWait -= dt;
        if (roosterWait > 0)
            return;
        roosterCalls--;
        roosterWait = cfg.roosterGap;
        CrowRooster();
    }

    void CrowRooster()
    {
        if (cfg.roosterVolume > 0)
            Sound("roosterCrow", cfg.roosterVolume);
    }
}
