using UnityEngine;

// Wetter: Teilchenschichten je Biom, Böen und Gewitter.
public sealed partial class Fernlicht
{
    // Formen der Wetterteilchen, siehe Weather.shader
    const int ShapeFlake = 0;
    const int ShapeStreak = 1;
    const int ShapeLeaf = 2;
    const int ShapeSpark = 3;
    const int ShapeMist = 4;

    const int MaxWeatherParticles = 2200; // größte Teilchenzahl einer Schicht

    class WeatherLayer
    {
        public int biome; // Biom der Schicht
        public int shape; // Form, siehe Shape-Konstanten
        public float count; // Teilchen bei normaler Wetterdichte
        public float size; // Größe (m)
        public float stretch = 1; // Länge der Streifen im Verhältnis zur Breite
        public float fall; // Fallgeschwindigkeit (m/s), negativ = steigt auf
        public float wind = 1; // Anteil am Wind des Bioms
        public float sway; // seitliches Pendeln (m)
        public float gust; // zusätzliche Dichte bei Böen
        public float glow; // 1 = leuchtet selbst und wird nachts nicht dunkler
        public bool rain; // gehorcht den Reglern für Menge und Stärke des Regens
        public float night = 1; // Dichte bei Nacht im Verhältnis zum Tag
        public Vector3 box = new Vector3(34, 14, 34); // Raum um die Kamera (m)
        public float lift = 3; // Mitte des Raums über der Spielfigur (m)
        public Color a; // Farben, alpha = Deckkraft
        public Color b;
        public Vector3 drift; // zurückgelegter Weg
        public Material material;
    }

    readonly WeatherLayer[] weatherLayers =
    {
        // Dschungel: einzelne Blätter, Sporen am Tag, viele Glühwürmchen in der Nacht
        new WeatherLayer
        {
            biome = BiomeJungle,
            shape = ShapeLeaf,
            count = 80,
            size = .12f,
            fall = .75f,
            wind = .5f,
            sway = .5f,
            gust = .6f,
            a = new Color(.2f, .52f, .24f, 1),
            b = new Color(.62f, .74f, .28f, 1),
        },
        new WeatherLayer
        {
            biome = BiomeJungle,
            shape = ShapeSpark,
            count = 85,
            size = .06f,
            fall = -.1f,
            wind = .12f,
            sway = .7f,
            glow = 1,
            night = 2.6f,
            box = new Vector3(30, 6, 30),
            lift = 1.8f,
            a = new Color(.55f, 1f, .78f, .5f),
            b = new Color(1f, .95f, .55f, .85f),
        },
        // Herbst: Laub, bei Böen deutlich mehr, dazu Sonnenstaub
        new WeatherLayer
        {
            biome = BiomeAutumn,
            shape = ShapeLeaf,
            count = 420,
            size = .15f,
            fall = 1.05f,
            wind = .8f,
            sway = .6f,
            gust = 1.6f,
            a = new Color(.86f, .33f, .12f, 1),
            b = new Color(1f, .72f, .2f, 1),
        },
        new WeatherLayer
        {
            biome = BiomeAutumn,
            shape = ShapeSpark,
            count = 70,
            size = .035f,
            fall = .05f,
            wind = .1f,
            sway = .5f,
            glow = .7f,
            night = .3f,
            box = new Vector3(26, 7, 26),
            lift = 2.2f,
            a = new Color(1f, .86f, .55f, .4f),
            b = new Color(1f, .72f, .4f, .65f),
        },
        // Wüste: Sandfahnen in Bodennähe, glimmende Funken, Staubschleier
        new WeatherLayer
        {
            biome = BiomeDesert,
            shape = ShapeStreak,
            count = 330,
            size = .012f,
            stretch = 17,
            fall = .12f,
            wind = 1.25f,
            sway = .25f,
            gust = 1.8f,
            box = new Vector3(36, 5, 36),
            lift = 1.6f,
            a = new Color(1f, .86f, .56f, .34f),
            b = new Color(1f, .74f, .42f, .6f),
        },
        new WeatherLayer
        {
            biome = BiomeDesert,
            shape = ShapeSpark,
            count = 55,
            size = .04f,
            fall = -.5f,
            wind = .35f,
            sway = .5f,
            glow = 1,
            a = new Color(1f, .62f, .2f, .55f),
            b = new Color(1f, .4f, .12f, .85f),
        },
        new WeatherLayer
        {
            biome = BiomeDesert,
            shape = ShapeMist,
            count = 20,
            size = 2.7f,
            wind = .6f,
            gust = 1.5f,
            box = new Vector3(44, 6, 44),
            lift = 1.2f,
            a = new Color(.96f, .76f, .48f, .07f),
            b = new Color(1f, .82f, .56f, .15f),
        },
        // Schnee: dichter Flockenfall, schnelle Schleier, Schneestaub
        new WeatherLayer
        {
            biome = BiomeSnow,
            shape = ShapeFlake,
            count = 1500,
            size = .036f,
            fall = 2.7f,
            wind = .5f,
            sway = .55f,
            gust = .5f,
            a = new Color(.9f, .96f, 1f, .75f),
            b = new Color(1f, 1f, 1f, 1f),
        },
        new WeatherLayer
        {
            biome = BiomeSnow,
            shape = ShapeStreak,
            count = 260,
            size = .014f,
            stretch = 26,
            fall = 1.5f,
            wind = 1.05f,
            gust = 2.2f,
            a = new Color(.86f, .94f, 1f, .2f),
            b = new Color(1f, 1f, 1f, .5f),
        },
        new WeatherLayer
        {
            biome = BiomeSnow,
            shape = ShapeMist,
            count = 24,
            size = 2.4f,
            wind = .7f,
            gust = 1.6f,
            box = new Vector3(42, 5, 42),
            lift = 1,
            a = new Color(.82f, .92f, 1f, .07f),
            b = new Color(.93f, .97f, 1f, .15f),
        },
        // Wasser: Wolkenbruch aus nahen Tropfen und dichten Schwaden dahinter, dazu Gischt
        new WeatherLayer
        {
            biome = BiomeWater,
            shape = ShapeStreak,
            rain = true,
            count = 4200,
            size = .0105f,
            stretch = 62,
            fall = 21,
            wind = .6f,
            gust = .35f,
            box = new Vector3(30, 16, 30),
            a = new Color(.74f, .9f, 1f, .42f),
            b = new Color(.92f, .99f, 1f, .78f),
        },
        new WeatherLayer
        {
            biome = BiomeWater,
            shape = ShapeStreak,
            rain = true,
            count = 5200,
            size = .021f,
            stretch = 52,
            fall = 24,
            wind = .75f,
            gust = .5f,
            box = new Vector3(78, 26, 78),
            lift = 8,
            a = new Color(.62f, .8f, .9f, .2f),
            b = new Color(.8f, .93f, 1f, .42f),
        },
        new WeatherLayer
        {
            biome = BiomeWater,
            shape = ShapeMist,
            rain = true,
            count = 34,
            size = 2.6f,
            wind = .8f,
            gust = .8f,
            box = new Vector3(44, 5, 44),
            lift = .5f,
            a = new Color(.6f, .8f, .86f, .07f),
            b = new Color(.74f, .9f, .95f, .16f),
        },
    };

