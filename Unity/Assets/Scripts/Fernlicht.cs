using UnityEngine;

// Einstiegspunkt: Unity-Lebenszyklus, Hauptschleife und Spielzustände.
public sealed partial class Fernlicht : MonoBehaviour
{
    /// <summary>Startet ein neues Spiel oder setzt einen Spielstand fort.</summary>
    void StartGame(bool resume)
    {
        LoadSession(resume);
        ResetWorld(resume ? stored : 0);
        oldSave = false; // nur ResetWorld braucht das alte Format
        characterEditorOpen = !resume;
        headOut = 0; // im Editor fährt der Kopf zuerst aus
        leverWanted = leverClicked = false;
        leverPulled = NotPulled;
        scopeClock = portraitDash = 0;
        state = resume ? 1 : 0;
        Lock(resume);
        if (resume)
        {
            Sound("start", .52f);
        }
    }

    /// <summary>Verlässt den Figureneditor und startet die Absturzsequenz.</summary>
    void BeginFromCharacterEditor()
    {
        if (signalOut) signalOut.Stop();
        characterEditorOpen = false;
        launchTime = -1;
        cameByFlight = false;
        sceneTime = 0;
        state = StateCrash;
        Lock(true);
        Sound("jet", .79f);
    }

    /// <summary>Beendet die Absturzsequenz und übergibt die Steuerung.</summary>
    void Wake()
    {
        state = StatePlaying;
        sceneTime = 0;
        Spawn();
        LoadTuning();
        // Die Figur schaut zur Erde und streckt kurz darauf die Hand nach ihr aus
        yaw = dir = EarthBearing * Mathf.Deg2Rad;
        pitch = -.1f;
        earthWait = cfg.earthReachDelay;
        life = maxLife * .3f;
        skillStatsOpen = false; // erst nach dem Blick zur Erde, siehe UpdateEarthReach
        statsAfterEarth = true;
        Sound("breath", .63f);
        Speak(1);
    }

    /// <summary>Wechselt zwischen Spiel und Pause.</summary>
    void Pause()
    {
        quitAsk = false;
        DropNumber();
        if (state == StatePaused)
        {
            state = resumeState;
            Lock(state == StatePlaying || state == StateCrash || state == StateRescue);
            return;
        }
        resumeState = state;
        state = StatePaused;
        Lock(false);
        shoot = false;
        tap = false;
        use = false;
        jump = false;
        aim = false;
    }

