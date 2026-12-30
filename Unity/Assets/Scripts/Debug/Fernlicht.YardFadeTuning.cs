using System.Collections.Generic;

// Einblenden des Schrottplatz-Ambientes ab der Landung, siehe World/Fernlicht.YardWeather.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float yardFadeIn = 2; // s
    }

    IEnumerable<Tool> YardFadeTools()
    {
        yield return Cfg("Yard Play", nameof(Tuning.yardFadeIn), "Yard ambience fade in from touchdown", "s", .1f, 10);
    }
}
