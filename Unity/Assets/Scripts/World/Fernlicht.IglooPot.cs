using UnityEngine;

// Hunger des Inuit und der schwebende Kochtopf neben dem Iglu: Magenknurren, zwei Feuersteine, die aneinander
// entlangschnetzen, Abrieb und Funken, daraus das Kochfeuer. Bringt man den Fisch, öffnet sich die Luke, er fliegt
// hinein und brutzelt. Modelle: Blender/build_errands.py. Regler: Debug-Seiten "Inuit" und "Cook Pot".
public sealed partial class Fernlicht
{
    // Drehpunkte: Topf unten Mitte, Feuerstein Mitte, Display unten Mitte.
    // Das Fischsymbol (mit Fragezeichen) hat denselben Drehpunkt wie das Display, die Vorderseite zeigt nach +z.
    const string PotDisplayModel = "potDisplay";
    const string PotFishModel = "potFish";

    const string StomachClip = "stomach";
    const string FlintClip = "flintScrape";

    float flintPhase = 0; // Lauf eines Strichs, 0 bis 1
    int flintStrokes; // Striche seit dem letzten Verlöschen
    float potFire; // 0 = kalt, 1 = volles Kochfeuer
    float cookClock = -1; // Sekunden seit der Fischübergabe, -1 = nichts im Topf
    Vector3 cookFrom; // von hier fliegt der Fisch
    float growlTimer = 4; // Zeit bis zum nächsten Magenknurren (s)

    /// <summary>Der Inuit hat noch keinen Fisch bekommen.</summary>
    bool InuitHungry => stage < StageRescue;

    Vector3 PotSpot
    {
        get
        {
            float a = nx + cfg.potX,
                c = nz + cfg.potZ;
            // Mit "Reduce camera motion" schwebt er fast ruhig
            float bob = cfg.potBob * (mild ? .2f : 1) * Sin(clock * 1.6f);
            return new Vector3(a, H(a, c) + cfg.potHover + bob, c);
        }
    }

    /// <summary>Takt der Feuersteine, Kochen und Magenknurren, ein Simulationsschritt.</summary>
    void TickIglooPot(float dt)
    {
        if (InRealm)
            return;
        TickStomach(dt);
        if (cfg.potOn < .5f)
            return;
        float a = nx + cfg.potX,
            c = nz + cfg.potZ,
            far = D(a, c);
        TickCooking(dt, far);
        // Wer fort ist, findet beim nächsten Mal wieder kalte Steine und sieht das Feuer entstehen
        if (far > 40)
        {
            flintStrokes = 0;
            potFire = 0;
            return;
        }
        bool lit = flintStrokes >= Whole(cfg.flintToFire);
        potFire = Mathf.MoveTowards(potFire, lit ? 1 : 0, dt / Max(.1f, cfg.fireGrow));
        float before = flintPhase;
        flintPhase += dt / Max(.2f, cfg.flintBeat);
        // Jede Richtung ist ein Strich: Schleifen beginnt, Abrieb und Funken in der Mitte
        if (far < cfg.flintHear && (flintPhase >= 1 || before < .5f && flintPhase >= .5f))
        {
            Vector3 p = PotSpot;
            SoundAt(FlintClip, cfg.flintVolume, p.x, p.y - cfg.flintDrop, p.z);
        }
        if (before < .25f && flintPhase >= .25f || before < .75f && flintPhase >= .75f)
        {
            flintStrokes++;
            Vector3 p = FlintSpot;
            int sparks = Whole(cfg.flintSparks);
            if (!flashes)
                sparks /= 3;
            Burst(p.x, p.y, p.z, "ember", sparks, .03f);
        }
        flintPhase = Mathf.Repeat(flintPhase, 1);
    }

    // Brennt das Feuer, rücken die Steine zur Seite, damit man sie weiter sieht
    Vector3 FlintSpot => PotSpot + Quaternion.Euler(0, cfg.potTurn, 0) * new Vector3(.24f * potFire, cfg.potSize * (.1f - cfg.flintDrop) - .02f * potFire, 0);

    float CookFlies => cfg.potLidTime;
    float CookLands => CookFlies + cfg.fishTime;

