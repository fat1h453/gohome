using System.Collections.Generic;

// Regler für die Tiere, die im freundlichen Dschungel auf der Figur landen (Creatures/Fernlicht.Landing.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float landOn = 1; // 0 = aus
        public float landWait = 6; // Sekunden Stillstand bis zur ersten Landung
        public float landStagger = .7f; // Abstand zwischen zwei Papageien
        public float landTime = 1.6f; // Anflug
        public float landLeave = .9f; // Abflug
        public float landRise = .5f; // Bogen nach oben
        public float landParrots = 7;
        public float landNightBirds = 1; // Papageien landen auch nachts
        public float landSize = .55f; // Größe sitzender Papageien
        public float landLift = -.006f; // zusätzlicher Abstand zum berechneten Sitzplatz (m), die Füße drücken sich etwas ein
        public float landShoulderOut = 0; // Schulterplätze weiter außen suchen
        public float landArmPlace = .72f; // Platz auf dem Unterarm, 0 = Ellbogen, 1 = Hand
        public float landFlyGap = .012f; // Abstand der Glühwürmchen zur Kleidung
        public float landVolume = .35f;
        public float landFlies = 16;
        public float landFlyStagger = .15f;
        public float landFlySize = 1f;
        public float landFlyBlink = .45f;
        public float landFlyFrom = 1.8f; // Entfernung, aus der sie anschwirren
    }

    IEnumerable<Tool> LandTools()
    {
        Tool Set(string key, string title, string unit, float low, float high, bool whole = false) =>
            Cfg(PageJungle, key, "Landing: " + title, unit, low, high, whole: whole);
        yield return Set(nameof(Tuning.landOn), "animals land on you", "", 0, 1, true);
        yield return Set(nameof(Tuning.landWait), "stand still for", "s", .5f, 60);
        yield return Set(nameof(Tuning.landStagger), "pause between parrots", "s", 0, 5);
        yield return Set(nameof(Tuning.landTime), "flight to you", "s", .2f, 5);
        yield return Set(nameof(Tuning.landLeave), "flight away", "s", .2f, 5);
        yield return Set(nameof(Tuning.landRise), "arc height", "m", 0, 2);
        yield return Set(nameof(Tuning.landParrots), "parrots", "", 0, 7, true);
        yield return Set(nameof(Tuning.landNightBirds), "parrots also at night", "", 0, 1, true);
        yield return Set(nameof(Tuning.landSize), "parrot size", "x", .2f, 1.5f);
        yield return Set(nameof(Tuning.landLift), "parrot seat height", "m", -.1f, .3f);
        yield return Set(nameof(Tuning.landArmPlace), "seat along the forearm", "", 0, 1);
        yield return Set(nameof(Tuning.landFlyGap), "fireflies off the clothes", "m", 0, .1f);
        yield return Set(nameof(Tuning.landShoulderOut), "shoulder seats outward", "m", -.1f, .3f);
        yield return Set(nameof(Tuning.landVolume), "parrot volume", "x", 0, 2);
        yield return Set(nameof(Tuning.landFlies), "fireflies at night", "", 0, LandFlyMax, true);
        yield return Set(nameof(Tuning.landFlyStagger), "pause between fireflies", "s", 0, 2);
        yield return Set(nameof(Tuning.landFlySize), "firefly size", "x", .1f, 2);
        yield return Set(nameof(Tuning.landFlyBlink), "firefly blink", "x", 0, 1);
        yield return Set(nameof(Tuning.landFlyFrom), "fireflies come from", "m", 0, 6);
    }
}
