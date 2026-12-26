using System.Collections.Generic;
using UnityEngine;

// Digitalschrift des Hologramms: eckige Zeichen aus Linienzügen, wie auf einem Vektorbildschirm.
//
// Die Zeichen entstehen beim ersten Gebrauch als Grafik im Speicher, das Spiel braucht dafür keine Schriftdatei und
// sieht unter Proton genauso aus. Alle Texte einer Fläche gehen mit einem Zeichenaufruf an die Grafikkarte:
// WriteDigital sammelt, FlushDigital zeichnet. Kleinbuchstaben sind verkleinerte Großbuchstaben. Enthält ein Text ein
// Zeichen, das hier fehlt, schreibt ihn Write in der Schrift der Oberfläche.
public sealed partial class Fernlicht
{
    /// <summary>
    /// Zeichen auf einem Raster von 4 x 6 Schritten, Ursprung links unten. Je zwei Ziffern sind ein Punkt (x, y),
    /// ein Leerzeichen beginnt einen neuen Linienzug. Gleiche Punkte ergeben einen Fleck.
    /// </summary>
    static readonly Dictionary<char, string> DigitalStrokes = new Dictionary<char, string>
    {
        { 'A', "000516364540 0343" },
        { 'B', "00063645443342413000 0333" },
        { 'C', "4536160501103041" },
        { 'D', "00062644422000" },
        { 'E', "46060040 0333" },
        { 'F', "460600 0333" },
        { 'G', "45361605011030414323" },
        { 'H', "0600 4640 0343" },
        { 'I', "0626 1610 0020" },
        { 'J', "4641301001" },
        { 'K', "0600 460340" },
        { 'L', "060040" },
        { 'M', "0006234640" },
        { 'N', "00064046" },
        { 'O', "010516364541301001" },
        { 'P', "00063645443303" },
        { 'Q', "010516364541301001 2240" },
        { 'R', "00063645443303 2340" },
        { 'S', "453616050413334241301001" },
        { 'T', "0646 2620" },
        { 'U', "060110304146" },
        { 'V', "0602204246" },
        { 'W', "0600234046" },
        { 'X', "0640 0046" },
        { 'Y', "062346 2320" },
        { 'Z', "06460040" },
        { '0', "010516364541301001 1135" },
        { '1', "041610 0020" },
        { '2', "05163645440040" },
        { '3', "0516364544334241301001 1333" },
        { '4', "360242 3630" },
        { '5', "460603334241301001" },
        { '6', "4536160501103041423303" },
        { '7', "06464510" },
        { '8', "13040516364544331302011030414233" },
        { '9', "0110304145361605041343" },
        { '-', "0333" },
        { '–', "0343" },
        { '+', "0343 2521" },
        { '=', "0444 0242" },
        { '_', "0040" },
        { '.', "0000" },
        { ',', "0100" },
        { ':', "0101 0404" },
        { '\'', "0604" },
        { '"', "0604 1614" },
        { '!', "0602 0000" },
        { '?', "05163645442322 2020" },
        { '/', "0046" },
        { '|', "0600" },
        { '×', "0541 0145" },
        { '%', "0046 0505 4141" },
        { '(', "16050110" },
        { ')', "06151100" },
        { '<', "360330" },
        { '>', "063300" },
        { '°', "0406262404" },
        { '₂', "032322010020" },
    };

    const int GlyphWide = 48, // Feld je Zeichen in der Grafik
        GlyphHigh = 60,
        GlyphMargin = 9, // Rand für den Schein
        GlyphColumns = 16;
    const float GlyphStepX = 6.3f, // Rasterschritt in Bildpunkten
        GlyphStepY = 7;
    const float SmallCaps = .77f; // Größe der Kleinbuchstaben

    struct Glyph
    {
        public int cell; // Feld in der Grafik
        public float width; // Breite, Anteil der Schrifthöhe
    }

    struct GlyphQuad
    {
        public Rect place; // Ort auf dem Bildschirm samt Rand
        public float lean; // Versatz der Oberkante nach rechts
        public int cell;
        public Color color;
    }

    Dictionary<char, Glyph> digitalGlyphs;
    Texture2D digitalAtlas; // obere Hälfte Zeichen, untere Hälfte Schein
    Material digitalMaterial;
    float digitalWeight = -1; // Strichstärke, mit der die Grafik gebaut wurde
    readonly List<GlyphQuad> digitalQuads = new List<GlyphQuad>(256);

