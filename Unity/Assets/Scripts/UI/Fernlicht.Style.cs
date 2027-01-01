using UnityEngine;

// Gemeinsamer Stil aller Oberflächen: dunkles Petrol, Messing und Mint, abgeschrägte Ecken wie am Rückengerät.
// Gezeichnet wird in Entwurfseinheiten. Eine Einheit entspricht einem Pixel bei 1280x800 (Steam Deck).
public sealed partial class Fernlicht
{
    bool Wordless => !IntroRunning && !debugOpen && !characterEditorOpen && state!=StatePaused && state!=StateDead && !hudEditing && !quitting;

    static readonly Color Petrol = new Color(.03f, .092f, .12f);
    static readonly Color PetrolLight = new Color(.07f, .185f, .22f);
    static readonly Color PetrolHover = new Color(.12f, .29f, .33f);
    static readonly Color Brass = new Color(.93f, .66f, .27f);
    static readonly Color Cream = new Color(1f, .94f, .8f);
    static readonly Color Mint = new Color(.42f, .96f, .83f);
    static readonly Color Coral = new Color(.97f, .43f, .34f);
    static readonly Color Dim = new Color(.66f, .79f, .78f);

    static Vector2Int uiTestSize; // Bildgröße für FernUi, sonst null

    GUISkin uiSkin;
    int uiSkinCorner; // Eckengröße, für die der Stil gebaut wurde
    Texture2D[] uiTextures; // erzeugte Grafiken, siehe BuildStyle
    GUIStyle platePanel; // Fensterfläche
    GUIStyle plateButton; // Schaltfläche
    GUIStyle plateHover; // Schaltfläche unter dem Mauszeiger
    GUIStyle platePrimary; // ausgewählt oder wichtigste Schaltfläche
    GUIStyle plateWell; // vertiefte Fläche: Reglerbahn, Textfeld
    GUIStyle plateKnob; // Reglergriff
    GUIStyle writer; // wiederverwendeter Schriftstil
    readonly GUIContent writing = new GUIContent();
    Vector2 uiAt; // Ursprung der aktuellen Fläche in Pixeln
    float uiScale = 1; // Pixel je Entwurfseinheit
    float uiAlpha = 1; // Deckkraft der aktuellen Fläche

    static float ScreenW => uiTestSize.x > 0 ? uiTestSize.x : Screen.width;
    static float ScreenH => uiTestSize.y > 0 ? uiTestSize.y : Screen.height;

    /// <summary>Pixel je Entwurfseinheit für den ganzen Bildschirm.</summary>
    static float Unit => Mathf.Clamp(Mathf.Min(ScreenW / 1280f, ScreenH / 800f), .5f, 4f);

    /// <summary>Sicherer Bildbereich ohne Aussparungen und runde Ecken, Ursprung oben links.</summary>
    static Rect Safe
    {
        get
        {
            if (uiTestSize.x > 0)
                return new Rect(0, 0, uiTestSize.x, uiTestSize.y);
            Rect area = Screen.safeArea;
            return new Rect(area.x, Screen.height - area.yMax, area.width, area.height);
        }
    }

    /// <summary>Rechteck in Entwurfseinheiten der aktuellen Fläche, umgerechnet in Pixel.</summary>
    Rect At(float left, float top, float width, float height) =>
        new Rect(
            uiAt.x + left * uiScale,
            uiAt.y + top * uiScale,
            width * uiScale,
            height * uiScale
        );

    /// <summary>
    /// Legt eine Fläche an und liefert ihr Rechteck. userSize ist die Größe aus den Optionen, place die Lage
    /// im sicheren Bereich von 0 bis 1. Die Fläche passt immer vollständig ins Bild.
    /// </summary>
    Rect Place(float width, float height, float userSize, Vector2 place)
    {
        Rect safe = Safe;
        uiScale = Min(Unit * userSize, Min(safe.width / width, safe.height / height) * .97f);
        uiAt = new Vector2(
            safe.x + (safe.width - width * uiScale) * place.x,
            safe.y + (safe.height - height * uiScale) * place.y
        );
        return At(0, 0, width, height);
    }

    /// <summary>Baut Schrift, Grafiken und GUI-Skin, wenn sie fehlen oder die Auflösung gewechselt hat.</summary>
    void ApplyStyle()
    {
        int corner = Mathf.Max(5, Mathf.RoundToInt(9 * Unit));
        if (!uiSkin || corner != uiSkinCorner || MenuColorsChanged)
            BuildStyle(corner);
        GUI.skin = uiSkin;
        UseTheme(gameTheme);
        uiAlpha = plateFade = 1;
        textHalo = 0;
        GUI.backgroundColor = Color.white;
        insideScroll = false;
    }

