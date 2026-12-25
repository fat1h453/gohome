using UnityEngine;

// Debug-Menü.
public sealed partial class Fernlicht
{
    int toolPage; // geöffnete Seite im Debug-Menü
    Vector2 toolsScroll; // Scrollposition im Debug-Menü
    float settingRow; // Höhe der nächsten Zeile im Debug-Menü

    /// <summary>Zeile im Debug-Menü mit Regler, Wert und Reset auf die Vorgabe.</summary>
    float Adjust(string label, float val, float lo, float hi, float factory, bool integer = false)
    {
        float row = settingRow;
        settingRow += 31;
        GUI.Label(new Rect(10, row, 185, 24), label);
        if (label == "Immunity seconds")
            val = Max(0, val);
        if (integer && hi == 1)
            val = MenuToggle(new Rect(204, row, 200, 25), val > .5f, "Enabled") ? 1 : 0;
        else
            val = MenuSlider(new Rect(206, row + 6, 258, 20), val, lo, hi, factory);
        if (integer)
            val = Mathf.Round(val);
        GUI.Label(new Rect(480, row, 86, 24), val.ToString("0.##"));
        if (GUI.Button(new Rect(573, row, 69, 24), "Reset"))
            return factory;
        return val;
    }

    /// <summary>Zeichnet das Debug-Menü mit allen Seiten.</summary>
    void DrawDebugMenu()
    {
        if (waitingForStatsKey && Event.current.type == EventType.KeyDown)
        {
            if (Event.current.keyCode != KeyCode.Escape && Event.current.keyCode != KeyCode.None)
            {
                statsKey = Event.current.keyCode;
                PlayerPrefs.SetInt("fernlicht.statsKey", (int)statsKey);
                PlayerPrefs.Save();
            }
            waitingForStatsKey = false;
            Event.current.Use();
        }
        var old = GUI.matrix;
        var tint = GUI.color;
        float s = Min(
            Min(1.5f, Min(Screen.width / 740f, Screen.height / 630f)) * debugScale,
            Min(Screen.width / 720f, Screen.height / 610f) * .96f
        );
        GUI.matrix =
            old
            * Matrix4x4.TRS(
                new Vector3(Screen.width * .5f - 360 * s, Screen.height * .5f - 305 * s, 0),
                Quaternion.identity,
                Vector3.one * s
            );
        GUI.color = new Color(.014f, .064f, .095f, .99f);
        GUI.DrawTexture(new Rect(0, 0, 720, 610), Texture2D.whiteTexture);
        GUI.color = new Color(.54f, 1, 1);
        string[] names = { "Jungle", "Autumn", "Desert", "Winter", "Water" };
        int alive = 0;
        foreach (var e in creatures)
            if (e.health > 0)
                alive++;
        GUI.Label(
            new Rect(18, 9, 678, 25),
            $"FERNLICHT    /    DEBUG         {names[biome]}     •     Stage {stage}     •     {alive}/{creatures.Count} alive     •     XYZ  {x:0.0}   {y:0.0}   {z:0.0}"
        );
        GUI.color = Color.white;
        GUI.Label(
            new Rect(18, 34, 680, 24),
            $"HP {life:0}      Water {water:0}      Heat {heat:0}      N {names[north]}      E {names[east]}      S {names[south]}      W {names[west]}"
        );
        int selected = MenuTabs(
            new Rect(16, 65, 688, 64),
            toolPage,
            new string[]
            {
                "Player",
                "Skills",
                "Combat",
                "Guard",
                "Wildlife",
                "Survival",
                "World",
                "Camera",
                "Audio",
                "Gear",
                "Travel",
                "Tests",
            },
            6
        );
        if (selected != toolPage)
        {
            toolPage = selected;
            toolsScroll = Vector2.zero;
        }
        int[] heights = { 490, 720, 326, 171, 1720, 388, 441, 295, 171, 364, 364, 364 };
        toolsScroll = BeginMenuScroll(
            new Rect(16, 143, 688, 401),
            toolsScroll,
            new Rect(0, 0, 655, heights[toolPage])
        );
        settingRow = 3;
        switch (toolPage)
        {
            case 0:
                maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
                life = Adjust("Health", life, 1f, maxLife, maxLife, false);
                water = Adjust("Water", water, 0f, 100f, 100f, false);
                heat = Adjust("Body heat", heat, 0f, 100f, 0f, false);
                invul = Adjust("Immunity seconds", invul, 0f, 120f, 0f, false);
                walkSpeed = Adjust("Walk speed", walkSpeed, 1.5f, 8f, 2f, false);
                cfg.sprintGate = Adjust("Sprint blend (m/s)", cfg.sprintGate, 1.5f, 15f, 3.8f);
                sprintSpeed = Adjust("Sprint speed", sprintSpeed, 3f, 15f, 4f, false);
                cfg.sneakSpeed = Adjust("Sneaking", cfg.sneakSpeed, .3f, 5f, 2.16f, false);
                cfg.jumpForce = Adjust("Jump impulse", cfg.jumpForce, 2f, 15f, 7.49f, false);
                cfg.gravity = Adjust("Gravity", cfg.gravity, 5f, 45f, 21.5f, false);
                cfg.accel = Adjust("Acceleration", cfg.accel, 1f, 45f, 14f, false);
                cfg.wetSpeed = Adjust("Water speed factor", cfg.wetSpeed, .2f, 2f, .71f, false);
                cfg.aimSpeed = Adjust("Aiming movement", cfg.aimSpeed, .1f, 1f, .81f, false);
                cfg.grappleSpeed = Adjust(
                    "Grapple travel",
                    cfg.grappleSpeed,
                    .25f,
                    3f,
                    .856f,
                    false
                );
                cfg.cadence = Adjust("Gait frequency", cfg.cadence, .5f, 2f, 1f, false);
                break;
            case 1:
                hpSkillLevel = Mathf.RoundToInt(
                    Adjust("HP skill level", hpSkillLevel, 1f, 30f, 1f, true)
                );
                hpSkillMaxLevel = Mathf.RoundToInt(
                    Adjust("HP level cap", hpSkillMaxLevel, 1f, 30f, 10f, true)
                );
                hpSkillBaseSeconds = Adjust(
                    "Healed HP per level",
                    hpSkillBaseSeconds,
                    1f,
                    600f,
                    50f,
                    false
                );
                hpSkillRequirementMultiplier = Adjust(
                    "HP requirement factor",
                    hpSkillRequirementMultiplier,
                    1f,
                    3f,
                    3f,
                    false
                );
                hpPerLevel = Adjust("HP gained per level", hpPerLevel, 1f, 100f, 10f, false);
                maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
                life = Min(life, maxLife);
                hpYellowThreshold = Adjust(
                    "HP yellow threshold",
                    hpYellowThreshold,
                    .05f,
                    .95f,
                    .5f,
                    false
                );
                hpRedThreshold = Adjust("HP red threshold", hpRedThreshold, .01f, .8f, .2f, false);
                skillTabOffsetX = Adjust(
                    "Tab horizontal position",
                    skillTabOffsetX,
                    -500f,
                    500f,
                    0f,
                    false
                );
                skillTabOffsetY = Adjust(
                    "Tab vertical position",
                    skillTabOffsetY,
                    -400f,
                    400f,
                    0f,
                    false
                );
                sprintSkillLevel = Mathf.RoundToInt(
                    Adjust("Sprint skill level", sprintSkillLevel, 1f, 30f, 1f, true)
                );
                sprintSkillMaxLevel = Mathf.RoundToInt(
                    Adjust("Sprint level cap", sprintSkillMaxLevel, 1f, 30f, 10f, true)
                );
                sprintSkillBaseSeconds = Adjust(
                    "Sprint first level seconds",
                    sprintSkillBaseSeconds,
                    10f,
                    600f,
                    20f,
                    false
                );
                sprintSkillRequirementMultiplier = Adjust(
                    "Sprint time factor",
                    sprintSkillRequirementMultiplier,
                    1f,
                    3f,
                    3f,
                    false
                );
                sprintSkillSpeedMultiplier = Adjust(
                    "Sprint speed multiplier",
                    sprintSkillSpeedMultiplier,
                    1f,
                    1.25f,
                    1.1f,
                    false
                );
                sprintSkillLevel = Mathf.Clamp(sprintSkillLevel, 1, sprintSkillMaxLevel);
                if (sprintSkillLevel >= sprintSkillMaxLevel)
                    sprintSkillProgress = 0;
                cfg.xp = Adjust("Training rate", cfg.xp, 0f, 25f, 1f, false);
                cfg.notice = Adjust("Arrow duration", cfg.notice, 1f, 12f, 3.5f, false);
                cfg.arrow = Adjust("Arrow size", cfg.arrow, .6f, 2f, 1f, false);
                cfg.projection = Adjust("Projection speed", cfg.projection, .2f, 2f, 1f, false);
                break;
            case 2:
                attackSpeed = Adjust("Attack speed", attackSpeed, .5f, 3f, 1f, false);
                cfg.damage = Adjust("Player damage", cfg.damage, 0f, 4f, 1f, false);
                cfg.grace = Adjust("Hit immunity", cfg.grace, .05f, 5f, .91f, false);
                cfg.snowballPower = Adjust(
                    "Snowball damage",
                    cfg.snowballPower,
                    .1f,
                    20f,
                    3f,
                    false
                );
                cfg.snowballFireRate = Adjust(
                    "Snowball shots per second",
                    cfg.snowballFireRate,
                    .5f,
                    10f,
                    3f,
                    false
                );
                cfg.animalDamage = Adjust("Animal damage", cfg.animalDamage, 0f, 4f, 1f, false);
                cfg.nightDamageMultiplier = Adjust(
                    "Animal night damage x",
                    cfg.nightDamageMultiplier,
                    1f,
                    5f,
                    1.55f,
                    false
                );
                cfg.beamRange = Adjust("Snowball range", cfg.beamRange, 5f, 100f, 49f, false);
                cfg.aimRadius = Adjust(
                    "Snowball aim tolerance",
                    cfg.aimRadius,
                    .1f,
                    3f,
                    1.17f,
                    false
                );
                cfg.punchPower = Adjust("Punch damage", cfg.punchPower, .2f, 12f, 1f, false);
                cfg.punchReach = Adjust("Melee reach", cfg.punchReach, 1f, 6f, 2.88f, false);
                cfg.armor = Adjust("Night armor", cfg.armor, 0f, 3f, .65f, false);
                cfg.bite = Adjust("Enemy hit range", cfg.bite, 1f, 5f, 2.8f, false);
                break;
            case 3:
                cfg.guardEnabled = Mathf.RoundToInt(
                    Adjust("Inuit defense", cfg.guardEnabled, 0f, 1f, 1f, true)
                );
                cfg.guardRadius = Adjust("Detection radius", cfg.guardRadius, 2f, 55f, 22f, false);
                cfg.guardInterval = Adjust(
                    "Shot interval",
                    cfg.guardInterval,
                    .16f,
                    3f,
                    .48f,
                    false
                );
                cfg.guardDamage = Adjust("Snowball damage", cfg.guardDamage, .3f, 15f, 1.8f, false);
                cfg.guardTurn = Adjust("Aim response", cfg.guardTurn, 2f, 30f, 11f, false);
                break;
            case 4:
                cfg.animalCadence = Adjust(
                    "Animal gait rate",
                    cfg.animalCadence,
                    .25f,
                    2f,
                    1f,
                    false
                );
                cfg.respawnTime = Adjust("Respawn seconds", cfg.respawnTime, 4f, 240f, 30f, false);
                cfg.aggro = Adjust("Alert radius", cfg.aggro, .1f, 4f, 1f, false);
                cfg.turnRate = Adjust("Steering", cfg.turnRate, .1f, 3f, 1f, false);
                cfg.nightRush = Adjust("Night speed bonus", cfg.nightRush, 0f, 2f, .24f, false);
                cfg.patrol = Adjust("Patrol speed", cfg.patrol, 0f, 3f, 1f, false);
                cfg.chase = Adjust("Pursuit speed", cfg.chase, 0f, 3f, 1f, false);
                cfg.apeSpeed = Adjust("Gorilla speed", cfg.apeSpeed, 1f, 15f, 5.23f, false);
                cfg.wolfSpeed = Adjust("Wolf speed", cfg.wolfSpeed, 1f, 15f, 6.24f, false);
                cfg.swarmSpeed = Adjust("Crab rush", cfg.swarmSpeed, 1f, 20f, 12.4f, false);
                cfg.crabSpeed = Adjust("Crabs vs laser", cfg.crabSpeed, 1f, 15f, 4.8f, false);
                cfg.vision = Adjust("Bee sight range", cfg.vision, 2f, 30f, 15f, false);
                cfg.cone = Adjust("Bee view threshold", cfg.cone, -.95f, .99f, .26f, false);
                cfg.hearing = Adjust("Bee hearing", cfg.hearing, 0f, 2f, 1f, false);
                cfg.escapeTime = Adjust("Bee escape seconds", cfg.escapeTime, 1f, 15f, 5.4f, false);
                cfg.fishing = Adjust("Fishing reach", cfg.fishing, 2f, 14f, 5.4f, false);
                foreach (AnimalTuning animal in animalTunings)
                {
                    animal.damage = Adjust(
                        animal.label + " damage",
                        animal.damage,
                        0f,
                        100f,
                        animal.defaultDamage,
                        false
                    );
                    animal.nightDamage = Adjust(
                        animal.label + " night damage x",
                        animal.nightDamage,
                        0f,
                        8f,
                        1.55f,
                        false
                    );
                    animal.hp = Adjust(
                        animal.label + " HP",
                        animal.hp,
                        .1f,
                        100f,
                        animal.defaultHp,
                        false
                    );
                    animal.nightHp = Adjust(
                        animal.label + " night HP x",
                        animal.nightHp,
                        .1f,
                        8f,
                        1f,
                        false
                    );
                }
                break;
            case 5:
                cfg.exposure = Adjust("Climate damage", cfg.exposure, 0f, 4f, 1f, false);
                cfg.jungle = Adjust("Jungle drain", cfg.jungle, 0f, 4f, .18f, false);
                cfg.autumn = Adjust("Autumn drain", cfg.autumn, 0f, 4f, .58f, false);
                cfg.desert = Adjust("Desert drain", cfg.desert, 0f, 10f, 2.65f, false);
                cfg.frost = Adjust("Cold drain", cfg.frost, 0f, 15f, 6.4f, false);
                cfg.insulated = Adjust("Winter suit drain", cfg.insulated, 0f, 5f, .51f, false);
                cfg.heating = Adjust("Heating", cfg.heating, 0f, 25f, 5f, false);
                cfg.cooling = Adjust("Cooling", cfg.cooling, 0f, 25f, 11f, false);
                cfg.thirst = Adjust("Thirst rate", cfg.thirst, 0f, 4f, 1f, false);
                cfg.hydration = Adjust("Rehydration", cfg.hydration, 0f, 25f, 8f, false);
                cfg.healing = Adjust("Healing per second", cfg.healing, 0f, 50f, 13f, false);
                cfg.healArea = Adjust("Healing radius", cfg.healArea, 1f, 12f, 3.38f, false);
                break;
            case 6:
                GUI.Label(new Rect(10, 4, 236, 25), "World seed   " + worldSeed);
                seedEntry = GUI.TextField(new Rect(218, 4, 138, 26), seedEntry, 9);
                if (MenuButton(new Rect(363, 4, 129, 26), "Apply seed"))
                {
                    if (int.TryParse(seedEntry, out int value) && value > 0)
                        pendingWorld = value;
                    else
                        seedNote = "Use a positive seed with up to 9 digits.";
                }
                if (MenuButton(new Rect(496, 4, 147, 26), "New random seed"))
                    pendingWorld = 0;
                GUI.Label(
                    new Rect(10, 34, 642, 26),
                    seedNote == ""
                        ? "Rebuild at the crash site with your current gear and progress."
                        : seedNote
                );
                if (MenuButton(new Rect(10, 63, 191, 27), "Automatic"))
                    SetDayMode(0);
                if (MenuButton(new Rect(210, 63, 191, 27), "Day"))
                    SetDayMode(1);
                if (MenuButton(new Rect(410, 63, 191, 27), "Night"))
                    SetDayMode(2);
                settingRow = 102;
                cfg.timeScale = Adjust("Simulation speed", cfg.timeScale, .05f, 3f, 1f, false);
                dayCycleSeconds = Adjust("Day length", dayCycleSeconds, 60f, 1800f, 1200f, false);
                dayPhase = Adjust("Time of day", dayPhase, 0f, 1f, 0f, false);
                fireViewDistance = Adjust(
                    "Station visibility",
                    fireViewDistance,
                    5f,
                    10000f,
                    2000f,
                    false
                );
                cfg.weather = Adjust("Particle density", cfg.weather, 0f, 2f, 2f, false);
                cfg.wind = Adjust("Wind speed", cfg.wind, 0f, 3f, 1f, false);
                cfg.snowWind = Adjust("Blizzard wind", cfg.snowWind, 0f, 38f, 15.6f, false);
                cfg.sandWind = Adjust("Desert wind", cfg.sandWind, 0f, 30f, 7.2f, false);
                cfg.rainWind = Adjust("Water wind", cfg.rainWind, 0f, 30f, 6.8f, false);
                cfg.leafWind = Adjust("Leaf wind", cfg.leafWind, 0f, 20f, 3.26f, false);
                break;
            case 7:
                cfg.sensitivity = Adjust("Look sensitivity", cfg.sensitivity, .1f, 4f, 1f, false);
                cfg.baseFov = Adjust("Field of view", cfg.baseFov, 40f, 95f, 56f, false);
                cfg.scope = Adjust("Aim FOV reduction", cfg.scope, 0f, 26f, 13f, false);
                cfg.distance = Adjust("Follow distance", cfg.distance, 2.5f, 9f, 4.43f, false);
                cfg.shoulderOffset = Adjust(
                    "Shoulder offset",
                    cfg.shoulderOffset,
                    -1.6f,
                    1.6f,
                    .69f,
                    false
                );
                cfg.shakeScale = Adjust("Camera shake", cfg.shakeScale, 0f, 3f, 1f, false);
                cfg.bob = Adjust("Head bob", cfg.bob, 0f, .04f, .006f, false);
                cfg.rollScale = Adjust("Turn roll", cfg.rollScale, 0f, 2f, .46f, false);
                cfg.kickScale = Adjust(
                    "Snowball throw motion",
                    cfg.kickScale,
                    0f,
                    .5f,
                    .105f,
                    false
                );
                break;
            case 8:
                master = Adjust("Master", master, 0f, 1f, 1f, false);
                music = Adjust("Music", music, 0f, 1f, 1f, false);
                nature = Adjust("Environment", nature, 0f, 1f, 1f, false);
                bodySounds = Adjust("Character", bodySounds, 0f, 1f, 1f, false);
                effects = Adjust("Effects", effects, 0f, 1f, 1f, false);
                break;
            case 9:
                if (MenuButton(new Rect(8, 9, 207, 44), "Winter suit"))
                {
                    GrantDebugItems(0);
                }
                if (MenuButton(new Rect(223, 9, 207, 44), "Fishing rod"))
                {
                    GrantDebugItems(1);
                }
                if (MenuButton(new Rect(438, 9, 207, 44), "Snowball glove"))
                {
                    GrantDebugItems(2);
                }
                if (MenuButton(new Rect(8, 61, 207, 44), "Grapple"))
                {
                    GrantDebugItems(3);
                }
                if (MenuButton(new Rect(223, 61, 207, 44), "All gear"))
                {
                    GrantDebugItems(4);
                }
                if (MenuButton(new Rect(438, 61, 207, 44), "Original"))
                {
                    SetCharacterPalette(0);
                }
                if (MenuButton(new Rect(8, 113, 207, 44), "Glacier"))
                {
                    SetCharacterPalette(1);
                }
                if (MenuButton(new Rect(223, 113, 207, 44), "Dune"))
                {
                    SetCharacterPalette(2);
                }
                if (MenuButton(new Rect(438, 113, 207, 44), "Canopy"))
                {
                    SetCharacterPalette(3);
                }
                GUI.Label(
                    new Rect(8, 184, 625, 52),
                    $"Suit {coat}    Rod {rod}    Snowball glove {laser}    Grapple {ropes >= 3}    Palette {CharacterPaletteNames[characterPalette]}"
                );
                break;
            case 10:
                if (MenuButton(new Rect(438, 217, 207, 44), "Jungle pool"))
                    WarpTo(poolX, poolZ + 10, 0);
                if (MenuButton(new Rect(8, 9, 207, 44), "Wreck"))
                {
                    WarpTo(0, 0, 0);
                }
                if (MenuButton(new Rect(223, 9, 207, 44), "Gorilla"))
                {
                    WarpTo(apeX, apeZ + 5, 0);
                }
                if (MenuButton(new Rect(438, 9, 207, 44), "Bee"))
                {
                    WarpTo(hiveX, hiveZ + 5, 0);
                }
                if (MenuButton(new Rect(8, 61, 207, 44), "Rope A"))
                {
                    WarpTo(ropeAX, ropeAZ + 1, 0);
                }
                if (MenuButton(new Rect(223, 61, 207, 44), "Rope B"))
                {
                    WarpTo(ropeBX, ropeBZ + 1, 0);
                }
                if (MenuButton(new Rect(438, 61, 207, 44), "Inuit"))
                {
                    WarpTo(nx, nz + 2, 0);
                }
                if (MenuButton(new Rect(8, 113, 207, 44), "Fishing pond"))
                {
                    WarpTo(RX(4, pondA + 10, pondC), RZ(4, pondA + 10, pondC), 0);
                }
                if (MenuButton(new Rect(223, 113, 207, 44), "Chest"))
                {
                    WarpTo(boxX, boxZ + 2, 5);
                }
                if (MenuButton(new Rect(438, 113, 207, 44), "Gate"))
                {
                    WarpTo(Anchor(0).x, Anchor(0).z, 0);
                }
                if (MenuButton(new Rect(8, 165, 207, 44), "Ledge 1"))
                {
                    WarpTo(Anchor(1).x, Anchor(1).z, 1);
                }
                if (MenuButton(new Rect(223, 165, 207, 44), "Ledge 2"))
                {
                    WarpTo(Anchor(2).x, Anchor(2).z, 2);
                }
                if (MenuButton(new Rect(438, 165, 207, 44), "Ledge 3"))
                {
                    WarpTo(Anchor(3).x, Anchor(3).z, 3);
                }
                if (MenuButton(new Rect(8, 217, 207, 44), "Ledge 4"))
                {
                    WarpTo(Anchor(4).x, Anchor(4).z, 4);
                }
                if (MenuButton(new Rect(223, 217, 207, 44), "Ledge 5"))
                {
                    WarpTo(Anchor(5).x, Anchor(5).z, 5);
                }
                break;
            case 11:
                if (MenuButton(new Rect(8, 9, 207, 44), "Auto cycle"))
                {
                    SetDayMode(0);
                }
                if (MenuButton(new Rect(223, 9, 207, 44), "Day"))
                {
                    SetDayMode(1);
                }
                if (MenuButton(new Rect(438, 9, 207, 44), "Night"))
                {
                    SetDayMode(2);
                }
                if (MenuButton(new Rect(8, 61, 207, 44), "Refill"))
                {
                    life = maxLife;
                    heat = 0;
                    water = 100;
                    injury = 0;
                }
                if (MenuButton(new Rect(223, 61, 207, 44), "Sprint level up"))
                {
                    sprintSkillLevel = Whole(Min(sprintSkillMaxLevel, sprintSkillLevel + 1));
                    sprintSkillProgress = 0;
                    skillLevelUpToast = cfg.notice;
                    orbLevelUpType = 1;
                    Sound("reward", .72f);
                }
                if (MenuButton(new Rect(438, 61, 207, 44), "Preview arrow"))
                {
                    skillLevelUpToast = cfg.notice;
                }
                if (MenuButton(new Rect(8, 113, 207, 44), "Show hologram"))
                {
                    skillStatsOpen = true;
                }
                if (MenuButton(new Rect(223, 113, 207, 44), "Wolf encounter"))
                {
                    TestWolf();
                }
                if (MenuButton(new Rect(438, 113, 207, 44), "Return bee"))
                {
                    flee = 0;
                    beeX = hiveX;
                    beeZ = hiveZ;
                }
                if (MenuButton(new Rect(8, 165, 207, 44), "Revive animals"))
                {
                    ReviveAll();
                }
                if (MenuButton(new Rect(223, 165, 207, 44), "Heal wolves"))
                {
                    for (int q = 7; q <= 9; q++)
                        Revive(q);
                }
                if (MenuButton(new Rect(438, 165, 207, 44), "Clear cooldowns"))
                {
                    attack = 0;
                    invul = 0;
                    inuitShotCooldown = 0;
                    latch = 0;
                }
                if (
                    MenuButton(
                        new Rect(8, 217, 207, 44),
                        waitingForStatsKey ? "Press a key…" : $"V-tistics key: {statsKey}"
                    )
                )
                    waitingForStatsKey = true;
                break;
        }
        EndMenuScroll();
        sprintSpeed = Max(walkSpeed, sprintSpeed);
        if (toolPage == 8)
            ApplyMix();
        if (MenuButton(new Rect(16, 557, 135, 34), "Store preset"))
            Preset(true);
        if (MenuButton(new Rect(155, 557, 135, 34), "Load preset"))
            Preset(false);
        if (MenuButton(new Rect(294, 557, 132, 34), "Checkpoint"))
        {
            safeX = x;
            safeZ = z;
            safeYaw = yaw;
            Save();
        }
        if (MenuButton(new Rect(430, 557, 135, 34), "Respawn"))
            Spawn();
        if (MenuButton(new Rect(569, 557, 135, 34), "Resume   /   P"))
        {
            CaptureChanges();
            FlushTools();
            debugOpen = false;
            state = debugResumeState;
            Lock(state == StatePlaying);
        }
        CaptureChanges();
        GUI.matrix = old;
        GUI.color = tint;
    }

    /// <summary>Gibt Ausrüstung zum Testen.</summary>
    void GrantDebugItems(int item)
    {
        if (item == 4)
        {
            bool remove = coat && rod && laser && ropes >= 3;
            coat = rod = laser = !remove;
            ropes = remove ? 0 : 3;
            stinger = !remove;
        }
        else if (item == 0)
            coat = !coat;
        else if (item == 1)
        {
            rod = !rod;
            rodDropped = false;
        }
        else if (item == 2)
            laser = !laser;
        else if (item == 3)
        {
            bool remove = ropes >= 3;
            ropes = remove ? 0 : 3;
            stinger = !remove;
        }
        Save();
    }
}
