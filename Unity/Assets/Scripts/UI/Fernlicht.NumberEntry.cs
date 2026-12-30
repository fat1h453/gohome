using UnityEngine;

// Zahlenwerte der Optionen eintippen. Öffnen: Klick auf den Wert oder Y am ausgewählten Regler. Im Fenster wählt das
// Steuerkreuz die Ziffern, A drückt, X löscht, Y übernimmt, B bricht ab. Die Tastatur schreibt direkt. Der Wert wird
// in der Einheit der Anzeige eingegeben und auf die Grenzen des Reglers beschränkt.
public sealed partial class Fernlicht
{
    bool menuNumber; // Y wurde gedrückt
    bool numberOpen; // das Eingabefenster ist offen
    string numberKey; // Titel der Zeile, die gefragt hat
    string numberText = ""; // bisher getippte Ziffern mit Vorzeichen
    string numberNote; // Zusatz unter den Grenzen
    int numberWas,
        numberLow,
        numberHigh;
    int? numberDone; // bestätigte Eingabe, die ihre Zeile noch abholt
    int numberReturn = -1; // Auswahl vor dem Öffnen

    /// <summary>Das zuletzt gemeldete Element ist mit dem Controller ausgewählt.</summary>
    bool LastFocused =>
        usingPad && Event.current.type == EventType.Repaint && menuFocus == menuBuild.Count - 1;

    /// <summary>Anzeige eines Werts, die ein Klick zum Eintippen öffnet. Die Auswahl des Controllers überspringt sie.</summary>
    bool NumberPlate(Rect area, string text, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        DrawPlate(area, plateWell);
        float pad = 6 * uiScale;
        Write(
            new Rect(area.x + pad, area.y, area.width - pad * 2, area.height),
            text,
            19,
            color,
            anchor
        );
        return GUI.Button(area, GUIContent.none, GUIStyle.none);
    }

    void AskNumber(string key, int now, int low, int high, string note = null)
    {
        numberOpen = true;
        numberKey = key;
        numberText = "";
        numberNote = note;
        numberWas = now;
        numberLow = low;
        numberHigh = high;
        numberDone = null;
        numberReturn = menuFocus;
        menuNumber = menuSubmit = false;
        Sound("uiOk", .5f);
    }

    /// <summary>Liefert einmal die bestätigte Zahl für die Zeile key.</summary>
    bool TakeNumber(string key, out int typed)
    {
        typed = numberDone ?? 0;
        if (numberOpen || numberDone == null || numberKey != key)
            return false;
        numberDone = null;
        return true;
    }

    /// <summary>Verwirft Fenster und Eingabe, wenn das Menü schließt.</summary>
    void DropNumber()
    {
        numberOpen = resolutionOpen = false;
        numberDone = null;
        numberReturn = -1;
        // Auch eine wartende Tastenbelegung, sonst finge sie die nächste Taste im Spiel ab
        waitingForStatsKey = waitingForRespawnKey = false;
        waitingForWeaponKey = 0;
    }

    void CancelNumber()
    {
        numberOpen = false;
        Sound("uiBack", .5f);
    }

    void EndNumber()
    {
        numberOpen = false;
        if (int.TryParse(numberText, out int typed))
            numberDone = Mathf.Clamp(typed, numberLow, numberHigh);
    }

    void TypeDigit(int digit)
    {
        if (numberText.TrimStart('-').Length < 5)
            numberText += (char)('0' + digit);
    }

    void EraseDigit()
    {
        if (numberText.Length > 0)
            numberText = numberText.Substring(0, numberText.Length - 1);
    }

    void FlipSign()
    {
        if (numberLow < 0)
            numberText = numberText.StartsWith("-") ? numberText.Substring(1) : "-" + numberText;
    }

    void CatchNumberKeys()
    {
        Event e = Event.current;
        if (e.type != EventType.KeyDown)
            return;
        KeyCode key = e.keyCode;
        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
            TypeDigit(key - KeyCode.Alpha0);
        else if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9)
            TypeDigit(key - KeyCode.Keypad0);
        else if (key == KeyCode.Backspace || key == KeyCode.Delete)
            EraseDigit();
        else if (key == KeyCode.Minus || key == KeyCode.KeypadMinus)
            FlipSign();
        else if (key == KeyCode.Return || key == KeyCode.KeypadEnter)
            EndNumber();
        else
            return;
        e.Use();
    }

    void DrawNumberEntry(float scale)
    {
        CatchNumberKeys();
        if (!numberOpen)
            return;
        Rect window = Place(420, 510, scale * cfg.numberSize, new Vector2(.5f, .5f));
        DrawWindow(window, numberKey);
        Rect shown = At(60, 76, 300, 50);
        DrawPlate(shown, plateWell);
        Write(
            shown,
            numberText.Length > 0 ? numberText : numberWas.ToString(),
            30,
            numberText.Length > 0 ? theme.accent : theme.quiet,
            TextAnchor.MiddleCenter,
            true
        );
        Write(
            At(20, 130, 380, 26),
            Txt("number.range", numberLow, numberHigh)
                + (numberNote == null ? "" : "   " + numberNote),
            17,
            theme.quiet,
            TextAnchor.MiddleCenter
        );
        // Reihen 1 2 3, 4 5 6, 7 8 9, Vorzeichen 0 Löschen
        for (int i = 0; i < 9; i++)
            if (MenuButton(At(60 + i % 3 * 102, 164 + i / 3 * 58, 96, 52), (i + 1).ToString()))
                TypeDigit(i + 1);
        if (numberLow < 0 && MenuButton(At(60, 338, 96, 52), Txt("number.sign")))
            FlipSign();
        if (MenuButton(At(162, 338, 96, 52), "0"))
            TypeDigit(0);
        if (MenuButton(At(264, 338, 96, 52), Txt("number.delete")))
            EraseDigit();
        if (MenuButton(At(40, 408, 164, 52), Txt("number.cancel")))
            numberOpen = false;
        if (MenuButton(At(216, 408, 164, 52), Txt("number.ok"), true))
            EndNumber();
        DrawHints(At(10, 472, 400, 24), Txt("number.hint.pad"), Txt("number.hint.keys"));
        if (Event.current.type != EventType.Repaint)
            return;
        if (menuReset)
        {
            menuReset = false;
            EraseDigit();
        }
        if (menuNumber)
        {
            menuNumber = false;
            EndNumber();
        }
    }
}
