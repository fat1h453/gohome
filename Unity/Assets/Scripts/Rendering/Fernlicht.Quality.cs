using System.Collections.Generic;
using UnityEngine;

// Einfache Grafik für Tablets und Handys, in den Optionen unter Graphics ("Simple graphics").
//
// Auf Mobilgeräten ist sie von Haus aus an, auf dem PC aus. Sie ändert keine Werte im Debug-Menü, sondern begrenzt
// sie nur beim Zeichnen (siehe Reach). Die Shader Island und BiomeLens rechnen dann mit dem Schlüsselwort FERN_LITE:
// weniger Schattenabfragen, vier statt acht Lichter und kein clip(), das auf Tablet-Chips verdeckte Bildpunkte teuer
// macht. Zusätzlich läuft das Spiel auf Mobilgeräten in kleinerer Auflösung und schaltet bei Bedarf weiter herunter.
public sealed partial class Fernlicht
{
    // Grenzen der einfachen Grafik in Metern. Der Nebel verdeckt ohnehin fast alles jenseits von 60 bis 90 m
    const float LiteDetail = 26, // ab hier das Fernmodell
        LiteShadowModel = 9,
        LiteFlightDetail = 200, // volle Stufe aus der Luft
        LiteShadow = 26,
        LiteProps = 80,
        LiteGrass = 40,
        LiteLand = 150,
        LiteSky = 300,
        LiteDecor = 1, // Faktor auf die Sichtweite der Dekoration
        LiteDecorCount = 20,
        LiteWeather = .6f; // Anteil der Wetterteilchen

    const int PhoneHeight = 720, // Bildhöhe auf Mobilgeräten, solange nichts anderes gewählt ist
        PhoneLowest = 540; // so weit schaltet das Spiel von selbst herunter
    const float PhoneSlow = 26, // darunter gilt das Spiel als zu langsam (Bilder je Sekunde)
        PhoneWatch = 5; // so lange wird gemessen (s)

    static readonly int[] PhoneHeights = { 540, 640, 720, 800, 900, 1080, 1200, 1440 };

    const string ReflectionModeKey="fernlicht.screen.reflectionMode";
    bool planarMode;

    void ToggleReflectionMode()
    {
        planarMode=!planarMode;
        SaveEffects();
    }

    bool liteGraphics; // einfache Grafik
    bool screenAuto = true; // Mobilgerät: Auflösung selbst verringern, bis der Spieler eine wählt
    bool shadowTurn = true; // in diesem Bild wird das Schattenbild neu gezeichnet
    Vector4 shadowCentre; // Mittelpunkt des zuletzt gezeichneten Schattenbilds
    float watchTime; // Messung der Bildrate
    int watchFrames;

    /// <summary>Sichtweite oder Anzahl aus dem Debug-Menü, bei einfacher Grafik höchstens limit.</summary>
    float Reach(float value, float limit) => liteGraphics ? Min(value, limit) : value;

    /// <summary>Lädt die Wahl des Spielers. Läuft in LoadScreen.</summary>
    void LoadQuality()
    {
        liteGraphics =
            PlayerPrefs.GetInt("fernlicht.screen.lite", Application.isMobilePlatform ? 1 : 0) == 1;
        planarMode=PlayerPrefs.GetInt(ReflectionModeKey,0)==1;
        screenAuto = PlayerPrefs.GetInt("fernlicht.screen.auto", 1) == 1;
        for(int i=0;i<activeFx.Length;i++)
            activeFx[i]=PlayerPrefs.GetInt("fernlicht.screen."+effectNames[i],DefaultEffect(i)?1:0)==1;
        ApplyQuality();
    }


    const int NoiseFx=0, AoFx=1, SoftFx=2, ScatterFx=3, VolumeFx=4, BlurFx=5, GradeFx=6;
    static readonly string[] effectNames={"fx.Noise","fx.AO","fx.Soft","fx.Scatter","fx.Volume","fx.Blur","fx.Grade"};
    readonly bool[] activeFx=new bool[effectNames.Length];

    bool DefaultEffect(int i) => i==SoftFx || i==GradeFx ||
        (!Application.isMobilePlatform && i==NoiseFx);

