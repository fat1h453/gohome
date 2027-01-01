using System;
using System.Collections.Generic;
using UnityEngine;

// Auflösung, Vollbild, vertikale Synchronisierung und FPS-Limit.
//
// Die Auflösungen kommen vom System. Ohne gespeicherte Wahl gilt die des Bildschirms, auf dem Steam Deck höchstens
// 1280x800 mit 60 FPS, auf Tablets und Handys 720 Zeilen (siehe Rendering/Fernlicht.Quality.cs). Unity beachtet ein
// FPS-Limit nur ohne Synchronisierung, siehe FramePlan. Im Batchmode und im Editor bleibt der Bildschirm, wie er ist.
public sealed partial class Fernlicht
{
    // Wählbare Limits, 0 = ohne
    static readonly int[] FrameLimits = { 30, 40, 45, 60, 75, 90, 120, 144, 165, 240, 0 };

    List<Vector2Int> screenModes = new List<Vector2Int>(); // Auflösungen des Systems, aufsteigend
    Vector2Int screenMode; // eingestellte Auflösung
    Vector2Int screenDraft; // in den Optionen gewählt, noch nicht übernommen
    bool screenFull = true; // Vollbild ohne Rahmen, sonst Fenster
    bool screenSync = true; // vertikale Synchronisierung
    int frameLimit; // höchste Bildrate, 0 = ohne

    static bool ScreenFixed =>
        Application.isBatchMode || Application.isEditor;

    /// <summary>Steam setzt diese Variable auf dem Steam Deck, auch für Spiele unter Proton.</summary>
    static bool OnSteamDeck() => Environment.GetEnvironmentVariable("SteamDeck") == "1";

    /// <summary>Lädt die Einstellungen und wendet sie an. Ohne eigene Wahl bleibt das Fenster, wie Unity es öffnet.</summary>
    void LoadScreen()
    {
        LoadQuality();
        bool deck = OnSteamDeck(),
            phone = Application.isMobilePlatform;
        Vector2Int native = NativeSize();
        screenModes = phone ? PhoneModes(native) : UsableModes(Screen.resolutions, native);
        screenMode = new Vector2Int(
            PlayerPrefs.GetInt("fernlicht.screen.width", 0),
            PlayerPrefs.GetInt("fernlicht.screen.height", 0)
        );
        // Eine Auflösung von einem anderen Bildschirm kennt dieser vielleicht nicht
        bool chosen = screenModes.Contains(screenMode);
        if (!chosen)
            screenMode = phone ? PhoneMode(screenModes) : StandardMode(screenModes, native, deck);
        screenDraft = screenMode;
        screenFull = PlayerPrefs.GetInt("fernlicht.screen.full", 1) == 1;
        screenSync = PlayerPrefs.GetInt("fernlicht.screen.sync", 1) == 1;
        frameLimit = PlayerPrefs.GetInt("fernlicht.screen.limit", deck || phone ? 60 : 0);
        ApplyFrames();
        if (chosen || deck || phone || PlayerPrefs.HasKey("fernlicht.screen.full"))
            ApplyResolution();
        ReturnToMonitor(); // siehe UI/Fernlicht.Monitors.cs
    }

    /// <summary>Jede Größe einmal, aufsteigend. Zu kleine fallen weg, weil die Menüs dort unlesbar wären.</summary>
    static List<Vector2Int> UsableModes(Resolution[] all, Vector2Int native)
    {
        var list = new List<Vector2Int>();
        foreach (Resolution mode in all)
        {
            var size = new Vector2Int(mode.width, mode.height);
            if (size.x >= 1024 && size.y >= 576 && !list.Contains(size))
                list.Add(size);
        }
        if (native.x > 0 && native.y > 0 && !list.Contains(native))
            list.Add(native);
        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }

    /// <summary>Vorgabe: der Bildschirm selbst, auf dem Steam Deck die größte Auflösung bis 1280x800.</summary>
    static Vector2Int StandardMode(List<Vector2Int> modes, Vector2Int native, bool deck)
    {
        if (!deck)
            return native;
        Vector2Int best = Vector2Int.zero;
        foreach (Vector2Int mode in modes)
            if (mode.x <= 1280 && mode.y <= 800 && mode.x * mode.y > best.x * best.y)
                best = mode;
        return best == Vector2Int.zero ? native : best;
    }

