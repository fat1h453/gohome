using System;
using UnityEngine;

// Debug-Menü. Die Regler stehen in Fernlicht.Tools.cs, die Schaltflächen der Seiten hier.
public sealed partial class Fernlicht
{
    static readonly string[] ToolPages =
    {
        PageWorld,
        PagePlayer,
        PageCharacter,
        PageCombat,
        PageWildlife,
        PageAnimals,
        PageGuard,
        PageClimate,
        PageWeather,
        PageDay,
        PageCamera,
        PageDistance,
        PageGlow,
        PageAudio,
        PageSkills,
        PageQuest,
        PageActions,
        PageRespawn,
        PageTexts,
        PageTerminal,
    };
    static readonly string[] BiomeNames = { "Jungle", "Autumn", "Desert", "Winter", "Water" };

    int toolPage; // geöffnete Seite im Debug-Menü
    int toolAnimal; // gewählte Tierart auf der Seite Animals
    Vector2 toolsScroll; // Scrollposition im Debug-Menü
    float settingRow; // Höhe der nächsten Zeile im Debug-Menü
    float toolsHeight = 400; // Inhaltshöhe der Seite, aus dem letzten Bild
    bool toolsDragged; // das Fenster wird gerade gezogen

    /// <summary>Zeichnet das Debug-Menü mit allen Seiten.</summary>
    void DrawDebugMenu()
    {
        const float width = 960,
            height = 720;
        Rect window = Place(width, height, debugScale, debugPlace);
        DragTools(window);
        DrawWindow(window, "DEBUG", debugAlpha);
        Write(At(150, 14, 640, 36), ToolStatus(), 18, Dim);

        int selected = MenuTabs(At(24, 62, 912, 80), toolPage, ToolPages, 10);
        if (selected != toolPage)
        {
            toolPage = selected;
            leaveField = true;
            toolsScroll = Vector2.zero;
        }
        string page = ToolPages[toolPage];
        toolsScroll = BeginMenuScroll(
            At(24, 152, 912, 388),
            toolsScroll,
            new Rect(0, 0, 888 * uiScale, toolsHeight * uiScale)
        );
        settingRow = 4;
        DrawToolHead(page);
        AnimalTuning animal =
            page == PageAnimals
                ? animalTunings[Mathf.Min(toolAnimal, animalTunings.Length - 1)]
                : null;
        foreach (Tool tool in Tools())
            if (tool.page == page && tool.animal == animal)
                DrawTool(tool);
        toolsHeight = settingRow + 6;
        EndMenuScroll();
        DrawToolFooter(page, animal);
    }

    /// <summary>Überblick über den Spielzustand für die Titelzeile.</summary>
    string ToolStatus()
    {
        int alive = 0;
        foreach (var creature in creatures)
            if (creature.health > 0)
                alive++;
        return $"{BiomeNames[biome]}   Stage {stage}   {alive}/{creatures.Count} alive   X {x:0.0}  Y {y:0.0}  Z {z:0.0}   HP {life:0}";
    }

    /// <summary>Zeile mit Regler, Wert, Bereich, Vorgabe und Zurücksetzen.</summary>
    void DrawTool(Tool tool)
    {
        float row = settingRow,
            value = tool.get(),
            high = tool.key == "solstice.life" ? maxLife : tool.high,
            standard = tool.key == "solstice.life" ? maxLife : tool.standard;
        settingRow += 40;
        bool changed = tool.Changed;
        if (changed)
            Fill(At(0, row, 4, 34), Brass);
        Write(At(12, row, 252, 34), tool.label, 19, changed ? Brass : Cream);
        float shown = Mathf.Clamp(value, tool.low, high),
            next;
        if (tool.whole && tool.high == 1)
            next = MenuToggle(At(272, row + 3, 200, 28), shown > .5f) ? 1 : 0;
        else
            next = MenuSlider(
                At(272, row + 5, 250, 25),
                shown,
                tool.low,
                high,
                standard,
                tool.whole
            );
        string number = tool.key == "solstice.dayPhase" ? GameTime(value) : value.ToString("0.###");
        Write(
            At(532, row, 110, 34),
            number + (tool.unit == "" ? "" : " " + tool.unit),
            19,
            changed ? Brass : Mint,
            TextAnchor.MiddleRight
        );
        Write(
            At(654, row, 146, 34),
            $"{tool.low:0.##}–{high:0.##}  ({standard:0.###})",
            17,
            Dim,
            TextAnchor.MiddleRight
        );
        if (PlateButton(At(810, row + 1, 74, 32), "Reset", false, 17))
            next = standard;
        // Gleicher Wert heißt: nicht bedient. So ändert reines Ansehen auch Werte außerhalb des Bereichs nicht.
        if (next != shown || next == standard && value != shown)
            ChangeTool(tool, next);
    }

