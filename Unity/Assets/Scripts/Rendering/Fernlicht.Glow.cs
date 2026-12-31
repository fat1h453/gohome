using System;
using System.Collections.Generic;
using UnityEngine;

// Ab welchem Abstand zur Spielfigur leuchtende Dinge zu leuchten beginnen, für jede Art einzeln einstellbar auf der
// Debug-Seite Glow. Der Übergang ist weich: ab drei Vierteln des Abstands nimmt das Leuchten bis zum Rand ab.
//
// So bekommt ein neues Objekt seinen eigenen Regler:
//   1. Feld in Tuning (glowXyz = GlowFar) und Zeile in Tools() auf der Seite PageGlow
//   2. leuchtende Farben am Modell: Zeile in GlowKinds() mit den Modellnamen, Put und AddToBatch erledigen den Rest
//   3. Licht auf die Umgebung: OfferLight(..., stärke * Glow(cfg.glowXyz, x, z), Abstandsquadrat) in Illuminate
//   4. alles andere, zum Beispiel Größe oder Deckkraft eines Rings: mit Glow(cfg.glowXyz, x, z) malnehmen
public sealed partial class Fernlicht
{
    const float GlowFar = 160; // Vorgabe: weiter weg verschluckt der Nebel jedes Leuchten

    /// <summary>Modelle, die gemeinsam zu leuchten beginnen.</summary>
    class GlowKind
    {
        public string[] models;
        public Func<float> range; // Abstand in Metern
        public readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    }

    GlowKind[] glowKinds;
    Dictionary<string, GlowKind> glowByModel;
    MaterialPropertyBlock animalBlock; // Leuchtmuster des Tiers, das gerade gezeichnet wird
    MaterialPropertyBlock eyeBlock; // seine Augen
    bool animalLimited; // sonst leuchtet das Muster überall, wo man das Tier sieht, und spart sich den Block
    float animalGlow = 1; // Faktor seiner Art, siehe SetAnimalGlow

    GlowKind[] GlowKinds() =>
        glowKinds ??= new[]
        {
            Kind(() => cfg.glowStation, "jug"),
            Kind(() => cfg.glowLampGlass, "lamp"),
            Kind(() => cfg.glowBloomPetals, "bloom"),
            Kind(() => cfg.glowRuinStone, "ruin"),
            Kind(() => cfg.glowIgloo, "igloo", "iglooDoor", "cookPot", "potDisplay", "potFish"),
            Kind(() => cfg.glowMast, "relay"),
            Kind(() => cfg.glowHive, "honeycomb"),
            Kind(() => cfg.glowWreck, "plane", "planeWhole", "kitGlowFire", "shuttle"),
            Kind(() => cfg.glowDock, "dock", "line"),
            Kind(() => cfg.glowChest, "chest"),
            Kind(() => cfg.glowCrate, "crate"),
            Kind(() => cfg.glowItems, "rope", "fishingRod", "sting", "stingDrop", "grappleHook", "grappleDone"),
            Kind(() => cfg.glowInuit, "body2", "belly2", "gun2", "comms2"),
            Kind(() => cfg.glowRoom, "kitGlowBulbs", "kitIglooRoom", "kitTable", "kitChair"),
            Kind(() => cfg.glowStar, "starBody", "starArmL", "starArmR", "starProp", "starLed"),
            Kind(() => cfg.glowSignal, "signalMast"),
            Kind(() => cfg.termGlow, "termFrame"), // Regler auf der Seite Terminal, gilt auch für die Projektion
            Kind(() => cfg.glowSolar, "solarWreck"),
            Kind(() => cfg.glowPipe, "pipeFall"),
            Kind(() => cfg.glowGlowFern, "fernGlow"),
            Kind(() => cfg.glowMushrooms, "mushrooms"),
            Kind(() => cfg.glowFerns, "fern0", "fern1", "fern2"),
            Kind(() => cfg.glowGrass, "grass0", "grass1", "grass2", "grass3", "grass4"),
            Kind(() => cfg.glowPlantain, "plantain"),
            Kind(() => cfg.glowVines, "fernVine", "branchPile"),
            Kind(() => cfg.glowLilies, "lily"),
            Kind(() => cfg.glowTrees, "canopy0", "canopy1", "canopy2", "palm", "pine"),
            Kind(() => cfg.glowCactus, "cactus"),
            Kind(() => cfg.glowCrystals, "ice", "icicles"),
            Kind(() => cfg.glowSpires, "spire", "kitPerch"),
            Kind(() => cfg.glowCastle, "woodTower", "woodGate", "woodKeep", "woodThrone"),
            Kind(() => cfg.glowTemple, "apeTemple", "apeIsle"),
        };

