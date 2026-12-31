using UnityEngine;

// Klanglandschaft: Grundschleifen für Tag und Nacht, einzelne Rufe rund um die Kamera und das Absenken bei wichtigen Signalen.
// Die Klänge selbst erzeugt Tools/generate_sounds.py.
public sealed partial class Fernlicht
{
    /// <summary>Ein Klang, der in unregelmäßigen Abständen irgendwo in der Umgebung zu hören ist.</summary>
    readonly struct AmbientCall
    {
        public readonly int biome; // Biom, in dem er vorkommt
        public readonly bool night; // nachts statt tagsüber
        public readonly bool animal; // Tierruf statt Naturgeräusch; beide haben eigene Pausen
        public readonly string id; // Klangname
        public readonly float volume; // Lautstärke
        public readonly float near; // kleinste Entfernung (m)
        public readonly float far; // größte Entfernung (m)
        public readonly float height; // Höhe über dem Boden (m)

        public AmbientCall(
            int biome,
            bool night,
            bool animal,
            string id,
            float volume,
            float near,
            float far,
            float height
        )
        {
            this.biome = biome;
            this.night = night;
            this.animal = animal;
            this.id = id;
            this.volume = volume;
            this.near = near;
            this.far = far;
            this.height = height;
        }
    }

    // Nachts sind die Rufe weiter weg als jede Angriffsreichweite, damit niemand sie mit einem echten Angriff verwechselt.
    static readonly AmbientCall[] ambientCalls =
    {
        new AmbientCall(BiomeJungle, false, true, "monkeys", .5f, 14, 26, 7),
        new AmbientCall(BiomeJungle, false, true, "frogs", .45f, 10, 20, 0),
        new AmbientCall(BiomeJungle, false, true, "parrot", .6f, 9, 24, 7),
        new AmbientCall(BiomeJungle, false, true, "lizard", .4f, 6, 14, 1),
        new AmbientCall(BiomeJungle, false, false, "birdcall", .45f, 8, 22, 7),
        new AmbientCall(BiomeJungle, false, false, "vine", .5f, 6, 16, 5),
        new AmbientCall(BiomeJungle, false, false, "twig", .5f, 7, 16, 0),
        new AmbientCall(BiomeJungle, true, true, "nightcall", .6f, 24, 38, 5),
        new AmbientCall(BiomeJungle, true, true, "growlFar", .7f, 26, 38, 1),
        new AmbientCall(BiomeJungle, true, true, "frogs", .3f, 16, 28, 0),
        new AmbientCall(BiomeJungle, true, false, "twig", .6f, 13, 24, 0),
        new AmbientCall(BiomeJungle, true, false, "vine", .4f, 14, 24, 5),
        new AmbientCall(BiomeAutumn, false, true, "squirrel", .35f, 8, 18, 5),
        new AmbientCall(BiomeAutumn, false, true, "woodpecker", .5f, 14, 28, 7),
        new AmbientCall(BiomeAutumn, false, true, "birdcall", .5f, 8, 22, 6),
        new AmbientCall(BiomeAutumn, false, false, "leafgust", .6f, 6, 14, 3),
        new AmbientCall(BiomeAutumn, false, false, "leaffall", .6f, 4, 10, 3),
        new AmbientCall(BiomeAutumn, false, false, "leafswirl", .6f, 5, 13, 0),
        new AmbientCall(BiomeAutumn, false, false, "leafrustle", .65f, 6, 15, 0),
        new AmbientCall(BiomeAutumn, false, false, "woodcreak", .4f, 9, 20, 4),
        new AmbientCall(BiomeAutumn, true, true, "owl", .6f, 18, 32, 7),
        new AmbientCall(BiomeAutumn, true, true, "fox", .22f, 26, 38, 1),
        new AmbientCall(BiomeAutumn, true, false, "woodcreak", .6f, 14, 26, 4),
        new AmbientCall(BiomeAutumn, true, false, "gust", .4f, 12, 20, 4),
        new AmbientCall(BiomeAutumn, true, false, "leaffall", .4f, 12, 20, 3),
        new AmbientCall(BiomeAutumn, true, false, "leafrustle", .5f, 14, 26, 0),
        new AmbientCall(BiomeDesert, false, true, "buzzard", .5f, 20, 34, 16),
        new AmbientCall(BiomeDesert, false, false, "sandhiss", .55f, 6, 15, 1),
        new AmbientCall(BiomeDesert, false, false, "heatping", .5f, 7, 18, 1),
        new AmbientCall(BiomeDesert, false, false, "gust", .45f, 9, 18, 3),
        new AmbientCall(BiomeDesert, true, true, "coyote", .55f, 28, 40, 2),
        new AmbientCall(BiomeDesert, true, false, "dunesong", .7f, 16, 28, 1),
        new AmbientCall(BiomeDesert, true, false, "heatping", .35f, 12, 22, 1),
        new AmbientCall(BiomeSnow, false, true, "husky", .3f, 26, 38, 1),
        new AmbientCall(BiomeSnow, false, false, "gust", .6f, 7, 16, 3),
        new AmbientCall(BiomeSnow, false, false, "icewhistle", .5f, 10, 22, 4),
        new AmbientCall(BiomeSnow, false, false, "icecrack", .5f, 12, 26, 0),
        new AmbientCall(BiomeSnow, true, true, "wolfFar", .75f, 26, 40, 2),
        new AmbientCall(BiomeSnow, true, false, "icewhistle", .5f, 14, 26, 4),
        new AmbientCall(BiomeSnow, true, false, "icecrack", .65f, 16, 30, 0),
        new AmbientCall(BiomeWater, false, true, "frogs", .45f, 9, 20, 0),
        new AmbientCall(BiomeWater, false, true, "birdcall", .3f, 14, 26, 8),
        new AmbientCall(BiomeWater, false, false, "splash", .4f, 9, 20, 0),
        new AmbientCall(BiomeWater, false, false, "drips", .5f, 5, 12, 3),
        new AmbientCall(BiomeWater, true, true, "frogs", .28f, 16, 28, 0),
        new AmbientCall(BiomeWater, true, false, "deepBubble", .75f, 13, 24, 0),
        new AmbientCall(BiomeWater, true, false, "drips", .5f, 8, 18, 3),
        new AmbientCall(BiomeWater, true, false, "splash", .3f, 18, 30, 0),
    };

