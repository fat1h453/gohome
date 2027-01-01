using System.Collections.Generic;
using UnityEngine;

// Das Pausemenü als Hologramm in der Spielwelt.
//
// OnGUI zeichnet die Optionen in ein eigenes Bild (menuPicture) statt auf den Schirm. DrawMenuProjection zeigt dieses Bild
// auf einer Tafel in der Welt, der Hintergrund ist die angehaltene Karte. Schaltflächen und Reglergriffe stehen als
// Körper vor der Tafel (2.5D), dahinter liegt eine zweite Ebene als Rückwand.
//   Mit Rückengerät: Die Tafel schwebt vor der Figur, das ausgeklappte Display wirft sie als Lichtstrahl.
//   Ohne Platz dafür (Luft, Seil, Wasser, Zwischensequenz): Sie schwebt vor der Kamera, ebenfalls mit der Karte dahinter.
// Die Maus trifft die Tafel über einen Strahl der Kamera, siehe MenuPoint. Der Controller wählt wie bisher aus.
// Regler: Debug-Seite Menu Hologram.
public sealed partial class Fernlicht
{
    /// <summary>Erhabene Fläche der Optionen in Bildpunkten von menuPicture.</summary>
    struct MenuBlock
    {
        public Rect area;
        public float lift; // Höhe über der Tafel als Anteil von menuDepth
        public bool bright;
    }

    RenderTexture menuPicture; // Optionen dieses Bildes
    bool menuCapture; // DrawPlate merkt sich gerade erhabene Flächen
    readonly List<MenuBlock> menuBlocks = new List<MenuBlock>();
    Rect menuWindow; // Fenster der Optionen in menuPicture
    Matrix4x4 menuPlane = Matrix4x4.identity; // Tafel in der Welt: x rechts, y oben, z vom Betrachter weg, ohne Größe
    float menuTall; // Höhe der Tafel für das ganze Bild (m)
    float menuFloat; // Aufbau der schwebenden Tafel, 0 bis 1
    float menuSeen; // MenuShown dieses Bildes
    Material menuMaterial;
    Mesh menuMesh,
        menuBeam;
    readonly List<Vector3> menuPoints = new List<Vector3>();
    readonly List<Vector2> menuUv = new List<Vector2>(),
        menuKind = new List<Vector2>();
    readonly List<Color> menuTone = new List<Color>();
    readonly List<int> menuFaces = new List<int>();

    /// <summary>Die Optionen stehen als Hologramm in der Welt, bedienbar oder noch auf dem Weg.</summary>
    bool MenuProjected =>
        state == StatePaused && !InGameView && (rideActive || !quitting && !GoingToSleep);

    /// <summary>Sichtbarkeit der Tafel von 0 bis 1.</summary>
    float MenuShown =>
        !MenuProjected ? 0
        : !rideActive ? (Application.isBatchMode ? 1 : Curve(menuFloat))
        : rideWay == 0 ? 1
        : RidePart(mild ? .55f : .66f, 1);

    // ---------------------------------------------------------------- Lage

    /// <summary>Drehpunkt der Figur ohne Atmung und Schwanken, sonst zitterte die Tafel mit.</summary>
    Matrix4x4 MenuGround =>
        Matrix4x4.TRS(
            new Vector3(x, y + .876f - .3f * crouch, z),
            Rotation(MenuHeading, 0, 0),
            Vector3.one
        );

    // Beim Öffnen festhalten, sonst dreht die Menüfahrt ihr eigenes Ziel weiter.
    float menuBearing;
    float MenuHeading
    {
        get
        {
            if (rideActive)
                return menuBearing;
            Vector3 forward = viewCamera.transform.forward;
            return forward.x * forward.x + forward.z * forward.z > .0001f ? Atan2(forward.x, forward.z) : yaw;
        }
    }

    /// <summary>Kameraplatz am Ziel der Fahrt: rechts hinter der Figur, die Tafel füllt das Bild bis menuFill.</summary>
    void MenuView(out Vector3 eye, out Vector3 centre, out float heading, out float tilt)
    {
        heading = MenuHeading - cfg.menuSide * Mathf.Deg2Rad;
        tilt = cfg.menuUp * Mathf.Deg2Rad;
        centre = MenuGround.MultiplyPoint3x4(
            new Vector3(cfg.menuRight + (coat ? cfg.menuHood : 0), cfg.menuHeight, cfg.menuAhead)
        );
        float away = cfg.menuTall * .5f / Mathf.Tan(cfg.menuFov * .5f * Mathf.Deg2Rad) / cfg.menuFill;
        eye = centre - Rotation(heading, tilt, 0) * Vector3.forward * away;
    }