    /// <summary>Schaltflächen oberhalb der Regler einer Seite.</summary>
    void DrawToolHead(string page)
    {
        switch (page)
        {
            case PageWorld:
                DrawSeedTools();
                break;
            case PageAnimals:
                for (int i = 0; i < animalTunings.Length; i++)
                    if (GridButton(i, animalTunings[i].label, i == toolAnimal, 6))
                        toolAnimal = i;
                EndGrid(animalTunings.Length, 6);
                break;
            case PageDay:
                string[] modes = { "Automatic", "Day", "Night" };
                for (int i = 0; i < modes.Length; i++)
                    if (GridButton(i, modes[i], dayMode == i))
                        SetDayMode(i);
                EndGrid(modes.Length);
                break;
            case PageGlow:
                ToolNote(
                    "Distance from the character at which each thing starts to glow. Per animal: page Animals. Save terminal: page Terminal."
                );
                break;
            case PageAudio:
                ToolNote("Same volumes as in the options. Changes are saved at once.");
                break;
            case PageSkills:
                ToolNote("Size and position of the hologram: Options > HUD > V-tistics.");
                ToolNote("The two levels are progress: they are only stored at the save terminal.");
                break;
            case PageQuest:
                DrawQuestTools();
                break;
            case PageActions:
                DrawActionTools();
                break;
            case PageRespawn:
                DrawStarTools();
                break;
            case PageTexts:
                DrawTextTools();
                break;
            case PageTerminal:
                DrawTerminalTools();
                break;
        }
    }

    void DrawSeedTools()
    {
        Write(At(12, settingRow, 200, 40), "Seed  " + worldSeed, 20, Cream);
        uiSkin.textField.fontSize = Mathf.RoundToInt(20 * uiScale);
        ReleaseField();
        GUI.SetNextControlName(TextControl + "seed");
        seedEntry = GUI.TextField(At(220, settingRow, 190, 40), seedEntry, 9);
        NoteField();
        if (MenuButton(At(422, settingRow, 200, 40), "Apply seed"))
        {
            if (int.TryParse(seedEntry, out int value) && value > 0)
                pendingWorld = value;
            else
                seedNote = "Use a positive seed with up to 9 digits.";
        }
        if (MenuButton(At(634, settingRow, 250, 40), "New random seed"))
            pendingWorld = 0;
        settingRow += 44;
        ToolNote(
            seedNote == ""
                ? "Rebuild at the crash site with your current gear and progress."
                : seedNote
        );
    }

    void DrawQuestTools()
    {
        bool grapple = ropes >= 3;
        (string, bool, Action)[] buttons =
        {
            ("Winter suit", coat, () => GrantDebugItems(0)),
            ("Fishing rod", rod, () => GrantDebugItems(1)),
            ("Snowball glove", laser, () => GrantDebugItems(2)),
            ("Grapple", grapple, () => GrantDebugItems(3)),
            ("All gear", coat && rod && laser && grapple, () => GrantDebugItems(4)),
        };
        ToolNote("Gear");
        DrawGrid(buttons);
        ToolNote("Travel to");
        DrawGrid(
            ("Wreck", false, () => WarpTo(0, 0, 0)),
            ("Gorilla", false, () => WarpTo(apeX, apeZ + 5, 0)),
            ("Bee", false, () => WarpTo(hiveX, hiveZ + 5, 0)),
            ("Rope A", false, () => WarpTo(ropeAX, ropeAZ + 1, 0)),
            ("Rope B", false, () => WarpTo(ropeBX, ropeBZ + 1, 0)),
            ("Inuit", false, () => WarpTo(nx, nz + 2, 0)),
            ("Fishing pond", false, () =>
                WarpTo(RX(4, pondA + 10, pondC), RZ(4, pondA + 10, pondC), 0)
            ),
            ("Jungle pool", false, () => WarpTo(poolX, poolZ + 10, 0)),
            ("Chest", false, () => WarpTo(boxX, boxZ + 2, 5)),
            ("Gate", false, () => WarpTo(Anchor(0).x, Anchor(0).z, 0)),
            ("Ledge 1", false, () => WarpTo(Anchor(1).x, Anchor(1).z, 1)),
            ("Ledge 2", false, () => WarpTo(Anchor(2).x, Anchor(2).z, 2)),
            ("Ledge 3", false, () => WarpTo(Anchor(3).x, Anchor(3).z, 3)),
            ("Ledge 4", false, () => WarpTo(Anchor(4).x, Anchor(4).z, 4)),
            ("Ledge 5", false, () => WarpTo(Anchor(5).x, Anchor(5).z, 5))
        );
    }

