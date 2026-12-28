using UnityEngine;

// Wechsel zwischen Fäusten, Schneeball-Handschuh und Angel, sobald die Figur sie besitzt: Mausrad, drei Tasten
// (Vorgabe 1 bis 3, in den Optionen einstellbar), Steuerkreuz links und rechts am Controller oder die Touch-Taste.
// Die Angel benutzt man wie eine Waffe mit der Angriffstaste, siehe Fernlicht.Fishing.cs.
// Beim Wechsel zieht sie den Handschuh aus oder an, siehe GestureGlove und GestureUnglove in Fernlicht.Gestures.cs.
public sealed partial class Fernlicht
{
    bool gloveOn = true; // der Handschuh sitzt auf der Hand, nur von Bedeutung, wenn laser gilt
    bool wheelSwap = true; // Mausrad wechselt
    KeyCode fistKey = KeyCode.Alpha1,
        gloveKey = KeyCode.Alpha2,
        rodKey = KeyCode.Alpha3;
    int waitingForWeaponKey; // die Optionen warten auf eine Taste: 1 = Fäuste, 2 = Handschuh, 3 = Angel, 0 = nein
    float swapReady; // ab dieser Spieluhr sind die Hände wieder frei
    float crossBefore; // Steuerkreuz des letzten Bildes

    const int HeldFists = 0,
        HeldGlove = 1,
        HeldRod = 2;
    bool rodInHand; // die Angel ist ausgerüstet, nur von Bedeutung, wenn rod gilt

    /// <summary>Die Angel liegt in den Händen statt auf dem Rücken.</summary>
    bool RodWorn => rod && rodInHand;

    /// <summary>Die Figur besitzt den Handschuh und trägt ihn gerade.</summary>
    bool GloveWorn => laser && gloveOn && !RodWorn;

    int HeldNow =>
        RodWorn ? HeldRod
        : GloveWorn ? HeldGlove
        : HeldFists;

    bool Owns(int item) => item == HeldGlove ? laser : item != HeldRod || rod;

    /// <summary>Beim Umziehen kann die Figur nicht angreifen.</summary>
    bool SwappingHands => clock < swapReady && swapReady - clock < 9;

    void LoadWeaponKeys()
    {
        fistKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.fistKey", (int)KeyCode.Alpha1);
        gloveKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.gloveKey", (int)KeyCode.Alpha2);
        rodKey = (KeyCode)PlayerPrefs.GetInt("fernlicht.rodKey", (int)KeyCode.Alpha3);
        wheelSwap = PlayerPrefs.GetInt("fernlicht.wheelSwap", 1) == 1;
    }

    void SaveWeaponKeys()
    {
        PlayerPrefs.SetInt("fernlicht.fistKey", (int)fistKey);
        PlayerPrefs.SetInt("fernlicht.gloveKey", (int)gloveKey);
        PlayerPrefs.SetInt("fernlicht.rodKey", (int)rodKey);
        PlayerPrefs.SetInt("fernlicht.wheelSwap", wheelSwap ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Liest die Eingaben zum Wechseln, einmal je Bild und nur im laufenden Spiel.</summary>
    void ReadWeaponSwitch()
    {
        if (OnShell || courtScene>0 || ejecting) return;
        float cross = Input.GetAxisRaw("Pad DX"),
            wheel = wheelSwap && !Application.isMobilePlatform ? Input.mouseScrollDelta.y : 0;
        bool left = cross < -.5f && crossBefore >= -.5f,
            right = cross > .5f && crossBefore <= .5f;
        crossBefore = cross;
        if (Down(fistKey))
            Wield(HeldFists);
        else if (Down(gloveKey))
            Wield(HeldGlove);
        else if (Down(rodKey))
            Wield(HeldRod);
        else if (left || right)
            NextItem(right ? 1 : -1, false);
        else if (Abs(wheel) > .05f)
            NextItem(wheel > 0 ? -1 : 1, true);
    }

    /// <summary>Nimmt den nächsten Gegenstand, den die Figur besitzt. round: nach dem letzten kommt der erste.</summary>
    void NextItem(int step, bool round)
    {
        for (int i = 1; i < 3; i++)
        {
            int item = HeldNow + step * i;
            if (!round && (item < 0 || item > HeldRod))
                return;
            item = (item + 6) % 3;
            if (!Owns(item) || item == HeldGlove && GloveLocked)
                continue;
            Wield(item);
            return;
        }
    }

    /// <summary>Zieht den Handschuh an oder aus.</summary>
    void WearGlove(bool on) => Wield(on ? HeldGlove : HeldFists);

    /// <summary>Wechselt, was die Figur in den Händen hält, wenn sie gerade frei sind.</summary>
    void Wield(int item)
    {
        if (
            !Owns(item)
            || item == HeldNow
            || SwappingHands
            || attack > .1f
            || grapple > 0
            || Visiting
            || Flinging
            || Casting
            || catchTime > 0
        )
            return;
        if (item == HeldGlove && GloveLocked)
        {
            CastleHint("feedback.gloveLocked");
            return;
        }
        rodInHand = item == HeldRod;
        if (item != HeldRod)
            gloveOn = item == HeldGlove;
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
            // Dieselbe Taste zweimal würde einen Gegenstand unerreichbar machen, dann tauschen die Tasten
            KeyCode old = WeaponKey(waitingForWeaponKey);
            for (int i = 1; i <= 3; i++)
                if (i != waitingForWeaponKey && WeaponKey(i) == key)
                    WeaponKey(i) = old;
            WeaponKey(waitingForWeaponKey) = key;
            SaveWeaponKeys();
        }
        waitingForWeaponKey = 0;
        Event.current.Use();
    }

    ref KeyCode WeaponKey(int item)
    {
        if (item == 1)
            return ref fistKey;
        if (item == 2)
            return ref gloveKey;
        return ref rodKey;
    }

    static string KeyName(KeyCode key) =>
        key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9
            ? ((int)key - (int)KeyCode.Alpha0).ToString()
            : key.ToString();

    /// <summary>Zeile der Optionen mit den drei Tasten.</summary>
    void DrawWeaponKeys()
    {
        string[] names = { "options.fistKey", "options.gloveKey", "options.rodKey" };
        for (int i = 1; i <= 3; i++)
        {
            float left = 28 + (i - 1) * 286;
            Write(At(left, optionTop, 146, 42), Txt(names[i - 1]), 20, Cream);
            string label = waitingForWeaponKey == i ? Txt("menu.pressKey") : KeyName(WeaponKey(i));
            if (!MenuButton(At(left + 148, optionTop + 2, 124, 38), label))
                continue;
            waitingForWeaponKey = i;
            waitingForStatsKey = waitingForRespawnKey = false;
        }
    }
}
