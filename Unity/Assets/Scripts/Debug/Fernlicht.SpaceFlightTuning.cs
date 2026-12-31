using System.Collections.Generic;

// Regler des Vorspanns (Story/Fernlicht.SpaceFlight.cs, Rendering/Fernlicht.SpaceFlight.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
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
