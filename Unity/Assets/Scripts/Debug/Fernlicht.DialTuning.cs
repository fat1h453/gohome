using System.Collections.Generic;

// Regler zum Drehregler und zur Zahleneingabe der Optionen, siehe UI/Fernlicht.Dial.cs und UI/Fernlicht.NumberEntry.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float dialShow = 1; // 0 = kein Regler am Rand, das Knarren bleibt
        public float dialSize = 108; // Durchmesser des Saugrands (Menüpunkte)
        public float dialOut = 0; // Abstand der Saugfläche vom rechten Terminalrand, Anteil der Bildbreite
        public float dialStickTime = .1f; // Ansaugen und Lösen (s)
        public float dialKeep = 1.2f; // bleibt nach dem letzten Schritt haften (s)
        public float dialValueStep = 2.5f; // Reglerweg je Drehschritt (% des Bereichs)
        public float dialStepAngle = 30; // Drehung je Schritt (Grad)
        public float dialClickGap = .05f; // Abstand zwischen zwei Schritten (s)
        public float dialVolume = .8f; // Knarren
        public float dialGrip = .02f; // Abstand der Kuppen vom Rädchen, in Napfbreiten
        public float dialRoll = 1; // so weit rollen die Kuppen bei jedem Schritt gegeneinander
        public float dialSquash = .45f; // Stauchen beim Plopp
        public float dialPlopVolume = .8f;
        public float dialSettle = .6f; // Sekunden nach dem Übernehmen der Auflösung, bis Schatten und Menübild neu entstehen
        public float numberSize = 1; // Fenster der Zahleneingabe
    }

    IEnumerable<Tool> DialTools()
    {
        yield return Cfg("Menu Dial", nameof(Tuning.dialShow), "Dial on the panel", "", 0, 1, whole: true);
        yield return Cfg("Menu Dial", nameof(Tuning.dialVolume), "Ratchet volume", "x", 0, 2);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSize), "Suction cup size", "", 30, 180);
        yield return Cfg("Menu Dial", nameof(Tuning.dialGrip), "Fingertips off the wheel", "x", -.2f, 1);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSettle), "Screen settles after Apply", "s", .1f, 3);
        yield return Cfg("Menu Dial", nameof(Tuning.dialOut), "Offset from terminal edge", "", -.01f, .1f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialStickTime), "Suction time", "s", 0, 1);
        yield return Cfg("Menu Dial", nameof(Tuning.dialRoll), "Fingertip roll per step", "x", 0, 3);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSquash), "Squash on plop", "x", 0, .8f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialPlopVolume), "Plop volume", "x", 0, 2);
        yield return Cfg("Menu Dial", nameof(Tuning.dialKeep), "Stays after the last step", "s", .2f, 5);
        yield return Cfg("Menu Dial", nameof(Tuning.dialValueStep), "Slider travel per step", "%", .5f, 20);
        yield return Cfg("Menu Dial", nameof(Tuning.dialStepAngle), "Turn per step", "°", 5, 90);
        yield return Cfg("Menu Dial", nameof(Tuning.dialClickGap), "Time between steps", "s", .02f, .3f);
        yield return Cfg("Menu Dial", nameof(Tuning.numberSize), "Number entry size", "x", .6f, 1.5f);
    }
}
