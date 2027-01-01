using UnityEngine;

// Himmel: die Erde am Horizont, vorbeiziehende Flugobjekte und Sternschnuppen. Reine Darstellung.
// Alles folgt allein aus der Spielzeit, es gibt keinen gespeicherten Zustand und keine Rand-Aufrufe.
public sealed partial class Fernlicht
{
    Material skyEarth,
        skyVeil,
        skyCraft,
        skyStreak; // Shader _Kind 4, siehe Resources/Island.shader

    static readonly string[] SkyCraft =
    {
        "skyShip",
        "skyPlane",
        "skyUfo",
        "skyProbe",
        "skyCapsule",
        "skyTurbine",
        "skyFragment",
        "skyMeteor",
    };

    // Länge des Schweifs je Objektgröße, 0 = keiner
    static readonly float[] skyTrails = { 5, 16, 0, 0, 2.5f, 0, 3, 8 };

    const float EarthFar = 40; // Abstand, in dem die Erde um die Kamera steht
    const float CraftFar = 20;

    Material SkyMaterial(int queue, bool solid, bool ball, bool sheer)
    {
        var material = new Material(materials[0]) { renderQueue = queue };
        material.SetFloat("_Kind", 4);
        material.SetFloat("_SkyBall", ball ? 1 : 0);
        material.SetInt("_ZWrite", solid ? 1 : 0);
        material.SetInt("_Cull", 2); // alle Modelle haben nach außen zeigende Flächen
        if (sheer)
        {
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        }
        return material;
    }

    /// <summary>Richtung am Himmel aus Winkel zur Nordachse und Höhe über dem Horizont, beides in Grad.</summary>
    static Vector3 SkyWay(float bearing, float height)
    {
        float a = bearing * Mathf.Deg2Rad,
            h = height * Mathf.Deg2Rad;
        return new Vector3(Sin(a) * Cos(h), Sin(h), Cos(a) * Cos(h));
    }

    Vector3 EarthWay() => SkyWay(EarthBearing, cfg.earthHeight);

    float earthShift;
    (int trees, float bearing, float height, float range, float wide) earthShiftFor = (-1, 0, 0, 0, 0);

    /// <summary>
    /// Richtung der Erde. Stehen vom Absturzort aus zu viele Bäume davor, rückt sie zur freiesten Richtung daneben. Das
    /// hängt nur an der Welt, zieht also keinen Zufall und bleibt nach dem Laden gleich.
    /// </summary>
    float EarthBearing
    {
        get
        {
            if (characterEditorOpen)
                return cfg.earthBearing;
            var key = (rocks.Count, cfg.earthBearing, cfg.earthHeight, cfg.earthClearRange, cfg.earthClearWide);
            if (key != earthShiftFor)
            {
                earthShiftFor = key;
                earthShift = ClearestShift();
            }
            return cfg.earthBearing + earthShift;
        }
    }

    /// <summary>Wie viele Bäume in Richtung bearing (Grad) vom Absturzort aus vor der Erde stehen.</summary>
    int TreesBefore(float bearing)
    {
        float a = bearing * Mathf.Deg2Rad,
            sin = Sin(a),
            cos = Cos(a),
            eye = H(0, 0) + 2.2f,
            rise = Mathf.Tan(Mathf.Clamp(cfg.earthHeight - cfg.earthRadius * .5f, 0, 80) * Mathf.Deg2Rad);
        int count = 0;
        foreach (Thing t in rocks)
        {
            float along = t.x * sin + t.z * cos;
            if (along < 1 || along > 60)
                continue;
            if (Abs(t.x * cos - t.z * sin) > t.r + cfg.earthClearWide + along * .08f)
                continue;
            if (eye + along * rise < t.y + 4 * t.s)
                count++;
        }
        return count;
    }

