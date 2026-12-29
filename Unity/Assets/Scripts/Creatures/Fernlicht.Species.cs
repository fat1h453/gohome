using System.Collections.Generic;
using UnityEngine;

// Eigenschaften aller Tierarten. Schaden und Lebenspunkte stehen in animalTunings und sind im Debug-Menü einstellbar.
public sealed partial class Fernlicht
{
    class Species
    {
        public int kind; // Tierart, siehe Kind-Konstanten
        public int biome; // Heimatbiom
        public float speed = 4.71f; // Tempo bei der Verfolgung (m/s)
        public float stroll = 1.51f; // Tempo beim Umherstreifen (m/s)
        public float sense = 12; // Entfernung, ab der das Tier angreift (m)
        public float daySense = -1; // Entfernung bei Tag; -1 = wie nachts
        public float leash = 0; // greift nur in diesem Umkreis um den Heimatplatz an, 0 = im ganzen Biom
        public float strike = 1.86f; // Entfernung, ab der das Tier ausholt (m)
        public float reach = 0; // zusätzliche Trefferreichweite (m)
        public float windup = .45f; // Dauer des Ausholens (s), das Warnsignal für den Spieler
        public float cooldown = 1.94f; // Pause zwischen zwei Angriffen (s)
        public float turn = 5.8f; // Drehtempo
        public float step = 3.34f; // Schrittphase je Meter
        public float radius = .458f; // Radius gegen Hindernisse
        public float width = .754f; // Abstand, auf den die Spielfigur weggeschoben wird
        public float room = 0; // Platzbedarf unter Tieren (m), 0 = wie width
        public float Room => room > 0 ? room : width;
        public float centre = .65f; // Höhe der Körpermitte
        public float hitRadius = .64f; // Trefferradius für Schneebälle
        public float mouthY = .8f; // Maulhöhe für Atemwolken
        public float mouthForward = .6f; // Abstand des Mauls von der Mitte
        public float breath = .26f; // Größe der Atemwolke
        public bool punchable; // lässt sich mit der Faust besiegen

        // Sichtbarer Angriff, reine Darstellung, siehe Fernlicht.Blows.cs
        public float swing = 1; // Dauer von Schlag und Zurückführen im Verhältnis zu den Reglern für alle Tiere
        public float linger = 1; // ebenso die Dauer des Nachhaltens
        public float force = 1; // Weite der Bewegung
    }

    // Einstellbar im Debug-Menü (Animals); standardSpecies behält die Vorgaben
    static readonly Dictionary<string, Species> speciesTable = MakeSpecies();
    static readonly Dictionary<string, Species> standardSpecies = MakeSpecies();

