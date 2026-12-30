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

    // Lack des Rückenteils, der Wert gilt für das Modell mit der Grundfarbe 232
    static readonly Color[] PackColors =
    {
        new Color(.129f, .448f, .483f), // Petrol
        new Color(.720f, .165f, .140f), // Rot
        new Color(.170f, .300f, .690f), // Blau
        new Color(.330f, .500f, .200f), // Grün
        new Color(.480f, .260f, .640f), // Violett
        new Color(.300f, .310f, .360f), // Graphit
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
    const int LookTraits = 6; // Merkmale (Geschlecht, Haut, Frisur, Haarfarbe, frühere Kopfbedeckung = 0, Rückenteil)
    static readonly System.Random lookDice = new System.Random(System.Guid.NewGuid().GetHashCode());

    /// <summary>
    /// Stellt zu Beginn des Figureneditors eine zufällige Figur zusammen. Sie unterscheidet sich von der letzten in
    /// mindestens drei Merkmalen. Eigener Zufall, damit die Seeds der Welt unberührt bleiben.
    /// </summary>
    void RandomizeLook()
    {
        if (cfg.randomLook >= .5f)
            RollLook();
    }

    /// <summary>Der Würfel am Hals: Die Hand schlägt ihn an, er wirbelt, die Figur ist neu.</summary>
    void RandomLookPressed()
    {
        if (LeverBusy)
            return;
        FinishGenderSpin();
        int before = characterGender;
        RollLook();
        if (characterGender != before)
        {
            int rolled = characterGender;
            characterGender = before;
            SetCharacterAppearance();
            SmashButton();
            ChangeGender(rolled);
        }
        else
            SmashButton();
    }

    void RollLook()
    {
        int[] counts =
        {
            2,
            SkinToneColors.Length,
            HairStyles,
            HairToneColors.Length,
            1,
            PackColors.Length,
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
        characterPack = picked[5];
        // Auch Bart, Bartfarbe und Schuhe sind zufällig, sie zählen nicht zu den gemerkten Merkmalen
        characterBeard = lookDice.Next(100) < cfg.randomBeard ? 1 : 0;
        characterBeardStyle = lookDice.Next(BeardStyles);
        characterBeardTone = lookDice.Next(HairToneColors.Length);
        characterShoes = lookDice.Next(ShoeColors.Length);
        ClearPartColors();
        paintTime = barberTime = 99;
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
                + 100000 * characterPack
        );

    /// <summary>Überträgt Haut- und Haarfarbe auf die Materialien und speichert das Aussehen.</summary>
    void SetCharacterAppearance()
    {
        characterGender = Mathf.Clamp(characterGender, 0, 1);
        characterHairStyle = Mathf.Clamp(characterHairStyle, 0, 5);
        characterHeadwear = 0; // Kopfbedeckungen gibt es nicht mehr, der Platz im Spielstand bleibt
        characterBeardStyle = Mathf.Clamp(characterBeardStyle, 0, BeardStyles - 1);
        characterSkinTone = Mathf.Clamp(characterSkinTone, 0, SkinToneColors.Length - 1);
        characterPack = Mathf.Clamp(characterPack, 0, PackColors.Length - 1);
        if (characterShoes < 0 || characterShoes >= ShoeColors.Length)
            characterShoes = 0; // Farbe aus einer früheren Fassung
        characterHairTone = Mathf.Clamp(characterHairTone, 0, HairToneColors.Length - 1);
        ApplyLookTints();
        PlayerPrefs.SetInt("fernlicht.characterGender", characterGender);
        PlayerPrefs.SetInt("fernlicht.characterHairStyle", characterHairStyle);
        PlayerPrefs.SetInt("fernlicht.characterGear", characterHeadwear);
        PlayerPrefs.SetInt("fernlicht.characterSkinTone", characterSkinTone);
        PlayerPrefs.SetInt("fernlicht.characterHairTone", characterHairTone);
        PlayerPrefs.SetInt("fernlicht.characterPack", characterPack);
        PlayerPrefs.SetInt("fernlicht.characterShoes", characterShoes);
        PlayerPrefs.SetInt("fernlicht.characterBeard", characterBeard);
        PlayerPrefs.SetInt("fernlicht.characterBeardStyle", characterBeardStyle);
        PlayerPrefs.SetInt("fernlicht.characterBeardTone", characterBeardTone);
        StorePartColors();
        PlayerPrefs.Save();
    }

    const int BeardStyles = 5; // Vollbart, Schnauzer, Kinnbart, langer Bart, Koteletten

    /// <summary>Modell eines Barttyps für die gewählte Körperform, siehe beard und beardkind in Blender/hero_player.py.</summary>
    string BeardModel(int style) => (characterGender == 0 ? "beardM" : "beardF") + (style > 0 ? style.ToString() : "");

    /// <summary>Hat die Figur einen Bart? Vorgabe: der Mann hat einen, die Frau nicht.</summary>
    bool Bearded => characterBeard < 0 ? characterGender == 0 : characterBeard == 1;

    /// <summary>Farbe des Rückenteils. Das Debug-Menü kann sie festhalten und aufhellen.</summary>
    void ApplyPackColor()
    {
        int fixedColor = Mathf.RoundToInt(cfg.packColor);
        Color tone =
            (fixedColor > 0 ? PackColors[Mathf.Min(fixedColor, PackColors.Length) - 1] : ShownColor(PaintPack, PackColor))
            * cfg.packShade;
        tone.a = 1;
        foreach (int index in new[] { 4, 9, 11, 12 })
            if (materials[index] != null)
                materials[index].SetColor("_PackTint", tone);
    }
}
