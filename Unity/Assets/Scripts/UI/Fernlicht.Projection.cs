using UnityEngine;

// Verhalten der V-tistics-Projektion: Öffnen und Schließen mit Klang, Flackern und verrutschte Zeilen.
// Alle Werte stehen auf der Debug-Seite Hologram. Den Inhalt zeichnet Fernlicht.SkillStats.cs.
public sealed partial class Fernlicht
{
    bool projectorWasOpen; // Zustand im letzten Bild, um das Umschalten zu hören
    float holoLight = 1; // Helligkeit der Projektion in diesem Bild
    float holoTearTop; // oberste verrutschte Zeile in Entwurfseinheiten
    float holoTearShift; // Versatz der verrutschten Zeilen, 0 = keine

    /// <summary>Öffnet oder schließt die Projektion weich, einmal je Bild.</summary>
    void TickHologram(float dt)
    {
        if (skillStatsOpen != projectorWasOpen)
        {
            projectorWasOpen = skillStatsOpen;
            if (state == StatePlaying || debugOpen)
                HologramSound(skillStatsOpen);
        }
        projector = Mathf.MoveTowards(
            projector,
            skillStatsOpen ? 1 : 0,
            dt * cfg.projection * 5
        );
    }

    void HologramSound(bool opening) =>
        Sound(
            opening ? "holoOpen" : "holoClose",
            .5f * (opening ? cfg.holoOpenVolume : cfg.holoCloseVolume)
        );

    /// <summary>Fester Zufallswert von 0 bis 1 je Zahl, ohne den Zufall des Spiels zu berühren.</summary>
    static float Hash(float n)
    {
        float value = Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f;
        return value - Mathf.Floor(value);
    }

    /// <summary>
    /// Helligkeit der Projektion: feines Zittern, ein langsames Atmen und seltene kurze Aussetzer.
    /// strength ist die eingestellte Stärke, speed das Tempo.
    /// </summary>
    static float StatsFlicker(float t, float strength, float speed)
    {
        t *= speed;
        float light = 1 - strength * (.17f * Hash(Mathf.Floor(t * 24)) + .05f * Mathf.Sin(t * 7.3f));
        float slot = Mathf.Floor(t * 5);
        if (Hash(slot + 400) > .88f && t * 5 - slot < .45f)
            light -= .45f * strength;
        return Mathf.Clamp(light, .12f, 1.1f);
    }

    /// <summary>
    /// Bereitet Flackern und Verrutschen für dieses Bild vor. Beim Zünden flackert die Projektion stärker.
    /// Ohne Blitze (Option) bleibt nur ein Fünftel, mit reduzierter Bewegung verrutscht nichts.
    /// </summary>
    void PrepareHologram(float open)
    {
        float t = Time.unscaledTime,
            strength = cfg.holoFlicker * (1 + 1.4f * (1 - open)) * (flashes ? 1 : .2f);
        holoLight = StatsFlicker(t, strength, cfg.holoFlickerSpeed);
        float slot = Mathf.Floor(t * 7 * cfg.holoFlickerSpeed);
        bool torn = !mild && Hash(slot + 90) > 1 - .13f * cfg.holoGlitch;
        holoTearTop = Hash(slot + 17) * 210;
        holoTearShift = torn ? (Hash(slot + 53) - .5f) * 26 * Min(1.5f, cfg.holoGlitch) : 0;
    }

    /// <summary>Seitlicher Versatz einer Zeile in Entwurfseinheiten.</summary>
    float HoloShift(float top) =>
        holoTearShift != 0 && top > holoTearTop - 14 && top < holoTearTop + 46 ? holoTearShift : 0;

    /// <summary>Fläche im Hologramm, verrutscht mit ihrer Zeile.</summary>
    Rect HoloAt(float left, float top, float width, float height) =>
        At(left + HoloShift(top), top, width, height);

    /// <summary>Farbe der Projektion mit eigener Sättigung und Helligkeit.</summary>
    Color HoloTone(float saturation, float value, float alpha)
    {
        Color color = Tone(cfg.holoHue, saturation, value);
        color.a = alpha;
        return color;
    }

    /// <summary>Schaltflächen der Debug-Seite Hologram.</summary>
    void DrawHologramTools()
    {
        DrawGrid(
            ("Hologram on", skillStatsOpen, () => skillStatsOpen = !skillStatsOpen),
            ("Play opening", false, () => HologramSound(true)),
            ("Play closing", false, () => HologramSound(false))
        );
    }

    /// <summary>Lebende Vorschau unter der Liste, damit jeder Regler sofort zu sehen ist.</summary>
    void DrawHologramPreview()
    {
        Vector2 at = uiAt;
        float scale = uiScale;
        DrawStatsPanel(At(354, 364, 252, 175), 1);
        uiAt = at;
        uiScale = scale;
        uiAlpha = 1;
    }
}
