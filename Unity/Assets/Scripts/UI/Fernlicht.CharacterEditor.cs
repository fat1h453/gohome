using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    float turnAngle = -.22f; // Drehung der Figur im Editor
    float editorEdge; // rechter Rand des Fensters als Anteil der Bildbreite
    bool turning; // Figur wird gerade mit Maus oder Finger gedreht
    float portraitDash; // Einstellung der Kamera, 0 = Ganzkörper, 1 = Nahaufnahme durch das Teleskop

    // Höhe der Knopfzeilen im Verhältnis zueinander, von oben nach unten. Hebel, Quit und Würfel sitzen am Roboter
    static readonly float[] LookRows = { 66, 60, 64, 60, 60 };
    static readonly string[] LookTitles =
    {
        "look.model",
        "look.skin",
        "look.hair",
        "look.beard",
        "look.pack",
    };

    const float LookLeft = 24, // Rand des Fensters
        LookWide = 442,
        LookHigh = 700,
        LookGap = 6;

    /// <summary>
    /// Zeichnet den Figureneditor beim Spielstart: nur Bilder und Symbole, kein Text auf den Knöpfen. Die Überschriften
    /// stehen auf der Debug-Seite Texts. Sind sie leer, verteilt sich ihr Platz auf die Knöpfe.
    /// </summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, LookHigh, characterScale, new Vector2(cfg.lookX, cfg.lookY));
        editorEdge = window.xMax / Mathf.Max(1, ScreenW);
        // Der Rahmen ist der Terminalkopf des Roboters (Rendering/Fernlicht.BotPanel.cs), Knöpfe erst, wenn er steht
        if (LeverBusy)
            menuSubmit = false; // während der Szene am Hebel wird nichts gewählt
        RightClickBack();
        if (!PanelReady || ScopeCovering)
        {
            RobotButtons();
            DragFigure(window);
            DrawScopeIris();
            return;
        }
        string title = Txt("look.title");
        if (!Blank(title))
            Write(At(LookLeft, 18, LookWide, 34), title, 26, Brass, TextAnchor.MiddleCenter, true);
        bool hints = cfg.lookHints > .5f;
        float top = Blank(title) ? 22 : 66,
            bottom = LookHigh - (hints ? 48 : 24),
            heads = 0,
            rows = 0;
        if (PickerOpen)
        {
            DrawColorPicker(window, top);
            DragFigure(window);
            DrawScopeIris();
            return;
        }
        for (int i = 0; i < LookRows.Length; i++)
        {
            rows += LookRows[i];
            heads += (HasLookTitle(i) ? 21 : 0) + (i > 0 ? cfg.lookRowGap : 0);
        }
        float grow = Mathf.Clamp((bottom - top - heads) / rows, .5f, 1.6f);
        GUI.enabled = !LeverBusy;
        for (int i = 0; i < LookRows.Length; i++)
        {
            if (HasLookTitle(i))
            {
                Write(At(LookLeft, top, i == PackRow ? 216 : LookWide, 20), Txt(LookTitles[i]), 16, Brass, bold: true);
                if (i == PackRow)
                    Write(At(LookLeft + 226, top, 216, 20), Txt("look.shoes"), 16, Brass, bold: true);
                top += 21;
            }
            float high = LookRows[i] * grow;
            DrawLookRow(i, top, high);
            top += high + cfg.lookRowGap;
        }
        GUI.enabled = true;
        RobotButtons();
        if (hints)
            DrawHints(At(28, LookHigh - 40, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
        DragFigure(window);
        DrawScopeIris();
    }

    /// <summary>
    /// Rechte Maustaste: schließt den Farbkreis, sonst nimmt sie das Teleskop ab. Läuft vor allen Knöpfen, die sonst
    /// auch auf die rechte Taste hörten.
    /// </summary>
    void RightClickBack()
    {
        Event now = Event.current;
        if (now.type != EventType.MouseDown || now.button != 1 || debugOpen || LeverBusy)
            return;
        if (PickerOpen)
            ClosePicker();
        else if (portrait)
            ToggleScope();
        now.Use();
    }

    /// <summary>Schaltflächen am Roboter: Hebel, Teleskop, Quit und Würfel.</summary>
    void RobotButtons()
    {
        LeverButton();
        ScopeButton();
        QuitButton();
        DieButton();
        if (gearArea.width <= 0 || LeverBusy || launchTime >= 0)
            return;
        bool focused = Focused(gearArea);
        bool clicked = GUI.Button(gearArea, GUIContent.none, GUIStyle.none);
        if (Event.current.type == EventType.Repaint)
            gearHot = focused || Hovered(gearArea);
        if (focused)
            DrawFocus(gearArea);
        if (clicked || focused && menuSubmit)
        {
            menuSubmit = turning = gearHot = false;
            Sound("uiBack", cfg.gearClick);
            Toggle();
        }
    }

    const int PackRow = 4;

    bool HasLookTitle(int row) => LookTitles[row] != null && (!Blank(Txt(LookTitles[row])) || row == PackRow && !Blank(Txt("look.shoes")));

    void DrawLookRow(int row, float top, float high)
    {
        float circle = Min(high, 66), // Farbkreis am rechten Rand
            span = LookWide - circle - LookGap;
        switch (row)
        {
            case 0:
                for (int i = 0; i < 2; i++)
                    if (LookButton(LookCell(i, 2, top, high), i, ChosenGender == i))
                        ChangeGender(i);
                break;
            case 1:
                // Es gibt nur ein Gesicht, es ist immer gewählt
                LookButton(LookCell(0, 5, top, high, 0, span), PictureSkin, true, SkinColor);
                ColorCircle(At(LookLeft + LookWide - circle, top, circle, high), PaintBody);
                break;
            case 2:
                HairRow(top, high, span);
                ColorCircle(At(LookLeft + LookWide - circle, top, circle, high), PaintHair);
                break;
            case 3:
                BeardStyleRow(top, high, span);
                ColorCircle(At(LookLeft + LookWide - circle, top, circle, high), PaintBeard);
                break;
            default:
                LookButton(At(LookLeft, top, 216 - circle - LookGap, high), PicturePack, true, PackColor);
                ColorCircle(At(LookLeft + 216 - circle, top, circle, high), PaintPack);
                LookButton(At(LookLeft + 226, top, 216 - circle - LookGap, high), PictureShoes, true, ShoeColor);
                ColorCircle(At(LookLeft + LookWide - circle, top, circle, high), PaintShoes);
                break;
        }
    }

    /// <summary>Platz i von count gleich breiten Knöpfen einer Zeile.</summary>
    Rect LookCell(int i, int count, float top, float high, float from = 0, float span = LookWide)
    {
        float wide = (span + LookGap) / count;
        return At(LookLeft + from + i * wide, top, wide - LookGap, high);
    }

    /// <summary>
    /// Klicken und Ziehen neben dem Fenster dreht die Figur, auf dem Handy genauso mit dem Finger. Das Mausrad zoomt und
    /// setzt dabei das Teleskop an oder nimmt es wieder ab, in der Nahaufnahme schwenkt senkrechtes Ziehen.
    /// </summary>
    void DragFigure(Rect window)
    {
        Event now = Event.current;
        if (now.type == EventType.ScrollWheel && now.delta.y != 0 && !debugOpen)
        {
            ZoomScope(now.delta.y > 0 ? -1 : 1);
            now.Use();
        }
        else if (
            now.type == EventType.MouseDown
            && now.button == 0
            && !window.Contains(now.mousePosition)
            && !LeverBusy
        )
            turning = true;
        else if (now.rawType == EventType.MouseUp)
            turning = false;
        else if (now.type == EventType.MouseDrag && turning)
        {
            // Die Vorderseite folgt der Maus. Einmal über das ganze Bild sind gut eineinviertel Umdrehungen
            TurnFigure(-now.delta.x / Mathf.Max(1, ScreenW) * 8);
            // Das Bild folgt der Maus
            PanScope(now.delta.y / Mathf.Max(1, ScreenH) * cfg.spyPan);
            now.Use();
        }
    }

    /// <summary>Pfeiltasten und rechter Stick drehen die Figur, solange sie gehalten werden.</summary>
    void TurnFigureByKeys(float stick, float dt)
    {
        if (!LeverBusy)
            TurnFigure((Held(KeyCode.LeftArrow) - Held(KeyCode.RightArrow) - stick) * 2.6f * Tempo(cfg.tempoTurn) * dt);
    }

    void TurnFigure(float angle) =>
        turnAngle = Mathf.Repeat(turnAngle + angle * cfg.lookDrag, 2 * Mathf.PI);

    float cancelUntil; // bis dahin bestätigt ein zweiter Druck den Abbruch
    /// <summary>Jede Frisur als Abbild ohne Kopf, die Glatze als durchgestrichener Kreis.</summary>
    void HairRow(float top, float high, float span)
    {
        for (int i = 0; i < HairStyles; i++)
        {
            if (!LookButton(LookCell(i, HairStyles, top, high, 0, span), i == HairBald ? IconNone : PictureHair + i, characterHairStyle == i))
                continue;
            int before = characterHairStyle;
            characterHairStyle = i;
            LookChosen();
            if (before != i)
                StartBarber(BarberHair, before, Bearded, BeardTone);
        }
    }

    void LookChosen()
    {
        RememberLook();
        SetCharacterAppearance();
    }

    /// <summary>Barttypen, ganz links der durchgestrichene Kreis: kein Bart.</summary>
    void BeardStyleRow(float top, float high, float span)
    {
        for (int i = 0; i <= BeardStyles; i++)
        {
            int style = i - 1;
            bool chosen = i == 0 ? !Bearded : Bearded && characterBeardStyle == style;
            if (LookButton(LookCell(i, BeardStyles + 1, top, high, 0, span), i == 0 ? IconNone : PictureBeard + style, chosen))
                ChooseBeardStyle(style);
        }
    }

    /// <summary>Wahl des Barttyps, -1 = kein Bart.</summary>
    void ChooseBeardStyle(int style) => ChangeBeard(style >= 0, style >= 0 ? style : characterBeardStyle, characterBeardTone);

    /// <summary>Bartfarbe aus der Palette, tone -1 = kein Bart. Wer noch keinen Bart hat, bekommt den zuletzt gewählten Typ.</summary>
    void ChooseBeard(int tone)
    {
        Color before = BeardColor;
        if (tone >= 0)
            beardRgb = -1;
        ChangeBeard(tone >= 0, characterBeardStyle, tone >= 0 ? tone : characterBeardTone);
        barberOldColor = before;
    }

    /// <summary>Ob Bart an, ab, anderer Typ oder andere Farbe: immer arbeitet der Friseur.</summary>
    void ChangeBeard(bool wanted, int style, int tone)
    {
        // Der gerade sichtbare Stand, damit schnelles Umwählen nicht springt
        bool had = ShownBeard;
        Color oldColor = ShownBeardColor;
        int oldTone = ShownBeardTone,
            oldStyle = ShownBeardStyle;
        characterBeard = wanted ? 1 : 0;
        characterBeardStyle = style;
        characterBeardTone = tone;
        SetCharacterAppearance();
        if (!had && !Bearded)
            return;
        barberOldStyle = oldStyle;
        barberOldColor = oldColor;
        StartBarber(BarberBeard, characterHairStyle, had, oldTone);
    }

    /// <summary>
    /// Bricht die Expedition ab und beendet das Spiel, nach Rückfrage. Die Fläche liegt über dem kleinen Knopf auf der
    /// Brust links vom Hebel, siehe Rendering/Fernlicht.CancelModel.cs.
    /// </summary>
    void QuitButton()
    {
        Rect area = quitArea;
        if (area.width <= 0)
            return;
        bool asking = Time.unscaledTime < cancelUntil;
        bool focus = Focused(area);
        bool hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        if (Event.current.type == EventType.Repaint)
            quitHot = focus || Hovered(area);
        if (focus)
            DrawFocus(area);
        // Tür mit Pfeil, nach dem ersten Druck ein Fragezeichen
        float side = area.height * cfg.cancelIcon;
        DrawIcon(new Rect(area.center.x - side * .5f, area.center.y - side * .5f + CancelPress * 2 * uiScale, side, side), asking ? IconAsk : IconExit);
        if (!hit || LeverBusy)
            return;
        Sound("uiOk", .5f);
        cancelPushed = Time.unscaledTime;
        if (asking || cfg.cancelConfirm <= 0)
            QuitGame();
        else
            cancelUntil = Time.unscaledTime + cfg.cancelConfirm;
    }
}
