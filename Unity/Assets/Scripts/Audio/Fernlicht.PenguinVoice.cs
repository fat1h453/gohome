using System.Collections.Generic;
using UnityEngine;

// Der Inuit ist ein Pinguin: Seine menschlichen Laute werden beim Abspielen durch erzeugte Pinguinrufe ersetzt, je Anlass
// passend. Die Klänge behalten den alten Namen, damit Regler und Absenken gleich bleiben. Das Magenknurren bleibt.
// Regler: Debug-Seite "Penguin Voice".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float pinguTalkVolume = 1;
        public float pinguTalkPitch = 1;
        public float pinguAgonyVolume = 1;
        public float pinguAgonyPitch = 1;
        public float pinguAweVolume = 1;
        public float pinguAwePitch = 1;
        public float pinguGaspVolume = 1;
        public float pinguGaspPitch = 1;
        public float pinguGroanVolume = 1;
        public float pinguGroanPitch = 1;
        public float pinguSighVolume = 1;
        public float pinguSighPitch = 1;
        public float pinguStrainVolume = 1;
        public float pinguStrainPitch = 1;
        public float pinguSnoreVolume = 1;
        public float pinguSnorePitch = 1;
    }

    IEnumerable<Tool> PenguinVoiceTools()
    {
        const string page = "Penguin Voice";
        yield return Cfg(page, nameof(Tuning.pinguTalkVolume), "Talk: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguTalkPitch), "Talk: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguAgonyVolume), "Agony: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguAgonyPitch), "Agony: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguAweVolume), "Awe: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguAwePitch), "Awe: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguGaspVolume), "Gasp: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguGaspPitch), "Gasp: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguGroanVolume), "Groan: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguGroanPitch), "Groan: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguSighVolume), "Sigh: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguSighPitch), "Sigh: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguStrainVolume), "Strain: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguStrainPitch), "Strain: pitch", "x", .5f, 2);
        yield return Cfg(page, nameof(Tuning.pinguSnoreVolume), "Snore: volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.pinguSnorePitch), "Snore: pitch", "x", .5f, 2);
    }

    readonly Dictionary<string, (float pitch, AudioClip clip)> penguinClips = new Dictionary<string, (float, AudioClip)>();

    /// <summary>Ersetzt einen Laut des Inuit durch den Pinguinruf, alle anderen bleiben unverändert.</summary>
    AudioClip Voiced(string id, AudioClip clip, ref float volume)
    {
        float loud, pitch;
        if (id.Length == 4 && id.StartsWith("old", System.StringComparison.Ordinal))
            (loud, pitch) = (cfg.pinguTalkVolume, cfg.pinguTalkPitch);
        else if (id.StartsWith("inuitAgony", System.StringComparison.Ordinal))
            (loud, pitch) = (cfg.pinguAgonyVolume, cfg.pinguAgonyPitch);
        else
            switch (id)
            {
                case "friendAwe": (loud, pitch) = (cfg.pinguAweVolume, cfg.pinguAwePitch); break;
                case "friendGasp": (loud, pitch) = (cfg.pinguGaspVolume, cfg.pinguGaspPitch); break;
                case "friendGroan": (loud, pitch) = (cfg.pinguGroanVolume, cfg.pinguGroanPitch); break;
                case "friendSigh": (loud, pitch) = (cfg.pinguSighVolume, cfg.pinguSighPitch); break;
                case "friendStrain": (loud, pitch) = (cfg.pinguStrainVolume, cfg.pinguStrainPitch); break;
                case "snore": (loud, pitch) = (cfg.pinguSnoreVolume, cfg.pinguSnorePitch); break;
                default: return clip;
            }
        volume *= loud;
        if (!penguinClips.TryGetValue(id, out var made) || made.pitch != pitch)
            penguinClips[id] = made = (pitch, PenguinCall(id, clip.length, Mathf.Clamp(pitch, .5f, 2)));
        return made.clip;
    }

    /// <summary>
    /// Ein Ruf aus kurzen Stößen: obertonreiche Stimme mit schnellem Flattern (Krächzen). start und end sind die
    /// Grundtöne, calls die Zahl der Stöße, flutter deren Zittern in Hertz, rough der Rauschanteil.
    /// </summary>
    AudioClip PenguinCall(string id, float seconds, float pitch)
    {
        (float start, float end, int calls, float flutter, float rough, float loud) =
            id.StartsWith("old", System.StringComparison.Ordinal) ? (430f, 370f, 3 + (id[3] - '0') % 2, 38f, .1f, .5f)
            : id.StartsWith("inuitAgony", System.StringComparison.Ordinal) ? (690f, 420f, 2 + (id[id.Length - 1] - '0'), 24f, .22f, .62f)
            : id == "friendAwe" ? (340f, 720f, 1, 12f, .03f, .42f)
            : id == "friendGasp" ? (520f, 880f, 2, 46f, .14f, .5f)
            : id == "friendGroan" ? (270f, 180f, 2, 19f, .2f, .45f)
            : id == "friendSigh" ? (460f, 250f, 1, 9f, .16f, .34f)
            : id == "friendStrain" ? (330f, 390f, 5, 52f, .24f, .45f)
            : (150f, 210f, 2, 27f, .3f, .3f); // Schnarchen: Gurren ein, leises Pfeifen aus
        float length = Mathf.Max(.25f, seconds), slot = length / calls, phase = 0, last = 0;
        const int rate = 22050;
        var data = new float[Mathf.RoundToInt(length * rate)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            int n = Mathf.Min(calls - 1, (int)(t / slot));
            float part = (t - n * slot) / (slot * .82f);
            if (part >= 1)
                continue;
            float hz = Mathf.Lerp(start, end, part) * pitch * (1 + .06f * Sin(n * 2.4f) + .03f * Sin(t * 71));
            phase += hz / rate;
            float voice = 0;
            for (int k = 1; k <= 7; k++)
                voice += Sin(phase * k * 6.2831853f) * (k == 2 || k == 3 ? .8f : 1f / k);
            last = Mathf.Lerp(last, Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1, .5f);
            float shape = Mathf.Sin(Mathf.PI * Mathf.Sqrt(Mathf.Clamp01(part)));
            float shake = .55f + .45f * Sin(t * flutter * 6.2831853f);
            data[i] = Mathf.Clamp(loud * shape * shake * (voice * .42f + rough * last * 2), -1, 1);
        }
        var clip = AudioClip.Create(id, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void DrawPenguinVoiceTools()
    {
        ToolNote("Every human sound of the Inuit is a penguin call. The stomach growl stays.");
        DrawGrid(
            ("Test talk", false, () => Sound("old" + Time.frameCount % 3, .345f)),
            ("Test agony", false, () => Sound("inuitAgony" + Time.frameCount % 3, .9f)),
            ("Test awe", false, () => TestPenguin("friendAwe")),
            ("Test gasp", false, () => TestPenguin("friendGasp")),
            ("Test groan", false, () => TestPenguin("friendGroan")),
            ("Test sigh", false, () => TestPenguin("friendSigh")),
            ("Test strain", false, () => TestPenguin("friendStrain")),
            ("Test snore", false, () => SoundAt("snore", cfg.inuitSnore, x, y + 1, z))
        );
    }

    void TestPenguin(string id)
    {
        float volume = .7f;
        if (clips.TryGetValue(id, out AudioClip clip))
        {
            AudioClip call = Voiced(id, clip, ref volume);
            foley.PlayOneShot(call, volume);
        }
    }
}