    void DrawStarTools()
    {
        ToolNote(
            $"Key: {respawnKey}, controller: R3.   "
                + (starOwned ? "Carried.   " : "Not carried.   ")
                + (starPlaced ? $"Placed {D(starAt.x, starAt.z):0} m away." : "None placed.")
        );
        DrawGrid(
            ("Give item", starOwned, GiveStar),
            ("Remove all", false, RemoveStars),
            ("Drop here", starDropped, DropStarHere),
            ("Test on the spot", false, TestRevival),
            ("Test rescue", false, TestRescue)
        );
    }

    void GiveStar()
    {
        starDropped = false;
        starOwned = true;
        petAt = PetPlace();
    }

    void RemoveStars()
    {
        starOwned = starDropped = starPlaced = false;
    }

    /// <summary>Lässt einen Seestern vor der Figur fallen, als wäre dort ein Feind besiegt worden.</summary>
    void DropStarHere()
    {
        if (starOwned || starDropped)
            return;
        float before = cfg.starChance;
        cfg.starChance = 101;
        MaybeDropStar(x + Sin(yaw) * 5, y + .5f, z + Cos(yaw) * 5);
        cfg.starChance = before;
    }

    /// <summary>Schließt das Menü und lässt die Figur mit einem getragenen Kanister sterben.</summary>
    void TestRevival()
    {
        CloseTools();
        if (state != StatePlaying)
            return;
        GiveStar();
        BeginDeath();
    }

    /// <summary>Schließt das Menü und lässt die Figur sterben. Ohne platzierten Seestern steht vorher einer hier.</summary>
    void TestRescue()
    {
        CloseTools();
        if (state != StatePlaying)
            return;
        if (!starPlaced)
        {
            GiveStar();
            PlaceStar();
        }
        if (starPlaced)
            BeginRescue();
    }

    void DrawActionTools() =>
        DrawGrid(
            ("Refill", false, Refill),
            ("Checkpoint here", false, SetCheckpoint),
            ("Respawn", false, Spawn),
            ("Clear cooldowns", false, ClearCooldowns),
            ("Sprint level up", false, RaiseSprintLevel),
            ("Preview arrow", false, () => skillLevelUpToast = cfg.notice),
            ("Hologram", skillStatsOpen, () => skillStatsOpen = !skillStatsOpen),
            (StatsKeyLabel() + "  (hologram key)", false, () => waitingForStatsKey = true),
            ("Wolf encounter", false, TestWolf),
            ("Heal wolves", false, HealWolves),
            ("Return bee", false, ReturnBee),
            ("Revive animals", false, ReviveAll)
        );

    /// <summary>Speichern und Verwerfen, Presets und Lage des Fensters.</summary>
    void DrawToolFooter(string page, AnimalTuning animal)
    {
        int changed = ChangedTools() + ChangedTexts();
        Fill(At(24, 545, 912, 1.4f), new Color(Brass.r, Brass.g, Brass.b, .5f));
        Write(
            At(24, 552, 440, 38),
            changed == 0 ? "All values saved"
                : changed == 1 ? "1 value changed temporarily"
                : changed + " values changed temporarily",
            20,
            changed == 0 ? Dim : Brass,
            bold: changed > 0
        );
        if (MenuButton(At(476, 552, 150, 38), "Reset page"))
        {
            ResetTools(page, animal);
            if (page == PageTexts)
                ResetTexts(textGroups[textGroup]);
        }
        if (MenuButton(At(634, 552, 146, 38), "Discard") && changed > 0)
        {
            DiscardTools();
            DiscardTexts();
        }
        if (MenuButton(At(788, 552, 148, 38), "Save", changed > 0) && changed > 0)
        {
            KeepTools();
            KeepTexts();
        }

        Write(At(24, 598, 90, 38), "Preset", 19, Cream);
        string[] presets = { "Cozy", "Standard", "Hard" };
        for (int i = 0; i < 3; i++)
            if (MenuButton(At(114 + i * 118, 598, 110, 38), presets[i]))
                BuiltInPreset(i);
        if (MenuButton(At(476, 598, 150, 38), "Load my own"))
            Preset(false);
        if (MenuButton(At(634, 598, 146, 38), "Store my own"))
            Preset(true);
        if (MenuButton(At(788, 598, 148, 38), "Resume", true))
            CloseTools();

        float before = debugPlace.x + debugPlace.y * 7 + debugAlpha * 31;
        Write(At(24, 646, 90, 28), "Window", 19, Cream);
        debugPlace.x = WindowSlider(114, "Left / right", debugPlace.x, 0, .5f);
        debugPlace.y = WindowSlider(392, "Up / down", debugPlace.y, 0, .5f);
        debugAlpha = WindowSlider(670, "Opacity", debugAlpha, .3f, 1);
        if (before != debugPlace.x + debugPlace.y * 7 + debugAlpha * 31)
            SaveInterface();
        DrawHints(
            At(40, 682, 880, 24),
            "LB / RB  page      D-pad  select and change      A  confirm      X  reset      B  close",
            "Drag the title bar to move the window      P  close"
        );
    }

