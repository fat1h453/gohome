using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Liste aller Einstellwerte des Debug-Menüs. Regler, Speichern, Laden, Zurücksetzen und Presets lesen nur diese Liste.
// Ein neuer Wert braucht ein Feld in Tuning und genau eine Zeile in Tools().
public sealed partial class Fernlicht
{
    class Tool
    {
        public string page; // Seite im Debug-Menü, null = ohne Regler
        public string label; // Name am Regler
        public string unit; // Einheit hinter dem Wert
        public string key; // Speichername
        public string presetKey; // Speichername im eigenen Preset
        public float low; // Bereich des Reglers
        public float high;
        public float standard; // Vorgabe
        public float cozy; // Wert im Preset Cozy
        public float hard; // Wert im Preset Hard
        public bool whole; // ganze Zahl
        public bool live; // ändert sich im Spiel von selbst, zum Beispiel Lebenspunkte
        public bool shared; // steht auch in den Optionen und wird sofort gespeichert
        public AnimalTuning animal; // Tierart der Seite Animals
        public Func<float> get;
        public Action<float> set;
        public float saved; // gespeicherter Wert, bei live der Wert vor der Änderung
        public bool touched; // live: im Debug-Menü geändert
        public bool loaded; // saved ist gültig

        /// <summary>Der Wert weicht vom gespeicherten ab und gilt nur bis zum Beenden.</summary>
        public bool Changed => !shared && (!live || touched) && get() != saved;
    }

    const string PageWorld = "World",
        PagePlayer = "Player",
        PageSkills = "Skills",
        PageCombat = "Combat",
        PageGuard = "Inuit",
        PageWildlife = "Wildlife",
        PageAnimals = "Animals",
        PageClimate = "Climate",
        PageWeather = "Weather",
        PageDay = "Day / night",
        PageCamera = "Camera",
        PageDistance = "Distance",
        PageAudio = "Audio",
        PageQuest = "Quest",
        PageActions = "Actions",
        PageRespawn = "Respawn Item",
        PageTexts = "Texts";

    Tool[] tools;

