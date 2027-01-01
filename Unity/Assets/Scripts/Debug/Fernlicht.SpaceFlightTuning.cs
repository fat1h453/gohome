using System.Collections.Generic;

// Regler des Vorspanns (Story/Fernlicht.SpaceFlight.cs, Rendering/Fernlicht.SpaceFlight.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float introClimb = 7.6f;
        public float introCalm = 12;
        public float introBattle = 20;
        public float introFall = 3.5f;
        public float introHurt = 1.1f;
        public float introSalute = 1.8f;
        public float introCharge = 2;
        public float introBeam = 1.6f;
        public float introFail = 1.8f;
        public float introRear = 72;
        public float introOverload = 1;
        public float introBeamWidth = .55f;
        public float introBeamGlow = 1;
        public float introBeamFlash = 1;
        public float introBeamShake = 1;
        public float introOverSound = 1;
        public float introBeamSound = 1;
        public float introShutdown = 1;
        public float introEarthSize = 1;
        public float introEarthYaw;
        public float introEarthPitch;
        public float introBioSize = 1;
        public float introBioYaw;
        public float introBioPitch;
        public float introPlanetSpin = 1;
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
        const string flight = "Intro Flight",
            battle = "Intro Battle",
            sound = "Intro Sound";
        yield return Cfg(flight, nameof(Tuning.introClimb), "Climb lasts", "s", 4, 20);
        yield return Cfg(flight, nameof(Tuning.introCalm), "Calm flight lasts", "s", 3, 40);
        yield return Cfg(flight, nameof(Tuning.introFall), "Fall after the robot fails lasts", "s", 2, 15);
        yield return Cfg(flight, nameof(Tuning.introEarthSize), "Earth size", "x", .2f, 2);
        yield return Cfg(flight, nameof(Tuning.introEarthYaw), "Earth shift sideways", "deg", -90, 90);
        yield return Cfg(flight, nameof(Tuning.introEarthPitch), "Earth shift up and down", "deg", -90, 90);
        yield return Cfg(flight, nameof(Tuning.introBioSize), "Biome planet size", "x", .2f, 3);
        yield return Cfg(flight, nameof(Tuning.introBioYaw), "Biome planet shift sideways", "deg", -90, 90);
        yield return Cfg(flight, nameof(Tuning.introBioPitch), "Biome planet shift up and down", "deg", -90, 90);
        yield return Cfg(flight, nameof(Tuning.introPlanetSpin), "Planets turn", "x", 0, 5);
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
        yield return Cfg(battle, nameof(Tuning.introHurt), "Robot reels after the final hit", "s", .2f, 4);
        yield return Cfg(battle, nameof(Tuning.introSalute), "Robot salutes", "s", .8f, 5);
        yield return Cfg(battle, nameof(Tuning.introCharge), "Arm overloads", "s", .8f, 6);
        yield return Cfg(battle, nameof(Tuning.introBeam), "Cannon beam fires", "s", .8f, 5);
        yield return Cfg(battle, nameof(Tuning.introFail), "Robot fails", "s", .5f, 5);
        yield return Cfg(battle, nameof(Tuning.introRear), "Robot rears up", "deg", 0, 85);
        yield return Cfg(battle, nameof(Tuning.introOverload), "Sparks, glow and smoke of the arm", "x", 0, 2);
        yield return Cfg(battle, nameof(Tuning.introBeamWidth), "Beam width", "", .1f, 2);
        yield return Cfg(battle, nameof(Tuning.introBeamGlow), "Beam glow", "x", 0, 2);
        yield return Cfg(battle, nameof(Tuning.introBeamFlash), "Beam flash", "x", 0, 1.5f);
        yield return Cfg(battle, nameof(Tuning.introBeamShake), "Camera shake of the beam", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introPeace), "Music: calm flight", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introWar), "Music: battle", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introTragic), "Music: defeat", "x", 0, 3);
        yield return Cfg(sound, nameof(Tuning.introFadeIn), "Music fades in within", "s", .05f, 5);
        yield return Cfg(sound, nameof(Tuning.introFadeOut), "Music fades out within", "s", .05f, 5);
        yield return Cfg(sound, nameof(Tuning.introBoom), "Sonic boom", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introShots), "Shots", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introEffects), "Engines, hits and explosions", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introOverSound), "Arm overload", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introBeamSound), "Cannon shot", "x", 0, 2);
        yield return Cfg(sound, nameof(Tuning.introShutdown), "Robot shutdown", "x", 0, 2);
    }
}
