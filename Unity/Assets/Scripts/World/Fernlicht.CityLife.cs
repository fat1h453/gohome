using System.Collections.Generic;
using UnityEngine;

// Leben der Stadt: Lagen mit Straßenmobiliar, Laternenschein, Geräuschkulisse, Motoren, Gangwechsel und Fehlzündungen
// mit Flamme am Auspuff. Dazu die Tonquellen, die einem Fahrzeug folgen; Radio und Luftverkehr nutzen sie mit.
// Modelle: Blender/build_city_life.py, Klänge: Tools/generate_sounds.py (CITY_SOUNDS). Reine Kulisse ohne Rand-Aufrufe.
// Bremsen: World/Fernlicht.HardBraking.cs, Radio: Audio/Fernlicht.CityRadio.cs, Luft: World/Fernlicht.CityAir.cs.
// Regler: Debug-Seiten "City Look" und "City Sounds".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float cityLayers = 3; // Lagen Straßenmobiliar, 0 bis 3
        public float lampGlow = .8f;
        public float lampSize = 1.5f; // m
        public float lampRed = 1;
        public float lampGreen = .8f;
        public float lampBlue = .5f;
        public float cityCrowd = .35f; // Stimmengewirr, Brunnen und ferner Verkehr

        public float cityNoiseEvery = 5; // s
        public float cityReach = 40; // m
        public float cityVoiceMost = 5; // gleichzeitig hörbare Fahrzeuggeräusche
        public float motorVolume = .16f;
        public float motorPitch = 1;
        public float revVolume = .5f;
        public float revPitch = 1;
        public float carPassVolume = .5f;
        public float carPassPitch = 1;
        public float carPassNear = 9; // m
        public float shiftVolume = .45f;
        public float shiftPitch = 1;
        public float bangVolume = .6f;
        public float bangPitch = 1;
        public float bangShare = .3f; // Anteil der Fehlzündungen an den Geräuschen
        public float flameLong = 1; // m
        public float flameTime = .45f; // s
        public float puffSize = 1;
    }

    IEnumerable<Tool> CityLifeTools()
    {
        const string look = "City Look",
            page = "City Sounds";
        yield return Cfg(look,nameof(Tuning.dogPatrols),"K9 patrol vehicles","",0,2,whole:true);
        yield return Cfg(look,nameof(Tuning.dogVoice),"K9 bark and sniff volume","",0,1.5f);
        yield return Cfg(look,nameof(Tuning.dogRange),"K9 alert range","m",3,24);
        yield return Cfg(look,nameof(Tuning.pressX),"Press east","m",50,54);
        yield return Cfg(look,nameof(Tuning.pressZ),"Press north","m",94.5f,96);
        yield return Cfg(look,nameof(Tuning.pressScale),"Press scale","x",.35f,.47f);
        yield return Cfg(look,nameof(Tuning.pressPeriod),"Scrap press cycle","s",8,45);
        yield return Cfg(look,nameof(Tuning.streetAppeal),"Roadside appeals and recovery","",0,1,whole:true);
        yield return Cfg(look,nameof(Tuning.appealEvery),"Pause after delivery","s",1,120);
        yield return Cfg(look,nameof(Tuning.patrolMin),"Patrol delay minimum","s",0,180);
        yield return Cfg(look,nameof(Tuning.patrolMax),"Patrol delay maximum","s",0,180);
        yield return Cfg(look, nameof(Tuning.cityLayers), "Street detail layers", "", 0, 3, whole: true);
        yield return Cfg(look, nameof(Tuning.lampGlow), "Street lamps: brightness", "x", 0, 2);
        yield return Cfg(look, nameof(Tuning.lampSize), "Street lamps: glow size", "m", .2f, 5);
        yield return Cfg(look, nameof(Tuning.lampRed), "Street lamps: red", "", 0, 1);
        yield return Cfg(look, nameof(Tuning.lampGreen), "Street lamps: green", "", 0, 1);
        yield return Cfg(look, nameof(Tuning.lampBlue), "Street lamps: blue", "", 0, 1);
        yield return Cfg(look, nameof(Tuning.cityCrowd), "City ambience volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.cityNoiseEvery), "Car noises every", "s", 1, 40);
        yield return Cfg(page, nameof(Tuning.cityReach), "Heard within", "m", 5, 120);
        yield return Cfg(page, nameof(Tuning.cityVoiceMost), "Car noises at once", "", 1, 8, whole: true);
        yield return Cfg(page, nameof(Tuning.motorVolume), "Engine: volume", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.motorPitch), "Engine: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.revVolume), "Revving: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.revPitch), "Revving: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.carPassVolume), "Passing by: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.carPassPitch), "Passing by: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.carPassNear), "Passing by: distance", "m", 3, 25);
        yield return Cfg(page, nameof(Tuning.shiftVolume), "Gear change: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.shiftPitch), "Gear change: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.bangVolume), "Backfire: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.bangPitch), "Backfire: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.bangShare), "Backfire: share of the noises", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.flameLong), "Backfire: flame length", "m", 0, 3);
        yield return Cfg(page, nameof(Tuning.flameTime), "Backfire: flame lasts", "s", .05f, 2);
        yield return Cfg(page, nameof(Tuning.puffSize), "Backfire: smoke size", "x", 0, 3);
    }

    // ---------------------------------------------------------------- Fahrzeuge der Straße

    const int StreetCars = 6 + MaxErrands; // sechs der Parade, dann die mit eigenen Zielen

    /// <summary>Ein Fahrzeug der Straße: Ort relativ zu CarFloor, Richtung, Tempo und Modell.</summary>
    bool StreetCar(int i, out Vector3 at, out float turn, out float pace, out string model)
    {
        if (i < 6)
        {
            var (spot, facing) = Parade(paradeAt[i]);
            (at, turn, pace, model) = (RoadSpot(spot.x, spot.y), facing, paradePace[i], ParadeCars[i]);
            return i < ParadeCount;
        }
        if (i - 6 >= ErrandCount)
        {
            (at, turn, pace, model) = (Vector3.zero, 0, 0, null);
            return false;
        }
        Errand e = errands[i - 6];
        (at, turn, pace, model) = (RoadSpot(e.at.x, e.at.z, e.at.y), e.turn, e.pace, e.model);
        return true;
    }

    /// <summary>Entfernung eines Fahrzeugs vom Motorrad, unendlich falls es gerade nicht fährt.</summary>
    float StreetGap(int car) => StreetCar(car, out Vector3 at, out _, out _, out _) ? Vector3.Distance(at, bikeAt) : float.PositiveInfinity;

    /// <summary>Nächstes Fahrzeug außer skip, -1 = keins in Hörweite.</summary>
    int NearestCar(int skip = -1)
    {
        int best = -1;
        float near = cfg.cityReach;
        for (int i = 0; i < StreetCars; i++)
        {
            float gap = i == skip ? float.PositiveInfinity : StreetGap(i);
            if (gap < near)
                (best, near) = (i, gap);
        }
        return best;
    }

    // ---------------------------------------------------------------- Ablauf

    float cityNoiseWait,
        passWait;
    int cityDraws; // Zähler der Zufallswahl, ohne die Zufallsfolge des Spiels
    readonly float[] passGap = new float[StreetCars], // Abstand im vorigen Schritt
        bangClock = new float[StreetCars]; // clock der letzten Fehlzündung + 1, 0 = nie

    void ResetCityLife()
    {
        cityNoiseWait = 2;
        passWait = 0;
        System.Array.Clear(bangClock, 0, bangClock.Length);
        for (int i = 0; i < paradePace.Length; i++)
            (paradePace[i], shuttleWait[i], shuttleLast[i]) = (cfg.cityParadePace, 0, -1);
        CalmBrakes();
    }

    void TickCityLife(float dt)
    {
        passWait -= dt;
        for (int i = 0; i < StreetCars; i++)
        {
            float gap = StreetGap(i),
                before = passGap[i];
            passGap[i] = gap;
            // Er kommt gerade nah heran und fährt schnell genug an einem vorbei
            if (passWait > 0 || gap >= cfg.carPassNear || before < cfg.carPassNear || float.IsInfinity(before) || (before - gap) / dt < 2)
                continue;
            passWait = 5;
            CitySound("cityPass", cfg.carPassVolume, cfg.carPassPitch, i);
        }
        cityNoiseWait -= dt;
        if (cityNoiseWait <= 0)
        {
            cityNoiseWait = Max(.5f, cfg.cityNoiseEvery) * (.6f + .8f * Scatter(++cityDraws * 3));
            CarNoise();
        }
        TickFlair(dt);
        TickRadio();
        TickCityAir(dt);
        TickRecovery(dt);
        TickJuniors(dt);
        TickFeast(dt);
        TickDogs(dt);
    }

    /// <summary>Irgendein Fahrzeug in Hörweite dreht hoch, schaltet oder knallt aus dem Auspuff.</summary>
    void CarNoise()
    {
        int from = Mathf.Max(0, Whole(Scatter(cityDraws * 7 + 1) * StreetCars)); // Scatter liegt durch Rundung auch knapp unter 0
        for (int n = 0; n < StreetCars; n++)
        {
            int car = (from + n) % StreetCars;
            if (StreetGap(car) > cfg.cityReach)
                continue;
            StreetCar(car, out _, out _, out float pace, out _);
            float pick = Scatter(cityDraws * 5 + 2);
            if (pick < cfg.bangShare)
                CarBang(car);
            else if (pace > 5 || pace > 1 && pick > .5f + .5f * cfg.bangShare)
                CitySound("cityShift", cfg.shiftVolume, cfg.shiftPitch, car);
            else
                CitySound("cityRev", cfg.revVolume, cfg.revPitch, car);
            return;
        }
    }

    void CarBang(int car)
    {
        if (car < 0)
            return;
        bangClock[car] = clock + 1;
        CitySound("cityBang", cfg.bangVolume, cfg.bangPitch, car);
    }

    // ---------------------------------------------------------------- Klang

    /// <summary>Ein einmaliges Geräusch, das seinem Fahrzeug folgt.</summary>
    class CityVoice
    {
        public AudioSource source;
        public float volume;
        public int car;
    }

    readonly List<CityVoice> cityVoices = new List<CityVoice>();

    const int HumMotorA = 0, HumMotorB = 1, HumPolice = 2, HumNews = 3, HumZep = 4, HumStatic = 5, HumSpeaker = 6, HumCrowd = 7, HumArena = 8, HumChant = 9, HumDrone = 10, HumHaul = 11, HumRivals = 12, HumCount = HumRivals + MostRivals;

    readonly AudioSource[] cityHums = new AudioSource[HumCount];
    readonly int[] motorCar = { -1, -1 };
    float cityHear; // 0 = außerhalb der Stadt oder Pause, 1 = alles zu hören

    AudioSource CitySource(string title, bool placed)
    {
        var holder = new GameObject(title);
        holder.transform.SetParent(transform, false);
        AudioSource source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = 0;
        source.spatialBlend = placed ? 1 : 0;
        source.dopplerLevel = 0;
        source.spread = 40;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 4;
        return source;
    }

    /// <summary>Geräusch an einem Fahrzeug der Straße. Sind alle Stimmen belegt, entfällt es.</summary>
    void CitySound(string id, float volume, float pitch, int car)
    {
        if (volume <= 0 || !InRichTown || StreetGap(car) > cfg.cityReach || !clips.TryGetValue(id, out AudioClip clip))
            return;
        int most = Mathf.Clamp(Whole(cfg.cityVoiceMost), 1, 8);
        CityVoice free = null;
        for (int i = 0; i < Mathf.Min(most, cityVoices.Count) && free == null; i++)
            if (!cityVoices[i].source.isPlaying)
                free = cityVoices[i];
        if (free == null)
        {
            if (cityVoices.Count >= most)
                return;
            cityVoices.Add(free = new CityVoice { source = CitySource("City voice " + cityVoices.Count, true) });
        }
        (free.car, free.volume) = (car, volume);
        free.source.clip = clip;
        free.source.pitch = pitch * (.95f + .1f * Scatter(++cityDraws));
        PlaceVoice(free);
        free.source.Play();
    }

    void PlaceVoice(CityVoice voice)
    {
        if (StreetCar(voice.car, out Vector3 at, out _, out _, out _))
            voice.source.transform.position = CarFloor + at + Vector3.up;
        voice.source.maxDistance = Max(6, cfg.cityReach);
        voice.source.volume = Sat(voice.volume * effects * cityHear);
    }

    /// <summary>Dauerton mit weichem Ein- und Ausblenden. Er startet und endet nur bei Lautstärke 0, deshalb ohne Knacken.</summary>
    void CityHum(int slot, string id, Vector3 at, float goal, float pitch, float reach, float dt, float pace = 1.2f)
    {
        AudioSource hum = cityHums[slot];
        goal = Sat(goal * (slot == HumHaul ? 1 : cityHear));
        if (!hum)
        {
            if (goal <= 0)
                return;
            hum = cityHums[slot] = CitySource("City hum " + slot, slot != HumCrowd && slot != HumArena);
            hum.loop = slot != HumSpeaker;
        }
        if (hum.clip == null || hum.clip.name != id)
        {
            // Erst ausblenden, dann den Klang wechseln
            if (hum.isPlaying && hum.volume > 0)
                goal = 0;
            else if (clips.TryGetValue(id, out AudioClip clip))
                hum.clip = clip;
        }
        hum.volume = Mathf.MoveTowards(hum.volume, goal, dt * pace);
        hum.transform.position = at;
        hum.pitch = Mathf.Clamp(pitch, .2f, 3);
        hum.maxDistance = Max(6, reach);
        if (hum.volume > 0 && !hum.isPlaying && hum.loop)
            hum.Play();
        else if (hum.volume <= 0 && hum.isPlaying)
            hum.Stop();
    }

    /// <summary>Einmal je Bild: Lautstärken und Orte aller Stadtklänge. Außerhalb der Stadt und in der Pause still.</summary>
    void MixCityLife(float dt)
    {
        cityHear = Mathf.MoveTowards(cityHear, (InRichTown || InYard && ShowAlive) && state == StatePlaying ? 1 : 0, dt * 3);
        bool hauling = state == StatePlaying && Tossed && departure >= HaulStart && HaulClock < HaulDuration + 4.75f;
        CityHum(HumHaul, "cityRotor", HeroPoint + Vector3.up * 6, hauling ? cfg.haulRotor * effects : 0, .86f, 45, dt, 2);
        if (cityHear <= 0 && !InRichTown && !cityHums[HumCrowd])
            return;
        foreach (CityVoice voice in cityVoices)
        {
            if (!voice.source.isPlaying)
                continue;
            PlaceVoice(voice);
            if (cityHear <= 0)
                voice.source.Stop();
        }
        // Zwei Motoren: die beiden nächsten Fahrzeuge. Ein Wechsel blendet erst aus
        int first = InRichTown ? NearestCar() : -1,
            second = first < 0 ? -1 : NearestCar(first);
        for (int slot = 0; slot < 2; slot++)
        {
            int other = motorCar[1 - slot],
                kept = motorCar[slot];
            bool keeps = kept >= 0 && (kept == first || kept == second);
            if (!keeps && (!cityHums[slot] || cityHums[slot].volume <= 0))
                kept = motorCar[slot] = first != other ? first : second;
            bool there = kept >= 0 && StreetCar(kept, out _, out _, out _, out _);
            Vector3 at = Vector3.zero;
            float pace = 0;
            if (there)
                StreetCar(kept, out at, out _, out pace, out _);
            CityHum(slot, "cityEngine", CarFloor + at + Vector3.up * .5f, there && (kept == first || kept == second) ? cfg.motorVolume * effects : 0,
                cfg.motorPitch * (.7f + .075f * pace), cfg.cityReach * .6f, dt);
        }
        CityHum(HumCrowd, "cityAmbience", CarFloor + bikeAt, cfg.cityCrowd * nature, 1, 50, dt, .5f);
        MixShow(dt);
        MixRadio(dt);
        MixCityAir(dt);
    }

    AudioSource cityTester;

    /// <summary>Testknopf: spielt den Klang ohne Ort sofort ab, auch in der Pause des Debug-Menüs.</summary>
    void TestCitySound(string id, float volume, float pitch)
    {
        if (!clips.TryGetValue(id, out AudioClip clip))
            return;
        if (!cityTester)
            cityTester = CitySource("City test", false);
        cityTester.Stop();
        cityTester.clip = clip;
        cityTester.volume = Sat(volume * effects);
        cityTester.pitch = Mathf.Clamp(pitch, .2f, 3);
        cityTester.Play();
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Lichtfleck flach auf dem Boden. Ein Schein zur Kamera hin würde dort hart abgeschnitten.</summary>
    void DrawFloorGlow(Vector3 at, float size, float power, Color tint) =>
        DrawHolo(HoloGlow, holoQuad, Matrix4x4.TRS(at, Quaternion.Euler(90, 0, 0), Vector3.one * size), power, tint);

    /// <summary>Flamme und Rauchstoß an beiden Rohren. Ohne Blitzlichter bleibt nur der Rauch.</summary>
    void DrawExhaust(int car, Matrix4x4 body, string model)
    {
        if (bangClock[car] <= 0)
            return;
        ExhaustAt(body, model, clock + 1 - bangClock[car]);
    }

    void ExhaustAt(Matrix4x4 body, string model, float age)
    {
        if (age < 0 || age > 1.4f)
            return;
        // Die Damen haben nur ein Rohr, links
        string shape = ShapeOf(model);
        bool single = Lady(model);
        Vector3 pipe = shape == "ladyBelle" ? new Vector3(.42f, .3f, -2.15f) : shape == "ladyMini" ? new Vector3(.36f, .29f, -1.74f) : new Vector3(.34f, .33f, shape == "luxLimo" ? -3.52f : -2.2f),
            ahead = body.MultiplyVector(Vector3.forward);
        ahead.y = 0;
        // Waagerecht statt mit dem Wagen geneigt: Die gehobene Front drückt das Heck sonst samt Flamme in den Boden
        Quaternion level = Quaternion.LookRotation(ahead.normalized + Vector3.down * .08f);
        float burn = Sat(1 - age / Max(.05f, cfg.flameTime)),
            // Drei Stöße im Takt des Knallens
            beat = age < .13f ? 1 : age < .21f ? .55f : age < .36f ? .8f : .5f;
        for (int s = -1; s <= (single ? -1 : 1); s += 2)
        {
            Vector3 mouth = body.MultiplyPoint3x4(new Vector3(pipe.x * s, pipe.y, pipe.z));
            mouth.y = Max(mouth.y, body.m13 + .19f * cfg.vehicleScale);
            Matrix4x4 end = Matrix4x4.TRS(mouth, level, Vector3.one * cfg.vehicleScale);
            if (flashes && burn > 0 && cfg.flameLong > 0)
            {
                float wide = .7f + .5f * burn,
                    reach = cfg.flameLong * beat * (.45f + .55f * burn) * (.85f + .15f * Sin(clock * 90 + s));
                Piece((Whole(clock * 26) & 1) == 0 ? "exhaustFlameA" : "exhaustFlameB", end * Matrix4x4.Scale(new Vector3(wide, wide, reach)));
                Vector3 fire = end.MultiplyPoint3x4(Vector3.back * .3f);
                DrawGlow(fire, .6f, .75f * burn * beat, new Color(1, .6f, .25f));
                DrawFloorGlow(new Vector3(fire.x, body.m13 + .04f, fire.z), 2.4f, .5f * burn * beat, new Color(1, .6f, .25f));
            }
            for (int k = 0; k < 2; k++)
            {
                float t = (age - .1f * k) / 1.2f;
                if (t <= 0 || t >= 1 || cfg.puffSize <= 0)
                    continue;
                float size = cfg.puffSize * (.35f + 1.1f * t) * Sat((1 - t) * 2.5f);
                Piece("exhaustPuff", end * Matrix4x4.TRS(new Vector3(.1f * s * t, .55f * t, -.25f - 1.1f * t - .2f * k), Quaternion.Euler(0, 70 * k + 40 * t, 50 * t), Vector3.one * size));
            }
        }
    }

    // Die Bilderrahmen der vier Fotostände, Lage wie photo_spot in cityDetail2L und 2R (Blender/build_city_life.py)
    static readonly Vector2[] PhotoSpots = { new Vector2(-45.6f, 56.5f), new Vector2(-45.6f, 146.5f), new Vector2(45.6f, 66.5f), new Vector2(45.6f, 161.5f) };
    static readonly string[] PhotoShots = { "photoShotA", "photoShotB", "photoShotC" };
    int pictureCoat = -1;
    float pictureFill = -1;

    /// <summary>Zeichnet ein Bild (Foto, Werbung) mit der eingestellten Helligkeit.</summary>
    void PicturePiece(string id, Matrix4x4 pose)
    {
        if (pictureCoat < 0)
            pictureCoat = LitMaterial(.3f);
        if (pictureFill != cfg.cityPictureLight)
            materials[pictureCoat].SetFloat("_Fill", pictureFill = cfg.cityPictureLight);
        creatureRendering = true;
        creatureMaterial = pictureCoat;
        Piece(id, pose);
        EndBright();
    }

    /// <summary>Die Fotos der Kamera-Bots wechseln reihum.</summary>
    void DrawPhotos(Vector3 floor)
    {
        for (int i = 0; i < PhotoSpots.Length; i++)
        {
            Vector2 spot = PhotoSpots[i];
            Vector3 at = floor + CitySpot(spot.x + Mathf.Sign(spot.x) * RowShift, spot.y, .262f);
            if (InView(at.x, at.z, 3))
                PicturePiece(
                    PhotoShots[(Whole(clock / Max(.5f, cfg.photoTime)) + i) % 3],
                    Matrix4x4.TRS(at, Quaternion.Euler(0, spot.x < 0 ? 90 : -90, 0), Vector3.one * CityScale)
                );
        }
    }

    static readonly string[] DetailLeft = { "cityDetail0L", "cityDetail1L", "cityDetail2L" },
        DetailRight = { "cityDetail0R", "cityDetail1R", "cityDetail2R" };

    /// <summary>Lagen mit Straßenmobiliar und der Schein der Laternen, nur aus der Nähe.</summary>
    void DrawCityLook(Vector3 floor)
    {
        int layers = Mathf.Clamp(Whole(cfg.cityLayers), 0, liteGraphics ? 1 : 3);
        for (int i = 0; i < layers; i++)
        {
            CityPiece(DetailLeft[i], floor, -RowShift, 0, 0, 0);
            CityPiece(DetailRight[i], floor, RowShift, 0, 0, 0);
        }
        if (layers > 2)
            DrawPhotos(floor);
        if (cfg.lampGlow <= 0)
            return;
        var tint = new Color(cfg.lampRed, cfg.lampGreen, cfg.lampBlue);
        float row = 44.9f + RowShift;
        for (int k = 0; k < 24; k++)
            for (int s = -1; s <= 1 && Abs(9 + 10 * k - HubC) > 8; s += 2) // in der Lücke am Hub stehen keine
            {
                Vector3 lamp = floor + CitySpot(row * s, 9 + 10 * k, 4.9f);
                float away = Dist(lamp.x - cx, lamp.z - cz);
                if (away > SightRange(Sight.Light) || !InView(lamp.x, lamp.z, 2))
                    continue;
                float power = cfg.lampGlow; // DrawGlow blendet an der Sichtgrenze aus
                DrawGlow(lamp, cfg.lampSize, power, tint);
                float close = Sat((45 - away) * .1f); // die Seitenlampen kommen weich dazu
                if (close > 0)
                    for (int e = -1; e <= 1; e += 2)
                        DrawGlow(floor + CitySpot(row * s, 9 + 10 * k + .74f * e, 4.25f), .6f * cfg.lampSize, .8f * power * close, tint);
            }
    }

    // ---------------------------------------------------------------- Schaltflächen im Debug-Menü

    void DrawCityHead(string page)
    {
        switch (page)
        {
            case "City Sounds":
                ToolNote("Heard only in the city. Without flash effects the backfire shows smoke but no flame.");
                DrawGrid(
                    ("Test engine", false, () => TestCitySound("cityEngine", cfg.motorVolume, cfg.motorPitch)),
                    ("Test revving", false, () => TestCitySound("cityRev", cfg.revVolume, cfg.revPitch)),
                    ("Test passing by", false, () => TestCitySound("cityPass", cfg.carPassVolume, cfg.carPassPitch)),
                    ("Test gear change", false, () => TestCitySound("cityShift", cfg.shiftVolume, cfg.shiftPitch)),
                    ("Test backfire", false, () =>
                    {
                        TestCitySound("cityBang", cfg.bangVolume, cfg.bangPitch);
                        if (InRichTown)
                            CarBang(NearestCar());
                    })
                );
                break;
            case "Palace":
                DrawGrid(("Replay ceremony", false, () => ReplayCeremony()));
                break;
            case "City Look":
                DrawGrid(("Test ambience", false, () => TestCitySound("cityAmbience", cfg.cityCrowd, 1)));
                break;
            case "Hard Braking":
                ToolNote("Appears only while braking harder than the threshold. On the pad: left trigger, almost fully pressed.");
                DrawGrid(
                    ("Test squeal", false, () => TestCitySound("citySqueal", cfg.squealVolume, cfg.squealPitch)),
                    ("Car shows off now", false, () => CarFlair())
                );
                break;
            case "City Radio":
                ToolNote("The lines are on the page Texts, group Feedback: City radio.");
                DrawGrid(
                    ("Change station", false, TurnRadio),
                    ("Test tuning", false, () => TestCitySound("tunerTurn", cfg.radioVolume, 1)),
                    ("Test static", false, () => TestCitySound("tunerNoise", cfg.radioStatic, 1)),
                    ("Test signal", false, () => TestCitySound("tunerBeep", cfg.radioVolume, 1)),
                    ("Test news", false, () => TestCitySound("tunerVoice0", cfg.radioVolume, 1)),
                    ("Test advert", false, () => TestCitySound("tunerVoice1", cfg.radioVolume, 1)),
                    ("Test traffic", false, () => TestCitySound("tunerVoice2", cfg.radioVolume, 1))
                );
                break;
            case "City Air":
                ToolNote("Called aircraft fly over the motorcycle within a few seconds, even if their number is 0.");
                DrawGrid(
                    ("Call police", false, () => CallAir(AirPolice)),
                    ("Call news", false, () => CallAir(AirNews)),
                    ("Call zeppelin", false, () => CallAir(AirZep)),
                    ("Test rotor", false, () => TestCitySound("cityRotor", cfg.airNoise, 1)),
                    ("Test zeppelin", false, () => TestCitySound("cityZep", cfg.airNoise, 1))
                );
                break;
        }
    }
}
