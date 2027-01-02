using UnityEngine;

// Bilder des Vorspanns: Weltraumbahnhof, Wolken, Überschallkegel, Erde und Zielplanet, Jäger, Mutterschiff, Geschosse,
// Explosionen, Brand und Wiedereintritt. Zeiten und Bahnen stehen in Story/Fernlicht.SpaceFlight.cs, Modelle:
// SpaceportModels.bytes aus Blender/build_spaceport.py. Alles folgt allein aus launchTime.
public sealed partial class Fernlicht
{
    /// <summary>Figureneditor und Flug bis zur Absturzwelt. Dort gilt das Tageslicht des Bahnhofs statt das der Welt.</summary>
    bool AtPort => characterEditorOpen;

    Vector3 portAt; // Startplatz unter dem Roboter im Bild des Editors
    bool flightLanding; // der Anflug wird gerade in der Absturzwelt gezeichnet
    bool cameByFlight; // die Absturzsequenz schließt an den Flug an, ohne Überspringen
    Material portEarth,
        portClouds;
    MaterialPropertyBlock ballBlock,
        alwaysGlow;

    const float PortFloor = -6,
        PadDrop = -1.22f; // die Beine des schwebenden Roboters reichen bis 1,03 m unter den Kabinenboden

    static readonly (string id, Vector3 at, float turn)[] PortPieces =
    {
        ("portLand", new Vector3(0, PortFloor, 0), 0),
        ("portField", new Vector3(0, PortFloor, 0), 0),
        ("portTower", new Vector3(58, PortFloor, 134), 0),
        ("portHangar", new Vector3(74, PortFloor, 158), -90),
        ("portHangar", new Vector3(74, PortFloor, 190), -90),
        ("portHangar", new Vector3(74, PortFloor, 222), -90),
        ("portGantry", new Vector3(-40, PortFloor, 140), 0),
        ("portRocket", new Vector3(-40, PortFloor + 2.4f, 140), 0),
        ("portGantry", new Vector3(-100, PortFloor, 60), 0),
        ("portDishBase", new Vector3(62, PortFloor, 90), 0),
        ("portDishBase", new Vector3(-72, PortFloor, 200), 0),
        ("portTanks", new Vector3(-66, PortFloor, 104), 0),
        ("portTanks", new Vector3(78, PortFloor, 84), 90),
        ("portApproach", new Vector3(22, PortFloor, -150), 0),
        ("portApproach", new Vector3(22, PortFloor, -162), 0),
        ("portApproach", new Vector3(22, PortFloor, -174), 0),
        ("portApproach", new Vector3(22, PortFloor, -186), 0),
        ("portApproach", new Vector3(22, PortFloor, -198), 0),
    };

    /// <summary>Anteil Weltraum im Himmel: 0 blauer Tag, 1 schwarz mit Sternen.</summary>
    float SpacePart(float t) =>
        t < 0 ? 0
        : Smooth01(Sat((t - FlightClouds - .1f) / Max(.1f, FlightSpace - FlightClouds)))
            * (1 - Smooth01(Sat((t - FlightDive - .4f) / Max(.1f, FlightLands - .5f - FlightDive))));

    /// <summary>Helligkeit des Tages am Bahnhof für den Bildeffekt, in der Nahaufnahme und im All neutral.</summary>
    float PortSun => AtPort ? (1 - SpacePart(launchTime)) * (1 - portraitDash) : 0;

    /// <summary>Dunst über dem Bahnhof, im All keiner.</summary>
    float PortFog => .0026f * (1 - SpacePart(launchTime));

    /// <summary>
    /// Nach dem Flug ist die Luft der Absturzwelt erst klar und wird dann so dicht wie im Spiel. Sonst wäre das Flugzeug
    /// beim Übergang kaum zu sehen.
    /// </summary>
    float ArrivalFog =>
        flightLanding || cameByFlight && state == StateCrash ? Lerp(.22f, 1, Smooth01(Sat((sceneTime + .6f) / 3.6f))) : 1;

    /// <summary>Sichtweiten der Kamera und Lichter für den Bahnhof und den Flug, nach Illuminate aufzurufen.</summary>
    void EnterPort()
    {
        viewCamera.nearClipPlane = portraitDash > .01f || editorOptionsBackdrop ? .06f : .2f;
        viewCamera.farClipPlane = 3400;
        // Lampen, Funkmast und Iglu der Absturzwelt stehen zufällig am selben Ort
        foreach (Thing lamp in localLights)
            (lamp.r, lamp.s) = (1e9f, 0);
        Shader.SetGlobalFloat("_IglooGlow", 0);
        Shader.SetGlobalFloat("_MastGlow", 0);
        Shader.SetGlobalFloat("_Indoors", 0);
        Shader.SetGlobalFloat("_CloudBank", 0);
        Shader.SetGlobalFloat("_Space", SpacePart(launchTime));
        Shader.SetGlobalFloat("_SpaceStars", cfg.introStars);
        Shader.SetGlobalFloat("_StarDensity", cfg.starDensity);
        Shader.SetGlobalFloat("_OrbitSeed", OrbitSeed % 4096);
    }

    /// <summary>Nimmt zurück, was EnterPort für alle Shader gesetzt hat. Vor jedem Bild der Spielwelt.</summary>
    void LeavePort()
    {
        viewCamera.nearClipPlane = .06f;
        Shader.SetGlobalFloat("_Space", 0);
        Shader.SetGlobalFloat("_CloudBank", flightLanding ? CloudBank(launchTime) * Sat(cfg.introVeil) : 0);
    }

    /// <summary>Ein Teil, das immer leuchtet, egal wie weit die Spielfigur weg ist.</summary>
    void FlightPiece(string id, Matrix4x4 pose)
    {
        MaterialPropertyBlock before = forcedGlow;
        if (alwaysGlow == null)
        {
            alwaysGlow = new MaterialPropertyBlock();
            alwaysGlow.SetFloat("_GlowRange", 0);
        }
        forcedGlow = alwaysGlow;
        BotPiece(id, pose);
        forcedGlow = before;
    }

    void FlightPiece(string id, Vector3 at, Quaternion turn, float size) =>
        FlightPiece(id, Matrix4x4.TRS(at, turn, Vector3.one * size));

