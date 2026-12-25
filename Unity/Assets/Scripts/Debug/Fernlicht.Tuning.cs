using System.Collections.Generic;
using UnityEngine;

// Einstellbare Werte: Vorgaben, Laden, Speichern und Presets.
public sealed partial class Fernlicht
{
    class Tuning
    {
        public float sprintGate = 3.8f; // Tempo, ab dem die Sprintanimation einsetzt (m/s)
        public float sneakSpeed = 2.16f; // Tempo beim Schleichen
        public float jumpForce = 7.49f; // Absprungtempo
        public float gravity = 21.5f; // Schwerkraft
        public float accel = 14.0f; // Beschleunigung
        public float wetSpeed = 0.71f; // Tempofaktor im Wasser
        public float aimSpeed = 0.81f; // Tempofaktor beim Zielen
        public float grappleSpeed = 0.856f; // Tempo des Greifhakens
        public float cadence = 1.0f; // Schrittfrequenz
        public float xp = 1.0f; // Faktor für das Sprint-Training
        public float notice = 3.5f; // Dauer der Stufenanzeige in Sekunden
        public float arrow = 1.0f; // Größe des Stufenpfeils
        public float projection = 1.0f; // Tempo des Hologramms
        public float damage = 1.0f; // Faktor für Schaden an der Spielfigur
        public float grace = 0.91f; // Unverwundbarkeit nach einem Treffer in Sekunden
        public float laserPower = 3.0f; // Schaden der früheren Strahlenwaffe
        public float snowballPower = 3.0f; // Schaden des Schneeballs
        public float snowballFireRate = 3.0f; // Würfe pro Sekunde
        public float animalDamage = 1.0f; // Faktor für Schaden durch Tiere
        public float nightDamageMultiplier = 1.55f; // zusätzlicher Schadensfaktor bei Nacht
        public float beamRange = 49.0f; // Reichweite des Schneeballs
        public float aimRadius = 1.17f; // Zieltoleranz
        public float punchPower = 1.0f; // Schaden des Faustschlags
        public float punchReach = 2.88f; // Reichweite des Faustschlags
        public float armor = 0.65f; // zusätzliche Widerstandskraft der Tiere bei Nacht
        public float bite = 2.8f; // Trefferreichweite der Tiere
        public float guardEnabled = 1.0f; // Inuit verteidigt sich (1 = ja)
        public float guardRadius = 22.0f; // Wachradius des Inuit
        public float guardInterval = 0.48f; // Pause zwischen den Schüssen des Inuit
        public float guardDamage = 1.8f; // Schaden durch den Inuit
        public float guardTurn = 11.0f; // Drehtempo des Inuit
        public float animalCadence = 1.0f; // Schrittfrequenz der Tiere
        public float respawnTime = 30.0f; // Sekunden bis zur Wiederkehr der Tiere
        public float aggro = 1.0f; // Faktor für die Aufmerksamkeit der Tiere
        public float nightSense = 1.25f; // Faktor für die Aufmerksamkeit der Tiere bei Nacht
        public float turnRate = 1.0f; // Drehtempo der Tiere
        public float nightRush = 0.24f; // Tempozuschlag der Tiere bei Nacht
        public float patrol = 1.0f; // Tempofaktor beim Umherstreifen
        public float chase = 1.0f; // Tempofaktor bei der Verfolgung
        public float apeSpeed = 5.23f; // Tempo des Gorillas
        public float wolfSpeed = 6.24f; // Tempo der Wölfe
        public float swarmSpeed = 12.4f; // Tempo der Krabben ohne Handschuh
        public float crabSpeed = 4.8f; // Tempo der Krabben, wenn man den Handschuh hat
        public float vision = 15.0f; // Sichtweite der Biene
        public float cone = 0.26f; // Sichtfeld der Biene (1 = nur geradeaus)
        public float hearing = 1.0f; // Gehör der Biene
        public float escapeTime = 5.4f; // Fluchtdauer der Biene
        public float fishing = 5.4f; // Reichweite der Angel
        public float exposure = 1.0f; // Faktor für alle Klimaschäden
        public float jungle = 0.18f; // Lebensverlust pro Sekunde im Dschungel
        public float autumn = 0.58f; // Lebensverlust pro Sekunde im Herbst
        public float desert = 2.65f; // Lebensverlust pro Sekunde in der Wüste
        public float frost = 6.4f; // Lebensverlust pro Sekunde im Schnee ohne Anzug
        public float insulated = 0.51f; // Lebensverlust pro Sekunde im Schnee mit Anzug
        public float heating = 5.0f; // Erhitzung pro Sekunde
        public float cooling = 11.0f; // Abkühlung pro Sekunde
        public float thirst = 1.0f; // Durstfaktor
        public float hydration = 8.0f; // Wasseraufnahme pro Sekunde
        public float healing = 13.0f; // Heilung pro Sekunde
        public float healArea = 3.38f; // Radius der Heilstationen
        public float timeScale = 1.0f; // Spieltempo
        public float threatHint = 1.0f; // Stärke des Gefahrenhinweises am Bildrand
        public float lightning = 1.0f; // Häufigkeit der Blitze im Wasserbiom
        public float nightRespawn = 1.5f; // Tempo der Wiederkehr der Tiere bei Nacht
        public float weather = 2.0f; // Partikeldichte des Wetters
        public float wind = 1.0f; // Windfaktor für alle Biome
        public float snowWind = 15.6f; // Wind im Schnee
        public float sandWind = 7.2f; // Wind in der Wüste
        public float rainWind = 6.8f; // Wind im Wasserbiom
        public float leafWind = 3.26f; // Wind in Herbst und Dschungel
        public float sensitivity = 1.0f; // Kameraempfindlichkeit
        public float baseFov = 56.0f; // Sichtfeld in Grad
        public float scope = 13.0f; // Verengung des Sichtfelds beim Zielen
        public float distance = 4.43f; // Kameraabstand
        public float shoulderOffset = 0.69f; // seitlicher Kameraversatz
        public float shakeScale = 1.0f; // Kamerawackeln
        public float bob = 0.006f; // Kopfbewegung beim Laufen
        public float rollScale = 0.46f; // Kameraneigung beim Drehen
        public float kickScale = 0.105f; // Kamerabewegung beim Wurf
    }

