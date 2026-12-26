using UnityEngine;

// Schritt- und Landegeräusche der Spielfigur je Untergrund. Laub im Herbstbiom hat eigene Klänge für Gehen, Rennen,
// Schleichen und Landen, jeweils in mehreren Fassungen aus Tools/generate_sounds.py.
public sealed partial class Fernlicht
{
    /// <summary>Fassungen eines Geräuschs. Dieselbe ist nie zweimal hintereinander zu hören.</summary>
    class SoundSet
    {
        readonly (string id, float volume)[] sounds;
        int last = -1;

        public SoundSet(params (string id, float volume)[] sounds)
        {
            this.sounds = sounds;
        }

        public (string id, float volume) Next()
        {
            // Aus allen Fassungen außer der letzten wählen
            int pick = Random.Range(0, last < 0 ? sounds.Length : sounds.Length - 1);
            if (last >= 0 && pick >= last)
                pick++;
            last = pick;
            return sounds[pick];
        }
    }

    // Lautstärken nach Messung gegen die Herbstschleife (A-bewertet, 1,5 bis 7 kHz): Gehen 8 dB und Rennen 10 dB
    // darüber, Schleichen 7 dB unter dem Gehen. Früher lag ein Schritt gleichauf mit der Schleife und ging darin unter.
    readonly SoundSet leafWalk = new SoundSet(
        ("leafWalk0", .39f),
        ("leafWalk1", .46f),
        ("leafWalk2", .44f),
        ("leafWalk3", .43f),
        ("leafWalk4", .4f),
        ("leafstep", .68f), // die beiden älteren Aufnahmen sind leiser ausgesteuert
        ("leaves", .6f)
    );
    readonly SoundSet leafRun = new SoundSet(
        ("leafRun0", .48f),
        ("leafRun1", .51f),
        ("leafRun2", .5f),
        ("leafRun3", .54f),
        ("leafRun4", .55f)
    );
    readonly SoundSet leafSneak = new SoundSet(
        ("leafSneak0", .24f),
        ("leafSneak1", .28f),
        ("leafSneak2", .26f),
        ("leafSneak3", .25f)
    );
    readonly SoundSet leafLand = new SoundSet(("leafLand0", .7f), ("leafLand1", .67f));
    int leafStir = 5; // Laufschritte, bis hinter der Figur wieder Laub aufwirbelt

    /// <summary>Schrittgeräusch passend zu Untergrund und Gangart.</summary>
    void StepSound()
    {
        if (y < -.96f)
            Sound("splash", sneak ? .087f : .29f);
        else if (biome == BiomeAutumn)
            LeafStep();
        else
            Sound(
                biome == BiomeSnow ? (Sin(gait) > 0 ? "snowstep" : "snow")
                    : biome == BiomeDesert ? "sand"
                    : "step",
                sneak ? .087f : .29f
            );
    }

    void LeafStep()
    {
        bool running = !sneak && sprintBlend > .5f;
        (string id, float volume) = (
            sneak ? leafSneak
            : running ? leafRun
            : leafWalk
        ).Next();
        Sound(id, volume * Random.Range(.88f, 1.08f));
        if (!running || --leafStir > 0)
            return;
        leafStir = Random.Range(6, 11);
        SoundAt("leafswirl", .4f, x - Sin(dir) * 1.5f, y + .3f, z - Cos(dir) * 1.5f);
    }

    /// <summary>Geräusch beim Aufkommen nach Sprung oder Fall.</summary>
    void LandingSound()
    {
        if (y >= -.96f && biome == BiomeAutumn)
        {
            (string id, float volume) = leafLand.Next();
            Sound(id, volume);
        }
        else
            Sound(y < -.99f ? "splash" : "step", .65f);
    }
}
