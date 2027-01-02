using System;
using System.Collections.Generic;
using UnityEngine;

// Gliederung des Debug-Menüs: Überpunkte mit ihren Seiten und die Liste am linken Rand.
// Ein Regler gehört über den Seitennamen in seiner Zeile (Cfg, Own, Volume und so weiter) zu einer Seite. Eine neue Seite
// braucht nur einen Eintrag in ToolChapters. FernHolo.DebugGroups meldet Regler, deren Seite hier fehlt.
public sealed partial class Fernlicht
{
    static readonly (string name, string[] pages)[] ToolChapters =
    {
        (
            "Figure",
            new[]
            {
                PagePlayer,
                PageCharacter,
                PageSkills,
                PageCombat,
                PageActions,
                "Footwork",
                "Gestures",
                "Tool poses",
                "Ruin poses",
                "Head Landing",
                "Traveler Outfit",
            }
        ),
        (
            "Items",
            new[]
            {
                PageGear,
                PageRespawn,
                PageShield,
                "Turtle Shield",
                "Turtle Spray",
                "Jewel on Pack",
                "Rope on Pack",
                PageCanisters,
                "Cook Pot",
                "Tools XYZ",
            }
        ),
        ("Motorcycle", new[] { "Yard Bike", "Bike Physics", "Rider Pose", "Rider Height", "Bike Camera" }),
        (
            "City life",
            new[]
            {
                "City Photos",
                "Sky Party",
                "City Hub",
                "City Airport",
                "City Places",
                "Fuel Station",
                "City Kids",
                "Kids Football",
                "Party",
                "Rich Girl",
                "Palace",
                "Victory",
                "Return",
                "Arena",
                "Arena Show",
                "Race",
                "City Look",
                "City Sight",
                "City Sounds",
                "City Radio",
                "City Air",
            }
        ),
        (
            "Vehicles and city",
            new[]
            {
                "Highway",
                "Hard Braking",
                "Living Cars",
                "Car Life",
                "Snobs",
                "Ride Gaze",
                "Gold Drone",
                "Rich and Poor",
                "Motor poses",
            }
        ),
        (
            "Scrapyard",
            new[]
            {
                "Car Planet",
                "Scrapyard",
                "Yard Fence",
                "Yard Scrap",
                "Yard Steam",
                "Yard Wake",
                "Yard Play",
                "Crane Rescue",
                "Tow Hook",
                "Tyre Planet",
            }
        ),
        (
            "Camera",
            new[]
            {
                PageCamera,
                "Cinema",
                "Cam Strike",
                "Cam Rescue",
                "Cam Slide",
                "Cam Radio",
                "Cam Jewel",
                "Cam Spell",
                "Cam Flight",
                "Cam Planet",
            }
        ),
        ("Weather and time", new[] { PageDay, PageWeather, PageClimate, "Sky", "FX Weather" }),
        (
            "Sound",
            new[]
            {
                PageAudio,
                "Rooster",
                "Penguin Voice",
                "Cell Sound",
                "SFX Storm",
                "SFX Desert",
                "SFX Court",
            }
        ),
        (
            "World",
            new[]
            {
                PageWorld,
                "World Models",
                PageDistance,
                PageGlow,
                PageJungle,
                "Lava Slide",
                "World XYZ",
            }
        ),
        (
            "Animals and Inuit",
            new[]
            {
                PageWildlife,
                PageAnimals,
                "Bee Sting",
                PageGuard,
                "Penguin",
                "Kangaroo",
                "Kangaroo Rope",
                "Kangaroo Boxing",
                "Snail Reverse",
                "Dragonfly",
                "Panic",
                "Panic Faces",
            }
        ),
        (
            "Story",
            new[]
            {
                PageQuest,
                "Play Time",
                "Story shortcuts",
                "Story hints",
                "FX Story",
                PageElves,
                "Inventor",
                "Workshop Air",
                "Radio Station",
            }
        ),
        (
            "Dragon and castle",
            new[]
            {
                PageAntenna,
                PageDuel,
                "Duel Storm",
                "Air details",
                PageKnights,
                PageCastle,
                "Court XYZ",
                "Royal Audience",
                "Royal Portrait",
            }
        ),
        (
            "Water and gorillas",
            new[] { PageSea, PageShip, PageApes, PagePrison, "Net and Cross" }
        ),
        (
            "Space flight",
            new[]
            {
                "Intro Flight",
                "Biome",
                "Intro Battle",
                "Intro Sound",
                "Quiet shots",
                "Cell Flight",
                "Cell Tumble",
                "Cell Physics",
                "Living Space",
                "Flight details",
                "Wreck and Flight",
                "UFO and Igloo",
            }
        ),
        (
            "Robot and editor",
            new[]
            {
                "Robot Stage",
                "Robot Screen",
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
            }
        ),
        (
            "Menus and texts",
            new[]
            {
                PageMenus,
                PageTexts,
                PageTerminal,
                PageHologram,
                "Menu Hologram",
                "Menu Touch",
                "Menu Dial",
                "Monitors",
                "Butter",
            }
        ),
    };

