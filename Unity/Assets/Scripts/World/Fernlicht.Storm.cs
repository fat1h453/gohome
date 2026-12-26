using System.Collections.Generic;
using UnityEngine;

// Gewitter im Wasserbiom: Wolkenbruch, Blitze, die Landschaft und Himmel wirklich beleuchten, und Donner.
// Alle Werte stehen auf der Debug-Seite Weather.
public sealed partial class Fernlicht
{
    const int MaxRainParticles = 9000; // größte Zahl der Regentropfen einer Schicht
    const int MostPulses = 6; // so oft flackert ein Blitz höchstens auf
    const float PulseGap = .36f; // kleinster Abstand zweier Lichtstöße (s): nie mehr als drei je Sekunde

    Mesh rainMesh; // Teilchenvorrat für Regen
    Mesh boltMesh; // Form des sichtbaren Blitzes
    Material boltMaterial;
    readonly float[] pulseAt = new float[MostPulses]; // Beginn der Lichtstöße seit dem Einschlag (s)
    readonly float[] pulsePower = new float[MostPulses]; // ihre Stärke 0 bis 1
    int pulseCount; // Lichtstöße des laufenden Blitzes
    float strikeNear = 1; // Nähe des Einschlags: 0 = fern, 1 = ganz nah
    float strikeTurn; // Richtung des Einschlags von der Kamera aus
    float boltPower; // Helligkeit des sichtbaren Blitzes 0 bis 1
    bool boltShown; // der laufende Blitz ist als Linie zu sehen
    bool boltPending; // seine Form fehlt noch
    float thunderDuck; // Regen tritt kurz hinter den Donner zurück: 1 = ganz

    /// <summary>
    /// Blitzlicht für Welt und Bildschirm. Ohne die Option "flashes" bleibt ein schwaches, weiches Leuchten, und
    /// schwächere Bildschirmeffekte dämpfen den Blitz bis auf die Hälfte. Auf dem Bildschirm verschwindet er dann ganz.
    /// </summary>
    float Flash() => lightningGlow * (flashes ? 1 : .22f) * (.5f + .5f * screenEffects);

    /// <summary>Lässt Blitz und Donner weiterlaufen.</summary>
    void TickStorm(float dt)
    {
        lightningAge += dt;
        thunderDuck = Max(0, thunderDuck - dt * .7f);
        lightningTimer -= biome == BiomeWater ? dt * cfg.lightning : 0;
        if (lightningTimer <= 0)
            Strike();

        float glow = 0;
        boltPower = 0;
        if (flashes)
        {
            for (int i = 0; i < pulseCount; i++)
            {
                float t = lightningAge - pulseAt[i];
                if (t < 0)
                    continue;
                float power = pulsePower[i] * Sat(t * 45);
                glow = Max(glow, power * Mathf.Exp(-t * 5.5f));
                boltPower = Max(boltPower, power * Mathf.Exp(-t * 8));
            }
            // Der Himmel glimmt nach
            glow = Max(glow, .22f * Sat(lightningAge * 20) * Mathf.Exp(-lightningAge * 1.5f));
        }
        else
            // Kein Flackern: ein einziges weiches An- und Abschwellen
            glow = 1.7f * Curve(Sat(lightningAge * 2.5f)) * Mathf.Exp(-lightningAge * 1.6f);
        lightningGlow = Sat(glow) * Lerp(.62f, 1, strikeNear) * tide;
        boltPower *= tide;

        if (thunderDelay < 0)
            return;
        thunderDelay -= dt;
        if (thunderDelay < 0)
            Thunder();
    }