    // ---------------------------------------------------------------- Bahnhof und Himmel

    void DrawPort()
    {
        if (launchTime > FlightClouds)
            return;
        FlightPiece("portPad", Matrix4x4.Translate(portAt + Vector3.up * PadDrop));
        foreach (var (id, at, turn) in PortPieces)
            FlightPiece(id, portAt + at, Quaternion.Euler(0, turn, 0), 1);
        // Lauflicht der Bahn, ohne Blitze leuchten beide Reihen ruhig
        float beat = Mathf.Repeat(botClock * .8f, 1);
        var field = portAt + Vector3.up * PortFloor;
        if (!flashes || beat < .5f)
            FlightPiece("portLampsA", field, Quaternion.identity, 1);
        if (!flashes || beat >= .5f)
            FlightPiece("portLampsB", field, Quaternion.identity, 1);
        FlightPiece("portDish", portAt + new Vector3(62, 3, 90), Quaternion.Euler(0, 200 + 40 * Sin(botClock * .13f), 0), 1);
        FlightPiece("portDish", portAt + new Vector3(-72, 3, 200), Quaternion.Euler(0, 150 - 50 * Sin(botClock * .1f + 1), 0), 1);
        float blink = Sq(Sq(Max(0, Cos(botClock * 2.1f))));
        DrawGlow(portAt + new Vector3(58, 30.7f, 134), 3 + 3 * blink, .5f + .5f * blink, new Color(1, .25f, .12f));
        DrawGlow(portAt + new Vector3(-50, 32.7f, 140), 3 + 3 * blink, .5f + .5f * blink, new Color(1, .25f, .12f));
        // Dampf unter der startbereiten Rakete
        for (int i = 0; i < 7; i++)
        {
            float age = Mathf.Repeat(botClock * .22f + i / 7f, 1),
                side = i * 2.4f;
            Obj("smokePuff", portAt.x - 40 + (3 + 9 * age) * Sin(side), PortFloor + 2 + 2.5f * age, 140 + (3 + 9 * age) * Cos(side), side, 2.6f * Sin(age * 3.14159f));
        }
    }

    /// <summary>Wolken am Weg nach oben und die Wolkendecke, hinter der die Erde zur Kugel wird.</summary>
    void DrawClimbClouds(float t)
    {
        if (t > FlightSpace + .5f)
            return;
        int count = Whole(30 * cfg.introClouds);
        for (int i = 0; i < count; i++)
        {
            float mark = Lerp(BotDocked + .22f * (FlightSpace - BotDocked), FlightClouds + .15f * (FlightSpace - BotDocked), (i + Scatter(i)) / count),
                side = i * 2.4f,
                away = 34 + 95 * Scatter(i + 40);
            Vector3 at = portAt + shipTrack.Point(mark, 0) + new Vector3(away * Sin(side), 16 * Jitter(i + 7), away * Cos(side));
            string id = (i % 4) switch { 0 => "skyPuffA", 1 => "skyPuffB", 2 => "skyPuffC", _ => "skyPuffD" };
            FlightPiece(id, at, Quaternion.Euler(0, 70 * i, 0), 1.3f + 1.7f * Scatter(i + 80));
        }
        float since = t - FlightClouds;
        if (since > -2.2f && since < 2.6f)
            FlightPiece("cloudDeck", portAt + shipTrack.Point(FlightClouds, 0) + Vector3.up * 6, Quaternion.identity, 1.6f);
    }

    /// <summary>Kugel am Himmel, die hinter allem anderen liegt. half: halber Sehwinkel in Grad.</summary>
    void SkyBall(string id, Vector3 way, float half, float haze, Quaternion turn, Material material, Color? tint = null)
    {
        if (!meshes.TryGetValue(id, out Mesh mesh) || half <= .1f)
            return;
        const float far = 60;
        ballBlock ??= new MaterialPropertyBlock();
        bool globe = id == "earth" && (material == portLanding ? landingAtlas : orbitAtlas);
        ballBlock.SetVector("_AtlasControl", new Vector4(globe ? (material == portLanding ? 1 : cfg.earthDetail) : 0,
            2 - cfg.atlasLevel, cfg.orbitSharp, id == "saturnRings" ? 1 : material == landingClouds ? -1 : 0));
        ballBlock.SetFloat("_SkyAir", Sat(haze));
        ballBlock.SetVector("_SkySun", new Vector4(-.42f, .76f, .48f, 0));
        ballBlock.SetFloat("_SkyGlow", 1.05f);
        ballBlock.SetColor("_SkyTint", tint ?? Color.white);
        ballBlock.SetFloat("_SkyDepth", .5f * far / viewCamera.farClipPlane);
        Graphics.DrawMesh(
            mesh,
            Matrix4x4.TRS(viewCamera.transform.position + way.normalized * far, turn, Vector3.one * (far * Sin(half * Mathf.Deg2Rad))),
            material,
            0,
            viewCamera,
            0,
            ballBlock,
            false,
            false
        );
    }

    int orbitSeed;
    int OrbitSeed => cfg.orbitSeed > 0 ? Whole(cfg.orbitSeed) : orbitSeed;
    Texture2D orbitAtlas, landingAtlas;
    Material portLanding, landingClouds;
    Material orbitBall, orbitRock, orbitTrail;

    void PrepareOrbit()
    {
        if (orbitBall) return;
        orbitBall = SkyMaterial(1003, false, true, false);
        orbitRock = SkyMaterial(1004, false, false, false);
        orbitTrail = SkyMaterial(1004, false, false, true);
        portLanding = SkyMaterial(1007, false, true, false);
        landingClouds = SkyMaterial(1008, false, true, true);
        orbitAtlas = LoadGlobe("EarthAtlas",portEarth);
        landingAtlas = LoadGlobe("LandingAtlas",portLanding);
    }