    static GlowKind Kind(Func<float> range, params string[] models) =>
        new GlowKind { range = range, models = models };

    /// <summary>
    /// Anteil des Leuchtens an einem Ort: 1 in der Nähe der Figur, 0 ab dem Abstand range, dazwischen weich.
    /// </summary>
    float Glow(float range, float a, float c) =>
        range <= 0 ? 0 : 1 - Curve(Sat((D(a, c) / range - .75f) * 4));

    /// <summary>Wie Glow, für das Licht auf die Umgebung. Der Verlauf entspricht dem Abfall einer Lampe.</summary>
    float LightFade(float range, float a, float b, float c)
    {
        float full = range * range,
            distance = Sq(a - x) + Sq(b - y) + Sq(c - z);
        return Sat((full - distance) / Max(.01f, full * .434f));
    }

    /// <summary>Reichweite der festen Lichtquellen aus Place.</summary>
    float LightRange(string id) =>
        id == "wood" ? cfg.glowStation
        : id == "bloom" ? cfg.glowBloom
        : id == "ruin" ? cfg.glowRuin
        : cfg.seeLamps;

    /// <summary>
    /// Bietet dem Shader eine Lichtquelle an. Er fasst nur acht, es bleiben die mit dem kleinsten rank (üblich ist
    /// das Abstandsquadrat, negativ heißt Vorrang). strength größer 0 leuchtet warm, kleiner 0 türkis.
    /// Nur innerhalb von Illuminate aufrufen.
    /// </summary>
    void OfferLight(float a, float b, float c, float strength, float rank)
    {
        if (Abs(strength) < .001f || rank >= localLights[7].r)
            return;
        int k = 7;
        Thing light = localLights[k];
        for (; k > 0 && rank < localLights[k - 1].r; k--)
            localLights[k] = localLights[k - 1];
        localLights[k] = light;
        light.r = rank;
        light.x = a;
        light.y = b;
        light.z = c;
        light.s = strength;
    }

    /// <summary>Gibt die Abstände an die Shader weiter, einmal je Bild vor dem Zeichnen.</summary>
    void ShareGlow()
    {
        Shader.SetGlobalVector("_GlowFrom", new Vector3(x, y, z));
        // Der Lichtschein vor dem Iglu liegt neben dem Funkmast, beide rechnet Island.shader ohne Lichtquelle
        Shader.SetGlobalFloat(
            "_IglooGlow",
            Glow(cfg.glowIgloo, mastX + 6, mastZ + 5) * (1 - .75f * indoors)
        );
        Shader.SetGlobalFloat("_Indoors", indoors);
        Shader.SetGlobalVector("_Room", new Vector3(IglooX, iglooFloor, IglooZ));
        Shader.SetGlobalFloat("_MastGlow", Glow(cfg.glowMast, mastX, mastZ));
        if (glowByModel == null)
        {
            glowByModel = new Dictionary<string, GlowKind>();
            foreach (GlowKind kind in GlowKinds())
            foreach (string model in kind.models)
                glowByModel[model] = glowByModel[model + "~"] = kind; // "~" ist das Fernmodell
        }
        foreach (GlowKind kind in GlowKinds())
            kind.block.SetFloat("_GlowRange", Max(.01f, kind.range()));
        stationBlock ??= new MaterialPropertyBlock();
        stationBlock.SetFloat("_GlowRange", Max(.01f, cfg.glowStation));
        stationBlock.SetFloat("_CanisterShow", Sat(cfg.canisterClear));
        SetAnimalGlow(null);
    }

    bool drawingStation; // gerade wird ein Atmungskanister samt Ring und Schein gezeichnet
    MaterialPropertyBlock stationBlock;
    MaterialPropertyBlock forcedGlow; // eigener Leuchtabstand für das, was gerade gezeichnet wird

    /// <summary>
    /// So weit werden Atmungskanister gezeichnet. Ein größerer Leuchtabstand zieht die Sichtweite mit, auch die der
    /// Kamera, sonst endete das Leuchten an ihr.
    /// </summary>
    float StationSight => Max(fireViewDistance, cfg.glowStation);

    /// <summary>
    /// Schein eines entfernten Kanisters. Aus der Ferne wäre das Modell nur einen Bildpunkt groß, deshalb wächst der
    /// Schein mit dem Abstand zur Kamera und bleibt so immer gleich groß zu sehen.
    /// </summary>
    void DrawStationHalo(Thing station)
    {
        float far = Dist(station.x - cx, station.z - cz),
            shown = Sat((far - 14) / 26) * Glow(cfg.glowStation, station.x, station.z);
        if (shown <= .01f || cfg.canisterHalo <= 0)
            return;
        DrawStationBeacon(station, far, shown);
        Obj(
            "light",
            station.x,
            station.y + 1.15f,
            station.z,
            clock * .4f,
            cfg.canisterHalo
                * shown
                * (.1f + .0042f * far)
                * (1 + .1f * Sin(clock * 2.1f + station.x))
        );
    }

