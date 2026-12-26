using System.Collections.Generic;
using UnityEngine;

// Suchraster für feste Hindernisse. Ohne Raster vergleicht sich jedes Tier in jedem Schritt mit allen Hindernissen der
// Welt, das war auf Tablets der größte Teil der Rechenzeit.
//
// Jede Zelle nennt alle Hindernisse, die ihr näher als SolidMargin kommen, in der Reihenfolge von solids. Dadurch
// liefern Resolve und Segment genau dasselbe wie beim Durchsuchen der ganzen Liste. Reicht der Rand einmal nicht,
// nehmen sie die ganze Liste. FernCheck vergleicht beide Wege.
public sealed partial class Fernlicht
{
    const float SolidCell = 8, // Kantenlänge einer Zelle (m)
        SolidMargin = 4,
        SolidEdge = 320; // das Raster reicht von -320 bis 320 m
    const int SolidCells = 80; // Zellen je Richtung

    int[] solidStart; // Anfang jeder Zelle in solidList, am Ende steht die Gesamtzahl
    int[] solidList; // Nummern in solids
    int[] allSolids = new int[0]; // 0, 1, 2 ... für die Suche in der ganzen Liste
    int gridCount = -1; // Zahl der Hindernisse beim Aufbau
    bool gridStale = true; // ein Hindernis hat sich verschoben
    bool gridOff = false; // nur für den Vergleich in FernCheck

    /// <summary>Verschiebt ein Hindernis. Nur so bleibt das Raster richtig.</summary>
    void MoveSolid(Thing solid, float a, float c)
    {
        gridStale |= solid.x != a || solid.z != c;
        solid.x = a;
        solid.z = c;
    }

    static int CellOf(float place) =>
        Mathf.Clamp(Mathf.FloorToInt((place + SolidEdge) / SolidCell), 0, SolidCells - 1);

    /// <summary>
    /// Hindernisse, die eine Fläche um den Punkt berühren können: list[from] bis list[to - 1] sind Nummern in solids.
    /// Liefert false, wenn reach für das Raster zu groß ist, dann ist es die ganze Liste.
    /// </summary>
    bool SolidsNear(float a, float c, float reach, out int[] list, out int from, out int to)
    {
        if (gridStale || gridCount != solids.Count)
            BuildSolidGrid();
        if (gridOff || reach > SolidMargin || Max(Abs(a), Abs(c)) >= SolidEdge)
        {
            list = allSolids;
            from = 0;
            to = solids.Count;
            return false;
        }
        int cell = CellOf(c) * SolidCells + CellOf(a);
        list = solidList;
        from = solidStart[cell];
        to = solidStart[cell + 1];
        return true;
    }

    void BuildSolidGrid()
    {
        gridStale = false;
        gridCount = solids.Count;
        if (allSolids.Length < gridCount)
        {
            allSolids = new int[gridCount + 64];
            for (int i = 0; i < allSolids.Length; i++)
                allSolids[i] = i;
        }
        solidStart ??= new int[SolidCells * SolidCells + 1];
        System.Array.Clear(solidStart, 0, solidStart.Length);
        // Erst zählen, dann einsortieren
        for (int i = 0; i < gridCount; i++)
            CellRange(solids[i], (cell, _) => solidStart[cell + 1]++, i);
        for (int cell = 1; cell < solidStart.Length; cell++)
            solidStart[cell] += solidStart[cell - 1];
        int total = solidStart[solidStart.Length - 1];
        if (solidList == null || solidList.Length < total)
            solidList = new int[total + 256];
        gridFill ??= new int[SolidCells * SolidCells];
        System.Array.Copy(solidStart, gridFill, gridFill.Length);
        for (int i = 0; i < gridCount; i++)
            CellRange(solids[i], (cell, index) => solidList[gridFill[cell]++] = index, i);
    }

    int[] gridFill; // nächster freier Platz jeder Zelle beim Aufbau

    static void CellRange(Thing o, System.Action<int, int> visit, int index)
    {
        float reach = o.r + SolidMargin + .01f; // etwas Luft gegen Rundung an der Zellgrenze
        int left = CellOf(o.x - reach),
            right = CellOf(o.x + reach),
            low = CellOf(o.z - reach),
            high = CellOf(o.z + reach);
        for (int row = low; row <= high; row++)
        for (int column = left; column <= right; column++)
            visit(row * SolidCells + column, index);
    }
}
