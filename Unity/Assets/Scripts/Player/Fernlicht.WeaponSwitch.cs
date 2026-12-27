using UnityEngine;

// Wechsel zwischen Fäusten und Schneeball-Handschuh, sobald die Figur den Handschuh besitzt: Mausrad, zwei Tasten
// (Vorgabe 1 und 2, in den Optionen einstellbar), Steuerkreuz links und rechts am Controller oder die Touch-Taste.
// Beim Wechsel zieht sie den Handschuh aus oder an, siehe GestureGlove und GestureUnglove in Fernlicht.Gestures.cs.
public sealed partial class Fernlicht
{
    bool gloveOn = true; // der Handschuh sitzt auf der Hand, nur von Bedeutung, wenn laser gilt
    bool wheelSwap = true; // Mausrad wechselt
    KeyCode fistKey = KeyCode.Alpha1,
        gloveKey = KeyCode.Alpha2;
    int waitingForWeaponKey; // die Optionen warten auf eine Taste: 1 = Fäuste, 2 = Handschuh, 0 = nein
    float swapReady; // ab dieser Spieluhr sind die Hände wieder frei
    float crossBefore; // Steuerkreuz des letzten Bildes

    /// <summary>Die Figur besitzt den Handschuh und trägt ihn gerade.</summary>
    bool GloveWorn => laser && gloveOn;

    /// <summary>Beim Umziehen kann die Figur nicht angreifen.</summary>
    bool SwappingHands => clock < swapReady && swapReady - clock < 9;

    void LoadWeaponKeys()
    {
        fistKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.fistKey", (int)KeyCode.Alpha1);
        gloveKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.gloveKey", (int)KeyCode.Alpha2);
        wheelSwap = PlayerPrefs.GetInt("fernlicht.wheelSwap", 1) == 1;
    }

    void SaveWeaponKeys()
    {
        PlayerPrefs.SetInt("fernlicht.fistKey", (int)fistKey);
        PlayerPrefs.SetInt("fernlicht.gloveKey", (int)gloveKey);
        PlayerPrefs.SetInt("fernlicht.wheelSwap", wheelSwap ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Liest die Eingaben zum Wechseln, einmal je Bild und nur im laufenden Spiel.</summary>
    void ReadWeaponSwitch()
    {
        float cross = Input.GetAxisRaw("Pad DX"),
            wheel = wheelSwap && !Application.isMobilePlatform ? Input.mouseScrollDelta.y : 0;
        bool left = cross < -.5f && crossBefore >= -.5f,
            right = cross > .5f && crossBefore <= .5f;
        crossBefore = cross;
        if (Down(fistKey) || left)
            WearGlove(false);
        else if (Down(gloveKey) || right)
            WearGlove(true);
        else if (Abs(wheel) > .05f)
            WearGlove(!gloveOn);
    }

    /// <summary>Zieht den Handschuh an oder aus, wenn die Hände frei sind.</summary>
    void WearGlove(bool on)
    {
        if (
            !laser
            || on == gloveOn
            || SwappingHands
            || attack > .1f
            || grapple > 0
            || Visiting
            || Flinging
            || catchTime > 0
        )
            return;
        if (on && GloveLocked)
        {
            CastleHint("feedback.gloveLocked");
            return;
        }
        gloveOn = on;
        swapReady = clock + cfg.gloveSwapTime;
        Sound("snowThrow", .22f);
        Sound("bootPress", .2f);
    }

    /// <summary>Nimmt in den Optionen die nächste Taste für Fäuste oder Handschuh. Escape bricht ab.</summary>
    void CatchWeaponKey()
    {
        if (waitingForWeaponKey == 0 || Event.current.type != EventType.KeyDown)
            return;
        KeyCode key = Event.current.keyCode;
        if (key == KeyCode.None)
            return;
        if (key != KeyCode.Escape)
        {
            // Dieselbe Taste für beides würde den Handschuh unerreichbar machen, dann tauschen die Tasten
            if (waitingForWeaponKey == 1)
            {
                if (key == gloveKey)
                    gloveKey = fistKey;
                fistKey = key;
            }
            else
            {
                if (key == fistKey)
                    fistKey = gloveKey;
                gloveKey = key;
            }
            SaveWeaponKeys();
        }
        waitingForWeaponKey = 0;
        Event.current.Use();
    }

    static string KeyName(KeyCode key) =>
        key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9
            ? ((int)key - (int)KeyCode.Alpha0).ToString()
            : key.ToString();

    /// <summary>Zeile der Optionen mit beiden Tasten.</summary>
    void DrawWeaponKeys()
    {
        for (int i = 1; i <= 2; i++)
        {
            float left = i == 1 ? 28 : 430;
            Write(
                At(left, optionTop, 214, 42),
                Txt(i == 1 ? "options.fistKey" : "options.gloveKey"),
                20,
                Cream
            );
            string label =
                waitingForWeaponKey == i
                    ? Txt("menu.pressKey")
                    : KeyName(i == 1 ? fistKey : gloveKey);
            if (!MenuButton(At(i == 1 ? 180 : 652, optionTop + 2, 220, 38), label))
                continue;
            waitingForWeaponKey = i;
            waitingForStatsKey = waitingForRespawnKey = false;
        }
    }
}
