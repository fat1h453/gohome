using System.Collections.Generic;
using UnityEngine;

// Häufigkeit der Atmungskanister (Heilstationen), einstellbar im Debug-Menü, Seite Climate.
// Bei 1 gilt genau die Welt des Seeds. Darunter verschwinden Stationen gleichmäßig verteilt, darüber kommen welche
// mit eigener Zufallsfolge dazu. Zusätzliche Stationen stehen in props und solids immer hinter der eigentlichen Welt.
public sealed partial class Fernlicht
{
    const string HiddenStation = "woodOff"; // Kennung ausgeblendeter Stationen, siehe Exists
    const string HiddenCanister = "jugOff"; // Kennung der früheren Kanister in der Wüste
    const float MostStations = 3; // höchster Wert des Reglers

    static readonly DecorKind stationSpace = new DecorKind { id = "wood", room = 2.8f };

    // Die Wüste hat keine Stationen, dort würde die gefilterte Luft nicht heilen
    static readonly int[] stationBiomes = { BiomeAutumn, BiomeSnow, BiomeWater, BiomeJungle };

    readonly List<Thing> stations = new List<Thing>(); // Stationen des Seeds
    readonly List<Thing> stationHulls = new List<Thing>(); // ihre Hindernisse, gleiche Reihenfolge
    readonly List<int> stationRank = new List<int>(); // Reihenfolge beim Ausblenden, 0 bleibt am längsten
    readonly List<Thing> extraStations = new List<Thing>(); // Plätze zusätzlicher Stationen
    readonly List<Thing> seedFixtures = new List<Thing>(); // alle Lichtquellen des Seeds
    readonly List<GameObject> stationBodies = new List<GameObject>(); // Kollisionskörper aller Stationen
    int seedProps; // Zahl der Objekte ohne zusätzliche Stationen
    int seedSolids; // Zahl der Hindernisse ohne zusätzliche Stationen
    int stationsShown; // zuletzt hergestellte Anzahl
    bool extrasFound; // extraStations ist für diesen Seed berechnet

    /// <summary>
    /// In der Wüste gibt es keine Atmungskanister mehr. Sie bleiben ausgeblendet in den Weltdaten, damit die bekannten
    /// Seeds gleich bleiben.
    /// </summary>
    void HideDesertCanisters()
    {
        foreach (Thing p in props)
            if (p.id == "jug")
                p.id = HiddenCanister;
        foreach (Thing solid in solids)
            if (solid.id == "jug")
                solid.id = HiddenCanister;
    }

    /// <summary>Merkt sich die Stationen einer neuen Welt. Läuft am Ende von Layout.</summary>
    void ResetStations()
    {
        stations.Clear();
        stations.AddRange(fires);
        stationHulls.Clear();
        foreach (Thing solid in solids)
            if (solid.id == "wood")
                stationHulls.Add(solid);
        seedFixtures.Clear();
        seedFixtures.AddRange(fixtures);
        seedProps = props.Count;
        seedSolids = solids.Count;
        stationsShown = stations.Count;
        extraStations.Clear();
        extrasFound = false;
        stationBodies.Clear(); // hingen am Wurzelobjekt der alten Welt
        RankStations();
    }

