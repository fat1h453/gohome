using UnityEngine;

// Controller-Eingabe. Belegung nach XInput, so meldet sich auch das Steam Deck unter Proton.
public sealed partial class Fernlicht
{
    const KeyCode PadA = KeyCode.JoystickButton0;
    const KeyCode PadB = KeyCode.JoystickButton1;
    const KeyCode PadX = KeyCode.JoystickButton2;
    const KeyCode PadY = KeyCode.JoystickButton3;
    const KeyCode PadLeftBumper = KeyCode.JoystickButton4;
    const KeyCode PadRightBumper = KeyCode.JoystickButton5;
    const KeyCode PadView = KeyCode.JoystickButton6;
    const KeyCode PadMenu = KeyCode.JoystickButton7;
    const KeyCode PadLeftStick = KeyCode.JoystickButton8;
    const KeyCode PadRightStick = KeyCode.JoystickButton9; // Seestern platzieren

    const float StickDeadZone = .18f; // Ruhebereich der Sticks
    const float TriggerPoint = .35f; // ab diesem Weg gilt ein Trigger als gedrückt

    bool usingPad; // zuletzt wurde der Controller benutzt
    Vector2 padMove; // linker Stick
    Vector2 padLook; // rechter Stick
    bool padAim; // linker Trigger
    bool padFire; // rechter Trigger oder rechte Schultertaste
    bool padFireTap; // Angriff frisch gedrückt
    bool padSprint; // Sprint über den linken Stick eingerastet
    Vector2 padDirection; // Steuerkreuz oder linker Stick als Menürichtung
    float padRepeat; // Zeit bis zur nächsten Wiederholung im Menü

    /// <summary>Liest den Controller einmal pro Bild und erkennt, welches Gerät gerade benutzt wird.</summary>
    void ReadGamepad(float dt)
    {
        padMove = Stick("Pad LX", "Pad LY");
        padLook = Stick("Pad RX", "Pad RY");
        padAim = Input.GetAxisRaw("Pad LT") > TriggerPoint;
        bool fire = Input.GetAxisRaw("Pad RT") > TriggerPoint || Input.GetKey(PadRightBumper);
        padFireTap = fire && !padFire;
        padFire = fire;
        if (Down(PadLeftStick))
            padSprint = !padSprint;
        if (padMove.sqrMagnitude < .04f)
            padSprint = false;

        Vector2 cross = new Vector2(Input.GetAxisRaw("Pad DX"), Input.GetAxisRaw("Pad DY"));
        bool button = false;
        for (KeyCode key = PadA; key <= PadRightStick; key++)
            button |= Input.GetKey(key);
        if (
            button
            || padAim
            || fire
            || padMove != Vector2.zero
            || padLook != Vector2.zero
            || cross.sqrMagnitude > .25f
        )
            usingPad = true;
        else if (
            Input.anyKeyDown
            || Abs(Input.GetAxisRaw("Mouse X")) + Abs(Input.GetAxisRaw("Mouse Y")) > .05f
        )
            usingPad = false;
        if (PickerOpen && characterEditorOpen && state != StatePaused && !debugOpen)
        {
            TickColorPicker(cross.sqrMagnitude > .25f ? cross : padMove, dt);
            // Drehen und Zoomen bleiben, die Pfeiltasten gehören hier dem Farbkreis
            if (!LeverBusy)
                TurnFigure(-padLook.x * 2.6f * Tempo(cfg.tempoTurn) * dt);
            ScopeByPad(padLook, dt);
            menuReset = menuNumber = false;
            menuAdjust = menuTab = 0;
            return;
        }
        ReadMenuPad(cross.sqrMagnitude > .25f ? cross : padMove, dt);
        if (characterEditorOpen && state != StatePaused && !debugOpen)
        {
            TurnFigureByKeys(padLook.x, dt);
            ScopeByPad(padLook, dt);
            if (launchTime < 0 && !debugOpen && (Down(PadX) || Down(KeyCode.R)))
                RandomLookPressed();
        }
    }

    /// <summary>Stick mit rundem Ruhebereich, damit langsames Gehen möglich bleibt.</summary>
    static Vector2 Stick(string horizontal, string vertical)
    {
        var raw = new Vector2(Input.GetAxisRaw(horizontal), Input.GetAxisRaw(vertical));
        float length = raw.magnitude;
        if (length < StickDeadZone)
            return Vector2.zero;
        return raw / length * Mathf.Clamp01((length - StickDeadZone) / (1 - StickDeadZone));
    }

    /// <summary>Kameradrehung aus dem rechten Stick. Kleine Ausschläge wirken feiner, Zielen langsamer.</summary>
    Vector2 PadLookDelta(float dt)
    {
        Vector2 look = padLook * (padLook.magnitude * dt * (padAim ? .55f : 1) * padSensitivity);
        return new Vector2(look.x * 3.1f, look.y * (invertY ? 2f : -2f));
    }
}
