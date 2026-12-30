using UnityEngine;

// Spielzeit je Kapitel, zum Bewerten der Spieldauer. Anzeige im Debug-Menü, Seite "Quest".
// Liegt bewusst neben dem Spielstand: Nach einem Tod bleibt die wiederholte Zeit mitgezählt.
public sealed partial class Fernlicht
{
    static readonly string[] PlayTimeKeys =
    {
        "fernlicht.playTime.0",
        "fernlicht.playTime.1",
        "fernlicht.playTime.2",
        "fernlicht.playTime.3",
        "fernlicht.playTime.4",
        "fernlicht.playTime.5",
    };

    static readonly string[] PlayTimeNames =
    {
        "Jungle and antenna",
        "Castle, sea and gorillas",
        "Second castle and magnet",
        "Diamond",
        "Desert",
        "Return and ending",
    };

    readonly float[] playSeconds = new float[PlayTimeKeys.Length];

    /// <summary>Abschnitt, in dem die Figur laut Fortschritt gerade ist.</summary>
    int PlayChapter =>
        returnStage >= AtCourt ? 5
        : returnStage >= SeekingRadio ? 4
        : craft != CraftNone ? 3
        : inuitJailed ? 2
        : realmVisited ? 1
        : 0;

    /// <summary>Ein neues Spiel beginnt bei null.</summary>
    void LoadPlayTime(bool resume)
    {
        for (int i = 0; i < playSeconds.Length; i++)
        {
            if (!resume)
                PlayerPrefs.DeleteKey(PlayTimeKeys[i]);
            playSeconds[i] = PlayerPrefs.GetFloat(PlayTimeKeys[i], 0);
        }
    }

    /// <summary>Echte Zeit je Bild: ohne Titel, Pause, Debug-Menü und Abschied. Die Simulationsrate zählt nicht.</summary>
    void CountPlayTime(float dt)
    {
        if (state == StateEditor || state == StatePaused || debugOpen || quitting)
            return;
        int i = PlayChapter;
        playSeconds[i] += Mathf.Min(dt, .25f); // Ladehänger zählen nicht mit
        PlayerPrefs.SetFloat(PlayTimeKeys[i], playSeconds[i]);
    }

    static string PlayClock(float seconds)
    {
        int s = (int)seconds;
        return $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}";
    }

    void DrawPlayTime()
    {
        float total = 0;
        foreach (float seconds in playSeconds)
            total += seconds;
        ToolNote($"Play time {PlayClock(total)}  |  now: {PlayTimeNames[PlayChapter]}");
        for (int i = 0; i < playSeconds.Length; i++)
            ToolNote($"Play time {PlayTimeNames[i]}: {PlayClock(playSeconds[i])}");
        DrawGrid(("Reset play time", false, ResetPlayTime));
    }

    void ResetPlayTime()
    {
        for (int i = 0; i < playSeconds.Length; i++)
        {
            playSeconds[i] = 0;
            PlayerPrefs.DeleteKey(PlayTimeKeys[i]);
        }
    }
}
