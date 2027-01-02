using System.Collections.Generic;

// Regler der Etappe Schrottplatz und Stadt. Die Regler zur Erde stehen in Fernlicht.SkyTuning.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        // Freie Fahrt, Anfahren und Schieben
        public float yardFree = 1; // 0 = wie früher: Anlauf von selbst, dann Spur
        public float bikeRound = .42f; // halbe Breite des Motorrads an Hindernissen (m)
        public float burnTime = .9f; // so lange dreht das Rad durch, 0 = aus
        public float burnGas = .5f; // ab so viel Gas
        public float burnKick = 4f; // Tempo, mit dem der Reifen greift (m/s)
        public float burnSway = 9f; // Ausbrechen des Hecks (Grad)
        public float burnSmoke = .8f;
        public float burnSqueal = 1f;
        public float burnSplash = 1f;
        public float skidLasts = 14f; // Reifenspur sichtbar (s)
        public float pushSpeed = 1.3f; // Spitze je Schritt (m/s)
        public float pushVolume = .25f;

        // Sitzhaltung
        public float rideKnee = 1f;
        public float rideLean = 1f;
        public float rideSway = 1f;
        public float ridePegHigh = .36f; // Fußrasten über dem Boden (m, Modellmaß)
        public float ridePegFront = .12f;
        public float rideGripHigh = 1.17f;
        public float rideGripFront = .4f;
        public float rideGripWide = .34f; // Lenkerenden des Modells

        // Traurige Fahrzeuge
        public float sadNose = 4f; // hängende Front (Grad)
        public float sadSigh = 1f; // Seufzen
        public float sadSighEvery = 5f; // s
        public float sadGlance = 1f; // wie weit der Blick zum Boden geht
        public float cheerRock = 1.2f; // leises Wippen (Grad)
        public float cheerBlink = 1f; // schwaches Blinken

        // Wetter und Premisse des Schrottplatzes
        public float yardLook = 1f; // 1 = trübes Wetter des Platzes an, 0 = aus
        public float yardRain = 1f; // 0 = trocken
        public float yardRainDrops = 1500;
        public float yardRainLength = .75f;
        public float yardRainSpeed = 15f;
        public float yardRainVolume = .45f;
        public float yardGrey = .85f; // grauer Himmel und gedämpftes Licht
        public float yardHaze = 1f; // Dunst
        public float yardPuddles = 40;
        public float yardPuddleSize = 1.3f;
        public float yardTufts = 130; // Büschel in der Pampa
        public float yardWeeds = 5; // Steppenläufer
        public float yardRuin = 1f; // Flackern, Stottern, lose Teile
        public float yardCreak = .35f; // Lautstärke der quietschenden Gelenke, 0 = still
        public float yardCreakEvery = 3.5f; // s

        // Stadt
        public float cityPace = 12f; // Höchsttempo (m/s)
        public float cityOpenAt = 16f; // Stationen erwachen ab (m)
        public float cityOpenTime = 1.6f; // s
        public float cityParade = 2; // Limousinen als Shuttle
        public float shuttleStay = 12; // s am Hub
        public float cityParadePace = 3.5f; // m/s
        public float cityGreetEvery = 6f; // s
        public float cityHorn = .35f;
        public float citySounds = .5f;
        public float cityMusic = .55f;
        public float cityConfetti = 60;
        public float cityFoam = 24;
        public float cityFireworks = 1f;
        public float cityWarm = .8f; // warmes Licht
    }

    IEnumerable<Tool> StageTools()
    {
        const string Ride = "Yard Bike",
            Cars = "Living Cars",
            Play = "Yard Play",
            Road = "Highway";

        yield return Cfg(Ride, nameof(Tuning.yardFree), "Free riding in the whole yard", "", 0, 1, whole: true);
        yield return Cfg(Ride, nameof(Tuning.bikeRound), "Bike width against obstacles", "m", .2f, .8f);
        yield return Cfg(Ride, nameof(Tuning.burnTime), "Burnout lasts", "s", 0, 3);
        yield return Cfg(Ride, nameof(Tuning.burnGas), "Burnout needs throttle", "x", .2f, 1);
        yield return Cfg(Ride, nameof(Tuning.burnKick), "Speed when the tyre grips", "m/s", 0, 10);
        yield return Cfg(Ride, nameof(Tuning.burnSway), "Tail swings out", "°", 0, 30);
        yield return Cfg(Ride, nameof(Tuning.burnSmoke), "Burnout smoke", "x", 0, 2);
        yield return Cfg(Ride, nameof(Tuning.burnSqueal), "Burnout squeal volume", "x", 0, 2);
        yield return Cfg(Ride, nameof(Tuning.burnSplash), "Spray when wet", "x", 0, 3);
        yield return Cfg(Ride, nameof(Tuning.skidLasts), "Tyre marks stay", "s", 1, 60);
        yield return Cfg(Ride, nameof(Tuning.pushSpeed), "Pushing backwards with the legs", "m/s", .3f, 3);
        yield return Cfg(Ride, nameof(Tuning.pushVolume), "Push step volume", "x", 0, 1);
        yield return Cfg(Ride, nameof(Tuning.rideKnee), "Seated knees bent", "x", .4f, 1.6f);
        yield return Cfg(Ride, nameof(Tuning.rideLean), "Seated lean to the handlebar", "x", 0, 2);
        yield return Cfg(Ride, nameof(Tuning.rideSway), "Riders react to the motion", "x", 0, 2);
        yield return Cfg(Ride, nameof(Tuning.ridePegHigh), "Foot pegs height", "m", .1f, .7f);
        yield return Cfg(Ride, nameof(Tuning.ridePegFront), "Foot pegs ahead", "m", -.3f, .6f);
        yield return Cfg(Ride, nameof(Tuning.rideGripHigh), "Handlebar grips height", "m", .8f, 1.5f);
        yield return Cfg(Ride, nameof(Tuning.rideGripFront), "Handlebar grips ahead", "m", 0, .8f);
        yield return Cfg(Ride, nameof(Tuning.rideGripWide), "Handlebar grips half width", "m", .1f, .6f);

        yield return Cfg(Cars, nameof(Tuning.sadNose), "Sad cars: nose hangs", "°", 0, 10);
        yield return Cfg(Cars, nameof(Tuning.sadSigh), "Sad cars: sighing", "x", 0, 3);
        yield return Cfg(Cars, nameof(Tuning.sadSighEvery), "Sad cars sigh every", "s", 2, 15);
        yield return Cfg(Cars, nameof(Tuning.sadGlance), "Sad cars look at the ground", "x", 0, 1);
        yield return Cfg(Cars, nameof(Tuning.cheerRock), "Quiet joy: rocking", "°", 0, 4);
        yield return Cfg(Cars, nameof(Tuning.cheerBlink), "Quiet joy: blinking", "x", 0, 2);

        yield return Cfg(Play, nameof(Tuning.yardLook), "Scrapyard look (on/off)", "", 0, 1, whole: true);
        yield return Cfg(Play, nameof(Tuning.yardRain), "Yard rain", "x", 0, 2);
        yield return Cfg(Play, nameof(Tuning.yardRainDrops), "Yard rain drops", "", 0, 1200, whole: true);
        yield return Cfg(Play, nameof(Tuning.yardRainLength), "Yard rain drop length", "m", .1f, 2);
        yield return Cfg(Play, nameof(Tuning.yardRainSpeed), "Yard rain falls", "m/s", 4, 30);
        yield return Cfg(Play, nameof(Tuning.yardRainVolume), "Yard rain patter volume", "x", 0, 1.5f);
        yield return Cfg(Play, nameof(Tuning.yardGrey), "Grey sky and dull light", "x", 0, 1);
        yield return Cfg(Play, nameof(Tuning.yardHaze), "Yard haze", "x", 0, 3);
        yield return Cfg(Play, nameof(Tuning.yardPuddles), "Puddles", "", 0, 100, whole: true);
        yield return Cfg(Play, nameof(Tuning.yardPuddleSize), "Puddle size", "x", .2f, 3);
        yield return Cfg(Play, nameof(Tuning.yardTufts), "Dry tufts around the yard", "", 0, 300, whole: true);
        yield return Cfg(Play, nameof(Tuning.yardWeeds), "Tumbleweeds", "", 0, 20, whole: true);
        yield return Cfg(Play, nameof(Tuning.yardRuin), "Flicker, stutter, loose parts", "x", 0, 2);
        yield return Cfg(Play, nameof(Tuning.yardCreak), "Squeaking joints volume", "x", 0, 1.5f);
        yield return Cfg(Play, nameof(Tuning.yardCreakEvery), "Joints squeak every", "s", .5f, 20);

        yield return Cfg(Road, nameof(Tuning.cityPace), "City top speed", "m/s", 4, 30);
        yield return Cfg(Road, nameof(Tuning.cityOpenAt), "City stations wake within", "m", 5, 60);
        yield return Cfg(Road, nameof(Tuning.cityOpenTime), "City stations start up in", "s", .1f, 5);
        yield return Cfg(Road, nameof(Tuning.cityParade), "Parade cars", "", 0, 6, whole: true);
        yield return Cfg(Road, nameof(Tuning.shuttleStay), "Parade cars wait at the hub", "s", 0, 40);
        yield return Cfg(Road, nameof(Tuning.cityParadePace), "Parade speed", "m/s", 0, 10);
        yield return Cfg(Road, nameof(Tuning.cityGreetEvery), "Cars greet again after", "s", 1, 30);
        yield return Cfg(Road, nameof(Tuning.cityHorn), "City horn volume", "x", 0, 1.5f);
        yield return Cfg(Road, nameof(Tuning.citySounds), "City station sounds", "x", 0, 1.5f);
        yield return Cfg(Road, nameof(Tuning.cityMusic), "City music volume", "x", 0, 2);
        yield return Cfg(Road, nameof(Tuning.cityConfetti), "Confetti at the gate", "", 0, 150, whole: true);
        yield return Cfg(Road, nameof(Tuning.cityFoam), "Wash foam", "", 0, 60, whole: true);
        yield return Cfg(Road, nameof(Tuning.cityFireworks), "Exhaust fireworks size", "x", 0, 3);
        yield return Cfg(Road, nameof(Tuning.cityWarm), "City warm light", "x", 0, 1);
    }
}