    /// <summary>Ein Simulationsschritt: Zeit, Zwischensequenzen, Bewegung, Klima, Tiere und Kampf.</summary>
    void Sim(float dt)
    {
        if (state == StateEditor)
            return;
        if (state == StatePaused)
            return;
        TickLookHold(dt);
        if (state == StateDead)
        {
            TickWeather(dt); // Regen und Blitze sollen nicht in der Luft stehen bleiben
            CalmAnimals(dt);
            loadFade += dt;
            return;
        }
        if (state == StateDying)
        {
            deathTimer = Min(2.2f, deathTimer + dt);
            clock += dt;
            shake = Max(0, shake - dt * .72f);
            TickWeather(dt);
            CalmAnimals(dt);
            TickMotes(dt);
            if (deathTimer >= 2.2f)
            {
                EndDeath();
            }
            return;
        }
        if (state == StateRescue)
        {
            TickRescue(dt);
            TickWeather(dt);
            if (RescueFlies) // sonst laufen die Tiere in TickRescueWorld weiter
                CalmAnimals(dt);
            TickMotes(dt);
            TickTerminal(dt);
            return;
        }
        feedbackTimer = Max(0, feedbackTimer - dt);
        chatter -= dt;
        catchTime = Max(0, catchTime - dt);
        beeFall = Max(0, beeFall - dt);
        TickBeeBurrow(dt);
        TickStruckBee(dt);
        DropEmptySpeech();
        if (chatter <= 0 && Max(feedbackTimer, speechTimer) > .74f)
        {
            syllable = (syllable + 1) % 3;
            Sound(
                speaker == SpeakerApe ? "gorilla"
                    : speaker == 2 ? "radioTalk"
                    : ((speaker == 1 ? "old" : "talk") + syllable),
                speaker == 2 ? .54f : .345f
            );
            chatter = speaker == 2 ? 2 : Rand(1.12f, 1.49f);
        }
        clock += dt;
        sceneTime += dt;
        speechTimer = Max(0, speechTimer - dt);
        PassTime(dt);
        TickWeather(dt);
        TickMotes(dt);
        TickTerminal(dt);
        if (state == StatePlaying && biome == BiomeSnow)
        {
            playerBreathTimer -= dt;
            if (playerBreathTimer <= 0)
            {
                SpawnBreath(x + Sin(dir) * .41f, y + 1.62f, z + Cos(dir) * .41f, dir, .37f);
                playerBreathTimer = fast ? 1.18f : 2.05f;
            }
            npcBreathTimer -= dt;
            if (npcBreathTimer <= 0 && inuitDoor < 1 && Dist(nx - x, nz - z) < 48)
            {
                Vector3 host = HostAt();
                SpawnBreath(
                    host.x + Sin(guardYaw) * .41f,
                    host.y + HostHead + .02f,
                    host.z + Cos(guardYaw) * .41f,
                    guardYaw,
                    .37f
                );
                npcBreathTimer = 2.16f;
            }
        }
        if (state == StateCrash)
        {
            if (sceneTime >= .46f && sceneTime - dt < .46f)
                Speak(0);
            if (sceneTime >= CrashImpact && sceneTime - dt < CrashImpact)
            {
                Sound("crash", .84f);
                Burst(-7, 1, 9, "coal", 57, .73f);
            }
            if (sceneTime >= BotImpact && sceneTime - dt < BotImpact)
                Sound("cellBoom0", cfg.burstGain);
            if (sceneTime > Max(5.87f, BotImpact + Max(cfg.botArmTime + .32f, cfg.botHeadTime) + .62f))
                Wake();
            return;
        }
        hit -= dt;
        hand = Max(0, hand - dt);
        latch -= dt;
        attack -= dt;
        invul = Max(0, invul - dt);
        kick = Max(0, kick - dt);
        shake = Max(0, shake - dt * .72f);
        ouch = Max(0, ouch - dt);
        fade = Max(0, fade - dt * 1.53f);
        if (dialog != 0)
        {
            ceremony += dt;
            if (ceremony > 5.56f || D(HostAt().x, HostAt().z) > 7)
                dialog = 0;
        }
        // Geht der Inuit los, bleibt die Kamera bei der Figur
        float focusTarget = dialog > 0 && D(nx, nz) < 4.3f && !HostAway ? 1 : 0;
        conversation = Lerp(conversation, focusTarget, dt * 6.38f);

        if (!InRealm) SetCourse();
        if (TickContinuation(dt)) return;
        bool beforeGround = grounded;
        TickHost(dt);
        TickDragon(dt);
        TickGarden(dt);
        TickStory(dt);
        TickShield(dt);
        TickWreckSound();
        TickFling(dt);
        TickVisitView(dt);
        TickGuests(dt);
        if (Visiting)
            TickVisit(dt);
        else
            Travel(dt);
        if(InYard && leftBehind && !backInYard) PalaceFootBounds();
        TickLava(dt);
        if (!InRealm && !Carried && !Visiting) TryBoard();
        if (OnShell || ejecting)
        {
            nearestFire = -1;
            Climate(dt);
            return;
        }
        TickStar(dt);
        Swarm(dt);
        TickBeeLook(dt);
        Nearby();
        airBlend = Lerp(airBlend, grounded ? 0 : 1, dt * 14);
        if (grounded && !beforeGround)
            landingStage = 0;
        landingStage = Sat(landingStage + dt * 2.97f);
        landDip = .104f * ClipPose(44, landingStage);
        if (grounded && grapple <= 0)
        {
            if (DX(x, z) < 68 || peak == 0 || D(Anchor(peak).x, Anchor(peak).z) < 5.9f)
            {
                safeX = x;
                safeZ = z;
                safeYaw = yaw;
            }
        }
        if (use && !OnShell && !ejecting)
        {
            if (!UseGarden()) Interact();
            Nearby();
        }
        if (state == StatePlaying)
        {
            if (InRealm)
                RealmLife(dt);
            else if (!Visiting) // im Iglu ist es warm und die Zeit gehört dem Gespräch
                Climate(dt);
            if (state != StatePlaying)
                return;
            if (!InRealm)
                Wildlife(dt);
            if (state != StatePlaying)
                return;
            SenseThreat(dt);
            if (delay > 0)
            {
                delay -= dt;
                if (delay <= 0)
                    Impact(0);
            }
            TickCast(dt);
            // Die Angel wirft je Tastendruck einmal aus, sonst angelte sie beim Halten von selbst
            if (!OnShell && !ejecting && (RodWorn ? tap : shoot || tap) && conversation < .18f && !Visiting && !Flinging)
                Combat();
            injury = Lerp(injury, Sat((95 - life) / 76), dt * 4);
            crouch = Lerp(crouch, sneak ? 1 : 0, dt * 11);
        }
        jump = false;
        use = false;
        tap = false;
        camY = Lerp(camY, y, dt * (grapple > 0 ? 14 : 8.7f));
        zoom = Lerp(zoom, aim ? 1 : 0, dt * 9);
        tilt = Lerp(tilt, 0, dt * 6.86f);
    }

