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
    int speaker = 0; // Sprecher: 0 = Spielfigur, 1 = Inuit, 2 = Funk, 3 = Seestern
    const int SpeakerStar = 3,
        SpeakerApe = 4; // König der Gorillas

    /// <summary>Vorbereiteter Satz: Sprecher, Dauer in Sekunden und Schlüssel des Textes in textTable.</summary>
    readonly struct SpokenLine
    {
        public readonly int speaker;
        public readonly float seconds;
        public readonly string key;

        public SpokenLine(int speaker, float seconds, string key)
        {
            this.speaker = speaker;
            this.seconds = seconds;
            this.key = key;
        }
    }

    static readonly SpokenLine[] spokenLines =
    {
        new SpokenLine(0, 2.81f, "say.mayday"),
        new SpokenLine(0, 2.81f, "say.awake"),
        new SpokenLine(0, 2.81f, "say.grapple"),
        new SpokenLine(0, 2.81f, "say.warm"),
        new SpokenLine(1, 2.16f, "inuit.fish"),
        new SpokenLine(1, 3.6f, "inuit.thanks"),
        new SpokenLine(0, 2.81f, "say.fire"),
        new SpokenLine(0, 2.81f, "say.shade"),
        // Rückkehr in den Dschungel
        new SpokenLine(0, 3.4f, "say.boulder"),
        new SpokenLine(0, 3.2f, "say.needRod"),
        new SpokenLine(0, 3.4f, "say.thanks"),
        new SpokenLine(0, 2.6f, "say.greeting"),
        // Gespräch im Iglu, siehe World/Fernlicht.IglooVisit.cs
        new SpokenLine(1, 3.2f, "visit.1"),
        new SpokenLine(0, 2.8f, "visit.2"),
        new SpokenLine(1, 2.8f, "visit.3"),
        new SpokenLine(0, 2.8f, "visit.4"),
        new SpokenLine(1, 3.8f, "visit.5"),
        new SpokenLine(0, 2.6f, "visit.6"),
        new SpokenLine(1, 3.4f, "visit.7"),
        new SpokenLine(0, 2.6f, "visit.8"),
        new SpokenLine(1, 3.8f, "visit.9"),
        new SpokenLine(0, 3, "visit.10"),
        new SpokenLine(1, 3.2f, "visit.11"),
        new SpokenLine(0, 2.4f, "visit.12"),
        new SpokenLine(1, 3.6f, "visit.13"),
    };
    const int SayThankYou = 5,
        SayBoulder = 8,
        SayNeedRod = 9,
        SayThanks = 10,
        SayGreeting = 11,
        VisitFirst = 12, // erste Zeile des Gesprächs im Iglu
        VisitLines = 13;

    /// <summary>
    /// Ein leerer Text (auch nur Leerzeichen) heißt: Diese Meldung ist abgeschaltet. Dann erscheint keine Blase, kein
    /// Kasten und keine Stimme. Vor jedem neuen Popup abfragen, sofern es nicht über Feedback oder Speak läuft.
    /// </summary>
    static bool Blank(string text) => string.IsNullOrWhiteSpace(text);

    /// <summary>Beendet eine Sprechblase, deren Text gerade im Debug-Menü geleert wurde.</summary>
    void DropEmptySpeech()
    {
        if (speechTimer > 0 && bubbleId >= 0 && Blank(Txt(spokenLines[bubbleId].key)))
            speechTimer = 0;
    }

    /// <summary>
    /// Kurzer Kommentar mit Stimme, auf Wunsch als Sprechblase mit Text. Liefert false, wenn der Text leer ist und
    /// deshalb nichts erscheint.
    /// </summary>
    bool Feedback(string message, float duration, bool vocal, bool dialogue = false)
    {
        if (Blank(message))
            return false;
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
        {
            speaker = 0;
            showFeedbackText = cfg.commentBubbles > .5f;
            feedbackText = message;
        }
        chatter = vocal ? .13f : .41f;
        return true;
    }

    /// <summary>Satz der Figur zur Geschichte. Er ist immer als Sprechblase zu sehen, nicht nur zu hören.</summary>
    void Remark(string key, float duration)
    {
        if (Feedback(Txt(key), duration, true))
        {
            showFeedbackText = true;
            feedbackText = Txt(key);
        }
    }

    /// <summary>Zeigt einen Satz aus spokenLines als Sprechblase.</summary>
    void Speak(int number)
    {
        SpokenLine line = spokenLines[number];
        if (Blank(Txt(line.key)))
            return;
        bubbleId = number;
        chatter = 0;
        feedbackTimer = 0;
        showFeedbackText = false;
        speechTimer = speechLength = line.seconds;
        speaker = line.speaker;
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
            Vector3 host = HostAt();
            px = host.x;
            py = host.y + HostHead + .62f;
            pz = host.z;
        }
        else if (speaker == SpeakerApe && InRealm && StoryPlace == PlaceApes)
        {
            Vector3 king = ApesPoint(ApeKing.at);
            (px, py, pz) = (king.x, king.y + 2.6f * cfg.apeKingSize, king.z);
        }
        else
            py -= .4f * visitSeat;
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
        if (action == ActionNone || state != StatePlaying || grapple > 0 || !HintShown(action))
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

    const float SpeechText = 22; // Schriftgröße in Sprechblasen
    const float SpeechTail = 20; // Höhe der Spitze unter der Blase

    static readonly Color Ink = new Color(.035f, .095f, .15f);

    // Spielfigur, Inuit, Funk. Feste Zahlen statt Brass: Die Reihenfolge, in der C# statische Felder verschiedener
    // Dateien anlegt, ist nicht festgelegt.
    static readonly Color[] speakerColors =
    {
        new Color(.93f, .66f, .27f),
        new Color(.2f, .72f, .62f),
        new Color(.6f, .5f, .92f),
        new Color(.62f, .24f, .86f),
    };
    static readonly Color[] speakerPapers =
    {
        new Color(1f, .955f, .835f),
        new Color(.84f, .985f, .93f),
        new Color(.905f, .88f, 1f),
        new Color(1f, .93f, .45f),
    };
    readonly GUIStyle[] speechPlates = new GUIStyle[4];
    readonly Texture2D[] speechTails = new Texture2D[4];
    int speechCorner; // Eckengröße, für die die Grafiken gebaut wurden

    /// <summary>Baut die Grafiken der Sprechblasen im Stil der Oberfläche, für jeden Sprecher eine Farbe.</summary>
    void BuildSpeechPlates()
    {
        if (speechCorner == uiSkinCorner && speechTails[0])
            return;
        ReleaseSpeechPlates();
        speechCorner = uiSkinCorner;
        int line = Mathf.Max(2, Mathf.RoundToInt(2.4f * Unit));
        for (int i = 0; i < speechPlates.Length; i++)
        {
            Texture2D plate = MakePlate(
                uiSkinCorner + 3,
                line,
                speakerPapers[i],
                speakerColors[i],
                1
            );
            int edge = plate.width / 2 - 2;
            speechPlates[i] = new GUIStyle { border = new RectOffset(edge, edge, edge, edge) };
            speechPlates[i].normal.background = plate;
            speechTails[i] = MakeSpeechTail(speakerPapers[i], speakerColors[i]);
        }
    }

    void ReleaseSpeechPlates()
    {
        for (int i = 0; i < speechPlates.Length; i++)
        {
            if (speechPlates[i] != null)
                Discard(speechPlates[i].normal.background);
            Discard(speechTails[i]);
            speechPlates[i] = null;
            speechTails[i] = null;
        }
    }

    /// <summary>Spitze der Sprechblase mit dunklem Umriss und farbigem Rand.</summary>
    static Texture2D MakeSpeechTail(Color paper, Color edge)
    {
        const int width = 96,
            height = 64;
        var pixels = new Color[width * height];
        for (int row = 0; row < height; row++)
        for (int column = 0; column < width; column++)
        {
            float half = 44f * (row + .5f) / height;
            // Abstand zur schrägen Kante, innen positiv
            float inside = (half - Mathf.Abs(column + .5f - width * .5f)) * .824f;
            Color color = inside < 5 ? Ink : (inside < 12 ? edge : paper);
            color.a = Mathf.Clamp01(inside);
            pixels[row * width + column] = color;
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Speech tail",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>
    /// Zeichnet eine Sprechblase: Schatten, dunkler Umriss, Fläche in der Farbe des Sprechers, Signalleuchte und
    /// Spitze unten in der Mitte. width ist die Entwurfsbreite der Fläche.
    /// </summary>
    void DrawSpeech(Rect area, float width, string text, int voice, float shown)
    {
        if (Blank(text))
            return;
        Fit(area, width);
        BuildSpeechPlates();
        uiAlpha *= shown;
        float s = uiScale,
            tail = SpeechTail * s;
        var body = new Rect(area.x, area.y, area.width, area.height - tail);
        Color old = GUI.color;
        void Tinted(Rect place, Color tint)
        {
            GUI.color = tint;
            speechPlates[0].Draw(place, false, false, false, false);
            GUI.color = old;
        }
        Tinted(
            new Rect(body.x - s, body.y + 4 * s, body.width + 2 * s, body.height),
            new Color(0, 0, 0, .3f * uiAlpha)
        );
        Color ink = Ink;
        ink.a = uiAlpha;
        // Der Umriss entsteht aus derselben Platte, dunkel eingefärbt und etwas größer
        Tinted(
            new Rect(body.x - 2 * s, body.y - 2 * s, body.width + 4 * s, body.height + 4 * s),
            ink
        );
        DrawPlate(body, speechPlates[voice]);
        Picture(
            new Rect(body.center.x - 17 * s, body.yMax - 4.6f * s, 34 * s, tail + 4 * s),
            speechTails[voice]
        );
        // Signalleuchte des Funkgeräts
        for (int i = 0; i < 3; i++)
            Fill(At(13, (body.height / s - 25) * .5f + i * 9, 5, 7), speakerColors[voice]);
        Write(
            At(28, 7, width - 42, body.height / s - 14),
            text,
            SpeechText,
            Ink,
            TextAnchor.MiddleCenter,
            true,
            true
        );
    }

    /// <summary>Kurzer Text neben der Taste, bei Aktionen, die sich nicht von selbst erklären.</summary>
    string PromptLabel() =>
        action switch
        {
            ActionSit => Txt("prompt.sit"),
            ActionNextLine => Txt("prompt.next"),
            ActionFling => Txt("prompt.fling"),
            ActionFollow => Txt(apeFollows ? "prompt.stay" : "prompt.follow"),
            ActionDragon => Txt("prompt.dragon"),
            _ => "",
        };

    void DrawPromptLabel(Rect spot)
    {
        string label = PromptLabel();
        if (Blank(label))
            return;
        writer.fontStyle = FontStyle.Bold;
        writer.fontSize = Mathf.Max(8, Mathf.RoundToInt(19 * uiScale * textScale));
        writer.wordWrap = false;
        writing.text = label;
        float width = writer.CalcSize(writing).x + 26 * uiScale;
        var plate = new Rect(
            spot.xMax + 6 * uiScale,
            spot.y + 7 * uiScale,
            width,
            spot.height - 14 * uiScale
        );
        DrawPlate(plate, platePanel, .9f);
        Write(plate, label, 19, Cream, TextAnchor.MiddleCenter, true);
    }

    Texture2D padPrompt; // runder Hintergrund für den Controller-Hinweis

    /// <summary>Hinweis auf die Taste zum Benutzen: E auf der Tastatur, X auf dem Controller.</summary>
    void DrawPrompt(Rect spot)
    {
        if (Blank(Txt(usingPad ? "prompt.pad" : "prompt.key")))
            return;
        Fit(spot, 52);
        DrawPromptLabel(spot);
        if (!usingPad)
        {
            DrawPlate(spot, platePanel, .94f);
            Write(spot, Txt("prompt.key"), 28, Cream, TextAnchor.MiddleCenter, true);
            return;
        }
        if (!padPrompt)
        {
            padPrompt = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            padPrompt.SetPixels(new Color[64 * 64]);
            DrawIconDisc(padPrompt, 32, 32, 30, Brass);
            DrawIconDisc(padPrompt, 32, 32, 26, Petrol);
            padPrompt.Apply();
        }
        Picture(spot, padPrompt);
        Write(
            spot,
            Txt("prompt.pad"),
            28,
            new Color(.55f, .86f, 1f),
            TextAnchor.MiddleCenter,
            true
        );
    }

    const float SpeechWidth = 460; // größte Entwurfsbreite einer Sprechblase

    /// <summary>Größe einer Sprechblase in Entwurfseinheiten. Sie wächst mit Text und Textgröße.</summary>
    Vector2 SpeechSize(string text)
    {
        writer.fontStyle = FontStyle.Bold;
        writer.fontSize = Mathf.Max(8, Mathf.RoundToInt(SpeechText * Unit * textScale));
        writer.wordWrap = false;
        writing.text = text;
        float width = Min(SpeechWidth, writer.CalcSize(writing).x / Unit + 52);
        writer.wordWrap = true;
        float height = writer.CalcHeight(writing, (width - 42) * Unit) / Unit;
        return new Vector2(width, height + 26 + SpeechTail);
    }

    /// <summary>Zeichnet Tastenhinweis, Hinweise und Sprechblasen.</summary>
    void DrawBalloon()
    {
        Vector2 speech = new Vector2(bxScreen * ScreenW, byScreen * ScreenH);
        float u = Unit;
        if (showKey && state == StatePlaying && HudShown(hudPrompt))
            DrawPrompt(
                HudRect(
                    hudPrompt,
                    new Rect(ex * ScreenW - 26 * u, ey * ScreenH - 26 * u, 52 * u, 52 * u)
                )
            );
        if (
            showFeedbackText
            && (state == StatePlaying || state == StateRescue)
            && feedbackTimer > 0
        )
        {
            if (HudShown(hudFeedback))
            {
                Vector2 hint = SpeechSize(feedbackText);
                DrawSpeech(
                    HudRect(
                        hudFeedback,
                        new Rect(
                            speech.x - hint.x * .5f * u,
                            speech.y - hint.y * u,
                            hint.x * u,
                            hint.y * u
                        )
                    ),
                    hint.x,
                    feedbackText,
                    Mathf.Clamp(speaker, 0, 3),
                    Sat(feedbackTimer)
                );
            }
            return;
        }
        if (bOpacity <= 0 || bubbleId < 0 || !HudShown(hudSpeech))
            return;
        string spoken = Txt(spokenLines[bubbleId].key);
        Vector2 design = SpeechSize(spoken);
        Vector2 size = design * u * bSize;
        DrawSpeech(
            HudRect(
                hudSpeech,
                new Rect(speech.x - size.x * .5f, speech.y - size.y * .97f, size.x, size.y)
            ),
            design.x,
            spoken,
            spokenLines[bubbleId].speaker,
            bOpacity
        );
    }
}