    /// <summary>Luke auf, Flug, Brutzeln, Luke zu.</summary>
    void TickCooking(float dt, float far)
    {
        if (cookClock < 0)
            return;
        float before = cookClock;
        cookClock += dt;
        Vector3 mouth = PotSpot + Vector3.up * .65f * cfg.potSize;
        if (before <= 0)
            SoundAt("iglooDoor", .4f, mouth.x, mouth.y, mouth.z);
        if (cookClock >= CookLands && cookClock < CookLands + cfg.sizzleTime)
        {
            if (before < CookLands || Whole((cookClock - CookLands) / .9f) != Whole((before - CookLands) / .9f))
                SoundAt("potSizzle", cfg.sizzleVolume, mouth.x, mouth.y, mouth.z);
            if (Whole(cookClock * 6) != Whole(before * 6))
                Burst(mouth.x, mouth.y, mouth.z, "flake", 1, .05f);
        }
        if (cookClock > CookLands + cfg.sizzleTime + cfg.potLidTime)
            cookClock = -1;
    }

    /// <summary>Öffnung der Luke, 0 bis 1.</summary>
    float LidOpen =>
        cookClock < 0 ? 0
        : Smooth01(Sat(cookClock / Max(.05f, cfg.potLidTime))) * (1 - Smooth01(Sat((cookClock - CookLands - cfg.sizzleTime) / Max(.05f, cfg.potLidTime))));

    void CookFish()
    {
        cookClock = 0;
        cookFrom = HeroPoint + Vector3.up * 1.2f;
        flintStrokes = Mathf.Max(flintStrokes, Whole(cfg.flintToFire));
    }

    void TickStomach(float dt)
    {
        if (cfg.inuitHunger <= 0 || !InuitHungry || !InuitHome || dialog != 0)
        {
            growlTimer = Max(growlTimer, 2);
            return;
        }
        growlTimer -= dt;
        if (growlTimer > 0)
            return;
        // Je hungriger, desto öfter
        growlTimer = cfg.growlEvery * Lerp(1.6f, .5f, Sat(cfg.inuitHunger));
        growlAt = clock; // er fasst sich an den Bauch, auch wenn der Ton abgestellt ist
        if (cfg.growlVolume <= 0)
            return;
        Vector3 host = HostAt();
        SoundAt(StomachClip, cfg.growlVolume, host.x, host.y + 1, host.z);
    }

    float growlAt = -99; // Uhr beim letzten Magenknurren

    /// <summary>Bauchschmerzen beim Knurren, 0 bis 1: Er greift schnell hin, reibt und lässt langsam los.</summary>
    float BellyAche()
    {
        if (cfg.inuitHunger <= 0 || !InuitHungry || !InuitHome || inPodNpc || dialog != 0)
            return 0;
        float t = clock - growlAt,
            hold = Max(.5f, cfg.acheTime);
        return t < 0 || t > hold ? 0 : Smooth01(Sat(t / .35f)) * Smooth01(Sat((hold - t) / .6f));
    }

    /// <summary>Hungriges Gesicht, solange er auf den Fisch wartet.</summary>
    bool HungryFace => cfg.hungryFace > .5f && cfg.inuitHunger > 0 && InuitHungry && !inPodNpc && meshes.ContainsKey("head2Hungry");