    /// <summary>
    /// Das Limit gilt immer. Mit Synchronisierung wartet Unity auf den Bildschirm und übergeht targetFrameRate.
    /// Ein Limit unter der Bildrate des Schirms geht dann nur auf, wenn es sie glatt teilt (jedes zweite, dritte
    /// oder vierte Bild). Sonst schaltet das Limit die Synchronisierung ab.
    /// </summary>
    static void FramePlan(int limit, bool sync, float refresh, out int every, out int target)
    {
        target = limit > 0 ? limit : -1;
        every = sync ? 1 : 0;
        if (!sync || limit <= 0 || limit >= refresh - 1)
            return;
        float ratio = refresh / limit;
        int whole = Mathf.RoundToInt(ratio);
        every = whole <= 4 && Mathf.Abs(ratio - whole) < .02f ? whole : 0;
    }

    static float RefreshRate() => (float)Screen.currentResolution.refreshRateRatio.value;

    void ApplyFrames()
    {
        if (Application.isBatchMode)
            return;
        if (Application.isMobilePlatform)
        {
            // Mobilgeräte synchronisieren immer. Ohne eigenes Ziel bremst Unity dort auf 30 Bilder
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate =
                frameLimit > 0 ? frameLimit : Mathf.Max(60, Mathf.RoundToInt(RefreshRate()));
            return;
        }
        FramePlan(frameLimit, screenSync, RefreshRate(), out int every, out int target);
        QualitySettings.vSyncCount = every;
        Application.targetFrameRate = target;
    }

    float screenSettle; // Sekunden, bis sich der Bildspeicher nach dem Moduswechsel eingependelt hat

    void ApplyResolution()
    {
        if (ScreenFixed)
            return;
        Screen.SetResolution(
            screenMode.x,
            screenMode.y,
            screenFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed
        );
        screenSettle = Max(.1f, cfg.dialSettle);
    }

    FullScreenMode screenSeenMode;
    Vector2Int screenSeen; // Bildgröße des letzten Bildes

    /// <summary>
    /// Auch Alt+Enter, ein Monitorwechsel oder ein spät greifender Moduswechsel ändern die Bildgröße. Danach wird das
    /// Schattenbild genauso neu gezeichnet wie nach "Apply".
    /// </summary>
    void WatchScreen()
    {
        var now = new Vector2Int(Screen.width, Screen.height);
        if (now == screenSeen && screenSeenMode == Screen.fullScreenMode)
            return;
        if (screenSeen.x > 0)
            screenSettle = Max(.1f, cfg.dialSettle);
        screenSeenMode = Screen.fullScreenMode;
        screenSeen = now;
        shadowTurn = false;
    }

    /// <summary>
    /// Nach dem Moduswechsel baut Unity den Bildspeicher neu auf. Das Menübild wird danach frisch
    /// angelegt. Die wahrscheinliche Ursache des dunklen Bilds behebt PaintShadows in Rendering/Fernlicht.Quality.cs.
    /// </summary>
    void SettleScreen()
    {
        // Die Schattenkarte hat eine feste Größe. Eine gültige Karte behalten,
        // sonst überschreiben wir auch absichtlich abweichende Materialbindungen.
        if (menuPicture)
        {
            menuPicture.Release();
            Discard(menuPicture);
            menuPicture = null;
        }
        ApplyQuality();
    }

    /// <summary>Speichert und wendet an. resolution: auch Größe und Vollbild haben sich geändert.</summary>
    void KeepScreen(bool resolution)
    {
        PlayerPrefs.SetInt("fernlicht.screen.width", screenMode.x);
        PlayerPrefs.SetInt("fernlicht.screen.height", screenMode.y);
        PlayerPrefs.SetInt("fernlicht.screen.full", screenFull ? 1 : 0);
        PlayerPrefs.SetInt("fernlicht.screen.sync", screenSync ? 1 : 0);
        PlayerPrefs.SetInt("fernlicht.screen.limit", frameLimit);
        PlayerPrefs.Save();
        if (resolution)
        {
            ApplyResolution();
            // Nach dem Apply Schattenbild und Schlüsselwort neu setzen, sonst bleibt das Licht dunkel (Auftrag 03)
            ApplyQuality();
        }
        ApplyFrames();
    }