    /// <summary>Bewegt alle Partikel.</summary>
    void TickMotes(float dt)
    {
        TickNoseBubbles(dt);
        for (int i = 0; i < motes.Count; i++)
        {
            Particle f = motes[i];
            if (f.ttl <= 0)
                continue;
            f.x += f.u * dt;
            f.y += f.v * dt;
            f.z += f.w * dt;
            if (f.id == "airBubble" || f.id == "seaBubble")
                f.v += .13f * dt;
            else if (f.id == "breath")
            {
                f.v += .14f * dt;
                f.size += .19f * dt;
                f.u = Lerp(f.u, Sin(clock + f.z) * .11f, dt * .7f);
                f.w = Lerp(f.w, Cos(clock * .8f + f.x) * .11f, dt * .7f);
            }
            else
                f.v -= 5.08f * dt;
            f.ttl -= dt;
        }
    }

    /// <summary>Führt die Simulation in festen Schritten von 1/90 Sekunde aus, unabhängig von der Bildrate.</summary>
    void Tick(float dt)
    {
        accum += Min(dt, .1f) * (state == StatePlaying ? cfg.timeScale : 1);
        while (accum >= 1f / 90)
        {
            RememberStep();
            Sim(1f / 90);
            accum -= 1f / 90;
        }
        MixTunes(dt);
        MixYardWeather(dt);
        MixCityLife(dt); // World/Fernlicht.CityLife.cs
        // Im Figureneditor klingt die Abenteurer-Musik, sonst die Biom-Musik
        bool editing = characterEditorOpen && !TunesRule;
        float level = (state == StatePaused ? .19f : .386f);
        Mix(Visiting ? 5 : biome, dt, editing ? 0 : (TunesRule ? 0 : music * daylight) * level);
        MixAdventure(dt, editing ? music * level : 0);
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern bool SetWindowText(System.IntPtr window, string text);
#endif

    /// <summary>Von Unity beim Start aufgerufen: erzeugt Kamera, Ton, Materialien, Modelle und Welt.</summary>
    void Awake()
    {
        Centre = Shader.PropertyToID("_Centre");
        LoadRunCycle();
        var cameraGO = new GameObject("Follow Camera");
        cameraGO.tag = "MainCamera";
        viewCamera = cameraGO.AddComponent<Camera>();
        viewCamera.nearClipPlane = .06f;
        viewCamera.farClipPlane = 420;
        viewCamera.clearFlags = CameraClearFlags.SolidColor;
        viewCamera.backgroundColor = new Color(.58f, .9f, .98f);
        cameraGO.AddComponent<AudioListener>();
        if (Silent())
            AudioListener.volume = 0;
        InitializeBreathRenderer();
        InitializeWeather();
        InitializeScreenEffects();
        InitializeStatsIcon();
        InitializeTerminal();
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.spatialBlend = 0;
        ambientOut = gameObject.AddComponent<AudioSource>();
        foley = gameObject.AddComponent<AudioSource>();
        master = Pref("master");
        music = Pref("music");
        effects = Pref("effects");
        nature = Pref("nature");
        bodySounds = Pref("bodySounds");
        ApplyMix();
        shadowMap = new RenderTexture(
            2048,
            2048,
            24,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Linear
        );
        shadowMap.filterMode = FilterMode.Point;
        shadowMap.wrapMode = TextureWrapMode.Clamp;
        shadowMap.Create();
        caster = new Material(Resources.Load<Shader>("CanopyDepth"));
        depthPass = new UnityEngine.Rendering.CommandBuffer { name = "Fernlicht • Sonnenlicht" };
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>(""))
            clips[clip.name] = clip;
        MakeCampSounds();
        MakeDialSounds();
        MakeBrushSounds();
        MakeScopeSounds();
        oldSave =
            !PlayerPrefs.HasKey("fernlicht.nacht") && PlayerPrefs.GetInt("fernlicht.wild", 0) > 0;
        stored = PlayerPrefs.GetInt(oldSave ? "fernlicht.wild" : "fernlicht.nacht", 0);
        StartTunes();
        for (int i = 0; i < channels.Length; i++)
        {
            channels[i] = gameObject.AddComponent<AudioSource>();
            channels[i].clip = clips["score" + i];
            channels[i].volume = 0;
            channels[i].loop = true;
            channels[i].Play();
            if (i < 5)
            {
                var air = breeze[i] = gameObject.AddComponent<AudioSource>();
                AudioClip fallback = clips[i == 1 ? "air0" : "air" + i];
                string ambienceKey =
                    i == 0 ? "ambience_jungle"
                    : i == 1 ? "ambience_autumn"
                    : i == 3 ? "ambience_blizzard"
                    : i == 4 ? "ambience_rainwater"
                    : null;
                AudioClip generated = null;
                if (ambienceKey != null)
                    clips.TryGetValue(ambienceKey, out generated);
                AudioClip configured =
                    biomeAmbience != null && i < biomeAmbience.Length ? biomeAmbience[i] : null;
                air.clip =
                    configured != null ? configured : (generated != null ? generated : fallback);
                air.volume = 0;
                air.loop = true;
                air.Play();
            }
        }
        var shader = Resources.Load<Shader>("Island");
        materials = new Material[17];
        for (int i = 0; i < 4; i++)
        {
            materials[i] = new Material(shader);
            materials[i].SetFloat("_Kind", i);
            materials[i].SetTexture("_Sun", shadowMap);
        }
        materials[4] = new Material(materials[0]);
        materials[4].SetFloat("_HealthIndicator", 1);
        materials[5] = new Material(materials[0]);
        materials[5].SetFloat("_Beacon", 1);
        materials[6] = new Material(materials[0]);
        materials[6].SetFloat("_NightCreature", 1);
        materials[7] = new Material(materials[0]);
        materials[7].SetFloat("_Beacon", 1);
        materials[7].SetFloat("_Health", 0);
        materials[7].SetFloat("_AnimalEye", 1);
        materials[8] = new Material(materials[0]);
        materials[9] = new Material(materials[4]);
        materials[10] = new Material(materials[0]);
        materials[10].SetColor("_CharacterTint", new Color(1f, .91f, .38f));
        materials[10].SetFloat("_Canister", 1);
        materials[11] = new Material(materials[9]);
        materials[11].SetColor("_CharacterTint", Color.white);
        materials[12] = new Material(materials[8]);
        materials[12].SetColor("_CharacterTint", Color.white);
        materials[12].SetColor("_SkinTint", Color.white);
        materials[12].SetColor("_HairTint", HairToneColors[0]);
        materials[13] = new Material(materials[8]);
        materials[13].SetColor("_CharacterTint", HairToneColors[0]);
        materials[14] = new Material(materials[12]);
        materials[14].SetColor("_CharacterTint", Color.white);
        materials[14].SetColor("_SkinTint", Color.white);
        materials[14].SetFloat("_SnowGlove", 1f);
        materials[15] = new Material(materials[6]); // Chromteile der Bären
        materials[15].SetFloat("_Chrome", 1);
        materials[16] = new Material(materials[0]); // Seestern
        materials[16].SetFloat("_Fill", .34f);
        AddQuestMaterial();
        characterPalette = PlayerPrefs.GetInt("fernlicht.characterPalette", 0);
        SetCharacterPalette(characterPalette);
        characterGender = PlayerPrefs.GetInt("fernlicht.characterGender", 0);
        characterHairStyle = PlayerPrefs.GetInt("fernlicht.characterHairStyle", 0);
        characterHeadwear = PlayerPrefs.GetInt("fernlicht.characterGear", 0);
        characterSkinTone = PlayerPrefs.GetInt("fernlicht.characterSkinTone", 0);
        characterHairTone = PlayerPrefs.GetInt("fernlicht.characterHairTone", 0);
        characterPack = PlayerPrefs.GetInt("fernlicht.characterPack", 0);
        characterShoes = PlayerPrefs.GetInt("fernlicht.characterShoes", 0);
        characterBeard = PlayerPrefs.GetInt("fernlicht.characterBeard", -1);
        characterBeardStyle = PlayerPrefs.GetInt("fernlicht.characterBeardStyle", 0);
        characterBeardTone = PlayerPrefs.GetInt("fernlicht.characterBeardTone", -1);
        LoadPartColors();
        SetCharacterAppearance();
        foreach (Material material in materials)
            material.enableInstancing = true;
        caster.enableInstancing = true;
        LoadMeshes(Resources.Load<TextAsset>("Lumen").bytes);
        // Neuere Modelle liegen in eigenen Dateien und ersetzen gleichnamige aus Lumen.bytes
        foreach (
            string file in new[]
            {
                "CreatureModels",
                "PropModels",
                "PlantModels",
                "StructureModels",
                "PlayerModels",
                "FarModels",
                "QuestModels",
                "NightModels",
                "KangarooModels",
                "MenuModels",
                "SagaModels",
                "RealmModels",
                "StoryModels",
                "ActModels",
                "TaleModels",
                "WorldModels", // neue Karte, ersetzt alle älteren Weltmodelle davor
                "WorkshopModels",
                "VoyageModels",
                "VehicleModels", // Bewohner des Autoplaneten, ersetzt die einfachen Formen aus VoyageModels
                "ScrapyardModels", // Zaun, Autoleichen und Schrott auf dem Autoplaneten
                "Orbit",
                "SkyModels", // Erde und Flugobjekte am Himmel
                "HighwayModels", // Motorrad, Motorhaube, Highway und Großstadt
                "CityModels", // Stationen der Stadt, Wetter- und Pampa-Requisiten
                "ClubModels",
                "SkyClub",
                "RunningGear",
                "Recovery",
                "Badlands",
                "Juniors",
                "PressLine",
                "K9Models",
                "AirFence",
                "Pierrot",
                "PlanetModels", // neues Motorrad, Flugplatz, Attraktionen, Polizei, Aufzug
                "CourtModels", // Frosch-Barde, Dachs-Schmied und Burgschnecke im Ritter-Universum
                "BugModels", // Glühwürmchen am Terminal des Erfinders
                "HeroModels", // Spielfigur, Kapselroboter und Terminal, muss zuletzt kommen
                "ShoeModels", // Schuhe der Spielfigur in weiteren Farben
                "TouchModels", // Zeigehand und Monitor für das Hologramm-Menü, eigene Namen
                "StingModels", // Biene ohne Stachel, Greifhaken, Seil am Rückengerät
                "ErrandModels", // Alltag der Fahrzeuge, Topf und Feuer, Butter, Reifenplanet
                "CityLifeModels", // Straßenmobiliar, Bremsqualm, Auspuffflamme, Radio und Luftverkehr der Stadt
                "FlightFit",
                "FluxDrive",
                "ArenaModels",
                "RaceHurdle",
                "ArenaWorld", // Strecke, Tribünen, Eingang, Startbox und einfache Besucher der Arena
                "ArenaShow",
                "Ceremony", // Fans, Snack-Wagen, Drohnen, Großbildschirm und Moderator der Arena
                "HubModels", // Hub, Straßen, Schilder, Zaun und verbeulte Wagen der Stadt
                "CityFunModels", // Damen, Kinder, Tankwart, Orte, Fußball, Schleuse und Benzinbrunnen der Stadt
                "PartyModels", // Party auf dem Aussichtsdeck, Rich Girl, Champagner und das aufgerissene Auge
                "LostArmModels",
                "SpaceportModels", // Weltraumbahnhof, Außerirdische, Geschosse und Schäden des Vorspanns
            }
        )
        {
            var models = Resources.Load<TextAsset>(file);
            if (models != null)
                LoadMeshes(models.bytes);
        }
        PaintCityCars();
        // Berechnete Klänge des Autoplaneten, auch nach dem Laden eines Spielstands vorhanden
        PlanetSounds();
        CarClips();
        HubClips();
        StationClips();
        PlaceClips();
        MatchClips();
        PartyClips();
        // Sonst gehen Modelle erst beim ersten Zeichnen an die Grafikkarte und Klänge erst beim ersten Abspielen in den
        // Speicher: ein Ruckler, etwa an der Schranke der Stadt
        foreach (Mesh mesh in meshes.Values)
            mesh.UploadMeshData(false);
        foreach (AudioClip clip in clips.Values)
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
        Application.targetFrameRate = 144;
        Physics.simulationMode = SimulationMode.Script; // Kollision rechnet World/Fernlicht.Collision.cs selbst
        useGUILayout = false; // die Menüs setzen alles selbst, so entfällt ein Durchgang je Bild
        LoadScreen();
        bool resume = stored > 0;
        Roll(resume ? SavedSeed() : 0); // dieselbe Karte wie beim Speichern
        Layout();
        statsKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.statsKey", (int)KeyCode.V);
        LoadWeaponKeys();
        respawnKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.respawnKey", (int)KeyCode.R);
        sessionStored = resume;
        LoadSavedAt();
        StartGame(resume);
        LoadTuning();
        WarmArena();
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Den Produktnamen für bestehende Spielstände und PlayerPrefs beibehalten.
        if (!Application.isBatchMode)
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            string title = Txt("look.title");
            if (!Blank(title) && !SetWindowText(process.MainWindowHandle, title))
                Debug.LogWarning("Fenstertitel konnte nicht gesetzt werden.");
        }
#endif
        calmUntil = calmStart ? Time.realtimeSinceStartup + cfg.respawnCalm : 0;
        calmStart = false;
        if (characterEditorOpen)
            RandomizeLook();
        life = maxLife * .3f;
        if (resume)
            RestoreMoment();
        BuildWorldBodies();
    }

    /// <summary>Gibt selbst erzeugte Grafikdaten frei.</summary>
    void OnDestroy()
    {
        ReleaseClub();
        ReleaseShow();
        if (landingAtlas) Destroy(landingAtlas);
        if (portLanding) Destroy(portLanding);
        if (landingClouds) Destroy(landingClouds);
        if (portEarth) Destroy(portEarth);
        if (portClouds) Destroy(portClouds);
        if (orbitAtlas) Destroy(orbitAtlas);
        if (orbitBall) Destroy(orbitBall);
        if (orbitRock) Destroy(orbitRock);
        if (orbitTrail) Destroy(orbitTrail);
        if (alarmTone) Destroy(alarmTone);
        if (sosTone) Destroy(sosTone);
        depthPass?.Release();
        if (breathMaterial)
            Destroy(breathMaterial);
        if (breathQuad)
            Destroy(breathQuad);
        if (weatherMesh)
            Destroy(weatherMesh);
        ReleaseStorm();
        ReleasePortrait();
        foreach (WeatherLayer layer in weatherLayers)
            if (layer.material)
                Destroy(layer.material);
        if (lensMaterial)
            Destroy(lensMaterial);
        if (statsIconStanding)
            Destroy(statsIconStanding);
        if (statsIconRunning)
            Destroy(statsIconRunning);
        ReleaseSpeechPlates();
        if (introBackdrop)
            Destroy(introBackdrop);
        if (padPrompt)
            Destroy(padPrompt);
        ReleaseHud();
        ReleaseTerminal();
        ReleaseMenuHologram();
        ReleaseDigitalFont();
        if (shadowMap)
        {
            shadowMap.Release();
            Destroy(shadowMap);
        }
        if (caster)
            Destroy(caster);
        foreach (var mesh in meshes.Values)
            Destroy(mesh);
        if (materials != null)
            foreach (var mat in materials)
                Destroy(mat);
        if (viewCamera != null)
            Destroy(viewCamera.gameObject);
    }

    /// <summary>Öffnet oder schließt das Pausemenü, wenn möglich mit der Fahrt in UI/Fernlicht.PauseDevice.cs.</summary>
    void Toggle()
    {
        quitAsk = false;
        DropNumber();
        if (!SteerMenuRide())
            SwitchPause();
    }

    /// <summary>Pause samt angehaltener Figurenstimme und gespeicherten Einstellungen.</summary>
    void SwitchPause()
    {
        Pause();
        if (state == StatePaused)
            foley.Pause();
        else
        {
            foley.UnPause();
            SaveMix();
        }
    }

    /// <summary>
    /// Beginnt ein neues Spiel mit leerem Spielstand, der bisherige wird gelöscht. Einstellungen und Debug-Werte
    /// bleiben erhalten.
    /// </summary>
    void RestartGame()
    {
        SaveMix();
        KeepSettings();
        ForgetSession();
        PlayerPrefs.DeleteKey("fernlicht.characterPalette");
        PlayerPrefs.DeleteKey("fernlicht.characterGender");
        PlayerPrefs.DeleteKey("fernlicht.characterHairStyle");
        PlayerPrefs.DeleteKey("fernlicht.characterGear");
        PlayerPrefs.DeleteKey("fernlicht.characterSkinTone");
        PlayerPrefs.DeleteKey("fernlicht.characterHairTone");
        PlayerPrefs.DeleteKey("fernlicht.characterPack");
        PlayerPrefs.DeleteKey("fernlicht.characterShoes");
        PlayerPrefs.DeleteKey("fernlicht.characterBeard");
        PlayerPrefs.DeleteKey("fernlicht.characterBeardTone");
        DeletePartColors();
        PlayerPrefs.DeleteKey("fernlicht.characterBeardStyle");
        PlayerPrefs.Save();
        ReloadScene();
    }

    /// <summary>Lädt nach dem Tod den letzten Spielstand vom Terminal.</summary>
    void ReloadSession()
    {
        SaveMix();
        KeepSettings();
        calmStart = true;
        ReloadScene();
    }

    static bool calmStart; // die Szene lädt gerade den letzten Spielstand nach einem Tod
    float calmUntil; // bis dahin öffnet nichts das Pausemenü (Zeit seit Programmstart)

    /// <summary>
    /// Kurz nach "Loading last save". Ein beim Sterben gedrücktes Escape oder das Fenster, das beim Laden kurz den Fokus
    /// verliert, soll das Pausemenü nicht öffnen.
    /// </summary>
    bool reloadRequested;
    bool CalmStart => Time.realtimeSinceStartup < calmUntil;

    /// <summary>Baut die Szene neu auf. Sie setzt den Spielstand fort, wenn es einen gibt.</summary>
    static void ReloadScene()
    {
        UnityEngine.Random.InitState(unchecked((int)System.DateTime.UtcNow.Ticks));
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
        );
    }

    /// <summary>Pausiert, wenn das Fenster den Fokus verliert.</summary>
    void OnApplicationFocus(bool focus)
    {
        if (!focus && debugOpen)
            KeepSettings();
        if (!focus && state == StatePlaying && !CalmStart)
            SwitchPause();
        else if (!focus && rideActive && !quitting)
            rideWay = 1;
    }

    /// <summary>Sichert beim Beenden die Einstellungen. Den Spielstand schreibt nur das Terminal.</summary>
    void OnApplicationQuit()
    {
        SaveMix();
        KeepSettings();
    }

