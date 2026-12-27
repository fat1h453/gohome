using UnityEngine;

// Zeit bis zur Wiederkehr besiegter Tiere. Allgemein gilt der Regler auf der Debug-Seite Wildlife, jede Tierart kann ihn
// auf der Seite Animals mit einer eigenen Zeit übersteuern (0 = allgemeine Zeit).
public sealed partial class Fernlicht
{
    /// <summary>Eingestellte Sekunden von der Niederlage bis zur Wiederkehr.</summary>
    float RespawnOf(Animal e) => RespawnOf(AnimalConfig(e));

    float RespawnOf(AnimalTuning tuning) => tuning.respawn > 0 ? tuning.respawn : cfg.respawnTime;

    /// <summary>Beginnt die Wartezeit eines besiegten Tiers. Flucht und Eingraben zählen mit.</summary>
    void StartRespawn(Animal e) => e.respawn = Max(RespawnOf(e), e.death);

    float BeeRespawnTime() => Max(RespawnOf(animalTunings[0]), BurrowSeconds);

    /// <summary>
    /// Verkürzt die Restzeit um einen Schritt. Nachts läuft die allgemeine Zeit schneller, eine eigene Zeit gilt genau.
    /// Wer den Regler kürzer stellt, wartet auch bei schon besiegten Tieren nicht länger.
    /// </summary>
    void CountRespawn(Animal e, float nightLevel, float dt)
    {
        AnimalTuning tuning = AnimalConfig(e);
        float pace = tuning.respawn > 0 ? 1 : Mathf.Lerp(1, cfg.nightRespawn, nightLevel);
        e.respawn = Mathf.Min(e.respawn, Max(RespawnOf(tuning), e.death)) - dt * pace;
    }
}
