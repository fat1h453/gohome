using UnityEngine;

// Tastatur und Touch-Eingabe.
public sealed partial class Fernlicht
{
#if UNITY_EDITOR
    /// <summary>Nur Prüfungen: lässt Tasten per Code drücken, damit echte Eingabe getestet werden kann.</summary>
    public static System.Func<KeyCode, bool> TestHeldKey;
    public static System.Func<KeyCode, bool> TestDownKey;
#endif

    /// <summary>Taste wurde in diesem Bild gedrückt.</summary>
    static bool Down(KeyCode key)
    {
#if UNITY_EDITOR
        if (TestDownKey != null)
            return TestDownKey(key);
#endif
        return Input.GetKeyDown(key);
    }

    /// <summary>1, solange eine Taste gehalten wird, sonst 0.</summary>
    static float Held(KeyCode key)
    {
#if UNITY_EDITOR
        if (TestHeldKey != null)
            return TestHeldKey(key) ? 1 : 0;
#endif
        return Input.GetKey(key) ? 1 : 0;
    }

    /// <summary>Lage des Touch-Steuerkreuzes ohne eigene Anpassung.</summary>
    static Rect MobilePadStandard()
    {
        Rect safe = Safe;
        float d = Mathf.Clamp(Mathf.Min(safe.width, safe.height) * .28f, 112f, 188f);
        return new Rect(safe.x + 18, safe.yMax - d - 18, d, d);
    }

    /// <summary>Fläche des Touch-Steuerkreuzes.</summary>
    Rect MobilePadRect()
    {
        HudElements();
        return HudRect(hudTouch, MobilePadStandard());
    }

    /// <summary>Fläche einer Touch-Taste. Die Tasten rechts folgen der Verschiebung des Steuerkreuzes gespiegelt.</summary>
    Rect MobileButtonRect(int index)
    {
        Rect safe = Safe;
        float side = Mathf.Clamp(Mathf.Min(safe.width, safe.height) * .115f, 64f, 96f),
            gap = 8f;
        // Pause, Debug und Statistik bleiben unverändert, damit das Menü immer erreichbar ist
        if (index == 6)
            return new Rect(safe.xMax - side - 16, safe.y + 16, side, side * .62f);
        if (index == 7)
            return new Rect(safe.xMax - side * 2 - 24, safe.y + 16, side, side * .62f);
        if (index == 8)
            return new Rect(safe.x + 16, safe.y + 16, side, side * .62f);
        if (index == 9) // Seestern platzieren
            return new Rect(safe.x + side + 24, safe.y + 16, side, side * .62f);
        if (index == 10) // Fäuste oder Handschuh
            return new Rect(safe.x + side * 2 + 32, safe.y + 16, side, side * .62f);
        Rect pad = MobilePadRect();
        side *= Min(hudTouch.Size, 1.4f);
        int col = index % 3,
            row = index / 3;
        return new Rect(
            safe.xMax - (pad.x - safe.x) - side - (2 - col) * (side + gap),
            pad.yMax - side - row * (side + gap),
            side,
            side
        );
    }

    /// <summary>Prüft, ob eine Berührung in einer Fläche liegt.</summary>
    bool TouchHit(Touch touch, Rect guiRect) =>
        guiRect.Contains(new Vector2(touch.position.x, Screen.height - touch.position.y));

    /// <summary>Öffnet oder schließt das Debug-Menü per Touch.</summary>
    void ToggleMobileDebug()
    {
        if (debugOpen)
            CloseTools();
        else if (state == StatePlaying || state == StatePaused)
            OpenTools();
    }

