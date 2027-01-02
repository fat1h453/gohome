using UnityEngine;

// Siegerehrung und Luxuswäsche. Szene 1: Podest, Pokal, Moderator, Drohnen. Szene 2: Bürstenwagen schrubben, der
// Feuerwehrwagen spritzt, Damen polieren, Kinder holen Autogramme. "Benutzen" überspringt je eine Szene.
// Alles läuft nach Zeit, nichts wartet auf Texte. Modelle: Blender/build_ceremony.py. Regler: Debug-Seite "Palace".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float stepBrush = 3f, stepWater = 3.5f, stepPolish = 3f, stepSign = 2.5f; // s
        public float waterAmount = 1f, foamAmount = 1f;
        public float washHelpers = 3, washKids = 3;
        public float washBrushVolume = .5f, washKidVolume = .6f;
    }

    float WashSeconds => cfg.stepBrush + cfg.stepWater + cfg.stepPolish + cfg.stepSign;
    int washStep; // zuletzt angestimmter Schritt, damit jeder Klang einmal ertönt

    /// <summary>0 = Ehrung, 1 = Bürsten, 2 = Wasser, 3 = Polieren, 4 = Autogramme.</summary>
    int CeremonyStep
    {
        get
        {
            float t = raceCeremony - cfg.awardTime;
            if (t < 0) return 0;
            if ((t -= cfg.stepBrush) < 0) return 1;
            if ((t -= cfg.stepWater) < 0) return 2;
            return t < cfg.stepPolish ? 3 : 4;
        }
    }

    void SoundStep()
    {
        int step = CeremonyStep;
        if (step == washStep) return;
        washStep = step;
        if (step == 1) { BikeSound("botServo", cfg.washBrushVolume); Remark("vip.wash", cfg.stepBrush); }
        else if (step == 2) BikeSound("champFizz", cfg.vipWater);
        else if (step == 3) BikeSound("botServo", cfg.washBrushVolume);
        else if (step == 4) BikeSound("carGiggle", cfg.washKidVolume);
    }

    void ReplayCeremony()
    {
        if (bike != Bike.City || raceCeremony >= 0) return;
        if (backInYard) backInYard = leftBehind = false;
        champion = false;
        BeginAwards();
    }

    void DrawCeremony(Vector3 floor)
    {
        float t = raceCeremony;
        if (t < 1) return;
        (float a, float c) = (AwardSpot.x, AwardSpot.y);
        Vector3 at = floor + bikeAt, centre = floor + CitySpot(a, c);
        int step = CeremonyStep;
        float local = t - cfg.awardTime;

        CityPiece("vipPodium", floor, a, c, 0, clock * 6);
        float salute = Sin(Mathf.PI * Sat(t / Max(.1f, cfg.awardTime)));
        float trophyY = .65f + (mild ? .45f : 1.65f) * salute;
        CityPiece("trophy", floor, a + 1.6f, c, trophyY, mild ? 0 : clock * 60, .65f + .35f * salute);
        if (step == 0 && cfg.awardBurst > 0)
        {
            DrawGlow(floor + CitySpot(a + 1.6f, c, trophyY + .65f), 3, salute * cfg.awardBurst, new Color(1, .72f, .22f));
            int bits = Whole(120 * cfg.showConfetti * cfg.awardBurst * (mild ? .3f : 1));
            for (int i = 0; i < bits; i++)
            {
                float u = Mathf.Repeat(t * (mild ? .18f : .45f) + Scatter(i), 1);
                Vector3 p = centre + new Vector3((i % 2 == 0 ? 1 : -1) * (4 - 3 * u * Scatter(i + 11)),
                    .4f + 4 * u * (1 - u) * (3 + 3 * Scatter(i + 31)), 4 * Jitter(i + 23));
                Matrix4x4 piece = Matrix4x4.TRS(p, Quaternion.Euler(360 * u, i * 57, 180 * u), Vector3.one * salute);
                if (!StackUp(ConfettiBits[i % 4], piece)) StackUp("confetti", piece);
            }
        }
        CityPiece("raceHost", floor, a - 3.6f, c + 2.4f, 0, 125);
        for (int i = 0; i < 3; i++)
        {
            float turn = clock * .5f + i * Mathf.PI * 2 / 3;
            Vector3 p = centre + new Vector3(5 * Sin(turn), 3.2f + .3f * Sin(clock * 2 + i), 5 * Cos(turn));
            ExtraPiece("camDrone", p, Quaternion.Euler(0, turn * Mathf.Rad2Deg + 180, 0), Vector3.one * .8f);
        }

        if (step == 0) // Publikum auf beiden Seiten jubelt mit Herzen
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                Vector3 p = floor + CitySpot(a + side * 6f, c - 5 + i / 2 * 4);
                DrawLiveCar(i % 2 == 0 ? "ladyBelle" : "ladyMini", p, -90 * side, 1, 8600 + i, at, Abs(Sin(clock * 4 + i)) * .7f);
                ExtraPiece("vipHeart", p + Vector3.up * (2.6f + .4f * Sin(clock * 4 + i)), Quaternion.identity, Vector3.one * .55f);
            }

        int helpers = Whole(cfg.washHelpers);
        if (step == 1) // Bürstenwagen stehen ringsum, die Walzen drehen sich vor ihrer Nase
            for (int i = 0; i < helpers; i++)
            {
                float turn = i * Mathf.PI * 2 / helpers + .35f * Sin(clock * 1.3f);
                Vector3 outward = new Vector3(Sin(turn), 0, Cos(turn));
                DrawLiveCar(RichCars[i % 3], centre + outward * 4.2f, turn * Mathf.Rad2Deg + 180, 1, 8620 + i, at, .06f * Abs(Sin(clock * 9 + i)), 0, .6f);
                ExtraPiece("washBrush", centre + outward * 2.6f + Vector3.up * .7f, Quaternion.Euler(0, clock * 420, 0), Vector3.one * .45f);
            }
        if (step == 2) // Feuerwehrwagen mit hohem Strahl
        {
            Vector3 truck = centre + new Vector3(-8, 0, 0);
            ExtraPiece("fireTruck", truck, Quaternion.Euler(0, 90, 0), Vector3.one);
            Vector3 nozzle = truck + new Vector3(1.6f, 3f, 0), aim = at + Vector3.up * .6f;
            int drops = Whole(150 * cfg.waterAmount * (liteGraphics ? .6f : 1));
            for (int i = 0; i < drops; i++)
            {
                float k = Mathf.Repeat(i / (float)drops + clock * 1.4f, 1);
                Vector3 p = Vector3.Lerp(nozzle, aim, k) + Vector3.up * (2.4f * k * (1 - k));
                p += new Vector3(Sin(i * 7.1f), Sin(i * 3.3f), Cos(i * 5.7f)) * (.08f + .5f * k * k);
                ExtraPiece("foam", p, Quaternion.identity, new Vector3(.16f, .3f, .16f) * (1 + .8f * k)); // helle Perlen als Wasser
            }
        }
        if (step == 1 || step == 2)
        {
            int puffs = Whole(40 * cfg.foamAmount);
            for (int i = 0; i < puffs; i++)
            {
                float k = Mathf.Repeat(i * .173f + clock * .5f, 1);
                Vector3 p = at + new Vector3(Sin(i * 2.4f) * (.4f + .6f * k), 1.1f - 1.3f * k, Cos(i * 2.4f) * (.5f + .7f * k));
                ExtraPiece("foam", p, Quaternion.identity, Vector3.one * (.5f * (1 - k) + .15f));
            }
        }
        if (step == 3) // Damen wienern mit Tüchern
            for (int i = 0; i < helpers; i++)
            {
                float turn = i * Mathf.PI * 2 / helpers + .5f + .25f * Sin(clock * 3 + i);
                Vector3 outward = new Vector3(Sin(turn), 0, Cos(turn));
                DrawLiveCar(i % 2 == 0 ? "ladyBelle" : "ladyMini", centre + outward * 3.6f, turn * Mathf.Rad2Deg + 180, 1, 8640 + i, at, 0, 0, .7f);
                Vector3 hand = centre + outward * 1.5f + Vector3.up * (1.1f + .25f * Sin(clock * 8 + i));
                ExtraPiece("hostCloth", hand, Quaternion.Euler(0, clock * 300, 0), Vector3.one);
            }
        if (step == 4) // Kinder hüpfen heran und halten ihre Karten hoch
        {
            int kids = Whole(cfg.washKids);
            float near = Smooth01(Sat((local - cfg.stepBrush - cfg.stepWater - cfg.stepPolish) / 1.2f));
            for (int i = 0; i < kids; i++)
            {
                float turn = i * Mathf.PI * 2 / kids + 1;
                Vector3 outward = new Vector3(Sin(turn), 0, Cos(turn)), p = centre + outward * Lerp(8, 3.4f, near);
                float hop = Abs(Sin(clock * 6 + i * 2)) * (mild ? .05f : .25f);
                DrawLiveCar("rideToy", p, turn * Mathf.Rad2Deg + 180, 1, 8660 + i, at, hop, 0, KidScale);
                ExtraPiece("autoCard", p + Vector3.up * (1.2f + hop), Quaternion.Euler(0, turn * Mathf.Rad2Deg, 8 * Sin(clock * 5 + i)), Vector3.one);
            }
        }
        if (step >= 3)
            for (int i = 0; i < 6; i++)
                DrawGlow(at + new Vector3(.6f * Sin(i * 3), .8f + .5f * Cos(i), Cos(i * 2)), .45f, cfg.vipShine * Sq(Sin(clock * cfg.sparkRate + i * 2.5f)), Color.white);
    }
}
