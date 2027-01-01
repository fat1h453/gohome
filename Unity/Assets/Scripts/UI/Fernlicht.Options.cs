using System;
using UnityEngine;

// Pausemenü mit Optionen.
public sealed partial class Fernlicht
{
    float optionTop; // Höhe der nächsten Zeile
    int hudPage; // gewählte Anzeige auf der Seite HUD

    // Schlüssel der Seitennamen, optionTabs enthält die aktuellen Texte dazu
    static readonly string[] OptionPages =
    {
        "menu.audio",
        "menu.display",
        "menu.hud",
        "menu.controls",
        "menu.graphics",
    };
    readonly string[] optionTabs = new string[OptionPages.Length];

    /// <summary>Zeichnet das Pausemenü.</summary>
    void DrawOptions()
    {
        if (quitAsk)
        {
            DrawQuitWarning(escapeScale);
            return;
        }
        if (numberOpen)
        {
            DrawNumberEntry(escapeScale);
            return;
        }
        if (resolutionOpen && escapePage == OptionPages.Length - 1)
        {
            DrawResolutionList(escapeScale);
            return;
        }
        Rect window = Place(900, 690, escapeScale, new Vector2(.5f, .5f));
        string title = Txt("look.title"), paused = Txt("menu.paused");
        DrawWindow(window, Blank(title) ? paused : Blank(paused) ? title : title + "  •  " + paused);
        for (int i = 0; i < optionTabs.Length; i++)
            optionTabs[i] = Txt(OptionPages[i]);
        escapePage = MenuTabs(At(28, 70, 844, 44), escapePage, optionTabs, optionTabs.Length);
        optionTop = 134;
        switch (escapePage)
        {
            case 0:
                DrawAudioOptions();
                break;
            case 1:
                DrawDisplayOptions();
                break;
            case 2:
                DrawHudOptions();
                break;
            case 3:
                DrawControlOptions();
                break;
            default:
                DrawGraphicsOptions();
                break;
        }
        if (MenuButton(At(28, 596, 270, 48), Txt("menu.resume"), true))
        {
            Sound("uiBack", .5f);
            Toggle();
        }
        if (MenuButton(At(315, 596, 270, 48), Txt("menu.restart")))
            RestartGame();
        if (MenuButton(At(602, 596, 270, 48), Txt("menu.quit")))
            AskQuit();
        DrawHints(At(40, 651, 820, 24), Txt("hint.pause.pad"), Txt("hint.pause.keys"));
    }

    void DrawAudioOptions()
    {
        master = OptionRow(Txt("options.master"), master, 0, 1, 1);
        music = OptionRow(Txt("options.music"), music, 0, 1, 1);
        effects = OptionRow(Txt("options.effects"), effects, 0, 1, 1);
        nature = OptionRow(Txt("options.nature"), nature, 0, 1, 1);
        bodySounds = OptionRow(Txt("options.body"), bodySounds, 0, 1, 1);
        ApplyMix();
    }

    void DrawDisplayOptions()
    {
        float check = DisplaySum();
        textScale = OptionRow(Txt("options.textSize"), textScale, .7f, 1.5f, 1);
        screenEffects = OptionRow(Txt("options.screenEffects"), screenEffects, 0, 1, 1);
        flashes = OptionToggle(Txt("options.flashes"), flashes);
        mild = OptionToggle(Txt("options.mild"), mild);
        escapeScale = OptionRow(Txt("options.menuSize"), escapeScale, .6f, 1.6f, 1);
        characterScale = OptionRow(Txt("options.characterSize"), characterScale, .6f, 1.6f, 1);
        resultScale = OptionRow(Txt("options.resultSize"), resultScale, .6f, 1.6f, 1);
        debugScale = OptionRow(Txt("options.debugSize"), debugScale, .6f, 1.6f, 1);
        if (MenuButton(At(602, 534, 270, 42), Txt("options.resetDisplay")))
        {
            textScale = screenEffects = escapeScale = characterScale = resultScale = 1;
            debugScale = 1;
            flashes = true;
            mild = false;
        }
        if (check != DisplaySum())
            SaveInterface();
    }