    static Dictionary<string, Species> MakeSpecies() =>
        new Dictionary<string, Species>
        {
            ["fox"] = Forest(),
            ["squirrel"] = Forest(),
            ["beetle"] = new Species
            {
                kind = KindBeetle,
                biome = BiomeDesert,
                sense = 12.4f,
                mouthY = .82f,
                mouthForward = .47f,
                breath = .21f,
                punchable = true,
            },
            ["wolf"] = new Species
            {
                kind = KindWolf,
                biome = BiomeSnow,
                sense = 13.4f,
                step = 2.36f,
                mouthY = .88f,
                mouthForward = .78f,
                breath = .34f,
            },
            ["crab"] = new Species
            {
                kind = KindCrab,
                biome = BiomeWater,
                room = 1.15f,
                sense = 14.4f,
                strike = 2.16f,
                windup = .32f,
                turn = 10.3f,
                mouthY = .54f,
                mouthForward = .46f,
                breath = .21f,
            },
            ["fish"] = new Species
            {
                kind = KindFish,
                biome = BiomeWater,
                centre = 0,
                mouthY = .12f,
                mouthForward = .18f,
                breath = .21f,
            },
            ["gorilla"] = new Species
            {
                kind = KindGorilla,
                biome = BiomeJungle,
                leash = 23,
                sense = 16.4f,
                stroll = 1.06f,
                windup = .77f,
                cooldown = 3.1f,
                step = 2.49f,
                radius = .78f,
                width = 1.16f,
                centre = 1.28f,
                hitRadius = 1.05f,
                mouthY = 1.69f,
                mouthForward = .77f,
                breath = .48f,
            },
            // Dschungel: tagsüber friedlich, solange man Abstand hält
            ["lizard"] = new Species
            {
                kind = KindLizard,
                biome = BiomeJungle,
                leash = 16,
                speed = 4.3f,
                stroll = 1.2f,
                sense = 8,
                daySense = 1.7f,
                windup = .5f,
                cooldown = 2.2f,
                step = 4.4f,
                radius = .45f,
                width = .7f,
                centre = .45f,
                hitRadius = .8f,
                punchable = true,
            },
            ["monkey"] = new Species
            {
                kind = KindMonkey,
                biome = BiomeJungle,
                leash = 18,
                speed = 4.6f,
                stroll = 1.6f,
                sense = 10,
                daySense = 1.9f,
                windup = .55f,
                cooldown = 2.4f,
                step = 3.6f,
                radius = .35f,
                width = .6f,
                punchable = true,
            },
            // Springt Seil und tritt mit beiden Beinen, siehe Fernlicht.Kangaroo.cs
            ["kangaroo"] = new Species
            {
                kind = KindKangaroo,
                biome = BiomeJungle,
                radius = .42f,
                width = .62f,
                room = 1.1f,
                centre = .95f,
                hitRadius = .75f,
                punchable = true,
            },
            // Schnee
            ["husky"] = Dog(),
            ["rescueDog"] = Dog(),
            ["bear"] = new Species
            {
                kind = KindBear,
                biome = BiomeSnow,
                speed = 4.4f,
                stroll = 1.05f,
                sense = 13,
                daySense = 9,
                strike = 2.3f,
                reach = .5f,
                windup = .85f,
                cooldown = 3.2f,
                turn = 3.6f,
                step = 1.9f,
                radius = .85f,
                width = 1.25f,
                centre = 1.1f,
                hitRadius = 1.1f,
                mouthY = 1.3f,
                mouthForward = 1.35f,
                breath = .5f,
            },
            // Wasser: bleibt im Teich
            ["shark"] = new Species
            {
                kind = KindShark,
                biome = BiomeWater,
                speed = 5.2f,
                stroll = 2.1f,
                sense = 9,
                strike = 2.2f,
                reach = .4f,
                windup = .7f,
                cooldown = 3f,
                turn = 3.2f,
                step = 2.2f,
                radius = .6f,
                width = .9f,
                centre = .2f,
                hitRadius = .9f,
            },
            // Wüste
            ["scorpion"] = new Species
            {
                kind = KindScorpion,
                biome = BiomeDesert,
                speed = 4.1f,
                stroll = 1.1f,
                sense = 10,
                windup = .6f,
                cooldown = 2.2f,
                step = 3.8f,
                centre = .4f,
                punchable = true,
            },
            ["snake"] = new Species
            {
                kind = KindSnake,
                biome = BiomeDesert,
                speed = 3.8f,
                stroll = .9f,
                sense = 7,
                strike = 2.1f,
                windup = .65f,
                cooldown = 2.6f,
                step = 3.1f,
                radius = .3f,
                width = .5f,
                centre = .3f,
                hitRadius = .6f,
                punchable = true,
            },
            ["fireDino"] = new Species
            {
                kind = KindDino,
                biome = BiomeDesert,
                speed = 4.5f,
                stroll = 1.2f,
                sense = 13,
                strike = 3.1f,
                reach = 1.3f,
                windup = .95f,
                cooldown = 3.4f,
                turn = 3.8f,
                step = 2f,
                radius = .7f,
                width = 1.1f,
                centre = 1.15f,
                hitRadius = 1.05f,
            },
            // Düsenwespe: schwebt auf Abstand und schießt Raketen, siehe Fernlicht.Wasps.cs
            ["wasp"] = new Species
            {
                kind = KindWasp,
                biome = BiomeDesert,
                leash = 26,
                speed = 5.4f,
                stroll = 1.7f,
                sense = 14,
                strike = 12, // Schussweite
                windup = .9f,
                cooldown = 3.4f,
                turn = 8,
                radius = .4f,
                width = .9f,
                centre = 0, // e.y ist schon die Körpermitte
                hitRadius = .6f,
                punchable = true,
            },
            // Herbst: großes Tier mit Revier. Tagsüber lässt es sich mit Abstand umgehen.
            ["rubberOwl"] = new Species
            {
                kind = KindOwl,
                biome = BiomeAutumn,
                speed = 4.2f,
                stroll = 2,
                sense = 15,
                strike = 4.6f,
                windup = 1.05f,
                cooldown = 2.4f,
                turn = 5,
                radius = .4f,
                width = .7f,
                centre = 1.05f,
                hitRadius = .85f,
                punchable = true,
            },
            ["tireSnail"] = new Species
            {
                kind = KindSnail,
                biome = BiomeJungle,
                speed = 4.6f,
                stroll = 2.4f,
                sense = 16,
                strike = 11,
                windup = 1.35f,
                cooldown = 3.6f,
                turn = 2.1f,
                radius = .85f,
                width = 1.35f,
                room = 1.6f,
                centre = 1.1f,
                hitRadius = 1.2f,
                punchable = true,
            },
            ["yeti"] = new Species
            {
                kind = KindYeti,
                biome = BiomeSnow,
                speed = 5,
                stroll = 2.8f,
                sense = 17,
                strike = 7.5f,
                windup = 1.3f,
                cooldown = 3.4f,
                turn = 2.6f,
                radius = .6f,
                width = .95f,
                room = 1.4f,
                centre = 1.6f,
                hitRadius = 1.05f,
                mouthY = 2.4f,
                mouthForward = .5f,
                breath = .5f,
            },
            ["kingSquid"] = new Species
            {
                kind = KindSquid,
                biome = BiomeWater,
                speed = 3.6f,
                stroll = 1.6f,
                sense = 17,
                strike = 14,
                windup = 1.25f,
                cooldown = 6,
                turn = 4,
                radius = .55f,
                width = .85f,
                room = 1.2f,
                centre = 1.2f,
                hitRadius = 1,
                punchable = true,
            },
            ["brownBear"] = new Species
            {
                kind = KindBear,
                biome = BiomeAutumn,
                leash = 30,
                speed = 4.2f,
                stroll = 1.1f,
                sense = 11.5f,
                daySense = 7.5f,
                strike = 2.3f,
                reach = .5f,
                windup = .8f,
                cooldown = 3f,
                turn = 3.8f,
                step = 1.9f,
                radius = .85f,
                width = 1.25f,
                centre = 1.1f,
                hitRadius = 1.1f,
                mouthY = 1.3f,
                mouthForward = 1.35f,
                breath = .5f,
            },
        };