    /// <summary>Alle Seiten in der Reihenfolge der Überpunkte. So blättern auch LB und RB.</summary>
    static readonly string[] ToolPages = FlattenChapters();

    static string[] FlattenChapters()
    {
        var pages = new List<string>();
        foreach (var chapter in ToolChapters)
            pages.AddRange(chapter.pages);
        return pages.ToArray();
    }

    const float ChapterWidth = 280, // Breite der Liste neben der Seite
        ChapterRow = 38, // Höhe eines Überpunkts
        PageRow = 34; // Höhe einer Seite darunter

    bool chaptersHidden; // Liste ausgeblendet, das Fenster ist dann schmaler
    int chapterOpen = -1; // aufgeklappter Überpunkt, -1 = alle zu
    int chapterPage = -1; // Seite, zu der die Liste zuletzt aufgeklappt wurde
    bool chapterFollow; // die Liste rückt den aufgeklappten Überpunkt ins Bild
    Vector2 chapterScroll;
    int chapterFirst; // erstes Element der Liste, aus dem letzten Bild
    int chapterHere; // Element der geöffneten Seite oder ihres zugeklappten Überpunkts
    int pageFocus; // Auswahl auf der Seite, bevor Y in die Liste sprang
    bool chapterJump; // Y hat die Liste eingeblendet und springt im nächsten Bild hinein

    /// <summary>Überpunkt einer Seite und ihre Nummer darin.</summary>
    static (int chapter, int index) ChapterOf(int page)
    {
        for (int i = 0; i < ToolChapters.Length; i++)
        {
            if (page < ToolChapters[i].pages.Length)
                return (i, page);
            page -= ToolChapters[i].pages.Length;
        }
        return (0, 0);
    }

    static int FirstPage(int chapter)
    {
        int first = 0;
        for (int i = 0; i < chapter; i++)
            first += ToolChapters[i].pages.Length;
        return first;
    }

    void OpenToolPage(int page)
    {
        toolPage = page;
        toolsScroll = Vector2.zero;
        leaveField = true;
        pageFocus = 0;
    }