    void ResetEffects()
    {
        planarMode=false;
        for(int i=0;i<activeFx.Length;i++) activeFx[i]=DefaultEffect(i);
        SaveEffects();
    }

    void SaveEffects()
    {
        PlayerPrefs.SetInt(ReflectionModeKey,planarMode?1:0);
        for(int i=0;i<activeFx.Length;i++)
            PlayerPrefs.SetInt("fernlicht.screen."+effectNames[i],activeFx[i]?1:0);
        PlayerPrefs.Save();
        ApplyEffects();
    }

    void ApplyEffects()
    {
        if (!planarMode && (seaLens!=null || System.Array.Exists(glass,lens=>lens!=null))) ReleaseReflections();
        Shader.SetGlobalVector("_FernSurface",new Vector4(activeFx[NoiseFx]?1:0,
            activeFx[AoFx]?1:0,activeFx[SoftFx]?1:0,activeFx[ScatterFx]?1:0));
        Shader.SetGlobalFloat("_FernVolume",activeFx[VolumeFx]?1:0);
        if (lensMaterial) lensMaterial.SetFloat("_FernGrade",activeFx[GradeFx]?1:0);
    }

    Quaternion lastFxRotation;
    Vector3 lastFxPosition;
    bool turnReady;
    int turnFrame;

    // Auf die Kamera begrenzt. Nach Pausen, Schnitten und Teleports keine alte Richtung übernehmen.
    void UpdateTurnBlur(bool allowed)
    {
        if (!lensMaterial) return;
        Transform eye=viewCamera.transform;
        bool enabledNow=allowed && activeFx[BlurFx] && menuSeen<=0;
        Vector2 drift=Vector2.zero;
        if (enabledNow && turnReady && Time.frameCount==turnFrame+1 &&
            Time.unscaledDeltaTime<.1f && (eye.position-lastFxPosition).sqrMagnitude<16 &&
            Quaternion.Angle(eye.rotation,lastFxRotation)<28)
        {
            Vector3 old=Quaternion.Inverse(eye.rotation)*(lastFxRotation*Vector3.forward);
            float scale=.5f/Mathf.Tan(viewCamera.fieldOfView*Mathf.Deg2Rad*.5f);
            float shutter=Mathf.Min(.55f,.006f/Mathf.Max(.001f,Time.unscaledDeltaTime));
            drift=Vector2.ClampMagnitude(new Vector2(old.x,old.y)*scale*shutter,.018f);
            drift.x/=Max(.1f,viewCamera.aspect);
        }
        lensMaterial.SetVector("_FernTurn",new Vector4(drift.x,drift.y,0,0));
        lastFxRotation=eye.rotation;
        lastFxPosition=eye.position;
        turnFrame=Time.frameCount;
        turnReady=enabledNow;
    }

    void KeepQuality()
    {
        PlayerPrefs.SetInt("fernlicht.screen.lite", liteGraphics ? 1 : 0);
        PlayerPrefs.SetInt("fernlicht.screen.auto", screenAuto ? 1 : 0);
        PlayerPrefs.Save();
        ApplyQuality();
    }

    void SwitchQuality()
    {
        liteGraphics = !liteGraphics;
        KeepQuality();
    }

    /// <summary>Stellt Shader und Schattenbild um.</summary>
    void ApplyQuality()
    {
        ApplyEffects();
        if (liteGraphics)
            Shader.EnableKeyword("FERN_LITE");
        else
            Shader.DisableKeyword("FERN_LITE");
        shadowTurn = false; // das nächste Bild zeichnet das Schattenbild auf jeden Fall
        int size = liteGraphics ? 1024 : 2048;
        if (!shadowMap || shadowMap.width == size)
            return;
        shadowMap.Release();
        shadowMap.width = shadowMap.height = size;
        shadowMap.Create();
    }