    /// <summary>
    /// Leuchtfeuer eines weit entfernten Kanisters. Hügel und Wald verdeckten ab etwa 120 m fast jeden Kanister, ein
    /// größerer Leuchtabstand änderte deshalb nichts. Dieser Schein ist auch durch die Landschaft hindurch zu sehen.
    /// </summary>
    void DrawStationBeacon(Thing station, float far, float shown)
    {
        float power = cfg.canisterThrough * shown * Sat((far - cfg.canisterThroughFrom) / 40);
        if (power <= .01f || holoMaterials == null || Aloft)
            return;
        if (!beaconGlow)
        {
            beaconGlow = new Material(holoMaterials[HoloGlow]) { hideFlags = HideFlags.HideAndDontSave };
            beaconGlow.SetFloat("_Depth", (float)UnityEngine.Rendering.CompareFunction.Always);
        }
        holoBlock.Clear();
        holoBlock.SetFloat("_Power", power * (.9f + .1f * Sin(clock * 2.1f + station.x)));
        holoBlock.SetFloat("_FogScale", 0);
        holoBlock.SetColor("_Tint", new Color(.25f, 1, .92f, 1));
        Graphics.DrawMesh(
            holoQuad,
            Matrix4x4.TRS(
                new Vector3(station.x, station.y + 1.15f, station.z),
                viewCamera.transform.rotation,
                Vector3.one * (cfg.canisterHalo * (.6f + .03f * far))
            ),
            beaconGlow,
            0,
            viewCamera,
            0,
            holoBlock,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false
        );
    }

    Material beaconGlow;

    /// <summary>Leuchtabstand eines Modells für den Zeichenaufruf, null = leuchtet immer.</summary>
    MaterialPropertyBlock GlowBlock(string id)
    {
        if (drawingStation)
            return stationBlock;
        if (forcedGlow != null)
            return forcedGlow;
        if (animalCut)
            return animalBlock; // blendet den Unterkörper grabender Tiere aus
        if (renderingPlayer || glowByModel == null)
            return null;
        if (creatureRendering || renderingChrome)
            return animalLimited ? animalBlock : null;
        return glowByModel.TryGetValue(id, out GlowKind kind) ? kind.block : null;
    }

    /// <summary>Stellt Augen und Leuchtmuster auf die Tierart ein, die als Nächstes gezeichnet wird.</summary>
    void SetAnimalGlow(string id)
    {
        animalGlow = 1;
        foreach (AnimalTuning tuning in animalTunings)
            if (tuning.id == id)
                animalGlow = tuning.glow;
        animalBlock ??= new MaterialPropertyBlock();
        eyeBlock ??= new MaterialPropertyBlock();
        float range = cfg.glowAnimals * animalGlow;
        animalLimited = range * .75f < cfg.seeAnimals + 15;
        animalBlock.SetFloat("_GlowRange", Max(.01f, range));
        eyeBlock.SetFloat("_EyeRange", Max(.01f, cfg.seeEyes * animalGlow));
    }

    /// <summary>Anteil des Leuchtens für Flammen und Düsen am Tier, das gerade gezeichnet wird.</summary>
    float FlameGlow() => Glow(cfg.glowFlames * animalGlow, parent.m03, parent.m23);

    /// <summary>Leuchtabstand der schwebenden Lichter einer Wetterschicht, 0 = ohne Grenze.</summary>
    float LayerGlowRange(WeatherLayer layer) =>
        layer.glow <= 0
            ? 0
            : Max(
                .01f,
                layer.biome == BiomeJungle ? cfg.glowFireflies
                    : layer.biome == BiomeAutumn ? cfg.glowSunDust
                    : cfg.glowSparks
            );

    /// <summary>Früher galt ein Regler für Lampen, Leuchtblüten und Ruinen gemeinsam. Ein eigener Wert gilt für alle drei weiter.</summary>
    static void AdoptLampRange()
    {
        const string old = "solstice.cfg.seeLamps";
        if (!PlayerPrefs.HasKey(old))
            return;
        foreach (string id in new[] { "glowBloom", "glowRuin" })
            if (!PlayerPrefs.HasKey("solstice.cfg." + id))
                PlayerPrefs.SetFloat("solstice.cfg." + id, PlayerPrefs.GetFloat(old));
    }
}
