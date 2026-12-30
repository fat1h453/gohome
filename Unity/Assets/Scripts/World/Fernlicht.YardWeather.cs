using UnityEngine;

// Schrottplatz: dauerhaft grau, dunstig und verregnet, ringsum nur leere Pampa. Alles Mechanische ist fast kaputt.
// Hinter dem Zaun wird es schlagartig klar, die Stadt leuchtet warm. Reine Darstellung, ohne Rand-Aufrufe.
// Modelle: Blender/build_city.py. Regler: Debug-Seiten "Yard Play" und "Highway".
public sealed partial class Fernlicht
{
    float yardSoak, // 0 = klar, 1 = das trübe Wetter des Platzes
        cityGlow, // 0 bis 1: warmes Licht der Stadt
        yardRainDrift,
        carJoy; // 0 = bedrückt, 1 = die Fahrzeuge freuen sich leise
    Material yardRainMaterial;
    AudioSource yardRainSound;

    // Das Ambiente beginnt mit dem ersten Aufsetzen der Zelle, nicht erst nach der Landeszene
    bool YardGloom =>
        InYard && bike < Bike.Jump || courtScene == SkidScene || courtScene == RescueScene || courtScene == FinalScene;

    /// <summary>Einmal je Bild: Wetterübergang, Shaderwerte und Prasseln.</summary>
    void MixYardWeather(float dt)
    {
        // Beim Sprung über den Zaun reißt es in weniger als einer Sekunde auf
        yardSoak = Mathf.MoveTowards(yardSoak, YardGloom ? 1 : 0, dt * (YardGloom ? 1 / Max(.1f, cfg.yardFadeIn) : 1.4f));
        cityGlow = Mathf.MoveTowards(cityGlow, InYard && bike == Bike.City ? 1 : 0, dt * .5f);
        Shader.SetGlobalFloat("_Gloom", yardSoak * cfg.yardGrey);
        Shader.SetGlobalFloat("_Haze", yardSoak * cfg.yardHaze);
        Shader.SetGlobalFloat("_Warm", cityGlow * cfg.cityWarm);
        yardRainDrift += cfg.yardRainSpeed * dt;
        // Leise Freude, solange das Motorrad läuft und fährt
        bool hope = InYard && BikeCheers && (bike == Bike.Drifting || Abs(bikeSpeed) > .6f);
        carJoy = Mathf.MoveTowards(carJoy, hope ? 1 : 0, dt * (hope ? .8f : .35f));

        TickYardCreak();
        float goal = state == StatePlaying ? yardSoak * cfg.yardRain * cfg.yardRainVolume * effects : 0;
        if (!yardRainSound)
        {
            if (goal <= 0 || !clips.TryGetValue("ambience_rainwater", out AudioClip clip))
                return;
            yardRainSound = gameObject.AddComponent<AudioSource>();
            yardRainSound.clip = clip;
            yardRainSound.playOnAwake = false;
            yardRainSound.loop = true;
            yardRainSound.volume = 0;
            yardRainSound.spatialBlend = 0;
        }
        yardRainSound.volume = Mathf.MoveTowards(yardRainSound.volume, Min(1, goal), dt * 1.5f);
        if (yardRainSound.volume > 0 && !yardRainSound.isPlaying)
            yardRainSound.Play();
        else if (yardRainSound.volume <= 0 && yardRainSound.isPlaying)
            yardRainSound.Stop();
    }

    float creakNext; // clock, ab der das nächste Gelenk quietscht
    int creaks;