#if UNITY_EDITOR
    static System.Action demoInput; // Vorführung im Editor, siehe Editor/FernShow.cs
#endif

    /// <summary>Von Unity in jedem Bild aufgerufen: Eingabe lesen, simulieren, zeichnen.</summary>
    void Update()
    {
        HideBetween();
        if (pendingWorld >= 0)
        {
            int seed = pendingWorld;
            pendingWorld = -1;
            RebuildWorld(seed);
        }
        float dt = Time.unscaledDeltaTime;
        WatchScreen();
        if (screenSettle > 0)
        {
            screenSettle -= dt;
            if (screenSettle <= 0)
                SettleScreen();
        }
        if (IntroRunning)
        {
            TickIntro(dt);
            DrawScene(viewCamera.aspect);
            PaintShadows();
            return;
        }
        if (state == StatePlaying)
        {
            skillLevelUpToast = Max(0, skillLevelUpToast - dt);
            if (skillLevelUpToast <= 0)
                orbLevelUpType = 0;
        }
        if (viewCamera)
            viewCamera.farClipPlane = FarPlane;
        WatchSpeed(dt);
        HandleMobileInput();
        ReadGamepad(dt);
        if (state != StatePlaying)
            RestToggles();
        bool click = !Application.isMobilePlatform && Input.GetMouseButtonDown(0);
        if (debugMovie && !debugOpen && state != StatePaused && Time.unscaledTime - movieStarted > .4f)
        {
            if (Down(PadB) || Down(KeyCode.Escape))
            {
                debugMovie = false;
                ReloadSession();
                return;
            }
            if (state == StatePlaying && story == StoryNone && courtScene == 0 && !Launching)
                debugMovie = false;
        }
        if (quitting) { } // die Figur legt sich schlafen, siehe UI/Fernlicht.Farewell.cs
        else if (debugOpen)
        {
            if (
                Down(KeyCode.P) && !TypingText
                || Down(KeyCode.Escape)
                || Down(PadB)
                || Down(PadView)
            )
            {
                // Escape und B räumen erst das Suchfeld, P schließt gleich und lässt den Begriff stehen
                if (!CloseSubMenu() && !((Down(KeyCode.Escape) || Down(PadB)) && ClearSearch()))
                    CloseTools();
            }
        }
        else if (
            (Down(KeyCode.P) || Down(PadView))
            && (state == StatePlaying || state == StatePaused || state == StateCrash || characterEditorOpen)
        )
            OpenTools();
        else if (state == StateEditor && characterEditorOpen && launchTime < 0 && !PickerOpen
            && !LeverBusy && Down(PadMenu))
        {
            Sound("uiBack", cfg.gearClick);
            turning = gearHot = false;
            Toggle();
        }
        else if (quitAsk && state == StateDead && (Down(KeyCode.Escape) || Down(PadB)))
            CloseSubMenu();
        else if ((Down(statsKey) || Down(PadY)) && state == StatePlaying)
        {
            skillStatsOpen = !skillStatsOpen;
        }
        else if ((Down(respawnKey) || Down(PadRightStick)) && state == StatePlaying)
        {
            if (!Visiting && !Flinging)
                PlaceStar();
        }
        else if (
            (!characterEditorOpen || state == StatePaused)
            && (Down(KeyCode.Escape) || Down(PadMenu) || Down(PadB) && state == StatePaused)
            && state != StateDead
        )
        {
            if (!CloseSubMenu() && !CalmStart)
                Toggle();
        }
        else if (state == StatePlaying)
        {
            if (click)
                Lock(true);
            float dx =
                (Application.isMobilePlatform ? 0 : Input.GetAxisRaw("Mouse X") * .0285f)
                + (Held(KeyCode.RightArrow) - Held(KeyCode.LeftArrow)) * dt * 2
                + mobileLookDelta.x;
            float dy =
                (Application.isMobilePlatform ? 0 : -Input.GetAxisRaw("Mouse Y") * .0285f)
                + (Held(KeyCode.DownArrow) - Held(KeyCode.UpArrow)) * dt * 1.6f
                + mobileLookDelta.y;
            ShapeLook(ref dx, ref dy);
            Vector2 padTurn = PadLookDelta(dt);
            dx += padTurn.x;
            dy += padTurn.y;
            float side = Mathf.Clamp(
                    Held(KeyCode.D) - Held(KeyCode.A) + mobileMove.x + padMove.x,
                    -1,
                    1
                ),
                ahead = Mathf.Clamp(
                    Held(KeyCode.W) - Held(KeyCode.S) + mobileMove.y + padMove.y,
                    -1,
                    1
                );
            ReadWeaponSwitch();
            jumpHeld = Held(KeyCode.Space) + Held(PadA) > 0;
            bikeBrakeAlt = Held(KeyCode.LeftShift) + Held(PadX) > 0;
            bool leap = Down(KeyCode.Space) || Down(InYard && OnBikeSeat && bikeJumps && cfg.bikeJumpPad >= .5f ? PadRightBumper : PadA) || mobileJump;
            StepToggles(
                Held(KeyCode.LeftShift) + Held(KeyCode.RightShift) + Held(PadLeftBumper) > 0
                    || (sprintToggle ? Held(PadLeftStick) > 0 : padSprint)
                    || mobileRun,
                Held(KeyCode.C) + Held(PadB) > 0 || mobileSneak,
                leap,
                Dist(side, ahead) > .1f,
                dt,
                out bool run,
                out bool low
            );
            InputFrame(
                side,
                ahead,
                dx,
                dy,
                run,
                low,
                leap,
                Down(KeyCode.E) || Down(PadX) || mobileUse,
                !Application.isMobilePlatform && Input.GetMouseButton(0)
                    || Held(KeyCode.F) > 0
                    || padFire
                    || mobileFire,
                click || Down(KeyCode.F) || padFireTap || mobileFireTap,
                !Application.isMobilePlatform && Input.GetMouseButton(1) || padAim || mobileAim
            );
            mobileFireTap = false;
#if UNITY_EDITOR
            demoInput?.Invoke();
#endif
        }
        if (loadingSave && state == StateDead && loadFade >= cfg.deathLoadTime)
        {
            // Bis zum ersten Bild der neuen Szene bleibt die Ladeblende aktiv.
            if (!reloadRequested)
            {
                reloadRequested = true;
                ReloadSession();
            }
            return;
        }
        TickHologram(dt);
        TickCapsule(dt);
        TickMenuRide(dt);
        TickFarewell(dt);
        CountPlayTime(dt);
        Tick(dt);
        SyncBodies();
        ShowBetween(accum * 90);
        DrawScene(viewCamera.aspect);
        PaintShadows();
    }
}
