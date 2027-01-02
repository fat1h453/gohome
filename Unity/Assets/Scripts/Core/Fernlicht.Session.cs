using System;
using UnityEngine;

// Der laufende Zustand im Spielstand: Welt, Ort, Lebenspunkte, Tageszeit, Tiere und liegende Gegenstände.
// Fortschritt und Ausrüstung stehen weiter in Core/Fernlicht.Save.cs. Ein neuer Wert braucht ein Feld in SessionData und
// je eine Zeile in StoreMoment und RestoreMoment. Fehlt ein Feld in einem älteren Spielstand, gilt seine Vorbelegung.
//
// Der Seed gehört dazu, weil Himmelsrichtungen und Lage der Biome aus ihm entstehen: Nur mit derselben Karte zeigt der
// Kompass nach dem Laden dieselben Werte.
public sealed partial class Fernlicht
{
    const string SessionKey = "fernlicht.session";

    [Serializable]
    class AnimalMoment
    {
        public float x,
            y,
            z,
            ox,
            oz,
            dir,
            health,
            respawn;
        public bool looted;
    }

    [Serializable]
    class SessionData
    {
        public int chapterVersion;
        public int workshopStage;
        public bool trollFixed;
        public Vector3 trollRestAt;
        public float trollRestDir;
        public bool shieldDropped;
        public Vector3 shieldDrop;
        public bool mastBroken;
        public bool greenDragonLost;
        public int returnStage;
        public float returnWait;
        public int seed;
        public Vector3 at; // Spielfigur
        public float yaw;
        public float pitch = .272f;
        public float dir;
        public float life = 30;
        public float water = 100;
        public float heat;
        public float injury;
        public float clock;
        public float dayPhase;
        public float daylight = 1;
        public bool nightAnnounced;
        public bool hologram;
        public bool gloveOn = true;
        public bool rodInHand;
        public bool bananaOwned;
        public bool bananaDropped;
        public Vector3 bananaDrop;
        public int seedMask, plantedMask;
        public float[] plantAge;
        public bool backInYard;
        public bool bananaGift; // der Königstintenfisch kniet damit
        public bool apeIce;
        public bool antennaOwned;
        public bool antennaDropped;
        public Vector3 antennaDrop;
        public float dragonWait = -1;
        public bool realmVisited;
        public bool inuitJailed; // Diamantsuche: Der Inuit sitzt in der Eiszelle
        public bool shieldOwned; // Schildkrötenschild, siehe Player/Fernlicht.TurtleShield.cs
        public int magnetState;
        public int craft; // Suche nach den Teilen, siehe Story/Fernlicht.DiamondCraft.cs
        public int partsHave;
        public bool ufoInIgloo;
        public bool ufoHome;
        public int portraitOutfit = -1; // Kleidung beim Schleudern des Felsens, siehe Fernlicht.Portrait.cs
        public bool beePresent = true;
        public float beeHealth = 1;
        public float beeRespawn;
        public int emptyMonkeys;
        public int inventor = -1; // Nummer des Erfinder-Affen
        public bool ropeDropped;
        public Vector3 ropeDrop;
        public bool bootsDropped;
        public Vector3 bootsDrop;
        public bool stingDropped; // Bienenstachel liegt noch da
        public Vector3 stingDrop;
        public bool starPlaced;
        public Vector3 starAt;
        public float starYaw;
        public float starTurn;
        public Vector3 starSpot; // Standplatz der Figur neben dem Kanister
        public int starPeak;
        public bool starSpotKnown, // fehlt in älteren Ständen
            starCarried; // dazu trägt sie noch einen zweiten
        public AnimalMoment[] animals = Array.Empty<AnimalMoment>();
    }

    /// <summary>Seed der gespeicherten Welt oder 0, wenn der Spielstand ihn noch nicht kennt.</summary>
    static int SavedSeed() => ReadSession()?.seed ?? 0;

    static SessionData ReadSession()
    {
        string text = PlayerPrefs.GetString(SessionKey, "");
        if (text == "")
            return null;
        try
        {
            return JsonUtility.FromJson<SessionData>(text);
        }
        catch (ArgumentException)
        {
            return null; // beschädigter Eintrag: Fortschritt und Ausrüstung bleiben trotzdem
        }
    }