    /// <summary>Zeichnet alle Zeichen in eine Grafik, erneut nur bei geänderter Strichstärke.</summary>
    void BuildDigitalFont()
    {
        if (digitalAtlas && digitalWeight == cfg.holoWeight)
            return;
        ReleaseDigitalFont();
        digitalWeight = cfg.holoWeight;
        digitalGlyphs = new Dictionary<char, Glyph>();
        int rows = (DigitalStrokes.Count + GlyphColumns - 1) / GlyphColumns,
            wide = GlyphColumns * GlyphWide,
            high = rows * GlyphHigh;
        var pixels = new Color32[wide * high * 2];
        float half = 2.5f * cfg.holoWeight;
        var lines = new List<Vector4>();
        int cell = 0;
        foreach (KeyValuePair<char, string> entry in DigitalStrokes)
        {
            lines.Clear();
            float right = 0;
            foreach (string stroke in entry.Value.Split(' '))
                for (int i = 0; i + 3 < stroke.Length; i += 2)
                {
                    float ax = (stroke[i] - '0') * GlyphStepX,
                        bx = (stroke[i + 2] - '0') * GlyphStepX;
                    lines.Add(
                        new Vector4(
                            ax,
                            (stroke[i + 1] - '0') * GlyphStepY,
                            bx,
                            (stroke[i + 3] - '0') * GlyphStepY
                        )
                    );
                    right = Max(right, Max(ax, bx));
                }
            digitalGlyphs[entry.Key] = new Glyph { cell = cell, width = right / (6 * GlyphStepY) };
            int left = cell % GlyphColumns * GlyphWide,
                low = cell / GlyphColumns * GlyphHigh;
            for (int py = 0; py < GlyphHigh; py++)
            for (int px = 0; px < GlyphWide; px++)
            {
                float best = float.MaxValue;
                foreach (Vector4 line in lines)
                    best = Min(
                        best,
                        LineDistance(px + .5f - GlyphMargin, py + .5f - GlyphMargin, line)
                    );
                int at = (low + py) * wide + left + px;
                // Der Schein läuft bis zum Rand des Feldes auf null aus
                float ink = Sat(half - best + .5f),
                    glow = Sq(Sat(1 - best / GlyphMargin));
                pixels[at] = new Color32(255, 255, 255, (byte)(ink * 255));
                pixels[at + wide * high] = new Color32(255, 255, 255, (byte)(glow * 255));
            }
            cell++;
        }
        digitalAtlas = new Texture2D(wide, high * 2, TextureFormat.RGBA32, true)
        {
            name = "Digital font",
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        digitalAtlas.SetPixels32(pixels);
        digitalAtlas.Apply(true, true);
        // Unitys Textshader färbt nach den Eckpunkten und ist über die Schrift der Oberfläche immer geladen
        digitalMaterial = new Material(hudFont.material.shader)
        {
            mainTexture = digitalAtlas,
            hideFlags = HideFlags.HideAndDontSave,
        };
        digitalMaterial.color = Color.white;
    }

    void ReleaseDigitalFont()
    {
        Discard(digitalAtlas);
        Discard(digitalMaterial);
        digitalAtlas = null;
    }

    static float LineDistance(float px, float py, Vector4 line)
    {
        float dx = line.z - line.x,
            dy = line.w - line.y,
            long2 = dx * dx + dy * dy;
        float t =
            long2 > 0
                ? Mathf.Clamp01(((px - line.x) * dx + (py - line.y) * dy) / long2)
                : 0;
        float a = px - line.x - dx * t,
            b = py - line.y - dy * t;
        return Mathf.Sqrt(a * a + b * b);
    }

    /// <summary>Kennt die Digitalschrift jedes Zeichen dieses Textes?</summary>
    static bool DigitalKnows(string text)
    {
        foreach (char letter in text)
            if (letter != ' ' && !DigitalStrokes.ContainsKey(char.ToUpperInvariant(letter)))
                return false;
        return true;
    }

    /// <summary>
    /// Schreibt Text in der Digitalschrift. Größe und Ausrichtung wie bei Write, slant ist die Neigung in Grad.
    /// Erscheint erst mit FlushDigital.
    /// </summary>
    void WriteDigital(
        Rect area,
        string text,
        float size,
        Color color,
        TextAnchor align = TextAnchor.MiddleLeft,
        float slant = 0
    )
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text))
            return;
        if (cfg.holoFont < .5f || !DigitalKnows(text))
        {
            Write(area, text, size * cfg.holoTextSize, color, align, slant == 0, false, slant > 0);
            return;
        }
        BuildDigitalFont();
        float space = cfg.holoTracking + .1f * cfg.holoWeight,
            total = -space;
        foreach (char letter in text)
            total += (LetterWidth(letter, out _, out float grow) + space) * grow;
        // Die Schrifthöhe von Write zählt Ober- und Unterlängen mit, hier ist es die Höhe der Großbuchstaben
        float high = size * .66f * uiScale * textScale * cfg.holoTextSize;
        high = Min(high, Min(area.width / Max(.01f, total), area.height * .92f));
        float left =
                align == TextAnchor.MiddleRight ? area.xMax - total * high
                : align == TextAnchor.MiddleCenter ? area.center.x - total * high * .5f
                : area.x,
            bottom = area.center.y + high * .5f;
        color.a *= uiAlpha;
        foreach (char letter in text)
        {
            float width = LetterWidth(letter, out int cell, out float grow),
                tall = high * grow,
                scale = tall / (6 * GlyphStepY);
            if (cell >= 0)
                digitalQuads.Add(
                    new GlyphQuad
                    {
                        place = new Rect(
                            left - GlyphMargin * scale,
                            bottom - tall - (GlyphHigh - GlyphMargin - 6 * GlyphStepY) * scale,
                            GlyphWide * scale,
                            GlyphHigh * scale
                        ),
                        lean = Mathf.Tan(slant * Mathf.Deg2Rad) * GlyphHigh * scale,
                        cell = cell,
                        color = color,
                    }
                );
            left += (width + space) * tall;
        }
    }

    /// <summary>Breite eines Zeichens als Anteil seiner Höhe, dazu Feld (-1 = leer) und Größe.</summary>
    float LetterWidth(char letter, out int cell, out float grow)
    {
        char upper = char.ToUpperInvariant(letter);
        grow = upper != letter ? SmallCaps : 1;
        if (!digitalGlyphs.TryGetValue(upper, out Glyph glyph))
        {
            cell = -1;
            return .3f;
        }
        cell = glyph.cell;
        return glyph.width;
    }

    /// <summary>Zeichnet alle gesammelten Zeichen, zuerst den Schein, darüber die Schrift.</summary>
    void FlushDigital()
    {
        if (digitalQuads.Count == 0 || Event.current.type != EventType.Repaint)
            return;
        digitalMaterial.SetPass(0);
        GL.Begin(GL.QUADS);
        if (cfg.holoGlow > 0)
            foreach (GlyphQuad quad in digitalQuads)
                DrawGlyph(quad, .5f, .42f * cfg.holoGlow);
        foreach (GlyphQuad quad in digitalQuads)
            DrawGlyph(quad, 0, 1);
        GL.End();
        digitalQuads.Clear();
    }

    /// <summary>Ein Zeichen. half: 0 = Schrift, .5 = Schein.</summary>
    void DrawGlyph(GlyphQuad quad, float half, float strength)
    {
        float wide = digitalAtlas.width,
            high = digitalAtlas.height;
        float u0 = quad.cell % GlyphColumns * GlyphWide / wide,
            v0 = quad.cell / GlyphColumns * GlyphHigh / high + half,
            u1 = u0 + GlyphWide / wide,
            v1 = v0 + GlyphHigh / high;
        // Die Neigung dreht um die Grundlinie, der Rand darunter kippt entsprechend zurück
        float under = quad.lean * GlyphMargin / GlyphHigh,
            over = quad.lean - under;
        Color color = quad.color;
        color.a = Min(1, color.a * strength);
        GL.Color(color);
        GL.TexCoord2(u0, v1);
        GL.Vertex3(quad.place.x + over, quad.place.y, 0);
        GL.TexCoord2(u1, v1);
        GL.Vertex3(quad.place.xMax + over, quad.place.y, 0);
        GL.TexCoord2(u1, v0);
        GL.Vertex3(quad.place.xMax - under, quad.place.yMax, 0);
        GL.TexCoord2(u0, v0);
        GL.Vertex3(quad.place.x - under, quad.place.yMax, 0);
    }
}
