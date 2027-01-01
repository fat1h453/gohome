using System.Collections.Generic;
using UnityEngine;

// Pausemenü in der Spielwelt: Die Figur nimmt das Rückengerät samt HP-Kugel ab und hält es vor sich. Das ausgeklappte
// Display wirft die Optionen als Hologramm in die Karte, die Kamera fährt über die rechte Schulter davor. Schließen läuft
// rückwärts. Die Projektion steht in Fernlicht.MenuHologram.cs, die Touch-Bedienung in Fernlicht.MenuTouch.cs.
//
// Ab dem Druck auf Escape gilt StatePaused, die Spieluhr steht. Die Fahrt läuft in echter Zeit über menuRide.
// Damit sich die Figur trotzdem bewegt, bekommt sie beim Zeichnen eine eigene Uhr, siehe DrawMenuPose.
// In der Luft, am Seil, beim Angeln, in engen Räumen und in Zwischensequenzen schwebt das Hologramm sofort vor der Kamera.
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
        menuBearing = MenuHeading;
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
        float si = Sin(MenuHeading),
            co = Cos(MenuHeading);
        for (float ahead = .4f; ahead < 1; ahead += .4f)
            if (H(x + si * ahead, z + co * ahead) > y + .75f)
                return false;
        // Die Kamera steht am Ende rechts hinter der Figur
        MenuView(out Vector3 eye, out Vector3 centre, out _, out _);
        float head = y + 1.35f;
        return Segment(x, y + 1.15f, z, si * .95f, 0, co * .95f, .2f, false) >= 1
            && Segment(x, head, z, eye.x - x, eye.y - head, eye.z - z, .15f, true) >= 1
            && Segment(eye.x, eye.y, eye.z, centre.x - eye.x, centre.y - eye.y, centre.z - eye.z, .15f, true) >= 1
            && H(eye.x, eye.z) < eye.y - .25f;
    }

    /// <summary>Treibt die Fahrt in echter Zeit voran, einmal je Bild.</summary>
    void TickMenuRide(float dt)
    {
        menuFloat =
            MenuProjected && !rideActive ? Sat(menuFloat + dt / Max(.01f, cfg.menuFloatTime)) : 0;
        TickTouch(Min(dt, .05f));
        if (!rideActive)
        {
            if (MenuProjected)
                rideClock += Min(dt, .05f); // Zeilen und Flackern der schwebenden Tafel
            return;
        }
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
            (rideWay > 0 ? cfg.menuOpenTime : cfg.menuCloseTime) * (mild ? cfg.menuMildTime : 1) / (quitting ? Max(.05f, cfg.quitPace) : 1);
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
        float face = GoingToSleep ? FarewellFace() : dir + Delta(MenuHeading - dir) * RidePart(0, .35f);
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
        // Sobald die Projektion steht, folgt der Blick dem Finger
        float watch = RidePart(.62f, .9f);
        headNod.Aim(Lerp(.1f + .34f * carry, .1f - .35f * touchNow.y, watch), grab);
        headTurn.Aim(Lerp(.3f * swing, .22f + .3f * touchNow.x, watch), grab);
        headTilt.Aim(0, grab);
        Matrix4x4 pack = PackPose(carry);
        // Rechts greift unter das Gerät und führt es um den Körper, links übernimmt es. Danach ist die rechte Hand frei
        // und bleibt im Menü unsichtbar, siehe MenuArmHidden.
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
    Vector3 GlassPlace => new Vector3(cfg.menuHoldSide, cfg.menuHoldHeight, cfg.menuHoldFront);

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
        DrawPackRope(suit);
        DrawBananaOnPack(0);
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
    /// Kamerafahrt, läuft direkt nach CameraPose: über die rechte Schulter vor das Hologramm.
    /// Mit "Reduce camera motion" springt die Kamera in der Mitte der Fahrt hinter einer Blende, siehe DrawMenuVeil.
    /// </summary>
    void RideCamera(float aspect)
    {
        float q = !rideActive || InGameView ? 0 : mild ? (menuRide >= .5f ? 1 : 0) : RidePart(.12f, .92f);
        if (q <= 0)
            return;
        MenuView(out Vector3 end, out Vector3 centre, out float heading, out float tilt);
        menuClearing = (end + centre) * .5f;
        fov = Lerp(fov, cfg.menuFov, q);
        Vector3 start = new Vector3(cx, cy, cz),
            way = end - start,
            at = Hermite(start, way * .6f, end, (centre - end) * .9f, q);
        at.y = Max(at.y, H(at.x, at.z) + .2f);
        cx = at.x;
        cy = at.y;
        cz = at.z;
        ang += Delta(heading - ang) * q;
        pan = Lerp(pan, tilt, q);
        roll *= 1 - q;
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
}