    readonly Tuning cfg = new Tuning(); // aktuelle Einstellwerte, im Debug-Menü änderbar
    float[] debugBefore; // Werte beim Öffnen des Debug-Menüs
    bool unsavedTools; // es gibt ungespeicherte Einstellwerte
    float flushAt; // Zeitpunkt des nächsten Speicherns
    static readonly string[] toolNames =
    {
        "solstice.cfg.sprintGate",
        "solstice.life",
        "solstice.water",
        "solstice.heat",
        "solstice.invul",
        "solstice.walkSpeed",
        "solstice.sprintSpeed",
        "solstice.cfg.sneakSpeed",
        "solstice.cfg.jumpForce",
        "solstice.cfg.gravity",
        "solstice.cfg.accel",
        "solstice.cfg.wetSpeed",
        "solstice.cfg.aimSpeed",
        "solstice.cfg.grappleSpeed",
        "solstice.cfg.cadence",
        "solstice.cfg.xp",
        "solstice.cfg.notice",
        "solstice.cfg.arrow",
        "solstice.cfg.projection",
        "solstice.attackSpeed",
        "solstice.cfg.damage",
        "solstice.cfg.grace",
        "solstice.cfg.laserPower",
        "solstice.cfg.snowballPower",
        "solstice.cfg.snowballFireRate",
        "solstice.cfg.animalDamage",
        "solstice.cfg.nightDamageMultiplier",
        "solstice.cfg.beamRange",
        "solstice.cfg.aimRadius",
        "solstice.cfg.punchPower",
        "solstice.cfg.punchReach",
        "solstice.cfg.armor",
        "solstice.cfg.bite",
        "solstice.cfg.guardEnabled",
        "solstice.cfg.guardRadius",
        "solstice.cfg.guardInterval",
        "solstice.cfg.guardDamage",
        "solstice.cfg.guardTurn",
        "solstice.cfg.animalCadence",
        "solstice.cfg.respawnTime",
        "solstice.cfg.aggro",
        "solstice.cfg.turnRate",
        "solstice.cfg.nightRush",
        "solstice.cfg.patrol",
        "solstice.cfg.chase",
        "solstice.cfg.apeSpeed",
        "solstice.cfg.wolfSpeed",
        "solstice.cfg.swarmSpeed",
        "solstice.cfg.crabSpeed",
        "solstice.cfg.vision",
        "solstice.cfg.cone",
        "solstice.cfg.hearing",
        "solstice.cfg.escapeTime",
        "solstice.cfg.fishing",
        "solstice.cfg.exposure",
        "solstice.cfg.jungle",
        "solstice.cfg.autumn",
        "solstice.cfg.desert",
        "solstice.cfg.frost",
        "solstice.cfg.insulated",
        "solstice.cfg.heating",
        "solstice.cfg.cooling",
        "solstice.cfg.thirst",
        "solstice.cfg.hydration",
        "solstice.cfg.healing",
        "solstice.cfg.healArea",
        "solstice.cfg.timeScale",
        "solstice.dayCycleSeconds",
        "solstice.dayPhase",
        "solstice.fireViewDistance",
        "solstice.cfg.weather",
        "solstice.cfg.wind",
        "solstice.cfg.snowWind",
        "solstice.cfg.sandWind",
        "solstice.cfg.rainWind",
        "solstice.cfg.leafWind",
        "solstice.cfg.sensitivity",
        "solstice.cfg.baseFov",
        "solstice.cfg.scope",
        "solstice.cfg.distance",
        "solstice.cfg.shoulderOffset",
        "solstice.cfg.shakeScale",
        "solstice.cfg.bob",
        "solstice.cfg.rollScale",
        "solstice.cfg.kickScale",
        "fernlicht.master",
        "fernlicht.music",
        "fernlicht.nature",
        "fernlicht.bodySounds",
        "fernlicht.effects",
        "solstice.dayMode",
    };

    /// <summary>Alle Einstellwerte in der Reihenfolge von toolNames. Beide Listen müssen zusammenpassen.</summary>
    float[] ToolValues()
    {
        var values = new List<float>
        {
            cfg.sprintGate,
            life,
            water,
            heat,
            invul,
            walkSpeed,
            sprintSpeed,
            cfg.sneakSpeed,
            cfg.jumpForce,
            cfg.gravity,
            cfg.accel,
            cfg.wetSpeed,
            cfg.aimSpeed,
            cfg.grappleSpeed,
            cfg.cadence,
            cfg.xp,
            cfg.notice,
            cfg.arrow,
            cfg.projection,
            attackSpeed,
            cfg.damage,
            cfg.grace,
            cfg.laserPower,
            cfg.snowballPower,
            cfg.snowballFireRate,
            cfg.animalDamage,
            cfg.nightDamageMultiplier,
            cfg.beamRange,
            cfg.aimRadius,
            cfg.punchPower,
            cfg.punchReach,
            cfg.armor,
            cfg.bite,
            cfg.guardEnabled,
            cfg.guardRadius,
            cfg.guardInterval,
            cfg.guardDamage,
            cfg.guardTurn,
            cfg.animalCadence,
            cfg.respawnTime,
            cfg.aggro,
            cfg.turnRate,
            cfg.nightRush,
            cfg.patrol,
            cfg.chase,
            cfg.apeSpeed,
            cfg.wolfSpeed,
            cfg.swarmSpeed,
            cfg.crabSpeed,
            cfg.vision,
            cfg.cone,
            cfg.hearing,
            cfg.escapeTime,
            cfg.fishing,
            cfg.exposure,
            cfg.jungle,
            cfg.autumn,
            cfg.desert,
            cfg.frost,
            cfg.insulated,
            cfg.heating,
            cfg.cooling,
            cfg.thirst,
            cfg.hydration,
            cfg.healing,
            cfg.healArea,
            cfg.timeScale,
            dayCycleSeconds,
            dayPhase,
            fireViewDistance,
            cfg.weather,
            cfg.wind,
            cfg.snowWind,
            cfg.sandWind,
            cfg.rainWind,
            cfg.leafWind,
            cfg.sensitivity,
            cfg.baseFov,
            cfg.scope,
            cfg.distance,
            cfg.shoulderOffset,
            cfg.shakeScale,
            cfg.bob,
            cfg.rollScale,
            cfg.kickScale,
            master,
            music,
            nature,
            bodySounds,
            effects,
            dayMode,
        };
        foreach (AnimalTuning animal in animalTunings)
        {
            values.Add(animal.damage);
            values.Add(animal.nightDamage);
            values.Add(animal.hp);
            values.Add(animal.nightHp);
        }
        return values.ToArray();
    }

