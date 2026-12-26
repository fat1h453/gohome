using UnityEngine;

// Einstellbare Werte: Vorgaben und Laden. Regler, Speichernamen und Presets stehen in Fernlicht.Tools.cs.
public sealed partial class Fernlicht
{
    class Tuning
    {
        // Sichtweiten in Metern ab der Kamera, Debug-Seite Distance
        public float lodDetail = 70; // ab hier genügt das vereinfachte Fernmodell
        public float lodShadow = 25; // ab hier wirft das Fernmodell den Schatten
        public float seeShadow = 50; // Schatten, mehr als 50 m fasst das Schattenbild nicht
        public float seeProps = 110; // Bäume, Felsen, Pflanzen
        public float seeGrass = 85;
        public float seeLand = 220; // Geländestücke
        public float seeSky = 400; // Wolken und Berge
        public float seeDecor = 1.6f; // Faktor auf die Sichtweite jedes Dekorationsstücks
        public float decorLimit = 48; // höchstens so viele Dekorationsstücke im Bild
        public float seeEffects = 45; // Gischt am Kühlrohr
        public float seeAnimals = 95;
        public float seeEyes = 45; // Leuchtaugen bei Nacht
        public float seePeople = 120; // Inuit, Biene, Respawnkanister
        public float seeLamps = 35; // Lichtschein von Lampen, ab der Figur
        public float fog = 1; // Dichte des Nebels, er begrenzt die Sicht zusätzlich

        public float sprintGate = 3.8f; // Tempo, ab dem die Sprintanimation einsetzt (m/s)
        public float sneakSpeed = 2.16f; // Tempo beim Schleichen
        public float jumpForce = 7.49f; // Absprungtempo
        public float gravity = 21.5f; // Schwerkraft
        public float accel = 14.0f; // Beschleunigung
        public float wetSpeed = 0.71f; // Tempofaktor im Wasser
        public float aimSpeed = 0.81f; // Tempofaktor beim Zielen
        public float grappleSpeed = 0.856f; // Tempo des Greifhakens
        public float grappleRange = 37.0f; // Reichweite des Greifhakens (m)
        public float cadence = 1.0f; // Schrittfrequenz
        public float xp = 1.0f; // Faktor für das Sprint-Training
        public float notice = 3.5f; // Dauer der Stufenanzeige in Sekunden
        public float arrow = 1.0f; // Größe des Stufenpfeils
        public float projection = 1.0f; // Tempo des Hologramms
        public float damage = 1.0f; // Faktor für Schaden an der Spielfigur
        public float grace = 0.91f; // Unverwundbarkeit nach einem Treffer in Sekunden
        public float laserPower = 3.0f; // Schaden der früheren Strahlenwaffe
        public float snowballPower = 3.0f; // Schaden des Schneeballs
        public float snowballSpeed = 26.0f; // Fluggeschwindigkeit des Schneeballs (m/s)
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
        public float crabPack = 3; // so viele Krabben greifen gleichzeitig an
        public float crabRing = 4.6f; // Abstand der wartenden Krabben (m)
        public float sneakSense = 3.7f; // größter Abstand, auf den Tiere eine schleichende Figur bemerken (m)
        public float nightWindup = 0.82f; // Dauer des Ausholens bei Nacht im Verhältnis zum Tag
        public float nightPause = 0.74f; // Pause zwischen Angriffen bei Nacht im Verhältnis zum Tag
        public float stingReach = 1.28f; // Reichweite des Bienenstichs (m)
        public float stingPause = 2.2f; // Pause zwischen zwei Stichen (s)
        public float smallNight = 0.5f; // ab diesem Grad der Nacht greifen Vögel und Fische an (0 = immer, 1 = tiefste Nacht)
        public float birdInterval = 14.0f; // Pause zwischen zwei Sturzflügen (s)
        public float birdWarning = 1.2f; // Dauer der Warnung vor dem Sturzflug (s)
        public float birdSpeed = 10.5f; // Tempo im Sturzflug (m/s)
        public float fishReach = 1.5f; // Abstand, auf den Fische zubeißen (m)
        public float fishWarning = 0.7f; // Dauer der Warnung vor dem Biss (s)
        public float fishPause = 4.0f; // Pause zwischen zwei Bissen eines Fischs (s)
        public float vision = 15.0f; // Sichtweite der Biene
        public float cone = 0.26f; // Sichtfeld der Biene (1 = nur geradeaus)
        public float hearing = 1.0f; // Gehör der Biene
        public float escapeTime = 5.4f; // Fluchtdauer der Biene
        public float fishing = 5.4f; // Reichweite der Angel
        public float waspHeight = 1.9f; // Flughöhe der Wespen über dem Boden (m)
        public float waspDistance = 7.0f; // Abstand, den die Wespen zur Spielfigur halten (m)
        public float waspSalvo = 2; // Raketen je Angriff
        public float waspRocketSpeed = 9.0f; // Tempo der Raketen (m/s)
        public float waspRocketSteer = 0.35f; // so schnell lenken die Raketen nach (Bogenmaß/s)
        public float waspRocketRange = 24.0f; // nach dieser Strecke zerplatzen die Raketen (m)
        public float waspBlast = 0.9f; // Explosionsradius der Raketen (m)
        public float waspRocketSize = 1.0f; // Größe der Raketen
        public float waspJetSize = 1.0f; // Größe der Düsenflammen
        public float bearFlameDamage = 8.0f; // Feuerschaden des Eisbären, zusätzlich zum Prankenhieb
        public float bearBurnTime = 2.0f; // Zeit, auf die sich der Feuerschaden verteilt (s)
        public float bearFlameSize = 1.0f; // Größe der Flammen an den Schlagringen
        public float bearKnuckleSize = 1.0f; // Größe der Schlagringe
        public float brownShoeSize = 1.0f; // Größe der Schuhe des Braunbären
        public float canisterRate = 1.0f; // Häufigkeit der Atmungskanister, 1 = Welt des Seeds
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
        public float commentBubbles = 0.0f; // kurze Kommentare der Figur auch als Sprechblase zeigen (1 = ja)
        public float starChance = 12.0f; // Wahrscheinlichkeit für einen Seestern je besiegtem Feind (%)
        public float starCarrySize = 0.3f; // Größe am Rucksack (m)
        public float starPlacedSize = 1.25f; // Größe im platzierten Zustand (m)
        public float starSense = 16.0f; // ab hier bemerkt er die Spielfigur und hält an (m)
        public float starFaceRadius = 11.0f; // ab hier dreht er sich zur Spielfigur (m)
        public float starWaveRadius = 7.0f; // ab hier winkt er (m)
        public float starSpin = 0.7f; // Umdrehungen je Sekunde als Windrad
        public float starPropeller = 5.0f; // Umdrehungen je Sekunde der Propeller
        public float starHover = 0.18f; // Abstand vom Boden im platzierten Zustand (m)
        public float starSide = 0.5f; // Platz am Rucksack: nach rechts (m)
        public float starBack = 0.5f; // Platz am Rucksack: nach hinten (m)
        public float starHeight = 1.5f; // Platz am Rucksack: über dem Boden (m)
        public float starFlight = 38.0f; // Tempo beim Transport (m/s)
    }

