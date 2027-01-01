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

    static bool Luxury(string model) => ShapeOf(model) is "sportCar" or "superCar" or "luxCar" or "luxLimo" or "ladyBelle" or "ladyMini";

    /// <summary>0 bis 1: der Wagen wendet gerade demonstrativ den Blick ab.</summary>
    float Snub(Vector3 at, int seed)
    {
        if (onDeck || !InYard || cfg.luxNear <= 0)
            return 0;
        float near = Dist(at.x - x, at.z - z);
        if (near > cfg.luxNear)
            return 0;
        if (Album && !onDeck) return PhotoSnub(seed);
        float beat = Mathf.Repeat(clock / Max(1, cfg.luxTurn) + Scatter(seed + 5), 1);
        return Sat(Sin(Sat(beat / .6f) * 3.1415927f) * 2.5f) * Sat((cfg.luxNear - near) * .5f);
    }

    float snobWait;
    int snobLine;

    /// <summary>Ab und zu fällt ein Spruch, solange ein Luxuswagen in der Nähe ist.</summary>
    void TickSnobs(float dt)
    {
        if (champion) return;
        snobWait -= dt;
        if (onDeck || showClock>=0 || snobWait > 0 || !InYard || bike != Bike.City || feedbackTimer > 0)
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
            snobWait = Album ? cfg.photoReaction : cfg.luxSayEvery;
            int line = snobLine++ % 8;
            Feedback(Txt(Album ? "club.snob"+(line%2) : "snob." + line), 2.6f, true);
            ErrandSound(line % 2 == 0 ? "carScoff" : "carGiggle", cfg.luxVolume, new Vector3(car.x, 0, car.y), i < ErrandCount && Lady(errands[i].model) ? cfg.ladyPitch : 1);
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
        yield return Cfg(page, nameof(Tuning.stareNear), "Stares at the motorcycle from", "m", 0, 40);
        yield return Cfg(page, nameof(Tuning.stareBeat), "Mood changes every", "s", 1, 20);
        yield return Cfg(page, nameof(Tuning.stareChuckle), "Laughing: bounce", "m", 0, .6f);
        yield return Cfg(page, nameof(Tuning.stareEyes), "Wondering: eye size", "x", 1, 2);
        yield return Cfg(page, nameof(Tuning.stareMark), "Wondering: question mark", "x", 0, 3);
    }
}
