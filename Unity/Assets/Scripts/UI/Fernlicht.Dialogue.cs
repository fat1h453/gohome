using UnityEngine;

// Sprechblasen, Hinweise und Tastenanzeige.
public sealed partial class Fernlicht
{
    int syllable = 0; // zuletzt gespielte Silbe
    float conversation = 0; // Anteil der Gesprächskamera
    int bubbleId = -1; // gezeigte Sprechblase oder -1
    float speechTimer = 0; // Restzeit der Sprechblase
    float speechLength = 0; // Gesamtdauer der Sprechblase
    float bxScreen = 0; // Bildschirmposition der Sprechblase
    float byScreen = 0;
    float bOpacity = 0; // Deckkraft der Sprechblase
    float bSize = 1; // Größe der Sprechblase
    int speaker = 0; // Sprecher: 0 = Spielfigur, 1 = Inuit, 2 = Funk
    readonly Texture2D[] balloons = new Texture2D[14]; // vorbereitete Sprechblasen

    /// <summary>Kurzer Kommentar mit Stimme, auf Wunsch als Sprechblase mit Text.</summary>
    void Feedback(string message, float duration, bool vocal, bool dialogue = false)
    {
        feedbackTimer = duration;
        showFeedbackText = dialogue;
        if (dialogue)
        {
            feedbackText = message;
            bubbleId = -1;
            speechTimer = 0;
            bOpacity = 0;
            speaker = 1;
        }
        else if (speechTimer <= 0)
            speaker = 0;
        chatter = vocal ? .13f : .41f;
    }

    /// <summary>Zeigt eine vorbereitete Sprechblase (Satz0 bis Satz13).</summary>
    void Speak(int number)
    {
        bubbleId = number;
        chatter = 0;
        feedbackTimer = 0;
        showFeedbackText = false;
        speechLength =
            number == 4
                ? 2.16f
                : (
                    number == 8
                        ? 1.57f
                        : (
                            number == 6
                                ? 2.54f
                                : (number == 9 ? 2.15f : (number == 5 ? 3.16f : 2.81f))
                        )
                );
        speechTimer = speechLength;
        speaker = number == 7 ? 2 : ((number >= 4 && number <= 6) || number == 9 ? 1 : 0);
    }

    /// <summary>Berechnet die Bildschirmposition der Sprechblase.</summary>
    void BubblePose(float aspect)
    {
        bOpacity = 0;
        if (feedbackTimer <= 0 && (speechTimer <= 0 || bubbleId < 0))
            return;
        float px = x,
            py = y + 2.19f - crouch * .39f - injury * .19f,
            pz = z;
        if (state == StateCrash)
        {
            float k = 1 - Sat(sceneTime / 3.55f);
            px = -7;
            py = 4.34f + 21 * k;
            pz = 9 + 29 * k;
        }
        else if (speaker == 1 || speaker == 2)
        {
            px = nx;
            py = H(nx, nz) + 2.22f;
            pz = nz;
        }
        else if (state >= StateEnding)
        {
            float blend = Curve(Sat((ceremony - 5.8f) / 3.26f));
            px = Lerp(x, nx + 6, blend);
            py = Lerp(y, 7.23f, blend) + 2.23f;
            pz = Lerp(z, nz + 8, blend);
            if (bubbleId == 10)
                py = 10.14f + Sq(Max(0, ceremony - 10)) * 2.43f;
        }
        float ahead = Ahead(px, pz),
            side = (px - cx) * Cos(ang) - (pz - cz) * Sin(ang);
        float vertical = (py - cy) * Cos(pan) + ahead * Sin(pan),
            depth = ahead * Cos(pan) - (py - cy) * Sin(pan);
        if (depth < .12f)
            return;
        float lens = fov * .008726646f;
        float scale = .5f * Cos(lens) / Sin(lens) / depth;
        bxScreen = .5f + scale * (side * Cos(roll) + vertical * Sin(roll)) / aspect;
        byScreen = .5f - scale * (vertical * Cos(roll) - side * Sin(roll));
        if (bxScreen < -.04f || bxScreen > 1.04f || byScreen < -.14f || byScreen > 1.09f)
            return;
        float rise = Curve(Sat((speechLength - speechTimer) * 5.6f));
        bOpacity = rise * Curve(Sat(speechTimer * 4.74f));
        bSize = .83f + .17f * rise + .06f * Sin(rise * 3.141593f);
    }

