using System;
using System.Globalization;
using UnityEngine;

// Anzeigen während des Spiels. Jede lässt sich in den Optionen ein- und ausblenden, verschieben, vergrößern
// und durchscheinend machen. Eine neue Anzeige braucht einen Eintrag in hudElements und eine Zeichenmethode.
public sealed partial class Fernlicht
{
    class HudElement
    {
        public string id; // Teil des Speichernamens fernlicht.hud.<id>.*
        public string label; // Name in den Optionen
        public Func<Rect> standard; // Lage bei Größe 1 ohne Verschiebung, auch Vorschau im Bearbeitungsmodus
        public Action<Rect> draw; // zeichnet Beispielinhalt für den Bearbeitungsmodus
        public Func<float> getSize; // ältere Größenregler liegen in eigenen Feldern mit eigenem Speichernamen
        public Action<float> setSize;
        public bool visible = true;
        public float x; // Verschiebung als Anteil der Bildbreite
        public float y; // Verschiebung als Anteil der Bildhöhe
        public float alpha = 1;
        float ownSize = 1;

        public float Size
        {
            get => getSize != null ? getSize() : ownSize;
            set
            {
                if (setSize != null)
                    setSize(value);
                else
                    ownSize = value;
            }
        }

        public void Reset()
        {
            visible = true;
            x = y = 0;
            alpha = 1;
            Size = 1;
        }
    }

    HudElement[] hudElements;
    HudElement hudCompass,
        hudDaytime,
        hudStats,
        hudSpeech,
        hudFeedback,
        hudPrompt,
        hudLevel,
        hudTouch;

    /// <summary>Alle Anzeigen in der Reihenfolge der Optionen.</summary>
    HudElement[] HudElements()
    {
        if (hudElements != null)
            return hudElements;
        hudCompass = new HudElement
        {
            id = "compass",
            label = "Compass",
            standard = () => TopRect(0, 14, 420, 56),
            draw = DrawCompass,
            getSize = () => compassScale,
            setSize = v => compassScale = v,
        };
        hudDaytime = new HudElement
        {
            id = "daytime",
            label = "Time of day",
            standard = () => TopRect(305, 16, 160, 50),
            draw = DrawDaytime,
        };
        hudLevel = new HudElement
        {
            id = "level",
            label = "Level up",
            standard = () => TopRect(0, 104, 330, 62),
            draw = area => DrawLevelUp(area, 1),
        };
        hudStats = new HudElement
        {
            id = "stats",
            label = "V-tistics",
            standard = () => Anchored(.62f, .42f, 360, 250),
            draw = area => DrawStatsPanel(area, 1),
            getSize = () => tabScale,
            setSize = v => tabScale = v,
        };
        hudSpeech = new HudElement
        {
            id = "speech",
            label = "Speech bubbles",
            standard = () =>
                Anchored(
                    .36f,
                    .36f,
                    SpeechSize(spokenLines[1].text).x,
                    SpeechSize(spokenLines[1].text).y
                ),
            draw = area =>
                DrawSpeech(area, SpeechSize(spokenLines[1].text).x, spokenLines[1].text, 0, 1),
            getSize = () => dialogueScale,
            setSize = v => dialogueScale = v,
        };
        hudFeedback = new HudElement
        {
            id = "feedback",
            label = "Hints",
            standard = () => Anchored(.3f, .62f, 460, 130),
            draw = area => DrawSpeech(area, 460, "This is a hint.", 1, 1),
            getSize = () => feedbackScale,
            setSize = v => feedbackScale = v,
        };
        hudPrompt = new HudElement
        {
            id = "prompt",
            label = "Button prompt",
            standard = () => Anchored(.2f, .3f, 52, 52),
            draw = DrawPrompt,
        };
        hudTouch = new HudElement
        {
            id = "touch",
            label = "Touch controls",
            standard = MobilePadStandard,
            draw = _ => { },
        };
        hudElements = Application.isMobilePlatform
            ? new[]
            {
                hudCompass,
                hudDaytime,
                hudLevel,
                hudStats,
                hudSpeech,
                hudFeedback,
                hudPrompt,
                hudTouch,
            }
            : new[]
            {
                hudCompass,
                hudDaytime,
                hudLevel,
                hudStats,
                hudSpeech,
                hudFeedback,
                hudPrompt,
            };
        return hudElements;
    }

