using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Selbst gezeichnete Digitalschrift des Hologramms, wie eine Anzeige aus 14 Leuchtsegmenten. Es gibt keine
// Schriftdatei und damit keine Lizenzfrage. Beim ersten Gebrauch entsteht eine kleine Textur, die je Bildpunkt den
// Abstand zum Rand eines Zeichens enthält. Hologram.shader macht daraus in jeder Größe scharfe Kanten und einen Schein.
// Buchstaben erscheinen groß. Akzente, Umlaute und Häkchen sind eigene Zeichen, die über dem Buchstaben liegen.
public sealed partial class Fernlicht
{
    // Segmente: a oben, b/c rechts oben/unten, d unten, e/f links unten/oben, g/G Mitte links/rechts,
    // h Schräge oben links, i Senkrechte oben, j Schräge oben rechts, k Schräge unten links, l Senkrechte unten,
    // m Schräge unten rechts
    static readonly Dictionary<char, string> holoLetters = new Dictionary<char, string>
    {
        { '0', "abcdef" },
        { '1', "bcj" },
        { '2', "abgGed" },
        { '3', "abcdG" },
        { '4', "fgGbc" },
        { '5', "afgGcd" },
        { '6', "afgGcde" },
        { '7', "abc" },
        { '8', "abcdefgG" },
        { '9', "abcdfgG" },
        { 'A', "abcefgG" },
        { 'B', "abcdilG" },
        { 'C', "adef" },
        { 'D', "abcdil" },
        { 'E', "adefgG" },
        { 'F', "aefgG" },
        { 'G', "acdefG" },
        { 'H', "bcefgG" },
        { 'I', "adil" },
        { 'J', "bcde" },
        { 'K', "efgjm" },
        { 'L', "def" },
        { 'M', "bcefhj" },
        { 'N', "bcefhm" },
        { 'O', "abcdef" },
        { 'P', "abefgG" },
        { 'Q', "abcdefm" },
        { 'R', "abefgGm" },
        { 'S', "acdfgG" },
        { 'T', "ail" },
        { 'U', "bcdef" },
        { 'V', "efjk" },
        { 'W', "bcefkm" },
        { 'X', "hjkm" },
        { 'Y', "hjl" },
        { 'Z', "adjk" },
        { '-', "gG" },
        { '+', "gGil" },
        { '/', "jk" },
        { '(', "jm" },
        { ')', "hk" },
        { '*', "ghijklmG" },
        { '_', "d" },
        { '=', "dgG" },
    };