    /// <summary>Berechnet die Bildschirmposition des Tastenhinweises.</summary>
    void ProjectKey(float aspect)
    {
        showKey = false;
        if (action == ActionNone || state != StatePlaying || grapple > 0)
            return;
        float ahead = Ahead(promptX, promptZ);
        float side = (promptX - cx) * Cos(ang) - (promptZ - cz) * Sin(ang);
        float vertical = (promptY - cy) * Cos(pan) + ahead * Sin(pan),
            depth = ahead * Cos(pan) - (promptY - cy) * Sin(pan);
        if (depth < .14f)
            return;
        float lens = fov * .008726646f;
        float scale = .5f * Cos(lens) / Sin(lens) / depth;
        ex = .5f + scale * (side * Cos(roll) + vertical * Sin(roll)) / aspect;
        ey = .5f - scale * (vertical * Cos(roll) - side * Sin(roll));
        float bodyDepth = Max(.1f, Ahead(x, z) * Cos(pan) - (y + 1.98f - cy) * Sin(pan));
        float bodySide = (x - cx) * Cos(ang) - (z - cz) * Sin(ang);
        if (Abs(ex - .5f - scale * depth * bodySide / (bodyDepth * aspect)) < .064f)
            ey = Min(
                ey,
                .5f
                    - scale
                        * depth
                        * ((y + 2.22f - cy) * Cos(pan) + Ahead(x, z) * Sin(pan))
                        / bodyDepth
            );
        if (ey < .05f && ey > -.27f)
            ey = .05f;
        showKey = ex > .01f && ex < .99f && ey > .01f && ey < .98f;
    }

