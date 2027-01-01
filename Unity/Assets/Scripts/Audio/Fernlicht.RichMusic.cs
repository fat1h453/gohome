using System.Collections.Generic;
using UnityEngine;

// "Reiche Fahrzeuge Musik": ein eigenes, erzeugtes Lounge-Stück für die Stadt auf dem Autoplaneten. Es ersetzt dort die
// frühere Flugmusik. Regler: Debug-Seite "Highway".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float richFadeIn = 2; // s
        public float richFadeOut = 2; // s
        public float richFrom = -30; // Beginn des Stadtbereichs, m ab der Ankunft in der Stadt
    }

    IEnumerable<Tool> RichTools()
    {
        const string page = "Highway";
        yield return Cfg(page, nameof(Tuning.richFadeIn), "Rich city music: fade in", "s", .1f, 10);
        yield return Cfg(page, nameof(Tuning.richFadeOut), "Rich city music: fade out", "s", .1f, 10);
        yield return Cfg(page, nameof(Tuning.richFrom), "Rich city area begins", "m", -100, 200);
    }

    bool InRichTown => InYard && barrierBroken && bike == Bike.City && HeroPoint.z - CarFloor.z - CityZ >= cfg.richFrom;

    /// <summary>
    /// Acht Takte mit 104 Schlägen je Minute: wandernder Bass, weiche Septakkorde, gezupfte Melodie und Besen. Alle Töne
    /// klingen innerhalb der Schleife aus, deshalb knackt die Naht nicht.
    /// </summary>
    AudioClip RichTune()
    {
        const int rate = 22050;
        const float beat = 60f / 104;
        var data = new float[Mathf.RoundToInt(32 * beat * rate)];
        void Note(float at, float length, int midi, float loud, float bright, float decay)
        {
            float hz = 440 * Mathf.Pow(2, (midi - 69) / 12f);
            int from = (int)(at * beat * rate), count = (int)(length * beat * rate);
            for (int i = 0; i < count && from + i < data.Length; i++)
            {
                float t = (float)i / rate, w = 6.2831853f * hz * t;
                float fade = Mathf.Min(1, t * 120) * Mathf.Min(1, (count - i) / (rate * .02f)) * Mathf.Exp(-decay * t);
                data[from + i] += loud * fade * (Mathf.Sin(w) + bright * Mathf.Sin(2 * w) + .4f * bright * Mathf.Sin(3 * w));
            }
        }
        // Cmaj7, Am7, Dm7, G7, zweimal
        int[][] chords = { new[] { 60, 64, 67, 71 }, new[] { 57, 60, 64, 67 }, new[] { 62, 65, 69, 72 }, new[] { 55, 59, 62, 65 } };
        int[] tune = { 76, 79, 83, 79, 76, 72, 74, 76, 77, 81, 84, 81, 79, 77, 74, 71 };
        for (int bar = 0; bar < 8; bar++)
        {
            int[] chord = chords[bar % 4];
            float start = bar * 4;
            int root = chord[0] - 24;
            int[] walk = { root, root + 7, root + 10, root + 7 };
            for (int q = 0; q < 4; q++)
                Note(start + q, .92f, walk[q], .2f, .35f, 3);
            foreach (int n in chord)
            {
                Note(start, 1.6f, n, .045f, .15f, 1.4f);
                Note(start + 2.5f, 1.2f, n, .04f, .15f, 2);
            }
            for (int q = 0; q < 2; q++)
            {
                int n = tune[(bar * 2 + q) % tune.Length];
                Note(start + 2 * q + .5f, .8f, n, .075f, .25f, 4);
                Note(start + 2 * q + 1.16f, .5f, n - 3, .05f, .25f, 6);
            }
            for (int q = 0; q < 8; q++) // Besen, leicht verschoben
            {
                float at = start + q * .5f + (q % 2) * .12f;
                int from = (int)(at * beat * rate);
                for (int i = 0; i < rate / 16 && from + i < data.Length; i++)
                    data[from + i] += (q % 2 == 0 ? .022f : .04f) * Mathf.Exp(-i * 70f / rate) * (Mathf.Repeat(Mathf.Sin((from + i) * 12.9898f) * 43758.5f, 2) - 1);
            }
        }
        var clip = AudioClip.Create("musicRich", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
