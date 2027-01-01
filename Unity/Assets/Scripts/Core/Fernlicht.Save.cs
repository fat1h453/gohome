using UnityEngine;

// Spielstand, Fortschritt und Zurücksetzen.
//
// Zwei Arten von gespeicherten Werten:
// - Spielfortschritt (Quest, Ausrüstung, Fertigkeiten, Respawnkanister, Aussehen der Figur dieses Spielstands und der
//   Augenblick mit Welt, Ort, HP, Tageszeit und Tieren, siehe Core/Fernlicht.Session.cs) schreibt
//   nur SaveSession, und die ruft nur das Terminal am Wrack auf (World/Fernlicht.Terminal.cs).
// - Einstellungen (Lautstärke, Oberfläche, Tasten, Texte, Debug-Werte, zuletzt gewähltes Aussehen) speichert ihr
//   Menü sofort.
public sealed partial class Fernlicht
{
    /// <summary>Zählt lebende Tiere einer Art.</summary>
    int Count(int kind)
    {
        int n = 0;
        for (int i = 0; i < creatures.Count; i++)
            if (creatures[i].kind == kind && creatures[i].health > 0)
                n++;
        return n;
    }

    const string LookKey = "fernlicht.savedLook"; // Aussehen der Figur im Spielstand

    bool sessionStored; // es gibt einen Spielstand

    /// <summary>Schreibt den ganzen Spielstand. Quest und Ausrüstung stecken gemeinsam in der Zahl stored.</summary>
    void SaveSession()
    {
        stored = 1 + stage * 10 + ropes + (stinger ? 4 : 0);
        PlayerPrefs.SetInt("fernlicht.hpSkillLevel", hpSkillLevel);
        PlayerPrefs.SetFloat("fernlicht.hpSkillProgress", hpSkillProgress);
        PlayerPrefs.SetInt("fernlicht.sprintSkillLevel", sprintSkillLevel);
        PlayerPrefs.SetFloat("fernlicht.sprintSkillProgress", sprintSkillProgress);
        stored += (coat ? 64000 : 0) + (rod ? 256000 : 0) + (laser ? 512000 : 0);
        SaveBoots();
        SaveEnding();
        SaveStar();
        SaveLook();
        SavePlanet();
        StoreMoment();
        savedAt = PreciseNow();
        PlayerPrefs.SetString(SavedAtKey, StampOf(savedAt.Value));
        Store(stored);
        sessionStored = true;
        oldSave = false; // liegt ab jetzt im heutigen Format vor
    }

    // Alles, was zum Spielstand gehört, auch aus älteren Versionen. Ein neuer Schlüssel für Fortschritt gehört hierher.
    static readonly string[] SessionKeys =
    {
        SessionKey,
        SavedAtKey,
        LookKey,
        PaintKey, DirtyKey, CleanKey,
        WashedKey,
        BarrierKey,
        JumpsKey,
        BikeCleanKey,
        GirlKey, FameKey,
        "fernlicht.nacht",
        "fernlicht.wild",
        "fernlicht.hpSkillLevel",
        "fernlicht.hpSkillProgress",
        "fernlicht.sprintSkillLevel",
        "fernlicht.sprintSkillProgress",
        "fernlicht.jumpBoots",
        "fernlicht.boostSkillLevel",
        "fernlicht.boostSkillProgress",
        "fernlicht.ending",
        "fernlicht.apeFollows",
        "fernlicht.playTime.0",
        "fernlicht.playTime.1",
        "fernlicht.playTime.2",
        "fernlicht.playTime.3",
        "fernlicht.playTime.4",
        "fernlicht.playTime.5",
        "fernlicht.respawnStar",
        "fernlicht.walkSkillLevel",
        "fernlicht.walkSkillProgress",
        "solstice.walkSkillLevel",
        "nacht.x",
        "nacht.z",
        "nacht.yaw",
        "nacht.ledge",
        "nacht.animals",
        "fernlicht.x",
        "fernlicht.z",
        "fernlicht.yaw",
        "fernlicht.ledge",
        "fernlicht.animals",
    };

    /// <summary>Löscht den Spielstand. Einstellungen, Tasten, Texte und Debug-Werte bleiben.</summary>
    void ForgetSession()
    {
        foreach (string key in SessionKeys)
            PlayerPrefs.DeleteKey(key);
        stored = 0;
        savedAt = null;
        sessionStored = oldSave = false;
    }

