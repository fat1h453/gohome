using UnityEngine;

// Sprinten und Schleichen wahlweise halten oder umschalten, für Tastatur, Controller und Touch gleich.
//
// Umschalten: Ein Druck schaltet ein, der nächste aus. Sprinten endet auch beim Stehenbleiben. Sprinten, Schleichen
// und Springen lösen einander ab, damit die Figur nie in der Hocke feststeckt.
public sealed partial class Fernlicht
{
    const float SprintRest = .3f; // so lange darf die Figur stehen, ohne dass der Sprint endet (s)

    bool sprintToggle; // Option: Sprinten umschalten statt halten
    bool crouchToggle; // Option: Schleichen umschalten statt halten
    bool sprintLatched; // Sprint ist eingerastet
    bool crouchLatched; // Schleichen ist eingerastet
    bool sprintPressed = true; // Taste war schon im letzten Bild unten
    bool crouchPressed = true;
    float sprintIdle; // Sekunden ohne Bewegung

    /// <summary>
    /// Macht aus den gehaltenen Tasten die Wünsche für InputFrame. Einmal je Bild im laufenden Spiel.
    /// </summary>
    void StepToggles(
        bool sprint,
        bool crouch,
        bool leap,
        bool moving,
        float dt,
        out bool run,
        out bool low
    )
    {
        bool sprintTap = sprint && !sprintPressed,
            crouchTap = crouch && !crouchPressed;
        sprintPressed = sprint;
        crouchPressed = crouch;
        if (sprintTap)
        {
            sprintLatched = sprintToggle && !sprintLatched;
            sprintIdle = 0;
        }
        if (crouchTap)
            crouchLatched = crouchToggle && !crouchLatched;
        else if (sprintTap || leap)
            crouchLatched = false;
        if (crouchLatched)
            sprintLatched = false;
        sprintIdle = moving ? 0 : sprintIdle + dt;
        if (sprintIdle > SprintRest)
            sprintLatched = false;
        // Wird die Option im Spiel abgeschaltet, darf nichts eingerastet bleiben
        sprintLatched &= sprintToggle;
        crouchLatched &= crouchToggle;
        run = sprintToggle ? sprintLatched : sprint;
        low = crouchToggle ? crouchLatched : crouch;
    }

    /// <summary>
    /// Außerhalb des Spiels: Tasten, die noch gehalten werden, zählen danach nicht als neuer Druck. B schließt
    /// zum Beispiel das Pausemenü und schleicht zugleich. Eine Pause behält den Zustand, alles andere löst ihn.
    /// </summary>
    void RestToggles()
    {
        sprintPressed = crouchPressed = true;
        if (state != StatePaused)
            sprintLatched = crouchLatched = false;
    }
}