    /// <summary>Liste der Überpunkte. Aufgeklappt ist höchstens einer, damit die Wege mit dem Steuerkreuz kurz bleiben.</summary>
    void DrawChapters()
    {
        int here = ChapterOf(toolPage).chapter;
        if (chapterPage != toolPage)
        {
            chapterPage = toolPage;
            chapterOpen = here;
            chapterFollow = true;
        }
        int count = chapterOpen < 0 ? 0 : ToolChapters[chapterOpen].pages.Length;
        const float viewHeight = 644;
        float openHeight = count * PageRow + (count > 0 ? 6 : 0),
            height = ToolChapters.Length * ChapterRow + openHeight;
        if (chapterFollow)
        {
            // Der ganze Überpunkt soll zu sehen sein, bei Platzmangel zuerst die geöffnete Seite
            chapterFollow = false;
            float top = Mathf.Max(0, chapterOpen) * ChapterRow,
                bottom = top + ChapterRow + openHeight;
            float scroll = Mathf.Clamp(chapterScroll.y / uiScale, bottom - viewHeight, top);
            chapterScroll.y = scroll * uiScale;
            if (chapterOpen == here)
            {
                float row = top + ChapterRow + ChapterOf(toolPage).index * PageRow;
                chapterScroll.y = Mathf.Clamp(scroll, row + PageRow - viewHeight, row) * uiScale;
            }
        }
        chapterFirst = menuBuild.Count;
        chapterScroll = BeginMenuScroll(
            At(16, 58, 264, viewHeight),
            chapterScroll,
            new Rect(0, 0, 240 * uiScale, height * uiScale)
        );
        // Erst alle Überpunkte, dann die Seiten: So behält der gewählte Überpunkt beim Auf- und Zuklappen seine Nummer
        int pressed = -1;
        for (int i = 0; i < ToolChapters.Length; i++)
        {
            float row = i * ChapterRow + (chapterOpen >= 0 && i > chapterOpen ? openHeight : 0);
            if (i == here)
                chapterHere = menuBuild.Count;
            if (ChapterButton(At(4, row + 2, 234, ChapterRow - 5), ToolChapters[i].name, i, here))
                pressed = i;
        }
        int chosen = -1;
        for (int i = 0; i < count; i++)
        {
            int page = FirstPage(chapterOpen) + i;
            float row = (chapterOpen + 1) * ChapterRow + i * PageRow;
            if (page == toolPage)
                chapterHere = menuBuild.Count;
            if (
                MenuButton(
                    At(24, row + 1, 214, PageRow - 4),
                    ToolPages[page],
                    page == toolPage && !Searching,
                    17
                )
            )
                chosen = page;
        }
        EndMenuScroll();
        if (pressed >= 0)
        {
            chapterOpen = pressed == chapterOpen ? -1 : pressed;
            chapterFollow = chapterOpen >= 0;
        }
        if (chosen < 0)
            return;
        ClearSearch();
        if (chosen == toolPage)
            menuFocus = 0; // die Seite steht schon da, die Auswahl springt nur hinüber
        else
            OpenToolPage(chosen);
    }

    /// <summary>Überpunkt mit Zeichen für auf und zu.</summary>
    bool ChapterButton(Rect area, string text, int chapter, int here)
    {
        bool open = chapter == chapterOpen,
            hit = MenuButton(area, "");
        Color color = chapter == here ? theme.edge : Cream;
        float pad = 12 * uiScale;
        Write(
            new Rect(area.x + pad, area.y, area.width - pad * 2, area.height),
            text,
            19,
            color,
            bold: open || chapter == here
        );
        Write(
            new Rect(area.x + pad, area.y, area.width - pad * 2, area.height),
            open ? "–" : "+",
            22,
            color,
            TextAnchor.MiddleRight
        );
        return hit;
    }

    /// <summary>Y springt zwischen der Seite und der Liste hin und her und blendet die Liste bei Bedarf ein.</summary>
    void JumpToChapters()
    {
        if (!menuNumber && !chapterJump || Event.current.type != EventType.Repaint)
            return;
        // Eine ausgeblendete Liste meldet ihre Elemente erst im nächsten Bild an, der Sprung folgt dann
        chapterJump = chaptersHidden;
        chaptersHidden = false;
        if (chapterJump)
            return;
        if (menuFocus >= chapterFirst)
            menuFocus = pageFocus;
        else
        {
            pageFocus = menuFocus;
            menuFocus = chapterHere;
        }
        Sound("uiMove", .4f);
    }

    /// <summary>Kopfzeile der Seite: Überpunkt und Seite, Blättern und Ein- oder Ausblenden der Liste.</summary>
    void DrawPageHead()
    {
        var (chapter, index) = ChapterOf(toolPage);
        var (name, pages) = ToolChapters[chapter];
        Write(At(24, 100, 610, 36), name + " · " + pages[index], 22, theme.accent, bold: true);
        Write(
            At(600, 100, 80, 36),
            $"{index + 1} / {pages.Length}",
            17,
            theme.quiet,
            TextAnchor.MiddleRight
        );
        int shift = 0;
        if (PlateButton(At(692, 101, 44, 34), "<", false, 22))
            shift = -1;
        if (PlateButton(At(742, 101, 44, 34), ">", false, 22))
            shift = 1;
        if (MenuButton(At(796, 101, 140, 34), chaptersHidden ? "Show list" : "Hide list", false, 17))
            chaptersHidden = !chaptersHidden;
        if (Event.current.type == EventType.Repaint && menuTab != 0)
        {
            shift = menuTab;
            menuTab = 0;
        }
        if (shift == 0)
            return;
        Sound("uiMove", .5f);
        OpenToolPage((toolPage + shift + ToolPages.Length) % ToolPages.Length);
    }
}