    float ClearestShift()
    {
        float best = 0,
            bestScore = TreesBefore(cfg.earthBearing);
        for (float off = 5; off <= cfg.earthClearRange; off += 5)
            for (int s = -1; s <= 1; s += 2)
            {
                // Ein kleiner Aufschlag je Grad: lieber nah an der eingestellten Richtung, ein paar Bäume sind erlaubt
                float score = TreesBefore(cfg.earthBearing + s * off) + off * .03f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = s * off;
                }
            }
        return best;
    }

    // Messpunkte auf der Scheibe der Erde: Mitte, innerer und äußerer Ring
    static readonly Vector2[] EarthDisk = EarthSamples();

    static Vector2[] EarthSamples()
    {
        var spots = new Vector2[13];
        for (int i = 1; i < spots.Length; i++)
        {
            float turn = i * Mathf.PI / (i <= 4 ? 2 : 4),
                out_ = i <= 4 ? .45f : .88f;
            spots[i] = new Vector2(Sin(turn), Cos(turn)) * out_;
        }
        return spots;
    }

    /// <summary>Anteil der Erde, den man von eye aus sieht: nichts davor vom Gelände, Baum, Wrack, Bau oder der Figur.</summary>
    float EarthVisible(Vector3 eye)
    {
        Vector3 way = EarthWay(),
            side = Vector3.Cross(Vector3.up, way).normalized,
            up = Vector3.Cross(way, side);
        float radius = Mathf.Tan(cfg.earthRadius * Mathf.Deg2Rad);
        int free = 0;
        foreach (Vector2 spot in EarthDisk)
        {
            Vector3 ray = (way + (side * spot.x + up * spot.y) * radius).normalized;
            if (!Covered(eye, ray))
                free++;
        }
        return free / (float)EarthDisk.Length;
    }

    bool Covered(Vector3 eye, Vector3 ray)
    {
        const float reach = 70;
        // Gelände
        for (float t = 1.5f; t < reach; t += 1.5f)
        {
            Vector3 p = eye + ray * t;
            if (H(p.x, p.z) > p.y)
                return true;
        }
        // Wrack, Bauten und Stämme
        if (Segment(eye.x, eye.y, eye.z, ray.x * reach, ray.y * reach, ray.z * reach, .1f, false) < 1)
            return true;
        float flat = Mathf.Sqrt(ray.x * ray.x + ray.z * ray.z);
        if (flat < .01f)
            return false;
        float fx = ray.x / flat,
            fz = ray.z / flat,
            rise = ray.y / flat;
        // Baumkronen
        foreach (Thing t in rocks)
        {
            float along = (t.x - eye.x) * fx + (t.z - eye.z) * fz;
            if (along < 0 || along > reach || Abs((t.x - eye.x) * fz - (t.z - eye.z) * fx) > t.r + cfg.crownMargin + 1.6f * t.s)
                continue;
            float height = eye.y + along * rise;
            if (height > t.y + .3f && height < t.y + 5 * t.s + cfg.crownMargin)
                return true;
        }
        // Die Figur selbst
        float near = (bodyX - eye.x) * fx + (bodyZ - eye.z) * fz;
        if (near > 0 && Abs((bodyX - eye.x) * fz - (bodyZ - eye.z) * fx) < .45f)
        {
            float height = eye.y + near * rise;
            if (height > bodyY && height < bodyY + 1.95f)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Standort der Kamera für den Blick zur Erde. Verdeckt etwas die Erde, steigt sie so wenig wie nötig oder rückt
    /// zur Seite. Gerechnet wird einmal beim Start der Geste, ohne Zufall.
    /// </summary>
    Vector3 EarthViewSpot(Vector3 from)
    {
        Vector3 way = EarthWay(),
            side = Vector3.Cross(Vector3.up, way).normalized,
            best = from;
        float bestSeen = EarthVisible(from),
            bestCost = 0;
        if (bestSeen >= cfg.earthSeen)
            return from;
        for (float lift = 0; lift <= cfg.earthCamRise + .01f; lift += .75f)
        for (float aside = 0; aside <= cfg.earthCamAside + .01f; aside += 1.33f)
        for (int s = -1; s <= 1; s += 2)
        {
            float cost = lift + aside * 1.2f;
            if (cost <= 0 || bestSeen >= cfg.earthSeen && cost >= bestCost)
                continue;
            Vector3 spot = from + Vector3.up * lift + side * (aside * s);
            if (H(spot.x, spot.z) + .4f > spot.y)
                continue;
            float seen = EarthVisible(spot);
            bool better = bestSeen >= cfg.earthSeen
                ? seen >= cfg.earthSeen
                : seen > bestSeen + .001f || seen >= cfg.earthSeen;
            if (better)
                (best, bestSeen, bestCost) = (spot, seen, cost);
        }
        // Auch dichte Biome ohne seitliche Lücke: über die höchste Krone steigen.
        if (bestSeen < cfg.earthSeen)
        {
            float top = best.y;
            foreach (Thing tree in rocks)
                top = Max(top, tree.y + tree.s * 5 + cfg.crownMargin + .5f);
            float slope = Sin((cfg.earthHeight - cfg.earthRadius) * Mathf.Deg2Rad);
            Vector3 clear = new Vector3(best.x, top + 70 * Max(0, -slope), best.z);
            if (EarthVisible(clear) > bestSeen) return clear;
        }
        return best;
    }

    /// <summary>Legt beim ersten Mal die Materialien des Himmels an und hält die Kuppel hinter allem.</summary>
    void ReadyHeaven()
    {
        if (!skyEarth)
        {
            materials[1].SetInt("_ZWrite", 0); // die Kuppel darf Erde und Flugobjekte nicht verdecken
            materials[1].renderQueue = 1000;
            skyEarth = SkyMaterial(1001, false, true, false);
            skyVeil = SkyMaterial(1002, false, true, true);
            skyCraft = SkyMaterial(1003, true, false, false);
            skyStreak = SkyMaterial(1004, false, false, true);
        }
    }

    void DrawHeaven()
    {
        ReadyHeaven();
        Shader.SetGlobalFloat("_SkyStars", cfg.skyStars);
        SkyShade(skyEarth, EarthFar);
        SkyShade(skyVeil, EarthFar);
        SkyShade(skyCraft, CraftFar);
        SkyShade(skyStreak, CraftFar);
        if (LookSoak > .5f)
            return; // unter der Wolkendecke des Schrottplatzes gibt es keinen Himmel zu sehen
        var eye = new Vector3(cx, cy, cz);
        DrawEarth(eye);
        DrawSkyTraffic(eye);
        DrawShootingStars(eye);
    }

    void SkyShade(Material material, float far)
    {
        material.SetFloat("_Daylight", ShownDaylight);
        material.SetFloat("_Dusk", Dusk());
        material.SetVector("_Mood", new Vector4(leaf, dust, snow, tide));
        material.SetFloat("_SkyGlow", cfg.earthShine);
        // Tiefenwerte so weit nach hinten drücken, dass jedes Gelände davor bleibt
        material.SetFloat("_SkyDepth", .5f * far / Mathf.Max(viewCamera.farClipPlane, far));
        // Die Sonne der Erde steht schräg links über der Blickrichtung zu ihr
        Vector3 way = EarthWay(),
            side = Vector3.Cross(Vector3.up, way).normalized;
        material.SetVector("_SkySun", (-way * .55f - side * .75f + Vector3.up * .4f).normalized);
    }

    void SkyMesh(string id, Vector3 spot, Quaternion turn, Vector3 size, Material material)
    {
        if (meshes.TryGetValue(id, out Mesh mesh))
            Graphics.DrawMesh(
                mesh,
                Matrix4x4.TRS(spot, turn, size),
                material,
                0,
                viewCamera,
                0,
                null,
                false,
                false
            );
    }

    void DrawEarth(Vector3 eye)
    {
        if (cfg.earthRadius <= 0)
            return;
        Vector3 way = EarthWay();
        float radius = EarthFar * Sin(cfg.earthRadius * Mathf.Deg2Rad),
            spin = cfg.earthSpin * (mild ? .5f : 1) * clock;
        Quaternion axis = Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, cfg.earthTilt);
        Vector3 spot = eye + way * EarthFar;
        SkyMesh(
            "earth",
            spot,
            axis * Quaternion.Euler(0, cfg.earthFace - spin, 0),
            Vector3.one * radius,
            skyEarth
        );
        // Die Wolken ziehen etwas schneller als der Boden darunter
        SkyMesh(
            "earthClouds",
            spot,
            axis * Quaternion.Euler(0, cfg.earthFace - spin * 1.35f, 0),
            Vector3.one * radius,
            skyVeil
        );
    }

    void DrawSkyTraffic(Vector3 eye)
    {
        int count = Whole(cfg.skyTraffic * (mild ? .5f : 1));
        float pace = cfg.skySpeed * (mild ? .4f : 1);
        for (int i = 0; i < count; i++)
        {
            float period = Lerp(9, 30, Scatter(i * 13 + 1));
            float run = clock * pace / period + Scatter(i * 13 + 2);
            int pass = (int)run;
            float part = run - pass;
            int seed = i * 131 + pass % 997 * 17;
            int kind = (i + pass * 3) % SkyCraft.Length;
            float bearing = Scatter(seed + 3) * 360,
                height = Lerp(9, 55, Scatter(seed + 4)),
                sweep = Lerp(35, 110, Scatter(seed + 5)) * (Scatter(seed + 6) < .5f ? -1 : 1),
                climb = Lerp(-14, 14, Scatter(seed + 7));
            Vector3 way = SkyWay(bearing + sweep * part, height + climb * part),
                ahead = SkyWay(bearing + sweep * (part + .01f), height + climb * (part + .01f));
            float size =
                CraftFar
                * cfg.skyObjectSize
                * Mathf.Deg2Rad
                * Lerp(.6f, 1.5f, Scatter(seed + 8))
                * Sat(part * 8)
                * Sat((1 - part) * 8);
            Vector3 spot = eye + way * CraftFar;
            Quaternion course = Quaternion.LookRotation(ahead - way, Vector3.up),
                turn = course;
            if (kind == 2)
                turn *= Quaternion.Euler(Sin(clock * 3 + i) * 7, clock * 90, Cos(clock * 2 + i) * 7);
            else if (kind >= 4 && !mild)
                turn *= Quaternion.Euler(clock * (30 + i % 5 * 11), clock * 23, i * 40);
            SkyMesh(SkyCraft[kind], spot, turn, Vector3.one * size, skyCraft);
            float length = skyTrails[kind] * size * cfg.skyTrail;
            if (length > 0)
                SkyMesh(
                    "skyTrail",
                    spot - course * Vector3.forward * (size * .4f),
                    course,
                    new Vector3(size * .35f, size * .35f, length),
                    skyStreak
                );
        }
    }

    void DrawShootingStars(Vector3 eye)
    {
        float rate = cfg.skyShooting * (mild ? .4f : 1);
        if (rate <= 0)
            return;
        float gap = 60 / rate;
        const float life = .9f;
        int now = (int)(clock / gap);
        for (int k = now; k >= 0 && k > now - 2 - (int)(life / gap); k--)
        {
            int seed = k % 9973 * 29 + 5;
            float age = clock - (k + Scatter(seed)) * gap;
            if (age < 0 || age > life)
                continue;
            float part = age / life,
                bearing = Scatter(seed + 1) * 360,
                height = Lerp(16, 65, Scatter(seed + 2)),
                sweep = Lerp(-28, 28, Scatter(seed + 3)),
                drop = Lerp(8, 24, Scatter(seed + 4));
            Vector3 way = SkyWay(bearing + sweep * part, height - drop * part),
                ahead = SkyWay(bearing + sweep * (part + .02f), height - drop * (part + .02f));
            float bright = Sin(part * 3.1415927f) * (1 - .55f * ShownDaylight),
                width = .16f * bright;
            SkyMesh(
                "skyTrail",
                eye + way * CraftFar,
                Quaternion.LookRotation(ahead - way, Vector3.up),
                new Vector3(width, width, 3.2f * bright),
                skyStreak
            );
        }
    }
}