    // Zeichen aus einzelnen Strichen und Punkten: je vier Zahlen sind Anfang und Ende. Schmale Satzzeichen stehen bei
    // x = .5, Akzente über dem Buchstaben. Die Zeichen über 0x300 sind die Akzente, in die Unicode Buchstaben zerlegt.
    static readonly Dictionary<char, float[]> holoMarks = new Dictionary<char, float[]>
    {
        { '.', new[] { .5f, .13f, .5f, .13f } },
        { ',', new[] { .53f, .13f, .42f, -.2f } },
        { ':', new[] { .5f, .45f, .5f, .45f, .5f, 1.2f, .5f, 1.2f } },
        { ';', new[] { .5f, 1.2f, .5f, 1.2f, .53f, .4f, .42f, .05f } },
        { '\'', new[] { .53f, 1.6f, .47f, 1.28f } },
        { '!', new[] { .5f, 1.6f, .5f, .6f, .5f, .13f, .5f, .13f } },
        { '\u0300', new[] { .32f, 2.12f, .6f, 1.88f } }, // Gravis
        { '\u0301', new[] { .4f, 1.88f, .68f, 2.12f } }, // Akut
        { '\u0302', new[] { .28f, 1.88f, .5f, 2.1f, .5f, 2.1f, .72f, 1.88f } }, // Zirkumflex
        { '\u0303', new[] { .24f, 1.9f, .42f, 2.05f, .42f, 2.05f, .58f, 1.93f, .58f, 1.93f, .76f, 2.08f } }, // Tilde
        { '\u0304', new[] { .28f, 1.98f, .72f, 1.98f } }, // Makron
        { '\u0306', new[] { .28f, 2.1f, .4f, 1.9f, .4f, 1.9f, .6f, 1.9f, .6f, 1.9f, .72f, 2.1f } }, // Breve
        { '\u0307', new[] { .5f, 1.99f, .5f, 1.99f } }, // Punkt
        { '\u0308', new[] { .29f, 1.99f, .29f, 1.99f, .71f, 1.99f, .71f, 1.99f } }, // Umlaut
        { '\u0309', new[] { .42f, 2.12f, .58f, 2.05f, .58f, 2.05f, .5f, 1.88f } }, // Haken
        { '\u030A', new[] { .42f, 1.94f, .58f, 1.94f, .58f, 1.94f, .58f, 2.1f, .58f, 2.1f, .42f, 2.1f, .42f, 2.1f, .42f, 1.94f } }, // Ring
        { '\u030B', new[] { .24f, 1.88f, .42f, 2.12f, .56f, 1.88f, .74f, 2.12f } }, // Doppelakut
        { '\u030C', new[] { .28f, 2.1f, .5f, 1.88f, .5f, 1.88f, .72f, 2.1f } }, // Hatschek
        { '\u031B', new[] { .88f, 1.7f, 1.02f, 1.95f } }, // Horn
        { '\u0323', new[] { .5f, -.22f, .5f, -.22f } }, // Punkt darunter
        { '\u0326', new[] { .54f, -.12f, .44f, -.36f } }, // Komma darunter
        { '\u0327', new[] { .52f, -.08f, .56f, -.25f, .56f, -.25f, .4f, -.34f } }, // Cedille
        { '\u0328', new[] { .68f, -.05f, .58f, -.26f, .58f, -.26f, .74f, -.34f } }, // Ogonek
        { '\u0335', new[] { .0f, .85f, .5f, .85f } }, // kurzer Querstrich wie in Đ
        { '\u0338', new[] { .2f, .15f, .8f, 1.55f } }, // langer Schrägstrich wie in Ø
    };

    // Buchstaben, die Unicode nicht in Grundbuchstabe und Akzent zerlegt
    static readonly Dictionary<char, string> holoSpelling = new Dictionary<char, string>
    {
        { 'ß', "SS" },
        { 'ẞ', "SS" },
        { 'Æ', "AE" },
        { 'Œ', "OE" },
        { 'Ø', "O\u0338" },
        { 'Đ', "D\u0335" },
        { 'Ð', "D\u0335" },
        { 'Ł', "L\u0338" },
        { 'Þ', "TH" },
        { 'ı', "I" },
        { 'Ə', "E" },
        { '’', "'" },
        { 'ʻ', "'" },
        { 'ʼ', "'" },
        { '‘', "'" },
        { '–', "-" },
        { '—', "-" },
        { '‐', "-" },
        { '‑', "-" },
        { '−', "-" },
    };

    // Feld eines Zeichens in Schrifteinheiten: Der Buchstabe reicht von 0 bis 1 und 0 bis HoloCap
    const float HoloCap = 1.7f,
        HoloLeft = -.2f,
        HoloRight = 1.2f,
        HoloBottom = -.55f,
        HoloTop = 2.35f,
        HoloOneGap = .38f, // leere linke Seite der 1, sonst liest sich "6910" wie "69 10"
        HoloStroke = .1f, // halbe Strichbreite
        HoloSpread = .2f; // so weit reicht der gespeicherte Abstand
    const int HoloTexels = 32, // Bildpunkte je Einheit
        HoloColumns = 10;

    Texture2D holoAtlas; // Abstandsbild aller Zeichen
    static Dictionary<char, int> holoIndex; // Platz jedes Zeichens in der Textur

    static readonly StringBuilder holoWork = new StringBuilder();

    static Dictionary<char, int> HoloIndex()
    {
        if (holoIndex != null)
            return holoIndex;
        holoIndex = new Dictionary<char, int>();
        foreach (char c in holoLetters.Keys)
            holoIndex[c] = holoIndex.Count;
        foreach (char c in holoMarks.Keys)
            holoIndex[c] = holoIndex.Count;
        return holoIndex;
    }

