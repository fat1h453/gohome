using UnityEngine;

// Farben der Oberfläche. Pausemenü, Anzeigen-Editor und Debug-Menü sind gelb mit Reglern und Rahmen in Cyan,
// Anzeigen im Spiel, Figureneditor und Endbildschirme behalten Petrol, Mint und Messing.
// Beide Farbtöne der Menüs stehen auf der Debug-Seite Menus.
public sealed partial class Fernlicht
{
    /// <summary>Ein Satz Farben und Flächen für MenuButton, MenuSlider, MenuToggle und DrawWindow.</summary>
    class Theme
    {
        public GUIStyle[] plates; // Fenster, Schaltfläche, darunter die Maus, ausgewählt, vertieft, Griff
        public Color accent; // Hervorhebung: Überschriften, Werte, Füllung der Regler
        public Color accentLow; // Füllung eines Reglers, der nicht ausgewählt ist
        public Color edge; // Rahmen, Linien, Nieten, geänderte Werte
        public Color ink; // Schrift auf der Hervorhebung
        public Color title; // Fenstertitel
        public Color quiet; // Nebentext
    }

    Theme gameTheme; // Petrol und Mint
    Theme menuTheme; // Gelb und Cyan
    Theme theme; // gilt gerade
    float menuHueBuilt = -1; // Farbtöne, für die menuTheme gebaut wurde
    float menuTrimBuilt = -1;
    float plateFade = 1; // Deckkraft aller Flächen, im Debug-Menü einstellbar
    float textHalo; // dunkler Schatten hinter Text, wenn die Fläche dahinter fehlt

    /// <summary>Die Farbtöne wurden im Debug-Menü geändert.</summary>
    bool MenuColorsChanged => cfg.menuHue != menuHueBuilt || cfg.menuTrimHue != menuTrimBuilt;

    static Color Tone(float degrees, float saturation, float value) =>
        Color.HSVToRGB(Mathf.Repeat(degrees / 360, 1), saturation, value);

    /// <summary>Baut beide Farbsätze. Die Flächen des Spiels liegen schon in uiTextures 0 bis 5.</summary>
    void BuildThemes(int corner, int line)
    {
        gameTheme = new Theme
        {
            plates = new[]
            {
                platePanel,
                plateButton,
                plateHover,
                platePrimary,
                plateWell,
                plateKnob,
            },
            accent = Mint,
            accentLow = new Color(.3f, .72f, .65f),
            edge = Brass,
            ink = Petrol,
            title = Cream,
            quiet = Dim,
        };

        float yellow = menuHueBuilt = cfg.menuHue,
            cyan = menuTrimBuilt = cfg.menuTrimHue;
        Color accent = Tone(yellow, .74f, 1),
            edge = Tone(cyan, .78f, .98f);
        int own = uiTextures.Length,
            small = Mathf.Max(4, corner / 2);
        System.Array.Resize(ref uiTextures, own + 6);
        uiTextures[own] = MakePlate(corner + 5, line, Tone(yellow - 2, .8f, .105f), edge, .85f);
        uiTextures[own + 1] = MakePlate(
            corner,
            line,
            Tone(yellow - 2, .74f, .27f),
            Tone(yellow, .72f, .62f),
            .8f
        );
        uiTextures[own + 2] = MakePlate(corner, line, Tone(yellow - 1, .74f, .42f), accent, .95f);
        uiTextures[own + 3] = MakePlate(corner, line, accent, Tone(yellow, .3f, 1), .8f);
        uiTextures[own + 4] = MakePlate(
            small,
            line,
            Tone(yellow - 3, .8f, .045f),
            Tone(yellow, .72f, .38f),
            1
        );
        uiTextures[own + 5] = MakePlate(
            Mathf.Max(3, corner / 2),
            line,
            Tone(cyan + 6, .82f, .92f),
            Tone(cyan - 6, .25f, 1),
            .9f
        );
        var plates = new GUIStyle[6];
        for (int i = 0; i < plates.Length; i++)
            plates[i] = Plate(own + i);
        menuTheme = new Theme
        {
            plates = plates,
            accent = accent,
            accentLow = Tone(yellow, .74f, .78f),
            edge = edge,
            ink = Tone(yellow - 5, .85f, .09f),
            title = accent,
            quiet = Tone(yellow - 2, .3f, .82f),
        };
        UseTheme(gameTheme);
    }

    /// <summary>Textfelder und Bildlaufleisten gibt es nur im Debug-Menü, sie tragen deshalb immer die Menüfarben.</summary>
    void TintSkin(int bar)
    {
        Texture2D well = menuTheme.plates[4].normal.background;
        foreach (GUIStyle field in new[] { uiSkin.textField, uiSkin.textArea })
        foreach (
            GUIStyleState look in new[] { field.normal, field.hover, field.focused, field.active }
        )
            look.background = well;
        uiSkin.settings.cursorColor = menuTheme.accent;
        uiSkin.settings.selectionColor = Tone(cfg.menuHue, .7f, .45f);
        uiSkin.verticalScrollbar = new GUIStyle(menuTheme.plates[4]) { fixedWidth = bar };
        uiSkin.verticalScrollbarThumb = new GUIStyle(menuTheme.plates[5]) { fixedWidth = bar };
    }

    /// <summary>Lautstärke der Menügeräusche aus dem Debug-Menü. Alle anderen Klänge bleiben unverändert.</summary>
    float MenuVolume(string id) =>
        id == "uiMove" || id == "uiOk" || id == "uiBack" || id == "menuOpen" || id == "menuClose"
            ? cfg.menuVolume
            : 1;

    /// <summary>Wechselt den Farbsatz für alles, was danach gezeichnet wird.</summary>
    void UseTheme(Theme next)
    {
        theme = next;
        platePanel = next.plates[0];
        plateButton = next.plates[1];
        plateHover = next.plates[2];
        platePrimary = next.plates[3];
        plateWell = next.plates[4];
        plateKnob = next.plates[5];
    }

    /// <summary>
    /// Lässt das Debug-Fenster durchscheinen: Die Flächen blenden mit aus, die Schrift bleibt und bekommt dafür
    /// einen Schatten. Gilt bis zum nächsten ApplyStyle.
    /// </summary>
    void FadePlates(float opacity)
    {
        plateFade = Lerp(.1f, 1, opacity * 1.25f);
        textHalo = 1 - Sat(opacity * 1.6f);
        GUI.backgroundColor = new Color(1, 1, 1, plateFade);
    }
}
