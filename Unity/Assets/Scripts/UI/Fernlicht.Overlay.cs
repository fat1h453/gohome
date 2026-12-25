using System.Globalization;
using UnityEngine;

// Menüs, Optionen und Bildschirmanzeigen.
public sealed partial class Fernlicht
{
    GUIStyle caption; // Schriftstil für Beschriftungen
    GUIStyle exit; // Schriftstil für Schaltflächen

    /// <summary>Fängt den Mauszeiger ein oder gibt ihn frei.</summary>
    void Lock(bool enabledLock)
    {
        if (Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        Cursor.lockState = enabledLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabledLock;
    }

    /// <summary>Schieberegler von 0 bis 1 im Optionsmenü.</summary>
    float OptionSlider(string title, float val, float top)
    {
        GUI.Label(new Rect(27, top, 160, 40), title, caption);
        return MenuSlider(new Rect(198, top + 14, 211, 22), val, 0, 1);
    }

    /// <summary>Ältere Variante des Schiebereglers. Wird derzeit nirgends aufgerufen.</summary>
    float Slider(string title, float val, int index)
    {
        float top = 30 + index * 52;
        GUI.Label(new Rect(31, top, 160, 40), title, caption);
        return MenuSlider(new Rect(198, top + 14, 211, 22), val, 0, 1);
    }

    /// <summary>Zeichnet den Kompass am oberen Bildrand.</summary>
    void DrawCompass()
    {
        if (state != StatePlaying)
            return;
        if (hudFont == null)
            hudFont = Font.CreateDynamicFontFromOSFont(new string[] { "Bahnschrift", "Arial" }, 12);
        float scale =
            Mathf.Clamp(Mathf.Min(Screen.width / 1440f, Screen.height / 810f), .62f, 1.3f)
            * compassScale;
        float width = 360 * scale,
            height = 52 * scale,
            left = (Screen.width - width) * .5f,
            top = 15 * scale;
        var old = GUI.color;
        var oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(
            roll * Mathf.Rad2Deg,
            new Vector2(Screen.width * .5f, top + height * .5f)
        );
        float head = camY + 1.43f - crouch * .31f - injury * .125f;
        GUI.matrix =
            Matrix4x4.Translate(
                new Vector3(
                    Mathf.Clamp(Mathf.Sin(pan) * 8f * scale, -10f * scale, 10f * scale),
                    Mathf.Clamp((cy - head) * 9f, -12f, 12f) * scale,
                    0
                )
            ) * GUI.matrix;
        GUI.color = new Color(1f, .72f, .2f, .58f);
        GUI.DrawTexture(
            new Rect(left + 8 * scale, top + height - 2 * scale, width - 16 * scale, 1.1f * scale),
            Texture2D.whiteTexture
        );
        GUI.color = new Color(1f, .68f, .16f, .28f);
        GUI.DrawTexture(
            new Rect(left + 18 * scale, top + 7 * scale, width - 36 * scale, .8f * scale),
            Texture2D.whiteTexture
        );
        float degrees = Mathf.Repeat(yaw * Mathf.Rad2Deg, 360),
            center = left + width * .5f;
        for (int bearingTick = 0; bearingTick < 360; bearingTick += 10)
        {
            float relative = Mathf.DeltaAngle(degrees, bearingTick);
            if (Mathf.Abs(relative) > 60)
                continue;
            float px = center + relative * (width - 70 * scale) / 120f;
            if (px < left + 19 * scale || px > left + width - 19 * scale)
                continue;
            bool major = bearingTick % 30 == 0;
            GUI.color = major ? new Color(1f, .82f, .36f, .78f) : new Color(1f, .68f, .2f, .34f);
            GUI.DrawTexture(
                new Rect(
                    px - .65f * scale,
                    top + (major ? 17 : 22) * scale,
                    1.3f * scale,
                    (major ? 15 : 7) * scale
                ),
                Texture2D.whiteTexture
            );
            if (major)
            {
                float bearing = bearingTick;
                string label =
                    bearing == 0
                        ? "N"
                        : (
                            bearing == 90
                                ? "E"
                                : (bearing == 180 ? "S" : (bearing == 270 ? "W" : ""))
                        );
                var style = new GUIStyle(GUI.skin.label)
                {
                    font = hudFont,
                    fontSize = Mathf.RoundToInt(11 * scale * textScale),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                };
                style.normal.textColor = new Color(1f, .91f, .58f, .96f);
                GUI.Label(
                    new Rect(px - 12 * scale, top + 2 * scale, 24 * scale, 14 * scale),
                    label,
                    style
                );
            }
        }
        GUI.color = new Color(.32f, 1f, 1f, .98f);
        GUI.DrawTexture(
            new Rect(center - 1.25f * scale, top + 8 * scale, 2.5f * scale, 27 * scale),
            Texture2D.whiteTexture
        );
        var heading = new GUIStyle(GUI.skin.label)
        {
            font = hudFont,
            fontSize = Mathf.RoundToInt(12 * scale * textScale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
        };
        heading.normal.textColor = new Color(1f, .94f, .66f, .96f);
        GUI.Label(
            new Rect(left + width - 63 * scale, top + 29 * scale, 48 * scale, 17 * scale),
            degrees.ToString("000.0", CultureInfo.InvariantCulture) + "°",
            heading
        );
        GUI.color = new Color(1f, .69f, .18f, .42f);
        GUI.DrawTexture(
            new Rect(left + 10 * scale, top + 10 * scale, 2 * scale, 7 * scale),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(left + 10 * scale, top + 10 * scale, 8 * scale, 1.2f * scale),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(left + width - 12 * scale, top + 10 * scale, 2 * scale, 7 * scale),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(left + width - 18 * scale, top + 10 * scale, 8 * scale, 1.2f * scale),
            Texture2D.whiteTexture
        );
        GUI.color = old;
        GUI.matrix = oldMatrix;
    }

    /// <summary>Von Unity aufgerufen: zeichnet alle Menüs und Anzeigen.</summary>
    void OnGUI()
    {
        int oldLabelSize = GUI.skin.label.fontSize,
            oldButtonSize = GUI.skin.button.fontSize;
        GUI.skin.label.fontSize = Mathf.Max(10, Mathf.RoundToInt(14 * textScale));
        GUI.skin.button.fontSize = Mathf.Max(10, Mathf.RoundToInt(14 * textScale));
        if (IntroRunning)
            DrawIntro();
        else
        {
            BeginMenu(MenuKind());
            DrawOverlayGUI();
            EndMenu();
            DrawMobileControls();
        }
        GUI.skin.label.fontSize = oldLabelSize;
        GUI.skin.button.fontSize = oldButtonSize;
    }

    /// <summary>Kennung des offenen Menüs samt Seite, siehe BeginMenu.</summary>
    int MenuKind() =>
        debugOpen ? 100 + toolPage
        : characterEditorOpen ? 50
        : state * 10 + (state == StatePaused ? escapePage : 0);

    /// <summary>Zeichnet je nach Spielzustand Debug-Menü, Figureneditor, Endbildschirme oder Optionen.</summary>
    void DrawOverlayGUI()
    {
        if (debugOpen)
        {
            DrawDebugMenu();
            return;
        }
        if (characterEditorOpen)
        {
            DrawCharacterEditor();
            return;
        }
        if (caption == null)
        {
            caption = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(18 * textScale),
                alignment = TextAnchor.MiddleLeft,
            };
            caption.normal.textColor = new Color(1, .943f, .825f);
            exit = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(18 * textScale) };
        }
        caption.fontSize = Mathf.RoundToInt(18 * textScale);
        exit.fontSize = Mathf.RoundToInt(18 * textScale);
        if (state == StatePlaying && (projector > 0))
            DrawSkillStats();
        if (state == StateFinished)
        {
            var oldMatrix = GUI.matrix;
            var endColorBackup = GUI.color;
            float endScale = Min(
                Min(Screen.width / 640f, Screen.height / 460f) * resultScale,
                Min(Screen.width / 600f, Screen.height / 410f) * .96f
            );
            GUI.matrix =
                GUI.matrix
                * Matrix4x4.TRS(
                    new Vector3(
                        Screen.width * .5f - 300 * endScale,
                        Screen.height * .5f - 205 * endScale,
                        0
                    ),
                    Quaternion.identity,
                    new Vector3(endScale, endScale, 1)
                );
            GUI.color = new Color(.035f, .09f, .12f, .93f);
            GUI.DrawTexture(new Rect(0, 0, 600, 410), Texture2D.whiteTexture);
            GUI.color = endColorBackup;
            var title = new GUIStyle(caption)
            {
                fontSize = Mathf.RoundToInt(34 * textScale),
                alignment = TextAnchor.MiddleCenter,
            };
            var message = new GUIStyle(caption)
            {
                fontSize = Mathf.RoundToInt(19 * textScale),
                alignment = TextAnchor.MiddleCenter,
            };
            GUI.Label(new Rect(35, 48, 530, 62), "You're safe", title);
            GUI.Label(new Rect(45, 116, 510, 48), "You made it through every biome.", message);
            if (MenuButton(new Rect(85, 225, 200, 52), "Restart Game", exit))
                RestartGame();
            if (MenuButton(new Rect(315, 225, 200, 52), "Quit Game", exit))
            {
                SaveMix();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            GUI.matrix = oldMatrix;
            return;
        }
        if (state == StateDead)
        {
            var deathMatrix = GUI.matrix;
            var deathColor = GUI.color;
            float deathScale = Min(
                Min(Screen.width / 640f, Screen.height / 460f) * resultScale,
                Min(Screen.width / 600f, Screen.height / 410f) * .96f
            );
            GUI.matrix =
                GUI.matrix
                * Matrix4x4.TRS(
                    new Vector3(
                        Screen.width * .5f - 300 * deathScale,
                        Screen.height * .5f - 205 * deathScale,
                        0
                    ),
                    Quaternion.identity,
                    new Vector3(deathScale, deathScale, 1)
                );
            GUI.color = new Color(.055f, .035f, .045f, .95f);
            GUI.DrawTexture(new Rect(0, 0, 600, 410), Texture2D.whiteTexture);
            GUI.color = deathColor;
            var deathTitle = new GUIStyle(caption)
            {
                fontSize = Mathf.RoundToInt(38 * textScale),
                alignment = TextAnchor.MiddleCenter,
            };
            var deathMessage = new GUIStyle(caption)
            {
                fontSize = Mathf.RoundToInt(19 * textScale),
                alignment = TextAnchor.MiddleCenter,
            };
            GUI.Label(new Rect(35, 55, 530, 70), "You Died", deathTitle);
            GUI.Label(new Rect(45, 133, 510, 42), "Would you like to try again?", deathMessage);
            if (MenuButton(new Rect(85, 225, 200, 52), "Restart Game", exit))
                RestartGame();
            if (MenuButton(new Rect(315, 225, 200, 52), "Quit Game", exit))
            {
                SaveMix();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            GUI.matrix = deathMatrix;
            return;
        }
        if (state != StatePaused)
        {
            DrawBalloon();
            return;
        }
        var original = GUI.matrix;
        float scale = Min(1.25f, Min(Screen.width / 480f, Screen.height / 620f)) * escapeScale;
        scale = Min(scale, Min(Screen.width / 444f, Screen.height / 600f) * .96f);
        GUI.matrix =
            original
            * Matrix4x4.TRS(
                new Vector3(Screen.width * .5f - 222 * scale, Screen.height * .5f - 300 * scale, 0),
                Quaternion.identity,
                new Vector3(scale, scale, 1)
            );
        var oldColor = GUI.color;
        GUI.color = new Color(.054f, .124f, .154f, .965f);
        GUI.DrawTexture(new Rect(0, 0, 444, 600), Texture2D.whiteTexture);
        GUI.color = oldColor;
        GUI.Label(new Rect(24, 7, 396, 28), "OPTIONS", caption);
        escapePage = MenuTabs(
            new Rect(20, 40, 404, 38),
            escapePage,
            new string[] { "AUDIO", "INTERFACE SIZE" },
            2
        );
        if (escapePage == 0)
        {
            master = OptionSlider("Master", master, 96);
            music = OptionSlider("Music", music, 148);
            effects = OptionSlider("Effects", effects, 200);
            nature = OptionSlider("Ambience", nature, 252);
            bodySounds = OptionSlider("Character", bodySounds, 304);
            ApplyMix();
            if (MenuButton(new Rect(31, 518, 184, 48), "Restart Game", exit))
                RestartGame();
            if (MenuButton(new Rect(229, 518, 184, 48), "Quit game", exit))
            {
                SaveMix();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
        else
        {
            escapeScroll = BeginMenuScroll(
                new Rect(16, 84, 412, 410),
                escapeScroll,
                new Rect(0, 0, 410, 486)
            );
            float beforeCompass = compassScale,
                beforeTab = tabScale,
                beforeDebug = debugScale,
                beforeEscape = escapeScale,
                beforeDialogue = dialogueScale,
                beforeFeedback = feedbackScale,
                beforeCharacter = characterScale,
                beforeResult = resultScale,
                beforeText = textScale;
            compassScale = .6f + OptionSlider("Compass", (compassScale - .6f), 8) * 1.0f;
            tabScale = .6f + OptionSlider("Tab popup", (tabScale - .6f), 56) * 1.0f;
            debugScale = .6f + OptionSlider("Debug menu", (debugScale - .6f), 104) * 1.0f;
            escapeScale = .6f + OptionSlider("Escape menu", (escapeScale - .6f), 152) * 1.0f;
            dialogueScale =
                .6f + OptionSlider("Dialogue bubbles", (dialogueScale - .6f), 200) * 1.0f;
            feedbackScale = .6f + OptionSlider("Feedback popup", (feedbackScale - .6f), 248) * 1.0f;
            characterScale =
                .6f + OptionSlider("Character setup", (characterScale - .6f), 296) * 1.0f;
            resultScale =
                .6f + OptionSlider("End and death screens", (resultScale - .6f), 344) * 1.0f;
            textScale = .7f + OptionSlider("Interface text", (textScale - .7f) / .8f, 392) * .8f;
            EndMenuScroll();
            if (MenuButton(new Rect(31, 518, 184, 48), "Reset sizes", exit))
            {
                compassScale =
                    tabScale =
                    debugScale =
                    escapeScale =
                    dialogueScale =
                    feedbackScale =
                    characterScale =
                    resultScale =
                    textScale =
                        1f;
                escapeScroll = Vector2.zero;
                SaveMix();
            }
            if (MenuButton(new Rect(229, 518, 184, 48), "Close", exit))
            {
                SaveMix();
                Toggle();
            }
            if (
                beforeCompass != compassScale
                || beforeTab != tabScale
                || beforeDebug != debugScale
                || beforeEscape != escapeScale
                || beforeDialogue != dialogueScale
                || beforeFeedback != feedbackScale
                || beforeCharacter != characterScale
                || beforeResult != resultScale
                || beforeText != textScale
            )
                SaveMix();
        }
        GUI.matrix = original;
    }
}