    /// <summary>Ein neuer Blitz: Entfernung, Richtung, Flackern und Zeit bis zum Donner.</summary>
    void Strike()
    {
        lightningAge = 0;
        lightningTimer = Rand(5, 13);
        strikeNear = Rand(0, 1);
        thunderDelay = Lerp(2.6f, .22f, strikeNear);
        // Die meisten Einschläge liegen im Blickfeld, sonst sähe man die Blitze kaum
        strikeTurn = ang + (Rand(0, 1) < .7f ? Rand(-.6f, .6f) : Rand(-3.1f, 3.1f));
        boltShown = Rand(0, 1) < cfg.lightningBolts;
        boltPending = boltShown;
        pulseCount = Mathf.Clamp(Mathf.RoundToInt(cfg.lightningFlicker), 1, MostPulses);
        float at = 0;
        for (int i = 0; i < pulseCount; i++)
        {
            pulseAt[i] = at;
            // Der zweite Stoß ist der stärkste, danach wird es unregelmäßig schwächer
            pulsePower[i] = i == 1 || pulseCount == 1 ? 1 : Rand(.55f, .9f);
            at += PulseGap + Rand(0, .16f);
        }
    }

    /// <summary>Donner: trockener Knall bei nahen Blitzen, fernes Rollen bei entfernten.</summary>
    void Thunder()
    {
        string id =
            strikeNear > .62f ? "thunder0"
            : strikeNear > .3f ? "thunder1"
            : "thunder2";
        if (!clips.TryGetValue(id, out AudioClip clip) || tide < .02f)
            return;
        // Nicht über Sound: Dort dämpft ein fester Faktor alle Umgebungsklänge
        ambientOut.PlayOneShot(clip, Sat(Lerp(.7f, .76f, strikeNear) * cfg.thunderVolume * tide));
        thunderDuck = 1;
    }

    /// <summary>Lautstärke einer Umgebungsschleife im Verhältnis zur Vorgabe. Nur der Regen hat einen eigenen Regler.</summary>
    float BedVolume(int k) => k == BiomeWater ? cfg.rainVolume : 1;

    /// <summary>So weit tritt der Regen hinter einen Donner zurück. Beide zusammen würden sonst übersteuern.</summary>
    float ThunderDuck(int k) => k == BiomeWater ? 1 - .5f * Sat(thunderDuck) : 1;

    /// <summary>Teilchenzahl, die eine Wetterschicht durch die Regler für den Regen zusätzlich bekommt.</summary>
    float LayerAmount(WeatherLayer layer) => layer.rain ? cfg.rainAmount : 1;

    /// <summary>Fallgeschwindigkeit einer Wetterschicht. Starker Regen fällt schneller.</summary>
    float LayerFall(WeatherLayer layer) =>
        layer.rain ? layer.fall * (.7f + .3f * cfg.rainStrength) : layer.fall;

    /// <summary>Überträgt Stärke des Regens und Reichweite des Leuchtens auf eine Wetterschicht.</summary>
    void ShapeLayer(WeatherLayer layer, float share)
    {
        Material m = layer.material;
        if (layer.rain)
        {
            float strength = cfg.rainStrength;
            m.SetFloat("_Size", layer.size * Sqrt(strength));
            m.SetFloat("_Stretch", layer.stretch * (.75f + .25f * strength));
            m.SetFloat("_Opacity", Sat(share * 1.4f) * strength);
        }
        m.SetFloat("_GlowRange", LayerGlowRange(layer));
    }

    /// <summary>Gibt Blitzlicht und Regenstärke an alle Shader weiter, einmal je Bild vor dem Zeichnen.</summary>
    void ShareStorm()
    {
        float flash = characterEditorOpen ? 0 : Flash();
        Shader.SetGlobalFloat("_Flash", flash * cfg.lightningLight);
        Shader.SetGlobalVector(
            "_FlashDir",
            new Vector3(Sin(strikeTurn), .62f, Cos(strikeTurn)).normalized
        );
        Shader.SetGlobalFloat("_Downpour", cfg.rainAmount * cfg.rainStrength);
    }

