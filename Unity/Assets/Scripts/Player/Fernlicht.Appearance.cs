using UnityEngine;

// Aussehen der Spielfigur.
public sealed partial class Fernlicht
{
    static readonly Color[] CharacterPaletteColors =
    {
        new Color(1f, 1f, 1f),
        new Color(.72f, .89f, 1f),
        new Color(1f, .68f, .42f),
        new Color(.68f, 1f, .72f),
    };
    static readonly string[] CharacterPaletteNames = { "Original", "Glacier", "Dune", "Canopy" };
    static readonly Color[] SkinToneColors =
    {
        new Color(1.0000f, 0.8745f, 0.7725f),
        new Color(0.9647f, 0.7255f, 0.5216f),
        new Color(0.8118f, 0.5373f, 0.3490f),
        new Color(0.5961f, 0.3412f, 0.2235f),
        new Color(0.3765f, 0.2118f, 0.1608f),
        new Color(0.2510f, 0.1412f, 0.1137f),
    };
    static readonly string[] SkinToneNames = { "Original", "Warm", "Olive", "Brown", "Deep" };
    static readonly Color[] HairToneColors =
    {
        new Color(0.3765f, 0.2196f, 0.1451f),
        new Color(0.1255f, 0.1176f, 0.1490f),
        new Color(0.9569f, 0.7804f, 0.4039f),
        new Color(0.7490f, 0.2824f, 0.1490f),
        new Color(0.8078f, 0.8549f, 0.8941f),
        new Color(0.2118f, 0.5451f, 0.8196f),
    };
    static readonly string[] HairToneNames =
    {
        "Brown",
        "Black",
        "Blond",
        "Auburn",
        "Silver",
        "Blue",
    };
    static readonly string[] HairStyleNames = { "Short", "Long", "Curly", "Bald" };
    static readonly string[] HeadwearNames = { "None", "Cyclops visor", "One-ear headset" };

    /// <summary>Wählt die Farbe des Anzugs und speichert sie.</summary>
    void SetCharacterPalette(int index)
    {
        characterPalette = Mathf.Clamp(index, 0, CharacterPaletteColors.Length - 1);
        if (
            materials == null
            || materials.Length < 10
            || materials[8] == null
            || materials[9] == null
        )
            return;
        materials[8].SetColor("_CharacterTint", CharacterPaletteColors[characterPalette]);
        materials[9].SetColor("_CharacterTint", Color.white);
        PlayerPrefs.SetInt("fernlicht.characterPalette", characterPalette);
        PlayerPrefs.Save();
    }

    const string LastLookKey = "fernlicht.lastLook"; // zuletzt gezeigte Figur, bleibt beim Neustart erhalten
    const int LookTraits = 5; // Merkmale der Figur (Geschlecht, Haut, Frisur, Haarfarbe, Kopfbedeckung)
    static readonly System.Random lookDice = new System.Random(System.Guid.NewGuid().GetHashCode());

    /// <summary>
    /// Stellt zu Beginn des Figureneditors eine zufällige Figur zusammen. Sie unterscheidet sich von der letzten in
    /// mindestens drei Merkmalen. Eigener Zufall, damit die Seeds der Welt unberührt bleiben.
    /// </summary>
    void RandomizeLook()
    {
        if (cfg.randomLook < .5f)
            return;
        int[] counts =
        {
            modelNames.Length,
            SkinToneColors.Length,
            hairNames.Length,
            HairToneColors.Length,
            headwearNames.Length,
        };
        int last = PlayerPrefs.GetInt(LastLookKey, -1);
        var picked = new int[LookTraits];
        for (int tries = 0; tries < 100; tries++)
        {
            int rest = last,
                different = 0;
            for (int i = 0; i < LookTraits; i++)
            {
                picked[i] = lookDice.Next(counts[i]);
                different += last < 0 || rest % 10 != picked[i] ? 1 : 0;
                rest /= 10;
            }
            if (different >= 3)
                break;
        }
        characterGender = picked[0];
        characterSkinTone = picked[1];
        characterHairStyle = picked[2];
        characterHairTone = picked[3];
        characterHeadwear = picked[4];
        RememberLook();
        SetCharacterAppearance();
    }

    /// <summary>Merkt sich die gezeigte Figur, ein Merkmal je Dezimalstelle.</summary>
    void RememberLook() =>
        PlayerPrefs.SetInt(
            LastLookKey,
            characterGender
                + 10 * characterSkinTone
                + 100 * characterHairStyle
                + 1000 * characterHairTone
                + 10000 * characterHeadwear
        );

    /// <summary>Überträgt Haut- und Haarfarbe auf die Materialien und speichert das Aussehen.</summary>
    void SetCharacterAppearance()
    {
        characterGender = Mathf.Clamp(characterGender, 0, 1);
        characterHairStyle = Mathf.Clamp(characterHairStyle, 0, 5);
        characterHeadwear = Mathf.Clamp(characterHeadwear, 0, 3);
        characterSkinTone = Mathf.Clamp(characterSkinTone, 0, SkinToneColors.Length - 1);
        characterHairTone = Mathf.Clamp(characterHairTone, 0, HairToneColors.Length - 1);
        if (
            materials != null
            && materials.Length > 13
            && materials[12] != null
            && materials[13] != null
        )
        {
            materials[12].SetColor("_CharacterTint", Color.white);
            materials[12].SetColor("_SkinTint", SkinToneColors[characterSkinTone]);
            materials[12].SetColor("_HairTint", HairToneColors[characterHairTone]);
        }
        PlayerPrefs.SetInt("fernlicht.characterGender", characterGender);
        PlayerPrefs.SetInt("fernlicht.characterHairStyle", characterHairStyle);
        PlayerPrefs.SetInt("fernlicht.characterGear", characterHeadwear);
        PlayerPrefs.SetInt("fernlicht.characterSkinTone", characterSkinTone);
        PlayerPrefs.SetInt("fernlicht.characterHairTone", characterHairTone);
        PlayerPrefs.Save();
    }
}
