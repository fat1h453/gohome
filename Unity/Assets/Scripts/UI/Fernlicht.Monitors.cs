using System.Collections.Generic;
using UnityEngine;

// Monitorauswahl auf der Seite Graphics: Jeder angeschlossene Bildschirm steht als kleiner Monitor mit seinem Namen auf der
// Scheibe im Hologramm. Ein Druck verschiebt das Spiel dorthin, geblättert wird nicht.
//
// Die Wahl steht unter fernlicht.screen.monitor (Name) und gilt beim nächsten Start wieder, solange der Bildschirm
// angeschlossen ist. Im Batchmode und im Editor bleibt das Fenster, wo es ist. Regler: Debug-Seite Monitors.
public sealed partial class Fernlicht
{
    /// <summary>Monitor in den Optionen, in Bildpunkten.</summary>
    struct MenuScreen
    {
        public Rect area; // ganze Fläche samt Fuß
        public Rect pane; // Scheibe
        public bool chosen;
    }

    readonly List<MenuScreen> menuScreens = new List<MenuScreen>();
    readonly List<DisplayInfo> monitors = new List<DisplayInfo>();
    readonly List<string> monitorNames = new List<string>();
    int monitorNow; // Platz des aktuellen Bildschirms in monitors
    float monitorsRead = -9; // Zeit der letzten Abfrage
    AsyncOperation monitorMove; // das Fenster wandert gerade

    const float MonitorPane = .92f, // Anteil der Scheibe an der Breite, wie in build_menu_touch.py
        MonitorTall = .77f; // Höhe samt Fuß je Breite

    /// <summary>Liest die angeschlossenen Bildschirme, höchstens einmal je Sekunde.</summary>
    void ReadMonitors(bool now = false)
    {
        if (!now && Abs(Time.unscaledTime - monitorsRead) < 1 && monitorNames.Count > 0)
            return;
        monitorsRead = Time.unscaledTime;
        monitors.Clear();
        monitorNames.Clear();
        int test = Mathf.RoundToInt(cfg.monitorTest);
        if (test > 0)
        {
            for (int i = 0; i < test; i++)
                monitorNames.Add("Test display " + (i + 1));
            monitorNow = Mathf.Clamp(monitorNow, 0, test - 1);
            return;
        }
        if (!Application.isBatchMode && !Application.isMobilePlatform)
            Screen.GetDisplayLayout(monitors);
        DisplayInfo here = monitors.Count > 0 ? Screen.mainWindowDisplayInfo : default;
        monitorNow = 0;
        for (int i = 0; i < monitors.Count; i++)
        {
            string name = monitors[i].name;
            monitorNames.Add(
                string.IsNullOrWhiteSpace(name) ? Txt("options.monitorName", i + 1) : name.Trim()
            );
            if (monitors[i].Equals(here))
                monitorNow = i;
        }
        if (monitorNames.Count == 0)
            monitorNames.Add(Txt("options.monitorName", 1));
    }

    /// <summary>Größe des Bildschirms, auf dem das Spiel gerade läuft.</summary>
    static Vector2Int NativeSize()
    {
        if (!ScreenFixed && !Application.isMobilePlatform)
        {
            DisplayInfo here = Screen.mainWindowDisplayInfo;
            if (here.width > 0 && here.height > 0)
                return new Vector2Int(here.width, here.height);
        }
        return new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
    }

    /// <summary>Verschiebt das Spiel auf einen anderen Bildschirm und merkt sich die Wahl.</summary>
    void ChooseMonitor(int index)
    {
        if (index < 0 || index >= monitorNames.Count || monitorMove != null)
            return;
        monitorNow = index;
        if (index < monitors.Count)
        {
            PlayerPrefs.SetString("fernlicht.screen.monitor", monitors[index].name);
            PlayerPrefs.Save();
        }
        MoveToMonitor(index);
    }

    void MoveToMonitor(int index)
    {
        if (ScreenFixed || index >= monitors.Count || monitors[index].Equals(Screen.mainWindowDisplayInfo))
            return;
        DisplayInfo goal = monitors[index];
        // Im Fenster in die Mitte der freien Fläche, im Vollbild an die Ecke
        var at = Vector2Int.zero;
        if (!screenFull)
            at = new Vector2Int(
                Mathf.Max(0, goal.workArea.x + (goal.workArea.width - Screen.width) / 2),
                Mathf.Max(0, goal.workArea.y + (goal.workArea.height - Screen.height) / 2)
            );
        monitorMove = Screen.MoveMainWindowTo(goal, at);
        if (monitorMove == null)
            return;
        monitorMove.completed += _ =>
        {
            monitorMove = null;
            ReadMonitors(true);
            // Der neue Bildschirm kennt andere Auflösungen
            Vector2Int native = NativeSize();
            screenModes = UsableModes(Screen.resolutions, native);
            if (!screenModes.Contains(screenMode))
            {
                screenMode = StandardMode(screenModes, native, OnSteamDeck());
                ApplyResolution();
            }
            screenDraft = screenMode;
            ApplyFrames();
        };
    }

