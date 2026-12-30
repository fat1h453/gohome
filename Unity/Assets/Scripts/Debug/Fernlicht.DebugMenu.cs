using System;
using System.Collections.Generic;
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
        PageCanisters,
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
        PageGear,
        PageJungle,
        PageAntenna,
        PageKnights,
        PageCastle,
        PageDuel,
        PageSea,
        PageShip,
        PageApes,
        PagePrison,
        PageShield,
        PageElves,
        PageRespawn,
        PageTexts,
        PageTerminal,
        PageMenus,
        PageHologram,
        "Story shortcuts",
        "Inventor",
        "Duel Storm",
        "Turtle Spray",
        "Lava Slide",
        "Radio Station",
        "Dragonfly",
        "Royal Audience",
        "Cell Flight",
        "Panic",
        "Car Planet",
        "Tools XYZ",
        "Court XYZ",
        "World XYZ",
        "Cam Strike",
        "Cam Rescue",
        "Cam Slide",
        "Cam Radio",
        "Cam Jewel",
        "Cam Spell",
        "Cam Flight",
        "Cam Planet",
        "SFX Storm",
        "SFX Desert",
        "SFX Court",
        "FX Weather",
        "FX Story",
        "Story hints",
        "Air details",
        "Flight details",
        "Tool poses",
        "Ruin poses",
        "Motor poses",
        "Gestures",
        "Wreck and Flight",
        "Turtle Shield",
        "Net and Cross",
        "Royal Portrait",
        "UFO and Igloo",
        "Workshop Air",
        "Jewel on Pack",
        "Cell Tumble",
        "Panic Faces",
        "Scrapyard",
        "Yard Fence",
        "Yard Scrap",
        "Yard Steam",
        "Yard Wake",
        "Yard Play",
        "Living Cars",
        "Rich and Poor",
        "Traveler Outfit",
        "Robot Stage",
        "Robot Spray",
        "Robot Barber",
        "Robot Gaze",
        "Robot Text",
        "Robot Dial",
        "Die Punch",
        "Robot Launch",
        "Robot Crash",
        "Robot Lever",
        "Robot Scope",
        "Robot Die",
        "Editor Speed",
        "Color Mix",
        "Editor Icons",
        "Cell Sound",
        "Footwork",
        "Crane Rescue",
        "Tow Hook",
        "Head Landing",
        "World Models",
        "Kangaroo",
        "Kangaroo Rope",
        "Kangaroo Boxing",
        "Snail Reverse",
        "Menu Hologram",
        "Menu Touch",
        "Monitors",
        "Cook Pot",
        "Menu Dial",
        "Sky",
        "Rooster",
        "Penguin Voice",
        "Penguin",
        "Yard Bike",
        "Rider Pose",
        "Butter",
        "Car Life",
        "Snobs",
        "Tyre Planet",
        "Bike Physics",
        "Highway",
        "Cinema",
        "Cell Physics",
        "Living Space",
    };
    const int TabsPerGroup = 18;

    // Überpunkte nach Spielbereich. Die Reihenfolge von ToolPages bleibt, hier werden die Seiten nur einsortiert.
    static readonly (string name, string[] pages)[] ToolCategories =
    {
        (
            "Figure",
            new[]
            {
                PagePlayer, PageCharacter, PageSkills, PageCombat, PageGear, PageActions, PageRespawn, PageShield,
                "Turtle Shield", "Turtle Spray", "Gestures", "Tool poses", "Ruin poses", "Motor poses", "Footwork",
                "Traveler Outfit", "Head Landing", "Jewel on Pack",
            }
        ),
        (
            "Animals",
            new[]
            {
                PageWildlife, PageAnimals, PageGuard, "Penguin", "Kangaroo", "Kangaroo Rope", "Kangaroo Boxing",
                "Snail Reverse", "Dragonfly", "Panic", "Panic Faces",
            }
        ),
        (
            "World",
            new[]
            {
                PageWorld, PageClimate, PageWeather, PageDay, PageDistance, PageGlow, PageJungle, PageCanisters,
                "Sky", "World Models", "World XYZ", "Air details", "FX Weather", "Lava Slide", "Cook Pot",
            }
        ),
        (
            "Story",
            new[]
            {
                PageQuest, "Story shortcuts", "Story hints", "FX Story", PageAntenna, PageKnights, PageCastle,
                PageDuel, "Duel Storm", "Court XYZ", "Royal Audience", "Royal Portrait", PageElves, PageSea,
                PageShip, PageApes, PagePrison, "Net and Cross",
            }
        ),
        (
            "Gadgets",
            new[]
            {
                "Inventor", "Radio Station", "Cell Flight", "Cell Tumble", "Cell Physics", "Living Space", "Flight details", "Wreck and Flight",
                "UFO and Igloo", "Workshop Air", "Tools XYZ",
            }
        ),
        (
            "Car planet",
            new[]
            {
                "Car Planet", "Scrapyard", "Yard Fence", "Yard Scrap", "Yard Steam", "Yard Wake", "Yard Play",
                "Living Cars", "Rich and Poor", "Crane Rescue", "Tow Hook", "Yard Bike", "Rider Pose", "Butter", "Car Life", "Snobs", "Tyre Planet", "Bike Physics", "Highway",
            }
        ),
        (
            "Robot",
            new[]
            {
                "Robot Stage", "Robot Spray", "Robot Barber", "Robot Gaze", "Robot Text", "Robot Dial", "Die Punch", "Robot Launch",
                "Robot Crash", "Robot Lever", "Robot Scope", "Robot Die", "Editor Speed", "Color Mix", "Editor Icons",
            }
        ),
        (
            "Camera",
            new[]
            {
                PageCamera, "Cam Strike", "Cam Rescue", "Cam Slide", "Cam Radio", "Cam Jewel", "Cam Spell",
                "Cam Flight", "Cam Planet", "Cinema",
            }
        ),
        (
            "Sound",
            new[] { PageAudio, "Rooster", "Penguin Voice", "SFX Storm", "SFX Desert", "SFX Court", "Cell Sound" }
        ),
        (
            "Menus",
            new[]
            {
                PageMenus, PageTexts, PageTerminal, PageHologram, "Menu Hologram", "Menu Touch", "Menu Dial",
                "Monitors",
            }
        ),
    };

    // Seiten je Registerseite, höchstens TabsPerGroup. Vergessene Seiten landen unter Other.
    static readonly (string title, int[] pages)[] toolGroups = SplitToolPages();
    static readonly int[] toolOrder = FlattenToolGroups();

    static (string, int[])[] SplitToolPages()
    {
        var left = new List<int>();
        for (int i = 0; i < ToolPages.Length; i++)
            left.Add(i);
        var groups = new List<(string, int[])>();
        void Add(string name, List<int> pages)
        {
            int count = (pages.Count + TabsPerGroup - 1) / TabsPerGroup;
            for (int i = 0; i < count; i++)
            {
                int offset = i * TabsPerGroup;
                groups.Add(
                    (
                        count > 1 ? $"{name} {i + 1}" : name,
                        pages.GetRange(offset, Math.Min(TabsPerGroup, pages.Count - offset)).ToArray()
                    )
                );
            }
        }
        foreach (var (name, pages) in ToolCategories)
        {
            var found = new List<int>();
            foreach (string page in pages)
            {
                int index = Array.IndexOf(ToolPages, page);
                if (index >= 0 && left.Remove(index))
                    found.Add(index);
            }
            Add(name, found);
        }
        Add("Other", left);
        return groups.ToArray();
    }

    static int[] FlattenToolGroups()
    {
        var order = new List<int>();
        foreach (var (_, pages) in toolGroups)
            order.AddRange(pages);
        return order.ToArray();
    }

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
        FadePlates(debugAlpha);
        Write(At(150, 14, 480, 36), ToolStatus(), 18, theme.quiet);

        ReleaseField();
        DrawSearchField();
        FindTools();
        AnimalTuning animal = null;
        if (Searching)
            DrawSearchHits();
        else
            animal = DrawToolPage();
        DrawSearchFocus();
        NoteField();
        DrawToolFooter(ToolPages[toolPage], animal);
    }

    /// <summary>Kartenreiter und Inhalt der geöffneten Seite. Liefert die gewählte Tierart der Seite Animals.</summary>
    AnimalTuning DrawToolPage()
    {
        int group = 0;
        while (group < toolGroups.Length - 1 && Array.IndexOf(toolGroups[group].pages, toolPage) < 0)
            group++;
        int[] shown = toolGroups[group].pages;
        var tabs = new string[shown.Length];
        for (int i = 0; i < shown.Length; i++)
            tabs[i] = ToolPages[shown[i]];
        int shift = menuTab;
        int selected = shown[MenuTabs(At(74, 100, 812, 111), Math.Max(0, Array.IndexOf(shown, toolPage)), tabs, 6)];
        // Schultertasten blättern in der Reihenfolge der Überpunkte
        if (shift != 0 && Event.current.type == EventType.Repaint)
            selected = toolOrder[(Array.IndexOf(toolOrder, toolPage) + shift + toolOrder.Length) % toolOrder.Length];
        if (PlateButton(At(24, 100, 44, 111), "<", false, 24))
            selected = toolGroups[(group + toolGroups.Length - 1) % toolGroups.Length].pages[0];
        if (PlateButton(At(892, 100, 44, 111), ">", false, 24))
            selected = toolGroups[(group + 1) % toolGroups.Length].pages[0];
        Write(
            At(640, 14, 270, 36),
            $"{toolGroups[group].title} · {group + 1} / {toolGroups.Length}",
            17,
            theme.quiet
        );
        if (selected != toolPage)
        {
            toolPage = selected;
            leaveField = true;
            toolsScroll = Vector2.zero;
        }
        string page = ToolPages[toolPage];
        toolsScroll = BeginMenuScroll(
            At(24, 218, 912, page == PageHologram ? 140 : 322),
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
            if (
                tool.page == page
                && tool.animal == animal
                && (tool.group == null || tool.group == textGroups[textGroup])
            )
                DrawTool(tool);
        toolsHeight = settingRow + 6;
        EndMenuScroll();
        if (page == PageHologram)
            DrawHologramPreview();
        return animal;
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
            Fill(At(0, row, 4, 34), theme.edge);
        Write(At(12, row, 252, 34), tool.label, 19, changed ? theme.edge : Cream);
        float shown = Mathf.Clamp(value, tool.low, high),
            next;
        if (tool.whole && tool.high == 1 && tool.low == 0)
            // So breit wie ein Regler, sonst überspringt die Auswahl per Steuerkreuz den Schalter
            next = MenuToggle(At(272, row + 3, 250, 28), shown > .5f) ? 1 : 0;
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
            changed ? theme.edge : theme.accent,
            TextAnchor.MiddleRight
        );
        Write(
            At(654, row, 146, 34),
            $"{tool.low:0.##}–{high:0.##}  ({standard:0.###})",
            17,
            theme.quiet,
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
                DrawBossHours(animalTunings[toolAnimal]);
                break;
            case PageDay:
                string[] modes = { "Automatic", "Day", "Night" };
                for (int i = 0; i < modes.Length; i++)
                    if (GridButton(i, modes[i], dayMode == i))
                        SetDayMode(i);
                EndGrid(modes.Length);
                break;
            case "Rooster":
                DrawRoosterTools();
                break;
            case "Car Life":
                DrawErrandTools();
                break;
            case "Cook Pot":
                if (GridButton(0, "Cook the fish now", false))
                    CookFish();
                EndGrid(1);
                break;
            case "Butter":
                ToolNote("Plays in front of the options menu. It starts by itself at an FPS limit of 120 or higher.");
                if (GridButton(0, "Play gimmick", false))
                    PlayButter();
                EndGrid(1);
                break;
            case "Rider Pose":
                DrawRiderTools();
                break;
            case "Penguin Voice":
                DrawPenguinVoiceTools();
                break;
            case PageGlow:
                ToolNote(
                    "Distance from the character at which each thing starts to glow. Per animal: page Animals. Save terminal: page Terminal. Breathing canisters: their own page."
                );
                break;
            case PageCanisters:
                ToolNote(
                    $"Now {fires.Count} canisters. 1 x is the world as generated. The desert has none by itself, there 1 x is an average biome."
                );
                break;
            case PageAudio:
                ToolNote("Same volumes as in the options. Changes are saved at once.");
                break;
            case PageSkills:
                ToolNote(
                    "Hologram: page Hologram, its size and position: Options > HUD > V-tistics."
                );
                ToolNote("The two levels are progress: they are only stored at the save terminal.");
                break;
            case PageQuest:
                DrawQuestTools();
                break;
            case PageGear:
                DrawGrid(
                    ("Test combining", fuseItem != null, TestFusion),
                    ("King squid kneels", bananaGiver != null, TestGift)
                );
                break;
            case PageActions:
                DrawActionTools();
                break;
            case PageJungle:
                DrawJungleTools();
                break;
            case PageAntenna:
                DrawAntennaTools();
                break;
            case PageKnights:
                ToolNote(
                    "Lizards and buffalos are the knights, foxes the nobles, a white fox and a peacock the royal couple."
                );
                DrawGrid(("Go to the castle", InRealm, JumpToRealm),
                    ("Visit the frog bard", false, () => WarpToCourt(0)),
                    ("Visit the badger smith", false, () => WarpToCourt(1)),
                    ("Visit the castle snail", false, () => WarpToCourt(2)),
                    ("Fly home", false, () =>
                    {
                        if (dragonAct == DragonRests)
                            RideHome();
                    }));
                break;
            case PageCastle:
                ToolNote(
                    "Hit someone in the castle: exactly one counterattack. The king and queen throw you to the dragon."
                );
                DrawGrid(
                    ("Lizard strikes", false, () => TestCounter(FolkLizard)),
                    ("Buffalo strikes", false, () => TestCounter(FolkBuffalo)),
                    ("Fox strikes", false, () => TestCounter(FolkNoble)),
                    ("Anger the king", story == StoryBind, () => TestCounter(FolkKing)),
                    ("Visit the apothecary", false, WarpToStall)
                );
                break;
            case PageDuel:
            case PageSea:
            case PageShip:
            case PageApes:
                DrawStoryTools();
                break;
            case PagePrison:
                DrawPrisonTools();
                break;
            case "Story shortcuts":
                ContinuationButtons();
                break;
            case PageShield:
                DrawShieldTools();
                break;
            case PageElves:
                ToolNote(
                    "Four elves fly behind you in the winter biome, two on your left and two on your right. Each pair carries a fireplace. They come as soon as you wear the winter suit."
                );
                DrawGrid(("Winter biome with suit", elvesOut, WarpToElves));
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
            case PageMenus:
                DrawScreenTools();
                break;
            case PageHologram:
                DrawHologramTools();
                break;
        }
    }

    /// <summary>Tierart eines Biom-Bosses, sonst -1.</summary>
    static int BossKind(AnimalTuning animal) =>
        speciesTable.TryGetValue(animal.id, out Species species)
        && species.kind >= KindOwl
        && species.kind <= KindSquid
            ? species.kind
            : -1;

    /// <summary>Auswahl für Biom-Bosse, zu welcher Tageszeit sie erscheinen.</summary>
    void DrawBossHours(AnimalTuning animal)
    {
        if (BossKind(animal) < 0)
            return;
        Tool hours = Array.Find(Tools(), tool => tool.key.EndsWith(animal.id + ".hours"));
        string[] names = { "Only at night", "Only by day", "At any time" };
        for (int i = 0; i < names.Length; i++)
            if (GridButton(i, names[i], Whole(animal.hours) == i, 3))
                ChangeTool(hours, i);
        EndGrid(names.Length, 3);
    }

    void DrawSeedTools()
    {
        Write(At(12, settingRow, 200, 40), "Seed  " + worldSeed, 20, Cream);
        uiSkin.textField.fontSize = Mathf.RoundToInt(20 * uiScale);
        GUI.SetNextControlName(TextControl + "seed");
        seedEntry = GUI.TextField(At(220, settingRow, 190, 40), seedEntry, 9);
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
        bool grapple = HasGrapple;
        (string, bool, Action)[] buttons =
        {
            ("Winter suit", coat, () => GrantDebugItems(0)),
            ("Fishing rod", rod, () => GrantDebugItems(1)),
            ("Snowball glove", laser, () => GrantDebugItems(2)),
            ("Grapple", grapple, () => GrantDebugItems(3)),
            ("Jump boots", boots, () => GrantDebugItems(5)),
            ("Fish", stage == StageFish, GrantFish),
            ("Rope", ropes > 0, () => ropes = ropes > 0 ? 0 : 3),
            ("Bee sting", stinger, () => stinger = !stinger),
            ("Respawn item", starOwned, () =>
            {
                if (starOwned)
                    starOwned = false;
                else
                    GiveStar();
            }),
            ("Ice banana", bananaOwned, () => bananaOwned = !bananaOwned),
            ("Antenna", antennaOwned, () =>
            {
                antennaOwned = !antennaOwned;
                dragonWait = -1;
            }),
            ("Drop rope here", ropeDropped, DropRopeHere),
            ("All gear", coat && rod && laser && grapple && boots, () => GrantDebugItems(4)),
        };
        ToolNote("Gear");
        DrawGrid(buttons);
        ToolNote("Biome bosses (turns to their time of day, see page Animals)");
        DrawGrid(
            ("Autumn: owl", false, () => WarpToBoss(KindOwl)),
            ("Jungle: giant snail", false, () => WarpToBoss(KindSnail)),
            ("Water: king squid", false, () => WarpToBoss(KindSquid)),
            ("Winter: yeti", false, () => WarpToBoss(KindYeti))
        );
        ToolNote("Travel to");
        DrawGrid(
            ("Wreck", false, () => WarpTo(0, 0, 0)),
            ("Gorilla", false, () => WarpTo(apeX, apeZ + 5, 0)),
            ("Bee", false, () => WarpTo(hiveX, hiveZ + 5, 0)),
            ("Monkey", false, WarpToMonkey),
            ("Kangaroo (behind it)", false, WarpToKangaroo),
            ("Rod trunks", false, WarpToTrunks),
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
        DrawPlayTime();
    }

    /// <summary>Springt durch den Schluss: Einladung, Dialog, Felsen, Dank, Begrüßung und Begleiter.</summary>
    void DrawJungleTools()
    {
        string[] steps =
        {
            "Fish not delivered",
            "Invited to the igloo",
            "Gorilla under the boulder",
            "Animals are friends",
        };
        ToolNote("Now: " + steps[ending] + (apeFollows ? ", gorilla follows" : ""));
        DrawGrid(
            ("Deliver fish", ending == EndingNone, () => WarpToEnding(EndingNone)),
            ("Igloo visit", ending == EndingInvited, () => WarpToEnding(EndingInvited)),
            ("Boulder", ending == EndingTold, () => WarpToEnding(EndingTold)),
            ("Friends", ending == EndingFreed, () => WarpToEnding(EndingFreed)),
            ("Fling boulder", Flinging, StartFlingTest),
            ("Thanks", jungleScene == SceneThanks, () => TestJungleScene(SceneThanks)),
            ("Greeting", jungleScene == SceneGreet, () => TestJungleScene(SceneGreet)),
            ("Gorilla follows", apeFollows, FollowTest),
            ("Ice banana", bananaOwned, () => bananaOwned = !bananaOwned),
            ("Drop ice banana", bananaDropped, () =>
                DropHere(ref bananaDropped, ref bananaFrom, ref bananaDrop, ref bananaDropClock)
            ),
            ("Ice arms", apeIce, () => apeIce = !apeIce),
            ("Eat ice banana", apeEating >= 0, () =>
            {
                CloseTools();
                WarpToEnding(EndingFreed);
                apeIce = false;
                apeEating = -1;
                apeIceGrown = 0;
                bananaOwned = true;
                if (Ape() is Animal ape)
                    WarpTo(ape.x + Sin(ape.dir) * 3, ape.z + Cos(ape.dir) * 3, 0);
            })
        );
        ToolNote(
            "Passing by: every friend rejoices each time you come within reach. Dialogue lines: page Texts, group Igloo. Lights: page Glow."
        );
    }

    void WarpToEnding(int step)
    {
        JumpToEnding(step);
        if (step == EndingNone)
            WarpTo(nx + 1, nz + 1.4f, 0);
        else if (step == EndingInvited)
            WarpTo(IglooX, IglooZ + 8, 0);
        else
            WarpTo(apeX + 7 * Sin(TrapTurn), apeZ + 7 * Cos(TrapTurn), 0);
        yaw = dir = step <= EndingInvited ? 3.1415927f : TrapTurn + 3.1415927f;
    }

    void WarpToElves()
    {
        coat = true;
        WarpTo(IglooX, IglooZ + 11, 0);
    }

    void StartFlingTest()
    {
        CloseTools();
        WarpToEnding(EndingTold);
        StartFling();
    }

    void TestJungleScene(int scene)
    {
        CloseTools();
        if (ending != EndingFreed || biome != BiomeJungle)
            WarpToEnding(EndingFreed);
        StartJungleScene(scene);
    }

    void FollowTest()
    {
        if (ending != EndingFreed)
            JumpToEnding(EndingFreed);
        apeFollows = !apeFollows;
        ResetCompanion();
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
        if (!starOwned && !starDropped)
            DropStar(x + Sin(yaw) * 5, y + .5f, z + Cos(yaw) * 5);
    }

    /// <summary>Zeigt Seil + Stachel = Greifhaken, ohne den Fortschritt zu ändern.</summary>
    void TestFusion()
    {
        CloseTools();
        StartFusion("rope", "sting", "grapple", null);
    }

    /// <summary>Holt den Königstintenfisch besiegt vor die Figur, er bietet die Eisbanane an.</summary>
    void TestGift()
    {
        CloseTools();
        bananaOwned = bananaDropped = apeIce = false;
        foreach (Animal e in creatures)
        {
            if (e.kind != KindSquid)
                continue;
            e.x = x + Sin(yaw) * 5;
            e.z = z + Cos(yaw) * 5;
            e.y = H(e.x, e.z);
            e.dir = yaw + 3.1415927f;
            e.health = 0;
            e.night.shown = 1;
            CalmDown(e);
            StartRespawn(e);
            e.looted = true;
            DropBanana(e);
            return;
        }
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
            ("Boost level up", false, RaiseBoostLevel),
            ("Preview arrow", false, () => skillLevelUpToast = cfg.notice),
            ("Hologram", skillStatsOpen, () => skillStatsOpen = !skillStatsOpen),
            (StatsKeyLabel() + "  (hologram key)", false, () => waitingForStatsKey = true),
            ("Wolf encounter", false, TestWolf),
            ("Heal wolves", false, HealWolves),
            ("Return bee", false, ReturnBee),
            ("Revive animals", false, ReviveAll),
            ("Call night animal", false, CallNightCreature)
        );

    /// <summary>Speichern und Verwerfen, Presets und Lage des Fensters.</summary>
    void DrawToolFooter(string page, AnimalTuning animal)
    {
        int changed = ChangedTools() + ChangedTexts();
        Fill(At(24, 545, 912, 1.4f), new Color(theme.edge.r, theme.edge.g, theme.edge.b, .5f));
        Write(
            At(24, 552, 440, 38),
            changed == 0 ? "All values saved"
                : changed == 1 ? "1 value changed, saved on closing"
                : changed + " values changed, saved on closing",
            20,
            changed == 0 ? theme.quiet : theme.edge,
            bold: changed > 0
        );
        if (MenuButton(At(476, 552, 150, 38), Searching ? "Reset hits" : "Reset page"))
        {
            if (Searching)
                ResetHits();
            else
                ResetTools(page, animal);
            if (!Searching && page == PageTexts)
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
        debugAlpha = WindowSlider(670, "Opacity", debugAlpha, 0, 1);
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
        Write(At(left, 646, 104, 28), title, 18, theme.quiet);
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
        if (headSearch)
        {
            if (!Hits(text))
                return;
            HitFound();
        }
        Write(At(12, settingRow, 870, 28), text, 18, theme.quiet);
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
        if (headSearch)
        {
            // Bei der Suche rücken die passenden Schaltflächen zusammen
            if (!Hits(ToolPages[toolSearchPage], text))
                return false;
            HitFound();
            index = headHits++;
            columns = 4;
        }
        float width = 884f / columns;
        return MenuButton(
            At(4 + index % columns * width, settingRow + index / columns * 46, width - 8, 40),
            text,
            active
        );
    }

    void EndGrid(int count, int columns = 4)
    {
        if (headSearch)
        {
            count = headHits;
            columns = 4;
            headHits = 0;
            if (count == 0)
                return;
        }
        settingRow += (count + columns - 1) / columns * 46 + 6;
    }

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

    void RaiseBoostLevel()
    {
        boostSkillLevel = Mathf.Min(boostSkillMaxLevel, boostSkillLevel + 1);
        boostSkillProgress = 0;
        skillLevelUpToast = cfg.notice;
        orbLevelUpType = 3;
        Sound("reward", .72f);
    }

    /// <summary>Neben den nächsten lebenden Affen, sonst zum Heimatplatz des ersten.</summary>
    void WarpToMonkey()
    {
        Animal goal = null;
        foreach (Animal e in creatures)
            if (e.kind == KindMonkey && (goal == null || goal.health <= 0 && e.health > 0))
                goal = e;
        if (goal != null)
            WarpTo(goal.x, goal.z + 5, 0);
    }

    /// <summary>Neben den ersten Baumstamm, die Angel im Blick.</summary>
    void WarpToTrunks()
    {
        Thing first = rodRoute[0],
            second = rodRoute[1];
        float away = Atan2(first.x - second.x, first.z - second.z);
        WarpTo(first.x + 4 * Sin(away), first.z + 4 * Cos(away), 0);
        yaw = dir = away + 3.1415927f;
    }

    /// <summary>Legt ein Seil vor die Figur, als wäre dort das Känguru besiegt worden.</summary>
    void DropRopeHere()
    {
        if (HasGrapple || ropes > 0 || ropeDropped)
            return;
        float a = x + 2 * Sin(yaw),
            c = z + 2 * Cos(yaw);
        ropeDropped = true;
        ropeDrop = new Vector3(a, Max(H(a, c), -.95f), c);
        ropeFrom = ropeDrop + Vector3.up;
        ropeDropClock = clock;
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
        if (!beePresent)
            beeRespawn = 0; // Swarm holt sie im nächsten Schritt zurück
    }

    /// <summary>Gibt den Fisch für den Inuit oder nimmt ihn wieder. Ohne Angel und Handschuh nähme er ihn nicht an.</summary>
    void GrantFish()
    {
        if (stage == StageFish)
        {
            stage = StageRod;
            return;
        }
        coat = rod = laser = true;
        ending = EndingNone;
        stage = StageFish;
        Nearby();
    }

    /// <summary>Lässt das Nachttier des Bioms sofort erscheinen und stellt die Figur in seine Nähe.</summary>
    void WarpToBoss(int kind)
    {
        Animal boss = creatures.Find(e => e.kind == kind && e.night != null);
        if (boss == null)
            return;
        cfg.nightCreatures = 1;
        bool byDay = Whole(AnimalConfig(boss).hours) == HoursDay;
        if (dayMode != 0)
            dayMode = byDay ? 1 : 2;
        dayPhase = byDay ? 0 : .5f;
        daylight = DaylightAt(dayPhase);
        if (!boss.night.here || boss.health <= 0)
            RiseFromGround(boss);
        boss.night.shown = 1;
        // Freier Platz mit Blick auf das Tier
        float way = 0;
        for (int i = 0; i < 16; i++)
        {
            way = i * .3927f;
            float a = boss.x + 11 * Sin(way),
                c = boss.z + 11 * Cos(way);
            if (Edge(a, c) < -3 && Abs(H(a, c) - boss.y) < 2 && Zone(a, c) == Zone(boss.x, boss.z))
                break;
        }
        WarpTo(boss.x + 11 * Sin(way), boss.z + 11 * Cos(way), 0);
        yaw = dir = way + 3.1415927f;
    }

    /// <summary>Gibt Ausrüstung zum Testen oder nimmt sie wieder weg.</summary>
    void GrantDebugItems(int item)
    {
        if (item == 4)
        {
            bool remove = coat && rod && laser && HasGrapple && boots;
            coat = rod = laser = boots = !remove;
            GrantGrapple(!remove);
        }
        else if (item == 0)
            coat = !coat;
        else if (item == 1)
        {
            rod = !rod;
        }
        else if (item == 2)
            laser = !laser;
        else if (item == 3)
            GrantGrapple(!HasGrapple);
        else if (item == 5)
        {
            boots = !boots;
            bootsDropped = false;
        }
    }

    /// <summary>Gibt oder nimmt den Greifhaken samt Seil, Stachel und Questschritt.</summary>
    void GrantGrapple(bool give)
    {
        ropes = give ? 3 : 0;
        stinger = give;
        ropeDropped = false;
        if (give)
            stage = Mathf.Max(stage, StageGrapple);
        else if (stage < StageSuit)
            stage = StageStart;
    }
}
