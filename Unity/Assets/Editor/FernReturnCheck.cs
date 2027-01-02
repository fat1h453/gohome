using UnityEngine;

/// <summary>
/// KI-Plan 09 bis 13 und die Ergänzungen aus dem Spieltest: Samen, Planet, Sitzhöhen, Gegnertempos, Rücksprung nach
/// dem Sieg, Abholung, Garten und Laden. FernHolo.ReturnCheck ohne -quit, Bilder nach FERN_OUT.
/// </summary>
public static partial class FernHolo
{
    public static void ReturnCheck() => Play(() =>
    {
        object tune = Get("cfg");
        Expect(((System.Collections.IDictionary)Get("meshes")).Contains("scrapChopper"), "10 Modell Müllhelikopter");
        string[] pages = (string[])typeof(Fernlicht).GetField("ToolPages", Any).GetValue(null);
        foreach (string page in new[] { "Return", "Biome" })
            Expect(System.Array.IndexOf(pages, page) >= 0, "Debugseite " + page);

        Put(tune, "hopeSeeds", 5f);
        foreach (int world in new[] { 1, 17, 321, 8001, 42 })
        {
            Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", world);
            Set("seedMask", 0);
            for (int i = 0; i < 5; i++)
            {
                Vector3 point = (Vector3)Call("SeedPoint", i);
                Set("x", point.x); Set("y", point.y - .4f); Set("z", point.z);
                Expect((bool)Call("SeedClear", point) && (bool)Call("UseGarden"), "13 Samen " + i + " in Welt " + world);
            }
        }
        Set("seedMask", 0);
        Vector3 seed = (Vector3)Call("SeedPoint", 0);
        Set("x", seed.x); Set("y", seed.y - .4f); Set("z", seed.z);
        Expect((bool)Call("UseGarden") && !(bool)Call("UseGarden"), "13 Samen nur einmal aufheben");

        HubStart();
        foreach (var (hold, field) in new[] { (8, "Ride"), (1, "Sit"), (5, "Idle"), (2, "Left"), (3, "Right"), (4, "Push"), (6, "Brake"), (7, "Air") })
        {
            Set("rideHold", hold);
            var pair = (System.Runtime.CompilerServices.ITuple)Call("SelectedSeatTools");
            Expect((string)Of(pair[0], "key") == "solstice.cfg.high" + field && (string)Of(pair[1], "key") == "solstice.cfg.mate" + field,
                "Sitzregler " + field);
        }
        Set("rideHold", 0);

        Vector3 planet = (Vector3)Prop("BiomeCenter"), port = (Vector3)Get("portAt");
        Set("portAt", port + Vector3.right * 50);
        Expect((Vector3)Prop("BiomeCenter") == planet, "09 Planet unabhängig vom Bildausschnitt");
        Set("portAt", port);
        Put(tune, "biomeFixedX", 12f); Put(tune, "biomeFixedY", 650f); Put(tune, "biomeFixedZ", -410f);
        float radius = (float)Prop("BiomeRadius");
        Expect(Vector3.Distance((Vector3)Prop("BiomeCenter"), new Vector3(12, 650, -410)) >= 220 + radius, "09 Abstand zur Flugbahn");
        Put(tune, "biomeFixedX", 3f); Put(tune, "biomeFixedY", 545f); Put(tune, "biomeFixedZ", -551f);

        for (int i = 0; i < 5; i++)
        {
            Put(tune, "rivalPace" + (i + 1), 10f + i);
            Expect((float)Call("RivalPace", i) == 10 + i && (float)Call("RivalPace", (i + 1) % 5) == (float)Of(tune, "racePace"),
                "Gegnertempo einzeln " + (i + 1));
            Put(tune, "rivalPace" + (i + 1), 0f);
        }

        // Sieg, Wäsche und Rückfahrt über die Barriere
        Set("bikeJumps", true);
        Set("champion", false);
        Place("City", Gate - 40, 96, 90, 0);
        Call("BeginAwards");
        for (float t = 0; t < 40 && (float)Get("raceCeremony") >= 0; t += .1f)
            Call("TickAwards", .1f);
        Expect((bool)Get("champion"), "Ehrung endet mit Sieg");
        bool jumped = false;
        Ride(1, 0, 14f, () =>
        {
            var me = (Vector2)Prop("BikeInCity");
            if (!jumped && me.x > Gate - (float)Get("bikeSpeed") * .22f - .9f)
                (jumped, _) = (true, SetJump());
        });
        Expect(jumped && ((Vector2)Prop("BikeInCity")).x > Gate + 5, "Rücksprung in die Stadt: " + ((Vector2)Prop("BikeInCity")).x.ToString("0.0") + " gegen " + Gate.ToString("0.0"));

        // Palast, Abwurf, Helikopter, Empfang
        Place("City", 0, 166, 0, 0);
        Call("TickPalaceGate", .1f);
        Expect((bool)Prop("PalaceScene"), "Sieger darf zum Palast");
        Ride(0, 0, 1.9f);
        Ride(0, 0, 3);
        Expect((bool)Prop("Tossed") && !(bool)Get("leftBehind"), "10 Liegen nach dem Aufprall");
        Ride(0, 0, 8);
        Expect((bool)Prop("Broadcasting"), "12 Rückflug auf den Bildschirmen");
        Render("return_flight");
        Vector3 screen = CityAt(-10, 108, 5.1f);
        LookFrom(screen + Vector3.back * 9, screen);
        Render("return_broadcast");
        NoLook();
        Ride(0, 0, (float)Prop("HaulDuration") + 4);
        Ride(0, 0, 1.2f);
        Render("return_welcome");
        Ride(0, 0, 24);
        Expect((bool)Get("backInYard") && !(bool)Prop("Broadcasting") && (bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat"),
            "10 Zu Fuß zurück auf dem Schrottplatz");
        Vector3 hero = (Vector3)Prop("HeroPoint");
        Set("moveZ", 1f);
        Sim(1);
        Set("moveZ", 0f);
        Expect(Vector3.Distance(hero, (Vector3)Prop("HeroPoint")) > .15f, "Laufen nach der Landung");

        // Pflanzen, speichern, laden
        Expect((int)Get("seedMask") == 1, "13 Samen mitgebracht");
        Vector3 planter = (Vector3)Call("Planter", 0);
        Set("x", planter.x); Set("z", planter.z);
        Expect((bool)Call("UseGarden"), "13 Samen pflanzen");
        Call("TickGarden", 12f);
        Vector3 lamp = (Vector3)Prop("GardenLamp");
        Set("x", lamp.x); Set("z", lamp.z); Set("use", true);
        Call("TickGardenLamp", .02f);
        Expect((float)Get("savedGlow") > 0, "Speichern an der Lampe");
        Set("leftBehind", false);
        Call("LoadPlanet", true);
        Call("RestoreMoment");
        Expect((bool)Get("backInYard") && (int)Get("plantedMask") == 1 && ((float[])Get("plantAge"))[0] >= 12, "13 Wachstum geladen");
        Expect((bool)Get("leftBehind") && !(bool)Prop("OnBikeSeat") && (bool)Prop("InYard"), "Geladen zu Fuß");

        Call("ReplayPickup");
        Expect((bool)Prop("PalaceScene"), "Abholung wiederholen");
        Call("ChapterJump", 23);
        Sim(.3f);
        Expect((bool)Prop("OnBikeSeat") && !(bool)Get("champion") && !(bool)Get("backInYard"), "Sprungpunkt setzt zurück");
    });
}