    float DisplaySum() =>
        textScale
        + screenEffects * 3
        + (flashes ? 7 : 0)
        + (mild ? 17 : 0)
        + escapeScale * 31
        + characterScale * 67
        + resultScale * 131
        + debugScale * 263;

    void DrawHudOptions()
    {
        HudElement[] all = HudElements();
        hudPage = Mathf.Clamp(hudPage, 0, all.Length - 1);
        for (int i = 0; i < all.Length; i++)
        {
            Rect chip = At(28 + i % 4 * 213, 134 + i / 4 * 50, 205, 42);
            if (
                MenuButton(
                    chip,
                    all[i].visible ? Txt(all[i].label) : Txt("hud.hidden", Txt(all[i].label)),
                    i == hudPage,
                    18
                )
            )
                hudPage = i;
        }
        HudElement chosen = all[hudPage];
        Write(At(28, 246, 500, 34), Txt(chosen.label), 23, theme.accent, bold: true);
        DrawHudSettings(chosen, 28, 292, 404);
        Write(
            At(28, 412, 844, 50),
            Txt("hud.note"),
            18,
            theme.quiet,
            TextAnchor.UpperLeft,
            false,
            true
        );
        if (MenuButton(At(28, 484, 270, 46), Txt("hud.resetOne")))
        {
            chosen.Reset();
            SaveInterface();
        }
        if (MenuButton(At(315, 484, 270, 46), Txt("hud.resetAll")))
            ResetHud();
        if (MenuButton(At(602, 484, 270, 46), Txt("hud.arrange"), true))
        {
            hudEditing = true;
            hudChosen = hudPage;
        }
    }

    void DrawControlOptions()
    {
        float before = ControlSum();
        lookSensitivity = OptionRow(Txt("options.mouse"), lookSensitivity, .2f, 3, 1);
        padSensitivity = OptionRow(Txt("options.pad"), padSensitivity, .2f, 3, 1);
        float row = optionTop;
        invertY = OptionToggle(Txt("options.invert"), invertY);
        Write(At(520, row, 190, 42), Txt("options.wheelSwap"), 20, Cream);
        bool wheel = MenuToggle(At(720, row + 5, 152, 32), wheelSwap);
        if (wheel != wheelSwap)
        {
            wheelSwap = wheel;
            SaveWeaponKeys();
        }
        row = optionTop;
        sprintToggle = OptionToggle(Txt("options.sprintToggle"), sprintToggle);
        Write(At(520, row, 190, 42), Txt("options.crouchToggle"), 20, Cream);
        crouchToggle = MenuToggle(At(720, row + 5, 152, 32), crouchToggle);
        invertDrive = OptionToggle(Txt("options.invertDrive"), invertDrive);
        if (before != ControlSum())
            SaveInterface();
        Write(At(28, optionTop, 300, 42), Txt("options.statsKey"), 20, Cream);
        if (MenuButton(At(180, optionTop + 2, 220, 38), StatsKeyLabel()))
        {
            waitingForStatsKey = true;
            waitingForRespawnKey = false;
            waitingForWeaponKey = 0;
        }
        Write(At(430, optionTop, 214, 42), Txt("options.respawnKey"), 20, Cream);
        if (MenuButton(At(652, optionTop + 2, 220, 38), RespawnKeyLabel()))
        {
            waitingForRespawnKey = true;
            waitingForStatsKey = false;
            waitingForWeaponKey = 0;
        }
        optionTop += 44;
        DrawWeaponKeys();
        optionTop += 47;
        string[,] keys =
        {
            { Txt("controls.move"), Txt("controls.move.keys"), Txt("controls.move.pad") },
            { Txt("controls.look"), Txt("controls.look.keys"), Txt("controls.look.pad") },
            { Txt("controls.jump"), Txt("controls.jump.keys"), Txt("controls.jump.pad") },
            { Txt("controls.use"), Txt("controls.use.keys"), Txt("controls.use.pad") },
            { Txt("controls.attack"), Txt("controls.attack.keys"), Txt("controls.attack.pad") },
            { Txt("controls.sprint"), Txt("controls.sprint.keys"), Txt("controls.sprint.pad") },
            { Txt("controls.stats"), statsKey.ToString(), Txt("controls.stats.pad") },
            { Txt("controls.respawn"), respawnKey.ToString(), Txt("controls.respawn.pad") },
            {
                Txt("controls.weapon"),
                KeyName(fistKey)
                    + " / "
                    + KeyName(gloveKey)
                    + " / "
                    + KeyName(rodKey)
                    + (wheelSwap ? " / " + Txt("controls.weapon.wheel") : ""),
                Txt("controls.weapon.pad"),
            },
        };
        Fill(
            At(28, optionTop - 4, 844, 1.4f),
            new Color(theme.edge.r, theme.edge.g, theme.edge.b, .4f)
        );
        for (int i = 0; i < keys.GetLength(0); i++)
        {
            float top = optionTop + i * 18;
            Write(At(28, top, 270, 22), keys[i, 0], 16, theme.quiet);
            Write(At(330, top, 260, 22), keys[i, 1], 16, usingPad ? theme.quiet : Cream);
            Write(At(602, top, 270, 22), keys[i, 2], 16, usingPad ? Cream : theme.quiet);
        }
    }

