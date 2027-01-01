using UnityEngine;

// Introscreen "Made with fantasy by FT <3" vor dem ersten Bild des Spiels, danach der Hinweis, dass nichts von selbst
// gespeichert wird (Text: intro.notice, Regler: Debug-Seite Menus).
public sealed partial class Fernlicht
{
    const float IntroLength = 3.4f; // Dauer des Introscreens in Sekunden
    const float IntroFade = .55f; // Dauer der Ausblendung

    static bool introShown; // nur einmal je Programmstart, nicht nach "Restart Game"
    float introTime = introShown ? 1e6f : 0; // Ablaufzeit von Introscreen und Hinweis
    Texture2D introBackdrop; // gezeichneter Hintergrund

    /// <summary>Dauer des Hinweises nach dem Intro. Ohne Text oder mit 0 Sekunden entfällt er.</summary>
    float NoticeLength => Blank(Txt("intro.notice")) ? 0 : cfg.noticeTime;

    bool IntroRunning => introTime < IntroLength + NoticeLength;

    /// <summary>Lässt Intro und Hinweis ablaufen. Jede Taste überspringt, was gerade zu sehen ist.</summary>
    void TickIntro(float dt)
    {
        introShown = true;
        introTime += Min(dt, .05f);
        bool pressed =
            Input.anyKeyDown || Down(PadA) || Down(PadB) || Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
        if (introTime > .25f && pressed)
        {
            // Der erste Druck überspringt nur das Intro, der Hinweis braucht einen eigenen
            float end = introTime < IntroLength ? IntroLength : IntroLength + NoticeLength;
            introTime = Max(introTime, end - IntroFade);
        }
        if (!IntroRunning && introBackdrop)
            Destroy(introBackdrop);
    }

    /// <summary>Zeichnet Hintergrund und Schriftzug.</summary>
    void DrawIntro()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (!introBackdrop)
            introBackdrop = MakeIntroBackdrop(640, 360);
        float shown = Curve(Sat(introTime / .5f)),
            leave = Curve(Sat((IntroLength - introTime) / IntroFade));
        var screen = new Rect(0, 0, ScreenW, ScreenH);
        Color old = GUI.color;
        // Folgt der Hinweis, bleibt das Bild bis zu dessen Ende dunkel
        float cover =
            NoticeLength > 0
                ? Curve(Sat((IntroLength + NoticeLength - introTime) / IntroFade))
                : leave;
        GUI.color = new Color(0, 0, 0, cover);
        GUI.DrawTexture(screen, Texture2D.whiteTexture);
        GUI.color = new Color(1, 1, 1, shown * leave);
        GUI.DrawTexture(screen, introBackdrop, ScaleMode.ScaleAndCrop);