    /// <summary>Erzeugt die Grafik für Text-Sprechblasen.</summary>
    Texture2D MakeSpeechBubble()
    {
        const int width = 512,
            height = 144;
        var pixels = new Color32[width * height];
        Color32 ink = new Color32(9, 24, 46, 255),
            accent = new Color32(231, 151, 53, 255),
            paper = new Color32(255, 244, 215, 255);
        bool Rounded(float px, float py, float inset)
        {
            float left = 8 + inset,
                right = 504 - inset,
                bottom = 27 + inset,
                top = 137 - inset,
                r = 25 - inset;
            float qx = Mathf.Max(left + r - px, Mathf.Max(px - (right - r), 0));
            float qy = Mathf.Max(bottom + r - py, Mathf.Max(py - (top - r), 0));
            if (px >= left + r && px <= right - r && py >= bottom && py <= top)
                return true;
            if (py >= bottom + r && py <= top - r && px >= left && px <= right)
                return true;
            return qx * qx + qy * qy <= r * r;
        }
        bool Tail(float px, float py, float inset)
        {
            float tipY = 5 + inset,
                baseY = 47 - inset,
                half = 35 - inset;
            if (py < tipY || py > baseY)
                return false;
            float halfAtY = half * (py - tipY) / (baseY - tipY);
            return Mathf.Abs(px - width * .5f) <= halfAtY;
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float px = x + .5f,
                py = y + .5f;
            bool outer = Rounded(px, py, 0) || Tail(px, py, 0);
            bool middle = Rounded(px, py, 3) || Tail(px, py, 3);
            bool inner = Rounded(px, py, 6) || Tail(px, py, 6);
            pixels[y * width + x] = !outer
                ? new Color32(0, 0, 0, 0)
                : (!middle ? ink : (!inner ? accent : paper));
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Character speech bubble";
        texture.SetPixels32(pixels);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        return texture;
    }

    Texture2D padPrompt; // runder Hintergrund für den Controller-Hinweis

    /// <summary>Hinweis auf die X-Taste des Controllers.</summary>
    void DrawPadPrompt(Rect spot)
    {
        if (!padPrompt)
        {
            padPrompt = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            padPrompt.SetPixels(new Color[64 * 64]);
            DrawIconDisc(padPrompt, 32, 32, 30, new Color(1f, .91f, .7f));
            DrawIconDisc(padPrompt, 32, 32, 26, new Color(.06f, .2f, .3f));
            padPrompt.Apply();
        }
        GUI.DrawTexture(spot, padPrompt);
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(spot.height * .52f),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        style.normal.textColor = new Color(.55f, .86f, 1f);
        GUI.Label(spot, "X", style);
    }

    /// <summary>Zeichnet Kompass, Sprechblasen und Tastenhinweis.</summary>
    void DrawBalloon()
    {
        DrawCompass();
        if (showKey && state == StatePlaying && Event.current.type == EventType.Repaint)
        {
            float d = Mathf.Clamp(Screen.height * .046f, 32, 72) * dialogueScale;
            var spot = new Rect(ex * Screen.width - d * .5f, ey * Screen.height - d * .5f, d, d);
            if (usingPad)
                DrawPadPrompt(spot);
            else
                GUI.DrawTexture(spot, balloons[13]);
        }
        if (
            showFeedbackText
            && state == StatePlaying
            && feedbackTimer > 0
            && Event.current.type == EventType.Repaint
        )
        {
            float feedbackWidth = Min(
                    Mathf.Clamp(Screen.width * .58f, 290, 520) * feedbackScale,
                    Screen.width * .88f
                ),
                feedbackHeight = feedbackWidth * 144 / 512f;
            float feedbackLeft = Mathf.Clamp(
                    bxScreen * Screen.width - feedbackWidth * .5f,
                    0,
                    Screen.width - feedbackWidth
                ),
                feedbackTop = Mathf.Clamp(
                    byScreen * Screen.height - feedbackHeight,
                    5,
                    Screen.height - feedbackHeight
                );
            GUI.DrawTexture(
                new Rect(feedbackLeft, feedbackTop, feedbackWidth, feedbackHeight),
                feedbackBalloon,
                ScaleMode.StretchToFill,
                true
            );
            var bubbleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(22 * textScale),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
            };
            bubbleStyle.normal.textColor = new Color(
                .045f,
                .079f,
                .12f,
                Mathf.Clamp01(feedbackTimer)
            );
            GUI.Label(
                new Rect(
                    feedbackLeft + 28,
                    feedbackTop + 10,
                    feedbackWidth - 56,
                    feedbackHeight - 38
                ),
                feedbackText,
                bubbleStyle
            );
            return;
        }
        if (bOpacity <= 0 || bubbleId < 0 || Event.current.type != EventType.Repaint)
            return;
        var card = balloons[bubbleId];
        if (card == null)
            return;
        float unit = Min(
            Min(Screen.width * .88f / card.width, Mathf.Clamp(Screen.height / 2520f, .283f, .71f))
                * bSize
                * dialogueScale,
            Screen.width * .88f / card.width
        );
        float width = card.width * unit,
            height = card.height * unit;
        float left = Mathf.Clamp(
            bxScreen * Screen.width - width * .5f,
            6,
            Screen.width - width - 6
        );
        float top = Mathf.Clamp(
            byScreen * Screen.height - height + 13 * unit,
            4,
            Screen.height - height - 5
        );
        var previous = GUI.color;
        GUI.color = new Color(1, 1, 1, bOpacity);
        GUI.DrawTexture(new Rect(left, top, width, height), card, ScaleMode.StretchToFill, true);
        GUI.color = previous;
    }
}
