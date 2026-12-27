using System.Collections.Generic;
using UnityEngine;

// Häufigkeit der Atmungskanister (Heilstationen), für jedes Biom einzeln einstellbar im Debug-Menü, Seite Breathing
// Canisters. Bei 1 gilt genau die Welt des Seeds. Darunter verschwinden Stationen gleichmäßig verteilt, darüber kommen
// welche mit eigener Zufallsfolge dazu. Zusätzliche Stationen stehen in props und solids immer hinter der eigentlichen Welt.
public sealed partial class Fernlicht
{
    const string HiddenStation = "woodOff"; // Kennung ausgeblendeter Stationen, siehe Exists
    const string HiddenCanister = "jugOff"; // Kennung der früheren Kanister in der Wüste
    const float MostStations = 3; // höchster Wert des Reglers

    static readonly DecorKind stationSpace = new DecorKind { id = "wood", room = 2.8f };

    // Reihenfolge, in der zusätzliche Stationen ihren Platz suchen. Die Wüste hat von sich aus keine
    static readonly int[] stationBiomes =
    {
        BiomeAutumn,
        BiomeSnow,
        BiomeWater,
        BiomeJungle,
        BiomeDesert,
    };

    readonly List<Thing> stations = new List<Thing>(); // Stationen des Seeds
    readonly List<Thing> stationHulls = new List<Thing>(); // ihre Hindernisse, gleiche Reihenfolge
    readonly List<int> stationRank = new List<int>(); // Reihenfolge beim Ausblenden je Biom, 0 bleibt am längsten
    readonly List<Thing>[] extraStations = { new(), new(), new(), new(), new() }; // zusätzliche Plätze je Biom
    readonly int[] stationCount = new int[5]; // Stationen des Seeds je Biom
    readonly List<Thing> seedFixtures = new List<Thing>(); // alle Lichtquellen des Seeds
    readonly List<GameObject> stationBodies = new List<GameObject>(); // Kollisionskörper aller Stationen
    int seedProps; // Zahl der Objekte ohne zusätzliche Stationen
    int seedSolids; // Zahl der Hindernisse ohne zusätzliche Stationen
    readonly int[] stationsShown = new int[5]; // zuletzt hergestellte Anzahl je Biom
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
        System.Array.Clear(stationCount, 0, 5);
        foreach (Thing station in stations)
            stationCount[Zone(station.x, station.z)]++;
        stationCount.CopyTo(stationsShown, 0);
        foreach (List<Thing> places in extraStations)
            places.Clear();
        extrasFound = false;
        stationBodies.Clear(); // hingen am Wurzelobjekt der alten Welt
        RankStations();
    }

    /// <summary>
    /// Ordnet die Stationen jedes Bioms so, dass jede nächste möglichst weit von allen vorigen entfernt liegt. Die ersten
    /// n sind dadurch für jedes n über das Biom verteilt. Den Anfang macht die Station nahe am Absturzort.
    /// </summary>
    void RankStations()
    {
        stationRank.Clear();
        foreach (Thing _ in stations)
            stationRank.Add(-1);
        for (int k = 0; k < 5; k++)
        for (int rank = 0; rank < stationCount[k]; rank++)
        {
            int chosen = -1;
            float best = 0;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stationRank[i] >= 0 || Zone(stations[i].x, stations[i].z) != k)
                    continue;
                float value = rank == 0 ? -Dist(stations[i].x, stations[i].z) : float.MaxValue;
                for (int j = 0; j < stations.Count && rank > 0; j++)
                    if (stationRank[j] >= 0 && Zone(stations[j].x, stations[j].z) == k)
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

    /// <summary>Eingestellte Häufigkeit in einem Biom.</summary>
    float CanisterRate(int k) =>
        Mathf.Clamp(
            k == BiomeJungle ? cfg.canisterJungle
                : k == BiomeAutumn ? cfg.canisterAutumn
                : k == BiomeDesert ? cfg.canisterDesert
                : k == BiomeSnow ? cfg.canisterSnow
                : cfg.canisterWater,
            0,
            MostStations
        );

    /// <summary>Zahl der Stationen bei 1. Für die Wüste zählt der Durchschnitt der übrigen Biome.</summary>
    int UsualStations(int k) =>
        stationCount[k] > 0 ? stationCount[k] : Mathf.Max(1, Mathf.RoundToInt(stations.Count / 4f));

    /// <summary>Übernimmt eine Änderung der Regler. Kostet nichts, solange sich keine Anzahl ändert.</summary>
    void UpdateStations()
    {
        bool changed = false;
        for (int k = 0; k < 5; k++)
        {
            // Aufgerundet: Erst bei 0 verschwindet auch die letzte Station
            int wanted = Mathf.CeilToInt(UsualStations(k) * CanisterRate(k) - .001f);
            changed |= wanted != stationsShown[k];
            stationsShown[k] = wanted;
        }
        if (changed)
            ShowStations();
    }

    /// <summary>Stellt die Stationen aus stationsShown her, samt Modell, Ring, Licht, Hindernis und Heilung.</summary>
    void ShowStations()
    {
        props.RemoveRange(seedProps, props.Count - seedProps);
        solids.RemoveRange(seedSolids, solids.Count - seedSolids);
        gridStale = true;
        fires.Clear();
        fires.AddRange(stations);
        if (!extrasFound)
            FindExtraStations();

        bool Shown(int i) => stationRank[i] < stationsShown[Zone(stations[i].x, stations[i].z)];
        fires.Clear();
        for (int i = 0; i < stations.Count; i++)
        {
            stations[i].id = stationHulls[i].id = Shown(i) ? "wood" : HiddenStation;
            if (Shown(i))
                fires.Add(stations[i]);
        }
        fixtures.Clear();
        int lamp = 0; // Lichter und Stationen entstehen in Place gemeinsam, also in gleicher Reihenfolge
        foreach (Thing fixture in seedFixtures)
            if (fixture.id != "wood" || Shown(lamp++))
                fixtures.Add(fixture);
        for (int k = 0; k < 5; k++)
        for (
            int i = 0;
            i < Mathf.Min(stationsShown[k] - stationCount[k], extraStations[k].Count);
            i++
        )
        {
            Thing extra = extraStations[k][i];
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

    /// <summary>Früher galt ein Regler für alle Biome. Ein eigener Wert gilt für alle weiter, die Stationen haben.</summary>
    static void AdoptCanisterRate()
    {
        foreach (string space in new[] { "solstice.cfg.", "aurora.cfg." })
        {
            if (!PlayerPrefs.HasKey(space + "canisterRate"))
                continue;
            foreach (
                string id in new[]
                {
                    "canisterJungle",
                    "canisterAutumn",
                    "canisterSnow",
                    "canisterWater",
                }
            )
                PlayerPrefs.SetFloat(space + id, PlayerPrefs.GetFloat(space + "canisterRate"));
            PlayerPrefs.DeleteKey(space + "canisterRate");
        }
    }

    /// <summary>Sucht Plätze für zusätzliche Stationen. Sie hängen nur vom Seed ab, nicht vom Wert des Reglers.</summary>
    void FindExtraStations()
    {
        extrasFound = true;
        uint before = decorState;
        decorState = (uint)worldSeed * 2246822519u + 3266489917u;
        if (decorState == 0)
            decorState = 1;
        foreach (int k in stationBiomes)
        {
            int most = Mathf.CeilToInt(UsualStations(k) * MostStations) - stationCount[k];
            for (int i = 0; i < most; i++)
            for (int attempt = 0; attempt < 200; attempt++)
            {
                FindDecorSpot(k, stationSpace, out float a, out float c);
                // Erst mit viel Abstand zueinander suchen, dann enger
                float gap =
                    attempt < 80 ? 26
                    : attempt < 140 ? 18
                    : 11;
                if (Zone(a, c) != k || !StationFits(a, c, gap) || !DecorFits(k, stationSpace, a, c))
                    continue;
                Thing station = Spot(a, H(a, c), c);
                station.id = "wood";
                station.s = 1;
                station.r = stations[0].r;
                station.a = DecorRand(0, 6.283f);
                extraStations[k].Add(station);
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
        foreach (List<Thing> places in extraStations)
        foreach (Thing other in places)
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
