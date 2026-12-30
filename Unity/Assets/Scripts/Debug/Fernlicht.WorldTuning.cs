using System.Collections.Generic;

// Regler der neuen Karte: Debug-Menü, Seite World Models. Verwendung in World/Fernlicht.LandForms.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float landRelief = 1; // Wellen, Steine und Laub auf den Bodenplatten
        public float landShore = 1; // Ufer- und Unterwasserfarbe
        public float landShoreHigh = -.15f; // Geländehöhe, ab der das Ufer beginnt
        public float landCliff = 1; // Gesteinsbänder an Steilhängen
        public float treeSize = 1;
        public float shrubSize = 1;
        public float grassSize = 1;
        public float stoneSize = 1;
        public float decorSize = 1;
        public float realmHills = 1.7f; // Höhe der Hügel auf der Außenwiese der Ritterinsel (m), 0 = eben
        public float decorDetail = 18; // bis hier volle Modelle der Dekoration
    }

    IEnumerable<Tool> WorldTools()
    {
        const string page = "World Models";
        yield return Cfg(page, nameof(Tuning.landRelief), "Ground relief, stones, leaves", "x", 0f, 2.5f);
        yield return Cfg(page, nameof(Tuning.landShore), "Shore colour", "x", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.landShoreHigh), "Shore starts at height", "m", -1f, .5f);
        yield return Cfg(page, nameof(Tuning.landCliff), "Rock bands on cliffs", "x", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.treeSize), "Trees: visual size", "x", .85f, 1.2f);
        yield return Cfg(page, nameof(Tuning.shrubSize), "Ferns, flowers, cacti: visual size", "x", .7f, 1.4f);
        yield return Cfg(page, nameof(Tuning.grassSize), "Grass: visual size", "x", .5f, 1.6f);
        yield return Cfg(page, nameof(Tuning.stoneSize), "Rocks and crystals: visual size", "x", .9f, 1.1f);
        yield return Cfg(page, nameof(Tuning.decorSize), "Soft decoration: visual size", "x", .7f, 1.4f);
        yield return Cfg(page, nameof(Tuning.realmHills), "Knight planet: meadow hills", "m", 0f, 4f);
        yield return Cfg(page, nameof(Tuning.decorDetail), "Detailed decoration up to", "m", 4f, 60f);
    }
}
