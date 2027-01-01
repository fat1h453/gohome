using System.Collections.Generic;

// Regler des Vorspanns (Story/Fernlicht.SpaceFlight.cs, Rendering/Fernlicht.SpaceFlight.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float earthStartLift = 1.5f;
        public float crownMargin = 1.3f;
        public float burstPower = 2f;
        public float burstGain = 0.9f;
        public float burstSpin = 1f;
        public float burstParts = 11f;
        public float atlasLevel = 2f;
        public float orbitSharp = 0.65f;
        public float earthDetail = 1f;
        public float orbitSeed = 0f;
        public float orbitSize = 1f;
        public float starDensity = 1.55f;
        public float saturnCount = 1f;
        public float marsCount = 1f;
        public float venusCount = 1f;
        public float moonCount = 4f;
        public float orbitPlanetCount = 6f;
        public float cometCount = 5f;
        public float junkCount = 12f;
        public float alarmGain = 0.58f;
        public float sosGain = 0.6f;
        public float signalGap = 3.3f;
        public float gateFade = 2.5f;
        public float bikeRain = 1f;
        public float localRain = 1f;
        public float localGrey = 0.88f;
        public float localRadius = 0.78f;
        public float localDrops = 65f;
        public float localVolume = 0.23f;
        public float quietDrakeDistance = 16f;
        public float quietDrakeHeight = 5f;
        public float quietDrakeFollow = 4f;
        public float quietDrakeBlend = 1.3f;
        public float quietDrakeAmbience = 0.8f;
        public float quietBoostDistance = 13f;
        public float quietBoostHeight = 4f;
        public float quietBoostAmbience = 0.8f;
        public float quietStarsAmbience = 0.8f;
        public float quietDropAmbience = 0.8f;
        public float quietSkidAmbience = 0.8f;
        public float quietCraneAmbience = 0.8f;
        public float quietWakeAmbience = 0.8f;
        public float introClimb = 7.6f;
        public float introCalm = 12;
        public float introBattle = 20;
        public float introFall = 5;
        public float introEntry = 5.5f;
        public float introTumble = 2;
        public float introShake = 1;
        public float introClouds = 1;
        public float introStreaks = 1;
        public float introStars = 1;
        public float introVeil = 1;

        public float introFoes = 7;
        public float introKills = 4;
        public float introFoeRate = .7f;
        public float introBotRate = 2.4f;
        public float introMother = 1;
        public float introBlast = 1;
        public float introFire = 1;

        public float introPeace = 1.7f;
        public float introWar = 1.5f;
        public float introTragic = 1.8f;
        public float introFadeIn = .8f;
        public float introFadeOut = 1.1f;
        public float introBoom = 1;
        public float introShots = .7f;
        public float introEffects = .8f;
    }

    IEnumerable<Tool> SpaceFlightTools()
    {
        yield return Cfg("Robot Crash", nameof(Tuning.earthStartLift), "Earth camera starting lift", "m", 0f, 12f);
        yield return Cfg("Robot Crash", nameof(Tuning.crownMargin), "Canopy clearance", "m", 0f, 8f);
        yield return Cfg("Robot Crash", nameof(Tuning.burstPower), "Explosion size", "x", 0f, 5f);
        yield return Cfg("Robot Crash", nameof(Tuning.burstGain), "Explosion volume", "x", 0f, 2f);
        yield return Cfg("Robot Crash", nameof(Tuning.burstSpin), "Debris rotation", "x", 0f, 4f);
        yield return Cfg("Robot Crash", nameof(Tuning.burstParts), "Flying parts", "", 6f, 33f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.atlasLevel), "Atlas width: 0=1024, 1=2048, 2=4096", "", 0f, 2f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.orbitSharp), "Planet sharpness", "x", 0f, 2f);
        yield return Cfg("Intro Flight", nameof(Tuning.earthDetail), "Earth surface detail", "x", 0f, 1f);
        yield return Cfg("Intro Flight", nameof(Tuning.orbitSeed), "Space seed (0 = random)", "", 0f, 65535f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.orbitSize), "Object size", "x", 0f, 2f);
        yield return Cfg("Intro Flight", nameof(Tuning.starDensity), "Star density", "x", 0f, 4f);
        yield return Cfg("Intro Flight", nameof(Tuning.saturnCount), "Saturn", "", 0f, 4f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.marsCount), "Mars", "", 0f, 4f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.venusCount), "Venus", "", 0f, 4f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.moonCount), "Moons", "", 0f, 25f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.orbitPlanetCount), "Other planets", "", 0f, 25f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.cometCount), "Comets", "", 0f, 25f, whole: true);
        yield return Cfg("Intro Flight", nameof(Tuning.junkCount), "Space debris", "", 0f, 25f, whole: true);
        yield return Cfg("Intro Sound", nameof(Tuning.alarmGain), "Robot alarm", "x", 0f, 1f);
        yield return Cfg("Intro Sound", nameof(Tuning.sosGain), "Robot SOS", "x", 0f, 1f);
        yield return Cfg("Intro Sound", nameof(Tuning.signalGap), "Time between signals", "s", 2.2f, 12f);
        yield return Cfg("Yard Play", nameof(Tuning.gateFade), "Gate: weather, colour and music blend", "s", 0.1f, 10f);
        yield return Cfg("Yard Play", nameof(Tuning.bikeRain), "City rain on motorcycle", "", 0f, 1f, whole: true);
        yield return Cfg("Yard Play", nameof(Tuning.localRain), "Rain follows the three travellers", "", 0f, 1f, whole: true);
        yield return Cfg("Yard Play", nameof(Tuning.localGrey), "Traveller grading", "x", 0f, 1f);
        yield return Cfg("Yard Play", nameof(Tuning.localRadius), "Rain radius", "m", 0.3f, 1.8f);
        yield return Cfg("Yard Play", nameof(Tuning.localDrops), "Drops per traveller", "", 0f, 220f, whole: true);
        yield return Cfg("Yard Play", nameof(Tuning.localVolume), "Local rain volume", "x", 0f, 1f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDrakeDistance), "Dragon rescue distance", "m", 7f, 34f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDrakeHeight), "Dragon rescue height", "m", 1f, 14f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDrakeFollow), "Dragon rescue follow", "/s", 1f, 12f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDrakeBlend), "Dragon rescue blend", "s", 0.05f, 5f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDrakeAmbience), "Dragon rescue ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietBoostDistance), "Cell to yard distance", "m", 7f, 34f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietBoostHeight), "Cell to yard height", "m", 1f, 14f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietBoostAmbience), "Cell launch ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietStarsAmbience), "Journey ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietDropAmbience), "Descent ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietSkidAmbience), "Impact ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietCraneAmbience), "Crane rescue ambience", "x", 0f, 2f);
        yield return Cfg("Quiet shots", nameof(Tuning.quietWakeAmbience), "Wake ambience", "x", 0f, 2f);
        const string flight = "Intro Flight",
            battle = "Intro Battle",
            sound = "Intro Sound";
        yield return Cfg(flight, nameof(Tuning.introClimb), "Climb lasts", "s", 4, 20);
        yield return Cfg(flight, nameof(Tuning.introCalm), "Calm flight lasts", "s", 3, 40);
        yield return Cfg(flight, nameof(Tuning.introFall), "Fall after the final hit lasts", "s", 2.5f, 15);
        yield return Cfg(flight, nameof(Tuning.introEntry), "Re-entry lasts", "s", 4, 14);
        yield return Cfg(flight, nameof(Tuning.introTumble), "Rolls while falling", "", 0, 5, whole: true);
        yield return Cfg(flight, nameof(Tuning.introShake), "Camera shake", "x", 0, 3);
        yield return Cfg(flight, nameof(Tuning.introClouds), "Clouds while climbing", "x", 0, 2);
        yield return Cfg(flight, nameof(Tuning.introStreaks), "Passing star dust", "x", 0, 2);
        yield return Cfg(flight, nameof(Tuning.introStars), "Star brightness", "x", 0, 2);
        yield return Cfg(flight, nameof(Tuning.introVeil), "White inside the clouds", "x", 0, 1);
        yield return Cfg(battle, nameof(Tuning.introBattle), "Battle lasts", "s", 8, 60);
        yield return Cfg(battle, nameof(Tuning.introFoes), "Alien fighters", "", 1, 14, whole: true);
        yield return Cfg(battle, nameof(Tuning.introKills), "Fighters shot down", "", 0, 13, whole: true);
        yield return Cfg(battle, nameof(Tuning.introFoeRate), "Alien shots per fighter", "/s", .05f, 3);
        yield return Cfg(battle, nameof(Tuning.introBotRate), "Robot shots", "/s", .2f, 8);
        yield return Cfg(battle, nameof(Tuning.introMother), "Mothership size, 0 = none", "x", 0, 2);
        yield return Cfg(battle, nameof(Tuning.introBlast), "Explosion size", "x", 0, 2.5f);
        yield return Cfg(battle, nameof(Tuning.introFire), "Fire and smoke on the plane", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introPeace), "Music: calm flight", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introWar), "Music: battle", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introTragic), "Music: defeat", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introFadeIn), "Music fades in within", "s", .05f, 5);
        yield return Cfg(sound, nameof(Tuning.introFadeOut), "Music fades out within", "s", .05f, 5);
        yield return Cfg(sound, nameof(Tuning.introBoom), "Sonic boom", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introShots), "Shots", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introEffects), "Engines, hits and explosions", "x", 0, 2);
    }
}