    /// <summary>Zeichnet den sichtbaren Blitz.</summary>
    void DrawBolt()
    {
        float shown = boltPower * (flashes ? cfg.lightningLight : 0);
        if (!boltShown || shown < .02f || !boltMaterial)
            return;
        if (boltPending)
            ShapeBolt();
        boltMaterial.SetFloat("_Glow", shown);
        Graphics.DrawMesh(
            boltMesh,
            Matrix4x4.identity,
            boltMaterial,
            0,
            viewCamera,
            0,
            null,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }

    readonly List<Vector3> boltPoints = new List<Vector3>();
    readonly List<Vector3> boltCorners = new List<Vector3>(); // seitliche Lage -1 bis 1, Höhe 0 bis 1, Stärke
    readonly List<int> boltIndices = new List<int>();

    /// <summary>Würfelt eine gezackte Form mit Seitenästen, zur Kamera gedreht.</summary>
    void ShapeBolt()
    {
        boltPending = false;
        boltPoints.Clear();
        boltCorners.Clear();
        boltIndices.Clear();
        float far = Lerp(230, 75, strikeNear);
        var root = new Vector3(cx + Sin(strikeTurn) * far, -2, cz + Cos(strikeTurn) * far);
        var side = new Vector3(Cos(strikeTurn), 0, -Sin(strikeTurn));
        float height = 58 + far * .34f;
        Vector3 from = root + Vector3.up * height + side * Rand(-14, 14);
        float width = far * .0052f;
        BoltArm(from, root, side, width, 1, 16, height);
        if (!boltMesh)
        {
            boltMesh = new Mesh { name = "Lightning bolt" };
            boltMesh.MarkDynamic();
        }
        boltMesh.Clear();
        boltMesh.SetVertices(boltPoints);
        boltMesh.SetUVs(0, boltCorners);
        boltMesh.SetTriangles(boltIndices, 0);
        boltMesh.RecalculateBounds();
    }

    /// <summary>Ein Ast des Blitzes. Am Hauptast (power = 1) entstehen Seitenäste.</summary>
    void BoltArm(Vector3 from, Vector3 to, Vector3 side, float width, float power, int steps, float height)
    {
        Vector3 before = from;
        float jag = height * .045f * power;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 next = Vector3.Lerp(from, to, i / (float)steps);
            if (i < steps)
                next += side * Rand(-jag, jag) + Vector3.up * Rand(-jag, jag) * .4f;
            float thin = power * (power < 1 ? 1 - .8f * (i - 1f) / steps : 1);
            BoltPiece(before, next, side, width * (.5f + .5f * thin), thin, height);
            if (power >= 1 && i > 2 && i < steps - 2 && Rand(0, 1) < .42f)
            {
                float length = height * Rand(.14f, .34f),
                    lean = Rand(.35f, .9f) * (Rand(0, 1) < .5f ? -1 : 1);
                Vector3 end = next + (side * lean + Vector3.down * .75f) * length;
                BoltArm(next, end, side, width * .7f, .5f, 6, height);
            }
            before = next;
        }
    }

    void BoltPiece(Vector3 a, Vector3 b, Vector3 side, float width, float power, float height)
    {
        // Die Fläche steht senkrecht zum Blick, die Breite quer zur Richtung des Stücks
        Vector3 along = (b - a).normalized;
        Vector3 across =
            (side * along.y - Vector3.up * Vector3.Dot(along, side)).normalized * width * 6;
        Vector3 over = along * width * .5f;
        int first = boltPoints.Count;
        for (int k = 0; k < 4; k++)
        {
            boltPoints.Add((k < 2 ? a - over : b + over) + across * (k % 2 == 0 ? -1 : 1));
            boltCorners.Add(new Vector3(k % 2 == 0 ? -1 : 1, (k < 2 ? a.y : b.y) / height, power));
        }
        foreach (int k in new[] { 0, 1, 2, 2, 1, 3 })
            boltIndices.Add(first + k);
    }

    /// <summary>Lädt das Material des Blitzes.</summary>
    void InitializeStorm()
    {
        var shader = Resources.Load<Shader>("Lightning");
        if (shader)
            boltMaterial = new Material(shader);
        rainMesh = MakeWeatherMesh(MaxRainParticles);
    }

    void ReleaseStorm()
    {
        if (rainMesh)
            Destroy(rainMesh);
        if (boltMesh)
            Destroy(boltMesh);
        if (boltMaterial)
            Destroy(boltMaterial);
    }
}
