using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, 712, characterScale, new Vector2(.03f, .5f));
        DrawWindow(window, "EXPLORER");
        LookRow(64, "Model", ref characterGender, new[] { "Male", "Female" });
        LookRow(142, "Skin tone", ref characterSkinTone, null, SkinToneColors);
        LookRow(
            220,
            "Hair style",
            ref characterHairStyle,
            new[] { "Crop", "Bob", "Curls", "Bald", "Bun", "Braid" }
        );
        LookRow(346, "Hair color", ref characterHairTone, null, HairToneColors);
        LookRow(424, "Headwear", ref characterHeadwear, new[] { "None", "Cap", "Headset", "Both" });
        if (MenuButton(At(28, 516, 52, 42), "<"))
            turnAngle -= .6f;
        if (MenuButton(At(88, 516, 153, 42), portrait ? "Full body" : "Portrait"))
            portrait = !portrait;
        if (MenuButton(At(249, 516, 153, 42), "Winter view", previewWinter))
            previewWinter = !previewWinter;
        if (MenuButton(At(410, 516, 52, 42), ">"))
            turnAngle += .6f;
        if (MenuButton(At(28, 586, 434, 58), "Start expedition", true, 23))
            BeginFromCharacterEditor();
        DrawHints(At(40, 656, 410, 24), "D-pad  select      A  confirm", "Click to choose");
    }

    /// <summary>Zeile mit Überschrift und Auswahl aus Texten oder Farben.</summary>
    void LookRow(float top, string title, ref int value, string[] names, Color[] tones = null)
    {
        Write(At(28, top, 434, 26), title, 19, Brass, bold: true);
        int count = tones == null ? names.Length : tones.Length;
        int columns = tones == null && count == 6 ? 3 : count;
        float width = 442f / columns;
        for (int i = 0; i < count; i++)
        {
            Rect area = At(28 + i % columns * width, top + 28 + i / columns * 48, width - 8, 42);
            if (MenuButton(area, tones == null ? names[i] : null, value == i))
            {
                value = i;
                SetCharacterAppearance();
            }
            if (tones != null)
                Fill(At(35 + i * width, top + 35, width - 22, 28), tones[i]);
        }
    }
}