    /// <summary>Hält den Augenblick fest. Nur für SaveSession.</summary>
    void StoreMoment()
    {
        var data = new SessionData
        {
            chapterVersion = 1,
            workshopStage = workshopStage,
            trollFixed = trollFixed,
            trollRestAt = trollRestAt,
            trollRestDir = trollRestDir,
            shieldDropped = shieldDropped,
            shieldDrop = shieldDrop,
            mastBroken = mastBroken,
            greenDragonLost = greenDragonLost,
            returnStage = returnStage,
            returnWait = returnWait,
            seed = worldSeed,
            at = landingPlace ?? new Vector3(x, y, z), // nach dem Sprung auf den Speicherknopf der Platz davor
            yaw = yaw,
            pitch = pitch,
            dir = dir,
            life = life,
            water = water,
            heat = heat,
            injury = injury,
            clock = clock,
            dayPhase = dayPhase,
            daylight = daylight,
            nightAnnounced = nightAnnounced,
            hologram = skillStatsOpen,
            gloveOn = gloveOn,
            rodInHand = rodInHand,
            bananaOwned = bananaOwned || apeEating >= 0 && !apeIce,
            bananaDropped = bananaDropped,
            bananaDrop = bananaDrop,
            seedMask = seedMask,
            plantedMask = plantedMask,
            plantAge = (float[])plantAge.Clone(),
            backInYard = backInYard,
            bananaGift = bananaDropped && bananaGiver != null,
            apeIce = apeIce,
            antennaOwned = antennaOwned,
            antennaDropped = antennaDropped,
            antennaDrop = antennaDrop,
            dragonWait = dragonWait,
            realmVisited = realmVisited,
            inuitJailed = inuitJailed,
            shieldOwned = shieldOwned,
            magnetState = magnetState,
            craft = craft,
            partsHave = partsHave,
            ufoInIgloo = ufoInIgloo,
            ufoHome = ufoHome,
            portraitOutfit = portraitOutfit,
            beePresent = beePresent,
            beeHealth = beeHealth,
            beeRespawn = beeRespawn,
            emptyMonkeys = emptyMonkeys,
            inventor = creatures.IndexOf(inventor),
            ropeDropped = ropeDropped,
            ropeDrop = ropeDrop,
            bootsDropped = bootsDropped,
            bootsDrop = bootsDrop,
            stingDropped = stingDropped,
            stingDrop = stingDrop,
            starPlaced = starPlaced,
            starAt = starAt,
            starYaw = starYaw,
            starTurn = starTurn,
            starSpot = starSpot,
            starPeak = starPeak,
            starSpotKnown = true,
            starCarried = starOwned,
            animals = creatures
                .ConvertAll(e => new AnimalMoment
                {
                    x = e.x,
                    y = e.y,
                    z = e.z,
                    ox = e.ox,
                    oz = e.oz,
                    dir = e.dir,
                    health = e.health,
                    // Wer gerade flieht oder gräbt, ist nach dem Laden schon im Boden
                    respawn = e.respawn,
                    looted = e.looted,
                })
                .ToArray(),
        };
        PlayerPrefs.SetString(SessionKey, JsonUtility.ToJson(data));
    }