    Mesh weatherMesh; // Teilchenvorrat, den alle Schichten teilen
    float gustLevel; // Stärke der aktuellen Böe 0 bis 1
    float gustTimer = 12; // Zeit bis zur nächsten Böe (s)
    float gustLeft; // Restdauer der Böe (s)
    float lightningGlow; // Helligkeit des Blitzes 0 bis 1
    float lightningTimer = 20; // Zeit bis zum nächsten Blitz (s)
    float lightningAge = 9; // Zeit seit dem letzten Blitz (s)
    float thunderDelay = -1; // Zeit bis zum Donner (s)

    /// <summary>Legt Teilchenvorrat und Materialien an.</summary>
    void InitializeWeather()
    {
        var shader = Resources.Load<Shader>("Weather");
        if (!shader)
            return;
        weatherMesh = MakeWeatherMesh(MaxWeatherParticles);
        InitializeStorm();
        foreach (WeatherLayer layer in weatherLayers)
        {
            layer.material = new Material(shader);
            layer.material.SetVector("_Box", layer.box);
            layer.material.SetColor("_ColorA", layer.a);
            layer.material.SetColor("_ColorB", layer.b);
            layer.material.SetFloat("_Shape", layer.shape);
            layer.material.SetFloat("_Size", layer.size);
            layer.material.SetFloat("_Stretch", layer.stretch);
            layer.material.SetFloat("_Sway", layer.sway);
            layer.material.SetFloat("_Glow", layer.glow);
            layer.material.SetFloat("_Fine", layer.rain && layer.shape == ShapeStreak ? 1 : 0);
        }
    }