        float unit = Min(ScreenW / 1280f, ScreenH / 720f);
        var title = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(46 * unit),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        // Ohne Schriftzug entfällt auch die Linie darunter
        float text = Blank(Txt("intro.title")) ? 0 : Curve(Sat((introTime - .35f) / .6f)) * leave;
        float top = ScreenH * .5f + 84 * unit;
        var line = new Rect(0, top, ScreenW, 70 * unit);
        title.normal.textColor = new Color(.02f, .06f, .09f, 1);
        GUI.color = new Color(1, 1, 1, text * .8f);
        GUI.Label(
            new Rect(3 * unit, top + 3 * unit, line.width, line.height),
            Txt("intro.title"),
            title
        );
        title.normal.textColor = new Color(1f, .91f, .7f, 1);
        GUI.color = new Color(1, 1, 1, text);
        GUI.Label(line, Txt("intro.title"), title);
        float width = 430 * unit * Curve(Sat((introTime - .6f) / .8f));
        GUI.color = new Color(.42f, .96f, .83f, text * .9f);
        GUI.DrawTexture(
            new Rect((ScreenW - width) * .5f, top + 76 * unit, width, 3 * unit),
            Texture2D.whiteTexture
        );
        GUI.color = old;
        if (introTime > IntroLength)
            DrawNotice(cover);
    }

    /// <summary>Der Hinweis nach dem Intro, ruhig und mittig auf dunklem Grund.</summary>
    void DrawNotice(float cover)
    {
        float shown = Curve(Sat((introTime - IntroLength) / .7f)) * cover;
        Rect area = Place(1100, 320, 1, new Vector2(.5f, .5f));
        Color tone = Cream;
        tone.a = shown;
        Write(area, Txt("intro.notice"), cfg.noticeSize, tone, TextAnchor.MiddleCenter, wrap: true);
    }

    /// <summary>Malt eine Abendszene: Himmel, gestreifte Retro-Sonne und Dschungel als Silhouette.</summary>
    static Texture2D MakeIntroBackdrop(int width, int height)
    {
        var pixels = new Color[width * height];
        Color top = new Color(.03f, .07f, .14f),
            middle = new Color(.16f, .17f, .3f),
            horizon = new Color(.86f, .42f, .33f);
        float sunX = width * .5f,
            sunY = height * .62f,
            sunRadius = height * .235f;
        for (int py = 0; py < height; py++)
        {
            float level = py / (height - 1f);
            Color sky =
                level > .5f
                    ? Color.Lerp(middle, top, (level - .5f) * 2)
                    : Color.Lerp(horizon, middle, Mathf.Pow(level * 2, .7f));
            for (int px = 0; px < width; px++)
            {
                Color c = sky;
                int noise = (px * 73856093 ^ py * 19349663) & 0x7fffffff;
                if (level > .55f && noise % 811 == 0)
                    c = Color.Lerp(c, new Color(1f, .95f, .82f), .35f + noise % 7 * .08f);
                float dx = px - sunX,
                    dy = py - sunY,
                    distance = Mathf.Sqrt(dx * dx + dy * dy);
                c +=
                    new Color(.55f, .24f, .12f)
                    * (.55f * Mathf.Exp(-Mathf.Max(0, distance - sunRadius) / (height * .13f)));
                // Die Streifen werden nach unten breiter
                float down = (sunY - py) / sunRadius;
                bool gap =
                    down > -.1f && Mathf.Repeat(down * 6.5f, 1) < .16f + .3f * Mathf.Clamp01(down);
                float edge = Mathf.Clamp01(sunRadius - distance + .5f);
                if (!gap)
                    c = Color.Lerp(
                        c,
                        Color.Lerp(
                            new Color(1f, .84f, .42f),
                            new Color(.98f, .36f, .36f),
                            down * .5f + .5f
                        ),
                        edge
                    );
                c.a = 1;
                pixels[py * width + px] = c;
            }
        }
        IntroHills(pixels, width, height, .27f, .035f, 2.1f, new Color(.2f, .14f, .25f));
        IntroHills(pixels, width, height, .2f, .045f, 3.7f, new Color(.09f, .13f, .2f));
        Color front = new Color(.03f, .075f, .1f);
        foreach (float place in new[] { .06f, .17f, .85f, .95f })
            IntroPalm(
                pixels,
                width,
                height,
                place * width,
                height * (.44f + .13f * Mathf.Sin(place * 37)),
                front
            );
        IntroHills(pixels, width, height, .11f, .03f, 5.9f, front);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Intro backdrop",
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>Hügelkette mit unruhiger Blätterkante.</summary>
    static void IntroHills(
        Color[] pixels,
        int width,
        int height,
        float level,
        float swing,
        float phase,
        Color color
    )
    {
        for (int px = 0; px < width; px++)
        {
            float a = px / (float)width * 6.283f;
            float edge =
                level
                + swing * (Mathf.Sin(a * 1.4f + phase) + .5f * Mathf.Sin(a * 3.3f + phase * 2));
            edge +=
                .008f * Mathf.Abs(Mathf.Sin(a * 23 + phase)) + .005f * Mathf.Abs(Mathf.Sin(a * 61));
            for (int py = 0; py < edge * height; py++)
                pixels[py * width + px] = color;
        }
    }

    /// <summary>Palme mit gebogenem Stamm und Wedeln.</summary>
    static void IntroPalm(
        Color[] pixels,
        int width,
        int height,
        float root,
        float crown,
        Color color
    )
    {
        float lean = (width * .5f - root) * .07f;
        for (int py = 0; py < crown; py++)
        {
            float k = py / crown;
            IntroDot(
                pixels,
                width,
                height,
                root + lean * k * k,
                py,
                Mathf.Lerp(4.2f, 2.2f, k),
                color
            );
        }
        for (int leaf = 0; leaf < 9; leaf++)
        {
            float angle = -.35f + leaf * .48f,
                length = height * (.15f + .025f * Mathf.Sin(leaf * 2.3f));
            for (int s = 0; s <= 60; s++)
            {
                float k = s / 60f;
                float px = root + lean + Mathf.Cos(angle) * length * k;
                float py = crown + Mathf.Sin(angle) * length * k * .75f - length * .62f * k * k;
                IntroDot(
                    pixels,
                    width,
                    height,
                    px,
                    py,
                    3.6f * Mathf.Sin(3.1416f * Mathf.Min(1, k * .9f + .12f)),
                    color
                );
            }
        }
    }

    static void IntroDot(
        Color[] pixels,
        int width,
        int height,
        float cx,
        float cy,
        float radius,
        Color color
    )
    {
        for (
            int py = Mathf.Max(0, (int)(cy - radius - 1));
            py <= Mathf.Min(height - 1, cy + radius + 1);
            py++
        )
        for (
            int px = Mathf.Max(0, (int)(cx - radius - 1));
            px <= Mathf.Min(width - 1, cx + radius + 1);
            px++
        )
        {
            float cover = Mathf.Clamp01(
                radius + .5f - Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy))
            );
            if (cover > 0)
                pixels[py * width + px] = Color.Lerp(pixels[py * width + px], color, cover);
        }
    }
}
