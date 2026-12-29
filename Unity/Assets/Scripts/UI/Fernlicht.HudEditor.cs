using UnityEngine;

// Bearbeitungsmodus: Anzeigen direkt im Bild mit der Maus oder über Regler verschieben.
public sealed partial class Fernlicht
{
    bool hudEditing; // Bearbeitungsmodus ist offen
    int hudChosen; // ausgewählte Anzeige
    Vector2 dragGrip; // Abstand des Zeigers vom Bezugspunkt der gezogenen Fläche
    int hudDragged = -1; // Anzeige, die gerade gezogen wird

    /// <summary>Zeichnet alle Anzeigen mit Beispielinhalt und Rahmen, dazu die Werkzeugleiste.</summary>
    void DrawHudEditor()
    {
        HudElement[] all = HudElements();
        hudChosen = Mathf.Clamp(hudChosen, 0, all.Length - 1);
        uiAlpha = 1;
        Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(Petrol.r, Petrol.g, Petrol.b, .4f));
        if (numberOpen)
        {
            DrawNumberEntry(1);
            return;
        }
        if (Event.current.type == EventType.Repaint)
            for (int i = 0; i < all.Length; i++)
            {
                Rect area = HudRect(all[i], all[i].standard());
                uiAlpha = all[i].visible ? Mathf.Max(.15f, all[i].alpha) : .15f;
                UseTheme(gameTheme);
                all[i].draw(area);
                UseTheme(menuTheme);
                uiAlpha = 1;
                Color frame = theme.edge;
                frame.a = .6f;
                if (i == hudChosen)
                    frame = theme.accent;
                float line = Mathf.Max(1, (i == hudChosen ? 2.5f : 1.2f) * Unit);
                Fill(new Rect(area.x, area.y, area.width, line), frame);
                Fill(new Rect(area.x, area.yMax - line, area.width, line), frame);
                Fill(new Rect(area.x, area.y, line, area.height), frame);
                Fill(new Rect(area.xMax - line, area.y, line, area.height), frame);
            }

