using UnityEngine;

// Bildschirmeffekte: Biomstimmung, Hitze, Kälte, Blitz und Gefahrenhinweis.
public sealed partial class Fernlicht
{
    Material lensMaterial;
    Vector2 threatWay; // Richtung der nächsten Gefahr auf dem Bildschirm
    float threatLevel; // Stärke des Gefahrenhinweises 0 bis 1
    float coldness; // Kälte der Spielfigur 0 bis 1
    bool glowUpgrade = false; // schaltet den Gefahrenhinweis frei, vorbereitet für ein späteres Rucksack-Upgrade

    /// <summary>Hängt den Effekt an die Kamera.</summary>
    void InitializeScreenEffects()
    {
        var shader = Resources.Load<Shader>("BiomeLens");
        if (!shader)
            return;
        lensMaterial = new Material(shader);
        viewCamera.gameObject.AddComponent<LensEffect>().material = lensMaterial;
        screenEffects = Mathf.Clamp01(PlayerPrefs.GetFloat("fernlicht.screenEffects", 1));
        flashes = PlayerPrefs.GetInt("fernlicht.flashes", 1) == 1;
    }

    /// <summary>Gibt den aktuellen Zustand an den Shader weiter. Läuft einmal je Bild.</summary>
    void UpdateScreenEffects(float aspect)
    {
        if (!lensMaterial)
            return;
        bool inGame = state == StatePlaying || Fallen || state == StateRescue && !rescueCarry;
        lensMaterial.SetFloat(
            "_Strength",
            characterEditorOpen ? 0
                : (InRealm ? screenEffects * cfg.realmRim : screenEffects)
                    * (1 - cfg.menuRimOff * menuSeen) // freie Sicht auf das Hologramm
        );
        // Weiß in den Wolkendecken des Vorspanns
        lensMaterial.SetFloat("_Veil", launchTime >= 0 && (AtPort || flightLanding) ? CloudVeil(launchTime) * Sat(cfg.introVeil) : 0);
        lensMaterial.SetFloat("_Lift", PortSun);
        lensMaterial.SetFloat("_Phase", clock);
        lensMaterial.SetFloat("_Aspect", aspect);
        lensMaterial.SetVector("_Biome", new Vector4(leaf, dust, snow, tide));
        // Flacher, gemalter Rand je Biom
        lensMaterial.SetVector(
            "_Rim",
            new Vector4(cfg.rimAutumn, cfg.rimDesert, cfg.rimSnow, cfg.rimWater)
        );
        lensMaterial.SetVector(
            "_RimMore",
            new Vector4(cfg.rimJungle, cfg.rimSize, cfg.rimMotion, inGame ? 1 : 0)
        );
        lensMaterial.SetVector(
            "_Body",
            new Vector4(
                Sat(heat * .01f),
                coldness,
                inGame ? Sat((.34f - life / Max(1, maxLife)) * 4) : 0,
                zoom
            )
        );
        lensMaterial.SetVector(
            "_Light",
            new Vector4(ShownDaylight, Dusk(), Flash() * cfg.lightningLight * screenEffects, gustLevel)
        );
        lensMaterial.SetVector(
            "_Threat",
            new Vector4(threatWay.x, threatWay.y, inGame ? DangerGlow() : 0, 0)
        );
    }

    /// <summary>Stärke des Gefahrenhinweises. Ohne Upgrade ist er aus, im Debug-Menü lässt er sich einschalten.</summary>
    float DangerGlow() => glowUpgrade || cfg.dangerGlow > .5f ? threatLevel * cfg.threatHint : 0;

    /// <summary>
    /// Sucht das gefährlichste Tier in der Nähe. Der Bildrand leuchtet auf dessen Seite,
    /// beim Ausholen am stärksten. So sind Angriffe von hinten rechtzeitig erkennbar.
    /// </summary>
    void SenseThreat(float dt)
    {
        float strongest = 0;
        Vector2 way = threatWay;
        void Sense(Animal e)
        {
            if (e == null || e.health <= 0 || !e.angry)
                return;
            float distance = D(e.x, e.z);
            if (distance > 20)
                return;
            float danger = (1 - distance / 20) * .62f + (e.wind > 0 && distance < 5 ? .5f : 0);
            if (danger <= strongest)
                return;
            strongest = danger;
            float bearing = Atan2(e.x - x, e.z - z) - yaw;
            way = new Vector2(Sin(bearing), Cos(bearing) * .75f).normalized;
        }
        foreach (Animal e in creatures)
            Sense(e);
        if (diver >= 0)
            Sense(birds[diver]);
        threatWay = Vector2.Lerp(threatWay, way, dt * 9);
        // Bei einem Schwarm soll der Rand nicht dauerhaft voll leuchten
        threatLevel = Lerp(threatLevel, Sat(strongest), dt * (strongest > threatLevel ? 7 : 2.4f));
        coldness = Lerp(coldness, biome == BiomeSnow ? (coat ? .12f : 1) : 0, dt * .5f);
    }

    /// <summary>Dämmerung: 1 bei Sonnenauf- und -untergang, 0 am Tag und in der Nacht.</summary>
    float Dusk() => AtPort ? 0 : 4 * daylight * (1 - daylight);
}
