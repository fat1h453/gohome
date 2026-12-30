using UnityEngine;

// Dropdown der Auflösungen auf der Seite Graphics. Offen ersetzt es die übrigen Zeilen: A oder Klick wählt, B, Escape
// oder das Feld selbst schließt. Gewählt heißt noch nicht übernommen, das macht weiter "Apply".
public sealed partial class Fernlicht
{
    bool resolutionOpen;
    int resolutionReturn; // Auswahl vor dem Öffnen
    float resolutionSince; // Zeitpunkt des Öffnens (s, ohne Pause)
    Vector2 resolutionScroll;

    void OpenResolutionList()
    {
        if (screenModes.Count == 0)
            return;
        resolutionOpen = true;
        resolutionReturn = menuFocus;
        resolutionSince = Time.unscaledTime;
        // Die gewählte Zeile steht in der Mitte, auch für die Maus
        resolutionScroll = new Vector2(
            0,
            (screenModes.IndexOf(screenDraft) * cfg.dropRow - cfg.dropHeight * .5f) * uiScale
        );
        menuSubmit = false;
    }

    void CloseResolutionList()
    {
        resolutionOpen = false;
        numberReturn = resolutionReturn; // siehe BeginMenu
    }

    /// <summary>Feld mit dem gewählten Wert und Pfeil nach unten. Liefert true beim Auswählen.</summary>
    bool ResolutionField(float row)
    {
        Write(At(28, row, 296, 42), Txt("options.resolution"), 20, Cream);
        Rect field = At(330, row + 3, cfg.dropWidth, 36);
        bool hit = MenuButton(field, ResolutionName(screenDraft));
        // Dreieck aus Streifen, die Schrift hat kein passendes Zeichen
        float wide = 14 * uiScale,
            line = Mathf.Max(1, 2 * uiScale),
            left = field.xMax - wide - 12 * uiScale;
        for (int i = 0; i < 4; i++)
        {
            float inset = (resolutionOpen ? 3 - i : i) * wide / 8;
            Fill(
                new Rect(left + inset, field.center.y - 2 * line + i * line, wide - 2 * inset, line),
                theme.accent
            );
        }
        return hit;
    }

    /// <summary>Das aufgeklappte Fenster.</summary>
    void DrawResolutionList(float scale)
    {
        Rect window = Place(900, 690, scale, new Vector2(.5f, .5f));
        DrawWindow(window, Txt("menu.paused"));
        const float top = 134;
        if (ResolutionField(top))
        {
            CloseResolutionList();
            return;
        }
        float rowHigh = cfg.dropRow,
            open = cfg.dropTime > 0 ? Sat((Time.unscaledTime - resolutionSince) / cfg.dropTime) : 1,
            high = Min(cfg.dropHeight, screenModes.Count * rowHigh) * Curve(open);
        Rect view = At(330, top + 44, cfg.dropWidth + 24, high);
        float inner = cfg.dropWidth * uiScale;
        resolutionScroll = BeginMenuScroll(
            view,
            resolutionScroll,
            new Rect(0, 0, inner, screenModes.Count * rowHigh * uiScale)
        );
        int picked = -1;
        for (int i = 0; i < screenModes.Count; i++)
            if (
                MenuButton(
                    At(0, i * rowHigh, cfg.dropWidth, rowHigh - 2),
                    ResolutionName(screenModes[i]),
                    screenModes[i] == screenDraft,
                    cfg.dropText
                )
            )
                picked = i;
        EndMenuScroll();
        if (picked >= 0)
        {
            screenDraft = screenModes[picked];
            CloseResolutionList();
        }
    }
}
