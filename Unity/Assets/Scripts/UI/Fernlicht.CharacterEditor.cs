using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor
    float editorEdge; // rechter Rand des Fensters als Anteil der Bildbreite
    bool turning; // Figur wird gerade mit Maus oder Finger gedreht
    float portraitDash; // Fahrt des Roboters zur Nahaufnahme, 0 = Ganzkörper, 1 = Porträt

    // Höhe der Knopfzeilen im Verhältnis zueinander, von oben nach unten. Die letzte Zeile trägt Hebel und Ansichten
    static readonly float[] LookRows = { 62, 50, 58, 46, 54, 46, 50, 112 };
    static readonly string[] LookTitles =
    {
        "look.model",
        "look.skin",
        "look.hair",
        "look.hairColor",
        "look.beard",
        "look.beardColor",
        "look.pack",
        null,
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
        Rect window = Place(490, LookHigh, characterScale, new Vector2(.03f, .5f));
        editorEdge = window.xMax / Mathf.Max(1, ScreenW);
        string title = Txt("look.title");
        DrawWindow(window, Blank(title) ? null : title);
        bool hints = cfg.lookHints > .5f;
        float top = Blank(title) ? 22 : 66,
            bottom = LookHigh - (hints ? 48 : 24),
            heads = 0,
            rows = 0;
        for (int i = 0; i < LookRows.Length; i++)
        {
            rows += LookRows[i];
            heads += (HasLookTitle(i) ? 21 : 0) + (i > 0 ? cfg.lookRowGap : 0);
        }
        float grow = Mathf.Clamp((bottom - top - heads) / rows, .5f, 1.6f);
        for (int i = 0; i < LookRows.Length; i++)
        {
            if (HasLookTitle(i))
            {
                Write(At(LookLeft, top, i == 6 ? 288 : LookWide, 20), Txt(LookTitles[i]), 16, Brass, bold: true);
                if (i == 6)
                    Write(At(LookLeft + 298, top, 144, 20), Txt("look.shoes"), 16, Brass, bold: true);
                top += 21;
            }
            float high = LookRows[i] * grow;
            DrawLookRow(i, top, high);
            top += high + cfg.lookRowGap;
        }
        if (hints)
            DrawHints(At(28, LookHigh - 40, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
        DragFigure(window);
    }

    bool HasLookTitle(int row) => LookTitles[row] != null && (!Blank(Txt(LookTitles[row])) || row == 6 && !Blank(Txt("look.shoes")));

    void DrawLookRow(int row, float top, float high)
    {
        switch (row)
        {
            case 0:
                for (int i = 0; i < 2; i++)
                    if (LookButton(LookCell(i, 2, top, high), i, characterGender == i))
                    {
                        characterGender = i;
                        LookChosen();
                        SmashButton();
                    }
                break;
            case 1:
                ColorRow(top, high, ref characterSkinTone, SkinToneColors, PaintBody, PictureSkin);
                break;
            case 2:
                HairRow(top, high);
                break;
            case 3:
                ColorRow(top, high, ref characterHairTone, HairToneColors, PaintHair, PictureHairTone);
                break;
            case 4:
                BeardStyleRow(top, high);
                break;
            case 5:
                BeardRow(top, high);
                break;
            case 6:
                ColorRow(top, high, ref characterPack, PackColors, PaintPack, PicturePack, 0, 294);
                ColorRow(top, high, ref characterShoes, ShoeColors, PaintShoes, PictureShoes, 298, 144);
                break;
            default:
                StartRow(top, high);
                break;
        }
    }

    /// <summary>Platz i von count gleich breiten Knöpfen einer Zeile.</summary>
    Rect LookCell(int i, int count, float top, float high, float from = 0, float span = LookWide)
    {
        float wide = (span + LookGap) / count;
        return At(LookLeft + from + i * wide, top, wide - LookGap, high);
    }

    /// <summary>Unten links der Starthebel, rechts Nahaufnahme, Winteransicht, Zufall und Abbruch.</summary>
    void StartRow(float top, float high)
    {
        float lever = Mathf.Clamp(high * LeverShape, 150, 230),
            side = LookWide - lever - 10,
            half = (high - LookGap) * .5f,
            from = lever + 10;
        LeverButton(At(LookLeft, top + (high - lever / LeverShape) * .5f, lever, lever / LeverShape));
        if (LookButton(LookCell(0, 2, top, half, from, side), portrait ? IconBody : IconPortrait, false))
            portrait = !portrait;
        if (LookButton(LookCell(1, 2, top, half, from, side), IconSnow, previewWinter))
        {
            previewWinter = !previewWinter;
            SmashButton();
        }
        if (LookButton(LookCell(0, 2, top + half + LookGap, half, from, side), IconDice, false))
            RandomLookPressed();
        CancelButton(LookCell(1, 2, top + half + LookGap, half, from, side));
    }

    /// <summary>Klicken und Ziehen neben dem Fenster dreht die Figur, auf dem Handy genauso mit dem Finger.</summary>
    void DragFigure(Rect window)
    {
        Event now = Event.current;
        if (
            now.type == EventType.MouseDown
            && now.button == 0
            && !window.Contains(now.mousePosition)
        )
            turning = true;
        else if (now.rawType == EventType.MouseUp)
            turning = false;
        else if (now.type == EventType.MouseDrag && turning)
        {
            // Die Vorderseite folgt der Maus. Einmal über das ganze Bild sind gut eineinviertel Umdrehungen
            TurnFigure(-now.delta.x / Mathf.Max(1, ScreenW) * 8);
            now.Use();
        }
    }

    /// <summary>Pfeiltasten und rechter Stick drehen die Figur, solange sie gehalten werden.</summary>
    void TurnFigureByKeys(float stick, float dt) =>
        TurnFigure((Held(KeyCode.LeftArrow) - Held(KeyCode.RightArrow) - stick) * 2.6f * dt);

    void TurnFigure(float angle) =>
        turnAngle = Mathf.Repeat(turnAngle + angle * cfg.lookDrag, 2 * Mathf.PI);

    float cancelUntil; // bis dahin bestätigt ein zweiter Druck den Abbruch
    /// <summary>Jede Frisur als Abbild ohne Kopf, die Glatze als durchgestrichener Kreis.</summary>
    void HairRow(float top, float high)
    {
        for (int i = 0; i < HairStyles; i++)
        {
            if (!LookButton(LookCell(i, HairStyles, top, high), i == HairBald ? IconNone : PictureHair + i, characterHairStyle == i))
                continue;
            int before = characterHairStyle;
            characterHairStyle = i;
            LookChosen();
            if (before != i)
                StartBarber(BarberHair, before, Bearded, BeardTone);
        }
    }

    /// <summary>Zeile mit Farben, jede am Modell gezeigt. paint: Teil der Figur, den die Farbdose bei der Wahl besprüht.</summary>
    void ColorRow(float top, float high, ref int value, Color[] tones, int paint, int picture, float from = 0, float span = LookWide)
    {
        for (int i = 0; i < tones.Length; i++)
            if (LookButton(LookCell(i, tones.Length, top, high, from, span), picture + i, value == i, tones[i]))
            {
                value = i;
                LookChosen();
                PaintBot(paint, tones[i]);
            }
    }

    void LookChosen()
    {
        RememberLook();
        SetCharacterAppearance();
    }

    /// <summary>Barttypen, ganz links der durchgestrichene Kreis: kein Bart.</summary>
    void BeardStyleRow(float top, float high)
    {
        for (int i = 0; i <= BeardStyles; i++)
        {
            int style = i - 1;
            bool chosen = i == 0 ? !Bearded : Bearded && characterBeardStyle == style;
            if (LookButton(LookCell(i, BeardStyles + 1, top, high), i == 0 ? IconNone : PictureBeard + style, chosen))
                ChooseBeardStyle(style);
        }
    }

    /// <summary>Der gewählte Bart in jeder Farbe.</summary>
    void BeardRow(float top, float high)
    {
        for (int i = 0; i < HairToneColors.Length; i++)
            if (LookButton(LookCell(i, HairToneColors.Length, top, high), PictureBeardTone + i, Bearded && BeardTone == i, HairToneColors[i]))
                ChooseBeard(i);
    }

    /// <summary>Wahl des Barttyps, -1 = kein Bart.</summary>
    void ChooseBeardStyle(int style) => ChangeBeard(style >= 0, style >= 0 ? style : characterBeardStyle, characterBeardTone);

    /// <summary>Wahl der Bartfarbe, tone -1 = kein Bart. Wer noch keinen Bart hat, bekommt den zuletzt gewählten Typ.</summary>
    void ChooseBeard(int tone) => ChangeBeard(tone >= 0, characterBeardStyle, tone >= 0 ? tone : characterBeardTone);

    /// <summary>Ob Bart an, ab, anderer Typ oder andere Farbe: immer arbeitet der Friseur.</summary>
    void ChangeBeard(bool wanted, int style, int tone)
    {
        // Der gerade sichtbare Stand, damit schnelles Umwählen nicht springt
        bool had = ShownBeard;
        int oldTone = ShownBeardTone,
            oldStyle = ShownBeardStyle;
        characterBeard = wanted ? 1 : 0;
        characterBeardStyle = style;
        characterBeardTone = tone;
        SetCharacterAppearance();
        if (!had && !Bearded)
            return;
        barberOldStyle = oldStyle;
        StartBarber(BarberBeard, characterHairStyle, had, oldTone);
    }

    /// <summary>
    /// Bricht die Expedition ab und beendet das Spiel, nach Rückfrage. Gehäuse und Taste sind eigene Modelle
    /// (Blender/hero_robot.py), gerendert in Rendering/Fernlicht.CancelModel.cs.
    /// </summary>
    void CancelButton(Rect area)
    {
        bool asking = Time.unscaledTime < cancelUntil;
        bool focus = Focused(area);
        bool hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        cancelLook = asking ? CancelAsking : focus || Hovered(area) ? CancelHover : CancelIdle;
        if (hit)
        {
            Sound("uiOk", .5f);
            cancelPushed = Time.unscaledTime;
        }
        DrawCancelModel(area);
        if (focus)
            DrawFocus(area);
        // Tür mit Pfeil, nach dem ersten Druck ein Fragezeichen
        float side = area.height * cfg.cancelIcon;
        DrawIcon(new Rect(area.center.x - side * .5f, area.center.y - side * .5f + CancelPress * 2 * uiScale, side, side), asking ? IconAsk : IconExit);
        if (!hit)
            return;
        if (asking || cfg.cancelConfirm <= 0)
            QuitGame();
        else
            cancelUntil = Time.unscaledTime + cfg.cancelConfirm;
    }
}
