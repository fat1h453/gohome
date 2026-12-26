using System.Collections.Generic;
using UnityEngine;

// Aufbau eines Bildes, Modelle und Zeichenaufrufe.
public sealed partial class Fernlicht
{
    Camera viewCamera; // Spielkamera
    float viewWidth = 1; // halbe Bildbreite in 1 m Entfernung
    readonly Vector4[] pools = new Vector4[8]; // Lichtquellen für den Shader
    RenderTexture shadowMap; // Schattenbild der Sonne
    Material caster; // Material für das Schattenbild
    UnityEngine.Rendering.CommandBuffer depthPass; // Zeichenbefehle für das Schattenbild
    int Centre; // Shader-Kennung für den Mittelpunkt des Schattenbilds
    Material[] materials; // 0 Standard, 1 Himmel, 2 Meer, 3 Pflanzen, 4/9/11 HP-Anzeige, 5 Leuchtfeuer, 6 Nachttiere, 7 Tieraugen, 8/12/13 Figur, 10 Heilstation, 14 Schneeball, 15 Chrom, 16 Seestern
    Matrix4x4 parent; // Bezugspunkt für zusammengesetzte Modelle
#if UNITY_EDITOR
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
        int paused = state;
        if (state == StatePaused)
            state = resumeState;
        if (characterEditorOpen)
        {
            Illuminate();
            float d = portrait ? 1.44f : 3.64f;
            float focus = portrait ? 1.66f : 1.04f;
            View(0, focus, -d, 0, 0, 0, 38);
            Obj("sky", 0, focus, -d, 0, 1);
            UpdateScreenEffects(aspect);
            Person(.145f * aspect * d, 0, 0, 3.14159f + turnAngle, previewWinter ? 1 : 0, false);
            return;
        }
        CameraPose();
        viewWidth = Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * aspect;
        UpdateScreenEffects(aspect);
        Illuminate();
        View(cx, cy, cz, ang, pan, roll, fov);
        Obj("sky", cx, cy, cz, 0, 1);
        Obj("sea", 0, -1, 0, 0, 1);
        for (int i = 0; i < lands.Count; i++)
        {
            Thing p = lands[i];
            if (Ahead(p.x, p.z) > -32 && Dist(p.x - cx, p.z - cz) < cfg.seeLand)
                Obj(p.id, 0, 0, 0, p.a, 1);
        }
        for (int i = 0; i < props.Count; i++)
        {
            Thing t = props[i];
            float dx = t.x - cx,
                dz = t.z - cz;
            float range =
                t.id[0] == 'g'
                    ? cfg.seeGrass
                    : (
                        t.id == "cloud" || t.id == "peak"
                            ? cfg.seeSky
                            : (t.id == "wood" ? fireViewDistance : cfg.seeProps)
                    );
            if (dx * dx + dz * dz > range * range)
                continue;
            if (Ahead(t.x, t.z) < -35 - Abs(pan) * 54)
                continue;
            if (HidesRescue(t))
                continue;
            if (t.id == "wood")
            {
                renderingCanister = true;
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
                renderingCanister = false;
            }
            else
                AddToBatch(t, Sqrt(dx * dx + dz * dz));
        }
        FlushBatches();
        if (D(-7, 9) < fireViewDistance || state == StateCrash)
        {
            float a = state == StateCrash ? 1 - Sat(sceneTime / 3.55f) : 0;
            Put(
                "plane",
                -7,
                1.52f + 21 * a,
                9 + 29 * a,
                2.6f,
                .214f + .369f * a,
                .132f + .489f * a,
                1,
                1,
                1,
                false
            );
            if (a <= 0)
            {
                for (int i = 0; i < 16; i++)
                {
                    float k = (clock * .16f + i * .47f) % 7.5f;
                    float spread = .24f + k * .43f;
                    float phase = clock * .19f + i * 1.71f;
                    Obj(
                        "coal",
                        -9 + Sin(phase) * spread,
                        1.72f + k * 4.25f,
                        9 + Cos(phase * .83f) * spread,
                        k,
                        .48f + k * .18f
                    );
                }
                Obj(
                    "coal",
                    -9 + Sin(clock * .07f) * 1.2f,
                    32.2f,
                    9 + Cos(clock * .08f) * .8f,
                    clock * .04f,
                    3.8f
                );
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * .523599f + clock * .025f;
                    float radius = 3.1f + .42f * Sin(i * 2.3f);
                    Obj(
                        "coal",
                        -9 + Sin(clock * .07f) * 1.2f + Cos(angle) * radius,
                        32.6f + Sin(angle * 2 + clock * .09f) * 1.55f,
                        9 + Cos(clock * .08f) * .8f + Sin(angle) * radius * .76f,
                        angle,
                        2.45f + .55f * Sin(i * 1.7f + clock * .12f)
                    );
                }
            }
        }
        for (int i = 0; i < fires.Count; i++)
        {
            Thing p = fires[i];
            if (
                Dist(p.x - cx, p.z - cz) < fireViewDistance
                || state == StateEnding
                || state == StateFinished
            )
            {
                renderingCanister = true;
                Obj("ring", p.x, p.y + .92f, p.z, clock * .31f, (.16f + .035f * Sin(clock * 2.8f)) * Glow(cfg.glowStation, p.x, p.z));
                renderingCanister = false;
            }
        }
        if (ropes == 0 || ropes == 2)
            Obj("rope", ropeAX, H(ropeAX, ropeAZ), ropeAZ, .5f, 1.52f);
        if (ropes == 0 || ropes == 1)
            Obj("rope", ropeBX, H(ropeBX, ropeBZ), ropeBZ, 1.38f, 1.52f);
        for (int i = 0; i <= peaks.Count; i++)
        {
            Thing p = Anchor(i);
            Obj("dock", p.x + 1.55f, p.y, p.z, 0, 1);
        }
        if (stage < StageSuit)
            Obj("chest", boxX, H(boxX, boxZ) - .06f, boxZ, .81f, 1);
        if (D(nx, nz) < cfg.seePeople || state == StateEnding || state == StateFinished)
            Person(nx, H(nx, nz), nz, guardYaw, 2, true);
        float flashBeacon = Sq(Sq(Max(0, Cos(clock * 4.25f)))),
            mastGlow = Glow(cfg.glowMast, mastX, mastZ);
        Obj("light", mastX, mastY + 12.45f, mastZ, 0, (.47f + flashBeacon * .61f) * mastGlow);
        if (flashBeacon > .1f)
            Obj(
                "ring",
                mastX,
                mastY + 12.45f,
                mastZ,
                clock,
                (.62f + flashBeacon * 1.48f) * mastGlow
            );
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
        Fauna();
        DrawStars();
        DrawTerminal();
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
            Person(x, y, z, dir, coat ? 1 : 0, false);
            if (grapple > 0)
            {
                Beam(x, y + 1.27f, z, gx + 1.55f, gy + 2.01f, gz, .043f);
                Obj("grapnel", gx + 1.55f, gy + 2.18f, gz, dir, 1.2f);
            }
            if (laser && snowballFlying)
            {
                renderingSnowballProjectile = true;
                Obj(
                    "light",
                    snowballPosition.x,
                    snowballPosition.y,
                    snowballPosition.z,
                    clock,
                    .13f
                );
                renderingSnowballProjectile = false;
            }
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
        if (state == StateEnding || state == StateFinished)
        {
            float t = Curve(Sat((ceremony - 3) / 4));
            float altitude = 7.02f + 34 * (1 - t) + Sq(Max(0, ceremony - 10)) * 2.43f;
            if (ceremony > 2.7f)
            {
                Put("shuttle", nx + 6, altitude, nz + 8, -1.2f, 0, 0, 1, 1, 1, false);
                Root(nx + 6, altitude, nz + 8, -1.2f, 0, 0, 1);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float b = (clock * 3.23f + i * .29f) % 1.451f;
                        float size = 1.28f - .57f * b;
                        Put("ring", s * 3.23f, -1.19f - b, 0, 0, 0, 0, size, size, size, true);
                    }
                }
            }
            float approach = Curve(Sat((ceremony - 5.8f) / 3.26f));
            if (ceremony < 9.21f)
                Person(
                    Lerp(x, nx + 6, approach),
                    Lerp(y, 7.23f, approach),
                    Lerp(z, nz + 8, approach),
                    .68f,
                    1,
                    false
                );
            if (ceremony > 6 && ceremony < 10)
                for (int i = 0; i < 10; i++)
                    Obj(
                        "ring",
                        nx + 6,
                        3.8f + ((ceremony * 1.9f + i * .31f) % 3.23f),
                        nz + 8,
                        0,
                        2.4f
                    );
        }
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
                else
                    Obj(f.id, f.x, f.y, f.z, clock, f.size * Sat(f.ttl * 3));
            }
        }
        BubblePose(aspect);
        ProjectKey(aspect);
        state = paused;
    }

    /// <summary>
    /// Bäume und Eis, die im Abspann zwischen der festen Kamera, dem Inuit und dem Shuttle stünden. Die ganze
    /// Kamerafahrt liegt dicht an der Linie vom Inuit nach (+16, +19), siehe FrameCamera im Zustand StateEnding.
    /// </summary>
    bool HidesRescue(Thing t)
    {
        if (state != StateEnding && state != StateFinished || t.id != "pine" && t.id != "ice")
            return false;
        float dx = t.x - nx,
            dz = t.z - nz;
        float along = Mathf.Clamp01((dx * 16 + dz * 19) / (16 * 16 + 19 * 19));
        return Dist(dx - 16 * along, dz - 19 * along) < 4.2f + 1.5f * t.s;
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
                mesh.vertices = positions;
                mesh.colors32 = colors;
                mesh.triangles = triangles;
                mesh.RecalculateBounds();

                mesh.UploadMeshData(!id.StartsWith("land"));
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
        depthPass.Clear();
        depthPass.SetRenderTarget(shadowMap);
        depthPass.ClearRenderTarget(true, true, Color.black);
        caster.SetVector(Centre, center);
        caster.SetFloat("_Phase", clock);
        for (int j = 0; j < pools.Length; j++)
        {
            Thing lamp = localLights[j];
            pools[j] = new Vector4(lamp.x, lamp.y, lamp.z, lamp.s);
        }
        foreach (Material mat in materials)
        {
            mat.SetVectorArray("gleams", pools);
            mat.SetFloat("_Daylight", daylight);
            mat.SetFloat("_Dusk", Dusk());
            mat.SetVector("_Contact", new Vector4(x, state == StatePlaying ? y : -100, z, 0));
            mat.SetVector(Centre, center);
            mat.SetFloat("_Phase", clock);
            mat.SetVector("station", new Vector4(mastX, mastY + 12.45f, mastZ, 1));
            mat.SetFloat("_FogScale", cfg.fog);
            mat.SetFloat("_EyeRange", cfg.seeEyes);
            mat.SetVector("_Mood", new Vector4(leaf, dust, snow, tide));
        }
        float hpRatio = Mathf.Clamp01(life / Mathf.Max(1f, maxLife));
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
            orbLevelUpType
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
        bool child
    )
    {
        if (!meshes.TryGetValue(id, out Mesh model))
            return;
        bool headMesh =
            id.StartsWith("face")
            || id.StartsWith("locks")
            || id.StartsWith("new")
            || id.StartsWith("jacket")
            || id == "phones"
            || id == "polarHood"
            || id == "trailCap";
        bool hairMesh = id == "hairShort" || id == "hairLong" || id == "hairCurly";
        bool snowGloveMesh =
            (renderingPlayer && laser && id == "light")
            || (renderingSnowballProjectile && id == "light");
        Material mat;
        if (snowGloveMesh)
            mat = materials[14];
        else if (renderingPlayer)
            mat =
                (id == "exo" || id == "opticVisor" || id == "earHeadset")
                    ? materials[9]
                    : (
                        id == "harness0" || id == "harness1" || id == "chestCO2"
                            ? materials[11]
                            : (headMesh ? materials[12] : (hairMesh ? materials[13] : materials[8]))
                    );
        else if (renderingCanister)
            mat = materials[10];
        else if (renderingChrome)
            mat = materials[15];
        else if (id.StartsWith("star", System.StringComparison.Ordinal))
            mat = materials[16];
        else
            mat = materials[
                id == "exo"
                    ? 4
                    : (
                        creatureRendering ? 6
                        : id == "sky" ? 1
                        : id == "sea" ? 2
                        : IsPlant(id) ? 3
                        : 0
                    )
            ];
        var matrix = Matrix4x4.TRS(
            new Vector3(a, b, c),
            Rotation(heading, tilt, roll),
            new Vector3(sx, sy, sz)
        );
        if (child)
            matrix = parent * matrix;
#if UNITY_EDITOR
        drawProbe?.Invoke(id, matrix);
#endif
        if (!renderingPlayer && id == "gun2")
            guardMuzzle = matrix.MultiplyPoint3x4(new Vector3(0, .031f, .397f));
        if (renderingPlayer && (id == "exo" || id == "harness0" || id == "harness1"))
            orbWorld = matrix.MultiplyPoint3x4(new Vector3(0, .432f, -.466f));
        if (
            CastsShadow(id) && Dist(matrix.m03 - cx, matrix.m23 - cz) < cfg.seeShadow + 10
            || id.StartsWith("land")
        )
        {
            depthPass.DrawMesh(model, matrix, caster, 0, 0);
        }
        Graphics.DrawMesh(
            model,
            matrix,
            mat,
            0,
            viewCamera,
            0,
            GlowBlock(id),
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }
}