    /// <summary>
    /// Beginnt das Schattenbild. Bei einfacher Grafik entsteht es nur in jedem zweiten Bild neu. Es ist an die Welt
    /// gebunden und viel größer als der sichtbare Schatten, deshalb fällt das beim Laufen nicht auf.
    /// </summary>
    void BeginShadows(Vector4 centre)
    {
        // Ein Moduswechsel kann den GPU-Inhalt vor Ablauf der Wartezeit verwerfen.
        // Auch im Sparmodus muss genau dieses Bild bereits neue Schatten bekommen.
        if (!shadowMap.IsCreated())
        {
            shadowMap.Create();
            shadowTurn = false;
        }
        // Nach einem Sprung an einen anderen Ort passt das alte Schattenbild nicht mehr
        bool moved = Max(Abs(centre.x - shadowCentre.x), Abs(centre.y - shadowCentre.y)) > 2;
        shadowTurn = !liteGraphics || !shadowTurn || moved;
        depthPass.Clear();
        if (!shadowTurn)
            return;
        shadowCentre = centre;
        depthPass.SetRenderTarget(shadowMap);
        depthPass.ClearRenderTarget(true, true, Color.black);
        caster.SetVector(Centre, centre);
        caster.SetFloat("_Phase", clock);
    }

    /// <summary>
    /// Zeichnet das Schattenbild und stellt danach das vorherige Ziel wieder her. Ohne das Zurückstellen bleibt das
    /// Schattenbild das aktive Ziel. Läuft das Spiel in einer anderen Auflösung als der Bildschirm, zeichnet Unity über
    /// ein Zwischenbild und kann das noch aktive Schattenbild mit der Himmelsfarbe löschen. Rot .58 liest der Shader als
    /// 30 m hohes Dach über allem: Das ganze Bild liegt dann gleichmäßig im Schatten, dunkel und ohne sichtbare Schatten.
    /// </summary>
    void PaintShadows()
    {
        RenderTexture before = RenderTexture.active;
        try
        {
            Graphics.ExecuteCommandBuffer(depthPass);
        }
        finally
        {
            // Auch den nativen Zielwechsel erzwingen, falls Unity noch das alte Ziel meldet.
            Graphics.SetRenderTarget(null);
            if (before && before != shadowMap && before.IsCreated())
                Graphics.SetRenderTarget(before);
        }
        if (shadowProbe)
        {
            shadowProbe = false;
            ProbeShadows();
        }
    }

    bool shadowProbe; // Knopf "Measure shadows" auf der Debug-Seite Menus
    string shadowReport = "";

    /// <summary>
    /// Liest das Schattenbild an 8 × 8 Stellen zurück und meldet, wie viel davon höher als 25 m steht. So hoch reicht
    /// fast nichts: Ein Wert nahe 100 % heißt, das Schattenbild ist überschrieben und alles liegt im Dunkeln.
    /// </summary>
    void ProbeShadows()
    {
        if (!shadowMap || !shadowMap.IsCreated())
        {
            shadowReport = "Shadow map missing";
            return;
        }
        const int n = 8;
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = shadowMap;
        var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
        int tall = 0,
            empty = 0;
        for (int i = 0; i < n * n; i++)
        {
            pixel.ReadPixels(
                new Rect((i % n + .5f) / n * shadowMap.width, (i / n + .5f) / n * shadowMap.height, 1, 1),
                0,
                0,
                false
            );
            Color texel = pixel.GetPixel(0, 0);
            float high = texel.r * 80 + texel.g * .3137f - 16;
            if (high > 25)
                tall++;
            else if (high < -15.9f)
                empty++;
        }
        RenderTexture.active = before;
        Discard(pixel);
        shadowReport =
            $"Shadow map {shadowMap.width}: {tall * 100 / (n * n)} % covered, {empty * 100 / (n * n)} % empty, screen {Screen.width}x{Screen.height}";
    }

    /// <summary>Auflösungen für Mobilgeräte: der Bildschirm und kleinere Größen im selben Seitenverhältnis, quer.</summary>
    static List<Vector2Int> PhoneModes(Vector2Int native)
    {
        int wide = Mathf.Max(native.x, native.y),
            high = Mathf.Min(native.x, native.y);
        var list = new List<Vector2Int>();
        foreach (int height in PhoneHeights)
            if (height < high)
                list.Add(new Vector2Int(Mathf.RoundToInt(height * .5f * wide / high) * 2, height));
        if (high > 0)
            list.Add(new Vector2Int(wide, high));
        return list;
    }

