using System.Collections.Generic;

// Verbrennung auf der Lavabahn ohne Schild, siehe World/Fernlicht.LavaCourse.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float lavaDamage = 8; // Lebenspunkte je Sekunde
        public float lavaDelay = .35f; // s bis zum ersten Brand
        public float lavaBurnVolume = .6f;
    }

    IEnumerable<Tool> LavaTools()
    {
        const string page = "Lava Slide";
        yield return Cfg(page, nameof(Tuning.lavaDamage), "Burn damage per second without shield", "", 0, 60);
        yield return Cfg(page, nameof(Tuning.lavaDelay), "Delay before burning", "s", 0, 5);
        yield return Cfg(page, nameof(Tuning.lavaBurnVolume), "Burn sound volume", "x", 0, 2);
    }
}
