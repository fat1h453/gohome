using System;
using UnityEngine;

// Pausemenü mit Optionen.
public sealed partial class Fernlicht
{
    float optionTop; // Höhe der nächsten Zeile
    int hudPage; // gewählte Anzeige auf der Seite HUD

    static readonly string[] OptionPages = { "Audio", "Display", "HUD", "Controls" };

    /// <summary>Zeichnet das Pausemenü.</summary>
    void DrawOptions()
    {
        Rect window = Place(900, 690, escapeScale, new Vector2(.5f, .5f));
        DrawWindow(window, "PAUSED");
        escapePage = MenuTabs(At(28, 70, 844, 44), escapePage, OptionPages, OptionPages.Length);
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
            default:
                DrawControlOptions();
                break;
        }
        if (MenuButton(At(28, 596, 270, 48), "Resume", true))
        {
            Sound("uiBack", .5f);
            Toggle();
        }
        if (MenuButton(At(315, 596, 270, 48), "Restart game"))
            RestartGame();
        if (MenuButton(At(602, 596, 270, 48), "Quit game"))
            QuitGame();
        DrawHints(
            At(40, 651, 820, 24),
            "LB / RB  page      D-pad  select and change      A  confirm      X  reset      B  back",
            "Esc  back to the game"
        );
    }

    void DrawAudioOptions()
    {
        master = OptionRow("Master", master, 0, 1, 1);
        music = OptionRow("Music", music, 0, 1, 1);
        effects = OptionRow("Effects", effects, 0, 1, 1);
        nature = OptionRow("Ambience", nature, 0, 1, 1);
        bodySounds = OptionRow("Character", bodySounds, 0, 1, 1);
        ApplyMix();
    }

    void DrawDisplayOptions()
    {
        float check = DisplaySum();
        textScale = OptionRow("Text size", textScale, .7f, 1.5f, 1);
        screenEffects = OptionRow("Screen effects", screenEffects, 0, 1, 1);
        flashes = OptionToggle("Lightning and flashes", flashes);
        mild = OptionToggle("Reduce camera motion", mild);
        escapeScale = OptionRow("Size of this menu", escapeScale, .6f, 1.6f, 1);
        characterScale = OptionRow("Size of character setup", characterScale, .6f, 1.6f, 1);
        resultScale = OptionRow("Size of end screens", resultScale, .6f, 1.6f, 1);
        debugScale = OptionRow("Size of debug menu", debugScale, .6f, 1.6f, 1);
        if (MenuButton(At(602, 534, 270, 42), "Reset display"))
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
                MenuButton(chip, all[i].label + (all[i].visible ? "" : "  (off)"), i == hudPage, 18)
            )
                hudPage = i;
        }
        HudElement chosen = all[hudPage];
        Write(At(28, 246, 500, 34), chosen.label, 23, Mint, bold: true);
        DrawHudSettings(chosen, 28, 292, 404);
        Write(
            At(28, 412, 844, 50),
            "Position is relative to the normal place. Speech bubbles, hints, prompts and V-tistics still follow the character or object they belong to.",
            18,
            Dim,
            TextAnchor.UpperLeft,
            false,
            true
        );
        if (MenuButton(At(28, 484, 270, 46), "Reset this element"))
        {
            chosen.Reset();
            SaveInterface();
        }
        if (MenuButton(At(315, 484, 270, 46), "Reset all elements"))
            ResetHud();
        if (MenuButton(At(602, 484, 270, 46), "Arrange on screen", true))
        {
            hudEditing = true;
            hudChosen = hudPage;
        }
    }

    void DrawControlOptions()
    {
        float before = lookSensitivity + padSensitivity * 11 + (invertY ? 101 : 0);
        lookSensitivity = OptionRow("Mouse sensitivity", lookSensitivity, .2f, 3, 1);
        padSensitivity = OptionRow("Controller sensitivity", padSensitivity, .2f, 3, 1);
        invertY = OptionToggle("Invert vertical look", invertY);
        if (before != lookSensitivity + padSensitivity * 11 + (invertY ? 101 : 0))
            SaveInterface();
        Write(At(28, optionTop, 300, 42), "V-tistics key", 20, Cream);
        if (MenuButton(At(330, optionTop + 2, 250, 38), StatsKeyLabel()))
            waitingForStatsKey = true;
        optionTop += 58;
        string[,] keys =
        {
            { "Move", "W A S D", "Left stick" },
            { "Look", "Mouse", "Right stick" },
            { "Jump", "Space", "A" },
            { "Use", "E", "X" },
            { "Attack / aim", "Left / right click", "RT / LT" },
            { "Sprint / sneak", "Shift / C", "LB / B" },
            { "V-tistics", statsKey.ToString(), "Y" },
        };
        Fill(At(28, optionTop - 8, 844, 1.4f), new Color(Brass.r, Brass.g, Brass.b, .4f));
        for (int i = 0; i < keys.GetLength(0); i++)
        {
            float top = optionTop + i * 29;
            Write(At(28, top, 270, 27), keys[i, 0], 18, Dim);
            Write(At(330, top, 260, 27), keys[i, 1], 18, usingPad ? Dim : Cream);
            Write(At(602, top, 270, 27), keys[i, 2], 18, usingPad ? Cream : Dim);
        }
    }

    string StatsKeyLabel() => waitingForStatsKey ? "Press a key…" : statsKey.ToString();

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
        value = MenuSlider(At(330, optionTop + 7, 430, 28), value, low, high, factory);
        Write(
            At(776, optionTop, 96, 42),
            Mathf.RoundToInt(value * 100) + " %",
            20,
            Cream,
            TextAnchor.MiddleRight
        );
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

    /// <summary>Speichert die Einstellungen und beendet das Spiel.</summary>
    void QuitGame()
    {
        SaveMix();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