    /// <summary>Zerlegt einen Text in Zeichen, die die Schrift kennt. Unbekannte bleiben unverändert stehen.</summary>
    static string HoloSpell(string text)
    {
        holoWork.Clear();
        foreach (char c in text)
        {
            char big = char.ToUpperInvariant(c);
            if (holoSpelling.TryGetValue(c, out string spelled) || holoSpelling.TryGetValue(big, out spelled))
                holoWork.Append(spelled);
            else if (char.IsWhiteSpace(c))
                holoWork.Append(' ');
            else if (big < 128 || char.IsSurrogate(c))
                holoWork.Append(big);
            else
                holoWork.Append(big.ToString().Normalize(NormalizationForm.FormD));
        }
        return holoWork.ToString();
    }

    /// <summary>Die Schrift kann den ganzen Text darstellen.</summary>
    static bool HoloCovers(string text)
    {
        foreach (char c in HoloSpell(text))
            if (c != ' ' && !HoloIndex().ContainsKey(c))
                return false;
        return true;
    }

    /// <summary>Platz bis zum nächsten Zeichen. Akzente brauchen keinen.</summary>
    static float HoloAdvance(char c) =>
        c >= '\u0300' && c <= '\u036F' ? 0
        : c == '.' || c == ',' || c == ':' || c == ';' || c == '\'' || c == '!' ? .5f
        : c == ' ' ? .6f
        : c == '1' ? 1.18f - HoloOneGap
        : 1.18f;

    /// <summary>Breite eines schon zerlegten Textes in Schrifteinheiten.</summary>
    static float HoloWidth(string spelled)
    {
        float width = 0;
        foreach (char c in spelled)
            width += HoloAdvance(c);
        return Mathf.Max(0, width - .18f);
    }

    /// <summary>
    /// Hängt eine Zeile an ein Netz an, waagerecht um x = 0 zentriert, bottom ist die Grundlinie. unit ist die Größe
    /// einer Schrifteinheit in Metern. Unbekannte Zeichen bleiben leer.
    /// </summary>
    void HoloLine(string text, float bottom, float unit, Color32 color)
    {
        string spelled = HoloSpell(text);
        float pen = -HoloWidth(spelled) * .5f,
            last = pen; // Anfang des letzten Buchstabens, dorthin gehören seine Akzente
        int rows = HoloRows();
        foreach (char c in spelled)
        {
            float advance = HoloAdvance(c);
            if (HoloIndex().TryGetValue(c, out int index))
            {
                float left =
                    advance == 0 ? last
                    : c == '1' ? pen - HoloOneGap
                    : pen - (advance == .5f ? .25f : 0);
                int first = holoPoints.Count;
                for (int k = 0; k < 4; k++)
                {
                    float u = k == 1 || k == 2 ? 1 : 0,
                        v = k > 1 ? 1 : 0;
                    float gx = Mathf.Lerp(HoloLeft, HoloRight, u),
                        gy = Mathf.Lerp(HoloBottom, HoloTop, v);
                    // leicht nach rechts geneigt
                    holoPoints.Add(
                        new Vector3((left + gx + .09f * (gy - .85f)) * unit, bottom + gy * unit, 0)
                    );
                    holoUvs.Add(
                        new Vector2(
                            (index % HoloColumns + u) / HoloColumns,
                            (index / HoloColumns + v) / rows
                        )
                    );
                    holoColors.Add(color);
                }
                foreach (int corner in quadCorners)
                    holoTriangles.Add(first + corner);
            }
            if (advance > 0)
                last = pen;
            pen += advance;
        }
    }

    static readonly int[] quadCorners = { 0, 2, 1, 0, 3, 2 };
    readonly List<Vector3> holoPoints = new List<Vector3>(); // Arbeitslisten für HoloLine
    readonly List<Vector2> holoUvs = new List<Vector2>();
    readonly List<Color32> holoColors = new List<Color32>();
    readonly List<int> holoTriangles = new List<int>();

    static int HoloRows() => (HoloIndex().Count + HoloColumns - 1) / HoloColumns;