    /// <summary>
    /// Ordnet die Stationen so, dass jede nächste möglichst weit von allen vorigen entfernt liegt. Die ersten n sind
    /// dadurch für jedes n über die ganze Karte verteilt. Den Anfang macht die Station am Absturzort.
    /// </summary>
    void RankStations()
    {
        stationRank.Clear();
        foreach (Thing _ in stations)
            stationRank.Add(-1);
        for (int rank = 0; rank < stations.Count; rank++)
        {
            int chosen = -1;
            float best = 0;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stationRank[i] >= 0)
                    continue;
                float value = rank == 0 ? -Dist(stations[i].x, stations[i].z) : float.MaxValue;
                for (int j = 0; j < stations.Count && rank > 0; j++)
                    if (stationRank[j] >= 0)
                        value = Min(
                            value,
                            Dist(stations[i].x - stations[j].x, stations[i].z - stations[j].z)
                        );
                if (chosen >= 0 && value <= best)
                    continue;
                best = value;
                chosen = i;
            }
            stationRank[chosen] = rank;
        }
    }

    /// <summary>Übernimmt eine Änderung des Reglers. Kostet nichts, solange sich die Anzahl nicht ändert.</summary>
    void UpdateStations()
    {
        // Aufgerundet: Erst bei 0 verschwindet auch die letzte Station
        int wanted = Mathf.CeilToInt(
            stations.Count * Mathf.Clamp(cfg.canisterRate, 0, MostStations) - .001f
        );
        if (wanted == stationsShown)
            return;
        ShowStations(wanted);
    }

    /// <summary>Stellt eine Anzahl von Stationen her, samt Modell, Ring, Licht, Hindernis und Heilung.</summary>
    void ShowStations(int wanted)
    {
        stationsShown = wanted;
        props.RemoveRange(seedProps, props.Count - seedProps);
        solids.RemoveRange(seedSolids, solids.Count - seedSolids);
        gridStale = true;
        fires.Clear();
        fires.AddRange(stations);
        if (wanted > stations.Count && !extrasFound)
            FindExtraStations();

        fires.Clear();
        for (int i = 0; i < stations.Count; i++)
        {
            bool shown = stationRank[i] < wanted;
            stations[i].id = stationHulls[i].id = shown ? "wood" : HiddenStation;
            if (shown)
                fires.Add(stations[i]);
        }
        fixtures.Clear();
        int lamp = 0; // Lichter und Stationen entstehen in Place gemeinsam, also in gleicher Reihenfolge
        foreach (Thing fixture in seedFixtures)
            if (fixture.id != "wood" || stationRank[lamp++] < wanted)
                fixtures.Add(fixture);
        for (int i = 0; i < Mathf.Min(wanted - stations.Count, extraStations.Count); i++)
        {
            Thing extra = extraStations[i];
            props.Add(extra);
            fires.Add(extra);
            StaticHull(extra);
            Thing light = Spot(extra.x, bHeight("wood", extra.y, extra.s), extra.z);
            light.id = "wood";
            light.s = -1.5f; // wie in Place
            fixtures.Add(light);
        }
        nearestFire = -1; // die Nummern haben sich verschoben, Nearby sucht neu
        if (action == ActionStation)
            action = ActionNone;
        if (worldRoot)
            BuildStationBodies();
    }

    /// <summary>Sucht Plätze für zusätzliche Stationen. Sie hängen nur vom Seed ab, nicht vom Wert des Reglers.</summary>
    void FindExtraStations()
    {
        extrasFound = true;
        uint before = decorState;
        decorState = (uint)worldSeed * 2246822519u + 3266489917u;
        if (decorState == 0)
            decorState = 1;
        int most = Mathf.CeilToInt(stations.Count * (MostStations - 1));
        for (int i = 0; i < most; i++)
        {
            int k = stationBiomes[i % stationBiomes.Length];
            for (int attempt = 0; attempt < 200; attempt++)
            {
                FindDecorSpot(k, stationSpace, out float a, out float c);
                // Erst mit viel Abstand zueinander suchen, dann enger
                float gap =
                    attempt < 80 ? 26
                    : attempt < 140 ? 18
                    : 11;
                if (!StationFits(a, c, gap) || !DecorFits(k, stationSpace, a, c))
                    continue;
                Thing station = Spot(a, H(a, c), c);
                station.id = "wood";
                station.s = 1;
                station.r = stations[0].r;
                station.a = DecorRand(0, 6.283f);
                extraStations.Add(station);
                break;
            }
        }
        decorState = before;
    }

    /// <summary>Abstand zu anderen Stationen und zu den Heimatplätzen der Tiere.</summary>
    bool StationFits(float a, float c, float gap)
    {
        if (NearRoute(a, c))
            return false;
        foreach (Thing other in stations)
            if (Dist(a - other.x, c - other.z) < gap)
                return false;
        foreach (Thing other in extraStations)
            if (Dist(a - other.x, c - other.z) < gap)
                return false;
        foreach (Animal animal in creatures)
            if (Dist(a - animal.ox, c - animal.oz) < 10)
                return false;
        return true;
    }

    /// <summary>Erzeugt die Kollisionskörper der sichtbaren Stationen neu.</summary>
    void BuildStationBodies()
    {
        foreach (GameObject body in stationBodies)
        {
            if (!body)
                continue;
            body.SetActive(false);
            Discard(body);
        }
        stationBodies.Clear();
        foreach (Thing solid in solids)
            if (solid.id == "wood")
                stationBodies.Add(SolidBody(solid).gameObject);
    }
}