    /// <summary>Liest den Spielstand oder beginnt ohne ihn. Der gespeicherte bleibt in beiden Fällen unverändert.</summary>
    void LoadSession(bool resume)
    {
        gloveOn = true;
        rodInHand = inuitJailed = false;
        portraitOutfit = -1;
        ResetBanana();
        ResetAntenna();
        ResetDragon();
        ResetTale();
        hpSkillLevel = sprintSkillLevel = 1;
        hpSkillProgress = sprintSkillProgress = 0;
        LoadBoots(resume);
        LoadEnding(resume);
        LoadPlayTime(resume);
        LoadPlanet(resume);
        if (!resume)
            return;
        // Die Höchststufen aus dem Debug-Menü begrenzt danach LoadTuning
        hpSkillLevel = Mathf.Clamp(PlayerPrefs.GetInt("fernlicht.hpSkillLevel", 1), 1, 30);
        sprintSkillLevel = Mathf.Clamp(PlayerPrefs.GetInt("fernlicht.sprintSkillLevel", 1), 1, 30);
        hpSkillProgress = Mathf.Max(0, PlayerPrefs.GetFloat("fernlicht.hpSkillProgress", 0));
        sprintSkillProgress = Mathf.Max(
            0,
            PlayerPrefs.GetFloat("fernlicht.sprintSkillProgress", 0)
        );
        LoadLook();
    }

    /// <summary>
    /// Das zuletzt gewählte Aussehen ist eine Einstellung und ändert sich mit jedem neuen Spiel. Der Spielstand merkt
    /// sich deshalb sein eigenes, sonst sähe die Figur nach einem abgebrochenen neuen Spiel anders aus.
    /// </summary>
    void SaveLook() =>
        PlayerPrefs.SetString(
            LookKey,
            $"{characterPalette},{characterGender},{characterHairStyle},{characterHeadwear},{characterSkinTone},{characterHairTone},{characterPack},{characterShoes},{skinRgb},{hairRgb},{packRgb},{shoeRgb}"
        );

    void LoadLook()
    {
        string[] parts = PlayerPrefs.GetString(LookKey, "").Split(',');
        var look = new int[12];
        for (int i = 8; i < look.Length; i++)
            look[i] = -1; // freie Farben kamen noch später dazu
        if (parts.Length < 6)
            return; // Spielstand aus einer älteren Version
        for (int i = 0; i < Mathf.Min(look.Length, parts.Length); i++) // Rückenteil und Schuhe kamen später dazu
            if (!int.TryParse(parts[i], out look[i]))
                return;
        characterGender = look[1];
        characterHairStyle = look[2];
        characterHeadwear = look[3];
        characterSkinTone = look[4];
        characterHairTone = look[5];
        characterPack = look[6];
        characterShoes = look[7];
        (skinRgb, hairRgb, packRgb, shoeRgb) = (look[8], look[9], look[10], look[11]);
        SetCharacterPalette(look[0]);
        SetCharacterAppearance();
    }

    /// <summary>Setzt den Questschritt und füllt die Werte auf.</summary>
    void Advance(int n)
    {
        stage = n;
        Sound("reward", .72f);
        Burst(x, y + 1, z, "ember", 26, .126f);
        if (life < maxLife - 2)
            Sound("well", .49f);
        life = maxLife;
        water = 100;
        heat = 0;
    }

