using System;
using System.Collections.Generic;
using UnityEngine;

// Volltextsuche im Debug-Menü. Solange im Suchfeld etwas steht, ersetzt die Trefferliste die Seiten: Regler,
// Schaltflächen, Hinweise und Texte aller Seiten, nach Seite geordnet und direkt bedienbar. Mehrere Wörter müssen alle
// vorkommen, Groß- und Kleinschreibung ist egal.
public sealed partial class Fernlicht
{
    /// <summary>Treffer unter einer Überschrift: eine Seite, bei den Tieren je Art eine.</summary>
    class HitGroup
    {
        public string title;
        public int page;
        public int animal = -1;
        public List<Tool> tools = new List<Tool>();
        public List<TextEntry> texts = new List<TextEntry>();
    }

    const string SearchControl = TextControl + "search";
    string toolSearch = ""; // Inhalt des Suchfelds
    string searchDone; // Suchbegriff, zu dem die Trefferliste gehört
    string[] searchWords = { };
    readonly List<HitGroup> searchHits = new List<HitGroup>();
    HitGroup searchHeading; // Überschrift, die vor dem nächsten Treffer noch zu zeichnen ist
    bool headSearch; // die Schaltflächen der Seiten zeichnen nur Treffer
    int toolSearchPage; // Seite, deren Schaltflächen gerade geprüft werden
    int headHits; // gezeichnete Schaltflächen des laufenden Blocks
    int searchFound; // Anzahl der Treffer im laufenden Bild
    int searchShown; // Anzahl aus dem letzten Bild
    int searchOpen = -1; // Trefferseite, die nach dem Zeichnen geöffnet wird
    int searchAnimal;

    bool Searching => searchWords.Length > 0;

    /// <summary>Alle Suchwörter kommen in mindestens einem der Texte vor.</summary>
    bool Hits(params string[] places)
    {
        foreach (string word in searchWords)
        {
            bool found = false;
            foreach (string place in places)
                found |= place != null && place.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            if (!found)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Sucht neu, wenn sich der Begriff geändert hat. Danach bleibt die Liste stehen, damit ein Text beim Bearbeiten
    /// nicht unter den Händen verschwindet.
    /// </summary>
    void FindTools()
    {
        if (searchDone == toolSearch)
            return;
        searchDone = toolSearch;
        searchWords = toolSearch.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        searchHits.Clear();
        toolsScroll = Vector2.zero;
        if (!Searching)
            return;
        for (int page = 0; page < ToolPages.Length; page++)
        {
            string name = ToolPages[page];
            if (name == PageAnimals)
            {
                for (int i = 0; i < animalTunings.Length; i++)
                    AddHits(
                        new HitGroup { title = name + " · " + animalTunings[i].label, page = page, animal = i }
                    );
                continue;
            }
            AddHits(new HitGroup { title = name, page = page });
        }
    }

    void AddHits(HitGroup group)
    {
        string page = ToolPages[group.page];
        AnimalTuning animal = group.animal < 0 ? null : animalTunings[group.animal];
        foreach (Tool tool in Tools())
            if (tool.page == page && tool.animal == animal && Hits(group.title, tool.label, tool.unit, tool.key, tool.group))
                group.tools.Add(tool);
        if (page == PageTexts)
            foreach (TextEntry entry in Texts())
                if (Hits(page, entry.group, entry.label, entry.key, entry.Text))
                    group.texts.Add(entry);
        // Auch ohne Regler bleibt die Seite in der Liste, ihre Schaltflächen prüft erst das Zeichnen
        searchHits.Add(group);
    }

    /// <summary>Suchfeld. Läuft vor allen anderen Feldern, damit seine Kennung beim Tippen gleich bleibt.</summary>
    void DrawSearchField()
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F && (e.control || e.command))
        {
            GUI.FocusControl(SearchControl);
            e.Use();
        }
        Rect area = SearchArea;
        uiSkin.textField.fontSize = Mathf.RoundToInt(19 * uiScale);
        Write(At(24, 58, 84, 34), "Search", 19, Searching ? theme.edge : Cream);
        GUI.SetNextControlName(SearchControl);
        toolSearch = GUI.TextField(area, toolSearch, 60).Replace("\n", "");
        if (toolSearch == "" && GUI.GetNameOfFocusedControl() != SearchControl)
            Write(
                At(124, 58, 500, 34),
                "Settings, buttons and texts of all pages   (Ctrl+F)",
                17,
                theme.quiet
            );
    }

    Rect SearchArea => At(112, 58, 560, 34);

