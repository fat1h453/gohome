using UnityEngine;

// Besuche des Jetis: Ist die Figur im Winterbiom, taucht er zu seiner Tageszeit immer wieder zufällig in ihrer Nähe auf.
// Zwischen zwei Erscheinungen liegt eine ausgeloste Zeit. Streift er noch weit entfernt umher, gräbt er sich dafür ein
// und kommt bei der Figur wieder heraus. Liegt noch eine Antenne herum, lässt er dabei eine neue fallen und die alte
// verschwindet. Regler: Debug-Seite Animals, Yeti.
public sealed partial class Fernlicht
{
    const float YetiClose = 24; // so nah gilt er als schon erschienen (m)

    float yetiWait = -1; // Sekunden bis zu seinem nächsten Besuch, -1 = noch nicht ausgelost

    float YetiPause() =>
        Random.Range(
            Min(cfg.yetiEveryMin, cfg.yetiEveryMax),
            Max(cfg.yetiEveryMin, cfg.yetiEveryMax)
        );

    /// <summary>
    /// Regelt, wann er da sein will. Liefert false, solange er noch wartet und nichts weiter zu tun ist.
    /// </summary>
    bool YetiComes(Animal e, ref bool wanted, float dt)
    {
        NightState n = e.night;
        if (!wanted)
        {
            n.moving = false;
            yetiWait = -1;
            return true;
        }
        if (biome != BiomeSnow || InRealm)
            return true; // niemand da, dem er auflauern könnte
        if (yetiWait < 0)
            yetiWait = YetiPause();
        if (n.moving)
        {
            // Erst ganz im Boden, dann taucht er bei der Figur auf
            wanted = n.shown <= 0;
            n.moving = !wanted;
            if (wanted)
                n.here = false;
            return true;
        }
        yetiWait = Max(0, yetiWait - dt);
        if (n.here)
        {
            if (yetiWait <= 0 && e.health > 0 && !e.angry && D(e.x, e.z) > YetiClose)
                n.moving = true;
            return true;
        }
        if (yetiWait <= 0)
        {
            if (e.death <= 0)
                e.respawn = -1; // auch nach einer Niederlage zählt allein diese Zeit
            return true;
        }
        if (e.death > 0)
            return true;
        e.health = 0;
        e.respawn = -1;
        n.shown = 0;
        return false;
    }

    /// <summary>Sucht einen freien Platz in der Nähe der Figur und beginnt die Zeit bis zum nächsten Besuch.</summary>
    void YetiArrives(Animal e)
    {
        yetiWait = YetiPause();
        if (biome != BiomeSnow)
            return;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            float turn = Random.Range(0, 6.283f),
                far = Random.Range(8, 15) + attempt * .15f,
                a = x + Sin(turn) * far,
                c = z + Cos(turn) * far;
            if (!NightGround(e, a, c, H(a, c)) || InIgloo(a, c, 3))
                continue;
            Resolve(a, H(a, c), c, SpeciesOf(e).radius, 1.6f, false);
            if (Dist(solvedX - a, solvedZ - c) > .05f)
                continue;
            e.ox = a;
            e.oz = c;
            break;
        }
        if (antennaDropped && !antennaOwned)
            ShedAntenna(new Vector3(e.ox, H(e.ox, e.oz), e.oz), e);
    }
}