    /// <summary>Kochtopf mit Luke, Display, Feuersteine, Pfanne und Feuer.</summary>
    void DrawIglooPot()
    {
        if (cfg.potOn < .5f)
            return;
        Vector3 at = PotSpot;
        float size = cfg.potSize;
        Quaternion turn = Quaternion.Euler(0, cfg.potTurn, 0);
        Vector3 Local(float a, float b, float c) => at + turn * (new Vector3(a, b, c) * size);
        ExtraPiece("erPot", at, turn, Vector3.one * size);
        float open = LidOpen;
        ExtraPiece("erPotHatch", Local(.305f, .685f, .129f), turn * Quaternion.Euler(20.05f, 0, 0) * Quaternion.Euler(0, 0, -110 * open), Vector3.one * size);
        float top = at.y + cfg.potDisplayHigh * size,
            turned = cfg.potTurn * Mathf.Deg2Rad;
        Obj(PotDisplayModel, at.x, top, at.z, turned, size);
        if (InuitHungry)
            Obj(PotFishModel, at.x, top, at.z, turned, size);

        // Der Fisch fliegt im Bogen durch die Luke und bleibt brutzelnd in der Suppe
        if (cookClock >= CookFlies && cookClock < CookLands + cfg.sizzleTime)
        {
            float k = Sat((cookClock - CookFlies) / Max(.05f, cfg.fishTime));
            Vector3 mouth = Local(.075f, .72f, .13f),
                spot = Vector3.Lerp(cookFrom, mouth, k) + Vector3.up * (cfg.fishHigh * Sin(k * 3.141593f));
            float fish = .4f * size;
            if (k >= 1) // sinkt in die Suppe und zappelt im Fett
            {
                float since = cookClock - CookLands;
                spot = Vector3.Lerp(mouth, Local(.075f, .5f, .13f), Sat(since * 3)) + Vector3.up * (.015f * Sin(since * 34));
            }
            ExtraPiece("fish", spot, turn * Quaternion.Euler(k < 1 ? k * 380 : 6 * Sin(cookClock * 31), 0, 0), Vector3.one * fish);
        }

        Vector3 pan = at - Vector3.up * (.62f * size);
        ExtraPiece("erFirePan", pan, turn, Vector3.one * size);
        // Die Reibeflächen liegen aufeinander, die Steine schieben sich nur längs gegeneinander
        Vector3 stones = FlintSpot;
        float slide = cfg.flintGap * Sin(flintPhase * 6.283185f) * size;
        ExtraPiece("erFlintA", stones + turn * new Vector3(0, 0, slide), turn, Vector3.one * size);
        ExtraPiece("erFlintB", stones - turn * new Vector3(0, 0, slide), turn, Vector3.one * size);
        ExtraPiece("erFlintDust", stones - Vector3.up * (.07f * size) * (1 + Mathf.Repeat(flintPhase * 2, 1)), Quaternion.Euler(0, clock * 200, 0), Vector3.one * (size * (1 - Mathf.Repeat(flintPhase * 2, 1))));

        float flame = potFire * cfg.potFlame;
        if (flame <= 0)
            return;
        Vector3 tinder = pan + Vector3.up * (.095f * size);
        float flicker = 1 + (flashes ? .12f * Sin(clock * 17) + .08f * Sin(clock * 29) : 0);
        string model = potFire < .34f ? "erFireGlow" : potFire < .8f ? "erFireSmall" : "erFireCook";
        ExtraPiece(model, tinder, Quaternion.Euler(0, flashes ? clock * 90 : 0, 0), new Vector3(1, flicker, 1) * (size * Lerp(.8f, 1, potFire) * cfg.potFlame / .45f));
        DrawGlow(tinder + Vector3.up * .15f, 1.1f * potFire * size, .55f * potFire * flicker, new Color(1, .55f, .18f));
    }

    /// <summary>Erzeugt Magenknurren und Steinschlag im Speicher, es gibt dafür keine Klangdateien.</summary>
    void MakeCampSounds()
    {
        const int rate = 22050;
        var noise = new System.Random(4711); // eigener Zufall, die Welt bleibt unberührt

        var growl = new float[(int)(rate * 1.5f)];
        float phase = 0,
            soft = 0;
        for (int i = 0; i < growl.Length; i++)
        {
            float t = i / (float)rate,
                q = i / (float)growl.Length;
            // Zwei Wellen mit sinkender Tonhöhe, darin glucksende Stöße
            phase += (95 - 40 * q + 18 * Sin(t * 11)) / rate * 6.2831853f;
            soft += (((float)noise.NextDouble() * 2 - 1) - soft) * .045f;
            float swell = Mathf.Pow(Abs(Sin(q * 6.2831853f)), .7f),
                bubble = .55f + .45f * Sin(t * 58 + 3 * Sin(t * 9));
            growl[i] = (.55f * Sin(phase) + .2f * Sin(phase * 2.03f) + 1.4f * soft) * swell * bubble * .8f;
        }
        AddClip(StomachClip, growl, rate);

        // Schleifen von Stein an Stein: körniges Rauschen, das an- und abschwillt, ohne Anschlag
        var scrape = new float[(int)(rate * .38f)];
        for (int i = 0; i < scrape.Length; i++)
        {
            float q = i / (float)scrape.Length,
                white = (float)noise.NextDouble() * 2 - 1;
            soft += (white - soft) * .45f;
            float grain = .55f + .45f * Sin(i * .011f) * Sin(i * .0037f);
            scrape[i] = (white - soft) * grain * Mathf.Pow(Sin(q * 3.141593f), .8f) * .8f;
        }
        AddClip(FlintClip, scrape, rate);

        var sizzle = new float[rate];
        for (int i = 0; i < sizzle.Length; i++)
        {
            float q = i / (float)sizzle.Length,
                white = (float)noise.NextDouble() * 2 - 1;
            soft += (white - soft) * .5f;
            float pop = noise.Next(900) == 0 ? white * 2.5f : 0;
            sizzle[i] = Mathf.Clamp(((white - soft) * .35f + pop) * Sat(q * 8) * Sat((1 - q) * 8), -1, 1);
        }
        AddClip("potSizzle", sizzle, rate);
        MakeLaserSound();
    }

    void AddClip(string id, float[] data, int rate)
    {
        var clip = AudioClip.Create(id, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        clips[id] = clip;
    }
}