    // Lautstärke der Grundschleifen je Biom: Dschungel, Herbst, Wüste, Schnee, Wasser
    static readonly float[] dayBedGain = { .3f, .3f, .33f, .44f, .62f };
    static readonly float[] nightBedGain = { .36f, .36f, .38f, .46f, .64f };

    const int VoiceCount = 14; // gleichzeitig hörbare Klänge mit Ort
    const float VoiceRange = 48; // ab dieser Entfernung ist nichts mehr zu hören (m)

    AudioSource[] nightBeds; // Nachtschleifen je Biom, die Tagschleifen liegen in breeze
    float[] bedLevel = new float[10]; // geglättete Lautstärke, 0-4 Tag und 5-9 Nacht
    float[] musicLevel = new float[6]; // geglättete Lautstärke der Musik vor dem Absenken
    AudioSource[] voices; // Klänge mit Ort in der Welt
    AudioLowPassFilter[] voiceMuffle; // dämpft ferne Klänge
    float[] voiceVolume; // Lautstärke vor Regler und Pause
    float duck = 1; // Absenkung von Musik und Wetter: 1 = keine
    float duckTime; // Restzeit der Absenkung
    bool nightSignalled; // Klang zum Einbruch der Nacht lief bereits
    bool soundscapeReady; // Vorbereitung ist erledigt

    /// <summary>Anteil der Nachtstimmung an der Klangmischung: 0 = Tag, 1 = Nacht.</summary>
    float NightTone() => Curve(Sat((.62f - daylight) / .4f));

    /// <summary>Legt Nachtschleifen und räumliche Tonquellen an und setzt die neuen Tagschleifen ein.</summary>
    void PrepareSoundscape()
    {
        soundscapeReady = true;
        nightSignalled = daylight < .4f;
        nightBeds = new AudioSource[breeze.Length];
        for (int i = 0; i < breeze.Length; i++)
        {
            // Eigene Schleifen aus dem Feld biomeAmbience haben Vorrang
            bool custom =
                biomeAmbience != null && i < biomeAmbience.Length && biomeAmbience[i] != null;
            if (!custom && clips.TryGetValue("bed" + i + "_day", out AudioClip day))
            {
                breeze[i].clip = day;
                breeze[i].Play();
            }
            nightBeds[i] = gameObject.AddComponent<AudioSource>();
            nightBeds[i].loop = true;
            nightBeds[i].volume = 0;
            if (clips.TryGetValue("bed" + i + "_night", out AudioClip night))
            {
                nightBeds[i].clip = night;
                nightBeds[i].Play();
            }
        }
        voices = new AudioSource[VoiceCount];
        voiceMuffle = new AudioLowPassFilter[VoiceCount];
        voiceVolume = new float[VoiceCount];
        for (int i = 0; i < VoiceCount; i++)
        {
            var holder = new GameObject("Voice " + i);
            holder.transform.SetParent(transform, false);
            AudioSource voice = voices[i] = holder.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1;
            voice.dopplerLevel = 0;
            voice.spread = 50;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 3;
            voice.maxDistance = VoiceRange;
            voiceMuffle[i] = holder.AddComponent<AudioLowPassFilter>();
        }
    }

