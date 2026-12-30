using UnityEngine;

// Fortschritt des Schlusses, nachdem der Inuit seinen Fisch hat. Der Questschritt (stage) bleibt dabei auf StageRescue,
// ending zählt die Schritte danach. Beteiligte Dateien:
//   World/Fernlicht.IglooVisit.cs        Einladung, Weg des Inuit, Dialog am Tisch
//   Creatures/Fernlicht.BoulderRescue.cs Gorilla unter dem Riesenfelsen, Angelrute schleudert ihn weg
//   Creatures/Fernlicht.JunglePeace.cs   friedliche Dschungeltiere: Dank, Begrüßung, Schlaf
//   Creatures/Fernlicht.Companion.cs     der Gorilla folgt und kämpft mit
public sealed partial class Fernlicht
{
    const int EndingNone = 0;
    const int EndingInvited = 1; // Fisch abgegeben, der Inuit wartet im Iglu
    const int EndingTold = 2; // Dialog gehört: Im Dschungel liegt der Gorilla unter dem Felsen
    const int EndingFreed = 3; // der Felsen ist weg, die Tiere sind Freunde

    int ending = EndingNone;
    bool apeFollows = false; // der Gorilla begleitet die Spielfigur

    /// <summary>
    /// Ab hier greifen die Dschungeltiere nicht mehr an, ihre Nachtvarianten schlafen tief und ohne rote Augen. Welche
    /// Tiere gemeint sind, sagt Peaceful in Creatures/Fernlicht.JunglePeace.cs.
    /// </summary>
    bool JunglePeace => ending >= EndingTold;

    /// <summary>Teil des Spielstands, nur von SaveSession am Terminal aufgerufen.</summary>
    void SaveEnding()
    {
        PlayerPrefs.SetInt("fernlicht.ending", ending);
        PlayerPrefs.SetInt("fernlicht.apeFollows", apeFollows ? 1 : 0);
    }

    /// <summary>Liest den Schluss aus dem Spielstand oder beginnt ohne ihn.</summary>
    void LoadEnding(bool resume)
    {
        ending = resume
            ? Mathf.Clamp(PlayerPrefs.GetInt("fernlicht.ending", 0), EndingNone, EndingFreed)
            : EndingNone;
        apeFollows = resume && PlayerPrefs.GetInt("fernlicht.apeFollows", 0) == 1;
    }

    /// <summary>
    /// Bringt den Schluss mit dem Questschritt in Einklang. Alte Spielstände nach der früheren Rettung kennen ihn noch
    /// nicht, dort wartet der Inuit im Iglu.
    /// </summary>
    void SettleEnding(int code)
    {
        if (code == 0 || stage < StageRescue)
            ending = EndingNone;
        else
            ending = Mathf.Max(ending, EndingInvited);
        apeFollows &= ending == EndingFreed;
        ResetVisit();
        ResetJungle();
    }

    /// <summary>Springt zum Testen an eine Stelle des Schlusses und gibt die Ausrüstung, die man bis dahin hat.</summary>
    void JumpToEnding(int step)
    {
        coat = laser = true;
        rod = step < EndingFreed || !RodBreaks; // danach ist sie am Felsen zerbrochen
        if (!HasGrapple)
            GrantGrapple(true);
        stage = step == EndingNone ? StageFish : StageRescue;
        ending = step;
        apeFollows = false;
        boulderHold = step == EndingTold;
        ResetVisit();
        ResetJungle();
        Nearby();
    }

    /// <summary>Lautstärke eines Klangs aus diesem Teil des Spiels.</summary>
    void JungleSound(string id, float volume, float a, float b, float c)
    {
        if (cfg.jungleVolume > 0)
            SoundAt(id, volume * cfg.jungleVolume, a, b, c);
    }
}