    /// <summary>Beim Start zurück auf den gemerkten Bildschirm, wenn er noch angeschlossen ist.</summary>
    void ReturnToMonitor()
    {
        if (ScreenFixed || Application.isMobilePlatform)
            return;
        string kept = PlayerPrefs.GetString("fernlicht.screen.monitor", "");
        if (kept == "")
            return;
        ReadMonitors(true);
        for (int i = 0; i < monitors.Count; i++)
            if (monitors[i].name == kept)
            {
                // Bei zwei gleichen Geräten gilt das aktuelle
                if (Screen.mainWindowDisplayInfo.name != kept)
                    MoveToMonitor(i);
                return;
            }
    }

    /// <summary>Zeile mit allen Bildschirmen nebeneinander. Bei vielen werden sie kleiner, statt zu blättern.</summary>
    void DrawMonitorOptions(float height)
    {
        ReadMonitors();
        float top = optionTop;
        Write(At(28, top, 296, 42), Txt("options.monitor"), 20, Cream);
        const float left = 330,
            all = 542,
            gap = 14;
        int count = monitorNames.Count;
        float width = Min(
            Min((all + gap) / count - gap, height / MonitorTall),
            height / MonitorTall * cfg.monitorTile
        );
        for (int i = 0; i < count; i++)
            if (
                MonitorButton(
                    At(left + i * (width + gap), top + height - width * MonitorTall, width, width * MonitorTall),
                    monitorNames[i],
                    i == monitorNow
                )
            )
                ChooseMonitor(i);
        optionTop += height + 8;
    }

    bool MonitorButton(Rect area, string name, bool chosen)
    {
        bool focus = Focused(area);
        float w = area.width,
            wide = w * MonitorPane,
            tall = w * .52f;
        var pane = new Rect(area.center.x - wide * .5f, area.y + w * .04f, wide, tall);
        Fill(
            pane,
            chosen ? theme.accent
                : Hovered(area) ? Tone(cfg.menuHue - 1, .74f, .5f)
                : Tone(cfg.menuTrimHue, .75f, .26f)
        );
        float pad = pane.width * .06f;
        Write(
            new Rect(pane.x + pad, pane.y + pad * .5f, pane.width - pad * 2, pane.height - pad),
            name,
            19,
            chosen ? theme.ink : Cream,
            TextAnchor.MiddleCenter,
            chosen,
            true
        );
        if (menuCapture)
            menuScreens.Add(new MenuScreen { area = area, pane = pane, chosen = chosen });
        bool hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus)
        {
            DrawFocus(area);
            if (menuSubmit)
            {
                menuSubmit = false;
                hit = true;
            }
        }
        if (hit)
        {
            Sound("uiOk", .5f);
            ShowTouch(TouchTap, pane.center + new Vector2(pane.width * .3f, pane.height * .28f), pane.center);
        }
        return hit;
    }

    /// <summary>Breite des Modells in der Welt.</summary>
    float MonitorWidth(MenuScreen screen) => screen.area.width / ScreenH * menuTall;

    /// <summary>Höhe der Scheibe über der Tafel: Modell davor, Bild knapp darüber.</summary>
    float MonitorLift(MenuScreen screen) =>
        MonitorWidth(screen) * (cfg.monitorDepth + .039f) * (1 - .15f * TouchPress(screen.area));

    void DrawMonitors(float shown)
    {
        if (shown < .97f)
            return; // die Modelle erscheinen, sobald die Tafel steht
        foreach (MenuScreen screen in menuScreens)
        {
            float w = MonitorWidth(screen),
                press = 1 - .15f * TouchPress(screen.area);
            Matrix4x4 at =
                menuPlane
                * Matrix4x4.TRS(
                    menuPlane.inverse.MultiplyPoint3x4(
                        MenuWorld(screen.pane.center, w * cfg.monitorDepth * press)
                    ),
                    Quaternion.identity,
                    Vector3.one * w
                );
            if (meshes.TryGetValue("menuMonitor", out Mesh model))
                DrawHolo(
                    HoloButton,
                    model,
                    at,
                    cfg.monitorBright * (screen.chosen ? 1.25f : .9f),
                    Color.white
                );
        }
    }
}
