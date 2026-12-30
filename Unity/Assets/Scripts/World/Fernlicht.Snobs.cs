using System.Collections.Generic;
using UnityEngine;

// Die Luxusfahrzeuge sind arrogant: halb gesenkte Lider, gehobene Front, sie drehen den Blick weg und lassen Sprüche
// fallen, wenn das Motorrad nahe kommt. Alle anderen Fahrzeuge bleiben, wie sie sind.
// Modell erLuxLid: Blender/build_errands.py. Regler: Debug-Seite "Snobs".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float luxLid = 0; // Grad, 0 = halb gesenkt, positiv = weiter zu
        public float luxSlant = 20;
        public float luxNose = 4; // Grad gehobene Front
        public float luxNear = 9; // m
        public float luxTurn = 6; // s zwischen zwei Wegdrehern
        public float luxSayEvery = 9; // s zwischen zwei Sprüchen
        public float luxVolume = .7f;
    }

    static bool Luxury(string model) => model is "sportCar" or "superCar" or "luxCar" or "luxLimo";

    /// <summary>0 bis 1: der Wagen wendet gerade demonstrativ den Blick ab.</summary>
    float Snub(Vector3 at, int seed)
    {
        if (!InYard || cfg.luxNear <= 0)
            return 0;
        float near = Dist(at.x - x, at.z - z);
        if (near > cfg.luxNear)
            return 0;
        float beat = Mathf.Repeat(clock / Max(1, cfg.luxTurn) + Scatter(seed + 5), 1);
        return Sat(Sin(Sat(beat / .6f) * 3.1415927f) * 2.5f) * Sat((cfg.luxNear - near) * .5f);
    }

    float snobWait;
    int snobLine;

    /// <summary>Ab und zu fällt ein Spruch, solange ein Luxuswagen in der Nähe ist.</summary>
    void TickSnobs(float dt)
    {
        snobWait -= dt;
        if (snobWait > 0 || !InYard || bike != Bike.City || feedbackTimer > 0)
            return;
        Vector2 me = BikeInCity;
        for (int i = 0; i < ErrandCount + ParadeCount; i++)
        {
            Vector2 car;
            if (i < ErrandCount)
                car = new Vector2(errands[i].at.x, errands[i].at.z);
            else
                car = Parade(paradeAt[i - ErrandCount]).at;
            if ((car - me).magnitude * CityScale > cfg.luxNear)
                continue;
            snobWait = cfg.luxSayEvery;
            Feedback(Txt("snob." + snobLine++ % 4), 2.6f, true);
            ErrandSound("carScoff", cfg.luxVolume, new Vector3(car.x, 0, car.y), 1);
            return;
        }
    }

    IEnumerable<Tool> SnobTools()
    {
        const string page = "Snobs";
        yield return Cfg(page, nameof(Tuning.luxLid), "Eyelids lowered further", "°", -30, 40);
        yield return Cfg(page, nameof(Tuning.luxSlant), "Eyelid slant", "°", 0, 35);
        yield return Cfg(page, nameof(Tuning.luxNose), "Raised front", "°", 0, 10);
        yield return Cfg(page, nameof(Tuning.luxNear), "Notices you from", "m", 0, 30);
        yield return Cfg(page, nameof(Tuning.luxTurn), "Turns away every", "s", 2, 30);
        yield return Cfg(page, nameof(Tuning.luxSayEvery), "Says something every", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.luxVolume), "Scoff volume", "x", 0, 2);
    }
}
