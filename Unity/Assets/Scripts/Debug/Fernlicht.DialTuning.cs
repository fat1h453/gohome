using System.Collections.Generic;

// Regler zum Drehregler und zur Zahleneingabe der Optionen, siehe UI/Fernlicht.Dial.cs und UI/Fernlicht.NumberEntry.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float dialShow = 1; // 0 = kein Regler am Rand, das Knarren bleibt
        public float dialSize = 58; // Breite des Knopfs (Menüpunkte)
        public float dialOut = .5f; // Mitte rechts neben dem Fenster, in Knopfbreiten
        public float dialStickTime = .1f; // Ansaugen und Lösen (s)
        public float dialKeep = 1.2f; // bleibt nach dem letzten Schritt haften (s)
        public float dialValueStep = 2.5f; // Reglerweg je Drehschritt (% des Bereichs)
        public float dialStepAngle = 30; // Drehung je Schritt (Grad)
        public float dialClickGap = .05f; // Abstand zwischen zwei Schritten (s)
        public float dialVolume = .8f; // Knarren
        public float dialGrip = .25f; // Fingerkuppe rechts vom Griff, in Knopfbreiten, damit die Hand nicht im Arm steckt
        public float dialSettle = .6f; // Sekunden nach dem Übernehmen der Auflösung, bis Schatten und Menübild neu entstehen
        public float numberSize = 1; // Fenster der Zahleneingabe
    }

    IEnumerable<Tool> DialTools()
    {
        yield return Cfg("Menu Dial", nameof(Tuning.dialShow), "Dial on the panel", "", 0, 1, whole: true);
        yield return Cfg("Menu Dial", nameof(Tuning.dialVolume), "Ratchet volume", "x", 0, 2);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSize), "Knob size", "", 30, 120);
        yield return Cfg("Menu Dial", nameof(Tuning.dialGrip), "Finger beside the stem", "x", -1, 1);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSettle), "Screen settles after Apply", "s", .1f, 3);
        yield return Cfg("Menu Dial", nameof(Tuning.dialOut), "Right of the window", "x", -.5f, 1.5f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialStickTime), "Suction time", "s", 0, 1);
        yield return Cfg("Menu Dial", nameof(Tuning.dialKeep), "Stays after the last step", "s", .2f, 5);
        yield return Cfg("Menu Dial", nameof(Tuning.dialValueStep), "Slider travel per step", "%", .5f, 20);
        yield return Cfg("Menu Dial", nameof(Tuning.dialStepAngle), "Turn per step", "°", 5, 90);
        yield return Cfg("Menu Dial", nameof(Tuning.dialClickGap), "Time between steps", "s", .02f, .3f);
        yield return Cfg("Menu Dial", nameof(Tuning.numberSize), "Number entry size", "x", .6f, 1.5f);
    }
}
