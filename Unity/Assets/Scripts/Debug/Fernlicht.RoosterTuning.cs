using System.Collections.Generic;
using UnityEngine;

// Regler zum Hahn am Morgen, siehe World/Fernlicht.DayNight.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float roosterVolume = .8f; // 0 = aus
        public float roosterPitch = 1;
        public float roosterOffset = 0; // Spielminuten nach dem Sonnenaufgang, negativ = davor
        public float sunriseHour = 5.54f;
        public float sunsetHour = 18.46f;
    }

    IEnumerable<Tool> RoosterTools()
    {
        const string page = "Rooster";
        yield return Cfg(page, nameof(Tuning.roosterVolume), "Rooster volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.roosterPitch), "Rooster pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.roosterOffset), "Offset to sunrise (game time)", "min", -180, 180);
        yield return Cfg(PageDay, nameof(Tuning.sunriseHour), "Sunrise at", "h", 1, 11);
        yield return Cfg(PageDay, nameof(Tuning.sunsetHour), "Sunset at", "h", 13, 23);
    }

    void DrawRoosterTools()
    {
        ToolNote($"Clock {GameTime(dayPhase)}, brightness {daylight:0.00}. One crow per sunrise, in every biome.");
        DrawGrid(
            ("Crow now", false, CrowRooster),
            ("Jump to just before sunrise", false, () =>
            {
                dayMode = 0;
                dayPhase = Mathf.Repeat((SunriseHour + cfg.roosterOffset / 60f - .15f - 12) / 24, 1);
                daylight = DaylightAt(dayPhase);
                roosterSince = -1;
            })
        );
    }
}
