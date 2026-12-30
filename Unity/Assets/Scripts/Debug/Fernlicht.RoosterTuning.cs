using System.Collections.Generic;

// Regler zum Hahn am Morgen, siehe World/Fernlicht.DayNight.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float roosterVolume = .8f; // 0 = aus
        public float roosterLight = .12f; // Helligkeit beim Schrei: klein = erstes Dämmern, 0,9 = heller Morgen
        public float roosterDelay = 0; // s nach diesem Moment
        public float roosterTimes = 2; // Schreie je Morgen
        public float roosterGap = 5; // Abstand dazwischen (s)
    }

    IEnumerable<Tool> RoosterTools()
    {
        const string page = "Rooster";
        yield return Cfg(page, nameof(Tuning.roosterVolume), "Rooster volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.roosterLight), "Crows at this brightness", "", .02f, .95f);
        yield return Cfg(page, nameof(Tuning.roosterDelay), "Extra delay", "s", 0, 60);
        yield return Cfg(page, nameof(Tuning.roosterTimes), "Crows per morning", "", 0, 8, whole: true);
        yield return Cfg(page, nameof(Tuning.roosterGap), "Pause between crows", "s", 2.5f, 30);
    }

    void DrawRoosterTools()
    {
        ToolNote($"Brightness now {daylight:0.00}. The rooster is heard in every biome.");
        DrawGrid(
            ("Crow now", false, CrowRooster),
            ("Jump to night's end", false, () =>
            {
                dayMode = 0;
                dayPhase = .63f;
                daylight = 0;
                roosterReady = true;
            })
        );
    }
}
