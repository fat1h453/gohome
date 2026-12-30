using System.Collections.Generic;

// Regler zum Hunger des Inuit und zum schwebenden Kochtopf, siehe World/Fernlicht.IglooPot.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float inuitHunger = .7f; // Hungerstufe, 0 = satt und still
        public float growlEvery = 11; // mittlerer Abstand des Magenknurrens (s)
        public float growlVolume = .8f;
        public float hungryFace = 1; // hungriges Gesicht, solange er auf den Fisch wartet
        public float hungryHunch = .06f; // Haltung: so weit beugt er sich vor Hunger vor (rad)
        public float acheTime = 3.2f; // so lange hält er sich beim Knurren den Bauch (s)
        public float acheHunch = .2f; // dabei krümmt er sich zusätzlich (rad)
        public float acheRub = 6; // Tempo, mit dem die Hand reibt
        public float acheHandHigh = .13f; // Platz der Hand am Bauch: Höhe (m)
        public float acheHandFront = .24f; // und Abstand nach vorne (m)

        public float laserVolume = .75f; // Laserschuss des Inuit
        public float laserPitch = 1; // Tonhöhe
        public float laserSeconds = .26f; // Dauer
        public float laserHear = 45; // hörbar bis (m)
        public float laserRide = .5f; // Stärke beim Ritt auf dem Eisdrachen

        public float potOn = 1; // 0 = kein Kochtopf
        public float potX = 2.4f; // Platz neben dem Inuit (m)
        public float potZ = -2.2f;
        public float potHover = 1.15f; // Schwebehöhe der Unterseite über dem Schnee (m)
        public float potBob = .06f; // Auf und Ab (m)
        public float potTurn = 0; // Drehung der Vorderseite (Grad)
        public float potSize = 1;
        public float potDisplayHigh = .7f; // Display über dem Drehpunkt des Topfs (m)

        public float flintBeat = .9f; // Takt: Zeit von Schlag zu Schlag (s)
        public float flintDrop = .5f; // Feuersteine unter dem Topf (m)
        public float flintGap = .28f; // weitester Abstand je Stein von der Mitte (m)
        public float flintTouch = .07f; // Abstand je Stein beim Schlag (m)
        public float flintSparks = 9;
        public float flintVolume = .45f;
        public float flintHear = 14; // hörbar bis (m)
        public float potFlame = .45f; // Größe des Feuers, 0 = aus
        public float potFlareFade = .45f; // so lange klingt der Ausbruch ab (s)
    }

    IEnumerable<Tool> PotTools()
    {
        yield return Cfg(PageGuard, nameof(Tuning.inuitHunger), "Hunger level, 0 = full", "", 0, 1);
        yield return Cfg(PageGuard, nameof(Tuning.growlEvery), "Stomach growls every", "s", 3, 60);
        yield return Cfg(PageGuard, nameof(Tuning.growlVolume), "Stomach growl volume", "x", 0, 1.5f);

        yield return Cfg(PageGuard, nameof(Tuning.hungryFace), "Hungry face", "", 0, 1, whole: true);
        yield return Cfg(PageGuard, nameof(Tuning.hungryHunch), "Hunched with hunger", "rad", 0, .3f);
        yield return Cfg(PageGuard, nameof(Tuning.acheTime), "Hand on belly while growling", "s", .5f, 10);
        yield return Cfg(PageGuard, nameof(Tuning.acheHunch), "Cramp: extra hunch", "rad", 0, .5f);
        yield return Cfg(PageGuard, nameof(Tuning.acheRub), "Rubbing speed", "", 0, 15);
        yield return Cfg(PageGuard, nameof(Tuning.acheHandHigh), "Hand on belly: height", "m", -.1f, .35f);
        yield return Cfg(PageGuard, nameof(Tuning.acheHandFront), "Hand on belly: forward", "m", .05f, .45f);
        yield return Cfg(PageGuard, nameof(Tuning.laserVolume), "Laser pistol volume", "x", 0, 1.5f);
        yield return Cfg(PageGuard, nameof(Tuning.laserPitch), "Laser pistol pitch", "x", .5f, 2);
        yield return Cfg(PageGuard, nameof(Tuning.laserSeconds), "Laser pistol shot length", "s", .08f, .6f);
        yield return Cfg(PageGuard, nameof(Tuning.laserHear), "Laser pistol audible up to", "m", 5, 90);
        yield return Cfg(PageGuard, nameof(Tuning.laserRide), "Laser pistol on the ice dragon", "x", 0, 1.5f);

        yield return Cfg("Cook Pot", nameof(Tuning.potOn), "Floating cook pot", "", 0, 1, whole: true);
        yield return Cfg("Cook Pot", nameof(Tuning.potX), "Position: sideways", "m", -12, 12);
        yield return Cfg("Cook Pot", nameof(Tuning.potZ), "Position: front/back", "m", -12, 12);
        yield return Cfg("Cook Pot", nameof(Tuning.potHover), "Hover height", "m", .3f, 3);
        yield return Cfg("Cook Pot", nameof(Tuning.potBob), "Hover bobbing", "m", 0, .3f);
        yield return Cfg("Cook Pot", nameof(Tuning.potTurn), "Turn", "°", -180, 180);
        yield return Cfg("Cook Pot", nameof(Tuning.potSize), "Size", "x", .4f, 2.5f);
        yield return Cfg("Cook Pot", nameof(Tuning.potDisplayHigh), "Display height", "m", 0, 2);
        yield return Cfg("Cook Pot", nameof(Tuning.flintBeat), "Flint beat", "s", .3f, 3);
        yield return Cfg("Cook Pot", nameof(Tuning.flintDrop), "Flints below the pot", "m", .1f, 1.5f);
        yield return Cfg("Cook Pot", nameof(Tuning.flintGap), "Flint swing", "m", .05f, 1);
        yield return Cfg("Cook Pot", nameof(Tuning.flintTouch), "Flint distance on strike", "m", 0, .3f);
        yield return Cfg("Cook Pot", nameof(Tuning.flintSparks), "Sparks per strike", "", 0, 30, whole: true);
        yield return Cfg("Cook Pot", nameof(Tuning.flintVolume), "Strike volume", "x", 0, 1.5f);
        yield return Cfg("Cook Pot", nameof(Tuning.flintHear), "Strikes audible up to", "m", 0, 40);
        yield return Cfg("Cook Pot", nameof(Tuning.potFlame), "Fire size", "x", 0, 2);
        yield return Cfg("Cook Pot", nameof(Tuning.potFlareFade), "Fire burst fades in", "s", .05f, 2);
    }
}
