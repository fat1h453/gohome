using System.Collections.Generic;
using UnityEngine;

// Bodenplatten: Die Modelle aus Blender/world_land.py enthalten nur Farbe und Relief über dem Gelände. Hier kommt die
// Höhe H() darunter, dazu Ufer- und Felsfarben, die von der Lage der Teiche im Seed abhängen. Laufen und Kollision
// rechnen weiter allein mit H(). Regler: Debug-Menü, Seite World Models.
public sealed partial class Fernlicht
{
    const int LandGrid = 33; // Punkte je Kante, sie stehen im Modell zuerst

    /// <summary>Unveränderte Fassung einer Platte samt Geländehöhe dieser Welt.</summary>
    class LandForm
    {
        public Vector3[] points; // y = Relief über dem Gelände
        public Color32[] colors;
        public float[] ground; // H() je Punkt
        public float[] slope; // Gefälle je Punkt
    }

    readonly Dictionary<string, LandForm> landForms = new Dictionary<string, LandForm>();
    Vector4 landLook = new Vector4(float.NaN, 0, 0, 0); // zuletzt verwendete Regler

    // Ufer, Felswand hell und dunkel je Biom
    static readonly Color[] shoreTone =
    {
        new Color(.63f, .55f, .41f),
        new Color(.60f, .40f, .27f),
        new Color(.72f, .47f, .32f),
        new Color(.55f, .71f, .83f),
        new Color(.66f, .64f, .49f),
    };
    static readonly Color[] cliffLight =
    {
        new Color(.45f, .49f, .45f),
        new Color(.56f, .41f, .35f),
        new Color(.80f, .50f, .33f),
        new Color(.62f, .74f, .87f),
        new Color(.40f, .53f, .54f),
    };
    static readonly Color[] cliffDark =
    {
        new Color(.29f, .34f, .36f),
        new Color(.38f, .27f, .27f),
        new Color(.55f, .31f, .26f),
        new Color(.42f, .56f, .74f),
        new Color(.25f, .37f, .41f),
    };

    Vector4 LandSettings => new Vector4(cfg.landRelief, cfg.landShore, cfg.landShoreHigh, cfg.landCliff);

    /// <summary>Legt alle Platten auf das Gelände der neuen Welt.</summary>
    void ShapeLand()
    {
        foreach (Thing land in lands)
        {
            Mesh tile = meshes[land.id];
            if (!landForms.TryGetValue(land.id, out LandForm form))
                landForms[land.id] = form = new LandForm { points = tile.vertices, colors = tile.colors32 };
            int zone = (int)land.r;
            form.ground = new float[form.points.Length];
            form.slope = new float[form.points.Length];
            for (int i = 0; i < form.points.Length; i++)
            {
                Vector3 p = form.points[i];
                form.ground[i] = H(RX(zone, p.x, p.z), RZ(zone, p.x, p.z));
            }
            for (int j = 0; j < LandGrid; j++)
            for (int i = 0; i < LandGrid; i++)
            {
                float Rise(int a, int b, int c, int d) =>
                    Abs(form.ground[c * LandGrid + d] - form.ground[a * LandGrid + b])
                    / Max(.1f, Dist(form.points[c * LandGrid + d].x - form.points[a * LandGrid + b].x, form.points[c * LandGrid + d].z - form.points[a * LandGrid + b].z));
                form.slope[j * LandGrid + i] = Max(
                    Rise(j, Mathf.Max(0, i - 1), j, Mathf.Min(LandGrid - 1, i + 1)),
                    Rise(Mathf.Max(0, j - 1), i, Mathf.Min(LandGrid - 1, j + 1), i)
                );
            }
        }
        PaintLand();
    }