    readonly Tuning cfg = new Tuning(); // aktuelle Einstellwerte, im Debug-Menü änderbar

    /// <summary>Lädt alle Einstellwerte. Temporäre Änderungen aus dem Debug-Menü bleiben dabei erhalten.</summary>
    void LoadTuning()
    {
        AdoptOldVolume("master", ref master);
        AdoptOldVolume("music", ref music);
        AdoptOldVolume("nature", ref nature);
        AdoptOldVolume("bodySounds", ref bodySounds);
        AdoptOldVolume("effects", ref effects);
        if (PlayerPrefs.GetInt("fernlicht.particleDensity2Applied", 0) == 0)
        {
            PlayerPrefs.SetFloat("solstice.cfg.weather", 2f);
            PlayerPrefs.SetFloat("aurora.cfg.weather", 2f);
            PlayerPrefs.SetInt("fernlicht.particleDensity2Applied", 1);
            PlayerPrefs.Save();
        }
        // Frühere Vorgaben wurden mitgespeichert und gelten nicht als eigene Einstellung
        ReplaceOldDefault("hpSkillBaseSeconds", 20f, 50f);
        ReplaceOldDefault("sprintSkillSpeedMultiplier", 1.15f, 1.1f);

        foreach (Tool tool in Tools())
        {
            if (tool.live && tool.touched)
                continue;
            float value = ReadTool(tool);
            bool keep = tool.loaded && tool.Changed;
            tool.saved = value;
            tool.loaded = true;
            if (!keep)
                tool.set(value);
        }
        hpSkillProgress = Mathf.Max(0, PlayerPrefs.GetFloat("fernlicht.hpSkillProgress", 0));
        sprintSkillProgress = Mathf.Max(
            0,
            PlayerPrefs.GetFloat("fernlicht.sprintSkillProgress", 0)
        );
        hpSkillLevel = Mathf.Min(hpSkillLevel, hpSkillMaxLevel);
        sprintSkillLevel = Mathf.Min(sprintSkillLevel, sprintSkillMaxLevel);
        maxLife = 100f + (hpSkillLevel - 1) * hpPerLevel;
        LoadInterface();
        if (beePresent)
            beeHealth =
                animalTunings[0].hp
                * Mathf.Lerp(1f, animalTunings[0].nightHp, Sat((.52f - daylight) / .32f));
        ApplyMix();
    }

    static void ReplaceOldDefault(string id, float old, float now)
    {
        string key = "fernlicht." + id;
        if (Mathf.Abs(PlayerPrefs.GetFloat(key, now) - old) < .0001f)
            PlayerPrefs.SetFloat(key, now);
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
