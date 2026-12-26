using System;
using UnityEngine;

// Seite Texts im Debug-Menü: alle Texte aus UI/Fernlicht.Texts.cs mit Textfeld und Reset.
// Dazu der Tastaturfokus der Textfelder, damit Tippen keine Menütasten auslöst.
public sealed partial class Fernlicht
{
    int textGroup; // gewählte Gruppe auf der Seite Texts
    int typingFrame = -9; // letztes Bild, in dem ein Textfeld den Fokus hatte
    bool leaveField; // das Textfeld gibt den Fokus beim nächsten Zeichnen ab

    /// <summary>Ein Textfeld des Debug-Menüs hat den Fokus. Buchstabentasten gehören dann dem Text.</summary>
    bool TypingText => debugOpen && Time.frameCount - typingFrame <= 2;

    /// <summary>Zeichnet Gruppen und Textfelder.</summary>
    void DrawTextTools()
    {
        ReleaseField();
        for (int i = 0; i < textGroups.Length; i++)
            if (GridButton(i, textGroups[i], i == textGroup, 7))
            {
                textGroup = i;
                leaveField = true;
            }
        EndGrid(textGroups.Length, 7);
        ToolNote(
            textGroups[textGroup] == TextFeedback
                ? "(voice) comments are only heard. Switch on \"Show spoken comments\" below to see them as bubbles."
                : "Enter adds a line break. {0} and {1} are filled in by the game. Steam Deck keyboard: STEAM + X."
        );
        foreach (TextEntry entry in Texts())
            if (entry.group == textGroups[textGroup])
                DrawText(entry);
        NoteField();
    }

    /// <summary>Zeile mit Beschreibung, Textfeld und Zurücksetzen. Sie wächst mit der Länge des Textes.</summary>
    void DrawText(TextEntry entry)
    {
        const float width = 526;
        GUIStyle style = uiSkin.textArea;
        style.fontSize = Mathf.RoundToInt(19 * uiScale);
        writing.text = entry.Text;
        float row = settingRow,
            height = Max(34, style.CalcHeight(writing, width * uiScale) / uiScale);
        settingRow += height + 8;
        bool changed = entry.Changed;
        if (changed)
            Fill(At(0, row, 4, height), theme.edge);
        Color color =
            entry.broken ? Coral
            : changed ? theme.edge
            : entry.Own ? theme.accent
            : Cream;
        Write(At(12, row, 248, 34), entry.label, 19, color);

        Rect area = At(272, row, width, height);
        bool focus = Focused(area);
        GUI.SetNextControlName(entry.control);
        string next = GUI.TextArea(area, entry.Text, 400, style);
        if (focus)
        {
            DrawFocus(area);
            if (menuSubmit)
            {
                menuSubmit = false;
                GUI.FocusControl(entry.control);
            }
            if (menuReset)
                next = entry.standard;
        }
        if (PlateButton(At(810, row + 1, 74, 32), "Reset", false, 17))
            next = entry.standard;
        if (next != entry.Text)
            entry.Text = next.Replace("\r", "");
    }

    /// <summary>
    /// Nimmt den Textfeldern den Fokus, wenn man Escape oder B gedrückt oder daneben geklickt hat. Muss vor den
    /// Textfeldern laufen: Ein angeklicktes Feld holt sich den Fokus danach selbst.
    /// </summary>
    void ReleaseField()
    {
        if (leaveField || Event.current.rawType == EventType.MouseDown)
            GUIUtility.keyboardControl = 0;
        leaveField = false;
    }

    /// <summary>Merkt sich, ob eines der gerade gezeichneten Textfelder den Fokus hat.</summary>
    void NoteField()
    {
        if (
            Event.current.type == EventType.Repaint
            && GUIUtility.keyboardControl != 0
            && GUI.GetNameOfFocusedControl().StartsWith(TextControl, StringComparison.Ordinal)
        )
            typingFrame = Time.frameCount;
    }

    /// <summary>Verlässt das Textfeld, ohne das Menü zu schließen. Liefert false, wenn keines den Fokus hat.</summary>
    bool LeaveField()
    {
        if (!TypingText)
            return false;
        leaveField = true;
        typingFrame = -9;
        return true;
    }
}
