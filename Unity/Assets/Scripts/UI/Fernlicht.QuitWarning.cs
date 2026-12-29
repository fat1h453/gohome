using UnityEngine;

// Warnung vor "Quit Game": Sie nennt den Zeitpunkt der letzten Speicherung am Terminal. "I'm good" beendet das Spiel,
// "Oh sh#@", Escape und B führen zurück. Die Auswahl liegt zuerst auf dem Weg zurück. Texte: Debug-Menü, Menus.
public sealed partial class Fernlicht
{
    bool quitAsk; // die Warnung ist offen

    /// <summary>Öffnet die Warnung. Mit "Warn before quitting" auf 0 beendet es das Spiel sofort.</summary>
    void AskQuit()
    {
        if (cfg.quitWarn < .5f)
            QuitGame();
        else
            quitAsk = true;
    }

    /// <summary>Die Zeilen unter "Last saved at": Datum und Uhrzeit wie am Terminal.</summary>
    (string day, string time) LastSaveLines()
    {
        if (savedAt == null)
            return (Txt(sessionStored ? "quit.unknown" : "quit.never"), "");
        var (date, time, zone) = DescribeMoment(savedAt.Value, false);
        return (date, time + "  " + zone);
    }

    void DrawQuitWarning(float scale)
    {
        Rect window = Place(720, 420, scale * cfg.quitWarnSize, new Vector2(.5f, .5f));
        DrawWindow(window, Txt("quit.title"));
        Write(At(30, 100, 660, 36), Txt("quit.last"), 26, Cream, TextAnchor.MiddleCenter);
        var (day, time) = LastSaveLines();
        Write(At(30, 148, 660, 52), day, savedAt == null ? 24 : 40, theme.accent, TextAnchor.MiddleCenter, true);
        Write(At(30, 204, 660, 34), time, 22, Cream, TextAnchor.MiddleCenter);
        // "Zurück" wird zuerst gezeichnet, damit die Auswahl dort beginnt
        if (MenuButton(At(370, 292, 310, 62), Txt("quit.back"), true, 24))
            quitAsk = false;
        if (MenuButton(At(40, 292, 310, 62), Txt("quit.good"), false, 24))
        {
            quitAsk = false;
            QuitGame();
        }
    }
}