    /// <summary>Rechteck am oberen Rand. offset verschiebt es von der Mitte, alles in Entwurfseinheiten.</summary>
    static Rect TopRect(float offset, float top, float width, float height)
    {
        Rect safe = Safe;
        float u = Unit;
        return new Rect(
            safe.center.x + (offset - width * .5f) * u,
            safe.y + top * u,
            width * u,
            height * u
        );
    }

    /// <summary>Beispiellage für Anzeigen, die im Spiel an Figuren oder Gegenständen hängen.</summary>
    static Rect Anchored(float px, float py, float width, float height)
    {
        float u = Unit;
        return new Rect(
            ScreenW * px - width * u * .5f,
            ScreenH * py - height * u * .5f,
            width * u,
            height * u
        );
    }

    /// <summary>Wendet Größe und Verschiebung einer Anzeige an und hält sie im sicheren Bildbereich.</summary>
    static Rect HudRect(HudElement element, Rect standard)
    {
        Rect safe = Safe;
        float size = Min(
            element.Size,
            Min(safe.width / standard.width, safe.height / standard.height)
        );
        float width = standard.width * size,
            height = standard.height * size;
        return new Rect(
            Mathf.Clamp(
                standard.center.x + element.x * ScreenW - width * .5f,
                safe.x,
                safe.xMax - width
            ),
            Mathf.Clamp(
                standard.center.y + element.y * ScreenH - height * .5f,
                safe.y,
                safe.yMax - height
            ),
            width,
            height
        );
    }

    /// <summary>Beginnt eine Anzeige mit ihrer Deckkraft. Liefert false, wenn sie ausgeblendet ist.</summary>
    bool HudShown(HudElement element)
    {
        uiAlpha = element.alpha;
        return element.visible && Event.current.type == EventType.Repaint;
    }

    /// <summary>Richtet die Entwurfseinheiten auf ein Rechteck aus. width ist dessen Entwurfsbreite.</summary>
    void Fit(Rect area, float width)
    {
        uiAt = area.position;
        uiScale = area.width / width;
    }

    /// <summary>Zeichnet alle Anzeigen des laufenden Spiels.</summary>
    void DrawHud()
    {
        HudElements();
        if (state == StatePlaying)
        {
            if (projector > 0 && HudShown(hudStats))
                DrawSkillStats();
            if (HudShown(hudCompass))
                DrawCompass(HudRect(hudCompass, hudCompass.standard()));
            if (HudShown(hudDaytime))
                DrawDaytime(HudRect(hudDaytime, hudDaytime.standard()));
            if (skillLevelUpToast > 0 && HudShown(hudLevel))
                DrawLevelUp(
                    HudRect(hudLevel, hudLevel.standard()),
                    Sat(skillLevelUpToast * 3) * Sat((cfg.notice - skillLevelUpToast) * 5)
                );
        }
        DrawBalloon();
        uiAlpha = 1;
    }

    /// <summary>Kompassband. Schwingt leicht mit der Kamera mit.</summary>
    void DrawCompass(Rect area)
    {
        Fit(area, 420);
        float s = uiScale;
        var oldMatrix = GUI.matrix;
        if (state == StatePlaying && !mild)
        {
            GUIUtility.RotateAroundPivot(roll * Mathf.Rad2Deg, area.center);
            float head = camY + 1.43f - crouch * .31f - injury * .125f;
            GUI.matrix =
                Matrix4x4.Translate(
                    new Vector3(
                        Mathf.Clamp(Sin(pan) * 8 * s, -10 * s, 10 * s),
                        Mathf.Clamp((cy - head) * 9, -9, 12) * s,
                        0
                    )
                ) * GUI.matrix;
        }
        DrawPlate(area, platePanel, .62f);
        float degrees = Mathf.Repeat(yaw * Mathf.Rad2Deg, 360);
        for (int tick = 0; tick < 360; tick += 10)
        {
            float relative = Mathf.DeltaAngle(degrees, tick);
            float px = 210 + relative * 2.95f;
            if (px < 22 || px > 398)
                continue;
            bool major = tick % 30 == 0;
            string letter =
                tick % 90 == 0 ? "NESW".Substring(tick / 90, 1)
                : tick % 90 == 45 ? "·"
                : null;
            float edge = Sat((188 - Abs(px - 210)) / 60);
            Color color = major ? Cream : Brass;
            color.a = (major ? .9f : .55f) * edge;
            Fill(
                At(px - .9f, letter != null ? 34 : (major ? 28 : 34), 1.8f, major ? 14 : 8),
                color
            );
            if (letter != null)
                Write(
                    At(px - 20, 5, 40, 27),
                    letter,
                    20,
                    new Color(Cream.r, Cream.g, Cream.b, edge),
                    TextAnchor.MiddleCenter,
                    true
                );
        }
        Fill(At(208.6f, 32, 2.8f, 20), Mint);
        Fill(At(204, 50, 12, 3), Mint);
        DrawPlate(At(177, 54, 66, 25), plateWell, .8f);
        Write(
            At(181, 54, 58, 25),
            degrees.ToString("000", CultureInfo.InvariantCulture) + "°",
            18,
            Cream,
            TextAnchor.MiddleCenter,
            true
        );
        GUI.matrix = oldMatrix;
    }