    void BuildStyle(int corner)
    {
        ReleaseStyle();
        uiSkinCorner = corner;
        if (!hudFont)
            hudFont = PickFont();
        int line = Mathf.Max(1, Mathf.RoundToInt(1.6f * Unit));
        uiTextures = new[]
        {
            MakePlate(corner + 5, line, Petrol, Brass, .8f),
            MakePlate(corner, line, PetrolLight, new Color(.33f, .52f, .54f), .7f),
            MakePlate(corner, line, PetrolHover, Mint, .9f),
            MakePlate(corner, line, Mint, new Color(.86f, 1, .95f), .8f),
            MakePlate(
                Mathf.Max(4, corner / 2),
                line,
                new Color(.012f, .045f, .06f),
                PetrolHover,
                1
            ),
            MakePlate(Mathf.Max(3, corner / 2), line, Brass, Cream, .9f),
        };
        platePanel = Plate(0);
        plateButton = Plate(1);
        plateHover = Plate(2);
        platePrimary = Plate(3);
        plateWell = Plate(4);
        plateKnob = Plate(5);
        BuildThemes(corner, line);

        uiSkin = Instantiate(GUI.skin);
        uiSkin.name = "Fernlicht";
        uiSkin.hideFlags = HideFlags.HideAndDontSave;
        uiSkin.font = hudFont;
        uiSkin.label.normal.textColor = Cream;
        uiSkin.textField = new GUIStyle(plateWell)
        {
            font = hudFont,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(corner, corner, 0, 0),
        };
        foreach (
            GUIStyleState look in new[]
            {
                uiSkin.textField.normal,
                uiSkin.textField.hover,
                uiSkin.textField.focused,
                uiSkin.textField.active,
            }
        )
        {
            look.background = uiTextures[4];
            look.textColor = Cream;
        }
        int inner = Mathf.RoundToInt(5 * Unit);
        uiSkin.textArea = new GUIStyle(uiSkin.textField) // mehrzeilig, für die Seite Texts im Debug-Menü
        {
            wordWrap = true,
            padding = new RectOffset(corner, corner, inner, inner),
        };
        TintSkin(Mathf.RoundToInt(14 * Unit));
        uiSkin.verticalScrollbarUpButton = GUIStyle.none;
        uiSkin.verticalScrollbarDownButton = GUIStyle.none;
        writer = new GUIStyle(uiSkin.label)
        {
            font = hudFont,
            padding = new RectOffset(),
            margin = new RectOffset(),
            clipping = TextClipping.Overflow,
        };
    }

    void ReleaseStyle()
    {
        if (uiTextures != null)
            foreach (Texture2D texture in uiTextures)
                Discard(texture);
        Discard(uiSkin);
        uiTextures = null;
    }

    /// <summary>Gibt ein erzeugtes Objekt frei, auch in den Headless-Prüfungen des Editors.</summary>
    static void Discard(Object thing)
    {
        if (!thing)
            return;
        if (Application.isPlaying)
            Destroy(thing);
        else
            DestroyImmediate(thing);
    }