    /// <summary>Speichernamen der Einstellwerte.</summary>
    string[] ToolNames()
    {
        var names = new List<string>(toolNames);
        foreach (AnimalTuning animal in animalTunings)
        foreach (string value in new[] { "damage", "nightDamage", "hp", "nightHp" })
            names.Add("solstice.cfg.animal." + animal.id + "." + value);

        return names.ToArray();
    }

    /// <summary>Lädt gespeicherte Einstellwerte und Anzeigegrößen.</summary>
    void LoadTuning()
    {
        foreach (AnimalTuning animal in animalTunings)
        {
            string key = "solstice.cfg.animal." + animal.id + ".";
            animal.damage = PlayerPrefs.GetFloat(key + "damage", animal.damage);
            animal.nightDamage = PlayerPrefs.GetFloat(key + "nightDamage", animal.nightDamage);
            animal.hp = PlayerPrefs.GetFloat(key + "hp", animal.hp);
            animal.nightHp = PlayerPrefs.GetFloat(key + "nightHp", animal.nightHp);
        }
        hpSkillMaxLevel = Mathf.Clamp(PlayerPrefs.GetInt("fernlicht.hpSkillMaxLevel", 10), 1, 30);
        hpSkillLevel = Mathf.Clamp(
            PlayerPrefs.GetInt("fernlicht.hpSkillLevel", 1),
            1,
            hpSkillMaxLevel
        );
        hpSkillProgress = Mathf.Max(0, PlayerPrefs.GetFloat("fernlicht.hpSkillProgress", 0));
        hpSkillBaseSeconds = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.hpSkillBaseSeconds", 50),
            1,
            600
        );
        if (Mathf.Abs(hpSkillBaseSeconds - 20f) < .0001f)
            hpSkillBaseSeconds = 50f;
        hpSkillRequirementMultiplier = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.hpSkillRequirementMultiplier", 3),
            1,
            3
        );
        hpPerLevel = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.hpPerLevel", 10), 1, 100);
        maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
        sprintSkillMaxLevel = Mathf.Clamp(
            PlayerPrefs.GetInt("fernlicht.sprintSkillMaxLevel", 10),
            1,
            30
        );
        sprintSkillLevel = Mathf.Clamp(
            PlayerPrefs.GetInt("fernlicht.sprintSkillLevel", 1),
            1,
            sprintSkillMaxLevel
        );
        sprintSkillProgress = Mathf.Max(
            0,
            PlayerPrefs.GetFloat("fernlicht.sprintSkillProgress", 0)
        );
        sprintSkillBaseSeconds = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.sprintSkillBaseSeconds", 20),
            10,
            600
        );
        sprintSkillRequirementMultiplier = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.sprintSkillRequirementMultiplier", 3),
            1,
            3
        );
        sprintSkillSpeedMultiplier = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.sprintSkillSpeedMultiplier", 1.1f),
            1,
            2.5f
        );
        if (Mathf.Abs(sprintSkillSpeedMultiplier - 1.15f) < .0001f)
            sprintSkillSpeedMultiplier = 1.1f;
        hpYellowThreshold = PlayerPrefs.GetFloat("fernlicht.hpYellowThreshold", hpYellowThreshold);
        hpRedThreshold = PlayerPrefs.GetFloat("fernlicht.hpRedThreshold", hpRedThreshold);
        skillTabOffsetX = PlayerPrefs.GetFloat("fernlicht.skillTabOffsetX", skillTabOffsetX);
        skillTabOffsetY = PlayerPrefs.GetFloat("fernlicht.skillTabOffsetY", skillTabOffsetY);
        cfg.sprintGate = PlayerPrefs.GetFloat("solstice.cfg.sprintGate", cfg.sprintGate);
        life = PlayerPrefs.GetFloat("solstice.life", life);
        water = PlayerPrefs.GetFloat("solstice.water", water);
        heat = PlayerPrefs.GetFloat("solstice.heat", heat);
        invul = PlayerPrefs.GetFloat("solstice.invul", invul);
        walkSpeed = PlayerPrefs.GetFloat("solstice.walkSpeed", walkSpeed);
        sprintSpeed = PlayerPrefs.GetFloat("solstice.sprintSpeed", sprintSpeed);
        cfg.sneakSpeed = PlayerPrefs.GetFloat("solstice.cfg.sneakSpeed", cfg.sneakSpeed);
        cfg.jumpForce = PlayerPrefs.GetFloat("solstice.cfg.jumpForce", cfg.jumpForce);
        cfg.gravity = PlayerPrefs.GetFloat("solstice.cfg.gravity", cfg.gravity);
        cfg.accel = PlayerPrefs.GetFloat("solstice.cfg.accel", cfg.accel);
        cfg.wetSpeed = PlayerPrefs.GetFloat("solstice.cfg.wetSpeed", cfg.wetSpeed);
        cfg.aimSpeed = PlayerPrefs.GetFloat("solstice.cfg.aimSpeed", cfg.aimSpeed);
        cfg.grappleSpeed = PlayerPrefs.GetFloat("solstice.cfg.grappleSpeed", cfg.grappleSpeed);
        cfg.cadence = PlayerPrefs.GetFloat("solstice.cfg.cadence", cfg.cadence);
        cfg.xp = PlayerPrefs.GetFloat("solstice.cfg.xp", cfg.xp);
        cfg.notice = PlayerPrefs.GetFloat("solstice.cfg.notice", cfg.notice);
        cfg.arrow = PlayerPrefs.GetFloat("solstice.cfg.arrow", cfg.arrow);
        cfg.projection = PlayerPrefs.GetFloat("solstice.cfg.projection", cfg.projection);
        attackSpeed = PlayerPrefs.GetFloat("solstice.attackSpeed", attackSpeed);
        cfg.damage = PlayerPrefs.GetFloat("solstice.cfg.damage", cfg.damage);
        cfg.grace = PlayerPrefs.GetFloat("solstice.cfg.grace", cfg.grace);
        cfg.laserPower = PlayerPrefs.GetFloat("solstice.cfg.laserPower", cfg.laserPower);
        cfg.snowballPower = PlayerPrefs.GetFloat("solstice.cfg.snowballPower", cfg.snowballPower);
        cfg.snowballFireRate = PlayerPrefs.GetFloat(
            "solstice.cfg.snowballFireRate",
            cfg.snowballFireRate
        );
        cfg.animalDamage = PlayerPrefs.GetFloat("solstice.cfg.animalDamage", cfg.animalDamage);
        cfg.nightDamageMultiplier = PlayerPrefs.GetFloat(
            "solstice.cfg.nightDamageMultiplier",
            cfg.nightDamageMultiplier
        );
        cfg.beamRange = PlayerPrefs.GetFloat("solstice.cfg.beamRange", cfg.beamRange);
        cfg.aimRadius = PlayerPrefs.GetFloat("solstice.cfg.aimRadius", cfg.aimRadius);
        cfg.punchPower = PlayerPrefs.GetFloat("solstice.cfg.punchPower", cfg.punchPower);
        cfg.punchReach = PlayerPrefs.GetFloat("solstice.cfg.punchReach", cfg.punchReach);
        cfg.armor = PlayerPrefs.GetFloat("solstice.cfg.armor", cfg.armor);
        cfg.bite = PlayerPrefs.GetFloat("solstice.cfg.bite", cfg.bite);
        cfg.guardEnabled = PlayerPrefs.GetFloat("solstice.cfg.guardEnabled", cfg.guardEnabled);
        cfg.guardRadius = PlayerPrefs.GetFloat("solstice.cfg.guardRadius", cfg.guardRadius);
        cfg.guardInterval = PlayerPrefs.GetFloat("solstice.cfg.guardInterval", cfg.guardInterval);
        cfg.guardDamage = PlayerPrefs.GetFloat("solstice.cfg.guardDamage", cfg.guardDamage);
        cfg.guardTurn = PlayerPrefs.GetFloat("solstice.cfg.guardTurn", cfg.guardTurn);
        cfg.animalCadence = PlayerPrefs.GetFloat("solstice.cfg.animalCadence", cfg.animalCadence);
        cfg.respawnTime = PlayerPrefs.GetFloat("solstice.cfg.respawnTime", cfg.respawnTime);
        cfg.aggro = PlayerPrefs.GetFloat("solstice.cfg.aggro", cfg.aggro);
        cfg.turnRate = PlayerPrefs.GetFloat("solstice.cfg.turnRate", cfg.turnRate);
        cfg.nightRush = PlayerPrefs.GetFloat("solstice.cfg.nightRush", cfg.nightRush);
        cfg.patrol = PlayerPrefs.GetFloat("solstice.cfg.patrol", cfg.patrol);
        cfg.chase = PlayerPrefs.GetFloat("solstice.cfg.chase", cfg.chase);
        cfg.apeSpeed = PlayerPrefs.GetFloat("solstice.cfg.apeSpeed", cfg.apeSpeed);
        cfg.wolfSpeed = PlayerPrefs.GetFloat("solstice.cfg.wolfSpeed", cfg.wolfSpeed);
        cfg.swarmSpeed = PlayerPrefs.GetFloat("solstice.cfg.swarmSpeed", cfg.swarmSpeed);
        cfg.crabSpeed = PlayerPrefs.GetFloat("solstice.cfg.crabSpeed", cfg.crabSpeed);
        cfg.vision = PlayerPrefs.GetFloat("solstice.cfg.vision", cfg.vision);
        cfg.cone = PlayerPrefs.GetFloat("solstice.cfg.cone", cfg.cone);
        cfg.hearing = PlayerPrefs.GetFloat("solstice.cfg.hearing", cfg.hearing);
        cfg.escapeTime = PlayerPrefs.GetFloat("solstice.cfg.escapeTime", cfg.escapeTime);
        cfg.fishing = PlayerPrefs.GetFloat("solstice.cfg.fishing", cfg.fishing);
        cfg.exposure = PlayerPrefs.GetFloat("solstice.cfg.exposure", cfg.exposure);
        cfg.jungle = PlayerPrefs.GetFloat("solstice.cfg.jungle", cfg.jungle);
        cfg.autumn = PlayerPrefs.GetFloat("solstice.cfg.autumn", cfg.autumn);
        cfg.desert = PlayerPrefs.GetFloat("solstice.cfg.desert", cfg.desert);
        cfg.frost = PlayerPrefs.GetFloat("solstice.cfg.frost", cfg.frost);
        cfg.insulated = PlayerPrefs.GetFloat("solstice.cfg.insulated", cfg.insulated);
        cfg.heating = PlayerPrefs.GetFloat("solstice.cfg.heating", cfg.heating);
        cfg.cooling = PlayerPrefs.GetFloat("solstice.cfg.cooling", cfg.cooling);
        cfg.thirst = PlayerPrefs.GetFloat("solstice.cfg.thirst", cfg.thirst);
        cfg.hydration = PlayerPrefs.GetFloat("solstice.cfg.hydration", cfg.hydration);
        cfg.healing = PlayerPrefs.GetFloat("solstice.cfg.healing", cfg.healing);
        cfg.healArea = PlayerPrefs.GetFloat("solstice.cfg.healArea", cfg.healArea);
        cfg.timeScale = PlayerPrefs.GetFloat("solstice.cfg.timeScale", cfg.timeScale);
        dayCycleSeconds = PlayerPrefs.GetFloat("solstice.dayCycleSeconds", dayCycleSeconds);
        dayPhase = PlayerPrefs.GetFloat("solstice.dayPhase", dayPhase);
        fireViewDistance = PlayerPrefs.GetFloat("solstice.fireViewDistance", fireViewDistance);
        cfg.weather = PlayerPrefs.GetFloat("solstice.cfg.weather", cfg.weather);
        if (PlayerPrefs.GetInt("fernlicht.particleDensity2Applied", 0) == 0)
        {
            cfg.weather = 2f;
            PlayerPrefs.SetFloat("solstice.cfg.weather", 2f);
            PlayerPrefs.SetFloat("aurora.cfg.weather", 2f);
            PlayerPrefs.SetInt("fernlicht.particleDensity2Applied", 1);
            PlayerPrefs.Save();
        }
        cfg.wind = PlayerPrefs.GetFloat("solstice.cfg.wind", cfg.wind);
        cfg.snowWind = PlayerPrefs.GetFloat("solstice.cfg.snowWind", cfg.snowWind);
        cfg.sandWind = PlayerPrefs.GetFloat("solstice.cfg.sandWind", cfg.sandWind);
        cfg.rainWind = PlayerPrefs.GetFloat("solstice.cfg.rainWind", cfg.rainWind);
        cfg.leafWind = PlayerPrefs.GetFloat("solstice.cfg.leafWind", cfg.leafWind);
        cfg.sensitivity = PlayerPrefs.GetFloat("solstice.cfg.sensitivity", cfg.sensitivity);
        cfg.baseFov = PlayerPrefs.GetFloat("solstice.cfg.baseFov", cfg.baseFov);
        cfg.scope = PlayerPrefs.GetFloat("solstice.cfg.scope", cfg.scope);
        cfg.distance = PlayerPrefs.GetFloat("solstice.cfg.distance", cfg.distance);
        cfg.shoulderOffset = PlayerPrefs.GetFloat(
            "solstice.cfg.shoulderOffset",
            cfg.shoulderOffset
        );
        cfg.shakeScale = PlayerPrefs.GetFloat("solstice.cfg.shakeScale", cfg.shakeScale);
        cfg.bob = PlayerPrefs.GetFloat("solstice.cfg.bob", cfg.bob);
        cfg.rollScale = PlayerPrefs.GetFloat("solstice.cfg.rollScale", cfg.rollScale);
        cfg.kickScale = PlayerPrefs.GetFloat("solstice.cfg.kickScale", cfg.kickScale);
        AdoptOldVolume("master", ref master);
        AdoptOldVolume("music", ref music);
        AdoptOldVolume("nature", ref nature);
        AdoptOldVolume("bodySounds", ref bodySounds);
        AdoptOldVolume("effects", ref effects);
        compassScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.compassScale", 1f), .6f, 1.6f);
        tabScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.tabScale", 1f), .6f, 1.6f);
        debugScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.debugScale", 1f), .6f, 1.6f);
        escapeScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.escapeScale", 1f), .6f, 1.6f);
        dialogueScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.dialogueScale", 1f), .6f, 1.6f);
        feedbackScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.feedbackScale", 1f), .6f, 1.6f);
        characterScale = Mathf.Clamp(
            PlayerPrefs.GetFloat("fernlicht.characterScale", 1f),
            .6f,
            1.6f
        );
        resultScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.resultScale", 1f), .6f, 1.6f);
        textScale = Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht.textScale", 1f), .7f, 1.5f);
        dayMode = Whole(PlayerPrefs.GetFloat("solstice.dayMode", dayMode));
        if (beePresent)
            beeHealth =
                animalTunings[0].hp
                * Mathf.Lerp(1f, animalTunings[0].nightHp, Sat((.52f - daylight) / .32f));
        ApplyMix();
    }

    /// <summary>Merkt geänderte Einstellwerte zum Speichern vor.</summary>
    void CaptureChanges()
    {
        float[] now = ToolValues();
        string[] names = ToolNames();
        if (debugBefore != null)
            for (int k = 0; k < now.Length; k++)
                if (now[k] != debugBefore[k])
                {
                    PlayerPrefs.SetFloat(names[k], now[k]);
                    unsavedTools = true;
                    flushAt = Time.unscaledTime + .28f;
                }
        PlayerPrefs.SetInt("fernlicht.hpSkillLevel", hpSkillLevel);
        PlayerPrefs.SetInt("fernlicht.hpSkillMaxLevel", hpSkillMaxLevel);
        PlayerPrefs.SetFloat("fernlicht.hpSkillProgress", hpSkillProgress);
        PlayerPrefs.SetFloat("fernlicht.hpSkillBaseSeconds", hpSkillBaseSeconds);
        PlayerPrefs.SetFloat(
            "fernlicht.hpSkillRequirementMultiplier",
            hpSkillRequirementMultiplier
        );
        PlayerPrefs.SetFloat("fernlicht.hpPerLevel", hpPerLevel);
        PlayerPrefs.SetInt("fernlicht.sprintSkillLevel", sprintSkillLevel);
        PlayerPrefs.SetInt("fernlicht.sprintSkillMaxLevel", sprintSkillMaxLevel);
        PlayerPrefs.SetFloat("fernlicht.sprintSkillProgress", sprintSkillProgress);
        PlayerPrefs.SetFloat("fernlicht.sprintSkillBaseSeconds", sprintSkillBaseSeconds);
        PlayerPrefs.SetFloat(
            "fernlicht.sprintSkillRequirementMultiplier",
            sprintSkillRequirementMultiplier
        );
        PlayerPrefs.SetFloat("fernlicht.sprintSkillSpeedMultiplier", sprintSkillSpeedMultiplier);
        unsavedTools = true;
        flushAt = Time.unscaledTime + .28f;
        PlayerPrefs.SetFloat("fernlicht.hpYellowThreshold", hpYellowThreshold);
        PlayerPrefs.SetFloat("fernlicht.hpRedThreshold", hpRedThreshold);
        PlayerPrefs.SetFloat("fernlicht.skillTabOffsetX", skillTabOffsetX);
        PlayerPrefs.SetFloat("fernlicht.skillTabOffsetY", skillTabOffsetY);
        debugBefore = now;
    }

    /// <summary>Schreibt vorgemerkte Einstellwerte auf die Festplatte.</summary>
    void FlushTools()
    {
        if (!unsavedTools)
            return;
        PlayerPrefs.Save();
        unsavedTools = false;
    }

    /// <summary>Speichert (true) oder lädt (false) ein komplettes Preset unter den aurora-Schlüsseln.</summary>
    void Preset(bool store)
    {
        PresetValue(store, "cfg.snowballPower", ref cfg.snowballPower);
        PresetValue(store, "cfg.snowballFireRate", ref cfg.snowballFireRate);
        PresetValue(store, "cfg.animalDamage", ref cfg.animalDamage);
        PresetValue(store, "cfg.nightDamageMultiplier", ref cfg.nightDamageMultiplier);
        foreach (AnimalTuning animal in animalTunings)
        {
            string key = "cfg.animal." + animal.id + ".";
            PresetValue(store, key + "damage", ref animal.damage);
            PresetValue(store, key + "nightDamage", ref animal.nightDamage);
            PresetValue(store, key + "hp", ref animal.hp);
            PresetValue(store, key + "nightHp", ref animal.nightHp);
        }
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.sprintGate", cfg.sprintGate);
        else
            cfg.sprintGate = PlayerPrefs.GetFloat("aurora.cfg.sprintGate", cfg.sprintGate);
        if (store)
            PlayerPrefs.SetInt("aurora.mode", dayMode);
        else
            dayMode = PlayerPrefs.GetInt("aurora.mode", dayMode);
        if (store)
            PlayerPrefs.SetFloat("aurora.life", life);
        else
            life = PlayerPrefs.GetFloat("aurora.life", life);
        if (store)
            PlayerPrefs.SetFloat("aurora.water", water);
        else
            water = PlayerPrefs.GetFloat("aurora.water", water);
        if (store)
            PlayerPrefs.SetFloat("aurora.heat", heat);
        else
            heat = PlayerPrefs.GetFloat("aurora.heat", heat);
        if (store)
            PlayerPrefs.SetFloat("aurora.invul", invul);
        else
            invul = PlayerPrefs.GetFloat("aurora.invul", invul);
        if (store)
            PlayerPrefs.SetFloat("aurora.walkSpeed", walkSpeed);
        else
            walkSpeed = PlayerPrefs.GetFloat("aurora.walkSpeed", walkSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.sprintSpeed", sprintSpeed);
        else
            sprintSpeed = PlayerPrefs.GetFloat("aurora.sprintSpeed", sprintSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.sneakSpeed", cfg.sneakSpeed);
        else
            cfg.sneakSpeed = PlayerPrefs.GetFloat("aurora.cfg.sneakSpeed", cfg.sneakSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.jumpForce", cfg.jumpForce);
        else
            cfg.jumpForce = PlayerPrefs.GetFloat("aurora.cfg.jumpForce", cfg.jumpForce);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.gravity", cfg.gravity);
        else
            cfg.gravity = PlayerPrefs.GetFloat("aurora.cfg.gravity", cfg.gravity);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.accel", cfg.accel);
        else
            cfg.accel = PlayerPrefs.GetFloat("aurora.cfg.accel", cfg.accel);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.wetSpeed", cfg.wetSpeed);
        else
            cfg.wetSpeed = PlayerPrefs.GetFloat("aurora.cfg.wetSpeed", cfg.wetSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.aimSpeed", cfg.aimSpeed);
        else
            cfg.aimSpeed = PlayerPrefs.GetFloat("aurora.cfg.aimSpeed", cfg.aimSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.grappleSpeed", cfg.grappleSpeed);
        else
            cfg.grappleSpeed = PlayerPrefs.GetFloat("aurora.cfg.grappleSpeed", cfg.grappleSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.cadence", cfg.cadence);
        else
            cfg.cadence = PlayerPrefs.GetFloat("aurora.cfg.cadence", cfg.cadence);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.xp", cfg.xp);
        else
            cfg.xp = PlayerPrefs.GetFloat("aurora.cfg.xp", cfg.xp);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.notice", cfg.notice);
        else
            cfg.notice = PlayerPrefs.GetFloat("aurora.cfg.notice", cfg.notice);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.arrow", cfg.arrow);
        else
            cfg.arrow = PlayerPrefs.GetFloat("aurora.cfg.arrow", cfg.arrow);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.projection", cfg.projection);
        else
            cfg.projection = PlayerPrefs.GetFloat("aurora.cfg.projection", cfg.projection);
        if (store)
            PlayerPrefs.SetFloat("aurora.attackSpeed", attackSpeed);
        else
            attackSpeed = PlayerPrefs.GetFloat("aurora.attackSpeed", attackSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.damage", cfg.damage);
        else
            cfg.damage = PlayerPrefs.GetFloat("aurora.cfg.damage", cfg.damage);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.grace", cfg.grace);
        else
            cfg.grace = PlayerPrefs.GetFloat("aurora.cfg.grace", cfg.grace);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.laserPower", cfg.laserPower);
        else
            cfg.laserPower = PlayerPrefs.GetFloat("aurora.cfg.laserPower", cfg.laserPower);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.beamRange", cfg.beamRange);
        else
            cfg.beamRange = PlayerPrefs.GetFloat("aurora.cfg.beamRange", cfg.beamRange);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.aimRadius", cfg.aimRadius);
        else
            cfg.aimRadius = PlayerPrefs.GetFloat("aurora.cfg.aimRadius", cfg.aimRadius);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.punchPower", cfg.punchPower);
        else
            cfg.punchPower = PlayerPrefs.GetFloat("aurora.cfg.punchPower", cfg.punchPower);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.punchReach", cfg.punchReach);
        else
            cfg.punchReach = PlayerPrefs.GetFloat("aurora.cfg.punchReach", cfg.punchReach);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.armor", cfg.armor);
        else
            cfg.armor = PlayerPrefs.GetFloat("aurora.cfg.armor", cfg.armor);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.bite", cfg.bite);
        else
            cfg.bite = PlayerPrefs.GetFloat("aurora.cfg.bite", cfg.bite);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.guardEnabled", cfg.guardEnabled);
        else
            cfg.guardEnabled = Mathf.RoundToInt(
                PlayerPrefs.GetFloat("aurora.cfg.guardEnabled", cfg.guardEnabled)
            );
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.guardRadius", cfg.guardRadius);
        else
            cfg.guardRadius = PlayerPrefs.GetFloat("aurora.cfg.guardRadius", cfg.guardRadius);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.guardInterval", cfg.guardInterval);
        else
            cfg.guardInterval = PlayerPrefs.GetFloat("aurora.cfg.guardInterval", cfg.guardInterval);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.guardDamage", cfg.guardDamage);
        else
            cfg.guardDamage = PlayerPrefs.GetFloat("aurora.cfg.guardDamage", cfg.guardDamage);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.guardTurn", cfg.guardTurn);
        else
            cfg.guardTurn = PlayerPrefs.GetFloat("aurora.cfg.guardTurn", cfg.guardTurn);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.animalCadence", cfg.animalCadence);
        else
            cfg.animalCadence = PlayerPrefs.GetFloat("aurora.cfg.animalCadence", cfg.animalCadence);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.respawnTime", cfg.respawnTime);
        else
            cfg.respawnTime = PlayerPrefs.GetFloat("aurora.cfg.respawnTime", cfg.respawnTime);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.aggro", cfg.aggro);
        else
            cfg.aggro = PlayerPrefs.GetFloat("aurora.cfg.aggro", cfg.aggro);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.turnRate", cfg.turnRate);
        else
            cfg.turnRate = PlayerPrefs.GetFloat("aurora.cfg.turnRate", cfg.turnRate);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.nightRush", cfg.nightRush);
        else
            cfg.nightRush = PlayerPrefs.GetFloat("aurora.cfg.nightRush", cfg.nightRush);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.patrol", cfg.patrol);
        else
            cfg.patrol = PlayerPrefs.GetFloat("aurora.cfg.patrol", cfg.patrol);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.chase", cfg.chase);
        else
            cfg.chase = PlayerPrefs.GetFloat("aurora.cfg.chase", cfg.chase);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.apeSpeed", cfg.apeSpeed);
        else
            cfg.apeSpeed = PlayerPrefs.GetFloat("aurora.cfg.apeSpeed", cfg.apeSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.wolfSpeed", cfg.wolfSpeed);
        else
            cfg.wolfSpeed = PlayerPrefs.GetFloat("aurora.cfg.wolfSpeed", cfg.wolfSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.swarmSpeed", cfg.swarmSpeed);
        else
            cfg.swarmSpeed = PlayerPrefs.GetFloat("aurora.cfg.swarmSpeed", cfg.swarmSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.crabSpeed", cfg.crabSpeed);
        else
            cfg.crabSpeed = PlayerPrefs.GetFloat("aurora.cfg.crabSpeed", cfg.crabSpeed);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.vision", cfg.vision);
        else
            cfg.vision = PlayerPrefs.GetFloat("aurora.cfg.vision", cfg.vision);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.cone", cfg.cone);
        else
            cfg.cone = PlayerPrefs.GetFloat("aurora.cfg.cone", cfg.cone);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.hearing", cfg.hearing);
        else
            cfg.hearing = PlayerPrefs.GetFloat("aurora.cfg.hearing", cfg.hearing);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.escapeTime", cfg.escapeTime);
        else
            cfg.escapeTime = PlayerPrefs.GetFloat("aurora.cfg.escapeTime", cfg.escapeTime);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.fishing", cfg.fishing);
        else
            cfg.fishing = PlayerPrefs.GetFloat("aurora.cfg.fishing", cfg.fishing);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.exposure", cfg.exposure);
        else
            cfg.exposure = PlayerPrefs.GetFloat("aurora.cfg.exposure", cfg.exposure);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.jungle", cfg.jungle);
        else
            cfg.jungle = PlayerPrefs.GetFloat("aurora.cfg.jungle", cfg.jungle);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.autumn", cfg.autumn);
        else
            cfg.autumn = PlayerPrefs.GetFloat("aurora.cfg.autumn", cfg.autumn);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.desert", cfg.desert);
        else
            cfg.desert = PlayerPrefs.GetFloat("aurora.cfg.desert", cfg.desert);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.frost", cfg.frost);
        else
            cfg.frost = PlayerPrefs.GetFloat("aurora.cfg.frost", cfg.frost);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.insulated", cfg.insulated);
        else
            cfg.insulated = PlayerPrefs.GetFloat("aurora.cfg.insulated", cfg.insulated);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.heating", cfg.heating);
        else
            cfg.heating = PlayerPrefs.GetFloat("aurora.cfg.heating", cfg.heating);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.cooling", cfg.cooling);
        else
            cfg.cooling = PlayerPrefs.GetFloat("aurora.cfg.cooling", cfg.cooling);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.thirst", cfg.thirst);
        else
            cfg.thirst = PlayerPrefs.GetFloat("aurora.cfg.thirst", cfg.thirst);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.hydration", cfg.hydration);
        else
            cfg.hydration = PlayerPrefs.GetFloat("aurora.cfg.hydration", cfg.hydration);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.healing", cfg.healing);
        else
            cfg.healing = PlayerPrefs.GetFloat("aurora.cfg.healing", cfg.healing);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.healArea", cfg.healArea);
        else
            cfg.healArea = PlayerPrefs.GetFloat("aurora.cfg.healArea", cfg.healArea);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.timeScale", cfg.timeScale);
        else
            cfg.timeScale = PlayerPrefs.GetFloat("aurora.cfg.timeScale", cfg.timeScale);
        if (store)
            PlayerPrefs.SetFloat("aurora.dayCycleSeconds", dayCycleSeconds);
        else
            dayCycleSeconds = PlayerPrefs.GetFloat("aurora.dayCycleSeconds", dayCycleSeconds);
        if (store)
            PlayerPrefs.SetFloat("aurora.dayPhase", dayPhase);
        else
            dayPhase = PlayerPrefs.GetFloat("aurora.dayPhase", dayPhase);
        if (store)
            PlayerPrefs.SetFloat("aurora.fireViewDistance", fireViewDistance);
        else
            fireViewDistance = PlayerPrefs.GetFloat("aurora.fireViewDistance", fireViewDistance);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.weather", cfg.weather);
        else
            cfg.weather = PlayerPrefs.GetFloat("aurora.cfg.weather", cfg.weather);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.wind", cfg.wind);
        else
            cfg.wind = PlayerPrefs.GetFloat("aurora.cfg.wind", cfg.wind);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.snowWind", cfg.snowWind);
        else
            cfg.snowWind = PlayerPrefs.GetFloat("aurora.cfg.snowWind", cfg.snowWind);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.sandWind", cfg.sandWind);
        else
            cfg.sandWind = PlayerPrefs.GetFloat("aurora.cfg.sandWind", cfg.sandWind);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.rainWind", cfg.rainWind);
        else
            cfg.rainWind = PlayerPrefs.GetFloat("aurora.cfg.rainWind", cfg.rainWind);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.leafWind", cfg.leafWind);
        else
            cfg.leafWind = PlayerPrefs.GetFloat("aurora.cfg.leafWind", cfg.leafWind);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.sensitivity", cfg.sensitivity);
        else
            cfg.sensitivity = PlayerPrefs.GetFloat("aurora.cfg.sensitivity", cfg.sensitivity);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.baseFov", cfg.baseFov);
        else
            cfg.baseFov = PlayerPrefs.GetFloat("aurora.cfg.baseFov", cfg.baseFov);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.scope", cfg.scope);
        else
            cfg.scope = PlayerPrefs.GetFloat("aurora.cfg.scope", cfg.scope);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.distance", cfg.distance);
        else
            cfg.distance = PlayerPrefs.GetFloat("aurora.cfg.distance", cfg.distance);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.shoulderOffset", cfg.shoulderOffset);
        else
            cfg.shoulderOffset = PlayerPrefs.GetFloat(
                "aurora.cfg.shoulderOffset",
                cfg.shoulderOffset
            );
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.shakeScale", cfg.shakeScale);
        else
            cfg.shakeScale = PlayerPrefs.GetFloat("aurora.cfg.shakeScale", cfg.shakeScale);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.bob", cfg.bob);
        else
            cfg.bob = PlayerPrefs.GetFloat("aurora.cfg.bob", cfg.bob);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.rollScale", cfg.rollScale);
        else
            cfg.rollScale = PlayerPrefs.GetFloat("aurora.cfg.rollScale", cfg.rollScale);
        if (store)
            PlayerPrefs.SetFloat("aurora.cfg.kickScale", cfg.kickScale);
        else
            cfg.kickScale = PlayerPrefs.GetFloat("aurora.cfg.kickScale", cfg.kickScale);
        if (store)
            PlayerPrefs.SetFloat("aurora.master", master);
        else
            master = PlayerPrefs.GetFloat("aurora.master", master);
        if (store)
            PlayerPrefs.SetFloat("aurora.music", music);
        else
            music = PlayerPrefs.GetFloat("aurora.music", music);
        if (store)
            PlayerPrefs.SetFloat("aurora.nature", nature);
        else
            nature = PlayerPrefs.GetFloat("aurora.nature", nature);
        if (store)
            PlayerPrefs.SetFloat("aurora.bodySounds", bodySounds);
        else
            bodySounds = PlayerPrefs.GetFloat("aurora.bodySounds", bodySounds);
        if (store)
            PlayerPrefs.SetFloat("aurora.effects", effects);
        else
            effects = PlayerPrefs.GetFloat("aurora.effects", effects);
        if (store)
            PlayerPrefs.Save();
        else
            ApplyMix();
    }

    /// <summary>Speichert oder lädt einen einzelnen Wert des Presets.</summary>
    static void PresetValue(bool store, string key, ref float value)
    {
        if (store)
            PlayerPrefs.SetFloat("aurora." + key, value);
        else
            value = PlayerPrefs.GetFloat("aurora." + key, value);
    }

    /// <summary>
    /// Früher speicherte das Debug-Menü Lautstärken unter eigenen Schlüsseln, die das Optionsmenü überstimmten.
    /// Ein solcher Wert wird einmalig übernommen und danach gelöscht.
    /// </summary>
    static void AdoptOldVolume(string id, ref float value)
    {
        if (!PlayerPrefs.HasKey("solstice." + id))
            return;
        value = Mathf.Clamp01(PlayerPrefs.GetFloat("solstice." + id, value));
        PlayerPrefs.DeleteKey("solstice." + id);
        PlayerPrefs.SetFloat("fernlicht." + id, value);
    }
}