    /// <summary>Am Windrad und an den losen Teilen ringsum quietscht es in ungleichen Abständen.</summary>
    void TickYardCreak()
    {
        if (!YardGloom || state != StatePlaying || cfg.yardCreak <= 0 || clock < creakNext)
            return;
        creakNext = clock + Max(.5f, cfg.yardCreakEvery) * (.6f + .8f * Scatter(creaks + 71));
        // Jedes dritte Mal das Windrad, sonst etwas in der Nähe der Figur
        Vector3 at = creaks % 3 == 0
            ? CarFloor + new Vector3(YardWest - 5, 6, YardNorth - 12)
            : HeroPoint + new Vector3(12 * Scatter(creaks) - 6, 1, 12 * Scatter(creaks + 13) - 6);
        SoundAt(creaks % 3 == 0 ? "shipCreak" : creaks % 3 == 1 ? "botCreakA" : "botCreakB", cfg.yardCreak, at.x, at.y, at.z);
        creaks++;
    }

    void DrawYardRain()
    {
        float count = cfg.yardRainDrops * cfg.yardRain * yardSoak * (liteGraphics ? .6f : 1);
        var shader = count < 1 || yardRainMaterial ? null : Resources.Load<Shader>("Weather");
        if (shader)
        {
            yardRainMaterial = new Material(shader);
            yardRainMaterial.SetFloat("_Shape", ShapeStreak);
            yardRainMaterial.SetColor("_ColorA", new Color(.66f, .72f, .8f, .45f));
            yardRainMaterial.SetColor("_ColorB", new Color(.85f, .88f, .94f, .8f));
            yardRainMaterial.SetVector("_Box", new Vector3(26, 14, 26));
        }
        if (count < 1 || !yardRainMaterial || !weatherMesh)
            return;
        Material m = yardRainMaterial;
        m.SetVector("_Origin", new Vector3(cx, cy + 1, cz));
        m.SetVector("_Drift", new Vector3(clock * 1.2f, -yardRainDrift, clock * .3f));
        m.SetVector("_Velocity", new Vector3(1.2f, -cfg.yardRainSpeed, .3f));
        m.SetFloat("_Size", .016f);
        m.SetFloat("_Stretch", cfg.yardRainLength / .016f);
        m.SetFloat("_Fine", 1); // ferne Tropfen bleiben mindestens einen Bildpunkt breit
        m.SetFloat("_GlowRange", 0);
        m.SetFloat("_Count", Min(count, MaxWeatherParticles));
        m.SetFloat("_Opacity", Sat(yardSoak));
        m.SetFloat("_Phase", clock);
        m.SetFloat("_Daylight", 1);
        // Die Matrix verschiebt nur die Hüllbox mit: Der Platz liegt weit vom Ursprung, sonst blendete Unity alles aus
        Graphics.DrawMesh(weatherMesh, Matrix4x4.Translate(new Vector3(cx, cy, cz)), m, 0, viewCamera);
    }