    static Texture2D LoadGlobe(string id,Material mat)
    {
        var data=Resources.Load<TextAsset>(id);
        if (!data) { Debug.LogError(id+" fehlt"); return null; }
        var texture=new Texture2D(4096,2048,TextureFormat.RGB24,true,true) {
            wrapModeU=TextureWrapMode.Repeat, wrapModeV=TextureWrapMode.Clamp,
            filterMode=FilterMode.Trilinear, anisoLevel=4
        };
        // Der Atlas enthält nur die Basisstufe. Apply erzeugt die übrigen Mipmaps.
        texture.SetPixelData(data.GetData<byte>(), 0);
        texture.Apply(true,true);
        Resources.UnloadAsset(data);
        mat.SetTexture("_OrbitAtlas",texture);
        return texture;
    }

    // Feste Richtungen pro Start, unabhängig vom Weltgenerator und der Kameradrehung.
    void DrawOrbit(float t)
    {
        PrepareOrbit();
        float size = cfg.orbitSize * SpacePart(t);
        if (size < .01f) return;
        float age = (t - FlightSpace) * (mild ? .24f : 1);
        for (int group = 0; group < 7; group++)
        {
            int amount = Whole(group switch {
                0 => cfg.saturnCount, 1 => cfg.marsCount, 2 => cfg.venusCount,
                3 => cfg.moonCount, 4 => cfg.orbitPlanetCount, 5 => cfg.cometCount, _ => cfg.junkCount
            });
            for (int j = 0; j < amount; j++)
            {
                int seed = OrbitSeed + group * 853 + j * 31;
                float bearing = group switch { 0 => 114, 1 => 70, 2 => 17, 3 => 203, _ => 146 + j * 57 };
                bearing += j * 137.5f + Jitter(seed) * 9;
                float height = -6 + 8 * Jitter(seed + 1);
                string id = group switch { 0 => "saturn", 1 => "mars", 2 => "venus", 3 => "moon", _ => "venus" };
                float radius = size * (group == 0 ? 4.3f : group < 3 ? 3.2f : 1.6f) * (1 + .26f * Jitter(seed + 2));
                Quaternion spin = Quaternion.Euler(22, 8 * age, -17);
                if (group < 5)
                {
                    Vector3 way = SkyWay(bearing, height);
                    Color tint = group == 4 ? Color.HSVToRGB(Scatter(seed + 4), .65f, 1) : Color.white;
                    SkyBall(id, way, radius, 0, spin, orbitBall, tint);
                    if (group == 0) SkyBall("saturnRings", way, radius, 0, spin, orbitRock);
                    continue;
                }
                bool comet = group == 5;
                bearing = 118 + j * 61 + Jitter(seed) * 14 - age * (comet ? 7 : 2);
                height = -10 + 16 * Jitter(seed + 5);
                Vector3 ray = SkyWay(bearing, height);
                Vector3 course = (SkyWay(bearing - 1, height) - ray).normalized;
                Quaternion face = Quaternion.LookRotation(course);
                float r = radius * (comet ? .43f : .76f);
                if (comet)
                    SkyBall("skyTrail", ray - course * (.012f * r), r * 7, 0, face, orbitTrail);
                SkyBall(comet ? "comet" : j % 2 == 0 ? "skyFragment" : "skyTurbine",
                    ray, r, 0, comet ? face : Quaternion.Euler(35 * age, j * 47, age * 28), orbitRock);
            }
        }
    }

    float BiomeRadius => 55f * cfg.introBioSize;
    // Weltkoordinaten, unabhaengig vom Bildausschnitt des Roboter-Editors.
    Vector3 BiomeCenter
    {
        get
        {
            Vector3 point = new Vector3(cfg.biomeFixedX, cfg.biomeFixedY, cfg.biomeFixedZ);
            // Feste H�lle der Roboterbahn bis zum Beginn des Landeanflugs.
            // Nie das aktuelle Kamerabild oder die aktuelle Flugzeit einbeziehen.
            Vector3 nearest = new Vector3(Mathf.Clamp(point.x,-40,60),
                Mathf.Clamp(point.y,-30,680),Mathf.Clamp(point.z,-505,80));
            float clearance = cfg.biomeSafe + BiomeRadius;
            Vector3 delta = point-nearest;
            if (delta.sqrMagnitude >= clearance*clearance) return point;
            if (delta.sqrMagnitude < .001f)
                return new Vector3(point.x,point.y,-505-clearance);
            return nearest+delta.normalized*clearance;
        }
    }

    void DrawFlightSky(float t)
    {
        ReadyHeaven();
        if (!portEarth)
        {
            // Die Kugeln überdecken einander: erst die ferne Erde, dann der nahe Planet
            portEarth = SkyMaterial(1005, false, true, false);
            portClouds = SkyMaterial(1006, false, true, true);
        }
        if (t < FlightClouds)
        {
            if (t >= 0) PrepareOrbit();
            return;
        }
        DrawOrbit(t);
        Vector3 way = Quaternion.Euler(cfg.introEarthPitch, cfg.introEarthYaw, 0) * earthTrack.Point(t, 0);
        float half = cfg.introEarthSize * earthTrack.At(t, 3),
            haze = earthTrack.At(t, 4);
        float rate = cfg.introPlanetSpin;
        Quaternion spin = Quaternion.Euler(64, 0, 14) * Quaternion.Euler(0, 40 + .9f * rate * t, 0);
        if (t < FlightDive)
        {
            SkyBall("earth", way, half, haze, spin, portEarth);
            SkyBall("earthClouds", way, half, haze, spin * Quaternion.Euler(0, .4f * rate * t, 0), portClouds);
        }
        if (t < FlightReveal) return;
        // SkyBall projects a sphere onto the sky layer. Only translation changes
        // the sightline. Never clamp the planet to the camera's field of view.
        way = BiomeCenter - viewCamera.transform.position;
        half = Mathf.Asin(Mathf.Clamp(BiomeRadius / Max(.01f,way.magnitude),0,.9999f))*Mathf.Rad2Deg;
        haze = .95f * Smooth01(Sat((t-FlightDive)/Max(.1f,FlightLands-FlightDive)));
        spin = Quaternion.Euler(0,0,-8);
        if (!landingAtlas) return;
        SkyBall("earth", way, half, haze, spin, portLanding);
        SkyBall("earthClouds", way, half, haze, spin*Quaternion.Euler(0,90+rate*t,0),landingClouds);
    }

