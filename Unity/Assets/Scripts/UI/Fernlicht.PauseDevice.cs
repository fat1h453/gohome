using System.Collections.Generic;
using UnityEngine;

// Pausemenü in der Spielwelt: Die Figur nimmt das Rückengerät samt HP-Kugel ab, hält es vor sich und schaut auf das
// ausgeklappte Display. Die Kamera fährt hinein, dann erscheinen die Optionen in 2D. Schließen läuft rückwärts.
//
// Ab dem Druck auf Escape gilt StatePaused, die Spieluhr steht. Die Fahrt läuft in echter Zeit über menuRide.
// Damit sich die Figur trotzdem bewegt, bekommt sie beim Zeichnen eine eigene Uhr, siehe DrawMenuPose.
// In der Luft, am Seil, beim Angeln, in engen Räumen und in Zwischensequenzen erscheinen die Optionen sofort.
// Das Display baut Blender/build_menu_device.py, das Rückengerät ist das der Figur (harness0 und harness1).
public sealed partial class Fernlicht
{
    static readonly Vector3 PackCentre = new Vector3(0, .385f, -.32f); // Mitte des Rückengeräts, ab der Hüfte
    static readonly Vector3 HingePlace = new Vector3(0, .37f, -.14f); // Scharnier des Displays am Gerät
    static readonly Vector3 GlassCentre = new Vector3(0, .142f, -.021f); // Mitte der Scheibe, ab dem Scharnier
    const float GlassWidth = .32f,
        GlassHeight = .2f;

    bool rideActive; // das Gerät ist abgenommen oder auf dem Weg
    int rideWay; // 1 = öffnet, -1 = schließt, 0 = Optionen sind offen
    float menuRide; // Fortschritt von 0 bis 1
    float rideClock; // Uhr der Figur während der Pause
    Matrix4x4 glassWorld = Matrix4x4.identity; // Display in der Welt, aus dem letzten Bild

    /// <summary>Abschnitt der Fahrt als weicher Verlauf von 0 bis 1.</summary>
    float RidePart(float from, float to) =>
        InGameView ? 0 : Curve(Sat((menuRide - from) / (to - from)));

    /// <summary>Debug-Menü und Anzeigen-Editor zeigen das Spiel wie bisher, auch wenn das Gerät abgenommen ist.</summary>
    bool InGameView => debugOpen || hudEditing;

    /// <summary>
    /// Escape, Menütaste oder "Resume". Liefert false, wenn die Pause ohne Fahrt sofort wechseln soll.
    /// Während der Fahrt kehrt jeder Druck die Richtung um, so kann sich nichts verklemmen.
    /// </summary>
    bool SteerMenuRide()
    {
        if (state == StatePaused && rideActive)
        {
            rideWay = rideWay < 0 ? 1 : -1;
            Sound(rideWay > 0 ? "menuOpen" : "menuClose", .5f);
            return true;
        }
        if (state != StatePlaying || !RoomForDevice())
            return false;
        SwitchPause();
        rideActive = true;
        rideWay = 1;
        menuRide = 0;
        rideClock = bodyClock;
        Sound("menuOpen", .5f);
        return true;
    }

    /// <summary>Steht die Figur sicher und ist vor und neben ihr Platz für Gerät und Kamera?</summary>
    bool RoomForDevice()
    {
        if (
            cfg.menuRide < .5f
            || !grounded
            || grapple > 0
            || Fallen
            || Casting
            || catchTime > 0
            || cfg.distance * cameraReach < 1.1f
        )
            return false;
        float si = Sin(yaw),
            co = Cos(yaw);
        for (float ahead = .4f; ahead < 1; ahead += .4f)
            if (H(x + si * ahead, z + co * ahead) > y + .75f)
                return false;
        return Segment(x, y + 1.15f, z, si * .95f, 0, co * .95f, .2f, false) >= 1
            && Segment(x, y + 1.15f, z, co * .65f, 0, -si * .65f, .15f, false) >= 1;
    }

