using System.Collections.Generic;
using UnityEngine;

// Klangausgabe und Mischung.
public sealed partial class Fernlicht
{
    AudioSource audioOut; // Ausgang für Effekte
    AudioSource ambientOut; // Ausgang für Umgebung und Tiere
    AudioSource foley; // Ausgang für Figurengeräusche
    AudioSource[] breeze = new AudioSource[5]; // Umgebungsschleifen je Biom
    AudioSource[] channels = new AudioSource[6]; // Musik je Biom, 5 = Abspann
    Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); // alle Klänge nach Dateiname

    /// <summary>Liest einen gespeicherten Lautstärkewert.</summary>
    static float Pref(string id) => Mathf.Clamp01(PlayerPrefs.GetFloat("fernlicht." + id, 1));

    /// <summary>Kein Ton bei Testläufen: immer ohne Fenster (-batchmode), sonst mit dem Startparameter -mute.</summary>
    static bool Silent() =>
        Application.isBatchMode
        || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mute") >= 0;

    /// <summary>Überträgt die Lautstärkeregler auf die Tonausgänge.</summary>
    void ApplyMix()
    {
        AudioListener.volume = Silent() ? 0 : master;
        ambientOut.volume = nature;
        audioOut.volume = effects;
        foley.volume = bodySounds;
    }

    /// <summary>Speichert Lautstärken und Anzeigegrößen.</summary>
    void SaveMix()
    {
        PlayerPrefs.SetFloat("fernlicht.master", master);
        PlayerPrefs.SetFloat("fernlicht.music", music);
        PlayerPrefs.SetFloat("fernlicht.nature", nature);
        PlayerPrefs.SetFloat("fernlicht.effects", effects);
        PlayerPrefs.SetFloat("fernlicht.bodySounds", bodySounds);
        PlayerPrefs.SetFloat("fernlicht.compassScale", compassScale);
        PlayerPrefs.SetFloat("fernlicht.tabScale", tabScale);
        PlayerPrefs.SetFloat("fernlicht.debugScale", debugScale);
        PlayerPrefs.SetFloat("fernlicht.escapeScale", escapeScale);
        PlayerPrefs.SetFloat("fernlicht.dialogueScale", dialogueScale);
        PlayerPrefs.SetFloat("fernlicht.feedbackScale", feedbackScale);
        PlayerPrefs.SetFloat("fernlicht.characterScale", characterScale);
        PlayerPrefs.SetFloat("fernlicht.resultScale", resultScale);
        PlayerPrefs.SetFloat("fernlicht.textScale", textScale);
        PlayerPrefs.Save();
    }

    // Klänge der Spielfigur und Stimmen, Regler "bodySounds"
    static readonly HashSet<string> bodyClips = new HashSet<string>
    {
        "cold",
        "shiver",
        "burn",
        "panting",
        "well",
        "heal",
        "pain0",
        "pain1",
        "talk0",
        "talk1",
        "talk2",
        "old0",
        "old1",
        "old2",
        "radioTalk",
        "breath",
        "ouch",
        "jump",
        "respirator",
        "choke",
        // Stimme des Respawnkanisters
        "starHello",
        "starHug",
        "starBye",
        "snore",
        "stomach",
    };

    // Tiere und Umgebung, Regler "nature". Tierarten aus der speciesTable zählen immer dazu.
    static readonly HashSet<string> natureClips = new HashSet<string>
    {
        "monkeys",
        "frogs",
        "chirp",
        "splash",
        "fire",
        "bee",
        "fly",
        "parrot",
        "birdcall",
        "twig",
        "vine",
        "woodcreak",
        "woodpecker",
        "leafgust",
        "leaffall",
        "leafswirl",
        "leafrustle",
        "gust",
        "owl",
        "nightcall",
        "growlFar",
        "icewhistle",
        "icecrack",
        "wolfFar",
        "drips",
        "deepBubble",
        "sandhiss",
        "heatping",
        "buzzard",
        "dunesong",
        "coyote",
        "thunder0",
        "thunder1",
        "thunder2",
        "nightfall",
        "daybreak",
        "roosterCrow",
        // Waffen der Tiere, damit sie zum selben Regler gehören wie ihre Rufe
        "waspRocket",
        "rotorHum",
        "trackClank",
        "dragonRoar",
        "dragonWing",
        "owlKick",
        "tireDrift",
        "sawHands",
        "yetiLaugh",
        "squidHop",
        "squidBubbles",
        "bubblePop",
        "rocketHit",
        "flameFist",
        "kangHop",
        "kangLand",
        "kangKick",
        "kangOut",
        "snailBeep",
        "snailSquash",
    };

    /// <summary>Erkennt Tier- und Umgebungsklänge. "Atk" am Ende steht für den Angriffslaut einer Tierart.</summary>
    static bool IsNature(string id) =>
        natureClips.Contains(id)
        || speciesTable.ContainsKey(
            id.EndsWith("Atk", System.StringComparison.Ordinal)
                ? id.Substring(0, id.Length - 3)
                : id
        );

    /// <summary>
    /// Spielt einen Klang ohne Richtung auf dem passenden Ausgang ab: Figur, Umgebung oder Effekte.
    /// Für alles mit einem Ort in der Welt gibt es SoundAt.
    /// </summary>
    void Sound(string id, float volume)
    {
        if (!clips.TryGetValue(id, out var clip))
            return;
        if (id != "snore") // das Schnarchen ohne Ort gehört der Figur beim Verabschieden
            clip = Voiced(id, clip, ref volume);
        DuckFor(id, clip);
        if (bodyClips.Contains(id))
            foley.PlayOneShot(clip, volume * .52f);
        else if (IsNature(id))
            ambientOut.PlayOneShot(clip, volume * .63f);
        else
            audioOut.PlayOneShot(clip, volume * .63f * MenuVolume(id));
    }

    /// <summary>
    /// Mischt Musik und Umgebung, einmal pro Bild. k ist das Biom, 5 der Abspann.
    /// volume ist die Zielstärke der Musik und geht nachts gegen 0 (siehe Tick).
    /// </summary>
    /// <summary>Epische Actionmusik des Figureneditors (score7.wav, Tools/make_action_music.py), eine eigene Quelle neben den Biom-Kanälen.</summary>
    AudioSource adventure;

    /// <summary>Legt die Quelle der Editor-Musik an. Sie läuft immer mit und wird nur leise gezogen.</summary>
    void MakeAdventure()
    {
        adventure = gameObject.AddComponent<AudioSource>();
        adventure.clip = clips.TryGetValue("score7", out AudioClip tune) ? tune : null;
        adventure.loop = true;
        adventure.volume = 0;
        if (adventure.clip != null)
            adventure.Play();
    }

    /// <summary>Im Figureneditor spielt die Actionmusik statt der Biom-Musik.</summary>
    void MixAdventure(float dt, float volume)
    {
        if (adventure == null)
            MakeAdventure();
        float goal = Silent() ? 0 : volume * cfg.editorMusic;
        adventure.volume = Mathf.Lerp(adventure.volume, goal, dt * 1.72f);
    }

    void Mix(int k, float dt, float volume)
    {
        MixSoundscape(k, dt);
        for (int i = 0; i < channels.Length; i++)
        {
            musicLevel[i] = Mathf.Lerp(musicLevel[i], k == i ? volume : 0, dt * 1.72f);
            channels[i].volume = musicLevel[i] * Mathf.Lerp(.62f, 1, duck);
        }
    }
}
