using UnityEngine;

// Freie Farben der Spielfigur. Je Teil gilt eine RGB-Farbe aus dem Farbkreis. Ohne eigene Wahl (-1) gilt weiter die
// Farbe der alten Palette zum gespeicherten Index, so behalten frühere Stände ihr Aussehen.
public sealed partial class Fernlicht
{
    int skinRgb = -1, // 0xRRGGBB, -1 = Palette
        hairRgb = -1,
        beardRgb = -1,
        packRgb = -1,
        shoeRgb = -1;

    Color paintFrom; // Farbe vor der Wahl, von dort mischt der Roboter zur neuen
    MaterialPropertyBlock shoeBlock;

    static Color FromRgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    static int ToRgb(Color color)
    {
        Color32 c = color;
        return c.r << 16 | c.g << 8 | c.b;
    }

    Color SkinColor => skinRgb < 0 ? SkinToneColors[characterSkinTone] : FromRgb(skinRgb);
    Color HairColor => hairRgb < 0 ? HairToneColors[characterHairTone] : FromRgb(hairRgb);
    Color PackColor => packRgb < 0 ? PackColors[characterPack] : FromRgb(packRgb);
    Color ShoeColor => shoeRgb < 0 ? ShoeColors[characterShoes] : FromRgb(shoeRgb);

    /// <summary>Bartfarbe, ohne eigene Wahl die Haarfarbe.</summary>
    Color BeardColor =>
        beardRgb >= 0 ? FromRgb(beardRgb)
        : characterBeardTone < 0 ? HairColor
        : HairToneColors[Mathf.Clamp(characterBeardTone, 0, HairToneColors.Length - 1)];

    /// <summary>Nur das lila Original braucht keine Färbung.</summary>
    bool ShoesTinted => shoeRgb >= 0 || characterShoes > 0;

    Color PartColor(int part) =>
        part == PaintBody ? SkinColor
        : part == PaintHair ? HairColor
        : part == PaintPack ? PackColor
        : part == PaintBeard ? BeardColor
        : ShoeColor;

    void SetPartColor(int part, Color color)
    {
        int rgb = ToRgb(color);
        if (part == PaintBody)
            skinRgb = rgb;
        else if (part == PaintHair)
            hairRgb = rgb;
        else if (part == PaintPack)
            packRgb = rgb;
        else if (part == PaintBeard)
            beardRgb = rgb;
        else
            shoeRgb = rgb;
    }

    /// <summary>Alle Farben wieder aus der Palette, etwa beim Würfeln.</summary>
    void ClearPartColors() => skinRgb = hairRgb = beardRgb = packRgb = shoeRgb = -1;

    /// <summary>Anteil der schon aufgetragenen neuen Farbe, 0 bis 1.</summary>
    float MixProgress
    {
        get
        {
            float start = Brushing ? StrokeStart : .3f; // die Haut ändert sich erst unter dem Pinsel
            return Smooth01(Sat((paintTime - start) / Max(.1f, PaintLength - .3f - start)));
        }
    }

    /// <summary>Farbe, die das Modell gerade zeigt: während der Roboter arbeitet, wandert sie von alt nach neu.</summary>
    Color ShownColor(int part, Color target) =>
        characterEditorOpen && launchTime < 0 && paintPart == part && paintTime < PaintLength
            ? Color.Lerp(paintFrom, target, MixProgress)
            : target;

    /// <summary>Überträgt Haut-, Haar- und Rucksackfarbe auf die Materialien.</summary>
    void ApplyLookTints()
    {
        if (materials == null || materials.Length <= 13 || materials[12] == null)
            return;
        materials[12].SetColor("_CharacterTint", Color.white);
        materials[12].SetColor("_SkinTint", ShownColor(PaintBody, SkinColor));
        materials[12].SetColor("_HairTint", ShownColor(PaintHair, HairColor));
        ApplyPackColor();
    }

    /// <summary>Färbt die neutrale Schuhfassung.</summary>
    MaterialPropertyBlock ShoeBlock()
    {
        shoeBlock ??= new MaterialPropertyBlock();
        shoeBlock.SetColor("_PackTint", ShownColor(PaintShoes, ShoeColor));
        return shoeBlock;
    }

    void LoadPartColors()
    {
        skinRgb = PlayerPrefs.GetInt("fernlicht.characterSkinRgb", -1);
        hairRgb = PlayerPrefs.GetInt("fernlicht.characterHairRgb", -1);
        beardRgb = PlayerPrefs.GetInt("fernlicht.characterBeardRgb", -1);
        packRgb = PlayerPrefs.GetInt("fernlicht.characterPackRgb", -1);
        shoeRgb = PlayerPrefs.GetInt("fernlicht.characterShoeRgb", -1);
    }

    void StorePartColors()
    {
        PlayerPrefs.SetInt("fernlicht.characterSkinRgb", skinRgb);
        PlayerPrefs.SetInt("fernlicht.characterHairRgb", hairRgb);
        PlayerPrefs.SetInt("fernlicht.characterBeardRgb", beardRgb);
        PlayerPrefs.SetInt("fernlicht.characterPackRgb", packRgb);
        PlayerPrefs.SetInt("fernlicht.characterShoeRgb", shoeRgb);
    }

    static void DeletePartColors()
    {
        foreach (string part in new[] { "Skin", "Hair", "Beard", "Pack", "Shoe" })
            PlayerPrefs.DeleteKey("fernlicht.character" + part + "Rgb");
    }
}
