using System.Collections.Generic;
using UnityEngine;

// Schrift in der Spielwelt: setzt einen Text einmalig aus den Buchstabenmodellen glyph… (Blender/build_hub.py) zu einem
// Netz zusammen. Sichtbar von +z, die Zeile läuft für den Betrachter von links nach rechts. Zeichen < > ^ sind Pfeile.
public sealed partial class Fernlicht
{
    const float GlyphGap = .14f,
        GlyphSpace = .4f;

    readonly Dictionary<string, float> signWidths = new Dictionary<string, float>(); // Breite bei 1 m Schrifthöhe

    static string GlyphOf(char c) =>
        c switch
        {
            '<' => "glyphLeft",
            '>' => "glyphRight",
            '^' => "glyphUp",
            '-' => "glyphDash",
            '.' => "glyphDot",
            '!' => "glyphBang",
            _ => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' ? "glyph" + c : null,
        };

    /// <summary>Netz zu einer Zeile, mittig um x = 0. Liefert den Modellnamen oder null, wenn nichts zu sehen wäre.</summary>
    string SignLine(string line)
    {
        line = line.Trim().ToUpperInvariant();
        string key = "sign:" + line;
        if (meshes.ContainsKey(key))
            return key;
        var points = new List<Vector3>();
        var colors = new List<Color32>();
        var faces = new List<int>();
        float at = 0;
        foreach (char c in line)
        {
            string id = GlyphOf(c);
            if (id == null || !meshes.TryGetValue(id, out Mesh glyph))
            {
                at += GlyphSpace;
                continue;
            }
            int first = points.Count;
            foreach (Vector3 p in glyph.vertices)
                points.Add(new Vector3(p.x - at, p.y, p.z));
            colors.AddRange(glyph.colors32);
            foreach (int i in glyph.triangles)
                faces.Add(first + i);
            at += -glyph.bounds.min.x + GlyphGap;
        }
        if (points.Count == 0)
            return null;
        float wide = at - GlyphGap;
        for (int i = 0; i < points.Count; i++)
            points[i] += new Vector3(.5f * wide, 0, 0);
        var mesh = new Mesh { name = key };
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.UploadMeshData(false);
        meshes[key] = mesh;
        signWidths[key] = wide;
        return key;
    }

    readonly Dictionary<string, string[]> signLines = new Dictionary<string, string[]>();

    /// <summary>Ein oder zwei Zeilen: geteilt wird am Leerzeichen, das die kürzere längste Zeile ergibt.</summary>
    string[] SignSplit(string text, bool two)
    {
        string key = (two ? "2" : "1") + text;
        if (signLines.TryGetValue(key, out string[] lines))
            return lines;
        lines = new[] { text };
        int best = text.Length;
        for (int i = 1; two && i < text.Length - 1; i++)
            if (text[i] == ' ' && Mathf.Max(i, text.Length - i - 1) < best)
            {
                best = Mathf.Max(i, text.Length - i - 1);
                lines = new[] { text[..i], text[(i + 1)..] };
            }
        return signLines[key] = lines;
    }