    /// <summary>
    /// Spielt einen Klang an einem Ort der Welt. Richtung, Entfernung und Dämpfung ergeben sich von selbst,
    /// volume ist die Lautstärke aus nächster Nähe.
    /// </summary>
    void SoundAt(string id, float volume, float a, float b, float c, float pitch = 1)
    {
        if (!clips.TryGetValue(id, out AudioClip clip))
            return;
        clip = Voiced(id, clip, ref volume);
        if (!soundscapeReady)
            PrepareSoundscape();
        var place = new Vector3(a, b, c);
        float distance = Vector3.Distance(place, viewCamera.transform.position);
        if (distance > VoiceRange)
            return;
        // Freie Quelle suchen, sonst die leiseste ablösen
        int chosen = 0;
        for (int i = 0; i < voices.Length; i++)
        {
            if (!voices[i].isPlaying)
            {
                chosen = i;
                break;
            }
            if (voiceVolume[i] < voiceVolume[chosen])
                chosen = i;
        }
        AudioSource voice = voices[chosen];
        voice.Stop();
        voice.transform.position = place;
        voice.clip = clip;
        voice.pitch = pitch * Random.Range(.93f, 1.07f);
        voiceMuffle[chosen].cutoffFrequency = Mathf.Lerp(
            16000,
            1700,
            Mathf.Sqrt(distance / VoiceRange)
        );
        voiceVolume[chosen] = volume * .63f;
        voice.volume = voiceVolume[chosen] * VoiceSlider(clip.name);
        voice.Play();
        if (distance < 16)
            DuckFor(id, clip);
    }

    AudioSource starHum; // Propeller des platzierten Respawnkanisters

    /// <summary>
    /// Propeller des platzierten Respawnkanisters: zu hören, solange die Figur in seinem Winkradius ist, am Rand
    /// weich eingeblendet.
    /// </summary>
    void HumStar(float dt)
    {
        if (!starHum)
        {
            if (!clips.TryGetValue("starHum", out AudioClip clip))
                return;
            var holder = new GameObject("Star hum");
            holder.transform.SetParent(transform, false);
            starHum = holder.AddComponent<AudioSource>();
            starHum.clip = clip;
            starHum.playOnAwake = false;
            starHum.loop = true;
            starHum.volume = 0;
            starHum.spatialBlend = .8f; // ein Rest bleibt mittig, damit er beim Umdrehen nicht springt
            starHum.dopplerLevel = 0;
            starHum.spread = 60;
            starHum.rolloffMode = AudioRolloffMode.Linear;
            starHum.minDistance = 6;
            starHum.maxDistance = 90; // die Entfernung regelt StarHumLevel
        }
        float goal = StarHumLevel() * cfg.starHum * effects * (state == StatePaused ? .25f : 1);
        starHum.volume = Mathf.MoveTowards(starHum.volume, goal, dt * 1.6f);
        if (starHum.volume > 0)
        {
            starHum.transform.position = starAt;
            starHum.pitch = .82f + .036f * cfg.starPropeller;
            if (!starHum.isPlaying)
                starHum.Play();
        }
        else if (starHum.isPlaying)
            starHum.Stop();
    }

    /// <summary>Anteil der Propellerlautstärke am Ort der Figur: 0 außerhalb des Winkradius, nah am Kanister 1.</summary>
    float StarHumLevel()
    {
        if (!starPlaced || state != StatePlaying && state != StatePaused)
            return 0;
        float away = Dist(x - starAt.x, z - starAt.z) + Abs(y + 1 - starAt.y) * .5f;
        return away >= cfg.starWaveRadius ? 0 : .35f + .65f * Curve(1 - away / cfg.starWaveRadius);
    }

    /// <summary>Regler, der zu einem Klang mit Ort gehört. In der Pause sind sie nur leise zu hören.</summary>
    float VoiceSlider(string id)
    {
        float slider = bodyClips.Contains(id) ? bodySounds : (IsNature(id) ? nature : effects);
        return slider * (state == StatePaused ? .25f : 1);
    }

