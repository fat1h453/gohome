using UnityEngine;

// Hunger des Inuit und der schwebende Kochtopf neben dem Iglu: Magenknurren, zwei Feuersteine, die im Takt
// aneinander schlagen, und das Feuer, das bei jedem Schlag hochschießt. Die Wölfe wehrt er wie bisher ab, siehe
// Creatures/Fernlicht.WolfSiege.cs und Creatures/Fernlicht.Guard.cs. Fehlt ein Modell, zeichnet Put es einfach nicht.
// Regler: Debug-Seiten "Inuit" und "Cook Pot".
public sealed partial class Fernlicht
{
    // Modellnamen der Pipeline. Drehpunkte: Topf unten Mitte, Feuerstein Mitte, Display unten Mitte.
    // Das Fischsymbol (mit Fragezeichen) hat denselben Drehpunkt wie das Display, die Vorderseite zeigt nach +z.
    const string CookPotModel = "cookPot";
    const string FlintModel = "flintStone";
    const string PotDisplayModel = "potDisplay";
    const string PotFishModel = "potFish";
    const string PotFlameModel = "flame"; // vorhandenes Modell

    const string StomachClip = "stomach";
    const string FlintClip = "flintStrike";

    float flintPhase = 0; // 0 und 1 = die Steine berühren sich
    float potFlare = 0; // Feuerausbruch, 1 beim Schlag und dann abklingend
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

    /// <summary>Takt der Feuersteine und Magenknurren, ein Simulationsschritt.</summary>
    void TickIglooPot(float dt)
    {
        if (InRealm)
            return;
        TickStomach(dt);
        potFlare = Max(0, potFlare - dt / Max(.05f, cfg.potFlareFade));
        if (cfg.potOn < .5f)
            return;
        flintPhase += dt / Max(.2f, cfg.flintBeat);
        if (flintPhase < 1)
            return;
        flintPhase = Mathf.Repeat(flintPhase, 1);
        // Schlag und Feuerausbruch fallen zusammen
        potFlare = 1;
        float a = nx + cfg.potX,
            c = nz + cfg.potZ,
            far = D(a, c);
        if (far > 40)
            return;
        Vector3 at = PotSpot;
        float low = at.y - cfg.flintDrop;
        int sparks = Whole(cfg.flintSparks);
        if (!flashes)
            sparks /= 3;
        Burst(at.x, low, at.z, "ember", sparks, .045f);
        if (far < cfg.flintHear)
            SoundAt(FlintClip, cfg.flintVolume, at.x, low, at.z);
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

    /// <summary>Kochtopf, Display, Feuersteine und Feuer.</summary>
    void DrawIglooPot()
    {
        if (cfg.potOn < .5f)
            return;
        Vector3 at = PotSpot;
        float size = cfg.potSize,
            turn = cfg.potTurn * Mathf.Deg2Rad;
        Obj(CookPotModel, at.x, at.y, at.z, turn, size);
        float top = at.y + cfg.potDisplayHigh * size;
        Obj(PotDisplayModel, at.x, top, at.z, turn, size);
        if (InuitHungry)
            Obj(PotFishModel, at.x, top, at.z, turn, size);

        // Die Steine fliegen quer zur Vorderseite auseinander und treffen sich beim Schlag in der Mitte
        float low = at.y - cfg.flintDrop,
            apart = cfg.flintTouch + cfg.flintGap * Sin(flintPhase * 3.141593f),
            sideX = Cos(turn) * apart,
            sideZ = -Sin(turn) * apart;
        Obj(FlintModel, at.x - sideX, low, at.z - sideZ, turn, size);
        Obj(FlintModel, at.x + sideX, low, at.z + sideZ, turn + 3.141593f, size);

        float burst = potFlare * potFlare * (flashes ? 1 : .35f),
            flame = cfg.potFlame * size * (.6f + .4f * burst);
        if (flame > 0)
            Obj(PotFlameModel, at.x, low, at.z, flashes ? clock * 2.3f : 0, flame);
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

        var strike = new float[(int)(rate * .28f)];
        for (int i = 0; i < strike.Length; i++)
        {
            float t = i / (float)rate,
                white = (float)noise.NextDouble() * 2 - 1;
            soft += (white - soft) * .12f;
            // Heller Klack, danach ein kurzes Fauchen der Flamme
            float click = (white * .5f + .4f * Sin(t * 6.2831853f * 3100)) * Mathf.Exp(-t * 90),
                whoosh = soft * 1.3f * Sat(t * 18) * Mathf.Exp(-t * 14);
            strike[i] = Mathf.Clamp(click + whoosh, -1, 1) * Sat((.28f - t) * 40);
        }
        AddClip(FlintClip, strike, rate);
        MakeLaserSound();
    }

    void AddClip(string id, float[] data, int rate)
    {
        var clip = AudioClip.Create(id, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        clips[id] = clip;
    }
}
