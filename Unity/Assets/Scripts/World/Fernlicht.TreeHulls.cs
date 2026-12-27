using UnityEngine;

// Feste Baumstämme: Jeder Baum aus rocks bekommt ein Hindernis in der Dicke seines Stamms. Die Krone bleibt durchlässig.
// Läuft am Ende von Layout, damit bekannte Seeds gleich bleiben. Regler: Debug-Seite World.
public sealed partial class Fernlicht
{
    const string TreeHull = "trunk"; // Kennung der Stämme in solids

    void PlaceTreeHulls()
    {
        foreach (Thing tree in rocks)
        {
            // Ein Quader mit 88 % der Dicke trifft den runden Stamm im Mittel genau
            float width = 2 * .88f * TreeRadius(tree);
            Box(TreeHull, tree.x, tree.y - 1, tree.z, width, 7 * tree.s, width, tree.a);
        }
    }

    /// <summary>Dicke des Stamms in Brusthöhe. Urwaldriesen sind dicker als der Wert für die Kamera.</summary>
    float TreeRadius(Thing tree) =>
        tree.id == "canopy0" ? Max(tree.r, TrunkRadius(tree, 1)) : Max(.16f, tree.r);
}
