using UnityEngine;

// Spielzeit ab dem Aufschlag des Flugzeugs, je Kapitel und gesamt. Anzeige im Debug-Menü, Seite "Play Time".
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

    const float CrashImpact = 3.55f; // das Flugzeug schlägt auf (s ab Beginn der Absturzszene)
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

    /// <summary>Echte Zeit je Bild: ab dem Aufschlag, ohne Pause, Debug-Menü und Abschied. Die Simulationsrate zählt nicht.</summary>
    void CountPlayTime(float dt)
    {
        if (state == StateEditor || state == StatePaused || debugOpen || quitting || state == StateCrash && sceneTime < CrashImpact)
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
        PlayTimeRow("Play time since the crash (h:mm:ss)", total, 30, theme.accent);
        for (int i = 0; i < playSeconds.Length; i++)
            PlayTimeRow(PlayTimeNames[i], playSeconds[i], 20, i == PlayChapter ? theme.edge : Cream);
        ToolNote("Pauses, menus and the time before the crash do not count. Saving and loading keep it.");
        DrawGrid(("Reset play time", false, ResetPlayTime));
    }

    void PlayTimeRow(string title, float seconds, int size, Color color)
    {
        if (headSearch)
        {
            if (!Hits("Play time", title))
                return;
            HitFound();
        }
        float high = size * 1.6f;
        Write(At(12, settingRow, 520, high), title, Mathf.Min(size, 22), color);
        Write(At(540, settingRow, 200, high), PlayClock(seconds), size, color, TextAnchor.MiddleRight, bold: size > 22);
        settingRow += high + 4;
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