    /// <summary>Treibt die Fahrt in echter Zeit voran, einmal je Bild.</summary>
    void TickMenuRide(float dt)
    {
        if (!rideActive)
            return;
        // Eine neue Welt oder das Debug-Menü kann die Pause an der Fahrt vorbei beenden
        if (state != StatePaused)
        {
            EndMenuRide();
            return;
        }
        dt = Min(dt, .05f);
        rideClock += dt;
        if (rideWay == 0 || InGameView)
            return;
        float seconds =
            (rideWay > 0 ? cfg.menuOpenTime : cfg.menuCloseTime) * (mild ? cfg.menuMildTime : 1);
        menuRide = Mathf.Clamp01(menuRide + rideWay * dt / Max(.001f, seconds));
        if (rideWay > 0 && menuRide >= 1)
            rideWay = 0;
        else if (rideWay < 0 && menuRide <= 0)
        {
            if (quitting)
            {
                BeginSleep(); // siehe UI/Fernlicht.Farewell.cs
                return;
            }
            EndMenuRide();
            SwitchPause();
        }
    }

    void EndMenuRide()
    {
        rideActive = false;
        rideWay = 0;
        menuRide = 0;
        bodyClock = clock; // die Figur läuft mit der Spieluhr weiter, ohne Sprung in der Haltung
    }

    /// <summary>
    /// Zeichnet die Figur während der Pause mit eigener Uhr und im Stand. Federn, Füße und Atmung bewegen sich dadurch
    /// wie im Spiel, die Spielwerte bleiben unberührt. Liefert false, solange das Gerät auf dem Rücken ist.
    /// </summary>
    bool DrawMenuPose(float a, float h, float c, int suit)
    {
        if (!rideActive && !GoingToSleep)
            return false;
        float realClock = clock,
            realU = u,
            realW = w,
            realWalk = walkRate;
        clock = rideClock;
        u = w = walkRate = 0;
        dropTimer = 1; // Tropfen blieben in der Pause in der Luft hängen
        float face = GoingToSleep ? FarewellFace() : dir + Delta(yaw - dir) * RidePart(0, .35f);
        DrawExplorer(a, h, c, face, suit);
        clock = realClock;
        u = realU;
        w = realW;
        walkRate = realWalk;
        return true;
    }

    /// <summary>Haltung beim Abnehmen und Halten, letzte Schicht in PoseBody.</summary>
    void PoseMenu()
    {
        float grab = rideActive ? RidePart(0, .2f) : 0;
        if (grab <= 0)
            return;
        float carry = RidePart(.14f, .62f),
            swing = Sin(carry * 3.1415927f);
        torsoLean.Aim(.05f + .1f * swing, grab);
        torsoRoll.Aim(-.06f * swing, grab);
        torsoTwist.Aim(.38f * swing, grab);
        headNod.Aim(.1f + .34f * carry, grab);
        headTurn.Aim(.3f * swing, grab);
        headTilt.Aim(0, grab);
        Matrix4x4 pack = PackPose(carry);
        // Rechts greift unter das Gerät und führt es um den Körper, links fasst vorne mit an
        float slide = Curve(Sat(carry * 1.6f));
        Vector3 right = Vector3.Lerp(
            new Vector3(.06f, .13f, -.28f),
            new Vector3(-.2f, .3f, -.25f),
            slide
        );
        ReachLocal(1, pack.MultiplyPoint3x4(right), grab);
        ReachLocal(-1, pack.MultiplyPoint3x4(new Vector3(.2f, .3f, -.25f)), RidePart(.36f, .6f));
        arms[0].swing.Aim(-.15f, grab * (1 - RidePart(.3f, .5f)));
    }

    /// <summary>Drehung des gehaltenen Geräts: Rückseite zur Figur, zum Gesicht geneigt.</summary>
    Quaternion PackTurn(float carry) =>
        Quaternion.Euler(cfg.menuHoldTilt * carry, 0, 0) * Quaternion.Euler(0, -180 * carry, 0);

    /// <summary>Ort der Scheibe vor der Brust, im Koordinatensystem des Oberkörpers.</summary>
    Vector3 GlassPlace => new Vector3(0, cfg.menuHoldHeight, cfg.menuHoldFront);

    /// <summary>
    /// Lage des Rückengeräts im Koordinatensystem des Oberkörpers. 0 = auf dem Rücken, 1 = vor der Brust.
    /// Dazwischen wandert es rechts um den Körper.
    /// </summary>
    Matrix4x4 PackPose(float carry)
    {
        Quaternion held = PackTurn(1),
            turn = PackTurn(carry);
        // Das Display steht um 180 Grad gedreht am Gerät, seine Scheibe zeigt also nach vorne (+z)
        var glass = HingePlace + new Vector3(0, GlassCentre.y, -GlassCentre.z);
        Vector3 end = GlassPlace - held * glass + held * PackCentre,
            centre = Vector3.Lerp(PackCentre, end, carry);
        float side = Sin(carry * 3.1415927f);
        centre.x += .56f * side;
        centre.y += .1f * side;
        return Matrix4x4.TRS(centre - turn * PackCentre, turn, Vector3.one);
    }

