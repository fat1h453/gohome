using UnityEngine;

// Ansatzpunkte der zusammengesetzten Modelle von Düsenwespe und Bärenausrüstung, in Metern bei Größe 1.
// Sie müssen zu den Drehpunkten in Blender/build_creatures.py passen. Ändert sich dort ein Modell, dann nur hier
// nachziehen. Paarige Punkte gelten für die rechte Seite, links wird x gespiegelt.
public sealed partial class Fernlicht
{
    // Düsenwespe, vom Ursprung von waspBody aus
    const float WaspScale = 1f; // Größe der ganzen Wespe, bei 1 rund 2,2 m lang
    static readonly Vector3 WaspHeadAt = new Vector3(0, .07f, .27f);
    static readonly Vector3 WaspBellyAt = new Vector3(0, .02f, -.33f);
    static readonly Vector3 WaspWingAt = new Vector3(.175f, .245f, -.01f);
    static readonly Vector3[] waspLegsAt = // von vorne nach hinten
    {
        new Vector3(.12f, -.10f, .12f),
        new Vector3(.12f, -.13f, -.02f),
        new Vector3(.12f, -.10f, -.15f),
    };
    static readonly Vector3 WaspJetAt = new Vector3(.235f, .09f, -.13f);
    static readonly Vector3 WaspNozzleAt = new Vector3(.15f, .02f, -.28f); // Austritt der Flamme, von waspJet aus
    static readonly Vector3 WaspTubeAt = new Vector3(.17f, -.09f, .13f);
    static readonly Vector3 WaspMuzzleAt = new Vector3(.055f, -.055f, .2f); // Mündung, von waspTube aus
    static readonly Vector3 WaspEyesAt = new Vector3(.145f, .055f, .27f); // leuchtende Nachtaugen, von waspHead aus
    const float RocketTail = -.1f; // Heck der Rakete, dort beginnt ihre Flamme

    // Bären, vom Drehpunkt von bearPaw aus (Knie)
    static readonly Vector3 BearPawCentre = new Vector3(0, -.36f, .07f); // Mitte der Pfote, Bezug für die Größe
    static readonly Vector3[] knuckleFlamesAt = // auf jedem Ring eine Flamme
    {
        new Vector3(-.126f, -.27f, .187f),
        new Vector3(-.042f, -.27f, .222f),
        new Vector3(.042f, -.27f, .222f),
        new Vector3(.126f, -.27f, .187f),
    };
}