    void ResetScreen()
    {
        bool deck = OnSteamDeck(),
            phone = Application.isMobilePlatform;
        Vector2Int native = NativeSize();
        screenMode = screenDraft = phone
            ? PhoneMode(screenModes)
            : StandardMode(screenModes, native, deck);
        screenFull = screenSync = screenAuto = true;
        frameLimit = deck || phone ? 60 : 0;
        liteGraphics = phone;
        ResetEffects();
        KeepQuality();
        KeepScreen(true);
    }

    /// <summary>Nächste Auflösung in der Liste, am Ende geht es vorne weiter.</summary>
    void StepResolution(int way)
    {
        if (screenModes.Count == 0)
            return;
        int at = screenModes.IndexOf(screenDraft);
        screenDraft = screenModes[(Mathf.Max(0, at) + way + screenModes.Count) % screenModes.Count];
    }

    void TakeResolution()
    {
        screenMode = screenDraft;
        screenAuto = false; // ab jetzt gilt die Wahl des Spielers
        KeepQuality();
        KeepScreen(true);
    }

    void StepLimit(int way)
    {
        int at = Mathf.Max(0, Array.IndexOf(FrameLimits, frameLimit));
        int before = frameLimit;
        frameLimit = FrameLimits[(at + way + FrameLimits.Length) % FrameLimits.Length];
        if (frameLimit >= ButterLimit && before < ButterLimit)
            PlayButter();
        KeepScreen(false);
    }

    void SwitchFullscreen()
    {
        screenFull = !screenFull;
        KeepScreen(true);
    }

    void SwitchSync()
    {
        screenSync = !screenSync;
        KeepScreen(false);
    }

    string ResolutionName(Vector2Int size) =>
        size.x > 0 ? size.x + " × " + size.y : Txt("options.native");

    string LimitName() =>
        frameLimit > 0 ? Txt("options.fps", frameLimit) : Txt("options.unlimited");

    /// <summary>Seite Graphics im Pausemenü.</summary>
    void DrawGraphicsOptions()
    {
        if (advancedOpen)
        {
            DrawAdvancedGraphics();
            return;
        }
        // Alt+Enter schaltet am Menü vorbei um
        bool phone = Application.isMobilePlatform;
        if (!ScreenFixed && !phone)
            screenFull = Screen.fullScreenMode != FullScreenMode.Windowed;
        float row = optionTop;
        if (ResolutionField(row))
            OpenResolutionList();
        optionTop += 48;
        bool open = screenDraft != screenMode;
        if (MenuButton(At(690, row + 3, 182, 36), Txt("options.apply"), open) && open)
        {
            TakeResolution();
            StartSlap();
        }
        if (MenuButton(At(602,optionTop+2,270,38),Txt("fx.advanced")))
            advancedOpen=true;
        if (OptionToggle(Txt("options.lite"), liteGraphics) != liteGraphics)
            SwitchQuality();
        // Rechts unter Advanced graphics. Mobil entfällt die Vollbildzeile.
        ReflectionButton(optionTop);
        if (phone) optionTop+=48;
        if (!phone && OptionToggle(Txt("options.fullscreen"), screenFull) != screenFull)
        {
            SwitchFullscreen();
            ShowPinch(screenFull);
        }
        int way = OptionStep(
            Txt("options.limit"),
            LimitName(),
            frameLimit,
            0,
            FrameLimits[FrameLimits.Length - 2],
            Txt("number.unlimited")
        );
        if (way != 0)
            StepLimit(way);
        if (TakeNumber(Txt("options.limit"), out int limit))
            TypeLimit(limit);
        if (!phone && OptionToggle(Txt("options.sync"), screenSync) != screenSync)
            SwitchSync();
        if (!phone)
            DrawMonitorOptions(128);
        FramePlan(frameLimit, screenSync, RefreshRate(), out int every, out _);
        string note =
            phone ? "options.liteNote"
            : !screenSync ? "options.syncOff"
            : every == 0 ? "options.syncYields"
            : "options.syncOn";
        Write(
            At(28, optionTop + 4, 556, 66),
            Txt(note, Mathf.RoundToInt(RefreshRate())),
            18,
            theme.quiet,
            TextAnchor.UpperLeft,
            false,
            true
        );
        if (MenuButton(At(602, 534, 270, 42), Txt("options.resetGraphics")))
            ResetScreen();
    }

