using System.Collections.Generic;
using UnityEngine;

// Menüelemente, die mit Maus, Touch und Controller funktionieren.
// Steuerkreuz oder linker Stick wählen aus, A bestätigt, links und rechts ändern Regler,
// X setzt einen Regler zurück, Y tippt seinen Wert ein, die Schultertasten wechseln die Seite.
public sealed partial class Fernlicht
{
    List<Rect> menuItems = new List<Rect>(); // Elemente des letzten Bildes in Bildschirmpunkten
    List<Rect> menuBuild = new List<Rect>(); // Elemente des aktuellen Bildes
    int menuFocus; // ausgewähltes Element
    int menuPage; // Kennung des offenen Menüs; bei einem Wechsel beginnt die Auswahl oben
    bool menuSubmit; // A wurde gedrückt
    bool menuReset; // X wurde gedrückt
    int menuAdjust; // Regler ändern: -1, 0 oder 1
    int menuTab; // Seite wechseln: -1, 0 oder 1
    bool insideScroll; // gerade wird ein scrollbarer Bereich gezeichnet
    Vector2 scrollOutside; // Ursprung der Fläche außerhalb des scrollbaren Bereichs
    readonly List<ScrollArea> scrollAreas = new List<ScrollArea>(); // Bereiche des Bildes in Zeichenreihenfolge
    int scrollCount; // schon begonnene Bereiche des laufenden Ereignisses
    Rect scrollFocus; // ausgewähltes Element innerhalb eines scrollbaren Bereichs
    int scrollFocusArea; // Nummer dieses Bereichs

    class ScrollArea
    {
        public int start; // erstes Element des Bereichs
        public int end; // erstes Element dahinter
        public float top; // obere und untere Kante in Bildschirmpunkten
        public float bottom;
    }

    /// <summary>Wertet Richtung und Tasten für Menüs aus, mit Wiederholung bei gehaltener Richtung.</summary>
    void ReadMenuPad(Vector2 direction, float dt)
    {
        menuSubmit = menuReset = menuNumber = false;
        menuAdjust = menuTab = 0;
        if (state == StatePlaying && !debugOpen)
        {
            padDirection = Vector2.zero;
            return;
        }
        menuSubmit = Down(PadA);
        menuReset = Down(PadX);
        menuNumber = Down(PadY);
        menuTab = (Down(PadRightBumper) ? 1 : 0) - (Down(PadLeftBumper) ? 1 : 0);
        Vector2 step =
            direction.magnitude < .5f ? Vector2.zero
            : Abs(direction.x) > Abs(direction.y) ? new Vector2(Mathf.Sign(direction.x), 0)
            : new Vector2(0, Mathf.Sign(direction.y));
        if (step == Vector2.zero)
        {
            padDirection = step;
            return;
        }
        padRepeat -= dt;
        if (step == padDirection && padRepeat > 0)
            return;
        padRepeat = step == padDirection ? .09f : .38f;
        padDirection = step;
        menuAdjust = (int)step.x;
        if (!focusIsSlider || step.y != 0)
            MoveFocus(step);
    }

    bool focusIsSlider; // links und rechts ändern den Wert statt der Auswahl

    /// <summary>
    /// Mitte eines Elements. Herausgescrollte Zeilen gelten von außen als Teil des Bereichsrands,
    /// sonst lägen sie über den Schaltflächen daneben.
    /// </summary>
    Vector2 VisiblePlace(int index)
    {
        Vector2 place = menuItems[index].center;
        foreach (ScrollArea area in scrollAreas)
            if (
                index >= area.start
                && index < area.end
                && (menuFocus < area.start || menuFocus >= area.end)
            )
                place.y = Mathf.Clamp(place.y, area.top, area.bottom);
        return place;
    }

    /// <summary>Wählt das nächste Element in der gewünschten Richtung.</summary>
    void MoveFocus(Vector2 step)
    {
        if (menuFocus >= menuItems.Count)
            return;
        Vector2 from = menuItems[menuFocus].center;
        float best = float.MaxValue;
        int found = menuFocus;
        for (int i = 0; i < menuItems.Count; i++)
        {
            Vector2 way = VisiblePlace(i) - from;
            float along = way.x * step.x - way.y * step.y;
            float across = Abs(way.x * step.y) + Abs(way.y * step.x);
            if (i == menuFocus || along < 4)
                continue;
            float cost = along + across * 2;
            // Zur Seite geht es zuerst in derselben Zeile weiter, auch wenn die Knöpfe darunter anders stehen
            if (step.y == 0 && across > 8)
                cost += 2000;
            if (cost < best)
            {
                best = cost;
                found = i;
            }
        }
        if (menuFocus != found)
            Sound("uiMove", .4f);
        menuFocus = found;
    }