    /// <summary>Auswahl per Controller und Löschen. Läuft nach der Seite, damit dort das erste Element vorgewählt ist.</summary>
    void DrawSearchFocus()
    {
        Rect area = SearchArea;
        if (Focused(area))
        {
            DrawFocus(area);
            if (menuSubmit)
            {
                menuSubmit = false;
                GUI.FocusControl(SearchControl);
            }
            if (menuReset)
                ClearSearch();
        }
        if (!Searching)
            return;
        Write(
            At(684, 58, 112, 34),
            searchShown == 1 ? "1 hit" : searchShown + " hits",
            18,
            theme.accent,
            TextAnchor.MiddleRight
        );
        if (MenuButton(At(808, 58, 128, 34), "Clear", false, 18))
            ClearSearch();
    }

    /// <summary>Leert das Suchfeld. Liefert false, wenn es schon leer war.</summary>
    bool ClearSearch()
    {
        if (toolSearch == "")
            return false;
        toolSearch = "";
        leaveField = true;
        return true;
    }

    /// <summary>Zeichnet die Trefferliste anstelle einer Seite.</summary>
    void DrawSearchHits()
    {
        const float height = 434;
        toolsScroll = BeginMenuScroll(
            At(24, 104, 912, height),
            toolsScroll,
            new Rect(0, 0, 888 * uiScale, toolsHeight * uiScale)
        );
        settingRow = 4;
        searchFound = 0;
        foreach (HitGroup group in searchHits)
        {
            searchHeading = group;
            headSearch = true;
            toolSearchPage = group.page;
            headHits = 0;
            DrawHeadHits(ToolPages[group.page]);
            headSearch = false;
            foreach (Tool tool in group.tools)
            {
                HitFound();
                if (RowVisible(40, height))
                    DrawTool(tool);
                else
                {
                    // Verdeckte Zeilen melden sich nur an, damit die Auswahl per Steuerkreuz ihre Reihenfolge behält
                    Focused(At(272, settingRow + 5, 250, 25), true);
                    settingRow += 40;
                }
            }
            foreach (TextEntry entry in group.texts)
            {
                HitFound();
                DrawText(entry);
            }
        }
        searchHeading = null;
        if (searchFound == 0)
            ToolNote("Nothing found. All words must occur, for example: wolf damage");
        toolsHeight = settingRow + 6;
        EndMenuScroll();
        if (Event.current.type == EventType.Repaint)
            searchShown = searchFound;
        if (searchOpen < 0)
            return;
        OpenToolPage(searchOpen);
        if (searchAnimal >= 0)
            toolAnimal = searchAnimal;
        searchOpen = -1;
        ClearSearch();
    }

    bool RowVisible(float row, float height)
    {
        float top = settingRow - toolsScroll.y / uiScale;
        return top > -row - 40 && top < height + 40;
    }

    /// <summary>Schaltflächen und Hinweise einer Seite, soweit sie zum Suchbegriff passen.</summary>
    void DrawHeadHits(string page)
    {
        // Vier Seiten teilen sich dieselben Sprünge der Reise, einmal genügt
        if (page == PageAnimals || page == PageTexts || page == PageSea || page == PageShip || page == PageApes)
            return;
        if (page != PageWorld)
            DrawToolHead(page);
        else if (Hits(page, "Seed", "Apply seed", "New random seed"))
        {
            HitFound();
            headSearch = false; // die Zeile gehört als Ganzes zum Treffer
            DrawSeedTools();
        }
    }

    /// <summary>Zählt einen Treffer und setzt vor den ersten einer Seite die Überschrift samt Sprung dorthin.</summary>
    void HitFound()
    {
        searchFound++;
        if (searchHeading == null)
            return;
        HitGroup group = searchHeading;
        searchHeading = null;
        settingRow += 6;
        Fill(At(4, settingRow + 38, 880, 1.4f), new Color(theme.edge.r, theme.edge.g, theme.edge.b, .5f));
        Write(At(12, settingRow, 700, 36), group.title, 21, theme.accent, bold: true);
        if (MenuButton(At(744, settingRow + 2, 140, 32), "Open page", false, 17))
        {
            searchOpen = group.page;
            searchAnimal = group.animal;
        }
        settingRow += 44;
    }

    /// <summary>Setzt alle gefundenen Regler und Texte auf ihre Vorgabe.</summary>
    void ResetHits()
    {
        foreach (HitGroup group in searchHits)
        {
            foreach (Tool tool in group.tools)
                PutTool(tool, FactoryValue(tool));
            foreach (TextEntry entry in group.texts)
                entry.Text = entry.standard;
        }
        SettleTools();
    }
}
