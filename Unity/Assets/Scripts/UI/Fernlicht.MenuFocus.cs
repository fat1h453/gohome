using System.Collections.Generic;
using UnityEngine;

// Menüelemente, die mit Maus, Touch und Controller funktionieren.
// Steuerkreuz oder linker Stick wählen aus, A bestätigt, links und rechts ändern Regler,
// X setzt einen Regler zurück, die Schultertasten wechseln die Seite.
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
    Rect scrollFocus; // ausgewähltes Element innerhalb des scrollbaren Bereichs

    /// <summary>Wertet Richtung und Tasten für Menüs aus, mit Wiederholung bei gehaltener Richtung.</summary>
    void ReadMenuPad(Vector2 direction, float dt)
    {
        menuSubmit = menuReset = false;
        menuAdjust = menuTab = 0;
        if (state == StatePlaying && !debugOpen)
        {
            padDirection = Vector2.zero;
            return;
        }
        menuSubmit = Down(PadA);
        menuReset = Down(PadX);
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
            Vector2 way = menuItems[i].center - from;
            float along = way.x * step.x - way.y * step.y;
            float across = Abs(way.x * step.y) + Abs(way.y * step.x);
            if (i == menuFocus || along < 4)
                continue;
            float cost = along + across * 2;
            if (cost < best)
            {
                best = cost;
                found = i;
            }
        }
        menuFocus = found;
    }

    /// <summary>Beginnt ein Menü. page unterscheidet Menüs und Seiten voneinander.</summary>
    void BeginMenu(int page)
    {
        if (page != menuPage)
        {
            menuPage = page;
            menuFocus = 0;
            menuItems.Clear();
        }
        if (Event.current.type != EventType.Repaint)
            return;
        menuBuild.Clear();
        focusIsSlider = false;
        scrollFocus = new Rect();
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
        menuSubmit = menuReset = false;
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
            scrollFocus = area;
        return true;
    }

    /// <summary>Rahmen um das ausgewählte Element.</summary>
    static void DrawFocus(Rect area)
    {
        Color old = GUI.color;
        GUI.color = new Color(1f, .78f, .3f, .95f);
        float left = area.x - 4,
            top = area.y - 4,
            width = area.width + 8,
            height = area.height + 8;
        GUI.DrawTexture(new Rect(left, top, width, 2.5f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(left, top + height - 2.5f, width, 2.5f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(left, top, 2.5f, height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(left + width - 2.5f, top, 2.5f, height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    bool MenuButton(Rect area, string text) => MenuButton(area, text, GUI.skin.button);

    /// <summary>Schaltfläche.</summary>
    bool MenuButton(Rect area, string text, GUIStyle style)
    {
        bool focus = Focused(area);
        bool hit = GUI.Button(area, text, style);
        if (!focus)
            return hit;
        DrawFocus(area);
        if (!menuSubmit)
            return hit;
        menuSubmit = false;
        return true;
    }

    /// <summary>Schieberegler. Mit factory setzt die X-Taste auf die Vorgabe zurück.</summary>
    float MenuSlider(Rect area, float value, float low, float high, float? factory = null)
    {
        bool focus = Focused(area, true);
        value = GUI.HorizontalSlider(area, value, low, high);
        if (!focus)
            return value;
        DrawFocus(area);
        if (menuReset && factory.HasValue)
            return factory.Value;
        return menuAdjust == 0
            ? value
            : Mathf.Clamp(value + menuAdjust * (high - low) * .025f, low, high);
    }

    /// <summary>Schalter für Ja und Nein.</summary>
    bool MenuToggle(Rect area, bool value, string text)
    {
        bool focus = Focused(area);
        value = GUI.Toggle(area, value, text);
        if (!focus)
            return value;
        DrawFocus(area);
        if (!menuSubmit)
            return value;
        menuSubmit = false;
        return !value;
    }

    /// <summary>Reiter zum Wechseln der Seite, mit dem Controller über die Schultertasten.</summary>
    int MenuTabs(Rect area, int selected, string[] names, int columns)
    {
        selected = GUI.SelectionGrid(area, selected, names, columns);
        if (Event.current.type != EventType.Repaint || menuTab == 0)
            return selected;
        selected = (selected + menuTab + names.Length) % names.Length;
        menuTab = 0;
        return selected;
    }

    /// <summary>Scrollbarer Bereich, der dem ausgewählten Element folgt.</summary>
    Vector2 BeginMenuScroll(Rect view, Vector2 scroll, Rect content)
    {
        if (usingPad && scrollFocus.height > 0)
            scroll.y = Mathf.Clamp(
                scroll.y,
                scrollFocus.yMax + 24 - view.height,
                Mathf.Max(0, scrollFocus.yMin - 24)
            );
        insideScroll = true;
        return GUI.BeginScrollView(view, scroll, content);
    }

    void EndMenuScroll()
    {
        GUI.EndScrollView();
        insideScroll = false;
    }
}