    /// <summary>
    /// Nimmt die erste vorhandene Schrift. Unter Proton fehlt Bahnschrift meist, dort greift eine der freien
    /// Schriften und zuletzt die in Unity eingebaute.
    /// </summary>
    static Font PickFont()
    {
        string[] installed = Font.GetOSInstalledFontNames();
        foreach (
            string name in new[]
            {
                "Bahnschrift",
                "Noto Sans",
                "Segoe UI",
                "DejaVu Sans",
                "Liberation Sans",
                "Arial",
            }
        )
            if (System.Array.IndexOf(installed, name) >= 0)
                return Font.CreateDynamicFontFromOSFont(name, 18);
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    GUIStyle Plate(int index)
    {
        int edge = uiTextures[index].width / 2 - 2;
        var style = new GUIStyle { border = new RectOffset(edge, edge, edge, edge) };
        style.normal.background = uiTextures[index];
        return style;
    }

    /// <summary>Fläche mit abgeschrägten Ecken, Randlinie und feiner Lichtkante. Wird als Rahmen gestreckt.</summary>
    static Texture2D MakePlate(int corner, int line, Color fill, Color edge, float edgeAlpha)
    {
        int size = (corner + 4) * 2;
        float half = size * .5f;
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        for (int column = 0; column < size; column++)
        {
            float px = Mathf.Abs(column + .5f - half),
                py = Mathf.Abs(row + .5f - half);
            // Abstand zum Rand, innen negativ
            float outside = Mathf.Max(
                Mathf.Max(px, py) - half + .5f,
                (px + py - (half * 2 - corner)) * .7071f
            );
            Color color = fill;
            if (outside > -line * 2.4f && row > half)
                color = Color.Lerp(fill, Color.white, .09f);
            if (outside > -line)
                color = Color.Lerp(color, edge, edgeAlpha);
            color.a = Mathf.Clamp01(.5f - outside);
            pixels[row * size + column] = color;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "UI plate",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>Füllt ein Rechteck einfarbig.</summary>
    void Fill(Rect area, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color old = GUI.color;
        color.a *= uiAlpha;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = old;
    }

    /// <summary>Zeichnet eine Grafik mit der Deckkraft der aktuellen Fläche.</summary>
    void Picture(Rect area, Texture texture, float alpha = 1)
    {
        if (Event.current.type != EventType.Repaint || !texture)
            return;
        Color old = GUI.color;
        GUI.color = new Color(1, 1, 1, alpha * uiAlpha);
        GUI.DrawTexture(area, texture, ScaleMode.StretchToFill, true);
        GUI.color = old;
    }

    void DrawPlate(Rect area, GUIStyle plate, float alpha = 1)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (menuCapture)
            RaisePlate(area, plate);
        Color old = GUI.color;
        GUI.color = new Color(1, 1, 1, alpha * uiAlpha * plateFade);
        plate.Draw(area, false, false, false, false);
        GUI.color = old;
    }

    /// <summary>
    /// Schreibt Text. size ist die Schrifthöhe in Entwurfseinheiten. Zu langer Text wird verkleinert statt
    /// abgeschnitten, damit auch große Schrift aus den Optionen in jedes Feld passt.
    /// </summary>
    void Write(
        Rect area,
        string text,
        float size,
        Color color,
        TextAnchor align = TextAnchor.MiddleLeft,
        bool bold = false,
        bool wrap = false,
        bool italic = false
    )
    {
        if (!Wordless) WriteLabel(area,text,size,color,align,bold,wrap,italic);
    }

    void WriteLabel(
        Rect area,
        string text,
        float size,
        Color color,
        TextAnchor align = TextAnchor.MiddleLeft,
        bool bold = false,
        bool wrap = false,
        bool italic = false
    )
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text))
            return;
        writer.alignment = align;
        writer.fontStyle =
            italic ? FontStyle.Italic
            : bold ? FontStyle.Bold
            : FontStyle.Normal;
        writer.wordWrap = wrap;
        writer.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * uiScale * textScale));
        writing.text = text;
        if (wrap)
        {
            while (writer.fontSize > 8 && writer.CalcHeight(writing, area.width) > area.height)
                writer.fontSize--;
        }
        else
        {
            Vector2 needed = writer.CalcSize(writing);
            float fit = Min(1, Min(area.width / needed.x, area.height * 1.12f / needed.y));
            if (fit < 1)
                writer.fontSize = Mathf.Max(8, Mathf.FloorToInt(writer.fontSize * fit));
        }
        color.a *= uiAlpha;
        if (textHalo > 0)
        {
            float shift = Max(1, 1.5f * uiScale);
            writer.normal.textColor = new Color(0, 0, 0, .85f * textHalo * color.a);
            writer.Draw(
                new Rect(area.x + shift, area.y + shift, area.width, area.height),
                writing,
                false,
                false,
                false,
                false
            );
        }
        writer.normal.textColor = color;
        writer.Draw(area, writing, false, false, false, false);
    }

    /// <summary>Fenster mit Titel, drei Farbstreifen wie bei der Sonne im Intro und Nieten in den Ecken.</summary>
    void DrawWindow(Rect area, string title, float alpha = .97f)
    {
        float s = uiScale;
        Fill(
            new Rect(area.x + 5 * s, area.y + 7 * s, area.width, area.height),
            new Color(0, 0, 0, .28f * alpha)
        );
        DrawPlate(area, platePanel, alpha);
        for (int side = 0; side < 2; side++)
            Rivet(
                area.x + (side == 0 ? 22 * s : area.width - 22 * s),
                area.yMax - 13 * s,
                3.2f * s
            );
        if (title == null)
            return;
        Write(
            new Rect(area.x + 30 * s, area.y + 14 * s, area.width - 220 * s, 36 * s),
            title,
            27,
            theme.title,
            TextAnchor.MiddleLeft,
            true
        );
        Color[] stripes = { theme.edge, Coral, theme.accent };
        for (int i = 0; i < 3; i++)
            Fill(
                new Rect(
                    area.xMax - (150 - i * 14) * s,
                    area.y + (24 + i * 7) * s,
                    (120 - i * 14) * s,
                    3.4f * s
                ),
                stripes[i]
            );
        Fill(
            new Rect(area.x + 28 * s, area.y + 55 * s, area.width - 56 * s, 1.4f * s),
            new Color(theme.edge.r, theme.edge.g, theme.edge.b, .55f)
        );
    }

    void Rivet(float px, float py, float radius)
    {
        Fill(new Rect(px - radius, py - radius * .5f, radius * 2, radius), theme.edge);
        Fill(new Rect(px - radius * .5f, py - radius, radius, radius * 2), theme.edge);
    }

    /// <summary>Bedienhinweise am unteren Rand eines Fensters, passend zum benutzten Gerät.</summary>
    void DrawHints(Rect area, string pad, string mouse) =>
        Write(area, usingPad ? pad : mouse, 17, theme.quiet, TextAnchor.MiddleCenter);
}