    static Species Forest() =>
        new Species
        {
            kind = KindForest,
            biome = BiomeAutumn,
            speed = 4.13f,
            sense = 11.4f,
            step = 4.21f,
            radius = .311f,
            width = .56f,
            mouthY = .76f,
            mouthForward = .64f,
            punchable = true,
        };

    // Huskys und Lawinenhunde sind bei Tag zutraulich und werden erst nachts gefährlich
    static Species Dog() =>
        new Species
        {
            kind = KindDog,
            biome = BiomeSnow,
            speed = 5.4f,
            sense = 11,
            daySense = 0,
            windup = .5f,
            step = 2.6f,
            mouthY = .85f,
            mouthForward = .7f,
            breath = .32f,
        };

    /// <summary>Eigenschaften der Art eines Tiers.</summary>
    static Species SpeciesOf(Animal animal) => speciesTable[animal.id];

    /// <summary>Tempo bei der Verfolgung. Gorilla, Wolf und Krabbe haben eigene Regler im Debug-Menü.</summary>
    float ChaseSpeed(Animal animal, Species species)
    {
        if (animal.kind == KindGorilla)
            return cfg.apeSpeed;
        return animal.kind == KindWolf ? cfg.wolfSpeed : species.speed;
    }

    /// <summary>
    /// Verteilt die neueren Tierarten. Läuft nach der eigentlichen Weltgenerierung mit eigener Zufallsfolge,
    /// damit bekannte Seeds dieselbe Welt ergeben. Die Tiere stehen hinter den bisherigen in der Liste.
    /// </summary>
    void PlaceNewSpecies()
    {
        layoutState = (int)((worldSeed * 7919L + 104729) % 2147483646) + 1;
        PlaceGroup("lizard", 4);
        PlaceGroup("monkey", 3);
        PlaceGroup("husky", 3);
        PlaceGroup("rescueDog", 1);
        PlaceGroup("bear", 2);
        PlaceGroup("scorpion", 4);
        PlaceGroup("snake", 4);
        PlaceGroup("fireDino", 2);
        for (int i = 0; i < 2; i++)
            AddAnimal("shark", RX(BiomeWater, pondA, pondC), RZ(BiomeWater, pondA, pondC));
        // Neue Arten nur hier anhängen, sonst ziehen die bisherigen Tiere um
        PlaceGroup("brownBear", 2);
        PlaceGroup("wasp", 4);
        layoutState = 0;
        PlaceNightCreatures();
        PlaceKangaroo();
        PlaceIglooDoor();
    }

