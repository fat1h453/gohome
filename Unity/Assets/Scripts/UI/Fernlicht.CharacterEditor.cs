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

    // Schlüssel der Texte
    static readonly string[] modelNames = { "look.male", "look.female" };
    static readonly string[] hairNames =
    {
        "look.crop",
        "look.bob",
        "look.curls",
        "look.bald",
        "look.bun",
        "look.braid",
    };

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, 678, characterScale, new Vector2(.03f, .5f));
        editorEdge = window.xMax / Mathf.Max(1, ScreenW);
        DrawWindow(window, Txt("look.title"));
        LookRow(62, Txt("look.model"), ref characterGender, modelNames);
        LookRow(136, Txt("look.skin"), ref characterSkinTone, null, SkinToneColors, PaintBody);
        LookRow(210, Txt("look.hair"), ref characterHairStyle, hairNames);
        LookRow(332, Txt("look.hairColor"), ref characterHairTone, null, HairToneColors, PaintHair);
        LookRow(406, Txt("look.pack"), ref characterPack, null, PackColors, PaintPack);
        if (MenuButton(At(28, 492, 139, 42), Txt(portrait ? "look.fullBody" : "look.portrait")))
            portrait = !portrait;
        if (MenuButton(At(323, 492, 139, 42), Txt("look.random")))
            RandomLookPressed();
        if (MenuButton(At(175, 492, 140, 42), Txt("look.winter"), previewWinter))
        {
            previewWinter = !previewWinter;
            SmashButton();
        }
        if (MenuButton(At(28, 550, 300, 58), Txt("look.start"), true, 23))
            LaunchCapsule();
        if (MenuButton(At(334, 550, 128, 58), Txt(Bearded ? "look.beardOn" : "look.beardOff"), Bearded))
        {
            characterBeard = Bearded ? 0 : 1;
            SetCharacterAppearance();
            SmashButton();
        }
        DrawHints(At(28, 622, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
        DragFigure(window);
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

    /// <summary>Zeile mit Überschrift und Auswahl aus Texten (names enthält ihre Schlüssel) oder Farben.</summary>
    /// <summary>paint: Teil der Figur, den die Farbdose bei einer Farbwahl besprüht; -1 = Schlag wie bisher.</summary>
    void LookRow(float top, string title, ref int value, string[] names, Color[] tones = null, int paint = -1)
    {
        Write(At(28, top, 434, 26), title, 19, Brass, bold: true);
        int count = tones == null ? names.Length : tones.Length;
        int columns = tones == null && count == 6 ? 3 : count;
        float width = 442f / columns;
        for (int i = 0; i < count; i++)
        {
            Rect area = At(28 + i % columns * width, top + 28 + i / columns * 48, width - 8, 42);
            if (MenuButton(area, tones == null ? Txt(names[i]) : null, value == i))
            {
                value = i;
                RememberLook();
                SetCharacterAppearance();
                if (paint >= 0)
                    PaintBot(paint, tones[i]);
                else
                    SmashButton();
            }
            if (tones != null)
                Fill(At(35 + i * width, top + 35, width - 22, 28), tones[i]);
        }
    }
}