    void ReflectionButton(float top)
    {
        if (MenuButton(At(602,top+2,270,38),Txt(planarMode?"fx.reflectPlanar":"fx.reflectNormal"),planarMode,17))
            ToggleReflectionMode();
    }

    bool advancedOpen;
    void DrawAdvancedGraphics()
    {
        for(int i=0;i<effectNames.Length;i++)
        {
            string key=effectNames[i];
            string help=i==BlurFx && mild ? "fx.blurMild"
                : i==GradeFx && screenEffects<=0 ? "fx.gradeOff" : key+"Hint";
            Write(At(540,optionTop,332,42),Txt(help),17,theme.quiet);
            bool before=activeFx[i];
            bool after=OptionToggle(Txt(key),before);
            if (after!=before)
            {
                activeFx[i]=after;
                SaveEffects();
            }
        }
        ReflectionButton(optionTop);
        Write(At(28,optionTop,550,42),Txt(planarMode?"fx.reflectPlanarHint":"fx.reflectNormalHint"),19,theme.quiet);
        if (MenuButton(At(28,534,270,42),Txt("fx.graphicsBack"))) advancedOpen=false;
        if (MenuButton(At(602,534,270,42),Txt("options.resetGraphics"))) ResetEffects();
    }

    /// <summary>Nächstliegendes wählbares Limit, 0 = ohne.</summary>
    void TypeLimit(int typed)
    {
        int found = 0,
            best = int.MaxValue;
        foreach (int limit in FrameLimits)
            if (limit > 0 && typed > 0 && Mathf.Abs(limit - typed) < best)
            {
                best = Mathf.Abs(limit - typed);
                found = limit;
            }
        frameLimit = found;
        KeepScreen(false);
    }

    /// <summary>
    /// Zeile mit Pfeilen links und rechts vom Wert. Liefert die gewählte Richtung: -1, 0 oder 1. Der Wert lässt sich
    /// eintippen: Klick darauf oder Y auf einem der Pfeile.
    /// </summary>
    int OptionStep(string title, string value, int number, int low, int high, string note)
    {
        Write(At(28, optionTop, 296, 42), title, 20, Cream);
        int way = 0;
        if (MenuButton(At(330, optionTop + 3, 44, 36), "<"))
            way = -1;
        bool ask = menuNumber && LastFocused;
        Rect shown = At(380, optionTop + 3, 250, 36);
        bool clicked = NumberPlate(shown, value, theme.accent);
        if (MenuButton(At(636, optionTop + 3, 44, 36), ">"))
            way = 1;
        if (clicked || ask || menuNumber && LastFocused)
            AskNumber(title, number, low, high, note);
        if (way != 0)
            ShowSwipe(shown, way);
        optionTop += 48;
        return way;
    }

    /// <summary>Schaltflächen der Debug-Seite Menus: dieselben Werte wie in den Optionen und Probeklänge.</summary>
    void DrawScreenTools()
    {
        ToolNote("Same settings as in the options. Changes in this block are saved at once.");
        if (shadowReport != "")
            ToolNote(shadowReport);
        DrawGrid(
            ("Measure shadows", false, () => shadowProbe = true),
            ("Rebuild shadows", false, SettleScreen),
            ("Resolution " + ResolutionName(screenDraft), false, () => StepResolution(1)),
            ("Apply resolution", screenDraft != screenMode, TakeResolution),
            ("Fullscreen", screenFull, SwitchFullscreen),
            ("Simple graphics", liteGraphics, SwitchQuality),
            ("Limit " + LimitName(), frameLimit > 0, () => StepLimit(1)),
            ("Vertical sync", screenSync, SwitchSync),
            ("Play move", false, () => Sound("uiMove", .5f)),
            ("Play confirm", false, () => Sound("uiOk", .5f)),
            ("Play back", false, () => Sound("uiBack", .5f)),
            ("Play menu opens", false, () => Sound("menuOpen", .5f)),
            ("Play menu closes", false, () => Sound("menuClose", .5f))
        );
    }
}