    /// <summary>Alle Einstellwerte. Die Vorgabe eines cfg-Werts ist seine Vorbelegung in Tuning.</summary>
    Tool[] Tools()
    {
        if (tools != null)
            return tools;
        var list = new List<Tool>
        {
            // Seite, Feld, Name, Einheit, kleinster und größter Wert, wahlweise Werte für Cozy und Hard
            Cfg(PageWorld, nameof(Tuning.timeScale), "Simulation speed", "x", .05f, 3),
            Own(
                PageDistance,
                "fireViewDistance",
                "Station visibility",
                "m",
                5,
                10000,
                2000,
                () => fireViewDistance,
                v => fireViewDistance = v
            ),
            Own(
                PagePlayer,
                "life",
                "Health",
                "HP",
                1,
                400,
                100,
                () => life,
                v => life = v,
                live: true
            ),
            Own(
                PagePlayer,
                "water",
                "Water",
                "",
                0,
                100,
                100,
                () => water,
                v => water = v,
                live: true
            ),
            Own(
                PagePlayer,
                "heat",
                "Body heat",
                "",
                0,
                100,
                0,
                () => heat,
                v => heat = v,
                live: true
            ),
            Own(
                PagePlayer,
                "invul",
                "Immunity",
                "s",
                0,
                120,
                0,
                () => invul,
                v => invul = v,
                live: true
            ),
            Own(
                PagePlayer,
                "walkSpeed",
                "Walk speed",
                "m/s",
                1.5f,
                8,
                2,
                () => walkSpeed,
                v => walkSpeed = v
            ),
            Own(
                PagePlayer,
                "sprintSpeed",
                "Sprint speed",
                "m/s",
                3,
                15,
                4,
                () => sprintSpeed,
                v => sprintSpeed = v
            ),
            Cfg(PagePlayer, nameof(Tuning.sprintGate), "Sprint pose from", "m/s", 1.5f, 15),
            Cfg(PagePlayer, nameof(Tuning.sneakSpeed), "Sneaking", "m/s", .3f, 5),
            Cfg(PagePlayer, nameof(Tuning.jumpForce), "Jump impulse", "m/s", 2, 15),
            Cfg(PagePlayer, nameof(Tuning.gravity), "Gravity", "m/s²", 5, 45),
            Cfg(PagePlayer, nameof(Tuning.accel), "Acceleration", "m/s²", 1, 45),
            Cfg(PagePlayer, nameof(Tuning.wetSpeed), "Speed in water", "x", .2f, 2),
            Cfg(PagePlayer, nameof(Tuning.aimSpeed), "Speed while aiming", "x", .1f, 1),
            Cfg(PagePlayer, nameof(Tuning.grappleSpeed), "Grapple travel", "x", .25f, 3),
            Cfg(PagePlayer, nameof(Tuning.grappleRange), "Grapple range", "m", 10, 80),
            Cfg(PagePlayer, nameof(Tuning.cadence), "Gait frequency", "x", .5f, 2),
            Skill(
                "hpSkillLevel",
                "Health level",
                "",
                1,
                30,
                1,
                () => hpSkillLevel,
                v => hpSkillLevel = Mathf.RoundToInt(v),
                whole: true,
                live: true
            ),
            Skill(
                "hpSkillMaxLevel",
                "Health level cap",
                "",
                1,
                30,
                10,
                () => hpSkillMaxLevel,
                v => hpSkillMaxLevel = Mathf.RoundToInt(v),
                whole: true
            ),
            Skill(
                "hpSkillBaseSeconds",
                "Healing for first level",
                "HP",
                1,
                600,
                50,
                () => hpSkillBaseSeconds,
                v => hpSkillBaseSeconds = v
            ),
            Skill(
                "hpSkillRequirementMultiplier",
                "Healing factor per level",
                "x",
                1,
                3,
                3,
                () => hpSkillRequirementMultiplier,
                v => hpSkillRequirementMultiplier = v
            ),
            Skill(
                "hpPerLevel",
                "Health per level",
                "HP",
                1,
                100,
                10,
                () => hpPerLevel,
                v => hpPerLevel = v
            ),
            Skill(
                "hpYellowThreshold",
                "Orb turns yellow below",
                "",
                .05f,
                .95f,
                .5f,
                () => hpYellowThreshold,
                v => hpYellowThreshold = v
            ),
            Skill(
                "hpRedThreshold",
                "Orb turns red below",
                "",
                .01f,
                .8f,
                .2f,
                () => hpRedThreshold,
                v => hpRedThreshold = v
            ),
            Skill(
                "sprintSkillLevel",
                "Sprint level",
                "",
                1,
                30,
                1,
                () => sprintSkillLevel,
                v => sprintSkillLevel = Mathf.RoundToInt(v),
                whole: true,
                live: true
            ),
            Skill(
                "sprintSkillMaxLevel",
                "Sprint level cap",
                "",
                1,
                30,
                10,
                () => sprintSkillMaxLevel,
                v => sprintSkillMaxLevel = Mathf.RoundToInt(v),
                whole: true
            ),
            Skill(
                "sprintSkillBaseSeconds",
                "Sprinting for first level",
                "s",
                10,
                600,
                20,
                () => sprintSkillBaseSeconds,
                v => sprintSkillBaseSeconds = v
            ),
            Skill(
                "sprintSkillRequirementMultiplier",
                "Sprint time per level",
                "x",
                1,
                3,
                3,
                () => sprintSkillRequirementMultiplier,
                v => sprintSkillRequirementMultiplier = v
            ),
            Skill(
                "sprintSkillSpeedMultiplier",
                "Speed per sprint level",
                "x",
                1,
                2.5f,
                1.1f,
                () => sprintSkillSpeedMultiplier,
                v => sprintSkillSpeedMultiplier = v
            ),
            Cfg(PageSkills, nameof(Tuning.xp), "Training rate", "x", 0, 25),
            Cfg(PageSkills, nameof(Tuning.notice), "Level arrow duration", "s", 1, 12),
            Cfg(PageSkills, nameof(Tuning.arrow), "Level arrow size", "x", .6f, 2),
            Cfg(PageSkills, nameof(Tuning.projection), "Hologram speed", "x", .2f, 2),
            Own(
                PageCombat,
                "attackSpeed",
                "Attack speed",
                "x",
                .5f,
                3,
                1,
                () => attackSpeed,
                v => attackSpeed = v
            ),
            Cfg(PageCombat, nameof(Tuning.damage), "Damage taken", "x", 0, 4, .5f, 1.5f),
            Cfg(PageCombat, nameof(Tuning.grace), "Immunity after a hit", "s", .05f, 5, 1.4f, .7f),
            Cfg(
                PageCombat,
                nameof(Tuning.snowballPower),
                "Snowball damage",
                "HP",
                .1f,
                20,
                4,
                2.5f
            ),
            Cfg(PageCombat, nameof(Tuning.snowballFireRate), "Snowballs per second", "/s", .5f, 10),
            Cfg(PageCombat, nameof(Tuning.snowballSpeed), "Snowball flight speed", "m/s", 5, 80),
            Cfg(PageCombat, nameof(Tuning.beamRange), "Snowball range", "m", 5, 100),
            Cfg(PageCombat, nameof(Tuning.punchPower), "Punch damage", "HP", .2f, 12),
            Cfg(PageCombat, nameof(Tuning.punchReach), "Melee reach", "m", 1, 6),
            Cfg(PageCombat, nameof(Tuning.animalDamage), "Animal damage", "x", 0, 4),
            Cfg(
                PageCombat,
                nameof(Tuning.nightDamageMultiplier),
                "Animal damage at night",
                "x",
                1,
                5,
                1.2f,
                2
            ),
            Cfg(PageCombat, nameof(Tuning.armor), "Animal armor at night", "x", 0, 3, .4f, .9f),
            Cfg(PageCombat, nameof(Tuning.bite), "Animal hit range", "m", 1, 5),
            Cfg(null, nameof(Tuning.laserPower), "Former beam damage", "HP", 0, 20),
            Cfg(null, nameof(Tuning.aimRadius), "Former beam tolerance", "m", .1f, 3),
            Cfg(PageGuard, nameof(Tuning.guardEnabled), "Defends the camp", "", 0, 1, whole: true),
            Cfg(PageGuard, nameof(Tuning.guardRadius), "Detection radius", "m", 2, 55),
            Cfg(PageGuard, nameof(Tuning.guardInterval), "Shot interval", "s", .16f, 3),
            Cfg(
                PageGuard,
                nameof(Tuning.guardDamage),
                "Snowball damage",
                "HP",
                .3f,
                15,
                2.5f,
                1.4f
            ),
            Cfg(PageGuard, nameof(Tuning.guardTurn), "Aim response", "x", 2, 30),
            Cfg(PageWildlife, nameof(Tuning.aggro), "Alert radius", "x", .1f, 4, .75f, 1.3f),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightSense),
                "Alertness at night",
                "x",
                .5f,
                3,
                1,
                1.6f
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightRespawn),
                "Respawn rate at night",
                "x",
                .2f,
                4,
                1.2f,
                2
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.threatHint),
                "Danger glow at the screen edge",
                "x",
                0,
                2
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightRush),
                "Extra speed at night",
                "x",
                0,
                2,
                .12f,
                .34f
            ),
            Cfg(PageWildlife, nameof(Tuning.patrol), "Patrol speed", "x", 0, 3),
            Cfg(PageWildlife, nameof(Tuning.chase), "Pursuit speed", "x", 0, 3, .9f, 1.12f),
            Cfg(PageWildlife, nameof(Tuning.turnRate), "Steering", "x", .1f, 3),
            Cfg(PageWildlife, nameof(Tuning.animalCadence), "Animal gait rate", "x", .25f, 2),
            Cfg(PageWildlife, nameof(Tuning.respawnTime), "Respawn after", "s", 4, 240, 60, 20),
            Cfg(PageWildlife, nameof(Tuning.apeSpeed), "Gorilla speed", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.wolfSpeed), "Wolf speed", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.swarmSpeed), "Crab rush", "m/s", 1, 20),
            Cfg(PageWildlife, nameof(Tuning.crabSpeed), "Crab speed with glove", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.crabPack), "Crabs attacking at once", "", 1, 8, 2, 5),
            Cfg(PageWildlife, nameof(Tuning.crabRing), "Distance of waiting crabs", "m", 2, 12),
            Cfg(PageWildlife, nameof(Tuning.sneakSense), "Alert radius while sneaking", "m", 0, 15),
            Cfg(PageWildlife, nameof(Tuning.nightWindup), "Attack windup at night", "x", .2f, 2),
            Cfg(PageWildlife, nameof(Tuning.nightPause), "Attack pause at night", "x", .2f, 2),
            Cfg(PageWildlife, nameof(Tuning.stingReach), "Bee sting reach", "m", .3f, 4),
            Cfg(PageWildlife, nameof(Tuning.stingPause), "Bee sting pause", "s", .3f, 10),
            Cfg(
                PageWildlife,
                nameof(Tuning.smallNight),
                "Birds and fish attack from",
                "night",
                0,
                1
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.birdInterval),
                "Time between bird dives",
                "s",
                1,
                120,
                24,
                9
            ),
            Cfg(PageWildlife, nameof(Tuning.birdWarning), "Bird warning time", "s", .2f, 4),
            Cfg(PageWildlife, nameof(Tuning.birdSpeed), "Bird dive speed", "m/s", 3, 25),
            Cfg(PageWildlife, nameof(Tuning.fishReach), "Fish bite reach", "m", .3f, 5),
            Cfg(PageWildlife, nameof(Tuning.fishWarning), "Fish warning time", "s", .1f, 3),
            Cfg(PageWildlife, nameof(Tuning.fishPause), "Fish bite pause", "s", .5f, 30),
            Cfg(PageWildlife, nameof(Tuning.vision), "Bee sight range", "m", 2, 30),
            Cfg(PageWildlife, nameof(Tuning.cone), "Bee view threshold", "", -.95f, .99f),
            Cfg(PageWildlife, nameof(Tuning.hearing), "Bee hearing", "x", 0, 2),
            Cfg(PageWildlife, nameof(Tuning.escapeTime), "Bee escape time", "s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.fishing), "Fishing reach", "m", 2, 14),
            Cfg(
                PageClimate,
                nameof(Tuning.canisterRate),
                "Breathing canister frequency",
                "x",
                0,
                MostStations,
                1.5f,
                .75f
            ),
            Cfg(PageClimate, nameof(Tuning.exposure), "Climate damage", "x", 0, 4, .5f, 1.5f),
            Cfg(PageClimate, nameof(Tuning.jungle), "Jungle drain", "HP/s", 0, 4),
            Cfg(PageClimate, nameof(Tuning.autumn), "Autumn drain", "HP/s", 0, 4),
            Cfg(PageClimate, nameof(Tuning.desert), "Desert drain", "HP/s", 0, 10),
            Cfg(PageClimate, nameof(Tuning.frost), "Cold drain", "HP/s", 0, 15),
            Cfg(PageClimate, nameof(Tuning.insulated), "Cold drain with suit", "HP/s", 0, 5),
            Cfg(PageClimate, nameof(Tuning.heating), "Heating up", "/s", 0, 25),
            Cfg(PageClimate, nameof(Tuning.cooling), "Cooling down", "/s", 0, 25),
            Cfg(PageClimate, nameof(Tuning.thirst), "Thirst", "x", 0, 4, .6f, 1.4f),
            Cfg(PageClimate, nameof(Tuning.hydration), "Drinking", "/s", 0, 25),
            Cfg(PageClimate, nameof(Tuning.healing), "Station healing", "HP/s", 0, 50, 18, 9),
            Cfg(PageClimate, nameof(Tuning.healArea), "Station radius", "m", 1, 12),
            Cfg(PageWeather, nameof(Tuning.weather), "Particle density", "x", 0, 2),
            Cfg(PageWeather, nameof(Tuning.wind), "Wind overall", "x", 0, 3),
            Cfg(PageWeather, nameof(Tuning.snowWind), "Blizzard wind", "m/s", 0, 38),
            Cfg(PageWeather, nameof(Tuning.sandWind), "Desert wind", "m/s", 0, 30),
            Cfg(PageWeather, nameof(Tuning.rainWind), "Water wind", "m/s", 0, 30),
            Cfg(PageWeather, nameof(Tuning.leafWind), "Leaf wind", "m/s", 0, 20),
            Cfg(PageWeather, nameof(Tuning.lightning), "Lightning", "x", 0, 3),
            Own(
                PageDay,
                "dayPhase",
                "Time of day",
                "",
                0,
                1,
                0,
                () => dayPhase,
                v => dayPhase = v,
                live: true
            ),
            Own(
                PageDay,
                "dayCycleSeconds",
                "Day length",
                "s",
                60,
                1800,
                1200,
                () => dayCycleSeconds,
                v => dayCycleSeconds = v
            ),
            Own(
                null,
                "dayMode",
                "Day mode",
                "",
                0,
                2,
                0,
                () => dayMode,
                v => dayMode = Mathf.RoundToInt(v),
                presetKey: "aurora.mode"
            ),
            Cfg(PageDistance, nameof(Tuning.lodDetail), "Detailed models up to", "m", 5, 400),
            Cfg(PageDistance, nameof(Tuning.seeProps), "Trees, rocks, plants up to", "m", 20, 500),
            Cfg(PageDistance, nameof(Tuning.seeGrass), "Grass up to", "m", 10, 300),
            Cfg(PageDistance, nameof(Tuning.seeLand), "Terrain up to", "m", 60, 1000),
            Cfg(PageDistance, nameof(Tuning.seeSky), "Clouds and mountains up to", "m", 50, 1000),
            Cfg(PageDistance, nameof(Tuning.seeDecor), "Decoration distance", "x", .2f, 6),
            Cfg(PageDistance, nameof(Tuning.decorLimit), "Decoration pieces at once", "", 4, 200),
            Cfg(PageDistance, nameof(Tuning.seeEffects), "Small effects up to", "m", 5, 150),
            Cfg(PageDistance, nameof(Tuning.seeAnimals), "Animals up to", "m", 10, 300),
            Cfg(PageDistance, nameof(Tuning.seeEyes), "Glowing eyes up to", "m", 5, 150),
            Cfg(PageDistance, nameof(Tuning.seePeople), "Characters up to", "m", 20, 500),
            Cfg(PageDistance, nameof(Tuning.seeLamps), "Lamp light up to", "m", 5, 150),
            Cfg(PageDistance, nameof(Tuning.seeShadow), "Shadows up to", "m", 5, 50),
            Cfg(PageDistance, nameof(Tuning.lodShadow), "Detailed shadows up to", "m", 0, 50),
            Cfg(PageDistance, nameof(Tuning.fog), "Fog density", "x", 0, 3),
            Cfg(PageCamera, nameof(Tuning.sensitivity), "Look sensitivity", "x", .1f, 4),
            Cfg(PageCamera, nameof(Tuning.baseFov), "Field of view", "°", 40, 95),
            Cfg(PageCamera, nameof(Tuning.scope), "Narrower while aiming", "°", 0, 26),
            Cfg(PageCamera, nameof(Tuning.distance), "Follow distance", "m", 2.5f, 9),
            Cfg(PageCamera, nameof(Tuning.shoulderOffset), "Shoulder offset", "m", -1.6f, 1.6f),
            Cfg(PageCamera, nameof(Tuning.shakeScale), "Camera shake", "x", 0, 3),
            Cfg(PageCamera, nameof(Tuning.bob), "Head bob", "m", 0, .04f),
            Cfg(PageCamera, nameof(Tuning.rollScale), "Turn roll", "x", 0, 2),
            Cfg(PageCamera, nameof(Tuning.kickScale), "Throw motion", "x", 0, .5f),
            Cfg(
                PageTexts,
                nameof(Tuning.commentBubbles),
                "Show spoken comments",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageRespawn,
                nameof(Tuning.starChance),
                "Drop chance per enemy",
                "%",
                0,
                100,
                20,
                7
            ),
            Cfg(PageRespawn, nameof(Tuning.starCarrySize), "Size while carried", "m", .1f, 1),
            Cfg(PageRespawn, nameof(Tuning.starPlacedSize), "Size when placed", "m", .3f, 4),
            Cfg(PageRespawn, nameof(Tuning.starSense), "Player detection radius", "m", 0, 60),
            Cfg(PageRespawn, nameof(Tuning.starFaceRadius), "Turn to player radius", "m", 0, 60),
            Cfg(PageRespawn, nameof(Tuning.starWaveRadius), "Wave radius", "m", 0, 60),
            Cfg(PageRespawn, nameof(Tuning.starSpin), "Pinwheel speed", "/s", 0, 4),
            Cfg(PageRespawn, nameof(Tuning.starPropeller), "Propeller speed", "/s", 0, 15),
            Cfg(PageRespawn, nameof(Tuning.starHover), "Hover height", "m", 0, 2),
            Cfg(PageRespawn, nameof(Tuning.starSide), "Carried: to the right", "m", -1.5f, 1.5f),
            Cfg(PageRespawn, nameof(Tuning.starBack), "Carried: behind", "m", 0, 2),
            Cfg(PageRespawn, nameof(Tuning.starHeight), "Carried: height", "m", .3f, 3),
            Cfg(PageRespawn, nameof(Tuning.starFlight), "Rescue flight speed", "m/s", 10, 120),
            Volume("master", "Master", () => master, v => master = v),
            Volume("music", "Music", () => music, v => music = v),
            Volume("nature", "Ambience", () => nature, v => nature = v),
            Volume("bodySounds", "Character", () => bodySounds, v => bodySounds = v),
            Volume("effects", "Effects", () => effects, v => effects = v),
        };
        foreach (AnimalTuning animal in animalTunings)
        {
            AnimalTuning a = animal;
            list.Add(
                Beast(
                    a,
                    "damage",
                    a.id == "wasp" ? "Rocket damage" : "Damage",
                    "HP",
                    0,
                    100,
                    a.defaultDamage,
                    () => a.damage,
                    v => a.damage = v
                )
            );
            list.Add(
                Beast(
                    a,
                    "nightDamage",
                    "Damage at night",
                    "x",
                    0,
                    8,
                    1.55f,
                    () => a.nightDamage,
                    v => a.nightDamage = v
                )
            );
            list.Add(
                Beast(a, "hp", "Health", "HP", .1f, 100, a.defaultHp, () => a.hp, v => a.hp = v)
            );
            list.Add(
                Beast(
                    a,
                    "nightHp",
                    "Health at night",
                    "x",
                    .1f,
                    8,
                    1,
                    () => a.nightHp,
                    v => a.nightHp = v
                )
            );
            AddBehaviour(list, a);
            AddSpecials(list, a);
        }
        return tools = list.ToArray();
    }

    /// <summary>Verhaltenswerte einer Tierart. Biene und Fische haben kein Angriffsverhalten aus der Artentabelle.</summary>
    static void AddBehaviour(List<Tool> list, AnimalTuning animal)
    {
        if (
            !speciesTable.TryGetValue(animal.id, out Species now)
            || now.kind == KindFish
            || !standardSpecies.TryGetValue(animal.id, out Species standard)
        )
            return;
        void Add(string field, string label, string unit, float low, float high)
        {
            FieldInfo info = typeof(Species).GetField(field);
            list.Add(
                Beast(
                    animal,
                    field,
                    label,
                    unit,
                    low,
                    high,
                    (float)info.GetValue(standard),
                    () => (float)info.GetValue(now),
                    v => info.SetValue(now, v)
                )
            );
        }
        // Gorilla, Wolf und Krabbe: Tempo bei der Verfolgung auf der Seite Wildlife
        if (now.kind != KindGorilla && now.kind != KindWolf && now.kind != KindCrab)
            Add(nameof(Species.speed), "Pursuit speed", "m/s", 0, 15);
        Add(nameof(Species.stroll), "Patrol speed", "m/s", 0, 8);
        Add(nameof(Species.sense), "Alert radius", "m", 0, 40);
        if (standard.daySense >= 0)
            Add(nameof(Species.daySense), "Alert radius by day", "m", 0, 40);
        if (standard.leash > 0)
            Add(nameof(Species.leash), "Territory radius", "m", 1, 80);
        if (now.kind == KindWasp)
            Add(nameof(Species.strike), "Firing range", "m", 2, 30);
        else
        {
            Add(nameof(Species.strike), "Attack distance", "m", .5f, 8);
            Add(nameof(Species.reach), "Extra reach", "m", 0, 4);
        }
        Add(nameof(Species.windup), "Attack windup", "s", .1f, 3);
        Add(nameof(Species.cooldown), "Attack pause", "s", .2f, 10);
        Add(nameof(Species.turn), "Turning", "x", .5f, 20);
    }

    /// <summary>Werte, die es nur bei einer Tierart gibt: Raketen, Flammen und Chromteile.</summary>
    void AddSpecials(List<Tool> list, AnimalTuning animal)
    {
        void Add(
            string field,
            string label,
            string unit,
            float low,
            float high,
            float cozy = float.NaN,
            float hard = float.NaN,
            bool whole = false
        )
        {
            Tool tool = Cfg(PageAnimals, field, label, unit, low, high, cozy, hard, whole);
            tool.animal = animal;
            list.Add(tool);
        }
        if (animal.id == "wasp")
        {
            Add(nameof(Tuning.waspHeight), "Flight height", "m", .8f, 6);
            Add(nameof(Tuning.waspDistance), "Keeps distance", "m", 1.5f, 15);
            Add(nameof(Tuning.waspSalvo), "Rockets per attack", "", 1, 6, 1, 3, true);
            Add(nameof(Tuning.waspRocketSpeed), "Rocket speed", "m/s", 2, 25, 7, 11.5f);
            Add(nameof(Tuning.waspRocketSteer), "Rocket steering", "rad/s", 0, 4, .15f, .7f);
            Add(nameof(Tuning.waspRocketRange), "Rocket range", "m", 5, 50);
            Add(nameof(Tuning.waspBlast), "Blast radius", "m", 0, 4);
            Add(nameof(Tuning.waspRocketSize), "Rocket size", "x", .5f, 4);
            Add(nameof(Tuning.waspJetSize), "Jet flame size", "x", 0, 3);
        }
        else if (animal.id == "bear")
        {
            Add(nameof(Tuning.bearFlameDamage), "Fire damage", "HP", 0, 60, 5, 12);
            Add(nameof(Tuning.bearBurnTime), "Burning time", "s", .2f, 10);
            Add(nameof(Tuning.bearFlameSize), "Flame size", "x", 0, 3);
            Add(nameof(Tuning.bearKnuckleSize), "Knuckle duster size", "x", .5f, 2);
        }
        else if (animal.id == "brownBear")
            Add(nameof(Tuning.brownShoeSize), "Shoe size", "x", .5f, 2);
    }

    static readonly Tuning standardTuning = new Tuning(); // unveränderte Vorgaben

    /// <summary>Wert aus Tuning.</summary>
    Tool Cfg(
        string page,
        string field,
        string label,
        string unit,
        float low,
        float high,
        float cozy = float.NaN,
        float hard = float.NaN,
        bool whole = false
    )
    {
        FieldInfo info = typeof(Tuning).GetField(field);
        Tool tool = Own(
            page,
            "cfg." + field,
            label,
            unit,
            low,
            high,
            (float)info.GetValue(standardTuning),
            () => (float)info.GetValue(cfg),
            v => info.SetValue(cfg, v)
        );
        tool.whole = whole;
        if (!float.IsNaN(cozy))
            tool.cozy = cozy;
        if (!float.IsNaN(hard))
            tool.hard = hard;
        return tool;
    }

    /// <summary>Wert aus einem eigenen Feld des Spiels.</summary>
    static Tool Own(
        string page,
        string id,
        string label,
        string unit,
        float low,
        float high,
        float standard,
        Func<float> get,
        Action<float> set,
        bool live = false,
        string presetKey = null
    ) =>
        new Tool
        {
            page = page,
            label = label,
            unit = unit,
            key = "solstice." + id,
            presetKey = presetKey ?? "aurora." + id,
            low = low,
            high = high,
            standard = standard,
            cozy = standard,
            hard = standard,
            get = get,
            set = set,
            live = live,
        };

    /// <summary>Wert der Fertigkeiten, gespeichert unter fernlicht.*.</summary>
    static Tool Skill(
        string id,
        string label,
        string unit,
        float low,
        float high,
        float standard,
        Func<float> get,
        Action<float> set,
        bool whole = false,
        bool live = false
    )
    {
        Tool tool = Own(PageSkills, id, label, unit, low, high, standard, get, set, live);
        tool.key = "fernlicht." + id;
        tool.whole = whole;
        return tool;
    }

    /// <summary>Lautstärke, auch in den Optionen einstellbar.</summary>
    static Tool Volume(string id, string label, Func<float> get, Action<float> set)
    {
        Tool tool = Own(PageAudio, id, label, "", 0, 1, 1, get, set);
        tool.key = "fernlicht." + id;
        tool.shared = true;
        return tool;
    }

    /// <summary>Wert einer Tierart.</summary>
    static Tool Beast(
        AnimalTuning animal,
        string id,
        string label,
        string unit,
        float low,
        float high,
        float standard,
        Func<float> get,
        Action<float> set
    )
    {
        Tool tool = Own(
            PageAnimals,
            "cfg.animal." + animal.id + "." + id,
            label,
            unit,
            low,
            high,
            standard,
            get,
            set
        );
        tool.animal = animal;
        return tool;
    }

    /// <summary>Alle Einstellwerte in der Reihenfolge von ToolNames.</summary>
    float[] ToolValues() => Array.ConvertAll(Tools(), tool => tool.get());

    /// <summary>Speichernamen der Einstellwerte.</summary>
    string[] ToolNames() => Array.ConvertAll(Tools(), tool => tool.key);

    /// <summary>Gespeicherter Wert, ersatzweise die Vorgabe. Laufende Werte behalten ihren Stand.</summary>
    static float ReadTool(Tool tool)
    {
        float standard = tool.live && !tool.whole || tool.shared ? tool.get() : tool.standard;
        // Fertigkeitsstufen liegen als ganze Zahl im Speicher
        if (tool.page == PageSkills && tool.whole)
            return Mathf.Clamp(
                PlayerPrefs.GetInt(tool.key, Mathf.RoundToInt(standard)),
                tool.low,
                tool.high
            );
        float value = PlayerPrefs.GetFloat(tool.key, standard);
        return tool.page == PageSkills ? Mathf.Clamp(value, tool.low, tool.high) : value;
    }

    static void WriteTool(Tool tool)
    {
        if (tool.page == PageSkills && tool.whole)
            PlayerPrefs.SetInt(tool.key, Mathf.RoundToInt(tool.get()));
        else
            PlayerPrefs.SetFloat(tool.key, tool.get());
    }

    /// <summary>Ändert einen Wert sofort, aber zunächst nur bis zum Beenden.</summary>
    void ChangeTool(Tool tool, float value)
    {
        PutTool(tool, value);
        SettleTools();
    }

    /// <summary>Setzt einen Wert. Nach dem letzten von mehreren muss SettleTools folgen.</summary>
    static void PutTool(Tool tool, float value)
    {
        if (tool.whole)
            value = Mathf.Round(value);
        if (tool.live && !tool.touched)
        {
            tool.saved = tool.get();
            tool.touched = true;
        }
        tool.set(value);
        if (tool.shared)
            WriteTool(tool);
    }

    /// <summary>Hält voneinander abhängige Werte stimmig.</summary>
    void SettleTools()
    {
        sprintSpeed = Max(walkSpeed, sprintSpeed);
        hpSkillLevel = Mathf.Clamp(hpSkillLevel, 1, hpSkillMaxLevel);
        sprintSkillLevel = Mathf.Clamp(sprintSkillLevel, 1, sprintSkillMaxLevel);
        if (sprintSkillLevel >= sprintSkillMaxLevel)
            sprintSkillProgress = 0;
        maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
        life = Min(life, maxLife);
        ApplyMix();
    }

    int ChangedTools()
    {
        int count = 0;
        foreach (Tool tool in Tools())
            if (tool.Changed)
                count++;
        return count;
    }

    /// <summary>Speichert alle temporären Änderungen.</summary>
    void KeepTools()
    {
        foreach (Tool tool in Tools())
            if (tool.Changed)
            {
                WriteTool(tool);
                tool.saved = tool.get();
                tool.touched = false;
            }
        PlayerPrefs.Save();
    }

    /// <summary>Nimmt alle temporären Änderungen zurück.</summary>
    void DiscardTools()
    {
        foreach (Tool tool in Tools())
            if (tool.Changed)
            {
                tool.set(tool.saved);
                tool.touched = false;
            }
        SettleTools();
    }

    /// <summary>Setzt alle Regler einer Seite auf die Vorgabe, bei den Tieren nur die gewählte Art.</summary>
    void ResetTools(string page, AnimalTuning animal)
    {
        foreach (Tool tool in Tools())
            if (tool.page == page && (tool.animal == null || tool.animal == animal))
                PutTool(
                    tool,
                    page == PagePlayer && tool.key == "solstice.life" ? maxLife : tool.standard
                );
        SettleTools();
    }

    /// <summary>Speichert (true) oder lädt (false) das eigene Preset unter den aurora-Schlüsseln.</summary>
    void Preset(bool store)
    {
        foreach (Tool tool in Tools())
        {
            bool mode = tool.presetKey == "aurora.mode"; // liegt seit jeher als ganze Zahl im Speicher
            if (store && mode)
                PlayerPrefs.SetInt(tool.presetKey, dayMode);
            else if (store)
                PlayerPrefs.SetFloat(tool.presetKey, tool.get());
            else if (PlayerPrefs.HasKey(tool.presetKey))
                PutTool(
                    tool,
                    mode
                        ? PlayerPrefs.GetInt(tool.presetKey, dayMode)
                        : PlayerPrefs.GetFloat(tool.presetKey, tool.get())
                );
        }
        if (store)
            PlayerPrefs.Save();
        else
            SettleTools();
    }

    /// <summary>Eingebaute Schwierigkeit: 0 Cozy, 1 Standard, 2 Hard. Kamera, Ton und laufende Werte bleiben.</summary>
    void BuiltInPreset(int level)
    {
        foreach (Tool tool in Tools())
            if (!tool.live && !tool.shared && tool.page != PageCamera)
                PutTool(tool, level == 0 ? tool.cozy : (level == 1 ? tool.standard : tool.hard));
        SettleTools();
    }

    /// <summary>Öffnet das Debug-Menü und hält das Spiel an.</summary>
    void OpenTools()
    {
        debugResumeState = state;
        debugOpen = true;
        state = StatePaused;
        Lock(false);
    }

    /// <summary>Schließt das Debug-Menü. Laufende Werte gehören danach wieder dem Spiel.</summary>
    void CloseTools()
    {
        foreach (Tool tool in Tools())
            tool.touched = false;
        PlayerPrefs.Save();
        debugOpen = false;
        state = debugResumeState;
        Lock(state == StatePlaying);
        Sound("uiBack", .5f);
    }
}