    /// <summary>
    /// Stellt den gespeicherten Augenblick wieder her. Läuft nach ResetWorld und LoadTuning, weil beide Ort,
    /// Lebenspunkte und Tiere auf den Anfang setzen.
    /// </summary>
    void RestoreMoment()
    {
        SessionData data = ReadSession();
        if (data == null || data.seed != worldSeed)
            return;
        x = safeX = data.at.x;
        z = safeZ = data.at.z;
        y = camY = H(x, z);
        yaw = safeYaw = data.yaw;
        pitch = data.pitch;
        dir = data.dir;
        life = Mathf.Clamp(data.life, 1, maxLife);
        water = data.water;
        heat = data.heat;
        injury = data.injury;
        clock = bodyClock = lastCameraTime = data.clock;
        dayPhase = data.dayPhase;
        daylight = data.daylight;
        nightAnnounced = data.nightAnnounced;
        biome = Zone(x, z);
        skillStatsOpen = data.hologram;
        statsAfterEarth = false;
        gloveOn = data.gloveOn;
        rodInHand = data.rodInHand;
        inuitJailed = data.inuitJailed;
        shieldOwned = data.shieldOwned;
        magnetState = data.magnetState;
        craft = data.craft;
        partsHave = data.partsHave;
        ufoInIgloo = data.ufoInIgloo;
        ufoHome = ufoKey = data.ufoHome;
        portraitOutfit = data.portraitOutfit;
        bananaOwned = data.bananaOwned;
        bananaDropped = data.bananaDropped;
        bananaDrop = bananaFrom = data.bananaDrop;
        apeIce = data.apeIce;
        apeIceGrown = apeIce ? 1 : 0;
        antennaOwned = data.antennaOwned;
        antennaDropped = data.antennaDropped;
        antennaDrop = antennaFrom = data.antennaDrop;
        dragonWait = data.dragonWait;
        realmVisited = data.realmVisited;
        beePresent = data.beePresent;
        beeHealth = data.beeHealth;
        beeRespawn = data.beeRespawn;
        beeBorn = clock - 99;
        emptyMonkeys = data.emptyMonkeys;
        if (data.inventor >= 0 && data.inventor < creatures.Count)
        {
            inventor = creatures[data.inventor];
        }
        ropeDropped = data.ropeDropped && ropes == 0;
        ropeDrop = ropeFrom = data.ropeDrop;
        bootsDropped = data.bootsDropped && !boots;
        bootsDrop = bootsFrom = data.bootsDrop;
        stingDropped = data.stingDropped && !stinger && !HasGrapple;
        stingDrop = stingFrom = data.stingDrop;
        ropeDropClock = bootsDropClock = stingDropClock = clock - 9;
        if (data.starPlaced && starOwned)
        {
            starOwned = data.starCarried;
            starPlaced = true;
            starAt = data.starAt;
            starYaw = data.starYaw;
            starTurn = data.starTurn;
            starPeak = data.starSpotKnown ? data.starPeak : 0;
            starSpot = data.starSpotKnown
                ? data.starSpot
                : new Vector3(data.starAt.x, H(data.starAt.x, data.starAt.z), data.starAt.z);
        }
        petAt = PetPlace();
        RestoreAnimals(data.animals);
        RestoreContinuation(data);
        seedMask = data.seedMask & 31;
        plantedMask = data.plantedMask & seedMask;
        if (data.plantAge != null)
            Array.Copy(data.plantAge, plantAge, Math.Min(plantAge.Length, data.plantAge.Length));
        backInYard = data.backInYard;
        if (data.returnStage == YardFree) ResumeChampion();
        RestoreGift(data.bananaGift);
        Nearby();
    }

    void RestoreAnimals(AnimalMoment[] saved)
    {
        if (saved == null || saved.Length > creatures.Count || saved.Length < creatures.Count - 1)
            return; // eine andere Version des Spiels kannte andere Tiere. Nur das Känguru am Ende darf fehlen.
        for (int i = 0; i < saved.Length; i++)
        {
            Animal e = creatures[i];
            AnimalMoment moment = saved[i];
            e.x = moment.x;
            e.y = moment.y;
            e.z = moment.z;
            e.ox = moment.ox;
            e.oz = moment.oz;
            e.dir = moment.dir;
            e.health = Mathf.Min(moment.health, AnimalMaxHealth(e, NightLevel()));
            e.respawn = moment.respawn;
            e.looted = moment.looted;
            if (e.night != null)
            {
                e.night.here = e.health > 0;
                e.night.shown = e.health > 0 ? 1 : 0;
            }
            // Mitten im Klettern oder Fliegen gespeichert: am Boden weitermachen
            if (e.health > 0 && e.kind != KindFish && e.kind != KindShark && e.kind != KindWasp)
                e.y = H(e.x, e.z);
        }
    }
}
