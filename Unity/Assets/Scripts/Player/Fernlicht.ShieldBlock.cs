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
        BlockFlash(at);
    }

    float blockTime = 9; // Sekunden seit dem letzten abgefangenen Schlag
    Vector3 blockAt; // dort traf er den Schild

    /// <summary>Farbe des Blockeffekts, ab Werk das Grün der Schildkröte.</summary>
    Color BlockColor =>
        Color.HSVToRGB(Mathf.Repeat(cfg.blockHue / 360, 1), Sat(cfg.blockSaturation), 1);

    /// <summary>Grüne Funken und eine grüne Welle über dem Panzer.</summary>
    void BlockFlash(Vector3 at)
    {
        blockTime = 0;
        blockAt = at;
        Burst(at.x, at.y, at.z, "turtSpark", Whole(cfg.blockSparks), .07f * cfg.blockSparkSize);
    }

    /// <summary>Zeichnet die Welle: Der Panzer leuchtet grün auf, sein Umriss dehnt sich aus und verblasst.</summary>
    void DrawBlockFlash()
    {
        float span = Max(.05f, cfg.blockFade),
            t = blockTime / span;
        if (t >= 1 || cfg.blockGlow <= 0 || holoMaterials == null)
            return;
        float power = cfg.blockGlow * Sq(1 - t) * (flashes ? 1 : .5f);
        if (meshes.TryGetValue("turtShell", out Mesh shell))
            for (int i = 0; i < 2; i++)
                DrawHolo(
                    HoloShell,
                    shell,
                    shieldMatrix * Matrix4x4.Scale(Vector3.one * (1.04f + (mild ? .1f : .55f) * (i + .4f) * Curve(t))),
                    power * (i == 0 ? .9f : .45f),
                    BlockColor
                );
        DrawGlow(Vector3.Lerp(shieldAt, blockAt, .5f), .7f + 1.5f * t, .8f * power, BlockColor);
    }

    static string FolkSpecies(Folk f) =>
        f.kind == FolkLizard ? "knightLizard" : f.kind == FolkBuffalo ? "knightBuffalo" : "knightFox";
}