    /// <summary>Pfützen auf dem Platz und die Pampa ringsum: Büschel, Steppenläufer, sonst nichts.</summary>
    void DrawPampa(Vector3 floor)
    {
        float west = YardWest,
            south = YardSouth,
            north = YardNorth,
            wide = BorderX - west,
            deep = north - south;
        for (int s = -1; s <= 1; s++)
        for (int t = -1; t <= 1; t++)
            if (s != 0 || t != 0)
                ExtraPiece("motorLand", floor + new Vector3(70 * s + .5f * (west + BorderX), -.55f - .04f * (s * 3 + t + 4), 70 * t + .5f * (south + north)), Quaternion.identity, Vector3.one);
        int puddles = Whole(cfg.yardPuddles * Sat(yardSoak * 2));
        for (int i = 0; i < puddles; i++)
        {
            Vector3 at = floor + new Vector3(west + 2 + (wide - 4) * Scatter(i + 900), .035f, south + 2 + (deep - 4) * Scatter(i + 1300));
            if (!InView(at.x, at.z, 3))
                continue;
            float size = cfg.yardPuddleSize * (.4f + Scatter(i + 40));
            ExtraPiece("yardPuddle", at, Quaternion.Euler(0, 97 * i, 0), new Vector3(size, 1, size));
        }
        int tufts = Whole(cfg.yardTufts);
        for (int i = 0; i < tufts; i++)
        {
            // Rings um den Zaun, je Seite gleich verteilt
            float along = Scatter(i + 2000),
                out_ = 2 + 42 * Sq(Scatter(i + 2500));
            Vector3 at = (i & 3) switch
            {
                0 => new Vector3(west - 20 + (wide + 40) * along, 0, south - out_),
                1 => new Vector3(west - 20 + (wide + 40) * along, 0, north + out_),
                2 => new Vector3(west - out_, 0, south + deep * along),
                _ => new Vector3(BorderX + out_, 0, south + deep * along),
            };
            at += floor;
            if (InView(at.x, at.z, 2))
                ExtraPiece("dryTuft", at, Quaternion.Euler(0, 61 * i, 0), Vector3.one * (.6f + .9f * Scatter(i + 3000)));
        }
        for (int i = 0; i < Whole(cfg.yardWeeds); i++)
        {
            float run = Mathf.Repeat(clock * (1.1f + .7f * Scatter(i + 60)) + 137 * i, wide + 60),
                z = i % 2 == 0 ? north + 4 + 3 * i : south - 4 - 3 * i,
                hop = .5f * Abs(Sin(run * 1.3f));
            Vector3 at = floor + new Vector3(west - 30 + run, .5f + hop, z);
            if (InView(at.x, at.z, 2))
                ExtraPiece("yardWeed", at, Quaternion.Euler(run * 9, 33 * i, run * -115), Vector3.one);
        }
        DrawRuin(floor);
    }

    /// <summary>Flackernde Laternen, ein klapperndes Windrad und lose Türen.</summary>
    void DrawRuin(Vector3 floor)
    {
        float ruin = cfg.yardRuin;
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = floor + new Vector3(Lerp(YardWest + 6, BorderX - 6, i / 3f), 0, i % 2 == 0 ? YardNorth + 1.4f : YardSouth - 1.4f);
            if (!InView(at.x, at.z, 4))
                continue;
            ExtraPiece("deadLamp", at, Quaternion.Euler(0, i % 2 == 0 ? 180 : 0, 0), Vector3.one);
            // Zwei ungleiche Takte: die Lampe stottert, statt gleichmäßig zu blinken
            bool lit = !flashes || ruin <= 0 || Sin(clock * 13 + i * 5) + Sin(clock * 3.7f + i) > .2f * ruin - .4f;
            if (lit)
                DrawGlow(at + new Vector3(i % 2 == 0 ? -.98f : .98f, 3.02f, 0), .9f, .35f, new Color(1, .76f, .4f));
        }
        Vector3 pump = floor + new Vector3(YardWest - 5, 0, YardNorth - 12);
        ExtraPiece("windPump", pump, Quaternion.Euler(0, 90, 0), Vector3.one);
        // Ruckweise: Das Rad hängt und schnappt dann weiter
        float turn = clock * 26 + 22 * ruin * Sin(clock * 2.3f);
        ExtraPiece("windRotor", pump + new Vector3(.75f, 6.55f, 0), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, turn), Vector3.one);
        int doors = 0;
        foreach (Parked p in parked)
        {
            if (p.crowd != Crowd.Dead || p.seed % 3 != 0 || p.model == "crushStack")
                continue;
            if (++doors > 8)
                break;
            Vector3 at = floor + p.at + Quaternion.Euler(0, p.turn, 0) * new Vector3(.98f, 1.05f, .5f) * cfg.vehicleScale;
            if (InView(at.x, at.z, 2))
                ExtraPiece("looseDoor", at, Quaternion.Euler(0, p.turn, 0) * Quaternion.Euler(6 * ruin * Sin(clock * 1.7f + p.seed), 0, 9 * ruin * Sin(clock * .9f + p.seed)), Vector3.one * cfg.vehicleScale);
        }
    }
}
