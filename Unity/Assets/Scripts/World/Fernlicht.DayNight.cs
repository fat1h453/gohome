using UnityEngine;

// Tageszeit und Übergänge zwischen Tag und Nacht.
public sealed partial class Fernlicht
{
    bool nightAnnounced; // Nachtbeginn wurde bereits gemeldet

    /// <summary>Wie weit die Nacht für Tiere fortgeschritten ist: 0 = Tag, 1 = tiefe Nacht.</summary>
    float NightLevel() => Sat((.52f - daylight) / .32f);

    const float SunriseUsual = 5.54f; // Uhrzeit, zu der die Grundkurve halb hell ist
    const float SunsetUsual = 18.46f;

    float SunriseHour => Mathf.Clamp(cfg.sunriseHour, 1, 11);
    float SunsetHour => Mathf.Clamp(cfg.sunsetHour, 13, 23);

    /// <summary>
    /// Verzerrt die Uhr so, dass die eingestellten Zeiten auf die der Grundkurve fallen. Stückweise linear und damit
    /// ohne Sprung. Ergebnis wieder als Tageszeit (0 = Mittag, 0.5 = Mitternacht).
    /// </summary>
    float SunPhase(float phase)
    {
        float rise = SunriseHour,
            set = SunsetHour,
            hour = Mathf.Repeat(phase * 24 + 12, 24);
        float usual =
            hour >= rise && hour < set
                ? SunriseUsual + (hour - rise) / (set - rise) * (SunsetUsual - SunriseUsual)
                : SunsetUsual + Mathf.Repeat(hour - set, 24) / (24 - set + rise) * (24 - SunsetUsual + SunriseUsual);
        return Mathf.Repeat((usual - 12) / 24, 1);
    }

    /// <summary>
    /// Helligkeit zu einer Tageszeit (0 = Mittag, 0.5 = Mitternacht). Mit den üblichen Zeiten sind etwa 37 % des Tages
    /// hell, 29 % dunkel, der Rest ist Dämmerung.
    /// </summary>
    float DaylightAt(float phase) => Curve(Sat(Cos(SunPhase(phase) * 6.2831853f) + .62f));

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

    float roosterSince = -1; // Stunden seit dem letzten Hahnentermin, -1 = noch nicht gemessen
    AudioSource roosterOut; // eigene Quelle wegen der Tonhöhe

    /// <summary>
    /// Genau ein Schrei je Sonnenaufgang, in jedem Biom gleich gut zu hören. Maßgeblich ist die Uhr: eingestellter
    /// Sonnenaufgang plus Versatz. Bei fest eingestellter Tageszeit gibt es keinen Sonnenaufgang.
    /// Regler: Debug-Seite Rooster.
    /// </summary>
    void TickRooster(float dt)
    {
        float hour = Mathf.Repeat(dayPhase * 24 + 12, 24),
            since = Mathf.Repeat(hour - SunriseHour - cfg.roosterOffset / 60f, 24);
        if (dayMode != 0 || state != StatePlaying)
        {
            roosterSince = -1;
            return;
        }
        // Von knapp 24 auf knapp 0: der Termin wurde gerade überschritten. Ein gezogener Regler zählt nicht
        if (roosterSince > 23 && since < 1)
            CrowRooster();
        roosterSince = since;
    }

    void CrowRooster()
    {
        if (cfg.roosterVolume <= 0 || !clips.TryGetValue("roosterCrow", out AudioClip clip))
            return;
        if (!roosterOut)
        {
            roosterOut = gameObject.AddComponent<AudioSource>();
            roosterOut.playOnAwake = false;
        }
        roosterOut.pitch = Mathf.Clamp(cfg.roosterPitch, .5f, 2);
        roosterOut.PlayOneShot(clip, cfg.roosterVolume * .63f * nature);
    }
}
