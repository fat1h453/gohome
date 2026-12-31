using UnityEngine;

// Spiegel und Blicke: Überall in der Stadt stehen Spiegel, vor denen sich die Luxuswagen verliebt betrachten
// (Anfahrt und Abfahrt in Fernlicht.CarErrands.cs). Kommt das Motorrad nahe, lachen sie es aus oder staunen,
// was so ein Schrotthaufen hier verloren hat. Modelle cityMirror und askMark: Blender/build_planet.py.
// Regler: Debug-Seiten "Car Life" und "Snobs". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float mirrorHop = .22f; // m
        public float stareNear = 14; // m
        public float stareBeat = 5; // s je Laune
        public float stareChuckle = .16f; // m
        public float stareEyes = 1.3f; // Augen beim Staunen
        public float stareMark = 1.6f; // Größe des Fragezeichens
    }

    const int StareSnub = 0, StareMock = 1, StareWonder = 2;

    /// <summary>Laune eines Luxuswagens gegenüber dem Motorrad, -1 = er bemerkt es nicht.</summary>
    int Stare(string model, Vector3 at, int seed)
    {
        if (!InRichTown || cfg.stareNear <= 0 || !Luxury(model) || Dist(at.x - x, at.z - z) > cfg.stareNear)
            return -1;
        return (seed + Whole(clock / Max(1, cfg.stareBeat) + Scatter(seed + 3))) % 3;
    }

    Vector3 MirrorWorld(int i, Vector3 floor) => floor + CitySpot(MirrorSide * MirrorSpots[i].x, MirrorSpots[i].y);

    static float MirrorTurn(int i) => MirrorSpots[i].x > 0 ? -90 : 90;

    /// <summary>Verliebtes Posieren: Blick auf das eigene Bild, Hüpfer, gereckte Front, Seitenblick von links und rechts.</summary>
    (Vector3 look, float hop, float nose, float roll) AdmireSelf(Errand e, Vector3 floor, Vector3 at, int seed)
    {
        float beat = clock * 2.4f + seed;
        Vector3 look = MirrorWorld(e.goal - GoalMirror, floor) + Vector3.up * (1.1f * CityScale);
        float hop = mild ? 0 : cfg.mirrorHop * Max(0, Sin(beat * 2)) * Sat(Sin(beat * .5f));
        return (look, hop, 5 + 3 * Sin(beat * .7f), 6 * Sin(beat));
    }

    /// <summary>Die Spiegel, darin das flach gedrückte Spiegelbild jedes Wagens, der davor steht.</summary>
    void DrawMirrors(Vector3 floor)
    {
        for (int i = 0; i < MirrorSpots.Length; i++)
        {
            Vector3 at = MirrorWorld(i, floor);
            if (!InView(at.x, at.z, 5))
                continue;
            float turn = MirrorTurn(i);
            CityPiece("cityMirror", floor, MirrorSide * MirrorSpots[i].x, MirrorSpots[i].y, 0, turn);
            for (int k = 0; k < ErrandCount; k++)
            {
                Errand e = errands[k];
                if (e.goal != GoalMirror + i || e.phase != 2)
                    continue;
                Vector3 front = Quaternion.Euler(0, turn, 0) * Vector3.forward,
                    image = at + front * .08f + Vector3.up * (.4f * CityScale);
                var (_, hop, nose, roll) = AdmireSelf(e, floor, image, 400 + k);
                DrawLiveCar(e.model, image, turn, 1, 400 + k, ErrandWorld(e.at) + Vector3.up, hop * .5f, nose, Min(cfg.vehicleScale, CityScale) * .9f, -roll, .025f);
                // Herzklopfen: rosa Funken steigen auf
                for (int h = 0; h < 3; h++)
                {
                    float t = Mathf.Repeat(clock * .6f + h / 3f, 1);
                    DrawGlow(ErrandWorld(e.at) + new Vector3(.4f * (h - 1), 2 + 1.4f * t, 0), .35f, .7f * Sin(t * Mathf.PI), new Color(1, .35f, .6f));
                }
            }
        }
    }
}