    /// <summary>Senkt Musik und Wetter kurz ab, wenn ein Klang wichtig ist: Angriff, Warnung, Treffer oder Sprache.</summary>
    void DuckFor(string id, AudioClip clip)
    {
        bool important =
            id == "alert"
            || id == "hit"
            || id == "ouch"
            || id == "gaugeHit"
            || id == "waspRocket"
            || id == "flameFist"
            || id.EndsWith("Atk", System.StringComparison.Ordinal)
            || id.StartsWith("pain", System.StringComparison.Ordinal)
            || id.StartsWith("talk", System.StringComparison.Ordinal)
            || id.StartsWith("old", System.StringComparison.Ordinal)
            || id == "radioTalk";
        if (important)
            duckTime = Max(duckTime, Mathf.Clamp(clip.length * .8f, .35f, 1.6f));
    }

    /// <summary>Blendet die Grundschleifen zwischen Biomen sowie Tag und Nacht über und führt die Regler nach.</summary>
    void MixSoundscape(int k, float dt)
    {
        if (!soundscapeReady)
            PrepareSoundscape();
        duckTime -= dt;
        duck = Mathf.MoveTowards(duck, duckTime > 0 ? .45f : 1, dt * (duckTime > 0 ? 5 : .9f));
        HumStar(dt);
        HumBike(dt); // Story/Fernlicht.BikePhysics.cs
        float night = NightTone();
        // Auf dem Autoplaneten gilt intern das Dschungelbiom (mildes Klima): Stadt und Schrottplatz bleiben ohne Urwald
        bool wild = !characterEditorOpen && !OnMotorPlanet;
        for (int i = 0; i < breeze.Length; i++)
        {
            // Im Figureneditor schweigt die Landschaft, sonst klänge dort der Dschungel mit
            float level =
                k == i && wild ? nature * BedVolume(i) * (state == StatePaused ? .28f : 1) : 0;
            // Gleichbleibende Lautheit während der Überblendung
            float day = level * dayBedGain[i] * Cos(night * 1.5707963f),
                dark = level * nightBedGain[i] * Sin(night * 1.5707963f);
            bedLevel[i] = Mathf.Lerp(bedLevel[i], day, dt * 1.1f);
            bedLevel[i + 5] = Mathf.Lerp(bedLevel[i + 5], dark, dt * 1.1f);
            breeze[i].volume = bedLevel[i] * duck * ThunderDuck(i);
            nightBeds[i].volume = bedLevel[i + 5] * duck * ThunderDuck(i);
        }
        for (int i = 0; i < voices.Length; i++)
            if (voices[i].isPlaying)
                voices[i].volume = voiceVolume[i] * VoiceSlider(voices[i].clip.name);

        // Abstand zwischen beiden Schwellen, damit der Wechsel nur einmal klingt
        bool isNight = daylight < (nightSignalled ? .46f : .34f);
        if (isNight == nightSignalled)
            return;
        nightSignalled = isNight;
        if (state == StatePlaying)
            Sound(isNight ? "nightfall" : "daybreak", .55f);
    }

    /// <summary>Lässt in unregelmäßigen Abständen Tiere rufen und die Umgebung knacken, rieseln oder tropfen.</summary>
    void AmbientCalls(float dt)
    {
        if (OnMotorPlanet)
            return;
        bool night = Random.value < NightTone();
        animalCall -= dt;
        if (animalCall <= 0)
        {
            PlayAmbientCall(night, true);
            animalCall = night ? Random.Range(13f, 26f) : Random.Range(5f, 11f);
        }
        soundTime -= dt;
        if (soundTime <= 0)
        {
            PlayAmbientCall(night, false);
            soundTime = night ? Random.Range(9f, 19f) : Random.Range(4.1f, 9.73f);
            // Im Herbst rieselt und raschelt es zusätzlich, ohne die übrigen Geräusche zu verdrängen
            if (biome == BiomeAutumn)
                soundTime *= .6f;
        }
    }

    /// <summary>Wählt einen passenden Klang für das aktuelle Biom und spielt ihn an einem zufälligen Ort.</summary>
    void PlayAmbientCall(bool night, bool animal)
    {
        AmbientCall? chosen = null;
        int seen = 0;
        foreach (AmbientCall call in ambientCalls)
            if (call.biome == biome && call.night == night && call.animal == animal)
                if (Random.Range(0, ++seen) == 0)
                    chosen = call;
        if (chosen == null)
            return;
        AmbientCall pick = chosen.Value;
        // Nachts kommen die Geräusche eher von hinten
        float angle = night ? ang + 3.14159f + Random.Range(-1.9f, 1.9f) : Random.Range(0f, 6.283f);
        float distance = Random.Range(pick.near, pick.far);
        SoundAt(
            pick.id,
            pick.volume * Random.Range(.75f, 1.1f),
            x + Sin(angle) * distance,
            y + 1 + pick.height,
            z + Cos(angle) * distance
        );
    }
}