    /// <summary>Vorgabe für Mobilgeräte: die größte Auflösung bis PhoneHeight, sonst die kleinste.</summary>
    static Vector2Int PhoneMode(List<Vector2Int> modes)
    {
        Vector2Int best = modes.Count > 0 ? modes[0] : Vector2Int.zero;
        foreach (Vector2Int mode in modes)
            if (mode.y <= PhoneHeight)
                best = mode;
        return best;
    }

    /// <summary>Nächstkleinere Auflösung, wenn das Spiel zu langsam läuft. Sonst bleibt es bei now.</summary>
    static Vector2Int SlowerMode(List<Vector2Int> modes, Vector2Int now, float rate, int limit)
    {
        float wanted = limit > 0 ? Mathf.Min(PhoneSlow, limit * .85f) : PhoneSlow;
        int at = modes.IndexOf(now);
        return rate < wanted && at > 0 && modes[at - 1].y >= PhoneLowest ? modes[at - 1] : now;
    }

    /// <summary>Misst auf Mobilgeräten die Bildrate im laufenden Spiel und verringert bei Bedarf die Auflösung.</summary>
    void WatchSpeed(float dt)
    {
        if (!Application.isMobilePlatform || !screenAuto)
            return;
        // Einzelne lange Bilder, etwa beim Laden, sagen nichts über das Tempo
        if (state != StatePlaying || dt > .5f)
        {
            watchTime = watchFrames = 0;
            return;
        }
        watchTime += dt;
        watchFrames++;
        if (watchTime < PhoneWatch)
            return;
        Vector2Int next = SlowerMode(screenModes, screenMode, watchFrames / watchTime, frameLimit);
        watchTime = watchFrames = 0;
        if (next == screenMode)
            return;
        screenMode = screenDraft = next;
        KeepScreen(true);
    }

    /// <summary>
    /// Bildpunkte des Bildschirms je Bildpunkt des Spiels. Berührungen kommen in der Auflösung des Spiels an, die
    /// Kamera soll sich aber bei jeder Auflösung gleich schnell drehen.
    /// </summary>
    static float TouchScale() =>
        Mathf.Min(Display.main.systemWidth, Display.main.systemHeight)
        / Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));

    /// <summary>Was Put über ein Modell wissen muss. Einmal je Name bestimmt, weil Textvergleiche je Bild teuer sind.</summary>
    class Trait
    {
        public bool kit; // Questmodell mit eigenem Material
        public bool head; // Kopf und Jacke der Figur
        public bool hair;
        public bool orb; // Anzeige am Rücken und Teile am Kopf, Material 9
        public bool gauge; // Anzeige am Körper, Material 11
        public bool star; // Respawnkanister
        public bool shadow;
        public bool land;
        public bool wide; // großes Bauteil, dessen Ursprung weit weg liegen kann
        public int plain; // Material außerhalb von Figur und Tieren
    }

    readonly Dictionary<string, Trait> traits = new Dictionary<string, Trait>();

    Trait TraitOf(string id)
    {
        if (traits.TryGetValue(id, out Trait trait))
            return trait;
        bool Starts(string text) => id.StartsWith(text, System.StringComparison.Ordinal);
        return traits[id] = new Trait
        {
            kit = Starts("kit"),
            head =
                Starts("face")
                || Starts("scar")
                || Starts("grime")
                || Starts("locks")
                || Starts("new")
                || Starts("touch")
                || Starts("pinch")
                || Starts("jacket")
                || id == "phones"
                || id == "polarHood"
                || id == "trailCap",
            hair = id == "hairShort" || id == "hairLong" || id == "hairCurly",
            orb = id == "exo" || id == "opticVisor" || id == "earHeadset",
            gauge = id == "harness0" || id == "harness1" || id == "chestCO2",
            star = Starts("star"),
            shadow = CastsShadow(id),
            land = Starts("land"),
            wide = Starts("arenaTrack") || Starts("arenaStand") || Starts("arenaGate"),
            plain =
                id == "sky" ? 1
                : id == "sea" || id == "seaGlobe" ? 2
                : IsPlant(id) ? 3
                : 0,
        };
    }
}
