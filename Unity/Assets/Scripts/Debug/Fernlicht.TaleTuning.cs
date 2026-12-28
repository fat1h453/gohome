using System.Collections.Generic;

// Einstellwerte der Diamantsuche: Drachensprung, Apotheke, Magiestoß, Troll, Schildkrötenschild, Magnet, Erfinder und
// Klangwelt der Reise. Felder und Regler stehen hier zusammen, damit Fernlicht.Tuning.cs und Fernlicht.Tools.cs
// überschaubar bleiben.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float trollEarly = 0f;
        public float shieldGrip = 0.14f;
        public float lootRange = 12f;
        public float lootRadius = 1.65f;
        public float lootAim = 0.85f;
        public float lootHum = 0.55f;
        public float coatFit = 1f;
        public float coatLength = 1f;
        public float analysisTime = 5.4f;
        public float scopeSize = 1f;
        public float scopeBob = 0.05f;
        public float scopeSpeed = 2.8f;
        public float analysisSpin = 85f;
        public float beakIcon = 1f;
        public float respawnCalm = 2f;
        public float keyHold = 2.1f;
        public float keyTravel = 2.3f;
        public float keySalute = 1.45f;
        public float keyArc = 0.65f;
        public float keySize = 1.55f;
        public float keyGlow = 1f;
        public float keyTurn = 1.8f;
        public float keyBow = 0.9f;
        public float keySound = 0.8f;
        public float keySparks = 20f;

        // Sprung auf den Drachen und in das UFO
        public float mountNear = 9; // ab hier neigt sich der Drache und senkt den Kopf (m)
        public float mountReach = 6.6f; // aus dieser Nähe trägt der Sprung auf seinen Rücken (m)
        public float lidNear = 9; // ab hier öffnet sich die Kuppel (m)
        public float lidReach = 4.2f; // aus dieser Nähe trägt der Sprung hinein (m)
        public float lidTime = .9f; // so lange braucht die Klappe (s)

        // Burg: Elster, Apotheke, Gegenangriffe
        public float magpieSize = 1;
        public float ravenSize = 1;
        public float reactorRadius = 4; // Heilung im Umkreis (m)
        public float reactorHealing = 45; // LP je Sekunde
        public float reactorSize = 1;
        public float reactorShake = 1;
        public float reactorSteam = 1;
        public float reactorHissEvery = 1.5f; // s
        public float reactorVolume = 1;
        public float counterReel = .15f; // so lange zuckt ein Nahkämpfer, bevor er losschießt (s)
        public float counterDash = 17; // Tempo des Satzes (m/s)

        // Eiszelle und Magiestoß
        public float cellWobble = 1;
        public float agonyVolume = 1;
        public float agonyEvery = 2.2f; // s
        public float shoveCharge = 1.1f; // so lange lädt der König den Stab auf (s)
        public float shoveTime = 1.3f; // Flug bis vor das Tor (s)
        public float shoveDamage = 6;

        // Troll
        public float trollSize = 1.55f;
        public float trollCharge = 1.5f; // Aufladen im Stehen (s)
        public float trollSpeed = 10.5f; // m/s
        public float trollTurn = .55f; // so stark lenkt er im Ansturm nach (rad/s)
        public float trollRush = 3.2f; // längste Dauer des Ansturms (s)
        public float trollDamage = 26;
        public float trollPush = 9; // Rückstoß der Keule (m/s)
        public float trollDizzy = 1; // Wackeln des Kopfes, wenn er ausgeknockt ist
        public float trollDrool = 1;
        public float trollVolume = 1;
        public float clubFlight = 4.2f; // so hoch fliegt die Keule (m)
        public float roastSpin = .9f; // rad/s

        // Schildkrötenschild und Magnet
        public float shieldSize = .78f;
        public float shieldRaise = .22f; // so lange dauert das Ausrichten (s)
        public float shieldArc = 1.1f; // halber Winkel, den er abdeckt (rad)
        public float turtleKick = 1; // Strampeln der Schildkröte
        public float turtleVolume = 1;
        public float hurlTime = 3.4f; // Flug vom König in das UFO (s)
        public float ufoFallTime = 6.5f; // Absturz bis in das Iglu (s)
        public float wreckedSize = .5f; // Größe des UFOs im Iglu
        public float wreckedDeep = 1.3f; // so tief steckt der Rand im Schnee (m)
        public float wreckedTilt = 46; // Grad, so steil von oben

        // Teile und Werkstatt des Erfinders. Die Wahrscheinlichkeit gilt je Versuch des Magneten und je besiegtem Tier (%)
        public float chanceFlake = 40;
        public float chanceScrew = 40;
        public float chanceClam = 40;
        public float chanceBeak = 100;
        public float partEvery = 1.5f; // Abstand zwischen zwei Versuchen des Magneten (s)
        public float partFlight = 1.3f; // s
        public float craftReach = 4; // so nah muss die Figur dem Erfinder kommen (m)
        public float monitorSize = 1.25f;
        public float brewTime = 15; // Mischen, Tanz und Explosion (s)
        public float diamondTime = 9; // so lange schwebt der Diamant vor der Kamera (s)
        public float diamondSize = .95f;

        // Klangwelt der Reise und Kamera im Drachenflug
        public float callVolume = 1; // mysteriöse Geräusche, wenn der Drache kommt
        public float dragonBreath = 1; // lautes Atmen des Drachen
        public float royalMusic = 1;
        public float epicMusic = 1;
        public float pirateMusic = 1;
        public float seaMuffle = 520; // Grenzfrequenz unter Wasser (Hz), 22000 = aus
        public float drakeRoars = 1; // kolossale Rufe aller Drachen
        public float duelShake = 1; // Wackeln der Kamera im Drachenflug
        public float duelSwing = 1; // Schwenken der Kamera im Drachenflug
        public float inuitWave = 7; // so lange winkt der Inuit auf dem Eisdrachen (s)
        public float rotorSize = 1; // Bootsrotoren an den Federn

        // Seegefecht der Schiffe
        public float gunEvery = 2.6f; // Abstand zwischen zwei Schüssen je Kanonier (s)
        public float gunVolume = 1;
        public float shipParrots = 5;
        public float swordEvery = 1.6f; // Schwertgeräusche an Deck (s)
        public float swordVolume = 1;
        public float templeBow = 6; // so lange verbeugen sich die Gorillas am Tempeleingang (s)
    }

    IEnumerable<Tool> TaleTools() =>
        new[]
        {
            Cfg(PageShield, nameof(Tuning.trollEarly), "Troll also on first visit", "", 0f, 1f, whole: true),
            Cfg(PageShield, nameof(Tuning.shieldGrip), "Shield grip depth", "m", 0.10f, 0.21f),
            Cfg(PageShield, nameof(Tuning.lootRange), "Magnet pickup range", "m", 0f, 45f),
            Cfg(PageShield, nameof(Tuning.lootRadius), "Magnet pickup radius", "m", 0.1f, 6f),
            Cfg(PageShield, nameof(Tuning.lootAim), "Magnet activation at shield raise", "x", 0.2f, 1f),
            Cfg(PageShield, nameof(Tuning.lootHum), "Pickup hum", "x", 0f, 1f),
            Cfg(PagePrison, nameof(Tuning.coatFit), "Lab coat width", "x", 0.98f, 1.15f),
            Cfg(PagePrison, nameof(Tuning.coatLength), "Torn hem length", "x", 0.5f, 1.55f),
            Cfg(PagePrison, nameof(Tuning.analysisTime), "Magnet analysis", "s", 3f, 16f),
            Cfg(PagePrison, nameof(Tuning.scopeSize), "Microscope size", "x", 0.6f, 1.45f),
            Cfg(PagePrison, nameof(Tuning.scopeBob), "Microscope hover height", "m", 0f, 0.18f),
            Cfg(PagePrison, nameof(Tuning.scopeSpeed), "Microscope hover speed", "rad/s", 0f, 8f),
            Cfg(PagePrison, nameof(Tuning.analysisSpin), "Sample rotation", "deg/s", 0f, 360f),
            Cfg(PagePrison, nameof(Tuning.beakIcon), "Owl beak icon", "x", 0.7f, 1.15f),
            Cfg(PageRespawn, nameof(Tuning.respawnCalm), "Ignore pause after reload", "s", 0f, 8f),
            Cfg(PageApes, nameof(Tuning.keyHold), "Key presentation", "s", 0.6f, 6f),
            Cfg(PageApes, nameof(Tuning.keyTravel), "Key flight", "s", 0.5f, 6f),
            Cfg(PageApes, nameof(Tuning.keySalute), "Final salute", "s", 0.5f, 5f),
            Cfg(PageApes, nameof(Tuning.keyArc), "Key arc", "m", 0f, 2f),
            Cfg(PageApes, nameof(Tuning.keySize), "Ceremonial key size", "x", 0.6f, 3f),
            Cfg(PageApes, nameof(Tuning.keyGlow), "Key halo", "x", 0f, 2f),
            Cfg(PageApes, nameof(Tuning.keyTurn), "Key rotation", "rad/s", 0f, 6f),
            Cfg(PageApes, nameof(Tuning.keyBow), "Court bow", "x", 0f, 1f),
            Cfg(PageApes, nameof(Tuning.keySound), "Ceremony volume", "x", 0f, 1f),
            Cfg(PageApes, nameof(Tuning.keySparks), "Key sparks", "", 0f, 60f, whole: true),
            Cfg(PageAntenna, nameof(Tuning.mountNear), "Dragon bows its back within", "m", 3, 25),
            Cfg(PageAntenna, nameof(Tuning.mountReach), "Dragon: jump on within", "m", 1.5f, 12),
            Cfg(PageAntenna, nameof(Tuning.callVolume), "Pickup: mysterious sounds", "x", 0, 2),
            Cfg(PageAntenna, nameof(Tuning.dragonBreath), "Dragon: loud breathing", "x", 0, 2),
            Cfg(PageApes, nameof(Tuning.lidNear), "UFO dome opens within", "m", 2, 30),
            Cfg(PageApes, nameof(Tuning.lidReach), "UFO dome: jump in within", "m", 2.6f, 10),
            Cfg(PageApes, nameof(Tuning.lidTime), "UFO dome: opening time", "s", .1f, 5),
            Cfg(PageApes, nameof(Tuning.templeBow), "Bow at the temple entrance", "s", 0, 30),
            Cfg(PageKnights, nameof(Tuning.magpieSize), "Magpie: size", "x", .5f, 1.8f),
            Cfg(PageKnights, nameof(Tuning.ravenSize), "Raven: size", "x", .5f, 1.8f),
            Cfg(PageKnights, nameof(Tuning.reactorRadius), "Reactor canister: radius", "m", 1, 20),
            Cfg(
                PageKnights,
                nameof(Tuning.reactorHealing),
                "Reactor canister: healing",
                "HP/s",
                0,
                300
            ),
            Cfg(PageKnights, nameof(Tuning.reactorSize), "Reactor canister: size", "x", .5f, 2),
            Cfg(PageKnights, nameof(Tuning.reactorShake), "Reactor canister: shaking", "x", 0, 4),
            Cfg(PageKnights, nameof(Tuning.reactorSteam), "Reactor canister: steam", "x", 0, 3),
            Cfg(
                PageKnights,
                nameof(Tuning.reactorHissEvery),
                "Reactor canister: hiss every",
                "s",
                .2f,
                10
            ),
            Cfg(PageKnights, nameof(Tuning.reactorVolume), "Reactor canister: volume", "x", 0, 2),
            Cfg(PageKnights, nameof(Tuning.royalMusic), "Royal music", "x", 0, 2),
            Cfg(PageCastle, nameof(Tuning.counterReel), "Dash after a hit", "s", 0, 2),
            Cfg(PageCastle, nameof(Tuning.counterDash), "Dash: speed", "m/s", 4, 40),
            Cfg(PageCastle, nameof(Tuning.shoveCharge), "Magic push: charge", "s", .2f, 5),
            Cfg(PageCastle, nameof(Tuning.shoveTime), "Magic push: flight", "s", .5f, 5),
            Cfg(PageCastle, nameof(Tuning.shoveDamage), "Magic push: damage", "HP", 0, 80),
            Cfg(PagePrison, nameof(Tuning.cellWobble), "Ice cell: wobble when hit", "x", 0, 3),
            Cfg(PagePrison, nameof(Tuning.agonyVolume), "Inuit: cries, volume", "x", 0, 2),
            Cfg(PagePrison, nameof(Tuning.agonyEvery), "Inuit: cries every", "s", .5f, 10),
            Cfg(PagePrison, nameof(Tuning.chanceFlake), "Winter: snowflake", "%", 0, 100),
            Cfg(PagePrison, nameof(Tuning.chanceScrew), "Jungle: beetle screw", "%", 0, 100),
            Cfg(PagePrison, nameof(Tuning.chanceClam), "Water: smoking shell", "%", 0, 100),
            Cfg(PagePrison, nameof(Tuning.chanceBeak), "Autumn: beak of the owl", "%", 0, 100),
            Cfg(PagePrison, nameof(Tuning.partEvery), "Magnet pulls every", "s", .2f, 10),
            Cfg(PagePrison, nameof(Tuning.partFlight), "Part flies to the magnet", "s", .2f, 5),
            Cfg(PagePrison, nameof(Tuning.craftReach), "Inventor works within", "m", 2, 10),
            Cfg(PagePrison, nameof(Tuning.monitorSize), "Inventor's monitor: size", "x", .5f, 3),
            Cfg(PagePrison, nameof(Tuning.brewTime), "Mixing and dancing", "s", 4, 60),
            Cfg(PagePrison, nameof(Tuning.diamondTime), "Diamond is shown for", "s", 2, 30),
            Cfg(PagePrison, nameof(Tuning.diamondSize), "Diamond: size on screen", "x", .2f, 2),
            Cfg(PageShield, nameof(Tuning.trollSize), "Troll: size", "x", .7f, 2.5f),
            Cfg(PageShield, nameof(Tuning.trollCharge), "Troll: charge-up", "s", .2f, 6),
            Cfg(PageShield, nameof(Tuning.trollSpeed), "Troll: rush speed", "m/s", 3, 25),
            Cfg(PageShield, nameof(Tuning.trollTurn), "Troll: steering in the rush", "rad/s", 0, 4),
            Cfg(PageShield, nameof(Tuning.trollRush), "Troll: rush lasts", "s", .5f, 8),
            Cfg(PageShield, nameof(Tuning.trollDamage), "Troll: damage", "HP", 0, 100, 14, 40),
            Cfg(PageShield, nameof(Tuning.trollPush), "Troll: knockback", "m/s", 0, 25),
            Cfg(PageShield, nameof(Tuning.trollDizzy), "Troll: dizzy head", "x", 0, 3),
            Cfg(PageShield, nameof(Tuning.trollDrool), "Troll: drool", "x", 0, 3),
            Cfg(PageShield, nameof(Tuning.trollVolume), "Troll: volume", "x", 0, 2),
            Cfg(PageShield, nameof(Tuning.clubFlight), "Club flies up", "m", 1, 12),
            Cfg(PageShield, nameof(Tuning.roastSpin), "Slimy roast: rotation", "rad/s", 0, 6),
            Cfg(PageShield, nameof(Tuning.shieldSize), "Turtle shield: size", "x", .4f, 1.6f),
            Cfg(
                PageShield,
                nameof(Tuning.shieldRaise),
                "Turtle shield: aiming takes",
                "s",
                .05f,
                2
            ),
            Cfg(
                PageShield,
                nameof(Tuning.shieldArc),
                "Turtle shield: covered angle",
                "rad",
                .2f,
                3.2f
            ),
            Cfg(PageShield, nameof(Tuning.turtleKick), "Turtle: kicking", "x", 0, 4),
            Cfg(PageShield, nameof(Tuning.turtleVolume), "Turtle: volume", "x", 0, 2),
            Cfg(PageShield, nameof(Tuning.hurlTime), "King throws you into the UFO", "s", .8f, 10),
            Cfg(PageShield, nameof(Tuning.ufoFallTime), "UFO crash: flight", "s", 1.5f, 20),
            Cfg(PageShield, nameof(Tuning.wreckedSize), "UFO in the igloo: size", "x", .2f, 1),
            Cfg(PageShield, nameof(Tuning.wreckedDeep), "UFO in the igloo: depth", "m", 0, 4),
            Cfg(PageShield, nameof(Tuning.wreckedTilt), "UFO in the igloo: tilt", "°", 0, 80),
            Cfg(PageDuel, nameof(Tuning.epicMusic), "Epic music", "x", 0, 2),
            Cfg(PageDuel, nameof(Tuning.drakeRoars), "Dragons: colossal roars", "x", 0, 2),
            Cfg(PageDuel, nameof(Tuning.duelShake), "Camera: shaking", "x", 0, 4),
            Cfg(PageDuel, nameof(Tuning.duelSwing), "Camera: swinging", "x", 0, 4),
            Cfg(PageDuel, nameof(Tuning.inuitWave), "Inuit waves for", "s", 0, 30),
            Cfg(PageSea, nameof(Tuning.seaMuffle), "Underwater sound: cutoff", "Hz", 120, 22000),
            Cfg(PageSea, nameof(Tuning.rotorSize), "Boat rotors at the springs", "x", 0, 2.5f),
            Cfg(PageShip, nameof(Tuning.pirateMusic), "Pirate music", "x", 0, 2),
            Cfg(PageShip, nameof(Tuning.gunEvery), "Gunners: shot every", "s", .5f, 15),
            Cfg(PageShip, nameof(Tuning.gunVolume), "Gunners: volume", "x", 0, 2),
            Cfg(
                PageShip,
                nameof(Tuning.shipParrots),
                "Parrots at the ship",
                "",
                0,
                16,
                whole: true
            ),
            Cfg(PageShip, nameof(Tuning.swordEvery), "Sword fight sounds every", "s", .3f, 10),
            Cfg(PageShip, nameof(Tuning.swordVolume), "Sword sounds: volume", "x", 0, 2),
        };
}
