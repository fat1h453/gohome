using System.Collections.Generic;

// Regler zum Teleskop-Porträt (Rendering/Fernlicht.Scope.cs), zum schwergängigen Hebel
// (Rendering/Fernlicht.LeverStruggle.cs), zum Freiraum der Arme und zum Platz des Charmenüs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float spyX = .4f; // Halterung: zur Seite, gespiegelt zum Hebel
        public float spyY = 2.35f;
        public float spyZ = .673f;
        public float spyLean = -38;
        public float spyTurn = -26.7f;
        public float spySize = 1;
        public float spyGrab = .32f; // die Hand greift zur Halterung (s)
        public float spyRaise = .55f; // anheben und ausziehen (s)
        public float spyFly = 1; // vor die Linse und Blende (s)
        public float spyBack = 1.2f; // Tempo des Rückwegs
        public float spyHoldX = -.55f; // Platz vor der Kamera, in Roboterkoordinaten
        public float spyHoldY = 1.95f;
        public float spyHoldZ = 1.4f;
        public float spyHeldSize = 1.15f;
        public float spyVolume = .9f;
        public float spyZoomMax = 2.2f;
        public float spyZoomStart = 1; // zugleich unteres Ende, darunter geht das Teleskop zurück
        public float spyLensGap = .12f; // Abstand des Okulars von der Linse
        public float spyZoomSteps = 5; // Stufen vom unteren bis zum oberen Ende
        public float spyZoomRepeat = .3f; // gehaltener Trigger: eine Stufe je (s)
        public float spyExitWait = .25f; // so lange nach dem Warnton nimmt nichts die Linse ab
        public float spyGlow = 1;
        public float spyCloseX = .93f; // Platz in der Nahaufnahme, Anteil der Bildbreite
        public float spyCloseY = .91f; // Anteil der Bildhöhe von unten
        public float spyCloseSize = .3f;
        public float spyLensVolume = .9f;
        public float spyZoomVolume = .7f;
        public float spyStopVolume = .9f;
        public float spyPitch = 1; // Tonhöhe der Kameraklänge
        public float spyZoomEase = 10;
        public float spyHigh = 1.8f; // höchster Blickpunkt, Haare
        public float spyLow = .2f; // tiefster Blickpunkt, Schuhe
        public float spyFace = 1.66f; // Blickpunkt beim Einstieg
        public float spyPan = 2.2f; // Schwenk beim Ziehen über die Bildhöhe (m)
        public float spyPanPad = 1.4f; // Stick (m/s)

        public float dieSize = 1; // Zufallswürfel in der Kabine
        public float dieX = .62f; // im Bild nach rechts
        public float dieY = 1.62f; // Höhe über dem Kabinenboden
        public float dieZ = .55f; // zur Kamera
        public float diePin = .3f; // Länge des Zapfens zur Wand
        public float dieReach = .5f; // so weit reicht der Arm, den Rest springt die Figur
        public float dieSpinTime = .9f; // so lange wirbelt er (s)
        public float dieSpinTurns = 2;
        public float genderSpinTime = 1.2f; // Wirbel der Figur beim Typwechsel (s), 0 = sofort
        public float genderSpinTurns = 5;

        public float tempoAll = 1; // Tempo aller Animationen im Figureneditor
        public float tempoScope = 1;
        public float tempoLever = 1;
        public float tempoBarber = 1;
        public float tempoPaint = 1; // Dose und Pinsel
        public float tempoHand = 1; // Roboterhand am Zahnrad
        public float tempoDie = 1; // Faustschlag und Würfel
        public float tempoSwirl = 1; // Typwirbel
        public float tempoHead = 1; // Kopf, Terminal und X-Klappe
        public float tempoIdle = 1; // Schweben, Blinzeln, Glimmen
        public float tempoTurn = 1; // Figur drehen mit Tasten und Stick
        public float cancelPressTime = .22f; // Abbruchknopf federt zurück (s)
        public float paintFadeTime = .3f; // Arm holt die Dose und legt sie weg (s)

        public float leverTries = 3; // schnelle Versuche des Roboters
        public float leverTryTime = .24f;
        public float leverTryWay = .09f; // so weit gibt der Hebel dabei nach (Anteil des Wegs)
        public float leverRest = .3f; // Pause danach
        public float leverShake = .045f; // Zittern unter Last
        public float leverJump = .55f; // Sprung der Figur an den Hebel (s)
        public float leverJumpHigh = .35f;
        public float leverStrain = .6f; // sie hängt, er hält noch
        public float leverDrop = .45f; // zurück auf die Plattform
        public float leverHangX = -.07f; // Mitte der Hände am Quergriff
        public float leverHandsApart = .2f;
        public float leverHangDrop = 1.34f; // Füße so weit unter dem Griff
        public float leverHangFront = .86f; // so weit vor dem Griff
        public float leverHangLean = .55f; // Oberkörper zum Griff geneigt (rad), die Hüfte bleibt vor dem Rumpf
        public float leverHeadUp = .7f; // der Kopf gleicht die Neigung aus
        public float leverHeadTurn = 1.15f; // und schaut beim Ziehen über die Schulter (rad)
        public float leverOutShare = .4f; // Anteil des Sprungs, in dem sie aus der Kabine hinaus ist
        public float leverJumpOut = .3f; // Bogen zur Kamera
        public float leverCrouch = 1.1f; // Einfedern vor dem Sprung und bei der Landung, 0 = aus
        public float leverHangLegs = .4f; // Beine baumeln (rad)
        public float leverRobotGrip = .2f; // Platz der Roboterhand am Griff
        public float leverStrainVolume = .9f;

        public float leverClear = .34f; // Abstand der Roboterarme zum Hebel, 0 = aus
        public float spyClear = .26f; // und zur Halterung des Teleskops
        public float tabLidOpen = 110; // Deckel über dem X (Grad)
        public float lookX = .03f; // Charmenü: Platz im Bild, 0 = links oder oben
        public float lookY = .5f;
    }

    /// <summary>Tempo einer Animation im Figureneditor, Regler auf der Seite Editor Speed.</summary>
    float Tempo(float part) => Max(.05f, cfg.tempoAll * part);

    IEnumerable<Tool> ScopeTools()
    {
        const string scope = "Robot Scope",
            lever = "Robot Lever",
            screen = "Robot Screen",
            icons = "Editor Icons";
        yield return Cfg(scope, nameof(Tuning.spyX), "Holder position across", "", -.6f, 1.2f);
        yield return Cfg(scope, nameof(Tuning.spyY), "Holder position up", "", 1.4f, 2.8f);
        yield return Cfg(scope, nameof(Tuning.spyZ), "Holder position forward", "", .4f, 1.8f);
        yield return Cfg(scope, nameof(Tuning.spyLean), "Holder tilt", "°", -60, 45);
        yield return Cfg(scope, nameof(Tuning.spyTurn), "Holder turn", "°", -60, 60);
        yield return Cfg(scope, nameof(Tuning.spySize), "Telescope size", "x", .5f, 2);
        yield return Cfg(scope, nameof(Tuning.spyGrab), "Hand reaches in", "s", .05f, 1.5f);
        yield return Cfg(scope, nameof(Tuning.spyRaise), "Lifting and extending", "s", .05f, 2);
        yield return Cfg(scope, nameof(Tuning.spyFly), "Onto the lens", "s", .05f, 2);
        yield return Cfg(scope, nameof(Tuning.spyBack), "Way back speed", "x", .3f, 4);
        yield return Cfg(scope, nameof(Tuning.spyHoldX), "Held position across", "", -1.2f, .6f);
        yield return Cfg(scope, nameof(Tuning.spyHoldY), "Held position up", "", 1, 2.8f);
        yield return Cfg(scope, nameof(Tuning.spyHoldZ), "Held position forward", "", .8f, 2.2f);
        yield return Cfg(scope, nameof(Tuning.spyHeldSize), "Size while held", "x", .5f, 2);
        yield return Cfg(scope, nameof(Tuning.spyVolume), "Telescope volume", "x", 0, 2);
        yield return Cfg(scope, nameof(Tuning.spyZoomMax), "Zoom to", "x", 1, 3);
        yield return Cfg(scope, nameof(Tuning.spyZoomStart), "Zoom at the start", "x", .5f, 3);
        yield return Cfg(scope, nameof(Tuning.spyLensGap), "Telescope distance to the lens", "m", .07f, .6f);
        yield return Cfg(scope, nameof(Tuning.spyZoomSteps), "Zoom levels", "", 1, 12, whole: true);
        yield return Cfg(scope, nameof(Tuning.spyZoomRepeat), "Held trigger, next level after", "s", .08f, 1);
        yield return Cfg(scope, nameof(Tuning.spyExitWait), "Leaving locked after warning", "s", 0, 1.5f);
        yield return Cfg(scope, nameof(Tuning.spyGlow), "Telescope glow", "x", 0, 2);
        yield return Cfg(scope, nameof(Tuning.spyCloseX), "Close-up icon across", "", 0, 1);
        yield return Cfg(scope, nameof(Tuning.spyCloseY), "Close-up icon up", "", 0, 1);
        yield return Cfg(scope, nameof(Tuning.spyCloseSize), "Close-up icon size", "x", .1f, 1);
        yield return Cfg(scope, nameof(Tuning.spyLensVolume), "Lens click volume", "x", 0, 2);
        yield return Cfg(scope, nameof(Tuning.spyZoomVolume), "Zoom level volume", "x", 0, 2);
        yield return Cfg(scope, nameof(Tuning.spyStopVolume), "Zoom end warning volume", "x", 0, 2);
        yield return Cfg(scope, nameof(Tuning.spyPitch), "Camera sound pitch", "x", .5f, 2);
        yield return Cfg(scope, nameof(Tuning.spyZoomEase), "Zoom smoothing", "x", 2, 30);
        yield return Cfg(scope, nameof(Tuning.spyHigh), "Highest view (hair)", "m", 1, 2.4f);
        yield return Cfg(scope, nameof(Tuning.spyLow), "Lowest view (shoes)", "m", 0, 1.2f);
        yield return Cfg(scope, nameof(Tuning.spyFace), "View at the start", "m", .2f, 2.2f);
        yield return Cfg(scope, nameof(Tuning.spyPan), "Panning by dragging", "m", .5f, 6);
        yield return Cfg(scope, nameof(Tuning.spyPanPad), "Panning on the stick", "m/s", .2f, 5);

        yield return Cfg("Robot Die", nameof(Tuning.dieSize), "Die size", "x", .5f, 2);
        yield return Cfg("Robot Die", nameof(Tuning.dieX), "Die position across", "m", 0, 1.2f);
        yield return Cfg("Robot Die", nameof(Tuning.dieY), "Die position up", "m", .5f, 2.5f);
        yield return Cfg("Robot Die", nameof(Tuning.dieZ), "Die position forward", "m", 0, 1.4f);
        yield return Cfg("Robot Die", nameof(Tuning.diePin), "Die pin length", "m", 0, .8f);
        yield return Cfg("Robot Die", nameof(Tuning.dieReach), "Punch reach before hopping", "m", .2f, .8f);
        yield return Cfg("Robot Die", nameof(Tuning.dieSpinTime), "Die spins for", "s", .1f, 3);
        yield return Cfg("Robot Die", nameof(Tuning.dieSpinTurns), "Die turns", "", 0, 8, whole: true);
        yield return Cfg("Robot Die", nameof(Tuning.genderSpinTime), "Swirl on model change", "s", 0, 3);
        yield return Cfg("Robot Die", nameof(Tuning.genderSpinTurns), "Swirl turns", "", 1, 12, whole: true);

        yield return Cfg(lever, nameof(Tuning.leverTries), "Quick tries", "", 0, 6, whole: true);
        yield return Cfg(lever, nameof(Tuning.leverTryTime), "One try takes", "s", .08f, .8f);
        yield return Cfg(lever, nameof(Tuning.leverTryWay), "Lever gives way", "x", 0, .3f);
        yield return Cfg(lever, nameof(Tuning.leverRest), "Pause after the tries", "s", 0, 1.5f);
        yield return Cfg(lever, nameof(Tuning.leverShake), "Shaking under load", "m", 0, .15f);
        yield return Cfg(lever, nameof(Tuning.leverJump), "Jump to the lever", "s", .1f, 1.5f);
        yield return Cfg(lever, nameof(Tuning.leverJumpHigh), "Jump height", "m", 0, 1);
        yield return Cfg(lever, nameof(Tuning.leverStrain), "Hanging before it gives", "s", 0, 2);
        yield return Cfg(lever, nameof(Tuning.leverDrop), "Dropping back", "s", .1f, 1.5f);
        yield return Cfg(lever, nameof(Tuning.leverHangX), "Hands across the grip", "m", -.3f, .3f);
        yield return Cfg(lever, nameof(Tuning.leverHandsApart), "Hands apart", "m", .05f, .4f);
        yield return Cfg(lever, nameof(Tuning.leverHangDrop), "Feet below the grip", "m", .8f, 2.2f);
        yield return Cfg(lever, nameof(Tuning.leverHangFront), "Body in front of the grip", "m", 0, 1.4f);
        yield return Cfg(lever, nameof(Tuning.leverHangLean), "Upper body leans to the grip", "rad", -1, 1);
        yield return Cfg(lever, nameof(Tuning.leverHeadUp), "Head stays upright", "x", 0, 1.5f);
        yield return Cfg(lever, nameof(Tuning.leverHeadTurn), "Head turns over the shoulder", "rad", -1.6f, 1.6f);
        yield return Cfg(lever, nameof(Tuning.leverOutShare), "Out of the cabin within", "x", .1f, .8f);
        yield return Cfg(lever, nameof(Tuning.leverJumpOut), "Jump arcs toward the camera", "m", 0, 1);
        yield return Cfg(lever, nameof(Tuning.leverCrouch), "Knees give before and after", "x", 0, 3);
        yield return Cfg(lever, nameof(Tuning.leverHangLegs), "Legs dangle", "rad", 0, 1);
        yield return Cfg(lever, nameof(Tuning.leverRobotGrip), "Robot hand on the grip", "m", 0, .4f);
        yield return Cfg(lever, nameof(Tuning.leverStrainVolume), "Struggle volume", "x", 0, 2);
        yield return Cfg(lever, nameof(Tuning.leverClear), "Arms keep away from the lever", "m", 0, .7f);
        yield return Cfg(lever, nameof(Tuning.spyClear), "Arms keep away from the holder", "m", 0, .7f);
        const string speed = "Editor Speed";
        yield return Cfg(speed, nameof(Tuning.tempoAll), "All editor animations", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoScope), "Telescope", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoLever), "Lever scene", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoBarber), "Barber", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoPaint), "Spraying and brush", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoHand), "Robot hand on the gear", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoDie), "Punch and die", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoSwirl), "Model swirl", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoHead), "Head, terminal and lid", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoIdle), "Robot idle motion", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.tempoTurn), "Turning the figure", "x", .2f, 4);
        yield return Cfg(speed, nameof(Tuning.cancelPressTime), "Quit button springs back", "s", .05f, 1);
        yield return Cfg(speed, nameof(Tuning.paintFadeTime), "Arm fetches the can", "s", .05f, 1);
        yield return Cfg(screen, nameof(Tuning.tabLidOpen), "Lid over the X opens", "°", 30, 110);
        yield return Cfg(icons, nameof(Tuning.lookX), "Character menu position across", "", 0, 1);
        yield return Cfg(icons, nameof(Tuning.lookY), "Character menu position down", "", 0, 1);
    }
}