    /// <summary>Wertet Touch-Eingaben aus.</summary>
    void HandleMobileInput()
    {
        mobileMove = Vector2.zero;
        mobileLookDelta = Vector2.zero;
        mobileFireTap = false;
        mobileFire = mobileAim = mobileRun = mobileSneak = mobileJump = mobileUse = false;
        if (!Application.isMobilePlatform)
            return;
        Rect pad = MobilePadRect();
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            Vector2 guiPoint = new Vector2(touch.position.x, Screen.height - touch.position.y);
            if (touch.fingerId == mobileMoveFinger)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    mobileMoveFinger = -1;
                    mobileMove = Vector2.zero;
                }
                else
                    mobileMove = Vector2.ClampMagnitude(
                        (touch.position - mobileMoveStart) / Mathf.Max(40f, pad.width * .42f),
                        1f
                    );
                continue;
            }
            if (touch.fingerId == mobileLookFinger)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    mobileLookFinger = -1;
                else
                {
                    Vector2 delta = touch.position - mobileLookLast;
                    mobileLookDelta += new Vector2(delta.x, -delta.y) * (.012f * TouchScale());
                    mobileLookLast = touch.position;
                }
                continue;
            }
            if (touch.phase == TouchPhase.Began && pad.Contains(guiPoint))
            {
                mobileMoveFinger = touch.fingerId;
                mobileMoveStart = touch.position;
                continue;
            }
            if (touch.phase == TouchPhase.Began && TouchHit(touch, MobileButtonRect(6)))
            {
                if (debugOpen)
                {
                    ToggleMobileDebug();
                }
                else
                    Toggle();
                continue;
            }
            if (touch.phase == TouchPhase.Began && TouchHit(touch, MobileButtonRect(7)))
            {
                ToggleMobileDebug();
                continue;
            }
            if (touch.phase == TouchPhase.Began && TouchHit(touch, MobileButtonRect(8)))
            {
                if (state == StatePlaying)
                    skillStatsOpen = !skillStatsOpen;
                continue;
            }
            if (touch.phase == TouchPhase.Began && TouchHit(touch, MobileButtonRect(9)))
            {
                PlaceStar();
                continue;
            }
            if (
                (laser || rod)
                && touch.phase == TouchPhase.Began
                && TouchHit(touch, MobileButtonRect(10))
            )
            {
                NextItem(1, true);
                continue;
            }
            if (TouchHit(touch, MobileButtonRect(0)))
            {
                mobileFire = true;
                if (touch.phase == TouchPhase.Began)
                    mobileFireTap = true;
            }
            if (TouchHit(touch, MobileButtonRect(1)) && touch.phase == TouchPhase.Began)
                mobileJump = true;
            if (TouchHit(touch, MobileButtonRect(2)))
                mobileAim = true;
            if (TouchHit(touch, MobileButtonRect(3)) && touch.phase == TouchPhase.Began)
                mobileUse = true;
            if (TouchHit(touch, MobileButtonRect(4)))
                mobileSneak = true;
            if (TouchHit(touch, MobileButtonRect(5)))
                mobileRun = true;
            if (
                touch.phase == TouchPhase.Began
                && touch.position.x > Screen.width * .38f
                && !TouchHit(touch, MobileButtonRect(0))
                && !TouchHit(touch, MobileButtonRect(1))
                && !TouchHit(touch, MobileButtonRect(2))
                && !TouchHit(touch, MobileButtonRect(3))
                && !TouchHit(touch, MobileButtonRect(4))
                && !TouchHit(touch, MobileButtonRect(5))
            )
            {
                mobileLookFinger = touch.fingerId;
                mobileLookLast = touch.position;
            }
        }
    }

    /// <summary>Zeichnet eine Touch-Taste.</summary>
    void DrawMobileControl(Rect rect, string text, bool active = false)
    {
        Fit(rect, 90);
        DrawPlate(rect, active ? platePrimary : plateButton, .8f);
        Write(rect, text, 20, active ? Petrol : Cream, TextAnchor.MiddleCenter, true);
    }

    // Schlüssel der Beschriftungen
    static readonly string[] TouchLabels =
    {
        "touch.snow",
        "touch.jump",
        "touch.aim",
        "touch.use",
        "touch.sneak",
        "touch.run",
    };

    /// <summary>Zeichnet die Touch-Steuerung.</summary>
    void DrawMobileControls()
    {
        if (
            !Application.isMobilePlatform
            || characterEditorOpen
            || state != StatePlaying && state != StatePaused
        )
            return;
        HudElements();
        if (state == StatePlaying && HudShown(hudTouch))
        {
            Rect pad = MobilePadRect();
            Fit(pad, 188);
            DrawPlate(pad, plateWell, .5f);
            float radius = pad.width * .42f;
            Vector2 centre = pad.center + mobileMove * radius;
            DrawPlate(
                new Rect(
                    centre.x - radius * .34f,
                    centre.y - radius * .34f,
                    radius * .68f,
                    radius * .68f
                ),
                plateKnob,
                .8f
            );
            bool[] active =
            {
                mobileFire,
                mobileJump,
                mobileAim,
                mobileUse,
                mobileSneak,
                mobileRun,
            };
            for (int i = 0; i < 6; i++)
                DrawMobileControl(MobileButtonRect(i), Txt(TouchLabels[i]), active[i]);
            DrawMobileControl(MobileButtonRect(8), Txt("touch.stats"), skillStatsOpen);
            if (starOwned)
                DrawMobileControl(MobileButtonRect(9), Txt("touch.star"));
            if (laser || rod)
                DrawMobileControl(MobileButtonRect(10), Txt("touch.weapon"), HeldNow > 0);
        }
        uiAlpha = 1;
        DrawMobileControl(
            MobileButtonRect(6),
            Txt(state == StatePaused ? "touch.resume" : "touch.pause")
        );
        if (debugOpen)
            DrawMobileControl(MobileButtonRect(7), Txt("touch.debug"));
    }
}