    /// <summary>Uhrzeit des Spiels. Mittag ist dayPhase 0, Mitternacht .5.</summary>
    static string GameTime(float phase)
    {
        int minutes = Mathf.FloorToInt(Mathf.Repeat(phase + .5f, 1) * 144) * 10;
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    /// <summary>Kleine Tageszeit-Anzeige: Sonne oder Mond auf ihrer Bahn, dazu die Uhrzeit.</summary>
    void DrawDaytime(Rect area)
    {
        Fit(area, 160);
        DrawPlate(area, platePanel, .62f);
        bool night = daylight < .35f;
        // Tagsüber läuft die Sonne von links nach rechts, nachts der Mond
        float path = Mathf.Repeat(dayPhase * 2 + .5f, 1);
        for (int i = 0; i <= 8; i++)
        {
            float k = i / 8f;
            Fill(
                At(16 + 44 * k - 1, 36 - 20 * Sin(k * 3.14159f), 2, 2),
                new Color(Brass.r, Brass.g, Brass.b, .7f)
            );
        }
        float px = 16 + 44 * path,
            py = 36 - 20 * Sin(path * 3.14159f);
        Texture2D disc = night ? Discs().moon : Discs().sun;
        Picture(At(px - 11, py - 11, 22, 22), disc);
        Write(
            At(74, 4, 78, 24),
            dayMode == 0 ? GameTime(dayPhase) : (dayMode == 1 ? "DAY" : "NIGHT"),
            20,
            Cream,
            TextAnchor.MiddleCenter,
            true
        );
        string part =
            daylight > .75f ? "day"
            : night ? "night"
            : dayPhase < .5f ? "dusk"
            : "dawn";
        Write(
            At(74, 25, 78, 20),
            dayMode == 0 ? part : "fixed",
            17,
            night ? new Color(.68f, .78f, 1) : Brass,
            TextAnchor.MiddleCenter
        );
    }

    Texture2D sunIcon;
    Texture2D moonIcon;

    (Texture2D sun, Texture2D moon) Discs()
    {
        if (!sunIcon)
        {
            sunIcon = MakeDisc(new Color(1, .8f, .36f), Vector2.zero, 0);
            moonIcon = MakeDisc(new Color(.82f, .89f, 1), new Vector2(.38f, .2f), .82f);
        }
        return (sunIcon, moonIcon);
    }

    /// <summary>Kreis mit weichem Rand. cut schneidet einen zweiten Kreis heraus und ergibt eine Mondsichel.</summary>
    static Texture2D MakeDisc(Color color, Vector2 cut, float cutRadius)
    {
        const int size = 64;
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = new Vector2((i % size + .5f) / size * 2 - 1, (i / size + .5f) / size * 2 - 1);
            float cover = Mathf.Clamp01((.94f - p.magnitude) * size * .5f);
            if (cutRadius > 0)
                cover *= Mathf.Clamp01(((p - cut).magnitude - cutRadius) * size * .5f);
            pixels[i] = new Color(color.r, color.g, color.b, cover);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>Meldung über eine neue Stufe, ergänzend zum Pfeil in der HP-Kugel.</summary>
    void DrawLevelUp(Rect area, float shown)
    {
        Fit(area, 330);
        uiAlpha *= shown;
        bool sprint = orbLevelUpType < 1.5f;
        DrawPlate(area, platePanel, .92f);
        Fill(At(10, 9, 5, 44), sprint ? Brass : Mint);
        Write(At(28, 6, 290, 28), "LEVEL UP", 21, sprint ? Brass : Mint, bold: true);
        Write(
            At(28, 31, 290, 25),
            sprint ? $"Sprint {sprintSkillLevel}" : $"Health {hpSkillLevel}   +{hpPerLevel:0} HP",
            19,
            Cream
        );
    }

    /// <summary>Gibt die Grafiken der Anzeigen frei.</summary>
    void ReleaseHud()
    {
        Discard(sunIcon);
        Discard(moonIcon);
        ReleaseStyle();
    }
}