    /// <summary>Das Känguru steht hinter allen anderen Tieren in der Liste und hat eine eigene Zufallsfolge.</summary>
    void PlaceKangaroo()
    {
        layoutState = (int)((worldSeed * 4871L + 5915587) % 2147483646) + 1;
        // Rundum frei: Man muss von hinten herankommen, und das Seil braucht Platz. Sonst gilt der beste Platz.
        float best = -1,
            homeX = 0,
            homeZ = 0;
        for (int attempt = 0; attempt < 240 && best < 3; attempt++)
        {
            if (!FindHome(speciesTable["kangaroo"], out float a, out float c))
                continue;
            float free = 3;
            foreach (Thing solid in solids)
                free = Min(free, Dist(a - solid.x, c - solid.z) - solid.r);
            if (free <= best)
                continue;
            best = free;
            homeX = a;
            homeZ = c;
        }
        if (best >= 0)
            AddAnimal("kangaroo", homeX, homeZ);
        layoutState = 0;
    }

    void PlaceGroup(string id, int count)
    {
        for (int i = 0; i < count; i++)
        for (int attempt = 0; attempt < 60; attempt++)
            if (FindHome(speciesTable[id], out float a, out float c))
            {
                AddAnimal(id, a, c);
                break;
            }
    }

    void AddAnimal(string id, float a, float c)
    {
        creatures.Add(
            new Animal
            {
                id = id,
                kind = speciesTable[id].kind,
                ox = a,
                oz = c,
                life = System.Array.Find(animalTunings, t => t.id == id).hp,
                phase = Rand(0, 6.283f),
            }
        );
    }

    /// <summary>Würfelt einen Heimatplatz mit Abstand zu Start, Heilstationen, Questorten und anderen Tieren.</summary>
    bool FindHome(Species species, out float a, out float c)
    {
        int k = species.biome;
        float side = k == BiomeJungle ? Rand(-58, 58) : Rand(-50, 50),
            depth = k == BiomeJungle ? Rand(-58, 58) : Rand(k == BiomeDesert ? 94 : 82, 178);
        // Lage in der ungedrehten Welt: Herbst +z, Wüste +x, Schnee -z, Wasser -x
        float localX = k == BiomeDesert ? depth : (k == BiomeWater ? -depth : side),
            localZ = k == BiomeDesert || k == BiomeWater ? side : (k == BiomeSnow ? -depth : depth);
        a = RX(k, localX, localZ);
        c = RZ(k, localX, localZ);
        if (Zone(a, c) != k || Edge(a, c) > -7 || H(a, c) < .1f)
            return false;
        if (k == BiomeJungle && (Dist(a, c) < 27 || Dist(a - apeX, c - apeZ) < 12))
            return false;
        // Der Eisbär hält Abstand zum Iglu, damit der Weg dorthin zu schaffen bleibt
        if (Dist(a - nx, c - nz) < (species.kind == KindBear ? 40 : 16))
            return false;
        // Der Braunbär lässt den Weg zum Bienenstock und zu den Seilen frei
        if (species.kind == KindBear && k == BiomeAutumn)
            if (
                Dist(a - hiveX, c - hiveZ) < 24
                || Dist(a - ropeAX, c - ropeAZ) < 16
                || Dist(a - ropeBX, c - ropeBZ) < 16
            )
                return false;
        if (Dist(a - boxX, c - boxZ) < 14 || Dist(a - ropeAX, c - ropeAZ) < 9)
            return false;
        if (Dist(a - ropeBX, c - ropeBZ) < 9)
            return false;
        foreach (Thing station in fires)
            if (Dist(a - station.x, c - station.z) < 10)
                return false;
        foreach (Thing platform in peaks)
            if (Dist(a - platform.x, c - platform.z) < 9)
                return false;
        foreach (Animal other in creatures)
            if (Dist(a - other.ox, c - other.oz) < 9)
                return false;
        return true;
    }
}