    /// <summary>
    /// Zeichnet das abgenommene Gerät samt Anzeigen und Display. Die Gurte bleiben am Körper. Liefert false, wenn es
    /// auf dem Rücken sitzt und wie immer gezeichnet werden soll.
    /// </summary>
    bool DrawPackInHands(int suit)
    {
        float carry = rideActive ? RidePart(.14f, .62f) : 0;
        if (carry <= 0)
            return false;
        Matrix4x4 torso = parent;
        parent = torso * Matrix4x4.Translate(Vector3.up * (PackLift(suit) * (1 - carry))) * PackPose(carry);
        ApplyPackColor();
        Part(HarnessModels[suit], 0, 0, 0, 0, 0);
        orbWorld = parent.MultiplyPoint3x4(new Vector3(0, .432f, -.466f));
        DrawGear(suit, 0);
        float open = RidePart(.5f, .8f);
        parent *= Matrix4x4.TRS(
            HingePlace,
            Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-172 * (1 - open), 0, 0),
            Vector3.one * Lerp(.35f, 1, open * 2)
        );
        glassWorld = parent;
        if (open > 0)
            Put("newMenuScreen", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = torso;
        return true;
    }

    /// <summary>
    /// Teilt das Rückengerät beim Laden in das abnehmbare Gerät (pack) und die Gurte (strap). Zusammenhängende Teile
    /// bleiben ganz: Was mit seiner Mitte hinter dem Rücken liegt, gehört zum Gerät.
    /// </summary>
    void SplitHarness(string id, Vector3[] points, Color32[] colors, int[] triangles)
    {
        if (id != "harness0" && id != "harness1")
            return;
        // Flächen haben eigene Punkte, deshalb gelten gleiche Orte als ein Punkt
        var first = new Dictionary<Vector3, int>();
        var group = new int[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            if (!first.TryGetValue(points[i], out int same))
                first[points[i]] = same = i;
            group[i] = same;
        }
        int Find(int i)
        {
            while (group[i] != i)
                i = group[i] = group[group[i]];
            return i;
        }
        for (int i = 0; i < triangles.Length; i += 3)
        for (int k = 1; k < 3; k++)
            group[Find(triangles[i + k])] = Find(triangles[i]);
        var low = new float[points.Length];
        var high = new float[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            low[i] = float.MaxValue;
            high[i] = float.MinValue;
        }
        for (int i = 0; i < points.Length; i++)
        {
            int at = Find(i);
            low[at] = Min(low[at], points[i].z);
            high[at] = Max(high[at], points[i].z);
        }
        var parts = new[] { new List<int>(), new List<int>() };
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int at = Find(triangles[i]);
            List<int> part = parts[low[at] + high[at] < -.34f ? 0 : 1];
            for (int k = 0; k < 3; k++)
                part.Add(triangles[i + k]);
        }
        for (int i = 0; i < 2; i++)
        {
            string name = (i == 0 ? "pack" : "strap") + id[7];
            var mesh = new Mesh
            {
                name = name,
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                vertices = points,
                colors32 = colors,
                triangles = parts[i].ToArray(),
            };
            mesh.UploadMeshData(true);
            meshes[name] = mesh;
        }
    }

    /// <summary>
    /// Kamerafahrt, läuft direkt nach CameraPose: über die rechte Schulter vor die Scheibe, bis sie das Bild füllt.
    /// Mit "Reduce camera motion" bleibt die Kamera stehen, dafür blendet das Menü über, siehe DrawPauseMenu.
    /// </summary>
    void RideCamera(float aspect)
    {
        float q = rideActive && !mild ? RidePart(.2f, 1) : 0;
        if (q <= 0)
            return;
        fov = Lerp(fov, cfg.menuFov, q);
        float half = Mathf.Tan(cfg.menuFov * .5f * Mathf.Deg2Rad),
            near = Min(GlassHeight, GlassWidth / aspect) * .5f / half * .97f;
        Vector3 centre = torsoMatrix.MultiplyPoint3x4(GlassPlace),
            toFace = torsoMatrix.MultiplyVector(
                Quaternion.Euler(cfg.menuHoldTilt, 0, 0) * Vector3.back
            ),
            start = new Vector3(cx, cy, cz),
            end = centre + toFace * near;
        // Wegpunkt rechts vor dem Kopf, weit genug weg für Kapuze und Mütze (Abstand überall über 13 cm). Er dreht
        // sich nicht mit dem Oberkörper, sonst schwankt die Kamera mit.
        Quaternion steady = Rotation(yaw, 0, 0);
        Vector3 beside = new Vector3(x, y + .876f, z) + steady * new Vector3(.66f, .95f, .3f),
            along = steady * new Vector3(-.1f, -.2f, .6f);
        const float split = .62f;
        Vector3 at =
            q < split
                ? Hermite(
                    start,
                    (beside - start) * .7f,
                    beside,
                    along * (split / (1 - split)),
                    q / split
                )
                : Hermite(beside, along, end, toFace * -.3f, (q - split) / (1 - split));
        cx = at.x;
        cy = at.y;
        cz = at.z;
        Vector3 way = centre - at;
        float look = Curve(Sat(q * 1.7f));
        ang += Delta(Atan2(way.x, way.z) - ang) * look;
        pan = Lerp(pan, Atan2(-way.y, Dist(way.x, way.z)), look);
        roll *= 1 - look;
    }

    /// <summary>Weiche Kurve von a nach b mit den Geschwindigkeiten goA und goB an den Enden.</summary>
    static Vector3 Hermite(Vector3 a, Vector3 goA, Vector3 b, Vector3 goB, float t)
    {
        float t2 = t * t,
            t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * a
            + (t3 - 2 * t2 + t) * goA
            + (3 * t2 - 2 * t3) * b
            + (t3 - t2) * goB;
    }

    /// <summary>
    /// Zeichnet die Optionen. Auf den letzten Metern der Fahrt liegen sie schon auf dem Display und wachsen mit ihm,
    /// lassen sich aber erst bedienen, wenn die Kamera angekommen ist.
    /// </summary>
    void DrawPauseMenu()
    {
        UseTheme(menuTheme);
        if (!rideActive || rideWay == 0)
        {
            if (rideActive && mild)
                CoverWithGlass(1);
            DrawOptions();
            return;
        }
        float shown = RidePart(mild ? .6f : .78f, 1);
        if (shown <= 0 || Event.current.type != EventType.Repaint)
            return;
        // Während der Fahrt darf kein Druck durchkommen
        menuSubmit = menuReset = false;
        menuAdjust = menuTab = 0;
        Matrix4x4 before = GUI.matrix;
        if (mild)
            CoverWithGlass(shown);
        else
            GUI.matrix = before * GlassOnScreen();
        uiAlpha = shown;
        DrawOptions();
        uiAlpha = 1;
        GUI.matrix = before;
    }

    void CoverWithGlass(float alpha)
    {
        Color glass = Tone(cfg.menuHue, .72f, .055f);
        glass.a = alpha * .94f;
        Fill(new Rect(0, 0, ScreenW, ScreenH), glass);
    }

    /// <summary>Bildet den ganzen Bildschirm auf die Scheibe ab, wie die Kamera sie gerade sieht.</summary>
    Matrix4x4 GlassOnScreen()
    {
        Vector3 up = new Vector3(0, GlassHeight * .5f, 0),
            middle = viewCamera.WorldToViewportPoint(glassWorld.MultiplyPoint3x4(GlassCentre)),
            top = viewCamera.WorldToViewportPoint(glassWorld.MultiplyPoint3x4(GlassCentre + up)),
            bottom = viewCamera.WorldToViewportPoint(glassWorld.MultiplyPoint3x4(GlassCentre - up));
        if (middle.z <= 0)
            return Matrix4x4.identity;
        // Am Ziel ragt die Scheibe etwas über das Bild hinaus. Dort muss genau die Größe 1 herauskommen.
        float aspect = ScreenW / ScreenH,
            full = Max(1, GlassHeight / (GlassWidth / aspect)) / .97f,
            size = Mathf.Clamp((top.y - bottom.y) / full, .02f, 1.2f);
        var centre = new Vector3(ScreenW * .5f, ScreenH * .5f);
        var place = new Vector3(middle.x * ScreenW, (1 - middle.y) * ScreenH);
        // Der letzte Rest gleitet auf die Bildmitte, damit die fertige Ansicht nicht springt
        float settle = Curve(Sat((menuRide - .9f) * 10));
        place = Vector3.Lerp(place, centre, settle);
        size = Lerp(size, 1, settle);
        return Matrix4x4.Translate(place)
            * Matrix4x4.Scale(new Vector3(size, size, 1))
            * Matrix4x4.Translate(-centre);
    }
}