    // ---------------------------------------------------------------- Flug

    /// <summary>Alles am und um das Flugzeug ab dem Start.</summary>
    void DrawFlight(Matrix4x4 ship, Matrix4x4 root)
    {
        float t = launchTime;
        Vector3 at = ship.GetColumn(3);
        DrawClimbClouds(t);
        DrawPlaneFlight(ship, t);
        DrawBoom(ship, t);
        DrawStarDust(at, t);
        if (t >= FlightFight)
        {
            DrawBattle(at, t, ShieldPoint(root));
            DrawBurning(ship, t);
            DrawSacrifice(at, root, t);
        }
        DrawReentry(ship, t);
    }

    // Unverformte Punkte behalten. Änderungen an P sind reversibel und verursachen
    // im normalen Flug keine Mesh-Uploads. Das Wrack benutzt weiterhin "plane".
    sealed class DeckSource
    {
        public Vector3[] points;
        public Color32[] pigment;
        public Color[] localMean;
        public Vector4 last;
        public float stretch;
    }

    readonly DeckSource[] decks = { new DeckSource(), new DeckSource() };

    string FitFlightDeck()
    {
        int level = cfg.deckDetail >= .5f ? 1 : 0;
        string id = level == 1 ? "flightHull" : "flightSimple";
        if (!meshes.TryGetValue(id, out Mesh mesh))
            return "planeWhole";
        DeckSource source = decks[level];
        Vector4 key = new Vector4(DeckDepth, DeckFront, cfg.deckSize, cfg.deckSharp);
        if (source.points != null && source.last == key && source.stretch == BotStretch)
            return id;
        source.points ??= mesh.vertices;
        source.pigment ??= mesh.colors32;
        if (source.localMean == null)
        {
            // Nachbarschaft einmal pro Modell aufbauen. Detailkontrast über die
            // Differenz zum Mittel der angrenzenden Dreiecke steuern.
            int[] indices = mesh.triangles;
            var count = new int[source.points.Length];
            source.localMean = new Color[count.Length];
            for (int j = 0; j < indices.Length; j += 3)
                for (int corner = 0; corner < 3; corner++)
                {
                    int v = indices[j + corner];
                    source.localMean[v] += (Color)source.pigment[indices[j + (corner + 1) % 3]];
                    source.localMean[v] += (Color)source.pigment[indices[j + (corner + 2) % 3]];
                    count[v] += 2;
                }
            for (int j = 0; j < count.Length; j++)
                source.localMean[j] = count[j] == 0 ? (Color)source.pigment[j] : source.localMean[j] / count[j];
        }
        source.last = key;
        source.stretch = BotStretch;
        var points = (Vector3[])source.points.Clone();
        var colors = (Color32[])source.pigment.Clone();
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 v = points[i];
            float x = v.x / cfg.deckSize;
            float z = (v.z - BotDock.z - DeckFront + BotMiddle) / BotStretch - BotMiddle;
            // Die Mulde folgt dem runden Querschnitt der geschlossenen Kapsel.
            float r = Sqrt(x * x + z * z * .68f);
            if (v.y > 0 && r < 1.65f)
            {
                float floor = BotDock.y - DeckDepth - .18f + .24f * r * r;
                float rim = Smooth01(Sat((r - 1.32f) / .33f));
                points[i].y = Lerp(Min(v.y, floor), v.y, rim);
            }
            // Farbdetails sind im Projekt Vertexfarben, keine Textur mit Mipmaps.
            colors[i] = Color.LerpUnclamped(source.localMean[i], source.pigment[i], cfg.deckSharp);
        }
        mesh.vertices = points;
        mesh.colors32 = colors;
        mesh.RecalculateBounds();
        return id;
    }

    void DrawPlaneFlight(Matrix4x4 ship, float t)
    {
        FlightPiece(t < PlaneBreaks ? FitFlightDeck() : "plane", ship);
        float power = t < 0 ? .25f : Lerp(.25f, 1, Smooth01(Sat((t - FlightRolls + .3f) / .8f))) * (1 + .9f * LaunchPart(BotDocked, BotDocked + 1.4f) * (1 - LaunchPart(FlightSpace - 1, FlightSpace + 1))),
            broken = Smooth01(Sat((t - FlightDoom) / .7f));
        // Nach dem entscheidenden Treffer setzen die Triebwerke aus
        power *= 1 - broken * (.7f + .3f * Sat(Sin(t * 23) + Sin(t * 37)));
        if (power <= .02f)
            return;
        Quaternion turn = ship.rotation;
        foreach (Vector3 nozzle in botNozzles)
        {
            Vector3 at = ship.MultiplyPoint3x4(nozzle);
            float radius=Abs(nozzle.x)<1 ? .43f : .71f;
            DrawDrive(at,turn*Vector3.back,radius,3.8f*power*radius,Sat(power));
        }
    }

    /// <summary>Schallmauer: Der Dampfkegel wächst am Rumpf, dann platzt er als Ring auseinander.</summary>
    void DrawBoom(Matrix4x4 ship, float t)
    {
        float since = t - FlightBoom;
        if (since < -1.1f || since > 2.4f)
            return;
        Vector3 at = ship.GetColumn(3);
        if (!vapourRing)
            BuildVapour();
        float cone = since < 0 ? Smooth01(1 + since / 1.1f) : Sat(1 - since / .6f);
        if (cone > .01f)
        {
            float quiver = mild ? 0 : .04f * Sin(t * 47),
                size = .55f + .45f * cone + .9f * Sat(since * 2.5f) + quiver;
            for (int i = 0; i < 3; i++)
                DrawHolo(
                    HoloSpark,
                    vapourCone,
                    Matrix4x4.TRS(
                        ship.MultiplyPoint3x4(new Vector3(0, 0, 1.6f - 1.5f * i)),
                        ship.rotation * Quaternion.Euler(0, 0, (60 - 35 * i) * t),
                        new Vector3(size, size, size) * (1 - .14f * i)
                    ),
                    cone * (.62f - .14f * i),
                    Color.white
                );
        }
        if (since < 0)
            return;
        Matrix4x4 there = FlightShip(FlightBoom);
        Vector3 spot = portAt + (Vector3)there.GetColumn(3);
        for (int i = 0; i < 3; i++)
        {
            float age = since - .12f * i,
                k = Sat(age / (1.5f + .3f * i));
            if (age <= 0 || k >= 1)
                continue;
            // Die Druckwellen fliegen halb mit, damit man sie aufgehen sieht
            Vector3 centre = Vector3.Lerp(spot, at, .82f - .1f * i);
            float wide = 5 + (60 - 14 * i) * (1 - Sq(1 - k));
            DrawHolo(HoloSpark, vapourRing, Matrix4x4.TRS(centre, there.rotation, Vector3.one * wide), .95f * Sq(1 - k), Color.white);
        }
        if (since < .5f)
            DrawGlow(at, 26 * Sat(since * 12), (flashes ? .8f : .25f) * (1 - since / .5f), new Color(.8f, .93f, 1));
    }

    Mesh vapourCone, // Dampfkegel, öffnet sich nach hinten
        vapourRing; // Druckwelle, Radius 1

    /// <summary>Weiche, durchsichtige Formen für den Überschall. Die Deckkraft läuft über uv.x nach beiden Rändern aus.</summary>
    void BuildVapour()
    {
        Mesh Lathe(string name, int rows, System.Func<float, Vector2> profile, float streaks)
        {
            const int around = 96;
            var points = new Vector3[(rows + 1) * (around + 1)];
            var colors = new Color[points.Length];
            var uvs = new Vector2[points.Length];
            var triangles = new int[rows * around * 6];
            for (int i = 0, n = 0, m = 0; i <= rows; i++)
            for (int j = 0; j <= around; j++, n++)
            {
                float k = i / (float)rows,
                    a = j * 6.283185f / around;
                Vector2 p = profile(k); // Radius, z
                points[n] = new Vector3(p.x * Sin(a), p.x * Cos(a), p.y);
                uvs[n] = new Vector2(k, .8f);
                colors[n] = new Color(.86f, .94f, 1, 1 - streaks * Scatter(j % around * 7 + 3));
                if (i == rows || j == around)
                    continue;
                foreach (int corner in new[] { n, n + 1, n + around + 1, n + 1, n + around + 2, n + around + 1 })
                    triangles[m++] = corner;
            }
            Mesh mesh = HoloMesh(name);
            mesh.vertices = points;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
        vapourCone = Lathe("Vapour cone", 10, k => new Vector2(1.5f + 7.5f * Mathf.Pow(k, .8f), 1.4f - 5.4f * k * k), .55f);
        vapourRing = Lathe("Shock wave", 4, k => new Vector2(.8f + .2f * k, 0), .25f);
    }

    /// <summary>Sternenstaub zieht vorbei, sonst stünde das Flugzeug im All still.</summary>
    void DrawStarDust(Vector3 ship, float t)
    {
        float show = Smooth01(Sat((t - FlightSpace + 1.2f) / 2)) * (1 - Smooth01(Sat((t - FlightDive) / 1.2f)));
        int count = Whole(46 * cfg.introStreaks);
        if (show <= .01f)
            return;
        for (int i = 0; i < count; i++)
        {
            float speed = 38 + 34 * Scatter(i + 3),
                z = Mathf.Repeat(speed * t + 220 * Scatter(i), 220) - 130,
                side = i * 2.4f,
                away = 11 + 46 * Scatter(i + 60),
                size = show * Sat((z + 130) / 30) * Sat((90 - z) / 30);
            Vector3 at = ship + new Vector3(away * Sin(side), away * .7f * Cos(side), z);
            Bar("ionRay", at, at + Vector3.forward * (.4f + .05f * speed * size), .06f * size);
        }
    }

    /// <summary>Glühende Luft vor dem Bug, Funken und Flammen strömen nach hinten.</summary>
    void DrawReentry(Matrix4x4 ship, float t)
    {
        float hot = Smooth01(Sat((t - FlightDive + .7f) / 1.7f)) * (1 - Smooth01(Sat((t - FlightLands) / 1.1f)));
        if (hot <= .01f)
            return;
        Quaternion back = ship.rotation;
        Vector3 nose = ship.MultiplyPoint3x4(new Vector3(0, -.2f, 6.6f));
        float flicker = flashes ? 1 + .12f * Sin(t * 53) : 1;
        DrawGlow(nose, 11 * hot * flicker, .7f * hot, new Color(1, .42f, .1f));
        DrawGlow(nose, 5 * hot, .8f * hot, new Color(1, .85f, .5f));
        for (int i = 0; i < 12; i++)
        {
            float around = i * 2.4f,
                run = Mathf.Repeat(t * (1.9f + .5f * Scatter(i)) + Scatter(i + 9), 1),
                size = hot * Sin(run * 3.14159f);
            Vector3 at = ship.MultiplyPoint3x4(new Vector3((1.3f + 2.6f * run) * Sin(around), (1 + 1.3f * run) * Cos(around), 6.4f - 13 * run));
            FlightPiece("burnFlame", Matrix4x4.TRS(at, back, new Vector3(.7f, .7f, 1.7f) * size));
        }
    }

    // ---------------------------------------------------------------- Kampf

    /// <summary>Feuerball: platzt schnell auf und fällt zusammen, danach Glut, Trümmer und Rauch.</summary>
    void DrawBlast(Vector3 at, float since, float size, int seed, bool crash = false)
    {
        if (!crash) size *= cfg.introBlast;
        if (since < 0 || since > 2.6f || size <= 0)
            return;
        float ball = Sat(since / .1f) * (1 - Smooth01(Sat((since - .16f) / .6f)));
        if (ball > .01f)
        {
            FlightPiece("spaceBoom", at, Quaternion.Euler(60 * seed, 170 * since, 40 * seed), size * (1 + .5f * Sat(since * 2)) * ball);
            FlightPiece("spaceBoom", at, Quaternion.Euler(33 * seed, 90 - 200 * since, 0), size * .72f * (1 + .9f * Sat(since * 3)) * ball);
        }
        float flash = Max(0, 1 - since / .55f);
        if (flash > 0)
            DrawGlow(at, size * (5 + 5 * since), flash * (flashes ? 1 : .35f), new Color(1, .62f, .25f));
        float k = Sat(since / 2.6f);
        for (int i = 0; i < 9; i++)
        {
            var way = new Vector3(Jitter(seed * 17 + i), Jitter(seed * 13 + i + 50), Jitter(seed * 11 + i + 90));
            Vector3 spot = at + way * (size * (6 * (1 - Sq(1 - k)) + .8f));
            if (i < 5)
                FlightPiece(
                    "planeShard" + (char)('A' + i),
                    spot,
                    Quaternion.Euler(300 * since * way.x + 50 * i, 240 * since, 360 * since * way.z),
                    .3f * size * (1 - k)
                );
            else
                FlightPiece(i % 2 == 0 ? "burnSmokeB" : "burnSmokeC", at + way * (size * 1.6f * k), Quaternion.Euler(0, 90 * i, 40 * since), .75f * size * Sat(since * 3) * (1 - k));
        }
    }

    Vector3 ShieldPoint(Matrix4x4 root) =>
        root.MultiplyPoint3x4(new Vector3(0, BotMiddle, -1.32f));

    void DrawBattle(Vector3 ship, float t, Vector3 shield)
    {
        float b = t - FlightFight,
            length = FightLength;
        for (int i = 0; i < Foes; i++)
        {
            float falls = FoeFalls(i);
            if (b > falls + 2.6f || b < FoeEnters(i) - .4f)
                continue;
            if (b < falls + .06f && b < length + 4.5f)
            {
                var (at, turn) = FoePose(i, b);
                // Abdrehende Jäger flögen sonst beim Gruß groß durchs Bild
                if (t > FlightDoom && (ship + at - viewCamera.transform.position).sqrMagnitude < 400)
                    continue;
                FlightPiece("alienFighter", ship + at, turn, 1);
                Vector3 tail = ship + at + turn * new Vector3(0, .05f, -2.2f);
                DrawGlow(tail, 2.2f, .7f, new Color(.55f, 1, .25f));
                DrawFoeShots(i, b, ship);
            }
            else
                DrawBlast(ship + FoeAt(i, falls) + new Vector3(0, -1.5f, 5) * (b - falls), b - falls, 2.6f, i + 3);
        }
        DrawMother(b, ship, shield);
        DrawBotShots(t, b, ship);
        // Treffer am Flugzeug: das letzte Geschoss davor und der Einschlag
        for (int i = 0; i < HullHits.Length; i++)
        {
            float mark = HullHits[i] * length,
                since = b - mark;
            Vector3 spot = HullSpot(i, FlightFight + mark) - (Vector3)FlightShip(FlightFight + mark).GetColumn(3);
            if (since > -BoltFlight && since < 0)
            {
                Vector3 from = FoeAt(Kills + i % (Foes - Kills), mark - BoltFlight);
                DrawBolt(ship + from, ship + spot, 1 + since / BoltFlight, 1.3f);
            }
            if (since >= 0)
                DrawBlast(HullSpot(i, t) + portAt, since, .75f, 40 + i);
        }
        DrawBlast(shield, t - FlightDoom, 1.65f, 60);
        DrawBlast(portAt + FlightShip(t).MultiplyPoint3x4(new Vector3(-2.6f, .3f, -3)), t - FlightDoom - .55f, 2.2f, 61);
        // Abgerissene Teile bleiben zurück
        float lost = t - FlightDoom;
        if (lost > 0 && lost < 5)
            for (int i = 0; i < 5; i++)
            {
                Vector3 from = FlightShip(FlightDoom).MultiplyPoint3x4(new Vector3(3 * Jitter(i + 4), .5f, -2 + 2 * Jitter(i + 9))),
                    way = new Vector3(5 * Jitter(i + 21), 3 + 4 * Scatter(i + 22), 11 + 9 * Scatter(i + 23));
                FlightPiece("planeShard" + (char)('A' + i), portAt + from + way * lost, Quaternion.Euler(130 * lost * (i + 1), 90 * lost, 60 * i), Sat(5 - lost));
            }
    }

    /// <summary>Getroffene Stelle am Flugzeug zur Zeit t.</summary>
    Vector3 HullSpot(int hit, float t) =>
        FlightShip(t).MultiplyPoint3x4(new Vector3(4.2f * Jitter(hit * 5 + 2), .35f + .5f * Scatter(hit), 1 + 3.4f * Jitter(hit * 7 + 1)));

    /// <summary>Ort und Lage eines Jägers: Er fliegt in seine Richtung, legt sich in Kurven und nimmt das Flugzeug ins Visier.</summary>
    (Vector3 at, Quaternion turn) FoePose(int i, float b)
    {
        const float h = .05f;
        Vector3 at = FoeAt(i, b),
            before = FoeAt(i, b - h),
            after = FoeAt(i, b + h),
            speed = (after - before) / (2 * h) + new Vector3(0, 0, -20),
            bend = (after + before - 2 * at) / (h * h),
            aim = at.sqrMagnitude > 1 ? -at.normalized : Vector3.back,
            ahead = Vector3.Slerp(speed.normalized, aim, b > FightLength ? 0 : .45f + .35f * Sin(b * 1.1f + i));
        return (at, Quaternion.LookRotation(ahead, Vector3.up * 16 + Vector3.ClampMagnitude(bend, 24)));
    }

    /// <summary>Leuchtgeschoss zwischen zwei Punkten, k über 1 fliegt vorbei.</summary>
    void DrawBolt(Vector3 from, Vector3 to, float k, float size)
    {
        Vector3 at = Vector3.LerpUnclamped(from, to, k);
        FlightPiece("alienBolt", at, Quaternion.LookRotation(to - from), size);
        DrawGlow(at, 2.2f * size, .55f, new Color(.7f, 1, .2f));
    }

    void DrawFoeShots(int i, float b, Vector3 ship)
    {
        float first = FoeEnters(i) + 1.5f + .37f * i,
            gap = FoeShotGap;
        int last = Whole((b - first) / gap);
        for (int n = Mathf.Max(0, last - Whole(2 * BoltFlight / gap) - 1); n <= last; n++)
        {
            float fired = first + n * gap,
                k = (b - fired) / BoltFlight;
            if (k < 0 || k > 2.2f || fired > Min(FoeFalls(i), FightLength - CriticalTravel))
                continue;
            var (at, turn) = FoePose(i, fired);
            // Knapp daneben, die echten Treffer stehen in HullHits
            float side = i * 1.7f + n * 2.4f;
            var miss = new Vector3(6.5f * Sin(side), 2.5f + 2 * Cos(side), 4 * Jitter(i + n));
            DrawBolt(ship + at + turn * new Vector3(n % 2 == 0 ? 2.05f : -2.05f, -.1f, 3.75f), ship + miss, k, 1);
        }
    }

    void DrawMother(float b, Vector3 ship, Vector3 shield)
    {
        float size = cfg.introMother;
        float hit = BeamHits - FlightFight,
            since = b - hit;
                if (size <= .01f)
        {
            // Bei deaktiviertem Mutterschiff feuert der letzte überlebende Jäger.
            float progress=1+(b-FightLength)/.7f;
            if (progress>0 && progress<1)
                DrawBolt(ship+FoeAt(Foes-1,FightLength-.7f),shield,progress,2.3f);
            return;
        }
        if (b < .4f * FightLength || b > FlightBlown - FlightFight + 6) return;
        Vector3 at = ship + MotherAt(b);
        Quaternion turn = MotherTurn(at - ship, b);
        FlightPiece("alienMother", at, turn, size);
        FlightPiece("alienRing", at, turn * Quaternion.Euler(0, 0, 26 * b), size);
        // Das Maul lädt sich für den entscheidenden Schuss auf
        Vector3 mouth = at + turn * new Vector3(0, .8f, 21) * size;
        float ignition = b - FightLength + CriticalTravel;
        float charge = Smooth01(Sat(1 + ignition / 1.6f)) * (1 - Sat(ignition / .3f));
        // Für den zweiten, tödlichen Schuss lädt es erneut, bis der Strahl des Roboters dazwischenfährt
        if (since < 0)
            charge = Max(charge, Smooth01(Sat((b - FightLength - .5f) / Max(.3f, hit - FightLength - .5f))));
        if (since >= 0)
        {
            FlightPiece("alienMotherScar", at, turn, size);
            DrawBlast(mouth, since, 5 * size, 70);
            DrawBlast(mouth + turn * new Vector3(6, 2, -8) * size, since - .35f, 4 * size, 71);
            DrawBlast(at + turn * new Vector3(-9, -1, 2) * size, since - .8f, 4 * size, 72);
        }
        if (since < 0)
            DrawGlow(mouth, (6 + 22 * charge) * size, .45f + .55f * charge, new Color(.75f, 1, .2f));
        float k = CriticalProgress(b + FlightFight);
        if (k > 0 && k < 1)
        {
            DrawBolt(mouth, shield, k, 2.3f);
            for (int i = 1; i < 5; i++)
                DrawGlow(Vector3.Lerp(mouth, shield, k - .05f * i), 4 - .55f*i, .5f, new Color(.7f, 1, .2f));
        }
    }

    /// <summary>Lage des Mutterschiffs. off: Ort neben dem Flugzeug. Getroffen kippt es weg.</summary>
    Quaternion MotherTurn(Vector3 off, float b)
    {
        float thrown = Smooth01(Sat((b - (BeamHits - FlightFight)) / 2.5f));
        return Quaternion.LookRotation(-off) * Quaternion.Euler(-22 * thrown, 14 * thrown, 5 * Sin(b * .4f) + 40 * thrown);
    }

    /// <summary>Lage des Roboters neben dem Flugzeug im Augenblick eines Schusses.</summary>
    Vector3 ShotStart(float b, int side)
    {
        Matrix4x4 ship = FlightShip(FlightFight + b);
        Vector3 centre = ship.GetColumn(3);
        Matrix4x4 root = BotOnShip(ship);
        return BotMuzzle(root, root.inverse.MultiplyPoint3x4(centre + BotAims(b)), side) - centre;
    }

    void DrawBotShots(float t, float b, Vector3 ship)
    {
        float gap = BotShotGap;
        int last = Whole((b - BotShotFirst) / gap);
        for (int n = Mathf.Max(0, last - Whole((PulseFlight + .3f) / gap) - 1); n <= last; n++)
        {
            float fired = BotShotFirst + n * gap,
                since = b - fired,
                k = since / PulseFlight;
            if (since < 0 || fired >= FightLength - GuardLead)
                continue;
            int side = n % 2 == 0 ? 1 : -1;
            if (since < .12f)
            {
                Matrix4x4 now = BotOnShip(FlightShip(t));
                Vector3 centre = FlightShip(t).GetColumn(3);
                DrawGlow(portAt + BotMuzzle(now, now.inverse.MultiplyPoint3x4(centre + BotAims(b)), side), 2.4f, (1 - since / .12f) * (flashes ? 1 : .35f), new Color(.5f, 1, .95f));
            }
            var (foe, _) = BotTarget(fired);
            Vector3 from = ShotStart(fired, side),
                to = FoeAt(foe, fired + PulseFlight) + new Vector3(1.6f * Jitter(n), 1.2f * Jitter(n + 30), 0);
            if (k < 1)
            {
                Vector3 at = ship + Vector3.Lerp(from, to, k);
                FlightPiece("botPulse", at, Quaternion.LookRotation(to - from), 1.1f);
                DrawGlow(at, 2, .55f, new Color(.3f, 1, .95f));
            }
            else if (since < PulseFlight + .3f)
                DrawGlow(ship + FoeAt(foe, b), 5 * (since - PulseFlight) / .3f + 1.5f, .7f * (1 - (since - PulseFlight) / .3f), new Color(.4f, 1, .95f));
        }
        // Zu jedem Abschuss gehört eine Rakete, sie zieht im Bogen ins Ziel
        for (int i = 0; i < Kills; i++)
        {
            float k = 1 + (b - FoeFalls(i)) / RocketFlight;
            if (k < 0 || k >= 1)
                continue;
            int side = i % 2 == 0 ? 1 : -1;
            Vector3 from = ShotStart(FoeFalls(i) - RocketFlight, side),
                to = FoeAt(i, FoeFalls(i));
            Vector3 Path(float q) => Vector3.Lerp(from, to, q * (.35f + .65f * q)) + new Vector3(side * 2.4f, 3, 0) * Sin(q * 3.14159f);
            Vector3 at = Path(k);
            Quaternion course = Quaternion.LookRotation(Path(k + .02f) - at + Vector3.back * .001f);
            FlightPiece("botRocket", ship + at, course, 1.9f);
            FlightPiece("burnFlame", ship + at - course * Vector3.forward * .9f, course, .6f);
            DrawGlow(ship + at - course * Vector3.forward * .9f, 2.6f, .8f, new Color(1, .6f, .2f));
            for (int j = 1; j < 9; j++)
                if (k - .045f * j > 0)
                    FlightPiece("burnSmokeC", ship + Path(k - .045f * j), Quaternion.Euler(40 * j, 70 * j, 0), .16f + .045f * j);
        }
    }

    /// <summary>Brandstellen, Rauchfahne und verkohltes Blech.</summary>
    void DrawBurning(Matrix4x4 ship, float t)
    {
        float first = FlightFight + FirstBurn * FightLength,
            weak = Sat((t - first) / .4f),
            full = Sat((t - FlightDoom) / .5f),
            fire = cfg.introFire * Max(.45f * weak, full)
                // Während Gruß und Schuss züngelt es flacher, sonst verdeckte es den Roboter
                * (1 - .45f * Max(BotReared(t), Smooth01(Sat((t - FlightSalute) * 2)) * (1 - Smooth01(Sat((t - FlightBlown - cfg.introFail) * 2)))));
        if (weak <= 0)
            return;
        FlightPiece("planeBurn0", ship);
        if (t >= PlaneBreaks) // liegt auf dem geknickten Flügel des Wracks
            FlightPiece("planeBurn1", ship);
        for (int i = 0; i < WreckFires.Length; i++)
        {
            if (i != 2 && full <= 0)
                continue;
            Vector4 spot = WreckFires[i];
            Vector3 at = ship.MultiplyPoint3x4(spot);
            float size = spot.w * fire * (i == 2 ? 1 : full),
                lick = 1 + .25f * Sin(t * (17 + 3 * i)) + .12f * Sin(t * 41 + i);
            FlightPiece("burnFlame", Matrix4x4.TRS(at, ship.rotation, new Vector3(1.3f, 1.3f, 1.35f * lick) * size));
            DrawGlow(at, 4.2f * size, .55f, new Color(1, .5f, .15f));
        }
        // Rauch zieht entgegen der Flugrichtung ab
        int puffs = liteGraphics ? 12 : 22;
        for (int i = 0; i < puffs; i++)
        {
            float life = 1.5f,
                age = Mathf.Repeat(t + i * life / puffs, life);
            if (t - age < first)
                continue;
            Matrix4x4 then = FlightShip(t - age);
            Vector4 spot = WreckFires[full > 0 && i % 2 == 0 ? 0 : 2];
            Vector3 at = portAt + then.MultiplyPoint3x4(spot) - then.rotation * Vector3.forward * (22 * age) + new Vector3(Jitter(i), Jitter(i + 40), 0) * age;
            string id = i % 3 == 0 ? "burnSmokeA" : i % 3 == 1 ? "burnSmokeB" : "burnSmokeC";
            FlightPiece(id, at, Quaternion.Euler(60 * i, 80 * age, 30 * i), (.35f + 1.1f * age) * Max(.6f * weak, full) * cfg.introFire * Sat((life - age) * 2.5f));
        }
    }

    // ---------------------------------------------------------------- Übergabe an die Bruchlandung

    /// <summary>Letzte Sekunden vor der Bruchlandung, schon mit der echten Welt gezeichnet: Uhr negativ, sonst alles wie dort.</summary>
    void DrawFlightLanding(float aspect)
    {
        (int kept, float time) = (state, sceneTime);
        characterEditorOpen = false;
        state = StateCrash;
        sceneTime = CrashClock(launchTime);
        flightLanding = true;
        try
        {
            DrawWorldScene(aspect);
            DrawReentry(WreckPlace(1 - sceneTime / 3.55f), launchTime);
            // Fetzen der Wolkendecke ziehen nach oben weg und lösen sich auf, bevor die Bruchlandung übernimmt
            float since = launchTime - FlightLands,
                left = 1 - Smooth01(Sat(since / Max(.1f, .8f * (BotGone - FlightLands))));
            for (int i = 0; i < 16 && left > .01f; i++)
            {
                float side = i * 2.4f,
                    away = 26 + 60 * Scatter(i + 3);
                FlightPiece(
                    "skyPuff" + (char)('A' + i % 4),
                    new Vector3(-7 + away * Sin(side), 34 + 16 * Scatter(i + 20) + 22 * since, 38 + away * Cos(side)),
                    Quaternion.Euler(0, 70 * i, 0),
                    (1 + 1.2f * Scatter(i + 8)) * left
                );
            }
        }
        finally
        {
            flightLanding = false;
            characterEditorOpen = true;
            state = kept;
            sceneTime = time;
        }
    }

    /// <summary>Kamera des Anflugs in der Absturzwelt.</summary>
    void FlightLandingCamera()
    {
        Vector3 ship = CrashApproach(launchTime).at;
        var (eye, look, wide) = FlightView(launchTime, ship);
        AimFlight(eye - LandShift, look - LandShift, wide);
        Shader.SetGlobalFloat("_CloudNear", Vector3.Distance(eye, ship));
    }

    /// <summary>Setzt die Kamera samt Zittern.</summary>
    void AimFlight(Vector3 eye, Vector3 look, float wide)
    {
        cx = eye.x;
        cy = eye.y;
        cz = eye.z;
        LookAt(look.x, look.y, look.z);
        fov = wide;
        float shiver = .06f * FlightShake(launchTime),
            t = launchTime;
        ang += shiver * (Sin(t * 61) + .6f * Sin(t * 97 + 1));
        pan += shiver * (Sin(t * 71 + 2) + .6f * Sin(t * 109));
        roll = shiver * Sin(t * 53 + 4);
    }
}
