using System.Collections.Generic;

// Mit der Landung auf dem Autoplaneten sind alle aufgehobenen Sachen weg, nur der Schneeanzug bleibt. Gilt auch nach
// dem Laden, weil jeder Schritt dort prüft. Regler: Debug-Seite "Yard Play".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float yardStrip = 1; // 1 = an
    }

    IEnumerable<Tool> GearTools()
    {
        yield return Cfg("Yard Play", nameof(Tuning.yardStrip), "Car planet takes all items (suit stays)", "", 0, 1, whole: true);
    }

    void LoseGear()
    {
        rod = laser = boots = stinger = false;
        rodInHand = false;
        ropes = 0;
        shieldOwned = shieldDropped = false;
        shieldUp = 0;
        bananaOwned = bananaDropped = false;
        antennaOwned = antennaDropped = false;
        ropeDropped = bootsDropped = stingDropped = false;
        starOwned = starDropped = starPlaced = false;
    }
}
