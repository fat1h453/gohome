using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor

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
        Rect window = Place(490, 712, characterScale, new Vector2(.03f, .5f));
        DrawWindow(window, Txt("look.title"));
        LookRow(64, Txt("look.model"), ref characterGender, modelNames);
        LookRow(142, Txt("look.skin"), ref characterSkinTone, null, SkinToneColors);
        LookRow(220, Txt("look.hair"), ref characterHairStyle, hairNames);
        LookRow(346, Txt("look.hairColor"), ref characterHairTone, null, HairToneColors);
        LookRow(424, Txt("look.headwear"), ref characterHeadwear, headwearNames);
        if (MenuButton(At(28, 516, 52, 42), "<"))
            turnAngle -= .6f;
        if (MenuButton(At(88, 516, 153, 42), Txt(portrait ? "look.fullBody" : "look.portrait")))
            portrait = !portrait;
        if (MenuButton(At(249, 516, 153, 42), Txt("look.winter"), previewWinter))
            previewWinter = !previewWinter;
        if (MenuButton(At(410, 516, 52, 42), ">"))
            turnAngle += .6f;
        if (MenuButton(At(28, 586, 434, 58), Txt("look.start"), true, 23))
            BeginFromCharacterEditor();
        DrawHints(At(40, 656, 410, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
    }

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
