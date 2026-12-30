using System.Collections.Generic;

// Regler zum KI-Plan vom 29.12.2026: Kanisterschein, Affenglas, Schuhe, Känguru, Schnecke und Hologramm-Menü.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        // Atmungskanister und Kamera
        public float cameraFar = 420; // so weit zeichnet die Kamera mindestens, größere Sichtweiten ziehen sie mit
        public float canisterThrough = .8f; // Leuchtfeuer durch Hügel und Wald, 0 = aus
        public float canisterThroughFrom = 70; // ab diesem Abstand zur Kamera

        // Glas des Entwickler-Affen, relativ zum Kopf
        public float brainSide = 0;
        public float brainHeight = 0;
        public float brainFront = 0;
        public float brainSize = 1;

        // Knöchel
        public float stepFollow = 1; // Anteil, mit dem der Schuh dem Schienbein folgt, 0 = wie früher
        public float stepFlex = 32; // Zehen höchstens so weit zum Schienbein (Grad)
        public float stepLoad = 14; // unter Last so viel mehr (Grad)
        public float stepPoint = 48; // Zehen höchstens so weit gestreckt (Grad)
        public float stepKnee = 32; // schnellste Beugung des Knies in rad/s

        // Känguru: Aufmerksamkeit und Tritt
        public float kangSense = 6.5f; // sieht die Figur ab hier (m)
        public float kangHear = 4.5f; // hört sie ab hier, wenn sie nicht schleicht (m)
        public float kangBlind = 150; // toter Winkel hinter ihm, dort sitzt auch der Schlag (Grad)
        public float kangLeash = 18; // so weit um seinen Platz verfolgt es (m)
        public float kangReach = 2.1f; // Reichweite des Tritts (m)
        public float kangWind = .5f; // Ausholen (s)
        public float kangPause = 1.1f; // Pause danach (s)
        public float kangPush = 10; // Schwung nach hinten (m/s)
        public float kangLift = 6; // Schwung nach oben (m/s)
        public float kangShield = .45f; // Anteil des Schwungs, wenn der Schild den Tritt abfängt
        public float kangSteer = .05f; // Lenkung im Flug nach dem Tritt
        public float kangChase = 3.4f;
        public float kangTurnFast = 5; // rad/s
        public float kangOut = 2.6f; // liegt so lange KO (s)
        public float kangKickVolume = 1;

        // Känguru: Seilspringen
        public float kangBeat = .78f; // Dauer eines Sprungs (s)
        public float kangHeight = .5f; // Sprunghöhe (m)
        public float kangSize = 1.12f;
        public float kangRope = 1.36f; // Länge des Seilbogens (m), unten streift er fast den Boden
        public float kangStroll = .7f; // Wandern beim Springen (m/s)
        public float kangRoam = 4; // Umkreis dabei (m)
        public float kangTurnPause = 8; // so oft sucht es sich eine neue Stelle (s)
        public float kangTurnSlow = .8f; // rad/s
        public float kangHopVolume = .5f;
        public float kangPogoLift = .18f; // so viel höher steht es auf den Pogo-Sticks (m)
        public float kangSpringRest = .1f; // entspannte Federlänge (m)
        public float kangStick = 1f; // Länge der Pogo-Stangen als Vielfaches der Federlänge
        public float kangFleeBeat = .8f; // Fluchtsprung dauert so viel vom normalen Sprung
        public float kangSpringSquash = .6f; // Anteil, um den die Feder beim Aufsetzen einfedert
        public float kangBoxRange = 12; // Bäume so weit um seinen Platz (m)
        public float kangBoxGap = .5f; // Abstand zur Rinde (m)
        public float kangBoxHop = 1.8f; // Tempo auf dem Weg zum Baum (m/s)
        public float kangBoxBeat = .55f; // ein Schlag (s)
        public float kangBoxBounce = 1; // Federn beim Boxen
        public float kangBoxVolume = .35f;
        public float kangBoxDust = 3; // Rindenstücke je Treffer

        // Riesenschnecke
        public float snailReverse = .45f; // Anteil der Angriffe im Rückwärtsgang
        public float snailReverseSpeed = .85f; // Tempo dabei im Verhältnis zu vorwärts
        public float snailBeep = .6f;
        public float snailSquash = 1; // überfährt andere Tiere
        public float snailSquashSpeed = 2.2f; // ab diesem Tempo (m/s)
        public float snailSquashReach = 1.6f; // so weit vor ihrer Mitte (m)
        public float snailFlat = 1; // so lange liegt das Tier platt da (s)
        public float snailSquashVolume = .8f;

        // Hologramm-Menü: Lage der Tafel ab der Hüfte der Figur
        public float menuTall = .56f; // Höhe der Tafel (m)
        public float menuRight = .33f; // Mitte der Tafel nach rechts (m)
        public float menuHeight = .56f; // nach oben (m)
        public float menuAhead = .56f; // nach vorne (m)
        public float menuTurn = 7; // Drehung gegen die Kamera (Grad), macht die Tiefe sichtbar
        public float menuTilt = 4; // Neigung nach hinten (Grad)
        public float menuHoldSide = -.13f; // Display in der linken Hand, seitlich (m)
        public float menuHood = .16f; // mit Schneeanzug zusätzlich nach rechts, sonst ragt die Kapuze ins Bild (m)
        public float menuSide = 16; // Kamera steht so weit rechts (Grad)
        public float menuUp = 13; // und so weit oben (Grad)
        public float menuFill = 1; // Tafel im Verhältnis zur Bildhöhe
        public float menuNear = .36f; // ohne Rückengerät: Abstand vor der Kamera (m)
        public float menuFloatTime = .28f; // ohne Rückengerät: Aufbau (s)

        // Hologramm-Menü: Aussehen
        public float menuDepth = 9; // Höhe der Schaltflächen über der Tafel (mm)
        public float menuThick = 16; // Dicke der Tafel (mm)
        public float menuGlass = .78f; // Deckkraft der dunklen Flächen, der Rest zeigt die Karte
        public float menuBright = 1.05f;
        public float menuScan = .07f; // Bildzeilen
        public float menuEdge = 1; // leuchtender Rand
        public float menuFlicker = .5f;
        public float menuBeamLight = .55f; // Lichtstrahl aus dem Display
        public float menuRimOff = 1; // nimmt den Bildrand des Bioms zurück
        public float menuClear = 1.3f; // blendet Pflanzen und Tiere um Kamera und Tafel aus (m)

        // Touch-Bedienung
        public float touchShow = 1; // Figur zeigt jede Eingabe
        public float touchReach = .11f; // Weg zur Tafel (s)
        public float touchTap = .1f; // Antippen (s)
        public float touchSwipe = .22f; // Wischen (s)
        public float touchPinch = .4f; // Finger zusammen oder auseinander (s)
        public float touchSpread = 1; // wie weit Daumen und Zeigefinger auseinandergehen
        public float touchRipple = 1; // Welle am Finger
        public float touchVolume = 1;
        public float slapTime = 3; // Schlagen nach der neuen Auflösung (s)
        public float slapRate = 2.6f; // Schläge je Sekunde
        public float slapPower = 1; // Ausschlag der Tafel

        // Monitorauswahl
        public float monitorTile = 1; // Größe in der Zeile
        public float monitorDepth = .1f; // Abstand vor der Tafel je Breite
        public float monitorBright = 1;
        public float monitorTest = 0; // so viele erfundene Bildschirme, 0 = die echten
    }

    IEnumerable<Tool> HoloTools()
    {
        yield return Cfg("Inventor", nameof(Tuning.brainHeight), "Brain glass: up", "m", -.3f, .3f);
        yield return Cfg("Inventor", nameof(Tuning.brainFront), "Brain glass: forward", "m", -.3f, .3f);
        yield return Cfg("Inventor", nameof(Tuning.brainSide), "Brain glass: right", "m", -.3f, .3f);
        yield return Cfg("Inventor", nameof(Tuning.brainSize), "Brain glass: size", "x", .3f, 2);
        yield return Cfg("Footwork", nameof(Tuning.stepFollow), "Shoe follows the shin", "", 0, 1);
        yield return Cfg("Footwork", nameof(Tuning.stepFlex), "Ankle: toes up at most", "deg", 5, 90);
        yield return Cfg("Footwork", nameof(Tuning.stepLoad), "Ankle: more while it carries", "deg", 0, 60);
        yield return Cfg("Footwork", nameof(Tuning.stepPoint), "Ankle: toes down at most", "deg", 5, 90);
        yield return Cfg("Footwork", nameof(Tuning.stepKnee), "Fastest knee bend", "rad/s", 5, 80);
        yield return Cfg("Kangaroo", nameof(Tuning.kangSense), "Sees you from", "m", 1, 25);
        yield return Cfg("Kangaroo", nameof(Tuning.kangHear), "Hears you unless you sneak", "m", 0, 25);
        yield return Cfg("Kangaroo", nameof(Tuning.kangBlind), "Blind spot behind it, one punch works there", "deg", 20, 340);
        yield return Cfg("Kangaroo", nameof(Tuning.kangLeash), "Follows this far from home", "m", 0, 60);
        yield return Cfg("Kangaroo", nameof(Tuning.kangChase), "Speed towards you", "m/s", 0, 12);
        yield return Cfg("Kangaroo", nameof(Tuning.kangTurnFast), "Turns towards you", "rad/s", .5f, 15);
        yield return Cfg("Kangaroo", nameof(Tuning.kangReach), "Kick: reach", "m", .8f, 6);
        yield return Cfg("Kangaroo", nameof(Tuning.kangWind), "Kick: warning", "s", .1f, 3);
        yield return Cfg("Kangaroo", nameof(Tuning.kangPause), "Kick: pause after it", "s", 0, 10);
        yield return Cfg("Kangaroo", nameof(Tuning.kangPush), "Kick: throws you back", "m/s", 0, 30);
        yield return Cfg("Kangaroo", nameof(Tuning.kangLift), "Kick: throws you up", "m/s", 0, 15);
        yield return Cfg("Kangaroo", nameof(Tuning.kangSteer), "Kick: steering in flight", "x", 0, 1);
        yield return Cfg("Kangaroo", nameof(Tuning.kangShield), "Kick: throw left behind the shield", "x", 0, 1);
        yield return Cfg("Kangaroo", nameof(Tuning.kangKickVolume), "Kick: volume", "x", 0, 2);
        yield return Cfg("Kangaroo", nameof(Tuning.kangOut), "Knocked out for", "s", 0, 15);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangBeat), "One jump takes", "s", .3f, 3);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangHeight), "Jump height", "m", .1f, 2);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangRope), "Rope length below the hands", "m", .5f, 2.5f);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangSize), "Kangaroo size", "x", .4f, 3);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangStroll), "Wanders while jumping", "m/s", 0, 5);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangRoam), "Wanders this far from home", "m", 0, 20);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangTurnPause), "New spot every", "s", 1, 60);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangTurnSlow), "Turns while calm", "rad/s", 0, 6);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangHopVolume), "Hop volume", "x", 0, 2);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangPogoLift), "Pogo feet: stands higher by", "m", 0, .4f);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangSpringRest), "Pogo feet: spring length", "m", .04f, .2f);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangStick), "Pogo sticks: length", "x", .5f, 5f);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangFleeBeat), "Running away: jump takes", "x", .4f, 2f);
        yield return Cfg("Kangaroo Rope", nameof(Tuning.kangSpringSquash), "Pogo feet: spring squashes", "x", 0, .8f);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxRange), "Looks for trees within", "m", 0, 30);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxGap), "Stands this far from the bark", "m", .3f, 1.2f);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxHop), "Hops to the tree", "m/s", .2f, 5);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxBeat), "One punch takes", "s", .2f, 2);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxBounce), "Bounce while boxing", "x", 0, 2);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxVolume), "Punch volume", "x", 0, 2);
        yield return Cfg("Kangaroo Boxing", nameof(Tuning.kangBoxDust), "Bark per punch", "", 0, 10);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailReverse), "Attacks in reverse gear", "", 0, 1);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailReverseSpeed), "Reverse speed", "x", .1f, 2);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailBeep), "Reverse beep volume", "x", 0, 2);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailSquash), "Runs over other animals", "", 0, 1, whole: true);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailSquashSpeed), "Runs over: from speed", "m/s", 0, 10);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailSquashReach), "Runs over: reach", "m", .3f, 4);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailFlat), "Runs over: flat for", "s", 0, 6);
        yield return Cfg("Snail Reverse", nameof(Tuning.snailSquashVolume), "Runs over: volume", "x", 0, 2);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuTall), "Panel: height", "m", .2f, 1.5f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuRight), "Panel: right", "m", -.6f, .8f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuHood), "Panel: further right in the snow suit", "m", 0, .5f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuHeight), "Panel: up", "m", 0, 1.4f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuAhead), "Panel: forward", "m", .3f, 1.5f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuTurn), "Panel: turned", "deg", -35, 35);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuTilt), "Panel: leans back", "deg", -30, 30);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuHoldSide), "Display: right", "m", -.4f, .4f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuSide), "Camera: to the right", "deg", -40, 60);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuUp), "Camera: up", "deg", -15, 50);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuFill), "Panel fills the picture", "x", .4f, 1.2f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuNear), "Without backpack: distance", "m", .15f, 2);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuFloatTime), "Without backpack: opening time", "s", 0, 2);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuDepth), "Buttons stand out", "mm", 0, 40);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuThick), "Panel thickness", "mm", 0, 60);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuGlass), "Opacity of dark areas", "", 0, 1);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuBright), "Brightness", "x", .3f, 2);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuScan), "Scan lines", "x", 0, .6f);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuEdge), "Edge light", "x", 0, 4);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuFlicker), "Flicker", "x", 0, 3);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuBeamLight), "Light beam from the display", "x", 0, 2);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuRimOff), "Hides the picture rim", "", 0, 1);
        yield return Cfg("Menu Hologram", nameof(Tuning.menuClear), "Hides plants and animals within", "m", 0, 4);
        yield return Cfg("Menu Touch", nameof(Tuning.touchShow), "Character shows every input", "", 0, 1, whole: true);
        yield return Cfg("Menu Touch", nameof(Tuning.touchReach), "Reach for the panel", "s", 0, 1);
        yield return Cfg("Menu Touch", nameof(Tuning.touchTap), "Tap", "s", .02f, 1);
        yield return Cfg("Menu Touch", nameof(Tuning.touchSwipe), "Swipe", "s", .05f, 2);
        yield return Cfg("Menu Touch", nameof(Tuning.touchPinch), "Pinch and spread", "s", .05f, 2);
        yield return Cfg("Menu Touch", nameof(Tuning.touchSpread), "Pinch: fingers apart", "x", .2f, 1.6f);
        yield return Cfg("Menu Touch", nameof(Tuning.touchRipple), "Ripple at the finger", "x", 0, 3);
        yield return Cfg("Menu Touch", nameof(Tuning.touchVolume), "Touch sounds", "x", 0, 2);
        yield return Cfg("Menu Touch", nameof(Tuning.slapTime), "Slaps after the new resolution", "s", 0, 15);
        yield return Cfg("Menu Touch", nameof(Tuning.slapRate), "Slaps per second", "", .5f, 8);
        yield return Cfg("Menu Touch", nameof(Tuning.slapPower), "Slap shakes the panel", "x", 0, 3);
        yield return Cfg("Monitors", nameof(Tuning.monitorTile), "Monitor size", "x", .4f, 1);
        yield return Cfg("Monitors", nameof(Tuning.monitorDepth), "Stands out from the panel", "x", 0, .5f);
        yield return Cfg("Monitors", nameof(Tuning.monitorBright), "Monitor brightness", "x", .2f, 2.5f);
        yield return Cfg("Monitors", nameof(Tuning.monitorTest), "Invented monitors (0 = the real ones)", "", 0, 6, whole: true);
    }
}