    /// <summary>Teilchenvorrat mit n zur Kamera gedrehten Flächen, die Weather.shader verteilt und bewegt.</summary>
    static Mesh MakeWeatherMesh(int n)
    {
        var places = new Vector3[n * 4];
        var corners = new Vector4[n * 4];
        var seeds = new Vector2[n * 4];
        var triangles = new int[n * 6];
        var random = new System.Random(7);
        float Next() => (float)random.NextDouble();
        for (int i = 0; i < n; i++)
        {
            var place = new Vector3(Next(), Next(), Next());
            var seed = new Vector2(Next(), Next());
            for (int k = 0; k < 4; k++)
            {
                places[i * 4 + k] = place;
                corners[i * 4 + k] = new Vector4(k % 3 == 0 ? -1 : 1, k < 2 ? -1 : 1, i, 0);
                seeds[i * 4 + k] = seed;
            }
            int[] order = { 0, 2, 1, 0, 3, 2 };
            for (int k = 0; k < 6; k++)
                triangles[i * 6 + k] = i * 4 + order[k];
        }
        var mesh = new Mesh
        {
            name = "Weather particles",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
        };
        mesh.vertices = places;
        mesh.SetUVs(0, corners);
        mesh.SetUVs(1, seeds);
        mesh.triangles = triangles;
        // Die Grafikkarte verschiebt die Teilchen, deshalb darf Unity die Schicht nie ausblenden
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
        mesh.UploadMeshData(true);
        return mesh;
    }

    /// <summary>Wie stark ein Biom gerade zu sehen ist. Beim Grenzübertritt blendet das Wetter über.</summary>
    float BiomeShare(int k)
    {
        switch (k)
        {
            case BiomeAutumn:
                return leaf;
            case BiomeDesert:
                return dust;
            case BiomeSnow:
                return snow;
            case BiomeWater:
                return tide;
            default:
                return Sat(1 - leaf - dust - snow - tide);
        }
    }

    /// <summary>Grundwind eines Bioms aus den Einstellwerten (m/s).</summary>
    float BiomeWind(int k) =>
        cfg.wind
        * (
            k == BiomeSnow ? cfg.snowWind
            : k == BiomeDesert ? cfg.sandWind
            : k == BiomeWater ? cfg.rainWind
            : cfg.leafWind
        );

    /// <summary>Lässt Wind, Böen und Gewitter weiterlaufen.</summary>
    void TickWeather(float dt)
    {
        gustTimer -= dt;
        gustLeft -= dt;
        if (gustTimer <= 0)
        {
            gustLeft = Rand(2.6f, 5.2f);
            gustTimer = gustLeft + (biome == BiomeSnow ? Rand(6, 13) : Rand(13, 28));
            Sound("gust", biome == BiomeJungle ? .18f : .4f);
        }
        gustLevel = Lerp(gustLevel, gustLeft > 0 ? 1 : 0, dt * (gustLeft > 0 ? 1.1f : .6f));
        foreach (WeatherLayer layer in weatherLayers)
        {
            float wind = BiomeWind(layer.biome) * layer.wind * (1 + gustLevel * .7f);
            layer.drift.x += wind * dt;
            layer.drift.y -= LayerFall(layer) * dt;
            layer.drift.z += wind * .22f * dt;
        }

        TickStorm(dt);
    }

    /// <summary>Zeichnet die Wetterschichten rund um die Kamera, je Schicht ein Zeichenaufruf.</summary>
    void Weather()
    {
        if (InYard)
            DrawYardRain();
        if (state == StateCrash || !weatherMesh || InRealm)
            return;
        DrawBolt();
        foreach (WeatherLayer layer in weatherLayers)
        {
            float share = BiomeShare(layer.biome);
            // cfg.weather hat als Vorgabe 2, das entspricht der einfachen Dichte
            float count =
                layer.count
                * LayerAmount(layer)
                * share
                * cfg.weather
                * .5f
                * (liteGraphics ? LiteWeather : 1)
                * (1 + layer.gust * gustLevel)
                * Mathf.Lerp(layer.night, 1, daylight)
                * (1 - indoors);
            if (count < 1)
                continue;
            float wind = BiomeWind(layer.biome) * layer.wind * (1 + gustLevel * .7f);
            Material m = layer.material;
            m.SetVector("_Origin", new Vector3(cx, y + layer.lift, cz));
            m.SetVector("_Drift", layer.drift);
            m.SetVector("_Velocity", new Vector3(wind, -LayerFall(layer), wind * .22f));
            m.SetFloat("_Count", Min(count, layer.rain ? MaxRainParticles : MaxWeatherParticles));
            m.SetFloat("_Opacity", Sat(share * 1.4f));
            m.SetFloat("_Phase", clock);
            m.SetFloat("_Daylight", daylight);
            ShapeLayer(layer, share);
            Graphics.DrawMesh(
                layer.rain ? rainMesh : weatherMesh,
                Matrix4x4.identity,
                m,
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
    }
}