    /// <summary>Übernimmt Relief und Farben der Regler in die Modelle.</summary>
    void PaintLand()
    {
        landLook = LandSettings;
        foreach (Thing land in lands)
        {
            LandForm form = landForms[land.id];
            int zone = (int)land.r;
            var points = (Vector3[])form.points.Clone();
            var colors = (Color32[])form.colors.Clone();
            for (int i = 0; i < points.Length; i++)
            {
                float ground = form.ground[i],
                    steep = Sat((form.slope[i] - .75f) * 1.6f);
                // An Steilhängen würden aufgesetzte Kleinteile zu Zacken
                points[i].y = ground + points[i].y * cfg.landRelief * (1 - steep);
                Color c = colors[i];
                float shore = Smooth01(Sat((cfg.landShoreHigh - ground) / .55f)) * cfg.landShore;
                c = Color.Lerp(c, shoreTone[zone], shore * .85f);
                c = Color.Lerp(c, shoreTone[zone] * .55f, Sat((-1 - ground) * 1.3f) * cfg.landShore); // unter Wasser
                if (steep > 0)
                {
                    float band = .5f + .5f * Sin(ground * .85f + .5f * Sin(points[i].x * .11f + points[i].z * .09f));
                    c = Color.Lerp(c, Color.Lerp(cliffDark[zone], cliffLight[zone], band), steep * cfg.landCliff);
                }
                c.a = 1;
                colors[i] = c;
            }
            Mesh tile = meshes[land.id];
            tile.vertices = points;
            tile.colors32 = colors;
            tile.RecalculateBounds();
        }
    }

    /// <summary>
    /// Größenregler der Weltmodelle: 0 Bäume, 1 Sträucher und Blumen, 2 Gras, 3 Steine und Kristalle, -1 keiner. Sie
    /// ändern nur das Bild. Hindernisse behalten ihre Maße, deshalb sind die Bereiche im Menü eng.
    /// </summary>
    static int ModelGroup(string id) =>
        id.StartsWith("canopy", System.StringComparison.Ordinal)
        || id.StartsWith("palm", System.StringComparison.Ordinal)
        || id.StartsWith("pine", System.StringComparison.Ordinal)
        || id.StartsWith("plantain", System.StringComparison.Ordinal)
            ? 0
        : id.StartsWith("grass", System.StringComparison.Ordinal) ? 2
        : id.StartsWith("fern", System.StringComparison.Ordinal)
        || id.StartsWith("bloom", System.StringComparison.Ordinal)
        || id.StartsWith("lily", System.StringComparison.Ordinal)
        || id.StartsWith("cactus", System.StringComparison.Ordinal)
            ? 1
        : id.TrimEnd('~') is "rock" or "ice" or "spire" ? 3
        : -1;

    float ModelSize(int group) =>
        group == 0 ? cfg.treeSize
        : group == 1 ? cfg.shrubSize
        : group == 2 ? cfg.grassSize
        : group == 3 ? cfg.stoneSize
        : 1;

    /// <summary>Lage eines Weltobjekts samt Größenregler.</summary>
    Matrix4x4 Sized(Batch batch, Matrix4x4 at)
    {
        float size = ModelSize(batch.group);
        if (size == 1)
            return at;
        for (int column = 0; column < 3; column++)
            at.SetColumn(column, at.GetColumn(column) * size);
        return at;
    }

    readonly Dictionary<string, string> decorFar = new Dictionary<string, string>();

    /// <summary>Name des Fernmodells einer Dekoration oder null.</summary>
    string DecorFar(string id)
    {
        if (!decorFar.TryGetValue(id, out string far))
            decorFar[id] = far = meshes.ContainsKey(id + "~") ? id + "~" : null;
        return far;
    }

    /// <summary>Feste Dekoration behält ihre Größe, weil Hindernisse und Lichter daran hängen.</summary>
    float DecorSize(string id) =>
        id is "fernGlow" or "fernReed" or "mushrooms" or "leafPile" or "branchPile" or "snowDrift" ? cfg.decorSize : 1;

    /// <summary>Reagiert auf geänderte Regler, sonst kostet es nichts.</summary>
    void UpdateLand()
    {
        if (landForms.Count > 0 && landLook != LandSettings)
            PaintLand();
    }
}
