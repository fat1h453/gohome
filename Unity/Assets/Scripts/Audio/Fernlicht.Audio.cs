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

    /// <summary>Überträgt die Lautstärkeregler auf die Tonausgänge.</summary>
    void ApplyMix()
    {
        AudioListener.volume = master;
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

    /// <summary>Spielt einen Klang auf dem passenden Ausgang ab: Figur, Umgebung oder Effekte.</summary>
    void Sound(string id, float volume)
    {
        if (!clips.TryGetValue(id, out var clip))
            return;
        if (
            id == "cold"
            || id == "shiver"
            || id == "burn"
            || id == "panting"
            || id == "well"
            || id == "heal"
            || id == "pain0"
            || id == "pain1"
            || id == "talk0"
            || id == "talk1"
            || id == "talk2"
            || id == "old0"
            || id == "old1"
            || id == "old2"
            || id == "radioTalk"
            || id == "breath"
            || id == "ouch"
            || id == "jump"
        )
            foley.PlayOneShot(clip, volume * .52f);
        else if (
            id == "monkeys"
            || id == "frogs"
            || id == "fox"
            || id == "gorilla"
            || id == "gorillaAtk"
            || id == "foxAtk"
            || id == "wolfAtk"
            || id == "crabAtk"
            || id == "beetleAtk"
            || id == "chirp"
            || id == "splash"
            || id == "fire"
            || id == "squirrel"
            || id == "wolf"
            || id == "crab"
            || id == "beetle"
            || id == "bee"
            || id == "fly"
        )
            ambientOut.PlayOneShot(clip, volume * .63f);
        else
            audioOut.PlayOneShot(clip, volume * .63f);
    }

    /// <summary>Blendet Musik und Umgebungsklang zum aktuellen Biom über.</summary>
    void Mix(int k, float dt, float volume)
    {
        float nightLevel = Mathf.Lerp(.58f, 1f, daylight);
        for (int i = 0; i < 5; i++)
            breeze[i].volume = Mathf.Lerp(
                breeze[i].volume,
                k == i
                    ? nature
                        * nightLevel
                        * (state == StatePaused ? .09f : (i == 2 || i == 3 ? .47f : .32f))
                    : 0,
                dt * 1.1f
            );
        for (int i = 0; i < channels.Length; i++)
            channels[i].volume = Mathf.Lerp(channels[i].volume, k == i ? volume : 0, dt * 1.72f);
    }
}