    /// <summary>Schreibt auf eine Tafel. at: Mitte der Tafel, Schauseite +z, wide und high: Platz in Metern.</summary>
    void SignText(string text, Matrix4x4 at, float wide, float high, float size)
    {
        if (Blank(text) || size <= 0)
            return;
        if (Wordless)
        {
            string key = text.Trim(' ','<','>','^');
            float scale = high * Mathf.Min(1,size);
            Matrix4x4 origin = at * Matrix4x4.Scale(new Vector3(scale,scale,scale));
            void Mark(string id,float a,float b,float w,float h,float roll=0) =>
                Piece(id,origin * Matrix4x4.TRS(new Vector3(a,b,.055f),Quaternion.Euler(0,0,roll),new Vector3(w,h,.055f)));
            if (text.Contains("<") || text.Contains(">") || text.Contains("^"))
            {
                float turn = text.Contains("<")?90:text.Contains(">")?-90:0;
                for(int s=-1;s<=1;s+=2)
                {
                    float t = turn*Mathf.Deg2Rad;
                    Mark("raceMint",1+s*.15f*Cos(t),s*.15f*Sin(t),.13f,.54f,turn+s*42);
                }
            }
            if(key==Txt("sign.arena"))
            {
                for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                    Mark((i+j)%2==0?"raceWhite":"raceDark",i*.24f-.48f,j*.24f-.24f,.24f,.24f);
            }
            else if(key==Txt("sign.palace"))
                Piece("vipCrown",origin*Matrix4x4.Translate(new Vector3(0,-.3f,.14f)));
            else if(key==Txt("sign.airport"))
            {
                Mark("raceWhite",0,0,.14f,.94f);
                Mark("raceWhite",0,.1f,1.15f,.14f);
                Mark("raceWhite",0,-.34f,.48f,.12f);
            }
            else if(key==Txt("sign.lift") || key==Txt("sign.clean"))
                Piece("vipHeart",origin*Matrix4x4.Translate(new Vector3(0,0,.06f))*Matrix4x4.Scale(Vector3.one*.76f));
            else if(key==Txt("sign.photo"))
            {
                Mark("raceGold",0,0,1.2f,.7f);
                Mark("raceGold",.25f,.37f,.33f,.2f);
                Piece("vipLamp",origin*Matrix4x4.Translate(new Vector3(0,0,.13f))*Matrix4x4.Scale(Vector3.one*.53f));
            }
            else if(key==Txt("sign.coffee"))
            {
                Mark("raceWhite",0,-.1f,.68f,.55f);Mark("raceGold",-.4f,0,.23f,.23f);
                Mark("raceWhite",0,-.39f,1,.08f);
                for(int i=-1;i<=1;i++)Mark("raceGold",i*.19f,.32f,.06f,.23f,-14);
            }
            else if(key==Txt("sign.hats"))
            {
                Mark("raceGold",0,.08f,.65f,.58f);Mark("raceGold",0,-.24f,1.4f,.12f);
            }
            else if(key==Txt("sign.fuel"))
            {
                Mark("raceRed",0,-.06f,.84f,.72f);Mark("raceWhite",.22f,.33f,.25f,.2f);
                Mark("raceGold",0,0,.14f,.55f,30);
            }
            else if(key==Txt("sign.lock"))
            {
                Mark("raceGold",0,-.13f,.8f,.55f);
                Mark("raceWhite",0,.25f,.48f,.33f);
            }
            else
            {
                Mark("raceWhite",0,0,1.05f,.24f); Mark("raceWhite",0,0,.24f,.9f);
            }
            return;
        }
        string[] lines = SignSplit(text, wide < 4 * high && text.IndexOfAny(SignArrows) < 0);
        float row = high / lines.Length,
            tall = .82f * row;
        foreach (string line in lines)
            if (SignLine(line) is string key)
                tall = Min(tall, wide / signWidths[key]);
        tall *= size;
        for (int i = 0; i < lines.Length; i++)
            if (SignLine(lines[i]) is string id)
                CoatPiece(ref signCoat, ref signFill, cfg.signTextLight, id,
                    at * Matrix4x4.TRS(new Vector3(0, .5f * high - (i + .5f) * row - .5f * tall, 0), Quaternion.identity, Vector3.one * tall));
    }

    static readonly char[] SignArrows = { '<', '>', '^' };
    int signCoat = -1;
    float signFill = -1;

    /// <summary>Zeichnet ein Modell mit eigener Mindesthelligkeit, unabhängig vom Tageslicht.</summary>
    void CoatPiece(ref int coat, ref float fill, float want, string id, Matrix4x4 pose)
    {
        if (coat < 0)
            coat = LitMaterial(want);
        if (fill != want)
            materials[coat].SetFloat("_Fill", fill = want);
        creatureRendering = true;
        creatureMaterial = coat;
        Piece(id, pose);
        EndBright();
    }
}
