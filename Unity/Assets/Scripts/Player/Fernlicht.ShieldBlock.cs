using UnityEngine;

// Der Schildkrötenschild fängt Angriffe ab. Für jede Tierart steht auf der Debug-Seite "Turtle Shield", wie viel Prozent
// des Schadens er nimmt. Nur was von vorne kommt, trifft den Schild, siehe ShieldFaces.
public sealed partial class Fernlicht
{
    /// <summary>Schaden eines Angriffs der Art kind, der vom Punkt from kommt. Der Schild nimmt seinen Anteil.</summary>
    void Assault(string kind, Vector3 from, float damage)
    {
        if (state != StatePlaying || invul > 0 || grapple > 0)
            return;
        float let = ShieldPass(kind, from);
        if (let < 1)
            ShieldTakes(from);
        if (let <= 0)
            invul = cfg.grace; // wie nach einem Treffer, sonst zählt jeder Simulationsschritt neu
        else
            Pain(damage * let);
    }

    /// <summary>Anteil des Schadens, der durchkommt: 1 = ungeschützt, 0 = ganz abgefangen.</summary>
    float ShieldPass(string kind, Vector3 from) =>
        ShieldFaces(from) ? 1 - Sat(BlockShare(kind) * .01f) : 1;

    void ShieldTakes(Vector3 from)
    {
        shieldJolt = 1;
        shake = Max(shake, .08f);
        Sound("shieldBlock", .75f * cfg.blockVolume);
        Sound("turtleSqueak", .35f * cfg.turtleVolume);
        Vector3 at = Vector3.Lerp(HeroPoint + Vector3.up * 1.1f, from, .3f);
        Burst(at.x, at.y, at.z, "kitGlowSpark", Whole(cfg.blockSparks), .07f);
    }

    static string FolkSpecies(Folk f) =>
        f.kind == FolkLizard ? "knightLizard" : f.kind == FolkBuffalo ? "knightBuffalo" : "knightFox";
}
