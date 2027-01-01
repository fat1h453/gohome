using UnityEngine;

// Spiegel und Blicke: Überall in der Stadt stehen Spiegel, vor denen sich die Luxuswagen verliebt betrachten
// (Anfahrt und Abfahrt in Fernlicht.CarErrands.cs). Kommt das Motorrad nahe, lachen sie es aus oder staunen,
// was so ein Schrotthaufen hier verloren hat. Modelle cityMirror und askMark: Blender/build_planet.py.
// Regler: Debug-Seiten "Car Life" und "Snobs". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float mirrorRate = 60; // Bilder je Sekunde
        public float mirrorSharp = 30; // m, dahinter das einfache Modell im Spiegel
        public float mirrorRange = 12; // m, so weit davor wird gespiegelt
        public float mirrorMost = 3; // Spiegel mit Bild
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
        if (onDeck || !InRichTown || cfg.stareNear <= 0 || !Luxury(model) || Dist(at.x - x, at.z - z) > cfg.stareNear)
            return -1;
        if (Album && PhotoSnub(seed)>0) return StareSnub;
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

    // Was die Spiegel gerade zeigen: je Spiegel der nächste Wagen davor (-1 = keiner), seitlicher Versatz und Abstand
    readonly int[] mirrorCar = new int[8];
    readonly Vector2[] mirrorPlace = new Vector2[8];
    float mirrorNext;

    static Vector3 MirrorFront(int i) => Quaternion.Euler(0, MirrorTurn(i), 0) * Vector3.forward;

    /// <summary>Sucht je Spiegel den nächsten Wagen davor, mit der eingestellten Spiegel-Bildrate.</summary>
    void LookIntoMirrors(Vector3 floor)
    {
        float step = 1 / Max(1, cfg.mirrorRate);
        if (clock < mirrorNext && clock > mirrorNext - step - .1f)
            return;
        mirrorNext = clock + step - .004f;
        for (int i = 0; i < MirrorSpots.Length; i++)
        {
            Vector3 at = MirrorWorld(i, floor),
                front = MirrorFront(i),
                right = Vector3.Cross(Vector3.up, front);
            mirrorCar[i] = -1;
            float best = cfg.mirrorRange;
            for (int k = 0; k < ErrandCount; k++)
            {
                Vector3 way = ErrandWorld(errands[k].at) - at;
                float deep = Vector3.Dot(way, front),
                    along = Vector3.Dot(way, right);
                if (deep <= 0 || deep >= best || Abs(along) > 4)
                    continue;
                best = deep;
                mirrorCar[i] = k;
                mirrorPlace[i] = new Vector2(along, deep);
            }
        }
    }

    /// <summary>Ist dieser Spiegel unter den nächsten an der Kamera, die ein Bild zeigen?</summary>
    bool MirrorLive(int i, Vector3 floor)
    {
        float mine = (MirrorWorld(i, floor) - new Vector3(cx, cy, cz)).sqrMagnitude;
        int nearer = 0;
        for (int j = 0; j < MirrorSpots.Length; j++)
            if (j != i && mirrorCar[j] >= 0 && (MirrorWorld(j, floor) - new Vector3(cx, cy, cz)).sqrMagnitude < mine)
                nearer++;
        return nearer < Whole(cfg.mirrorMost);
    }

    /// <summary>Die Spiegel, darin das flach gedrückte Spiegelbild des Wagens davor, er steht oder fährt vorbei.</summary>
    void DrawMirrors(Vector3 floor)
    {
        LookIntoMirrors(floor);
        for (int i = 0; i < MirrorSpots.Length; i++)
        {
            Vector3 at = MirrorWorld(i, floor);
            if (!InView(at.x, at.z, 5))
                continue;
            float turn = MirrorTurn(i);
            CityPiece("cityMirror", floor, MirrorSide * MirrorSpots[i].x, MirrorSpots[i].y, 0, turn);
            int k = mirrorCar[i];
            if (k < 0 || k >= ErrandCount || !MirrorLive(i, floor))
                continue;
            Errand e = errands[k];
            Vector3 front = MirrorFront(i),
                right = Vector3.Cross(Vector3.up, front),
                image = at + front * .08f + Vector3.up * (.4f * CityScale) + right * Mathf.Clamp(mirrorPlace[i].x * .35f, -1, 1);
            bool poses = e.goal == GoalMirror + i && e.phase == 2;
            float hop = 0,
                nose = 0,
                roll = 0,
                // Weiter weg wirkt das Bild kleiner, beim Posieren davor voll
                near = poses ? 1 : Lerp(1, .45f, Sat(mirrorPlace[i].y / Max(1, cfg.mirrorRange)));
            if (poses)
                (_, hop, nose, roll) = AdmireSelf(e, floor, image, 400 + k);
            bool coarse = Dist(at.x - cx, at.z - cz) > cfg.mirrorSharp;
            if (cfg.glassOn < .5f)
                DrawLiveCar(e.model, image, turn, 1, 400 + k, ErrandWorld(e.at) + Vector3.up, hop * .5f, nose, Min(cfg.vehicleScale, CityScale) * .9f * near, -roll, .025f, coarse);
            if (!poses)
                continue;
            // Herzklopfen: rosa Funken steigen auf
            for (int h = 0; h < 3; h++)
            {
                float t = Mathf.Repeat(clock * .6f + h / 3f, 1);
                DrawGlow(ErrandWorld(e.at) + new Vector3(.4f * (h - 1), 2 + 1.4f * t, 0), .35f, .7f * Sin(t * Mathf.PI), new Color(1, .35f, .6f));
            }
        }
    }
}
