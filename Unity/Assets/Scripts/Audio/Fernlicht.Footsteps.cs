using UnityEngine;

// Schritt- und Landegeräusche der Spielfigur je Untergrund. Laub im Herbstbiom hat eigene Klänge für Gehen, Rennen,
// Schleichen und Landen, jeweils in mehreren Fassungen aus Tools/generate_sounds.py.
public sealed partial class Fernlicht
{
    /// <summary>Fassungen eines Geräuschs, alle gleich laut. Die beiden zuletzt gehörten kommen nicht gleich wieder.</summary>
    class SoundSet
    {
        readonly float volume;
        readonly string[] ids;
        int last = -1;
        int beforeLast = -1;

        public SoundSet(float volume, params string[] ids)
        {
            this.volume = volume;
            this.ids = ids;
        }

        public (string id, float volume) Next()
        {
            int pick;
            do pick = Random.Range(0, ids.Length);
            while (pick == last || (ids.Length > 3 && pick == beforeLast));
            beforeLast = last;
            last = pick;
            return (ids[pick], volume);
        }
    }

    // Die Klänge sind je Gangart gleich laut ausgesteuert. Lautstärken nach Messung (A-bewertet, lauteste 50 ms):
    // Gehen 3 bis 5 dB über den Schneeschritten, Rennen 2 dB lauter, Schleichen 7 dB leiser als Gehen.
    readonly SoundSet leafWalk = new SoundSet(
        .73f,
        "leafWalk0",
        "leafWalk1",
        "leafWalk2",
        "leafWalk3",
        "leafWalk4",
        "leafstep",
        "leaves"
    );
    readonly SoundSet leafRun = new SoundSet(
        .9f,
        "leafRun0",
        "leafRun1",
        "leafRun2",
        "leafRun3",
        "leafRun4"
    );
    readonly SoundSet leafSneak = new SoundSet(
        .32f,
        "leafSneak0",
        "leafSneak1",
        "leafSneak2",
        "leafSneak3"
    );
    readonly SoundSet leafLand = new SoundSet(.95f, "leafLand0", "leafLand1");
    int leafStir = 3; // Laufschritte, bis hinter der Figur wieder Laub nachrieselt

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
        // Einzelne aufgewirbelte Blätter fallen zurück. Der Windstoß "leafswirl" passt hier nicht: Er dauert drei
        // Sekunden, lag beim Rennen also fast durchgehend als Rauschen über den Schritten.
        leafStir = Random.Range(2, 5);
        SoundAt(leafSneak.Next().id, .35f, x - Sin(dir) * 1.5f, y + .1f, z - Cos(dir) * 1.5f);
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