    float ControlSum() =>
        lookSensitivity
        + padSensitivity * 11
        + (invertY ? 101 : 0)
        + (sprintToggle ? 211 : 0)
        + (crouchToggle ? 431 : 0)
        + (invertDrive ? 877 : 0);

    string StatsKeyLabel() => waitingForStatsKey ? Txt("menu.pressKey") : statsKey.ToString();

    string RespawnKeyLabel() => waitingForRespawnKey ? Txt("menu.pressKey") : respawnKey.ToString();

    /// <summary>Nimmt die nächste Taste zum Platzieren des Seesterns. Escape bricht ab.</summary>
    void CatchRespawnKey()
    {
        if (!waitingForRespawnKey || Event.current.type != EventType.KeyDown)
            return;
        KeyCode key = Event.current.keyCode;
        if (key == KeyCode.None)
            return;
        if (key != KeyCode.Escape)
        {
            respawnKey = key;
            PlayerPrefs.SetInt("fernlicht.respawnKey", (int)respawnKey);
            PlayerPrefs.Save();
        }
        waitingForRespawnKey = false;
        Event.current.Use();
    }

    /// <summary>Nimmt die nächste Taste als neue Hologramm-Taste. Escape bricht ab.</summary>
    void CatchStatsKey()
    {
        if (!waitingForStatsKey || Event.current.type != EventType.KeyDown)
            return;
        KeyCode key = Event.current.keyCode;
        if (key == KeyCode.None)
            return;
        if (key != KeyCode.Escape)
        {
            statsKey = key;
            PlayerPrefs.SetInt("fernlicht.statsKey", (int)statsKey);
            PlayerPrefs.Save();
        }
        waitingForStatsKey = false;
        Event.current.Use();
    }

    /// <summary>Zeile mit Regler und Wert in Prozent.</summary>
    float OptionRow(string title, float value, float low, float high, float factory)
    {
        Write(At(28, optionTop, 296, 42), title, 20, Cream);
        Rect slider = At(330, optionTop + 7, 430, 28);
        value = MenuSlider(slider, value, low, high, factory);
        bool ask = menuNumber && LastFocused;
        if (TakeNumber(title, out int typed))
        {
            float before = value;
            value = Mathf.Clamp(typed * .01f, low, high);
            DialTurn(slider, (value - before) / (high - low));
        }
        int shown = Mathf.RoundToInt(value * 100);
        Rect plate = At(772, optionTop + 4, 100, 34);
        if (NumberPlate(plate, shown + " %", Cream, TextAnchor.MiddleRight) || ask)
            AskNumber(title, shown, Mathf.RoundToInt(low * 100), Mathf.RoundToInt(high * 100));
        optionTop += 48;
        return value;
    }

    bool OptionToggle(string title, bool value)
    {
        Write(At(28, optionTop, 296, 42), title, 20, Cream);
        value = MenuToggle(At(330, optionTop + 5, 200, 32), value);
        optionTop += 48;
        return value;
    }
}