    float WindowSlider(float left, string title, float value, float low, float standard)
    {
        Write(At(left, 646, 104, 28), title, 18, Dim);
        return MenuSlider(At(left + 108, 649, 154, 23), value, low, 1, standard);
    }

    /// <summary>Verschiebt das Fenster an der Titelleiste.</summary>
    void DragTools(Rect window)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && At(0, 0, 960, 54).Contains(e.mousePosition))
        {
            toolsDragged = true;
            dragGrip = e.mousePosition - window.position;
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && toolsDragged)
        {
            Rect safe = Safe;
            float freeX = safe.width - window.width,
                freeY = safe.height - window.height;
            if (freeX > 1)
                debugPlace.x = Sat((e.mousePosition.x - dragGrip.x - safe.x) / freeX);
            if (freeY > 1)
                debugPlace.y = Sat((e.mousePosition.y - dragGrip.y - safe.y) / freeY);
            e.Use();
        }
        else if (e.type == EventType.MouseUp && toolsDragged)
        {
            toolsDragged = false;
            SaveInterface();
        }
    }

    /// <summary>Hinweis oder Überschrift auf einer Seite.</summary>
    void ToolNote(string text)
    {
        Write(At(12, settingRow, 870, 28), text, 18, Dim);
        settingRow += 34;
    }

    void DrawGrid(params (string name, bool active, Action run)[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
            if (GridButton(i, buttons[i].name, buttons[i].active))
                buttons[i].run();
        EndGrid(buttons.Length);
    }

    bool GridButton(int index, string text, bool active, int columns = 4)
    {
        float width = 884f / columns;
        return MenuButton(
            At(4 + index % columns * width, settingRow + index / columns * 46, width - 8, 40),
            text,
            active
        );
    }

    void EndGrid(int count, int columns = 4) =>
        settingRow += (count + columns - 1) / columns * 46 + 6;

    void Refill()
    {
        life = maxLife;
        heat = 0;
        water = 100;
        injury = 0;
    }

    void SetCheckpoint()
    {
        safeX = x;
        safeZ = z;
        safeYaw = yaw;
    }

    void ClearCooldowns()
    {
        attack = 0;
        invul = 0;
        inuitShotCooldown = 0;
        latch = 0;
    }

    void RaiseSprintLevel()
    {
        sprintSkillLevel = Whole(Min(sprintSkillMaxLevel, sprintSkillLevel + 1));
        sprintSkillProgress = 0;
        skillLevelUpToast = cfg.notice;
        orbLevelUpType = 1;
        Sound("reward", .72f);
    }

    void HealWolves()
    {
        for (int i = 7; i <= 9; i++)
            Revive(i);
    }

    void ReturnBee()
    {
        flee = 0;
        beeX = hiveX;
        beeZ = hiveZ;
    }

    /// <summary>Gibt Ausrüstung zum Testen oder nimmt sie wieder weg.</summary>
    void GrantDebugItems(int item)
    {
        if (item == 4)
        {
            bool remove = coat && rod && laser && ropes >= 3;
            coat = rod = laser = !remove;
            ropes = remove ? 0 : 3;
            stinger = !remove;
        }
        else if (item == 0)
            coat = !coat;
        else if (item == 1)
        {
            rod = !rod;
            rodDropped = false;
        }
        else if (item == 2)
            laser = !laser;
        else if (item == 3)
        {
            bool remove = ropes >= 3;
            ropes = remove ? 0 : 3;
            stinger = !remove;
        }
    }
}
