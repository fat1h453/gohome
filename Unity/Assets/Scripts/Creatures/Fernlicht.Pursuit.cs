using UnityEngine;

// Fuchs und Eidechsen lassen sich nach einem Angriff nicht abschütteln: Läuft die Figur weg, schließen sie schneller auf,
// als sie rennen kann, und holen auch im Laufen zum nächsten Biss aus. Regler: Debug-Seite Wildlife.
public sealed partial class Fernlicht
{
    static bool Chaser(Animal e) => e.kind == KindLizard || e.id == "fox";

    /// <summary>Zählt die Jagd nach einem Angriff herunter. Liefert true, solange das Tier aufschließt.</summary>
    bool Hunts(Animal e, float distance, float dt)
    {
        if (!Chaser(e) || cfg.huntTime <= 0)
            return false;
        // Der eigene Biss und ein Treffer der Figur eröffnen die Jagd, jeder neue Biss verlängert sie
        if (e.angry && (e.wind > 0 || e.flash > 0))
            e.hunt = cfg.huntTime;
        else
            e.hunt = e.angry && distance < cfg.huntRange ? Max(0, e.hunt - dt) : 0;
        return e.hunt > 0;
    }

    /// <summary>Tempo der Jagd: immer schneller als die Figur gerade läuft, bis das Tier in Reichweite ist.</summary>
    void CatchUp(
        Animal e,
        Species species,
        float distance,
        ref float tx,
        ref float tz,
        ref float speed,
        ref float turn
    )
    {
        const float close = .95f; // näher muss es nicht heran
        float runs = Dist(u, w),
            behind = distance - (e.wind > 0 ? close : species.strike * (runs < 1 ? 1 : .8f));
        // Vor einer stehenden Figur holt es an Ort und Stelle aus, nach dem Biss zieht es erst zurück
        if (behind <= 0 || e.wind > 0 && runs < 1 || e.recovery > 0)
            return;
        float wanted = Min(runs + cfg.huntGain, behind * 6);
        // Eidechsen bleiben ruckartig, im Mittel aber gleich schnell
        if (e.kind == KindLizard && LizardsJerk && e.wind <= 0)
            wanted *= e.dart.rest ? .55f : 1.35f;
        if (wanted <= speed)
            return;
        speed = wanted;
        tx = x;
        tz = z;
        turn = Max(turn, 11);
    }
}
