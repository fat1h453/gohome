using UnityEngine;

// Tastatur und Touch-Eingabe.
public sealed partial class Fernlicht
{
    /// <summary>Taste wurde in diesem Bild gedrückt.</summary>
    static bool Down(KeyCode key) => Input.GetKeyDown(key);

    /// <summary>1, solange eine Taste gehalten wird, sonst 0.</summary>
    static float Held(KeyCode key) => Input.GetKey(key) ? 1 : 0;

    /// <summary>Fläche des Touch-Steuerkreuzes.</summary>
    Rect MobilePadRect()
    {
        float d = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .28f, 112f, 188f);
        return new Rect(18, Screen.height - d - 18, d, d);
    }

    /// <summary>Fläche einer Touch-Taste.</summary>
    Rect MobileButtonRect(int index)
    {
        float side = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .115f, 64f, 96f),
            gap = 8f;
        if (index < 6)
        {
            int col = index % 3,
                row = index / 3;
            return new Rect(
                Screen.width - 18 - side - (2 - col) * (side + gap),
                Screen.height - 18 - side - (row * (side + gap)),
                side,
                side
            );
        }
        if (index == 6)
            return new Rect(Screen.width - side - 16, 16, side, side * .62f);
        if (index == 7)
            return new Rect(Screen.width - side * 2 - 24, 16, side, side * .62f);
        return new Rect(16, 16, side, side * .62f);
    }

    /// <summary>Prüft, ob eine Berührung in einer Fläche liegt.</summary>
    bool TouchHit(Touch touch, Rect guiRect) =>
        guiRect.Contains(new Vector2(touch.position.x, Screen.height - touch.position.y));

    /// <summary>Öffnet oder schließt das Debug-Menü per Touch.</summary>
    void ToggleMobileDebug()
    {
        if (debugOpen)
        {
            CaptureChanges();
            FlushTools();
            debugOpen = false;
            state = debugResumeState;
            Lock(state == StatePlaying);
        }
        else if (state == StatePlaying || state == StatePaused)
        {
            debugBefore = ToolValues();
            debugResumeState = state;
            debugOpen = true;
            state = StatePaused;
            Lock(false);
        }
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
                    mobileLookDelta += new Vector2(delta.x, -delta.y) * .012f;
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
        Color old = GUI.color;
        GUI.color = active ? new Color(.25f, .82f, .75f, .86f) : new Color(.035f, .12f, .16f, .66f);
        GUI.Box(rect, GUIContent.none);
        GUI.color = Color.white;
        if (mobileButtonStyle == null)
            mobileButtonStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
        mobileButtonStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(rect.width * .2f, 13, 22));
        mobileButtonStyle.normal.textColor = new Color(.94f, 1f, .98f, .97f);
        GUI.Label(rect, text, mobileButtonStyle);
        GUI.color = old;
    }

    /// <summary>Zeichnet die Touch-Steuerung.</summary>
    void DrawMobileControls()
    {
        if (
            !Application.isMobilePlatform
            || characterEditorOpen
            || state != StatePlaying && state != StatePaused
        )
            return;
        Color old = GUI.color;
        if (state == StatePlaying)
        {
            Rect pad = MobilePadRect();
            GUI.color = new Color(.03f, .12f, .16f, .34f);
            GUI.Box(pad, GUIContent.none);
            GUI.color = new Color(.45f, .9f, .86f, .45f);
            float radius = pad.width * .42f;
            Vector2 center = pad.center + mobileMove * radius;
            GUI.DrawTexture(
                new Rect(
                    center.x - radius * .34f,
                    center.y - radius * .34f,
                    radius * .68f,
                    radius * .68f
                ),
                Texture2D.whiteTexture
            );
            GUI.color = old;
            string[] labels = { "SNOW", "JUMP", "AIM", "USE", "SNEAK", "RUN" };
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
                DrawMobileControl(MobileButtonRect(i), labels[i], active[i]);
            GUI.color = new Color(1f, 1f, 1f, .56f);
            GUI.Label(
                new Rect(Screen.width * .38f, Screen.height * .54f, Screen.width * .4f, 30),
                "DRAG TO LOOK"
            );
            GUI.color = old;
            DrawMobileControl(MobileButtonRect(8), "STATS", skillStatsOpen);
        }
        DrawMobileControl(MobileButtonRect(6), state == StatePaused ? "RESUME" : "PAUSE");
        if (debugOpen)
            DrawMobileControl(MobileButtonRect(7), "DEBUG");
    }
}
