using System.Collections.Generic;
using UnityEngine;

// Aufbau eines Bildes, Modelle und Zeichenaufrufe.
public sealed partial class Fernlicht
{
    Camera viewCamera; // Spielkamera

    /// <summary>Höhe des Leuchtfeuers auf dem Funkmast.</summary>
    float MastLight => mastY + 12.45f + Max(0, cfg.mastRise);

    float viewWidth = 1; // halbe Bildbreite in 1 m Entfernung
    readonly Vector4[] pools = new Vector4[8]; // Lichtquellen für den Shader
    RenderTexture shadowMap; // Schattenbild der Sonne
    Material caster; // Material für das Schattenbild
    UnityEngine.Rendering.CommandBuffer depthPass; // Zeichenbefehle für das Schattenbild
    int Centre; // Shader-Kennung für den Mittelpunkt des Schattenbilds
    Material[] materials; // 0 Standard, 1 Himmel, 2 Meer, 3 Pflanzen, 4/9/11 HP-Anzeige, 5 Leuchtfeuer, 6 Nachttiere, 7 Tieraugen, 8/12/13 Figur, 10 Heilstation, 14 Schneeball, 15 Chrom, 16 Seestern
    Matrix4x4 parent; // Bezugspunkt für zusammengesetzte Modelle
#if UNITY_EDITOR
    static Vector3[] cameraProbe; // freie Kamera für Bilder: Ort und Blickpunkt, siehe Editor/FernSaga.cs
    static System.Action<string, Matrix4x4> drawProbe; // Messung der Tierbewegungen, siehe Editor/FernBlows.cs
#endif
    Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); // Modelle aus Lumen.bytes nach Name

    /// <summary>Zeichnet ein Modell mit einheitlicher Größe.</summary>
    void Obj(string id, float a, float b, float c, float angle, float size)
    {
        Put(id, a, b, c, angle, 0, 0, size, size, size, false);
    }

    /// <summary>Zeichnet ein Modell relativ zum aktuellen Bezugspunkt (siehe Root).</summary>
    void Part(string id, float a, float b, float c, float t, float r)
    {
        Put(id, a, b, c, 0, t, r, 1, 1, 1, true);
    }

    /// <summary>Zeichnet eine Linie zwischen zwei Punkten, zum Beispiel das Seil.</summary>
    void Beam(float a, float b, float c, float endX, float endY, float endZ, float radius)
    {
        float dx = endX - a,
            dy = endY - b,
            dz = endZ - c;
        Put(
            "line",
            (a + endX) * .5f,
            (b + endY) * .5f,
            (c + endZ) * .5f,
            Atan2(dx, dz),
            -Atan2(dy, Dist(dx, dz)),
            0,
            radius,
            radius,
            Dist(dy, Dist(dx, dz)),
            false
        );
    }

    /// <summary>Richtet die Kamera auf einen Punkt.</summary>
    void LookAt(float a, float b, float c)
    {
        ang = Atan2(a - cx, c - cz);
        pan = Atan2(cy - b, Dist(a - cx, c - cz));
    }

    /// <summary>Abstand eines Punktes in Blickrichtung. Negativ bedeutet hinter der Kamera.</summary>
    float Ahead(float a, float c)
    {
        return (a - cx) * Sin(ang) + (c - cz) * Cos(ang);
    }

    /// <summary>Zeichnet das komplette Bild. Alle Modelle werden je Bild direkt gezeichnet, es gibt keine GameObjects dafür.</summary>
    void DrawScene(float aspect)
    {
        Shader.SetGlobalFloat("_FernSeaOn",0);
        if (seaLens!=null) Shader.SetGlobalTexture("_FernSea",Texture2D.blackTexture);
        bool blurAllowed=state==StatePlaying && !characterEditorOpen && !mild && !debugOpen && !rideActive;
        menuSeen = MenuShown; // solange die Welt gezeichnet wird, gilt der Zustand vor der Pause
        vehicleFrame++;
        BeginProps();
        DrawWorldScene(aspect);
        UpdateTurnBlur(blurAllowed);
        RetireVehicles();
        EndProps();
        FinishShow();
        ExposeCity();
        DrawMenuProjection(); // Optionen als Hologramm, siehe UI/Fernlicht.MenuHologram.cs
    }

    bool editorOptionsBackdrop;

    void DrawWorldScene(float aspect)
    {
        int paused = state;
        editorOptionsBackdrop = characterEditorOpen && state == StatePaused && !debugOpen;
        if (state == StatePaused)
            state = resumeState;
        if (characterEditorOpen)
        {
            if (FlightInWorld)
                DrawFlightLanding(aspect);
            else
                DrawCapsuleEditor(aspect);
            state = paused;
            return;
        }
        LeavePort();
        CameraPose();
        SwayCamera();
        RideCamera(aspect);
        FarewellCamera();
        VoyageCamera();
        viewWidth = Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * aspect;
        UpdateScreenEffects(aspect);
        Illuminate();
        View(cx, cy, cz, ang, pan, roll, fov);
        PrepareGlass();
        PrepareShow(); // World/Fernlicht.ShowScreen.cs
        Obj("sky", cx, cy, cz, 0, 1);
        if (!BeyondCastle || YardWorld)
            DrawHeaven();
        if (BeyondCastle)
        {
            DrawDeepSpace();
            DrawPodActors();
            if (YardWorld)
            {
                DrawYardRain();
                DrawSceneParticles();
            }
            state = paused;
            return;
        }
        if (InYard)
            DrawYardWorld();
        else if (InRealm)
            DrawRealm();
        else
            DrawHomeland();
        DrawGarden();
        DrawCourse();
        DrawStation();
        DrawDragon();
        DrawStory();
        DrawElves();
        if (InRealm)
            DrawStars(); // zu Hause zeichnet sie DrawHomeland
        Weather();
        if (
            state == StateEditor
            || state == StatePlaying
            || state == StatePaused
            || state == StateDead
            || state == StateDying
            || state == StateRescue
        )
        {
            if (InCapsule) DrawPodActors();
            // Auf dem Motorradsitz liegt der Sitzpunkt in Hüfthöhe, den genauen Platz setzt SeatFigure
            else
            {
                wetActor = LocalShower;
                Person(x, InYard && OnBikeSeat ? y - cfg.bikeSitDrop * MountPart : y, z, dir, coat ? 1 : 0, false);
                wetActor = false;
            }
            DrawLanded();
            DrawCeremony();
            // Beide Hände sind jetzt für dieses Bild bekannt.
            if (story == StoryPortrait && keyFlight >= 0)
                DrawUfoKey();
            DrawWrath();
            DrawSleepLetters();
            DrawStow();
            DrawStarSky();
            DrawGrapple();
            DrawSnowball();
            if (inuitBeamTimer > 0 && D(nx, nz) < cfg.seePeople)
                Beam(
                    guardMuzzle.x,
                    guardMuzzle.y,
                    guardMuzzle.z,
                    inuitBeamX,
                    inuitBeamY,
                    inuitBeamZ,
                    .027f
                );
        }
        DrawNoseBubbles();
        DrawSceneParticles();
        DrawFusion(aspect);
        DrawDiamondShow(aspect);
        BubblePose(aspect);
        ProjectKey(aspect);
        state = paused;
    }

    void DrawSceneParticles()
    {
        for (int i = 0; i < motes.Count; i++)
        {
            Particle f = motes[i];
            if (f.ttl > 0)
            {
                if (f.id == "breath")
                    DrawBreath(f);
                else if (f.id == "airBubble")
                {
                    renderingCanister = true;
                    Obj("light", f.x, f.y, f.z, clock * 1.7f, f.size * Sat(f.ttl * 2.7f));
                    renderingCanister = false;
                }
                else if (f.id == "turtSpark")
                    DrawGlow(new Vector3(f.x, f.y, f.z), 2.6f * f.size * Sat(f.ttl * 3), 1.6f, BlockColor);
                else
                    Obj(f.id, f.x, f.y, f.z, clock, f.size * Sat(f.ttl * 3));
            }
        }
    }

    /// <summary>Alles aus der eigentlichen Welt: Gelände, Pflanzen, Bauten und Tiere.</summary>
    void DrawHomeland()
    {
        PrepareSeaReflection();
        Obj("sea", 0, -1, 0, 0, 1);
        UpdateLand();
        bool aloft = Aloft;
        AimSight();
        for (int i = 0; i < lands.Count; i++)
        {
            Thing p = lands[i];
            if (aloft)
            {
                if (InSight(p.x, 0, p.z, LandReach))
                    Obj(p.id, 0, 0, 0, p.a, 1);
                continue;
            }
            if (
                Ahead(p.x, p.z) > -32
                && Dist(p.x - cx, p.z - cz) < Reach(cfg.seeLand, LiteLand) * (1 + dragonView)
            )
                Obj(p.id, 0, 0, 0, p.a, 1);
        }
        float grassSight = Reach(cfg.seeGrass, LiteGrass),
            skySight = Reach(cfg.seeSky, LiteSky),
            propSight = Reach(cfg.seeProps, LiteProps) * (1 + .8f * dragonView); // beim Flug mit dem Drachen weiter
        for (int i = 0; i < props.Count; i++)
        {
            Thing t = props[i];
            if (aloft && t.id != "wood" && t.id != "relay")
            {
                AddFromAbove(t);
                continue;
            }
            float dx = t.x - cx,
                dz = t.z - cz;
            float range =
                t.id[0] == 'g'
                    ? grassSight
                    : (
                        t.id == "cloud" || t.id == "peak"
                            ? skySight
                            : (t.id == "wood" ? StationSight : aloft ? 999 : propSight)
                    );
            if (dx * dx + dz * dz > range * range)
                continue;
            if (!aloft && Ahead(t.x, t.z) < -35 - Abs(pan) * 54)
                continue;
            if (t.id == "wood")
            {
                renderingCanister = drawingStation = true;
                Put(
                    "jug",
                    t.x,
                    t.y - .036f * t.s,
                    t.z,
                    t.a,
                    0,
                    0,
                    1.36f * t.s,
                    1.36f * t.s,
                    1.36f * t.s,
                    false
                );
                renderingCanister = drawingStation = false;
            }
            else if (t.id == "relay") // steht auf dem hohen Fuß, siehe unten
                Put("relay", t.x, t.y + Max(0, cfg.mastRise), t.z, t.a, 0, 0, 1, 1, 1, false);
            else
            {
                if (!HiddenByMenu(t.x, t.z))
                    AddToBatch(t, Sqrt(dx * dx + dz * dz));
            }
        }
        FlushBatches();
        DrawCrashSite();
        for (int i = 0; i < fires.Count; i++)
        {
            Thing p = fires[i];
            if (Dist(p.x - cx, p.z - cz) < StationSight)
            {
                renderingCanister = drawingStation = true;
                Obj(
                    "ring",
                    p.x,
                    p.y + .92f,
                    p.z,
                    clock * .31f,
                    (.16f + .035f * Sin(clock * 2.8f)) * Glow(cfg.glowStation, p.x, p.z)
                );
                DrawStationHalo(p);
                renderingCanister = drawingStation = false;
            }
        }
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing p = Anchor(i);
            Obj("dock", p.x + 1.55f, p.y, p.z, 0, 1);
        }
        if (!coat)
            Obj("chest", boxX, H(boxX, boxZ) - .06f, boxZ, .81f, 1);
        if (aloft || D(nx, nz) < cfg.seePeople)
            DrawInuitCamp();
        if (
            cfg.mastRise > .05f
            && (aloft || Dist(mastX - cx, mastZ - cz) < Reach(cfg.seeProps, LiteProps) + 40)
        )
            Put("relayFoot", mastX, mastY, mastZ, 0, 0, 0, 1, cfg.mastRise / 6, 1, false);
        float flashBeacon = Sq(Sq(Max(0, Cos(clock * 4.25f)))),
            mastGlow = Glow(cfg.glowMast, mastX, mastZ);
        Obj("light", mastX, MastLight, mastZ, 0, (.47f + flashBeacon * .61f) * mastGlow);
        if (flashBeacon > .1f)
            Obj("ring", mastX, MastLight, mastZ, clock, (.62f + flashBeacon * 1.48f) * mastGlow);
        for (int j = 0; j < 20; j++)
        {
            float phase = j * 2.39f + clock * .67f;
            Obj(
                "ember",
                hiveX + 5.4f * Sin(phase),
                H(hiveX, hiveZ) + 1.75f + Sin(clock * 1.67f + j),
                hiveZ + 4.93f * Cos(phase),
                phase,
                .039f * Glow(cfg.glowHive, hiveX, hiveZ)
            );
        }
        DrawDecor();
        DrawRodRoute();
        Fauna();
        DrawShockwave();
        DrawStars();
        DrawTerminal();
        DrawIglooRoom();
        DrawBoulder();
    }

    /// <summary>Lädt alle Modelle aus Lumen.bytes. Aufbau je Modell: Name (16 Zeichen), Anzahl Punkte, Anzahl Indizes, Punkte mit Farbe, Indizes.</summary>
    void LoadMeshes(byte[] bytes)
    {
        using (var reader = new System.IO.BinaryReader(new System.IO.MemoryStream(bytes)))
        {
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string id = System
                    .Text.Encoding.ASCII.GetString(reader.ReadBytes(16))
                    .TrimEnd('\0');
                int n = reader.ReadInt32(),
                    m = reader.ReadInt32();
                var positions = new Vector3[n];
                var colors = new Color32[n];
                var triangles = new int[m];
                for (int j = 0; j < n; j++)
                {
                    positions[j] = new Vector3(
                        reader.ReadSingle(),
                        reader.ReadSingle(),
                        reader.ReadSingle()
                    );
                    colors[j] = new Color32(
                        reader.ReadByte(),
                        reader.ReadByte(),
                        reader.ReadByte(),
                        reader.ReadByte()
                    );
                }
                for (int j = 0; j < m; j++)
                    triangles[j] = reader.ReadInt32();
                var mesh = new Mesh
                {
                    name = id,
                    indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                };
                if (SeatShape(id))
                    seatShapes[id] = positions; // siehe Creatures/Fernlicht.LandSeats.cs
                mesh.vertices = positions;
                mesh.colors32 = colors;
                mesh.triangles = triangles;
                mesh.RecalculateBounds();

                SplitHarness(id, positions, colors, triangles);
                mesh.UploadMeshData(!SolidSurface(id) && id != "flightHull" && id != "flightSimple" && !id.StartsWith("land") && !Repainted(id)); // wird umgefärbt
                meshes[id] = mesh;
            }
        }
    }

    /// <summary>Setzt die Kamera und gibt Licht, Biomstimmung und Lebensanzeige an die Shader weiter.</summary>
    void View(float a, float b, float c, float heading, float tilt, float roll, float zoom)
    {
        viewCamera.transform.SetPositionAndRotation(
            new Vector3(a, b, c),
            Rotation(heading, tilt, roll)
        );
        viewCamera.fieldOfView = zoom;
        Vector4 center = new Vector4(Mathf.Round(a * 16) / 16f, Mathf.Round(c * 16) / 16f, 0, 0);
        BeginShadows(center);
        for (int j = 0; j < pools.Length; j++)
        {
            Thing lamp = localLights[j];
            // Das Flackern rechnet sonst der Shader für jeden Bildpunkt
            float flicker = liteGraphics
                ? .968f + .065f * Sin(clock * 4.6f + lamp.x) + .041f * Sin(clock * 8.15f + lamp.z)
                : 1;
            pools[j] = new Vector4(lamp.x, lamp.y, lamp.z, lamp.s * flicker);
        }
        Shader.SetGlobalFloat("_NightLight", cfg.nightLight);
        foreach (Material mat in materials)
        {
            mat.SetVectorArray("gleams", pools);
            mat.SetFloat("_Daylight", ShownDaylight);
            mat.SetFloat("_Dusk", Dusk());
            mat.SetVector("_Contact", new Vector4(x, state == StatePlaying ? y : -100, z, 0));
            mat.SetVector(Centre, shadowCentre);
            mat.SetFloat("_Phase", clock);
            mat.SetVector("station", new Vector4(mastX, MastLight, mastZ, 1));
            mat.SetFloat("_FogScale", ViewFog);
            mat.SetFloat("_EyeRange", cfg.seeEyes);
            mat.SetVector("_Mood", new Vector4(leaf, dust, snow, tide));
        }
        float hpRatio = FreshLook ? 1 : Mathf.Clamp01(life / Mathf.Max(1f, maxLife));
        int[] hpIndicatorMaterials = { 4, 5, 9, 11 };
        foreach (int hpIndex in hpIndicatorMaterials)
        {
            if (materials[hpIndex] != null)
            {
                materials[hpIndex].SetFloat("_Health", hpRatio);
                materials[hpIndex].SetFloat("_HealthYellow", hpYellowThreshold);
                materials[hpIndex].SetFloat("_HealthRed", hpRedThreshold);
            }
        }
        var levelPulse = new Vector4(
            skillLevelUpToast,
            Max(0, cfg.notice - skillLevelUpToast),
            cfg.arrow,
            orbLevelUpType > 2.5f ? 0 : orbLevelUpType // Dämpfungssprung: Pfeil ohne Symbol
        );
        materials[9].SetVector("_LevelPulse", levelPulse);
        materials[11].SetVector("_LevelPulse", levelPulse);
        materials[6].SetFloat("_NightLevel", Sat((.58f - daylight) / .3f));
        materials[15].SetFloat("_NightLevel", Sat((.58f - daylight) / .3f));
    }

    /// <summary>Setzt den Bezugspunkt für zusammengesetzte Modelle.</summary>
    void Root(float a, float b, float c, float heading, float tilt, float roll, float size)
    {
        parent = Matrix4x4.TRS(
            new Vector3(a, b, c),
            Rotation(heading, tilt, roll),
            Vector3.one * size
        );
        if (figureMoved)
            parent = figureTurn * parent;
    }

    /// <summary>Zeichnet ein Modell mit freier Drehung und Größe und wählt das passende Material.</summary>
    void Put(
        string id,
        float a,
        float b,
        float c,
        float heading,
        float tilt,
        float roll,
        float sx,
        float sy,
        float sz,
        bool child,
        MaterialPropertyBlock overrideBlock = null
    )
    {
        if (!meshes.TryGetValue(id, out Mesh model))
            return;
        if (dress != null && dress.TryGetValue(id, out string worn))
            meshes.TryGetValue(worn, out model);
        bool tinted = shoeMesh != null; // neutrale Schuhfassung in der gewählten Farbe
        if (tinted)
            (model, shoeMesh) = (shoeMesh, null);
        Trait trait = TraitOf(id);
        Material mat;
        if (renderingMetal)
            mat = ShieldMetal();
        else if (trait.kit)
            mat = QuestMaterial(id);
        else if (renderingPlayer)
            mat =
                trait.orb ? materials[9]
                : trait.gauge ? materials[11]
                : trait.head ? materials[12]
                : trait.hair ? materials[13]
                : materials[8];
        else if (renderingCanister)
            mat = materials[10];
        else if (renderingChrome)
            mat = materials[15];
        else if (trait.star)
            mat = materials[16];
        else
            mat = materials[id == "exo" ? 4 : (creatureRendering ? creatureMaterial : trait.plain)];
        var matrix = Matrix4x4.TRS(
            new Vector3(a, b, c),
            Rotation(heading, tilt, roll),
            new Vector3(sx, sy, sz)
        );
        if (child)
            matrix = parent * matrix;
        if (collectingProps) TrackProp(id,model,matrix);
        float vanish = sightGroup == Sight.None || renderingPlayer ? 0 : SightVanish(id, model, matrix);
        if (vanish >= 1)
            return;
#if UNITY_EDITOR
        drawProbe?.Invoke(id, matrix);
#endif
        if (!renderingPlayer && id == "gun2")
            guardMuzzle = matrix.MultiplyPoint3x4(new Vector3(0, .031f, .397f));
        if (renderingPlayer && (id == "exo" || id == "harness0" || id == "harness1"))
            // Das Hologramm soll bei der Drehung im Dämpfungssprung nicht mitkreisen
            orbWorld = (figureMoved ? figureTurn.inverse * matrix : matrix).MultiplyPoint3x4(
                new Vector3(0, .432f, -.466f)
            );
        if (
            shadowTurn
            && vanish < .5f
            && (
                trait.land
                || trait.shadow
                    && (trait.wide ? BoundsAway(model, matrix) : Dist(matrix.m03 - cx, matrix.m23 - cz))
                        < Reach(cfg.seeShadow, LiteShadow) + 10
            )
        )
        {
            depthPass.DrawMesh(model, matrix, caster, 0, 0);
        }
        MaterialPropertyBlock block = overrideBlock != null ? overrideBlock : zoomArmPass ? ZoomArmBlock()
                : tinted ? ShoeBlock()
                : id is "sprayCanBody" or "paintOver" or "paintTuft" ? PaintBlock()
                : id.StartsWith("beard", System.StringComparison.Ordinal) ? BeardBlock()
                : PlanetBlock(id) ?? GlowBlock(id);
        if (wetActor)
        {
            wetBlock ??= new MaterialPropertyBlock();
            block ??= wetBlock;
            block.SetFloat("_TravellerWet", cfg.localGrey * (1 - yardSoak));
        }
        if (vanish > 0)
        {
            sightBlock ??= new MaterialPropertyBlock();
            block ??= sightBlock;
            block.SetFloat("_SightVanish", vanish);
        }
        Graphics.DrawMesh(
            model, matrix, mat, 0, viewCamera, 0, block,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
        if (photoPending) RecordPortrait(id,model,matrix,mat,block);
        if (showTaking && (showFilm || renderingPlayer || drawingOwnBike)) showDraw.DrawMesh(model,matrix,mat,0,0,block);
        if (id != "clubCam" && id != "sea" && id != "seaGlobe") EchoMesh(model,matrix,mat,block);
        // DrawMesh kopiert den Block. Ein anderer Wagen darf ihn danach wiederverwenden.
        if (wetActor) block.SetFloat("_TravellerWet", 0);
        if (vanish > 0) block.SetFloat("_SightVanish", 0);
    }
}
