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
        public string group; // Kategorie der Seite Texts, null = immer zu sehen
        public Func<float> get;
        public Action<float> set;
        public float saved; // gespeicherter Wert, bei live der Wert vor der Änderung
        public bool touched; // live: im Debug-Menü geändert
        public bool loaded; // saved ist gültig

        /// <summary>Der Wert weicht vom gespeicherten ab.</summary>
        public bool Changed => !shared && (!live || touched) && get() != saved;

        /// <summary>Stufe der Spielfigur: gehört zum Spielstand und wird nur am Terminal gespeichert.</summary>
        public bool Progress => page == PageSkills && live;
    }

    const string PageWorld = "World",
        PagePlayer = "Player",
        PageCharacter = "Character",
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
        PageGlow = "Glow",
        PageAudio = "Audio",
        PageQuest = "Quest",
        PageActions = "Actions",
        PageRespawn = "Respawn Item",
        PageGear = "Gear",
        PageJungle = "Jungle",
        PageTexts = "Texts",
        PageTerminal = "Terminal",
        PageMenus = "Menus",
        PageHologram = "Hologram",
        PageCanisters = "Breathing Canisters",
        PageAntenna = "Antenna / Dragon",
        PageKnights = "Knights",
        PageElves = "Elves",
        PageCastle = "Castle Fight",
        PageDuel = "Dragon Duel",
        PageSea = "Water Planet",
        PageShip = "Pirate Ship",
        PageApes = "Gorilla Planet",
        PagePrison = "Diamond Quest",
        PageShield = "Troll / Shield";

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
                PageCanisters,
                "fireViewDistance",
                "Visible up to",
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
            Cfg(PagePlayer, nameof(Tuning.cadence), "Gait frequency", "x", .5f, 2),
            Cfg(PageCharacter, nameof(Tuning.faceScars), "Face: scars after the crash", "", 0, 3, whole: true),
            Cfg(PageCharacter, nameof(Tuning.faceDirt), "Face: dirt after the crash", "", 0, 3, whole: true),
            Cfg(PageCharacter, nameof(Tuning.faceHurt), "Face: hurt below", "x HP", 0, 1),
            Cfg(PageCharacter, nameof(Tuning.faceWounded), "Face: wounded below", "x HP", 0, 1),
            Cfg(PageCharacter, nameof(Tuning.faceCritical), "Face: critical below", "x HP", 0, 1),
            Cfg(
                PageCharacter,
                nameof(Tuning.facePreview),
                "Face: hold (0 = by HP)",
                "",
                0,
                4,
                whole: true
            ),
            Cfg(PageCharacter, nameof(Tuning.ledGlow), "Belt LEDs: brightness", "x", 0, 2),
            Cfg(PageCharacter, nameof(Tuning.ledFlicker), "Belt LEDs: flicker speed", "x", 0, 4),
            Cfg(
                PageCharacter,
                nameof(Tuning.ledWorking),
                "Belt LEDs: still working",
                "",
                0,
                5,
                whole: true
            ),
            Cfg(PageCharacter, nameof(Tuning.chestGauge), "Chest HP gauge size", "x", 0, 1.6f),
            Cfg(PageCharacter, nameof(Tuning.antennaWobble), "Bent antenna wobble", "x", 0, 3),
            Cfg(PageCharacter, nameof(Tuning.packGap), "Backpack: gap to the back", "m", 0, .2f),
            Cfg(PageCharacter, nameof(Tuning.packHover), "Backpack: floating strength", "x", 0, 4),
            Cfg(
                PageCharacter,
                nameof(Tuning.packHoverSpeed),
                "Backpack: floating speed",
                "x",
                0,
                4
            ),
            Cfg(
                PageCharacter,
                nameof(Tuning.packColor),
                "Backpack color (0 = character)",
                "",
                0,
                6,
                whole: true
            ),
            Cfg(
                PageCharacter,
                nameof(Tuning.packShade),
                "Backpack color brightness",
                "x",
                .4f,
                1.8f
            ),
            Cfg(
                PageCharacter,
                nameof(Tuning.orbYellow),
                "HP orb always yellow",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageCharacter,
                nameof(Tuning.chestYellow),
                "Chest gauge always yellow",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageCharacter,
                nameof(Tuning.gazeFriends),
                "Head turns to friendly animals",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageCharacter, nameof(Tuning.lookDrag), "Editor: rotation speed", "x", .2f, 4),
            Cfg(
                PageCharacter,
                nameof(Tuning.randomLook),
                "Random character at start",
                "",
                0,
                1,
                whole: true
            ),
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
            Skill(
                "boostSkillLevel",
                "Boost jump level",
                "",
                1,
                30,
                1,
                () => boostSkillLevel,
                v => boostSkillLevel = Mathf.RoundToInt(v),
                whole: true,
                live: true
            ),
            Skill(
                "boostSkillMaxLevel",
                "Boost jump level cap",
                "",
                1,
                30,
                10,
                () => boostSkillMaxLevel,
                v => boostSkillMaxLevel = Mathf.RoundToInt(v),
                whole: true
            ),
            Skill(
                "boostSkillBaseJumps",
                "Boost jumps for first level",
                "",
                1,
                100,
                5,
                () => boostSkillBaseJumps,
                v => boostSkillBaseJumps = v,
                whole: true
            ),
            Skill(
                "boostSkillRequirementMultiplier",
                "Boost jumps per level",
                "x",
                1,
                3,
                1.3f,
                () => boostSkillRequirementMultiplier,
                v => boostSkillRequirementMultiplier = v
            ),
            Skill(
                "boostHeightMultiplier",
                "Jump height per level",
                "x",
                1,
                1.5f,
                1.06f,
                () => boostHeightMultiplier,
                v => boostHeightMultiplier = v
            ),
            Cfg(
                PageGear,
                nameof(Tuning.gloveHangSize),
                "Glove at the trousers: size",
                "x",
                0,
                1.5f
            ),
            Cfg(
                PageGear,
                nameof(Tuning.gloveHangSide),
                "Glove at the trousers: side",
                "m",
                .1f,
                .4f
            ),
            Cfg(
                PageGear,
                nameof(Tuning.gloveHangHeight),
                "Glove at the trousers: height",
                "m",
                -.3f,
                .4f
            ),
            Cfg(PageGear, nameof(Tuning.inventorSize), "Inventor monkey: size", "x", .5f, 2),
            Cfg(PageGear, nameof(Tuning.ropeChance), "Kangaroo drops the rope", "%", 0, 100, 80, 35),
            Cfg(
                PageGear,
                nameof(Tuning.ropeCertain),
                "Rope at the latest on knockout",
                "",
                0,
                20,
                whole: true
            ),
            Cfg(PageGear, nameof(Tuning.pickupReach), "Pick up by touch within", "m", .4f, 4),
            Cfg(PageGear, nameof(Tuning.stowTime), "Flight to the backpack", "s", 0, 3),
            Cfg(PageGear, nameof(Tuning.gloveSwapTime), "Switch fists and glove", "s", .2f, 3),
            Cfg(PageGear, nameof(Tuning.fuseTime), "Combining: duration (0 = off)", "s", 0, 15),
            Cfg(PageGear, nameof(Tuning.fuseSize), "Combining: item size", "x", .1f, .7f),
            Cfg(PageGear, nameof(Tuning.fuseDistance), "Combining: camera distance", "m", .5f, 3),
            Cfg(PageGear, nameof(Tuning.fuseSpins), "Combining: turns", "", 0, 25),
            Cfg(PageGear, nameof(Tuning.fuseAtom), "Combining: atom size", "x", .1f, .7f),
            Cfg(PageGear, nameof(Tuning.fuseVolume), "Combining: volume", "x", 0, 2),
            Cfg(PageGear, nameof(Tuning.grappleRange), "Grapple range", "m", 10, 80),
            Cfg(PageGear, nameof(Tuning.grappleSpeed), "Grapple travel", "x", .25f, 3),
            Cfg(
                PageGear,
                nameof(Tuning.grappleGround),
                "Hills in reach of the ground",
                "",
                0,
                4,
                whole: true
            ),
            Cfg(PageGear, nameof(Tuning.hookTime), "Hook flight time", "s", .05f, 1.5f),
            Cfg(PageGear, nameof(Tuning.ropeWaveHeight), "Rope wave height", "m", 0, 2),
            Cfg(PageGear, nameof(Tuning.ropeWaveLength), "Rope wave length", "m", 1, 20),
            Cfg(PageGear, nameof(Tuning.ropeWaveSpeed), "Rope waves per second", "/s", 0, 8),
            Cfg(PageGear, nameof(Tuning.boostHeight), "Boost jump height", "m", 1.5f, 12),
            Cfg(
                PageGear,
                nameof(Tuning.boostAttackLevel),
                "Attack in boost from level",
                "",
                1,
                31,
                whole: true
            ),
            Cfg(
                PageGear,
                nameof(Tuning.boostAirLevel),
                "Air boost from level",
                "",
                1,
                31,
                whole: true
            ),
            Cfg(
                PageGear,
                nameof(Tuning.boostAirJumps),
                "Air boosts per jump",
                "",
                0,
                5,
                whole: true
            ),
            Cfg(PageGear, nameof(Tuning.boostWindow), "Time to boost after landing", "s", 0, 1.5f),
            Cfg(PageGear, nameof(Tuning.boostSquash), "Spring compression", "s", .01f, .5f),
            Cfg(PageGear, nameof(Tuning.boostSpins), "Spins per boost jump", "", 0, 6, whole: true),
            Cfg(PageJungle, nameof(Tuning.visitTalk), "Igloo talk: voice per line", "x", .3f, 3),
            Cfg(
                PageJungle,
                nameof(Tuning.visitAuto),
                "Igloo talk: next line after, 0 = E",
                "s",
                0,
                10
            ),
            Cfg(PageJungle, nameof(Tuning.hostWait), "Inuit waits before leading", "s", 0, 10),
            Cfg(PageJungle, nameof(Tuning.hostSpeed), "Inuit walking speed", "m/s", .5f, 4),
            Cfg(PageJungle, nameof(Tuning.roomLight), "Igloo lamp brightness", "x", 0, 3),
            Cfg(PageJungle, nameof(Tuning.boulderFrom), "Boulder scene from", "h", 0, 24),
            Cfg(PageJungle, nameof(Tuning.boulderTo), "Boulder scene until", "h", 0, 24),
            Cfg(PageJungle, nameof(Tuning.boulderSize), "Boulder radius", "m", .8f, 2.4f),
            Cfg(PageJungle, nameof(Tuning.flingReach), "Boulder: reach of the rod", "m", 3, 15),
            Cfg(PageJungle, nameof(Tuning.flingSpeed), "Boulder: speed of the pull", "x", .4f, 2),
            Cfg(PageJungle, nameof(Tuning.flingForce), "Boulder: launch speed", "m/s", 10, 120),
            Cfg(PageJungle, nameof(Tuning.flingHeight), "Boulder: gone above", "m", 60, 400),
            Cfg(PageJungle, nameof(Tuning.rodBreaks), "Rod breaks after the boulder", "", 0, 1, whole: true),
            Cfg(PageJungle, nameof(Tuning.rodSnapAt), "Rod breaks at", "s", 2.9f, 6.7f),
            Cfg(PageJungle, nameof(Tuning.rodSnapVolume), "Rod breaks: volume", "x", 0, 2),
            Cfg(PageJungle, nameof(Tuning.rodBitsLie), "Broken rod lies for", "s", 1, 120),
            Cfg(PageJungle, nameof(Tuning.thanksTime), "Thanks: duration", "s", 4, 40),
            Cfg(PageJungle, nameof(Tuning.greetTime), "Greeting: duration", "s", 2, 30),
            Cfg(PageJungle, nameof(Tuning.greetPause), "Greeting: after time away", "s", 0, 300),
            Cfg(
                PageJungle,
                nameof(Tuning.passJoy),
                "Passing by: friends rejoice",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageJungle, nameof(Tuning.passRadius), "Passing by: notice you within", "m", 1, 30),
            Cfg(PageJungle, nameof(Tuning.passBirds), "Passing by: parrots within", "m", 1, 40),
            Cfg(PageJungle, nameof(Tuning.passTime), "Passing by: joy lasts", "s", .5f, 15),
            Cfg(PageJungle, nameof(Tuning.passBeat), "Passing by: time per gesture", "s", .4f, 4),
            Cfg(PageJungle, nameof(Tuning.passPause), "Passing by: pause between", "s", 0, 60),
            Cfg(PageJungle, nameof(Tuning.passVolume), "Passing by: volume", "x", 0, 2),
            Cfg(
                PageJungle,
                nameof(Tuning.passNight),
                "Passing by: wakes them at night",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageJungle, nameof(Tuning.joyRing), "Friends: distance to you", "m", 1.8f, 7),
            Cfg(PageJungle, nameof(Tuning.joyRun), "Friends: running speed", "m/s", 2, 14),
            Cfg(PageJungle, nameof(Tuning.joyBeat), "Friends: time per gesture", "s", .8f, 5),
            Cfg(PageJungle, nameof(Tuning.jungleVolume), "Friends: volume", "x", 0, 2),
            Cfg(
                PageJungle,
                nameof(Tuning.sleepMotion),
                "Friends: movement while asleep",
                "x",
                0,
                3
            ),
            Cfg(
                PageJungle,
                nameof(Tuning.monkeyBed),
                "Monkeys sleep upside down in trees",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageJungle,
                nameof(Tuning.snoreLetters),
                "Friends: Z while asleep",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageJungle, nameof(Tuning.apeGap), "Gorilla: follows from", "m", 2, 15),
            Cfg(PageJungle, nameof(Tuning.apeRun), "Gorilla: running speed", "m/s", 3, 16),
            Cfg(PageJungle, nameof(Tuning.apeLost), "Gorilla: reappears from", "m", 15, 60),
            Cfg(PageJungle, nameof(Tuning.apeTalk), "Gorilla: E works up to", "m", 1.5f, 6),
            Cfg(PageJungle, nameof(Tuning.apeGuard), "Gorilla: guards you up to", "m", 3, 40),
            Cfg(PageJungle, nameof(Tuning.apePower), "Gorilla: damage per blow", "HP", 0, 20, 5, 2),
            Cfg(
                PageJungle,
                nameof(Tuning.apeEatNear),
                "Gorilla: takes the ice banana within",
                "m",
                1.5f,
                10
            ),
            Cfg(PageJungle, nameof(Tuning.apeIceSize), "Gorilla: size with ice arms", "x", 1, 1.6f),
            Cfg(PageJungle, nameof(Tuning.apeShowSpeed), "Power-up: speed", "x", .2f, 3),
            Cfg(PageJungle, nameof(Tuning.apeShowLeap), "Power-up: jump", "m", 0, 10),
            Cfg(PageJungle, nameof(Tuning.apeFlexTime), "Power-up: muscle pose", "s", .5f, 10),
            Cfg(
                PageJungle,
                nameof(Tuning.apeIceShards),
                "Power-up: ice chunks",
                "",
                0,
                80,
                whole: true
            ),
            Cfg(
                PageJungle,
                nameof(Tuning.apeIcePower),
                "Gorilla: damage with ice arms",
                "x",
                1,
                10
            ),
            Cfg(
                PageJungle,
                nameof(Tuning.yetiBeatsApe),
                "Yeti: blows to beat the gorilla",
                "",
                1,
                12,
                whole: true
            ),
            Cfg(PageAntenna, nameof(Tuning.antennaBlink), "LED blinks", "/s", .1f, 3),
            Cfg(PageAntenna, nameof(Tuning.antennaWave), "Radio waves: size", "x", 0, 3),
            Cfg(PageAntenna, nameof(Tuning.antennaPingEvery), "Radio sound every", "s", 1, 60),
            Cfg(PageAntenna, nameof(Tuning.antennaVolume), "Radio sound volume", "x", 0, 2),
            Cfg(
                PageAntenna,
                nameof(Tuning.antennaSkyEvery),
                "Light signal every (0 = never)",
                "s",
                0,
                60
            ),
            Cfg(PageAntenna, nameof(Tuning.antennaSkySize), "Light signal size", "x", .2f, 3),
            Cfg(
                PageAntenna,
                nameof(Tuning.dragonWaitMin),
                "Dragon comes after at least",
                "min",
                0,
                30
            ),
            Cfg(
                PageAntenna,
                nameof(Tuning.dragonWaitMax),
                "Dragon comes after at most",
                "min",
                0,
                60
            ),
            Cfg(
                PageAntenna,
                nameof(Tuning.dragonAgain),
                "Dragon comes again after the first visit",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageAntenna, nameof(Tuning.dragonComeTime), "Dragon: approach", "s", 1.5f, 15),
            Cfg(PageAntenna, nameof(Tuning.dragonSpeed), "Dragon: flight speed", "m/s", 8, 90),
            Cfg(
                PageAntenna,
                nameof(Tuning.dragonHeight),
                "Dragon: height above the biomes",
                "m",
                30,
                140
            ),
            Cfg(PageAntenna, nameof(Tuning.dragonSize), "Dragon: size", "x", .6f, 1.8f),
            Cfg(PageAntenna, nameof(Tuning.dragonCamera), "Flight: camera distance", "m", 5, 30),
            Cfg(PageAntenna, nameof(Tuning.dragonFog), "Flight: fog", "x", 0, 1),
            Cfg(PageAntenna, nameof(Tuning.dragonVolume), "Dragon volume", "x", 0, 2),
            Cfg(
                PageAntenna,
                nameof(Tuning.hintDragon),
                "Hint at the waiting dragon",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageKnights, nameof(Tuning.swordColorSpeed), "Swords: colour changes", "/s", 0, 2),
            Cfg(PageKnights, nameof(Tuning.folkPace), "Walking speed", "x", .3f, 2.5f),
            Cfg(PageKnights, nameof(Tuning.frogSize), "Frog bard: size", "x", .5f, 1.8f),
            Cfg(PageKnights, nameof(Tuning.bardEvery), "Frog bard: pause between songs", "s", 0, 60),
            Cfg(PageKnights, nameof(Tuning.bardHop), "Frog bard: hop height", "m", 0, 1.2f),
            Cfg(PageKnights, nameof(Tuning.bardVolume), "Frog bard: volume", "x", 0, 2),
            Cfg(PageKnights, nameof(Tuning.badgerSize), "Badger smith: size", "x", .5f, 1.8f),
            Cfg(PageKnights, nameof(Tuning.smithPace), "Badger smith: hammer speed", "x", .3f, 2.5f),
            Cfg(PageKnights, nameof(Tuning.smithSparks), "Badger smith: sparks per blow", "", 0, 30, whole: true),
            Cfg(PageKnights, nameof(Tuning.forgeGlow), "Badger smith: glow of the forge", "x", 0, 3),
            Cfg(PageKnights, nameof(Tuning.smithVolume), "Badger smith: volume", "x", 0, 2),
            Cfg(PageKnights, nameof(Tuning.snailSize), "Castle snail: size", "x", .4f, 2),
            Cfg(PageKnights, nameof(Tuning.snailPace), "Castle snail: speed", "m/s", 0, 2),
            Cfg(PageKnights, nameof(Tuning.snailShy), "Castle snail: hides from runners within", "m", 0, 8),
            Cfg(PageKnights, nameof(Tuning.snailHide), "Castle snail: stays hidden for", "s", .5f, 20),
            Cfg(PageKnights, nameof(Tuning.snailTrail), "Castle snail: slime trail", "x", 0, 3),
            Cfg(PageKnights, nameof(Tuning.snailVolume), "Castle snail: volume", "x", 0, 2),
            Cfg(PageKnights, nameof(Tuning.folkNotice), "Notice you within", "m", 0, 20),
            Cfg(PageKnights, nameof(Tuning.kingRest), "King and queen sit for", "s", 2, 300),
            Cfg(PageKnights, nameof(Tuning.realmVolume), "Castle volume", "x", 0, 2),
            Cfg(PageKnights, nameof(Tuning.realmGold), "Golden light", "", 0, 1),
            Cfg(PageKnights, nameof(Tuning.realmLight), "Daylight (always day here)", "", 0, 1),
            Cfg(PageKnights, nameof(Tuning.realmRim), "Leaves at the screen edge", "", 0, 1),
            Cfg(PageCastle, nameof(Tuning.castleReach), "Rules apply within", "m", 5, 60),
            Cfg(
                PageCastle,
                nameof(Tuning.castleNoBoots),
                "Jump boots locked",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageCastle,
                nameof(Tuning.castleNoGlove),
                "Snowball glove locked",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageCastle,
                nameof(Tuning.counterLizard),
                "Lizard: damage of the counterattack",
                "",
                0,
                120
            ),
            Cfg(
                PageCastle,
                nameof(Tuning.counterBuffalo),
                "Buffalo: damage of the counterattack",
                "",
                0,
                120
            ),
            Cfg(
                PageCastle,
                nameof(Tuning.counterFox),
                "Fox: damage of the counterattack",
                "",
                0,
                120
            ),
            Cfg(PageCastle, nameof(Tuning.counterFrog), "Frog bard: damage", "", 0, 120),
            Cfg(PageCastle, nameof(Tuning.counterBadger), "Badger smith: damage", "", 0, 120),
            Cfg(PageCastle, nameof(Tuning.counterQueen), "Peacock queen: damage", "", 0, 120),
            Cfg(PageCastle, nameof(Tuning.counterKing), "Fox king: damage", "", 0, 120),
            Cfg(
                PageCastle,
                nameof(Tuning.counterPush),
                "Buffalo: knockback per shot",
                "m/s",
                0,
                20
            ),
            Cfg(PageCastle, nameof(Tuning.counterRange), "Buffalo: range", "m", 3, 40),
            Cfg(PageCastle, nameof(Tuning.counterPace), "Attackers run", "m/s", 1, 8),
            Cfg(PageCastle, nameof(Tuning.counterChase), "Attackers follow for", "s", .5f, 12),
            Cfg(PageCastle, nameof(Tuning.buffaloSize), "Buffalo size", "x", .8f, 2.2f),
            Cfg(PageCastle, nameof(Tuning.buffaloBulk), "Buffalo bulk", "x", .8f, 1.8f),
            Cfg(PageCastle, nameof(Tuning.royalCharge), "King charges for", "s", .2f, 5),
            Cfg(PageCastle, nameof(Tuning.royalHeight), "Throw height", "m", 24, 140),
            Cfg(PageCastle, nameof(Tuning.royalTossTime), "Throw takes", "s", 1, 8),
            Cfg(PageDuel, nameof(Tuning.duelSpeed), "Flight speed", "m/s", 12, 90),
            Cfg(PageDuel, nameof(Tuning.duelBeat), "Seconds per exchange", "s", .8f, 6),
            Cfg(PageDuel, nameof(Tuning.iceDragonSize), "Ice dragon size", "x", .6f, 2),
            Cfg(PageDuel, nameof(Tuning.drakeEffects), "Dragon effects", "x", 0, 2),
            Cfg(PageDuel, nameof(Tuning.cloudSize), "Cloud size", "x", .3f, 2.5f),
            Cfg(PageSea, nameof(Tuning.swimSpeed), "Swimming speed without springs", "m/s", 1, 10),
            Cfg(PageSea, nameof(Tuning.seaLight), "Brightness", "", 0, 1),
            Cfg(PageSea, nameof(Tuning.seaFog), "Haze", "x", .1f, 3),
            Cfg(PageSea, nameof(Tuning.boatSpeed), "Speed with spinning springs", "m/s", 2, 24),
            Cfg(PageSea, nameof(Tuning.boatSprint), "Sprint", "x", 1, 3),
            Cfg(PageSea, nameof(Tuning.boatAccel), "Throttle", "m/s²", .5f, 20),
            Cfg(PageSea, nameof(Tuning.boatDrag), "Slows down without throttle", "m/s²", .1f, 10),
            Cfg(PageSea, nameof(Tuning.boatRudder), "Rudder", "1/s", .2f, 4),
            Cfg(PageSea, nameof(Tuning.boatGrip), "Grip in turns", "1/s", .3f, 10),
            Cfg(PageSea, nameof(Tuning.boatCamera), "Camera follows", "1/s", 0, 6),
            Cfg(PageSea, nameof(Tuning.springSpin), "Springs spin", "1/s", 0, 30),
            Cfg(PageSea, nameof(Tuning.reefSee), "Reef visible within", "m", 15, 90),
            Cfg(PageSea, nameof(Tuning.reefGlow), "Glow of the reef", "x", 0, 3),
            Cfg(PageSea, nameof(Tuning.fishSize), "Fish size", "x", .3f, 3),
            Cfg(PageSea, nameof(Tuning.eelShock), "Eel damage", "", 0, 40),
            Cfg(PageSea, nameof(Tuning.pufferReach), "Pufferfish opens within", "m", 8, 45),
            Cfg(PageSea, nameof(Tuning.gulpIn), "Pufferfish: into the mouth", "s", 1.2f, 6),
            Cfg(PageSea, nameof(Tuning.gulpOut), "Pufferfish: through the throat", "s", .6f, 6),
            Cfg(
                PageSea,
                nameof(Tuning.pufferRounds),
                "Number of pufferfish",
                "",
                1,
                8,
                whole: true
            ),
            Cfg(PageShip, nameof(Tuning.shipSpeed), "Ship speed", "m/s", 0, 200),
            Cfg(PageShip, nameof(Tuning.shipLight), "Brightness", "", 0, 1),
            Cfg(PageShip, nameof(Tuning.shipFog), "Haze", "x", 0, 2),
            Cfg(PageShip, nameof(Tuning.nebulaGlow), "Nebula glow", "x", 0, 3),
            Cfg(PageShip, nameof(Tuning.dazeTime), "Dazed after waking up", "s", 0, 30),
            Cfg(PageShip, nameof(Tuning.koalaCount), "Koalas", "", 1, 14, whole: true),
            Cfg(
                PageShip,
                nameof(Tuning.koalaHits),
                "Koalas: hits until overboard",
                "",
                1,
                12,
                whole: true
            ),
            Cfg(PageShip, nameof(Tuning.koalaSize), "Koalas: size", "x", .5f, 2),
            Cfg(PageShip, nameof(Tuning.koalaPace), "Koalas: speed", "m/s", .5f, 7),
            Cfg(PageShip, nameof(Tuning.koalaRest), "Koalas: pause between strikes", "s", .3f, 6),
            Cfg(PageShip, nameof(Tuning.koalaDamage), "Koalas: damage", "", 0, 60),
            Cfg(PageShip, nameof(Tuning.koalaPush), "Koalas: knockback", "m/s", 1, 20),
            Cfg(PageShip, nameof(Tuning.koalaSnowPush), "Koalas: snowball knockback", "x", .5f, 3),
            Cfg(PageShip, nameof(Tuning.captainSize), "Captain: size", "x", .5f, 2),
            Cfg(PageShip, nameof(Tuning.captainPause), "Captain: seconds per shot", "s", 1, 12),
            Cfg(PageShip, nameof(Tuning.captainBall), "Captain: ball speed", "m/s", 3, 30),
            Cfg(PageShip, nameof(Tuning.captainDamage), "Captain: damage", "", 0, 60),
            Cfg(
                PageShip,
                nameof(Tuning.gorillaPause),
                "Gorillas: seconds per harpoon",
                "s",
                1.5f,
                10
            ),
            Cfg(PageShip, nameof(Tuning.fireGrace), "Fire hurts after", "s", 3, 90),
            Cfg(PageShip, nameof(Tuning.fireDamage), "Fire damage", "", 0, 30),
            Cfg(PageShip, nameof(Tuning.warpTime), "Flight to the gorilla planet", "s", 2, 20),
            Cfg(PageShip, nameof(Tuning.warpSpeed), "Top speed", "m/s", 100, 3000),
            Cfg(PageApes, nameof(Tuning.apeLight), "Brightness", "", 0, 1),
            Cfg(PageApes, nameof(Tuning.apeFog), "Haze", "x", 0, 2),
            Cfg(PageApes, nameof(Tuning.apeJungle), "Undergrowth", "x", 0, 3),
            Cfg(PageApes, nameof(Tuning.apeBeasts), "Green animals", "", 0, 6, whole: true),
            Cfg(PageApes, nameof(Tuning.apeParrots), "Green parrots", "", 0, 24, whole: true),
            Cfg(PageApes, nameof(Tuning.apeGold), "Golden light", "", 0, 1),
            Cfg(PageApes, nameof(Tuning.poleSpin), "X-pole: rotation", "rad/s", 0, 3),
            Cfg(PageApes, nameof(Tuning.sacrificeTime), "King arrives after", "s", 3, 40),
            Cfg(PageApes, nameof(Tuning.apeKingSize), "King: size", "x", .7f, 2),
            Cfg(PageApes, nameof(Tuning.apeWalk), "Gorillas: walking speed", "m/s", 1, 7),
            Cfg(PageApes, nameof(Tuning.ufoRide), "Flight with the UFO", "s", 1.5f, 20),
            Cfg(PageApes, nameof(Tuning.portraitLight), "Painting: brightness", "x", .2f, 2),
            Cfg(
                PageApes,
                nameof(Tuning.portraitBrush),
                "Painting: brush on your figure",
                "px",
                1,
                6,
                whole: true
            ),
            Cfg(PagePrison, nameof(Tuning.cellSize), "Ice cell: size", "x", .4f, 2),
            Cfg(PagePrison, nameof(Tuning.cellHeight), "Ice cell: floats at", "m", .3f, 4),
            Cfg(PagePrison, nameof(Tuning.cellSway), "Ice cell: bobbing", "m", 0, .6f),
            Cfg(PagePrison, nameof(Tuning.cellSpin), "Ice cell: rotation", "rad/s", -2, 2),
            Cfg(PagePrison, nameof(Tuning.cellGlow), "Ice cell: opacity", "", .1f, 1),
            Cfg(PagePrison, nameof(Tuning.cellFrost), "Ice cell: frost", "x", 0, 3),
            Cfg(PagePrison, nameof(Tuning.cellAgony), "Inuit: suffering", "x", 0, 2),
            Cfg(PagePrison, nameof(Tuning.torchFlame), "Fire tree: flames", "x", 0, 2.5f),
            Cfg(PagePrison, nameof(Tuning.torchTree), "Fire tree: size", "x", .5f, 1.8f),
            Cfg(PagePrison, nameof(Tuning.torchTime), "Fire tree: burst", "s", 1, 30),
            Cfg(PagePrison, nameof(Tuning.torchPause), "Fire tree: pause", "s", 0, 20),
            Cfg(PagePrison, nameof(Tuning.bannerSize), "Banner: size", "x", .4f, 2),
            Cfg(PagePrison, nameof(Tuning.bannerSway), "Banner: movement", "x", 0, 3),
            Cfg(
                PageElves,
                nameof(Tuning.elves),
                "Elves come with the winter suit",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageElves, nameof(Tuning.elfSize), "Elves: size", "x", .1f, 2),
            Cfg(PageElves, nameof(Tuning.elfHearth), "Fireplace: size", "x", .3f, 2),
            Cfg(PageElves, nameof(Tuning.elfDistance), "Fly beside you at", "m", .8f, 6),
            Cfg(PageElves, nameof(Tuning.elfBehind), "Fly behind you at", "m", -2, 6),
            Cfg(PageElves, nameof(Tuning.elfHeight), "Flight height", "m", .1f, 4),
            Cfg(PageElves, nameof(Tuning.elfSpeed), "Flight speed", "m/s", 2, 20),
            Cfg(PageElves, nameof(Tuning.elfSway), "Hovering up and down", "m", 0, .5f),
            Cfg(PageElves, nameof(Tuning.elfWingBeat), "Fairy wings: beats", "/s", .5f, 16),
            Cfg(PageElves, nameof(Tuning.elfWingSize), "Fairy wings: size", "x", .3f, 2),
            Cfg(PageElves, nameof(Tuning.elfDust), "Fairy dust", "x", 0, 2),
            Cfg(PageElves, nameof(Tuning.elfClimate), "Climate damage with the elves", "HP/s", 0, 4),
            Cfg(PageElves, nameof(Tuning.elfHeal), "Fire elephant: healing", "HP/s", 0, 20),
            Cfg(PageElves, nameof(Tuning.elfVolume), "Elves volume", "x", 0, 2),
            Cfg(PageElves, nameof(Tuning.emberTrunk), "Fire elephant: trunk length", "x", .5f, 3),
            Cfg(PageElves, nameof(Tuning.emberJet), "Fire elephant: jet of fire", "x", 0, 3),
            Cfg(PageElves, nameof(Tuning.emberReach), "Fire elephant: jet reaches", "", .1f, 1),
            Cfg(PageJungle, nameof(Tuning.apeSlamRadius), "Gorilla: leap hits within", "m", 0, 20),
            Cfg(PageJungle, nameof(Tuning.apeSlamPower), "Gorilla: leap area damage", "HP", 0, 50),
            Cfg(PageJungle, nameof(Tuning.apeRest), "Gorilla: time between blows", "s", .3f, 4),
            Cfg(PageJungle, nameof(Tuning.apeWade), "Gorilla: deepest wading", "m", -1.9f, -.9f),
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
            Cfg(PageCombat, nameof(Tuning.snowballWinter), "Snowball vs winter animals", "x", 0, 2),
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
            Cfg(PageGuard, nameof(Tuning.inuitSleeps), "Sleeps at night", "", 0, 1, whole: true),
            Cfg(
                PageGuard,
                nameof(Tuning.inuitLocked),
                "Door stays locked at night",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageGuard, nameof(Tuning.inuitSleepFrom), "Bedtime (1 = deep night)", "", .1f, 1),
            Cfg(PageGuard, nameof(Tuning.inuitSnore), "Snoring volume", "x", 0, 1),
            Cfg(PageGuard, nameof(Tuning.inuitSnoreText), "Snoring text visible up to", "m", 0, 50),
            Cfg(PageWildlife, nameof(Tuning.lizardJerk), "Lizards: jerkiness", "", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.lizardDash), "Lizards: dash speed", "x", 1, 8),
            Cfg(
                PageWildlife,
                nameof(Tuning.huntTime),
                "Fox, lizards: chase after attack",
                "s",
                0,
                30
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.huntGain),
                "Fox, lizards: faster than you by",
                "m/s",
                0,
                10
            ),
            Cfg(PageWildlife, nameof(Tuning.huntRange), "Fox, lizards: give up beyond", "m", 8, 60),
            Cfg(PageWildlife, nameof(Tuning.lizardDashTime), "Lizards: dash time", "s", .05f, 2),
            Cfg(PageWildlife, nameof(Tuning.lizardPause), "Lizards: freeze time", "s", 0, 4),
            Cfg(
                PageWildlife,
                nameof(Tuning.lizardHuntPause),
                "Lizards: freeze in pursuit",
                "s",
                0,
                2
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.lizardZigzag),
                "Lizards: change of direction",
                "rad",
                0,
                2
            ),
            Cfg(PageWildlife, nameof(Tuning.lizardTurn), "Lizards: turning in a dash", "x", 1, 15),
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
            Cfg(
                PageWildlife,
                nameof(Tuning.respawnTime),
                "Respawn after (all animals)",
                "s",
                4,
                600,
                60,
                20
            ),
            Cfg(PageWildlife, nameof(Tuning.apeSpeed), "Gorilla speed", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.wolfSpeed), "Wolf speed", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.swarmSpeed), "Crab rush", "m/s", 1, 20),
            Cfg(PageWildlife, nameof(Tuning.crabSpeed), "Crab speed with glove", "m/s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.crabPack), "Crabs attacking at once", "", 1, 8, 2, 5),
            Cfg(PageWildlife, nameof(Tuning.crabRing), "Distance of waiting crabs", "m", 2, 12),
            Cfg(PageWildlife, nameof(Tuning.sneakSense), "Alert radius while sneaking", "m", 0, 15),
            Cfg(PageWildlife, nameof(Tuning.nightWindup), "Attack windup at night", "x", .2f, 2),
            Cfg(PageWildlife, nameof(Tuning.nightPause), "Attack pause at night", "x", .2f, 2),
            Cfg(PageWildlife, nameof(Tuning.blowStrike), "Strike motion time", "s", .06f, .5f),
            Cfg(PageWildlife, nameof(Tuning.blowHold), "Strike follow-through", "s", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.blowReturn), "Return after strike", "s", .1f, 2),
            Cfg(PageWildlife, nameof(Tuning.blowPower), "Strike motion strength", "x", 0, 2),
            Cfg(PageWildlife, nameof(Tuning.threat), "Threatening look in attack", "x", 0, 2),
            Cfg(PageWildlife, nameof(Tuning.fleeTime), "Defeated: runs away for", "s", 0, 2.4f),
            Cfg(PageWildlife, nameof(Tuning.fleeSpeed), "Defeated: run speed", "m/s", 0, 15),
            Cfg(PageWildlife, nameof(Tuning.riseTime), "Digs back up in", "s", .4f, 5),
            Cfg(PageWildlife, nameof(Tuning.drillSize), "Drill size", "x", .4f, 2),
            Cfg(PageWildlife, nameof(Tuning.drillVolume), "Drill volume", "x", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.crabStagger), "Crabs dig out one by one", "s", 0, 2),
            Cfg(PageWildlife, nameof(Tuning.monkeyPlay), "Monkeys climb trees", "x", 0, 4),
            Cfg(PageWildlife, nameof(Tuning.monkeySwing), "Monkeys swing on vines", "", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.monkeyClimb), "Monkey climbing speed", "m/s", .5f, 5),
            Cfg(PageWildlife, nameof(Tuning.monkeyHang), "Monkeys hang by the tail", "s", 1, 30),
            Cfg(PageWildlife, nameof(Tuning.vineLoose), "Vines: loose and swinging", "", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.vineSlack), "Vines: bend", "", 0, .25f),
            Cfg(
                PageWildlife,
                nameof(Tuning.vineStretch),
                "Vines: stretch under weight",
                "",
                0,
                .3f
            ),
            Cfg(PageWildlife, nameof(Tuning.parrotPerch), "Parrots sit on branches", "", 0, 1),
            Cfg(PageWildlife, nameof(Tuning.lootSpin), "Dropped item spin", "rad/s", 0, 6),
            Cfg(PageWildlife, nameof(Tuning.lootHeight), "Dropped item hover height", "m", 0, 2),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightCreatures),
                "Night animals",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightCreaturesFrom),
                "Night animals appear (1 = deep night)",
                "",
                .1f,
                1
            ),
            Cfg(
                PageWildlife,
                nameof(Tuning.nightProwl),
                "Night animals prowl around you",
                "x",
                0,
                1,
                .5f,
                .9f
            ),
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
            Cfg(PageWildlife, nameof(Tuning.birdReturn), "Bird return time", "s", .5f, 6),
            Cfg(PageWildlife, nameof(Tuning.fishReach), "Fish bite reach", "m", .3f, 5),
            Cfg(PageWildlife, nameof(Tuning.fishWarning), "Fish warning time", "s", .1f, 3),
            Cfg(PageWildlife, nameof(Tuning.fishPause), "Fish bite pause", "s", .5f, 30),
            Cfg(PageWildlife, nameof(Tuning.vision), "Bee sight range", "m", 2, 30),
            Cfg(PageWildlife, nameof(Tuning.cone), "Bee view threshold", "", -.95f, .99f),
            Cfg(PageWildlife, nameof(Tuning.hearing), "Bee hearing", "x", 0, 2),
            Cfg(PageWildlife, nameof(Tuning.escapeTime), "Bee escape time", "s", 1, 15),
            Cfg(PageWildlife, nameof(Tuning.fishing), "Fishing reach", "m", 2, 14),
            Cfg(PageWildlife, nameof(Tuning.biteTime), "Fish bites after", "s", 1.1f, 8),
            Cfg(
                PageCanisters,
                nameof(Tuning.canisterJungle),
                "Frequency: Jungle",
                "x",
                0,
                MostStations,
                1.5f,
                .75f
            ),
            Cfg(
                PageCanisters,
                nameof(Tuning.canisterAutumn),
                "Frequency: Autumn",
                "x",
                0,
                MostStations,
                1.5f,
                .75f
            ),
            Cfg(
                PageCanisters,
                nameof(Tuning.canisterDesert),
                "Frequency: Desert",
                "x",
                0,
                MostStations
            ),
            Cfg(
                PageCanisters,
                nameof(Tuning.canisterSnow),
                "Frequency: Winter",
                "x",
                0,
                MostStations,
                1.5f,
                .75f
            ),
            Cfg(
                PageCanisters,
                nameof(Tuning.canisterWater),
                "Frequency: Water",
                "x",
                0,
                MostStations,
                1.5f,
                .75f
            ),
            Cfg(PageCanisters, nameof(Tuning.glowStation), "Glow distance", "m", 5, 5000),
            Cfg(PageCanisters, nameof(Tuning.canisterThrough), "Far glow through hills and trees", "", 0, 2),
            Cfg(PageCanisters, nameof(Tuning.canisterThroughFrom), "Through hills from", "m", 0, 400),
            Cfg(PageCanisters, nameof(Tuning.canisterClear), "Glow through the fog", "", 0, 1),
            Cfg(PageCanisters, nameof(Tuning.canisterHalo), "Size of the far glow", "x", 0, 4),
            Cfg(PageCanisters, nameof(Tuning.healing), "Healing", "HP/s", 0, 50, 18, 9),
            Cfg(PageCanisters, nameof(Tuning.healArea), "Healing radius", "m", 1, 12),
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
            Cfg(PageWorld, nameof(Tuning.treeSolid), "Solid tree trunks", "", 0, 1, whole: true),
            Cfg(PageWorld, nameof(Tuning.wreckFire), "Crash site fire", "x", 0, 3),
            Cfg(PageWorld, nameof(Tuning.wreckLight), "Crash site fire light", "x", 0, 3),
            Cfg(PageWorld, nameof(Tuning.wreckSmoke), "Crash site smoke", "x", 0, 2),
            Cfg(PageWeather, nameof(Tuning.weather), "Particle density", "x", 0, 2),
            Cfg(PageWeather, nameof(Tuning.wind), "Wind overall", "x", 0, 3),
            Cfg(PageWeather, nameof(Tuning.snowWind), "Blizzard wind", "m/s", 0, 38),
            Cfg(PageWeather, nameof(Tuning.sandWind), "Desert wind", "m/s", 0, 30),
            Cfg(PageWeather, nameof(Tuning.rainWind), "Water wind", "m/s", 0, 30),
            Cfg(PageWeather, nameof(Tuning.leafWind), "Leaf wind", "m/s", 0, 20),
            Cfg(PageWeather, nameof(Tuning.rainAmount), "Rain amount", "x", 0, 1.7f),
            Cfg(PageWeather, nameof(Tuning.rainStrength), "Rain strength", "x", .2f, 2.5f),
            Cfg(PageWeather, nameof(Tuning.rainVolume), "Rain volume", "x", 0, 1.5f),
            Cfg(PageWeather, nameof(Tuning.lightning), "Lightning frequency", "x", 0, 3),
            Cfg(PageClimate, nameof(Tuning.rimJungle), "Screen edge: Jungle", "", 0, 1),
            Cfg(PageClimate, nameof(Tuning.rimAutumn), "Screen edge: Autumn", "", 0, 1),
            Cfg(PageClimate, nameof(Tuning.rimDesert), "Screen edge: Desert", "", 0, 1),
            Cfg(PageClimate, nameof(Tuning.rimSnow), "Screen edge: Winter", "", 0, 1),
            Cfg(PageClimate, nameof(Tuning.rimWater), "Screen edge: Water", "", 0, 1),
            Cfg(PageClimate, nameof(Tuning.rimSize), "Screen edge: size", "", .02f, .3f),
            Cfg(PageClimate, nameof(Tuning.rimMotion), "Screen edge: movement", "x", 0, 4),
            Cfg(PageWeather, nameof(Tuning.lightningLight), "Lightning brightness", "x", 0, 2),
            Cfg(
                PageWeather,
                nameof(Tuning.lightningFlicker),
                "Flashes per lightning",
                "",
                1,
                MostPulses,
                whole: true
            ),
            Cfg(PageWeather, nameof(Tuning.lightningBolts), "Share of visible bolts", "", 0, 1),
            Cfg(PageWeather, nameof(Tuning.thunderVolume), "Thunder volume", "x", 0, 1.2f),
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
            Cfg(PageDistance, nameof(Tuning.cameraFar), "Camera distance, at least", "m", 100, 5000),
            Cfg(PageDistance, nameof(Tuning.lodDetail), "Detailed models up to", "m", 5, 400),
            Cfg(PageDistance, nameof(Tuning.seeProps), "Trees, rocks, plants up to", "m", 20, 500),
            Cfg(PageDistance, nameof(Tuning.seeGrass), "Grass up to", "m", 10, 300),
            Cfg(PageDistance, nameof(Tuning.seeLand), "Terrain up to", "m", 60, 1000),
            Cfg(PageDistance, nameof(Tuning.seeSky), "Clouds and mountains up to", "m", 50, 1000),
            Cfg(PageDistance, nameof(Tuning.seeDecor), "Decoration distance", "x", .2f, 6),
            Cfg(PageDistance, nameof(Tuning.decorLimit), "Decoration pieces at once", "", 4, 200),
            Cfg(PageDistance, nameof(Tuning.seeEffects), "Small effects up to", "m", 5, 150),
            Cfg(PageDistance, nameof(Tuning.seeAnimals), "Animals up to", "m", 10, 300),
            Cfg(PageDistance, nameof(Tuning.seePeople), "Characters up to", "m", 20, 500),
            Cfg(PageDistance, nameof(Tuning.seeShadow), "Shadows up to", "m", 5, 50),
            Cfg(PageDistance, nameof(Tuning.lodShadow), "Detailed shadows up to", "m", 0, 50),
            Cfg(PageDistance, nameof(Tuning.fog), "Fog density", "x", 0, 3),
            // Abstand zur Figur, ab dem etwas zu leuchten beginnt
            Cfg(PageGlow, nameof(Tuning.seeLamps), "Lamps: light around them", "m", 5, 150),
            Cfg(PageGlow, nameof(Tuning.glowLampGlass), "Lamps: glass", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowBloom), "Glowing blossoms: light", "m", 5, 150),
            Cfg(PageGlow, nameof(Tuning.glowBloomPetals), "Glowing blossoms: petals", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowRuin), "Ruins: light around them", "m", 5, 150),
            Cfg(PageGlow, nameof(Tuning.glowRuinStone), "Ruins: signs", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowApe), "Fruit at the gorilla's place", "m", 5, 150),
            Cfg(PageGlow, nameof(Tuning.glowIgloo), "Igloo", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowMast), "Radio mast beacon", "m", 5, 2000),
            Cfg(PageGuard, nameof(Tuning.mastRise), "Radio mast: extra height", "m", 0, 40),
            Cfg(PageGlow, nameof(Tuning.glowHive), "Beehive and sparks", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowWreck), "Crashed spaceship", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowDock), "Grapple stations and line", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowChest), "Chest", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowCrate), "Crates", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowItems), "Ropes and fishing rod", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowInuit), "Inuit gear", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowRoom), "Igloo: lights inside", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowStar), "Respawn item", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowSignal), "Signal masts", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowSolar), "Broken solar panels", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowPipe), "Cooling pipes", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowGlowFern), "Glowing ferns", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowMushrooms), "Mushrooms", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowFerns), "Ferns", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowGrass), "Flowers and grass", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowPlantain), "Banana plants", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowVines), "Vines and branches", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowLilies), "Water lilies", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowTrees), "Trees", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowCactus), "Cacti", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowCrystals), "Ice crystals", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowSpires), "Rock spires", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowCastle), "Castle windows", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowTemple), "Gorilla temple", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowFireflies), "Fireflies", "m", 2, 60),
            Cfg(PageGlow, nameof(Tuning.glowSunDust), "Sun dust in autumn", "m", 2, 60),
            Cfg(PageGlow, nameof(Tuning.glowSparks), "Desert sparks", "m", 2, 60),
            Cfg(PageGlow, nameof(Tuning.seeEyes), "Animals: eyes", "m", 5, 150),
            Cfg(PageGlow, nameof(Tuning.glowAnimals), "Animals: markings", "m", 5, 500),
            Cfg(PageGlow, nameof(Tuning.glowFlames), "Animals: flames and jets", "m", 5, 500),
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
                "Drop chance per enemy by day",
                "%",
                0,
                100,
                20,
                7
            ),
            Cfg(
                PageRespawn,
                nameof(Tuning.starChanceNight),
                "Drop chance per enemy at night",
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
            Cfg(
                PageWildlife,
                nameof(Tuning.dangerGlow),
                "Danger glow without upgrade",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageRespawn, nameof(Tuning.starFaceCamera), "Carried: faces the camera", "", 0, 1),
            Cfg(PageRespawn, nameof(Tuning.starHelpSize), "On the spot: size", "m", .3f, 2),
            Cfg(PageRespawn, nameof(Tuning.starHelpCome), "On the spot: arrival", "s", 1, 6),
            Cfg(PageRespawn, nameof(Tuning.starHelpRise), "On the spot: helping up", "s", 1, 8),
            Cfg(PageRespawn, nameof(Tuning.starHelpWave), "On the spot: goodbye", "s", .5f, 6),
            Cfg(PageRespawn, nameof(Tuning.starFall), "On the spot: highest fall", "m", 0, 15),
            Cfg(PageRespawn, nameof(Tuning.starBreathTime), "CO₂ breathing time", "s", 1, 15),
            Cfg(PageRespawn, nameof(Tuning.starBreathBubbles), "CO₂ amount", "/s", 0, 60),
            Cfg(PageRespawn, nameof(Tuning.starBreathGap), "CO₂ breathing distance", "m", .5f, 2),
            Cfg(PageRespawn, nameof(Tuning.starLife), "CO₂ after breathing", "%", 5, 100),
            Cfg(PageRespawn, nameof(Tuning.starTake), "Pick up again: distance", "m", 0, 5),
            Cfg(PageRespawn, nameof(Tuning.starHum), "Propeller volume", "x", 0, 1.5f),
            Cfg(
                PageRespawn,
                nameof(Tuning.starSkyEvery),
                "Sky sparks: every (0 = off)",
                "s",
                0,
                20
            ),
            Cfg(PageRespawn, nameof(Tuning.starSkyHeight), "Sky sparks: height", "m", 8, 90),
            Cfg(PageRespawn, nameof(Tuning.starSkySpeed), "Sky sparks: speed", "m/s", 3, 60),
            Cfg(PageRespawn, nameof(Tuning.starSkySize), "Cosmic circles: radius", "m", 2, 50),
            Cfg(PageRespawn, nameof(Tuning.starSkyLast), "Cosmic circles: last", "s", 2, 40),
            Cfg(
                PageRespawn,
                nameof(Tuning.starSkyCarried),
                "Sky sparks while carried",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageRespawn, nameof(Tuning.starLed), "Yellow LED: blinks", "/s", 0, 6),
            Cfg(PageRespawn, nameof(Tuning.starLedSize), "Yellow LED: size", "x", .3f, 3),
            Cfg(PageRespawn, nameof(Tuning.breathVolume), "CO₂ breathing: volume", "x", 0, 1.5f),
            Cfg(
                PageRespawn,
                nameof(Tuning.breathEvery),
                "CO₂ breathing: canister pause",
                "s",
                1.2f,
                8
            ),
            Cfg(PageRespawn, nameof(Tuning.chokeVolume), "Death: choking volume", "x", 0, 1.5f),
            Cfg(
                PageRespawn,
                nameof(Tuning.deathLoads),
                "Death: load last save",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(
                PageRespawn,
                nameof(Tuning.deathLoadTime),
                "Death: fade before loading",
                "s",
                .3f,
                6
            ),
            Cfg(PageRespawn, nameof(Tuning.starShield), "Protection afterwards", "s", 1, 20, 9, 4),
            Cfg(PageRespawn, nameof(Tuning.starScare), "Keeps animals away", "m", 0, 25),
            Cfg(PageTerminal, nameof(Tuning.termSide), "Place: beside the nose", "m", -12, 12),
            Cfg(PageTerminal, nameof(Tuning.termAhead), "Place: ahead of the wreck", "m", -14, 16),
            Cfg(PageTerminal, nameof(Tuning.termHeight), "Hover height", "m", 1, 4),
            Cfg(PageTerminal, nameof(Tuning.termSize), "Size", "x", .4f, 2.5f),
            Cfg(PageTerminal, nameof(Tuning.termLean), "Leans back", "°", -20, 30),
            Cfg(PageTerminal, nameof(Tuning.termRoll), "Leans sideways", "°", -20, 20),
            Cfg(PageTerminal, nameof(Tuning.termSway), "Floating", "m", 0, .4f),
            Cfg(PageTerminal, nameof(Tuning.termWobble), "Tilting", "°", 0, 15),
            Cfg(PageTerminal, nameof(Tuning.termSpeed), "Floating speed", "x", 0, 4),
            Cfg(PageTerminal, nameof(Tuning.termProject), "Projection: gap to frame", "m", 0, 1),
            Cfg(PageTerminal, nameof(Tuning.termBright), "Projection: brightness", "x", 0, 2.5f),
            Cfg(PageTerminal, nameof(Tuning.termText), "Projection: text size", "x", .4f, 1.4f),
            Cfg(PageTerminal, nameof(Tuning.termFlicker), "Projection: glitches", "x", 0, 3),
            Cfg(PageTerminal, nameof(Tuning.termGlow), "Glows up to", "m", 0, 200),
            Cfg(PageTerminal, nameof(Tuning.termSee), "Visible up to", "m", 5, 400),
            Cfg(PageTerminal, nameof(Tuning.termSparks), "Sparks: bursts", "/min", 0, 200),
            Cfg(PageTerminal, nameof(Tuning.termSparkCount), "Sparks: per burst", "", 1, 28),
            Cfg(PageTerminal, nameof(Tuning.termSparkSize), "Sparks: size", "x", .2f, 4),
            Cfg(PageTerminal, nameof(Tuning.termSparkSee), "Sparks: visible up to", "m", 0, 150),
            Cfg(PageTerminal, nameof(Tuning.termVolume), "Volume", "x", 0, 2),
            Cfg(
                PageTerminal,
                nameof(Tuning.keyTop),
                "Button: height above ground",
                "m",
                .45f,
                1.15f
            ),
            Cfg(PageTerminal, nameof(Tuning.keyWide), "Button: width", "m", .4f, 1.4f),
            Cfg(PageTerminal, nameof(Tuning.keyHover), "Button: gap to the arm", "m", 0, .4f),
            Cfg(PageTerminal, nameof(Tuning.keyGap), "Button: gap to frame", "m", .8f, 4),
            Cfg(PageTerminal, nameof(Tuning.keySide), "Button: to the right", "m", -2.5f, 2.5f),
            Cfg(PageTerminal, nameof(Tuning.keySway), "Button: floating", "m", 0, .15f),
            Cfg(PageTerminal, nameof(Tuning.keyBright), "Button: brightness", "x", 0, 2.5f),
            Cfg(PageTerminal, nameof(Tuning.keyThrow), "Button: pushes back", "m/s", 0, 9),
            Cfg(PageTerminal, nameof(Tuning.keyThrowUp), "Button: pushes up", "m/s", 1, 12),
            Cfg(PageTerminal, nameof(Tuning.armSize), "Robot arm: size", "x", .4f, 1.6f),
            Cfg(PageTerminal, nameof(Tuning.thumbTime), "Robot arm: thumb up for", "s", .5f, 12),
            Cfg(PageTerminal, nameof(Tuning.thumbGlow), "Robot arm: hand glow", "x", 0, 2.5f),
            Cfg(PageTerminal, nameof(Tuning.thumbGlowSize), "Robot arm: halo size", "x", 0, 3),
            Cfg(PageTerminal, nameof(Tuning.thumbGlowHue), "Robot arm: glow color", "°", 0, 360),
            // Der Schalter steht am Ende, zwischen Reglern überspringt ihn das Steuerkreuz
            Cfg(
                PageTerminal,
                nameof(Tuning.termLongDate),
                "Projection: date in words",
                "",
                0,
                1,
                whole: true
            ),
            Cfg(PageDay, nameof(Tuning.nightLight), "Night brightness", "x", .3f, 2.5f),
            Cfg(PageMenus, nameof(Tuning.menuHue), "Menu color", "°", 0, 360),
            Cfg(PageMenus, nameof(Tuning.menuTrimHue), "Slider and frame color", "°", 0, 360),
            Cfg(PageMenus, nameof(Tuning.menuVolume), "Menu sounds", "x", 0, 2),
            Cfg(PageMenus, nameof(Tuning.menuRide), "Menu on the backpack", "", 0, 1, whole: true),
            Cfg(PageMenus, nameof(Tuning.menuOpenTime), "Opening time", "s", 0, 3),
            Cfg(PageMenus, nameof(Tuning.menuCloseTime), "Closing time", "s", 0, 3),
            Cfg(PageMenus, nameof(Tuning.menuMildTime), "Time with reduced motion", "x", 0, 1),
            Cfg(PageMenus, nameof(Tuning.menuHoldFront), "Display: distance", "m", .2f, .7f),
            Cfg(PageMenus, nameof(Tuning.menuHoldHeight), "Display: height", "m", 0, .6f),
            Cfg(PageMenus, nameof(Tuning.menuHoldTilt), "Display: tilt", "°", 0, 100),
            Cfg(PageMenus, nameof(Tuning.menuFov), "Field of view at the hologram", "°", 25, 70),
            Cfg(PageMenus, nameof(Tuning.noticeTime), "Message after intro (0 = off)", "s", 0, 20),
            Cfg(PageMenus, nameof(Tuning.noticeSize), "Message text size", "", 16, 60),
            Cfg(PageMenus, nameof(Tuning.quitPace), "Quit: bedtime speed", "x", .25f, 6),
            Cfg(PageMenus, nameof(Tuning.quitLieTime), "Quit: lying down", "s", .5f, 10),
            Cfg(PageMenus, nameof(Tuning.quitSleepTime), "Quit: sleeping", "s", 0, 20),
            Cfg(PageMenus, nameof(Tuning.quitFadeTime), "Quit: fade to black", "s", .1f, 5),
            Cfg(PageMenus, nameof(Tuning.quitVolume), "Quit: snoring", "x", 0, 2),
            Cfg(
                PageMenus,
                nameof(Tuning.quitSleep),
                "Quit: character sleeps",
                "",
                0,
                1,
                whole: true
            ),
            Option("sprintToggle", "Sprint toggle", () => sprintToggle, v => sprintToggle = v),
            Option("crouchToggle", "Crouch toggle", () => crouchToggle, v => crouchToggle = v),
            Cfg(PageHologram, nameof(Tuning.holoFont), "Digital font", "", 0, 1, whole: true),
            Cfg(PageHologram, nameof(Tuning.holoTextSize), "Text size", "x", .6f, 1.4f),
            Cfg(PageHologram, nameof(Tuning.holoWeight), "Stroke weight", "x", .5f, 1.8f),
            Cfg(PageHologram, nameof(Tuning.holoTracking), "Letter spacing", "x", 0, .4f),
            Cfg(PageHologram, nameof(Tuning.holoSubSize), "Subtitle size", "", 8, 24),
            Cfg(PageHologram, nameof(Tuning.holoSubSlant), "Subtitle slant", "°", 0, 30),
            Cfg(PageHologram, nameof(Tuning.holoHue), "Color", "°", 0, 360),
            Cfg(PageHologram, nameof(Tuning.holoBack), "Background opacity", "", 0, 1),
            Cfg(PageHologram, nameof(Tuning.holoScan), "Scan lines", "x", 0, 3),
            Cfg(PageHologram, nameof(Tuning.holoGlow), "Text glow", "x", 0, 2),
            Cfg(PageHologram, nameof(Tuning.holoFlicker), "Flicker", "x", 0, 2),
            Cfg(PageHologram, nameof(Tuning.holoFlickerSpeed), "Flicker speed", "x", .1f, 3),
            Cfg(PageHologram, nameof(Tuning.holoGlitch), "Picture distortion", "x", 0, 3),
            Cfg(PageHologram, nameof(Tuning.holoOpenVolume), "Opening sound", "x", 0, 2),
            Cfg(PageHologram, nameof(Tuning.holoCloseVolume), "Closing sound", "x", 0, 2),
            Volume("master", "Master", () => master, v => master = v),
            Volume("music", "Music", () => music, v => music = v),
            Volume("nature", "Ambience", () => nature, v => nature = v),
            Volume("bodySounds", "Character", () => bodySounds, v => bodySounds = v),
            Volume("effects", "Effects", () => effects, v => effects = v),
        };
        list.AddRange(HintTools());
        list.AddRange(TaleTools());
        list.AddRange(ContinuationTools());
        list.AddRange(PlanTools());
        list.AddRange(HoloTools());
        list.AddRange(YardTools());
        list.AddRange(StageTools());
        list.AddRange(PlanetTools());
        list.AddRange(ClubTools());
        list.AddRange(SaveWarningTools());
        list.AddRange(PotTools());
        list.AddRange(BikeTools());
        list.AddRange(DialTools());
        list.AddRange(LandTools());
        list.AddRange(DropTools());
        list.AddRange(WorldTools());
        list.AddRange(SkyTools());
        list.AddRange(RoosterTools());
        list.AddRange(GearTools());
        list.AddRange(LavaTools());
        list.AddRange(LookHoldTools());
        list.AddRange(PenguinTools());
        list.AddRange(RichTools());
        list.AddRange(YardFadeTools());
        list.AddRange(StrikeTools());
        list.AddRange(RiderTools());
        list.AddRange(BikeCameraTools());
        list.AddRange(BeeTools());
        list.AddRange(PackRopeTools());
        list.AddRange(NoseTools());
        list.AddRange(ButterTools());
        list.AddRange(HandTools());
        list.AddRange(ErrandTools());
        list.AddRange(SnobTools());
        list.AddRange(RideGazeTools());
        list.AddRange(DroneTools());
        list.AddRange(HubTools());
        list.AddRange(AirportTools());
        list.AddRange(PlaceTools());
        list.AddRange(FuelTools());
        list.AddRange(CityKidTools());
        list.AddRange(FootballTools());
        list.AddRange(PartyTools());
        list.AddRange(GirlTools());
        list.AddRange(PalaceTools());
        list.AddRange(ArenaTools());
        list.AddRange(ReturnTools());
        list.AddRange(ShowTools());
        list.AddRange(RaceTools());
        list.AddRange(CityLifeTools());
        list.AddRange(SightTools());
        list.AddRange(VictoryTools());
        list.AddRange(BrakeTools());
        list.AddRange(RadioTools());
        list.AddRange(AirTools());
        list.AddRange(TyreTools());
        list.AddRange(PenguinVoiceTools());
        list.AddRange(EditorTools());
        list.AddRange(ScopeTools());
        list.AddRange(ColorTools());
        list.AddRange(CinemaTools());
        list.AddRange(SpaceFlightTools());
        foreach (AnimalTuning animal in animalTunings)
        {
            AnimalTuning a = animal;
            list.Add(
                Beast(
                    a,
                    "damage",
                    a.id == "wasp" ? "Rocket damage"
                        : a.id == "kingSquid" ? "Bubble damage"
                        : "Damage",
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
            list.Add(
                Beast(a, "glow", "Glow distance", "x", 0, 3, 1, () => a.glow, v => a.glow = v)
            );
            list.Add(
                Beast(
                    a,
                    "respawn",
                    "Respawn after (0 = Wildlife)",
                    "s",
                    0,
                    600,
                    0,
                    () => a.respawn,
                    v => a.respawn = v
                )
            );
            list.Add(
                Beast(
                    a,
                    "dropDay",
                    "Item drop by day (-1 = global)",
                    "%",
                    -1,
                    100,
                    -1,
                    () => a.dropDay,
                    v => a.dropDay = v,
                    true
                )
            );
            list.Add(
                Beast(
                    a,
                    "dropNight",
                    "Item drop at night (-1 = global)",
                    "%",
                    -1,
                    100,
                    -1,
                    () => a.dropNight,
                    v => a.dropNight = v,
                    true
                )
            );
            if (BossKind(a) >= 0)
                list.Add(
                    Beast(
                        a,
                        "hours",
                        "Appears (0 night, 1 day, 2 always)",
                        "",
                        0,
                        2,
                        0,
                        () => a.hours,
                        v => a.hours = v,
                        true
                    )
                );
            // Das Känguru bewegt sich nach eigenen Werten auf den Seiten Kangaroo und Kangaroo Rope
            if (a.id != "kangaroo")
            {
                AddBehaviour(list, a);
                AddBlow(list, a);
            }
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
        else if (now.kind >= KindOwl && now.kind <= KindSquid)
            Add(nameof(Species.strike), "Attack distance", "m", 2, 30);
        else
        {
            Add(nameof(Species.strike), "Attack distance", "m", .5f, 8);
            Add(nameof(Species.reach), "Extra reach", "m", 0, 4);
        }
        Add(nameof(Species.windup), "Attack windup", "s", .1f, 3);
        Add(nameof(Species.cooldown), "Attack pause", "s", .2f, 10);
        Add(nameof(Species.turn), "Turning", "x", .5f, 20);
    }

    /// <summary>Angriffsbewegung einer Tierart im Verhältnis zu den Reglern für alle Tiere auf der Seite Wildlife.</summary>
    static void AddBlow(List<Tool> list, AnimalTuning animal)
    {
        if (
            !speciesTable.TryGetValue(animal.id, out Species now)
            || !standardSpecies.TryGetValue(animal.id, out Species standard)
        )
            return;
        void Add(
            string label,
            float standardValue,
            Func<float> get,
            Action<float> set,
            string id
        ) =>
            list.Add(
                Beast(animal, id, label, "x", id == "force" ? 0 : .3f, 4, standardValue, get, set)
            );
        Add("Strike motion time", standard.swing, () => now.swing, v => now.swing = v, "swing");
        Add("Follow-through", standard.linger, () => now.linger, v => now.linger = v, "linger");
        Add("Strike strength", standard.force, () => now.force, v => now.force = v, "force");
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
        else if (animal.id == "gorilla")
        {
            Add(nameof(Tuning.apeLeap), "Leaps at the player", "", 0, 1, whole: true);
            Add(nameof(Tuning.apeLeapNear), "Leap from distance", "m", 2, 15);
            Add(nameof(Tuning.apeLeapFar), "Leap up to distance", "m", 5, 40);
            Add(nameof(Tuning.apeLeapWarning), "Leap warning", "s", .1f, 3, 1, .55f);
            Add(nameof(Tuning.apeLeapHeight), "Leap height with boots", "m", 1, 15);
            Add(nameof(Tuning.apeLeapBare), "Leap height without boots", "m", 0, 10);
            Add(nameof(Tuning.apeLeapSpeed), "Leap speed", "m/s", 3, 30, 9, 13);
            Add(nameof(Tuning.apeLeapRadius), "Landing hits within", "m", 0, 6, 1.9f, 2.7f);
            Add(nameof(Tuning.apeLeapPause), "Pause between leaps", "s", .5f, 30, 8, 4);
        }
        else if (animal.id == "rubberOwl")
        {
            Add(nameof(Tuning.owlFly), "Flying height", "m", 0, 5);
            Add(nameof(Tuning.owlKickLength), "Leg stretch", "m", 1.5f, 12, 4.4f, 6);
            Add(nameof(Tuning.owlKickTime), "Kick duration", "s", .05f, 1, .22f, .13f);
            Add(nameof(Tuning.owlPush), "Kick push", "m/s", 0, 20);
        }
        else if (animal.id == "tireSnail")
        {
            Add(nameof(Tuning.snailTurn), "Tank turning speed", "rad/s", .1f, 5);
            Add(nameof(Tuning.snailPivot), "Turns on the spot above", "rad", .1f, 3);
            Add(nameof(Tuning.snailCharge), "Run-over speed", "m/s", 3, 25, 9, 13);
            Add(nameof(Tuning.snailChargeTime), "Run-over time", "s", .3f, 4);
            Add(nameof(Tuning.snailSteer), "Run-over steering", "rad/s", 0, 4, .25f, .9f);
            Add(nameof(Tuning.snailGrip), "Track grip", "x", .1f, 3);
            Add(nameof(Tuning.snailDrift), "Drift spin", "rad/s", 0, 12);
        }
        else if (animal.id == "yeti")
        {
            Add(nameof(Tuning.yetiEveryMin), "Appears again after at least", "s", 0, 900);
            Add(nameof(Tuning.yetiEveryMax), "Appears again after at most", "s", 0, 900);
            Add(nameof(Tuning.yetiCharge), "Saw ride speed", "m/s", 2, 20, 7, 10);
            Add(nameof(Tuning.yetiChargeTime), "Saw ride time", "s", .3f, 4);
            Add(nameof(Tuning.yetiSteer), "Saw ride steering", "rad/s", 0, 4, .5f, 1.4f);
            Add(nameof(Tuning.yetiSawSize), "Saw size", "x", .5f, 2);
        }
        else if (animal.id == "kingSquid")
        {
            Add(nameof(Tuning.squidBubbles), "Bubbles per attack", "", 1, 20, 6, 12, true);
            Add(nameof(Tuning.squidBubbleSpeed), "Bubble speed", "m/s", .5f, 10, 2.6f, 4);
            Add(nameof(Tuning.squidBubbleSteer), "Bubble steering", "rad/s", 0, 6, 1.3f, 2.4f);
            Add(nameof(Tuning.squidBubbleLife), "Bubble lifetime", "s", 1, 20);
            Add(nameof(Tuning.squidBubbleSize), "Bubble size", "m", .08f, .6f);
            Add(nameof(Tuning.squidDistance), "Keeps distance", "m", 2, 20);
            Add(nameof(Tuning.bananaReach), "Hands over the banana within", "m", 1, 10);
            Add(nameof(Tuning.squidKneelTime), "Kneels down for", "s", .1f, 5);
            Add(nameof(Tuning.squidLeaveTime), "Digs in after the handover", "s", 0, 10);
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

    /// <summary>Schalter der Steuerung, auch in den Optionen einstellbar.</summary>
    static Tool Option(string id, string label, Func<bool> get, Action<bool> set)
    {
        Tool tool = Own(PageMenus, id, label, "", 0, 1, 0, () => get() ? 1 : 0, v => set(v > .5f));
        tool.key = "fernlicht." + id;
        tool.whole = true;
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
        Action<float> set,
        bool whole = false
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
        tool.whole = whole;
        return tool;
    }

    /// <summary>Alle Einstellwerte in der Reihenfolge von ToolNames.</summary>
    float[] ToolValues() => Array.ConvertAll(Tools(), tool => tool.get());

    /// <summary>Speichernamen der Einstellwerte.</summary>
    string[] ToolNames() => Array.ConvertAll(Tools(), tool => tool.key);

    /// <summary>Gespeicherter Wert, ersatzweise die Vorgabe. Laufende Werte behalten ihren Stand.</summary>
    static float ReadTool(Tool tool)
    {
        // Laufende Werte und Stufen gehören zum Spielstand, siehe Core/Fernlicht.Session.cs
        if (tool.live)
            return tool.get();
        float standard = tool.shared ? tool.get() : tool.standard;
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

    /// <summary>Ändert einen Wert sofort. Dauerhaft wird er beim Schließen des Menüs, bis dahin hilft Discard.</summary>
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
        boostSkillLevel = Mathf.Clamp(boostSkillLevel, 1, boostSkillMaxLevel);
        if (boostSkillLevel >= boostSkillMaxLevel)
            boostSkillProgress = 0;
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

    /// <summary>
    /// Sichert alle geänderten Einstellungen dauerhaft und unabhängig vom Spielstand. Läuft beim Schließen des
    /// Debug-Menüs, beim Neustart und beim Beenden, damit nichts verloren geht.
    /// </summary>
    void KeepSettings()
    {
        if (!Application.isPlaying) // die Prüfungen im Editor sollen keine Werte hinterlassen
            return;
        KeepTools();
        KeepTexts();
    }

    /// <summary>Speichert alle temporären Änderungen.</summary>
    void KeepTools()
    {
        foreach (Tool tool in Tools())
            if (tool.Changed)
            {
                if (!tool.live)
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
                PutTool(tool, FactoryValue(tool));
        SettleTools();
    }

    /// <summary>Vorgabe eines Reglers. Die Lebenspunkte füllen sich bis zum Höchstwert der Stufe.</summary>
    float FactoryValue(Tool tool) => tool.key == "solstice.life" ? maxLife : tool.standard;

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

    /// <summary>Eingebaute Schwierigkeit: 0 Cozy, 1 Standard, 2 Hard. Kamera, Menüs, Ton und laufende Werte bleiben.</summary>
    void BuiltInPreset(int level)
    {
        foreach (Tool tool in Tools())
            if (!tool.live && !tool.shared && !IsTaste(tool.page))
                PutTool(tool, level == 0 ? tool.cozy : (level == 1 ? tool.standard : tool.hard));
        SettleTools();
    }

    /// <summary>Seiten, die Geschmackssache sind und nichts mit der Schwierigkeit zu tun haben.</summary>
    static bool IsTaste(string page) =>
        page == PageCamera
        || page == PageMenus
        || page == PageHologram
        || page == "Menu Hologram"
        || page == "Menu Touch"
        || page == "Monitors";

    /// <summary>Öffnet das Debug-Menü und hält das Spiel an.</summary>
    void OpenTools()
    {
        debugResumeState = state;
        debugOpen = true;
        state = StatePaused;
        Lock(false);
    }

    /// <summary>Schließt das Debug-Menü und sichert seine Werte. Laufende Werte gehören danach wieder dem Spiel.</summary>
    void CloseTools()
    {
        KeepSettings();
        foreach (Tool tool in Tools())
            tool.touched = false;
        PlayerPrefs.Save();
        debugOpen = false;
        state = debugResumeState;
        Lock(state == StatePlaying);
        Sound("uiBack", .5f);
    }
}
