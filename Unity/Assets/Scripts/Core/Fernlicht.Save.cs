using UnityEngine;

// Spielstand, Fortschritt und Zurücksetzen.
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

    /// <summary>Speichert Quest, Ausrüstung und Fertigkeiten. Quest und Ausrüstung stecken gemeinsam in der Zahl stored.</summary>
    void Save()
    {
        stored = 1 + stage * 10 + ropes + (stinger ? 4 : 0);
        PlayerPrefs.SetInt("fernlicht.hpSkillLevel", hpSkillLevel);
        PlayerPrefs.SetFloat("fernlicht.hpSkillProgress", hpSkillProgress);
        PlayerPrefs.SetFloat("fernlicht.hpSkillBaseSeconds", hpSkillBaseSeconds);
        PlayerPrefs.SetFloat(
            "fernlicht.hpSkillRequirementMultiplier",
            hpSkillRequirementMultiplier
        );
        PlayerPrefs.SetFloat("fernlicht.hpPerLevel", hpPerLevel);
        PlayerPrefs.SetInt("fernlicht.hpSkillMaxLevel", hpSkillMaxLevel);
        PlayerPrefs.SetInt("fernlicht.sprintSkillLevel", sprintSkillLevel);
        PlayerPrefs.SetFloat("fernlicht.sprintSkillProgress", sprintSkillProgress);
        PlayerPrefs.SetFloat("fernlicht.sprintSkillBaseSeconds", sprintSkillBaseSeconds);
        PlayerPrefs.SetFloat(
            "fernlicht.sprintSkillRequirementMultiplier",
            sprintSkillRequirementMultiplier
        );
        PlayerPrefs.SetFloat("fernlicht.sprintSkillSpeedMultiplier", sprintSkillSpeedMultiplier);
        PlayerPrefs.SetInt("fernlicht.sprintSkillMaxLevel", sprintSkillMaxLevel);
        stored +=
            (coat ? 64000 : 0)
            + (rod ? 256000 : 0)
            + (laser ? 512000 : 0)
            + (rodDropped ? 1024000 : 0);
        Store(stored);
        autoSave = 7;
    }

    /// <summary>Setzt den Questschritt, speichert und füllt die Werte auf.</summary>
    void Advance(int n)
    {
        stage = n;
        Save();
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
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            e.angry = false;
            e.wind = 0;
            e.recovery = 0;
            e.timer = 0;
            if (e.kind != KindFish)
            {
                e.x = e.ox;
                e.z = e.oz;
                e.y = H(e.x, e.z);
            }
        }
    }

    /// <summary>Setzt Tiere, Quest und Ausrüstung nach einem Speichercode zurück. 0 bedeutet neues Spiel.</summary>
    void ResetWorld(int code)
    {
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
        dropX = apeX;
        dropZ = apeZ;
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
            e.y = e.kind == KindFish ? -.966f : H(e.x, e.z);
            e.voice = 0;
            e.flash = 0;
            e.dir = 0;
            e.stride = e.phase;
            e.pace = 0;
            e.slope = 0;
            e.respawn = 0;
            if (i >= 7 && i < 13)
                flags = Whole(flags / 2);
        }
        coat = flags % 2 == 1 || stage >= StageSuit;
        rod = Whole(flags / 4) % 2 == 1 || stage >= StageFish;
        laser = Whole(flags / 8) % 2 == 1 || stage >= StageGlove;
        rodDropped = (Whole(flags / 16) % 2 == 1 || stage == StageRod) && !rod;
        if (stage >= 4 && stage < StageSuit)
            stage = StageGrapple;
        if (rodDropped || rod || stage >= StageRod)
        {
            creatures[13].health = 0;
            creatures[13].respawn = cfg.respawnTime;
        }
        if (stage >= StageFish)
        {
            creatures[14].health = 0;
            creatures[14].respawn = cfg.respawnTime;
        }
        if (stage >= StageRescue)
            rod = false;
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
        if (rodDropped)
        {
            dropX = apeX;
            dropZ = apeZ;
        }
        if (code != 0)
        {
            safeX = 0;
            safeZ = 0;
            peak = 0;
        }
        siege = false;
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
        Nearby();
    }

    /// <summary>Schreibt Speichercode und Position.</summary>
    void Store(int value)
    {
        PlayerPrefs.SetInt("fernlicht.nacht", value);
        PlayerPrefs.SetFloat("nacht.x", safeX);
        PlayerPrefs.SetFloat("nacht.z", safeZ);
        PlayerPrefs.SetFloat("nacht.yaw", safeYaw);
        PlayerPrefs.SetFloat("nacht.dropX", dropX);
        PlayerPrefs.SetFloat("nacht.dropZ", dropZ);
        PlayerPrefs.SetInt("nacht.ledge", peak);
        PlayerPrefs.Save();
    }

    /// <summary>Liest die gespeicherte Position. Wird derzeit nirgends aufgerufen; nach dem Laden startet man am Wrack.</summary>
    void Restore()
    {
        if (rodDropped)
        {
            dropX = PlayerPrefs.GetFloat("nacht.dropX", -32);
            dropZ = PlayerPrefs.GetFloat("nacht.dropZ", 24);
        }
        string key = oldSave ? "fernlicht." : "nacht.";
        safeX = PlayerPrefs.GetFloat(key + "x");
        safeZ = PlayerPrefs.GetFloat(key + "z");
        safeYaw = PlayerPrefs.GetFloat(key + "yaw");
        peak = Mathf.Clamp(PlayerPrefs.GetInt(key + "ledge"), 0, 5);
    }
}