    /// <summary>Setzt die Spielfigur an den letzten sicheren Punkt.</summary>
    void Spawn()
    {
        x = safeX;
        z = safeZ;
        yaw = safeYaw;
        y = H(x, z);
        camY = y;
        dir = yaw;
        pitch = .272f;
        grounded = true;
        u = 0;
        w = 0;
        v = 0;
        life = maxLife * .3f;
        water = 100;
        heat = 0;
        invul = 3;
        ouch = 0;
        hit = 0;
        attack = 0;
        delay = 0;
        ResetBoost();
        walkRate = 0;
        cameraReach = 1;
        lastCameraTime = clock;
        grapple = 0;
        latch = 0;
        kick = 0;
        shake = 0;
        zoom = 0;
        tilt = 0;
        fade = 1;
        foot = 0;
        biome = Zone(x, z);
        injury = 0;
        crouch = 0;
        hand = 0;
        EndVisit();
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            e.angry = false;
            e.wind = 0;
            e.recovery = 0;
            e.timer = 0;
            e.leapWarn = e.leapSpan = e.leapPause = e.leapRest = 0;
            e.arrived = false;
            if (e.kind != KindFish)
            {
                e.x = e.ox;
                e.z = e.oz;
                e.y = HomeHeight(e);
            }
        }
    }

    /// <summary>Setzt Tiere, Quest und Ausrüstung nach einem Speichercode zurück. 0 bedeutet neues Spiel.</summary>
    void ResetWorld(int code)
    {
        lastBenchRequest = Vector3.zero;
        workCacheValid = false;
        studyPath.Clear();
        routeRetry = 0;
        stage = code == 0 ? 0 : Whole(((code - 1) % 1000) / 10);
        ropes = code == 0 ? 0 : (code - 1) % 10;
        stinger = ropes >= 4 || stage >= 2;
        ropes = ropes % 4;
        if (stage == 2)
            stage = StageGrapple;
        beeFall = 0;
        catchTime = 0;
        fireComforted = true;
        wasAtFire = false;
        healBubbleTimer = 0;
        feedbackTimer = 0;
        ResetDrops();
        bubbleId = -1;
        conversation = 0;
        speechTimer = 0;
        int flags = Whole(code / 1000);
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            e.health = e.life;
            e.death = 0;
            e.x = e.ox;
            e.z = e.oz;
            e.y = HomeHeight(e);
            e.voice = 0;
            e.flash = 0;
            e.dir = 0;
            e.stride = e.phase;
            e.pace = 0;
            e.slope = 0;
            e.respawn = 0;
            e.rising = false;
            StopPlay(e);
            if (i >= 7 && i < 13)
                flags = Whole(flags / 2);
        }
        int owned = flags;
        coat = flags % 2 == 1 || stage >= StageSuit;
        rod = Whole(flags / 4) % 2 == 1 || stage >= StageFish;
        laser = Whole(flags / 8) % 2 == 1 || stage >= StageGlove;
        if (code == 0)
            boots = false;
        // Früher galt Schritt 9 schon, wenn der Gorilla die Angel verlor. Sie liegt jetzt auf der Felsnadel.
        if (stage == StageRod && !rod)
            stage = StageGlove;
        if (stage >= 4 && stage < StageSuit)
            stage = StageGrapple;
        SettleGrapple();
        SettleEnding(code);
        // Nach dem Riesenfelsen ist die Angel zerbrochen. Ältere Spielstände, in denen sie noch vermerkt ist, behalten sie
        if (ending >= EndingFreed)
            rod = Whole(owned / 4) % 2 == 1;
        RestGorilla();
        if (stage >= StageFish)
        {
            creatures[14].health = 0;
            StartRespawn(creatures[14]);
        }
        for (int i = 0; i < motes.Count; i++)
            motes[i].ttl = 0;
        sneak = false;
        fast = false;
        moveX = 0;
        moveZ = 0;
        clock = 0;
        sceneTime = 0;
        flee = 0;
        beeX = hiveX;
        beeZ = hiveZ;
        beeY = H(hiveX, hiveZ) + 1.2f;
        ceremony = 0;
        dialog = 0;
        shoot = false;
        aim = false;
        jump = false;
        use = false;
        tap = false;
        safeX = 0;
        safeZ = 0;
        safeYaw = 0;
        peak = 0;
        if (code != 0)
        {
            safeX = 0;
            safeZ = 0;
            peak = 0;
        }
        siege = false;
        ResetBirds();
        if (oldSave)
        {
            if (peak > 0)
            {
                if (peak == 4 && stage >= 4)
                    peak = 5;
                safeX = Anchor(peak).x;
                safeZ = Anchor(peak).z;
            }
            else
            {
                safeX *= 1.34f;
                safeZ *= 1.34f;
            }
        }
        Spawn();
        ResetStar(code == 0);
        Nearby();
    }

    /// <summary>Schreibt Speichercode und Position. Nur für SaveSession.</summary>
    void Store(int value)
    {
        PlayerPrefs.SetInt("fernlicht.nacht", value);
        PlayerPrefs.SetFloat("nacht.x", safeX);
        PlayerPrefs.SetFloat("nacht.z", safeZ);
        PlayerPrefs.SetFloat("nacht.yaw", safeYaw);
        PlayerPrefs.SetInt("nacht.ledge", peak);
        PlayerPrefs.Save();
    }

    /// <summary>Liest die gespeicherte Position. Wird derzeit nirgends aufgerufen; nach dem Laden startet man am Wrack.</summary>
    void Restore()
    {
        string key = oldSave ? "fernlicht." : "nacht.";
        safeX = PlayerPrefs.GetFloat(key + "x");
        safeZ = PlayerPrefs.GetFloat(key + "z");
        safeYaw = PlayerPrefs.GetFloat(key + "yaw");
        peak = Mathf.Clamp(PlayerPrefs.GetInt(key + "ledge"), 0, 5);
    }
}