    /// <summary>Legt die Tafel für dieses Bild fest. Läuft nach View, damit die Kamera feststeht.</summary>
    void PlaceMenu()
    {
        Quaternion lean = Quaternion.Euler(-cfg.menuTilt, cfg.menuTurn, 0),
            shaken = Quaternion.Euler(0, MenuJolt * 5, MenuJolt * -1.5f);
        if (rideActive)
        {
            MenuView(out _, out Vector3 centre, out float heading, out float tilt);
            menuTall = cfg.menuTall;
            menuPlane = Matrix4x4.TRS(
                centre,
                Rotation(heading, tilt, 0) * lean * shaken,
                Vector3.one
            );
        }
        else
        {
            Transform eye = viewCamera.transform;
            menuTall =
                2 * cfg.menuNear * Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad) * cfg.menuFill;
            menuPlane = Matrix4x4.TRS(
                eye.position + eye.forward * cfg.menuNear,
                eye.rotation * lean * shaken,
                Vector3.one
            );
        }
        menuPlane *= Matrix4x4.Translate(new Vector3(-Abs(MenuJolt) * .02f * menuTall, 0, 0));
    }

    /// <summary>Ort auf der Tafel in der Welt. at in Bildpunkten, lift in Metern zum Betrachter hin.</summary>
    Vector3 MenuWorld(Vector2 at, float lift) =>
        menuPlane.MultiplyPoint3x4(
            new Vector3(
                (at.x / ScreenW - .5f) * menuTall * ScreenW / ScreenH,
                (.5f - at.y / ScreenH) * menuTall,
                -lift
            )
        );

    float MenuLift => cfg.menuDepth * .001f * menuTall / .5f;

    /// <summary>Rechnet einen Punkt des Bildschirms in einen Punkt der Optionen um, in der Ebene der Schaltflächen.</summary>
    Vector2 MenuPoint(Vector2 mouse)
    {
        Transform eye = viewCamera.transform;
        float half = Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        Matrix4x4 local = menuPlane.inverse;
        Vector3 from = local.MultiplyPoint3x4(eye.position),
            way = local.MultiplyVector(
                eye.rotation
                    * new Vector3(
                        (mouse.x / ScreenW * 2 - 1) * half * ScreenW / ScreenH,
                        (1 - mouse.y / ScreenH * 2) * half,
                        1
                    )
            );
        if (Abs(way.z) < .0001f || menuTall <= 0)
            return new Vector2(-9999, -9999);
        Vector3 hit = from + way * ((-MenuLift - from.z) / way.z);
        return new Vector2(
            (hit.x / (menuTall * ScreenW / ScreenH) + .5f) * ScreenW,
            (.5f - hit.y / menuTall) * ScreenH
        );
    }

    /// <summary>Gegenrichtung zu MenuPoint, für Prüfungen.</summary>
    Vector2 MenuOnScreen(Vector2 at)
    {
        Transform eye = viewCamera.transform;
        Vector3 seen = Quaternion.Inverse(eye.rotation) * (MenuWorld(at, MenuLift) - eye.position);
        float half = Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        return new Vector2(
            (seen.x / seen.z / half * ScreenH / ScreenW + 1) * .5f * ScreenW,
            (1 - seen.y / seen.z / half) * .5f * ScreenH
        );
    }

    /// <summary>
    /// Gras, Büsche und Tiere zwischen Kamera und Tafel würden die Optionen verdecken. Sie bleiben ungezeichnet, solange das
    /// Menü offen ist.
    /// </summary>
    bool HiddenByMenu(float a, float c)
    {
        if (!rideActive || InGameView || RidePart(.3f, 1) <= 0)
            return false;
        return Dist(a - menuClearing.x, c - menuClearing.z) < cfg.menuClear;
    }

    Vector3 menuClearing; // Mitte zwischen Kamera und Tafel

    // ---------------------------------------------------------------- Bild der Optionen

    /// <summary>Zeichnet die Optionen in menuPicture. Mausereignisse rechnet es vorher auf die Tafel um.</summary>
    void DrawPauseMenu()
    {
        UseTheme(menuTheme);
        bool open = !rideActive || rideWay == 0;
        Event e = Event.current;
        if (!open)
        {
            if (e.type != EventType.Repaint)
                return;
            // Während der Fahrt darf kein Druck durchkommen
            menuSubmit = menuReset = false;
            menuAdjust = menuTab = 0;
        }
        Vector2 mouse = e.mousePosition;
        if (e.type != EventType.Layout && !uiFlatTest)
            e.mousePosition = MenuPoint(mouse);
        if (e.type == EventType.Repaint)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = MenuPicture();
            GL.Clear(true, true, Color.clear);
            Matrix4x4 scaled = GUI.matrix;
#if UNITY_EDITOR
            // Nach dem Wechsel des Ziels rechnet der Editor die Anzeigeskalierung von Windows ein, im Spiel ist sie immer 1
            GUI.matrix =
                scaled * Matrix4x4.Scale(Vector3.one / Max(.1f, UnityEditor.EditorGUIUtility.pixelsPerPoint));
#endif
            menuBlocks.Clear();
            menuScreens.Clear();
            menuCapture = true;
            DrawOptions();
            // Der Schriftzug gehört zur projizierten Tafel und bleibt über dem Teller lesbar.
            DrawButterText();
            menuCapture = false;
            GUI.matrix = scaled;
            RenderTexture.active = before;
            DrawMenuVeil();
        }
        else
        {
            menuTouching = true;
            DrawOptions();
        }
        menuTouching = false;
        if (e.type != EventType.Used)
            e.mousePosition = mouse;
    }

    static bool uiFlatTest; // Prüfungen klicken direkt auf Bildpunkte der Optionen

    RenderTexture MenuPicture()
    {
        int w = Mathf.Max(16, (int)ScreenW),
            h = Mathf.Max(16, (int)ScreenH);
        if (menuPicture && (menuPicture.width != w || menuPicture.height != h))
        {
            menuPicture.Release();
            Discard(menuPicture);
            menuPicture = null;
        }
        if (!menuPicture)
            menuPicture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                name = "Menu picture",
                hideFlags = HideFlags.HideAndDontSave,
            };
        if (!menuPicture.IsCreated())
            menuPicture.Create();
        return menuPicture;
    }

    /// <summary>Mit "Reduce camera motion" springt die Kamera hinter einer kurzen Blende statt zu fahren.</summary>
    void DrawMenuVeil()
    {
        if (!mild || !rideActive || rideWay == 0)
            return;
        float dark = Curve(Sat(1.25f - Abs(menuRide - .5f) * 5));
        Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
    }

    /// <summary>DrawPlate meldet hier, was vor der Tafel stehen soll.</summary>
    void RaisePlate(Rect area, GUIStyle plate)
    {
        if (plate == platePanel)
            menuWindow = area;
        float lift =
            plate == plateKnob ? 1.45f
            : plate == platePrimary ? 1.15f
            : plate == plateHover ? 1.1f
            : plate == plateButton ? .85f
            : 0;
        if (lift > 0)
            menuBlocks.Add(
                new MenuBlock
                {
                    area = area,
                    lift = lift,
                    bright = plate == platePrimary || plate == plateKnob,
                }
            );
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Tafel, erhabene Flächen, Lichtstrahl, Monitore und die schwebende Hand. Letzter Teil von DrawScene.</summary>
    void DrawMenuProjection()
    {
        if (!MenuProjected)
            return;
        PlaceMenu();
        float shown = MenuShown;
        if (shown <= .001f || !menuPicture)
            return;
        if (!menuMaterial)
        {
            menuMaterial = new Material(Resources.Load<Shader>("MenuHologram"))
            {
                name = "Menu hologram",
                hideFlags = HideFlags.HideAndDontSave,
            };
            menuMesh = HoloMesh("Menu panel");
            menuMesh.MarkDynamic();
            menuBeam = HoloMesh("Menu light");
            menuBeam.MarkDynamic();
        }
        if (holoMaterials == null)
            InitializeTerminal();
        Color edge = Tone(cfg.menuTrimHue, .72f, 1);
        float flicker =
            1 - (flashes ? cfg.menuFlicker : 0) * (.04f + .04f * Sin(rideClock * 51) * Sin(rideClock * 13.7f));
        menuMaterial.SetTexture("_MainTex", menuPicture);
        menuMaterial.SetFloat("_Power", cfg.menuBright * flicker);
        menuMaterial.SetFloat("_Glass", cfg.menuGlass);
        menuMaterial.SetFloat("_Scan", cfg.menuScan);
        menuMaterial.SetFloat("_Phase", rideClock);
        menuMaterial.SetFloat("_Jitter", flashes && !mild ? Abs(MenuJolt) : 0);
        menuMaterial.SetFloat("_Edge", cfg.menuEdge);
        menuMaterial.SetFloat("_Aspect", ScreenW / ScreenH);
        menuMaterial.SetColor("_Tint", edge);
        menuMaterial.SetVector(
            "_Window",
            new Vector4(
                menuWindow.xMin / ScreenW,
                1 - menuWindow.yMax / ScreenH,
                menuWindow.xMax / ScreenW,
                1 - menuWindow.yMin / ScreenH
            )
        );
        menuMaterial.SetVector("_Touch", TouchRipple());
        BuildMenuMesh(shown, edge);
        if (rideActive && cfg.menuBeamLight > 0)
            BuildMenuBeam(shown);
        DrawMenuMesh(menuMesh);
        DrawMonitors(shown);
        DrawDial(shown);
        if (butterClock < 0 || butterClock > cfg.butterTime)
            DrawFloatingHand();
        DrawButter();
    }

    void DrawMenuMesh(Mesh mesh) =>
        Graphics.DrawMesh(
            mesh,
            Matrix4x4.identity,
            menuMaterial,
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

    void ClearMenuMesh()
    {
        menuPoints.Clear();
        menuUv.Clear();
        menuKind.Clear();
        menuTone.Clear();
        menuFaces.Clear();
    }

    void MenuQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Vector2 kind, Color near, Color far)
    {
        int at = menuPoints.Count;
        menuPoints.Add(a);
        menuPoints.Add(b);
        menuPoints.Add(c);
        menuPoints.Add(d);
        menuUv.Add(uv.min);
        menuUv.Add(new Vector2(uv.xMax, uv.yMin));
        menuUv.Add(uv.max);
        menuUv.Add(new Vector2(uv.xMin, uv.yMax));
        for (int i = 0; i < 4; i++)
            menuKind.Add(kind);
        menuTone.Add(near);
        menuTone.Add(near);
        menuTone.Add(far);
        menuTone.Add(far);
        foreach (int i in quadCorners)
            menuFaces.Add(at + i);
    }

    void FinishMenuMesh(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(menuPoints);
        mesh.SetUVs(0, menuUv);
        mesh.SetUVs(1, menuKind);
        mesh.SetColors(menuTone);
        mesh.SetTriangles(menuFaces, 0);
        mesh.RecalculateBounds();
    }

    /// <summary>Bildausschnitt der Optionen als Fläche in der Welt. Beim Aufbau wächst er aus der unteren Kante.</summary>
    void MenuSlice(Rect area, float lift, float shown, Color tone, float seam = 0)
    {
        Vector3 At(float px, float py) => MenuWorld(Unfold(new Vector2(px, py), shown), lift);
        MenuQuad(
            At(area.xMin, area.yMax),
            At(area.xMax, area.yMax),
            At(area.xMax, area.yMin),
            At(area.xMin, area.yMin),
            Rect.MinMaxRect(
                area.xMin / ScreenW,
                1 - area.yMax / ScreenH,
                area.xMax / ScreenW,
                1 - area.yMin / ScreenH
            ),
            new Vector2(0, seam),
            tone,
            tone
        );
    }

    /// <summary>Aufbau der Tafel: erst eine Linie an der Unterkante, dann klappt das Bild nach oben auf.</summary>
    Vector2 Unfold(Vector2 at, float shown)
    {
        if (shown >= 1)
            return at;
        float wide = Curve(Sat(shown * 2.2f)),
            tall = Curve(Sat(shown * 1.5f - .5f)) * .985f + .015f;
        return new Vector2(
            menuWindow.center.x + (at.x - menuWindow.center.x) * wide,
            menuWindow.yMax + (at.y - menuWindow.yMax) * tall
        );
    }

    void MenuWalls(Rect area, float from, float to, float shown, Color low, Color high)
    {
        var corner = new Vector2[]
        {
            new Vector2(area.xMin, area.yMax),
            new Vector2(area.xMax, area.yMax),
            new Vector2(area.xMax, area.yMin),
            new Vector2(area.xMin, area.yMin),
        };
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = Unfold(corner[i], shown),
                b = Unfold(corner[(i + 1) % 4], shown);
            MenuQuad(
                MenuWorld(a, from),
                MenuWorld(b, from),
                MenuWorld(b, to),
                MenuWorld(a, to),
                new Rect(0, .5f, 1, .02f),
                Vector2.right,
                low,
                high
            );
        }
    }

    void BuildMenuMesh(float shown, Color edge)
    {
        ClearMenuMesh();
        float thick = cfg.menuThick * .001f * menuTall / .5f,
            lift = MenuLift * shown;
        Color bright = Tone(cfg.menuHue, .7f, .8f),
            dark = Tone(cfg.menuHue, .74f, .3f),
            fade = new Color(1, 1, 1, Sat(shown * 2));
        Color With(Color tone, float alpha)
        {
            tone.a = alpha * fade.a;
            return tone;
        }
        // Rückwand und Rand geben der Tafel ihre Dicke
        if (thick > 0)
        {
            Rect back = menuWindow;
            Vector3 P(float px, float py) => MenuWorld(Unfold(new Vector2(px, py), shown), -thick);
            Color plate = With(Tone(cfg.menuTrimHue, .7f, .30f), .5f * cfg.menuGlass);
            MenuQuad(
                P(back.xMin, back.yMax),
                P(back.xMax, back.yMax),
                P(back.xMax, back.yMin),
                P(back.xMin, back.yMin),
                new Rect(0, 0, 1, 1),
                Vector2.right,
                plate,
                plate
            );
            MenuWalls(back, -thick, 0, shown, With(edge, .25f), With(edge, .85f));
        }
        // Eine kurze Seitenwange gibt dem Gummiring eine plane Auflage am Terminal.
        if (shown >= .97f && dialStick > 0 && cfg.dialShow >= .5f && !quitAsk && !numberOpen)
        {
            Vector2 seat = KnobPlace();
            float radius = .5f * dialPixel * (1 + Max(0, DialSquish) * .6f);
            float width = Max(6 * Unit, seat.x - menuWindow.xMax + 6 * Unit);
            Rect flange = new Rect(seat.x - width, seat.y - radius, width, radius * 2);
            MenuWalls(flange, -thick, DialLift + radius * menuTall / ScreenH, 1, dark, bright);
        }
        MenuSlice(new Rect(0, 0, ScreenW, ScreenH), 0, shown, fade, 1);
        foreach (MenuBlock block in menuBlocks)
        {
            float high = lift * block.lift * (1 - .8f * TouchPress(block.area));
            // Die Ecken der Schaltflächen sind abgeschrägt, die Seiten sitzen deshalb etwas weiter innen
            float inset = Min(block.area.height * .06f, 3 * Unit);
            Rect foot = Rect.MinMaxRect(
                block.area.xMin + inset,
                block.area.yMin + inset,
                block.area.xMax - inset,
                block.area.yMax - inset
            );
            Color side = block.bright ? bright : dark;
            MenuWalls(foot, 0, high, shown, With(side, .35f), With(side, .95f));
            MenuSlice(block.area, high, shown, fade);
        }
        foreach (MenuScreen screen in menuScreens)
            MenuSlice(screen.pane, MonitorLift(screen) * shown, shown, fade);
        FinishMenuMesh(menuMesh);
    }

    /// <summary>Vier Lichtflächen vom Rand des Displays zum Rand der Tafel.</summary>
    void BuildMenuBeam(float shown)
    {
        ClearMenuMesh();
        var glass = new Vector3[4];
        var panel = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float right = i == 1 || i == 2 ? 1 : -1,
                up = i > 1 ? 1 : -1;
            // Die Scheibe zeigt zur Figur, von dort gesehen liegt ihre rechte Seite bei +x
            glass[i] = glassWorld.MultiplyPoint3x4(
                GlassCentre + new Vector3(right * GlassWidth * .5f, up * GlassHeight * .5f, 0)
            );
            panel[i] = MenuWorld(
                Unfold(
                    new Vector2(
                        right > 0 ? menuWindow.xMax : menuWindow.xMin,
                        up > 0 ? menuWindow.yMin : menuWindow.yMax
                    ),
                    shown
                ),
                0
            );
        }
        Color near = new Color(1, 1, 1, .5f * cfg.menuBeamLight * Sat(shown * 3)),
            far = new Color(1, 1, 1, .02f * cfg.menuBeamLight);
        for (int i = 0; i < 4; i++)
        {
            int k = (i + 1) % 4;
            MenuQuad(glass[i], glass[k], panel[k], panel[i], new Rect(i, 0, 1, 1), new Vector2(2, 0), near, far);
        }
        // Die Scheibe selbst leuchtet
        MenuQuad(glass[0], glass[1], glass[2], glass[3], new Rect(0, 0, 1, 1), new Vector2(2, 0), near, near);
        FinishMenuMesh(menuBeam);
        DrawMenuMesh(menuBeam);
    }

    void ReleaseMenuHologram()
    {
        if (menuPicture)
            menuPicture.Release();
        Discard(menuPicture);
        Discard(menuMaterial);
        Discard(menuMesh);
        Discard(menuBeam);
    }
}