    /// <summary>Beginnt ein Menü. page unterscheidet Menüs und Seiten voneinander.</summary>
    void BeginMenu(int page)
    {
        if (page != menuPage)
        {
            menuPage = page;
            menuFocus = 0;
            scrollFocus = new Rect(); // gehört noch zur vorigen Seite
            if (resolutionOpen) // beginnt auf der gewählten Zeile, 0 ist das Feld darüber
                menuFocus = screenModes.IndexOf(screenDraft) + 1;
            else if (!numberOpen && numberReturn >= 0)
            {
                menuFocus = numberReturn; // nach der Zahleneingabe wieder auf der Zeile
                numberReturn = -1;
            }
            menuItems.Clear();
        }
        scrollCount = 0;
        if (Event.current.type != EventType.Repaint)
            return;
        menuBuild.Clear();
        focusIsSlider = false;
        scrollFocus = new Rect();
        scrollAreas.Clear();
    }

    /// <summary>Beendet ein Menü und übernimmt seine Elemente für die Auswahl.</summary>
    void EndMenu()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var swap = menuItems;
        menuItems = menuBuild;
        menuBuild = swap;
        menuFocus = Mathf.Clamp(menuFocus, 0, Mathf.Max(0, menuItems.Count - 1));
        menuSubmit = menuReset = menuNumber = false;
        menuAdjust = menuTab = 0;
    }

    /// <summary>Meldet ein Element an. Liefert true, wenn es ausgewählt ist und der Controller benutzt wird.</summary>
    bool Focused(Rect area, bool slider = false)
    {
        if (Event.current.type != EventType.Repaint)
            return false;
        Vector2 a = GUIUtility.GUIToScreenPoint(area.min),
            b = GUIUtility.GUIToScreenPoint(area.max);
        menuBuild.Add(Rect.MinMaxRect(a.x, a.y, b.x, b.y));
        if (menuBuild.Count - 1 != menuFocus || !usingPad)
            return false;
        focusIsSlider = slider;
        if (insideScroll)
        {
            scrollFocus = area;
            scrollFocusArea = scrollCount;
        }
        return true;
    }

    /// <summary>Pulsierender Rahmen um das ausgewählte Element.</summary>
    void DrawFocus(Rect area)
    {
        float gap = 3 * Unit,
            line = Mathf.Max(2, 3 * Unit),
            tick = Min(14 * Unit, area.height * .5f);
        Color color = Color.Lerp(theme.edge, Cream, .5f + .5f * Mathf.Sin(Time.unscaledTime * 5));
        float left = area.x - gap - line,
            top = area.y - gap - line,
            right = area.xMax + gap,
            bottom = area.yMax + gap;
        Fill(new Rect(left, top, right - left + line, line), color);
        Fill(new Rect(left, bottom, right - left + line, line), color);
        Fill(new Rect(left, top, line, bottom - top + line), color);
        Fill(new Rect(right, top, line, bottom - top + line), color);
        Fill(new Rect(left - line, top, line * 2, tick), theme.accent);
        Fill(new Rect(right, bottom - tick + line, line * 2, tick), theme.accent);
    }

    bool Hovered(Rect area) => !usingPad && area.Contains(Event.current.mousePosition);

    /// <summary>Schaltfläche. primary hebt die wichtigste oder die ausgewählte hervor.</summary>
    bool MenuButton(Rect area, string text, bool primary = false, float size = 19)
    {
        bool focus = Focused(area);
        bool hit = PlateButton(area, text, primary, size);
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
            ShowTap(area);
        }
        return hit;
    }

    /// <summary>Schaltfläche, die der Controller überspringt, zum Beispiel "Reset" neben einem Regler.</summary>
    bool PlateButton(Rect area, string text, bool primary = false, float size = 19)
    {
        DrawPlate(area, primary ? platePrimary : (Hovered(area) ? plateHover : plateButton));
        float pad = 8 * uiScale;
        Write(
            new Rect(area.x + pad, area.y, area.width - pad * 2, area.height),
            text,
            size,
            primary ? theme.ink : Cream,
            TextAnchor.MiddleCenter,
            primary
        );
        return GUI.Button(area, GUIContent.none, GUIStyle.none);
    }

    readonly GUIStyle sliderKnob = new GUIStyle(); // unsichtbarer Griff, gezeichnet wird plateKnob

    /// <summary>Schieberegler. Mit factory setzt die X-Taste auf die Vorgabe zurück.</summary>
    float MenuSlider(
        Rect area,
        float value,
        float low,
        float high,
        float? factory = null,
        bool integer = false
    )
    {
        bool focus = Focused(area, true);
        float part = Mathf.InverseLerp(low, high, value),
            knob = area.height * .56f;
        var track = new Rect(
            area.x,
            area.center.y - area.height * .17f,
            area.width,
            area.height * .34f
        );
        DrawPlate(track, plateWell);
        float inset = track.height * .28f;
        Fill(
            new Rect(
                track.x + inset,
                track.y + inset,
                Mathf.Max(0, (track.width - knob) * part + knob * .5f - inset),
                track.height - inset * 2
            ),
            Hovered(area) || focus ? theme.accent : theme.accentLow
        );
        DrawPlate(
            new Rect(area.x + (area.width - knob) * part, area.y, knob, area.height),
            plateKnob
        );
        sliderKnob.fixedWidth = knob;
        float before = value;
        value = GUI.HorizontalSlider(area, value, low, high, GUIStyle.none, sliderKnob);
        if (integer && value != before)
            value = Mathf.Round(value);
        DialTurn(area, (value - before) / (high - low));
        if (!focus)
            return value;
        DrawFocus(area);
        if (menuReset && factory.HasValue)
        {
            DialTurn(area, (factory.Value - value) / (high - low));
            return factory.Value;
        }
        if (menuAdjust == 0)
            return value;
        float step = integer ? Max(1, Mathf.Round((high - low) * .025f)) : (high - low) * .025f;
        before = value;
        value = Mathf.Clamp(value + menuAdjust * step, low, high);
        DialTurn(area, (value - before) / (high - low));
        return value;
    }

    /// <summary>Schalter für Ja und Nein.</summary>
    bool MenuToggle(Rect area, bool value)
    {
        bool focus = Focused(area);
        float width = Min(area.height * 1.9f, area.width * .6f);
        var track = new Rect(area.x, area.y, width, area.height);
        DrawPlate(track, value ? platePrimary : plateWell);
        float inset = area.height * .16f,
            knob = area.height - inset * 2;
        DrawPlate(
            new Rect(
                value ? track.xMax - knob - inset : track.x + inset,
                area.y + inset,
                knob,
                knob
            ),
            value ? plateWell : plateKnob
        );
        float text = track.xMax + 12 * uiScale;
        Write(
            new Rect(text, area.y, area.xMax - text, area.height),
            Txt(value ? "menu.on" : "menu.off"),
            19,
            value ? theme.accent : theme.quiet
        );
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
            ShowTap(track);
        }
        return hit ? !value : value;
    }

    /// <summary>Reiter zum Wechseln der Seite, mit dem Controller über die Schultertasten.</summary>
    int MenuTabs(Rect area, int selected, string[] names, int columns)
    {
        int rows = (names.Length + columns - 1) / columns,
            before = selected;
        float gap = 6 * uiScale,
            width = (area.width + gap) / columns,
            height = (area.height + gap) / rows;
        for (int i = 0; i < names.Length; i++)
        {
            var tab = new Rect(
                area.x + i % columns * width,
                area.y + i / columns * height,
                width - gap,
                height - gap
            );
            if (PlateButton(tab, names[i], i == before, 18))
            {
                selected = i;
                ShowTap(tab);
            }
        }
        if (Event.current.type == EventType.Repaint && menuTab != 0)
        {
            selected = (selected + menuTab + names.Length) % names.Length;
            menuTab = 0;
            ShowTap(
                new Rect(
                    area.x + selected % columns * width,
                    area.y + selected / columns * height,
                    width - gap,
                    height - gap
                )
            );
        }
        if (selected != before)
            Sound("uiMove", .5f);
        return selected;
    }

    /// <summary>Scrollbarer Bereich, der dem ausgewählten Element folgt.</summary>
    Vector2 BeginMenuScroll(Rect view, Vector2 scroll, Rect content)
    {
        scrollCount++;
        if (usingPad && scrollFocus.height > 0 && scrollFocusArea == scrollCount)
            scroll.y = Mathf.Clamp(
                scroll.y,
                scrollFocus.yMax + 24 - view.height,
                Mathf.Max(0, scrollFocus.yMin - 24)
            );
        if (Event.current.type == EventType.Repaint)
            scrollAreas.Add(
                new ScrollArea
                {
                    start = menuBuild.Count,
                    top = GUIUtility.GUIToScreenPoint(view.min).y,
                    bottom = GUIUtility.GUIToScreenPoint(view.max).y,
                }
            );
        insideScroll = true;
        scroll = GUI.BeginScrollView(view, scroll, content);
        // Innerhalb des Bereichs beginnen die Koordinaten wieder bei null
        scrollOutside = uiAt;
        uiAt = Vector2.zero;
        return scroll;
    }

    void EndMenuScroll()
    {
        GUI.EndScrollView();
        uiAt = scrollOutside;
        insideScroll = false;
        if (Event.current.type == EventType.Repaint)
            scrollAreas[scrollAreas.Count - 1].end = menuBuild.Count;
    }
}
