using UnityEngine;

// Kleidung und Ausrüstung am Körper: kaputte LEDs am Gürtel, eckige HP-Anzeige auf der Brust, Risse im Winteranzug.
// Die Modelle baut Blender/player_clothes.py. Alles hier ist reine Darstellung.
public sealed partial class Fernlicht
{
    /// <summary>Alle Fassungen eines Kleidungsstücks: Geschlecht * 2 + Anzug, ab 4 die Fassungen für die linke Seite.</summary>
    static string[] Outfit(string part, bool sided = true)
    {
        var names = new string[sided ? 8 : 4];
        for (int i = 0; i < names.Length; i++)
            names[i] = part + i % 4 / 2 + i % 2 + (i > 3 ? "L" : "");
        return names;
    }

    static readonly string[] JacketModels = Outfit("jacket", false),
        UpperModels = Outfit("newupper"),
        ForeModels = Outfit("newfore"),
        ThighModels = Outfit("newthigh"),
        ShinModels = Outfit("newshin"),
        FootModels = NormalShoes(),
        BareShinModels = Outfit("bareshin"), // ohne Schaft, für die Sprungstiefel
        HarnessModels =  { "harness0", "harness1" },
        SleeveModels =  { "sleeve0", "sleeve1" };

    /// <summary>Auch im Winteranzug trägt die Figur die normalen Schuhe: Jeder Platz nennt die Fassung ohne Anzug.</summary>
    static string[] NormalShoes()
    {
        string[] names = Outfit("newfoot");
        for (int i = 1; i < names.Length; i += 2)
            names[i] = names[i - 1];
        return names;
    }

    /// <summary>Platz in den Listen oben. side: -1 = links, 1 = rechts.</summary>
    static int Look(int look, int side) => side < 0 ? look + 4 : look;

    // LEDs am Gürtel, von der Figur aus gesehen. Im Modell erkennt der Shader sie am Alphawert 100 + Nummer:
    // 0 und 1 im Schloss, 2 vorne links, 3 vorne rechts, 4 links, 5 rechts, 6 hinten links, 7 hinten rechts.
    // 3 und 4 sind zersprungen und bleiben immer dunkel, 6 ist durchgebrannt.
    static readonly int[] workingLeds = { 1, 0, 2, 7, 5 }; // die letzte fällt zuerst aus
    readonly float[] ledLevels = new float[8];

    /// <summary>Flackern der LEDs. Jede hat ihren eigenen Defekt, der Zufall hängt nur an der Spieluhr.</summary>
    void UpdateLeds()
    {
        float t = clock * cfg.ledFlicker * (flashes ? 1 : .2f);
        // Fabrikneu leuchten alle ruhig
        for (int i = 0; i < ledLevels.Length; i++)
            ledLevels[i] = FreshLook ? cfg.ledGlow * (.72f + .1f * Sin(botClock * 1.7f + i)) : 0;
        int working = Mathf.Clamp(Mathf.RoundToInt(cfg.ledWorking), 0, workingLeds.Length);
        for (int i = 0; i < working && !FreshLook; i++)
        {
            int led = workingLeds[i];
            ledLevels[led] = cfg.ledGlow * (cfg.ledFlicker <= 0 ? .8f : LedLevel(led, t));
        }
        if (materials != null)
            materials[12].SetFloatArray("_Leds", ledLevels);
    }

    static float LedLevel(int led, float t)
    {
        switch (led)
        {
            case 0: // Wackelkontakt: hektische Schübe, dazwischen dunkel
                return Jitter(led, t * .8f) > .38f && Jitter(led, t * 13) > .42f
                    ? .55f + .45f * Jitter(led, t * 21)
                    : .04f;
            case 1: // leuchtet meistens, setzt kurz aus
                return Jitter(led, t * 9) > .16f ? .85f : .1f;
            case 2: // fast tot, zündet nur kurz
                return Jitter(led, t * 1.1f) > .55f && Jitter(led, t * 17) > .55f ? .8f : 0;
            case 5: // summt schnell und fällt für Sekunden ganz aus
                return Jitter(led, t * .45f) > .45f ? .35f + .6f * Jitter(led, t * 24) : 0;
            default: // Unterspannung, glimmt auf und ab
                return .28f + .26f * Sin(t * 1.7f) * Sin(t * .63f + 1) + .1f * Jitter(led, t * 11);
        }
    }

    /// <summary>Sprunghafter Zufallswert von 0 bis 1, der sich t-mal je Sekunde ändert.</summary>
    static float Jitter(int led, float t) =>
        Mathf.Repeat(Sin(Mathf.Floor(t) * 12.9898f + led * 78.233f) * 43758.55f, 1);

    /// <summary>Eckige Schnalle auf der Brust. Der Shader füllt sie mit demselben Zustand wie die Kugel hinten.</summary>
    void DrawChestGauge(int suit)
    {
        float size = cfg.chestGauge;
        if (size > .01f)
            Put("chestCO2", 0, .345f, suit == 1 ? .247f : .214f, 0, 0, 0, size, size, size, true);
    }

    /// <summary>Risse im Winteranzug, sie werden mit dem Gesichtsausdruck schlimmer.</summary>
    void DrawRips()
    {
        if (faceStage >= FaceHurt)
            Part("tear10", 0, 0, 0, 0, 0);
        if (faceStage >= FaceWounded)
            Part("tear11", 0, 0, 0, 0, 0);
        if (faceStage >= FaceCritical)
            Part("tear12", 0, 0, 0, 0, 0);
    }
}