    /// <summary>Zeichnet alle Zeichen einmal in die Textur.</summary>
    void BuildHoloAtlas()
    {
        int wide = Mathf.RoundToInt((HoloRight - HoloLeft) * HoloTexels),
            high = Mathf.RoundToInt((HoloTop - HoloBottom) * HoloTexels),
            width = wide * HoloColumns,
            height = high * HoloRows();
        var pixels = new byte[width * height];
        foreach (KeyValuePair<char, int> entry in HoloIndex())
        {
            int left = entry.Value % HoloColumns * wide,
                bottom = entry.Value / HoloColumns * high;
            bool letter = holoLetters.TryGetValue(entry.Key, out string parts);
            float[] lines = letter ? null : holoMarks[entry.Key];
            for (int row = 0; row < high; row++)
            for (int column = 0; column < wide; column++)
            {
                var p = new Vector2(
                    HoloLeft + (column + .5f) / HoloTexels,
                    HoloBottom + (row + .5f) / HoloTexels
                );
                float away = 9;
                if (letter)
                    foreach (char part in parts)
                        away = Mathf.Min(away, SegmentAway(p, part));
                else
                    for (int i = 0; i < lines.Length; i += 4)
                        away = Mathf.Min(
                            away,
                            StrokeAway(
                                p,
                                new Vector2(lines[i], lines[i + 1]),
                                new Vector2(lines[i + 2], lines[i + 3])
                            )
                        );
                pixels[(bottom + row) * width + left + column] = (byte)(
                    255 * Mathf.Clamp01(.5f - away / (2 * HoloSpread))
                );
            }
        }
        holoAtlas = new Texture2D(width, height, TextureFormat.R8, false, true)
        {
            name = "Hologram digits",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
        holoAtlas.LoadRawTextureData(pixels);
        holoAtlas.Apply(false, true);
    }

    /// <summary>Abstand eines Punktes zu einem Leuchtsegment, innen negativ. Die Enden laufen spitz zu.</summary>
    static float SegmentAway(Vector2 p, char part)
    {
        const float l = .1f,
            r = .9f,
            c = .5f,
            b = .1f,
            m = .85f,
            t = 1.6f;
        Vector2 from,
            to;
        switch (part)
        {
            case 'a':
                (from, to) = (new Vector2(l, t), new Vector2(r, t));
                break;
            case 'b':
                (from, to) = (new Vector2(r, m), new Vector2(r, t));
                break;
            case 'c':
                (from, to) = (new Vector2(r, b), new Vector2(r, m));
                break;
            case 'd':
                (from, to) = (new Vector2(l, b), new Vector2(r, b));
                break;
            case 'e':
                (from, to) = (new Vector2(l, b), new Vector2(l, m));
                break;
            case 'f':
                (from, to) = (new Vector2(l, m), new Vector2(l, t));
                break;
            case 'g':
                (from, to) = (new Vector2(l, m), new Vector2(c, m));
                break;
            case 'G':
                (from, to) = (new Vector2(c, m), new Vector2(r, m));
                break;
            case 'i':
                (from, to) = (new Vector2(c, m), new Vector2(c, t));
                break;
            case 'l':
                (from, to) = (new Vector2(c, b), new Vector2(c, m));
                break;
            case 'h':
                (from, to) = (new Vector2(l, t), new Vector2(c, m));
                break;
            case 'j':
                (from, to) = (new Vector2(r, t), new Vector2(c, m));
                break;
            case 'k':
                (from, to) = (new Vector2(l, b), new Vector2(c, m));
                break;
            default:
                (from, to) = (new Vector2(r, b), new Vector2(c, m));
                break;
        }
        Vector2 way = to - from;
        float half = way.magnitude * .5f - .018f; // schmale Fuge zwischen den Segmenten
        way.Normalize();
        Vector2 q = p - (from + to) * .5f;
        float along = Mathf.Abs(Vector2.Dot(q, way)),
            across = Mathf.Abs(q.x * way.y - q.y * way.x);
        return Mathf.Max(across - HoloStroke, (along + across - half) * .7071f);
    }

    /// <summary>Abstand zu einem Strich mit runden Enden. Anfang gleich Ende ergibt einen Punkt.</summary>
    static float StrokeAway(Vector2 p, Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        float k = way.sqrMagnitude < 1e-6f
            ? 0
            : Mathf.Clamp01(Vector2.Dot(p - from, way) / way.sqrMagnitude);
        return (p - from - way * k).magnitude - (way == Vector2.zero ? HoloStroke * 1.35f : HoloStroke);
    }
}
