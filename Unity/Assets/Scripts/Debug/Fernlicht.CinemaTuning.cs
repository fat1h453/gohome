using System.Collections.Generic;

// Regler der filmischen Zellen- und Drachensequenz (Story/Fernlicht.Cinema.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float cineBars = 9; // Höhe je Balken in Prozent des Bildes
        public float cineBarTime = .8f;
        public float cineHud = 0; // 1 = Anzeigen im Drachenflug sichtbar
        public float cineCuts = 1; // 0 = eine durchgehende Kamera wie früher
        public float cineHold = 1.3f; // kürzeste Einstellung im All (s)
        public float cineZoom = 1;
        public float cineShake = 1;
        public float cineBlend = .7f;
        public float cineSlow = .4f; // Tempo in der Zeitlupe
        public float cineSlowTime = .5f;
        public float cineFaces = 1;
        public float cineVoice = 1;
        public float cineAccent = .8f;
        public float soarMusic = 1.3f;
        public float rescueMusic = 1.2f;
        public float cineMusicFade = 1.4f;

        // Zellenflug: Fliehkraft und belebtes Universum
        public float centrifugal = 1;
        public float riderGrip = .35f; // Anteil der Zellendrehung, den die Wand auf die Insassen überträgt
        public float riderSpinMax = 150;
        public float riderKick = 1;
        public float cellRoom = .86f;
        public float spaceLife = 1;
        public float spaceNebula = 1;
        public float impactShow = 1;
    }

    IEnumerable<Tool> CinemaTools()
    {
        Tool Set(string key, string title, string unit, float low, float high, bool whole = false) =>
            Cfg("Cinema", key, title, unit, low, high, whole: whole);
        yield return Set(nameof(Tuning.cineBars), "Film bars: height", "%", 0, 20);
        yield return Set(nameof(Tuning.cineBarTime), "Film bars: slide in", "s", .05f, 3);
        yield return Set(nameof(Tuning.cineHud), "Show displays in the dragon flight", "", 0, 1, true);
        yield return Set(nameof(Tuning.cineCuts), "Film cuts in the cell sequence", "", 0, 1, true);
        yield return Set(nameof(Tuning.cineHold), "Shortest shot in space", "s", .3f, 5);
        yield return Set(nameof(Tuning.cineZoom), "Lens zoom", "x", .5f, 2);
        yield return Set(nameof(Tuning.cineShake), "Handheld camera", "x", 0, 3);
        yield return Set(nameof(Tuning.cineBlend), "Dragon flight: camera blend", "s", .05f, 3);
        yield return Set(nameof(Tuning.cineSlow), "Slow motion speed", "x", .15f, 1);
        yield return Set(nameof(Tuning.cineSlowTime), "Slow motion length", "s", .05f, 1.5f);
        yield return Set(nameof(Tuning.cineFaces), "Facial expressions", "x", 0, 1.5f);
        yield return Set(nameof(Tuning.cineVoice), "Gasps, sighs and groans", "x", 0, 2);
        yield return Set(nameof(Tuning.cineAccent), "Sound accents", "x", 0, 2);
        yield return Set(nameof(Tuning.soarMusic), "Music: calm dragon flight", "x", 0, 3);
        yield return Set(nameof(Tuning.rescueMusic), "Music: crane rescue", "x", 0, 3);
        yield return Set(nameof(Tuning.cineMusicFade), "New music fades in within", "s", .05f, 5);
        yield return Cfg("Cell Physics", nameof(Tuning.centrifugal), "Centrifugal force", "x", 0, 4);
        yield return Cfg("Cell Physics", nameof(Tuning.riderGrip), "Wall drags the riders along", "x", 0, 1);
        yield return Cfg("Cell Physics", nameof(Tuning.riderSpinMax), "Riders circle at most", "°/s", 0, 400);
        yield return Cfg("Cell Physics", nameof(Tuning.riderKick), "Impacts throw the riders", "x", 0, 3);
        yield return Cfg("Cell Physics", nameof(Tuning.cellRoom), "Free room in the ice shell", "x", .8f, 1);
        yield return Cfg("Living Space", nameof(Tuning.spaceLife), "Stars, traffic, rocks and dragons", "x", 0, 2);
        yield return Cfg("Living Space", nameof(Tuning.spaceNebula), "Nebula brightness", "x", 0, 3);
        yield return Cfg("Living Space", nameof(Tuning.impactShow), "Shock waves and debris", "x", 0, 2.5f);
    }
}
