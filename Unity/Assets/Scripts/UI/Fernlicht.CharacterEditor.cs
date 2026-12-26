using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor
    bool turning; // Figur wird gerade mit Maus oder Finger gedreht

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
    static readonly string[] headwearNames =
    {
        "look.none",
        "look.cap",
        "look.headset",
        "look.both",
    };

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, 752, characterScale, new Vector2(.03f, .5f));
        DrawWindow(window, Txt("look.title"));
        LookRow(62, Txt("look.model"), ref characterGender, modelNames);
        LookRow(136, Txt("look.skin"), ref characterSkinTone, null, SkinToneColors);
        LookRow(210, Txt("look.hair"), ref characterHairStyle, hairNames);
        LookRow(332, Txt("look.hairColor"), ref characterHairTone, null, HairToneColors);
        LookRow(406, Txt("look.headwear"), ref characterHeadwear, headwearNames);
        LookRow(480, Txt("look.pack"), ref characterPack, null, PackColors);
        if (MenuButton(At(28, 566, 213, 42), Txt(portrait ? "look.fullBody" : "look.portrait")))
            portrait = !portrait;
        if (MenuButton(At(249, 566, 213, 42), Txt("look.winter"), previewWinter))
            previewWinter = !previewWinter;
        if (MenuButton(At(28, 624, 434, 58), Txt("look.start"), true, 23))
            BeginFromCharacterEditor();
        DrawHints(At(28, 696, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
        DragFigure(window);
    }

    /// <summary>Klicken und Ziehen neben dem Fenster dreht die Figur, auf dem Handy genauso mit dem Finger.</summary>
    void DragFigure(Rect window)
    {
        Event now = Event.current;
        if (now.type == EventType.MouseDown && now.button == 0 && !window.Contains(now.mousePosition))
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

    void TurnFigure(float angle) => turnAngle = Mathf.Repeat(turnAngle + angle * cfg.lookDrag, 2 * Mathf.PI);

    /// <summary>Zeile mit Überschrift und Auswahl aus Texten (names enthält ihre Schlüssel) oder Farben.</summary>
    void LookRow(float top, string title, ref int value, string[] names, Color[] tones = null)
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
            }
            if (tones != null)
                Fill(At(35 + i * width, top + 35, width - 22, 28), tones[i]);
        }
    }
}
