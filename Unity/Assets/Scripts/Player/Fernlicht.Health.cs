using UnityEngine;

// Schaden, Tod und Fertigkeitsstufen.
public sealed partial class Fernlicht
{
    /// <summary>Fügt der Spielfigur Schaden zu, sofern sie nicht gerade unverwundbar ist.</summary>
    void Pain(float damage)
    {
        if (state != StatePlaying || invul > 0 || grapple > 0)
            return;
        if (cfg.damage <= 0)
            return;
        life -= damage * cfg.damage;
        ouch = .33f;
        invul = cfg.grace;
        shake = .164f;
        Sound(Rand(0, 1) < .5f ? "pain0" : "pain1", .74f);
        if (damage != 6 && damage != 10)
            Sound("thump", .69f);
        else if (damage == 6 && heat >= 99)
            Sound("burn", .36f);
        if (feedbackTimer <= 0)
            Feedback(Txt("feedback.pain"), 1.55f, false);
        if (life <= 0)
        {
            BeginDeath();
        }
    }

    /// <summary>
    /// Startet die Todessequenz oder die Rettung: Ein getragener Respawnkanister hilft zuerst, direkt am Todesort. Ein
    /// platzierter wird erst verwendet, wenn die Figur keinen bei sich trägt.
    /// </summary>
    void BeginDeath()
    {
        // Ein Kanister aus der anderen Welt hilft an Ort und Stelle. Trüge er die Figur dorthin, bräche die Reise ab, und
        // der Drache käme kein zweites Mal
        if (!starOwned && starPlaced && RealmPoint(starAt.x) != InRealm)
        {
            starPlaced = false;
            starOwned = true;
            petAt = PetPlace();
        }
        bool yard = InYard;
        AbortExcursion();
        if (yard && starOwned)
            returnStage = YardFree; // der Kanister hilft an Ort und Stelle
        burnLeft = 0;
        if (starOwned)
        {
            BeginRevival();
            return;
        }
        if (starPlaced)
        {
            BeginRescue();
            return;
        }
        state = StateDying;
        deathTimer = 0;
        life = 0;
        Lock(false);
        Choke();
    }

    bool loadingSave; // nach dem Tod wird gleich der letzte Spielstand geladen
    float loadFade; // Sekunden seit dem Beginn des Abblendens

    /// <summary>Erstickungsgeräusch, bei jedem Tod zu hören, auch wenn gleich ein Respawnkanister hilft.</summary>
    void Choke() => Sound("choke", cfg.chokeVolume);

    /// <summary>
    /// Ende der Todessequenz. Weil kein Respawn möglich war, lädt der letzte Spielstand vom Terminal. Ohne Spielstand
    /// erscheint das Todesmenü.
    /// </summary>
    void EndDeath()
    {
        state = StateDead;
        loadingSave = sessionStored && cfg.deathLoads > .5f;
        loadFade = 0;
        Lock(loadingSave);
    }

    /// <summary>Nötige geheilte Lebenspunkte bis zur nächsten HP-Stufe.</summary>
    float HpSkillRequirement() =>
        hpSkillBaseSeconds * Mathf.Pow(hpSkillRequirementMultiplier, hpSkillLevel - 1);

    /// <summary>Nötige Sprintsekunden bis zur nächsten Sprint-Stufe.</summary>
    float SprintSkillRequirement() =>
        sprintSkillBaseSeconds * Mathf.Pow(sprintSkillRequirementMultiplier, sprintSkillLevel - 1);

    /// <summary>Verbucht geheilte Lebenspunkte und vergibt HP-Stufen.</summary>
    void GainHpSkill(float healed)
    {
        if (healed <= 0 || hpSkillLevel >= hpSkillMaxLevel)
            return;
        hpSkillProgress += healed;
        while (hpSkillLevel < hpSkillMaxLevel && hpSkillProgress >= HpSkillRequirement())
        {
            hpSkillProgress -= HpSkillRequirement();
            hpSkillLevel++;
            float previousMax = maxLife;
            maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
            life = Min(maxLife, life + (maxLife - previousMax));
            skillLevelUpToast = cfg.notice;
            orbLevelUpType = 2;
            Sound("reward", .72f);
        }
        if (hpSkillLevel >= hpSkillMaxLevel)
            hpSkillProgress = 0;
    }
}
