using System.Collections.Generic;

// Hand im Optionsmenü: Beugung der Finger, Daumen, Abstand zum Display und Drehung des Saugnapfs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float curlMiddle = 36; // Grad je Gelenk
        public float curlRing = 42;
        public float curlLittle = 46;
        public float thumbPose = 0; // Grad, dreht die Greifachse von Daumen und Zeigefinger
        public float handGap = .012f; // kleinster Abstand zum Display, Anteil der Tafelhöhe
        public float dialTwist = 0; // Grad, Saugnapf um die Schaftachse
    }

    IEnumerable<Tool> HandTools()
    {
        const string page = "Menu Dial";
        yield return Cfg(page, nameof(Tuning.curlMiddle), "Middle finger bend", "°", 0, 70);
        yield return Cfg(page, nameof(Tuning.curlRing), "Ring finger bend", "°", 0, 70);
        yield return Cfg(page, nameof(Tuning.curlLittle), "Little finger bend", "°", 0, 70);
        yield return Cfg(page, nameof(Tuning.thumbPose), "Thumb position", "°", -30, 30);
        yield return Cfg(page, nameof(Tuning.handGap), "Finger distance to screen", "", 0, .05f);
        yield return Cfg(page, nameof(Tuning.dialTwist), "Suction cup turn", "°", -45, 45);
    }
}