        HudElement chosen = all[hudChosen];
        // Die Leiste weicht nach oben aus, wenn die gewählte Anzeige unten liegt
        bool top = HudRect(chosen, chosen.standard()).center.y > ScreenH * .55f;
        Rect bar = Place(1180, 214, 1, new Vector2(.5f, top ? .02f : .98f));
        DrawWindow(bar, null, .98f);
        if (menuTab != 0 && Event.current.type == EventType.Repaint)
        {
            hudChosen = (hudChosen + menuTab + all.Length) % all.Length;
            menuTab = 0;
            Sound("uiMove", .5f);
        }
        if (PlateButton(At(24, 16, 44, 40), "<"))
            hudChosen = (hudChosen + all.Length - 1) % all.Length;
        Write(At(76, 16, 220, 40), Txt(chosen.label), 22, theme.accent, TextAnchor.MiddleCenter, true);
        if (PlateButton(At(304, 16, 44, 40), ">"))
            hudChosen = (hudChosen + 1) % all.Length;
        DrawHudSettings(chosen, 24, 68, 540);
        if (MenuButton(At(380, 16, 170, 40), Txt("hudEditor.resetOne")))
        {
            chosen.Reset();
            SaveInterface();
        }
        if (MenuButton(At(560, 16, 170, 40), Txt("hudEditor.resetAll")))
            ResetHud();
        if (MenuButton(At(946, 16, 210, 40), Txt("hudEditor.done"), true))
            CloseHudEditor();
        DrawHints(At(24, 178, 1130, 24), Txt("hint.hud.pad"), Txt("hint.hud.keys"));
        DragHud(all, bar);
    }

    /// <summary>Regler einer Anzeige: links Sichtbarkeit und Größe, rechts Lage und Deckkraft.</summary>
    void DrawHudSettings(HudElement element, float left, float top, float width)
    {
        float right = left + width + 36,
            before = element.x + element.y * 7 + element.alpha * 31 + element.Size * 53;
        bool shown = element.visible;
        element.Size = HudSlider(Txt("hud.size"), element.Size, .5f, 2, 1, left, top, width);
        element.alpha = HudSlider(
            Txt("hud.opacity"),
            element.alpha,
            .1f,
            1,
            1,
            left,
            top + 36,
            width
        );
        Write(At(left, top + 72, 120, 32), Txt("hud.visible"), 19, Cream);
        element.visible = MenuToggle(At(left + 124, top + 73, 160, 30), element.visible);
        element.x = HudSlider(Txt("hud.x"), element.x, -1, 1, 0, right, top, width);
        element.y = HudSlider(Txt("hud.y"), element.y, -1, 1, 0, right, top + 36, width);
        if (
            shown != element.visible
            || before != element.x + element.y * 7 + element.alpha * 31 + element.Size * 53
        )
            SaveInterface();
    }

    float HudSlider(
        string title,
        float value,
        float low,
        float high,
        float factory,
        float left,
        float top,
        float width
    )
    {
        Write(At(left, top, 120, 32), title, 19, Cream);
        Rect slider = At(left + 124, top + 4, width - 200, 25);
        value = MenuSlider(slider, value, low, high, factory);
        bool ask = menuNumber && LastFocused;
        if (TakeNumber(title, out int typed))
        {
            float before = value;
            value = Mathf.Clamp(typed * .01f, low, high);
            DialTurn(slider, (value - before) / (high - low));
        }
        int shown = Mathf.RoundToInt(value * 100);
        Rect plate = At(left + width - 70, top + 1, 70, 30);
        if (NumberPlate(plate, shown + " %", theme.quiet, TextAnchor.MiddleRight) || ask)
            AskNumber(title, shown, Mathf.RoundToInt(low * 100), Mathf.RoundToInt(high * 100));
        return value;
    }

    /// <summary>Ziehen mit der Maus und Größe über das Mausrad.</summary>
    void DragHud(HudElement[] all, Rect bar)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && !bar.Contains(e.mousePosition))
        {
            hudDragged = -1;
            // Bei Überlappung gewinnt die ausgewählte Anzeige, sonst die oberste
            for (int i = 0; i < all.Length; i++)
                if (HudRect(all[i], all[i].standard()).Contains(e.mousePosition))
                {
                    if (hudDragged < 0 || hudDragged != hudChosen)
                        hudDragged = i;
                }
            if (hudDragged >= 0)
            {
                hudChosen = hudDragged;
                HudElement held = all[hudDragged];
                dragGrip = e.mousePosition - HudRect(held, held.standard()).center;
            }
            e.Use();
        }
        else if (e.type == EventType.MouseDrag && hudDragged >= 0)
        {
            HudElement moved = all[hudDragged];
            Rect standard = moved.standard();
            Vector2 centre = e.mousePosition - dragGrip;
            moved.x = Mathf.Clamp((centre.x - standard.center.x) / ScreenW, -1, 1);
            moved.y = Mathf.Clamp((centre.y - standard.center.y) / ScreenH, -1, 1);
            e.Use();
        }
        else if (e.type == EventType.MouseUp && hudDragged >= 0)
        {
            hudDragged = -1;
            SaveInterface();
            e.Use();
        }
        else if (e.type == EventType.ScrollWheel)
        {
            all[hudChosen].Size = Mathf.Clamp(all[hudChosen].Size - e.delta.y * .02f, .5f, 2);
            SaveInterface();
            e.Use();
        }
    }

    void CloseHudEditor()
    {
        hudEditing = false;
        hudDragged = -1;
        SaveInterface();
        Sound("uiBack", .5f);
    }

    /// <summary>Setzt alle Anzeigen auf die Vorgabe zurück.</summary>
    void ResetHud()
    {
        foreach (HudElement element in HudElements())
            element.Reset();
        SaveInterface();
    }
}
